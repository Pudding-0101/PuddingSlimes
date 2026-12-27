using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Part = ComplexRecipe.RecipeElement;
using Pudding.Slimes.Chemistry;

namespace Pudding.Slimes
{
    internal static class FruitPrep
    {
        internal const string Peeled="PuddingPeeledLemon", Peel="PuddingLemonPeel",
            Meat="PuddingCoconutMeat", Shell="PuddingCoconutShell";
        internal const float PrepSeconds=4f;
        internal const float PeelKg=.2f, PeeledKg=1f-PeelKg, MeatKg=2f, ShellKg=Goods.CoconutKg-MeatKg;

        internal static void AddItems(List<GameObject> items)
        {
            FruitKitchen.AddItems(items);
            items.Add(Goods.Food(Peeled,Pick("去皮柠檬","Peeled Lemon"),
                Pick("厨房备料台剥出的柠檬果肉。可以直接吃、在燃气灶上制作缤纷果冻，或在备料台加 800 g 清水榨出 1.6 kg 柠檬果浆。",
                     "Peeled at a Kitchen Prep Table. Eat it fresh, make Rainbow Jelly at a Gas Range or blend with 800 g of Water at the table for 1.6 kg of Lemon Pulp."),
                "pudding_peeled_lemon_kanim",LemonRules.Kcal,LemonRules.Quality,LemonRules.FreshCycles,PeeledKg));
            items.Add(Goods.Food(Meat,Pick("椰肉","Coconut Meat"),
                Pick("从硬壳中剥出的白色果肉，清甜爽脆。可以直接食用、烤成焦糖烤椰盏，或在备料台加 2 kg 清水榨出 4 kg 椰汁。",
                     "Sweet, crisp white flesh from inside a coconut. Eat it fresh, bake a Caramel Coconut Cup or blend with 2 kg of Water for 4 kg of Coconut Juice."),
                "pudding_coconut_meat_kanim",Goods.CoconutKcal,0,Goods.CoconutDays,MeatKg));
            AddByproduct(Peel,Pick("柠檬皮","Lemon Peel"),Pick("剥柠檬时留下的芳香果皮。与植物纤维、清水一起送入植物粉碎机，制成植物混合液。",
                "Fragrant lemon rind. Combine with Plant Fiber and Water in a Plant Pulverizer for Plant Blend."),
                "pudding_lemon_peel_kanim",PeelKg,false);
            AddByproduct(Shell,Pick("椰壳","Coconut Shell"),Pick("取出椰肉后留下的硬壳。制作一份焦糖烤椰盏或调制四份果饮都要用一个。",
                "A hard shell left after removing the meat. Use one for a Caramel Coconut Cup or a batch of four fruit drinks."),
                "pudding_coconut_shell_kanim",ShellKg,true);

            void AddByproduct(string id,string title,string desc,string bank,float mass,bool counted)
            {
                string name=STRINGS.UI.FormatAsLink(title,CodexCache.FormatLinkID(id));
                string key="STRINGS.ITEMS.INDUSTRIAL_PRODUCTS."+id.ToUpperInvariant()+".";
                Strings.Add(key+"NAME",name);
                Strings.Add(key+"DESC",desc);
                Strings.Add("STRINGS.MISC.TAGS."+id.ToUpperInvariant(),title);
                TagManager.Create(id,title);
                var item=EntityTemplates.CreateLooseEntity(id,name,desc,mass,counted,Assets.GetAnim(bank),
                    "object",Grid.SceneLayer.Ore,EntityTemplates.CollisionShape.RECTANGLE,.58f,.42f,true);
                if(!counted)
                {
                    item.AddOrGet<EntitySplitter>();
                    item.AddOrGet<SimpleMassStatusItem>();
                }
                item.AddTag(GameTags.IndustrialIngredient);
                items.Add(item);
            }
        }

        static Part Output(string id,float units=1f)=>new Part(id,units,Part.TemperatureOperation.AverageTemperature);
        static Part[] Dessert(string berry=Goods.Bubbleberry,string fruit=Peeled)=>new[]{
            new Part(Goods.Berry,1),new Part("ColdWheatSeed",3),new Part("SpiceNut",1),
            new Part(berry,1),new Part(fruit,2),new Part("WormSuperFruit",1),new Part("Sucrose",2)};

        internal static void Register()
        {
            const string table=PrepTableConfig.ID,gas="GourmetCookingStation";
            FruitKitchen.Register();
            // Only the peel uses kg. Flesh and shell are separate counted outputs.
            Add(table,new[]{new Part(LemonRules.Fruit,1)},new[]{Output(Peeled),Output(Peel,PeelKg)},PrepSeconds,890,
                Pick("剥开 1 颗柠檬，得到 1 颗去皮柠檬和 200 g 柠檬皮。","Peel one Lemon to obtain a Peeled Lemon and 200 g of Lemon Peel."));
            Add(table,new[]{new Part(Goods.Coconut,1)},new[]{Output(Meat),Output(Shell)},PrepSeconds,891,
                Pick("敲开 1 颗椰子，得到 1 份椰肉和 1 个椰壳。","Open one Coconut to obtain one serving of Coconut Meat and one Coconut Shell."));

            // Native MilkPress sends stored liquid products to its dispenser.
            Add(MilkPressConfig.ID,new[]{new Part(Peel,PlantBlend.PeelKg),new Part(PuddingPuffpodConfig.FiberId,PlantBlend.FiberKg),
                new Part("Water",PlantBlend.WaterKg)},new[]{new Part(PlantBlend.Id,WetSeparation.SettlingBatchKg,
                Part.TemperatureOperation.AverageTemperature,true)},40,892,
                Pick("将 2 kg 柠檬皮、38 kg 植物纤维和 60 kg 清水粉碎成 100 kg 植物混合液。送到沉降桶静置，可分离出植物精油。",
                    "Pulverize 2 kg of Lemon Peel, 38 kg of Plant Fiber and 60 kg of Water into 100 kg of Plant Blend. Let it settle in a Settling Tank to separate Plant Oil."));

            var result=new[]{Output(Goods.RoyalFood)};
            string current=Add(gas,Dessert(),result,50,804,
                Pick("用 2 颗去皮柠檬制作缤纷果冻。先在厨房备料台给柠檬剥皮。",
                     "Use two Peeled Lemons in Rainbow Jelly. Peel the lemons at a Kitchen Prep Table first."));
            // The game follows a single obsolete-ID hop. Map both old queues directly.
            foreach(string berry in new[]{Goods.Bubbleberry,"PrickleFruit"})
                ComplexRecipeManager.Get().AddObsoleteIDMapping(
                    ComplexRecipeManager.MakeRecipeID(gas,Dessert(berry,"BeanPlantSeed"),result),current);
        }

        internal static string Add(string station,Part[] input,Part[] output,float seconds,int sort,string description)
        {
            string id=ComplexRecipeManager.MakeRecipeID(station,input,output);
            if(ComplexRecipeManager.Get().GetRecipe(id)==null)
                SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,output){
                    time=seconds,sortOrder=sort,description=description,fabricators=new List<Tag>{station},
                    nameDisplay=station==PrepTableConfig.ID || station==MilkPressConfig.ID ? ComplexRecipe.RecipeNameDisplay.IngredientToResult : ComplexRecipe.RecipeNameDisplay.Result});
            return id;
        }
    }
}
