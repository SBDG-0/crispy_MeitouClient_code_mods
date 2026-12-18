using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Meitou.SkillLevelUpInfo;

internal sealed record Gain(long Number, CharacterId Character, int Skill, float Before, float After);
internal sealed record GainFeed(string World, Gain[] Changes);

// Observer only: never changes character stats, XP formulas, save state or simulation hashes.
internal sealed class GainWatch : ITickSystem, ISnapshotSource
{
    const int Capacity = 512;
    readonly Dictionary<CharacterId, float[]> _seen = [];
    readonly Queue<Gain> _recent = new();
    readonly string _world = Guid.NewGuid().ToString("N");
    GainFeed? _published;
    long _serial, _next;

    public void SlowWorld(World world)
    {
        if (world.Tick < _next) return;
        _next = world.Tick + Math.Max(1, (long)Math.Ceiling(0.25 / world.TickSeconds));
        var live = new HashSet<CharacterId>();
        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { IsPlayer: true, Stats: { } stats } cold) continue;
            var id = table.IdOf(slot);
            live.Add(id);
            bool first = !_seen.TryGetValue(id, out var values);
            values ??= _seen[id] = new float[Skills.Watched.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float current = stats.Stored(Skills.Watched[i].Stat);
                if (!float.IsFinite(current)) continue;
                if (!first && current != values[i])
                {
                    _recent.Enqueue(new(++_serial, id, i, values[i], current));
                    while (_recent.Count > Capacity) _recent.Dequeue();
                    _published = null;
                }
                values[i] = current;
            }
        }
        foreach (var id in _seen.Keys.Where(id => !live.Contains(id)).ToArray()) _seen.Remove(id);
    }

    public object Publish(World world) => _published ??= new(_world, _recent.ToArray());
}

// A small bounded binary feed; no code-mod command or authoritative UI state is needed.
internal sealed class GainCodec : ISnapshotExtraCodec<GainFeed>
{
    public void Write(BinaryWriter writer, GainFeed feed)
    {
        writer.Write(feed.World);
        writer.Write(feed.Changes.Length);
        foreach (var gain in feed.Changes)
        {
            writer.Write(gain.Number); writer.Write(gain.Character.Slot); writer.Write(gain.Character.Generation);
            writer.Write(gain.Skill); writer.Write(gain.Before); writer.Write(gain.After);
        }
    }

    public GainFeed Read(BinaryReader reader)
    {
        string world = reader.ReadString();
        int count = reader.ReadInt32();
        if (world.Length > 64 || count is < 0 or > 512) throw new InvalidDataException("Invalid skill gain feed.");
        var gains = new Gain[count];
        for (int i = 0; i < count; i++)
        {
            long number = reader.ReadInt64(); var id = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
            int skill = reader.ReadInt32(); float before = reader.ReadSingle(), after = reader.ReadSingle();
            if (skill < 0 || skill >= Skills.Watched.Length || !float.IsFinite(before) || !float.IsFinite(after))
                throw new InvalidDataException("Invalid skill change.");
            gains[i] = new(number, id, skill, before, after);
        }
        return new(world, gains);
    }
}


