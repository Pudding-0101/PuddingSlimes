using System;
using System.Reflection;
using System.Collections.Generic;
using Pudding.Slimes.Chemistry;

namespace KSerialization
{
 public enum MemberSerialization { OptIn }
 public class SerializeAttribute:Attribute {}
 public class SerializationConfigAttribute:Attribute { public SerializationConfigAttribute(MemberSerialization mode){} }
}
namespace Klei
{
 public class SimUtil
 {
  public struct DiseaseInfo { public byte idx; public int count; }
  public static DiseaseInfo CalculateFinalDiseaseInfo(DiseaseInfo a,DiseaseInfo b) => new DiseaseInfo{idx=b.idx,count=a.count+b.count};
 }
}
namespace UnityEngine
{
 public struct Vector3 {public float x,y,z;}
 public class GameObject
 {
  public string id;
  public PrimaryElement pe = new PrimaryElement();
  public bool HasTag(Tag t)=>id==t.Name;
  public T GetComponent<T>() where T:class => pe as T;
  public void SetActive(bool state){ Util.Outputs++; Util.OnActive?.Invoke(); }
  public Vector3 GetPosition()=>default;
 }
}
public class KMonoBehaviour
{
 public UnityEngine.GameObject transform=new UnityEngine.GameObject();
 public T GetComponent<T>() where T:class,new() => new T();
}
public interface ISim200ms { void Sim200ms(float dt); }
public static class Util
{
 public static Action OnActive;
 public static int Outputs;
 public static UnityEngine.GameObject Last;
 public static UnityEngine.GameObject KInstantiate(UnityEngine.GameObject source,UnityEngine.Vector3 pos)
  => Last=new UnityEngine.GameObject{id=source.id};
}
public static class Assets
{
 public static bool Missing;
 public static UnityEngine.GameObject GetPrefab(string id)=> Missing ? null : new UnityEngine.GameObject{id=id};
}
public static class Grid
{
 public class E { public bool IsGas=true; }
 public enum SceneLayer { Ore }
 public static float[] Mass={2};
 public static float[] Temperature={300};
 public static E[] Element={new E()};
 public static int[] LightIntensity={500};
 public static bool IsValidCell(int x)=>x==0;
 public static float GetLayerZ(SceneLayer l)=>0;
}
public struct Tag { public string Name; public static implicit operator Tag(string v)=>new Tag{Name=v}; }
public class PrimaryElement
{
 public float Mass, Temperature=290, MassPerUnit=1;
 public void AddDisease(byte d,int count,string r){}
}
public class Storage
{
 public List<UnityEngine.GameObject> items=new List<UnityEngine.GameObject>();
 public Action OnConsume;
 public Storage(string id,float kg)
 {
  items.Add(new UnityEngine.GameObject{id=id,pe=new PrimaryElement{Mass=kg}});
 }
 public float kg { get=>items[0].pe.Mass; set=>items[0].pe.Mass=value; }
 public void ConsumeAndGetDisease(Tag tag,float ask,out float took,out Klei.SimUtil.DiseaseInfo germs,out float kelvin)
 {
  took=Math.Min(ask,kg);kg-=took;germs=default;kelvin=items[0].pe.Temperature;OnConsume?.Invoke();
 }
}
class BedTests : ICrystalBedRules
{
 int gradeCalls,checks,chosen=5;
 CrystalBedExposure latest;
 bool paused; float gel=7,feed=3;
 public bool Recipe(bool bed,bool product,out CrystalBedRecipe r)
 {
  r=new CrystalBedRecipe{GelKg=gel,ConcentrateKg=feed,ProductKg=10,Seconds=10};return true;
 }
 public bool Evaluate(bool royal,float k,float p,int lux,out double rate,out CrystalBedExposure measures)
 {
  rate=paused?0:1;
  measures=new CrystalBedExposure{Temperature=k,Pressure=p,Light=lux};
  return true;
 }
 public int Grade(bool royal,CrystalBedExposure env)
 {
  latest=env;gradeCalls++;return chosen;
 }
 void Verify(bool ok,string where){checks++;if(!ok)throw new Exception(where);}
 static CrystalBedController Load(CrystalBedController old)
 {
  var clone=new CrystalBedController();
  foreach(var f in typeof(CrystalBedController).GetFields(BindingFlags.NonPublic|BindingFlags.Instance))
   if(f.IsDefined(typeof(KSerialization.SerializeAttribute)))f.SetValue(clone,f.GetValue(old));
  return clone;
 }
 void Run()
 {
  var c=new CrystalBedController();
  var a=new Storage("PuddingSlimeGel",7);
  var b=new Storage("Nutrient",3);
  bool Bind(bool royal=false)=>c.Bind(royal,a,b,"Nutrient",0,this);
  Verify(!c.Begin(false) && !c.Bind(false,a,a,"Nutrient",0,this),"unbound");
  Verify(Bind() && !c.Begin(true) && c.Begin(false) && !c.Begin(true),"bed");
  long token=c.Ticket;
  Verify(!c.TryHarvest(token),"early");
  b.kg=0;c.Sim200ms(1);
  Verify(c.Progress==0 && a.kg==7,"missing");
  b.kg=3;paused=true;c.Sim200ms(2);
  Verify(c.Progress==0 && a.kg==7 && b.kg==3,"pause");
  paused=false;
  c.Sim200ms(5);
  Verify(c.Progress==.5 && a.kg==3.5 && b.kg==1.5,"first half");
  c=Load(c);
  Verify(!Bind(true) && Bind(),"saved bed kind");
  Grid.Temperature[0]=320;Grid.LightIntensity[0]=0;
  c.Sim200ms(9);
  Verify(c.Mature && a.kg==0 && b.kg==0,"second half");
  Grid.Temperature[0]=500;c.Sim200ms(1);
  Verify(c.HarvestPose(token,.5),"active work");
  c.CancelHarvest(token);
  Verify(gradeCalls==0,"no grade until completion");
  Assets.Missing=true;
  Verify(!c.TryHarvest(token) && gradeCalls==1 && c.Mature,"no product");
  c=Load(c);Assets.Missing=false;
  Verify(Bind(),"rebind");
  Util.OnActive=()=>Verify(!c.TryHarvest(token) && !c.Begin(false),"reentry");
  Verify(c.TryHarvest(token) && gradeCalls==1 && Util.Outputs==1 && !c.TryHarvest(token),"once");
  Verify(latest.Temperature==310 && latest.Light==250 && latest.Pressure==2,"growth weighting");
  Verify(Util.Last.id=="PuddingSlimeCrystal5" && Util.Last.pe.Mass==10,"drop");
  Util.OnActive=null;
  a.kg=7;b.kg=3;
  Verify(c.Begin(false),"repeat");
  a.OnConsume=()=>{b.kg=0;};
  c.Sim200ms(5);
  Verify(c.Progress==0 && a.kg==3.5,"partial");
  a.OnConsume=null;b.kg=3;c=Load(c);Verify(Bind(),"rebind partial");
  c.Sim200ms(5);
  Verify(c.Progress==.5 && a.kg==3.5 && b.kg==1.5,"restore partial");
  c.Sim200ms(5);
  Verify(c.Mature && !c.TryHarvest(token) && c.TryHarvest(c.Ticket),"ticket");
  for(int i=1;i<=6;i++)
  {
   chosen=i;
   a.items[0].id="PuddingRoyalGel";
   a.kg=7;b.kg=3;
   Verify(Bind(true) && c.Begin(true),"royal begin");
   for(int j=0;j<55;j++)c.Sim200ms(.2f);
   Verify(c.Mature,"rounding progress="+c.Progress.ToString("R")+" gel="+a.kg+" fluid="+b.kg);
   Verify(c.TryHarvest(c.Ticket) && Util.Last.id=="PuddingRoyalCrystal"+i,"all grades");
  }
  for(int i=1;i<=240;i++)
  {
   gel=i>120?7.1141f:7;feed=i>120?3.1333f:3;
   a.kg=7+i;b.kg=3+i;
   Verify(Bind(true) && c.Begin(true),"oversupply");
   for(int j=0;j<55;j++)c.Sim200ms(.2f);
   Verify(c.Mature,"rounding excess progress="+c.Progress.ToString("R")+" gel="+a.kg+" fluid="+b.kg);
   Verify(Math.Abs((7+i-a.kg)-gel)<(7+i)*3e-7 && Math.Abs((3+i-b.kg)-feed)<(3+i)*3e-7,"actual debit");
   Verify(c.TryHarvest(c.Ticket),"oversupply harvest");
  }
  Console.WriteLine("PASS "+checks+" controller checks with simulated storage and restored serialized fields.");
 }
 public static int Main(){try{new BedTests().Run();return 0;}catch(Exception e){Console.WriteLine(e.Message);return 1;}}
}
