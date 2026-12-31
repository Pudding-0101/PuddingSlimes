using UnityEngine;

namespace Pudding.Slimes
{
    // Operate only on the completed building. The duplicant still uses the
    // original interact animation, whose duration differs from the machine.
    public sealed class StationMotion : KMonoBehaviour
    {
        private KBatchedAnimController anim;
        private Operational power;
        private string current;
        private bool assembler;
        private SlimeAssemblyMachine machine;
        private SymbolOverrideController symbols;
        private int shownTier;
        private const int UnitPriority=14;
        internal void SelectTier(int tier)
        {
            if(symbols==null || tier==shownTier || hidden!=null) return;
            if(shownTier!=0) symbols.RemoveSymbolOverride("unit",UnitPriority);
            shownTier=0;
            if(tier<1 || tier>4) return;
            var art=Assets.GetAnim(BionicParts.Body(tier));
            if(art==null) return;
            var unit=art.GetData().build.GetSymbol("unit");
            if(unit==null) return;
            symbols.AddSymbolOverride("unit",unit,UnitPriority);
            shownTier=tier;
        }
        private KBatchedAnimController hidden;
        private Color32 original;
        private void Reveal()
        {
            if(hidden!=null) hidden.TintColour=original;
            hidden=null;
        }
        protected override void OnCleanUp()
        {
            Reveal();
            base.OnCleanUp();
        }
        private System.Collections.IEnumerator WaitForLanding(KBatchedAnimController output)
        {
            yield return null;
            while(output!=null && hidden==output && anim!=null &&
                  anim.currentAnim==new HashedString("working_pst") && anim.GetElapsedTime()<39f/24f)
                yield return null;
            if(hidden==output){
                Reveal();
                SelectTier(0);
                Refresh(null);
            }
        }
        internal void PlayRelease(KBatchedAnimController output)
        {
            if(anim==null || !assembler || !power.IsOperational) return;
            Reveal();
            SelectTier(BionicParts.Tier(output.gameObject.PrefabID()));
            hidden=output;
            original=output.TintColour;
            output.TintColour=new Color32(original.r,original.g,original.b,0);
            current="idle";
            anim.Play("working_pst");
            anim.Queue("idle",KAnim.PlayMode.Loop);
            StartCoroutine(WaitForLanding(output));
        }

        internal static void ConfigureWorker(Workable worker)
        {
            worker.synchronizeAnims=false;
            worker.workAnimPlayMode=KAnim.PlayMode.Loop;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim=GetComponent<KBatchedAnimController>();
            power=GetComponent<Operational>();
            machine=GetComponent<SlimeAssemblyMachine>();
            assembler=machine!=null;
            if(assembler) symbols=GetComponent<SymbolOverrideController>();
            Subscribe((int)GameHashes.ActiveChanged,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }

        internal static string Clip(bool operational,bool active)
            => !operational ? "off" : active ? "working_loop" : "idle";

        private void Refresh(object data)
        {
            if(anim==null || power==null) return;
            string next=Clip(power.IsOperational,power.IsActive);
            if(hidden!=null && next!="off") return;
            if(current==next) return;
            Reveal();
            if(assembler){
                var order=machine.CurrentWorkingOrder;
                if(next=="working_loop" && order!=null) SelectTier(BionicParts.Tier(order.results[0].material));
                else if(next=="off") SelectTier(0);
            }
            string old=current;
            current=next;
            if(next=="off") anim.Play("off");
            else if(old=="idle" && next=="working_loop")
            {
                anim.Play("working_pre");
                anim.Queue(next,KAnim.PlayMode.Loop);
            }
            else if(old=="working_loop" && next=="idle")
            {
                anim.Play(assembler?"working_cancel":"working_pst");
                anim.Queue(next,KAnim.PlayMode.Loop);
            }
            else anim.Play(next,KAnim.PlayMode.Loop);
        }
    }
}
