using System;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // The numeric value is the lowest eligible slurry tier.
    internal enum EssenceFraction { Active=1, Polymer=2, Exotic=3 }

    internal readonly struct FractionBand
    {
        internal readonly EssenceFraction Product;
        internal readonly double LowK, HighK, Coefficient;
        internal readonly bool Enabled;
        internal FractionBand(EssenceFraction product,double lowK,double highK,
            double coefficient=1,bool enabled=true)
        {
            Product=product; LowK=lowK; HighK=highK;
            Coefficient=coefficient; Enabled=enabled;
        }

        internal double Weight(double kelvin)
        {
            if(kelvin<=LowK || kelvin>=HighK)return 0;
            double mid=LowK+(HighK-LowK)/2;
            return Coefficient*(kelvin<=mid ? (kelvin-LowK)/(mid-LowK) : (HighK-kelvin)/(HighK-mid));
        }
    }

    internal readonly struct FractionLayer
    {
        // Fraction of this layer's inlet passed upward, from 0 to 0.5.
        internal readonly double Kelvin, CarryRatio;
        internal readonly FractionBand[] Rows;
        internal FractionLayer(double kelvin,double carryRatio,params FractionBand[] rows)
        {
            Kelvin=kelvin; CarryRatio=carryRatio; Rows=rows;
        }
    }

    internal enum FractionStatus { Invalid, Standby, Ready }

    // One controller for all modules. The host samples occupancy after delivery.
    // Passage of time alone cannot vent pressure. Balance values come from the host.
    internal enum TowerEvent { None, GasWarning, Explosion }
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class TowerPressure
    {
        [Serialize] double progress;
        [Serialize] bool solidsFull,liquidFull,gasFull;
        internal double Progress => progress;
        internal bool Wreck => progress>=1;
        internal bool Halted => Wreck || solidsFull || liquidFull || gasFull;
        internal bool GasFull => gasFull;

        internal TowerEvent Update(bool solids,bool liquids,bool gas,double dt,double ventedKg,
            double secondsToExplosion,double reliefPerKg)
        {
            if(Wreck)return TowerEvent.None;
            if(!ChemMath.Valid(dt) || !ChemMath.Valid(ventedKg) ||
                !ChemMath.Valid(secondsToExplosion) || secondsToExplosion==0 ||
                !ChemMath.Valid(reliefPerKg) || reliefPerKg==0)
                throw new ArgumentOutOfRangeException("Invalid tower pressure parameters");
            bool warn=gas && !gasFull;
            solidsFull=solids; liquidFull=liquids; gasFull=gas;
            if(gasFull)
            {
                progress+=dt/secondsToExplosion;
                // Do not delay a full gauge by one tick after fractional venting.
                if(progress>=1-1e-12)progress=1;
                if(Wreck)return TowerEvent.Explosion;
            }
            else if(ventedKg>0)progress=Math.Max(0,progress-ventedKg*reliefPerKg);
            return warn ? TowerEvent.GasWarning : TowerEvent.None;
        }
    }

    internal readonly struct FractionFlow
    {
        internal readonly double Active, Polymer, Exotic, Carry;
        internal FractionFlow(double active,double polymer,double exotic,double carry)
        {
            Active=active; Polymer=polymer; Exotic=exotic; Carry=carry;
        }
    }

    // Input and outputs use the same units (kg/s, or kg over one step). No
    // products are deposited by the calculation itself.
    internal static class EssenceFractionation
    {
        internal static FractionStatus Split(int tier,double feed,FractionLayer layer,out FractionFlow flow)
        {
            flow=default;
            if(tier<1 || tier>3 || !ChemMath.Valid(feed) || !ChemMath.Valid(layer.Kelvin) ||
                layer.Kelvin>10000 || !ChemMath.Valid(layer.CarryRatio) || layer.CarryRatio>0.5 ||
                layer.Rows==null)
                return FractionStatus.Invalid;
            double active=0,polymer=0,exotic=0;
            foreach(var row in layer.Rows)
            {
                if(!row.Enabled)continue;
                int minimum=(int)row.Product;
                if(minimum<1 || minimum>3)return FractionStatus.Invalid;
                if(minimum>tier)continue;
                if(!(row.LowK>=0 && row.HighK<=10000 && row.LowK<row.HighK) ||
                    !ChemMath.Valid(row.Coefficient))return FractionStatus.Invalid;
                double w=row.Weight(layer.Kelvin);
                switch(row.Product)
                {
                    case EssenceFraction.Active: active+=w;break;
                    case EssenceFraction.Polymer: polymer+=w;break;
                    case EssenceFraction.Exotic: exotic+=w;break;
                }
            }
            double sum=active+polymer+exotic;
            if(!ChemMath.Valid(sum))return FractionStatus.Invalid;
            if(sum==0 || feed==0)return FractionStatus.Standby;
            double carry=feed*layer.CarryRatio;
            double remaining=feed-carry;
            flow=new FractionFlow(remaining*(active/sum),remaining*(polymer/sum),
                remaining*(exotic/sum),carry);
            return FractionStatus.Ready;
        }
    }

    // Internal terminal inventory. There is no terminal item, pipe or recycling
    // rule until one is specified. Never use it as fresh feed on the next tick.
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class EssenceReserve
    {
        [Serialize] TowerPressure pressure=new TowerPressure();
        internal TowerPressure Pressure => pressure;
        [Serialize] double first,second,third;
        bool committing;
        internal double Stored(int tier)
        {
            switch(tier)
            {
                case 1:return first;
                case 2:return second;
                case 3:return third;
                default:throw new ArgumentOutOfRangeException(nameof(tier));
            }
        }

        // Plan before committing. The callback exchanges the feed for the three
        // external outputs atomically. A blocked or zero-weight route spends nothing.
        internal FractionStatus Process(SimHashes liquid,double kg,FractionLayer[] layers,
            Func<double,double,double,double,bool> exchange,out int waitingLayer)
        {
            waitingLayer=0;
            int tier=EssenceRecipe.SlurryTier(liquid);
            if(tier==0 || committing || exchange==null || layers==null || layers.Length==0 ||
                !ChemMath.Valid(kg))return FractionStatus.Invalid;
            if(kg==0 || pressure.Halted)return FractionStatus.Standby;
            double carry=kg,active=0,polymer=0,exotic=0;
            for(int i=0;i<layers.Length && carry>0;i++)
            {
                var status=EssenceFractionation.Split(tier,carry,layers[i],out var flow);
                if(status!=FractionStatus.Ready){waitingLayer=i+1;return status;}
                active+=flow.Active; polymer+=flow.Polymer; exotic+=flow.Exotic;
                carry=flow.Carry;
            }
            return Commit(tier,carry,()=>exchange(kg,active,polymer,exotic));
        }

        // The host commits all lots in one operation, including the returned
        // coolant and new resident temperatures. Never heat an unaccepted packet.
        internal FractionStatus ProcessCooled(SimHashes liquid,TowerMaterial feed,CooledStage[] stages,
            Func<StageOutput[],int,bool> exchange,out int waitingLayer)
        {
            waitingLayer=0;
            int tier=EssenceRecipe.SlurryTier(liquid);
            if(tier==0 || committing || exchange==null || stages==null || stages.Length==0 ||
                !ChemMath.Valid(feed.Kg))return FractionStatus.Invalid;
            if(feed.Kg==0 || pressure.Halted)return FractionStatus.Standby;
            if(!feed.Valid)return FractionStatus.Invalid;
            var plan=new StageOutput[stages.Length];
            int used=0;
            double limit=feed.Kelvin;
            while(used<stages.Length && feed.Kg>0)
            {
                var stage=stages[used];
                var status=stage.Cooling.Balance(feed,out var returned);
                if(status!=FractionStatus.Ready){waitingLayer=used+1;return status;}
                limit=Math.Min(limit,returned.Kelvin);
                var layer=new FractionLayer(limit,stage.CarryRatio,stage.Rows);
                status=EssenceFractionation.Split(tier,feed.Kg,layer,out var flow);
                if(status!=FractionStatus.Ready){waitingLayer=used+1;return status;}
                plan[used++]=new StageOutput(returned,limit,flow);
                feed=new TowerMaterial(flow.Carry,feed.SpecificHeat,returned.Kelvin);
            }
            return Commit(tier,feed.Kg,()=>exchange(plan,used));
        }

        FractionStatus Commit(int tier,double carry,Func<bool> exchange)
        {
            double previous=Stored(tier),next=previous+carry;
            if(!ChemMath.Valid(next) || (carry>0 && next==previous))return FractionStatus.Invalid;
            committing=true;
            try
            {
                if(!exchange())return FractionStatus.Standby;
                if(tier==1)first=next;
                else if(tier==2)second=next;
                else third=next;
                return FractionStatus.Ready;
            }
            finally {committing=false;}
        }
    }
}
