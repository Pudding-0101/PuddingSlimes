#if PUDDING_VALE_LOCAL
using System;
using System.Collections.Generic;
using HarmonyLib;
using ProcGenGame;
using TemplateClasses;
using UnityEngine;
using Tile=Pudding.Slimes.LemonPlacement.Tile;

namespace Pudding.Slimes
{
    // Called once in offline generation, after settle and native placement, before cluster offsets.
    [HarmonyPatch(typeof(WorldGen),"SpawnMobsAndTemplates")]
    internal static class ValeFruitSpawn
    {
        internal static bool Eligible(bool start,string world)=>world==Dewdrop.Refuge || (start && Dewdrop.IsHome(world));
        static void Prefix(WorldGen __instance,out int __state)
        {
            __state=Eligible(__instance.isStartingWorld,__instance.Settings.world.filePath)
                ?__instance.SpawnData.otherEntities.Count:-1;
        }

        // Never touch installed template contents. Only check ambient plants from this pass.
        internal static int LimitPuffpods(List<Prefab> items,int first,Func<int,int,string> region)
        {
            if(first<0)return 0;
            int removed=0;
            for(int i=items.Count-1;i>=first;i--){
                var p=items[i];
                if(p.id!=PuddingPuffpodConfig.PlantId && p.id!=PuddingPuffpodConfig.SeedId)continue;
                if(Dewdrop.IsSea(region(p.location_x,p.location_y)))continue;
                items.RemoveAt(i);
                removed++;
            }
            return removed;
        }

        internal static Tile Terrain(SimHashes id,bool solid,float mass,float kelvin)
        {
            if(!(mass>0))return Tile.None;
            if(id==SimHashes.Oxygen || id==SimHashes.ContaminatedOxygen || id==SimHashes.CarbonDioxide){
                var flags=Tile.Traversable;
                if(kelvin>=278.15f && kelvin<=313.15f)flags|=Tile.Dry;
                if(mass>=.15f && kelvin>=LemonRules.MinTemp && kelvin<=LemonRules.MaxTemp){
                    flags|=Tile.Air;
                    if(kelvin>=291.15f && kelvin<=305.15f)flags|=Tile.Mild;
                }
                return flags;
            }
            if(!solid)return Tile.None;
            if(id==SimHashes.Unobtanium || id==SimHashes.Katairite)return Tile.None;
            if(!(kelvin>=278.15f && kelvin<=313.15f))return Tile.None;
            if(id==SimHashes.Dirt)return Tile.Traversable|Tile.Ground|Tile.Dirt;
            if(id==SimHashes.Sand || id==SimHashes.Regolith || id==SimHashes.Snow ||
                id==SimHashes.CrushedRock || id==SimHashes.ToxicSand || id==SimHashes.Ice ||
                id==SimHashes.DirtyIce || id==SimHashes.SlimeMold)return Tile.Traversable;
            return Tile.Traversable|Tile.Ground;
        }

        static void Postfix(WorldGen __instance,ref WorldgenSimData simData,HashSet<int> claimedCells,int __state)
        {
            if(__state<0 || !Eligible(__instance.isStartingWorld,__instance.Settings.world.filePath))return;
            var data=__instance.SpawnData;
            var cells=simData.cells;
            int w=Grid.WidthInCells;
            if(w<=0 || cells==null || cells.Length==0 || cells.Length%w!=0)return;
            int h=cells.Length/w;
            int removed=LimitPuffpods(data.otherEntities,__state,(x,y)=>__instance.GetSubWorldType(new Vector2I(x,y)));
            var pod=data.buildings.Find(p=>p.id=="Headquarters");
            var xy=pod==null?data.baseStartPos:new Vector2I(pod.location_x,pod.location_y);
            var plan=new LemonPlacement(w,h,xy.x,xy.y,__instance.data.globalTerrainSeed);
            var grid=plan.tiles;
            // Raster once. The first polygon owns shared edges, as in GetSubWorldType.
            var seen=new bool[grid.Length];
            foreach(var area in __instance.OverworldCells){
                var id=area.node.type;
                var poly=area.poly;
                var bounds=poly.bounds;
                bool vale=id!=null && id.StartsWith(Dewdrop.Valley,StringComparison.Ordinal);
                for(int x=Math.Max(0,(int)bounds.xMin);x<w && x<=bounds.xMax;x++)
                for(int y=Math.Max(0,(int)bounds.yMin);y<h && y<=bounds.yMax;y++){
                    int c=x+y*w;
                    if(seen[c] || !poly.Contains(new Vector2(x,y)))continue;
                    seen[c]=true;
                    if(vale)grid[c]=id==Dewdrop.Valley+"Start"?Tile.Vale|Tile.Starter:Tile.Vale;
                }
            }
            for(int i=0;i<grid.Length;i++){
                var tile=cells[i];
                var elem=ElementLoader.elements[tile.elementIdx];
                if(elem==null)continue;
                grid[i]|=elem.IsLiquid?Tile.Water:Terrain(elem.id,elem.IsSolid,tile.mass,tile.temperature);
            }
            Place(plan,data,claimedCells,w);
            var world=__instance.Settings.world;
            if((world.filePath==Dewdrop.Home || world.filePath==Dewdrop.Refuge) && !data.otherEntities.Exists(p=>p.id==Mossy)){
                int site=MossySite(plan,w,xy,simData);
                // A completely covered valley still has a dry recess in our fixed starting cave.
                if(site<0 && pod!=null && world.startingBaseTemplate==Dewdrop.ValeBase)
                    site=PodRecess(plan,xy,data,w);
                string note=$"[PuddingSlimes] Vale Mossy seed={__instance.data.globalTerrainSeed}";
                if(site>=0){
                    data.otherEntities.Add(new Prefab(Mossy,Prefab.Type.Other,site%w,site/w,(SimHashes)0));
                    Debug.Log(note+" added="+Pos(site));
                }else Debug.LogWarning(note+" no safe site");
            }
            string Pos(int i)=>i<0?"-":(i%w)+","+(i/w);
            string mode=plan.Trees==0?"seed fallback":plan.AddedTree<0?"native":"planted";
            string line=$"[PuddingSlimes] Vale fruit seed={__instance.data.globalTerrainSeed} mode={mode} trees={plan.Trees} seeds={plan.Seeds} addedTree={Pos(plan.AddedTree)} addedSeeds={string.Join("/",plan.AddedSeeds.ConvertAll(Pos))} removedPuffpods={removed}";
            if(plan.Seeds<(plan.Trees>0?1:2))Debug.LogWarning(line+" no safe seed site");
            else Debug.Log(line);
        }

        const string Mossy="PuddingMossySlime";

        // The small start has two Vale roles: Mini and Start. Use the final reservations,
        // including the tree and seeds above. Never consume the game's random stream.
        internal static int MossySite(LemonPlacement plan,int w,Vector2I pod,WorldgenSimData sim)
        {
            var grid=plan.tiles;
            bool Clear(int i,Tile flags)=>(grid[i]&(flags|Tile.Blocked))==flags;
            bool NearWater(int i){
                for(int step=-1;step<=1;step+=2)
                    for(int n=1;n<=4;n++){
                        int x=i%w+n*step;
                        if(x<0 || x>=w)break;
                        int j=i+n*step;
                        if(!Clear(j,Tile.Dry))break;
                        if(Clear(j-w,Tile.Water) && ElementLoader.elements[sim.cells[j-w].elementIdx].id==SimHashes.Water)
                            return true;
                        if(!Clear(j-w,Tile.Ground))break;
                    }
                return false;
            }
            int best=-1,rank=-1,distance=-1;
            for(int i=w;i<grid.Length-w;i++){
                if(!Clear(i,Tile.Vale|Tile.Dry) || !Clear(i+w,Tile.Dry) || !Clear(i-w,Tile.Ground))continue;
                int x=i%w,dx=x-pod.x,dy=i/w-pod.y,d2=dx*dx+dy*dy;
                if(x==0 || x==w-1 || d2<100)continue;
                int score=((grid[i]&Tile.Starter)==0?8:0)+(NearWater(i)?4:0)
                    +((grid[i]&Tile.Air)!=0?2:0)+((grid[i]&Tile.Reachable)!=0?1:0);
                if(score>rank || (score==rank && d2>distance)){
                    best=i;rank=score;distance=d2;
                }
            }
            return best;
        }

        // Only the known empty cells above dirt in bases/pudding_vale. These belong to
        // the pod template itself, so verify terrain and occupants independently of POI claims.
        static int PodRecess(LemonPlacement plan,Vector2I pod,GameSpawnData data,int w)
        {
            var grid=plan.tiles;
            for(int x=pod.x-6;x<=pod.x-5;x++){
                int i=plan.Cell(x,pod.y);
                if(i<w || i+w>=grid.Length || (grid[i-w]&Tile.Dirt)==0 ||
                    (grid[i]&grid[i+w]&Tile.Dry)==0 || (grid[i]&Tile.Starter)==0)continue;
                bool Near(Prefab p)=>Math.Abs(p.location_x-x)<=1 && p.location_y>=pod.y-2 && p.location_y<=pod.y+3;
                if(!data.buildings.Exists(Near) && !data.pickupables.Exists(Near) &&
                    !data.elementalOres.Exists(Near) && !data.backwallEntities.Exists(Near) &&
                    !data.otherEntities.Exists(Near))return i;
            }
            return -1;
        }

        internal static void Place(LemonPlacement plan,GameSpawnData data,HashSet<int> claimedCells,int w)
        {
            var grid=plan.tiles;
            plan.Explore();
            if(claimedCells!=null)foreach(int c in claimedCells)
                if(c>=0 && c<grid.Length)grid[c]|=Tile.Blocked;
            void Block(List<Prefab> list,bool count)
            {
                foreach(var p in list){
                    int x=p.location_x,y=p.location_y,c=plan.Cell(x,y);
                    if(c<0)continue;
                    bool tree=p.id==LemonRules.Tree;
                    if(count && plan.Existing(c)){
                        if(tree && plan.NativeTree(c))plan.Trees++;
                        if(p.id==LemonRules.Seed && (grid[c]&(Tile.Dry|Tile.Dirt))!=0)plan.Seeds++;
                    }
                    // Protect roots, neighboring canopies and existing multi-cell plants.
                    if(tree || p.id==Dewdrop.Palm || p.id=="ForestTree")plan.Reserve(x,y-1,1,4);
                    else plan.Reserve(x,y-1,0,3);
                }
            }
            Block(data.buildings,false);
            Block(data.pickupables,true);
            Block(data.elementalOres,false);
            Block(data.backwallEntities,false);
            Block(data.otherEntities,true);
            plan.Complete();
            // This is the same spawn list used by native plants and buried seeds.
            void Add(string id,int i)=>data.otherEntities.Add(new Prefab(id,Prefab.Type.Other,i%w,i/w,(SimHashes)0));
            if(plan.AddedTree>=0)Add(LemonRules.Tree,plan.AddedTree);
            foreach(int i in plan.AddedSeeds)Add(LemonRules.Seed,i);
        }
    }
}
#endif
