// Include with TitaniumVent.cs. Only changes the study meter's source bank.
// The vent body remains in its own bank, and the hot hydrogen bank stays read-only.
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(MeterController), "Initialize")]
    internal static class TitaniumVentRadar
    {
        internal const string Bank = "geyser_gas_hydrogen_hot_kanim";
        private const string VentId = "GeyserGeneric_pudding_titanium_nitrogen";

        internal static bool Match(string target, string animation, string prefab)
        {
            return target == "geotracker_target" && animation == "tracker" && prefab == VentId;
        }

        private static KAnimFile[] MeterBank(KAnimControllerBase owner, string target, string animation)
        {
            var original = owner.AnimFiles;
            if (target != "geotracker_target" || animation != "tracker") return original;
            var id = owner.GetComponent<KPrefabID>();
            if (id == null || !Match(target, animation, id.PrefabTag.ToString())) return original;
            var native = Assets.GetAnim(Bank);
            if (native == null || !native.IsBuildLoaded || original[0] == native) return original;
            return new[] { native };
        }

        // Initialize normally reads owner.AnimFiles[0] once before activating the meter.
        // Route only this read. Never change the parent's files or a shared KAnimFile.
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter = AccessTools.PropertyGetter(typeof(KAnimControllerBase), nameof(KAnimControllerBase.AnimFiles));
            var select = AccessTools.Method(typeof(TitaniumVentRadar), nameof(MeterBank));
            var body = new List<CodeInstruction>(instructions);
            int at = -1;
            for (int i = 0; i + 2 < body.Count; i++)
            {
                if (!body[i].Calls(getter) || body[i+1].opcode != OpCodes.Ldc_I4_0 ||
                    body[i+2].opcode != OpCodes.Ldelem_Ref) continue;
                if (at >= 0) return body;
                at = i;
            }
            if (at < 0) return body;
            var target = new CodeInstruction(OpCodes.Ldarg_2);
            target.MoveLabelsFrom(body[at]);
            body[at].opcode = OpCodes.Call;
            body[at].operand = select;
            body.Insert(at, target);
            body.Insert(at + 1, new CodeInstruction(OpCodes.Ldarg_3));
            return body;
        }
    }
}
