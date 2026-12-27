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

            Entry(ValeSoil.Soil,Pick($"史莱姆湿谷的泥土中夹有凝胶土。泥浆分离器每 20 秒将 100 kg 凝胶土分离为 90 kg 泥土和 10 kg {dirty}。\n直接加热至 125 ℃ 时，95% 的质量变为泥土，其余变为蒸汽。",
                $"Found among Dirt in Slime Vale. A Sludge Press separates 100 kg of Gel Soil into 90 kg of Dirt and 10 kg of {dirty} in 20 s.\nAt 125 °C, 95% of its mass becomes Dirt and the rest becomes Steam."));
            Entry(ValeMatter.Dirty,Pick($"用泥浆分离器处理{soil}获得。将 40 kg 瓶装污浊凝胶和 60 kg 清水送入基础或高级化学调配台，可制成 100 kg {liquid}。\n降至 -20 ℃ 冻结。加热至 125 ℃ 时，泥土和蒸汽各占一半。",
                $"Press {soil} to obtain Dirty Gel. A Basic or Advanced Chemical Station mixes 40 kg of bottled Dirty Gel and 60 kg of Water into 100 kg of {liquid}.\nFreezes at -20 °C. At 125 °C it splits equally into Dirt and Steam."));
            Item(W.Dust,Pick($"碎石机每 40 秒将 100 kg {Link(Dewdrop.Rock)}粉碎为 5 kg 粉尘和 95 kg 沙子。将 20 kg 粉尘和 80 kg 清水调配成 100 kg {liquid}。",
                $"Crush 100 kg of {Link(Dewdrop.Rock)} in 40 s for 5 kg of dust and 95 kg of Sand. Mix 20 kg of dust with 80 kg of Water for 100 kg of {liquid}."));
            Entry(W.Diluted,Pick($"在基础或高级化学调配台，用 40 kg {gel}加 60 kg 清水即可配出 100 kg。也可用等量{dirty}替代史莱姆凝胶，或用 20 kg {dust}加 80 kg 清水。可用液管连接高级化学调配台右下绿口和沉降桶左上白口。两端都在「配置」中选择管道，沉降桶选择水基。\n沉降桶静置 {WetChemSettings.SettleSeconds} 秒，得到 80 kg {nutrient}和 20 kg {sediment}。加入 1 kg {floc}后，沉降时间缩短到 {WetChemSettings.AcceleratedSeconds} 秒，底泥增至 21 kg。\n降至 -6 ℃ 冻结。加热至 110 ℃ 可分离出约 4.9% 泥土和 95.1% 蒸汽。",
                $"At either Chemical Station, mix 40 kg of {gel} with 60 kg of Water for a 100 kg batch. You can substitute 40 kg of {dirty}, or combine 20 kg of {dust} with 80 kg of Water. Connect the green outlet at the bottom right of the Advanced Chemical Station to the white inlet at the top left of the Settling Tank. Select pipes at both ends and set the tank to Water.\nA Settling Tank yields 80 kg of {nutrient} and 20 kg of {sediment} in {WetChemSettings.SettleSeconds} s. Adding 1 kg of {floc} cuts settling to {WetChemSettings.AcceleratedSeconds} s and increases sediment to 21 kg.\nFreezes at -6 °C. At 110 °C, it separates into approximately 4.9% Dirt and 95.1% Steam by mass."));
            Item(W.Floc,Pick($"在化学调配台混合 1 kg {gel}和 4 kg 沙子可制成 5 kg 絮凝剂。开启沉降桶的加速选项，每批 100 kg {liquid}使用 1 kg，初级营养液的产量不变。含硫海水每 100 kg 必须配 1 kg 絮凝剂。",
                $"Mix 1 kg of {gel} with 4 kg of Sand for 5 kg of Flocculant. Enable accelerated settling to spend 1 kg per 100 kg of {liquid}. The nutrient yield stays the same. Sulfurous Seawater requires 1 kg of Flocculant per 100 kg."));
            Item(W.Mud,Pick($"沉降桶处理{liquid}后留下的固体。每批通常得到 20 kg，使用絮凝剂时得到 21 kg。静置 100 kg {Link(PlantBlend.Id)}可得到 15 kg 底泥。在{Link(AdvancedMix.Id)}将 4 kg 底泥和 1 kg 泥土混合，20 秒制成 5 kg 肥料。",
                $"Settling {liquid} leaves 20 kg per batch, or 21 kg with Flocculant. Settling 100 kg of {Link(PlantBlend.Id)} yields 15 kg. The {Link(AdvancedMix.Id)} turns 4 kg of sediment and 1 kg of Dirt into 5 kg of Fertilizer in 20 s."));
            Entry(W.Nutrient,Pick($"在基础或高级化学调配台将 40 kg {gel}与 60 kg 清水混合，得到 100 kg {liquid}。\n在沉降桶装好滤网，选择水基。每批可分离出 80 kg 初级营养液，可直接灌溉{Link(ValeRules.Berry)}。\n蒸馏器可随进随出。满速每 20 秒将 100 kg 初级营养液分成 95 kg 清水和 5 kg {concentrate}，浓缩液以 105 ℃ 排出，蒸汽与冷却液在机内换热。清水和回流液的温度取决于冷却液的温度、流量和比热。直接加热至 105 ℃ 时水以蒸汽形式析出。降至 -3 ℃ 冻结。",
                $"Mix 40 kg of {gel} and 60 kg of Water at either Chemical Station for 100 kg of {liquid}.\nFit a filter in the Settling Tank and select Water to obtain 80 kg of Basic Nutrient Solution per batch. Irrigate a {Link(ValeRules.Berry)} directly.\nAt full speed a Distiller separates 100 kg every 20 seconds into 95 kg of Water and 5 kg of {concentrate}. Concentrate leaves at 105 °C. Coolant temperature, flow and heat capacity determine the temperatures of the condensed Water and the coolant return. Direct heating to 105 °C releases Steam. Freezes at -3 °C."));
            Entry(W.AlcoholGel,Pick($"在调配台将 40 kg {dirty}与 60 kg 乙醇混合，也可改用 20 kg {dust}与 80 kg 乙醇。沉降桶选择醇基，每批 100 kg 得 80 kg {Link(W.AlcoholFeed)}和 20 kg {sediment}。自然沉降需 {WetChemSettings.SettleSeconds} 秒，加入 1 kg {floc}只需 {WetChemSettings.AcceleratedSeconds} 秒，得到 21 kg 底泥。\n降至 -45 ℃ 冻结，89 ℃ 分解为乙醇蒸气和泥土。",
                $"Blend 40 kg of {dirty} with 60 kg of Ethanol, or 20 kg of {dust} with 80 kg of Ethanol. Select Ethanol at the Settling Tank. One 100 kg batch yields 80 kg of {Link(W.AlcoholFeed)} and 20 kg of {sediment}. Adding 1 kg of {floc} cuts settling from {WetChemSettings.SettleSeconds} s to {WetChemSettings.AcceleratedSeconds} s and yields 21 kg of sediment.\nFreezes at -45 °C. At 89 °C it breaks down into Ethanol Gas and Dirt."));
            Entry(W.AlcoholFeed,Pick($"由{Link(W.AlcoholGel)}沉降制得。仅用于提纯，不可直接灌溉。蒸馏器选择醇基，每 80 kg 可得 4 kg {concentrate}和 76 kg 回收乙醇。浓缩液以 84 ℃ 排出，乙醇蒸气在机内与冷却液换热后冷凝。\n降至 -55 ℃ 冻结，直接加热至 84 ℃ 时释放乙醇蒸气并析出 5% 浓缩营养液。",
                $"Obtained by settling {Link(W.AlcoholGel)}. Unsuitable for irrigation. Select Ethanol in the Distiller. Each 80 kg yields 4 kg of {concentrate} at 84 °C and 76 kg of Ethanol condensed by the coolant circuit.\nFreezes at -55 °C. At 84 °C it releases Ethanol Gas and leaves 5% concentrate."));
            Entry(W.Rich,Pick($"每 100 kg {nutrient}或{Link(W.AlcoholFeed)}可蒸馏出 5 kg，正好供普通晶床或皇家晶床培育一批结晶。泡泡莓无法直接吸收。\n降至 -24 ℃ 冻结。加热至 135 ℃ 时，40% 变为泥土，60% 变为蒸汽。",
                $"Distill 100 kg of {nutrient} or {Link(W.AlcoholFeed)} to obtain 5 kg, enough for one batch in a Crystal Bed or Royal Crystal Bed. Bubbleberries cannot absorb this concentrate.\nFreezes at -24 °C. At 135 °C it yields 40% Dirt and 60% Steam."));
            foreach(string id in new[]{ValeMatter.Dirty,W.Diluted,W.Nutrient,W.Rich,W.AlcoholGel,W.AlcoholFeed,Solvents.PlantOil,Solvents.Royal})
            {
                string ice=ValeMatter.FrozenId(id);
                Entry(ice,Pick($"冷却{Link(id)}可使其冻结。融化后恢复为原液，重新液化后才能通过液体管道输送。",
                    $"Cool {Link(id)} to freeze it. Melt the solid back into the original liquid before pumping it through liquid pipes."));
            }

            string mesh=Link(FiberFilter.Id),sea=Link(Seawater.Sea);
            string blend=Link(PlantBlend.Id);
            Item(FiberFilter.Id,Pick($"工作台用 10 kg {fiber}织成一张滤网。沉降桶开工前自动请求并装入一张，所有配方共用。每成功处理 100 kg 原液消耗 2% 耐久，共可处理 50 批（5,000 kg）。\n拆下的滤网保留耐久。滤网耗尽后自动消失，当前批次仍可排料，下一批等新滤网送达再开始。仅全新滤网可堆叠。",
                $"Weave 10 kg of {fiber} into a Filter Mesh at the Crafting Station. The Settling Tank requests and installs one mesh for all recipes. Each successful 100 kg batch uses 2% durability. One mesh lasts 50 batches (5,000 kg).\nOnly unused meshes stack. Removed meshes retain their durability. Spent meshes disappear. Products can still drain while the next batch waits for a replacement."));
            SeaTransition.Attach();
            string sludge=Link(Seawater.Sludge),sulfur=Link("Sulfur"),polluted=Link("DirtyWater");
            Entry(Seawater.Sea,Pick($"加热至 112 ℃，每 100 kg 含硫海水分离出 85 kg {polluted}、10 kg {sulfur}和 5 kg {sludge}。\n无法自然沉降。沉降桶每处理 100 kg 含硫海水必须加入 1 kg {floc}，{WetChemSettings.AcceleratedSeconds} 秒后得到 85 kg {polluted}、10 kg {sulfur}和 6 kg {sludge}。降至 −15 ℃ 时冻结成{Link(Seawater.Ice)}。",
                $"Heating 100 kg of seawater to 112 °C yields 85 kg of {polluted}, 10 kg of {sulfur} and 5 kg of {sludge}.\nCannot settle naturally. A Settling Tank requires 1 kg of {floc} per 100 kg of seawater. After {WetChemSettings.AcceleratedSeconds} s it yields 85 kg of {polluted}, 10 kg of {sulfur} and 6 kg of {sludge}. Freezes into {Link(Seawater.Ice)} at −15 °C."));
            Entry(Seawater.Ice,Pick($"融化后还原为{sea}。",$"Melts back into {sea}."));
            Entry(Seawater.Sludge,Pick($"每 100 kg {sea}经加热分离得到 5 kg 工业污泥。在沉降桶内，额外加入的 1 kg {floc}也会沉积，共得到 6 kg 工业污泥。每 100 kg 精华萃取液或精华原浆过热分解时，留下 10 kg 工业污泥。每 100 kg {spent}或{blend}冻结或沸腾时，分别留下 10 kg 或 {ValeMatter.BlendSolidsKg} kg 工业污泥。\n可送入{Link("Compost")}制成{Link("Dirt")}。",
                $"Heating 100 kg of {sea} yields 5 kg of Industrial Sludge. In a Settling Tank, 1 kg of {floc} joins the solids for a total of 6 kg. Overheating 100 kg of Essence Extract or Slurry leaves 10 kg of sludge. Freezing or boiling 100 kg of {spent} leaves 10 kg of sludge. The same amount of {blend} leaves {ValeMatter.BlendSolidsKg} kg.\nA {Link("Compost")} converts it to {Link("Dirt")}."));
            Item(P.FiberId,Pick($"采收{Link(P.PlantId)}可获得植物纤维。在植物粉碎机将 38 kg 植物纤维、2 kg {Link(FruitPrep.Peel)}和 60 kg 清水制成 100 kg {blend}。工作台用 10 kg 植物纤维编织一张{mesh}。植物纤维不能替代芦苇纤维。",
                $"Harvest a {Link(P.PlantId)} for Plant Fiber. Pulverize 38 kg with 2 kg of {Link(FruitPrep.Peel)} and 60 kg of Water for 100 kg of {blend}. Weave 10 kg into a {mesh} at the Crafting Station. Plant Fiber cannot replace Reed Fiber."));
            Item(BionicParts.Flux,Pick($"{Link(AdvancedMix.Id)}用 1 kg {Link(FieldMinerals.Tin)}和 1 kg {gel}在 20 秒内调配出 2 kg 助焊剂。{Link(BionicParts.Bench)}每制作一枚{Link(BionicParts.Chip)}消耗 0.5 kg，每制作一节{Link(FossilLockerConfig.Battery)}消耗 10 kg。冶炼记忆钢和钨钢合金时需要另行制取复合熔剂。",
                $"The {Link(AdvancedMix.Id)} blends 1 kg of {Link(FieldMinerals.Tin)} with 1 kg of {gel} in 20 s for 2 kg of Soldering Flux. The {Link(BionicParts.Bench)} uses 0.5 kg per {Link(BionicParts.Chip)} and 10 kg per {Link(FossilLockerConfig.Battery)}. Memory Steel and Tungsten Steel require a separate Composite Flux."));
            Item(FruitPrep.Peel,Pick($"在厨房备料台剥开 1 颗{Link(LemonRules.Fruit)}可得 1 颗{Link(FruitPrep.Peeled)}和 200 g 柠檬皮。攒够 10 颗的果皮，加入 38 kg {fiber}和 60 kg 清水，在植物粉碎机制成 100 kg {blend}。",
                $"Peel a {Link(LemonRules.Fruit)} at a Kitchen Prep Table for a {Link(FruitPrep.Peeled)} and 200 g of peel. Pulverize peel from ten lemons with 38 kg of {fiber} and 60 kg of Water for 100 kg of {blend}."));
            Item(FruitPrep.Shell,Pick($"在厨房备料台剥开 1 颗{Link(Goods.Coconut)}可得 1 份{Link(FruitPrep.Meat)}和 1 个椰壳。每个椰壳重 2 kg，可单独储存。",
                $"Open one {Link(Goods.Coconut)} at a Kitchen Prep Table for a serving of {Link(FruitPrep.Meat)} and one shell. Each shell weighs 2 kg and can be stored separately."));
            Entry(PlantBlend.Id,Pick($"在植物粉碎机将 2 kg {Link(FruitPrep.Peel)}、38 kg {fiber}和 60 kg {Link("Water")}粉碎 40 秒，制成 100 kg 植物混合液。\n将液体送入沉降桶，选择「植物混合液」。装好{mesh}后静置 300 秒，无须絮凝剂。右下绿口排出 25 kg {oil}，左下蓝口排出 60 kg {polluted}，最后落下 15 kg {sediment}。\n每 100 kg 混合液降至 {ValeMatter.BlendFreezeC} ℃ 时分出 {PlantBlend.WaterKg} kg {Link("Ice")}，升至 {ValeMatter.BlendBoilC} ℃ 时分出 {PlantBlend.WaterKg} kg {Link("Steam")}。两种情况都留下 {ValeMatter.BlendSolidsKg} kg {sludge}，无法取得精油。",
                $"Pulverize 2 kg of {Link(FruitPrep.Peel)}, 38 kg of {fiber} and 60 kg of {Link("Water")} for 40 s to make 100 kg of Plant Blend.\nSelect Plant Blend at a Settling Tank. With a {mesh} installed, it settles in 300 s without Flocculant. The green outlet on the right drains 25 kg of {oil}, the blue outlet on the left drains 60 kg of {polluted}, then 15 kg of {sediment} drops.\nAt {ValeMatter.BlendFreezeC} °C, 100 kg of blend yields {PlantBlend.WaterKg} kg of {Link("Ice")}. At {ValeMatter.BlendBoilC} °C it yields {PlantBlend.WaterKg} kg of {Link("Steam")}. Both routes leave {ValeMatter.BlendSolidsKg} kg of {sludge} and destroy the oil."));
            string SolventPhase(string id,int freezeC,int hotC)
            {
                string frozen=Link(ValeMatter.FrozenId(id));
                string gas=Link("CarbonDioxide"),coal=Link("Carbon");
                const int solid=ValeMatter.CoalPercent;
                return Pick($"\n{freezeC} ℃ 时凝固为{frozen}，融化后可等质量回收原液。加热至 {hotC} ℃ 时，每 100 kg 分解为 {100-solid} kg {gas}和 {solid} kg {coal}，无法恢复。",
                    $"\nFreezes into {frozen} at {freezeC} °C. Melting recovers all of the solvent. At {hotC} °C, every 100 kg breaks down irreversibly into {100-solid} kg of {gas} and {solid} kg of {coal}.");
            }
            Entry(Solvents.PlantOil,Pick($"沉降桶每处理 100 kg {blend}可分离出 25 kg 植物精油。用作萃取剂时基础萃取率为 55%。与等量{royalGel}混合可制成{royal}。",
                $"A Settling Tank separates 25 kg of Plant Oil from 100 kg of {blend}. Its base extraction rate is 55%. Blend with an equal mass of {royalGel} to make {royal}.")+SolventPhase(Solvents.PlantOil,ValeMatter.OilFreezeC,ValeMatter.OilBreakdownC));
            Entry(Solvents.Royal,Pick($"基础化学调配台将 1 kg {royalGel}和 1 kg {oil}制成 2 kg 皇家溶剂。基础萃取率为 80%，装入{Link(Extraction.Crystal(true,4))}可提高到 100%。",
                $"Mix 1 kg of {royalGel} and 1 kg of {oil} at a Basic Chemical Station for 2 kg of Royal Solvent. A {Link(Extraction.Crystal(true,4))} raises the base extraction rate from 80% to 100%.")+SolventPhase(Solvents.Royal,ValeMatter.RoyalFreezeC,ValeMatter.RoyalBreakdownC));
            for(int solvent=0;solvent<ExtractPhases.BySolvent.Length;solvent++){
                var spec=ExtractPhases.BySolvent[solvent];
                var order=new ExtractOrder(1,solvent,0);
                Entry(spec.Waste,Pick(
                    $"使用{Link(order.Agent)}的Ⅰ～Ⅲ级精华萃取液在 {spec.ColdC} ℃ 冻结后，都会变成这种废料。回温至 {ExtractPhases.RaffinateFreezeC} ℃，等质量融为{spent}。精华已失活，无法再蒸馏出原浆或溶剂。",
                    $"Freezing any tier of {Link(order.Agent)} extract at {spec.ColdC} °C produces this residue. At {ExtractPhases.RaffinateFreezeC} °C it melts into an equal mass of {spent}. The essence is inactive. Distillation cannot recover slurry or solvent."));
            }
            Entry(ExtractOrder.Spent,Pick(
                $"精华萃取器的 2 号口排出萃余液。蒸馏每 100 kg 精华萃取液还会产出 45 kg 瓶装萃余液。三种萃取废料回温后也会融为萃余液。\n每 100 kg 萃余液在 {ExtractPhases.RaffinateFreezeC} ℃ 冻结时分出 90 kg {Link("Ice")}和 10 kg {sludge}，在 {ExtractPhases.RaffinateBoilC} ℃ 沸腾时分出 90 kg {Link("Steam")}和 10 kg {sludge}。两种处理都无法回收精华或溶剂。",
                $"Raffinate leaves the Essence Extractor through outlet 2. Distilling 100 kg of extract also yields 45 kg of bottled Raffinate. All three spent extracts melt into Raffinate.\nEach 100 kg separates into 90 kg of {Link("Ice")} at {ExtractPhases.RaffinateFreezeC} °C or 90 kg of {Link("Steam")} at {ExtractPhases.RaffinateBoilC} °C. Either route leaves 10 kg of {sludge}. No essence or solvent can be recovered."));
            for(int tier=1;tier<=3;tier++)
            {
                string powder=C.Powder(tier),solution=C.Solution(tier),slurry=C.Slurry(tier);
                string core=Link(C.Input(tier)),tierName=ValeGoods.Tiers[tier-1];
                string sand=C.Sand(tier)>0?Pick($"，另得 {C.Sand(tier)} kg 沙子",$" and {C.Sand(tier)} kg of Sand"):"";
                Item(powder,Pick($"碎石机用 40 秒研磨 1 枚完整的{core}（{C.CoreKg} kg），获得 {C.Dust(tier)} kg 粉末{sand}。\n在基础或高级化学调配台用 1 kg 粉末和 9 kg 瓶装清水制成 10 kg {Link(solution)}。冻结或煮沸该溶液可回收全部粉末。",
                    $"Crush a whole {core} ({C.CoreKg} kg) for 40 s to obtain {C.Dust(tier)} kg of powder{sand}.\nCombine 1 kg of powder with 9 kg of bottled Water at either Chemical Station for 10 kg of {Link(solution)}. Freezing or boiling the solution recovers all the powder."));
                Alias(W.HashOf(PhaseSolids.Residue(tier)).ToString(),null,Key(powder));
                var order=new ExtractOrder(tier,0,0);
                assays+=Assays(pages,order,slurry,solution,spent);
                Entry(solution,Pick($"将 1 kg {Link(powder)}溶于 9 kg 清水。左上口接入同级核心溶液，右上口接入萃取剂。精华萃取器按质量比 2∶1 连续处理，缺料时减速。\n乙醇、植物精油、皇家溶剂的基础萃取率分别为 30%、55%、80%。1 号口排出{Link(order.Id)}，2 号口排出{spent}。",
                    $"Dissolve 1 kg of {Link(powder)} in 9 kg of Water. Feed solution at the upper left and solvent at the upper right. The extractor continuously consumes two parts solution to one part solvent by mass. Low supply slows production.\nBase rates are 30% for Ethanol, 55% for Plant Oil and 80% for Royal Solvent. Outlet 1 releases {Link(order.Id)} and outlet 2 releases {spent}."));
                var source=Matter(solution);
                if(source!=null){
                    string cold=GameUtil.GetFormattedTemperature(source.lowTemp),hot=GameUtil.GetFormattedTemperature(source.highTemp);
                    EntryRecovery(solution,Pick(
                        $"每 100 kg 溶液降至 {cold} 可得到 90 kg {Link("Ice")}和 10 kg {Link(powder)}。加热至 {hot} 则得到 90 kg {Link("Steam")}和相同数量的粉末。回收的粉末可重新调配。",
                        $"Cooling 100 kg of solution to {cold} yields 90 kg of {Link("Ice")} and 10 kg of {Link(powder)}. Heating it to {hot} yields 90 kg of {Link("Steam")} and the same amount of powder. Reuse the powder at a Chemical Station."));
                }
                string fractions=tier==1?Pick("活性","active"):tier==2?Pick("活性和聚合","active and polymer"):Pick("活性、聚合和奇异","active, polymer and exotic");
                string frozenSlurry=ValeMatter.FrozenId(slurry);
                int freeze=ValeMatter.SlurryFreezeC(tier),hotLimit=ValeMatter.SlurryBreakdownC(tier);
                Entry(frozenSlurry,Pick(
                    $"升温至 {freeze} ℃ 后，等质量融回{Link(slurry)}，等级保持不变。",
                    $"At {freeze} °C it melts back into an equal mass of {Link(slurry)} of the same tier."));
                Entry(slurry,Pick($"用{Link(solution)}萃取，再将萃取液送入蒸馏器，选择匹配的等级和萃取剂。原浆保留核心等级，产量取决于萃取率。\n{tierName} 级原浆含有{fractions}成分。可送入独立的储液库保存。\n降至 {freeze} ℃ 时变为{Link(frozenSlurry)}，融化后保留等级。升至 {hotLimit} ℃ 时，每 100 kg 原浆分解为 90 kg {Link("CarbonDioxide")}和 10 kg {sludge}，无法恢复。",
                    $"Extract {Link(solution)}, then select the matching tier and solvent on the Distiller. The slurry retains the core tier. Its mass depends on extraction yield.\nTier {tierName} contains {fractions} fractions. Store this slurry in a separate Liquid Reservoir.\nFreezes into {Link(frozenSlurry)} at {freeze} °C and retains its tier on thawing. At {hotLimit} °C, 100 kg of slurry breaks down irreversibly into 90 kg of {Link("CarbonDioxide")} and 10 kg of {sludge}."));
            }

            for(int grade=1;grade<=4;grade++)foreach(bool isRoyal in new[]{false,true})
            {
                string type=Link(isRoyal?"PuddingRainbowCore":"PuddingHighCore");
                string bed=isRoyal?Pick("皇家晶床","Royal Crystal Bed"):Pick("普通晶床","Crystal Bed");
                string input=isRoyal?royalGel:gel;
                int gelKg=TrialBedRules.GelPerBatch(isRoyal);
                string bonus=N(Extraction.BonusHundredths(isRoyal,grade)/100d);
                string seconds=isRoyal?"600":"300";
                Item(Extraction.Crystal(isRoyal,grade),Pick(
                    $"{bed}以{type}为晶种，每批使用 {gelKg} kg {input}和 5 kg {concentrate}，生长 {seconds} 秒后可采收 15 kg 结晶。\n在精华萃取器中选用这种结晶可提高 {bonus} 个百分点的萃取率，每处理 100 kg 核心溶液消耗 500 g。\n采收时按整个生长期的环境定级。保持全暗、20～25 ℃、每格 1.5～2.5 kg 气体有利于获得完美结晶。",
                    $"Seed a {bed} with a {type}. Each batch uses {gelKg} kg of {input} and 5 kg of {concentrate} to grow 15 kg of crystals in {seconds} s.\nThe Essence Extractor consumes 500 g per 100 kg of Core Solution to raise extraction by {bonus} percentage "+(bonus=="1"?"point.":"points.")+
                    "\nQuality at harvest reflects conditions throughout growth. For a perfect crystal, maintain darkness, 20–25 °C and 1.5–2.5 kg of gas per tile."));
            }

            void More(string id,string title,string message)
            {
                if(CodexCache.entries.TryGetValue(id,out var page) && !page.disabled)
                    page.contentContainers.Add(Block(title,message));
            }
            More(ElementKey(Dewdrop.Rock),Pick("研磨","Crushing"),Pick(
                $"碎石机每处理 100 kg 凝胶岩可获得 5 kg {dust}和 95 kg 沙子。",
                $"Crush 100 kg of Gelstone for 5 kg of {dust} and 95 kg of Sand."));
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
            rows.Add(Block(Pick("萃取与蒸馏","Extraction and Distillation"),Pick(
                $"精华浓度固定为 10%。同等级、同溶剂的萃取液可以合并。每 100 kg {Link(feed)}搭配 50 kg 萃取剂。选择催化时另消耗 500 g 结晶，提高产量，浓度不变。两台设备满速总产出均为 5 kg/s，不计冷却液。\n蒸馏每 100 kg 萃取液可得 10 kg 同级{Link(slurry)}、45 kg 对应溶剂和 45 kg 瓶装{waste}。",
                $"Extract contains 10% essence. Match tier and solvent to mix. Each 100 kg of {Link(feed)} uses 50 kg of solvent. Optional catalysis consumes 500 g of crystal to raise yield without changing concentration. Both machines produce up to 5 kg/s in total, excluding coolant.\nDistilling 100 kg of extract yields 10 kg of {Link(slurry)}, 45 kg of the matching solvent and 45 kg of bottled {waste}.")));
            var limits=new StringBuilder();
            for(int s=0;s<ExtractPhases.BySolvent.Length;s++){
                var spec=ExtractPhases.BySolvent[s];
                var order=new ExtractOrder(basis.Tier,s,0);
                limits.Append(Pick($"{order.AgentZh}萃取液在 {spec.ColdC} ℃ 冻结为{Link(spec.Waste)}，{spec.HotC} ℃ 分解。",
                    $"{order.AgentEn} extract freezes into {Link(spec.Waste)} at {spec.ColdC} °C and decomposes at {spec.HotC} °C.")).Append('\n');
            }
            limits.Append(Pick($"冻结会失去精华和等级。直接过热时，每 100 kg 萃取液分解成 90 kg {Link("CarbonDioxide")}和 10 kg {Link(Seawater.Sludge)}。请用蒸馏器回收原浆和溶剂。",
                $"Freezing destroys the essence and its grade. Direct overheating turns 100 kg of extract into 90 kg of {Link("CarbonDioxide")} and 10 kg of {Link(Seawater.Sludge)}. Use a Distiller to recover slurry and solvent."));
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
                rows.Add(Block(Pick(first.AgentZh+" · 萃取率 · 每批原浆",first.AgentEn+" · Yield · Slurry per Batch"),table.ToString()));
            }
            return found;
        }
    }
}
