using System;
using System.Collections.Generic;
using HarmonyLib;
using ProcGenGame;
using TemplateClasses;

namespace Pudding.Slimes
{
    // Run after native placement, before the cluster applies its world offsets.
    // Neither the shared mob registry nor the terrain RNG is changed.
    [HarmonyPatch(typeof(WorldGen),"SpawnMobsAndTemplates")]
    internal static class StartFauna
    {
        // Stock start worlds from worldgen/clusters, excluding empty test maps.
        // A custom planet can reuse SandstoneStart without inheriting this rule.
        static readonly HashSet<string> Stock=new HashSet<string>(StringComparer.Ordinal){
            "dlc2::worlds/CeresBaseGameAsteroid",
            "dlc2::worlds/CeresBaseGameShatteredAsteroid",
            "dlc2::worlds/CeresClassicAsteroid",
            "dlc2::worlds/CeresClassicShatteredAsteroid",
            "dlc2::worlds/CeresSpacedOutAsteroid",
            "dlc2::worlds/MiniShatteredStartAsteroid",
            "dlc4::worlds/PrehistoricBaseGameAsteroid",
            "dlc4::worlds/PrehistoricClassicAsteroid",
            "dlc4::worlds/PrehistoricShatteredBaseGameAsteroid",
            "dlc4::worlds/PrehistoricShatteredClassicAsteroid",
            "dlc4::worlds/PrehistoricSpacedOutAsteroid",
            "dlc5::worlds/AquaticBaseGameAsteroid",
            "dlc5::worlds/AquaticClassicAsteroid",
            "dlc5::worlds/AquaticSpacedOutAsteroid",
            "expansion1::worlds/ForestMoonlet",
            "expansion1::worlds/MiniBadlandsStart",
            "expansion1::worlds/MiniFlippedStart",
            "expansion1::worlds/MiniForestFrozenStart",
            "expansion1::worlds/MiniMetallicSwampyStart",
            "expansion1::worlds/MiniRadioactiveOceanStart",
            "expansion1::worlds/StrangeAsteroidKleiFest2023Cluster",
            "expansion1::worlds/SwampMoonlet",
            "expansion1::worlds/TerraMoonlet",
            "expansion1::worlds/TinyStart",
            "expansion1::worlds/VanillaArboria",
            "expansion1::worlds/VanillaAridio",
            "expansion1::worlds/VanillaBadlands",
            "expansion1::worlds/VanillaForestDefault",
            "expansion1::worlds/VanillaOasis",
            "expansion1::worlds/VanillaOceania",
            "expansion1::worlds/VanillaSandstoneDefault",
            "expansion1::worlds/VanillaSandstoneFrozen",
            "expansion1::worlds/VanillaSwampDefault",
            "expansion1::worlds/VanillaVolcanic",
            "worlds/Badlands",
            "worlds/ForestDefault",
            "worlds/ForestHot",
            "worlds/ForestLush",
            "worlds/Oasis",
            "worlds/Oceania",
            "worlds/SandstoneDefault",
            "worlds/SandstoneFrozen",
            "worlds/StrangeAsteroidKleiFest2023",
            "worlds/Volcanic"
        };
        internal static bool Eligible(bool starting,string path)=>starting && Stock.Contains(path);

        internal static bool Pair(string region,out string native,out string slime)
        {
            switch(region){
                case "subworlds/sandstone/SandstoneStart":
                case "subworlds/sandstone/SandstoneStartCold":
                case "subworlds/sandstone/SandstoneStartStrange":
                case "expansion1::subworlds/sandstone/SandstoneStart":
                    native="Hatch";slime="PuddingBlueSlime";return true;
                case "subworlds/forest/ForestStart":
                case "subworlds/forest/ForestStartHot":
                case "expansion1::subworlds/forest/med_ForestStart":
                case "expansion1::subworlds/forest/med_ForestStartCold":
                    native="Squirrel";slime="PuddingVerdantSlime";return true;
                case "expansion1::subworlds/swamp/SwampStart":
                case "expansion1::subworlds/swamp/SwampStartDense":
                    native="Staterpillar";slime="PuddingMudSlime";return true;
                case "dlc2::subworlds/icecaves/IceCavesStart":
                    native="WoodDeer";slime="PuddingFrostSlime";return true;
                case "dlc4::subworlds/garden/GardenStart":
                    native="Stego";slime="PuddingAmberSlime";return true;
                case "dlc5::subworlds/beach/BeachStart":
                    // BeachCrab is the worldgen tag. Its actual prefab is Crab.
                    native="Crab";slime="PuddingTidalSlime";return true;
                default:native=slime=null;return false;
            }
        }

        static uint Mix(uint x)
        {
            unchecked {
                x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;
                return x^(x>>16);
            }
        }
        static uint Score(int seed,Prefab p)
        {
            unchecked {return Mix((uint)seed ^ Mix((uint)p.location_x+0x9e3779b9u) ^ Mix((uint)p.location_y));}
        }
        internal const int SharePercent=25;
        internal static int Split(List<Prefab> list,int first,string region,int seed,Func<int,int,bool> suitable)
        {
            if(first<0 || first>=list.Count || !Pair(region,out var native,out var slime))return 0;
            var candidates=new List<Prefab>();
            for(int i=first;i<list.Count;i++){
                var p=list[i];
                if(p==null || p.type!=Prefab.Type.Other || (p.id!=native && p.id!=slime))continue;
                if(!suitable(p.location_x,p.location_y))continue;
                if(p.id==slime)return 0; // already processed this placement batch
                candidates.Add(p);
            }
            if(candidates.Count==0)return 0;
            // Seeded fractional rounding keeps the target share over many maps.
            // The minimum of one is intentional for sparse starting biomes.
            int scaled=candidates.Count*SharePercent;
            int count=Math.Max(1,scaled/100+(Mix(unchecked((uint)seed+0x85ebca6bu))%100<scaled%100?1:0));
            candidates.Sort((a,b)=>{
                int cmp=Score(seed,a).CompareTo(Score(seed,b));
                if(cmp!=0)return cmp;
                cmp=a.location_x.CompareTo(b.location_x);
                return cmp!=0?cmp:a.location_y.CompareTo(b.location_y);
            });
            for(int i=0;i<count;i++)candidates[i].id=slime;
            return count;
        }

        static void Prefix(WorldGen __instance,out int __state)
        {
            __state=Eligible(__instance.isStartingWorld,__instance.Settings.world.filePath)
                ?__instance.SpawnData.otherEntities.Count:-1;
        }
        static void Postfix(WorldGen __instance,ref WorldgenSimData simData,int __state)
        {
            if(__state<0 || !Eligible(__instance.isStartingWorld,__instance.Settings.world.filePath))return;
            var data=__instance.SpawnData;
            var origin=data.baseStartPos;
            var pod=data.buildings.Find(p=>p.id=="Headquarters");
            if(pod!=null)origin=new Vector2I(pod.location_x,pod.location_y);
            var region=__instance.GetSubWorldType(origin);
            if(string.IsNullOrEmpty(region))region=__instance.Settings.world.startSubworldName;
            var cells=simData.cells;
            int width=Grid.WidthInCells;
            if(cells==null || width<=0)return;
            Split(data.otherEntities,__state,region,__instance.data.globalTerrainSeed,(x,y)=>{
                if(x<0 || y<0 || x>=width || y>=cells.Length/width)return false;
                var element=ElementLoader.elements[cells[x+y*width].elementIdx];
                // HatchBuried also resolves to Hatch. Never bury a slime or replace aquatic life.
                return element!=null && element.IsGas && element.id!=SimHashes.Vacuum
                    && __instance.GetSubWorldType(new Vector2I(x,y))==region;
            });
        }
    }
}
