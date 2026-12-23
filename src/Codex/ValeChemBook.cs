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
    internal static class ValeChemBook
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
            string soil=Link(ValeSoil.Soil),dirty=Link(ValeMatter.Dirty),dust=Link(W.Dust);
            string liquid=Link(W.Diluted),nutrient=Link(W.Nutrient),concentrate=Link(W.Rich);
            string floc=Link(W.Floc),sediment=Link(W.Mud),gel=Link(Goods.Gel);
            string fiber=Link(P.FiberId),oil=Link(Solvents.PlantOil),royal=Link(Solvents.Royal);
            string royalGel=Link("PuddingRoyalGel"),spent=Link(ExtractOrder.Spent);

            Entry(ValeSoil.Soil,Pick($"史莱姆湿谷的泥土中夹有凝胶土。泥浆分离器每 20 秒将 100 kg 凝胶土分离为 90 kg 泥土和 10 kg {dirty}。\n直接加热至 125 ℃ 时，95% 的质量变为泥土，其余变为蒸汽。",
                $"Found among Dirt in Slime Vale. A Sludge Press separates 100 kg of Gel Soil into 90 kg of Dirt and 10 kg of {dirty} in 20 s.\nAt 125 °C, 95% of its mass becomes Dirt and the rest becomes Steam."));
            Entry(ValeMatter.Dirty,Pick($"用泥浆分离器处理{soil}获得。将 10 kg 瓶装污浊凝胶和 92 kg 清水送入基础或高级化学调配台，可制成 102 kg {liquid}。\n降至 -20 ℃ 冻结。加热至 125 ℃ 时，泥土和蒸汽各占一半。",
                $"Press {soil} to obtain Dirty Gel. A Basic or Advanced Chemical Station mixes 10 kg of bottled Dirty Gel and 92 kg of Water into 102 kg of {liquid}.\nFreezes at -20 °C. At 125 °C it splits equally into Dirt and Steam."));
            Item(W.Dust,Pick($"碎石机每 40 秒将 100 kg {Link(Dewdrop.Rock)}粉碎为 5 kg 粉尘和 95 kg 沙子。将 5 kg 粉尘和 97 kg 清水调配成 102 kg {liquid}。",
                $"Crush 100 kg of {Link(Dewdrop.Rock)} in 40 s for 5 kg of dust and 95 kg of Sand. Mix 5 kg of dust with 97 kg of Water for 102 kg of {liquid}."));
            Entry(W.Diluted,Pick($"每批 102 kg 可用 5 kg {dust}加 97 kg 清水，或 10 kg {dirty}加 92 kg 清水。高级化学调配台还可混用 2.5 kg 粉尘、5 kg 污浊凝胶和 94.5 kg 清水。\n沉降桶静置 60 秒，得到 80 kg {nutrient}和 22 kg {sediment}。加入 1 kg {floc}后，沉降时间缩短到 20 秒，底泥增至 23 kg。\n降至 -6 ℃ 冻结。每 102 kg 加热至 110 ℃ 会分离出 5 kg 泥土和 97 kg 蒸汽。",
                $"For 102 kg, combine 5 kg of {dust} and 97 kg of Water, or 10 kg of {dirty} and 92 kg of Water. An Advanced Chemical Station also accepts 2.5 kg of dust, 5 kg of Dirty Gel and 94.5 kg of Water.\nA Settling Tank yields 80 kg of {nutrient} and 22 kg of {sediment} in 60 s. Adding 1 kg of {floc} cuts settling to 20 s and increases sediment to 23 kg.\nFreezes at -6 °C. At 110 °C, 102 kg yields 5 kg of Dirt and 97 kg of Steam."));
            Item(W.Floc,Pick($"在化学调配台混合 1 kg {gel}和 4 kg 沙子可制成 5 kg 絮凝剂。开启沉降桶的加速选项，每批 102 kg {liquid}使用 1 kg，初级营养液的产量不变。",
                $"Mix 1 kg of {gel} with 4 kg of Sand for 5 kg of Flocculant. Enable accelerated settling to spend 1 kg per 102 kg of {liquid}. The nutrient yield stays the same."));
            Item(W.Mud,Pick($"沉降桶处理{liquid}后留下的固体。每批通常得到 22 kg，使用絮凝剂时得到 23 kg。基础化学调配台可将 4 kg 底泥和 1 kg 泥土制成 5 kg 肥料。",
                $"Settling {liquid} leaves 22 kg per batch, or 23 kg with Flocculant. A Basic Chemical Station turns 4 kg of sediment and 1 kg of Dirt into 5 kg of Fertilizer."));
            Entry(W.Nutrient,Pick($"沉降桶每处理 102 kg {liquid}就会排出 80 kg 初级营养液，可直接灌溉{Link(ValeRules.Berry)}。\n蒸馏器可随进随出。满速每分钟将 100 kg 初级营养液分成 95 kg 清水和 5 kg {concentrate}，浓缩液以 105 ℃ 排出，蒸汽与冷却液在机内换热。清水和回流液的温度取决于冷却液的温度、流量和比热。直接加热至 105 ℃ 时水以蒸汽形式析出。降至 -3 ℃ 冻结。",
                $"A Settling Tank produces 80 kg from 102 kg of {liquid}. Irrigate a {Link(ValeRules.Berry)} directly.\nA Distiller separates 100 kg into 95 kg of Water and 5 kg of {concentrate}. Concentrate leaves at 105 °C. Coolant temperature, flow and heat capacity determine the temperatures of the condensed Water and the coolant return. Direct heating to 105 °C releases Steam. Freezes at -3 °C."));
            Entry(W.AlcoholGel,Pick($"在调配台将 10 kg {dirty}与 92 kg 乙醇混合，也可改用 5 kg {dust}与 97 kg 乙醇。沉降桶选择醇基，每批 102 kg 得 80 kg {Link(W.AlcoholFeed)}和 22 kg {sediment}。加入 1 kg {floc}可加快沉降，得到 23 kg 底泥。\n降至 -45 ℃ 冻结，89 ℃ 分解为乙醇蒸气和泥土。",
                $"Blend 10 kg of {dirty} with 92 kg of Ethanol, or 5 kg of {dust} with 97 kg of Ethanol. Select Ethanol at the Settling Tank. One 102 kg batch yields 80 kg of {Link(W.AlcoholFeed)} and 22 kg of {sediment}. Add 1 kg of {floc} for faster settling and 23 kg of sediment.\nFreezes at -45 °C. At 89 °C it breaks down into Ethanol Gas and Dirt."));
            Entry(W.AlcoholFeed,Pick($"由{Link(W.AlcoholGel)}沉降制得。仅用于提纯，不可直接灌溉。蒸馏器选择醇基，每 80 kg 可得 4 kg {concentrate}和 76 kg 回收乙醇。浓缩液以 84 ℃ 排出，乙醇蒸气在机内与冷却液换热后冷凝。\n降至 -55 ℃ 冻结，直接加热至 84 ℃ 时释放乙醇蒸气并析出 5% 浓缩营养液。",
                $"Obtained by settling {Link(W.AlcoholGel)}. Unsuitable for irrigation. Select Ethanol in the Distiller. Each 80 kg yields 4 kg of {concentrate} at 84 °C and 76 kg of Ethanol condensed by the coolant circuit.\nFreezes at -55 °C. At 84 °C it releases Ethanol Gas and leaves 5% concentrate."));
            Entry(W.Rich,Pick($"每 100 kg {nutrient}或{Link(W.AlcoholFeed)}可蒸馏出 5 kg，正好供普通晶床或皇家晶床培育一批结晶。泡泡莓无法直接吸收。\n降至 -24 ℃ 冻结。加热至 135 ℃ 时，40% 变为泥土，60% 变为蒸汽。",
                $"Distill 100 kg of {nutrient} or {Link(W.AlcoholFeed)} to obtain 5 kg, enough for one batch in a Crystal Bed or Royal Crystal Bed. Bubbleberries cannot absorb this concentrate.\nFreezes at -24 °C. At 135 °C it yields 40% Dirt and 60% Steam."));
            foreach(string id in new[]{ValeMatter.Dirty,W.Diluted,W.Nutrient,W.Rich,W.AlcoholGel,W.AlcoholFeed})
            {
                string ice="PuddingFrozen"+id.Substring("Pudding".Length);
                Entry(ice,Pick($"冷却{Link(id)}可使其冻结。融化后恢复为原液，重新液化后才能通过液体管道输送。",
                    $"Cool {Link(id)} to freeze it. Melt the solid back into the original liquid before pumping it through liquid pipes."));
            }

            Item(P.FiberId,Pick($"采收{Link(P.PlantId)}可获得植物纤维。基础化学调配台将 1 kg 植物纤维和 1 kg 乙醇调配成 2 kg {oil}。植物纤维不能替代芦苇纤维。",
                $"Harvest a {Link(P.PlantId)} for Plant Fiber. Blend 1 kg with 1 kg of Ethanol at a Basic Chemical Station for 2 kg of {oil}. Plant Fiber cannot replace Reed Fiber."));
            Item("PuddingFlux",Pick($"基础化学调配台用 1 kg {Link(FieldMinerals.Tin)}和 1 kg {gel}在 20 秒内调配出 2 kg 助焊剂。冶炼记忆钢和钨钢合金时需要另行制取复合熔剂。",
                $"A Basic Chemical Station blends 1 kg of {Link(FieldMinerals.Tin)} with 1 kg of {gel} in 20 s for 2 kg of Soldering Flux. Memory Steel and Tungsten Steel require a separate Composite Flux."));
            Entry(Solvents.PlantOil,Pick($"基础化学调配台用 1 kg {fiber}和 1 kg 乙醇制成 2 kg 植物精油。用作萃取剂时基础萃取率为 55%。与等量{royalGel}混合可制成{royal}。",
                $"Mix 1 kg of {fiber} with 1 kg of Ethanol for 2 kg of Plant Oil at a Basic Chemical Station. Its base extraction rate is 55%. Blend with an equal mass of {royalGel} to make {royal}."));
            Entry(Solvents.Royal,Pick($"基础化学调配台将 1 kg {royalGel}和 1 kg {oil}制成 2 kg 皇家溶剂。基础萃取率为 80%，装入{Link(Extraction.Crystal(true,4))}可提高到 100%。",
                $"Mix 1 kg of {royalGel} and 1 kg of {oil} at a Basic Chemical Station for 2 kg of Royal Solvent. A {Link(Extraction.Crystal(true,4))} raises the base extraction rate from 80% to 100%."));
            Entry(ExtractOrder.Spent,Pick("精华萃取器从右下方的 2 号出口排放萃余液。蒸馏精华萃取液时，未回收的那一半萃取剂也会变为瓶装萃余液。\n萃余液不含可再次提取的精华。出液仓满时暂停处理，疏通管道后自动恢复。",
                "The Essence Extractor drains Raffinate from outlet 2 at the lower right. The Distiller bottles the unrecovered half of the solvent as Raffinate.\nIt contains no recoverable essence. Processing pauses at a full outlet and resumes when space is available."));
            for(int tier=1;tier<=3;tier++)
            {
                string powder=C.Powder(tier),solution=C.Solution(tier),slurry=C.Slurry(tier);
                string core=Link(C.Input(tier)),tierName=ValeGoods.Tiers[tier-1];
                string sand=C.Sand(tier)>0?Pick($"，另得 {C.Sand(tier)} kg 沙子",$" and {C.Sand(tier)} kg of Sand"):"";
                Item(powder,Pick($"碎石机用 40 秒研磨 1 枚完整的{core}（{C.CoreKg} kg），获得 {C.Dust(tier)} kg 粉末{sand}。\n在基础或高级化学调配台用 1 kg 粉末和 9 kg 瓶装清水制成 10 kg {Link(solution)}。",
                    $"Crush a whole {core} ({C.CoreKg} kg) for 40 s to obtain {C.Dust(tier)} kg of powder{sand}.\nCombine 1 kg of powder with 9 kg of bottled Water at either Chemical Station for 10 kg of {Link(solution)}."));
                var order=new ExtractOrder(tier,0,0);
                assays+=Assays(pages,order,slurry,solution,spent);
                Entry(solution,Pick($"将 1 kg {Link(powder)}溶于 9 kg 清水。左上口接入同级核心溶液，右上口接入萃取剂。精华萃取器按质量比 2∶1 连续处理，缺料时减速。\n乙醇、植物精油、皇家溶剂的基础萃取率分别为 30%、55%、80%。1 号口排出{Link(order.Id)}，2 号口排出{spent}。",
                    $"Dissolve 1 kg of {Link(powder)} in 9 kg of Water. Feed solution at the upper left and solvent at the upper right. The extractor continuously consumes two parts solution to one part solvent by mass. Low supply slows production.\nBase rates are 30% for Ethanol, 55% for Plant Oil and 80% for Royal Solvent. Outlet 1 releases {Link(order.Id)} and outlet 2 releases {spent}."));
                string fractions=tier==1?Pick("活性","active"):tier==2?Pick("活性和聚合","active and polymer"):Pick("活性、聚合和奇异","active, polymer and exotic");
                Entry(slurry,Pick($"用{Link(solution)}萃取，再将萃取液送入蒸馏器，选择匹配的等级和萃取剂。原浆保留核心等级，产量取决于萃取率。\n{tierName} 级原浆含有{fractions}成分。当前可将原浆送入独立的储液库保存。",
                    $"Extract {Link(solution)}, then select the matching tier and solvent on the Distiller. The slurry retains the core tier. Its mass depends on extraction yield.\nTier {tierName} contains {fractions} fractions. Store this slurry in a separate Liquid Reservoir."));
            }

            for(int grade=1;grade<=4;grade++)foreach(bool isRoyal in new[]{false,true})
            {
                string type=Link(isRoyal?"PuddingRainbowCore":"PuddingHighCore");
                string bed=isRoyal?Pick("皇家晶床","Royal Crystal Bed"):Pick("普通晶床","Crystal Bed");
                string input=isRoyal?royalGel:gel;
                string bonus=N(Extraction.BonusHundredths(isRoyal,grade)/100d);
                string seconds=isRoyal?"600":"300";
                Item(Extraction.Crystal(isRoyal,grade),Pick(
                    $"{bed}以{type}为晶种，每批使用 10 kg {input}和 5 kg {concentrate}，生长 {seconds} 秒后可采收 15 kg 结晶。\n在精华萃取器中选用这种结晶，装入 1 kg 后，萃取率提高 {bonus} 个百分点。\n采收时按整个生长期的环境定级。保持全暗、20～25 ℃、每格 1.5～2.5 kg 气体有利于获得完美结晶。",
                    $"Seed a {bed} with a {type}. Each batch uses 10 kg of {input} and 5 kg of {concentrate} to grow 15 kg of crystals in {seconds} s.\nSelect this catalyst in the Essence Extractor and load 1 kg to raise extraction by {bonus} percentage "+(bonus=="1"?"point.":"points.")+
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
                $"浓度表示萃取率。等级、溶剂、浓度和配比相同的萃取液可合并。每 100 kg {Link(feed)}消耗 50 kg 萃取剂。管道连续排液，瓶装攒够一批再排出。\n蒸馏器连续产出同级{Link(slurry)}，满速每 14 秒处理一份萃取液，回收 25 kg 萃取剂，另排出 25 kg 瓶装{waste}。",
                $"Concentration records the extraction rate. Only matching tiers, solvents, concentrations and charge ratios can mix. Each 100 kg of {Link(feed)} uses 50 kg of solvent. Pipes discharge continuously and bottles are released in full lots.\nAt full speed, continuous distillation processes one charge every 14 s, yielding {Link(slurry)}, 25 kg of recovered solvent and 25 kg of bottled {waste}.")));
            for(int s=0;s<3;s++){
                var table=new StringBuilder();
                var first=new ExtractOrder(basis.Tier,s,0);
                for(int q=0;q<=Extraction.LastSlot;q++){
                    var order=new ExtractOrder(basis.Tier,s,q);
                    if(q>0)table.Append('\n');
                    table.Append(q==0?order.QualityName:Link(order.Catalyst)).Append("   ")
                        .Append(order.Percent).Append("   ").Append(N(order.EssenceKg)).Append(" kg");
                }
                rows.Add(Block(Pick(first.AgentZh+" · 浓度 · 每批原浆",first.AgentEn+" · Concentration · Slurry per Batch"),table.ToString()));
            }
            rows.Add(Block(Pick("旧液","Older extracts"),Pick(
                "旧液按原配比蒸馏。瓶装进料请选择对应的旧配比和瓶上标注的浓度，管道进料在空仓时自动识别同等级、同溶剂的浓度。",
                "Older extracts keep their original yields. For bottles, select the old charge ratio and labeled concentration. With an empty inlet, pipes detect the concentration for the chosen tier and solvent.")));
            return found;
        }
    }
}
