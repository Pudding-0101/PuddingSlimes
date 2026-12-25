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
 static class WetChemSettings{
  public static float CoolantKgS=10,Watts=2000;
  public static float SettleSeconds=3,AcceleratedSeconds=1,HeatSeconds=2,DistillSeconds=4,HeaterKDTUPerSecond=2400,CoolantLimitK=370;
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
   var p=still?ChemLayouts.Distiller(go,SimHashes.Feed,SimHashes.Concentrate,10,10,10):ChemLayouts.Settler(go,SimHashes.Feed,10,new CellOffset(1,1));
   var ctrl=go.AddComponent<WetSeparation>();if(still)ctrl.InstallStill();else ctrl.InstallSettler();
   p.Spawn();ctrl.Spawn();return ctrl;
  }
  void Tick(int count=1){for(int i=0;i<count;i++)Sim200ms(.2f);}
  void Until(Phase target){for(int i=0;i<150 && Batch.Stage!=target;i++)Tick();Check(Batch.Stage==target,"wanted "+target+" got "+Batch.Stage);}
  void Settling(bool fast){
   Check(IsSettler && !PreferFloc && solidFetch.paused,"settler default is natural");
   PreferFloc=true;Check(!solidFetch.paused && PreferFloc,"enable floc delivery immediately");
   PreferFloc=fast;Check(solidFetch.paused!=fast,"floc delivery follows configuration");
   solution.AddLiquid(SimHashes.Diluted,80,300,1,123);Tick();Check(Batch.Stage==Phase.Empty,"partial fill");
   if(fast)additive.AddLiquid(SimHashes.Floc,1,300);
   solution.AddLiquid(SimHashes.Diluted,22,300);Tick();
   Check(Batch.Accelerated==fast && liquidFetch.paused,"lock inputs");PreferFloc=!fast;
   Check(PreferFloc!=fast && Batch.Accelerated==fast && solidFetch.paused,"changes only affect next batch");
   Until(Phase.Process);Check(Batch.Remaining==(fast?1:3),"locked mode");
   power.IsOperational=false;Tick(15);Check(Batch.Progress==0,"disabled");power.IsOperational=true;
   ports.Select(0,Route.Pipe);Until(Phase.Drain);
   Check(ports.Stored(0)==80 && sediment.ExactMassStored()==(fast?23:22),"settle mass");
   var flow=Game.Instance.liquidConduitFlow;for(int i=0;i<3;i++){flow.Tick();flow.packets.Clear();}
   Tick(12);Check(ports.Stored(0)==50 && sediment.dropped==0,"partial settlement");
   ports.Select(0,Route.Bottle);Until(Phase.Empty);Tick(15);
   Check(ports.Tank(0).dropped==50 && sediment.dropped==(fast?23:22),"residual only");
   Check(additive.ExactMassStored()==0 && Batch.Sequence==1,"floc consumed once");
  }
  void OneBottle(){
   Check(solution.capacityKg==102 && liquidFetch.capacity==102,"one full dilution bottle fits the settling tank");
   solution.AddLiquid(SimHashes.Diluted,102,300);Tick();
   Check(Batch.Stage==Phase.Fill && liquidFetch.paused,"start from one bottle without a second delivery");
   Until(Phase.Empty);Tick(15);
   Check(solution.ExactMassStored()==0 && Batch.Sequence==1 && !liquidFetch.paused,"one batch, no leftover feed");
   Check(ports.Tank(0).dropped==80 && sediment.dropped==22,"one bottle yields 80 nutrient and 22 sediment");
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
  public static void Main(){
   ExerciseStill();
   ExerciseExtraction();
   Setup(false).OneBottle();
   Setup(false).Settling(false);Setup(false).Settling(true);
   var still=Setup(true);still.PreferFloc=true;
   Check(!still.IsSettler && !still.PreferFloc,"no floc on distillers");
   var fallback=Setup(false);fallback.PreferFloc=true;fallback.solution.AddLiquid(SimHashes.Diluted,102,300);fallback.Tick();
   Check(!fallback.Batch.Accelerated,"no floc fallback");
   Setup(true).Distilling();
   WetChemSettings.HeatSeconds=2.2f;WetChemSettings.DistillSeconds=4.2f;
   Setup(true).Distilling();Console.WriteLine("PASS "+n+" controller assertions");
  }
 }
}
