using HarmonyLib;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(RanchStation.Instance),"CanRanchableBeRanchedAtRanchStation")]
    static class SlimeRanchReservation
    {
        static void Postfix(RanchableMonitor.Instance __0,ref bool __result)
        {
            if(__result && __0!=null && Own.Of(__0.gameObject)?.RanchBlocked==true)__result=false;
        }
    }

    internal struct RanchCallProgress
    {
        int best;
        bool started;
        float stalled;
        internal bool Expired(int cost,float dt)
        {
            if(!started || cost>=0 && (best<0 || cost<best)){
                started=true;best=cost;stalled=0;
            }
            stalled+=dt;
            return stalled>=10f;
        }
    }

    public sealed partial class SlimeLife
    {
        RanchStation.Instance calledBy;
        RanchCallProgress progressToRanch;
        float ranchRetry;
        internal bool RanchBlocked=>paid || deathStarted || Splitting || Held || ranchRetry>0 ||
            BurstActive || BurstGoal>=0 || (popCharged && species?.Key=="Pop");

        void ReleaseCall()
        {
            calledBy=null;
            var station=ranchMonitor?.TargetRanchStation;
            if(station!=null && station.IsRunning() && station.IsCritterInQueue(ranchMonitor))
                station.Abandon(ranchMonitor);
        }
        void TickRanchCall(float dt)
        {
            if(ranchRetry>0)ranchRetry-=dt;
            if(ranchMonitor==null)ranchMonitor=gameObject.GetSMI<RanchableMonitor.Instance>();
            var station=ranchMonitor?.TargetRanchStation;
            if(station==null || !station.IsRunning() || !station.IsCritterInQueue(ranchMonitor)){
                calledBy=null;return;
            }
            if(RanchBlocked){ReleaseCall();return;}
            if(!station.HasRancher || !station.IsRancherReady || station.ActiveRanchable!=null){
                calledBy=null;return;
            }
            if(calledBy!=station){
                calledBy=station;
                progressToRanch=default;
                Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
            }
            int target=station.GetRanchNavTarget();
            int cost=Grid.IsWorldValidCell(target)?ranchMonitor.NavComponent.GetNavigationCost(target):-1;
            if(progressToRanch.Expired(cost,dt)){
                ranchRetry=5f;
                ReleaseCall();
            }
        }
    }
}
