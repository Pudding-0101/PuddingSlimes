using System;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // One-based indices. A plan exists only after the first, self-contained tower
    // has finished construction. The single order is always directly above it.
    public enum TowerWork { None=0, Delivery=1, Draining=2, Assembly=3 }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class TowerConstruction
    {
        [Serialize] int floors=1;
        [Serialize] int height;
        [Serialize] int topOffset;
        [Serialize] int pendingHeight;
        [Serialize] long sequence;
        [Serialize] TowerWork stage;
        [Serialize] double progress;
        bool changing;

        public int Floors => floors;
        public int Height => height;
        public int TopOffset => topOffset;
        public int PendingFloor => stage==TowerWork.None ? 0 : floors+1;
        public int PendingHeight => pendingHeight;
        public long Ticket => stage==TowerWork.None ? 0 : sequence;
        public TowerWork Stage => stage;
        public double Progress => progress;
        public bool CanBeginBatch => height>=2 && !changing && (stage==TowerWork.None || stage==TowerWork.Delivery);
        public bool IsBuilt(int floor) => floor>=1 && floor<=floors;
        public bool IsTop(int floor) => floor==floors;
        // The caller supplies the collection policy. The cap of a single
        // floor never consumes a resident slot. Slot counts belong to gameplay.
        public bool CanHost(int floor,bool topIsCollector)
            => IsBuilt(floor) && (floor==1 || !topIsCollector || !IsTop(floor));

        // Supply the real height of the first completed building exactly once.
        public bool Initialize(int firstHeight)
        {
            if(changing || height!=0 || firstHeight<2)return false;
            height=firstHeight;
            return true;
        }

        // Only the immediately adjacent footprint is tested. left is the
        // signed offset from the natural cell to the leftmost occupied cell.
        public bool TrySite(int root,int gridWidth,int gridHeight,int left,int width,
            int rise,Func<int,bool> free,out int origin)
        {
            origin=-1;
            if(changing || stage!=TowerWork.None || height<2 || root<0 || gridWidth<=0 ||
               gridHeight<=0 || width<=0 || rise<2 || left>0 || (long)left+width<=0 ||
               free==null || (long)gridWidth*gridHeight>int.MaxValue)return false;
            long x=root%gridWidth+(long)left,y=root/gridWidth+(long)height;
            if(x<0 || x+width>gridWidth || y+rise>gridHeight)return false;
            int start=(int)(y*gridWidth+x);
            for(int row=0;row<rise;row++)
                for(int col=0;col<width;col++)
                    if(!free(start+row*gridWidth+col))return false;
            origin=start-left;
            return true;
        }

        public bool TryQueue(int floor,int originAboveBase,int layerHeight,
            bool placementAllowed,out long order)
        {
            order=0;
            if(changing || stage!=TowerWork.None || !placementAllowed || height<2 ||
               floor!=floors+1 || originAboveBase!=height || layerHeight<2 ||
               layerHeight>int.MaxValue-height || sequence==long.MaxValue)return false;
            pendingHeight=layerHeight;
            stage=TowerWork.Delivery;
            order=++sequence;
            progress=0;
            return true;
        }

        // Use this key (together with the base building identity) to reconcile
        // a saved native work order. Never allocate another ticket on load.
        public bool Matches(long order,int floor,int originAboveBase)
            => order!=0 && order==Ticket && floor==PendingFloor && originAboveBase==height;

        bool Active(long order,TowerWork expected)
            => !changing && order!=0 && order==Ticket && stage==expected;

        public bool SuppliesReady(long order)
        {
            if(!Active(order,TowerWork.Delivery))return false;
            stage=TowerWork.Draining;
            return true;
        }

        // Keep running the old route until every in-flight batch has drained.
        // safe includes the construction site, the joint and any occupants.
        public bool BeginAssembly(long order,bool drained,bool safe)
        {
            if(!Active(order,TowerWork.Draining) || !drained || !safe)return false;
            stage=TowerWork.Assembly;
            return true;
        }

        // Absolute native work progress, never a delta. A delayed or duplicated
        // worker callback cannot advance the same interval twice.
        public bool Report(long order,double completed,bool safe)
        {
            if(!Active(order,TowerWork.Assembly) || !safe ||
                !(completed>progress && completed<=1))return false;
            progress=completed;
            return true;
        }

        // Callbacks must be synchronous and atomic. A false result leaves all
        // real inventory untouched. Native construction owns material costs;
        // if it already charged the cost, confirm its receipt only here.
        public bool Complete(long order,bool drained,bool safe,Func<bool> confirmInstallation)
            => Active(order,TowerWork.Assembly) && progress==1 && drained && safe &&
               Close(true,confirmInstallation);

        public bool Cancel(long order,Func<bool> releaseUnused)
            => !changing && order!=0 && order==Ticket && Close(false,releaseUnused);

        bool Close(bool install,Func<bool> action)
        {
            if(action==null)return false;
            changing=true;
            try {
                if(!action())return false;
                if(install){topOffset=height;height+=pendingHeight;floors++;}
                stage=TowerWork.None;
                pendingHeight=0;
                progress=0;
                return true;
            } finally { changing=false; }
        }
    }

    // Install only on the completed base. Neither the base nor its ChemPorts,
    // inventories, processing state, per-floor settings or residents are rebuilt.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class FractionatorTower : KMonoBehaviour
    {
        [Serialize] TowerConstruction construction;
        public TowerConstruction Plan => construction ?? (construction=new TowerConstruction());
        public CellOffset NextOrigin => new CellOffset(0,Plan.Height);
        public CellOffset CapOrigin => new CellOffset(0,Plan.TopOffset);
        public int BasePortCell(int slot) => GetComponent<ChemPorts>().Cell(slot);

        public bool TryPreview(int left,int width,int rise,out int origin)
        {
            origin=-1;
            var building=GetComponent<Building>();
            if(building==null)return false;
            int root=building.NaturalBuildingCell();
            return Grid.IsWorldValidCell(root) &&
                Plan.TrySite(root,Grid.WidthInCells,Grid.HeightInCells,left,width,rise,
                    c=>Grid.IsWorldValidCell(c) && Grid.WorldIdx[c]==Grid.WorldIdx[root] &&
                       !Grid.Solid[c] && Grid.Objects[c,(int)ObjectLayer.Building]==null,out origin);
        }

        // Recheck native placement/technology/work-site restrictions at order time.
        public bool TryQueueAbove(int left,int width,int rise,Func<int,bool> permitted,out long order)
        {
            order=0;
            int next=Plan.Floors+1,offset=Plan.Height;
            return permitted!=null && TryPreview(left,width,rise,out int origin) && permitted(origin) &&
                Plan.TryQueue(next,offset,rise,true,out order);
        }
    }
}
