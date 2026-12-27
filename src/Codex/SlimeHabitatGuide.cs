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
                Pick("潭底和泥土夹层中有[Gelstone]。它能用于建造，大片岩层中还可能夹着[TinOre]矿脉。要制作甜点，请收集史莱姆消化食物后留下的[SlimeGel]。",
                     "[Gelstone] lines the pools and forms seams in the soil. Use it for construction and look for veins of [TinOre] in larger deposits. For desserts, collect the [SlimeGel] left behind after Slimes eat."),
                Pick("在打印舱附近的水潭边能遇到[BlueSlime]和[VerdantSlime]。前往其他湿谷寻找[MossySlime]和[LemonTree]。谷中还有[Mealwood]、[BubbleberryPlant]、[Dewbell]和[StickyTuberPlant]。",
                     "Look for [BlueSlime] and [VerdantSlime] near the Printing Pod. Other valleys shelter [MossySlime] and [LemonTree]. [Mealwood], [BubbleberryPlant], [Dewbell] and [StickyTuberPlant] also grow in the vale.")),
            new Area("Grotto","BIOMEPUDDINGGLIMMER",Pick("流光洞窟","Glimmer Grotto"),"PuddingGlowcap",
                Pick("洞窟初始温度为 15～30 °C。黏土围住了低处的污染水，菌泥上方点缀着一盏盏发光的菌伞。",
                     "The caves start at 15–30 °C. Clay holds pools of Polluted Water in the hollows, and luminous caps dot the slime beds."),
                Pick("蓝紫色的[Fluorite]沿洞壁成片分布，也夹在菌泥和磷矿之间。把它送往[RockCrusher]，可分离出[FluoritePowder]和[Sand]。",
                     "Violet [Fluorite] lines the cave walls and runs between slime and phosphorite. A [RockCrusher] separates it into [FluoritePowder] and [Sand]."),
                Pick("[Glowcap]和[FireflySlime]会出现在同一片菌床上，偶尔还有[LightBug]。一株成熟的荧光菇能照亮脚下的小径，流萤白天蓄光还需要更强的光源。",
                     "[Glowcap] and [FireflySlime] can share a bed with the occasional [LightBug]. A ripe cap lights the path, but the Slimes need more light to charge during the day.")),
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
                ?Pick("其他开局启用史莱姆综合矿带混搭后，可在第 "+f.min+"～"+f.max+" 环寻找。","With Mixed Slime Ore Field mixing enabled on other starts, look in rings "+f.min+"–"+f.max+".")
                :Pick("[Dewdrop]开局，位于第 "+f.min+"～"+f.max+" 环。","On [Dewdrop], look in rings "+f.min+"–"+f.max+".");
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
            {"PuddingGlowcap",Pick(
                "在[Grotto]采集[GlowcapSeed]，为每株留出 1×2 格。适温为 15～30 °C，气压至少 150 克，可在氧气、污染氧或二氧化碳中生长。人工种植时，每周期消耗 4 kg [SlimeMold]，每 7.5 周期收获一份[GlowcapCrown]。成熟且未萎蔫时提供 200 勒克斯，半径 2 格。采收或萎蔫后熄灭。",
                "Collect [GlowcapSeed] in [Grotto]. Allow 1×2 tiles per plant at 15–30 °C with at least 150 g of Oxygen, Polluted Oxygen or Carbon Dioxide per tile. A farmed plant uses 4 kg of [SlimeMold] per cycle and yields one [GlowcapCrown] every 7.5 cycles. A ripe cap provides 200 lux within two tiles until it wilts or is harvested.")},
            {"PuddingGlowcapSeed",Pick(
                "采收[Glowcap]时有机会取得孢子。可在[Grotto]找到野生植株。种下后，菌伞要等到成熟才会发光。",
                "Harvest a [Glowcap] for a chance to collect spores. Wild plants grow in [Grotto]. New caps only light up once they mature.")},
            {Goods.Cap,Pick("采收[Grotto]中成熟的[Glowcap]即可获得荧光菇伞。",
                "Harvest a ripe [Glowcap] in [Grotto] to collect its crown.")},
            {"RockCrusher",Pick("每批用时 40 秒。100 kg [Fluorite]可筛出 5 kg [FluoritePowder]，100 kg [FrostRock]可筛出 5 kg [Sucrose]。两种配方各留下 95 kg [Sand]。",
                "Each batch takes 40 seconds. Process 100 kg of [Fluorite] for 5 kg of [FluoritePowder], or 100 kg of [FrostRock] for 5 kg of [Sucrose]. Each batch also yields 95 kg of [Sand].")},
            {"GeyserGeneric_"+TitaniumVent.Id,Pick("将[Nitrogen]冷凝为[LiquidNitrogen]。喷出的[TitaniumGas]先凝结为[MoltenTitanium]，继续冷却可回收[Titanium]。",
                "Cool [Nitrogen] into [LiquidNitrogen]. Condense [TitaniumGas] into [MoltenTitanium], then cool it further to recover [Titanium].")},
            {KilnConfig.ID,Pick(
                "研究蛮力精炼后，投入 100 kg 陶瓷、50 kg [SlimeGel]和 25 kg 可用燃料，40 秒烧成 100 kg [GelCeramic]。一批即可满足一座固态氧化剂舱的隔热材料需求。",
                "Research Brute-Force Refinement. Fire 100 kg of Ceramic, 50 kg of [SlimeGel] and 25 kg of compatible fuel for 40 s to make 100 kg of [GelCeramic]. One batch insulates one Solid Oxidizer Tank.")},
            {MetalRefineryConfig.ID,Pick(
                "研究熔炼后可建造。以下配方每批 40 秒。制取 10 kg [MetalAdhesive]需 10 kg 石灰，再选 10 kg [RefinedGel]或 30 kg [PoorGel]。两种配方的产物通用。\n每批合金另加 10 kg 熔剂。50 kg 钢与 40 kg 精炼合金凝胶可炼出 60 kg [MemorySteel]。各 50 kg 铁矿和黑钨矿可炼出 100 kg [TungstenSteel]。",
                "Research Smelting. Each recipe takes 40 s. For 10 kg of [MetalAdhesive], combine 10 kg of Lime with either 10 kg of [RefinedGel] or 30 kg of [PoorGel]. Both recipes produce the same flux.\nEach alloy batch needs 10 kg of flux. Add 50 kg of Steel and 40 kg of refined gel for 60 kg of [MemorySteel], or 50 kg each of Iron Ore and Wolframite for 100 kg of [TungstenSteel].")},
            {SupermaterialRefineryConfig.ID,Pick(
                "研究催化剂解锁分子熔炉，再完成皇家冶金。每批 [RoyalAlloy]需 2,000 kg 导热质、100 kg 异构树脂、500 kg 钻石、300 kg [MetalAdhesive]、10 枚[SteelCore]（100 kg）和 1 枚[RainbowCore]（10 kg）。基础工时 120 秒，产出 3,000 kg。先在金属精炼器备好 30 批熔剂。",
                "Research Catalytics to unlock the forge, then complete Royal Metallurgy. Each batch of [RoyalAlloy] takes 2,000 kg of Thermium, 100 kg of Isoresin, 500 kg of Diamond, 300 kg of [MetalAdhesive], 10 [SteelCore] units (100 kg) and 1 [RainbowCore] (10 kg). Base time is 120 s for 3,000 kg. Prepare 30 batches of flux at the Metal Refinery first.")},
            {"MicrobeMusher",Pick(
                "每批需 5 kg [Water]，基础工时 30 秒。加入 40 kg [SlimeGel]可压制 1 份[SlimeJelly]。改用 40 kg [TenderGel]和 1 kg [Tin]可制成 1 份[TenderCan]。",
                "Both recipes take 5 kg of [Water] and 30 s. Add 40 kg of [SlimeGel] for one [SlimeJelly], or 40 kg of [TenderGel] and 1 kg of [Tin] for one [TenderCan].")},
            {"CookingStation",Pick(
                "研究食物制备后可建造。以下三种甜点每份 40 秒。1 份[SlimeJelly]配 1 串[Bubbleberry]制成[BerryJelly]。40 kg [SlimeGel]配 2 kg [Sucrose]制成[SlimeGummy]。10 kg 咸乳、2 kg 蔗糖、1 份生蛋和 1 粒冰霜麦粒可制成[PlainCustard]。另用 1 串[Bubbleberry]和 5 kg [CaramelGel]烤制[AmberBerries]，需 20 秒。\n也可将 1 份[GlowcapCrown]制成 1 份煎蘑菇。",
                "Research Meal Preparation. These desserts each take 40 s. Combine one [SlimeJelly] with one [Bubbleberry] cluster for [BerryJelly], or 40 kg of [SlimeGel] with 2 kg of [Sucrose] for [SlimeGummy]. Make [PlainCustard] with 10 kg of Brackene, 2 kg of Sucrose, one Raw Egg and one Sleet Wheat Grain. Grill one [Bubbleberry] cluster with 5 kg of [CaramelGel] for [AmberBerries] in 20 s.\nOne [GlowcapCrown] also makes one Fried Mushroom.")},
            {"GourmetCookingStation",Pick(
                "研究美食制备后可建造。用 1 份[BerryJelly]、3 粒冰霜麦粒、1 颗火椒粒、1 串[Bubbleberry]、2 颗[PeeledLemon]、1 个虫果和 2 kg [Sucrose]制作 1 份[RainbowJelly]，需 50 秒。\n用 1 份[PlainCustard]、5 kg [CaramelGel]和 1 g 食盐制作 1 份[CaramelCustard]，需 30 秒。用 1 份[CoconutMeat]、1 个[CoconutShell]和 5 kg [CaramelGel]烤制[CaramelCoconutCup]也需 30 秒。",
                "Research Gourmet Meal Preparation. Make one [RainbowJelly] in 50 s with one [BerryJelly], 3 Sleet Wheat Grains, one Pincha Peppernut, one [Bubbleberry] cluster, 2 [PeeledLemon]s, one Grubfruit and 2 kg of [Sucrose].\nOne [PlainCustard], 5 kg of [CaramelGel] and 1 g of Table Salt make one [CaramelCustard] in 30 s. One serving of [CoconutMeat], one [CoconutShell] and 5 kg of [CaramelGel] make one [CaramelCoconutCup] in 30 s.")},
            {"EggCracker",Pick(
                $"研究食物制备后可建造。打破一枚史莱姆蛋或晶体需 5 秒，产出 {Rules.RawEggKg} kg 生蛋和 {Rules.EggGelKg} kg [SlimeGel]。[PuddingSlimeCrystal]产出的凝胶为[CaramelGel]。失活时产出相同。要留种的蛋可存入[Nursery]。",
                $"Research Meal Preparation. Cracking a Slime Egg or Crystal takes 5 s and yields {Rules.RawEggKg} kg of Raw Egg and {Rules.EggGelKg} kg of [SlimeGel]. A [PuddingSlimeCrystal] yields [CaramelGel] instead of regular gel. Loss of viability yields the same products. Store eggs reserved for breeding in a [Nursery].")},
            {BigButtonConfig.ID,Pick(
                "研究养殖后，将按钮接到有用电需求或有未充满电池的电路。白天空闲的成年[LightningSlime]每次踩踏最多以 400 瓦发电 2 秒。\n若清晨储能低于 85%，当天就不会踩踏。让它夜间能走到通电的电线上补充储能。",
                "Research Ranching and connect a load or a partially charged battery. During the day, an idle adult [LightningSlime] supplies 400 W for up to 2 seconds per press.\nBelow 85% charge at dawn, it skips the day. Leave a live wire within reach for overnight charging.")},
            {BionicParts.Ruin,Pick(
                "在富钛星找到损坏的组构仪，安排复制人修理。修好后即可使用这台设备，并取得[SlimeAssembler]图纸。接通 480 瓦电源后选择机体等级。\n离开前先翻找附近的[FossilLocker]，带回制作生物电池所需的闪电史莱姆种源。",
                "Send a Duplicant to repair the damaged machine on the Titanium Asteroid. This restores the machine and recovers the [SlimeAssembler] plans. Connect 480 W and select a chassis grade.\nSearch the nearby [FossilLocker] before leaving. Its fossil can start a Lightning Slime population for battery production.")},
            {FossilLockerConfig.ID,Pick(
                "在富钛星的[DerelictAssembler]旁安排复制人翻找柜子，取出 1 枚[FossilEgg]。先拆柜子会损失里面的蛋。\n另备 50 kg [SlimeGel]和 100 kg [Water]。用[Dish]复苏需 600 秒，用[AdvancedDish]需 300 秒。得到的[LightningSlimeCrystal]还需孵化。",
                "Have a Duplicant rummage through the locker beside the [DerelictAssembler] on the Titanium Asteroid for one [FossilEgg]. Dismantling it first destroys the egg.\nAdd 50 kg of [SlimeGel] and 100 kg of [Water]. Revival takes 600 s in a [Dish] or 300 s in an [AdvancedDish]. The resulting [LightningSlimeCrystal] still needs to hatch.")},
            {"PuddingSlimeWorkbench",Pick(
                "研究熔炼后可建造。接通 120 瓦电源，按操作优先级派工。机械属性影响加工速度。照亮工作格可提高 15% 工作效率。\n制作[Biochip]时，[Flux]清除焊盘表面的氧化物，让焊料均匀铺开。工作台通入瓶装氮气，排开焊点周围的氧气。焊料冷却凝固后，接点就能牢固导电。\n每枚芯片需 0.75 kg [Titanium]、0.25 kg [TungstenSteel]、0.5 kg [Flux]和 1 kg 瓶装[Nitrogen]，基础工时 15 秒。由复制人或高级仿生史莱姆送瓶，气管和室内气体无法供料。装入机体后可分配 10 点属性，移速和工作权限不变。\n制作[BioBattery]无需氮气。20 kg 钛、1 枚[LightningCore]（10 kg）和 10 kg [Flux]可在 20 秒内制成 1 节可充电电池。",
                "Research Smelting and supply 120 W. Operating priority assigns the job. Machinery affects work speed. Lighting the worker’s cell adds 15% efficiency.\nWhen making a [Biochip], [Flux] removes oxides so solder can spread across the pads. Bottled nitrogen displaces oxygen to limit oxidation until the solder solidifies.\nOne chip takes 15 s at base speed and uses 0.75 kg of [Titanium], 0.25 kg of [TungstenSteel], 0.5 kg of [Flux] and 1 kg of bottled [Nitrogen]. Duplicants or tier III bionic slimes deliver bottles. Pipes and room gas cannot supply the weld. Each installed chip grants 10 points without changing movement speed or job access.\nA [BioBattery] needs no nitrogen. Combine 20 kg of titanium, 1 [LightningCore] (10 kg) and 10 kg of [Flux] for one rechargeable cell in 20 s.")},
            {"PuddingSlimeAssembler",Pick(
                "图纸归入动物控制，需修复[DerelictAssembler]取得。接通 480 瓦电源，按操作优先级派工。机械属性影响组装速度。照亮工作格可提高 15% 工作效率。初、中、高级机体分别消耗 1 枚（10 kg）[BasicCore]、[MidCore]或[HighCore]，无需[Biochip]。\n[BionicI]需 100 kg [Titanium]、50 kg [SlimeGel]、50 kg 塑料、5 kg 玻璃和 1 节[BioBattery]。[BionicII]和[BionicIII]的前四项用量分别为初级的 2 倍和 4 倍，电池分别用 2 节和 3 节。\n三档基础工时分别为 60、120、180 秒，各占 1、2、3 点负载。所有星球的现有机体和排队订单共享 20 点负载。下单时预留，取消订单或拆毁机体可释放负载。提前备好[BionicStation]。",
                "The plans are listed under Animal Control. Repair the [DerelictAssembler] to recover them. Supply 480 W. Operating priority assigns the job and Machinery affects speed. Lighting the worker’s cell adds 15% efficiency. Assembly consumes one matching core (10 kg) per frame, [BasicCore], [MidCore] or [HighCore] respectively. No [Biochip] is required.\n[BionicI] takes 100 kg of [Titanium], 50 kg of [SlimeGel], 50 kg of Plastic, 5 kg of Glass and 1 [BioBattery]. Double the first four amounts for [BionicII] and quadruple them for [BionicIII]. Use 2 and 3 batteries respectively.\nBase times are 60, 120 and 180 s. The grades use 1, 2 and 3 load points. All worlds share 20 load points. Orders reserve capacity until cancelled or converted into a chassis. Dismantling releases the load. Prepare a [BionicStation] before assembly.")},
            {"PuddingBionicStation",Pick(
                "研究扩音器后可建造。左侧充电，右侧储物。在「配置」分配机体，在「储存」勾选要主动清扫的物品。绑定的机体按供应优先级收集范围内可达的地面物品，包括收获物和种子。取消勾选会保留已有库存。\n工作范围以左下角充电基座为中心，基座所在行为第 0 行，站顶为第 +1 行。初、中、高级分别左右各 15、20、20 格，上下各 2、5、10 格。每只机体只能指定一座充电站，未分配时停止接活。每站最多绑定 3 只。留出底格供机体停靠，左右各留一格供其排队。排队时会不耐烦地跺脚，耗电量与待机相同。初、中、高级机体分别消耗 2、2.4、3 瓦。[SlimeAssembler]组装的[BionicI]、[BionicII]和[BionicIII]平时电量低于 20% 时强制返站，空闲且电量低于 90% 时也会返站。黄色警报（!!）不打断充电和排队。红色警报期间，有电的机体一旦接到可达且能执行的任务，就会中断充电或退出队列，即使电量低于 20% 也会出发。每次充一只，充电时用电 1,200 瓦，充满或空闲时停止用电。\n储货上限为 10,000 kg。平时机体满载便返站卸货。储物与充电独立，仓满仍可充电，断电仍可卸货。若整批货物放不下，无需充电的机体会在站旁休眠，等复制人或自动清扫器腾出空间后再卸货。",
                "Research Sound Amplifiers. The left bay charges units and the right locker stores cargo. Assign units in Config and select items in Storage. Assigned units collect reachable loose items, including harvested crops and seeds, at their Supply priority. Clearing a selection keeps existing stock.\nMeasure range from the lower-left charging bay (row 0). The top of the station is row +1. Tiers I, II and III reach 15, 20 and 20 tiles to either side and 2, 5 and 10 tiles above and below the base, respectively. Each unit needs one assigned station to work. Assign up to 3 units per station. Keep the base accessible and leave one tile clear on either side. Waiting units tap their feet impatiently and draw idle power (2, 2.4 or 3 W by tier). [BionicI], [BionicII] and [BionicIII] units from the [SlimeAssembler] normally return below 20% charge or when idle below 90%. Yellow Alert (!!) preserves charging and queue positions. During Red Alert, units with any charge leave the dock or queue for a reachable, eligible job, even below 20%. The station draws 1,200 W while charging one unit and stops when full or idle.\nStorage holds 10,000 kg. Outside Red Alert, a fully loaded unit stops taking jobs and returns to its station. It can charge even when storage is full and unload even without power. If a whole load will not fit and the unit needs no charge, it sleeps beside the station until Duplicants or Auto-Sweepers free enough space.")},
            {"PuddingNursery",Pick(
                "研究皇家生物技术后可建造。首次注入 100 kg [RoyalGel]，接通 480 瓦电源，再用储存筛选器选择蛋或晶体，最多容纳 100 枚。\n运行时暂停孵化和活性衰减。断电或自动化信号停机后，按普通储存规则损失活性。柜内的蛋仍占牧场空间，建议放在牧场外。",
                "Research Royal Biotechnology. Supply an initial 100 kg of [RoyalGel] and 480 W, then use the storage filter to select up to 100 eggs or crystals.\nOperation pauses incubation and viability loss. Loss of power or an Automation shutdown restores normal storage penalties. Eggs still count toward crowding, so place the nursery outside the Stable.")},
            {"PuddingRoyalLab",Pick(
                "公主与皇后团圆后解锁皇族知识，即可建造研究台。选择需要皇族研究点的科技，接通 480 瓦电源，安排具备高级研究技能的复制人。\n每点皇族研究消耗 5 kg [RoyalGel]，基础用时 60 秒。给皇族成员喂食[RainbowJelly]可获得凝胶。",
                "Reuniting the Princess and Queen unlocks Royal Knowledge and this station. Select a technology that needs Royal Research, supply 480 W and assign a Duplicant with Advanced Research.\nEach point costs 5 kg of [RoyalGel] and takes 60 s at base speed. Feed [RainbowJelly] to the royal family to obtain more gel.")},
            {TradeStationConfig.ID,Pick(
                "研究扩音器后，在「配置」中选择交易。左上液管接收精华原浆和酒，右上运输轨道接收结晶、藏品和食物。未连接对应管线时，复制人会按订单送货。连续出售会重复收取同一种、同一品质的货物，直到取消。\n藏品按件出售。圣诞帽每顶 100 点，办公马克杯每个 300 点。食物按份出售，焦糖布丁每份 60 点。可选择单次出售，保留其余库存。\n矿带稀有藏品可用工艺品运输舱带回。史莱姆手办、水晶雕花酒杯、皇家凝胶珠宝、珍品葡萄酒礼盒每件分别值 360、480、800、600 点。\n精华原浆和结晶每份 10 kg。Ⅰ、Ⅱ、Ⅲ 级原浆分别值 60、120、240 贸易点。按劣质、普通、精良、完美排序，史莱姆结晶分别值 20、30、45、65 点，皇家结晶分别值 50、75、110、160 点。\n酒按品种和等级分开出售，每份 10 kg。封桶后不满 50 周期均按普通价出售。满 50 周期转为珍品窖藏，售价固定为普通酒的 3 倍。每款酒的价格见对应的酒类条目。\n所有贸易站共用余额。商店常售 17 种物资。只需研究解锁对应建筑，无需建造。选中未解锁的商品可查看所需科技。\n原料按份出售。沙子 100 kg / 50 点、藻类 50 kg / 100 点、煤炭 100 kg / 100 点、磷矿 50 kg / 100 点。\n矿石每份 100 kg。研究碎石机后，铜矿、钴矿与锡矿每份 120 点，铁矿每份 200 点，金汞齐与铝矿每份 600 点。研究金属精炼器后，黑钨矿与钛矿每份 800 点。拖动列表右侧滑块或使用滚轮查看。\n工业辅料按份出售。玻璃 25 kg / 250 点、精炼碳 20 kg / 200 点、石灰 10 kg / 400 点、漂白石 10 kg / 150 点、钻石 10 kg / 500 点。玻璃需解锁玻璃熔炉，钻石需解锁钻石压机。\n输入购买份数即可查看总重量和总价。「最大」按余额和单堆重量上限计算，点击「购买」才下单。购买次数不限，货物落在站旁。\n每周期刷新种子、材料和史莱姆蛋易货单各一份，全星群每单限成交一次。用右上轨道或人工交货。取消或过期时退回已交付的货物。\n种子同组一换一。史莱姆蛋同阶一换一，收齐一阶的全部晶体后解锁该阶。初阶最迟在第 25 周期开放。布丁属于究极阶。\n碎石机解锁基础矿石和模组矿物易货，金属精炼器解锁精炼金属和稀有矿石。基础矿石及对应精炼金属每单分别为铜、钴、锡 500 kg，铁 300 kg，金、铝 100 kg。铀矿另需铀素离心机。曾获得钢并解锁两台精炼设备后，可能收到 1,000 kg 钢与 100 kg 铀矿互换的报价。\n「点数商店」的「典藏」出售[BottledCluster]，全星群限购一件。成功交付后解锁「买下整个宇宙！」。\n每笔交易用时 3 秒，结算时耗电 120 W。停电暂停，恢复供电后继续。",
                "Research Acoustics and choose a trade in Config. Slurry and wine enter through the top left pipe and crystals, collectibles and food through the top right rail. Duplicants supply disconnected inputs. Repeat sales request the same item and quality until cancelled.\nCollectibles sell individually. A Santa Hat earns 100 credits and an Office Mug earns 300. One serving of Caramel Pudding earns 60 credits in Food. Sell once to keep the rest of your stock.\nBring rare collectibles back from Slime ore fields in an Artifact Transport Module. Slime Figurines sell for 360 credits, Engraved Crystal Goblets for 480, Royal Gel Pendants for 800 and Vintage Wine Gift Boxes for 600.\nSlurry and crystals sell in 10 kg lots. Grade I, II and III slurry earns 60, 120 and 240 credits respectively. In ascending quality order, Slime Crystals earn 20, 30, 45 or 65 credits and Royal Crystals earn 50, 75, 110 or 160.\nSell 10 kg of a single wine and grade. Early draws sell at base price. After 50 sealed cycles, Cellar Reserve sells for three times the base price. See each wine entry for its price.\nAll posts share credits. The shop stocks 17 goods. Research the building on a locked card to buy that item. Construction is optional.\nSupplies per lot include Sand 100 kg / 50 credits, Algae 50 kg / 100 credits, Coal 100 kg / 100 credits, Phosphorite 50 kg / 100 credits.\nOres come in 100 kg lots. The Rock Crusher unlocks Copper, Cobalt and Tin Ores at 120 credits each, Iron Ore at 200, and Gold Amalgam and Aluminum Ore at 600. The Metal Refinery unlocks Wolframite and Titanium Ore at 800 credits each. Drag the scrollbar or use the mouse wheel to browse.\nIndustrial goods per lot include Glass 25 kg / 250 credits, Refined Carbon 20 kg / 200 credits, Lime 10 kg / 400 credits, Bleach Stone 10 kg / 150 credits, Diamond 10 kg / 500 credits. Glass requires the Glass Forge and Diamond requires the Diamond Press.\nEnter a lot count to see total mass and price. Max uses your balance and the stack limit. Click Buy to order. Orders are unlimited and goods drop beside the post.\nEach cycle brings one seed, material and Slime egg order, each fillable once per cluster. Deliver by rail or by hand. Cancellation or expiry returns delivered cargo.\nSeeds within a group and Slime eggs within a tier trade one for one. Discover every crystal in a tier to unlock it. The first tier also opens on cycle 25. Pudding is in the ultimate tier.\nThe Rock Crusher unlocks basic ores and mod minerals. The Metal Refinery unlocks refined metals and rare ores. Basic ore and metal lots are 500 kg for copper, cobalt or tin, 300 kg for iron and 100 kg for gold or aluminum. Uranium Ore also requires the Uranium Centrifuge. Discover Steel and research both machines for a chance to exchange 1,000 kg of Steel for 100 kg of Uranium Ore or vice versa.\nShop → Collection offers [BottledCluster] once per cluster. Delivery unlocks Buy the Whole Universe!\nSettlement takes 3 seconds at 120 W and pauses without power.")},
            {"PuddingInterstellarPhone",Pick(
                "研究动物控制后可建造。电话亭可充当畜舍的养殖设施。先检查坠毁卫星，救出公主并驯养她。用[RainbowJelly]喂养她，将核心放在她能走到的地面上。她每口吃 1 kg，每周期最多吃 10 kg，相当于 1 枚完整核心。闪电核心不能送给她。\n好感度达到 100 后，剧情公主会到通电的电话亭求助。接通 120 瓦电源，由具备小动物养殖 I 的牧民按养殖优先级接单。通话基础用时 40 秒。皇后抵达后，派复制人检查失效卫星。",
                "Research Animal Control. The booth counts as a ranching building in a Stable. Inspect the crashed satellite, rescue the Princess and tame her. Feed her [RainbowJelly] and leave cores on reachable ground. She eats 1 kg per bite, up to 10 kg per cycle, the weight of one full Core. She does not accept Lightning Cores.\nAt 100 Affinity the story Princess seeks a powered booth. Supply 120 W. A Duplicant with Critter Ranching I takes the call according to Ranching priority. The call takes 40 s at base speed. Once the Queen arrives, send a Duplicant to inspect the derelict satellite.")},
            {"PuddingDish",Pick(
                "研究动物控制后可建造。接通 120 瓦电源。按操作优先级派工，需要小动物养殖 I，畜牧属性影响加工速度。照亮工作格可提高 15% 工作效率。\n每批 60 秒，产出 5 份诱变食物，每份 1 kg。1 枚[BasicCore]（10 kg）配 2 份芦苇纤维或 50 kg 指定精炼金属，分别制成[FiberFeed]或[MetalFeed]。1 枚[MidCore]（10 kg）配 50 kg 塑料或 50 kg [RefinedGel]，分别制成[PlasticFeed]或[SteelFeed]。喂给对应亲代可提高繁殖出变种的概率。\n用 1 枚[FossilEgg]、50 kg [SlimeGel]和 100 kg [Water]复苏出 1 枚[LightningSlimeCrystal]，需 600 秒。[AdvancedDish]将以上配方的基础工时减半。",
                "Research Animal Control and supply 120 W. Operating priority assigns the job. Critter Ranching I is required and Husbandry affects speed. Lighting the worker’s cell adds 15% efficiency.\nEach 60 s batch makes five 1 kg servings of mutagenic food. Combine 1 [BasicCore] (10 kg) with 2 Reed Fibers for [FiberFeed] or 50 kg of an accepted refined metal for [MetalFeed]. Use 1 [MidCore] (10 kg) with 50 kg of Plastic for [PlasticFeed] or 50 kg of [RefinedGel] for [SteelFeed]. Feed them to the matching parents to improve the chance of a variant.\nOne [FossilEgg], 50 kg of [SlimeGel] and 100 kg of [Water] yield one [LightningSlimeCrystal] in 600 s. An [AdvancedDish] halves the base times for these recipes.")},
            {"PuddingAdvancedDish",Pick(
                "研究皇家生物技术后可建造。接通 960 瓦电源，可用自动化控制。按操作优先级派工，需要小动物养殖 I，畜牧属性影响加工速度。照亮工作格可提高 15% 工作效率。\n与[Dish]共用的配方用料和产量不变，基础工时减半。四种诱变食物每批 5 份，需 30 秒。用 1 枚[FossilEgg]、50 kg [SlimeGel]和 100 kg [Water]复苏出 1 枚[LightningSlimeCrystal]，需 300 秒。\n专属配方用 1 份[PlainCustard]和 1 枚[RainbowCore]（10 kg）培育 1 枚[PuddingSlimeCrystal]，需 150 秒。用 100 kg [RoyalGel]搭配 1 枚[StarlightCore]（10 kg）或 1 枚[ExperimentCore]（10 kg），可在 300 秒内培育 1 枚对应的[StarlightSlimeCrystal]或[ExperimentSlimeCrystal]。",
                "Research Royal Biotechnology and supply 960 W. Accepts Automation. Operating priority assigns the job. Critter Ranching I is required and Husbandry affects speed. Lighting the worker’s cell adds 15% efficiency.\nRecipes shared with the [Dish] use the same quantities and take half the base time. Each of the four mutagens yields five servings in 30 s. One [FossilEgg], 50 kg of [SlimeGel] and 100 kg of [Water] yield one [LightningSlimeCrystal] in 300 s.\nExclusive recipes take 150 s for one [PuddingSlimeCrystal] from one [PlainCustard] and 1 [RainbowCore] (10 kg). Combine 100 kg of [RoyalGel] with 1 [StarlightCore] (10 kg) or 1 [ExperimentCore] (10 kg) to grow one [StarlightSlimeCrystal] or [ExperimentSlimeCrystal] respectively in 300 s.")}
        };
        static DewBook()
        {
            foreach(var part in RocketSpecs.Parts){
                var mass=part.Mass;
                string note=Pick("研究皇家航天技术后可建造。尺寸 ","Research Royal Spaceflight. Size ")+part.Width+"×"+part.Height+
                    Pick(" 格，建造需要 "," tiles. Build with ")+mass[0].ToString("0")+" kg "+Pick("","of ")+"[RoyalAlloy]";
                if(part==RocketSpecs.Engine)note+=Pick("、10 kg [StarDust]和 2 枚[RainbowCore]（20 kg）"," plus 10 kg of [StarDust] and 2 [RainbowCore] units (20 kg)");
                else if(mass.Length>1){
                    string extra=part==RocketSpecs.Habitat?Pick("玻璃","Glass"):
                        part==RocketSpecs.Drill?Pick("密封圈","Gasket"):
                        part==RocketSpecs.Nosecone?Pick("隔热体","Insulator"):
                        Pick("隔热质或 [GelCeramic]","Insulite or [GelCeramic]");
                    note+=Pick("和 "," and ")+mass[1].ToString("0")+" kg "+Pick("","of ")+extra;
                }
                note+=Pick("。\n",".\n");
                if(part==RocketSpecs.Engine)note+=Pick("建造用的星尘不计入燃料。另装 10 kg [StarDust]，搭配固态氧化剂舱内的 250 kg 固态氧可飞 50 格。起降前清空引擎下方 3×9 格的受热区。",
                    "Construction does not fill the fuel tank. Load another 10 kg of [StarDust] and 250 kg of Solid Oxygen in a Solid Oxidizer Tank for 50 hexes. Keep the heated 3 × 9 area below the engine clear for launch and landing.");
                else if(part.Frozen)note+=Pick("在同一个舱的材料栏里选择一种隔热材料。只装固态氧。每舱 250 kg 可供星尘引擎飞行 50 格。",
                    "Choose one insulation material in the module’s material selector. Load Solid Oxygen only. A full 250 kg tank supplies a Stardust Engine for 50 hexes.");
                else if(part==RocketSpecs.Drill)note+=Pick("装在箭体顶端。出发前检查[Fields]的资源类型，准备对应货舱。装满 1,350 kg 钻石最多可采 54 吨，采气时注意气罐容量。",
                    "Mount at the top. Check the resources in [Fields] and bring matching cargo bays. A full 1,350 kg of Diamond can mine 54 t. Check gas capacity before mining gases.");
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
                Pick("凝露星开局自带四种专属矿带，无需开启混搭。其他开局可在混搭设置中启用史莱姆综合矿带。用钻头前锥开采矿带。固体、液体和气体需要各自的货舱。小型星图的最外环可能更近。","Dewdrop starts include four dedicated ore fields. On other starts, enable the Mixed Slime Ore Field in the mixing settings. Mine fields with a Drillcone. Bring separate cargo modules for solids, liquids and gases. A smaller map may shorten the outer ring range.")));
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
                if(!cap && note.Key=="CookingStation")content=content.Split('\n')[0];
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
