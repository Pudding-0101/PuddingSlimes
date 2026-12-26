namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // Reservation can precede the rancher's arrival. Yield only on the native
        // call, then stay out of the way while queued, walking or on the table.
        // The station clears IsRancherReady when the first critter arrives.
        private RanchableMonitor.Instance ranchMonitor;
        internal bool RanchBusy
        {
            get
            {
                if(baby) return false;
                if(ranchMonitor==null) ranchMonitor=gameObject.GetSMI<RanchableMonitor.Instance>();
                var station=ranchMonitor?.TargetRanchStation;
                if(station==null || !station.IsRunning()) return false;
                return ranchMonitor.ShouldGoGetRanched() || ranchMonitor.States?.IsRunning()==true;
            }
        }
    }
}
