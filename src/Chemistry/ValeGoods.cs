using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
using static Pudding.Slimes.SlimeText;
using Item = ComplexRecipe.RecipeElement;

namespace Pudding.Slimes.Chemistry
{
    internal static class ValeGoods
    {
        internal const string Potash="PuddingPotash";
        internal static readonly string[] GradesZh = {"劣质","普通","精良","完美"};
        internal static readonly string[] GradesEn = {"Poor","Common","Refined","Perfect"};
        internal static readonly string[] Tiers = {"Ⅰ","Ⅱ","Ⅲ"};
        internal static void AddItems(List<GameObject> items)
        {
            FiberFilter.Add(items);
            void Add(string id,string zh,string en,string bank,string description)
            {
                var name = Pick(zh,en);
                var prefab = Goods.Loose(id,name,description,"pudding_"+bank+"_kanim",1f);
                Strings.Add("STRINGS.MISC.TAGS."+id.ToUpperInvariant(),name);
                TagManager.Create(id,name);
                items.Add(prefab);
            }
            Add("PuddingFlux","助焊剂","Soldering Flux","flux",Pick("用精炼锡和史莱姆凝胶调配的助焊剂。","A flux blended from refined Tin and Slime Gel."));
            Add(Potash,"钾盐","Potash","item_potash",
                Pick("碎石机处理工业污泥时回收的盐类。可送到高级化学调配台制作封装火药。",
                    "Recovered from Industrial Sludge in the Rock Crusher. Used to make Packaged Gunpowder at the Advanced Chemical Station."));
            Add(PopTrial.Powder,"封装火药","Packaged Gunpowder","item_gunpowder",
                Pick("高级化学调配台每批生产 50 kg，正好够制作一批 TNT。","One 50 kg batch from the Advanced Chemical Station supplies one batch of TNT."));
            // The original prefab ID stays intact. A legacy unit already weighed 1 kg.
            Add(PopTrial.Token,"TNT","TNT","item_tntculture",
                Pick("按质量计量的工业物资。可通过运输轨道运送，复制人或自动清扫器可将其装入 TNT 发射器。",
                    "An industrial ingredient measured by mass. Conveyor Rails can transport it. Duplicants and Auto-Sweepers can load it into a TNT Dispenser."));
            Add(WetIds.Dust,"污浊凝胶粉尘","Dirty Gel Dust","dirtygeldust",
                Pick("粉碎凝胶岩得到的粉尘。用瓶装清水或乙醇调配对应的稀释凝胶液。","Ground Gelstone. Mix with bottled Water or Ethanol to prepare the corresponding gel."));
            Add(WetIds.Floc,"絮凝剂","Flocculant","flocculant",
                Pick("可加快稀释凝胶液分层。沉降桶每处理 100 kg 含硫海水必须使用 1 kg 絮凝剂。","Speeds up settling of Diluted Gel. Required for Sulfurous Seawater at 1 kg per 100 kg batch."));
            Add(WetIds.Mud,"凝胶底泥","Gel Sediment","gelsediment",
                Pick("由稀释凝胶液或植物混合液沉降得到，也由藻类光合反应器产出。","Solids from settling Diluted Gel or Plant Blend, also produced by the Algae Photobioreactor."));
            for(int i=1;i<=3;i++)
                Add(CoreProcessing.Powder(i),Tiers[i-1]+"级史莱姆核心粉末","Slime Core Powder "+Tiers[i-1],"corepowder_"+i,
                    Pick("每千克粉末配 9 千克瓶装清水，制成 10 千克同级核心溶液。","Combine 1 kg of powder with 9 kg of bottled Water for 10 kg of Core Solution of the same grade."));
            for(int raw=1;raw<=6;raw++)
                foreach(bool royal in new[]{false,true})
                {
                    int grade=Extraction.Compact(raw);
                    string bonus = (Extraction.BonusHundredths(royal,grade) / 100m)
                        .ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
                    Add(Extraction.Prefab(royal,raw),(royal?"皇家结晶":"史莱姆结晶")+" · "+GradesZh[grade-1],
                        GradesEn[grade-1]+(royal?" Royal":" Slime")+" Crystal",
                        (royal?"royalcrystal_":"slimecrystal_")+raw,
                        SlimeText.Fmt("采收时定级。每处理 100 kg 核心溶液消耗 500 g 结晶。装入萃取器可使萃取率提高 {0} {1}",
                            "Graded at harvest. Consumed at 500 g per 100 kg of Core Solution. Increases the extraction rate by {0} {1}",
                            bonus,bonus=="1"?Pick("个百分点。","percentage point."):Pick("个百分点。","percentage points.")));
                    if(raw!=Extraction.PrefabGrade(grade)){
                        // Old stock still satisfies the corresponding catalyst order.
                        var prefab=items[items.Count-1].GetComponent<KPrefabID>();
                        prefab.AddTag(Extraction.Crystal(royal,grade));
                        prefab.AddTag(GameTags.HideFromSpawnTool);
                        prefab.AddTag(GameTags.HideFromCodex);
                    }
                }
        }

        static Item Product(string tag,int mass,bool pipe=false) =>
            new Item(tag,mass,Item.TemperatureOperation.AverageTemperature,pipe);

        internal static void CrushingAndSeparation()
        {
            FiberFilter.Register();
            RegisterMineralOrders();
        }

        internal static void RegisterMineralOrders()
        {
            // Match the existing rock crushing and native Sludge Press cycle times.
            void Order(string station,string material,int kg,List<Item> output,float seconds,string desc,int sort,
                ComplexRecipe.RecipeNameDisplay display=ComplexRecipe.RecipeNameDisplay.Result)
            {
                var input = new[]{new Item(material,kg)};
                var products = output.ToArray();
                string id = ComplexRecipeManager.MakeRecipeID(station,input,products);
                if(ComplexRecipeManager.Get().GetRecipe(id)!=null)return;
                SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,products) {
                    time=seconds,description=desc,nameDisplay=display,
                    fabricators=new List<Tag>{station},sortOrder=sort
                });
            }
            Order("SludgePress",ValeSoil.Soil,100,new List<Item>{Product("Dirt",90),Product(ValeMatter.Dirty,10,true)},20f,
                Pick("将 100 千克凝胶土分离成 90 千克泥土和 10 千克污浊凝胶。","Separate 100 kg of Gel Soil into 90 kg of Dirt and 10 kg of Dirty Gel."),875,
                ComplexRecipe.RecipeNameDisplay.Composite);
            Order("RockCrusher",Dewdrop.Rock,100,new List<Item>{Product(WetIds.Dust,5),Product("Sand",95)},40f,
                Pick("每 100 千克凝胶岩可磨出 5 千克污浊凝胶粉尘与 95 千克沙子。","Crush 100 kg of Gelstone into 5 kg of Dirty Gel Dust and 95 kg of Sand."),876);
            Order("RockCrusher",Seawater.Sludge,10,new List<Item>{Product(Potash,5),Product("Clay",5)},40f,
                Pick("将 10 kg 工业污泥分离为 5 kg 钾盐和 5 kg 黏土。",
                    "Separate 10 kg of Industrial Sludge into 5 kg of Potash and 5 kg of Clay."),900,
                ComplexRecipe.RecipeNameDisplay.Composite);
            for(int i=0;i<=3;i++)
            {
                int powder=CoreProcessing.Dust(i),sand=CoreProcessing.Sand(i);
                var output=new List<Item>();
                if(powder>0)output.Add(Product(CoreProcessing.Powder(i),powder));
                if(sand>0)output.Add(Product("Sand",sand));
                string desc=i==0?Pick("初阶史莱姆核心只能磨成沙子。","Basic Slime Cores yield only Sand."):
                    SlimeText.Fmt("将一枚完整的史莱姆核心磨成{0}级核心粉末。","Grind a whole Slime Core into Core Powder {0}.",Tiers[i-1]);
                Order("RockCrusher",CoreProcessing.Input(i),CoreProcessing.CoreKg,output,40f,desc,877+i);
            }
        }
    }

    // The native element panel labels a recipe with its first output even for
    // composite recipes. Leave station titles and all unrelated cards alone.
    [HarmonyPatch(typeof(CodexRecipePanel),"ConfigureComplexRecipe")]
    internal static class GelSoilRecipeTitle
    {
        internal static bool Applies(ComplexRecipe r,bool stationTitle)
        {
            if(stationTitle || r==null || r.nameDisplay!=ComplexRecipe.RecipeNameDisplay.Composite ||
               r.fabricators?.Count!=1 || r.ingredients?.Length!=1 || r.results?.Length!=2)return false;
            if(r.fabricators[0]==SludgePressConfig.ID && r.ingredients[0].material==ValeSoil.Soil)
                return r.results[0].material=="Dirt" && r.results[1].material==ValeMatter.Dirty;
            return r.fabricators[0]=="RockCrusher" && r.ingredients[0].material==Seawater.Sludge &&
                r.results[0].material==ValeGoods.Potash && r.results[1].material=="Clay";
        }

        static void Postfix(ComplexRecipe ___complexRecipe,bool ___useFabricatorForTitle,LocText ___title)
        {
            if(Applies(___complexRecipe,___useFabricatorForTitle) && ___title!=null)
                ___title.text=___complexRecipe.GetUIName(false);
        }
    }
}
