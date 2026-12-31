using KSerialization;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // A separate prefab keeps old saves, stored freight and assignment refs
    // intact when there is already a building on the right of an old post.
    public sealed class BionicChargerConfig : BionicDockConfig
    {
        internal const string ID="PuddingBionicStation";
        public override BuildingDef CreateBuildingDef()=>Dock(ID,2,"pudding_bionic_station_kanim");
    }

    public sealed class LegacyBionicChargerConfig : BionicDockConfig
    {
        internal const string ID="PuddingBionicCharger";
        public override BuildingDef CreateBuildingDef(){
            var def=Dock(ID,1,"pudding_bionic_charger_kanim");
            def.ShowInBuildMenu=false;
            return def;
        }
    }

    public abstract class BionicDockConfig : IBuildingConfig
    {
        protected static BuildingDef Dock(string id,int width,string anim)
        {
            var b=BuildingTemplates.CreateBuildingDef(id,width,2,anim,30,30f,
                new[]{100f,25f},new[]{"RefinedMetal","Plastic"},1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            b.SceneLayer=b.ForegroundLayer=Grid.SceneLayer.BuildingBack;
            b.POIUnlockable=id==BionicChargerConfig.ID;
            b.RequiresPowerInput=true;
            b.EnergyConsumptionWhenActive=BionicRules.Watts;
            b.AudioCategory="Metal";
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            var receiver=go.AddOrGet<Storage>();
            receiver.capacityKg=BionicRules.DockCapacity;
            // The freight locker is a pickup source, like Sweepy's dock, not a delivery target.
            receiver.ignoreSourcePriority=true;
            receiver.showDescriptor=true;
            // Normal lockers omit food. Build a private list so crops and
            // ingredients can be selected here without changing vanilla bins.
            receiver.storageFilters=new System.Collections.Generic.List<Tag>(STORAGEFILTERS.STORAGE_LOCKERS_STANDARD);
            foreach(Tag tag in STORAGEFILTERS.FOOD)
                if(!receiver.storageFilters.Contains(tag))receiver.storageFilters.Add(tag);
            receiver.allowSettingOnlyFetchMarkedItems=false;
            receiver.fetchCategory=Storage.FetchCategory.StorageSweepOnly;
            receiver.allowClearable=true;
            receiver.showCapacityStatusItem=true;
            receiver.showInUI=true;
            receiver.allowItemRemoval=true;
            receiver.ShouldSaveItems=true;
            receiver.SetDefaultStoredItemModifiers(new System.Collections.Generic.List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
            go.AddOrGet<DropAllWorkable>();
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<StationMotion>();
            go.AddOrGet<BionicCharger>();
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag=TagManager.Create(BionicChargerConfig.ID);
            var tree=go.AddOrGet<TreeFilterable>();
            tree.showUserMenu=false; // Dedicated Storage tab, not a second tree in Config.
            tree.tintOnNoFiltersSet=false;
            tree.dropIncorrectOnFilterChange=false;
            tree.autoSelectStoredOnLoad=false;
            tree.preventAutoAddOnDiscovery=true;
            tree.filterByStorageCategoriesOnSpawn=false;
            tree.allResourceFilterLabelString=Pick("主动清扫 · 全部标准","Auto-collect · All standard");
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class BionicCharge : KMonoBehaviour,ISim200ms
    {
        [Serialize] private float joules=-1;
        internal bool Low=>BionicRules.ForceCharge(joules,Capacity);
        internal bool TopUp=>BionicRules.IdleCharge(joules,Capacity);
        internal bool Visible=>!InTransit && anim!=null && anim.TintColour.a>0;
        internal bool Charging=>source!=null;
        [Serialize] private bool asleep;
        [Serialize] internal bool Stranded;
        internal bool HasEnergy=>joules>0;
        private BionicMotion motion;
        private BionicLeash controller;
        private bool PoweredOff=>controller!=null && controller.PoweredOff;
        internal bool WaitingForRoom,InDockQueue;
        internal bool CanAnimate=>!PoweredOff && !InTransit && HasEnergy && !InDockQueue && !WaitingForRoom && !Stranded && source==null && face=="idle_loop";
        internal bool ReadyToMove=>CanAnimate && Visible && (motion==null || !motion.Busy);
        internal void Travel(float dt,bool idle=false)
        {
            if(!PoweredOff)joules=BionicRules.Drain(joules,Tier,dt,idle);
            UpdateFace();
        }
        private KBatchedAnimController anim;
        private BionicCharger source;
        private string face="idle_loop";
        private float blink;
        private bool preQueueFlip;
        private int idleChoice=-1;
        private static readonly System.Random blinkRandom=new System.Random();
        private void ScheduleBlink()=>blink=BionicRules.BlinkDelay((float)blinkRandom.NextDouble());
        internal void Disconnect(BionicCharger charger)
        {
            if(source!=charger) return;
            source=null;
            UpdateFace();
        }
        private void UpdateFace()
        {
            if(InTransit || anim==null || anim.TintColour.a==0) return;
            string next=PoweredOff?"sleep_loop":
                BionicRules.Face(source!=null && NeedsCharge,(Stranded || WaitingForRoom)?0:joules,InDockQueue);
            if(face==next) return;
            motion?.StopAction(false);
            anim.ClearQueue();
            if(face=="queue_loop")anim.FlipX=preQueueFlip;
            if(next=="queue_loop"){
                preQueueFlip=anim.FlipX;
                var dock=GetComponent<BionicLeash>().Home;
                if(dock!=null)anim.FlipX=dock.transform.position.x<transform.position.x;
            }
            var transition=BionicRules.Transition(face,next);
            if(transition==null)anim.Play(next,KAnim.PlayMode.Loop);
            else{
                anim.Play(transition);
                anim.Queue(next,KAnim.PlayMode.Loop);
            }
            face=next;
            asleep=next=="sleep_loop";
            if(next=="idle_loop") ScheduleBlink();
        }
        public void Sim200ms(float dt)
        {
            UpdateFace();
            if(TransportTick(dt))return;
            // Fabricator drops and transport can keep the producer's Z on a loose entity.
            if(anim!=null && !gameObject.HasTag(GameTags.Stored) &&
                (anim.sceneLayer!=Grid.SceneLayer.Creatures || anim.GetZ()>=Grid.GetLayerZ(Grid.SceneLayer.BuildingFront)))
                anim.SetSceneLayer(Grid.SceneLayer.Creatures);
            if((motion!=null && motion.Busy) || face!="idle_loop" || anim==null || anim.TintColour.a==0 || gameObject.HasTag(GameTags.Stored)) return;
            blink-=dt;
            if(blink>0 || anim.currentAnim!=new HashedString("idle_loop")) return;
            // Cosmetic one-shots are interruptible and never claim a work slot.
            if(idleChoice<0)idleChoice=blinkRandom.Next(3);
            else idleChoice=(idleChoice+1+blinkRandom.Next(2))%3;
            anim.Play(idleChoice==0?"blink":idleChoice==1?"idle_peek":"idle_bounce");
            anim.Queue("idle_loop",KAnim.PlayMode.Loop);
            ScheduleBlink();
        }
        internal int Tier {get;private set;}
        internal float Capacity=>Tier*BionicRules.Cell;
        internal bool NeedsCharge=>joules<Capacity;
        private static StatusItem level;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Tier=BionicParts.Tier(gameObject.PrefabID());
            joules=joules<0?Capacity*.5f:Mathf.Clamp(joules,0,Capacity);
            anim=GetComponent<KBatchedAnimController>();
            motion=GetComponent<BionicMotion>();
            controller=GetComponent<BionicLeash>();
            Subscribe((int)GameHashes.RefreshUserMenu,PowerMenu);
            face=PoweredOff || (asleep && (Stranded || joules<=0))?"sleep_loop":"idle_loop";
            InitCapture();
            if(!TransportTick(0)){
                if(!gameObject.HasTag(GameTags.Stored))anim.SetSceneLayer(Grid.SceneLayer.Creatures);
                anim.Play(face,KAnim.PlayMode.Loop);
            }
            ScheduleBlink();
            if(level==null){
                level=new StatusItem("PuddingCharge",Pick("电量","Charge"),
                    Pick("在充电站底格停靠以补充电量。","Dock at the base of a charging station to recharge."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                level.resolveStringCallback=(_,data)=>{
                    var unit=(BionicCharge)data;
                    return Pick("电量 ","Charge ")+(unit.joules/1000f).ToString("0.0")+" / "+(unit.Capacity/1000f)+" kJ";
                };
            }
            GetComponent<KSelectable>().AddStatusItem(level,this);
            BionicLevelDisplay.Register(GetComponent<KSelectable>(),GetComponent<BionicLeash>());
            if(activity==null){
                activity=new StatusItem("PuddingBionicActivity",Pick("工作状态","Activity"),
                    Pick("先看紧急程度，再看工种优先级、建筑优先级（1–9）、任务类型和路程。黄色警报（!!）不打断充电和排队。红色警报下，开机的机体只要还有电且能接到任务，就会离站或退队工作，低于 20% 也会出发。禁用的工种仍不接单。","Jobs use urgency, personal priority, building priority (1–9), chore type and travel cost. Yellow Alert (!!) preserves charging and queue positions. During Red Alert, a powered-on unit with any charge leaves the dock or queue for an eligible, reachable job, even below 20%. Disabled work stays disabled."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                activity.resolveStringCallback=(_,data)=>((BionicCharge)data).Activity();
            }
            GetComponent<KSelectable>().AddStatusItem(activity,this);
        }
        bool CanSwitchPower()=>GetComponent<RoyalPilot>()?.Seat==null && controller!=null && !CaptureLocksPower && anim!=null &&
            anim.TintColour.a>0 && !gameObject.HasTag(GameTags.Stored);
        void PowerMenu(object data){
            if(!CanSwitchPower())return;
            bool off=PoweredOff;
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo(
                "action_power",off?Pick("唤醒","Wake Up"):Pick("关机","Shut Down"),
                () => {
                    if(this==null || !CanSwitchPower() || PoweredOff!=off)return;
                    controller.SetPoweredOff(!off);
                    UpdateFace();
                },
                tooltipText:off?
                    Pick("恢复正常派工和充电。唤醒不会补充电量。","Resume work and charging. Waking up does not restore battery charge."):
                    Pick("原地关机，停止工作和充电。保留货物、电量和充电站绑定。警报不会自动唤醒。","Stop here and leave the charging queue. Cargo, charge and station assignment are retained. Alerts will not wake this unit.")),2f);
        }
        private static StatusItem activity;
        private string Activity(){
            if(InTransit)return TransportLabel();
            if(PoweredOff)return Pick("已关机","Powered Off");
            if(Charging)return Pick("充电中","Charging");
            if(InDockQueue && HasEnergy)return Pick("排队中 · 等得有点急了","Impatiently waiting for the dock");
            if(WaitingForRoom)return Pick("休眠 · 充电站储物空间不足","Sleeping · Dock storage full");
            if(!HasEnergy || Stranded)return Pick("休眠","Sleeping");
            var pilot=GetComponent<BionicLeash>();
            if(pilot.BlockWork)return Pick("返回活动范围","Returning to range");
            return pilot.Activity();
        }
        internal void Supply(BionicCharger charger,float dt,bool powered)
        {
            if(PoweredOff){Disconnect(charger);return;}
            joules=BionicRules.Charge(joules,Tier,dt,powered);
            source=powered && NeedsCharge?charger:null;
            UpdateFace();
        }
    }

    public sealed partial class BionicCharger : KMonoBehaviour,ISim200ms
    {
        internal static readonly System.Collections.Generic.HashSet<BionicCharger> Posts=new System.Collections.Generic.HashSet<BionicCharger>();
        internal bool Powered=>power!=null && power.IsOperational;
        private Operational power;
        private BionicSlots occupant;
        private BionicCharge connected;
        private Storage receiver;
        internal bool HasLockerBay {get;private set;}
        private TreeFilterable collection;
        internal bool Collects(Tag item)=>collection!=null && collection.ContainsTag(item);
        internal float FreeCargo=>receiver==null?0:receiver.RemainingCapacity();
        internal bool AcceptCargo(BionicCargo cargo,bool animate){
            return cargo.Unload(receiver,animate);
        }
        private void Unplug()
        {
            if(connected!=null) connected.Disconnect(this);
            connected=null;
        }
        protected override void OnCleanUp()
        {
            Posts.Remove(this);
            foreach(var unit in BionicSlots.Active){
                if(unit==null)continue;
                var pilot=unit.GetComponent<BionicLeash>();
                if(pilot!=null && pilot.BoundTo(this))pilot.Assign(null);
            }
            Unplug();
            base.OnCleanUp();
        }
        private int cell;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Apply the depth to the live batch as well, including restored posts.
            GetComponent<KBatchedAnimController>()?.SetSceneLayer(Grid.SceneLayer.BuildingBack);
            Posts.Add(this);
            power=GetComponent<Operational>();
            cell=Grid.PosToCell(gameObject);
            receiver=GetComponent<Storage>();receiver.capacityKg=BionicRules.DockCapacity;
            collection=GetComponent<TreeFilterable>();
            HasLockerBay=gameObject.PrefabID()==BionicChargerConfig.ID;
            power.SetActive(false);
        }
        private bool Docked(BionicSlots frame)
        {
            return frame!=null && frame.gameObject.activeInHierarchy &&
                Grid.PosToCell(frame.gameObject)==cell && !frame.gameObject.HasTag(GameTags.Stored) &&
                frame.TryGetComponent<BionicCharge>(out var battery) && battery.NeedsCharge && battery.Visible &&
                !frame.GetComponent<BionicMotion>().Busy && frame.GetComponent<BionicLeash>().WantsCharge(this) &&
                RequestTurn(frame.GetComponent<BionicLeash>());
        }
        public void Sim200ms(float dt)
        {
            if(!power.IsOperational){
                Unplug();
                if(power.IsActive) power.SetActive(false);
                return;
            }
            if(!Docked(occupant)){
                Unplug();
                occupant=null;
                foreach(var unit in BionicSlots.Active)
                    if(Docked(unit)){ occupant=unit; break; }
            }
            if(occupant==null){
                if(power.IsActive) power.SetActive(false);
                return;
            }
            if(!power.IsActive){
                power.SetActive(true);
                return;
            }
            var battery=occupant.GetComponent<BionicCharge>();
            var pilot=occupant.GetComponent<BionicLeash>();
            if(connected!=battery)pilot.BeginCharge();
            connected=battery;
            battery.Supply(this,dt,power.IsOperational && power.IsActive);
            if(!battery.NeedsCharge){
                pilot.Charged();
                LeaveLine(pilot);
                Unplug();
                power.SetActive(false);
                occupant=null;
            }
        }
    }
}
