using System;
using System.Collections.Generic;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;
using W=Pudding.Slimes.Chemistry.WetIds;
using B=Pudding.Slimes.Chemistry.BrewingGoods;
using T=Pudding.Slimes.Chemistry.TrialFacilities;
using C=Pudding.Slimes.Chemistry.CoreProcessing;

namespace Pudding.Slimes
{
    // Each row describes one direction of a process. Both ends are built together
    // after the native building, element, plant and custom material pages exist.
    internal static partial class ValeChemBook
    {
        internal static void ProcessRows(Action<string,bool,string[]> add)
        {
            void Uses(string machine,params string[] ids)=>add(machine,false,ids);
            void Makes(string machine,params string[] ids)=>add(machine,true,ids);
            Uses(W.Settle,W.Diluted,W.AlcoholGel,W.Floc,Seawater.Sea,PlantBlend.Id,FiberFilter.Id);
            Makes(W.Settle,W.Nutrient,W.AlcoholFeed,W.Mud,"DirtyWater","Sulfur",Seawater.Sludge,Solvents.PlantOil);
            Uses(W.Distill,W.Nutrient,W.AlcoholFeed);
            Makes(W.Distill,W.Rich,"Water",Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal,ExtractOrder.Spent);
            Uses(T.Extractor,Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal);
            Makes(T.Extractor,ExtractOrder.Spent);
            for(int tier=1;tier<=3;tier++){
                string extract=new ExtractOrder(tier,0,0).Id;
                Uses(T.Extractor,C.Solution(tier));
                Makes(T.Extractor,extract);
                Uses(W.Distill,extract);
                Makes(W.Distill,C.Slurry(tier));
            }
            foreach(bool royal in new[]{false,true}){
                string bed=royal?T.Royal:T.Bed;
                Uses(bed,C.Input(royal?3:2),royal?"PuddingRoyalGel":Goods.Gel,W.Rich);
                for(int grade=1;grade<=Extraction.Grades;grade++){
                    string crystal=Extraction.Crystal(royal,grade);
                    Makes(bed,crystal);
                    Uses(T.Extractor,crystal);
                }
            }
            Uses(W.Reactor,VentMatter.Gas,"Hydrogen","Iron");
            Makes(W.Reactor,AmmoniaMatter.Gas,AmmoniaMatter.Liquid,"Rust");
            Uses(PulseReactorConfig.ID,VentMatter.Gas,BionicParts.Titanium,"PuddingRoyalGel",Solvents.PlantOil,PulseOrder.FullCell);
            Makes(PulseReactorConfig.ID,NitrideMaterial.Id,Solvents.Royal,FossilLockerConfig.Battery);
            Uses(LemonRules.Tree,W.Nutrient);
            Uses(ValeRules.Berry,W.Nutrient);
            foreach(string dish in new[]{"PuddingDish","PuddingAdvancedDish"}){
                Uses(dish,Goods.Cap,W.Nutrient,B.Yeast,"Sucrose");
                Makes(dish,B.Yeast);
            }
            Uses(KegConfig.ID,B.Yeast,B.Berry,B.Lemon,B.CoconutJuice,B.Wort,"Sucrose");
            Makes(KegConfig.ID,B.Must);
            foreach(var wine in WineSet.All){
                Makes(KegConfig.ID,wine.Id);
                Uses(CaskConfig.ID,wine.Id);
                Makes(CaskConfig.ID,wine.Reserve);
                Uses(TavernConfig.ID,wine.Id,wine.Reserve);
                Uses(TradeStationConfig.ID,wine.Id,wine.Reserve);
            }
        }

        internal static string ArticleKey(string id)
        {
            if(string.IsNullOrEmpty(id) || CodexCache.entries==null)return null;
            if(SlimeElementLinks.Resolve(id,out var mapped))return mapped;
            if(Resolve(id,out var alias))return alias;
            string key=Key(id);
            return CodexCache.entries.TryGetValue(key,out var page) && page!=null && !page.disabled?key:null;
        }

        // Native ingredient alternatives produce new recipe objects without the source marker.
        internal static bool ProcessRecipe(ComplexRecipe recipe)
        {
            if(recipe?.ingredients==null || recipe.results==null || recipe.fabricators==null)return false;
            bool ModItem(ComplexRecipe.RecipeElement item)=>item.material.Name?.StartsWith("Pudding",StringComparison.Ordinal)==true;
            return SlimeRecipeRibbon.Owns(recipe) || Array.Exists(recipe.ingredients,ModItem) || Array.Exists(recipe.results,ModItem);
        }
        static IEnumerable<ComplexRecipe> ActiveRecipes()
        {
            var all=ComplexRecipeManager.Get()?.recipes;
            if(all==null)yield break;
            foreach(var r in all)
                if(ProcessRecipe(r) && Game.IsCorrectDlcActiveForCurrentSave(r) && !r.IsAnyProductDeprecated())yield return r;
        }

        // Keep order stable, merge repeat recipes and collapse aliases before publishing.
        internal static Dictionary<string,List<string>[]> ProcessIndex(Func<string,string> resolve,
            IEnumerable<ComplexRecipe> recipes)
        {
            var index=new Dictionary<string,List<string>[]>();
            void Put(string from,int group,string to){
                if(!index.TryGetValue(from,out var rows))
                    index[from]=rows=new[]{new List<string>(),new List<string>(),new List<string>(),new List<string>()};
                if(!rows[group].Contains(to))rows[group].Add(to);
            }
            void Connect(string machine,bool output,string[] items){
                var station=resolve(machine);
                if(string.IsNullOrEmpty(station))return;
                foreach(string id in items){
                    var item=resolve(id);
                    if(string.IsNullOrEmpty(item) || item==station)continue;
                    Put(station,output?1:0,item);
                    Put(item,output?2:3,station);
                }
            }
            ProcessRows(Connect);
            if(recipes!=null)foreach(var recipe in recipes){
                if(!ProcessRecipe(recipe))continue;
                foreach(var fabricator in recipe.fabricators){
                    var station=fabricator.Name;
                    if(station!=W.Mix && station!=AdvancedMix.Id && station!=PulseReactorConfig.ID &&
                       station!="RockCrusher" && station!="SludgePress" && station!=KilnConfig.ID &&
                       station!=MetalRefineryConfig.ID && station!=SupermaterialRefineryConfig.ID &&
                       station!=PrepTableConfig.ID && station!=MilkPressConfig.ID && station!="GourmetCookingStation" &&
                       station!=CraftingTableConfig.ID && station!=BionicParts.Bench)continue;
                    Connect(station,false,Array.ConvertAll(recipe.ingredients,x=>x.material.Name));
                    Connect(station,true,Array.ConvertAll(recipe.results,x=>x.material.Name));
                }
            }
            return index;
        }

        internal static string ProcessNote(string id)
        {
            switch(id){
                case W.Reactor:case AmmoniaMatter.Gas:case AmmoniaMatter.Liquid:
                    return Fmt("• 气体反应釜上口接氮气，下口接氢气，按 14∶3 的质量比合成氨。每产出 100 kg 氨消耗 500 g 精炼铁，留下 500 g 铁锈。\n• 选择氨气走上方气口，选择液氨走下方液口。液氨要求冷却液低于 {0:0.##} ℃，冷量不足会减速或暂停，不会改出氨气。",
                        "• Supply Nitrogen at the upper inlet and Hydrogen below in a 14:3 mass ratio. The Gas Reactor consumes 500 g of Iron per 100 kg of ammonia and returns 500 g of Rust.\n• Select gas for the upper outlet or liquid for the lower one. Liquid Ammonia requires coolant below {0:0.##} °C. Insufficient cooling slows or stops production without switching to gas.",
                        AmmoniaMatter.BoilK-273.15-ReactorCycle.Safety);
                case VentMatter.Gas:
                    return Pick("气体反应釜用氮气和氢气合成氨气或液氨。脉冲反应釜每批消耗 23 kg 瓶装氮气、77 kg 钛和 1 节满生物电池，40 秒合成 100 kg 氮化钛，返还空电池。",
                        "The Gas Reactor combines Nitrogen and Hydrogen to make gaseous or liquid ammonia. The Pulse Reactor uses 23 kg of bottled Nitrogen, 77 kg of Titanium and one charged Bio Battery to make 100 kg of Titanium Nitride in 40 s and returns the empty cell.");
                case BionicParts.Titanium:
                    return Pick("脉冲反应釜每批消耗 77 kg 钛、23 kg 瓶装氮气和 1 节满生物电池，40 秒合成 100 kg 氮化钛，返还空电池。",
                        "Combine 77 kg of Titanium, 23 kg of bottled Nitrogen and one charged Bio Battery in the Pulse Reactor for 100 kg of Titanium Nitride in 40 s. The empty cell is returned.");
                case Goods.Gel:case T.Bed:
                    return Fmt("普通晶床以高阶史莱姆核心为晶种。每批消耗 {0} kg 史莱姆凝胶和 5 kg 浓缩营养液，300 秒后可采收 15 kg 结晶。晶种不按批次消耗。",
                        "A High-Tier Slime Core seeds the Crystal Bed and stays in place. Each batch consumes {0} kg of Slime Gel and 5 kg of Concentrated Nutrient Solution to grow 15 kg of crystals in 300 s.",TrialBedRules.GelPerBatch(false));
                case T.Royal:case "PuddingRoyalGel":
                    string bed=Fmt("皇家晶床以彩虹核心为晶种。每批消耗 {0} kg 皇家凝胶和 5 kg 浓缩营养液，600 秒后可采收 15 kg 皇家结晶。晶种不按批次消耗。",
                        "A Rainbow Core seeds the Royal Crystal Bed and stays in place. Each batch consumes {0} kg of Royal Gel and 5 kg of Concentrated Nutrient Solution to grow 15 kg of Royal Crystals in 600 s.",TrialBedRules.GelPerBatch(true));
                    return id==T.Royal?bed:bed+"\n"+ProcessNote(PulseReactorConfig.ID);
                case PulseReactorConfig.ID:
                    return Pick("脉冲反应釜用 10 kg 皇家凝胶、40 kg 植物精油和 1 节满生物电池，30 秒制成 50 kg 皇家溶剂，返还 1 节空电池。",
                        "The Pulse Reactor combines 10 kg of Royal Gel, 40 kg of Plant Oil and one charged Bio Battery to produce 50 kg of Royal Solvent in 30 s and returns the empty cell.");
                case W.Distill:
                    return Pick("每 100 kg 精华萃取液产出 10 kg 同级原浆、45 kg 原萃取剂和 45 kg 萃余液。萃取剂从 2 号口回收，萃余液单独装瓶。",
                        "Distilling 100 kg of extract yields 10 kg of matching slurry, 45 kg of the original solvent at outlet 2 and 45 kg of separately bottled Raffinate.");
                default:return null;
            }
        }

        internal static void AttachProcesses()
        {
            var index=ProcessIndex(ArticleKey,ActiveRecipes());
            var pages=CodexCache.entries;
            var titles=new[]{Pick("原料与耗材","Inputs and Supplies"),Pick("产物","Products"),
                Pick("生产建筑","Produced at"),Pick("使用地点","Used at")};
            foreach(string source in new[]{W.Reactor,AmmoniaMatter.Gas,AmmoniaMatter.Liquid,VentMatter.Gas,
                    BionicParts.Titanium,Goods.Gel,T.Bed,T.Royal,"PuddingRoyalGel",PulseReactorConfig.ID,W.Distill}){
                var key=ArticleKey(source);
                if(key!=null && index.ContainsKey(key))
                    pages[key].contentContainers.Add(Block(Pick("加工说明","Processing Notes"),ProcessNote(source)));
            }
            string Destination(string key)=>STRINGS.UI.FormatAsLink(Plain(pages[key].name),key);
            foreach(var pair in index){
                var page=pages[pair.Key];
                for(int i=0;i<titles.Length;i++){
                    var ids=pair.Value[i];
                    if(ids.Count==0)continue;
                    page.contentContainers.Add(Block(titles[i],string.Join("  ·  ",ids.ConvertAll(Destination))));
                }
            }
        }
    }
}
