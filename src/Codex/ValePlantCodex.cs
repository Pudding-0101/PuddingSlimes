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
    [HarmonyPatchCategory(Entry.AfterLocalization)]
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
                    care+=SlimeText.Fmt("\n• 打印舱　所有开局从第 {1} 周期起都有机会获得{0}。",
                              "\n• Printing Pod　Any start can offer {0} from cycle {1}.",seed,offer.Cycle);
                }
                rows.Add(SlimeBook.Section(heading,care));
                count++;
            }

            string SeedNote(bool spore=false)=>Pick(
                spore?"\n• 采收　基础概率 10% 额外获得 1 个孢子。":"\n• 采收　基础概率 10% 额外获得 1 粒种子。",
                spore?"\n• Harvest　10% base chance of 1 extra spore.":"\n• Harvest　10% base chance of 1 extra seed.")
                +Pick("收割者的农业属性可提高概率。"," The harvester's Agriculture increases this chance.");
            var edible=Pick("可食用植物","Food Plant");
            var berry=Link(V.Fruit);
            var feed=Link(V.Nutrient);
            Plant(V.Berry,edible,
                SlimeText.Fmt("宽叶下的{0}一捏就破，采收时最好整串摘下。",
                    "Clusters of {0} hide beneath broad leaves. Pick them by the stem to avoid bruising the fruit.",berry),
                Pick("遮光与灌溉","Light and Irrigation"),
                SlimeText.Fmt("• 全暗　每株每周期用 {0} kg {1}，每 {3} 周期结 {2} 串果实。\n• 1～500 勒克斯　生长减半，每周期用 {4} kg。\n• 超过 500 勒克斯会萎蔫。浓缩营养液不能直接灌溉。",
                    "• Darkness　Each farmed bush uses {0} kg of {1} per cycle and yields {2} cluster every {3} cycles.\n• 1–500 lux　Half growth speed, {4} kg per cycle.\n• Above 500 lux the plant wilts. Do not irrigate with concentrate.",V.NormalKg,feed,V.BerryYield,V.BerryCycles,V.ShadeKg)+SeedNote());

            Plant(V.Bell,Pick("装饰性植物","Decorative Plant"),
                Pick("花尖常挂着一滴露水。史莱姆靠近时，垂下的花朵一齐绽放。",
                     "Dew clings to each bell. The flowers open together as a Slime approaches."),
                Pick("开花与装饰度","Bloom and Decor"),
                SlimeText.Fmt("• 开花　健康植株附近 {1} 格内有史莱姆或雕好的{0}。\n• 装饰度　范围 {3} 格，闭合时 +{2}，盛开时 +{4}。\n• 合拢　史莱姆和成品雕像都离开范围 {5} 秒后。",
                    "• A healthy plant blooms within {1} tiles of a Slime or finished {0}.\n• Decor within {3} tiles　+{2} when closed, +{4} in bloom.\n• Flowers close {5} s after the last Slime or sculpture leaves range.",Link(V.Statue),V.TriggerRadius,V.BellDecor,V.DecorRadius,V.BloomDecor,V.CloseDelaySeconds)+Pick("\n• 挖除可取回 1 粒垂露铃种子。","\n• Uproot to recover 1 Dewbell Seed."));

            Plant(V.Root,Pick("野生采集植物","Forage Plant"),
                Pick("地面只露出一簇叶子。顺着叶柄往下挖，就能找到饱满的块茎。",
                     "Follow the small tuft of leaves down to the plump tuber below."),
                Pick("采集与食用","Foraging"),
                SlimeText.Fmt("• 仅野生　采集{0}后不再结果，也不留种。\n• 食用　每份 {1} 千卡，永不腐败。复制人和六种初阶史莱姆都可生吃。",
                    "• Wild only　Harvest {0} once. It neither regrows nor leaves a seed.\n• Each serving provides {1} kcal and never spoils. Duplicants and all six basic Slimes can eat it raw.",Link(V.Tuber),V.TuberKcal));

            Plant(P.PlantId,Pick("纺织植物","Fiber Plant"),
                SlimeText.Fmt("绒囊蒲成熟时，薄薄的果囊裂开，露出蓬松的{0}。",
                    "Thin pods split at maturity, releasing tufts of {0}.",Link(P.FiberId)),
                Pick("种植与采收","Cultivation and Harvest"),
                SlimeText.Fmt("• 栽培　留出 1×3 格，每周期用 {0} kg {1}。\n• 采收　每 4 周期获得 40 kg 植物纤维，叶丛继续生长。\n• 编织　植物纤维可制成{2}。\n• 制油　与柠檬皮、清水一起粉碎成{3}，静置分离出{4}。",
                    "• Allow 1×3 tiles and supply {0} kg of {1} per cycle.\n• Harvest 40 kg of Plant Fiber every 4 cycles. Leaves keep growing.\n• Weave the fiber into a {2}.\n• Pulverize it with Lemon Peel and Water to make {3}. Settle the blend for {4}.",P.SeaKg,Link(Chemistry.Seawater.Sea),Link(Chemistry.FiberFilter.Id),Link(Chemistry.PlantBlend.Id),Link(Chemistry.Solvents.PlantOil))+SeedNote());

#if PUDDING_LEMON_CULTIVATION
            Plant(L.Tree,Pick("果树","Fruit Tree"),
                SlimeText.Fmt("枝条各有花期，一枝开花时，另一枝可能已结出{0}。在厨房备料台剥皮可得能直接食用的{1}。",
                    "One branch may bloom while another bears a ripe {0}. A Kitchen Prep Table yields an edible {1}.",Link(L.Fruit),Link(FruitPrep.Peeled)),
                Pick("摘果与砍枝","Picking Fruit and Cutting Branches"),
                SlimeText.Fmt("• 空间　主干 1×2 格，树冠展开需 3×3 格。\n• 成熟　主干人工栽培需 {0} 周期，野生需 30 周期。\n• 供养　主干每周期为整树吸收 {1} kg {2}和 {3} kg 硫。\n• 照料　在温室用农业站的微肥分别照料五根枝杈。\n• 「农民的呵护」只加速受照料的枝杈。\n• 采果　每枝通常每 {4} 周期结 1 颗柠檬。\n• 留种　每枝独立判定，基础概率 10% 额外获得 1 粒柠檬籽。收割者的农业属性可提高概率。\n• 砍枝　挖掘长满 {5} 周期的枝条可得 {6} kg 木材。幼枝无木材，未摘的果实会损失。",
                    "• Space　1×2 tiles for the trunk, 3×3 for the canopy.\n• Maturity　The trunk takes {0} cycles when farmed or 30 in the wild.\n• The trunk feeds the whole tree with {1} kg of {2} and {3} kg of Sulfur per cycle.\n• Tend the five branches separately in a Greenhouse with Micronutrient Fertilizer from a Farm Station.\n• Farmer’s Touch speeds up only the tended branch.\n• Each branch normally yields 1 lemon every {4} cycles.\n• Each harvest has an independent 10% base chance of 1 extra Lemon Seed. Agriculture improves the odds.\n• Dig branches aged {5}+ cycles for {6} kg of Lumber. Younger ones yield none. Unpicked fruit is lost.",L.TrunkTime/L.Cycle,L.NutrientKg,Link(V.Nutrient),L.SulfurKg,L.FruitTime/L.Cycle,L.WoodyTime/L.Cycle,L.WoodKg));
#endif
            Plant(Dewdrop.Palm,Pick("果树","Fruit Tree"),
                SlimeText.Fmt("硫磺海沙岸的椰子树每串结 3 颗{0}。整颗能播种。在厨房备料台开壳可得能直接食用的{1}，榨汁加蔗糖可酿酒。",
                    "Sulfur Sea palms bear 3 {0} fruits per cluster. Plant one whole or crack it at a Kitchen Prep Table for edible {1}. Brew the juice with Sucrose.",Link(Goods.Coconut),Link(FruitPrep.Meat)),
                Pick("栽培、采果与伐木","Cultivation, Harvest and Lumber"),
                SlimeText.Fmt("• 空间　高 4 格，树根占 1 格，顶部两层各宽 3 格。\n• 环境　20～40 ℃，气压至少 150 g。\n• 供养　每生长周期用 {0} kg 污染水和 {1} kg 沙子。\n• 人工栽培　主干第 10 周期成熟，第 16 周期首次结果，之后每 6 周期一串。\n• 野生　主干第 40 周期成熟，第 64 周期首次结果，之后每 24 周期一串。\n• 采收　熟果 1 周期后掉落。挖除成熟树干可得 300 kg 木材。",
                    "• Space　4 tiles tall, 1 tile at the root and 3 across the top two rows.\n• Climate　20–40 °C and at least 150 g of gas per tile.\n• Supply {0} kg of Polluted Water and {1} kg of Sand per growing cycle.\n• Farmed　Mature trunk at cycle 10, first fruit at 16, then a cluster every 6 cycles.\n• Wild　Mature trunk at cycle 40, first fruit at 64, then a cluster every 24 cycles.\n• Ripe fruit falls after 1 cycle. Uproot a mature palm for 300 kg of Lumber.",CoconutTree.WaterKg,CoconutTree.SandKg));
            Plant(Dewdrop.Glowcap,edible,
                Pick("成熟的荧光菇成片发光，照亮洞窟里的岩石。",
                     "Patches of ripe Glowcaps light the cave floor."),
                Pick("采收与照明","Harvest and Light"),
                SlimeText.Fmt("• 施肥　人工种植每株每周期用 4 kg 菌泥。\n• 采收　每 7.5 周期长出 1 份{0}。\n• 照明　采收后熄灭。保留部分成熟菌伞即可持续照明。",
                    "• Supply 4 kg of Slime per farmed plant per cycle.\n• Harvest 1 {0} every 7.5 cycles.\n• Harvesting extinguishes the light. Leave some ripe caps intact for continuous lighting.",Link(Goods.Cap))+SeedNote(true));
            Debug.Log("[PuddingSlimes] Plant introductions "+count);
        }
    }

    // DigOnly describes how the seed is returned. It does not make the farmable
    // tree forage-only. Adjust the codex index without changing gameplay tags.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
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
