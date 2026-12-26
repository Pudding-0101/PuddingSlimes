using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Item=ComplexRecipe.RecipeElement;

namespace Pudding.Slimes.Chemistry
{
    internal static class FiberFilter
    {
        internal const string Id="PuddingFiberFilter";
        const int FiberKg=10;

        internal static void Add(List<GameObject> items)
        {
            string title=Pick("滤网","Filter Mesh");
            string name=STRINGS.UI.FormatAsLink(title,CodexCache.FormatLinkID(Id));
            string text=Pick("用 10 kg 植物纤维编织的网片，留作后续筛分设备的耗材。",
                "A mesh woven from 10 kg of Plant Fiber, reserved for future sieving equipment.");
            string key="STRINGS.ITEMS.INDUSTRIAL_PRODUCTS."+Id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",name);
            Strings.Add(key+"DESC",text);
            Strings.Add("STRINGS.MISC.TAGS."+Id.ToUpperInvariant(),title);
            TagManager.Create(Id,title);
            var obj=EntityTemplates.CreateLooseEntity(Id,name,text,FiberKg,true,
                Assets.GetAnim("pudding_fiber_filter_kanim"),"object",Grid.SceneLayer.Ore,
                EntityTemplates.CollisionShape.RECTANGLE,.62f,.42f,true);
            obj.AddTag(GameTags.IndustrialIngredient);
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
                description=Pick("将 10 kg 植物纤维编成一张滤网。","Weave 10 kg of Plant Fiber into one Filter Mesh."),
                fabricators=new List<Tag>{CraftingTableConfig.ID}
            });
        }
    }
}
