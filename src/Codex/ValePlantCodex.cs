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
                    care+=SlimeText.Fmt("\n任何星球开局，第 {1} 周期起，打印舱补给中都有机会出现{0}。",
                              "\nOn any starting asteroid, the Printing Pod may offer {0} from cycle {1} onward.",seed,offer.Cycle);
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
                SlimeText.Fmt("泡泡莓植株把一串串{0}藏在宽大的叶片下。果子轻轻一捏就会破，收获时最好整串摘下。",
                    "Broad leaves shelter clusters of {0}. The berries burst at the slightest squeeze, so pick them by the stem.",berry),
                Pick("遮光与灌溉","Light and Irrigation"),
                SlimeText.Fmt("在完全黑暗中，每株人工种植的泡泡莓每周期消耗 {0} kg {1}，每 {3} 周期结 {2} 串果实。\n1～500 勒克斯时，生长速度减半，每周期消耗 {4} kg。超过 500 勒克斯会萎蔫。浓缩营养液不能直接灌溉。",
                    "In darkness, a farmed bush uses {0} kg of {1} per cycle and yields {2} cluster every {3} cycles.\nAt 1–500 lux, it grows at half speed and uses {4} kg per cycle. It wilts above 500 lux. Concentrated solution cannot be used directly.",V.NormalKg,feed,V.BerryYield,V.BerryCycles,V.ShadeKg)+SeedNote());

            Plant(V.Bell,Pick("装饰性植物","Decorative Plant"),
                Pick("垂露铃的花瓣向下弯曲，花尖总挂着一滴露水。史莱姆一靠近，低垂的花朵便会一齐张开。",
                     "A bead of dew hangs from the tip of each bell. The drooping flowers open together when a Slime draws near."),
                Pick("开花与装饰度","Bloom and Decor"),
                SlimeText.Fmt("在 {1} 格内放置雕刻完成的{0}，也能让健康的垂露铃开花。花朵合拢时提供 +{2} 装饰度，开放时提高到 +{4}，范围为 {3} 格。\n史莱姆离开且附近没有成品雕像时，花朵会在 {5} 秒后合拢。",
                    "A finished {0} within {1} tiles also triggers blooming. A healthy Dewbell provides +{2} Decor within {3} tiles, rising to +{4} in bloom.\nThe flowers close {5} seconds after the last Slime or finished sculpture leaves range.",Link(V.Statue),V.TriggerRadius,V.BellDecor,V.DecorRadius,V.BloomDecor,V.CloseDelaySeconds)+Pick("\n挖除可取回 1 粒垂露铃种子。","\nUproot the plant to recover one Dewbell Seed."));

            Plant(V.Root,Pick("野生采集植物","Forage Plant"),
                Pick("糯泥薯植株把养分储存在泥土下。地面上只露出一小簇叶子，顺着叶柄就能摸到饱满的块茎。",
                     "Sticky Tuber Plants store food underground. Follow the small tuft of leaves down to find a plump tuber."),
                Pick("采集与食用","Foraging"),
                SlimeText.Fmt("仅在野外生长。采集后可获得{0}，植株不会再次结果，也不留下可栽种的种子。每份提供 {1} 千卡，永不腐败。复制人和六种初始史莱姆都可以直接食用。",
                    "Grows only in the wild. The plant does not regrow or leave a plantable seed. Each {0} provides {1} kcal and never spoils. Duplicants and all six starter Slimes can eat it raw.",Link(V.Tuber),V.TuberKcal));

            Plant(P.PlantId,Pick("纺织植物","Fiber Plant"),
                SlimeText.Fmt("成熟的绒囊蒲把柔软的{0}裹在薄薄的果囊里。果囊一裂开，白绒便会蓬松起来。",
                    "A thin husk wraps the soft {0} of a Puffpod. When the pod splits, the tuft fluffs up.",Link(P.FiberId)),
                Pick("种植与采收","Cultivation and Harvest"),
                SlimeText.Fmt("留出 1×3 格空间。人工种植每周期需要 {0} kg {1}，每 4 周期可收获 40 kg 植物纤维。叶丛会留在原地继续生长。\n植物纤维可制作{2}，也能与柠檬皮、清水一起粉碎成{3}，再静置分离出{4}。",
                    "Allow 1×3 tiles. A farmed Puffpod uses {0} kg of {1} per cycle and yields 40 kg of Plant Fiber every 4 cycles. The leaves regrow after harvest.\nWeave Plant Fiber into a {2} or pulverize it with Lemon Peel and Water into {3}. Let the blend settle to obtain {4}.",P.SeaKg,Link(Chemistry.Seawater.Sea),Link(Chemistry.FiberFilter.Id),Link(Chemistry.PlantBlend.Id),Link(Chemistry.Solvents.PlantOil))+SeedNote());

#if PUDDING_LEMON_CULTIVATION
            Plant(L.Tree,Pick("果树","Fruit Tree"),
                SlimeText.Fmt("柠檬树的枝条各有自己的花期。同一棵树上，一根枝条可能刚刚开花，另一根已经结出了{0}。在厨房备料台剥皮可获得能直接食用的{1}。",
                    "Each branch flowers on its own schedule. One may be in bloom while its neighbor already bears a ripe {0}. Use a Kitchen Prep Table to make an edible {1}.",Link(L.Fruit),Link(FruitPrep.Peeled)),
                Pick("摘果与砍枝","Picking Fruit and Cutting Branches"),
                SlimeText.Fmt("主干占 1×2 格，树冠完全展开需要 3×3 格。主干成熟需要 {0} 周期（人工种植）或 30 周期（野生）。整棵树每周期合计消耗 {1} kg {2}和 {3} kg 硫。\n在温室内，可用农业站制作的微肥分别照料五根枝杈。「农民的呵护」只加速受照料的枝杈。初级营养液和硫由主干统一吸收。\n每根枝条通常每 {4} 周期结 1 颗柠檬。每枝采收时单独判定，基础概率 10% 额外掉落 1 粒柠檬籽，收割者的农业属性可提高概率。用挖掘命令砍下生长满 {5} 周期的枝条，可得到 {6} kg 木材。幼枝不出木材，砍枝会损失未摘的果实。",
                    "The trunk occupies 1×2 tiles. Reserve 3×3 for the full canopy. The trunk matures in {0} cycles when farmed or 30 cycles in the wild. The entire farmed tree uses {1} kg of {2} and {3} kg of Sulfur per cycle.\nIn a Greenhouse, each of the five branches can be tended with Micronutrient Fertilizer from a Farm Station. Farmer's Touch speeds up only the tended branch. The trunk supplies the whole tree with Basic Nutrient Solution and Sulfur.\nEach branch normally yields one lemon every {4} cycles. Harvesting each branch gives an independent 10% base chance of one extra Lemon Seed, increased by the harvester's Agriculture. Dig a branch at least {5} cycles old for {6} kg of Lumber. Younger branches yield no wood. Cutting loses any unpicked fruit.",L.TrunkTime/L.Cycle,L.NutrientKg,Link(V.Nutrient),L.SulfurKg,L.FruitTime/L.Cycle,L.WoodyTime/L.Cycle,L.WoodKg));
#endif
            Plant(Dewdrop.Palm,Pick("果树","Fruit Tree"),
                SlimeText.Fmt("硫磺海沙岸上的椰子树每串结 3 颗{0}。整颗椰子可播种，酿酒需先将椰肉榨成椰汁并加入蔗糖。在厨房备料台开壳后可获得能直接食用的{1}。",
                    "Coconut Palms grow on the shores of the Sulfur Sea and bear three {0} fruits per harvest. Brew Coconut Juice with Sucrose. Plant a whole fruit or open it at a Kitchen Prep Table for edible {1}.",Link(Goods.Coconut),Link(FruitPrep.Meat)),
                Pick("栽培、采果与伐木","Cultivation, Harvest and Lumber"),
                SlimeText.Fmt("树根只占 1 格，顶部两层需 3 格宽，总高 4 格。温度 20～40 °C，气压至少 150 g。每生长周期消耗 {0} kg 污染水和 {1} kg 沙子。\n人工种植第 10 周期主干成熟，第 16 周期首熟，此后每 6 周期采一串。野生主干需 40 周期，首次结果需 64 周期，此后每 24 周期一串。熟果 1 周期后自动掉落。挖除成熟树干可获得 300 kg 木材。",
                    "Reserve one root tile and three tiles across the upper two rows of the four-tile palm. Keep it at 20–40 °C with at least 150 g of gas. Supply {0} kg of Polluted Water and {1} kg of Sand per growing cycle.\nFarmed trunks mature in 10 cycles and first bear fruit at 16, then every 6 cycles. Wild trunks mature in 40 cycles and fruit at 64, then every 24 cycles. Ripe fruit falls after one cycle. Uproot a mature palm for 300 kg of Lumber.",CoconutTree.WaterKg,CoconutTree.SandKg));
            Plant(Dewdrop.Glowcap,edible,
                Pick("荧光菇生长在幽暗的洞窟里。成熟的菌伞透出柔光，成片的荧光菇能照亮脚下的岩石。",
                     "Glowcaps grow in dark caverns. Ripe caps cast a soft light across the rocks below."),
                Pick("采收与照明","Harvest and Light"),
                SlimeText.Fmt("每株人工种植的荧光菇每周期需要 4 kg 菌泥，每 7.5 周期长出 1 份{0}。采收会熄灭光源。若要持续照明，可让部分成熟植株保留菌伞。",
                    "Each farmed plant uses 4 kg of Slime per cycle and grows one {0} every 7.5 cycles. Leave some ripe caps unharvested to keep the cave lit.",Link(Goods.Cap))+SeedNote(true));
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
