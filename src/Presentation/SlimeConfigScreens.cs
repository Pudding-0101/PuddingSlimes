using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(DetailsScreen),"OnPrefabInit")]
    internal static class RegisterSlimeConfigScreens
    {
        static void Postfix(DetailsScreen __instance,List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            if(___sideScreens==null)return;
            Register<BionicSkillScreen>(__instance,___sideScreens,"PuddingBionicSkills");
            Register<BionicPostScreen>(__instance,___sideScreens,"PuddingBionicRoster");
            Register<Chemistry.AlgaeScreen>(__instance,___sideScreens,"PuddingAlgaeControls");
            Register<Chemistry.ReactorScreen>(__instance,___sideScreens,"PuddingReactorControls");
            Register<Chemistry.LiquidControlScreen>(__instance,___sideScreens,"PuddingLiquidControl");
            Register<Chemistry.WineSelectionScreen>(__instance,___sideScreens,"PuddingWineSelection");
            Register<Chemistry.KegControlScreen>(__instance,___sideScreens,"PuddingKegControls");
            Register<Chemistry.CaskSealScreen>(__instance,___sideScreens,"PuddingCaskSeal");
            Register<TradeScreen>(__instance,___sideScreens,"PuddingTrade");
        }
        static void Register<T>(DetailsScreen details,List<DetailsScreen.SideScreenRef> screens,string id) where T:SideScreenContent
        {
            if(screens.Exists(r=>r.screenPrefab is T))return;
            var root=new GameObject(id,typeof(RectTransform));
            root.SetActive(false);root.layer=details.gameObject.layer;
            root.transform.SetParent(details.transform,false);
            var screen=root.AddComponent<T>();
            screen.ContentContainer=root;
            screens.Add(new DetailsScreen.SideScreenRef {
                name=root.name,tab=DetailsScreen.SidescreenTabTypes.Config,screenPrefab=screen
            });
        }
    }
}
