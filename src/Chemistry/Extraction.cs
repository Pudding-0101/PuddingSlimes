using System;

namespace Pudding.Slimes.Chemistry
{
    // The solvent choice is independent of the powder tier.
    internal static class Solvents
    {
        internal const int KgPerBatch = 50;
        internal const int LegacyKgPerBatch = 2;
        internal const string Ethanol = "Ethanol", PlantOil = "PuddingPlantOil",
            Royal = "PuddingRoyalSolvent";

        internal static double BaseRate(string id) => Extraction.Assay(id,0,false)/10000d;
    }

    // Quality is part of the prefab ID. There is no second hidden purity stat.
    internal static class Extraction
    {
        // Dissolution still makes 10 kg at a time. All continuous throughput
        // and bottling thresholds are expressed per 100 kg of solution.
        internal const int FeedKg = 100;
        internal const int ActiveKg = FeedKg * CoreProcessing.PowderKg / CoreProcessing.SolutionKg;
        internal const int ExtractCapacity = Solvents.KgPerBatch + ActiveKg;
        internal static bool FullCharge(double feed,double solvent) =>
            feed>=FeedKg && solvent>=Solvents.KgPerBatch;
        internal const int Grades = 4;
        internal const int LastSlot = 2 * Grades;
        internal static bool ValidGrade(int grade) => grade >= 1 && grade <= Grades;
        // Keep the existing art and save IDs for Poor, Common, Refined and Perfect.
        internal static int PrefabGrade(int grade)
        {
            if (!ValidGrade(grade)) throw new ArgumentOutOfRangeException(nameof(grade));
            return grade <= 2 ? grade : grade == 3 ? 4 : 6;
        }
        internal static int Compact(int raw) => raw == 6 ? 4 : raw >= 4 ? 3 : raw >= 2 ? 2 : 1;
        internal static int MigrateSlot(int old) => old == 0 ? 0 :
            (old > 6 ? Grades : 0) + Compact(1+(old-1)%6);
        internal static string Prefab(bool royal,int raw) =>
            (royal ? "PuddingRoyalCrystal" : "PuddingSlimeCrystal") + raw;
        internal static string Crystal(bool royal, int grade) => Prefab(royal,PrefabGrade(grade));
        internal static bool Identify(string prefab, out bool royal, out int grade)
        {
            royal = false;
            grade = 0;
            if (string.IsNullOrEmpty(prefab)) return false;
            int q = prefab[prefab.Length - 1] - '0';
            if (q < 1 || q > 6) return false;
            if (prefab == Prefab(true, q)) royal = true;
            else if (prefab != Prefab(false, q)) return false;
            grade = Compact(q);
            return true;
        }

        internal static int Bit(bool royal, int grade)
        {
            if (!ValidGrade(grade)) throw new ArgumentOutOfRangeException(nameof(grade));
            return 1 << ((royal ? Grades : 0) + grade - 1);
        }
        internal static int ChooseGrade(bool royal, int allowed, int available, bool bestFirst)
        {
            for (int i = 0; i < Grades; i++)
            {
                int q = bestFirst ? Grades - i : i + 1;
                if ((allowed & available & Bit(royal, q)) != 0) return q;
            }
            return 0;
        }
        internal readonly struct Split
        {
            internal readonly double Rate, InExtract, ExtractMass, RaffinateMass;
            internal double InRaffinate => 0;
            internal Split(double baseKg, double activeKg, double solventKg, double fraction)
            {
                Rate = fraction;
                InExtract = activeKg * fraction;
                ExtractMass = solventKg + InExtract;
                // Material that fails to transfer is spent. It retains mass only.
                RaffinateMass = baseKg - InExtract;
            }
        }
        // Integer hundredths of a percentage point, including the old assays.
        internal static int BonusHundredths(bool royal,int grade)
        {
            if(!ValidGrade(grade))throw new ArgumentOutOfRangeException(nameof(grade));
            return 250 * ((royal ? Grades : 0) + grade);
        }
        internal static int Assay(string medium, int slot, bool old)
        {
            if(slot<0 || slot>(old ? 12 : LastSlot))return 0;
            int basis=medium==Solvents.Ethanol?(old?4000:3000):medium==Solvents.PlantOil?
                (old?6500:5500):medium==Solvents.Royal?(old?8500:8000):0;
            if(basis==0 || slot==0)return basis;
            if(old)return basis + (slot>6?15:10)*(10+18*((slot-1)%6));
            return basis + BonusHundredths(slot>Grades,1+(slot-1)%Grades);
        }
        // Only fresh feed with a positive assay can enter the extractor.
        internal static bool TrySplit(double feedKg, double activeKg, double solventKg,
            string medium, string catalyst, out Split split, bool previous=false)
        {
            split = default;
            bool old=previous || feedKg==CoreProcessing.SolutionKg;
            int slot=0;
            bool validCharge = (feedKg==FeedKg && solventKg==Solvents.KgPerBatch) ||
                (feedKg==CoreProcessing.SolutionKg && solventKg==Solvents.LegacyKgPerBatch);
            if (!(validCharge && activeKg > 0 && activeKg <= feedKg &&
                feedKg + solventKg < double.PositiveInfinity && Solvents.BaseRate(medium)>0)) return false;
            if (!string.IsNullOrEmpty(catalyst))
            {
                if (!Identify(catalyst, out bool royal, out int q)) return false;
                slot=old ? (royal?6:0)+catalyst[catalyst.Length-1]-'0' : (royal?Grades:0)+q;
            }
            split = new Split(feedKg, activeKg, solventKg, Assay(medium,slot,old)/10000d);
            return true;
        }
    }

    internal static class CoreProcessing
    {
        static readonly string[] Inputs = { "PuddingBasicCore", "PuddingMidCore", "PuddingHighCore", "PuddingRainbowCore" };
        static readonly int[] Yields = { 0, 2, 5, 10 };
        internal const int CoreKg = 10, WaterKg = 9, PowderKg = 1, SolutionKg = PowderKg + WaterKg;
        internal static string Input(int level) => Inputs[level];
        internal static int Dust(int level) => Yields[level];
        internal static int Sand(int level) => CoreKg - Dust(level);
        internal static string Powder(int level) => level >= 1 && level <= 3 ? "PuddingCorePowder" + level : null;
        internal static string Solution(int level) => level >= 1 && level <= 3 ? "PuddingCoreSolution" + level : null;
        internal static string Slurry(int level) => level >= 1 && level <= 3 ? "PuddingSlimeEssence" + level : null;
    }
}
