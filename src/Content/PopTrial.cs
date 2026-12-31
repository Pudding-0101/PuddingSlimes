using System;

namespace Pudding.Slimes
{
    // The crystal carries the failure count. No building owns a separate counter.
    internal static class PopTrial
    {
        internal const string Input = "PuddingBlazingSteelSlimeCrystal";
        internal const string Output = "PuddingPopSlimeCrystal";
        internal const string Powder = "PuddingGunpowder";
        internal const string Token = "PuddingTNT";
        internal const int PowderKg = 50, SandKg = 40, BatchKg = PowderKg + SandKg;
        internal const float MixSeconds = 20f;
        internal const int MaxFailures = 49;
        internal const int AttemptKg=10, Seconds=4, Ticks=Seconds*5;
        // The order owns partial work. The crystal owns completed failures.
        internal static bool Advance(ref int ticks,bool ordered,bool loaded,bool running,float kg)
        {
            if(!ordered || !loaded){ticks=0;return false;}
            ticks=Math.Max(0,Math.Min(Ticks-1,ticks));
            if(!running || !(kg>=AttemptKg))return false;
            if(++ticks<Ticks)return false;
            ticks=0;
            return true;
        }
        internal static bool Settle(ref int failures,float spent,int roll)
        {
            if(spent!=AttemptKg)throw new ArgumentOutOfRangeException(nameof(spent));
            failures=Math.Max(0,Math.Min(MaxFailures,failures));
            if(Success(failures,roll))return true;
            failures++;
            return false;
        }
        internal static int Chance(int failures) => 2 * (Math.Max(0, Math.Min(MaxFailures, failures)) + 1);
        internal static bool Success(int failures, int roll)
        {
            if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            return roll < Chance(failures);
        }
    }
}
