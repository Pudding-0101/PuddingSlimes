using HarmonyLib;
using System.Runtime.CompilerServices;
using Pudding.Slimes.Chemistry;
using JobScore=Chore.Precondition.Context;
using UnityEngine;
using System.Collections.Generic;
namespace Pudding.Slimes
{
    public sealed partial class BionicLeash
    {
        private static readonly HashSet<Component> claimed=new HashSet<Component>();
        private static readonly System.Reflection.FieldInfo construction=AccessTools.Field(typeof(Constructable),"buildChore"),
            harvestTask=AccessTools.Field(typeof(Harvestable),"chore"),
            uprootTask=AccessTools.Field(typeof(Uprootable),"chore"),
            machineTask=AccessTools.Field(typeof(ComplexFabricator),"chore"),
            sowing=AccessTools.Field(typeof(SingleEntityReceptacle),"fetchChore");
        private static readonly System.Reflection.MethodInfo deposit=AccessTools.Method(typeof(SingleEntityReceptacle),"OnDepositObject"),
            finish=AccessTools.Method(typeof(Constructable),"OnCompleteWork");
        private int kind=-1,stand,goal;
        private Component job;
        private Chore uprootOrder,serviceOrder;
        static readonly System.Reflection.MethodInfo dismantle=AccessTools.Method(typeof(Deconstructable),"OnCompleteWork"),
            flipSuccess=AccessTools.Method(typeof(StandardChoreBase),"Succeed");
        // Compost.inert publishes its flip chore here. Never create an order or start conversion ourselves.
        static Chore ServiceOrder(Workable site){
            if(site is Deconstructable d)
                return d.allowDeconstruction && d.IsMarkedForDeconstruction() &&
                    d.chore?.choreType==Db.Get().ChoreTypes.Deconstruct ? d.chore:null;
            if(!(site is CompostWorkable) || site.gameObject.HasTag(GameTags.Entombed) ||
                !site.TryGetComponent<Operational>(out var op) || !op.IsOperational ||
                (site.TryGetComponent<Deconstructable>(out var marked) && marked.IsMarkedForDeconstruction()))return null;
            var flip=site.GetComponent<ManuallySetRemoteWorkTargetComponent>()?.RemoteDockChore;
            return flip is StandardChoreBase && flip.choreType==Db.Get().ChoreTypes.FlipCompost?flip:null;
        }
        bool ServiceReady(Workable site,int at){
            if(!CanStaff(site) || !site.gameObject.activeInHierarchy || !AtOffset(site,at))return false;
            int cell=Grid.PosToCell(site.gameObject);
            if(!Grid.IsValidCell(cell) || Grid.WorldIdx[cell]!=world || !Inside(cell))return false;
            bool flip=site is CompostWorkable;
            if((flip?tier<3:tier<2) || Priority(flip?4:2)==0)return false;
            var order=ServiceOrder(site);
            return OpenFarmChore(order) && !order.isComplete && (job!=site || serviceOrder==null || serviceOrder==order);
        }
        bool PlanRemoval(GameObject obj,int at,int tile){
            if(!obj.TryGetComponent<Deconstructable>(out var d) || d.chore==null)return false;
            if(!claimed.Contains(d) && ServiceReady(d,at))Select(2,d,at,tile);
            return true;
        }
        private BionicKitchen kitchen;
        private Pickupable seed;
        private int deliveryStand;
        internal bool CarryingSeed {get;private set;}
        private readonly List<Pickupable> seeds=new List<Pickupable>();
        private readonly List<int> seedStands=new List<int>();
        private readonly HashSet<int> scannedSourceCells=new HashSet<int>();
        private bool sourcesIndexed;
        private bool carryingFertilizer;
        private FetchOrder2 farmOrder;
        private Storage farmDestination;
        internal bool CarryingFarmSupply=>CarryingSeed || carryingFertilizer;
        private readonly List<Pickupable> materials=new List<Pickupable>();
        private readonly List<int> materialStands=new List<int>();
        private Operational running;
        private ComplexRecipe order;
        private float progress;
        private static readonly string[] actions={"pickup","dig_loop","build_loop","plant_loop","operate_loop"};
        // Native work and fetch chores stay on the game's provider. A reusable
        // precondition prevents a second worker from starting an already claimed job.
        sealed class Gate { internal volatile bool held; internal Component owner; }
        readonly List<Gate> gates=new List<Gate>();
        Pickupable reservedStack;
        Bottler bottleSource;
        Storage binSource;
        readonly List<Storage> nearbyBins=new List<Storage>();
        int ticket,ownerId,lastCell;
        float reservedKg,stalled;
        static bool FreeForWorker(ref Chore.Precondition.Context context,object data)=>!((Gate)data).held;
        bool HoldChore(Chore task,Component owner=null){
            if(task==null || !task.IsValid() || task.driver!=null ||
                (task is FetchChore fetch && fetch.fetcher!=null))return false;
            Gate gate=null;
            foreach(var pre in task.GetPreconditions())if(pre.data is Gate existing){gate=existing;break;}
            if(gate==null){
                gate=new Gate();
                task.AddPrecondition(new Chore.Precondition{
                    id="PuddingBionicReserved",description=SlimeText.Pick("仿生史莱姆已接单","Taken by a Bionic Slime"),
                    sortOrder=-100,canExecuteOnAnyThread=true,fn=FreeForWorker
                },gate);
            }
            if(gate.held)return gate.owner==(owner??job) && gates.Contains(gate);
            gate.owner=owner??job;gate.held=true;gates.Add(gate);return true;
        }
        bool HoldRequest(FetchOrder2 req,Component owner=null){
            if(req.InProgress || req.Chores.Count==0)return false;
            foreach(var task in req.Chores)if(!HoldChore(task,owner))return false;
            return true;
        }
        bool LockTarget(){
            if(job is Deconstructable || job is CompostWorkable){
                var order=ServiceOrder((Workable)job);
                if(order==null || (serviceOrder!=null && serviceOrder!=order) || !HoldChore(order))return false;
                serviceOrder=order;
                return true;
            }
            if(royalTask!=null)return RoyalReady(job as Workable,royalTask) && HoldChore(royalTask);
            if(kitchen!=null)return kitchen.Ready() && HoldChore(kitchen.Task);
            if(supplyOrder!=null)return HoldRequest(supplyOrder);
            if(job is ManualDeliveryKG req){
                var list=req.DebugFetchList;
                return farmOrder!=null && list!=null && !list.InProgress && !list.IsComplete &&
                    list.Destination==farmDestination && list.FetchOrders.Contains(farmOrder) && HoldRequest(farmOrder);
            }
            if(job is Uprootable root){
                // Cancellation followed by a new order must restart the timer.
                var task=UprootOrder(root);
                if(task==null || (uprootOrder!=null && task!=uprootOrder) || !HoldChore(task))return false;
                uprootOrder=task;
                return HarvestAvailable(root,true);
            }
            return kind==0 || HoldChore(NativeTask(job));
        }
        static Chore NativeTask(Component target,FetchOrder2 request=null){
            if(request!=null)return request.Chores.Count==0?null:request.Chores[0];
            if(target is ManualDeliveryKG supply){
                var list=supply.DebugFetchList;
                if(list!=null)foreach(var order in list.FetchOrders)
                    if(order.Chores.Count>0)return order.Chores[0];
                return null;
            }
            if(target is TinkerStation)return stationJob.GetValue(target) as Chore;
            if(target is Tinkerable)return cropJob.GetValue(target) as Chore;
            if(target is Diggable rock)return rock.chore;
            if(target is Harvestable)return harvestTask.GetValue(target) as Chore;
            if(target is Uprootable)return uprootTask.GetValue(target) as Chore;
            if(target is ComplexFabricator)return machineTask.GetValue(target) as Chore;
            if(target is Deconstructable || target is CompostWorkable)return ServiceOrder((Workable)target);
            if(target is Constructable)return construction.GetValue(target) as Chore;
            if(target is PlantablePlot)return sowing.GetValue(target) as Chore;
            if(target is Workable work)return BionicKitchen.Find(work.gameObject)?.Task;
            return null;
        }
        bool ReserveJob(){
            if(!LockTarget())return false;
            lastCell=Grid.PosToCell(gameObject);stalled=0;
            var source=job is Pickupable stack?stack:seed;
            if(source==null)return true;
            if(source.ReservedAmount>0 || source.wasAbsorbed)return false;
            float kg=job is Pickupable ? cargo.SweepMass(source,stand) : source.FetchTotalAmount;
            if(job is PlantablePlot){
                ReservePlots(stand,cargo.SeedLimit(source));
                kg=(1+batchPlots.Count)*source.PrimaryElement.MassPerUnit;
            }else if(supplyOrder!=null)kg=cargo.AmountFor(source,Missing(job,supplyOrder,supplyTag));
            else if(job is Tinkerable crop)kg=ToolMass(crop);
            else if(job is ManualDeliveryKG req)kg=cargo.AmountFor(source,FarmNeed(req,goal));
            if(kg>0 && (supplyOrder!=null || job is ManualDeliveryKG || job is Tinkerable))
                kg=ReserveRun(source,kg);
            if(kg<=0 || kg>source.FetchTotalAmount+.0001f)return false;
            if(source.targetWorkable is LiquidPumpingStation well){
                if(supplyOrder==null || !PumpReady(well,source,stand) || !claimed.Add(well))return false;
                pump=well;
            }else if(supplyOrder!=null && source.targetWorkable is Bottler bottle){
                if(!BottleReady(bottle,source,stand) || !claimed.Add(bottle))return false;
                bottleSource=bottle;
            }else if(source.storage!=null && source.storage!=Home?.GetComponent<Storage>()){
                if(!BinReady(source.storage,source,stand))return false;
                binSource=source.storage;
            }
            ownerId=GetComponent<KPrefabID>().InstanceID;
            reservedStack=source;reservedKg=kg;
            ticket=source.Reserve("Bionic slime",ownerId,kg);
            return HasTicket(source);
        }
        bool HasTicket(Pickupable p)=>p!=null && p==reservedStack && p.FindReservedAmount(ownerId)+.0001f>=reservedKg;
        internal bool TakenByOther(Pickupable p)=>p==reservedStack?!HasTicket(p):p.ReservedAmount>0;
        void ReleaseStack(){
            StopPump();
            var p=reservedStack;
            reservedStack=null;binSource=null;
            if(!ReferenceEquals(bottleSource,null))claimed.Remove(bottleSource);
            bottleSource=null;
            if(p!=null)p.Unreserve("Bionic slime",ticket);
        }
        void ReleaseReservations(){
            ReleaseStack();
            foreach(var gate in gates){gate.held=false;gate.owner=null;}
            gates.Clear();
        }
        void CheckProgress(float dt){
            if(kind<0)return;
            int cell=Grid.PosToCell(gameObject);
            if(working || lastCell!=cell){lastCell=cell;stalled=0;return;}
            stalled+=dt;
            // The logical cell changes only at landing. Credit this step, never previous retries.
            if(stalled-(motion?.HatchTravel ?? 0f)>=12f)ReleaseJob();
        }


        // Diggable reads cell damage. Construction reads the site's remaining work.
        // Let Workable own those bars, including handoff to a Duplicant.
        private Workable nativeMeter;
        private ProgressBar taskMeter;
        private float taskFraction;
        void ShowNativeMeter(Workable site){
            if(nativeMeter==site)return;
            nativeMeter=site;
            site.ShowProgressBar(true);
        }
        float TaskFraction()=>taskFraction;
        void ShowTaskMeter(Component target,float fraction){
            taskFraction=Mathf.Min(1f,Mathf.Max(0f,fraction));
            if(taskMeter!=null)return;
            taskMeter=ProgressBar.CreateProgressBar(target.gameObject,TaskFraction);
            taskMeter.SetVisibility(true);
        }
        bool AdvanceTask(Component target,float delta,float duration){
            progress+=delta;
            if(progress>=duration)return true;
            ShowTaskMeter(target,progress/duration);
            return false;
        }
        void ClearTaskMeter(){
            if(nativeMeter!=null && nativeMeter.GetWorker()==null && !nativeMeter.alwaysShowProgressBar)
                nativeMeter.ShowProgressBar(false);
            nativeMeter=null;
            if(taskMeter!=null){
                taskMeter.SetVisibility(false);
                taskMeter.gameObject.DeleteObject();
                taskMeter=null;
            }
        }
        void ReleaseJob(){
            StopRoyal();
            uprootOrder=serviceOrder=null;
            if(kitchen!=null){
                if(working)kitchen.Stop();
                kitchen=null;
            }
            ClearTaskMeter();
            ReleaseReservations();
            if(working && motion!=null && !motion.Moving)motion.StopAction(battery!=null && battery.CanAnimate);
            if(running!=null && job is TinkerStation station && station!=null && station.GetWorker()==null)running.SetActive(false);
            if(working && supplyList==null && job is ComplexFabricator f)StopMachine(f,false);
            if(!ReferenceEquals(job,null))claimed.Remove(job);
            if(!ReferenceEquals(seed,null))claimed.Remove(seed);
            foreach(var pending in batchPlots)claimed.Remove(pending.plot);
            batchPlots.Clear();
            foreach(var stop in remainingDrops)claimed.Remove(stop.target);
            remainingDrops.Clear();
            supplyList=null;supplyOrder=null;carryingInput=false;
            carryingFertilizer=false;farmOrder=null;farmDestination=null;
            CarryingSeed=false;
            order=null;running=null;seed=null;job=null;kind=-1;working=false;progress=0;ResetPath();
        }
        bool Reach(int at,int target){
            int x=at%width,y=at/width,u=target%width,v=target/width;
            return Mathf.Abs(x-u)+Mathf.Abs(y-v)<=2 && Grid.FastTestLineOfSightSolid(x,y,u,v);
        }
        bool AtOffset(Workable w,int at){
            if(w==null || w.GetWorker()!=null)return false;
            var offsets=w.GetOffsets();
            int root=Grid.PosToCell(w.gameObject);
            if(offsets==null || offsets.Count==0)return at==root;
            for(int i=0;i<offsets.Count;i++)
                if(root+offsets[i].x+offsets[i].y*width==at)return true;
            return false;
        }
        bool Dig(Diggable d,int at,int target){
            return d!=null && d.chore!=null && d.chore.IsValid() && d.chore.driver==null && d.GetWorker()==null && d.WillDigTile()
                && Grid.Solid[target] && !Grid.Foundation[target] && Grid.Element[target].hardness<=BionicRules.DigHardness(tier)
                && AtOffset(d,at);
        }
        static bool CanStaff(Workable work,string perk=null)=>work!=null && !work.requireMinionToWork &&
            (string.IsNullOrEmpty(work.requiredSkillPerk) || work.requiredSkillPerk==perk);
        bool Build(Constructable b,int at)=>CanStaff(b) && construction.GetValue(b) is Chore task && task.IsValid() && task.driver==null && AtOffset(b,at);
        static int StationSkill(ComplexFabricator f)=>f.Workable!=null &&
            f.Workable.AttributeConverter==Db.Get().AttributeConverters.CookingSpeed?BionicRules.Cooking:4;
        bool Operate(ComplexFabricator f,int at,int stat){
            if(f==null || f.CurrentWorkingOrder==null || StationSkill(f)!=stat ||
                !(stat==BionicRules.Cooking?CanCook(f):SupportedMachine(f,Skill(4)) || RoyalMachine(f)) || !f.WaitingForWorker ||
                !(machineTask.GetValue(f) is Chore task) || !task.IsValid() || task.driver!=null)return false;
            return AtOffset(f.Workable,at);
        }
        // Construction has a total-quantity list. A fabricator instead issues
        // one list per shortfall, sometimes covering two queued batches.
        private static readonly System.Reflection.FieldInfo siteFetch=AccessTools.Field(typeof(Constructable),"fetchList");
        private FetchList2 supplyList;
        private FetchOrder2 supplyOrder;
        private Tag supplyTag;
        private bool carryingInput;
        internal bool CarryingSupply=>CarryingFarmSupply || carryingInput;
        // Whitelist by prefab ID, independent of DLC installation. Recheck the
        // live workstation too: a changed skill or work attribute must not be bypassed.
        const string RadboltGenerator="ManualHighEnergyParticleSpawner";
        bool CanCook(ComplexFabricator f){
            if(tier<2 || !f.duplicantOperated || f.HasWorker || f.Workable==null)return false;
            Tag id=f.gameObject.PrefabID();
            string perk=null;
            if(id=="CookingStation" || id=="PuddingFermentationKeg")perk=Db.Get().SkillPerks.CanElectricGrill.Id;
            else if(id=="GourmetCookingStation")perk=Db.Get().SkillPerks.CanGasRange.Id;
            else if(id=="Deepfryer")perk=Db.Get().SkillPerks.CanDeepFry.Id;
            else if(id=="SushiBar")perk=Db.Get().SkillPerks.CanSushiBar.Id;
            else if(!(id=="MicrobeMusher" || id=="EggCracker" || id=="PuddingPrepTable" || id=="GammaRayOven"))return false;
            return StationReady(f,perk);
        }
        internal static bool SupportedMachine(ComplexFabricator f,int machinery){
            if(f==null || !f.duplicantOperated || f.Workable==null ||
                f.Workable.AttributeConverter!=Db.Get().AttributeConverters.MachinerySpeed)return false;
            Tag id=f.gameObject.PrefabID();
            string perk=null;
            if(id=="AdvancedCraftingTable"){
                if(machinery<BionicRules.SolderingSkill)return false;
                perk=Db.Get().SkillPerks.CanCraftElectronics.Id;
            }else if(id=="MissileFabricator"){
                if(machinery<BionicRules.BlastshotSkill)return false;
                perk=Db.Get().SkillPerks.CanMakeMissiles.Id;
            }else if(!(id=="RockCrusher" || id=="MetalRefinery" || id=="GlassForge" ||
                id=="SupermaterialRefinery" || id=="DiamondPress" || id=="FabricatedWoodMaker" ||
                id=="SludgePress" || id=="MilkPress" || id=="CraftingTable" ||
                id=="ClothingFabricator" || id=="SuitFabricator" || id==RadboltGenerator))return false;
            return StationReady(f,perk);
        }
        static bool StationReady(ComplexFabricator f,string perk){
            if(!CanStaff(f.Workable,perk))return false;
            var building=f.GetComponent<Building>();
            string required=building==null?null:building.Def?.RequiredSkillPerkID;
            return (string.IsNullOrEmpty(required) || required==perk) &&
                f.gameObject.TryGetComponent<Operational>(out var power) && power.IsOperational;
        }
        // A delivery uses the input storage, not the operator's skill or work position.
        // Automatic machines such as the Kiln have no operator.
        bool SupplyAccess(Storage store,int at){
            if(store==null || !store.gameObject.activeInHierarchy || store.gameObject.HasTag(GameTags.Entombed))return false;
            int cell=Grid.PosToCell(store.gameObject);
            return Inside(cell) && Reach(at,cell) && AtOffset(store,at);
        }
        bool CanSupply(ComplexFabricator f,int at)=>f!=null && SupplyAccess(f.inStorage,at) &&
            (!f.gameObject.TryGetComponent<Operational>(out var op) || op.IsOperational);
        bool SupplyTask(FetchOrder2 line){
            if(!IdleOrder(line))return false;
            if(tier==4 && line.Destination!=null && line.Destination.gameObject.PrefabID()=="PuddingTntDispenser")return true;
            var groups=line.Chores[0].choreType?.groups;
            if(groups!=null)foreach(var group in groups)if(group.Id=="Hauling")return true;
            return false;
        }
        bool ManualInput(ManualDeliveryKG request,FetchList2 list,int at){
            if(request==null || !request.isActiveAndEnabled || request.IsPaused ||
                tier!=4 && request.gameObject.PrefabID()=="PuddingTntDispenser" ||
                list==null || list!=request.DebugFetchList || list.InProgress || list.IsComplete ||
                list.Destination!=request.DebugStorage || list.FetchOrders.Count!=1 ||
                !SupplyAccess(list.Destination,at) || list.Destination.gameObject!=request.gameObject)return false;
            var line=list.FetchOrders[0];
            return line.Tags.Contains(request.RequestedItemTag) && SupplyTask(line);
        }
        readonly Dictionary<GameObject,ManualDeliveryKG[]> supplyRequests=new Dictionary<GameObject,ManualDeliveryKG[]>();
        void PlanManual(GameObject b,int at,int tile){
            if(b==null || Grid.PosToCell(b)!=tile)return;
            if(!supplyRequests.TryGetValue(b,out var requests)){
                // A building may have several supplies using different storage offsets.
                if(b.TryGetComponent<ManualDeliveryKG>(out _) && b.GetComponent<TinkerStation>()==null &&
                    b.GetComponent<PlantablePlot>()==null && b.GetComponent<Constructable>()==null)
                    requests=b.GetComponents<ManualDeliveryKG>();
                supplyRequests.Add(b,requests);
            }
            if(requests==null)return;
            foreach(var request in requests){
                if(!claimed.Contains(request) && ManualInput(request,request.DebugFetchList,at))
                    PlanInputs(0,request,at,tile,request.DebugFetchList);
            }
        }
        // Only a running machine counts, never a reserved order or a supply trip.
        static readonly HashSet<ComplexFabricator> staffed=new HashSet<ComplexFabricator>();
        internal static bool Staffed(ComplexFabricator f)=>staffed.Contains(f) && f.duplicantOperated &&
            !f.HasWorker && f.CurrentWorkingOrder!=null;
        void StartMachine(ComplexFabricator f){
            running=f.GetComponent<Operational>();
            staffed.Add(f);
            running.SetActive(true);
            if(f.gameObject.PrefabID()==RadboltGenerator)
                f.gameObject.Trigger((int)GameHashes.WorkableStartWork,f.Workable);
        }
        void StopMachine(ComplexFabricator f,bool completed){
            if(!staffed.Remove(f) || f==null || f.HasWorker)return;
            if(running!=null)running.SetActive(false);
            if(f.gameObject.PrefabID()==RadboltGenerator)
                f.gameObject.Trigger((int)(completed?GameHashes.WorkableCompleteWork:GameHashes.WorkableStopWork),f.Workable);
        }
        static bool IdleOrder(FetchOrder2 req){
            if(req.InProgress || req.Chores.Count==0 || req.Tags.Count!=1)return false;
            foreach(var ch in req.Chores)
                if(ch==null || !ch.IsValid() || ch.driver!=null || ch.fetcher!=null)return false;
            return true;
        }
        static float Missing(Component target,FetchOrder2 req,Tag tag){
            var dest=req.Destination;
            if(dest==null || !IdleOrder(req))return 0;
            float kg;
            if(target is ComplexFabricator machine){
                // Finish the outstanding order even if a partial delivery crossed the refill threshold.
                // A cached order may predate another delivery or a queue edit.
                float units=0;
                foreach(var recipe in machine.GetRecipes()){
                    int batches=machine.GetRecipePrefetchCount(recipe);
                    if(batches<=0)continue;
                    foreach(var part in recipe.ingredients)
                        if(part.material==tag)units+=PulseStock.FetchAmount(part,machine)*batches;
                }
                kg=Mathf.Min(req.TotalAmount,(units-dest.GetAmountAvailable(tag))*FetchChore.GetMassPerUnit(tag));
            }else if(target is ManualDeliveryKG delivery){
                kg=Mathf.Min(req.TotalAmount,delivery.Capacity-dest.GetMassAvailable(tag));
            }else kg=req.TotalAmount-dest.GetMassAvailable(tag);
            return Mathf.Min(kg,dest.RemainingCapacity());
        }
        // Only the two conduit-fed bottlers expose real filled stock. The
        // pitcher pump's LiquidSource is a proxy for fluid still in the world.
        bool BottleReady(Bottler b,Pickupable p,int at){
            if(tier<2 || b==null || !b.gameObject.activeInHierarchy || !b.gameObject.HasTag(GameTags.Operational) ||
                b.storage==null || !b.storage.allowItemRemoval || b.userMaxCapacity<=0 ||
                b.storage.MassStored()<b.userMaxCapacity || p.storage!=b.storage ||
                p.targetWorkable!=b || !b.storage.items.Contains(p.gameObject) ||
                !InReach(Grid.PosToCell(b.gameObject)) || !AtOffset(b,at))return false;
            Tag id=b.gameObject.PrefabID();
            var el=p.PrimaryElement.Element;
            if(!(id=="LiquidBottler" && el.IsLiquid && p.gameObject.HasTag(GameTags.LiquidSource)) &&
               !(id=="GasBottler" && el.IsGas && p.gameObject.HasTag(GameTags.GasSource)))return false;
            // The native reservation callback blocks the entire outlet, even
            // when two different elements are present in the same storage.
            foreach(var item in b.storage.items){
                var other=item==null?null:item.GetComponent<Pickupable>();
                if(other==null || other.ReservedAmount<=0)continue;
                if(other!=p || !HasTicket(p) || p.ReservedAmount>reservedKg+.0001f)return false;
            }
            return true;
        }
        // The building's pickup cell, not the hidden item's transform, determines reach.
        static bool BinOpen(Storage store){
            if(store==null || !store.allowItemRemoval || !store.gameObject.activeInHierarchy ||
                store.gameObject.HasTag(GameTags.Entombed) || store.GetWorker()!=null)return false;
            var id=store.gameObject.PrefabID();
            bool outbox=id=="SolidConduitOutbox";
            if(!outbox && id!="StorageLocker" && id!="StorageLockerSmart" && id!="StorageTile")return false;
            var access=store.GetComponent<Automatable>();
            return access==null ? !outbox : !access.GetAutomationOnly();
        }
        bool BinReady(Storage store,Pickupable p,int at){
            if(!BinOpen(store) || p.storage!=store || !store.items.Contains(p.gameObject) ||
                p.gameObject.HasTag(GameTags.StoredPrivate) || p.gameObject.HasTag(GameTags.Creatures.ReservedByCreature) ||
                !p.CouldBePickedUpByMinion(GetComponent<KPrefabID>().InstanceID))return false;
            int c=Grid.PosToCell(store.gameObject);
            return InReach(c) && Grid.WorldIdx[c]==world && Reach(at,c) && AtOffset(store,at) &&
                (Grid.Objects[c,(int)ObjectLayer.Building]==store.gameObject ||
                 Grid.Objects[c,(int)ObjectLayer.FoundationTile]==store.gameObject);
        }
        void FindBin(GameObject obj,int cell){
            if(obj==null || Grid.PosToCell(obj)!=cell || !obj.TryGetComponent<Storage>(out var store) || !BinOpen(store))return;
            nearbyBins.Add(store);
        }
        void IndexBin(Storage store){
            int cell=Grid.PosToCell(store.gameObject),best=-1,cost=int.MaxValue;
            var offsets=store.GetOffsets();
            int n=offsets==null?0:offsets.Count;
            for(int i=0;i<Mathf.Max(1,n);i++){
                int at=n==0?cell:cell+offsets[i].x+offsets[i].y*width;
                if(distance.TryGetValue(at,out int steps) && steps<cost && Reach(at,cell)){
                    best=at;cost=steps;
                }
            }
            if(best<0)return;
            foreach(var item in store.items){
                var p=item==null?null:item.GetComponent<Pickupable>();
                if(p!=null && p.storage==store)IndexStack(p,best);
            }
        }
        bool PickupLeft(int at)=>Grid.PosToCell(binSource!=null?binSource.gameObject:seed.gameObject)%width<at%width;
        bool SourceReady(Pickupable p,int at){
            if(TakenByOther(p) || p.gameObject.HasTag(GameTags.MarkedForMove))return false;
            if(!interruptScan && !ReferenceEquals(binSource,null))return p==reservedStack && BinReady(binSource,p,at);
            if(!interruptScan && !ReferenceEquals(bottleSource,null))return p==reservedStack && BottleReady(bottleSource,p,at);
            if(p.targetWorkable is Bottler b)return !claimed.Contains(b) && BottleReady(b,p,at);
            if(p.targetWorkable is LiquidPumpingStation well)return PumpReady(well,p,at);
            if(p.storage!=null){
                if(Home!=null && p.storage==Home.GetComponent<Storage>())
                    return at==anchor && p.storage.allowItemRemoval && p.storage.items.Contains(p.gameObject);
                return BinReady(p.storage,p,at);
            }
            int tile=Grid.PosToCell(p.gameObject);
            return p.gameObject.activeInHierarchy && !p.gameObject.HasTag(GameTags.Stored) &&
                Grid.IsValidCell(tile) && !Grid.Solid[tile] && InReach(tile) && Reach(at,tile);
        }
        static bool MatchesMaterial(FetchOrder2 req,Tag tag,Pickupable p){
            if(req==null || !req.Tags.Contains(tag) || p==null || p.wasAbsorbed || p.PrimaryElement==null || p.PrimaryElement.Mass<=0 ||
                p.gameObject.HasTag(GameTags.Creature) || p.gameObject.HasTag(GameTags.Egg))return false;
            if(req.Criteria==FetchChore.MatchCriteria.MatchID ? p.gameObject.PrefabID()!=tag : !p.gameObject.HasTag(tag))return false;
            if(req.RequiredTag!=Tag.Invalid && !p.gameObject.HasTag(req.RequiredTag))return false;
            if(req.ForbiddenTags!=null)foreach(var bad in req.ForbiddenTags)if(p.gameObject.HasTag(bad))return false;
            return true;
        }
        bool MatchesInput(FetchOrder2 req,Tag tag,Pickupable p,int at){
            return MatchesMaterial(req,tag,p) && (carryingInput?cargo.HoldsSupply(p):SourceReady(p,at));
        }
        void PlanInputs(int type,Component target,int at,int tile,FetchList2 list){
            if(list==null || list.IsComplete || list.Destination==null || list.Destination.gameObject!=target.gameObject)return;
            foreach(var req in list.FetchOrders){
                if(req.Destination!=list.Destination || !(type==0?SupplyTask(req):IdleOrder(req)) || !seenLines.Add(req))continue;
                foreach(var tag in req.Tags){
                    NoteDrop(type,target,at,tile,tag,list,req);
                    if(!Contender(Score(type,target,at,req)))continue;
                    float demand=Missing(target,req,tag);
                    if(demand<=0)continue;
                    if(!sourcesIndexed)IndexSources();
                    for(int i=0;i<materials.Count;i++){
                        var p=materials[i];
                        if(!MatchesInput(req,tag,p,materialStands[i]) || !cargo.CanSplit(p,demand))continue;
                        Select(type,target,at,tile,p,materialStands[i],list,req,tag);
                        break;
                    }
                }
            }
        }
        // An empty tile may still contain a pipe, cable or replacement blueprint.
        // Remember misses for this search only. A hit may need another work offset.
        static readonly ObjectLayer[] utilityLayers={
            ObjectLayer.Backwall,ObjectLayer.ReplacementBackwall,ObjectLayer.PlasticTile,
            ObjectLayer.GasConduit,ObjectLayer.GasConduitTile,ObjectLayer.ReplacementGasConduit,
            ObjectLayer.GasConduitConnection,ObjectLayer.LiquidConduit,ObjectLayer.LiquidConduitTile,
            ObjectLayer.ReplacementLiquidConduit,ObjectLayer.LiquidConduitConnection,ObjectLayer.SolidConduit,
            ObjectLayer.SolidConduitTile,ObjectLayer.ReplacementSolidConduit,ObjectLayer.SolidConduitConnection,
            ObjectLayer.LadderTile,ObjectLayer.ReplacementLadder,ObjectLayer.Wire,
            ObjectLayer.WireTile,ObjectLayer.ReplacementWire,ObjectLayer.WireConnectors,
            ObjectLayer.LogicGate,ObjectLayer.LogicWire,ObjectLayer.LogicWireTile,
            ObjectLayer.ReplacementLogicWire,ObjectLayer.TravelTube,ObjectLayer.TravelTubeTile,
            ObjectLayer.ReplacementTravelTube,ObjectLayer.TravelTubeConnection,ObjectLayer.AttachableBuilding,
            ObjectLayer.Gantry
        };
        readonly HashSet<int> noUtilitySites=new HashSet<int>();
        void PlanUtilities(int at,int tile){
            if(weights[2]==0 || noUtilitySites.Contains(tile))return;
            bool found=false;
            foreach(var layer in utilityLayers){
                var obj=Grid.Objects[tile,(int)layer];
                if(obj==null)continue;
                if(PlanRemoval(obj,at,tile))found=true;
                if(!obj.TryGetComponent<Constructable>(out var site))continue;
                found=true;
                ConsiderSite(site,at,tile);
            }
            if(!found)noUtilitySites.Add(tile);
        }
        void PlanSite(GameObject obj,int at,int tile){
            if(obj==null)return;
            PlanRemoval(obj,at,tile);
            if(obj.TryGetComponent<Constructable>(out var site))
                ConsiderSite(site,at,tile);
        }
        void ConsiderSite(Constructable site,int at,int tile){
            if(claimed.Contains(site) || !CanStaff(site) || !Inside(Grid.PosToCell(site.gameObject)))return;
            if(Build(site,at))Select(2,site,at,tile);
            else if(!cargo.Loaded && AtOffset(site,at))PlanInputs(2,site,at,tile,siteFetch.GetValue(site) as FetchList2);
        }
        static bool SameInput(Component target,FetchList2 list,FetchOrder2 line,Tag tag){
            return target!=null && list!=null && !list.IsComplete && line!=null && list.Destination!=null &&
                list.Destination.gameObject==target.gameObject && line.Tags.Contains(tag) &&
                list.FetchOrders.Contains(line) && line.Destination==list.Destination;
        }
        bool InputOpen(Component target,int at,FetchList2 list,FetchOrder2 line,Tag tag){
            if(!SameInput(target,list,line,tag))return false;
            if(target is ManualDeliveryKG request)return ManualInput(request,list,at);
            if(target is ComplexFabricator machine)
                return SupplyTask(line) && CanSupply(machine,at) && list.Destination==machine.inStorage && machine.DebugFetchLists.Contains(list);
            return target is Constructable site && CanStaff(site) && siteFetch.GetValue(site)==list && AtOffset(site,at);
        }
        bool InputOpen()=>InputOpen(job,deliveryStand,supplyList,supplyOrder,supplyTag);
        bool StillRequested(){
            return InputOpen() && MatchesInput(supplyOrder,supplyTag,seed,stand) && Missing(job,supplyOrder,supplyTag)>0;
        }
        bool BottlePickup(float dt){
            if(!working){
                if(!motion.BeginWork(tier>=3?"operate_loop":"build_loop",false)){ReleaseJob();return false;}
                working=true;progress=0;
            }
            if(!motion.Busy){ReleaseJob();return false;}
            Earn(dt);battery.Travel(dt);
            if(!AdvanceTask(bottleSource,dt*WorkRate(bottleSource,0,stand),bottleSource.GetWorkTime()))return false;
            ClearTaskMeter();
            motion.StopAction(battery.CanAnimate);working=false;progress=0;
            return true;
        }
        void Supply(float dt){
            float kg=Missing(job,supplyOrder,supplyTag);
            if(!carryingInput){
                if(pump!=null && !DrawLiquid(dt))return;
                if(bottleSource!=null && !BottlePickup(dt))return;
                ExploreDelivery(stand,deliveryStand);
                if(!parent.ContainsKey(deliveryStand) || !parent.ContainsKey(anchor) ||
                    !motion.BeginWork("pickup",(binSource!=null || seed.storage==null) && PickupLeft(stand))){ReleaseJob();return;}
                var source=seed;
                ReleaseStack();
                seed=cargo.PickSupply(source,TripAmount(source,kg));
                claimed.Remove(source);
                if(seed==null){ReleaseJob();return;}
                claimed.Add(seed);carryingInput=true;StartFreightRoute();return;
            }
            if(!motion.BeginWork("putdown",goal%width<stand%width)){ReleaseJob();return;}
            var req=supplyOrder;
            var list=supplyList;
            var part=cargo.TakePortion(seed,kg);
            if(part!=null){
                // Taking a portion can invoke storage callbacks. Validate the actual
                // split against the live ingredient, queue, and destination again.
                if(!InputOpen() || !MatchesMaterial(req,supplyTag,part) ||
                    part.PrimaryElement.Mass>Missing(job,req,supplyTag)+.0001f){
                    cargo.KeepPortion(part);
                }else if(job is ManualDeliveryKG request){
                    var dest=list.Destination;
                    float before=dest.GetMassAvailable(supplyTag);
                    dest.Store(part.gameObject,false);
                    if(dest.GetMassAvailable(supplyTag)<=before)cargo.KeepPortion(part);
                    else if(request!=null){
                        if(request.DebugFetchList==list && !list.IsComplete && !list.InProgress){
                            request.AbortDelivery("Bionic supply stored");
                            if(request.FillToCapacity && !request.IsPaused && request.RequestedItemTag==supplyTag &&
                                dest.GetMassAvailable(supplyTag)<request.Capacity)request.RequestDelivery();
                        }
                        request.UpdateDeliveryState();
                    }
                }else if(job is ComplexFabricator machine){
                    var dest=machine.inStorage;
                    float before=dest.GetMassAvailable(supplyTag);
                    dest.Store(part.gameObject,false);
                    float after=dest.GetMassAvailable(supplyTag);
                    if(machine.gameObject.PrefabID()=="RockCrusher")
                        cargo.TraceDelivery(machine.gameObject,supplyTag,before,after,null);
                    if(after>before){
                        if(machine.DebugFetchLists.Remove(list))list.Cancel("Bionic ingredient delivery");
                        machine.SetQueueDirty();
                    }else cargo.KeepPortion(part);
                }else{
                    // Preserve the native callback, other ingredients and dig prerequisites.
                    req.Cancel("Bionic building delivery");
                    var stored=req.Destination.Store(part.gameObject,false);
                    if(req.TotalAmount-req.Destination.GetMassAvailable(supplyTag)<=req.Destination.storageFullMargin)
                        req.OnComplete?.Invoke(req,stored?.GetComponent<Pickupable>());
                    else req.Submit(req.OnComplete,true,req.OnBegin);
                }
            }
            NextDrop(stand);
        }

        static Chore UprootOrder(Uprootable root){
            if(root==null || !root.IsMarkedForUproot || !root.CanUproot() || !root.HasChore())return null;
            var task=NativeTask(root);
            if(task==null || !task.IsValid())return null;
            var types=Db.Get().ChoreTypes;
            return task.choreType==types.Uproot || task.choreType==types.BuildUproot?task:null;
        }
        static bool PendingRemoval(GameObject plant)=>UprootOrder(plant.GetComponent<Uprootable>())!=null;
        bool UprootReady(Uprootable root,int at,int tile){
            if(root==null || !root.gameObject.activeInHierarchy || Grid.PosToCell(root.gameObject)!=tile ||
                !OpenFarmChore(UprootOrder(root)) || !AtOffset(root,at) || !Reach(at,tile))return false;
            return HarvestAvailable(root,false);
        }
        // A ripe plant can also have a separate automatic harvest order.
        bool HarvestAvailable(Uprootable root,bool reserve){
            var ripe=root.GetComponent<Harvestable>();
            if(ripe==null)return true;
            if(claimed.Contains(ripe) || ripe.GetWorker()!=null)return false;
            var other=NativeTask(ripe);
            return other==null || !other.IsValid() || (reserve?HoldChore(other):other.driver==null);
        }
        bool HarvestReady(Harvestable plant,int at,int tile){
            return plant!=null && plant.CanBeHarvested && plant.gameObject.activeInHierarchy &&
                Grid.PosToCell(plant.gameObject)==tile && harvestTask.GetValue(plant) is Chore task &&
                task.IsValid() && task.driver==null && AtOffset(plant,at) && Reach(at,tile) && !PendingRemoval(plant.gameObject);
        }
        // A crop can grow above a plot or hang from the ceiling. Use its native work offsets.
        // Index only rooted plants in this post's range. Ripeness, work
        // offsets, driver, travel distance and priority remain live checks.
        List<Harvestable> nearby;
        // Immature and ornamental plants can have no Harvestable at all.
        List<Uprootable> nearbyRoots;
        void AddRoot(Uprootable root){
            if(root==null)return;
            int tile=Grid.PosToCell(root.gameObject);
            if(Grid.IsValidCell(tile) && Grid.WorldIdx[tile]==indexedWorld && Inside(tile))nearbyRoots.Add(root);
        }
        void RemoveRoot(Uprootable root){nearbyRoots.Remove(root);}
        int indexedAnchor=-1,indexedWorld=-1;
        void AddCrop(Harvestable plant){
            if(plant==null)return;
            int tile=Grid.PosToCell(plant.gameObject);
            if(Grid.IsValidCell(tile) && Grid.WorldIdx[tile]==indexedWorld && Inside(tile))nearby.Add(plant);
        }
        void RemoveCrop(Harvestable plant){nearby.Remove(plant);}
        void ClearCrops(){
            if(nearby==null)return;
            Components.Harvestables.OnAdd-=AddCrop;
            Components.Harvestables.OnRemove-=RemoveCrop;
            Components.Uprootables.OnAdd-=AddRoot;
            Components.Uprootables.OnRemove-=RemoveRoot;
            nearby=null;nearbyRoots=null;indexedAnchor=-1;
        }
        void FindCropJobs(){
            if(nearby==null || indexedAnchor!=anchor || indexedWorld!=world){
                ClearCrops();
                indexedAnchor=anchor;indexedWorld=world;nearby=new List<Harvestable>();
                Components.Harvestables.OnAdd+=AddCrop;
                Components.Harvestables.OnRemove+=RemoveCrop;
                foreach(var plant in Components.Harvestables.Items)AddCrop(plant);
                nearbyRoots=new List<Uprootable>();
                Components.Uprootables.OnAdd+=AddRoot;
                Components.Uprootables.OnRemove+=RemoveRoot;
                foreach(var root in Components.Uprootables.Items)AddRoot(root);
            }
            foreach(var root in nearbyRoots){
                if(root==null || claimed.Contains(root))continue;
                if(root.IsMarkedForUproot)PlanCrop(root);
                // Farm tiles only index their trunk. Reuse the existing branch index
                // and the native tool delivery/tending order, including its work offsets.
                else if(root is LemonBranchCut && root.TryGetComponent<Tinkerable>(out var care) &&
                    !claimed.Contains(care) && OpenFarmChore(cropJob.GetValue(care) as Chore))PlanCrop(care);
            }
            foreach(var plant in nearby)
                if(plant!=null && plant.CanBeHarvested && !claimed.Contains(plant))PlanCrop(plant);
        }
        void PlanCrop(Workable plant){
            int tile=Grid.PosToCell(plant.gameObject);
            if(!Grid.IsValidCell(tile) || Grid.WorldIdx[tile]!=world || !Inside(tile))return;
            var offsets=plant.GetOffsets();
            int count=offsets==null?0:offsets.Count;
            for(int i=0;i<Mathf.Max(1,count);i++){
                int at=count==0?tile:tile+offsets[i].x+offsets[i].y*width;
                if(!distance.ContainsKey(at))continue;
                if(plant is Tinkerable care)PlanTend(care,at);
                else if(plant is Uprootable root?UprootReady(root,at,tile):HarvestReady((Harvestable)plant,at,tile))
                    Select(3,plant,at,tile);
            }
        }
        bool OpenPlot(PlantablePlot plot){
            return plot!=null && plot.Occupant==null && plot.gameObject.activeInHierarchy && plot.requestedEntityTag!=Tag.Invalid &&
                sowing.GetValue(plot) is FetchChore fetch && fetch.IsValid() && fetch.driver==null && fetch.fetcher==null;
        }
        // A whole coconut is both a cooking ingredient and a CropSeed, with no general Seed tag.
        // Exclude partial coconuts left over in older saves.
        static bool Sowable(Pickupable item)=>item.gameObject.PrefabID()==Goods.Coconut ?
            item.TotalAmount>=1f : item.gameObject.HasTag(GameTags.Seed);
        bool Sow(PlantablePlot plot,Pickupable item,int at){
            if(!OpenPlot(plot) || item==null || item.wasAbsorbed || !Sowable(item) ||
                !item.gameObject.HasTag(plot.requestedEntityTag))return false;
            if(CarryingSeed){
                if(!cargo.HoldsSupply(item))return false;
            }else{
                if(!SourceReady(item,at))return false;
            }
            if(plot.requestedEntityAdditionalFilterTag!=Tag.Invalid && !item.gameObject.HasTag(plot.requestedEntityAdditionalFilterTag))return false;
            var fetch=(FetchChore)sowing.GetValue(plot);
            if(fetch.forbiddenTags!=null)foreach(var tag in fetch.forbiddenTags)if(item.gameObject.HasTag(tag))return false;
            return plot.IsValidEntity(item.gameObject);
        }
        // Index sources once per search, only when a job requires delivery.
        void IndexSources(){
            materials.Clear();materialStands.Clear();
            sourcesIndexed=true;seeds.Clear();seedStands.Clear();scannedSourceCells.Clear();nearbyBins.Clear();
            var locker=Home?.GetComponent<Storage>();
            if(locker!=null && locker.allowItemRemoval && parent.ContainsKey(anchor))
                foreach(var item in locker.items)if(item!=null)IndexStack(item.GetComponent<Pickupable>(),anchor);
            foreach(int at in cells)
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
                if(Mathf.Abs(x)+Mathf.Abs(y)>2)continue;
                int c=at+x+y*width;
                if(!Grid.IsValidCell(c) || !Inside(c) || Grid.WorldIdx[c]!=world || scannedSourceCells.Contains(c))continue;
                var obj=Grid.Objects[c,(int)ObjectLayer.Pickupables];
                var building=Grid.Objects[c,(int)ObjectLayer.Building];
                var tile=Grid.Objects[c,(int)ObjectLayer.FoundationTile];
                if(obj==null && building==null && tile==null){scannedSourceCells.Add(c);continue;}
                if(!Reach(at,c))continue;
                scannedSourceCells.Add(c);
                FindBin(building,c);
                if(tier==4)IndexPump(building,c);
                if(tile!=building)FindBin(tile,c);
                if(obj==null)continue;
                for(var n=obj.GetComponent<Pickupable>()?.objectLayerListItem;n!=null;n=n.nextItem){
                    if(n.pickupable!=null && n.pickupable.storage==null)IndexStack(n.pickupable,at);
                }
            }
            // Keep post and loose stock ahead of containers and use bottlers last.
            foreach(var store in nearbyBins)IndexBin(store);
            // Both vanilla bottlers
            // use OffsetGroups.Use, i.e. the base cell must itself be reachable.
            foreach(int at in cells){
                var obj=Grid.Objects[at,(int)ObjectLayer.Building];
                if(obj==null || Grid.PosToCell(obj)!=at || !obj.TryGetComponent<Bottler>(out var b) ||
                    claimed.Contains(b) || b.storage==null || !b.storage.allowItemRemoval)continue;
                foreach(var item in b.storage.items){
                    var p=item==null?null:item.GetComponent<Pickupable>();
                    if(p!=null && p.targetWorkable==b && p.storage==b.storage)IndexStack(p,at);
                }
            }
        }
        void IndexStack(Pickupable p,int at){
            if(p==null || claimed.Contains(p) || p.wasAbsorbed || p.ReservedAmount>0)return;
            if(Sowable(p)){seeds.Add(p);seedStands.Add(at);}
            // Seed ingredients (e.g. Sleet Wheat) also match explicit recipe requests.
            materials.Add(p);materialStands.Add(at);
        }
        // The two station types share native components, but not tools or priorities.
        static readonly System.Reflection.FieldInfo stationJob=AccessTools.Field(typeof(TinkerStation),"chore"),
            cropJob=AccessTools.Field(typeof(Tinkerable),"chore"),
            tendAllowed=AccessTools.Field(typeof(Tinkerable),"userMenuAllowed");
        static readonly System.Reflection.MethodInfo makeTools=AccessTools.Method(typeof(TinkerStation),"OnCompleteWork"),
            cropFetchDone=AccessTools.Method(typeof(Tinkerable),"OnFetchComplete"),
            refreshCrop=AccessTools.Method(typeof(Tinkerable),"UpdateChore"),
            refreshVisual=AccessTools.Method(typeof(Tinkerable),"UpdateVisual");
        static bool InRequiredRoom(Component target){
            var tracker=target.GetComponent<RoomTracker>();
            return tracker!=null && tracker.IsInCorrectRoom();
        }
        static bool FarmStationReady(TinkerStation station){
            return station!=null && ((station.gameObject.PrefabID()=="FarmStation" && station.outputPrefab==FarmStationConfig.TINKER_TOOLS) ||
                (station.gameObject.PrefabID()==AdvancedFarmConfig.ID && station.outputPrefab==AdvancedToolsConfig.ID)) && station.inputMaterial==FarmStationConfig.MATERIAL_FOR_TINKER &&
                station.GetComponent<Operational>().IsOperational && InRequiredRoom(station);
        }
        static bool OpenFarmChore(Chore task)=>task!=null && task.IsValid() && task.driver==null &&
            (!(task is FetchChore fetch) || fetch.fetcher==null);
        bool PowerStationReady(TinkerStation station){
            return station!=null && station.gameObject.PrefabID()=="PowerControlStation" &&
                station.inputMaterial==PowerControlStationConfig.MATERIAL_FOR_TINKER &&
                station.outputPrefab==PowerControlStationConfig.TINKER_TOOLS &&
                Skill(4)>=BionicRules.PowerSkill && CanStaff(station,PowerControlStationConfig.ROLE_PERK) &&
                station.GetComponent<Operational>().IsOperational && InRequiredRoom(station);
        }
        bool CanMakeTools(TinkerStation station,int at){
            return (FarmStationReady(station) || PowerStationReady(station)) && OpenFarmChore(stationJob.GetValue(station) as Chore) &&
                AtOffset(station,at) && (station.outputPrefab!=AdvancedToolsConfig.ID || AdvancedFarmConfig.Ready(station.GetComponent<Storage>())) && station.GetComponent<Storage>().FindFirstWithMass(station.inputMaterial,station.massPerTinker)!=null;
        }
        void PlanStation(TinkerStation station,int at){
            if(!FarmStationReady(station) || claimed.Contains(station))return;
            int tile=Grid.PosToCell(station.gameObject);
            if(!Inside(tile))return;
            if(CanMakeTools(station,at))Select(3,station,at,tile);
            else if(!cargo.Loaded && Reach(at,tile))PlanFertilizerSource(station.gameObject,at,tile);
        }
        bool CanTend(Tinkerable crop,int at,int tile,bool fetching){
            if(crop==null)return false;
            if(crop.addedEffect=="PowerTinker"){
                if(crop.tinkerMaterialTag!=PowerControlStationConfig.TINKER_TOOLS || Skill(4)<BionicRules.PowerSkill ||
                    !CanStaff(crop,PowerControlStationConfig.ROLE_PERK))return false;
            }else if(PendingRemoval(crop.gameObject) ||
                !(crop.tinkerMaterialTag==FarmStationConfig.TINKER_TOOLS && crop.addedEffect=="FarmTinker" ||
                  crop.tinkerMaterialTag==AdvancedToolsConfig.ID && crop.addedEffect==AdvancedFarmConfig.Boost))return false;
            if(Grid.PosToCell(crop.gameObject)!=tile ||
                !(bool)tendAllowed.GetValue(crop) || !InRequiredRoom(crop) || !Reach(at,tile) || !AtOffset(crop,at))return false;
            var op=crop.GetComponent<Operational>();
            var task=cropJob.GetValue(crop) as Chore;
            if((op!=null && !op.IsFunctional) || !OpenFarmChore(task) || (task is FetchChore)!=fetching ||
                crop.GetComponent<Klei.AI.Effects>().HasEffect(crop.addedEffect))return false;
            bool ready=crop.GetComponent<Storage>().GetAmountAvailable(crop.tinkerMaterialTag)>=crop.tinkerMaterialAmount;
            return ready!=fetching;
        }
        static float ToolMass(Tinkerable crop)=>crop.tinkerMaterialAmount*crop.tinkerMass;
        bool IsTool(Tinkerable crop,Pickupable item,int at){
            if(item==null || item.wasAbsorbed || item.gameObject.PrefabID()!=crop.tinkerMaterialTag ||
                item.FetchTotalAmount<ToolMass(crop))return false;
            return carryingFertilizer?cargo.HoldsSupply(item):SourceReady(item,at);
        }
        void PlanTend(Tinkerable crop,int at,int category=3){
            if(crop==null || claimed.Contains(crop) || (category==4)!=(crop.addedEffect=="PowerTinker"))return;
            int tile=Grid.PosToCell(crop.gameObject);
            bool fetch=cropJob.GetValue(crop) is FetchChore;
            if(!Inside(tile) || !CanTend(crop,at,tile,fetch))return;
            if(!fetch){Select(category,crop,at,tile);return;}
            if(cargo.Loaded || !seenTools.Add(crop))return;
            NoteDrop(category,crop,at,tile,crop.tinkerMaterialTag);
            if(!Contender(Score(category,crop,at)))return;
            if(!sourcesIndexed)IndexSources();
            for(int i=0;i<materials.Count;i++){
                if(!IsTool(crop,materials[i],materialStands[i]) || !cargo.CanSplit(materials[i],ToolMass(crop)))continue;
                Select(category,crop,at,tile,materials[i],materialStands[i]);return;
            }
        }
        void DeliverTools(Tinkerable crop){
            if(!carryingFertilizer){CollectFertilizer(ToolMass(crop));return;}
            var task=cropJob.GetValue(crop) as FetchChore;
            if(task!=null && CanTend(crop,stand,goal,true) && motion.BeginWork("putdown",goal%width<stand%width)){
                var part=cargo.TakePortion(seed,ToolMass(crop));
                if(part!=null){
                    var dest=crop.GetComponent<Storage>();
                    if(cropJob.GetValue(crop)!=task || !CanTend(crop,stand,goal,true) ||
                        part.gameObject.PrefabID()!=crop.tinkerMaterialTag ||
                        part.PrimaryElement.Mass<ToolMass(crop)-.0001f){
                        cargo.KeepPortion(part);NextDrop(stand);return;
                    }
                    float before=dest.GetMassAvailable(crop.tinkerMaterialTag);
                    dest.Store(part.gameObject,false);
                    if(dest.GetMassAvailable(crop.tinkerMaterialTag)<=before)cargo.KeepPortion(part);
                    else if(cropJob.GetValue(crop)==task){
                        task.Cancel("Bionic tool delivery");
                        cropFetchDone.Invoke(crop,new object[]{task});
                    }
                }
            }
            NextDrop(stand);
        }
        void FinishTending(Tinkerable crop){
            if(!CanTend(crop,stand,goal,false))return;
            // Tinkerable.OnCompleteWork dereferences WorkerBase. This chassis
            // uses the matching job attribute and the native duration factor.
            var effects=crop.GetComponent<Klei.AI.Effects>();
            crop.GetComponent<Storage>().ConsumeIgnoringDisease(crop.tinkerMaterialTag,crop.tinkerMaterialAmount);
            effects.Add(crop.addedEffect,true).timeRemaining*=1f+Skill(kind)*crop.effectMultiplier;
            refreshVisual.Invoke(crop,null);
            refreshCrop.Invoke(crop,null);
        }


        // All three farm buildings own the storage. The occupant owns the
        // ManualDeliveryKG. Only accept the plant's solid fertilization recipe.
        float FarmNeed(ManualDeliveryKG request,int tile)
        {
            if(request==null || !request.isActiveAndEnabled || request.IsPaused)return 0;
            var list=request.DebugFetchList;
            var store=request.DebugStorage;
            if(store==null || list==null || list.IsComplete || list.InProgress || list.Destination!=store ||
                Grid.PosToCell(store.gameObject)!=tile || list.FetchOrders.Count!=1)return 0;
            var line=list.FetchOrders[0];
            if(line.Destination!=store || !IdleOrder(line) || !line.Tags.Contains(request.RequestedItemTag) ||
                (request==job && (store!=farmDestination || line!=farmOrder)))return 0;
            if(request.gameObject==store.gameObject && (request.RequestedItemTag==FarmStationConfig.MATERIAL_FOR_TINKER ||
                request.RequestedItemTag==AmmoniaMatter.Granules.CreateTag()) &&
                FarmStationReady(store.GetComponent<TinkerStation>()))
                return Mathf.Min(store.RemainingCapacity(),request.Capacity-store.GetMassAvailable(request.RequestedItemTag));
            var plot=store.GetComponent<PlantablePlot>();
            if(plot==null || !plot.AcceptsFertilizer || plot.Occupant!=request.gameObject || PendingRemoval(request.gameObject))return 0;
            var monitor=plot.Occupant.GetSMI<FertilizationMonitor.Instance>();
            if(monitor==null || monitor.sm.fertilizerStorage.Get(monitor)!=store.gameObject)return 0;
            var nutrients=plot.Occupant.GetDef<FertilizationMonitor.Def>()?.consumedElements;
            if(nutrients==null)return 0;
            foreach(var nutrient in nutrients)
                if(nutrient.tag==request.RequestedItemTag)
                    return Mathf.Min(store.RemainingCapacity(),request.Capacity-store.GetMassAvailable(nutrient.tag));
            return 0;
        }
        static bool NutrientMatches(ManualDeliveryKG request,Pickupable p)
        {
            if(!MatchesMaterial(request.DebugFetchList.FetchOrders[0],request.RequestedItemTag,p) ||
                !p.PrimaryElement.Element.IsSolid)return false;
            var forbidden=request.ForbiddenTags;
            if(forbidden!=null)foreach(var tag in forbidden)if(p.gameObject.HasTag(tag))return false;
            return true;
        }
        bool FertilizerMatches(ManualDeliveryKG request,Pickupable p,int at)
        {
            return NutrientMatches(request,p) && (carryingFertilizer?cargo.HoldsSupply(p):SourceReady(p,at));
        }
        readonly HashSet<int> checkedCropCells=new HashSet<int>();
        void PlanFertilizer(PlantablePlot plot,int at,int tile)
        {
            if(!plot.AcceptsFertilizer || plot.Occupant==null || cargo.Loaded)return;
            int plant=Grid.PosToCell(plot.Occupant);
            // Prefer the crop's own cell to a neighbouring machine or the floor below.
            if(parent.ContainsKey(plant) && Reach(plant,tile)){
                if(!checkedCropCells.Add(tile))return;
                at=plant;
            }
            if(Reach(at,plant))PlanFertilizerSource(plot.Occupant,at,tile);
        }
        void PlanFertilizerSource(GameObject target,int at,int tile){
            foreach(var request in target.GetComponents<ManualDeliveryKG>()){
                if(claimed.Contains(request))continue;
                float need=FarmNeed(request,tile);
                if(need<=0 || !seenLines.Add(request.DebugFetchList.FetchOrders[0]))continue;
                NoteDrop(3,request,at,tile,request.RequestedItemTag,request.DebugFetchList,request.DebugFetchList.FetchOrders[0]);
                if(!Contender(Score(3,request,at)))continue;
                if(!sourcesIndexed)IndexSources();
                for(int i=0;i<materials.Count;i++){
                    if(!FertilizerMatches(request,materials[i],materialStands[i]) ||
                        !cargo.CanSplit(materials[i],need))continue;
                    Select(3,request,at,tile,materials[i],materialStands[i]);break;
                }
            }
        }
        void DeliverNutrient(ManualDeliveryKG request)
        {
            float kg=FarmNeed(request,goal);
            if(kg<=0 || !FertilizerMatches(request,seed,stand))return;
            var dest=farmDestination;
            var list=request.DebugFetchList;
            var tag=request.RequestedItemTag;
            var part=cargo.TakePortion(seed,kg);
            if(part==null)return;
            float remaining=FarmNeed(request,goal);
            if(remaining<=0 || request.DebugFetchList!=list || request.RequestedItemTag!=tag ||
                !NutrientMatches(request,part) || part.PrimaryElement.Mass>remaining+.0001f){
                cargo.KeepPortion(part);return;
            }
            float before=dest.GetMassAvailable(tag);
            dest.Store(part.gameObject,false);
            // A storage event may merge the stack, complete the order or replace it.
            // Only retire the original unclaimed request after a real deposit.
            float after=dest.GetMassAvailable(tag);
            if(after<=before){
                cargo.KeepPortion(part);
                cargo.TraceDelivery(dest.gameObject,tag,before,after,false);
                return;
            }
            if(request==null)return;
            if(request.DebugFetchList==list && !list.IsComplete && !list.InProgress)
                request.AbortDelivery("Bionic nutrient stored");
            request.UpdateDeliveryState();
            if(request.gameObject==dest.gameObject)return; // Farm Station
            var monitor=request.gameObject.GetSMI<FertilizationMonitor.Instance>();
            if(monitor!=null && monitor.sm.fertilizerStorage.Get(monitor)==dest.gameObject){
                monitor.UpdateFertilization(.2f);
                cargo.TraceDelivery(request.gameObject,tag,before,after,monitor.sm.isFertilized.Get(monitor));
            }
        }
        void CollectFertilizer(float kg)
        {
            ExploreDelivery(stand,deliveryStand);
            if(!parent.ContainsKey(deliveryStand) || !parent.ContainsKey(anchor) ||
                !motion.BeginWork("pickup",PickupLeft(stand))){ReleaseJob();return;}
            var source=seed;
            ReleaseStack();
            seed=cargo.PickSupply(source,TripAmount(source,kg));
            claimed.Remove(source);
            if(seed==null){ReleaseJob();return;}
            claimed.Add(seed);carryingFertilizer=true;
            StartFreightRoute();
        }
        void PlanPlant(PlantablePlot plot,int at,int tile){
            if(cargo.Loaded || !OpenPlot(plot) || !Contender(Score(3,plot,at)))return;
            if(!sourcesIndexed)IndexSources();
            for(int i=0;i<seeds.Count;i++){
                if(cargo.SeedLimit(seeds[i])==0 || !Sow(plot,seeds[i],seedStands[i]))continue;
                Select(3,plot,at,tile,seeds[i],seedStands[i]);return;
            }
        }
        private struct SowingTarget {internal PlantablePlot plot;internal int at,tile;}
        private readonly List<SowingTarget> batchPlots=new List<SowingTarget>();
        void ReservePlots(int c,int limit){
            foreach(int at in cells){
                if(batchPlots.Count+1>=limit)return;
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
                    if(Mathf.Abs(x)+Mathf.Abs(y)>2)continue;
                    int t=at+x+y*width;
                    if(!Grid.IsValidCell(t) || Grid.WorldIdx[t]!=world || !Inside(t))continue;
                    var plot=Grid.Objects[t,(int)ObjectLayer.Building]?.GetComponent<PlantablePlot>() ??
                        Grid.Objects[t,(int)ObjectLayer.FoundationTile]?.GetComponent<PlantablePlot>();
                    if(plot==null || claimed.Contains(plot) ||
                        !Reach(at,t) || !Sow(plot,seed,c))continue;
                    if(!HoldChore(sowing.GetValue(plot) as Chore,plot))continue;
                    claimed.Add(plot);
                    batchPlots.Add(new SowingTarget{plot=plot,at=at,tile=t});
                    if(batchPlots.Count+1>=limit)return;
                }
            }
        }
        void NextPlot(int c){
            ClearTaskMeter();
            if(!cargo.HoldsSupply(seed) || batchPlots.Count==0){ReleaseJob();return;}
            motion.StopAction(battery.CanAnimate);working=false;progress=0;
            Explore(c);
            if(!parent.ContainsKey(anchor)){ReleaseJob();Strand();return;}
            int best=-1;
            JobScore bestScore=default;
            for(int i=0;i<batchPlots.Count;i++){
                var target=batchPlots[i];
                if(!distance.TryGetValue(target.at,out int d) || !Reach(target.at,target.tile) ||
                    !Sow(target.plot,seed,target.at))continue;
                var score=BionicSchedule.Score(NativeTask(target.plot),Priority(3),d);
                if(BionicSchedule.Better(score,bestScore)){best=i;bestScore=score;}
            }
            if(best<0){ReleaseJob();return;}
            claimed.Remove(job);
            var next=batchPlots[best];batchPlots.RemoveAt(best);
            job=next.plot;goal=next.tile;stand=deliveryStand=next.at;Route(stand);
        }
        void CollectSeed(){
            int c=stand;
            Explore(c);
            if(!parent.ContainsKey(deliveryStand) || !parent.ContainsKey(anchor) ||
                !motion.BeginWork("pickup",PickupLeft(c))){ReleaseJob();return;}
            var source=seed;
            ReleaseStack();
            seed=cargo.PickSeed(source,1+batchPlots.Count);
            claimed.Remove(source);
            if(seed==null){ReleaseJob();return;}
            claimed.Add(seed);CarryingSeed=true;
            stand=deliveryStand;Route(stand);
        }
        private readonly int[] weights=new int[BionicRules.StatCount];
        struct Candidate{
            internal JobScore score;
            internal Component target;
            internal int category,at,tile,sourceAt;
            internal Pickupable item;
            internal FetchList2 list;
            internal FetchOrder2 request;
            internal Tag tag;
        }
        Candidate choice;
        bool interruptScan;
        JobScore interrupted;
        float alertRetry;
        JobScore Score(int category,Component target,int at,FetchOrder2 request=null){
            var task=NativeTask(target,request);
            return BionicSchedule.Score(task,category==4 && tier==4 && ResearchJob(target)?researchRank:weights[category],distance[at],
                task==null?target.GetComponent<Prioritizable>():null);
        }
        bool Contender(JobScore score)=>BionicSchedule.Better(score,choice.score) &&
            (!interruptScan || BionicSchedule.CanInterrupt(score,interrupted));
        void Select(int i,Component target,int at,int tile,Pickupable item=null,int sourceAt=-1,
            FetchList2 list=null,FetchOrder2 request=null,Tag tag=default){
            var score=Score(i,target,at,request);
            if(!Contender(score))return;
            choice=new Candidate{score=score,category=i,target=target,at=at,tile=tile,
                sourceAt=sourceAt,item=item,list=list,request=request,tag=tag};
        }
        // A nearby job, even at the highest personal rank, cannot rule out a
        // more urgent job further away. Never change the active job during a scan.
        void Search(bool haulingOnly){
            choice=default;
            noUtilitySites.Clear();checkedCropCells.Clear();supplyRequests.Clear();
            seenLines.Clear();seenTools.Clear();possibleDrops.Clear();
            sourcesIndexed=false;
            bool any=false;
            for(int i=0;i<weights.Length;i++){weights[i]=haulingOnly && i!=0?0:Priority(i);any|=weights[i]>0;}
            if(tier==4 && !haulingOnly)PlanRoyal();
            bool science=tier==4 && !haulingOnly && researchRank>0;
            if(!any && !science)return;
            foreach(int at in cells){
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
                    if(Mathf.Abs(x)+Mathf.Abs(y)>2)continue;
                    int t=at+y*width+x;
                    if(!Grid.IsValidCell(t) || Grid.WorldIdx[t]!=world || !Inside(t))continue;
                    var o=Grid.Objects[t,(int)ObjectLayer.Pickupables];
                    if(o!=null && weights[0]>0){
                        for(var n=o.GetComponent<Pickupable>()?.objectLayerListItem;n!=null;n=n.nextItem){
                            var p=n.pickupable;
                            if(!claimed.Contains(p) && cargo.CanTake(p,at))Select(0,p,at,t);
                        }
                    }
                    if(haulingOnly)continue;
                    if(Grid.Solid[t] && weights[1]>0){
                        var d=Diggable.GetDiggable(t);
                        if(Dig(d,at,t) && !claimed.Contains(d))Select(1,d,at,t);
                    }
                    var b=Grid.Objects[t,(int)ObjectLayer.Building];
                    var foundation=Grid.Objects[t,(int)ObjectLayer.FoundationTile];
                    var replacement=weights[2]>0?Grid.Objects[t,(int)ObjectLayer.ReplacementTile]:null;
                    if(b==null && foundation==null && replacement==null){
                        PlanUtilities(at,t);continue;
                    }
                    if(weights[3]>0){
                        var plot=b?.GetComponent<PlantablePlot>() ?? foundation?.GetComponent<PlantablePlot>();
                        if(plot!=null && !claimed.Contains(plot) && Reach(at,t)){
                            if(plot.Occupant!=null){
                                PlanFertilizer(plot,at,t);
                                PlanTend(plot.Occupant.GetComponent<Tinkerable>(),at);
                            }else PlanPlant(plot,at,t);
                        }
                    }
                    TinkerStation station=null;
                    if(b!=null && (weights[3]>0 || weights[4]>0))b.TryGetComponent<TinkerStation>(out station);
                    if(station!=null && weights[3]>0)PlanStation(station,at);
                    if(weights[2]>0){
                        PlanSite(b,at,t);
                        PlanSite(foundation,at,t);
                        PlanSite(replacement,at,t);
                        PlanUtilities(at,t);
                    }
                    if(b!=null && weights[4]>0){
                        if(tier>=3 && b.TryGetComponent<CompostWorkable>(out var heap) &&
                            !claimed.Contains(heap) && ServiceReady(heap,at))Select(4,heap,at,t);
                        if(station!=null && !claimed.Contains(station) &&
                            station.gameObject.PrefabID()=="PowerControlStation" && Inside(Grid.PosToCell(b)) &&
                            CanMakeTools(station,at))Select(4,station,at,Grid.PosToCell(b));
                        else if(b.TryGetComponent<Tinkerable>(out var generator))PlanTend(generator,at,4);
                    }
                    if(weights[0]>0 && !cargo.Loaded){
                        PlanManual(b,at,t);
                        if(foundation!=b)PlanManual(foundation,at,t);
                    }
                    if(b!=null && weights[BionicRules.Cooking]>0 && BionicKitchen.Find(b) is BionicKitchen cook &&
                        !claimed.Contains(cook.Work) && Inside(Grid.PosToCell(b)) && AtOffset(cook.Work,at) && cook.Ready())
                        Select(BionicRules.Cooking,cook.Work,at,Grid.PosToCell(b));
                    if(b!=null && (science || weights[4]>0 || weights[BionicRules.Cooking]>0 || weights[0]>0) && b.TryGetComponent<ComplexFabricator>(out var f) &&
                        !claimed.Contains(f) && Inside(Grid.PosToCell(b))){
                        int stationStat=StationSkill(f);
                        if((tier==4 && ResearchJob(f)?science:weights[stationStat]>0) && Operate(f,at,stationStat))Select(stationStat,f,at,t);
                        if(weights[0]>0 && !cargo.Loaded && f.DebugFetchLists.Count>0 && CanSupply(f,at)){
                            foreach(var list in f.DebugFetchLists){
                                if(list.Destination!=f.inStorage)continue;
                                PlanInputs(0,f,at,Grid.PosToCell(b),list);
                            }
                        }
                    }
                }
            }
            if(weights[3]>0)FindCropJobs();
        }
        bool Choose(bool haulingOnly=false){
            Search(haulingOnly);
            return StartChoice();
        }
        bool StartChoice(){
            if(choice.target==null)return false;
            kind=choice.category;job=choice.target;
            if(tier==4 && kind==4 && job is Workable rw)royalTasks.TryGetValue(rw,out royalTask);
            goal=choice.tile;seed=choice.item;
            deliveryStand=choice.at;stand=choice.sourceAt<0?choice.at:choice.sourceAt;
            supplyList=choice.list;supplyOrder=choice.request;supplyTag=choice.tag;
            var delivery=supplyList==null?job as ManualDeliveryKG:null;
            farmOrder=delivery==null?null:delivery.DebugFetchList.FetchOrders[0];
            farmDestination=delivery==null?null:delivery.DebugStorage;
            choice=default;alertRetry=1f;
            ImprovePickup();
            claimed.Add(job);if(seed!=null)claimed.Add(seed);
            if(kind==BionicRules.Cooking && job is Workable){
                kitchen=BionicKitchen.Find(job.gameObject);
                if(kitchen==null || kitchen.Work!=job){ReleaseJob();return false;}
            }
            bool reserved=ReserveJob();
            possibleDrops.Clear();
            if(!reserved){ReleaseJob();Explore(Grid.PosToCell(gameObject));return false;}
            if(supplyList==null && job is ComplexFabricator machine)order=machine.CurrentWorkingOrder;
            return true;
        }
        // A yellow alert is the world's !! signal. Probe only at safe action
        // boundaries, keeping the current reservation until a feasible replacement exists.
        bool TryEmergency(int c,float dt){
            if(cargo.Loaded || CarryingSupply || (alertRetry-=dt)>0)return false;
            alertRetry=1f;
            var map=gameObject.GetMyWorld();
            if(map==null || !map.IsYellowAlert())return false;
            var task=royalTask??NativeTask(job,supplyOrder);
            interrupted=BionicSchedule.Score(task,kind==4 && tier==4 && ResearchJob(job)?researchRank:Priority(kind),0,task==null?job.GetComponent<Prioritizable>():null);
            if(BionicSchedule.Emergency(interrupted)){interrupted=default;return false;}
            Explore(c);
            if(!parent.ContainsKey(anchor)){interrupted=default;Strand();return true;}
            interruptScan=true;
            try{Search(false);}
            finally{interruptScan=false;interrupted=default;}
            if(choice.target==null){
                if(!parent.ContainsKey(stand)){ReleaseJob();return true;}
                Route(stand);return false;
            }
            ReleaseJob();Explore(c);
            if(StartChoice())Route(stand);
            return true;
        }
        bool Valid(){
            if(job==null || !job.gameObject.activeInHierarchy || !Inside(goal) || (tier==4 && kind==4 && ResearchJob(job)?researchRank:Priority(kind))==0)return false;
            if(!LockTarget())return false;
            if(job is CompostWorkable || job is Deconstructable)return ServiceReady((Workable)job,stand);
            if(royalTask!=null)return working || AtOffset((Workable)job,stand);
            if(kitchen!=null)return AtOffset(kitchen.Work,stand);
            if(supplyList!=null)return StillRequested();
            if(job is TinkerStation station)return CanMakeTools(station,stand);
            if(job is Tinkerable crop)return seed==null?CanTend(crop,stand,goal,false):
                CanTend(crop,deliveryStand,goal,true) && IsTool(crop,seed,stand);
            switch(kind){
                case 0:return job is Pickupable stack && cargo.CanTake(stack,stand);
                case 1:return Dig((Diggable)job,stand,goal);
                case 2:return Build((Constructable)job,stand);
                case 3:
                    if(job is ManualDeliveryKG request)return Reach(deliveryStand,goal) && FarmNeed(request,goal)>0 && FertilizerMatches(request,seed,stand);
                    if(job is Uprootable root)return UprootReady(root,stand,goal);
                    return job is Harvestable plant?HarvestReady(plant,stand,goal):Reach(deliveryStand,goal) && Sow((PlantablePlot)job,seed,stand);
                case 4:case BionicRules.Cooking:return Operate((ComplexFabricator)job,stand,kind) && ((ComplexFabricator)job).CurrentWorkingOrder==order;
                default:return false;
            }
        }
        // StandardWorker scales elapsed time once before WorkTick. A slime has no
        // WorkerBase, so evaluate the same converter with its learned + chip stat.
        static readonly System.Reflection.FieldInfo lightEnabled=AccessTools.Field(typeof(Workable),"lightEfficiencyBonus"),
            minimumRate=AccessTools.Field(typeof(Workable),"minimumAttributeMultiplier");
        // Direct Harvest() has no completed_by WorkerBase. Let the native CropPicked
        // listener make its one normal roll, including mutation and seed multipliers.
        static void HarvestCrop(Harvestable plant,int botany)
        {
            var id=plant.gameObject.PrefabID();
            if((id!=LemonRules.Branch && id!=ValeRules.Berry &&
                id!=PuddingPuffpodConfig.PlantId && id!=Dewdrop.Glowcap) ||
                !plant.gameObject.TryGetComponent<SeedProducer>(out var producer) || plant.completed_by!=null){
                plant.Harvest();
                return;
            }
            var bonus=Db.Get().AttributeConverters.SeedHarvestChance;
            float original=producer.seedDropChances;
            try{
                producer.seedDropChances=original+bonus.multiplier*botany+bonus.baseValue;
                plant.Harvest();
            }finally{
                if(producer!=null)producer.seedDropChances=original;
            }
        }

        internal static float WorkRate(Component task,int skill,int cell,bool kitchenWork=false){
            var rates=Db.Get().AttributeConverters;
            var converter=kitchenWork?rates.CookingSpeed:task is Diggable?rates.DiggingSpeed:
                task is Constructable || task is Deconstructable?rates.ConstructionSpeed:
                task is CompostWorkable?rates.MachinerySpeed:
                (task is TinkerStation && task.gameObject.PrefabID()=="PowerControlStation") ||
                (task is Tinkerable device && device.addedEffect=="PowerTinker")?rates.MachinerySpeed:
                task is Harvestable || task is Uprootable || task is TinkerStation?rates.HarvestSpeed:
                task is ComplexFabricator fab?(StationSkill(fab)==BionicRules.Cooking?rates.CookingSpeed:rates.MachinerySpeed):
                // Seed and nutrient deliveries have custom timers, not harvest chores.
                rates.PlantTendSpeed;
            var work=task is ComplexFabricator machine?machine.Workable:
                task is PlantablePlot?null:task as Workable;
            // Bottler pickup has a native timer but no attribute converter.
            float rate=task is Bottler?1f:1f+(converter.multiplier*skill+converter.baseValue);
            var light=TUNING.DUPLICANTSTATS.STANDARD.Light;
            if(Grid.IsValidCell(cell) && Grid.LightIntensity[cell]>light.NO_LIGHT &&
                (work==null || !(lightEnabled?.GetValue(work) is bool enabled) || enabled))
                rate+=light.LIGHT_WORK_EFFICIENCY_BONUS;
            if(work!=null)rate+=work.GetTotalEfficiencyBoost();
            return Mathf.Max(rate,work!=null && minimumRate?.GetValue(work) is float floor?floor:.5f);
        }
        void Execute(float dt){
            if(royalTask!=null){WorkRoyal(dt);return;}
            if(supplyList!=null){Supply(dt);return;}
            if(job is ManualDeliveryKG request && !carryingFertilizer){CollectFertilizer(FarmNeed(request,goal));return;}
            if(job is Tinkerable target && seed!=null){DeliverTools(target);return;}
            if(job is PlantablePlot && !CarryingSeed){CollectSeed();return;}
            if(kind==0){
                ReleaseStack();
                cargo.CollectTarget((Pickupable)job);
                ReleaseJob();return;
            }
            if(!working){
                bool atStation=job is TinkerStation || (job is ManualDeliveryKG && job.GetComponent<TinkerStation>()!=null);
                string clip=kind==BionicRules.Cooking && tier==2?"build_loop":atStation || kind==4 || kind==BionicRules.Cooking?"operate_loop":job is Tinkerable || job is ManualDeliveryKG?"fertilize_loop":
                    job is Uprootable?"dig_loop":job is Harvestable?"harvest_loop":actions[kind];
                if(!motion.BeginWork(clip,goal%width<stand%width)){ReleaseJob();return;}
                working=true;
                if(kitchen!=null)kitchen.Start();
                else if(job is ComplexFabricator machine)StartMachine(machine);
                else if(job is TinkerStation){running=job.GetComponent<Operational>();running.SetActive(true);}
            }
            if(!motion.Busy){ReleaseJob();return;}
            bool research=tier==4 && kind==4 && ResearchJob(job);
            float delta=dt*WorkRate(job,research?0:Skill(kind),stand,kitchen!=null);
            if(research)delta*=ResearchRate;
            Earn(dt);battery.Travel(dt);
            if(kitchen!=null){
                if(AdvanceTask(job,delta,kitchen.Duration)){
                    kitchen.Finish();
                    ReleaseJob();
                }else kitchen.Animate(progress);
                return;
            }
            if(job is Deconstructable || job is CompostWorkable){
                var work=(Workable)job;
                if(!ServiceReady(work,stand)){ReleaseJob();return;}
                ShowNativeMeter(work);
                if(!work.WorkTick(null,delta))return;
                if(ServiceReady(work,stand)){
                    var ticket=serviceOrder;
                    work.WorkTimeRemaining=work.GetWorkTime();
                    if(work is Deconstructable){
                        // Same callback as instant deconstruction. The game owns refunds and tile removal.
                        dismantle.Invoke(work,new object[]{null});
                    }else flipSuccess.Invoke(ticket,new object[]{"Bionic compost flip"});
                }
                ReleaseJob();return;
            }
            if(kind==1 || kind==2)ShowNativeMeter((Workable)job);
            if(kind==1){
                ((Diggable)job).WorkTick(null,delta);
                return;
            }
            if(kind==2){
                if(!((Constructable)job).WorkTick(null,delta))return;
                finish.Invoke(job,new object[]{null});
            }else if(job is TinkerStation station){
                if(!AdvanceTask(station,delta,station.GetWorkTime()))return;
                if(CanMakeTools(station,stand)){
                    var task=(Chore)stationJob.GetValue(station);
                    makeTools.Invoke(station,new object[]{null});
                    if(task.IsValid())task.Cancel("Bionic tool production");
                }
            }else if(job is Tinkerable crop){
                if(!AdvanceTask(crop,delta,crop.GetWorkTime()))return;
                FinishTending(crop);
            }else if(kind==3 && job is ManualDeliveryKG delivery){
                if(!AdvanceTask(delivery,delta,2f))return;
                DeliverNutrient(delivery);
                NextDrop(stand);return;
            }else if(kind==3 && job is Uprootable root){
                if(!AdvanceTask(root,delta,root.GetWorkTime()))return;
                if(uprootOrder==null || UprootOrder(root)!=uprootOrder || !UprootReady(root,stand,goal)){
                    ReleaseJob();return;
                }
                // Native OnCompleteWork invokes this virtual method. The plant
                // owns seed drops, plot cleanup and any delayed uproot behaviour.
                var task=uprootOrder;
                root.Uproot();
                if(task.IsValid())task.Cancel("Uprooted by bionic slime");
            }else if(kind==3 && job is Harvestable plant){
                if(!AdvanceTask(plant,delta,plant.GetWorkTime()))return;
                if(!HarvestReady(plant,stand,goal)){ReleaseJob();return;}
                var task=(Chore)harvestTask.GetValue(plant);
                // Harvest fires the native crop/seed events. Retire only the completed order.
                HarvestCrop(plant,Skill(3));
                if(task.IsValid())task.Cancel("Harvested by bionic slime");
            }else if(kind==3){
                if(!AdvanceTask(job,delta,5f))return;
                var single=cargo.TakeForPlot(seed);
                if(single==null){ReleaseJob();return;}
                deposit.Invoke(job,new object[]{single.gameObject});
                NextPlot(stand);return;
            }else{
                var f=(ComplexFabricator)job;
                // GetWorkTime includes machine speed modifiers. Keep native progress
                // in sync if a duplicant resumes an interrupted slime order.
                float duration=f.Workable.GetWorkTime();
                if(duration<0){ReleaseJob();return;}
                f.OrderProgress=duration>0?Mathf.Min(1f,f.OrderProgress+delta/duration):1f;
                f.Workable.WorkTimeRemaining=duration*(1f-f.OrderProgress);
                if(f.OrderProgress<1){
                    ShowTaskMeter(f,f.OrderProgress);
                    return;
                }
                f.CompleteWorkingOrder();
                StopMachine(f,true);
            }
            ReleaseJob();
        }
    }

    // These work orders are issued by state machines, outside the fabricator queue.
    // Bind to a particular native order, so a cancellation cannot finish a new one.
    internal sealed class BionicKitchen
    {
        static readonly ConditionalWeakTable<GameObject,BionicKitchen> orders=new ConditionalWeakTable<GameObject,BionicKitchen>();
        static readonly System.Reflection.MethodInfo succeed=AccessTools.Method(typeof(StandardChoreBase),"Succeed");
        internal readonly Workable Work;
        internal readonly Chore Task;
        readonly Operational power;
        Edible food;
        SpiceGrinder.Option seasoning;
        bool started;
        internal float Duration {get;private set;}

        BionicKitchen(Workable work,Chore task){
            Work=work;Task=task;power=work.GetComponent<Operational>();
        }
        internal static void Register(Chore task){
            if(!(task is StandardChoreBase native) || !(task.target is Workable work))return;
            var key=work.gameObject;
            var order=new BionicKitchen(work,task);
            orders.Remove(key);
            orders.Add(key,order);
            native.onCleanup+=_=>{
                if(orders.TryGetValue(key,out var active) && active==order)orders.Remove(key);
            };
        }
        internal static BionicKitchen Find(GameObject building)=>
            orders.TryGetValue(building,out var order)?order:null;

        internal bool Ready(){
            if(Work==null || Find(Work.gameObject)!=this || !Task.IsValid() || Task.driver!=null ||
                Work.GetWorker()!=null || (power!=null && !power.IsFunctional))return false;
            // A full smoker deliberately disables production while its tray awaits emptying.
            if(Work is FoodSmokerWorkableEmpty){
                var bin=Work.GetComponent<ComplexFabricator>()?.outStorage;
                return bin!=null && !bin.IsEmpty();
            }
            if(power!=null && !power.IsOperational)return false;
            if(Work is KegFinish keg)return keg.ReadyForSlime(Task);
            if(Work is SpiceGrinderWorkable mill){
                var grinder=mill.Grinder;
                if(grinder==null || grinder.SelectedOption==null || grinder.CurrentFood==null)return false;
                if(started)return food==grinder.CurrentFood && seasoning==grinder.SelectedOption;
                return grinder.CanSpice(grinder.CurrentFood.Calories);
            }
            return Work is PartyCakeWorkable;
        }

        internal void Start(){
            started=true;
            Duration=Work.GetWorkTime();
            if(Work is SpiceGrinderWorkable mill){
                food=mill.Grinder.CurrentFood;
                seasoning=mill.Grinder.SelectedOption;
                Duration=food.Calories/1000000f*5f*mill.GetTotalSpeedModifier();
                mill.Grinder.UpdateFoodSymbol();
                power?.SetActive(true);
            }else if(Work is KegFinish keg)keg.StartSlimeVent();
            else if(Work is PartyCakeWorkable && Work.WorkTimeRemaining>0)
                Duration=Mathf.Min(Duration,Work.WorkTimeRemaining);
        }
        internal void Animate(float elapsed){
            if(!(Work is PartyCakeWorkable) || Duration<=0)return;
            Work.WorkTimeRemaining=Duration-elapsed;
            Work.GetComponent<KBatchedAnimController>()?.SetPositionPercent(Work.GetPercentComplete());
        }
        internal void Finish(){
            if(!Ready())return;
            if(Work is SpiceGrinderWorkable mill){
                if(!mill.Grinder.CanSpice(food.Calories))return;
                mill.Grinder.SpiceFood();
            }else if(Work is KegFinish keg)keg.FinishForSlime(Task);
            else if(Work is PartyCakeWorkable)Work.WorkTimeRemaining=Work.GetWorkTime();
            // Native success runs the smoker's drop callback and advances one cake tier.
            // SpiceFood can already have retired the order during its state transition.
            if(Task.IsValid())succeed.Invoke(Task,new object[]{"Bionic cooking"});
        }
        internal void Stop(){
            if(!started || Work==null)return;
            started=false;
            if(Work is KegFinish keg && Work.GetWorker()==null)keg.StopSlimeVent();
            if(Work is SpiceGrinderWorkable && power!=null && Work.GetWorker()==null)power.SetActive(false);
            food=null;seasoning=null;
        }
    }

}
