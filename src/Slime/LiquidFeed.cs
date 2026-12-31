using System;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // A stand cell is a navigation destination. The source is looked up again
        // on each sip because a pool can drain, flow or change its top layer.
        int liquidStand=-1;
        int limitedScans;
        float liquidScan;
        bool liquidBusy,sipping;
        internal int LiquidStand => liquidStand;

        bool LiquidSource(int stand,out int source)
        {
            source=-1;
            if(!Grid.IsWorldValidCell(stand) || Grid.Solid[stand] || SlimeSurface.Wet(stand)) return false;
            int c=stand;
            if(!Grid.IsLiquid(c))
            {
                if(!SlimeSurface.Afloat(c)) return false;
                c=Grid.CellBelow(stand);
            }
            if(Grid.Mass[c]<=0) return false;
            var e=Grid.Element[c].id;
            if(species.Key=="Mossy" ? e!=SimHashes.Water :
                e!=SimHashes.PhytoOil && e!=SimHashes.SugarWater && e!=SimHashes.NaturalResin) return false;
            source=c;
            return true;
        }

        LiquidQuery liquidQuery;
        sealed class LiquidQuery : SearchRoute
        {
            readonly SlimeLife owner;
            internal int destination=-1;
            bool limited;
            internal LiquidQuery(SlimeLife life):base(128){owner=life;}
            internal void Find(Navigator nav,int start,bool full){
                destination=-1;
                limited=!full;
                Search(nav,start,!full);
            }
            protected override bool ReplayValid(Navigator nav)=>destination<0 || nav.CanReach(destination);
            protected override bool StopAfter(int visited)=>limited && visited>=128;
            protected override void ClearMatch(){destination=-1;}
            protected override bool Match(int cell)
            {
                if(!owner.LiquidSource(cell,out _))return false;
                destination=cell;
                return true;
            }
        }

        bool WantsLiquid => !paid && !deathStarted && !Splitting && !Held &&
            (species.Key=="Mossy" ? water<180 : NeedsMeal) && !RanchBusy;
        internal bool CanSeekLiquid => WantsLiquid && LiquidSource(liquidStand,out _);
        internal bool CanSip => !paid && !deathStarted && !Splitting && !Held && !RanchBusy &&
            Grid.PosToCell(gameObject)==liquidStand && LiquidSource(liquidStand,out _) &&
            (species.Key=="Mossy" ? water<199.999f : energy.value<energy.GetMax()-1f);

        internal void BeginLiquid() {liquidBusy=true;}
        internal void Sip(bool active) {sipping=active;}
        internal void EndLiquid()
        {
            liquidBusy=sipping=false;
            liquidStand=-1;
            liquidScan=.8f;
        }

        void TickLiquid(int cell,float dt,bool moss)
        {
            if(liquidBusy)
            {
                if(sipping && !pending && CanSip && LiquidSource(cell,out int source))
                    TakeLiquid(source,dt,moss);
                return;
            }
            if(!WantsLiquid) {liquidQuery?.Invalidate();liquidStand=-1;liquidScan=0;return;}
            if(liquidStand>=0 && LiquidSource(liquidStand,out _) &&
                (cell==liquidStand || GetComponent<Navigator>().CanReach(liquidStand))) return;
            liquidStand=-1;
            liquidScan-=dt;
            if(liquidScan>0 || SlimeSurface.Wet(cell)) return;
            liquidScan=1f;
            if(LiquidSource(cell,out _)) liquidStand=cell;
            else
            {
                // Avoid repeatedly scanning the same 128 nodes and starving near a distant pool.
                bool full=limitedScans>=4;
                if(liquidQuery==null)liquidQuery=new LiquidQuery(this);
                liquidQuery.Find(GetComponent<Navigator>(),cell,full);
                liquidStand=liquidQuery.destination;
                limitedScans=full || liquidStand>=0 ? 0 : limitedScans+1;
            }
            if(liquidStand>=0) Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }

        void TakeLiquid(int cell,float dt,bool moss)
        {
            var e=Grid.Element[cell];
            float perKg=Species.ResinCaloriesPerKg(e.id==SimHashes.PhytoOil);
            float room=moss ? 200-water : (energy.GetMax()-energy.value)/perKg;
            float mass=Math.Min(Grid.Mass[cell],Math.Min(4f*dt,room));
            if(mass<=0) return;
            pending=true;
            var h=Game.Instance.massConsumedCallbackManager.Add((result,data)=>{
                if(this==null) return;
                pending=false;
                if(result.mass<=0 || paid || deathStarted) return;
                if(moss) water=Math.Min(200,water+result.mass);
                // CreatureCalorieMonitor awards these calories. Do not also apply a delta.
                else gameObject.BoxingTrigger((int)GameHashes.CaloriesConsumed,
                    new CreatureCalorieMonitor.CaloriesConsumedEvent{tag=e.tag,calories=result.mass*perKg});
            },null,"SlimeAbsorb");
            SimMessages.ConsumeMass(cell,e.id,mass,1,1,h.index);
        }
    }
}
