using System;
using System.Collections.Generic;
using KSerialization;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Actions=Pudding.Slimes.Chemistry.CellarBuildings;

namespace Pudding.Slimes
{
    public sealed class TntDispenserConfig : IBuildingConfig
    {
        public const string ID="PuddingTntDispenser";
        public override BuildingDef CreateBuildingDef()
        {
            var d=BuildingTemplates.CreateBuildingDef(ID,1,1,"pudding_tnt_dispenser_kanim",30,30f,
                new[]{200f},new[]{"Obsidian"},1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            d.PermittedRotations=PermittedRotations.FlipH;
            d.RequiresPowerInput=true;
            d.EnergyConsumptionWhenActive=120f;
            d.AudioCategory="Metal";
            d.LogicInputPorts=new List<LogicPorts.Port>{
                LogicPorts.Port.InputPort(TntDispenser.Signal,new CellOffset(0,0),
                    Pick("发射信号","Launch signal"),
                    Pick("红转绿时申请发射一次。持续绿色不会重复。","Request a single launch on a rising edge. Holding green does not repeat."),
                    Pick("准备接收下一次绿色信号。","Arm the next rising edge."),false,false)};
            return d;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag)
        {
            Prioritizable.AddRef(go);
            var bin=go.AddOrGet<Storage>();
            bin.capacityKg=BlastMath.DispenserCapacityKg;
            bin.allowItemRemoval=false;
            bin.storageFilters=new List<Tag>{PopTrial.Token};
            bin.showInUI=true;
            bin.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
            // Native machine requests are shared by Duplicants and Auto-Sweepers.
            // The armed projectile is a different, non-pickupable prefab.
            var f=go.AddOrGet<ManualDeliveryKG>();
            f.SetStorage(bin);
            f.RequestedItemTag=PopTrial.Token;
            f.capacity=BlastMath.DispenserCapacityKg;
            f.refillMass=BlastMath.RefillBelow(1);
            f.MinimumMass=1;
            f.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<TntDispenser>();
        }
    }
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class TntDispenser : KMonoBehaviour,IMultiSliderControl,ISliderControl,ISim200ms,ISaveLoadable
    {
        internal static readonly HashedString Signal=new HashedString("PuddingLaunch");
        internal const string Slider="STRINGS.UI.UISIDESCREENS.PUDDING_TNT_RANGE.";
        [Serialize] int target=1;
        [Serialize] int count=1;
        // A saved one-second launch keeps the amount accepted on the rising edge.
        [Serialize] int queuedCount=1;
        ISliderControl[] controls;
        public string SidescreenTitleKey=>Slider+"PANEL";
        public bool SidescreenEnabled()=>true;
        public ISliderControl[] sliderControls=>controls??(controls=new ISliderControl[]{this,new BatchSlider(this)});

        sealed class BatchSlider : ISliderControl
        {
            readonly TntDispenser owner;
            internal BatchSlider(TntDispenser owner){this.owner=owner;}
            public string SliderTitleKey=>Slider+"COUNT";
            public string SliderUnits=>Pick(" 枚"," TNT");
            public int SliderDecimalPlaces(int i)=>0;
            public float GetSliderMin(int i)=>1;
            public float GetSliderMax(int i)=>BlastMath.MaxShotCount;
            public float GetSliderValue(int i)=>BlastMath.ShotCount(owner.count);
            public void SetSliderValue(float value,int i){
                int next=BlastMath.ShotCount((int)Math.Round(value));
                if(next==owner.count)return;
                owner.count=next;
                owner.RefreshSupply();
            }
            public string GetSliderTooltipKey(int i)=>Slider+"COUNT_TOOLTIP";
            public string GetSliderTooltip(int i){
                float kg=BlastMath.BatchKg(owner.count);
                int bonus=BlastMath.TntReachBonus(kg);
                int width=2*(new BlastSpec(false).Reach+bonus)+1;
                int royal=2*(new BlastSpec(true).Reach+bonus)+1;
                return Fmt("每枚 10 kg，本次共 {0} kg。低于 {3} kg 时补至 200 kg。\n收能范围　普通 {1}×{1} 格，皇家 {2}×{2} 格。\n库存不足时不发射，补足后需重新发送绿色信号。",
                    "10 kg each, {0} kg per launch. Below {3} kg, refill to 200 kg.\nCollection area: standard {1}×{1}, royal {2}×{2}.\nIf stock is short, refill and send a new green signal.",kg,width,royal,BlastMath.RefillBelow(owner.count));
            }
        }
        [Serialize] bool high,requested;
        [Serialize] int ticks;
        Storage bin;
        ManualDeliveryKG delivery;
        Operational power;
        LogicPorts ports;
        Building building;
        float recoil;
        public string SliderTitleKey=>Slider+"TITLE";
        public string SliderUnits=>Pick(" 格"," tiles");
        public int SliderDecimalPlaces(int i)=>0;
        public float GetSliderMin(int i)=>1;
        public float GetSliderMax(int i)=>3;
        public float GetSliderValue(int i)=>target;
        public string GetSliderTooltipKey(int i)=>Slider+"TOOLTIP";
        public string GetSliderTooltip(int i)=>Fmt("水平射程 {0} 格，遇到实体格提前停下。出膛后倒计时 5 秒，落地后才会被其他爆炸引爆。","Travels up to {0} tiles horizontally, stopping at a solid tile. The 5-second fuse starts at launch. Other blasts can trigger TNT only after it lands.",target);
        public void SetSliderValue(float value,int i){target=Mathf.Clamp(Mathf.RoundToInt(value),1,3);}
        protected override void OnSpawn()
        {
            base.OnSpawn();
            bin=GetComponent<Storage>();
            power=GetComponent<Operational>();
            ports=GetComponent<LogicPorts>();
            building=GetComponent<Building>();
            target=Mathf.Clamp(target,1,3);
            delivery=GetComponent<ManualDeliveryKG>();
            count=BlastMath.ShotCount(count);
            queuedCount=BlastMath.ShotCount(queuedCount);
            RefreshSupply();
            Subscribe((int)GameHashes.LogicEvent,OnSignal);
            Actions.Play(gameObject,"idle");
        }
        void RefreshSupply()
        {
            if(delivery is null)return;
            delivery.refillMass=BlastMath.RefillBelow(count);
            if(delivery.isSpawned)delivery.UpdateDeliveryState();
        }
        void OnSignal(object arg)
        {
            if(arg is LogicValueChanged value && value.portID==Signal)Read((value.newValue&1)!=0);
        }
        void Read(bool green)
        {
            if(!requested && green && !high){
                queuedCount=BlastMath.RequestCount(high,green,count,bin.GetAmountAvailable(PopTrial.Token));
                requested=queuedCount>0;
            }
            high=green;
        }
        public void Sim200ms(float dt)
        {
            Read(ports.IsPortConnected(Signal) && (ports.GetInputValue(Signal)&1)!=0);
            float kg=BlastMath.BatchKg(queuedCount);
            if(requested && bin.GetAmountAvailable(PopTrial.Token)<kg){requested=false;ticks=0;}
            var prefab=Assets.TryGetPrefab(BlastFlightConfig.ID);
            int cell=building.NaturalBuildingCell();
            int direction=building.GetRotatedOffset(new CellOffset(1,0)).x;
            int first=BlastFlight.Step(cell,direction,0);
            bool clear=first!=Grid.InvalidCell && !Grid.IsSolidCell(first);
            bool run=requested && power.IsOperational && prefab && clear;
            if(run && ticks>=5)
            {
                float temp=bin.FindFirst(PopTrial.Token).GetComponent<PrimaryElement>().Temperature;
                bin.ConsumeAndGetDisease(PopTrial.Token,kg,out var used,out _,out _);
                if(used>=kg-.0001f)
                {
                    // Identical trajectories share one countdown. BlastWorld resolves co-located TNT by total mass.
                    var obj=Util.KInstantiate(prefab,Grid.CellToPosCCC(first,Grid.SceneLayer.Ore));
                    obj.GetComponent<PrimaryElement>().Mass=used;
                    obj.GetComponent<BlastFlight>().Launch(direction,target);
                    obj.SetActive(true);
                    recoil=.4f;
                }
                else if(used>0)Goods.Drop(PopTrial.Token,transform.GetPosition(),used,temp);
                requested=false;ticks=0;run=false;
            }
            if(run)ticks++;
            if(power.IsActive!=run)power.SetActive(run);
            Actions.Play(gameObject,recoil>0?"pulse":run?"working_loop":requested?"ready":"idle");
            recoil=Math.Max(0,recoil-dt);
        }
    }

    // The flying entity is deliberately not loose inventory. It cannot be fetched, stacked
    // with other debris, or reloaded into a second machine while counting down.
    public sealed class BlastFlightConfig : IEntityConfig
    {
        internal const string ID="PuddingAirborneCharge";
        public GameObject CreatePrefab()
        {
            var o=EntityTemplates.CreateEntity(ID,Pick("TNT（倒计时）","TNT (countdown)"),true);
            var a=o.AddOrGet<KBatchedAnimController>();
            a.AnimFiles=new[]{Assets.GetAnim("pudding_item_tntculture_kanim")};
            a.initialAnim="countdown";
            a.sceneLayer=Grid.SceneLayer.Ore;
            var m=o.AddOrGet<PrimaryElement>();
            m.ElementID=SimHashes.Creature;m.Mass=BlastMath.ShotKg;
            o.AddOrGet<BlastFlight>();
            return o;
        }
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
    }
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BlastFlight : KMonoBehaviour,ISim200ms,ISaveLoadable
    {
        [Serialize] int direction,steps;
        [Serialize] int left;
        static int flightRevision;
        static readonly HashSet<BlastFlight> flying=new HashSet<BlastFlight>();
        static StatusItem timer;
        internal void Launch(int sign,int tiles){direction=sign;steps=tiles-1;left=25;}
        internal static int Step(int cell,int dx,int dy)
        {
            if(!Grid.IsWorldValidCell(cell))return Grid.InvalidCell;
            var p=Grid.CellToXY(cell);
            return BlastEvents.At(Grid.WorldIdx[cell],p.x+dx,p.y+dy);
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(left<=0){Util.KDestroyGameObject(gameObject);return;}
            flying.Add(this);flightRevision++;
            if(timer==null)
            {
                timer=new StatusItem("PuddingFlightTimer",Pick("倒计时","Countdown"),Pick("由 TNT 发射器投出。","Launched by a TNT Dispenser."),"",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                timer.resolveStringCallback=(_,item)=>{
                    var flight=(BlastFlight)item;
                    return Fmt("TNT ×{0}　剩余 {1:0.0} 秒","TNT ×{0}   {1:0.0} s left",
                        Mathf.RoundToInt(flight.GetComponent<PrimaryElement>().Mass/BlastMath.ShotKg),flight.left*.2f);
                };
            }
            GetComponent<KSelectable>().AddStatusItem(timer,this);
            GetComponent<KBatchedAnimController>().Play("countdown",KAnim.PlayMode.Loop);
        }
        protected override void OnCleanUp(){flying.Remove(this);base.OnCleanUp();}
        static int FlightCell(BlastFlight f)=>f && f.left>0?Grid.PosToCell(f.gameObject):Grid.InvalidCell;
        internal static float Collect(int cell,ref FlightCells<BlastFlight> index)
        {
            if(flying.Count==0)return 0;
            if(index==null)index=new FlightCells<BlastFlight>();
            var shots=index.At(cell,flightRevision,flying,FlightCell);
            if(shots==null)return 0;
            // A floor can disappear without the shot moving. Inspect it at collection
            // time, not when building the position index or loading a saved shot.
            int below=Step(cell,0,-1);
            bool supported=below!=Grid.InvalidCell && Grid.IsSolidCell(below);
            float kg=0;
            foreach(var f in shots)
                if(FlightCell(f)==cell && BlastMath.CanChainFlight(f.steps,supported) && flying.Contains(f))
                    kg+=f.Consume();
            return kg;
        }
        float Consume()
        {
            var m=GetComponent<PrimaryElement>();
            float kg=m.Mass;
            left=0;flying.Remove(this);
            m.Mass=0;
            Util.KDestroyGameObject(gameObject);
            return kg;
        }
        public void Sim200ms(float dt)
        {
            if(left<=0)return;
            int cell=Grid.PosToCell(gameObject);
            int next=steps>0?Step(cell,direction,0):Step(cell,0,-1);
            if(next!=Grid.InvalidCell && !Grid.IsSolidCell(next))
            {
                transform.SetPosition(Grid.CellToPosCCC(next,Grid.SceneLayer.Ore));
                cell=next;flightRevision++;
                if(steps>0)steps--;
            }
            else steps=0;
            if(--left==0)
            {
                float kg=Consume();
                if(kg>0)BlastWorld.StartTnt(cell,kg);
            }
        }
    }
}
