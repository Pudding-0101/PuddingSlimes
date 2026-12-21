using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using Tab=DetailsScreen.SidescreenTab;
using TabType=DetailsScreen.SidescreenTabTypes;
using ScreenRef=DetailsScreen.SideScreenRef;

namespace Pudding.Slimes
{
    // DetailsScreen tests the prefab for eligibility, then sets the target on
    // its instance. Keep the stock filter instance independent of the Config
    // one so switching to a normal storage bin never moves or reuses our tree.
    public sealed class BionicStorageTarget : SideScreenContent
    {
        internal static bool IsStation(GameObject target)=>
            target!=null && target.GetComponent<BionicCharger>()!=null && target.GetComponent<TreeFilterable>()!=null;
        public override bool IsValidForTarget(GameObject target)=>IsStation(target);
        public override string GetTitle()=>Pick("主动清扫","Automatic collection");
        public override void SetTarget(GameObject target){}
        public override void ClearTarget(){}
    }

    [HarmonyPatch(typeof(DetailsScreen),"OnPrefabInit")]
    static class BionicStorageTab
    {
        const TabType StorageTab=(TabType)0x505544;
        const string Title="STRINGS.UI.PUDDING.STORAGE.TITLE";
        const string Tooltip="STRINGS.UI.PUDDING.STORAGE.TOOLTIP";
        static void Postfix(DetailsScreen __instance,ref Tab[] ___sidescreenTabs,
            GameObject ___original_tab,GameObject ___original_tab_body,List<ScreenRef> ___sideScreens)
        {
            if(___sidescreenTabs==null || ___sideScreens==null || __instance.GetTabOfType(StorageTab)!=null)return;
            var tree=___sideScreens.Find(s=>s.screenPrefab is TreeFilterableSideScreen);
            if(tree==null){
                Debug.LogWarning("[PuddingSlimes] Storage filter prefab not found");
                return;
            }
            Strings.Add(Title,Pick("储存","Storage"));
            Strings.Add(Tooltip,Pick("勾选物品后，本站绑定的仿生史莱姆会按供应优先级主动收集范围内的地面物品。取消勾选保留库存。",
                "Assigned slimes collect selected loose items in range at their Supply priority. Unchecking an item keeps existing stock."));
            var tab=new Tab{
                type=StorageTab,Title_Key=Title,Tooltip_Key=Tooltip,
                Icon=Assets.GetSprite("action_sweep") ?? __instance.GetTabOfType(TabType.Config).Icon,
                ValidateTargetCallback=(target,_)=>BionicStorageTarget.IsStation(target)
            };
            Array.Resize(ref ___sidescreenTabs,___sidescreenTabs.Length+1);
            ___sidescreenTabs[___sidescreenTabs.Length-1]=tab;
            tab.Initiate(___original_tab,___original_tab_body,t=>__instance.SelectSideScreenTab(t.type));
            tab.SetSelected(false);
            tab.SetVisible(false);
            var gate=new GameObject("PuddingAutoCollect",typeof(RectTransform));
            gate.SetActive(false);
            gate.transform.SetParent(__instance.transform,false);
            var target=gate.AddComponent<BionicStorageTarget>();
            target.ContentContainer=gate;
            var view=Util.KInstantiateUI<SideScreenContent>(tree.screenPrefab.gameObject,tab.bodyInstance);
            view.gameObject.SetActive(false);
            ___sideScreens.Add(new ScreenRef{name=gate.name,tab=StorageTab,screenPrefab=target,
                screenInstance=view,offset=tree.offset});
        }
    }

    // No selection means automatic collection is off. Charging, manual sweeps
    // and unloading can still run, so an empty filter isn't an error.
    [HarmonyPatch(typeof(TreeFilterable),"RefreshStatusItems")]
    static class BionicStorageStatus
    {
        static bool Prefix(TreeFilterable __instance)=>__instance.showUserMenu ||
            __instance.GetComponent<BionicCharger>()==null;
    }
}
