using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.RocketSpecs;

namespace Pudding.Slimes
{
    // Vanilla has fixed values in both the launch checklist and the mining
    // state machine. Keep its state transitions and shared POI inventory.
    [HarmonyPatch(typeof(RocketModule),nameof(RocketModule.AddModuleCondition))]
    internal static class RoyalDiamondCheck
    {
        static void Prefix(RocketModule __instance,ProcessCondition.ProcessConditionType conditionType,ref ProcessCondition condition)
        {
            if(conditionType==ProcessCondition.ProcessConditionType.RocketStorage && condition is ConditionHasResource &&
                __instance.gameObject.PrefabID()==Drill.Id)
                condition=new ConditionHasResource(__instance.GetComponent<Storage>(),SimHashes.Diamond,DiamondTank);
        }
    }

    [HarmonyPatch(typeof(ResourceHarvestModule),nameof(ResourceHarvestModule.InitializeStates))]
    internal static class RoyalDrillMotion
    {
        static void Postfix(ResourceHarvestModule __instance)
        {
            __instance.not_grounded.drilling.Enter(smi=>{
                if(smi.master.gameObject.PrefabID()==Drill.Id)
                    smi.GetComponent<KBatchedAnimController>().Play("drilling",KAnim.PlayMode.Loop);
            });
        }
    }
    [HarmonyPatch(typeof(ResourceHarvestModule.StatesInstance),nameof(ResourceHarvestModule.StatesInstance.GetMaxExtractKGFromDiamondAvailable))]
    internal static class RoyalDiamondYield
    {
        static bool Prefix(ResourceHarvestModule.StatesInstance __instance,ref float __result)
        {
            if(__instance.master.gameObject.PrefabID()!=Drill.Id) return true;
            __result=__instance.GetComponent<Storage>().GetAmountAvailable(SimHashes.Diamond.CreateTag())/DiamondPerKg;
            return false;
        }
    }

    [HarmonyPatch(typeof(ResourceHarvestModule.StatesInstance),nameof(ResourceHarvestModule.StatesInstance.HarvestFromPOI))]
    internal static class RoyalMining
    {
        // Reserve room for the previous tick's output until the ship's own
        // collectors transfer it from the map cell to the matching cargo bay.
        static float Free(Clustercraft craft,StarmapHexCellInventory inventory,CargoBay.CargoType type)
        {
            float free=0f;
            foreach(var bay in craft.GetCargoBaysOfType(type)) free+=Mathf.Max(0f,bay.RemainingCapacity);
            if(free<=0f) return 0f;
            foreach(var item in inventory.Items)
                if(type==CargoBay.CargoType.Solids ? item.IsSolid :
                   type==CargoBay.CargoType.Liquids ? item.IsLiquid : item.IsGas) free-=item.Mass;
            return Mathf.Max(0f,free);
        }
        static bool Prefix(ResourceHarvestModule.StatesInstance __instance,float dt)
        {
            if(__instance.master.gameObject.PrefabID()!=Drill.Id) return true;
            if(!__instance.CheckIfCanDrill()) return false;
            var craft=__instance.GetComponent<RocketModuleCluster>().CraftInterface.GetComponent<Clustercraft>();
            var poi=craft.GetPOIAtCurrentLocation().GetSMI<HarvestablePOIStates.Instance>();
            var inventory=ClusterGrid.Instance.AddOrGetHexCellInventory(craft.Location);
            var diamond=__instance.GetComponent<Storage>().GetAmountAvailable(SimHashes.Diamond.CreateTag());
            float limit=Mine(dt,diamond,poi.poiCapacity);
            if(limit<=0f) return false;
            var items=poi.configuration.GetElementsWithWeights();
            float sum=0;
            foreach(var i in items) sum+=Mathf.Max(i.Value,0);
            if(sum<=0f) return false;
            float solids=Free(craft,inventory,CargoBay.CargoType.Solids);
            float liquids=Free(craft,inventory,CargoBay.CargoType.Liquids);
            float gases=Free(craft,inventory,CargoBay.CargoType.Gasses);
            float made=0f;
            foreach(var i in items)
            {
                if(i.Value<=0 || made>=limit) continue;
                var element=ElementLoader.FindElementByHash(i.Key);
                if(element==null) continue;
                float qty=Mathf.Min(limit-made,limit*(i.Value/sum));
                if(element.IsSolid) {qty=Mathf.Min(qty,solids);solids-=qty;}
                else if(element.IsLiquid) {qty=Mathf.Min(qty,liquids);liquids-=qty;}
                else if(element.IsGas) {qty=Mathf.Min(qty,gases);gases-=qty;}
                else continue;
                if(qty<=0f) continue;
                if(!DiscoveredResources.Instance.IsDiscovered(element.tag))
                    DiscoveredResources.Instance.Discover(element.tag,element.GetMaterialCategoryTag());
                inventory.AddItem(element,qty);
                made+=qty;
            }
            if(made>0f)
            {
                poi.DeltaPOICapacity(-made);
                __instance.ConsumeDiamond(Mathf.Min(diamond,made*DiamondPerKg));
                SaveGame.Instance.ColonyAchievementTracker.totalMaterialsHarvestFromPOI+=made;
            }
            return false;
        }
    }
}
