using System;

namespace Pudding.Slimes
{
    // Game currency is kJ throughout this file. The power grid adapter alone converts to J.
    internal static class BlastMath
    {
        // Each positive point adds 0.2% per one-second roll, capped at 4%.
        internal const double HappyPerPoint=.002;
        internal static double HappyChance(float happiness)=>Math.Min(20,Math.Max(0,happiness))*HappyPerPoint;
        internal static bool CanRoll(bool cooling,float happiness,ref int ticks)
        {
            if(cooling || !(happiness>0)){ticks=0;return false;}
            if(++ticks<5)return false;
            ticks=0;return true;
        }
        internal static int AdvanceAnger(float happiness,int ticks)=>happiness < -10f?ticks+1:0;
        internal const float ShotKg=10f,DispenserCapacityKg=200f;
        internal const int MaxShotCount=(int)(DispenserCapacityKg/ShotKg);
        internal static int ShotCount(int count)=>Math.Max(1,Math.Min(MaxShotCount,count));
        internal static float BatchKg(int count)=>ShotCount(count)*ShotKg;
        internal static int RequestCount(bool high,bool green,int count,float stock)
            =>!high && green && stock>=BatchKg(count)?ShotCount(count):0;
        // Both Creeper species retain blast immunity at both ages.
        internal static float DamageTo(BlastOrigin source,bool happy,string prefab,float kg)
        {
            switch(prefab)
            {
                case "PuddingChargedPopSlime": case "PuddingChargedPopSlimeBaby":
                case "PuddingPopSlime": case "PuddingPopSlimeBaby":
                case "PuddingLightningSlime": case "PuddingLightningSlimeBaby": return 0;
            }
            switch(source)
            {
                // Apply the actual combined mass once, including partial stacks.
                case BlastOrigin.Tnt:return kg>0 && !float.IsInfinity(kg)?kg*.5f:0f;
                case BlastOrigin.Pop:return happy?5:10;
                case BlastOrigin.ChargedPop:return happy?10:50;
                default:return 0;
            }
        }
        internal static int Radius(float kg)=>kg>=160?8:kg>=80?7:kg>=40?6:kg>=20?5:4;
    }
    internal enum BlastOrigin { None, Tnt, Pop, ChargedPop }
    internal readonly struct BlastPulse
    {
        internal readonly long Id;
        internal readonly int World, X, Y;
        internal readonly BlastOrigin Origin;
        internal readonly double Kg;
        internal BlastPulse(long id,int world,int x,int y,BlastOrigin origin,double kg)
        { Id=id;World=world;X=x;Y=y;Origin=origin;Kg=kg; }
        internal double BaseKJ => Origin==BlastOrigin.Pop ? 300 :
            Origin==BlastOrigin.ChargedPop ? 600 :
            Origin==BlastOrigin.Tnt && Kg>0 && Kg<=float.MaxValue ? 6*Kg : 0;
    }

    internal readonly struct BlastSpec
    {
        internal readonly bool Royal;
        internal BlastSpec(bool royal) { Royal=royal; }
        // The left tile is the only collector. The right tile displays this same reserve.
        internal const int Width=2,Height=1,DriveX=0,BatteryX=1;
        internal const int MeterFrames=101;
        internal int MeterFrame(double kJ)
        {
            if(!(kJ>0))return 0;
            if(kJ>=Capacity)return MeterFrames-1;
            return Math.Max(1,Math.Min(MeterFrames-2,(int)Math.Floor(100*kJ/Capacity)));
        }
        internal int Reach => Royal ? 2 : 1;
        internal int PowerW => Royal ? 8000 : 2000;
        internal int Heat => Royal ? 32 : 8;
        internal int Capacity => Royal ? 4800 : 1200;
        internal bool Green(double kJ,int percent)=>100*kJ>=Capacity*percent;
        internal int OverheatC => Royal ? 475 : 275;

        internal double Offer(BlastPulse p,int world,int x,int y)
        {
            if(world!=p.World || p.Id<=0) return 0;
            int dx=p.X-x,dy=p.Y-y;
            if(dx < -Reach || dx>Reach || dy < -Reach || dy>Reach) return 0;
            double efficiency=1-0.2*Math.Max(0,Math.Sqrt(dx*dx+dy*dy)-1);
            return p.BaseKJ*(Royal?2:1)*efficiency;
        }
        // Only a single dispatcher emits increasing IDs in FIFO order. IDs are session-local.
        internal double Accept(BlastPulse p,int world,int x,int y,ref long last,ref double stored,out double lost)
        {
            lost=0;
            if(p.Id<=last) return 0;
            double offered=Offer(p,world,x,y);
            if(!(offered>0))return 0;
            last=p.Id;
            double taken=Math.Min(offered,Math.Max(0,Capacity-stored));
            stored+=taken;
            lost=offered-taken;
            return taken;
        }
        internal double Generate(ref double stored,double dt,bool enabled)
        {
            if(!enabled || !(dt>0) || !(stored>0))return 0;
            double kJ=Math.Min(stored,PowerW*.001*dt);
            stored-=kJ;
            if(stored<1e-8)stored=0;
            return kJ*1000;
        }
    }
}
