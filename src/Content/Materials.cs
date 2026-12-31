using System;
using System.Collections.Generic;
using ElementData;

namespace Pudding.Slimes
{
    internal static class Construction
    {
        internal const string HighStrengthAlloy="PuddingHighStrengthAlloy";
        internal static string AlloyTitle=>SlimeText.Pick("高强度合金","High-Strength Alloy");

        // Native tags belong to the loader. A derived element may still share the array.
        internal static void TagNativeAlloys(List<ElementEntry> entries)
        {
            foreach(var entry in entries)
            {
                if(entry.state!=Element.State.Solid || entry.elementId!="TempConductorSolid")continue;
                var tags=entry.tags??Array.Empty<string>();
                if(Array.Exists(tags,t=>string.Equals(t,HighStrengthAlloy,StringComparison.OrdinalIgnoreCase)))continue;
                Array.Resize(ref tags,tags.Length+1);
                tags[tags.Length-1]=HighStrengthAlloy;
                entry.tags=tags;
            }
        }

        internal static void Register(string id,string label,string description=null)
        {
            string key="STRINGS.MISC.TAGS."+id.ToUpperInvariant();
            Strings.Add(key,label);
            if(description!=null)Strings.Add(key+"_DESC",description);
            var tag=TagManager.Create(id,label);
            GameTags.MaterialBuildingElements.Add(tag);
            GameTags.AllCategories.Add(tag);
        }
    }
}
