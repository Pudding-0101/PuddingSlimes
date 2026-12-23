using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        [Serialize] bool ultimateStarted, resting;
        [Serialize] double starEnergy, daylight, summon, resin, restTimer;
        [Serialize] int budgetDay=-1;
        [Serialize] float eaten, ventElapsed, solarPause;
        private float scanIn;
        private Pickupable mealTarget;
        private int standCell=-1;
        private bool skyVisible, sunny, dark, doingTask, asked;
        private readonly List<FeederSpot> feederSpots=new List<FeederSpot>();
        private float feederReachIn;
        private int feederWorld=-1, missedMeals;
        internal enum Task { Free, Sun, Night, Vent, Rest, Feed }
        internal bool Calling => !baby && summon>=1 && skyVisible && !Held && !Splitting;
        internal bool Meditating => dark && !Held && !Splitting;
        internal bool Shining => sunny && !Held && !Splitting;
        internal bool Resting => resting && !Held && !Splitting;
        internal bool Venting => UltimateRules.CanVent(resin) && !Held && !Splitting && !deathStarted;
        internal int StandCell => standCell;
        internal Task Activity {
            get {
                if(!ultimateStarted || deathStarted || paid || Held || Splitting)return Task.Free;
                if(species.Star)return Meditating || Calling ? Task.Night : Shining && solarPause<=0 ? Task.Sun : Task.Free;
                if(Venting)return Task.Vent;
                if(resting)return Task.Rest;
                return mealTarget && standCell>=0 ? Task.Feed : Task.Free;
            }
        }
        void SetupUltimate()
        {
            // Keep the crystal configuration while suppressing the permanently
            // empty breeding gauge for species that cannot lay eggs.
            var fertility=Db.Get().Amounts.Fertility.Lookup(gameObject);
            if(fertility!=null) fertility.hide=true;
            if(!ultimateStarted)
            {
                ultimateStarted=true;
                starEnergy=species.Capacity*.9d;
                energy.value=(float)starEnergy*1000;
            }
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(UltimateActivity.WorkTag,
                o=>((SlimeLife)o).Activity!=Task.Free,this);
            if(species.Experiment) Swell();
        }
        void InheritUltimate(SlimeLife child)
        {
            budgetDay=child.budgetDay;
            starEnergy=child.starEnergy;
            daylight=child.daylight;
            resin=child.resin;
            eaten=child.eaten;
            energy.value=child.energy.value;
            if(species.Experiment)Swell();
        }
        string UltimateDetails()
        {
            if(species.Star)return StarTooltip(true);
            return SlimeText.Pick("本周期已吸食 ","Eaten this cycle  ")+eaten.ToString("0.##")+" / "+(baby?"3":"30")+SlimeText.Pick(" kg。树液储量 "," kg. Stored Sap  ")+
                resin.ToString("0.##")+SlimeText.Pick(" kg。\n"," kg.\n")+(Venting?SlimeText.Pick("准备排出 100 kg 树液。","Ready to release 100 kg of Sap."):resting?SlimeText.Pick("休眠中，持续发现可达食物 5 秒后醒来。","Dormant. Wakes when food stays within reach for 5 seconds."):
                mealTarget?SlimeText.Pick("正在寻找 ","Looking for ")+mealTarget.gameObject.GetProperName()+SlimeText.Pick("。","."):SlimeText.Pick("等待地面或小动物喂食器中可达的食物。","Waiting for reachable food on the ground or in a Critter Feeder."));
        }
        void TickUltimate(float dt)
        {
            int cell=Grid.PosToCell(this);
            if(!Grid.IsValidCell(cell) || Splitting || Held)
            {
                if(doingTask || asked)StopUltimate();
                restTimer=0;
                return;
            }
            int today=GameClock.Instance.GetCycle();
            if(budgetDay!=today){budgetDay=today;daylight=0;eaten=0;}
            if(species.Star)
            {
                dark=GameClock.Instance.IsNighttime();
                int lux=Grid.LightIntensity[cell];
                sunny=!dark && lux>=UltimateRules.MinLux;
                skyVisible=Grid.ExposedToSunlight[cell]>0 && gameObject.GetMyWorld()?.IsModuleInterior==false;
                solarPause=Mathf.Max(0,solarPause-dt);
                UltimateRules.SkyStep(dark,!baby,skyVisible,lux,dt,ref starEnergy,ref daylight,ref summon);
                energy.value=(float)(starEnergy*1000);
            }
            else if(!Venting)
            {
                scanIn-=dt;
                feederReachIn=Mathf.Max(0f,feederReachIn-dt);
                if(!ValidFood(mealTarget) || !UnderFoot(mealTarget,standCell)) {mealTarget=null;standCell=-1;}
                if(scanIn<=0)
                {
                    scanIn=1;
                    if(!doingTask || !mealTarget || resting)FindMeal(cell);
                }
                resting=UltimateRules.Rest(resting,energy.value<=0,mealTarget!=null,dt,ref restTimer);
            }
            bool ready=Activity!=Task.Free;
            if(ready && !asked && !doingTask)Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
            asked=ready;
        }
        internal void BeginUltimate(){doingTask=true;}
        internal void StopUltimate()
        {
            if(species.Star)LightLevel(0);
            doingTask=asked=false;
        }
        internal void FinishSun(){solarPause=12;}
        internal void LightLevel(int lux)
        {
            if(baby)return;
            var l=GetComponent<Light2D>();
            if(l!=null && l.Lux!=lux){l.Lux=lux;l.FullRefresh();}
        }
        internal void CallStar()
        {
            // Recheck the current sky after the wind-up. A blocked or interrupted cast keeps its charge.
            if(Calling && Starfall.Launch(gameObject))summon=0;
        }
        bool ValidFood(Pickupable item)
        {
            if(!item || !item.gameObject.activeInHierarchy ||
               item.UnreservedFetchAmount<=0 || item.wasAbsorbed)return false;
            var edible=item.GetComponent<Edible>();
            if(!edible || edible.Calories<=0)return false;
            int cell=FeederSupport.FoodCell(item);
            if(!Grid.IsValidCell(cell) || !Grid.IsValidCellInWorld(cell,gameObject.GetMyWorldId()) || Grid.Solid[cell])return false;
            float kg=UltimateRules.Bite(item.UnreservedFetchAmount,eaten,baby);
            int floor=Grid.CellBelow(cell);
            if(!Grid.IsValidCell(floor) || !Grid.Solid[floor])return false;
            if(item.OnTake==null && kg<item.FetchTotalAmount)return false;
            return kg>0 && (edible.MassPerUnit==1 || kg>=edible.MassPerUnit);
        }
        bool UnderFoot(Pickupable item,int foot)
        {
            if(!item || !Grid.IsValidCell(foot))return false;
            int food=FeederSupport.FoodCell(item);
            return Grid.IsValidCell(food) && (food==foot || (!baby && food==Grid.CellRight(foot) && food/Grid.WidthInCells==foot/Grid.WidthInCells));
        }
        struct Search
        {
            public SlimeLife owner;
            public Navigator nav;
            public int cost,origin;
            public int cachedCell,cachedCost,cachedCell2,cachedCost2;
        }
        static Util.IterationInstruction VisitFood(object obj,ref Search search)
        {
            var item=obj as Pickupable;
            var life=search.owner;
            if(!life.ValidFood(item))return Util.IterationInstruction.Continue;
            int food=FeederSupport.FoodCell(item);
            for(int i=0;i<(life.baby?1:2);i++)
            {
                int foot=i==0?food:Grid.CellLeft(food);
                if(!life.UnderFoot(item,foot) || Grid.Solid[foot])continue;
                int cost;
                if(foot==search.origin) cost=0;
                // Two recent foot cells: the food cell and its left neighbour alternate
                // for every item in a stack/store, so both reuse one navigation query.
                else if(foot==search.cachedCell) cost=search.cachedCost;
                else if(foot==search.cachedCell2) cost=search.cachedCost2;
                else
                {
                    cost=search.nav.GetNavigationCost(foot);
                    search.cachedCell2=search.cachedCell;search.cachedCost2=search.cachedCost;
                    search.cachedCell=foot;search.cachedCost=cost;
                }
                if(cost<0 || cost>=search.cost)continue;
                search.cost=cost;life.standCell=foot;life.mealTarget=item;
                if(cost==0)return Util.IterationInstruction.Halt;
            }
            return Util.IterationInstruction.Continue;
        }
        struct FeederSpot
        {
            public CreatureFeeder feeder;
            public int x, y;
        }
        static Util.IterationInstruction VisitFeeder(CreatureFeeder feeder, ref Search search)
        {
            if(!feeder || feeder.storages==null)return Util.IterationInstruction.Continue;
            foreach(var storage in feeder.storages)
            {
                if(!storage)continue;
                foreach(var stored in storage.items)
                {
                    if(!stored)continue;
                    var item=stored.GetComponent<Pickupable>();
                    if(!item || item.storage!=storage)continue;
                    if(VisitFood(item,ref search)==Util.IterationInstruction.Halt)return Util.IterationInstruction.Halt;
                }
            }
            return Util.IterationInstruction.Continue;
        }
        void RefreshFeederSpots()
        {
            feederSpots.Clear();
            feederWorld=gameObject.GetMyWorldId();
            foreach(var feeder in Components.CreatureFeeders.GetItems(feederWorld))
            {
                // Snapshot feeder target cells so a search only walks nearby feeders
                // instead of re-reading every feeder's components and storage lists.
                if(!feeder || feeder.gameObject.PrefabID().Name!=CreatureFeederConfig.ID || feeder.storages==null)continue;
                var target=feeder.GetTargetFeederCell();
                feederSpots.Add(new FeederSpot{feeder=feeder,x=target.x,y=target.y});
            }
        }
        void FindMeal(int cell)
        {
            mealTarget=null;standCell=-1;
            if(UltimateRules.Bite(5,eaten,baby)<=0){missedMeals=0;return;}
            var search=new Search{owner=this,nav=GetComponent<Navigator>(),origin=cell,cost=int.MaxValue,cachedCell=Grid.InvalidCell,cachedCell2=Grid.InvalidCell};
            var p=Grid.PosToXY(transform.GetPosition());
            if(feederReachIn<=0f || feederWorld!=gameObject.GetMyWorldId())
            {
                RefreshFeederSpots();
                feederReachIn=5f+(GetInstanceID()&7)*0.125f;
            }
            // Try no-walk food first (this is the old cost==0 halt): feeders whose
            // target is in this cell or its right neighbour, then loose items here.
            // Anything with a positive nav cost still goes through the full search below.
            for(int i=0;i<feederSpots.Count;i++)
            {
                var spot=feederSpots[i];
                if(!spot.feeder || spot.y!=p.y || (spot.x!=p.x && spot.x!=p.x+1))continue;
                var target=spot.feeder.GetTargetFeederCell();
                if(Math.Abs(target.x-p.x)>1 || Math.Abs(target.y-p.y)>1)continue;
                if(VisitFeeder(spot.feeder,ref search)==Util.IterationInstruction.Halt){missedMeals=0;return;}
            }
            for(int i=0;i<(baby?1:2);i++)
            {
                int nearCell=i==0?cell:Grid.CellRight(cell);
                if(!Grid.IsValidCell(nearCell) || !Grid.IsValidCellInWorld(nearCell,gameObject.GetMyWorldId()) ||
                   nearCell/Grid.WidthInCells!=cell/Grid.WidthInCells)continue;
                var first=Grid.Objects[nearCell,(int)ObjectLayer.Pickupables];
                var head=first?first.GetComponent<Pickupable>():null;
                for(var node=head?.objectLayerListItem;node!=null;node=node.nextItem)
                    if(VisitFood(node.pickupable,ref search)==Util.IterationInstruction.Halt){missedMeals=0;return;}
            }
            // The quick pass only acts on cost 0. Discard its partial result and run
            // the original full search so target selection stays exactly the same.
            mealTarget=null;standCell=-1;search.cost=int.MaxValue;
            // Stored food isn't on the loose-pickupables layer. Prefer reachable feeders
            // just as SolidConsumerMonitor does. Never search lockers or fetch inventories.
            for(int i=0;i<feederSpots.Count;i++)
            {
                var spot=feederSpots[i];
                if(!spot.feeder || Math.Abs(spot.x-p.x)>32 || Math.Abs(spot.y-p.y)>32)continue;
                var target=spot.feeder.GetTargetFeederCell();
                if(Math.Abs(target.x-p.x)>32 || Math.Abs(target.y-p.y)>32)continue;
                if(VisitFeeder(spot.feeder,ref search)==Util.IterationInstruction.Halt){missedMeals=0;return;}
            }
            if(mealTarget){missedMeals=0;return;}
            var g=GameScenePartitioner.Instance;
            int x=Math.Max(0,p.x-32),y=Math.Max(0,p.y-32);
            g.VisitEntries(x,y,Math.Min(p.x+33,Grid.WidthInCells)-x,Math.Min(p.y+33,Grid.HeightInCells)-y,
                g.pickupablesLayer,VisitFood,ref search);
            if(mealTarget){missedMeals=0;return;}
            // Nothing in reach: back off a little (staggered per critter) instead of
            // rescanning the same area for every hungry critter every second.
            if(missedMeals<8)missedMeals++;
            scanIn=Mathf.Min(1f+missedMeals,3f)+(GetInstanceID()&3)*0.125f;
        }
        internal bool AtFood => !Held && !Splitting && ValidFood(mealTarget) && UnderFoot(mealTarget,Grid.PosToCell(this));
        internal void Bite()
        {
            if(!AtFood)return;
            var food=mealTarget;
            mealTarget=null;standCell=-1;scanIn=.2f;missedMeals=0;
            float kg=UltimateRules.Bite(food.UnreservedFetchAmount,eaten,baby);
            var source=food.storage;
            var portion=food.Take(kg);
            if(!portion)return;
            var edible=portion.GetComponent<Edible>();
            float taken=portion.GetComponent<PrimaryElement>().Mass;
            float calories=edible.Calories;
            eaten+=taken;
            resin+=UltimateRules.Resin(calories/1000d);
            energy.value=Mathf.Min(energy.GetMax(),energy.value+calories);
            // Invalidate the portion synchronously before another critter scans the same cell.
            portion.gameObject.SetActive(false);
            Util.KDestroyGameObject(portion.gameObject);
            // Take already notifies storage on both EntitySplitter.Split and Storage.Remove.
            if(source)source.Trigger((int)GameHashes.AteFromStorage,gameObject);
            Swell();
        }
        void Swell()
        {
            if(!anim)return;
            float f=(float)Math.Min(1,resin/100);
            anim.animWidth=1+.085f*f;anim.animHeight=1+.052f*f;anim.SetDirty();
        }
        internal void ResumeVent()
        {
            if(ventElapsed>0)anim.SetElapsedTime(Mathf.Min(ventElapsed,1.91f));
        }
        internal void Vent()
        {
            int cell=Grid.PosToCell(this);
            if(!Venting || !Grid.IsValidCell(cell) || Grid.Solid[cell] || FallingWater.instance==null)return;
            var liquid=ElementLoader.FindElementByHash(SimHashes.Resin);
            if(liquid==null || !liquid.IsLiquid)return;
            FallingWater.instance.AddParticle(cell,liquid.idx,100f,GetComponent<PrimaryElement>().Temperature,byte.MaxValue,0);
            resin=UltimateRules.AfterVent(resin);
            ventElapsed=0;
            Swell();
        }
    }

    public sealed class UltimateActivity : GameStateMachine<UltimateActivity,UltimateActivity.Instance,IStateMachineTarget,UltimateActivity.Def>
    {
        internal static readonly Tag WorkTag=TagManager.Create("PuddingUltimateActivity");
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            internal SlimeLife Life => GetComponent<SlimeLife>();
            public Instance(Chore<Instance> chore,Def def) : base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,WorkTag);
            }
        }
        public State select,walk,open,suck,chew,vent,ventDone,sleep,asleep,wake,sun,charging,lower,
            rise,meditate,call,flash,land,done;
        public override void InitializeStates(out BaseState start)
        {
            start=select;
            root.Enter(s=>s.Life.BeginUltimate()).Exit(s=>s.Life.StopUltimate());
            select.Enter(s=>{
                switch(s.Life.Activity){
                    case SlimeLife.Task.Sun:s.GoTo(sun);break;
                    case SlimeLife.Task.Night:s.GoTo(rise);break;
                    case SlimeLife.Task.Vent:s.GoTo(vent);break;
                    case SlimeLife.Task.Rest:s.GoTo(sleep);break;
                    case SlimeLife.Task.Feed:s.GoTo(s.Life.AtFood?open:walk);break;
                    default:s.GoTo(done);break;
                }
            });
            walk.MoveTo(s=>s.Life.StandCell,open,done)
                .Transition(done,s=>s.Life.Activity!=SlimeLife.Task.Feed,UpdateRate.SIM_200ms);
            open.EnterTransition(done,s=>!s.Life.AtFood).PlayAnim("eat_pre").OnAnimQueueComplete(suck);
            suck.EnterTransition(done,s=>!s.Life.AtFood).PlayAnim("suction_loop").OnAnimQueueComplete(chew);
            chew.Enter(s=>s.Life.Bite()).PlayAnim("eat_pst").OnAnimQueueComplete(done);
            vent.PlayAnim("poop").Enter(s=>s.Life.ResumeVent()).OnAnimQueueComplete(ventDone);
            ventDone.Enter(s=>{s.Life.Vent();s.GoTo(s.Life.Venting?vent:done);});
            sleep.PlayAnim("sleep_pre").OnAnimQueueComplete(asleep);
            asleep.PlayAnim("sleep_loop",KAnim.PlayMode.Loop).Transition(wake,s=>!s.Life.Resting,UpdateRate.SIM_200ms);
            wake.PlayAnim("sleep_pst").OnAnimQueueComplete(done);
            sun.PlayAnim("solar_pre").OnAnimQueueComplete(charging);
            charging.PlayAnim("solar_loop").Transition(lower,s=>!s.Life.Shining,UpdateRate.SIM_200ms).OnAnimQueueComplete(lower);
            lower.Enter(s=>s.Life.FinishSun()).PlayAnim("solar_pst").OnAnimQueueComplete(done);
            rise.PlayAnim("astral_pre").OnAnimQueueComplete(meditate);
            meditate.PlayAnim("astral_loop",KAnim.PlayMode.Loop)
                .Transition(call,s=>s.Life.Calling,UpdateRate.SIM_200ms)
                .Transition(land,s=>!s.Life.Meditating,UpdateRate.SIM_200ms);
            call.Enter(s=>s.Life.LightLevel(900)).PlayAnim("astral_call").OnAnimQueueComplete(flash);
            flash.Enter(s=>{s.Life.CallStar();s.Life.LightLevel(2100);}).PlayAnim("astral_release").OnAnimQueueComplete(land);
            land.Enter(s=>s.Life.LightLevel(0)).PlayAnim("astral_pst").OnAnimQueueComplete(done);
            done.PlayAnim("idle_loop",KAnim.PlayMode.Loop).BehaviourComplete(WorkTag);
        }
    }
}
