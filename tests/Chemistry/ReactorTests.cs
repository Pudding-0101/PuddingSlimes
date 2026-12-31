using System;

namespace Pudding.Slimes.Chemistry
{
    internal static class ReactorTests
    {
        static int count;
        static void Check(bool ok,string rule)
        {
            ++count;
            if(!ok)throw new InvalidOperationException(rule);
        }
        static void Close(double a,double b,string name)
        {
            Check(Math.Abs(a-b)<1e-6,name+" "+a+" vs "+b);
        }
        static ReactorCycle Hot(bool liquid=false)
        {
            return new ReactorCycle{
                Dt=.2,FeedA=ReactorCycle.NShare,FeedB=ReactorCycle.HShare,Iron=5,Room=1,Litres=30,
                FeedK=723.15,FeedCapacity=3.38,
                Liquid=liquid,GasCp=2.244,LiquidCp=4.414,Melt=195.42,Boil=239.81,
                CoolK=liquid?205:293.15,CoolKg=2,CoolCp=liquid?8.44:4.179,CoolBoil=liquid?710:372.5,Cooler=CoolerState.Bypass
            };
        }
        static void Validate(ReactorCycle t)
        {
            Check(t.Watts>=0 && t.Watts<=2000.00001 && t.Made>=0 && t.Rate<=.25000001,"power and mass");
            Check((t.Made*ReactorCycle.IronRatio<=t.Iron+1e-9) && t.Made<=t.Room+1e-9 &&
                t.Made*ReactorCycle.NShare<=t.FeedA+1e-9 && t.Made*ReactorCycle.HShare<=t.FeedB+1e-9,"inventory");
            Check(t.ChamberK<=Math.Max(t.FeedK,723.15)+1e-6,"heater ceiling");
            Close(t.Made*(ReactorCycle.NShare+ReactorCycle.HShare),t.Made,"mass balance");
            if(t.Watts>0)Close((t.Watts-120)*t.Dt,t.Compression+t.Heating/1.2,"power balance");
            double heat=t.Compression+t.Heating+t.Made*ReactorCycle.HeatPerKg;
            double hot=t.FeedCapacity*(t.ChamberK-t.FeedK);
            if(t.Made>0){
                Check(t.State==ReactionState.Running && t.Pressure<=20.0001,"operating state");
                Check(t.Liquid?t.ProductK>t.Melt+3 && t.ProductK<t.Boil-3:t.ProductK>t.Boil+3,"product phase");
                Check(t.ReturnK<t.CoolBoil-3 && t.ReturnK>=t.CoolK,"safe return");
                Close(t.HeatRemoved,t.CoolCp*t.CoolKg*(t.ReturnK-t.CoolK),"coolant balance");
                double sensible=t.Liquid?(t.ChamberK-t.Boil)*t.GasCp+(t.Boil-t.ProductK)*t.LiquidCp:
                    (t.ChamberK-t.ProductK)*t.GasCp;
                Close(heat+t.Made*sensible,hot+t.HeatRemoved,"reaction and cooling");
                Check(t.ProductK+1e-6>=t.ReturnK,"no reverse transfer");
            }else{
                Close(heat,hot,"retained heat");
                Close(t.ReturnK,t.CoolK,"idle bypass");
            }
        }
        static void Stop(ReactorCycle t,ReactionState state,CoolerState cooler=CoolerState.Bypass)
        {
            t.Plan();Validate(t);
            Check(t.State==state && t.Cooler==cooler && t.Watts==0 && t.Made==0,"stop "+state+"/"+cooler);
        }
        static int Main()
        {
            try { Run();return 0; }
            catch(Exception error){ Console.Error.WriteLine(error.Message);return 1; }
        }
        static void Run()
        {
            var t=Hot();t.Plan();Validate(t);Close(t.Rate,.25,"gas");Close(t.ReturnK,t.ProductK,"balanced gas");
            t=Hot(true);t.Plan();Validate(t);Close(t.Rate,.25,"liquid");Close(t.ReturnK,t.ProductK,"balanced liquid");
            foreach(var mode in new[]{ReactionState.Paused,ReactionState.Offline,ReactionState.Automation}){
                t=Hot();t.State=mode;Stop(t,mode);
            }
            t=Hot();t.FeedA=0;Stop(t,ReactionState.Nitrogen);
            t=Hot();t.FeedB=0;Stop(t,ReactionState.Hydrogen);
            t=Hot();t.Iron=0;Stop(t,ReactionState.Iron);
            t=Hot();t.Room=0;Stop(t,ReactionState.Product);
            foreach(var c in new[]{CoolerState.Inlet,CoolerState.Return}){
                t=Hot();t.Cooler=c;t.CoolKg=0;Stop(t,ReactionState.Cooling,c);
            }
            t=Hot();t.CoolK=t.CoolBoil-3;Stop(t,ReactionState.Cooling,CoolerState.Hot);
            t=Hot(true);t.CoolK=293;Stop(t,ReactionState.Cooling,CoolerState.CannotCondense);
            t=Hot();t.CoolKg=.1;t.Plan();Validate(t);
            Check(t.Cooler==CoolerState.Limited && t.Made>0 && t.Rate<.25,"rate reduction");
            foreach(bool liquid in new[]{false,true}){
                t=Hot(liquid);t.CoolK=165;t.CoolCp=9;t.Plan();Validate(t);
                Close(t.ProductK,(liquid?t.Melt:t.Boil)+3.002,"bypass floor");
                t=Hot(liquid);t.Room=.01;t.Plan();Validate(t);Close(t.Made,.01,"partial room");
                t=Hot(liquid);t.Iron=.00005;t.Plan();Validate(t);Close(t.Made,.01,"last iron");
            }
            var rnd=new Random(123);
            for(int i=0;i<5000;i++){
                t=Hot(i%2==0);
                t.Litres=2+rnd.NextDouble()*35;t.FeedK=100+rnd.NextDouble()*700;
                t.FeedA*=rnd.NextDouble();t.FeedB*=rnd.NextDouble();t.FeedCapacity=t.FeedA*1.04+t.FeedB*14.3;
                t.CoolK=65+rnd.NextDouble()*(t.Liquid?180:320);
                t.CoolCp=.4+rnd.NextDouble()*9;t.CoolKg=rnd.NextDouble()*2;
                t.Iron=.001*rnd.NextDouble();t.Room=.2*rnd.NextDouble();
                t.Plan();Validate(t);
            }
            // Refill each tick at room temperature. A saved piston volume must not
            // incur repeated compression work or stall the next full cycle.
            t=Hot();t.FeedK=293.15;
            double total=0;
            for(int i=0;i<3020;i++){
                t.State=ReactionState.Ready;t.Plan();Validate(t);
                if(i==0)Check(t.Made==0 && t.Heating>0,"cold start");
                if(i>=20)total+=t.Made;
                t.FeedK=t.ChamberK*(1-t.Made)+293.15*t.Made;
            }
            Close(total,150,"one full cycle");
            Close(total*ReactorCycle.IronRatio,.75,"rust mass");
            Console.WriteLine("PASS reactor process: "+count+" checks, blocked ports, 5000 thermal cases, 150 kg per cycle, 750 g rust");
        }
    }
}
