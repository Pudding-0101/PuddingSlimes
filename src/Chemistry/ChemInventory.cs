using Klei;
using System;

namespace Pudding.Slimes.Chemistry
{
    // Element inventory only. Counted pickups (seeds, bottles sold by the
    // piece, etc.) belong to their own recipe logic. Each lot gets one bin.
    public struct ChemLot
    {
        public readonly Storage Bin;
        public readonly SimHashes Element;
        public readonly float Kg;
        public readonly float Kelvin;
        public ChemLot(Storage bin,SimHashes element,float kg,float kelvin=0)
        {
            Bin=bin; Element=element; Kg=kg; Kelvin=kelvin;
        }
    }

    public static class ChemInventory
    {
        // Pass only the still-unconverted material. Never resubmit material
        // already transferred, for example water already in a condensate bin.
        public static bool Produce(ChemBatch cycle,long ticket,Phase from,
            ChemLot[] inputs,ChemLot[] outputs)
        {
            if(cycle==null || (from!=Phase.Process && from!=Phase.Finish))return false;
            return cycle.Move(ticket,from,Phase.Ready,0,()=>Convert(inputs,outputs));
        }

        internal static bool Convert(ChemLot[] inputs,ChemLot[] outputs,bool appendLiquids=false)
        {
            if(!CanConvert(inputs,outputs,appendLiquids,out var total))return false;
            Commit(inputs,outputs,appendLiquids,total);
            return true;
        }

        internal static bool CanConvert(ChemLot[] inputs,ChemLot[] outputs,bool appendLiquids,out double total)
        {
            total=0;
            if(inputs==null || outputs==null || inputs.Length==0 || outputs.Length==0)return false;
            for(int i=0;i<inputs.Length;i++){
                var lot=inputs[i];
                if(!Valid(lot))return false;
                for(int j=0;j<i;j++)if(inputs[j].Bin==lot.Bin)return false;
                foreach(var item in lot.Bin.items){
                    if(item==null)continue;
                    var e=item.GetComponent<PrimaryElement>();
                    if(e==null || e.ElementID!=lot.Element || e.MassPerUnit!=1 ||
                       !item.HasTag(lot.Element.CreateTag()))return false;
                }
                if(lot.Bin.GetMassAvailable(lot.Element)<lot.Kg)return false;
                foreach(var product in outputs)if(lot.Bin==product.Bin)return false;
                total+=lot.Kg;
            }
            return CanStoreProducts(outputs,appendLiquids,total);
        }

        // Settling also accepts a loose, tagged reagent. It checks its own input
        // tags and distinct bins, then shares these elemental output checks.
        internal static bool CanStoreProducts(ChemLot[] outputs,bool appendLiquids,double total)
        {
            double produced=0;
            for(int i=0;i<outputs.Length;i++){
                var lot=outputs[i];
                if(!Valid(lot) || !ChemMath.Valid(lot.Kelvin) || lot.Kelvin<=0 ||
                    lot.Bin.capacityKg<lot.Kg)return false;
                float stored=lot.Bin.ExactMassStored();
                if(stored>0 && (!appendLiquids || !ElementLoader.FindElementByHash(lot.Element).IsLiquid ||
                    stored!=lot.Bin.GetMassAvailable(lot.Element) || stored+lot.Kg==stored))return false;
                if(stored+lot.Kg>lot.Bin.capacityKg)return false;
                for(int j=0;j<i;j++)if(outputs[j].Bin==lot.Bin)return false;
                produced+=lot.Kg;
            }
            return Math.Abs(total-produced)<=Math.Max(total,produced)*1e-7;
        }

        // Only after validating every bin and the mass balance on the same tick.
        internal static void Commit(ChemLot[] inputs,ChemLot[] outputs,bool appendLiquids,double total)
        {
            var disease=SimUtil.DiseaseInfo.Invalid;
            foreach(var lot in inputs){
                lot.Bin.ConsumeAndGetDisease(lot.Element.CreateTag(),lot.Kg,out var consumed,
                    out var germs,out _);
                if(Math.Abs(consumed-lot.Kg)>lot.Kg*1e-6)
                    throw new InvalidOperationException("Input changed during batch commit");
                disease=SimUtil.CalculateFinalDiseaseInfo(disease,germs);
            }
            StoreProducts(outputs,appendLiquids,total,disease);
        }

        internal static void StoreProducts(ChemLot[] outputs,bool appendLiquids,double total,SimUtil.DiseaseInfo disease)
        {
            int remaining=disease.count;
            for(int i=0;i<outputs.Length;i++){
                var lot=outputs[i];
                int count=i==outputs.Length-1 ? remaining : (int)(disease.count*(lot.Kg/total));
                remaining-=count;
                // Vanilla AddOre may return null even when it has stored a new solid.
                float target=appendLiquids?lot.Bin.ExactMassStored()+lot.Kg:lot.Kg;
                lot.Bin.AddElement(lot.Element,lot.Kg,lot.Kelvin,disease.idx,count,false,false);
                if(Math.Abs(lot.Bin.GetMassAvailable(lot.Element)-target)>target*1e-6)
                    throw new InvalidOperationException("Unexpected product mass");
            }
        }

        static bool Valid(ChemLot lot)
        {
            if(lot.Bin==null || !ChemMath.Valid(lot.Kg) || lot.Kg<=0)return false;
            var e=ElementLoader.FindElementByHash(lot.Element);
            return e!=null && (e.IsLiquid || e.IsSolid || e.IsGas);
        }
    }
}
