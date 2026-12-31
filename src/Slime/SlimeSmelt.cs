namespace Pudding.Slimes
{
    // Walking, waiting and smelting share a single chore until the batch is complete.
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
        public State choose,walk,retry,waiting,working,done;
        public override void InitializeStates(out BaseState start)
        {
            start=choose;
            root.Enter(s=>s.Life.BeginForgeTask()).Exit(s=>s.Life.EndForgeTask());
            choose.Enter(s=>s.GoTo(!s.Life.ForgeTask?done:s.Life.CanForge?working:s.Life.HasOxygenGoal?walk:waiting));
            retry.Enter(s=>{s.Life.DropOxygenGoal();s.GoTo(s.Life.CommittedSteel && s.Life.ForgeTask?waiting:done);});
            walk.MoveTo(s=>s.Life.OxygenStand,choose,retry)
                .Transition(retry,s=>!s.Life.ForgeTask || !s.Life.HasOxygenGoal,UpdateRate.SIM_200ms)
                .ToggleStatusItem(SlimeText.Pick("寻找高温氧气","Seeking hot Oxygen"),SlimeText.Pick("正在前往可以吸入高温氧气的位置。","Moving within reach of Oxygen hotter than 200 °C."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),129022,
                    null,null,Db.Get().StatusItemCategories.Main);
            waiting.PlayAnim("idle_loop",KAnim.PlayMode.Loop)
                .Transition(choose,s=>!s.Life.ForgeTask || s.Life.CanForge || s.Life.HasOxygenGoal,UpdateRate.SIM_200ms)
                .ToggleStatusItem(SlimeText.Pick("等待高温氧气","Waiting for hot Oxygen"),SlimeText.Pick("保留炼钢进度，持续寻找超过 200 °C 的氧气。","Keeps its progress and searches for Oxygen hotter than 200 °C."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),129022,
                    null,null,Db.Get().StatusItemCategories.Main);
            working.EnterTransition(done,s=>!s.Life.CanForge)
                .PlayAnim("smelt_full",KAnim.PlayMode.Paused)
                .Enter(s=>s.Life.StartForging())
                .ToggleStatusItem(SlimeText.Pick("炼钢中","Making Steel"),SlimeText.Pick("从自身及上下左右吸入高温氧气。优先完成炼钢，断氧时保留进度并寻找氧气。","Draws hot Oxygen from its own cell and four adjacent cells. Finishes Steel before routine tasks and seeks more Oxygen without losing progress."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),129022,
                    null,null,Db.Get().StatusItemCategories.Main)
                .Update("FollowOxygen",(s,dt)=>{if(!s.Life.AdvanceForging(dt)) s.GoTo(s.Life.CommittedSteel && s.Life.ForgeTask && !s.Life.CanForge ? waiting : done);},UpdateRate.SIM_33ms)
                .Exit(s=>s.Life.StopForging());
            done.PlayAnim("idle_loop",KAnim.PlayMode.Loop).BehaviourComplete(WorkTag);
        }
    }
}
