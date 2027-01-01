using System;
using System.Collections.Generic;
using HarmonyLib;
using Pudding.Slimes.Chemistry;
using UnityEngine;

namespace Pudding.Slimes
{
    // SetTech assigns each visible entry's own DLCOverlay, tooltip and then calls Setup.
    // Reuse that plain band. No shared sprite, DLC requirements or achievement data are changed.
    [HarmonyPatch(typeof(ResearchEntryIcon), nameof(ResearchEntryIcon.Setup))]
    internal static class SlimeUnlockRibbon
    {
        // Main band of PuddingModBadge. Its face and corner badge stay on achievements only.
        internal static readonly Color32 Pink = new Color32(250, 82, 150, 255);

        // Include individual unlocks in shared vanilla nodes, never an entire tech or a prefix.
        private static readonly HashSet<string> Items = new HashSet<string>(RocketSpecs.Ids, StringComparer.Ordinal)
        {
            BionicParts.Bench, PrepTableConfig.ID, BionicChargerConfig.ID, BigButtonConfig.ID, LightningRodConfig.ID,
            SuperGrid.WireId, SuperGrid.BridgeId, SuperGrid.TransformerId,
            TntDispenserConfig.ID, BlastGeneratorConfig.ID, RoyalBlastGeneratorConfig.ID,
            BionicParts.Assembly, "PuddingDish", InterstellarPhoneConfig.ID, ValeRules.Statue,
            RoyalLabConfig.ID, RoyalKnowledge.Point, "PuddingRoyalAlloy", "PuddingAdvancedDish",
            "PuddingNursery", WetIds.Mix, WetIds.Settle, WetIds.Distill, WetIds.Reactor, AlgaeReactorConfig.ID, AdvancedFarmConfig.ID, TrialFacilities.Extractor,
            StarGateConfig.ID, StarFreightConfig.ID, AdvancedMix.Id, PulseReactorConfig.ID, TrialFacilities.Bed, TrialFacilities.Royal, TradeStationConfig.ID,
            KegConfig.ID, CaskConfig.ID, TavernConfig.ID
        };

        internal static bool Owns(string id) => id != null && Items.Contains(id);

        private static void Postfix(ResearchEntryIcon __instance, string __0)
        {
            bool ours = Owns(__0);
            ResearchHints.Icon(__instance, __0, ours);
            if (!ours) return;
            var refs = __instance.GetComponent<HierarchyReferences>();
            if (refs == null) return;
            var band = refs.GetReference<KImage>("DLCOverlay");
            if (band == null) return;
            band.color = Pink;
            band.raycastTarget = false;
            band.gameObject.SetActive(true);
        }
    }
}
