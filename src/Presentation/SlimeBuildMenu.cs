using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using ToggleInfo = KIconToggleMenu.ToggleInfo;

namespace Pudding.Slimes
{
    // Chemistry owns its native buttons. The Slime tab is a shortcut to
    // facilities that are still available in the ordinary build categories.
    [HarmonyPatch(typeof(KIconToggleMenu),nameof(KIconToggleMenu.Setup),new[]{typeof(List<ToggleInfo>)})]
    internal static class SlimeBuildMenu
    {
        internal const string Icon="PuddingSlimeFacilitiesIcon";
        internal const string Chemistry="PuddingChemistry";
        internal const string ChemistryIcon="PuddingChemistryIcon";
        internal static string InDevelopment => SlimeText.Pick("正在开发","In development");
        private static readonly HashedString Slimes=HashCache.Get().Add("PuddingSlimeFacilities");
        private static readonly HashedString Chemicals=HashCache.Get().Add(Chemistry);
        private static readonly HashedString Farm=HashCache.Get().Add("Farm");
        private static readonly HashSet<string> Registered=new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> Shortcuts=new HashSet<string>(StringComparer.Ordinal);
        internal static IEnumerable<string> ChemicalIds => Registered;

        // Advanced Farm Station already has a process guide. Give it a build
        // shortcut without publishing a second facility page in the codex.
        internal static bool IsFacility(string id)=>id==global::Pudding.Slimes.Chemistry.AlgaeReactorConfig.ID ||
            id==global::Pudding.Slimes.Chemistry.AdvancedFarmConfig.ID ||
            Array.IndexOf(SlimeFacilityPages.Fixtures,id)>=0;

        // Only expose existing, eligible facility buttons. Search and the codex keep the native owner.
        internal static bool IsShortcutTab(HashedString active,string id)=>active==Slimes ||
            (active==Farm && id==global::Pudding.Slimes.Chemistry.AlgaeReactorConfig.ID);

        // PlanScreen uses PLANORDER directly for search, copied buildings,
        // research highlights and button ownership. All need the same owner.
        internal static void AddChemical(string id)
        {
            if(string.IsNullOrEmpty(id) || IsFacility(id) ||
               id==LegacyBionicChargerConfig.ID || Array.Exists(RocketSpecs.Parts,p=>p.Id==id)) return;
            var plans=TUNING.BUILDINGS.PLANORDER;
            if(!plans.Exists(plan=>plan.category==Chemicals))
            {
                string label=SlimeText.Pick("化学","Chemistry");
                const string category="STRINGS.UI.BUILDCATEGORIES.PUDDINGCHEMISTRY.";
                const string section="STRINGS.UI.NEWBUILDCATEGORIES.PUDDINGCHEMISTRY.";
                AddText(category+"NAME",label);
                AddText(category+"TOOLTIP",SlimeText.Pick("建造化学设备。","Build chemical processing equipment."));
                AddText(section+"NAME",label);
                AddText(section+"BUILDMENUTITLE",label);
                PlanScreen.IconNameMap[Chemicals]=ChemistryIcon;
                plans.Add(new PlanScreen.PlanInfo(Chemicals,false,new List<string>()));
            }
            foreach(var plan in plans)
            {
                plan.buildingAndSubcategoryData.RemoveAll(row=>row.Key==id);
                // GeneratedBuildings re-adds entries that exist only in the legacy list.
#pragma warning disable CS0618
                plan.data?.RemoveAll(item=>item==id);
#pragma warning restore CS0618
            }
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id]=Chemistry;
            ModUtil.AddBuildingToPlanScreen(Chemicals,id,Chemistry);
            Registered.Add(id);

            void AddText(string key,string text)
            {
                if(!Strings.TryGet(key,out _)) Strings.Add(key,text);
            }
        }

        static string PrepareIcon(string icon)
        {
            var sprite=StationIcons.Get(icon);
            if(sprite==null) return null;
            if(!Assets.Sprites.ContainsKey(sprite.name+"_disabled"))
                Assets.Sprites[sprite.name+"_disabled"]=sprite;
            return sprite.name;
        }

        private static void Prefix(KIconToggleMenu __instance,List<ToggleInfo> __0)
        {
            if(!(__instance is PlanScreen screen) || __0==null) return;
            if(Registered.Count!=0) PrepareIcon(ChemistryIcon);
            var entries=AccessTools.Field(typeof(PlanScreen),"toggleEntries")?.GetValue(screen) as IList;
            if(entries==null || entries.Count!=__0.Count || entries.Count==0) return;
            var ctor=AccessTools.Constructor(entries[0].GetType(),
                new[]{typeof(ToggleInfo),typeof(HashedString),typeof(List<BuildingDef>),typeof(bool)});
            if(ctor==null) return;

            var facilities=new List<BuildingDef>();
            Shortcuts.Clear();
            foreach(var plan in TUNING.BUILDINGS.PLANORDER)
            {
                if(!Game.IsCorrectDlcActiveForCurrentSave(plan)) continue;
                foreach(var row in plan.buildingAndSubcategoryData)
                {
                    string id=row.Key;
                    if(!IsFacility(id)) continue;
                    if(id==BionicParts.Ruin || id==FossilLockerConfig.ID || id==LegacyBionicChargerConfig.ID ||
                       Shortcuts.Contains(id)) continue;
                    var def=Assets.GetBuildingDef(id);
                    if(def==null || !def.IsAvailable() || !def.ShouldShowInBuildMenu() ||
                       !Game.IsCorrectDlcActiveForCurrentSave(def)) continue;
                    Shortcuts.Add(id);
                    facilities.Add(def);
                }
            }

            // A distinct native ToggleEntry per category isolates the research
            // lock, inventory state and button selection of each tab.
            AddTab(Slimes,facilities,Icon,SlimeText.Pick("史莱姆","Slimes"),
                SlimeText.Pick("建造史莱姆设施。","Build slime facilities."));
            if(Registered.Count==0)
                AddTab(Chemicals,new List<BuildingDef>(),ChemistryIcon,SlimeText.Pick("化学","Chemistry"),InDevelopment);

            void AddTab(HashedString category,List<BuildingDef> defs,string icon,string label,string tooltip)
            {
                if(defs.Count==0 && category!=Chemicals) return;
                foreach(var info in __0)
                    if(info.userData is HashedString key && key==category) return;
                string name=PrepareIcon(icon);
                if(name==null) return;
                var tab=new ToggleInfo(label,name,category,global::Action.NumActions,tooltip);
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
                   active==Chemicals && Registered.Count==0 && BuildingGroupScreen.SearchIsEmpty)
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
                   !IsShortcutTab(active,___def.PrefabID) || !Shortcuts.Contains(___def.PrefabID)) return;
                __result=___researchComplete || DebugHandler.InstantBuildMode || Game.Instance.SandboxModeActive;
            }
        }
    }
}
