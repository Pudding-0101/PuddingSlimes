// Headless test doubles only. Do not include this file in the mod assembly.
using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Pudding.Slimes.Chemistry;
using UnityEngine;

namespace UnityEngine
{
    public static class Debug{public static void LogWarning(string message)=>Console.WriteLine(message);}
    public class SerializeField:Attribute{}
    public class GameObject
    {
        public bool HasTag(SimHashes tag)=>GetComponent<PrimaryElement>().ElementID==tag;
        public readonly List<KMonoBehaviour> components=new List<KMonoBehaviour>();
        public T AddComponent<T>() where T:KMonoBehaviour,new(){var c=new T{gameObject=this};components.Add(c);return c;}
        public T AddOrGet<T>() where T:KMonoBehaviour,new()=>GetComponent<T>()??AddComponent<T>();
        public T GetComponent<T>()where T:class=>components.OfType<T>().FirstOrDefault();
    }
}
public class KMonoBehaviour
{
    public GameObject gameObject;
    public T GetComponent<T>() where T:class =>gameObject.GetComponent<T>();
    public T[] GetComponents<T>()=>gameObject.components.OfType<T>().ToArray();
    protected virtual void OnSpawn(){}
    protected virtual void OnCleanUp(){}
    public void Spawn()=>OnSpawn();
    public void Clean()=>OnCleanUp();
}
public enum GameHashes{OnStorageChange}
public enum SimHashes{Vacuum,Water,Oil,Concentrate,Feed,Rich,Waste,DirtyWater}
static class TagExt {public static SimHashes CreateTag(this SimHashes id)=>id;}
public class Db{
    public static Db Get()=>new Db();
    public Db ChoreTypes=>this;
    public Db MachineFetch=>this;
    public int IdHash=>1;
}
public class KBatchedAnimController:KMonoBehaviour{
    public class Anim{public string name;}
    public Anim CurrentAnim;
    public float cursor;
    public void Play(string n,KAnim.PlayMode m,float s){CurrentAnim=new Anim{name=n};}
    public float GetPlaySpeed()=>0;
    public void SetPositionPercent(float f){cursor=f;}
}
public static class KAnim{public enum PlayMode{Once}}
public static class Util{public static void KDestroyGameObject(GameObject go){}}
public class PrimaryElement:KMonoBehaviour
{
    public float Mass,Temperature,highTemp=373.15f,specificHeatCapacity=4;
    public byte DiseaseIdx;
    public int DiseaseCount;
    public SimHashes ElementID;
    public PrimaryElement Element=>this;
    public bool IsLiquid=>true;
    public bool IsSolid=>false;
    public bool IsGas=>false;
    public float MassPerUnit=>1;
    public void ModifyDiseaseCount(int delta,string source){DiseaseCount+=delta;}
}
public static class ElementLoader{
    public static PrimaryElement FindElementByHash(SimHashes e)=>e==SimHashes.Vacuum?null:new PrimaryElement{ElementID=e};
}
namespace Klei {
    public static class SimUtil {
        public struct DiseaseInfo {public byte idx;public int count; public static DiseaseInfo Invalid=>default;}
        public static DiseaseInfo CalculateFinalDiseaseInfo(DiseaseInfo left,DiseaseInfo right)
            =>new DiseaseInfo{idx=right.idx,count=left.count+right.count};
    }
}
public class Storage:KMonoBehaviour
{
    public float capacityKg,dropped;
    public float GetMassAvailable(SimHashes id)=>items.Where(x=>x.HasTag(id)).Sum(o=>o.GetComponent<PrimaryElement>().Mass);
    public void ConsumeAndGetDisease(SimHashes tag,float kg,out float taken,out Klei.SimUtil.DiseaseInfo result,out float k){
        var e=items[0].GetComponent<PrimaryElement>();taken=Math.Min(kg,e.Mass);k=e.Temperature;
        result=new Klei.SimUtil.DiseaseInfo{idx=e.DiseaseIdx,count=(int)(taken/e.Mass*e.DiseaseCount)};
        e.Mass-=taken;e.DiseaseCount-=result.count;if(e.Mass==0)items.Clear();
    }
    public PrimaryElement AddElement(SimHashes id,float kg,float k,byte idx,int germs,bool keep,bool mix)
    {
        var stored=AddLiquid(id,kg,k,idx,germs,keep,mix);
        return id==SimHashes.Concentrate?null:stored;
    }
    public bool showInUI;
    public const int StandardSealedStorage=3,StandardInsulatedStorage=7;
    public int StoredFlags{get;private set;}
    public readonly List<GameObject> items=new List<GameObject>();
    public void SetDefaultStoredItemModifiers(int flags){StoredFlags=flags;}
    public float ExactMassStored()=>items.Sum(o=>o.GetComponent<PrimaryElement>().Mass);
    public void Trigger(int code,object value){}
    public void DropAll(bool vent_gas,bool dump_liquid,bool do_disease_transfer=true){
        if(dump_liquid)throw new Exception("liquid must stay bottled");
        dropped+=ExactMassStored();items.Clear();
    }
    public void Remove(GameObject o,bool do_disease_transfer){items.Remove(o);}
    public PrimaryElement AddLiquid(SimHashes id,float kg,float k,byte idx=0,int germs=0,bool keep=false,bool mix=false){
        if(items.Count==0){var o=new GameObject();o.AddComponent<PrimaryElement>();items.Add(o);}
        var e=items[0].GetComponent<PrimaryElement>();e.ElementID=id;e.Mass+=kg;e.Temperature=k;
        e.DiseaseIdx=idx;e.DiseaseCount+=germs;return e;
    }
    public bool Transfer(GameObject o,Storage dest,bool block,bool hide){
        if(!items.Remove(o))return false;dest.items.Add(o);return true;
    }
}
public class ManualDeliveryKG:KMonoBehaviour{
    public SimHashes RequestedItemTag;
    public float capacity,MinimumMass,refillMass;
    public bool FillToCapacity,paused;
    public int choreTypeIDHash;
    public Storage DebugStorage;
    public void SetStorage(Storage s){DebugStorage=s;}
    public void Pause(bool p,string why){paused=p;}
    public void UpdateDeliveryState(){}
}
public enum ConduitType{None,Liquid}
public enum Endpoint{Sink,Source}
public enum ConduitFlowPriority{Default,Dispense}
public struct CellOffset{
    public int x,y;
    public CellOffset(int x,int y){this.x=x;this.y=y;}
}
public class BuildingCellVisualizer:KMonoBehaviour{}
public class ConduitPortInfo{
    public CellOffset offset;
    public ConduitPortInfo(ConduitType c,CellOffset o){offset=o;}
}
public class ConduitSecondaryInput:KMonoBehaviour{public ConduitPortInfo portInfo;}
public class ConduitSecondaryOutput:KMonoBehaviour{public ConduitPortInfo portInfo;}
public class Building:KMonoBehaviour{
    public bool flip;
    public GameObject BuildingComplete;
    public Building Def=>this;
    public ConduitType InputConduitType,OutputConduitType;
    public int NaturalBuildingCell()=>100;
    public CellOffset GetRotatedOffset(CellOffset o)=>flip?new CellOffset(-o.x,o.y):o;
}
public static class Grid{
    public static int OffsetCell(int cell,CellOffset offset)=>cell+offset.x+10*offset.y;
    public static bool IsValidCell(int i)=>i>=0;
}
public class FlowUtilityNetwork{
    public class NetworkItem{
        public readonly Endpoint kind;
        public NetworkItem(ConduitType t,Endpoint e,int cell,GameObject go){kind=e;}
    }
    public Dictionary<int,NetworkItem> ports=new Dictionary<int,NetworkItem>();
    public void AddToNetworks(int cell,NetworkItem port,bool endpoint)=>ports.Add(cell,port);
    public void RemoveFromNetworks(int cell,NetworkItem port,bool endpoint){if(ports[cell]==port)ports.Remove(cell);}
}
public class Game{
    public static Game Instance=new Game();
    public FlowUtilityNetwork liquidConduitSystem=new FlowUtilityNetwork();
    public ConduitFlow liquidConduitFlow=new ConduitFlow();
}
public class ConduitFlow{
    public List<Action<float>> actions=new List<Action<float>>();
    public void AddConduitUpdater(Action<float> a,ConduitFlowPriority order=ConduitFlowPriority.Default)=>actions.Add(a);
    public void RemoveConduitUpdater(Action<float> a)=>actions.Remove(a);
    public void Tick(){foreach(var a in actions)a(1);}
    public struct Packet{public SimHashes element; public float mass,temperature; public int diseaseCount; public byte diseaseIdx;}
    public Dictionary<int,Packet> packets=new Dictionary<int,Packet>();
    public Packet GetContents(int c)=>packets.TryGetValue(c,out var p)?p:default;
    public Packet RemoveElement(int c,float kg){
        var p=GetContents(c);var r=p;r.mass=Math.Min(kg,p.mass);
        r.diseaseCount=(int)(r.mass/p.mass*p.diseaseCount);
        p.mass-=r.mass;p.diseaseCount-=r.diseaseCount;packets[c]=p;return r;
    }
    public float AddElement(int c,SimHashes id,float kg,float k,byte idx=0,int germs=0){
        var p=GetContents(c);
        if(p.mass>0 && p.element!=id)return 0;
        float sent=Math.Min(10-p.mass,kg);
        p.mass+=sent;p.temperature=k;p.element=id;p.diseaseCount+=(int)(germs*(sent/kg));packets[c]=p;return sent;
    }
}

static class PortChecks
{
    static int n;
    static void TestEssencePorts(){
        var net=Game.Instance.liquidConduitSystem;
        var flow=Game.Instance.liquidConduitFlow;
        var recipe=new EssenceRecipe(3,Solvents.PlantOil,SimHashes.Feed,SimHashes.Oil,
            SimHashes.Rich,SimHashes.Waste);
        var g=new GameObject();g.AddComponent<Building>();
        var p=recipe.Extractor(g,10);
        Check(p.ControlLines.All(l=>l.tank.StoredFlags==Storage.StandardSealedStorage),"extractor remains sealed only");
        Check(!p.CanConfigure,"do not edit a prefab");
        p.Spawn();
        Check(p.CanConfigure && p.ControlLines.Count==4 && p.ControlLines.All(l=>!l.pipeOnly),"four configurable extractor lines");
        for(int bits=0;bits<16;bits++){
            foreach(var l in p.ControlLines)p.Select(l.slot,(bits&(1<<l.slot))!=0?Route.Pipe:Route.Bottle);
            Check(p.ControlLines.All(l=>(p.Mode(l.slot)==Route.Pipe)==((bits&(1<<l.slot))!=0)),"independent route mask "+bits);
        }
        foreach(var l in p.ControlLines)p.Select(l.slot,Route.Bottle);
        Check(p.OutputAtCell(g.GetComponent<Building>(),99).outletNumber==1 &&
              p.OutputAtCell(g.GetComponent<Building>(),101).outletNumber==2,"extract numbers ignore inputs");
        Check(p.OutputAtCell(g.GetComponent<Building>(),119)==null &&
              p.OutputAtCell(g.GetComponent<Building>(),121)==null,"no extractor inlet hover");
        Check(p.OutletAt(new CellOffset(-1,0))==LiquidOutlet.Extract &&
            p.OutletAt(new CellOffset(1,0))==LiquidOutlet.Raffinate,"extractor outlet roles");
        Check(p.OutletAt(new CellOffset(-1,2))==LiquidOutlet.None &&
            p.OutletAt(new CellOffset(1,2))==LiquidOutlet.None,"extractor inlets stay native");
        Check(net.ports.Count==4 && net.ports.Values.Count(v=>v.kind==Endpoint.Source)==2,"two in two out");
        Check(p.Cell(0)==119 && p.Cell(1)==121 && p.Cell(2)==99 && p.Cell(3)==101,"extractor slots");
        for(int i=0;i<2;i++){p.Gate(i,true);p.Select(i,Route.Pipe);}
        flow.AddElement(119,SimHashes.Feed,10,300);
        flow.AddElement(121,SimHashes.Oil,5,300);
        flow.Tick();
        Check(p.Stored(0)==10 && p.Stored(1)==5 && flow.GetContents(121).mass==0,"partial solvent intake");
        Check(!Extraction.FullCharge(p.Stored(0),p.Stored(1)) && p.Tank(0).capacityKg==100 &&
            p.Tank(1).capacityKg==50 && p.Tank(2).capacityKg==100 && p.Tank(3).capacityKg==150,"one large lot");
        for(int i=0;i<9;i++){
            flow.AddElement(119,SimHashes.Feed,10,300);
            if(i<5)flow.AddElement(121,SimHashes.Oil,10,300);
            flow.Tick();
            Check(Extraction.FullCharge(p.Stored(0),p.Stored(1))==(i==8),"both inputs must be full");
        }
        Check(p.Stored(0)==100 && p.Stored(1)==50 && flow.GetContents(121).mass==5,"cap inputs");
        Check(recipe.Separate(p,new RichExtract(3,Solvents.PlantOil,58.5,6.5),CoreFeed.Waste(85),300) &&
            p.Stored(0)==0 && p.Stored(1)==0 && p.Stored(2)==65f && p.Stored(3)==85f,"bulk conversion");
        p.Gate(0,false);p.Gate(1,false);p.Gate(2,true);p.Gate(3,true);
        p.Select(2,Route.Pipe);p.Select(3,Route.Pipe);flow.Tick();
        Check(p.Stored(2)==55f && p.Stored(3)==75f,"drain only what is accepted");
        p.Select(2,Route.Bottle);p.Select(3,Route.Bottle);
        Check(p.Bottle(2)==55f && p.Bottle(3)==75f && p.Bottle(3)==0,"bottle remaining mass just once");
        flow.packets.Clear();
        p.Tank(0).AddLiquid(SimHashes.Feed,100,300);p.Tank(1).AddLiquid(SimHashes.Oil,50,300);
        var waste=CoreFeed.Waste(85);
        Check(!recipe.Separate(p,new RichExtract(1,Solvents.PlantOil,58.5,6.5),waste,300) &&
            p.Stored(0)==100 && p.Stored(1)==50,"wrong source retained");
        var batch=new RichExtract(3,Solvents.PlantOil,58.5,6.5);
        Check(recipe.Separate(p,batch,waste,300) && !recipe.Separate(p,batch,waste,300) &&
            p.Stored(2)==65 && p.Stored(3)==85,"separate once");
        p.Gate(0,false);p.Gate(1,false);p.Gate(2,true);p.Gate(3,true);
        p.Select(2,Route.Pipe);p.Select(3,Route.Pipe);flow.Tick();
        Check(flow.GetContents(99).mass==10 && flow.GetContents(101).mass==10,"both outlets pipe");
        var rich=new RichExtract(3,Solvents.PlantOil,9,1);
        p.Clean();flow.packets.Clear();
        var d=new GameObject();d.AddComponent<Building>();
        p=recipe.Still(d,10,10,10,10,out var residue);p.Spawn();
        Check(residue.StoredFlags==Storage.StandardInsulatedStorage,"essence waste insulated");
        CheckStillOutlets(p);
        Check(net.ports.Count==5 && net.ports.Values.Count(v=>v.kind==Endpoint.Source)==3 &&
            p.Cell(0)==119 && p.Cell(1)==99 && p.Cell(2)==101 && p.Cell(3)==111 && p.Cell(4)==121,"unchanged still ports");
        p.Gate(0,true);p.Select(0,Route.Pipe);
        flow.AddElement(119,SimHashes.Rich,10f,300);flow.Tick();
        var cycle=new EssenceStillBatch();
        Check(cycle.Begin(rich,0,1,1,0,input=>p.Stored(0)==(float)input.Kg),"charge rich liquid");
        bool Tick()=>cycle.Tick(cycle.Ticket,1,true,true,o=>recipe.Condense(p,residue,o,300));
        Check(Tick() && Tick() && Tick(),"heat to finish");
        residue.capacityKg=.9f;
        Check(!Tick() && p.Stored(0)==10f && p.Stored(1)==0 && p.Stored(2)==0,"full bottle tank blocks commit");
        residue.capacityKg=5;
        Check(Tick() && p.Stored(1)==1 && p.Stored(2)==4.5f && residue.ExactMassStored()==4.5f,"three products");
        Check(recipe.DropWaste(p,residue,cycle.State,true)==0 && Tick() &&
            recipe.DropWaste(p,residue,cycle.State,false)==0,"no early discharge");
        for(int i=1;i<=2;i++){p.Gate(i,true);p.Select(i,Route.Pipe);}
        flow.Tick();
        Check(flow.GetContents(99).element==EssenceRecipe.SlurryHash(3) && flow.GetContents(101).element==SimHashes.Oil &&
            !cycle.Finish(cycle.Ticket,p.Stored(1),p.Stored(2),residue.ExactMassStored()),"waste still pending");
        Check(recipe.DropWaste(p,residue,cycle.State,true)==4.5f && recipe.DropWaste(p,residue,cycle.State,true)==0 &&
            residue.dropped==4.5f && cycle.Finish(cycle.Ticket,p.Stored(1),p.Stored(2),residue.ExactMassStored()),"single bottle only");
        p.Clean();flow.packets.Clear();
    }
    static void CheckStillOutlets(ChemPorts p){
        Check(p.ControlLines.Count==5 && p.ControlLines.All(l=>l.tank.StoredFlags==Storage.StandardInsulatedStorage),
              "feed, concentrate, condensate, coolant inlet and return insulated");
        var building=p.GetComponent<Building>();
        Check(p.OutputAtCell(building,p.Cell(1)).outletNumber==1 &&
              p.OutputAtCell(building,p.Cell(2)).outletNumber==2 &&
              p.OutputAtCell(building,p.Cell(4)).outletNumber==3,"distiller output numbering after rotation or recipe change");
        Check(p.OutputAtCell(building,p.Cell(0))==null && p.OutputAtCell(building,p.Cell(3))==null &&
              p.OutputAtCell(building,100)==null && p.OutputAtCell(building,-1)==null,"no hover on inlets or other cells");
        Check(p.OutletAt(new CellOffset(-1,0))==LiquidOutlet.Concentrate &&
            p.OutletAt(new CellOffset(1,0))==LiquidOutlet.Condensate &&
            p.OutletAt(new CellOffset(1,2))==LiquidOutlet.CoolantReturn,"still outlets by function");
        Check(p.OutletAt(new CellOffset(-1,2))==LiquidOutlet.None &&
            p.OutletAt(new CellOffset(1,1))==LiquidOutlet.None &&
            p.OutletAt(new CellOffset(0,0))==LiquidOutlet.None,"feed, coolant input and empty cells stay native");
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);n++;}
    // The clone has all the native components but no managed ChemLine array.
    // This differs from creating another freshly configured prefab via Bind().
    static ChemPorts ClonePorts(ChemPorts template){
        var go=new GameObject();
        go.AddComponent<Building>().BuildingComplete=template.gameObject;
        go.AddComponent<ChemProcess>();
        go.AddComponent<KBatchedAnimController>();
        var clone=go.AddComponent<ChemPorts>();
        foreach(var bin in template.GetComponents<Storage>())
            ChemLayouts.Bin(go,bin.capacityKg).SetDefaultStoredItemModifiers(bin.StoredFlags);
        foreach(var request in template.GetComponents<ManualDeliveryKG>()){
            var d=go.AddComponent<ManualDeliveryKG>();d.SetStorage(request.DebugStorage);
            d.RequestedItemTag=request.RequestedItemTag;
        }
        return clone;
    }
    static void TestClonedEquipment(){
        var go=new GameObject();go.AddComponent<Building>();
        ChemLayouts.Bin(go,40);
        var template=new EssenceRecipe(1,Solvents.Ethanol,SimHashes.Feed,SimHashes.Oil,
            SimHashes.Rich,SimHashes.Waste).Extractor(go,10);
        Check(template.Delivery(0).capacity==100 && template.Delivery(0).refillMass==50 &&
            template.Delivery(1).capacity==50 && template.Delivery(1).refillMass==25,
            "extractor feeds refill below half, filling to the full target");
        var catalyst=ChemLayouts.Bin(go,1);
        var a=ClonePorts(template);var b=ClonePorts(template);
        var mirrored=new GameObject().AddComponent<Building>();mirrored.flip=true;
        Check(template.OutputAtCell(mirrored,101).outletNumber==1 &&
            template.OutputAtCell(mirrored,99).outletNumber==2,"blueprint rotates output positions");
        Check(a.Resolve(),"controller binds before network spawn");
        Check(a.Delivery(0).refillMass==50 && a.Delivery(1).refillMass==25,
            "restore both extractor delivery limits before network spawn");
        a.SetMaterial(0,SimHashes.Water,10);
        a.SetMaterial(1,SimHashes.Oil,2);
        a.SetMaterial(2,SimHashes.Rich,3);
        Check(a.Delivery(0).refillMass==5 && a.Delivery(0).capacity==10 &&
            a.Delivery(1).refillMass==1 && a.Delivery(1).capacity==2 &&
            !a.Delivery(0).FillToCapacity && !a.Delivery(1).FillToCapacity &&
            a.Delivery(2)==null,"recipe change preserves refill fraction and outlet isolation");
        Check(a.OutputAt(new CellOffset(-1,0)).outletNumber==1 &&
            a.OutputAt(new CellOffset(1,0)).outletNumber==2,"clone keeps outlet numbering");
        Check(a.OutletAt(new CellOffset(-1,0))==LiquidOutlet.Extract &&
            a.OutletAt(new CellOffset(1,0))==LiquidOutlet.Raffinate,"cloned ports preserve roles after material change");
        a.Gate(0,true);a.Select(1,Route.Pipe);
        a.Tank(0).AddLiquid(SimHashes.Water,7,301);
        a.Spawn();
        var jobs=a.GetComponents<ManualDeliveryKG>();
        Check(a.Resolve() && a.Tank(0)==a.GetComponents<Storage>()[1] &&
            a.Local(catalyst)==a.GetComponents<Storage>()[5],"map by storage ordinal");
        Check(jobs[0].DebugStorage==a.Tank(0) && jobs[1].DebugStorage==a.Tank(1) &&
            !jobs[0].paused && jobs[1].paused,"remap delivery and keep early gates");
        Check(b.Resolve() && b.Material(0)==SimHashes.Feed && b.Stored(0)==0 &&
            b.Mode(1)==Route.Bottle && template.Material(0)==SimHashes.Feed && template.Stored(0)==0 &&
            a.Material(0)==SimHashes.Water && a.Stored(0)==7,"separate instances");
        Check(Game.Instance.liquidConduitSystem.ports.Count==4 && a.Cell(3)==101,"four unique endpoints");
        a.Clean(); b.Spawn();
        Check(!a.CanConfigure && b.CanConfigure && !template.CanConfigure,"UI can only address a live instance");
        Check(b.Resolve() && b.Tank(3).gameObject==b.gameObject,"network spawn before controller");
        b.Clean();
        Check(Game.Instance.liquidConduitSystem.ports.Count==0 && Game.Instance.liquidConduitFlow.actions.Count==0,"clone cleanup");
    }
    static ChemPorts Create(bool flip=false){
        var go=new GameObject();go.AddComponent<Building>().flip=flip;go.AddComponent<KBatchedAnimController>();
        var p=ChemLayouts.Distiller(go,SimHashes.Feed,SimHashes.Concentrate,25,10,10);
        p.Spawn();return p;
    }
    static byte[] Save(object obj,bool directory){
        using var b=new MemoryStream();
        using(var w=new BinaryWriter(b)){
            if(directory)KSerialization.Manager.SerializeDirectory(w);else KSerialization.Serializer.Serialize(obj,w);
        }
        return b.ToArray();
    }
    static ChemPorts Load(ChemPorts old){
        // Native Storage is simulated here. The actual route mask uses KSerialization.
        var payload=Save(old,false);var meta=Save(null,true);
        var stores=old.GetComponents<Storage>().Select(s=>s.items.ToArray()).ToArray();
        old.Clean();
        Check(Game.Instance.liquidConduitSystem.ports.Count==0 && Game.Instance.liquidConduitFlow.actions.Count==0,"unregister");
        KSerialization.Manager.Clear();KSerialization.Manager.Initialize();
        KSerialization.Manager.DeserializeDirectory(new FastReader(meta));
        var go=new GameObject();go.AddComponent<Building>();go.AddComponent<KBatchedAnimController>();
        var p=ClonePorts(ChemLayouts.Distiller(go,SimHashes.Feed,SimHashes.Concentrate,25,10,10));
        Check(KSerialization.Deserializer.Deserialize(p,new FastReader(payload)),"restore routes");
        var next=p.GetComponents<Storage>();
        Check(next.Length==5 && next.All(s=>s.StoredFlags==Storage.StandardInsulatedStorage),"cloned still preserves insulation");
        for(int i=0;i<next.Length;i++)next[i].items.AddRange(stores[i]);
        p.Spawn();return p;
    }
    static void Main(string[] args){
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            var f=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(f)?Assembly.LoadFrom(f):null;
        };
        Run();
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(){
        KSerialization.Manager.Initialize();
        TestClonedEquipment();
        TestEssencePorts();
        var flow=Game.Instance.liquidConduitFlow;
        var net=Game.Instance.liquidConduitSystem;
        var p=Create();
        CheckStillOutlets(p);
        Check(net.ports.Count==5 && net.ports.Values.Count(v=>v.kind==Endpoint.Source)==3,"five endpoints");
        Check(p.Cell(0)==119 && p.Cell(1)==99 && p.Cell(2)==101 && p.Cell(3)==111 && p.Cell(4)==121,"cells");
        var fetch=p.GetComponent<ManualDeliveryKG>();
        p.Gate(0,true);Check(!fetch.paused,"bottle input");
        Check(fetch.refillMass==50 && fetch.capacity==100 && !fetch.FillToCapacity &&
            p.Delivery(3)==null && p.Delivery(4)==null,"continuous still and pipe-only coolant");
        flow.AddElement(119,SimHashes.Feed,10,300);
        flow.Tick();Check(p.Stored(0)==0,"bottle excludes pipe");
        p.Tank(0).AddLiquid(SimHashes.Feed,98,300);
        Check(p.Select(0,Route.Pipe)&&fetch.paused,"stop delivery");
        flow.Tick();Check(p.Stored(0)==100 && flow.GetContents(119).mass==8,"partial intake");
        flow.Tick();Check(p.Stored(0)==100,"capacity");
        p.Gate(0,false);
        p.Gate(2,true);p.Gate(1,true);p.Select(2,Route.Pipe);p.Select(1,Route.Pipe);
        p.Tank(2).AddLiquid(SimHashes.Water,10,368.15f,2,100);
        p.Tank(1).AddLiquid(SimHashes.Concentrate,5,368.15f);
        flow.AddElement(101,SimHashes.Water,7,368.15f);
        flow.AddElement(99,SimHashes.Oil,1,293);
        flow.Tick();
        Check(p.Stored(2)==7 && flow.GetContents(101).mass==10 && flow.GetContents(101).diseaseCount==30,"10 sent 3, retain 7");
        Check(p.Stored(1)==5 && flow.GetContents(99).element==SimHashes.Oil,"wrong pipe");
        p=Load(p);
        Check(p.Mode(2)==Route.Pipe && p.Mode(1)==Route.Pipe && p.Mode(0)==Route.Pipe,"modes");
        flow.Tick();Check(p.Stored(2)==7,"gates safe on load");
        Check(p.Delivery(0).paused && p.Delivery(0).refillMass==50 && p.Stored(0)==100,
            "save/load restores refill policy without opening a pipe-fed inlet");
        p.Gate(0,true);
        Check(p.Select(0,Route.Bottle) && !p.Delivery(0).paused && p.Delivery(0).refillMass==50 &&
            p.Select(0,Route.Pipe) && p.Delivery(0).paused && p.Stored(0)==100,
            "bottle and pipe switch preserves threshold and inventory");
        p.Gate(0,false);
        p.Gate(2,true);p.Gate(1,true);
        Check(p.Bottle(2)==0 && p.Select(2,Route.Bottle) && p.Bottle(2)==7 && p.Bottle(2)==0,"saved remainder once");
        Check(p.Tank(2).dropped==7,"bottle inventory");
        flow.RemoveElement(99,1);flow.Tick();flow.Tick();
        Check(flow.GetContents(99).mass==5 && p.Stored(1)==0 && flow.GetContents(101).mass==10,"independent drains");
        Check(!p.Select(3,Route.Bottle) && !p.Select(4,Route.Bottle) &&
            p.ControlLines.Count(l=>!l.pipeOnly)==3,"three switches, no coolant bypass");
        p.Gate(3,true);flow.AddElement(111,SimHashes.Water,5,300);flow.Tick();
        Check(!ChemLayouts.Cool(p,1500,370,out _) && p.Stored(3)==5,"reject boiling");
        Check(ChemLayouts.Cool(p,100,370,out var q) && q==100 && p.Stored(4)==5 && p.Stored(2)==0,"coolant isolated");
        flow.AddElement(111,SimHashes.Water,1,300);flow.Tick();
        Check(!ChemLayouts.Cool(p,10,370,out _) && p.Stored(3)==1,"coolant blocked");
        p.Gate(4,true);flow.Tick();Check(flow.GetContents(121).temperature==305 && flow.GetContents(121).mass==5,"heated outlet");
        var machine=p.GetComponent<ChemProcess>();
        machine.Batch.Begin("still",false,10,()=>true);machine.Batch.Tick(5,true);ChemLayouts.DistillerPose(machine,true);
        var anim=p.GetComponent<KBatchedAnimController>();
        Check(anim.CurrentAnim.name=="fill_hold" && anim.cursor==.5f,"progress frame");
        Check(machine.ReturnInventory() && machine.ReturnInventory(),"idempotent teardown");
        Check(p.Tank(0).dropped==100 && p.Tank(3).dropped==1 && p.Tank(2).dropped==7,"no recreated products");
        p.Clean();p=Create(true);Check(p.Cell(1)==101 && p.Cell(2)==99 && p.Cell(4)==119,"rotation");
        CheckStillOutlets(p);p.Clean();
        var go=new GameObject();go.AddComponent<Building>();go.AddComponent<KBatchedAnimController>();
        var s=ChemLayouts.Settler(go,SimHashes.Feed,10,new CellOffset(1,0),SimHashes.Water);s.Spawn();
        Check(s.Delivery(1).capacity==100 && s.Delivery(1).refillMass==100,
            "batch-fed settler still requests the last part of a charge");
        Check(s.Cell(1)==120 && net.ports[120].kind==Endpoint.Sink && net.ports[101].kind==Endpoint.Source &&
            s.OutletAt(new CellOffset(0,2))==LiquidOutlet.None,"white inlet and original green outlet");
        Check(s.Tank(0)==s.GetComponents<Storage>()[0] && s.Tank(1)==s.GetComponents<Storage>()[1] &&
            s.Delivery(1).DebugStorage==s.Tank(1),"settler save order and single input storage");
        Check(s.OutputAtCell(go.GetComponent<Building>(),101).outletNumber==1,"right-side settler outlet is first");
        Check(s.OutletAt(new CellOffset(1,0))==LiquidOutlet.Nutrient &&
            s.OutletAt(new CellOffset(0,0))==LiquidOutlet.SettledWaste &&
            s.OutputAtCell(go.GetComponent<Building>(),100).outletNumber==2 &&
            s.Cell(2)==100 && net.ports[100].kind==Endpoint.Source,"blue waste outlet beside the original green outlet");
        s.Tank(0).AddLiquid(SimHashes.Feed,80,302);s.Gate(0,true);s.Select(0,Route.Pipe);
        for(int i=0;i<3;i++){flow.RemoveElement(101,10);flow.Tick();}
        s.Select(0,Route.Bottle);Check(s.Bottle(0)==50 && s.Bottle(0)==0,"settler 80 - 30 = 50");
        // Use the mock's Water for the seawater route output.
        s.SetMaterial(0,SimHashes.Water,85);
        s.Tank(0).AddLiquid(SimHashes.Water,85,300);s.Gate(0,true);s.Select(0,Route.Pipe);
        flow.RemoveElement(101,10);flow.Tick();
        Check(s.Stored(0)==75,"settler new 85 kg capacity");
        s.Select(0,Route.Bottle);Check(s.Bottle(0)==75 && s.Bottle(0)==0,"seawater 85 - 10 = 75");
        s.SetMaterial(0,SimHashes.Feed,80);Check(s.Tank(0).capacityKg==80,"restore old tank capacity");
        s.Clean();
        var bench=new GameObject();bench.AddComponent<Building>();
        var bin=ChemLayouts.Bin(bench,20000);
        var mix=ChemLayouts.Mixer(bench,bin,SimHashes.Water);
        mix.Spawn();
        Check(mix.Tank(0)==bin && bin.capacityKg==100 && mix.Cell(0)==102 && net.ports[102].kind==Endpoint.Source &&
            mix.OutputAt(new CellOffset(2,0)).outletNumber==1 && mix.OutletAt(new CellOffset(2,0))==LiquidOutlet.Mixture,
            "one lower-right green output on native product storage");
        flow.packets.Clear();
        bin.AddLiquid(SimHashes.Feed,100,303,1,100);
        ChemLayouts.DrainMix(mix);ChemLayouts.DrainMix(mix);
        Check(bin.dropped==100 && mix.Stored(0)==0 && mix.Mode(0)==Route.Bottle,"old saves bottle once");
        mix.Select(0,Route.Pipe);
        bin.AddLiquid(SimHashes.Oil,10,310,2,100);
        ChemLayouts.DrainMix(mix);
        flow.AddElement(102,SimHashes.Water,1,310);flow.Tick();
        Check(mix.Stored(0)==10 && mix.Material(0)==SimHashes.Oil,"read saved product, reject wrong pipe fluid");
        flow.RemoveElement(102,1);flow.AddElement(102,SimHashes.Oil,7,310);flow.Tick();flow.Tick();
        Check(mix.Stored(0)==7 && flow.GetContents(102).diseaseCount==30,"accept 3 kg, retain 7 under backpressure");
        mix.Select(0,Route.Bottle);ChemLayouts.DrainMix(mix);ChemLayouts.DrainMix(mix);
        Check(bin.dropped==107 && bin.ExactMassStored()==0,"bottle only the 7 kg remainder once");
        mix.Clean();
        Check(net.ports.Count==0 && flow.actions.Count==0,"clean");
        foreach(bool fast in new[]{false,true}){
            var a=ChemLayouts.Bin(go,100);var b=ChemLayouts.Bin(go,1);
            var c=ChemLayouts.Bin(go,80);var d=ChemLayouts.Bin(go,21);
            a.AddLiquid(SimHashes.Feed,100,297,1,301);
            if(fast)b.AddLiquid(SimHashes.Oil,1,300,1,1);
            var recipe=new ChemBatch();recipe.Begin("settle",fast,0,()=>true);
            recipe.Move(recipe.Sequence,Phase.Fill,Phase.Process,0);
            var raw=new List<ChemLot>{new ChemLot(a,SimHashes.Feed,100)};
            if(fast)raw.Add(new ChemLot(b,SimHashes.Oil,1));
            var goods=new[]{new ChemLot(c,SimHashes.Water,80,297),new ChemLot(d,SimHashes.Concentrate,fast?21:20,297)};
            bool Produce()=>ChemInventory.Produce(recipe,recipe.Sequence,Phase.Process,raw.ToArray(),goods);
            c.capacityKg=79;Check(!Produce() && a.ExactMassStored()==100,"insufficient output space");
            c.capacityKg=80;
            var wrong=new[]{goods[0],new ChemLot(d,SimHashes.Concentrate,19,297)};
            Check(!ChemInventory.Produce(recipe,recipe.Sequence,Phase.Process,raw.ToArray(),wrong) && a.ExactMassStored()==100,"unbalanced recipe");
            Check(Produce() && !Produce() && recipe.Stage==Phase.Ready,"settle once");
            Check(c.ExactMassStored()==80 && d.ExactMassStored()==(fast?21:20) && a.ExactMassStored()==0 && b.ExactMassStored()==0,"yield");
            Check(c.items[0].GetComponent<PrimaryElement>().DiseaseCount+d.items[0].GetComponent<PrimaryElement>().DiseaseCount==(fast?302:301),"germ balance");
        }
        Console.WriteLine("PASS "+n+" mock network checks");
    }
}
