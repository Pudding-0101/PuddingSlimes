using System;
using HarmonyLib;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;
using TUNING;

namespace Pudding.Slimes.Chemistry
{
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class TrialFacilities
    {
        internal const string Bed="PuddingCrystalBed", Royal="PuddingRoyalCrystalBed", Extractor="PuddingEssenceExtractor";
        internal const string Seed="PuddingBedHighSeed";
        static void Prefix()
        {
            Register(Bed,Pick("普通晶床","Crystal Bed"),
                SlimeText.Fmt("高阶史莱姆核心是晶种。每批消耗 {0} kg 史莱姆凝胶和 5 kg 浓缩营养液，可采收 15 kg 结晶。",
                    "A High-Tier Core seeds the bed. Each batch consumes {0} kg of Slime Gel and 5 kg of Concentrated Nutrient Solution to grow 15 kg of crystals.",TrialBedRules.GelPerBatch(false)));
            Register(Royal,Pick("皇家晶床","Royal Crystal Bed"),
                Pick("彩虹核心是晶种。每批消耗 10 kg 皇家凝胶和 5 kg 浓缩营养液。",
                     "A Rainbow Core seeds the bed. Each batch consumes 10 kg of Royal Gel and 5 kg of Concentrated Nutrient Solution."));
            Register(Extractor,Pick("精华萃取器","Essence Extractor"),
                Pick("按 2∶1 连续消耗核心溶液和萃取剂。满速每 30 秒处理 100 kg 原液和 50 kg 萃取剂，合计产出 5 kg/s。催化时每 100 kg 原液消耗 500 g 结晶。精华萃取液浓度固定为 10%。缺料减速，出料仓满时暂停。管道连续排液，瓶装攒够一批再落地。",
                    "Continuously processes 100 kg of Core Solution and 50 kg of solvent per 30 s at full speed (5 kg/s combined output). Catalysis uses 500 g of crystal per 100 kg of Core Solution. Extract contains 10% essence. Low supply slows production. Full outlets pause it. Pipes discharge continuously and bottles drop in full lots."));
        }
        static void Register(string id,string name,string desc)
        {
            string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",name);
            Strings.Add(key+"DESC",desc);
            Strings.Add(key+"EFFECT",id==Extractor?
                Pick("左上进核心溶液，右上进萃取剂。左下绿色 1 号口排出精华萃取液，右下蓝色 2 号口排出萃余液。在液体管道视图中悬停查看出口详情。",
                "Feed solution at top left and solvent at top right. Green outlet 1 at bottom left carries extract. Blue outlet 2 at bottom right carries raffinate. Hover over an outlet in the Plumbing Overlay for details."):
                Pick("全程记录环境，成熟后由复制人采收。保持 20～25 ℃、每格气体 1.5～2.5 kg 和全暗更易长出完美结晶。",
                "Duplicants harvest mature crystals. Keep the bed dark, at 20–25 °C and 1.5–2.5 kg of gas per tile for the best quality."));
            SlimeBuildMenu.AddChemical(id);
        }
        internal static ManualDeliveryKG Delivery(GameObject go,Storage bin,Tag tag)
        {
            var d=go.AddComponent<ManualDeliveryKG>();
            d.SetStorage(bin);d.RequestedItemTag=tag;d.capacity=d.refillMass=bin.capacityKg;
            d.MinimumMass=.001f;d.FillToCapacity=false;
            d.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            d.Pause(true,"Preparing");
            return d;
        }
        internal static void Status(GameObject owner,ref StatusItem item,string id,string title,string hint,
            Func<string,object,string> summary,object target)
        {
            if(item==null){
                item=new StatusItem(id,title,hint,"",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                item.resolveStringCallback=(text,data)=>summary(text,data);
            }
            owner.GetComponent<KSelectable>().AddStatusItem(item,target);
        }
    }

    public abstract class TrialCrystalConfig:IBuildingConfig
    {
        internal abstract bool Royal {get;}
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(Royal?TrialFacilities.Royal:TrialFacilities.Bed,3,2,
                Royal?CrystalBedMotion.RoyalBank:CrystalBedMotion.OrdinaryBank,60,40f,
                new[]{200f,10f},new[]{"RefinedMetal",Royal?RocketSpecs.CoreMaterial:TrialFacilities.Seed},
                1600f,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            def.DefaultAnimState="idle";def.Overheatable=false;
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag){
            Prioritizable.AddRef(go);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<CrystalBedController>();
            var line=Port(go,0,1,0,WetIds.RichHash,5,5,true);
            go.AddOrGet<ChemPorts>().Bind(line);
            go.AddOrGet<CrystalHarvest>().Install(Royal,Bin(go,TrialBedRules.GelPerBatch(Royal)),line);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>Preview(go);
    }
    public sealed class OrdinaryCrystalConfig:TrialCrystalConfig {internal override bool Royal=>false;}
    public sealed class RoyalCrystalConfig:TrialCrystalConfig {internal override bool Royal=>true;}

    internal sealed class TrialBedRules:ICrystalBedRules
    {
        internal static int GelPerBatch(bool royal)=>royal?10:30;
        public bool Recipe(bool bed,bool royal,out CrystalBedRecipe recipe)
        {
            recipe=new CrystalBedRecipe{GelKg=GelPerBatch(royal),ConcentrateKg=5,ProductKg=15,Seconds=royal?600:300};
            return bed==royal;
        }
        public bool Evaluate(bool royal,float kelvin,float gasKg,int lux,out double rate,out CrystalBedExposure score)
        {
            double Fit(double v,double center,double range,double span)=>
                Math.Max(0,1-Math.Max(0,Math.Abs(v-center)-range)/span);
            score=new CrystalBedExposure{Temperature=Fit(kelvin,295.65,2.5,25),
                Pressure=Fit(gasKg,2,.5,1.5),Light=Fit(lux,0,0,1000)};
            rate=1;return true;
        }
        public int Grade(bool royal,CrystalBedExposure e){
            double q=(e.Temperature+e.Pressure+e.Light)/3;
            return Extraction.PrefabGrade(q>=.999999?4:1+(int)Math.Floor(3*Math.Max(0,q)));
        }
    }

    public sealed class CrystalHarvest:Workable,ISim200ms
    {
        [SerializeField] bool royal;
        [SerializeField] Storage gel,fluid;
        [SerializeField] ManualDeliveryKG delivery;
        CrystalBedController bed;
        ChemPorts ports;
        Chore task;
        long ticket;
        bool bound;
        static StatusItem status;
        internal void Install(bool isRoyal,Storage solids,ChemLine solution)
        {
            royal=isRoyal;gel=solids;fluid=solution.tank;
            delivery=TrialFacilities.Delivery(gameObject,gel,royal?"PuddingRoyalGel":"PuddingSlimeGel");
            ConfigureSupplies(solution.fetch);
        }

        // The bed debits both ingredients every 200 ms. Requesting a top-up after
        // each debit keeps a sweeper busy carrying a few grams between full bins.
        static void ConfigureRefill(ManualDeliveryKG input,float capacity)
        {
            input.capacity=capacity;
            input.refillMass=capacity*.2f;
            input.FillToCapacity=false;
        }
        void ConfigureSupplies(ManualDeliveryKG bottles)
        {
            // Old ordinary beds had a 10 kg bin. Keep the inventory and batch in progress.
            gel.capacityKg=TrialBedRules.GelPerBatch(royal);
            ConfigureRefill(delivery,gel.capacityKg);
            ConfigureRefill(bottles,fluid.capacityKg);
        }
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            requireMinionToWork=true;
            showProgressBar=true;resetProgressOnStop=true;
            SetOffsets(new[]{new CellOffset(0,0)});
            SetWorkTime(6);
            overrideAnims=new[]{Assets.GetAnim("anim_interacts_musher_kanim")};
            synchronizeAnims=false;
        }
        internal bool ResolveSetup()
        {
            ports=GetComponent<ChemPorts>();
            if(ports==null || !ports.Resolve())return false;
            var config=ports.Template<CrystalHarvest>();
            if(config==null)return ports.InvalidLayout("crystal bed template");
            royal=config.royal;
            gel=ports.Local(config.gel);
            fluid=ports.Local(config.fluid);
            delivery=ports.Local(config.delivery);
            var bottles=ports.Delivery(0);
            if(gel==null || fluid==null || delivery==null || bottles==null || fluid!=ports.Tank(0))
                return ports.InvalidLayout("crystal bed inputs");
            if(delivery.DebugStorage!=gel)delivery.SetStorage(gel);
            ConfigureSupplies(bottles);
            return true;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(!ResolveSetup())return;
            bed=GetComponent<CrystalBedController>();
            bound=bed.Bind(royal,gel,fluid,WetIds.Rich,Grid.CellAbove(GetComponent<Building>().NaturalBuildingCell()),new TrialBedRules());
            TrialFacilities.Status(gameObject,ref status,"PuddingCrystalGrowth",Pick("结晶生长","Crystal growth"),
                Pick("20～25 ℃、每格气体 1.5～2.5 kg、全暗。缺料时暂停生长。","20–25 °C, 1.5–2.5 kg gas per tile, darkness. Missing inputs pause growth."),
                (_,obj)=>((CrystalHarvest)obj).Label(),this);
        }
        string Label()=>bed.Mature?Pick("结晶成熟 · 等待采收","Mature · Awaiting harvest"):
            (gel.ExactMassStored()>0 && fluid.ExactMassStored()>0?Pick("结晶生长 ","Growth "):Pick("等待凝胶或浓缩营养液 ","Waiting for gel or concentrate "))+
                bed.Progress.ToString("P0");
        public void Sim200ms(float dt)
        {
            if(!bound)return;
            if(!bed.Active)bed.Begin(royal);
            bool open=bed.Active && !bed.Mature;
            ports.Gate(0,open);
            delivery.Pause(!open,"Crystal growth");
            if(!bed.Mature || task!=null || worker!=null)return;
            ticket=bed.Ticket;
            SetWorkTime(6);
            task=new WorkChore<CrystalHarvest>(Db.Get().ChoreTypes.Harvest,this,
                on_end:c=>{if(task==c)task=null;},schedule_block:Db.Get().ScheduleBlockTypes.Work,
                is_preemptable:true,allow_prioritization:true);
        }
        protected override bool OnWorkTick(WorkerBase w,float dt)
        {
            bed.HarvestPose(ticket,Math.Max(0,Math.Min(1,GetPercentComplete())));
            return base.OnWorkTick(w,dt);
        }
        protected override void OnStopWork(WorkerBase w){bed.CancelHarvest(ticket);base.OnStopWork(w);}
        protected override void OnCompleteWork(WorkerBase w){bed.TryHarvest(ticket);base.OnCompleteWork(w);}
        protected override void OnCleanUp(){task?.Cancel("Bed removed");base.OnCleanUp();}
    }
}
