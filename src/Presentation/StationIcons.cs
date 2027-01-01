using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    internal static class StationIcons
    {
        private static readonly string[] Buildings={RoyalLabConfig.ID,"PuddingDish","PuddingAdvancedDish","PuddingNursery",InterstellarPhoneConfig.ID};
        internal static void Register()
        {
            int count=0,total=0;
            bool RegisterOne(string id)
            {
                total++;
                if(Get(id)==null)return false;
                count++;
                return true;
            }
            foreach(var id in Buildings) RegisterOne(id);
            foreach(var id in RoyalKnowledge.Ids) RegisterOne(id);
            RegisterOne(RoyalKnowledge.Point);
            if(RegisterOne(Nightglow.Icon)) Debug.Log("[PuddingSlimes] Nightglow Spice icon ready");
            Debug.Log("[PuddingSlimes] Registered "+count+"/"+total+" station and research icons");
        }

        internal static bool IsStation(string id) => Array.IndexOf(Buildings,id)>=0;

        internal static Sprite Get(string id)
        {
            if(Assets.Sprites==null) return null;
            var icon=Assets.GetSprite(id);
            if(icon!=null) return icon;
            Texture2D texture=null;
            try
            {
                var path=ResourceRecovery.Image("icons",id+".png");
                var bytes=File.ReadAllBytes(path);
                texture=new Texture2D(2,2,TextureFormat.RGBA32,true);
                texture.wrapMode=TextureWrapMode.Clamp;
                if(!ImageConversion.LoadImage(texture,bytes,true)) throw new InvalidDataException("PNG");
                icon=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f));
                icon.name=id;
                Assets.Sprites[id]=icon;
                return icon;
            }
            catch(Exception e)
            {
                if(texture!=null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("[PuddingSlimes] Cannot load "+id+": "+e.Message);
                return null;
            }
        }

        // Reserve space in the title itself. The unlock list and its hover,
        // search, progress and click handlers are owned by the game.
        internal static void Badge(LocText label,string id,float size)
        {
            if(label==null) return;
            var sprite=Get(id);
            if(sprite==null) return;
            const string name="PuddingTechBadge";
            var existing=label.transform.Find(name);
            if(existing!=null)
            {
                existing.GetComponent<Image>().sprite=sprite;
                return;
            }
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.layer=label.gameObject.layer;
            var rect=(RectTransform)go.transform;
            rect.SetParent(label.transform,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,.5f);
            var margin=label.margin;
            rect.anchoredPosition=new Vector2(Mathf.Max(0,margin.x),0);
            rect.sizeDelta=new Vector2(size,size);
            margin.x=rect.anchoredPosition.x+size+4;
            label.margin=margin;
            var image=go.GetComponent<Image>();
            image.raycastTarget=false;
            image.preserveAspect=true;
            image.sprite=sprite;
        }
    }

    // Native building buttons divide their icon size by 4 (3.25 on gamepad).
    // The station PNGs are 400 px square; comparable vanilla KAnim UI symbols
    // are roughly 240 units. Only adjust these buttons, never the shared sprites.
    internal static class StationButtonSize
    {
        internal static float Fit(float width,float height)
        {
            float longest=Math.Max(width,height);
            return longest>240f ? 240f/longest : 1f;
        }

        static void SizeForMenu(Graphic graphic)
        {
            graphic.SetNativeSize();
            if(!(graphic is Image image) || image.sprite==null || !StationIcons.IsStation(image.sprite.name)) return;
            var rect=image.rectTransform;
            var size=rect.sizeDelta;
            rect.sizeDelta=size*Fit(size.x,size.y);
        }

        internal static IEnumerable<CodeInstruction> Apply(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(Graphic),nameof(Graphic.SetNativeSize));
            var menu=AccessTools.Method(typeof(StationButtonSize),nameof(SizeForMenu));
            foreach(var op in instructions)
            {
                if(op.Calls(native))
                {
                    op.opcode=OpCodes.Call;
                    op.operand=menu;
                }
                yield return op;
            }
        }
    }

    [HarmonyPatch(typeof(PlanBuildingToggle),"RefreshBuildingButtonIconAndColors")]
    internal static class StationPlanButton
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>StationButtonSize.Apply(instructions);
    }

    [HarmonyPatch(typeof(BuildMenuBuildingsScreen),"RefreshToggle")]
    internal static class StationBuildButton
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>StationButtonSize.Apply(instructions);
    }

    [HarmonyPatch(typeof(BuildingDef),nameof(BuildingDef.GetUISprite))]
    internal static class StationMenuIcon
    {
        static bool Prefix(BuildingDef __instance,string animName,ref Sprite __result)
        {
            if(animName!="ui" || !StationIcons.IsStation(__instance.PrefabID)) return true;
            var sprite=StationIcons.Get(__instance.PrefabID);
            if(sprite==null) return true;
            __result=sprite;
            return false;
        }
    }

    [HarmonyPatch(typeof(ResearchEntry),nameof(ResearchEntry.SetTech))]
    internal static class RoyalNodeIcon
    {
        static void Postfix(Tech newTech,LocText ___researchName)
        {
            if(newTech!=null && Array.IndexOf(RoyalKnowledge.Ids,newTech.Id)>=0)
                StationIcons.Badge(___researchName,newTech.Id,26);
        }
    }

    [HarmonyPatch(typeof(ResearchScreenSideBar),"SpawnTechWidget")]
    internal static class RoyalSidebarIcon
    {
        static void Postfix(string techID,ref GameObject __result)
        {
            if(__result==null || Array.IndexOf(RoyalKnowledge.Ids,techID)<0) return;
            var refs=__result.GetComponent<HierarchyReferences>();
            if(refs!=null) StationIcons.Badge(refs.GetReference<LocText>("Label"),techID,21);
        }
    }
}
