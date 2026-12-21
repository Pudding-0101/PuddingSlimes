using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(GeyserGenericConfig),"GenerateConfigs")]
    internal static class TinVolcano
    {
        internal const string Id="pudding_molten_tin";
        internal const string Prefab="GeyserGeneric_"+Id;
        static void Postfix(ref List<GeyserGenericConfig.GeyserPrefabParams> __result)
        {
            if(__result.Exists(p=>p.geyserType.id==Id))return;
            string prefix="STRINGS.CREATURES.SPECIES.GEYSER.PUDDING_MOLTEN_TIN.";
            Strings.Add(prefix+"NAME",Pick("锡火山","Tin Volcano"));
            Strings.Add(prefix+"DESC",Pick("间歇喷出 2,700 K 的熔融锡。冷却后可回收精炼锡，用于制作鲜嫩罐头和金属化核心。调谐达到 4 层时，喷发温度将超过锡的沸点（2,875 K）。",
                "Periodically erupts molten tin at 2,700 K. Cool it to recover Tin for canned food and Metallic Cores. At four or more tuners, the eruption temperature exceeds the boiling point of tin (2,875 K)."));
            var type=new GeyserConfigurator.GeyserType(Id,(SimHashes)Hash.SDBMLower(SlimeField.MoltenTin),
                GeyserConfigurator.GeyserShape.Molten,2700f,200f,400f,150f,null,null,480f,1080f,1f/60f,.1f);
            // Never add tin to the global lottery. Only convert an already selected random metal.
            __result.Add(new GeyserGenericConfig.GeyserPrefabParams("pudding_tin_volcano_kanim",3,3,type,false));
        }

        static bool Metal(string id)
        {
            switch(id){
                case "GeyserGeneric_molten_iron":case "GeyserGeneric_molten_gold":
                case "GeyserGeneric_molten_copper":case "GeyserGeneric_molten_aluminum":
                case "GeyserGeneric_molten_cobalt":return true;
                default:return false;
            }
        }
        internal static string Select(string id,string layout,int seed,int x,int y)
        {
            if(!Dewdrop.IsCluster(layout)||!Metal(id))return id;
            // Stable per site without consuming a random number from the world's generator.
            unchecked{
                uint h=(uint)seed^0xb9fee891u^(uint)x*0x9e3779b9u^(uint)y*0x85ebca6bu;
                h=(h^(h>>16))*0x7feb352du;
                h=(h^(h>>15))*0x846ca68bu;
                h^=h>>16;
                return h%6==0?Prefab:id;
            }
        }
        static string Resolve(string id,GameObject marker)
        {
            if(!Metal(id))return id;
            var loader=SaveLoader.Instance;
            if(loader==null || loader.clusterDetailSave==null)return id;
            var layout=loader.Cluster?.Id??loader.ClusterLayout?.filePath;
            var pos=marker.transform.position;
            return Select(id,layout,loader.clusterDetailSave.globalWorldSeed,(int)pos.x,(int)pos.y);
        }
        // Locate only the generator callback that captures the random geyser list.
        internal static MethodInfo FindSpawner()
        {
            return typeof(GeyserGenericConfig).GetNestedTypes(BindingFlags.NonPublic)
                .Where(t=>t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
                    .Any(f=>f.FieldType==typeof(List<GeyserGenericConfig.GeyserPrefabParams>)))
                .SelectMany(t=>t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
                .Where(m=>m.Name.StartsWith("<CreatePrefabs>",StringComparison.Ordinal)&&m.ReturnType==typeof(void)
                    &&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType==typeof(GameObject))
                .SingleOrDefault();
        }
        internal static void Install(Harmony harmony)
        {
            try{
                var method=FindSpawner();
                if(method==null)throw new MissingMethodException("generic geyser callback");
                harmony.Patch(method,transpiler:new HarmonyMethod(typeof(TinVolcano),nameof(ReplaceRandomId)));
            }catch(Exception ex){Debug.LogWarning("[PuddingSlimes] Tin volcano spawn skipped: "+ex.Message);}
        }
        static IEnumerable<CodeInstruction> ReplaceRandomId(IEnumerable<CodeInstruction> instructions)
        {
            var code=instructions.ToList();
            var field=AccessTools.Field(typeof(GeyserGenericConfig.GeyserPrefabParams),"id");
            var hits=code.Where(c=>c.opcode==OpCodes.Ldfld && Equals(c.operand,field)).ToArray();
            if(hits.Length!=1){
                Debug.LogWarning("[PuddingSlimes] Tin volcano: unknown spawner layout, keeping native selection.");
                return code;
            }
            code.InsertRange(code.IndexOf(hits[0])+1,new[]{new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(TinVolcano),nameof(Resolve)))});
            return code;
        }
    }
}
