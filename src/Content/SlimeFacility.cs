using System;
using UnityEngine;

namespace Pudding.Slimes
{
    // Track the chore's own reserved feeder. The monitor clears its candidate
    // when milk is consumed, before the post animation finishes.
    [HarmonyLib.HarmonyPatch(typeof(DrinkMilkStates),nameof(DrinkMilkStates.InitializeStates))]
    static class SlimeDrinkGuard
    {
        static void Postfix(DrinkMilkStates __instance)
        {
            __instance.drink.Enter(s=>{
                var life=Own.Of(s.gameObject);
                if(life!=null)life.BeginMilk();
            }).Exit(s=>{
                var life=Own.Of(s.gameObject);
                if(life!=null)life.drinkingMilk=false;
            }).Update("CheckSlimeDrink",(s,dt)=>{
                var life=Own.Of(s.gameObject);
                if(life==null)return;
                var target=s.sm.targetMilkFeeder.Get(s);
                var feeder=target?target.GetSMI<MilkFeeder.Instance>():null;
                int actual=Grid.PosToCell(life.gameObject);
                int expected=feeder==null?Grid.InvalidCell:s.GetSMI<DrinkMilkMonitor.Instance>().GetDrinkCellOf(feeder,s.critterIsCramped);
                if(life.EndStaleDrink(actual,expected,dt))
                    s.GoTo(s.sm.behaviourComplete);
            },UpdateRate.SIM_200ms);
        }
    }
    public sealed partial class SlimeLife
    {
        internal bool drinkingMilk;
        float drinkingSeconds;
        internal void BeginMilk(){drinkingMilk=true;drinkingSeconds=0;}
        internal bool EndStaleDrink(int actual,int expected,float dt)
        {
            drinkingSeconds+=dt;
            return drinkingSeconds>=15f || expected<0 || actual!=expected && species.Size(baby)==1;
        }
    }

    // Only the two wide adults need a local visual correction. Navigation remains on the native 2x2 grid.
    public sealed class SlimeFacility : KMonoBehaviour, ISim33ms
    {
        // A stale native target can survive a blocked path or a room edit. Never
        // reserve the condo here. Let CritterCondoStates handle that on entry.
        internal static bool ReadyForCondo(GameObject actor,ChoreConsumer consumer)
        {
            if(!consumer.RunBehaviourPrecondition(GameTags.Creatures.Behaviour_InteractWithCritterCondo))return false;
            var monitor=actor.GetSMI<CritterCondoInteractMontior.Instance>();
            var condo=monitor?.targetCondo;
            if(condo==null || !condo.gameObject || !condo.CanBeReserved())return false;
            int origin=Grid.PosToCell(actor), target=condo.GetInteractStartCell();
            if(!Grid.IsWorldValidCell(origin) || !Grid.IsValidCellInWorld(target,Grid.WorldIdx[origin]))return false;
            var rooms=Game.Instance.roomProber;
            var cavity=rooms.GetCavityForCell(origin);
            if(cavity?.room==null || rooms.GetCavityForCell(target)!=cavity)return false;
            return actor.GetComponent<Navigator>().GetNavigationCost(target)>=0;
        }

        // The native drink behaviour is registered only while looking for milk.
        // Its cooldown state unregisters it. Never reserve or choose a target here.
        internal static bool ReadyToDrink(GameObject actor)
        {
            var consumer=actor.GetComponent<ChoreConsumer>();
            if(!consumer || !consumer.RunBehaviourPrecondition(GameTags.Creatures.Behaviour_TryToDrinkMilkFromFeeder))
                return false;
            var monitor=actor.GetSMI<DrinkMilkMonitor.Instance>();
            var feeder=monitor?.targetMilkFeeder;
            if(feeder==null || !feeder.gameObject || !feeder.IsReadyToStartFeeding() || !MilkFeeder.ShouldBeOn(feeder))
                return false;
            // Between brain updates a wall, liquid change or deconstruction can
            // invalidate the previously selected target. Keep sleeping in that case.
            int origin=Grid.PosToCell(actor), station=Grid.PosToCell(feeder);
            if(!Grid.IsValidCell(origin) || !Grid.IsValidCell(station)) return false;
            var rooms=Game.Instance.roomProber;
            var pen=rooms.GetCavityForCell(origin);
            if(pen?.room?.roomType!=Db.Get().RoomTypes.CreaturePen || rooms.GetCavityForCell(station)!=pen) return false;
            int cell=monitor.GetDrinkCellOf(feeder,monitor.doesTargetMilkFeederHaveSpaceForCritter);
            if(!Grid.IsValidCellInWorld(cell,Grid.WorldIdx[origin])) return false;
            var drowning=monitor.drowningMonitor;
            if(drowning!=null && drowning.canDrownToDeath && !drowning.livesUnderWater && !drowning.IsCellSafe(cell))
                return false;
            return monitor.navigator && monitor.navigator.GetNavigationCost(cell)>=0;
        }

        internal static DrinkMilkStates.Def Drink(GameObject actor,bool wide,bool baby)
        {
            var def=new DrinkMilkStates.Def {shouldBeBehindMilkTank=baby};
            if(wide)
            {
                def.drinkCellOffsetGetFn=DrinkMilkStates.Def.DrinkCellOffsetGet_TwoByTwo;
                actor.AddOrGet<SlimeFacility>();
            }
            return def;
        }
        private KBatchedAnimController anim;
        private float applied,correction;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim=GetComponent<KBatchedAnimController>();
        }
        private void Align(float weight)
        {
            if(!anim)return;
            // The experiment keeps its resin-dependent dimensions at both stations.
            float dx=correction*weight;
            if(Math.Abs(dx-applied)>.00001f || (weight==0 && applied!=0))
            {
                var offset=anim.Offset;
                offset.x+=dx-applied;
                anim.Offset=offset;
                applied=dx;
            }
            if(weight==0)correction=0;
        }
        private static float Smooth(float value)
        {
            float t=Math.Max(0,Math.Min(1,value));
            return t*t*(3-2*t);
        }
        internal static float Weight(string name,float t)
        {
            if(name.EndsWith("_pre",StringComparison.Ordinal))
                return Smooth(t/(name=="cc_working_pre"?.65f:.90f));
            if(name.EndsWith("_pst",StringComparison.Ordinal))
                return 1-Smooth((t-.12f)/.73f);
            return 1;
        }
        internal static float DrinkOrigin(float cellCenter,bool rotated,bool facingLeft,float width)
            => cellCenter+(rotated?.34f:-.34f)+(facingLeft?.84f:-.84f)*width;
        public void Sim33ms(float dt)
        {
            if(!anim)return;
            string name=anim.CurrentAnim?.name;
            if(string.IsNullOrEmpty(name)){Align(0);return;}
            // DrinkMilkMonitor clears targetMilkFeeder at the start of the exit animation.
            if(name=="cc_working_pst" || name=="drink_pst" || name=="drink_cramped_pst")
            {
                Align(Weight(name,anim.GetPositionPercent()));
                return;
            }
            float desired;
            if(name=="cc_working" || name=="cc_working_pre")
            {
                var station=gameObject.GetSMI<CritterCondoInteractMontior.Instance>()?.targetCondo;
                if(station==null || !station.gameObject){Align(0);return;}
                desired=station.gameObject.transform.GetPosition().x;
            }
            else if(name.StartsWith("drink_",StringComparison.Ordinal))
            {
                var fountain=gameObject.GetSMI<DrinkMilkMonitor.Instance>()?.targetMilkFeeder;
                if(fountain==null || !fountain.gameObject){Align(0);return;}
                var orientation=fountain.GetComponent<Rotatable>();
                var outlet=orientation.GetRotatedCellOffset(fountain.GetDrinkCellOffset());
                int cell=Grid.OffsetCell(Grid.PosToCell(fountain),outlet);
                if(!Grid.IsValidCell(cell)){Align(0);return;}
                desired=DrinkOrigin(Grid.CellToXY(cell).x+.5f,orientation.IsRotated,anim.FlipX,anim.animWidth);
            }
            else {Align(0);return;}
            float baseline=anim.PositionIncludingOffset.x-applied;
            correction=desired-baseline;
            Align(Weight(name,anim.GetPositionPercent()));
        }
        protected override void OnCleanUp()
        {
            Align(0);
            base.OnCleanUp();
        }
    }
}
