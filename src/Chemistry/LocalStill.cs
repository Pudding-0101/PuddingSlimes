using System;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WetSeparation
    {
        [SerializeField] Storage residue;
        [Serialize] int essenceTier,solventKind;
        const float SlurryK=303.15f;
        internal ExtractOrder Recipe=>new ExtractOrder(essenceTier,solventKind,0);
        internal bool EssenceMode=>distiller && essenceTier!=0;
        internal bool RecipeEditable=>distiller && ports!=null && machine!=null && power!=null &&
            !Batch.Busy && FlowMode;
        bool EmptyProducts()=>vapor.ExactMassStored()==0 && residue.ExactMassStored()==0 &&
            ports.Stored(Concentrate)==0 && ports.Stored(Water)==0;

        internal void ChooseRecipe(ExtractOrder order)
        {
            if(!RecipeEditable || (order.Tier!=0 && !order.Valid) || Recipe.Same(order))return;
            if(Recipe.Compatible(order))return;
            {
                ports.ReturnFeed(Feed);ports.ReturnFeed(Concentrate);ports.ReturnFeed(Water);
                ports.DropBottles(residue,WetIds.HashOf(ExtractOrder.Spent));
                if(ports.Stored(Feed)>0 || !EmptyProducts()){Gates();return;}
                flowRemainder=0;
            }
            industrial=false;
            ethanolBase=false;
            essenceTier=order.Tier;
            solventKind=order.Solvent;
            waitCooling=waitHeat=waitMaterials=false;
            ConfigureFeed();
            Pose();
        }

        void ConfigureFeed()
        {
            if(essenceTier<0 || essenceTier>3)essenceTier=0;
            if(solventKind<0 || solventKind>2)solventKind=0;
            if(Recovery){
                ports.SetMaterial(Feed,AmmoniaMatter.Aqueous,100);
                ports.SetMaterial(Concentrate,WetIds.RichHash,5);
                ports.SetMaterial(Water,SimHashes.Water,80);
            }else if(EssenceMode){
                var r=Recipe;
                ports.SetMaterial(Feed,r.RichId,Extraction.ExtractCapacity);
                ports.SetMaterial(Concentrate,EssenceRecipe.SlurryHash(r.Tier),Extraction.SlurryKg);
                ports.SetMaterial(Water,r.Liquid,Extraction.RecoveredKg);
                residue.capacityKg=Extraction.WasteKg;
            }else{
                ports.SetMaterial(Feed,NutrientId,100);
                ports.SetMaterial(Concentrate,WetIds.RichHash,5);
                ports.SetMaterial(Water,EthanolBase?SimHashes.Ethanol:SimHashes.Water,95);
            }
            ResetFlow();
            Gates();
        }
    }
}
