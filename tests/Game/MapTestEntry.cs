// The isolated terrain tests compile SlimeFields without the mod loader.
// Installing runtime patches here would initialize the game's database.
namespace Pudding.Slimes
{
    internal static class Entry
    {
        internal static HarmonyLib.Harmony Patching =>
            throw new System.InvalidOperationException("Runtime patching in isolated map tests");
    }
}
