using System;
using System.Collections.Generic;

namespace Pudding.Slimes
{
    // Link tokens use prefab IDs. World objects and encyclopedia pages share the same key.
    internal static class SlimeGuide
    {
        internal sealed class Material
        {
            internal readonly string Id,Name,Intro,Source,Use;
            internal Material(string suffix,string name,string intro,string source,string use)
            { Id="Pudding"+suffix; Name=name; Intro=intro; Source=source; Use=use;
            }
        }
        private static Material Frame(int i)
        {
            var text=SlimeText.Pick("咕噜咕噜——喜欢——主人，\n记得——充电——哔哔——","Whirr whirr — Love — my human,\nRemember — to recharge — Beep beep —");
            if(i==3)return new Material("BionicIV",BionicParts.FrameName(i),
                SlimeText.Pick("请确认航线。实验记录已经备份，准备出发！","Course confirmed. Lab notes backed up. Ready for launch!"),
                SlimeText.Pick("在[SlimeAssembler]或修好的[DerelictAssembler]组装 240 秒。消耗 600 kg [Titanium]、200 kg [RoyalAlloy]、200 kg 塑料、100 kg [RoyalGel]、40 kg 玻璃、4 节[BioBattery]和 1 枚[RainbowCore]（10 kg）。",
                    "Assemble in 240 s at a [SlimeAssembler] or repaired [DerelictAssembler] using 600 kg [Titanium], 200 kg [RoyalAlloy], 200 kg Plastic, 100 kg [RoyalGel], 40 kg Glass, 4 [BioBattery] and one [RainbowCore] (10 kg)."),
                SlimeText.Pick("继承高级机体的工种，还能调配化学品、开展研究和驾驶火箭。","Handles advanced chassis tasks, chemistry, research and rocket piloting."));
            string tasks=i==0
                ? SlimeText.Pick("能搬运物品，也能挖开松软的地层。","Hauls supplies and digs through soft terrain.")
                : i==1
                    ? SlimeText.Pick("能搬运、挖开较硬的岩石，还会运送建材、施工和烹饪。","Hauls supplies, digs through harder rock, delivers building materials, builds and cooks.")
                    : SlimeText.Pick("能搬运、挖掘硬岩和施工，还会烹饪、爬梯子、照料作物和操作设备。","Hauls supplies, digs through harder rock and builds. It can also cook, climb ladders, tend crops and operate machinery.");
            int scale=1<<i;
            string core=BionicParts.GradeCores[i].Substring("Pudding".Length);
            return new Material(BionicParts.Frames[i].Substring("Pudding".Length),BionicParts.FrameName(i),text,
                SlimeText.Fmt("在[SlimeAssembler]或修好的[DerelictAssembler]选择机体。基础工时 {0} 秒。\n• 1 枚[{1}]（10 kg）和 {5} 节[BioBattery]。\n• [Titanium] {2} kg、[SlimeGel] {3} kg、塑料 {3} kg、玻璃 {4} kg。",
                    "Choose this chassis at a [SlimeAssembler] or a repaired [DerelictAssembler]. Base time is {0} s.\n• 1 × [{1}] (10 kg) and {5} × [BioBattery].\n• {2} kg of [Titanium], {3} kg of [SlimeGel], {3} kg of Plastic and {4} kg of Glass.",60*(i+1),core,100*scale,50*scale,5*scale,i+1),
                tasks);
        }

        internal static readonly Material[] Materials={
            new Material("Biochip",BionicParts.ChipName,
                SlimeText.Pick("每枚增加 10 点，与升级获得的属性点统一分配。","Each chip adds 10 points to the same pool as level rewards."),
                SlimeText.Pick("[SlimeWorkbench]每 15 秒焊接 1 枚。\n• 0.75 kg [Titanium]、0.25 kg [TungstenSteel]和 0.5 kg [Flux]。\n• 1 kg 瓶装[Nitrogen]，不能用气管供气。",
                    "A [SlimeWorkbench] makes one chip in 15 s.\n• 0.75 kg of [Titanium], 0.25 kg of [TungstenSteel] and 0.5 kg of [Flux].\n• 1 kg of bottled [Nitrogen]. Gas pipes cannot supply it."),
                SlimeText.Pick("• 在机体面板分配力量、挖掘、建造、农业、机械和烹饪属性。\n• 芯片不会改变移速或解锁工种。拆下后保留配点。",
                    "• Assign points to Strength, Digging, Construction, Botany, Machinery and Cooking on the chassis panel.\n• Chips cannot change movement speed or unlock jobs. Removed chips retain their settings.")),
            Frame(0),Frame(1),Frame(2),Frame(3),
            new Material("TenderGel",SlimeText.Pick("鲜嫩凝胶","Tender Gel"),
                SlimeText.Pick("一团带着浅色纹理的柔嫩凝胶。","Delicate gel with pale marbling."),
                SlimeText.Pick("• [CatSlime]死亡时留下。\n• 幼体掉落 10 kg。成体饿死留下 90 kg 鲜嫩凝胶和 1 枚[MidCore]（10 kg）。\n• 寿终每分裂一枚晶体减少 10 kg 凝胶。","• Left by [CatSlime] on death. Hatchlings yield 10 kg.\n• Starved adults leave 90 kg of gel and 1 [MidCore] (10 kg).\n• Each Crystal produced at old age reduces the gel by 10 kg."),
                SlimeText.Pick("在食物压制器中用 40 kg 鲜嫩凝胶、5 kg 水和 1 kg [Tin]压制一份[TenderCan]，耗时 30 秒。","At a Microbe Musher, press 40 kg of Tender Gel, 5 kg of Water and 1 kg of [Tin] into one [TenderCan] in 30 seconds.")),
            new Material("SlimeGel",SlimeText.Pick("史莱姆凝胶","Slime Gel"),
                SlimeText.Pick("一团柔软的凝胶，轻轻一碰就会颤个不停。史莱姆果冻的弹性就来自它。","This soft gel jiggles at the slightest touch. It gives Slime Jelly its bounce."),
                SlimeText.Fmt("• 初阶史莱姆每摄入 500 千卡食物可产出 10 kg。\n• 部分史莱姆死亡时会留下凝胶。史莱姆蛋或晶体失活或经打蛋器处理（5 秒）后，每枚产出 {0} kg 生蛋和 {1} kg 史莱姆凝胶。\n• 布丁晶体产出的凝胶为焦糖凝胶。",
                    "• Basic Slimes produce 10 kg per 500 kcal eaten.\n• Some Slimes also drop Gel on death.\n• A Slime Egg or Crystal yields {0} kg of Raw Egg and {1} kg of Slime Gel when it loses viability or is processed in an Egg Cracker (5 s).\n• Pudding Slime Crystals yield Caramel Gel instead.",Rules.RawEggKg,Rules.EggGelKg),
                SlimeText.Pick("• 烹饪　加水，在食物压制器中制成[SlimeJelly]。加蔗糖，在电烤炉中制成[SlimeGummy]。\n• 营养液　在任一化学调配台混合 40 kg 凝胶和 60 kg 清水。100 kg 稀释凝胶液沉降后可得 80 kg 初级营养液。\n• 工业　可烧制[GelCeramic]。在高级化学调配台用 1 kg 凝胶和 1 kg 精炼锡制作 2 kg [Flux]。\n• 组装　[BionicI]、[BionicII]和[BionicIII]分别需要 50、100、200 kg。[BionicIV]改用 100 kg [RoyalGel]。\n• 复苏　每枚[FossilEgg]需要 50 kg。\n• 加热　地面上的凝胶升至 70 °C 时等质量转化为粘蛋白。","• Cooking    Mix with Water at a Microbe Musher for [SlimeJelly] or with Sucrose at an Electric Grill for [SlimeGummy].\n• Nutrients    Mix 40 kg of Slime Gel with 60 kg of Water at either Chemical Station. Settling the 100 kg of Diluted Gel yields 80 kg of Basic Nutrient Solution.\n• Industry    Fire [GelCeramic] or mix 1 kg of Gel with 1 kg of Tin at the Advanced Chemical Station to make 2 kg of [Flux].\n• Assembly    [BionicI], [BionicII] and [BionicIII] require 50, 100 and 200 kg, respectively. [BionicIV] uses 100 kg of [RoyalGel] instead.\n• Revival    Each [FossilEgg] takes 50 kg.\n• Heating    Loose Gel on the ground converts to an equal mass of Mucin at 70 °C.")),
            new Material("GelCeramic",SlimeText.Pick("凝釉瓷","Gel-Glazed Ceramic"),
                SlimeText.Pick("掺入史莱姆凝胶烧制的隔热陶瓷。表面覆盖着一层光滑的釉。","An insulating ceramic fired with Slime Gel. A smooth glaze seals its surface."),
                SlimeText.Pick("• 用窑炉将 100 kg 陶瓷、50 kg [SlimeGel]与 25 kg 燃料烧制 40 秒，得到 100 kg 凝釉瓷。\n• 可选原版陶瓷配方中的任一种燃料。","• Fire 100 kg of Ceramic, 50 kg of [SlimeGel] and 25 kg of fuel in a Kiln for 40 seconds to produce 100 kg.\n• Any fuel accepted by the standard Ceramic recipe will work."),
                SlimeText.Pick("• 可作为矿物原料建造建筑和管道，装饰 +20%，过热温度 +250 °C。\n• 建造一座固态氧化剂舱需要 500 kg [RoyalAlloy]。\n• 隔热层可用 100 kg 凝釉瓷或 100 kg 隔热质。","• Use as a raw mineral for buildings and pipes.\n• Grants +20% Decor and +250 °C overheat temperature.\n• A Solid Oxidizer Tank requires 500 kg of [RoyalAlloy].\n• Insulate it with 100 kg of Gel-Glazed Ceramic or 100 kg of Insulite.")),
            new Material("CaramelGel",SlimeText.Pick("焦糖凝胶","Caramel Gel"),
                SlimeText.Pick("布丁史莱姆留下的浓稠糖浆。浇在布丁上，恰好能裹住圆圆的顶。","A thick syrup left by Pudding Slimes. It coats the rounded top of a custard beautifully."),
                SlimeText.Fmt("• [PuddingSlime]每摄入 1,000 千卡产出 5 kg，死亡时也会留下焦糖凝胶。\n• 布丁史莱姆晶体失活或经打蛋器处理（5 秒）后，每枚产出 {0} kg 生蛋和 {1} kg 焦糖凝胶。",
                    "• A [PuddingSlime] produces 5 kg per 1,000 kcal eaten and leaves Caramel Gel on death.\n• Its Crystal yields {0} kg of Raw Egg and {1} kg of Caramel Gel when it loses viability or is processed in an Egg Cracker (5 s).",Rules.RawEggKg,Rules.EggGelKg),
                SlimeText.Pick("• 在燃气灶用一份[PlainCustard]、5 kg 焦糖凝胶和 1 g 食盐制作一份[CaramelCustard]，耗时 30 秒。\n• 制作[AmberBerries]和[CaramelCoconutCup]每份也各需 5 kg 焦糖凝胶。","• At a Gas Range, combine one [PlainCustard], 5 kg of Caramel Gel and 1 g of Table Salt to make one [CaramelCustard] in 30 seconds.\n• A serving of [AmberBerries] or a [CaramelCoconutCup] also uses 5 kg of Caramel Gel.")),
            new Material("RefinedGel",SlimeText.Pick("精炼合金凝胶","Refined Alloy Gel"),
                SlimeText.Pick("光滑史莱姆消化金属后留下的凝胶。黏稠的胶质里泛着金属光泽。","A gel left behind when Smooth Slimes digest metal. Its thick surface has a metallic sheen."),
                SlimeText.Pick("• [SmoothSlime]消化铜、铁、金、铝、钴、镍、锌、钨、[Tin]或[Titanium]时，将一半质量转化为这种凝胶。\n• [BlazingSteelSlime]死亡后也会留下它。","• A [SmoothSlime] converts half the mass of the Copper, Iron, Gold, Aluminum, Cobalt, Nickel, Zinc, Tungsten, [Tin] or [Titanium] it eats into this Gel.\n• A [BlazingSteelSlime] also leaves some behind when it dies."),
                SlimeText.Pick("• 建造[RoyalLab]需要 50 kg。\n• 制作一批[SteelFeed]需要 50 kg。\n• 在金属精炼器中，每批[MemorySteel]消耗 40 kg，每批[TungstenSteel]消耗 20 kg，每批[MetalAdhesive]消耗 10 kg。","• Building a [RoyalLab] takes 50 kg.\n• One batch of [SteelFeed] takes 50 kg.\n• The Metal Refinery uses 40 kg per batch of [MemorySteel], 20 kg per batch of [TungstenSteel] and 10 kg per batch of [MetalAdhesive].")),
            new Material("PoorGel",SlimeText.Pick("贫瘠合金凝胶","Low-Grade Alloy Gel"),
                SlimeText.Pick("这种凝胶里的金属成分较少。要炼出同样多的熔剂，得多备几桶。","This gel contains less metal. It takes a few extra buckets to make the same amount of flux."),
                SlimeText.Pick("[SmoothSlime]摄入贫铀、铅或固态汞后，按原料质量的 30% 排出。","A [SmoothSlime] converts 30% of the mass of any Depleted Uranium, Lead or solid Mercury it eats into this Gel."),
                SlimeText.Pick("在金属精炼器中与石灰制成[MetalAdhesive]。同等产量下用量是[RefinedGel]的 3 倍。","Mix with Lime at a Metal Refinery to make [MetalAdhesive]. The same yield takes three times as much Low-Grade Alloy Gel as [RefinedGel].")),
            new Material("MetalAdhesive",SlimeText.Pick("复合熔剂","Composite Flux"),
                SlimeText.Pick("一种用合金凝胶和石灰调制的膏状熔剂。挤出软管后就能用于冶炼。","A paste made from alloy gel and Lime. Squeeze it from the tube to prepare a batch for smelting."),
                SlimeText.Pick("在金属精炼器中将 10 kg 石灰与 10 kg [RefinedGel]或 30 kg [PoorGel]混合，40 秒制得 10 kg。","At a Metal Refinery, combine 10 kg of Lime with either 10 kg of [RefinedGel] or 30 kg of [PoorGel] to make 10 kg of Flux in 40 seconds."),
                SlimeText.Pick("• 每批[MemorySteel]或[TungstenSteel]需 10 kg。\n• 冶炼一批[RoyalAlloy]需 300 kg 复合熔剂，合计精炼 30 批。\n• 两种制法的产物可以混用。","• Each batch of [MemorySteel] or [TungstenSteel] needs 10 kg.\n• A batch of [RoyalAlloy] needs 300 kg, or 30 refinery batches.\n• Both methods produce the same material.")),
            new Material("RoyalGel",SlimeText.Pick("皇家凝胶","Royal Gel"),
                SlimeText.Pick("一罐泛着金光的紫色凝胶。研究员能从中找到史莱姆文明的技术线索。","A jar of violet gel with a golden shimmer. Researchers study it for clues to Slime technology."),
                SlimeText.Pick("• [PrincessSlime]和[QueenSlime]进食[RainbowJelly]后产出。\n• 每 1,000 千卡分别对应 5 kg 和 12.5 kg。","The [PrincessSlime] and [QueenSlime] produce Royal Gel after eating [RainbowJelly]. Each 1,000 kcal yields 5 kg from the Princess or 12.5 kg from the Queen."),
                SlimeText.Pick("• 组装一台[BionicIV]需要 100 kg。\n• [RoyalLab]每消耗 5 kg 产生 1 点皇族研究。\n• [Nursery]首次启动需注入 100 kg，培育究极阶个体每批也需要 100 kg。","• Each [BionicIV] requires 100 kg.\n• A [RoyalLab] consumes 5 kg per Royal Research point. The [Nursery] needs a one-time charge of 100 kg. Growing an Ultimate Slime also costs 100 kg per batch.")),
            new Material("TungstenSteel",TungstenSteel.Title,
                SlimeText.Pick("银灰色的金属锭在切面上透出冰蓝色的光泽。","An icy blue sheen runs across the facets of this silver-gray ingot."),
                SlimeText.Pick("• 在金属精炼器中用 40 kg 钢、40 kg 钨、10 kg [MetalAdhesive]和 20 kg [RefinedGel]炼制 100 kg 钨钢合金。\n• 每批用时 40 秒，加工损耗 10 kg。","• Refine 40 kg of Steel, 40 kg of Tungsten, 10 kg of [MetalAdhesive] and 20 kg of [RefinedGel] into 100 kg of Tungsten Steel at a Metal Refinery.\n• Each batch takes 40 seconds and consumes 10 kg in processing losses."),
                TungstenSteel.Description+SlimeText.Pick("可用于接受金属或精炼金属的建筑。在[SlimeWorkbench]焊接一枚[Biochip]需要 0.25 kg。\n• [PulseReactor]每冶炼 1000 kg [NeutronAlloy]消耗 700 kg 钨钢合金。","Used in buildings that accept Metal or Refined Metal. Welding one [Biochip] at a [SlimeWorkbench] takes 0.25 kg.\n• A [PulseReactor] uses 700 kg of Tungsten Steel per 1000 kg of [NeutronAlloy].")),
            new Material("NeutronAlloy",NeutronAlloy.Title,
                SlimeText.Pick("这种合金能承受极高的温度，热量却很难从一端传到另一端。","This alloy withstands extreme temperatures, but heat travels slowly through it."),
                SlimeText.Pick("• 在[PulseReactor]中投入 700 kg [TungstenSteel]、200 kg [Katairite]和 100 kg [Diamond]。\n• 装入 3 节[ChargedBioBattery]（3 BE）。300 秒后产出 1000 kg 中子合金，返还 3 节[BioBattery]。",
                    "• Load a [PulseReactor] with 700 kg of [TungstenSteel], 200 kg of [Katairite] and 100 kg of [Diamond].\n• Supply 3 [ChargedBioBattery] units (3 BE). After 300 s, collect 1000 kg of Neutron Alloy and 3 [BioBattery] units."),
                SlimeText.Fmt("• 可用于需要金属、精炼金属或高强度合金的建筑。\n• 用作主材时，建筑过热温度提高 {0} ℃。基础过热温度为 75 ℃ 的设备可提高到 {1} ℃。\n• 导热率仅为 {2}。持续发热的设备仍需冷却。",
                    "• Use in buildings that accept Metal, Refined Metal or High-Strength Alloy.\n• As a primary material, it raises the overheat temperature by {0} °C. A building that normally overheats at 75 °C can reach {1} °C.\n• Thermal conductivity is only {2}. Machinery that generates heat still needs cooling.",
                    NeutronAlloy.Overheat,75f+NeutronAlloy.Overheat,NeutronAlloy.Conductivity)),
            new Material("MemorySteel",SlimeText.Pick("记忆钢","Memory Steel"),
                SlimeText.Pick("这种银蓝色合金似乎记得自己原来的形状。只要建筑还没彻底损坏，细小的裂痕就会慢慢合拢。","This silvery blue alloy seems to remember its original shape. Small cracks slowly close as long as the building has not broken down."),
                SlimeText.Pick("• 在金属精炼器中加入 50 kg 钢、40 kg [RefinedGel]和 10 kg [MetalAdhesive]。\n• 每批用时 40 秒，产出 60 kg 记忆钢，加工损耗 40 kg。","• Combine 50 kg of Steel, 40 kg of [RefinedGel] and 10 kg of [MetalAdhesive] at a Metal Refinery.\n• Each 40-second batch yields 60 kg.\n• Processing consumes the remaining 40 kg."),
                SlimeText.Pick("• 可用于要求金属或精炼金属的建筑。\n• 指定使用钢的配方仍需钢。导热率 40，比热容 0.52，熔点 1,800 ℃。\n• 以记忆钢为主材的建筑，过热温度提高 225 ℃，装饰度提高 10%。\n• 连续 10 秒未再受损后，建筑每秒恢复最大耐久度的 1%。\n• 完全损坏后无法自行修复。","• Suitable for buildings that accept Metal or Refined Metal.\n• Recipes that specify Steel still require Steel.\n• Thermal conductivity 40, specific heat capacity 0.52, melting point 1,800 °C.\n• Using Memory Steel as the primary material raises a building’s overheat temperature by 225 °C and Decor by 10%.\n• After 10 seconds without further damage, the building recovers 1% of its maximum durability per second.\n• A fully broken building cannot repair itself.")),
            new Material("RoyalAlloy",SlimeText.Pick("皇家合金","Royal Alloy"),
                SlimeText.Pick("一种耐高温、导热快的特制合金。淡紫色的表面镶着醒目的金边。","A special alloy that withstands high temperatures and conducts heat quickly. A golden rim frames its pale violet surface."),
                SlimeText.Pick("研究皇家冶金后，在分子熔炉中冶炼。每批 120 秒，产出 3,000 kg。\n• 导热质 2,000 kg、异构树脂 100 kg、钻石 500 kg。\n• [MetalAdhesive] 300 kg。\n• 1 枚[RainbowCore]（10 kg）和 10 枚[SteelCore]（共 100 kg）。","After Royal Metallurgy, use a Molecular Forge. Each 120 s batch yields 3,000 kg.\n• 2,000 kg of Thermium, 100 kg of Isoresin and 500 kg of Diamond.\n• 300 kg of [MetalAdhesive].\n• 1 [RainbowCore] (10 kg) and 10 [SteelCore] units (100 kg total)."),
                SlimeText.Pick("• 可用于需要金属矿石或精炼金属的建筑。\n• 组装一台[BionicIV]需要 200 kg。\n• 养殖　建造[AdvancedDish]和[Nursery]。\n• 皇家航天技术解锁后，可建造以下火箭舱件。\n• 皇家太空员舱　1,500 kg 合金和 200 kg 玻璃。\n• 固态氧化剂舱　500 kg 合金，另选 100 kg [GelCeramic]或隔热质。\n• 强化大型货舱　1,000 kg 合金。\n• 环轨货舱、皇家基础前锥、钻头前锥　各 400 kg 合金。\n• 星尘引擎　3,000 kg 合金。","• Suitable for buildings that accept Metal Ore or Refined Metal.\n• Each [BionicIV] requires 200 kg.\n• Ranching    Build an [AdvancedDish] or [Nursery].\n• Royal Spaceflight unlocks these rocket modules.\n• Royal Spacefarer Module    1,500 kg of alloy and 200 kg of Glass.\n• Solid Oxidizer Tank    500 kg of alloy plus 100 kg of [GelCeramic] or Insulation.\n• Reinforced Large Cargo Bay    1,000 kg of alloy.\n• Orbital Cargo Bay, Royal Basic Nosecone and Drillcone    400 kg of alloy each.\n• Stardust Engine    3,000 kg of alloy.")),
            new Material("StarDust",SlimeText.Pick("星尘","Stardust"),
                SlimeText.Pick("流星带来的细小微粒，落地后仍泛着微光。星尘引擎靠它在星际间航行。","Tiny grains carried by meteors still glimmer after landing. They fuel the Stardust Engine on interplanetary journeys."),
                SlimeText.Pick("[StarlightSlime]在夜间召唤的流星有 5% 的概率带来 5 kg 星尘。","Each meteor summoned at night by a [StarlightSlime] has a 5% chance to bring 5 kg of Stardust."),
                SlimeText.Pick("• 建造星尘引擎需 10 kg 星尘和 2 枚[RainbowCore]（20 kg），首次加满内仓另需 10 kg 星尘。\n• 每格消耗 200 g 星尘与 5 kg 固态氧。\n• 仅接受固态氧化剂舱内的固态氧。\n• 培育星辉史莱姆需要[StarlightCore]。","• Building a Stardust Engine takes 10 kg of Stardust and 2 [RainbowCore] units (20 kg).\n• Filling the internal tank takes another 10 kg of Stardust.\n• Each hex costs 200 g of Stardust and 5 kg of Solid Oxygen supplied by a Solid Oxidizer Tank.\n• Growing a Starlight Slime requires a [StarlightCore].")),
            new Material("BasicCore",SlimeText.Pick("初阶史莱姆核心","Basic Slime Core"),
                SlimeText.Pick("初阶史莱姆体内凝成的小核心。加入不同的材料，就能培育出偏好截然不同的后代。","A small core formed inside a basic Slime. Different additives can steer its offspring toward very different diets."),
                SlimeText.Pick("初阶史莱姆成年后死亡会留下 1 枚核心（10 kg），包含[BlueSlime]、[VerdantSlime]、[MudSlime]、[FrostSlime]、[AmberSlime]和[TidalSlime]。","Adult Basic Slimes leave 1 Core (10 kg) when they die. These include [BlueSlime], [VerdantSlime], [MudSlime], [FrostSlime], [AmberSlime] and [TidalSlime]."),
                SlimeText.Pick("• 组装[BionicI]消耗 1 枚（10 kg）。\n• 在[Dish]或[AdvancedDish]中加入芦苇纤维制作[FiberFeed]，也可加入精炼金属制作[MetalFeed]。","Assembling a [BionicI] consumes one core (10 kg). In a [Dish] or [AdvancedDish], add Reed Fiber for a [FiberFeed] or Refined Metal for a [MetalFeed].")),
            new Material("MidCore",SlimeText.Pick("中阶核心","Intermediate Core"),
                SlimeText.Pick("这种核心能与塑料或精炼合金凝胶结合。培养皿里的配料决定了它会变成哪种诱变食物。","This core binds with Plastic or Refined Alloy Gel. The ingredients in the culture dish determine which mutation food it becomes."),
                SlimeText.Pick("• 成年[MossySlime]、[CatSlime]或[SmoothSlime]死亡后留下 1 枚（10 kg）。\n• [LightCore]耗尽后也会转化为中阶核心。","One Core (10 kg) is left by an adult [MossySlime], [CatSlime] or [SmoothSlime] on death. An expired [LightCore] also becomes an Intermediate Core."),
                SlimeText.Pick("• 组装[BionicII]消耗 1 枚（10 kg）。\n• 在[Dish]或[AdvancedDish]中，每批用 1 枚中阶核心（10 kg），加入 50 kg 塑料制成 5 份[PlasticFeed]，或加入 50 kg [RefinedGel]制成 5 份[SteelFeed]。","• Assembling a [BionicII] consumes one core (10 kg).\n• At a [Dish] or [AdvancedDish], combine 1 Intermediate Core (10 kg) with 50 kg of Plastic for 5 servings of [PlasticFeed] or 50 kg of [RefinedGel] for 5 servings of [SteelFeed].")),
            new Material("HighCore",SlimeText.Pick("高阶核心","Advanced Core"),
                SlimeText.Pick("高阶史莱姆留下的珍贵核心。即使由核能核心衰变而来，它也不再释放辐射。","A rare core left by advanced Slimes. Even one formed from a spent Nuclear Core no longer emits radiation."),
                SlimeText.Pick("成年[ResinSlime]死亡后留下 1 枚（10 kg）。[NuclearCore]衰变后也可获得。","One Core (10 kg) is left by an adult [ResinSlime] on death. Also obtained when a [NuclearCore] decays."),
                SlimeText.Pick("组装[BionicIII]消耗 1 枚（10 kg）。适合留作赠礼。若要培育炽钢史莱姆，可用[MidCore]制作[SteelFeed]。","Assembling a [BionicIII] consumes one core (10 kg). Makes a fine gift. To breed a Blazing Steel Slime, use a [MidCore] to make [SteelFeed].")),
            new Material("LightCore",SlimeText.Pick("荧光核心","Luminous Core"),
                SlimeText.Pick("流萤史莱姆留下的一小团光。光芒耗尽后，便只剩下一颗中阶核心。","A little light left behind by a Firefly Slime. Once the glow fades, an Intermediate Core remains."),
                SlimeText.Pick("• 成年[FireflySlime]死亡后留下 1 枚（10 kg）。\n• 每千克发出 1,800 勒克斯，完整一枚为 18,000 勒克斯，堆叠时亮度相加，范围仍为 5 格。","• One Core (10 kg) is left by an adult [FireflySlime] on death.\n• Each kg emits 1,800 lux, or 18,000 lux per full Core.\n• Stacking increases brightness while the range stays at 5 tiles."),
                SlimeText.Pick("• 各批独立发光 10 周期，耗尽后转为[MidCore]。\n• 储存期间到期会停止发光，取出后完成转化。\n• 选中后按住 Shift 并点击核心可逐份查看耐久。","• Each batch shines for 10 cycles, then becomes a [MidCore].\n• If it expires in storage, the light goes out immediately and conversion occurs upon removal.\n• Select the Core, then Shift-click it to inspect each portion's remaining lifetime.")),
            new Material("NuclearCore",SlimeText.Pick("核能核心","Nuclear Core"),
                SlimeText.Pick("这颗核心离开伽马史莱姆后仍会释放辐射。堆得越多，附近的辐射就越强。","This core keeps emitting radiation after leaving a Gamma Slime. Larger piles produce stronger radiation nearby."),
                SlimeText.Pick("• 成年[GammaSlime]死亡后留下 1 枚（10 kg）。\n• 每千克每周期辐射 250 拉德，完整一枚每周期为 2,500 拉德，堆叠时强度相加，半径仍为 4 格。","• One Core (10 kg) is left by an adult [GammaSlime] on death.\n• Each kg emits 250 rads per cycle, or 2,500 per full Core.\n• Stacking increases intensity while the radius stays at 4 tiles."),
                SlimeText.Pick("• 各批独立辐射 20 周期，耗尽后转为[HighCore]。\n• 储存期间到期会停止辐射，取出后完成转化。\n• 选中后按住 Shift 并点击核心可逐份查看耐久。","• Each batch emits radiation for 20 cycles, then becomes a [HighCore].\n• If it expires in storage, radiation stops immediately and conversion occurs upon removal.\n• Select the Core, then Shift-click it to inspect each portion's remaining lifetime.")),
            new Material("LightningCore",SlimeText.Pick("闪电核心","Lightning Core"),
                SlimeText.Pick("这枚金黄色的核心偶尔会迸出微小的电火花。","Tiny sparks occasionally jump across this golden core."),
                SlimeText.Pick("成年[LightningSlime]死亡后留下 1 枚（10 kg）。","One Core (10 kg) is left by an adult [LightningSlime] on death."),
                SlimeText.Pick("• 在[SlimeWorkbench]用 1 枚闪电核心（10 kg）、20 kg [Titanium]和 10 kg [Flux]制作一节[BioBattery]，耗时 20 秒。\n• 闪电核心不能用作赠礼。","• At a [SlimeWorkbench], combine 1 Lightning Core (10 kg), 20 kg of [Titanium] and 10 kg of [Flux] to make one [BioBattery] in 20 seconds.\n• Lightning Cores cannot be given as gifts.")),
            new Material("SteelCore",SlimeText.Pick("钢化核心","Tempered Core"),
                SlimeText.Pick("炽钢史莱姆留下的坚硬核心。它能承受冶炼皇家合金时的高温。","A hard core left behind by a Blazing Steel Slime. It withstands the heat of refining Royal Alloy."),
                SlimeText.Pick("成年[BlazingSteelSlime]死亡后留下 1 枚（10 kg）。","One Core (10 kg) is left by an adult [BlazingSteelSlime] on death."),
                SlimeText.Pick("可留作赠礼，或在分子熔炉中用 10 枚（100 kg）参与冶炼一批[RoyalAlloy]。培育炽钢史莱姆使用[SteelFeed]。","Save it for a gift or use 10 Cores (100 kg) per batch of [RoyalAlloy] at a Molecular Forge. Use [SteelFeed] to breed Blazing Steel Slimes.")),
            new Material("RainbowCore",SlimeText.Pick("彩虹核心","Rainbow Core"),
                SlimeText.Pick("柔和的彩光在这颗心形核心里流动。不同的转化条件会让它变成两种截然不同的核心。","Soft colors flow through this heart-shaped core. It can transform into two very different kinds of core."),
                SlimeText.Pick("• [QueenSlime]能自由活动、储能超过 85% 且幸福度至少为 10 时，每累计 5 周期产出 1 枚（10 kg）。\n• 皇族成员死亡时也会留下 1 枚（10 kg）。","• The [QueenSlime] produces 1 Core (10 kg) every 5 active cycles while free to move, with over 85% energy and at least 10 Happiness.\n• Members of the royal family also leave 1 Rainbow Core (10 kg) each on death."),
                SlimeText.Pick("• 组装一台[BionicIV]需要 1 枚（10 kg）。\n• 建造星尘引擎需 2 枚（20 kg）。\n• 冶炼一批[RoyalAlloy]需 1 枚（10 kg），用[PlainCustard]培育[PuddingSlime]也需 1 枚（10 kg）。\n• 可用量达到 1 kg 即可转化，无需凑齐整枚。\n• 交给实验体 52B 可等量换取[ExperimentCore]，强光照射则可等量获得[StarlightCore]。","• Each [BionicIV] requires one core (10 kg).\n• A Stardust Engine takes 2 Cores (20 kg).\n• Each batch of [RoyalAlloy] takes 1 Core (10 kg).\n• Culturing a [PuddingSlime] with [PlainCustard] also takes 1 Core (10 kg).\n• A portion of at least 1 kg converts by mass into [ExperimentCore] when fed to Experiment 52B or [StarlightCore] under intense light.")),
            new Material("ExperimentCore",SlimeText.Pick("实验体核心","Experiment Core"),
                SlimeText.Pick("这颗核心与实验体 52B 有着奇妙的联系。用它培育出的史莱姆也能分泌树液。","This core has a curious connection to Experiment 52B. Slimes grown from it can also produce Resin."),
                SlimeText.Pick("• 把至少 1 kg 可取用的[RainbowCore]放在实验体 52B 的进食范围内，等它进食后交换。\n• 成年[ExperimentSlime]死亡后也会留下 1 枚（10 kg）。","Leave at least 1 kg of available [RainbowCore] in reach of Experiment 52B. An adult [ExperimentSlime] also drops 1 Core (10 kg) on death."),
                SlimeText.Pick("完成皇家生物技术后，在[AdvancedDish]用 1 枚实验体核心（10 kg）和 100 kg [RoyalGel]培育一枚[ExperimentSlimeCrystal]，耗时 300 秒。","After researching Royal Biotechnology, combine 1 Experiment Core (10 kg) and 100 kg of [RoyalGel] in an [AdvancedDish] to grow one [ExperimentSlimeCrystal] in 300 seconds.")),
            new Material("StarlightCore",SlimeText.Pick("星辉核心","Starlight Core"),
                SlimeText.Pick("一颗储满光能的核心。它能孕育出靠光照补充能量的星辉史莱姆。","A core brimming with light. It can grow into a Starlight Slime that draws energy from illumination."),
                SlimeText.Pick("• 将至少 1 kg 可取用的[RainbowCore]放在地面，在 100,000 勒克斯或更强的光照下累计照射 600 秒，等量转化。\n• 成年[StarlightSlime]死亡后也会留下 1 枚（10 kg）。","Expose at least 1 kg of loose [RainbowCore] to 100,000 Lux or more for a total of 600 seconds. An adult [StarlightSlime] also drops 1 Core (10 kg) on death."),
                SlimeText.Pick("完成皇家生物技术后，在[AdvancedDish]用 1 枚星辉核心（10 kg）和 100 kg [RoyalGel]培育一枚[StarlightSlimeCrystal]，耗时 300 秒。","After researching Royal Biotechnology, combine 1 Starlight Core (10 kg) and 100 kg of [RoyalGel] in an [AdvancedDish] to grow one [StarlightSlimeCrystal] in 300 seconds.")),
            new Material("FiberFeed",SlimeText.Pick("纤维核心","Fiber Core"),
                SlimeText.Pick("一份拌入芦苇纤维的诱变食物。吃过它的史莱姆更容易生出毛茸茸的后代。","A mutation food mixed with Reed Fiber. Slimes that eat it are more likely to have fluffy offspring."),
                SlimeText.Pick("用 1 枚[BasicCore]（10 kg）和 2 kg 芦苇纤维在[Dish]或[AdvancedDish]中制作。","Combine 1 [BasicCore] (10 kg) with 2 kg of Reed Fiber in a [Dish] or an [AdvancedDish]."),
                SlimeText.Pick("喂给初阶史莱姆可提高产生[MossySlime]后代的概率。","Feed to a Basic Slime to increase the chance of a [MossySlime] hatchling.")),
            new Material("MetalFeed",SlimeText.Pick("金属化核心","Metallic Core"),
                SlimeText.Pick("将精炼金属融入初阶核心制成的诱变食物。它能让下一代更有可能以矿石为食。","A mutation food made by infusing a basic core with refined metal. The next generation is more likely to eat ore."),
                SlimeText.Pick("用 1 枚[BasicCore]（10 kg）和 50 kg 精炼金属（铜、铁、金、铝、钴、镍、锌、钨、[Tin]或[Titanium]）在[Dish]或[AdvancedDish]中制作。","Combine 1 [BasicCore] (10 kg) with 50 kg of refined metal (Copper, Iron, Gold, Aluminum, Cobalt, Nickel, Zinc, Tungsten, [Tin] or [Titanium]) in a [Dish] or an [AdvancedDish]."),
                SlimeText.Pick("喂给初阶史莱姆可提高产生[SmoothSlime]后代的概率。","Feed to a Basic Slime to increase the chance of a [SmoothSlime] hatchling.")),
            new Material("PlasticFeed",SlimeText.Pick("塑料核心","Plastic Core"),
                SlimeText.Pick("一种专为绒苔史莱姆调制的诱变食物。它能提高后代成为脂晶史莱姆的机会。","A mutation food prepared for Mossy Slimes. It increases the chances of Resin Slime offspring."),
                SlimeText.Pick("用 1 枚[MidCore]（10 kg）和 50 kg 塑料在[Dish]或[AdvancedDish]中制作。","Combine 1 [MidCore] (10 kg) with 50 kg of Plastic in a [Dish] or an [AdvancedDish]."),
                SlimeText.Pick("喂给[MossySlime]可提高产生[ResinSlime]后代的概率。","Feed to a [MossySlime] to increase the chance of a [ResinSlime] hatchling.")),
            new Material("SteelFeed",SlimeText.Pick("高阶金属化核心","Advanced Metallic Core"),
                SlimeText.Pick("这种诱变食物以中阶核心为底，裹着精炼合金凝胶。光滑史莱姆吃下它后，更容易繁育出炽钢史莱姆。","An Intermediate Core coated in Refined Alloy Gel. Smooth Slimes that eat it are more likely to produce Blazing Steel Slimes."),
                SlimeText.Pick("用 1 枚[MidCore]（10 kg）和 50 kg [RefinedGel]在[Dish]或[AdvancedDish]中制作。","Combine 1 [MidCore] (10 kg) with 50 kg of [RefinedGel] in a [Dish] or an [AdvancedDish]."),
                SlimeText.Pick("喂给[SmoothSlime]可提高产生[BlazingSteelSlime]后代的概率。","Feed to a [SmoothSlime] to increase the chance of a [BlazingSteelSlime] hatchling.")),
            new Material("BottledCluster",BottledCluster.Title,BottledCluster.Blurb,BottledCluster.Offer,BottledCluster.Display),
            new Material("SantaHat",SlimeText.Pick("圣诞帽","Santa Hat"),
                SlimeText.Pick("帽檐下的小金铃还在轻响。","A tiny bell jingles under the brim."),
                SlimeText.Pick("与喜悦的[CatSlime]拥抱后获得。","Hug a joyful [CatSlime]."),
                SlimeText.Pick("可放在展示台上，也可在无限贸易站的「藏品」中出售，每顶 100 贸易点。","Display it on a pedestal or sell it under Collectibles at an Infinite Trading Post for 100 credits.")),
            new Material("FluoritePowder",SlimeText.Pick("萤石粉","Fluorite Powder"),
                SlimeText.Pick("细小的晶粒在暗处泛着微光。","Tiny crystals glimmer in the dark."),
                SlimeText.Pick("在碎石机中粉碎 100 kg [Fluorite]，40 秒得到 5 kg 萤石粉和 95 kg 沙子。","A Rock Crusher processes 100 kg of [Fluorite] into 5 kg of Fluorite Powder and 95 kg of Sand in 40 seconds."),
                SlimeText.Pick("3 kg 粉和 0.1 份荧光菇种子可为 1,000 千卡食物调味。食用后夜晚全职业属性 +5，每摄入 1,000 千卡持续 1 周期。","3 kg of powder and 0.1 Glowcap Seed season 1,000 kcal. Grants +5 to all professional attributes at night for one cycle per 1,000 kcal eaten.")),
            new Material("FossilEgg",SlimeText.Pick("尘封化石蛋","Dusty Fossil Egg"),
                SlimeText.Pick("这枚古老的蛋裹着一层硬壳，里面还留有一丝生机。","A trace of life remains beneath the hardened shell of this ancient egg."),
                SlimeText.Pick("翻找遗迹中的普通储物柜，或到富钛星的[DerelictAssembler]附近寻找[FossilLocker]。","Search a regular locker in the ruins or the [FossilLocker] near the [DerelictAssembler] on the Titanium Asteroid."),
                SlimeText.Pick("• 化石蛋不能直接孵化。\n• 在[Dish]或[AdvancedDish]加入 50 kg [SlimeGel]和 100 kg 清水，可复苏出 1 枚[LightningSlimeCrystal]。\n• 普通培养皿需要 600 秒，高级培养皿需要 300 秒。","• A fossil cannot hatch directly. Revive it in a [Dish] or [AdvancedDish] with 50 kg of [SlimeGel] and 100 kg of Water to obtain one [LightningSlimeCrystal].\n• This takes 600 seconds in the standard dish or 300 in the advanced dish.")),
            new Material("ChargedBioBattery",SlimeText.Pick("满-生物电池","Charged Bio Battery"),
                SlimeText.Pick("金色闪电表示这节电池已充满，储存了 1 BE。","The gold bolt marks a fully charged cell holding 1 BE."),
                SlimeText.Pick("将[BioBattery]放在[LightningRod]周围 4 格内的地面或储物箱中。每次放电会充满最近的一节可用电池。","Place an [BioBattery] on the ground or in storage within 4 tiles of a [LightningRod]. Each discharge fills the nearest available cell."),
                SlimeText.Pick("• [PulseReactor]每批氮化钛或皇家溶剂消耗 1 节，冶炼一批[NeutronAlloy]消耗 3 节。\n• 完成后返还等量的[BioBattery]，可以再次充电。","• Each [PulseReactor] batch of Titanium Nitride or Royal Solvent uses 1 charged cell. A batch of [NeutronAlloy] uses 3.\n• Each spent cell returns as an [BioBattery] and can be recharged.")),
            new Material("BioBattery",SlimeText.Pick("空-生物电池","Empty Bio Battery"),
                SlimeText.Pick("空-生物电池可用于组装仿生机体。充入 1 BE 后变为满-生物电池。","Use an Empty Bio Battery to assemble a bionic chassis. Charging it with 1 BE produces a Charged Bio Battery."),
                SlimeText.Pick("[SlimeWorkbench]每 20 秒制作 1 节。\n• 1 枚[LightningCore]（10 kg）、20 kg [Titanium]和 10 kg [Flux]。\n• 无需氮气。",
                    "A [SlimeWorkbench] makes one cell in 20 s.\n• 1 [LightningCore] (10 kg), 20 kg of [Titanium] and 10 kg of [Flux].\n• No nitrogen required."),
                SlimeText.Pick("• [BionicI]用 1 节，[BionicII]用 2 节，[BionicIII]用 3 节，[BionicIV]用 4 节。\n• 装机后，机体会在[BionicStation]充电。\n• [LightningRod]每次放电会将 4 格内最近的一节可用空电池充成[ChargedBioBattery]。可放在地面或储物箱中。[PulseReactor]冶炼一批[NeutronAlloy]需要 3 节满电池。",
                    "• [BionicI] uses 1 cell, [BionicII] uses 2, [BionicIII] uses 3, and [BionicIV] uses 4.\n• Installed cells recharge at a [BionicStation].\n• Each discharge from a [LightningRod] turns the nearest available empty cell within 4 tiles into a [ChargedBioBattery]. Cells may be on the ground or in storage. Each batch of [NeutronAlloy] at a [PulseReactor] needs 3 charged cells."))
        };

        internal static readonly Dictionary<string,string> Foods=new Dictionary<string,string>{
            {FruitKitchen.Amber,FruitKitchen.Berries.Guide},
            {FruitKitchen.Toast,FruitKitchen.Coconut.Guide},
            {FruitKitchen.Dew,FruitKitchen.Lemon.Guide},
            {FruitKitchen.Punch,FruitKitchen.Fruit.Guide},
            {FruitPrep.Peeled,SlimeText.Pick(
                "• 在厨房备料台剥开 1 颗[Lemon]，得到 1 颗去皮柠檬和 200 g [LemonPeel]。\n• 果肉重 800 g，提供 600 千卡，基础保鲜期为 8 周期。\n• 每份[RainbowJelly]需要 2 颗去皮柠檬。",
                "• Peel one [Lemon] at a Kitchen Prep Table for one Peeled Lemon and 200 g of [LemonPeel].\n• The fruit weighs 800 g, provides 600 kcal and keeps for 8 cycles.\n• Each [RainbowJelly] takes two peeled lemons.")},
            {FruitPrep.Meat,SlimeText.Pick(
                "• 在厨房备料台剥开 1 颗[Coconut]，得到 1 份椰肉和 1 个[CoconutShell]。\n• 椰肉重 2 kg，提供 1600 千卡，可直接食用，也可配上椰壳烤成[CaramelCoconutCup]。",
                "• Open one [Coconut] at a Kitchen Prep Table for one serving of Coconut Meat and one [CoconutShell].\n• The 2 kg serving provides 1600 kcal.\n• Eat it raw or bake it in its shell for a [CaramelCoconutCup].")},
            {Goods.Coconut,SlimeText.Fmt("• 烹饪原料，每颗重 {0} kg，基础保鲜期为 {1} 周期。\n• 硫磺海沙岸的椰子树每串结 3 颗。\n• 整颗椰子可播种，椰肉榨出的椰汁可加蔗糖酿酒。\n• 在厨房备料台开壳可得 1 份可食用的[CoconutMeat]和 1 个[CoconutShell]。",
                               "• A cooking ingredient weighing {0} kg per fruit. Keeps for {1} cycles.\n• Coconut Palms on the shores of the Sulfur Sea bear three fruits at a time.\n• Plant whole coconuts or make wine from Coconut Juice and Sucrose.\n• Crack one at a Kitchen Prep Table to obtain one serving of edible [CoconutMeat] and one [CoconutShell].",Goods.CoconutKg,Goods.CoconutDays)},
            {Goods.Bubbleberry,SlimeText.Pick(
                "• 每串 1,600 千卡，品质 0，基础保质期 8 周期。\n• 可直接食用。制作 1 份[AmberBerries]或[BerryJelly]均需 1 串。\n• 再用这份果冻制作[RainbowJelly]时，还需另加 1 串。",
                "1,600 kcal per cluster, quality 0, base shelf life of 8 cycles.\nEat fresh or use one cluster to make [AmberBerries] or [BerryJelly]. Turning that jelly into [RainbowJelly] takes one more cluster.")},
            {Goods.Cap,SlimeText.Pick(
                "每份 2,400 千卡，品质 0，基础保质期 8 周期。\n采收成熟的荧光菇可获得 1 份菇伞。可直接食用，也可在电动烤炉上制成 1 份煎蘑菇。",
                "2,400 kcal per serving, quality 0, base shelf life of 8 cycles.\nHarvest a ripe Glowcap for one crown. Eat it raw or cook it on an Electric Grill to make one Fried Mushroom.")},
            {Goods.TenderCan,SlimeText.Pick(
                "每罐 3,000 千卡，品质 +3，基础保质期 30 周期。复制人吃下的热量计入「肉食主义者」成就。\n在食物压制器中用 40 kg [TenderGel]、5 kg 水和 1 kg [Tin]制成 1 罐。",
                "3,000 kcal per can, quality +3, base shelf life of 30 cycles. Calories eaten by Duplicants count toward Carnivore.\nUse 40 kg of [TenderGel], 5 kg of Water and 1 kg of [Tin] in a Microbe Musher to make one can.")},
            {Goods.Jelly,SlimeText.Pick(
                "• 每份 1,200 千卡，品质 0，基础保质期 8 周期。\n• 在食物压制器中用 40 kg [SlimeGel]和 5 kg [Water]制成 1 份，基础工时 15 秒。\n• 加 1 串[Bubbleberry]，可在电动烤炉上制成[BerryJelly]。",
                "1,200 kcal per serving, quality 0, base shelf life of 8 cycles.\nPress 40 kg of [SlimeGel] and 5 kg of [Water] in a Microbe Musher for 15 s. Cook one serving with one [Bubbleberry] cluster on an Electric Grill to make [BerryJelly].")},
            {Goods.Berry,SlimeText.Pick(
                "• 每份 3,000 千卡，品质 +2，基础保质期 12 周期。\n• 在电动烤炉上用 1 份[SlimeJelly]和 1 串[Bubbleberry]制成。\n• 可在燃气灶上进一步制成[RainbowJelly]。",
                "3,000 kcal per serving, quality +2, base shelf life of 12 cycles.\nCook one [SlimeJelly] with one [Bubbleberry] cluster on an Electric Grill. Use the result in [RainbowJelly] at a Gas Range.")},
            {Goods.Gummy,SlimeText.Pick(
                "每份 1,600 千卡，品质 +1，基础保质期 30 周期。\n在电动烤炉上用 40 kg [SlimeGel]和 2 kg 蔗糖熬制。保质期长，适合长途运输。",
                "1,600 kcal per serving, quality +1, base shelf life of 30 cycles.\nCook 40 kg of [SlimeGel] with 2 kg of Sucrose on an Electric Grill. The gummies keep well on long trips.")},
            {Goods.RoyalFood,SlimeText.Pick(
                "• 每份 8,000 千卡，品质 +6，基础保质期 20 周期。\n• 复制人食用后获得「甜蜜动力」，全属性 +3。每吃下 1,000 千卡增加 1 周期，与[CaramelCustard]共用计时，属性加成不叠加。\n• 在燃气灶上用 1 份[BerryJelly]、3 粒冰霜麦粒、1 粒火椒粒、1 串[Bubbleberry]、2 颗[PeeledLemon]、1 颗虫果和 2 kg 蔗糖制成。\n• [PrincessSlime]和[QueenSlime]只吃这种果冻。\n• 每消化完整一份，公主产出 40 kg [RoyalGel]，女王产出 100 kg。\n• 偏好热量可以累积，耗尽前幸福度 +2。",
                "• 8,000 kcal per serving, quality +6, base shelf life of 20 cycles.\n• Grants Duplicants Sweet Motivation (+3 to all attributes). Every 1,000 kcal eaten adds one cycle to the timer shared with [CaramelCustard]. The bonus does not stack.\n• At a Gas Range, combine 1 [BerryJelly], 3 Sleet Wheat Grains, 1 Pincha Peppernut, 1 [Bubbleberry] cluster, 2 [PeeledLemon]s, 1 Grubfruit and 2 kg of Sucrose.\n• The [PrincessSlime] and [QueenSlime] eat only this jelly.\n• Digesting a full serving yields 40 kg of [RoyalGel] from the Princess or 100 kg from the Queen.\n• Calories from favorite foods accumulate and grant +2 Happiness until depleted.")},
            {Goods.Plain,SlimeText.Pick(
                "• 每份 4,000 千卡，品质 +3，基础保质期 8 周期。\n• 在电动烤炉上用 10 kg 咸乳、2 kg 蔗糖、1 kg 生蛋和 1 粒冰霜麦粒制成。\n• 可继续制作[CaramelCustard]，也可在[AdvancedDish]中用 1 份普通布丁和 1 枚[RainbowCore]（10 kg）培育 1 枚[PuddingSlimeCrystal]。",
                "• 4,000 kcal per serving, quality +3, base shelf life of 8 cycles.\n• Cook 10 kg of Brackene, 2 kg of Sucrose, 1 kg of Raw Egg and 1 Sleet Wheat Grain on an Electric Grill.\n• Use the pudding for [CaramelCustard] or combine one serving with 1 [RainbowCore] (10 kg) in an [AdvancedDish] to grow one [PuddingSlimeCrystal].")},
            {Goods.Caramel,SlimeText.Pick(
                "• 每份 6,000 千卡，品质 +6，基础保质期 16 周期。\n• 复制人食用后获得「甜蜜动力」，全属性 +3。每吃下 1,000 千卡增加 1 周期，与[RainbowJelly]共用计时，属性加成不叠加。\n• 在燃气灶上用 1 份[PlainCustard]、5 kg [CaramelGel]和 1 g 食盐制成。\n• 这是[PuddingSlime]最喜欢的甜点，偏好热量耗尽前幸福度 +2。\n• 也可在无限贸易站的「食物」中出售，每份 60 贸易点。",
                "• 6,000 kcal per serving, quality +6, base shelf life of 16 cycles.\n• Grants Duplicants Sweet Motivation (+3 to all attributes). Every 1,000 kcal eaten adds one cycle to the timer shared with [RainbowJelly]. The bonus does not stack.\n• Combine 1 [PlainCustard], 5 kg of [CaramelGel] and 1 g of Table Salt at a Gas Range.\n• This favorite dessert grants a [PuddingSlime] +2 Happiness until its calories from favorite foods run out.\n• Each serving sells for 60 credits under Food at an Infinite Trading Post.")}
        };

        internal static string GiftText(Material m)
        {
            foreach(var gift in RoyalGift.All) if(gift.id==m.Id)
                return (SlimeText.Fmt("• 温顺的[PrincessSlime]每吃 {1} kg，好感度 +{0}。\n• 每周期各类赠礼合计最多吃 {2} kg，等于 1 枚完整核心的重量。赠礼不补充热量。","• A tame [PrincessSlime] gains +{0} Affinity per {1} kg eaten.\n• All gifts share a limit of {2} kg per cycle, the weight of one full Core.\n• Gifts provide no calories.",RoyalGift.Points(gift.tenthsPerKg),gift.kg,RoyalGift.DailyKg));
            return null;
        }
    }
}
