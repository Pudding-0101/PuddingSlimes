using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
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
            if(index!=0 || !arrow || owner==null || Time.unscaledTime<next)return;
            next=Time.unscaledTime+.25f;
            owner.RefreshRows();
        }
    }

    public sealed class BionicSkillScreen:SideScreenContent
    {
        static readonly string[] icons={"icon_priority_disabled","icon_priority_down_2","icon_priority_down","icon_priority_flat","icon_priority_up","icon_priority_up_2"};
        static readonly string[] cn={"供应","挖掘","建造","农业","操作","烹饪"};
        static readonly string[] en={"Supply","Digging","Building","Farming","Operating","Cooking"};
        BionicLeash unit;
        const int Science=3*BionicRules.AttributeCount+BionicRules.MaxSlots,SelectShip=Science+1,Command=Science+2;
        readonly RectTransform[] rows=new RectTransform[BionicRules.StatCount];
        RectTransform scienceRow,pilotRow,lowerPanel;
        LayoutElement layout;
        Image scienceArrow,shipButton,commandButton;
        const int ChipDelivery=Command+1;
        TextMeshProUGUI chipDeliveryLabel;
        // BionicParts already adds a serialized Prioritizable (basic 5) to every frame.
        // FilteredStorage's active FetchChores subscribe to its priority change event.
        internal static int ChipRank(int value,int delta) =>
            Mathf.Clamp(Mathf.Clamp(value,1,9)+delta,1,9);
        internal static void ChangeChipPriority(Prioritizable target,int delta){
            int rank=ChipRank(target.GetMasterPriority().priority_value,delta);
            target.SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic,rank));
        }
        TextMeshProUGUI rate,shipLabel,commandLabel;
        RoyalPilot pilot;
        RocketControlStation selected;
        bool assignedPilot;
        TMP_FontAsset font;
        TextMeshProUGUI points;
        readonly TextMeshProUGUI[] values=new TextMeshProUGUI[BionicRules.StatCount];
        readonly Image[] arrows=new Image[BionicRules.StatCount];
        readonly Sprite[] sprites=new Sprite[6];
        readonly int[] previous=new int[BionicRules.StatCount];
        int lastPoints=-1;
        TextMeshProUGUI chipTitle;
        readonly Image[] chipButtons=new Image[BionicRules.MaxSlots],chipIcons=new Image[BionicRules.MaxSlots];
        readonly TextMeshProUGUI[] chipLabels=new TextMeshProUGUI[BionicRules.MaxSlots];
        readonly KInputTextField[] assigned=new KInputTextField[BionicRules.AttributeCount];
        KInputTextField editing;
        BionicLeash editingUnit;
        readonly Image[] more=new Image[BionicRules.AttributeCount],less=new Image[BionicRules.AttributeCount];
        RectTransform chipHelp;
        int panelShift;
        static void Enable(Image button,bool on){
            button.raycastTarget=on;
            button.color=on?new Color(.56f,.24f,.41f):new Color(.62f,.62f,.64f);
        }
        public override string GetTitle()=>Pick("仿生技能","Bionic Skills");
        public override bool IsValidForTarget(GameObject target)=>target!=null && target.GetComponent<BionicLeash>()!=null;
        public override void ClearTarget(){CancelEdit();unit=null;pilot=null;selected=null;}
        public override void SetTarget(GameObject target)
        {
            var nextUnit=target==null?null:target.GetComponent<BionicLeash>();
            if(nextUnit!=unit)CancelEdit();
            unit=nextUnit;
            if(unit==null)return;
            if(points==null) Build();
            var nextPilot=unit.GetComponent<RoyalPilot>();
            if(pilot!=nextPilot)selected=null;
            pilot=nextPilot;
            SetPriorityLayout(BionicParts.Tier(unit.gameObject.PrefabID()));
            if(pilot!=null && selected==null && pilot.Qualified)selected=pilot.NextStation(null);
            lastPoints=-1;
            RefreshRows();
        }
        internal void Apply(int i,int delta)
        {
            if(unit==null || !isActiveAndEnabled || i<0)return;
            const int n=BionicRules.AttributeCount;
            if(i==ChipDelivery)ChangeChipPriority(unit.GetComponent<Prioritizable>(),delta);
            else if(i>=Science){
                if(pilot==null)return;
                if(i==Science)unit.ShiftResearch(delta);
                else if(i==SelectShip)selected=pilot.NextStation(selected);
                else if(i==Command && assignedPilot==(pilot.Seat!=null)){
                    pilot.PilotCommand(selected);
                    if(pilot.Seat==null)selected=pilot.NextStation(null);
                }
            }
            else if(i>=3*n)unit.GetComponent<BionicSlots>().ToggleSocket(i-3*n);
            else if(i>=2*n)unit.Refund(i-2*n);
            else if(i>=n)unit.AddPoint(i-n);
            else if(i<BionicRules.StatCount && delta!=0 && unit.Skill(i)>=0)unit.ShiftPriority(i,delta);
            RefreshRows();
        }
        internal void RefreshRows()
        {
            if(unit==null || points==null)return;
            var slots=unit.GetComponent<BionicSlots>();
            slots.SyncChips();
            int p=unit.Points;
            points.text=unit.GetComponent<BionicCargo>().LoadLabel();
            for(int i=0;i<BionicRules.StatCount;i++)
            {
                if(!rows[i].gameObject.activeSelf)continue;
                int v=unit.Skill(i);
                bool open=v>=0;
                if(lastPoints<0 || previous[i]!=v){
                    values[i].text=v.ToString();
                    previous[i]=v;
                }
                arrows[i].raycastTarget=open;
                arrows[i].sprite=sprites[open?Mathf.Clamp(unit.Priority(i),0,5):0];
                arrows[i].color=open?Color.white:new Color(1,1,1,.24f);
            }
            if(pilot!=null)RefreshRoyal();
            lastPoints=p;
            int count=slots.Installed;
            int delivery=ChipRank(unit.GetComponent<Prioritizable>().GetMasterPriority().priority_value,0);
            chipDeliveryLabel.text=Pick("芯片配送优先级  ","Chip delivery priority  ")+delivery+" / 9";
            chipTitle.text=Pick("芯片 ","Chips ")+count+"/"+(int)slots.MaxCapacity+
                Pick("    可用属性点 ","    Points left ")+p+"/"+(unit.GrowthPoints+count*Pudding.Design.Biochip.Rules.Points);
            for(int i=0;i<BionicRules.MaxSlots;i++){
                bool unlocked=i<slots.MaxCapacity;
                chipButtons[i].gameObject.SetActive(unlocked);
                if(!unlocked)continue;
                float columns=Mathf.Max(3,slots.MaxCapacity);
                var socket=chipButtons[i].rectTransform;
                socket.anchorMin=new Vector2(i/columns,1);
                socket.anchorMax=new Vector2((i+1)/columns,1);
                socket.offsetMin=new Vector2(4,-386);
                socket.offsetMax=new Vector2(-4,-321);
                chipLabels[i].enableAutoSizing=true;
                chipLabels[i].fontSizeMin=8;chipLabels[i].fontSizeMax=12;
                bool installed=slots.At(i)!=null,ordered=slots.Ordered(i);
                chipIcons[i].color=new Color(1,1,1,installed?1f:ordered?.55f:.19f);
                chipLabels[i].text=installed?Pick("已安装","Installed"):ordered?Pick("配送中","Ordered"):Pick("＋ 装入","＋ Install");
                chipButtons[i].color=ordered?new Color(1f,.92f,.72f):Color.white;
            }
            int extra=0;
            for(int i=0;i<BionicRules.AttributeCount;i++){
                int value=unit.Allocation(i);
                bool open=unit.Skill(i)>=0;
                var input=assigned[i];
                if(i>=BionicRules.StatCount){
                    // Allow refunds when a chip from a royal unit is reused on a lower tier.
                    var row=(RectTransform)more[i].transform.parent;
                    row.gameObject.SetActive(open || value>0);
                    if(open || value>0)row.anchoredPosition=new Vector2(0,-599-32*extra++);
                }
                bool editable=value>0 || (open && p>0);
                if(!editable && editing==input)CancelEdit();
                if(input!=editing && !input.isFocused)input.SetTextWithoutNotify(value.ToString());
                input.interactable=editable;
                Enable(more[i],open && p>0);
                Enable(less[i],value>0);
            }
            int height=614+32*extra;
            chipHelp.anchoredPosition=new Vector2(0,16-height);
            lowerPanel.offsetMin=new Vector2(0,panelShift-height);
            layout.preferredHeight=layout.minHeight=height-panelShift;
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
                if(accept)unit.SetAllocation(stat,text);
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
                    chip?unit.Points:-1);
            };
        }
        internal static int PriorityRow(int tier,int stat){
            if(stat>=BionicRules.StatCount || BionicRules.Initial(tier,stat)<0)return -1;
            int position=0;
            for(int i=0;i<stat;i++)if(BionicRules.Initial(tier,i)>=0)position++;
            return position;
        }
        void SetPriorityLayout(int tier){
            bool royal=pilot!=null;
            scienceRow.gameObject.SetActive(royal);
            pilotRow.gameObject.SetActive(royal);
            int step=royal?26:35,visible=0;
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];
                int slot=PriorityRow(tier,i);
                row.gameObject.SetActive(slot>=0);
                if(slot<0)continue;
                visible++;
                int top=30+slot*step;
                row.offsetMin=new Vector2(5,-top-step+1);
                row.offsetMax=new Vector2(-5,-top);
                foreach(RectTransform child in row){
                    if(child.anchorMax.y!=1f)continue;
                    int inset=child.name=="Priority" || child.name=="PriorityBackground"?2:0;
                    child.offsetMin=new Vector2(child.offsetMin.x,-step+1+inset);
                    child.offsetMax=new Vector2(child.offsetMax.x,-inset);
                }
            }
            panelShift=(rows.Length-visible)*35;
            lowerPanel.offsetMax=new Vector2(0,panelShift);
        }
        void RefreshRoyal(){
            int rank=unit.ResearchRank;
            scienceArrow.sprite=sprites[Mathf.Clamp(rank,0,5)];
            rate.text=rank==0?Pick("停用","Off"):unit.ResearchRate.ToString("0.#%");
            var seat=pilot.Seat;
            assignedPilot=seat!=null;
            bool qualified=pilot.Qualified;
            shipLabel.text=assignedPilot?pilot.StationName(seat):
                !qualified?Pick("等级 5 · 机械 20","Lv 5 · Mech 20"):
                pilot.StationName(selected)??Pick("查找火箭","Find rocket");
            shipButton.raycastTarget=!assignedPilot && qualified;
            shipButton.color=shipButton.raycastTarget?new Color(.82f,.92f,.94f):Color.clear;
            commandLabel.text=assignedPilot?(pilot.leaving?Pick("离舰中","Leaving"):Pick("解除","End")):Pick("登舰","Board");
            Enable(commandButton,assignedPilot?pilot.CanEnd:selected!=null && pilot.CanBoard);
        }
        void RoyalRows(){
            scienceRow=Child(transform,"Research",5,-5,186,25,true);
            scienceRow.gameObject.AddComponent<Image>().color=new Color(.98f,.98f,1,.86f);
            Label(Child(scienceRow,"Name",6,-107,0,25,true),Pick("研究","Research"),14,TextAlignmentOptions.MidlineLeft);
            rate=Label(Child(scienceRow,"Rate",-105,-39,0,25),"",13,TextAlignmentOptions.Center);
            Child(scienceRow,"PriorityBackground",-34,-4,2,21).gameObject.AddComponent<Image>().color=new Color(.65f,.63f,.69f);
            scienceArrow=Control(Child(scienceRow,"Priority",-34,-4,2,21),Science,true);
            scienceArrow.preserveAspect=true;
            scienceRow.gameObject.AddComponent<ToolTip>().OnToolTip=()=>Pick("研究属性提高研究速度。左键提高优先级，右键降低，0 停用。","Research points increase research speed. Left-click to raise priority, right-click to lower it. Zero disables research.");
            pilotRow=Child(transform,"Piloting",5,-5,212,27,true);
            pilotRow.gameObject.AddComponent<Image>().color=new Color(.98f,.98f,1,.86f);
            Label(Child(pilotRow,"Name",6,-1,0,27,true),Pick("驾驶","Pilot"),14,TextAlignmentOptions.MidlineLeft);
            shipButton=Control(Child(pilotRow,"Rocket",49,-57,2,23,true),SelectShip,false);
            shipLabel=Label(Child(shipButton.transform,"Target",1,-1,0,23,true),"",12,TextAlignmentOptions.Center);
            shipLabel.enableAutoSizing=true;shipLabel.fontSizeMin=9;shipLabel.fontSizeMax=12;
            shipLabel.overflowMode=TextOverflowModes.Ellipsis;
            commandButton=Control(Child(pilotRow,"Command",-54,-3,2,23),Command,false);
            commandLabel=Label(Child(commandButton.transform,"Label",0,0,0,23,true),"",12,TextAlignmentOptions.Center);
            commandLabel.color=Color.white;
            pilotRow.gameObject.AddComponent<ToolTip>().OnToolTip=()=>unit==null?"":SlimeText.Fmt("飞行速度 {0}\n","Flight speed {0}\n",unit.PilotRate.ToString("0.#%"))+Pick("需等级 5、机械 20。点击火箭名切换目标。机体需开机、有电、空载且静止。火箭须有可达的控制台且未分配驾驶员。","Requires level 5 and Machinery 20. Click the rocket name to cycle. The unit must be powered, stationary and unloaded. Choose a reachable rocket with an unassigned control station.");
        }
        void Build()
        {
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            for(int j=0;j<6;j++)sprites[j]=Assets.GetSprite(icons[j]);
            layout=gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight=layout.minHeight=614;
            layout.flexibleWidth=1;
            gameObject.AddComponent<Image>().color=new Color(.89f,.89f,.91f);
            points=Label(Child(transform,"Points",9,-6,2,30,true),"",13,TextAlignmentOptions.MidlineLeft);
            for(int i=0;i<BionicRules.StatCount;i++){
                var row=rows[i]=Child(transform,"Skill"+i,5,-5,30+i*35,34,true);
                row.gameObject.AddComponent<Image>().color=new Color(.98f,.98f,1,.86f);
                StatTip(row,i,false);
                Label(Child(row,"Name",6,-107,0,34,true),Pick(cn[i],en[i]),14,TextAlignmentOptions.MidlineLeft);
                values[i]=Label(Child(row,"Level",-105,-39,0,34),"",14,TextAlignmentOptions.Center);
                Child(row,"PriorityBackground",-34,-4,2,30).gameObject.AddComponent<Image>().color=new Color(.65f,.63f,.69f);
                arrows[i]=Control(Child(row,"Priority",-34,-4,2,30),i,true);
                arrows[i].preserveAspect=true;
            }
            RoyalRows();
            lowerPanel=Child(transform,"ChipsAndStats",0,0,0,614,true);
            Label(Child(lowerPanel,"Help",3,-3,241,27,true),Pick("优先级  左键提高 · 右键降低","Priority   Left +   Right −"),13,TextAlignmentOptions.Center);
            var delivery=Control(Child(lowerPanel,"ChipDelivery",5,-5,269,24,true),ChipDelivery,true);
            delivery.color=new Color(.35f,.43f,.53f);
            chipDeliveryLabel=Label(delivery.rectTransform,"",13,TextAlignmentOptions.Center);
            chipDeliveryLabel.color=Color.white;
            var tab=Child(lowerPanel,"Chip",5,-5,295,24,true);
            tab.gameObject.AddComponent<Image>().color=new Color(.51f,.25f,.37f);
            chipTitle=Label(Child(tab,"Total",0,0,0,24,true),"",13,TextAlignmentOptions.Center);
            chipTitle.color=Color.white;
            var sprite=Def.GetUISprite(BionicParts.Chip).first;
            for(int i=0;i<BionicRules.MaxSlots;i++){
                var socket=Child(lowerPanel,"ChipSlot"+i,0,0,321,65);
                socket.anchorMin=new Vector2(i/(float)BionicRules.MaxSlots,1);
                socket.anchorMax=new Vector2((i+1)/(float)BionicRules.MaxSlots,1);
                socket.offsetMin=new Vector2(4,-386);
                socket.offsetMax=new Vector2(-4,-321);
                chipButtons[i]=Control(socket,3*BionicRules.AttributeCount+i,false);
                var icon=Child(socket,"Icon",0,0,2,40,true).gameObject.AddComponent<Image>();
                icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
                chipIcons[i]=icon;
                chipLabels[i]=Label(Child(socket,"State",0,0,42,21,true),"",12,TextAlignmentOptions.Center);
            }
            for(int i=0;i<BionicRules.AttributeCount;i++){
                var row=Child(lowerPanel,"Allocation"+i,5,-5,392+i*32,30,true);
                row.gameObject.AddComponent<Image>().color=Color.clear;
                StatTip(row,i,true);
                Label(Child(row,"Stat",6,-112,0,30,true),BionicParts.Label(i),13,TextAlignmentOptions.MidlineLeft);
                assigned[i]=PointField(row,i);
                less[i]=Control(Child(row,"Refund",-65,-36,1,28),2*BionicRules.AttributeCount+i,false);
                more[i]=Control(Child(row,"Assign",-32,-3,1,28),BionicRules.AttributeCount+i,false);
                Label(Child(less[i].transform,"Minus",0,0,0,28,true),"−",20,TextAlignmentOptions.Center).color=Color.white;
                Label(Child(more[i].transform,"Plus",0,0,0,28,true),"+",20,TextAlignmentOptions.Center).color=Color.white;
            }
            chipHelp=Child(lowerPanel,"ChipHelp",3,-3,586,24,true);
            Label(chipHelp,Pick("成长与芯片共用点数，点击数字分配","Shared points. Type to allocate."),12,TextAlignmentOptions.Center);
        }
    }
}

