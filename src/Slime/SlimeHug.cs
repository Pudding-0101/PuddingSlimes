using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    // A passing duplicant and a waiting slime share a cell and a facing.
    // The actual lift lives entirely in the slime's animation.
    internal sealed class SlimeHug : Reactable
    {
        readonly SlimeJoy owner;
        KBatchedAnimController slime,dupe;
        Navigator workerNav;
        Facing slimeFace,workerFace;
        AnimInterruptMonitor.Instance interrupt;
        HashedString[] sequence;
        KAnimFile clip;
        int anchor,slimeEvent=-1,dupeEvent=-1;
        bool active,playing,slimeDone,dupeDone;
        float elapsed;
        Vector3 correction;

        internal SlimeHug(GameObject go,SlimeJoy owner)
            :base(go,"PuddingSlimeHug",Db.Get().ChoreTypes.Hug,1,1,true,1f,0f,float.PositiveInfinity,0f,ObjectLayer.Minion)
        {this.owner=owner;}

        GameObject idleCandidate;
        bool idleStart;
        static bool FloorIdle(GameObject who,Navigator nav)
        {
            return nav!=null && !nav.IsMoving() && nav.CurrentNavType==NavType.Floor &&
                who.GetComponent<ChoreConsumer>()?.choreDriver?.GetCurrentChore() is IdleChore;
        }
        internal bool TryIdle(GameObject who)
        {
            if(who==null || reactor!=null || owner==null || !owner.CanStartHug ||
                who.HasTag(GameTags.Dead) || who.HasTag(GameTags.Dying) ||
                who.HasTag(GameTags.PreventChoreInterruption) ||
                !FloorIdle(who,who.GetComponent<Navigator>()) ||
                who.GetComponent<KBatchedAnimController>()?.CurrentAnim?.name!="idle_default") return false;
            var reactions=who.GetSMI<ReactionMonitor.Instance>();
            if(reactions==null || reactions.IsReacting()) return false;
            idleCandidate=who;
            try { return reactions.TryReact(this,GameClock.Instance.GetTime()); }
            finally { idleCandidate=null; }
        }

        public override bool InternalCanBegin(GameObject who,Navigator.ActiveTransition transition)
        {
            if(reactor!=null || owner==null || !owner.CanStartHug || who==null) return false;
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(cell) || Grid.PosToCell(who)!=cell) return false;
            var nav=who.GetComponent<Navigator>();
            var waiting=gameObject.GetComponent<Navigator>();
            var monitor=gameObject.GetSMI<AnimInterruptMonitor.Instance>();
            return nav!=null && (nav.IsMoving() || who==idleCandidate) && waiting!=null && !waiting.IsMoving() &&
                monitor!=null && monitor.anims==null && who.GetComponent<Effects>()!=null &&
                who.GetComponent<Facing>()!=null && gameObject.GetComponent<Facing>()!=null &&
                who.GetComponent<KBatchedAnimController>()!=null && gameObject.GetComponent<KBatchedAnimController>()!=null &&
                Assets.TryGetAnim("anim_react_pip_kanim",out _);
        }

        protected override void InternalBegin()
        {
            active=true;
            idleStart=reactor==idleCandidate;
            playing=slimeDone=dupeDone=false;
            elapsed=0;
            anchor=Grid.PosToCell(gameObject);
            workerNav=reactor.GetComponent<Navigator>();
            workerFace=reactor.GetComponent<Facing>();
            slimeFace=gameObject.GetComponent<Facing>();
            slime=gameObject.GetComponent<KBatchedAnimController>();
            dupe=reactor.GetComponent<KBatchedAnimController>();
            interrupt=gameObject.GetSMI<AnimInterruptMonitor.Instance>();
            // Stop() fires onAnimComplete even on a forced replacement. Only
            // a naturally exhausted queue sends AnimQueueComplete.
            slimeEvent=owner.Subscribe((int)GameHashes.AnimQueueComplete,OnSlimeQueue);
            dupeEvent=workerNav.Subscribe((int)GameHashes.AnimQueueComplete,OnDupeQueue);
            slimeFace.SetFacing(workerFace.GetFacing());
            sequence=new HashedString[]{"hug_pre","hug_loop","hug_pst"};
            interrupt.PlayAnimSequence(sequence);
            // A higher-priority chore may have prevented the synchronous start.
            // Reactable.Begin is still on the stack, so let Update end the attempt.
            if(!active || slime.CurrentAnim?.name!="hug_pre" || slime.IsStopped()) return;
            Align();
            clip=Assets.GetAnim("anim_react_pip_kanim");
            dupe.AddAnimOverrides(clip);
            dupe.Play("hug_dupe_pre");
            dupe.Queue("hug_dupe_loop");
            dupe.Queue("hug_dupe_pst");
            playing=true;
        }

        void Align()
        {
            slimeFace.SetFacing(workerFace.GetFacing());
            var delta=dupe.PositionIncludingOffset-slime.PositionIncludingOffset;
            delta.z=0;
            if(delta.sqrMagnitude<.000001f) return;
            // Undo just our contribution on exit, retaining waterline changes.
            slime.Offset+=delta;
            correction+=delta;
        }
        void OnSlimeQueue(object data)
        {
            if(playing && slime!=null && slime.CurrentAnim?.name=="hug_pst" && slime.IsStopped())
                slimeDone=true;
        }
        void OnDupeQueue(object data)
        {
            if(playing && dupe!=null && dupe.CurrentAnim?.name=="hug_dupe_pst" && dupe.IsStopped())
                dupeDone=true;
        }
        static bool InHug(KBatchedAnimController actor,bool worker)
        {
            var name=actor.CurrentAnim?.name;
            return worker ? name=="hug_dupe_pre" || name=="hug_dupe_loop" || name=="hug_dupe_pst" :
                name=="hug_pre" || name=="hug_loop" || name=="hug_pst";
        }
        public override void Update(float dt)
        {
            elapsed+=dt;
            if((idleStart && (reactor==null || !FloorIdle(reactor,workerNav))) ||
               !playing || elapsed>10 || reactor==null || owner==null || !owner.Available ||
               slime==null || dupe==null || workerFace==null || slimeFace==null ||
               Grid.PosToCell(gameObject)!=anchor || Grid.PosToCell(reactor)!=anchor ||
               (!slimeDone && (slime.IsStopped() || !InHug(slime,false))) ||
               (!dupeDone && (dupe.IsStopped() || !InHug(dupe,true))))
            { End(); return; }
            if(!slimeDone) Align();
            if(!dupeDone || !slimeDone) return;
            // Let both state machines finish their event handlers before
            // assigning the gift animation. Commit at most once per reaction.
            playing=false;
            var effects=reactor.GetComponent<Effects>();
            if(effects!=null && owner.Finish())
                effects.Add(owner.IsDessert?SlimeJoy.DessertHug:"Hugged",true);
            End();
        }
        protected override void InternalEnd()
        {
            // Reactable.End can call this twice and Cleanup can call it again.
            if(!active) return;
            active=playing=false;
            if(workerNav!=null) workerNav.Unsubscribe(ref dupeEvent);
            if(owner!=null) owner.Unsubscribe(ref slimeEvent);
            if(dupe!=null && clip!=null)
            {
                if(!dupeDone && InHug(dupe,true) && !dupe.IsStopped()) dupe.Stop();
                bool resume=idleStart && reactor!=null && FloorIdle(reactor,workerNav) && InHug(dupe,true);
                dupe.RemoveAnimOverrides(clip);
                if(resume) dupe.Play("idle_default",KAnim.PlayMode.Loop);
            }
            clip=null;
            if(slime!=null && correction.sqrMagnitude>0) slime.Offset-=correction;
            correction=Vector3.zero;
            if(!slimeDone && interrupt!=null && interrupt.anims==sequence)
            {
                if(slime!=null && InHug(slime,false))
                {
                    // Release AnimInterruptStates without stopping a replacement chore.
                    slime.Play("idle_loop");
                    slime.TriggerStop();
                }
                else interrupt.anims=null;
            }
            sequence=null;
        }
        protected override void InternalCleanup() {InternalEnd();}
    }
}
