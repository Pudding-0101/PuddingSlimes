namespace Pudding.Slimes
{
    internal static class VoltRules
    {
        // Provisional tuning. ONI stores calorie amounts as cal, not kcal.
        internal const float Watts=120,JPerKcal=10,Output=400,Period=2,Contact=.8f;
        internal static float Demand(float now,float max)=>System.Math.Min(Watts,System.Math.Max(0,max-now)*JPerKcal/200f);
        internal static float Calories(float watts)=>watts*200f/JPerKcal;
    }
    public sealed class LightningTask : GameStateMachine<LightningTask,LightningTask.Instance,IStateMachineTarget,LightningTask.Def>
    {
        internal static readonly Tag Work=TagManager.Create("PuddingElectricRoutine");
        public sealed class Def:BaseDef {}
        public new sealed class Instance:GameInstance
        {
            internal SlimeLife Life=>GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,Work);
            }
        }
        public State seek,use,wake,done;
        public override void InitializeStates(out BaseState start)
        {
            start=seek;
            root.Exit(s=>s.Life.StopPower());
            seek.EnterTransition(done,s=>!s.Life.ReservePower())
                .MoveTo(s=>s.Life.Goal,use,done)
                .Transition(done,s=>!s.Life.KeepPower(),UpdateRate.SIM_200ms);
            use.EnterTransition(done,s=>!s.Life.StartPower())
                .Update("PuddingPower",(s,dt)=>{if(!s.Life.RunPower(dt))s.GoTo(s.Life.IsResting?wake:done);},UpdateRate.SIM_200ms);
            wake.Enter(s=>s.Life.StopPower()).PlayAnim("sleep_pst").OnAnimQueueComplete(done);
            done.PlayAnim("idle_loop",KAnim.PlayMode.Loop).BehaviourComplete(Work);
        }
    }
}
