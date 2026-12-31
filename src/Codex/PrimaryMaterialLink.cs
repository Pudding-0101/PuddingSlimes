using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(AdditionalDetailsPanel),"RefreshDetailsPanel")]
    internal static class PrimaryMaterialLink
    {
        // All building types share this row. Leave the tooltip and the cached Element.name alone.
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var body=new List<CodeInstruction>(instructions);
            var name=AccessTools.PropertyGetter(typeof(Element),nameof(Element.name));
            var label=AccessTools.Field(typeof(STRINGS.UI.ELEMENTAL.PRIMARYELEMENT),"NAME");
            var tooltip=AccessTools.Field(typeof(STRINGS.UI.ELEMENTAL.PRIMARYELEMENT),"TOOLTIP");
            int start=body.FindIndex(i=>i.LoadsField(label));
            if(start>=0)
            {
                for(int i=start+1;i<body.Count && !body[i].LoadsField(tooltip);i++)
                {
                    if(!body[i].Calls(name))continue;
                    body[i].opcode=OpCodes.Call;
                    body[i].operand=AccessTools.Method(typeof(PrimaryMaterialLink),nameof(LinkedName));
                    return body;
                }
            }
            UnityEngine.Debug.LogWarning("[PuddingSlimes] Primary element label not found, keeping original details.");
            return body;
        }

        static string LinkedName(Element element)
        {
            string name=element.name;
            if(element.tag.Name?.StartsWith("Pudding",StringComparison.Ordinal)!=true ||
                string.IsNullOrEmpty(name) || name.IndexOf("<link",StringComparison.OrdinalIgnoreCase)>=0)
                return name;

            var entries=CodexCache.entries;
            if(entries==null)return name;
            if(!SlimeElementLinks.Resolve(element.tag.Name,out string key))
                key=SlimeElementGuide.TargetKey(element);
            return entries.TryGetValue(key,out var page) && page!=null && !page.disabled
                ? STRINGS.UI.FormatAsLink(name,key) : name;
        }
    }
}
