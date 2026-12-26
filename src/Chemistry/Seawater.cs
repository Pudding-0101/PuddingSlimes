using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    internal static class Seawater
    {
        internal const string Sea="PuddingSulfurSeawater", Ice="PuddingSulfurSeaIce",
            Sludge="PuddingIndustrialSludge", Recipe="PuddingSeawaterSettling";
        internal const int FlocKg=1, WaterKg=85, SulfurKg=10;
        // The flocculant settles with the suspended solids.
        internal const int MudKg=WetSeparation.SettlingBatchKg+FlocKg-WaterKg-SulfurKg;
    }

    public sealed partial class WetSeparation
    {
        [SerializeField] private Storage sulfurBin;
        [Serialize] private bool filterSea;

        internal bool SeaMode=>!distiller && filterSea;
        internal int BaseMode=>PlantMode?3:SeaMode?2:EthanolBase?1:0;
        static SimHashes SeaHash=>WetIds.HashOf(Seawater.Sea);
        static SimHashes MudHash=>WetIds.HashOf(Seawater.Sludge);
        bool SeaEmpty=>ports.Stored(SettledLiquid)==0 && ports.Stored(SettledWaste)==0 && sediment.ExactMassStored()==0 && sulfurBin.ExactMassStored()==0;
        float SeaMass=>solution.GetMassAvailable(SeaHash);
        bool SeaNeedsFloc=>(Batch.Stage==Phase.Empty || Batch.Stage==Phase.Fill || Batch.Stage==Phase.Process)
            && additive.GetMassAvailable(WetIds.Floc)<Seawater.FlocKg;

        void StartSea()
        {
            if(SeaMass<SettlingBatchKg || SeaNeedsFloc || !SeaEmpty)return;
            Batch.Begin(Seawater.Recipe,true,24d/24,()=>true);
        }

        bool FinishSea(long ticket)
        {
            if(!SeaEmpty || SeaNeedsFloc ||
                !ReadHeat(solution,SeaHash.CreateTag(),SettlingBatchKg,out double energy,out double c) ||
                !ReadHeat(additive,WetIds.Floc,Seawater.FlocKg,out double extra,out double extraC))return false;
            float k=(float)((energy+extra)/(c+extraC));
            var products=new[]{new ChemLot(ports.Tank(SettledLiquid),SimHashes.DirtyWater,Seawater.WaterKg,k),
                new ChemLot(sulfurBin,SimHashes.Sulfur,Seawater.SulfurKg,k),
                new ChemLot(sediment,MudHash,Seawater.MudKg,k)};
            const int total=SettlingBatchKg+Seawater.FlocKg;
            foreach(var lot in products)if(lot.Bin==solution || lot.Bin==additive)return false;
            if(!ChemInventory.CanStoreProducts(products,false,total))return false;
            return Batch.Move(ticket,Phase.Process,Phase.Ready,0,()=>{
                // Flocculant is a loose prefab, identified by its tag rather than its backing element.
                solution.ConsumeAndGetDisease(SeaHash.CreateTag(),SettlingBatchKg,out _,out var germs,out _);
                additive.ConsumeAndGetDisease(WetIds.Floc,Seawater.FlocKg,out _,out var reagentGerms,out _);
                ChemInventory.StoreProducts(products,false,total,Klei.SimUtil.CalculateFinalDiseaseInfo(germs,reagentGerms));
                return true;
            });
        }

        string SeaStatus()
        {
            var b=Batch;
            if(b.Stage==Phase.Drain || b.Stage==Phase.Ready || b.Stage==Phase.Residue)
                return Pick("待排 · 污染水 ","Remaining · Polluted Water ")+ports.Stored(SettledLiquid).ToString("0.##")+
                    Pick(" kg · 硫 "," kg · Sulfur ")+sulfurBin.ExactMassStored().ToString("0.##")+
                    Pick(" kg · 工业污泥 "," kg · Industrial Sludge ")+sediment.ExactMassStored().ToString("0.##")+" kg";
            if(b.Stage==Phase.Empty || SeaNeedsFloc)
                return Pick("含硫海水 ","Sulfurous Seawater ")+SeaMass.ToString("0.##")+" / "+SettlingBatchKg+" kg\n"+
                    (SeaNeedsFloc?Pick("等待絮凝剂 ","Waiting for Flocculant "):Pick("絮凝剂 ","Flocculant "))+
                    additive.GetMassAvailable(WetIds.Floc).ToString("0.###")+" / "+Seawater.FlocKg+" kg";
            return (b.Stage==Phase.Fill?Pick("注液","Filling"):Pick("絮凝沉降","Flocculating"))+
                " · "+(b.Progress*100).ToString("0")+"% · "+b.Remaining.ToString("0.0")+" s";
        }
    }
}
