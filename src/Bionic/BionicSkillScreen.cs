using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(DetailsScreen),"OnPrefabInit")]
    internal static class RegisterBionicSkillScreen
    {
        static void Postfix(DetailsScreen __instance,List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            if (___sideScreens==null || ___sideScreens.Exists(r=>r.screenPrefab is BionicSkillScreen)) return;
            Register<BionicSkillScreen>(__instance,___sideScreens,"PuddingBionicSkills");
            Register<BionicPostScreen>(__instance,___sideScreens,"PuddingBionicRoster");
        }
        static void Register<T>(DetailsScreen details,List<DetailsScreen.SideScreenRef> screens,string id) where T:SideScreenContent
        {
            var root=new GameObject(id,typeof(RectTransform));
            root.SetActive(false);root.layer=details.gameObject.layer;
            root.transform.SetParent(details.transform,false);
            var screen=root.AddComponent<T>();
            screen.ContentContainer=root;
            screens.Add(new DetailsScreen.SideScreenRef {
                name=root.name,tab=DetailsScreen.SidescreenTabTypes.Config,screenPrefab=screen
            });
        }
    }

    // Klei and Unity dispatch mouse-up separately. Only the Unity click changes priority.
    [HarmonyPatch(typeof(DetailsScreen),nameof(DetailsScreen.OnKeyUp))]
    internal static class BionicPriorityInput
    {
        static bool Prefix(DetailsScreen __instance,KButtonEvent e)
        {
            if(!e.IsAction(Action.MouseRight) || !BionicSkillClick.TakeRightPress(__instance))return true;
            return !PlayerController.Instance.ConsumeIfNotDragging(e,Action.MouseRight);
        }
    }

    public sealed class BionicSkillClick:MonoBehaviour,IPointerClickHandler,IPointerDownHandler,IPointerUpHandler
    {
        internal BionicSkillScreen owner;
        internal int index;
        internal bool arrow;
        static BionicSkillClick rightPress;
        static int releasedFrame;
        public void OnPointerDown(PointerEventData e)
        {
            if(!arrow || e.button!=PointerEventData.InputButton.Right || owner==null || !owner.isActiveAndEnabled)return;
            rightPress=this;
            releasedFrame=-1;
        }
        public void OnPointerUp(PointerEventData e)
        {
            // Unity may run first. Retain this press only through the release frame.
            if(e.button==PointerEventData.InputButton.Right && rightPress==this)releasedFrame=Time.frameCount;
        }
        void OnDisable(){if(rightPress==this)rightPress=null;}
        void OnApplicationFocus(bool focus){if(!focus && rightPress==this)rightPress=null;}
        internal static bool TakeRightPress(DetailsScreen screen)
        {
            var hit=rightPress;
            rightPress=null;
            return hit!=null && hit.isActiveAndEnabled && hit.owner!=null && hit.owner.isActiveAndEnabled &&
                (releasedFrame<0 || releasedFrame==Time.frameCount) && screen==DetailsScreen.Instance;
        }
        public void OnPointerClick(PointerEventData e)
        {
            if(owner==null || e.dragging) return;
            if(e.button==PointerEventData.InputButton.Left) owner.Apply(index,arrow?1:0);
            else if(arrow && e.button==PointerEventData.InputButton.Right) owner.Apply(index,-1);
        }
        float next;
        void Update()
        {
            if(index!=0 || arrow || owner==null || Time.unscaledTime<next)return;
            next=Time.unscaledTime+.25f;
            owner.RefreshRows();
        }
    }

    public sealed class BionicSkillScreen:SideScreenContent
    {
        static readonly string[] icons={"icon_priority_disabled","icon_priority_down_2","icon_priority_down","icon_priority_flat","icon_priority_up","icon_priority_up_2"};
        static readonly string[] cn={"供应","挖掘","建造","农业","操作"};
        static readonly string[] en={"Supply","Digging","Building","Farming","Operating"};
        BionicLeash unit;
        TMP_FontAsset font;
        TextMeshProUGUI points;
        readonly TextMeshProUGUI[] values=new TextMeshProUGUI[5];
        readonly Image[] plus=new Image[5], arrows=new Image[5];
        readonly Sprite[] sprites=new Sprite[6];
        readonly int[] previous=new int[5];
        int lastPoints=-1;
        TextMeshProUGUI chipTitle;
        readonly Image[] chipButtons=new Image[3],chipIcons=new Image[3];
        readonly TextMeshProUGUI[] chipLabels=new TextMeshProUGUI[3];
        readonly KInputTextField[] assigned=new KInputTextField[5];
        KInputTextField editing;
        BionicLeash editingUnit;
        readonly Image[] more=new Image[5],less=new Image[5];
        static void Enable(Image button,bool on){
            button.raycastTarget=on;
            button.color=on?new Color(.56f,.24f,.41f):new Color(.62f,.62f,.64f);
        }
        public override string GetTitle()=>Pick("仿生技能","Bionic Skills");
        public override bool IsValidForTarget(GameObject target)=>target!=null && target.GetComponent<BionicLeash>()!=null;
        public override void ClearTarget(){CancelEdit();unit=null;}
        public override void SetTarget(GameObject target)
        {
            var nextUnit=target==null?null:target.GetComponent<BionicLeash>();
            if(nextUnit!=unit)CancelEdit();
            unit=nextUnit;
            if(unit==null)return;
            if(points==null) Build();
            lastPoints=-1;
            RefreshRows();
        }
        internal void Apply(int i,int delta)
        {
            if(i>=5){
                if(unit==null || !isActiveAndEnabled)return;
                var slots=unit.GetComponent<BionicSlots>();
                if(i>=15)slots.ToggleSocket(i-15);
                else slots.AdjustPool((i-5)%5,i>=10?-1:1);
                RefreshRows();
                return;
            }
            if(unit==null || !isActiveAndEnabled || i<0 || i>=5 || unit.Skill(i)<0)return;
            if(delta==0){if(unit.Points>0)unit.AddPoint(i);}
            else if(unit.Priority(i)+delta>=0 && unit.Priority(i)+delta<=5)unit.ShiftPriority(i,delta);
            RefreshRows();
        }
        internal void RefreshRows()
        {
            if(unit==null || points==null)return;
            int p=unit.Points;
            points.text=Pick("技能点 ","Points ")+p+"    "+unit.GetComponent<BionicCargo>().LoadLabel();
            for(int i=0;i<5;i++)
            {
                int v=unit.Skill(i);
                bool open=v>=0;
                if(lastPoints<0 || previous[i]!=v){
                    values[i].text=open?v.ToString():Pick("锁定","Locked");
                    previous[i]=v;
                }
                bool add=unit.CanSpend(i);
                plus[i].raycastTarget=add;
                plus[i].color=add?new Color(.56f,.24f,.41f):new Color(.62f,.62f,.64f);
                arrows[i].raycastTarget=open;
                arrows[i].sprite=sprites[open?Mathf.Clamp(unit.Priority(i),0,5):0];
                arrows[i].color=open?Color.white:new Color(1,1,1,.24f);
            }
            lastPoints=p;
            var slots=unit.GetComponent<BionicSlots>();
            slots.SyncChips();
            int count=slots.Installed,free=slots.FreePoints;
            chipTitle.text=Pick("芯片 ","Chips ")+count+"/"+(int)slots.MaxCapacity+
                Pick("  剩余 ","  Free ")+free+"/"+(count*Pudding.Design.Biochip.Rules.Points);
            for(int i=0;i<3;i++){
                bool unlocked=i<slots.MaxCapacity;
                chipButtons[i].gameObject.SetActive(unlocked);
                if(!unlocked)continue;
                bool installed=slots.At(i)!=null,ordered=slots.Ordered(i);
                chipIcons[i].color=new Color(1,1,1,installed?1f:ordered?.55f:.19f);
                chipLabels[i].text=installed?Pick("已安装","Installed"):ordered?Pick("配送中","Ordered"):Pick("＋ 装入","＋ Install");
                chipButtons[i].color=ordered?new Color(1f,.92f,.72f):Color.white;
            }
            for(int i=0;i<5;i++){
                int value=slots.Assigned(i);
                var input=assigned[i];
                if(count==0 && editing==input)CancelEdit();
                if(input!=editing && !input.isFocused)input.SetTextWithoutNotify(value.ToString());
                input.interactable=count>0;
                Enable(more[i],free>0);
                Enable(less[i],value>0);
            }
        }
        static RectTransform Child(Transform parent,string name,float left,float right,float top,float height,bool stretch=false)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.layer=parent.gameObject.layer;
            var r=(RectTransform)go.transform;
            r.SetParent(parent,false);
            r.anchorMin=new Vector2(stretch?0:1,1);r.anchorMax=Vector2.one;
            r.offsetMin=new Vector2(left,-top-height);r.offsetMax=new Vector2(right,-top);
            return r;
        }
        TextMeshProUGUI Label(RectTransform r,string text,float size,TextAlignmentOptions alignment)
        {
            var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null)t.font=font;
            t.fontSize=size;t.alignment=alignment;t.color=new Color(.19f,.18f,.22f);
            t.textWrappingMode=TextWrappingModes.NoWrap;t.raycastTarget=false;t.text=text;
            return t;
        }
        Image Control(RectTransform r,int index,bool arrow)
        {
            var img=r.gameObject.AddComponent<Image>();
            var hit=r.gameObject.AddComponent<BionicSkillClick>();
            hit.owner=this;hit.index=index;hit.arrow=arrow;
            return img;
        }
        void StopEdit(){
            if(editing==null)return;
            editing=null;editingUnit=null;
            if(DetailsScreen.Instance!=null && KScreenManager.Instance!=null)
                DetailsScreen.Instance.SetIsEditing(false);
        }
        void CancelEdit(){
            var field=editing;
            StopEdit();
            if(field!=null)field.DeactivateInputField();
        }
        KInputTextField PointField(RectTransform row,int stat){
            var box=Child(row,"ChipPoints",-109,-68,1,28);
            box.gameObject.SetActive(false);
            var bg=box.gameObject.AddComponent<Image>();
            var viewport=Child(box,"Viewport",2,-2,0,28,true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var number=Label(Child(viewport,"Value",0,0,0,28,true),"0",14,TextAlignmentOptions.Center);
            number.richText=false;
            var field=box.gameObject.AddComponent<KInputTextField>();
            field.targetGraphic=bg;
            field.textViewport=viewport;
            field.textComponent=number;
            field.contentType=TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit=5;
            field.lineType=TMP_InputField.LineType.SingleLine;
            field.onFocusSelectAll=true;
            field.restoreOriginalTextOnEscape=true;
            field.resetOnDeActivation=true;
            field.customCaretColor=true;
            field.caretColor=number.color;
            field.selectionColor=new Color(.62f,.32f,.5f,.38f);
            var colors=field.colors;
            colors.normalColor=new Color(.98f,.98f,1f);
            colors.highlightedColor=new Color(1f,.92f,.97f);
            colors.selectedColor=new Color(1f,.88f,.93f);
            colors.disabledColor=new Color(.83f,.83f,.86f);
            field.colors=colors;
            field.navigation=new Navigation{mode=Navigation.Mode.None};
            field.onFocus+=()=>{
                editing=field;editingUnit=unit;
                if(DetailsScreen.Instance!=null)DetailsScreen.Instance.SetIsEditing(true);
            };
            field.onEndEdit.AddListener(text=>{
                if(editing!=field)return;
                bool accept=editingUnit!=null && editingUnit==unit && !field.wasCanceled && field.isActiveAndEnabled;
                StopEdit();
                if(accept)unit.GetComponent<BionicSlots>().SetChipTotal(stat,text);
                RefreshRows();
            });
            box.gameObject.SetActive(true);
            return field;
        }
        void StatTip(RectTransform row,int stat,bool chip){
            // The rows stretch with the side panel. Anchor to their left edge,
            // not their sizeDelta, keeping the editable value and buttons visible.
            var anchor=Child(row,"HintAnchor",0,0,0,0);
            anchor.anchorMin=anchor.anchorMax=new Vector2(0,.5f);
            var tip=row.gameObject.AddComponent<ToolTip>();
            tip.toolTipPosition=ToolTip.TooltipPosition.Custom;
            tip.overrideParentObject=anchor;
            tip.tooltipPivot=new Vector2(1,.5f);
            tip.tooltipPositionOffset=new Vector2(-8,0);
            tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
            tip.WrapWidth=310;
            tip.refreshWhileHovering=true;
            tip.OnToolTip=()=>{
                if(unit==null)return "";
                var slots=unit.GetComponent<BionicSlots>();
                int tier=BionicParts.Tier(unit.gameObject.PrefabID());
                return BionicSkillHints.Describe(tier,stat,unit.Learned(stat),slots.Assigned(stat),
                    chip?slots.FreePoints:-1);
            };
        }
        void Build()
        {
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            for(int j=0;j<6;j++)sprites[j]=Assets.GetSprite(icons[j]);
            var layout=gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight=layout.minHeight=530;
            layout.flexibleWidth=1;
            gameObject.AddComponent<Image>().color=new Color(.89f,.89f,.91f);
            points=Label(Child(transform,"Points",9,-6,2,30,true),"",13,TextAlignmentOptions.MidlineLeft);
            for(int i=0;i<5;i++){
                var row=Child(transform,"Skill"+i,5,-5,34+i*36,34,true);
                row.gameObject.AddComponent<Image>().color=new Color(.98f,.98f,1,.86f);
                StatTip(row,i,false);
                Label(Child(row,"Name",6,-128,0,34,true),Pick(cn[i],en[i]),14,TextAlignmentOptions.MidlineLeft);
                values[i]=Label(Child(row,"Level",-130,-73,0,34),"",14,TextAlignmentOptions.Center);
                plus[i]=Control(Child(row,"Spend",-69,-39,2,30),i,false);
                Label(Child(plus[i].transform,"Plus",0,0,0,30,true),"+",22,TextAlignmentOptions.Center).color=Color.white;
                Child(row,"PriorityBackground",-34,-4,2,30).gameObject.AddComponent<Image>().color=new Color(.65f,.63f,.69f);
                arrows[i]=Control(Child(row,"Priority",-34,-4,2,30),i,true);
                arrows[i].preserveAspect=true;
            }
            Label(Child(transform,"Help",3,-3,216,27,true),Pick("优先级  左键提高 · 右键降低","Priority   Left +   Right −"),13,TextAlignmentOptions.Center);
            var tab=Child(transform,"Chip",5,-5,245,24,true);
            tab.gameObject.AddComponent<Image>().color=new Color(.51f,.25f,.37f);
            chipTitle=Label(Child(tab,"Total",0,0,0,24,true),"",13,TextAlignmentOptions.Center);
            chipTitle.color=Color.white;
            var sprite=Def.GetUISprite(BionicParts.Chip).first;
            for(int i=0;i<3;i++){
                var socket=Child(transform,"ChipSlot"+i,0,0,271,65);
                socket.anchorMin=new Vector2(i/3f,1);
                socket.anchorMax=new Vector2((i+1)/3f,1);
                socket.offsetMin=new Vector2(4,-336);
                socket.offsetMax=new Vector2(-4,-271);
                chipButtons[i]=Control(socket,15+i,false);
                var icon=Child(socket,"Icon",0,0,2,40,true).gameObject.AddComponent<Image>();
                icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
                chipIcons[i]=icon;
                chipLabels[i]=Label(Child(socket,"State",0,0,42,21,true),"",12,TextAlignmentOptions.Center);
            }
            for(int i=0;i<5;i++){
                var row=Child(transform,"Allocation"+i,5,-5,342+i*32,30,true);
                row.gameObject.AddComponent<Image>().color=Color.clear;
                StatTip(row,i,true);
                Label(Child(row,"Stat",6,-112,0,30,true),BionicParts.Label(i),13,TextAlignmentOptions.MidlineLeft);
                assigned[i]=PointField(row,i);
                less[i]=Control(Child(row,"Refund",-65,-36,1,28),10+i,false);
                more[i]=Control(Child(row,"Assign",-32,-3,1,28),5+i,false);
                Label(Child(less[i].transform,"Minus",0,0,0,28,true),"−",20,TextAlignmentOptions.Center).color=Color.white;
                Label(Child(more[i].transform,"Plus",0,0,0,28,true),"+",20,TextAlignmentOptions.Center).color=Color.white;
            }
            Label(Child(transform,"ChipHelp",3,-3,502,24,true),Pick("点击数字配点，取出芯片保留配点","Type points. Ejected chips keep them."),12,TextAlignmentOptions.Center);
        }
    }
}

