using System;
using System.Collections.Generic;
using System.Globalization;
using Database;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class BottledCluster
    {
        internal const string Id="PuddingBottledCluster";
        // A dedicated order key, outside the material SKU and sale ranges.
        internal const int Key=888, Category=3, Cost=888888;
        internal const int Decor=120, Radius=8;
        internal static string Price=>Cost.ToString("N0",CultureInfo.InvariantCulture);
        internal static string Title=>Pick("瓶中星群","A Cluster in a Bottle");
        internal static string Blurb=>Pick("现在，整个星群都属于你了！附赠展示底座，实际尺寸以收到的商品为准。",
            "The whole cluster is yours! Display base included. Actual size may vary.");
        internal static string Offer=>SlimeText.Fmt("在无限贸易站的「点数商店」中选择「典藏」，花费 {0} 贸易点购买。全星群限购一件，不能回售。",
                                          "Buy one for {0} credits under Shop → Collection at an Infinite Trading Post. One per cluster. No resale.",Price);
        internal static string Display=>Pick("装饰度 +120，半径 8 格。放上展示台后，藏品为展示台提供 +240 装饰度和 10 格半径加成。仔细看，小皇冠又飘起来了。",
            "Provides +120 Decor within 8 tiles. When displayed, it adds +240 Decor and 10 tiles of radius to the pedestal. Watch that little crown float!");
        internal static GameObject Create()
        {
            var go=EntityTemplates.CreateLooseEntity(Id,Title,Blurb+"\n\n"+Display,1f,true,
                Assets.GetAnim("pudding_item_bottledcluster_kanim"),"object",Grid.SceneLayer.Ore,
                EntityTemplates.CollisionShape.RECTANGLE,.69f,.74f,true);
            go.AddTag(GameTags.Ornament);
            go.AddTag(GameTags.PedestalDisplayable);
            go.GetComponent<Pickupable>().absorbable=false;
            // ItemPedestal applies 2 * Decor and Radius + 2, and removes both on pickup.
            go.AddOrGet<DecorProvider>().SetValues(new EffectorValues{amount=Decor,radius=Radius});
            go.AddOrGet<ClusterExhibit>();
            return go;
        }
    }

    [SkipSaveFileSerialization]
    public sealed class ClusterExhibit : KMonoBehaviour,ISim200ms
    {
        Pickupable pickup;
        KBatchedAnimController anim;
        OrnamentReceptacle display;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            pickup=GetComponent<Pickupable>();
            anim=GetComponent<KBatchedAnimController>();
            Sim200ms(0);
        }
        public void Sim200ms(float dt)
        {
            if(pickup==null || anim==null)return;
            var storage=pickup.storage;
            var stand=storage==null?null:storage.GetComponent<OrnamentReceptacle>();
            if(stand!=null && stand.Occupant!=gameObject)stand=null;
            if(ReferenceEquals(stand,display))return;
            display=stand;
            if(stand==null)anim.Play("object",KAnim.PlayMode.Loop);
            else{
                anim.Play("display_pre",KAnim.PlayMode.Once);
                anim.Queue("display_loop",KAnim.PlayMode.Loop);
            }
        }
    }

    internal sealed class ClusterReceipt : ColonyAchievementRequirement
    {
        internal const string Id="PuddingGoalBottledCluster";
        internal static string Title=>Pick("买下整个宇宙！","Buy the Whole Universe!");
        internal static string Task=>SlimeText.Fmt("在无限贸易站花费 {0} 贸易点购买「瓶中星群」。",
                                         "Spend {0} credits on A Cluster in a Bottle at an Infinite Trading Post.",BottledCluster.Price);
        internal static string Caption=>Pick("复制人买下了整个星群。搬回家只用了一趟。",
            "The Duplicants bought an entire cluster. They carried it home in one trip.");
        public override bool Success()=>SaveGame.Instance!=null &&
            SaveGame.Instance.GetComponent<TradeAccount>()?.ClusterBought==true;
        public override string GetProgress(bool complete)=>complete?Caption:Task;
        internal static void Register(Db db)
        {
            SlimeAchievements.Cards[Id]=new SlimeAchievements.Card(major:true);
            if(db.ColonyAchievements.TryGet(Id)!=null)return;
            StationIcons.Get(Id);
            db.ColonyAchievements.Add(new ColonyAchievement(Id,string.Empty,Title,Task,false,
                new List<ColonyAchievementRequirement>{new ClusterReceipt()},icon:Id,requiredDlcIds:DlcManager.EXPANSION1));
        }
    }
}
