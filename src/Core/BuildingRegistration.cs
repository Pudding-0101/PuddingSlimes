using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Keep the previous registration order. One prefix lets Harmony build the
    // LoadGeneratedBuildings wrapper once instead of once per facility group.
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class BuildingRegistration
    {
        static void Prefix(ref List<Type> types)
        {
            BlastMenu.RegisterBuildings();
            DishMenu.RegisterBuildings();
            PhonePlan.RegisterBuildings();
            RoyalPlan.RegisterBuildings();
            StarGatePlan.RegisterBuildings();
            SuperGrid.RegisterBuildings();
            TitaniumBiomeLoad.RegisterBuildings();
#if PUDDING_VALE_STATUE
            ValeFurniture.RegisterBuildings();
#endif
            Chemistry.AdvancedChemicalMenu.RegisterBuildings();
            Chemistry.CellarBuildings.RegisterBuildings();
            Chemistry.FarmSupply.RegisterBuildings();
            Chemistry.AlgaeReactorConfig.Register();
            Chemistry.TrialFacilities.RegisterBuildings();
            Chemistry.PulseMenu.RegisterBuildings();
            Chemistry.WetRegistration.RegisterBuildings(ref types);
        }
    }
}
