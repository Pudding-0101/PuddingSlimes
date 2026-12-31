using System.Collections.Generic;
using Klei.AI;
using UnityEngine;
using V=Pudding.Slimes.ValeRules;

namespace Pudding.Slimes
{
    // Affect this plant only. Leave the crop's maturity, seed rolls, temperature
    // checks, other wilt causes and harvest state to the native plant components.
    public sealed class BerryLight : KMonoBehaviour, ISim200ms
    {
        Growing growing;
        WiltCondition wilt;
        KBatchedAnimController anim;
        StandardCropPlant crop;
        ManualDeliveryKG nutrientDelivery;
        float? openWidth;
        AttributeInstance rate,usage;
        AttributeModifier slower,irrigation;
        bool? bright;
        bool wild,manualWilt;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            growing=GetComponent<Growing>();
            wilt=GetComponent<WiltCondition>();
            crop=GetComponent<StandardCropPlant>();
            anim=GetComponent<KBatchedAnimController>();
            rate=Db.Get().Amounts.Maturity.Lookup(gameObject).deltaAttribute;
            usage=Db.Get().PlantAttributes.FertilizerUsageMod.Lookup(gameObject);
            growing.CustomGrowStallCondition_IsStalled=TooBright;
            var nutrient=TagManager.Create(V.Nutrient);
            foreach(var delivery in GetComponents<ManualDeliveryKG>())
                if(delivery.RequestedItemTag==nutrient){nutrientDelivery=delivery;break;}
            Subscribe((int)GameHashes.Uprooted,Disconnect);
        }
        // The plot's storage survives the plant. Aborting the current fetch alone
        // leaves its storage listener able to submit another 10 kg request.
        void Disconnect(object _)
        {
            if(nutrientDelivery?.DebugStorage!=null)nutrientDelivery.SetStorage(null);
        }
        static V.Light Read(GameObject go)
        {
            int cell=Grid.PosToCell(go);
            return Grid.IsWorldValidCell(cell)?V.Lighting(Grid.LightIntensity[cell],V.WiltAt500):V.Light.Undecided;
        }
        static bool TooBright(GameObject go)=>Read(go)==V.Light.Wilt;
        void Clear()
        {
            if(slower!=null){rate.Remove(slower);slower=null;}
            if(irrigation!=null){usage.Remove(irrigation);irrigation=null;}
        }
        protected override void OnCleanUp()
        {
            Disconnect(null);
            Clear();
            base.OnCleanUp();
        }
        void FoldLeaves(bool fold)
        {
            if(fold==openWidth.HasValue)return;
            if(fold){
                openWidth=anim.animWidth;
                anim.animWidth=openWidth.Value*.85f;
            }else{
                anim.animWidth=openWidth.Value;
                openWidth=null;
            }
            anim.SetDirty();
        }
        public void Sim200ms(float dt)
        {
            if(!anim || !growing || !crop || !wilt)return;
            var light=Read(gameObject);
            if(light==V.Light.Undecided)return;
            bool high=light==V.Light.Wilt;
            if(bright!=high){
                Clear();
                bright=high;
                gameObject.Trigger((int)(high?GameHashes.IlluminationDiscomfort:GameHashes.IlluminationComfort));
                gameObject.Trigger((int)(high?GameHashes.CropSleep:GameHashes.CropWakeUp));
            }
            bool shaded=light==V.Light.Shade && !wilt.IsWilting() && !growing.ReachedNextHarvest();
            bool isWild=growing.IsWildPlanted();
            if(!shaded || isWild!=wild || !growing.IsGrowing())Clear();
            if(shaded && slower==null && growing.IsGrowing()){
                wild=isWild;
                string reason=SlimeText.Pick("叶片收缩","Folded leaves");
                float basis=wild?growing.WILD_GROWTH_RATE:growing.GROWTH_RATE;
                slower=new AttributeModifier(Db.Get().Amounts.Maturity.deltaAttribute.Id,
                    basis*(V.GrowthFactor(light)-1f),reason);
                rate.Add(slower);
                if(!wild && usage!=null && V.ShadeKg.Value!=V.NormalKg){
                    irrigation=new AttributeModifier(Db.Get().PlantAttributes.FertilizerUsageMod.Id,
                        V.ShadeKg.Value/V.NormalKg-1f,reason);
                    usage.Add(irrigation);
                }
            }
            string clip=anim.CurrentAnim?.name;
            // A custom growth stall can precede the native wilt notification.
            // Show it immediately but never replace harvest or another source of wilt.
            crop.preventGrowPositionUpdate=high;
            if(high && (clip=="grow" || clip=="shade")){
                FoldLeaves(false);
                anim.Play(StandardCropPlant.GetWiltAnimFromAnimSet(crop.anims,growing.PercentOfCurrentHarvest()),
                    KAnim.PlayMode.Once);
                manualWilt=true;
                return;
            }
            if(manualWilt && !high && !wilt.IsWilting()){
                manualWilt=false;
                if(clip=="wilt1" || clip=="wilt2" || clip=="wilt3"){
                    anim.Play("grow",KAnim.PlayMode.Paused);
                    crop.RefreshPositionPercent();
                    clip="grow";
                }
            }
            // The old shade loop depicts a full bush at every frame. Resume the
            // native growth timeline even for a save made in that loop.
            if(clip=="shade"){
                anim.Play("grow",KAnim.PlayMode.Paused);
                crop.RefreshPositionPercent();
                clip="grow";
            }
            FoldLeaves(shaded && clip=="grow");
        }
    }

    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    public sealed class DewbellBloom : KMonoBehaviour, ISim1000ms
    {
        internal static EffectorValues Decor(bool bloom)=>new EffectorValues{
            amount=(bloom?V.BloomDecor:V.BellDecor).Value,radius=V.DecorRadius.Value};
        KBatchedAnimController anim;
        DecorProvider decor;
        WiltCondition wilt;
        bool open;
        [KSerialization.Serialize] float left;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim=GetComponent<KBatchedAnimController>();
            decor=GetComponent<DecorProvider>();
            wilt=GetComponent<WiltCondition>();
        }
        static bool Near(int a,int b)
        {
            return Grid.IsWorldValidCell(b) && Grid.WorldIdx[a]==Grid.WorldIdx[b] &&
                Grid.GetCellDistance(a,b)<=V.TriggerRadius.Value;
        }
        static bool Nearby(int cell)
        {
            foreach(var brain in Components.Brains.Items){
                if(!brain || !brain.gameObject.activeInHierarchy || !Near(cell,Grid.PosToCell(brain.gameObject)))continue;
                GameObject actor=brain.gameObject;
                if(actor.HasTag(SlimeFactory.Marker) && !actor.HasTag(GameTags.Stored) &&
                    !actor.HasTag(GameTags.Dead) && !actor.HasTag(GameTags.Dying))return true;
            }
            foreach(var stone in ValeCarving.Live)
                if(stone && stone.Complete && Near(cell,Grid.PosToCell(stone.gameObject)))return true;
            return false;
        }
        public void Sim1000ms(float dt)
        {
            if(!anim || !decor || !wilt)return;
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsWorldValidCell(cell))return;
            string clip=anim.CurrentAnim?.name;
            if(wilt.IsWilting() || clip=="wilt1"){
                open=false;left=0;return; // PrickleGrass owns wilt and recovery.
            }
            if(clip!="idle" && clip!="bloom" && clip!="bloom_pre" && clip!="bloom_pst")return;
            bool next=V.Bloom(Nearby(cell),false,dt,V.CloseDelaySeconds.Value,ref left);
            if(next==open && (open?clip!="idle":clip!="bloom"))return;
            open=next;
            decor.SetValues(Decor(open));
            decor.Refresh();
            anim.Play(open?"bloom_pre":"bloom_pst",KAnim.PlayMode.Once);
            anim.Queue(open?"bloom":"idle",KAnim.PlayMode.Loop);
        }
    }

    public sealed class ValeCarving : KMonoBehaviour
    {
        internal static readonly HashSet<ValeCarving> Live=new HashSet<ValeCarving>();
        Sculpture sculpture;
        internal bool Complete=>sculpture && V.Finished(sculpture.CurrentStage);
        protected override void OnSpawn(){base.OnSpawn();sculpture=GetComponent<Sculpture>();Live.Add(this);}
        protected override void OnCleanUp(){Live.Remove(this);base.OnCleanUp();}
    }
}
