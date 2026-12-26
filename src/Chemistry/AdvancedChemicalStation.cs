using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using Item=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Balance changes are local to the advanced bench. Unset basic settings
    // stay unset, including when this bench is installed on its own.
    internal static class AdvancedMix
    {
        internal const string Id="PuddingAdvancedChemicalStation";
        internal const string Art="pudding_advanced_chemical_station_kanim";
        internal const string Tech="Smelting";
        internal const float Speed=2f, Watts=240f;
        internal static float Seconds(float? basic,float standalone)
            =>basic.HasValue && basic.Value>0 && !float.IsInfinity(basic.Value)?basic.Value/Speed:standalone;

        internal static void Register(float dilute,float floc,float? dissolve)
        {
            float mix=Seconds(dilute,20),bind=Seconds(floc,10),sol=Seconds(dissolve,15);
            Tag water=SimHashes.Water.CreateTag(),sand=SimHashes.Sand.CreateTag();
            const string liquid=WetIds.Diluted;
            var kg=WetSeparation.SettlingBatchKg;
            Item Product(string tag,float amount)=>new Item(tag,amount,Item.TemperatureOperation.AverageTemperature,false);
            void Add(Item[] inputs,Item[] products,float seconds,string text,int sort)
            {
                string id=ComplexRecipeManager.MakeRecipeID(Id,inputs,products);
                if(ComplexRecipeManager.Get().GetRecipe(id)!=null)return;
                var recipe=new ComplexRecipe(id,inputs,products){
                    time=seconds,description=text,sortOrder=sort,
                    nameDisplay=(products[0].material==(Tag)liquid || products[0].material==(Tag)WetIds.AlcoholGel)?ComplexRecipe.RecipeNameDisplay.IngredientToResult:
                        ComplexRecipe.RecipeNameDisplay.Result,fabricators=new List<Tag>{Id}};
                if(sort>=7 && sort<=9){
                    recipe.nameDisplay=ComplexRecipe.RecipeNameDisplay.Custom;
                    recipe.customName=sort==7?Pick("混合复水","Mixed Dilution"):
                        sort==8?Pick("加速沉降备料（粉料）","Fast Settling Kit (Dust)"):
                        Pick("加速沉降备料（液料）","Fast Settling Kit (Liquid)");
                }
            }
            Add(new[]{new Item(WetIds.Dust,WetSeparation.DustKg),new Item(water,kg-WetSeparation.DustKg)},new[]{Product(liquid,kg)},mix,
                Pick("将污浊凝胶粉尘与清水搅匀，装成一瓶稀释凝胶液。","Rehydrate Dirty Gel Dust with Water for one bottle of Diluted Gel."),1);
            Add(new[]{new Item(ValeMatter.Dirty,WetSeparation.GelKg),new Item(water,kg-WetSeparation.GelKg)},new[]{Product(liquid,kg)},mix,
                Pick("用清水稀释污浊凝胶，装瓶供沉降桶使用。","Dilute Dirty Gel with Water for the Settling Tank."),2);
            Add(new[]{new Item(Goods.Gel,1),new Item(sand,4)},new[]{Product(WetIds.Floc,5)},bind,
                Pick("将史莱姆凝胶和沙子制成足够加速五批沉降的絮凝剂。","Combine Slime Gel and Sand into enough Flocculant for five batches."),3);
            for(int i=1;i<=3;i++)
                Add(new[]{new Item(CoreProcessing.Powder(i),CoreProcessing.PowderKg),new Item(water,CoreProcessing.WaterKg)},
                    new[]{Product(CoreProcessing.Solution(i),CoreProcessing.SolutionKg)},sol,
                    Pick("将核心粉末溶于清水。所得溶液与粉末同级。","Dissolve Core Powder in Water. The solution retains its grade."),3+i);
            for(int i=0;i<2;i++){
                bool dry=i==0;
                Add(new[]{new Item(dry?WetIds.Dust:ValeMatter.Dirty,dry?WetSeparation.DustKg:WetSeparation.GelKg),new Item(SimHashes.Ethanol.CreateTag(),kg-(dry?WetSeparation.DustKg:WetSeparation.GelKg))},
                    new[]{Product(WetIds.AlcoholGel,kg)},mix,Pick("用乙醇制成醇基稀释凝胶液，送入设为醇基的沉降桶。",
                    "Mix with Ethanol for a Settling Tank set to Ethanol."),10+i);
            }
            // Two half-batches, exact original ratios. No new material IDs.
            Add(new[]{new Item(WetIds.Dust,WetSeparation.DustKg/2),new Item(ValeMatter.Dirty,WetSeparation.GelKg/2),new Item(water,kg-(WetSeparation.DustKg+WetSeparation.GelKg)/2)},
                new[]{Product(liquid,kg)},mix,Pick("混合复水。液料和粉料各用半批，合成一瓶稀释凝胶液。",
                    "Mixed dilution. Combine half a dry batch and half a liquid batch into one bottle of Diluted Gel."),7);
            for(int i=0;i<2;i++){
                bool dry=i==0;
                Add(new[]{new Item(dry?WetIds.Dust:ValeMatter.Dirty,dry?WetSeparation.DustKg:WetSeparation.GelKg),new Item(water,kg-(dry?WetSeparation.DustKg:WetSeparation.GelKg)),
                        new Item(Goods.Gel,.2f),new Item(sand,.8f)},
                    new[]{Product(liquid,kg),Product(WetIds.Floc,1)},mix+bind/5f,
                    Pick("加速沉降备料。一次产出一瓶稀释凝胶液和一份独立的絮凝剂。送入沉降桶后再分层。",
                        "Prepare one fast settling batch. Drops bottled Diluted Gel and a separate dose of Flocculant for the Settling Tank."),8+i);
            }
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
            Strings.Add(k+"EFFECT",Pick("由复制人操作。左上按配方接清水或乙醇，左中接污浊凝胶，右上接固体轨道。未接入的原料由复制人送入。液体装瓶、固体落地。",
                "Operated by Duplicants. Water or Ethanol enters at upper left, Dirty Gel at middle left and solids by rail at upper right. Unconnected inputs accept deliveries. Drops bottles and solids."));
            SlimeBuildMenu.AddChemical(AdvancedMix.Id);
        }
    }
    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class AdvancedChemicalResearch
    {
        static void Postfix(Db __instance)
        {
            var tech=__instance.Techs.Get(AdvancedMix.Tech);
            if(!tech.unlockedItemIDs.Contains(AdvancedMix.Id))tech.AddUnlockedItemIDs(AdvancedMix.Id);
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
        public override void DoPostConfigureComplete(GameObject go)=>AdvancedInlets.Install(go);
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
    }

    public sealed class AdvancedMixer:ComplexFabricator
    {
        internal AdvancedInlets Lines;
        KBatchedAnimController anim;
        Operational power;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Lines=GetComponent<AdvancedInlets>();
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
            if(current!="solid_out" && current!="working_pst" && current!="kit_out")
                anim.Play("idle",KAnim.PlayMode.Loop);
        }
        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            var result=base.SpawnOrderProduct(recipe);
            if(result!=null && result.Count>0){
                anim.Play(recipe.results.Length>1?"kit_out":
                    recipe.results[0].material==(Tag)WetIds.Floc?"solid_out":"working_pst");
                anim.Queue("idle",KAnim.PlayMode.Loop);
            }
            return result;
        }
    }
}
