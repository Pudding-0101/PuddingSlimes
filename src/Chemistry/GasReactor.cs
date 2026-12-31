using System;
using UnityEngine;
using KSerialization;
using Klei;

namespace Pudding.Slimes.Chemistry
{
    public sealed class GasReactorConfig:WetDeviceConfig
    {
        internal override WetChemSettings.Build Spec=>WetChemSettings.Reactor;
        internal override string Id=>WetIds.Reactor;
        internal override string Art=>ReactorMotion.Bank;
        public override void DoPostConfigureComplete(GameObject go)
        {
            base.DoPostConfigureComplete(go);
            go.AddOrGet<GasReactor>().Install();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class GasReactor:KMonoBehaviour,ISim200ms
    {
        // The first six bins map to ReactorLayout.Pipes in its declared order.
        const int FeedA=0,FeedB=1,Gas=2,Liquid=3,In=4,Back=5,Iron=6,Rust=7,Water=8,WaterPort=6;
        [Serialize] bool paused,liquid;
        [Serialize] double litres=ReactorCycle.RestLitres;
        [SerializeField] Storage first;
        [SerializeField] ManualDeliveryKG delivery;
        Storage[] bins;
        Operational power;
        EnergyConsumer consumer;
        ReactorMotion motion;
        ConduitFlow gasFlow,liquidFlow;
        readonly int[] cells=new int[7];
        readonly bool[] dispensed=new bool[6];
        readonly FlowUtilityNetwork.NetworkItem[] ends=new FlowUtilityNetwork.NetworkItem[7];
        bool connected;
        internal bool Paused=>paused;
        internal bool LiquidMode=>!urea && liquid;
        internal SimHashes FirstGas=>urea?AmmoniaMatter.Vapor:VentMatter.Nitrogen;
        internal SimHashes SecondGas=>urea?SimHashes.CarbonDioxide:SimHashes.Hydrogen;
        internal SimHashes Product=>urea?AmmoniaMatter.Granules:liquid?AmmoniaMatter.Aqueous:AmmoniaMatter.Vapor;
        internal ReactorCycle Last {get;private set;}
        internal double CoolantRate {get;private set;}
        internal bool Mirrored=>GetComponent<KBatchedAnimController>().FlipX;
        internal float IronLeft=>bins==null?0:bins[Iron].GetMassAvailable(SimHashes.Iron);
        internal float Pending(bool cold)=>bins==null?0:bins[cold?Liquid:Gas].ExactMassStored();
        internal Storage CoolantTank(bool input)=>bins?[input?In:Back];

        internal void Install()
        {
            var go=gameObject;
            Storage Insulated(float size){
                var s=ChemLayouts.Bin(go,size);
                s.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
                return s;
            }
            first=Insulated((float)ReactorCycle.NShare);
            Insulated((float)ReactorCycle.HShare);
            Insulated(1);Insulated(1);Insulated(10);Insulated(10);
            var iron=Insulated(5);
            Insulated(1);
            Insulated(2); // Append after the eight legacy bins.
            Insulated(8.5f);Insulated(11); // Urea feed buffers follow the nine existing bins.
            delivery=go.AddComponent<ManualDeliveryKG>();
            delivery.SetStorage(iron);
            delivery.RequestedItemTag=SimHashes.Iron.CreateTag();
            delivery.capacity=5;delivery.refillMass=1;
            delivery.MinimumMass=.01f;
            delivery.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            go.AddOrGet<DropAllWorkable>();
        }

        internal void SelectRecipe(bool enabled)
        {
            paused=!enabled;
            if(connected)delivery.Pause(paused || urea,"Reaction selection");
        }

        void SizeFeeds()
        {
            bins[FeedA].capacityKg=(float)ReactorCycle.NShare;
            bins[FeedB].capacityKg=(float)ReactorCycle.HShare;
        }

        // Products retain their original bin, element and pipe across mode changes.
        internal void ChooseOutput(bool cold){liquid=cold;ChooseUrea(false);}

        protected override void OnSpawn()
        {
            base.OnSpawn();
            var all=GetComponents<Storage>();
            int start=Array.IndexOf(all,first);
            if(start<0){
                var original=GetComponent<Building>()?.Def?.BuildingComplete?.GetComponent<GasReactor>();
                if(original!=null)start=Array.IndexOf(original.GetComponents<Storage>(),original.first);
            }
            if(delivery==null)delivery=GetComponent<ManualDeliveryKG>();
            if(start<0 || all.Length-start<11 || delivery==null){
                Debug.LogWarning("[PuddingSlimes] Gas reactor storage layout unavailable");return;
            }
            bins=new Storage[11];Array.Copy(all,start,bins,0,11);
            if(delivery.DebugStorage!=bins[Iron])delivery.SetStorage(bins[Iron]);
            SizeFeeds();
            SizeLiquidBin();
            delivery.Pause(paused || urea,"Reaction selection");
            power=GetComponent<Operational>();
            consumer=GetComponent<EnergyConsumer>();
            motion=GetComponent<ReactorMotion>();
            var building=GetComponent<Building>();
            gasFlow=Game.Instance.gasConduitFlow;liquidFlow=Game.Instance.liquidConduitFlow;
            for(int i=0;i<ends.Length;i++){
                var pipe=ReactorLayout.Pipes[i];
                cells[i]=pipe.Cell(building);
                var end=ends[i]=new FlowUtilityNetwork.NetworkItem(pipe.Kind,pipe.Input?Endpoint.Sink:Endpoint.Source,cells[i],gameObject);
                if(pipe.Kind==ConduitType.Gas)Game.Instance.gasConduitSystem.AddToNetworks(cells[i],end,true);
                else Game.Instance.liquidConduitSystem.AddToNetworks(cells[i],end,true);
            }
            gasFlow.AddConduitUpdater(GasIn);
            liquidFlow.AddConduitUpdater(CoolIn);
            gasFlow.AddConduitUpdater(GasOut,ConduitFlowPriority.Dispense);
            liquidFlow.AddConduitUpdater(LiquidOut,ConduitFlowPriority.Dispense);
            connected=true;
        }
        protected override void OnCleanUp()
        {
            connected=false;
            if(Game.Instance!=null){
                if(gasFlow!=null){gasFlow.RemoveConduitUpdater(GasIn);gasFlow.RemoveConduitUpdater(GasOut);}
                if(liquidFlow!=null){liquidFlow.RemoveConduitUpdater(CoolIn);liquidFlow.RemoveConduitUpdater(LiquidOut);}
                for(int i=0;i<ends.Length;i++)if(ends[i]!=null){
                    if(ReactorLayout.Pipes[i].Kind==ConduitType.Gas)Game.Instance.gasConduitSystem.RemoveFromNetworks(cells[i],ends[i],true);
                    else Game.Instance.liquidConduitSystem.RemoveFromNetworks(cells[i],ends[i],true);
                }
            }
            base.OnCleanUp();
        }

        void GasIn(float dt)
        {
            if(!connected || paused || !power.IsOperational)return;
            Receive(gasFlow,urea?AmmoniaIn:FeedA,FirstGas,dt,FeedA);
            Receive(gasFlow,urea?CarbonIn:FeedB,SecondGas,dt,FeedB);
        }
        void CoolIn(float dt)
        {
            if(!connected || ReactorAutomation.Read(power)==ReactorAutomation.Mode.Stopped)return;
            if(LiquidMode && !paused && power.IsOperational)Receive(liquidFlow,Water,SimHashes.Water,dt,WaterPort);
            Receive(liquidFlow,In,SimHashes.Vacuum,10f*dt);
        }
        void GasOut(float dt){if(connected)Send(gasFlow,Gas,dt);}
        void LiquidOut(float dt)
        {
            if(!connected)return;
            Send(liquidFlow,Liquid,10f*dt);
            if(!urea && bins[Liquid].capacityKg>1 && Pending(true)==0)SizeLiquidBin();
            Send(liquidFlow,Back,10f*dt);
        }
        void Receive(ConduitFlow flow,int slot,SimHashes wanted,float limit,int port=-1)
        {
            int cell=cells[port<0?slot:port];
            if(!flow.HasConduit(cell))return;
            var p=flow.GetContents(cell);
            if(!(p.mass>0) || (wanted!=SimHashes.Vacuum && wanted!=p.element))return;
            var bin=bins[slot];
            float held=bin.ExactMassStored();
            if(held>bin.GetMassAvailable(p.element))return;
            float take=Math.Min(Math.Min(limit,p.mass),bin.capacityKg-held);
            if(!(take>0) || held+take==held || p.mass-take==p.mass)return;
            var got=flow.RemoveElement(cell,take);
            if(got.mass>0)bin.AddElement(got.element,got.mass,got.temperature,got.diseaseIdx,got.diseaseCount,false,false);
        }
        PrimaryElement Head(int slot)
        {
            foreach(var obj in bins[slot].items){
                if(obj==null)continue;
                var p=obj.GetComponent<PrimaryElement>();
                if(p!=null && p.Mass>0)return p;
            }
            return null;
        }
        void Send(ConduitFlow flow,int slot,float limit)
        {
            dispensed[slot]=false;
            var p=Head(slot);
            if(p==null || !flow.HasConduit(cells[slot]))return;
            float amount=Math.Min(limit,p.Mass);
            if(!(amount>0) || p.Mass-amount==p.Mass)return;
            int germs=ChemMath.Germs(p.DiseaseCount,amount,p.Mass);
            float accepted=flow.AddElement(cells[slot],p.ElementID,amount,p.Temperature,p.DiseaseIdx,germs);
            dispensed[slot]=accepted>0;
            if(accepted>0)bins[slot].ConsumeAndGetDisease(p.ElementID.CreateTag(),accepted,out _,out _,out _);
        }
        bool CanSend(ConduitFlow flow,int slot,SimHashes id)
        {
            if(!flow.HasConduit(cells[slot]))return false;
            var packet=flow.GetContents(cells[slot]);
            if(packet.mass>0 && packet.element!=id)return false;
            var stored=bins[slot];
            return stored.ExactMassStored()<=stored.GetMassAvailable(id) &&
                stored.ExactMassStored()<stored.capacityKg && (dispensed[slot] || !flow.IsConduitFull(cells[slot]));
        }
        static double Capacity(PrimaryElement e)=>e==null?0:(double)e.Mass*e.Element.specificHeatCapacity;
        bool Cooler(ref ReactorCycle tick,PrimaryElement coolant)
        {
            if(!liquidFlow.HasConduit(cells[In]) || coolant==null){
                tick.Cooler=CoolerState.Inlet;return false;
            }
            if(!CanSend(liquidFlow,Back,coolant.ElementID)){
                tick.Cooler=CoolerState.Return;return false;
            }
            tick.CoolKg=Math.Min(tick.Dt*10,Math.Min(coolant.Mass,bins[Back].capacityKg-bins[Back].ExactMassStored()));
            tick.CoolK=coolant.Temperature;
            tick.CoolCp=coolant.Element.specificHeatCapacity;
            tick.CoolBoil=coolant.Element.highTemp;
            tick.Cooler=CoolerState.Bypass;
            return tick.CoolKg>0;
        }
        void Run(ref ReactorCycle step,PrimaryElement a,PrimaryElement b)
        {
            if(step.ChamberK>0 && step.Watts>0){
                if(a!=null)a.Temperature=(float)step.ChamberK;
                if(b!=null)b.Temperature=(float)step.ChamberK;
            }
            if(step.Made<=0)return;
            bins[FeedA].ConsumeAndGetDisease(FirstGas.CreateTag(),(float)(step.Made*ReactorCycle.NShare),out var usedA,out var bugsA,out _);
            bins[FeedB].ConsumeAndGetDisease(SecondGas.CreateTag(),(float)(step.Made*ReactorCycle.HShare),out var usedB,out var bugsB,out _);
            var bugs=SimUtil.CalculateFinalDiseaseInfo(bugsA,bugsB);
            step.Made=usedA+usedB;
            float output=(float)step.Made;
            if(LiquidMode){
                bins[Water].ConsumeAndGetDisease(SimHashes.Water.CreateTag(),output*4,out var water,out var wb,out _);
                output+=water;
                bugs=SimUtil.CalculateFinalDiseaseInfo(bugs,wb);
            }
            bins[LiquidMode?Liquid:Gas].AddElement(Product,output,(float)step.ProductK,bugs.idx,bugs.count,false,false);
            bins[Iron].ConsumeAndGetDisease(SimHashes.Iron.CreateTag(),(float)(step.Made*ReactorCycle.IronRatio),out var fe,out var fg,out float ironK);
            if(fe>0)bins[Rust].AddElement(SimHashes.Rust,fe,ironK,fg.idx,fg.count,false,false);
            if(bins[Rust].ExactMassStored()>=.099999f || IronLeft<=0)
                bins[Rust].DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
        }

        public void Sim200ms(float dt)
        {
            if(!connected || !(dt>0) || !ChemMath.Valid(dt))return;
            var mode=ReactorAutomation.Read(power);
            if(urea){RunUrea(dt,mode);return;}
            var a=Head(FeedA);var b=Head(FeedB);
            bool readyA=a!=null && a.ElementID==FirstGas,readyB=b!=null && b.ElementID==SecondGas;
            double ca=Capacity(a),cb=Capacity(b);
            var product=Product;
            var fluid=ElementLoader.FindElementByHash(AmmoniaMatter.Aqueous);
            var water=Head(Water);
            var tick=new ReactorCycle{
                Dt=dt,FeedA=readyA?a.Mass:0,FeedB=readyB?b.Mass:0,Iron=IronLeft,Liquid=LiquidMode,
                FeedCapacity=ca+cb,FeedK=ca+cb>0?(ca*(a==null?0:a.Temperature)+cb*(b==null?0:b.Temperature))/(ca+cb):0,
                Litres=litres,GasCp=ElementLoader.FindElementByHash(AmmoniaMatter.Vapor).specificHeatCapacity,
                Water=water!=null && water.ElementID==SimHashes.Water?water.Mass:0,
                WaterK=water==null?0:water.Temperature,WaterCp=water==null?0:water.Element.specificHeatCapacity,
                LiquidCp=fluid.specificHeatCapacity,
                Boil=AmmoniaMatter.BoilK,Melt=AmmoniaMatter.MeltK
            };
            int slot=LiquidMode?Liquid:Gas;
            if(CanSend(LiquidMode?liquidFlow:gasFlow,slot,product))
                tick.Room=bins[slot].capacityKg-bins[slot].ExactMassStored();
            if(mode==ReactorAutomation.Mode.Stopped)tick.State=ReactionState.Offline;
            else if(mode==ReactorAutomation.Mode.CoolantOnly)tick.State=ReactionState.Automation;
            else if(paused)tick.State=ReactionState.Paused;
            var coolant=Head(In);
            bool through=mode!=ReactorAutomation.Mode.Stopped && Cooler(ref tick,coolant);
            tick.Plan();
            Circulate(ref tick,through,coolant);
            Run(ref tick,a,b);
            litres=tick.Litres;
            Last=tick;
            bool active=tick.Watts>0;
            if(consumer!=null)consumer.BaseWattageRating=active?(float)tick.Watts:(float)ReactorCycle.RatedWatts;
            if(power.IsActive!=active)power.SetActive(active);
            motion.SetReadings((float)tick.Load,(float)tick.Pressure,(float)tick.ChamberK,(float)CoolantRate);
        }
    }
}
