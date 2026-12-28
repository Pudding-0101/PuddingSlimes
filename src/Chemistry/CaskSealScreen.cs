using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Config sorts in descending order: wine picker (10), native fill slider (0), then this row.
    public sealed class CaskSealScreen:SideScreenContent
    {
        internal const int Order=-1;
        WineStore cask;
        Button seal;
        float nextRefresh;
        internal static string Caption()=>Pick("封桶陈化","Seal and Age");
        internal static string Notice()=>Pick("封桶后只能取酒，清空前不能补酒。","Draw only until the cask is empty.");
        public override string GetTitle()=>Caption();
        public override int GetSideScreenSortOrder()=>Order;
        public override bool IsValidForTarget(GameObject go)=>go!=null &&
            go.GetComponent<CaskSealSlider>()!=null && go.GetComponent<WineStore>()!=null;
        public override void ClearTarget()=>cask=null;
        public override void SetTarget(GameObject go)
        {
            cask=IsValidForTarget(go)?go.GetComponent<WineStore>():null;
            if(cask==null)return;
            if(seal==null)Build();
            Refresh();
        }
        void Update()
        {
            if(cask!=null && Time.unscaledTime>=nextRefresh)Refresh();
        }
        void Refresh()
        {
            nextRefresh=Time.unscaledTime+.2f;
            seal.interactable=cask!=null && cask.CanSealNow;
        }
        void Seal()
        {
            if(!isActiveAndEnabled || cask==null)return;
            cask.SealNow();
            Refresh();
        }
        string Tooltip()
        {
            if(cask==null)return "";
            if(cask.Reserve)return Pick("珍品窖藏已熟成，清空后可开始下一批。","Cellar Reserve is ready. Empty the cask to start another batch.");
            if(cask.Locked)return Pick("本批已封桶。提前取出的是普通酒，剩余的酒继续陈化。","Already sealed. Early draws are regular wine. The rest keeps aging.");
            if(!cask.CanSealNow)return Pick("先装入普通酒，再封桶陈化。","Add regular wine before sealing.");
            string kg=cask.Kg.ToString("0.###");
            return SlimeText.Fmt("立即封存桶内的 {0} kg 酒，停止配送。提前取出的是普通酒，余酒陈化满 50 周期后成为珍品窖藏。",
                       "Seal {0} kg now and stop deliveries. Early draws are regular wine. The remainder becomes Cellar Reserve after 50 cycles.",kg);
        }
        void Build()
        {
            var size=gameObject.AddOrGet<LayoutElement>();
            size.flexibleWidth=1;
            size.minHeight=size.preferredHeight=62;
            var row=Box(transform,"Seal",8,3,32);
            var bg=row.AddComponent<Image>();
            seal=row.AddComponent<Button>();
            seal.targetGraphic=bg;
            seal.navigation=new Navigation{mode=Navigation.Mode.None};
            var colors=seal.colors;
            colors.normalColor=new Color32(136,60,95,255);
            colors.highlightedColor=new Color32(161,69,115,255);
            colors.pressedColor=new Color32(96,43,74,255);
            colors.selectedColor=colors.normalColor;
            colors.disabledColor=new Color32(125,124,137,255);
            seal.colors=colors;
            seal.onClick.AddListener(Seal);
            var tip=row.AddComponent<ToolTip>();
            tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
            tip.WrapWidth=265;
            tip.OnToolTip=Tooltip;
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            void Label(GameObject go,string text,int fontSize,Color color)
            {
                var label=go.AddComponent<TextMeshProUGUI>();
                if(sample!=null)label.font=sample.font;
                label.raycastTarget=false;
                label.text=text;
                label.color=color;
                label.alignment=TextAlignmentOptions.Center;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.enableAutoSizing=true;
                label.fontSizeMin=10;
                label.fontSizeMax=fontSize;
            }
            Label(Box(row.transform,"Caption",4,0,32),Caption(),15,Color.white);
            Label(Box(transform,"Notice",5,37,20),Notice(),12,new Color32(105,105,117,255));
        }
        GameObject Box(Transform parent,string name,int inset,int top,int height)
        {
            var obj=new GameObject(name,typeof(RectTransform));
            obj.layer=gameObject.layer;
            var rect=(RectTransform)obj.transform;
            rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(0,1);
            rect.anchorMax=new Vector2(1,1);
            rect.offsetMin=new Vector2(inset,-top-height);
            rect.offsetMax=new Vector2(-inset,-top);
            return obj;
        }
    }
}
