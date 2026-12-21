using System.Collections.Generic;
using HarmonyLib;
using ProcGen;

namespace Pudding.Slimes
{
    // Like the vanilla egg packages, the quantity counts prefabs, not kg.
    // Immigration evaluates requirements at each draw, including after loading a save.
    [HarmonyPatch(typeof(Immigration),"ConfigureCarePackages")]
    internal static class SlimeEggPackages
    {
        internal static bool Unlocked(Species species,int cycle,string world,string region)
        {
            if(!species.Basic || cycle<10)return false;
            if(cycle>=25)return true;
            if(Dewdrop.IsHome(world))return species.Key=="Blue" || species.Key=="Verdant";
            return StartFauna.Pair(region,out _,out var id) && species.Id==id;
        }

        static bool Available(Species species)
        {
            var clock=GameClock.Instance;
            if(clock==null)return false;
            int cycle=clock.GetCycle();
            if(cycle<10 || Assets.TryGetPrefab(species.Egg)==null)return false;
            if(cycle>=25)return true;
            // Use the original landing biome even while viewing a different asteroid.
            var cluster=ClusterManager.Instance;
            if(cluster==null || cluster.WorldContainers.Count==0)return false;
            var world=cluster.GetStartWorld()?.worldName;
            if(string.IsNullOrEmpty(world))return false;
            string region=null;
            if(SettingsCache.worlds?.worldCache!=null && SettingsCache.worlds.worldCache.TryGetValue(world,out var start))
                region=start.startSubworldName;
            return Unlocked(species,cycle,world,region);
        }

        static void Postfix(List<CarePackageInfo> ___carePackages)
        {
            if(___carePackages==null)return;
            foreach(var species in Species.All){
                if(!species.Basic || ___carePackages.Exists(package=>package.id==species.Egg))continue;
                ___carePackages.Add(new CarePackageInfo(species.Egg,3f,()=>Available(species)));
            }
        }
    }
}
