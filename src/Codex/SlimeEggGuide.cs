using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class SlimeEggGuide
    {
        static readonly string Lux=Species.FireflyReferenceLux.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
        static readonly string Rads=Species.GammaReferenceRadsPerCycle.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal static readonly string LightHint=SlimeText.Fmt("光照高于 0 勒克斯即可累积。{0} 勒克斯下约每周期提升一次。",
                                                      "Light above 0 lux contributes. At {0} lux, the chance increases about once per cycle.",Lux);
        internal static readonly string RadiationHint=SlimeText.Fmt("辐射高于 0 拉德/周期即可累积。{0} 拉德/周期下约每周期提升一次。",
                                                          "Radiation above 0 rads/cycle contributes. At {0} rads/cycle, the chance increases about once per cycle.",Rads);

        internal static string ResinBath => Pick("初级营养液和浓缩营养液分别提供初级水润（幸福度 +1）和高级水润（幸福度 +2）。单格达到满格质量的 35% 即可，分别为 357 kg 和 423.5 kg。接触不消耗液体，离开后各持续 1 周期，只取较高值。",
            "Basic and Concentrated Nutrient Solution grant Basic (+1 Happiness) and Advanced Hydration (+2 Happiness), respectively. Each tile must be at least 35% full (357 kg or 423.5 kg). Contact consumes no liquid. Each bonus lasts 1 cycle after leaving and only the stronger applies.");
        internal static string BubbleHint => Pick("成年脂晶史莱姆接触浓缩营养液获得高级水润。效果期间每累计 60 秒，产下泡泡史莱姆蛋的概率就会提高一次。效果结束后保留进度。",
            "Adult Resin Slimes gain Advanced Hydration from Concentrated Nutrient Solution. Every 60 s with the effect increases the chance of laying a Bubble Slime Egg. Progress persists when the effect ends.");
        internal static string Name(Species s) => s.Creeper ? Pick("苦力怕史莱姆晶体","Creeper Slime Crystal") : s.Name + (s.Lightning || s.Bubble ? Pick("蛋"," Egg") : Pick("晶体"," Crystal"));

        internal static string Hatch(Species s)
        {
            var days=(s.Life*.2f).ToString("0");
            string adult="["+s.Key+"Slime]";
            return SlimeText.Fmt("质量　{0:0} kg / 枚\n自然孵化　{1} 周期\n幼体　{2}孵出后 {3:0} 周期长大。",
                       "Mass    {0:0} kg each\nNatural incubation    {1} cycles\nHatchling    A young {2} matures in {3:0} cycles.",Rules.EggMass,days,adult,Rules.BabyAge);
        }

        internal static string Source(Species s)
        {
            if(s.Ultimate){
                string core="["+s.Key+"Core]";
                return SlimeText.Fmt("• 研究皇家生物技术后，在[AdvancedDish]中加入 1 枚{0}（10 kg）和 100 kg [RoyalGel]，培育 300 秒。\n• 这样得到的晶体会孵出温顺幼体。\n• 究极阶成体不进行常规繁殖，成功分裂时留下 1 枚同种晶体。",
                           "• After researching Royal Biotechnology, culture 1 {0} (10 kg) and 100 kg of [RoyalGel] in an [AdvancedDish] for 300 seconds to obtain a Crystal that hatches tame.\n• Ultimate Slimes do not breed normally.\n• A successful split yields one Crystal of the same species.",core);
            }
            var same=s.SplitsAtOldAge?Pick("同种成体繁殖时会产下它，寿终分裂时也会留下它。",
                "Adults of this species can produce it through breeding or a successful split at the end of their lives."):
                Pick("同种成体繁殖时会产下它。","Adults of this species can lay this egg.");
            switch(s.Key){
                case "Bubble": return BubbleHint+"\n"+Pick("• 孵化需要 20 周期，幼体满 5 周期才会飞行。\n• 成体平时可产蛋，自然寿终成功分裂也会留下同种蛋。","• Incubation takes 20 cycles. Young cannot fly until age 5.\n• Adults lay eggs and can leave more when they split at the natural end of life.");
                case "Pop": return BlastGuide.CrystalSource(same);
                case "Lightning": return Pick("• 把 1 枚[FossilEgg]、50 kg [SlimeGel]和 100 kg 清水送到[Dish]或[AdvancedDish]。\n• 普通培养皿复苏需要 600 秒，高级培养皿需要 300 秒，复苏后的蛋会孵出温顺的幼体。",
                    "Take one [FossilEgg], 50 kg of [SlimeGel] and 100 kg of Water to a [Dish] or [AdvancedDish]. Revival takes 600 seconds in the standard dish or 300 in the advanced dish. The revived egg hatches into a tame Lightning Slime. ")+Pick("\n• 成体平时可产蛋。自然寿终成功分裂时，野生个体留下 1 枚蛋，驯养个体留下 2～4 枚蛋。",
                        "\n• Adults lay eggs normally. A successful end-of-life split leaves 1 egg for wild adults or 2–4 for tame adults.");
                case "Pudding": return Pick("在[AdvancedDish]用 1 份[PlainCustard]和 1 枚[RainbowCore]（10 kg）培育 150 秒，可得到一枚会孵出温顺幼体的晶体。",
                    "Combine one [PlainCustard] with 1 [RainbowCore] (10 kg) in an [AdvancedDish] for 150 seconds to obtain a Crystal that hatches tame. ")+same;
                case "Cat": return Pick("野生圣诞猫猫栖息在[Frosting]的积雪冷层。","Wild Jinglepaws live in the snowy reaches of [Frosting]. ")+same;
                case "Mossy": return same+Pick("给初阶亲代喂食[FiberFeed]也能提高产出这种晶体的概率。"," Feeding a [FiberFeed] to a basic Slime also improves the odds.");
                case "Smooth": return same+Pick("给初阶亲代喂食[MetalFeed]也能提高产出这种晶体的概率。"," Feeding a [MetalFeed] to a basic Slime also improves the odds.");
                case "Firefly": return same+Pick("初阶成体受到的光照越强，产出流萤晶体的几率提升越快。"," For adult basic Slimes, brighter light speeds up progress toward a Firefly Crystal. ")+LightHint;
                case "Resin": return same+Pick("给[MossySlime]喂食[PlasticFeed]也能提高产出这种晶体的概率。"," Feeding a [PlasticFeed] to a [MossySlime] also improves the odds.");
                case "BlazingSteel": return same+Pick("给[SmoothSlime]喂食铁矿、铁或[SteelFeed]也能提高产出这种晶体的概率。"," Feeding Iron Ore, Iron or [SteelFeed] to a [SmoothSlime] also improves the odds.");
                case "Gamma": return same+Pick("成年[FireflySlime]受到的辐射越强，产出伽马晶体的几率提升越快。"," For an adult [FireflySlime], stronger radiation speeds up progress toward a Gamma Crystal. ")+RadiationHint;
                default: return same+Pick("想培育变种时，在亲代产下晶体前调整饲料或光照。已经产下的晶体不会改变品种。",
                    "To breed a variant, adjust the parents' diet or lighting before the Crystal is laid. Its species is fixed once laid.");
            }
        }

        internal static string Handling(Species s)
        {
            string culture=s.Key=="BlazingSteel"?Pick("培养　可送至[PulseReactor]，转化为[PopSlimeCrystal]。取回后保留失败次数。\n",
                "Culture    Convert this crystal to a [PopSlimeCrystal] in the [PulseReactor]. It keeps its failure count when removed.\n"):"";
            string gel=s.IsPudding?"[CaramelGel]":"[SlimeGel]";
            return culture+SlimeText.Fmt("保育　放入运行中的[Nursery]可暂停孵化，取出后继续。\n失活或敲开　每枚产出 {0} kg 生蛋和 {1} kg {2}，无法再孵化。",
                       "Storage    An active [Nursery] pauses incubation until removal.\nCracking or loss of viability    Each yields {0} kg of Raw Egg and {1} kg of {2} and can no longer hatch.",Rules.RawEggKg,Rules.EggGelKg,gel);
        }
    }

    internal static class SlimePageGroup
    {
        internal static void Add(Dictionary<string,CodexEntry> pages,string group,string id,string title,GameObject obj,List<ContentContainer> body)
        {
            if(obj==null || CodexCache.entries.ContainsKey(CodexCache.FormatLinkID(id)) || CodexCache.FindSubEntry(id)!=null)return;
            var rows=new List<ContentContainer>();
            CodexEntryGenerator.GenerateTitleContainers(title,rows);
            var icon=Def.GetUISprite(obj);
            if(id=="PuddingCatSlimeCrystal" && icon.first!=null)
                icon=new Tuple<Sprite,Color>(SlimeEggPages.CatIcon(icon.first),icon.second);
            if(icon.first!=null)CodexEntryGenerator.GenerateImageContainers(new[]{icon},rows,ContentContainer.ContentLayout.Horizontal);
            rows.AddRange(body);
            var page=new CodexEntry(group,rows,title){parentId=group,name=title,icon=icon.first,iconColor=icon.second};
            CodexCache.AddEntry(id,page);
            pages.Add(page.id,page);
        }

        internal static void Publish(Dictionary<string,CodexEntry> result,Dictionary<string,CodexEntry> pages,string key,string label,string parent,Sprite categoryIcon=null)
        {
            if(pages.Count==0)return;
            var category=CodexEntryGenerator.GenerateCategoryEntry(key,label,pages,categoryIcon);
            category.parentId=category.category=parent;
            result.Add(key,category);
            CodexEntryGenerator.PopulateCategoryEntries(new List<CategoryEntry>{category});
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator_Creatures),nameof(CodexEntryGenerator_Creatures.GenerateEntries))]
    internal static class SlimeEggPages
    {
        // Standard crystals occupy ~50% of their 104x118 UI cells.
        // Jinglepaws is packed tightly (152x167 in 164x176). Restore the same
        // margins and baseline only for the codex, without changing its tile size.
        static Sprite catIcon;
        internal static Sprite CatIcon(Sprite source)
        {
            const int w=164,h=176, canvasW=300,canvasH=340, left=71,bottom=63;
            var rect=source.rect;
            if(rect.width!=w || rect.height!=h)return source;
            if(catIcon!=null)return catIcon;
            var atlas=source.texture;
            if(atlas==null)return source;
            Texture2D padded=null;
            try{
                padded=new Texture2D(canvasW,canvasH,TextureFormat.RGBA32,true);
                padded.wrapMode=TextureWrapMode.Clamp;
                padded.SetPixels32(new Color32[canvasW*canvasH]);
                if(atlas.isReadable){
                    padded.SetPixels(left,bottom,w,h,atlas.GetPixels((int)rect.x,(int)rect.y,w,h));
                }else{
                    var previous=RenderTexture.active;
                    var rt=RenderTexture.GetTemporary(atlas.width,atlas.height,0,
                        RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                    try{
                        Graphics.Blit(atlas,rt);
                        RenderTexture.active=rt;
                        padded.ReadPixels(rect,left,bottom,false);
                    }finally{
                        RenderTexture.active=previous;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
                padded.Apply(true,true);
                catIcon=Sprite.Create(padded,new Rect(0,0,canvasW,canvasH),new Vector2(.5f,.5f),100f,0u,SpriteMeshType.FullRect);
                if(catIcon!=null){
                    catIcon.name="PuddingCatSlimeCrystal_Codex";
                    return catIcon;
                }
            }catch(System.Exception ex){
                Debug.LogWarning("[PuddingSlimes] Jinglepaws codex icon fallback: "+ex.Message);
            }
            if(padded!=null)UnityEngine.Object.Destroy(padded);
            return source;
        }

        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            var group=CodexCache.FormatLinkID("PuddingSlimeEggs");
            if(__result.ContainsKey(group)||CodexCache.entries.ContainsKey(group))return;
            var pages=new Dictionary<string,CodexEntry>();
            foreach(var s in Species.All){
                var obj=Assets.TryGetPrefab(s.Egg);
                if(obj==null || Assets.TryGetPrefab(s.Id)==null)continue;
                SlimePageGroup.Add(pages,group,s.Egg,SlimeEggGuide.Name(s),obj,new List<ContentContainer>{
                    SlimeBook.Section(Pick("孵化与成长","Hatching and Growth"),SlimeEggGuide.Hatch(s)),
                    SlimeBook.Section(Pick("获取方式","Sources"),SlimeEggGuide.Source(s)+(s.Basic?Pick(
                        "\n第 10 周期起，打印舱可能送来开局生态对应的初阶晶体。[Dewdrop]开局可获得蓝或翠绿史莱姆晶体。第 25 周期起，所有初阶品种都有机会出现。每包 3 枚同种晶体。",
                        "\nFrom cycle 10, care packages can offer basic Slime Crystals native to the starting biome. On [Dewdrop], these are Blue or Verdant Slime Crystals. From cycle 25, all basic varieties are eligible. Each package contains 3 of one kind."):"")),
                    SlimeBook.Section(Pick("保育与加工","Storage and Cracking"),SlimeEggGuide.Handling(s))
                });
            }
            SlimePageGroup.Publish(__result,pages,group,Pick("史莱姆蛋与晶体","Slime Eggs and Crystals"),"CREATURES");
        }
    }

    // PLANORDER omits placed ruins. Keep existing native entries, including their recipe diagrams.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.GenerateBuildingEntries))]
    internal static class SlimeFacilityPages
    {
        internal static readonly string[] Fixtures=BlastGuide.Include(
            SuperGrid.WireId,SuperGrid.BridgeId,SuperGrid.TransformerId,
            BionicParts.Ruin,FossilLockerConfig.ID,BigButtonConfig.ID,LightningRodConfig.ID,BionicParts.Bench,BionicParts.Assembly,
            BionicChargerConfig.ID,"PuddingDish","PuddingAdvancedDish","PuddingNursery",RoyalLabConfig.ID,InterstellarPhoneConfig.ID,TradeStationConfig.ID,StarGateConfig.ID,StarFreightConfig.ID);
        internal static IEnumerable<string> AllIds()
        {
            foreach(string id in Fixtures) yield return id;
            foreach(var part in RocketSpecs.Parts) yield return part.Id;
        }

        // Native pages and placed ruins share the same section headings.
        internal static string Heading(string id)
        {
            if(id==BigButtonConfig.ID || (id!=null && (id==BlastGuide.Generator || id==BlastGuide.Royal)))return Pick("发电条件","Generating Power");
            if(id==Chemistry.PulseReactorConfig.ID)return Pick("电击配方与晶体培养","Electric Recipes and Crystal Culture");
            if(id==BionicParts.Ruin || id==FossilLockerConfig.ID)return Pick("遗迹探索","Exploring the Ruins");
            if(System.Array.IndexOf(Fixtures,id)>=0)return Pick("解锁与使用","Unlocking and Operation");
            if(System.Array.Exists(RocketSpecs.Parts,p=>p.Id==id))return Pick("建造与飞行","Construction and Flight");
            switch(id){
                case "MicrobeMusher":return Pick("液体白口与史莱姆配方","White Liquid Inlet and Slime Recipes");
                case KilnConfig.ID:case MetalRefineryConfig.ID:case SupermaterialRefineryConfig.ID:
                case "CookingStation":case "GourmetCookingStation":case "EggCracker":
                    return Pick("史莱姆配方","Slime Recipes");
                default:return null;
            }
        }

        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            var group=CodexCache.FormatLinkID("PuddingSlimeFacilities");
            if(__result.ContainsKey(group)||CodexCache.entries.ContainsKey(group)){
                PublishChemistry(__result);
                return;
            }
            ValeChemBook.AddFiberNotes(__result);
            var pages=new Dictionary<string,CodexEntry>();
            int expected=0, reused=0;
            foreach(string id in AllIds()){
                expected++;
                string key=CodexCache.FormatLinkID(id);
                // Index PLANORDER and rocket pages here too. Keep their original parent,
                // links, unlocks, and native recipe diagrams intact.
                if(CodexCache.entries.TryGetValue(key,out var existing) && existing!=null){
                    pages.Add(key,existing);
                    reused++;
                    continue;
                }
                var obj=Assets.TryGetPrefab(id);
                if(obj==null || !DewBook.Notes.TryGetValue(id,out var note)){
                    Debug.LogWarning("[PuddingSlimes] Missing facility prefab or note "+id);
                    continue;
                }
                var title=STRINGS.UI.StripLinkFormatting(obj.GetProperName());
                SlimePageGroup.Add(pages,group,id,title,obj,new List<ContentContainer>{
                    SlimeBook.Section(Heading(id) ?? Pick("使用方法","Operation"),note)
                });
                if(!pages.ContainsKey(key))Debug.LogWarning("[PuddingSlimes] Missing facility link "+id);
            }
            Debug.Log("[PuddingSlimes] Codex facilities "+pages.Count+"/"+expected+" native="+reused);
            SlimePageGroup.Publish(__result,pages,group,Pick("史莱姆设施与遗迹","Slime Facilities and Ruins"),"BUILDINGS",
                StationIcons.Get(SlimeBuildMenu.Icon));
            PublishChemistry(__result);
        }

        // GenerateEntriesForBuildingsInCategory prefixes the PLANORDER key.
        // The fallback and the navigator must use that same building category.
        internal static string ChemistryGroup => CodexCache.FormatLinkID("BUILD_CATEGORY_"+SlimeBuildMenu.Chemistry);
        private static void PublishChemistry(Dictionary<string,CodexEntry> result)
        {
            string group=ChemistryGroup;
            if(result.ContainsKey(group) || CodexCache.entries.ContainsKey(group))return;
            var pages=new Dictionary<string,CodexEntry>();
            foreach(string id in SlimeBuildMenu.ChemicalIds){
                string key=CodexCache.FormatLinkID(id);
                if(CodexCache.entries.TryGetValue(key,out var page) && page!=null)
                    pages[key]=page;
            }
            var title=Pick("化学","Chemistry");
            var icon=StationIcons.Get(SlimeBuildMenu.ChemistryIcon);
            if(pages.Count!=0){
                SlimePageGroup.Publish(result,pages,group,title,"BUILDINGS",icon);
                return;
            }
            // Native category, with a text body instead of a dummy building link.
            var empty=CodexEntryGenerator.GenerateCategoryEntry(group,title,pages,icon);
            empty.parentId=empty.category="BUILDINGS";
            empty.contentContainers.Add(new ContentContainer(new List<ICodexWidget>{
                new CodexText(SlimeBuildMenu.InDevelopment)
            },ContentContainer.ContentLayout.Vertical));
            result.Add(group,empty);
        }
    }
}
