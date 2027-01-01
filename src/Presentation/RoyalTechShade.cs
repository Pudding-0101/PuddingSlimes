using System;
using System.Collections.Generic;
using Database;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // Each card owns its snapshot. Never change the sprite, shared material or click target.
    public sealed class RoyalTechShade : MonoBehaviour
    {
        struct Original
        {
            internal Image image;
            internal Material material;
            internal Color color;
            internal bool dim;
        }
        readonly List<Original> originals=new List<Original>();

        internal static bool Locked(string id,bool received) =>
            !received && Array.IndexOf(RoyalKnowledge.Ids,id)>=0;

        static bool Received => SaveGame.Instance && SaveGame.Instance.GetComponent<RoyalReunion>()?.Met==true;

        internal static void Apply(ResearchEntry entry,Tech tech)
        {
            if(!entry || tech==null || Array.IndexOf(RoyalKnowledge.Ids,tech.Id)<0)return;
            var shade=entry.GetComponent<RoyalTechShade>();
            if(!Locked(tech.Id,Received)){
                if(shade)shade.Restore();
                return;
            }
            if(!shade)shade=entry.gameObject.AddComponent<RoyalTechShade>();
            shade.Paint(entry);
        }

        void Paint(ResearchEntry entry)
        {
            if(originals.Count==0){
                var panel=AccessTools.Field(typeof(ResearchEntry),"iconPanel").GetValue(entry) as GameObject;
                var border=AccessTools.Field(typeof(ResearchEntry),"borderHighlight").GetValue(entry) as Image;
                foreach(var image in entry.GetComponentsInChildren<Image>(true)){
                    bool dim=image==border || image.name=="PuddingTechBadge" || image.name=="Icon" ||
                        (panel && image.transform.IsChildOf(panel.transform));
                    originals.Add(new Original{image=image,material=image.material,color=image.color,dim=dim});
                }
            }
            var gray=PlanScreen.Instance ? PlanScreen.Instance.desaturatedUIMaterial : null;
            foreach(var original in originals){
                var image=original.image;
                if(!image)continue;
                if(gray && image.material!=gray)image.material=gray;
                if(original.dim){
                    var c=original.color;
                    image.color=new Color(c.r*.52f,c.g*.52f,c.b*.52f,c.a);
                }
            }
        }

        void Restore()
        {
            foreach(var original in originals){
                if(!original.image)continue;
                original.image.material=original.material;
                if(original.dim)original.image.color=original.color;
            }
            originals.Clear();
        }

        internal static void Refresh(Dictionary<Tech,ResearchEntry> entries)
        {
            if(entries==null || Research.Instance==null)return;
            foreach(string id in RoyalKnowledge.Ids){
                var tech=Db.Get().Techs.TryGet(id);
                if(tech!=null && entries.TryGetValue(tech,out var entry))Apply(entry,tech);
            }
        }
    }

    [HarmonyPatch(typeof(ResearchEntry),nameof(ResearchEntry.SetTech))]
    internal static class RoyalCardShade
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(ResearchEntry __instance,Tech newTech) =>
            RoyalTechShade.Apply(__instance,newTech);
    }

    // The game reapplies its standard icon material on queue changes.
    [HarmonyPatch(typeof(ResearchEntry),nameof(ResearchEntry.QueueStateChanged))]
    internal static class RoyalQueueShade
    {
        static void Postfix(ResearchEntry __instance,Tech ___targetTech) =>
            RoyalTechShade.Apply(__instance,___targetTech);
    }

    [HarmonyPatch(typeof(ResearchScreen),"OnShow")]
    internal static class RoyalScreenShade
    {
        static void Postfix(bool __0,Dictionary<Tech,ResearchEntry> ___entryMap)
        {
            if(__0)RoyalTechShade.Refresh(___entryMap);
        }
    }

    [HarmonyPatch(typeof(ResearchScreen),"OnResearchComplete")]
    internal static class RoyalGiftShade
    {
        static void Postfix(object __0,Dictionary<Tech,ResearchEntry> ___entryMap)
        {
            if(__0 is Tech tech && tech.Id==RoyalKnowledge.Root)RoyalTechShade.Refresh(___entryMap);
        }
    }
}
