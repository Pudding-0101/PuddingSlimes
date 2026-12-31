using System;
using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // A non-minion WorkerBase for the station's real start/tick/stop callbacks.
    // No fake ChoreDriver or Duplicant, and no second copy of a station inventory.
    public sealed class RoyalOperator : WorkerBase
    {
        StartWorkInfo info;
        State state;
        internal Pickupable pumped;
        public override bool UsesMultiTool()=>false;
        public override bool IsFetchDrone()=>false;
        public override KBatchedAnimController GetAnimController()=>GetComponent<KBatchedAnimController>();
        public override State GetState()=>state;
        public override StartWorkInfo GetStartWorkInfo()=>info;
        public override Workable GetWorkable()=>info?.workable;
        public override Attributes GetAttributes()=>GetComponent<Modifiers>()==null?null:gameObject.GetAttributes();
        public override AttributeConverterInstance GetAttributeConverter(string id)=>null;
        public override Guid OfferStatusItem(StatusItem item,object data=null)=>Guid.Empty;
        public override void RevokeStatusItem(Guid id){}
        public override void SetWorkCompleteData(object data){pumped=data as Pickupable;}
        public override bool InstantlyFinish()=>false;

        // Only bypass the breathing hookup on enclosed scopes for this mechanical worker.
        // The telescope still owns visibility, selection and all discovery events.
        void Callback(Workable site,System.Action action){
            var scope=site.GetSMI<ClusterTelescope.Instance>();
            bool save=scope!=null && scope.providesOxygen;
            if(save)scope.providesOxygen=false;
            try{action();}finally{if(save)scope.providesOxygen=true;}
        }
        public override void StartWork(StartWorkInfo start){
            if(info!=null || start?.workable==null || start.workable.GetWorker()!=null)return;
            info=start;state=State.Working;pumped=null;
            Callback(start.workable,()=>start.workable.StartWork(this));
        }
        public override void StopWork()=>Stop(true);
        void Stop(bool abort){
            var w=GetWorkable();
            if(info==null || state==State.Idle)return;
            state=State.Idle;
            try{
                if(w!=null && w.GetWorker()==this)Callback(w,()=>w.StopWork(this,abort));
            }finally{
                info=null;
                // The pump inserts a real liquid chunk in the worker's first storage.
                // Never leave it in a chip socket or take mass from the virtual source.
                if(pumped!=null && pumped.storage!=null && pumped.storage.gameObject==gameObject)
                    pumped.storage.Drop(pumped.gameObject);
            }
        }
        public override WorkResult Work(float dt){
            var w=GetWorkable();
            if(w==null || w.GetWorker()!=this || state!=State.Working)return WorkResult.Failed;
            bool done=w.WorkTick(this,dt);
            if(w==null || w.GetWorker()!=this || state!=State.Working)return WorkResult.Failed;
            if(!done)return WorkResult.InProgress;
            state=State.Completing;
            w.OnPendingCompleteWork(this);
            if(w!=null && w.GetWorker()==this)w.CompleteWork(this);
            Stop(false);
            return WorkResult.Success;
        }
        protected override void OnCleanUp(){StopWork();base.OnCleanUp();}
    }

    // The base-game telescope assumes a Duplicant thermal component in its UI callback.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(Telescope),"OnWorkableEvent")]
    static class MechanicalScope {
        static bool Prefix(Telescope __instance,Workable.WorkableEvent ev){
            if(!(__instance.GetWorker() is RoyalOperator))return true;
            if(ev==Workable.WorkableEvent.WorkStarted || ev==Workable.WorkableEvent.WorkStopped)
                __instance.GetComponent<KSelectable>().ToggleStatusItem(Db.Get().BuildingStatusItems.TelescopeWorking,
                    ev==Workable.WorkableEvent.WorkStarted,__instance);
            return false;
        }
    }

    public sealed partial class BionicLeash
    {
        static readonly HashSet<string> royalMachines=new HashSet<string>{
            "PuddingBasicChemicalStation","PuddingAdvancedChemicalStation","ChemicalRefinery",
            "Apothecary","AdvancedApothecary","OrbitalResearchCenter","ClothingAlterationStation",
            "GenericFabricator",BionicParts.Bench,BionicParts.Assembly,BionicParts.Ruin
        };
        static readonly HashSet<string> scienceJobs=new HashSet<string>{
            "ResearchCenter","NuclearResearchCenterWorkable","RoyalLab","Telescope",
            "ClusterTelescopeWorkable","ClusterTelescopeIdentifyMeteorWorkable",
            "ArtifactAnalysisStationWorkable","GeneticAnalysisStationWorkable",
            "GeoTunerWorkable","GeoTunerSwitchGeyserWorkable","MissionControlWorkable",
            "MissionControlClusterWorkable","Studyable","POITechItemUnlockWorkable",
            "FossilExcavationWorkable","FossilMineWorkable","MajorDigSiteWorkable","MinorDigSiteWorkable"
        };
        static readonly HashSet<string> industrialJobs=new HashSet<string>{
            "CrystalHarvest","OilRefinery","OilWellCap","IceKettleWorkable","CompostWorkable",
            "FoodDehydratorWorkableEmpty","EmptyConduitWorkable","EmptySolidConduitWorkable",
            "EmptyMilkSeparatorWorkable"
        };
        [Serialize] int researchRank=3;
        readonly Dictionary<Workable,Chore> royalTasks=new Dictionary<Workable,Chore>();
        Chore royalTask;
        LiquidPumpingStation pump;
        void StopRoyal(){
            if(royalTask!=null){royalTask=null;GetComponent<RoyalOperator>()?.StopWork();}
        }
        void StopPump(){
            if(ReferenceEquals(pump,null))return;
            claimed.Remove(pump);pump=null;GetComponent<RoyalOperator>()?.StopWork();
        }
        bool PumpReady(LiquidPumpingStation well,Pickupable p,int at){
            if(tier!=4 || well==null || !well.isActiveAndEnabled || !well.gameObject.HasTag(GameTags.Operational) ||
                !p.gameObject.HasTag(GameTags.LiquidSource) || p.storage==null || p.storage.gameObject!=well.gameObject)return false;
            if(well==pump && !interruptScan && working)return well.GetWorker()==GetComponent<RoyalOperator>();
            return (well==pump || !claimed.Contains(well)) && at==Grid.PosToCell(well)+width;
        }
        void IndexPump(GameObject obj,int cell){
            if(obj==null || Grid.PosToCell(obj)!=cell || !obj.TryGetComponent<LiquidPumpingStation>(out var well) ||
                claimed.Contains(well) || !obj.TryGetComponent<Storage>(out var store))return;
            int at=cell+width;
            if(distance.ContainsKey(at)){
                foreach(var item in store.items)if(item!=null && item.TryGetComponent<Pickupable>(out var p) &&
                    p.targetWorkable==well && PumpReady(well,p,at))IndexStack(p,at);
            }
        }
        bool DrawLiquid(float dt){
            var driver=GetComponent<RoyalOperator>();
            if(!working){
                if(!motion.BeginWork("operate_loop",false)){ReleaseJob();return false;}
                working=true;
                driver.StartWork(new Pickupable.PickupableStartWorkInfo(seed,reservedKg,null));
            }
            Earn(dt);battery.Travel(dt);
            var result=driver.Work(dt);
            if(result==WorkerBase.WorkResult.InProgress)return false;
            var bottle=driver.pumped;
            if(result!=WorkerBase.WorkResult.Success || bottle==null){ReleaseJob();return false;}
            motion.StopAction(battery.CanAnimate);working=false;
            ReleaseStack();claimed.Remove(seed);seed=bottle;claimed.Add(seed);
            return true;
        }
        static readonly System.Reflection.MethodInfo succeed=AccessTools.Method(typeof(StandardChoreBase),"Succeed");
        static readonly System.Reflection.FieldInfo endCallback=AccessTools.Field(typeof(StandardChoreBase),"onEnd");
        static bool ResearchJob(Component site)=>site!=null && (site is IResearchCenter || scienceJobs.Contains(site.GetType().Name) ||
            site is ComplexFabricator && site.gameObject.PrefabID()=="OrbitalResearchCenter");
        internal static bool RoyalMachineId(string id)=>royalMachines.Contains(id);
        bool RoyalMachine(ComplexFabricator f){
            if(tier!=4 || f==null || f.Workable==null || f.HasWorker || !f.duplicantOperated ||
                !RoyalMachineId(f.gameObject.PrefabID().Name) || f.Workable.GetWorker()!=null)return false;
            if(f.gameObject.PrefabID()=="OrbitalResearchCenter" && researchRank==0)return false;
            return f.TryGetComponent<Operational>(out var op) && op.IsOperational;
        }
        bool RoyalReady(Workable work,Chore task){
            if(work==null || task==null || !task.IsValid() || task.driver!=null || task.isComplete ||
                !work.gameObject.activeInHierarchy || work.gameObject.HasTag(GameTags.Entombed) ||
                (work.GetWorker()!=null && work.GetWorker()!=GetComponent<RoyalOperator>()))return false;
            if(work.TryGetComponent<Operational>(out var op) && !op.IsOperational)return false;
            if(work.TryGetComponent<Deconstructable>(out var d) && d.IsMarkedForDeconstruction())return false;
            if(work is Telescope && (!SpacecraftManager.instance.HasAnalysisTarget() || work.GetComponent<Storage>().FindFirstWithMass(GameTags.Oxygen)==null))return false;
            if(work is ResearchCenter || work is NuclearResearchCenterWorkable || work is RoyalLab){
                var current=Research.Instance.GetActiveResearch();
                if(current==null)return false;
                string point=work is IResearchCenter center?center.GetResearchType():"nuclear";
                if(!current.tech.costsByResearchTypeID.TryGetValue(point,out float cost))return false;
                current.progressInventory.PointsByTypeID.TryGetValue(point,out float paid);
                if(paid>=cost)return false;
            }
            return true;
        }
        void PlanRoyal(){
            royalTasks.Clear();
            if(tier!=4 || GlobalChoreProvider.Instance==null ||
                !GlobalChoreProvider.Instance.choreWorldMap.TryGetValue(gameObject.GetMyParentWorldId(),out var chores))return;
            foreach(var task in chores){
                if(task==null || task.driver!=null || task.target==null || !(task is StandardChoreBase) ||
                    !(task.GetType().IsGenericType && task.GetType().GetGenericTypeDefinition()==typeof(WorkChore<>)))continue;
                Workable w=null;
                foreach(var pre in task.GetPreconditions())
                    if(pre.data is Workable site && pre.condition.id==ChorePreconditions.instance.CanMoveTo.id){w=site;break;}
                if(w==null || claimed.Contains(w))continue;
                bool research=ResearchJob(w);
                int rank=research?researchRank:weights[4];
                if(rank==0 || (!research && !industrialJobs.Contains(w.GetType().Name)))continue;
                int cell=Grid.PosToCell(w);
                if(!Grid.IsValidCell(cell) || Grid.WorldIdx[cell]!=world || !Inside(cell) || !RoyalReady(w,task))continue;
                var offsets=w.GetOffsets();
                int count=offsets?.Count??0;
                for(int i=0;i<Math.Max(1,count);i++){
                    int at=count==0?cell:cell+offsets[i].x+offsets[i].y*width;
                    if(!distance.TryGetValue(at,out int steps) || !AtOffset(w,at))continue;
                    var score=BionicSchedule.Score(task,rank,steps);
                    if(!Contender(score))continue;
                    choice=new Candidate{score=score,category=4,target=w,at=at,tile=cell,sourceAt=-1};
                    royalTasks[w]=task;
                }
            }
        }
        void WorkRoyal(float dt){
            var w=(Workable)job;
            var worker=GetComponent<RoyalOperator>();
            if(!working){
                if(!motion.BeginWork("operate_loop",goal%width<stand%width)){ReleaseJob();return;}
                working=true;
                worker.StartWork(new WorkerBase.StartWorkInfo(w));
            }
            if(!motion.Busy || w==null || w.GetWorker()!=worker){ReleaseJob();return;}
            float rate=ResearchJob(w)?ResearchRate:1f;
            var task=royalTask;
            var result=worker.Work(dt*rate*w.GetEfficiencyMultiplier(worker));
            Earn(dt);battery.Travel(dt);
            if(result==WorkerBase.WorkResult.InProgress)return;
            if(result==WorkerBase.WorkResult.Success && task.IsValid() && task.driver==null){
                var end=endCallback.GetValue(task) as Action<Chore>;
                succeed.Invoke(task,new object[]{"Royal bionic work complete"});
                // StandardChoreBase only invokes its onEnd for a native ChoreDriver.
                end?.Invoke(task);
            }
            ReleaseJob();
        }
    }
}
