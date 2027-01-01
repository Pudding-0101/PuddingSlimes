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
            Pick("产地　富钛星、富钛矿带和史莱姆综合矿带。\n钛氮喷孔未调谐时，每次有 70% 概率喷出 2,700 K 氮气，30% 喷出[TitaniumGas]。\n可冷凝为[LiquidNitrogen]。每枚[Biochip]需 1 kg 瓶装氮气。","Found on the Titanium Asteroid and in the Titanium-Rich and Mixed Slime Ore Fields.\nAn untuned Titanium-Nitrogen Vent emits Nitrogen at 2,700 K (70%) or [TitaniumGas] (30%).\nCondense into [LiquidNitrogen]. Each [Biochip] needs 1 kg of bottled Nitrogen."),
            Pick("精炼[TitaniumOre]或冷却[MoltenTitanium]可得。\n\n[SlimeAssembler]每台用量\n• [BionicI] 100 kg，[BionicII] 200 kg。\n• [BionicIII] 400 kg，[BionicIV] 600 kg。\n每枚[Biochip]用 0.75 kg，每节[BioBattery]用 20 kg。\n\n可制作[MetalFeed]。[SmoothSlime]消化钛后，一半质量转为[RefinedGel]。","Refine [TitaniumOre] or cool [MoltenTitanium].\n\n[SlimeAssembler] requirements per unit\n• [BionicI] 100 kg, [BionicII] 200 kg.\n• [BionicIII] 400 kg, [BionicIV] 600 kg.\nAllow 0.75 kg per [Biochip] and 20 kg per [BioBattery].\n\nAlso used in [MetalFeed]. A [SmoothSlime] converts half the mass into [RefinedGel]."),
            Pick("冷凝[TitaniumGas]或熔化[TitaniumOre]、[Titanium]可得到熔融钛。冷却后凝固成钛。","Condense [TitaniumGas] or melt [TitaniumOre] or [Titanium] to obtain molten titanium. It solidifies into titanium when cooled."),
            Pick("冷凝成[MoltenTitanium]，继续冷却可得[Titanium]。\n未调谐的钛氮喷孔有 30% 概率喷出 4,300 K 钛蒸气，其余喷出[Nitrogen]。\n每层调谐用 80 kg 深渊晶石，概率提高 12 个百分点，产量 +20%，温度 +100 °C。最多 5 层。","Condense to [MoltenTitanium], then cool to [Titanium].\nUntuned vents emit titanium vapor at 4,300 K 30% of the time and [Nitrogen] otherwise.\nEach of up to 5 tuners uses 80 kg of Abyssalite and adds 12 percentage points to the chance, 20% to output and 100 °C to temperature."),
            Pick("• 凝露星的大片[Gelstone]中夹有锡矿，凝胶矿带和史莱姆综合矿带也有出产。\n• 可在金属精炼器中精炼成[Tin]，或加热得到[MoltenTin]。\n• [SmoothSlime]每消化 100 kg 锡矿可产出 60 kg 锡。\n• 启用《仿生增幅包》后，可在工作台用 200 kg 锡矿制作 1 个金属移动电源。","• Mine Tin Ore in large [Gelstone] deposits on Dewdrop or in the Gel and Mixed Slime Ore Fields.\n• Refine it into [Tin] at a Metal Refinery or melt it into [MoltenTin].\n• A [SmoothSlime] produces 60 kg of tin per 100 kg of ore eaten.\n• With the Bionic Booster Pack enabled, a Crafting Station can turn 200 kg of Tin Ore into one Metal Power Bank."),
            Pick("精炼[TinOre]或冷却[MoltenTin]可得。熔点低，避免用于高温区。\n每份[TenderCan]用 1 kg。也可制作[MetalFeed]。\n[SmoothSlime]消化锡后，一半质量转为[RefinedGel]。","Refine [TinOre] or cool [MoltenTin]. Avoid hot areas due to its low melting point.\nUse 1 kg per [TenderCan] or use as the metal in [MetalFeed].\nA [SmoothSlime] converts half the mass into [RefinedGel]."),
            Pick("熔胶矿带出产熔融锡，也可熔化[TinOre]或[Tin]获得。冷却后凝固成锡，继续加热则产生[TinGas]。","Harvest molten tin from the Molten Gel Field or melt [TinOre] or [Tin]. Cool the liquid to recover solid tin or heat it to produce [TinGas]."),
            Pick("加热[MoltenTin]可得到锡蒸气。先冷凝为熔融锡，再降温得到[Tin]。","Vaporize [MoltenTin] to obtain tin vapor. Condense it back to liquid and continue cooling to recover [Tin]."),
            Pick("• 富钛星、富钛矿带和史莱姆综合矿带出产钛矿。\n• 可在金属精炼器中精炼成[Titanium]或熔化得到[MoltenTitanium]。\n• [SmoothSlime]每消化 100 kg 钛矿可产出 60 kg 钛。\n• 启用《仿生增幅包》后，可在工作台用 200 kg 钛矿制作 1 个金属移动电源。","• Mine Titanium Ore on the Titanium Asteroid or in the Titanium-Rich and Mixed Slime Ore Fields.\n• Refine it into [Titanium] at a Metal Refinery or melt it into [MoltenTitanium].\n• A [SmoothSlime] produces 60 kg of titanium per 100 kg of ore eaten.\n• With the Bionic Booster Pack enabled, a Crafting Station can turn 200 kg of Titanium Ore into one Metal Power Bank."),
            Pick("• 流光洞窟、流光矿带和史莱姆综合矿带出产萤石。可用于建造。\n• 碎石机每 40 秒可将 100 kg 萤石磨成 5 kg [FluoritePowder]和 95 kg 沙子。","• Mine Fluorite in the Glimmer Grotto or in the Glimmer and Mixed Slime Ore Fields.\n• Use it for construction or process 100 kg in a Rock Crusher for 40 seconds to obtain 5 kg of [FluoritePowder] and 95 kg of Sand."),
            Pick("产于糖霜丘陵和凝露星的荒地，可用于建造。在碎石机中粉碎 100 kg 糖霜岩，40 秒得到 5 kg 蔗糖和 95 kg 沙子。","• Found in the Frosting Hills and the wasteland on Dewdrop.\n• Use it for construction or process 100 kg in a Rock Crusher for 40 seconds to obtain 5 kg of Sucrose and 95 kg of Sand."),
            Pick("[PulseReactor]每批 40 秒，产出 100 kg。需 77 kg [Titanium]、23 kg 瓶装[Nitrogen]和 1 节满电生物电池。\n\n布线　每批可铺 10 格[SuperWire]或建 5 座[SuperBridge]。[SuperTransformer]需两批。每 10 kg 另配 1 kg 橡胶或塑料。\n防爆　用作主材时，建筑可抵御 TNT 爆炸和苦力怕史莱姆自爆。",
                 "A [PulseReactor] makes 100 kg in 40 s from 77 kg of [Titanium], 23 kg of bottled [Nitrogen] and 1 charged Bio Battery.\n\nWiring    One batch covers 10 tiles of [SuperWire] or 5 [SuperBridge] units. A [SuperTransformer] takes two batches. Add 1 kg of Rubber or Plastic per 10 kg.\nBlast resistance    As the primary material, protects buildings from TNT and Creeper Slime explosions.")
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
