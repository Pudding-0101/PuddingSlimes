// Compiled alongside src/SlimeForge.cs. Simulates gas delivery, reloads and interrupted playback.
using System;
enum SimHashes { Oxygen, Iron, Steel, CarbonDioxide }
class PrimaryElement {public float Temperature=495;}
class RanchStation {
 public bool active=true,ready;
 public bool IsRunning()=>active;
}
class RanchableMonitor {
 public class Instance {
  public RanchStation TargetRanchStation;
  public class Grooming {public bool running=false;public bool IsRunning()=>running;}
  public Grooming States=new Grooming();
  public bool ShouldGoGetRanched()=>TargetRanchStation!=null&&TargetRanchStation.IsRunning()&&TargetRanchStation.ready;
 }
}
class SolidConsumerMonitor {public class Instance {public object targetEdible;}}
class Entity {
 public int instance;
 public int GetInstanceID()=>instance;
 public RanchableMonitor.Instance monitor;
 public SolidConsumerMonitor.Instance food=new SolidConsumerMonitor.Instance();
 public T GetSMI<T>() where T:class=>monitor as T ?? food as T;
 public int GetPosition()=>1;
}
class CreatureBrain {}
class Controller {
 public float frame;
 public class Clip {public string name="smelt_full";}
 public Clip CurrentAnim=new Clip();
 public void SetPositionPercent(float f){if(f<0||f>=1||float.IsNaN(f))throw new Exception("bad frame");frame=f;}
}
abstract class PathFinderQuery {public abstract bool IsMatch(int cell,int parent,int cost);}
class GameClock {
 public static GameClock Instance=new GameClock();
 public float time;
 public float GetTime()=>time;
}
class CavityInfo {
 public System.Collections.Generic.List<int> cells=new System.Collections.Generic.List<int>();
 public bool dirty=false;
 public CavityInfo GetCavityForCell(int cell)=>this;
}
class Navigator {
 public static int[] path=new[]{0};
 public static object NavState=new object();
 public object NavGrid=>NavState;
 public static int scans;
 public int GetNavigationCost(int cell)=>Array.IndexOf(path,cell);
 public void RunQuery(PathFinderQuery query){
  scans++;
  int cost=0;
  foreach(int c in path)if(query.IsMatch(c,c,++cost))break;
 }
}
class Grid {
 public const int WidthInCells=32;
 public static int here;
 public static bool IsWorldValidCell(int c)=>c>=0 && c<256;
 public static int PosToCell(Entity g)=>here;
 public static float[] Temperature=new float[256],Mass=new float[256];
 public static bool[] Solid=new bool[256];
 public static int[] WorldIdx=new int[256];
 public static Elem[] Element=new Elem[256];
 static Grid(){for(int i=0;i<256;i++){Temperature[i]=500;Element[i]=new Elem();}Mass[0]=9;}
 public class Elem {public SimHashes id=SimHashes.Oxygen;}
}
class CellEventLogger {public static CellEventLogger Instance=new CellEventLogger();public int ElementEmitted=1;}
class Trace {
 public static float iron,steel,co2,o2,used;public static int anim,requests;
 public static void Reset(){requests=0;iron=steel=co2=o2=used=0;anim=0;}
}
class ElementLoader {
 public static ElementLoader FindElementByHash(SimHashes e)=>new ElementLoader{id=e};
 SimHashes id;public ElementLoader substance=>this;
 public void SpawnResource(int pos,float m,float t,byte disease,int n){
  if(id==SimHashes.Steel)Trace.steel+=m;
  else if(id==SimHashes.Iron)Trace.iron+=m;
  else throw new Exception();
 }
}
class Game {
 public static class BrainScheduler {public static void PrioritizeBrain(CreatureBrain brain){Trace.requests++;}}
 public CavityInfo roomProber;
 public static Game Instance=new Game();public Game massConsumedCallbackManager=>this;
 public Action<Game,object> cb; public float mass;public int index=0;
 public Game Add(Action<Game,object> a,object o,string id){cb=a;return this;}
}
class SimMessages {
 public static bool delayed=false;
 public static float portion=1;
 public static int source;
 public static void ConsumeMass(int c,SimHashes e,float m,byte width,byte height,int idx){
  if(width!=1 || height!=1)throw new Exception();
  ConsumeMass(c,e,m,1,idx);
 }
 public static void ConsumeMass(int c,SimHashes e,float m,byte r,int idx){
  source=c;
  if(e!=SimHashes.Oxygen || m<=0)throw new Exception();
  var g=Game.Instance;g.mass=m*portion;Trace.used+=g.mass;if(!delayed)g.cb(g,null);
 }
 public static void AddRemoveSubstance(int c,SimHashes e,int k,float kg,float t,byte d,int n){
  if(e==SimHashes.Oxygen)Trace.o2+=kg;
  else if(e==SimHashes.CarbonDioxide)Trace.co2+=kg;
  else throw new Exception();
 }
}
namespace Pudding.Slimes {
public sealed partial class SlimeLife {
 float batch,oxygen,queued;
 bool NeedsMeal;
 bool pending,baby,deathStarted=false,paid=false,Held=false,Splitting=false;
 Controller anim=new Controller();
 Entity transform=new Entity(),gameObject=new Entity();
 T GetComponent<T>()where T:new()=>new T();
 static int n;
 static void Eq(float actual,float reference){if(Math.Abs(actual-reference)>.0001f){Console.WriteLine("Failure "+n+" "+actual+" != "+reference);throw new Exception(actual+" != "+reference);}n++;}
 void Tick(int count=1){
  for(int i=0;i<count;i++){
    Forge(Grid.here,.2f);
    if(!forging && CanForge){StartForging();Trace.anim++;}
    for(int j=0;j<6 && forging;j++){
      if(!AdvanceForging(1f/30)) StopForging();
      if(anim.frame>ForgeProgress+.0001f)throw new Exception("frame ahead");
    }
  }
 }
 static void TraceSample(){
  Trace.Reset();
  var adult=new SlimeLife{queued=100};
  {
   float previous=0;
   for(int i=0;i<78*6;i++){
    Grid.Mass[0]=(i>=15*6 && i<23*6)?0:5;
    Grid.Temperature[0]=(i>=40*6 && i<48*6)?463.15f:493.15f;
    if(i%6==0){
     adult.Forge(0,.2f);
     if(!adult.forging && adult.CanForge) adult.StartForging();
    }
    if(adult.forging&&!adult.AdvanceForging(1f/30))adult.StopForging();
    if(adult.forging && (adult.anim.frame<previous || adult.anim.frame>adult.ForgeProgress+.0001f)) throw new Exception("invalid playback position");
    previous=adult.anim.frame;
   }
  }
  Eq(Trace.steel,88.5f);Eq(Trace.co2,5.5f);Eq(Trace.used,4f);Eq(Trace.iron,0);
  Trace.Reset();
 }
 static void Grooming(){
  Grid.Temperature[0]=500;Grid.Mass[0]=5;
  // Exercise the real dispatch predicate with both orderings of the gas callback.
  foreach(bool delayed in new[]{false,true})foreach(int step in new[]{1,20,49,50}){
   Trace.Reset();
   var station=new RanchStation();
   var monitor=new RanchableMonitor.Instance{TargetRanchStation=station};
   var a=new SlimeLife{queued=100};a.gameObject.monitor=monitor;
   a.Tick(step);Eq(a.forging?1:0,1); // booked, rancher has not arrived
   SimMessages.delayed=delayed;a.Forge(0,.2f);
   float consumed=Trace.used;
   station.ready=true;
   Eq(a.ForgeTask?1:0,0);Eq(a.CanForge?1:0,0);Eq(a.AdvanceForging(.033f)?1:0,0);
   a.EndForgeTask();
   if(delayed){Game.Instance.cb(Game.Instance,null);SimMessages.delayed=false;}
   Eq(a.oxygen,consumed);Eq(a.batch,100);Eq(a.pending?1:0,0);
   a.Tick(60);Eq(Trace.used,consumed);Eq(Trace.steel,0);
   station.ready=false;monitor.States.running=true;
   a.Tick(60);Eq(Trace.used,consumed);Eq(a.ForgeTask?1:0,0);
   monitor.States.running=false;
   a.Tick(110);Eq(Trace.used,4);Eq(Trace.steel,88.5f);Eq(Trace.iron,0);Eq(Trace.co2,5.5f);
   Eq(Trace.anim,consumed>=4?1:2);Eq(Trace.requests,consumed>=4?1:2);Eq(a.ForgeTask?1:0,0);
  }
  Trace.Reset();
  var target=new RanchStation{ready=true};
  var waiting=new SlimeLife{queued=100};
  waiting.gameObject.monitor=new RanchableMonitor.Instance{TargetRanchStation=target};
  Grid.Temperature[0]=300;waiting.Tick(25);Eq(waiting.queued,100);Eq(Trace.iron,0);
  Grid.Temperature[0]=500;target.active=false;waiting.Tick(11);Eq(Trace.used,.8f);
  target.active=true;waiting.Tick(8);Eq(Trace.used,.8f);Eq(waiting.forging?1:0,0);
  target.ready=false;waiting.Tick(65);Eq(Trace.used,4);Eq(Trace.steel,88.5f);Eq(Trace.co2,5.5f);
 }
 static void FeedDuringSteel(){
  Trace.Reset();Grid.here=0;Grid.Temperature[0]=500;Grid.Mass[0]=5;
  var a=new SlimeLife{queued=100};a.Tick(11);Eq(Trace.used,.8f);
  a.NeedsMeal=true;a.gameObject.food.targetEdible=new object();
  Eq(a.AdvanceForging(.033f)?1:0,0);Eq(a.ForgeTask?1:0,0);a.EndForgeTask();
  a.Tick(80);Eq(Trace.used,.8f);Eq(a.batch,100);
  a.queued+=10;a.gameObject.food.targetEdible=null;Grid.Mass[0]=0;
  a.Tick(100);Eq(a.ForgeTask?1:0,0);Eq(Trace.iron,0);Eq(a.queued,10);
  Grid.Mass[0]=5;a.Tick(120);Eq(Trace.steel,97.35f);Eq(Trace.used,4.4f);Eq(Trace.co2,6.05f);
  Trace.Reset();Grid.Mass[0]=0;
  var b=new SlimeLife{batch=100,oxygen=1};
  Eq(b.ForgeTask?1:0,1);b.NeedsMeal=true;Eq(b.ForgeTask?1:0,0);
  b.oxygenStand=0;Grid.Mass[0]=5;b.gameObject.food.targetEdible=new object();
  Eq(b.ForgeTask?1:0,0);Eq(b.CanForge?1:0,0);
  b.NeedsMeal=false;b.Tick(70);Eq(Trace.steel,88.5f);Eq(Trace.used,3);
  Trace.Reset();
 }
 static void Cross(){
  Grid.here=100;
  foreach(int delta in new[]{0,-32,32,-1,1}){
   Trace.Reset();Grid.Mass[100+delta]=5;
   var a=new SlimeLife{queued=100};a.Tick(2);
   Eq(Trace.used,.08f);Eq(SimMessages.source,100+delta);
   Grid.Mass[100+delta]=0;
  }
  Grid.Mass[133]=9;Grid.Mass[101]=5;Grid.Temperature[101]=473.15f;
  Grid.Mass[99]=4;Grid.WorldIdx[99]=1;
  Grid.Mass[68]=4;Grid.Solid[68]=true;
  Grid.Mass[132]=4;Grid.Element[132].id=SimHashes.CarbonDioxide;
  Eq(OxygenAt(100),-1);
  Grid.Mass[133]=Grid.Mass[101]=Grid.Mass[99]=Grid.Mass[68]=Grid.Mass[132]=0;
  Grid.Temperature[101]=500;Grid.WorldIdx[99]=0;Grid.Solid[68]=false;Grid.Element[132].id=SimHashes.Oxygen;
  Grid.Mass[95]=5;Eq(OxygenAt(96),-1);Grid.Mass[95]=0;
  Grid.Mass[105]=5;Grid.Mass[117]=5;
  Navigator.path=new int[129];
  for(int j=0;j<128;j++)Navigator.path[j]=100;
  Navigator.path[128]=104;Trace.Reset();
  var late=new SlimeLife{queued=100};late.Tick(1);Eq(late.OxygenStand,104);Eq(Trace.iron,0);
  Navigator.path=new[]{100,101,102,117};
  var far=new SlimeLife{queued=100};far.Tick(1);Eq(far.OxygenStand,117);Eq(Trace.iron,0);
  Navigator.path=new int[0];
  var deferred=new SlimeLife{queued=100};deferred.Tick(10);Eq(deferred.queued,100);Eq(Trace.iron,0);
  Navigator.path=new[]{100,101,102};Navigator.NavState=null;
  deferred.Tick(10);Eq(deferred.queued,100);Eq(Trace.iron,0);Navigator.NavState=new object();
  deferred.Tick(1);Eq(Trace.iron,0);
  Navigator.path=new[]{100,101,102,103,104};deferred.Tick(6);Eq(deferred.OxygenStand,104);Eq(Trace.iron,0);
  Navigator.path=new[]{100,101,102};Trace.Reset();
  var blocked=new SlimeLife{queued=100};blocked.Tick();Eq(Trace.iron,0);blocked.Tick(8);Eq(Trace.iron,90);Eq(Trace.used,0);
  Navigator.path=new[]{100,101,102,103,104,105};Trace.Reset();
  var b=new SlimeLife{queued=100};b.Tick(3);Eq(b.OxygenStand,104);Eq(Trace.used,0);Eq(Trace.iron,0);
  Eq(b.ForgeTask?1:0,1);Eq(b.CanForge?1:0,0);
  Grid.here=104;b.Tick(11);Eq(Trace.used,.8f);Eq(SimMessages.source,105);
  Grid.Mass[105]=0;b.Tick(10);Eq(b.ForgeTask?1:0,1);Eq(Trace.used,.8f);
  Grid.Mass[101]=4;Navigator.path=new[]{104,103,102,101};b.Tick(7);Eq(b.OxygenStand,102);
  b.EndForgeTask();b.Held=true;b.Tick(5);Eq(b.ForgeTask?1:0,0);Eq(Trace.used,.8f);
  b.Held=false;Grid.here=102;b.Tick(60);Eq(Trace.used,4);Eq(Trace.steel,88.5f);Eq(Trace.iron,0);
  Grid.Mass[101]=Grid.Mass[117]=0;Grid.here=0;Navigator.path=new[]{0};
 }
 static void Herd(){
  Trace.Reset();
  Grid.here=100;
  Navigator.path=new[]{100,101,102,103,104};
  var room=Game.Instance.roomProber=new CavityInfo();
  room.cells.AddRange(Navigator.path);
  var herd=new SlimeLife[25];
  for(int i=0;i<herd.Length;i++){
   herd[i]=new SlimeLife{batch=100,oxygen=1};
   herd[i].gameObject.instance=i;
  }
  Navigator.scans=0;
  int peak=0;
  for(int t=0;t<300;t++){
   GameClock.Instance.time=t*.2f;
   int before=Navigator.scans;
   foreach(var a in herd)a.Tick();
   peak=Math.Max(peak,Navigator.scans-before);
  }
  Console.WriteLine("25 adults without oxygen, 60 s: "+Navigator.scans+" full searches, peak "+peak+" in 200 ms");
  if(Navigator.scans>325 || peak>5)throw new Exception("excessive pathfinding");
  Eq(Trace.iron,0);Eq(Trace.used,0);
  int prior=Navigator.scans;
  Grid.Mass[105]=5;
  for(int t=300;t<307;t++){
   GameClock.Instance.time=t*.2f;
   foreach(var a in herd)a.Tick();
  }
  foreach(var a in herd){Eq(a.OxygenStand,104);Eq(a.oxygen,1);Eq(a.ForgeTask?1:0,1);}
  Eq(Navigator.scans,prior);
  Navigator.path=new[]{100,101};
  var isolated=new SlimeLife{queued=100};
  isolated.Tick();Eq(Trace.iron,0);Eq(Navigator.scans,prior+1);
  isolated.Tick(7);Eq(Trace.iron,90);Eq(Navigator.scans,prior+2);
  Grid.Mass[105]=0;Navigator.path=new[]{100,101,102,103,104};
  var stale=new SlimeLife{queued=100};stale.Tick();Eq(stale.OxygenStand,-1);Eq(Trace.iron,90);
  Grid.Mass[101]=5;herd[0].Tick(2);Eq(Trace.used,.08f);Eq(herd[0].oxygen,1.08f);
  Grid.Mass[101]=0;Game.Instance.roomProber=null;Grid.here=0;Navigator.path=new[]{0};
 }
 static void Main(){
  Herd();
  Cross();
  Grooming();
  FeedDuringSteel();
  TraceSample();
  foreach(var t in new[]{473.15f,480f,620f})foreach(var gas in new[]{0f,.5f,10f}){
   Grid.Temperature[0]=t;Grid.Mass[0]=gas;Trace.Reset();
   var kid=new SlimeLife{baby=true,queued=10};kid.Tick(90);
   Eq(Trace.iron,9);Eq(Trace.steel,0);Eq(Trace.co2,0);Eq(Trace.o2,0);Eq(Trace.anim,0);Eq(Trace.used,0);
   kid.queued=5;kid.Tick(3);Eq(Trace.iron,13.5f);Eq(Trace.steel,0);
  }
  Trace.Reset();var save=new SlimeLife{baby=true,batch=10,queued=5,oxygen=.21f};save.Tick(2);
  save.FinishJuvenileIron(0);Eq(Trace.o2,.21f);Eq(Trace.used,0);Eq(Trace.iron,13.5f);Eq(Trace.anim,0);Eq(Trace.steel,0);
  save.baby=false;save.Tick(100);Eq(Trace.iron,13.5f);Eq(Trace.steel,0);Eq(Trace.o2,.21f);
  Trace.Reset();Grid.Temperature[0]=473.15f;var adult=new SlimeLife{queued=100};adult.Tick(55);
  Eq(Trace.iron,90);Eq(Trace.steel,0);Eq(Trace.anim,0);Eq(Trace.used,0);
  Trace.Reset();Grid.Temperature[0]=500;adult.queued=100;adult.Tick(11);
  Eq(Trace.used,.8f);Eq(Trace.anim,1);Eq(adult.anim.frame,.2f);
  Grid.Mass[0]=0;adult.Tick(20);Eq(Trace.steel,0);Eq(Trace.iron,0);Eq(Trace.used,.8f);
  Eq(adult.anim.frame,.2f);Eq(adult.forging?1:0,0);
  Grid.Mass[0]=5;adult.Tick();Eq(adult.anim.frame,.2f);Eq(Trace.requests,2);
  adult.Tick(5);Eq(adult.anim.frame,.3f);
  Grid.Temperature[0]=473.15f;adult.Tick(80);Eq(adult.anim.frame,.3f);Eq(Trace.used,1.2f);Eq(Trace.steel,0);
  Grid.Temperature[0]=500;adult.Tick(1);Eq(adult.anim.frame,.3f);
  adult= new SlimeLife {queued=adult.queued,batch=adult.batch,oxygen=adult.oxygen};adult.Tick();Eq(adult.anim.frame,.3f);
  adult.anim.CurrentAnim.name="fall";Eq(adult.AdvanceForging(.033f)?1:0,0);adult.StopForging();adult.anim.CurrentAnim.name="smelt_full";
  adult.Tick();Eq(adult.anim.frame,.3f);
  adult.Tick(50);Eq(Trace.used,4);Eq(Trace.steel,88.5f);Eq(Trace.co2,5.5f);Eq(Trace.iron,0);Eq(Trace.anim,5);
  Trace.Reset();adult=new SlimeLife{queued=100};adult.Tick();
  SimMessages.portion=.25f;adult.Tick(10);Eq(Trace.used,.2f);Eq(adult.anim.frame,.05f);
  SimMessages.portion=0;adult.Tick(30);Eq(Trace.used,.2f);Eq(adult.anim.frame,.05f);Eq(Trace.steel,0);
  SimMessages.portion=1;SimMessages.delayed=true;adult.Tick(12);Eq(adult.anim.frame,.05f);Eq(Trace.used,.28f);
  Game.Instance.cb(Game.Instance,null);SimMessages.delayed=false;adult.Tick();Eq(adult.ForgeProgress,.09f);
  adult.StopForging();adult.Held=true;Eq(adult.CanForge?1:0,0);adult.Held=false;
  adult.Splitting=true;Eq(adult.CanForge?1:0,0);adult.Splitting=false;
  adult.deathStarted=true;Eq(adult.CanForge?1:0,0);adult.deathStarted=false;
  adult.paid=true;Eq(adult.CanForge?1:0,0);adult.paid=false;
  adult.Tick(65);Eq(Trace.steel,88.5f);Eq(Trace.used,4);Eq(Trace.co2,5.5f);
  Trace.Reset();adult=new SlimeLife{batch=100,oxygen=4};adult.Tick(80);
  Eq(Trace.steel,88.5f);Eq(Trace.used,0);Eq(Trace.anim,0);Eq(Trace.co2,5.5f);
  Console.WriteLine("PASS "+n+" forge checks (real production methods, mocked atmosphere, callbacks and items)");
 }
}
}
