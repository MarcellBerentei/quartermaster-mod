using System.Text.Json;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Items;
using Meitou.Simulation.Production;

namespace Quartermaster;

sealed class QuartermasterSystem(string folder, Action<string> logError) : ITickSystem, IModSaveData, IWorldReady, IPausedCommandHandler
{
    internal static volatile bool Wanted, ReloadRequested;
    internal static volatile QuartermasterView Published = QuartermasterView.Empty;
    internal static int Selected;
    internal static System.Numerics.Vector3 CameraTarget;

    readonly Dictionary<int, SquadLoadout> _loadouts = [];
    long _next;

    static readonly SquadLoadout TestLoadout = new(
        [new LoadoutRule("Foodcube", 10), new LoadoutRule("Crossbow Bolt", 100)],
        new Dictionary<string, string>());

    public void Ready(World world, bool fromSave) => (_next, Published) = (0, QuartermasterView.Empty);

    public void SlowWorld(World world)
    {
        if (ReloadRequested)
        {
            ReloadRequested = false;
            LoadConfig();
        }
        if (Wanted && Environment.TickCount64 >= _next)
        {
            Publish(world);
            _next = Environment.TickCount64 + 500;
        }
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is TestCommand test) _loadouts[test.Squad] = TestLoadout;
            else if (command is RestockCommand restock) Restock(world, restock.Squad);
            else if (command is SetUniformCommand uniform)
            {
                var loadout = _loadouts.GetValueOrDefault(uniform.Squad) ?? TestLoadout;
                var changed = new Dictionary<string, string>(loadout.Uniform);
                if (uniform.Record.Length == 0) changed.Remove(uniform.Slot);
                else changed[uniform.Slot] = uniform.Record;
                _loadouts[uniform.Squad] = new SquadLoadout(loadout.Loadout, changed);
            }
        }
        if (Wanted) Publish(world);
    }

    void Restock(World world, int squadId)
    {
        var squad = world.Squads.All.FirstOrDefault(s => s.Id == squadId);
        if (squad is null) return;
        var loadout = _loadouts.GetValueOrDefault(squadId) ?? TestLoadout;
        int changed = 0;
        foreach (var member in squad.Members)
        {
            if (!world.Characters.TryResolveNext(member, out int slot) || world.Characters.Cold(slot) is not { Inventory: { } inventory } cold) continue;
            var at = world.Characters.Next[slot].Position;
            var storages = Storages(world, at);
            if (storages.Count == 0) continue;
            foreach (var rule in loadout.Loadout)
            {
                int carried = inventory.All().Where(i => i.Record == rule.Record).Sum(i => i.Quantity);
                int missing = Math.Max(0, rule.Amount - carried);
                if (missing == 0) continue;
                foreach (var (machine, storage) in storages)
                {
                    var item = storage.Items.FirstOrDefault(i => i.Record == rule.Record && i.Section == "main");
                    if (item is null) continue;
                    int moved = InventoryCommands.MoveInto(storage, item, missing, inventory, true, out _, cold);
                    missing -= moved;
                    changed += moved;
                    if (missing == 0) break;
                }
            }
            foreach (var (slotName, record) in loadout.Uniform)
            {
                var current = inventory.Items.FirstOrDefault(i => i.Section == slotName);
                var newItem = storages.Select(s => s.Storage.Items.FirstOrDefault(i => i.Record == record && i.Section == "main")).FirstOrDefault(i => i is not null);
                if (newItem is null) continue;
                bool weapon = slotName is "weapon" or "crossbow";
                bool fitsSlot = weapon
                    ? newItem.Type == FcsRecordType.Weapon && (slotName != "crossbow" || newItem.EquipmentSection == "crossbow")
                    : newItem.EquipmentSection == slotName;
                if (!fitsSlot) continue;
                var oldUndo = current is null ? null : Out(inventory, current);
                var newUndo = Out(storages.First(s => s.Storage.Items.Contains(newItem)).Storage, newItem);
                newItem.Rotated = false;
                if (InventoryCommands.TryEquip(inventory, newItem, cold))
                {
                    changed++;
                    if (current is not null) PlaceOld(world, storages, current, at);
                }
                else
                {
                    oldUndo?.Invoke();
                    newUndo?.Invoke();
                }
            }
        }
        world.PostAll(changed == 0 ? "Quartermaster: nothing was restocked." : $"Quartermaster: restocked {changed} items.");
    }

    static Action? Out(Inventory from, ItemInstance item)
    {
        int at = from.Items.IndexOf(item);
        if (at < 0) return null;
        var (section, x, y, turned) = (item.Section, item.X, item.Y, item.Rotated);
        from.Items.RemoveAt(at);
        return () =>
        {
            (item.Rotated, item.Section, item.X, item.Y) = (turned, section, x, y);
            from.Items.Insert(Math.Min(at, from.Items.Count), item);
        };
    }

    static void PlaceOld(World world, List<(Machine Machine, Inventory Storage)> storages, ItemInstance old, System.Numerics.Vector3 at)
    {
        foreach (var (machine, storage) in storages)
            if (ProductionSystem.Stores(machine, old) && storage.AddTo("main", old)) return;
        world.GroundItems.Drop(old, at, 0);
    }

    static List<(Machine Machine, Inventory Storage)> Storages(World world, System.Numerics.Vector3 at)
    {
        int key = TownLookup.NearestKey(world, at);
        if (key == 0) return [];
        var found = new List<(Machine, Inventory)>();
        foreach (var machine in world.Machines.All)
        {
            if (machine.Storage is not { } storage || world.Buildings.Find(machine.Site) is not { Complete: true, Owner: var owner } site || owner != world.Player.Faction) continue;
            bool inPlot = key > 0
                ? TownLookup.PlayerTownOf(world, site)?.Number == key
                : TownLookup.KeyOf(world, site) == key;
            if (inPlot) found.Add((machine, storage));
        }
        return found;
    }

    void Publish(World world)
    {
        var squads = world.Squads.All.Where(s => s.Faction == world.Player.Faction && !s.Dead)
            .Select(s =>
            {
                var loadout = _loadouts.GetValueOrDefault(s.Id) ?? TestLoadout;
                return new SquadView(s.Id, s.Name, s.Members.Count, PlotName(world, s.Position),
                    loadout.Uniform.Select(p => new UniformView(p.Key, p.Value)).OrderBy(p => p.Slot).ToList());
            }).ToList();
        if (squads.Count == 0) { Published = QuartermasterView.Empty; return; }
        if (squads.All(s => s.Id != Selected)) Selected = squads[0].Id;
        var selected = squads.First(s => s.Id == Selected);
        var position = world.Squads.All.First(s => s.Id == Selected).Position;
        var items = Storages(world, position).SelectMany(s => s.Storage.Items)
            .GroupBy(i => i.Record)
            .Select(g => new PlotItemView(g.First().Name.Length > 0 ? g.First().Name : g.Key, g.Key, g.Sum(i => i.Quantity))).OrderBy(i => i.Name).ToList();
        var cameraItems = Storages(world, CameraTarget).SelectMany(s => s.Storage.Items)
            .Where(i => i.Type == FcsRecordType.Weapon || i.EquipmentSection.Length > 0 || i.AttachSlot >= 0)
            .GroupBy(i => i.Record)
            .Select(g => new PlotItemView(g.First().Name.Length > 0 ? g.First().Name : g.Key, g.Key, g.Sum(i => i.Quantity))).OrderBy(i => i.Name).ToList();
        Published = new QuartermasterView(squads, items, cameraItems, Selected);
    }

    static string PlotName(World world, System.Numerics.Vector3 at)
    {
        int key = TownLookup.NearestKey(world, at);
        return key > 0 ? world.Buildings.FindTown(key)?.Name ?? $"Outpost {key}" : key < 0 ? "Level town" : "No plot";
    }

    void LoadConfig()
    {
        string path = Path.Combine(folder, "quartermaster.json");
        if (!File.Exists(path)) return;
        try
        {
            var root = JsonSerializer.Deserialize<ConfigRoot>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _loadouts.Clear();
            foreach (var (id, squad) in root?.Squads ?? [])
            {
                var loadout = squad.Loadout?.Select(r => new LoadoutRule(r.Record ?? "", Math.Max(0, r.Amount))).Where(r => r.Record.Length > 0).ToList() ?? [];
                var uniform = squad.Uniform?.Where(p => p.Value.Length > 0).ToDictionary(p => p.Key, p => p.Value) ?? [];
                _loadouts[id] = new SquadLoadout(loadout, uniform);
            }
        }
        catch (Exception e) { logError("Quartermaster config failed: " + e); }
    }

    public sealed class ConfigRoot { public Dictionary<int, ConfigSquad>? Squads { get; set; } }
    public sealed class ConfigSquad { public List<ConfigRule>? Loadout { get; set; } public Dictionary<string,string>? Uniform { get; set; } }
    public sealed class ConfigRule { public string? Record { get; set; } public int Amount { get; set; } }

    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(1); w.Write(_loadouts.Count);
        foreach (var (id, loadout) in _loadouts)
        {
            w.Write(id); w.Write(loadout.Loadout.Count);
            foreach (var rule in loadout.Loadout) { w.Write(rule.Record); w.Write(rule.Amount); }
            w.Write(loadout.Uniform.Count);
            foreach (var (slot, record) in loadout.Uniform) { w.Write(slot); w.Write(record); }
        }
    }

    public void Read(Stream stream)
    {
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (r.ReadInt32() != 1) return;
        _loadouts.Clear(); int count = r.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            int id = r.ReadInt32(); int rules = r.ReadInt32();
            var loadout = new List<LoadoutRule>();
            for (int j = 0; j < rules; j++) loadout.Add(new LoadoutRule(r.ReadString(), r.ReadInt32()));
            int uniformCount = r.ReadInt32(); var uniform = new Dictionary<string,string>();
            for (int j = 0; j < uniformCount; j++) uniform[r.ReadString()] = r.ReadString();
            _loadouts[id] = new SquadLoadout(loadout, uniform);
        }
    }
}
