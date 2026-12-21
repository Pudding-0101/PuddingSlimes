using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // The production clock is serialized by QueenCare. It isn't fertility or
    // scale growth, so display a separate native vitals line without adding
    // a second Amount that could drift away from the actual drop timer.
    [HarmonyPatch(typeof(MinionVitalsPanel),nameof(MinionVitalsPanel.Refresh))]
    internal static class QueenCoreDisplay
    {
        private static void Postfix(MinionVitalsPanel __instance,GameObject selectedEntity)
        {
            var queen=selectedEntity!=null ? selectedEntity.GetComponent<QueenCare>() : null;
            var princess=selectedEntity!=null ? selectedEntity.GetComponent<RoyalCall>() : null;
            var trust=__instance.GetComponent<PrincessAffinityLine>();
            if(princess!=null && princess.ShowAffinity)
            {
                if(trust==null) trust=__instance.gameObject.AddComponent<PrincessAffinityLine>();
                trust.Show(__instance,princess);
            }
            else if(trust!=null) trust.Hide();
            var row=__instance.GetComponent<QueenCoreLine>();
            if(queen==null || !queen.Ready)
            {
                if(row!=null) row.Hide();
                return;
            }
            if(row==null) row=__instance.gameObject.AddComponent<QueenCoreLine>();
            row.Show(__instance,queen);
        }
    }

    public sealed class QueenCoreLine : MonoBehaviour
    {
        private GameObject line;
        private LocText label;
        private ToolTip tip;
        private QueenCare owner;
        private RectTransform fill;

        internal static RectTransform Stripe(string name,Transform parent,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.layer=parent.gameObject.layer;
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.anchorMin=rect.pivot=Vector2.zero;
            rect.anchorMax=new Vector2(1f,0f);
            rect.anchoredPosition=Vector2.zero;
            rect.sizeDelta=new Vector2(0f,2f);
            var image=go.GetComponent<Image>();
            image.raycastTarget=false;
            image.color=color;
            return rect;
        }

        internal void Show(MinionVitalsPanel panel,QueenCare queen)
        {
            if(line==null)
            {
                line=Util.KInstantiateUI(panel.LineItemPrefab,panel.Content.gameObject);
                line.name="PuddingQueenCoreProgress";
                line.SetActive(true);
                label=line.GetComponentInChildren<LocText>();
                tip=line.GetComponent<ToolTip>();
                tip.refreshWhileHovering=true;
                var icon=line.GetComponentInChildren<Image>();
                icon.sprite=Def.GetUISprite("PuddingRainbowCore").first;
                icon.color=Color.white;
                icon.preserveAspect=true;
                line.GetComponentInChildren<ValueTrendImageToggle>().gameObject.SetActive(false);
                var track=Stripe("CoreTrack",label.transform,new Color32(92,66,90,45));
                fill=Stripe("CoreFill",track,new Color32(181,79,132,255));
                foreach(var row in panel.amountsLines)
                    if(row.amount==Db.Get().Amounts.Calories && row.go!=null) {
                        line.transform.SetSiblingIndex(row.go.transform.GetSiblingIndex()+1);
                        break;
                    }
                owner=null;
            }
            if(owner!=queen)
            {
                owner=queen;
                tip.OnToolTip=queen.CoreTooltip;
            }
            string text=queen.ProgressLine;
            if(fill.anchorMax.x!=queen.CoreFraction) fill.anchorMax=new Vector2(queen.CoreFraction,0f);
            if(label.text!=text) label.SetContent(text);
            if(!line.activeSelf) line.SetActive(true);
        }
        internal void Hide()
        {
            if(line==null || !line.activeSelf) return;
            tip.OnToolTip=null;
            owner=null;
            line.SetActive(false);
        }
    }
}
