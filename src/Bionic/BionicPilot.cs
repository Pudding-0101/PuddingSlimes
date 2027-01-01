using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    public sealed partial class BionicLeash
    {
        [Serialize] private int[] ranks={3,3,3,3,3,3};
        // New save keys deliberately ignore the prototype's 60-second awards.
        // Keep saved point ownership so removed chips retain their settings.
        [Serialize] private int[] spentLevelPoints=new int[BionicRules.AttributeCount];
        [Serialize] private double totalWorkSeconds;
        [Serialize] private bool returning;
        internal const int MaxLevel=10;
        // Preserve every available slot. Only missing priorities start at 3.
        private void NormalizeSave(){
            int known=ranks?.Length??0;
            System.Array.Resize(ref ranks,BionicRules.StatCount);
            System.Array.Resize(ref spentLevelPoints,BionicRules.AttributeCount);
            if(double.IsNaN(totalWorkSeconds) || double.IsInfinity(totalWorkSeconds) || totalWorkSeconds<0)
                totalWorkSeconds=0;
            int budget=GrowthPoints;
            if(tier==4)NormalizeRoyalGrowth(budget);
            for(int i=0;i<BionicRules.AttributeCount;i++){
                if(i<ranks.Length)ranks[i]=i<known?BionicSchedule.Shift(ranks[i],0):3;
                int amount=spentLevelPoints[i];
                // A corrupt slot must not consume points from later valid slots.
                if(amount<0 || amount>GrowthPoints || BionicRules.Initial(tier,i)<0)amount=0;
                spentLevelPoints[i]=System.Math.Min(budget,amount);
                budget-=spentLevelPoints[i];
            }
        }
        // Older royal chassis earned two points per level. Preserve valid saves
        // within the new budget and scale only excess permanent allocations.
        // The chip allocation arrays are separate and stay with their chips.
        private void NormalizeRoyalGrowth(int budget){
            int total=0;
            for(int i=0;i<spentLevelPoints.Length;i++){
                if(spentLevelPoints[i]<0 || spentLevelPoints[i]>2*budget)spentLevelPoints[i]=0;
                total+=spentLevelPoints[i];
            }
            if(total<=budget)return;
            // Largest remainders keep the full budget without favoring early slots.
            int left=budget;
            var remainder=new int[spentLevelPoints.Length];
            for(int i=0;i<spentLevelPoints.Length;i++){
                int share=spentLevelPoints[i]*budget;
                spentLevelPoints[i]=share/total;
                remainder[i]=share%total;
                left-=spentLevelPoints[i];
            }
            for(;left>0;left--){
                int best=0;
                for(int i=1;i<remainder.Length;i++)if(remainder[i]>remainder[best])best=i;
                spentLevelPoints[best]++;
                remainder[best]=-1;
            }
        }
        internal static int Threshold(int level)=>150*level*(level+3);
        internal int Level{
            get{
                int n=0;
                while(n<MaxLevel && totalWorkSeconds>=Threshold(n+1))n++;
                return n;
            }
        }
        internal double LevelSeconds=>totalWorkSeconds-Threshold(Level);
        internal int NextCost=>Level==MaxLevel?0:600+300*Level;
        internal double LevelFraction=>Level==MaxLevel?1d:LevelSeconds/NextCost;
        internal int LevelPercent=>Level==MaxLevel?100:System.Math.Min(99,(int)(100*LevelSeconds/NextCost));
        private int FreeGrowth{
            get{
                int remaining=GrowthPoints;
                foreach(int amount in spentLevelPoints)remaining-=amount;
                return System.Math.Max(0,remaining);
            }
        }
        internal int GrowthPoints=>BionicRules.Growth(tier,Level);
        internal int Learned(int i){
            int initial=BionicRules.Initial(tier,i);
            return initial<0?-1:initial+spentLevelPoints[i];
        }
        internal int Skill(int i)=>Learned(i)<0?-1:Learned(i)+GetComponent<BionicSlots>().FixedBonus(i);
        internal float ResearchRate=>1f+System.Math.Max(0,Skill(BionicRules.Research))*Db.Get().AttributeConverters.ResearchSpeed.multiplier;
        internal float PilotRate=>1f+System.Math.Max(0,Skill(BionicRules.Piloting))*(Db.Get().AttributeConverters.PilotingSpeed?.multiplier??.025f);
        internal int Points=>FreeGrowth+GetComponent<BionicSlots>().FreePoints;
        internal int Allocation(int i)=>spentLevelPoints[i]+GetComponent<BionicSlots>().Assigned(i);
        // One visible balance. Spend permanent points first and refund removable
        // points first, without rewriting allocations on unrelated chips.
        internal bool AddPoint(int i){
            if(Learned(i)<0)return false;
            if(FreeGrowth==0)return GetComponent<BionicSlots>().AdjustPool(i,1);
            spentLevelPoints[i]++;return true;
        }
        internal bool Refund(int i){
            if(i<0 || i>=spentLevelPoints.Length)return false;
            if(GetComponent<BionicSlots>().AdjustPool(i,-1))return true;
            if(spentLevelPoints[i]<=0)return false;
            spentLevelPoints[i]--;return true;
        }
        internal void SetAllocation(int i,string text){
            if(i<0 || i>=spentLevelPoints.Length || !int.TryParse(text,out int value))return;
            int current=Allocation(i);
            int target=System.Math.Max(0,System.Math.Min(value,current+Points));
            while(current<target && AddPoint(i))current++;
            while(current>target && Refund(i))current--;
        }
        internal int Priority(int i)=>i>=ranks.Length || Learned(i)<0?0:BionicSchedule.Rank(tier,i,ranks[i]);
        internal void ShiftPriority(int i,int delta){
            if(i>=ranks.Length || Learned(i)<0)return;
            ranks[i]=BionicSchedule.Shift(ranks[i],delta);
            replan=true;pause=0;
        }
        internal void Earn(float seconds){
            if(PoweredOff || !(seconds>0) || totalWorkSeconds>=Threshold(MaxLevel) || BlockWork || battery==null ||
                !battery.HasEnergy || !battery.Visible || battery.InTransit || battery.Stranded ||
                battery.Charging || battery.InDockQueue || battery.WaitingForRoom)return;
            totalWorkSeconds=System.Math.Min(Threshold(MaxLevel),totalWorkSeconds+seconds);
        }
        internal void CountTravel(float seconds){
            // A pickup can release its chore before the loaded trip home.
            if(kind>=0 || (waitingCell<0 && cargo!=null && cargo.Loaded))Earn(seconds);
        }
        private bool replan,working;
        private float pause;
        private BionicCargo cargo;
        private readonly Dictionary<int,int> distance=new Dictionary<int,int>();
        private readonly List<int> cells=new List<int>();
        internal bool BoundTo(BionicCharger p)=>assignedPost?.Get()==p.GetComponent<KPrefabID>();
        private bool idleAtPost;
        // Complete the charge cycle before yielding the plug. Otherwise the
        // first step's energy cost immediately resurrects the forced return.
        internal void Charged(){returning=false;idleAtPost=false;pause=0;}
        internal void BeginCharge(){returning=true;idleAtPost=false;ReleaseJob();pause=0;}
        internal bool WantsCharge(BionicCharger p){
            if(PoweredOff || !BoundTo(p) || !battery.NeedsCharge)return false;
            if(kind>=0 && battery.HasEnergy && RedAlert())return false;
            if(!battery.HasEnergy || returning || battery.Low || battery.Charging)return true;
            if(cargo==null)cargo=GetComponent<BionicCargo>();
            return kind<0 && battery.TopUp && (idleAtPost || cargo.Loaded);
        }
        readonly HashSet<int> routeGoals=new HashSet<int>();
        void ExploreDelivery(int c,int first){
            routeGoals.Clear();
            routeGoals.Add(anchor);
            if(first>=0)routeGoals.Add(first);
            foreach(var d in remainingDrops)routeGoals.Add(d.at);
            Explore(c,true);
        }
        void Explore(int c,bool routed=false){
            // Delivery scans stop as soon as their few destinations are found.
            // Keep the last full search for skill warnings while hauling.
            if(routed && fullSkillMap && savedSkillCells!=null){
                savedSkillCells.Clear();
                savedSkillCells.UnionWith(cells);
            }
            fullSkillMap=false;
            ResetPath();distance.Clear();cells.Clear();start=c;
            parent[c]=c;distance[c]=0;cells.Add(c);
            if(routed && routeGoals.Remove(c) && routeGoals.Count==0)return;
            for(int n=0;n<cells.Count;n++){
                int at=cells[n];
                for(int dy=-1;dy<=1;dy++)for(int dx=dy==0?-2:-1;dx<=(dy==0?2:1);dx++){
                    if(dx==0 && (dy==0 || tier<3))continue;
                    int next=Neighbor(at,dx,dy);
                    if(parent.ContainsKey(next) || !Grid.IsValidCell(next) || !Inside(next) || !Edge(at,next))continue;
                    parent[next]=at;distance[next]=distance[at]+1;cells.Add(next);
                    if(routed && routeGoals.Remove(next) && routeGoals.Count==0)return;
                }
            }
            if(!routed){
                fullSkillMap=true;
                skillAnchor=parent.ContainsKey(anchor)?anchor:-1;
                skillWorld=world;
            }
        }
        void Route(int to){
            for(int k=to;k!=start;k=parent[k])path.Push(k);
        }
        private string DeliveryLabel(string action){
            if(job==null || seed==null)return action;
            return action+" · "+STRINGS.UI.StripLinkFormatting(seed.gameObject.GetProperName())+
                " → "+STRINGS.UI.StripLinkFormatting(job.gameObject.GetProperName())+TripLabel();
        }
        internal string Activity(){
            if(piloting)return Pick("火箭驾驶任务","Rocket pilot duty");
            if(royalTask!=null && ResearchJob(job))return Pick("研究与调查","Research and analysis");
            if(pump!=null)return Pick("手压泵取液","Drawing liquid");
            if(assignedPost?.Get()==null)return Pick("未分配 · 请在充电站勾选","Unassigned · Select at a charging station");
            bool home=Grid.PosToCell(gameObject)==anchor;
            if(returning || (home && idleAtPost && battery.TopUp))return home?Pick("等待充电","Waiting for power"):Pick("返站充电","Returning to recharge");
            if(cargo!=null && cargo.Loaded && !CarryingSupply && kind<0)return home?Pick("等待整批卸货","Waiting to unload"):Pick("返站卸货","Returning with cargo");
            if(kind<0)return home || (idleAtPost && waitingCell==Grid.PosToCell(gameObject))?Pick("站旁待命","Idle at station"):
                path.Count>0?Pick("返回指定充电站","Returning to assigned station"):Pick("待命","Idle");
            if(binSource!=null)return Pick("前往容器取料","Collecting from storage");
            if(bottleSource!=null)return working?Pick("从装瓶器取料","Collecting from bottler"):Pick("前往装瓶器","Heading to bottler");
            if(supplyList!=null)return kind==2 ?
                DeliveryLabel(carryingInput?Pick("运送建材","Delivering building materials"):Pick("前往取建材","Fetching building materials")) :
                (DeliveryLabel(carryingInput?Pick("送料","Delivering"):Pick("取料","Fetching")));
            if(kind==BionicRules.Cooking)return working?Pick("烹饪中","Cooking"):Pick("前往烹饪台","Heading to kitchen");
            if(kind==4 && job is TinkerStation)return working?Pick("制作微芯片","Making a Microchip"):Pick("前往电控站","Heading to Power Control Station");
            if(kind==4 && job is Tinkerable)return seed==null?Pick("调校发电机","Tuning generator"):
                carryingFertilizer?Pick("运送微芯片","Delivering Microchip"):Pick("前往取微芯片","Fetching Microchip");
            if(job is TinkerStation)return working?Pick("制作微肥","Making micronutrient fertilizer"):Pick("前往农业站","Heading to Farm Station");
            if(job is Tinkerable)return seed==null?Pick("照料作物","Tending crop"):
                carryingFertilizer?Pick("运送微肥","Delivering micronutrient fertilizer"):Pick("前往取微肥","Fetching micronutrient fertilizer");
            if(job is ManualDeliveryKG && job.GetComponent<TinkerStation>()!=null)
                return carryingFertilizer?Pick("向农业站补充肥料","Supplying the Farm Station"):Pick("前往取肥","Fetching fertilizer");
            if(job is ManualDeliveryKG)return DeliveryLabel(working?Pick("施肥","Fertilizing"):
                carryingFertilizer?Pick("运肥","Delivering"):Pick("取肥","Fetching"));
            if(job is PlantablePlot && !working)return CarryingSeed?Pick("携种前往种植点","Carrying seed to plot"):Pick("前往拾取种子","Fetching seed");
            if(job is Uprootable)return working?Pick("拔除作物","Uprooting"):Pick("前往拔除作物","Heading to uproot plant");
            string label=kind==0?Pick("供应","Supplying"):kind==1?Pick("挖掘","Digging"):kind==2?Pick("建造","Construction"):kind==3?(job is Harvestable?Pick("收割","Harvesting"):Pick("种植","Planting")):Pick("操作","Operating");
            return working?label:Pick("前往工作位 · ","En route · ")+label;
        }
        bool RedAlert()=>gameObject.GetMyWorld()?.IsRedAlert()==true;
        float redRetry;
        // Reserve a reachable, eligible job before giving up power or a FIFO slot.
        // A red world alert applies to ordinary jobs too, even below 20% charge.
        bool DispatchRedWork(int c,float dt){
            if(kind>=0 || !battery.HasEnergy || !battery.Visible || motion.Busy || !Supported(c) ||
                !(battery.Charging || battery.InDockQueue || battery.WaitingForRoom || returning ||
                  battery.Low || cargo.Loaded || (battery.TopUp && !Home.HasTurn(this) && (c==anchor || waitingCell>=0))))return false;
            if((redRetry-=dt)>0)return false;
            Explore(c);
            if(!parent.ContainsKey(anchor) || !Choose()){redRetry=1f;return false;}
            var post=Home;
            battery.WaitingForRoom=false;battery.InDockQueue=false;
            post.LeaveLine(this);
            // The same plug-only release as reassignment, keeping the binding.
            post.ReleaseForDismantle(GetComponent<BionicSlots>());
            battery.Travel(0f,idle:true); // refresh the queue pose without drawing power
            returning=false;idleAtPost=false;replan=false;pause=0;redRetry=0;
            Route(stand);
            return true;
        }
        internal const float IdleSearchInterval=2f;
        internal double LastIdleRequest;
        internal int IdleSearchCount {get;private set;}
        void RunCycle(int c,float dt){
            if(cargo==null)cargo=GetComponent<BionicCargo>();
            // Only the assigned post's base accepts freight. Storage remains passive
            // during both outages and charging, without taking the power queue's turn.
            if(c==anchor && cargo.Loaded && !CarryingSupply && !motion.Busy && battery.Visible){
                var dock=Home;
                if(dock.AcceptCargo(cargo,!WantsCharge(dock)))battery.WaitingForRoom=false;
            }
            if(returning && !battery.NeedsCharge)Charged();
            bool red=RedAlert();
            if(!red)redRetry=0;
            else if(DispatchRedWork(c,dt))return;
            if(battery.WaitingForRoom){
                if(cargo.Loaded && !WantsCharge(Home) && BionicRules.WaitForSpace(cargo.Carried,Home.FreeCargo))return;
                battery.WaitingForRoom=false;
                pause=0;
                if(c!=anchor && cargo.Loaded && Edge(c,anchor)){
                    ResetPath();start=c;path.Push(anchor);
                }
            }
            if(battery.InDockQueue){
                bool keep=!Home.HasTurn(this) && c==waitingCell;
                int via=keep?RearVia(c):-1;
                if(keep && (c==anchor ? SideCell(c,Home)==c : FrontSlot(c) ||
                    (via>=0 && ((Home.HasLockerBay && via%width>anchor%width) || !Home.Vacant(this,via))))){
                    WaitInLine(c,dt);return;
                }
                battery.InDockQueue=false;waitingCell=keep?c:-1;pause=0;
                battery.Travel(0f,idle:true);
            }
            if(kind<0 && !motion.Busy && !battery.Charging && battery.HasEnergy && battery.Visible &&
                (c==anchor || c==waitingCell || ApproachingRear(c)) && QueueAtPost(c,Home,dt))return;
            if(!battery.Visible || !battery.HasEnergy || battery.Charging || !Supported(c)){
                ReleaseJob();return;
            }
            if(!working && motion.Busy){battery.Travel(dt);return;}
            if(!working && !battery.ReadyToMove)return;
            bool was=returning;
            bool onDuty=red && kind>=0 && battery.HasEnergy;
            returning=!onDuty && BionicSchedule.Return(was,battery.Low,battery.NeedsCharge);
            if(was!=returning || replan || (path.Count>0 && start!=c)){
                ReleaseJob();pause=0;replan=false;
            }
            if(!returning && !cargo.Loaded && (pause-=dt)>0){battery.Travel(dt,idle:true);return;}
            idleAtPost=false;
            // Away from the dock, finish the current haul with other reachable stacks.
            // A route without a job is already the return leg: do not replan it every step.
            if(!returning && cargo.Loaded && !cargo.SeedFreight && !cargo.Full && c!=anchor && kind<0 && path.Count==0){
                Explore(c);
                if(!parent.ContainsKey(anchor)){Strand();return;}
                if(Choose(true))Route(stand);
                else Route(anchor);
            }
            if(returning || (!onDuty && !CarryingSupply && cargo.Loaded && (kind!=0 || cargo.Full || c==anchor))){
                if(kind>=0)ReleaseJob();
                if(c==anchor)return;
                if(path.Count==0){
                    if((retry-=dt)>0){battery.Travel(dt,idle:true);return;}
                    ExploreDelivery(c,anchor);
                    if(!parent.ContainsKey(anchor)){Strand();return;}
                    Route(anchor);
                }
            }else{
                if(kind<0 && path.Count==0){
                    bool atPost=c==anchor || c==waitingCell;
                    if(atPost && !red && !Home.TryIdleSearch(this,GameClock.Instance.GetTimeAsDouble())){
                        idleAtPost=true;
                        battery.Travel(dt,idle:true);
                        return;
                    }
                    IdleSearchCount++;
                    Explore(c);
                    if(!parent.ContainsKey(anchor)){Strand();return;}
                    if(Choose()){Home.LeaveLine(this);Route(stand);}
                    // A reserved parking cell is already home for idle work searches.
                    // Routing through the occupied front cell would bounce a rear unit
                    // forward and back every tick. An actual charging turn clears it.
                    else if(c!=anchor && c!=waitingCell)Route(anchor);
                    else {idleAtPost=true;pause=IdleSearchInterval;battery.Travel(dt,idle:true);return;}
                }
                if(kind>=0 && !Valid()){
                    if(CarryingSeed && Priority(3)>0)NextPlot(c);
                    else if((carryingInput || carryingFertilizer) && Priority(kind)>0)NextDrop(c);
                    else ReleaseJob();
                    return;
                }
                if(kind>=0 && TryEmergency(c,dt))return;
                if(path.Count==0){
                    if(c!=stand){ReleaseJob();return;}
                    Execute(dt);return;
                }
            }
            if(path.Count==0 || !CanLand(c,path.Peek())){ReleaseJob();return;}
            if(kind<0 && path.Peek()==anchor && QueueAtPost(c,Home,dt))return;
            motion.BeginStep(c,path.Peek(),cargo.Loaded);
        }
    }
}
