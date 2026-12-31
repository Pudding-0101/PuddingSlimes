using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Pudding.Slimes
{
    // Preserve all stock ratings, including the 4 kW slot after 50 kW.
    // Leave the NumRatings sentinel untouched. The new slot is last, so
    // the stock overload algorithm still selects a weaker wire or bridge.
    internal static class GridRating
    {
        internal const float Watts=100000f;
        internal const int Stock=(int)Wire.WattageRating.NumRatings;
        internal const Wire.WattageRating Rating=(Wire.WattageRating)(Stock+1);
        internal const int Size=(int)Rating+1;
        internal static IEnumerable<CodeInstruction> Expand(IEnumerable<CodeInstruction> source,Type bucket)
        {
            var body=new List<CodeInstruction>(source);
            int found=-1;
            for(int i=0;i+1<body.Count;i++){
                if(!body[i].LoadsConstant(Stock))continue;
                var after=body[i+1];
                bool match=bucket==null
                    ?after.opcode==OpCodes.Blt_S || after.opcode==OpCodes.Blt
                    :after.opcode==OpCodes.Newarr && Equals(after.operand,bucket);
                if(!match)continue;
                if(found>=0)throw new InvalidOperationException("Ambiguous ONI electrical rating limit");
                found=i;
            }
            if(found<0)throw new InvalidOperationException("Missing ONI electrical rating limit");
            body[found].opcode=OpCodes.Ldc_I4;
            body[found].operand=Size;
            return body;
        }
    }

    [HarmonyPatch(typeof(Wire),nameof(Wire.GetMaxWattageAsFloat))]
    internal static class SuperWireRating
    {
        static void Postfix(Wire.WattageRating __0,ref float __result)
        {
            if(__0==GridRating.Rating)__result=GridRating.Watts;
        }
    }
    [HarmonyPatch(typeof(ElectricalUtilityNetwork),MethodType.Constructor)]
    internal static class PowerWireBuckets
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>
            GridRating.Expand(instructions,typeof(List<Wire>));
    }
    [HarmonyPatch(typeof(CircuitManager),"Refresh")]
    internal static class PowerBridgeBuckets
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>
            GridRating.Expand(instructions,typeof(List<WireUtilityNetworkLink>));
    }
    [HarmonyPatch(typeof(ElectricalUtilityNetwork),nameof(ElectricalUtilityNetwork.Reset))]
    internal static class PowerWireReset
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>
            GridRating.Expand(instructions,null);
    }
    [HarmonyPatch(typeof(ElectricalUtilityNetwork),nameof(ElectricalUtilityNetwork.UpdateOverloadTime))]
    internal static class PowerWireOverload
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>
            GridRating.Expand(instructions,null);
    }
}
