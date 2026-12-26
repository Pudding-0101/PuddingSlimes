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
            string line=species.Lightning
                ? SlimeText.Pick($"每次繁殖消耗 {kcal} 千卡，相当于储能上限的一半。",
                    $"Each breeding costs {kcal} kcal, half the maximum stored energy.")
                : SlimeText.Pick($"每次繁殖消耗 {kcal} 千卡，相当于胃容量的一半。",
                    $"Each breeding costs {kcal} kcal, half the stomach capacity.");
            return string.IsNullOrEmpty(text)?line:text+"\n\n"+line;
        }
    }
}
