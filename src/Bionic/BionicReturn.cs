namespace Pudding.Slimes
{
    internal enum ReturnMode { Normal, Checking, Returning, Sleeping }
    internal enum ReturnPath { Pending, Found, Unreachable }
    internal static class BionicReturn
    {
        // Persist warned per unit. Reconcile the left-side entry separately on load.
        internal static ReturnMode Tick(bool inside, ReturnPath path, bool hasEnergy,
            ref bool warned, out bool notifyOnce)
        {
            notifyOnce=false;
            if(inside) { warned=false; return ReturnMode.Normal; }
            if(hasEnergy && path==ReturnPath.Pending) return ReturnMode.Checking;
            if(hasEnergy && path==ReturnPath.Found) return ReturnMode.Returning;
            notifyOnce=!warned;
            warned=true;
            return ReturnMode.Sleeping;
        }
        // Only use for a verified return route to an accessible in-range cell.
        // Coordinates relative to the bound charger. Native terrain checks still apply.
        internal static bool ReturnStep(int tier,int x,int y,int nx,int ny,bool ladder)
        {
            if(tier<1 || tier>4 || BionicRange.Inside(tier,x,y)) return false;
            long dx=(long)nx-x,dy=(long)ny-y;
            if(dx < -2 || dx>2 || dy < -1 || dy>1) return false;
            return BionicRange.Step(tier,0,0,(int)dx,(int)dy,ladder);
        }
    }
}
