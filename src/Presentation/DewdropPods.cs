using System.Collections.Generic;
using Database;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Register before the native facade database enumerates the catalogue.
    // BuildingFacade owns selection, the default reset and save persistence.
    [HarmonyPatch(typeof(BuildingFacades), MethodType.Constructor, typeof(ResourceSet))]
    internal static class DewdropPods
    {
        const string Main = "permit_pudding_dewdrop_telepad";
        const string Mini = "permit_pudding_dewdrop_minipod";

        static void Prefix() => Register(Blueprints.Get().all);

        internal static void Register(BlueprintCollection catalogue)
        {
            var facades = catalogue.buildingFacades;
            if (!facades.Exists(f => f.id == Main))
                facades.Add(new BuildingFacadeInfo(Main,
                    SlimeText.Pick("凝露星打印舱", "Dewdrop Printing Pod"),
                    SlimeText.Pick("来自凝露星的史莱姆主题打印舱外观。", "A slime-themed Printing Pod from Dewdrop."),
                    PermitRarity.Universal, HeadquartersConfig.ID, "pudding_dewdrop_telepad_kanim"));
            if (!facades.Exists(f => f.id == Mini))
                facades.Add(new BuildingFacadeInfo(Mini,
                    SlimeText.Pick("凝露星小型打印舱", "Dewdrop Mini-Pod"),
                    SlimeText.Pick("来自凝露星的史莱姆主题小型打印舱外观。", "A slime-themed Mini-Pod from Dewdrop."),
                    PermitRarity.Universal, ExobaseHeadquartersConfig.ID, "pudding_dewdrop_minipod_kanim"));
        }

        // Choose a real, saved blueprint before Telepad creates its meter.
        // A player's default reset is a selection too, never a request to reapply.
        internal static bool StartWithPod(string world, bool starting, bool loaded, string id, string selected) =>
            starting && !loaded && id == HeadquartersConfig.ID && Dewdrop.IsHome(world) &&
            string.IsNullOrWhiteSpace(selected);

        [HarmonyPatch(typeof(Telepad), "OnSpawn")]
        static class StarterPod
        {
            static void Prefix(Telepad __instance)
            {
                var loader = SaveLoader.Instance;
                if (!loader || loader.loadedFromSave) return;
                var world = __instance.GetMyWorld();
                var facade = __instance.GetComponent<BuildingFacade>();
                var building = __instance.GetComponent<BuildingComplete>();
                if (!world || !facade || !building || !StartWithPod(world.worldName, world.IsStartWorld,
                    loader.loadedFromSave, building.Def?.PrefabID, facade.CurrentFacade)) return;
                var controller = __instance.GetComponent<KBatchedAnimController>();
                var files = controller ? controller.AnimFiles : null;
                if (files == null || files.Length != 1 || !Assets.TryGetAnim("hqbase_kanim", out var stock) ||
                    files[0] != stock) return;
                var skin = Db.GetBuildingFacades().TryGet(Main);
                if (skin != null && Assets.TryGetAnim(skin.AnimFile, out var art) && art != null &&
                    art.IsBuildLoaded && art.IsAnimLoaded) facade.ApplyBuildingFacade(skin);
            }
        }

        internal static bool PinkBanner(string id) => id == Main || id == Mini;

        // The game resets DlcBanner when reusing a toggle. Decorate only our
        // two building entries after that reset, without changing DLC ownership.
        [HarmonyPatch(typeof(FacadeSelectionPanel), "AddNewBuildingToggle")]
        static class PodBanner
        {
            static readonly System.Reflection.FieldInfo Toggles =
                AccessTools.Field(typeof(FacadeSelectionPanel), "activeFacadeToggles");

            static void Postfix(FacadeSelectionPanel __instance, string __0)
            {
                if (!PinkBanner(__0) || !(Toggles?.GetValue(__instance) is System.Collections.IDictionary list)) return;
                var toggle = list[__0];
                if (toggle == null) return;
                var go = AccessTools.Property(toggle.GetType(), "gameObject")?.GetValue(toggle, null) as UnityEngine.GameObject;
                if (!go) return;
                var refs = go.GetComponent<HierarchyReferences>();
                if (!refs) return;
                var ribbon = refs.GetReference<UnityEngine.UI.Image>("DlcBanner");
                if (!ribbon) return;
                var sprite = Assets.GetSprite(DlcManager.GetDlcBannerSprite(null));
                if (!sprite) return;
                ribbon.sprite = sprite;
                ribbon.color = new UnityEngine.Color32(255, 130, 181, 255);
                ribbon.gameObject.SetActive(true);
            }
        }

        internal static void AddToCategory(List<string> ids)
        {
            if (!ids.Contains(Main)) ids.Add(Main);
            if (!ids.Contains(Mini)) ids.Add(Mini);
        }

        [HarmonyPatch(typeof(InventoryOrganization), nameof(InventoryOrganization.Initialize))]
        static class PodInventory
        {
            static void Postfix()
            {
                if (InventoryOrganization.subcategoryIdToPermitIdsMap.TryGetValue(
                    InventoryOrganization.PermitSubcategories.BUILDINGS_PRINTING_POD, out var ids))
                    AddToCategory(ids);
            }
        }
    }
}
