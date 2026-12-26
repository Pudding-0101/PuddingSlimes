namespace Pudding.Slimes
{
    // Releasing the chore on loss of hot oxygen lets the adult move away.
    // The next run starts at the stored reaction fraction, not at intake.
    public sealed class SlimeSmelt : GameStateMachine<SlimeSmelt,SlimeSmelt.Instance,IStateMachineTarget,SlimeSmelt.Def>
    {
        internal static readonly Tag WorkTag=TagManager.Create("PuddingSmeltSteel");
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            internal SlimeLife Life => GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def) : base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,WorkTag);
            }
        }
        public State working,done;
        public override void InitializeStates(out BaseState start)
        {
            start=working;
            working.EnterTransition(done,s=>!s.Life.CanForge)
                .PlayAnim("smelt_full",KAnim.PlayMode.Paused)
                .Enter(s=>s.Life.StartForging())
                .ToggleStatusItem(SlimeText.Pick("炼钢中","Making Steel"),SlimeText.Pick("吸入高温氧气，将铁矿炼成钢。接受照料、断氧或降温时暂停，保留进度。","Breathes in hot Oxygen to turn Iron Ore into Steel. Pauses without losing progress during ranching or if the Oxygen runs out or cools down."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),129022,
                    null,null,Db.Get().StatusItemCategories.Main)
                .Update("FollowOxygen",(s,dt)=>{if(!s.Life.AdvanceForging(dt)) s.GoTo(done);},UpdateRate.SIM_33ms)
                .Exit(s=>s.Life.StopForging());
            done.PlayAnim("idle_loop",KAnim.PlayMode.Loop).BehaviourComplete(WorkTag);
        }
    }
}
