using KSerialization;
using UnityEngine;
using L = Pudding.Slimes.LemonRules;

namespace Pudding.Slimes
{
    // DigTool dispatches to IDigActionEntity on the individual plant cell.
    // Keep the vanilla Uproot work order. Both Workers and BionicJobs finish it via Uproot().
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class LemonBranchCut : Uprootable, IDigActionEntity, ISim1000ms
    {
        [Serialize] private bool picked;
        [Serialize] private bool digRequested;
        [Serialize] private bool removed;
        [Serialize] private bool restoreRipe;
        private string prefix;
        private Growing growing;
        private Harvestable crop;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            showUserMenuButtons=false;
        }
        protected override void OnSpawn()
        {
            growing=GetComponent<Growing>();
            crop=GetComponent<Harvestable>();
            showUserMenuButtons=false;
            base.OnSpawn();
            Subscribe((int)GameHashes.Harvest,OnPicked);
            Subscribe((int)GameHashes.Uprooted,OnRemoved);
            if(!IsMarkedForUproot) digRequested=false;
        }
        internal void Bind(string branchPrefix)
        {
            prefix=branchPrefix;
            var plant=GetComponent<StandardCropPlant>();
            plant.anims=LemonPlant.Clips(prefix,picked);
            var view=GetComponent<KBatchedAnimController>();
            if(GetComponent<Harvestable>().CanBeHarvested)
                view.Play(plant.anims.idle_full,KAnim.PlayMode.Loop);
            else {
                view.Play(plant.anims.grow,KAnim.PlayMode.Paused);
                plant.RefreshPositionPercent();
            }
        }
        private void OnPicked(object data)
        {
            if(removed || prefix==null || !(data is Harvestable)) return;
            // Native Crop owns the fruit drop. Subsequent growth keeps the existing bough.
            picked=true;
            restoreRipe=false;
            GetComponent<StandardCropPlant>().anims.grow=prefix+"regrow";
        }
        private bool Attached()
        {
            var branch=gameObject.GetSMI<PlantBranch.Instance>();
            return branch!=null && branch.HasTrunk && !branch.trunk.IsUprooted &&
                !gameObject.HasTag(GameTags.Uprooted) && prefix!=null;
        }
        private void PausePicking()
        {
            if(crop==null || !crop.CanBeHarvested) return;
            restoreRipe=true;
            crop.SetCanBeHarvested(false);
            if(crop.HasChore()) crop.ForceCancelHarvest(true);
            var designation=GetComponent<HarvestDesignatable>();
            if(designation!=null) designation.MarkedForHarvest=false;
        }
        void IDigActionEntity.MarkForDig(bool instantOnDebug)
        {
            if(!CanUproot() || removed || !Attached() || IsMarkedForUproot) return;
            digRequested=true;
            PausePicking();
            MarkForUproot(instantOnDebug);
        }
        void IDigActionEntity.Dig()
        {
            if(!CanUproot() || removed || !Attached()) return;
            digRequested=true;
            Uproot();
        }
        public void Sim1000ms(float dt)
        {
            if(removed || (!digRequested && !restoreRipe)) return;
            if(IsMarkedForUproot && digRequested) {
                // A nearly ripe branch can finish growing while waiting for a worker.
                PausePicking();
                return;
            }
            digRequested=false;
            if(!restoreRipe || !Attached()) return;
            restoreRipe=false;
            if(growing.ReachedNextHarvest() && !crop.CanBeHarvested) crop.SetCanBeHarvested(true);
        }
        private void OnRemoved(object data)
        {
            // Losing the trunk, uprooting and death are never a second wood payout.
            removed=true;
            digRequested=restoreRipe=false;
            PausePicking();
        }
        public override void Uproot()
        {
            if(removed || uprootComplete) return;
            bool byDig=digRequested && Attached();
            bool wood=byDig && L.IsWood(picked,growing.PercentOfCurrentHarvest());
            var pos=transform.GetPosition();
            float temperature=GetComponent<PrimaryElement>().Temperature;
            var origin=byDig?gameObject.GetSMI<PlantBranch.Instance>().trunk.transform.GetPosition():pos;
            // Close the transaction before native callbacks, including nested Uprooted events.
            removed=true;
            digRequested=false;
            PausePicking();
            base.Uproot();
            if(wood) Goods.Drop(WoodLogConfig.ID,pos,L.WoodKg,temperature);
            if(!byDig) return;
            var fx=FXHelpers.CreateEffect(L.Bank,wood?origin:pos,layer:Grid.SceneLayer.FXFront2);
            if(fx==null) return;
            fx.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            fx.forceUseGameTime=true;
            fx.gameObject.Subscribe((int)GameHashes.AnimQueueComplete,_=>{if(fx) Util.KDestroyGameObject(fx.gameObject);});
            fx.Play(wood?prefix+"cut":"prune",KAnim.PlayMode.Once);
        }
    }
}
