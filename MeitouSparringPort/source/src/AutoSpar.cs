using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace SparringMeitou;

internal sealed record AutoSparCommand(CharacterId[] Fighters) : SimCommand, IPausedCommand;

internal static class AutoSpar
{
    internal static bool MayStart(World world, AutoSparCommand command)
    {
        var ids = command.Fighters;
        if (ids.Length is < 2 or > 16 || ids.Distinct().Count() != ids.Length
            || world.Players.SeatOf(command) is not { } seat) return false;
        bool controlled = seat.Id == 0;
        foreach (var id in ids)
        {
            if (!world.Characters.TryResolveNext(id, out int slot)
                || world.Characters.Cold(slot) is not { IsPlayer: true, Medical: { Dead: false } } cold
                || cold.Faction != seat.Faction.Index) return false;
            controlled |= seat.Faction.Roles.MayControl(cold.SquadId, seat.MemberKey);
        }
        // As with an ordinary spar, the caller needs a fighter they control.
        // The remaining selected fighters can belong to other players in this faction.
        return controlled;
    }

    internal static (CharacterId[] A, CharacterId[] B) Teams(World world, CharacterId[] ids) => Balance(ids.Select(id =>
    {
        var stats = world.Characters.Cold(id.Slot)!.Stats;
        float score = stats is null ? 1 : stats.Strength + stats.Dexterity + stats.Toughness
            + Math.Max(stats[StatsEnumerated.MeleeAttack], stats[StatsEnumerated.MartialArts])
            + Math.Max(stats[StatsEnumerated.MeleeDefence], stats[StatsEnumerated.Dodge]);
        return (id, Math.Max(1, float.IsFinite(score) ? score : 1));
    }));

    internal static (CharacterId[] A, CharacterId[] B) Balance(IEnumerable<(CharacterId Id, float Score)> fighters)
    {
        var sorted = fighters.OrderByDescending(f => f.Score).ThenBy(f => f.Id.Slot).ThenBy(f => f.Id.Generation).ToArray();
        var a = new List<CharacterId>(); var b = new List<CharacterId>();
        float sa = 0, sb = 0;
        int half = sorted.Length / 2;
        for (int i = 0; i < sorted.Length; i++)
        {
            var f = sorted[i];
            bool lastOdd = sorted.Length % 2 == 1 && i == sorted.Length - 1;
            bool onA = lastOdd ? sa <= sb : a.Count < half && (b.Count >= half || sa <= sb);
            if (onA) { a.Add(f.Id); sa += f.Score; }
            else { b.Add(f.Id); sb += f.Score; }
        }
        return (a.ToArray(), b.ToArray());
    }

    internal sealed class Codec : ICommandCodec<AutoSparCommand>
    {
        public void Write(BinaryWriter writer, AutoSparCommand command)
        {
            if (command.Fighters.Length is < 2 or > 16) throw new InvalidDataException("Select 2–16 sparring fighters.");
            writer.Write(command.Fighters.Length);
            foreach (var id in command.Fighters) { writer.Write(id.Slot); writer.Write(id.Generation); }
        }
        public AutoSparCommand Read(BinaryReader reader, long tick)
        {
            int count = reader.ReadInt32();
            if (count is < 2 or > 16) throw new InvalidDataException("Select 2–16 sparring fighters.");
            var ids = new CharacterId[count];
            for (int i = 0; i < count; i++) ids[i] = new(reader.ReadInt32(), reader.ReadInt32());
            return new(ids) { Tick = tick };
        }
    }
}
