using System.Collections.Generic;

namespace Pudding.Slimes
{
    // Only the selected unit owns this cache; never reuse the scheduler's path or search frontier.
    internal sealed class BionicPathMap
    {
        internal readonly List<int> cells=new List<int>();
        internal readonly HashSet<int> reached=new HashSet<int>();
        internal readonly List<int> links=new List<int>();
        internal void Clear(){cells.Clear();reached.Clear();links.Clear();}
    }

    public sealed partial class BionicLeash
    {
        internal void TracePaths(BionicPathMap map){
            map.Clear();
            int origin=Grid.PosToCell(gameObject);
            if(width<=0 || !Grid.IsValidCell(origin) || gameObject.HasTag(GameTags.Stored))return;
            var post=Home;
            int center=post==null?origin:Grid.PosToCell(post.gameObject);
            if(!Grid.IsValidCell(center) || !Grid.AreCellsInSameWorld(center,origin))return;
            // A paused game can be inspected before its first sim tick. Preview an unassigned
            // chassis around its own cell without assigning a post or changing the active route.
            int oldAnchor=anchor,oldWorld=world;
            try{
                anchor=center;world=Grid.WorldIdx[origin];
                if(!Inside(origin)){
                    int prev=origin;
                    foreach(int node in path){
                        if(!Edge(prev,node))break;
                        map.links.Add(prev);map.links.Add(node);prev=node;
                    }
                    return;
                }
                if(!Pass(origin) || !Supported(origin))return;
                map.cells.Add(origin);map.reached.Add(origin);
                for(int n=0;n<map.cells.Count;n++){
                    int from=map.cells[n];
                    for(int dy=-1;dy<=1;dy++)for(int dx=dy==0?-2:-1;dx<=(dy==0?2:1);dx++){
                        if(dx==0 && dy==0)continue;
                        int to=Neighbor(from,dx,dy);
                        if(!Edge(from,to))continue;
                        if(map.reached.Add(to))map.cells.Add(to);
                        // A one-way edge has no reverse visit, including swept step corners and hatches.
                        bool doorEdge=Grid.HasDoor[from] || Grid.HasDoor[to] || from-to==2*width ||
                            (from-to==2 && Grid.HasDoor[from-1]) || (dx!=0 && dy<0 && Grid.HasDoor[to+width]);
                        if(from<to || (doorEdge && !Edge(to,from))){map.links.Add(from);map.links.Add(to);}
                    }
                }
            }finally{anchor=oldAnchor;world=oldWorld;}
        }
    }
}
