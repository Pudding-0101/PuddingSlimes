using HarmonyLib;
using static Pudding.Slimes.SlimeText;
using TUNING;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class BlastMenu
    {
        internal const string Tech="PuddingBlastPower";
        static void Register(string id,string title,string desc,string effect)
        {
            string k="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(k+"NAME",title);
            Strings.Add(k+"DESC",desc);
            Strings.Add(k+"EFFECT",effect);
            ModUtil.AddBuildingToPlanScreen("Power",id,"generators","ManualGenerator");
            BUILDINGS.PLANSUBCATEGORYSORTING[id]="generators";
        }
        static void Prefix()
        {
            Strings.Add(BlastGenerator.Slider+"TITLE",Pick("储能信号阈值","Charge threshold"));
            Strings.Add(BlastGenerator.Slider+"TOOLTIP",Pick("储能达到设定值时输出绿色。","Outputs green at or above the threshold."));
            Strings.Add(TntDispenser.Slider+"PANEL",Pick("发射设置","Launch Settings"));
            Strings.Add(TntDispenser.Slider+"COUNT",Pick("单次发射数量","TNT per Launch"));
            Strings.Add(TntDispenser.Slider+"COUNT_TOOLTIP",Pick("设置每次发射的 TNT 枚数，每枚 10 kg。","Set how many 10 kg charges to fire together."));
            Strings.Add(TntDispenser.Slider+"TITLE",Pick("水平射程","Horizontal range"));
            Strings.Add(TntDispenser.Slider+"TOOLTIP",Pick("设置发射器前方的格数。","Set the number of tiles in front of the dispenser."));
            string tail=Pick("\n左格输出电力并接收启停信号，右格电池显示爆震能储量并输出储能信号。电网满电仍会消耗爆震能。","\nThe left tile supplies power and accepts the enable signal. The battery on the right displays stored blast energy and outputs its charge signal. A full grid still consumes stored energy.");
            Register(BlastGeneratorConfig.ID,Pick("爆震发电机","Blast Generator"),
                Pick("用任意高强度合金制成的飞轮把短促的冲击转成持续的电力。","A flywheel made from any High-Strength Alloy turns a brief jolt into steady power."),
                Pick("从以左侧飞轮为中心的 3×3 区域收集爆震能。最多储存 1,200 kJ，以 2,000 W 发电。","Collects blast energy in a 3×3 square centered on the left flywheel. Stores 1,200 kJ and generates 2,000 W.")+tail);
            if(DlcManager.IsExpansion1Active())
                Register(RoyalBlastGeneratorConfig.ID,Pick("皇家爆震发电机","Royal Blast Generator"),
                    Pick("皇家合金制成的飞轮，转起来像一顶小王冠。","A Royal Alloy flywheel that spins like a tiny crown."),
                    Pick("从以左侧飞轮为中心的 5×5 区域收集双倍爆震能。最多储存 4,800 kJ，以 8,000 W 发电。","Collects double blast energy in a 5×5 square centered on the left flywheel. Stores 4,800 kJ and generates 8,000 W.")+tail);
            Register(TntDispenserConfig.ID,Pick("TNT 发射器","TNT Dispenser"),
                Pick("复制人或自动清扫器可装填 TNT，最多储存 200 kg。","Duplicants and Auto-Sweepers can load up to 200 kg of TNT."),
                Pick("红转绿时用电 1 秒，沿朝向发射 1～20 枚 TNT，每枚 10 kg。水平射程 1～3 格，离机后倒计时 5 秒。","A rising edge powers a one-second launch of 1–20 TNT charges at 10 kg each. Horizontal range is 1–3 tiles. The five-second timer starts at launch."));
        }
    }
}
