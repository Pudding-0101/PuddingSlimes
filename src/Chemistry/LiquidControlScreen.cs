using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal enum LiquidDevice { Bed, Extractor, Settler, NutrientStill, EssenceStill, Mixer }

    internal static class LiquidControlLabels
    {
        internal static string Caption(LiquidDevice device,LiquidOutlet outlet,int slot)
        {
            bool essence=device==LiquidDevice.EssenceStill;
            switch(outlet){
                case LiquidOutlet.None:
                    if(device==LiquidDevice.Settler)return Pick("稀释凝胶液","Diluted gel");
                    if(device==LiquidDevice.Extractor)
                        return slot==EssenceRecipe.Solvent?Pick("萃取剂","Solvent"):Pick("核心溶液","Core solution");
                    if(device==LiquidDevice.Bed)return Pick("浓缩营养液","Concentrate");
                    return essence?Pick("精华萃取液","Essence extract"):Pick("初级营养液","Basic nutrient");
                case LiquidOutlet.Concentrate:
                    return essence?Pick("精华原浆","Essence slurry"):Pick("浓缩营养液","Concentrate");
                case LiquidOutlet.Condensate:
                    return essence?Pick("回收溶剂","Recovered solvent"):Pick("清水","Water");
                case LiquidOutlet.Nutrient:return Pick("初级营养液","Basic nutrient");
                case LiquidOutlet.Mixture:return Pick("调配液","Mixed liquid");
                default:return LiquidOutletHover.Product(outlet,null,false);
            }
        }
    }

    // One native Config screen, reused as the player changes selection. The
    // saved route mask and the settling controller remain the sole authorities.
    public sealed partial class LiquidControlScreen:SideScreenContent
    {
        sealed class Row
        {
            internal RectTransform root;
            internal ChemLine line;
            internal TextMeshProUGUI badge,label,bottleText,pipeText,locked;
            internal Image bottle,pipe;
        }
        readonly List<Row> rows=new List<Row>();
        ChemPorts ports;
        WetSeparation separator;
        LiquidDevice device;
        LayoutElement layout;
        TMP_FontAsset font;
        RectTransform floc,solventBar;
        readonly Image[] solventButtons=new Image[5];
        readonly TextMeshProUGUI[] solventLabels=new TextMeshProUGUI[5];
        int shownBase,shownLife;
        float shownFloc;
        bool shownFlocWait;
        bool shownBaseEditable;
        Image mark;
        TextMeshProUGUI flocTitle,flocHint,flocStock,meshLabel;
        const int Pitch=37;
        static readonly Color Ink=new Color32(54,53,66,255);
        static readonly Color Accent=new Color32(140,59,95,255);

        public override string GetTitle()=>Pick("进出料控制","Liquid Routing");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject target)
            =>target!=null && target.GetComponent<ChemPorts>()?.CanConfigure==true;

        public override void ClearTarget()
        {
            extractor=null;
            ports=null;
            separator=null;
            foreach(var row in rows)row.line=null;
        }

        public override void SetTarget(GameObject target)
        {
            ClearTarget();
            ports=target==null?null:target.GetComponent<ChemPorts>();
            if(ports==null || !ports.CanConfigure)return;
            separator=target.GetComponent<WetSeparation>();
            extractor=target.GetComponent<LocalExtraction>();
            if(layout==null){
                var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
                if(sample!=null)font=sample.font;
                layout=gameObject.AddOrGet<LayoutElement>();
                layout.flexibleWidth=1;
            }
            int offset=RefreshSolvent(RefreshRecipe());
            int count=0,inputs=0;
            var lines=ports.ControlLines;
            for(int i=0;i<lines.Count;i++){
                var line=lines[i];
                // The coolant inlet and return form one fixed pipe circuit.
                if(line.input && line.pipeOnly)continue;
                if(separator?.Recovery==true && line.outlet==LiquidOutlet.Concentrate)continue;
                if(line.outlet==LiquidOutlet.SettledWaste && separator?.PlantMode!=true)continue;
                if(count==rows.Count)rows.Add(MakeRow(count));
                var row=rows[count++];
                var pos=row.root.anchoredPosition;
                pos.y=-offset-5-(count-1)*Pitch-17;
                row.root.anchoredPosition=pos;
                row.line=line;
                row.root.gameObject.SetActive(true);
                row.badge.text=line.input?Pick("进 ","IN ")+(++inputs):Pick("出 ","OUT ")+line.outletNumber;
                row.badge.color=line.input?Color.white:LiquidOutletIcons.Tint(line.outletNumber,true);
                row.bottle.gameObject.SetActive(!line.pipeOnly);
                row.pipe.gameObject.SetActive(!line.pipeOnly);
                row.locked.gameObject.SetActive(line.pipeOnly);
                if(!line.pipeOnly)ShowRoute(row);
            }
            for(int i=count;i<rows.Count;i++)rows[i].root.gameObject.SetActive(false);
            bool settling=separator!=null && separator.IsSettler;
            if(settling){
                if(floc==null)MakeFloc();
                float top=offset+5+count*Pitch;
                floc.offsetMin=new Vector2(5,-top-78);
                floc.offsetMax=new Vector2(-5,-top);
                if(meshLabel==null){
                    meshLabel=Label((RectTransform)transform,"FilterLife","",9,-9,0,24,13,true);
                    meshLabel.fontStyle|=FontStyles.Underline;
                    FiberArticle.Bind(meshLabel,FiberFilter.Id);
                }
                meshLabel.rectTransform.offsetMin=new Vector2(9,-top-103);
                meshLabel.rectTransform.offsetMax=new Vector2(-9,-top-79);
                shownLife=separator.Mesh?.Remaining??0;
                meshLabel.text=separator.FilterStatus;
                bool required=separator.SeaMode;
                floc.GetComponent<Button>().interactable=!required && !separator.WasteMode && !separator.PlantMode;
                RefreshFloc();
            }
            if(floc!=null)floc.gameObject.SetActive(settling);
            if(meshLabel!=null)meshLabel.gameObject.SetActive(settling);
            layout.minHeight=layout.preferredHeight=offset+7+count*Pitch+(settling?105:0);
            RefreshCaptions();
        }

        void RefreshCaptions()
        {
            if(separator!=null)
                device=separator.IsSettler?LiquidDevice.Settler:
                    separator.EssenceMode?LiquidDevice.EssenceStill:LiquidDevice.NutrientStill;
            else device=extractor!=null?LiquidDevice.Extractor:
                ports.GetComponent<AdvancedMixer>()!=null?LiquidDevice.Mixer:LiquidDevice.Bed;
            foreach(var row in rows){
                var line=row.line;
                if(line==null)continue;
                bool ethanol=separator!=null && separator.EthanolBase;
                row.label.text=separator?.WasteMode==true?(line.input?Pick("混合废液","Mixed Effluent"):Pick("污染水","Polluted Water")):
                    separator?.Recovery==true && line.input?Pick("氨水","Aqueous Ammonia"):
                    separator!=null && separator.PlantMode?
                    (line.input?Pick("植物混合液","Plant Blend"):line.outlet==LiquidOutlet.SettledWaste?
                        Pick("污染水","Polluted Water"):Pick("植物精油","Plant Oil")):
                    device==LiquidDevice.Settler && line.input?
                    (separator.SeaMode?Pick("含硫海水","Sulfurous seawater"):
                        ethanol?Pick("醇基稀释凝胶液","Ethanol-diluted gel"):LiquidControlLabels.Caption(device,line.outlet,line.slot)):
                    separator!=null && separator.SeaMode?Pick("污染水","Polluted Water"):
                    ethanol && (line.outlet==LiquidOutlet.None || line.outlet==LiquidOutlet.Nutrient)
                    ?Pick("醇基营养液","Ethanol nutrient"):
                    ethanol && line.outlet==LiquidOutlet.Condensate?Pick("回收乙醇","Ethanol"):
                    LiquidControlLabels.Caption(device,line.outlet,line.slot);
            }
        }

        // Batch transitions lock recipes without locking the routing controls.
        private void Update()
        {
            if(ports==null || !ports.CanConfigure)return;
            if(meshLabel!=null && separator!=null && separator.IsSettler){
                if(!separator.WasteMode && !separator.PlantMode && (shownFloc!=separator.FlocStock || shownFlocWait!=separator.WaitingForFloc))
                    RefreshFloc();
                int life=separator.Mesh?.Remaining??0;
                if(shownLife!=life){meshLabel.text=separator.FilterStatus;shownLife=life;}
            }
            if((HasRecipe && (!shownOrder.Same(CurrentOrder) || shownEditable!=Editable)) ||
                (separator!=null && !separator.EssenceMode &&
                 (shownBase!=separator.BaseMode || shownBaseEditable!=separator.BaseEditable)))
                SetTarget(ports.gameObject);
        }

        void Choose(Row row,Route mode)
        {
            var line=row.line;
            if(!isActiveAndEnabled || ports==null || !ports.CanConfigure || line==null || line.pipeOnly)return;
            if(ports.Mode(line.slot)!=mode)ports.Select(line.slot,mode);
            ShowRoute(row);
        }

        void ShowRoute(Row row)
        {
            bool pipe=ports.Mode(row.line.slot)==Route.Pipe;
            var idle=new Color32(223,223,230,255);
            row.bottle.color=pipe?idle:Accent;
            row.pipe.color=pipe?Accent:idle;
            row.bottleText.color=pipe?Ink:Color.white;
            row.pipeText.color=pipe?Color.white:Ink;
        }

        void ToggleFloc()
        {
            if(!isActiveAndEnabled || ports==null || !ports.CanConfigure || separator==null || !separator.IsSettler || separator.SeaMode || separator.PlantMode || separator.WasteMode)return;
            separator.PreferFloc=!separator.PreferFloc;
            RefreshFloc();
        }

        void RefreshFloc()
        {
            bool use=separator.PreferFloc;
            mark.gameObject.SetActive(use);
            if(separator.WasteMode){
                flocTitle.text=Pick("废液沉降","Effluent settling");
                flocStock.gameObject.SetActive(false);
                flocHint.text=Pick("每批 150 kg 混合废液，无需絮凝剂。","150 kg of Mixed Effluent per batch. No Flocculant.");
                return;
            }
            flocTitle.text=separator.PlantMode?Pick("静置分层","Gravity separation"):separator.SeaMode?
                Pick("必须使用絮凝剂","Flocculant required"):Pick("使用絮凝剂","Use Flocculant");
            flocStock.gameObject.SetActive(!separator.PlantMode);
            if(separator.PlantMode){
                flocHint.text=Pick("静置 300 秒，不使用絮凝剂。","Settles in 300 s without Flocculant.");
                return;
            }
            shownFloc=separator.FlocStock;
            shownFlocWait=separator.WaitingForFloc;
            flocHint.text=shownFlocWait?Pick("等待配送 · 每批需 1 kg，缺料停机","Waiting for delivery · 1 kg required"):
                use?Fmt("每批 1 kg · 沉降 {0} 秒 · 缺料停机","1 kg per batch · {0} s · Stops if short",WetChemSettings.AcceleratedSeconds):
                Fmt("自然沉降 {0} 秒 · 停止补货","Natural settling · {0} s · Refill off",WetChemSettings.SettleSeconds);
            flocStock.text=use?Fmt("库存 {0:0.###}/{1} kg · 低于 {2} kg 补满",
                "{0:0.###}/{1} kg · Refill below {2} kg",shownFloc,WetSeparation.FlocCapacityKg,WetSeparation.FlocRefillKg):
                Fmt("库存 {0:0.###}/{1} kg · 保留余量","Stored {0:0.###}/{1} kg · Stock kept",shownFloc,WetSeparation.FlocCapacityKg);
        }

        Row MakeRow(int n)
        {
            var row=new Row();
            var r=row.root=Rect(transform,"Port"+n,5,-5,5+n*Pitch,34);
            r.gameObject.AddComponent<Image>().color=new Color32(247,247,250,255);
            var badge=Rect(r,"Direction",4,50,4,26,0);
            badge.gameObject.AddComponent<Image>().color=new Color32(56,61,79,255);
            row.badge=Label(badge,"Number","",0,0,0,26,12,true);
            row.label=Label(r,"Material","",56,-118,0,34,14);
            row.label.enableAutoSizing=true;
            row.label.fontSizeMin=11;
            row.label.fontSizeMax=14;
            var left=Rect(r,"Bottle",-114,-60,3,28,1);
            var right=Rect(r,"Pipe",-58,-4,3,28,1);
            row.bottle=Clickable(left,()=>Choose(row,Route.Bottle));
            row.pipe=Clickable(right,()=>Choose(row,Route.Pipe));
            row.bottleText=Label(left,"Name",Pick("瓶装","Bottle"),0,0,0,28,14,true);
            row.pipeText=Label(right,"Name",Pick("管道","Pipe"),0,0,0,28,14,true);
            row.locked=Label(Rect(r,"Fixed",-114,-4,0,34,1),"Route",Pick("仅管道","Pipe only"),0,0,0,34,13,true);
            return row;
        }

        int RefreshSolvent(int top)
        {
            if(separator==null || separator.EssenceMode){
                if(solventBar!=null)solventBar.gameObject.SetActive(false);
                return top;
            }
            if(solventBar==null){
                solventBar=Rect(transform,"NutrientSolvent",5,-5,0,32);
                for(int i=0;i<solventButtons.Length;i++){
                    int mode=i;
                    var r=Rect(solventBar,i==4?"Effluent":i==3?"PlantBlend":i==2?"Seawater":i==1?"Ethanol":"Water",0,0,0,28);
                    solventButtons[i]=Clickable(r,()=>{
                        if(!isActiveAndEnabled || ports==null || !ports.CanConfigure || separator==null)return;
                        separator.ChooseBase(mode);
                        SetTarget(ports.gameObject);
                    });
                    var label=solventLabels[i]=Label(r,"Solvent","",2,-2,0,28,13,true);
                    label.enableAutoSizing=true;label.fontSizeMin=10;label.fontSizeMax=13;
                }
            }
            solventBar.gameObject.SetActive(true);
            solventBar.offsetMin=new Vector2(5,-top-35);
            solventBar.offsetMax=new Vector2(-5,-top-3);
            shownBase=separator.BaseMode;
            shownBaseEditable=separator.BaseEditable;
            int count=separator.IsSettler?5:3;
            for(int i=0;i<solventButtons.Length;i++){
                var r=solventButtons[i].rectTransform;
                r.gameObject.SetActive(i<count);
                if(i>=count)continue;
                r.anchorMin=new Vector2((float)i/count,1);
                r.anchorMax=new Vector2((float)(i+1)/count,1);
                r.offsetMin=new Vector2(1,-28);
                r.offsetMax=new Vector2(-1,0);
                bool selected=shownBase==i;
                solventLabels[i].text=i==4?Pick("混合废液","Effluent"):i==2 && !separator.IsSettler?Pick("氨水回收","Ammonia"):
                    i==3?Pick("植物混合液","Plant Blend"):i==2?Pick("含硫海水","Seawater"):(i==0?Pick("水基","Water"):Pick("醇基","Ethanol"))+
                    (separator.IsSettler?"":i==0?" · 105 °C":" · 84 °C");
                solventButtons[i].GetComponent<Button>().interactable=shownBaseEditable;
                solventButtons[i].color=selected?Accent:new Color32(225,225,232,255);
                solventLabels[i].color=selected?Color.white:Ink;
            }
            return top+35;
        }

        void MakeFloc()
        {
            floc=Rect(transform,"Flocculant",5,-5,0,57);
            Clickable(floc,ToggleFloc).color=new Color32(247,247,250,255);
            var box=Rect(floc,"Check",10,30,6,20,0);
            box.gameObject.AddComponent<Image>().color=Ink;
            Rect(box,"Inside",2,-2,2,16).gameObject.AddComponent<Image>().raycastTarget=false;
            mark=Rect(box,"Mark",4,-4,4,12).gameObject.AddComponent<Image>();
            mark.color=Accent;
            mark.raycastTarget=false;
            flocTitle=Label(floc,"Use","",38,-4,1,29,14);
            flocHint=Label(floc,"Hint","",10,-3,29,23,12);
            flocStock=Label(floc,"Stock","",10,-3,51,23,12);
            flocStock.enableAutoSizing=true;flocStock.fontSizeMin=10;flocStock.fontSizeMax=12;
            flocHint.enableAutoSizing=true;flocHint.fontSizeMin=10;flocHint.fontSizeMax=12;
        }

        static Image Clickable(RectTransform rect,UnityAction action)
        {
            var image=rect.gameObject.AddComponent<Image>();
            var button=rect.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(action);
            return image;
        }

        // Side is -1 to stretch, 0 for fixed-width left, 1 for fixed-width right.
        RectTransform Rect(Transform parent,string id,float left,float right,float top,float height,int side=-1)
        {
            var go=new GameObject(id,typeof(RectTransform));
            go.layer=gameObject.layer;
            var r=(RectTransform)go.transform;
            r.SetParent(parent,false);
            r.anchorMin=new Vector2(side==1?1:0,1);
            r.anchorMax=new Vector2(side==0?0:1,1);
            r.offsetMin=new Vector2(left,-top-height);
            r.offsetMax=new Vector2(right,-top);
            return r;
        }

        TextMeshProUGUI Label(Transform parent,string id,string value,float left,float right,float top,float height,float size,bool center=false)
        {
            var t=Rect(parent,id,left,right,top,height).gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null)t.font=font;
            t.raycastTarget=false;
            t.fontSize=size;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.overflowMode=TextOverflowModes.Ellipsis;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            t.color=Ink;
            t.text=value;
            return t;
        }
    }
}
