// Test-only mod, never included in the distributable. No code runs without
// the opt-in variables from run_runtime.py. Clean menu tests never load it.
using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Klei.CustomSettings;

namespace SlimeCI {
    public sealed class Bootstrap : KMod.UserMod2 {
        public override void OnLoad(Harmony harmony) {
            var mode=Environment.GetEnvironmentVariable("SLIME_CI_MODE");
            if (mode=="new" || mode=="load") harmony.PatchAll(typeof(Bootstrap).Assembly);
        }
    }

    [HarmonyPatch(typeof(MainMenu),"OnSpawn")]
    static class MenuHook {
        static bool started;
        static void Postfix() {
            if(started)return;
            started=true;
            var host=new GameObject("Slime smoke test");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<Smoke>();
        }
    }

    public sealed class Smoke : MonoBehaviour {
        string mode;
        float after;
        int step;
        void Start() {
            mode=Environment.GetEnvironmentVariable("SLIME_CI_MODE");
            Mark("menu",6);
        }
        void Mark(string message,float seconds=1.5f) {
            UnityEngine.Debug.Log("[SlimeCI] "+message);
            after=Time.realtimeSinceStartup+seconds;
        }
        bool InvokeOn<T>(string method, params object[] args) where T : Component {
            var instance=UnityEngine.Object.FindFirstObjectByType<T>();
            if(!instance)return false;
            AccessTools.Method(typeof(T),method).Invoke(instance,args);
            Mark(method);
            return true;
        }
        // Each building gets one native menu and codex owner. Extra tabs are display shortcuts.
        static void CheckPlanOwners() {
            const string reactor="PuddingAlgaeReactor";
            var ids=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var plan in TUNING.BUILDINGS.PLANORDER)
                foreach(var row in plan.buildingAndSubcategoryData) {
                    string id=row.Key;
                    if(string.IsNullOrEmpty(id) || !id.StartsWith("Pudding",StringComparison.Ordinal))continue;
                    if(!ids.Add(id))throw new InvalidOperationException("Duplicate native building entry "+id);
                    if(id==reactor && plan.category!=new HashedString("Oxygen"))
                        throw new InvalidOperationException("Wrong photobioreactor owner");
                }
            if(!ids.Contains(reactor))throw new InvalidOperationException("Missing photobioreactor");
            UnityEngine.Debug.Log("[SlimeCI] Unique building owners="+ids.Count+" photobioreactor=Oxygen");
        }
        void Update() {
            if(Time.realtimeSinceStartup < after)return;
            try {
                if(step==0 && mode=="load") {
                    var save=Environment.GetEnvironmentVariable("SLIME_CI_FIXTURE");
                    if(!File.Exists(save) || Path.GetFileName(save)!="SlimeCI-copy.sav")
                        throw new InvalidOperationException("Expected an isolated fixture copy");
                    SaveLoader.SetActiveSaveFilePath(save);
                    Time.timeScale=1f;
                    SaveLoader.LoadScene();
                    step=4;
                    Mark("loading copy");
                } else if(step==0 && mode=="new") {
                    SaveLoader.SetCloudSavesDefault(false);
                    if(InvokeOn<MainMenu>("NewGame"))step++;
                } else if(step==1 && InvokeOn<ModeSelectScreen>("OnClickSurvival"))step++;
                else if(step==2 && InvokeOn<ClusterCategorySelectionScreen>("OnClickOption",ProcGen.ClusterLayout.ClusterCategory.SpacedOutStyle))step++;
                else if(step==3 && UnityEngine.Object.FindFirstObjectByType<ColonyDestinationSelectScreen>()) {
                    var settings=CustomGameSettings.Instance;
                    settings.SetQualitySetting(CustomGameSettingConfigs.ClusterLayout,"expansion1::clusters/SandstoneStartCluster");
                    settings.SetQualitySetting(CustomGameSettingConfigs.WorldgenSeed,"1197810186");
                    if(InvokeOn<ColonyDestinationSelectScreen>("LaunchClicked"))step++;
                } else if(step==4 && Game.Instance && SaveLoader.Instance && Grid.CellCount>0 &&
                          (mode=="load" || SaveLoader.Instance.Cluster!=null) && ClusterManager.Instance &&
                          ClusterManager.Instance.WorldContainers.Count>0) {
                    if(SaveLoader.Instance.loadedFromSave!=(mode=="load"))
                        throw new InvalidOperationException("Wrong world source");
                    if(mode=="new" && !UnityEngine.Object.FindFirstObjectByType<MinionSelectScreen>())return;
                    if(mode=="load" && Components.LiveMinionIdentities.Count==0)return;
                    step++;
                    Mark("world present",8);
                } else if(step==5) {
                    if(!Game.Instance || !SaveLoader.Instance || Grid.CellCount<=0 ||
                       !ClusterManager.Instance || ClusterManager.Instance.WorldContainers.Count==0)
                        throw new InvalidOperationException("World unloaded");
                    CheckPlanOwners();
                    if(mode=="load")BionicAndCellarChecks.Run();
                    Mark("PASS "+mode+" cells="+Grid.CellCount+" worlds="+ClusterManager.Instance.WorldContainers.Count);
                    enabled=false;
                }
            } catch(Exception e) {
                UnityEngine.Debug.LogError("[SlimeCI] FAIL "+e);
                enabled=false;
            }
        }
    }

    static class BionicAndCellarChecks {
        const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
        static void Need(bool pass,string why) {
            if(!pass)throw new InvalidOperationException("Feedback check: "+why);
        }
        static void Evidence(string message) => UnityEngine.Debug.Log("[SlimeFeedback] "+message);

        static void Cost(string id,float wood,float metal) {
            BuildingDef def=Assets.GetBuildingDef(id);
            Need(def!=null,id+" missing");
            string[] tags=def.MaterialCategory;
            float[] cost=def.Mass;
            Need(tags!=null && tags.Length==2 && tags[0]==GameTags.BuildingWood.ToString() && tags[1]=="RefinedMetal",
                 id+" expected BuildingWood / RefinedMetal, received "+(tags==null?"null":string.Join("/",tags)));
            Need(cost!=null && cost.Length==2 && cost[0]==wood && cost[1]==metal,id+" wrong ingredient masses");
            Evidence(id+" "+tags[0]+"="+cost[0]+"kg "+tags[1]+"="+cost[1]+"kg");
        }
        static void MatchWood(string id,bool accepted) {
            var e=ElementLoader.FindElementByTag(new Tag(id));
            Need(e!=null && e.IsSolid && e.HasTag(GameTags.BuildingWood)==accepted,id+" wood tag mismatch");
            Evidence(id+" BuildingWood="+accepted);
        }
        static void Callback(Type t,string field,Type owner,string name,Type arg) {
            var callback=t.GetField(field,Flags)?.GetValue(null) as MethodInfo;
            Need(callback!=null && callback.DeclaringType==owner && callback.Name==name &&
                 !callback.IsStatic && callback.ReturnType==typeof(void) && callback.GetParameters().Length==1 &&
                 callback.GetParameters()[0].ParameterType==arg,field+" binding mismatch");
            Evidence(field+" "+owner.Name+"."+name+"("+arg.Name+")");
        }
        internal static void Run() {
            Cost("PuddingFermentationKeg",150,50);
            Cost("PuddingWineCask",100,25);
            Cost("PuddingTavern",50,25);
            MatchWood("WoodLog",true);
            MatchWood("FabricatedWood",true);
            MatchWood("PalmWood",true);
            MatchWood("SandStone",false);

            var frame=Assets.GetPrefab(new Tag("PuddingBionicIII"));
            Need(frame!=null,"BionicIII missing");
            var leash=frame.GetComponent("BionicLeash");
            Need(leash!=null,"missing chassis BionicLeash");
            var t=leash.GetType();
            var screen=t.Assembly.GetType("Pudding.Slimes.BionicSkillScreen",true);
            var rank=screen.GetMethod("ChipRank",Flags);
            Need(rank!=null && screen.GetMethod("ChangeChipPriority",Flags)!=null,"priority controls missing");
            int checks=0;
            for(int current=1;current<=9;current++)
                for(int delta=-1;delta<=1;delta++){
                    int value=(int)rank.Invoke(null,new object[]{current,delta});
                    Need(value==Math.Min(9,Math.Max(1,current+delta)),"ChipRank "+current+"/"+delta);
                    checks++;
                }
            foreach(string tier in new[]{"I","II","III","IV"}) {
                var prefab=Assets.GetPrefab(new Tag("PuddingBionic"+tier));
                Need(prefab!=null && prefab.GetComponent(t)!=null,"chassis "+tier);
                var priority=prefab.GetComponent<Prioritizable>();
                Need(priority!=null && priority.GetMasterPriority().priority_value==5 && priority.IsPrioritizable(),"chassis priority "+tier);
                Evidence("Chassis "+tier+" prefab priority="+priority.GetMasterPriority().priority_value);
            }
            Evidence("ChipRank checks="+checks+" at 1..9, steps -1/0/+1");
            Callback(t,"dismantle",typeof(Deconstructable),"OnCompleteWork",typeof(WorkerBase));
            Callback(t,"flipSuccess",typeof(StandardChoreBase),"Succeed",typeof(string));
            Need(t.GetMethod("ServiceOrder",Flags)!=null && Db.Get().ChoreTypes.FlipCompost!=null && Db.Get().ChoreTypes.Deconstruct!=null,"chore types missing");
            var heap=Assets.GetPrefab(new Tag("Compost"));
            Need(heap != null,"missing compost");
            var work=heap.GetComponent<CompostWorkable>();
            var remove=heap.GetComponent<Deconstructable>();
            Need(work != null && remove != null,"compost work components");
            Evidence("Compost operational="+(heap.GetComponent<Operational>()!=null)+" dock="+(heap.GetComponent<ManuallySetRemoteWorkTargetComponent>()!=null)+" minion="+work.requireMinionToWork+" skill="+work.requiredSkillPerk+" removal minion="+remove.requireMinionToWork+" skill="+remove.requiredSkillPerk);
            Evidence("PASS wood slots, wood tags, chip controls and service bindings");
        }
    }
}
