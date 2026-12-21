using System;
using System.Collections.Generic;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    // A circuit load only while docked. The grid invokes SetConnectionStatus after its 200 ms debit.
    public sealed class LightningPort : KMonoBehaviour,IEnergyConsumer
    {
        internal SlimeLife life;
        public int PowerCell {get;private set;}=Grid.InvalidCell;
        public bool IsVirtual=>false;
        public object VirtualCircuitKey=>null;
        public string Name=>Pick("闪电史莱姆","Lightning Slime");
        public int PowerSortOrder=>0;
        public bool IsConnected=>PowerCell!=Grid.InvalidCell;
        public bool IsPowered{get;private set;}
        public float WattsNeededWhenActive=>VoltRules.Watts;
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
        }
        internal void Unplug()
        {
            if(IsConnected && Game.Instance!=null) Game.Instance.circuitManager.Disconnect(this,true);
            life=null;IsPowered=false;PowerCell=Grid.InvalidCell;
        }
        protected override void OnCleanUp(){Unplug();base.OnCleanUp();}
    }

    public sealed partial class SlimeLife
    {
        [Serialize] private int lightningDay=-1;
        [Serialize] private bool grumpy;
        private static StatusItem sulking;
        private Guid sulkStatus;
        private static readonly Dictionary<int,SlimeLife> owners=new Dictionary<int,SlimeLife>();
        internal bool CanPressButton=>species!=null && species.Lightning && !baby && !grumpy && !Held && !Splitting &&
            !deathStarted && !paid && !GameClock.Instance.IsNighttime() && lightningDay==GameClock.Instance.GetCycle();
        internal bool IsElectric=>species!=null && species.Lightning;
        private int candidate=Grid.InvalidCell,occupied=Grid.InvalidCell;
        private bool nightTask,powerActive,restOnly;
        internal bool IsResting=>powerActive && nightTask;
        private float retry,deskTime;
        private BigButton button;
        private LightningPort port;
        private bool FreeForPower=>IsElectric && !Held && !Splitting && !deathStarted && !paid && gameObject.activeInHierarchy;
        private sealed class PowerSearch : PathFinderQuery
        {
            internal SlimeLife life;
            public override bool IsMatch(int cell,int parent,int cost)
            {
                if(!life.Accept(cell,true))return false;
                life.candidate=cell;
                return true;
            }
        }
        private PowerSearch search;
        private readonly HashSet<ushort> unpowered=new HashSet<ushort>();
        private void FindPower(){
            unpowered.Clear();
            GetComponent<Navigator>().RunQuery(search);
        }
        private bool Accept(int cell,bool initial)
        {
            if(!Grid.IsValidCell(cell) || Grid.IsSolidCell(cell) ||
               (owners.TryGetValue(cell,out var other) && other!=null && other!=this))return false;
            int below=Grid.CellBelow(cell);
            if(!Grid.IsValidCell(below)||!Grid.IsSolidCell(below))return false;
            if(restOnly)return nightTask && cell==Grid.PosToCell(gameObject);
            if(!nightTask){
                var building=Grid.Objects[cell,(int)ObjectLayer.Building];
                return building!=null && building.TryGetComponent<BigButton>(out var pad) && pad.Cell==cell && pad.Ready;
            }
            var wire=Grid.Objects[cell,(int)ObjectLayer.Wire];
            if(Grid.Objects[cell,(int)ObjectLayer.Building] || Grid.Objects[cell,(int)ObjectLayer.WireConnectors] || !wire || !wire.GetComponent<Wire>())return false;
            var cm=Game.Instance.circuitManager;
            var id=cm.GetCircuitID(cell);
            if(id==ushort.MaxValue)return false;
            if(!initial)return true;
            if(cell!=candidate && unpowered.Contains(id))return false;
            if(cm.GetJoulesAvailableOnCircuit(id)>0 || cm.GetWattsGeneratedByCircuit(id)>0)return true;
            var generators=cm.GetGeneratorsOnCircuit(id);
            if(generators!=null)foreach(var g in generators)if(g && g.JoulesAvailable>0)return true;
            // Output transformers live outside the ordinary generator list.
            if(cm.HasGenerators(id))foreach(var g in Components.Generators.Items)
                if(g is PowerTransformer && g && g.CircuitID==id && g.JoulesAvailable>0)return true;
            unpowered.Add(id);
            return false;
        }
        private bool Eligible(bool night)
        {
            if(!FreeForPower || GameClock.Instance.IsNighttime()!=night)return false;
            if(night)return true;
            return CanPressButton && !SlimeFacility.ReadyToDrink(gameObject) &&
                !(GetComponent<SlimeJoy>()?.Seek??false);
        }
        internal bool PlanPower()
        {
            if(occupied!=Grid.InvalidCell)return KeepPower();
            if(retry>0 || !FreeForPower)return false;
            bool now=GameClock.Instance.IsNighttime();
            if(now!=nightTask){candidate=Grid.InvalidCell;restOnly=false;}
            nightTask=now;
            if(!Eligible(nightTask))return false;
            if(candidate!=Grid.InvalidCell && Accept(candidate,true))return true;
            candidate=Grid.InvalidCell;
            restOnly=false;retry=3f+UnityEngine.Random.value;
            if(!nightTask && BigButton.Count==0)return false;
            if(search==null)search=new PowerSearch{life=this};
            FindPower();
            if(nightTask && candidate==Grid.InvalidCell){
                restOnly=true;
                int here=Grid.PosToCell(gameObject);
                if(Accept(here,false))candidate=here;
            }
            if(candidate!=Grid.InvalidCell){retry=0;return true;}
            return false;
        }
        internal bool ReservePower()
        {
            if(!Eligible(nightTask) || !Accept(candidate,true))return false;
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
                if(restOnly){anim.Play("sleep_pre");anim.Queue("sleep_loop",KAnim.PlayMode.Loop);return true;}
                port=GetComponent<LightningPort>();
                port.Plug(this,occupied);
                anim.Play("sleep_pre");anim.Queue("power_sleep_loop",KAnim.PlayMode.Loop);
            }else{
                button=Grid.Objects[occupied,(int)ObjectLayer.Building].GetComponent<BigButton>();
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
                if(restOnly){
                    if(deskTime<4)return true;
                    deskTime=0;restOnly=false;
                    FindPower();
                    restOnly=true;
                    return candidate==Grid.InvalidCell;
                }
                if(port==null || !port.IsConnected)return false;
                if(port.IsPowered || ChargeDemand(occupied)<=0)deskTime=0;
                return deskTime<2;
            }
            if(!button)return false;
            if(deskTime>=VoltRules.Contact){
                if(!button.Press())return false;
                deskTime-=VoltRules.Period;
            }
            return true;
        }
        internal void StopPower()
        {
            if(port!=null)port.Unplug();
            if(button)button.EndJump();
            port=null;button=null;
            if(owners.TryGetValue(occupied,out var owner)&&owner==this)owners.Remove(occupied);
            occupied=candidate=Grid.InvalidCell;restOnly=false;
            powerActive=false;retry=.6f;
        }
        internal float ChargeDemand(int c)
        {
            if(!powerActive || !nightTask || c!=occupied || !FreeForPower || Grid.PosToCell(gameObject)!=c ||
                !GameClock.Instance.IsNighttime() || !Grid.IsValidCell(c)|| !Grid.Objects[c,(int)ObjectLayer.Wire] || Grid.Objects[c,(int)ObjectLayer.WireConnectors])return 0;
            return VoltRules.Demand(energy.value,species.Capacity*1000f);
        }
        internal void CreditCharge(float watts)
        {
            if(watts>0)energy.ApplyDelta(VoltRules.Calories(watts));
        }
        private void TickLightning(float dt)
        {
            retry=Mathf.Max(0,retry-dt);var clock=GameClock.Instance;
            bool night=clock.IsNighttime();
            LightningDay.Update(night,clock.GetCycle(),energy.value,species.Capacity*1000f,ref lightningDay,ref grumpy);
            if(grumpy!=(sulkStatus!=Guid.Empty)){
                if(sulking==null){
                    const string icon="PuddingLightningGrumpy";
                    var art=Assets.GetAnim("pudding_lightning_grumpy_kanim");
                    var sprite=art==null?null:Def.GetUISpriteFromMultiObjectAnim(art,"ui");
                    if(sprite!=null)Assets.Sprites[icon]=sprite;
                    sulking=new StatusItem(icon,Pick("气鼓鼓","Sulking"),
                        Pick("清晨储能不足 85%，今天拒绝发电。今晚可以继续吸电。","Below 85% charge at dawn. Refuses to generate power today and can recharge tonight."),
                        sprite!=null?icon:"",sprite!=null?StatusItem.IconType.Custom:StatusItem.IconType.Info,
                        NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                }
                sulkStatus=GetComponent<KSelectable>().ToggleStatusItem(sulking,sulkStatus,grumpy);
            }
            if(anim==null || anim.CurrentAnim==null)return;
            var clip=anim.CurrentAnim.name;
            bool free=!Held && !Splitting;
            if(clip=="grumpy_loop" && (!grumpy || !free))anim.Play("idle_loop",KAnim.PlayMode.Loop);
            if(grumpy && free && clip=="idle_loop")anim.Play("grumpy_loop",KAnim.PlayMode.Loop);
        }
    }
}
