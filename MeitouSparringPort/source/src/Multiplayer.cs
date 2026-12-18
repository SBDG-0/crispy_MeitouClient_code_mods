using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using Meitou.Simulation.Player;
using Meitou.Simulation.Replication;

namespace SparringMeitou;

internal sealed record SparNetworkFighter(CharacterId Id, CharacterId Opponent, CharacterId BoutOpponent,
    SparSystem.Candidate? Candidate, CharacterId[] TeamOpponents);
internal sealed record SparNetworkView(string World, string Status, SparNetworkFighter[] Fighters, long[] Running);

internal static class Multiplayer
{
    internal static SparSystem.SparApiView? View { get; private set; }
    internal static string Status { get; private set; } = "Sparring: waiting for server";
    static SparNetworkView? _last;
    static int _worldNumber = -1;

    internal static void Register(ModContext context)
    {
        context.RegisterCommand("spar", new StartCodec(), (w, c) => MayStart(w, c, [c.A], [c.B]));
        context.RegisterCommand("auto-spar", new AutoSpar.Codec(), AutoSpar.MayStart);
        context.RegisterCommand("team-spar", new TeamCodec(), (w, c) => SparSystem.ValidTeams(c.A, c.B) && MayStart(w, c, c.A, c.B));
        context.RegisterCommand("stop", new StopCodec(), (w, c) => w.Players.SeatOf(c) is { } seat
            && w.SystemOf<SparSystem>()?.MayStop(w, seat, c.Who) == true);
        context.RegisterSnapshotExtra("sparring-view", new ViewCodec());
        context.AddFrame(frame =>
        {
            if (_worldNumber != frame.WorldNumber) { _worldNumber = frame.WorldNumber; SparringMod.ResetDraft(); }
            Accept(frame.Snapshot.Extras.OfType<SparNetworkView>().FirstOrDefault());
        });
    }

    internal static bool MayStart(World world, SimCommand command, IReadOnlyList<CharacterId> a, IReadOnlyList<CharacterId> b)
    {
        if (world.Players.SeatOf(command) is not { } seat || a.Count is < 1 or > SparSystem.MaxTeamSize || b.Count is < 1 or > SparSystem.MaxTeamSize) return false;
        var ids = new HashSet<CharacterId>();
        foreach (var id in a.Concat(b))
        {
            if (!ids.Add(id) || !world.Characters.TryResolveNext(id, out int slot)
                || world.Characters.Cold(slot) is not { IsPlayer: true, Medical: { Dead: false } } cold
                || cold.Faction != seat.Faction.Index) return false;
        }
        // The requesting player must control the selected side. Opponents may
        // belong to another player's squad in the same faction.
        return seat.Id == 0 || a.All(id => seat.Faction.Roles.MayControl(world.Characters.Cold(id.Slot)!.SquadId, seat.MemberKey));
    }

    internal static void Accept(SparNetworkView? view)
    {
        if (ReferenceEquals(_last, view)) return;
        _last = view;
        if (view is null) { View = null; Status = "Sparring: no world"; return; }
        if (SparSystem.Current is { } local && local.NetworkWorld != view.World) SparSystem.Current = null;
        var opponents = new Dictionary<CharacterId, CharacterId>(); var prisoners = new Dictionary<CharacterId, CharacterId>();
        var candidates = new Dictionary<CharacterId, SparSystem.Candidate>(); var teams = new Dictionary<CharacterId, CharacterId[]>();
        foreach (var fighter in view.Fighters)
        {
            if (!fighter.Opponent.IsNone) opponents[fighter.Id] = fighter.Opponent;
            if (!fighter.BoutOpponent.IsNone) prisoners[fighter.Id] = fighter.BoutOpponent;
            if (fighter.Candidate is { } c) candidates[fighter.Id] = c;
            if (fighter.TeamOpponents.Length > 0) teams[fighter.Id] = fighter.TeamOpponents;
        }
        View = new SparSystem.SparApiView(true, opponents, candidates, prisoners, view.Running.ToHashSet()) { TeamOpponents = teams };
        Status = view.Status;
    }

    static void WriteId(BinaryWriter w, CharacterId id) { w.Write(id.Slot); w.Write(id.Generation); }
    static CharacterId ReadId(BinaryReader r) => new(r.ReadInt32(), r.ReadInt32());
    internal sealed class StartCodec : ICommandCodec<SparCommand>
    {
        public void Write(BinaryWriter w, SparCommand c) { WriteId(w,c.A); WriteId(w,c.B); }
        public SparCommand Read(BinaryReader r,long tick) => new(ReadId(r),ReadId(r)){Tick=tick};
    }
    internal sealed class StopCodec : ICommandCodec<StopSparCommand>
    {
        public void Write(BinaryWriter w,StopSparCommand c) => WriteId(w,c.Who);
        public StopSparCommand Read(BinaryReader r,long tick) => new(ReadId(r)){Tick=tick};
    }
    internal sealed class TeamCodec : ICommandCodec<TeamSparCommand>
    {
        static void WriteTeam(BinaryWriter w,CharacterId[] team)
        {
            if(team.Length is <1 or >SparSystem.MaxTeamSize) throw new InvalidDataException("Invalid sparring team size.");
            w.Write(team.Length); foreach(var id in team) WriteId(w,id);
        }
        static CharacterId[] ReadTeam(BinaryReader r)
        {
            int count=r.ReadInt32(); if(count is <1 or >SparSystem.MaxTeamSize) throw new InvalidDataException("Invalid sparring team size.");
            var ids=new CharacterId[count]; for(int i=0;i<count;i++) ids[i]=ReadId(r); return ids;
        }
        public void Write(BinaryWriter w,TeamSparCommand c){WriteTeam(w,c.A);WriteTeam(w,c.B);}
        public TeamSparCommand Read(BinaryReader r,long tick)=>new(ReadTeam(r),ReadTeam(r)){Tick=tick};
    }
    internal sealed class ViewCodec : ISnapshotExtraCodec<SparNetworkView>
    {
        static readonly WireCodec<SparNetworkView> Codec=WireCodecs.For<SparNetworkView>();
        public void Write(BinaryWriter writer,SparNetworkView view)
        {
            using var wire=new WireWriter(); Codec.Write(wire,view);
            if(wire.Length>4*1024*1024) throw new InvalidDataException("Sparring view too large.");
            writer.Write(wire.Length); writer.Write(wire.Written);
        }
        public SparNetworkView Read(BinaryReader reader)
        {
            int length=reader.ReadInt32(); if(length is <0 or >4*1024*1024) throw new InvalidDataException("Invalid sparring view length.");
            byte[] bytes=reader.ReadBytes(length); if(bytes.Length!=length) throw new EndOfStreamException();
            var wire=new WireReader{Strict=true}; wire.Reset(bytes); return Codec.Read(wire);
        }
    }
}

internal sealed partial class SparSystem : ISnapshotSource, IPausedCommandHandler
{
    // Presentation-only identity prevents menus/API views from following a stale
    // local world after switching to a remote session. Not simulation state.
    internal string NetworkWorld { get; } = Guid.NewGuid().ToString("N");
    public object Publish(World world)
    {
        PublishApiView(world);
        var view=ApiView;
        var ids=new HashSet<CharacterId>(view.Candidates.Keys);
        ids.UnionWith(view.Opponents.Keys); ids.UnionWith(view.BoutOpponents.Keys); ids.UnionWith(view.TeamOpponents.Keys);
        var fighters=ids.OrderBy(id=>id.Slot).ThenBy(id=>id.Generation).Select(id=>new SparNetworkFighter(id,
            view.Opponents.GetValueOrDefault(id,CharacterId.None),view.BoutOpponents.GetValueOrDefault(id,CharacterId.None),
            view.Candidates.GetValueOrDefault(id),view.TeamOpponents.GetValueOrDefault(id)??[])).ToArray();
        return new SparNetworkView(NetworkWorld,Status(),fighters,view.Running.Order().ToArray());
    }
    internal bool MayStop(World world,PlayerSeat seat,CharacterId id)
    {
        if(Find(id) is not { } bout) return false;
        return bout.Members.Any(f=>world.Characters.TryResolveNext(f.Id,out int slot)
            && world.Characters.Cold(slot)?.Faction==seat.Faction.Index
            || f.Cell is { } cell && world.Fixtures.Find(cell.Cage)?.Owner==seat.Faction.Index);
    }
}

