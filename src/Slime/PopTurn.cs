using UnityEngine;

namespace Pudding.Slimes
{
    // Let TransitionDriver keep ownership of the path, including cancellation.
    // Run before SlimeHop so its takeoff and midpoint clocks start after the turn.
    internal sealed class PopTurn : TransitionDriver.InterruptOverrideLayer
    {
        const string Clip="turn";
        const int TurnTicks=9*HopTiming.Hz/30;
        int ticks;

        PopTurn(Navigator nav):base(nav) { }

        // Apply to the live creature only. Both ages and both charge states use the
        // same foot origin. Never compound the scale on reload or prefab replacement.
        internal static void SetWorldSize(KBatchedAnimController body)
        {
            body.animScale=.005f*.95f;
        }

        internal static void Attach(GameObject go)
        {
            SetWorldSize(go.GetComponent<KBatchedAnimController>());
            var nav=go.GetComponent<Navigator>();
            nav.transitionDriver.overrideLayers.Add(new PopTurn(nav));
        }

        public override void BeginTransition(Navigator nav,Navigator.ActiveTransition t)
        {
            if(t.x==0 || t.start!=NavType.Floor || t.end!=NavType.Floor ||
                !nav.facing || !nav.animController || !nav.animController.HasAnimation(Clip))return;
            bool left=t.x<0;
            if(nav.facing.GetFacing()==left)return;
            base.BeginTransition(nav,t);
            // The unmirrored clip starts looking left and finishes looking right.
            // Present the destination facing once, before rendering its first frame.
            nav.facing.SetFacing(left);
            ticks=TurnTicks;
            t.isLooping=true;
            t.x=originalTransition.x;
            t.y=originalTransition.y;
            t.speed=0f;
            t.animSpeed=1f;
            t.preAnim=Clip;
            t.anim="idle_loop";
            // Native looping transitions skip the pre-animation if already idle.
            // Start it explicitly so the driver queues idle without skipping turn.
            nav.animController.Play(Clip,KAnim.PlayMode.Once);
        }

        // Bound by simulation ticks even when the sprite is offscreen.
        protected override bool IsOverrideComplete()=>base.IsOverrideComplete() && --ticks<=0;
    }
}
