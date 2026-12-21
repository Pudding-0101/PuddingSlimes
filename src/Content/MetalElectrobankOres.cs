using System.Collections.Generic;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Expand only this recipe before the game derives one order per ore.
    // The workbench owns the amounts, material inheritance and DLC3 restriction.
    [HarmonyPatch(typeof(CraftingTableConfig), "CreateMetalMiniVoltRecipe")]
    internal static class MetalElectrobankOres
    {
        static void Prefix(ref Tag[] inputMetals)
        {
            if (inputMetals == null || inputMetals.Length == 0) return;
            var ores = new List<Tag>(inputMetals);
            if (!ores.Contains(SlimeField.TinOre)) ores.Add(SlimeField.TinOre);
            if (!ores.Contains(SlimeField.TitaniumOre)) ores.Add(SlimeField.TitaniumOre);
            if (ores.Count != inputMetals.Length) inputMetals = ores.ToArray();
        }
    }
}
