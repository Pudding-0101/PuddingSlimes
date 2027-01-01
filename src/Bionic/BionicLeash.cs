using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Only explicit assignments establish a work center. Ignore legacy automatic bindings.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class BionicLeash : KMonoBehaviour, ISim200ms
    {
        [Serialize] private Ref<KPrefabID> assignedPost;
        [Serialize] private bool warned;
        // A player power switch is independent of low charge, automatic sleep and alerts.
        [Serialize] private bool manualShutdown;
        internal bool PoweredOff=>manualShutdown;
        internal void SetPoweredOff(bool off){
            if(manualShutdown==off)return;
            manualShutdown=off;
            if(off){
                motion.StopAction(false);
                ReleaseJob();
                ClearCrops();
                ReleaseDoors(Grid.PosToCell(gameObject));
                var post=Home;
                if(post!=null){
                    post.LeaveLine(this);
                    // Release the physical plug only. Keep membership and both inventories.
                    post.ReleaseForDismantle(GetComponent<BionicSlots>());
                }
            }
            waitingCell=-1;battery.InDockQueue=false;battery.WaitingForRoom=false;
            returning=false;idleAtPost=false;pause=0;redRetry=0;replan=false;
            Clear();
        }
        private Notification notice;
        private Notifier notifier;
        private BionicCharge battery;
        private BionicMotion motion;
        private int tier,anchor,start,world,width;
        private float retry;
        private readonly Queue<int> open=new Queue<int>();
        private readonly Dictionary<int,int> parent=new Dictionary<int,int>();
        private readonly Stack<int> path=new Stack<int>();
        private bool searching;
        internal bool BlockWork {get;private set;}
        protected override void OnSpawn()
        {
            base.OnSpawn();
            tier=BionicParts.Tier(gameObject.PrefabID());
            NormalizeSave();
            battery=GetComponent<BionicCharge>();
            motion=GetComponent<BionicMotion>();
            notifier=gameObject.AddOrGet<Notifier>();
            width=Grid.WidthInCells;
        }
        internal bool InReach(int target)
        {
            var key=assignedPost?.Get();
            if(key==null) return false;
            int home=Grid.PosToCell(key.gameObject);
            return Grid.IsValidCell(home) && Grid.AreCellsInSameWorld(home,target) &&
                BionicRange.Inside(tier,target%width-home%width,target/width-home/width);
        }
        internal BionicCharger Home=>assignedPost?.Get()?.GetComponent<BionicCharger>();
        internal void Assign(BionicCharger post)
        {
            var previous=Home;
            if(previous!=null && previous==post)return;
            if(post!=null){
                int here=Grid.PosToCell(gameObject),there=Grid.PosToCell(post.gameObject);
                if(!Grid.IsValidCell(here) || !Grid.IsValidCell(there) || !Grid.AreCellsInSameWorld(here,there))return;
                if(!post.Admit(this))return;
            }
            ClearCrops();
            ReleaseDoors();
            if(previous!=null){
                previous.Forget(this);
                previous.ReleaseForDismantle(GetComponent<BionicSlots>());
            }
            battery.InDockQueue=false;waitingCell=-1;
            if(motion.Busy || motion.Moving)motion.StopAction(true);
            ReleaseJob();
            Clear();
            battery.WaitingForRoom=false;
            pause=0;returning=false;idleAtPost=false;replan=false;
            skillAnchor=-1;
            assignedPost=post==null?null:new Ref<KPrefabID>(post.GetComponent<KPrefabID>());
            anchor=post==null?-1:Grid.PosToCell(post.gameObject);
        }
        void Alert(bool sound)
        {
            if(notice!=null) return;
            notice=new Notification(Pick("有一只仿生史莱姆罢工了！","A Bionic Slime is on strike!"),NotificationType.BadMinor,
                (list,data)=>Pick("无法返回充电站，已原地休眠。点击定位，恢复通路或将它搬回充电站。","Cannot return to the charging area. Restore access or carry the sleeping unit back to its station."),
                expires:false,click_focus:transform,clear_on_click:false,show_dismiss_button:false);
            notice.playSound=sound;
            notifier.Add(notice);
        }
        void Strand(){
            ReleaseJob();
            idleAtPost=false;
            BlockWork=true;
            battery.Stranded=true;
            Alert(!warned);
            warned=true;
            retry=5;
        }
        void RemoveNotice()
        {
            if(notice!=null && notifier!=null) notifier.Remove(notice);
            notice=null;
        }
        protected override void OnCleanUp(){ReleaseDoors();ClearCrops();if(Home!=null)Home.Forget(this);ReleaseJob(); RemoveNotice(); base.OnCleanUp();}
        void ResetPath(){searching=false;open.Clear();parent.Clear();path.Clear();}
        void Clear()
        {
            RemoveNotice();
            warned=false;
            retry=0;
            BlockWork=false;
            ResetPath();
            battery.Stranded=false;
        }
        bool Inside(int cell)=>BionicRange.Inside(tier,cell%width-anchor%width,cell/width-anchor/width);
        bool Supported(int c)
        {
            int below=c-width;
            return (tier>=3 && Grid.HasLadder[c]) ||
                (Grid.IsValidCell(below) && Grid.WorldIdx[below]==world && (Grid.FakeFloor[below] || (Grid.Solid[below] && !Grid.HasDoor[below])));
        }
        bool Edge(int c,int next,List<Door> touched=null)
        {
            if(!Pass(c,-1,touched) || !Pass(next,c,touched) || !Supported(c) || !Supported(next)) return false;
            int x=c%width-anchor%width,y=c/width-anchor/width;
            int dx=next%width-c%width,dy=next/width-c/width;
            if(dx==0 && (dy==2 || dy==-2))return ThroughHatch(c,next,touched);
            // A two-cell hop is legal only over an unsupported, unobstructed cell.
            if(dx==2 || dx==-2){
                int gap=c+dx/2;
                if(dy!=0 || !Pass(gap,c,touched) || Supported(gap) ||
                    !Pass(c+width,c,touched) || !Pass(gap+width,c,touched) || !Pass(next+width,c,touched))return false;
            }
            bool climb=dx==0 && (Grid.HasLadder[c] || Grid.HasLadder[next]);
            if(dx==0 && !climb) return false;
            if(Inside(c) ? !BionicRange.Step(tier,x,y,x+dx,y+dy,climb) : !BionicReturn.ReturnStep(tier,x,y,x+dx,y+dy,climb)) return false;
            // A step sweeps the cell above the lower end. Project the movement
            // onto that cell so the door sees both axes, even when descending
            // from a tile level with the hatch or rising next to an upright door.
            if(dx!=0 && dy!=0){
                int corner=dy>0?c+width:next+width;
                if(!Pass(corner,corner-(next-c),touched))return false;
            }
            return true;
        }
        // Explore builds a tree rooted at the original job search cell.
        // Recheck both branches without running a new flood fill every work tick.
        bool BranchOpen(int at,bool forward=false)
        {
            while(parent.TryGetValue(at,out int prev)){
                if(prev==at)return true;
                if(forward?!Edge(prev,at):!Edge(at,prev))return false;
                at=prev;
            }
            return false;
        }
        bool CheckJobRoute(int c)
        {
            if(BranchOpen(c) && BranchOpen(anchor,true))return true;
            ExploreDelivery(c,stand);
            if(!parent.ContainsKey(anchor)){Strand();return false;}
            if(!parent.ContainsKey(stand)){
                if(carryingInput || carryingFertilizer)NextDrop(c);else ReleaseJob();
                return false;
            }
            Route(stand);
            return true;
        }
        ReturnPath Find(int c)
        {
            if(c!=start){ResetPath();start=c;}
            if(path.Count>0) return ReturnPath.Found;
            if(!searching){
                searching=true;parent[c]=c;open.Enqueue(c);
            }
            // An unfinished search is not a failed search.
            for(int n=0;n<128 && open.Count>0;n++){
                int at=open.Dequeue();
                for(int dy=-1;dy<=1;dy++) for(int dx=dy==0?-2:-1;dx<=(dy==0?2:1);dx++){
                    int next=Neighbor(at,dx,dy);
                    if(parent.ContainsKey(next) || !Edge(at,next)) continue;
                    parent[next]=at;
                    if(next==anchor){
                        for(int k=next;k!=c;k=parent[k]) path.Push(k);
                        searching=false;open.Clear();parent.Clear();
                        return ReturnPath.Found;
                    }
                    open.Enqueue(next);
                }
            }
            if(open.Count>0) return ReturnPath.Pending;
            ResetPath();
            return ReturnPath.Unreachable;
        }
        public void Sim200ms(float dt)
        {
            if(heldDoors.Count>0 && !motion.Moving)
                ReleaseDoors(battery.InTransit || gameObject.HasTag(GameTags.Stored)?-1:Grid.PosToCell(gameObject));
            if(battery.InTransit){
                if(Home!=null)Home.LeaveLine(this);
                battery.InDockQueue=false;battery.WaitingForRoom=false;
                if(kind>=0 || path.Count>0 || searching)ReleaseJob();
                if(BlockWork || warned || battery.Stranded)Clear();
                return;
            }
            if(GameComps.Gravities.Has(gameObject)){
                ReleaseJob();
                return;
            }
            CheckProgress(dt);
            if(motion.Moving) return;
            if(battery.WaitingForRoom && (assignedPost?.Get()==null || gameObject.HasTag(GameTags.Stored) ||
                (Grid.PosToCell(gameObject)!=waitingCell && Grid.PosToCell(gameObject)!=Grid.PosToCell(assignedPost.Get().gameObject))))battery.WaitingForRoom=false;
            if(gameObject.HasTag(GameTags.Stored)){
                if(Home!=null)Home.LeaveLine(this);
                battery.InDockQueue=false;ReleaseJob();return;
            }
            if(tier==4 && PilotTick(dt))return;
            if(assignedPost==null)return;
            var key=assignedPost.Get();
            if(key==null){Assign(null);return;}
            var charger=key.GetComponent<BionicCharger>();
            if(charger==null || !charger.Admit(this)){Assign(null);return;}
            // Restore the assigned slot after loading, but never let alerts start this unit.
            if(PoweredOff)return;
            int c=Grid.PosToCell(gameObject),home=Grid.PosToCell(key.gameObject);
            if(!Grid.IsValidCell(c) || !Grid.IsValidCell(home)) return;
            if(home!=anchor || world!=Grid.WorldIdx[c]){
                ResetPath();anchor=home;world=Grid.WorldIdx[c];retry=0;
            }
            bool same=Grid.WorldIdx[home]==world;
            if(!same || (c!=home && !(c==waitingCell && RearSlot(c)) && (System.Math.Abs(c%width-home%width)>1 || System.Math.Abs(c/width-home/width)>1 || !Edge(c,home)))){
                charger.LeaveLine(this);
                battery.InDockQueue=false;battery.WaitingForRoom=false;waitingCell=-1;
            }
            if(same && Inside(c)){
                if(c!=home && (!battery.HasEnergy || warned || battery.Stranded)){
                    if((retry-=dt)>0)return;
                    Explore(c);
                    if(!battery.HasEnergy || !parent.ContainsKey(home)){Strand();return;}
                }
                if(BlockWork || warned || battery.Stranded)Clear();
                if(kind>=0 && c!=home && battery.Visible && !CheckJobRoute(c))return;
                RunCycle(c,dt);return;
            }
            if(!BlockWork) ReleaseJob();
            BlockWork=true;
            if(retry>0){retry-=dt;return;}
            if(same && !Supported(c) && GameComps.Fallers.Has(gameObject)) return;
            var result=same && battery.HasEnergy ? Find(c):ReturnPath.Unreachable;
            var mode=BionicReturn.Tick(false,result,battery.HasEnergy,ref warned,out bool signal);
            if(mode==ReturnMode.Checking) return;
            if(mode==ReturnMode.Sleeping){
                Alert(signal);
                battery.Stranded=true;
                retry=5;
                return;
            }
            int next=path.Peek();
            if(!Edge(c,next)){ResetPath();return;}
            if(warned){RemoveNotice();warned=false;}
            battery.Stranded=false;
            if(!battery.ReadyToMove) return;
            motion.BeginStep(c,next,GetComponent<BionicCargo>().Loaded);
        }
        internal bool CanLand(int from,int next,List<Door> touched=null)
        {
            var post=assignedPost?.Get();
            return (piloting || post!=null && Grid.PosToCell(post.gameObject)==anchor) && path.Count>0 &&
                path.Peek()==next && start==from && Edge(from,next,touched);
        }
        internal void Land(int from,int next)
        {
            if(!CanLand(from,next)) return;
            if(GameComps.Fallers.Has(gameObject)) GameComps.Fallers.Remove(gameObject);
            var pos=Grid.CellToPosCBC(next,Grid.SceneLayer.Creatures);
            transform.SetPosition(pos);
            ReleaseDoors(next);
            path.Pop();start=next;
            float seconds=BionicActions.Duration(next%width-from%width,next/width-from/width);
            CountTravel(seconds);
            battery.Travel(seconds);
            if(!Grid.HasLadder[next] && !GameComps.Fallers.Has(gameObject)) GameComps.Fallers.Add(gameObject,Vector2.zero);
            if(BlockWork && Inside(next))Clear();
        }
    }
}
