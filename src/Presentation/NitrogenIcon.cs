using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // The vanilla gas branch bypasses Substance.anim and returns element_gas.
    // Tag, prefab and substance lookups delegate to this overload with an Element.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(Def), nameof(Def.GetUISprite), new[] { typeof(object), typeof(string), typeof(bool) })]
    internal static class NitrogenIcon
    {
        internal static bool Matches(SimHashes id, string animName) =>
            id == VentMatter.Nitrogen && animName == "ui";

        private static void Postfix(object item, string animName, bool centered, ref Tuple<Sprite,Color> __result)
        {
            if (!(item is Element gas)) return;
            if (gas.IsLiquid && animName == "ui")
            {
                var icon = Chemistry.ValeMatter.Icon(gas.id,centered);
                if (icon != null && icon != Assets.GetSprite("unknown"))
                    __result = new Tuple<Sprite,Color>(icon,Color.white);
                return;
            }
            if (!Matches(gas.id,animName)) return;
            if (!Assets.TryGetAnim("pudding_nitrogen_kanim",out var file) || file == null) return;
            var sprite = Def.GetUISpriteFromMultiObjectAnim(file,"ui",centered);
            if (sprite != null && sprite != Assets.GetSprite("unknown"))
                __result = new Tuple<Sprite,Color>(sprite,Color.white);
        }
    }
}
