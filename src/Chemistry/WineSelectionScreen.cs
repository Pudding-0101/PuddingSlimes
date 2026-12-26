using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed class WineSelectionScreen:SideScreenContent
    {
        const int Pitch=35;
        static readonly Color Ink=new Color32(54,53,66,255);
        static readonly Color Accent=new Color32(136,60,95,255);
        static readonly Color Paper=new Color32(231,231,237,255);
        static readonly Color Muted=new Color32(103,103,116,255);
        sealed class Option
        {
            internal Button button;
            internal TextMeshProUGUI label;
        }
        readonly Option[] options=new Option[2*WineSet.All.Length];
        readonly RectTransform[] columns=new RectTransform[2];
        TMP_FontAsset font;
        TextMeshProUGUI hint;
        WineStore store;
        int shown;
        WineChange state;
        bool accepting;
        float nextRefresh;

        public override string GetTitle()=>Pick("选择酒种","Choose Wine");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<WineStore>()!=null;
        public override void ClearTarget()=>store=null;
        public override void SetTarget(GameObject go)
        {
            store=go==null?null:go.GetComponent<WineStore>();
            if(store==null)return;
            if(hint==null)Build();
            columns[1].gameObject.SetActive(!store.IsCask);
            columns[0].anchorMax=new Vector2(store.IsCask?1f:.5f,1f);
            columns[0].offsetMax=new Vector2(store.IsCask?-5:-2,0);
            Draw();
        }
        void Update()
        {
            if(store==null || Time.unscaledTime<nextRefresh)return;
            nextRefresh=Time.unscaledTime+.2f;
            if(shown!=store.Selection || accepting!=store.Accepting || state!=store.ChangeState)Draw();
        }
        void Choose(int index)
        {
            if(!isActiveAndEnabled || store==null)return;
            // Recheck the live inventory even if a delivery arrived since the last draw.
            store.ChooseWine(index);
            if(store!=null)Draw();
        }
        internal static string Hint(WineChange status,bool reserve,bool delivering)
        {
            switch(status){
                case WineChange.Serving:return Pick("有人正在饮酒，暂时无法换酒。","Wait for guests to finish drinking.");
                case WineChange.Sealed:return reserve?
                    Pick("已熟成。取完珍品窖藏后可换酒。","Mature. Empty the reserve to change wine."):
                    Pick("已封桶。取完本批酒后可换酒。","Sealed. Empty the cask to change wine.");
                case WineChange.Stored:return Pick("取完余酒后可更换酒种。","Empty the remaining wine to change selection.");
                default:return delivering?Pick("已允许配送。换酒会暂停配送。","Changing wine will pause deliveries."):
                    Pick("选好酒种后，点击「允许配送」。","Select a wine, then click Allow deliveries.");
            }
        }
        void Draw()
        {
            shown=store.Selection;
            state=store.ChangeState;
            accepting=store.Accepting;
            // The single cask column shows the original input even after aging.
            int input=store.IsCask?shown%WineSet.All.Length:shown;
            for(int i=0;i<options.Length;i++){
                var opt=options[i];
                bool selected=i==input;
                opt.button.interactable=WineStore.CanChoose(store.IsCask,state,shown,i);
                opt.button.image.color=selected?Accent:Paper;
                opt.label.color=selected?Color.white:state==WineChange.Ready?Ink:Muted;
            }
            hint.text=Hint(state,store.Reserve,accepting);
        }
        void Build()
        {
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            int bottom=26+Pitch*WineSet.All.Length;
            var sizing=gameObject.AddOrGet<LayoutElement>();
            sizing.flexibleWidth=1;
            sizing.minHeight=sizing.preferredHeight=bottom+28;
            for(int col=0;col<2;col++){
                bool reserve=col==1;
                var column=columns[col]=Box(transform,reserve?"Reserve":"Standard",reserve?2:5,reserve?-5:-2,0,bottom);
                column.anchorMin=new Vector2(col*.5f,1);
                column.anchorMax=new Vector2((col+1)*.5f,1);
                column.offsetMin=new Vector2(reserve?2:5,-bottom);
                column.offsetMax=new Vector2(reserve?-5:-2,0);
                var header=Label(column,reserve?Pick("珍品窖藏","Cellar Reserve"):Pick("普通酒","Standard"),0,0,24,13);
                header.alignment=TextAlignmentOptions.Center;
                header.color=Ink;
                for(int i=0;i<WineSet.All.Length;i++){
                    var style=WineSet.All[i];
                    int index=col*WineSet.All.Length+i;
                    var r=Box(column,style.Element(reserve),0,0,26+i*Pitch,Pitch-3);
                    var bg=r.gameObject.AddComponent<Image>();
                    var button=r.gameObject.AddComponent<Button>();
                    button.targetGraphic=bg;
                    button.navigation=new Navigation{mode=Navigation.Mode.None};
                    var colors=button.colors;
                    colors.disabledColor=Color.white;
                    colors.highlightedColor=new Color32(223,242,249,255);
                    button.colors=colors;
                    button.onClick.AddListener(()=>Choose(index));
                    var prefab=Assets.TryGetPrefab(style.Element(reserve));
                    if(prefab!=null){
                        var sprite=Def.GetUISprite(prefab);
                        var icon=Box(r,"Bottle",4,30,3,26,true).gameObject.AddComponent<Image>();
                        icon.preserveAspect=true;
                        icon.sprite=sprite.first;
                        icon.color=sprite.second;
                        icon.enabled=icon.sprite!=null;
                        icon.raycastTarget=false;
                    }
                    var tip=r.gameObject.AddComponent<ToolTip>();
                    tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
                    tip.WrapWidth=265;
                    tip.OnToolTip=()=>Pick(style.ZhTitle(reserve),style.Title(reserve))+"\n"+Pick(style.Flavor,style.FlavorEn);
                    options[index]=new Option{button=button,label=Label(r,Pick(style.Name,style.En),33,0,Pitch-3,14)};
                }
            }
            hint=Label(transform,"",8,bottom,24,13);
            hint.color=Ink;
        }
        RectTransform Box(Transform parent,string id,int left,int right,int top,int height,bool fixedWidth=false)
        {
            var go=new GameObject(id,typeof(RectTransform));
            go.layer=gameObject.layer;
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.anchorMin=new Vector2(0,1);
            rect.anchorMax=new Vector2(fixedWidth?0:1,1);
            rect.offsetMin=new Vector2(left,-top-height);
            rect.offsetMax=new Vector2(right,-top);
            return rect;
        }
        TextMeshProUGUI Label(Transform parent,string text,int left,int top,int height,int size)
        {
            var label=Box(parent,"Label",left,-4,top,height).gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null)label.font=font;
            label.text=text;
            label.raycastTarget=false;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing=true;
            label.fontSizeMin=10;
            label.fontSizeMax=size;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.overflowMode=TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
