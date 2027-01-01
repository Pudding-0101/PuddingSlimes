using System;
using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Vanilla generates these pages using Element.id.ToString(), not the prefab tag.
    internal static class SlimeElementGuide
    {
        internal static readonly string[] Ids={Dewdrop.Rock,"PuddingSolidNitrogen","PuddingLiquidNitrogen",VentMatter.Gas,
            BionicParts.Titanium,"PuddingMoltenTitanium",VentMatter.Vapor,
            SlimeField.TinOre,FieldMinerals.Tin,SlimeField.MoltenTin,FieldMinerals.Steam,SlimeField.TitaniumOre,SlimeField.Fluorite,Dewdrop.FrostRock,NitrideMaterial.Id};
        internal static readonly string[] Notes={
            Pick("• 凝露星的水潭底部和泥土夹层中有凝胶岩，大片岩层中夹有[TinOre]。\n• 凝胶矿带和史莱姆综合矿带也有出产。\n• 凝胶岩可用于建造。焊接[Biochip]需要[Flux]。","• On Dewdrop, Gelstone lies beneath pools and between dirt layers.\n• Large deposits can contain [TinOre].\n• The Gel Ore Field and Mixed Slime Ore Field also yield Gelstone.\n• Use it for construction. Soldering a [Biochip] requires [Flux]."),
            Pick("冷冻[LiquidNitrogen]可获得固态氮。加热使其熔化，再汽化得到[Nitrogen]。","Freeze [LiquidNitrogen] to obtain solid nitrogen. Heat it to melt it, then vaporize the liquid to recover [Nitrogen]."),
            Pick("冷凝[Nitrogen]或熔化[SolidNitrogen]可获得液氮。继续降温可使液氮凝固。","Condense [Nitrogen] or melt [SolidNitrogen] to obtain liquid nitrogen. Further cooling freezes the liquid."),
            Pick("• 富钛星、富钛矿带和史莱姆综合矿带均有氮气。\n• 未经调谐的钛氮喷孔每次喷发有 70% 的概率喷出 2,700 K 的氮气，另有 30% 的概率喷出[TitaniumGas]。\n• 氮气可冷凝为[LiquidNitrogen]。\n• 每枚[Biochip]需要 1 kg 瓶装氮气。","• Find nitrogen on the Titanium Asteroid and in the Titanium-Rich and Mixed Slime Ore Fields.\n• Each untuned Titanium-Nitrogen Vent eruption has a 70% chance to emit nitrogen at 2,700 K and a 30% chance to emit [TitaniumGas].\n• Cool nitrogen to obtain [LiquidNitrogen].\n• Each [Biochip] requires 1 kg of bottled nitrogen."),
            Pick("• 在金属精炼器中精炼[TitaniumOre]，或冷却[MoltenTitanium]获得钛。\n• 在[SlimeAssembler]组装[BionicI]、[BionicII]、[BionicIII]和[BionicIV]分别需要 100、200、400 和 600 kg。\n• 每枚[Biochip]需要 0.75 kg，每节[BioBattery]需要 20 kg。\n• [SmoothSlime]消化钛后将一半质量转化为[RefinedGel]。\n• 也可用作[MetalFeed]的精炼金属原料。","• Refine [TitaniumOre] at a Metal Refinery or cool [MoltenTitanium].\n• A [SlimeAssembler] uses 100, 200, 400 or 600 kg for [BionicI], [BionicII], [BionicIII] or [BionicIV], respectively.\n• Each [Biochip] takes 0.75 kg and each [BioBattery] takes 20 kg.\n• A [SmoothSlime] converts half the mass of titanium eaten into [RefinedGel].\n• It can also supply the refined metal for [MetalFeed]."),
            Pick("冷凝[TitaniumGas]或熔化[TitaniumOre]、[Titanium]可得到熔融钛。冷却后凝固成钛。","Condense [TitaniumGas] or melt [TitaniumOre] or [Titanium] to obtain molten titanium. It solidifies into titanium when cooled."),
            Pick("• 未经调谐的钛氮喷孔每次喷发有 30% 的概率喷出 4,300 K 的钛蒸气，其余喷发产生[Nitrogen]。\n• 每层地质调谐消耗 80 kg 深渊晶石，钛蒸气概率增加 12 个百分点，产量增加 20%，温度升高 100 °C，最多 5 层。\n• 先冷凝为[MoltenTitanium]，再冷却为[Titanium]。","• Each untuned eruption has a 30% chance to emit titanium vapor at 4,300 K.\n• Other eruptions emit [Nitrogen]. Each tuner uses 80 kg of abyssalite and adds 12 percentage points to the vapor chance, 20% output and 100 °C.\n• Up to 5 tuners can be used. Condense it into [MoltenTitanium], then cool it into [Titanium]."),
            Pick("• 凝露星的大片[Gelstone]中夹有锡矿，凝胶矿带和史莱姆综合矿带也有出产。\n• 可在金属精炼器中精炼成[Tin]，或加热得到[MoltenTin]。\n• [SmoothSlime]每消化 100 kg 锡矿可产出 60 kg 锡。\n• 启用《仿生增幅包》后，可在工作台用 200 kg 锡矿制作 1 个金属移动电源。","• Mine Tin Ore in large [Gelstone] deposits on Dewdrop or in the Gel and Mixed Slime Ore Fields.\n• Refine it into [Tin] at a Metal Refinery or melt it into [MoltenTin].\n• A [SmoothSlime] produces 60 kg of tin per 100 kg of ore eaten.\n• With the Bionic Booster Pack enabled, a Crafting Station can turn 200 kg of Tin Ore into one Metal Power Bank."),
            Pick("• 在金属精炼器中精炼[TinOre]，或冷却[MoltenTin]得到锡。\n• 锡的熔点较低，建造时需留意环境温度。\n• 每份[TenderCan]需要 1 kg 锡。\n• [SmoothSlime]消化锡后将一半质量转化为[RefinedGel]。\n• 也可用作[MetalFeed]的精炼金属原料。","• Refine [TinOre] at a Metal Refinery or cool [MoltenTin].\n• Tin melts at a low temperature, so check the surroundings before building with it.\n• Each [TenderCan] requires 1 kg of tin.\n• A [SmoothSlime] converts half the mass of tin eaten into [RefinedGel].\n• It can also supply the refined metal for [MetalFeed]."),
            Pick("熔胶矿带出产熔融锡，也可熔化[TinOre]或[Tin]获得。冷却后凝固成锡，继续加热则产生[TinGas]。","Harvest molten tin from the Molten Gel Field or melt [TinOre] or [Tin]. Cool the liquid to recover solid tin or heat it to produce [TinGas]."),
            Pick("加热[MoltenTin]可得到锡蒸气。先冷凝为熔融锡，再降温得到[Tin]。","Vaporize [MoltenTin] to obtain tin vapor. Condense it back to liquid and continue cooling to recover [Tin]."),
            Pick("• 富钛星、富钛矿带和史莱姆综合矿带出产钛矿。\n• 可在金属精炼器中精炼成[Titanium]或熔化得到[MoltenTitanium]。\n• [SmoothSlime]每消化 100 kg 钛矿可产出 60 kg 钛。\n• 启用《仿生增幅包》后，可在工作台用 200 kg 钛矿制作 1 个金属移动电源。","• Mine Titanium Ore on the Titanium Asteroid or in the Titanium-Rich and Mixed Slime Ore Fields.\n• Refine it into [Titanium] at a Metal Refinery or melt it into [MoltenTitanium].\n• A [SmoothSlime] produces 60 kg of titanium per 100 kg of ore eaten.\n• With the Bionic Booster Pack enabled, a Crafting Station can turn 200 kg of Titanium Ore into one Metal Power Bank."),
            Pick("• 流光洞窟、流光矿带和史莱姆综合矿带出产萤石。可用于建造。\n• 碎石机每 40 秒可将 100 kg 萤石磨成 5 kg [FluoritePowder]和 95 kg 沙子。","• Mine Fluorite in the Glimmer Grotto or in the Glimmer and Mixed Slime Ore Fields.\n• Use it for construction or process 100 kg in a Rock Crusher for 40 seconds to obtain 5 kg of [FluoritePowder] and 95 kg of Sand."),
            Pick("产于糖霜丘陵和凝露星的荒地，可用于建造。在碎石机中粉碎 100 kg 糖霜岩，40 秒得到 5 kg 蔗糖和 95 kg 沙子。","• Found in the Frosting Hills and the wasteland on Dewdrop.\n• Use it for construction or process 100 kg in a Rock Crusher for 40 seconds to obtain 5 kg of Sucrose and 95 kg of Sand."),
            Pick("• 在[PulseReactor]中用 77 kg [Titanium]、23 kg 瓶装[Nitrogen]和 1 节满-生物电池，40 秒制得 100 kg 氮化钛。\n• 一批可铺设 10 格[SuperWire]或建造 5 座[SuperBridge]。一台[SuperTransformer]需要两批。每 10 kg 氮化钛另配 1 kg 橡胶或塑料。\n• 防爆性：以氮化钛为主材的建筑能抵御 TNT 爆炸和苦力怕史莱姆自爆。",
                 "• A [PulseReactor] converts 77 kg of [Titanium] and 23 kg of bottled [Nitrogen] into 100 kg of Titanium Nitride in 40 s using one charged Bio Battery.\n• One batch supplies 10 tiles of [SuperWire] or 5 units of [SuperBridge]. A [SuperTransformer] takes two batches. Add 1 kg of Rubber or Plastic per 10 kg of Titanium Nitride.\n• Buildings made primarily of Titanium Nitride resist TNT and Creeper Slime blasts.")
        };
        internal static string Page(string id)=>CodexCache.FormatLinkID(((SimHashes)Hash.SDBMLower(id)).ToString());
        // Resolve actual destinations, including one-way ore and alloy transitions.
        // Vanilla panels use numeric IDs for mod elements, except our bespoke material pages.
        internal static string TargetKey(Element target)
        {
            string key=CodexCache.FormatLinkID(target.id.ToString());
            if(target.id==FluxMaterial.HashId)key=CodexCache.FormatLinkID(FluxMaterial.Id);
            else if(target.id==SlimeGelMaterial.HashId)key=CodexCache.FormatLinkID(Goods.Gel);
            else if(target.id==GelCeramicMaterial.HashId)key=CodexCache.FormatLinkID(Goods.GelCeramic);
            else if(target.id==RoyalMaterial.HashId)key=CodexCache.FormatLinkID(RoyalMaterial.Id);
            else if(target.id==TungstenSteel.HashId)key=CodexCache.FormatLinkID(TungstenSteel.Id);
            else if(target.id==NeutronAlloy.HashId)key=CodexCache.FormatLinkID(NeutronAlloy.Id);
            else if(target.id==MemorySteel.HashId)key=CodexCache.FormatLinkID(MemorySteel.Id);
            return key;
        }
        static string Target(Element target) =>
            STRINGS.UI.FormatAsLink(STRINGS.UI.StripLinkFormatting(target.name),TargetKey(target));

        // ONI builds the element index first and owns the tag ID in its later
        // construction-material pass. Link to that exact page without reparenting it.
        internal static bool LinkAlloys(Dictionary<string,CodexEntry> entries, out CodexEntry page)
        {
            string key=CodexCache.FormatLinkID(Construction.HighStrengthAlloy);
            if(!entries.TryGetValue(key,out page) ||
                !entries.TryGetValue(CodexEntryGenerator_Elements.ELEMENT_TYPES,out var node) ||
                !(node is CategoryEntry group) || group.entriesInCategory.Contains(page))return false;
            group.entriesInCategory.Add(page);
            // Category generation already ran. Append one native tile to its grid.
            var grid=group.contentContainers.Find(row=>row.contentLayout==ContentContainer.ContentLayout.Grid);
            if(grid==null){
                grid=new ContentContainer(new List<ICodexWidget>(),ContentContainer.ContentLayout.Grid);
                group.contentContainers.Add(grid);
            }
            grid.content.Add(new CodexLabelWithLargeIcon(Construction.AlloyTitle,CodexTextStyle.BodyWhite,
                new Tuple<UnityEngine.Sprite,UnityEngine.Color>(page.icon,page.iconColor),key));
            return true;
        }

        internal static void AttachAlloys()
        {
            var entries=CodexCache.entries;
            if(!entries.TryGetValue(CodexCache.FormatLinkID(Construction.HighStrengthAlloy),out var native))return;
            var representative=ElementLoader.FindElementByHash(NeutronAlloy.HashId);
            if(representative==null || representative.disabled || representative.substance==null)
                representative=ElementLoader.FindElementByHash(SimHashes.Steel);
            if(representative!=null){
                var icon=Def.GetUISprite(representative);
                if(icon.first!=null){native.icon=icon.first;native.iconColor=icon.second;}
            }
            if(!LinkAlloys(entries,out var page))return;
            var tag=TagManager.Create(Construction.HighStrengthAlloy);
            var links=new List<ICodexWidget>();
            foreach(var e in ElementLoader.elements)
            {
                if(e==null || e.disabled || !e.IsSolid || !e.HasTag(tag) || e.substance==null)continue;
                if(!entries.TryGetValue(TargetKey(e),out var entry) || entry.disabled)continue;
                links.Add(new CodexIndentedLabelWithIcon(Target(e),CodexTextStyle.Body,Def.GetUISprite(e)));
                entry.contentContainers.Add(new ContentContainer(new List<ICodexWidget>{
                    new CodexText(Pick("元素类型　","Element Type  ")+STRINGS.UI.FormatAsLink(Construction.AlloyTitle,page.id)),
                    new CodexText(BlastGuide.AlloyProtection)
                },ContentContainer.ContentLayout.Vertical));
            }
            // Only relink the native materials grid when all members have destinations.
            // Keep the native building list and any extra materials contributed by other mods.
            var grid=page.contentContainers.Find(row=>row.contentLayout==ContentContainer.ContentLayout.GridTwoColumn);
            if(grid!=null && links.Count>0 && grid.content.Count==links.Count)grid.content=links;
            UnityEngine.Debug.Log("[PuddingSlimes] Linked native alloy codex page "+page.id+", members="+links.Count);
        }
        internal static void Phases(List<ContentContainer> rows,Element element)
        {
            if(element==null)return;
            var lines=new List<string>();
            if(element.lowTempTransition!=null)
                lines.Add(Pick("降温","Cooling")+"  "+element.lowTemp.ToString("0.##")+" K  →  "+Target(element.lowTempTransition));
            if(element.highTempTransition!=null)
                lines.Add(Pick("升温","Heating")+"  "+element.highTemp.ToString("0.##")+" K  →  "+Target(element.highTempTransition));
            if(lines.Count>0)rows.Add(SlimeBook.Section(Pick("相变温度与产物","Phase Transitions"),string.Join("\n",lines)));
        }
        internal static void Attach()
        {
            for(int i=0;i<Ids.Length;i++){
                var key=Page(Ids[i]);
                if(!CodexCache.entries.TryGetValue(key,out var entry)){
                    UnityEngine.Debug.LogWarning("[PuddingSlimes] Missing native element page "+Ids[i]+" ("+key+")");
                    continue;
                }
                Phases(entry.contentContainers,ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(Ids[i])));
                entry.contentContainers.Add(SlimeBook.Section(Pick("来源与用途","Sources and Uses"),Notes[i]));
            }
        }
    }
}
