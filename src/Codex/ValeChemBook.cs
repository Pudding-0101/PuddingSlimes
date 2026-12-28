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
        static void Alias(string id,string title,string key)
        {
            aliases[id]=key;
            if(!string.IsNullOrEmpty(title))aliases[Plain(title)]=key;
        }
        internal static bool Resolve(string label,out string key)
        {
            if(aliases.TryGetValue(label,out key) && CodexCache.entries.TryGetValue(key,out var page))
                return !page.disabled;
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
            string soil=Link(ValeSoil.Soil),dirty=Link(ValeMatter.Dirty),dust=Link(W.Dust);
            string liquid=Link(W.Diluted),nutrient=Link(W.Nutrient),concentrate=Link(W.Rich);
            string floc=Link(W.Floc),sediment=Link(W.Mud),gel=Link(Goods.Gel);
            string fiber=Link(P.FiberId),oil=Link(Solvents.PlantOil),royal=Link(Solvents.Royal);
            string royalGel=Link("PuddingRoyalGel"),spent=Link(ExtractOrder.Spent);

            Entry(ValeSoil.Soil,SlimeText.Fmt("史莱姆湿谷的泥土中夹有凝胶土。泥浆分离器每 20 秒将 100 kg 凝胶土分离为 90 kg 泥土和 10 kg {0}。\n直接加热至 125 ℃ 时，95% 的质量变为泥土，其余变为蒸汽。",
                                    "Found among Dirt in Slime Vale. A Sludge Press separates 100 kg of Gel Soil into 90 kg of Dirt and 10 kg of {0} in 20 s.\nAt 125 °C, 95% of its mass becomes Dirt and the rest becomes Steam.",dirty));
            Entry(ValeMatter.Dirty,SlimeText.Fmt("用泥浆分离器处理{0}获得。将 40 kg 瓶装污浊凝胶和 60 kg 清水送入基础或高级化学调配台，可制成 100 kg {1}。\n降至 -20 ℃ 冻结。加热至 125 ℃ 时，泥土和蒸汽各占一半。",
                                       "Press {0} to obtain Dirty Gel. A Basic or Advanced Chemical Station mixes 40 kg of bottled Dirty Gel and 60 kg of Water into 100 kg of {1}.\nFreezes at -20 °C. At 125 °C it splits equally into Dirt and Steam.",soil,liquid));
            Item(W.Dust,SlimeText.Fmt("碎石机每 40 秒将 100 kg {0}粉碎为 5 kg 粉尘和 95 kg 沙子。将 20 kg 粉尘和 80 kg 清水调配成 100 kg {1}。",
                            "Crush 100 kg of {0} in 40 s for 5 kg of dust and 95 kg of Sand. Mix 20 kg of dust with 80 kg of Water for 100 kg of {1}.",Link(Dewdrop.Rock),liquid));
            Entry(W.Diluted,SlimeText.Fmt("在基础或高级化学调配台，用 40 kg {0}加 60 kg 清水即可配出 100 kg。也可用等量{1}替代史莱姆凝胶，或用 20 kg {2}加 80 kg 清水。可用液管连接高级化学调配台右下绿口和沉降桶左上白口。两端都在「配置」中选择管道，沉降桶选择水基。\n沉降桶静置 {5} 秒，得到 80 kg {3}和 20 kg {4}。加入 1 kg {6}后，沉降时间缩短到 {7} 秒，底泥增至 21 kg。\n降至 -6 ℃ 冻结。加热至 110 ℃ 可分离出约 4.9% 泥土和 95.1% 蒸汽。",
                                "At either Chemical Station, mix 40 kg of {0} with 60 kg of Water for a 100 kg batch. You can substitute 40 kg of {1}, or combine 20 kg of {2} with 80 kg of Water. Connect the green outlet at the bottom right of the Advanced Chemical Station to the white inlet at the top left of the Settling Tank. Select pipes at both ends and set the tank to Water.\nA Settling Tank yields 80 kg of {3} and 20 kg of {4} in {5} s. Adding 1 kg of {6} cuts settling to {7} s and increases sediment to 21 kg.\nFreezes at -6 °C. At 110 °C, it separates into approximately 4.9% Dirt and 95.1% Steam by mass.",gel,dirty,dust,nutrient,sediment,WetChemSettings.SettleSeconds,floc,WetChemSettings.AcceleratedSeconds));
            Item(W.Floc,SlimeText.Fmt("在化学调配台混合 1 kg {0}和 4 kg 沙子可制成 5 kg 絮凝剂。开启沉降桶的加速选项，每批 100 kg {1}使用 1 kg，初级营养液的产量不变。含硫海水每 100 kg 必须配 1 kg 絮凝剂。",
                            "Mix 1 kg of {0} with 4 kg of Sand for 5 kg of Flocculant. Enable accelerated settling to spend 1 kg per 100 kg of {1}. The nutrient yield stays the same. Sulfurous Seawater requires 1 kg of Flocculant per 100 kg.",gel,liquid));
            Item(W.Mud,SlimeText.Fmt("沉降桶处理{0}后留下的固体。每批通常得到 20 kg，使用絮凝剂时得到 21 kg。静置 100 kg {1}可得到 15 kg 底泥。在{2}将 4 kg 底泥和 1 kg 泥土混合，20 秒制成 5 kg 肥料。",
                           "Settling {0} leaves 20 kg per batch, or 21 kg with Flocculant. Settling 100 kg of {1} yields 15 kg. The {2} turns 4 kg of sediment and 1 kg of Dirt into 5 kg of Fertilizer in 20 s.",liquid,Link(PlantBlend.Id),Link(AdvancedMix.Id)));
            Entry(W.Nutrient,SlimeText.Fmt("在基础或高级化学调配台将 40 kg {0}与 60 kg 清水混合，得到 100 kg {1}。\n在沉降桶装好滤网，选择水基。每批可分离出 80 kg 初级营养液，可直接灌溉{2}。\n蒸馏器可随进随出。满速每 20 秒将 100 kg 初级营养液分成 95 kg 清水和 5 kg {3}，浓缩液以 105 ℃ 排出，蒸汽与冷却液在机内换热。清水和回流液的温度取决于冷却液的温度、流量和比热。直接加热至 105 ℃ 时水以蒸汽形式析出。降至 -3 ℃ 冻结。",
                                 "Mix 40 kg of {0} and 60 kg of Water at either Chemical Station for 100 kg of {1}.\nFit a filter in the Settling Tank and select Water to obtain 80 kg of Basic Nutrient Solution per batch. Irrigate a {2} directly.\nAt full speed a Distiller separates 100 kg every 20 seconds into 95 kg of Water and 5 kg of {3}. Concentrate leaves at 105 °C. Coolant temperature, flow and heat capacity determine the temperatures of the condensed Water and the coolant return. Direct heating to 105 °C releases Steam. Freezes at -3 °C.",gel,liquid,Link(ValeRules.Berry),concentrate));
            Entry(W.AlcoholGel,SlimeText.Fmt("在调配台将 40 kg {0}与 60 kg 乙醇混合，也可改用 20 kg {1}与 80 kg 乙醇。沉降桶选择醇基，每批 100 kg 得 80 kg {2}和 20 kg {3}。自然沉降需 {5} 秒，加入 1 kg {4}只需 {6} 秒，得到 21 kg 底泥。\n降至 -45 ℃ 冻结，89 ℃ 分解为乙醇蒸气和泥土。",
                                   "Blend 40 kg of {0} with 60 kg of Ethanol, or 20 kg of {1} with 80 kg of Ethanol. Select Ethanol at the Settling Tank. One 100 kg batch yields 80 kg of {2} and 20 kg of {3}. Adding 1 kg of {4} cuts settling from {5} s to {6} s and yields 21 kg of sediment.\nFreezes at -45 °C. At 89 °C it breaks down into Ethanol Gas and Dirt.",dirty,dust,Link(W.AlcoholFeed),sediment,floc,WetChemSettings.SettleSeconds,WetChemSettings.AcceleratedSeconds));
            Entry(W.AlcoholFeed,SlimeText.Fmt("由{0}沉降制得。仅用于提纯，不可直接灌溉。蒸馏器选择醇基，每 80 kg 可得 4 kg {1}和 76 kg 回收乙醇。浓缩液以 84 ℃ 排出，乙醇蒸气在机内与冷却液换热后冷凝。\n降至 -55 ℃ 冻结，直接加热至 84 ℃ 时释放乙醇蒸气并析出 5% 浓缩营养液。",
                                    "Obtained by settling {0}. Unsuitable for irrigation. Select Ethanol in the Distiller. Each 80 kg yields 4 kg of {1} at 84 °C and 76 kg of Ethanol condensed by the coolant circuit.\nFreezes at -55 °C. At 84 °C it releases Ethanol Gas and leaves 5% concentrate.",Link(W.AlcoholGel),concentrate));
            Entry(W.Rich,SlimeText.Fmt("每 100 kg {0}或{1}可蒸馏出 5 kg，正好供普通晶床或皇家晶床培育一批结晶。泡泡莓无法直接吸收。\n降至 -24 ℃ 冻结。加热至 135 ℃ 时，40% 变为泥土，60% 变为蒸汽。",
                             "Distill 100 kg of {0} or {1} to obtain 5 kg, enough for one batch in a Crystal Bed or Royal Crystal Bed. Bubbleberries cannot absorb this concentrate.\nFreezes at -24 °C. At 135 °C it yields 40% Dirt and 60% Steam.",nutrient,Link(W.AlcoholFeed)));
            foreach(string id in new[]{ValeMatter.Dirty,W.Diluted,W.Nutrient,W.Rich,W.AlcoholGel,W.AlcoholFeed,Solvents.PlantOil,Solvents.Royal})
            {
                string ice=ValeMatter.FrozenId(id);
                Entry(ice,SlimeText.Fmt("冷却{0}可使其冻结。融化后恢复为原液，重新液化后才能通过液体管道输送。",
                              "Cool {0} to freeze it. Melt the solid back into the original liquid before pumping it through liquid pipes.",Link(id)));
            }

            string mesh=Link(FiberFilter.Id),sea=Link(Seawater.Sea);
            string blend=Link(PlantBlend.Id);
            Item(FiberFilter.Id,SlimeText.Fmt("工作台用 10 kg {0}织成一张滤网。沉降桶开工前自动请求并装入一张，所有配方共用。每成功处理 100 kg 原液消耗 2% 耐久，共可处理 50 批（5,000 kg）。\n拆下的滤网保留耐久。滤网耗尽后自动消失，当前批次仍可排料，下一批等新滤网送达再开始。仅全新滤网可堆叠。",
                                    "Weave 10 kg of {0} into a Filter Mesh at the Crafting Station. The Settling Tank requests and installs one mesh for all recipes. Each successful 100 kg batch uses 2% durability. One mesh lasts 50 batches (5,000 kg).\nOnly unused meshes stack. Removed meshes retain their durability. Spent meshes disappear. Products can still drain while the next batch waits for a replacement.",fiber));
            SeaTransition.Attach();
            string sludge=Link(Seawater.Sludge),sulfur=Link("Sulfur"),polluted=Link("DirtyWater");
            Entry(Seawater.Sea,SlimeText.Fmt("加热至 112 ℃，每 100 kg 含硫海水分离出 85 kg {0}、10 kg {1}和 5 kg {2}。\n无法自然沉降。沉降桶每处理 100 kg 含硫海水必须加入 1 kg {3}，{4} 秒后得到 85 kg {0}、10 kg {1}和 6 kg {2}。降至 −15 ℃ 时冻结成{5}。",
                                   "Heating 100 kg of seawater to 112 °C yields 85 kg of {0}, 10 kg of {1} and 5 kg of {2}.\nCannot settle naturally. A Settling Tank requires 1 kg of {3} per 100 kg of seawater. After {4} s it yields 85 kg of {0}, 10 kg of {1} and 6 kg of {2}. Freezes into {5} at −15 °C.",polluted,sulfur,sludge,floc,WetChemSettings.AcceleratedSeconds,Link(Seawater.Ice)));
            Entry(Seawater.Ice,SlimeText.Fmt("融化后还原为{0}。","Melts back into {0}.",sea));
            Entry(Seawater.Sludge,SlimeText.Fmt("每 100 kg {0}经加热分离得到 5 kg 工业污泥。在沉降桶内，额外加入的 1 kg {1}也会沉积，共得到 6 kg 工业污泥。每 100 kg 精华萃取液或精华原浆过热分解时，留下 10 kg 工业污泥。每 100 kg {2}或{3}冻结或沸腾时，分别留下 10 kg 或 {4} kg 工业污泥。\n可送入{5}制成{6}。",
                                      "Heating 100 kg of {0} yields 5 kg of Industrial Sludge. In a Settling Tank, 1 kg of {1} joins the solids for a total of 6 kg. Overheating 100 kg of Essence Extract or Slurry leaves 10 kg of sludge. Freezing or boiling 100 kg of {2} leaves 10 kg of sludge. The same amount of {3} leaves {4} kg.\nA {5} converts it to {6}.",sea,floc,spent,blend,ValeMatter.BlendSolidsKg,Link("Compost"),Link("Dirt")));
            Item(P.FiberId,SlimeText.Fmt("采收{0}可获得植物纤维。在植物粉碎机将 38 kg 植物纤维、2 kg {1}和 60 kg 清水制成 100 kg {2}。工作台用 10 kg 植物纤维编织一张{3}。植物纤维不能替代芦苇纤维。",
                               "Harvest a {0} for Plant Fiber. Pulverize 38 kg with 2 kg of {1} and 60 kg of Water for 100 kg of {2}. Weave 10 kg into a {3} at the Crafting Station. Plant Fiber cannot replace Reed Fiber.",Link(P.PlantId),Link(FruitPrep.Peel),blend,mesh));
            Item(BionicParts.Flux,SlimeText.Fmt("{0}用 1 kg {1}和 1 kg {2}在 20 秒内调配出 2 kg 助焊剂。{3}每制作一枚{4}消耗 0.5 kg，每制作一节{5}消耗 10 kg。冶炼记忆钢和钨钢合金时需要另行制取复合熔剂。",
                                      "The {0} blends 1 kg of {1} with 1 kg of {2} in 20 s for 2 kg of Soldering Flux. The {3} uses 0.5 kg per {4} and 10 kg per {5}. Memory Steel and Tungsten Steel require a separate Composite Flux.",Link(AdvancedMix.Id),Link(FieldMinerals.Tin),gel,Link(BionicParts.Bench),Link(BionicParts.Chip),Link(FossilLockerConfig.Battery)));
            Item(FruitPrep.Peel,SlimeText.Fmt("在厨房备料台剥开 1 颗{0}可得 1 颗{1}和 200 g 柠檬皮。攒够 10 颗的果皮，加入 38 kg {2}和 60 kg 清水，在植物粉碎机制成 100 kg {3}。",
                                    "Peel a {0} at a Kitchen Prep Table for a {1} and 200 g of peel. Pulverize peel from ten lemons with 38 kg of {2} and 60 kg of Water for 100 kg of {3}.",Link(LemonRules.Fruit),Link(FruitPrep.Peeled),fiber,blend));
            Item(FruitPrep.Shell,SlimeText.Fmt("在厨房备料台剥开 1 颗{0}可得 1 份{1}和 1 个椰壳。每个椰壳重 2 kg，可单独储存。",
                                     "Open one {0} at a Kitchen Prep Table for a serving of {1} and one shell. Each shell weighs 2 kg and can be stored separately.",Link(Goods.Coconut),Link(FruitPrep.Meat)));
            Entry(PlantBlend.Id,SlimeText.Fmt("在植物粉碎机将 2 kg {0}、38 kg {1}和 60 kg {2}粉碎 40 秒，制成 100 kg 植物混合液。\n将液体送入沉降桶，选择「植物混合液」。装好{3}后静置 300 秒，无须絮凝剂。右下绿口排出 25 kg {4}，左下蓝口排出 60 kg {5}，最后落下 15 kg {6}。\n每 100 kg 混合液降至 {7} ℃ 时分出 {8} kg {9}，升至 {10} ℃ 时分出 {8} kg {11}。两种情况都留下 {12} kg {13}，无法取得精油。",
                                    "Pulverize 2 kg of {0}, 38 kg of {1} and 60 kg of {2} for 40 s to make 100 kg of Plant Blend.\nSelect Plant Blend at a Settling Tank. With a {3} installed, it settles in 300 s without Flocculant. The green outlet on the right drains 25 kg of {4}, the blue outlet on the left drains 60 kg of {5}, then 15 kg of {6} drops.\nAt {7} °C, 100 kg of blend yields {8} kg of {9}. At {10} °C it yields {8} kg of {11}. Both routes leave {12} kg of {13} and destroy the oil.",Link(FruitPrep.Peel),fiber,Link("Water"),mesh,oil,polluted,sediment,ValeMatter.BlendFreezeC,PlantBlend.WaterKg,Link("Ice"),ValeMatter.BlendBoilC,Link("Steam"),ValeMatter.BlendSolidsKg,sludge));
            string SolventPhase(string id,int freezeC,int hotC)
            {
                string frozen=Link(ValeMatter.FrozenId(id));
                string gas=Link("CarbonDioxide"),coal=Link("Carbon");
                const int solid=ValeMatter.CoalPercent;
                return SlimeText.Fmt("\n{1} ℃ 时凝固为{0}，融化后可等质量回收原液。加热至 {2} ℃ 时，每 100 kg 分解为 {3} kg {4}和 {5} kg {6}，无法恢复。",
                           "\nFreezes into {0} at {1} °C. Melting recovers all of the solvent. At {2} °C, every 100 kg breaks down irreversibly into {3} kg of {4} and {5} kg of {6}.",frozen,freezeC,hotC,100-solid,gas,solid,coal);
            }
            Entry(Solvents.PlantOil,SlimeText.Fmt("沉降桶每处理 100 kg {0}可分离出 25 kg 植物精油。用作萃取剂时基础萃取率为 55%。与等量{1}混合可制成{2}。",
                                        "A Settling Tank separates 25 kg of Plant Oil from 100 kg of {0}. Its base extraction rate is 55%. Blend with an equal mass of {1} to make {2}.",blend,royalGel,royal)+SolventPhase(Solvents.PlantOil,ValeMatter.OilFreezeC,ValeMatter.OilBreakdownC));
            Entry(Solvents.Royal,SlimeText.Fmt("基础化学调配台将 1 kg {0}和 1 kg {1}制成 2 kg 皇家溶剂。基础萃取率为 80%，装入{2}可提高到 100%。",
                                     "Mix 1 kg of {0} and 1 kg of {1} at a Basic Chemical Station for 2 kg of Royal Solvent. A {2} raises the base extraction rate from 80% to 100%.",royalGel,oil,Link(Extraction.Crystal(true,4)))+SolventPhase(Solvents.Royal,ValeMatter.RoyalFreezeC,ValeMatter.RoyalBreakdownC));
            for(int solvent=0;solvent<ExtractPhases.BySolvent.Length;solvent++){
                var spec=ExtractPhases.BySolvent[solvent];
                var order=new ExtractOrder(1,solvent,0);
                Entry(spec.Waste,SlimeText.Fmt("使用{0}的Ⅰ～Ⅲ级精华萃取液在 {1} ℃ 冻结后，都会变成这种废料。回温至 {2} ℃，等质量融为{3}。精华已失活，无法再蒸馏出原浆或溶剂。",
                                     "Freezing any tier of {0} extract at {1} °C produces this residue. At {2} °C it melts into an equal mass of {3}. The essence is inactive. Distillation cannot recover slurry or solvent.",Link(order.Agent),spec.ColdC,ExtractPhases.RaffinateFreezeC,spent));
            }
            Entry(ExtractOrder.Spent,SlimeText.Fmt("精华萃取器的 2 号口排出萃余液。蒸馏每 100 kg 精华萃取液还会产出 45 kg 瓶装萃余液。三种萃取废料回温后也会融为萃余液。\n每 100 kg 萃余液在 {1} ℃ 冻结时分出 90 kg {0}和 10 kg {4}，在 {3} ℃ 沸腾时分出 90 kg {2}和 10 kg {4}。两种处理都无法回收精华或溶剂。",
                                         "Raffinate leaves the Essence Extractor through outlet 2. Distilling 100 kg of extract also yields 45 kg of bottled Raffinate. All three spent extracts melt into Raffinate.\nEach 100 kg separates into 90 kg of {0} at {1} °C or 90 kg of {2} at {3} °C. Either route leaves 10 kg of {4}. No essence or solvent can be recovered.",Link("Ice"),ExtractPhases.RaffinateFreezeC,Link("Steam"),ExtractPhases.RaffinateBoilC,sludge));
            for(int tier=1;tier<=3;tier++)
            {
                string powder=C.Powder(tier),solution=C.Solution(tier),slurry=C.Slurry(tier);
                string core=Link(C.Input(tier)),tierName=ValeGoods.Tiers[tier-1];
                string sand=C.Sand(tier)>0?SlimeText.Fmt("，另得 {0} kg 沙子"," and {0} kg of Sand",C.Sand(tier)):"";
                Item(powder,SlimeText.Fmt("碎石机用 40 秒研磨 1 枚完整的{0}（{1} kg），获得 {2} kg 粉末{3}。\n在基础或高级化学调配台用 1 kg 粉末和 9 kg 瓶装清水制成 10 kg {4}。冻结或煮沸该溶液可回收全部粉末。",
                                "Crush a whole {0} ({1} kg) for 40 s to obtain {2} kg of powder{3}.\nCombine 1 kg of powder with 9 kg of bottled Water at either Chemical Station for 10 kg of {4}. Freezing or boiling the solution recovers all the powder.",core,C.CoreKg,C.Dust(tier),sand,Link(solution)));
                Alias(W.HashOf(PhaseSolids.Residue(tier)).ToString(),null,Key(powder));
                var order=new ExtractOrder(tier,0,0);
                assays+=Assays(pages,order,slurry,solution,spent);
                Entry(solution,SlimeText.Fmt("将 1 kg {0}溶于 9 kg 清水。左上口接入同级核心溶液，右上口接入萃取剂。精华萃取器按质量比 2∶1 连续处理，缺料时减速。\n乙醇、植物精油、皇家溶剂的基础萃取率分别为 30%、55%、80%。1 号口排出{1}，2 号口排出{2}。",
                                   "Dissolve 1 kg of {0} in 9 kg of Water. Feed solution at the upper left and solvent at the upper right. The extractor continuously consumes two parts solution to one part solvent by mass. Low supply slows production.\nBase rates are 30% for Ethanol, 55% for Plant Oil and 80% for Royal Solvent. Outlet 1 releases {1} and outlet 2 releases {2}.",Link(powder),Link(order.Id),spent));
                var source=Matter(solution);
                if(source!=null){
                    string cold=GameUtil.GetFormattedTemperature(source.lowTemp),hot=GameUtil.GetFormattedTemperature(source.highTemp);
                    EntryRecovery(solution,SlimeText.Fmt("每 100 kg 溶液降至 {0} 可得到 90 kg {1}和 10 kg {2}。加热至 {3} 则得到 90 kg {4}和相同数量的粉末。回收的粉末可重新调配。",
                                               "Cooling 100 kg of solution to {0} yields 90 kg of {1} and 10 kg of {2}. Heating it to {3} yields 90 kg of {4} and the same amount of powder. Reuse the powder at a Chemical Station.",cold,Link("Ice"),Link(powder),hot,Link("Steam")));
                }
                string fractions=tier==1?Pick("活性","active"):tier==2?Pick("活性和聚合","active and polymer"):Pick("活性、聚合和奇异","active, polymer and exotic");
                string frozenSlurry=ValeMatter.FrozenId(slurry);
                int freeze=ValeMatter.SlurryFreezeC(tier),hotLimit=ValeMatter.SlurryBreakdownC(tier);
                Entry(frozenSlurry,SlimeText.Fmt("升温至 {0} ℃ 后，等质量融回{1}，等级保持不变。",
                                       "At {0} °C it melts back into an equal mass of {1} of the same tier.",freeze,Link(slurry)));
                Entry(slurry,SlimeText.Fmt("用{0}萃取，再将萃取液送入蒸馏器，选择匹配的等级和萃取剂。原浆保留核心等级，产量取决于萃取率。\n{1} 级原浆含有{2}成分。可送入独立的储液库保存。\n降至 {4} ℃ 时变为{3}，融化后保留等级。升至 {5} ℃ 时，每 100 kg 原浆分解为 90 kg {6}和 10 kg {7}，无法恢复。",
                                 "Extract {0}, then select the matching tier and solvent on the Distiller. The slurry retains the core tier. Its mass depends on extraction yield.\nTier {1} contains {2} fractions. Store this slurry in a separate Liquid Reservoir.\nFreezes into {3} at {4} °C and retains its tier on thawing. At {5} °C, 100 kg of slurry breaks down irreversibly into 90 kg of {6} and 10 kg of {7}.",Link(solution),tierName,fractions,Link(frozenSlurry),freeze,hotLimit,Link("CarbonDioxide"),sludge));
            }

            for(int grade=1;grade<=4;grade++)foreach(bool isRoyal in new[]{false,true})
            {
                string type=Link(isRoyal?"PuddingRainbowCore":"PuddingHighCore");
                string bed=isRoyal?Pick("皇家晶床","Royal Crystal Bed"):Pick("普通晶床","Crystal Bed");
                string input=isRoyal?royalGel:gel;
                int gelKg=TrialBedRules.GelPerBatch(isRoyal);
                string bonus=N(Extraction.BonusHundredths(isRoyal,grade)/100d);
                string seconds=isRoyal?"600":"300";
                string unit=bonus=="1"?Pick("个百分点。","percentage point."):Pick("个百分点。","percentage points.");
                Item(Extraction.Crystal(isRoyal,grade),SlimeText.Fmt("{0}以{1}为晶种，每批使用 {2} kg {3}和 5 kg {4}，生长 {5} 秒后可采收 15 kg 结晶。\n在精华萃取器中选用这种结晶可提高 {6} 个百分点的萃取率，每处理 100 kg 核心溶液消耗 500 g。\n采收时按整个生长期的环境定级。保持全暗、20～25 ℃、每格 1.5～2.5 kg 气体有利于获得完美结晶。",
                                                           "Seed a {0} with a {1}. Each batch uses {2} kg of {3} and 5 kg of {4} to grow 15 kg of crystals in {5} s.\nThe Essence Extractor consumes 500 g per 100 kg of Core Solution to raise extraction by {6} {7}\nQuality at harvest reflects conditions throughout growth. For a perfect crystal, maintain darkness, 20–25 °C and 1.5–2.5 kg of gas per tile.",bed,type,gelKg,input,concentrate,seconds,bonus,unit));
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
            rows.Add(Block(Pick("萃取与蒸馏","Extraction and Distillation"),SlimeText.Fmt("精华浓度固定为 10%。同等级、同溶剂的萃取液可以合并。每 100 kg {0}搭配 50 kg 萃取剂。选择催化时另消耗 500 g 结晶，提高产量，浓度不变。两台设备满速总产出均为 5 kg/s，不计冷却液。\n蒸馏每 100 kg 萃取液可得 10 kg 同级{1}、45 kg 对应溶剂和 45 kg 瓶装{2}。",
                                                                           "Extract contains 10% essence. Match tier and solvent to mix. Each 100 kg of {0} uses 50 kg of solvent. Optional catalysis consumes 500 g of crystal to raise yield without changing concentration. Both machines produce up to 5 kg/s in total, excluding coolant.\nDistilling 100 kg of extract yields 10 kg of {1}, 45 kg of the matching solvent and 45 kg of bottled {2}.",Link(feed),Link(slurry),waste)));
            var limits=new StringBuilder();
            for(int s=0;s<ExtractPhases.BySolvent.Length;s++){
                var spec=ExtractPhases.BySolvent[s];
                var order=new ExtractOrder(basis.Tier,s,0);
                limits.Append(SlimeText.Fmt("{0}萃取液在 {2} ℃ 冻结为{1}，{3} ℃ 分解。",
                    "{0} extract freezes into {1} at {2} °C and decomposes at {3} °C.",Pick(order.AgentZh,order.AgentEn),Link(spec.Waste),spec.ColdC,spec.HotC)).Append('\n');
            }
            limits.Append(SlimeText.Fmt("冻结会失去精华和等级。直接过热时，每 100 kg 萃取液分解成 90 kg {0}和 10 kg {1}。请用蒸馏器回收原浆和溶剂。",
                              "Freezing destroys the essence and its grade. Direct overheating turns 100 kg of extract into 90 kg of {0} and 10 kg of {1}. Use a Distiller to recover slurry and solvent.",Link("CarbonDioxide"),Link(Seawater.Sludge)));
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
