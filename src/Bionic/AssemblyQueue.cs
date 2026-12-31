using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Keep native queue, delivery and cancellation events. Restrict only chassis machines.
    [HarmonyPatch(typeof(ComplexFabricator),"RefreshQueue")]
    static class AssemblyQueueGuard
    {
        static void Prefix(ComplexFabricator __instance,Dictionary<string,int> ___recipeQueueCounts){
            if(__instance is SlimeAssemblyMachine m)m.Normalize(___recipeQueueCounts);
        }
    }

    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.SetRecipeQueueCount))]
    static class AssemblyTypedCount
    {
        static void Prefix(ComplexFabricator __instance,ComplexRecipe recipe,ref int count){
            if(__instance is SlimeAssemblyMachine m)count=m.Limit(recipe,count);
        }
    }

    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.IncrementRecipeQueueCount))]
    static class AssemblyIncrease
    {
        static bool Prefix(ComplexFabricator __instance,ComplexRecipe recipe){
            if(!(__instance is SlimeAssemblyMachine m))return true;
            int count=m.GetRecipeQueueCount(recipe);
            return m.Limit(recipe,count+1)>count;
        }
    }

    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.DecrementRecipeQueueCount))]
    static class AssemblyDecrease
    {
        static bool Prefix(ComplexFabricator __instance,ComplexRecipe recipe)
            =>!(__instance is SlimeAssemblyMachine) || __instance.GetRecipeQueueCount(recipe)>0;
    }

    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.GetRecipePrefetchCount))]
    static class AssemblySupply
    {
        static void Postfix(ComplexFabricator __instance,ComplexRecipe recipe,ref int __result){
            if(__result>0 && __instance is SlimeAssemblyMachine m)
                __result=BionicRules.LimitOrder(SlimeAssemblyMachine.Built+SlimeAssemblyMachine.Cost(m.CurrentWorkingOrder),
                    SlimeAssemblyMachine.RecipeTier(recipe),__result);
        }
    }

    [HarmonyPatch(typeof(SelectedRecipeQueueScreen),"RefreshQueueCountDisplay")]
    static class AssemblyFiniteMenu
    {
        static void Postfix(SelectedRecipeQueueScreen __instance,ComplexFabricator ___target){
            if(__instance.InfiniteButton!=null)
                __instance.InfiniteButton.gameObject.SetActive(!(___target is SlimeAssemblyMachine));
        }
    }

    [HarmonyPatch(typeof(ComplexFabricatorSideScreen),"RefreshIngredientAvailabilityVis")]
    static class AssemblyAvailability
    {
        static void Postfix(ComplexFabricator ___targetFab,Dictionary<GameObject,List<ComplexRecipe>> ___recipeCategoryToggleMap){
            if(!(___targetFab is SlimeAssemblyMachine m) || ___recipeCategoryToggleMap==null)return;
            int remaining=BionicRules.MaxLoad-SlimeAssemblyMachine.TotalLoad;
            foreach(var pair in ___recipeCategoryToggleMap){
                if(pair.Key==null || pair.Value.Count==0)continue;
                var r=pair.Value[0];
                bool fits=SlimeAssemblyMachine.Cost(r)<=remaining;
                // A full queue must remain editable so the player can reduce it.
                bool editable=fits || m.GetRecipeQueueCount(r)>0;
                var group=pair.Key.AddOrGet<CanvasGroup>();
                group.alpha=fits?1f:editable?.68f:.38f;
                group.interactable=editable;
                group.blocksRaycasts=editable;
            }
        }
    }
}
