namespace Pudding.Slimes
{
    public sealed class SlimeInhale : GameStateMachine<SlimeInhale,SlimeInhale.Instance,IStateMachineTarget,SlimeInhale.Def>
    {
        internal static readonly Tag WorkTag=TagManager.Create("PuddingLiquidMeal");
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            internal SlimeLife Life => GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def) : base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,WorkTag);
            }
        }
        public State choose,walk,lower,draw,swallow,done;
        public override void InitializeStates(out BaseState start)
        {
            start=choose;
            root.Enter(s=>s.Life.BeginLiquid()).Exit(s=>s.Life.EndLiquid());
            choose.Enter(s=>s.GoTo(!s.Life.CanSeekLiquid ? done : s.Life.CanSip ? lower : walk));
            walk.MoveTo(s=>s.Life.LiquidStand,lower,done)
                .Transition(done,s=>!s.Life.CanSeekLiquid,UpdateRate.SIM_200ms)
                .ToggleMainStatusItem(s=>Db.Get().CreatureStatusItems.LookingForFood);
            lower.EnterTransition(done,s=>!s.Life.CanSip).PlayAnim("inhale_pre").OnAnimQueueComplete(draw);
            draw.EnterTransition(swallow,s=>!s.Life.CanSip)
                .Enter(s=>s.Life.Sip(true)).Exit(s=>s.Life.Sip(false))
                .PlayAnim("inhale_loop",KAnim.PlayMode.Loop)
                .ToggleStatusItem(SlimeText.Pick("正在吸食液体","Drinking Liquid"),SlimeText.Pick("贴近液面，每秒最多吸食 4 千克。","Draws in up to 4 kg/s at the liquid surface."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),129022,
                    null,null,Db.Get().StatusItemCategories.Main)
                .Transition(swallow,s=>!s.Life.CanSip,UpdateRate.SIM_200ms)
                .ScheduleGoTo(12f,swallow);
            swallow.PlayAnim("inhale_pst").OnAnimQueueComplete(done);
            done.PlayAnim("idle_loop",KAnim.PlayMode.Loop).BehaviourComplete(WorkTag);
        }
    }
}
