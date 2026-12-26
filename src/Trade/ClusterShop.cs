using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed partial class TradeScreen
    {
        ConfirmDialogScreen clusterDialog;
        RectTransform exhibit;
        Image bottle;
        TextMeshProUGUI plaque;
        bool Collection=>tab==Buy && !OldPurchase && group==BottledCluster.Category;
        void BuildExhibit()
        {
            exhibit=Box(transform,8,-8,161,158);
            Tint(exhibit,Panel);
            Tint(Box(exhibit,0,3,0,158,0,0),Gold);
            bottle=Tint(Box(exhibit,7,104,6,100,0,0),Color.white);
            bottle.preserveAspect=true;
            var title=Label(exhibit,108,-6,5,30,20);
            title.text=BottledCluster.Title;title.color=Mint;
            var price=Label(exhibit,108,-6,36,26,19);
            price.text=BottledCluster.Price+Pick(" 贸易点"," credits");price.color=Gold;
            var decor=Label(exhibit,108,-6,65,21,14);
            decor.text=Pick("装饰度 +120  ·  半径 8 格","+120 Decor  ·  8 tiles");
            var bonus=Label(exhibit,108,-6,86,20,14);
            bonus.text=Pick("展示台加成 +240  ·  半径 +10 格","Pedestal +240  ·  Radius +10");bonus.color=Muted;
            plaque=Label(exhibit,8,-8,110,21,15,true);plaque.color=Gold;
            var flavor=Label(exhibit,5,-5,132,21,14,true);
            flavor.text=Pick("含展示底座。实际尺寸以收到的商品为准。","Base included. Actual size may vary.");
            flavor.color=Muted;
            exhibit.gameObject.SetActive(false);
        }
        bool ShowExhibit(TradeAccount account,out string action)
        {
            var prefab=Assets.TryGetPrefab(BottledCluster.Id);
            if(prefab!=null && bottle.sprite==null){
                var icon=Def.GetUISprite(prefab);
                bottle.sprite=icon.first;
                bottle.color=icon.second;
            }
            bottle.enabled=bottle.sprite!=null;
            int missing=Math.Max(0,BottledCluster.Cost-account.Points);
            plaque.text=account.ClusterBought ? Pick("已售罄  ·  编号 0001","Sold out  ·  No. 0001"):
                missing>0 ? Pick($"还差 {missing:N0} 贸易点",$"{missing:N0} credits short"):
                Pick($"购买后余额 {account.Points-BottledCluster.Cost:N0} 点",$"Balance after purchase: {account.Points-BottledCluster.Cost:N0}");
            action=account.ClusterBought ? Pick("已购入","Purchased"):
                prefab==null?Pick("物品不可用","Unavailable"):
                missing>0?Pick("贸易点不足","Not enough credits"):Pick("购买一件…","Buy one…");
            return prefab!=null && account.CanBuyCluster && clusterDialog==null;
        }
        void ConfirmCluster()
        {
            var station=target;
            var account=station.Account;
            if(account==null || !account.CanBuyCluster || clusterDialog!=null)return;
            int before=account.Points;
            var screens=GameScreenManager.Instance;
            clusterDialog=(ConfirmDialogScreen)screens.StartScreen(
                ScreenPrefabs.Instance.ConfirmDialogScreen.gameObject,screens.ssOverlayCanvas);
            var dialog=clusterDialog;
            string price=BottledCluster.Price;
            dialog.PopupConfirmDialog(
                Pick($"购买「瓶中星群」一件？\n\n价格 {price} 贸易点\n交付后余额 {before-BottledCluster.Cost:N0} 贸易点\n\n全星群限购一件，不可回售。交付成功后扣款。",
                    $"Buy A Cluster in a Bottle?\n\nPrice: {price} credits\nBalance after delivery: {before-BottledCluster.Cost:N0} credits\n\nOne per cluster. No resale. Payment on delivery."),
                ()=>{
                    if(this==null || !ReferenceEquals(clusterDialog,dialog))return;
                    clusterDialog=null;
                    if(station!=null && target==station && isActiveAndEnabled && Collection)
                        station.RequestCluster(before);
                    Draw();
                },
                ()=>{if(this!=null && ReferenceEquals(clusterDialog,dialog)){clusterDialog=null;Draw();}},
                title_text:Pick("确认购买典藏","Confirm purchase"),
                confirm_text:Pick("确认购买","Confirm purchase"),cancel_text:Pick("取消","Cancel"));
        }
    }
}
