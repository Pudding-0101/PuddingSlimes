using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed class StarPassenger:Workable,ISim200ms
    {
        StarLink link;
        Ownable owner;
        TreeFilterable allowed;
        Chore task;
        MinionIdentity passenger;
        bool finishing;
        [Serialize] bool animalTransport;
        // Keep all arrivals protected until they leave this portal, even across saves.
        [Serialize] List<Ref<KPrefabID>> arrivals=new List<Ref<KPrefabID>>();
        static StatusItem animalState;
        internal static string AnimalButton()=>Pick("是否启用动物输送","Enable Animal Transport");
        string AnimalLabel(){
            if(!animalTransport)return Pick("动物输送 · 已关闭","Animal Transport · Off");
            int count=allowed?.AcceptedTags.Count??0;
            return count==0?Pick("动物输送 · 请在「动物」页勾选种类","Animal Transport · Select types in Critters"):
                Fmt("动物输送 · 允许 {0} 种","Animal Transport · {0} types allowed",count);
        }
        string AnimalTip()=>AnimalLabel()+"\n"+Pick("在「动物」页勾选本端允许送出的种类。未勾选则不输送。每次一只，两端共用 60 秒冷却。复制人优先。刚到达的小动物须先离开门区，再次进入才会被输送。",
            "Select outgoing types in Critters. An empty selection sends none. Both ends share a 60 s cooldown. Duplicants have priority. Arrivals must leave and re-enter before they can be sent again.");
        protected override void OnPrefabInit(){
            base.OnPrefabInit();
            requireMinionToWork=true;
            resetProgressOnStop=true;
            lightEfficiencyBonus=false;
            SetOffsets(new[]{new CellOffset(0,0)});
            workAnims=new HashedString[]{"sending_pre","sending_loop"};
            workingPstComplete=new HashedString[]{"sending_pst"};
            workingPstFailed=new HashedString[]{"idle_loop"};
            synchronizeAnims=false;
        }
        protected override void OnSpawn(){
            base.OnSpawn();
            link=GetComponent<StarLink>();
            owner=GetComponent<Ownable>();
            allowed=GetComponent<TreeFilterable>();
            owner.SetCanBeAssigned(true);
            if(arrivals==null)arrivals=new List<Ref<KPrefabID>>();
            if(animalState==null){
                animalState=new StatusItem("PuddingAnimalTransport",AnimalButton(),"","",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                animalState.resolveStringCallback=(_,o)=>((StarPassenger)o).AnimalLabel();
                animalState.resolveTooltipCallback=(_,o)=>((StarPassenger)o).AnimalTip();
            }
            GetComponent<KSelectable>().AddStatusItem(animalState,this);
            Subscribe((int)GameHashes.RefreshUserMenu,Menu);
        }
        protected override void OnCleanUp(){
            Invalidate();
            base.OnCleanUp();
        }
        internal void ClearSelection(){if(owner!=null)owner.Unassign();}
        internal void Invalidate(){
            var old=task;task=null;passenger=null;
            if(old!=null && old.IsValid())old.Cancel("Interstellar link changed");
        }
        static bool Living(GameObject o)=>o!=null && o.activeInHierarchy && !o.HasTag(GameTags.Dead) &&
            !o.HasTag(GameTags.Dying) && !o.HasTag(GameTags.Stored) && !o.HasTag(GameTags.Creatures.Bagged);
        MinionIdentity Selected(){
            if(owner.assignee is MinionAssignablesProxy proxy){
                var go=proxy.GetTargetGameObject();
                return go==null?null:go.GetComponent<MinionIdentity>();
            }
            return owner.assignee as MinionIdentity;
        }
        bool Clear(){
            if(link==null || !link.Ready)return false;
            int cell=link.Peer.Cell,above=Grid.CellAbove(cell);
            return Grid.IsValidCell(cell) && Grid.IsValidCell(above) && !Grid.Solid[cell] && !Grid.Solid[above] &&
                Grid.Solid[Grid.CellBelow(cell)];
        }
        public void Sim200ms(float dt){
            for(int i=arrivals.Count-1;i>=0;i--){
                var id=arrivals[i]?.Get();
                if(id==null || !InFootprint(id))arrivals.RemoveAt(i);
            }
            if(finishing)return;
            if(owner.assignee==null){
                if(task!=null || passenger!=null)Invalidate();
                if(animalTransport && allowed!=null && allowed.AcceptedTags.Count>0 && worker==null && Clear()){
                    var other=link.Peer.GetComponent<StarPassenger>();
                    if(other!=null && other.owner!=null && other.owner.assignee==null &&
                        !other.finishing && other.worker==null)SendNext(other);
                }
                return;
            }
            var who=Selected();
            if(!Clear() || who==null || !Living(who.gameObject) || who.GetMyWorldId()!=this.GetMyWorldId()){
                Invalidate();return;
            }
            if(passenger!=who)Invalidate();
            if(task!=null || worker!=null)return;
            passenger=who;
            SetWorkTime(2f);
            task=new WorkChore<StarPassenger>(Db.Get().ChoreTypes.Migrate,this,who.GetComponent<ChoreProvider>(),
                on_end:c=>{if(task==c)task=null;},ignore_schedule_block:true,
                override_anims:Assets.GetAnim("anim_interacts_warp_portal_sender_kanim"),
                allow_prioritization:false,priority_class:PriorityScreen.PriorityClass.high);
        }
        protected override void OnCompleteWork(WorkerBase w){
            if(!Clear() || passenger==null || w.gameObject!=passenger.gameObject || finishing)return;
            finishing=true;
            StartCoroutine(Arrive(passenger,link.Peer));
        }
        System.Collections.IEnumerator Arrive(MinionIdentity who,StarLink dest){
            yield return SequenceUtil.WaitForEndOfFrame;
            finishing=false;
            if(!Clear() || dest!=link.Peer || who==null || who!=passenger || who!=Selected() ||
                !Living(who.gameObject) || Grid.PosToCell(who)!=link.Cell)yield break;
            int from=who.GetMyWorldId(),to=dest.GetMyWorldId();
            owner.Unassign();
            link.Transit();
            who.GetComponent<Navigator>()?.Stop();
            who.transform.SetPosition(Grid.CellToPos(dest.Cell,CellAlignment.Bottom,Grid.SceneLayer.Move));
            ClusterManager.Instance.MigrateMinion(who,to,from);
            who.GetComponent<Navigator>()?.UpdateProbe(true);
            if(ClusterManager.Instance.activeWorldId==from)
                GameUtil.FocusCameraOnWorld(to,Grid.CellToPos(dest.Cell));
        }
        bool InFootprint(KPrefabID id){
            int cell=Grid.PosToCell(id);
            return Grid.IsValidCell(cell) && Grid.Objects[cell,(int)ObjectLayer.Building]==gameObject;
        }
        bool Arrived(KPrefabID id){
            foreach(var saved in arrivals)if(saved?.Get()==id)return true;
            return false;
        }
        void Menu(object data){
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_follow",
                AnimalButton(),ToggleAnimals,tooltipText:AnimalTip()));
        }
        void ToggleAnimals(){
            animalTransport=!animalTransport;
            Game.Instance.userMenu.Refresh(gameObject);
        }
        // Only visit the 5 x 4 footprint when both ends are ready. No world-wide brain scan.
        void SendNext(StarPassenger other){
            for(int y=0;y<4;y++)for(int x=-2;x<=2;x++){
                int cell=Grid.OffsetCell(link.Cell,new CellOffset(x,y));
                if(!Grid.IsValidCell(cell))continue;
                var head=Grid.Objects[cell,(int)ObjectLayer.Pickupables];
                var node=head?head.GetComponent<Pickupable>()?.objectLayerListItem:null;
                while(node!=null){
                    var item=node.pickupable;
                    node=node.nextItem;
                    if(!item || item.storage || !item.TryGetComponent<CreatureBrain>(out var c) ||
                        !Living(c.gameObject) || c.GetComponent<MinionIdentity>()!=null)continue;
                    var id=c.GetComponent<KPrefabID>();
                    if(id==null || !allowed.ContainsTag(id.PrefabTag) || !InFootprint(id) || Arrived(id))continue;
                    Send(c,id,other);
                    return;
                }
            }
        }
        void Send(CreatureBrain c,KPrefabID id,StarPassenger other){
            int cell=link.Peer.Cell;
            other.arrivals.Add(new Ref<KPrefabID>(id));
            link.Transit();
            c.GetComponent<Navigator>()?.Stop();
            c.transform.SetPosition(Grid.CellToPos(cell,CellAlignment.Bottom,Grid.SceneLayer.Creatures));
            c.GetComponent<Navigator>()?.UpdateProbe(true);
            Game.BrainScheduler.PrioritizeBrain(c);
        }
    }
}
