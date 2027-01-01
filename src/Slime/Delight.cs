using System;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed class VisitPool : GameStateMachine<VisitPool,VisitPool.Instance,IStateMachineTarget,VisitPool.Def>
    {
        internal static readonly Tag Work=TagManager.Create("PuddingVisitPool");
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            internal SlimeLife Life => GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            { chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,Work); }
        }
        public State walk,done;
        public override void InitializeStates(out BaseState start)
        {
            start=walk;
            root.Exit(s=>s.Life.VisitEnded());
            walk.EnterTransition(done,s=>!s.Life.CanVisit)
                .MoveTo(s=>s.Life.Pool,done,done)
                .Transition(done,s=>!s.Life.CanVisit,UpdateRate.SIM_200ms)
                .ToggleStatusItem(SlimeText.Pick("前往水域","Seeking Water"),SlimeText.Pick("正在寻找适合自己的水域。","Looking for a suitable pool."),"",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),129022,null,null,Db.Get().StatusItemCategories.Main);
            done.BehaviourComplete(Work);
        }
    }

    // A low priority chore keeps the reaction out of the eating, capture and reunion animation queues.
    public sealed class Delight : KMonoBehaviour
    {
        internal static readonly Tag Work=TagManager.Create("PuddingDelight");
        private float until=-1,again;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(Work,o=>((Delight)o).Ready,this);
        }
        private bool Ready => until>=0 && GameClock.Instance.GetTime()<=until &&
            !gameObject.HasTag(GameTags.Stored) && !gameObject.HasTag(GameTags.Creatures.Bagged) &&
            !gameObject.HasTag(GameTags.Trapped) && !gameObject.HasTag(RoyalActor.Hold) &&
            !gameObject.HasTag(GameTags.Dead) && !gameObject.HasTag(GameTags.Dying);
        internal void Request()
        {
            float now=GameClock.Instance.GetTime();
            if(now<again || now<=until) return;
            until=now+15;
            Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
        internal void Consume() {until=-1;again=GameClock.Instance.GetTime()+3;}
    }
    public sealed class DelightStates : GameStateMachine<DelightStates,DelightStates.Instance,IStateMachineTarget,DelightStates.Def>
    {
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            { chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,Delight.Work); }
        }
        public State happy,bath,done;
        public override void InitializeStates(out BaseState start)
        {
            start=happy;
            bath.Enter(s=>s.GetComponent<Delight>().Consume()).PlayAnim("bubble_bath").OnAnimQueueComplete(done);
            happy.EnterTransition(bath,s=>s.GetComponent<SlimeLife>()?.InBath==true)
                .Enter(s=>s.GetComponent<Delight>().Consume()).PlayAnim("react_happy").OnAnimQueueComplete(done);
            done.BehaviourComplete(Delight.Work);
        }
    }
}
