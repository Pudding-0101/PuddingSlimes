using System;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Secondary liquid tag like CombustibleLiquid. Never change the material category.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.PopulateCategoryEntries),
        new[]{typeof(Dictionary<string,CodexEntry>)})]
    internal static class SolventCategory
    {
        // Retain the saved filter key and codex links; only the displayed category changes.
        internal const string Id="PuddingExtractionSolvent";
        const string Page="PUDDINGEXTRACTIONSOLVENT";
        const string Key="STRINGS.MISC.TAGS."+Page;
        internal static string Title=>Pick("化学溶剂","Chemical Solvent");
        static string Description=>Pick(
            "清水和乙醇可用于调配不同的营养液。清水也可溶解核心粉末，不能用于萃取。乙醇、植物精油和皇家溶剂的基础萃取率分别为 30%、55% 和 80%。选定配方后只接收对应溶剂。",
            "Water and Ethanol can prepare different nutrient solutions. Water also dissolves Core Powder but cannot extract essence. Ethanol, Plant Oil and Royal Solvent have base extraction rates of 30%, 55% and 80%, respectively. Each recipe accepts only the selected solvent.");
        static string Link=>STRINGS.UI.FormatAsLink(Title,Page);

        internal static void Register()
        {
            Strings.Add(Key,Link);
            Strings.Add(Key+"_DESC",Description);
            TagManager.Create(Id,Link);
        }

        internal static void Apply(List<ElementEntry> entries)
        {
            foreach(var e in entries)
            {
                if(e.state!=Element.State.Liquid || (e.elementId!="Water" && Solvents.BaseRate(e.elementId)<=0d))continue;
                var tags=e.tags??Array.Empty<string>();
                if(Array.Exists(tags,t=>string.Equals(t,Id,StringComparison.OrdinalIgnoreCase)))continue;
                // Ethanol keeps its native fuel tag. Never mutate a shared template array.
                var copy=new string[tags.Length+1];
                Array.Copy(tags,copy,tags.Length);
                copy[tags.Length]=Id;
                e.tags=copy;
            }
        }

        static void Prefix(Dictionary<string,CodexEntry> __0)
        {
            string parent=CodexEntryGenerator_Elements.ELEMENT_TYPES;
            if(!__0.TryGetValue(parent,out var node) || !(node is CategoryEntry group) ||
                CodexCache.entries.ContainsKey(Page))return;
            Sprite sprite=null;
            if(Assets.TryGetAnim("pudding_extraction_solvent_kanim",out var art) && art!=null)
                sprite=Def.GetUISpriteFromMultiObjectAnim(art,"ui",true);
            var rows=new List<ContentContainer>();
            CodexEntryGenerator.GenerateTitleContainers(Title,rows);
            if(sprite!=null)CodexEntryGenerator.GenerateImageContainers(
                new[]{new Tuple<Sprite,Color>(sprite,Color.white)},rows,ContentContainer.ContentLayout.Horizontal);
            rows.Add(new ContentContainer(new List<ICodexWidget>{
                new CodexText(Description),new CodexElementCategoryList{categoryTag=TagManager.Create(Id)}
            },ContentContainer.ContentLayout.Vertical));
            var page=new CodexEntry(parent,rows,Title){parentId=parent,icon=sprite,iconColor=Color.white};
            CodexCache.AddEntry(Page,page);
            // AddEntry already appends to a cached parent. A generator may also
            // supply a category that has not yet been published to the cache.
            if(!group.entriesInCategory.Contains(page))group.entriesInCategory.Add(page);
            foreach(string id in new[]{"Water",Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal})
            {
                string key=CodexCache.FormatLinkID(WetIds.HashOf(id).ToString());
                if(CodexCache.entries.TryGetValue(key,out var entry))
                    entry.contentContainers.Add(new ContentContainer(new List<ICodexWidget>{
                        new CodexText(Pick("元素类型　","Element Type  ")+Link)
                    },ContentContainer.ContentLayout.Vertical));
            }
        }
    }
}
