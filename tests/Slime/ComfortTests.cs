using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Pudding.Slimes;
namespace HarmonyLib {
 public class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string s){}}
 public static class AccessTools {public static FieldInfo Field(Type t,string s)=>t.GetField(s);}
}
namespace KSerialization {public class Serialize:Attribute{}public class SerializationConfig:Attribute{public SerializationConfig(MemberSerialization s){}}public enum MemberSerialization{OptIn}}
namespace UnityEngine {
 public struct Vector3 { public int x,y; }
 public class Transform {public Vector3 p;public Vector3 GetPosition()=>p;}
 public class GameObject {
  public Transform transform=new Transform(); public bool activeInHierarchy=true,stored;public string id;
  public static implicit operator bool(GameObject g)=>g!=null;
  Dictionary<Type,object> parts=new Dictionary<Type,object>();
  public T Add<T>(T part) {parts[typeof(T)]=part;if(part is KMonoBehaviour b)b.gameObject=this;return part;}
  public T GetComponent<T>() where T:class=>parts.TryGetValue(typeof(T),out var p)?p as T:null;
  public bool TryGetComponent<T>(out T v) where T:class {v=GetComponent<T>();return v!=null;}
  public bool HasTag(string t)=>t=="stored"&&stored;
  public string PrefabID()=>id;
  public void DeleteObject(){activeInHierarchy=false;}
 }
}
public class KMonoBehaviour{
 public GameObject gameObject; public Transform transform=>gameObject.transform;
 public static implicit operator bool(KMonoBehaviour b)=>b!=null;
 public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
 protected virtual void OnSpawn(){} public void Spawn()=>OnSpawn();
}
public interface ISim1000ms{} public interface ISaveLoadable{}
public class GameTags {public const string Stored="stored",Dead="dead",Dying="dying";}
public class HashedString{}public enum NotificationType{Neutral}
public class StatusItem{
 public enum IconType{Info}
 public Func<string,object,string> resolveStringCallback,resolveTooltipCallback;
 public StatusItem(string a,string b,string c,string d,IconType e,NotificationType f,bool g,HashedString h,bool showWorldIcon){}
}
public class KSelectable {
 public StatusItem status;public Guid AddStatusItem(StatusItem s,object o){status=s;return Guid.NewGuid();}
 public Guid RemoveStatusItem(Guid g){status=null;return Guid.Empty;}
}
public class Pickupable:KMonoBehaviour{
 public bool absorbable;public Func<Pickupable,bool> CanAbsorb;
 public float reserved;public float UnreservedFetchAmount=>GetComponent<PrimaryElement>().Mass-reserved;
}
public class PrimaryElement {public float Mass,Temperature=305;}
public static class Grid {
 public static int[] LightIntensity=new int[32];public static int PosToCell(KMonoBehaviour c)=>PosToCell(c.gameObject);
 public static int PosToCell(GameObject g)=>g.transform.p.x;
 public static bool IsValidCell(int c)=>c>=0&&c<32;public static bool IsWorldValidCell(int c)=>IsValidCell(c);
 public static Vector3 PosToXY(Vector3 v)=>v;
}
public static class Goods{
 public static int count;public static string id;public static float mass,temp;
 public static void Drop(string s,Vector3 v,float kg,float t){id=s;mass=kg;count++;temp=t;}
}
public struct Extents{public int x,y,width,height;}
public class SapTree {
 public TargetParameter foodItem=new TargetParameter();
 public class TargetParameter{GameObject item;public GameObject Get(StatesInstance t)=>item;public void Set(GameObject o,StatesInstance t){item=o;}}
 public class StatesInstance{public SapTree sm=new SapTree();public Extents feedExtents=new Extents{x=2,y=0,width=4,height=1};}
}
public static class Util{public enum IterationInstruction{Continue,Halt}}
public class GameScenePartitioner{
 public static GameScenePartitioner Instance=new GameScenePartitioner();public int pickupablesLayer;public Pickupable pickup;
 public delegate Util.IterationInstruction Visitor<T>(object o,ref T state);
 public void VisitEntries<T>(Extents e,int layer,Visitor<T> v,ref T s){v(pickup,ref s);}
}
namespace Klei.AI {
 public class AttributeModifier{public float value;public AttributeModifier(string id,float value,string name){this.value=value;}}
 public class Mood{public string Id="Happiness";public float score;public void Add(AttributeModifier m)=>score+=m.value; public void Remove(AttributeModifier m)=>score-=m.value;}
}
public class CavityInfo {public Room room=new Room();}
public class Room{public string roomType="pen";}
public class Db{public static Db Get()=>new Db();public Db RoomTypes=>this;public string CreaturePen=>"pen";}
public class Game{public static Game Instance=new Game();public Game roomProber=>this;public CavityInfo[] rooms=new CavityInfo[32];public CavityInfo GetCavityForCell(int c)=>rooms[c];}
public class SaveGame {public static GameObject Instance=new GameObject();}
namespace Pudding.Slimes {
 public class QueenConfig{public const string ID="queen";}
 public class RoyalActor:KMonoBehaviour{}
 public class Delight{public int count;public void Request()=>count++;}
 public sealed partial class RoyalReunion:KMonoBehaviour{public List<RoyalActor> princesses=new List<RoyalActor>(),queens=new List<RoyalActor>();}
 public sealed partial class PrincessCare:KMonoBehaviour{public Klei.AI.Mood mood=new Klei.AI.Mood();public void Tick()=>UpdateFamily();}
}
class ComfortTests{
 static int n;static void Check(bool ok,string label){if(!ok)throw new Exception(label);n++;}
 static RainbowExposure Core(float kg){
  var g=new GameObject();g.transform.p.x=3;g.Add(new PrimaryElement{Mass=kg});g.Add(new KSelectable());
  GameScenePartitioner.Instance.pickup=g.Add(new Pickupable());var c=g.Add(new RainbowExposure());c.Spawn();return c;
 }
 static object Patch(Type t,string s,SapTree.StatesInstance tree)=>t.GetMethod(s,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{tree});
 static void Main(){
  var c=Core(1);Grid.LightIntensity[3]=106297;
  var ui=c.GetComponent<KSelectable>().status;
  for(int i=0;i<599;i++)c.Sim1000ms(1);
  Check(Goods.count==0&&ui.resolveStringCallback("",c).Contains("599/600"),"1kg at 106297 lux");
  Grid.LightIntensity[3]=99999;c.Sim1000ms(4);
  Check(Goods.count==0&&ui.resolveStringCallback("",c).Contains("光照不足"),"pause");
  Grid.LightIntensity[3]=100000;c.Sim1000ms(1);
  Check(Goods.count==1&&Goods.id=="PuddingStarlightCore"&&Goods.mass==1&&Goods.temp==305,"sun result");
  Check(!c.Exchange("other",default(Vector3)),"shared lock");
  var tree=new SapTree.StatesInstance();var slot=tree.sm.foodItem;
  c=Core(1);var ordinary=new GameObject();slot.Set(ordinary,tree);Patch(typeof(TreeFindCore),"Postfix",tree);
  Check(slot.Get(tree)==ordinary&&(bool)Patch(typeof(TreeEatCore),"Prefix",tree),"ordinary food");
  slot.Set(null,tree);Patch(typeof(TreeFindCore),"Postfix",tree);
  Check(slot.Get(tree)==c.gameObject&&!(bool)Patch(typeof(TreeFindCore),"Prefix",tree),"hold until bite");
  Check(!(bool)Patch(typeof(TreeEatCore),"Prefix",tree)&&Goods.id=="PuddingExperimentCore"&&Goods.mass==1&&slot.Get(tree)==null,"tree 1kg");
  c.Sim1000ms(600);Check(Goods.count==2,"tree prevents double conversion");
  c=Core(10);c.GetComponent<Pickupable>().reserved=3.5f;c.Sim1000ms(600);
  Check(Goods.mass==6.5f&&c.GetComponent<PrimaryElement>().Mass==3.5f&&!c.Available,"reserved remainder");
  c=Core(.99f);c.Sim1000ms(600);Check(!c.Available&&Goods.count==3,"underweight");
  c=Core(1);c.gameObject.stored=true;Check(!c.Available,"stored");
  c.gameObject.stored=false;c.transform.p.x=6;Patch(typeof(TreeFindCore),"Postfix",tree);Check(slot.Get(tree)==null,"out of range");
  var fam=SaveGame.Instance.Add(new RoyalReunion());var pen=new CavityInfo();
  PrincessCare Spawn(int x,bool queen){
   var g=new GameObject{id=queen?"queen":"princess"};g.transform.p.x=x;g.Add(new Delight());g.Add(new KSelectable());
   (queen?fam.queens:fam.princesses).Add(g.Add(new RoyalActor()));return g.Add(new PrincessCare());
  }
  var q=Spawn(1,true);var p=Spawn(20,false);var rooms=Game.Instance.rooms;
  rooms[1]=pen;rooms[20]=new CavityInfo();q.Tick();p.Tick();Check(q.mood.score==0&&p.mood.score==0,"separate pens");
  rooms[20]=pen;pen.room.roomType="other";q.Tick();p.Tick();Check(q.mood.score==0&&p.mood.score==0,"ordinary room");
  pen.room.roomType="pen";q.Tick();p.Tick();Check(q.mood.score==1&&p.mood.score==1,"both +1");
  Spawn(20,false);q.Tick();p.Tick();Check(q.mood.score==1&&q.GetComponent<Delight>().count==1,"no stacking or repeats");
  rooms[1]=null;q.Tick();p.Tick();Check(q.mood.score==0&&p.mood.score==0&&q.GetComponent<KSelectable>().status==null,"remove");
  rooms[1]=pen;q.Tick();p.Tick();Check(q.mood.score==1&&p.mood.score==1&&p.GetComponent<Delight>().count==2,"rejoin");
  Console.WriteLine("PASS "+n+" conversion and shared pen checks (production components, simulated game)");
 }
}
