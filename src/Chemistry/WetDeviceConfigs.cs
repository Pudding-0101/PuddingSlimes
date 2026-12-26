using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using Item=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Supply only approved values in another partial implementing Configure().
    // An unset device has no prefab, build button, research UI or fetch jobs.
    internal static partial class WetChemSettings
    {
        internal sealed class Build
        {
            internal string Tech {get;set;} // null = pending, "" = explicitly available at start
            internal string[] Materials {get;set;}
            internal float[] Mass {get;set;}
            internal int HP {get;set;}
            internal float Seconds {get;set;}
            internal float MeltK {get;set;}
            internal bool Ready => Tech!=null && HP>0 && Positive(Seconds,MeltK) &&
                Mass!=null && Mass.Length>0 && Materials!=null && Mass.Length==Materials.Length &&
                Array.TrueForAll(Materials,s=>!string.IsNullOrWhiteSpace(s)) && Positive(Mass);
        }
        internal static readonly Build Bench=new Build(), Tank=new Build(), Still=new Build();
        internal static float? DissolveSeconds {get;set;}
        internal static float DiluteSeconds {get;set;}
        internal static float FlocSeconds {get;set;}
        internal static float SettleSeconds {get;set;}
        internal static float AcceleratedSeconds {get;set;}
        internal static float TankOutputKgS {get;set;}
        internal static CellOffset? TankOutlet {get;set;}
        internal static float Watts {get;set;}
        internal static float HeatSeconds {get;set;}
        internal static float DistillSeconds {get;set;}
        internal static float HeaterKDTUPerSecond {get;set;}
        internal static float CoolantBufferKg {get;set;}
        internal static float CoolantKgS {get;set;}
        internal static float ProductKgS {get;set;}
        internal static float CoolantLimitK {get;set;}
        static WetChemSettings(){Configure();}
        static partial void Configure();
        static bool Positive(params float[] a)=>Array.TrueForAll(a,v=>v>0 && !float.IsInfinity(v));
        internal static bool Ready(Build b)
        {
            if(!b.Ready)return false;
            if(b==Bench)return Positive(DiluteSeconds,FlocSeconds);
            if(b==Tank)return Positive(SettleSeconds,AcceleratedSeconds,TankOutputKgS) &&
                AcceleratedSeconds<SettleSeconds && TankOutlet.HasValue &&
                TankOutlet.Value.x>=0 && TankOutlet.Value.x<=1 && TankOutlet.Value.y>=0 && TankOutlet.Value.y<=2;
            return b==Still && Positive(Watts,HeatSeconds,DistillSeconds,HeaterKDTUPerSecond,
                CoolantBufferKg,CoolantKgS,ProductKgS,CoolantLimitK);
        }
    }

    internal static class WetIds
    {
        internal const string Mix="PuddingBasicChemicalStation", Settle="PuddingSettlingTank", Distill="PuddingDistiller";
        internal const string Dust="PuddingDirtyGelDust", Diluted="PuddingDilutedGel", Floc="PuddingFlocculant",
            Mud="PuddingGelSediment", Nutrient="PuddingBasicNutrient", Rich="PuddingConcentratedNutrient";
        internal const string AlcoholGel="PuddingEthanolDilutedGel", AlcoholFeed="PuddingEthanolNutrient";
        internal static readonly SimHashes AlcoholGelHash=HashOf(AlcoholGel), AlcoholFeedHash=HashOf(AlcoholFeed);
        internal static SimHashes HashOf(string id)=>(SimHashes)Hash.SDBMLower(id);
        internal static readonly SimHashes FeedHash=HashOf(Nutrient), RichHash=HashOf(Rich), DilutedHash=HashOf(Diluted);
    }

    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class WetRegistration
    {
        static void Prefix(ref List<Type> types)
        {
            // Do not alter shared type discovery for other loaders.
            var list=new List<Type>(types);
            Register(typeof(BasicChemicalStationConfig),WetChemSettings.Bench,WetIds.Mix,
                Pick("基础化学调配台","Basic Chemical Station"),
                Pick("用瓶装清水或乙醇稀释瓶装污浊凝胶或污浊凝胶粉尘，也可将沙子与史莱姆凝胶混合制成絮凝剂。","Dilute bottled Dirty Gel or Dirty Gel Dust with bottled Water or Ethanol, or mix Sand with Slime Gel to make Flocculant."),
                Pick("复制人按订单操作。稀释凝胶液装瓶落地，絮凝剂以固体落地。","Duplicants fill orders. Drops bottled Diluted Gel or solid Flocculant."));
            Register(typeof(SettlingTankConfig),WetChemSettings.Tank,WetIds.Settle,
                Pick("沉降桶","Settling Tank"),
                Pick("不耗电。按批静置分层，沉降完成后可用管道连续排出清液。","Settles Diluted Gel or Sulfurous Seawater in batches without power. Once settled, the clear liquid drains continuously through the pipe."),
                Pick($"每批 100 kg 水基或醇基稀释凝胶液自然沉降需 {WetChemSettings.SettleSeconds} 秒，产出 80 kg 营养液和 20 kg 底泥。加入 1 kg 絮凝剂后只需 {WetChemSettings.AcceleratedSeconds} 秒，底泥增至 21 kg。\n含硫海水无法自然沉降。每批 100 kg 海水必须加入 1 kg 絮凝剂，产出 85 kg 污染水、10 kg 硫和 6 kg 工业污泥。液体由右下绿色 1 号口排出。",
                    $"100 kg of water- or ethanol-based Diluted Gel settles in {WetChemSettings.SettleSeconds} s, yielding 80 kg of nutrient solution and 20 kg of sediment. Adding 1 kg of Flocculant cuts settling to {WetChemSettings.AcceleratedSeconds} s and yields 21 kg of sediment.\nSulfurous Seawater cannot settle naturally. Each 100 kg batch requires 1 kg of Flocculant and yields 85 kg of Polluted Water, 10 kg of Sulfur and 6 kg of Industrial Sludge. Liquids drain through green outlet 1 at bottom right."));
            Register(typeof(NutrientDistillerConfig),WetChemSettings.Still,WetIds.Distill,
                Pick("蒸馏器","Distiller"),
                Pick("连续蒸馏水基、醇基营养液或精华萃取液。管道随产随排，瓶装攒满一批落地。启用并供电时，冷却液持续回流，待机时保持原温。冷却能力不足时减速，回流堵塞时暂停。合计产出上限 5 kg/s，不计冷却液。按实际加热量耗电，每瓦提供 1.2 kDTU/s，最高 2,000 W。每 100 kg 萃取液产出 10 kg 原浆、45 kg 对应萃取剂和 45 kg 瓶装废液。","Continuously distills nutrients or essence extract. Pipes discharge as products form. Bottles drop in full lots. Coolant circulates while enabled and powered, passing through unheated when idle. Limited cooling slows the still. A blocked return pauses it. Total output is capped at 5 kg/s excluding coolant. Heating draws up to 2,000 W at 1.2 kDTU/s per watt. Every 100 kg of extract yields 10 kg of slurry, 45 kg of matching solvent and 45 kg of bottled waste."),
                Pick("每 100 kg 营养液得 5 kg 浓缩营养液，水基出料 105 ℃，醇基 84 ℃。蒸气与冷却液换热后回收 95 kg 清水或乙醇。两路出口温度随流量、比热和进液温度变化。需供电。左上进料，右中进冷却液。左下绿色 1 号口排出浓缩营养液或精华原浆，右下蓝色 2 号口排出清水或回收溶剂，右上紫色 3 号口供冷却液回流。","Each 100 kg of solution yields 5 kg of concentrate at 105 °C (water) or 84 °C (ethanol). The vapor transfers heat to coolant, recovering 95 kg of Water or Ethanol. Flow, specific heat and inlet temperature determine both outlet temperatures. Requires power. Feed at top left and supply coolant at middle right. Green outlet 1 at bottom left delivers concentrate or essence slurry. Blue outlet 2 at bottom right delivers water or recovered solvent. Purple outlet 3 at top right returns coolant."));
            types=list;
            void Register(Type type,WetChemSettings.Build spec,string id,string title,string desc,string effect)
            {
                if(!list.Contains(type))return;
                if(!WetChemSettings.Ready(spec)){list.RemoveAll(t=>t==type);return;}
                string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
                Strings.Add(key+"NAME",title);Strings.Add(key+"DESC",desc);Strings.Add(key+"EFFECT",effect);
                SlimeBuildMenu.AddChemical(id);
            }
        }
    }

    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class WetUnlocks
    {
        static void Postfix(Db __instance)
        {
            Add(WetChemSettings.Bench,WetIds.Mix);Add(WetChemSettings.Tank,WetIds.Settle);Add(WetChemSettings.Still,WetIds.Distill);
            void Add(WetChemSettings.Build b,string id)
            {
                if(!WetChemSettings.Ready(b) || b.Tech.Length==0)return;
                var tech=__instance.Techs.TryGet(b.Tech);
                if(tech==null){Debug.LogWarning("[PuddingSlimes] Unknown chemical tech "+b.Tech);b.Tech=null;return;}
                if(!tech.unlockedItemIDs.Contains(id))tech.AddUnlockedItemIDs(id);
            }
        }
    }

    public abstract class WetDeviceConfig:IBuildingConfig
    {
        internal abstract WetChemSettings.Build Spec {get;}
        internal abstract string Id {get;}
        internal abstract string Art {get;}
        public override BuildingDef CreateBuildingDef()
        {
            var s=Spec;
            var b=BuildingTemplates.CreateBuildingDef(Id,Id==WetIds.Settle?2:3,3,Art,s.HP,s.Seconds,s.Mass,s.Materials,
                s.MeltK,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.AudioCategory="Metal";
            if(Id==WetIds.Distill){
                b.RequiresPowerInput=true;
                b.PowerInputOffset=new CellOffset(0,1);
                b.EnergyConsumptionWhenActive=WetChemSettings.Watts;
                b.SelfHeatKilowattsWhenActive=24f;
            }
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag){Prioritizable.AddRef(go);}
        // The game's preview visualizer reads ports from BuildingComplete.
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)
        {
            if(Id!=WetIds.Mix)ChemLayouts.Preview(go);
        }
        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            if(Id!=WetIds.Mix)ChemLayouts.Preview(go);
        }
    }

    public sealed class BasicChemicalStationConfig:WetDeviceConfig
    {
        internal override WetChemSettings.Build Spec=>WetChemSettings.Bench;
        internal override string Id=>WetIds.Mix;
        internal override string Art=>"pudding_basic_chemical_station_kanim";
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            base.ConfigureBuildingTemplate(go,prefab_tag);
            go.AddOrGet<DropAllWorkable>();
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            var f=go.AddOrGet<WetMixer>();
            f.duplicantOperated=true;f.allowManualFluidDelivery=true;f.storeProduced=false;
            f.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            f.outputOffset=new Vector3(0,1,0);
            go.AddOrGet<FabricatorIngredientStatusManager>();go.AddOrGet<CopyBuildingSettings>();
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            BuildingTemplates.CreateComplexFabricatorStorage(go,f);
            work.overrideAnims=new[]{Assets.GetAnim("anim_interacts_musher_kanim")};
            StationMotion.ConfigureWorker(work);
            if(WetChemSettings.Ready(WetChemSettings.Bench) &&
               WetChemSettings.DissolveSeconds is float seconds && seconds>0 && !float.IsInfinity(seconds))
                for(int i=1;i<=3;i++)
                    Recipe(new[]{new Item(CoreProcessing.Powder(i),CoreProcessing.PowderKg),
                        new Item(SimHashes.Water.CreateTag(),CoreProcessing.WaterKg)},
                        CoreProcessing.Solution(i),CoreProcessing.SolutionKg,seconds,
                        Pick("将同级核心粉末溶于瓶装清水，得到同级核心溶液。","Dissolve a single grade of Core Powder in bottled Water. The solution retains its grade."));
            RegisterDilutions(WetChemSettings.DiluteSeconds);
            Recipe(new[]{new Item("PuddingPlantFiber",1),new Item(SimHashes.Ethanol.CreateTag(),1)},Solvents.PlantOil,2,20,Pick("调配植物精油，基础萃取率 55%。","Blend Plant Oil. Base extraction rate 55%."));
            Recipe(new[]{new Item("PuddingRoyalGel",1),new Item(Solvents.PlantOil,1)},Solvents.Royal,2,30,Pick("调配皇家溶剂，基础萃取率 80%。","Blend Royal Solvent. Base extraction rate 80%."));
            Recipe(new[]{new Item(WetIds.Mud,4),new Item(SimHashes.Dirt.CreateTag(),1)},"Fertilizer",5,20,Pick("将底泥混合制成肥料。","Mix sediment and dirt to produce Fertilizer."));
            Recipe(new[]{new Item("PuddingTin",1),new Item("PuddingSlimeGel",1)},"PuddingFlux",2,20,Pick("混合精炼锡与凝胶，调配助焊剂。","Mix Tin with gel to make flux."));
            Recipe(new[]{new Item("PuddingSlimeGel",1),new Item(SimHashes.Sand.CreateTag(),4)},
                WetIds.Floc,5,WetChemSettings.FlocSeconds,Pick("固体落地，可加速 5 批沉降。","Drops solid Flocculant for five batches."));
        }
        internal static void RegisterDilutions(float seconds)
        {
            const int kg=WetSeparation.SettlingBatchKg;
            // Keep the original dust order first. Each order bottles exactly one settling batch.
            var water=SimHashes.Water.CreateTag();
            Recipe(new[]{new Item(WetIds.Dust,WetSeparation.DustKg),new Item(water,kg-WetSeparation.DustKg)},
                WetIds.Diluted,kg,seconds,
                Pick("将 20 kg 粉尘与 80 kg 清水混合，装瓶供沉降桶使用。","Mix 20 kg of dust with 80 kg of Water and bottle for settling."));
            Recipe(new[]{new Item(ValeMatter.Dirty,WetSeparation.GelKg),new Item(water,kg-WetSeparation.GelKg)},
                WetIds.Diluted,kg,seconds,
                Pick("将 40 kg 瓶装污浊凝胶与 60 kg 瓶装清水混合，得到 100 kg 稀释凝胶液，正好供沉降桶处理一批。","Mix 40 kg of bottled Dirty Gel with 60 kg of bottled Water to produce 100 kg of Diluted Gel, one full batch for the Settling Tank."));
            var ethanol=SimHashes.Ethanol.CreateTag();
            foreach(bool dry in new[]{true,false})
                Recipe(new[]{new Item(dry?WetIds.Dust:ValeMatter.Dirty,dry?WetSeparation.DustKg:WetSeparation.GelKg),new Item(ethanol,kg-(dry?WetSeparation.DustKg:WetSeparation.GelKg))},
                    WetIds.AlcoholGel,kg,seconds,
                    Pick("以乙醇替代清水。在沉降桶选择醇基，所得营养液可低温蒸馏，不能直接灌溉。","Use Ethanol instead of Water. Select Ethanol at the Settling Tank. The solution distills at a lower temperature and cannot irrigate crops."));
        }
        static void Recipe(Item[] input,string product,float kg,float seconds,string desc)
        {
            var output=new[]{new Item(product,kg,Item.TemperatureOperation.AverageTemperature,false)};
            string id=ComplexRecipeManager.MakeRecipeID(WetIds.Mix,input,output);
            if(ComplexRecipeManager.Get().GetRecipe(id)!=null)return;
            new ComplexRecipe(id,input,output){time=seconds,description=desc,
                nameDisplay=(product==WetIds.Diluted || product==WetIds.AlcoholGel)?ComplexRecipe.RecipeNameDisplay.IngredientToResult:
                    ComplexRecipe.RecipeNameDisplay.Result,fabricators=new List<Tag>{WetIds.Mix}};
        }
        public override void DoPostConfigureComplete(GameObject go){}
    }

    public sealed class WetMixer:ComplexFabricator
    {
        KBatchedAnimController animator;
        Operational power;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            animator=GetComponent<KBatchedAnimController>();power=GetComponent<Operational>();
            Subscribe((int)GameHashes.ActiveChanged,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }
        void Refresh(object unused)
        {
            if(!power.IsOperational){animator.Play("off");return;}
            if(power.IsActive){
                animator.Play("working_pre");animator.Queue("working_loop",KAnim.PlayMode.Loop);
            }else if(animator.currentAnim!=new HashedString("working_pst") && animator.currentAnim!=new HashedString("solid_out"))
                animator.Play("idle",KAnim.PlayMode.Loop);
        }
        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            var output=base.SpawnOrderProduct(recipe);
            if(output!=null && output.Count>0){
                animator.Play(recipe.results[0].material==(Tag)WetIds.Floc?"solid_out":"working_pst");
                animator.Queue("idle",KAnim.PlayMode.Loop);
            }
            return output;
        }
    }

    public sealed class SettlingTankConfig:WetDeviceConfig
    {
        internal override WetChemSettings.Build Spec=>WetChemSettings.Tank;
        internal override string Id=>WetIds.Settle;
        internal override string Art=>"pudding_settling_tank_kanim";
        public override void DoPostConfigureComplete(GameObject go)
        {
            ChemLayouts.Settler(go,WetIds.FeedHash,WetChemSettings.TankOutputKgS,WetChemSettings.TankOutlet.Value);
            go.AddOrGet<WetSeparation>().InstallSettler();
        }
    }

    public sealed class NutrientDistillerConfig:WetDeviceConfig
    {
        internal override WetChemSettings.Build Spec=>WetChemSettings.Still;
        internal override string Id=>WetIds.Distill;
        internal override string Art=>"pudding_distiller_kanim";
        public override void DoPostConfigureComplete(GameObject go)
        {
            ChemLayouts.Distiller(go,WetIds.FeedHash,WetIds.RichHash,WetChemSettings.CoolantBufferKg,
                WetChemSettings.ProductKgS,WetChemSettings.CoolantKgS);
            go.AddOrGet<WetSeparation>().InstallStill();
        }
    }
}
