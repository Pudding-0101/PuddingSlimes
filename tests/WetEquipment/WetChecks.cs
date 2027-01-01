// TEST ONLY. All timing, rate and thermal settings are synthetic test inputs.
using System;
using UnityEngine;
using Pudding.Slimes.Chemistry;
namespace KSerialization {
 public enum MemberSerialization{OptIn}
 public class SerializationConfigAttribute:Attribute{public SerializationConfigAttribute(MemberSerialization m){}}
 public class SerializeAttribute:Attribute{}
}
public interface ISim200ms{void Sim200ms(float dt);}
public class Operational:KMonoBehaviour{public bool IsActive,IsOperational=true;public void SetActive(bool a)=>IsActive=a;}
public class Pickupable:KMonoBehaviour {public bool prevent_absorb_until_stored;}
public class Assets{
 public static GameObject TryGetPrefab(SimHashes tag){
  var o=new GameObject();o.AddComponent<Pickupable>();o.AddComponent<PrimaryElement>().ElementID=tag;return o;
 }
}
public class GameUtil{public static GameObject KInstantiate(GameObject g,Grid.SceneLayer l)=>Assets.TryGetPrefab(SimHashes.Mud);}
namespace Pudding.Slimes.Chemistry {
 static class AmmoniaMatter {
  public const string Mixed="PuddingMixedEffluent";
  public static readonly SimHashes Aqueous=WetIds.HashOf("PuddingAmmoniaSolution"),Effluent=WetIds.HashOf(Mixed),Vapor=WetIds.HashOf("PuddingAmmoniaGas");
 }
 static class Mathf {public static float Min(float a,float b)=>Math.Min(a,b);}
 static class FiberFilter{public const int FiberKg=10; public static readonly SimHashes Id=WetIds.HashOf("PuddingFiberFilter");}
 static class WetChemSettings{
  public static float CoolantKgS=10,Watts=2000;
  public static float SettleSeconds=300,AcceleratedSeconds=20,HeatSeconds=2,DistillSeconds=4,HeaterKDTUPerSecond=2400,CoolantLimitK=370;
 }
 static class WetIds{
  public static SimHashes HashOf(string id)=>(SimHashes)Hash.SDBMLower(id);
  public const string Settle="Tank",Distill="Still";
  public const SimHashes AlcoholGelHash=SimHashes.AlcoholGel,AlcoholFeedHash=SimHashes.AlcoholFeed;
  public const SimHashes FeedHash=SimHashes.Feed, Nutrient=SimHashes.Feed, RichHash=SimHashes.Concentrate, DilutedHash=SimHashes.Diluted,Diluted=SimHashes.Diluted,Floc=SimHashes.Floc,Mud=SimHashes.Mud;
 }
 public sealed partial class WetSeparation{
  string StageName(Phase p)=>p.ToString();
  void InstallControls(){}
  static int n;
  static void Check(bool pass,string name){
   if(!pass){Console.WriteLine("FAIL "+name);throw new Exception(name);}
   n++;
  }
  static WetSeparation Setup(bool still){
   Game.Instance=new Game();
   var go=new GameObject();go.AddComponent<Building>();go.AddComponent<EnergyConsumer>();go.AddComponent<Operational>();go.AddComponent<KBatchedAnimController>();
   var p=still?ChemLayouts.Distiller(go,SimHashes.Feed,SimHashes.Concentrate,10,10,10):
      ChemLayouts.Settler(go,SimHashes.Feed,10,new CellOffset(1,0),SimHashes.Diluted,
        inlet=>go.AddComponent<WetSeparation>().InstallSettler(inlet));
   var ctrl=go.AddOrGet<WetSeparation>();if(still)ctrl.InstallStill();else ctrl.InstallChamber();
   p.Spawn();ctrl.Spawn();
   var bins=ctrl.GetComponents<Storage>();
   Check(bins.Length==8,"eight storages on both devices");
   if(!still){
    Check(bins[0]==p.Tank(0) && bins[1]==ctrl.solution && bins[2]==ctrl.additive && bins[3]==ctrl.sediment &&
      bins[4]==ctrl.sulfurBin && bins[5]==ctrl.meshSlot && bins[6]==p.Tank(2) && bins[7]==ctrl.chamber,"chamber follows the seven original storages");
    Check(!ctrl.meshFetch.paused && ctrl.meshFetch.capacity==10 && ctrl.meshFetch.MinimumMass==10,"one 10 kg mesh requested");
    ctrl.LoadMesh();
   }
   foreach(var bin in bins)
    Check(bin.StoredFlags==(still?Storage.StandardInsulatedStorage:Storage.StandardSealedStorage),
          still?"all still stores insulated":"settler remains sealed only");
   return ctrl;
  }
  FilterWear LoadMesh(){
   var obj=new GameObject();var pe=obj.AddComponent<PrimaryElement>();pe.Mass=10;pe.ElementID=FiberFilter.Id;
   var wear=obj.AddComponent<FilterWear>();meshSlot.Store(obj,true,false,false);Gates();return wear;
  }
  void Tick(int count=1){for(int i=0;i<count;i++)Sim200ms(.2f);}
  void Until(Phase target){for(int i=0;i<1600 && Batch.Stage!=target;i++)Tick();Check(Batch.Stage==target,"wanted "+target+" got "+Batch.Stage);}
  void StrictSettling(bool alcohol){
   if(alcohol)ChooseBase(1);
   PreferFloc=true;
   Check(additive.capacityKg==20 && solidFetch.capacity==20 && solidFetch.refillMass==10,"20 kg stock, refill below 10");
   solution.AddLiquid(alcohol?SimHashes.AlcoholGel:SimHashes.Diluted,100,300);
   Tick(1600);
   Check(WaitingForFloc && Batch.Stage==Phase.Empty && Mesh.Remaining==50 && !solidFetch.paused,"no natural fallback");
   additive.AddLiquid(SimHashes.Floc,.5f,300);Tick(10);
   Check(WaitingForFloc && Batch.Stage==Phase.Empty && solution.ExactMassStored()==100,"partial charge waits");
   additive.capacityKg=solidFetch.capacity=solidFetch.refillMass=1;
   ConfigureFlocStorage();
   Check(FlocStock==.5f && additive.capacityKg==20 && solidFetch.refillMass==10,"restore old bin without losing stock");
   additive.AddLiquid(SimHashes.Floc,.5f,300);Until(Phase.Process);Tick(20);
   Check(!solidFetch.paused && Batch.Accelerated,"deliver while processing");
   double progress=Batch.Progress;
   additive.items.Clear();Tick(120);
   Check(WaitingForFloc && Batch.Progress==progress && Mesh.Remaining==50,"missing dose freezes progress");
   additive.AddLiquid(SimHashes.Floc,11,300);
   Until(Phase.Drain);
   Check(FlocStock==10 && Mesh.Remaining==49 && !solidFetch.paused,"consume once and keep delivery active in drain");
   Until(Phase.Empty);
   solution.AddLiquid(alcohol?SimHashes.AlcoholGel:SimHashes.Diluted,100,300);Tick();Until(Phase.Ready);
   Check(FlocStock==9 && FlocStock<solidFetch.refillMass && !solidFetch.paused,"second lot starts replenishment before empty");
  }
  void TwoBatches(int mode){
   ChooseBase(mode);
   int kg=mode==4?150:100;
   Check(chamber.capacityKg==kg && solution.capacityKg==kg,"one batch per storage");
   if(mode==2)additive.AddLiquid(SimHashes.Floc,2,300);
   solution.AddLiquid(DilutionId,kg,300,1,100);
   Until(Phase.Process);Tick(2);
   Check(chamber.ExactMassStored()==kg && solution.ExactMassStored()==0 && !liquidFetch.paused,"open next bottle");
   // Recreate a saved, partly completed batch from before the chamber existed.
   double progress=Batch.Progress;
   chamber.Transfer(chamber.items[0],solution,false,true);
   Gates();Check(liquidFetch.paused,"legacy batch cannot receive another bottle before transfer");
   Tick();
   Check(Batch.Progress>progress && chamber.ExactMassStored()==kg && solution.ExactMassStored()==0,"legacy batch continues once");
   power.IsOperational=false;Tick();Check(liquidFetch.paused,"disabled intake");
   power.IsOperational=true;Tick();Check(!liquidFetch.paused,"restore intake");
   solution.AddLiquid(DilutionId,kg,320,1,700);
   ports.Select(0,Route.Pipe);
   Until(Phase.Drain);Tick(40);
   Check(ports.Stored(0)>0 && Batch.Sequence==1 && Mesh.Remaining==49 && chamber.ExactMassStored()==0,"blocked drain consumes one lot");
   var output=ports.Tank(0).items[0].GetComponent<PrimaryElement>();
   var next=solution.items[0].GetComponent<PrimaryElement>();
   Check(output.Temperature==300 && output.DiseaseCount<=100 && next.Mass==kg && next.Temperature==320 &&
     next.DiseaseCount==700,"isolate heat, germs and mass");
   ports.Select(0,Route.Bottle);Until(Phase.Empty);Until(Phase.Process);
   Check(Batch.Sequence==2 && chamber.GetMassAvailable(DilutionId)==kg && solution.ExactMassStored()==0,"next lot begins without more delivery");
   Until(Phase.Ready);
   Check(Mesh.Remaining==48 && chamber.ExactMassStored()==0 && ports.Tank(0).items[0].GetComponent<PrimaryElement>().Temperature>319,
     "second lot processed once at its own temperature");
  }
  void ExcessFeed(){
   solution.AddLiquid(DilutionId,110,300,1,110);
   Until(Phase.Process);
   Check(chamber.ExactMassStored()==100 && solution.ExactMassStored()==10,"overdelivery split without loss");
   Until(Phase.Empty);ChooseBase(1);
   Check(solution.dropped==10 && chamber.ExactMassStored()==0,"return only surplus on recipe change");
  }
  void Settling(bool fast){
   Check(IsSettler && !PreferFloc && solidFetch.paused,"settler default is natural");
   PreferFloc=true;Check(!solidFetch.paused && PreferFloc,"enable floc delivery immediately");
   PreferFloc=fast;Check(solidFetch.paused!=fast,"floc delivery follows configuration");
   solution.AddLiquid(SimHashes.Diluted,80,300,1,123);Tick();Check(Batch.Stage==Phase.Empty,"partial fill");
   if(fast)additive.AddLiquid(SimHashes.Floc,1,300);
   solution.AddLiquid(SimHashes.Diluted,20,300);Tick();
   Check(Batch.Accelerated==fast && liquidFetch.paused,"lock inputs");PreferFloc=!fast;
   Check(PreferFloc!=fast && Batch.Accelerated==fast && solidFetch.paused==fast,"changes only affect next batch");
   Until(Phase.Process);Check(Batch.Remaining==(fast?20:300),"locked mode");
   power.IsOperational=false;Tick(15);Check(Batch.Progress==0,"disabled");power.IsOperational=true;
   ports.Select(0,Route.Pipe);Until(Phase.Drain);
   Check(ports.Stored(0)==80 && sediment.ExactMassStored()==(fast?21:20),"settle mass");
   var flow=Game.Instance.liquidConduitFlow;for(int i=0;i<3;i++){flow.Tick();flow.packets.Clear();}
   Tick(12);Check(ports.Stored(0)==50 && sediment.dropped==0,"partial settlement");
   ports.Select(0,Route.Bottle);Until(Phase.Empty);Tick(15);
   Check(ports.Tank(0).dropped==50 && sediment.dropped==(fast?21:20),"residual only");
   Check(additive.ExactMassStored()==0 && Batch.Sequence==1,"floc consumed once");
  }
  void SeaRoute(bool prefer,float temperature){
   PreferFloc=prefer;
   ChooseBase(2);PreferFloc=false;
   Check(SeaMode && BaseMode==2 && PreferFloc && !solidFetch.paused,"sea route locks floc delivery");
   Check(GetComponents<ManualDeliveryKG>().Length==3 && solidFetch.RequestedItemTag==SimHashes.Floc && meshFetch.RequestedItemTag==FiberFilter.Id,"liquid, floc and mesh delivery");
   solution.AddLiquid(SeaHash,100,temperature,1,100);
   Tick(1550);
   Check(Batch.Stage==Phase.Empty && SeaMass==100 && ports.Stored(0)==0 && SeaStatus().Contains("Waiting for Flocculant"),
     "no natural or hot bypass even after 310 s");
   additive.AddLiquid(SimHashes.Floc,.5f,300);Tick(110);
   Check(Batch.Stage==Phase.Empty && !solidFetch.paused && additive.ExactMassStored()==.5f,"partial reagent waits");
   additive.AddLiquid(SimHashes.Floc,.5f,300,1,1);
   Tick();Until(Phase.Process);ChooseBase(1);
   Check(SeaMode && Batch.Accelerated && Batch.Remaining==20 && !solidFetch.paused && !liquidFetch.paused && chamber.GetMassAvailable(SeaHash)==100,"locked sea batch with open inlet");
   Tick(40);double saved=Batch.Progress;
   additive.items.Clear();Tick(110);
   Check(Batch.Progress==saved && !solidFetch.paused && chamber.GetMassAvailable(SeaHash)==100,"missing in-flight reagent pauses and reorders");
   power.IsOperational=false;Tick();Check(solidFetch.paused,"disabled tank suspends delivery");
   additive.AddLiquid(SimHashes.Floc,1,300,1,1);power.IsOperational=true;
   sulfurBin.capacityKg=9;Tick(110);
   Check(Batch.Stage==Phase.Process && chamber.GetMassAvailable(SeaHash)==100 && additive.ExactMassStored()==1 && ports.Stored(0)==0,"blocked product storage preserves both inputs");
   sulfurBin.capacityKg=10;ports.Select(0,Route.Pipe);Until(Phase.Ready);
   Check(SeaMass==0 && chamber.ExactMassStored()==0 && additive.ExactMassStored()==0 && !solidFetch.paused,"single charge on completed lot");
   var bin=ports.Tank(0);
   Check(bin.GetMassAvailable(SimHashes.DirtyWater)==85 && sulfurBin.GetMassAvailable(SimHashes.Sulfur)==10 &&
     sediment.GetMassAvailable(MudHash)==6,"85 + 10 + 6 = 100 + 1");
   var water=bin.items[0].GetComponent<PrimaryElement>();
   Check(Math.Abs(water.Temperature-(temperature*100+300)/101)<.001,"include reagent heat");
   Check(water.DiseaseCount+sediment.items[0].GetComponent<PrimaryElement>().DiseaseCount+
     sulfurBin.items[0].GetComponent<PrimaryElement>().DiseaseCount==101,"conserve both germ loads");
   Until(Phase.Drain);Tick(150);
   Check(ports.Stored(0)==85 && sulfurBin.dropped==0 && sediment.dropped==0 && !solidFetch.paused,"blocked pipe no double consumption");
   var flow=Game.Instance.liquidConduitFlow;
   flow.Tick();Tick();Check(ports.Stored(0)==75,"pipe takes first 10 kg");
   ports.Select(0,Route.Bottle);Until(Phase.Empty);
   Check(bin.dropped==75 && sulfurBin.dropped==10 && sediment.dropped==6 && !solidFetch.paused,"release remaining mass once");
   solution.AddLiquid(SeaHash,100,temperature);Tick(110);
   Check(Batch.Sequence==1 && Batch.Stage==Phase.Empty && SeaMass==100,"next batch requires fresh reagent");
   additive.AddLiquid(SimHashes.Floc,1,300);ChooseBase(1);
   Check(EthanolBase && !SeaMode && PreferFloc==prefer && solidFetch.paused!=prefer && solution.dropped==100,"restore ethanol preference and return feed");
   Check(additive.ExactMassStored()==(prefer?1:0) && additive.dropped==(prefer?0:1),"return unused floc only when deselected");
   ChooseBase(0);
   Check(BaseMode==0 && liquidFetch.RequestedItemTag==SimHashes.Diluted && PreferFloc==prefer,"water preference unchanged");
  }
  void PipedSettling(int mode){
   const int input=ChemLayouts.SettlerFeed;
   var flow=Game.Instance.liquidConduitFlow;
   ChooseBase(mode);
   SimHashes feed=mode==2?SeaHash:mode==1?SimHashes.AlcoholGel:SimHashes.Diluted;
   int cell=ports.Cell(input);
   Check(ports.Mode(input)==Route.Bottle && !liquidFetch.paused && ports.Tank(input)==solution,"bottle default on original storage");
   ports.Select(input,Route.Pipe);
   Check(liquidFetch.paused && ports.Material(input)==feed && cell==120,"pipe blocks manual delivery, selected phase only");
   flow.AddElement(cell,SimHashes.Oil,10,300);flow.Tick();
   Check(flow.GetContents(cell).mass==10 && solution.ExactMassStored()==0,"no consumption of mismatched liquid");
   flow.packets.Clear();flow.AddElement(cell,feed,10,300);
   power.IsOperational=false;Tick();flow.Tick();
   Check(solution.ExactMassStored()==0,"disabled inlet shut");
   power.IsOperational=true;Tick();flow.Tick(.2f);
   Check(solution.ExactMassStored()==2 && flow.GetContents(cell).mass==8,"2 kg per 200 ms");
   ports.Select(input,Route.Bottle);flow.Tick();
   Check(solution.ExactMassStored()==2 && !liquidFetch.paused,"route switch stops pipe and keeps partial feed");
   solution.AddLiquid(feed,3,300);
   ports.Select(input,Route.Pipe);
   for(int j=0;j<10;j++){flow.AddElement(cell,feed,10,300);flow.Tick();Tick();}
   Check(solution.ExactMassStored()==100 && flow.GetContents(cell).mass==5,"one 100 kg lot, 5 kg stays in pipe");
   if(mode==2){
    Check(Batch.Stage==Phase.Empty && !solidFetch.paused,"piped seawater still needs flocculant");
    additive.AddLiquid(SimHashes.Floc,1,300);Tick();
   }
   Check(Batch.Stage==Phase.Fill && liquidFetch.paused,"full lot started");
   Until(Phase.Process);flow.Tick();
   Check(solution.ExactMassStored()==5 && flow.GetContents(cell).mass==0 &&
     chamber.GetMassAvailable(feed)==100,"piped feed replenishes only the next lot during processing");
   Until(Phase.Ready);flow.Tick();
   Check(solution.ExactMassStored()==5 && chamber.ExactMassStored()==0,"use only the current charge");
   SimHashes target=mode==2?SimHashes.DirtyWater:mode==1?SimHashes.AlcoholFeed:SimHashes.Feed;
   Check(ports.Tank(0).GetMassAvailable(target)==(mode==2?85:80),"correct output for each solvent");
   Until(Phase.Empty);flow.Tick();Check(solution.ExactMassStored()==5,"remaining feed available for next lot");
   ChooseBase((mode+1)%3);
   Check(solution.dropped==5 && solution.ExactMassStored()==0 && liquidFetch.paused &&
    ports.Mode(input)==Route.Pipe && ports.Material(input)!=feed,"switching recipe returns only partial input and preserves routing");
  }
  void StationToTank(int mode){
   var bench=new GameObject();
   bench.AddComponent<Building>();
   var product=ChemLayouts.Bin(bench,20000);
   var mixer=ChemLayouts.Mixer(bench,product,SimHashes.Diluted);
   mixer.Spawn();
   ChooseBase(mode);
   var feed=mode==1?SimHashes.AlcoholGel:SimHashes.Diluted;
   ports.Select(ChemLayouts.SettlerFeed,Route.Pipe);
   mixer.Select(0,Route.Pipe);
   var flow=Game.Instance.liquidConduitFlow;
   int source=mixer.Cell(0),sink=ports.Cell(ChemLayouts.SettlerFeed);
   product.AddLiquid(feed,100,300,1,100);
   ChemLayouts.DrainMix(mixer);
   for(int i=0;i<100 && Batch.Stage==Phase.Empty;i++){
    flow.Tick(.2f);
    var packet=flow.GetContents(source);
    if(packet.mass>0 && i>=12){
     float take=flow.AddElement(sink,packet.element,packet.mass,packet.temperature,packet.diseaseIdx,packet.diseaseCount);
     if(take>0)flow.RemoveElement(source,take);
    }
    if(i==11)Check(mixer.Stored(0)==90 && flow.GetContents(source).mass==10,"blocked line keeps undelivered mix");
    Tick();
    Check(mixer.Stored(0)+flow.GetContents(source).mass+flow.GetContents(sink).mass+solution.ExactMassStored()==100,
     "entire transfer conserved for each 200 ms network tick");
   }
   Check(Batch.Stage==Phase.Fill && solution.GetMassAvailable(feed)==100 && product.dropped==0 &&
    solution.items[0].GetComponent<PrimaryElement>().DiseaseCount==100,"one correct lot, all germs, no extra bottle");
   Until(Phase.Empty);
   Check(ports.Tank(0).dropped==80 && sediment.dropped==20,"full station to tank cycle");
   mixer.Clean();
  }
  void PlantRoute(){
   var flow=Game.Instance.liquidConduitFlow;
   PreferFloc=true;
   additive.AddLiquid(SimHashes.Floc,1,300);
   ChooseBase(3);PreferFloc=true;
   Check(PlantMode && BaseMode==3 && !SeaMode && !PreferFloc && solidFetch.paused &&
      additive.dropped==1 && ports.Material(1)==BlendHash,"plant mode rejects flocculant and returns unused stock");
   Check(ports.Cell(0)==101 && ports.Cell(2)==100 && ports.Material(0)==OilHash &&
      ports.Material(2)==SimHashes.DirtyWater,"green oil, blue water");
   ports.Select(1,Route.Pipe);
   flow.AddElement(ports.Cell(1),SimHashes.Diluted,10,300);flow.Tick();
   Check(solution.ExactMassStored()==0,"reject wrong plant input");flow.packets.Clear();
   for(int i=0;i<10;i++){
    flow.AddElement(ports.Cell(1),BlendHash,10,300,1,10);flow.Tick();Tick();
    if(i<9)Check(Batch.Stage==Phase.Empty && Mesh.Remaining==50,"partial plant charge");
   }
   Until(Phase.Process);
   Check(!Batch.Accelerated && Batch.Remaining==300 && Batch.Recipe==PlantBlend.Id,"300 s gravity separation");
   ChooseBase(0);Check(PlantMode,"cannot relabel a running blend");
   var saved=Mesh;
   meshSlot.items.Clear();Tick(20);
   Check(Batch.Progress==0 && !meshFetch.paused && saved.Remaining==50,"missing mesh pauses active job");
   meshSlot.Store(saved.gameObject,true,false,false);
   var waste=ports.Tank(2);waste.capacityKg=59;
   Tick(1510);
   Check(Batch.Stage==Phase.Process && Mesh.Remaining==50 && chamber.ExactMassStored()==100 &&
      ports.Stored(0)==0 && sediment.ExactMassStored()==0,"insufficient waste space cannot commit or wear");
   waste.capacityKg=60;ports.Select(0,Route.Pipe);ports.Select(2,Route.Pipe);
   Until(Phase.Ready);
   Check(Mesh.Remaining==49 && solution.ExactMassStored()==0 && ports.Stored(0)==25 &&
      ports.Stored(2)==60 && sediment.ExactMassStored()==15,"plant split 25/60/15, 2% wear once");
   int germs=0;
   foreach(var bin in new[]{ports.Tank(0),waste,sediment}){
    var pe=bin.items[0].GetComponent<PrimaryElement>();
    Check(pe.Temperature==300,"plant split temperature");germs+=pe.DiseaseCount;
   }
   Check(germs==100,"plant split germ conservation");
   Until(Phase.Drain);
   for(int i=0;i<4;i++){flow.Tick();flow.RemoveElement(ports.Cell(0),10);Tick(12);}
   Check(ports.Stored(0)==0 && ports.Stored(2)==50 && sediment.dropped==0 &&
       Mesh.Remaining==49 && Batch.Stage==Phase.Drain,"blocked blue outlet cannot repeat wear or lose material");
   // Rebuild the live port gates as after loading a partially drained batch.
   ConfigureSettler();Gates();ChooseBase(0);
   Check(PlantMode && ports.Stored(2)==50 && ports.Mode(2)==Route.Pipe && Mesh.Remaining==49,"restore partial output");
   ports.Select(2,Route.Bottle);Until(Phase.Empty);
   Check(waste.dropped==50 && ports.Tank(0).dropped==0 && sediment.dropped==15,"bottle only the remaining water");
   ChooseBase(0);Check(PreferFloc && !PlantMode && ports.Tank(0).capacityKg==80 && Mesh.Remaining==49,"restore configured floc");
  }

  void FilterCycle(){
   var first=Mesh;
   meshSlot.items.Clear();ChooseBase(3);solution.AddLiquid(BlendHash,100,300);
   Tick(1520);
   Check(Mesh==null && !meshFetch.paused && Batch.Stage==Phase.Empty && solution.ExactMassStored()==100,"no unfiltered startup");
   meshSlot.Store(first.gameObject,true,false,false);
   for(int n=0;n<50;n++){
    int mode=(n+3)%4;ChooseBase(mode);
    if(n>0)solution.AddLiquid(DilutionId,100,300);
    if(mode==2)additive.AddLiquid(SimHashes.Floc,1,300);
    var loaded=Mesh;
    Check(loaded==first && loaded.Remaining==50-n,"shared life before batch "+n);
    if(n==49)ports.Select(0,Route.Pipe);
    Tick();Until(Phase.Ready);
    Check(loaded.Remaining==49-n && Batch.Sequence==n+1,"exact wear at successful commit "+n);
    if(n==49){
     Check(Mesh==null && meshSlot.items.Count==0 && meshSlot.consumed==1 &&
          !meshFetch.paused && meshSlot.dropped==0,"spent mesh disappears and requests replacement");
     first.Use(meshSlot);Tick(50);
     Check(Batch.Stage==Phase.Drain && meshSlot.consumed==1 && ports.Stored(0)>0,"spent mesh removed once and final drain allowed");
     ports.Select(0,Route.Bottle);
    }
    Until(Phase.Empty);
    if(n==18){
     var used=Mesh;meshSlot.items.Clear();Tick();
     Check(!meshFetch.paused && used.Remaining==31,"removed mesh retains life");
     meshSlot.Store(used.gameObject,true,false,false);Tick();
     Check(Mesh.Remaining==31 && meshFetch.paused,"reinstalled without reset");
    }
   }
   solution.AddLiquid(DilutionId,100,300);Tick(1700);
   Check(Batch.Sequence==50 && Batch.Stage==Phase.Empty && solution.ExactMassStored()==100,"51st batch waits for replacement");
   var next=LoadMesh();Tick();Until(Phase.Empty);
   Check(Batch.Sequence==51 && next.Remaining==49 && meshSlot.consumed==1 && meshFetch.paused,"51st batch resumes with new filter");
   var field=typeof(FilterWear).GetField("spent",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   var a=new GameObject().AddComponent<FilterWear>();var b=new GameObject().AddComponent<FilterWear>();
   var x=a.gameObject.AddComponent<Pickupable>();var y=b.gameObject.AddComponent<Pickupable>();
   a.gameObject.AddComponent<PrimaryElement>().ElementID=FiberFilter.Id;
   b.gameObject.AddComponent<PrimaryElement>().ElementID=FiberFilter.Id;
   for(int i=0;i<=50;i++)for(int j=0;j<=50;j++){
    field.SetValue(a,i);field.SetValue(b,j);
    bool accepted=true;
    bool runOriginal=FilterStackGuard.Prefix(x,y,ref accepted);
    Check(runOriginal==(i==0 && j==0) && accepted==runOriginal,"only unused meshes stack "+i+"/"+j);
   }
   a.gameObject.GetComponent<PrimaryElement>().ElementID=SimHashes.Mud;
   bool unaffected=true;
   Check(FilterStackGuard.Prefix(x,y,ref unaffected) && unaffected,"unrelated pickups untouched");
   Console.WriteLine("PASS one filter across four modes, 50 completed batches, depletion, refill, 2601 wear pairs");
  }
  void OneBottle(){
   Check(solution.capacityKg==100 && liquidFetch.capacity==100,"one full dilution bottle fits the settling tank");
   solution.AddLiquid(SimHashes.Diluted,100,300);Tick();
   Check(Batch.Stage==Phase.Fill && liquidFetch.paused,"start from one bottle without a second delivery");
   Until(Phase.Empty);Tick(15);
   Check(solution.ExactMassStored()==0 && Batch.Sequence==1 && !liquidFetch.paused,"one batch, no leftover feed");
   Check(ports.Tank(0).dropped==80 && sediment.dropped==20,"one bottle yields 80 nutrient and 20 sediment");
  }
  void Distilling(){
   var flow=Game.Instance.liquidConduitFlow;
   ports.Tank(0).AddLiquid(SimHashes.Feed,80,300);Tick();Check(Batch.Stage==Phase.Empty,"80 kg short");
   ports.Tank(0).AddLiquid(SimHashes.Feed,20,300,1,20);Check(StartStill(),"load in-flight job");Gates();Tick();
   Until(Phase.Heat);Tick(5);Check(Batch.Progress==0 && waitCooling,"no coolant");
   ports.Tank(3).AddLiquid(SimHashes.Water,2,371);Tick();Check(waitCooling && ports.Stored(4)==2 && ports.Stored(3)==0,"hot coolant");
   ports.Tank(3).items.Clear();
   ports.Select(2,Route.Pipe);bool interrupted=false;
   for(int i=0;i<180 && Batch.Stage!=Phase.Drain;i++){
    flow.packets.Clear();flow.AddElement(ports.Cell(3),SimHashes.Water,10,290);flow.Tick();Tick();
    double sum=ports.Stored(0)+ports.Stored(1)+ports.Stored(2)+vapor.ExactMassStored();
    Check(sum==100,"in-process mass "+sum);
    if(!interrupted && Batch.Stage==Phase.Process && ports.Stored(2)>0 && vapor.ExactMassStored()>0){
     var saved=Batch.Progress;float w=ports.Stored(2),v=vapor.ExactMassStored();power.IsOperational=false;Tick(10);
     Check(w==ports.Stored(2) && v==vapor.ExactMassStored() && Batch.Progress==saved && !power.IsActive,"pause in-flight");
     power.IsOperational=true;interrupted=true;
    }
   }
   Check(interrupted && Batch.Stage==Phase.Drain,"resume through drain, got "+Batch.Stage+" "+exchangeRemaining);
   Check(Math.Abs(exchangeRemaining)<.01,"actual heat error");
   Check(ports.Stored(1)==5 && ports.Stored(2)==95 && ports.Stored(0)==0,"5/95");
   foreach(int i in new[]{1,2})Check(ports.Tank(i).items[0].GetComponent<PrimaryElement>().Temperature==368.15f,"95 C");
   Tick();Check(ports.Tank(1).dropped==5 && ports.Stored(2)==95,"independent outputs");
   for(int i=0;i<6;i++){flow.packets.Clear();flow.Tick();}
   Tick(10);Check(ports.Stored(2)==66.5f && Batch.Stage==Phase.Drain,"blocked with 66.5");
   ports.Select(2,Route.Bottle);Tick(10);Check(ports.Tank(2).dropped==66.5f && Batch.Stage==Phase.Empty && Batch.Sequence==1,"exact last bottle");
  }
  void WasteCheck(){
   PreferFloc=true;ChooseBase(4);
   Check(WasteMode && !PreferFloc && solidFetch.paused && solution.capacityKg==150 && sediment.capacityKg==25,"effluent capacity and delivery");
   solution.AddLiquid(AmmoniaMatter.Effluent,149,298);Tick();
   Check(Batch.Stage==Phase.Empty,"partial charge waits");
   solution.AddLiquid(AmmoniaMatter.Effluent,1,298);Tick();Until(Phase.Process);
   ChooseBase(0);Check(WasteMode && Batch.Remaining==300,"locked effluent");
   sediment.capacityKg=24;Tick(1505);
   Check(Batch.Stage==Phase.Process && chamber.ExactMassStored()==150 && Mesh.Remaining==50,"blocked effluent preserves input and mesh");
   sediment.capacityKg=25;Tick();
   Check(Batch.Stage==Phase.Ready && solution.ExactMassStored()==0 && Mesh.Remaining==49 &&
     sediment.GetMassAvailable(MudHash)==25 && ports.Tank(0).GetMassAvailable(SimHashes.DirtyWater)==125,"125 + 25 single settlement");
  }
  void RecoveryCheck(bool pipe){
   ChooseBase(2);if(pipe)ports.Select(2,Route.Pipe);var flow=Game.Instance.liquidConduitFlow;
   Check(Recovery && ports.Material(0)==AmmoniaMatter.Aqueous && ports.Tank(2).capacityKg==80,"aqueous recovery mode");
   ports.Tank(0).AddLiquid(AmmoniaMatter.Aqueous,100,298);
   gas.missing=gasCell;Tick();Check(ports.Stored(0)==100,"missing gas pipe protects feed");gas.missing=-1;
   double total=0,water=0;
   for(int i=0;i<110;i++){
    flow.packets.Clear();flow.AddElement(ports.Cell(3),SimHashes.Water,2,290);flow.Tick(.2f);
    water+=flow.GetContents(ports.Cell(2)).mass;
    Tick();gas.Tick(.2f);
    var p=gas.GetContents(gasCell);total+=p.mass;
    Check(p.mass==0 || p.element==AmmoniaMatter.Vapor,"gas identity");gas.packets.Clear();
   }
   Check(Math.Abs(total-20)<.001 && Math.Abs(water+ports.Stored(2)+ports.Tank(2).dropped-80)<.001 && ports.Stored(0)<.001,"20/80 recovery "+total+" "+water+" feed "+ports.Stored(0));
  }
  public static void Main(){
   Setup(false).WasteCheck();Setup(true).RecoveryCheck(true);Setup(true).RecoveryCheck(false);
   Console.WriteLine("PASS effluent 150 to 125/25 and recovery 100 to 20/80");
   ExerciseStill();
   ExerciseExtraction();
   Setup(false).PlantRoute();Setup(false).FilterCycle();
   Setup(false).OneBottle();Setup(false).ExcessFeed();
   for(int i=0;i<5;i++)Setup(false).TwoBatches(i);
   Console.WriteLine("PASS five settling modes with buffered feed, legacy storage, blocked drain and thermal isolation");
   for(int i=0;i<3;i++)Setup(false).PipedSettling(i);
   for(int i=0;i<2;i++)Setup(false).StationToTank(i);
   foreach(bool prefer in new[]{false,true})
    foreach(float temperature in new[]{300f,385.15f,400f})Setup(false).SeaRoute(prefer,temperature);
   Setup(false).Settling(false);Setup(false).Settling(true);
   var still=Setup(true);still.PreferFloc=true;
   Check(!still.IsSettler && !still.PreferFloc,"no floc on distillers");
   var release=Setup(false);release.PreferFloc=true;
   release.solution.AddLiquid(SimHashes.Diluted,100,300);release.Tick();
   release.PreferFloc=false;release.Until(Phase.Process);
   Check(!release.Batch.Accelerated && release.solidFetch.paused && release.Batch.Remaining==300,"deselect while waiting permits natural settling");
   Setup(false).StrictSettling(false);Setup(false).StrictSettling(true);
   Setup(true).Distilling();
   WetChemSettings.HeatSeconds=2.2f;WetChemSettings.DistillSeconds=4.2f;
   Setup(true).Distilling();Console.WriteLine("PASS "+n+" controller assertions");
  }
 }
}
