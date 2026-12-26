using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Part = ComplexRecipe.RecipeElement;

namespace Pudding.Slimes
{
    internal static class FruitPrep
    {
        internal const string Peeled="PuddingPeeledLemon", Peel="PuddingLemonPeel",
            Meat="PuddingCoconutMeat", Shell="PuddingCoconutShell";
        internal const float PeelKg=.2f, PeeledKg=1f-PeelKg, MeatKg=2f, ShellKg=Goods.CoconutKg-MeatKg;

        internal static void AddItems(List<GameObject> items)
        {
            items.Add(Goods.Food(Peeled,Pick("去皮柠檬","Peeled Lemon"),
                Pick("厨房备料台剥出的柠檬果肉。可以直接吃，也可在燃气灶上做成缤纷果冻。",
                     "The flesh of a lemon peeled at a Kitchen Prep Table. Eat it fresh or make Rainbow Jelly at a Gas Range."),
                "pudding_peeled_lemon_kanim",LemonRules.Kcal,LemonRules.Quality,LemonRules.FreshCycles,PeeledKg));
            items.Add(Goods.Food(Meat,Pick("椰肉","Coconut Meat"),
                Pick("从硬壳中剥出的白色果肉，清甜爽脆。可以直接食用。",
                     "Sweet, crisp white flesh from inside a coconut. Ready to eat."),
                "pudding_coconut_meat_kanim",Goods.CoconutKcal,0,Goods.CoconutDays,MeatKg));
            AddByproduct(Peel,Pick("柠檬皮","Lemon Peel"),Pick("剥柠檬时留下的芳香果皮。可与乙醇调配成植物精油。",
                "Fragrant rind from a lemon. Blend it with Ethanol to make Plant Oil."),
                "pudding_lemon_peel_kanim",PeelKg,false);
            AddByproduct(Shell,Pick("椰壳","Coconut Shell"),Pick("取出椰肉后留下的硬壳，可以单独储存。",
                "A hard shell left after removing the meat. Can be stored separately."),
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
            // Only the peel uses kg. Flesh and shell are separate counted outputs.
            Add(table,new[]{new Part(LemonRules.Fruit,1)},new[]{Output(Peeled),Output(Peel,PeelKg)},10,890,
                Pick("剥开 1 颗柠檬，得到 1 颗去皮柠檬和 200 g 柠檬皮。","Peel one Lemon to obtain a Peeled Lemon and 200 g of Lemon Peel."));
            Add(table,new[]{new Part(Goods.Coconut,1)},new[]{Output(Meat),Output(Shell)},10,891,
                Pick("敲开 1 颗椰子，得到 1 份椰肉和 1 个椰壳。","Open one Coconut to obtain one serving of Coconut Meat and one Coconut Shell."));

            var result=new[]{Output(Goods.RoyalFood)};
            string current=Add(gas,Dessert(),result,50,804,
                Pick("用 2 颗去皮柠檬制作缤纷果冻。先在厨房备料台给柠檬剥皮。",
                     "Use two Peeled Lemons in Rainbow Jelly. Peel the lemons at a Kitchen Prep Table first."));
            // The game follows a single obsolete-ID hop. Map both old queues directly.
            foreach(string berry in new[]{Goods.Bubbleberry,"PrickleFruit"})
                ComplexRecipeManager.Get().AddObsoleteIDMapping(
                    ComplexRecipeManager.MakeRecipeID(gas,Dessert(berry,"BeanPlantSeed"),result),current);
        }

        static string Add(string station,Part[] input,Part[] output,float seconds,int sort,string description)
        {
            string id=ComplexRecipeManager.MakeRecipeID(station,input,output);
            if(ComplexRecipeManager.Get().GetRecipe(id)==null)
                SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,output){
                    time=seconds,sortOrder=sort,description=description,fabricators=new List<Tag>{station},
                    nameDisplay=station==PrepTableConfig.ID ? ComplexRecipe.RecipeNameDisplay.IngredientToResult : ComplexRecipe.RecipeNameDisplay.Result});
            return id;
        }
    }
}
