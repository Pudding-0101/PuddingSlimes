using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Element pages are normally indexed by SimHash. A dropped ore, bottle or
    // canister instead has the element tag as its prefab ID. Never inspect storage
    // or PrimaryElement here: a building's material is not its book destination.
    [HarmonyPatch(typeof(CodexCache),nameof(CodexCache.CodexCacheInit))]
    internal static class SlimeElementLinks
    {
        static readonly Dictionary<string,string> keys=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

        static void Postfix()
        {
            Index(ElementLoader.elements);
            // Phase diagrams use the localized tag name for unlinked elements.
            foreach(string id in new[]{FoamMatter.Foam,AmmoniaMatter.Gas,AmmoniaMatter.Liquid,AmmoniaMatter.Solid,AmmoniaMatter.Solution,AmmoniaMatter.Frozen,AmmoniaMatter.Mixed,AmmoniaMatter.Urea}){
                var matter=ElementLoader.FindElementByName(id);
                if(matter!=null && Resolve(id,out var phase))ValeChemBook.Alias(id,matter.name,phase);
            }
            // ComplexRecipe buttons may send the charged cell's localized name.
            var charged=Assets.TryGetPrefab(Chemistry.PulseOrder.FullCell);
            if(charged!=null && Resolve(Chemistry.PulseOrder.FullCell,out var key))
                ValeChemBook.Alias(Chemistry.PulseOrder.FullCell,charged.GetProperName(),key);
            ValeChemBook.AttachProcesses();
        }

        internal static void Index(IEnumerable<Element> elements)
        {
            keys.Clear();
            if(elements==null || CodexCache.entries==null)return;
            void Reuse(string source,string destination)
            {
                string key=CodexCache.FormatLinkID(destination);
                if(Available(key) && !CodexCache.entries.ContainsKey(CodexCache.FormatLinkID(source)))
                    keys[source]=key;
            }
            // Both batteries have independent pages, including for recipe and selection links.
            foreach(string id in new[]{FossilLockerConfig.Battery,Chemistry.PulseOrder.FullCell}){
                string own=CodexCache.FormatLinkID(id);
                if(Available(own))keys[id]=own;
            }
            Reuse(LegacyBionicChargerConfig.ID,BionicChargerConfig.ID);
            Reuse(RocketSpecs.CeramicOxygen.Id,RocketSpecs.SolidOxygen.Id);
            for(int i=0;i<BionicParts.LegacyModules;i++)Reuse(BionicParts.Module(i),BionicParts.Chip);
            foreach(bool royal in new[]{false,true})
                for(int raw=1;raw<=6;raw++)
                    Reuse(Chemistry.Extraction.Prefab(royal,raw),Chemistry.Extraction.Crystal(royal,Chemistry.Extraction.Compact(raw)));
            foreach(var element in elements)
            {
                if(element==null || element.disabled)continue;
                string id=element.tag.Name;
                if(id?.StartsWith("Pudding",StringComparison.Ordinal)!=true)continue;
                string key=SlimeElementGuide.TargetKey(element);
                // Hidden solvent variants share a tier page. Internal powder
                // markers use the existing product aliases when available.
                string hash=element.id.ToString();
                if(!Available(key) && !ValeChemBook.Resolve(hash,out key))continue;
                keys[id]=keys[hash]=key;
            }
        }

        static bool Available(string key)=>CodexCache.entries!=null &&
            CodexCache.entries.TryGetValue(key,out var page) && page!=null && !page.disabled;

        internal static bool Resolve(string id,out string key)
        {
            key=null;
            return !string.IsNullOrEmpty(id) && keys.TryGetValue(id,out key) && Available(key);
        }
    }

    // Both the button's enabled state and its click handler call this method.
    [HarmonyPatch(typeof(DetailsScreen),"CodexEntryButton_GetCodexId")]
    internal static class SlimeSelectionLink
    {
        static void Postfix(DetailsScreen __instance,ref string __result)
        {
            if(!string.IsNullOrEmpty(__result) || __instance.target==null)return;
            var target=__instance.target;
            var cell=target.GetComponent<ICellSelectionProxy>();
            string id=cell?.Element?.tag.Name ?? target.GetComponent<KPrefabID>()?.PrefabTag.Name;
            if(SlimeElementLinks.Resolve(id,out var key))__result=key;
        }
    }
}

