using HarmonyLib;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(SpiceGrinder),"CreateChore")]
    internal static class BionicGrinderOrder
    {
        static void Postfix(ref Chore __result)=>BionicKitchen.Register(__result);
    }
    [HarmonyPatch(typeof(FoodSmoker),"CreateChore")]
    internal static class BionicSmokerOrder
    {
        static void Postfix(ref Chore __result)=>BionicKitchen.Register(__result);
    }
    [HarmonyPatch(typeof(PartyCake),"CreateWorkChore")]
    internal static class BionicCakeOrder
    {
        static void Postfix(ref Chore __result)=>BionicKitchen.Register(__result);
    }
}
