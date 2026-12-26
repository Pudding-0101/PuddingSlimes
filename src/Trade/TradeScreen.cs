using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed partial class TradeScreen:SideScreenContent
    {
        static readonly Color Navy=new Color32(37,44,65,255),Panel=new Color32(49,58,81,255),
            Mint=new Color32(149,237,218,255),Inky=new Color32(24,47,57,255),Gold=new Color32(255,224,160,255),
            Muted=new Color32(192,204,225,255),Active=new Color32(41,76,87,255),Pill=new Color32(76,94,118,255);
        static readonly string[] Grades={"","Ⅰ","Ⅱ","Ⅲ"};
        class Choice
        {
            internal Button button;
            internal TextMeshProUGUI text;
            internal void Show(string value,bool selected,bool enabled=true)
            {
                button.interactable=enabled;
                button.image.color=enabled && selected?Mint:Panel;
                text.color=enabled && selected?Inky:enabled?Color.white:Muted;
                text.text=value;
            }
        }
        class Card
        {
            internal RectTransform root;
            internal TextMeshProUGUI name,detail,price;
            internal Image icon,marker,background;
            internal TradeArt coin;
            internal string sprite;
        }
        readonly Choice[] tabs=new Choice[3],groups=new Choice[4],grades=new Choice[2];
        readonly Image[] lines=new Image[3];
        readonly Card[] cards=new Card[WineCount];
        TradeStation target;
        TMP_FontAsset font;
        TextMeshProUGUI balance,hint,status,summary;
        Choice stop,once,again;
        LayoutElement sizing;
        RectTransform options,footer,actions;
        int tab=Sell,group,quantity=1,displayDay,selected;
        bool reserve;
        float refresh;
        public override string GetTitle()=>Pick("无限贸易站","Infinite Trading Post");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<TradeStation>()!=null;
        public override void ClearTarget(){EndQuantityEdit();target=null;}
        public override void SetTarget(GameObject go)
        {
            var next=go==null?null:go.GetComponent<TradeStation>();
            if(next==target && next!=null){Draw();return;}
            EndQuantityEdit();
            target=next;
            if(target==null)return;
            if(sizing==null)Build();
            tab=target.Kind==0?Sell:target.Kind;
            int pos=tab==Buy?ShelfPosition(target.Key):-1;
            SetQuantity(pos>=0?target.Lots:1);
            group=pos>=0?ShelfGroup(pos):tab==Sell?SaleGroup(target.Key):0;
            selected=pos>=0?pos-group*4:tab==Buy?0:SaleSlot(target.Key);
            reserve=tab==Sell && Reserve(target.Key);
            Draw();
        }
        void Update()
        {
            if(target!=null && Time.unscaledTime>=refresh){
                refresh=Time.unscaledTime+.25f;
                Draw();
            }
        }
        // Don't show a replacement product or new price on an outstanding pre-update purchase.
        bool OldPurchase=>tab==Buy && target.Kind==Buy && ShelfPosition(target.Key)<0;
        int Key(int slot)=>tab==Buy?(OldPurchase?target.Key:ShelfKey(group,slot)):
            tab==Barter?slot+1:SaleKey(group,slot,reserve);
        void Order(bool repeat)
        {
            if(target==null || !isActiveAndEnabled || target.Kind!=0)return;
            target.Request(tab,Key(selected),tab==Buy?quantity:1,repeat,displayDay);
            Draw();
        }
        void Build()
        {
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            sizing=gameObject.AddOrGet<LayoutElement>();
            sizing.flexibleWidth=1;
            var back=Box(transform,2,-2,0,1);
            back.anchorMin=Vector2.zero;
            back.offsetMin=new Vector2(2,0);
            Tint(back,Navy);
            var head=Box(transform,2,-2,0,47);
            head.gameObject.AddComponent<TradeArt>().raycastTarget=false;
            Coin(head,9,26,16,0);
            balance=Label(head,31,-24,0,47,16);
            balance.rectTransform.anchorMax=new Vector2(.5f,1);
            balance.color=Gold;
            summary=Label(head,24,-10,0,47,14);
            summary.rectTransform.anchorMin=new Vector2(.5f,1);
            summary.alignment=TextAlignmentOptions.MidlineRight;
            var mascot=Assets.TryGetPrefab("PuddingBlueSlime");
            if(mascot!=null){
                var icon=Def.GetUISprite(mascot);
                if(icon.first!=null){
                    var face=Tint(Box(head,-21,21,5,42,.5f,.5f),icon.second);
                    face.sprite=icon.first;face.preserveAspect=true;
                }
            }
            options=Box(transform,6,-6,87,60);
            for(int i=0;i<3;i++){
                int k=i;
                tabs[i]=Third(transform,k,49,()=>{
                    if(tab==k+1)return;
                    EndQuantityEdit();
                    tab=k+1;selected=group=0;reserve=false;Draw();
                });
                lines[i]=Tint(Box(tabs[i].button.transform,1,-1,26,2),Mint);
            }
            BuildQuantity();
            for(int i=0;i<groups.Length;i++){
                int k=i;
                groups[i]=MakeButton(Box(options,1,-1,0,27,i/4f,(i+1)/4f),()=>{group=k;selected=0;reserve=false;Draw();});
            }
            for(int i=0;i<2;i++){
                int k=i;
                grades[i]=MakeButton(Box(options,1,-1,31,27,i/2f,(i+1)/2f),()=>{reserve=k==1;Draw();});
            }
            hint=Label(transform,7,-7,80,23,12,true);
            hint.color=Muted;
            for(int i=0;i<cards.Length;i++){
                int k=i;
                var c=cards[i]=new Card();
                c.root=Box(transform,8,-8,0,44);
                MakeButton(c.root,()=>{selected=k;Draw();},false);
                c.background=c.root.GetComponent<Image>();
                c.marker=Tint(Box(c.root,0,3,0,44,0,0),Mint);
                c.icon=Tint(Box(c.root,7,43,4,36,0,0),Color.white);
                c.icon.preserveAspect=true;
                c.name=Label(c.root,49,-72,0,44,14);
                c.detail=Label(c.root,49,-4,22,20,12);
                c.detail.color=Muted;
                c.price=Label(c.root,-77,-28,0,44,16,false,1);
                c.price.color=Gold;c.price.alignment=TextAlignmentOptions.MidlineRight;
                c.coin=Coin(c.root,-24,-8,14,1);
            }
            actions=Box(transform,8,-8,0,35);
            once=MakeButton(Box(actions,0,-3,0,35,0,.5f),()=>Order(false));
            again=MakeButton(Box(actions,3,0,0,35,.5f,1),()=>Order(true));
            footer=Box(transform,8,-8,0,34);
            status=Label(footer,1,-77,0,34,12);
            status.color=Muted;
            stop=MakeButton(Box(footer,-70,0,2,29,1,1),()=>{if(target!=null){target.Cancel();Draw();}});
            stop.Show(Pick("停止","Stop"),true);
        }
        static Image Tint(RectTransform r,Color tint)
        {
            var img=r.gameObject.AddComponent<Image>();
            img.color=tint;img.raycastTarget=false;return img;
        }
        TradeArt Coin(Transform parent,int left,int right,int top,int anchor)
        {
            var c=Box(parent,left,right,top,16,anchor,anchor).gameObject.AddComponent<TradeArt>();
            c.coin=true;c.raycastTarget=false;return c;
        }
        static string PartnerName(int id)
        {
            switch(id){
                case 0:return Pick("青湾殖民地","Jade Bay");
                case 1:return Pick("赤砂殖民地","Red Sands");
                case 2:return Pick("白榆殖民地","White Elm");
                case 3:return Pick("暮星殖民地","Evenstar");
                case 4:return Pick("钟乳港殖民地","Cavern Port");
                default:return Pick("金穗殖民地","Goldfield");
            }
        }
        static string MaterialName(Product p)
        {
            var e=ElementLoader.FindElementByHash(TradeStation.Material(p));
            return e==null?p.Element:STRINGS.UI.StripLinkFormatting(e.name);
        }
        static string SaleName(int sku)
        {
            if(Wine(sku)){
                var w=WineSet.All[StyleIndex(sku)];
                return Pick(w.ZhTitle(Reserve(sku)),w.Title(Reserve(sku)));
            }
            if(Slurry(sku))return Grades[sku]+Pick(" 级精华原浆","  Slurry");
            int i=(sku-4)%4;
            return Pick(ValeGoods.GradesZh[i]+(sku>=8?"皇家结晶":"史莱姆结晶"),
                ValeGoods.GradesEn[i]+(sku>=8?" Royal":" Slime")+" Crystal");
        }
        void Draw()
        {
            if(target==null)return;
            var account=target.Account;
            if(account==null)return;
            displayDay=account.Day;
            bool free=target.Kind==0,buy=tab==Buy,sell=tab==Sell,wine=sell && group==3;
            balance.text=Pick($"贸易点  {account.Points:N0}",$"Credits  {account.Points:N0}");
            int left=0;
            for(int i=1;i<=Offers;i++)if(Available(displayDay,displayDay,account.Completed,i))left++;
            summary.text=Pick($"易货 {left}/3",$"Deals {left}/3");
            for(int i=0;i<3;i++){
                bool on=tab==i+1;
                tabs[i].text.text=i==0?Pick("出售","Sell"):i==1?Pick("点数商店","Shop"):Pick("以物易物","Barter");
                tabs[i].text.color=on?Mint:Muted;
                tabs[i].button.image.color=Navy;
                lines[i].enabled=on;
            }
            bool old=OldPurchase;
            options.gameObject.SetActive((buy && !old) || sell);
            int cols=sell?4:3;
            for(int i=0;i<groups.Length;i++){
                var g=groups[i];
                g.button.gameObject.SetActive(i<cols);
                if(i>=cols)continue;
                var r=(RectTransform)g.button.transform;
                r.anchorMin=new Vector2(i/(float)cols,1);
                r.anchorMax=new Vector2((i+1f)/cols,1);
                g.text.text=i==0?(sell?Pick("精华原浆","Slurry"):Pick("原料","Supplies")):
                    i==1?(sell?Pick("史莱姆结晶","Slime"):Pick("矿石","Ores")):
                    i==2?(sell?Pick("皇家结晶","Royal"):Pick("工业辅料","Industrial")):Pick("酒类","Wine");
                g.text.color=group==i?Color.white:Muted;
                g.button.image.color=group==i?Pill:Panel;
            }
            quantityRow.gameObject.SetActive(buy && !old);
            for(int i=0;i<2;i++){
                grades[i].button.gameObject.SetActive(wine);
                if(wine)grades[i].Show(i==0?Pick("普通酒","Standard"):Pick("珍品窖藏 · 50 周期","Reserve · 50 cycles"),reserve==(i==1));
            }
            if(wine && reserve)grades[1].button.image.color=Gold;
            int top=old?81:buy || wine?147:sell?116:81;
            int count=old?1:wine?WineCount:buy?ShelfCount(group):sell && group>0?4:3;
            selected=Mathf.Clamp(selected,0,count-1);
            Position(hint.rectTransform,top,23);
            hint.text=old?Pick("更新前的订单 · 保留原商品与原价","Existing order · Original item and price"):
                buy?QuantityHint(account.Points,Key(selected)):
                sell?(group==0 || wine?Pick("每份 10 kg · 左上液管或瓶装配送","10 kg per sale · Upper left pipe or bottles"):
                    Pick("每份 10 kg · 右上轨道或人工配送","10 kg per sale · Upper right rail or delivery")):
                Pick("每周期刷新 · 每单全星群限一次 · 钢和塑料仅易货","Once per cycle across all posts · Steel and plastic only here");
            top+=24;
            bool valid=false;
            string action=sell?Pick("出售一份","Sell once"):buy?Pick("购买","Buy"):Pick("交换","Trade");
            for(int i=0;i<cards.Length;i++){
                var c=cards[i];
                c.root.gameObject.SetActive(i<count);
                if(i>=count)continue;
                Position(c.root,top+i*48,44);
                bool on=i==selected;
                c.background.color=on?Active:Panel;
                c.marker.enabled=on;c.name.color=on?Mint:Color.white;
                c.detail.gameObject.SetActive(!sell);
                c.coin.gameObject.SetActive(tab!=Barter);
                c.name.rectTransform.offsetMin=new Vector2(49,sell?-44:-23);
                c.name.rectTransform.offsetMax=new Vector2(buy?-108:-74,0);
                c.price.rectTransform.offsetMin=new Vector2(buy?-108:-76,tab==Barter?-23:-44);
                c.price.rectTransform.offsetMax=new Vector2(tab==Barter?-6:-28,0);
                c.price.color=tab==Barter?Muted:Gold;
                int key=Key(i);
                if(sell){
                    SetIcon(c,TradeStation.Cargo(key));
                    var w=wine?WineSet.All[i]:null;
                    c.name.text=wine?Pick(w.Name,w.En):SaleName(key);
                    bool prior=target.Kind==Sell && target.Key==key && target.LegacyTerms;
                    c.price.text="+"+Value(key,prior);
                    if(on)valid=CanAfford(account.Points,Sell,key,1);
                }else if(buy){
                    var good=Purchase(key);
                    int qty=old?target.Lots:quantity;
                    bool locked=!old && !Unlocked(key,TradeStation.Researched);
                    SetIcon(c,good.Element);
                    c.name.text=MaterialName(good);
                    c.detail.text=qty>0?$"{(long)good.Kg*qty:N0} kg":"—";
                    c.price.text=qty>0?((long)good.Cost*qty).ToString("N0"):"—";
                    string unlock=null;
                    if(locked){
                        var db=Db.Get();
                        var item=db?.TechItems?.TryGet(good.Unlock);
                        var tech=item?.ParentTech ?? db?.Techs?.TryGetTechForTechItem(good.Unlock);
                        unlock=STRINGS.UI.StripLinkFormatting(item?.Name ?? good.Unlock);
                        string need=STRINGS.UI.StripLinkFormatting(tech?.Name ?? unlock);
                        c.name.color=Muted;
                        c.detail.text=Pick($"需研究「{need}」 · {unlock}",$"Requires {need} · {unlock}");
                    }
                    if(on){
                        valid=!old && !locked && CanAfford(account.Points,Buy,key,qty);
                        if(old)action=Pick("原订单 ×","Existing order ×")+qty;
                        else if(locked)action=Pick($"需解锁{unlock}",$"Unlock {unlock}");
                        else if(quantity<=0)action=Pick("请输入正整数","Enter a positive whole number");
                        else if(quantity>LotLimit(key))action=Pick("超出单笔上限","Order too large");
                        else if(!valid)action=Pick("贸易点不足","Not enough credits");
                    }
                }else{
                    var quote=Quote(displayDay,key);
                    SetIcon(c,quote.Element);
                    c.name.text=PartnerName(Partner(displayDay,key));
                    c.detail.text=$"{Grades[key]}"+Pick("级原浆"," Slurry")+$" 10 kg → {MaterialName(quote)} {quote.Kg} kg";
                    bool done=!Available(displayDay,displayDay,account.Completed,key);
                    bool held=account.Owner(key)!=null;
                    c.price.text=done?Pick("已成交","Filled"):held?Pick("已接单","Claimed"):"";
                    if(on){valid=!done && !held;if(!valid)action=c.price.text;}
                }
            }
            int y=top+count*48+3;
            Position(actions,y,35);
            again.button.gameObject.SetActive(sell);
            var onceRect=(RectTransform)once.button.transform;
            onceRect.anchorMax=new Vector2(sell ? .5f : 1f,1);
            onceRect.offsetMax=new Vector2(sell?-3:0,0);
            once.Show(action,true,free && valid);
            if(sell)again.Show(Pick("连续出售","Repeat sale"),false,free && valid);
            Position(footer,y+38,34);
            float height=y+74;
            if(sizing.preferredHeight!=height)sizing.minHeight=sizing.preferredHeight=height;
            stop.button.gameObject.SetActive(!free);
            status.rectTransform.offsetMax=new Vector2(free?-2:-74,0);
            if(free)status.text=Pick("等待交易  ·  贸易点由所有贸易站共享","Ready · All trading posts share credits");
            else {
                string job=target.Kind==Buy?MaterialName(Purchase(target.Key))+" ×"+target.Lots:
                    (target.Kind==Barter?Pick("易货 ","Trade "):target.Repeat?Pick("连续 ","Repeat "):"")+SaleName(target.Key);
                string route=!target.Connected?Pick("配送","Delivery"):Liquid(target.Key)?Pick("液管","Pipe"):Pick("轨道","Rail");
                string stage=!target.Ready?Pick("暂停","Paused"):target.Kind!=Buy && target.Deposited<LotKg?
                    $"{route} {target.Deposited:0.##}/10 kg":
                    Pick($"结算 {target.Percent}%",$"Processing {target.Percent}%");
                status.text=job+" · "+stage;
            }
        }
        static void SetIcon(Card c,string id)
        {
            if(c.sprite==id)return;
            c.sprite=id;
            var prefab=Assets.TryGetPrefab(id);
            c.icon.enabled=prefab!=null;
            if(prefab==null)return;
            var icon=Def.GetUISprite(prefab);
            c.icon.sprite=icon.first;
            c.icon.color=icon.second;
            c.icon.enabled=icon.first!=null;
        }
        static void Position(RectTransform r,int top,int h)
        {
            if(r.offsetMax.y==-top)return;
            r.offsetMin=new Vector2(r.offsetMin.x,-top-h);
            r.offsetMax=new Vector2(r.offsetMax.x,-top);
        }
        Choice Third(Transform parent,int n,int y,UnityAction action)
            =>MakeButton(Box(parent,3,-3,y,28,n/3f,(n+1)/3f),action);
        Choice MakeButton(RectTransform r,UnityAction action,bool label=true)
        {
            var img=r.gameObject.AddComponent<Image>();
            var b=r.gameObject.AddComponent<Button>();
            b.targetGraphic=img;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(action);
            return new Choice{button=b,text=label?Label(r,2,-2,0,r.sizeDelta.y,14,true):null};
        }
        RectTransform Box(Transform p,float left,float right,float top,float h,float min=0,float max=1)
        {
            var obj=new GameObject("Trade",typeof(RectTransform));
            obj.layer=gameObject.layer;
            var r=(RectTransform)obj.transform;
            r.SetParent(p,false);
            r.anchorMin=new Vector2(min,1);r.anchorMax=new Vector2(max,1);
            r.offsetMin=new Vector2(left,-top-h);r.offsetMax=new Vector2(right,-top);
            return r;
        }
        TextMeshProUGUI Label(Transform p,float left,float right,float top,float h,int size,bool center=false,int side=0)
        {
            var t=Box(p,left,right,top,h,side).gameObject.AddComponent<TextMeshProUGUI>();
            if(font!=null)t.font=font;
            t.color=Color.white;t.raycastTarget=false;
            t.enableAutoSizing=true;t.fontSizeMin=10;t.fontSizeMax=size;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.overflowMode=TextOverflowModes.Ellipsis;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            return t;
        }
    }
}
