using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // The power components and dispenser may be supplied in separate development builds.
    // Discover their public prefab IDs once, before the game's asset cache is populated.
    internal static class BlastGuide
    {
        internal static string Immunity=>Pick(
            "苦力怕史莱姆和闪电史莱姆的成体与幼体免疫 TNT 和史莱姆爆炸伤害。主动自爆的个体仍会死亡。",
            "Adult and young Creeper Slimes and Lightning Slimes take no damage from TNT or Slime blasts. A Creeper Slime still dies when it self-destructs.");
        internal static string Destruction=>Pick(
            "破坏范围内的天然固体、砖和可拆建筑，包括管道、电线、自动化线和轨道。氮化钛、高强度合金以及硬度达到黑曜石的材料用作主材时均可防爆。普通散落物和气液不会被直接清除。",
            "Damages natural solid tiles, constructed tiles and deconstructable buildings, including pipes, wires, automation and rails. Titanium Nitride, High-Strength Alloys and materials at least as hard as Obsidian provide blast resistance when used as the primary material. Loose goods, gases and liquids are preserved.");
        internal static string AlloyProtection=>Pick(
            "以高强度合金为主材的建筑能抵御 TNT 爆炸和苦力怕史莱姆自爆。实心合金砖还能挡住爆炸，保护后方区域。容器内的 TNT 仍可能被引爆。",
            "Buildings made primarily of a High-Strength Alloy withstand TNT blasts and Creeper Slime self-destruction. Solid alloy tiles also shield the area behind them. Stored TNT can still detonate.");

        static string Facility(string config)
        {
            var type=typeof(BlastGuide).Assembly.GetType("Pudding.Slimes."+config);
            var id=type?.GetField("ID");
            return id!=null && id.IsLiteral ? id.GetRawConstantValue() as string : null;
        }
        internal static readonly string Generator=Facility("BlastGeneratorConfig");
        internal static readonly string Royal=Facility("RoyalBlastGeneratorConfig");
        internal static readonly string Dispenser=Facility("TntDispenserConfig");

        internal static string[] Include(params string[] standard)
        {
            var ids=new List<string>(standard);
            if(Generator!=null)ids.Add(Generator);
            if(Royal!=null)ids.Add(Royal);
            if(Dispenser!=null)ids.Add(Dispenser);
            return ids.ToArray();
        }
        internal static string CrystalSource(string breeding)
        {
            return Fmt("• 在[PulseReactor]里选择「培养苦力怕晶体」，装入 1 枚[BlazingSteelSlimeCrystal]。\n• 每轮 {0} 秒，消耗 {1} kg [TNT]。首次成功率 2%，每次失败增加 2 个百分点，第 50 次必成。\n• 可指定产量或持续培养。失败不扣订单数，TNT 不足时暂停，补足后自动重试。每成功一次，晶体直接落地。\n• {2}",
                "• Select Culture Creeper Crystal at the [PulseReactor] and load one [BlazingSteelSlimeCrystal].\n• Each attempt takes {0} s and uses {1} kg of [TNT]. The chance starts at 2% and rises by 2 percentage points per failure. Attempt 50 always succeeds.\n• Set a quantity or select continuous production. Only successes count. Each crystal drops on the floor. Retries pause until enough TNT arrives.\n• {2}",
                PopTrial.Seconds,PopTrial.AttemptKg,breeding);
        }
        internal static void AddNotes(Dictionary<string,string> notes)
        {
            notes.Add(Chemistry.PulseReactorConfig.ID,Fmt(
                "• 研究「爆震发电」后解锁。连接 480 W 电源，启停信号可选。\n• 电击配方可合成[TitaniumNitride]、皇家溶剂或[NeutronAlloy]。每批分别使用 1、1、3 节满-生物电池，完成后返还同数[BioBattery]。\n• 每批中子合金需 700 kg [TungstenSteel]、200 kg [Katairite]和 100 kg [Diamond]，300 秒产出 1000 kg。\n• 在配方列表选择「培养苦力怕晶体」，设置数量或持续生产。每次准备 1 枚[BlazingSteelSlimeCrystal]和 {0} kg [TNT]。\n• 每轮 {1} 秒，完成时扣料。失败自动重试，首次成功率 2%，每次失败增加 2 个百分点。\n• 断电或收到红信号时暂停。主动停止会退回晶体和未用原料，保留失败次数。\n• 每成功一次直接掉出 1 枚[PopSlimeCrystal]，计入产量。TNT 不足时暂停，补足后继续。舱内爆震不会为发电机充能。",
                "• Research Blast Power and connect 480 W. Automation is optional.\n• [TitaniumNitride] and Royal Solvent each require one charged cell. [NeutronAlloy] requires three. All recipes return [BioBattery] units.\n• Combine 700 kg of [TungstenSteel], 200 kg of [Katairite] and 100 kg of [Diamond] to produce 1000 kg of Neutron Alloy in 300 s.\n• Select Culture Creeper Crystal in the recipe list and set a quantity or choose continuous production. Load one [BlazingSteelSlimeCrystal] and {0} kg of [TNT].\n• Each attempt takes {1} s and consumes the charge on completion. Starts at 2% and automatically retries with 2 more percentage points per failure.\n• Losing power or receiving red pauses the job. Canceling returns the crystal and unused materials without losing failed attempts.\n• Every success drops one [PopSlimeCrystal] and counts toward the order. Production pauses until enough TNT arrives. Internal blasts do not charge generators.",
                PopTrial.AttemptKg,PopTrial.Seconds));
            if(Generator!=null)notes.Add(Generator,GeneratorText(false));
            if(Royal!=null)notes.Add(Royal,GeneratorText(true));
            if(Dispenser!=null)notes.Add(Dispenser,Pick(
                "• 研究「爆震发电」后解锁。占地 1×1 格，需要 200 kg 黑曜石。\n• 最多存放 200 kg TNT。库存低于 100 kg 或不足一次发射时请求补满。可由复制人或自动清扫器装填。清扫器需同时够到 TNT 和发射器。\n• 自动化信号由红转绿时发射一次，耗电 120 W，持续 1 秒。待机不耗电。\n• 翻转建筑可改变方向。侧栏可选水平距离 1～3 格，默认 1 格。\n• 单次发射 1～20 枚 TNT，默认 1 枚，每枚 10 kg。红转绿时锁定数量。库存不足时不发射，补足后需重新触发。\n• 出膛后开始 5 秒倒计时，到时即使仍在空中也会爆炸。保持绿信号不会重复发射。\n• 水平飞行和下落期间不会被其他爆炸引爆。水平飞行结束且落在实心格上后，才会参与连锁。发射器内的库存仍可被引爆。\n• 电力和发射信号接在同一格的不同线路层。",
                "• Unlocked by Blast Power. Uses 200 kg of Obsidian and occupies 1×1 tile.\n• Holds 200 kg of TNT. Requests a refill below 100 kg or when fewer than one full launch remains. Duplicants and Auto-Sweepers can load it. The arm must reach both the TNT and the dispenser.\n• Each red-to-green signal fires once and draws 120 W for one second. No idle power draw.\n• Flip to change direction. Choose a distance of 1–3 tiles in the side panel. Defaults to one tile.\n• Select 1–20 TNT charges per launch, 10 kg each. The default is 1. The rising edge locks the count. If stock is short, refill and trigger again.\n• The five-second fuse starts at launch and can expire in midair. Holding green does not repeat a shot.\n• Other blasts can trigger a shot only after it finishes moving horizontally and lands on a solid tile. TNT stored in the dispenser can still be triggered.\n• The power and automation wires use separate layers on the same tile.")+TntCollection);
        }
        internal static string TntCollection=>Pick(
            "\n• 每千克 TNT 释放 6 kJ。按同一爆心的总质量计算，达到 20、40、80、160 kg 时，基础收能范围向四周分别扩展 1、2、3、4 格。\n• 同一次爆炸可为多台发电机充能。每台按飞轮到爆心的距离独立收集，距离越远，收能越少。苦力怕史莱姆的爆炸只使用基础范围。",
            "\n• TNT releases 6 kJ/kg. A total of 20, 40, 80 or 160 kg at one epicenter extends the base collection area by 1, 2, 3 or 4 tiles on each side, respectively.\n• Multiple generators can collect from the same blast. Each collects independently, with less energy reaching more distant flywheels. Creeper Slime bursts always use the base area.");

        static string GeneratorText(bool royal)
        {
            var stats=royal
                ? Pick("• 研究「皇家冶金」后解锁。\n• 建造需要 200 kg [RoyalAlloy]和 200 kg 黑曜石。\n• 基础收能范围 5×5 格，TNT 最远可达 13×13 格。收集量翻倍。\n• 储能上限 4,800 kJ，发电功率 8 kW。\n• 发电时产热 32 kDTU/s，基础过热温度 475 ℃。",
                       "• Unlocked by Royal Metallurgy.\n• Requires 200 kg of [RoyalAlloy] and 200 kg of Obsidian.\n• Collects double energy. Base area 5×5, up to 13×13 for TNT.\n• Stores up to 4,800 kJ and supplies 8 kW.\n• Produces 32 kDTU/s while generating. Base overheat temperature is 475 °C.")
                : Pick("• 研究「爆震发电」后解锁。\n• 建造需要 100 kg 任意高强度合金和 100 kg 黑曜石。\n• 基础收能范围 3×3 格，TNT 最远可达 11×11 格。\n• 储能上限 1,200 kJ，发电功率 2 kW。\n• 发电时产热 8 kDTU/s，基础过热温度 275 ℃。",
                       "• Unlocked by Blast Power.\n• Requires 100 kg of any High-Strength Alloy and 100 kg of Obsidian.\n• Base collection area 3×3, up to 11×11 for TNT.\n• Stores up to 1,200 kJ and supplies 2 kW.\n• Produces 8 kDTU/s while generating. Base overheat temperature is 275 °C.");
            return stats+TntCollection+Pick(
                "\n• 占地 2×1 格。选中时显示以左侧飞轮为中心的基础范围。超出容量的能量会损失。\n\n自动化\n• 左格接电力输出和启停信号输入。电网断开或收到红色信号时停止发电，仍可收集爆震能。\n• 开机并网后持续消耗储能，电网满电也不例外。\n• 右格的五段电量表显示爆震能储量，每段代表 20%。电池只储存爆震能，无法从电网充电。\n• 右格输出储能信号，默认阈值 50%。\n• 储能低于阈值时输出红色信号，达到阈值时输出绿色信号。",
                "\n• Occupies 2×1 tiles. The highlighted base area is centered on the left flywheel. Excess energy is lost.\n\nAutomation\n• The left tile supplies power and accepts the enable signal. The generator keeps collecting energy when disconnected or stopped by a red signal.\n• While enabled and connected it draws from storage even on a full grid.\n• The battery on the right displays stored blast energy in five 20% bars. It cannot charge from the grid.\n• The right tile outputs the charge signal. The default threshold is 50%.\n• The output is red below the threshold and green at or above it.");
        }
    }
}
