using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using Meitou.Simulation.Replication;

namespace Meitou.Nitoryu;

/// <summary>Client presentation from the same authoritative tick as the character snapshot.</summary>
sealed record NitoryuView(long Tick, NitoryuViewEntry[] Characters);
sealed record NitoryuViewEntry(CharacterId Id, ButtonState? Button, SecondBlade? Blade, PoseRequest? Pose,
    PaneInfo? Pane, MarkState? Mark, HeldView? Held, SheathView? Sheath);
readonly record struct HeldView(int Stacks, bool Full);
readonly record struct SheathView(string Weapon, bool Back);

static class Multiplayer
{
    public const int MaxSelection = 256;
    public static void Register(ModContext context)
    {
        context.RegisterCommand("toggle-dual", new DualCodec(), (w, c) => MayOrder(w, c, c.Characters));
        context.RegisterCommand("toggle-any-weapon", new AnyCodec(), (w, c) => MayOrder(w, c, [c.Character]));
        context.RegisterSnapshotExtra("display", new DisplayCodec());
        context.AddFrame(frame => ReplicaDisplay.Accept(frame.Snapshot.Extras.OfType<NitoryuView>().FirstOrDefault()));
    }

    public static bool MayOrder(World world, SimCommand command, IReadOnlyList<CharacterId> ids)
    {
        if (ids.Count is < 1 or > MaxSelection || world.Players.SeatOf(command) is not { } seat) return false;
        var unique = new HashSet<CharacterId>();
        foreach (var id in ids)
        {
            if (!unique.Add(id) || !world.Characters.TryResolveNext(id, out int slot)
                || world.Characters.Cold(slot) is not { Medical: not { Dead: true } } cold
                || !seat.Faction.Includes(cold) || seat.Id != 0 && !seat.Faction.Roles.MayControl(cold.SquadId, seat.MemberKey)) return false;
        }
        return true;
    }

    internal static void WriteId(BinaryWriter w, CharacterId id) { w.Write(id.Slot); w.Write(id.Generation); }
    internal static CharacterId ReadId(BinaryReader r) => new(r.ReadInt32(), r.ReadInt32());

    internal sealed class DualCodec : ICommandCodec<ToggleDualOrder>
    {
        public void Write(BinaryWriter w, ToggleDualOrder c)
        {
            if (c.Characters.Count is < 1 or > MaxSelection) throw new InvalidDataException("Invalid Nitoryu selection size.");
            w.Write(c.Characters.Count); foreach (var id in c.Characters) WriteId(w, id);
        }
        public ToggleDualOrder Read(BinaryReader r, long tick)
        {
            int count = r.ReadInt32();
            if (count is < 1 or > MaxSelection) throw new InvalidDataException("Invalid Nitoryu selection size.");
            var ids = new CharacterId[count]; for (int i = 0; i < count; i++) ids[i] = ReadId(r);
            return new ToggleDualOrder(ids) { Tick = tick };
        }
    }
    internal sealed class AnyCodec : ICommandCodec<ToggleAnyWeaponOrder>
    {
        public void Write(BinaryWriter w, ToggleAnyWeaponOrder c) => WriteId(w, c.Character);
        public ToggleAnyWeaponOrder Read(BinaryReader r, long tick) => new(ReadId(r)) { Tick = tick };
    }

    internal sealed class DisplayCodec : ISnapshotExtraCodec<NitoryuView>
    {
        const int MaxPayload = 4 * 1024 * 1024;
        static readonly WireCodec<NitoryuView> Codec = WireCodecs.For<NitoryuView>();
        public void Write(BinaryWriter writer, NitoryuView view)
        {
            using var wire = new WireWriter(); Codec.Write(wire, view);
            if (wire.Length > MaxPayload) throw new InvalidDataException("Nitoryu display snapshot is too large.");
            writer.Write(wire.Length); writer.Write(wire.Written);
        }
        public NitoryuView Read(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length is < 0 or > MaxPayload) throw new InvalidDataException("Invalid Nitoryu snapshot length.");
            byte[] bytes = reader.ReadBytes(length);
            if (bytes.Length != length) throw new EndOfStreamException();
            var wire = new WireReader { Strict = true }; wire.Reset(bytes);
            return Codec.Read(wire);
        }
    }
}

/// <summary>Immutable frame-side lookup tables; never write the simulation's dictionaries from a client frame.</summary>
static class ReplicaDisplay
{
    sealed record Tables(NitoryuView? View, IReadOnlyDictionary<CharacterId, ButtonState> Buttons,
        IReadOnlyDictionary<CharacterId, SecondBlade>? Blades, IReadOnlyDictionary<CharacterId, PoseRequest>? Poses,
        IReadOnlyDictionary<CharacterId, PaneInfo>? Panes, IReadOnlyDictionary<CharacterId, SheathView>? Sheaths, MarkFrame? Marks);
    static volatile Tables _tables = new(null, new Dictionary<CharacterId, ButtonState>(), null, null, null, null, null);
    public static long? Tick => _tables.View?.Tick;
    public static IReadOnlyDictionary<CharacterId, ButtonState> Buttons => _tables.Buttons;
    public static IReadOnlyDictionary<CharacterId, SecondBlade>? Blades => _tables.Blades;
    public static IReadOnlyDictionary<CharacterId, PoseRequest>? Poses => _tables.Poses;
    public static IReadOnlyDictionary<CharacterId, PaneInfo>? Panes => _tables.Panes;
    public static IReadOnlyDictionary<CharacterId, SheathView>? Sheaths => _tables.Sheaths;
    public static MarkFrame? Marks => _tables.Marks;

    public static void Accept(NitoryuView? view)
    {
        if (ReferenceEquals(_tables.View, view)) return;
        var buttons = new Dictionary<CharacterId, ButtonState>(); var blades = new Dictionary<CharacterId, SecondBlade>();
        var poses = new Dictionary<CharacterId, PoseRequest>(); var panes = new Dictionary<CharacterId, PaneInfo>();
        var sheaths = new Dictionary<CharacterId, SheathView>(); var marks = new Dictionary<CharacterId, MarkState>();
        var held = new Dictionary<CharacterId, (int Stacks, bool Full)>();
        if (view is not null) foreach (var c in view.Characters)
        {
            if (c.Button is { } b) buttons[c.Id] = b;
            if (c.Blade is { } d) blades[c.Id] = d;
            if (c.Pose is { } p) poses[c.Id] = p;
            if (c.Pane is { } i) panes[c.Id] = i;
            if (c.Sheath is { } s) sheaths[c.Id] = s;
            if (c.Mark is { } m) marks[c.Id] = m;
            if (c.Held is { } h) held[c.Id] = (h.Stacks, h.Full);
        }
        _tables = new(view, buttons, view is null ? null : blades, view is null ? null : poses,
            view is null ? null : panes, view is null ? null : sheaths, view is null ? null : new MarkFrame(marks, held));
    }
}
