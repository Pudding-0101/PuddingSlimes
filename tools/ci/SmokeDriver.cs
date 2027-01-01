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
                    Mark("PASS "+mode+" cells="+Grid.CellCount+" worlds="+ClusterManager.Instance.WorldContainers.Count);
                    enabled=false;
                }
            } catch(Exception e) {
                UnityEngine.Debug.LogError("[SlimeCI] FAIL "+e);
                enabled=false;
            }
        }
    }
}
