using UnityEngine;
using System;

namespace Pudding.Slimes.Chemistry
{
    internal static class PlantBlend
    {
        internal const string Id="PuddingPlantBlend";
        internal const int PeelKg=2, FiberKg=38, WaterKg=60;
        internal const int OilKg=25, WasteKg=60, MudKg=15;
        internal const int Seconds=300;
    }

    public static class ChemLayouts
    {
        public const int Feed=0, Concentrate=1, Water=2, CoolIn=3, CoolOut=4;
        public const int SettledLiquid=0, SettlerFeed=1, SettledWaste=2;
        internal const int MixedLiquid=0;

        // Call from DoPostConfigurePreview and DoPostConfigureUnderConstruction
        // when an unpowered building would otherwise have no port overlay.
        public static void Preview(GameObject go)=>go.AddOrGet<BuildingCellVisualizer>();

        public static Storage Bin(GameObject go,float kg)
        {
            if(!ChemMath.Valid(kg)||kg<=0)throw new ArgumentOutOfRangeException(nameof(kg));
            var s=go.AddComponent<Storage>();
            s.capacityKg=kg;
            s.showInUI=true;
            s.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
            return s;
        }
        public static ChemLine Port(GameObject go,int id,int x,int y,SimHashes material,
            float kg,float rate,bool input=false,bool pipeOnly=false)
        {
            return new ChemLine{
                slot=id, x=x,y=y,element=material,input=input,pipeOnly=pipeOnly,
                tank=Bin(go,kg),kgPerSecond=rate,
                fetch=input && !pipeOnly ? go.AddComponent<ManualDeliveryKG>() : null
            };
        }
        // The caller sets the energy port and power rating, not a default
        // liquid port. Never configure a second ConduitConsumer on these cells.
        public static ChemPorts Distiller(GameObject go,SimHashes nutrient,SimHashes concentrate,
            float bufferKg,float productRate,float coolantRate)
            => Still(go,nutrient,100,concentrate,5,SimHashes.Water,95,bufferKg,productRate,coolantRate);

        // Like the aquatuner and steam turbine, insulate stored parcels only.
        // Storage reapplies this on spawn and restores ambient exchange on removal.
        internal static Storage InsulateStillTank(Storage tank)
        {
            tank.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            return tank;
        }

        // The two recipes share port coordinates. Bind once per prefab.
        internal static ChemPorts Still(GameObject go,SimHashes input,float inputKg,
            SimHashes left,float leftKg,SimHashes right,float rightKg,
            float bufferKg,float productRate,float coolantRate)
        {
            go.AddOrGet<ChemProcess>();
            var bridge=go.AddOrGet<ChemPorts>();
            bridge.Bind(
                Port(go,Feed,-1,2,input,inputKg,productRate,true).WithContinuousFeed(),
                Port(go,Concentrate,-1,0,left,leftKg,productRate).WithOutlet(LiquidOutlet.Concentrate),
                Port(go,Water,1,0,right,rightKg,productRate).WithOutlet(LiquidOutlet.Condensate),
                Port(go,CoolIn,1,1,SimHashes.Vacuum,bufferKg,coolantRate,true,true),
                Port(go,CoolOut,1,2,SimHashes.Vacuum,bufferKg,coolantRate,false,true).WithOutlet(LiquidOutlet.CoolantReturn));
            foreach(var line in bridge.ControlLines)InsulateStillTank(line.tank);
            return bridge;
        }
        public static ChemPorts Settler(GameObject go,SimHashes nutrient,float rate,CellOffset output,SimHashes feed,
            Action<ChemLine> installBins=null)
        {
            go.AddOrGet<ChemProcess>();
            var bridge=go.AddOrGet<ChemPorts>();
            // Preserve the old storage ordinals and route bit 0. Both input modes
            // use the original 100 kg feed bin and its single delivery chore.
            var product=Port(go,SettledLiquid,output.x,output.y,nutrient,80,rate).WithOutlet(LiquidOutlet.Nutrient);
            var inlet=Port(go,SettlerFeed,0,2,feed,100,10,true);
            // Append the second liquid tank only after all historical settlement bins.
            installBins?.Invoke(inlet);
            var waste=Port(go,SettledWaste,1-output.x,0,SimHashes.DirtyWater,PlantBlend.WasteKg,rate)
                .WithOutlet(LiquidOutlet.SettledWaste);
            bridge.Bind(inlet,product,waste);
            return bridge;
        }

        internal static ChemPorts Mixer(GameObject go,Storage product,SimHashes initial)
        {
            var bridge=go.AddOrGet<ChemPorts>();
            product.capacityKg=100;
            bridge.Bind(new ChemLine{slot=MixedLiquid,x=2,y=0,tank=product,
                element=initial,kgPerSecond=10}.WithOutlet(LiquidOutlet.Mixture));
            return bridge;
        }

        // The queue may already point at a different recipe on load. The
        // actual parcel is authoritative, including after partial discharge.
        internal static void DrainMix(ChemPorts ports)
        {
            var tank=ports.Tank(MixedLiquid);
            foreach(var item in tank.items){
                if(item==null)continue;
                var e=item.GetComponent<PrimaryElement>();
                if(e==null || e.Mass<=0 || !e.Element.IsLiquid)continue;
                if(ports.Material(MixedLiquid)!=e.ElementID)
                    ports.SetMaterial(MixedLiquid,e.ElementID,tank.capacityKg);
                ports.Gate(MixedLiquid,true);
                ports.Bottle(MixedLiquid);
                return;
            }
            ports.Gate(MixedLiquid,false);
        }

        // Exchange one real coolant packet. If there is no return capacity
        // or the packet could boil, do not consume it and do not advance work.
        public static bool Cool(ChemPorts ports,double heat,float maxK,out double exchanged)
        {
            exchanged=0;
            var inlet=ports.Tank(CoolIn);
            var outlet=ports.Tank(CoolOut);
            if(outlet.ExactMassStored()>0 || inlet.items.Count!=1)return false;
            var o=inlet.items[0];
            if(o==null)return false;
            var e=o.GetComponent<PrimaryElement>();
            if(e==null || e.Mass>outlet.capacityKg)return false;
            float before=e.Temperature;
            if(!ChemProcess.WarmLiquid(e,heat,maxK,out exchanged))return false;
            if(inlet.Transfer(o,outlet,false,true))return true;
            e.Temperature=before;
            exchanged=0;
            return false;
        }

        // Mass is always read from the two physical product tanks.
        public static void DistillerOutput(ChemProcess machine,ChemPorts ports,bool stopped)
        {
            machine.HoldOutputs(stopped?"hold_grid":"drain_grid",
                ChemMath.Released(ports.Stored(Water),95),
                ChemMath.Released(ports.Stored(Concentrate),5),17,9);
        }
        public static void DistillerPose(ChemProcess machine,bool stopped)
        {
            switch(machine.Batch.Stage){
                case Phase.Empty: machine.Pose(stopped?"off":"idle",0,stopped?1:48);break;
                case Phase.Fill: machine.Follow(stopped?"fill_hold":"fill",49);break;
                case Phase.Heat: machine.Follow(stopped?"heat_hold":"heat",49);break;
                case Phase.Process: machine.Follow(stopped?"paused":"distill",stopped?49:193);break;
                case Phase.Finish:
                    if(stopped)machine.Pose("paused",48,49);
                    else machine.Follow("cool",25);
                    break;
                case Phase.Ready: machine.Pose(stopped?"paused":"ready",stopped?48:0,stopped?49:1);break;
                case Phase.Drain: DistillerOutput(machine,machine.GetComponent<ChemPorts>(),stopped);break;
            }
        }
        public static void SettlerPose(ChemProcess machine,ChemPorts ports)
        {
            bool fast=machine.Batch.Accelerated;
            switch(machine.Batch.Stage){
                case Phase.Empty: machine.Pose("idle",0,48);break;
                case Phase.Fill: machine.Follow("working_pre",24);break;
                case Phase.Process: machine.Follow(fast?"flocculate":"settle",fast?49:97);break;
                case Phase.Ready: machine.Pose("ready",0,1);break;
                case Phase.Drain:
                    float main=ports.Stored(SettledLiquid),waste=ports.Stored(SettledWaste);
                    bool split=machine.Batch.Recipe==PlantBlend.Id;
                    bool pipe=(main>0 && ports.Mode(SettledLiquid)==Route.Pipe) ||
                        (waste>0 && ports.Mode(SettledWaste)==Route.Pipe);
                    machine.Follow(pipe?"pipe_out":"bottle_out",36,ChemMath.Released(main+waste,
                        ports.Tank(SettledLiquid).capacityKg+(split?ports.Tank(SettledWaste).capacityKg:0)));
                    break;
                case Phase.Residue: machine.Follow("sediment_out",24);break;
            }
        }
    }
}
