using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class RoyalCall
    {
        private InterstellarCall booth;
        private bool waiting,speaking;
        private float searchIn,waited;
        private int world=-1,nextBooth;
        private double notifyAfter;
        internal bool Requested => WantsAttention;

        internal void BeginVisit()
        {
            BeginRequest();
            if(booth!=null && (!Connected || !booth.Reserve(this))) StopCall();
        }
        internal bool AwaitingAt(InterstellarCall phone) =>
            waiting && booth==phone && phone.Owns(this) && Connected && SameCell && storyActor && tame && affinity>=100;
        internal int Destination => booth==null ? Grid.PosToCell(gameObject) : Grid.PosToCell(booth.gameObject);
        internal bool SameCell => booth!=null && Grid.PosToCell(gameObject)==Destination;
        private bool Connected => booth!=null && Free && !QueenFlight.Called &&
            booth.GetMyWorldId()==world && this.GetMyWorldId()==world &&
            booth.Powered;

        private void TelephoneStep(float dt)
        {
            if(QueenFlight.Called) { if(booth!=null || waiting) StopCall(); return; }
            if(booth!=null)
            {
                waited+=dt;
                if(!Connected || (waiting && !SameCell) || (!speaking && (energy.value<=0 || waited>600)))
                    StopCall();
                return;
            }
            if(waiting || speaking) StopCall();
            searchIn-=dt;
            if(searchIn>0 || energy.value<=0) return;
            searchIn=5;
            var w=this.GetMyWorld();
            if(w==null || w.IsModuleInterior) return;
            var phones=InterstellarCall.All;
            var nav=GetComponent<Navigator>();
            for(int j=0;j<phones.Count;j++)
            {
                int i=(nextBooth+j)%phones.Count;
                var phone=phones[i];
                if(phone==null || phone.GetMyWorldId()!=w.id || !phone.Available) continue;
                int cell=Grid.PosToCell(phone.gameObject);
                if(cell!=Grid.PosToCell(gameObject) && !nav.CanReach(cell)) continue;
                booth=phone;
                nextBooth=i+1;
                world=w.id;
                waited=0;
                Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
                return;
            }
        }

        internal void Arrive()
        {
            if(waiting) return;
            if(!Connected || !SameCell) { StopCall(); return; }
            if(!booth.Owns(this)) { StopCall(); return; }
            waiting=true;
            double now=GameClock.Instance.GetTimeAsDouble();
            if(now<notifyAfter) return;
            notifyAfter=now+600;
            gameObject.AddOrGet<Notifier>().Add(new Notification(SlimeText.Pick("公主想给妈妈打电话","The Princess Wants to Call Mom"),
                NotificationType.MessageImportant,(list,data)=>SlimeText.Pick("公主正在星际电话亭等牧民。可提高电话亭优先级，并检查复制人的养殖技能与工作安排。","The Princess is waiting for a Rancher at the Interstellar Phone Booth. Check the booth's priority, the Rancher's skills and their work schedule."),
                clear_on_click:true,show_dismiss_button:true));
        }

        internal void Lift(WorkerBase w)
        {
            speaking=true;
            GetComponent<Facing>().SetFacing(w.GetComponent<Facing>().GetFacing());
            var anim=GetComponent<KBatchedAnimController>();
            anim.Play("hug_pre");
            anim.Queue("hug_loop",KAnim.PlayMode.Loop);
        }

        internal void Lower()
        {
            if(!speaking) return;
            waited=0;
            speaking=false;
            if(!Free) return;
            var anim=GetComponent<KBatchedAnimController>();
            if(anim!=null && anim.AnimFiles!=null) anim.Play("hug_pst");
        }

        internal void FinishCall()
        {
            int target=world;
            StopCall();
            if(QueenFlight.TryLaunch(target))
                gameObject.GetSMI<AnimInterruptMonitor.Instance>()?.PlayAnim("emote_happy");
        }

        internal void StopCall()
        {
            Lower();
            var old=booth;
            waiting=false;
            booth=null;
            world=-1;
            searchIn=5;
            if(old!=null && old.Owns(this)) old.Release(this);
        }
    }

    public sealed class RoyalCallStates : GameStateMachine<RoyalCallStates,RoyalCallStates.Instance,IStateMachineTarget,RoyalCallStates.Def>
    {
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            internal RoyalCall Owner => GetComponent<RoyalCall>();
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,RoyalCall.Request);
            }
        }
        public State choose,approach,open,chew,swallow,heart,walk,ask,done;
        public override void InitializeStates(out BaseState start)
        {
            start=choose;
            root.Enter(s=>s.Owner.BeginVisit()).Exit(s=>s.Owner?.EndRequest());
            choose.Enter(s=>{
                if(!s.Owner.Requested) s.GoTo(done);
                else if(s.Owner.HasCore) s.GoTo(s.Owner.AtCore ? open : approach);
                else s.GoTo(s.Owner.SameCell ? ask : walk);
            });
            approach.MoveTo(s=>s.Owner.CoreCell,open,done)
                .Transition(done,s=>!s.Owner.HasCore,UpdateRate.SIM_200ms);
            open.EnterTransition(done,s=>!s.Owner.AtCore).Enter(s=>s.Owner.FaceCore()).PlayAnim("eat_pre").OnAnimQueueComplete(chew);
            chew.EnterTransition(done,s=>!s.Owner.AtCore).PlayAnim("eat_loop").OnAnimQueueComplete(swallow);
            swallow.EnterTransition(done,s=>!s.Owner.SwallowCore()).PlayAnim("eat_pst").OnAnimQueueComplete(heart);
            heart.PlayAnim("emote_happy").OnAnimQueueComplete(done);
            walk.MoveTo(s=>s.Owner.Destination,ask,done)
                .Transition(done,s=>!s.Owner.Requested,UpdateRate.SIM_200ms);
            ask.Enter(s=>s.Owner.Arrive()).PlayAnim("call_pre").QueueAnim("call_loop",loop:true)
                .Transition(done,s=>!s.Owner.Requested,UpdateRate.SIM_200ms);
            done.BehaviourComplete(RoyalCall.Request);
        }
    }
}


