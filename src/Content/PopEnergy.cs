using System;
using System.Collections.Generic;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed class BurstTrip : GameStateMachine<BurstTrip,BurstTrip.Instance,IStateMachineTarget,BurstTrip.Def>
    {
        internal static readonly Tag Work=TagManager.Create("PuddingBurstTrip");
        public sealed class Def:BaseDef {}
        public new sealed class Instance:GameInstance
        {
            internal SlimeLife Life=>GetComponent<SlimeLife>();
            internal int goal;
            public Instance(Chore<Instance> chore,Def def):base(chore,def)
            { chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,Work); }
        }
        public State choose,walk,wait,failed,done;
        public override void InitializeStates(out BaseState start)
        {
            start=choose;
            root.Enter(s=>s.Life.BurstActive=true).Exit(s=>s.Life.BurstActive=false);
            choose.Enter(s=>{
                s.goal=s.Life.BurstGoal;
                s.GoTo(s.goal<0?done:Grid.PosToCell(s.Life.gameObject)==s.goal?wait:walk);
            });
            walk.MoveTo(s=>s.goal,wait,failed)
                .Transition(done,s=>s.Life.BurstGoal!=s.goal,UpdateRate.SIM_200ms);
            failed.Enter(s=>{s.Life.RejectBurstStand(s.goal);s.GoTo(done);});
            wait.Transition(done,s=>s.Life.BurstGoal!=s.goal || Grid.PosToCell(s.Life.gameObject)!=s.goal,UpdateRate.SIM_200ms);
            done.BehaviourComplete(Work);
        }
    }

    public sealed partial class SlimeLife
    {
        // Preserve the fraction earned as happiness changes. Only anger and legacy cooldown use ticks.
        [Serialize] bool popSpent;
        [Serialize] int popCooldown,popAnger; // Honor an outstanding cooldown from older saves.
        [Serialize] double burstProgress;
        private BlastGenerator burstReceiver;
        private HashSet<int> rejectedStands;
        private bool roamingBurst;
        private float nextBurstSearch;
        private bool checkedDeadline;
        internal int BurstGoal {get;private set;}=Grid.InvalidCell;
        internal bool BurstActive;
        private string BurstSummary()
        {
            float h=Happiness;
            if(!(h>0))return Pick("\n喜悦爆炸暂停，幸福度需高于 0。","\nJoyful bursts paused. Happiness must be positive.");
            double left=BlastMath.Remaining(burstProgress,h)+popCooldown*.2;
            string line=Fmt("\n喜悦爆炸　间隔 {0:0.#} 秒，剩余 {1:0.#} 秒。","\nJoyful burst every {0:0.#} s. Next in {1:0.#} s.",BlastMath.Period(h),left);
            if(burstReceiver)line+=Grid.PosToCell(gameObject)==BurstGoal
                ? Pick(" 已到达收集区。"," In collection range.")
                : Pick(" 正前往爆震发电机。"," Heading to a blast generator.");
            else if(roamingBurst)line+=Pick(" 没有可达的发电机，随机选点。"," No reachable generator. Picking a random spot.");
            return line;
        }
        private void ClearBurstTrip()
        {
            burstReceiver=null;roamingBurst=false;BurstGoal=Grid.InvalidCell;
            checkedDeadline=false;nextBurstSearch=0;rejectedStands?.Clear();
        }
        internal void RejectBurstStand(int goal)
        {
            if(goal!=BurstGoal || goal<0)return;
            if(!roamingBurst)(rejectedStands??=new HashSet<int>()).Add(goal);
            burstReceiver=null;BurstGoal=Grid.InvalidCell;nextBurstSearch=0;
        }
        private int RandomBurstStand(Navigator nav,int origin)
        {
            // Pick a walkable spot nearby, without moving the explosion remotely.
            var xy=Grid.CellToXY(origin);
            int chosen=origin,count=1;
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
                int cell=BlastEvents.At(Grid.WorldIdx[origin],xy.x+x,xy.y+y);
                if(cell<0 || cell==origin || Grid.IsSolidCell(cell) || !nav.CanReach(cell))continue;
                if(UnityEngine.Random.Range(0,++count)==0)chosen=cell;
            }
            return chosen;
        }
        private bool ReadyToBurst(float dt,float h)
        {
            if(popCooldown>0){popCooldown--;return false;}
            burstProgress=BlastMath.AdvanceBurst(burstProgress,h,dt);
            double left=BlastMath.Remaining(burstProgress,h);
            if(left>BlastMath.TravelLead){ClearBurstTrip();return false;}
            int here=Grid.PosToCell(gameObject);
            var nav=GetComponent<Navigator>();
            bool due=burstProgress>=1;
            if(BurstGoal>=0 && !roamingBurst){
                if(!burstReceiver || !burstReceiver.CanCollect(Grid.WorldIdx[here])){
                    BurstGoal=Grid.InvalidCell;burstReceiver=null;nextBurstSearch=0;
                }else if(here==BurstGoal)return due;
                else if(nav.CanReach(BurstGoal))return false;
                else RejectBurstStand(BurstGoal);
            }
            nextBurstSearch-=dt;
            // Check once at the deadline, then keep the regular retry interval.
            if(!due)checkedDeadline=false;
            if(nextBurstSearch<=0 || due && !checkedDeadline){
                checkedDeadline=due;
                nextBurstSearch=2f;
                var receiver=BlastGenerator.FindStand(nav,here,PopCharged,rejectedStands,out int goal);
                if(receiver){
                    burstReceiver=receiver;BurstGoal=goal;roamingBurst=false;
                    Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
                    return due && goal==here;
                }
            }
            if(left<=2 && (!roamingBurst || BurstGoal<0)){
                bool retry=roamingBurst;
                roamingBurst=true;
                BurstGoal=due || retry ? here : RandomBurstStand(nav,here);
                Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
            }
            return due;
        }
        Guid warning;
        static StatusItem popWarning;
        void Warn(bool show)
        {
            if(show==(warning!=Guid.Empty))return;
            if(popWarning==null)
            {
                popWarning=new StatusItem("PuddingPopWarning",Pick("暴躁","Agitated"),
                    Pick("幸福度连续低于 −9 超过 30 秒会自爆。恢复到 −9 或以上即可重置计时。","The Slime self-destructs if its Happiness stays below −9 for more than 30 s. Raising Happiness to −9 or higher resets the timer."),"",StatusItem.IconType.Info,NotificationType.BadMinor,false,default(HashedString),showWorldIcon:true);
                popWarning.resolveStringCallback=(_,data)=>Fmt("暴躁 · 剩余 {0:0.0} 秒","Agitated · {0:0.0} s left",Math.Max(0,150-((SlimeLife)data).popAnger)*.2f);
            }
            warning=GetComponent<KSelectable>().ToggleStatusItem(popWarning,warning,show,this);
        }
        bool TickPop(float dt)
        {
            if(popSpent)return true;
            if(baby || Held || Splitting || !Grid.IsWorldValidCell(Grid.PosToCell(gameObject)))
            {
                ClearBurstTrip();popAnger=0;Warn(false);return false;
            }
            popAnger=BlastMath.AdvanceAnger(Happiness,popAnger);
            Warn(popAnger>0);
            // Sim200ms runs independently of chores. Do not fire through an
            // emergency, even if the previous path reached its destination.
            if(!GetComponent<ChoreConsumer>().IsChoreEqualOrAboveCurrentChorePriority<BurstTrip>()){
                ClearBurstTrip();return false;
            }
            if(popAnger>150)
            {
                popSpent=true;locked=0;pendingNatural=false;phase=Rules.Phase.Failed;
                int at=Grid.PosToCell(gameObject);
                var hp=GetComponent<Health>();
                if(hp)hp.Damage(hp.hitPoints+1);
                BlastWorld.StartPop(at,PopCharged,false,gameObject);
                return true;
            }
            // Only the active high-priority chore may release a joyful burst.
            if(!ReadyToBurst(dt,Happiness) || !BurstActive)return false;
            burstProgress=0;ClearBurstTrip();
            gameObject.GetSMI<AnimInterruptMonitor.Instance>()?.PlayAnim("react_happy");
            BlastWorld.StartPop(Grid.PosToCell(gameObject),PopCharged,true,gameObject);
            return false;
        }

    }
}
