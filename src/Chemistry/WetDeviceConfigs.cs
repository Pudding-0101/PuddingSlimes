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
            internal string[] Materials {get;set;}
            internal float[] Mass {get;set;}
            internal int HP {get;set;}
            internal float Seconds {get;set;}
            internal float MeltK {get;set;}
            internal float? BaseOverheatK {get;set;}
            internal bool Ready => HP>0 && Positive(Seconds,MeltK) &&
                Mass!=null && Mass.Length>0 && Materials!=null && Mass.Length==Materials.Length &&
                Array.TrueForAll(Materials,s=>!string.IsNullOrWhiteSpace(s)) && Positive(Mass);
        }
        internal static readonly Build Bench=new Build(), Tank=new Build(), Still=new Build();
        // The primary alloy determines the building material. The liner is one separate choice.
        internal static readonly Build Reactor=new Build {
            HP=100, Seconds=60f,
            Materials=new[]{Construction.HighStrengthAlloy,"Ceramic&"+RocketSpecs.CeramicMaterial+"&SuperInsulator"},
            Mass=new[]{800f,200f},
            BaseOverheatK=348.15f // 75 C shell. The game adds both construction materials separately.
        };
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
            if(b==Reactor)return b.BaseOverheatK.HasValue && Positive(b.BaseOverheatK.Value);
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
        internal const string Reactor="PuddingGasReactor";

        internal const string Mix="PuddingBasicChemicalStation", Settle="PuddingSettlingTank", Distill="PuddingDistiller";
        internal const string Dust="PuddingDirtyGelDust", Diluted="PuddingDilutedGel", Floc="PuddingFlocculant",
            Mud="PuddingGelSediment", Nutrient="PuddingBasicNutrient", Rich="PuddingConcentratedNutrient";
        internal const string AlcoholGel="PuddingEthanolDilutedGel", AlcoholFeed="PuddingEthanolNutrient";
        internal static readonly SimHashes AlcoholGelHash=HashOf(AlcoholGel), AlcoholFeedHash=HashOf(AlcoholFeed);
        internal static SimHashes HashOf(string id)=>(SimHashes)Hash.SDBMLower(id);
        internal static readonly SimHashes FeedHash=HashOf(Nutrient), RichHash=HashOf(Rich), DilutedHash=HashOf(Diluted);
    }

    internal static class WetRegistration
    {
        internal static void RegisterBuildings(ref List<Type> types)
        {
            // Do not alter shared type discovery for other loaders.
            var list=new List<Type>(types);
            Register(typeof(BasicChemicalStationConfig),WetChemSettings.Bench,WetIds.Mix,
                Pick("基础化学调配台","Basic Chemical Station"),
                Pick("史莱姆凝胶可用清水稀释。污浊凝胶和污浊凝胶粉尘可用清水或乙醇稀释。也可用沙子与史莱姆凝胶制作絮凝剂。","Dilute Slime Gel with Water. Dirty Gel and Dirty Gel Dust accept Water or Ethanol. Mix Sand with Slime Gel to make Flocculant."),
                Pick("复制人按订单操作。稀释凝胶液装瓶落地，絮凝剂以固体落地。","Duplicants fill orders. Drops bottled Diluted Gel or solid Flocculant."));
            Register(typeof(SettlingTankConfig),WetChemSettings.Tank,WetIds.Settle,
                Pick("沉降桶","Settling Tank"),
                Pick("左上白口进料，右下绿口排出主液，左下蓝口排出植物混合液分离出的污染水。瓶装和管道可单独切换。无须供电。","Feed at the top-left white inlet. Primary liquid exits at bottom right (green). Plant Blend also yields Polluted Water at bottom left (blue). Choose bottles or pipes separately. Requires no power."),
                SlimeText.Fmt("混合废液每批 150 kg，静置 300 秒得到 125 kg 污染水和 25 kg 工业污泥，无需絮凝剂。其余配方每批 100 kg。加工和排料期间可通过管道或瓶装配送预存下一批原液。所有配方共用滤网，每张可处理 50 批，耗尽后自动请求配送。\n勾选使用絮凝剂后每批需要 1 kg，不足时暂停。库存低于 {2} kg 时请求补至 {3} kg，加工期间也可配送。切换设置从下一批生效。\n\n• 稀释凝胶液（水基或醇基）　静置 {0} 秒，得到 80 kg 营养液和 20 kg 底泥。\n• 加速沉降　另加 1 kg 絮凝剂，用时 {1} 秒，底泥增至 21 kg。\n• 含硫海水　必须加入 1 kg 絮凝剂。产出 85 kg 污染水、10 kg 硫和 6 kg 工业污泥。\n• 植物混合液　静置 300 秒，无需絮凝剂。产出 25 kg 植物精油、60 kg 污染水和 15 kg 凝胶底泥。",
                    "150 kg of Mixed Effluent settles in 300 s into 125 kg of Polluted Water and 25 kg of Industrial Sludge without Flocculant. Other recipes take 100 kg per batch. During processing and discharge, the inlet can hold one more batch from pipes or bottles. After 50 batches, a replacement is requested automatically.\nWhen enabled, each batch requires 1 kg of Flocculant and waits if short. Below {2} kg, delivery is requested up to {3} kg, even during processing. Changes apply to the next batch.\n\n• Water- or ethanol-based Diluted Gel    Settles in {0} s into 80 kg of nutrient solution and 20 kg of sediment.\n• Faster settling    Add 1 kg of Flocculant to cut the time to {1} s and increase sediment to 21 kg.\n• Sulfurous Seawater    Requires 1 kg of Flocculant. Yields 85 kg of Polluted Water, 10 kg of Sulfur and 6 kg of Industrial Sludge.\n• Plant Blend    Settles in 300 s without Flocculant. Yields 25 kg of Plant Oil, 60 kg of Polluted Water and 15 kg of Gel Sediment.",WetChemSettings.SettleSeconds,WetChemSettings.AcceleratedSeconds,WetSeparation.FlocRefillKg,WetSeparation.FlocCapacityKg));
            Register(typeof(NutrientDistillerConfig),WetChemSettings.Still,WetIds.Distill,
                Pick("蒸馏器","Distiller"),
                Pick("可蒸馏营养液、精华萃取液或氨水。氨水回收时，上中气口排氨气，右下液口排清水。仓内物料与机身及环境绝热。\n• 产量　合计上限 5 kg/s，不含冷却液。管道连续排出，瓶装按批落地。\n• 功耗　按加热量耗电，最高 2,000 W。每瓦供热 1.2 kDTU/s，运行时机身自热 24 kDTU/s。\n• 冷却　通电启用后持续循环，待机时不升温。冷却不足会减速，回流堵塞则暂停。","Distills nutrients, essence extract or aqueous ammonia. Recovery uses the top center gas outlet and bottom right water outlet. Stored materials are insulated from the machine and its surroundings.\n• Output    Up to 5 kg/s excluding coolant. Pipes drain continuously. Bottles drop in full batches.\n• Power    Draws up to 2,000 W as needed, supplying 1.2 kDTU/s per watt. The machine generates 24 kDTU/s while running.\n• Cooling    Coolant circulates while enabled and powered. It passes through unheated when idle. Limited cooling slows production. A blocked return stops it."),
                Pick("每 100 kg 进料\n• 营养液　5 kg 浓缩营养液（水基 105 ℃，醇基 84 ℃）＋ 95 kg 清水或乙醇。\n• 精华萃取液　10 kg 原浆 ＋ 45 kg 对应溶剂 ＋ 45 kg 瓶装废液。\n\n管道连接\n• 左上进料，右中通入冷却液。\n• 绿色 1 号口（左下）　浓缩营养液或精华原浆。\n• 蓝色 2 号口（右下）　清水或回收溶剂。\n• 紫色 3 号口（右上）　冷却液回流。\n\n蒸气与冷却液换热。两路出液温度取决于流量、比热和进液温度。","Per 100 kg of feed\n• Nutrient solution    5 kg of concentrate at 105 °C for water or 84 °C for ethanol, plus 95 kg of Water or Ethanol.\n• Essence Extract    10 kg of Essence Slurry, 45 kg of matching solvent and 45 kg of bottled waste.\n\nPlumbing\n• Feed at top left. Supply coolant at middle right.\n• Green 1 (bottom left)    Concentrate or Essence Slurry.\n• Blue 2 (bottom right)    Water or recovered solvent.\n• Purple 3 (top right)    Returning coolant.\n\nVapor transfers heat to the coolant. Flow, specific heat and inlet temperatures determine both outlet temperatures."));
            Register(typeof(GasReactorConfig),WetChemSettings.Reactor,WetIds.Reactor,
                Pick("气体反应釜","Gas Reactor"),
                Pick("可合成尿素，或用氮气和氢气合成氨气。选择氨水时，每份氨另需四份清水。冷却液单独循环。","Produces Urea or synthesizes ammonia gas from Nitrogen and Hydrogen. Aqueous ammonia requires four parts Water per part ammonia. Ammonia synthesis requires a separate coolant loop."),
                Pick("• 合成氨　上口接氮气，下口接氢气。每 100 kg 氨消耗 500 g 精炼铁，生成等量铁锈。\n• 氨气额定产量 250 g/s，氨水 1.25 kg/s。冷却不足时减速或暂停，保留所选输出形态。\n• 合成尿素　上口接 8.5 kg 氨气，下口接 11 kg 二氧化碳。预热至 180 °C、加压至 15 MPa（最高 2,000 W），再以 240 W 反应 60 秒，产出 15 kg 尿素，液体绿口排出 4.5 kg 清水。无需催化剂和冷却液。\n• 白口进料，绿口出料，蓝口回流。红色信号暂停合成，通电时冷却液仍可循环。","• Ammonia　Nitrogen above, Hydrogen below. Each 100 kg uses 500 g of Iron and yields the same mass of Rust.\n• Rated output is 250 g/s for gas or 1.25 kg/s for solution. Insufficient cooling slows or stops production without changing the selected phase.\n• Urea    Supply 8.5 kg ammonia gas above and 11 kg carbon dioxide below. Heat to 180 °C and compress to 15 MPa (up to 2,000 W), then run at 240 W for 60 s to produce 15 kg Urea and 4.5 kg Water at the liquid outlet. No catalyst or coolant required.\n• White ports take inputs, green ports deliver product and blue returns coolant. A red signal stops synthesis but permits powered circulation."));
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

    internal static class ReactorAutomation
    {
        internal enum Mode { Stopped, CoolantOnly, Enabled }

        internal static void Configure(BuildingDef def)
        {
            def.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(0,0));
        }

        // A red input is the only stop reason that may be bypassed by the coolant loop.
        // The process still requires IsOperational. Never toggle the native flag to force flow.
        internal static Mode Read(Operational power)
        {
            if(power.IsOperational)return Mode.Enabled;
            var logic=LogicOperationalController.LogicOperationalFlag;
            if(!power.Flags.TryGetValue(logic,out bool enabled) || enabled)return Mode.Stopped;
            foreach(var flag in power.Flags)
                if(flag.Key!=logic && !flag.Value)return Mode.Stopped;
            return Mode.CoolantOnly;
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
            bool reactor=Id==WetIds.Reactor;
            int width=reactor?ReactorLayout.Size:Id==WetIds.Settle?2:3;
            var b=BuildingTemplates.CreateBuildingDef(Id,width,reactor?ReactorLayout.Size:3,Art,s.HP,s.Seconds,s.Mass,s.Materials,
                s.MeltK,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.AudioCategory="Metal";
            if(s.BaseOverheatK.HasValue)b.OverheatTemperature=s.BaseOverheatK.Value;
            if(reactor)ReactorLayout.Configure(b);
            if(Id==WetIds.Distill){
                b.RequiresPowerInput=true;
                b.PowerInputOffset=new CellOffset(0,1);
                b.EnergyConsumptionWhenActive=WetChemSettings.Watts;
                b.SelfHeatKilowattsWhenActive=24f;
            }
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            if(Id==WetIds.Reactor)ReactorLayout.Install(go);
            if(Id==WetIds.Distill)go.AddComponent<ConduitSecondaryOutput>().portInfo=
                new ConduitPortInfo(ConduitType.Gas,WetSeparation.GasOffset);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            if(Id==WetIds.Reactor){
                go.AddOrGet<LogicOperationalController>();
                go.AddOrGet<ReactorMotion>();
            }
        }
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
            RegisterOrders();
        }
        internal static void RegisterOrders()
        {
            if(WetChemSettings.Ready(WetChemSettings.Bench) &&
               WetChemSettings.DissolveSeconds is float seconds && seconds>0 && !float.IsInfinity(seconds))
                for(int i=1;i<=3;i++)
                    Recipe(new[]{new Item(CoreProcessing.Powder(i),CoreProcessing.PowderKg),
                        new Item(SimHashes.Water.CreateTag(),CoreProcessing.WaterKg)},
                        CoreProcessing.Solution(i),CoreProcessing.SolutionKg,seconds,
                        Pick("将同级核心粉末溶于瓶装清水，得到同级核心溶液。","Dissolve a single grade of Core Powder in bottled Water. The solution retains its grade."));
            RegisterDilutions(WetChemSettings.DiluteSeconds);
            Recipe(new[]{new Item("PuddingSlimeGel",1),new Item(SimHashes.Sand.CreateTag(),4)},
                WetIds.Floc,5,WetChemSettings.FlocSeconds,Pick("固体落地，可加速 5 批沉降。","Drops solid Flocculant for five batches."));
        }
        // Both stations share this water-only recipe. Its product uses the regular settling order.
        internal static Item[] SlimeDilution(Tag water)
        {
            const int slimeGelKg=40;
            return new[]{new Item(Goods.Gel,slimeGelKg),new Item(water,WetSeparation.SettlingBatchKg-slimeGelKg)};
        }
        internal static string SlimeDilutionText=>Pick(
            "将 40 kg 史莱姆凝胶与 60 kg 清水混合，得到 100 kg 稀释凝胶液。在沉降桶选择水基，可分离出 80 kg 初级营养液。",
            "Mix 40 kg of Slime Gel with 60 kg of Water to make 100 kg of Diluted Gel. Select Water at the Settling Tank to obtain 80 kg of Basic Nutrient Solution.");

        internal static void RegisterDilutions(float seconds)
        {
            const int kg=WetSeparation.SettlingBatchKg;
            var water=SimHashes.Water.CreateTag();
            Recipe(SlimeDilution(water),WetIds.Diluted,kg,seconds,SlimeDilutionText);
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
            SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,output){time=seconds,description=desc,sortOrder=MixOrder.Rank(input[0].material,product),
                nameDisplay=(product==WetIds.Diluted || product==WetIds.AlcoholGel)?ComplexRecipe.RecipeNameDisplay.IngredientToResult:
                    ComplexRecipe.RecipeNameDisplay.Result,fabricators=new List<Tag>{WetIds.Mix}});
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
            ChemLayouts.Settler(go,WetIds.FeedHash,WetChemSettings.TankOutputKgS,WetChemSettings.TankOutlet.Value,WetIds.DilutedHash,
                inlet=>go.AddOrGet<WetSeparation>().InstallSettler(inlet));
            go.GetComponent<WetSeparation>().InstallChamber();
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
