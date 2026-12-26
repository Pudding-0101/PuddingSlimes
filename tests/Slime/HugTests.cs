// Compile with src/SlimeHug.cs. Stop() and the end of an animation queue are
// different engine events. These doubles let tests deliver them in either order.
using System;
using System.Collections.Generic;
using Pudding.Slimes;
using UnityEngine;
using Klei.AI;

namespace UnityEngine {
    struct Vector3 {
        public float x,y,z;
        public static Vector3 zero=>default;
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3{x=a.x+b.x,y=a.y+b.y,z=a.z+b.z};
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3{x=a.x-b.x,y=a.y-b.y,z=a.z-b.z};
    }
    class GameObject {
        public int cell=12, tag=-1;
        public bool HasTag(int t)=>tag==t;
        public readonly Vector3 pos;
        readonly Dictionary<Type,object> parts=new Dictionary<Type,object>();
        public GameObject(float x,float z){pos=new Vector3{x=x,y=4,z=z};}
        public T Add<T>(T value){parts.Add(typeof(T),value);return value;}
        public T GetComponent<T>() where T:class=>parts.TryGetValue(typeof(T),out var value)?(T)value:null;
        public T GetSMI<T>() where T:class=>GetComponent<T>();
    }
}
namespace Klei.AI {
    class Effects {
        public readonly List<string> applied=new List<string>();
        public void Add(string name,bool save){if(!save) throw new Exception(); applied.Add(name);}
    }
}
class GameClock {public static GameClock Instance=new GameClock(); public float GetTime()=>1f;}
class GameTags {public const int Dead=1,Dying=2,PreventChoreInterruption=3;}
enum NavType {Floor,Ladder}
class IdleChore {}
class ChoreConsumer {
    public ChoreConsumer choreDriver=>this;
    public object current=new IdleChore();
    public object GetCurrentChore()=>current;
}
class KAnim { public enum PlayMode {Loop} }
class ReactionMonitor {
    public class Instance {
        public GameObject who;
        public bool busy,deny;
        public bool IsReacting()=>busy;
        public bool TryReact(Reactable h,float t){
            if(deny || !h.InternalCanBegin(who,null)) return false;
            h.Begin(who);return true;
        }
    }
}
enum ObjectLayer {Minion}
enum GameHashes {AnimQueueComplete}
static class Grid {
    public static int PosToCell(GameObject o)=>o.cell;
    public static bool IsValidCell(int cell)=>cell>=0;
}
class Db {public static Db Get()=>new Db();public Db ChoreTypes=>this;public int Hug=>1;}
class KAnimFile {}
static class Assets {
    public static KAnimFile GetAnim(string name)=>new KAnimFile();
    public static bool TryGetAnim(string name,out KAnimFile file){file=GetAnim(name);return true;}
}
struct HashedString {
    public string name;
    public static implicit operator HashedString(string s)=>new HashedString{name=s};
}
class Facing {
    bool left;
    public void SetFacing(bool flip){left=flip;}
    public bool GetFacing()=>left;
}
class Listener {
    public Action<object> complete;
    public int Subscribe(int hash,Action<object> callback){
        if(hash!=(int)GameHashes.AnimQueueComplete || complete!=null) throw new Exception("double subscription");
        complete=callback;return 1;
    }
    public void Unsubscribe(ref int id){if(id!=1)throw new Exception("duplicate detach");complete=null;id=-1;}
}
class Navigator:Listener {
    public class ActiveTransition {}
    public bool moving;
    public NavType CurrentNavType=NavType.Floor;
    public bool IsMoving()=>moving;
}
class SlimeJoy:Listener {
    public const string DessertHug="PuddingDessertHug";
    public bool IsDessert,Available=true,RanchBusy;
    public bool CanStartHug=>Available&&!RanchBusy;
    public int gifts;
    public bool Finish(){gifts++;Available=false;return true;}
}
class KBatchedAnimController {
    public class Clip {public string name;}
    public Clip CurrentAnim;
    public Vector3 Offset;
    public GameObject host;
    public Listener events;
    public Vector3 PositionIncludingOffset=>host.pos+Offset;
    public int overrides;
    public bool stopped;
    readonly Queue<string> queued=new Queue<string>();
    public void Play(string anim,KAnim.PlayMode mode=KAnim.PlayMode.Loop){queued.Clear();CurrentAnim=new Clip{name=anim};stopped=false;}
    public void Queue(string anim)=>queued.Enqueue(anim);
    public void Stop(){stopped=true;queued.Clear();}
    public bool IsStopped()=>stopped;
    public void TriggerStop(){
        if(queued.Count>0){CurrentAnim.name=queued.Dequeue();return;}
        Stop();events.complete?.Invoke(null);
    }
    public void AddAnimOverrides(KAnimFile file){overrides++;}
    public void RemoveAnimOverrides(KAnimFile file){overrides--;}
}
class AnimInterruptMonitor {
    public class Instance {
        public HashedString[] anims;
        public KBatchedAnimController view;
        public bool blocked;
        public void PlayAnimSequence(HashedString[] list){
            anims=list;if(blocked)return;
            view.Play(list[0].name);view.Queue(list[1].name);view.Queue(list[2].name);
        }
    }
}
abstract class Reactable {
    protected GameObject gameObject,reactor;
    protected Reactable(GameObject go,string id,int chore,int w,int h,bool follow,float a,float b,float c,float d,ObjectLayer layer){gameObject=go;}
    public void Begin(GameObject who){reactor=who;InternalBegin();}
    public void End(){InternalEnd();if(reactor!=null){InternalEnd();reactor=null;}}
    public void Cleanup(){End();InternalCleanup();}
    public abstract void Update(float dt);
    public abstract bool InternalCanBegin(GameObject who,Navigator.ActiveTransition t);
    protected abstract void InternalBegin();
    protected abstract void InternalEnd();
    protected abstract void InternalCleanup();
}
static class HugTests {
    static int n;
    static void Check(bool success,string label){if(!success)throw new Exception(label);n++;}
    sealed class Pair {
        internal readonly GameObject s=new GameObject(4.42f,-24),d=new GameObject(4.5f,-25);
        internal readonly SlimeJoy owner=new SlimeJoy();
        internal readonly SlimeHug hug;
        internal readonly KBatchedAnimController slime,worker;
        internal readonly AnimInterruptMonitor.Instance monitor;
        internal readonly Navigator walk;
        internal readonly Effects effects;
        internal Pair(bool left=false,bool dessert=false){
            s.Add(new Navigator());s.Add(new Facing());owner.IsDessert=dessert;
            walk=d.Add(new Navigator{moving=true});d.Add(new Facing()).SetFacing(left);
            effects=d.Add(new Effects());
            slime=s.Add(new KBatchedAnimController{host=s,events=owner,Offset=new Vector3{y=-.07f}});
            worker=d.Add(new KBatchedAnimController{host=d,events=walk});
            monitor=s.Add(new AnimInterruptMonitor.Instance{view=slime});
            hug=new SlimeHug(s,owner);
        }
        internal void Start(){
            Check(hug.InternalCanBegin(d,null),"same-cell pass");
            hug.Begin(d);
            Check(s.GetComponent<Facing>().GetFacing()==d.GetComponent<Facing>().GetFacing(),"first-frame facing");
            Check(!hug.InternalCanBegin(d,null),"no second duplicant");
            Check(slime.CurrentAnim.name=="hug_pre" && worker.CurrentAnim.name=="hug_dupe_pre","start together");
            Check(Math.Abs(slime.PositionIncludingOffset.x-worker.PositionIncludingOffset.x)<.0001f &&
                Math.Abs(slime.PositionIncludingOffset.y-worker.PositionIncludingOffset.y)<.0001f,"foot alignment");
        }
        internal void Step(){slime.TriggerStop();worker.TriggerStop();hug.Update(.2f);}
        internal void End(int expected,float y=-.07f){
            hug.Cleanup();hug.Cleanup();
            Check(worker.overrides==0 && owner.complete==null && walk.complete==null,"balanced cleanup");
            Check(Math.Abs(slime.Offset.x)<.0001f && Math.Abs(slime.Offset.y-y)<.0001f && slime.Offset.z==0,"owned offset removed");
            Check(effects.applied.Count==expected && owner.gifts==expected,"one reward only on success");
            if(expected>0)Check(effects.applied[0]==(owner.IsDessert?SlimeJoy.DessertHug:"Hugged"),"effect identity");
        }
    }
    static void Main(){
        foreach(bool left in new[]{false,true})foreach(bool dessert in new[]{false,true})foreach(bool first in new[]{false,true}){
            var p=new Pair(left,dessert);p.Start();p.Step();p.Step();
            Check(p.worker.CurrentAnim.name=="hug_dupe_pst" && p.slime.CurrentAnim.name=="hug_pst","one middle clip");
            var a=first?p.worker:p.slime;var b=first?p.slime:p.worker;
            a.TriggerStop();a.events.complete?.Invoke(null);p.hug.Update(.03f);
            Check(p.owner.gifts==0,"wait for both");
            b.TriggerStop();p.hug.Update(.03f);p.End(1);
        }
        for(int stage=0;stage<3;stage++)foreach(bool worker in new[]{false,true}){
            var p=new Pair();p.Start();
            for(int i=0;i<stage;i++)p.Step();
            var actor=worker?p.worker:p.slime;
            actor.Stop();actor.Play("fall");
            p.hug.Update(.2f);p.End(0);
            Check(actor.CurrentAnim.name=="fall","do not replace an interrupt");
        }
        var booked=new Pair();booked.owner.RanchBusy=true;
        Check(!booked.hug.InternalCanBegin(booked.d,null),"skip moving duplicant during ranching");
        booked.owner.RanchBusy=false;booked.Start();booked.owner.RanchBusy=true;
        booked.Step();booked.Step();booked.Step();booked.End(1);
        var q=new Pair();q.d.cell++;Check(!q.hug.InternalCanBegin(q.d,null),"different cell");
        q.d.cell--;q.s.GetComponent<Navigator>().moving=true;
        Check(!q.hug.InternalCanBegin(q.d,null),"no mid-jump grab");
        q=new Pair();q.monitor.blocked=true;q.hug.Begin(q.d);q.hug.Update(.2f);q.End(0);
        Check(q.monitor.anims==null && q.worker.CurrentAnim==null,"no orphan queue after refused start");
        q=new Pair();q.Start();q.hug.Update(10.01f);q.End(0);
        q=new Pair();q.Start();q.s.cell++;q.hug.Update(.2f);q.End(0);
        q=new Pair();q.Start();q.owner.Available=false;q.hug.Update(.2f);q.End(0);
        q=new Pair();q.Start();q.slime.Offset+=new Vector3{y=.02f};q.hug.Update(.1f);q.End(0,-.05f);
        var idle=new Pair(); idle.worker.Play("idle_default");idle.walk.moving=false;
        var chores=idle.d.Add(new ChoreConsumer());
        var rx=idle.d.Add(new ReactionMonitor.Instance{who=idle.d});
        Check(!idle.hug.InternalCanBegin(idle.d,null),"no unauthorised stationary entry");
        idle.owner.RanchBusy=true;Check(!idle.hug.TryIdle(idle.d),"skip idle duplicant during ranching");idle.owner.RanchBusy=false;
        rx.busy=true;Check(!idle.hug.TryIdle(idle.d),"already reacting");rx.busy=false;
        rx.deny=true;Check(!idle.hug.TryIdle(idle.d),"priority refusal");rx.deny=false;
        Check(!idle.hug.InternalCanBegin(idle.d,null),"no stale candidate");
        idle.d.cell++;Check(!idle.hug.TryIdle(idle.d),"adjacent");idle.d.cell--;
        foreach(int tag in new[]{1,2,3}){idle.d.tag=tag;Check(!idle.hug.TryIdle(idle.d),"blocked");}
        idle.d.tag=-1;
        idle.walk.CurrentNavType=NavType.Ladder;Check(!idle.hug.TryIdle(idle.d),"ladder");
        idle.walk.CurrentNavType=NavType.Floor;
        chores.current=new object();Check(!idle.hug.TryIdle(idle.d),"busy chore");
        chores.current=new IdleChore();
        idle.worker.Play("sleep");Check(!idle.hug.TryIdle(idle.d),"nonidle animation");
        idle.worker.Play("idle_default");Check(idle.hug.TryIdle(idle.d),"stationary start");
        Check(!idle.hug.TryIdle(idle.d),"no duplicate");
        idle.Step();idle.Step();idle.Step();idle.End(1);
        Check(idle.worker.CurrentAnim.name=="idle_default","idle restored");
        idle=new Pair();idle.worker.Play("idle_default");idle.walk.moving=false;
        idle.d.Add(new ChoreConsumer());idle.d.Add(new ReactionMonitor.Instance{who=idle.d});
        Check(idle.hug.TryIdle(idle.d),"new idle");
        idle.walk.moving=true;idle.worker.Play("walk");idle.hug.Update(.2f);idle.End(0);
        Check(idle.worker.CurrentAnim.name=="walk","do not replace move");
        Console.WriteLine("PASS "+n+" hug checks (real reaction, simulated animation queues and actors)");
    }
}
