using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Pudding.Slimes;
// Standalone fixture shared by the real SlimeSurface, LiquidFeed, RoyalGift and RoyalGiftEating sources.
// It does not simulate Klei's chore scheduler, physics engine or UI.
namespace HarmonyLib { class HarmonyPatch:Attribute { public HarmonyPatch(Type t,string s){} } }
namespace UnityEngine {
 public struct Vector2 {public float x,y; public static Vector2 zero=>default;}
 public struct Vector3 {public float x,y,z;}
 public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float MoveTowards(float from,float to,float v)=>from+Math.Sign(to-from)*Math.Min(v,Math.Abs(to-from));public static float Clamp01(float f)=>Math.Min(1,Math.Max(0,f)); public static bool Approximately(float a,float b)=>Math.Abs(a-b)<.0001f;}
 public class GameObject {
    public Dictionary<Type,object> c=new Dictionary<Type,object>(); public bool activeInHierarchy=true;
    public Transform transform=new Transform(); public HashSet<Tag> tags=new HashSet<Tag>();
    public static implicit operator bool(GameObject g)=>g!=null;
    public int GetMyWorldId()=>0;
    public bool HasTag(Tag t)=>tags.Contains(t); public void AddTag(Tag t)=>tags.Add(t);
    public T GetComponent<T>() where T:class => c.TryGetValue(typeof(T),out var v)?v as T:null;
    public T Add<T>(T v) where T:KMonoBehaviour { c[typeof(T)]=v;v.gameObject=this;return v; }
    public void SetActive(bool b){activeInHierarchy=b;}
    public int events;public void BoxingTrigger(int tag,CreatureCalorieMonitor.CaloriesConsumedEvent ev){events++;GetComponent<SlimeLife>().energy.value+=ev.calories;} public void BoxingTrigger(int tag,Vector2 v){GameComps.Gravities.items.Remove(this);}
 }
 public class Transform {public Vector3 pos;public Vector3 GetPosition()=>pos;public void SetPosition(Vector3 p){pos=p;}}
}
public struct Tag {public string s;public static implicit operator Tag(string t)=>new Tag{s=t};}
public static class GameTags {public static Tag Stored="stored";public static Tag Trapped="trapped";public static class Creatures{public static Tag Bagged="bagged";}}
public static class SlimeFactory{public static Tag Marker="slime";}
public enum GameHashes {Landed,CaloriesConsumed,DestinationReached,NavigationFailed}
public class KMonoBehaviour {
 public static implicit operator bool(KMonoBehaviour k)=>k!=null;
 public GameObject gameObject;public Transform transform=>gameObject.transform;
 public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
 public bool TryGetComponent<T>(out T v) where T:class {v=GetComponent<T>();return v!=null;}
 protected virtual void OnSpawn(){} protected virtual void OnCleanUp(){}
 public void Spawn()=>OnSpawn();
 public Dictionary<int,Action<object>> listeners=new Dictionary<int,Action<object>>();
 public int Subscribe(int key,Action<object> callback){listeners.Add(key,callback);return key;}
 public void Unsubscribe(ref int key){listeners.Remove(key);key=-1;}
 public void Emit(GameHashes key){if(listeners.TryGetValue((int)key,out var callback))callback(null);}
}
public interface ISim33ms{}
public enum ObjectLayer {Pickupables}
public static class Grid {
 public const int WidthInCells=12,HeightInCells=12,InvalidCell=-1;
 public static GameObject[,] Objects=new GameObject[144,1];
 public static bool[] Solid=new bool[144],FakeFloor=new bool[144];
 public static float[] Mass=new float[144];public static Elem[] Element=new Elem[144];
 public struct Elem {public SimHashes id;public Tag tag=>id.ToString();public Values defaultValues;} public struct Values{public float mass;}
 public static bool IsValidCell(int c)=>c>=0 && c<144;
 public static bool IsWorldValidCell(int c)=>IsValidCell(c);
 public static bool IsValidCellInWorld(int c,int w)=>IsValidCell(c)&&w==0;
 public static bool IsSubstantialLiquid(int c)=>IsValidCell(c)&&Element[c].defaultValues.mass>0 && Mass[c]>=Element[c].defaultValues.mass*.35f;
 public static bool IsLiquid(int c)=>IsValidCell(c)&&Mass[c]>0;public static bool IsNavigatableLiquid(int c)=>IsSubstantialLiquid(c)||(IsLiquid(c)&&IsValidCell(c+12)&&(IsLiquid(c+12)||Solid[c+12]));public static int CellRow(int c)=>c/12;
 public static int GetCellRange(int a,int b)=>Math.Max(Math.Abs(a%12-b%12),Math.Abs(a/12-b/12)); public static int CellLeft(int c)=>c-1;public static int CellRight(int c)=>c+1;
 public static int CellAbove(int c)=>c+12;public static int CellBelow(int c)=>c-12;
 public static int PosToCell(Vector3 v)=>(int)v.x+12*(int)v.y;
 public static int PosToCell(GameObject g)=>PosToCell(g.transform.pos);
 public static int PosToCell(KMonoBehaviour k)=>PosToCell(k.gameObject);
 public static (int x,int y) PosToXY(Vector3 v)=>((int)v.x,(int)v.y);
 public enum SceneLayer{Creatures}
 public static Vector3 CellToPosCBC(int c,SceneLayer l=SceneLayer.Creatures)=>new Vector3{x=c%12+.5f,y=c/12+.01f};
}
public class World { public static World Instance=new World();public Action<int> OnSolidChanged,OnLiquidChanged; }
public class CellOffset {public int y;public CellOffset(int x,int y){this.y=y;}}
public enum NavType {Floor,Hover}
public class NavTable {
 public bool[,] v=new bool[144,2];
 public void SetValid(int c,NavType t,bool b){v[c,(int)t]=b;}
}
public class NavTableValidator {
 protected static bool IsCellPassable(int c)=>!Grid.Solid[c];
 protected static bool IsCellPassable(int c,bool dupe)=>!Grid.Solid[c];
 protected bool IsClear(int c,CellOffset[] b,bool d)=>Array.TrueForAll(b,k=>Grid.IsValidCell(c+12*k.y)&&!Grid.Solid[c+12*k.y]);
 public Action<int> onDirty;public virtual void Clear(){}public virtual void UpdateCell(int c,NavTable t,CellOffset[] b){}
}
public class GameNavGrids {public NavGrid WalkerGrid1x1=new NavGrid(),WalkerGrid2x2=new NavGrid(),WalkerBabyGrid1x1=new NavGrid(); public class FloorValidator{public static bool IsWalkableCell(int c,int b,bool d)=>Grid.IsValidCell(b)&&(Grid.Solid[b]||Grid.FakeFloor[b]);}}
public class NavGrid {
 public Action<List<int>> OnNavGridUpdateComplete;
 public string id; public NavTableValidator validator; public CellOffset[] bounds;
 public struct Transition {public NavType start,end;public string preAnim,anim;}
 public struct NavTypeData {public NavType navType;public string idleAnim;}
 public Transition[] transitions=new Transition[2];public NavTypeData[] navTypeData=new NavTypeData[1];
 public NavGrid(){}public NavGrid(string id,Transition[] t,NavTypeData[] td,CellOffset[] b,NavTableValidator[] validators,int dx,int dy,int cap){this.id=id;transitions=t;navTypeData=td;validator=validators[0];bounds=b;}
}
public class Pathfinding {public Dictionary<string,NavGrid> grids=new Dictionary<string,NavGrid>();public void AddNavGrid(NavGrid n){grids[n.id]=n;}}
public class Navigator:KMonoBehaviour {
 public NavGrid NavGrid=new NavGrid();
 public int flags=0;
 public int[] reachable={};public int queries,reserved=Grid.InvalidCell;
 public void RunQuery(PathFinderQuery q){
   queries++;q.ClearResult();
   int parent=Grid.InvalidCell,cost=0;
   foreach(int c in reachable){
     if(q.IsMatch(c,parent,cost)){q.SetResult(c,cost,NavType.Floor);break;}
     parent=c;cost++;
   }
 }
 public bool moving; public string NavGridName;public NavType CurrentNavType;
 public bool IsMoving()=>moving;
 public int GetReservedCell()=>reserved;
 public void GoTo(int cell){reserved=cell;moving=true;}
 public void Stop(bool success,bool idle){
   moving=false;reserved=Grid.InvalidCell;
   GetComponent<SlimeSurface>()?.Emit(success?GameHashes.DestinationReached:GameHashes.NavigationFailed);
 }
 public void SetCurrentNavType(NavType t)=>CurrentNavType=t;
 public int GetNavigationCost(int c)=>Grid.Solid[c]?-1:Math.Abs(Grid.PosToCell(this)-c);public bool CanReach(int c)=>GetNavigationCost(c)>=0;
}
public class CreatureFallMonitor{public class Instance:KMonoBehaviour{}}
public class KBatchedAnimController:KMonoBehaviour{public Vector2 Offset;public Clip CurrentAnim=new Clip();public class Clip {public string name="idle_loop";}public void Play(string s,KAnim.PlayMode mode){CurrentAnim.name=s;}}
public class KAnim { public enum PlayMode{Loop} }
public class GameComps {public static Gravs Gravities=new Gravs();public class Gravs{public HashSet<GameObject> items=new HashSet<GameObject>();public bool Has(GameObject go)=>items.Contains(go);}}
public class GameClock {public static GameClock Instance=new GameClock();public int cycle=17;public int GetCycle()=>cycle;}
public class CreatureBrain:KMonoBehaviour{}
public class Game {public static Game Instance=new Game();public Callbacks massConsumedCallbackManager=new Callbacks();public static class BrainScheduler {public static void PrioritizeBrain(CreatureBrain b){} }}
public class Facing:KMonoBehaviour {public void Face(Vector3 v){} }
public class Pickupable:KMonoBehaviour{
 public bool wasAbsorbed;public object storage;public object OnTake=new object(); public ObjectLayerListItem objectLayerListItem;
 public class Id{public Tag PrefabTag;}public Id KPrefabID=new Id();
 public class PE{public float Mass;} public PE PrimaryElement=new PE();public float reserved;
 public float FetchTotalAmount=>PrimaryElement.Mass; public float UnreservedFetchAmount=>FetchTotalAmount-reserved;
 public Pickupable Take(float kg){if(kg>=FetchTotalAmount)return this;PrimaryElement.Mass-=kg;var p=new GameObject().Add(new Pickupable());p.PrimaryElement.Mass=kg;return p;}
}
public class ObjectLayerListItem {public ObjectLayerListItem nextItem;public Pickupable pickupable;}
public class RainbowExposure:KMonoBehaviour {public bool ConversionLocked;}
public static class Util {public enum IterationInstruction{Continue,Halt} public static void KDestroyGameObject(GameObject g)=>g.activeInHierarchy=false;}
public class GameScenePartitioner {public static GameScenePartitioner Instance=new GameScenePartitioner();public int pickupablesLayer;
 public delegate Util.IterationInstruction Visitor<T>(object obj,ref T data);
 public void VisitEntries<T>(int x,int y,int w,int h,int l,Visitor<T> f,ref T t){foreach(var go in Grid.Objects)if(go&&f(go.GetComponent<Pickupable>(),ref t)==Util.IterationInstruction.Halt)break;}
}
namespace Pudding.Slimes{
 public sealed partial class RoyalCall:KMonoBehaviour{
 public int lastCycle=-1,coreKgToday=-1,affinity,affinityRemainder;
 private bool CanEatCore=>RoyalGift.Eligible(true,true,affinity,RoyalGift.Eaten(GameClock.Instance.cycle,lastCycle,coreKgToday));
 private void StopCall(){}
 public bool Find(){SeekCore(2);return HasCore;}
 public bool Eat(){if(!Find())return false;BeginRequest();bool b=SwallowCore();EndRequest();return b;}
 }
}
namespace Pudding.Slimes.Chemistry {
 internal static class WetIds { internal const string Rich="PuddingConcentratedNutrient",Nutrient="Basic";internal static SimHashes HashOf(string id)=>id==Rich?SimHashes.Rich:SimHashes.Basic; }
}
public enum SimHashes {Basic,Rich,PhytoOil,SaltWater,Water,Resin,NaturalResin,SugarWater,DirtyWater,Oxygen,Steel,Iron,CarbonDioxide}
public class PathFinderQuery {
 int result;
 public virtual bool IsMatch(int cell,int parent,int cost)=>false;
 public void ClearResult()=>result=Grid.InvalidCell;
 public void SetResult(int cell,int cost,NavType type)=>result=cell;
 public virtual int GetResultCell()=>result;
}
public class DrowningMonitor:KMonoBehaviour {
 public bool wide; public float remaining=75;
 public bool IsCellSafe(int cell)=>!Grid.IsNavigatableLiquid(cell) &&
   (!wide||(!Grid.IsNavigatableLiquid(cell+1)&&!Grid.IsNavigatableLiquid(cell+12)&&!Grid.IsNavigatableLiquid(cell+13)));
 public void Tick(float dt)=>remaining=IsCellSafe(Grid.PosToCell(this))?Math.Min(75,remaining+5*dt):remaining-dt;
}
public class DrowningStates {
 public class Instance:KMonoBehaviour {public int safeCell=Grid.InvalidCell;}
 public class EscapeCellQuery:PathFinderQuery {
   readonly DrowningMonitor monitor;
   public EscapeCellQuery(DrowningMonitor m){monitor=m;}
   public override bool IsMatch(int cell,int parent,int cost)=>monitor.IsCellSafe(cell);
 }
 public bool UpdateSafeCell(Instance smi){
   var query=new EscapeCellQuery(smi.GetComponent<DrowningMonitor>());
   smi.GetComponent<Navigator>().RunQuery(query);
   smi.safeCell=query.GetResultCell();
   return smi.safeCell!=Grid.InvalidCell;
 }
}
public class CreatureCalorieMonitor { public struct CaloriesConsumedEvent { public Tag tag;public float calories; } }
public class Callbacks {
 public Action<Result,object> cb;
 public struct Result { public float mass; }
 public int index=4;
 public Callbacks Add(Action<Result,object> action,object state,string key){cb=action;return this;}
 public void Complete(float v){var a=cb;cb=null;a(new Result{mass=v},null);}
}
public class SimMessages {
 public static int cell=-1,count;public static float mass;
 public static void ConsumeMass(int c,SimHashes type,float kg,byte width,byte height,int idx){
 if(width!=1||height!=1||idx!=4||Grid.Element[c].id!=type)throw new Exception("wrong source");
 cell=c;mass=kg;count++;
 }
}
namespace Pudding.Slimes {
 
 public class Energy {public float value=2050000; public float GetMax()=>2500000;}
 public sealed class BubbleFlight:KMonoBehaviour{public bool Flying;public float foam;public float Foam=>foam;public bool Done=>!Flying;public void Bathe()=>foam=100;}
 public sealed partial class SlimeLife:KMonoBehaviour{
 public bool paid,deathStarted,Splitting,Held,pending,RanchBusy;
 public Energy energy=new Energy();public float water=160;public Species species=Species.Lookup("PuddingResinSlime"); public bool baby;public double richFor,exposure;public float chance;bool ShiftToBubble(float d){chance=Math.Min(1,chance+d);return true;}public float moistFor;public void WetTick(float dt)=>TickMoisture(dt);
 public bool NeedsMeal=>energy.value<2250000;
 public void Tick()=>TickLiquid(Grid.PosToCell(gameObject),.2f,species.Key=="Mossy");
 public bool Source(int c)=>LiquidSource(c,out _);
 }
}
public class Verify {
 static int checks;
 static void Check(bool b,string what){if(!b)throw new Exception(what);checks++;}
 static GameObject At(int c){var g=new GameObject();g.transform.pos=Grid.CellToPosCBC(c);g.Add(new Navigator());g.Add(new KBatchedAnimController());return g;}
 static Pickupable Core(int c,string name,float kg){
   var g=At(c);var p=g.Add(new Pickupable());p.KPrefabID.PrefabTag="Pudding"+name;p.PrimaryElement.Mass=kg;p.objectLayerListItem=new ObjectLayerListItem{pickupable=p};
   Grid.Objects[c,0]=g;return p;
 }
 static void Step(SlimeSurface s,int count=48){for(int i=0;i<count;i++)s.Sim33ms(1f/30f);}
 static void Fill(int c,float amount,float max){Grid.Element[c].defaultValues.mass=max;Grid.Mass[c]=amount;}
 static void Main(){
  for(int i=0;i<12;i++) Grid.Solid[i]=true;
  var grids=new Pathfinding();
  typeof(SlimeSurfaceGrids).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{new GameNavGrids(),grids});
  Check(grids.grids.Count==3,"three independent grids");
  var baby=grids.grids[SlimeSurfaceGrids.Young];
  Check(Array.TrueForAll(baby.transitions,x=>x.start!=NavType.Hover || x.end==NavType.Hover),"no baby shore transition");
  Check(Array.Exists(baby.transitions,x=>x.start==NavType.Hover && x.end==NavType.Hover && x.anim=="swim_loop"),"baby swims");
  foreach(string id in grids.grids.Keys){
   Array.Clear(Grid.Mass,0,144);
   var g=At(18);g.GetComponent<Navigator>().NavGridName=id;
   var surface=g.Add(new SlimeSurface());surface.Spawn();
   var art=g.GetComponent<KBatchedAnimController>();
   float Y()=>g.transform.pos.y+art.Offset.y-1.01f;
   Grid.Element[18].id=Grid.Element[30].id=SimHashes.Water;
   Fill(18,247.7f,1000);Fill(30,10,1000);
   Step(surface,5);
   Check(Grid.PosToCell(g)==18 && Math.Abs(Y())<.001,"vent packet over shallow floor "+id);
   Fill(30,0,1000);Step(surface,2);
   Fill(18,503.4f,1000);Step(surface,6);
   Fill(18,247.7f,1000);
   for(int i=0;i<12;i++){
    float before=Y();Step(surface,1);
    Check(Y()>=-.001f && Y()<=before+.001f,"interrupted ascent settles onto floor "+id);
   }
   Check(Math.Abs(Y())<.001 && Math.Abs(art.Offset.y)<.001,"no stranded mid-step "+id);
   Fill(18,503.4f,1000);
   for(int i=0;i<45;i++){
    float before=Y();Step(surface,1);
    Check(Y()<=.445f && Y()>=before-.001f && Y()-before<.14f,"no crest overshoot "+id+" "+i);
   }
   Check(Grid.PosToCell(g)==30 && Math.Abs(Y()-.4434f)<.002,"partial pool anchored safely "+id);
   for(int i=0;i<48;i++){
    Fill(30,i%6<3?10:0,1000);Step(surface,1);
    Check(Math.Abs(Y()-.4434f)<.002,"falling liquid packet must not lift slime "+id);
   }
   Fill(18,0,1000);Step(surface,3);
   Check(Math.Abs(Y()-.4434f)<.002,"brief loss of support does not snap sprite "+id);
   Fill(18,503.4f,1000);Step(surface,6);
   Check(Math.Abs(Y()-.4434f)<.002,"stable after refill "+id);
   Fill(30,10,1000);Fill(18,1000,1000);Step(surface);
   Check(Math.Abs(Y()-.95f)<.002,"real top layer on full pool "+id);
   Fill(30,0,1000);Fill(18,0,1000);Step(surface);
   Check(art.Offset.y==0,"drained pool releases art "+id);
  }
  Console.WriteLine("PASS shallow vent, rising water, refill, real top layer and drain");
  foreach(float full in new[]{1000f,1100f,1200f,870f}){
   Fill(18,full,full);Fill(30,full*.35f,full);
   Check(SlimeSurface.Afloat(42) && !SlimeSurface.Afloat(30),"35% support");
   var table=new NavTable();baby.validator.UpdateCell(42,table,baby.bounds);
   Check(!table.v[42,0] && table.v[42,1],"young surface");baby.validator.UpdateCell(17,table,baby.bounds);Check(table.v[17,0]&&!table.v[17,1],"young floor");
   var a=grids.grids[SlimeSurfaceGrids.Small];a.validator.UpdateCell(42,table,a.bounds);
   Check(table.v[42,0],"adult shore");
   foreach(var grid in grids.grids.Values){
     grid.validator.UpdateCell(18,table,grid.bounds);
     Check(table.v[18,0]&&!table.v[18,1],"submerged ground is floor "+grid.id);
     grid.validator.UpdateCell(30,table,grid.bounds);
     Check(!table.v[30,0]&&!table.v[30,1],"no unsupported underwater links "+grid.id);
   }
   foreach(string id in grids.grids.Keys){
     var g=At(18);var n=g.GetComponent<Navigator>();n.NavGridName=id;n.moving=true;var s=g.Add(new SlimeSurface());s.Spawn();
     GameComps.Gravities.items.Add(g); Step(s,1);
     Check(!GameComps.Gravities.Has(g)&&!n.moving&&g.transform.pos.y>1.01f&&g.transform.pos.y<1.12f,"controlled ascent");
     Step(s);Check(Grid.PosToCell(g)==42,"rise two rows");
     var anim=g.GetComponent<KBatchedAnimController>();
     Check(anim.CurrentAnim.name=="float_loop" && Math.Abs(anim.Offset.y-(full*.35f/1000f-1.06f))<.001f,"float art follows fill");
     Check(n.CurrentNavType==(id==SlimeSurfaceGrids.Young?NavType.Hover:NavType.Floor),"correct anchor");
     Fill(42,full,full);Step(s); Check(Grid.PosToCell(g)==54,"water rises");
     Check(Math.Abs(anim.Offset.y-(Math.Min(1f,full/1000f)-1.06f))<.001f,"visible waterline caps at top of cell");
     anim.CurrentAnim.name="split_loop";Step(s);Check(anim.CurrentAnim.name=="split_loop","leave split alone");
     Fill(42,0,full);Step(s);Check(anim.Offset.y==0,"removed support releases offset for vanilla fall");
   }
   Fill(30,.3499f*full,full);Check(!SlimeSurface.Afloat(42),"below threshold");
  }
  // Flooded floor at 17..19. A trapped walker must stay at the bottom under
  // the ceiling at 41..43, even when there is a whole wet cell above its feet.
  foreach(var grid in grids.grids.Values){
    Array.Clear(Grid.Mass,0,144);
    for(int x=17;x<=19;x++){
      Fill(x,1000,1000);Fill(x+12,1000,1000);Grid.Solid[x+24]=true;
    }
    var table=new NavTable();
    for(int x=17;x<=20;x++){
      grid.validator.UpdateCell(x,table,grid.bounds);
      Check(table.v[x,0] && !table.v[x,1],"connected flooded floor to dry exit "+grid.id);
    }
    var g=At(17);var n=g.GetComponent<Navigator>();n.NavGridName=grid.id;
    if(grid==baby)n.CurrentNavType=NavType.Hover;
    var surface=g.Add(new SlimeSurface());surface.Spawn();
    Step(surface);
    Check(Grid.PosToCell(g)==17 && n.CurrentNavType==NavType.Floor,"stay on escape floor "+grid.id);
    n.moving=true;
    for(int x=17;x<=20;x++){
      g.transform.pos=Grid.CellToPosCBC(x);
      Step(surface,2);
      Check(n.moving && Grid.PosToCell(g)==x,"preserve native escape "+grid.id);
    }
    Grid.Solid[6]=false;
    grid.validator.UpdateCell(18,table,grid.bounds);
    Check(!table.v[18,0]&&!table.v[18,1],"a missing floor breaks the route "+grid.id);
    Grid.Solid[6]=true;
    for(int x=17;x<=19;x++)Grid.Solid[x+24]=false;
    g.transform.pos=Grid.CellToPosCBC(18);
    Step(surface,2);
    Check(n.moving && Grid.PosToCell(g)==18,"open water does not cancel floor movement "+grid.id);
    n.moving=false;Step(surface);
    Check(Grid.PosToCell(g)==42,"free to rise after stopping "+grid.id);
  }
  Array.Clear(Grid.Mass,0,144);Fill(18,1000,1000);
  Grid.Solid[30]=true;var trapped=At(18);var stuck=trapped.Add(new SlimeSurface());stuck.Spawn();Step(stuck);
  Check(Grid.PosToCell(trapped)==18,"roof blocks rise");
  Grid.Solid[30]=false;Grid.Solid[42]=true;var wide=At(18);wide.GetComponent<Navigator>().NavGridName=SlimeSurfaceGrids.Large;
  var w=wide.Add(new SlimeSurface());w.Spawn();Step(w);Check(Grid.PosToCell(wide)==18,"large headroom");
  Grid.Solid[42]=false;wide.AddTag(GameTags.Stored);Step(w);Check(Grid.PosToCell(wide)==18,"storage cannot move");
  Array.Clear(Grid.Mass,0,144);
  Console.WriteLine("PASS "+checks+" surface checks (mock terrain)");
  int old=checks;
  foreach(string id in grids.grids.Keys){
   Fill(18,798.3f,800);Grid.Element[18].id=SimHashes.PhytoOil;
   var g=At(18);g.GetComponent<Navigator>().NavGridName=id;var s=g.Add(new SlimeSurface());s.Spawn();
   var l=g.Add(new SlimeLife()); l.Tick();
   Check(!l.CanSeekLiquid && !l.CanSip,"no intake during ascent");Step(s);
   Check(Grid.PosToCell(g)==30 && !Grid.IsNavigatableLiquid(30),"798.3kg plant oil -> safe");
   Check(Math.Abs(g.GetComponent<KBatchedAnimController>().Offset.y+.2617f)<.001f,"art follows visible 798.3/1000, not default 800");
   l.Tick();Check(l.CanSeekLiquid&&l.CanSip,"contact underfoot");
   l.BeginLiquid();l.Tick();Check(!l.pending,"no draw before inhale");l.Sip(true);
   int before=SimMessages.count;l.Tick();l.Tick();
   Check(l.pending&&SimMessages.count==before+1&&SimMessages.cell==18&&SimMessages.mass==.8f,"4 kg/s single cell no overlap");
   l.RanchBusy=true;
   Check(!l.CanSeekLiquid&&!l.CanSip,"ranching takes precedence over oil");
   Game.Instance.massConsumedCallbackManager.Complete(.3f);
   l.Tick();Check(!l.pending&&SimMessages.count==before+1,"no more oil during ranching");
   l.RanchBusy=false;
   Check(!l.pending && l.energy.value==2051250f && g.events==1,"actual 300g oil credits 1250 cal once");
   l.Tick();Game.Instance.massConsumedCallbackManager.Complete(0);
   Check(l.energy.value==2051250f && g.events==1,"zero delivery");
   foreach(var liquid in new[]{SimHashes.SugarWater,SimHashes.NaturalResin}){
    Grid.Element[18].id=liquid;float prev=l.energy.value;l.Tick();Game.Instance.massConsumedCallbackManager.Complete(.3f);
    Check(l.energy.value-prev==2500,"nectar / natural resin give twice the calories per kg of oil");
   }
   foreach(var wrong in new[]{SimHashes.Resin,SimHashes.DirtyWater,SimHashes.Water}){
    Grid.Element[18].id=wrong;l.Tick();Check(!l.CanSip&&!l.pending,"wrong liquid ignored");
   }
   Grid.Element[18].id=SimHashes.PhytoOil;
   l.energy.value=2499900;l.Tick();
   float oilToFull=SimMessages.mass;
   Check(Math.Abs(oilToFull-.024f)<.0001f,"oil intake limited to remaining 100 cal");
   Game.Instance.massConsumedCallbackManager.Complete(oilToFull);
   Check(!l.CanSip && l.energy.value==2500000,"full stop on oil");
   Grid.Element[18].id=SimHashes.SugarWater;
   l.energy.value=2499900;l.Tick();
   Check(l.pending && Math.Abs(2f*SimMessages.mass-oilToFull)<.00001f,"same deficit needs twice as much oil as nectar");
   Game.Instance.massConsumedCallbackManager.Complete(SimMessages.mass);
   Check(!l.CanSip && !l.CanSeekLiquid && l.energy.value==2500000,"full stop");
   l.EndLiquid();
   // Simulate the draw state independently of animation frame count and render FPS.
   // Only the simulation callback is allowed to credit calories.
   foreach(var pool in new[]{SimHashes.SugarWater,SimHashes.NaturalResin,SimHashes.PhytoOil}){
    Grid.Element[18].id=pool;
    foreach(int ticks in new[]{1,30,60}){
     foreach(int latency in new[]{1,2}){
      l.energy.value=1500000;
      for(int k=0;k<8;k++)l.Tick();
      l.BeginLiquid();int oldCount=SimMessages.count;
      for(int k=0;k<5;k++)l.Tick();
      Check(SimMessages.count==oldCount,"no pre-animation mass");
      float total=0;
      l.Sip(true);
      for(int k=0;k<ticks;k++){
       l.Tick();
       Check(l.pending && SimMessages.mass<=.80001f,"single bounded 200 ms request");
       if((k+1)%latency==0){
        total+=SimMessages.mass;
        Game.Instance.massConsumedCallbackManager.Complete(SimMessages.mass);
       }
      }
      l.Sip(false);l.EndLiquid();
      if(l.pending){
       total+=SimMessages.mass;
       Game.Instance.massConsumedCallbackManager.Complete(SimMessages.mass);
      }
      int stopped=SimMessages.count;
      for(int k=0;k<6;k++)l.Tick();
      Check(SimMessages.count==stopped && stopped-oldCount==(ticks+latency-1)/latency,"no swallow debit or duplicate");
      Check(Math.Abs(total-.8f*(stopped-oldCount))<.0001f,"drink by simulation seconds");
      float expected=total*(pool==SimHashes.PhytoOil ? 250000f : 500000f)/60f;
      Check(Math.Abs(l.energy.value-1500000-expected)<10,"same calories per kg at any callback delay");
      if(ticks==60)Console.WriteLine("DRINK "+pool+" 12s interval="+(latency*.2f)+"s mass="+total.ToString("0.0")+"kg");
     }
    }
    // A partially filled stomach or a nearly exhausted pool can end a sip mid-tick.
    l.energy.value=1500000;
    Grid.Mass[18]=25f;g.transform.pos=Grid.CellToPosCBC(18);
    for(int k=0;k<8;k++)l.Tick();
    l.BeginLiquid();l.Sip(true);int requests=0;
    while(l.CanSip && requests<60){
     l.Tick();Check(l.pending && SimMessages.mass<=.80001f,"no one-step 25 kg draw");
     Grid.Mass[18]-=SimMessages.mass;
     Game.Instance.massConsumedCallbackManager.Complete(SimMessages.mass);
     ++requests;
    }
    Check(requests==32 && Grid.Mass[18]==0,"25 kg via 31 full draws and a remainder");
    l.Sip(false);l.EndLiquid();Grid.Mass[18]=798.3f;g.transform.pos=Grid.CellToPosCBC(30);
   }
   l.energy.value=2125000;
   Fill(30,20,800);Grid.Element[30].id=SimHashes.Resin;Check(!l.Source(30),"no piercing sap");
   Fill(30,0,800);Fill(18,7,800);Fill(30,3,800);g.transform.pos=Grid.CellToPosCBC(18);Step(s);
   Check(Grid.PosToCell(g)==30 && !Grid.IsNavigatableLiquid(30),"thin bottom covered by liquid");
   Fill(30,0,800);Check(!l.Source(30) && l.Source(18),"shallow puddle requires actual contact");
   Fill(18,0,800);
  }
  var shore=At(17);var nav=shore.GetComponent<Navigator>();var seeker=shore.Add(new SlimeLife());
  Fill(18,798.3f,800);nav.reachable=new[]{16,17};seeker.Tick();Check(!seeker.CanSeekLiquid,"no unreachable meals");
  nav.reachable=new[]{16,17,30};nav.NavGrid.OnNavGridUpdateComplete?.Invoke(new List<int>{30});for(int i=0;i<7;i++)seeker.Tick();
  Check(seeker.CanSeekLiquid&&seeker.LiquidStand==30&&!seeker.CanSip,"seek reachable surface");

  var distant=At(16); var far=distant.Add(new SlimeLife());var farNav=distant.GetComponent<Navigator>();
  farNav.reachable=new int[180];for(int ii=0;ii<179;ii++)farNav.reachable[ii]=17;
  farNav.reachable[179]=30;
  far.Tick();Check(!far.CanSeekLiquid,"bounded short search");
  for(int ii=0;ii<30;ii++)far.Tick();
  Check(far.CanSeekLiquid && far.LiquidStand==30,"extended search finds distant pool");
  Console.WriteLine("Liquid path queries to reach distant source: "+farNav.queries);
  Check(farNav.queries==2,"reuse limited passes without skipping extended pass");
  Grid.Solid[30]=true;farNav.reachable=new int[0];far.Tick();
  Check(!far.CanSeekLiquid && far.LiquidStand==-1,"reject stale blocked pool");Grid.Solid[30]=false;
  seeker.BeginLiquid();seeker.Sip(true);seeker.Tick();Check(!seeker.pending,"no remote sip");
  shore.transform.pos=Grid.CellToPosCBC(30);seeker.Held=true;Check(!seeker.CanSip,"held");
  seeker.Held=false;seeker.Splitting=true;Check(!seeker.CanSip,"split");seeker.Splitting=false;
  Fill(18,0,800);seeker.Tick();Check(!seeker.pending&&!seeker.CanSip,"drained pool");
  foreach(bool mossy in new[]{false,true}){
    var dry=At(16);var waiting=dry.Add(new SlimeLife());var walk=dry.GetComponent<Navigator>();
    if(mossy)waiting.species=Species.Lookup("PuddingMossySlime");
    walk.reachable=new[]{16,17,30};
    Fill(18,0,800);waiting.Tick();
    Check(!waiting.CanSeekLiquid && walk.queries==1,"empty route recorded");
    Fill(18,800,800);Grid.Element[18].id=mossy?SimHashes.PhytoOil:SimHashes.Water;
    for(int i=0;i<6;i++)waiting.Tick();
    Check(!waiting.CanSeekLiquid && walk.queries==1,"unsuitable refill ignored on replay");
    Grid.Element[18].id=mossy?SimHashes.Water:SimHashes.PhytoOil;
    for(int i=0;i<6;i++)waiting.Tick();
    Check(waiting.CanSeekLiquid && waiting.LiquidStand==30 && walk.queries==1,"suitable refill found on replay");
    Fill(18,0,800);
  }
  var thirsty=At(16);var drinker=thirsty.Add(new SlimeLife());drinker.species=Species.Lookup("PuddingMossySlime");
  var route=thirsty.GetComponent<Navigator>();route.reachable=new[]{16,17,30};
  Fill(18,1000,1000);Grid.Element[18].id=SimHashes.PhytoOil;
  drinker.Tick();Check(!drinker.CanSeekLiquid,"moss rejects oil");
  Grid.Element[18].id=SimHashes.Water;drinker.water=180;drinker.Tick();Check(!drinker.CanSeekLiquid,"moss waits until below 180");
  drinker.water=179;drinker.Tick();Check(drinker.CanSeekLiquid&&drinker.LiquidStand==30&&!drinker.CanSip,"moss seeks clean water from shore");
  drinker.BeginLiquid();drinker.Sip(true);drinker.Tick();Check(!drinker.pending,"moss cannot drink remotely");
  thirsty.transform.pos=Grid.CellToPosCBC(30);drinker.Tick();Check(drinker.pending&&SimMessages.cell==18,"moss drinks after arrival");
  Game.Instance.massConsumedCallbackManager.Complete(.8f);drinker.water=199.75f;
  drinker.RanchBusy=true;drinker.Tick();
  Check(!drinker.CanSeekLiquid&&!drinker.CanSip&&!drinker.pending,"yield drinking for rancher");
  drinker.RanchBusy=false;drinker.Tick();
  Check(Math.Abs(SimMessages.mass-.25f)<.001f,"moss limits last sip");
  Game.Instance.massConsumedCallbackManager.Complete(.25f);Check(!drinker.CanSip&&drinker.water==200,"moss stops at capacity");
  Fill(18,0,1000);
  var moss=At(19).Add(new SlimeLife());moss.species=Species.Lookup("PuddingMossySlime");Fill(19,.11f,1000);Grid.Element[19].id=SimHashes.Water;
  moss.Tick();moss.BeginLiquid();moss.Sip(true);moss.Tick();Check(SimMessages.mass==.11f&&SimMessages.cell==19,"last puddle");
  Game.Instance.massConsumedCallbackManager.Complete(.11f);Check(Math.Abs(moss.water-160.11f)<.001f&&moss.gameObject.events==0,"no calories for moss");
  Array.Clear(Grid.Mass,0,144);
  Console.WriteLine("PASS "+(checks-old)+" liquid checks (real TickLiquid, SlimeSurface, simulated grid, nav and callbacks)");
  int wc=checks;
  foreach(var sp in Species.All){
   bool salt=sp.Key=="Tidal";
   bool eligible=salt||sp.Key=="Blue"||sp.Key=="Mud"||sp.Key=="Verdant"||sp.Key=="Amber"||sp.Key=="Resin";
   Check(sp.SeeksMoisture==(eligible||sp.Bubble),"water species "+sp.Key);
   if(sp.Bubble){
    foreach(bool young in new[]{false,true}){
     var b=At(16);var bath=b.Add(new SlimeLife());bath.species=sp;
     var flight=young?null:b.Add(new BubbleFlight());bath.BindBathFlight();
     b.GetComponent<Navigator>().reachable=new[]{16,30};
     Fill(18,1210,1210);Grid.Element[18].id=SimHashes.Water;bath.WetTick(6);Check(!bath.CanVisit,"water is not bath");
     Grid.Element[18].id=SimHashes.Rich;Grid.Mass[18]=423.49f;bath.WetTick(6);Check(!bath.CanVisit,"shallow bath");
     Grid.Mass[18]=423.5f;bath.WetTick(6);Check(bath.CanVisit,"inclusive bath threshold");
     var arrival=b.GetComponent<Navigator>();
     var center=Grid.CellToPosCBC(30);
     b.transform.pos=center;b.transform.pos.x+=young?-.38f:.38f;
     arrival.moving=true;bath.WetTick(.2f);
     Check(!bath.InBath && bath.moistFor==0 && bath.CanVisit && Math.Abs(b.transform.pos.x-center.x)>.37f,"bath edge cannot finish navigation");
     arrival.moving=false;
     if(!young){
      var floating=b.Add(new SlimeSurface());floating.Spawn();flight.Flying=true;
      b.transform.pos.y+=.25f;Step(floating,3);
      Check(Math.Abs(b.transform.pos.y-center.y-.25f)<.001f,"flight must leave water without being pulled back");
      bath.WetTick(1);Check(bath.moistFor==0 && flight.foam==0,"overflight");
      flight.Flying=false;Step(floating,6);Check(Math.Abs(b.transform.pos.y-center.y)<.001f,"waterline restored on landing");
     }
     bath.WetTick(1);Check(bath.moistFor==600 && Grid.Mass[18]==423.5f && (young||flight.foam==100),"bath reward");
     Check(Math.Abs(b.transform.pos.x-center.x)<.001f && b.transform.pos.y==center.y,"center bath without changing height");
     bath.WetTick(10);Check(bath.moistFor==600,"refresh only");
     b.transform.pos=Grid.CellToPosCBC(16);
     if(young){
      bath.WetTick(6);Check(!bath.CanVisit,"juvenile waits for bath expiry");
     }else{
      flight.foam=28;bath.WetTick(6);Check(!bath.CanVisit,"28 still enough");
      flight.foam=27.99f;flight.Flying=true;bath.WetTick(6);Check(!bath.CanVisit,"no seeking mid-flight");
      flight.Flying=false;bath.WetTick(.2f);Check(bath.CanVisit && bath.moistFor>0,"low foam overrides active bath after landing");
      flight.foam=28;Check(!bath.CanVisit,"recovery cancels trip");
      flight.foam=21;bath.Held=true;bath.WetTick(6);Check(!bath.CanVisit,"low foam held");
      bath.Held=false;bath.RanchBusy=true;bath.WetTick(6);Check(!bath.CanVisit,"low foam ranch busy");
      bath.RanchBusy=false;Grid.Mass[18]=423;bath.WetTick(6);Check(!bath.CanVisit,"low foam still requires full bath threshold");
      Grid.Mass[18]=423.5f;bath.WetTick(6);Check(bath.CanVisit,"low foam retry");
      b.transform.pos=Grid.CellToPosCBC(30);bath.WetTick(.2f);
      Check(flight.foam==100 && bath.moistFor==600 && !bath.CanVisit,"low foam bath refill");
      b.transform.pos=Grid.CellToPosCBC(16);
     }
     bath.WetTick(600);Check(bath.moistFor==0,"bath expired");
     Grid.Mass[18]=0;
    }
   }
   if(sp.Key=="Resin"){
    var resin=At(16);var r=resin.Add(new SlimeLife());r.species=sp;
    resin.GetComponent<Navigator>().reachable=new[]{16,30};
    Fill(18,1020,1020);Grid.Element[18].id=SimHashes.Water;r.WetTick(6);Check(!r.CanVisit,"resin rejects water");
    Grid.Element[18].id=SimHashes.Basic;Grid.Mass[18]=356.99f;r.WetTick(6);Check(!r.CanVisit,"basic shallow");
    Grid.Mass[18]=357;r.WetTick(6);Check(r.CanVisit,"basic edge");
    resin.transform.pos=Grid.CellToPosCBC(30);r.WetTick(600);
    Check(r.ResinBonus==1 && r.chance==0 && Grid.Mass[18]==357,"basic only");
    Fill(18,423.49f,1210);Grid.Element[18].id=SimHashes.Rich;r.WetTick(1);Check(r.ResinBonus==1,"rich shallow");
    Grid.Mass[18]=423.5f;r.baby=true;r.WetTick(600);Check(r.ResinBonus==2 && r.chance==0 && r.exposure==0,"baby no mutation");
    r.baby=false;r.WetTick(59);Check(r.chance==0 && r.exposure==59,"partial");
    resin.transform.pos=Grid.CellToPosCBC(16);r.WetTick(1);Check(r.chance==.01f && r.ResinBonus==2,"off pool");
    r.WetTick(602);Check(Math.Abs(r.chance-.1f)<.0001 && r.exposure==59 && r.ResinBonus==0,"cap elapsed at expiry");
    r.WetTick(600);Check(r.exposure==59,"pause");
    resin.transform.pos=Grid.CellToPosCBC(30);r.WetTick(1);Check(Math.Abs(r.chance-.11f)<.0001,"resume");
    Fill(18,357,1020);Grid.Element[18].id=SimHashes.Basic;r.WetTick(599);Check(r.ResinBonus==2,"no downgrade");
    r.WetTick(1);Check(r.ResinBonus==1 && Math.Abs(r.chance-.21f)<.0001,"basic cannot extend rich");
    Grid.Mass[18]=0;continue;
   }
   if(!eligible)continue;
   var actor=At(16);var life=actor.Add(new SlimeLife());life.species=sp;
   var routeToWater=actor.GetComponent<Navigator>();routeToWater.reachable=new[]{16,17,30};
   Fill(18,500,salt?1100:1000);Grid.Element[18].id=salt?SimHashes.Water:SimHashes.SaltWater;
   life.WetTick(6);Check(!life.CanVisit,"reject wrong liquid");
   Grid.Element[18].id=salt?SimHashes.SaltWater:SimHashes.Water;
   Grid.Mass[18]=salt?385:350;life.WetTick(6);Check(!life.CanVisit,"strict threshold");
   Grid.Mass[18]+=1;routeToWater.reachable=new[]{16};life.WetTick(6);Check(!life.CanVisit,"unreachable");
   routeToWater.reachable=new[]{16,30};life.WetTick(6);Check(life.CanVisit&&life.Pool==30,"reach surface");
   life.RanchBusy=true;Check(!life.CanVisit,"interrupt pool trip");life.WetTick(.2f);
   Check(life.Pool==-1,"no pool reservation while being groomed");
   life.RanchBusy=false;life.WetTick(6);Check(life.CanVisit,"resume seeking water");
   Grid.Mass[18]=0;life.WetTick(.2f);Check(!life.CanVisit,"dry target");
   Grid.Mass[18]=500;life.Held=true;life.WetTick(6);Check(!life.CanVisit,"bagged");
   life.Held=false;actor.transform.pos=Grid.CellToPosCBC(30);life.WetTick(.2f);
   Check(life.moistFor==600&&!life.CanVisit&&Grid.Mass[18]==500,"contact without consumption");
   actor.transform.pos=Grid.CellToPosCBC(16);life.WetTick(599);Check(life.moistFor==1&&!life.CanVisit,"retention");
   life.WetTick(6);Check(life.CanVisit,"seek again on expiry");Grid.Mass[18]=0;
  }
  Console.WriteLine("PASS "+(checks-wc)+" moisture checks");
  var start=checks;var princess=At(18).Add(new RoyalCall());
  var exp=Core(18,"ExperimentCore",1);
  Check(princess.Eat() && !exp.gameObject.activeInHierarchy && princess.affinity==2 && princess.coreKgToday==1,"same cell 1000g +2");
  var stack=Core(17,"BasicCore",12);
  for(int j=2;j<=5;j++) Check(princess.Eat() && princess.coreKgToday==j,"successive bites");
  var loaded=At(18).Add(new RoyalCall{lastCycle=princess.lastCycle,coreKgToday=princess.coreKgToday,affinity=princess.affinity,affinityRemainder=princess.affinityRemainder});
  for(int j=6;j<=10;j++) Check(loaded.Eat() && loaded.coreKgToday==j,"post reload bites");
  Check(!loaded.Eat() && stack.FetchTotalAmount==3 && loaded.affinity==3 && loaded.affinityRemainder==8 && RoyalGift.Points(loaded.AffinityTenths)=="3.8","mixed 10kg limit");
  GameClock.Instance.cycle++; Check(loaded.Eat()&&loaded.coreKgToday==1&&loaded.affinity==4&&loaded.affinityRemainder==0&&stack.FetchTotalAmount==2,"next cycle reset");
  Check(loaded.Find(),"locate before cancel");loaded.BeginRequest();stack.reserved=2;Check(!loaded.SwallowCore()&&loaded.coreKgToday==1,"reserved before swallow");loaded.EndRequest();
  stack.reserved=0;stack.storage=new object();Check(!loaded.Eat(),"stored");
  stack.storage=null;stack.PrimaryElement.Mass=.999f;Check(!loaded.Eat(),"less than 1kg");
  stack.PrimaryElement.Mass=2;GameComps.Gravities.items.Add(stack.gameObject);Check(!loaded.Eat(),"in flight");GameComps.Gravities.items.Clear();
  var rival=At(18).Add(new RoyalCall());stack.PrimaryElement.Mass=1;
  Check(loaded.Find()&&rival.Find(),"two princesses");loaded.BeginRequest();rival.BeginRequest();
  Check(loaded.SwallowCore()&&!rival.SwallowCore()&&rival.affinity==0,"one payout");
  loaded.EndRequest();rival.EndRequest();
  var rainbow=Core(18,"RainbowCore",1);
  var charge=rainbow.gameObject.Add(new RainbowExposure{ConversionLocked=true});Check(!rival.Eat(),"conversion lock");
  charge.ConversionLocked=false;Check(rival.Eat()&&rival.affinity==1,"rainbow 1kg");
  var other=Core(18,"StarlightCore",10);rival.affinity=99;
  Check(rival.Eat()&&rival.affinity==100&&!rival.Eat()&&other.FetchTotalAmount==9,"cap stops feeding");
  foreach(var gift in RoyalGift.All){
    GameClock.Instance.cycle++;
    var actor=At(18).Add(new RoyalCall());var sample=Core(18,gift.id.Substring(7),11);
    int n=gift.id=="PuddingExperimentCore"||gift.id=="PuddingStarlightCore"?20:gift.id=="PuddingBasicCore"?2:
     gift.id=="PuddingLightCore"||gift.id=="PuddingMidCore"||gift.id=="PuddingFiberFeed"||gift.id=="PuddingMetalFeed"?5:10;
    for(int i=1;i<=10;i++) Check(actor.Eat() && actor.AffinityTenths==n*i && actor.coreKgToday==i,"10 consecutive bites "+gift.id+" "+i);
    Check(actor.affinity==n && actor.affinityRemainder==0 && sample.FetchTotalAmount==1 && !actor.Eat(),"cap "+gift.id);
  }
  Console.WriteLine("PASS "+(checks-start)+" feeding checks (mock pickups, real search and swallow methods)");
  WideSurfaceTests.Run();
  FloodEscapeTests.Run(grids);
 }
}
// One-dimensional floor links from the real validator, with a four-deep shaft
// beyond a two-high tunnel. The fixture drives the chore's callbacks explicitly.
class FloodEscapeTests
{
    static readonly MethodInfo prefix=typeof(SlimeEscape).GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static);
    static readonly FieldInfo rising=typeof(SlimeSurface).GetField("rising",BindingFlags.NonPublic|BindingFlags.Instance);
    static int passed;
    readonly NavGrid grid;
    readonly int dir,origin,exit;
    readonly bool wide;
    readonly GameObject go=new GameObject();
    readonly SlimeSurface surface;
    readonly Navigator nav;
    readonly DrowningMonitor monitor;
    readonly DrowningStates.Instance state;
    int Cell=>Grid.PosToCell(go);

    FloodEscapeTests(NavGrid grid,int dir)
    {
        this.grid=grid;this.dir=dir;
        wide=grid.id==SlimeSurfaceGrids.Large;
        origin=dir>0?14:(wide?20:21);
        exit=dir>0?18:(wide?16:17);
        Array.Clear(Grid.Solid,0,144);Array.Clear(Grid.Mass,0,144);Array.Clear(Grid.FakeFloor,0,144);
        for(int x=2;x<=9;x++){
            Grid.Solid[x]=true;
            bool tunnel=dir>0?x<6:x>5;
            if(tunnel)Grid.Solid[x+36]=true;
            for(int y=1;y<=(tunnel?2:4);y++){
                Grid.Element[x+12*y].defaultValues.mass=Grid.Mass[x+12*y]=1000;
            }
        }
        go.transform.pos=Grid.CellToPosCBC(origin);
        go.AddTag(SlimeFactory.Marker);
        nav=go.Add(new Navigator{NavGridName=grid.id,CurrentNavType=grid.id==SlimeSurfaceGrids.Young?NavType.Hover:NavType.Floor});
        go.Add(new KBatchedAnimController());
        monitor=go.Add(new DrowningMonitor{wide=wide});
        state=go.Add(new DrowningStates.Instance());
        surface=go.Add(new SlimeSurface());surface.Spawn();
        Tick(2);
        Check(Cell==origin && nav.CurrentNavType==NavType.Floor,"keep footing");
    }
    void Check(bool ok,string msg){if(!ok)throw new Exception(grid.id+" "+dir+" "+msg);}
    void Tick(int n){for(int i=0;i<n;i++)surface.Sim33ms(1f/30);}
    void Route()
    {
        var table=new NavTable();
        var nodes=new List<int>();
        for(int c=Cell;c>=14&&c<=(wide?20:21);c+=dir){
            grid.validator.UpdateCell(c,table,grid.bounds);
            if(!table.v[c,0])break;
            nodes.Add(c);
        }
        nav.reachable=nodes.ToArray();
    }
    bool Query()
    {
        Route();
        object[] args={state,false};
        bool vanilla=(bool)prefix.Invoke(null,args);
        return vanilla?new DrowningStates().UpdateSafeCell(state):(bool)args[1];
    }
    void Start()
    {
        int count=nav.queries;
        Check(Query() && state.safeCell==exit && !monitor.IsCellSafe(exit),"select submerged shaft");
        Check(nav.queries==count+1,"one search");
        Tick(10);
        Check(!nav.moving && Cell!=exit,"wait for post-animation");
        nav.GoTo(state.safeCell);
    }
    void Walk()
    {
        int count=nav.queries;
        while(Cell!=nav.reserved){
            int next=Cell+dir;
            go.transform.pos=Grid.CellToPosCBC(next);
            Tick(15);
            Check(Cell==next && nav.moving && nav.queries==count,"finish native transition");
            monitor.Tick(.5f);
        }
    }
    void Finish()
    {
        int count=nav.queries;
        nav.Stop(true,true);
        Check(surface.listeners.Count==0 && (bool)rising.GetValue(surface),"arrival arms ascent");
        Tick(11);
        Check(Cell==exit+12 && !monitor.IsCellSafe(Cell),"bounded vertical rise");
        float left=monitor.remaining;
        monitor.Tick(1);
        Check(monitor.remaining==left-1 && !Query() && nav.queries==count,"still drowning, no new route");
        Tick(38);
        Check(Cell==exit+48 && monitor.IsCellSafe(Cell) && !nav.moving,"clear entire body");
        monitor.Tick(1);
        Check(monitor.remaining>left-1,"recover only in air");
    }
    void Case(int scenario)
    {
        switch(scenario){
        case 0:
            Route();
            Check(!new DrowningStates().UpdateSafeCell(state),"native query has no dry goal");
            Start();Walk();Finish();
            break;
        case 1:
            for(int x=dir>0?8:2;x<=(dir>0?9:3);x++)
                for(int y=1;y<=4;y++)Grid.Mass[x+y*12]=0;
            Check(Query() && state.safeCell==(dir>0?20:(wide?14:15)) && nav.queries==1,"dry bank beyond shaft wins");
            nav.GoTo(state.safeCell);Walk();nav.Stop(true,true);Tick(4);
            Check(Cell==state.safeCell && monitor.IsCellSafe(Cell) && surface.listeners.Count==0,"bank arrival");
            break;
        case 2:
            for(int x=2;x<=9;x++) Grid.Solid[x+60]=true;
            for(int i=0;i<75;i++){
                Check(!Query() && state.safeCell==Grid.InvalidCell,"sealed");
                Tick(30);monitor.Tick(1);
            }
            Check(nav.queries==75 && monitor.remaining<=0 && Cell==origin,"no extra retries or timer reset");
            break;
        case 3:
            for(int x=4;x<=7;x++)Grid.Solid[x]=false;
            Check(!Query(),"unreachable shaft");Tick(90);Check(Cell==origin,"no horizontal swim");
            break;
        case 4:
            Start();
            Grid.Solid[origin+2*dir]=true;
            nav.Stop(false,true);Tick(30);
            Check(surface.listeners.Count==0 && !Query() && Cell==origin,"blocked route releases target");
            Grid.Solid[origin+2*dir]=false;
            Start();Walk();Finish();
            break;
        case 5:
            Start();
            for(int x=2;x<=9;x++)Grid.Solid[x+60]=true;
            Walk();nav.Stop(true,true);Tick(30);
            Check(!(bool)rising.GetValue(surface) && Cell==exit && !Query(),"shaft capped during walk");
            for(int x=2;x<=9;x++)Grid.Solid[x+60]=false;
            Tick(50);Check(Cell==exit+48,"resumes when reopened");
            break;
        case 6:
            Start();Walk();nav.Stop(true,true);Tick(11);
            Grid.Solid[exit+36]=true;Tick(45);
            Check(Cell==exit+(wide?12:24) && !monitor.IsCellSafe(Cell),"solid tile interrupts rise");
            Grid.Solid[exit+36]=false;Tick(50);
            Check(Cell==exit+48,"resume ascent");
            break;
        case 7:
            for(int x=2;x<=9;x++)Grid.Solid[x+36]=false;
            Check(!Query() && nav.queries==0,"open column");Tick(35);
            Check(Cell==origin+24,"rise at origin");
            break;
        case 8:
            Start();go.AddTag(GameTags.Stored);Tick(1);nav.Stop(true,true);Tick(35);
            Check(Cell==origin && surface.listeners.Count==0 && !Query(),"capture clears pending handoff");
            break;
        case 9:
            for(int x=2;x<=9;x++)Grid.Solid[x+60]=x!=exit%12;
            Check(Query()!=wide,"one-cell opening excludes large body");
            break;
        case 10:
            Start();Walk();nav.Stop(true,true);
            Grid.Solid[exit+48]=true;Tick(50);
            Check(Cell==exit && !(bool)rising.GetValue(surface),"roof closes before first ascent tick");
            Grid.Solid[exit+48]=false;Tick(50);
            Check(Cell==exit+48,"reopened after arrival");
            break;
        case 11:
            Start();Walk();
            Grid.Solid[exit+48+(wide&&dir<0?1:0)]=true;
            nav.Stop(true,true);Tick(15);
            Check(Query() && state.safeCell==exit+dir,"next reachable column replaces blocked shaft");
            nav.GoTo(state.safeCell);Walk();nav.Stop(true,true);Tick(50);
            Check(Cell==exit+dir+48 && surface.listeners.Count==0,"alternate arrival");
            break;
        }
        passed++;
    }
    public static void Run(Pathfinding paths)
    {
        object[] args={new GameObject().Add(new DrowningStates.Instance()),false};
        if(!(bool)prefix.Invoke(null,args))throw new Exception("intercepted non-slime");
        foreach(string name in new[]{"baby","adult","large","princess","queen"}){
            string id=name=="baby"?SlimeSurfaceGrids.Young:
              (name=="large"||name=="queen")?SlimeSurfaceGrids.Large:SlimeSurfaceGrids.Small;
            foreach(int direction in new[]{-1,1})
                for(int i=0;i<12;i++)new FloodEscapeTests(paths.grids[id],direction).Case(i);
            Console.WriteLine("RESULT "+name+" "+id+" 12 cases x 2 directions passed");
        }
        Console.WriteLine("PASS "+passed+" escape scenarios (5 profiles on 3 grids, simulated navigation)");
    }
}
