#if PUDDING_VALE_LOCAL
using System;
using System.Collections.Generic;

namespace Pudding.Slimes
{
    // Local cells only. No edits to terrain and no reads from Unity's live simulation.
    internal sealed class LemonPlacement
    {
        [Flags] internal enum Tile : ushort
        {
            None=0, Vale=1, Starter=2, Air=4, Mild=8, Ground=16, Dirt=32,
            Blocked=64, Reachable=128, Traversable=256, Dry=512, Water=1024
        }
        internal readonly Tile[] tiles;
        readonly int w,h,px,py;
        readonly uint salt;
        internal int AddedTree=-1;
        internal readonly List<int> AddedSeeds=new List<int>(2);
        internal int Trees,Seeds;
        internal LemonPlacement(int width,int height,int podX,int podY,int seed)
        {
            w=width;h=height;px=podX;py=podY;salt=unchecked((uint)seed);
            tiles=new Tile[checked(w*h)];
        }
        internal int Cell(int x,int y)=>x>=0 && x<w && y>=0 && y<h ? x+y*w:-1;
        bool Has(int i,Tile flags)=>i>=0 && i<tiles.Length && (tiles[i]&flags)==flags;
        bool Free(int i,Tile flags)=>Has(i,flags) && !Has(i,Tile.Blocked);
        internal void Reserve(int x,int y,int radius,int top)
        {
            for(int dy=0;dy<=top;dy++)for(int dx=-radius;dx<=radius;dx++){
                int i=Cell(x+dx,y+dy);
                if(i>=0)tiles[i]|=Tile.Blocked;
            }
        }
        int D2(int i){int dx=i%w-px,dy=i/w-py;return dx*dx+dy*dy;}
        // Accessible by excavation from the pod, without crossing water or an unbreakable seal.
        internal void Explore()
        {
            int origin=Cell(px,py);
            if(origin<0)return;
            var q=new Queue<int>();
            void Visit(int i){
                if(!Has(i,Tile.Traversable) || Has(i,Tile.Reachable))return;
                tiles[i]|=Tile.Reachable;
                q.Enqueue(i);
            }
            Visit(origin);
            while(q.Count>0){
                int i=q.Dequeue();
                if(i%w>0)Visit(i-1);
                if(i%w<w-1)Visit(i+1);
                Visit(i-w);Visit(i+w);
            }
        }
        internal bool Existing(int i)=>Has(i,Tile.Vale|Tile.Reachable);
        internal bool NativeTree(int i)=>Existing(i) && Has(i-w,Tile.Ground) &&
            Has(i,Tile.Air) && Has(i+w,Tile.Air);
        bool SuitableTree(int i)
        {
            int x=i%w,y=i/w;
            if(x<1 || x>=w-1 || y<1 || y+2>=h || D2(i)<225 ||
                !Free(i-w,Tile.Vale|Tile.Ground) || !Has(i,Tile.Reachable))return false;
            for(int j=-1;j<=1;j++){
                if(Has(i+j-w,Tile.Water))return false;
                for(int k=i+j;k<=i+j+2*w;k+=w)
                    if(!Free(k,Tile.Vale|Tile.Air) || Has(k,Tile.Starter))return false;
            }
            return true;
        }
        uint Rank(int i)
        {
            unchecked {
                uint x=salt^((uint)i*0x9e3779b9u)^0x63ac34b1u;
                x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;
                return x^(x>>16);
            }
        }
        int Pick(bool tree)
        {
            int best=-1,score=int.MaxValue;
            uint rank=uint.MaxValue;
            for(int i=w;i<tiles.Length-w;i++){
                if(!Free(i,Tile.Vale|Tile.Reachable))continue;
                int dist=D2(i),tier;
                if(tree){
                    if(!SuitableTree(i))continue;
                    tier=(dist>1600?2:0)+(Has(i,Tile.Mild)?0:1);
                }else{
                    // Only the upper layer of exposed soil is a seed bed.
                    if(dist<64 || i%w==0 || i%w==w-1)continue;
                    if(Free(i,Tile.Dirt) && Free(i+w,Tile.Vale|Tile.Air))
                        tier=dist>=225 && dist<=1600?0:1;
                    else if(Free(i,Tile.Dry) && Free(i-w,Tile.Vale|Tile.Ground))
                        tier=(Has(i,Tile.Air)?2:4)+(dist<=1600?0:1);
                    // Last resort when all shore surfaces are occupied: reachable, diggable Vale soil.
                    else if(Free(i,Tile.Dirt) && Free(i+w,Tile.Vale|Tile.Ground))
                        tier=dist<=1600?6:7;
                    else continue;
                    if(AddedSeeds.Count!=0){
                        int prev=AddedSeeds[0];
                        if(Math.Abs(prev%w-i%w)+Math.Abs(prev/w-i/w)<4)tier+=2;
                    }
                }
                uint r=Rank(i);
                if(tier<score || (tier==score && r<rank)){best=i;score=tier;rank=r;}
            }
            return best;
        }
        internal void Complete()
        {
            if(Trees==0){
                int p=Pick(true);
                if(p>=0){
                    AddedTree=p;Trees++;
                    Reserve(p%w,p/w-1,1,3);
                }
            }
            int need=Trees==0?2:1;
            while(Seeds<need){
                int p=Pick(false);
                if(p<0)break; // Never overwrite a POI or a plant to meet the quota.
                AddedSeeds.Add(p);Seeds++;
                Reserve(p%w,p/w-1,0,2);
            }
        }
    }
}
#endif
