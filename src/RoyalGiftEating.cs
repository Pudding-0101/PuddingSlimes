using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class RoyalCall
    {
        // Only committed affinity, cycle and consumed kilograms persist. A save in the
        // middle of a walk or chew must find a real portion again on reload.
        private Pickupable core;
        private int coreCell=Grid.InvalidCell,standCell=Grid.InvalidCell;
        private float scanIn;
        private bool eating;
        internal int AffinityTenths => affinity*10+affinityRemainder;
        internal int CoreCell => standCell;
        internal bool HasCore => core!=null;
        internal bool AtCore => CanEatCore && ValidCore(core,out _) &&
            Grid.PosToCell(core)==coreCell && Touching(Grid.PosToCell(gameObject),coreCell);

        private static bool Touching(int foot,int food)
        {
            if(!Grid.IsValidCell(foot) || !Grid.IsValidCell(food) || Grid.Solid[foot] ||
               Grid.IsSubstantialLiquid(food) || !SlimeSurfaceGrids.SurfaceValidator.Passable(food)) return false;
            return foot==food || (Grid.CellRow(foot)==Grid.CellRow(food) && Math.Abs(foot-food)==1);
        }
        internal void FaceCore()
        {
            if(AtCore) GetComponent<Facing>()?.Face(core.transform.GetPosition());
        }

        private static readonly Dictionary<Tag,RoyalGift> portions=MakePortions();
        private static Dictionary<Tag,RoyalGift> MakePortions()
        {
            var all=new Dictionary<Tag,RoyalGift>();
            foreach(var gift in RoyalGift.All) all.Add(gift.id,gift);
            return all;
        }

        private bool ValidCore(Pickupable item,out RoyalGift gift)
        {
            gift=default;
            if(!item || !item.gameObject.activeInHierarchy || item.wasAbsorbed || item.storage!=null ||
                !portions.TryGetValue(item.KPrefabID.PrefabTag,out gift) ||
                item.gameObject.HasTag(GameTags.Stored) ||
                !gift.HasPortion(item.UnreservedFetchAmount,item.FetchTotalAmount,item.OnTake!=null)) return false;
            int cell=Grid.PosToCell(item);
            if(!Grid.IsValidCellInWorld(cell,gameObject.GetMyWorldId()) || Grid.Solid[cell]) return false;
            int floor=Grid.CellBelow(cell);
            if(!Grid.IsValidCell(floor) || (!Grid.Solid[floor] && !Grid.FakeFloor[floor])) return false;
            if(item.TryGetComponent<RainbowExposure>(out var exposure) && exposure.ConversionLocked) return false;
            // Fallers also contains landed debris listening for floor removal.
            return !GameComps.Gravities.Has(item.gameObject);
        }

        private struct CoreSearch
        {
            internal RoyalCall owner;
            internal Navigator nav;
            internal int origin,cost;
        }

        private static Util.IterationInstruction Visit(object obj,ref CoreSearch search)
        {
            var item=obj as Pickupable;
            if(!search.owner.ValidCore(item,out _)) return Util.IterationInstruction.Continue;
            int cell=Grid.PosToCell(item);
            // Never require a fresh path probe for a bite already within reach.
            for(int i=0;i<3;i++)
            {
                int foot=i==0?cell:i==1?Grid.CellLeft(cell):Grid.CellRight(cell);
                if(!Touching(foot,cell)) continue;
                int cost=foot==search.origin ? 0 : search.nav.GetNavigationCost(foot);
                if(cost<0 || cost>=search.cost) continue;
                search.owner.core=item;
                search.owner.coreCell=cell;
                search.owner.standCell=foot;
                search.cost=cost;
                if(cost==0) return Util.IterationInstruction.Halt;
            }
            return Util.IterationInstruction.Continue;
        }

        private void SeekCore(float dt)
        {
            if(!CanEatCore) return;
            if(core!=null)
            {
                if(ValidCore(core,out _) && Grid.PosToCell(core)==coreCell &&
                    (eating || AtCore || GetComponent<Navigator>().CanReach(standCell))) return;
                ClearCore();
            }
            if(eating || (scanIn-=dt)>0) return;
            scanIn=1;
            var partition=GameScenePartitioner.Instance;
            int cell=Grid.PosToCell(this);
            if(partition==null || !Grid.IsValidCell(cell)) return;
            var q=new CoreSearch{owner=this,nav=GetComponent<Navigator>(),origin=cell,cost=int.MaxValue};
            // Check loose items underfoot first, including stacked pickups hidden
            // behind the princess. World partition queries handle distant items.
            var first=Grid.Objects[cell,(int)ObjectLayer.Pickupables];
            var head=first?first.GetComponent<Pickupable>():null;
            for(var node=head?.objectLayerListItem;node!=null;node=node.nextItem)
                if(Visit(node.pickupable,ref q)==Util.IterationInstruction.Halt) break;
            var p=Grid.PosToXY(transform.GetPosition());
            int x=Math.Max(0,p.x-32),y=Math.Max(0,p.y-32);
            if(!HasCore) partition.VisitEntries(x,y,Math.Min(p.x+33,Grid.WidthInCells)-x,Math.Min(p.y+33,Grid.HeightInCells)-y,
                partition.pickupablesLayer,Visit,ref q);
            if(core!=null) Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }

        private void ClearCore()
        {
            core=null;
            coreCell=standCell=Grid.InvalidCell;
            scanIn=1;
        }

        internal void BeginRequest() { eating=HasCore; }
        internal void EndRequest()
        {
            if(eating) ClearCore();
            eating=false;
            StopCall();
        }

        internal bool SwallowCore()
        {
            // Recheck the exact stack on the last frame, including reservations
            // by other critters/duplicants. No events enter the calorie monitor.
            if(!eating || !AtCore || !ValidCore(core,out var gift)) return false;
            int cycle=GameClock.Instance.GetCycle();
            int used=RoyalGift.Eaten(cycle,lastCycle,coreKgToday);
            if(used+gift.kg>RoyalGift.DailyKg) return false;
            var portion=core.Take(gift.kg);
            if(!portion || !Mathf.Approximately(portion.PrimaryElement.Mass,gift.kg)) return false;
            coreKgToday=used+gift.kg;
            lastCycle=cycle;
            int updated=gift.AwardTenths(AffinityTenths);
            affinity=updated/10;
            affinityRemainder=updated%10;
            ClearCore();
            // The sap tree tests RainbowExposure.Available in the same frame.
            // Mark the removed portion unavailable before deferred destruction.
            portion.gameObject.AddTag(GameTags.Stored);
            portion.gameObject.SetActive(false);
            Util.KDestroyGameObject(portion.gameObject);
            return true;
        }
    }
}

