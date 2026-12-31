using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // The grid simulator reports secondary products through SpawnOreInfo, even for gases.
    // Loose-item melts and heater bubbles already emit non-solids directly. Only replace
    // the grid's drop call, never a bottle requested by storage, a recipe or a delivery.
    [HarmonyPatch(typeof(Game),"StepTheSim")]
    internal static class PhaseGases
    {
        internal static bool IsVapor(SimHashes id) =>
            id==AmmoniaMatter.Vapor || id==VentMatter.Nitrogen;

        static GameObject SpawnProduct(Substance substance, Vector3 position, float mass,
            float temperature, byte disease, int germs, bool separate, bool forceTemperature, bool manual)
        {
            if(!manual && IsVapor(substance.elementID) && mass>0f && temperature>0f)
            {
                int cell=Grid.PosToCell(position);
                if(Grid.IsWorldValidCell(cell))
                {
                    SimMessages.AddRemoveSubstance(cell,substance.elementID,CellEventLogger.Instance.OreMelted,
                        mass,temperature,disease,germs,true,-1);
                    return null;
                }
            }
            return substance.SpawnResource(position,mass,temperature,disease,germs,separate,forceTemperature,manual);
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code=new List<CodeInstruction>(instructions);
            var spawn=AccessTools.Method(typeof(Substance),nameof(Substance.SpawnResource));
            int index=-1;
            for(int i=0;i+1<code.Count;i++)
            {
                if(!code[i].Calls(spawn) || code[i+1].opcode!=OpCodes.Pop)continue;
                if(index>=0){index=-1;break;}
                index=i;
            }
            if(index<0)
                Debug.LogWarning("[PuddingSlimes] Unknown grid drop call, retaining native phase products.");
            else
            {
                code[index].opcode=OpCodes.Call;
                code[index].operand=AccessTools.Method(typeof(PhaseGases),nameof(SpawnProduct));
            }
            return code;
        }
    }
}
