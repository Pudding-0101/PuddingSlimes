using System;
using System.Collections.Generic;
using ProcGen;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using SubworldUI = STRINGS.UI.CODEX.SUBWORLDS;

namespace Pudding.Slimes
{
    // Six cards and one Wasteland detail use these pictures. A field's child page
    // keeps its own POI sprite. No plant, element or starmap sprite is replaced.
    internal static class SlimeBiomeCards
    {
        internal const string SeaPage="BIOMEPUDDINGSULFURSEA";
        internal const string WastesPage="BIOMEPUDDINGWASTELAND";
        internal static bool HasWastes=>SettingsCache.subworlds!=null &&
            (SettingsCache.subworlds.ContainsKey(Dewdrop.Orchard)||SettingsCache.subworlds.ContainsKey(Dewdrop.Terrace));
        internal static bool HasSea=>SettingsCache.subworlds!=null &&
            (SettingsCache.subworlds.ContainsKey(Dewdrop.SmallSea)||SettingsCache.subworlds.ContainsKey(Dewdrop.ClassicSea))
            && ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(Dewdrop.SeaWater))!=null;

        internal static Sprite Picture(string page)
        {
            switch(page){
                case DewBook.Overview: return StationIcons.Get("PuddingBiomeDewdrop");
                case "BIOMEPUDDINGVALLEY": return StationIcons.Get("PuddingBiomeVale");
                case "BIOMEPUDDINGGLIMMER": return StationIcons.Get("PuddingBiomeGlimmer");
                case "BIOMEPUDDINGFROSTING": return StationIcons.Get("PuddingBiomeFrosting");
                case WastesPage: return StationIcons.Get("PuddingBiomeWasteland");
                case SeaPage: return StationIcons.Get("PuddingBiomeSulfurSea");
                case DewdropBiomeRows.DepthsPage: return Assets.GetSprite("biomeIconMagma")??Assets.GetSprite("codexIconBiome");
                case DewBook.FieldPage: return StationIcons.Get("PuddingBiomeFields");
                default: return null;
            }
        }

        // Subworld tags include aliases (PuddingVale_*, PuddingSparseBug, etc.)
        // pointing to a different prefab. Resolve them before deduplication.
        sealed class Inventory
        {
            readonly HashSet<string> matter=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            readonly HashSet<string> life=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly List<string> elements=new List<string>(), prefabs=new List<string>();
            internal void AddElement(string id)
            {
                if(!string.IsNullOrEmpty(id)&&matter.Add(id))elements.Add(id);
            }
            void AddMob(string id)
            {
                if(string.IsNullOrEmpty(id))return;
                var mobs=SettingsCache.mobs;
                string prefab=mobs!=null && mobs.HasMob(id)?mobs.GetMob(id)?.prefabName:null;
                id=string.IsNullOrEmpty(prefab)?id:prefab;
                if(life.Add(id))prefabs.Add(id);
            }
            internal void Merge(Inventory other)
            {
                foreach(var id in other.elements)AddElement(id);
                foreach(var id in other.prefabs)if(life.Add(id))prefabs.Add(id);
            }
            internal void Read(SubWorld zone,int kind)
            {
                // The final terrain pass replaces these materials after the biome
                // and feature bands are drawn. Do not apply these rules to POIs.
                void Natural(string id)
                {
                    if(id=="SandStone")id=Dewdrop.Rock;
                    else if(id=="ToxicSand")id="Dirt";
                    else if(kind==2 && id=="Granite")id=Dewdrop.Fluorite;
                    else if((kind==3 || kind==Wasteland) && id=="IgneousRock")id=Dewdrop.FrostRock;
                    AddElement(id);
                }
                var bands=SettingsCache.biomes?.BiomeBackgroundElementBandConfigurations;
                if(zone.biomes!=null)foreach(var b in zone.biomes){
                    if(bands!=null && bands.TryGetValue(b.name,out var layers))
                        foreach(var layer in layers)Natural(layer.content);
                    if(b.tags!=null)foreach(string tag in b.tags)AddMob(tag);
                }
                if(zone.features!=null)foreach(var f in zone.features){
                    var room=SettingsCache.GetCachedFeature(f.type);
                    if(room==null)continue;
                    if(room.ElementChoiceGroups!=null)foreach(var group in room.ElementChoiceGroups.Values)
                        if(group.choices!=null)foreach(var choice in group.choices)
                            if(choice.weight>0f)Natural(choice.element);
                    if(room.internalMobs!=null)foreach(var mob in room.internalMobs)AddMob(mob.type);
                }
                if(kind==1){
                    if(Chemistry.ValeSoil.DirtFraction>0 && matter.Contains("Dirt"))AddElement(Chemistry.ValeSoil.Soil);
                    if(matter.Contains(Dewdrop.Rock))AddElement(SlimeField.TinOre);
                }
                // DewdropMelt fills a sealed substrate after world generation.
                if(kind==-1)foreach(var id in new[]{"MoltenIron","MoltenCopper","MoltenGold","LeadGas","CopperGas","PuddingTinGas","IronGas"})AddElement(id);
            }
        }

        static string Label(string name,string id)
        {
            string key=CodexCache.FormatLinkID(id);
            string plain=STRINGS.UI.StripLinkFormatting(name);
            bool valid=CodexCache.entries.TryGetValue(key,out var page)?!page.disabled:CodexCache.FindSubEntry(key)!=null;
            return valid?STRINGS.UI.FormatAsLink(plain,key):plain;
        }

        // Reuse a native header and its list when the game generated the overview.
        // Leave all other containers, hyperlinks and the introductory text alone.
        static void Group(List<ContentContainer> rows,string title,List<ICodexWidget> items)
        {
            if(items.Count==0)items.Add(new CodexIndentedLabelWithIcon(SubworldUI.NONE,CodexTextStyle.Body,
                new Tuple<Sprite,Color>(Assets.GetSprite("inspectorUI_cannot_build"),Color.red)));
            var body=new ContentContainer(items,ContentContainer.ContentLayout.Vertical);
            for(int i=0;i<rows.Count;i++){
                var content=rows[i].content;
                if(content==null || content.Count!=3 || !(content[0] is CodexSpacer) ||
                   !(content[1] is CodexText heading) || heading.style!=CodexTextStyle.Subtitle ||
                   heading.text!=title || !(content[2] is CodexSpacer))continue;
                if(i+1<rows.Count && rows[i+1].content!=null &&
                   rows[i+1].content.TrueForAll(item=>item is CodexIndentedLabelWithIcon))rows[i+1]=body;
                else rows.Insert(i+1,body);
                return;
            }
            rows.Add(new ContentContainer(new List<ICodexWidget>{
                new CodexSpacer(),new CodexText(title,CodexTextStyle.Subtitle),new CodexSpacer()
            },ContentContainer.ContentLayout.Vertical));
            rows.Add(body);
        }

        static void Append(List<ContentContainer> rows,Inventory inventory)
        {
            var elements=new List<ICodexWidget>();
            var plants=new List<ICodexWidget>();
            var critters=new List<ICodexWidget>();
            var seen=new HashSet<SimHashes>();
            foreach(string id in inventory.elements){
                var element=id.StartsWith("Pudding",StringComparison.Ordinal)
                    ?ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(id)):ElementLoader.FindElementByName(id);
                if(element==null || element.disabled || element.substance==null || !seen.Add(element.id))continue;
                elements.Add(new CodexIndentedLabelWithIcon(Label(element.name,element.id.ToString()),
                    CodexTextStyle.Body,Def.GetUISprite(element.substance)));
            }
            foreach(string id in inventory.prefabs){
                var obj=Assets.TryGetPrefab(id);
                if(obj==null || obj.HasTag(GameTags.DeprecatedContent) || obj.HasTag(GameTags.HideFromCodex) ||
                    obj.HasTag(GameTags.Seed) || obj.HasTag(GameTags.CropSeed) || obj.HasTag(GameTags.PlantBranch) ||
                    !Game.IsCorrectDlcActiveForCurrentSave(obj.GetComponent<KPrefabID>()))continue;
                bool animal=obj.HasTag(GameTags.Creature);
                if(!animal && obj.GetComponent<Harvestable>()==null && obj.GetComponent<SeedProducer>()==null &&
                   obj.GetComponent<WiltCondition>()==null)continue;
                (animal?critters:plants).Add(new CodexIndentedLabelWithIcon(
                    Label(obj.GetProperName(),id),CodexTextStyle.Body,Def.GetUISprite(obj)));
            }
            Group(rows,SubworldUI.ELEMENTS,elements);
            Group(rows,SubworldUI.PLANTS,plants);
            Group(rows,SubworldUI.CRITTERS,critters);
        }

        internal static void Elements(List<ContentContainer> rows,IEnumerable<string> resources)
        {
            var items=new Inventory();
            foreach(var id in resources)items.AddElement(id);
            Append(rows,items);
        }

        internal static void Fields(List<ContentContainer> rows,IEnumerable<SlimeField> fields)
        {
            var items=new Inventory();
            foreach(var field in fields)foreach(var id in field.ore)items.AddElement(id);
            Append(rows,items);
        }

        // Layout and the final terrain pass deliberately share a rock budget for
        // these rooms. Only their codex grouping and local names are different.
        const int Wasteland=5, Sea=4;
        internal static int Region(string id)
        {
            if(id==Dewdrop.Orchard || id==Dewdrop.Terrace)return Wasteland;
            return Dewdrop.IsSea(id)?Sea:Dewdrop.Habitat(id);
        }

        static void AddWastes(Dictionary<string,CodexEntry> pages,Inventory inventory)
        {
            // Do not replace the vanilla icon or put the variant's resources
            // into the vanilla inventory. Only append a scoped child section.
            if(!pages.TryGetValue("BIOMEWASTELAND",out var parent) &&
               !pages.TryGetValue(DewBook.Overview,out parent))return;
            if(CodexCache.FindSubEntry(WastesPage)!=null)return;
            string title=DewBook.Aliases["ValeWastes"][1];
            var rows=new List<ContentContainer>();
            CodexEntryGenerator.GenerateTitleContainers(title,rows);
            var picture=Picture(WastesPage);
            if(picture!=null)CodexEntryGenerator.GenerateImageContainers(picture,rows);
            rows.Add(SlimeBook.Section(Pick("地层与资源","Geology and Resources"),Pick(
                "[Dewdrop]的荒地初始温度为 20～30 °C。泥土和硫之间夹着[FrostRock]，局部可见[Sucrose]。",
                "The wasteland on [Dewdrop] starts at 20–30 °C. Veins of [FrostRock] run through dirt and sulfur, with occasional deposits of [Sucrose].")));
            rows.Add(SlimeBook.Section(Pick("野生生物","Wildlife"),Pick(
                "[Sweetle]在[Grubfruit]间觅食。虫果果虫可通过繁殖获得。",
                "[Sweetle] forages among [Grubfruit]. Grubgrubs can be bred in the colony.")));
            Append(rows,inventory);
            var child=new SubEntry(WastesPage,parent.id,rows,title){icon=picture??parent.icon,iconColor=Color.white};
            parent.subEntries.Add(child);
        }

        internal static void Populate(Dictionary<string,CodexEntry> pages)
        {
            var byRegion=new Dictionary<int,Inventory>();
            if(SettingsCache.subworlds==null)return;
            foreach(var pair in SettingsCache.subworlds){
                if(pair.Value==null || string.IsNullOrEmpty(pair.Key))continue;
                int kind=Region(pair.Key);
                if(kind==0 || kind < -1)continue; // unrelated biomes and the Titanium Crust
                if(!byRegion.TryGetValue(kind,out var local))byRegion[kind]=local=new Inventory();
                local.Read(pair.Value,kind);
            }
            var planet=new Inventory();
            void Bind(int kind,string pageId)
            {
                if(!byRegion.TryGetValue(kind,out var group))return;
                planet.Merge(group);
                if(pageId!=null && pages.TryGetValue(pageId,out var entry))Append(entry.contentContainers,group);
            }
            Bind(1,"BIOMEPUDDINGVALLEY");
            Bind(2,"BIOMEPUDDINGGLIMMER");
            Bind(3,"BIOMEPUDDINGFROSTING");
            Bind(Sea,SeaPage);
            if(byRegion.TryGetValue(Wasteland,out var wastes)){
                planet.Merge(wastes);
                AddWastes(pages,wastes);
            }
            if(byRegion.ContainsKey(-1)){
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(DewdropBiomeRows.DepthsTitle,rows);
                rows.Add(SlimeBook.Section(Pick("地层与资源","Geology and Resources"),DewdropBiomeRows.DepthsText));
                DewBook.AddPage(pages,DewdropBiomeRows.DepthsPage,DewdropBiomeRows.DepthsTitle,"MoltenIron",rows);
                Bind(-1,DewdropBiomeRows.DepthsPage);
            }
            if(pages.TryGetValue(DewBook.Overview,out var overview)){
                var scene=Picture(DewBook.Overview);
                if(scene!=null){overview.icon=scene;overview.iconColor=Color.white;}
                if(planet.elements.Count>0)Append(overview.contentContainers,planet);
            }
        }
    }
}
