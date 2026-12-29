using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace Quartermaster;

sealed class QuartermasterWindow(ModContext context)
{
    bool _open;

    public void Toggle()
    {
        if (context.Interface.IsWindowOpen("quartermaster")) context.Interface.CloseWindow("quartermaster");
        else context.Interface.OpenWindow("quartermaster");
    }

    public void Frame(ModFrame frame)
    {
        bool open = context.Interface.IsWindowOpen("quartermaster");
        if (open != _open) { _open = QuartermasterSystem.Wanted = open; if (open) QuartermasterSystem.ReloadRequested = true; }
    }

    public void Draw(IMeitouCanvas c, UiRect r)
    {
        var view = QuartermasterSystem.Published;
        float s = c.Scale, x = r.X + 10 * s, y = r.Y + 10 * s, w = r.Width - 20 * s;
        c.Text("Quartermaster", x, y, 18, c.Tokens.BrassLight);
        y += 30 * s;
        if (view.Squads.Count == 0) { c.Text("No player squads.", x, y, 12, c.Tokens.GreyedBright); return; }
        float left = w * .34f, gap = 10 * s;
        c.Text("Squads", x, y, 12, c.Tokens.BrassLight);
        float row = 34 * s;
        for (int i = 0; i < view.Squads.Count; i++)
        {
            var squad = view.Squads[i];
            var rect = new UiRect(x, y + 20 * s + i * (row + 4 * s), left, row);
            if (c.Button("squad" + squad.Id, rect, $"{squad.Name} ({squad.Members})", selected: squad.Id == view.Selected))
                QuartermasterSystem.Selected = squad.Id;
        }
        var selected = view.Squads.First(s => s.Id == view.Selected);
        float rx = x + left + gap, rw = w - left - gap;
        c.Text(selected.Name, rx, y, 16, c.Tokens.BrassLight);
        c.Text($"Closest plot: {selected.Plot}", rx, y + 22 * s, 12, c.Tokens.GreyedBright);
        if (c.Button("restock", new UiRect(rx, y + 44 * s, 140 * s, 28 * s), "Restock", tooltip: "Refill configured items and switch uniforms"))
            context.Enqueue(new RestockCommand(selected.Id) { Tick = context.Tick });
        if (c.Button("test", new UiRect(rx + 150 * s, y + 44 * s, 120 * s, 28 * s), "Set test loadout", tooltip: "Foodcube x10 and Crossbow Bolt x100"))
            context.Enqueue(new TestCommand(selected.Id) { Tick = context.Tick });
        if (c.Button("reload", new UiRect(rx + 280 * s, y + 44 * s, 120 * s, 28 * s), "Reload JSON"))
            QuartermasterSystem.ReloadRequested = true;
        y += 82 * s;
        c.Text("Plot storage items", rx, y, 12, c.Tokens.BrassLight);
        y += 18 * s;
        for (int i = 0; i < view.PlotItems.Count; i++)
        {
            var item = view.PlotItems[i];
            c.Text($"{item.Name} x{item.Count}", rx, y + i * 16 * s, 11, c.Tokens.Main);
        }
        c.Text("Edit mods\\Quartermaster\\quartermaster.json to configure records and amounts.", x, r.Y + r.Height - 24 * s, 11, c.Tokens.GreyedBright);
    }
}
