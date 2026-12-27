using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.ValeChemBook;
using V=Pudding.Slimes.ValeRules;
using L=Pudding.Slimes.LemonRules;
using P=Pudding.Slimes.PuddingPuffpodConfig;

namespace Pudding.Slimes
{
    // Native plants generate the image, details, requirements, effects, recipes
    // and seed subentry. Supply only the introductory material normally in YAML.
    [HarmonyPatch(typeof(CodexEntryGenerator_Plants),nameof(CodexEntryGenerator_Plants.GenerateEntries))]
    internal static class ValePlantPages
    {
        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            var entries=__result;
            int count=0;
            void Plant(string id,string category,string intro,string heading,string care)
            {
                if(!entries.TryGetValue(id,out var page) && !entries.TryGetValue(CodexCache.FormatLinkID(id),out page))return;
                var rows=page.contentContainers;
                if(rows==null || page.disabled || page.subtitle==category)return;
                page.subtitle=category;
                var first=new List<ICodexWidget>{
                    new CodexText(STRINGS.UI.StripLinkFormatting(page.name),CodexTextStyle.Title),
                    new CodexText(category,CodexTextStyle.Subtitle),new CodexDividerLine(),new CodexText(intro)
                };
                rows.Insert(0,new ContentContainer(first,ContentContainer.ContentLayout.Vertical));
                var offer=SlimeSupplyPackages.SeedFor(id);
                if(offer!=null){
                    string seed=id==Dewdrop.Palm?Pick("可直接种植的整颗椰子","a whole Coconut for planting"):
                        id==Dewdrop.Glowcap?Pick("孢子","a spore"):Pick("种子","a seed");
                    care+=Pick($"\n任何星球开局，第 {offer.Cycle} 周期起，打印舱补给中都有机会出现{seed}。",
                        $"\nOn any starting asteroid, the Printing Pod may offer {seed} from cycle {offer.Cycle} onward.");
                }
                rows.Add(SlimeBook.Section(heading,care));
                count++;
            }

            string SeedNote(bool spore=false)=>Pick(
                spore?"\n每次采收有 10% 的基础概率额外获得 1 个孢子。":"\n每次采收有 10% 的基础概率额外获得 1 粒种子。",
                spore?"\nEach harvest has a 10% base chance to yield one extra spore.":"\nEach harvest has a 10% base chance to yield one extra seed.")
                +Pick("收割者的农业属性可提高概率。"," The harvester's Agriculture increases this chance.");
            var edible=Pick("可食用植物","Food Plant");
            var berry=Link(V.Fruit);
            var feed=Link(V.Nutrient);
            Plant(V.Berry,edible,
                Pick($"泡泡莓植株把一串串{berry}藏在宽大的叶片下。果子轻轻一捏就会破，收获时最好整串摘下。",
                     $"Broad leaves shelter clusters of {berry}. The berries burst at the slightest squeeze, so pick them by the stem."),
                Pick("遮光与灌溉","Light and Irrigation"),
                Pick($"在完全黑暗中，每株人工种植的泡泡莓每周期消耗 {V.NormalKg} kg {feed}，每 {V.BerryCycles} 周期结 {V.BerryYield} 串果实。\n1～500 勒克斯时，生长速度减半，每周期消耗 {V.ShadeKg} kg。超过 500 勒克斯会萎蔫。浓缩营养液不能直接灌溉。",
                     $"In darkness, a farmed bush uses {V.NormalKg} kg of {feed} per cycle and yields {V.BerryYield} cluster every {V.BerryCycles} cycles.\nAt 1–500 lux, it grows at half speed and uses {V.ShadeKg} kg per cycle. It wilts above 500 lux. Concentrated solution cannot be used directly.")+SeedNote());

            Plant(V.Bell,Pick("装饰性植物","Decorative Plant"),
                Pick("垂露铃的花瓣向下弯曲，花尖总挂着一滴露水。史莱姆一靠近，低垂的花朵便会一齐张开。",
                     "A bead of dew hangs from the tip of each bell. The drooping flowers open together when a Slime draws near."),
                Pick("开花与装饰度","Bloom and Decor"),
                Pick($"在 {V.TriggerRadius} 格内放置雕刻完成的{Link(V.Statue)}，也能让健康的垂露铃开花。花朵合拢时提供 +{V.BellDecor} 装饰度，开放时提高到 +{V.BloomDecor}，范围为 {V.DecorRadius} 格。\n史莱姆离开且附近没有成品雕像时，花朵会在 {V.CloseDelaySeconds} 秒后合拢。",
                     $"A finished {Link(V.Statue)} within {V.TriggerRadius} tiles also triggers blooming. A healthy Dewbell provides +{V.BellDecor} Decor within {V.DecorRadius} tiles, rising to +{V.BloomDecor} in bloom.\nThe flowers close {V.CloseDelaySeconds} seconds after the last Slime or finished sculpture leaves range.")+Pick("\n挖除可取回 1 粒垂露铃种子。","\nUproot the plant to recover one Dewbell Seed."));

            Plant(V.Root,Pick("野生采集植物","Forage Plant"),
                Pick("糯泥薯植株把养分储存在泥土下。地面上只露出一小簇叶子，顺着叶柄就能摸到饱满的块茎。",
                     "Sticky Tuber Plants store food underground. Follow the small tuft of leaves down to find a plump tuber."),
                Pick("采集与食用","Foraging"),
                Pick($"仅在野外生长。采集后可获得{Link(V.Tuber)}，植株不会再次结果，也不留下可栽种的种子。每份提供 {V.TuberKcal} 千卡，永不腐败。复制人和六种初始史莱姆都可以直接食用。",
                     $"Grows only in the wild. The plant does not regrow or leave a plantable seed. Each {Link(V.Tuber)} provides {V.TuberKcal} kcal and never spoils. Duplicants and all six starter Slimes can eat it raw."));

            Plant(P.PlantId,Pick("纺织植物","Fiber Plant"),
                Pick($"成熟的绒囊蒲把柔软的{Link(P.FiberId)}裹在薄薄的果囊里。果囊一裂开，白绒便会蓬松起来。",
                     $"A thin husk wraps the soft {Link(P.FiberId)} of a Puffpod. When the pod splits, the tuft fluffs up."),
                Pick("种植与采收","Cultivation and Harvest"),
                Pick($"留出 1×3 格空间。人工种植每周期需要 {P.SeaKg} kg {Link(Chemistry.Seawater.Sea)}，每 4 周期可收获 40 kg 植物纤维。叶丛会留在原地继续生长。\n植物纤维可制作{Link(Chemistry.FiberFilter.Id)}，也能与柠檬皮、清水一起粉碎成{Link(Chemistry.PlantBlend.Id)}，再静置分离出{Link(Chemistry.Solvents.PlantOil)}。",
                     $"Allow 1×3 tiles. A farmed Puffpod uses {P.SeaKg} kg of {Link(Chemistry.Seawater.Sea)} per cycle and yields 40 kg of Plant Fiber every 4 cycles. The leaves regrow after harvest.\nWeave Plant Fiber into a {Link(Chemistry.FiberFilter.Id)} or pulverize it with Lemon Peel and Water into {Link(Chemistry.PlantBlend.Id)}. Let the blend settle to obtain {Link(Chemistry.Solvents.PlantOil)}.")+SeedNote());

#if PUDDING_LEMON_CULTIVATION
            Plant(L.Tree,Pick("果树","Fruit Tree"),
                Pick($"柠檬树的枝条各有自己的花期。同一棵树上，一根枝条可能刚刚开花，另一根已经结出了{Link(L.Fruit)}。在厨房备料台剥皮可获得能直接食用的{Link(FruitPrep.Peeled)}。",
                     $"Each branch flowers on its own schedule. One may be in bloom while its neighbor already bears a ripe {Link(L.Fruit)}. Use a Kitchen Prep Table to make an edible {Link(FruitPrep.Peeled)}."),
                Pick("摘果与砍枝","Picking Fruit and Cutting Branches"),
                Pick($"主干占 1×2 格，树冠完全展开需要 3×3 格。主干成熟需要 {L.TrunkTime/L.Cycle} 周期（人工种植）或 30 周期（野生）。整棵树每周期合计消耗 {L.NutrientKg} kg {Link(V.Nutrient)}和 {L.SulfurKg} kg 硫。\n在温室内，可用农业站制作的微肥分别照料五根枝杈。「农民的呵护」只加速受照料的枝杈。初级营养液和硫由主干统一吸收。\n每根枝条通常每 {L.FruitTime/L.Cycle} 周期结 1 颗柠檬。每枝采收时单独判定，基础概率 10% 额外掉落 1 粒柠檬籽，收割者的农业属性可提高概率。用挖掘命令砍下生长满 {L.WoodyTime/L.Cycle} 周期的枝条，可得到 {L.WoodKg} kg 木材。幼枝不出木材，砍枝会损失未摘的果实。",
                     $"The trunk occupies 1×2 tiles. Reserve 3×3 for the full canopy. The trunk matures in {L.TrunkTime/L.Cycle} cycles when farmed or 30 cycles in the wild. The entire farmed tree uses {L.NutrientKg} kg of {Link(V.Nutrient)} and {L.SulfurKg} kg of Sulfur per cycle.\nIn a Greenhouse, each of the five branches can be tended with Micronutrient Fertilizer from a Farm Station. Farmer's Touch speeds up only the tended branch. The trunk supplies the whole tree with Basic Nutrient Solution and Sulfur.\nEach branch normally yields one lemon every {L.FruitTime/L.Cycle} cycles. Harvesting each branch gives an independent 10% base chance of one extra Lemon Seed, increased by the harvester's Agriculture. Dig a branch at least {L.WoodyTime/L.Cycle} cycles old for {L.WoodKg} kg of Lumber. Younger branches yield no wood. Cutting loses any unpicked fruit."));
#endif
            Plant(Dewdrop.Palm,Pick("果树","Fruit Tree"),
                Pick($"硫磺海沙岸上的椰子树每串结 3 颗{Link(Goods.Coconut)}。整颗椰子可播种，酿酒需先将椰肉榨成椰汁并加入蔗糖。在厨房备料台开壳后可获得能直接食用的{Link(FruitPrep.Meat)}。",
                     $"Coconut Palms grow on the shores of the Sulfur Sea and bear three {Link(Goods.Coconut)} fruits per harvest. Brew Coconut Juice with Sucrose. Plant a whole fruit or open it at a Kitchen Prep Table for edible {Link(FruitPrep.Meat)}."),
                Pick("栽培、采果与伐木","Cultivation, Harvest and Lumber"),
                Pick($"树根只占 1 格，顶部两层需 3 格宽，总高 4 格。温度 20～40 °C，气压至少 150 g。每生长周期消耗 {CoconutTree.WaterKg} kg 污染水和 {CoconutTree.SandKg} kg 沙子。\n人工种植第 10 周期主干成熟，第 16 周期首熟，此后每 6 周期采一串。野生主干需 40 周期，首次结果需 64 周期，此后每 24 周期一串。熟果 1 周期后自动掉落。挖除成熟树干可获得 300 kg 木材。",
                     $"Reserve one root tile and three tiles across the upper two rows of the four-tile palm. Keep it at 20–40 °C with at least 150 g of gas. Supply {CoconutTree.WaterKg} kg of Polluted Water and {CoconutTree.SandKg} kg of Sand per growing cycle.\nFarmed trunks mature in 10 cycles and first bear fruit at 16, then every 6 cycles. Wild trunks mature in 40 cycles and fruit at 64, then every 24 cycles. Ripe fruit falls after one cycle. Uproot a mature palm for 300 kg of Lumber."));
            Plant(Dewdrop.Glowcap,edible,
                Pick("荧光菇生长在幽暗的洞窟里。成熟的菌伞透出柔光，成片的荧光菇能照亮脚下的岩石。",
                     "Glowcaps grow in dark caverns. Ripe caps cast a soft light across the rocks below."),
                Pick("采收与照明","Harvest and Light"),
                Pick($"每株人工种植的荧光菇每周期需要 4 kg 菌泥，每 7.5 周期长出 1 份{Link(Goods.Cap)}。采收会熄灭光源。若要持续照明，可让部分成熟植株保留菌伞。",
                     $"Each farmed plant uses 4 kg of Slime per cycle and grows one {Link(Goods.Cap)} every 7.5 cycles. Leave some ripe caps unharvested to keep the cave lit.")+SeedNote(true));
            Debug.Log("[PuddingSlimes] Plant introductions "+count);
        }
    }

    // DigOnly describes how the seed is returned. It does not make the farmable
    // tree forage-only. Adjust the codex index without changing gameplay tags.
    [HarmonyPatch(typeof(CodexEntryGenerator_Plants),"GenerateEntryForPlantCategory")]
    internal static class ValeTreeIndex
    {
        static void Prefix(string __0,Dictionary<string,List<GameObject>> __3)
        {
            if((__0!="WOOD" && __0!="FORAGE_ONLY") || !__3.TryGetValue(__0,out var group) ||
                !__3.TryGetValue("FARMABLE",out var farmable))return;
            var tree=farmable.Find(go=>go!=null && go.PrefabID()==(Tag)L.Tree);
            if(tree==null)return;
            if(__0=="FORAGE_ONLY")group.Remove(tree);
            else if(!group.Contains(tree))group.Add(tree);
        }
    }
}
