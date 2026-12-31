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
        internal bool Qualified=>GetComponent<BionicLeash>().Level>=5 && GetComponent<BionicLeash>().Skill(4)>=20;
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
            base.OnSpawn();fleet.Add(this);Subscribe((int)GameHashes.RefreshUserMenu,Menu);
        }
        protected override void OnCleanUp(){ClearSeat();fleet.Remove(this);base.OnCleanUp();}
        internal void StandDown(){
            if(seated && GetComponent<RoyalOperator>() is RoyalOperator op && op.GetWorkable() is RocketControlStationIdleWorkable)op.StopWork();
            if(seated && Ship!=null && Ship.ModuleInterface.GetPassengerModule()?.GetDupePilot()==null){
                Ship.AutoPilotMultiplier=.5f;Ship.PilotSkillMultiplier=1;
            }
            seated=false;
        }
        internal void ClearSeat(){StandDown();console=null;leaving=boarded=false;}
        void Button(string label,System.Action click,string tip){
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_power",label,click,tooltipText:tip),2f);
        }
        void Menu(object data){
            var leash=GetComponent<BionicLeash>();
            leash.ScienceMenu();
            if(Seat!=null){
                if(Ship==null || Ship.Status==Clustercraft.CraftStatus.Grounded || Ship.Status==Clustercraft.CraftStatus.InFlight && !Ship.IsFlightInProgress())
                    Button(Pick("解除驾驶","End pilot duty"),()=>{if(Ship!=null && Ship.Status!=Clustercraft.CraftStatus.Grounded)boarded=false;leaving=true;},Pick("从原舱门下船。","Return through the boarding hatch."));
                return;
            }
            if(!DlcManager.FeatureClusterSpaceEnabled())return;
            foreach(var station in UnityEngine.Object.FindObjectsByType<RocketControlStation>(FindObjectsSortMode.None)){
                var craft=Craft(station);
                if(craft==null || Assigned(craft)!=null || craft.ModuleInterface.GetRobotPilotModule()!=null)continue;
                var cabin=craft.ModuleInterface.GetPassengerModule();
                if(cabin==null || cabin.GetDupePilot()!=null || !cabin.GetComponent<ClustercraftExteriorDoor>().HasTargetWorld())continue;
                if(gameObject.GetMyWorldId()!=station.gameObject.GetMyWorldId() &&
                    (craft.Status!=Clustercraft.CraftStatus.Grounded || cabin.gameObject.GetMyWorldId()!=gameObject.GetMyWorldId() ||
                    !leash.InReach(cabin.GetComponent<NavTeleporter>().GetCell())))continue;
                Button((Qualified?Pick("驾驶 · ","Pilot · "):Pick("需等级 5、机械 20 · ","Requires Lv 5, Machinery 20 · "))+craft.gameObject.GetProperName(),()=>{
                    if(!Qualified || station==null || GetComponent<BionicLeash>().PoweredOff || Assigned(craft)!=null || GetComponent<BionicCargo>().Loaded ||
                        GetComponent<BionicMotion>().Moving || !GetComponent<BionicCharge>().HasEnergy)return;
                    leash.TakeCommand();console=new Ref<KPrefabID>(station.GetComponent<KPrefabID>());
                },Pick("空载登舰。发射预留 24 千焦，每格及起降各耗 6 千焦。","Board empty. Reserve 24 kJ plus 6 kJ per hex, launch and landing."));
            }
        }
    }

    public sealed partial class BionicLeash {
        internal void ScienceMenu(){
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_research",
                Pick("研究优先级 · ","Research priority · ")+researchRank,()=>researchRank=(researchRank+1)%6,
                tooltipText:Pick("0 停用，5 最高。","0 disables research, 5 is highest.")),2f);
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
            ship.AutoPilotMultiplier=1f;ship.PilotSkillMultiplier=1f;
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
            __instance.pilotSpeedMult=1f;return false;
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
