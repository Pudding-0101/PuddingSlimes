using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Klei.CustomSettings;
using ProcGen;
using ProcGenGame;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // WorldMixingSettingConfig puts this beside the DLC asteroids, not the biome switches.
    internal sealed class TitaniumOption : WorldMixingSettingConfig
    {
        internal const string Key="PuddingTitaniumMoonMixing";
        internal TitaniumOption():base(Key,"expansion1::worldMixing/PuddingTitaniumMoon",new[]{"EXPANSION1_ID"},"",false,-1L){}
        public override string label=>Pick("富钛星","Titanium Asteroid");
        public override string tooltip=>Pick(
            "在远方小行星中额外加入一颗富钛星，保留原有星球。尝试混搭有 50% 的机会加入，保证混搭必定加入。凝露星和小凝露星已自带富钛星。",
            "Add one distant Titanium Asteroid without replacing any worlds. Try gives a 50% chance. Guarantee adds one. Both Dewdrop starts already include this asteroid.");
        public override bool isModded=>true;
        public override UnityEngine.Sprite icon=>ColonyDestinationAsteroidBeltData.GetUISprite(Dewdrop.MoonArt) ?? Assets.GetSprite("unknown");
        public override List<string> forbiddenClusterTags=>new List<string>{Dewdrop.DedicatedFieldsTag};

        internal static string Selected(){
            var settings=CustomGameSettings.Instance;
            if(settings==null || !settings.MixingSettings.ContainsKey(Key))return DisabledLevelId;
            return settings.GetCurrentMixingSettingLevel(Key)?.id;
        }
    }

    // As in AddFieldSetting, avoid compiling OnPrefabInit before language loading.
    [HarmonyPatch(typeof(CustomGameSettings),nameof(CustomGameSettings.VerifySettingCoordinates))]
    internal static class AddTitaniumSetting
    {
        static void Postfix(CustomGameSettings __instance){
            if(TitaniumLocations.Ready && DlcManager.IsExpansion1Active() && !__instance.MixingSettings.ContainsKey(TitaniumOption.Key))
                __instance.AddMixingSettingsConfig(new TitaniumOption());
        }
    }

    // TitaniumTerrain redraws the entire map. A vanilla substitution would erase the displaced
    // asteroid's required templates, e.g. the temporal tear opener. Leave all native slots intact.
    [HarmonyPatch(typeof(CustomGameSettings),nameof(CustomGameSettings.GetActiveWorldMixingSettings))]
    internal static class ExcludeTitaniumSubstitution
    {
        static void Postfix(ref List<WorldMixingSettingConfig> __result)=>__result?.RemoveAll(s=>s is TitaniumOption);
    }

    [HarmonyPatch(typeof(MixingContentPanel),nameof(MixingContentPanel.GetMaxNumOfGuaranteedWorldMixings))]
    internal static class TitaniumCapacity
    {
        static void Postfix(ref int __result){
            if(TitaniumOption.Selected()!=WorldMixingSettingConfig.GuaranteeMixingLevelId)return;
            var layout=CustomGameSettings.Instance.GetCurrentClusterLayout();
            if(TitaniumMix.CanAdd(layout) && layout.worldPlacements.Exists(TitaniumMix.IsFragmentOrbit))__result++;
        }
    }

    // This private placement type distinguishes our preview from native/fixed moons.
    [Serializable]
    internal sealed class AddedTitaniumMoon : WorldPlacement {}

    [HarmonyPatch(typeof(WorldgenMixing),"DoWorldMixingInternal")]
    internal static class TitaniumMix
    {
        internal static bool CanAdd(ClusterLayout layout)=>
            layout?.worldPlacements!=null && !Dewdrop.IsCluster(layout.filePath) &&
            layout.clusterTags?.Contains(Dewdrop.DedicatedFieldsTag)!=true &&
            !layout.worldPlacements.Exists(p=>p.world==Dewdrop.Moon || Dewdrop.IsHome(p.world));

        // Match ordinary DLC fragments (Mixing + SmallWorld), never Challenge-only slots.
        internal static bool IsFragmentOrbit(WorldPlacement p){
            var mix=p.worldMixing;
            return !p.startWorld && p.locationType==WorldPlacement.LocationType.Cluster && mix!=null &&
                mix.requiredTags.Contains("Mixing") && mix.requiredTags.Contains("SmallWorld") &&
                mix.requiredTags.TrueForAll(t=>t=="Mixing" || t=="SmallWorld") &&
                !mix.forbiddenTags.Exists(t=>t=="Mixing" || t=="SmallWorld");
        }

        internal static bool Add(ClusterLayout layout,int seed,string level){
            if(level!=WorldMixingSettingConfig.GuaranteeMixingLevelId &&
                (level!=WorldMixingSettingConfig.TryMixingLevelId || new System.Random(seed^0x74ce03).Next(2)!=0))
                return false;
            if(!CanAdd(layout))return false;
            // Pick the broadest legal fragment range. On stock layouts it spans all non-challenge
            // orbits. Let the game's seeded placement choose the actual cell after all original worlds.
            WorldPlacement orbit=null;
            int widest=-1;
            foreach(var row in layout.worldPlacements){
                if(!IsFragmentOrbit(row))continue;
                int width=Math.Min(layout.numRings-1,row.allowedRings.max)-row.allowedRings.min;
                if(width>widest){orbit=row;widest=width;}
            }
            if(orbit==null)return false;
            layout.worldPlacements.Add(new AddedTitaniumMoon {
                world=Dewdrop.Moon,allowedRings=orbit.allowedRings,buffer=orbit.buffer
            });
            return true;
        }

        // RefreshWorldMixing reuses the preview. Remove only our previous addition BEFORE
        // vanilla shuffles its candidates, so repeated refreshes do not change DLC results.
        internal static void Prefix(MutatedClusterLayout __0)=>
            __0?.layout?.worldPlacements?.RemoveAll(p=>p is AddedTitaniumMoon);

        static void Postfix(ref MutatedClusterLayout __result,int __1){
            if(__result==null || !TitaniumLocations.Ready)return;
            var level=TitaniumOption.Selected();
            if(level!=WorldMixingSettingConfig.DisabledLevelId &&
                SettingsCache.worlds?.worldCache?.ContainsKey(Dewdrop.Moon)==true)
                Add(__result.layout,__1,level);
        }
    }

    // AssignClusterLocations indexes the original YAML list once per generated world.
    // Use the expanded local list for this cluster only. Never edit the shared cache.
    [HarmonyPatch(typeof(ProcGenGame.Cluster),nameof(ProcGenGame.Cluster.AssignClusterLocations))]
    internal static class TitaniumLocations
    {
        internal static bool Ready { get; private set; }

        internal static List<WorldPlacement> Select(List<WorldPlacement> original,ProcGenGame.Cluster cluster){
            var rows=cluster.clusterLayout.worldPlacements;
            return rows.Count>0 && rows[rows.Count-1] is AddedTitaniumMoon ? rows : original;
        }

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var body=new List<CodeInstruction>(instructions);
            var getter=AccessTools.PropertyGetter(typeof(ClusterLayout),nameof(ClusterLayout.worldPlacements));
            int i=body.FindIndex(ins=>ins.Calls(getter));
            Ready=i>=0 && body.FindLastIndex(ins=>ins.Calls(getter))==i;
            if(Ready){
                body.Insert(i+1,new CodeInstruction(OpCodes.Ldarg_0));
                body.Insert(i+2,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(TitaniumLocations),nameof(Select))));
            }else UnityEngine.Debug.LogWarning("[PuddingSlimes] Missing unique world placement lookup. Titanium mixing disabled.");
            return body;
        }
    }
}
