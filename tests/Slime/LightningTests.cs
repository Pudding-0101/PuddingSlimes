// Drive the production charge, rod and ranch code with a small deterministic grid.
using System;
using System.Collections.Generic;
using Pudding.Slimes;
namespace KSerialization {
    public sealed class Serialize:Attribute {}
    public enum MemberSerialization { OptIn }
    public sealed class SerializationConfig:Attribute {public SerializationConfig(MemberSerialization mode){}}
}
public interface ISaveLoadable {}
public interface ISim200ms {void Sim200ms(float dt);}
namespace UnityEngine {
    public static class Random { public static float value=>.5f; }
    public static class Mathf { public static int Clamp(int i,int lo,int hi)=>Math.Min(hi,Math.Max(i,lo)); public static float Max(float x,float y)=>Math.Max(x,y); }
}
public class Obj { public static implicit operator bool(Obj o)=>o!=null; }
public class KMonoBehaviour:Obj {
    public Actor gameObject=new Actor();
    public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
    public bool TryGetComponent<T>(out T value) where T:class=>gameObject.TryGetComponent(out value);
    protected virtual void OnSpawn(){}
    protected virtual void OnCleanUp(){}
    public void Spawn()=>OnSpawn();
    public void Remove()=>OnCleanUp();
    public void Subscribe(int hash,Action<object> cb)=>gameObject.GetComponent<LogicPorts>().notify=cb;
}
public class Actor:Obj {
    public string Name;
    public Actor PrefabID()=>this;
    public static int lookups;
    public int cell=5; public bool activeInHierarchy=true,milk,condo,dead;
    public RanchableMonitor.Instance monitor=new RanchableMonitor.Instance();
    readonly Dictionary<Type,object> parts=new Dictionary<Type,object>();
    public T Put<T>(T part){parts[typeof(T)]=part;return part;}
    public T GetComponent<T>() where T:class=>parts.TryGetValue(typeof(T),out object x)?x as T:null;
    public bool TryGetComponent<T>(out T value) where T:class{lookups++;return (value=GetComponent<T>())!=null;}
    public T GetSMI<T>() where T:class=>monitor as T;
    public bool HasTag(int tag)=>dead;
}
public class RanchableMonitor {
    public class Station { public bool ready; public bool IsRunning()=>true; }
    public class Work { public bool busy; public bool IsRunning()=>busy; }
    public class Instance {
        public Station TargetRanchStation=new Station();
        public Work States=new Work();
        public bool ShouldGoGetRanched()=>TargetRanchStation.ready;
    }
}
public static class GameTags {
    public const int Dead=1,Dying=2;
    public static class Creatures { public const int Fertile=3,WantsToGetCaptured=4; }
}
public class ChoreConsumer {
    public bool capture,egg;
    public bool RunBehaviourPrecondition(int tag)=>tag==GameTags.Creatures.Fertile?egg:capture;
    public bool IsChoreEqualOrAboveCurrentChorePriority<T>()=>true;
}
public class JoyWait {}
public class SlimeJoy { public bool Seek; }
public static class SlimeFacility {
    public static bool ReadyToDrink(Actor a)=>a.milk;
    public static bool ReadyForCondo(Actor a,ChoreConsumer c)=>a.condo;
}
public class Wire:Obj {}
public interface IEnergyConsumer {}
public class Generator:Obj { public float JoulesAvailable;public ushort CircuitID; }
public class PowerTransformer:Generator {}
public static class Components {
    public static Registry Generators=new Registry();
    public sealed class Registry {
        public event Action<Generator> OnAdd,OnRemove;
        public List<Generator> Items=new List<Generator>();
        public void Add(Generator g){Items.Add(g);OnAdd?.Invoke(g);}
        public void Remove(Generator g){Items.Remove(g);OnRemove?.Invoke(g);}
    }
    public static BrainList Brains=new BrainList();
    public sealed class BrainList {
        public List<KMonoBehaviour> Items=new List<KMonoBehaviour>();
        public event Action<KMonoBehaviour> OnAdd,OnRemove;
        public void Add(KMonoBehaviour brain){Items.Add(brain);OnAdd?.Invoke(brain);}
        public void Remove(KMonoBehaviour brain){if(Items.Remove(brain))OnRemove?.Invoke(brain);}
    }
}
public class CircuitManager {
    public enum ConnectionStatus { Powered,Off }
    public bool live=true,standby;
    public readonly HashSet<IEnergyConsumer> loads=new HashSet<IEnergyConsumer>();
    public List<object> GetBatteriesOnCircuit(ushort id)=>null;
    public void Connect(IEnergyConsumer p){if(!loads.Add(p))throw new Exception("duplicate load");}
    public void Disconnect(IEnergyConsumer p,bool reset){if(!loads.Remove(p))throw new Exception("missing load");}
    public ushort GetCircuitID(int cell)=>(ushort)(cell==7?2:1);
    public float GetJoulesAvailableOnCircuit(ushort id)=>live || id==2?100:0;
    public float GetWattsGeneratedByCircuit(ushort id)=>0;
    public Generator[] GetGeneratorsOnCircuit(ushort id)=>null;
    public bool HasGenerators(ushort id)=>standby;
}
public class Game { public static Game Instance=new Game();public CircuitManager circuitManager=new CircuitManager(); }
public class GameClock {
    public static GameClock Instance=new GameClock();
    public bool night;public int cycle;
    public bool IsNighttime()=>night;
    public int GetCycle()=>cycle;
}
public enum ObjectLayer {Building,Wire,WireConnectors}
public static class Grid {
    public enum SceneLayer {NoLayer,Ore,Creatures}
    public const int InvalidCell=-1;
    public static Actor[,] Objects=new Actor[32,3];
    public static int[] WorldIdx=new int[32];
    public static int PosToCell(Actor a)=>a.cell;
    public static bool IsValidCell(int x)=>x>=0 && x<32;
    public static bool IsWorldValidCell(int x)=>IsValidCell(x);
    public static HashSet<int> walls=new HashSet<int>();
    public static bool field;
    public static bool IsSolidCell(int x)=>field?walls.Contains(x):x>=16;
    public static int CellBelow(int x)=>x+16;
    public struct Coord {public int x,y;}
    public static Coord CellToXY(int x)=>field?new Coord{x=x%5,y=x/5}:new Coord{x=x,y=0};
    public static int XYToCell(int x,int y)=>x+y*5;
    public static bool FastTestLineOfSightSolid(int a,int b,int x,int y)=>field || (x!=9 && x!=10);
}
public abstract class PathFinderQuery { public abstract bool IsMatch(int cell,int parent,int cost); }
public class NavGrid {public Action<List<int>> OnNavGridUpdateComplete;}
public enum NavType {Floor,Hover}
public class Navigator {
    public NavGrid NavGrid=new NavGrid();
    public int queries,flags=0;
    public NavType CurrentNavType;
    public bool CanReach(int cell)=>Array.IndexOf(reachable,cell)>=0;
    public int[] reachable={5,6,8,14};
    public void RunQuery(PathFinderQuery q){queries++;int cost=0;foreach(int x in reachable)if(q.IsMatch(x,0,cost++))break;}
}
public class BigButton:Obj {
    public static int Count=1;public int Cell=5,contacts; public bool Ready=true,jumping,accept=true;
    public void BeginJump()=>jumping=true;
    public void EndJump()=>jumping=false;
    public bool Press(){if(!accept)return false;contacts++;return true;}
}
// Exercise the actual rod component with a controllable automation network and meter.
public class Operational:Obj {public bool IsOperational=true;}
public enum GameHashes {LogicEvent}
public class LogicValueChanged {public HashedString portID;public int newValue;}
public class LogicPorts:Obj {
    public Action<object> notify;
    public bool connected=true;
    public int value;
    public int output=-1,sends;
    public void SendSignal(HashedString port,int v){
        if(!(port==LightningRod.FullSignal) || port==LightningRod.Signal)throw new Exception("wrong rod output");
        output=v;sends++;
        notify?.Invoke(new LogicValueChanged{portID=port,newValue=v});
    }
    public bool IsPortConnected(HashedString port)=>connected;
    public int GetInputValue(HashedString port)=>value;
    public void Set(int v){value=v;notify(new LogicValueChanged{portID=LightningRod.Signal,newValue=v});}
}
public class KBatchedAnimController:Anim {
    public bool HasAnimation(string name)=>true;
    public float percent;
    public void SetPositionPercent(float p)=>percent=p;
    public KBatchedAnimController display;
}
public class Meter { public enum Offset {Infront} }
public class MeterController {
    public KBatchedAnimController meterController=new KBatchedAnimController();
    public MeterController(KBatchedAnimController art,string target,string clip,Meter.Offset offset,Grid.SceneLayer layer)
        {art.display=meterController;}
}
public static class LightningEffects {
    public static int adults,babies;
    public static void Connect(int cell,Actor target,bool baby){if(baby)babies++;else adults++;}
}
public class HashedString {public HashedString(string id){}}
public enum NotificationType { Neutral }
public class StatusItem {
    public Func<string,object,string> resolveStringCallback,resolveTooltipCallback;
    public enum IconType {Custom,Info}
    public StatusItem(string id,string title,string tip,string sprite,IconType icon,NotificationType note,bool b,HashedString h,bool showWorldIcon){}
}
public class KSelectable {
    public void AddStatusItem(StatusItem s,object source){}
    public Guid ToggleStatusItem(StatusItem s,Guid g,bool yes)=>yes?Guid.NewGuid():Guid.Empty;
}
public static class Assets {
    public static Dictionary<string,object> Sprites=new Dictionary<string,object>();
    public static object GetAnim(string name)=>null;
}
public static class Def { public static object GetUISpriteFromMultiObjectAnim(object art,string name)=>null; }
public class KAnim {public enum PlayMode {Once,Loop}}
public class Anim:Obj {
    public Grid.SceneLayer sceneLayer=Grid.SceneLayer.Creatures;
    public void SetSceneLayer(Grid.SceneLayer layer)=>sceneLayer=layer;
    public class Clip {public string name="idle_loop";}
    public Clip CurrentAnim=new Clip();public bool FlipX;
    public void Play(string name,KAnim.PlayMode mode=KAnim.PlayMode.Once)=>CurrentAnim.name=name;
    public void Queue(string name,KAnim.PlayMode mode){}
}
public class Cal {public float value=2500000;public void ApplyDelta(float cal)=>value+=cal;}
namespace Pudding.Slimes {
    public sealed partial class SlimeLife:KMonoBehaviour {
        Species species;
        bool drinkingMilk=false;
        bool baby,Held,Splitting=false,paid=false,deathStarted=false;
        Anim anim=new Anim();
        Cal energy=new Cal();
        ChoreConsumer chores;
        SlimeJoy joy;
        LightningPort wire;
        static int checks;
        static void Check(bool ok,string label){checks++;if(!ok)throw new Exception(label);}
        SlimeLife(string key="Lightning",int cell=5,int presses=0){
            species=Species.Lookup("Pudding"+key+"Slime");
            staticPresses=presses;
            gameObject.cell=cell;gameObject.Put(this);gameObject.Put(new Navigator());
            gameObject.Put(new KSelectable());chores=gameObject.Put(new ChoreConsumer());
            wire=gameObject.Put(new LightningPort());joy=gameObject.Put(new SlimeJoy());
            if(IsElectric)TickLightning(.2f);
            gameObject.Name=species.Id;Components.Brains.Add(this);
        }
        void Start(bool charging=false){
            TickLightning(4);
            Check(PlanPower(charging)&&ReservePower(charging),"expected a reservation");
            gameObject.cell=Goal;Check(StartPower(),"arrival");
        }
        static LightningRod Place(int cell,int level=0,int signal=0){
            var go=Grid.Objects[cell,0]=new Actor{cell=cell};
            go.Put(new KSelectable());
            go.Put(new Operational());
            go.Put(new KBatchedAnimController());
            go.Put(new LogicPorts{value=signal});
            var r=go.Put(new LightningRod{gameObject=go});
            typeof(LightningRod).GetField("stored",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(r,level);
            r.Spawn();
            r.Sim200ms(.2f);
            return r;
        }
        static void Main(){
            Grid.field=true;
            Check(StaticCharge.Reaches(0,4) && !StaticCharge.Reaches(0,9) && !StaticCharge.Reaches(0,24),"circle boundary");
            Check(!StaticCharge.Reaches(-1,1) && !StaticCharge.Reaches(1,32),"invalid preview cells");
            foreach(int origin in new[]{0,2,10,12}){
                int dx=origin%5==0?1:-1,dy=origin/5==0?5:-5;
                int diagonal=origin+dx+dy;
                Grid.walls.Add(origin+dx);
                Check(StaticCharge.Reaches(origin,diagonal),"one open side");
                Grid.walls.Add(origin+dy);
                Check(!StaticCharge.Reaches(origin,diagonal) && !StaticCharge.Reaches(diagonal,origin),"sealed corner");
                Check(!StaticCharge.Reaches(origin,origin+dx),"solid destination");
                Grid.walls.Clear();
            }
            Grid.field=false;
            var clock=GameClock.Instance;
            var pad=(Grid.Objects[5,0]=new Actor()).Put(new BigButton());
            (Grid.Objects[6,1]=new Actor()).Put(new Wire());
            var rod=Place(8);
            var far=Place(14);
            var op=rod.GetComponent<Operational>();
            var otherOp=far.GetComponent<Operational>();
            var input=rod.GetComponent<LogicPorts>();
            var display=rod.GetComponent<KBatchedAnimController>();
            var a=new SlimeLife();var o=a.gameObject;var mon=o.monitor;
            foreach(Action<bool> task in new Action<bool>[] {
                v=>mon.TargetRanchStation.ready=v,v=>mon.States.busy=v,v=>a.chores.capture=v,
                v=>a.chores.egg=v,v=>o.milk=v,v=>o.condo=v,v=>a.joy.Seek=v }){
                a.TickLightning(4);Check(a.PlanPower(false),"before reservation");
                task(true);Check(!a.ReservePower(false),"yield before moving");
                Check(a.YieldHug==!a.joy.Seek && a.BlocksHug==!a.joy.Seek,"a reaction cannot bypass earlier chores");
                task(false);
                a.Start();Check(a.BlocksHug && pad.jumping,"button in use");
                Check(a.anim.sceneLayer==Grid.SceneLayer.Ore,"jump behind passing creatures");
                for(int i=0;i<3;i++)Check(a.RunPower(.2f),"before first contact");
                task(true);Check(!a.RunPower(.2f) && pad.contacts==0,"yield on contact");a.StopPower();
                Check(a.anim.sceneLayer==Grid.SceneLayer.Creatures,"interrupted jump restores layer");
                a.TickLightning(4);Check(!a.PlanPower(false) && !pad.jumping && a.Goal==-1,"yield until cleared");
                task(false);
            }
            a.Start();pad.accept=false;Check(!a.RunPower(.8f) && a.staticPresses==0,"failed press");a.StopPower();pad.accept=true;
            a.Start();int tick=0;while(a.RunPower(.2f))Check(++tick<1000,"must stop at 100 presses");
            a.StopPower();
            Check(a.anim.sceneLayer==Grid.SceneLayer.Creatures,"completed jump restores layer");
            Check(pad.contacts==100 && a.staticPresses==100 && !a.CanPressButton && tick>=992 && tick<=995,"exactly 100 real contacts");
            op.IsOperational=otherOp.IsOperational=false;a.TickLightning(4);
            Check(!a.PlanPower(false)&&a.staticStatus!=Guid.Empty,"no rod means sulking");
            a.drinkingMilk=true;a.anim.Play("idle_loop");a.TickLightning(.2f);
            Check(a.anim.CurrentAnim.name=="idle_loop","do not overwrite queued milk animation");
            a.drinkingMilk=false;a.TickLightning(.2f);
            Check(a.anim.CurrentAnim.name=="grumpy_loop","restore sulking after milk");
            clock.night=true;a.energy.value=104800;
            Check(a.YieldHug && a.BlocksHug,"a live wire takes priority over waiting for a hug");
            a.chores.egg=o.milk=o.condo=a.joy.Seek=true;
            a.Start(true);Check(a.Goal==6 && a.wire.WattsUsed==480 && a.staticPresses==100,"night power first");
            var grid=Game.Instance.circuitManager;
            Check(grid.loads.Count==1 && grid.loads.Contains(a.wire) && a.wire.PowerCell==6 &&
                a.wire.WattsNeededWhenActive==480,"one native 480 W load at sleep cell");
            for(int i=0;i<249;i++)a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Powered);
            Check(a.wire.WattsUsed==240,"partial last tick");a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Powered);
            Check(!a.RunPower(.2f) && a.energy.value==2500000,"full yields");a.StopPower();
            Check(grid.loads.Count==0 && a.wire.WattsNeededWhenActive==0 && a.wire.WattsUsed==0,"full disconnect clears both loads");
            Check(!a.wire.IsConnected && !a.PlanPower(false),"no power or passive sleep over milk");
            a.chores.egg=o.milk=o.condo=a.joy.Seek=false;
            Check(a.PlanPower(false),"rest when full");a.energy.value=1250000;
            Game.Instance.circuitManager.live=false;a.TickLightning(4);
            Check(!a.PlanPower(true) && a.PlanPower(false),"no wire fallback");
            Check(!a.YieldHug && !a.BlocksHug,"no live wire permits a hug");
            o.condo=true;Check(!a.CanRestHere,"rest yields to condo");o.condo=false;
            grid.standby=true;
            var transformer=new PowerTransformer{CircuitID=1,JoulesAvailable=1};
            Components.Generators.Add(transformer);
            Check(OutputTransformers.Live(grid,1),"existing output transformer");
            transformer.JoulesAvailable=0;
            Check(!OutputTransformers.Live(grid,1),"depleted transformer");
            transformer.CircuitID=2;transformer.JoulesAvailable=12;
            Check(!OutputTransformers.Live(grid,1) && OutputTransformers.Live(grid,2),"transformer rewired");
            Components.Generators.Remove(transformer);
            Check(!OutputTransformers.Live(grid,2),"removed transformer");
            Components.Generators.Add(transformer);
            Check(OutputTransformers.Live(grid,2),"new transformer");
            Components.Generators.Remove(transformer);
            a.Start(true);
            a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Off);
            a.anim.Play("sleep_loop");
            Check(a.RunPower(2.2f) && grid.loads.Count==1 && !a.wire.IsPowered &&
                a.wire.WattsNeededWhenActive==480 && a.energy.value==1250000,"idle source sees demand without granting energy");
            var dockNav=a.GetComponent<Navigator>();
            int scans=dockNav.queries;
            for(int probe=0;probe<12;probe++)Check(a.RunPower(2f),"idle charger retained");
            Console.WriteLine("Stationary power path queries in 12 retries: "+(dockNav.queries-scans));
            Check(dockNav.queries-scans==3,"reuse failed power routes with periodic refresh");
            var routes=dockNav.reachable;
            dockNav.reachable=new[]{6,7};
            dockNav.NavGrid.OnNavGridUpdateComplete?.Invoke(new List<int>{7});
            Check(a.RunPower(2f) && dockNav.queries==scans+4,"changed navigation forces fresh route");
            (Grid.Objects[7,1]=new Actor()).Put(new Wire());
            Grid.Objects[7,0]=new Actor();
            Check(a.RunPower(2f) && dockNav.queries==scans+4,"covered live wire rejected during replay");
            Grid.Objects[7,0]=null;
            Check(!a.RunPower(2f) && dockNav.queries==scans+4 && a.candidate==7,"new live wire visible on original retry");
            Grid.Objects[7,1]=null;
            dockNav.reachable=routes;
            dockNav.NavGrid.OnNavGridUpdateComplete?.Invoke(new List<int>{7});
            grid.live=true;
            a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Powered);
            Check(a.energy.value==1259600 && grid.loads.Count==1,"same load resumes after power returns");
            Check(a.RunPower(.2f) && a.anim.CurrentAnim.name=="power_sleep_loop","draw shows intake");
            a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Off);
            Check(a.RunPower(.2f) && a.anim.CurrentAnim.name=="sleep_loop","no sparks on idle wire");
            a.Splitting=true;
            Check(!a.RunPower(.2f) && a.wire.WattsUsed==0 && !a.CanPressButton,"split stops the live wire and button");
            a.StopPower();a.StopPower();
            Check(!a.PlanPower(true) && !a.PlanPower(false) && !a.CanRestHere,"no task may displace the split");
            a.Splitting=false;
            Check(grid.loads.Count==0 && a.wire.PowerCell==Grid.InvalidCell,"idempotent disconnect");
            grid.live=false;
            var nav=a.GetComponent<Navigator>();
            var oldReach=nav.reachable;
            nav.reachable=new[]{6,7};nav.NavGrid.OnNavGridUpdateComplete?.Invoke(new List<int>{7});
            (Grid.Objects[7,1]=new Actor()).Put(new Wire());
            a.Start(true);
            Check(a.Goal==7 && grid.loads.Count==1,"live circuit preferred over closer standby circuit");
            Grid.Objects[7,1]=null;
            Check(!a.RunPower(.2f) && a.wire.WattsUsed==0,"wire removed under docked slime");
            a.StopPower();
            Check(grid.loads.Count==0,"removed wire releases registered load");
            nav.reachable=oldReach;grid.live=true;
            foreach(var layer in new[]{ObjectLayer.Building,ObjectLayer.WireConnectors}){
                Grid.Objects[6,(int)layer]=new Actor();
                a.TickLightning(4);
                Check(!a.PlanPower(true),"occupied live wire rejected "+layer);
                grid.live=false;a.TickLightning(4);
                Check(!a.PlanPower(true),"occupied standby wire rejected "+layer);
                Grid.Objects[6,(int)layer]=null;grid.live=true;
                a.Start(true);
                float before=a.energy.value;
                Grid.Objects[6,(int)layer]=new Actor();
                a.wire.SetConnectionStatus(CircuitManager.ConnectionStatus.Powered);
                Check(a.wire.WattsUsed==0 && a.wire.WattsNeededWhenActive==0 && !a.wire.HasSocket &&
                    a.energy.value==before && !a.RunPower(.2f),"block before next debit "+layer);
                a.StopPower();Check(grid.loads.Count==0,"occupied socket removed "+layer);
                Grid.Objects[6,(int)layer]=null;
            }
            grid.standby=false;
            a.energy.value=2500000;clock.night=false;clock.cycle++;
            op.IsOperational=otherOp.IsOperational=true;a.Start();
            Check(a.Goal==8 && a.staticPresses==100 && display.CurrentAnim.name=="charge" && !a.grumpy,"nearest rod, persistent charge");
            var b=new SlimeLife(presses:100);b.Start();Check(b.Goal==14,"second critter respects reservation");b.StopPower();
            for(int i=0;i<9;i++)Check(a.RunPower(.2f),"two-second windup");
            mon.TargetRanchStation.ready=true;Check(!a.RunPower(.2f),"grooming on release tick");a.StopPower();
            Check(display.CurrentAnim.name=="on" && rod.Stored==0 && rod.LastConverted==-1 && a.staticPresses==100,"no premature discharge");
            mon.TargetRanchStation.ready=false;a.Start();op.IsOperational=false;
            Check(!a.RunPower(.2f),"disabled rod");a.StopPower();op.IsOperational=true;
            var nearby=new SlimeLife("Pop",8);
            var babyPop=new SlimeLife("Pop",12){baby=true};babyPop.gameObject.Name=babyPop.species.Baby;
            var outside=new SlimeLife("Pop",13);
            var wall=new SlimeLife("Pop",9);
            var door=new SlimeLife("Pop",10);
            var other=new SlimeLife("Pop",7);Grid.WorldIdx[7]=1;
            var bag=new SlimeLife("Pop",11){Held=true};
            var unrelated=new SlimeLife("Blue",8);
            input.Set(1);
            Check(rod.LastConverted==-1 && rod.Stored==0,"empty pulse discarded");
            a.Start();Check(a.RunPower(1.99f) && !a.RunPower(.02f),"single handoff at two seconds");a.StopPower();
            Check(!nearby.PopCharged && !babyPop.PopCharged && rod.Stored==1 && rod.LastConverted==-1 &&
                !rod.TryStore() && a.staticPresses==0 && a.energy.value==2500000,"transfer without releasing or duplicating");
            a.TickLightning(4);Check(a.staticStatus==Guid.Empty && a.CanPressButton && a.PlanPower(false),"resume before trigger");
            input.Set(1);rod.Sim200ms(.2f);
            Check(rod.Stored==1 && LightningEffects.adults+LightningEffects.babies==0,"held high while charging");
            for(int n=2;n<=10;n++){
                a.staticPresses=100;a.Start();
                Check(a.Goal==8 && !a.RunPower(2f) && a.staticPresses==0,"store another charge");a.StopPower();
                Check(input.output==(n==10?1:0) && input.sends==(n==10?2:1),"green only on full, no redundant signals");
                Check(rod.Stored==n && (int)(display.display.percent*11)==n && rod.LastConverted==-1,"gauge tracks deposits");
            }
            Check(!rod.Ready && LightningRod.Count==1 && rod.Stored==10,"full stops accepting");
            a.staticPresses=100;a.Start();Check(a.Goal==14,"skip full rod");a.StopPower();
            otherOp.IsOperational=false;a.TickLightning(4);
            Check(!a.PlanPower(false) && a.staticPresses==100,"no storage space preserves energy");
            input.Set(0);
            input.notify(new LogicValueChanged{portID=new HashedString("other"),newValue=1});
            Check(rod.Stored==10 && LightningEffects.adults+LightningEffects.babies==0,"wrong port ignored");
            var late=new SlimeLife("Pop",13);
            late.gameObject.cell=8; int calls=ChargeableCell.Calls;
            input.Set(1);
            Check(nearby.PopCharged && babyPop.PopCharged && late.PopCharged && !outside.PopCharged && !wall.PopCharged &&
                !door.PopCharged && !other.PopCharged && !bag.PopCharged && !unrelated.PopCharged && !a.PopCharged,"scope at signal time");
            Check(input.output==0 && input.sends==3,"full output returns red on discharge");
            Check(rod.LastConverted==3 && rod.Stored==9 && rod.Ready && LightningRod.Count==2,"one charge powers every hit");
            Check(LightningEffects.babies==1 && LightningEffects.adults==2,"one arc per new conversion");
            for(int tick2=0;tick2<50;tick2++){input.Set(1);rod.Sim200ms(.2f);}
            Check(ChargeableCell.Calls==calls+1 && rod.Stored==9 && rod.LastConverted==3,"held green does not discharge repeatedly");
            input.Set(0);input.Set(1);input.Set(0);
            Check(ChargeableCell.Calls==calls+2 && rod.Stored==8 && rod.LastConverted==0 && LightningEffects.adults+LightningEffects.babies==3,"short pulse and zero new targets");
            op.IsOperational=false;input.Set(1);op.IsOperational=true;rod.Sim200ms(.2f);
            Check(rod.Stored==8,"disabled rod discards request");
            input.connected=false;rod.Sim200ms(.2f);
            Check(rod.Stored==8,"wire removal");
            input.connected=true;input.Set(0);
            a.Start();Check(a.RunPower(1f),"another handoff starts");
            input.Set(1);
            Check(rod.Stored==7 && !a.RunPower(1f) && rod.Stored==8 && a.staticPresses==0,"signal during handoff uses existing charge only");
            a.StopPower();
            for(int left=7;left>=0;left--){
                input.Set(0);input.Set(1);
                Check(rod.Stored==left && (int)(display.display.percent*11)==left,"drain and meter");
            }
            input.Set(0);input.Set(1);
            Check(rod.Stored==0 && LightningEffects.adults==2 && LightningEffects.babies==1,"never negative or repeated effects");
            rod.Remove();far.Remove();Check(LightningRod.Count==0,"rod cleanup");
            for(int initial=0;initial<=10;initial++){
                var restored=Place(8,initial,1);
                var line=restored.GetComponent<LogicPorts>();
                Check(line.output==(initial==10?1:0) && line.sends==1,"restore output before first input edge");
                line.Set(1);restored.Sim200ms(.2f);
                Check(restored.Stored==initial && restored.LastConverted==-1,"load on green does not discharge");
                line.Set(0);line.Set(1);
                Check(line.output==0,"red after first discharge");
                Check(restored.Stored==Math.Max(0,initial-1),"new rising edge after load");
                restored.Remove();
                Check(LightningRod.Count==0,"balanced full and empty cleanup");
            }
            for(int i=0;i<500;i++)Components.Brains.Add(new KMonoBehaviour());
            var fresh=new SlimeLife("Pop",13);fresh.gameObject.cell=8;
            var removed=new SlimeLife("Pop",8);Components.Brains.Remove(removed);
            var inactive=new SlimeLife("Pop",8);inactive.gameObject.activeInHierarchy=false;
            var deadPop=new SlimeLife("Pop",8);deadPop.gameObject.dead=true;
            var charged=new SlimeLife("ChargedPop",8);
            Actor.lookups=0;
            Check(ChargeNearbyPops(8)==1 && fresh.PopCharged && !removed.PopCharged,"new and removed after first discharge");
            Check(ChargeNearbyPops(8)==0,"no repeated conversion");
            Console.WriteLine("Two discharges with 500 unrelated brains: "+Actor.lookups+" component lookups");
            Check(Actor.lookups==0,"no repeated component discovery");
            inactive.gameObject.activeInHierarchy=true;
            Check(ChargeNearbyPops(8)==1 && inactive.PopCharged && !deadPop.PopCharged && !charged.popCharged,"recheck activity, death and species");
            Console.WriteLine("PASS "+checks+" lightning checks: ranch, egg, capture, milk, condo, hug, night priority, wire debit, 100 presses, rod storage 0-10, interruptions, automation, walls and worlds.");
        }
    }
}

namespace Pudding.Slimes { static class ChargeableCell { internal static int Calls; internal static void ChargeNearest(int center){Calls++;} } }
