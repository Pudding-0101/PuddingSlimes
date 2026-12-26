using System;
using KSerialization;
using Klei;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // Inject at spawn, including save restoration. No base speed or grade limits live here.
    public interface ICrystalBedRules
    {
        bool Recipe(bool royalBed, bool royalProduct, out CrystalBedRecipe recipe);
        // Return a zero rate to hold the crop. The three measures can encode a
        // nonlinear response to the conditions at this tick (e.g. time in range).
        bool Evaluate(bool royalProduct, float kelvin, float gasKg, int lux,
            out double rate, out CrystalBedExposure measures);
        int Grade(bool royalProduct, CrystalBedExposure weightedExposure);
    }

    public struct CrystalBedRecipe
    {
        public float GelKg, ConcentrateKg, ProductKg;
        public double Seconds;
    }

    public struct CrystalBedExposure
    {
        public double Temperature, Pressure, Light;
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class CrystalBedController : KMonoBehaviour, ISim200ms
    {
        [Serialize] long batch;
        [Serialize] bool active, royal, originalBed;
        [Serialize] string concentrate;
        [Serialize] float gelTotal, concentrateTotal, yieldKg;
        [Serialize] double seconds, progress, gelPaid, concentratePaid;
        [Serialize] double temperature, pressure, light, inputKgK;
        [Serialize] byte disease;
        [Serialize] int germs, grade;

        Storage gelBin, fluidBin;
        KBatchedAnimController animator;
        CrystalBedMotion motion;
        ICrystalBedRules rules;
        int sampleCell;
        bool busy;

        public bool Active => active;
        public bool Mature => active && progress >= 1;
        public bool RoyalProduct => active && royal;
        public long Ticket => batch;
        public double Progress => progress;

        // Called on the actual spawned instance. Select the open tray cell and
        // dedicated storage components externally, independently of footprint.
        public bool Bind(bool royalBed, Storage gel, Storage fluid, string concentrateTag,
            int trayCell, ICrystalBedRules policy)
        {
            if (busy || gel == null || fluid == null || gel == fluid || policy == null ||
                string.IsNullOrWhiteSpace(concentrateTag) || !Grid.IsValidCell(trayCell) ||
                (active && (originalBed != royalBed || concentrateTag != concentrate))) return false;
            gelBin = gel;
            fluidBin = fluid;
            concentrate = concentrateTag;
            sampleCell = trayCell;
            rules = policy;
            // Empty beds pre-open a batch before supplies arrive. Keep the saved
            // quantities once either ingredient has been debited, even at 0% progress.
            if (active && !royal && progress == 0 && gelPaid == 0 && concentratePaid == 0 &&
                rules.Recipe(royalBed, royal, out var current) && Positive(current.GelKg))
                gelTotal = current.GelKg;
            animator = GetComponent<KBatchedAnimController>();
            motion = new CrystalBedMotion(royalBed);
            RestorePose();
            return true;
        }

        void RestorePose()
        {
            motion?.Show(animator, !active ? CrystalBedMotion.Stage.Empty :
                Mature ? CrystalBedMotion.Stage.Mature : CrystalBedMotion.Stage.Growing,
                RoyalProduct, progress);
        }

        static bool Valid(double value) => value >= 0 && value < double.PositiveInfinity;
        static bool Positive(double value) => Valid(value) && value > 0;
        public bool Begin(bool royalProduct)
        {
            if (busy || active || rules == null || batch == long.MaxValue ||
                (royalProduct && !motion.RoyalBed)) return false;
            busy = true;
            try
            {
                if (!rules.Recipe(motion.RoyalBed, royalProduct, out var recipe) ||
                    !Positive(recipe.GelKg) || !Positive(recipe.ConcentrateKg) ||
                    !Positive(recipe.ProductKg) || !Positive(recipe.Seconds)) return false;
                batch++;
                originalBed = motion.RoyalBed;
                royal = royalProduct;
                gelTotal = recipe.GelKg;
                concentrateTotal = recipe.ConcentrateKg;
                yieldKg = recipe.ProductKg;
                seconds = recipe.Seconds;
                progress = gelPaid = concentratePaid = temperature = pressure = light = inputKgK = 0;
                disease = byte.MaxValue;
                grade = germs = 0;
                active = true;
                RestorePose();
                return true;
            }
            finally { busy = false; }
        }

        // Storage consumes Units. Only material stacks whose unit is one kg
        // are compatible. Sum in double to resolve a small debit on a large pile.
        static double Available(Storage bin, Tag tag)
        {
            double kg = 0;
            foreach (var item in bin.items)
            {
                if (item == null || !item.HasTag(tag)) continue;
                var e = item.GetComponent<PrimaryElement>();
                if (e == null || e.MassPerUnit != 1f || !Valid(e.Mass)) return double.NaN;
                kg += e.Mass;
            }
            return kg;
        }

        // Single precision storage can round a sub-ULP debit back to the
        // original mass. Debit one representable step and carry it as credit.
        const double SingleSpacing = 1.0 / 8388608;
        static float Representable(Storage bin, Tag tag, float ask)
        {
            foreach (var item in bin.items)
            {
                if (item == null || !item.HasTag(tag)) continue;
                var mass = item.GetComponent<PrimaryElement>().Mass;
                if (mass <= 0) continue;
                if ((float)(mass - ask) == mass)
                    return (float)(mass * SingleSpacing);
                break;
            }
            return ask;
        }

        void Debit(Storage bin, Tag tag, double due, ref double paid)
        {
            if (!Positive(due)) return;
            double before = Available(bin, tag);
            float ask = (float)Math.Min(due, before);
            if (!Positive(ask)) return;
            ask = Representable(bin, tag, ask);
            bin.ConsumeAndGetDisease(tag, ask, out float taken, out var infection, out float kelvin);
            if (!Positive(taken)) return;
            double removed = before - Available(bin, tag);
            if (!Positive(removed)) return;
            // Credit only this request. A callback may also have removed inventory.
            double kg = Math.Abs(removed - taken) <= before * SingleSpacing
                ? removed : Math.Min(removed, (double)taken);
            paid += kg;
            inputKgK += kg * kelvin;
            if (infection.count <= 0) return;
            var old = new SimUtil.DiseaseInfo { idx = disease, count = germs };
            var merged = SimUtil.CalculateFinalDiseaseInfo(old, infection);
            disease = merged.idx;
            germs = merged.count;
        }

        public void Sim200ms(float dt)
        {
            if (busy || !active || Mature || rules == null || !Positive(dt) ||
                gelBin == null || fluidBin == null || !Grid.IsValidCell(sampleCell)) return;
            busy = true;
            try
            {
                var element = Grid.Element[sampleCell];
                if (element == null || !rules.Evaluate(royal, Grid.Temperature[sampleCell],
                    element.IsGas ? Grid.Mass[sampleCell] : 0f, Grid.LightIntensity[sampleCell],
                    out double rate, out var measures) || !Positive(rate) ||
                    !Valid(measures.Temperature) || !Valid(measures.Pressure) || !Valid(measures.Light)) return;
                Tag gel = royal ? "PuddingRoyalGel" : "PuddingSlimeGel";
                Tag liquid = concentrate;
                double ga = Available(gelBin, gel), ca = Available(fluidBin, liquid);
                if (!Valid(ga) || !Valid(ca)) return;
                // If a synchronous storage callback interrupted the second debit,
                // its partner's paid mass remains credited across ticks and saves.
                double creditGel = Math.Max(0, gelPaid - progress * gelTotal);
                double creditFluid = Math.Max(0, concentratePaid - progress * concentrateTotal);
                if (!CrystalBedStep.TryPlan(progress, dt * rate / seconds, gelTotal, concentrateTotal,
                    ga + creditGel, ca + creditFluid, out var plan)) return;
                Debit(gelBin, gel, plan.GelKg - creditGel, ref gelPaid);
                Debit(fluidBin, liquid, plan.ConcentrateKg - creditFluid, ref concentratePaid);
                double next = Math.Min(plan.NextProgress,
                    Math.Min(gelPaid / gelTotal, concentratePaid / concentrateTotal));
                if (next <= progress) return;
                double delta = next - progress;
                temperature += delta * measures.Temperature;
                pressure += delta * measures.Pressure;
                light += delta * measures.Light;
                progress = next;
                RestorePose();
            }
            finally { busy = false; }
        }

        // Called by the external harvest Workable. Its animation never creates items.
        public bool HarvestPose(long ticket, double workProgress)
        {
            return !busy && Mature && ticket == batch && motion != null &&
                motion.Show(animator, CrystalBedMotion.Stage.Harvest, royal, workProgress);
        }

        public void CancelHarvest(long ticket)
        {
            if (!busy && Mature && ticket == batch) RestorePose();
        }

        // Only the successful work-completion callback may call this. Store the
        // discrete result before instantiation so a missing prefab cannot reroll it.
        public bool TryHarvest(long ticket)
        {
            if (busy || !Mature || ticket != batch || rules == null) return false;
            busy = true;
            try
            {
                if (grade == 0)
                {
                    var totals = new CrystalBedExposure { Temperature = temperature,
                        Pressure = pressure, Light = light };
                    int selected = rules.Grade(royal, totals);
                    if (selected < 1 || selected > 6) return false;
                    grade = selected;
                }
                string id = (royal ? "PuddingRoyalCrystal" : "PuddingSlimeCrystal") + grade;
                var prefab = Assets.GetPrefab(id);
                if (prefab == null || prefab.GetComponent<PrimaryElement>() == null) return false;
                float kelvin = (float)(inputKgK / (gelPaid + concentratePaid));
                if (!Positive(kelvin)) return false;
                var position = transform.GetPosition();
                position.z = Grid.GetLayerZ(Grid.SceneLayer.Ore);
                var drop = Util.KInstantiate(prefab, position);
                if (drop == null) return false;
                var element = drop.GetComponent<PrimaryElement>();
                element.Mass = yieldKg;
                element.Temperature = kelvin;
                if (germs > 0) element.AddDisease(disease, germs, "CrystalBed.Harvest");
                // Close the ticket before activation or merge callbacks can re-enter.
                active = false;
                progress = 0;
                drop.SetActive(true);
                return true;
            }
            finally
            {
                busy = false;
                RestorePose();
            }
        }
    }
}
