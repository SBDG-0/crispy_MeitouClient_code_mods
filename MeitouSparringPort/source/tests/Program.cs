using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Meitou.Data;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Game.Ui;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Network;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Replication;
using SparringMeitou;
using SparCommand = SparringMeitou.SparCommand;

static class Program
{
    static void Main()
    {
        AssemblyLoadContext.Default.Resolving+=(_,n)=>
        {
            string path=Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!,n.Name+".dll");
            return File.Exists(path)?AssemblyLoadContext.Default.LoadFromAssemblyPath(path):null;
        };
        Run();
    }
    static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        var data=PopulationData.Create(new GameDatabase(),[]);
        var system=new SparSystem(data,null);
        using var world=new World(new WorldSettings{Seed=7,PublishSnapshots=false},new OpenGroundWalkability((_,_)=>300),[system]);
        world.Player.Faction=1;
        typeof(PlayerRoster).GetMethod("AddFaction",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(world.Players,[2]);
        var add=typeof(PlayerRoster).GetMethod("AddSeat",BindingFlags.Instance|BindingFlags.NonPublic,null,[typeof(PlayerFaction),typeof(string),typeof(string)],null)!;
        var faction=world.Players.Seat(0)!.Faction;
        var p1=(PlayerSeat)add.Invoke(world.Players,[faction,"player1","One"])!;
        var p2=(PlayerSeat)add.Invoke(world.Players,[faction,"player2","Two"])!;
        var restore=typeof(FactionRoles).GetMethod("RestoreControl",BindingFlags.Instance|BindingFlags.NonPublic)!;
        restore.Invoke(faction.Roles,[11,new[]{p1.MemberKey}]); restore.Invoke(faction.Roles,[12,new[]{p2.MemberKey}]);
        var race=new RaceData();
        CharacterId Spawn(int side,int squad)=>world.Characters.Spawn(new CharacterHot(),new CharacterCold
        {Name="Fighter",Faction=side,IsPlayer=true,SquadId=squad,Race=race,Stats=new CharacterStats(),Medical=MedicalState.Create(race,50),Fighter=new Fighter(null)},0);
        var a=Spawn(1,11); var b=Spawn(1,12); var c=Spawn(1,11); var enemy=Spawn(2,20);
        Check(!faction.Roles.MayControl(12,p1.MemberKey),"fixture: player one cannot directly control player two's squad");

        var mods=new ModCommands();
        mods.Add(ModCommandType.Of("SparringMeitou","auto-spar",new AutoSpar.Codec(),AutoSpar.MayStart));
        mods.Add(ModCommandType.Of("SparringMeitou","spar",new Multiplayer.StartCodec(),(w,x)=>Multiplayer.MayStart(w,x,[x.A],[x.B])));
        mods.Add(ModCommandType.Of("SparringMeitou","team-spar",new Multiplayer.TeamCodec(),(w,x)=>SparSystem.ValidTeams(x.A,x.B)&&Multiplayer.MayStart(w,x,x.A,x.B)));
        mods.Add(ModCommandType.Of("SparringMeitou","stop",new Multiplayer.StopCodec(),(w,x)=>w.Players.SeatOf(x) is {} seat&&system.MayStop(w,seat,x.Who)));
        var wire=new CommandWire(mods); var gate=new CommandGate(wire);
        SimCommand Send(SimCommand command,int seat)
        {
            using var writer=new WireWriter();wire.Encode(writer,command);
            var reader=new WireReader();reader.Reset(writer.Written.ToArray());
            Check(wire.TryDecode(reader,seat,out var read,out var error),error??"decode");return read!;
        }
        var start=Send(new SparCommand(a,b){Tick=0,Seat=99},p1.Id);
        var verdict=gate.Admit(world,start,out var admitted);
        Check(start.Seat==p1.Id&&verdict==CommandVerdict.Accepted,"same faction, different players can spar");
        Check(gate.Admit(world,Send(new SparCommand(a,enemy){Tick=0},p1.Id),out _)!=CommandVerdict.Accepted,"other factions excluded");
        Check(gate.Admit(world,Send(new SparCommand(b,a){Tick=0},p1.Id),out _)!=CommandVerdict.Accepted,"initiator must control selected side");
        system.Inputs(world,[admitted]);
        Check(system.Fighters.ContainsKey(a)&&system.Fighters.ContainsKey(b),"spar starts on authoritative system");
        Console.WriteLine("PASS: start transport, sender identity and same-faction sparring across different players' controlled squads");

        SparNetworkView Roundtrip()
        {
            var snapshot=(SparNetworkView)system.Publish(world);var codec=new Multiplayer.ViewCodec();
            using var stream=new MemoryStream();using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))codec.Write(writer,snapshot);
            stream.Position=0;return codec.Read(new BinaryReader(stream));
        }
        Multiplayer.Accept(Roundtrip()); SparSystem.Current=null;
        Check(Multiplayer.View!.Opponents[a]==b&&SparringApi.OpponentOf(b)==a,"client receives opponent state without local simulation");
        var target=new CharacterSnapshot(b,null,default,0,[]);
        typeof(CharacterSnapshot).GetProperty("IsPlayer")!.SetValue(target,true);
        SimCommand? clicked=null;
        var context=new UiMenuContext(target,[a],default,()=>false,()=>world.Tick,x=>clicked=x);
        var rows=SparringMod.Rows(context).ToArray();
        Check(rows.Length==1&&rows[0].Caption=="Stop Sparring","remote menu offers stop");
        var stop=Send(new StopSparCommand(a){Tick=world.Tick},p2.Id);
        Check(gate.Admit(world,stop,out admitted)==CommandVerdict.Accepted,"other participant's player may stop");
        world.Commands.Enqueue(admitted);long tick=world.Tick;world.ApplyPausedInterfaceCommands();
        Check(world.Tick==tick&&system.Fighters.Count==0,"stop works while paused");
        Multiplayer.Accept(Roundtrip());Check(Multiplayer.View!.Opponents.Count==0,"client clears ended spar");
        Console.WriteLine("PASS: replicated client stop menu and either participant stopping, including while paused");

        typeof(CharacterSnapshot).GetProperty("Faction")!.SetValue(target,1);
        typeof(CharacterSnapshot).GetProperty("Body")!.SetValue(target,new BodyStatus(1,1,1,false,false));
        var lead=new CharacterSnapshot(a,null,default,0,[]);
        typeof(CharacterSnapshot).GetProperty("Faction")!.SetValue(lead,1);
        SparringMod.Shown=new WorldSnapshot(world.Tick,[lead,target]) { Viewer=new SeatView { Faction=1 } };
        Check(SparringMod.Rows(context).Any(r=>r.Caption=="Spar"),"same-faction players retain direct spar menu");
        typeof(CharacterSnapshot).GetProperty("Faction")!.SetValue(target,2);
        Check(!SparringMod.Rows(context).Any(r=>r.Caption=="Spar"),"other clans use native spar offers without duplicate Spar");
        SparringMod.Shown=null;
        Check(!SparringMod.Rows(context).Any(r=>r.Caption=="Spar"),"no direct spar before client snapshot arrives");
        Console.WriteLine("PASS: direct spar menu is restricted to viewer faction");

        var teams=Send(new TeamSparCommand([a,c],[b]){Tick=world.Tick},p1.Id);
        Check(gate.Admit(world,teams,out admitted)==CommandVerdict.Accepted,"team request admitted");
        world.Commands.Enqueue(admitted);world.ApplyPausedInterfaceCommands();
        Check(system.Fighters.Count==3,"team spar starts");
        Multiplayer.Accept(Roundtrip());
        Check(Multiplayer.View!.TeamOpponents[a].SequenceEqual(new[]{b})&&Multiplayer.View.TeamOpponents[b].Length==2,"team rosters replicated");
        Console.WriteLine("PASS: team spar transport/start and replicated team membership");

        system.Inputs(world,[new StopSparCommand(a){Tick=world.Tick,Seat=p1.Id}]);
        var auto=Send(new AutoSparCommand([a,b,c]){Tick=world.Tick},p1.Id);
        Check(gate.Admit(world,auto,out admitted)==CommandVerdict.Accepted,"automatic teams allow same-faction players");
        world.Commands.Enqueue(admitted);world.ApplyPausedInterfaceCommands();
        Check(system.Fighters.Count==3,"automatic team spar starts while paused");
        Check(gate.Admit(world,Send(new AutoSparCommand([a,enemy]){Tick=world.Tick},p1.Id),out _)!=CommandVerdict.Accepted,"automatic spar excludes other factions");
        var balanced=AutoSpar.Balance(new[]{(new CharacterId(100,0),100f),(new CharacterId(101,0),90f),
            (new CharacterId(102,0),50f),(new CharacterId(103,0),20f),(new CharacterId(104,0),10f)});
        Check(balanced.A.Length==3&&balanced.B.Length==2&&balanced.A.Contains(new CharacterId(104,0)),"odd fighter joins weaker team");
        Console.WriteLine("PASS: automatic team transport, paused start, faction permissions and odd fighter balancing");
        SquadsSparButton.Install(new HarmonyLib.Harmony("sparring.squads-compatibility-check"));
        var canvasType=typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.Kit.KitCanvas",true)!;
        var button=canvasType.GetMethod("ForgedButton")!;
        var buttonArgs=SquadsSparButton.WithOptionalDefaults(button,1UL,new Meitou.Data.Ui.UiRect(0,0,132,40),"Spar",false,false,false,12f,true,"tip");
        Check(buttonArgs.Length==button.GetParameters().Length,"reflected button receives every installed parameter");
        for(int i=9;i<buttonArgs.Length;i++) Check(Equals(buttonArgs[i],button.GetParameters()[i].DefaultValue),"new optional button argument uses engine default");
        Console.WriteLine("PASS: Squads button reflection supplies optional arguments from installed engine signature");
        var stops=SquadsSparButton.StopOrders([a,b,a],world.Tick);
        Check(stops.Length==2 && stops[0].Who==a && stops[1].Who==b && stops.All(c=>c.Tick==world.Tick),
            "Squads stop button queues one current-tick stop per selected fighter");
        Check(SquadsSparButton.StopOrders([],world.Tick).Length==0,"empty selection queues no stops");
        Check(SquadsSparButton.CanStop([a],system.ApiView),"Stop enabled for a selected active fighter");
        Check(!SquadsSparButton.CanStop([enemy],system.ApiView) && !SquadsSparButton.CanStop([],system.ApiView),
            "Stop disabled for idle or empty selection");
        Check(!SquadsSparButton.CanStop([a],SparSystem.SparApiView.Empty),"Stop disabled when nobody is sparring");
        Console.WriteLine("PASS: Squads stop selection uses existing multiplayer stop commands");
    }
}

