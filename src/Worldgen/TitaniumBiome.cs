using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Both new and saved moonlets derive "slime" from the legacy crust folder.
    // Only substitute the list used for presentation. Keep serialized identifiers,
    // surface, vacuum and the planet's generated subworlds intact.
    [HarmonyPatch(typeof(WorldContainer),"get_"+nameof(WorldContainer.Biomes))]
    internal static class TitaniumBiome
    {
        internal const string Token="puddingtitanium";
        internal const string Page="BIOMEPUDDINGTITANIUM";
        internal const string Key="STRINGS.SUBWORLDS.PUDDINGTITANIUM.";
        internal const string Icon="biomeIconPuddingtitanium";

        internal static List<string> Display(string path,List<string> list)
        {
            if(path!=Dewdrop.Moon || list==null)return list;
            List<string> copy=null;
            bool added=false;
            for(int i=0;i<list.Count;i++){
                string name=list[i];
                if(string.Equals(name,"slime",StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name,Token,StringComparison.OrdinalIgnoreCase)){
                    if(copy==null)copy=list.GetRange(0,i);
                    if(!added)copy.Add(Token);
                    added=true;
                }
                else copy?.Add(name);
            }
            return copy??list;
        }
        static void Postfix(WorldContainer __instance,ref List<string> __result)
        {
            if(__instance.worldName==Dewdrop.Wreck){
                __result=Display(Dewdrop.Moon,__result);
                if(__result!=null && !__result.Contains("puddingvalley"))
                    __result=new List<string>(__result){"puddingvalley"};
                return;
            }
            __result=(Dewdrop.IsHome(__instance.worldName) || __instance.worldName==Dewdrop.EscapeOil)
                ?DewdropBiomeRows.Display(__result,__instance.GeneratedBiomes)
                :Display(__instance.worldName,__result);
        }

        internal static string Title=>Pick("富钛生态","Titanium Biome");
        internal static string Description=>Pick(
            "钛矿脉沿氮气腔的边缘延伸。这里没有野生动植物。",
            "Titanium ore veins trace the edges of nitrogen pockets. No wild plants or critters live here.");
        internal static string Utility=>Pick(
            "在地表下寻找钛矿。开掘气腔前，先封好通往太空的通道，以免氮气逸散。",
            "Look for Titanium Ore below the surface. Seal passages to space before opening a pocket to keep the Nitrogen inside.");

        internal static Sprite Register()
        {
            Strings.Add(Key+"NAME",Title);
            Strings.Add(Key+"DESC",Description);
            Strings.Add(Key+"UTILITY",Utility);
            return StationIcons.Get(Icon);
        }
    }

    // The starmap caches the sprite the first time the row is instantiated.
    // Use the same early, main-thread event as the other HUD sprites.
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class TitaniumBiomeLoad
    {
        static void Prefix()
        {
            if(!DlcManager.IsExpansion1Active())return;
            TitaniumBiome.Register();
            DewdropBiomeRows.Register();
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.GenerateBiomeEntries))]
    internal static class TitaniumBiomePage
    {
        // These are the natural materials TitaniumTerrain paints, not the old
        // granite placeholder band, the lab's construction costs or vent products.
        internal static readonly string[] Resources={
            SlimeField.TitaniumOre,"PuddingNitrogen","Granite","IgneousRock","Obsidian","MaficRock","Regolith"
        };

        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            if(!DlcManager.IsExpansion1Active() || __result==null || CodexCache.entries==null ||
               __result.ContainsKey(TitaniumBiome.Page) || CodexCache.entries.ContainsKey(TitaniumBiome.Page))return;
            var picture=TitaniumBiome.Register();
            var rows=new List<ContentContainer>();
            var title=TitaniumBiome.Title;
            CodexEntryGenerator.GenerateTitleContainers(title,rows);
            rows.Add(SlimeBook.Section(Pick("地层与资源","Geology and Resources"),
                TitaniumBiome.Description+Pick(""," ")+TitaniumBiome.Utility));
            rows.Add(SlimeBook.Section(Pick("探索","Exploration"),Pick(
                "留意[Vent]。废弃的组构实验室里还留着一座化石柜。",
                "Look for the [Vent]. A fossil locker remains in the abandoned assembly laboratory.")));
            SlimeBiomeCards.Elements(rows,Resources);
            var entry=new CodexEntry("BIOMES",rows,title){
                parentId="BIOMES",name=title,icon=picture??Assets.GetSprite("codexIconBiome"),iconColor=Color.white
            };
            CodexCache.AddEntry(TitaniumBiome.Page,entry);
            __result.Add(TitaniumBiome.Page,entry);
        }
    }
}
