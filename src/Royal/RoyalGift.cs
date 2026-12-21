using System;

namespace Pudding.Slimes
{
    // Kept separate from Diet.Info: gifts never credit calories or produce royal gel.
    internal readonly struct RoyalGift
    {
        internal readonly string id,art;
        // A ten-kilogram award of N points is exactly N tenths per kilogram.
        internal readonly int tenthsPerKg,kg;
        private RoyalGift(string suffix,int pointsPerTenKg)
        {
            id="Pudding"+suffix;
            art="pudding_item_"+suffix.ToLowerInvariant();
            tenthsPerKg=pointsPerTenKg;
            // This is a princess bite, not the mass used for crafting or deaths.
            kg=1;
        }

        internal static readonly RoyalGift[] All={
            new RoyalGift("BasicCore",2),new RoyalGift("MidCore",5),
            new RoyalGift("HighCore",10),new RoyalGift("LightCore",5),
            new RoyalGift("SteelCore",10),new RoyalGift("NuclearCore",10),
            new RoyalGift("RainbowCore",10),
            new RoyalGift("FiberFeed",5),new RoyalGift("MetalFeed",5),
            new RoyalGift("PlasticFeed",10),new RoyalGift("SteelFeed",10),
            new RoyalGift("ExperimentCore",20),new RoyalGift("StarlightCore",20)
        };

        internal const int DailyKg=10;
        internal static int Eaten(int cycle,int lastCycle,int savedKg)
        {
            if(cycle!=lastCycle) return 0;
            // Older saves have a last feeding cycle but no record of the core
            // type or mass. Retain their cooldown only for that same cycle.
            return savedKg<0 ? DailyKg : Math.Min(DailyKg,savedKg);
        }
        internal static bool Eligible(bool tame,bool free,int affinity,int eatenKg)
            => tame && free && affinity<100 && eatenKg>=0 && eatenKg<DailyKg;
        internal bool HasPortion(float freeKg,float totalKg,bool splits)
            => kg>0 && totalKg>=kg && freeKg>=kg && (splits || totalKg==kg);
        internal int AwardTenths(int previous) => Math.Min(1000,previous+kg*tenthsPerKg);
        internal static string Points(int tenths) =>
            (tenths/10m).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);
    }
}
