using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // The game's status entry owns the bar; it is discarded when selection changes.
    [HarmonyPatch(typeof(SimpleInfoScreen.StatusItemEntry),nameof(SimpleInfoScreen.StatusItemEntry.Refresh))]
    internal static class BionicLevelDisplay
    {
        private const string TrackName="PuddingBionicProgressTrack";
        private static StatusItem growth;
        internal static void Register(KSelectable selectable,BionicLeash unit)
        {
            if(growth==null){
                growth=new StatusItem("PuddingBionicProgress",Pick("成长等级","Work level"),
                    Pick("完成工作获得经验。","Earn experience by working."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                growth.resolveStringCallback=(_,obj)=>Label((BionicLeash)obj);
                growth.resolveTooltipCallback=(_,obj)=>Hint((BionicLeash)obj);
            }
            selectable.AddStatusItem(growth,unit);
        }
        static string Label(BionicLeash u)
        {
            if(u==null)return "";
            int rank=u.Level, value=u.LevelPercent;
            return SlimeText.Fmt("等级 {0}　经验 {1}/100","Level {0}   XP {1}/100",rank,value)+"\n<size=7>\u00a0</size>";
        }
        static string Hint(BionicLeash u)
        {
            if(u==null)return "";
            int rank=u.Level,seconds=(int)u.LevelSeconds,cost=u.NextCost;
            return (rank==BionicLeash.MaxLevel?
                Pick("已满级，共获得 10 个自由属性点。","Max level. All 10 attribute points earned."):
                SlimeText.Fmt("本级已工作 {0} / {1} 秒。升级获得 1 个自由属性点。",
                    "Work this level: {0} / {1} s. Gain one attribute point per level.",seconds,cost))+
                SlimeText.Fmt("\n可用属性点 {0}。在仿生技能面板分配。","\nAvailable points: {0}. Allocate them in Bionic Skills.",u.Points)+
                Pick("\n接单赶路、作业、取放货物和负重运输计入经验。空手返站、待机、排队、充电和休眠不计。",
                     "\nJob travel, work, cargo handling and loaded trips count. Empty returns, idling, queuing, charging and sleep do not.");
        }
        static RectTransform Strip(Transform parent,string name,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(LayoutElement),typeof(Image));
            var rt=(RectTransform)go.transform;
            rt.SetParent(parent,false);
            go.GetComponent<LayoutElement>().ignoreLayout=true;
            var image=go.GetComponent<Image>();
            image.raycastTarget=false;
            image.color=color;
            return rt;
        }
        static void Postfix(SimpleInfoScreen.StatusItemEntry __instance,LocText ___text)
        {
            if(growth==null || __instance.item.item!=growth || !(__instance.item.data is BionicLeash unit) ||
                unit==null || ___text==null)return;
            var track=___text.transform.Find(TrackName) as RectTransform;
            RectTransform fill;
            if(track==null){
                track=Strip(___text.transform,TrackName,new Color(.32f,.31f,.41f,.20f));
                track.anchorMin=Vector2.zero;
                track.anchorMax=new Vector2(1f,0f);
                track.offsetMin=new Vector2(0,2);
                track.offsetMax=new Vector2(-4,7);
                fill=Strip(track,"Fill",new Color(.17f,.62f,.55f,1f));
                fill.anchorMin=Vector2.zero;
                fill.offsetMin=fill.offsetMax=Vector2.zero;
            }else fill=(RectTransform)track.GetChild(0);
            float fraction=(float)unit.LevelFraction;
            if(fill.anchorMax.x!=fraction || fill.anchorMax.y!=1f)fill.anchorMax=new Vector2(fraction,1f);
        }
    }
}
