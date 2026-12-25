using HarmonyLib;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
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
                Pick("同等级、同溶剂的精华萃取液可直接合并。","Extracts mix when tier and solvent match."),
                (_,data)=>(string)data,Pick(order.AgentZh,order.AgentEn)+Pick(" · 浓度 10%"," · Concentration 10%"));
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
