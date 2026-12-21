using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed class BionicPostRow:MonoBehaviour,IPointerClickHandler
    {
        internal BionicPostScreen owner;
        internal BionicLeash unit;
        internal Image background,box,mark;
        internal TextMeshProUGUI nameLabel,status;
        public void OnPointerClick(PointerEventData e){
            if(e.button==PointerEventData.InputButton.Left && !e.dragging && owner!=null && unit!=null)
                owner.Toggle(unit);
        }
    }

    public sealed class BionicPostScreen:SideScreenContent
    {
        private BionicCharger post;
        private LayoutElement layout;
        private TextMeshProUGUI summary;
        private TMP_FontAsset font;
        private readonly List<BionicPostRow> rows=new List<BionicPostRow>();
        private readonly List<BionicSlots> roster=new List<BionicSlots>();
        private float next;
        public override string GetTitle()=>Pick("仿生史莱姆分配","Bionic Assignments");
        public override bool IsValidForTarget(GameObject target)=>target!=null && target.GetComponent<BionicCharger>()!=null;
        public override void ClearTarget(){post=null;roster.Clear();foreach(var row in rows)row.unit=null;}
        public override void SetTarget(GameObject target){
            post=target==null?null:target.GetComponent<BionicCharger>();
            if(post==null)return;
            if(layout==null){
                var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
                if(sample!=null)font=sample.font;
                layout=gameObject.AddComponent<LayoutElement>();
                layout.flexibleWidth=1;
                summary=TextAt(transform,"Summary",9,-9,3,25,14);
                TextAt(transform,"Origin",9,-9,27,21,12).text=Pick("以左下角充电基座为中心，所在行为第 0 行。","Range starts at the station’s base tile (row 0).");
                TextAt(transform,"Help",9,-9,48,23,12).text=Pick("每站最多 3 只。在「储存」勾选清扫物品。","Up to 3 units. Choose items in Storage.");
            }
            RefreshList();
        }
        internal void Toggle(BionicLeash unit){
            if(post==null || unit==null || !isActiveAndEnabled)return;
            unit.Assign(unit.BoundTo(post)?null:post);
            RefreshList();
        }
        private void Update(){
            if(post!=null && Time.unscaledTime>=next)RefreshList();
        }
        private void RefreshList(){
            next=Time.unscaledTime+.75f;
            roster.Clear();
            int home=Grid.PosToCell(post.gameObject);
            if(!Grid.IsValidCell(home))return;
            foreach(var unit in BionicSlots.Active){
                if(unit==null || !unit.gameObject.activeInHierarchy)continue;
                int c=Grid.PosToCell(unit.gameObject);
                if(Grid.IsValidCell(c) && Grid.AreCellsInSameWorld(home,c))roster.Add(unit);
            }
            roster.Sort((a,b)=>a.GetInstanceID().CompareTo(b.GetInstanceID()));
            int count=0;
            for(int i=0;i<roster.Count;i++){
                var frame=roster[i];
                var pilot=frame.GetComponent<BionicLeash>();
                if(i>=rows.Count)rows.Add(MakeRow(i));
                var row=rows[i];
                row.gameObject.SetActive(true);
                row.unit=pilot;
                bool here=pilot.BoundTo(post);
                if(here)count++;
                bool locked=!here && !post.HasSpace;
                row.background.raycastTarget=!locked;
                row.nameLabel.text=STRINGS.UI.StripLinkFormatting(frame.gameObject.GetProperName());
                row.status.text=locked?Pick("已满","Full"):here?Pick("本站","Here"):pilot.Home==null?Pick("未分配","Free"):Pick("其他站","Other");
                row.background.color=locked?new Color(.78f,.78f,.8f):here?new Color(.83f,.93f,.91f):new Color(.96f,.96f,.98f);
                row.mark.gameObject.SetActive(here);
            }
            for(int i=roster.Count;i<rows.Count;i++){rows[i].unit=null;rows[i].gameObject.SetActive(false);}
            summary.text=roster.Count==0?Pick("本星球暂无仿生史莱姆","No units on this asteroid"):
                Pick("已分配 ","Assigned ")+count+" / "+BionicCharger.MaxUnits;
            layout.minHeight=layout.preferredHeight=75+roster.Count*35;
        }
        private RectTransform Rect(Transform parent,string id,float left,float right,float top,float height){
            var go=new GameObject(id,typeof(RectTransform));go.layer=gameObject.layer;
            var r=(RectTransform)go.transform;r.SetParent(parent,false);
            r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;
            r.offsetMin=new Vector2(left,-top-height);r.offsetMax=new Vector2(right,-top);
            return r;
        }
        private TextMeshProUGUI TextAt(Transform parent,string id,float l,float r,float y,float h,float size){
            var t=Rect(parent,id,l,r,y,h).gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null)t.font=font;
            t.fontSize=size;t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;
            t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Ellipsis;
            t.color=new Color(.2f,.19f,.24f);return t;
        }
        private BionicPostRow MakeRow(int i){
            var r=Rect(transform,"Unit"+i,5,-5,72+i*35,32);
            var row=r.gameObject.AddComponent<BionicPostRow>();row.owner=this;
            row.background=r.gameObject.AddComponent<Image>();
            var box=Rect(r,"Box",8,26,7,18);box.anchorMax=box.anchorMin;box.offsetMax=new Vector2(26,-7);
            row.box=box.gameObject.AddComponent<Image>();row.box.color=new Color(.3f,.33f,.41f);
            Rect(box,"Inside",2,-2,2,14).gameObject.AddComponent<Image>().raycastTarget=false;
            row.mark=Rect(box,"Checked",4,-4,4,10).gameObject.AddComponent<Image>();
            row.mark.color=new Color(.08f,.47f,.42f);row.mark.raycastTarget=false;
            row.nameLabel=TextAt(r,"Name",34,-65,0,32,14);
            row.status=TextAt(r,"Status",0,-8,0,32,12);row.status.alignment=TextAlignmentOptions.MidlineRight;
            return row;
        }
    }
}
