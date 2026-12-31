using System;

namespace Pudding.Slimes.Chemistry
{
    internal enum ReactionState { Ready, Paused, Automation, Offline, Nitrogen, Hydrogen, Iron,
        Product, Cooling, Heating, Compressing, Running }
    internal enum CoolerState { Idle, Inlet, Return, Hot, CannotCondense, Bypass, Limited, Exchanging }

    // A single tick. Mass in kg, heat in kDTU, temperature in K, pressure in MPa.
    // Keep planning side effect free: a blocked outlet must never consume an ingredient.
    internal struct ReactorCycle
    {
        internal const double Nameplate=.25, IronRatio=.005, RatedWatts=2000, BaseWatts=120;
        internal const double TargetK=723.15, TargetMPa=20, RestLitres=30, MinimumLitres=2;
        internal const double HeatPerKg=2710, Heater=1.2, Safety=3;
        internal const double NShare=14.0/17, HShare=3.0/17;
        internal double Dt,FeedA,FeedB,Iron,Room,FeedK,FeedCapacity,Litres;
        internal double CoolKg,CoolK,CoolCp,CoolBoil,GasCp,LiquidCp,Boil,Melt;
        internal bool Liquid;
        internal ReactionState State;
        internal CoolerState Cooler;
        internal double Made,Watts,ChamberK,ProductK,ReturnK,HeatRemoved,Compression,Heating;
        double GasVolumeFactor(double a,double b)=>8.31446*(a/28.014+b/2.016);
        internal double GasR=>GasVolumeFactor(FeedA,FeedB);
        internal double Pressure=>Litres>0?GasR*ChamberK/Litres:0;
        internal double Rate=>Dt>0?Made/Dt:0;
        internal double Load=>State==ReactionState.Compressing?1:Rate/Nameplate;
        internal static bool Valid(double v)=>v>0 && !double.IsInfinity(v);

        internal void Plan()
        {
            Made=Watts=HeatRemoved=Compression=Heating=ProductK=0;
            ChamberK=FeedK;ReturnK=CoolK;
            if(!Valid(Litres) || !(FeedA+FeedB>0))Litres=RestLitres;
            if(State!=ReactionState.Ready || !Valid(Dt))return;
            if(!Valid(FeedA)){State=ReactionState.Nitrogen;return;}
            if(!Valid(FeedB)){State=ReactionState.Hydrogen;return;}
            if(!(Iron>0)){State=ReactionState.Iron;return;}
            if(!(Room>0)){State=ReactionState.Product;return;}
            State=ReactionState.Cooling;
            if(!Valid(CoolKg) || !Valid(CoolK) || !Valid(CoolCp) || !Valid(CoolBoil) ||
                !Valid(FeedK) || !Valid(FeedCapacity) || !Valid(LiquidCp) ||
                !Valid(GasCp) || !Valid(Melt) || !(Boil>Melt+2*Safety) || !Valid(Boil))return;
            double high=CoolBoil-Safety-.002;
            if(CoolK>=high || CoolK>=TargetK){Cooler=CoolerState.Hot;return;}
            if(Liquid && CoolK>=Boil-Safety-.002){Cooler=CoolerState.CannotCondense;return;}

            // Compute piston work at the current gas inventory. It is paid once
            // per stroke, not anew each time a retained parcel is inspected.
            double hot=Math.Max(FeedK,TargetK),r=GasR;
            double desired=Math.Max(MinimumLitres,r*hot/TargetMPa);
            double energy=(RatedWatts-BaseWatts)*Dt;
            double need=FeedCapacity*(hot-FeedK);
            double exchangeCap=CoolKg*CoolCp;
            double ceiling=Math.Min(high,Liquid?Boil-Safety-.002:hot);
            double capacity=exchangeCap*(ceiling-CoolK);
            double work=Math.Min(Math.Min(energy*.5,need+capacity*.4),r*FeedK*Math.Max(0,Math.Log(Litres/desired)));
            double nextVolume=Math.Max(desired,Litres*Math.Exp(-work/(r*FeedK)));
            double a=NShare,b=HShare;
            double goal=Math.Min(Math.Min(Nameplate*Dt,Room),Math.Min(FeedA/a,FeedB/b));
            goal=Math.Min(goal,Iron/IronRatio);
            goal=Math.Min(goal,Nameplate*Dt*Math.Min(1,r*hot/(nextVolume*TargetMPa)));
            if(!Valid(goal))return;

            // Flow work for replacement gas. Compression and reaction heat
            // offset preheating first. Only the excess reaches the condenser.
            double drive=GasVolumeFactor(a,b)*FeedK*Math.Log(TargetMPa/.1);
            double floor=(Liquid?Melt:Boil)+Safety+.002;
            double cp=Liquid?LiquidCp:GasCp;
            // Piecewise sensible heat, continuous at the boiling point, no latent heat.
            double reference=Liquid?Boil+(hot-Boil)*GasCp/LiquidCp:hot;
            double duty=cp*Math.Max(0,reference-ceiling);
            double allowed=duty>0?capacity/duty:goal;
            allowed=Math.Min(allowed,(capacity+need-work)/(duty+drive+HeatPerKg));
            double amount=Math.Min(goal,Math.Min(allowed,(energy-work)/drive));
            if(!(amount>=.000001)){
                if(need>work && energy>=work){
                    Compression=work;
                    Heating=Math.Min(need-work,(energy-work)*Heater);
                    ChamberK=Math.Min(hot,FeedK+(Compression+Heating)/FeedCapacity);
                    Litres=nextVolume;
                    Watts=BaseWatts+(Compression+Heating/Heater)/Dt;
                    State=ReactionState.Heating;
                }else Cooler=CoolerState.Limited;
                return;
            }
            double compression=work+amount*drive;
            double excess=amount*HeatPerKg+compression-need;
            double heater=Math.Max(0,-excess);
            double power=BaseWatts+(compression+heater/Heater)/Dt;
            if(power>RatedWatts+.0001){
                // Warm the feed first. Retain all gas and the new piston position.
                Compression=Math.Min(work,need);
                Heating=Math.Min(need-Compression,(energy-Compression)*Heater);
                Litres=Math.Max(desired,Litres*Math.Exp(-Compression/(r*FeedK)));
                Watts=BaseWatts+(Compression+Heating/Heater)/Dt;
                ChamberK=FeedK+(Compression+Heating)/FeedCapacity;
                State=Compression>0?ReactionState.Compressing:ReactionState.Heating;
                return;
            }
            double equilibrium=(exchangeCap*CoolK+amount*cp*reference+Math.Max(0,excess))/(exchangeCap+amount*cp);
            double product=Math.Max(floor,equilibrium);
            double heat=amount*cp*(reference-product)+Math.Max(0,excess);
            double back=CoolK+heat/exchangeCap;
            if(!Valid(product) || !Valid(back) || heat<0 || back>high+.0001 ||
                (Liquid && product>Boil-Safety-.001)){Cooler=CoolerState.Limited;return;}
            Made=amount;ProductK=product;ReturnK=back;HeatRemoved=heat;
            Compression=compression;Heating=heater;Watts=Math.Min(RatedWatts,power);
            ChamberK=hot;Litres=nextVolume;State=ReactionState.Running;
            Cooler=amount+.0000001<goal && allowed<goal?CoolerState.Limited:CoolerState.Exchanging;
        }
    }
}
