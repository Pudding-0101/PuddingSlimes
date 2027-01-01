using System;
using System.Collections.Generic;
using UnityEngine;
public sealed class GameClock {
 public static readonly GameClock Instance=new GameClock();
 public double now;
 public double GetTimeAsDouble()=>now;
}
namespace UnityEngine {
 public class Component {
  public GameObject gameObject;
  public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
  public bool TryGetComponent<T>(out T value) where T:class=>gameObject.TryGetComponent(out value);
  public Transform transform=>gameObject.transform;
 }
 public class GameObject {
  public WorldContainer GetMyWorld()=>WorldContainer.map;
  public bool deleted;
  public void DeleteObject(){deleted=true;}
  public string GetProperName()=>PrefabID()?.name??"object";
  public T GetSMI<T>() where T:class=>GetComponent<T>();
  public int starts,stops,finishes;
  public void Trigger(int id,object data){
   if(id==(int)GameHashes.WorkableStartWork)starts++;
   if(id==(int)GameHashes.WorkableStopWork)stops++;
   if(id==(int)GameHashes.WorkableCompleteWork)finishes++;
  }
  public int cell;public Transform transform=new Transform(); public bool activeInHierarchy=true;
  public List<Component> parts=new List<Component>();
  public T Add<T>() where T:Component,new(){var t=new T();t.gameObject=this;parts.Add(t);return t;}
  public T GetComponent<T>() where T:class=>parts.Find(x=>x is T) as T;
  public bool TryGetComponent<T>(out T t) where T:class{t=GetComponent<T>();return t!=null;}
  public Tag nutrient;
  public object definition;
  public T GetDef<T>() where T:class=>definition as T;
  public T[] GetComponents<T>()where T:class=>parts.FindAll(x=>x is T).ConvertAll(x=>x as T).ToArray();
  public Tag sourceTag;public bool operational;
  public Tag variety;public bool HasTag(Tag t)=>(operational && t==GameTags.Operational) ||
   (!ReferenceEquals(sourceTag,null) && t==sourceTag) ||(!ReferenceEquals(nutrient,null) && t==nutrient) || !ReferenceEquals(variety,null) && (t==GameTags.Seed || t==variety);
  public T AddOrGet<T>() where T:Component,new()=>GetComponent<T>()??Add<T>();
  public Tag id;public Tag PrefabID()=>id??nutrient;
 }
 public struct Vector2{public static Vector2 zero;}
 public struct Vector3{public float z;}
 public class Transform{public Vector3 position;public void SetPosition(Vector3 v){}}
 public static class Mathf{
  public static int Abs(int a)=>Math.Abs(a);
  public static int Max(int a,int b)=>Math.Max(a,b);
  public static float Max(float a,float b)=>Math.Max(a,b);
  public static float Min(float a,float b)=>Math.Min(a,b);
 }
}
public class Tag{public string Name=>name;public string name;public static bool operator ==(Tag a,string b)=>a?.name==b;public static bool operator !=(Tag a,string b)=>!(a==b);public override int GetHashCode()=>1;public override bool Equals(object b)=>ReferenceEquals(this,b);public static Tag Invalid;public static implicit operator Tag(int i)=>null;public static implicit operator Tag(string i)=>new Tag{name=i};}
namespace KSerialization {
 public class Serialize:Attribute{}
 public class SerializationConfig:Attribute{public SerializationConfig(int i){}}
 public static class MemberSerialization{public const int OptIn=1;}
}
namespace HarmonyLib{
 public class AccessTools{
  public static System.Reflection.FieldInfo Field(Type t,string n)=>t.GetField(n);
  public static System.Reflection.MethodInfo Method(Type t,string n)=>t.GetMethod(n);
 }
}
public class KMonoBehaviour:Component{protected virtual void OnSpawn(){}protected virtual void OnCleanUp(){}public void Init()=>OnSpawn();}
public interface ISim200ms{}
public interface ISim1000ms{void Sim1000ms(float dt);}
public interface IResearchCenter{}
public class GeoTunerWorkable:Workable{}
public class GeoTunerSwitchGeyserWorkable:Workable{}
public class ArtifactAnalysisStationWorkable:Workable{}
public class KPrefabID:Component{static int next;public int InstanceID=++next;}
public class Ref<T>{T v;public Ref(T x){v=x;}public T Get()=>v;}
public class Notification{public static Transform focus; public bool playSound;public Notification(string s,int n,Func<object,object,string> f,bool expires,Transform click_focus,bool clear_on_click,bool show_dismiss_button){focus=click_focus;}}
public class NotificationType{public const int BadMinor=1;}
public class Notifier:Component{public static int alerts,removed,sounds; public void Add(Notification n){alerts++;if(n.playSound)sounds++;} public void Remove(Notification n){removed++;}}
public class GameTags{
 public static Tag Garbage=new Tag(),Equipped=new Tag(),Entombed=new Tag(),StoredPrivate=new Tag();
 public class Creatures{public static Tag ReservedByCreature=new Tag();}
 public static Tag Operational=new Tag(),LiquidSource=new Tag(),GasSource=new Tag();public static Tag Stored=new Tag(),MarkedForMove=new Tag(),Creature=new Tag(),Egg=new Tag(),Seed=new Tag();}
public class GameComps{
 public static GameComps Gravities=new GameComps();public static GameComps Fallers=new GameComps();
 public bool Has(GameObject o)=>false; public void Remove(GameObject o){} public void Add(GameObject o,Vector2 v){}
}
public enum GameHashes{WorkableStartWork,WorkableStopWork,WorkableCompleteWork}
public class Building:Component{public BuildingDef Def=new BuildingDef();}
public class BuildingDef{public string RequiredSkillPerkID;}
public enum ObjectLayer{Pickupables,Building,FoundationTile,ReplacementTile,Backwall,ReplacementBackwall,PlasticTile,GasConduit,GasConduitTile,ReplacementGasConduit,GasConduitConnection,LiquidConduit,LiquidConduitTile,ReplacementLiquidConduit,LiquidConduitConnection,SolidConduit,SolidConduitTile,ReplacementSolidConduit,SolidConduitConnection,LadderTile,ReplacementLadder,Wire,WireTile,ReplacementWire,WireConnectors,LogicGate,LogicWire,LogicWireTile,ReplacementLogicWire,TravelTube,TravelTubeTile,ReplacementTravelTube,TravelTubeConnection,AttachableBuilding,Gantry,NumLayers}
public static class STRINGS{public static class UI{public static string StripLinkFormatting(string s)=>s;}}
public class FertilizationMonitor{
 public class Def{public Nutrient[] consumedElements;}
 public class Instance:Component{
  public class Flag{public bool Get(Instance i)=>i.fertilized;}
  public readonly Flag isFertilized=new Flag();
  public Instance sm=>this; public Instance fertilizerStorage=>this;
  public Storage target;public bool fertilized;public int updates;
  public GameObject Get(Instance i)=>i.target?.gameObject;
  public void UpdateFertilization(float dt){
   updates++;fertilized=dt>0 && target.items.Exists(o=>o.HasTag(gameObject.GetDef<Def>().consumedElements[0].tag));
  }
 }
}
public struct Nutrient{public Tag tag;}
public class FarmStore:Workable{
 public float amount;
 public float GetMassAvailable(Tag t)=>amount;
 public float capacity=100;public float RemainingCapacity()=>capacity-amount;
}
public class ManualDeliveryKG:Component{
 public bool FillToCapacity;
 public void RequestDelivery(){if(DebugFetchList==null)MakeOrder(DebugStorage);}
 public bool isActiveAndEnabled=true,IsPaused;
 public FetchList2 DebugFetchList; public Storage DebugStorage;
 public Tag RequestedItemTag;public float Capacity;public Tag[] ForbiddenTags;
 public int updates,aborts;
 public void AbortDelivery(string why){
  if(DebugStorage.amount<=0)throw new Exception("retired before delivery");
  aborts++;DebugFetchList=null;
 }
 public void UpdateDeliveryState(){updates++;}
 public void MakeOrder(Storage store,bool busy=false){
  DebugStorage=store;
  DebugFetchList=new FetchList2{Destination=store,InProgress=busy};
  DebugFetchList.FetchOrders.Add(new FetchOrder2{Destination=store,Tags={RequestedItemTag},TotalAmount=Capacity-store.amount});
 }
}
public class FarmMaterial{public float Mass=1,MassPerUnit=1;public Element Element=new Element{IsSolid=true};}
public class Element{public bool IsLiquid,IsGas,IsSolid;public byte hardness;}
public enum NavType{Floor}
public interface INavDoor{bool isSpawned{get;}}
public class Door:Component,INavDoor{
 public enum ControlState{Auto,Opened,Locked}
 public ControlState CurrentState;
 public bool isSpawned{get;set;}=true;
 public bool isSealed,open,horizontal;
 public bool ShouldBlockFallingSand=>horizontal;
 public int opens,closes,group=3;
 public readonly Dictionary<int,int> masks=new Dictionary<int,int>();
 public void Open(){opens++;}
 public bool IsOpen()=>open;
 public void Close(){closes++;}
}
public static class BionicDoorModels{
 public static int Id(int tier)=>-100-tier;
 public const int RobotId=-3;
}
public class WorldContainer{
 public static readonly WorldContainer map=new WorldContainer();
 public bool red,yellow;
 public bool IsRedAlert()=>red;
 public bool IsYellowAlert()=>yellow;
}
public class PriorityScreen{public enum PriorityClass{idle=-1,basic,high,personalNeeds,topPriority,compulsory}}
public struct PrioritySetting{
 public PriorityScreen.PriorityClass priority_class;public int priority_value;
 public PrioritySetting(PriorityScreen.PriorityClass group,int n){priority_class=group;priority_value=n;}
}
public class Prioritizable:Component{
 public PrioritySetting value=Chore.DefaultPrioritySetting;
 public PrioritySetting GetMasterPriority()=>value;
}
public class ChoreGroup{public string Id;}
public class ChoreType{
 public ChoreGroup[] groups=new[]{new ChoreGroup{Id="Hauling"}};
 public int priority,interruptPriority;
 public HashSet<Tag> tags=new HashSet<Tag>(),interruptExclusion=new HashSet<Tag>();
}
public class Db{
 public Db ChoreTypes=>this;
 public ChoreType Deconstruct=new ChoreType(),FlipCompost=new ChoreType();
 public ChoreType Uproot=new ChoreType(),BuildUproot=new ChoreType();
 public ChoreType TopPriority=new ChoreType{interruptPriority=100};
 static readonly Db instance=new Db();
 public static Db Get()=>instance;
 public Db AttributeConverters=>this;
 public Db SkillPerks=>this;
 public class Perk{public string Id;}
 public Perk CanDeepFry=new Perk{Id="fry"},CanSushiBar=new Perk{Id="sushi"};
 public Perk CanElectricGrill=new Perk{Id="grill"},CanGasRange=new Perk{Id="range"};
 public Perk CanCraftElectronics=new Perk{Id="CanCraftElectronics"},CanMakeMissiles=new Perk{Id="CanMakeMissiles"};
 public class Rate{public float multiplier,baseValue;public Rate(float factor){multiplier=factor;}}
 public Rate SeedHarvestChance=new Rate(.033f),DiggingSpeed=new Rate(.25f),ConstructionSpeed=new Rate(.25f),HarvestSpeed=new Rate(.05f),
  PlantTendSpeed=new Rate(.025f),MachinerySpeed=new Rate(.1f),CookingSpeed=new Rate(.05f),ResearchSpeed=new Rate(.4f),PilotingSpeed=new Rate(.025f);
}
namespace TUNING{
 public class DUPLICANTSTATS{
  public static readonly DUPLICANTSTATS STANDARD=new DUPLICANTSTATS();
  public DUPLICANTSTATS Light=>this;
  public int NO_LIGHT; public float LIGHT_WORK_EFFICIENCY_BONUS=.15f;
 }
}
public class Grid{
 public static int[] LightIntensity=new int[CellCount];
 public static bool HasPermission(int cell,int primary,int group,int from,NavType type){
  var door=Objects[cell,(int)ObjectLayer.Building].GetComponent<Door>();
  if(group!=-3 || primary>=-100)throw new Exception("bad model or group");
  int mask=door.masks.TryGetValue(primary,out int custom)?custom:door.group;
  int dir=door.horizontal ? from/WidthInCells-cell/WidthInCells : cell%WidthInCells-from%WidthInCells;
  return dir==0 || (mask & (dir<0?1:2))!=0;
 }
 const int CellCount=64*32;
 public static int WidthInCells=64;
 public static int[] WorldIdx=new int[CellCount];
 public static bool[] Solid=new bool[CellCount],Foundation=new bool[CellCount],CritterImpassable=new bool[CellCount],HasDoor=new bool[CellCount],HasLadder=new bool[CellCount],FakeFloor=new bool[CellCount];
 public static Element[] Element=new Element[CellCount];
 public static GameObject[,] Objects=new GameObject[CellCount,(int)ObjectLayer.NumLayers];
 public static bool IsValidCell(int c)=>c>=0&&c<CellCount;
 public static bool AreCellsInSameWorld(int a,int b)=>true;
 public static bool FastTestLineOfSightSolid(int x,int y,int u,int v)=>
  y!=v || Math.Abs(x-u)!=2 || !Solid[(x+u)/2+y*WidthInCells];
 public static int PosToCell(GameObject o)=>o.cell;
 public enum SceneLayer{Ore,Creatures}
 public static Vector3 CellToPosCBC(int c,SceneLayer l)=>new Vector3();
}
public class Operational:Component{public bool IsOperational,IsFunctional=true,active;public void SetActive(bool v){active=v;}}
public class RoomTracker:Component{public bool valid=true;public bool IsInCorrectRoom()=>valid;}
public class PowerControlStationConfig{
 public const string ROLE_PERK="CanPowerTinker";
 public static Tag TINKER_TOOLS=new Tag(),MATERIAL_FOR_TINKER=new Tag();
}
namespace Pudding.Slimes {
 public static class AmmoniaMatter {
  public sealed class TestElement {readonly Tag tag;public TestElement(string id){tag=id;}public Tag CreateTag()=>tag;}
  public static readonly TestElement Granules=new TestElement("PuddingUrea"),Aqueous=new TestElement("PuddingAmmoniaSolution");
 }
}
namespace Pudding.Slimes.Chemistry {
 // This harness uses ordinary fabricators. PulseStockTests exercises the real
 // pulse reactor and the TNT-specific reserve against the game assemblies.
 internal static class PulseStock {
  internal static float FetchAmount(ComplexRecipe.Part part,ComplexFabricator machine)=>part.amount;
 }
 public static class AdvancedToolsConfig {public const string ID="PuddingAdvancedFarmTools";}
 public static class AdvancedFarmConfig {
  public const string ID="PuddingAdvancedFarmStation",Boost="PuddingAdvancedFarmTinker";
  public static bool Ready(Storage bin)=>bin!=null && bin.FindFirstWithMass(FarmStationConfig.MATERIAL_FOR_TINKER,5)!=null &&
   bin.GetMassAvailable(AmmoniaMatter.Granules.CreateTag())>=3 && bin.GetMassAvailable(AmmoniaMatter.Aqueous.CreateTag())>=2;
 }
}
public class FarmStationConfig{
 public static Tag TINKER_TOOLS=new Tag(),MATERIAL_FOR_TINKER=new Tag();
}
namespace Klei.AI{
 public class Effects:Component{
  public bool active;public float timeRemaining;
  public bool HasEffect(string id)=>active;
  public Effects Add(string id,bool save){active=true;timeRemaining=600;return this;}
 }
}
public class TinkerStation:Workable{
 public Chore chore;public float massPerTinker=5;
 public Tag inputMaterial=FarmStationConfig.MATERIAL_FOR_TINKER,outputPrefab=FarmStationConfig.TINKER_TOOLS;
 public override float GetWorkTime()=>15;
 public Pickupable product;
 public void OnCompleteWork(object worker){
  var store=GetComponent<Storage>();if(store.amount<massPerTinker)throw new Exception("free tool");
  store.amount-=massPerTinker;chore=null;
  var o=new GameObject{cell=gameObject.cell,nutrient=outputPrefab};product=o.Add<Pickupable>();
  product.PrimaryElement.Mass=product.PrimaryElement.MassPerUnit=massPerTinker;
  product.objectLayerListItem=product.pickupable=product;Grid.Objects[o.cell,0]=o;
 }
}
public class Tinkerable:Workable{
 public Tag tinkerMaterialTag=FarmStationConfig.TINKER_TOOLS;
 public float tinkerMass=5,tinkerMaterialAmount=1,effectMultiplier=.1f;
 public string addedEffect="FarmTinker";public bool userMenuAllowed=true;public Chore chore;public bool shown;
 public override float GetWorkTime()=>15;
 public void OnFetchComplete(Chore c){chore=new Chore();}
 public void UpdateChore(){if(GetComponent<Klei.AI.Effects>().active){chore.Cancel("satisfied");chore=null;}}
 public void UpdateVisual(){shown=true;}
}
public static class Components{
 public static class Uprootables {
  public static List<Uprootable> Items=new List<Uprootable>();
  public static event Action<Uprootable> OnAdd,OnRemove;
  public static void Add(Uprootable p){Items.Add(p);OnAdd?.Invoke(p);}
  public static void Remove(Uprootable p){Items.Remove(p);OnRemove?.Invoke(p);}
 }
 public static class Harvestables {
  public static List<Harvestable> Items=new List<Harvestable>();
  public static event Action<Harvestable> OnAdd,OnRemove;
  public static void Add(Harvestable p){Items.Add(p);OnAdd?.Invoke(p);}
  public static void Clear(){foreach(var p in Items)OnRemove?.Invoke(p);Items.Clear();}
 }
}
public class Uprootable:Workable{
 public bool IsMarkedForUproot,allowed=true;
 public Chore chore;
 public int removed;
 public bool HasChore()=>chore!=null;
 public bool CanUproot()=>allowed && removed==0;
 public Chore Mark(bool build=false){
  IsMarkedForUproot=true;
  return chore=new Chore{choreType=build?Db.Get().ChoreTypes.BuildUproot:Db.Get().ChoreTypes.Uproot};
 }
 public void Cancel(){chore?.Cancel("user");chore=null;IsMarkedForUproot=false;}
 public override float GetWorkTime()=>12.5f;
 public virtual void Uproot(){
  removed++;chore=null;IsMarkedForUproot=false;
  var harvest=GetComponent<Harvestable>();if(harvest!=null)harvest.CanBeHarvested=false;
 }
}
public class SeedProducer:Component{public float seedDropChances=.1f;}
public class Harvestable:Workable{
 public object completed_by;public float chance;
 public bool CanBeHarvested;public Chore chore;public int count;
 public override float GetWorkTime()=>2;
 public void Harvest(){chance=GetComponent<SeedProducer>()?.seedDropChances??0;count++;CanBeHarvested=false;chore=null;}
}
public class Chore{
 public bool isComplete=>cancelled;
 public Workable target;
 public static PrioritySetting DefaultPrioritySetting=new PrioritySetting(PriorityScreen.PriorityClass.basic,5);
 public ChoreType choreType=new ChoreType();public int priorityMod,id;
 public PrioritySetting masterPriority=DefaultPrioritySetting;
 public delegate bool Fn(ref Precondition.Context c,object data);
 public struct Precondition{public struct Context{
  public int failedPreconditionId,personalPriority,cost,priority,priorityMod,interruptPriority;
  public PrioritySetting masterPriority;public Chore chore;
  public void SetPriority(Chore c){priority=c.choreType.priority;priorityMod=c.priorityMod;interruptPriority=c.choreType.interruptPriority;}
  public int CompareTo(Context other){
   int result=masterPriority.priority_class-other.masterPriority.priority_class;
   if(result==0)result=personalPriority-other.personalPriority;
   if(result==0)result=masterPriority.priority_value-other.masterPriority.priority_value;
   if(result==0)result=priority-other.priority;
   if(result==0)result=priorityMod-other.priorityMod;
   if(result==0)result=other.cost-cost;
   if(result==0)result=(chore?.id??-1)-(other.chore?.id??-1);
   return result;
  }
 } public string id,description;public int sortOrder;public bool canExecuteOnAnyThread;public Fn fn;}
 public class Entry{public Precondition gate;public object data;}
 List<Entry> conditions=new List<Entry>();
 public List<Entry> GetPreconditions()=>conditions;
 public void AddPrecondition(Precondition gate,object data){conditions.Add(new Entry{gate=gate,data=data});}
 public bool Available(){var ctx=new Precondition.Context();foreach(var e in conditions)if(!e.gate.fn(ref ctx,e.data))return false;return true;}
public object driver;public bool cancelled;public void Cancel(string why){cancelled=true;} public bool IsValid()=>true;}
public class Automatable:Component{public bool only=true;public bool GetAutomationOnly()=>only;}
public class StandardChoreBase:Chore{
 public Action<Chore> onCleanup,onComplete;
 public void Succeed(string reason){if(cancelled)throw new Exception("cancelled order");cancelled=true;onComplete?.Invoke(this);onCleanup?.Invoke(this);}
}
public class Edible:Component{public float Calories=1000000;}
public class KBatchedAnimController:Component{public void SetPositionPercent(float p){}}
public class PartyCakeWorkable:Workable{}
public class FoodSmokerWorkableEmpty:Workable{}
public class SpiceGrinder{
 public class Option{}
 public Option SelectedOption=new Option();
 public Edible CurrentFood=new Edible();
 public bool ready=true;public int batches;
 public bool CanSpice(float calories)=>ready;
 public void UpdateFoodSymbol(){}
 public void SpiceFood(){batches++;}
}
public class SpiceGrinderWorkable:Workable{
 public SpiceGrinder Grinder=new SpiceGrinder();
 public float GetTotalSpeedModifier()=>1;
}
namespace Pudding.Slimes.Chemistry{
 public class KegFinish:Workable{
  public int batches;public bool enabled=true;
  public bool ReadyForSlime(Chore task)=>enabled;
  public void StartSlimeVent(){}
  public void StopSlimeVent(){}
  public void FinishForSlime(Chore task){batches++;}
 }
}
public class Storage:FarmStore{
 public bool IsEmpty()=>amount<=0;
 public Action released;
 public GameObject Drop(GameObject o){
  if(items.Remove(o)){o.GetComponent<Pickupable>().storage=null;released?.Invoke();}
  return o;
 }
 public float MassStored(){float kg=0;foreach(var o in items)kg+=o.GetComponent<Pickupable>().PrimaryElement.Mass;return kg;}
 public List<GameObject> items=new List<GameObject>();public bool allowItemRemoval=true;
 public float storageFullMargin=.001f;
 public bool byTag;
 public float GetAmountAvailable(Tag t){
  if(!byTag)return (t==FarmStationConfig.TINKER_TOOLS || t==PowerControlStationConfig.TINKER_TOOLS)?amount/5f:amount;
  float n=0;foreach(var o in items)if(o.HasTag(t))n+=o.GetComponent<Pickupable>().PrimaryElement.Mass;return n;
 }
 public void ConsumeIgnoringDisease(Tag t,float units){amount-=units*5;}
 public object FindFirstWithMass(Tag t,float n)=>amount>=n?this:null;
 public bool reject;
 public Action onStored;
 public GameObject Store(GameObject obj,bool quiet){if(reject)return null;items.Add(obj);amount+=obj.GetComponent<Pickupable>().PrimaryElement.Mass;onStored?.Invoke();return obj;}
}
public class FetchList2{
 public bool InProgress;
 public List<FetchOrder2> FetchOrders=new List<FetchOrder2>();
 public Storage Destination;public bool IsComplete=>FetchOrders.Count==0;
 public bool cancelled;public void Cancel(string reason){cancelled=true;}
}
public class FetchOrder2{
 public Storage Destination;public Tag RequiredTag;public Tag[] ForbiddenTags;
 public HashSet<Tag> Tags=new HashSet<Tag>();public float TotalAmount;public bool InProgress;
 public List<FetchChore> Chores=new List<FetchChore>{new FetchChore()};
 public Action<FetchOrder2,Pickupable> OnComplete,OnBegin;
 public FetchChore.MatchCriteria Criteria;
 public void Cancel(string why){Chores.Clear();}
 public void Submit(Action<FetchOrder2,Pickupable> done,bool check,Action<FetchOrder2,Pickupable> start){Chores.Add(new FetchChore());}
}
public class FetchChore:Chore{
 public enum MatchCriteria{MatchID,MatchTags} public static float GetMassPerUnit(Tag t)=>1;
public object fetcher;public Tag[] forbiddenTags;}
public struct Offset{public int x,y;}
public class ProgressBar:Component{
 public static readonly Dictionary<GameObject,ProgressBar> shown=new Dictionary<GameObject,ProgressBar>();
 public GameObject target; public Func<float> read;
 public static ProgressBar CreateProgressBar(GameObject o,Func<float> value){
  if(shown.ContainsKey(o))throw new Exception("duplicate work bar");
  return new ProgressBar{gameObject=new GameObject(),target=o,read=value};
 }
 public void SetVisibility(bool on){if(on)shown.Add(target,this);else shown.Remove(target);}
 public static float Value(Component target)=>shown.TryGetValue(target.gameObject,out var bar)?bar.read():-1;
}
public class Workable:Component{
 public bool nativeSkill,shownMissing;public int refreshCount;
 public static Action<object,object> UpdateStatusItemDispatcher=(o,d)=>{
  var w=(Workable)o;w.refreshCount++;
  w.shownMissing=!Pudding.Slimes.BionicSkillWatch.Include(w.nativeSkill,w);
 };
 public bool alwaysShowProgressBar,visible;
 public void ShowProgressBar(bool show){visible=show;}
 public bool requireMinionToWork;public string requiredSkillPerk;
 public Db.Rate AttributeConverter=Db.Get().MachinerySpeed;
 public bool lightEfficiencyBonus=true;
 public float minimumAttributeMultiplier=.5f,boost,WorkTimeRemaining,workTime=1;
 public float GetTotalEfficiencyBoost()=>boost;
 public float GetPercentComplete()=>1-WorkTimeRemaining/workTime;
 public virtual float GetWorkTime()=>workTime;
 public object worker;public object GetWorker()=>worker;
 public virtual bool WorkTick(object worker,float dt)=>false;
 public List<Offset> GetOffsets()=>this is Bottler?new List<Offset>{new Offset()}:
  this is Storage?new List<Offset>{new Offset{x=-1},new Offset{x=1},new Offset{y=1},new Offset{x=2}}:
  new List<Offset>{new Offset{x=-1},new Offset{x=1}};
}
public class Diggable:Workable{
 public static Dictionary<int,Diggable> map=new Dictionary<int,Diggable>();
 public static Diggable GetDiggable(int c)=>map.TryGetValue(c,out var d)?d:null;
 public Chore chore=new Chore();public bool WillDigTile()=>true;
 public int ticks;public float delta;
 public override bool WorkTick(object w,float dt){delta=dt;ticks++;if(ticks==3)Grid.Solid[gameObject.cell]=false;return false;}
}
public class ManuallySetRemoteWorkTargetComponent:Component{public Chore RemoteDockChore;}
public class CompostWorkable:Workable{
 public override bool WorkTick(object worker,float dt)=>(WorkTimeRemaining-=dt)<0;
}
public class Deconstructable:Workable{
 public bool allowDeconstruction=true;public Chore chore;public int refunds;
 public bool IsMarkedForDeconstruction()=>chore!=null;
 public override bool WorkTick(object worker,float dt)=>(WorkTimeRemaining-=dt)<0;
 public void OnCompleteWork(object worker){if(chore==null || !allowDeconstruction)throw new Exception("invalid refund");refunds++;chore=null;}
}
public class Constructable:Workable{public FetchList2 fetchList;public Chore buildChore;public int completed;
 public float delta;public override bool WorkTick(object w,float dt){delta=dt;return true;} public void OnCompleteWork(object x){buildChore=null;completed++;}}
public class SingleEntityReceptacle:Workable{public FetchChore fetchChore;public GameObject Occupant;public void OnDepositObject(GameObject o){Occupant=o;fetchChore=null;}}
public class PlantablePlot:SingleEntityReceptacle{public bool AcceptsFertilizer=true;public Tag requestedEntityTag,requestedEntityAdditionalFilterTag;public bool IsValidEntity(GameObject g)=>true;}
public class ComplexRecipe{public float time;public struct Part{public Tag material;public float amount;} public Part[] ingredients;}
public class ComplexFabricator:Component{
 public bool duplicantOperated=true;public bool HasWorker,WaitingForWorker;public Chore chore;public ComplexRecipe CurrentWorkingOrder;public Workable Workable;
 public Storage inStorage,outStorage;public ComplexRecipe recipe;public int batches=1,completed;
 public List<FetchList2> DebugFetchLists=new List<FetchList2>();
 public ComplexRecipe[] GetRecipes()=>new[]{recipe};
 public int GetRecipePrefetchCount(ComplexRecipe r)=>batches;
 public void SetQueueDirty(){
  if(inStorage.byTag){foreach(var part in recipe.ingredients)if(inStorage.GetAmountAvailable(part.material)<part.amount)return;}
  else if(inStorage.amount<recipe.ingredients[0].amount)return;
  CurrentWorkingOrder=recipe;WaitingForWorker=true;chore=new Chore{masterPriority=GetComponent<Prioritizable>()?.value??Chore.DefaultPrioritySetting};
 }
 public float OrderProgress; public void CompleteWorkingOrder(){completed++;CurrentWorkingOrder=null;WaitingForWorker=false;chore=null;}
}
public class Bottler:Workable{public Storage storage;public float userMaxCapacity;}
public class LiquidPumpingStation:Workable{}
public class Pickupable:Component{
 public object OnTake=new object();
 public Pickupable TakeUnit(float count)=>Split(count,true);
 public Pickupable Take(float kg)=>Split(kg,false);
 Pickupable Split(float n,bool seed){
  if(n>=(seed?TotalAmount:PrimaryElement.Mass)){
   // The native Remove path leaves the pointer set until the next OnStore.
   storage?.items.Remove(gameObject);
   return this;
  }
  var obj=new GameObject{nutrient=gameObject.nutrient,variety=gameObject.variety};
  var part=obj.Add<Pickupable>();
  if(seed){part.TotalAmount=n;TotalAmount-=n;}
  else{part.PrimaryElement.Mass=n;PrimaryElement.Mass-=n;}
  return part;
 }
 public bool CouldBePickedUpByMinion(int id)=>FetchTotalAmount>ReservedAmount || FindReservedAmount(id)>0;
 public Workable targetWorkable;
 public float FetchTotalAmount=>!ReferenceEquals(gameObject.variety,null)?TotalAmount:PrimaryElement.Mass;
 int owner=-1;public int Reserve(string why,int id,float kg){owner=id;ReservedAmount=kg;return id;}
 public float FindReservedAmount(int id)=>id==owner?ReservedAmount:0;
 public void Unreserve(string why,int id){if(owner==id){ReservedAmount=0;owner=-1;}}

 public FarmMaterial PrimaryElement=new FarmMaterial();
 public Pickupable objectLayerListItem,nextItem,pickupable;public Storage storage;public bool wasAbsorbed;public float ReservedAmount;
 public float TotalAmount;
}
namespace Pudding.Slimes{
 public class SlimeText{internal static string Fmt(string zh,string en,params object[] args)=>string.Format(zh,args);public static string Pick(string a,string b)=>a;}
 public class BionicSlots:Component{public static readonly HashSet<BionicSlots> Active=new HashSet<BionicSlots>(); public int[] bonus=new int[8];public int FixedBonus(int i)=>bonus[i];
  public int Assigned(int i)=>bonus[i];
  public int FreePoints;
  public bool AdjustPool(int i,int delta){
   if(delta>FreePoints || bonus[i]+delta<0)return false;
   bonus[i]+=delta;FreePoints-=delta;return true;
  }}
 public static class Goods{public const string Coconut="PuddingCoconut";}
 public static class ValeRules{public const string Berry="PuddingBubbleberryPlant";}
 public static class PuddingPuffpodConfig{public const string PlantId="PuddingPuffpod";}
 public static class Dewdrop{public const string Glowcap="PuddingGlowcap";}
 public static class LemonRules{public const string Branch="PuddingLemonTreeBranch";}
 public sealed class LemonBranchCut:Uprootable{}
 public sealed partial class BionicLeash {
    // Native DLC adapters are tested against Assembly-CSharp by ApiTests.
    Chore royalTask; int researchRank=3; LiquidPumpingStation pump;
    readonly Dictionary<Workable,Chore> royalTasks=new Dictionary<Workable,Chore>();
    bool RoyalReady(Workable site,Chore task)=>false;
    void StopRoyal(){} void StopPump(){} void PlanRoyal(){} void WorkRoyal(float dt){}
    bool RoyalMachine(ComplexFabricator machine)=>false;
    internal void TestResearch(int rank){researchRank=rank;}
    internal void TestScan(bool partial=false){
     int c=Grid.PosToCell(gameObject);
     if(partial)ExploreDelivery(c,anchor);else Explore(c);
    }
    bool PumpReady(LiquidPumpingStation well,Pickupable p,int at)=>false;
    void IndexPump(GameObject o,int c){} bool DrawLiquid(float dt)=>false;
    bool PilotTick(float dt)=>false;
    bool piloting=>false;
  internal static bool TestSowable(Pickupable p)=>Sowable(p);
  internal static void TestHarvest(Harvestable p,int level)=>HarvestCrop(p,level);
 }
 public class BionicParts{public const string Bench="PuddingSlimeWorkbench",Assembly="PuddingSlimeAssembler",Ruin="PuddingDerelictAssembler";public static int TestTier=1;public static int Tier(Tag t)=>TestTier;}
 public partial class BionicCharger:Component{public void ReleaseForDismantle(BionicSlots unit){unit.GetComponent<BionicCharge>().Charging=false;} public static HashSet<BionicCharger> Posts=new HashSet<BionicCharger>();public bool Powered=true; public float FreeCargo=BionicRules.DockCapacity;
  public bool HasLockerBay;public readonly HashSet<Tag> selected=new HashSet<Tag>();
  internal bool Collects(Tag tag)=>selected.Contains(tag);
  public bool transfer;
  public bool AcceptCargo(BionicCargo cargo,bool animate){
    if(!transfer || !cargo.Loaded || FreeCargo<cargo.Carried || cargo.gameObject.cell!=gameObject.cell)return false;
    FreeCargo-=cargo.Carried;cargo.Loaded=false;cargo.Full=false;return true;
  }
 }
 public class BionicCharge:Component{
  public bool InTransit;
  public float j=18000;
  public bool Low=>BionicRules.ForceCharge(j,36000);
  public bool TopUp=>BionicRules.IdleCharge(j,36000);
  public bool HasEnergy=>j>0;
  public bool NeedsCharge=>j<36000;
  public bool ReadyToMove=>HasEnergy && !Charging && !InDockQueue && !WaitingForRoom;
  public bool CanAnimate=>HasEnergy;
  public bool WaitingForRoom,InDockQueue,Stranded,Charging,Visible=true;
  public void Travel(float dt,bool idle=false){j=BionicRules.Drain(j,BionicParts.TestTier,dt,idle);}
 }
 public sealed partial class BionicCargo:Component{
  public bool? receipt;public Tag lastInput;
  public void TraceDelivery(GameObject o,Tag tag,float before,float after,bool? fed){receipt=fed;lastInput=tag;}
  readonly Storage hold=new Storage();
  public BionicCargo(){
   hold.released=()=>{Loaded=false;carried=null;onSplit?.Invoke();};
  }
  GameObject Absorb(GameObject obj){
   var p=obj.GetComponent<Pickupable>();
   if(Loaded && carried!=null && carried!=p){carried.PrimaryElement.Mass+=p.PrimaryElement.Mass;p.wasAbsorbed=true;return carried.gameObject;}
   carried=p;Loaded=true;hold.items.Clear();hold.items.Add(obj);p.storage=hold;return obj;
  }
  public bool Loaded,Full; public float Carried=>Loaded?100:0;
  public bool SeedFreight=>carried!=null;
 public Pickupable carried;
 public int SeedLimit(Pickupable p)=>(int)p.TotalAmount;
 public Pickupable PickSeed(Pickupable p,int n){
   if(n>p.TotalAmount)return null;
   p.TotalAmount-=n;Loaded=true;var o=new GameObject{variety=p.gameObject.variety};
   carried=o.Add<Pickupable>();carried.TotalAmount=n;Absorb(o);return carried;
 }
 public float limit=1000;public int pickups;
 public float AmountFor(Pickupable p,float demand)=>Math.Min(limit,Math.Min(demand,p.FetchTotalAmount));
 public bool CanSplit(Pickupable p,float demand)=>!Loaded && demand>0 && p.FetchTotalAmount>p.ReservedAmount && (p.PrimaryElement.MassPerUnit<=demand || p.PrimaryElement.Mass<=demand);
 public Action onSplit;
 public Pickupable PickSupply(Pickupable p,float demand){
  pickups++;float mass=Math.Min(limit,Math.Min(p.PrimaryElement.Mass,demand));
  var o=new GameObject{nutrient=p.gameObject.nutrient};carried=o.Add<Pickupable>();
  carried.PrimaryElement.Mass=mass;p.PrimaryElement.Mass-=mass;Absorb(o);return carried;
 }
 BionicLeash leash=>GetComponent<BionicLeash>();
 float FreeCapacity()=>limit-Carried;
  public void CollectTarget(Pickupable p){
   var part=SweepPortion(p,SweepMass(p,gameObject.cell));
   if(part!=null){Loaded=true;part.gameObject.activeInHierarchy=false;}
  }
 }
 public class BionicActions{public static float Duration(int dx,int dy)=>Math.Abs(dy)==2?.8f:Math.Abs(dx)==2?.64f:.4f;public const float StepTime=.4f;}
 public class BionicMotion:Component{
  public float HatchTravel=>0f;
  public bool Moving,Busy;
  public void StopAction(bool a){Busy=Moving=false;}
  public bool pickupLeft;
  public string played;public bool BeginWork(string s,bool l){if(s=="pickup")pickupLeft=l;played=s;Busy=true;return true;}
  public void BeginStep(int c,int n,bool carry=false){
    var b=GetComponent<BionicLeash>();if(!b.CanLand(c,n))throw new Exception("illegal step");
    if(!b.CheckStep(c,n,out bool ready) || !ready)return;
    b.Land(c,n);gameObject.cell=n;
  }
 }
 class Test{
  static int checks;
  static void Check(bool b,string s){checks++;if(!b)throw new Exception(s);}
  static Diggable Dig(int c){var d=new GameObject{cell=c}.Add<Diggable>();Grid.Solid[c]=true;Grid.Element[c]=new Element();Diggable.map[c]=d;return d;}
  static BionicLeash NewUnit(int c){
   var o=new GameObject{cell=c};var u=o.Add<BionicLeash>();o.Add<KPrefabID>();o.Add<BionicCharge>();
   o.Add<BionicMotion>();o.Add<BionicSlots>();o.Add<BionicCargo>();u.Init();return u;
  }
  static void SkillWarningTest(int h){
   var station=new GameObject{cell=h+4};
   var geo=station.Add<GeoTunerWorkable>();geo.requiredSkillPerk="AllowGeyserTuning";
   var swap=station.Add<GeoTunerSwitchGeyserWorkable>();swap.requiredSkillPerk=geo.requiredSkillPerk;
   var lab=station.Add<ArtifactAnalysisStationWorkable>();lab.requiredSkillPerk="Analysis";
   var unknown=station.Add<Workable>();unknown.requiredSkillPerk=geo.requiredSkillPerk;
   foreach(var w in station.GetComponents<Workable>())Workable.UpdateStatusItemDispatcher(w,null);
   var watch=station.GetComponent<BionicSkillWatch>();
   Check(watch!=null && geo.shownMissing && swap.shownMissing && lab.shownMissing,"no duplicate or bionic");
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   for(int tier=1;tier<=4;tier++){
    BionicParts.TestTier=tier;
    var u=NewUnit(h);var frame=u.GetComponent<BionicSlots>();BionicSlots.Active.Add(frame);
    var charge=u.GetComponent<BionicCharge>();u.Assign(post);u.TestScan();
    void Missing(bool missing,string context){
     watch.Sim1000ms(1);
     Check(geo.shownMissing==missing && lab.shownMissing==missing && swap.shownMissing==missing &&
       unknown.shownMissing && unknown.refreshCount==1,context);
    }
    Missing(tier!=4,"royal research only "+tier);
    var kitchen=new GameObject{cell=h+2,id="CookingStation"};
    var prep=kitchen.Add<ComplexFabricator>();
    prep.Workable=kitchen.Add<Workable>();prep.Workable.AttributeConverter=Db.Get().CookingSpeed;
    kitchen.Add<Operational>().IsOperational=true;
    prep.Workable.requiredSkillPerk=kitchen.Add<Building>().Def.RequiredSkillPerkID="grill";
    Check(BionicSkillWatch.Include(false,prep.Workable)==(tier>=2),"kitchen status matches tier "+tier);
    u.ShiftPriority(BionicRules.Cooking,-5);
    Check(!BionicSkillWatch.Include(false,prep.Workable),"disabled cooking never hides missing worker");
    u.ShiftPriority(BionicRules.Cooking,3);
    var solder=new GameObject{cell=h+2,id="AdvancedCraftingTable"};
    var craft=solder.Add<ComplexFabricator>();
    craft.Workable=solder.Add<Workable>();solder.Add<Operational>().IsOperational=true;
    craft.Workable.requiredSkillPerk=solder.Add<Building>().Def.RequiredSkillPerkID="CanCraftElectronics";
    Check(!BionicSkillWatch.Include(false,craft.Workable),"insufficient machinery");
    frame.bonus[4]=11;
    Check(BionicSkillWatch.Include(false,craft.Workable)==(tier>=3),"eligible soldering operator "+tier);
    craft.Workable.requiredSkillPerk="Other";
    Check(!BionicSkillWatch.Include(false,craft.Workable),"unrelated skill stays visible");
    frame.bonus[4]=0;
    if(tier==4){
     int n=geo.refreshCount;
     u.TestScan(true);Missing(false,"short delivery path retains full map");
     Check(geo.refreshCount==n,"no repeated status rebuild");
     u.TestResearch(0);Missing(true,"research disabled");
     u.TestResearch(1);Missing(false,"research restored");
     u.SetPoweredOff(true);Missing(true,"manual shutdown");
     u.SetPoweredOff(false);Missing(false,"power restored");
     charge.j=0;Missing(true,"out of power");charge.j=10000;
     charge.InTransit=true;Missing(true,"carried unit");charge.InTransit=false;
     charge.Stranded=true;Missing(true,"stranded");charge.Stranded=false;
     Missing(false,"unit restored");
     station.cell=h+21*64;Missing(true,"outside the charger range");station.cell=h+4;
     Missing(false,"inside the charger range");
     Grid.WorldIdx[h+4]=1;Missing(true,"other asteroid");Grid.WorldIdx[h+4]=0;
     u.TestScan();Missing(false,"local");
     Grid.Solid[h+2]=Grid.Solid[h+2+64]=true;u.TestScan();Missing(true,"blocked work positions");
     Grid.Solid[h+2]=Grid.Solid[h+2+64]=false;u.TestScan();Missing(false,"path restored");
     geo.worker=new object();u.TestResearch(0);watch.Sim1000ms(1);Check(!geo.shownMissing,"preserve actual worker");
     geo.worker=null;geo.nativeSkill=true;Workable.UpdateStatusItemDispatcher(geo,null);
     n=geo.refreshCount;watch.Sim1000ms(1);
     Check(!geo.shownMissing && geo.refreshCount==n,"native skill always enough");
     geo.nativeSkill=false;Workable.UpdateStatusItemDispatcher(geo,null);Missing(true,"native skill lost");
     u.TestResearch(3);Missing(false,"royal fallback");
     u.Assign(null);Missing(true,"post removed");u.Assign(post);u.TestScan();Missing(false,"reassigned");
    }
    u.Assign(null);BionicSlots.Active.Remove(frame);Missing(true,"frame removed");
   }
   Check(BionicSlots.Active.Count==0,"no stale roster");
   BionicParts.TestTier=1;
   Console.WriteLine("PASS geotuner and science warnings, skills, paths, assignment, power and native fallback");
  }
  static void AutoCollectTest(int h){
   var crop=new Tag{name="BasicPlantFood"};var other=new Tag{name="Dirt"};
   for(int tier=1;tier<=3;tier++){
    BionicParts.TestTier=tier;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();post.transfer=true;
    var second=new GameObject{cell=h+1};second.Add<KPrefabID>();second.Add<BionicCharger>().selected.Add(crop);
    var unit=NewUnit(h);unit.Assign(post);unit.GetComponent<BionicCharge>().j=36000;
    var cargo=unit.GetComponent<BionicCargo>();int dest=h+8;
    var food=new GameObject{cell=dest,nutrient=crop};var p=food.Add<Pickupable>();p.PrimaryElement.Mass=12;
    var rock=new GameObject{cell=dest,nutrient=other};var b=rock.Add<Pickupable>();
    b.objectLayerListItem=b.pickupable=b;b.nextItem=p;p.pickupable=p.objectLayerListItem=p;Grid.Objects[dest,0]=rock;
    void Run(int ticks){for(int j=0;j<ticks;j++)unit.Sim200ms(.2f);}
    Run(15);Check(unit.gameObject.cell==h && p.ReservedAmount==0 && food.activeInHierarchy,"empty filter ignores other station");
    post.selected.Add(crop);unit.ShiftPriority(0,-5);Run(12);
    Check(unit.gameObject.cell==h && food.activeInHierarchy,"supply disabled");
    unit.ShiftPriority(0,3);p.ReservedAmount=1;Run(12);
    Check(unit.gameObject.cell==h && p.ReservedAmount==1,"do not take an existing reservation");
    p.ReservedAmount=0;post.FreeCargo=0;Run(12);Check(food.activeInHierarchy && unit.gameObject.cell==h,"full locker");
    post.FreeCargo=8;p.PrimaryElement.MassPerUnit=3;
    Check(cargo.SweepMass(p,dest)==6,"whole units only");
    p.OnTake=null;Check(!cargo.CanTake(p,dest),"cannot split");p.OnTake=new object();
    p.PrimaryElement.MassPerUnit=1;var portion=cargo.SweepPortion(p,cargo.SweepMass(p,dest));
    Check(portion.PrimaryElement.Mass==8 && p.PrimaryElement.Mass==4,"large stack and small locker");
    post.FreeCargo=1000;food.sourceTag=GameTags.MarkedForMove;
    Check(!cargo.CanTake(p,dest),"moving an item takes precedence");food.sourceTag=null;
    p.storage=new Storage();Check(!cargo.CanTake(p,dest),"never empty other bins");p.storage=null;
    Check(!cargo.CanTake(p,h),"pickup requires contact");
    for(int i=0;i<25 && p.ReservedAmount==0;i++)Run(1);
    Check(p.ReservedAmount==4 && b.ReservedAmount==0 && food.activeInHierarchy,"target selected crop in mixed stack");
    post.selected.Clear();Run(25);
    Check(p.ReservedAmount==0 && food.activeInHierarchy && !cargo.Loaded,"cancel en route");
    post.selected.Add(crop);Run(60);
    Check(!food.activeInHierarchy && rock.activeInHierarchy && p.ReservedAmount==0 && !cargo.Loaded && post.FreeCargo==900,"collect and unload only selected food");
    unit.Assign(null);Grid.Objects[dest,0]=null;
   }
   BionicParts.TestTier=1;
  }
  static void UprootTest(int h){
   foreach(string mode in new[]{"basic","middle","off","both","build","cancel","replace","busy","unmarked","blocked","unrelated","outside","two","removed"}){
    BionicParts.TestTier=mode=="basic"?1:mode=="middle"?2:3;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var unit=NewUnit(h);unit.Assign(post);unit.GetComponent<BionicCharge>().j=36000;
    unit.ShiftPriority(1,-5);
    if(mode=="off")unit.ShiftPriority(3,-5);
    var motion=unit.GetComponent<BionicMotion>();
    var plant=new GameObject{cell=h+(mode=="outside"?21:4)};
    var root=plant.Add<Uprootable>();
    var ticket=root.Mark(mode=="build");
    if(mode=="unmarked")root.Cancel();
    if(mode=="blocked")root.allowed=false;
    if(mode=="unrelated")ticket.choreType=new ChoreType();
    if(mode=="build")unit.GetComponent<BionicSlots>().bonus[3]=8;
    Harvestable ripe=null;Chore harvest=null;
    if(mode=="both" || mode=="busy" || mode=="cancel"){
     ripe=plant.Add<Harvestable>();ripe.CanBeHarvested=true;
     harvest=ripe.chore=new Chore();Components.Harvestables.Add(ripe);
     if(mode=="busy")harvest.driver=new object();
    }
    BionicLeash other=null;
    void Run(int ticks){for(int j=0;j<ticks;j++){unit.Sim200ms(.2f);other?.Sim200ms(.2f);}}
    if(mode=="removed")Run(2);
    Components.Uprootables.Add(root);
    if(mode=="removed"){Components.Uprootables.Remove(root);Run(18);}
    if(mode=="two"){
     other=NewUnit(h);other.Assign(post);other.GetComponent<BionicCharge>().j=36000;
    }
    for(int j=0;j<28 && !motion.Busy;j++)Run(1);
    if(mode=="basic" || mode=="middle" || mode=="off" || mode=="busy" || mode=="unmarked" ||
      mode=="blocked" || mode=="outside" || mode=="unrelated" || mode=="removed"){
     Check(root.removed==0 && ticket.Available() && unit.gameObject.cell==h && ProgressBar.Value(root)<0,"no uprooting "+mode);
    }else{
     Check(!ticket.Available() && motion.played=="dig_loop" && unit.Activity().Contains("拔除"),"agricultural digging clip "+mode);
     float expected=mode=="build"?.3f:.22f;
     Check(Math.Abs(ProgressBar.Value(root)-expected/12.5f)<.0001f,"harvest speed, native duration "+mode);
     if(ripe!=null)Check(!harvest.Available() && ripe.count==0,"ripe crop reserved with root");
     if(mode=="two")Check(!other.GetComponent<BionicMotion>().Busy,"no duplicate worker");
     if(mode=="cancel" || mode=="replace"){
      Run(12);root.Cancel();
      if(mode=="replace")root.Mark();
      Run(1);Check(ticket.Available() && ProgressBar.Value(root)<0 && root.removed==0,"cancel drops bar and releases order");
      if(mode=="cancel"){
       Check(harvest.Available(),"release harvest on uproot cancellation");
       Run(35);Check(ripe.count==1 && root.removed==0,"harvest resumes after cancel");
      }else{
       Run(46);Check(root.removed==0,"replacement does not inherit old work");
       Run(30);Check(root.removed==1,"replacement completes once");
      }
     }else{
      Run(mode=="build"?40:55);
      Check(root.removed==0 && ProgressBar.Value(root)>.95f,"not before duration");
      Run(1);
      Check(root.removed==1 && ticket.cancelled && ProgressBar.Value(root)<0,"one native removal, meter cleared "+mode);
      if(ripe!=null)Check(ripe.count==0,"no double harvest");
     }
    }
    unit.Assign(null);other?.Assign(null);
    if(mode!="removed")Components.Uprootables.Remove(root);
    Components.Harvestables.Clear();
   }
   BionicParts.TestTier=1;
  }
  static void GrowthTest(int h){
   for(int tier=1;tier<=4;tier++){
    BionicParts.TestTier=tier;
    var u=NewUnit(h);
    Check(u.Level==0 && u.LevelPercent==0 && u.Points==0 && u.NextCost==600,"new chassis starts at zero");
    int strength=u.Skill(0);
    for(int rank=0;rank<10;rank++){
     int seconds=600+rank*300;
     Check(u.NextCost==seconds && u.Points==rank,"linear cost and available points");
     u.Earn(seconds-1);
     Check(u.Level==rank && u.LevelPercent==99,"not yet at threshold");
     u.Earn(1);
     Check(u.Level==rank+1 && u.Points==rank+1 && u.LevelPercent==(rank==9?100:0),"one point per threshold");
    }
    u.Earn(60000);
    Check(u.Level==10 && u.NextCost==0 && u.Points==10 && u.LevelPercent==100,"hard cap");
    if(tier<3)Check(!u.AddPoint(4) && u.Points==10,"locked skills");
    for(int i=0;i<10;i++)Check(u.AddPoint(0),"spend one point");
    Check(!u.AddPoint(1) && u.Skill(0)==strength+10 && u.Points==0 && u.Level==10,"no eleventh point");
    var pool=u.GetComponent<BionicSlots>();
    int chips=(tier==4?5:tier)*10;
    pool.FreePoints=chips;
    int cap=10+chips;
    u.SetAllocation(0,"999");
    Check(u.Allocation(0)==cap && u.Points==0 && pool.bonus[0]==chips,"joint cap");
    u.SetAllocation(0,"0");u.SetAllocation(5,"999");
    Check(u.Allocation(5)==(tier==1?0:cap) && u.Points==(tier==1?cap:0),"refund and reassign to unlocked cooking");
    if(tier>1){
     u.SetAllocation(5,"7");
     Check(u.Points==cap-7 && pool.FreePoints==chips && u.Skill(5)==BionicRules.Initial(tier,5)+7,"refund chip points first");
    }
   }
   BionicParts.TestTier=3;
   var pct=NewUnit(h);
   for(int i=1;i<100;i++){pct.Earn(6);Check(pct.LevelPercent==i,"exact percent boundary");}
   var bot=NewUnit(h);
   bot.Earn(3375);
   Check(bot.Level==3 && bot.Points==3 && bot.LevelPercent==45 && bot.NextCost==1500,"level 3 45/100");
   bot.AddPoint(4);
   var restored=NewUnit(h);
   var fields=typeof(BionicLeash).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   foreach(var field in fields)if(field.Name=="spentLevelPoints" || field.Name=="totalWorkSeconds"){
    Check(field.IsDefined(typeof(KSerialization.Serialize),false),"saved growth field");
    object value=field.GetValue(bot);field.SetValue(restored,value is int[] a?a.Clone():value);
   }
   Check(restored.Level==3 && restored.Points==2 && restored.LevelPercent==45 && restored.Skill(4)==bot.Skill(4),"restored progress");
   restored.Earn(825);Check(restored.Level==4 && restored.Points==3,"continue after reload");
   var unit=NewUnit(h);
   for(int i=0;i<2999;i++)unit.Earn(.2f);
   Check(unit.Level==0 && unit.LevelPercent==99,"simulation tick precision");
   unit.Earn(.2f);Check(unit.Level==1 && unit.LevelPercent==0,"3000 ticks");
   unit.Earn(900.25f);Check(unit.Level==2 && Math.Abs(unit.LevelSeconds-.25)<.001,"carry excess time");
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();var u2=NewUnit(h);
   var charge=u2.GetComponent<BionicCharge>();u2.Assign(post);charge.j=36000;
   for(int i=0;i<50;i++)u2.Sim200ms(.2f);
   Check(u2.LevelSeconds==0,"idle no experience");
   charge.j=0;u2.Earn(30);charge.j=36000;
   charge.Charging=true;u2.Earn(30);charge.Charging=false;
   charge.InDockQueue=true;u2.Earn(30);charge.InDockQueue=false;
   charge.InTransit=true;u2.Earn(30);charge.InTransit=false;
   charge.Stranded=true;u2.Earn(30);charge.Stranded=false;
   charge.WaitingForRoom=true;u2.Earn(30);charge.WaitingForRoom=false;
   Check(u2.LevelSeconds==0,"sleep, charge, queue and blocked states excluded");
   var dig=Dig(h+6);
   for(int i=0;i<20 && u2.gameObject.cell==h;i++)u2.Sim200ms(.2f);
   Check(dig.ticks==0 && u2.LevelSeconds>0,"outbound travel before work counts");
   Check(!dig.visible,"no digging bar on the way");
   for(int i=0;i<30 && dig.ticks<3;i++)u2.Sim200ms(.2f);
   Check(dig.visible,"digging uses native progress");
   double earned=u2.LevelSeconds;
   Check(dig.ticks==3 && Math.Abs(earned-2.6)<.001,"five steps and three work ticks");
   for(int i=0;i<30 && u2.gameObject.cell!=h;i++)u2.Sim200ms(.2f);
   Check(u2.gameObject.cell==h && u2.LevelSeconds==earned,"empty return excluded");
   Check(!dig.visible,"digging bar released");
   u2.GetComponent<BionicCargo>().Loaded=true;u2.CountTravel(.4f);
   Check(Math.Abs(u2.LevelSeconds-earned-.4)<.001,"loaded return counts");
   u2.Assign(null);Diggable.map.Remove(h+6);Grid.Solid[h+6]=false;
   BionicParts.TestTier=1;
  }

  static void SaveNormalizationTest(int h){
   var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
   var ranksField=typeof(BionicLeash).GetField("ranks",flags);
   var spentField=typeof(BionicLeash).GetField("spentLevelPoints",flags);
   Check(ranksField!=null && spentField!=null,"growth array fields");
   Check(ranksField.IsDefined(typeof(KSerialization.Serialize),false) && spentField.IsDefined(typeof(KSerialization.Serialize),false),"growth arrays saved");
   BionicParts.TestTier=3;
   BionicLeash Load(int[] ranks,int[] spent,int level=0){
    var o=new GameObject{cell=h};var u=o.Add<BionicLeash>();o.Add<KPrefabID>();o.Add<BionicCharge>();o.Add<BionicMotion>();o.Add<BionicSlots>();o.Add<BionicCargo>();
    ranksField.SetValue(u,ranks);spentField.SetValue(u,spent);
    typeof(BionicLeash).GetField("totalWorkSeconds",flags).SetValue(u,(double)BionicLeash.Threshold(level));
    u.Init();
    return u;
   }
   var unit=Load(null,null);
   var ranks=(int[])ranksField.GetValue(unit);var spent=(int[])spentField.GetValue(unit);
   Check(ranks.Length==6 && ranks[0]==3 && ranks[4]==3 && spent.Length==8 && spent[0]==0 && spent[4]==0,"null arrays reset");
   Check(unit.Learned(0)==BionicRules.Initial(3,0) && unit.Points==0 && unit.Priority(0)==3,"null arrays usable");
   unit=Load(new[]{5,5},new[]{1},2);
   ranks=(int[])ranksField.GetValue(unit);spent=(int[])spentField.GetValue(unit);
   Check(ranks.Length==6 && ranks[0]==5 && ranks[1]==5 && ranks[4]==3 && spent.Length==8 && spent[0]==1 && spent[4]==0 && unit.Points==1,"short arrays preserve existing values");
   unit=Load(new[]{2,0,4,5,1,3},new[]{1,0,2,0,1,6},5);
   Check(unit.Priority(0)==2 && unit.Priority(4)==1 && unit.Points==1,"extra fields ignored without erasing progress");
   unit=Load(new[]{-1,6,0,5,2},new[]{-3,99,10,11,4},10);
   ranks=(int[])ranksField.GetValue(unit);spent=(int[])spentField.GetValue(unit);
   Check(ranks[0]==0 && ranks[1]==5 && ranks[2]==0 && ranks[3]==5 && ranks[4]==2,"rank clamp");
   Check(spent[0]==0 && spent[1]==0 && spent[2]==10 && spent[3]==0 && spent[4]==0,"spent clamp");
   Check(unit.Learned(0)==BionicRules.Initial(3,0) && unit.Priority(1)==5 && unit.Points==0,"clamped arrays usable");
   unit=Load(new[]{3,2,1,0,5},new[]{1,0,2,0,0},3);
   ranks=(int[])ranksField.GetValue(unit);spent=(int[])spentField.GetValue(unit);
   Check(ranks[0]==3 && ranks[4]==5 && spent[0]==1 && spent[2]==2 && unit.Priority(5)==3 && spent[5]==0,"valid arrays kept, cooking defaults added");
   Check(unit.Learned(0)==BionicRules.Initial(3,0)+1 && unit.Priority(4)==5,"valid progress kept");
   Check(!unit.AddPoint(6) && !unit.AddPoint(7),"royal attributes locked below tier IV");
   BionicParts.TestTier=4;
   for(int level=1;level<=10;level++){
    unit=Load(null,new[]{0,0,0,0,level*2,0},level);
    Check(unit.GrowthPoints==level && unit.Allocation(4)==level && unit.Points==0,"legacy double growth stays in its original stat");
   }
   unit=Load(new[]{3,3,3,3,0,3},new[]{0,0,0,0,15,1},10);
   Check(unit.Allocation(4)==9 && unit.Allocation(5)==1 && unit.Points==0,"legacy six-stat growth scaled proportionally");
   unit=Load(null,new[]{0,0,0,0,0,0,8,12},10);
   Check(unit.Allocation(6)==4 && unit.Allocation(7)==6 && unit.Points==0,"legacy research and piloting preserve their shares");
   unit=Load(null,(int[])spentField.GetValue(unit),10);
   Check(unit.Allocation(6)==4 && unit.Allocation(7)==6 && unit.Points==0,"repeat load does not scale again");
   unit=Load(new[]{3,3,3,3,0,3},new[]{0,0,0,0,5,1},10);
   Check(unit.Skill(4)==10 && unit.Skill(5)==5 && unit.ResearchRate==1f && unit.PilotRate==1f && unit.Points==4,"retain six allocations within budget, no mechanical speed bonus");
   unit.GetComponent<BionicSlots>().FreePoints=50;
   unit.SetAllocation(6,"10");
   Check(unit.ResearchRate==5f && unit.PilotRate==1f && unit.Points==44,"research spends growth and chip points");
   unit.SetAllocation(7,"20");
   Check(unit.ResearchRate==5f && unit.PilotRate==1.5f && unit.Points==24,"piloting independent of research");
   unit.SetAllocation(6,"0");unit.SetAllocation(7,"0");
   Check(unit.Points==54 && unit.ResearchRate==1f && unit.PilotRate==1f,"royal refunds restore both rates");
   unit.SetAllocation(4,"0");unit.SetAllocation(5,"0");unit.SetAllocation(7,"100");
   Check(unit.Allocation(7)==60 && unit.Points==0 && !unit.AddPoint(6),"all eight attributes share the 60 point cap");
   BionicParts.TestTier=1;
  }

  static void IdleParking(int h){
   int w=Grid.WidthInCells;
   foreach(int tier in new[]{1,2,3})foreach(string mode in new[]{"flat","down","up","blocked","stepRear","work","locker","lockerQueue"}){
    int left=h-1,right=h+1;
    bool blocked=mode=="blocked" || mode=="stepRear" || mode=="work";
    BionicParts.TestTier=tier;
    Grid.HasDoor[left]=blocked;
    Grid.Solid[left]=mode=="up";
    if(mode=="down"){Grid.Solid[left-w]=false;Grid.Solid[left-2*w]=true;}
    if(mode=="stepRear"){
     Grid.Solid[right-w]=Grid.Solid[right+1-w]=false;
     Grid.Solid[right-2*w]=Grid.Solid[right+1-2*w]=true;
    }
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    post.HasLockerBay=mode.StartsWith("locker");
    var a=NewUnit(h);var b=NewUnit(h);var c=NewUnit(h);
    a.Assign(post);b.Assign(post);c.Assign(post);
    a.Sim200ms(.2f);a.BeginCharge();a.GetComponent<BionicCharge>().Charging=true;
    var pb=b.GetComponent<BionicCharge>();var pc=c.GetComponent<BionicCharge>();
    pb.j=35100;pc.j=34967; // 97%: the third unit is parking, not asking for power.
    if(mode=="lockerQueue")pb.j=pc.j=18000;
    void Tick(){GameClock.Instance.now+=.2;a.Sim200ms(.2f);b.Sim200ms(.2f);c.Sim200ms(.2f);}
    for(int i=0;i<8;i++)Tick();
    int front=right-(mode=="stepRear"?w:0)+(post.HasLockerBay?1:0);
    int other=blocked?front+1:left+(mode=="up"?w:mode=="down"?-w:0);
    Check(b.gameObject.cell==front && c.gameObject.cell==other && c.waitingCell==other,"three parked "+mode+" "+b.gameObject.cell+"/"+c.gameObject.cell+" reserved "+c.waitingCell);
    int changes=0;float before=pc.j;
    for(int n=0;n<100;n++){
     Tick();
     if(c.gameObject.cell!=other || b.gameObject.cell!=front)changes++;
    }
    if(mode=="lockerQueue")Check(changes==0 && pb.InDockQueue && pc.InDockQueue,"wait outside locker");
    else Check(changes==0 && !pc.InDockQueue && !c.WantsCharge(post) && c.Activity()=="站旁待命","stable idle slot "+mode);
    Check(Math.Abs(before-pc.j-new[]{40,48,60}[tier-1])<.5f,"idle draw "+mode);
    if(mode=="work" && tier==3){
     var dig=Dig(h+6);
     for(int n=0;n<16 && c.waitingCell>=0;n++){GameClock.Instance.now+=.2;c.Sim200ms(.2f);}
     Check(c.waitingCell<0 && !dig.chore.Available(),"parked rear takes new work");
     c.Assign(null);Diggable.map.Remove(h+6);Grid.Solid[h+6]=false;
    }else{
     pc.j=30000;
     for(int i=0;i<8;i++)Tick();
     Check(pc.InDockQueue && c.gameObject.cell==other,"park to queue "+mode);
     a.Assign(null);
     for(int i=0;i<16;i++)Tick();
     if(mode=="lockerQueue"){
      Check(b.gameObject.cell==h && !pb.InDockQueue && b.WantsCharge(post) && pc.InDockQueue,"cross locker to left dock in order");
      b.Assign(null);for(int i=0;i<16;i++)Tick();
     }
     Check(c.gameObject.cell==h && !pc.InDockQueue && c.WantsCharge(post),"queue to plug "+mode);
    }
    a.Assign(null);b.Assign(null);c.Assign(null);
    Grid.HasDoor[left]=Grid.Solid[left]=false;
    Grid.Solid[left-w]=Grid.Solid[right-w]=Grid.Solid[right+1-w]=true;
    Grid.Solid[left-2*w]=Grid.Solid[right-2*w]=Grid.Solid[right+1-2*w]=false;
   }
   BionicParts.TestTier=1;
  }
  static void IdleSearchThrottle(int h){
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   var a=NewUnit(h);var b=NewUnit(h);var c=NewUnit(h);
   foreach(var u in new[]{a,b,c}){u.Assign(post);u.GetComponent<BionicCharge>().j=36000;}
   void TickAll(){GameClock.Instance.now+=.2;a.Sim200ms(.2f);b.Sim200ms(.2f);c.Sim200ms(.2f);}
   for(int i=0;i<12;i++)TickAll();
   int ac=a.IdleSearchCount,bc=b.IdleSearchCount,cc=c.IdleSearchCount;
   int Searches()=>a.IdleSearchCount+b.IdleSearchCount+c.IdleSearchCount;
   int total=0,lastEvent=-99,minGap=999;
   for(int tick=0;tick<60;tick++){
    int before=Searches();
    TickAll();
    int delta=Searches()-before;
    Check(delta<=1,"idle searches at one stationary batch are serialized");
    if(delta>0){minGap=Math.Min(minGap,tick-lastEvent);lastEvent=tick;}
    total+=delta;
   }
   Check(minGap>=10,"station idle searches share a single 2 s cadence");
   Check(total>=5 && total<=6,"station idle search load bounded "+total);
   Check(a.IdleSearchCount>ac && b.IdleSearchCount>bc && c.IdleSearchCount>cc,"no starvation in fixed update order");
   int prior=c.IdleSearchCount;
   a.Assign(null);b.SetPoweredOff(true);
   for(int i=0;i<16;i++)TickAll();
   Check(c.IdleSearchCount>prior,"unbound and sleeping siblings cannot stall a search");
   a.Assign(null);b.Assign(null);c.Assign(null);
   BionicParts.TestTier=1;
  }
  static void SingleSide(int h){
   for(int tier=1;tier<=3;tier++)foreach(int dir in new[]{-1,1}){
    BionicParts.TestTier=tier;Grid.HasDoor[h-dir]=true;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var a=NewUnit(h);var b=NewUnit(h);var c=NewUnit(h);
    a.Assign(post);b.Assign(post);c.Assign(post);
    a.Sim200ms(.2f);a.BeginCharge();a.GetComponent<BionicCharge>().Charging=true;
    var pb=b.GetComponent<BionicCharge>();var pc=c.GetComponent<BionicCharge>();
    for(int i=0;i<5;i++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
    Check(pb.InDockQueue && pc.InDockQueue && b.gameObject.cell==h+dir && c.gameObject.cell==h+2*dir,"queue from one side");
    float j=pc.j;
    for(int i=0;i<10;i++)c.Sim200ms(.2f);
    Check(pc.j<j && !post.HasTurn(c) && c.gameObject.cell==h+2*dir,"rear waits with idle drain");
    a.Assign(null);
    for(int i=0;i<6;i++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
    Check(post.HasTurn(b) && b.gameObject.cell==h && c.gameObject.cell==h+dir && pc.InDockQueue,"rear advances without passing");
    b.Assign(null);c.Assign(null);Grid.HasDoor[h-dir]=false;
   }
   BionicParts.TestTier=1;
  }
  static void ReservationTest(int h){
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   var u=NewUnit(h);u.Assign(post);
   var d=Dig(h+6);var t=d.chore;
   u.Sim200ms(.2f);Check(!t.Available(),"dig reserved before arrival");
   u.Assign(null);Check(t.Available(),"unassign frees work");
   u.Assign(post);u.Sim200ms(.2f);Check(!t.Available() && t.GetPreconditions().Count==1,"gate reused");
   u.GetComponent<BionicMotion>().Moving=true;
   for(int j=0;j<62;j++)u.Sim200ms(.2f);
   Check(t.Available(),"stalled reservation released");
   u.GetComponent<BionicMotion>().Moving=false;u.Assign(null);Grid.Solid[h+6]=false;Diggable.map.Remove(h+6);
   var plant=new GameObject{cell=h+5}.Add<Harvestable>();plant.chore=new Chore();plant.CanBeHarvested=true;
   u.gameObject.cell=h;u.Assign(post);u.Sim200ms(.2f);
   Components.Harvestables.Add(plant);
   for(int i=0;i<10;i++)u.Sim200ms(.2f);
   Check(!plant.chore.Available(),"new crop indexed and reserved");
   u.GetComponent<BionicCharge>().InTransit=true;u.Sim200ms(.2f);
   Check(plant.chore.Available(),"capture frees native task");u.Assign(null);
   Components.Harvestables.Clear();BionicParts.TestTier=1;
  }
  static readonly string[] machines={"RockCrusher","MetalRefinery","GlassForge","SupermaterialRefinery",
   "DiamondPress","FabricatedWoodMaker","SludgePress","MilkPress","CraftingTable","ClothingFabricator",
   "SuitFabricator","ManualHighEnergyParticleSpawner"};
  static void BottlerTest(int h){
   BionicParts.TestTier=3;
   foreach(bool gas in new[]{false,true})
   foreach(string mode in new[]{"partial","whole","cancel","stop","drop","reduced","foreign","pump","unreachable","ground","wrong","otherReservation"}){
    if(gas && mode=="pump")continue;
    string label=(gas?"nitrogen ":"water ")+mode;
    int from=h-4,to=h+5;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var bot=NewUnit(h);bot.Assign(post);
    var motion=bot.GetComponent<BionicMotion>();
    var source=Grid.Objects[from,1]=new GameObject{cell=from,operational=true,id=gas?"GasBottler":"LiquidBottler"};
    var store=source.Add<Storage>();
    float need=gas?1:75,initial=mode=="whole"?need:gas?25:200;
    var fluid=new Tag{name=gas?"Nitrogen":"Water"};
    var item=new GameObject{cell=from,nutrient=fluid,sourceTag=gas?GameTags.GasSource:GameTags.LiquidSource};
    var p=item.Add<Pickupable>();p.storage=store;store.items.Add(item);
    p.PrimaryElement.Mass=initial;p.PrimaryElement.Element=new Element{IsGas=gas,IsLiquid=!gas};
    var b=source.Add<Bottler>();b.storage=store;b.userMaxCapacity=initial;b.workTime=1;
    p.targetWorkable=b;
    if(mode=="pump"){source.id="LiquidPumpingStation";p.targetWorkable=source.Add<LiquidPumpingStation>();}
    if(mode=="foreign")source.id="AnotherTank";
    if(mode=="wrong")item.sourceTag=gas?GameTags.LiquidSource:GameTags.GasSource;
    if(mode=="unreachable")Grid.Solid[from]=true;
    if(mode=="otherReservation"){
     var other=new GameObject{cell=from}.Add<Pickupable>();other.storage=store;other.ReservedAmount=1;
     store.items.Add(other.gameObject);
    }
    var dest=Grid.Objects[to,1]=new GameObject{cell=to,id=gas?BionicParts.Bench:"MilkPress"};
    dest.Add<Operational>().IsOperational=true;
    var machine=dest.Add<ComplexFabricator>();machine.Workable=dest.Add<Workable>();machine.inStorage=dest.Add<Storage>();
    var list=new FetchList2{Destination=machine.inStorage};
    var req=new FetchOrder2{Destination=machine.inStorage,TotalAmount=need,Criteria=FetchChore.MatchCriteria.MatchID};
    req.Tags.Add(fluid);list.FetchOrders.Add(req);
    machine.recipe=new ComplexRecipe{time=1,ingredients=new[]{new ComplexRecipe.Part{material=fluid,amount=need}}};
    machine.DebugFetchLists.Add(list);
    void Run(int ticks){
     for(int j=0;j<ticks;j++){
      if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
      bot.Sim200ms(.2f);
     }
    }
    store.allowItemRemoval=false;Run(12);
    Check(p.ReservedAmount==0 && bot.gameObject.cell==h,label+" filling");
    store.allowItemRemoval=true;b.userMaxCapacity=initial+1;Run(12);
    Check(p.ReservedAmount==0 && p.PrimaryElement.Mass==initial,label+" below configured fill");
    b.userMaxCapacity=initial;b.worker=new object();Run(12);
    Check(p.ReservedAmount==0 && bot.gameObject.cell==h,label+" occupied");b.worker=null;
    if(mode=="ground"){
     var floor=Grid.Objects[h+1,0]=new GameObject{cell=h+1,nutrient=fluid};
     var loose=floor.Add<Pickupable>();loose.PrimaryElement.Mass=need;loose.objectLayerListItem=loose.pickupable=loose;
     Run(40);Check(machine.inStorage.amount==need && p.PrimaryElement.Mass==initial,label+" loose stock first");
     Grid.Objects[h+1,0]=null;
    }else if(mode=="foreign" || mode=="pump" || mode=="wrong" || mode=="unreachable" || mode=="otherReservation"){
     Run(30);Check(p.ReservedAmount==0 && p.PrimaryElement.Mass==initial && req.Chores[0].Available() && machine.inStorage.amount==0,label+" denied");
    }else{
     for(int j=0;j<30 && motion.played!="operate_loop";j++)Run(1);
     Check(ProgressBar.Value(b)>0 && ProgressBar.Value(b)<1,label+" meter at bottler");
     Check(bot.gameObject.cell==from && p.ReservedAmount==need && !req.Chores[0].Available() &&
      p.PrimaryElement.Mass==initial && motion.Busy,label+" work at native cell with ticket before removal");
     if(mode=="partial"){
      Run(3);Check(p.PrimaryElement.Mass==initial && p.ReservedAmount==need && BionicLeash.WorkRate(b,30,from)==1,label+" wait for native pickup time");
     }
     if(mode=="cancel")machine.DebugFetchLists.Clear();
     if(mode=="stop")source.operational=false;
     if(mode=="drop")store.allowItemRemoval=false;
     if(mode=="reduced")machine.inStorage.amount=need/2;
     Run(45);
     Check(ProgressBar.Value(b)<0,label+" release bottler meter");
     float used=mode=="cancel" || mode=="stop" || mode=="drop"?0:mode=="reduced"?need/2:need;
     Check(p.ReservedAmount==0 && req.Chores[0].Available() && p.PrimaryElement.Mass==initial-used &&
      machine.inStorage.amount==(used>0?need:0) && list.cancelled==(used>0),label+" conserve mass and release reservations");
    }
    bot.Assign(null);Grid.Solid[from]=false;Grid.Objects[from,1]=Grid.Objects[to,1]=null;
   }
   BionicParts.TestTier=1;
  }
  static void ContainerTest(int h){
   BionicParts.TestTier=3;
   foreach(string mode in new[]{"StorageLocker","StorageLockerSmart","StorageTile","SolidConduitOutbox",
    "AutoOnly","MissingSwitch","Locked","Occupied","Entombed","Private","CreatureHold","Reserved","Marked",
    "Whole","Reopen","Blocked","OtherWorld","Withdraw","Switch","Move","Remove","FloorFirst","PostFirst","NoOrder",
    "Refrigerator","RationBox","LiquidReservoir","GasReservoir","OtherPost","MachineInput","MachineOutput"}){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();var locker=dock.Add<Storage>();post.transfer=true;
    var bot=NewUnit(h);bot.Assign(post);var motion=bot.GetComponent<BionicMotion>();
    bool tile=mode=="StorageTile",outbox=mode=="AutoOnly" || mode=="MissingSwitch" || mode=="Switch" || mode=="SolidConduitOutbox";
    bool other=mode=="OtherPost" || mode=="MachineInput" || mode=="MachineOutput" || mode=="Refrigerator" ||
     mode=="RationBox" || mode=="LiquidReservoir" || mode=="GasReservoir";
    int from=h-5-(tile?64:0),layer=tile?2:1,to=h+5;
    var box=Grid.Objects[from,layer]=new GameObject{cell=from,id=outbox?"SolidConduitOutbox":
     tile || other || mode=="StorageLockerSmart"?mode:"StorageLocker"};
    var store=box.Add<Storage>();
    if(mode=="OtherPost"){box.Add<KPrefabID>();box.Add<BionicCharger>();}
    if(outbox && mode!="MissingSwitch")box.Add<Automatable>().only=mode=="AutoOnly";
    if(mode=="Locked")store.allowItemRemoval=false;
    if(mode=="Occupied")store.worker=new object();
    if(mode=="Entombed")box.sourceTag=GameTags.Entombed;
    if(mode=="Blocked")for(int i=0;i<5;i++)Grid.Solid[from+1+i*64]=true;
    if(mode=="OtherWorld")Grid.WorldIdx[from]=1;
    var tag=new Tag{name="Metal"};
    float initial=mode=="Whole"?20:50;
    var stack=new GameObject{cell=h+1,nutrient=tag,activeInHierarchy=false};
    var p=stack.Add<Pickupable>();p.PrimaryElement.Mass=initial;p.storage=store;store.items.Add(stack);
    if(mode=="Reserved")p.ReservedAmount=1;
    if(mode=="Private")stack.sourceTag=GameTags.StoredPrivate;
    if(mode=="Marked")stack.sourceTag=GameTags.MarkedForMove;
    if(mode=="CreatureHold")stack.sourceTag=GameTags.Creatures.ReservedByCreature;
    bool preferred=mode=="PostFirst" || mode=="FloorFirst";
    Pickupable extra=null;
    if(preferred){
     extra=new GameObject{cell=h,nutrient=tag}.Add<Pickupable>();extra.PrimaryElement.Mass=20;
     extra.pickupable=extra.objectLayerListItem=extra;
     if(mode=="PostFirst"){extra.storage=locker;locker.items.Add(extra.gameObject);}
     else Grid.Objects[h,0]=extra.gameObject;
    }
    var obj=Grid.Objects[to,1]=new GameObject{cell=to,id="RockCrusher"};
    obj.Add<Operational>().IsOperational=true;
    var machine=obj.Add<ComplexFabricator>();machine.Workable=obj.Add<Workable>();machine.inStorage=obj.Add<Storage>();
    var list=new FetchList2{Destination=machine.inStorage};var req=new FetchOrder2{Destination=machine.inStorage,TotalAmount=20};
    req.Tags.Add(tag);list.FetchOrders.Add(req);
    machine.recipe=new ComplexRecipe{time=1,ingredients=new[]{new ComplexRecipe.Part{material=tag,amount=20}}};
    if(mode!="NoOrder")machine.DebugFetchLists.Add(list);
    var gate=req.Chores[0];
    bool changed=false;int pickup=-1;
    void Run(){
     for(int j=0;j<55;j++){
      if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
      bot.Sim200ms(.2f);
      if(pickup<0 && motion.played=="pickup")pickup=bot.gameObject.cell;
      if(!changed && p.ReservedAmount==20){
       Check(!gate.Available() && p.PrimaryElement.Mass==initial,mode+" holds source and fetch task");
       changed=true;
       if(mode=="Withdraw" || mode=="Reopen")store.allowItemRemoval=false;
       if(mode=="Switch")box.GetComponent<Automatable>().only=true;
       if(mode=="Move"){store.items.Remove(stack);p.storage=new GameObject{cell=from,id="MachineInput"}.Add<Storage>();p.storage.items.Add(stack);}
       if(mode=="Remove")Grid.Objects[from,layer]=null;
      }
     }
    }
    Run();
    if(mode=="Reopen"){
     Check(changed && p.ReservedAmount==0 && gate.Available() && p.PrimaryElement.Mass==initial && pickup<0,"cancel before reopening");
     store.allowItemRemoval=true;
     Run();
    }
    bool take=tile || mode=="Whole" || mode=="Reopen" || mode=="StorageLocker" || mode=="StorageLockerSmart" || mode=="SolidConduitOutbox";
    Check(changed==(take || mode=="Withdraw" || mode=="Switch" || mode=="Move" || mode=="Remove"),mode+" eligibility");
    Check(machine.inStorage.amount==(take || preferred?20:0) && p.PrimaryElement.Mass==initial-(take?20:0) &&
     (!preferred || extra.PrimaryElement.Mass==0) && post.FreeCargo==BionicRules.DockCapacity,mode+" only requested mass");
    Check(gate.Available() && p.ReservedAmount==(mode=="Reserved"?1:0),mode+" releases own reservations");
    Check(take?(tile?pickup==from+64:pickup==from+2 && motion.pickupLeft):preferred || pickup<0,mode+" valid pickup position");
    bot.Assign(null);Grid.Objects[from,layer]=Grid.Objects[to,1]=Grid.Objects[h,0]=null;
    if(mode=="Blocked")for(int i=0;i<5;i++)Grid.Solid[from+1+i*64]=false;
    Grid.WorldIdx[from]=0;
   }
   BionicParts.TestTier=1;
  }
  static void SupplyTest(int h){
   foreach(string name in new List<string>(machines){BionicParts.Bench,BionicParts.Assembly,BionicParts.Ruin,"Kiln","Manual","Paused","Changed","AdvancedCraftingTable","MissileFabricator","Builder","BinBuilder","Wire","Pipe","Other","Cancel","Busy","Reduced","Tier","Partial","Multi","SwapRecipe","SwapTag","Decline"}){
    bool site=name=="BinBuilder" || name=="Builder" || name=="Wire" || name=="Pipe" || name=="Partial",locker=site || name==BionicParts.Bench;
    bool supplyOnly=name==BionicParts.Bench || name==BionicParts.Assembly || name==BionicParts.Ruin;
    bool manual=name=="Manual" || name=="Paused" || name=="Changed";
    BionicParts.TestTier=manual || name=="Kiln"?1:site || name=="Tier"?2:3;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();var bin=dock.Add<Storage>();
    var u=NewUnit(h);u.Assign(post);var cargo=u.GetComponent<BionicCargo>();var motion=u.GetComponent<BionicMotion>();
    int threshold=name=="AdvancedCraftingTable"?11:name=="MissileFabricator"?21:0;
    int tile=h+6,layer=name=="Wire"?(int)ObjectLayer.Wire:name=="Pipe"?(int)ObjectLayer.ReplacementLiquidConduit:site?2:1,top=locker?h:h-6+(site?0:3*64);
    if(manual || name=="Kiln" || name=="Tier")top=h-5;
    for(int j=0;j<4;j++)Grid.HasLadder[h-6+j*64]=true;
    bool interrupted=name=="Cancel" || name=="Busy" || name=="SwapRecipe" || name=="SwapTag" || name=="Decline";
    post.transfer=!interrupted && name!="Reduced";
    if(name=="BinBuilder"){top=h-4;bin=(Grid.Objects[top,1]=new GameObject{cell=top,id="StorageLocker"}).Add<Storage>();}
    var ore=new Tag();var a=new GameObject{cell=top,nutrient=ore}.Add<Pickupable>();
    a.PrimaryElement.Mass=name=="Partial"?25:250;a.objectLayerListItem=a.pickupable=a;
    if(locker){a.storage=bin;bin.items.Add(a.gameObject);}else Grid.Objects[top,0]=a.gameObject;
    var o=Grid.Objects[tile,layer]=new GameObject{cell=tile,id=name=="Other"?"Unknown":name=="Kiln"?"Kiln":supplyOnly || threshold>0 || Array.IndexOf(machines,name)>=0?name:"RockCrusher"};
    var dest=o.Add<Storage>();dest.amount=20;
    var list=new FetchList2{Destination=dest};var req=new FetchOrder2{Destination=dest,TotalAmount=100};
    req.Tags.Add(ore);list.FetchOrders.Add(req);
    var power=o.Add<Operational>();power.IsOperational=true;
    Constructable b=null;ComplexFabricator f=null;ManualDeliveryKG refill=null;
    if(site){
     b=o.Add<Constructable>();b.fetchList=list;
     req.OnComplete=(r,p)=>{b.fetchList=null;b.buildChore=new Chore();};
    }else if(manual){
     refill=o.Add<ManualDeliveryKG>();refill.RequestedItemTag=ore;refill.Capacity=100;
     refill.MakeOrder(dest);list=refill.DebugFetchList;req=list.FetchOrders[0];
    }else{
     f=o.Add<ComplexFabricator>();f.Workable=o.Add<Workable>();f.inStorage=dest;
     if(name=="Kiln"){f.duplicantOperated=false;f.Workable=null;}
     f.recipe=new ComplexRecipe{time=1,ingredients=new[]{new ComplexRecipe.Part{material=ore,amount=100}}};
     if(name=="Kiln")f.CurrentWorkingOrder=f.recipe; // Automatic kiln prefetches the next batch.
     f.DebugFetchLists.Add(list);
     if(name=="Multi"){
      var other=new FetchList2{Destination=dest};
      other.FetchOrders.Add(new FetchOrder2{Destination=dest,InProgress=true,Tags={new Tag()},TotalAmount=10});
      f.DebugFetchLists.Insert(0,other);
     }
    }
    void Run(int ticks){
     for(int j=0;j<ticks;j++){
      if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
      u.Sim200ms(.2f);
     }
    }
    if(threshold>0){
     f.Workable.requiredSkillPerk=o.Add<Building>().Def.RequiredSkillPerkID=threshold==11?"CanCraftElectronics":"CanMakeMissiles";
     var chips=u.GetComponent<BionicSlots>().bonus;
     chips[4]=threshold-3; // One below operation threshold. Supply must still work.
    }
    req.InProgress=true;Run(10);Check(!cargo.Loaded && u.gameObject.cell==h,name+" avoids taken order");
    req.InProgress=false;a.ReservedAmount=1;Run(10);Check(!cargo.Loaded && u.gameObject.cell==h,name+" avoids reserved source");
    a.ReservedAmount=0;
    req.ForbiddenTags=new[]{ore};Run(10);Check(!cargo.Loaded && u.gameObject.cell==h,name+" no forbidden inputs");
    req.ForbiddenTags=null;
    if(name=="Multi"){req.Criteria=FetchChore.MatchCriteria.MatchTags;a.gameObject.id=new Tag();}
    if(name=="RockCrusher"){
     f.batches=0;Run(10);Check(!cargo.Loaded && u.gameObject.cell==h,"stale fetch after queue edit");f.batches=1;
     u.ShiftPriority(4,-5);
    }
    if(!site){
     u.ShiftPriority(0,-5);Run(12);Check(a.ReservedAmount==0 && u.gameObject.cell==h && !cargo.Loaded,name+" supply off");u.ShiftPriority(0,3);
     var group=req.Chores[0].choreType.groups[0];group.Id="Storage";Run(10);
     Check(a.ReservedAmount==0 && u.gameObject.cell==h && !cargo.Loaded,name+" unrelated order");group.Id="Hauling";
    }
    if(!site && !manual){power.IsOperational=false;Run(10);Check(u.gameObject.cell==h && !cargo.Loaded,name+" no power");power.IsOperational=true;}
    if(name=="Paused"){
     refill.IsPaused=true;Run(50);Check(!cargo.Loaded && dest.amount==20 && a.PrimaryElement.Mass==250,name+" no supply");
    }else{
     var gate=req.Chores[0];
     if(!locker){
      for(int j=0;j<20 && a.ReservedAmount==0;j++)Run(1);
      Check(a.ReservedAmount==80 && !gate.Available(),name+" source and task held in transit");
     }
     for(int j=0;j<60 && !u.CarryingSupply;j++)Run(1);
     Check(a.ReservedAmount==0 && !gate.Available(),name+" transfer releases only source");
     Check(u.CarryingSupply && a.PrimaryElement.Mass==(name=="Partial"?0:170),name+" fetch shortfall");
     if(post.transfer)Check(post.FreeCargo==BionicRules.DockCapacity,name+" no premature unload at dock");
     if(name=="SwapRecipe")cargo.onSplit=()=>f.recipe.ingredients[0].material=new Tag{name="CopperOre"};
     if(name=="SwapTag")cargo.onSplit=()=>{req.Tags.Clear();req.Tags.Add(new Tag{name="CopperOre"});};
     if(name=="Decline")dest.reject=true;
     if(name=="Changed")refill.MakeOrder(dest);
     if(name=="Cancel")f.DebugFetchLists.Clear();
     if(name=="Busy")req.Chores[0].fetcher=new object();
     if(name=="Reduced")dest.amount=75;
     Run(name=="Changed"?1:50);Check(gate.Available(),name+" release native fetch gate");
     if(manual){
      if(name=="Changed")Check(dest.amount==20 && refill.aborts==0 && refill.DebugFetchList!=list,"replaced manual request preserved");
      else Check(dest.amount==100 && refill.aborts==1 && refill.updates==1,"manual supply completed");
     }
     else if(interrupted)Check(!list.cancelled && dest.amount==20 && cargo.Loaded && cargo.carried.PrimaryElement.Mass==80 && !u.CarryingSupply,name+" interrupted");
     else if(name=="Partial")Check(dest.amount==45 && b.completed==0 && req.Chores.Count==1,"partial build remains open");
     else if(site)Check(b.completed==1 && dest.amount==100 && motion.played=="build_loop" && Math.Abs(b.delta-.3f)<.00001f,"supply then construction 2 scales work tick");
     else{
      Check(dest.amount==100 && list.cancelled && !f.DebugFetchLists.Contains(list),name+" exact input delivery");
      if(name=="Reduced")Check(cargo.carried.PrimaryElement.Mass==55,"retain surplus");
      else if(supplyOnly || name=="Other" || name=="Tier" || name=="RockCrusher" || name=="Kiln" || threshold>0)
       Check(f.completed==0 && o.starts==0,name+" delivery grants no operation");
      else Check(f.completed==1 && motion.played=="operate_loop",name+" operate after supply");
      if(post.transfer)Check(post.FreeCargo==BionicRules.DockCapacity,name+" crossing dock with inputs");
      if(name=="Multi")Check(f.DebugFetchLists.Count==1 && !f.DebugFetchLists[0].cancelled,"other ingredient preserved");
     }
    }
    if(f!=null)Check(!power.active && !BionicLeash.Staffed(f),name+" machine released");
    if(name=="ManualHighEnergyParticleSpawner")Check(o.starts==1 && o.finishes==1 && o.stops==0,"balanced radbolt production");
    u.Assign(null);Grid.Objects[tile,layer]=null;Grid.Objects[top,0]=null;
    if(name=="BinBuilder")Grid.Objects[top,1]=null;
    for(int j=0;j<4;j++)Grid.HasLadder[h-6+j*64]=false;
   }
   BionicParts.TestTier=1;
  }
  static void SpecialCooking(int h){
   foreach(int grade in new[]{1,2,3})foreach(string id in new[]{"Smoker","SpiceGrinder","PuddingFermentationKeg","PartyCake"}){
    BionicParts.TestTier=grade;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);
    var o=Grid.Objects[h+1,1]=new GameObject{cell=h+1,id=id};
    var power=o.Add<Operational>();power.IsOperational=id!="Smoker";
    Workable work;
    if(id=="Smoker"){
     work=o.Add<FoodSmokerWorkableEmpty>();
     var oven=o.Add<ComplexFabricator>();oven.duplicantOperated=false;oven.outStorage=o.Add<Storage>();oven.outStorage.amount=1;
    }else if(id=="SpiceGrinder")work=o.Add<SpiceGrinderWorkable>();
    else if(id=="PartyCake")work=o.Add<PartyCakeWorkable>();
    else work=o.Add<Pudding.Slimes.Chemistry.KegFinish>();
    int batches=0;
    var task=new StandardChoreBase{target=work,onComplete=_=>batches++};
    BionicKitchen.Register(task);
    work.workTime=3;
    work.worker=new object();u.Sim200ms(.2f);
    Check(task.Available(),"never steal native cook");
    work.worker=null;
    for(int j=0;j<15 && task.Available();j++)u.Sim200ms(.2f);
    Check(task.Available()==(grade==1),"special kitchen grade "+grade+" "+id);
    if(grade>1){
     u.ShiftPriority(5,-5);u.Sim200ms(.2f);
     Check(task.Available() && batches==0,"release special cooking job");
     var previous=task;
     task=new StandardChoreBase{target=work,onComplete=_=>batches++};
     BionicKitchen.Register(task);
     previous.onCleanup(previous);
     Check(BionicKitchen.Find(o).Task==task,"old cleanup cannot remove replacement");
     if(work is SpiceGrinderWorkable grinder){
      grinder.Grinder.ready=false;
      Check(!BionicKitchen.Find(o).Ready(),"cannot season without ingredients");
      grinder.Grinder.ready=true;
     }
     if(work is Pudding.Slimes.Chemistry.KegFinish finishing){
      finishing.enabled=false;
      Check(!BionicKitchen.Find(o).Ready(),"cancelled keg request");
      finishing.enabled=true;
     }
     if(id=="Smoker"){
      var tray=o.GetComponent<ComplexFabricator>().outStorage;
      tray.amount=0;
      Check(!BionicKitchen.Find(o).Ready(),"empty smoker");
      tray.amount=1;
     }
     u.ShiftPriority(5,3);
     for(int j=0;j<60;j++)u.Sim200ms(.2f);
     Check(batches==1 && BionicKitchen.Find(o)==null,"complete once "+id);
     if(work is SpiceGrinderWorkable spice)Check(spice.Grinder.batches==1 && !power.active,"one spice batch");
     if(work is Pudding.Slimes.Chemistry.KegFinish keg)Check(keg.batches==1,"one keg finish");
    }
    u.Assign(null);Grid.Objects[h+1,1]=null;
   }
   BionicParts.TestTier=1;
  }
  static void CookingTest(int h){
   foreach(int grade in new[]{1,2,3})foreach(string id in new[]{"MicrobeMusher","EggCracker","CookingStation","GourmetCookingStation","PuddingPrepTable","Deepfryer","SushiBar","GammaRayOven","PuddingFermentationKeg","Unknown"}){
    BionicParts.TestTier=grade;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);
    var o=Grid.Objects[h+1,1]=new GameObject{cell=h+1,id=id};
    var f=o.Add<ComplexFabricator>();f.Workable=o.Add<Workable>();f.Workable.AttributeConverter=Db.Get().CookingSpeed;
    var power=o.Add<Operational>();power.IsOperational=true;
    var b=o.Add<Building>();
    b.Def.RequiredSkillPerkID=f.Workable.requiredSkillPerk=(id=="CookingStation" || id=="PuddingFermentationKeg")?"grill":id=="GourmetCookingStation"?"range":id=="SushiBar"?"sushi":id=="Deepfryer"?"fry":null;
    f.WaitingForWorker=true;f.CurrentWorkingOrder=new ComplexRecipe{time=3};f.Workable.workTime=3;f.chore=new Chore();
    u.ShiftPriority(4,-5);
    u.Sim200ms(.2f);
    if(grade==1 || id=="Unknown")Check(!power.active && f.OrderProgress==0,"locked kitchen "+id);
    else{
     Check(power.active && f.OrderProgress>0 && BionicLeash.Staffed(f),"cook with operating disabled "+id);
     Check(Math.Abs(BionicLeash.WorkRate(f,4,h)-1.2f)<.0001f,"uses cooking speed");
     float done=f.OrderProgress;
     u.ShiftPriority(5,-5);u.Sim200ms(.2f);
     Check(!power.active && f.OrderProgress==done,"disabled cooking releases order");
     u.ShiftPriority(5,3);
     for(int i=0;i<35 && f.completed==0;i++)u.Sim200ms(.2f);
     Check(f.completed==1 && !power.active,"cook completes once "+id);
    }
    u.Assign(null);Grid.Objects[h+1,1]=null;
   }
   BionicParts.TestTier=1;
  }
  static void MachineRules(int h){
   var o=new GameObject{cell=h+1};var f=o.Add<ComplexFabricator>();f.Workable=o.Add<Workable>();
   var power=o.Add<Operational>();power.IsOperational=true;
   var building=o.Add<Building>();
   foreach(string denied in new[]{"CookingStation","EggCracker","AdvancedCraftingTable","Kiln","UraniumCentrifuge","Apothecary","OilRefinery","GenericFabricator","PuddingDish","Unknown"}){
    o.id=denied;Check(!BionicLeash.SupportedMachine(f,2),"not mechanical work "+denied);
   }
   BionicParts.TestTier=3;
   foreach(string id in new[]{BionicParts.Bench,BionicParts.Assembly,BionicParts.Ruin}){
    o.id=id;
    Check(!BionicLeash.SupportedMachine(f,100),id+" requires a duplicant even at maximum machinery");
   }
   foreach(string id in machines){
    o.id=id;
    Check(BionicLeash.SupportedMachine(f,2),id+" permitted");
    f.duplicantOperated=false;Check(!BionicLeash.SupportedMachine(f,2),id+" automatic");f.duplicantOperated=true;
    f.Workable.requireMinionToWork=true;Check(!BionicLeash.SupportedMachine(f,2),id+" duplicant only");f.Workable.requireMinionToWork=false;
    f.Workable.requiredSkillPerk="Medical";Check(!BionicLeash.SupportedMachine(f,2),id+" restricted work");f.Workable.requiredSkillPerk=null;
    building.Def.RequiredSkillPerkID="Art";Check(!BionicLeash.SupportedMachine(f,2),id+" specialist");building.Def.RequiredSkillPerkID=null;
    f.Workable.AttributeConverter=Db.Get().HarvestSpeed;Check(!BionicLeash.SupportedMachine(f,2),id+" wrong stat");f.Workable.AttributeConverter=Db.Get().MachinerySpeed;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);Grid.Objects[h+1,1]=o;
    f.OrderProgress=0;f.WaitingForWorker=true;f.CurrentWorkingOrder=new ComplexRecipe{time=3};
    f.Workable.workTime=3;f.chore=new Chore();
    u.Sim200ms(.2f);float progress=f.OrderProgress;
    Check(progress>0 && power.active && BionicLeash.Staffed(f),id+" begins");
    var oldBar=ProgressBar.shown[o];
    Check(Math.Abs(ProgressBar.Value(f)-progress)<.0001f,id+" displays order progress");
    f.HasWorker=true;Check(!BionicLeash.Staffed(f),id+" defer to vanilla with real worker");f.HasWorker=false;
    power.IsOperational=false;u.Sim200ms(.2f);
    Check(oldBar.gameObject.deleted && ProgressBar.Value(f)<0,id+" outage removes bar");
    Check(!power.active && !BionicLeash.Staffed(f) && f.OrderProgress==progress && f.chore.Available(),id+" outage releases");
    power.IsOperational=true;u.Sim200ms(.2f);
    Check(f.OrderProgress>progress && power.active,id+" resumes");
    Check(Math.Abs(ProgressBar.Value(f)-f.OrderProgress)<.0001f,id+" resumed order bar");
    f.CurrentWorkingOrder=null;u.Sim200ms(.2f);
    Check(!power.active && !BionicLeash.Staffed(f) && f.chore.Available(),id+" cancellation releases");
    Check(ProgressBar.Value(f)<0,id+" order cancellation removes bar");
    u.Assign(null);Grid.Objects[h+1,1]=null;
   }
   Check(o.starts==2 && o.stops==2 && o.finishes==0,"radbolt stops on both interruptions");
   BionicParts.TestTier=2;
   for(int layer=(int)ObjectLayer.Building;layer<(int)ObjectLayer.NumLayers;layer++){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);
    var blueprint=Grid.Objects[h+1,layer]=new GameObject{cell=h+1};
    var site=blueprint.Add<Constructable>();site.buildChore=new Chore();site.requiredSkillPerk="Special";
    u.Sim200ms(.2f);Check(site.completed==0,"skill required "+(ObjectLayer)layer);
    site.requiredSkillPerk=null;
    for(int i=0;i<12 && site.completed==0;i++)u.Sim200ms(.2f);
    Check(site.completed==1,"work on layer "+(ObjectLayer)layer);
    u.Assign(null);Grid.Objects[h+1,layer]=null;
   }
   BionicParts.TestTier=1;
  }
  static void SpeedTest(int h){
   bool Near(float a,float b)=>Math.Abs(a-b)<.00001f;
   var obj=new GameObject{cell=h+1,id="RockCrusher"};
   var machine=obj.Add<ComplexFabricator>();machine.Workable=obj.Add<Workable>();
   Component[] jobs={obj.Add<Diggable>(),obj.Add<Constructable>(),obj.Add<Harvestable>(),obj.Add<PlantablePlot>(),obj.Add<ManualDeliveryKG>(),machine};
   float[] expected={2,2,1.2f,1.1f,1.1f,1.4f};
   for(int i=0;i<jobs.Length;i++){
    Check(Near(BionicLeash.WorkRate(jobs[i],0,h),1),"zero stat "+i);
    Check(Near(BionicLeash.WorkRate(jobs[i],4,h),expected[i]),"matching converter "+i);
    Grid.LightIntensity[h]=1;
    Check(Near(BionicLeash.WorkRate(jobs[i],4,h),expected[i]+.15f),"additive light at worker "+i);
    Grid.LightIntensity[h]=0;
   }
   var w=machine.Workable;
   w.lightEfficiencyBonus=false;Grid.LightIntensity[h]=1;w.boost=.3f;
   Check(Near(BionicLeash.WorkRate(machine,4,h),1.7f),"machine boost and disabled light");
   Grid.LightIntensity[h]=0;w.boost=-2;w.minimumAttributeMultiplier=.75f;
   Check(Near(BionicLeash.WorkRate(machine,4,h),.75f),"minimum rate");
   w.boost=0;w.workTime=4;
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   var u=NewUnit(h);u.Assign(post);
   u.GetComponent<BionicSlots>().bonus[4]=3;
   machine.chore=new Chore();machine.WaitingForWorker=true;machine.CurrentWorkingOrder=new ComplexRecipe{time=2};
   machine.OrderProgress=.25f;obj.Add<Operational>().IsOperational=true;Grid.Objects[h+1,1]=obj;
   u.Sim200ms(.2f);
   Check(Near(machine.OrderProgress,.325f) && Near(w.WorkTimeRemaining,2.7f),"machine duration, stat, chip and native remaining time");
   u.Assign(null);Grid.Objects[h+1,1]=null;BionicParts.TestTier=1;
  }
  static void SkilledMachines(int h){
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   foreach(int limit in new[]{11,21}){
    var o=Grid.Objects[h+1,1]=new GameObject{cell=h+1,id=limit==11?"AdvancedCraftingTable":"MissileFabricator"};
    var f=o.Add<ComplexFabricator>();f.Workable=o.Add<Workable>();f.Workable.workTime=10;
    string perk=limit==11?"CanCraftElectronics":"CanMakeMissiles";
    f.Workable.requiredSkillPerk=o.Add<Building>().Def.RequiredSkillPerkID=perk;
    f.WaitingForWorker=true;f.chore=new Chore();f.CurrentWorkingOrder=new ComplexRecipe{time=10};
    var op=o.Add<Operational>();op.IsOperational=true;
    var u=NewUnit(h);u.Assign(post);var chips=u.GetComponent<BionicSlots>().bonus;
    chips[4]=limit-3;
    for(int i=0;i<16;i++)u.Sim200ms(.2f);
    Check(u.Skill(4)==limit-1 && !op.active && f.OrderProgress==0 && f.chore.Available(),"locked at "+(limit-1));
    chips[4]++;
    for(int i=0;i<16 && !op.active;i++)u.Sim200ms(.2f);
    float done=f.OrderProgress;
    Check(done>0 && op.active && !f.chore.Available(),"open at "+limit);
    chips[4]--;u.Sim200ms(.2f);
    Check(!op.active && done==f.OrderProgress && f.chore.Available(),"chip removed "+limit);
    f.Workable.requiredSkillPerk="Other";
    Check(!BionicLeash.SupportedMachine(f,42),"unrelated perks stay locked");
    u.Assign(null);Grid.Objects[h+1,1]=null;
   }
   var tech=NewUnit(h);tech.Assign(post);
   var bonus=tech.GetComponent<BionicSlots>().bonus;bonus[4]=27;
   var motion=tech.GetComponent<BionicMotion>();
   var desk=Grid.Objects[h+2,1]=new GameObject{cell=h+2,id="PowerControlStation"};
   var station=desk.Add<TinkerStation>();var room=desk.Add<RoomTracker>();
   station.inputMaterial=PowerControlStationConfig.MATERIAL_FOR_TINKER;
   station.outputPrefab=PowerControlStationConfig.TINKER_TOOLS;
   station.requiredSkillPerk=PowerControlStationConfig.ROLE_PERK;
   var task=station.chore=new Chore();var power=desk.Add<Operational>();power.IsOperational=true;
   var metal=desk.Add<Storage>();metal.amount=5;
   var plant=Grid.Objects[h-3,1]=new GameObject{cell=h-3};
   var g=plant.Add<Tinkerable>();g.addedEffect="PowerTinker";g.effectMultiplier=.025f;
   g.tinkerMaterialTag=station.outputPrefab;g.requiredSkillPerk=station.requiredSkillPerk;
   var fetch=g.chore=new FetchChore();var fx=plant.Add<Klei.AI.Effects>();
   var box=plant.Add<Storage>();var genRoom=plant.Add<RoomTracker>();
   void Tick(int n){
    for(int k=0;k<n;k++){
     if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
     tech.Sim200ms(.2f);
    }
   }
   Tick(30);Check(tech.Skill(4)==29 && task.Available() && !power.active && metal.amount==5,"power desk blocked at 29");
   bonus[4]++;room.valid=false;Tick(20);
   Check(task.Available() && metal.amount==5,"power plant required");
   room.valid=true;tech.ShiftPriority(4,-5);Tick(20);Check(task.Available() && metal.amount==5,"operating disabled");
   tech.ShiftPriority(3,-5);tech.ShiftPriority(4,3);
   for(int j=0;j<20 && !power.active;j++)Tick(1);
   Check(power.active && !task.Available() && tech.Skill(4)==30 && motion.played=="operate_loop","30 operates without farming");
   bonus[4]--;Tick(1);Check(!power.active && task.Available() && metal.amount==5,"power desk loses chip");
   bonus[4]++;genRoom.valid=false;Tick(45);
   Check(task.cancelled && metal.amount==0 && station.product!=null && !fx.active,"one microchip, no tuning outside power plant");
   genRoom.valid=true;bonus[4]--;Tick(20);Check(fetch.Available() && box.amount==0,"29 cannot deliver microchip");
   bonus[4]++;
   for(int i=0;i<60 && box.amount==0;i++)Tick(1);
   Check(fetch.cancelled && box.amount==5 && !fx.active,"microchip delivered");
   Tick(3);bonus[4]--;Tick(2);Check(!fx.active && box.amount==5 && g.chore.Available(),"29 cannot finish tuning");
   bonus[4]++;Tick(45);
   Check(fx.active && g.shown && box.amount==0 && g.chore==null && fx.timeRemaining==1050,"machinery 30 gives 75 percent longer tune");
   Check(BionicLeash.WorkRate(station,30,h)==4 && BionicLeash.WorkRate(g,30,h)==4,"mechanical rates");
   tech.Assign(null);Grid.Objects[h+2,1]=Grid.Objects[h+2,0]=Grid.Objects[h-3,1]=null;
   BionicParts.TestTier=1;
  }
  static void FarmStationTest(int h){
   foreach(bool branch in new[]{false,true})
   foreach(int grade in new[]{2,3}){
    BionicParts.TestTier=grade;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);var motion=u.GetComponent<BionicMotion>();
    int tile=h+4,plotCell=h-5;
    var obj=Grid.Objects[tile,1]=new GameObject{cell=tile,id="FarmStation"};
    var station=obj.Add<TinkerStation>();var room=obj.Add<RoomTracker>();room.valid=false;
    var op=obj.Add<Operational>();op.IsOperational=true;var storage=obj.Add<Storage>();
    Check(Math.Abs(BionicLeash.WorkRate(station,4,tile)-1.2f)<.001f,"station uses harvest speed");
    var req=obj.Add<ManualDeliveryKG>();req.Capacity=50;req.RequestedItemTag=station.inputMaterial;
    req.MakeOrder(storage);
    var raw=Grid.Objects[h-2,0]=new GameObject{cell=h-2,nutrient=station.inputMaterial};
    var bag=raw.Add<Pickupable>();bag.objectLayerListItem=bag.pickupable=bag;bag.PrimaryElement.Mass=5;
    var plotObj=Grid.Objects[plotCell,1]=new GameObject{cell=plotCell};var plot=plotObj.Add<PlantablePlot>();
    var plant=new GameObject{cell=plotCell};var crop=plant.Add<Tinkerable>();
    LemonBranchCut shoot=null;
    if(branch){
     // The trunk occupies the tile. Only the Uprootables index sees the shoot.
     plot.Occupant=new GameObject{cell=plotCell};
     plant.id=LemonRules.Branch;
     shoot=plant.Add<LemonBranchCut>();
     Components.Uprootables.Add(shoot);
    }else plot.Occupant=plant;
    var cropRoom=plant.Add<RoomTracker>();var fx=plant.Add<Klei.AI.Effects>();var box=plant.Add<Storage>();
    var fetch=new FetchChore();crop.chore=fetch;
    Check(Math.Abs(BionicLeash.WorkRate(crop,4,plotCell)-1.1f)<.001f,"crop tending speed");
    void Tick(int n){
     for(int k=0;k<n;k++){
      if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
      u.Sim200ms(.2f);
     }
    }
    Tick(30);Check(storage.amount==0 && bag.PrimaryElement.Mass==5,"outside greenhouse");
    room.valid=true;op.IsOperational=false;Tick(20);Check(bag.PrimaryElement.Mass==5,"automation off");
    op.IsOperational=true;Tick(45);
    if(grade==2)Check(bag.PrimaryElement.Mass==5 && !fx.active,"manual station restricted to tier III");
    else{
     Check(storage.amount==5 && bag.PrimaryElement.Mass==0 && motion.played=="operate_loop","deliver raw fertilizer");
     var task=station.chore=new Chore();task.driver=new object();Tick(20);
     Check(!op.active && station.product==null,"respect duplicant at station");task.driver=null;
     u.ShiftPriority(4,-5);
     for(int j=0;j<40 && !op.active;j++)Tick(1);
     Check(op.active && !task.Available() && motion.played=="operate_loop","farm priority runs station with radar");
     Check(ProgressBar.Value(station)>0 && ProgressBar.Value(station)<1,"farm station bar");
     op.IsOperational=false;Tick(2);
     Check(ProgressBar.Value(station)<0,"station power loss hides bar");
     Check(!op.active && storage.amount==5 && task.Available(),"abort before consumption");
     op.IsOperational=true;crop.userMenuAllowed=false;Tick(105);
     Check(station.product!=null && station.product.PrimaryElement.Mass==5 && storage.amount==0 && task.cancelled,"make exactly one dose");
     crop.userMenuAllowed=true;cropRoom.valid=false;Tick(25);
     Check(!fx.active && station.product.PrimaryElement.Mass==5,"crop must be in greenhouse");
     cropRoom.valid=true;fetch.fetcher=new object();Tick(20);
     Check(!fx.active && station.product.PrimaryElement.Mass==5,"respect claimed dose");
     fetch.fetcher=null;for(int j=0;j<45 && box.amount==0;j++)Tick(1);
     Check(box.amount==5 && fetch.cancelled && !fx.active,"deliver one dose before tending");
     Tick(10);Check(motion.played=="fertilize_loop","crop uses fertilizer clip");
     crop.userMenuAllowed=false;Tick(3);
     Check(!fx.active && box.amount==5 && crop.chore.Available(),"abort leaves dose available");
     crop.userMenuAllowed=true;
     Tick(90);Check(fx.active && crop.shown && box.amount==0 && crop.chore==null,"consume dose and apply native effect");
     Check(Math.Abs(fx.timeRemaining-600*(1+u.Skill(3)*.1f))<.01f,"botany duration");
     crop.chore=new FetchChore();Tick(20);Check(box.amount==0 && fx.active,"no duplicate tending");
     if(branch){
      Check(plot.Occupant.GetComponent<Klei.AI.Effects>()==null,"no free trunk buff");
      fx.active=false;crop.chore=new Chore();box.amount=5;
      shoot.Mark();Tick(25);
      Check(motion.played=="dig_loop" && !fx.active && box.amount==5,"prune before tending a marked lemon shoot");
     }
    }
    if(shoot!=null)Components.Uprootables.Remove(shoot);
    u.Assign(null);Grid.Objects[tile,1]=Grid.Objects[tile,0]=Grid.Objects[plotCell,1]=Grid.Objects[h-2,0]=null;
   }
   BionicParts.TestTier=1;
  }
  static void WholeStackTest(){
   var oldStore=new Storage();
   var old=new GameObject().Add<Pickupable>();old.PrimaryElement.Mass=30;old.storage=oldStore;oldStore.items.Add(old.gameObject);
   var stale=old.Take(30);oldStore.Drop(stale.gameObject);
   Check(!oldStore.items.Contains(stale.gameObject) && stale.storage==oldStore,"old whole-stack drop misses unlisted item");
   var cargo=new BionicCargo();var dirt=new GameObject{nutrient="Dirt"}.Add<Pickupable>();
   dirt.PrimaryElement.Mass=30;var batch=cargo.PickSupply(dirt,30);
   var part=cargo.TakePortion(batch,30);
   Check(part==batch && part.storage==null && !cargo.Loaded && !cargo.HoldsSupply(part),"whole stack detached once");
   cargo.KeepPortion(part);cargo.KeepPortion(part);
   Check(cargo.HoldsSupply(part) && part.PrimaryElement.Mass==30,"rejected whole stack retained exactly once");
   var first=cargo.TakePortion(part,10);
   Check(first!=part && first.storage==null && first.PrimaryElement.Mass==10 && part.PrimaryElement.Mass==20 && cargo.HoldsSupply(part),"partial handoff");
   cargo.KeepPortion(first);cargo.KeepPortion(first);
   Check(part.PrimaryElement.Mass==30 && first.wasAbsorbed,"no double restore after merge");
   var loose=cargo.TakePortion(part,30);loose.storage=new Storage();cargo.KeepPortion(loose);
   Check(!cargo.Loaded,"never recover another owner's freight");
   var seeds=new GameObject{variety="MealWoodSeed"}.Add<Pickupable>();seeds.TotalAmount=2;
   var stack=cargo.PickSeed(seeds,2);
   Check(cargo.TakeForPlot(stack).TotalAmount==1 && cargo.HoldsSupply(stack),"first seed from stack");
   Check(cargo.TakeForPlot(stack)==stack && stack.storage==null && !cargo.Loaded,"last seed released");
  }
  static void ChargeHandoff(int h){
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   var a=NewUnit(h);var b=NewUnit(h);a.Assign(post);b.Assign(post);
   var x=a.GetComponent<BionicCharge>();var y=b.GetComponent<BionicCharge>();
   a.Sim200ms(.2f);a.BeginCharge();x.Charging=true;
   for(int n=0;n<5;n++)b.Sim200ms(.2f);
   Check(y.InDockQueue && b.gameObject.cell!=h,"next chassis awaiting plug");
   x.j=36000;x.Charging=false;post.LeaveLine(a);
   for(int i=0;i<8;i++){a.Sim200ms(.2f);b.Sim200ms(.2f);}
   Check(!a.WantsCharge(post) && b.gameObject.cell==h && a.gameObject.cell!=h,"no charge for exit step");
   b.BeginCharge();y.Charging=true;
   for(int i=0;i<10;i++){a.Sim200ms(.2f);b.Sim200ms(.2f);}
   y.j=36000;y.Charging=false;b.Charged();post.LeaveLine(b);
   for(int i=0;i<65;i++){
    b.Sim200ms(.2f);a.Sim200ms(.2f);
    Check(!a.WantsCharge(post) && !b.WantsCharge(post) && a.gameObject.cell!=b.gameObject.cell,"full chassis remain separated");
   }
   Check(!x.InDockQueue && !y.InDockQueue,"no idle charging loop");
   a.Assign(null);b.Assign(null);BionicParts.TestTier=1;
  }
  static void MultiStop(int h){
   BionicParts.TestTier=3;
   foreach(string mode in new[]{"Farm","Machine","Site","Tools","Reduced","Cancel","Priority","Low","Off","Near","Limit","PreCancel"}){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);var cargo=u.GetComponent<BionicCargo>();var motion=u.GetComponent<BionicMotion>();
    Tag tag=mode=="Tools"?FarmStationConfig.TINKER_TOOLS:new Tag{name=mode=="Machine"?"Cuprite":mode=="Site"?"Granite":"Dirt"};
    bool farm=mode!="Site" && mode!="Machine" && mode!="Tools";
    int layer=farm?2:1;float each=mode=="Tools"?5:30;
    int src=h-7;
    var obj=Grid.Objects[src,0]=new GameObject{cell=src,nutrient=tag};
    var pile=obj.Add<Pickupable>();pile.objectLayerListItem=pile.pickupable=pile;pile.PrimaryElement.Mass=200;
    if(mode=="Limit")cargo.limit=65;
    Pickupable near=null;
    if(mode=="Near"){
     var crumbs=Grid.Objects[h-1,0]=new GameObject{cell=h-1,nutrient=tag};
     near=crumbs.Add<Pickupable>();near.objectLayerListItem=near.pickupable=near;near.PrimaryElement.Mass=1;
    }
    var order=new ManualDeliveryKG[3];var stores=new Storage[3];var chores=new Chore[3];
    for(int i=0;i<3;i++){
     int cell=h+3+i-(farm?64:0);
     var target=Grid.Objects[cell,layer]=new GameObject{cell=cell,id=farm?"FarmTile":mode=="Machine"?"RockCrusher":"Tile"};
     var dest=stores[i]=target.Add<Storage>();
     if(farm){
      var plant=target.Add<PlantablePlot>().Occupant=new GameObject{cell=cell+64,id="MealWood"};
      plant.definition=new FertilizationMonitor.Def{consumedElements=new[]{new Nutrient{tag=tag}}};
      plant.Add<FertilizationMonitor.Instance>().target=dest;
      var request=order[i]=plant.Add<ManualDeliveryKG>();request.RequestedItemTag=tag;request.Capacity=each;request.MakeOrder(dest);
      chores[i]=request.DebugFetchList.FetchOrders[0].Chores[0];
     }else if(mode=="Tools"){
      var crop=new GameObject{cell=cell,id="Crop"};target.Add<PlantablePlot>().Occupant=crop;
      var t=crop.Add<Tinkerable>();crop.Add<RoomTracker>().valid=true;crop.Add<Klei.AI.Effects>();
      stores[i]=crop.Add<Storage>();chores[i]=t.chore=new FetchChore();
     }else{
      var list=new FetchList2{Destination=dest};
      var line=new FetchOrder2{Destination=dest,TotalAmount=each,Tags={tag}};list.FetchOrders.Add(line);
      chores[i]=line.Chores[0];
      if(mode=="Site")target.Add<Constructable>().fetchList=list;
      else{
       var machine=target.Add<ComplexFabricator>();machine.inStorage=dest;machine.Workable=target.Add<Workable>();
       machine.recipe=new ComplexRecipe{time=1,ingredients=new[]{new ComplexRecipe.Part{material=tag,amount=each}}};
       machine.DebugFetchLists.Add(list);target.Add<Operational>().IsOperational=true;
      }
     }
    }
    if(mode=="Priority")chores[2].masterPriority=new PrioritySetting(PriorityScreen.PriorityClass.basic,1);
    void Tick(){
     if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
     u.Sim200ms(.2f);
    }
    for(int n=0;n<15 && pile.ReservedAmount==0;n++)Tick();
    Check(!chores[0].Available() && !chores[1].Available() && chores[2].Available()==(mode=="Priority"),mode+" reserve stops");
    if(mode=="PreCancel")order[1].IsPaused=true;
    for(int n=0;n<25 && !u.CarryingSupply;n++)Tick();
    float planned=mode=="Priority" || mode=="PreCancel"?60:mode=="Limit"?65:3*each;
    Check(u.CarryingSupply && cargo.pickups==1 && pile.PrimaryElement.Mass==200-planned,mode+" exact pickup "+pile.PrimaryElement.Mass);
    if(mode=="Near")Check(near.PrimaryElement.Mass==1,"skip small pile when a single trip can fill the row");
    if(mode=="Cancel")order[1].IsPaused=true;
    if(mode=="Reduced")stores[2].amount=20;
    if(mode=="Low")u.GetComponent<BionicCharge>().j=400;
    if(mode=="Off")u.SetPoweredOff(true);
    for(int n=0;n<110 && u.CarryingSupply;n++)Tick();
    Check(!u.CarryingSupply && cargo.pickups==1 && pile.ReservedAmount==0,mode+" finish or abort");
    for(int i=0;i<3;i++){
     Check(chores[i].Available(),mode+" release gate "+i);
     float expected=mode=="Low" || mode=="Off" || ((mode=="Cancel" || mode=="PreCancel") && i==1) || (mode=="Priority" && i==2)?0:
       mode=="Limit" && i==2?5:each;
     Check(stores[i].amount==expected,mode+" stop "+i+" got "+stores[i].amount);
     Grid.Objects[h+3+i-(farm?64:0),layer]=null;
    }
    float surplus=mode=="Low" || mode=="Off"?planned:mode=="Cancel"?30:mode=="Reduced"?20:0;
    Check((cargo.Loaded?cargo.carried.PrimaryElement.Mass:0)==surplus,mode+" preserve surplus");
    u.Assign(null);Grid.Objects[src,0]=null;Grid.Objects[h-1,0]=null;
   }
   BionicParts.TestTier=1;
  }
  static void MixedFreightTest(int h){
   BionicParts.TestTier=3;
   foreach(string mode in new[]{"Both","Changed","Replanted","Rejected","Redirect","Partial","Merged","DifferentStorage","Mismatch"}){
    var dirt=new Tag{name="Dirt"};var ore=new Tag{name="Cuprite"};
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);u.ShiftPriority(3,5);
    var cargo=u.GetComponent<BionicCargo>();var motion=u.GetComponent<BionicMotion>();
    // The dirt stack is right at the rock crusher, between the post and Mealwood.
    int m=h+3,field=h+5,foundation=field-64;
    var obj=Grid.Objects[m,1]=new GameObject{cell=m,id="RockCrusher"};
    obj.Add<Operational>().IsOperational=true;
    var machine=obj.Add<ComplexFabricator>();machine.Workable=obj.Add<Workable>();
    var hopper=machine.inStorage=obj.Add<Storage>();
    machine.recipe=new ComplexRecipe{time=1,ingredients=new[]{new ComplexRecipe.Part{material=ore,amount=100}}};
    var copperOrder=new FetchList2{Destination=hopper};
    copperOrder.FetchOrders.Add(new FetchOrder2{Destination=hopper,Tags={ore},TotalAmount=100});
    machine.DebugFetchLists.Add(copperOrder);
    var floor=Grid.Objects[foundation,2]=new GameObject{cell=foundation,id="FarmTile"};
    var plot=floor.Add<PlantablePlot>();var store=floor.Add<Storage>();
    var plant=plot.Occupant=new GameObject{cell=field,id="BasicSingleHarvestPlant"};
    plant.definition=new FertilizationMonitor.Def{consumedElements=new[]{new Nutrient{tag=dirt}}};
    var monitor=plant.Add<FertilizationMonitor.Instance>();monitor.target=store;
    var req=plant.Add<ManualDeliveryKG>();req.RequestedItemTag=dirt;req.Capacity=30;req.MakeOrder(store);
    var stock=Grid.Objects[m,0]=new GameObject{cell=m,nutrient=dirt};
    var pile=stock.Add<Pickupable>();pile.PrimaryElement.Mass=80;pile.objectLayerListItem=pile.pickupable=pile;
    void Tick(){
     if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;
     u.Sim200ms(.2f);
    }
    if(mode=="DifferentStorage")monitor.target=hopper;
    if(mode=="Mismatch"){req.DebugFetchList.FetchOrders[0].Tags.Clear();req.DebugFetchList.FetchOrders[0].Tags.Add(ore);}
    for(int i=0;i<40 && !u.CarryingFarmSupply;i++)Tick();
    if(mode=="DifferentStorage" || mode=="Mismatch"){
     Check(!cargo.Loaded && pile.PrimaryElement.Mass==80 && store.amount==0 && hopper.amount==0,mode+" skip invalid farm");
    }else{
     Check(u.CarryingFarmSupply && pile.PrimaryElement.Mass==50 && u.Activity().Contains("Dirt") &&
           u.Activity().Contains("BasicSingleHarvestPlant") && !u.Activity().Contains("RockCrusher"),mode+" show nutrient and crop");
     if(mode=="Changed")req.MakeOrder(store);
     if(mode=="Replanted")plot.Occupant=new GameObject{cell=field};
     if(mode=="Rejected")store.reject=true;
     if(mode=="Redirect")cargo.onSplit=()=>req.MakeOrder(hopper);
     if(mode=="Partial")store.amount=20;
     if(mode=="Merged")store.onStored=()=>req.MakeOrder(store);
     for(int i=0;i<45 && u.CarryingFarmSupply;i++)Tick();
     Check(hopper.items.Count==0 && hopper.amount==0 && !copperOrder.cancelled,mode+" no dirt in crusher");
     if(mode=="Both" || mode=="Partial" || mode=="Merged"){
      Check(store.amount==30 && store.items.Count==1 && store.items[0].HasTag(dirt) && monitor.fertilized &&
           monitor.updates==1 && cargo.receipt==true && cargo.lastInput==dirt && u.gameObject.cell==field,mode+" delivered to crop");
      Check(req.aborts==(mode=="Merged"?0:1) && req.updates==1,mode+" refresh only original order");
      if(mode=="Partial")Check(cargo.carried.PrimaryElement.Mass==20,"reduced demand retains unused dirt");
      if(mode=="Both"){
       var copper=Grid.Objects[h-3,0]=new GameObject{cell=h-3,nutrient=ore};
       var orePile=copper.Add<Pickupable>();orePile.objectLayerListItem=orePile.pickupable=orePile;orePile.PrimaryElement.Mass=150;
       for(int i=0;i<45 && !u.CarryingSupply;i++)Tick();
       Check(u.Activity().Contains("Cuprite") && u.Activity().Contains("RockCrusher"),"show machine and ore");
       for(int i=0;i<45 && machine.completed==0;i++)Tick();
       Check(hopper.items.Count==1 && hopper.items[0].HasTag(ore) && orePile.PrimaryElement.Mass==50 &&
             pile.PrimaryElement.Mass==50 && machine.completed==1 && !cargo.receipt.HasValue && cargo.lastInput==ore,"only copper delivered to active copper recipe");
       Grid.Objects[h-3,0]=null;
      }
     }else Check(!u.CarryingSupply && cargo.Loaded && cargo.carried.PrimaryElement.Mass==30 &&
           req.aborts==0 && monitor.updates==0 && store.amount==0,mode+" retain unaccepted dirt and keep order open");
    }
    u.Assign(null);Grid.Objects[m,1]=null;Grid.Objects[m,0]=null;Grid.Objects[foundation,2]=null;
   }
   BionicParts.TestTier=1;
  }
  static void FertilizerTest(int h){
   BionicParts.TestTier=3;
   foreach(string building in new[]{"PlanterBox","FarmTile","HydroponicFarm","BinFarm"}){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);
    var motion=u.GetComponent<BionicMotion>();var power=u.GetComponent<BionicCharge>();
    var nutrient=new Tag();int top=h-6+3*64;
    for(int j=0;j<=3;j++)Grid.HasLadder[h-6+j*64]=true;
    var a=new GameObject{cell=top,nutrient=nutrient}.Add<Pickupable>();
    a.PrimaryElement.Mass=30;a.objectLayerListItem=a.pickupable=a;Grid.Objects[top,0]=a.gameObject;
    if(building=="HydroponicFarm"){
     a.storage=dock.Add<Storage>();a.storage.items.Add(a.gameObject);a.gameObject.cell=h;Grid.Objects[top,0]=null;
    }
    if(building=="BinFarm"){
     var bin=Grid.Objects[h-4,1]=new GameObject{cell=h-4,id="StorageLocker"};
     a.storage=bin.Add<Storage>();a.storage.items.Add(a.gameObject);a.gameObject.cell=bin.cell;Grid.Objects[top,0]=null;
    }
    int cell=h+6-(building=="PlanterBox"?0:64);
    var o=new GameObject{cell=cell};int layer=building=="PlanterBox"?1:2;Grid.Objects[cell,layer]=o;
    var plot=o.Add<PlantablePlot>();var store=o.Add<Storage>();store.amount=3;
    var plant=plot.Occupant=new GameObject{cell=h+6};
    plant.definition=new FertilizationMonitor.Def{consumedElements=new[]{new Nutrient{tag=nutrient}}};
    var req=plant.Add<ManualDeliveryKG>();req.Capacity=10;req.RequestedItemTag=nutrient;
    var monitor=plant.Add<FertilizationMonitor.Instance>();monitor.target=store;
    req.MakeOrder(store,true);
    for(int j=0;j<10;j++)u.Sim200ms(.2f);
    Check(!u.CarryingFarmSupply && a.PrimaryElement.Mass==30,building+" no double fetch");
    req.DebugFetchList.InProgress=false;req.IsPaused=true;
    for(int j=0;j<10;j++)u.Sim200ms(.2f);
    Check(u.gameObject.cell==h,building+" respects disabled delivery");
    req.IsPaused=false;a.PrimaryElement.Element.IsSolid=false;
    for(int j=0;j<10;j++)u.Sim200ms(.2f);
    Check(u.gameObject.cell==h,building+" no liquid");
    a.PrimaryElement.Element.IsSolid=true;
    u.ShiftPriority(3,-5);
    for(int j=0;j<12;j++)u.Sim200ms(.2f);
    Check(!u.CarryingFarmSupply && a.ReservedAmount==0 && u.gameObject.cell==h,building+" agriculture disabled");
    u.ShiftPriority(3,3);
    a.PrimaryElement.MassPerUnit=10;
    for(int j=0;j<12;j++)u.Sim200ms(.2f);
    Check(!u.CarryingFarmSupply && a.ReservedAmount==0 && u.gameObject.cell==h,building+" skip indivisible nutrient");
    a.PrimaryElement.MassPerUnit=1;
    if(building=="FarmTile")u.GetComponent<BionicSlots>().bonus[3]=10;
    for(int j=0;j<40 && !u.CarryingFarmSupply;j++)u.Sim200ms(.2f);
    Check(u.CarryingFarmSupply && a.PrimaryElement.Mass==23 && store.amount==3,building+" take only seven");
    motion.Busy=false;
    int timer=0;
    for(int j=0;j<50 && store.amount<10;j++){
     u.Sim200ms(.2f);
     if(motion.played=="fertilize_loop"){
      timer++;
      if(store.amount<10)Check(ProgressBar.shown.ContainsKey(plant),building+" fertilizer bar");
     }
    }
    Check(!ProgressBar.shown.ContainsKey(plant),building+" no meter after delivery");
    Check(timer==(building=="FarmTile"?8:10),building+" fertilizer ticks use Botany");
    Check(store.amount==10 && motion.played=="fertilize_loop",building+" farm delivery");
    Check(monitor.fertilized && monitor.updates==1 && req.aborts==1 && req.updates==1,building+" notify plant after delivery");
    power.InTransit=true;float before=power.j;int where=u.gameObject.cell;
    for(int j=0;j<8;j++)u.Sim200ms(.2f);
    Check(u.gameObject.cell==where && power.j==before,building+" wait through capture");
    u.Assign(null);Grid.Objects[top,0]=null;Grid.Objects[cell,layer]=null;
    if(building=="BinFarm")Grid.Objects[h-4,1]=null;
    for(int j=0;j<=3;j++)Grid.HasLadder[h-6+j*64]=false;
   }
   BionicParts.TestTier=1;
  }
  static void SeedTest(int h){
   var fruit=new GameObject{id=Goods.Coconut}.Add<Pickupable>();
   fruit.TotalAmount=.99f;Check(!BionicLeash.TestSowable(fruit),"partial coconut is food only");
   fruit.TotalAmount=1;Check(BionicLeash.TestSowable(fruit),"whole coconut can be planted without Seed tag");
   foreach(string id in new[]{LemonRules.Branch,ValeRules.Berry,PuddingPuffpodConfig.PlantId,Dewdrop.Glowcap,"Other"}){
    var go=new GameObject{id=id};var crop=go.Add<Harvestable>();var producer=go.Add<SeedProducer>();
    producer.seedDropChances=.15f;
    BionicLeash.TestHarvest(crop,10);
    Check(crop.count==1 && Math.Abs(crop.chance-(id=="Other"?.15f:.48f))<.00001f &&
     producer.seedDropChances==.15f,id+" only one harvest with botany and restored plant chance");
    crop.completed_by=new object();
    BionicLeash.TestHarvest(crop,10);
    Check(crop.count==2 && crop.chance==.15f,id+" no second bonus when worker already set");
   }
   BionicParts.TestTier=3;
   foreach(int source in new[]{0,1,2})
   foreach(bool cancel in new[]{false,true}){
    bool fromPost=source==1;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var u=NewUnit(h);u.Assign(post);
    var cargo=u.GetComponent<BionicCargo>();var motion=u.GetComponent<BionicMotion>();
    var variety=new Tag();int top=h-6+3*64;
    for(int j=0;j<=3;j++)Grid.HasLadder[h-6+j*64]=true;
    var a=new GameObject{cell=top,variety=new Tag()}.Add<Pickupable>();a.TotalAmount=118;
    var b=new GameObject{cell=top,variety=variety}.Add<Pickupable>();b.TotalAmount=6;
    a.objectLayerListItem=a.pickupable=a;a.nextItem=b;b.pickupable=b;Grid.Objects[top,0]=a.gameObject;
    if(fromPost){b.storage=dock.Add<Storage>();b.storage.items.Add(b.gameObject);b.gameObject.cell=h;a.nextItem=null;}
    if(source==2){
     var bin=Grid.Objects[h-4,1]=new GameObject{cell=h-4,id="StorageLockerSmart"};
     b.storage=bin.Add<Storage>();b.storage.items.Add(b.gameObject);b.gameObject.cell=bin.cell;a.nextItem=null;
    }
    var plots=new PlantablePlot[3];
    for(int i=0;i<3;i++){
     var o=new GameObject{cell=h+5+i};Grid.Objects[o.cell,fromPost?2:1]=o;
     plots[i]=o.Add<PlantablePlot>();plots[i].requestedEntityTag=variety;plots[i].fetchChore=new FetchChore();
    }
    plots[2].fetchChore.fetcher=new object();
    for(int j=0;j<40 && !u.CarryingSeed;j++)u.Sim200ms(.2f);
    Check(u.CarryingSeed && cargo.carried.TotalAmount==2 && a.TotalAmount==118 && b.TotalAmount==4,"collect two correct seeds from floor, post or bin");
    Check(plots[0].Occupant==null && motion.played=="pickup","pick before planting");
    motion.Busy=false;
    if(cancel)plots[1].fetchChore=null;
    int planting=0;
    for(int j=0;j<120 && (u.CarryingSeed || u.gameObject.cell!=h);j++){
     u.Sim200ms(.2f);
     if(motion.Busy && motion.played=="plant_loop"){
      int k=planting/23;
      float fraction=ProgressBar.Value(plots[k]);
      Check(fraction>0 && fraction<1 && ProgressBar.Value(plots[1-k])<0,"only active plot shows planting progress");
      if(planting%23==0)Check(fraction<.1f,"new plot starts fresh");
      planting++;
     }else Check(ProgressBar.Value(plots[0])<0 && ProgressBar.Value(plots[1])<0,"no bar during travel");
    }
    Check(planting==(cancel?23:46),"Botany 2 needs 24 planting ticks, last tick releases action");
    Check(plots[0].Occupant!=null && plots[0].Occupant.GetComponent<Pickupable>().TotalAmount==1,"one seed deposited");
    Check((plots[1].Occupant==null)==cancel && plots[2].Occupant==null,"respect cancelled and claimed plots");
    Check(!u.CarryingSeed && u.gameObject.cell==h && (cancel?cargo.carried!=null && cargo.carried.TotalAmount==1:!cargo.Loaded),"return excess to dock");
    u.Assign(null);Grid.Objects[top,0]=null;
    if(source==2)Grid.Objects[h-4,1]=null;
    for(int i=0;i<3;i++)Grid.Objects[h+5+i,fromPost?2:1]=null;
    for(int j=0;j<=3;j++)Grid.HasLadder[h-6+j*64]=false;
   }
   BionicParts.TestTier=1;
  }
  static void BaseRangeTest(){
   int w=Grid.WidthInCells,home=16*w+32;
   var map=new BionicPathMap();
   for(int grade=1;grade<=3;grade++){
    BionicParts.TestTier=grade;
    int x=grade==1?15:20,y=new[]{2,5,10}[grade-1];
    var dock=new GameObject{cell=home};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var bot=NewUnit(home);bot.Assign(post);
    Check(bot.InReach(home) && bot.InReach(home+w),"base row zero, top row plus one");
    foreach(int sign in new[]{-1,1}){
     foreach(int side in new[]{-1,1}){
      int corner=home+sign*w*y+side*x;
      Check(bot.InReach(corner) && !bot.InReach(corner+side) && !bot.InReach(corner+sign*w),"base centered inclusive rectangle");
     }
     int step=1+sign*w,edge=home+y*step;
     for(int j=0;j<=y+1;j++)Grid.Solid[home+j*step-w]=true;
     bot.gameObject.cell=home;bot.TracePaths(map);
     Check(map.reached.Contains(edge) && !map.reached.Contains(edge+step),"preview includes last legal stair only");
     bot.gameObject.cell=edge;
     bot.TracePaths(map);
     Check(map.reached.Contains(home) && !map.reached.Contains(edge+step),"moving does not recenter range");
     bot.gameObject.cell=edge+step;
     bot.Sim200ms(.2f);
     Check(bot.gameObject.cell==edge,"outside unit can return across vertical boundary");
     for(int j=0;j<=y+1;j++)Grid.Solid[home+j*step-w]=false;
    }
    bot.Assign(null);
   }
   BionicParts.TestTier=1;
  }
  static void StepTest(int h){
   int w=Grid.WidthInCells;
   var map=new BionicPathMap();
   for(int grade=1;grade<=3;grade++){
    BionicParts.TestTier=grade;
    foreach(int dir in new[]{-1,1}){
     int wall=h+dir,top=wall+w,goal=wall+dir;
     var dock=new GameObject{cell=goal};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
     var bot=NewUnit(h);bot.Assign(post);
     Grid.Solid[wall]=true;
     bot.TracePaths(map);
     Check(map.reached.Contains(top) && map.reached.Contains(goal) && !map.reached.Contains(wall),"one tile climb shown");
     Grid.Solid[h+w]=true;bot.TracePaths(map);
     Check(!map.reached.Contains(top) && !map.reached.Contains(goal),"ceiling blocks jump");
     Grid.Solid[h+w]=false;Grid.Solid[top]=true;bot.TracePaths(map);
     Check(!map.reached.Contains(goal),"two high wall blocked");
     Grid.Solid[top]=false;bot.Sim200ms(.2f);
     Check(bot.gameObject.cell==top,"jump onto step");
     bot.TracePaths(map);Check(map.reached.Contains(h) && map.reached.Contains(goal),"preview during travel");
     bot.Sim200ms(.2f);Check(bot.gameObject.cell==goal,"jump down and reach charger");
     bot.Assign(null);Grid.Solid[wall]=false;
    }
   }
   BionicParts.TestTier=1;
  }
  static void QueueTest(int h){
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var p=dock.Add<BionicCharger>();
   var a=NewUnit(h);var b=NewUnit(h);var c=NewUnit(h);var d=NewUnit(h+4);
   var alt=new GameObject{cell=h+5};alt.Add<KPrefabID>();var spare=alt.Add<BionicCharger>();
   a.Assign(p);b.Assign(p);c.Assign(p);d.Assign(spare);d.Assign(p);
   Check(!p.HasSpace && d.Home==spare,"fourth refused without losing original post");
   a.Sim200ms(.2f);a.BeginCharge();var pa=a.GetComponent<BionicCharge>();pa.Charging=true;
   var pb=b.GetComponent<BionicCharge>();var pc=c.GetComponent<BionicCharge>();
   for(int j=0;j<4;j++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
   Check(pb.InDockQueue && pc.InDockQueue && b.gameObject.cell!=c.gameObject.cell &&
     Math.Abs(b.gameObject.cell-h)==1 && Math.Abs(c.gameObject.cell-h)==1,"opposite waiting tiles");
   float jb=pb.j,jc=pc.j;
   for(int j=0;j<300;j++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
   Check(Math.Abs(jb-pb.j-120)<.25f && Math.Abs(jc-pc.j-120)<.25f && !p.HasTurn(b) && !p.HasTurn(c),"60 seconds at tier one idle power");
   pa.j=36000;pa.Charging=false;p.LeaveLine(a);
   for(int j=0;j<4;j++){a.Sim200ms(.2f);b.Sim200ms(.2f);c.Sim200ms(.2f);}
   Check(b.gameObject.cell==h && b.WantsCharge(p) && !pb.InDockQueue && pc.InDockQueue && a.gameObject.cell!=h,"FIFO and clear platform");
   b.Assign(null);Check(p.HasSpace,"release assignment");
   for(int j=0;j<4;j++)c.Sim200ms(.2f);
   Check(c.gameObject.cell==h && !pc.InDockQueue && c.WantsCharge(p),"wake after head removed");
   d.Assign(p);Check(!p.HasSpace && d.Home==p,"use released binding");
   a.Assign(null);c.Assign(null);d.Assign(null);
   Check(!pa.InDockQueue && p.HasSpace,"unassign clears queue");
   Grid.HasDoor[h+1]=true;
   a.Assign(p);c.Assign(p);pa.j=10000;a.gameObject.cell=h;c.gameObject.cell=h;
   a.Sim200ms(.2f);c.Sim200ms(.2f);c.Sim200ms(.2f);
   Check(c.gameObject.cell==h-1 && pc.InDockQueue,"only open side");
   Grid.HasDoor[h+1]=false;
  }
  static void QueuePowerTest(int h){
   for(int grade=1;grade<=3;grade++){
    BionicParts.TestTier=grade;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var a=NewUnit(h);var b=NewUnit(h);var c=NewUnit(h);
    a.Assign(post);b.Assign(post);c.Assign(post);
    a.Sim200ms(.2f);a.BeginCharge();a.GetComponent<BionicCharge>().Charging=true;
    var pb=b.GetComponent<BionicCharge>();var pc=c.GetComponent<BionicCharge>();
    for(int i=0;i<4;i++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
    Check(pb.InDockQueue && pc.InDockQueue,"two waiting");
    float energy=.2f*BionicRules.Cell*grade;
    pb.j=energy;
    for(int i=0;i<1125;i++)b.Sim200ms(.2f);
    float spent=energy-pb.j;
    Check(Math.Abs(spent-new[]{450,540,675}[grade-1])<1 && pb.InDockQueue && pb.HasEnergy,"225 seconds at idle draw");
    int alerts=Notifier.alerts;
    pb.j=.1f;b.Sim200ms(.2f);
    Check(pb.j==0 && !pb.InDockQueue && pb.Stranded && b.Home==post && Notifier.alerts==alerts+1,"dead waiter gives up turn and keeps assignment");
    a.Assign(null);
    for(int i=0;i<5;i++){b.Sim200ms(.2f);c.Sim200ms(.2f);}
    Check(c.gameObject.cell==h && post.HasTurn(c) && !pc.InDockQueue && Notifier.alerts==alerts+1,"next unit proceeds after depletion");
    b.Assign(null);c.Assign(null);
   }
   BionicParts.TestTier=1;
  }
  static void IndependentDockTest(int h){
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   post.transfer=true;post.FreeCargo=0;
   var a=NewUnit(h);var b=NewUnit(h);a.Assign(post);b.Assign(post);
   var pa=a.GetComponent<BionicCharge>();var pb=b.GetComponent<BionicCharge>();
   var load=a.GetComponent<BionicCargo>();load.Full=load.Loaded=true;
   pa.j=0;
   Check(a.WantsCharge(post) && post.RequestTurn(a),"both stores full and battery empty");
   a.BeginCharge();pa.Charging=true;
   for(int i=0;i<188;i++){
    a.Sim200ms(.2f);b.Sim200ms(.2f);
    Check(a.WantsCharge(post) && !pa.WaitingForRoom && load.Loaded,"storage never interrupts ongoing charge");
    pa.j=BionicRules.Charge(pa.j,1,.2f,true);
   }
   Check(pa.j==36000 && pb.InDockQueue,"full charge in spite of full freight");
   pa.Charging=false;post.LeaveLine(a);
   for(int i=0;i<5;i++){a.Sim200ms(.2f);b.Sim200ms(.2f);}
   Check(pa.WaitingForRoom && !pa.InDockQueue && load.Loaded && Math.Abs(a.gameObject.cell-h)==1,"full unit steps aside to sleep with cargo");
   Check(post.HasTurn(b) && b.gameObject.cell==h && b.WantsCharge(post),"other unit occupies charger despite full storage");
   float asleep=pa.j;post.FreeCargo=99;
   for(int i=0;i<10;i++)a.Sim200ms(.2f);
   Check(asleep==pa.j && pa.WaitingForRoom && load.Loaded,"no partial unload or drain during freight sleep");
   b.Assign(null);post.Powered=false;post.FreeCargo=100;
   for(int i=0;i<4;i++)a.Sim200ms(.2f);
   Check(!load.Loaded && !pa.WaitingForRoom && post.FreeCargo==0,"unload without power once space opens");
   load.Loaded=load.Full=true;post.Powered=true;post.FreeCargo=100;
   a.gameObject.cell=h;pa.j=33000;pa.Charging=true;a.BeginCharge();a.Sim200ms(.2f);
   Check(!load.Loaded && post.FreeCargo==0 && a.WantsCharge(post),"unload during charge without interrupting");
   a.Assign(null);
  }
  static void DoorTest(){
   int w=Grid.WidthInCells,h=w*23+32,gate=h+1;
   var map=new BionicPathMap();
   var tile=new GameObject{cell=gate};var door=tile.Add<Door>();
   var dock=new GameObject{cell=h+2};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   for(int i=0;i<3;i++)Grid.Solid[h-w+i]=true;
   foreach(int c in new[]{gate,gate+w}){
    Grid.HasDoor[c]=Grid.CritterImpassable[c]=Grid.Solid[c]=true;
    Grid.Objects[c,1]=tile;
   }
   for(int grade=1;grade<=3;grade++){
    BionicParts.TestTier=grade;
    var bot=NewUnit(h);bot.Assign(post);
    int model=BionicDoorModels.Id(grade);
    int start=door.opens;
    door.group=0;door.masks.Clear();door.CurrentState=Door.ControlState.Auto;door.open=false;
    bot.TracePaths(map);Check(!map.reached.Contains(gate),"inherits robot ban");
    door.masks[model]=2;bot.TracePaths(map);
    Check(map.reached.Contains(h+2) && door.opens==start,"right only and preview has no side effect");
    bot.gameObject.cell=h+2;bot.TracePaths(map);Check(!map.reached.Contains(h),"right only blocks reverse");
    door.masks[model]=1;bot.TracePaths(map);Check(map.reached.Contains(h) && map.links.Count==4,"left only shown");
    bot.gameObject.cell=h;door.masks[model]=3;door.isSealed=true;bot.TracePaths(map);
    Check(!map.reached.Contains(gate),"no entry while sealed");
    door.isSealed=false;door.CurrentState=Door.ControlState.Locked;bot.TracePaths(map);
    Check(!map.reached.Contains(gate),"locked despite allowance");
    door.CurrentState=Door.ControlState.Opened;door.open=true;door.masks[model]=0;bot.TracePaths(map);
    Check(!map.reached.Contains(gate),"opened door still respects robot restrictions");
    door.CurrentState=Door.ControlState.Auto;door.open=false;door.masks.Clear();door.group=3;
    door.masks[BionicDoorModels.Id(grade%3+1)]=0;
    bot.GetComponent<BionicCharge>().j=4000;
    bot.Sim200ms(.2f);
    Check(bot.gameObject.cell==h && door.opens==start+1,"request before moving");
    Check(bot.CheckStep(h,gate,out bool ready) && !ready && door.opens==start+1,"wait once for motor");
    door.masks[model]=0;Check(!bot.CheckStep(h,gate,out _),"permission revoked while opening");
    bot.Assign(null);Check(door.opens==door.closes,"cancel balances open count");
    door.masks[model]=2;door.open=true;bot.Assign(post);
    bot.Sim200ms(.2f);Check(bot.gameObject.cell==gate && door.opens==door.closes+1,"hold while inside");
    bot.Sim200ms(.2f);Check(bot.gameObject.cell==h+2 && door.opens==door.closes,"clear threshold on return");
    bot.Assign(null);
    Grid.Solid[gate-w]=false;door.masks[model]=0;bot.gameObject.cell=h;bot.Assign(post);bot.TracePaths(map);
    Check(!map.reached.Contains(h+2),"no hop through restricted door");
    door.masks[model]=3;bot.TracePaths(map);
    Check(map.reached.Contains(h+2),"permitted hop with headroom");
    bot.Sim200ms(.2f);Check(bot.gameObject.cell==h+2 && door.opens==start+3 && door.closes==door.opens,"two cells of same door request once");
    Grid.Solid[gate-w]=true;bot.Assign(null);
   }
   foreach(int c in new[]{gate,gate+w}){
    Grid.HasDoor[c]=Grid.CritterImpassable[c]=Grid.Solid[c]=false;
    Grid.Objects[c,1]=null;
   }
   for(int i=0;i<3;i++)Grid.Solid[h-w+i]=false;
   HatchTest(h);
   BionicParts.TestTier=1;
  }
  static void HatchTest(int h){
   int w=Grid.WidthInCells;
   var map=new BionicPathMap();
   var tile=new GameObject{cell=h};var door=tile.Add<Door>();door.horizontal=true;
   // A rotated 2x1 door has a fake floor over each half. Neither half can contain a ladder.
   foreach(int c in new[]{h,h+1}){
    Grid.HasDoor[c]=Grid.CritterImpassable[c]=Grid.Solid[c]=Grid.FakeFloor[c]=true;
    Grid.Objects[c,1]=tile;
   }
   foreach(int mid in new[]{h,h+1})foreach(int sign in new[]{1,-1}){
    int below=mid-w,src=mid-sign*w,dst=mid+sign*w;
    int yes=sign==1?1:2,no=3-yes;
    var dock=new GameObject{cell=dst};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    Grid.HasLadder[below]=true;
    for(int grade=1;grade<=3;grade++){
     BionicParts.TestTier=grade;
     var bot=NewUnit(src);bot.Assign(post);bot.GetComponent<BionicCharge>().j=4000;
     int model=BionicDoorModels.Id(grade),opens=door.opens;
     door.CurrentState=Door.ControlState.Auto;door.open=false;door.masks.Clear();door.group=yes;
     bot.TracePaths(map);
     Check(map.reached.Contains(dst)==(grade==3),"rotated door bridges a ladder only for a climber");
     if(grade<3){bot.Assign(null);continue;}
     Check(!map.reached.Contains(mid) && map.links.Contains(src) && map.links.Contains(dst),"climb through without standing in door");
     door.masks[model]=no;bot.TracePaths(map);
     Check(!map.reached.Contains(dst),"opposite custom direction blocks inherited allowance");
     door.masks[model]=0;door.open=true;bot.TracePaths(map);
     Check(!map.reached.Contains(dst),"another robot opening the hatch cannot bypass a ban");
     door.masks[model]=yes;door.group=0;door.open=false;
     door.CurrentState=Door.ControlState.Locked;bot.TracePaths(map);
     Check(!map.reached.Contains(dst),"locked hatch blocks custom allowance");
     door.CurrentState=Door.ControlState.Auto;
     Grid.HasLadder[below]=false;bot.TracePaths(map);
     Check(!map.reached.Contains(dst),"no free two-cell vertical jump");
     Grid.HasLadder[below]=true;bot.TracePaths(map);
     Check(map.reached.Contains(dst) && door.opens==opens,"custom override and preview without opening");
     bot.Sim200ms(.2f);
     Check(bot.gameObject.cell==src && door.opens==opens+1,"return waits at hatch");
     Check(bot.CheckStep(src,dst,out bool ready) && !ready && door.opens==opens+1,"one motor request");
     door.masks[model]=no;Check(!bot.CheckStep(src,dst,out _),"recheck hatch while opening");
     bot.Assign(null);Check(door.closes==door.opens,"cancel releases hatch");
     bot.Assign(post);door.open=true;door.masks[model]=yes;
     bot.Sim200ms(.2f);
     Check(bot.gameObject.cell==dst && door.opens==opens+2 && door.closes==door.opens,"actual return through hatch");
     bot.Assign(null);
    }
    Grid.HasLadder[below]=false;
   }
   // All chassis can cross a one-tile step directly under the end of a hatch.
   // A downward leap sweeps the top corner on the same row as the source.
   Grid.Solid[h-1-w]=Grid.Solid[h-2*w]=true;
   foreach(int sign in new[]{1,-1})for(int grade=1;grade<=3;grade++){
    int src=sign==1?h-w:h-1,dst=sign==1?h-1:h-w;
    var dock=new GameObject{cell=dst};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    BionicParts.TestTier=grade;var bot=NewUnit(src);bot.Assign(post);
    bot.GetComponent<BionicCharge>().j=4000;
    door.CurrentState=Door.ControlState.Auto;door.group=3;door.masks.Clear();door.open=false;
    int model=BionicDoorModels.Id(grade),opens=door.opens;
    door.masks[model]=sign==1?2:1;
    bot.TracePaths(map);Check(!map.reached.Contains(dst),"step corner respects one-way hatch");
    door.masks[model]=0;
    bot.TracePaths(map);Check(!map.reached.Contains(dst),"step corner respects closed permissions");
    door.masks[model]=sign==1?1:2;
    bot.TracePaths(map);Check(map.reached.Contains(dst) && map.links.Contains(dst) && door.opens==opens,"legal corner preview");
    bot.Sim200ms(.2f);Check(bot.gameObject.cell==src && door.opens==opens+1,"all tiers request hatch");
    door.open=true;Check(bot.CheckStep(src,dst,out bool ready) && ready,"hatch opens for step");
    bot.Land(src,dst);Check(door.opens==door.closes,"step releases hatch");
    bot.Assign(null);
   }
   Grid.Solid[h-1-w]=Grid.Solid[h-2*w]=false;
   foreach(int c in new[]{h,h+1}){
    Grid.HasDoor[c]=Grid.CritterImpassable[c]=Grid.Solid[c]=Grid.FakeFloor[c]=false;
    Grid.Objects[c,1]=null;
   }
  }
  static PrioritySetting Normal(int n)=>new PrioritySetting(PriorityScreen.PriorityClass.basic,n);
  static PrioritySetting Urgent()=>new PrioritySetting(PriorityScreen.PriorityClass.topPriority,1);
  static ComplexFabricator ReadyMachine(int cell,PrioritySetting priority){
   var o=Grid.Objects[cell,1]=new GameObject{cell=cell,id="RockCrusher"};
   o.Add<Operational>().IsOperational=true;
   var f=o.Add<ComplexFabricator>();f.Workable=o.Add<Workable>();f.Workable.workTime=100;
   f.CurrentWorkingOrder=new ComplexRecipe{time=100};f.WaitingForWorker=true;f.chore=new Chore{masterPriority=priority};
   return f;
  }
  static void PriorityTest(int h){
   BionicParts.TestTier=3;
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
   var unit=NewUnit(h);unit.Assign(post);var map=WorldContainer.map;
   var near=ReadyMachine(h+2,Normal(1));var far=ReadyMachine(h-8,Normal(9));
   void Run(int count){while(count-->0)unit.Sim200ms(.2f);}
   void Reset(){unit.Assign(null);unit.gameObject.cell=h;unit.Assign(post);}
   Run(1);Check(!far.chore.Available() && near.chore.Available(),"9 beats closer 1");
   Reset();near.chore.masterPriority=Normal(9);Run(1);
   Check(!near.chore.Available() && far.chore.Available(),"equal jobs use route cost");
   Reset();far.chore.priorityMod=1;Run(1);Check(!far.chore.Available(),"native priority modifier before route cost");
   Reset();far.chore.priorityMod=0;far.chore.choreType.priority=1;Run(1);
   Check(!far.chore.Available(),"native chore type before distance");
   Reset();far.chore.choreType.priority=0;
   var site=Grid.Objects[h+6,2]=new GameObject{cell=h+6};
   var work=site.Add<Constructable>();work.buildChore=new Chore{masterPriority=Normal(1)};
   unit.ShiftPriority(2,2);Run(1);Check(!work.buildChore.Available(),"personal rank precedes 1-9");
   Reset();far.chore.masterPriority=new PrioritySetting(PriorityScreen.PriorityClass.high,1);Run(1);
   Check(!far.chore.Available(),"high class before personal rank");
   Reset();near.chore.masterPriority=Urgent();map.yellow=true;Run(1);
   Check(!near.chore.Available(),"!! beats high even at value 1");
   Reset();unit.ShiftPriority(4,-5);Run(1);Check(!work.buildChore.Available(),"!! cannot enable disabled work");
   Reset();unit.ShiftPriority(4,3);unit.ShiftPriority(2,-2);Grid.Objects[h+6,2]=null;
   map.yellow=false;near.chore.masterPriority=Normal(9);far.chore.masterPriority=Normal(1);
   Run(6);float start=near.OrderProgress;
   Check(start>0 && near.GetComponent<Operational>().active,"regular machine working");
   map.yellow=true;far.chore.masterPriority=Urgent();far.GetComponent<Operational>().IsOperational=false;
   Run(12);Check(near.OrderProgress>start && !near.chore.Available() && far.chore.Available(),"unavailable alert keeps work");
   far.GetComponent<Operational>().IsOperational=true;
   var t=new Tag();far.chore.choreType.tags.Add(t);near.chore.choreType.interruptExclusion.Add(t);
   Run(8);Check(!near.chore.Available(),"native interrupt exclusions");
   near.chore.choreType.interruptExclusion.Clear();near.chore.choreType.interruptPriority=100;
   Run(8);Check(!near.chore.Available(),"matching interrupt power does not preempt");
   near.chore.choreType.interruptPriority=0;Run(8);
   Check(near.chore.Available() && !far.chore.Available() && !near.GetComponent<Operational>().active &&
    near.OrderProgress>start,"yellow interrupts ordinary work without erasing progress");
   near.chore.masterPriority=Urgent();Run(16);Check(far.OrderProgress>0 && near.chore.Available(),"no yellow ping pong");
   unit.Assign(null);map.yellow=false;Grid.Objects[h+2,1]=Grid.Objects[h-8,1]=null;BionicParts.TestTier=1;
  }
  static void PressAlertTest(int h){
   BionicParts.TestTier=3;
   foreach(int count in new[]{1,2}){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var unit=NewUnit(h);unit.Assign(post);var motion=unit.GetComponent<BionicMotion>();
    var map=WorldContainer.map;
    var near=ReadyMachine(h+2,Normal(9));
    var press=Grid.Objects[h+9,1]=new GameObject{cell=h+9,id="MilkPress"};
    var priority=press.Add<Prioritizable>();priority.value=count==1?Normal(1):Urgent();map.yellow=count==2;
    press.Add<Operational>().IsOperational=true;
    var f=press.Add<ComplexFabricator>();f.Workable=press.Add<Workable>();f.Workable.workTime=40;
    var dest=f.inStorage=press.Add<Storage>();dest.byTag=true;dest.capacity=400;
    var leaf=new Tag{name="Kelp"};var water=new Tag{name="Water"};
    f.batches=count;
    f.recipe=new ComplexRecipe{time=40,ingredients=new[]{
     new ComplexRecipe.Part{material=leaf,amount=25},new ComplexRecipe.Part{material=water,amount=75}}};
    FetchChore Order(Tag mat,float qty){
     var list=new FetchList2{Destination=dest};var req=new FetchOrder2{Destination=dest,TotalAmount=count*qty};
     req.Tags.Add(mat);list.FetchOrders.Add(req);f.DebugFetchLists.Add(list);
     return req.Chores[0];
    }
    var leaves=Order(leaf,25);var liquid=Order(water,75);
    leaves.masterPriority=liquid.masterPriority=priority.value;
    var bin=Grid.Objects[h-4,1]=new GameObject{cell=h-4,id="StorageLocker"};
    var stock=bin.Add<Storage>();var piece=new GameObject{cell=h-4,nutrient=leaf}.Add<Pickupable>();
    piece.PrimaryElement.Mass=80;piece.storage=stock;stock.items.Add(piece.gameObject);
    var tap=Grid.Objects[h-6,1]=new GameObject{cell=h-6,id="LiquidBottler",operational=true};
    var b=tap.Add<Bottler>();b.storage=tap.Add<Storage>();b.userMaxCapacity=200;b.workTime=1;
    var p=new GameObject{cell=h-6,nutrient=water,sourceTag=GameTags.LiquidSource}.Add<Pickupable>();
    p.PrimaryElement.Mass=200;p.PrimaryElement.Element=new Element{IsLiquid=true};
    p.storage=b.storage;b.storage.items.Add(p.gameObject);p.targetWorkable=b;
    void Tick(){if(motion.played=="pickup" || motion.played=="putdown")motion.Busy=false;unit.Sim200ms(.2f);}
    if(count==1){
     for(int i=0;i<8;i++)Tick();
     Check(near.OrderProgress>0 && leaves.Available() && liquid.Available(),"ordinary low priority press waits");
     priority.value=leaves.masterPriority=liquid.masterPriority=Urgent();map.yellow=true;
    }
    for(int i=0;i<90 && dest.amount<100*count;i++)Tick();
    Check(dest.GetAmountAvailable(leaf)==25*count && dest.GetAmountAvailable(water)==75*count &&
     p.PrimaryElement.Mass==200-75*count && piece.PrimaryElement.Mass==80-25*count,"MilkPress separate leaf and water requests");
    Check(leaves.Available() && liquid.Available() && near.chore.Available() && f.DebugFetchLists.Count==0,"press intake releases both gates");
    for(int i=0;i<250 && f.completed==0;i++)Tick();
    Check(f.completed==1 && near.chore.Available(),"slime alone completes priority MilkPress recipe");
    unit.Assign(null);map.yellow=false;
    Grid.Objects[h+2,1]=Grid.Objects[h+9,1]=Grid.Objects[h-4,1]=Grid.Objects[h-6,1]=null;
   }
   BionicParts.TestTier=1;
  }
  static void ShutdownTest(int h){
   var map=WorldContainer.map;
   foreach(int tier in new[]{1,2,3}){
    BionicParts.TestTier=tier;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var a=NewUnit(h);var b=NewUnit(h);a.Assign(post);b.Assign(post);
    var pa=a.GetComponent<BionicCharge>();var pb=b.GetComponent<BionicCharge>();
    Check(!a.PoweredOff && !b.PoweredOff,"new units default to on");
    a.Sim200ms(.2f);a.BeginCharge();pa.Charging=true;
    for(int i=0;i<5;i++)b.Sim200ms(.2f);
    Check(pb.InDockQueue && pa.Charging,"dock and waiting slot established");
    b.SetPoweredOff(true);float charge=pb.j;int at=b.gameObject.cell;
    Check(!pb.InDockQueue && b.waitingCell<0 && pa.Charging && b.Home==post,"shut down waiter leaves plug alone");
    a.SetPoweredOff(true);a.SetPoweredOff(true);
    Check(!pa.Charging && post.HasTurn(b) && !a.WantsCharge(post) && a.BoundTo(post),"unplug without unbinding");
    var dig=Dig(h+6);dig.chore.masterPriority=Urgent();map.red=map.yellow=true;
    for(int i=0;i<16;i++){a.Sim200ms(.2f);b.Sim200ms(.2f);}
    b.Earn(600f);
    Check(dig.chore.Available() && b.Level==0 && pb.j==charge && b.gameObject.cell==at,"off ignores alerts, earns and drains nothing");
    b.SetPoweredOff(false);b.Sim200ms(.2f);
    Check(!b.PoweredOff && !dig.chore.Available() && a.PoweredOff,"wake resumes dispatch without waking other units");
    b.SetPoweredOff(true);
    Check(dig.chore.Available(),"stop releases dig reservation");
    Diggable.map.Remove(h+6);Grid.Solid[h+6]=false;map.red=map.yellow=false;
    pa.j=0;Check(!a.WantsCharge(post),"flat powered-off unit never occupies plug");
    a.SetPoweredOff(false);Check(a.WantsCharge(post) && pa.j==0,"wake at zero requests charge without adding energy");
    var saved=typeof(BionicLeash).GetField("manualShutdown",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    Check(saved.IsDefined(typeof(KSerialization.Serialize),false),"shutdown is serialized");
    var restored=NewUnit(h);saved.SetValue(restored,saved.GetValue(b));restored.Assign(post);
    restored.Sim200ms(.2f);Check(restored.PoweredOff && !restored.WantsCharge(post) && !post.HasSpace,"load retains off state and binding");
    restored.Assign(null);a.Assign(null);b.Assign(null);
   }
   BionicParts.TestTier=3;
   var baseObj=new GameObject{cell=h};baseObj.Add<KPrefabID>();var home=baseObj.Add<BionicCharger>();home.transfer=true;
   var u=NewUnit(h);u.Assign(home);var motion=u.GetComponent<BionicMotion>();var battery=u.GetComponent<BionicCharge>();
   var machine=ReadyMachine(h+2,Normal(5));var op=machine.GetComponent<Operational>();
   for(int i=0;i<7;i++)u.Sim200ms(.2f);
   float progress=machine.OrderProgress;
   Check(op.active && progress>0 && !machine.chore.Available(),"machine running before shutdown");
   u.SetPoweredOff(true);u.Sim200ms(.2f);
   Check(!op.active && !motion.Busy && machine.chore.Available() && machine.OrderProgress==progress,"release work and preserve machine progress");
   u.SetPoweredOff(false);for(int i=0;i<5;i++)u.Sim200ms(.2f);
   Check(machine.OrderProgress>progress,"resume unfinished operation after wake");
   u.SetPoweredOff(true);Grid.Objects[h+2,1]=null;
   var tag=new Tag{name="ore"};
   var p=new GameObject{cell=h-5,nutrient=tag}.Add<Pickupable>();
   p.PrimaryElement.Mass=50;p.objectLayerListItem=p.pickupable=p;Grid.Objects[h-5,0]=p.gameObject;
   var site=Grid.Objects[h+6,2]=new GameObject{cell=h+6};
   var dest=site.Add<Storage>();var list=site.Add<Constructable>().fetchList=new FetchList2{Destination=dest};
   var req=new FetchOrder2{Destination=dest,TotalAmount=20,Tags={tag}};list.FetchOrders.Add(req);var gate=req.Chores[0];
   u.SetPoweredOff(false);u.Sim200ms(.2f);
   Check(!gate.Available() && p.ReservedAmount==20,"reserve material before shutdown");
   motion.Moving=motion.Busy=true;u.SetPoweredOff(true);
   Check(!motion.Moving && gate.Available() && p.ReservedAmount==0 && p.PrimaryElement.Mass==50,"stop movement and release source");
   u.SetPoweredOff(false);
   for(int i=0;i<25 && !u.CarryingSupply;i++)u.Sim200ms(.2f);
   var cargo=u.GetComponent<BionicCargo>();var load=cargo.carried;
   Check(load!=null && load.PrimaryElement.Mass==20 && p.PrimaryElement.Mass==30,"loaded before shutdown");
   u.SetPoweredOff(true);battery.InTransit=true;u.Sim200ms(.2f);battery.InTransit=false;
   for(int i=0;i<20;i++)u.Sim200ms(.2f);
   Check(u.PoweredOff && cargo.carried==load && cargo.Loaded && gate.Available() && dest.amount==0 &&
    home.FreeCargo==BionicRules.DockCapacity,"inventory retained while off including capture");
   u.SetPoweredOff(false);for(int i=0;i<18 && cargo.Loaded;i++)u.Sim200ms(.2f);
   Check(!cargo.Loaded && home.FreeCargo<BionicRules.DockCapacity,"retained freight delivered to post after wake");
   u.Assign(null);Grid.Objects[h-5,0]=Grid.Objects[h+6,2]=null;BionicParts.TestTier=1;
  }
  static void DockAlertTest(int h){
   BionicParts.TestTier=3;
   var map=WorldContainer.map;
   foreach(bool waiting in new[]{false,true}){
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var first=NewUnit(h);first.Assign(post);first.Sim200ms(.2f);first.BeginCharge();
    var connected=first.GetComponent<BionicCharge>();connected.Charging=true;
    var unit=waiting?NewUnit(h):first;
    if(waiting){unit.Assign(post);for(int i=0;i<4;i++)unit.Sim200ms(.2f);}
    var cell=unit.GetComponent<BionicCharge>();cell.j=3500;
    var f=ReadyMachine(h+8,Urgent());map.yellow=true;
    bool Waiting()=>waiting?cell.InDockQueue:cell.Charging;
    void Run(int n){while(n-->0)unit.Sim200ms(.2f);}
    Run(12);Check(Waiting() && f.chore.Available(),"yellow preserves plug or queue");
    map.red=true;map.yellow=false;f.chore.masterPriority=Normal(1);unit.ShiftPriority(4,-5);
    Run(9);Check(Waiting() && f.chore.Available(),"red respects disabled work");
    unit.ShiftPriority(4,3);f.gameObject.id="MissileFabricator";Run(9);
    Check(Waiting() && f.chore.Available(),"red respects skill gate");
    f.gameObject.id="RockCrusher";
    for(int i=0;i<4;i++)Grid.Solid[h+4+64*i]=true;
    Run(9);Check(Waiting() && f.chore.Available(),"red does not abandon dock for unreachable work");
    for(int i=0;i<4;i++)Grid.Solid[h+4+64*i]=false;
    Run(20);Check(!cell.Charging && !cell.InDockQueue && !unit.WantsCharge(post) &&
     !f.chore.Available() && f.OrderProgress>0 && unit.Home==post,"red forces ordinary work under 20 percent");
    Check(!waiting || connected.Charging && post.HasTurn(first),"dispatching waiter never unplugs head");
    map.red=false;Run(1);Check(f.chore.Available() && unit.WantsCharge(post),"red ends, low power returns");
    unit.Assign(null);if(waiting)first.Assign(null);Grid.Objects[h+8,1]=null;
   }
   var o=new GameObject{cell=h};o.Add<KPrefabID>();var home=o.Add<BionicCharger>();
   var bot=NewUnit(h);bot.Assign(home);bot.Sim200ms(.2f);bot.BeginCharge();
   var power=bot.GetComponent<BionicCharge>();power.Charging=true;power.j=0;
   var job=ReadyMachine(h+5,Urgent());map.red=map.yellow=true;
   bot.Sim200ms(.2f);Check(power.Charging && job.chore.Available(),"zero stays on plug");
   power.j=1;bot.Sim200ms(.2f);Check(!power.Charging && !job.chore.Available(),"one joule can accept work");
   bot.Assign(null);map.red=map.yellow=false;Grid.Objects[h+5,1]=null;
   BionicParts.TestTier=1;
  }
  static void ServiceTest(int h){
   foreach(bool flip in new[]{false,true})foreach(int tier in new[]{1,2,3,4})
   foreach(string mode in new[]{"run","off","none","busy","perk","cancel","blocked","wrong","driver","replace","wire"}){
    if(flip && mode=="wire")continue;
    BionicParts.TestTier=tier;
    var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();
    var unit=NewUnit(h);unit.Assign(post);unit.GetComponent<BionicCharge>().j=36000;
    if(mode=="off")unit.ShiftPriority(flip?4:2,-5);
    int tile=h+1,layer=(int)(mode=="wire"?ObjectLayer.Wire:ObjectLayer.Building);
    var obj=Grid.Objects[tile,layer]=new GameObject{cell=tile};
    var d=obj.Add<Deconstructable>();
    var heap=obj.Add<CompostWorkable>();
    var remote=obj.Add<ManuallySetRemoteWorkTargetComponent>();
    var op=obj.Add<Operational>();op.IsOperational=mode!="blocked";
    Workable target=flip?(Workable)heap:d;target.WorkTimeRemaining=target.workTime=2;
    int flips=0;
    var order=new StandardChoreBase{target=target,choreType=flip?Db.Get().FlipCompost:Db.Get().Deconstruct,
       onComplete=_=>{flips++;remote.RemoteDockChore=null;}};
    if(mode=="busy")target.worker=new object();
    if(mode=="driver")order.driver=new object();
    if(mode=="perk")target.requiredSkillPerk="Special";
    if(mode=="blocked")d.allowDeconstruction=false;
    if(mode=="wrong")order.choreType=new ChoreType();
    if(mode!="none"){if(flip)remote.RemoteDockChore=order;else d.chore=order;}
    bool allowed=tier>=(flip?3:2);
    void Run(int n){for(int i=0;i<n;i++)unit.Sim200ms(.2f);}
    if(mode=="cancel" || mode=="replace"){
     Run(2);
     if(allowed)Check(!order.Available(),"service reserved");
     if(flip)remote.RemoteDockChore=null;else d.chore=null;
     if(mode=="replace"){
      var next=new StandardChoreBase{target=target,choreType=order.choreType,driver=new object()};
      if(flip)remote.RemoteDockChore=next;else d.chore=next;
     }
    }
    Run(40);
    bool done=allowed && (mode=="run" || mode=="wire");
    Check(flips==(done && flip?1:0) && d.refunds==(done && !flip?1:0),"native service "+tier+" "+flip+" "+mode);
    Check(order.Available(),"released service "+mode);
    unit.Assign(null);Grid.Objects[tile,layer]=null;
   }
   BionicParts.TestTier=1;
   Console.WriteLine("PASS 84 native service scenarios");
  }
  static void Main(){
   for(int r=0;r<=5;r++)for(int old=0;old<=5;old++)for(int a=0;a<20;a++)for(int b=0;b<20;b++)
    Check(BionicSchedule.Better(BionicSchedule.Score(null,r,a),BionicSchedule.Score(null,old,b))==(r!=0 && (r*100-a>old*100-b)),"ranking");
   int h=288;
   for(int x=0;x<64;x++)Grid.Solid[192+x]=true;
   ServiceTest(h);SkillWarningTest(h);AutoCollectTest(h);IdleParking(h);IdleSearchThrottle(h);ChargeHandoff(h);MultiStop(h);
   BaseRangeTest();UprootTest(h);GrowthTest(h);SaveNormalizationTest(h);FarmStationTest(h);StepTest(h);ReservationTest(h);SingleSide(h);SupplyTest(h);ContainerTest(h);BottlerTest(h);SeedTest(h);FertilizerTest(h);WholeStackTest();MixedFreightTest(h);SpeedTest(h);CookingTest(h);SpecialCooking(h);MachineRules(h);SkilledMachines(h);
   PriorityTest(h);PressAlertTest(h);DockAlertTest(h);ShutdownTest(h);QueueTest(h);IndependentDockTest(h);
   Check(BionicRules.Face(false,1,true)=="queue_loop" && BionicRules.Face(false,0,true)=="sleep_loop","queue keeps display awake only with power");
   Check(BionicRules.Transition("queue_loop","charging_loop")=="charge_pre" && BionicRules.Transition("queue_loop","idle_loop")==null,"queue hands off directly");
   Check(BionicRules.Transition("queue_loop","sleep_loop")=="sleep_pre","blocked unit still sleeps");
   var dock=new GameObject{cell=h};dock.Add<KPrefabID>();var post=dock.Add<BionicCharger>();BionicCharger.Posts.Add(post);
   var obj=new GameObject{cell=h+1};obj.Add<KPrefabID>();var bot=obj.Add<BionicLeash>();var power=obj.Add<BionicCharge>();obj.Add<BionicMotion>();obj.Add<BionicSlots>();var cargo=obj.Add<BionicCargo>();bot.Init();
   for(int tier=1;tier<=3;tier++){
    float cap=36000*tier;
    Check(!BionicRules.ForceCharge(cap*.2f,cap) && BionicRules.ForceCharge(cap*.2f-1,cap),"strict 20%");
    Check(!BionicRules.IdleCharge(cap*.9f,cap) && BionicRules.IdleCharge(cap*.9f-1,cap),"strict 90%");
   }
   obj.cell=h-3;
   for(int n=0;n<15;n++)bot.Sim200ms(.2f);
   Check(bot.Home==null && obj.cell==h-3,"no implicit assignment");
   power.j=0;Check(!bot.WantsCharge(post),"unassigned flat battery cannot dock");
   var otherPost=new GameObject{cell=h+2};otherPost.Add<KPrefabID>();var second=otherPost.Add<BionicCharger>();
   bot.Assign(second);Check(bot.WantsCharge(second) && !bot.WantsCharge(post),"exclusive charge permission");
   bot.Assign(post);Check(bot.BoundTo(post) && !bot.BoundTo(second),"transfer replaces former assignment");
   bot.Assign(null);Check(!bot.WantsCharge(post) && !bot.InReach(h),"unassign clears work range");
   power.j=18000;bot.Assign(post);
   for(int i=0;i<4;i++)bot.Sim200ms(.2f);
   Check(obj.cell==h,"idle frame leaves assembler and reaches dock");
   Check(bot.WantsCharge(post),"idle half-full asks to dock");
   bot.BeginCharge();power.j=35000;
   bot.Sim200ms(.2f);Check(bot.WantsCharge(post),"top up persists through 90% and outage");
   power.j=36000;bot.Sim200ms(.2f);
   Check(!bot.WantsCharge(post),"release full battery");
   obj.cell=h+1;power.j=18000;
   var far=Dig(h+7);
   var stack=new GameObject{cell=h-2,sourceTag=GameTags.Garbage};var p=stack.Add<Pickupable>();p.pickupable=p.objectLayerListItem=p;Grid.Objects[h-2,0]=stack;
   bot.ShiftPriority(1,1);bot.ShiftPriority(4,1);
   Check(bot.Priority(4)==0,"locked");Check(bot.Priority(1)==4,"arrow");
   power.Visible=false;bot.Sim200ms(.2f);Check(obj.cell==h+1,"release");
   power.Visible=true;bot.Sim200ms(.2f);Check(obj.cell==h+2,"priority over distance");
   bot.ShiftPriority(1,-1);bot.Sim200ms(.2f);Check(obj.cell==h+1,"equal choose shortest");
   for(int i=0;i<3;i++)bot.Sim200ms(.2f);
   Check(cargo.Loaded && obj.cell==h,"cargo waits full post");
   Check(BionicRules.DockCapacity==10000f,"ten tonne charger");
   post.FreeCargo=0;float beforeWait=power.j;
   for(int i=0;i<10;i++)bot.Sim200ms(.2f);
   Check(!power.WaitingForRoom && power.j==beforeWait && cargo.Loaded && far.ticks==0 && bot.WantsCharge(post),"cargo cannot block idle charging");
   post.FreeCargo=99;bot.Sim200ms(.2f);Check(bot.WantsCharge(post),"insufficient space still allows charging");
   post.FreeCargo=100;bot.Sim200ms(.2f);Check(!power.WaitingForRoom,"exact clearance");
   cargo.Loaded=false;
   post.FreeCargo=0;Check(!BionicRules.WaitForSpace(0,0),"empty cargo ignores full dock");
   post.FreeCargo=BionicRules.DockCapacity;
   for(int i=1;i<=3;i++)Check(BionicRules.CarryLimit(i,0)==new[]{300,600,1000}[i-1] && BionicRules.CarryLimit(i,5)==new[]{300,600,1000}[i-1]+50,"payload by tier");
   for(int i=0;i<7;i++)bot.Sim200ms(.2f);
   Check(far.ticks==1 && Math.Abs(far.delta-.3f)<.00001f,"digging 2 scales work tick");
   power.j=7199;
   for(int i=0;i<8;i++)bot.Sim200ms(.2f);
   Check(obj.cell==h && bot.WantsCharge(post) && far.ticks==1,"return overrides dig");
   power.j=12000;bot.Sim200ms(.2f);Check(obj.cell==h && bot.WantsCharge(post),"hysteresis");
   while(power.NeedsCharge)power.j=BionicRules.Charge(power.j,1,.2f,true);
   for(int i=0;i<10;i++)bot.Sim200ms(.2f);
   Check(far.ticks==3 && power.j<36000,"resumed");
   var blocked=Dig(h+11);Grid.HasDoor[h+8]=true;
   for(int i=0;i<20;i++)bot.Sim200ms(.2f);
   Check(blocked.ticks==0,"wall");
   Grid.HasDoor[h+8]=false;bot.ShiftPriority(1,-5);
   for(int i=0;i<20;i++)bot.Sim200ms(.2f);
   Check(blocked.ticks==0,"disabled");
   bot.ShiftPriority(1,2);
   for(int i=0;i<25;i++)bot.Sim200ms(.2f);
   Check(blocked.ticks==3,"reenabled");
   obj.cell=h+8;Grid.HasDoor[h+4]=true;power.j=6100;
   for(int i=0;i<20;i++)bot.Sim200ms(.2f);
   Check(obj.cell>h+4 && power.Stranded && bot.BlockWork && Notifier.alerts==1 && Notification.focus==obj.transform,"blocked return sleeps and alerts once");
   for(int i=0;i<30;i++)bot.Sim200ms(.2f);
   Check(Notifier.alerts==1 && power.j==6100,"no alert spam or idle drain");
   Grid.HasDoor[h+4]=false;
   for(int i=0;i<40;i++)bot.Sim200ms(.2f);
   Check(obj.cell==h && bot.WantsCharge(post) && !power.Stranded && Notifier.removed==1,"restored route");
   var unchanged=BionicRules.Charge(power.j,1,10,false);
   Check(unchanged==power.j && bot.WantsCharge(post),"no power");
   var other=new GameObject{cell=h}.Add<BionicLeash>();other.Init();
   Check(other.Priority(1)==3 && bot.Priority(1)==2,"individual priorities");
   Check(!bot.AddPoint(0) && !bot.AddPoint(4),"no free points");
   power.j=36000;obj.cell=h+3;cargo.Loaded=true;cargo.Full=false;
   var extra=new GameObject{cell=h+4,sourceTag=GameTags.Garbage};var piece=extra.Add<Pickupable>();piece.pickupable=piece.objectLayerListItem=piece;Grid.Objects[h+4,0]=extra;
   bot.Sim200ms(.2f);Check(!extra.activeInHierarchy,"partial load collects another nearby stack");
   cargo.Full=true;extra.activeInHierarchy=true;
   for(int i=0;i<6;i++)bot.Sim200ms(.2f);
   Check(obj.cell==h && extra.activeInHierarchy && cargo.Loaded,"full load returns before taking work");
   power.j=7199;post.FreeCargo=99;
   Check(bot.WantsCharge(post),"low battery can charge before pilot tick with blocked freight");
   bot.Sim200ms(.2f);
   Check(!power.WaitingForRoom && bot.WantsCharge(post),"below 20% charge before parking");
   power.j=0;Check(bot.WantsCharge(post),"empty battery recovers despite blocked freight");
   post.FreeCargo=100;bot.Sim200ms(.2f);
   Check(!power.WaitingForRoom && bot.WantsCharge(post),"empty battery can recover with exact clearance");
   cargo.Loaded=false;bot.BeginCharge();power.j=35000;post.FreeCargo=0;
   bot.Sim200ms(.2f);Check(!power.WaitingForRoom && bot.WantsCharge(post),"full post never pauses charging");
   post.FreeCargo=1;bot.Sim200ms(.2f);
   Check(!power.WaitingForRoom && bot.WantsCharge(post),"resume interrupted session above 90%");
   post.FreeCargo=BionicRules.DockCapacity;
   cargo.Loaded=false;extra.activeInHierarchy=false;
   obj.cell=h+18;power.j=5000;Grid.HasDoor[h+4]=true;
   bot.Sim200ms(.2f);
   Check(power.Stranded && obj.cell==h+18 && power.j==5000 && Notifier.alerts==2,"range boundary is not the dock");
   for(int i=0;i<35;i++)bot.Sim200ms(.2f);
   Check(Notifier.alerts==2 && Notifier.sounds==2 && power.j==5000,"one outside alert");
   Grid.HasDoor[h+4]=false;
   for(int i=0;i<30 && power.Stranded;i++)bot.Sim200ms(.2f);
   Check(!power.Stranded && Notifier.removed==2 && obj.cell>h+15,"dismiss on route recovery");
   for(int i=0;i<25;i++)bot.Sim200ms(.2f);
   Check(obj.cell==h,"outside return reaches post");
   power.j=36000;
   var ongoing=Dig(h+10);
   for(int i=0;i<20 && ongoing.ticks==0;i++)bot.Sim200ms(.2f);
   Check(ongoing.ticks==1,"started remote job");
   Grid.HasDoor[h+3]=true;float saved=power.j;
   bot.Sim200ms(.2f);
   Check(!ongoing.visible,"stranded unit releases dig bar");
   Check(ongoing.ticks==1 && power.Stranded && bot.BlockWork && Notifier.alerts==3 && power.j==saved,"lost route during work");
   var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
   typeof(BionicLeash).GetMethod("OnCleanUp",flags).Invoke(bot,null);
   typeof(BionicLeash).GetField("retry",flags).SetValue(bot,0f);
   bot.Init();bot.Sim200ms(.2f);
   Check(Notifier.alerts==4 && Notifier.sounds==3 && Notification.focus==obj.transform && power.Stranded,"silent restored alert");
   Grid.HasDoor[h+3]=false;
   for(int i=0;i<40;i++)bot.Sim200ms(.2f);
   Check(ongoing.ticks==3 && !power.Stranded && Notifier.removed==4,"job released and resumed");
   obj.cell=h;power.j=36000;
   var detour=Dig(h+12);
   for(int i=0;i<25 && detour.ticks==0;i++)bot.Sim200ms(.2f);
   Check(detour.ticks==1,"detour job started");
   Grid.Solid[h+3]=true;
   bot.Sim200ms(.2f);
   Check(detour.ticks==2 && !power.Stranded && Notifier.alerts==4,"walkable step bypasses obstruction");
   Grid.Solid[h+3]=false;
   bot.Sim200ms(.2f);
   Check(detour.ticks==3 && !power.Stranded,"route rechecked after step removed");
   for(int tier=1;tier<=3;tier++){
    BionicParts.TestTier=tier;
    var station=new GameObject{cell=h};station.Add<KPrefabID>();var home=station.Add<BionicCharger>();
    var u=NewUnit(h+2);u.Assign(home);
    var charge=u.GetComponent<BionicCharge>();charge.j=3000;
    Grid.Solid[h+1-64]=false;Grid.HasDoor[h+1]=true;
    u.Sim200ms(.2f);
    Check(charge.Stranded && u.gameObject.cell==h+2,"cannot jump through door");
    Grid.HasDoor[h+1]=false;Grid.Solid[h+1+64]=true;
    for(int i=0;i<30;i++)u.Sim200ms(.2f);
    Check(charge.Stranded && u.gameObject.cell==h+2,"no headroom");
    Grid.Solid[h+1+64]=false;
    var map=new BionicPathMap();u.TracePaths(map);
    Check(map.reached.Contains(h) && !map.reached.Contains(h+1),"preview spans gap without midair foothold");
    Grid.Solid[h-64]=false;u.TracePaths(map);
    Check(!map.reached.Contains(h-1),"two tile wide pit blocked");Grid.Solid[h-64]=true;
    for(int i=0;i<30 && charge.Stranded;i++)u.Sim200ms(.2f);
    Check(u.gameObject.cell==h && !charge.Stranded,"one tile gap return");
    Grid.Solid[h+1-64]=true;
    Check(!BionicRange.Step(tier,0,0,3,0,false) && !BionicRange.Step(tier,0,0,2,1,false),"no long or diagonal hop");
    charge.j=36000;
    var crop=new GameObject{cell=h+4,id=LemonRules.Branch}.Add<Harvestable>();
    var seedRoll=crop.gameObject.Add<SeedProducer>();
    var task=new Chore();crop.chore=task;
    Components.Harvestables.Add(crop);
    for(int i=0;i<10;i++)u.Sim200ms(.2f);
    Check(crop.count==0,"immature crop");
    crop.CanBeHarvested=true;task.driver=new object();
    for(int i=0;i<12;i++)u.Sim200ms(.2f);
    Check(crop.count==0 && u.gameObject.cell==h,"no poaching");
    task.driver=null;Grid.Solid[h+1-64]=false;
    for(int i=0;i<18 && u.GetComponent<BionicMotion>().played==null;i++)u.Sim200ms(.2f);
    if(tier==3){
     Check(u.GetComponent<BionicMotion>().played=="harvest_loop","harvest clip on tier three");
     Check(ProgressBar.Value(crop)>0 && ProgressBar.Value(crop)<1,"harvest bar");
     crop.chore=null;u.Sim200ms(.2f);
     Check(ProgressBar.Value(crop)<0,"cancelled harvest removes bar");
     Check(crop.count==0 && !task.cancelled,"cancel harvest during work");
     crop.chore=task;
     u.GetComponent<BionicSlots>().bonus[3]=8;
     for(int n=0;n<6;n++)u.Sim200ms(.2f);
     Check(crop.count==0,"Botany 10 below harvest threshold at six ticks");
     u.Sim200ms(.2f);
     Check(crop.count==1,"Botany 10 completes harvest at seven ticks");
     Check(Math.Abs(crop.chance-.43f)<.00001f && seedRoll.seedDropChances==.1f,"harvest through scheduler uses botany 10 exactly once");
     Check(ProgressBar.Value(crop)<0,"harvest completion removes bar");
    }
    for(int i=0;i<30;i++)u.Sim200ms(.2f);
    Check(crop.count==(tier==3?1:0) && task.cancelled==(tier==3),"harvest once only by farmer");
    Components.Harvestables.Clear();Grid.Solid[h+1-64]=true;u.Assign(null);
   }
   QueuePowerTest(h);DoorTest();
   Check(ProgressBar.shown.Count==0,"no leftover work bars");
   Console.WriteLine("PASS "+checks+" bionic checks (real scheduler, simulated terrain, motion, power and tasks)");
  }
 }
}
