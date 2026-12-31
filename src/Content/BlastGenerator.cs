using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using TUNING;
using static Pudding.Slimes.SlimeText;
using UIActions=Pudding.Slimes.Chemistry.CellarBuildings;

namespace Pudding.Slimes
{
    public sealed class BlastGeneratorConfig : BlastConfigBase
    {
        public const string ID="PuddingBlastGenerator";
        protected override bool Royal => false;
    }
    public sealed class RoyalBlastGeneratorConfig : BlastConfigBase
    {
        public const string ID="PuddingRoyalBlastGenerator";
        protected override bool Royal => true;
        public override string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
    }
    public abstract class BlastConfigBase : IBuildingConfig
    {
        protected abstract bool Royal { get; }
        internal static string[] Materials(bool royal)=>
            new[]{royal?RocketSpecs.Alloy:Construction.HighStrengthAlloy,"Obsidian"};
        internal static float[] Costs(bool royal)
        {
            float kg=royal?200f:100f;
            return new[]{kg,kg};
        }
        public override BuildingDef CreateBuildingDef()
        {
            var spec=new BlastSpec(Royal);
            string id=Royal?RoyalBlastGeneratorConfig.ID:BlastGeneratorConfig.ID;
            string art=Royal?"pudding_royal_blast_generator_kanim":"pudding_blast_generator_kanim";
            var def=BuildingTemplates.CreateBuildingDef(id,BlastSpec.Width,BlastSpec.Height,art,30,30f,Costs(Royal),
                Materials(Royal),1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NOISY.TIER1,decor:BUILDINGS.DECOR.NONE);
            def.RequiresPowerOutput=true;
            def.PowerOutputOffset=new CellOffset(BlastSpec.DriveX,0);
            def.GeneratorWattageRating=spec.PowerW;
            def.GeneratorBaseCapacity=spec.PowerW;
            def.SelfHeatKilowattsWhenActive=spec.Heat;
            def.OverheatTemperature=273.15f+spec.OverheatC;
            def.ViewMode=OverlayModes.Power.ID;
            def.AudioCategory="Metal";
            def.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(BlastSpec.DriveX,0));
            def.LogicOutputPorts=new List<LogicPorts.Port>{
                LogicPorts.Port.OutputPort(BlastGenerator.Level,new CellOffset(BlastSpec.BatteryX,0),Pick("爆震能储量","Blast energy level"),
                  Pick("储能达到或超过设定百分比。","At or above the selected charge."),
                  Pick("储能低于设定百分比。","Below the selected charge."),false,false)};
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag)
        {
            // Keep the original storage component so existing saves deserialize the
            // actual crystal, including its PopProgress. It is never refilled.
            var legacy=go.AddOrGet<Storage>();
            legacy.capacityKg=0;
            legacy.showInUI=false;
            legacy.allowItemRemoval=false;
            legacy.storageFilters=new List<Tag>();
        }
        void ShowCollection(GameObject go)
        {
            int radius=new BlastSpec(Royal).Reach;
            var range=go.AddOrGet<RangeVisualizer>();
            range.OriginOffset=new Vector2I(BlastSpec.DriveX,0);
            range.RangeMin=new Vector2I(-radius,-radius);
            range.RangeMax=new Vector2I(radius,radius);
            range.TestLineOfSight=false;
            range.BlockingTileVisible=true;
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ShowCollection(go);
        public override void DoPostConfigureComplete(GameObject go)
        {
            ShowCollection(go);
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<Generator>().powerDistributionOrder=10;
            if(Royal)go.AddOrGet<AlloyRepair>();
            go.AddOrGet<BlastGenerator>();
        }
    }

    // All distances use integer cell centres. Snapshot the event once; an overlapping generator
    // receives its own offer, never a share of another generator's balance.
    internal static class BlastEvents
    {
        static long sequence;
        static readonly Queue<BlastPulse> inbox=new Queue<BlastPulse>();
        static bool dispatching;
        internal static long PublishTnt(int cell,float kg)=>Publish(cell,BlastOrigin.Tnt,kg);
        internal static long PublishPop(int cell,bool charged)=>Publish(cell,charged?BlastOrigin.ChargedPop:BlastOrigin.Pop,0);
        internal static int At(int world,int x,int y)
        {
            if(x<0 || x>=Grid.WidthInCells || y<0 || y>=Grid.HeightInCells)return Grid.InvalidCell;
            int cell=Grid.XYToCell(x,y);
            return Grid.IsWorldValidCell(cell) && Grid.WorldIdx[cell]==world ? cell : Grid.InvalidCell;
        }
        static long Publish(int cell,BlastOrigin type,float kg)
        {
            if(!Grid.IsWorldValidCell(cell))return 0;
            var pos=Grid.CellToXY(cell);
            var p=new BlastPulse(++sequence,Grid.WorldIdx[cell],pos.x,pos.y,type,kg);
            if(p.BaseKJ<=0)return 0;
            inbox.Enqueue(p);
            if(dispatching)return p.Id;
            dispatching=true;
            try
            {
                while(inbox.Count>0)
                {
                    var next=inbox.Dequeue();
                    // Scan the widest possible receiver for this pulse. Each
                    // flywheel then applies its own reach and remaining capacity.
                    int radius=new BlastSpec(true).ReachFor(next);
                    for(int y=next.Y-radius;y<=next.Y+radius;y++)
                    for(int x=next.X-radius;x<=next.X+radius;x++)
                    {
                        int at=At(next.World,x,y);
                        if(at==Grid.InvalidCell)continue;
                        var obj=Grid.Objects[at,(int)ObjectLayer.Building];
                        if(obj && obj.TryGetComponent<BlastGenerator>(out var receiver))
                            receiver.Receive(next,at,x,y);
                    }
                }
            }
            finally {dispatching=false;inbox.Clear();}
            return p.Id;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BlastGenerator : KMonoBehaviour,ISim200ms,ISaveLoadable,ISingleSliderControl
    {
        internal static readonly HashedString Level=new HashedString("PuddingBlastLevel");
        internal const string Slider="STRINGS.UI.UISIDESCREENS.PUDDING_BLAST_LEVEL.";
        [Serialize] int threshold=50;
        LogicPorts ports;
        int state=-1;
        MeterController battery;
        int shown=-1;
        void RefreshGauge()
        {
            var display=battery?.meterController;
            if(display==null || display.CurrentAnim==null)return;
            int frame=spec.MeterFrame(stored);
            if(frame==shown)return;
            display.SetPositionPercent((frame+.5f)/BlastSpec.MeterFrames);
            shown=frame;
        }
        public string SliderTitleKey=>Slider+"TITLE";
        public string SliderUnits=>"%";
        public int SliderDecimalPlaces(int i)=>0;
        public float GetSliderMin(int i)=>0;
        public float GetSliderMax(int i)=>100;
        public float GetSliderValue(int i)=>threshold;
        public string GetSliderTooltipKey(int i)=>Slider+"TOOLTIP";
        public string GetSliderTooltip(int i)=>Fmt("储能达到 {0}% 输出绿色，低于此值输出红色。","Green at or above {0}% charge. Red below.",threshold);
        public void SetSliderValue(float value,int i){threshold=Mathf.Clamp(Mathf.RoundToInt(value),0,100);Signal();}
        void Signal()
        {
            RefreshGauge();
            if(!ports)return;
            int next=spec.Green(stored,threshold)?1:0;
            if(next!=state){state=next;ports.SendSignal(Level,next);}
        }
        [Serialize] double stored;
        [Serialize] double lastInput,lastLoss;
        long last;
        float pulse;
        Generator source;
        Operational power;
        BuildingHP hp;
        BlastSpec spec;
        static StatusItem notice;
        static readonly HashSet<BlastGenerator> collectors=new HashSet<BlastGenerator>();
        internal bool CanCollect(int world)
        {
            if(!hp || hp.IsBroken || !gameObject.activeInHierarchy)return false;
            int center=Grid.PosToCell(gameObject);
            return Grid.IsWorldValidCell(center) && Grid.WorldIdx[center]==world &&
                Grid.Objects[center,(int)ObjectLayer.Building]==gameObject;
        }
        // Reuse storage only. Never reuse navigation results across creatures or searches.
        [System.ThreadStatic] static Dictionary<int,BurstStand> standScratch;
        internal static BlastGenerator FindStand(Navigator nav,int origin,bool charged,HashSet<int> rejected,out int goal)
        {
            int world=Grid.WorldIdx[origin];
            var best=new BurstStand();
            var stands=standScratch??new Dictionary<int,BurstStand>();
            standScratch=null;
            BlastGenerator target=null;
            foreach(var unit in collectors){
                if(!unit || !unit.CanCollect(world))continue;
                var center=Grid.CellToXY(Grid.PosToCell(unit.gameObject));
                var model=unit.spec;
                int radius=model.Reach;
                for(int dy=-radius;dy<=radius;dy++)
                for(int dx=-radius;dx<=radius;dx++){
                    int cell=BlastEvents.At(world,center.x+dx,center.y+dy);
                    if(cell<0 || Grid.IsSolidCell(cell) || rejected?.Contains(cell)==true)continue;
                    int cost=stands.TryGetValue(cell,out var previous)?previous.Cost:cell==origin?0:nav.GetNavigationCost(cell);
                    if(cost<0 || cost==int.MaxValue){
                        if(!stands.ContainsKey(cell))stands[cell]=new BurstStand{Cost=-1};
                        continue;
                    }
                    var pulse=new BlastPulse(1,world,center.x+dx,center.y+dy,
                        charged?BlastOrigin.ChargedPop:BlastOrigin.Pop,0);
                    if(best.Consider(stands,cell,cost,model.Offer(pulse,world,center.x,center.y),model.Capacity-unit.stored))
                        target=unit;
                }
            }
            stands.Clear();
            standScratch=stands;
            goal=best.Found?best.Cell:Grid.InvalidCell;
            return target;
        }
        protected override void OnCleanUp()
        {
            collectors.Remove(this);
            base.OnCleanUp();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            spec=new BlastSpec(gameObject.PrefabID()==RoyalBlastGeneratorConfig.ID);
            threshold=Mathf.Clamp(threshold,0,100);
            if(!(stored>=0))stored=0;
            stored=Math.Min(stored,spec.Capacity);
            ports=GetComponent<LogicPorts>();
            var legacy=GetComponent<Storage>();
            if(legacy!=null && legacy.items.Count>0)legacy.DropAll();
            source=GetComponent<Generator>();
            power=GetComponent<Operational>();
            hp=GetComponent<BuildingHP>();
            if(notice==null)
            {
                notice=new StatusItem("PuddingBlastCharge","{Charge}",Pick("收集附近的爆震能。储能已满时，多余能量会损失。","Collects nearby blast energy. Excess energy is lost at full charge."),"",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                notice.resolveStringCallback=(_,o)=>((BlastGenerator)o).Describe();
            }
            GetComponent<KSelectable>().AddStatusItem(notice,this);
            UIActions.Play(gameObject,stored>0?"ready":"idle");
            var view=GetComponent<KBatchedAnimController>();
            if(view!=null && view.HasAnimation("charge"))
                battery=new MeterController(view,"battery_target","charge",Meter.Offset.Infront,Grid.SceneLayer.NoLayer);
            Signal();
            collectors.Add(this);
        }
        string Describe()
        {
            string title=Fmt("爆震能 {0:0.##} / {1} kJ","Blast energy {0:0.##} / {1} kJ",stored,spec.Capacity);
            if(lastInput>0 || lastLoss>0)title+=Fmt("\n上次收集 {0:0.##} kJ，溢出 {1:0.##} kJ","\nLast capture {0:0.##} kJ, lost {1:0.##} kJ",lastInput,lastLoss);
            return title;
        }
        internal void Receive(BlastPulse p,int cell,int x,int y)
        {
            // Both tiles occur in Grid.Objects. Only the flywheel may accept a pulse.
            if(!hp || hp.IsBroken || Grid.PosToCell(gameObject)!=cell)return;
            double saved=spec.Accept(p,Grid.WorldIdx[cell],x,y,ref last,ref stored,out var loss);
            if(saved==0 && loss==0)return;
            lastInput=saved;lastLoss=loss;
            Signal();
            if(saved>0)pulse=.4f;
        }
        public void Sim200ms(float dt)
        {
            double j=spec.Generate(ref stored,dt,power.IsOperational && source.CircuitID!=ushort.MaxValue);
            if(power.IsActive!=(j>0))power.SetActive(j>0);
            if(j>0)source.GenerateJoules((float)j);
            Signal();
            UIActions.Play(gameObject,j>0?"working_loop":pulse>0?"pulse":stored>0?"ready":"idle");
            pulse=Math.Max(0,pulse-dt);
        }
    }
}
