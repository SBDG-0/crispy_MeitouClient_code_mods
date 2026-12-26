using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Numerics;
using Meitou.SkillLevelUpInfo;
using Meitou.Simulation;
using Meitou.Game.Ui;
static class Program {
static void Main(){AssemblyLoadContext.Default.Resolving+=(_,n)=>{string p=Path.Combine(Environment.GetEnvironmentVariable("MEITOU_RUNTIME")!,n.Name+".dll");return File.Exists(p)?AssemblyLoadContext.Default.LoadFromAssemblyPath(p):null;};Run();}
static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS: "+name);}
[MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
var state=new SkillState();state.Observe(23.995f,24.01f,0);Check(state.Take(0,100,60)==2,"whole level appears immediately");
state=new SkillState();state.Observe(20,20.02f,0);Check(state.Take(.5,1,1)==0&&state.Take(1,1,1)==1,"fractional XP waits for collection interval");
state.Observe(20.02f,19,2);Check(state.Take(3,0,.1f)==0,"decreases do not notify");
state=new SkillState();state.Observe(10,10.02f,0);Check(state.Take(2,1,1,false)==0&&state.Pending>0,"cooldown keeps accumulated XP instead of dropping it");state.Observe(10.02f,10.05f,2);Check(state.Take(3,1,1)==1,"cooldown releases combined XP after the gap");
state=new SkillState();state.Observe(10.99f,11.01f,0);Check(state.Take(0,100,60,false)==2,"gold level-up bypasses blue cooldown");
var feed=new GainFeed("world",[new(1,new CharacterId(3,1),2,23.9f,24.1f)]);var codec=new GainCodec();using var stream=new MemoryStream();using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))codec.Write(writer,feed);stream.Position=0;var copy=codec.Read(new BinaryReader(stream));Check(copy.World==feed.World&&copy.Changes.SequenceEqual(feed.Changes),"multiplayer gain feed round-trips");
var defaults=new DisplaySettings();Check(defaults.FloatingLabels&&defaults.LevelUpLabels&&defaults.MinPercent==5&&defaults.AnnounceEverySeconds==5&&defaults.XpTextCooldown==10,"blue XP stays enabled with quieter defaults");
var settings=new DisplaySettings();var display=new Display(settings,_=>{});
var native=NativeFloaterRenderer.Control(new(1,"Athletics 24",true,new Vector2(100,200),.8f,1),1);
Check(native.Type=="TextBox"&&native.Bounds.X==100&&native.Properties["FontName"]=="Kenshi_FloaterFont_Medium"&&native.Pickable==false,"same raw TextBox/font path as damage numbers");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var id=new CharacterId(3,1);((HashSet<CharacterId>)typeof(Display).GetField("_controlled",flags)!.GetValue(display)!).Add(id);
((Dictionary<CharacterId,CharacterSnapshot>)typeof(Display).GetField("_characters",flags)!.GetValue(display)!).Add(id,new CharacterSnapshot(id,null,default,0,[]));
var labels=(List<FloatingLabel>)typeof(Display).GetField("_labels",flags)!.GetValue(display)!;labels.Add(new(1,id,"Athletics 24",true,0));labels.Add(new(2,id,"+3% Athletics",false,0));
long stamp=System.Diagnostics.Stopwatch.Frequency;display.AdvanceLabels(stamp,1);display.AdvanceLabels(stamp*2,1);
var drawn=display.PrepareDraws(_=>new Vector3(10,20,30),v=>new Vector2(v.X,v.Y),1).ToArray();
Check(drawn.Length==2&&drawn[0].At==new Vector2(10,34),"multiple labels use draw-time renderer position and native 4-unit rise");
display.AdvanceLabels(stamp*10,0);var paused=display.PrepareDraws(_=>new Vector3(10,20,30),v=>new Vector2(v.X,v.Y),1).ToArray();Check(paused[0].At==drawn[0].At&&paused[0].Fade==drawn[0].Fade,"pause freezes rise and fade");
var panned=display.PrepareDraws(_=>new Vector3(10,20,30),v=>new Vector2(v.X+123,v.Y+45),1).ToArray();Check(panned[0].At==paused[0].At+new Vector2(123,45),"camera changes use the current draw-pass projection");
display.AdvanceLabels(stamp*11,2);Check(display.PrepareDraws(_=>new Vector3(10,20,30),v=>new Vector2(v.X,v.Y),1).Count==0,"resume at fast speed advances native lifetime");
}
}


