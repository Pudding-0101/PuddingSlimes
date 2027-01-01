using System;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    // Only stage, preferences and the heat ledger are saved here. Real Storage
    // holds every kilogram, including vapor between the kettle and condenser.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class WetSeparation:KMonoBehaviour,ISim200ms
    {
        [SerializeField] private bool distiller;
        [SerializeField] private Storage solution,additive,sediment,vapor,chamber;
        [SerializeField] private ManualDeliveryKG liquidFetch,solidFetch;
        [Serialize] private bool preferFloc; // Keep the save key. Enabled now requires a full dose.
        // Saved separately per machine. Old units default to the original water route.
        [Serialize] private bool ethanolBase;
        internal bool EthanolBase=>ethanolBase && !PlantMode && !SeaMode && !EssenceMode;
        SimHashes DilutionId=>WasteMode?AmmoniaMatter.Effluent:PlantMode?BlendHash:SeaMode?SeaHash:EthanolBase?WetIds.AlcoholGelHash:WetIds.DilutedHash;
        SimHashes NutrientId=>WasteMode?SimHashes.DirtyWater:PlantMode?OilHash:SeaMode?SimHashes.DirtyWater:EthanolBase?WetIds.AlcoholFeedHash:WetIds.FeedHash;
        internal bool BaseEditable=>machine!=null && ports!=null && power!=null && !machine.Batch.Busy &&
            (distiller?RecipeEditable && !EssenceMode:Batch.Stage==Phase.Empty && SeaEmpty);

        int FeedKg=>WasteMode?150:SettlingBatchKg;
        // Append after the wastewater tank. Old saves have the active batch
        // in the original inlet and must keep the first seven storage indices.
        internal void InstallChamber()=>chamber=Bin(gameObject,SettlingBatchKg);

        void ConfigureSettler()
        {
            sediment.capacityKg=WasteMode?25:SedimentKg+1;
            chamber.capacityKg=FeedKg;
            ports.SetMaterial(SettlerFeed,DilutionId,FeedKg);
            ports.SetMaterial(SettledLiquid,NutrientId,WasteMode?125:PlantMode?PlantBlend.OilKg:SeaMode?Seawater.WaterKg:80);
        }

        internal void ChooseBase(int mode)
        {
            if(!BaseEditable || BaseMode==mode || mode<0 || mode>(distiller?2:4))return;
            if(distiller){
                // Return every incompatible parcel under its old identity first.
                ports.ReturnFeed(Feed);ports.ReturnFeed(Concentrate);ports.ReturnFeed(Water);
                if(ports.Stored(Feed)>0 || !EmptyProducts()){Gates();return;}
                flowRemainder=0;
            }else{
                ports.Gate(SettlerFeed,false);
                solidFetch.Pause(true,"Change settling solvent");
                if((mode>=3 || (mode!=2 && !preferFloc)) && additive.ExactMassStored()>0)
                    additive.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
                if(solution.ExactMassStored()>0)
                    solution.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
                if(solution.ExactMassStored()>0){Gates();return;}
            }
            industrial=mode==(distiller?2:4);
            plantBlend=mode==3;
            filterSea=!distiller && mode==2;
            ethanolBase=mode==1;
            waitCooling=waitHeat=waitMaterials=false;
            if(distiller)ConfigureFeed();else ConfigureSettler();
            Gates();
            Pose();
        }
        [Serialize] private double exchangeRemaining;
        private ChemProcess machine;
        private ChemPorts ports;
        private Operational power;
        private bool waitCooling,waitHeat,waitMaterials;
        private EnergyConsumer consumer;
        private float workRate, coolingRate;
        private enum CoolingStop { None, NoInlet, NoReturn, ReturnFull, NoFluid, TooHot, Invalid }
        private CoolingStop coolingStop;
        private ChemBatch Batch=>machine.Batch;
        private const float OutK=368.15f;
        internal const int SettlingBatchKg=100, GelKg=40, DustKg=20;
        const int SedimentKg=SettlingBatchKg-80;
        internal bool IsSettler=>!distiller;
        internal const int FlocCapacityKg=20, FlocRefillKg=10;
        internal float FlocStock=>additive.GetMassAvailable((Tag)WetIds.Floc);
        internal bool WaitingForFloc=>!distiller && !WasteMode && !PlantMode &&
            (Batch.Stage==Phase.Empty ? PreferFloc :
             (Batch.Stage==Phase.Fill || Batch.Stage==Phase.Process) && (SeaMode || Batch.Accelerated)) &&
            FlocStock<Seawater.FlocKg;
        internal bool PreferFloc
        {
            get=>!distiller && !WasteMode && !PlantMode && (SeaMode || preferFloc);
            set{
                if(distiller || WasteMode || PlantMode || SeaMode || power==null || machine==null || solidFetch==null || value==preferFloc)return;
                preferFloc=value;
                // Re-evaluate deliveries immediately. The current batch has its own locked mode.
                Gates();
            }
        }

        internal void InstallStill()
        {
            distiller=true;
            vapor=InsulateStillTank(Bin(gameObject,95));
            residue=InsulateStillTank(Bin(gameObject,Extraction.WasteKg));
            recoveredGas=InsulateStillTank(Bin(gameObject,20));
        }
        internal void InstallSettler(ChemLine inlet)
        {
            solution=inlet.tank;
            liquidFetch=inlet.fetch;
            additive=Bin(gameObject,FlocCapacityKg);
            sediment=Bin(gameObject,SedimentKg+1);
            solidFetch=Delivery(additive,WetIds.Floc);
            ConfigureFlocStorage();
            sulfurBin=Bin(gameObject,Seawater.SulfurKg);
            meshSlot=Bin(gameObject,FiberFilter.FiberKg);
            meshFetch=Delivery(meshSlot,FiberFilter.Id);
            meshFetch.MinimumMass=FiberFilter.FiberKg;
        }
        void ConfigureFlocStorage()
        {
            // Reapply on load so existing one-kilogram bins keep their contents and slot.
            additive.capacityKg=solidFetch.capacity=FlocCapacityKg;
            solidFetch.refillMass=FlocRefillKg;
        }
        ManualDeliveryKG Delivery(Storage bin,Tag tag)
        {
            var d=gameObject.AddComponent<ManualDeliveryKG>();
            d.SetStorage(bin);d.RequestedItemTag=tag;
            d.capacity=d.refillMass=bin.capacityKg;
            d.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            d.MinimumMass=.001f;d.FillToCapacity=false;d.Pause(true,"Initial state");
            return d;
        }
        internal bool ResolveSetup()
        {
            ports=GetComponent<ChemPorts>();
            if(ports==null || !ports.Resolve())return false;
            var config=ports.Template<WetSeparation>();
            if(config==null)return ports.InvalidLayout("wet separation template");
            distiller=config.distiller;
            if(distiller){
                vapor=ports.Local(config.vapor);
                residue=ports.Local(config.residue);
                recoveredGas=ports.Local(config.recoveredGas);
                if(recoveredGas==null)return ports.InvalidLayout("recovered ammonia");
                if(vapor==null || residue==null || vapor==residue)return ports.InvalidLayout("distiller vapor or residue");
            }else{
                solution=ports.Local(config.solution);
                chamber=ports.Local(config.chamber);
                if(chamber==null || chamber==solution)return ports.InvalidLayout("settler chamber");
                additive=ports.Local(config.additive);
                sediment=ports.Local(config.sediment);
                liquidFetch=ports.Local(config.liquidFetch);
                solidFetch=ports.Local(config.solidFetch);
                if(solution==null || additive==null || sediment==null || liquidFetch==null || solidFetch==null)
                    return ports.InvalidLayout("settler inputs or sediment");
                if(liquidFetch.DebugStorage!=solution)liquidFetch.SetStorage(solution);
                if(solidFetch.DebugStorage!=additive)solidFetch.SetStorage(additive);
                ConfigureFlocStorage();
                sulfurBin=ports.Local(config.sulfurBin);
                if(sulfurBin==null)return ports.InvalidLayout("sulfur bin");
                meshSlot=ports.Local(config.meshSlot);
                meshFetch=ports.Local(config.meshFetch);
                if(meshSlot==null || meshFetch==null)return ports.InvalidLayout("filter mesh");
                if(meshFetch.DebugStorage!=meshSlot)meshFetch.SetStorage(meshSlot);
            }
            machine=GetComponent<ChemProcess>();
            power=GetComponent<Operational>();
            return true;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(!ResolveSetup())return;
            if(distiller){
                consumer=GetComponent<EnergyConsumer>();
                ConnectRecovery();
                ConfigureFeed();
            }else ConfigureSettler();
            InstallControls();
            Gates();
            Pose();
        }
        void Gates()
        {
            bool run=power.IsOperational;
            Phase phase=Batch.Stage;
            bool fill=run && phase==Phase.Empty;
            bool drain=run && phase==Phase.Drain;
            if(!distiller){
                // The inlet has space for one future batch, including while
                // the current products are waiting for a clear outlet.
                ports.Gate(SettlerFeed,run && phase!=Phase.Fill &&
                    (phase!=Phase.Process || chamber.GetMassAvailable(DilutionId)>=FeedKg));
                meshFetch.Pause(!run || Mesh!=null,"Settling filter");
                // ManualDeliveryKG checks stock < refillMass and orders the capacity deficit.
                // Keep outstanding deliveries alive across processing and blocked outlets.
                bool needFloc=run && (PreferFloc || WaitingForFloc);
                solidFetch.Pause(!needFloc,"Settling mode");
                ports.Gate(SettledLiquid,drain);
                ports.Gate(SettledWaste,PlantMode && drain);
            }else{
                ports.Gate(Feed,fill && FlowMode && !FlowFull());
                ports.Gate(Concentrate,!Recovery && (drain || run && FlowMode));
                ports.Gate(Water,drain || run && FlowMode);
                // Both ends of the coolant circuit remain open between batches.
                ports.Gate(CoolIn,run);
                ports.Gate(CoolOut,run);
            }
        }
        bool Heating=>Batch.Stage==Phase.Heat || Batch.Stage==Phase.Process;
        void Pose()
        {
            if(FlowMode){FlowPose();return;}
            if(distiller)DistillerPose(machine,!power.IsOperational || waitCooling || waitHeat || waitMaterials);
            else SettlerPose(machine,ports);
        }
        public void Sim200ms(float dt)
        {
            if(machine==null || Batch.Busy || !(dt>0) || !ChemMath.Valid(dt))return;
            waitCooling=waitHeat=waitMaterials=false;
            coolingStop=CoolingStop.None;
            workRate=coolingRate=flowKgS=0;
            bool consuming=false;
            if(power.IsOperational){
                if(distiller){
                    consuming=FlowMode?RunFlow(dt):!EssenceMode && RunStill(dt);
                    // No heat duty during filling, product discharge or standby.
                    // A failed exchange may already have bypassed a hot parcel.
                    if(!consuming && !waitCooling)MoveCoolant(dt,0,out _,out _);
                }
                else RunSettler(dt);
            }
            if(distiller){
                if(consumer!=null)consumer.BaseWattageRating=consuming
                    ? Math.Min(WetChemSettings.Watts,HeatWatts(workRate*WetChemSettings.HeaterKDTUPerSecond))
                    : WetChemSettings.Watts; // EnergyConsumer draws zero when Operational is inactive.
                if(power.IsActive!=consuming)power.SetActive(consuming);
            }
            Gates();
            Pose();
        }

        bool SealFeed()
        {
            float need=FeedKg-chamber.GetMassAvailable(DilutionId);
            if(need<=0)return true;
            var tag=DilutionId.CreateTag();
            if(!ReadHeat(solution,tag,need,out _))return false;
            // Keep intact bottles and their temperature and disease data.
            // Split only when a delivery exceeded the selected recipe size.
            if(solution.items.Count==1 && solution.ExactMassStored()==need)
                return solution.Transfer(solution.items[0],chamber,false,true);
            solution.ConsumeAndGetDisease(tag,need,out float moved,out var germs,out float k);
            if(moved>0)chamber.AddLiquid(DilutionId,moved,k,germs.idx,germs.count,false,false);
            return chamber.GetMassAvailable(DilutionId)>=FeedKg;
        }

        void RunSettler(float dt)
        {
            var b=Batch;long ticket=b.Sequence;
            var mesh=NeedsFilter?Mesh:null;
            if((NeedsFilter && mesh==null) || WaitingForFloc)return;
            if(b.Stage==Phase.Empty){
                if(WasteMode){
                    if(SeaEmpty && solution.GetMassAvailable(DilutionId)>=150)
                        b.Begin(AmmoniaMatter.Mixed,false,1,()=>true);
                    return;
                }
                if(SeaMode){StartSea();return;}
                if(solution.GetMassAvailable(DilutionId)<SettlingBatchKg || !SeaEmpty)return;
                bool fast=PreferFloc;
                // Inputs remain sealed in their dedicated bins until the one
                // material transaction. Dismantling earlier returns those inputs.
                b.Begin(PlantMode?PlantBlend.Id:WetIds.Settle,fast,24d/24,()=>true);
                return;
            }
            // The first processing tick after loading an older save also
            // passes here. Never draw from the inlet twice for one batch.
            if((b.Stage==Phase.Fill || b.Stage==Phase.Process) && !SealFeed())return;
            if(!b.Tick(dt,true))return;
            switch(b.Stage){
                case Phase.Fill:
                    b.Move(ticket,Phase.Fill,Phase.Process,PlantMode?PlantBlend.Seconds:(SeaMode || b.Accelerated)?
                        WetChemSettings.AcceleratedSeconds:WetChemSettings.SettleSeconds);
                    break;
                case Phase.Process:
                    waitMaterials=!(WasteMode?TreatWaste(ticket):SeaMode?FinishSea(ticket):Settle(ticket));
                    // Only a successful Process -> Ready material transfer wears the mesh.
                    if(!waitMaterials)mesh.Use(meshSlot);
                    break;
                case Phase.Ready:
                    b.Move(ticket,Phase.Ready,Phase.Drain,36d/24);
                    break;
                case Phase.Drain:
                    ports.Bottle(SettledLiquid);
                    if(PlantMode)ports.Bottle(SettledWaste);
                    if(ports.Stored(SettledLiquid)==0 && ports.Stored(SettledWaste)==0)b.Move(ticket,Phase.Drain,Phase.Residue,24d/24);
                    break;
                case Phase.Residue:
                    b.Move(ticket,Phase.Residue,Phase.Empty,0,()=>{
                        sediment.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
                        if(SeaMode)sulfurBin.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
                        return sediment.ExactMassStored()==0 && (!SeaMode || sulfurBin.ExactMassStored()==0);
                    });
                    break;
            }
        }

        static bool ReadHeat(Storage bin,Tag tag,float mass,out double energy)=>
            ReadHeat(bin,tag,mass,out energy,out _);
        static bool ReadHeat(Storage bin,Tag tag,float mass,out double energy,out double capacity)
        {
            energy=capacity=0;float found=0;
            foreach(var obj in bin.items){
                if(obj==null)continue;
                var p=obj.GetComponent<PrimaryElement>();
                if(p==null || !obj.HasTag(tag) || p.MassPerUnit!=1 || p.Element==null || !(p.Temperature>0))return false;
                float take=Math.Min(mass-found,p.Mass);
                double c=take*(double)p.Element.specificHeatCapacity;
                if(!(c>0))return false;
                energy+=c*p.Temperature;
                capacity+=c;
                found+=take;
                if(found>=mass)return energy>0 && !double.IsInfinity(energy);
            }
            return false;
        }
        bool Settle(long ticket)
        {
            bool fast=!PlantMode && Batch.Accelerated;
            float mudKg=PlantMode?PlantBlend.MudKg:SedimentKg+(fast?1:0);
            float mainKg=PlantMode?PlantBlend.OilKg:80;
            float wasteKg=PlantMode?PlantBlend.WasteKg:0;
            var outLiquid=ports.Tank(SettledLiquid);
            var waste=ports.Tank(SettledWaste);
            if(!SeaEmpty || outLiquid.capacityKg<mainKg || waste.capacityKg<wasteKg || sediment.capacityKg<mudKg)return false;
            var prefab=Assets.TryGetPrefab(WetIds.Mud);
            var solid=prefab==null?null:prefab.GetComponent<PrimaryElement>();
            var liquid=ElementLoader.FindElementByHash(NutrientId);
            if(solid==null || solid.MassPerUnit!=1 || solid.Element==null || liquid==null || !liquid.IsLiquid ||
                !ReadHeat(chamber,DilutionId.CreateTag(),SettlingBatchKg,out double energy,out double capacity))return false;
            if(fast){
                if(!ReadHeat(additive,WetIds.Floc,1,out double extra,out double extraCapacity))return false;
                energy+=extra;
                capacity+=extraCapacity;
            }
            // Passive settling keeps the mixed input temperature. The backing
            // element of a loose sediment item must not heat or boil the feed.
            float k=(float)(energy/capacity);
            if(!LiquidAt(liquid,k) || (PlantMode && !LiquidAt(ElementLoader.FindElementByHash(SimHashes.DirtyWater),k)))return false;
            // Sediment and flocculant can be loose prefabs backed by another
            // element. Their prefab tags, not their backing elements, identify them.
            return Batch.Move(ticket,Phase.Process,Phase.Ready,0,()=>{
                var mud=GameUtil.KInstantiate(prefab,Grid.SceneLayer.Ore);
                var pe=mud.GetComponent<PrimaryElement>();
                pe.Units=mudKg;pe.Temperature=k;
                mud.transform.SetPosition(transform.GetPosition());
                chamber.ConsumeAndGetDisease(DilutionId.CreateTag(),SettlingBatchKg,out _,out var germs,out _);
                if(fast){
                    additive.ConsumeAndGetDisease(WetIds.Floc,1,out _,out var extra,out _);
                    germs=Klei.SimUtil.CalculateFinalDiseaseInfo(germs,extra);
                }
                int toLiquid=ChemMath.Germs(germs.count,mainKg,mainKg+wasteKg+mudKg);
                int toWaste=PlantMode?ChemMath.Germs(germs.count-toLiquid,wasteKg,wasteKg+mudKg):0;
                pe.AddDisease(germs.idx,germs.count-toLiquid-toWaste,"Settling");
                mud.GetComponent<Pickupable>().prevent_absorb_until_stored=true;
                mud.SetActive(true);
                sediment.Store(mud,true,false,false);
                outLiquid.AddLiquid(NutrientId,mainKg,k,germs.idx,toLiquid,false,false);
                if(PlantMode)waste.AddLiquid(SimHashes.DirtyWater,wasteKg,k,germs.idx,toWaste,false,false);
                return true;
            });
        }

        static bool LiquidAt(Element element,float k)=>element!=null && element.IsLiquid &&
            element.specificHeatCapacity>0 && k>element.lowTemp && (element.highTemp<=0 || k<element.highTemp);

        bool BlockCooling(CoolingStop reason)
        {
            coolingStop=reason;
            waitCooling=true;
            return false;
        }

        // Plan a fractional step from real mass, SHC and temperature headroom.
        // Never send the entire 10 kg buffer for one 200 ms simulation interval.
        bool Exchange(ref double step,double load,float dt,out double absorbed)
        {
            absorbed=0;
            if(!(load>0) || !ChemMath.Valid(load) || !(step>0)){
                waitHeat=true;return false;
            }
            double requested=step;
            var reason=MoveCoolant(dt,step*load,out absorbed,out bool limited);
            if(reason!=CoolingStop.None)return BlockCooling(reason);
            if(limited)step=Math.Min(step,absorbed/load);
            workRate=(float)Math.Min(1,step/dt);
            coolingRate=(float)Math.Min(1,step/requested);
            return true;
        }

        CoolingStop PlanCoolant(float dt,out PrimaryElement pe,out float kg,out float limit)
        {
            pe=null;kg=limit=0;
            var flow=Game.Instance.liquidConduitFlow;
            int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
            if(!flow.HasConduit(input))return CoolingStop.NoInlet;
            if(!flow.HasConduit(output))return CoolingStop.NoReturn;
            var from=ports.Tank(CoolIn);
            var to=ports.Tank(CoolOut);
            float space=to.capacityKg-to.ExactMassStored();
            // ONI advances the pipe once per second, while we run five times.
            // Refill only the actual free space in our independent return tank.
            // A full pipe after our own write is not a failed delivery.
            if(space<=0 || (!ports.Dispensed(CoolOut) && flow.IsConduitFull(output)))
                return CoolingStop.ReturnFull;
            foreach(var o in from.items){
                if(o==null)continue;
                var p=o.GetComponent<PrimaryElement>();
                if(p!=null && p.Mass>0){pe=p;break;}
            }
            if(pe==null)return CoolingStop.NoFluid;
            var e=pe.Element;
            var id=pe.ElementID;
            float temp=pe.Temperature;
            if(e==null || !e.IsLiquid || pe.MassPerUnit!=1 || !pe.gameObject.HasTag(id.CreateTag()) ||
                !(temp>0) || !(e.specificHeatCapacity>0))return CoolingStop.Invalid;
            var pipe=flow.GetContents(output);
            if((pipe.mass>0 && pipe.element!=id) || to.GetMassAvailable(id)<to.ExactMassStored())
                return CoolingStop.ReturnFull;
            kg=Math.Min(Math.Min(space,pe.Mass),WetChemSettings.CoolantKgS*dt);
            if(!(kg>0) || pe.Mass-kg==pe.Mass)return CoolingStop.ReturnFull;
            limit=WetChemSettings.CoolantLimitK;
            if(e.highTemp>0)limit=Math.Min(limit,e.highTemp);
            return CoolingStop.None;
        }

        CoolingStop MoveCoolant(float dt,double demand,out double absorbed,out bool limited)
        {
            absorbed=0;limited=false;
            var stop=PlanCoolant(dt,out var pe,out float kg,out float limit);
            if(stop!=CoolingStop.None)return stop;
            var from=ports.Tank(CoolIn);
            var to=ports.Tank(CoolOut);
            var e=pe.Element;
            var id=pe.ElementID;
            float temp=pe.Temperature;
            // Keep the stored float strictly below both limits. Hot packets
            // bypass the condenser unchanged so fresh coolant can reach it.
            from.ConsumeAndGetDisease(id.CreateTag(),kg,out float actual,out var germs,out _);
            if(!(actual>0))return CoolingStop.Invalid;
            // For a tiny last fraction of a phase, heat only the needed part
            // and mix it with the bypass. Do not throttle the circulating mass
            // just to make the temperature rise representable as a float.
            float end=temp;
            if(demand>0){
                double heated=Math.Min(actual,demand/(.001d*e.specificHeatCapacity));
                double capacity=heated*e.specificHeatCapacity;
                double available=Math.Max(0,(limit-.001d-temp)*capacity);
                float heatedK=(float)(temp+Math.Min(demand,available)/capacity);
                absorbed=ChemMath.Heat(heated,e.specificHeatCapacity,temp,heatedK);
                limited=available<demand;
                end=heated==actual?heatedK:(float)(temp+(heatedK-temp)*heated/actual);
            }
            to.AddLiquid(id,actual,end,germs.idx,germs.count,false,false);
            return demand>0 && !(absorbed>0)?CoolingStop.TooHot:CoolingStop.None;
        }

        // Saved jobs keep their vapor and finish in the pre-streaming controller.
        bool RunStill(float dt)
        {
            var b=Batch;long ticket=b.Sequence;
            if(b.Stage==Phase.Empty){waitMaterials=true;return false;}
            // Finish a floating-point sliver in the same step, otherwise a
            // sub-microsecond final tick may be too small to warm a packet.
            double step=b.Remaining<=dt+1e-6 ? b.Remaining : dt;
            bool heating=Heating && !b.Due;
            if(heating){
                double remaining=b.Remaining+(b.Stage==Phase.Heat?WetChemSettings.DistillSeconds:0);
                if(!Exchange(ref step,exchangeRemaining/remaining,dt,out var absorbed))return false;
                exchangeRemaining-=absorbed;
            }
            bool due=b.Tick(step,true);
            if(b.Stage==Phase.Process && !Separate((int)Math.Floor(b.Progress*95d))){
                waitMaterials=true;return heating;
            }
            if(!due)return heating;
            switch(b.Stage){
                case Phase.Fill:b.Move(ticket,Phase.Fill,Phase.Heat,WetChemSettings.HeatSeconds);break;
                case Phase.Heat:b.Move(ticket,Phase.Heat,Phase.Process,WetChemSettings.DistillSeconds);break;
                case Phase.Process:b.Move(ticket,Phase.Process,Phase.Finish,25d/24);break;
                case Phase.Finish:
                    if(!Condense() || ports.Stored(Water)!=95 || ports.Stored(Feed)!=5){
                        waitMaterials=true;break;
                    }
                    waitMaterials=!ChemInventory.Produce(b,ticket,Phase.Finish,
                        new[]{new ChemLot(ports.Tank(Feed),WetIds.FeedHash,5)},
                        new[]{new ChemLot(ports.Tank(Concentrate),WetIds.RichHash,5,OutK)});
                    break;
                case Phase.Ready:b.Move(ticket,Phase.Ready,Phase.Drain,0);break;
                case Phase.Drain:
                    ports.Bottle(Water);ports.Bottle(Concentrate);
                    if(ports.Stored(Water)==0 && ports.Stored(Concentrate)==0)
                        b.Move(ticket,Phase.Drain,Phase.Empty,0,()=>true);
                    break;
            }
            return heating;
        }
        // One saved step of vapor transit. Quantity comes from actual inventories,
        // not a timer replay. Integer kg steps leave exactly five kg in the kettle.
        bool Separate(int total)
        {
            if(!Condense())return false;
            float amount=total-ports.Stored(Water);
            if(amount==0)return true;
            if(amount<0 || ports.Stored(Feed)-amount<5)return false;
            return Transfer(ports.Tank(Feed),WetIds.FeedHash,vapor,SimHashes.Steam,amount,
                ElementLoader.FindElementByHash(SimHashes.Water).highTemp);
        }
        bool Condense()
        {
            float qty=vapor.ExactMassStored();
            return qty==0 || Transfer(vapor,SimHashes.Steam,ports.Tank(Water),SimHashes.Water,qty,OutK);
        }
        static bool Transfer(Storage input,SimHashes from,Storage output,SimHashes to,float kg,float k)
        {
            if(input.GetMassAvailable(from)<kg || output.ExactMassStored()+kg>output.capacityKg ||
                ElementLoader.FindElementByHash(to)==null)return false;
            input.ConsumeAndGetDisease(from.CreateTag(),kg,out var actual,out var germs,out _);
            if(actual>0)output.AddElement(to,actual,k,germs.idx,germs.count,false,false);
            return actual==kg;
        }
    }
}
