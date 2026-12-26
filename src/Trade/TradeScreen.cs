using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed class TradeScreen:SideScreenContent
    {
        static readonly Color Ink=new Color32(54,53,67,255), Plum=new Color32(140,59,95,255),
            Pale=new Color32(226,226,233,255),Teal=new Color32(41,108,103,255);
        static readonly string[] Grades={"","Ⅰ","Ⅱ","Ⅲ"};
        static readonly int[] Quantities={1,5,10};
        class Choice
        {
            internal Button button;
            internal TextMeshProUGUI text;
            internal void Show(string value,bool selected,bool enabled=true)
            {
                button.interactable=enabled;
                button.image.color=enabled && selected?Plum:Pale;
                text.color=enabled && selected?Color.white:Ink;
                text.text=value;
            }
        }
        class Card
        {
            internal RectTransform root;
            internal TextMeshProUGUI name,detail;
            internal Image icon;
            internal string sprite;
            internal Choice once,repeat;
        }
        readonly Choice[] tabs=new Choice[3],groups=new Choice[3],amounts=new Choice[3];
        readonly Card[] cards=new Card[4];
        TradeStation target;
        TMP_FontAsset font;
        TextMeshProUGUI balance,hint,status,summary;
        Choice stop;
        LayoutElement sizing;
        RectTransform options,footer;
        int tab=Sell,group,quantity=1,displayDay;
        float refresh;
        public override string GetTitle()=>Pick("无限贸易站","Infinite Trading Post");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<TradeStation>()!=null;
        public override void ClearTarget()=>target=null;
        public override void SetTarget(GameObject go)
        {
            target=go==null?null:go.GetComponent<TradeStation>();
            if(target==null)return;
            if(sizing==null)Build();
            tab=target.Kind==0?Sell:target.Kind;
            quantity=tab==Buy?target.Lots:1;
            group=tab==Buy?target.Key/4:tab==Sell && Crystal(target.Key)?target.Key/4:0;
            Draw();
        }
        void Update()
        {
            if(target!=null && Time.unscaledTime>=refresh){
                refresh=Time.unscaledTime+.25f;
                Draw();
            }
        }
        void Order(int slot,bool repeat)
        {
            if(target==null || !isActiveAndEnabled)return;
            int sku=tab==Buy || tab==Sell && group>0?group*4+slot:slot+1;
            target.Request(tab,sku,tab==Buy?quantity:1,repeat,displayDay);
            Draw();
        }
        void Build()
        {
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            sizing=gameObject.AddOrGet<LayoutElement>();
            sizing.flexibleWidth=1;
            var head=Box(transform,5,-5,4,32);
            head.gameObject.AddComponent<Image>().color=Teal;
            balance=Label(head,8,-66,0,32,16);
            summary=Label(head,-78,-4,0,32,13,true,1);
            balance.color=summary.color=Color.white;
            options=Box(transform,4,-4,73,62);
            for(int i=0;i<3;i++){
                int k=i;
                tabs[i]=Third(transform,k,39,()=>{tab=k+1;group=0;quantity=1;Draw();});
                groups[i]=Third(options,k,0,()=>{group=k;Draw();});
                amounts[i]=Third(options,k,30,()=>{quantity=Quantities[k];Draw();});
            }
            hint=Label(transform,6,-6,72,25,13,true);
            for(int i=0;i<cards.Length;i++){
                int k=i;
                var c=cards[i]=new Card();
                c.root=Box(transform,5,-5,0,52);
                c.root.gameObject.AddComponent<Image>().color=i%2==0?
                    new Color32(250,250,252,255):new Color32(239,239,244,255);
                c.icon=Box(c.root,5,41,8,36,0,0).gameObject.AddComponent<Image>();
                c.icon.preserveAspect=true;
                c.icon.raycastTarget=false;
                c.name=Label(c.root,46,-81,2,24,15);
                c.detail=Label(c.root,46,-81,25,24,13);
                c.once=MakeButton(Box(c.root,-77,-5,7,38,1,1),()=>Order(k,false));
                c.repeat=MakeButton(Box(c.root,-74,-5,7,38,1,1),()=>Order(k,true));
            }
            footer=Box(transform,5,-5,0,45);
            footer.gameObject.AddComponent<Image>().color=new Color32(58,62,80,255);
            status=Label(footer,6,-78,0,45,13);
            status.color=Color.white;
            stop=MakeButton(Box(footer,-74,-5,7,31,1,1),()=>{if(target!=null){target.Cancel();Draw();}});
            stop.Show(Pick("取消","Cancel"),false);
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
            if(Liquid(sku))return Grades[sku]+Pick(" 级精华原浆","  Slurry");
            int i=(sku-4)%4;
            return Pick(ValeGoods.GradesZh[i]+(sku>=8?"皇家结晶":"史莱姆结晶"),
                ValeGoods.GradesEn[i]+(sku>=8?" Royal":" Slime")+" Crystal");
        }
        void Draw()
        {
            var account=target.Account;
            if(account==null)return;
            displayDay=account.Day;
            bool free=target.Kind==0,buy=tab==Buy,sell=tab==Sell;
            balance.text=Pick($"贸易点  {account.Points:N0}",$"Credits  {account.Points:N0}");
            int left=0;
            for(int i=1;i<=Offers;i++)if(Available(displayDay,displayDay,account.Completed,i))left++;
            summary.text=Pick($"易货 {left}/3",$"Deals {left}/3");
            tabs[0].Show(Pick("出售","Sell"),sell);
            tabs[1].Show(Pick("点数商店","Shop"),buy);
            tabs[2].Show(Pick("以物易物","Barter"),tab==Barter);
            options.gameObject.SetActive(buy || sell);
            groups[0].Show(sell?Pick("精华原浆","Slurry"):Pick("原料","Supplies"),group==0);
            groups[1].Show(sell?Pick("史莱姆结晶","Slime Crystals"):Pick("矿石","Ores"),group==1);
            groups[2].Show(sell?Pick("皇家结晶","Royal Crystals"):Pick("工业品","Industrial"),group==2);
            for(int i=0;i<3;i++){
                amounts[i].button.gameObject.SetActive(buy);
                if(buy)amounts[i].Show("× "+Quantities[i],quantity==Quantities[i]);
            }
            Position(hint.rectTransform,buy?134:sell?103:71,24);
            hint.text=buy?Pick("不限次数 · 下方显示总重量与总价","Unlimited stock · Total weight and price"):
                sell?(group==0?Pick("每份 10 kg · 左上液管或瓶装配送","10 kg per sale · Upper left pipe or bottles"):
                    Pick("每份 10 kg · 右上轨道或人工配送","10 kg per sale · Upper right rail or delivery")):
                Pick("每周期更新 · 每份全星群限成交一次","New each cycle · Once per offer across all posts");
            int count=buy || sell && group>0?4:3;
            int top=buy?160:sell?129:97;
            for(int i=0;i<cards.Length;i++){
                var c=cards[i];
                c.root.gameObject.SetActive(i<count);
                if(i>=count)continue;
                Position(c.root,top+i*54,52);
                c.repeat.button.gameObject.SetActive(sell);
                var b=c.once.button.GetComponent<RectTransform>();
                b.offsetMin=new Vector2(sell?-145:-77,-45);
                b.offsetMax=new Vector2(sell?-78:-5,-7);
                float edge=sell?-148:-80;
                c.name.rectTransform.offsetMax=new Vector2(edge,-2);
                c.detail.rectTransform.offsetMax=new Vector2(edge,-25);
                int grade=i+1;
                if(sell){
                    if(group>0)grade=group*4+i;
                    SetIcon(c,TradeStation.Cargo(grade));
                    c.name.text=SaleName(grade);
                    c.detail.text=Pick($"+{Value(grade)} 贸易点",$"+{Value(grade)} credits");
                    bool ok=free && CanAfford(account.Points,Sell,grade,1);
                    c.once.Show(Pick("出售","Sell"),true,ok);
                    c.repeat.Show(Pick("连续","Repeat"),false,ok);
                }else if(buy){
                    int j=group*4+i;
                    var good=Store[j];
                    SetIcon(c,good.Element);
                    c.name.text=MaterialName(good);
                    c.detail.text=$"{good.Kg*quantity} kg  ·  {good.Cost*quantity} "+Pick("点","credits");
                    c.once.Show(Pick("购买","Buy"),true,free && CanAfford(account.Points,Buy,j,quantity));
                }else{
                    var quote=Quote(displayDay,grade);
                    SetIcon(c,quote.Element);
                    c.name.text=PartnerName(Partner(displayDay,grade));
                    c.detail.text=$"{Grades[grade]}"+Pick("级原浆"," Slurry")+$" 10 kg → {MaterialName(quote)} {quote.Kg} kg";
                    bool done=!Available(displayDay,displayDay,account.Completed,grade);
                    bool held=account.Owner(grade)!=null;
                    c.once.Show(done?Pick("已成交","Filled"):held?Pick("已接单","Claimed"):Pick("交换","Trade"),true,free && !done && !held);
                }
            }
            int y=top+count*54+3;
            Position(footer,y,45);
            float height=y+50;
            if(sizing.preferredHeight!=height)sizing.minHeight=sizing.preferredHeight=height;
            stop.button.gameObject.SetActive(!free);
            status.rectTransform.offsetMax=new Vector2(free?-5:-78,0);
            if(free)status.text=Pick("等待交易  ·  贸易点由所有贸易站共享","Ready · All trading posts share credits");
            else {
                string job=target.Kind==Buy?MaterialName(Store[target.Key])+" ×"+target.Lots:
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
        Choice MakeButton(RectTransform r,UnityAction action)
        {
            var img=r.gameObject.AddComponent<Image>();
            var b=r.gameObject.AddComponent<Button>();
            b.targetGraphic=img;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(action);
            return new Choice{button=b,text=Label(r,2,-2,0,r.sizeDelta.y,14,true)};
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
            t.color=Ink;t.raycastTarget=false;
            t.enableAutoSizing=true;t.fontSizeMin=10;t.fontSizeMax=size;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.overflowMode=TextOverflowModes.Ellipsis;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            return t;
        }
    }
}
