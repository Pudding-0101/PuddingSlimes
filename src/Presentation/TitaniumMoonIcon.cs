using System.Collections.Generic;
using HarmonyLib;

namespace Pudding.Slimes
{
    // CreateAsteroidWorldContainer calls SetWorldDetails before GetRandomName.
    // Use the native localized override only during creation. Do not rewrite saved names.
    [HarmonyPatch(typeof(WorldContainer),nameof(WorldContainer.SetWorldDetails))]
    internal static class EscapeDestinationName
    {
        static void Postfix(WorldContainer __instance)
        {
            var key=Dewdrop.DestinationTitle(__instance.worldName);
            if(key!=null && string.IsNullOrWhiteSpace(__instance.overrideName))__instance.overrideName=key;
        }
    }

    // Old saves serialize m_asteroidAnim. Select by immutable world path, never by display name.
    [HarmonyPatch(typeof(AsteroidGridEntity),"get_AnimConfigs")]
    internal static class TitaniumMoonIcon
    {
        internal static bool Matches(string path) => path == Dewdrop.Moon;

        static void Postfix(AsteroidGridEntity __instance,ref List<ClusterGridEntity.AnimConfig> __result)
        {
            if (__result == null || __result.Count == 0) return;
            var world = __instance.GetComponent<WorldContainer>();
            if (world == null) return;
            string key=Matches(world.worldName)?Dewdrop.MoonArt:
                world.worldName==Dewdrop.Refuge?Dewdrop.ShardArt:
                world.worldName==Dewdrop.EscapeOil?Dewdrop.RidgeArt:
                world.worldName==Dewdrop.Home?Dewdrop.HomeArt:
                world.worldName==Dewdrop.ClassicHome?Dewdrop.ClassicArt:null;
            if(key==null)return;
            if (!Assets.TryGetAnim(key,out var bank) || bank == null) return;
            // The getter returns a fresh list. Keep orbit and meteor shower entries intact.
            var row = __result[0];
            row.animFile = bank;
            row.initialAnim = "idle_loop";
            __result[0] = row;
        }
    }
}
