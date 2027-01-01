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
        internal const string GasSynthesis = "PuddingGasSynthesis";

        [HarmonyPriority(Priority.Last)]
        static void Postfix(Techs __instance, List<List<global::Tuple<string,float>>> ___TECH_TIERS)
        {
            if (!DlcManager.IsExpansion1Active()) return;
            if (!WetChemSettings.Ready(WetChemSettings.Bench) ||
                !WetChemSettings.Ready(WetChemSettings.Tank) ||
                !WetChemSettings.Ready(WetChemSettings.Still)) return;
            // Techs.Load precedes building prefab creation. Use the same configuration gate as the building.
            Install(__instance, Db.Get().TechTreeTitles, ___TECH_TIERS, WetChemSettings.Ready(WetChemSettings.Reactor));
        }

        internal static void Install(Techs techs, TechTreeTitles titles, List<List<global::Tuple<string,float>>> tiers, bool includeReactor)
        {
            if (techs.TryGet(Basic) != null) return;
            // Keep the royal branch in its own space on the right.
            // Patch order must not move the chemistry row.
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
                Pick("将凝胶调制成营养液。","Process gel into nutrient solution."),
                WetIds.Mix, WetIds.Settle);
            var distill = Add(basic, 0f, "PuddingDistillation", Pick("蒸馏技术","Distillation"),
                Pick("浓缩营养液，提纯精华并回收溶剂。","Concentrate nutrients, refine essence and recover solvents."),
                WetIds.Distill);
            var extract = Add(distill, 0f, "PuddingSolventExtraction", Pick("溶剂萃取","Solvent Extraction"),
                Pick("用溶剂提取核心中的精华。","Extract essence from Slime Cores using solvents."),
                TrialFacilities.Extractor);
            var advanced = Add(extract, 0f, "PuddingAdvancedChemistry", Pick("高级化学","Advanced Chemistry"),
                Pick("调配肥料和助焊剂。\n培育史莱姆结晶。","Mix Fertilizer and Soldering Flux.\nGrow Slime Crystals."),
                AdvancedMix.Id, TrialFacilities.Bed);
            Add(advanced, 0f, "PuddingRoyalCrystallization", Pick("皇家结晶培育","Royal Crystallization"),
                Pick("培育皇家结晶。","Grow Royal Crystals."),
                TrialFacilities.Royal);

            // The native research screen draws the branch and derives its tier from Basic.
            // Reserve space for the selection frame and up to three building icons.
            float branchDrop = Mathf.Max(420f, anchor.height + 100f);
            Add(basic, branchDrop, Brewing, Pick("酿酒技术","Brewing"),
                Pick("酿造和陈化酒液。\n供复制人在吧台享用。","Ferment and age drinks.\nServe them at the Bar Counter."),
                KegConfig.ID, CaskConfig.ID, TavernConfig.ID);

            if (includeReactor)
                Add(advanced, branchDrop, GasSynthesis, Pick("气体合成","Gas Synthesis"),
                    Pick("培养藻类制氧或制氮，合成氨气、氨水和尿素，制作高级微肥。","Grow algae for oxygen or nitrogen. Produce ammonia gas, aqueous ammonia and urea for advanced micronutrients."),
                    WetIds.Reactor,AdvancedFarmConfig.ID,AlgaeReactorConfig.ID);
            Add(advanced, branchDrop*2f, BlastMenu.Tech, Pick("爆震发电","Blast Power"),
                Pick("投放 TNT，收集爆震能发电。\n解锁脉冲反应釜。","Launch TNT and collect blast energy.\nUnlock the Pulse Reactor."),
                TntDispenserConfig.ID, BlastGeneratorConfig.ID, PulseReactorConfig.ID);
        }
    }
}
