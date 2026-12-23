using System;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // Old development saves may carry a tier and assay on residue. Only the
    // mass is meaningful for any waste, including those older batches.
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class CoreFeed
    {
        [Serialize] int tier;
        [Serialize] double mass, essence;
        [Serialize] bool residue;
        internal int Tier => residue ? 0 : tier;
        internal double Kg => mass;
        internal double EssenceKg => residue ? 0 : essence;
        internal bool IsRaffinate => residue;
        internal bool CanExtract => !residue && CoreProcessing.Solution(tier)!=null && ChemMath.Valid(mass)
            && essence>0 && essence<mass;
        internal string Recipe => CoreProcessing.Solution(Tier);

        internal static CoreFeed Fresh(int tier,double? powderFraction,bool legacy=false)
        {
            if (CoreProcessing.Solution(tier)==null || !(powderFraction>0 && powderFraction<=1)) return null;
            return new CoreFeed { tier=tier, mass=legacy?CoreProcessing.SolutionKg:Extraction.FeedKg,
                essence=(legacy?CoreProcessing.PowderKg:Extraction.ActiveKg)*powderFraction.Value };
        }
        internal static CoreFeed Waste(double kg)
            => kg>0 && ChemMath.Valid(kg) ? new CoreFeed { mass=kg, residue=true } : null;

        // Both machines discharge the same waste, regardless of origin.
        internal static CoreFeed Pool(CoreFeed left,CoreFeed right)
        {
            if (left==null || right==null || !left.ValidResidue || !right.ValidResidue) return null;
            return Waste(left.mass+right.mass);
        }
        bool ValidResidue => residue && mass>0 && ChemMath.Valid(mass);
    }

    // Bind the identities supplied by the element registry for ONE tier and
    // solvent pairing. Keep the two coolant lines separate from product flow.
    internal readonly struct EssenceRecipe
    {
        internal const int Solution=0, Solvent=1, Extract=2, Waste=3;
        readonly int tier;
        readonly string medium;
        readonly SimHashes solution,solvent,extract,waste,slurry;

        internal static SimHashes SlurryHash(int tier)
        {
            string id=CoreProcessing.Slurry(tier);
            if(id==null)throw new ArgumentOutOfRangeException(nameof(tier));
            return (SimHashes)global::Hash.SDBMLower(id);
        }
        internal static int SlurryTier(SimHashes material)
        {
            for(int i=1;i<=3;i++)if(SlurryHash(i)==material)return i;
            return 0;
        }
        internal EssenceRecipe(int tier,string medium,SimHashes solution,SimHashes solvent,
            SimHashes extract,SimHashes waste)
        {
            if (CoreProcessing.Solution(tier)==null || Solvents.BaseRate(medium)<=0)
                throw new ArgumentException("Invalid essence recipe");
            slurry=SlurryHash(tier);
            var ids=new[]{solution,solvent,extract,waste,slurry};
            for(int i=0;i<ids.Length;i++)
                if(ids[i]==SimHashes.Vacuum || Array.IndexOf(ids,ids[i])!=i)
                    throw new ArgumentException("Each material requires a distinct identity");
            this.tier=tier; this.medium=medium; this.solution=solution;
            this.solvent=solvent; this.extract=extract; this.waste=waste;
        }

        internal ChemPorts Extractor(UnityEngine.GameObject go,float rate)
        {
            go.AddOrGet<ChemProcess>();
            var ports=go.AddOrGet<ChemPorts>();
            ports.Bind(
                ChemLayouts.Port(go,Solution,-1,2,solution,Extraction.FeedKg,rate,true),
                ChemLayouts.Port(go,Solvent,1,2,solvent,Solvents.KgPerBatch,rate,true),
                ChemLayouts.Port(go,Extract,-1,0,extract,Extraction.ExtractCapacity,rate).WithOutlet(LiquidOutlet.Extract),
                ChemLayouts.Port(go,Waste,1,0,waste,Extraction.FeedKg,rate).WithOutlet(LiquidOutlet.Raffinate));
            return ports;
        }

        internal ChemPorts Still(UnityEngine.GameObject go,float capacity,float buffer,float rate,
            float coolantRate,out Storage residue)
        {
            var ports=ChemLayouts.Still(go,extract,capacity,slurry,capacity,solvent,capacity/2,
                buffer,rate,coolantRate);
            residue=ChemLayouts.Bin(go,capacity/2);
            return ports;
        }

        // Used from TickGraded's atomic commit callback. Keep the matching
        // composition record until the last physical gram leaves the tank.
        internal bool Separate(ChemPorts ports,RichExtract rich,CoreFeed spent,float kelvin)
        {
            if(rich==null || rich.Tier!=tier || rich.Medium!=medium ||
               spent==null || !spent.IsRaffinate || ports.Material(Solution)!=solution ||
               ports.Material(Solvent)!=solvent || ports.Material(Extract)!=extract || ports.Material(Waste)!=waste)
                return false;
            // Old in-flight lots finish with the masses in the saved batch.
            bool legacy=rich.SolventKg==Solvents.LegacyKgPerBatch;
            int feed=legacy?CoreProcessing.SolutionKg:Extraction.FeedKg;
            if((!legacy && rich.SolventKg!=Solvents.KgPerBatch) || !(rich.EssenceKg>0) ||
               rich.EssenceKg>(legacy?CoreProcessing.PowderKg:Extraction.ActiveKg) ||
               Math.Abs(spent.Kg+rich.EssenceKg-feed)>1e-7)return false;
            return ChemInventory.Convert(new[]{
                new ChemLot(ports.Tank(Solution),solution,feed),
                new ChemLot(ports.Tank(Solvent),solvent,(float)rich.SolventKg)
            },new[]{
                new ChemLot(ports.Tank(Extract),extract,(float)rich.Kg,kelvin),
                new ChemLot(ports.Tank(Waste),waste,(float)spent.Kg,kelvin)
            });
        }

        internal bool Condense(ChemPorts ports,Storage residue,StillYield output,float kelvin)
        {
            if(output.Tier!=tier || output.Medium!=medium || residue==null || residue.gameObject!=ports.gameObject ||
               ports.Material(ChemLayouts.Feed)!=extract || ports.Material(ChemLayouts.Concentrate)!=slurry ||
               ports.Material(ChemLayouts.Water)!=solvent || output.Raffinate==null) return false;
            double kg=output.SlurryKg+output.RecoveredKg+output.Raffinate.Kg;
            return ChemInventory.Convert(new[]{new ChemLot(ports.Tank(ChemLayouts.Feed),extract,(float)kg)},
                new[]{
                    new ChemLot(ports.Tank(ChemLayouts.Concentrate),slurry,(float)output.SlurryKg,kelvin),
                    new ChemLot(ports.Tank(ChemLayouts.Water),solvent,(float)output.RecoveredKg,kelvin),
                    new ChemLot(residue,waste,(float)output.Raffinate.Kg,kelvin)
                });
        }

        internal float DropWaste(ChemPorts ports,Storage residue,Phase phase,bool powered)
            => powered && phase==Phase.Drain ? ports.DropBottles(residue,waste) : 0;
    }

    // A packet records physical contents, not another inventory. Downstream
    // packets may contain any fraction of a batch.
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class RichExtract
    {
        [Serialize] int tier;
        [Serialize] string medium;
        [Serialize] double solvent, essence;
        internal int Tier => tier;
        internal string Medium => medium;
        internal double SolventKg => solvent;
        internal double EssenceKg => essence;
        internal double Kg => solvent+essence;
        public RichExtract() {}
        internal RichExtract(int tier,string medium,double solvent,double essence)
        {
            this.tier=tier; this.medium=medium; this.solvent=solvent; this.essence=essence;
        }

        bool Valid => CoreProcessing.Solution(tier)!=null && Solvents.BaseRate(medium)>0 &&
            solvent>0 && essence>0 && ChemMath.Valid(Kg);

        internal bool CanMix(RichExtract other)
            => other!=null && Valid && other.Valid && tier==other.tier && medium==other.medium &&
                Math.Abs(essence/solvent-other.essence/other.solvent)<1e-10;

        // Call with the accepted mass, not the requested mass. Replace both
        // snapshots together only after checking compatibility and precision.
        internal static bool Transfer(ref RichExtract source,ref RichExtract target,double acceptedKg)
        {
            if (source==null || !source.Valid || !(acceptedKg>0 && acceptedKg<=source.Kg) ||
                (target!=null && (ReferenceEquals(source,target) || !source.CanMix(target)))) return false;
            double ratio=acceptedKg/source.Kg;
            double oil=source.solvent*ratio, active=source.essence*ratio;
            var rest=acceptedKg==source.Kg ? null : new RichExtract(source.tier,source.medium,
                source.solvent-oil,source.essence-active);
            var merged=new RichExtract(source.tier,source.medium,
                (target?.solvent??0)+oil,(target?.essence??0)+active);
            if (!merged.Valid || (rest!=null && (!rest.Valid || rest.Kg>=source.Kg)) ||
                (target!=null && merged.Kg<=target.Kg)) return false;
            source=rest;
            target=merged;
            return true;
        }

        internal bool TryDistill(out StillYield result)
        {
            result=default;
            if (!Valid) return false;
            result=new StillYield(this);
            return true;
        }
    }

    internal readonly struct StillYield
    {
        internal const double SolventRecovery=.5;
        internal readonly int Tier;
        internal readonly string Medium;
        internal readonly double SlurryKg, RecoveredKg;
        internal readonly CoreFeed Raffinate;
        internal StillYield(RichExtract lot)
        {
            Tier=lot.Tier; Medium=lot.Medium;
            SlurryKg=lot.EssenceKg;
            RecoveredKg=lot.SolventKg*SolventRecovery;
            Raffinate=CoreFeed.Waste(lot.SolventKg-RecoveredKg);
        }

        // A still makes a single liquid. Its tier only limits the possible fractions.
        internal SimHashes SlurryElement => EssenceRecipe.SlurryHash(Tier);
    }

    // Separate from the nutrient recipe. The host reserves one actual lot and
    // commits slurry, recovered solvent and spent raffinate together.
    // A blocked transfer never consumes a batch.
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class EssenceStillBatch
    {
        [Serialize] ChemBatch batch=new ChemBatch();
        [Serialize] RichExtract lot;
        internal bool Legacy=>batch.Stage!=Phase.Empty && lot!=null && lot.SolventKg==Solvents.LegacyKgPerBatch;
        [Serialize] double heat, distill, cool;
        internal Phase State => batch.Stage;
        internal long Ticket => batch.Sequence;
        internal double Progress => batch.Progress;
        internal bool Begin(RichExtract feed,double fillSeconds,
            double heatSeconds,double distillSeconds,double coolSeconds,Func<RichExtract,bool> reserve)
        {
            if (feed==null || !feed.TryDistill(out _) || reserve==null ||
                !ChemMath.Valid(heatSeconds) || !ChemMath.Valid(distillSeconds) || !ChemMath.Valid(coolSeconds) ||
                heatSeconds<=0 || distillSeconds<=0 ||
                !batch.Begin("Essence/"+feed.Tier,false,fillSeconds,()=>reserve(feed))) return false;
            lot=feed;
            heat=heatSeconds; distill=distillSeconds; cool=coolSeconds;
            return true;
        }

        internal bool Tick(long ticket,double dt,bool powered,bool coolingReady,Func<StillYield,bool> commit)
        {
            if (ticket!=Ticket || State==Phase.Empty || State==Phase.Drain || !powered || lot==null ||
                (!coolingReady && (State==Phase.Heat || State==Phase.Process || State==Phase.Finish)) ||
                !batch.Tick(dt,true)) return false;
            switch(State)
            {
                case Phase.Fill: return batch.Move(ticket,State,Phase.Heat,heat);
                case Phase.Heat: return batch.Move(ticket,State,Phase.Process,distill);
                case Phase.Process: return batch.Move(ticket,State,Phase.Finish,cool);
                case Phase.Finish:
                    return commit!=null && lot.TryDistill(out var result) &&
                        batch.Move(ticket,State,Phase.Ready,0,()=>commit(result));
                case Phase.Ready: return batch.Move(ticket,State,Phase.Drain,0);
                default: return false;
            }
        }

        internal bool Finish(long ticket,double slurryLeft,double solventLeft,double raffinateLeft)
        {
            if (slurryLeft!=0 || solventLeft!=0 || raffinateLeft!=0 ||
                !batch.Move(ticket,Phase.Drain,Phase.Empty,0,()=>true)) return false;
            lot=null;
            heat=distill=cool=0;
            return true;
        }
    }
}
