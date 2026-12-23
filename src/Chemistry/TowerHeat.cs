using System;

namespace Pudding.Slimes.Chemistry
{
    // Masses are for one simulation step. Temperatures in K, heat in kDTU.
    internal readonly struct TowerMaterial
    {
        internal readonly double Kg, SpecificHeat, Kelvin;
        internal TowerMaterial(double kg,double specificHeat,double kelvin)
        {
            Kg=kg; SpecificHeat=specificHeat; Kelvin=kelvin;
        }
        internal bool Valid => Kg>0 && SpecificHeat>0 && Kelvin>=0 && Kelvin<=10000 &&
            Kg*SpecificHeat>0 && ChemMath.Valid(Kg*SpecificHeat);
    }

    // Snapshot only. Contents exclude the incoming charge and coolant, and
    // contain each participating lot once. The liquids stay physically separate.
    internal readonly struct TowerCooling
    {
        internal readonly TowerMaterial Inlet;
        internal readonly double ReturnSpaceKg;
        internal readonly TowerMaterial[] Contents;
        internal TowerCooling(TowerMaterial inlet,double returnSpaceKg,params TowerMaterial[] contents)
        {
            Inlet=inlet; ReturnSpaceKg=returnSpaceKg; Contents=contents;
        }

        internal FractionStatus Balance(TowerMaterial charge,out TowerMaterial returned)
        {
            returned=default;
            if(!ChemMath.Valid(ReturnSpaceKg) || !ChemMath.Valid(Inlet.Kg) ||
                !ChemMath.Valid(charge.Kg))return FractionStatus.Invalid;
            double kg=Math.Min(Inlet.Kg,ReturnSpaceKg);
            if(kg==0)return FractionStatus.Standby;
            if(!Inlet.Valid || (charge.Kg>0 && !charge.Valid))return FractionStatus.Invalid;

            // Incremental heat-capacity weighted mean. A small inlet cannot
            // impose its own temperature on a large resident inventory.
            double capacity=kg*Inlet.SpecificHeat, temperature=Inlet.Kelvin;
            if(capacity==0 || !Include(charge,ref capacity,ref temperature))return FractionStatus.Invalid;
            if(Contents!=null)
                foreach(var lot in Contents)
                    if(!Include(lot,ref capacity,ref temperature))return FractionStatus.Invalid;
            returned=new TowerMaterial(kg,Inlet.SpecificHeat,temperature);
            return returned.Valid?FractionStatus.Ready:FractionStatus.Invalid;
        }

        static bool Include(TowerMaterial lot,ref double capacity,ref double kelvin)
        {
            if(lot.Kg==0)return true;
            if(!lot.Valid)return false;
            double added=lot.Kg*lot.SpecificHeat;
            capacity+=added;
            if(!ChemMath.Valid(capacity))return false;
            kelvin+=(lot.Kelvin-kelvin)*(added/capacity);
            return true;
        }
    }

    internal readonly struct CooledStage
    {
        internal readonly TowerCooling Cooling;
        internal readonly double CarryRatio;
        internal readonly FractionBand[] Rows;
        internal CooledStage(TowerCooling cooling,double carryRatio,params FractionBand[] rows)
        {
            Cooling=cooling; CarryRatio=carryRatio; Rows=rows;
        }
    }

    internal readonly struct StageOutput
    {
        // Returned.Kelvin is also the physical temperature of the contents
        // and undistilled charge. Only the recipe lookup has a lower-stage cap.
        internal readonly TowerMaterial Returned;
        internal readonly double RecipeKelvin;
        internal readonly FractionFlow Flow;
        internal StageOutput(TowerMaterial returned,double recipeKelvin,FractionFlow flow)
        {
            Returned=returned; RecipeKelvin=recipeKelvin; Flow=flow;
        }
    }
}
