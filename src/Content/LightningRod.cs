using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class LightningRod : KMonoBehaviour,ISaveLoadable,ISim200ms
    {
        internal static readonly HashedString Signal=new HashedString("PuddingRodDischarge");
        internal static readonly HashedString FullSignal=new HashedString("PuddingRodFull");
        internal const int Capacity=10;
        private int lastOutput=-1;
        // A full rod is not a destination. Avoid repeated path searches if all rods are full.
        internal static int Count{get;private set;}
        internal int Cell{get;private set;}
        [Serialize] private int stored;
        [Serialize] private int lastConverted=-1;
        private Operational op;
        private KBatchedAnimController art;
        private LogicPorts ports;
        private MeterController gauge;
        private int shown=-1;
        private bool winding,high,synced;
        private static StatusItem status;
        internal bool Ready=>op && op.IsOperational && stored<Capacity;
        internal int Stored=>stored;
        internal int LastConverted=>lastConverted;
        private bool Green=>ports && ports.IsPortConnected(Signal) && (ports.GetInputValue(Signal)&1)!=0;
        private string Describe()
        {
            string count=Fmt("储能 {0}/{1} 次","Charges: {0}/{1}",stored,Capacity);
            if(winding)return count+Pick(" · 充能中"," · Charging");
            if(stored==0)return count+Pick(" · 等待充能"," · Waiting for charge");
            if(!ports || !ports.IsPortConnected(Signal))return count+Pick(" · 放电输入未接线"," · Discharge input disconnected");
            return count+(high?Pick(" · 等待信号变红"," · Waiting for red"):Pick(" · 等待绿信号"," · Waiting for green"));
        }
        private string Details()
        {
            string rule=Pick("顶部输出口在储满 10 次时发出绿信号，未满时发出红信号。底部输入口每次红转绿消耗 1 次储能，同时给 4 格内最近的一节可用空-生物电池充电。即使范围内没有转化目标，也会消耗。空针不保留信号。",
                "The top output is green at 10 charges and red otherwise. Each red-to-green transition at the bottom input spends one charge and can fill the nearest available Bio Battery within 4 tiles, even with no targets. Signals received while empty are discarded.");
            if(lastConverted<0)return rule;
            return Fmt("上次放电使 {0} 只苦力怕史莱姆带电。\n","Last discharge charged {0} Creeper Slimes.\n",lastConverted)+rule;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Cell=Grid.PosToCell(gameObject);
            op=GetComponent<Operational>();
            art=GetComponent<KBatchedAnimController>();
            ports=GetComponent<LogicPorts>();
            stored=Mathf.Clamp(stored,0,Capacity);
            if(stored<Capacity)Count++;
            art.Play("on",KAnim.PlayMode.Loop);
            if(art.HasAnimation("stored"))
                gauge=new MeterController(art,"rod_target","stored",Meter.Offset.Infront,Grid.SceneLayer.NoLayer);
            RefreshStorage();
            Subscribe((int)GameHashes.LogicEvent,OnSignal);
            if(status==null){
                status=new StatusItem("PuddingRodResult","{Result}","{Details}",
                    "",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                status.resolveStringCallback=(_,data)=>((LightningRod)data).Describe();
                status.resolveTooltipCallback=(_,data)=>((LightningRod)data).Details();
            }
            GetComponent<KSelectable>().AddStatusItem(status,this);
        }
        protected override void OnCleanUp()
        {
            if(stored<Capacity)Count--;
            base.OnCleanUp();
        }
        private void RefreshStorage()
        {
            // Send on spawn and on each threshold crossing, even without a visible meter.
            int next=stored==Capacity?1:0;
            if(ports && next!=lastOutput){
                lastOutput=next;
                ports.SendSignal(FullSignal,next);
            }
            if(shown==stored)return;
            var view=gauge?.meterController;
            if(view==null || view.CurrentAnim==null)return;
            view.SetPositionPercent((stored+.5f)/(Capacity+1));
            shown=stored;
        }
        internal void Begin()
        {
            winding=true;
            art.Play("charge",KAnim.PlayMode.Loop);
        }
        internal void Cancel()
        {
            if(winding && art)art.Play("on",KAnim.PlayMode.Loop);
            winding=false;
        }
        internal bool TryStore()
        {
            if(!winding || !Ready)return false;
            // A high input already present at handoff is not a new request.
            if(Green)high=true;
            if(++stored==Capacity)Count--;
            Cancel();
            RefreshStorage();
            return true;
        }
        private void OnSignal(object data)
        {
            if(synced && data is LogicValueChanged e && e.portID==Signal)
                ReadSignal(ports && ports.IsPortConnected(Signal) && (e.newValue&1)!=0);
        }
        public void Sim200ms(float dt)
        {
            // Establish the current level after the automation network is restored.
            // Loading a save on green cannot create a rising edge.
            if(!synced){high=Green;synced=true;}
            else ReadSignal(Green);
            RefreshStorage();
        }
        private void ReadSignal(bool green)
        {
            if(high==green)return;
            high=green;
            if(!green || stored==0 || !op || !op.IsOperational)return;
            if(stored--==Capacity)Count++;
            RefreshStorage();
            lastConverted=SlimeLife.ChargeNearbyPops(Cell);
            ChargeableCell.ChargeNearest(Cell);
            art.Play("discharge");
            art.Queue(winding?"charge":"on",KAnim.PlayMode.Loop);
        }
    }
}
