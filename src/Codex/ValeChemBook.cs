using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;
using W=Pudding.Slimes.Chemistry.WetIds;
using C=Pudding.Slimes.Chemistry.CoreProcessing;
using P=Pudding.Slimes.PuddingPuffpodConfig;

namespace Pudding.Slimes
{
    // Native element pages use numeric SimHashes. Loose goods use their prefab IDs.
    // Keep the native entries in their original categories and link them from Materials.
    internal static partial class ValeChemBook
    {
        static readonly Dictionary<string,string> aliases=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        static string Plain(string s)=>STRINGS.UI.StripLinkFormatting(s).Trim();
        static string N(double n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
        static string Key(string id)=>CodexCache.FormatLinkID(id);
        static string ElementKey(string id)=>SlimeElementGuide.Page(id);
        static Element Matter(string id)=>ElementLoader.FindElementByHash(W.HashOf(id));
        internal static void Alias(string id,string title,string key)
        {
            aliases[id]=key;
            if(!string.IsNullOrEmpty(title))aliases[Plain(title)]=key;
        }
        internal static bool Resolve(string label,out string key)
        {
            if(aliases.TryGetValue(label,out key) && CodexCache.entries.TryGetValue(key,out var page))
                return page!=null && !page.disabled;
            return false;
        }

        // Plants are generated before elements and foods. Resolve links from the
        // actual prefabs in that pass, without caching names from a previous save.
        internal static string Link(string id)
        {
            string key=Key(id);
            if(CodexCache.entries.TryGetValue(key,out var page) && !page.disabled)
                return STRINGS.UI.FormatAsLink(Plain(page.name),key);
            var element=Matter(id);
            if(element!=null && !element.disabled)
                return STRINGS.UI.FormatAsLink(Plain(element.name),ElementKey(id));
            var obj=Assets.TryGetPrefab(id);
            if(obj!=null)return STRINGS.UI.FormatAsLink(Plain(obj.GetProperName()),key);
            if(id==ValeRules.Statue)return Pick("史莱姆雕像","Slime Sculpture");
            return "";
        }

        static ContentContainer Block(string title,string body)
        {
            return new ContentContainer(new List<ICodexWidget>{
                new CodexSpacer(),new CodexText(title,CodexTextStyle.Subtitle),new CodexText(body)
            },ContentContainer.ContentLayout.Vertical);
        }

        static CodexEntry Find(Dictionary<string,CodexEntry> pages,string id,bool material)
        {
            var e=material?Matter(id):null;
            if(material && (e==null || e.disabled))return null;
            var obj=material?null:Assets.TryGetPrefab(id);
            if(!material && (obj==null || obj.HasTag(GameTags.DeprecatedContent) || obj.HasTag(GameTags.HideFromCodex)
                || !Game.IsCorrectDlcActiveForCurrentSave(obj.GetComponent<KPrefabID>())))return null;
            string key=material?ElementKey(id):Key(id);
            if(!CodexCache.entries.TryGetValue(key,out var page))
            {
                string title=material?Plain(e.name):Plain(obj.GetProperName());
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(title,rows);
                var image=material?Def.GetUISprite(e):Def.GetUISprite(obj);
                if(image.first!=null)CodexEntryGenerator.GenerateImageContainers(new[]{image},rows,ContentContainer.ContentLayout.Horizontal);
                if(material)CodexEntryGenerator_Elements.GenerateElementDescriptionContainers(e,rows);
                else CodexEntryGenerator_Elements.GenerateMadeAndUsedContainers(obj.PrefabID(),rows);
                page=new CodexEntry(SlimeBook.Category,rows,title){
                    icon=image.first,iconColor=image.second,parentId=SlimeBook.Category};
                CodexCache.AddEntry(key,page);
            }
            if(page.disabled)return null;
            pages[key]=page;
            Alias(id,page.name,key);
            return page;
        }

        internal static void Attach(Dictionary<string,CodexEntry> pages)
        {
            aliases.Clear();
            int before=pages.Count,assays=0;
            void Entry(string id,string message,bool element=true)
            {
                var page=Find(pages,id,element);
                if(page!=null)page.contentContainers.Add(Block(Pick("来源与用途","Sources and Uses"),message));
            }
            void Item(string id,string message)=>Entry(id,message,false);
            void EntryRecovery(string id,string message)
            {
                if(pages.TryGetValue(ElementKey(id),out var page))
                    page.contentContainers.Add(Block(Pick("回收核心粉末","Core Powder Recovery"),message));
            }
            Item(PopTrial.Powder,SlimeText.Fmt(
                "• {0}每批耗时 20 秒，产出 50 kg 封装火药。\n• {1}由碎石机处理工业污泥获得。每批另需 1 kg {2}作包装。\n• 一批成品可用于制作 90 kg {3}。也可直接喂普通苦力怕史莱姆，每千克提供 50 千卡，产出 1 kg 沙子。",
                "• The {0} produces 50 kg of Packaged Gunpowder in 20 s.\n• Recover {1} from Industrial Sludge in a Rock Crusher. Each batch also needs 1 kg of {2} for packaging.\n• One batch supplies enough for 90 kg of {3}. Uncharged Creeper Slimes can also eat it directly for 50 kcal/kg and excrete an equal mass of Sand.",
                Link(AdvancedMix.Id),Link(ValeGoods.Potash),Link(P.FiberId),Link(PopTrial.Token)));
            string tntNote=SlimeText.Fmt("• {0}，{2} 秒　{3} kg {1} + {4} kg 沙子 → {5} kg TNT。\n• 成品直接落地，可通过运输轨道运送。",
                "• {0}, {2} s    {3} kg of {1} + {4} kg of Sand → {5} kg of TNT.\n• Drops on the floor and can be moved by Conveyor Rail.",
                Link(AdvancedMix.Id),Link(PopTrial.Powder),PopTrial.MixSeconds,PopTrial.PowderKg,PopTrial.SandKg,PopTrial.BatchKg);
            if(BlastGuide.Dispenser!=null)
                tntNote+=SlimeText.Fmt("\n• 使用{0}投放。","\n• Launched by the {0}.",Link(BlastGuide.Dispenser));
            if(BlastGuide.Generator!=null)
                tntNote+=SlimeText.Fmt("\n• {0}可收集附近的爆震能。","\n• The {0} collects energy from nearby blasts.",Link(BlastGuide.Generator))+BlastGuide.TntCollection;
            tntNote+=Fmt("\n• {0}培养{1}时，每轮消耗 {2} kg。失败自动重试，TNT 不足时暂停。",
                "\n• The {0} consumes {2} kg per attempt to culture a {1}. Retries pause until enough TNT arrives.",
                Link(PulseReactorConfig.ID),Link(PopTrial.Output),PopTrial.AttemptKg);
            tntNote+=Pick("\n• 每 10 kg TNT 对范围内的复制人和小动物造成 5 点伤害，50 kg 造成 25 点。同格按总质量计算，多个爆心的伤害可叠加。爆心合计不足 20 kg 时半径 4 格，达到 20、40、80、160 kg 时分别为 5、6、7、8 格。\n• 散落、轨道和建筑库存里的 TNT 都能连锁引爆，脉冲反应釜密闭仓除外。\n• 发射的 TNT 在水平飞行结束并落地后才参与连锁。出膛 5 秒后，即使仍在空中也会爆炸。",
                "\n• TNT deals 5 damage per 10 kg to Duplicants and critters in range. A 50 kg blast deals 25 damage. Mass is combined within a cell and hits from separate blasts stack. The radius starts at 4 tiles and increases to 5, 6, 7 or 8 tiles at 20, 40, 80 or 160 kg in the same cell.\n• Loose TNT, rail cargo and stored TNT can detonate in a chain, except inside the sealed Pulse Reactor.\n• Launched TNT can chain only after horizontal travel ends and it lands. Its fuse expires five seconds after launch, even in midair.");
            Item(PopTrial.Token,tntNote+Pick("\n• 两种苦力怕史莱姆都喜爱 TNT，闪电苦力怕只吃 TNT。每千克提供 50 千卡，产出 1 kg 沙子。消耗完这些热量前幸福度 +2。","\n• Both Creeper Slime forms favor TNT. Lightning Creeper Slimes eat it exclusively. Each kilogram supplies 50 kcal and yields 1 kg of Sand. The +2 Happiness bonus lasts until those calories are spent.")+"\n• "+BlastGuide.Destruction+"\n• "+BlastGuide.AlloyProtection+"\n• "+BlastGuide.Immunity);
            string soil=Link(ValeSoil.Soil),dirty=Link(ValeMatter.Dirty),dust=Link(W.Dust);
            string liquid=Link(W.Diluted),nutrient=Link(W.Nutrient),concentrate=Link(W.Rich);
            string floc=Link(W.Floc),sediment=Link(W.Mud),gel=Link(Goods.Gel);
            string fiber=Link(P.FiberId),oil=Link(Solvents.PlantOil),royal=Link(Solvents.Royal);
            string royalGel=Link("PuddingRoyalGel"),spent=Link(ExtractOrder.Spent);

            Item(ValeGoods.Potash,SlimeText.Fmt("• 碎石机，40 秒　10 kg {0} → 5 kg 钾盐 + 5 kg {1}。\n• 可用于制作{2}。",
                "• Rock Crusher, 40 s　10 kg of {0} → 5 kg of Potash + 5 kg of {1}.\n• Used to make {2}.",Link(Seawater.Sludge),Link("Clay"),Link(PopTrial.Powder)));
            Entry(ValeSoil.Soil,SlimeText.Fmt("• 在史莱姆湿谷的泥土中采集。\n• 泥浆分离器，20 秒　100 kg 凝胶土 → 90 kg 泥土 + 10 kg {0}。\n• 加热至 125 ℃　95% 变为泥土，其余变为蒸汽。",
                                    "• Found in dirt deposits in Slime Vale.\n• Sludge Press, 20 s　100 kg of Gel Soil → 90 kg of Dirt + 10 kg of {0}.\n• At 125 °C, 95% becomes Dirt and the rest becomes Steam.",dirty));
            Entry(ValeMatter.Dirty,SlimeText.Fmt("• 用泥浆分离器处理{0}获得。\n• 基础或高级调配台　40 kg 瓶装污浊凝胶 + 60 kg 清水 → 100 kg {1}。\n• −20 ℃ 冻结。125 ℃ 分解为等量泥土和蒸汽。",
                                       "• Process {0} in a Sludge Press.\n• Basic or Advanced Chemical Station　40 kg of bottled Dirty Gel + 60 kg of Water → 100 kg of {1}.\n• Freezes at −20 °C. At 125 °C it splits evenly into Dirt and Steam.",soil,liquid));
            Item(W.Dust,SlimeText.Fmt("• 碎石机，40 秒　100 kg {0} → 5 kg 粉尘 + 95 kg 沙子。\n• 调配　20 kg 粉尘 + 80 kg 清水 → 100 kg {1}。将清水换成等量乙醇，得到 100 kg {2}。",
                            "• Rock Crusher, 40 s　100 kg of {0} → 5 kg of dust + 95 kg of Sand.\n• Mix 20 kg of dust with 80 kg of Water for 100 kg of {1}. Use 80 kg of Ethanol instead for 100 kg of {2}.",Link(Dewdrop.Rock),liquid,Link(W.AlcoholGel)));
            Entry(W.Diluted,SlimeText.Fmt("• 基础或高级化学调配台，每批 100 kg。\n• 液体　40 kg {0}或等量{1} + 60 kg 清水。\n• 粉尘　20 kg {2} + 80 kg 清水。\n• 接管　高级台右下绿口接沉降桶左上白口。\n• 配置　两端选管道，桶选水基。\n• 静置 {5} 秒　产出 80 kg {3}和 20 kg {4}。\n• 加速　加 1 kg {6}，用时 {7} 秒，底泥增至 21 kg。\n• −6 ℃ 冻结。110 ℃ 分解为约 4.9% 泥土和 95.1% 蒸汽。",
                                "• Either Chemical Station produces 100 kg per batch.\n• Liquid　40 kg of {0} or {1} + 60 kg of Water.\n• Dust　20 kg of {2} + 80 kg of Water.\n• Pipe the advanced station’s lower right outlet to the tank’s upper left inlet.\n• Set both ends to pipe mode. Select water on the tank.\n• Settle for {5} s to obtain 80 kg of {3} and 20 kg of {4}.\n• Add 1 kg of {6} to cut the wait to {7} s and raise the sediment yield to 21 kg.\n• Freezes at −6 °C. At 110 °C it yields about 4.9% Dirt and 95.1% Steam.",gel,dirty,dust,nutrient,sediment,WetChemSettings.SettleSeconds,floc,WetChemSettings.AcceleratedSeconds));
            Item(W.Floc,SlimeText.Fmt("• 化学调配台　1 kg {0} + 4 kg 沙子 → 5 kg 絮凝剂。\n• {2}　水基或醇基每 100 kg {1}或{3}使用 1 kg。勾选后缺料暂停，取消勾选则自然沉降。\n• 库存低于 {4} kg 时请求补至 {5} kg，加工和排料时可配送。\n• 含硫海水　每 100 kg 必须加 1 kg 絮凝剂。",
                            "• Chemical Station　1 kg of {0} + 4 kg of Sand → 5 kg of Flocculant.\n• {2} uses 1 kg per 100 kg of {1} or {3} when enabled. It waits if short. Disable for natural settling.\n• Below {4} kg, request a refill to {5} kg, even while processing or draining.\n• Each 100 kg of Sulfurous Seawater requires 1 kg of Flocculant.",gel,liquid,Link(W.Settle),Link(W.AlcoholGel),WetSeparation.FlocRefillKg,WetSeparation.FlocCapacityKg));
            Item(W.Mud,SlimeText.Fmt("• 沉降{0}每批得到 20 kg 底泥，加絮凝剂时得到 21 kg。\n• 静置 100 kg {1}可得 15 kg 底泥。\n• {2}，20 秒　30 kg 凝胶底泥 + 10 kg 泥土 + 10 kg 磷矿 → 50 kg 肥料。",
                           "• Each batch of {0} yields 20 kg of sediment, or 21 kg with Flocculant.\n• Settling 100 kg of {1} yields 15 kg of sediment.\n• {2}, 20 s　30 kg of Gel Sediment + 10 kg of Dirt + 10 kg of Phosphorite → 50 kg of Fertilizer.",liquid,Link(PlantBlend.Id),Link(AdvancedMix.Id)));
            Entry(W.Nutrient,SlimeText.Fmt("• 基础或高级化学调配台　40 kg {0} + 60 kg 清水 → 100 kg {1}。\n• 沉降桶　装好滤网并选择水基。每批得到 80 kg 初级营养液，可灌溉{2}和{4}。\n• 酵母培养　分离用 1 kg，扩培用 700 g，均可在普通或高级培养皿中进行。\n• 连续蒸馏　满速每 20 秒处理 100 kg，得到 95 kg 清水和 5 kg {3}。浓缩液以 105 ℃ 排出。\n• 换热　蒸汽在机内冷凝。清水和回流液的温度取决于冷却液的温度、流量和比热。\n• −3 ℃ 冻结。直接加热至 105 ℃ 时，水以蒸汽析出。",
                                 "• Basic or Advanced Chemical Station　40 kg of {0} + 60 kg of Water → 100 kg of {1}.\n• Fit a filter mesh and select water mode. Each batch yields 80 kg of Basic Nutrient Solution for irrigating {2} and {4}.\n• Use 1 kg to isolate yeast or 700 g to propagate it in either Culture Dish.\n• Continuous distillation at full speed processes 100 kg every 20 s into 95 kg of Water and 5 kg of {3}. Concentrate exits at 105 °C.\n• Internal condensation　Coolant temperature, flow and specific heat set both outlet temperatures.\n• Freezes at −3 °C. Direct heating to 105 °C releases the water as Steam.",gel,liquid,Link(ValeRules.Berry),concentrate,Link(LemonRules.Tree)));
            Entry(W.AlcoholGel,SlimeText.Fmt("• 调配　40 kg {0} + 60 kg 乙醇，或 20 kg {1} + 80 kg 乙醇。\n• 醇基沉降　静置 {5} 秒，每 100 kg 得 80 kg {2}和 20 kg {3}。\n• 加速　加 1 kg {4}，用时 {6} 秒，底泥增至 21 kg。\n• −45 ℃ 冻结。89 ℃ 分解为乙醇蒸气和泥土。",
                                   "• Mix 40 kg of {0} with 60 kg of Ethanol, or 20 kg of {1} with 80 kg of Ethanol.\n• Select ethanol mode. After {5} s each 100 kg yields 80 kg of {2} and 20 kg of {3}.\n• Add 1 kg of {4} to cut the wait to {6} s and raise sediment output to 21 kg.\n• Freezes at −45 °C. At 89 °C it breaks down into Ethanol Gas and Dirt.",dirty,dust,Link(W.AlcoholFeed),sediment,floc,WetChemSettings.SettleSeconds,WetChemSettings.AcceleratedSeconds));
            Entry(W.AlcoholFeed,SlimeText.Fmt("• 由{0}沉降制得。仅供提纯，不能直接灌溉。\n• 醇基蒸馏　每 80 kg 得 4 kg {1}和 76 kg 回收乙醇。\n• 浓缩液以 84 ℃ 排出。乙醇蒸气在机内与冷却液换热后冷凝。\n• −55 ℃ 冻结。直接加热至 84 ℃ 会释放乙醇蒸气，析出 5% 浓缩营养液。",
                                    "• Settle {0} to obtain this solution. Use it for purification only. It cannot irrigate crops.\n• Ethanol mode　80 kg yields 4 kg of {1} and 76 kg of recovered Ethanol.\n• Concentrate exits at 84 °C. Coolant condenses ethanol vapor inside the unit.\n• Freezes at −55 °C. Heating to 84 °C releases ethanol vapor and leaves 5% concentrate.",Link(W.AlcoholGel),concentrate));
            Entry(W.Rich,SlimeText.Fmt("• 蒸馏 100 kg {0}或{1}可得 5 kg。\n• 可供普通或皇家晶床培育一批结晶。泡泡莓无法直接吸收。\n• −24 ℃ 冻结。135 ℃ 分解为 40% 泥土和 60% 蒸汽。",
                             "• Distill 100 kg of {0} or {1} to obtain 5 kg.\n• This supplies one batch in a standard or royal crystal bed. Bubbleberry Bushes cannot absorb it directly.\n• Freezes at −24 °C. At 135 °C it yields 40% Dirt and 60% Steam.",nutrient,Link(W.AlcoholFeed)));
            foreach(string id in new[]{ValeMatter.Dirty,W.Diluted,W.Nutrient,W.Rich,W.AlcoholGel,W.AlcoholFeed,Solvents.PlantOil,Solvents.Royal})
            {
                string ice=ValeMatter.FrozenId(id);
                Entry(ice,SlimeText.Fmt("冷却{0}可使其冻结。融化后恢复为原液，重新液化后才能通过液体管道输送。",
                              "Cool {0} to freeze it. Melt the solid back into the original liquid before pumping it through liquid pipes.",Link(id)));
            }

            string mesh=Link(FiberFilter.Id),sea=Link(Seawater.Sea);
            string blend=Link(PlantBlend.Id);
            Item(FiberFilter.Id,FiberNote(FiberFilter.Id,Link));
            SeaTransition.Attach();
            string sludge=Link(Seawater.Sludge),sulfur=Link("Sulfur"),polluted=Link("DirtyWater");
            Entry(Seawater.Sea,SlimeText.Fmt("• 可从{6}开采，用液体货舱运回。\n• 热分离　100 kg 海水加热至 112 ℃ → 85 kg {0} + 10 kg {1} + 5 kg {2}。\n• 沉降　无法自然沉降。每 100 kg 必须加 1 kg {3}。\n• 静置 {4} 秒　产出 85 kg {0}、10 kg {1}和 6 kg {2}。\n• −15 ℃ 冻结为{5}。",
                                   "• Mine it at the {6} and transport it in a Liquid Cargo Tank.\n• Heat 100 kg to 112 °C for 85 kg of {0}, 10 kg of {1} and 5 kg of {2}.\n• Natural settling does not work. Add 1 kg of {3} per 100 kg in the Settling Tank.\n• After {4} s, collect 85 kg of {0}, 10 kg of {1} and 6 kg of {2}.\n• Freezes into {5} at −15 °C.",polluted,sulfur,sludge,floc,WetChemSettings.AcceleratedSeconds,Link(Seawater.Ice),DewBook.Token(SlimeField.Mixed.id.Substring(7))));
            Entry(Seawater.Ice,SlimeText.Fmt("融化后还原为{0}。","Melts back into {0}.",sea));
            Entry(Seawater.Sludge,SlimeText.Fmt("• 混合废液沉降每批得到 25 kg 工业污泥。\n• 热分离　100 kg {0}留下 5 kg 工业污泥。\n• 沉降　额外加入的 1 kg {1}也会沉积，共得 6 kg 污泥。\n• 过热　每 100 kg 精华萃取液或精华原浆留下 10 kg 污泥。\n• 冻结或沸腾　每 100 kg {2}留下 10 kg 污泥，等量{3}留下 {4} kg。\n• 用途　送入{5}制成{6}。\n• 碎石机，40 秒　10 kg 工业污泥 → 5 kg {7} + 5 kg {8}。",
                                      "• Each batch of Mixed Effluent yields 25 kg of Industrial Sludge.\n• Heating 100 kg of {0} leaves 5 kg of Industrial Sludge.\n• In a Settling Tank, the extra 1 kg of {1} also settles, giving 6 kg in total.\n• Overheating 100 kg of extract or slurry leaves 10 kg of sludge.\n• Freezing or boiling 100 kg of {2} leaves 10 kg of sludge. The same mass of {3} leaves {4} kg.\n• Process it in {5} to make {6}.\n• Rock Crusher, 40 s　10 kg of Industrial Sludge → 5 kg of {7} + 5 kg of {8}.",sea,floc,spent,blend,ValeMatter.BlendSolidsKg,Link("Compost"),Link("Dirt"),Link(ValeGoods.Potash),Link("Clay")));
            Item(P.FiberId,FiberNote(P.FiberId,Link));
            Item(BionicParts.Flux,SlimeText.Fmt("• {0}，20 秒　1 kg {1} + 1 kg {2} → 2 kg 助焊剂。\n• {3}用量　每枚{4}消耗 0.5 kg，每节{5}消耗 10 kg。\n• 冶炼记忆钢和钨钢合金需另制复合熔剂。",
                                      "• {0}, 20 s　1 kg of {1} + 1 kg of {2} → 2 kg of Soldering Flux.\n• At the {3}, each {4} uses 0.5 kg and each {5} uses 10 kg.\n• Make Composite Flux separately for smelting Memory Steel and Tungsten Steel.",Link(AdvancedMix.Id),Link(FieldMinerals.Tin),gel,Link(BionicParts.Bench),Link(BionicParts.Chip),Link(FossilLockerConfig.Battery)));
            Item(FruitPrep.Peel,SlimeText.Fmt("• {4}　1 颗{0} → 1 颗{1} + 200 g 柠檬皮。\n• {5}　10 颗的果皮 + 38 kg {2} + 60 kg 清水 → 100 kg {3}。",
                                    "• {4}　1 {0} → 1 {1} + 200 g of Lemon Peel.\n• {5}　Peels from 10 lemons + 38 kg of {2} + 60 kg of Water → 100 kg of {3}.",Link(LemonRules.Fruit),Link(FruitPrep.Peeled),fiber,blend,Link(PrepTableConfig.ID),Link(MilkPressConfig.ID)));
            Item(FruitPrep.Shell,SlimeText.Fmt("• {2}　1 颗{0} → 1 份{1} + 1 个椰壳。\n• 每个椰壳重 2 kg，可单独储存。",
                                     "• {2}　1 {0} → 1 serving of {1} + 1 Coconut Shell.\n• Each shell weighs 2 kg and can be stored separately.",Link(Goods.Coconut),Link(FruitPrep.Meat),Link(PrepTableConfig.ID)));
            Entry(PlantBlend.Id,SlimeText.Fmt("• {14}，40 秒　2 kg {0} + 38 kg {1} + 60 kg {2} → 100 kg 植物混合液。\n• {15}　选择「植物混合液」，装好{3}，静置 300 秒。无需絮凝剂。\n• 出料　右下绿口排出 25 kg {4}，左下蓝口排出 60 kg {5}，最后落下 15 kg {6}。\n• 降至 {7} ℃ 得 {8} kg {9}。升至 {10} ℃ 得 {8} kg {11}。\n• 两种相变每 100 kg 都留下 {12} kg {13}，无法取得精油。",
                                    "• {14}, 40 s　2 kg of {0} + 38 kg of {1} + 60 kg of {2} → 100 kg of Plant Blend.\n• Select Plant Blend in the {15}. Fit a {3} and wait 300 s. No flocculant needed.\n• Lower right (green)　25 kg of {4}. Lower left (blue)　60 kg of {5}. Then 15 kg of {6} drops.\n• Cooling to {7} °C yields {8} kg of {9}. Heating to {10} °C yields {8} kg of {11}.\n• Either phase change leaves {12} kg of {13} per 100 kg. Neither recovers oil.",Link(FruitPrep.Peel),fiber,Link("Water"),mesh,oil,polluted,sediment,ValeMatter.BlendFreezeC,PlantBlend.WaterKg,Link("Ice"),ValeMatter.BlendBoilC,Link("Steam"),ValeMatter.BlendSolidsKg,sludge,Link(MilkPressConfig.ID),Link(W.Settle)));
            string SolventPhase(string id,int freezeC,int hotC)
            {
                string frozen=Link(ValeMatter.FrozenId(id));
                string gas=Link("CarbonDioxide"),coal=Link("Carbon");
                const int solid=ValeMatter.CoalPercent;
                return SlimeText.Fmt("\n• {1} ℃ 凝固为{0}。融化后可等量回收原液。\n• {2} ℃ 分解　每 100 kg 生成 {3} kg {4}和 {5} kg {6}，无法还原。",
                           "\n• Freezes into {0} at {1} °C. Melting recovers all of the solvent.\n• At {2} °C, each 100 kg breaks down irreversibly into {3} kg of {4} and {5} kg of {6}.",frozen,freezeC,hotC,100-solid,gas,solid,coal);
            }
            Entry(Solvents.PlantOil,SlimeText.Fmt("• {4}　100 kg {0} → 25 kg 植物精油。\n• 用作萃取剂时，基础萃取率为 55%。\n• 在{3}中用 40 kg 植物精油、10 kg {1}和 1 节满-生物电池制成 50 kg {2}。",
                                        "• {4}　100 kg of {0} yields 25 kg of Plant Oil.\n• Base extraction yield as a solvent is 55%.\n• In a {3}, combine 40 kg of Plant Oil, 10 kg of {1} and one charged Bio Battery to produce 50 kg of {2}.",blend,royalGel,royal,Link(PulseReactorConfig.ID),Link(W.Settle))+SolventPhase(Solvents.PlantOil,ValeMatter.OilFreezeC,ValeMatter.OilBreakdownC));
            Entry(Solvents.Royal,SlimeText.Fmt("• {3}，30 秒　10 kg {0} + 40 kg {1} + 1 节满-生物电池 → 50 kg 皇家溶剂 + 1 节空-生物电池。\n• 基础萃取率为 80%。装入{2}可提高到 100%。",
                                     "• {3}, 30 s　10 kg of {0} + 40 kg of {1} + one charged Bio Battery → 50 kg of Royal Solvent and one empty Bio Battery.\n• Adding a {2} raises the base extraction yield from 80% to 100%.",royalGel,oil,Link(Extraction.Crystal(true,4)),Link(PulseReactorConfig.ID))+SolventPhase(Solvents.Royal,ValeMatter.RoyalFreezeC,ValeMatter.RoyalBreakdownC));
            for(int solvent=0;solvent<ExtractPhases.BySolvent.Length;solvent++){
                var spec=ExtractPhases.BySolvent[solvent];
                var order=new ExtractOrder(1,solvent,0);
                Entry(spec.Waste,SlimeText.Fmt("• 使用{0}的Ⅰ～Ⅲ级精华萃取液在 {1} ℃ 冻结成废料。\n• 回温至 {2} ℃，等质量融为{3}。\n• 精华已失活，无法再蒸馏出原浆或溶剂。",
                                     "• Tier I–III extracts made with {0} freeze into this waste at {1} °C.\n• At {2} °C it melts into an equal mass of {3}.\n• The essence is inactive. Distillation can no longer recover slurry or solvent.",Link(order.Agent),spec.ColdC,ExtractPhases.RaffinateFreezeC,spent));
            }
            Entry(AmmoniaMatter.Mixed,SlimeText.Fmt("• {0}，20 秒　100 kg {1} + 50 kg {2} → 150 kg 混合废液。左中接萃余液，左上接氨水。\n• {3}选择混合废液，装好滤网。静置 300 秒，主出口排出 125 kg 污染水，另得 25 kg {4}。\n• −8 ℃ 冻结或 106 ℃ 沸腾会分解为 90% 冰或蒸汽与 10% 工业污泥。",
                "• {0}, 20 s　100 kg {1} + 50 kg {2} → 150 kg Mixed Effluent. Feed Raffinate at middle left and Aqueous Ammonia at upper left.\n• Select Mixed Effluent on the {3} and install a mesh. After 300 s, collect 125 kg of Polluted Water and 25 kg of {4}.\n• Freezing at −8 °C or boiling at 106 °C yields 90% Ice or Steam and 10% Industrial Sludge.",
                Link(AdvancedMix.Id),Link(ExtractOrder.Spent),Link(AmmoniaMatter.Solution),Link(W.Settle),Link(Seawater.Sludge)));
            Entry(ExtractOrder.Spent,SlimeText.Fmt("• 调配　每 100 kg 萃余液与 50 kg 氨水制成 150 kg 混合废液。\n• 萃取　精华萃取器的 2 号口排出萃余液。\n• 蒸馏　每 100 kg 精华萃取液产出 45 kg 瓶装萃余液。\n• 融化　三种萃取废料均融为萃余液。\n• 每 100 kg 萃余液在 {1} ℃ 冻结，得到 90 kg {0}和 10 kg {4}。\n• 同量在 {3} ℃ 沸腾，得到 90 kg {2}和 10 kg {4}。两种相变都无法回收精华或溶剂。",
                                         "• Mix 100 kg of Raffinate with 50 kg of Aqueous Ammonia for 150 kg of Mixed Effluent.\n• Raffinate leaves the Essence Extractor through outlet 2.\n• Distilling 100 kg of extract yields 45 kg of bottled raffinate.\n• All three kinds of extraction waste melt into raffinate.\n• Freezing 100 kg at {1} °C gives 90 kg of {0} and 10 kg of {4}.\n• Boiling the same mass at {3} °C gives 90 kg of {2} and 10 kg of {4}. Neither recovers essence or solvent.",Link("Ice"),ExtractPhases.RaffinateFreezeC,Link("Steam"),ExtractPhases.RaffinateBoilC,sludge));
            for(int tier=1;tier<=3;tier++)
            {
                string powder=C.Powder(tier),solution=C.Solution(tier),slurry=C.Slurry(tier);
                string core=Link(C.Input(tier)),tierName=ValeGoods.Tiers[tier-1];
                string sand=C.Sand(tier)>0?SlimeText.Fmt("，另得 {0} kg 沙子"," and {0} kg of Sand",C.Sand(tier)):"";
                Item(powder,SlimeText.Fmt("• 研磨　碎石机用 40 秒粉碎 1 枚完整的{0}（{1} kg），得到 {2} kg 粉末{3}。\n• 基础或高级化学调配台　1 kg 粉末 + 9 kg 瓶装清水 → 10 kg {4}。\n• 回收　冻结或煮沸溶液均可取回全部粉末。",
                                "• Rock Crusher　Crush 1 whole {0} ({1} kg) in 40 s for {2} kg of powder{3}.\n• Basic or Advanced Chemical Station　1 kg of powder + 9 kg of bottled Water → 10 kg of {4}.\n• Freeze or boil the solution to recover all of the powder.",core,C.CoreKg,C.Dust(tier),sand,Link(solution)));
                Alias(W.HashOf(PhaseSolids.Residue(tier)).ToString(),null,Key(powder));
                var order=new ExtractOrder(tier,0,0);
                assays+=Assays(pages,order,slurry,solution,spent);
                Entry(solution,SlimeText.Fmt("• 调配　1 kg {0}溶于 9 kg 清水。\n• 接管　左上口接同级核心溶液，右上口接萃取剂。\n• 萃取　按质量比 2∶1 连续处理，缺料时减速。\n• 基础萃取率　乙醇 30%，植物精油 55%，皇家溶剂 80%。\n• 出料　1 号口排出{1}，2 号口排出{2}。",
                                   "• Dissolve 1 kg of {0} in 9 kg of Water.\n• Feed matching Core Solution at the upper left and solvent at the upper right.\n• The extractor runs continuously at a 2∶1 mass ratio. Low supply slows it down.\n• Base yield　Ethanol 30%, Plant Oil 55%, Royal Solvent 80%.\n• Outlet 1 delivers {1}. Outlet 2 delivers {2}.",Link(powder),Link(order.Id),spent));
                var source=Matter(solution);
                if(source!=null){
                    string cold=GameUtil.GetFormattedTemperature(source.lowTemp),hot=GameUtil.GetFormattedTemperature(source.highTemp);
                    EntryRecovery(solution,SlimeText.Fmt("• 冷却　100 kg 溶液降至 {0}，得到 90 kg {1}和 10 kg {2}。\n• 加热　升至 {3}，得到 90 kg {4}和等量粉末。回收的粉末可重新调配。",
                                               "• Cool 100 kg of solution to {0} for 90 kg of {1} and 10 kg of {2}.\n• Heat to {3} for 90 kg of {4} and the same amount of powder. Reuse the powder in a fresh batch.",cold,Link("Ice"),Link(powder),hot,Link("Steam")));
                }
                string fractions=tier==1?Pick("活性","active"):tier==2?Pick("活性和聚合","active and polymer"):Pick("活性、聚合和奇异","active, polymer and exotic");
                string frozenSlurry=ValeMatter.FrozenId(slurry);
                int freeze=ValeMatter.SlurryFreezeC(tier),hotLimit=ValeMatter.SlurryBreakdownC(tier);
                Entry(frozenSlurry,SlimeText.Fmt("升温至 {0} ℃ 后，等质量融回{1}，等级保持不变。",
                                       "At {0} °C it melts back into an equal mass of {1} of the same tier.",freeze,Link(slurry)));
                Entry(slurry,SlimeText.Fmt("• 先萃取{0}，再将萃取液送入蒸馏器，选定对应等级和萃取剂。\n• 原浆保留核心等级，产量取决于萃取率。\n• {1} 级原浆含{2}成分，可用独立储液库保存。\n• 降至 {4} ℃ 冻结为{3}，融化后保留等级。\n• 升至 {5} ℃，每 100 kg 分解为 90 kg {6}和 10 kg {7}，无法还原。",
                                 "• Extract {0}, then select the matching tier and solvent on the Distiller.\n• Slurry keeps its core tier. Yield depends on the extraction rate.\n• Tier {1} slurry contains {2} fractions. Keep it in a separate Liquid Reservoir.\n• Freezes into {3} at {4} °C. Thawing preserves the tier.\n• At {5} °C, each 100 kg breaks down irreversibly into 90 kg of {6} and 10 kg of {7}.",Link(solution),tierName,fractions,Link(frozenSlurry),freeze,hotLimit,Link("CarbonDioxide"),sludge));
            }

            for(int grade=1;grade<=4;grade++)foreach(bool isRoyal in new[]{false,true})
            {
                string type=Link(isRoyal?"PuddingRainbowCore":"PuddingHighCore");
                string bed=Link(isRoyal?TrialFacilities.Royal:TrialFacilities.Bed);
                string input=isRoyal?royalGel:gel;
                int gelKg=TrialBedRules.GelPerBatch(isRoyal);
                string bonus=N(Extraction.BonusHundredths(isRoyal,grade)/100d);
                string seconds=isRoyal?"600":"300";
                string unit=bonus=="1"?Pick("个百分点。","percentage point."):Pick("个百分点。","percentage points.");
                Item(Extraction.Crystal(isRoyal,grade),SlimeText.Fmt("• 培育　在{0}中放入晶种{1}。\n• 投料　{2} kg {3} + 5 kg {4}。生长 {5} 秒后采收 15 kg 结晶。\n• 催化　{8}每处理 100 kg 核心溶液消耗 500 g 结晶，萃取率提高 {6} {7}\n• 定级　采收时按整个生长期的环境评定。全暗、20～25 ℃、每格 1.5～2.5 kg 气体有利于获得完美结晶。",
                                                           "• Seed a {0} with a {1}.\n• Supply {2} kg of {3} and 5 kg of {4}. Harvest 15 kg of crystals after {5} s.\n• The {8} uses 500 g per 100 kg of Core Solution to raise yield by {6} {7}\n• Grade reflects the full growing period. Aim for darkness, 20–25 °C and 1.5–2.5 kg of gas per tile.",bed,type,gelKg,input,concentrate,seconds,bonus,unit,Link(TrialFacilities.Extractor)));
            }

            void More(string id,string title,string message)
            {
                if(CodexCache.entries.TryGetValue(id,out var page) && !page.disabled)
                    page.contentContainers.Add(Block(title,message));
            }
            More(ElementKey(Dewdrop.Rock),Pick("研磨","Crushing"),SlimeText.Fmt("碎石机每处理 100 kg 凝胶岩可获得 5 kg {0}和 95 kg 沙子。",
                                                                    "Crush 100 kg of Gelstone for 5 kg of {0} and 95 kg of Sand.",dust));
            foreach(var id in new[]{ValeRules.Tuber,LemonRules.Fruit,ValeRules.Fruit,Goods.Cap})
            {
                string crop=id==ValeRules.Tuber?ValeRules.Root:id==LemonRules.Fruit?LemonRules.Tree:
                    id==ValeRules.Fruit?ValeRules.Berry:Dewdrop.Glowcap;
                if(CodexCache.entries.ContainsKey(Key(crop)))
                    More(Key(id),Pick("来源植物","Source Plant"),Link(crop));
            }
            Cellar(pages);
            Debug.Log($"[PuddingSlimes] Chemistry and fiber pages +{pages.Count-before}, extract IDs {assays}");
        }

        // All physical variants link to the same entry for their core tier.
        static int Assays(Dictionary<string,CodexEntry> pages,ExtractOrder basis,string slurry,string feed,string waste)
        {
            var page=Find(pages,basis.Id,true);
            if(page==null)return 0;
            var rows=page.contentContainers;
            string key=ElementKey(basis.Id);
            var known=new HashSet<string>();
            int found=0;
            foreach(var order in ExtractOrder.AllOrders()){
                if(order.Tier!=basis.Tier || !known.Add(order.Id))continue;
                var e=Matter(order.Id);
                if(e==null || e.disabled)continue;
                Alias(order.Id,e.name,key);
                aliases[ElementKey(order.Id)]=key;
                found++;
            }
            rows.Add(Block(Pick("萃取与蒸馏","Extraction and Distillation"),SlimeText.Fmt("• 混合　精华浓度固定为 10%。等级和溶剂都相同的萃取液才能合并。\n• 投料　100 kg {0} + 50 kg 萃取剂。\n• 催化　另耗 500 g 结晶，提高产量，浓度不变。\n• 满速　两台设备的总产出各为 5 kg/s，不计冷却液。\n• 蒸馏　100 kg 萃取液 → 10 kg 同级{1} + 45 kg 对应溶剂 + 45 kg 瓶装{2}。",
                                                                           "• Extract contains 10% essence. Mix only matching tiers and solvents.\n• Feed 100 kg of {0} and 50 kg of solvent.\n• Optional catalysis uses 500 g of crystals to increase yield at the same concentration.\n• Each machine outputs 5 kg/s at full speed, excluding coolant.\n• Distill 100 kg of extract for 10 kg of matching {1}, 45 kg of the original solvent and 45 kg of bottled {2}.",Link(feed),Link(slurry),waste)));
            var limits=new StringBuilder();
            for(int s=0;s<ExtractPhases.BySolvent.Length;s++){
                var spec=ExtractPhases.BySolvent[s];
                var order=new ExtractOrder(basis.Tier,s,0);
                limits.Append(SlimeText.Fmt("• {0}萃取液　{2} ℃ 冻结为{1}，{3} ℃ 分解。",
                    "• {0} extract freezes into {1} at {2} °C and decomposes at {3} °C.",Pick(order.AgentZh,order.AgentEn),Link(spec.Waste),spec.ColdC,spec.HotC)).Append('\n');
            }
            limits.Append(SlimeText.Fmt("• 冻结会失去精华和等级。\n• 直接过热　100 kg 萃取液 → 90 kg {0} + 10 kg {1}。\n• 请用蒸馏器回收原浆和溶剂。",
                              "• Freezing destroys the essence and its grade.\n• Overheating 100 kg of extract yields 90 kg of {0} and 10 kg of {1}.\n• Use a Distiller to recover slurry and solvent.",Link("CarbonDioxide"),Link(Seawater.Sludge)));
            rows.Add(Block(Pick("冻结与过热","Freezing and Overheating"),limits.ToString()));
            for(int s=0;s<3;s++){
                var table=new StringBuilder();
                var first=new ExtractOrder(basis.Tier,s,0);
                for(int q=0;q<=Extraction.LastSlot;q++){
                    var order=new ExtractOrder(basis.Tier,s,q);
                    if(q>0)table.Append('\n');
                    table.Append(q==0?order.QualityName:Link(order.Catalyst)).Append("   ")
                        .Append(order.Percent).Append("   ").Append(N(order.EssenceKg)).Append(" kg");
                }
                rows.Add(Block(SlimeText.Fmt("{0} · 萃取率 · 每批原浆","{0} · Yield · Slurry per Batch",Pick(first.AgentZh,first.AgentEn)),table.ToString()));
            }
            return found;
        }
    }
}
