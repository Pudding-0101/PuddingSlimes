using System.Collections.Generic;
using System.Linq;
using Database;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Register after the native layout is known, before TechItems links building
    // buttons to their owning tech. The research screen draws the links itself.
    [HarmonyPatch(typeof(Techs), nameof(Techs.Load))]
    internal static class ChemistryResearch
    {
        internal const string Category = "_PuddingChemistry";
        internal const string Basic = "PuddingBasicChemistry";
        internal const string Brewing = "PuddingBrewing";

        [HarmonyPriority(Priority.Last)]
        static void Postfix(Techs __instance, List<List<global::Tuple<string,float>>> ___TECH_TIERS)
        {
            if (!DlcManager.IsExpansion1Active()) return;
            if (!WetChemSettings.Ready(WetChemSettings.Bench) ||
                !WetChemSettings.Ready(WetChemSettings.Tank) ||
                !WetChemSettings.Ready(WetChemSettings.Still)) return;
            Install(__instance, Db.Get().TechTreeTitles, ___TECH_TIERS);
        }

        internal static void Install(Techs techs, TechTreeTitles titles, List<List<global::Tuple<string,float>>> tiers)
        {
            if (techs.TryGet(Basic) != null) return;
            // Leave the hidden royal extension in its own space on the right.
            // Neither its visibility nor the order of the two patches moves this row.
            var layout = techs.resources.Where(t => t.FoundNode && !RoyalKnowledge.Ids.Contains(t.Id)).ToList();
            if (layout.Count == 0 || titles.resources.Count == 0 || tiers.Count <= 5)
            {
                Debug.LogWarning("[PuddingSlimes] No compatible research layout for chemistry");
                return;
            }
            var anchor = layout.Find(t => t.Id == "FarmingTech") ?? layout.OrderBy(t => t.center.x).First();
            var next = layout.Find(t => t.Id == "AdvancedResearch");
            float step = next != null && next.center.x > anchor.center.x + anchor.width
                ? next.center.x - anchor.center.x : anchor.width + 100f;
            float y = layout.Min(t => t.center.y) - anchor.height - 180f;
            var title = titles.resources.OrderBy(t => t.center.y).First();
            var categoryName = Pick("化学","Chemistry");
            Strings.Add("STRINGS.RESEARCH.TREES.TITLE" + Category.ToUpperInvariant(), categoryName);
            new TechTreeTitle(Category, titles, categoryName, Node(title.center.x, title.width, title.height));

            ResourceTreeNode Node(float x,float width,float height,float drop=0f) => new ResourceTreeNode {
                width=width, height=height, nodeX=x-width/2f, nodeY=y-drop+height/2f
            };

            // Explicit parents keep the brewing offshoot out of the crystal prerequisites.
            Tech Add(Tech parent, float drop, string id, string name, string description, params string[] unlocks)
            {
                string key = "STRINGS.RESEARCH.TECHS." + id.ToUpperInvariant();
                Strings.Add(key + ".NAME", name);
                Strings.Add(key + ".DESC", description);
                var tech = new Tech(id, new List<string>(unlocks), techs);
                if (parent != null)
                {
                    parent.unlockedTech.Add(tech);
                    tech.requiredTech.Add(parent);
                }
                tech.tier = Techs.GetTier(tech);
                foreach (var cost in tiers[tech.tier])
                    if (cost.second > 0) tech.costsByResearchTypeID.Add(cost.first, cost.second);
                float x = anchor.center.x + (tech.tier - 1) * step;
                tech.SetNode(Node(x, anchor.width, anchor.height, drop), Category);
                tech.AddSearchTerms(categoryName);
                return tech;
            }

            var basic = Add(null, 0f, Basic, Pick("基础化学","Basic Chemistry"),
                Pick("在基础化学调配台调制稀释凝胶液，再用沉降桶分离出初级营养液和底泥。",
                     "Mix diluted gel at the Basic Chemical Station, then separate it into nutrient solution and sediment in the Settling Tank."),
                WetIds.Mix, WetIds.Settle);
            var distill = Add(basic, 0f, "PuddingDistillation", Pick("蒸馏技术","Distillation"),
                Pick("用蒸馏器浓缩营养液或提纯精华萃取液。通入冷却液，冷凝并回收溶剂。",
                     "Use the Distiller to concentrate nutrient solution or refine essence extract. Coolant condenses the solvent for recovery."),
                WetIds.Distill);
            var extract = Add(distill, 0f, "PuddingSolventExtraction", Pick("溶剂萃取","Solvent Extraction"),
                Pick("精华萃取器用乙醇、植物精油或皇家溶剂从核心溶液中提取精华。没有结晶也能萃取。",
                     "Extract essence from core solutions with ethanol, plant oil or royal solvent. The Essence Extractor can run without a crystal catalyst."),
                TrialFacilities.Extractor);
            var advanced = Add(extract, 0f, "PuddingAdvancedChemistry", Pick("高级化学","Advanced Chemistry"),
                Pick("高级化学调配台可制作肥料和助焊剂，支持管道和运输轨道进料。普通晶床使用史莱姆凝胶和浓缩营养液培育史莱姆结晶。",
                     "The Advanced Chemical Station makes Fertilizer and Soldering Flux and accepts pipe and conveyor rail deliveries. Grow Slime Crystals in the Crystal Bed with Slime Gel and concentrated nutrient solution."),
                AdvancedMix.Id, TrialFacilities.Bed);
            Add(advanced, 0f, "PuddingRoyalCrystallization", Pick("皇家结晶培育","Royal Crystallization"),
                Pick("用彩虹核心作为晶种，在皇家晶床中供给皇家凝胶和浓缩营养液，培育皇家结晶。",
                     "Seed a Royal Crystal Bed with a Rainbow Core. Supply Royal Gel and concentrated nutrient solution to grow Royal Crystals."),
                TrialFacilities.Royal);

            // The native research screen draws the branch and derives its tier from Basic.
            // Reserve space for the selection frame and up to three building icons.
            Add(basic, Mathf.Max(420f, anchor.height + 100f), Brewing, Pick("酿酒技术","Brewing"),
                Pick("在酿酒桶中加入活性酵母发酵。瓶装酒可送到吧台，供最多三名复制人同时饮用。储酒桶封桶后开始陈化，满 50 周期成为珍品窖藏。",
                     "Ferment ingredients with Active Yeast in a Fermentation Keg. Deliver bottled wine to a Bar Counter for up to three Duplicants. Wine becomes Cellar Reserve after 50 cycles in a sealed Wine Cask."),
                KegConfig.ID, CaskConfig.ID, TavernConfig.ID);
        }
    }
}
