using System;
using System.Globalization;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    // Only the Fertility row of the vitals panel. Keep its original text and per-cycle modifiers.
    [HarmonyPatch(typeof(MinionVitalsPanel), "AddAmountLine")]
    internal static class SlimeFertilityHint
    {
        static void Prefix(Amount amount, ref Func<AmountInstance,string> tooltip_func)
        {
            if(amount!=Db.Get().Amounts.Fertility)return;
            Func<AmountInstance,string> original=tooltip_func ?? amount.GetTooltip;
            tooltip_func=instance=>{
                string text=original(instance);
                if(instance==null || instance.hide || instance.gameObject==null)return text;
                var id=instance.gameObject.GetComponent<KPrefabID>();
                if(id==null || !id.HasTag(SlimeFactory.Marker))return text;
                return Append(text,id.PrefabTag.Name);
            };
        }

        internal static string Append(string text,string id)
        {
            var species=Species.Lookup(id);
            if(species==null || species.Id!=id || species.Ultimate)return text;

            // Use the same kcal amount that SlimeLife.OnLaid deducts for a successful lay.
            string kcal=species.EggCost.ToString("#,0.##",CultureInfo.InvariantCulture);
            string percent=(100f*species.EggCost/species.Capacity).ToString("0.##",CultureInfo.InvariantCulture);
            string line=species.Lightning
                ? SlimeText.Fmt("每次繁殖消耗 {0} 千卡，相当于储能上限的 {1}%。",
                      "Each breeding costs {0} kcal, {1}% of the maximum stored energy.",kcal,percent)
                : SlimeText.Fmt("每次繁殖消耗 {0} 千卡，相当于胃容量的 {1}%。",
                      "Each breeding costs {0} kcal, {1}% of the stomach capacity.",kcal,percent);
            return string.IsNullOrEmpty(text)?line:text+"\n\n"+line;
        }
    }
}
