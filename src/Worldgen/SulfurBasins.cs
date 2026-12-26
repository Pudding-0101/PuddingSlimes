using System;
using System.Collections.Generic;
using ProcGenGame;
using UnityEngine;

namespace Pudding.Slimes
{
    // Only runs before the classic world's first fluid simulation. The noise bands
    // determine the resource budget. Move complete cells, never create liquid.
    internal static class SulfurBasins
    {
        internal enum Tile : byte { Locked, Rock, Gas, Water }
        internal struct Swap
        {
            internal int a,b;
            internal Swap(int a,int b){this.a=a;this.b=b;}
        }

        static Tile Material(SimHashes id)
        {
            switch(id){
                case SimHashes.IgneousRock: case SimHashes.SedimentaryRock:
                case SimHashes.IronOre: case SimHashes.Phosphorite:
                case SimHashes.Sulfur: case SimHashes.Carbon: return Tile.Rock;
                case SimHashes.CarbonDioxide:return Tile.Gas;
                default:return Tile.Locked;
            }
        }

        internal static void Gather(Klei.Data data,List<TemplateSpawning.TemplateSpawner> templates,
            ref WorldgenSimData sim)
        {
            int w=Grid.WidthInCells,h=Grid.HeightInCells;
            if(data?.overworldCells==null || sim.cells.Length!=w*h || sim.diseaseCells.Length!=w*h)return;
            var sea=ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(Dewdrop.SeaWater));
            if(sea==null)return;
            var taken=new bool[w*h];
            // Templates (including the palm and spring) are inserted at the end of settling.
            if(templates!=null)foreach(var t in templates){
                var r=t.bounds;
                for(int y=Math.Max(0,r.yMin-1);y<h && y<=r.yMax;y++)
                for(int x=Math.Max(0,r.xMin-1);x<w && x<=r.xMax;x++)taken[x+w*y]=true;
            }
            var tiles=new Tile[w*h];
            foreach(var area in data.overworldCells){
                var poly=area.poly;
                var bounds=poly.bounds;
                bool marine=area.node.type==Dewdrop.ClassicSea;
                for(int x=Math.Max(1,(int)bounds.xMin);x<w-1 && x<=bounds.xMax;x++)
                for(int y=Math.Max(1,(int)bounds.yMin);y<h-1 && y<=bounds.yMax;y++){
                    int i=x+w*y;
                    if(taken[i] || !poly.Contains(new Vector2(x,y)))continue;
                    taken[i]=true;
                    if(!marine)continue;
                    var cell=sim.cells[i];
                    if(cell.mass>0)tiles[i]=cell.elementIdx==sea.idx?Tile.Water:Material(ElementLoader.elements[cell.elementIdx].id);
                }
            }
            var sizes=new List<int>();
            var swaps=Plan(tiles,w,sizes);
            foreach(var swap in swaps){
                int a=swap.a,b=swap.b;
                var cell=sim.cells[a];sim.cells[a]=sim.cells[b];sim.cells[b]=cell;
                var germs=sim.diseaseCells[a];sim.diseaseCells[a]=sim.diseaseCells[b];sim.diseaseCells[b]=germs;
            }
            Debug.Log("[PuddingSlimes] Classic sulfur basins before settling: "+string.Join(", ",sizes)+" cells, swaps="+swaps.Count);
        }

        // Narrow successive horizontal runs to follow the shore. Every submerged
        // edge must have space for a solid wall inside the same permitted terrain.
        static int Bowl(Tile[] map,int w,int top,int goal,List<int> body)
        {
            body.Clear();
            int score=0,half=Math.Min(12,(int)Math.Sqrt(goal)), left=half,right=half;
            for(int y=0;y<10 && body.Count<goal;y++){
                int row=top-w*y;
                bool Safe(int p)=>map[p]!=Tile.Locked && map[p-w]!=Tile.Locked &&
                    map[p-1]!=Tile.Locked && map[p+1]!=Tile.Locked;
                if(!Safe(row))break;
                int limit=half-y*y/10;
                int l=0,r=0;
                while(l<left && l<limit && Safe(row-l-1))l++;
                while(r<right && r<limit && Safe(row+r+1))r++;
                if(y==0 && l+r<8)break;
                int length=Math.Min(goal-body.Count,l+r+1);
                if(length<3)break;
                int start=row-Math.Min(l,Math.Max(length-1-r,length/2));
                for(int i=start;i<start+length;i++){
                    body.Add(i);
                    score+=10+(map[i]==Tile.Water?2:0);
                    if(y==0 && map[i+w]==Tile.Gas)score+=4;
                }
                left=l;right=r;
            }
            return score;
        }

        internal static List<Swap> Plan(Tile[] map,int w,List<int> sizes)
        {
            var swaps=new List<Swap>();
            if(w<12 || map.Length%w!=0)return swaps;
            var water=new List<int>();
            var centers=new List<int>();
            for(int p=0;p<map.Length;p++){
                if(p<w || p>=map.Length-w || p%w==0 || p%w==w-1)map[p]=Tile.Locked;
                if(map[p]==Tile.Water)water.Add(p);
                if(map[p]!=Tile.Locked)centers.Add(p);
            }
            int Distance(int p,int q)=>Math.Abs(p%w-q%w)+Math.Abs(p/w-q/w);
            void Move(int a,int b)
            {
                swaps.Add(new Swap(a,b));
                var t=map[a];map[a]=map[b];map[b]=t;
            }
            // Keep a few small tidal pools. Do not drain an existing large sea
            // just to fill a narrow gap between protected features.
            int budget=water.Count*9/10;
            int count=Math.Min(5,(budget+149)/150);
            var body=new List<int>(180);
            var inBowl=new bool[map.Length];
            var edge=new List<int>();
            var stone=new List<int>();
            var directions=new[]{-1,1,-w};
            for(int n=count;n>0 && budget>=40;n--){
                int goal=Math.Min(180,budget/n), best=-1,score=0;
                foreach(int p in centers){
                    int value=Bowl(map,w,p,goal,body);
                    if(value>score && body.Count>=Math.Max(40,goal/2)){score=value;best=p;}
                }
                if(best<0)break;
                Bowl(map,w,best,goal,body);
                edge.Clear();stone.Clear();
                foreach(int p in body){
                    inBowl[p]=true;
                    if(map[p]==Tile.Rock)stone.Add(p);
                }
                foreach(int p in body)foreach(int d in directions){
                    int q=p+d;
                    if(!inBowl[q] && map[q]!=Tile.Rock && !edge.Contains(q))edge.Add(q);
                }
                // Use only stone displaced by this basin to seal its sides and floor.
                if(stone.Count<edge.Count){
                    foreach(int p in body)inBowl[p]=false;
                    centers.RemoveAll(p=>Distance(p,best)<10);
                    continue;
                }
                for(int i=0;i<edge.Count;i++)Move(edge[i],stone[i]);
                // Put displaced CO2 over the waterline where the natural roof
                // allows. Keep oxygenated reed banks and the rim untouched.
                var roof=new List<int>();
                foreach(int p in body){
                    if(p/w!=best/w)break;
                    if(map[p+w]==Tile.Rock)roof.Add(p+w);
                }
                roof.Sort((a,b)=>Math.Abs(a-best-w).CompareTo(Math.Abs(b-best-w)));
                int air=0;
                foreach(int p in body)
                    if(air<roof.Count && map[p]==Tile.Gas)Move(p,roof[air++]);
                water.RemoveAll(p=>map[p]!=Tile.Water || inBowl[p]);
                water.Sort((a,b)=>{
                    int cmp=Distance(a,best).CompareTo(Distance(b,best));
                    return cmp!=0?cmp:a.CompareTo(b);
                });
                int source=0;
                foreach(int p in body)if(map[p]!=Tile.Water)Move(p,water[source++]);
                sizes.Add(body.Count);
                budget-=body.Count;
                foreach(int p in body){
                    map[p]=Tile.Locked;
                    foreach(int d in directions)map[p+d]=Tile.Locked;
                }
                centers.RemoveAll(p=>map[p]==Tile.Locked || Distance(p,best)<25);
            }
            return swaps;
        }
    }
}
