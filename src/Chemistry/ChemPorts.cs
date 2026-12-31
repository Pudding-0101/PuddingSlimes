using System;
using UnityEngine;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // Outlet purpose is independent of its colour and the current recipe.
    internal enum LiquidOutlet
    {
        None, Extract, Raffinate, Nutrient, Concentrate, Condensate, CoolantReturn, Mixture, SettledWaste
    }

    [Serializable]
    public sealed class ChemLine
    {
        // Stable per-building slot 0..30. Prefab data, not a saved inventory.
        public int slot,x,y;
        public bool input,pipeOnly;
        public SimHashes element;
        public Storage tank;
        public ManualDeliveryKG fetch;
        public float kgPerSecond;
        // A continuous inlet has no minimum batch size. Rebuild this choice from
        // the completed prefab, independently of the serialized pipe/bottle route.
        [NonSerialized] internal bool continuousFeed;
        internal ChemLine WithContinuousFeed()
        {
            if(!input || pipeOnly || fetch==null)throw new InvalidOperationException("Expected a bottle-capable inlet");
            continuousFeed=true;
            return this;
        }
        [NonSerialized] internal LiquidOutlet outlet;
        [NonSerialized] internal int outletNumber;
        internal ChemLine WithOutlet(LiquidOutlet role)
        {
            if(input)throw new InvalidOperationException("Cannot tint a liquid input as an outlet");
            outlet=role;
            return this;
        }
        [NonSerialized] internal FlowUtilityNetwork.NetworkItem endpoint;
        [NonSerialized] internal int cell;
        [NonSerialized] internal bool open;
        // A full outlet is normal for the second after a successful dispense.
        // This is a result of the last network update, never a saved reservation.
        [NonSerialized] internal bool dispensed;
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class ChemPorts : KMonoBehaviour
    {
        // The engine can omit arrays of nested managed objects when cloning a
        // building. Only the completed prefab owns the original declarations.
        // The instance must never edit its prefab's runtime gates or endpoints.
        [NonSerialized] private ChemLine[] lines=new ChemLine[0];
        [NonSerialized] private ChemPorts source;
        [Serialize] private int pipes;
        private ConduitFlow flow;
        private bool changing,closed;

        // Only spawned instances own live lines. Never offer controls on blueprints or prefabs.
        internal bool CanConfigure=>flow!=null && !closed && lines!=null && lines.Length>0;
        internal System.Collections.Generic.IReadOnlyList<ChemLine> ControlLines=>lines;

        // ManualDeliveryKG requests capacity minus stock once stock is BELOW
        // refillMass. Keep the full target, but avoid a new job after each sip/tick.
        internal static void SetDeliveryLimits(ManualDeliveryKG request,float kg,bool continuous)
        {
            request.capacity=kg;
            request.refillMass=continuous?kg*.5f:kg;
            // OnFetchComplete must not immediately chain tiny jobs or bypass a pause.
            request.FillToCapacity=false;
        }

        // Configure in DoPostConfigureComplete. All ports use explicit offsets. Native main ports are
        // not mixed with them because BuildingLoader auto-installs a consumer.
        public void Bind(params ChemLine[] config)
        {
            if(config==null || config.Length==0 || lines.Length>0 || flow!=null)
                throw new InvalidOperationException("Configure chemical ports once");
            for(int i=0;i<config.Length;i++){
                var l=config[i];
                if(l==null || l.slot<0 || l.slot>30 || l.tank==null ||
                   !ChemMath.Valid(l.kgPerSecond) || l.kgPerSecond<=0 ||
                   l.tank.gameObject!=gameObject || (!l.pipeOnly && l.input && l.fetch==null)
                   || (l.fetch!=null && (!l.input || l.pipeOnly || l.fetch.gameObject!=gameObject))
                   || (l.element==SimHashes.Vacuum && !l.pipeOnly))
                    throw new ArgumentException("Invalid chemical port "+i);
                for(int j=0;j<i;j++){
                    var p=config[j];
                    if(p.slot==l.slot || p.tank==l.tank || (l.x==p.x && l.y==p.y) ||
                       (l.fetch!=null && l.fetch==p.fetch))
                        throw new ArgumentException("Duplicate chemical port or inventory");
                }
            }
            lines=config;
            source=this;
            gameObject.AddOrGet<BuildingCellVisualizer>();
            int number=0;
            foreach(var l in lines){
                // Use declaration order. Inputs (including coolant) and the
                // saved routing bit positions do not affect outlet numbering.
                l.outletNumber=l.input?0:++number;
                if(l.fetch!=null){
                    l.fetch.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
                    l.fetch.SetStorage(l.tank);
                    l.fetch.RequestedItemTag=l.element.CreateTag();
                    SetDeliveryLimits(l.fetch,l.tank.capacityKg,l.continuousFeed);
                    l.fetch.MinimumMass=0.001f;
                    l.fetch.Pause(true,"Chemical port initialization");
                }

                var info=new ConduitPortInfo(ConduitType.Liquid,new CellOffset(l.x,l.y));
                if(l.input)gameObject.AddComponent<ConduitSecondaryInput>().portInfo=info;
                else gameObject.AddComponent<ConduitSecondaryOutput>().portInfo=info;
            }
        }
        // DefinePorts uses the completed prefab's unrotated offsets for all
        // three construction stages. Do not require a spawned network here.
        internal ChemLine OutputAt(CellOffset offset)
        {
            if(lines!=null)
                foreach(var line in lines)
                    if(line!=null && !line.input && line.x==offset.x && line.y==offset.y)
                        return line;
            return null;
        }
        internal LiquidOutlet OutletAt(CellOffset offset)=>OutputAt(offset)?.outlet??LiquidOutlet.None;

        // Called only for the building under the cursor. Use the exact pipe
        // endpoint of a live instance, or rotate prefab offsets for a blueprint.
        internal ChemLine OutputAtCell(Building building,int cell)
        {
            if(closed || lines==null || !Grid.IsValidCell(cell))return null;
            foreach(var line in lines){
                if(line==null || line.input || line.outlet==LiquidOutlet.None)continue;
                int at=flow!=null?line.cell:Grid.OffsetCell(building.NaturalBuildingCell(),
                    building.GetRotatedOffset(new CellOffset(line.x,line.y)));
                if(at==cell)return line;
            }
            return null;
        }
        // Storage and delivery components are cloned by the game, in prefab
        // component order. Use the exact ordinal, including any pre-existing
        // stores, and leave the contents and the saved pipe mask untouched.
        internal T Local<T>(T original) where T:KMonoBehaviour
        {
            if(original==null)return null;
            if(original.gameObject==gameObject)return original;
            int index=Array.IndexOf(original.GetComponents<T>(),original);
            var own=GetComponents<T>();
            return index>=0 && index<own.Length && own[index].gameObject==gameObject?own[index]:null;
        }
        internal T Template<T>() where T:KMonoBehaviour => source.GetComponent<T>();
        internal bool InvalidLayout(string reason)
        {
            Debug.LogWarning("[PuddingSlimes] Chemical equipment disabled: "+reason);
            return false;
        }
        // May be called by the factory controller before this component spawns.
        // Repeated calls must not reset a selected recipe, a valve or a route.
        internal bool Resolve()
        {
            if(source!=null && lines!=null && lines.Length>0 && lines[0]?.tank!=null &&
               lines[0].tank.gameObject==gameObject)return true;
            var prefab=GetComponent<Building>()?.Def?.BuildingComplete;
            var prototype=prefab==null?null:prefab.GetComponent<ChemPorts>();
            if(prototype==null || prototype==this || prototype.lines==null || prototype.lines.Length==0)
                return InvalidLayout("missing completed port template");
            var mapped=new ChemLine[prototype.lines.Length];
            for(int i=0;i<mapped.Length;i++){
                var spec=prototype.lines[i];
                var tank=Local(spec.tank);
                var fetch=Local(spec.fetch);
                if(tank==null || (spec.fetch!=null && fetch==null))
                    return InvalidLayout("missing local storage or delivery for port "+spec.slot);
                mapped[i]=new ChemLine{
                    slot=spec.slot,x=spec.x,y=spec.y,input=spec.input,pipeOnly=spec.pipeOnly,
                    element=spec.element,kgPerSecond=spec.kgPerSecond,tank=tank,fetch=fetch,
                    outlet=spec.outlet,outletNumber=spec.outletNumber,continuousFeed=spec.continuousFeed
                };
            }
            foreach(var line in mapped){
                if(line.fetch==null)continue;
                if(line.fetch.DebugStorage!=line.tank)line.fetch.SetStorage(line.tank);
                if(line.continuousFeed)SetDeliveryLimits(line.fetch,line.tank.capacityKg,true);
            }
            source=prototype;
            lines=mapped;
            return true;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(!Resolve())return;
            var building=GetComponent<Building>();
            if(building.Def.InputConduitType==ConduitType.Liquid || building.Def.OutputConduitType==ConduitType.Liquid)
                throw new InvalidOperationException("ChemPorts requires explicit secondary liquid ports only");
            foreach(var l in lines){
                var offset=building.GetRotatedOffset(new CellOffset(l.x,l.y));
                l.cell=Grid.OffsetCell(building.NaturalBuildingCell(),offset);
                if(!Grid.IsValidCell(l.cell))throw new InvalidOperationException("Invalid liquid cell");
            }
            foreach(var l in lines){
                l.endpoint=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,
                        l.input?Endpoint.Sink:Endpoint.Source,l.cell,gameObject);
                Game.Instance.liquidConduitSystem.AddToNetworks(l.cell,l.endpoint,true);
            }
            flow=Game.Instance.liquidConduitFlow;
            foreach(var l in lines)Refresh(l);
            flow.AddConduitUpdater(Receive);
            flow.AddConduitUpdater(Send,ConduitFlowPriority.Dispense);
        }
        protected override void OnCleanUp()
        {
            closed=true;
            if(flow!=null){
                flow.RemoveConduitUpdater(Receive);
                flow.RemoveConduitUpdater(Send);
                flow=null;
            }
            foreach(var l in lines??Array.Empty<ChemLine>())if(l?.endpoint!=null){
                if(Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(l.cell,l.endpoint,true);
                l.endpoint=null;
            }
            base.OnCleanUp();
        }

        ChemLine Line(int slot)
        {
            foreach(var l in lines)if(l.slot==slot)return l;
            throw new ArgumentOutOfRangeException(nameof(slot));
        }
        bool ByPipe(ChemLine l)=>l.pipeOnly || (pipes&(1<<l.slot))!=0;
        public Route Mode(int slot)=>ByPipe(Line(slot))?Route.Pipe:Route.Bottle;
        void Refresh(ChemLine l)
        {
            if(l.fetch==null)return;
            bool pause=closed || !l.open || ByPipe(l);
            l.fetch.Pause(pause,"Chemical routing");
            if(!pause && flow!=null)l.fetch.UpdateDeliveryState();
        }
        public bool Select(int slot,Route route)
        {
            var l=Line(slot);
            if(closed || changing || (route!=Route.Bottle && route!=Route.Pipe) ||
                (l.pipeOnly && route==Route.Bottle))return false;
            if(route==Route.Pipe)pipes|=1<<slot;else pipes&=~(1<<slot);
            Refresh(l);
            return true;
        }
        // Gates default closed. The owner derives them from the current stage
        // on spawn, after a transition and on any power/cooling interruptions.
        public void Gate(int slot,bool open)
        {
            var l=Line(slot);
            if(closed || l.open==open)return;
            l.open=open;
            if(!open)l.dispensed=false;
            Refresh(l);
        }
        public bool CloseForRemoval()
        {
            if(changing)return false;
            closed=true;
            foreach(var l in lines){l.open=false;Refresh(l);}
            return true;
        }
        public Storage Tank(int slot)=>Line(slot).tank;
        internal ManualDeliveryKG Delivery(int slot)=>Line(slot).fetch;
        internal bool Dispensed(int slot)=>Line(slot).dispensed;
        internal SimHashes Material(int slot)=>Line(slot).element;
        public float Stored(int slot)=>Tank(slot).ExactMassStored();
        public int Cell(int slot)=>Line(slot).cell;

        // Limit each product's share, even while draining a backlog. Never cap coolant here.
        internal void LimitProduct(int slot,float kgPerSecond)
        {
            var line=Line(slot);
            if(line.input || line.pipeOnly || !(kgPerSecond>0))throw new ArgumentException("Expected a product outlet");
            line.kgPerSecond=kgPerSecond;
        }

        internal void SetMaterial(int slot,SimHashes id,float kg)
        {
            var l=Line(slot);
            Gate(slot,false);
            l.element=id;l.tank.capacityKg=kg;
            if(l.fetch==null)return;
            l.fetch.Pause(true,"Changing recipe");
            l.fetch.RequestedItemTag=id.CreateTag();
            SetDeliveryLimits(l.fetch,kg,l.continuousFeed);
        }

        // Explicitly requested by the discharge phase, after a switch to bottle.
        // The source is a dedicated product store, never a recipe's nominal mass.
        public float Bottle(int slot)
        {
            var l=Line(slot);
            if(changing || closed || l.input || !l.open || ByPipe(l))return 0;
            return DropBottles(l.tank,l.element);
        }

        // Byproducts have no route switch and never register a network endpoint.
        internal float DropBottles(Storage s,SimHashes material)
        {
            if(changing || closed || s==null || s.gameObject!=gameObject)return 0;
            float before=s.ExactMassStored();
            if(before<=0)return 0;
            foreach(var item in s.items){
                if(item==null)continue;
                var e=item.GetComponent<PrimaryElement>();
                if(e==null || e.ElementID!=material)return 0;
            }
            changing=true;
            try {
                s.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
                s.Trigger((int)GameHashes.OnStorageChange,null);
                return before-s.ExactMassStored();
            } finally {changing=false;}
        }

        void Receive(float dt)=>Pump(dt,true);
        void Send(float dt)=>Pump(dt,false);
        void Pump(float dt,bool input)
        {
            if(closed || changing || !ChemMath.Valid(dt) || dt==0)return;
            changing=true;
            try {
                foreach(var l in lines){
                    if(!l.open || l.input!=input || !ByPipe(l))continue;
                    if(input)Read(l,l.kgPerSecond*dt);
                    else Write(l,l.kgPerSecond*dt);
                }
            } finally {changing=false;}
        }
        void Read(ChemLine l,float limit)
        {
            var s=l.tank;
            var packet=flow.GetContents(l.cell);
            if(packet.mass<=0 || (l.element!=SimHashes.Vacuum && l.element!=packet.element))return;
            // Even a wildcard coolant buffer may contain just one species at a time.
            foreach(var o in s.items){
                if(o==null)continue;
                var e=o.GetComponent<PrimaryElement>();
                if(e==null || (e.Mass>0 && e.ElementID!=packet.element))return;
            }
            float take=ChemMath.Intake(Math.Min(packet.mass,limit),s.capacityKg,s.ExactMassStored());
            if(take<=0 || packet.mass-take==packet.mass)return;
            var removed=flow.RemoveElement(l.cell,take);
            if(removed.mass>0)s.AddLiquid(removed.element,removed.mass,removed.temperature,
                removed.diseaseIdx,removed.diseaseCount,false,false);
        }
        void Write(ChemLine l,float limit)
        {
            l.dispensed=false;
            var s=l.tank;
            for(int i=0;i<s.items.Count;i++){
                var o=s.items[i];
                if(o==null)continue;
                var e=o.GetComponent<PrimaryElement>();
                if(e==null || e.Mass<=0 || !e.Element.IsLiquid ||
                   (l.element!=SimHashes.Vacuum && l.element!=e.ElementID))continue;
                float mass=e.Mass, offer=Math.Min(mass,limit);
                if(offer<=0 || mass-offer==mass)return;
                int germs=ChemMath.Germs(e.DiseaseCount,offer,mass);
                float accepted=flow.AddElement(l.cell,e.ElementID,offer,e.Temperature,e.DiseaseIdx,germs);
                if(accepted<=0)return;
                l.dispensed=true;
                int sent=ChemMath.Germs(germs,accepted,offer);
                if(accepted>=mass){
                    s.Remove(o,do_disease_transfer:false);
                    Util.KDestroyGameObject(o);
                }else{
                    e.ModifyDiseaseCount(-sent,"ChemPorts.Send");
                    e.Mass=mass-accepted;
                    s.Trigger((int)GameHashes.OnStorageChange,o);
                }
                return;
            }
        }
    }
}
