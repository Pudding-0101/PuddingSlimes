using Context=Chore.Precondition.Context;
using PriorityClass=PriorityScreen.PriorityClass;
namespace Pudding.Slimes
{
    internal static class BionicSchedule
    {
        // Use ONI's actual ordering, including advanced personal priorities,
        // chore modifiers and the final tie break. The chassis has no ChoreConsumer.
        internal static Context Score(Chore task,int rank,int steps,Prioritizable fallback=null){
            var score=new Context{
                failedPreconditionId=-1,chore=task,personalPriority=rank,cost=steps,
                masterPriority=task!=null?task.masterPriority:
                    fallback!=null?fallback.GetMasterPriority():Chore.DefaultPrioritySetting
            };
            if(task!=null && task.choreType!=null)score.SetPriority(task);
            return score;
        }
        internal static bool Better(Context candidate,Context best)=>candidate.personalPriority>0 &&
            (best.personalPriority==0 || candidate.CompareTo(best)>0);
        internal static bool Emergency(Context score)=>score.masterPriority.priority_class==PriorityClass.topPriority;
        // ChoreConsumer.ChooseChore treats !! as TopPriority for interruptions.
        internal static bool CanInterrupt(Context candidate,Context current){
            if(!Emergency(candidate) || Emergency(current))return false;
            if(current.chore==null)return true;
            var type=current.chore.choreType;
            return type!=null && Db.Get().ChoreTypes.TopPriority.interruptPriority>current.interruptPriority &&
                (candidate.chore==null || !type.interruptExclusion.Overlaps(candidate.chore.choreType.tags));
        }
        internal static int Shift(int rank,int delta)=>System.Math.Max(0,System.Math.Min(5,rank+delta));
        internal static bool Return(bool previous,bool low,bool needsCharge)=>needsCharge && (previous || low);
        internal static int Rank(int tier,int index,int rank)=>BionicRules.Initial(tier,index)<0?0:Shift(rank,0);
    }
}
