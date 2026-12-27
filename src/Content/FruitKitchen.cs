using System.Collections.Generic;
using Pudding.Slimes.Chemistry;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Part = ComplexRecipe.RecipeElement;

namespace Pudding.Slimes
{
    // Only the ingredients are liquids. Every finished serving is a counted Edible.
    internal static class FruitKitchen
    {
        internal const string Amber="PuddingAmberBerries",Toast="PuddingCaramelCoconutCup",
            Dew="PuddingLemonCoconutDew",Punch="PuddingFruitPunch";

        internal sealed class Dish
        {
            internal readonly string Id,Bank,Title,Description,Method;
            internal readonly int Kcal,Quality,Days,Seconds,Servings;
            internal Dish(string id,string icon,int kcal,int quality,int days,int seconds,int servings,
                          string title,string description,string method)
            {
                Id=id;Bank="pudding_item_"+icon+"_kanim";
                Kcal=kcal;Quality=quality;Days=days;Seconds=seconds;Servings=servings;
                Title=title;Description=description;Method=method;
            }
            internal string Guide=>Pick(
                $"每份 {Kcal} 千卡，品质 +{Quality}，基础保鲜期 {Days} 周期。\n{Method}基础用时 {Seconds} 秒。",
                $"{Kcal} kcal per serving, quality +{Quality}. Keeps for {Days} cycles.\n{Method} Base time is {Seconds} s.");
            internal GameObject Create()=>Goods.Food(Id,Title,Description,Bank,Kcal,Quality,Days,1f);
        }

        internal static readonly Dish Berries=new Dish(Amber,"amberberries",2600,3,8,20,1,
            Pick("琥珀糖莓","Amber Berries"),
            Pick("薄脆的焦糖壳咔嚓一声，酸甜的泡泡莓汁就涌了出来。",
                 "Crack through a thin shell of caramel for a burst of tart Bubbleberry juice."),
            Pick("在电动烤炉上将 1 串[Bubbleberry]裹上 5 kg [CaramelGel]，烤成 1 份。",
                 "Glaze one cluster of [Bubbleberry] with 5 kg of [CaramelGel] on an Electric Grill for one serving."));
        internal static readonly Dish Coconut=new Dish(Toast,"caramelcoconutcup",3200,4,6,30,1,
            Pick("焦糖烤椰盏","Caramel Coconut Cup"),
            Pick("椰肉在自己的壳里烤得焦香，边缘还挂着一圈脆糖。",
                 "Coconut meat toasted in its shell with a crisp caramel rim."),
            Pick("在燃气灶上把 1 份[CoconutMeat]填入 1 个[CoconutShell]，淋上 5 kg [CaramelGel]，烤成 1 份。",
                 "Fill one [CoconutShell] with one serving of [CoconutMeat] and 5 kg of [CaramelGel]. Bake at a Gas Range for one serving."));
        internal static readonly Dish Lemon=new Dish(Dew,"lemoncoconutdew",390,3,4,15,4,
            Pick("柠檬椰露","Lemon Coconut Dew"),
            Pick("清甜的椰露盛在剖开的椰壳里，壳沿别着一片酸柠檬。",
                 "Sweet coconut dew served in a coconut shell with a tart lemon slice on the rim."),
            Pick("复制人在[PrepTable]用 2.4 kg [CoconutJuice]、1.6 kg [LemonPulp]和 1 个[CoconutShell]调出 4 份。两种原液都以瓶装送入，调好后盛在椰壳里，按份取食。",
                 "At a [PrepTable], a Duplicant mixes 2.4 kg of [CoconutJuice] and 1.6 kg of [LemonPulp] with one [CoconutShell] for four edible servings. Deliver both liquids in bottles. Serve in the coconut shell."));
        internal static readonly Dish Fruit=new Dish(Punch,"fruitpunch",550,4,4,15,4,
            Pick("缤纷果饮","Fruit Punch"),
            Pick("杯底的泡泡莓果浆还没搅匀。最后一口总是最甜的。",
                 "The Bubbleberry pulp settles at the bottom. The last sip is always the sweetest."),
            Pick("复制人在[PrepTable]用 2 kg [BubbleberryPulp]、1.6 kg [LemonPulp]、0.4 kg [Water]和 1 个[CoconutShell]调出 4 份。果浆用瓶装配送，白口只收清水。成品按份取食。",
                 "At a [PrepTable], a Duplicant mixes 2 kg of [BubbleberryPulp], 1.6 kg of [LemonPulp] and 0.4 kg of [Water] with one [CoconutShell] for four edible servings. Deliver pulps in bottles. Only Water enters the inlet."));

        internal static bool IsDish(string id)=>id==Amber || id==Toast || id==Dew || id==Punch;
        internal static bool JuiceIngredient(string id)=>id==BrewingGoods.Berry || id==BrewingGoods.CoconutJuice || id==BrewingGoods.Lemon;
        internal static string DrinkClip(Tag product)=>product==(Tag)Dew?"juice_coconut":product==(Tag)Punch?"juice_berry":null;

        internal static void AddItems(List<GameObject> items)
        {
            foreach(var dish in new[]{Berries,Coconut,Lemon,Fruit})items.Add(dish.Create());
        }

        internal static void Register()
        {
            void Cook(Dish dish,string station,int sort,Part[] input,string text)
            {
                // Use the native unit count. Leaving storeElement false bypasses the juice buffer.
                var output=new Part(dish.Id,dish.Servings,Part.TemperatureOperation.AverageTemperature);
                FruitPrep.Add(station,input,new[]{output},dish.Seconds,sort,text);
            }
            Cook(Berries,"CookingStation",810,new[]{new Part(Goods.Bubbleberry,1),new Part(Goods.CaramelGel,5)},
                Pick("给 1 串泡泡莓裹上 5 kg 焦糖凝胶，烤成 1 份琥珀糖莓。",
                     "Coat one cluster of Bubbleberries in 5 kg of Caramel Gel and grill it for one serving of Amber Berries."));
            Cook(Coconut,"GourmetCookingStation",811,new[]{new Part(FruitPrep.Meat,1),new Part(FruitPrep.Shell,1),new Part(Goods.CaramelGel,5)},
                Pick("用 1 个椰壳盛起 1 份椰肉，淋上 5 kg 焦糖凝胶，烤成 1 份焦糖烤椰盏。",
                     "Bake one serving of Coconut Meat in one Coconut Shell with 5 kg of Caramel Gel for one Caramel Coconut Cup."));
            Cook(Lemon,PrepTableConfig.ID,990,new[]{new Part(BrewingGoods.CoconutJuice,2.4f),new Part(BrewingGoods.Lemon,1.6f),new Part(FruitPrep.Shell,1)},
                Pick("用瓶装椰汁和柠檬果浆调制 4 份柠檬椰露。每批用 1 个椰壳盛装，成品落地。",
                     "Mix bottled Coconut Juice and Lemon Pulp for four servings of Lemon Coconut Dew. Serve each batch in one Coconut Shell. Servings drop at the table."));
            Cook(Fruit,PrepTableConfig.ID,991,new[]{new Part(BrewingGoods.Berry,2),new Part(BrewingGoods.Lemon,1.6f),new Part("Water",.4f),new Part(FruitPrep.Shell,1)},
                Pick("用两种瓶装果浆和清水调制 4 份缤纷果饮。每批用 1 个椰壳盛装，成品落地。白口只收清水。",
                     "Mix both bottled pulps with Water for four servings of Fruit Punch. Serve each batch in one Coconut Shell. Servings drop at the table. Only Water enters the inlet."));
        }
    }
}
