using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(GeoTunerConfig),nameof(GeoTunerConfig.ConfigureBuildingTemplate))]
    internal static class VentTuning
    {
        static void Prefix()
        {
            GeoTunerConfig.geotunerGeyserSettings[Dewdrop.SpringId]=
                GeoTunerConfig.geotunerGeyserSettings[GeyserGenericConfig.SaltWater];
            // Copy the value types so the original metal volcano settings stay untouched.
            var settings=GeoTunerConfig.CategorySettings[GeoTunerConfig.Category.METALS_CATEGORY];
            GeoTunerConfig.geotunerGeyserSettings[TinVolcano.Id]=settings;
            settings.material=SimHashes.Katairite.CreateTag();
            settings.quantity=80f;
            settings.duration=600f;
            settings.template.massPerCycleModifier=.2f;
            settings.template.temperatureModifier=100f;
            GeoTunerConfig.geotunerGeyserSettings[TitaniumVent.Id]=settings;
        }
    }

    [HarmonyPatch(typeof(GeoTunerSideScreen),"SetRow")]
    internal static class VentTuningTip
    {
        static void Postfix(GeoTunerSideScreen __instance,int idx,Geyser geyser,bool studied)
        {
            if(!studied || geyser==null || geyser.PrefabID()!="GeyserGeneric_"+TitaniumVent.Id)return;
            var root=__instance.rowContainer;
            if(root==null || idx<0 || idx>=root.childCount)return;
            var tip=root.GetChild(idx).GetComponentInChildren<ToolTip>();
            if(tip==null || tip.OnToolTip==null)return;
            var original=tip.OnToolTip;
            tip.OnToolTip=()=>{
                var text=original();
                if(geyser==null)return text;
                int n=geyser.GetAmountOfGeotunersAffectingThisGeyser();
                return text+SlimeText.Fmt("\n钛蒸气概率 {0}%（{1}/5 层）\n每层增加 12 个百分点，产量 +20%。下一轮重新抽取。",
                                "\nTitanium Vapor chance {0}% ({1}/5)\nEach tuner adds 12 percentage points and 20% output. Rolled at eruption start.",TitaniumVent.Chance(n),n);
            };
        }
    }
}
