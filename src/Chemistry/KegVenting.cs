using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // The oil well uses matching 29/58/29-frame worker and machinery sequences.
    // Bind the installed game's animations only for manual venting. Never replace
    // the keg's controller, which continues to reflect the fermentation state.
    internal static class KegVenting
    {
        internal const string Interaction="anim_interacts_oil_cap_kanim",Well="geyser_oil_cap_kanim";
        internal const string Pre="steam_out_pre",Loop="steam_out_loop",Post="steam_out_pst";
        internal static readonly HashedString[] Work={Pre,Loop},End={Post};
        internal static bool TryLoad(string name,out KAnimFile file)
        {
            if(!Assets.TryGetAnim(name,out file) || file==null)return false;
            var data=file.GetData();
            return data!=null && data.GetAnim(Pre)!=null && data.GetAnim(Loop)!=null && data.GetAnim(Post)!=null;
        }
        internal static bool GasOnly(KAnimHashedString id)
            =>id==(KAnimHashedString)"gasframes copy" || id==(KAnimHashedString)"co2_fx";

        internal static KBatchedAnimController StartCloud(int cell)
        {
            if(!Grid.IsValidCell(cell) || !TryLoad(Well,out var well) || !well.IsBuildLoaded)return null;
            var build=well.GetData().build;
            if(build?.symbols==null || build.GetSymbol("gasframes copy")==null)return null;
            // Translate the oil vent (200,-510) onto the keg's cork (-40,-380)
            // in KAnim coordinates at 200 units per tile, scaling only the plume.
            var pos=Grid.CellToPosCBC(cell,Grid.SceneLayer.FXFront2)+new Vector3(-.8f,.37f,0);
            var fx=FXHelpers.CreateEffect(Well,pos,layer:Grid.SceneLayer.FXFront2,set_inactive:true);
            if(fx==null)return null;
            fx.forceUseGameTime=true;
            fx.destroyOnAnimComplete=false;
            fx.randomiseLoopedOffset=false;
            fx.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            fx.animScale=.003f;
            // Suppress all hardware before the first visible frame.
            foreach(var symbol in build.symbols)
                if(!GasOnly(symbol.hash))fx.SetSymbolVisiblity(symbol.hash,false);
            fx.initialAnim=Pre;
            fx.initialMode=KAnim.PlayMode.Once;
            fx.gameObject.SetActive(true);
            fx.Queue(Loop,KAnim.PlayMode.Loop);
            return fx;
        }
    }

    public sealed partial class KegFinish
    {
        KAnimFile[] cooking,venting;
        KBatchedAnimController cloud;
        bool ventMotion;
        void SelectMotion()
        {
            if(cooking==null)cooking=overrideAnims;
            if(job==2 && venting==null && KegVenting.TryLoad(KegVenting.Interaction,out var bank))
                venting=new[]{bank};
            ventMotion=job==2 && venting!=null;
            overrideAnims=ventMotion?venting:cooking;
        }
        public override HashedString[] GetWorkAnims(WorkerBase w)
            =>ventMotion?KegVenting.Work:base.GetWorkAnims(w);
        public override HashedString[] GetWorkPstAnims(WorkerBase w,bool success)
            =>ventMotion?KegVenting.End:base.GetWorkPstAnims(w,success);
        // Move the drawing, not the work cell. The worker reaches to the right.
        public override Vector3 GetWorkOffset()=>ventMotion?new Vector3(-1.1f,0,0):base.GetWorkOffset();
        protected override void OnStartWork(WorkerBase w)
        {
            base.OnStartWork(w);
            if(ventMotion && keg!=null && keg.Job==2)cloud=KegVenting.StartCloud(Grid.PosToCell(this));
        }
        public override void OnPendingCompleteWork(WorkerBase w)
        {
            base.OnPendingCompleteWork(w);
            if(cloud!=null)cloud.Play(KegVenting.Post);
        }
        void ClearCloud()
        {
            if(cloud!=null)Util.KDestroyGameObject(cloud.gameObject);
            cloud=null;
        }
        protected override void OnStopWork(WorkerBase w)
        {
            ClearCloud();
            base.OnStopWork(w);
        }
    }
}
