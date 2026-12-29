using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Quartermaster;

public sealed record LoadoutRule(string Record, int Amount);
public sealed record SquadLoadout(IReadOnlyList<LoadoutRule> Loadout, IReadOnlyDictionary<string, string> Uniform);

public sealed record RestockCommand(int Squad) : SimCommand, IPausedCommand;
public sealed record TestCommand(int Squad) : SimCommand, IPausedCommand;
public sealed record SetUniformCommand(int Squad, string Slot, string Record) : SimCommand, IPausedCommand;

sealed class RestockCodec : ICommandCodec<RestockCommand>
{
    public void Write(BinaryWriter writer, RestockCommand command) => writer.Write(command.Squad);
    public RestockCommand Read(BinaryReader reader, long tick) => new(reader.ReadInt32()) { Tick = tick };
}

sealed class TestCodec : ICommandCodec<TestCommand>
{
    public void Write(BinaryWriter writer, TestCommand command) => writer.Write(command.Squad);
    public TestCommand Read(BinaryReader reader, long tick) => new(reader.ReadInt32()) { Tick = tick };
}

sealed class SetUniformCodec : ICommandCodec<SetUniformCommand>
{
    public void Write(BinaryWriter writer, SetUniformCommand command)
    {
        writer.Write(command.Squad);
        writer.Write(command.Slot);
        writer.Write(command.Record);
    }
    public SetUniformCommand Read(BinaryReader reader, long tick) =>
        new(reader.ReadInt32(), reader.ReadString(), reader.ReadString()) { Tick = tick };
}

public sealed record UniformView(string Slot, string Record);
public sealed record SquadView(int Id, string Name, int Members, string Plot, IReadOnlyList<UniformView> Uniform);
public sealed record PlotItemView(string Name, string Record, int Count);
public sealed record QuartermasterView(IReadOnlyList<SquadView> Squads, IReadOnlyList<PlotItemView> PlotItems,
    IReadOnlyList<PlotItemView> CameraItems, int Selected)
{
    public static readonly QuartermasterView Empty = new([], [], [], 0);
}
