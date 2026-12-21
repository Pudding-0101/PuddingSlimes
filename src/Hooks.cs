using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Global state-machine types are shared with vanilla critters. Test our own tag
    // before touching an instance, and never change static game-wide attributes.
    internal static class Own
    {
        internal static SlimeLife Of(GameObject go)
        {
            // WorldSelectionCollider and UI proxies can be selected without a KPrefabID.
            // GameObject.HasTag assumes one exists, even after the base panel returns early.
            if(go==null) return null;
            var id=go.GetComponent<KPrefabID>();
            return id!=null && id.HasTag(SlimeFactory.Marker) ? go.GetComponent<SlimeLife>() : null;
        }
    }

    [HarmonyPatch(typeof(CreatureCalorieMonitor),"UpdateMetabolismCalorieModifier")]
    static class FixedMetabolism
    {
        static bool Prefix(CreatureCalorieMonitor.Instance __0)
        {
            if(!__0.gameObject.HasTag(SlimeFactory.Marker)) return true;
            // ONI adds Abs(baseRate) * multiplier. 0 keeps the trait rate; 1 stops a negative rate.
            __0.deltaCalorieMetabolismModifier.SetValue(__0.gameObject.HasTag(SlimeFactory.Split)?1f:0f);
            return false;
        }
    }
    [HarmonyPatch(typeof(CreatureCalorieMonitor.Instance),nameof(CreatureCalorieMonitor.Instance.IsHungry))]
    static class LastMeal
    {
        static void Postfix(CreatureCalorieMonitor.Instance __instance,ref bool __result)
        {
            var life=Own.Of(__instance.gameObject);
            if(life!=null) __result=life.WantsMeal(__instance.calories.value/1000f);
        }
    }
    [HarmonyPatch(typeof(FertilityMonitor),nameof(FertilityMonitor.IsFertile))]
    static class BreedingWindow
    {
        static void Postfix(FertilityMonitor.Instance __0,ref bool __result)
        {
            if(!__result) return;
            var life=Own.Of(__0.gameObject);
            if(life!=null) __result=life.CanBreed;
        }
    }
    [HarmonyPatch(typeof(HappinessMonitor.Instance),"GetFertilityMultiplier")]
    static class MoodLimit
    {
        static void Postfix(HappinessMonitor.Instance __instance,ref float __result)
        {
            if(__result>2.25f*13 && __instance.gameObject.HasTag(SlimeFactory.Marker))
                __result=2.25f*13;
        }
    }
    [HarmonyPatch(typeof(FertilityMonitor.Instance),nameof(FertilityMonitor.Instance.IsReadyToLayEgg))]
    static class NutritionGate
    {
        static void Postfix(FertilityMonitor.Instance __instance,ref bool __result)
        {
            if(!__result) return;
            var life=Own.Of(__instance.gameObject);
            if(life!=null) __result=life.CanBreed && life.CanPay;
        }
    }
    [HarmonyPatch(typeof(FertilityMonitor.Instance),nameof(FertilityMonitor.Instance.LayEgg))]
    static class FinalNutritionGate
    {
        static bool Prefix(FertilityMonitor.Instance __instance)
        {
            var life=Own.Of(__instance.gameObject);
            return life==null || (life.CanBreed && life.CanPay);
        }
    }
    [HarmonyPatch(typeof(AgeMonitor),"Die")]
    static class NaturalEnd
    {
        static void Prefix(AgeMonitor.Instance __0)
        {
            var life=Own.Of(__0.gameObject);
            if(life==null) return;
            var death=__0.gameObject.GetSMI<DeathMonitor.Instance>();
            if(death!=null && death.sm.death.Get(death)==null) life.OldAge();
        }
    }
    [HarmonyPatch(typeof(DeathStates.Instance),nameof(DeathStates.Instance.PlayDeathAnimations))]
    static class FinalClip
    {
        static bool Prefix(DeathStates.Instance __instance)
        {
            var life=Own.Of(__instance.gameObject);
            return life==null || life.StartDeath();
        }
    }
    [HarmonyPatch(typeof(PlayAnimsStates.Instance),nameof(PlayAnimsStates.Instance.PlayAnims))]
    static class RestoreLoop
    {
        static void Postfix(PlayAnimsStates.Instance __instance)
        {
            if(__instance.def.tag==SlimeFactory.Split)
                Own.Of(__instance.gameObject)?.ResumeLoop();
        }
    }
    [HarmonyPatch(typeof(RanchableMonitor.Instance),nameof(RanchableMonitor.Instance.ShouldGoGetRanched))]
    static class NoRanchDuringSplit
    {
        static void Postfix(RanchableMonitor.Instance __instance,ref bool __result)
        {
            if(__result && __instance.gameObject.HasTag(SlimeFactory.Split)) __result=false;
        }
    }
    [HarmonyPatch(typeof(FixedCapturableMonitor.Instance),nameof(FixedCapturableMonitor.Instance.ShouldGoGetCaptured))]
    static class NoCaptureDuringSplit
    {
        static void Postfix(FixedCapturableMonitor.Instance __instance,ref bool __result)
        {
            if(__result && __instance.gameObject.HasTag(SlimeFactory.Split)) __result=false;
        }
    }
}
