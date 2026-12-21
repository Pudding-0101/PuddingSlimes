using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // The hover label is plain text. The selected princess gets a real UI
    // track so it works even with fonts that lack geometric block glyphs.
    public sealed class PrincessAffinityLine : MonoBehaviour
    {
        private GameObject line;
        private LocText label;
        private ToolTip tip;
        private RectTransform fill;
        private RoyalCall owner;
        internal void Show(MinionVitalsPanel panel,RoyalCall target)
        {
            if(line==null)
            {
                line=Util.KInstantiateUI(panel.LineItemPrefab,panel.Content.gameObject);
                line.name="PuddingPrincessAffinity";
                line.SetActive(true);
                label=line.GetComponentInChildren<LocText>();
                tip=line.GetComponent<ToolTip>();
                tip.refreshWhileHovering=true;
                var icon=line.GetComponentInChildren<Image>();
                icon.sprite=Def.GetUISprite("PuddingRainbowCore").first;
                icon.color=Color.white;
                icon.preserveAspect=true;
                line.GetComponentInChildren<ValueTrendImageToggle>().gameObject.SetActive(false);
                var track=QueenCoreLine.Stripe("AffinityTrack",label.transform,new Color32(92,66,90,52));
                fill=QueenCoreLine.Stripe("AffinityFill",track,new Color32(218,88,133,255));
                foreach(var row in panel.amountsLines)
                    if(row.amount==Db.Get().Amounts.Calories && row.go!=null)
                    {
                        line.transform.SetSiblingIndex(row.go.transform.GetSiblingIndex()+1);
                        break;
                    }
                owner=null;
            }
            if(owner!=target)
            {
                owner=target;
                tip.OnToolTip=target.Hint;
            }
            if(!line.activeSelf) line.SetActive(true);
            string text=target.Meter();
            if(label.text!=text) label.SetContent(text);
            if(fill.anchorMax.x!=target.AffinityFraction) fill.anchorMax=new Vector2(target.AffinityFraction,0f);
        }
        internal void Hide()
        {
            if(!line || !line.activeSelf) return;
            tip.OnToolTip=null;
            owner=null;
            line.SetActive(false);
        }
    }
}
