using System;
using System.Collections.Generic;

namespace Pudding.Slimes
{
    // Owned by a single synchronous chain. A launch or movement invalidates
    // the lookup. Consuming a shot never changes another cell's list.
    internal sealed class FlightCells<T>
    {
        readonly Dictionary<int,List<T>> buckets=new Dictionary<int,List<T>>();
        int revision;
        bool ready;
        internal List<T> At(int cell,int version,HashSet<T> flights,Func<T,int> position){
            if(!ready || version!=revision){
                buckets.Clear();
                foreach(var item in flights){
                    int c=position(item);
                    if(c<0)continue;
                    if(!buckets.TryGetValue(c,out var list))buckets[c]=list=new List<T>(1);
                    list.Add(item);
                }
                revision=version;
                ready=true;
            }
            buckets.TryGetValue(cell,out var result);
            return result;
        }
    }

    // Game currency is kJ throughout this file. The power grid adapter alone converts to J.
    internal static class BlastMath
    {
        // At 12 Happiness a full cycle has five scheduled bursts.
        internal const double TravelLead=8;
        internal static double Period(float happiness)=>happiness>0
            ? 60d+720d/Math.Min(12f,happiness) : double.PositiveInfinity;
        internal static double AdvanceBurst(double progress,float happiness,float dt)
        {
            if(!(progress>=0))progress=0;
            if(happiness>0 && dt>0)progress+=dt/Period(happiness);
            return progress>=1d-1e-9 ? 1d : progress;
        }
        internal static double Remaining(double progress,float happiness)=>
            happiness>0 ? Math.Max(0,1-progress)*Period(happiness) : double.PositiveInfinity;
        internal static int AdvanceAnger(float happiness,int ticks)=>happiness < -9f?ticks+1:0;
        internal const float ShotKg=10f,DispenserCapacityKg=200f;
        internal const int MaxShotCount=(int)(DispenserCapacityKg/ShotKg);
        internal static int ShotCount(int count)=>Math.Max(1,Math.Min(MaxShotCount,count));
        internal static float BatchKg(int count)=>ShotCount(count)*ShotKg;
        internal static float RefillBelow(int count)=>Math.Max(DispenserCapacityKg/2,BatchKg(count));
        internal static int RequestCount(bool high,bool green,int count,float stock)
            =>!high && green && stock>=BatchKg(count)?ShotCount(count):0;
        // Only secondary blasts check this. The launch fuse keeps running in flight.
        internal static bool CanChainFlight(int remainingSteps,bool supported)
            =>remainingSteps==0 && supported;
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
        // Only the increase over a single shot extends collection. Damage keeps
        // its own radius. Use the combined TNT mass at this particular epicentre.
        internal static int TntReachBonus(double kg)=>Radius((float)kg)-Radius(ShotKg);
    }
    // Each collector contributes once to each stand in its own collection area.
    internal struct BurstStand
    {
        internal int Cell,Cost,Count;
        internal double Energy;
        internal bool Found=>Count>0;
        internal bool Consider(Dictionary<int,BurstStand> stands,int cell,int cost,double offered,double space)
        {
            if(cell<0 || cost<0 || cost==int.MaxValue || !(offered>0))return false;
            stands.TryGetValue(cell,out var score);
            score.Cell=cell;score.Cost=cost;
            score.Count++;
            score.Energy+=Math.Min(offered,Math.Max(0,space));
            stands[cell]=score;
            if(score.Count<Count || score.Count==Count && (score.Energy<Energy ||
                score.Energy==Energy && (cost>Cost || cost==Cost && cell>=Cell)))return false;
            this=score;
            return true;
        }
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
        internal double BaseKJ => Origin==BlastOrigin.Pop ? 100 :
            Origin==BlastOrigin.ChargedPop ? 300 :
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
        internal int ReachFor(BlastPulse pulse)=>Reach+
            (pulse.Origin==BlastOrigin.Tnt?BlastMath.TntReachBonus(pulse.Kg):0);
        internal int PowerW => Royal ? 8000 : 2000;
        internal int Heat => Royal ? 32 : 8;
        internal int Capacity => Royal ? 4800 : 1200;
        internal bool Green(double kJ,int percent)=>100*kJ>=Capacity*percent;
        internal int OverheatC => Royal ? 475 : 275;

        internal double Offer(BlastPulse p,int world,int x,int y)
        {
            if(world!=p.World || p.Id<=0) return 0;
            int dx=p.X-x,dy=p.Y-y;
            int radius=ReachFor(p);
            if(dx < -radius || dx>radius || dy < -radius || dy>radius) return 0;
            double distance=Math.Sqrt(dx*dx+dy*dy);
            // Keep the original curve through five tiles. Beyond that point
            // continue smoothly below 20% instead of reaching zero at tile six.
            double efficiency=distance<=5?1-.2*Math.Max(0,distance-1):.2/(distance-4);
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
