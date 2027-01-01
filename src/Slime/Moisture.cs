using System;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        private int pool=-1;
        private float scanPool;
        internal int Pool => pool;
        private BubbleFlight bathFlight;
        private bool refillBath;
        internal void BindBathFlight() { if(species.Bubble) bathFlight=GetComponent<BubbleFlight>(); }
        private bool LowFoam => bathFlight!=null && bathFlight.Foam<Rules.TakeoffFoam;
        internal bool NeedPool => species.SeeksMoisture && ((moistFor<=0 && richFor<=0) || LowFoam) &&
            (bathFlight==null || bathFlight.Done) && !Held && !Splitting && !paid && !deathStarted && !RanchBusy;
        internal bool CanVisit => NeedPool && PoolStand(pool);

        static readonly SimHashes bathLiquid=Chemistry.WetIds.HashOf(Chemistry.WetIds.Rich);
        static readonly SimHashes basicLiquid=Chemistry.WetIds.HashOf(Chemistry.WetIds.Nutrient);
        internal bool InBath => species.Bubble && !Held && (bathFlight==null || bathFlight.Done) &&
            TouchingPool(Grid.PosToCell(gameObject)) && !GetComponent<Navigator>().IsMoving();
        bool TouchingPool(int cell) => Grid.IsWorldValidCell(cell) && (IsWet(cell) || PoolStand(cell));

        bool IsWet(int cell)
        {
            if(species.Bubble || species.Key=="Resin")
            {
                if(!Grid.IsWorldValidCell(cell))return false;
                var liquid=Grid.Element[cell].id;
                if(liquid!=bathLiquid && (species.Bubble || liquid!=basicLiquid))return false;
                float full=Grid.Element[cell].defaultValues.mass;
                return full>0 && Grid.Mass[cell]>=full*.35f;
            }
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
        // Separate timers prevent a basic bath from extending the stronger effect.
        internal int ResinBonus => richFor>0 ? 2 : moistFor>0 ? 1 : 0;
        void TickResinBath(int cell,float dt)
        {
            double active=Math.Min(richFor,dt);
            richFor=Math.Max(0,richFor-dt);
            if(!Held && Grid.IsWorldValidCell(cell))
            {
                int liquid=IsWet(cell)?cell:PoolStand(cell)?Grid.CellBelow(cell):-1;
                if(liquid>=0){
                    if(Grid.Element[liquid].id==bathLiquid){
                        richFor=Rules.Cycle;
                        active=dt;
                    }else moistFor=Rules.Cycle;
                }
            }
            if(baby || Splitting || active<=0)return;
            // The serialized exposure accumulator is otherwise used by light/radiation species only.
            exposure+=active;
            int steps=(int)(exposure/60d);
            if(steps>0 && ShiftToBubble(steps*.01f))exposure-=steps*60d;
        }
        void TickMoisture(float dt)
        {
            int cell=Grid.PosToCell(gameObject);
            refillBath=false;
            moistFor=Math.Max(0,moistFor-dt);
            if(species.Key=="Resin") TickResinBath(cell,dt);
            else if(species.Bubble ? InBath : !Held && TouchingPool(cell))
            {
                // A bath used to finish VisitPool on the first tick across the pool edge.
                // Let navigation finish first. Align only the resting bath column,
                // preserving the surface controller's height and any animation offset.
                if(species.Bubble && !RanchBusy && !Splitting && !paid && !deathStarted &&
                   !GameComps.Gravities.Has(gameObject) && PoolStand(cell)){
                    var pos=transform.GetPosition();
                    float center=Grid.CellToPosCBC(cell,Grid.SceneLayer.Creatures).x;
                    if(Math.Abs(pos.x-center)>.001f){
                        pos.x=center;
                        transform.SetPosition(pos);
                    }
                }
                moistFor=Rules.Cycle;
                refillBath=LowFoam;
                bathFlight?.Bathe();
            }
            if(!NeedPool || !Grid.IsWorldValidCell(cell) || SlimeSurface.Wet(cell))
            {
                pool=-1;
                if(species.Bubble && moistFor>0 && !LowFoam) scanPool=0;
                return;
            }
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
