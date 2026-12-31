namespace Pudding.Slimes
{
    public sealed class LightningTask : GameStateMachine<LightningTask,LightningTask.Instance,IStateMachineTarget,LightningTask.Def>
    {
        internal static readonly Tag Work=TagManager.Create("PuddingElectricRoutine");
        internal static readonly Tag Charge=TagManager.Create("PuddingNightCharge");
        public sealed class Def:BaseDef
        {
            internal readonly bool charging;
            internal Tag Tag=>charging?Charge:Work;
            public Def():this(false){}
            public Def(bool charging){this.charging=charging;}
            public override string ToString()=>Tag.ToString();
        }
        public new sealed class Instance:GameInstance
        {
            internal SlimeLife Life=>GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,def.Tag);
            }
            internal bool owns;
            internal void Release(){
                if(!owns)return;
                owns=false;
                Life.StopPower();
            }
        }
        public State choose,seek,use,rest,wake,done;
        public override void InitializeStates(out BaseState start)
        {
            start=choose;
            root.Exit(s=>s.Release());
            choose.Enter(s=>{
                if(!s.def.charging && s.Life.CanRestHere){s.GoTo(rest);return;}
                s.owns=s.Life.ReservePower(s.def.charging);
                s.GoTo(s.owns?seek:done);
            });
            seek.MoveTo(s=>s.Life.Goal,use,done)
                .Transition(done,s=>!s.Life.KeepPower(),UpdateRate.SIM_200ms);
            rest.Enter(s=>s.Life.StartRest()).Transition(done,s=>!s.Life.CanRestHere,UpdateRate.SIM_200ms);
            use.EnterTransition(done,s=>!s.Life.StartPower())
                .Update("PuddingPower",(s,dt)=>{
                    if(!s.Life.RunPower(dt))
                        s.GoTo(s.Life.IsResting && !s.Life.RanchBusy ? wake : done);
                },UpdateRate.SIM_200ms);
            wake.Enter(s=>s.Release()).PlayAnim("sleep_pst").OnAnimQueueComplete(done);
            done.Enter(s=>s.Release()).BehaviourComplete(s=>s.def.Tag);
        }
    }
}
