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
  public class Grooming {public bool running;public bool IsRunning()=>running;}
  public Grooming States=new Grooming();
  public bool ShouldGoGetRanched()=>TargetRanchStation!=null&&TargetRanchStation.IsRunning()&&TargetRanchStation.ready;
 }
}
class Entity {
 public RanchableMonitor.Instance monitor;
 public T GetSMI<T>() where T:class=>monitor as T;
 public int GetPosition()=>1;
}
class CreatureBrain {}
class Controller {
 public float frame;
 public class Clip {public string name="smelt_full";}
 public Clip CurrentAnim=new Clip();
 public void SetPositionPercent(float f){if(f<0||f>=1||float.IsNaN(f))throw new Exception("bad frame");frame=f;}
}
class Grid {
 public static bool IsWorldValidCell(int c)=>c==0;
 public static int PosToCell(Entity g)=>0;
 public static float[] Temperature={500},Mass={9};public static Elem[] Element={new Elem()};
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
 public static Game Instance=new Game();public Game massConsumedCallbackManager=>this;
 public Action<Game,object> cb; public float mass;public int index=0;
 public Game Add(Action<Game,object> a,object o,string id){cb=a;return this;}
}
class SimMessages {
 public static bool delayed=false;
 public static float portion=1;
 public static void ConsumeMass(int c,SimHashes e,float m,byte r,int idx){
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
 bool pending,baby,deathStarted=false,paid=false,Held=false,Splitting=false;
 Controller anim=new Controller();
 Entity transform=new Entity(),gameObject=new Entity();
 T GetComponent<T>()where T:new()=>new T();
 static int n;
 static void Eq(float actual,float reference){if(Math.Abs(actual-reference)>.0001f)throw new Exception(actual+" != "+reference);n++;}
 void Tick(int count=1){
  for(int i=0;i<count;i++){
    Forge(0,.2f);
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
   Eq(a.CanForge?1:0,0);Eq(a.AdvanceForging(.033f)?1:0,0);a.StopForging();
   a.Tick(8);
   if(delayed){Game.Instance.cb(Game.Instance,null);SimMessages.delayed=false;}
   Eq(a.oxygen,consumed);Eq(a.batch,100);Eq(a.pending?1:0,0);
   monitor.States.running=true;station.ready=false;
   a.Tick(250);
   Eq(a.RanchBusy?1:0,1);Eq(Trace.used,consumed);Eq(Trace.steel,0);Eq(Trace.iron,0);Eq(Trace.co2,0);
   Eq(Trace.anim,1);Eq(Trace.requests,1);
   monitor.States.running=false;monitor.TargetRanchStation=null;
   a.Tick();if(consumed<4)Eq(a.anim.frame,consumed/4);
   a.Tick(110);Eq(Trace.used,4);Eq(Trace.steel,88.5f);Eq(Trace.iron,0);Eq(Trace.co2,5.5f);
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
 static void Main(){
  Grooming();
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
