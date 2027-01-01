using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    // Add display-only hints to the panel's temporary list. Never register a
    // simulation modifier: SlimeLife already updates the breeding weights.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(SimpleInfoScreen), "RefreshFertilityPanel")]
    internal static class SlimeMutationHints
    {
        internal static string Hint(string parentId, string eggId)
        {
            var parent = Species.Lookup(parentId);
            if (parent == null || parent.Id != parentId || parent.Egg == eggId) return null;
            var child = Species.Lookup(eggId);
            if (child == null || child.Egg != eggId ||
                System.Array.IndexOf(parent.Targets, child.Key) < 0) return null;
            switch (child.Key)
            {
                case "Mossy": return SlimeText.Pick("食用：纤维核心", "Eats: Fiber Core");
                case "Smooth": return SlimeText.Pick("食用：金属化核心", "Eats: Metallic Core");
                case "Firefly": return SlimeEggGuide.LightHint;
                case "Resin": return SlimeText.Pick("食用：塑料核心", "Eats: Plastic Core");
                case "BlazingSteel": return SlimeText.Pick("食用：铁矿、铁或高阶金属化核心", "Eats: Iron Ore, Iron or Advanced Metallic Core");
                case "Bubble": return SlimeEggGuide.BubbleHint;
                case "Gamma": return SlimeEggGuide.RadiationHint;
                default: return null;
            }
        }

        static void Collect(Database.FertilityModifiers db, Tag egg, List<FertilityModifier> list, GameObject target)
        {
            db.CollectForTag(egg, list);
            if (target == null || target.GetComponent<SlimeLife>() == null) return;
            var hint = Hint(target.PrefabID().Name, egg.Name);
            if (hint == null) return;
            list.Add(new FertilityModifier("PuddingHint_" + egg.Name, egg, hint, hint, null, null));
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var original = AccessTools.Method(typeof(Database.FertilityModifiers), "CollectForTag",
                new[] { typeof(Tag), typeof(List<FertilityModifier>) });
            var wrapper = AccessTools.Method(typeof(SlimeMutationHints), nameof(Collect));
            foreach (var code in instructions)
            {
                if (original != null && code.Calls(original))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(code);
                    code.opcode = OpCodes.Call;
                    code.operand = wrapper;
                }
                yield return code;
            }
        }
    }
}
