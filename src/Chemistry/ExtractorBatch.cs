using System;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // A host supplies its own timings, chemistry and Storage callbacks. No liquid
    // is minted from the saved progress. Physical quantities stay in Storage.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class ExtractorBatch
    {
        [Serialize] ChemBatch batch = new ChemBatch();
        [Serialize] double feed, solvent, active, rate, mixTime, settleTime;
        [Serialize] string catalyst;
        [Serialize] int tier;
        [Serialize] string medium;
        public Phase State => batch.Stage;
        public long Ticket => batch.Sequence;
        public double Rate => rate;
        internal bool Legacy => State!=Phase.Empty && feed==CoreProcessing.SolutionKg && solvent==Solvents.LegacyKgPerBatch;
        public string Catalyst => catalyst;
        public double ExtractKg => solvent + active * rate;
        public double RaffinateKg => feed - active * rate;
        // Retain the legacy callback's third argument for compatibility.
        // No usable essence leaves through the waste outlet.
        public double UnrecoveredKg => 0;

        internal bool StartGraded(CoreFeed input,string mediumId,string crystal,
            double? crystalKgPerBatch,double fillSeconds,double mixSeconds,double settleSeconds,
            Func<double,bool> reserve)
        {
            if (input==null || !input.CanExtract) return false;
            int solventKg=input.Kg==CoreProcessing.SolutionKg?Solvents.LegacyKgPerBatch:Solvents.KgPerBatch;
            return Begin(input.Recipe,input.Kg,input.EssenceKg,solventKg,mediumId,crystal,
                crystalKgPerBatch,fillSeconds,mixSeconds,settleSeconds,reserve,input.Tier);
        }

        // Reserve both liquid inputs and the selected catalyst charge together.
        // A false callback must have no side effects. An empty slot costs nothing.
        public bool Start(string recipe,double solutionKg,double containedKg,double solventKg,
            string mediumId,string crystal,
            double? crystalKgPerBatch,double fillSeconds,double mixSeconds,double settleSeconds,
            Func<double,bool> reserve)
            => Begin(recipe,solutionKg,containedKg,solventKg,mediumId,crystal,
                crystalKgPerBatch,fillSeconds,mixSeconds,settleSeconds,reserve,0);

        bool Begin(string recipe,double solutionKg,double containedKg,double solventKg,
            string mediumId,string crystal,
            double? crystalKgPerBatch,double fillSeconds,double mixSeconds,double settleSeconds,
            Func<double,bool> reserve,int sourceTier)
        {
            if (reserve==null || recipe==null || recipe.StartsWith("Raffinate/",StringComparison.Ordinal) ||
                recipe=="PuddingRaffinate" || !ChemMath.Valid(mixSeconds) || !ChemMath.Valid(settleSeconds) ||
                !Extraction.TrySplit(solutionKg,containedKg,solventKg,mediumId,crystal,out var result))
                return false;
            if (sourceTier!=0 && !(result.InExtract>0 && result.RaffinateMass<solutionKg)) return false;
            double charge=0;
            if (!string.IsNullOrEmpty(crystal))
            {
                if (!(crystalKgPerBatch is double kg) || !ChemMath.Valid(kg) || kg<=0) return false;
                charge=kg;
            }
            if (!batch.Begin(recipe,false,fillSeconds,()=>reserve(charge))) return false;
            feed=solutionKg; active=containedKg; solvent=solventKg;
            tier=sourceTier; medium=mediumId;
            rate=result.Rate; catalyst=crystal;
            mixTime=mixSeconds; settleTime=settleSeconds;
            return true;
        }

        // During a blocked transfer the phase stays complete; the next tick
        // retries that transfer rather than reserving the ingredients again.
        public bool Tick(long ticket,double dt,bool running,Func<double,double,double,bool> commit)
            => tier==0 && Advance(ticket,dt,running,commit);

        internal bool TickGraded(long ticket,double dt,bool running,Func<RichExtract,CoreFeed,bool> commit)
        {
            return CoreProcessing.Solution(tier)!=null && !string.IsNullOrWhiteSpace(medium) &&
                Advance(ticket,dt,running,(a,b,r)=>commit!=null &&
                    commit(new RichExtract(tier,medium,solvent,active*rate),CoreFeed.Waste(b)));
        }

        bool Advance(long ticket,double dt,bool running,Func<double,double,double,bool> commit)
        {
            if (ticket!=Ticket || State==Phase.Empty || State==Phase.Drain || !batch.Tick(dt,running)) return false;
            switch(State)
            {
                case Phase.Fill: return batch.Move(ticket,State,Phase.Process,mixTime);
                case Phase.Process: return batch.Move(ticket,State,Phase.Finish,settleTime);
                case Phase.Finish:
                    return commit!=null && batch.Move(ticket,State,Phase.Ready,0,
                        ()=>commit(ExtractKg,RaffinateKg,UnrecoveredKg));
                case Phase.Ready: return batch.Move(ticket,State,Phase.Drain,0);
                default: return false;
            }
        }

        public bool Finish(long ticket,double extractRemaining,double raffinateRemaining)
        {
            if (extractRemaining!=0 || raffinateRemaining!=0 || State!=Phase.Drain ||
                !batch.Move(ticket,State,Phase.Empty,0,()=>true))return false;
            feed=solvent=active=rate=mixTime=settleTime=0;
            catalyst=null;
            tier=0; medium=null;
            return true;
        }

        public bool Pose(bool paused,double extractRemaining,double raffinateRemaining,out TowerPose pose)
        {
            if (State==Phase.Drain)
                return TowerMotion.TryDrain(paused,ExtractKg,extractRemaining,RaffinateKg,raffinateRemaining,out pose);
            var stage=State==Phase.Fill ? ExtractorVisual.Fill : State==Phase.Process ? ExtractorVisual.Mix :
                State==Phase.Finish ? ExtractorVisual.Settle : State==Phase.Ready ? ExtractorVisual.Ready : ExtractorVisual.Idle;
            return TowerMotion.TryExtractor(stage,paused,batch.Progress,0,0,out pose);
        }
    }
}
