using System.Collections.Generic;
using HarmonyLib;
using static Pudding.Slimes.SlimeText;
using Prefab = GeyserGenericConfig.GeyserPrefabParams;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(GeyserGenericConfig),"GenerateConfigs")]
    internal static class SulfurSpring
    {
        internal static Prefab FromSalt(Prefab salt,string appearance)
        {
            var s=salt.geyserType;
            var type=new GeyserConfigurator.GeyserType(Dewdrop.SpringId,
                (SimHashes)Hash.SDBMLower(Chemistry.Seawater.Sea),s.shape,368.15f,
                s.minRatePerCycle,s.maxRatePerCycle,s.maxPressure,null,null,
                s.minIterationLength,s.maxIterationLength,s.minIterationPercent,s.maxIterationPercent,
                s.minYearLength,s.maxYearLength,s.minYearPercent,s.maxYearPercent,s.geyserTemperature);
            // The generic spawner draws from every modded world. Only our template may place this one.
            return new Prefab(appearance,salt.width,salt.height,type,false);
        }

        static void Postfix(ref List<Prefab> __result)
        {
            if(__result.Exists(p=>p.geyserType.id==Dewdrop.SpringId))return;
            var salt=__result.Find(p=>p.geyserType.id==GeyserGenericConfig.SaltWater);
            var dirty=__result.Find(p=>p.geyserType.id==GeyserGenericConfig.FilthyWater);
            var brine=__result.Find(p=>p.geyserType.id==GeyserGenericConfig.MurkyBrine);
            string art=dirty.anim??salt.anim;
            if(brine.anim!=null && Game.IsCorrectDlcActiveForCurrentSave(brine.geyserType) &&
                Assets.TryGetAnim(brine.anim,out var bank) && bank!=null)
                art=brine.anim;
            var spring=FromSalt(salt,art);
            string prefix="STRINGS.CREATURES.SPECIES.GEYSER."+Dewdrop.SpringId.ToUpperInvariant()+".";
            Strings.Add(prefix+"NAME",Pick("含硫海水泉","Sulfurous Seawater Geyser"));
            Strings.Add(prefix+"DESC",Pick(
                "间歇喷出 95 °C 的含硫海水。可用漂白石调谐。每 100 kg 海水需在沉降桶中加入 1 kg 絮凝剂。",
                "Periodically erupts Sulfurous Seawater at 95 °C. Geotune with Bleach Stone. A Settling Tank requires 1 kg of Flocculant per 100 kg of this seawater."));
            __result.Add(spring);
        }
    }
}
