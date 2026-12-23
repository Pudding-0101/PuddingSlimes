using HarmonyLib;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // The immutable assay is resolved from the physical liquid, including
    // after storage, unbottling, network splits and saved-world restoration.
    [HarmonyPatch(typeof(Pickupable), "OnSpawn")]
    internal static class ExtractBottle
    {
        static StatusItem status;
        static void Postfix(Pickupable __instance)
        {
            var pe=__instance.PrimaryElement;
            if(pe==null || !ExtractOrder.Find(pe.ElementID,out var order) ||
                __instance.GetComponent<KSelectable>()==null)return;
            TrialFacilities.Status(__instance.gameObject,ref status,"PuddingExtractAssay","{Label}",
                Pick("浓度沿用萃取率。仅同等级、同溶剂、同浓度且配比相同的萃取液可合并。",
                    "Concentration records extraction yield. Only matching tiers, solvents, concentrations and charge ratios stack."),
                (_,data)=>(string)data,Pick(order.AgentZh,order.AgentEn)+" · "+
                    Pick("浓度 ","Concentration ")+order.Percent+(order.Legacy?" · 10+2":" · 100+50"));
        }

        internal static bool CanCombine(SimHashes a,SimHashes b)
        {
            if(a==b)return true;
            bool left=ExtractOrder.Find(a,out var first),right=ExtractOrder.Find(b,out var second);
            return !left && !right || left && right && first.Compatible(second);
        }
    }

    [HarmonyPatch(typeof(Pickupable),nameof(Pickupable.TryAbsorb))]
    internal static class ExtractStackGuard
    {
        // Only veto mismatches. Vanilla retains all reservations, mass limits and storage checks.
        static bool Prefix(Pickupable __instance,Pickupable other,ref bool __result)
        {
            if(other==null || __instance.PrimaryElement==null || other.PrimaryElement==null ||
                ExtractBottle.CanCombine(__instance.PrimaryElement.ElementID,other.PrimaryElement.ElementID))return true;
            __result=false;
            return false;
        }
    }
}
