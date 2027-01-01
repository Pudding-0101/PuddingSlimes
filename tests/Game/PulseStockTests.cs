using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using System.Runtime.Serialization;
using HarmonyLib;
using Item=ComplexRecipe.RecipeElement;

static class PulseStockTests
{
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            var path=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        Run(Assembly.LoadFrom(Path.GetFullPath(args[1])));
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Run(Assembly mod)
    {
        Type T(string n)=>mod.GetType("Pudding.Slimes.Chemistry."+n,true);
        var t=T("PulseStock");
        var method=AccessTools.Method(typeof(ComplexFabricator),"UpdateOpenOrders");
        var il=PatchProcessor.GetOriginalInstructions(method);
        var fetch=AccessTools.Method(t,"OpenAmount");
        var pending=AccessTools.Method(t,"FetchAmount");
        var target=AccessTools.Method(t,"Target");
        var patched=((IEnumerable<CodeInstruction>)AccessTools.Method(t,"Transpiler")
            .Invoke(null,new object[]{il})).ToList();
        var index=patched.FindIndex(i=>i.Calls(fetch));
        Check(index>0 && patched[index-1].opcode==OpCodes.Ldarg_0 &&
            patched.Count(i=>i.Calls(fetch))==1 && patched[index+3].opcode==OpCodes.Mul,"native fetch calculation");
        var missing=AccessTools.Method(mod.GetType("Pudding.Slimes.BionicLeash",true),"Missing");
        Check(PatchProcessor.GetOriginalInstructions(missing).Any(i=>i.Calls(pending)),"bionic delivery target");
        AccessTools.Method(mod.GetType("Pudding.Slimes.SlimeText",true),"Select").Invoke(null,new object[]{"zh_klei"});
        var machine=FormatterServices.GetUninitializedObject(T("PulseFabricator"));
        var other=FormatterServices.GetUninitializedObject(T("AdvancedMixer"));
        float Demand(Item i,object m)=>(float)fetch.Invoke(null,new[]{i,m});
        var tnt=new Item("PuddingTNT",10);
        var egg=new Item("PuddingBlazingSteelSlimeCrystal",1);
        var cell=new Item("PuddingChargedBioBattery",3);
        Check(Demand(tnt,machine)==200 && tnt.amount==10,"reserve vs debit");
        Check(Demand(egg,machine)==1 && Demand(cell,machine)==3 && Demand(tnt,other)==10,"unrelated supplies");
        var supply=AccessTools.Method(T("PulseCultureSupply"),"Postfix");
        var spec=T("PulseOrder");
        var culture=AccessTools.Field(spec,"Culture").GetValue(null);
        var id=(string)AccessTools.Field(spec,"Id").GetValue(culture);
        var recipe=(ComplexRecipe)FormatterServices.GetUninitializedObject(typeof(ComplexRecipe));
        AccessTools.Field(typeof(ComplexRecipe),"id").SetValue(recipe,id);
        var counts=new Dictionary<string,int>();
        AccessTools.Field(typeof(ComplexFabricator),"recipeQueueCounts").SetValue(machine,counts);
        foreach(int n in new[]{0,1,2,-1}){
            counts[id]=n;
            object[] a={machine,recipe,2};
            supply.Invoke(null,a);
            int orders=(int)a[2];
            Check(orders==(n==0?0:1),"crystal count");
            foreach(int held in new[]{0,9,10,90,99,100,101,186,190,200,210}){
                float need=Math.Max(0,orders*(float)target.Invoke(null,new object[]{(float)held})-held);
                float reserved=(float)pending.Invoke(null,new[]{tnt,machine});
                Check(reserved==200,"do not truncate a partially delivered order");
                Check(need==(n==0 || held>=100?0:200-held),"TNT deficit");
            }
        }
        Console.WriteLine("PASS native IL, four queue modes, eleven stock levels, crystal, battery and other machine");
    }
}
