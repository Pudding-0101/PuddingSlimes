using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class KegPressure
    {
        // Fraction of the CO2 inventory limit, independent of the atmosphere above the keg.
        internal static int Percent(double gas)
            =>Math.Max(0,Math.Min(100,(int)Math.Floor(gas*100/FermentRule.Limit)));
        internal static string Summary=>Pick(
            $"桶压达到 80%（{FermentRule.SlowAt*1000:0} g 二氧化碳）时发酵速度减半，达到 100%（{FermentRule.Limit*1000:0} g）时爆塞，损失 20% 酒液。可在左侧手动泄压。",
            $"Fermentation slows by half at 80% pressure ({FermentRule.SlowAt*1000:0} g CO₂). At 100% ({FermentRule.Limit*1000:0} g), the cork pops and 20% of the wine is lost. Use the left panel to vent.");
        internal static string Guidance=>Summary+"\n"+Pick(
            "桶顶排气格的气体不足 2 kg 时正常排气，达到 2 kg 时排气减半，达到 3 kg、被液体淹没或被固体封住时停止排气。手动泄压需要厨师到场。爆塞后须由厨师重封。",
            "The cell above the keg vents normally below 2 kg of gas, at half speed from 2 kg and stops at 3 kg or when blocked by liquid or solid. A cook handles manual venting and reseals a blown cork.");
        internal static string ResolveTooltip(string text,object data)=>text;
    }

    // Shares the native Config tab with the charge slider and recipe queue.
    public sealed class KegControlScreen:SideScreenContent
    {
        WineKeg keg;
        Button bottle,pipe,vent;
        TextMeshProUGUI pressure,caption;
        RectTransform fill;
        Image bar;
        TMP_FontAsset font;
        float next;
        Button selected;
        static readonly Color Ink=new Color32(54,53,66,255);
        static readonly Color Active=new Color32(136,60,95,255);
        static readonly Color Paper=new Color32(230,230,237,255);

        public override string GetTitle()=>Pick("出酒与桶压","Wine and Pressure");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<WineKeg>()!=null;
        public override void ClearTarget()=>keg=null;
        public override void SetTarget(GameObject go)
        {
            keg=go==null?null:go.GetComponent<WineKeg>();
            if(keg==null)return;
            if(vent==null)Build();
            Refresh();
        }
        void Update()
        {
            if(keg!=null && Time.unscaledTime>=next)Refresh();
        }
        void Choose(bool usePipe)
        {
            if(!isActiveAndEnabled || keg==null)return;
            keg.SetPipeMode(usePipe);
            Refresh();
        }
        void Release()
        {
            if(!isActiveAndEnabled || keg==null)return;
            keg.RequestVent();
            Refresh();
        }
        static void Select(Button button,bool selected)
        {
            // Both options remain visible. A second click on the current choice is a no-op.
            button.targetGraphic.color=selected?Active:Paper;
            button.GetComponentInChildren<TextMeshProUGUI>(true).color=selected?Color.white:Ink;
        }
        void Refresh()
        {
            next=Time.unscaledTime+.2f;
            var choice=keg.PipeMode?pipe:bottle;
            if(selected!=choice){
                Select(bottle,!keg.PipeMode);
                Select(pipe,keg.PipeMode);
                selected=choice;
            }
            double gas=keg.StoredGas;
            int percent=KegPressure.Percent(gas);
            string grams=gas>0 && gas<.0001?"<0.1":(Math.Floor(gas*10000)/10).ToString("0.#");
            pressure.text=Pick("桶压 ","Pressure ")+percent+"%  ·  "+$"{grams}/{FermentRule.Limit*1000:0} g";
            fill.anchorMax=new Vector2((float)(gas/FermentRule.Limit),1);
            bar.color=gas>=FermentRule.SlowAt?new Color32(199,65,59,255):new Color32(44,146,139,255);
            vent.interactable=keg.CanVent;
            vent.targetGraphic.color=vent.interactable?Active:new Color32(113,112,126,255);
            caption.text=keg.Popped?Pick("等待重封","Reseal needed"):
                keg.VentRequested?Pick("等待泄压","Vent requested"):Pick("手动泄压","Release pressure");
        }
        void Build()
        {
            var layout=gameObject.AddOrGet<LayoutElement>();
            layout.flexibleWidth=1;
            layout.minHeight=layout.preferredHeight=78;
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            Text(Box("Output",0,.33f,5,3,31),Pick("出酒方式","Output"),Ink);
            bottle=ActionButton("Bottles",.33f,.66f,3,31,Pick("瓶装","Bottles"),()=>Choose(false),
                Pick("每瓶 2 kg，余量单独装瓶。切换时只装瓶尚未排出的酒。","Fill 2 kg bottles and one partial bottle. Switching packages only the wine left in the keg."));
            pipe=ActionButton("Pipe",.66f,1,3,31,Pick("管道","Pipe"),()=>Choose(true),
                Pick("右下绿口排酒。未接管或管道堵塞时，酒液留在桶中。","Use the lower right outlet. A missing or blocked pipe leaves the remaining wine in the keg."));
            var meter=Box("Pressure",0,.59f,7,37,37);
            meter.AddComponent<Image>().color=Color.clear;
            Tip(meter,KegPressure.Guidance);
            pressure=Text(Box("Value",0,1,0,0,25,meter.transform),"",Ink);
            var track=Box("Track",0,1,0,27,7,meter.transform);
            track.AddComponent<Image>().color=new Color32(193,193,205,255);
            bar=Box("Gas",0,1,0,0,7,track.transform).AddComponent<Image>();
            fill=bar.rectTransform;
            var mark=Box("SlowAt",.8f,.8f,-1,-1,9,track.transform).AddComponent<Image>();
            mark.color=Ink;
            vent=ActionButton("Vent",.59f,1,39,34,"",Release,KegPressure.Guidance);
            caption=vent.GetComponentInChildren<TextMeshProUGUI>(true);
            caption.color=Color.white;
            vent.targetGraphic.color=Active;
            var colors=vent.colors;
            colors.disabledColor=Color.white;
            vent.colors=colors;
        }
        GameObject Box(string name,float left,float right,int inset,int top,int height,Transform parent=null)
        {
            var obj=new GameObject(name,typeof(RectTransform)){layer=gameObject.layer};
            var rect=(RectTransform)obj.transform;
            rect.SetParent(parent==null?transform:parent,false);
            rect.anchorMin=new Vector2(left,1);rect.anchorMax=new Vector2(right,1);
            rect.offsetMin=new Vector2(inset,-top-height);rect.offsetMax=new Vector2(-inset,-top);
            return obj;
        }
        TextMeshProUGUI Text(GameObject obj,string s,Color color)
        {
            var label=obj.AddComponent<TextMeshProUGUI>();
            if(font!=null)label.font=font;
            label.raycastTarget=false;label.text=s;label.color=color;
            label.alignment=TextAlignmentOptions.Center;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.enableAutoSizing=true;label.fontSizeMin=9;label.fontSizeMax=14;
            return label;
        }
        static void Tip(GameObject obj,string text)
        {
            var tip=obj.AddComponent<ToolTip>();
            tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
            tip.WrapWidth=275;tip.OnToolTip=()=>text;
        }
        Button ActionButton(string name,float left,float right,int top,int height,string label,
            UnityEngine.Events.UnityAction action,string hint)
        {
            var obj=Box(name,left,right,4,top,height);
            var image=obj.AddComponent<Image>();
            var button=obj.AddComponent<Button>();
            button.targetGraphic=image;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(action);
            Text(Box("Caption",0,1,3,0,height,obj.transform),label,Ink);
            Tip(obj,hint);
            return button;
        }
    }
}
