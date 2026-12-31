using System;
using System.Collections.Generic;
using HarmonyLib;
using ProcGen;
using ProcGenGame;
using TemplateClasses;
using UnityEngine;

namespace Pudding.Slimes
{
    // Outer worlds are shared with stock clusters. Only filter while this
    // cluster rolls its worlds, including DLC replacements. Never mutate cached worlds.
    [HarmonyPatch(typeof(ProcGenGame.Cluster),nameof(ProcGenGame.Cluster.InitializeWorlds))]
    internal static class EscapeRoll
    {
        [ThreadStatic] internal static bool Active;
        static void Prefix(ProcGenGame.Cluster __instance,out bool __state)
        {
            __state=Active;
            Active=__instance.Id==Dewdrop.EscapeCluster;
        }
        static void Finalizer(bool __state){Active=__state;}
    }

    [HarmonyPatch(typeof(SettingsCache),nameof(SettingsCache.GetRandomTraits))]
    internal static class EscapeOuterTraits
    {
        static void Postfix(int seed,ProcGen.World world,ref List<string> __result)
        {
            if(!EscapeRoll.Active || __result==null || __result.Count==0)return;
            __result.RemoveAll(id=>!Dewdrop.MetalTrait(id));
            if(__result.Count>0)return;
            // For the stock outer worlds honour zero rolls and native exclusions.
            // Replace an incompatible roll only when the world accepts metals.
            string first=(seed&1)==0?"traits/MetalRich":"traits/MetalPoor";
            string second=(seed&1)==0?"traits/MetalPoor":"traits/MetalRich";
            foreach(string id in new[]{first,second}){
                var trait=SettingsCache.GetCachedWorldTrait(id,false);
                if(trait!=null && world.IsValidTrait(trait)){__result.Add(id);break;}
            }
        }
    }

    [HarmonyPatch(typeof(WorldGen),nameof(WorldGen.RenderToMap))]
    internal static class RemnantTerrain
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(WorldGen __instance,ref WorldgenSimData simData,ref HashSet<int> borderCells,ref bool __result)
        {
            if(!__result)return;
            // The native metal trait tables omit uranium. This is the main ore
            // on Frost Ridge, so vary its mass without touching wells or ice.
            string path=__instance.Settings.world.filePath;
            if(path==Dewdrop.EscapeOil){
                int grade=TitaniumOreBudget.Trait(__instance.Settings.GetWorldTraitIDs());
                if(grade==0)return;
                var ore=ElementLoader.GetElementIndex(SimHashes.UraniumOre);
                for(int i=0;i<simData.cells.Length;i++)
                    if(simData.cells[i].elementIdx==ore && !borderCells.Contains(i))
                        simData.cells[i].mass*=1f+.25f*grade;
                return;
            }
            if(path!=Dewdrop.Wreck)return;
            const int w=Remnant.W,h=Remnant.H;
            if(Grid.WidthInCells!=w || Grid.HeightInCells!=h)throw new InvalidOperationException("Unexpected Titanium Remnant dimensions");
            var a=Remnant.Paint(__instance.data.globalTerrainSeed,__instance.Settings.GetWorldTraitIDs());
            var untouched=new HashSet<int>();
            // Keep the naturally rolled soil, water, gelstone, flora sites and lake
            // features. Only the outline clips the Vale. Reject adjacent foreign cells.
            for(int y=Remnant.Y-13;y<=Remnant.Y+13;y++)
            for(int x=Remnant.X-19;x<=Remnant.X+19;x++){
                if(!Remnant.Vale(x,y))continue;
                var region=__instance.GetSubWorldType(new Vector2I(x,y));
                if(region!=null && region.StartsWith(Dewdrop.Valley,StringComparison.Ordinal))
                    untouched.Add(x+w*y);
            }
            // Keep the native bottom and side barriers. Do not allow an overhead
            // border over the open launch corridor.
            borderCells.RemoveWhere(i=>i/w>=Remnant.PadY && Math.Abs(i%w-Remnant.X)<=6);
            var dirt=ElementLoader.GetElementIndex(SimHashes.Dirt);
            for(int i=0;i<a.Length;i++){
                if(borderCells.Contains(i))continue;
                if(untouched.Contains(i)){
                    if(simData.cells[i].elementIdx==dirt)simData.cells[i].mass*=Remnant.DirtFactor;
                    continue;
                }
                var tile=a[i];
                simData.cells[i].SetValues(ElementLoader.GetElementIndex(tile.element),tile.temp,tile.mass);
                simData.diseaseCells[i]=default;
                simData.diseaseCells[i].diseaseIdx=byte.MaxValue;
                __instance.claimedPOICells[i]=1;
            }

            var pod=TemplateCache.GetTemplate(Dewdrop.ValeBase);
            foreach(var c in pod.cells)
                __instance.claimedPOICells.Remove(Remnant.X+c.location_x+w*(Remnant.Y+c.location_y));
            var data=__instance.SpawnData;
            data.baseStartPos=new Vector2I(Remnant.X,Remnant.Y);
            Remnant.Sites(data);
        }
    }

    // Supply a single fixed stamp. WorldGen applies terrain and then entities through
    // its regular settle and AddTemplate passes. Other worlds use native POI rules.
    [HarmonyPatch(typeof(TemplateSpawning),nameof(TemplateSpawning.DetermineTemplatesForWorld))]
    internal static class RemnantStamp
    {
        internal static TemplateContainer StartingPod(TemplateContainer source)
        {
            // The late settle pass overwrites the terrain at the pod. Only this
            // stamp gets heavier soil. The cached Vale template stays unchanged.
            return new TemplateContainer{
                name=source.name,priority=source.priority,info=source.info,
                buildings=source.buildings,pickupables=source.pickupables,elementalOres=source.elementalOres,
                backwallEntities=source.backwallEntities,otherEntities=source.otherEntities,
                cells=source.cells.ConvertAll(c=>new TemplateClasses.Cell(c.location_x,c.location_y,c.element,
                    c.temperature,c.element==SimHashes.Dirt?c.mass*Remnant.DirtFactor:c.mass,
                    c.diseaseName,c.diseaseCount,c.preventFoWReveal,c.backwallElement,c.backwallMass,c.backwallTemperature))
            };
        }
        static bool Prefix(WorldGenSettings settings,List<TerrainCell> terrainCells,
            ref List<RectInt> placedPOIBounds,ref List<TemplateSpawning.TemplateSpawner> __result)
        {
            if(settings.world.filePath!=Dewdrop.Wreck)return true;
            var pod=StartingPod(TemplateCache.GetTemplate(Dewdrop.ValeBase));
            var spot=new Vector2I(Remnant.X,Remnant.Y);
            var start=terrainCells.Find(c=>c.node.tags.Contains(WorldGenTags.StartLocation));
            var bounds=pod.GetTemplateBounds(spot,1);
            __result=new List<TemplateSpawning.TemplateSpawner>{
                new TemplateSpawning.TemplateSpawner(spot,bounds,pod,start)
            };
            placedPOIBounds.Add(bounds);
            return false;
        }
    }

    [HarmonyPatch(typeof(WorldGenSimUtil),nameof(WorldGenSimUtil.DoSettleSim))]
    internal static class RefugeLanding
    {
        // Choose a solid-backed surface cap outside all already placed structures.
        internal static Vector2I Find(int w,int h,Func<int,bool> solid,List<TemplateSpawning.TemplateSpawner> stamps)
        {
            for(int offset=0;offset<=w-20;offset++){
                int x=w/2+((offset&1)==0?offset/2:-(offset+1)/2);
                for(int y=h-16;y>h/2;y--){
                    if(!solid(x+(y-1)*w))continue;
                    var column=new RectInt(x-6,y-2,13,h-y+2);
                    if(stamps!=null && stamps.Exists(t=>t.bounds.Overlaps(column)))break;
                    return new Vector2I(x,y);
                }
            }
            throw new InvalidOperationException("Dewdrop Shard: no unobstructed landing zone");
        }

        [HarmonyPriority(Priority.Last)]
        static void Prefix(WorldGenSettings settings,Klei.Data data,ref WorldgenSimData simData,
            List<TemplateSpawning.TemplateSpawner> templateSpawnTargets)
        {
            if(settings.world.filePath!=Dewdrop.Refuge)return;
            int w=Grid.WidthInCells,h=Grid.HeightInCells;
            var cells=simData.cells;
            var p=Find(w,h,i=>ElementLoader.elements[cells[i].elementIdx].IsSolid,templateSpawnTargets);
            var vac=ElementLoader.GetElementIndex(SimHashes.Vacuum);
            var floor=ElementLoader.GetElementIndex(SimHashes.MaficRock);
            for(int x=p.x-6;x<=p.x+6;x++)for(int y=p.y-1;y<h;y++){
                int i=x+w*y;
                if(y<p.y)cells[i].SetValues(floor,280,1600);
                else cells[i].SetValues(vac,0,0);
                simData.backwallCells[i].SetValues(vac,0,0);
                simData.diseaseCells[i]=default;
                simData.diseaseCells[i].diseaseIdx=byte.MaxValue;
            }
            data.gameSpawnData.buildings.Add(new Prefab("LaunchPad",Prefab.Type.Building,p.x,p.y,SimHashes.Iron,293.15f));
        }
    }

    // A native building spawner normally waits for a tile reveal. Allow just this pad
    // to register on discovery so that an orbital crew can select it before landing.
    [HarmonyPatch(typeof(WorldContainer),nameof(WorldContainer.SetDiscovered))]
    internal static class RefugeDiscovered
    {
        static void Postfix(WorldContainer __instance){
            if(__instance.worldName!=Dewdrop.Refuge)return;
            var spawner=UnityEngine.Object.FindAnyObjectByType<WorldGenSpawner>();
            if(spawner==null || spawner.GetSpawnables()==null)return;
            foreach(var slot in spawner.GetSpawnablesWithTag("LaunchPad",__instance.id))slot.TrySpawn();
        }
    }

    [HarmonyPatch(typeof(WorldGenSpawner),"OnSpawn")]
    internal static class RefugeReload
    {
        static void Postfix(WorldGenSpawner __instance){
            var pending=__instance.GetSpawnables();
            if(pending==null || !ClusterManager.Instance)return;
            foreach(var slot in pending){
                if(slot.isSpawned || slot.spawnInfo.id!="LaunchPad" || !Grid.IsValidCell(slot.cell))continue;
                var world=ClusterManager.Instance.GetWorld(Grid.WorldIdx[slot.cell]);
                if(world!=null && world.worldName==Dewdrop.Refuge && world.IsDiscovered)slot.TrySpawn();
            }
        }
    }
}
