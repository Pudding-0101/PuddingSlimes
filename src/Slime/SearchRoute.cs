using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Pudding.Slimes
{
    // Only cache the order of visited cells. Water, wires, charge and reservations
    // are intentionally read again, including on every replay.
    internal abstract class SearchRoute : PathFinderQuery
    {
        sealed class Revision
        {
            internal volatile int value;
            internal Revision(NavGrid grid){grid.OnNavGridUpdateComplete+=Changed;}
            void Changed(List<int> cells){if(cells==null || cells.Count!=0)value++;}
        }
        static readonly ConditionalWeakTable<NavGrid,Revision> revisions=new ConditionalWeakTable<NavGrid,Revision>();
        static Revision Watch(NavGrid grid)=>new Revision(grid);
        readonly int[] route;
        int count,uses,origin,flags,version;
        NavType movement;
        Revision revision;
        bool cacheable;
        protected SearchRoute(int capacity){route=new int[capacity];}
        protected abstract bool Match(int cell);

        public sealed override bool IsMatch(int cell,int parent,int cost){
            if(Match(cell)){cacheable=false;return true;}
            if(cacheable){
                if(count==route.Length)cacheable=false;
                else route[count]=cell;
            }
            return StopAfter(++count);
        }
        protected virtual bool StopAfter(int visited)=>false;
        internal void Invalidate(){uses=0;}

        internal void Search(Navigator nav,int start,bool reuse){
            var current=reuse && nav.NavGrid!=null?revisions.GetValue(nav.NavGrid,Watch):null;
            if(current!=null && current==revision && version==current.value && origin==start &&
                movement==nav.CurrentNavType && flags==(int)nav.flags && uses>0){
                uses--;
                for(int i=0;i<count;i++)if(Match(route[i])){uses=0;break;}
                if(ReplayValid(nav))return;
                ClearMatch();
            }
            uses=count=0;
            cacheable=current!=null;
            origin=start;movement=nav.CurrentNavType;flags=(int)nav.flags;
            revision=current;version=current?.value??0;
            nav.RunQuery(this);
            if(cacheable && count!=0)uses=3;
        }
        protected abstract bool ReplayValid(Navigator nav);
        protected abstract void ClearMatch();
    }
}
