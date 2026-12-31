using System;
using KSerialization;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WetSeparation
    {
        // In-flight batches from older saves keep the original phase transitions
        // until their last output drains. No active batch is created by new work.
        bool FlowMode=>distiller && Batch.Stage==Phase.Empty &&
            vapor!=null && vapor.ExactMassStored()==0;

        [Serialize] double flowRemainder;
        float flowKgS;
        // Last running tick, before either outlet mixes with older parcels.
        float kettleK, condensateK, returnK;
        double cycle;
        ChemLot[] flowInputs,flowOutputs;
        SimHashes spentId;
        double duration;
        const int FlowSteps=32768;
        // LiquidHeaterConfig transfers 4,000 kDTU/s into liquid at 4,000 W.
        // The separate 64 kDTU/s of heating the machine is not useful process heat.
        internal const float HeatPerWatt=1.2f;
        internal static float HeatWatts(double kDtuPerSecond)=>
            (float)Math.Max(0,kDtuPerSecond/HeatPerWatt);

        void ResetFlow()
        {
            if(!ChemMath.Valid(flowRemainder) || flowRemainder>=1)flowRemainder=0;
            flowInputs=new ChemLot[1];
            flowOutputs=new ChemLot[EssenceMode?3:2];
            spentId=WetIds.HashOf(ExtractOrder.Spent);
            // Both feeds produce 100 kg per reference lot, including bottled waste.
            duration=ports.Tank(Feed).capacityKg/(double)Extraction.ProductKgS;
            ports.LimitProduct(Concentrate,(float)(ports.Tank(Concentrate).capacityKg/duration));
            ports.LimitProduct(Water,(float)(ports.Tank(Water).capacityKg/duration));
            flowKgS=0;
        }

        bool FlowFull()=>(Recovery?!GasOutletReady:ports.Stored(Concentrate)>=ports.Tank(Concentrate).capacityKg) ||
            ports.Stored(Water)>=ports.Tank(Water).capacityKg ||
            (EssenceMode && residue.ExactMassStored()>=residue.capacityKg);

        // Release real inventory only. Roundoff in a tank is never made up with new liquid.
        static bool Filled(Storage bin)=>bin.ExactMassStored()>=bin.capacityKg*.999998f;
        void BottleFlow()
        {
            if(!Recovery && Filled(ports.Tank(Concentrate)))ports.Bottle(Concentrate);
            if(Filled(ports.Tank(Water)))ports.Bottle(Water);
            if(EssenceMode && Filled(residue))ports.DropBottles(residue,spentId);
        }

        static double Room(Storage bin)=>Math.Max(0,(bin.capacityKg-(double)bin.ExactMassStored())/bin.capacityKg);
        bool PlanStill(float feed,float left,float right,float waste,float kelvin,float distillateK)
        {
            flowInputs[0]=new ChemLot(ports.Tank(Feed),ports.Material(Feed),feed);
            flowOutputs[0]=new ChemLot(Recovery?recoveredGas:ports.Tank(Concentrate),Recovery?AmmoniaMatter.Vapor:ports.Material(Concentrate),left,kelvin);
            flowOutputs[1]=new ChemLot(ports.Tank(Water),ports.Material(Water),right,distillateK);
            if(EssenceMode)flowOutputs[2]=new ChemLot(residue,spentId,waste,kelvin);
            return ChemInventory.CanConvert(flowInputs,flowOutputs,true,out _);
        }

        // Heat one flowing parcel to the feed's actual boiling point. The vapor
        // never enters the world. The distillate and coolant exchange heat, not mass or
        // disease. As in ONI's refinery, use specific heat without real-world
        // latent heat. Reference each vapor and its liquid to their phase boundary.
        static bool Condenser(double vaporKg,double steamCp,double liquidCp,double boilK,
            double phaseK,double freezeK,double coldCapacity,double inletK,double ceilingK,
            ref double part,out double heat,out float waterK)
        {
            heat=0;waterK=0;
            if(!(steamCp>0 && liquidCp>0 && vaporKg>0 && coldCapacity>0 &&
                 boilK>phaseK && phaseK>freezeK && inletK>0 && part>0))return false;
            // Per full charge. At equilibrium Ccold*(Tout-Tin) = Chot*(Thot-Tout).
            double hotCapacity=vaporKg*liquidCp;
            double hotK=phaseK+(boilK-phaseK)*steamCp/liquidCp;
            double maxK=Math.Min(ceilingK,phaseK)-.002;
            if(!(inletK<maxK && freezeK+.002<maxK && hotK>maxK))return false;
            // Throttle vapor first, never force a full charge into a hot return.
            double maxPart=coldCapacity*(maxK-inletK)/(hotCapacity*(hotK-maxK));
            part=Math.Min(part,maxPart);
            if(!(part>0) || !ChemMath.Valid(part))return false;
            double hot=part*hotCapacity;
            double equilibrium=inletK+(hotK-inletK)*hot/(coldCapacity+hot);
            // For subzero coolant only engage enough of the parcel to keep
            // condensate liquid; the rest bypasses and remixes on the return.
            double outlet=Math.Max(equilibrium,freezeK+.002);
            heat=hot*(hotK-outlet);
            waterK=(float)outlet;
            return heat>0 && ChemMath.Valid(heat) && waterK<phaseK && waterK>freezeK;
        }

        bool RunFlow(float dt)
        {
            BottleFlow();
            if(FlowFull() || ports.Stored(Feed)<=0)return false;
            var input=ports.Tank(Feed);
            var left=Recovery?recoveredGas:ports.Tank(Concentrate);
            var right=ports.Tank(Water);
            // Use only the first available parcel, in the same order as
            // ConsumeAndGetDisease. Do not borrow heat from later deliveries.
            PrimaryElement source=null;
            foreach(var item in input.items){
                if(item==null)continue;
                var element=item.GetComponent<PrimaryElement>();
                if(element!=null && element.Mass>0){source=element;break;}
            }
            if(source==null || source.ElementID!=ports.Material(Feed) || source.Element==null ||
                !(source.Temperature>0) || !(source.Element.specificHeatCapacity>0)){
                waitMaterials=true;return false;
            }
            var a=ElementLoader.FindElementByHash(Recovery?AmmoniaMatter.Vapor:ports.Material(Concentrate));
            var b=ElementLoader.FindElementByHash(ports.Material(Water));
            var c=EssenceMode?ElementLoader.FindElementByHash(spentId):null;
            float k=Recovery?353.15f:EssenceMode?SlurryK:source.Element.highTemp;
            if((Recovery?(a==null || !a.IsGas || !(a.specificHeatCapacity>0)):!LiquidAt(a,k)) || b==null || !b.IsLiquid || !(b.specificHeatCapacity>0) ||
               Recovery && !LiquidAt(b,k) || EssenceMode && (!LiquidAt(b,k) || !LiquidAt(c,k))){
                waitMaterials=true;return false;
            }
            double feedKg=input.capacityKg,richKg=left.capacityKg,returnKg=right.capacityKg;
            double wasteKg=EssenceMode?residue.capacityKg:0;
            double budget=dt/duration*FlowSteps+flowRemainder;
            double limit=Math.Min(source.Mass/feedKg,Math.Min(Room(left),Room(right)));
            if(EssenceMode)limit=Math.Min(limit,Room(residue));
            // At 5 kg/s the 20% gas stream exactly fills a 1 kg/s pipe.
            // Do not round a parcel above dt and leave trace gas blocking the next tick.
            double request=Math.Min(limit,Recovery?dt/duration:Math.Floor(budget)/FlowSteps);
            if(request<=0){if(budget<1)flowRemainder=budget;return false;}

            var reason=PlanCoolant(dt,out var coolant,out var kg,out var maxK);
            if(reason!=CoolingStop.None)return BlockCooling(reason);
            double coldCapacity=kg*(double)coolant.Element.specificHeatCapacity;
            double part=request,heat,heaterKDTU=0;
            float distillateK=k;
            if(!EssenceMode && !Recovery){
                var steam=ElementLoader.FindElementByHash(EthanolBase?SimHashes.EthanolGas:SimHashes.Steam);
                if(steam==null || !(steam.specificHeatCapacity>0) || !(k>b.highTemp && b.highTemp>b.lowTemp)){
                    waitMaterials=true;return false;
                }
                // The heater pays for raising the feed only. Unused heater
                // capacity is not heat that the coolant has to absorb.
                double heatToBoil=ChemMath.Heat(feedKg,source.Element.specificHeatCapacity,source.Temperature,k);
                if(heatToBoil>0){
                    double available=dt*WetChemSettings.HeaterKDTUPerSecond;
                    part=Math.Min(part,available/heatToBoil);
                    heaterKDTU=heatToBoil;
                }
                if(!(part>0)){waitHeat=true;return false;}
                request=part;
                if(!Condenser(returnKg,steam.specificHeatCapacity,b.specificHeatCapacity,k,b.highTemp,b.lowTemp,
                        coldCapacity,coolant.Temperature,maxK,ref part,out heat,out distillateK)){
                    MoveCoolant(dt,0,out _,out _);
                    return BlockCooling(CoolingStop.TooHot);
                }
            }else{
                // Solvent recovery has its own product temperatures and heat load.
                double initial=feedKg*source.Element.specificHeatCapacity*source.Temperature;
                double target=(richKg*a.specificHeatCapacity+returnKg*b.specificHeatCapacity+
                    (EssenceMode?wasteKg*c.specificHeatCapacity:0))*k;
                double sensible=(initial-target)/duration;
                double load=20+Math.Max(0,sensible);
                // 20 kDTU/s separation duty at nominal throughput. A warm feed
                // supplies its own sensible heat, never an electrical credit.
                heaterKDTU=duration*(20+Math.Max(0,-sensible));
                if(!ChemMath.Valid(heaterKDTU) || !ChemMath.Valid(load)){waitHeat=true;return false;}
                part=Math.Min(part,dt*WetChemSettings.HeaterKDTUPerSecond/heaterKDTU);
                request=part;
                double headroom=Math.Max(0,maxK-.001d-coolant.Temperature)*coldCapacity;
                if(!(headroom>0)){
                    MoveCoolant(dt,0,out _,out _);
                    return BlockCooling(CoolingStop.TooHot);
                }
                part=Math.Min(part,headroom/(duration*load));
                heat=part*duration*load;
            }
            float feed=(float)(part*feedKg);
            if(feed<=0 || source.Mass-feed==source.Mass)return false;
            float outA=(float)(part*richKg),outB=(float)(part*returnKg),outC=(float)(part*wasteKg);
            // Preflight the whole conversion before moving the coolant. No callback
            // may relabel a stored product or spend the other side of a blocked split.
            if(!PlanStill(feed,outA,outB,outC,k,distillateK)){waitMaterials=true;return false;}
            float inletK=coolant.Temperature;
            reason=MoveCoolant(dt,heat,out var absorbed,out _);
            if(reason!=CoolingStop.None)return BlockCooling(reason);
            ChemInventory.Commit(flowInputs,flowOutputs,true,feed);
            flowRemainder=Recovery || part<request || request>=limit?0:budget-Math.Floor(budget);
            // Bill only the mass committed after feed, space and coolant limits.
            workRate=(float)Math.Min(1,part*heaterKDTU/(dt*WetChemSettings.HeaterKDTUPerSecond));
            coolingRate=(float)Math.Min(1,part/request);
            kettleK=k;
            condensateK=distillateK;
            returnK=(float)(inletK+absorbed/coldCapacity);
            flowKgS=feed/dt;
            cycle=(cycle+part)%1;
            BottleFlow();
            return true;
        }

        void FlowPose()
        {
            if(!power.IsOperational){machine.Pose("off",0,1);return;}
            if(flowKgS>0)machine.Follow("distill",193,cycle);
            else if(waitCooling || waitMaterials || waitHeat || FlowFull())machine.Follow("paused",49,cycle);
            else machine.Pose("idle",0,48);
        }
    }
}
