using System;
using HarmonyLib;
using Klei.AI;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(MinionVitalsPanel),nameof(MinionVitalsPanel.Init))]
    internal static class MossWater
    {
        internal const string Id="PuddingMossWater";
        internal static Amount Meter;
        internal static void Register(Db db)
        {
            const string root="STRINGS.CREATURES";
            Strings.Add(root+".STATS.PUDDINGMOSSWATER.NAME",SlimeText.Pick("含水量","Water Content"));
            Strings.Add(root+".STATS.PUDDINGMOSSWATER.TOOLTIP",SlimeText.Pick("储水低于 180 kg 时主动寻找清水。储水超过 170 kg 且状态良好时，成年绒苔会生长绒毛。","Seeks Water below 180 kg. Healthy adults grow fleece above 170 kg."));
            Strings.Add(root+".ATTRIBUTES.PUDDINGMOSSWATERDELTA.NAME",SlimeText.Pick("含水量变化","Water Change"));
            Strings.Add(root+".ATTRIBUTES.PUDDINGMOSSWATERDELTA.DESC",SlimeText.Pick("吸水补充储水，日常活动消耗储水。","Drinking replenishes water. Daily activity consumes it."));
            Meter=db.Amounts.CreateAmount(Id,0,200,true,Units.Flat,.01f,true,false,root,"ui_icon_wet");
            Meter.SetDisplayer(new Display());
        }
        sealed class Display : StandardAmountDisplayer
        {
            internal Display():base(GameUtil.UnitClass.Mass,GameUtil.TimeSlice.PerCycle){}
            public override string GetValueString(Amount master,AmountInstance instance)
                => instance.value.ToString("0.0")+" / 200 kg";
            public override string GetTooltip(Amount master,AmountInstance instance)
                => master.description;
        }
        static void Postfix(MinionVitalsPanel __instance)
        {
            if(Meter==null || __instance.amountsLines.Exists(line=>line.amount==Meter)) return;
            AccessTools.Method(typeof(MinionVitalsPanel),"AddAmountLine").Invoke(__instance,new object[]{Meter,null});
        }
    }
}
