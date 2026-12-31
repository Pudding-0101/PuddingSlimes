using HarmonyLib;
using UnityEngine;
using Stomach = CreatureCalorieMonitor.Stomach;

namespace Pudding.Slimes
{
    // Calories are awarded by the native monitor first. This list only tracks
    // material still to excrete, and is independent of hunger and mutation credit.
    [HarmonyPatch(typeof(CreatureCalorieMonitor.Instance), nameof(CreatureCalorieMonitor.Instance.OnCaloriesConsumed))]
    internal static class SlimeDigestion
    {
        static void Postfix(CreatureCalorieMonitor.Instance __instance)
        {
            if (__instance.gameObject.HasTag(SlimeFactory.Marker))
                Clean(__instance.stomach);
        }

        static bool Positive(float value) => value > 0f && !float.IsInfinity(value);

        static bool Produces(Diet diet, Stomach.CaloriesConsumedEntry entry)
        {
            if (!Positive(entry.calories)) return false;
            var info = diet.GetDietInfo(entry.tag);
            return info != null && info.producedElement != Tag.Invalid &&
                Positive(info.caloriesPerKg) && Positive(info.producedConversionRate);
        }

        internal static void Clean(Stomach stomach)
        {
            if (stomach?.diet == null) return;
            var entries = stomach.GetCalorieEntries();
            // A no-output row can undergo 0/0 in the native reverse conversion.
            // Remove that row before the first payout and on loading affected saves.
            for (int i = entries.Count - 1; i >= 0; --i)
                if (!Produces(stomach.diet, entries[i])) entries.RemoveAt(i);
        }

        internal static void Mature(Stomach young, Stomach adult,bool charging=false)
        {
            if (young?.diet == null || adult?.diet == null || ReferenceEquals(young, adult)) return;
            var pending = young.GetCalorieEntries();
            if (ReferenceEquals(pending, adult.GetCalorieEntries())) return;
            // BabyMonitor transfers Amounts, but not unprocessed material.
            // Consume on Stomach only. Replaying the meal event would award energy twice.
            foreach (var entry in pending){
                if (!Produces(young.diet, entry)) continue;
                if (Produces(adult.diet, entry)) adult.Consume(entry.tag, entry.calories);
                // Equal sand per kcal. Transfer only outstanding sand, never a favorite meal event.
                else if(charging && entry.tag==PopTrial.Powder && adult.diet.GetDietInfo(PopTrial.Token)!=null)
                    adult.Consume(PopTrial.Token,entry.calories);
            }
            pending.Clear();
        }
    }
}
