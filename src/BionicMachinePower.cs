using HarmonyLib;

namespace Pudding.Slimes
{
    // Vanilla treats only a WorkerBase as an operator, so its 200 ms tick
    // otherwise turns the machine off between slime work ticks. The pilot
    // owns activation and release only for a live, manually operated order.
    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.Sim200ms))]
    internal static class BionicMachinePower
    {
        static bool Prefix(ComplexFabricator __instance)
            => !BionicLeash.Staffed(__instance);
    }
}
