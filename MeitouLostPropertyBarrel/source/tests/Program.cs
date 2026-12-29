using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;
using Meitou.Data.Fcs;
using Meitou.LostProperty;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;
static class Program{
static void Main(){AssemblyLoadContext.Default.Resolving+=(_,n)=>{string p=Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!,n.Name+".dll");return File.Exists(p)?AssemblyLoadContext.Default.LoadFromAssemblyPath(p):null;};Run();}
static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);Console.WriteLine("PASS: "+detail);}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
var settings=new BarrelSettings();
UniformCleaning.Install(new Harmony("sbdg.lostproperty.uniform.checks"),settings);
BarrelTransfers.Install(new Harmony("sbdg.lostproperty.checks"));
using var world=new World(new WorldSettings{Seed=7,PublishSnapshots=false},new OpenGroundWalkability((_,_)=>300),[]);world.Player.Faction=0;
typeof(PlayerRoster).GetMethod("AddFaction",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(world.Players,[1]);
Fixture Box(string id,string record,int owner,Inventory inventory){var fixture=new Fixture{Id=id,Building=id,Kind=FixtureKind.Container,RecordId=record,Owner=owner,Contents=inventory};((Dictionary<string,Fixture>)typeof(FixtureRegistry).GetField("_byId",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(world.Fixtures)!)[id]=fixture;return fixture;}
ItemInstance Item(int count,int stolen)=>new(){Record="test-item",Name="Goods",Type=FcsRecordType.Item,Width=1,Height=1,StackLimit=1,Quantity=count,Section="main",Quality=.75f,Charges=1,ModTag="keep",Mark=StolenMark.OfFaction(stolen)};
var production=(ProductionSystem)RuntimeHelpers.GetUninitializedObject(typeof(ProductionSystem));var put=typeof(ProductionSystem).GetMethod("PutInContainer",BindingFlags.NonPublic|BindingFlags.Instance)!;
void Deposit(Fixture fixture,Inventory source,ItemInstance item,int count=0){var cold=new CharacterCold{IsPlayer=true,Faction=1,Inventory=source};var token=new InventoryItemToken(source.Items.IndexOf(item),item.Record,item.Section,item.X,item.Y,item.Quantity,item.Quality){ModTag=item.ModTag};put.Invoke(production,[world,fixture,cold,new PutInMachine(CharacterId.None,token,fixture.Id,-1,-1,0,count){Tick=0}]);}

world.AddSystem(new BarrelDepositFilter());
var autoBarrel=Box("auto-barrel",BarrelTransfers.BuildingId,1,new Inventory(2,2));
var autoNormal=Box("auto-normal","1459-gamedata.base",1,new Inventory(2,2));
Check(world.StorageRank(CharacterId.None,autoBarrel.Id,StorageUse.Put,null)==StoragePriority.Forbidden,"engine storage search excludes barrel for automatic deposits");
Check(world.StorageRank(CharacterId.None,autoBarrel.Id,StorageUse.Take,null)!=StoragePriority.Forbidden,"automatic withdrawals remain allowed");
Check(world.StorageRank(CharacterId.None,autoNormal.Id,StorageUse.Put,null)!=StoragePriority.Forbidden,"other storage remains eligible for automatic deposits");
var storage=new Inventory(1,1){StackBonusMult=25};var fixture=Box("barrel",BarrelTransfers.BuildingId,1,storage);var clean=Item(24,-1);storage.Items.Add(clean);var source=new Inventory(8,10){StackBonusMult=25};var stolen=Item(5,9);source.Items.Add(stolen);
Deposit(fixture,source,stolen);Check(clean.Quantity==25&&clean.Mark==StolenMark.None&&stolen.Quantity==4&&stolen.StolenFrom==9,"partial deposit cleans and stacks transferred units; source leftovers stay stolen");Check(clean.Quality==.75f&&clean.ModTag=="keep"&&stolen.ModTag=="keep","item quality and unrelated metadata preserved");
Deposit(fixture,source,stolen);Check(stolen.Quantity==4&&stolen.StolenFrom==9&&clean.Quantity==25,"full storage refuses deposit without cleaning source");
var other=Box("normal","1459-gamedata.base",1,new Inventory(2,2){StackBonusMult=25});var ordinary=Item(2,9);source.Items.Add(ordinary);Deposit(other,source,ordinary);Check(other.Contents!.Items.Single().StolenFrom==9,"unrelated storage unchanged");
var fresh=Box("fresh",BarrelTransfers.BuildingId,1,new Inventory(2,2){StackBonusMult=25});var full=Item(2,9);source.Items.Add(full);Deposit(fresh,source,full);Check(fresh.Contents!.Items.Single().StolenFrom==-1&&!source.Items.Contains(full),"complete deposit is cleaned for a non-seat-zero faction");
var theft=typeof(World).Assembly.GetType("Meitou.Simulation.Player.HeldItemTheft")!;var markFor=theft.GetMethod("MarkFor",BindingFlags.NonPublic|BindingFlags.Static)!;var held=new HeldItem{Item=Item(1,9),From=ItemOwner.Nowhere,Section="main"};var mark=(StolenMark)markFor.Invoke(null,[world,world.Players.Seat(0)!,held,null,false,fresh.Id])!;Check(mark==StolenMark.None&&held.Item.StolenFrom==9,"drag chooses clean arriving mark without mutating held remainder");
var retrieved=new Inventory(8,10){StackBonusMult=25};Check(retrieved.Add(fresh.Contents.Items.Single())&&retrieved.Items.Single().Mark==StolenMark.None,"retrieved item retains clean ownership mark");
var uniformBox=Box("uniform",BarrelTransfers.BuildingId,1,new Inventory(1,1){StackBonusMult=25});
var uniformItem=Item(1,9);uniformItem.Uniform="test-faction";source.Items.Add(uniformItem);
Deposit(uniformBox,source,uniformItem);Check(uniformBox.Contents!.Items.Single().Uniform=="test-faction","uniform tags preserved by default");
uniformBox.Contents.Items.Clear();settings.RemoveUniformTags=true;
var uniformStack=Item(30,9);uniformStack.Uniform="test-faction";source.Items.Add(uniformStack);
Deposit(uniformBox,source,uniformStack);Check(uniformBox.Contents.Items.Single().Uniform==""&&uniformStack.Uniform=="test-faction"&&uniformStack.Quantity==5,"uniform cleaning only affects deposited units; leftovers retain uniform");
Deposit(uniformBox,source,uniformStack);Check(uniformStack.Uniform=="test-faction","refused deposit preserves uniform tag");
var ordinaryUniform=Item(1,9);ordinaryUniform.Uniform="test-faction";source.Items.Add(ordinaryUniform);
Deposit(other,source,ordinaryUniform);Check(ordinaryUniform.Uniform=="test-faction","uniform option does not affect other containers");
var dragItem=Item(1,9);dragItem.Uniform="test-faction";
var dragHeld=new HeldItem{Item=dragItem,From=ItemOwner.Nowhere,Section="main"};
markFor.Invoke(null,[world,world.Players.Seat(0)!,dragHeld,null,false,fresh.Id]);
Check(dragItem.Uniform=="","drag deposit clears the arriving uniform tag");
var restore=typeof(UniformCleaning).GetMethod("DragDone",BindingFlags.NonPublic|BindingFlags.Static)!;
restore.Invoke(null,[new UniformCleaning.DragState(world,dragItem,"test-faction",fresh.Id)]);
Check(dragItem.Uniform=="test-faction","drag leftovers or rejected placement retain the original uniform");
dragItem.Uniform="";fresh.Contents.Items.Add(dragItem);
restore.Invoke(null,[new UniformCleaning.DragState(world,dragItem,"test-faction",fresh.Id)]);
Check(dragItem.Uniform=="","completed drag deposit retains its cleaned uniform state");
settings.RemoveUniformTags=false;
var package=Environment.GetEnvironmentVariable("BARREL_PACKAGE")!;
var data=FcsReader.ReadFile(Path.Combine(package,"MeitouLostPropertyBarrel.mod"));
var b=data.Records.Single(r=>r.StringId==BarrelTransfers.BuildingId);
Check(b.Ints["storage size width"]==22&&b.Ints["storage size height"]==24&&b.Floats["stackable bonus mult"]==25&&b.References["functionality"].Single().TargetStringId=="1518-gamedata.base", "maintained FCS data retains resource storage, 22x24 grid and 25x stacking");
Check(b.References["construction"].Single().Value0==4,"maintained construction requires four Wooden Bowls");
Check(data.Records.Select(r=>r.StringId).Distinct().Count()==data.Records.Count,"model records have unique IDs");
Check(b.References["parts"].Count==9,"custom model has nine mesh parts");
foreach(var partRef in b.References["parts"]){
 var part=data.Records.Single(r=>r.StringId==partRef.TargetStringId);
 var mesh=part.Filenames["phs or mesh"].Replace('\\','/');
 const string prefix="./mods/MeitouLostPropertyBarrel/";
 Check(mesh.StartsWith(prefix,StringComparison.Ordinal)&&File.Exists(Path.Combine(package,mesh[prefix.Length..])),"referenced custom mesh is packaged: "+part.Name);
 var material=data.Records.Single(r=>r.StringId==part.References["material"].Single().TargetStringId);
 Check(material.Filenames["texture map"].Replace('\\','/').StartsWith("./data/",StringComparison.Ordinal),"material references installed Kenshi textures");
}
}
}







