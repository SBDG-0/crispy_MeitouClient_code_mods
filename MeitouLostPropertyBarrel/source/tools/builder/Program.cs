using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using Meitou.Data;
using Meitou.Data.Fcs;
static class Program {
static void Main(string[] args){AssemblyLoadContext.Default.Resolving+=(_,n)=>{string p=Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!,n.Name+".dll");return File.Exists(p)?AssemblyLoadContext.Default.LoadFromAssemblyPath(p):null;};Run(args);}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] args){
var db=new GameDatabase();foreach(var name in new[]{"gamedata.base","Newwworld.mod","Dialogue.mod","rebirth.mod"})db.Apply(FcsReader.ReadFile(Path.Combine(Environment.GetEnvironmentVariable("KENSHI_PATH")!,"data",name)),name);
foreach(var r in db.Records.Values.Where(r=>r.Type==FcsRecordType.Building&&(r.BaseName.Contains("General Storage",StringComparison.OrdinalIgnoreCase))))Console.WriteLine("TEMPLATE "+r.BaseName+" "+r.StringId);
var original=db.Find("654-gamedata.base")!;var template=db.Find("5193-TwoStorey.mod")!;var barrel=template.ToFcsRecord();
barrel.References["parts"]=original.ToFcsRecord().References["parts"];barrel.Instances.Clear();barrel.Instances.AddRange(original.ToFcsRecord().Instances);Console.WriteLine(original.BaseName+" "+original.StringId);
foreach(var p in new[]{"Bools","Floats","Ints","Strings","Filenames","References"})Console.WriteLine(p+": "+JsonSerializer.Serialize(typeof(FcsRecord).GetProperty(p)!.GetValue(barrel)));
if(args.Length==0)return;
barrel.Name="Lost Property Barrel";barrel.StringId="100-MeitouLostPropertyBarrel.mod";barrel.Id=100;barrel.Flags=0;
barrel.Bools["has inventory"]=true;barrel.Bools["is interior furniture"]=true;barrel.Bools["has lock"]=false;barrel.Bools["is feature"]=true;barrel.Bools["creates player town"]=false;barrel.Bools["is exterior furniture"]=true;
barrel.Ints["storage size width"]=22;barrel.Ints["storage size height"]=24;barrel.Ints["itemtype limit"]=4;barrel.Ints["power output"]=0;barrel.Ints["power capacity"]=0;
barrel.Floats["stackable bonus mult"]=25;barrel.Floats["scale"]=original.GetFloat("scale",1);
barrel.Strings["Description"]="Hippity hoppity, now it's legitimate property. Items deposited here lose their stolen ownership tag.";
barrel.Strings["building category"]="CAMPING";barrel.Strings["building group"]="";barrel.Strings["inventory content name"]="Lost Property";
barrel.References.Remove("limit inventory");barrel.References["functionality"]=[new("1518-gamedata.base",0,0,0)];

barrel.References["construction"]=[new("42317-changes_otto.mod",2,0,0)];barrel.Floats["build speed mult"]=20;barrel.Instances.AddRange(db.Find("882-gamedata.base")!.ToFcsRecord().Instances.Where(n=>n.Target=="1183-gamedata.base"&&!n.IsRemoved));

var research=new FcsRecord{RecordType=FcsRecordType.Research,Name="Item Storage",StringId="1886-gamedata.base",Flags=1};research.References["enable buildings"]=[new(barrel.StringId,0,0,0)];
var file=new FcsFile{FileType=FcsFileType.V17,Version=1,Author="SavageBulldog",Description="Lost Property Barrel: Hippity hoppity, now it's legitimate property.",NextId=101};file.Dependencies.Add("gamedata.base");file.Records.Add(barrel);file.Records.Add(research);Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0]))!);FcsWriter.WriteFile(file,args[0]);
var read=FcsReader.ReadFile(args[0]);if(read.Records.Count!=2||read.Records[0].StringId!=barrel.StringId)throw new Exception("Generated data failed to read back.");
Console.WriteLine("CREATED: "+args[0]+"; original parts "+string.Join(",",barrel.References["parts"].Select(r=>r.TargetStringId)));
}
}




