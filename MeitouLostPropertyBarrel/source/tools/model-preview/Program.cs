// Create an opt-in model preview without overwriting the packaged mod or game.
using Meitou.Data;
using Meitou.Data.Fcs;
using System.Text.Json;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
static class Program {
static void Main(string[] args) {
 AssemblyLoadContext.Default.Resolving += (_, name) => {
  var runtime = Environment.GetEnvironmentVariable("MEITOU_RUNTIME") ?? "";
  var path = Path.Combine(runtime, name.Name + ".dll");
  return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path)) : null;
 };
 Run(args);
}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] args) {
if(args.Length!=4)throw new ArgumentException("Usage: existing.mod KenshiDirectory exportedModelDirectory stagingModDirectory");
var input=Path.GetFullPath(args[0]);var game=Path.GetFullPath(args[1]);var model=Path.GetFullPath(args[2]);var output=Path.GetFullPath(args[3]);
var file=FcsReader.ReadFile(input);var building=file.Records.Single(r=>r.StringId=="100-MeitouLostPropertyBarrel.mod");
var options=new JsonSerializerOptions{IncludeFields=true};

var db=new GameDatabase();foreach(var name in new[]{"gamedata.base","Newwworld.mod","Dialogue.mod","rebirth.mod"})db.Apply(FcsReader.ReadFile(Path.Combine(game,"data",name)),name);

using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(model,"model_manifest.json")));
var beforeGameplay=Gameplay(building);building.References["parts"]=[];var index=0;
Directory.CreateDirectory(Path.Combine(output,"meshes"));
foreach(var item in manifest.RootElement.GetProperty("parts").EnumerateArray()){
 string name=item.GetProperty("material").GetString()!;string mesh=item.GetProperty("file").GetString()!;
 var material=db.Find("651-gamedata.base")!.ToFcsRecord();material.Id=200+index;material.StringId=$"{material.Id}-MeitouLostPropertyBarrel.mod";material.Name="Lost property "+name;material.Flags=0;
 material.Filenames["texture map"]=".\\"+item.GetProperty("texture_map").GetString()!.Replace('/','\\');
 material.Filenames["normal map"]=".\\"+item.GetProperty("normal_map").GetString()!.Replace('/','\\');
 var part=db.Find("653-gamedata.base")!.ToFcsRecord();part.Id=300+index;part.StringId=$"{part.Id}-MeitouLostPropertyBarrel.mod";part.Name="Lost property "+name;part.Flags=0;
 part.Filenames["phs or mesh"]=".\\mods\\MeitouLostPropertyBarrel\\"+mesh.Replace('/','\\');
 part.References["material"]=[new(material.StringId,0,100,0)];
 if(!item.GetProperty("barrel_collision").GetBoolean()){part.Filenames["xml collision"]="";part.Bools["passable"]=true;}
 file.Records.Add(material);file.Records.Add(part);building.References["parts"].Add(new(part.StringId,0,100,0));
 File.Copy(Path.Combine(model,mesh.Replace('/',Path.DirectorySeparatorChar)),Path.Combine(output,mesh.Replace('/',Path.DirectorySeparatorChar)),true);index++;
}
file.NextId=Math.Max(file.NextId,300+index);

string Gameplay(FcsRecord r)=>JsonSerializer.Serialize(new{r.Name,r.StringId,r.Bools,r.Floats,r.Ints,r.Strings,r.Filenames,r.Vector3S,r.Vector4S,r.Instances,References=r.References.Where(pair=>pair.Key!="parts").ToDictionary(pair=>pair.Key,pair=>pair.Value)},options);
if(beforeGameplay!=Gameplay(building))throw new Exception("Unexpected gameplay-record change");
var dest=Path.Combine(output,"MeitouLostPropertyBarrel.mod");if(string.Equals(dest,input,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Output must be a staging directory");
FcsWriter.WriteFile(file,dest);var check=FcsReader.ReadFile(dest);
if(check.Records.Single(r=>r.StringId==building.StringId).References["parts"].Count!=index)throw new Exception("Data write failed");
Console.WriteLine($"Ready: {dest}; {index} mesh parts; stable building ID and gameplay settings preserved.");

}
}
