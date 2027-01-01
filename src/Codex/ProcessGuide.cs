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
            Uses(W.Settle,AmmoniaMatter.Mixed,W.Diluted,W.AlcoholGel,W.Floc,Seawater.Sea,PlantBlend.Id,FiberFilter.Id);
            Makes(W.Settle,W.Nutrient,W.AlcoholFeed,W.Mud,"DirtyWater","Sulfur",Seawater.Sludge,Solvents.PlantOil);
            Uses(W.Distill,AmmoniaMatter.Solution,W.Nutrient,W.AlcoholFeed);
            Makes(W.Distill,AmmoniaMatter.Gas,W.Rich,"Water",Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal,ExtractOrder.Spent);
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
            Uses(AlgaeReactorConfig.ID,"Algae",FoamMatter.Foam,"CarbonDioxide");
            Makes(AlgaeReactorConfig.ID,"Oxygen",VentMatter.Gas,W.Mud);
            Uses(AdvancedFarmConfig.ID,"Fertilizer",AmmoniaMatter.Urea,AmmoniaMatter.Solution);
            Makes(AdvancedFarmConfig.ID,AdvancedToolsConfig.ID);
            Uses(W.Reactor,VentMatter.Gas,"Hydrogen","Iron","Water",AmmoniaMatter.Gas,"CarbonDioxide");
            Makes(W.Reactor,AmmoniaMatter.Gas,AmmoniaMatter.Solution,"Rust",AmmoniaMatter.Urea,"Water");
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
                case AlgaeReactorConfig.ID:return AlgaeReactorConfig.Notes;
                case FoamMatter.Foam:
                    return Pick("泡泡史莱姆每吃下 20 kg 塑料，就会吐出 20 kg 泡沫凝胶。幼体死亡留下 10 kg，成体未分裂时留下 40 kg。每分裂出 1 枚蛋，凝胶减少 10 kg。可供藻类光合反应器使用。加热至 160 °C 可获得石脑油。",
                        "Bubble Slimes turn 20 kg of Plastic into 20 kg of Foam Gel. Hatchlings drop 10 kg on death. Adults drop 40 kg, reduced by 10 kg for each egg from a split. Use it in the Algae Photobioreactor. Heat the gel to 160 °C to obtain Naphtha.");
                case AmmoniaMatter.Urea:
                    return Pick("气体反应釜选择「合成尿素」，上接氨气、下接二氧化碳。无需催化剂。达到 180 °C 和 15 MPa 后反应 60 秒，消耗 8.5 kg 氨气和 11 kg 二氧化碳，产出 15 kg 尿素和 4.5 kg 清水。清水可回流至气体反应釜。","Select Urea at the Gas Reactor. Feed ammonia gas above and carbon dioxide below. No catalyst required. After reaching 180 °C and 15 MPa, a 60 s reaction converts 8.5 kg ammonia gas and 11 kg carbon dioxide into 15 kg Urea and 4.5 kg Water. Return the water to the Gas Reactor.");
                case AdvancedFarmConfig.ID:case AdvancedToolsConfig.ID:
                    return Pick("高级农业站每份消耗 5 kg 肥料、3 kg 尿素和 2 kg 氨水。高级微肥将普通微肥的生长加成翻倍，持续时间相同，不能叠加。","An Advanced Farm Station uses 5 kg Fertilizer, 3 kg Urea and 2 kg Aqueous Ammonia per dose. Doubles the usual growth bonus for the same duration. Does not stack.")+"\n"+FarmRules.StockInfo;
                case W.Reactor:case AmmoniaMatter.Gas:case AmmoniaMatter.Solution:
                    return Pick("• 合成尿素　上口接 8.5 kg 氨气，下口接 11 kg 二氧化碳。预热至 180 °C、加压至 15 MPa（最高 2,000 W），再以 240 W 反应 60 秒，产出 15 kg 尿素，液体绿口排出 4.5 kg 清水。无需催化剂和冷却液。\n• 合成氨　上口接氮气，下口接氢气，质量比 14∶3。每合成 100 kg 氨消耗 500 g 精炼铁，留下等量铁锈。\n• 氨气从上方绿口送出。选择氨水时，每 1 kg 氨需从冷却液入口上方的白口加入 4 kg 清水，从下方绿口送出 5 kg 氨水。冷却液单独循环。\n• 蒸馏器可将 100 kg 氨水回收为 20 kg 氨气和 80 kg 清水。高级化学调配台可将 50 kg 氨水与 100 kg 萃余液调成混合废液。",
                        "• Urea    Supply 8.5 kg ammonia gas above and 11 kg carbon dioxide below. Heat to 180 °C and compress to 15 MPa (up to 2,000 W), then run at 240 W for 60 s to produce 15 kg Urea and 4.5 kg Water at the liquid outlet. No catalyst or coolant required.\n• Ammonia    Supply Nitrogen above Hydrogen in a 14:3 mass ratio. Each 100 kg of ammonia uses 500 g Iron and yields 500 g Rust.\n• The upper outlet delivers gas. For aqueous ammonia, supply 4 kg Water per kg of ammonia above the coolant inlet for 5 kg of solution at the lower outlet. Coolant circulates separately.\n• Distill 100 kg of solution into 20 kg of Ammonia Gas and 80 kg of Water, or mix 50 kg with 100 kg of Raffinate at the Advanced Chemical Station.");
                case VentMatter.Gas:
                    return Pick("藻类光合反应器每秒可产 400–500 g 氮气。气体反应釜用氮气和氢气合成氨气或氨水。脉冲反应釜每批消耗 23 kg 瓶装氮气、77 kg 钛和 1 节满-生物电池，40 秒合成 100 kg 氮化钛，返还空电池。",
                        "The Algae Photobioreactor produces 400–500 g/s Nitrogen. The Gas Reactor combines Nitrogen and Hydrogen to make ammonia gas or aqueous ammonia. The Pulse Reactor uses 23 kg of bottled Nitrogen, 77 kg of Titanium and one charged Bio Battery to make 100 kg of Titanium Nitride in 40 s and returns the empty cell.");
                case BionicParts.Titanium:
                    return Pick("脉冲反应釜每批消耗 77 kg 钛、23 kg 瓶装氮气和 1 节满-生物电池，40 秒合成 100 kg 氮化钛，返还空电池。",
                        "Combine 77 kg of Titanium, 23 kg of bottled Nitrogen and one charged Bio Battery in the Pulse Reactor for 100 kg of Titanium Nitride in 40 s. The empty cell is returned.");
                case Goods.Gel:case T.Bed:
                    return Fmt("普通晶床以高阶史莱姆核心为晶种。每批消耗 {0} kg 史莱姆凝胶和 5 kg 浓缩营养液，300 秒后可采收 15 kg 结晶。晶种不按批次消耗。",
                        "A High-Tier Slime Core seeds the Crystal Bed and stays in place. Each batch consumes {0} kg of Slime Gel and 5 kg of Concentrated Nutrient Solution to grow 15 kg of crystals in 300 s.",TrialBedRules.GelPerBatch(false));
                case T.Royal:case "PuddingRoyalGel":
                    string bed=Fmt("皇家晶床以彩虹核心为晶种。每批消耗 {0} kg 皇家凝胶和 5 kg 浓缩营养液，600 秒后可采收 15 kg 皇家结晶。晶种不按批次消耗。",
                        "A Rainbow Core seeds the Royal Crystal Bed and stays in place. Each batch consumes {0} kg of Royal Gel and 5 kg of Concentrated Nutrient Solution to grow 15 kg of Royal Crystals in 600 s.",TrialBedRules.GelPerBatch(true));
                    return id==T.Royal?bed:bed+"\n"+ProcessNote(PulseReactorConfig.ID);
                case PulseReactorConfig.ID:
                    return Pick("脉冲反应釜用 10 kg 皇家凝胶、40 kg 植物精油和 1 节满-生物电池，30 秒制成 50 kg 皇家溶剂，返还 1 节空电池。",
                        "The Pulse Reactor combines 10 kg of Royal Gel, 40 kg of Plant Oil and one charged Bio Battery to produce 50 kg of Royal Solvent in 30 s and returns the empty cell.");
                case W.Settle:
                    return Pick("选择混合废液，装好滤网。150 kg 混合废液静置 300 秒，得到 125 kg 污染水和 25 kg 工业污泥，无需絮凝剂。",
                        "Select Mixed Effluent and install a Filter Mesh. After 300 s, 150 kg yields 125 kg of Polluted Water and 25 kg of Industrial Sludge. No Flocculant required.");
                case W.Distill:
                    return Pick("每 100 kg 精华萃取液产出 10 kg 同级原浆、45 kg 原萃取剂和 45 kg 萃余液。萃取剂从 2 号口回收，萃余液单独装瓶。\n• 氨水回收　每 100 kg 氨水分离出 20 kg 氨气和 80 kg 清水，均为 80 ℃。顶部中央接气管，右下排水，冷却回路保持接通。",
                        "Distilling 100 kg of extract yields 10 kg of matching slurry, 45 kg of the original solvent at outlet 2 and 45 kg of separately bottled Raffinate.\n• Recover 20 kg of Ammonia Gas and 80 kg of Water from 100 kg of solution at 80 °C. Connect the top center gas outlet, bottom right water outlet and coolant loop.");
                default:return null;
            }
        }

        internal static void AttachProcesses()
        {
            var index=ProcessIndex(ArticleKey,ActiveRecipes());
            var pages=CodexCache.entries;
            var titles=new[]{Pick("原料与耗材","Inputs and Supplies"),Pick("产物","Products"),
                Pick("生产建筑","Produced at"),Pick("使用地点","Used at")};
            foreach(string source in new[]{AlgaeReactorConfig.ID,FoamMatter.Foam,AmmoniaMatter.Urea,AdvancedFarmConfig.ID,AdvancedToolsConfig.ID,W.Reactor,AmmoniaMatter.Gas,AmmoniaMatter.Solution,VentMatter.Gas,
                    BionicParts.Titanium,Goods.Gel,T.Bed,T.Royal,"PuddingRoyalGel",PulseReactorConfig.ID,W.Settle,W.Distill}){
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
