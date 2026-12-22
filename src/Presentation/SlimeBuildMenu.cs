using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using ToggleInfo = KIconToggleMenu.ToggleInfo;

namespace Pudding.Slimes
{
    // One native plan owner per prefab. The two top-level tabs reuse its button,
    // so search, placement, copy-building and material selection stay native.
    [HarmonyPatch(typeof(KIconToggleMenu),nameof(KIconToggleMenu.Setup),new[]{typeof(List<ToggleInfo>)})]
    internal static class SlimeBuildMenu
    {
        internal const string Icon="PuddingSlimeFacilitiesIcon";
        internal const string Chemistry="PuddingChemistry";
        internal const string ChemistryIcon="PuddingChemistryIcon";
        internal static string InDevelopment => SlimeText.Pick("正在开发","In development");
        private static readonly HashedString Slimes=HashCache.Get().Add("PuddingSlimeFacilities");
        private static readonly HashedString Chemicals=HashCache.Get().Add(Chemistry);
        private static readonly HashSet<string> Registered=new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string,HashedString> Tabs=new Dictionary<string,HashedString>(StringComparer.Ordinal);
        internal static IEnumerable<string> ChemicalIds => Registered;

        // Call for each real device at GeneratedBuildings registration. Existing
        // owners are retained, otherwise Refining supplies the native button.
        internal static void AddChemical(string id)
        {
            if(string.IsNullOrEmpty(id) || Array.IndexOf(SlimeFacilityPages.Fixtures,id)>=0 ||
               id==LegacyBionicChargerConfig.ID || Array.Exists(RocketSpecs.Parts,p=>p.Id==id)) return;
            Registered.Add(id);
            foreach(var plan in TUNING.BUILDINGS.PLANORDER)
                foreach(var row in plan.buildingAndSubcategoryData)
                    if(row.Key==id) return;
            string label=SlimeText.Pick("化学","Chemistry");
            const string prefix="STRINGS.UI.NEWBUILDCATEGORIES.PUDDINGCHEMISTRY.";
            if(!Strings.TryGet(prefix+"NAME",out _)) Strings.Add(prefix+"NAME",label);
            if(!Strings.TryGet(prefix+"BUILDMENUTITLE",out _)) Strings.Add(prefix+"BUILDMENUTITLE",label);
            ModUtil.AddBuildingToPlanScreen("Refining",id,Chemistry);
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id]=Chemistry;
        }

        private static void Prefix(KIconToggleMenu __instance,List<ToggleInfo> __0)
        {
            if(!(__instance is PlanScreen screen) || __0==null) return;
            var entries=AccessTools.Field(typeof(PlanScreen),"toggleEntries")?.GetValue(screen) as IList;
            if(entries==null || entries.Count!=__0.Count || entries.Count==0) return;
            var ctor=AccessTools.Constructor(entries[0].GetType(),
                new[]{typeof(ToggleInfo),typeof(HashedString),typeof(List<BuildingDef>),typeof(bool)});
            if(ctor==null) return;

            var facilities=new List<BuildingDef>();
            var chemistry=new List<BuildingDef>();
            Tabs.Clear();
            foreach(var plan in TUNING.BUILDINGS.PLANORDER)
            {
                if(!Game.IsCorrectDlcActiveForCurrentSave(plan)) continue;
                foreach(var row in plan.buildingAndSubcategoryData)
                {
                    string id=row.Key;
                    bool chemical=Registered.Contains(id);
                    if(!chemical && Array.IndexOf(SlimeFacilityPages.Fixtures,id)<0) continue;
                    if(id==BionicParts.Ruin || id==FossilLockerConfig.ID || id==LegacyBionicChargerConfig.ID ||
                       Tabs.ContainsKey(id)) continue;
                    var def=Assets.GetBuildingDef(id);
                    if(def==null || !def.IsAvailable() || !def.ShouldShowInBuildMenu() ||
                       !Game.IsCorrectDlcActiveForCurrentSave(def)) continue;
                    Tabs.Add(id,chemical ? Chemicals : Slimes);
                    (chemical ? chemistry : facilities).Add(def);
                }
            }

            // A distinct native ToggleEntry per category isolates the research
            // lock, inventory state and button selection of each tab.
            AddTab(Slimes,facilities,Icon,SlimeText.Pick("史莱姆","Slimes"),
                SlimeText.Pick("建造史莱姆设施。","Build slime facilities."));
            AddTab(Chemicals,chemistry,ChemistryIcon,SlimeText.Pick("化学","Chemistry"),
                chemistry.Count==0 ? InDevelopment : SlimeText.Pick("建造化学设备。","Build chemical processing equipment."));

            void AddTab(HashedString category,List<BuildingDef> defs,string icon,string label,string tooltip)
            {
                if(defs.Count==0 && category!=Chemicals) return;
                foreach(var info in __0)
                    if(info.userData is HashedString key && key==category) return;
                var sprite=StationIcons.Get(icon);
                if(sprite==null) return;
                if(!Assets.Sprites.ContainsKey(sprite.name+"_disabled"))
                    Assets.Sprites[sprite.name+"_disabled"]=sprite;
                var tab=new ToggleInfo(label,sprite.name,category,global::Action.NumActions,tooltip);
                entries.Add(ctor.Invoke(new object[]{tab,category,defs,false}));
                __0.Add(tab);
            }
        }

        // A real empty tab keeps global search, sandbox and copy-building free
        // of placeholder prefabs. Restore the native title when devices exist.
        [HarmonyPatch(typeof(PlanScreen),nameof(PlanScreen.RefreshCategoryPanelTitle))]
        private static class ChemistryTitle
        {
            private static void Postfix(PlanScreen __instance)
            {
                if(__instance.ActiveCategoryToggleInfo?.userData is HashedString active &&
                   active==Chemicals && !Tabs.ContainsValue(Chemicals) && BuildingGroupScreen.SearchIsEmpty)
                    __instance.PlanCategoryLabel.text=InDevelopment;
            }
        }

        [HarmonyPatch(typeof(PlanBuildingToggle),"StandardDisplayFilter")]
        private static class IncludeFacilities
        {
            // Search supplies a separate result and does not call this filter.
            private static void Postfix(PlanScreen ___planScreen,BuildingDef ___def,
                bool ___researchComplete,ref bool __result)
            {
                if(__result || !(___planScreen.ActiveCategoryToggleInfo?.userData is HashedString active) ||
                   (active!=Slimes && active!=Chemicals) || !Tabs.TryGetValue(___def.PrefabID,out var owner) ||
                   active!=owner) return;
                __result=___researchComplete || DebugHandler.InstantBuildMode || Game.Instance.SandboxModeActive;
            }
        }
    }
}
