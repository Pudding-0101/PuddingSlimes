using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed class AlgaeScreen:SideScreenContent
    {
        AlgaeReactor machine;
        TMP_FontAsset font;
        Button photo,nitrogen;
        TextMeshProUGUI state,light,gas,mud,feed,carbon,watts;
        float next;
        static readonly Color Ink=new Color32(54,53,66,255), Paper=new Color32(231,232,238,255),
            Active=new Color32(136,60,95,255);
        public override string GetTitle()=>Pick("藻类培养","Algal culture");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<AlgaeReactor>()!=null;
        public override void ClearTarget()=>machine=null;
        public override void SetTarget(GameObject go){
            machine=go==null?null:go.GetComponent<AlgaeReactor>();
            if(machine==null)return;
            if(photo==null)Build();
            Refresh();
        }
        void Update(){if(machine!=null && Time.unscaledTime>=next)Refresh();}
        void Build(){
            var layout=gameObject.AddOrGet<LayoutElement>();
            layout.flexibleWidth=1;layout.minHeight=layout.preferredHeight=230;
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            photo=Option("Photo",0,.5f,5,Pick("光合作用","Photosynthesis"),()=>machine.Nitrogen=false,()=>AlgaeReactorConfig.Notes);
            nitrogen=Option("Nitrogen",.5f,1,5,Pick("生物脱氮","Denitrification"),()=>machine.Nitrogen=true,()=>AlgaeReactorConfig.Notes);
            state=Label(Box("State",0,1,5,39,26),"",TextAlignmentOptions.Center);
            string Tip()=>AlgaeReactorConfig.Notes;
            light=Row("Light",66,Pick("光照 / 速率","Light / Speed"),Tip);
            feed=Row("Feed",92,Pick("藻类 / 凝胶","Algae / Gel"),Tip);
            carbon=Row("Carbon",118,Pick("二氧化碳","Carbon Dioxide"),Tip);
            gas=Row("Gas",144,Pick("产气","Gas output"),Tip);
            mud=Row("Mud",170,Pick("凝胶底泥","Gel Sediment"),Tip);
            watts=Row("Power",196,Pick("工作功率","Active power"),Tip);
        }
        void Refresh(){
            next=Time.unscaledTime+.25f;
            var r=machine.Rate;
            float factor=machine.Output>0?1000:0;
            Select(photo,!machine.Nitrogen);Select(nitrogen,machine.Nitrogen);
            state.text=machine.State??Pick("培养中","Culturing");
            light.text=machine.Light.ToString("0")+" lux / "+(r.Speed*100).ToString("0.#")+"%";
            feed.text=(r.Algae*factor).ToString("0.#")+" / "+(r.Foam*factor).ToString("0.#")+" g/s";
            carbon.text=machine.Nitrogen?"—":(r.Carbon*factor).ToString("0.#")+" g/s";
            gas.text=(machine.Nitrogen?Pick("氮气","Nitrogen"):Pick("氧气","Oxygen"))+" "+(machine.Output*1000).ToString("0.#")+" g/s";
            mud.text=(r.Mud*factor).ToString("0.#")+" g/s";
            watts.text=factor>0?"600 W":"0 W";
        }
        void Choose(System.Action apply)
        {
            if(!isActiveAndEnabled || machine==null)return;
            apply();
            Refresh();
        }
        static void Select(Button item,bool on)
        {
            Color color=on?Active:Paper;
            if(item.targetGraphic.color==color)return;
            item.targetGraphic.color=color;
            item.GetComponentInChildren<TextMeshProUGUI>(true).color=on?Color.white:Ink;
        }
        GameObject Box(string id,float a,float b,int inset,int y,int h,Transform parent=null)
        {
            var go=new GameObject(id,typeof(RectTransform)){layer=gameObject.layer};
            var rect=(RectTransform)go.transform;rect.SetParent(parent==null?transform:parent,false);
            rect.anchorMin=new Vector2(a,1);rect.anchorMax=new Vector2(b,1);
            rect.offsetMin=new Vector2(inset,-y-h);rect.offsetMax=new Vector2(-inset,-y);return go;
        }
        TextMeshProUGUI Label(GameObject go,string text,TextAlignmentOptions align)
        {
            var label=go.AddComponent<TextMeshProUGUI>();if(font!=null)label.font=font;
            label.text=text;label.color=Ink;label.raycastTarget=false;label.alignment=align;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.enableAutoSizing=true;label.fontSizeMin=9;label.fontSizeMax=14;return label;
        }
        void Hint(GameObject go,Func<string> text)
        {
            var t=go.AddComponent<ToolTip>();t.WrapWidth=275;
            t.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
            t.OnToolTip=()=>machine==null?"":text();
        }
        TextMeshProUGUI Row(string id,int y,string text,Func<string> hint)
        {
            var go=Box(id,0,1,0,y,26);go.AddComponent<Image>().color=Color.clear;Hint(go,hint);
            Label(Box("Label",0,.40f,7,0,26,go.transform),text,TextAlignmentOptions.Left);
            return Label(Box("Reading",.40f,1,7,0,26,go.transform),"",TextAlignmentOptions.Right);
        }
        Button Option(string id,float left,float right,int top,string label,System.Action apply,Func<string> hint)
        {
            var go=Box(id,left,right,3,top,30);
            var image=go.AddComponent<Image>();var b=go.AddComponent<Button>();b.targetGraphic=image;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>Choose(apply));
            Label(Box("Caption",0,1,3,0,30,go.transform),label,TextAlignmentOptions.Center);
            Hint(go,hint);return b;
        }
    }
}
