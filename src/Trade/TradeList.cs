using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed partial class TradeScreen
    {
        const int VisibleRows=4;
        ScrollRect list;
        RectTransform rows,viewport,rail;
        int listTab=-1,listGroup,listCount,listVisible;
        readonly int[] displayedOffers=new int[Offers];

        void BuildList()
        {
            var area=Box(transform,8,-8,0,1);
            Tint(area,Navy).raycastTarget=true;
            viewport=Box(area,0,0,0,1);
            viewport.gameObject.AddComponent<RectMask2D>();
            rows=Box(viewport,0,0,0,1);
            rows.pivot=new Vector2(.5f,1);
            rail=Box(area,-14,0,0,1,1,1);
            Tint(rail,Inky).raycastTarget=true;
            var handleArea=Box(rail,2,-2,2,1);
            handleArea.anchorMin=Vector2.zero;
            handleArea.offsetMin=new Vector2(2,2);
            var handle=Box(handleArea,0,0,0,1);
            handle.anchorMin=Vector2.zero;
            handle.offsetMin=handle.offsetMax=Vector2.zero;
            var thumb=Tint(handle,Mint);
            thumb.raycastTarget=true;
            var bar=rail.gameObject.AddComponent<Scrollbar>();
            bar.navigation=new Navigation{mode=Navigation.Mode.None};
            bar.direction=Scrollbar.Direction.BottomToTop;
            bar.handleRect=handle;
            bar.targetGraphic=thumb;
            list=area.gameObject.AddComponent<ScrollRect>();
            list.horizontal=false;
            list.vertical=true;
            list.movementType=ScrollRect.MovementType.Clamped;
            list.inertia=false;
            list.scrollSensitivity=58;
            list.viewport=viewport;
            list.content=rows;
            list.verticalScrollbar=bar;
        }

        // Only reset on an actual page/target change. The regular 250 ms refresh
        // must not pull the thumb back to the top while the player is browsing.
        // Use logical canvas units so UI scaling also reduces the number of visible rows.
        internal static int RowsForHeight(int top,int pitch,float canvasHeight)
        {
            if(!(canvasHeight>0))return VisibleRows;
            int available=(int)canvasHeight-180-top-FooterSpace;
            return System.Math.Max(1,System.Math.Min(VisibleRows,available/pitch));
        }
        int ArrangeList(int top,int count,int pitch)
        {
            int visible=RowsForHeight(top,pitch,rootCanvas!=null?rootCanvas.rect.height:0);
            int height=Mathf.Min(count,visible)*pitch;
            if(listTab==tab && listGroup==group && listCount==count && listVisible==visible)return height;
            listTab=tab;listGroup=group;listCount=count;listVisible=visible;
            bool overflow=count>visible;
            Position((RectTransform)list.transform,top,height);
            viewport.offsetMin=new Vector2(0,-height);
            viewport.offsetMax=new Vector2(overflow?-18:0,0);
            Position(rail,0,height);
            rail.gameObject.SetActive(overflow);
            list.enabled=overflow;
            int offset=Mathf.Max(0,selected-visible+1)*pitch;
            rows.sizeDelta=new Vector2(0,count*pitch);
            rows.anchoredPosition=new Vector2(0,offset);
            return height;
        }
        static string SwapName(string id)
        {
            var prefab=Assets.TryGetPrefab(id);
            return prefab==null?id:STRINGS.UI.StripLinkFormatting(prefab.GetProperName());
        }
        static string SlotName(int key)=>key==BarterBook.Seeds?Pick("种子","Seeds"):
            key==BarterBook.Materials?Pick("材料","Materials"):Pick("史莱姆蛋","Slime eggs");
        static string LockedOffer(int key)=>key==BarterBook.Eggs?
            Pick("收齐同阶晶体，或等到第 25 周期解锁初阶","Collect a tier or reach cycle 25 for starter eggs"):
            key==BarterBook.Materials?Pick("需解锁碎石机或金属精炼器","Research the Rock Crusher or Metal Refinery"):
                Pick("暂无可用种子","No eligible seeds");
        bool ShowOffer(Card c,int key,TradeAccount account,out string action)
        {
            bool done=!Available(displayDay,displayDay,account.Completed,key);
            var owner=account.Owner(key);
            bool held=owner!=null;
            int code=displayedOffers[key-1]=account.Code(key);
            var deal=held?owner.CurrentSwap:BarterBook.Get(key,code);
            bool ready=deal.Valid && BarterBook.Exists(deal.Give) && BarterBook.Exists(deal.Receive);
            c.name.text=(held && code==0?Pick("原订单","Prior deal"):SlotName(BarterBook.Category(key)))+" · "+PartnerName(Partner(displayDay,key));
            c.detail.rectTransform.offsetMin=new Vector2(57,-76);
            c.detail.rectTransform.offsetMax=new Vector2(-4,-26);
            c.price.text=done?Pick("已成交","Filled"):held?Pick("已接单","Claimed"):ready?"":Pick("未解锁","Locked");
            c.detail.text=done && !ready?Pick("本周期交易已完成","Completed this cycle"):
                code!=0 && !ready?Pick("当前存档缺少所需物品","Unavailable in this save"):LockedOffer(BarterBook.Category(key));
            if(ready){
                SetIcon(c,deal.Receive);
                string unit=deal.Pieces?"":" kg";
                c.detail.text=Pick("交出  ","Give  ")+SwapName(deal.Give)+" × "+deal.Amount+unit+
                    "\n"+Pick("换得  ","Get  ")+SwapName(deal.Receive)+" × "+deal.Reward+unit;
            }else{c.sprite=null;c.icon.enabled=false;}
            action=done || held || !ready?c.price.text:Pick("交换","Trade");
            return !done && !held && ready;
        }
    }
}
