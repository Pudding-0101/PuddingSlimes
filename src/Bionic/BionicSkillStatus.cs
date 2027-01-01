using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Change only the local warning. The global Duplicant skill query, actual
    // chore preconditions, current worker and all other statuses stay native.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(Workable),"UpdateStatusItem")]
    internal static class BionicSkillStatus
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code=new List<CodeInstruction>(instructions);
            var check=AccessTools.Method(typeof(MinionResume),nameof(MinionResume.AnyMinionHasPerk));
            int index=code.FindIndex(i=>i.Calls(check));
            if(index<0 || code.FindLastIndex(i=>i.Calls(check))!=index){
                Debug.LogWarning("[PuddingSlimes] Workable skill check changed. Keeping original status.");
                return code;
            }
            code.Insert(index+1,new CodeInstruction(OpCodes.Ldarg_0));
            code.Insert(index+2,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(BionicSkillWatch),nameof(BionicSkillWatch.Include))));
            return code;
        }
    }
}
