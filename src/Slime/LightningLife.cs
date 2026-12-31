using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    // A circuit load only while docked. The grid invokes SetConnectionStatus after its 200 ms debit.
    public sealed partial class LightningPort : KMonoBehaviour,IEnergyConsumer
    {
        internal SlimeLife life;
        public int PowerCell {get;private set;}=Grid.InvalidCell;
        public bool IsVirtual=>false;
        public object VirtualCircuitKey=>null;
        public string Name=>Pick("闪电史莱姆","Lightning Slime");
        public int PowerSortOrder=>0;
        public bool IsConnected=>PowerCell!=Grid.InvalidCell;
        public bool IsPowered{get;private set;}
        internal bool HasSocket=>IsConnected && SlimeLife.OpenWire(PowerCell);
        public float WattsNeededWhenActive=>HasSocket?VoltRules.Watts:0;
        public float WattsUsed=>IsConnected && life!=null ? life.ChargeDemand(PowerCell):0;
        public void SetConnectionStatus(CircuitManager.ConnectionStatus status)
        {
            IsPowered=status==CircuitManager.ConnectionStatus.Powered;
            if(IsPowered && life!=null)life.CreditCharge(WattsUsed);
        }
        internal void Plug(SlimeLife owner,int cell)
        {
            if(IsConnected)Unplug();
            life=owner;PowerCell=cell;
            Game.Instance.circuitManager.Connect(this);
            ShowConnection(true);
        }
        partial void ShowConnection(bool connected);
        internal void Unplug()
        {
            if(!IsConnected)return;
            if(Game.Instance!=null)Game.Instance.circuitManager.Disconnect(this,true);
            life=null;IsPowered=false;PowerCell=Grid.InvalidCell;
            ShowConnection(false);
        }
        protected override void OnCleanUp(){Unplug();base.OnCleanUp();}
    }

    public sealed partial class SlimeLife
    {
        [Serialize] private int lightningDay=-1;
        [Serialize] private bool grumpy; // The original low-charge-at-dawn penalty.
        [Serialize] private int staticPresses;
        private bool StaticFull=>staticPresses>=StaticCharge.Capacity;
        private LightningRod rod;
        private bool rodTask;
        private static StatusItem fullStatic;
        private Guid staticStatus;
        private static StatusItem sulking;
        private Guid sulkStatus;
        private static readonly Dictionary<int,SlimeLife> owners=new Dictionary<int,SlimeLife>();
        internal bool CanPressButton=>species!=null && species.Lightning && !baby && !grumpy && !StaticFull && !Held && !Splitting &&
            !deathStarted && !paid && !GameClock.Instance.IsNighttime() && lightningDay==GameClock.Instance.GetCycle();
        internal bool IsElectric=>species!=null && species.Lightning;
        private int candidate=Grid.InvalidCell,occupied=Grid.InvalidCell;
        private bool nightTask,powerActive,toppedUp;
        // A passing duplicant can initiate a reaction outside the creature's chore
        // selection. Check higher priorities here as well as in the native table.
        internal bool YieldHug=>IsElectric && (!FreeForPower || BeforeHugReady() ||
            (GameClock.Instance.IsNighttime() && PlanPower(true)));
        internal bool BlocksHug=>IsElectric && (occupied!=Grid.InvalidCell ||
            !Consumer.IsChoreEqualOrAboveCurrentChorePriority<JoyWait>() || YieldHug);
        internal bool IsResting=>powerActive && nightTask;
        private float retry,deskTime;
        private BigButton button;
        private bool buttonLayerActive;
        private LightningPort port;
        // Daytime tasks yield on the rancher's call. The high-priority night
        // chore is excluded by the station's own CanRanchableBeRanched check.
        private ChoreConsumer electricConsumer;
        private ChoreConsumer Consumer=>electricConsumer ?? (electricConsumer=GetComponent<ChoreConsumer>());
        private bool FreeForPower=>IsElectric && !Held && !Splitting && !deathStarted && !paid &&
            gameObject.activeInHierarchy &&
            !Consumer.RunBehaviourPrecondition(GameTags.Creatures.WantsToGetCaptured);
        private bool BeforeHugReady()
        {
            if(RanchBusy || (!baby && Consumer.RunBehaviourPrecondition(GameTags.Creatures.Fertile)))return true;
            if(SlimeFacility.ReadyToDrink(gameObject))return true;
            return !baby && SlimeFacility.ReadyForCondo(gameObject,Consumer);
        }
        private bool OtherWorkReady()=>BeforeHugReady() || (!baby && (GetComponent<SlimeJoy>()?.Seek??false));
        internal bool CanRestHere
        {
            get{
                if(!GameClock.Instance.IsNighttime() || !FreeForPower || OtherWorkReady())return false;
                int c=Grid.PosToCell(gameObject);
                return Grid.IsWorldValidCell(c) && !Grid.IsSolidCell(c) && Grid.IsValidCell(Grid.CellBelow(c)) &&
                    Grid.IsSolidCell(Grid.CellBelow(c));
            }
        }
        internal void StartRest(){anim.Play("sleep_pre");anim.Queue("sleep_loop",KAnim.PlayMode.Loop);}
        // CircuitManager exposes input transformers only. Track output devices
        // once per game, but never retain a circuit ID or a stored joule reading.
        sealed class OutputTransformers
        {
            static readonly ConditionalWeakTable<CircuitManager,OutputTransformers> tables=new ConditionalWeakTable<CircuitManager,OutputTransformers>();
            readonly HashSet<PowerTransformer> devices=new HashSet<PowerTransformer>();
            public OutputTransformers(){
                Components.Generators.OnAdd+=Add;
                Components.Generators.OnRemove+=Remove;
                foreach(var g in Components.Generators.Items)Add(g);
            }
            void Add(Generator g){if(g is PowerTransformer t)devices.Add(t);}
            void Remove(Generator g){if(g is PowerTransformer t)devices.Remove(t);}
            internal static bool Live(CircuitManager cm,ushort id){
                foreach(var t in tables.GetOrCreateValue(cm).devices)
                    if(t && t.CircuitID==id && t.JoulesAvailable>0)return true;
                return false;
            }
        }
        private sealed class PowerSearch : SearchRoute
        {
            internal SlimeLife life;
            internal PowerSearch():base(256){}
            protected override bool ReplayValid(Navigator nav){
                int goal=life.candidate!=Grid.InvalidCell?life.candidate:life.standby;
                return goal==Grid.InvalidCell || nav.CanReach(goal);
            }
            protected override void ClearMatch(){
                life.candidate=life.standby=Grid.InvalidCell;
                life.unpowered.Clear();
                if(life.occupied!=Grid.InvalidCell)
                    life.unpowered.Add(Game.Instance.circuitManager.GetCircuitID(life.occupied));
            }
            protected override bool Match(int cell)
            {
                if(!life.Accept(cell,true))return false;
                life.candidate=cell;
                return true;
            }
        }
        private PowerSearch search;
        private int standby=Grid.InvalidCell;
        private readonly HashSet<ushort> unpowered=new HashSet<ushort>();
        private void FindPower(){
            standby=Grid.InvalidCell;
            unpowered.Clear();
            search.Search(GetComponent<Navigator>(),Grid.PosToCell(gameObject),nightTask);
        }
        // The grid can sample load before the chore sees a newly placed building.
        internal static bool OpenWire(int cell)
        {
            if(!Grid.IsValidCell(cell) || Grid.IsSolidCell(cell) || Grid.Objects[cell,(int)ObjectLayer.Building] ||
                Grid.Objects[cell,(int)ObjectLayer.WireConnectors])return false;
            var wire=Grid.Objects[cell,(int)ObjectLayer.Wire];
            return wire && wire.GetComponent<Wire>();
        }
        private bool Accept(int cell,bool initial)
        {
            if(!Grid.IsValidCell(cell) || Grid.IsSolidCell(cell) ||
               (owners.TryGetValue(cell,out var other) && other!=null && other!=this))return false;
            int below=Grid.CellBelow(cell);
            if(!Grid.IsValidCell(below)||!Grid.IsSolidCell(below))return false;
            if(!nightTask){
                var building=Grid.Objects[cell,(int)ObjectLayer.Building];
                if(rodTask)
                    return building && building.TryGetComponent<LightningRod>(out var target) &&
                        target.Cell==cell && target.Ready && (!powerActive || rod==target);
                return building!=null && building.TryGetComponent<BigButton>(out var pad) && pad.Cell==cell && pad.Ready;
            }
            if(!OpenWire(cell))return false;
            var cm=Game.Instance.circuitManager;
            var id=cm.GetCircuitID(cell);
            if(id==ushort.MaxValue)return false;
            if(!initial)return true;
            if(cell!=candidate && unpowered.Contains(id))return false;
            if(cm.GetJoulesAvailableOnCircuit(id)>0 || cm.GetWattsGeneratedByCircuit(id)>0)return true;
            var generators=cm.GetGeneratorsOnCircuit(id);
            if(generators!=null)foreach(var g in generators)if(g && g.JoulesAvailable>0)return true;
            // Output transformers live outside the ordinary generator list.
            bool hasSource=cm.HasGenerators(id);
            if(hasSource && OutputTransformers.Live(cm,id))return true;
            // A demand-driven source can be idle until a consumer connects. Keep
            // searching for live power before accepting a standby circuit.
            if(hasSource || cm.GetBatteriesOnCircuit(id)?.Count>0){
                if(standby==Grid.InvalidCell)standby=cell;
                if(cell==candidate && cell==standby && !OtherWorkReady())return true;
            }
            unpowered.Add(id);
            return false;
        }
        private bool Eligible(bool night)
        {
            if(!FreeForPower || GameClock.Instance.IsNighttime()!=night)return false;
            if(night)return !toppedUp && energy.value<species.CapacityFor(baby)*1000f &&
                (baby || gameObject.GetSMI<RanchableMonitor.Instance>()?.States?.IsRunning()!=true);
            return (rodTask ? !baby && StaticFull : CanPressButton) && !OtherWorkReady();
        }
        internal bool PlanPower(bool charge)
        {
            bool now=GameClock.Instance.IsNighttime();
            // The low-priority fallback has no claim on the wire candidate.
            if(now!=charge)return !charge && occupied==Grid.InvalidCell && CanRestHere;
            if(occupied!=Grid.InvalidCell)return nightTask==charge && KeepPower();
            if(!FreeForPower)return false;
            bool discharge=!now && StaticFull && !baby;
            if(now!=nightTask || discharge!=rodTask){candidate=Grid.InvalidCell;retry=0;}
            if(retry>0)return false;
            rodTask=discharge;
            nightTask=now;
            if(!Eligible(nightTask))return false;
            if(candidate!=Grid.InvalidCell && Accept(candidate,true))return true;
            candidate=Grid.InvalidCell;
            retry=3f+UnityEngine.Random.value;
            if(!nightTask && (rodTask?LightningRod.Count:BigButton.Count)==0)return false;
            if(search==null)search=new PowerSearch{life=this};
            FindPower();
            if(nightTask && candidate==Grid.InvalidCell && standby!=Grid.InvalidCell && !OtherWorkReady())
                candidate=standby;
            if(candidate!=Grid.InvalidCell){retry=0;return true;}
            return false;
        }
        internal bool ReservePower(bool charge)
        {
            if(occupied!=Grid.InvalidCell || charge!=nightTask || !Eligible(nightTask) || !Accept(candidate,true))return false;
            occupied=candidate;candidate=Grid.InvalidCell;owners[occupied]=this;
            return true;
        }
        internal int Goal=>occupied;
        internal bool KeepPower()=>occupied!=Grid.InvalidCell && Eligible(nightTask) && Accept(occupied,false) &&
            (!powerActive || Grid.PosToCell(gameObject)==occupied);
        internal bool StartPower()
        {
            if(!KeepPower() || Grid.PosToCell(gameObject)!=occupied)return false;
            powerActive=true;deskTime=0;
            if(nightTask){
                port=GetComponent<LightningPort>();
                port.Plug(this,occupied);
                StartRest();
            }else if(rodTask){
                rod=Grid.Objects[occupied,(int)ObjectLayer.Building].GetComponent<LightningRod>();
                rod.Begin();
                anim.Play("excited_loop",KAnim.PlayMode.Loop);
            }else{
                button=Grid.Objects[occupied,(int)ObjectLayer.Building].GetComponent<BigButton>();
                // Draw the jumper above BuildingBack but behind critters crossing the pad.
                if(anim.sceneLayer==Grid.SceneLayer.Creatures){
                    anim.SetSceneLayer(Grid.SceneLayer.Ore);
                    buttonLayerActive=true;
                }
                anim.FlipX=false;button.BeginJump();
                anim.Play("button_loop",KAnim.PlayMode.Loop);
            }
            return true;
        }
        internal bool RunPower(float dt)
        {
            if(!KeepPower())return false;
            deskTime+=dt;
            if(nightTask){
                if(port==null || !port.IsConnected)return false;
                // Preserve the sleep transition and only show intake while the grid supplies power.
                string clip=anim?.CurrentAnim?.name;
                bool drawing=port.IsPowered && port.WattsUsed>0;
                if(drawing && clip=="sleep_loop")anim.Play("power_sleep_loop",KAnim.PlayMode.Loop);
                else if(!drawing && clip=="power_sleep_loop")anim.Play("sleep_loop",KAnim.PlayMode.Loop);
                if(port.IsPowered || ChargeDemand(occupied)<=0)deskTime=0;
                if(deskTime<2)return true;
                // Stay registered while waiting, but yield to real work or a live wire.
                if(OtherWorkReady())return false;
                deskTime=0;
                // Skip the circuit that just failed to supply a full tick. Nominal
                // generator wattage alone must not repeatedly wake the slime.
                var cm=Game.Instance.circuitManager;
                ushort current=cm.GetCircuitID(occupied);
                if(current==ushort.MaxValue)return false;
                candidate=standby=Grid.InvalidCell;
                unpowered.Clear();
                unpowered.Add(current);
                search.Search(GetComponent<Navigator>(),Grid.PosToCell(gameObject),nightTask);
                return candidate==Grid.InvalidCell &&
                    (cm.HasGenerators(current) || cm.GetBatteriesOnCircuit(current)?.Count>0);
            }
            if(rodTask){
                if(!rod || !Grid.IsWorldValidCell(occupied))return false;
                if(deskTime<StaticCharge.Windup)return true;
                // The rod stores one pulse. Only a later automation edge releases it.
                if(rod.TryStore())staticPresses=0;
                return false;
            }
            if(!button)return false;
            if(deskTime>=VoltRules.Contact){
                if(!button.Press())return false;
                deskTime-=VoltRules.Period;
                staticPresses=StaticCharge.Contact(staticPresses);
                if(StaticFull)return false;
            }
            return true;
        }
        internal void StopPower()
        {
            if(port!=null)port.Unplug();
            if(buttonLayerActive){
                buttonLayerActive=false;
                if(anim && anim.sceneLayer==Grid.SceneLayer.Ore)anim.SetSceneLayer(Grid.SceneLayer.Creatures);
            }
            if(button)button.EndJump();
            if(rod)rod.Cancel();
            port=null;button=null;rod=null;
            if(owners.TryGetValue(occupied,out var owner)&&owner==this)owners.Remove(occupied);
            occupied=candidate=Grid.InvalidCell;
            search?.Invalidate();
            powerActive=false;retry=.6f;
        }
        internal float ChargeDemand(int c)
        {
            if(!powerActive || !nightTask || c!=occupied || !FreeForPower || Grid.PosToCell(gameObject)!=c ||
                !GameClock.Instance.IsNighttime() || !OpenWire(c))return 0;
            return VoltRules.Demand(energy.value,species.CapacityFor(baby)*1000f);
        }
        internal void CreditCharge(float watts)
        {
            if(watts<=0)return;
            energy.ApplyDelta(VoltRules.Calories(watts));
            if(energy.value>=species.CapacityFor(baby)*1000f)toppedUp=true;
        }
        private void TickLightning(float dt)
        {
            retry=Mathf.Max(0,retry-dt);var clock=GameClock.Instance;
            bool night=clock.IsNighttime();
            // Avoid repeatedly interrupting another task over one metabolic tick
            // after reaching full charge. An egg immediately reopens charging.
            if(!night || energy.value<species.CapacityFor(baby)*990f)toppedUp=false;
            LightningDay.Update(night,clock.GetCycle(),energy.value,species.CapacityFor(baby)*1000f,ref lightningDay,ref grumpy);
            staticPresses=StaticCharge.Clamp(staticPresses);
            bool full=StaticFull,low=grumpy && !full;
            if(low!=(sulkStatus!=Guid.Empty)){
                if(sulking==null){
                    const string icon="PuddingLightningGrumpy";
                    var art=Assets.GetAnim("pudding_lightning_grumpy_kanim");
                    var sprite=art==null?null:Def.GetUISpriteFromMultiObjectAnim(art,"ui");
                    if(sprite!=null)Assets.Sprites[icon]=sprite;
                    sulking=new StatusItem(icon,Pick("气鼓鼓 · 清晨储能不足","Sulking · Low Dawn Charge"),
                        Pick("清晨储能不足 85%，今天拒绝发电。今晚可以继续吸电。","Below 85% charge at dawn. Refuses to generate power today and can recharge tonight."),
                        sprite!=null?icon:"",sprite!=null?StatusItem.IconType.Custom:StatusItem.IconType.Info,
                        NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                }
                sulkStatus=GetComponent<KSelectable>().ToggleStatusItem(sulking,sulkStatus,low);
            }
            if(full!=(staticStatus!=Guid.Empty)){
                if(fullStatic==null){
                    const string icon="PuddingLightningGrumpy";
                    var art=Assets.GetAnim("pudding_lightning_grumpy_kanim");
                    var sprite=art==null?null:Def.GetUISpriteFromMultiObjectAnim(art,"ui");
                    if(sprite!=null)Assets.Sprites[icon]=sprite;
                    fullStatic=new StatusItem("PuddingStaticFull",Pick("气鼓鼓 · 踩踏电荷已满","Sulking · Static Charge Full"),
                        Pick("踩踏电荷已满。白天会寻找最近能到达且未满的引雷针。交出电荷后才能继续踩踏。","Static charge is full. By day it seeks the nearest reachable Lightning Rod with room. It can press buttons again after the transfer."),
                        sprite!=null?icon:"",sprite!=null?StatusItem.IconType.Custom:StatusItem.IconType.Info,
                        NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                }
                staticStatus=GetComponent<KSelectable>().ToggleStatusItem(fullStatic,staticStatus,full);
            }
            if(anim==null || anim.CurrentAnim==null)return;
            var clip=anim.CurrentAnim.name;
            if(drinkingMilk)return;
            bool sulk=(full || low) && !Held && !Splitting && !RanchBusy && !powerActive;
            if(clip=="grumpy_loop" && !sulk)anim.Play("idle_loop",KAnim.PlayMode.Loop);
            if(sulk && clip=="idle_loop")anim.Play("grumpy_loop",KAnim.PlayMode.Loop);
        }
    }
}
