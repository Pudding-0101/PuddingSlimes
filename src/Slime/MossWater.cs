using Klei.AI;

namespace Pudding.Slimes
{
    internal static class MossWater
    {
        internal const string Id="PuddingMossWater";
        internal static Amount Meter;

        // Keep the native Amount for saves and other consumers. Only the selectable
        // status row displays it here, so the vitals panel needs no extra line.
        internal static string Label => SlimeText.Pick("含水量","Water Content");
        internal static string Value(float water) => water.ToString("0.0")+" / 200 kg";
        static string Drinking => SlimeText.Pick(
            "绒苔史莱姆需要喝清水。含水量低于 180 kg 时会主动寻找可到达的清水，每秒最多吸水 4 kg。",
            "Mossy Slimes need clean Water. Below 180 kg, they seek a reachable pool of Water and drink up to 4 kg/s.");
        static string Fleece => SlimeText.Pick(
            "成体长出绒毛需要含水量高于 170 kg、热量高于 4,250 千卡且幸福度高于 -10。被捕获、收纳或分裂时暂停生长。",
            "Adults grow fleece when water exceeds 170 kg, calories exceed 4,250 kcal and Happiness is above -10. Growth pauses while trapped, bagged, stored or splitting.");
        internal static string Hint(bool baby) => Drinking+"\n"+(baby
            ? SlimeText.Pick("幼体正常活动时每周期消耗 2 kg 清水，成年后才会长出绒毛。",
                "Hatchlings use 2 kg of Water per active cycle and grow fleece only after maturing.")
            : SlimeText.Pick("成体正常活动时每周期消耗 20 kg 清水。",
                "Adults use 20 kg of Water per active cycle.")+"\n"+Fleece);

        internal static void Register(Db db)
        {
            const string root="STRINGS.CREATURES";
            Strings.Add(root+".STATS.PUDDINGMOSSWATER.NAME",Label);
            Strings.Add(root+".STATS.PUDDINGMOSSWATER.TOOLTIP",Drinking+"\n"+Fleece);
            Strings.Add(root+".ATTRIBUTES.PUDDINGMOSSWATERDELTA.NAME",SlimeText.Pick("含水量变化","Water Change"));
            Strings.Add(root+".ATTRIBUTES.PUDDINGMOSSWATERDELTA.DESC",SlimeText.Pick("吸水补充储水，日常活动消耗储水。","Drinking replenishes water. Daily activity consumes it."));
            Meter=db.Amounts.CreateAmount(Id,0,200,true,Units.Flat,.01f,true,false,root,"ui_icon_wet");
            Meter.SetDisplayer(new Display());
        }
        sealed class Display : StandardAmountDisplayer
        {
            internal Display():base(GameUtil.UnitClass.Mass,GameUtil.TimeSlice.PerCycle){}
            public override string GetValueString(Amount master,AmountInstance instance)
                => MossWater.Value(instance.value);
            public override string GetTooltip(Amount master,AmountInstance instance)
                => master.description;
        }
    }
}
