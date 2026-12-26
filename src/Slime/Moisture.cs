using System;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        private int pool=-1;
        private float scanPool;
        internal int Pool => pool;
        internal bool NeedPool => species.SeeksMoisture && moistFor<=0 && !Held && !Splitting && !paid && !deathStarted && !RanchBusy;
        internal bool CanVisit => NeedPool && PoolStand(pool);

        bool IsWet(int cell)
        {
            bool salt=species.Key=="Tidal";
            return Grid.IsWorldValidCell(cell) && Grid.Element[cell].id==(salt?SimHashes.SaltWater:SimHashes.Water)
                && Rules.Moisture(Grid.Mass[cell],salt);
        }
        bool PoolStand(int cell) => SlimeSurface.Afloat(cell) && !Grid.IsLiquid(cell) && IsWet(Grid.CellBelow(cell));

        sealed class PoolQuery : PathFinderQuery
        {
            readonly SlimeLife owner;
            readonly int origin;
            int remaining=128;
            internal int found=-1;
            internal PoolQuery(SlimeLife owner,int origin) { this.owner=owner;this.origin=origin; }
            public override bool IsMatch(int cell,int parent,int cost)
            {
                if(Grid.GetCellRange(origin,cell)<=12 && owner.PoolStand(cell)) found=cell;
                return found>=0 || --remaining<=0;
            }
        }

        internal void VisitEnded() { pool=-1;scanPool=2f; }
        void TickMoisture(float dt)
        {
            int cell=Grid.PosToCell(gameObject);
            moistFor=Math.Max(0,moistFor-dt);
            if(!Held && Grid.IsWorldValidCell(cell) && (IsWet(cell) || PoolStand(cell))) moistFor=Rules.Cycle;
            if(!NeedPool || !Grid.IsWorldValidCell(cell) || SlimeSurface.Wet(cell)) {pool=-1;return;}
            if(pool>=0 && (!PoolStand(pool) || Grid.GetCellRange(cell,pool)>12)) pool=-1;
            if(dt<=0 || (scanPool-=dt)>0) return;
            scanPool=4f+(cell%11)*.17f;
            var nav=GetComponent<Navigator>();
            if(pool>=0 && nav.CanReach(pool)) return;
            var q=new PoolQuery(this,cell);
            nav.RunQuery(q);
            pool=q.found;
            if(pool>=0) Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
    }
}
