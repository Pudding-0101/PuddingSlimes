using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.RocketSpecs;

namespace Pudding.Slimes
{
    [SkipSaveFileSerialization]
    public sealed class FrozenOxygen : KMonoBehaviour
    {
        internal static readonly Tag Ice=SimHashes.SolidOxygen.CreateTag();
        internal static void Configure(GameObject go)
        {
            go.AddOrGet<FrozenOxygen>();
            var storage=go.AddOrGet<Storage>();
            storage.capacityKg=SolidOxygenCapacity;
            storage.storageFilters=new List<Tag>{Ice};
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            storage.showUnreachableStatus=false;
            var tank=go.AddOrGet<OxidizerTank>();
            tank.storage=storage;
            tank.supportsMultipleOxidizers=tank.consumeOnLand=false;
            tank.maxFillMass=tank.targetFillMass=SolidOxygenCapacity;
            tank.discoverResourcesOnSpawn=new List<SimHashes>{SimHashes.SolidOxygen};
            // The native oxidizer readout and BurnOxidizer index the same table.
            // Keep all vanilla filters and existing efficiency entries intact.
            AccessTools.Field(typeof(OxidizerTank),"oxidizerTypes").SetValue(tank,new[]{Ice});
            var efficiency=Clustercraft.dlc1OxidizerEfficiencies;
            if(!efficiency.ContainsKey(Ice)) efficiency.Add(Ice,efficiency[SimHashes.LiquidOxygen.CreateTag()]);
            go.AddOrGet<CopyBuildingSettings>();
            go.AddOrGet<DropToUserCapacity>();
            go.AddOrGet<Prioritizable>();
            var fetch=go.AddOrGet<ManualDeliveryKG>();
            fetch.SetStorage(storage);
            fetch.RequestedItemTag=Ice;
            fetch.capacity=fetch.refillMass=SolidOxygenCapacity;
            fetch.MinimumMass=.001f;
            fetch.operationalRequirement=Operational.State.None;
            fetch.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            go.AddOrGet<StardustRail>();
            BuildingTemplates.ExtendBuildingToRocketModuleCluster(go,null,SolidOxygen.Burden);
        }
    }

    // Replace only the star engine's generic attachment check. A full liquid
    // tank must not turn its preparation row green, even before a route is set.
    [HarmonyPatch(typeof(RocketEngineCluster),"OnSpawn")]
    internal static class StarOxygenRequirement
    {
        static void Postfix(RocketEngineCluster __instance)
        {
            if(!StardustTravel.IsStar(__instance)) return;
            var conditions=__instance.GetComponent<RocketModule>().GetConditionSet(ProcessCondition.ProcessConditionType.RocketPrep);
            for(int i=0;i<conditions.Count;i++)
                if(conditions[i] is RequireAttachedComponent required && required.RequiredType==typeof(OxidizerTank))
                    conditions[i]=new RequireAttachedComponent(__instance.GetComponent<AttachableBuilding>(),typeof(FrozenOxygen),SlimeText.Pick("固态氧化剂舱","Solid Oxidizer Tank"));
        }
    }

    [HarmonyPatch(typeof(OxidizerTank),"set_UserMaxCapacity")]
    internal static class OxygenDeliveryLimit
    {
        static void Prefix(OxidizerTank __instance,ref float value)
        {
            if(!FrozenTank(__instance.gameObject.PrefabID().Name)) return;
            value=Mathf.Clamp(value,0f,SolidOxygenCapacity);
            var fetch=__instance.GetComponent<ManualDeliveryKG>();
            if(fetch!=null && fetch.capacity!=value)
            {
                fetch.capacity=fetch.refillMass=value;
                fetch.AbortDelivery("Solid oxygen target changed");
            }
        }
    }

    [HarmonyPatch(typeof(OxidizerTank),nameof(OxidizerTank.DEBUG_FillTank))]
    internal static class DebugFrozenTank
    {
        static bool Prefix(OxidizerTank __instance)
        {
            if(!FrozenTank(__instance.gameObject.PrefabID().Name)) return true;
            float free=Mathf.Min(__instance.targetFillMass,SolidOxygenCapacity)-__instance.AmountStored;
            if(free>0f)
            {
                __instance.GetComponent<ManualDeliveryKG>()?.AbortDelivery("Debug solid oxygen fill");
                __instance.storage.AddOre(SimHashes.SolidOxygen,free,30f,byte.MaxValue,0);
            }
            return false;
        }
    }
}
