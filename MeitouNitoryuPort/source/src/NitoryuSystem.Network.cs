using Meitou.Simulation;

namespace Meitou.Nitoryu;

sealed partial class NitoryuSystem
{
    public object Publish(World world)
    {
        foreach (var id in _buttons.Keys.Where(id => !world.Characters.IsAlive(id)).ToArray()) _buttons.Remove(id);
        var marks = Marks.Simulation;
        var ids = new HashSet<CharacterId>(_buttons.Keys);
        ids.UnionWith(Drawn.Keys); ids.UnionWith(PoseRequests.Table.Keys); ids.UnionWith(StatsPane.Info.Keys);
        ids.UnionWith(PoseDriver.Sheathing.Keys); ids.UnionWith(marks.States.Keys); ids.UnionWith(marks.Held.Keys);
        var entries = new List<NitoryuViewEntry>();
        foreach (var id in ids.OrderBy(i => i.Slot).ThenBy(i => i.Generation))
        {
            if (!world.Characters.IsAlive(id)) continue;
            entries.Add(new(id,
                _buttons.TryGetValue(id, out var b) ? b : null,
                !_off.Contains(id) && Drawn.TryGetValue(id, out var d) ? d : null,
                !_off.Contains(id) && PoseRequests.Table.TryGetValue(id, out var p) ? p : null,
                StatsPane.Info.GetValueOrDefault(id),
                marks.States.TryGetValue(id, out var m) ? m : null,
                marks.Held.TryGetValue(id, out var h) ? new HeldView(h.Stacks, h.Full) : null,
                PoseDriver.Sheathing.TryGetValue(id, out var s) ? new SheathView(s.Weapon, s.Back) : null));
        }
        return new NitoryuView(world.Tick, entries.ToArray());
    }
}
