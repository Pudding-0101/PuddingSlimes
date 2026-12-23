using HarmonyLib;
using UnityEngine;
using Conversion=CodexEntryGenerator_Elements.ConversionEntry;
using Map=CodexEntryGenerator_Elements.CodexElementMap;

namespace Pudding.Slimes
{
    // ONI registers both the trunk's growth clock as an ordinary crop and
    // the branch grower's real yield. Keep the trunk entry already shared by
    // the soil and water pages, but give it the native branch range formatter.
    [HarmonyPatch(typeof(CodexEntryGenerator_Elements),"CheckPrefab")]
    internal static class LemonCodex
    {
        static void Postfix(GameObject prefab,Map usedMap,Map madeMap)
        {
            if(prefab!=null && prefab.PrefabID()==(Tag)LemonRules.Tree)
                Merge(usedMap,madeMap,prefab);
        }

        internal static void Merge(Map used,Map made,GameObject tree)
        {
            if(!used.map.TryGetValue(LemonRules.Tree,out var entries) ||
               !made.map.TryGetValue(LemonRules.Fruit,out var sources))return;
            Conversion trunk=null,canopy=null;
            foreach(var entry in entries){
                if(!ReferenceEquals(entry.prefab,tree) || entry.outSet.Count!=1 || !sources.Contains(entry))continue;
                foreach(var item in entry.outSet){
                    if(item.tag!=(Tag)LemonRules.Fruit)continue;
                    if(item.customFormating==null)trunk=entry;
                    else canopy=entry;
                }
            }
            if(trunk==null || canopy==null)return;
            trunk.outSet=canopy.outSet;
            entries.Remove(canopy);
            sources.Remove(canopy);
        }
    }
}
