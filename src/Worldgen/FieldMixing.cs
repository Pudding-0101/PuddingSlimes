using System.Collections.Generic;
using HarmonyLib;
using Klei.CustomSettings;
using ProcGen;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    internal sealed class FieldOption:SubworldMixingSettingConfig
    {
        internal const string Key="PuddingSlimeOreMixing";
        internal FieldOption():base(Key,"expansion1::mixing/PuddingOre",new[]{"EXPANSION1_ID"},"",false){}
        public override string label=>Pick("史莱姆综合矿带","Mixed Slime Ore Field");
        public override string tooltip=>Pick("其他开局在第 5～11 环加入一条综合矿带。尝试混搭时有一半机会生成，保证混搭时必定安排。凝露星已有四条专属矿带，无法启用此选项。","Add one mixed ore field in rings 5–11 of other clusters. Try gives a 50% chance. Guarantee requests one. This option is locked on Dewdrop, which has four dedicated ore fields.");
        public override bool isModded=>true;
        public override UnityEngine.Sprite icon
        {
            get {
                if(Assets.TryGetAnim(SlimeFieldArt.MixedBank+"_kanim",out var file) && file!=null){
                    var image=Def.GetUISpriteFromMultiObjectAnim(file,"ui",true);
                    if(image!=null && image!=Assets.GetSprite("unknown"))return image;
                }
                return Assets.GetSprite("ui_elements-solid");
            }
        }
        public override List<string> forbiddenClusterTags=>new List<string>{Dewdrop.DedicatedFieldsTag};
    }
    // Patching OnPrefabInit on Mono initializes CustomGameSettingConfigs before
    // localization. Register at its final validation call, after the native lists exist.
    [HarmonyPatch(typeof(CustomGameSettings),nameof(CustomGameSettings.VerifySettingCoordinates))]
    internal static class AddFieldSetting
    {
        static void Postfix(CustomGameSettings __instance){
            if(DlcManager.IsExpansion1Active() && !__instance.MixingSettings.ContainsKey(FieldOption.Key))
                __instance.AddMixingSettingsConfig(new FieldOption());
        }
    }
    // This option places a star map POI only. Never pass it to terrain replacement.
    [HarmonyPatch(typeof(CustomGameSettings),nameof(CustomGameSettings.GetActiveSubworldMixingSettings))]
    internal static class ExcludeTerrainField
    {
        static void Postfix(ref List<SubworldMixingSettingConfig> __result)=>__result?.RemoveAll(s=>s is FieldOption);
    }
    [HarmonyPatch(typeof(ProcGenGame.Cluster),"AssignClusterLocations")]
    internal static class PlaceFieldMix
    {
        static void Prefix(ProcGenGame.Cluster __instance,int ___seed,out List<SpaceMapPOIPlacement> __state){
            __state=null;
            var settings=CustomGameSettings.Instance;
            if(settings==null || !settings.MixingSettings.ContainsKey(FieldOption.Key))return;
            var layout=__instance.clusterLayout;
            if(layout?.poiPlacements==null || Dewdrop.IsCluster(__instance.Id))return;
            var level=settings.GetCurrentMixingSettingLevel(FieldOption.Key);
            if(level==null || level.id==SubworldMixingSettingConfig.DisabledLevelId)return;
            __state=layout.poiPlacements;
            layout.poiPlacements=new List<SpaceMapPOIPlacement>(__state);
            SlimeField.Mix(layout,___seed,level.id);
        }
        static void Finalizer(ProcGenGame.Cluster __instance,List<SpaceMapPOIPlacement> __state){
            if(__state!=null)__instance.clusterLayout.poiPlacements=__state;
        }
    }
}
