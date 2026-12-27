using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Extra offers have their own gate. SlimeEggPackages remains independent.
    [HarmonyPatch(typeof(Immigration), "ConfigureCarePackages")]
    internal static class SlimeSupplyPackages
    {
        internal sealed class Offer
        {
            internal readonly int Cycle;
            internal readonly CarePackageInfo Package;
            internal readonly string Discovery, ResearchId;

            internal Offer(string id, int cycle, int quantity, string discover = null, string tech = null)
            {
                Cycle = cycle;
                Discovery = discover;
                ResearchId = tech;
                Package = new CarePackageInfo(id, quantity, () => ReferenceEquals(Active, this));
            }

            internal bool Available(int cycle)
            {
                if (cycle < Cycle || Assets.TryGetPrefab(Package.id) == null) return false;
                if (Discovery != null && (DiscoveredResources.Instance == null ||
                    !DiscoveredResources.Instance.IsDiscovered(Discovery))) return false;
                return ResearchId == null || (Research.Instance != null &&
                    Db.Get()?.Techs?.TryGet(ResearchId)?.IsComplete() == true);
            }
        }

        // The vanilla spawner counts prefabs for non-elements and kg for elements.
        // A coconut is one intact 4 kg seed. Fiber and yeast use 1 kg prefabs.
        // Planting stock enters the lottery by cycle alone, regardless of the starting world.
        internal static readonly Offer[] All = {
            new Offer("PuddingStickyTuber",           10,   3),
            new Offer("PuddingSlimeGel",              15,  40),
            new Offer(ValeRules.Bell+"Seed",          15,   1),
            new Offer("PuddingBubbleberry",           20,   2),
            new Offer("PuddingGlowcapCrown",          20,   1),
            new Offer(PuddingGlowcapConfig.Seed,      25,   1),
            new Offer(Goods.Coconut,                  25,   1),
            new Offer("PuddingGelstone",              25, 200, discover: "PuddingGelstone"),
            new Offer(ValeRules.Berry+"Seed",         30,   1),
            new Offer("PuddingFlocculant",            30,   5, tech: "PuddingBasicChemistry"),
            new Offer(LemonRules.Seed,                35,   1),
            new Offer("PuddingPlantFiber",            35,  10, tech: "PuddingBasicChemistry"),
            new Offer(PuddingPuffpodConfig.SeedId,    40,   1),
            new Offer("PuddingBrewersYeast",          40,   1, tech: "PuddingBrewing"),
            new Offer("PuddingSlimeGummy",            45,   2)
        };

        internal static Offer SeedFor(string plantId)
        {
            string item=plantId==Dewdrop.Palm ? Goods.Coconut : plantId+"Seed";
            return Array.Find(All,offer=>offer.Package.id==item);
        }

        // Only the currently generating card can see a supplemental candidate.
        [ThreadStatic] internal static Offer Active;

        internal static void Postfix(List<CarePackageInfo> ___carePackages)
        {
            if (___carePackages == null) return;
            foreach (var offer in All)
                if (!___carePackages.Exists(p => p != null && p.id == offer.Package.id))
                    ___carePackages.Add(offer.Package);
        }
    }

    [HarmonyPatch(typeof(CarePackageContainer), "GenerateCharacter")]
    internal static class SlimeSupplyDraw
    {
        // Cards on the same screen draw separately. Rerolls inside one card still
        // use the same candidate. No field is serialized or shared across screens.
        private sealed class Round
        {
            readonly HashSet<CarePackageContainer> seen = new HashSet<CarePackageContainer>();
            readonly List<SlimeSupplyPackages.Offer> eligible = new List<SlimeSupplyPackages.Offer>();
            SlimeSupplyPackages.Offer candidate;
            internal CarePackageContainer winner;
            int cycle = -1;

            internal SlimeSupplyPackages.Offer Begin(CarePackageContainer slot, int now)
            {
                if (cycle != now || seen.Contains(slot))
                {
                    cycle = now;
                    seen.Clear();
                    eligible.Clear();
                    foreach (var opt in SlimeSupplyPackages.All)
                        if (opt.Available(now)) eligible.Add(opt);
                    candidate = eligible.Count == 0 ? null :
                        eligible[UnityEngine.Random.Range(0, eligible.Count)];
                }
                seen.Add(slot);
                // During a reshuffle the previous winning card may still be visible.
                if (winner != null && winner != slot &&
                    (seen.Contains(winner) || winner.gameObject.activeInHierarchy))
                    return null;
                if (candidate == null || !candidate.Available(now)) return null;
                return candidate;
            }
        }

        static readonly ConditionalWeakTable<CharacterSelectionController, Round> screens =
            new ConditionalWeakTable<CharacterSelectionController, Round>();

        internal static void Prefix(CarePackageContainer __instance,
            CharacterSelectionController ___controller, bool is_starter,
            out SlimeSupplyPackages.Offer __state)
        {
            __state = SlimeSupplyPackages.Active;
            SlimeSupplyPackages.Active = null;
            var clock = GameClock.Instance;
            if (is_starter || ___controller == null || clock == null) return;
            var round = screens.GetValue(___controller, _ => new Round());
            SlimeSupplyPackages.Active = round.Begin(__instance, clock.GetCycle());
        }

        internal static void Postfix(CarePackageContainer __instance, CharacterSelectionController ___controller)
        {
            if (___controller == null || !screens.TryGetValue(___controller, out var round)) return;
            var active = SlimeSupplyPackages.Active;
            if (active != null && ReferenceEquals(__instance.Info, active.Package))
                round.winner = __instance;
            else if (round.winner == __instance)
                round.winner = null;
        }

        // Restore even if the game or another mod cancels or throws during the draw.
        internal static void Finalizer(SlimeSupplyPackages.Offer __state)
        {
            SlimeSupplyPackages.Active = __state;
        }
    }
}
