using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.RocketSpecs;

namespace Pudding.Slimes
{
    // A normal solid consumer also accepts the wrong material and oversized
    // packets. Share one capacity with the fetch chore and leave excess on the rail.
    [SkipSaveFileSerialization]
    public sealed class StardustRail : KMonoBehaviour,IConduitConsumer
    {
        public Storage Storage {get;private set;}
        public ConduitType ConduitType => ConduitType.Solid;
        SolidConduitFlow flow;
        Building building;
        bool frozen;
        Tag requiredItem;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Storage=GetComponent<Storage>();
            frozen=FrozenTank(gameObject.PrefabID().Name);
            requiredItem=frozen ? FrozenOxygen.Ice : Dust.ToTag();
            building=GetComponent<Building>();
            flow=Game.Instance.solidConduitFlow;
            flow.AddConduitUpdater(Load);
        }
        protected override void OnCleanUp()
        {
            if(flow!=null) flow.RemoveConduitUpdater(Load);
            base.OnCleanUp();
        }
        void Load(float dt)
        {
            if(!gameObject.HasTag(GameTags.RocketOnGround)) return;
            float room=Mathf.Min(Storage.capacityKg,frozen ? SolidOxygenCapacity : DustTank)-Storage.MassStored();
            if(room<=.00001f) return;
            int cell=building.GetUtilityInputCell();
            if(!Grid.IsValidCell(cell)) return;
            var handle=flow.GetContents(cell).pickupableHandle;
            if(!handle.IsValid()) return;
            var packet=flow.GetPickupable(handle);
            if(packet==null || !packet.gameObject.HasTag(requiredItem)) return;
            var part=packet.PrimaryElement.Mass<=room ? flow.RemovePickupable(cell) :
                packet.OnTake!=null ? packet.Take(room) : null;
            if(part==null) return;
            // ManualDeliveryKG submits a fixed amount, ignoring later arrivals.
            // Only invalidate it after a successful take. Store notifies the
            // delivery component, which requests the new deficit unless paused.
            GetComponent<ManualDeliveryKG>()?.AbortDelivery("Rocket rail supplied cargo");
            Storage.Store(part.gameObject,hide_popups:true);
        }
    }

    // Stock FuelTank changes the delivery limit but keeps any outstanding
    // order for the previous limit. Leave all non-stardust tanks untouched.
    [HarmonyPatch(typeof(FuelTank),"set_UserMaxCapacity")]
    internal static class DustDeliveryLimit
    {
        static void Prefix(FuelTank __instance,ref float value)
        {
            if(__instance.FuelType!=Dust || !StardustTravel.IsStar(__instance.GetComponent<RocketEngineCluster>())) return;
            value=Mathf.Clamp(value,0f,DustTank);
            var fetch=__instance.GetComponent<ManualDeliveryKG>();
            if(fetch!=null && fetch.capacity!=value)
                fetch.AbortDelivery("Stardust target changed");
        }
    }

    internal static class StardustTravel
    {
        internal static bool IsStar(RocketEngineCluster engine) => engine!=null && engine.fuelTag==Dust;
        internal static bool UsesDust(CraftModuleInterface craft) => craft!=null && IsStar(craft.GetEngine());
        // Both range and debit require a dedicated tank AND solid oxygen.
        static OxidizerTank Find(RocketModuleCluster module)
        {
            if(module==null || !FrozenTank(module.gameObject.PrefabID().Name)) return null;
            return module.GetComponent<OxidizerTank>();
        }
        internal static float Available(CraftModuleInterface craft,bool capacity=false)
        {
            float solid=0f;
            foreach(var reference in craft.ClusterModules)
            {
                var tank=Find(reference.Get());
                if(tank==null || tank.storage==null) continue;
                solid+=capacity ? tank.UserMaxCapacity : tank.storage.GetAmountAvailable(FrozenOxygen.Ice);
            }
            return solid;
        }
        internal static void ConsumeOxygen(CraftModuleInterface craft,float kg)
        {
            foreach(var reference in craft.ClusterModules)
            {
                if(kg<=0f) break;
                var tank=Find(reference.Get());
                if(tank==null || tank.storage==null) continue;
                float take=OxygenTake(tank.storage.GetAmountAvailable(FrozenOxygen.Ice),kg);
                if(take<=0f) continue;
                tank.storage.ConsumeIgnoringDisease(FrozenOxygen.Ice,take);
                kg-=take;
            }
        }
    }

    [HarmonyPatch(typeof(CraftModuleInterface),"get_FuelRemaining")]
    internal static class DustRemaining
    {
        static bool Prefix(CraftModuleInterface __instance,ref float __result)
        {
            var engine=__instance.GetEngine();
            if(!StardustTravel.IsStar(engine)) return true;
            __result=Fuel(Mathf.Min(DustTank,engine.GetComponent<Storage>().GetAmountAvailable(engine.fuelTag)));
            return false;
        }
    }
    [HarmonyPatch(typeof(CraftModuleInterface),"get_FuelCapacity")]
    internal static class DustCapacity
    {
        static bool Prefix(CraftModuleInterface __instance,ref float __result)
        {
            var engine=__instance.GetEngine();
            if(!StardustTravel.IsStar(engine)) return true;
            __result=Mathf.Min(DustTank,engine.GetComponent<Storage>().capacityKg);
            return false;
        }
    }
    [HarmonyPatch(typeof(CraftModuleInterface),"get_OxidizerPowerRemaining")]
    internal static class DustOxidizer
    {
        static bool Prefix(CraftModuleInterface __instance,ref float __result)
        {
            if(!StardustTravel.UsesDust(__instance)) return true;
            __result=StardustTravel.Available(__instance)/OxygenRatio;
            return false;
        }
    }
    [HarmonyPatch(typeof(CraftModuleInterface),"get_OxidizerCapacity")]
    internal static class DustOxidizerCapacity
    {
        static bool Prefix(CraftModuleInterface __instance,ref float __result)
        {
            if(!StardustTravel.UsesDust(__instance)) return true;
            __result=StardustTravel.Available(__instance,true)/OxygenRatio;
            return false;
        }
    }

    // Keep BurnFuelForTravel's pilot data-bank charge, status refresh and route
    // logic. Replace only its one-tank debit, once per starmap step.
    [HarmonyPatch(typeof(Clustercraft),"BurnFromTank")]
    internal static class DustDebit
    {
        static bool Prefix(Clustercraft __instance,float attemptTravelAmount,RocketEngineCluster engine,
            IStorage storage,ref float __result)
        {
            if(!StardustTravel.IsStar(engine)) return true;
            __result=0f;
            var tank=engine.GetComponent<Storage>();
            if(!ReferenceEquals(tank,storage)) return false;
            float available=tank.GetAmountAvailable(engine.fuelTag);
            if(!Debit(attemptTravelAmount,available,StardustTravel.Available(__instance.ModuleInterface),
                out float dustCost,out float oxygenCost)) return false;
            tank.ConsumeIgnoringDisease(engine.fuelTag,dustCost);
            StardustTravel.ConsumeOxygen(__instance.ModuleInterface,oxygenCost);
            __result=attemptTravelAmount;
            return false;
        }
    }

    [HarmonyPatch(typeof(FuelTank),nameof(FuelTank.DEBUG_FillTank))]
    internal static class DebugDust
    {
        static bool Prefix(FuelTank __instance)
        {
            var module=__instance.GetComponent<RocketModuleCluster>();
            if(module==null || !StardustTravel.UsesDust(module.CraftInterface)) return true;
            // Star dust is a loose item. Vanilla's debug fill looks up an Element.
            if(__instance.FuelType==Dust)
            {
                float free=Mathf.Min(__instance.targetFillMass,DustTank)-__instance.storage.MassStored();
                if(free>0f)
                {
                    __instance.GetComponent<ManualDeliveryKG>()?.AbortDelivery("Debug stardust fill");
                    __instance.storage.Store(Goods.Drop(Dust,__instance.transform.GetPosition(),free,293.15f));
                }
                module.CraftInterface.GetComponent<Clustercraft>()?.UpdateStatusItem();
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(RocketEngineCluster.StatesInstance),nameof(RocketEngineCluster.StatesInstance.DoBurn))]
    internal static class StarExhaust
    {
        static bool Prefix(RocketEngineCluster.StatesInstance __instance,int ___pad_cell)
        {
            var engine=__instance.master;
            if(!StardustTravel.IsStar(engine)) return true;
            if(!Grid.IsValidCell(___pad_cell)) return false;
            var controller=engine.GetComponent<KBatchedAnimController>();
            int center=Grid.PosToCell(engine.transform.GetPosition()+controller.Offset);
            if(!Grid.IsValidCell(center)) return false;
            for(int depth=1;depth<=9;depth++)
            for(int x=-1;x<=1;x++)
            {
                int cell=Grid.OffsetCell(center,x,-depth);
                if(Grid.IsValidCell(cell) && Grid.AreCellsInSameWorld(cell,___pad_cell))
                    SimMessages.ModifyEnergy(cell,HeatAt(x,depth),MaxTemperature,SimMessages.EnergySourceID.Burner);
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(RocketEngineCluster.States),nameof(RocketEngineCluster.States.InitializeStates))]
    internal static class StarLanding
    {
        static void Postfix(RocketEngineCluster.States __instance)
        {
            // The base burnComplete immediately enters idle and overwrites its
            // own launch_pst. Let gameplay settle first, then only queue visuals.
            __instance.burnComplete.Enter(smi=>{
                var engine=smi.master;
                if(!StardustTravel.IsStar(engine)) return;
                UIScheduler.Instance.ScheduleNextFrame("PuddingStarLanding",delegate {
                    if(engine==null || !smi.IsInsideState(__instance.idle.grounded)) return;
                    var anim=engine.GetComponent<KBatchedAnimController>();
                    anim.Play("launch_pst",KAnim.PlayMode.Once);
                    anim.Queue("grounded",KAnim.PlayMode.Loop);
                });
            });
        }
    }

    [HarmonyPatch(typeof(RocketSimpleInfoPanel),nameof(RocketSimpleInfoPanel.Refresh))]
    internal static class StarReadout
    {
        static void Postfix(CollapsibleDetailContentPanel rocketStatusContainer,GameObject selectedTarget)
        {
            if(selectedTarget==null || rocketStatusContainer==null) return;
            var module=selectedTarget.GetComponent<RocketModuleCluster>();
            var craft=module!=null ? module.CraftInterface : selectedTarget.GetComponent<Clustercraft>()?.ModuleInterface;
            if(!StardustTravel.UsesDust(craft)) return;
            int range=craft.RangeInTiles;
            float solid=StardustTravel.Available(craft);
            var pilot=craft.GetPrimaryPilotModule(out bool robot);
            string extra=robot && pilot!=null ? (SlimeText.English ? $"\nAutopilot range with available Data Banks  {pilot.GetComponent<RoboPilotModule>().GetDataBankRange()/600f:0} hexes" : $"\n自动驾驶数据可用航程 {pilot.GetComponent<RoboPilotModule>().GetDataBankRange()/600f:0} 格") : "";
            rocketStatusContainer.SetLabel("RangeRemaining",(SlimeText.English ? $"Remaining range  {range} hexes" : $"剩余航程 {range} 格"),
                (SlimeText.English ? $"Stardust {craft.FuelRemaining:0.###} / 10 kg, 200 g per hex\nSolid Oxygen {solid:0.##} kg, 5 kg per hex\nOnly Solid Oxygen in a Solid Oxidizer Tank counts.\nFarthest destination with fuel to return  {range/2} hexes." : $"星尘 {craft.FuelRemaining:0.###} / 10 千克，每格 200 克\n固态氧 {solid:0.##} 千克，每格 5 千克\n只使用固态氧化剂舱内的固态氧。\n原路往返最远 {range/2} 格。")+extra);
        }
    }
}
