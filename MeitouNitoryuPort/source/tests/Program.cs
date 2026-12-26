using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Meitou.Nitoryu;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Ui;
using Meitou.Data.Gameplay.Combat;
using Meitou.Game.Ui;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Network;
using Meitou.Simulation.Population;
using Meitou.Simulation.Replication;

static class Program
{
    static void Main()
    {
        AssemblyLoadContext.Default.Resolving += (_, n) =>
        {
            string path=Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!,n.Name+".dll");
            return File.Exists(path)?AssemblyLoadContext.Default.LoadFromAssemblyPath(path):null;
        };
        Run();
    }
    static void Check(bool ok,string detail) { if(!ok) throw new Exception(detail); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        var id=new CharacterId(3,4);
        var pose=new PoseRequest {Tick=99,Mode=PoseMode.Twin,Mirrors=true,Armed=true,Moving=true,Running=true,
            Speed=3,RunSpeed=7,RunSeconds=2,Foreign=true,Rank=4,RunStance=2,AttackClip=3,Progress=0.4f,ProgressRate=2,
            Clip=5,ClipSeq=6,ClipAge=0.7f,ClipMode=PoseMode.Swap,YieldSeq=9,ParryAge=0.1f,ParryTick=98,Reaction=1,Down=true};
        var entry=new NitoryuViewEntry(id,new ButtonState(true,true,true,false),new SecondBlade("test-blade",true,false,true,95),pose,
            new PaneInfo(50,1,1,0,65,3,70,1.2f,2,true,true,3,4),new MarkState(.5f,true,2,false,id,true,true),new HeldView(2,false),new SheathView("main",true));
        var view=new NitoryuView(99,[entry]);
        using var stream=new MemoryStream();
        var display=new Multiplayer.DisplayCodec();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) display.Write(writer,view);
        stream.Position=0; var decoded=display.Read(new BinaryReader(stream));
        Check(decoded.Tick==99 && decoded.Characters.SequenceEqual(view.Characters),"all network display fields round-trip");
        ReplicaDisplay.Accept(decoded);
        Check(InventoryButtons.States[id].On && PoseRequests.Visible[id]==pose && StatsPane.Visible[id]==entry.Pane,"replica controls/pose/stat state");
        Check(ReplicaDisplay.Blades![id]==entry.Blade && Marks.Current.States[id]==entry.Mark,"second blade and marks on replica");
        ReplicaDisplay.Accept(new NitoryuView(100,[]));
        Check(InventoryButtons.States.Count==0 && PoseRequests.Visible.Count==0,"removed character state cleared");
        ReplicaDisplay.Accept(null);
        Console.WriteLine($"PASS: binary snapshot round-trip and client state, including poses/blades/marks; {stream.Length} bytes for a fully populated character");

        var mods=new ModCommands();
        mods.Add(ModCommandType.Of("dxseba.nitoryu","toggle-dual",new Multiplayer.DualCodec(),(w,c)=>Multiplayer.MayOrder(w,c,c.Characters)));
        mods.Add(ModCommandType.Of("dxseba.nitoryu","toggle-any-weapon",new Multiplayer.AnyCodec(),(w,c)=>Multiplayer.MayOrder(w,c,[c.Character])));
        var wire=new CommandWire(mods);
        SimCommand Send(SimCommand command,int seat)
        {
            using var writer=new WireWriter(); wire.Encode(writer,command);
            var reader=new WireReader(); reader.Reset(writer.Written.ToArray());
            Check(wire.TryDecode(reader,seat,out var read,out var error),error??"command decode");
            return read!;
        }
        var read=Send(new ToggleDualOrder([id]){Tick=123,Seat=99},2);
        Check(read is ToggleDualOrder d && d.Characters.SequenceEqual(new[]{id}) && read.Seat==2 && read.Tick==123,"dual command sender identity");
        Check(Send(new ToggleAnyWeaponOrder(id){Tick=123},2) is ToggleAnyWeaponOrder a && a.Character==id,"any-weapon command");
        Console.WriteLine("PASS: both commands cross actual CommandWire; the connection assigns sender seat");

        var db=new GameDatabase();
        var weaponRecord=new FcsRecord{StringId="test-katana",Name="Test Katana",Flags=0x10,RecordType=FcsRecordType.Weapon};
        weaponRecord.Filenames["bare sword"]="test.mesh";
        var file=new FcsFile(); file.Records.Add(weaponRecord); db.Apply(file,"fixture.mod");
        var data=PopulationData.Create(db,[]);
        var config=NitoryuConfig.Load(db,null,_=>{}); var settings=new NitoryuSettings();
        Check(ArmsHook.Install(new HarmonyLib.Harmony("nitoryu.pose-compatibility-check"),config),
            "actual renderer pose hooks install without removed layer fields");
        var lanes=typeof(Meitou.Data.Characters.PoseScratch).Assembly.GetType("Meitou.Data.Characters.BoneLanes",true)!;
        int packedSize=(int)lanes.GetMethod("SizeOf")!.Invoke(null,[17])!;
        var packed=new float[packedSize];
        var rotations=Enumerable.Repeat(System.Numerics.Quaternion.Identity,17).ToArray();
        var positions=Enumerable.Range(0,17).Select(i=>new System.Numerics.Vector3(i,i+1,i+2)).ToArray();
        PackedPoseBridge.Write(packed,rotations,positions);
        var unpacked=PackedPoseBridge.Read(packed,17);
        Check(unpacked.Positions.SequenceEqual(positions)&&unpacked.Rotations.SequenceEqual(rotations),
            "current packed bone transforms round-trip across a lane boundary");        var fakeRenderer=new PreparationRenderer();
        var fakeLook=(Meitou.Data.Characters.CharacterAppearance)RuntimeHelpers.GetUninitializedObject(typeof(Meitou.Data.Characters.CharacterAppearance));
        OffHandLook.BindRenderer(typeof(PreparationRenderer));
        Check(!OffHandLook.Prepared(fakeRenderer,fakeLook),"not-yet-loaded second blade waits");
        fakeRenderer._content.Ready=true;
        Check(OffHandLook.Prepared(fakeRenderer,fakeLook) && fakeRenderer._content.Urgent && fakeRenderer.Warms==0,
            "prepared second blade becomes drawable before GPU upload with optional Fetched arguments");
        var rendererType=typeof(UiHost).Assembly.GetType("Meitou.Game.Rendering.Characters.CharacterRenderer",true)!;
        OffHandLook.BindRenderer(rendererType);
        Check(typeof(OffHandLook).GetField("s_fetched",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null) is MethodInfo,
            "actual current Fetched signature resolves");
        Console.WriteLine("PASS: pose hook installation and second-blade preparation transition");        var text=NitoryuText.Load(null,"en","en",_=>{}); var bridge=new SettingsBridge(settings,config); bridge.Seed();
        var session=new NitoryuSession(config,new Pairs(db,data.Combat,config),new NpcRules(db,config),
            new ModSkill("nitoryu.ambidexterity","Dual Wielding",SkillColumn.Weapons){Start=-1},default,data,db,settings,_=>{},(s,_)=>s,text,bridge);
        var system=new NitoryuSystem(session);
        using var world=new World(new WorldSettings{Seed=7,PublishSnapshots=false},new OpenGroundWalkability((_,_)=>300),[system]);
        world.Player.Faction=1;
        var addFaction=typeof(Meitou.Simulation.Player.PlayerRoster).GetMethod("AddFaction",BindingFlags.Instance|BindingFlags.NonPublic)!;
        addFaction.Invoke(world.Players,[2]);
        var addSeat=typeof(Meitou.Simulation.Player.PlayerRoster).GetMethod("AddSeat",BindingFlags.Instance|BindingFlags.NonPublic,null,
            [typeof(Meitou.Simulation.Player.PlayerFaction),typeof(string),typeof(string)],null)!;
        var seat=(Meitou.Simulation.Player.PlayerSeat)addSeat.Invoke(world.Players,[world.Players.Seat(0)!.Faction,"co-op-player","Friend"])!;
        var race=new RaceData();
        CharacterId Spawn(int faction) => world.Characters.Spawn(new CharacterHot(),new CharacterCold{IsPlayer=true,Faction=faction,Race=race,
            Stats=new CharacterStats(),Medical=MedicalState.Create(race,50),Fighter=new Fighter(null)},0);
        var actor=Spawn(1); var other=Spawn(2);
        var weaponData=new WeaponData{StringId="test-katana",SkillCategory=0,Length=50};
        world.Characters.Cold(actor.Slot)!.Fighter=new Fighter(new WeaponInstance(weaponData,default)) {BackWeapon=new WeaponInstance(weaponData,default)};
        var off=(ToggleDualOrder)Send(new ToggleDualOrder([actor]){Tick=0},0);
        Check(Multiplayer.MayOrder(world,off,off.Characters),"own character allowed");
        Check(!Multiplayer.MayOrder(world,new ToggleDualOrder([other]){Tick=0},[other]),"other faction refused");
        Check(!Multiplayer.MayOrder(world,new ToggleDualOrder([actor,actor]){Tick=0},[actor,actor]),"duplicate IDs refused");
        var remote=(ToggleDualOrder)Send(off,seat.Id);
        Check(new CommandGate(wire).Admit(world,remote,out _)==CommandVerdict.Accepted,"shared-faction client accepted by server gate");
        system.Inputs(world,[off]); system.Schedule(world);
        Check(world.SaveFields.Bool(actor,Meitou.Simulation.Saving.CharacterSaveRecord.Stats,"nitoryu dual off")==true,"server persists stance off");
        system.Inputs(world,[off]); system.Schedule(world);
        Check(world.SaveFields.Bool(actor,Meitou.Simulation.Saving.CharacterSaveRecord.Stats,"nitoryu dual off")==false,"server persists stance on");
        var any=(ToggleAnyWeaponOrder)Send(new ToggleAnyWeaponOrder(actor){Tick=0},0);
        system.Inputs(world,[any]); system.Schedule(world);
        Check(world.SaveFields.Bool(actor,Meitou.Simulation.Saving.CharacterSaveRecord.Stats,"nitoryu any weapon")==true,"any weapon persists");
        Console.WriteLine("PASS: real Nitoryu system applies and persists both toggles, validates ownership and rejects duplicate actors");

        InventoryButtonBounds.Install(new HarmonyLib.Harmony("nitoryu.nue-layout-check"));
        var shiftedSlot = new UiRect(400,200,330,66);
        var clippedSlot = InventoryButtonBounds.Fit(shiftedSlot,new UiRect(0,0,600,700),new UiRect(0,0,600,700));
        Check(clippedSlot.X==400 && clippedSlot.Width==200 && clippedSlot.Height==66,
            "right-shifted NUE-style slot uses visible width instead of clipped grid edge");
        Check(InventoryButtonBounds.Fit(new UiRect(10,20,330,66),null,null).Width==330,
            "unclipped vanilla slot keeps full width");
        Console.WriteLine("PASS: native screen hook resolves and final slot geometry respects clipping");
        // Build and click the real inventory control with no client simulation.
        var inventory=new InventoryButtons(session,"H:/_steam-library-m2-d/steamapps/workshop/content/233860/3812165089");
        SimCommand? queued=null;
        var character=new CharacterSnapshot(actor,null,default,0,[]);
        typeof(CharacterSnapshot).GetProperty("IsPlayer")!.SetValue(character,true);
        var viewType=typeof(UiScreenContext).Assembly.GetType("Meitou.Game.Ui.ScreenView",true)!;
        var screen=Activator.CreateInstance(viewType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,
            ["inventory","inventory",character,null,null,null,(Func<long>)(()=>world.Tick),(Action<SimCommand>)(c=>queued=c)],null)!;
        var context=(UiScreenContext)typeof(UiScreenContext).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single()
            .Invoke([screen,"back",new UiRect(0,0,330,66),null,null,character,null]);
        var build=typeof(InventoryButtons).GetMethod("Build",BindingFlags.Instance|BindingFlags.NonPublic)!;
        var press=typeof(InventoryButtons).GetMethod("Press",BindingFlags.Instance|BindingFlags.NonPublic)!;
        void Present()
        {
            var packet=(NitoryuView)system.Publish(world);
            using var bytes=new MemoryStream();
            using(var output=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true)) display.Write(output,packet);
            bytes.Position=0; ReplicaDisplay.Accept(display.Read(new BinaryReader(bytes)));
        }
        string Icon()
        {
            var node=(UiNode?)build.Invoke(inventory,[context]);
            Check(node is not null,"inventory root exists on client");
            var button=node!.Children.Single(n=>n.Id=="nitoryu-dual");
            Check(node.Children.Count==2 && node.Children[1].Id=="nitoryu-any","both controls stay visible together");
            Check(node.Children[0].Placement.Left==284 && node.Children[1].Placement.Left==308,"buttons use slot width with a two-pixel gap");
            Check(button.Kind==UiNodeKind.Button,"toggle is an actual button");
            var image=button.Children.Single().Image;
            Check(image is not null && File.Exists(image),"original Nitoryu icon resolves");
            return image!;
        }
        Present();
        var nueSlot=new UiRect(400,200,80,60);
        var nueControls=new List<UiControl>{
            new("Root","Window",new UiRect(0,0,1200,900),"","","",true,new Dictionary<string,string>(),default),
            new("back","Widget",nueSlot,"","","",true,new Dictionary<string,string>{{"NuePrimaryRow","0"}},default,Clip:nueSlot),
            new("lbWeapon1_2","TextBox",new UiRect(400,282,80,18),"","","",true,new Dictionary<string,string>(),default)
        };
        typeof(InventoryButtonBounds).GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,["inventory",nueControls]);
        InventoryButtonBounds.ReserveRow(nueControls,22);
        typeof(InventoryButtonBounds).GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,["inventory",nueControls]);
        var nueContext=(UiScreenContext)typeof(UiScreenContext).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single()
            .Invoke([screen,"back",nueSlot,null,null,character,null]);
        var nueButtons=(UiNode)build.Invoke(inventory,[nueContext])!;
        Check(nueButtons.Children.Count==2 && nueButtons.Placement.Top==61 && nueButtons.Children[0].Placement.Left==17
            && nueButtons.Children[1].Placement.Left==41,"NUE buttons centered below Primary I within the gap before Primary II");
        typeof(InventoryButtonBounds).GetMethod("Clear",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,null);
        Check(Icon().EndsWith("Nitoryu_two_blades.png"),"vanilla layout unchanged after NUE build");
        settings.UiButtonSize=40;
        var larger=(UiNode)build.Invoke(inventory,[context])!;
        Check(larger.Children.All(n => n.Placement.Width==40 && n.Placement.Height==40),"local button size applies immediately without a simulation tick");
        InventoryButtonBounds.ReserveRow(nueControls,40);
        Check(nueControls.Single(c=>c.Name=="lbWeapon1_2").Bounds.Y>=302,"NUE reserves space for the larger button row");
        settings.UiButtonSize=22;
        foreach(bool wantOn in new[]{false,true})
        {
            press.Invoke(inventory,[new UiActionContext(null!,actor.Slot+"."+actor.Generation),false]);
            Check(queued is ToggleDualOrder,"inventory click enqueues stance request");
            var inbound=Send(queued!,seat.Id);
            Check(new CommandGate(wire).Admit(world,inbound,out var admitted)==CommandVerdict.Accepted,"UI command admitted for co-op client");
            system.Inputs(world,[admitted]); system.Schedule(world); Present();
            Check(Icon().EndsWith(wantOn?"Nitoryu_two_blades.png":"Nitoryu_one_blade.png"),"icon follows server-confirmed stance");
            Check(world.SaveFields.Bool(actor,Meitou.Simulation.Saving.CharacterSaveRecord.Stats,"nitoryu dual off")==!wantOn,"click changes saved authoritative stance");
        }
        Console.WriteLine("PASS: real inventory icon/button -> authenticated client command -> server toggle -> binary snapshot -> correct icon, off and on");
        long pausedTick=world.Tick;
        world.Commands.Enqueue(new ToggleDualOrder([actor]){Tick=pausedTick,Seat=seat.Id});
        world.ApplyPausedInterfaceCommands(); Present();
        Check(world.Tick==pausedTick && world.SaveFields.Bool(actor,Meitou.Simulation.Saving.CharacterSaveRecord.Stats,"nitoryu dual off")==true,
            "paused server toggles without advancing simulation");
        Check(Icon().EndsWith("Nitoryu_one_blade.png"),"paused toggle icon replicated");
        Console.WriteLine("PASS: paused-world toggle is applied and published without advancing time");
        foreach (bool on in new[]{false,true}) foreach (bool anyOn in new[]{false,true})
        {
            ReplicaDisplay.Accept(new NitoryuView(world.Tick,[new NitoryuViewEntry(actor,new ButtonState(false,on,false,anyOn),null,null,null,null,null,null)]));
            var group=(UiNode)build.Invoke(inventory,[context])!;
            Check(group.Children.Count==2,"both buttons remain present without an eligible pair, for every toggle combination");
        }
        Console.WriteLine("PASS: both controls stay visible at the full slot edge for all four toggle combinations");
    }
}

sealed class PreparationRenderer
{
    public readonly PreparationContent _content=new();
    public int Warms;
    public bool IsPrepared(Meitou.Data.Characters.CharacterAppearance look)=>false;
    public void Warm(Meitou.Data.Characters.CharacterAppearance look,bool urgent,bool close)=>Warms++;
}
sealed class PreparationContent
{
    public bool Ready,Urgent;
    public bool Fetched(Meitou.Data.Characters.CharacterAppearance look,bool urgent=false,bool withHair=false)
    { Urgent=urgent;return Ready; }
}