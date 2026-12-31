using System;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Sandbox groups by CreatureBrain.species. The codex additionally enumerates
    // the base game's static tags. Keep the prefab, egg and baby IDs independent.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(GameTags.Creatures.Species), nameof(GameTags.Creatures.Species.AllSpecies_REFLECTION))]
    internal static class SlimeFamily
    {
        private const string Key = "PuddingSlimeSpecies";
        private static string Name => SlimeText.Pick("史莱姆","Slime");
        internal static readonly Tag Id = TagManager.Create(Key, Name);

        internal static void RegisterNames()
        {
            Strings.Add("STRINGS.CREATURES.FAMILY." + Key.ToUpperInvariant(), Name);
            Strings.Add("STRINGS.CREATURES.FAMILY_PLURAL." + Key.ToUpperInvariant(), SlimeText.Pick("史莱姆","Slimes"));
        }

        private static void Postfix(ref Tag[] __result)
        {
            if (Array.IndexOf(__result, Id) >= 0) return;
            int count = __result.Length;
            Array.Resize(ref __result, count + 1);
            __result[count] = Id;
        }
    }

    // CodexCache sorts the subentries before choosing the first available
    // icon. Pin Blue explicitly so sorting or another mod can't change it.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator_Creatures), "GenerateCritterEntry")]
    internal static class SlimeFamilyPage
    {
        private static void Postfix(Tag speciesTag, ref CodexEntry __result)
        {
            if (speciesTag != SlimeFamily.Id || __result == null) return;
            SlimeBook.AddFamilyIntroduction(__result.name, __result.contentContainers);
            // The native creature page puts the adult first and the baby second.
            // Leave the diet diagrams and single-portrait royal pages untouched.
            foreach (var entry in __result.subEntries)
            {
                // Native sorting is unstable for equal layout priorities.
                int rank=Array.FindIndex(Species.Creatures,s=>string.Equals(s.Id,entry.id,StringComparison.OrdinalIgnoreCase));
                if(rank>=0)entry.layoutPriority=rank-Species.Creatures.Length;
                if (entry.contentContainers.Count == 0) continue;
                var row = entry.contentContainers[0].content;
                if (row.Count == 2 && row[0] is CodexImage && row[1] is CodexImage baby)
                    baby.preferredWidth = baby.preferredHeight = 96;
                SlimeBook.AddCreatureHeading(STRINGS.UI.StripLinkFormatting(entry.name),
                    string.Equals(entry.id,"PuddingBlueSlime",StringComparison.OrdinalIgnoreCase),entry.contentContainers);
            }
            SlimeMaterialPages.AddChassis(__result);
            var blue = __result.subEntries.Find(x => string.Equals(x.id, "PuddingBlueSlime", StringComparison.OrdinalIgnoreCase));
            if (blue == null) return;
            __result.icon = blue.icon;
            __result.iconColor = blue.iconColor;
            blue.layoutPriority = -Species.Creatures.Length;
        }
    }
}
