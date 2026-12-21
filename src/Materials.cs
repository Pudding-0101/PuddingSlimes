using UnityEngine;

namespace Pudding.Slimes
{
    internal static class Construction
    {
        internal static void Register(string id,string label)
        {
            Strings.Add("STRINGS.MISC.TAGS."+id.ToUpperInvariant(),label);
            var tag=TagManager.Create(id,label);
            GameTags.MaterialBuildingElements.Add(tag);
            GameTags.AllCategories.Add(tag);
        }
    }
}
