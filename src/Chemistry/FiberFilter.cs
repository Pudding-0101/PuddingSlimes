using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Item=ComplexRecipe.RecipeElement;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class FilterWear
    {
        static StatusItem condition;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(condition==null){
                condition=new StatusItem("PuddingFilterCondition",Pick("滤网耐久","Filter durability"),"","",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                condition.resolveStringCallback=(_,o)=>((FilterWear)o).Life;
                condition.resolveTooltipCallback=(_,o)=>Pick("还可处理 ","Remaining capacity ")+
                    ((FilterWear)o).Remaining*WetSeparation.SettlingBatchKg+
                    Pick(" kg 原液。每批完成后扣除 2%，耗尽后由沉降桶自动请求更换。"," kg. Each completed batch uses 2%. The tank requests a replacement when depleted.");
            }
            GetComponent<KSelectable>().AddStatusItem(condition,this);
        }
    }

    // Keep unused stock stackable. Worn filters stay individual, including in bins.
    [HarmonyLib.HarmonyPatch(typeof(Pickupable),nameof(Pickupable.TryAbsorb))]
    internal static class FilterStackGuard
    {
        internal static bool Prefix(Pickupable __instance,Pickupable other,ref bool __result)
        {
            if(other==null || !__instance.gameObject.HasTag(FiberFilter.Id))return true;
            if(FilterWear.MayStack(__instance.GetComponent<FilterWear>(),other.GetComponent<FilterWear>()))return true;
            __result=false;
            return false;
        }
    }

    internal static class FiberFilter
    {
        internal const string Id="PuddingFiberFilter";
        internal const int FiberKg=10;

        internal static void Add(List<GameObject> items)
        {
            string title=Pick("滤网","Filter Mesh");
            string name=STRINGS.UI.FormatAsLink(title,CodexCache.FormatLinkID(Id));
            string text=Pick("在工作台用 10 kg 植物纤维编织 20 秒制成。沉降桶所有配方共用一张滤网，每批消耗 2% 耐久，共 50 批（常规原液 5,000 kg 或混合废液 7,500 kg）。",
                "Woven from 10 kg of Plant Fiber at a Crafting Station in 20 s. Shared by all Settling Tank recipes. Each batch uses 2% durability, 50 batches per mesh (5,000 kg regular feed or 7,500 kg Mixed Effluent).");
            string key="STRINGS.ITEMS.INDUSTRIAL_PRODUCTS."+Id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",name);
            Strings.Add(key+"DESC",text);
            Strings.Add("STRINGS.MISC.TAGS."+Id.ToUpperInvariant(),title);
            TagManager.Create(Id,title);
            var obj=EntityTemplates.CreateLooseEntity(Id,name,text,FiberKg,true,
                Assets.GetAnim("pudding_fiber_filter_kanim"),"object",Grid.SceneLayer.Ore,
                EntityTemplates.CollisionShape.RECTANGLE,.62f,.42f,true);
            obj.AddTag(GameTags.IndustrialIngredient);
            obj.AddOrGet<FilterWear>();
            items.Add(obj);
        }

        internal static void Register()
        {
            if(Assets.TryGetPrefab(PuddingPuffpodConfig.FiberId)==null || Assets.TryGetPrefab(Id)==null)return;
            var input=new[]{new Item(PuddingPuffpodConfig.FiberId,FiberKg)};
            var output=new[]{new Item(Id,1f,Item.TemperatureOperation.AverageTemperature)};
            string id=ComplexRecipeManager.MakeRecipeID(CraftingTableConfig.ID,input,output);
            if(ComplexRecipeManager.Get().GetRecipe(id)!=null)return;
            SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,output){
                time=20f,sortOrder=889,nameDisplay=ComplexRecipe.RecipeNameDisplay.Result,
                description=Pick("将 10 kg 植物纤维编成一张滤网，可供沉降桶处理 50 批原液。","Weave 10 kg of Plant Fiber into a Filter Mesh good for 50 batches."),
                fabricators=new List<Tag>{CraftingTableConfig.ID}
            });
        }
    }
}
