using System;

namespace Pudding.Slimes.Chemistry
{
    // A proposed joint debit. The caller supplies all rates and accepts the
    // proposed progress only after reserving and consuming BOTH real inputs.
    public readonly struct CrystalBedStep
    {
        public readonly double NextProgress;
        public readonly double GelKg;
        public readonly double ConcentrateKg;
        CrystalBedStep(double progress, double gel, double concentrate)
        {
            NextProgress = progress;
            GelKg = gel;
            ConcentrateKg = concentrate;
        }

        static bool Positive(double value) => value > 0 && value < double.PositiveInfinity;

        // requestedAdvance is the fraction of a whole batch allowed this tick,
        // after bed and environment modifiers. Supply zero to pause growth.
        public static bool TryPlan(double progress, double requestedAdvance,
            double gelPerBatch, double concentratePerBatch,
            double gelAvailable, double concentrateAvailable, out CrystalBedStep step)
        {
            step = default;
            if (!(progress >= 0 && progress < 1) || !Positive(requestedAdvance) ||
                !Positive(gelPerBatch) || !Positive(concentratePerBatch) ||
                !Positive(gelAvailable) || !Positive(concentrateAvailable)) return false;

            double advance = Math.Min(1 - progress, requestedAdvance);
            advance = Math.Min(advance, gelAvailable / gelPerBatch);
            advance = Math.Min(advance, concentrateAvailable / concentratePerBatch);
            double next = Math.Min(1, progress + advance);
            if (next <= progress) return false;
            double gel = Math.Min(gelAvailable, advance * gelPerBatch);
            double concentrate = Math.Min(concentrateAvailable, advance * concentratePerBatch);
            if (!Positive(gel) || !Positive(concentrate)) return false;
            step = new CrystalBedStep(next, gel, concentrate);
            return true;
        }
    }
}
