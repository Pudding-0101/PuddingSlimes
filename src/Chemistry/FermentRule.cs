using System;

namespace Pudding.Slimes.Chemistry
{
    internal static class FermentRule
    {
        internal const double Gas=.2d, Limit=.08d, VentPerSecond=.00025d;
        internal static readonly double[] LegacyDays={2,1.5,2,2.5,2};
        internal static double Remaining(double net,double progress,double storedGas,double budget)=>net+(1-progress)*budget+storedGas;
        internal static double Rate(float kelvin)=>kelvin<283.15f || kelvin>303.15f?0:
            kelvin<288.15f || kelvin>298.15f?.5d:1d;
        internal static double VentFactor(bool blocked,float pressure)=>blocked || pressure>=3?0:pressure>=2?.5d:1d;
        internal static double Tick(double days,double budget,float k,double dt,double vent,ref double progress,ref double gas,out bool pop)
        {
            pop=false;
            if(!(dt>0) || WineSet.Hot(k))return 0;
            double inc=Math.Min(1-progress,dt*Rate(k)*(gas>=.8*Limit?.5:1)/(WineSet.Day*days));
            if(1d-progress-inc<1e-10)inc=1d-progress;
            progress=Math.Min(1,progress+inc);
            gas+=budget*inc;
            double release=Math.Min(gas,Math.Max(0,vent)*VentPerSecond*dt);
            gas-=release;
            if(gas>=Limit){pop=true;release+=gas;gas=0;}
            return release;
        }
    }
}
