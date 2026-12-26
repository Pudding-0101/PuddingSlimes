using HarmonyLib;

namespace Pudding.Slimes
{
    // Telepad creates its meter from the current owner's first bank during OnSpawn.
    // Keep the building definition, skin selection and native interaction tracks intact.
    [HarmonyPatch(typeof(Telepad), "OnSpawn")]
    internal static class DewdropPods
    {
        internal static string SelectBank(string world, string id, string facade)
        {
            // An explicit reset to the vanilla appearance is saved as DEFAULT_FACADE.
            if (!string.IsNullOrWhiteSpace(facade)) return null;
            if (id == HeadquartersConfig.ID && Dewdrop.IsHome(world))
                return "pudding_dewdrop_telepad_kanim";
            if (id == ExobaseHeadquartersConfig.ID && (Dewdrop.IsHome(world) || world == Dewdrop.Moon))
                return "pudding_dewdrop_minipod_kanim";
            return null;
        }

        private static void Prefix(Telepad __instance)
        {
            var building = __instance.GetComponent<BuildingComplete>();
            if (building == null || building.Def == null) return;
            var world = __instance.GetMyWorld();
            if (world == null || world.IsModuleInterior) return;
            var facade = __instance.GetComponent<BuildingFacade>();
            var id = building.Def.PrefabID;
            string bank = SelectBank(world.worldName, id, facade == null ? null : facade.CurrentFacade);
            if (bank == null) return;

            var controller = __instance.GetComponent<KBatchedAnimController>();
            if (controller == null) return;
            var current = controller.AnimFiles;
            string stock = id == HeadquartersConfig.ID ? "hqbase_kanim" : "porta_pod_y_kanim";
            // Other mods can already have changed an instance without using a facade.
            if (current == null || current.Length != 1 || !Assets.TryGetAnim(stock, out var original) ||
                original == null || current[0] != original) return;
            if (!Assets.TryGetAnim(bank, out var replacement) || replacement == null ||
                !replacement.IsBuildLoaded || !replacement.IsAnimLoaded || replacement.GetData()?.build == null) return;
            controller.SwapAnims(new[] { replacement });
        }
    }
}
