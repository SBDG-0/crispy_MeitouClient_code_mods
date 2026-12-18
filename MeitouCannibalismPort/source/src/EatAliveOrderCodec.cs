using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Meitou.Cannibalism;

/// <summary>Transports the menu's order from a joined client to the authoritative world.</summary>
sealed class EatAliveOrderCodec : ICommandCodec<EatAliveOrder>
{
    const int MaxEaters = 4096;

    public void Write(BinaryWriter writer, EatAliveOrder command)
    {
        CheckCount(command.Eaters.Count);
        writer.Write(command.Target.Slot);
        writer.Write(command.Target.Generation);
        writer.Write(command.Eaters.Count);
        foreach (var eater in command.Eaters)
        {
            writer.Write(eater.Slot);
            writer.Write(eater.Generation);
        }
    }

    public EatAliveOrder Read(BinaryReader reader, long tick)
    {
        var target = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
        int count = reader.ReadInt32();
        CheckCount(count);
        var eaters = new CharacterId[count];
        for (int i = 0; i < count; i++) eaters[i] = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
        return new EatAliveOrder(eaters, target) { Tick = tick };
    }

    static void CheckCount(int count)
    {
        if (count is < 1 or > MaxEaters) throw new InvalidDataException("Invalid Eat Alive character count.");
    }

    public static bool Allow(World world, EatAliveOrder command)
    {
        if (!CannibalismMod.Settings.Enabled || command.Eaters.Count is < 1 or > MaxEaters
            || world.Players.SeatOf(command) is not { } seat
            || !world.Characters.TryResolveNext(command.Target, out _)) return false;

        foreach (var eater in command.Eaters)
        {
            if (eater == command.Target || !world.Characters.TryResolveNext(eater, out int slot)
                || world.Characters.Cold(slot) is not { } cold || !seat.Faction.Includes(cold)
                || seat.Id != 0 && !seat.Faction.Roles.MayControl(cold.SquadId, seat.MemberKey)) return false;
        }
        return true;
    }
}
