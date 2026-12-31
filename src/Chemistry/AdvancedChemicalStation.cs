using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using Item=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class MixOrder
    {
        // Both stations show matching recipes at matching positions.
        internal static int Rank(Tag first,string product)
        {
            if(product==WetIds.Diluted && first==(Tag)Goods.Gel)return 0;
            if(product==WetIds.Diluted || product==WetIds.AlcoholGel)
                return (product==WetIds.Diluted?1:3)+(first==(Tag)WetIds.Dust?0:1);
            if(product==WetIds.Floc)return 5;
            for(int i=1;i<=3;i++)if(product==CoreProcessing.Solution(i))return 5+i;
            if(product==AmmoniaMatter.Mixed)return 11;
            if(product=="Fertilizer")return 12;
            if(product==PopTrial.Powder)return 14;
            if(product==PopTrial.Token)return 15;
            return product==BionicParts.Flux?13:100;
        }
    }

    // Balance changes are local to the advanced bench. Unset basic settings
    // stay unset, including when this bench is installed on its own.
    internal static class AdvancedMix
    {
        internal const string Id="PuddingAdvancedChemicalStation";
        internal const string Art="pudding_advanced_chemical_station_kanim";
        internal const float Speed=2f, Watts=240f;
        internal static float Seconds(float? basic,float standalone)
            =>basic.HasValue && basic.Value>0 && !float.IsInfinity(basic.Value)?basic.Value/Speed:standalone;

        internal static void Register(float dilute,float floc,float? dissolve)
        {
            float mix=Seconds(dilute,20),bind=Seconds(floc,10),sol=Seconds(dissolve,15);
            Tag water=SimHashes.Water.CreateTag(),sand=SimHashes.Sand.CreateTag();
            const int kg=WetSeparation.SettlingBatchKg;
            void Add(Item[] inputs,string product,float amount,float seconds,string text,bool solid=false)
            {
                // The fabricator puts each liquid lot into its native saved output
                // storage. Solids are ejected by the original fabricator as usual.
                var products=new[]{new Item(product,amount,Item.TemperatureOperation.AverageTemperature,!solid)};
                string id=ComplexRecipeManager.MakeRecipeID(Id,inputs,products);
                if(ComplexRecipeManager.Get().GetRecipe(id)!=null)return;
                SlimeRecipeRibbon.Mark(new ComplexRecipe(id,inputs,products){
                    time=seconds,description=text,sortOrder=MixOrder.Rank(inputs[0].material,product),
                    nameDisplay=(product==WetIds.Diluted || product==WetIds.AlcoholGel || product=="Fertilizer")?ComplexRecipe.RecipeNameDisplay.IngredientToResult:
                        ComplexRecipe.RecipeNameDisplay.Result,fabricators=new List<Tag>{Id}});
            }
            Add(BasicChemicalStationConfig.SlimeDilution(water),WetIds.Diluted,kg,mix,
                BasicChemicalStationConfig.SlimeDilutionText);
            foreach(bool alcohol in new[]{false,true})
            foreach(bool dry in new[]{true,false}){
                int mass=dry?WetSeparation.DustKg:WetSeparation.GelKg;
                Tag solvent=alcohol?SimHashes.Ethanol.CreateTag():water;
                Add(new[]{new Item(dry?WetIds.Dust:ValeMatter.Dirty,mass),new Item(solvent,kg-mass)},
                    alcohol?WetIds.AlcoholGel:WetIds.Diluted,kg,mix,
                    alcohol?Pick("调配 100 kg 醇基稀释凝胶液。沉降桶需选择醇基。","Mix 100 kg of Ethanol-Diluted Gel. Set the Settling Tank to Ethanol."):
                        Pick("调配 100 kg 稀释凝胶液。沉降桶需选择水基。","Mix 100 kg of Diluted Gel. Set the Settling Tank to Water."));
            }
            Add(new[]{new Item(Goods.Gel,1),new Item(sand,4)},WetIds.Floc,5,bind,
                Pick("将史莱姆凝胶和沙子制成足够加速五批沉降的絮凝剂。","Combine Slime Gel and Sand into enough Flocculant for five batches."),solid:true);
            for(int i=1;i<=3;i++)
                Add(new[]{new Item(CoreProcessing.Powder(i),CoreProcessing.PowderKg),new Item(water,CoreProcessing.WaterKg)},
                    CoreProcessing.Solution(i),CoreProcessing.SolutionKg,sol,
                    Pick("将核心粉末溶于清水。所得溶液与粉末同级。","Dissolve Core Powder in Water. The solution retains its grade."));
            // Preserve the previous recipe IDs and their sort keys. Leave the retired sort key unused.
            Add(new[]{new Item(ExtractOrder.Spent,100),new Item(AmmoniaMatter.Solution,50)},AmmoniaMatter.Mixed,150,20,
                Pick("将萃余液与氨水按 2∶1 混合，送入沉降桶回收污染水和工业污泥。","Mix two parts Raffinate with one part Aqueous Ammonia for separation in a Settling Tank."));
            Add(new[]{new Item(WetIds.Mud,30),new Item(SimHashes.Dirt.CreateTag(),10),new Item(SimHashes.Phosphorite.CreateTag(),10)},"Fertilizer",50,20,
                Pick("将凝胶底泥、泥土与磷矿制成肥料。","Mix Gel Sediment, Dirt and Phosphorite to make Fertilizer."),solid:true);
            // The Plant Fiber is packaging, separate from the 50 kg product.
            Add(new[]{new Item(ValeGoods.Potash,30),new Item(SimHashes.Sulfur.CreateTag(),10),
                    new Item(SimHashes.RefinedCarbon.CreateTag(),10),new Item(PuddingPuffpodConfig.FiberId,1)},
                PopTrial.Powder,PopTrial.PowderKg,20,
                Pick("每批用 1 kg 植物纤维作包装，产出 50 kg 封装火药。成品直接落地。",
                    "Each batch uses 1 kg of Plant Fiber for packaging and drops 50 kg of Packaged Gunpowder on the floor."),solid:true);
            Add(new[]{new Item(PopTrial.Powder,PopTrial.PowderKg),new Item(sand,PopTrial.SandKg)},
                PopTrial.Token,PopTrial.BatchKg,PopTrial.MixSeconds,
                SlimeText.Fmt("每批制成 {0} kg TNT，直接落地。","Produces {0} kg of TNT per batch and drops it on the floor.",PopTrial.BatchKg),solid:true);
            Add(new[]{new Item(FieldMinerals.Tin,1),new Item(Goods.Gel,1)},BionicParts.Flux,2,20,
                Pick("将精炼锡和史莱姆凝胶调配成助焊剂。","Mix refined Tin with Slime Gel to make Soldering Flux."),solid:true);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class AdvancedChemicalMenu
    {
        static void Prefix()
        {
            const string k="STRINGS.BUILDINGS.PREFABS.PUDDINGADVANCEDCHEMICALSTATION.";
            Strings.Add(k+"NAME",Pick("高级化学调配台","Advanced Chemical Station"));
            Strings.Add(k+"DESC",Pick("两根搅拌轴反向旋转，能同时处理粉料和液料。",
                "Counter-rotating paddles mix powders and liquids together."));
            Strings.Add(k+"EFFECT",Pick("• 左上白口接清水、乙醇或氨水，左侧中间白口接污浊凝胶或萃余液。\n• 固体原料通过搬运配送。液体原料未接管时可人工配送。\n• 右下绿口排出液体，也可在「配置」中选择瓶装。\n• 絮凝剂、肥料、助焊剂、封装火药和 TNT 直接落地。",
                "• The upper left inlet takes Water, Ethanol or Aqueous Ammonia. The middle left inlet takes Dirty Gel or Raffinate.\n• Solids require delivery. Liquids can be delivered when their inlet is disconnected.\n• Send liquids through the lower right outlet or select bottles in Config.\n• Flocculant, Fertilizer, Soldering Flux, Packaged Gunpowder and TNT drop as solids."));
            SlimeBuildMenu.AddChemical(AdvancedMix.Id);
        }
    }

    public sealed class AdvancedChemicalStationConfig : IBuildingConfig
    {
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(AdvancedMix.Id,4,3,AdvancedMix.Art,
                60,40f,new[]{200f,100f},new[]{"RefinedMetal","Glass"},1600f,
                BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            def.AudioCategory="Metal";
            def.RequiresPowerInput=true;
            def.EnergyConsumptionWhenActive=AdvancedMix.Watts;
            def.SelfHeatKilowattsWhenActive=8f;
            def.PowerInputOffset=new CellOffset(0,0);
            def.InputConduitType=def.OutputConduitType=ConduitType.None;
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<DropAllWorkable>();
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            var f=go.AddOrGet<AdvancedMixer>();
            f.duplicantOperated=true;
            f.allowManualFluidDelivery=true;
            f.storeProduced=false;
            f.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            f.outputOffset=new Vector3(0,1,0);
            go.AddOrGet<FabricatorIngredientStatusManager>();
            go.AddOrGet<CopyBuildingSettings>();
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            BuildingTemplates.CreateComplexFabricatorStorage(go,f);
            work.overrideAnims=new[]{Assets.GetAnim("anim_interacts_musher_kanim")};
            StationMotion.ConfigureWorker(work);
            AdvancedMix.Register(WetChemSettings.DiluteSeconds,WetChemSettings.FlocSeconds,WetChemSettings.DissolveSeconds);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            AdvancedInlets.Install(go);
            ChemLayouts.Mixer(go,go.GetComponent<AdvancedMixer>().outStorage,WetIds.DilutedHash);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
    }

    public sealed class AdvancedMixer:ComplexFabricator
    {
        internal AdvancedInlets Lines;
        ChemPorts ports;
        KBatchedAnimController anim;
        Operational power;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Lines=GetComponent<AdvancedInlets>();
            ports=GetComponent<ChemPorts>();
            if(ports!=null && ports.Resolve()){
                outStorage=ports.Tank(ChemLayouts.MixedLiquid);
                outStorage.capacityKg=150;
                ChemLayouts.DrainMix(ports);
            }
            anim=GetComponent<KBatchedAnimController>();
            power=GetComponent<Operational>();
            Subscribe((int)GameHashes.ActiveChanged,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }
        void Refresh(object data)
        {
            if(!power.IsOperational){anim.Play("off");return;}
            if(power.IsActive){
                anim.Play("working_pre");anim.Queue("working_loop",KAnim.PlayMode.Loop);return;
            }
            string current=anim.CurrentAnim?.name;
            if(current!="solid_out" && current!="working_pst")
                anim.Play("idle",KAnim.PlayMode.Loop);
        }
        // A blocked liquid outlet must never allow another solution to enter
        // the same bin. A solid-only order can still use the paddles.
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)
            =>(!recipe.results[0].storeElement || (ports!=null && ports.CanConfigure &&
                outStorage.ExactMassStored()==0)) && base.HasIngredients(recipe,storage);

        public override void Sim1000ms(float dt)
        {
            if(ports!=null && ports.CanConfigure && outStorage.items.Count>0)
                ChemLayouts.DrainMix(ports);
            base.Sim1000ms(dt);
        }

        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            var result=base.SpawnOrderProduct(recipe);
            if(recipe.results[0].storeElement){
                ChemLayouts.DrainMix(ports);
                SetQueueDirty();
            }
            if(result!=null && result.Count>0){
                anim.Play(recipe.results[0].storeElement?"working_pst":"solid_out");
                anim.Queue("idle",KAnim.PlayMode.Loop);
            }
            return result;
        }
    }
}
