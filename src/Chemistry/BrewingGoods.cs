using System;
using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;
using Part=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class BrewingGoods
    {
        internal const string Yeast="PuddingBrewersYeast",Must="PuddingFermentingMust",
            Berry="PuddingBubbleberryPulp",Lemon="PuddingLemonPulp",
            CoconutJuice="PuddingCoconutJuice",Wort="PuddingWort";
        internal static void Items(List<GameObject> items)
        {
            GameObject Loose(string id,string zh,string en,string cn,string desc,string bank)
            {
                string name=Pick(zh,en),text=Pick(cn,desc),key="STRINGS.ITEMS.INDUSTRIAL_PRODUCTS."+id.ToUpperInvariant()+".";
                var link=STRINGS.UI.FormatAsLink(name,CodexCache.FormatLinkID(id));
                Strings.Add(key+"NAME",link);Strings.Add(key+"DESC",text);Strings.Add("STRINGS.MISC.TAGS."+id.ToUpperInvariant(),name);
                TagManager.Create(id,name);
                var item=Goods.Loose(id,link,text,"pudding_item_"+bank+"_kanim",1f);
                items.Add(item);return item;
            }
            var y=Loose(Yeast,"活性酵母","Active Yeast","由荧光菇伞分离。基础保鲜 12 周期，超过 50 ℃ 失活。按酿酒主料的 1% 投入，每批需 100～500 g。",
                "Isolated from a Glowcap Crown. Keeps for 12 cycles and spoils above 50 °C. Use 1% of the main charge, 100–500 g per batch.","brewersyeast");
            y.AddOrGet<Modifiers>();y.AddOrGet<YeastHeat>();
            y.AddTag(GameTags.Organics);
            var rot=y.AddOrGetDef<Rottable.Def>();
            rot.spoilTime=12*600f;rot.staleTime=6*600f;rot.preserveTemperature=255.15f;rot.rotTemperature=277.15f;
            Loose(Must,"发酵酒醪","Fermenting Must","接种后的酿酒原料。酒醪温度超过 50 ℃ 会变成污染水。",
                "Inoculated ingredients. Must turns into Polluted Water above 50 °C.","winemust").AddOrGet<MustHeat>();
        }
        static Part P(string id,float kg=1,bool store=false)=>new Part(id,kg,Part.TemperatureOperation.AverageTemperature,store);
        internal static void Orders()
        {
            int sort=970;
            void Add(string id,Part[] input,Part[] output,float seconds,string text)
            {
                var rid=ComplexRecipeManager.MakeRecipeID(id,input,output);
                if(ComplexRecipeManager.Get().GetRecipe(rid)!=null)return;
                SlimeRecipeRibbon.Mark(new ComplexRecipe(rid,input,output){
                    time=seconds,description=text,sortOrder=sort++,fabricators=new List<Tag>{id},
                    nameDisplay=ComplexRecipe.RecipeNameDisplay.IngredientToResult});
            }
            foreach(string id in new[]{"PuddingDish","PuddingAdvancedDish"}){
                float k=id=="PuddingDish"?1f:.5f;
                Add(id,new[]{P(Goods.Cap),P(WetIds.Nutrient)},new[]{P(Yeast,2)},600*k,
                    Pick("用 1 份荧光菇伞和 1 kg 初级营养液分离出 2 kg 活性酵母，全部落地。","Isolate 2 kg of Active Yeast from a Glowcap Crown and 1 kg of Basic Nutrient Solution. All yeast drops."));
                Add(id,new[]{P(Yeast,.2f),P("Sucrose",.3f),P(WetIds.Nutrient,.7f)},new[]{P(Yeast),P("CarbonDioxide",.2f,true)},300*k,
                    Pick("用 200 g 新鲜酵母扩培。产出 1 kg 新鲜酵母并排出 200 g 二氧化碳。","Culture 200 g of fresh yeast into 1 kg of fresh yeast and vent 200 g of Carbon Dioxide."));
            }
            // Foods are counted in servings. The equal quantity of Water and the result are in kg.
            void Juice(string fruit,float kg,string result,string zh,string en)=>
                Add(PrepTableConfig.ID,new[]{P(fruit),P("Water",kg)},new[]{P(result,2*kg,true)},10,
                    Pick(zh,en)+Pick("原料备齐后自动榨汁，无需复制人操作。"," Juicing starts automatically once all ingredients arrive."));
            Juice(Goods.Bubbleberry,1,Berry,"1 串泡泡莓加 1 kg 清水，榨出 2 kg 泡泡莓果浆。","Blend one cluster of Bubbleberries and 1 kg of Water into 2 kg of Bubbleberry Pulp.");
            Juice(FruitPrep.Peeled,FruitPrep.PeeledKg,Lemon,"1 颗去皮柠檬加 800 g 清水，榨出 1.6 kg 柠檬果浆。","Blend one Peeled Lemon and 800 g of Water into 1.6 kg of Lemon Pulp.");
            Juice(FruitPrep.Meat,FruitPrep.MeatKg,CoconutJuice,"1 份椰肉加 2 kg 清水，榨出 4 kg 椰汁。","Blend one serving of Coconut Meat and 2 kg of Water into 4 kg of Coconut Juice.");
            Juice("ColdWheatSeed",1,Wort,"1 份冰霜小麦谷粒加 1 kg 清水，榨出 2 kg 麦汁。","Blend one Sleet Wheat Grain and 1 kg of Water into 2 kg of Wort.");
            // The codex shows the minimum batch. WineKeg makes private, size-aware recipe copies.
            for(int i=0;i<WineSet.All.Length;i++)
                Add(KegConfig.ID,KegBatch.Ingredients(i,KegBatch.Min),KegBatch.Result(i,KegBatch.Min),
                    12f,KegBatch.Description(KegBatch.Min));
        }
    }
    public sealed class YeastHeat:KMonoBehaviour,ISim1000ms
    {
        public void Sim1000ms(float dt){
            var rot=gameObject.GetSMI<Rottable.Instance>();
            if(rot!=null && WineSet.Hot(GetComponent<PrimaryElement>().Temperature))rot.GoTo(rot.sm.Spoiled);
        }
    }
    public sealed class MustHeat:KMonoBehaviour,ISim200ms
    {
        bool spent;
        public void Sim200ms(float dt)
        {
            var p=GetComponent<PrimaryElement>();
            if(spent || p.Mass<=0 || !WineSet.Hot(p.Temperature))return;
            var bin=GetComponent<Pickupable>().storage;
            if(bin!=null && bin.GetComponent<WineKeg>()!=null)return;
            spent=true;
            WineCargo.Bottle(SimHashes.DirtyWater,p.Mass,p.Temperature,p.DiseaseIdx,p.DiseaseCount,transform.GetPosition());
            if(bin!=null)bin.ConsumeIgnoringDisease(gameObject);else gameObject.DeleteObject();
        }
    }
    [HarmonyPatch(typeof(RefrigeratorConfig),nameof(RefrigeratorConfig.DoPostConfigureComplete))]
    internal static class ChillYeast
    {
        static void Postfix(GameObject go)
        {
            var storage=go.GetComponent<Storage>();
            if(storage!=null && storage.storageFilters!=null && !storage.storageFilters.Contains(BrewingGoods.Yeast))
                storage.storageFilters=new List<Tag>(storage.storageFilters){BrewingGoods.Yeast};
        }
    }

    // Only fresh yeast may enter a new propagation order. Stale yeast can still ferment.
    [HarmonyPatch(typeof(ComplexFabricator),"HasIngredients")]
    internal static class YeastQuality
    {
        static void Postfix(ComplexRecipe recipe,Storage storage,ref bool __result)
        {
            if(!__result || recipe==null || recipe.results.Length==0 || recipe.results[0].material!=(Tag)BrewingGoods.Yeast)return;
            var fab=storage.GetComponent<ComplexFabricator>();
            if(fab!=null && fab.outStorage.GetMassAvailable(SimHashes.CarbonDioxide)>0){__result=false;return;}
            if(recipe.ingredients[0].material!=(Tag)BrewingGoods.Yeast)return;
            foreach(var obj in storage.items)
                if(obj!=null && obj.HasTag(BrewingGoods.Yeast) && !Fresh(obj)){__result=false;return;}
        }
        internal static bool Fresh(GameObject obj)=>(obj.GetSMI<Rottable.Instance>()?.RotConstitutionPercentage??0)>.5f &&
            !WineSet.Hot(obj.GetComponent<PrimaryElement>().Temperature);
    }

    public sealed class YeastCulture:KMonoBehaviour,ISim1000ms
    {
        public void Sim1000ms(float dt)
        {
            var fab=GetComponent<ComplexFabricator>();
            if(fab==null || fab.inStorage==null || fab.outStorage==null)return;
            for(int i=fab.inStorage.items.Count-1;i>=0;i--){
                var obj=fab.inStorage.items[i];
                if(obj!=null && obj.HasTag(BrewingGoods.Yeast) && !YeastQuality.Fresh(obj))fab.inStorage.Drop(obj);
            }
            var gas=fab.outStorage.FindFirst("CarbonDioxide");
            if(gas==null)return;
            int cell=Grid.PosToCell(this);
            if(!Grid.IsValidCell(cell) || Grid.Solid[cell] || Grid.Element[cell].IsLiquid)return;
            fab.outStorage.ConsumeAndGetDisease("CarbonDioxide",.2f,out float kg,out var germs,out float kelvin);
            if(kg>0)SimMessages.AddRemoveSubstance(cell,SimHashes.CarbonDioxide,CellEventLogger.Instance.ElementEmitted,
                kg,kelvin,germs.idx,germs.count);
        }
    }
}
