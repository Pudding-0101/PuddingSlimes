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
                "每格用 10 kg [TitaniumNitride]和 1 kg 橡胶或塑料。\n常温额定 100 kW，可穿墙，不减装饰度。\n跨线用[SuperBridge]，低负载支路用[SuperTransformer]隔开。",
                "Per tile, use 10 kg of [TitaniumNitride] and 1 kg of Rubber or Plastic.\nRated for 100 kW at room temperature. Runs through walls without a Decor penalty.\nCross wires with a [SuperBridge]. Protect lower-rated branches with a [SuperTransformer].")},
            {SuperGrid.BridgeId,Pick(
                "连接两端的[SuperWire]，中间线路互不接通。\n额定 100 kW，电路上限以最弱的电线或电线桥为准。\n用料　20 kg [TitaniumNitride]和 2 kg 橡胶或塑料。",
                "Connects [SuperWire] at either end without joining the wire beneath.\nRated for 100 kW. The weakest wire or bridge limits the circuit.\nBuild with 20 kg of [TitaniumNitride] and 2 kg of Rubber or Plastic.")},
            {SuperGrid.TransformerId,Pick(
                "上端进电，下端出电。普通电线建议设为 1 kW。\n每台可调 0.1～100 kW，默认 2 kW，每次调 0.1 kW。并联时注意总功率。\n用料　200 kg [TitaniumNitride]和 20 kg 橡胶或塑料。",
                "Power enters at the top and exits below. Set 1 kW for regular Wire.\nAdjust each unit from 0.1 to 100 kW in 0.1 kW steps. Default is 2 kW. Parallel outputs add up.\nBuild with 200 kg of [TitaniumNitride] and 20 kg of Rubber or Plastic.")},
            {"PuddingGlowcap",Pick(
                "在[Grotto]采集[GlowcapSeed]，每株留 1×2 格。\n环境　15～30 °C，至少 150 克氧气、污染氧或二氧化碳。\n栽培　每周期用 4 kg [SlimeMold]，每 7.5 周期收 1 份[GlowcapCrown]。\n照明　成熟后照亮半径 2 格（200 勒克斯），采收或萎蔫后熄灭。",
                "Find [GlowcapSeed] in [Grotto]. Allow 1×2 tiles per plant.\nClimate    15–30 °C and at least 150 g of Oxygen, Polluted Oxygen or Carbon Dioxide.\nFarming    Supply 4 kg of [SlimeMold] per cycle for 1 [GlowcapCrown] every 7.5 cycles.\nLight    Mature plants emit 200 lux within 2 tiles until harvested or wilted.")},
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
                "研究熔炼后解锁，每批 40 秒。\n熔剂　10 kg 石灰配 10 kg [RefinedGel]或 30 kg [PoorGel]，制成 10 kg [MetalAdhesive]。\n\n每批合金另加 10 kg [MetalAdhesive]。\n• 60 kg [MemorySteel]　钢 50 kg，精炼合金凝胶 40 kg。\n• 100 kg [TungstenSteel]　钢和钨各 40 kg，[RefinedGel] 20 kg。",
                "Research Smelting. Each batch takes 40 s.\nFlux    Mix 10 kg of Lime with 10 kg of [RefinedGel] or 30 kg of [PoorGel] for 10 kg of [MetalAdhesive].\n\nAdd 10 kg of [MetalAdhesive] to each alloy batch.\n• 60 kg of [MemorySteel]    50 kg of Steel and 40 kg of Refined Alloy Gel.\n• 100 kg of [TungstenSteel]    40 kg each of Steel and Tungsten, plus 20 kg of [RefinedGel].")},
            {SupermaterialRefineryConfig.ID,Pick(
                "• 研究催化剂解锁分子熔炉，再完成皇家冶金。\n• 每批 [RoyalAlloy]需 2,000 kg 导热质、100 kg 异构树脂、500 kg 钻石、300 kg [MetalAdhesive]、10 枚[SteelCore]（100 kg）和 1 枚[RainbowCore]（10 kg）。\n• 基础工时 120 秒，产出 3,000 kg。\n• 先在金属精炼器备好 30 批熔剂。",
                "• Research Catalytics to unlock the forge, then complete Royal Metallurgy.\n• Each batch of [RoyalAlloy] takes 2,000 kg of Thermium, 100 kg of Isoresin, 500 kg of Diamond, 300 kg of [MetalAdhesive], 10 [SteelCore] units (100 kg) and 1 [RainbowCore] (10 kg).\n• Base time is 120 s for 3,000 kg. Prepare 30 batches of flux at the Metal Refinery first.")},
            {"MicrobeMusher",Pick(
                "• 右下白口按订单接收清水或粘蛋白。接管后停止人工送液，拔管后恢复。\n• 若管道堵塞，检查白口液体是否与订单相符。\n\n每批 1 份，均需 5 kg [Water]。\n• [SlimeJelly]（15 秒）　40 kg [SlimeGel]。\n• [TenderCan]（30 秒）　40 kg [TenderGel]和 1 kg [Tin]。",
                "• The white inlet at bottom right accepts Water or Mucin for the current order. Disconnect the pipe to resume manual liquid delivery.\n• If flow stops, check that the liquid at the inlet matches the order.\n\nEach serving needs 5 kg of [Water] plus the following ingredients.\n• [SlimeJelly] (15 s)    40 kg of [SlimeGel].\n• [TenderCan] (30 s)    40 kg of [TenderGel] and 1 kg of [Tin].")},
            {"CookingStation",Pick(
                "研究食物制备后解锁。\n• [BerryJelly]（40 秒）　1 份[SlimeJelly] ＋ 1 串[Bubbleberry]。\n• [SlimeGummy]（40 秒）　40 kg [SlimeGel] ＋ 2 kg [Sucrose]。\n• [PlainCustard]（40 秒）　10 kg 咸乳、2 kg 蔗糖、1 份生蛋和 1 粒冰霜麦粒。\n• [AmberBerries]（20 秒）　1 串[Bubbleberry] ＋ 5 kg [CaramelGel]。\n• 煎蘑菇　1 份[GlowcapCrown]。",
                "Unlocked by Meal Preparation.\n• [BerryJelly] (40 s)    1 [SlimeJelly] + 1 [Bubbleberry] cluster.\n• [SlimeGummy] (40 s)    40 kg of [SlimeGel] + 2 kg of [Sucrose].\n• [PlainCustard] (40 s)    10 kg of Brackene, 2 kg of Sucrose, one Raw Egg and one Sleet Wheat Grain.\n• [AmberBerries] (20 s)    1 [Bubbleberry] cluster + 5 kg of [CaramelGel].\n• Fried Mushroom    1 [GlowcapCrown].")},
            {"GourmetCookingStation",Pick(
                "• 研究美食制备后可建造。\n• 用 1 份[BerryJelly]、3 粒冰霜麦粒、1 颗火椒粒、1 串[Bubbleberry]、2 颗[PeeledLemon]、1 个虫果和 2 kg [Sucrose]制作 1 份[RainbowJelly]，需 50 秒。\n• 用 1 份[PlainCustard]、5 kg [CaramelGel]和 1 g 食盐制作 1 份[CaramelCustard]，需 30 秒。\n• 用 1 份[CoconutMeat]、1 个[CoconutShell]和 5 kg [CaramelGel]烤制[CaramelCoconutCup]也需 30 秒。",
                "• Research Gourmet Meal Preparation.\n• Make one [RainbowJelly] in 50 s with one [BerryJelly], 3 Sleet Wheat Grains, one Pincha Peppernut, one [Bubbleberry] cluster, 2 [PeeledLemon]s, one Grubfruit and 2 kg of [Sucrose].\n• One [PlainCustard], 5 kg of [CaramelGel] and 1 g of Table Salt make one [CaramelCustard] in 30 s.\n• One serving of [CoconutMeat], one [CoconutShell] and 5 kg of [CaramelGel] make one [CaramelCoconutCup] in 30 s.")},
            {"EggCracker",SlimeText.Fmt("• 研究食物制备后可建造。打破一枚史莱姆蛋或晶体需 5 秒，产出 {0} kg 生蛋和 {1} kg [SlimeGel]。\n• [PuddingSlimeCrystal]产出的凝胶为[CaramelGel]。失活时产出相同。\n• 要留种的蛋可存入[Nursery]。",
                              "• Research Meal Preparation. Cracking a Slime Egg or Crystal takes 5 s and yields {0} kg of Raw Egg and {1} kg of [SlimeGel].\n• A [PuddingSlimeCrystal] yields [CaramelGel] instead of regular gel.\n• Loss of viability yields the same products.\n• Store eggs reserved for breeding in a [Nursery].",Rules.RawEggKg,Rules.EggGelKg)},
            {BigButtonConfig.ID,Pick(
                "研究养殖，接入有负载或电池未满的电路。\n空闲的成年[LightningSlime]白天踩踏发电，每次最多 400 瓦、持续 2 秒。牧民呼叫优先。\n踩满 100 次须先给未满的[LightningRod]充能。清晨储能低于 85% 时当天停工，夜间靠通电电线充能。",
                "Research Ranching. Connect a load or a battery with room to charge.\nIdle adult [LightningSlime]s generate up to 400 W for 2 s per daytime press. Rancher calls take priority.\nAfter 100 presses they need a [LightningRod] with space. Below 85% charge at dawn they skip the day and recharge on powered wires at night.")},
            {LightningRodConfig.ID,Pick(
                "研究养殖后解锁，无需供电。选中可查看范围和余量。\n\n储能　[LightningSlime]踩满 100 次[BigButton]后，白天向最近可达的未满引雷针充能。每次 2 秒，中断不耗电荷。储满 10 次时顶口亮绿灯，否则亮红灯。\n\n放电　底口每次红转绿消耗 1 次，无目标也消耗。持续绿色不连发，空针不保留信号。\n• 半径 4 格内的普通[PopSlime]全部带电。墙能挡电，不造成伤害。幼崽长大后仍带电，后代不继承。\n• 同时充满 4 格内最近的 1 节[BioBattery]。地面和储物箱均可，已预订的除外。",
                "Research Ranching. No power required. Select to see range and charges.\n\nCharging    After 100 presses on a [BigButton], a [LightningSlime] visits the nearest reachable rod with room during the day. Charging takes 2 s. Interruptions preserve the charge. The top output is green at 10 charges and red otherwise.\n\nDischarge    Each change from red to green at the bottom input spends 1 charge, even without a target. A steady green signal never repeats. Empty rods ignore signals.\n• Charges all ordinary [PopSlime]s within 4 tiles without damage. Walls block the pulse. Young keep the charge as adults but cannot pass it on.\n• Also refills the nearest unreserved [BioBattery] within 4 tiles, on the floor or in storage.")},
            {BionicParts.Ruin,Pick(
                "• 派复制人修复富钛星上的组构仪，取得[SlimeAssembler]图纸。\n• 接通 480 瓦电源，选择要组装的机体。修复后可由复制人或[BionicIV]操作。\n• 离开前翻找附近的[FossilLocker]，带回闪电史莱姆种源。制作[BioBattery]需要[LightningCore]。",
                "• Have a Duplicant repair the machine on the Titanium Asteroid to recover the [SlimeAssembler] plans.\n• Connect 480 W and choose a chassis. A Duplicant or [BionicIV] can operate the repaired machine.\n• Search the nearby [FossilLocker] to start a Lightning Slime population. Each [BioBattery] needs a [LightningCore].")},
            {FossilLockerConfig.ID,Pick(
                "• 柜子就在富钛星的[DerelictAssembler]旁。派复制人翻找可取出 1 枚[FossilEgg]。先拆柜子会损失这枚蛋。\n• 复苏需要 50 kg [SlimeGel]和 100 kg [Water]。用[Dish]需 600 秒，用[AdvancedDish]需 300 秒。\n• 取出[LightningSlimeCrystal]后还需孵化。",
                "• Have a Duplicant search the locker beside the [DerelictAssembler] on the Titanium Asteroid for 1 [FossilEgg]. Dismantling the locker first destroys the egg.\n• Add 50 kg of [SlimeGel] and 100 kg of [Water]. Revival takes 600 s in a [Dish] or 300 s in an [AdvancedDish].\n• The resulting [LightningSlimeCrystal] still needs to hatch.")},
            {"PuddingSlimeWorkbench",Pick(
                "研究熔炼，接通 120 瓦电源。复制人或已开启「操作」的[BionicIV]按操作优先级接单。机械属性影响工时，照明提效 15%。\n\n[Biochip]（15 秒）\n[Titanium] 0.75 kg、[TungstenSteel] 0.25 kg、[Flux] 0.5 kg、瓶装[Nitrogen] 1 kg。\n由复制人或中级及以上机体送瓶，不接气管。每枚可分配 10 点属性，不改变移速或工种权限。\n\n[BioBattery]（20 秒）\n钛 20 kg、[LightningCore] 1 枚（10 kg）、[Flux] 10 kg。无需氮气。",
                "Research Smelting and supply 120 W. Duplicants and [BionicIV] with Operate enabled follow Operating priority. Machinery affects speed. Lighting adds 15%.\n\n[Biochip] (15 s)\n0.75 kg of [Titanium], 0.25 kg of [TungstenSteel], 0.5 kg of [Flux] and 1 kg of bottled [Nitrogen].\nDuplicants or tier II and higher units deliver bottles. No gas pipes. Each chip grants 10 attribute points without changing speed or job access.\n\n[BioBattery] (20 s)\n20 kg of Titanium, 1 [LightningCore] (10 kg) and 10 kg of [Flux]. No Nitrogen required.")},
            {"PuddingSlimeAssembler",Pick(
                "修复[DerelictAssembler]取得动物控制图纸。建好[BionicStation]，接通 480 瓦电源。\n复制人或已开启「操作」的[BionicIV]按操作优先级接单。机械属性影响工时，照明提效 15%。\n\n每台用 1 枚核心（10 kg），无需[Biochip]。全星群共用 20 点仿生负载。下单时按型号预留点数，组装完成后由机体继续占用。取消订单或拆毁机体可释放相应点数。\n• [BionicI]　[BasicCore]、1 节[BioBattery]，60 秒，1 点。\n• [BionicII]　[MidCore]、2 节电池，120 秒，2 点。\n• [BionicIII]　[HighCore]、3 节电池，180 秒，3 点。\n• [BionicIV]　[RainbowCore]、4 节电池，240 秒，6 点。\n\n另备材料\n初级　[Titanium] 100 kg、[SlimeGel] 50 kg、塑料 50 kg、玻璃 5 kg。中级用量翻倍，高级用量为初级的 4 倍。\n皇家　[Titanium] 600 kg、[RoyalAlloy] 200 kg、塑料 200 kg、[RoyalGel] 100 kg、玻璃 40 kg。",
                "Repair [DerelictAssembler] for the Animal Control blueprint. Build a [BionicStation] and supply 480 W.\nDuplicants and [BionicIV] with Operate enabled follow Operating priority. Machinery affects speed. Lighting adds 15%.\n\nEach unit needs 1 core (10 kg) and no [Biochip]. All worlds share a limit of 20 Bionic Load points. Each order reserves points based on the model. The finished chassis keeps those points until dismantled. Cancelling an order also frees its points.\n• [BionicI]    [BasicCore], 1 [BioBattery], 60 s, 1 point.\n• [BionicII]    [MidCore], 2 batteries, 120 s, 2 points.\n• [BionicIII]    [HighCore], 3 batteries, 180 s, 3 points.\n• [BionicIV]    [RainbowCore], 4 batteries, 240 s, 6 points.\n\nAdditional materials\nTier I    100 kg of [Titanium], 50 kg of [SlimeGel], 50 kg of Plastic and 5 kg of Glass. Double these for tier II or quadruple for tier III.\nRoyal    600 kg of [Titanium], 200 kg of [RoyalAlloy], 200 kg of Plastic, 100 kg of [RoyalGel] and 40 kg of Glass.")},
            {"PuddingBionicStation",Pick(
                "研究扩音器，或在富钛星残骸查阅应急技术档案库提前取得蓝图。\n\n绑定　用[SlimeAssembler]组装机体，在「配置」中绑定。每站最多 3 只，每只限一站，未绑定不接单。左充电、右储物，底格和两侧各 1 格留空。\n\n工作范围　从左下角基座起算，左右和上下各可到达\n• [BionicI]　左右 15 格，上下 2 格。\n• [BionicII]　左右 20 格，上下 5 格。\n• [BionicIII]　左右 20 格，上下 10 格。\n• [BionicIV]　左右 40 格，上下 20 格。\n\n收集　在「储存」勾选物品。机体按供应优先级拾取地面物品，满载返站。取消勾选保留库存。容量 10,000 kg，断电可卸货。整批放不下时，机体充好电后在站旁等候腾空。\n\n充电　低于 20% 必须返站，空闲时低于 90% 返站。仓满也能充电。每次 1 只，充电时用电 1,200 瓦。排队耗电同待机，各级依次为 2、2.4、3、3.6 瓦。\n黄警不打断排队和充电。红警时开机且有电即可离站执行已启用的可达任务。",
                "Research Acoustics or read the Emergency Research Archive on the Titanium Remnant for early access.\n\nAssignment    Build units at a [SlimeAssembler] and assign them in Config. Each station takes 3 units. Each unit needs one station to work. Leave the bottom row and one tile on either side clear. Charging is on the left, storage on the right.\n\nRange from the lower left base tile, in each direction\n• [BionicI]    15 tiles horizontally, 2 vertically.\n• [BionicII]    20 horizontally, 5 vertically.\n• [BionicIII]    20 horizontally, 10 vertically.\n• [BionicIV]    40 horizontally, 20 vertically.\n\nCollection    Choose floor items in Storage. Units follow Supply priority and return when full. Clearing a filter keeps the stock. Capacity is 10,000 kg. Unloading works without power. If a load will not fit, charged units wait beside the station.\n\nCharging    Units return below 20%, or below 90% when idle. Even with full storage, one unit can charge at 1,200 W. Queued units draw idle power of 2, 2.4, 3 or 3.6 W by tier.\nYellow Alert preserves the queue and charging. Red Alert sends active units with any charge to reachable, enabled jobs.")},
            {"PuddingNursery",Pick(
                "研究皇家生物技术。放在牧场外，柜内的蛋仍占牧场空间。\n首次注入 100 kg [RoyalGel]，接通 480 瓦电源，勾选要存放的蛋或晶体。上限 100 枚。\n运行时暂停孵化和活性衰减。断电或自动化停机后恢复普通储存规则。",
                "Research Royal Biotechnology. Place outside the stable as stored eggs still count toward crowding.\nPrime with 100 kg of [RoyalGel], supply 480 W and select up to 100 eggs or crystals.\nOperation pauses incubation and viability loss. Normal storage rules resume when power or automation shuts it off.")},
            {"PuddingRoyalLab",Pick(
                "公主与皇后团圆后解锁。接通 480 瓦电源，选择需要皇族研究点的科技。\n安排具备高级研究技能的复制人，或把[BionicIV]的研究优先级设为 1 以上。\n每点需 60 秒和 5 kg [RoyalGel]。给皇族喂[RainbowJelly]可获得凝胶。",
                "Reunite the Princess and Queen, supply 480 W and select a technology that needs Royal Research.\nAssign a Duplicant with Advanced Research or set [BionicIV] Research priority to 1 or higher.\nEach point takes 60 s and 5 kg of [RoyalGel]. Feed [RainbowJelly] to royalty for more gel.")},
            {TradeStationConfig.ID,Pick(
                "研究扩音器，在「配置」选择交易。每完成一笔交易需 120 W 电力和 3 秒。停电暂停，来电继续。\n\n接货\n左上液管接精华原浆和酒，右上轨道接结晶、藏品和食物。未接管线时由复制人送货。\n\n出售\n• 单次出售可保留余货。连续出售会收取同种、同品质货物，直到取消。\n• 藏品按件卖。本模组品质 +3 及以上的成品食物按份卖。矿带藏品可用工艺品运输舱运回。\n• 原浆、结晶和酒每批 10 kg。酒须同种同级，封桶 50 周期的珍品窖藏售价为普通酒的 3 倍。\n\n点数商店\n• 全星群共享点数。按卡片提示研究即可解锁，无需建造。\n• 输入份数查看总重和总价。「最大」按余额和单堆上限计算，点「购买」后货物落在站旁。\n• 「典藏」里的[BottledCluster]全星群限购 1 件，交付后解锁「买下整个宇宙！」。\n\n易货\n• 每周期刷新种子、材料和史莱姆蛋各 3 单。全星群每单限 1 次，轨道或人工交货。取消或过期退货。\n• 种子同组、蛋同阶一换一。收齐同阶晶体即可解锁，初阶最迟第 25 周期开放，布丁属究极阶。\n• 碎石机解锁基础矿石和模组矿物，金属精炼器解锁精炼金属和稀有矿石。另解锁铀素离心机并获得过钢后，可能出现 1,000 kg 钢与 100 kg 铀矿互换的订单。",
                "Research Acoustics and choose a trade in Config. Each finished trade needs 120 W and 3 s, and pauses during outages.\n\nDelivery\nPipe slurry and wine to the top left. Send crystals, collectibles and food to the top right rail. Duplicants supply disconnected inputs.\n\nSales\n• Sell once to keep surplus stock. Repeat orders take the same item and quality until cancelled.\n• Sell collectibles individually and mod dishes of quality +3 or higher per serving. Bring back rare finds in an Artifact Transport Module.\n• Sell slurry, crystals and wine in 10 kg lots. Use one wine and grade per lot. After 50 sealed cycles, Cellar Reserve sells for triple the base price.\n\nShop\n• Credits are shared across the cluster. Research the building on the card to unlock an item. Construction is optional.\n• Enter a quantity to see total mass and price. Max checks funds and stack size. Click Buy to receive goods beside the post.\n• Buy [BottledCluster] from Collection once per cluster. Delivery unlocks Buy the Whole Universe!\n\nBarter\n• Each cycle offers 3 deals each for seeds, materials and Slime eggs. Fill each once per cluster by hand or rail. Cancelled or expired deals return cargo.\n• Swap seeds within a group or eggs within a tier one for one. Discover all crystals in a tier to unlock it. Tier I opens by cycle 25. Pudding is Ultimate.\n• Research the Rock Crusher for basic ores and mod minerals, and the Metal Refinery for refined metals and rare ores. With the Uranium Centrifuge and Steel discovered, offers may trade 1,000 kg of Steel for 100 kg of Uranium Ore in either direction.")},
            {StarGateConfig.ID,Pick(
                "配对　两颗星球各建一座，设同一频道（1–99）。0 关闭，第三座同频道门会暂停整组。出口须有地板、空间和适宜环境。\n充能　每端 5 秒，功率为 4 千瓦加星图距离每格 1 千瓦。每次传送后两端共用 60 秒冷却，期间可充能。\n\n复制人　分配后自行前来，优先传送。\n动物　在「动物」页勾选种类并开启「是否启用动物输送」。默认关闭，每次 1 只，留空不送。\n\n防回传　刚送达的动物离开门区再进入才可回传。门区为 5×4 格，记录随存档保留。\n单向输送　关闭接收端的动物输送，或取消勾选该种类。",
                "Pairing    Use the same channel (1–99) on two planetoids. Channel 0 disables a gate. A third gate on the channel pauses the group. Provide a safe landing with floor and headroom.\nPower    Each end charges for 5 s at 4 kW plus 1 kW per starmap hex. Both share a 60 s cooldown after each trip and can recharge during it.\n\nDuplicants    Assign travelers to call them. They go first.\nCritters    Select species in Critters and enable transport. It starts off and sends one at a time. An empty filter sends none.\n\nReturn trips    An arrival cannot return until it leaves and re-enters the 5×4 gate area. This persists across saves.\nFor one-way travel, disable critter transport or clear the species at the receiving gate.")},
            {StarFreightConfig.ID,Pick(
                "两颗星球设同一频道，独立于人员传送门。白口进，对端绿口出，可双向同时输送。\n上层接气管，中层接液管，下层接轨道。每端发送时三路共用 2 千瓦加星图距离每格 0.5 千瓦。\n堵塞只暂停对应线路。断电或断开配对时货物留在原管道。",
                "Match channels on two planetoids. Freight is independent of personnel gates. Both ends send and receive simultaneously, from white to green.\nConnect gas above, liquid in the middle and rail below. Each sending end shares 2 kW plus 0.5 kW per starmap hex across all three lines.\nBlockages pause only the affected line. Loss of power or pairing leaves cargo in place.")},
            {"PuddingInterstellarPhone",Pick(
                "研究动物控制后解锁。电话亭可充当畜舍的养殖设施。\n\n救援　检查坠毁卫星，救出并驯养公主。\n喂养　喂[RainbowJelly]，把核心放在她能走到的地面。每口 1 kg，每周期最多 10 kg，不收闪电核心。\n通话　故事中的公主好感度达到 100 后会来求助。接通 120 瓦电源，具备小动物养殖 I 的牧民按养殖优先级接单，基础工时 40 秒。\n皇后抵达后，派复制人检查失效卫星。",
                "Research Animal Control. The booth counts as ranching equipment in a stable.\n\nRescue    Inspect the crashed satellite. Rescue and tame the Princess.\nFeeding    Offer [RainbowJelly] and leave cores within reach. She eats 1 kg per bite, up to 10 kg per cycle, and refuses Lightning Cores.\nCall    At 100 affection the story Princess visits the booth. Supply 120 W. A rancher with Critter Ranching I takes the 40 s job at Ranching priority.\nAfter the Queen arrives, inspect the inactive satellite.")},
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
