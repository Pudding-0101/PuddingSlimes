using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // GenerateBiomeEntries groups ALL subworlds by the name of their containing directory.
    // Keep BIOMESLIME as the overview and refresh its three existing lists. No world IDs change.
    internal static class DewBook
    {
        // Main, plant and art packages can be delivered independently.
        internal static bool HasCap=>Assets.TryGetPrefab("PuddingGlowcap")!=null && Assets.TryGetPrefab("PuddingGlowcapSeed")!=null;
        internal static bool HasDust=>Assets.TryGetPrefab("PuddingFluoritePowder")!=null;
        internal static bool HasFrost=>ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower("PuddingFrostRock"))!=null;
        internal static bool HasCat=>Species.Lookup("PuddingCatSlime")?.Id=="PuddingCatSlime" && Assets.TryGetPrefab("PuddingCatSlime")!=null;
        internal static string OverviewText(bool cap,bool frost)
        {
            if(cap && frost)return Directory;
            string s=Pick("打印舱位于[Vale]，火箭可前往[Fields]开采资源。","The Printing Pod is in [Vale]. Send rockets to [Fields] for more resources.");
            if(cap)s+=Pick("在[Grotto]寻找发光的菌伞。"," Look for luminous caps in [Grotto].");
            if(frost)s+=Pick("在[Frosting]寻找埋在雪下的糖霜岩。"," Look for sugar-bearing rock beneath the snow of [Frosting].");
            return s;
        }
        internal static string CrusherNote(bool dust,bool frost)
        {
            if(dust && frost)return Notes["RockCrusher"];
            if(dust)return Pick("100 kg [Fluorite]可在 40 秒内磨成 5 kg [FluoritePowder]和 95 kg [Sand]。","Crush 100 kg of [Fluorite] into 5 kg of [FluoritePowder] and 95 kg of [Sand] in 40 seconds.");
            if(frost)return Pick("100 kg [FrostRock]可在 40 秒内磨成 5 kg [Sucrose]和 95 kg [Sand]。","Crush 100 kg of [FrostRock] into 5 kg of [Sucrose] and 95 kg of [Sand] in 40 seconds.");
            return null;
        }
        internal const string Overview="BIOMESLIME";
        internal sealed class Area
        {
            internal readonly string Token,Page,Title,Icon,Intro,Materials,Life;
            internal Area(string token,string page,string title,string icon,string intro,string materials,string life)
            { Token=token; Page=page; Title=title; Icon=icon; Intro=intro; Materials=materials; Life=life; }
        }
        internal static readonly Area[] Areas={
            new Area("Vale","BIOMEPUDDINGVALLEY",Pick("史莱姆湿谷","Slime Vale"),"PuddingBlueSlime",
                Pick("打印舱周围散布着清水潭。沿着水边的蓝绿色岩层挖掘，能找到适合第一批农田的泥土。",
                     "Freshwater pools surround the Printing Pod. Follow the blue-green rock along the banks to find soil for your first farms."),
                Pick("• 潭底和泥土夹层中有[Gelstone]。\n• 它能用于建造，大片岩层中还可能夹着[TinOre]矿脉。\n• 要制作甜点，请收集史莱姆消化食物后留下的[SlimeGel]。",
                     "• [Gelstone] lines the pools and forms seams in the soil.\n• Use it for construction and look for veins of [TinOre] in larger deposits.\n• For desserts, collect the [SlimeGel] left behind after Slimes eat."),
                Pick("• 在打印舱附近的水潭边能遇到[BlueSlime]和[VerdantSlime]。\n• 前往其他湿谷寻找[MossySlime]和[LemonTree]。\n• 谷中还有[Mealwood]、[BubbleberryPlant]、[Dewbell]和[StickyTuberPlant]。",
                     "• Look for [BlueSlime] and [VerdantSlime] near the Printing Pod.\n• Other valleys shelter [MossySlime] and [LemonTree].\n• [Mealwood], [BubbleberryPlant], [Dewbell] and [StickyTuberPlant] also grow in the vale.")),
            new Area("Grotto","BIOMEPUDDINGGLIMMER",Pick("流光洞窟","Glimmer Grotto"),"PuddingGlowcap",
                Pick("洞窟初始温度为 15～30 °C。黏土围住了低处的污染水，菌泥上方点缀着一盏盏发光的菌伞。",
                     "The caves start at 15–30 °C. Clay holds pools of Polluted Water in the hollows, and luminous caps dot the slime beds."),
                Pick("• 蓝紫色的[Fluorite]沿洞壁成片分布，也夹在菌泥和磷矿之间。\n• 把它送往[RockCrusher]，可分离出[FluoritePowder]和[Sand]。",
                     "Violet [Fluorite] lines the cave walls and runs between slime and phosphorite. A [RockCrusher] separates it into [FluoritePowder] and [Sand]."),
                Pick("• [Glowcap]和[FireflySlime]会出现在同一片菌床上，偶尔还有[LightBug]。\n• 一株成熟的荧光菇能照亮脚下的小径，流萤白天蓄光还需要更强的光源。",
                     "• [Glowcap] and [FireflySlime] can share a bed with the occasional [LightBug].\n• A ripe cap lights the path, but the Slimes need more light to charge during the day.")),
            new Area("Frosting","BIOMEPUDDINGFROSTING",Pick("糖霜丘陵","Frosting Hills"),"PuddingCatSlime",
                Pick("这片丘陵的初始温度为 −15～0 °C。开掘时要给融水留出流路。",
                     "The hills start at −15 to 0 °C. Leave room for meltwater when digging through the ice."),
                Pick("花岗岩和冰层间分布着积雪、碎冰和[FrostRock]。把糖霜岩送进[RockCrusher]可提取[Sucrose]。",
                     "Granite and ice surround pockets of snow, crushed ice and [FrostRock]. Process the stone in a [RockCrusher] to extract [Sucrose]."),
                Pick("[CatSlime]常在冰面上歇脚，附近偶尔能找到[Wort]。",
                     "Look for [CatSlime] resting on the ice and the occasional [Wort] nearby."))
        };
        // Only these aliases leave the mod's prefab namespace. Plant seeds and critters
        // use the native SubEntry ID, while custom element pages use their SimHash.
        internal const string FieldPage="BIOMEPUDDINGFIELDS";
        internal static IEnumerable<SlimeField> Fields(){
            foreach(var f in SlimeField.Home)yield return f;
            yield return SlimeField.Mixed;
        }
        internal static string OreNote(SlimeField f){
            var ore=Array.ConvertAll(f.ore,id=>"["+(id.StartsWith("Pudding",StringComparison.Ordinal)?id.Substring(7):id)+"]");
            string where=f==SlimeField.Mixed
                ?SlimeText.Fmt("其他开局启用史莱姆综合矿带混搭后，可在第 {0}～{1} 环寻找。采集含硫海水需要液体货舱。","With Mixed Slime Ore Field mixing enabled on other starts, look in rings {0}–{1}. Bring a Liquid Cargo Tank for Sulfurous Seawater.",f.min,f.max)
                :SlimeText.Fmt("[Dewdrop]开局，位于第 {0}～{1} 环。","On [Dewdrop], look in rings {0}–{1}.",f.min,f.max);
            return where+Pick("可开采"," Harvest ")+string.Join(Pick("、",", "),ore)+Pick("。",".")+FieldCurio.Hint(f);
        }
        internal static readonly Dictionary<string,string[]> Aliases=CreateAliases();
        static Dictionary<string,string[]> CreateAliases()
        {
            var map=new Dictionary<string,string[]>();
            void Add(string token,string id,string label)=>map.Add(token,new[]{id,label});
            Add("Fields",FieldPage,Pick("史莱姆矿带","Slime Ore Fields"));
            Add("Granite","Granite",Pick("花岗岩","Granite"));
            Add("Water","Water",Pick("水","Water"));
            Add("MoltenIron","MoltenIron",Pick("熔融铁","Molten Iron"));
            Add("Magma","Magma",Pick("岩浆","Magma"));
            Add("Diamond","Diamond",Pick("钻石","Diamond"));
            Add("Katairite","Katairite",Pick("深渊晶石","Abyssalite"));
            foreach(var f in Fields())Add(f.id.Substring(7),"BIOME"+f.id.ToUpperInvariant(),Pick(f.cn,f.en));
            Add("Dewdrop",Overview,Pick("凝露星","Dewdrop"));
            foreach(var a in Areas)Add(a.Token,a.Page,a.Title);
            Add("RockCrusher","RockCrusher",Pick("碎石机","Rock Crusher"));
            Add("Sand","Sand",Pick("沙子","Sand"));
            Add("Sucrose","Sucrose",Pick("蔗糖","Sucrose"));
            Add("GlowcapCrown",Goods.Cap,Pick("荧光菇伞","Glowcap Crown"));
            Add("SlimeMold","SlimeMold",Pick("菌泥","Slime"));
            Add("Mealwood","BasicSingleHarvestPlant",Pick("米虱木","Mealwood"));
            Add("Blossom","PrickleFlower",Pick("毛刺花","Bristle Blossom"));
            Add("ValeWastes",SlimeBiomeCards.WastesPage,Pick("凝露星的荒地变种","Dewdrop Wasteland"));
            Add("Sea",SlimeBiomeCards.SeaPage,Pick("硫磺海","Sulfur Sea"));
            Add("LightBug","LightBug",Pick("发光虫","Shine Bug"));
            Add("Wort","ColdBreather",Pick("冰息萝卜","Wheezewort"));
            Add("Sweetle","DivergentBeetle",Pick("甜素甲虫","Sweetle"));
            Add("Grubfruit","WormPlant",Pick("虫果芽","Grubfruit Plant"));
            Add("Vent","GeyserGeneric_"+TitaniumVent.Id,Pick("钛氮喷孔","Titanium-Nitrogen Vent"));
            return map;
        }
        internal static string Token(string key)
        {
            if(key=="SulfurSeawater")return ValeChemBook.Link(Dewdrop.SeaWater);
            if(!Aliases.TryGetValue(key,out var target))return SlimeBook.Link("Pudding"+key);
            string id=CodexCache.FormatLinkID(target[0]);
            // These entries are generated after materials. Their IDs are stable even before publication.
            if(!id.StartsWith("BIOME",StringComparison.Ordinal) && key!="Vent" &&
                (CodexCache.entries==null || (!CodexCache.entries.ContainsKey(id) && CodexCache.FindSubEntry(id)==null)))return target[1];
            return STRINGS.UI.FormatAsLink(target[1],id);
        }
        internal static readonly string Directory=Pick(
            "从[Vale]的水潭出发，沿菌床寻找[Grotto]，或到[Frosting]开采积雪下的糖霜岩。乘火箭可前往[Fields]。",
            "Follow the slime beds from [Vale] to [Grotto], or mine beneath the snow in [Frosting]. Visit [Fields] by rocket.");
        internal static readonly Dictionary<string,string> Notes=new Dictionary<string,string>{
            {SuperGrid.WireId,Pick(
                "• 每格消耗 10 kg [TitaniumNitride]和 1 kg 橡胶或塑料。可穿墙，无装饰度惩罚。\n• 常温下额定负载 100 kW。跨线请用[SuperBridge]。混接低额定线路时，用[SuperTransformer]隔开支路。",
                "• Each segment takes 10 kg of [TitaniumNitride] and 1 kg of Rubber or Plastic. Runs through walls without a Decor penalty.\n• Rated for 100 kW at room temperature. Cross circuits with a [SuperBridge]. Use a [SuperTransformer] to isolate lower-rated branches.")},
            {SuperGrid.BridgeId,Pick(
                "• 每座消耗 20 kg [TitaniumNitride]和 2 kg 橡胶或塑料。\n• 连接两端的[SuperWire]，不接通中间线路。额定负载 100 kW，整条电路的上限取决于最弱的电线或电线桥。",
                "• Requires 20 kg of [TitaniumNitride] and 2 kg of Rubber or Plastic.\n• Connects [SuperWire] at both ends and skips the middle tile. Rated for 100 kW. The weakest wire or bridge limits the whole circuit.")},
            {SuperGrid.TransformerId,Pick(
                "• 每台消耗 200 kg [TitaniumNitride]和 20 kg 橡胶或塑料。上端输入，下端输出。\n• 输出上限为 0.1～100 kW，默认 2 kW。每台单独设置，步长 0.1 kW。\n• 下游使用普通电线时建议设为 1 kW。多个电源并联时，总输出可能超过支路上限。",
                "• Requires 200 kg of [TitaniumNitride] and 20 kg of Rubber or Plastic. Input at the top, output at the bottom.\n• Set each limit in 0.1 kW steps from 0.1 to 100 kW. Defaults to 2 kW.\n• Use 1 kW for a standard Wire branch. Multiple sources can exceed the branch rating.")},
            {"PuddingGlowcap",Pick(
                "• 在[Grotto]采集[GlowcapSeed]，为每株留出 1×2 格。\n• 适温为 15～30 °C，气压至少 150 克，可在氧气、污染氧或二氧化碳中生长。\n• 人工种植时，每周期消耗 4 kg [SlimeMold]，每 7.5 周期收获一份[GlowcapCrown]。\n• 成熟且未萎蔫时提供 200 勒克斯，半径 2 格。\n• 采收或萎蔫后熄灭。",
                "• Collect [GlowcapSeed] in [Grotto].\n• Allow 1×2 tiles per plant at 15–30 °C with at least 150 g of Oxygen, Polluted Oxygen or Carbon Dioxide per tile.\n• A farmed plant uses 4 kg of [SlimeMold] per cycle and yields one [GlowcapCrown] every 7.5 cycles.\n• A ripe cap provides 200 lux within two tiles until it wilts or is harvested.")},
            {"PuddingGlowcapSeed",Pick(
                "采收[Glowcap]时有机会取得孢子。可在[Grotto]找到野生植株。种下后，菌伞要等到成熟才会发光。",
                "Harvest a [Glowcap] for a chance to collect spores. Wild plants grow in [Grotto]. New caps only light up once they mature.")},
            {Goods.Cap,Pick("采收[Grotto]中成熟的[Glowcap]即可获得荧光菇伞。",
                "Harvest a ripe [Glowcap] in [Grotto] to collect its crown.")},
            {"RockCrusher",Pick("• 每批用时 40 秒。\n• 100 kg [Fluorite]可筛出 5 kg [FluoritePowder]，100 kg [FrostRock]可筛出 5 kg [Sucrose]。\n• 两种配方各留下 95 kg [Sand]。",
                "• Each batch takes 40 seconds. Process 100 kg of [Fluorite] for 5 kg of [FluoritePowder], or 100 kg of [FrostRock] for 5 kg of [Sucrose].\n• Each batch also yields 95 kg of [Sand].")},
            {"GeyserGeneric_"+TitaniumVent.Id,Pick("• 将[Nitrogen]冷凝为[LiquidNitrogen]。\n• 喷出的[TitaniumGas]先凝结为[MoltenTitanium]，继续冷却可回收[Titanium]。",
                "Cool [Nitrogen] into [LiquidNitrogen]. Condense [TitaniumGas] into [MoltenTitanium], then cool it further to recover [Titanium].")},
            {KilnConfig.ID,Pick(
                "• 研究蛮力精炼后，投入 100 kg 陶瓷、50 kg [SlimeGel]和 25 kg 可用燃料，40 秒烧成 100 kg [GelCeramic]。\n• 一批即可满足一座固态氧化剂舱的隔热材料需求。",
                "• Research Brute-Force Refinement. Fire 100 kg of Ceramic, 50 kg of [SlimeGel] and 25 kg of compatible fuel for 40 s to make 100 kg of [GelCeramic].\n• One batch insulates one Solid Oxidizer Tank.")},
            {MetalRefineryConfig.ID,Pick(
                "• 研究熔炼后可建造。以下配方每批 40 秒。\n• 制取 10 kg [MetalAdhesive]需 10 kg 石灰，再选 10 kg [RefinedGel]或 30 kg [PoorGel]。\n• 两种配方的产物通用。\n• 以下两种合金每批另加 10 kg [MetalAdhesive]。\n• 50 kg 钢与 40 kg 精炼合金凝胶可炼出 60 kg [MemorySteel]。\n• 40 kg 钢、40 kg 钨和 20 kg [RefinedGel]可炼出 100 kg [TungstenSteel]。",
                "• Research Smelting. Each recipe takes 40 s.\n• For 10 kg of [MetalAdhesive], combine 10 kg of Lime with either 10 kg of [RefinedGel] or 30 kg of [PoorGel].\n• Both recipes produce the same flux.\n• Both alloys require 10 kg of [MetalAdhesive] per batch.\n• Add 50 kg of Steel and 40 kg of refined gel for 60 kg of [MemorySteel], or 40 kg of Steel, 40 kg of Tungsten and 20 kg of [RefinedGel] for 100 kg of [TungstenSteel].")},
            {SupermaterialRefineryConfig.ID,Pick(
                "• 研究催化剂解锁分子熔炉，再完成皇家冶金。\n• 每批 [RoyalAlloy]需 2,000 kg 导热质、100 kg 异构树脂、500 kg 钻石、300 kg [MetalAdhesive]、10 枚[SteelCore]（100 kg）和 1 枚[RainbowCore]（10 kg）。\n• 基础工时 120 秒，产出 3,000 kg。\n• 先在金属精炼器备好 30 批熔剂。",
                "• Research Catalytics to unlock the forge, then complete Royal Metallurgy.\n• Each batch of [RoyalAlloy] takes 2,000 kg of Thermium, 100 kg of Isoresin, 500 kg of Diamond, 300 kg of [MetalAdhesive], 10 [SteelCore] units (100 kg) and 1 [RainbowCore] (10 kg).\n• Base time is 120 s for 3,000 kg. Prepare 30 batches of flux at the Metal Refinery first.")},
            {"MicrobeMusher",Pick(
                "• 右下白口是可选的液体输入口。接上液管后，按订单接收清水或粘蛋白，复制人停止搬运这两种液体。断开液管即可恢复人工送料。\n• 订单不需要的液体会留在管内。若供液停滞，请检查白口处的液体是否符合订单。\n• 40 kg [SlimeGel]和 5 kg [Water]可制成 1 份[SlimeJelly]，基础工时 15 秒。\n• 40 kg [TenderGel]、1 kg [Tin]和 5 kg [Water]可制成 1 份[TenderCan]，基础工时 30 秒。",
                "• The white inlet at the bottom right is optional. Connect a pipe to supply Water or Mucin as ordered. Duplicants stop delivering both liquids until the pipe is disconnected.\n• Unneeded liquids stay in the pipe. If flow stops, check that the liquid at the inlet matches the order.\n• Press 40 kg of [SlimeGel] and 5 kg of [Water] into one [SlimeJelly] in 15 s.\n• Combine 40 kg of [TenderGel], 1 kg of [Tin] and 5 kg of [Water] for one [TenderCan] in 30 s.")},
            {"CookingStation",Pick(
                "研究食物制备后解锁。\n• [BerryJelly]（40 秒）　1 份[SlimeJelly] ＋ 1 串[Bubbleberry]。\n• [SlimeGummy]（40 秒）　40 kg [SlimeGel] ＋ 2 kg [Sucrose]。\n• [PlainCustard]（40 秒）　10 kg 咸乳、2 kg 蔗糖、1 份生蛋和 1 粒冰霜麦粒。\n• [AmberBerries]（20 秒）　1 串[Bubbleberry] ＋ 5 kg [CaramelGel]。\n• 煎蘑菇　1 份[GlowcapCrown]。",
                "Unlocked by Meal Preparation.\n• [BerryJelly] (40 s)    1 [SlimeJelly] + 1 [Bubbleberry] cluster.\n• [SlimeGummy] (40 s)    40 kg of [SlimeGel] + 2 kg of [Sucrose].\n• [PlainCustard] (40 s)    10 kg of Brackene, 2 kg of Sucrose, one Raw Egg and one Sleet Wheat Grain.\n• [AmberBerries] (20 s)    1 [Bubbleberry] cluster + 5 kg of [CaramelGel].\n• Fried Mushroom    1 [GlowcapCrown].")},
            {"GourmetCookingStation",Pick(
                "• 研究美食制备后可建造。\n• 用 1 份[BerryJelly]、3 粒冰霜麦粒、1 颗火椒粒、1 串[Bubbleberry]、2 颗[PeeledLemon]、1 个虫果和 2 kg [Sucrose]制作 1 份[RainbowJelly]，需 50 秒。\n• 用 1 份[PlainCustard]、5 kg [CaramelGel]和 1 g 食盐制作 1 份[CaramelCustard]，需 30 秒。\n• 用 1 份[CoconutMeat]、1 个[CoconutShell]和 5 kg [CaramelGel]烤制[CaramelCoconutCup]也需 30 秒。",
                "• Research Gourmet Meal Preparation.\n• Make one [RainbowJelly] in 50 s with one [BerryJelly], 3 Sleet Wheat Grains, one Pincha Peppernut, one [Bubbleberry] cluster, 2 [PeeledLemon]s, one Grubfruit and 2 kg of [Sucrose].\n• One [PlainCustard], 5 kg of [CaramelGel] and 1 g of Table Salt make one [CaramelCustard] in 30 s.\n• One serving of [CoconutMeat], one [CoconutShell] and 5 kg of [CaramelGel] make one [CaramelCoconutCup] in 30 s.")},
            {"EggCracker",SlimeText.Fmt("• 研究食物制备后可建造。打破一枚史莱姆蛋或晶体需 5 秒，产出 {0} kg 生蛋和 {1} kg [SlimeGel]。\n• [PuddingSlimeCrystal]产出的凝胶为[CaramelGel]。失活时产出相同。\n• 要留种的蛋可存入[Nursery]。",
                              "• Research Meal Preparation. Cracking a Slime Egg or Crystal takes 5 s and yields {0} kg of Raw Egg and {1} kg of [SlimeGel].\n• A [PuddingSlimeCrystal] yields [CaramelGel] instead of regular gel.\n• Loss of viability yields the same products.\n• Store eggs reserved for breeding in a [Nursery].",Rules.RawEggKg,Rules.EggGelKg)},
            {BigButtonConfig.ID,Pick(
                "• 研究养殖后，将按钮接到有用电需求或有未充满电池的电路。\n• 白天空闲的成年[LightningSlime]每次踩踏最多以 400 瓦发电 2 秒。牧民呼叫时优先接受照料。\n• 每踩满 100 次，就要给未满的[LightningRod]充能一次，才能继续踩踏。\n• 清晨储能低于 85% 时，当天不踩按钮。夜间靠通电的电线补充储能。",
                "• Research Ranching and connect a load or a partially charged battery.\n• During the day an adult [LightningSlime] supplies 400 W for up to 2 seconds per press. A Rancher's call takes priority.\n• After 100 presses it must transfer its charge to a [LightningRod] with room before pressing again.\n• Below 85% charge at dawn, it skips the day. Leave a live wire within reach for overnight charging.")},
            {LightningRodConfig.ID,Pick(
                "• 研究养殖后解锁。无需电力。底格为放电输入口，顶格为储满输出口。储能达到 10 次时输出绿色，少于 10 次时输出红色。\n\n储能\n• [LightningSlime]踩满 100 次[BigButton]后，会在白天寻找最近可达且未满的引雷针。\n• 每次充能用时 2 秒，点亮一格指示灯，最多储存 10 次。充能中断时，史莱姆保留电荷。\n\n自动放电\n• 每次红转绿消耗 1 次储能。持续绿色不会连发，空针不保留信号。\n• 放电时，半径 4 格内所有普通[PopSlime]都会转化为闪电苦力怕史莱姆。墙体阻挡放电，不造成伤害。\n• 同一次放电还会充满 4 格内最近的一节[BioBattery]。可放在地面或储物箱中，已被预订的电池不会被选中。\n• 没有目标也会消耗 1 次。选中可查看范围和剩余次数。\n• 带电幼体长大后仍然带电，后代不继承。",
                "• Research Ranching to unlock. No power required. The bottom input triggers discharge. The top output sends green at 10 charges and red below 10.\n\nStorage\n• After 100 presses of a [BigButton], a [LightningSlime] seeks the nearest reachable rod with space during the day.\n• Each 2 s transfer lights one of 10 indicators. An interrupted Slime keeps its charge.\n\nDischarge\n• Switching from red to green spends one charge. Holding green does not repeat. Empty rods discard signals.\n• All ordinary [PopSlime]s within 4 tiles turn into Lightning Creeper Slimes. Walls block the harmless discharge.\n• The same pulse fills the nearest [BioBattery] within 4 tiles, on the ground or in storage. Reserved cells are skipped.\n• A pulse uses one charge even without targets. Select the rod to check its range and remaining charges.\n• Charged hatchlings keep their charge as adults. Offspring do not inherit it.")},
            {BionicParts.Ruin,Pick(
                "• 派复制人修复富钛星上的组构仪，取得[SlimeAssembler]图纸。\n• 接通 480 瓦电源，选择要组装的机体。修复后可由复制人或[BionicIV]操作。\n• 离开前翻找附近的[FossilLocker]，带回闪电史莱姆种源。制作[BioBattery]需要[LightningCore]。",
                "• Have a Duplicant repair the machine on the Titanium Asteroid to recover the [SlimeAssembler] plans.\n• Connect 480 W and choose a chassis. A Duplicant or [BionicIV] can operate the repaired machine.\n• Search the nearby [FossilLocker] to start a Lightning Slime population. Each [BioBattery] needs a [LightningCore].")},
            {FossilLockerConfig.ID,Pick(
                "• 柜子就在富钛星的[DerelictAssembler]旁。派复制人翻找可取出 1 枚[FossilEgg]。先拆柜子会损失这枚蛋。\n• 复苏需要 50 kg [SlimeGel]和 100 kg [Water]。用[Dish]需 600 秒，用[AdvancedDish]需 300 秒。\n• 取出[LightningSlimeCrystal]后还需孵化。",
                "• Have a Duplicant search the locker beside the [DerelictAssembler] on the Titanium Asteroid for 1 [FossilEgg]. Dismantling the locker first destroys the egg.\n• Add 50 kg of [SlimeGel] and 100 kg of [Water]. Revival takes 600 s in a [Dish] or 300 s in an [AdvancedDish].\n• The resulting [LightningSlimeCrystal] still needs to hatch.")},
            {"PuddingSlimeWorkbench",Pick(
                "研究熔炼并接通 120 瓦电源。复制人按操作优先级接单。[BionicIV]开启「操作」后也能接单。机械属性影响速度。照亮工作格可提高 15% 效率。\n\n[Biochip]　每枚 15 秒\n• [Titanium] 0.75 kg、[TungstenSteel] 0.25 kg、[Flux] 0.5 kg、瓶装[Nitrogen] 1 kg。\n• 助焊剂去除氧化物，氮气保护焊点。复制人或中级及以上机体可送瓶，气管和室内气体无法供料。\n• 每枚可分配 10 点属性，不改变移速或工种权限。\n\n[BioBattery]　每节 20 秒\n• 20 kg 钛、1 枚[LightningCore]（10 kg）和 10 kg [Flux]。无需氮气。",
                "Research Smelting and connect 120 W. Duplicants follow Operating priority. A [BionicIV] can also take orders with Operating enabled. Machinery affects speed. Lighting the work tile adds 15% efficiency.\n\n[Biochip] · 15 s each\n• 0.75 kg of [Titanium], 0.25 kg of [TungstenSteel], 0.5 kg of [Flux] and 1 kg of bottled [Nitrogen].\n• Flux removes oxides and nitrogen protects the joint. Duplicants and units of Mk II or higher can deliver bottles. Pipes and ambient gas cannot supply the bench.\n• Each chip grants 10 points. Speed and job access stay fixed.\n\n[BioBattery] · 20 s each\n• 20 kg of Titanium, 1 [LightningCore] (10 kg) and 10 kg of [Flux]. No nitrogen required.")},
            {"PuddingSlimeAssembler",Pick(
                "修复[DerelictAssembler]取得图纸，图纸归入动物控制。接通 480 瓦电源，备好[BionicStation]。复制人按操作优先级接单。[BionicIV]开启「操作」后也能接单。机械属性影响速度。照亮工作格可提高 15% 效率。\n\n每台用 1 枚对应核心（10 kg），无需[Biochip]。\n• [BionicI]　[BasicCore]、1 节[BioBattery]。60 秒，占 1 点负载。\n• [BionicII]　[MidCore]、2 节电池。120 秒，占 2 点负载。\n• [BionicIII]　[HighCore]、3 节电池。180 秒，占 3 点负载。\n• [BionicIV]　[RainbowCore]、4 节电池。240 秒，占 6 点负载。\n\n初级另需 100 kg [Titanium]、50 kg [SlimeGel]、50 kg 塑料和 5 kg 玻璃。这四项用量中级翻倍，高级为初级的 4 倍。\n皇家机体另需 600 kg [Titanium]、200 kg [RoyalAlloy]、200 kg 塑料、100 kg [RoyalGel]和 40 kg 玻璃，无需普通史莱姆凝胶。\n所有星球共享 20 点负载。下单时预留，取消订单或拆毁机体后释放。",
                "Repair the [DerelictAssembler] to recover the plans under Animal Control. Connect 480 W and prepare a [BionicStation]. Duplicants follow Operating priority. A [BionicIV] can also take orders with Operating enabled. Machinery affects speed. Lighting the work tile adds 15% efficiency.\n\nEach chassis uses one matching core (10 kg). No [Biochip] required.\n• [BionicI] — 1 [BasicCore], 1 [BioBattery] · 60 s · 1 load point.\n• [BionicII] — 1 [MidCore], 2 batteries · 120 s · 2 load points.\n• [BionicIII] — 1 [HighCore], 3 batteries · 180 s · 3 load points.\n• [BionicIV] — 1 [RainbowCore], 4 batteries · 240 s · 6 load points.\n\nMk I also needs 100 kg of [Titanium], 50 kg of [SlimeGel], 50 kg of Plastic and 5 kg of Glass. Double these four amounts for Mk II and quadruple them for Mk III.\nFor the Royal chassis, add 600 kg of [Titanium], 200 kg of [RoyalAlloy], 200 kg of Plastic, 100 kg of [RoyalGel] and 40 kg of Glass. No ordinary Slime Gel is needed.\nAll worlds share 20 load points. Orders reserve points immediately. Cancel an order or dismantle a unit to free them.")},
            {"PuddingBionicStation",Pick(
                "研究扩音器后可建造。富钛星残骸开局可派复制人查阅应急技术档案库，提前取得蓝图。\n\n怎样分配机体？\n• 在「配置」页选择由[SlimeAssembler]等设备组装的机体。每站最多 3 只，每只只能绑定一站，未绑定时不接任务。\n• 左侧充电，右侧储物。保持底格畅通，左右各留一格排队。\n\n能去多远？\n以左下角基座为中心，基座为第 0 行，站顶为第 +1 行。\n• [BionicI]　左右各 15 格，上下各 2 格。\n• [BionicII]　左右各 20 格，上下各 5 格。\n• [BionicIII]　左右各 20 格，上下各 10 格。\n• [BionicIV]　左右各 40 格，上下各 20 格。\n\n怎样收集物品？\n• 在「储存」页勾选物品。机体按供应优先级收集范围内可达的地面物品，包括收获物和种子。取消勾选会保留库存。\n• 储量上限 10,000 kg。平时满载即返站。断电仍可卸货，仓满仍可充电。\n• 整批货物放不下且无需充电时，机体会在站旁休眠，等复制人或自动清扫器腾出空间。\n\n何时充电？\n• 电量低于 20% 时必须返站，空闲时低于 90% 也会返站。一次充一只，充电时用电 1,200 瓦，充满或空闲时停止用电。\n• 排队时机体会跺脚，耗电与待机相同。初级、中级、高级和皇家机体分别为 2、2.4、3 和 3.6 瓦。\n• 黄色警报（!!）不打断充电和排队。红色警报下，开机的机体只要还有电，就会离站执行可达且已启用的任务，即使电量低于 20%。",
                "Research Acoustics to build this station. On the Titanium Remnant, a Duplicant can recover the plans early from the Emergency Research Archive.\n\nHow do I assign units?\n• Select units built at a [SlimeAssembler] or its repaired counterpart in Config. Each station supports 3 units. Each unit needs one assigned station to work.\n• The left bay charges units. The right locker stores cargo. Keep the base accessible and leave one tile clear on each side for the queue.\n\nHow far can they go?\nMeasure from the lower-left bay. Its base is row 0 and the top is row +1.\n• [BionicI] — 15 tiles each way horizontally, 2 up and down.\n• [BionicII] — 20 tiles each way horizontally, 5 up and down.\n• [BionicIII] — 20 tiles each way horizontally, 10 up and down.\n• [BionicIV] — 40 tiles each way horizontally, 20 up and down.\n\nHow do I collect items?\n• Select items in Storage. Units collect reachable loose items in range, including crops and seeds, at their Supply priority. Clearing a selection keeps existing stock.\n• Capacity is 10,000 kg. Full units normally return to unload. They can unload without power and charge with a full locker.\n• If a whole load won't fit and the unit needs no charge, it sleeps nearby until Duplicants or Auto-Sweepers make room.\n\nWhen do they recharge?\n• Units return below 20% charge or when idle below 90%. The station charges one at a time at 1,200 W. It draws no power when full or idle.\n• Waiting units tap their feet and draw idle power. Mk I, Mk II, Mk III and Royal units draw 2, 2.4, 3 and 3.6 W, respectively.\n• Yellow Alert (!!) leaves charging and queues intact. During Red Alert, powered-on units with any charge leave for reachable, enabled jobs even below 20%.")},
            {"PuddingNursery",Pick(
                "• 研究皇家生物技术后可建造。\n• 首次注入 100 kg [RoyalGel]，接通 480 瓦电源，再用储存筛选器选择蛋或晶体，最多容纳 100 枚。\n• 运行时暂停孵化和活性衰减。断电或自动化信号停机后，按普通储存规则损失活性。\n• 柜内的蛋仍占牧场空间，建议放在牧场外。",
                "• Research Royal Biotechnology. Supply an initial 100 kg of [RoyalGel] and 480 W, then use the storage filter to select up to 100 eggs or crystals.\n• Operation pauses incubation and viability loss.\n• Loss of power or an Automation shutdown restores normal storage penalties.\n• Eggs still count toward crowding, so place the nursery outside the Stable.")},
            {"PuddingRoyalLab",Pick(
                "公主与皇后团圆后解锁皇族知识，即可建造研究台。选择需要皇族研究点的科技，接通 480 瓦电源，安排具备高级研究技能的复制人，或将[BionicIV]的研究优先级设为 1 以上。\n每点皇族研究消耗 5 kg [RoyalGel]，基础用时 60 秒。给皇族成员喂食[RainbowJelly]可获得凝胶。",
                "• Reuniting the Princess and Queen unlocks Royal Knowledge and this station.\n• Select a technology that needs Royal Research, supply 480 W and assign a Duplicant with Advanced Research or a [BionicIV] with research priority set to 1 or higher.\n• Each point costs 5 kg of [RoyalGel] and takes 60 s at base speed.\n• Feed [RainbowJelly] to the royal family to obtain more gel.")},
            {TradeStationConfig.ID,Pick(
                "• 研究扩音器后，在「配置」中选择交易。\n• 左上液管接收精华原浆和酒，右上运输轨道接收结晶、藏品和食物。\n• 未连接对应管线时，复制人会按订单送货。\n• 连续出售会重复收取同一种、同一品质的货物，直到取消。\n• 藏品按件出售。圣诞帽每顶 100 点，办公马克杯每个 300 点。\n• 仅收购本模组品质 +3 及以上的成品食物，按份计价。\n• 焦糖布丁 60 点、普通布丁 36 点、缤纷果冻 80 点、鲜嫩罐头 30 点。\n• 琥珀糖莓 24 点、焦糖烤椰盏 32 点、柠檬椰露 4 点、缤纷果饮 6 点。\n• 可选择单次出售，保留其余库存。\n• 矿带稀有藏品可用工艺品运输舱带回。\n• 史莱姆手办、水晶雕花酒杯、皇家凝胶珠宝、珍品葡萄酒礼盒每件分别值 360、480、800、600 点。\n• 精华原浆和结晶每份 10 kg。\n• Ⅰ、Ⅱ、Ⅲ 级原浆分别值 60、120、240 贸易点。\n• 按劣质、普通、精良、完美排序，史莱姆结晶分别值 20、30、45、65 点，皇家结晶分别值 50、75、110、160 点。\n• 酒按品种和等级分开出售，每份 10 kg。\n• 封桶后不满 50 周期均按普通价出售。\n• 满 50 周期转为珍品窖藏，售价固定为普通酒的 3 倍。\n• 每款酒的价格见对应的酒类条目。\n• 所有贸易站共用余额。商店常售 17 种物资。\n• 只需研究解锁对应建筑，无需建造。\n• 选中未解锁的商品可查看所需科技。\n• 原料按份出售。\n• 沙子 100 kg / 50 点、藻类 50 kg / 100 点、煤炭 100 kg / 100 点、磷矿 50 kg / 100 点。\n• 矿石每份 100 kg。研究碎石机后，铜矿、钴矿与锡矿每份 120 点，铁矿每份 200 点，金汞齐与铝矿每份 600 点。\n• 研究金属精炼器后，黑钨矿与钛矿每份 800 点。\n• 拖动列表右侧滑块或使用滚轮查看。\n• 工业辅料按份出售。\n• 玻璃 25 kg / 250 点、精炼碳 20 kg / 200 点、石灰 10 kg / 400 点、漂白石 10 kg / 150 点、钻石 10 kg / 500 点。\n• 玻璃需解锁玻璃熔炉，钻石需解锁钻石压机。\n• 输入购买份数即可查看总重量和总价。\n• 「最大」按余额和单堆重量上限计算，点击「购买」才下单。\n• 购买次数不限，货物落在站旁。\n• 每周期刷新种子、材料和史莱姆蛋易货单各 3 份，共 9 份，全星群每单限成交一次。\n• 用右上轨道或人工交货。取消或过期时退回已交付的货物。\n• 种子同组一换一。史莱姆蛋同阶一换一，收齐一阶的全部晶体后解锁该阶。\n• 初阶最迟在第 25 周期开放。布丁属于究极阶。\n• 碎石机解锁基础矿石和模组矿物易货，金属精炼器解锁精炼金属和稀有矿石。\n• 基础矿石及对应精炼金属每单分别为铜、钴、锡 500 kg，铁 300 kg，金、铝 100 kg。\n• 铀矿另需铀素离心机。曾获得钢并解锁两台精炼设备后，可能收到 1,000 kg 钢与 100 kg 铀矿互换的报价。\n• 「点数商店」的「典藏」出售[BottledCluster]，全星群限购一件。\n• 成功交付后解锁「买下整个宇宙！」。\n• 每笔交易用时 3 秒，结算时耗电 120 W。\n• 停电暂停，恢复供电后继续。",
                "• Research Acoustics and choose a trade in Config.\n• Slurry and wine enter through the top left pipe and crystals, collectibles and food through the top right rail.\n• Duplicants supply disconnected inputs.\n• Repeat sales request the same item and quality until cancelled.\n• Collectibles sell individually. A Santa Hat earns 100 credits and an Office Mug earns 300.\n• Only finished dishes from this mod with quality +3 or higher are accepted. Prices are per serving.\n• Caramel Pudding 60, Plain Pudding 36, Rainbow Jelly 80, Canned Tender Gel 30.\n• Amber Berries 24, Caramel Coconut Cup 32, Lemon Coconut Dew 4, Fruit Punch 6.\n• Sell once to keep the rest of your stock.\n• Bring rare collectibles back from Slime ore fields in an Artifact Transport Module.\n• Slime Figurines sell for 360 credits, Engraved Crystal Goblets for 480, Royal Gel Pendants for 800 and Vintage Wine Gift Boxes for 600.\n• Slurry and crystals sell in 10 kg lots.\n• Grade I, II and III slurry earns 60, 120 and 240 credits respectively.\n• In ascending quality order, Slime Crystals earn 20, 30, 45 or 65 credits and Royal Crystals earn 50, 75, 110 or 160.\n• Sell 10 kg of a single wine and grade.\n• Early draws sell at base price. After 50 sealed cycles, Cellar Reserve sells for three times the base price.\n• See each wine entry for its price.\n• All posts share credits. The shop stocks 17 goods.\n• Research the building on a locked card to buy that item.\n• Construction is optional.\n• Supplies per lot include Sand 100 kg / 50 credits, Algae 50 kg / 100 credits, Coal 100 kg / 100 credits, Phosphorite 50 kg / 100 credits.\n• Ores come in 100 kg lots. The Rock Crusher unlocks Copper, Cobalt and Tin Ores at 120 credits each, Iron Ore at 200, and Gold Amalgam and Aluminum Ore at 600.\n• The Metal Refinery unlocks Wolframite and Titanium Ore at 800 credits each.\n• Drag the scrollbar or use the mouse wheel to browse.\n• Industrial goods per lot include Glass 25 kg / 250 credits, Refined Carbon 20 kg / 200 credits, Lime 10 kg / 400 credits, Bleach Stone 10 kg / 150 credits, Diamond 10 kg / 500 credits.\n• Glass requires the Glass Forge and Diamond requires the Diamond Press.\n• Enter a lot count to see total mass and price.\n• Max uses your balance and the stack limit. Click Buy to order.\n• Orders are unlimited and goods drop beside the post.\n• Each cycle brings 9 deals, 3 each for seeds, materials and Slime eggs. Each deal can be filled once per cluster.\n• Deliver by rail or by hand. Cancellation or expiry returns delivered cargo.\n• Seeds within a group and Slime eggs within a tier trade one for one.\n• Discover every crystal in a tier to unlock it.\n• The first tier also opens on cycle 25.\n• Pudding is in the ultimate tier.\n• The Rock Crusher unlocks basic ores and mod minerals.\n• The Metal Refinery unlocks refined metals and rare ores.\n• Basic ore and metal lots are 500 kg for copper, cobalt or tin, 300 kg for iron and 100 kg for gold or aluminum.\n• Uranium Ore also requires the Uranium Centrifuge.\n• Discover Steel and research both machines for a chance to exchange 1,000 kg of Steel for 100 kg of Uranium Ore or vice versa.\n• Shop → Collection offers [BottledCluster] once per cluster.\n• Delivery unlocks Buy the Whole Universe!\n• Settlement takes 3 seconds at 120 W and pauses without power.")},
            {StarGateConfig.ID,Pick(
                "• 不同星球各建一座，频道设为相同的 1–99。0 为关闭，第三座同频道传送门会暂停整组。\n• 两端各充能 5 秒。每端功率为 4 千瓦加星图距离每格 1 千瓦。分配复制人后，复制人自行前来。\n• 「是否启用动物输送」默认关闭。在「动物」页勾选本端允许送出的种类，开启后自动传送门内符合条件的小动物，每次一只。留空则不输送动物。复制人优先。\n• 复制人和小动物每次成功传送后，两端共用 60 秒冷却。冷却期间可以充能。请先保证出口有地板、空间和合适的生存环境。\n• 防止回传：接收门会记住每只刚到达的小动物，记录随存档保存。只要它留在这座门的 5×4 格范围内，即使冷却结束也不会被送回。同种的其他小动物不受影响。\n• 小动物离开门区再进入后，若符合筛选条件，便可能被送回。要单向输送，请关闭接收端的动物输送，或在接收端取消勾选该种类。",
                "• Match channels 1–99 on two asteroids. Zero disables a portal. A third portal on that channel pauses the group.\n• Each end charges for 5 s at 4 kW plus 1 kW per starmap hex. Assigned Duplicants walk here and have priority.\n• Enable Animal Transport is off by default. Select outgoing types in Critters, then enable transport to send one eligible critter at a time. An empty selection sends none.\n• After each Duplicant or critter transfer, both ends share a 60 s cooldown. Charging continues during cooldown. Provide a clear exit, flooring and a safe environment.\n• Return protection tracks each arriving critter individually and persists through saves. While the critter stays inside the receiving portal’s 5×4 area, it cannot be sent back, even after cooldown. Others of the same type are unaffected.\n• A critter that leaves and re-enters can be sent back if it matches the filter. For one-way travel, disable animal transport at the receiving end or uncheck that type there.")},
            {StarFreightConfig.ID,Pick(
                "• 两个星球各选相同频道。物流频道与人员传送门互不影响。每端发送时消耗 2 千瓦加星图距离每格 0.5 千瓦，三路共用功率。\n• 上层气管、中层液管、下层轨道。白口进，另一端绿口出。两端均可同时发送和接收。\n• 接收口堵塞时仅暂停对应线路，断电或断开配对时货物留在原管道内。",
                "• Match channels on two asteroids. Freight channels are independent of passenger portals. Each sending end draws 2 kW plus 0.5 kW per starmap hex, shared by all three lines.\n• Gas above, liquid in the middle, rail below. White inputs feed green outputs at the far end. Both ends can send and receive together.\n• A blockage pauses only its own line. Packets remain in place if power or pairing is lost.")},
            {"PuddingInterstellarPhone",Pick(
                "• 研究动物控制后可建造。电话亭可充当畜舍的养殖设施。\n• 先检查坠毁卫星，救出公主并驯养她。\n• 用[RainbowJelly]喂养她，将核心放在她能走到的地面上。\n• 她每口吃 1 kg，每周期最多吃 10 kg，相当于 1 枚完整核心。\n• 闪电核心不能送给她。\n• 好感度达到 100 后，剧情公主会到通电的电话亭求助。\n• 接通 120 瓦电源，由具备小动物养殖 I 的牧民按养殖优先级接单。\n• 通话基础用时 40 秒。皇后抵达后，派复制人检查失效卫星。",
                "• Research Animal Control. The booth counts as a ranching building in a Stable.\n• Inspect the crashed satellite, rescue the Princess and tame her.\n• Feed her [RainbowJelly] and leave cores on reachable ground.\n• She eats 1 kg per bite, up to 10 kg per cycle, the weight of one full Core.\n• She does not accept Lightning Cores.\n• At 100 Affinity the story Princess seeks a powered booth. Supply 120 W.\n• A Duplicant with Critter Ranching I takes the call according to Ranching priority.\n• The call takes 40 s at base speed.\n• Once the Queen arrives, send a Duplicant to inspect the derelict satellite.")},
            {"PuddingDish",Pick(
                "• 解锁　动物控制。用电 120 W。\n• 操作　需要小动物养殖 I，按操作优先级派工。畜牧属性影响工时，工作格照明可提效 15%。\n\n诱变饲料（60 秒）\n每批 5 份，每份 1 kg。喂给对应亲代可提高变种概率。\n• 1 枚[BasicCore]（10 kg）加 2 份芦苇纤维制成[FiberFeed]，或加 50 kg 指定精炼金属制成[MetalFeed]。\n• 1 枚[MidCore]（10 kg）加 50 kg 塑料制成[PlasticFeed]，或加 50 kg [RefinedGel]制成[SteelFeed]。\n\n复苏（600 秒）\n• 1 枚[FossilEgg] ＋ 50 kg [SlimeGel] ＋ 100 kg [Water] → 1 枚[LightningSlimeCrystal]。\n\n使用[AdvancedDish]可将以上工时减半。",
                "• Unlock    Animal Control. Requires 120 W.\n• Operation    Requires Critter Ranching I and uses Operating priority. Husbandry affects speed. Lighting the work tile adds 15% efficiency.\n\nMutation feed (60 s)\nEach batch makes five 1 kg servings. Feed the right parent to improve mutation odds.\n• 1 [BasicCore] (10 kg) with 2 Reed Fiber makes [FiberFeed]. Use 50 kg of a specified refined metal instead for [MetalFeed].\n• 1 [MidCore] (10 kg) with 50 kg of Plastic makes [PlasticFeed]. Use 50 kg of [RefinedGel] instead for [SteelFeed].\n\nRevival (600 s)\n• 1 [FossilEgg] + 50 kg of [SlimeGel] + 100 kg of [Water] → 1 [LightningSlimeCrystal].\n\nAn [AdvancedDish] halves these work times.")},
            {"PuddingAdvancedDish",Pick(
                "• 解锁　皇家生物技术。用电 960 W，可接自动化。\n• 操作　需要小动物养殖 I，按操作优先级派工。畜牧属性影响工时，工作格照明可提效 15%。\n\n基础配方\n用料和产量与[Dish]相同，工时减半。\n• 诱变饲料（30 秒）　四种配方每批均产出 5 份。\n• [LightningSlimeCrystal]（300 秒）　1 枚[FossilEgg] ＋ 50 kg [SlimeGel] ＋ 100 kg [Water]。\n\n专属配方（每批 1 枚）\n• [PuddingSlimeCrystal]（150 秒）　1 份[PlainCustard] ＋ 1 枚[RainbowCore]（10 kg）。\n• 究极阶晶体（300 秒）　100 kg [RoyalGel] 加 1 枚对应核心（10 kg）。\n• [StarlightCore] → [StarlightSlimeCrystal]。\n• [ExperimentCore] → [ExperimentSlimeCrystal]。",
                "• Unlock    Royal Biotechnology. Requires 960 W and supports automation.\n• Operation    Requires Critter Ranching I and uses Operating priority. Husbandry affects speed. Lighting the work tile adds 15% efficiency.\n\nBasic recipes\nSame inputs and yields as a [Dish] in half the time.\n• Mutation feed (30 s)    All four recipes yield five servings each.\n• [LightningSlimeCrystal] (300 s)    1 [FossilEgg] + 50 kg of [SlimeGel] + 100 kg of [Water].\n\nExclusive recipes (one Crystal per batch)\n• [PuddingSlimeCrystal] (150 s)    1 [PlainCustard] + 1 [RainbowCore] (10 kg).\n• Ultimate Crystals (300 s)    100 kg of [RoyalGel] and one matching Core (10 kg).\n• [StarlightCore] → [StarlightSlimeCrystal].\n• [ExperimentCore] → [ExperimentSlimeCrystal].")}
        };
        static DewBook()
        {
            BlastGuide.AddNotes(Notes);
            foreach(var part in RocketSpecs.Parts){
                var mass=part.Mass;
                string note=Pick("研究皇家航天技术后可建造。尺寸 ","Research Royal Spaceflight. Size ")+part.Width+"×"+part.Height+
                    Pick(" 格，建造需要 "," tiles. Build with ")+mass[0].ToString("0")+Pick(" kg "," kg of ")+"[RoyalAlloy]";
                if(part==RocketSpecs.Engine)note+=Pick("、10 kg [StarDust]和 2 枚[RainbowCore]（20 kg）"," plus 10 kg of [StarDust] and 2 [RainbowCore] units (20 kg)");
                else if(mass.Length>1){
                    string extra=part==RocketSpecs.Habitat?Pick("玻璃","Glass"):
                        part==RocketSpecs.Drill?Pick("密封圈","Gasket"):
                        part==RocketSpecs.Nosecone?Pick("隔热体","Insulator"):
                        Pick("隔热质或 [GelCeramic]","Insulite or [GelCeramic]");
                    note+=Pick("和 "," and ")+mass[1].ToString("0")+Pick(" kg "," kg of ")+extra;
                }
                note+=Pick("。\n",".\n");
                if(part==RocketSpecs.Engine)note+=Pick("• 建造用的星尘不计入燃料。另装 10 kg [StarDust]，搭配固态氧化剂舱内的 250 kg 固态氧可飞 50 格。\n• 起降前清空引擎下方 3×9 格的受热区。",
                    "• Construction does not fill the fuel tank.\n• Load another 10 kg of [StarDust] and 250 kg of Solid Oxygen in a Solid Oxidizer Tank for 50 hexes.\n• Keep the heated 3 × 9 area below the engine clear for launch and landing.");
                else if(part.Frozen)note+=Pick("在同一个舱的材料栏里选择一种隔热材料。只装固态氧。每舱 250 kg 可供星尘引擎飞行 50 格。",
                    "Choose one insulation material in the module’s material selector. Load Solid Oxygen only. A full 250 kg tank supplies a Stardust Engine for 50 hexes.");
                else if(part==RocketSpecs.Drill)note+=Pick("装在箭体顶端。出发前检查[Fields]的资源类型，准备对应货舱。装满 1,350 kg 钻石最多可采 54 吨，采气时注意气罐容量。",
                    "• Mount at the top. Check the resources in [Fields] and bring matching cargo bays.\n• A full 1,350 kg of Diamond can mine 54 t.\n• Check gas capacity before mining gases.");
                else if(part==RocketSpecs.Nosecone)note+=Pick("装在火箭顶端。若要开采[Fields]，改用强化钻头前锥并加装货舱。",
                    "Fit at the top. For mining in [Fields], fit a Reinforced Drillcone instead and add cargo bays.");
                else if(part==RocketSpecs.Habitat)note+=Pick("每枚火箭限装一个指挥舱。14×12 格内部已包含驾驶台。先指派乘员，再通过气液接口准备舱内补给。",
                    "Only one command module fits on a rocket. The 14 × 12 interior includes the controls. Assign crew and stock the cabin through the gas and liquid ports.");
                else if(part==RocketSpecs.Orbital)note+=Pick("装载固体后飞到目标星球上空投放。每包 200 kg，满载 12 吨可投 60 包。",
                    "Load solids and fly into orbit over the destination to deploy them. A full 12 t bay provides 60 payloads of 200 kg each.");
                else if(part==RocketSpecs.Accumulator)note+=Pick("在地面连接左下电力接口，为火箭电网储存 300 千焦。每周期自然流失 40 焦。",
                    "Connect the lower-left port on the ground to store 300 kJ for the rocket grid. The battery loses 40 J per cycle.");
                else note+=Pick("前往[Fields]前先检查过滤器，预留对应物态的空间。","Before heading to [Fields], check the cargo filter and reserve space for the right state of matter. ")+part.Effect;
                Notes.Add(part.Id,note);
            }
        }
        internal static void AddFields(Dictionary<string,CodexEntry> pages)
        {
            if(pages.ContainsKey(FieldPage)||CodexCache.entries.ContainsKey(FieldPage))return;
            var rows=new List<ContentContainer>();
            var title=Aliases["Fields"][1];
            CodexEntryGenerator.GenerateTitleContainers(title,rows);
            rows.Add(SlimeBook.Section(Pick("开采与运输","Mining and Transport"),
                Pick("• 凝露星开局自带四种专属矿带，无需开启混搭。\n• 其他开局可在混搭设置中启用史莱姆综合矿带。\n• 用钻头前锥开采矿带。固体、液体和气体需要各自的货舱。\n• 小型星图的最外环可能更近。","• Dewdrop starts include four dedicated ore fields.\n• On other starts, enable the Mixed Slime Ore Field in the mixing settings.\n• Mine fields with a Drillcone. Bring separate cargo modules for solids, liquids and gases.\n• A smaller map may shorten the outer ring range.")));
            SlimeBiomeCards.Fields(rows,Fields());
            AddPage(pages,FieldPage,title,SlimeField.Mixed.Prefab,rows);
            var page=pages[FieldPage];
            foreach(var field in Fields()){
                var alias=Aliases[field.id.Substring(7)];
                var body=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(alias[1],body);
                body.Add(SlimeBook.Section(Pick("位置与资源","Location and Resources"),OreNote(field)));
                SlimeBiomeCards.Fields(body,new[]{field});
                var sub=new SubEntry(alias[0],FieldPage,body,alias[1]);
                var poi=Assets.TryGetPrefab(field.Prefab);
                var entity=poi==null?null:poi.GetComponent<HarvestablePOIClusterGridEntity>();
                sub.icon=entity==null?page.icon:entity.GetUISprite()??page.icon;
                sub.iconColor=Color.white;
                page.subEntries.Add(sub);
            }
        }
        internal static void AddPage(Dictionary<string,CodexEntry> pages,string id,string title,string icon,List<ContentContainer> rows)
        {
            if(pages.ContainsKey(id)||CodexCache.entries.ContainsKey(id))return;
            var entry=new CodexEntry("BIOMES",rows,title){parentId="BIOMES",name=title};
            var scene=SlimeBiomeCards.Picture(id);
            if(scene!=null){entry.icon=scene;entry.iconColor=Color.white;}
            else if(Assets.TryGetPrefab(icon) is GameObject obj && obj!=null){
                var sprite=Def.GetUISprite(obj);
                entry.icon=sprite.first;
                entry.iconColor=sprite.second;
            }
            if(entry.icon==null)entry.icon=Assets.GetSprite("codexIconBiome");
            CodexCache.AddEntry(id,entry);
            pages.Add(id,entry);
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.GenerateBiomeEntries))]
    internal static class DewBookPages
    {
        static void Prefix()
        {
            if(Assets.Sprites==null || Assets.Sprites.ContainsKey("biomeIconSlime"))return;
            var scene=SlimeBiomeCards.Picture(DewBook.Overview);
            if(scene!=null){Assets.Sprites["biomeIconSlime"]=scene;return;}
            var blue=Assets.TryGetPrefab("PuddingBlueSlime");
            if(blue==null)return;
            var icon=Def.GetUISprite(blue).first;
            if(icon!=null)Assets.Sprites["biomeIconSlime"]=icon;
        }
        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            if(__result==null || CodexCache.entries==null || __result.ContainsKey(DewBook.Areas[0].Page))return;
            // Biomes are generated after plants, foods, buildings, elements and vents.
            // Append to their real pages; do not register additional seed or element pages.
            if(!__result.TryGetValue(DewBook.Overview,out var overview)){
                var top=new List<ContentContainer>();
                var title=Pick("凝露星","Dewdrop");
                CodexEntryGenerator.GenerateTitleContainers(title,top);
                DewBook.AddPage(__result,DewBook.Overview,title,"PuddingBlueSlime",top);
                __result.TryGetValue(DewBook.Overview,out overview);
            }
            bool cap=DewBook.HasCap, frost=DewBook.HasFrost, dust=DewBook.HasDust;
            string regions=DewBook.OverviewText(cap,frost);
            if(SlimeBiomeCards.HasWastes)regions+=Pick("在[ValeWastes]寻找虫果芽和甜素甲虫。"," Look for Grubfruit Plants and Sweetles in the [ValeWastes].");
            if(SlimeBiomeCards.HasSea){
                var sea=new List<ContentContainer>();
                string title=DewBook.Aliases["Sea"][1];
                CodexEntryGenerator.GenerateTitleContainers(title,sea);
                sea.Add(SlimeBook.Section(Pick("所在星球","Planetoid"),Pick(
                    "[Dewdrop]的工业排水在沉积岩盆地里汇成了黄绿色的海。靠近泥岸可以找到[Puffpod]，沙岸上长着[CoconutTree]。",
                    "Industrial runoff pools in sedimentary basins on [Dewdrop]. Look for [Puffpod] on the muddy banks and [CoconutTree] on the sand.")));
                sea.Add(SlimeBook.Section(Pick("地层与资源","Geology and Resources"),Pick(
                    "海床下埋着硫和铁矿。岩层中的含硫海水泉会喷出 95 °C 的含硫海水。",
                    "Sulfur and Iron Ore lie beneath the seabed. A buried geyser erupts Sulfurous Seawater at 95 °C.")));
                DewBook.AddPage(__result,SlimeBiomeCards.SeaPage,title,Dewdrop.Palm,sea);
                regions+=Pick("越过谷缘可到达[Sea]。"," Beyond the valley lies the [Sea].");
            }
            overview?.contentContainers.Add(SlimeBook.Section(Pick("生态分布","Habitats"),regions));
            foreach(var a in DewBook.Areas){
                if((a.Token=="Grotto" && !cap)||(a.Token=="Frosting" && !frost))continue;
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(a.Title,rows);
                rows.Add(SlimeBook.Section(Pick("所在星球","Planetoid"),Pick("位于[Dewdrop]。","Found on [Dewdrop]. ")+a.Intro));
                string resources=a.Materials, life=a.Life;
                if(a.Token=="Grotto"&&!dust)resources=Pick("在菌泥和磷矿层之间可以采集[Fluorite]。","Mine [Fluorite] between the slime and phosphorite layers.");
                if(a.Token=="Frosting"&&!DewBook.HasCat)life=Pick("积雪间偶尔能找到[Wort]。","Look for the occasional [Wort] among the snowdrifts.");
                rows.Add(SlimeBook.Section(Pick("地层与资源","Geology and Resources"),resources));
                rows.Add(SlimeBook.Section(Pick("植物与小动物","Plants and Critters"),life));
                DewBook.AddPage(__result,a.Page,a.Title,a.Icon,rows);
            }
            SlimeBiomeCards.Populate(__result);
            DewBook.AddFields(__result);
            foreach(var note in DewBook.Notes){
                if(!cap && (note.Key==Goods.Cap||note.Key=="PuddingGlowcap"||note.Key=="PuddingGlowcapSeed"))continue;
                string content=note.Key=="RockCrusher"?DewBook.CrusherNote(dust,frost):note.Value;
                if(content==null)continue;
                if(!cap && note.Key=="CookingStation")
                {
                    // Drop only the optional Glowcap recipe, even if a translation reorders the rows.
                    content=string.Join("\n",Array.FindAll(content.Split('\n'),s=>!s.Contains("[GlowcapCrown]")));
                }
                string key=CodexCache.FormatLinkID(note.Key);
                var rows=CodexCache.entries.TryGetValue(key,out var page)?page.contentContainers:CodexCache.FindSubEntry(key)?.contentContainers;
                if(rows==null || page?.parentId==CodexCache.FormatLinkID("PuddingSlimeFacilities"))continue;
                string title=SlimeFacilityPages.Heading(note.Key) ?? (
                    note.Key=="RockCrusher"?Pick("凝露星矿物","Dewdrop Minerals"):
                    note.Key=="PuddingGlowcap"?Pick("种植与照明","Cultivation and Light"):
                    (note.Key=="PuddingGlowcapSeed"||note.Key==Goods.Cap)?Pick("野生来源","Wild Sources"):Pick("相关材料","Related Materials"));
                rows.Add(SlimeBook.Section(title,content));
                // The plant page normally lists only cultivation. Show the registered harvest recipe too.
                if(note.Key==Dewdrop.Glowcap){
                    var grill=ComplexRecipeManager.Get().recipes.Find(r=>
                        r.fabricators!=null && r.fabricators.Contains("CookingStation") &&
                        Array.Exists(r.ingredients,i=>i.material==Goods.Cap) &&
                        Array.Exists(r.results,i=>i.material=="FriedMushroom") &&
                        Game.IsCorrectDlcActiveForCurrentSave(r) && !r.IsAnyProductDeprecated());
                    if(grill!=null){
                        rows.Add(SlimeBook.Section(Pick("烹饪","Cooking"),Pick(
                            "用电动烤炉将 1 份[GlowcapCrown]制成 1 份煎蘑菇。",
                            "Grill 1 [GlowcapCrown] to make 1 Fried Mushroom.")));
                        rows.Add(new ContentContainer(new List<ICodexWidget>{new CodexRecipePanel(grill)},ContentContainer.ContentLayout.Vertical));
                    }
                }
            }
        }
    }
}
