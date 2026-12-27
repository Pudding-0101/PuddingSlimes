using System.Collections.Generic;
using TUNING;
using Pudding.Slimes.Chemistry;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed class PrepTableConfig : IBuildingConfig
    {
        public const string ID="PuddingPrepTable";
        internal const int Width=3,Height=2;
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(ID,Width,Height,"pudding_prep_table_kanim",30,20f,
                new[]{100f},MATERIALS.ALL_METALS,1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            def.AudioCategory="Metal";
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.FOOD);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            go.AddOrGet<DropAllWorkable>();
            go.AddOrGet<FabricatorIngredientStatusManager>();
            go.AddOrGet<CopyBuildingSettings>();
            go.AddOrGet<SupportBuildingReceptor>();
            Db.Get().SupportBuildingBoosts.KitchenSpeedBoost.AddCompatibleReceptorTag(ID);
            var table=go.AddOrGet<PrepTable>();
            table.duplicantOperated=true;
            table.storeProduced=false;
            // The inlet filters only Water from fetch requests. Fruit liquids always arrive in bottles.
            table.allowManualFluidDelivery=true;
            table.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            // The building origin is the middle tile. The right tile is the juicer.
            table.outputOffset=new Vector3(-.5f,.4f,0);
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            work.overrideAnims=new[]{Assets.GetAnim("anim_interacts_cookstation_kanim")};
            StationMotion.ConfigureWorker(work);
            BuildingTemplates.CreateComplexFabricatorStorage(go,table);
            table.outStorage.capacityKg=4f;
            table.outStorage.allowItemRemoval=false;
        }

        public override void DoPostConfigureComplete(GameObject go)=>PrepLiquidPorts.Install(go);
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
    }

    public sealed class PrepTable : ComplexFabricator
    {
        internal PrepLiquidPorts Inlet;
        KBatchedAnimController anim;
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            choreType=Db.Get().ChoreTypes.Cook;
            fetchChoreTypeIdHash=Db.Get().ChoreTypes.CookFetch.IdHash;
        }

        protected override void OnSpawn()
        {
            Inlet=GetComponent<PrepLiquidPorts>();
            base.OnSpawn();
            workable.SetOffsets(new[]{new CellOffset(-1,0),new CellOffset(0,0)});
            workable.faceTargetWhenWorking=true;
            workable.WorkerStatusItem=Db.Get().DuplicantStatusItems.Cooking;
            workable.AttributeConverter=Db.Get().AttributeConverters.CookingSpeed;
            workable.AttributeExperienceMultiplier=DUPLICANTSTATS.ATTRIBUTE_LEVELING.MOST_DAY_EXPERIENCE;
            workable.SkillExperienceSkillGroup=Db.Get().SkillGroups.Cooking.Id;
            workable.SkillExperienceMultiplier=SKILLS.MOST_DAY_EXPERIENCE;
            anim=GetComponent<KBatchedAnimController>();
            Subscribe((int)GameHashes.ActiveChanged,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }

        // Called once per selected order, after the native queue chooses it and before
        // UpdateChore. Only change this instance, never the recipe being prefetched.
        protected override void TransferCurrentRecipeIngredientsForBuild()
        {
            duplicantOperated=JuiceClip(CurrentWorkingOrder.results[0].material)==null;
            base.TransferCurrentRecipeIngredientsForBuild();
        }

        static string JuiceClip(Tag product)
        {
            if(product==(Tag)BrewingGoods.Berry)return "juice_berry";
            if(product==(Tag)BrewingGoods.Lemon)return "juice_lemon";
            if(product==(Tag)BrewingGoods.CoconutJuice)return "juice_coconut";
            if(product==(Tag)BrewingGoods.Wort)return "juice_wheat";
            return null;
        }

        internal static string Motion(ComplexRecipe order)=>
            JuiceClip(order.results[0].material) ?? FruitKitchen.DrinkClip(order.results[0].material) ??
            (order.ingredients[0].material==(Tag)Goods.Coconut?"crack":"peel");

        void Refresh(object data)
        {
            if(anim==null || operational==null)return;
            var order=CurrentWorkingOrder;
            string clip=!operational.IsOperational?"off":!operational.IsActive || order==null?"idle":
                Motion(order)+"_loop";
            if(anim.currentAnim!=new HashedString(clip))anim.Play(clip,KAnim.PlayMode.Loop);
        }

        // Match ConsumeAndGetDisease's traversal and unit count, including split servings.
        float Freshness(ComplexRecipe.RecipeElement ingredient)
        {
            float remaining=ingredient.amount,used=0,fresh=0;
            foreach(var item in buildStorage.items){
                if(remaining<=0)break;
                if(item==null || !item.HasTag(ingredient.material))continue;
                float take=Mathf.Min(item.GetComponent<PrimaryElement>().Units,remaining);
                if(take<=0)continue;
                var rot=item.GetSMI<Rottable.Instance>();
                fresh+=take*(rot==null?1f:Mathf.Clamp01(rot.RotConstitutionPercentage));
                used+=take;
                remaining-=take;
            }
            return used>0?fresh/used:1f;
        }

        // One liquid parcel at a time. Dry peeling and cracking do not need the outlet.
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)=>
            (!recipe.results[0].storeElement || (Inlet!=null && outStorage!=null && outStorage.ExactMassStored()==0))
            && base.HasIngredients(recipe,storage);

        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            string motion=Motion(recipe);
            bool juice=JuiceClip(recipe.results[0].material)!=null;
            // Only the peeled and cracked foods inherit raw fruit freshness. Drinks start fresh.
            bool cut=motion=="peel" || motion=="crack";
            float freshness=cut?Freshness(recipe.ingredients[0]):1f;
            var products=base.SpawnOrderProduct(recipe);
            if(juice){if(!Inlet.BottleIfDisconnected())SetQueueDirty();}
            else if(cut)foreach(var item in products){
                if(item==null)continue;
                bool flesh=item.HasTag(recipe.results[0].material);
                item.transform.SetPosition(item.transform.GetPosition()+new Vector3(flesh?-.35f:.35f,0,0));
                if(!flesh)continue;
                var rot=item.GetSMI<Rottable.Instance>();
                if(rot!=null)rot.RotValue*=freshness;
            }
            operational.SetActive(false);
            if(anim!=null && operational.IsOperational){
                anim.Play(motion+"_pst");
                anim.Queue("idle",KAnim.PlayMode.Loop);
            }
            return products;
        }
    }
}
