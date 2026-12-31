using HarmonyLib;
using KSerialization;
using UnityEngine;
using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed partial class BionicCharge {
        internal float FlightEnergy=>joules;
        internal void FlyHex(){joules=Mathf.Max(0,joules-6000);UpdateFace();}
    }

    public sealed class RoyalPilot : KMonoBehaviour,ISaveLoadable {
        [Serialize] Ref<KPrefabID> console;
        [Serialize] internal bool leaving;
        [Serialize] internal bool boarded;
        internal bool seated;
        internal RocketControlStation Seat=>console?.Get()?.GetComponent<RocketControlStation>();
        static readonly List<RoyalPilot> fleet=new List<RoyalPilot>();
        static Clustercraft Craft(Component c)=>c==null?null:ClusterManager.Instance.GetWorld(c.gameObject.GetMyWorldId())?.GetComponent<Clustercraft>();
        internal Clustercraft Ship=>Craft(Seat);
        internal static RoyalPilot Assigned(Clustercraft craft){
            if(craft!=null)foreach(var p in fleet)if(p!=null && p.Ship==craft)return p;
            return null;
        }
        internal static bool CanPilot(int level,int machinery)=>level>=5 && machinery>=20;
        internal bool Qualified=>CanPilot(GetComponent<BionicLeash>().Level,GetComponent<BionicLeash>().Skill(4));
        internal bool Ready{
            get{
                var ship=Ship;
                if(!seated || leaving || !Qualified || ship==null || !GetComponent<BionicCharge>().CanAnimate || gameObject.HasTag(GameTags.Stored) ||
                    Grid.PosToCell(Seat)!=Grid.PosToCell(this) || !Seat.GetComponent<Operational>().IsOperational ||
                    ship.ModuleInterface.GetRobotPilotModule()!=null || ship.ModuleInterface.GetPassengerModule()?.GetDupePilot()!=null)return false;
                int nodes=ship.GetComponent<ClusterTraveler>()?.RemainingTravelNodes()??0;
                return GetComponent<BionicCharge>().FlightEnergy>=(ship.Status==Clustercraft.CraftStatus.Grounded?
                    24000f+6000f*(nodes+2):6000f);
            }
        }
        protected override void OnSpawn(){
            base.OnSpawn();fleet.Add(this);
        }
        protected override void OnCleanUp(){ClearSeat();fleet.Remove(this);base.OnCleanUp();}
        internal void StandDown(){
            if(seated && GetComponent<RoyalOperator>() is RoyalOperator op && op.GetWorkable() is RocketControlStationIdleWorkable)op.StopWork();
            if(seated && Ship!=null && Ship.ModuleInterface.GetPassengerModule()?.GetDupePilot()==null){
                Ship.AutoPilotMultiplier=.5f;Ship.PilotSkillMultiplier=1;
                var state=Seat.GetSMI<RocketControlStation.StatesInstance>();
                if(state!=null)state.pilotSpeedMult=1f;
            }
            seated=false;
        }
        internal void ClearSeat(){StandDown();console=null;leaving=boarded=false;}
        internal bool CanEnd=>Seat!=null && !leaving && (Ship==null ||
            Ship.Status==Clustercraft.CraftStatus.Grounded ||
            Ship.Status==Clustercraft.CraftStatus.InFlight && !Ship.IsFlightInProgress());
        bool Available(RocketControlStation station){
            if(station==null || !DlcManager.FeatureClusterSpaceEnabled())return false;
            var craft=Craft(station);
            if(craft==null || Assigned(craft)!=null || craft.ModuleInterface.GetRobotPilotModule()!=null)return false;
            var cabin=craft.ModuleInterface.GetPassengerModule();
            if(cabin==null || cabin.GetDupePilot()!=null || cabin.GetComponent<ClustercraftExteriorDoor>()?.HasTargetWorld()!=true)return false;
            if(gameObject.GetMyWorldId()==station.gameObject.GetMyWorldId())return true;
            var door=cabin.GetComponent<NavTeleporter>();
            return craft.Status==Clustercraft.CraftStatus.Grounded && cabin.gameObject.GetMyWorldId()==gameObject.GetMyWorldId() &&
                door!=null && GetComponent<BionicLeash>().InReach(door.GetCell());
        }
        internal RocketControlStation NextStation(RocketControlStation current){
            if(Seat!=null || !DlcManager.FeatureClusterSpaceEnabled())return null;
            RocketControlStation first=null;
            bool next=false;
            foreach(var station in UnityEngine.Object.FindObjectsByType<RocketControlStation>(FindObjectsSortMode.InstanceID)){
                if(!Available(station))continue;
                if(next)return station;
                if(first==null)first=station;
                if(station==current)next=true;
            }
            return first;
        }
        internal string StationName(RocketControlStation station)=>Craft(station)?.gameObject.GetProperName();
        internal bool CanBoard=>Qualified && !GetComponent<BionicLeash>().PoweredOff && !GetComponent<BionicCargo>().Loaded &&
            !GetComponent<BionicMotion>().Moving && GetComponent<BionicCharge>().HasEnergy;
        internal void PilotCommand(RocketControlStation station){
            if(Seat!=null){
                if(!CanEnd)return;
                if(Ship!=null && Ship.Status!=Clustercraft.CraftStatus.Grounded)boarded=false;
                leaving=true;
                return;
            }
            if(!CanBoard || !Available(station))return;
            GetComponent<BionicLeash>().TakeCommand();
            console=new Ref<KPrefabID>(station.GetComponent<KPrefabID>());
        }
    }

    public sealed partial class BionicLeash {
        internal int ResearchRank=>researchRank;
        internal void ShiftResearch(int delta){
            if(tier!=4)return;
            researchRank=BionicSchedule.Shift(researchRank,delta);
            replan=true;pause=0;
        }
        internal void TakeCommand(){
            if(BlockWork || battery.Stranded)Clear();
            ReleaseJob();Home?.LeaveLine(this);Home?.ReleaseForDismantle(GetComponent<BionicSlots>());
            battery.InDockQueue=false;battery.WaitingForRoom=false;returning=false;battery.Travel(0,true);
        }
        bool piloting=>tier==4 && GetComponent<RoyalPilot>()?.Seat!=null;
        bool PilotTick(float dt){
            var p=GetComponent<RoyalPilot>();
            if(p==null)return false;
            var ship=p.Ship;
            var cabin=ship?.ModuleInterface.GetPassengerModule();
            if(cabin==null || p.Seat==null || p.leaving && !p.boarded){
                if(p.seated || p.boarded || p.leaving || p.Seat!=null){motion.StopAction(battery.CanAnimate);p.ClearSeat();ResetPath();}
                return false;
            }
            bool inside=gameObject.GetMyWorldId()==p.Seat.gameObject.GetMyWorldId();
            int c=Grid.PosToCell(this);
            if(!battery.CanAnimate || PoweredOff || !p.Qualified || cabin.GetDupePilot()!=null ||
                ship.ModuleInterface.GetRobotPilotModule()!=null){
                if(p.seated)motion.StopAction(battery.CanAnimate);
                p.ClearSeat();ResetPath();return false;
            }
            var hatch=cabin.GetComponent<ClustercraftExteriorDoor>();
            if(hatch==null || !hatch.HasTargetWorld()){p.ClearSeat();return false;}
            int outside=cabin.GetComponent<NavTeleporter>().GetCell();
            int entry=hatch.TargetCell();
            int target=inside?(p.leaving?entry:Grid.PosToCell(p.Seat)):outside;
            if(!Grid.IsValidCell(target) || Grid.WorldIdx[target]!=Grid.WorldIdx[c]){p.ClearSeat();return false;}
            if(c!=target || p.leaving){
                if(p.seated){motion.StopAction(true);p.StandDown();}
                if(c!=target){
                    anchor=inside?Grid.PosToCell(p.Seat):Home==null?outside:Grid.PosToCell(Home);
                    world=Grid.WorldIdx[c];
                    if(path.Count==0 || !CanLand(c,path.Peek())){
                        Explore(c);
                        if(!parent.ContainsKey(target)){p.ClearSeat();ResetPath();return false;}
                        Route(target);
                    }
                    motion.BeginStep(c,path.Peek(),false);return true;
                }
                int exit=inside?outside:entry;
                if(ship.Status!=Clustercraft.CraftStatus.Grounded || !Grid.IsValidCell(exit) || Grid.Solid[exit] ||
                    !Grid.IsValidCell(entry) || !Grid.IsValidCell(outside)){p.ClearSeat();return false;}
                ResetPath();ReleaseDoors(-1);
                transform.SetPosition(Grid.CellToPosCBC(exit,Grid.SceneLayer.Creatures));
                p.boarded=!inside;
                if(inside)p.ClearSeat();
                return true;
            }
            if(!p.seated && (motion.Busy || !motion.BeginWork("operate_loop",false)))return true;
            if(p.seated && !motion.Busy && !motion.BeginWork("operate_loop",false)){p.ClearSeat();return false;}
            p.seated=true;
            if(!p.Ready){
                p.StandDown();motion.StopAction(true);
                if(p.boarded && ship.Status==Clustercraft.CraftStatus.Grounded){p.leaving=true;return true;}
                p.ClearSeat();return false;
            }
            float speed=PilotRate;
            ship.AutoPilotMultiplier=1f;ship.PilotSkillMultiplier=speed;
            var state=p.Seat.GetSMI<RocketControlStation.StatesInstance>();
            if(state!=null)state.pilotSpeedMult=speed;
            var driver=GetComponent<RoyalOperator>();
            if(ship.LaunchRequested && ship.Status==Clustercraft.CraftStatus.Grounded && ship.CheckReadyToLaunch()){
                var launch=p.Seat.GetComponent<RocketControlStationLaunchWorkable>();
                if(launch!=null && launch.GetWorker()==null){
                    driver.StartWork(new WorkerBase.StartWorkInfo(launch));
                    driver.StopWork();
                }
            }
            if(ship.IsFlightInProgress()){
                var helm=p.Seat.GetComponent<RocketControlStationIdleWorkable>();
                if(helm!=null && helm.GetWorker()==null)driver.StartWork(new WorkerBase.StartWorkInfo(helm));
                if(helm!=null && helm.GetWorker()==driver){driver.Work(dt);Earn(dt);}
            }else if(driver.GetWorkable() is RocketControlStationIdleWorkable)driver.StopWork();
            return true;
        }
    }
    [HarmonyPatch(typeof(RocketControlStation.StatesInstance),"SetPilotSpeedMult")]
    static class RoyalHelmSpeed {
        static bool Prefix(RocketControlStation.StatesInstance __instance,WorkerBase pilot){
            if(!(pilot is RoyalOperator))return true;
            __instance.pilotSpeedMult=pilot.GetComponent<BionicLeash>().PilotRate;return false;
        }
    }
    [HarmonyPatch(typeof(PassengerRocketModule),"CheckPilotBoarded")]
    static class RoyalBoarding {
        static void Postfix(PassengerRocketModule __instance,ref bool __result){
            if(__result)return;
            var ship=__instance.GetComponent<RocketModuleCluster>().CraftInterface.GetComponent<Clustercraft>();
            var pilot=RoyalPilot.Assigned(ship);
            if(pilot!=null && pilot.Ready && ship.ModuleInterface.GetPassengerModule()==__instance)__result=true;
        }
    }
    [HarmonyPatch(typeof(Clustercraft),"BurnFuelForTravel")]
    static class RoyalFlightCost {
        static void Postfix(Clustercraft __instance){
            var p=RoyalPilot.Assigned(__instance);
            if(p!=null && p.seated)p.GetComponent<BionicCharge>().FlyHex();
        }
    }
}
