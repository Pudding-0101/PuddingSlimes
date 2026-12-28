using System.Collections.Generic;
using JobScore=Chore.Precondition.Context;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed partial class BionicLeash
    {
        // Both lists are local to one chassis. The search list can be replaced
        // by an alert probe without invalidating the reservations on a live run.
        struct DropPoint
        {
            internal Component target;
            internal int category,at,tile;
            internal Tag tag;
            internal FetchList2 list;
            internal FetchOrder2 line;
            internal Chore task;
            internal Storage store;
        }
        readonly List<DropPoint> possibleDrops=new List<DropPoint>();
        readonly List<DropPoint> remainingDrops=new List<DropPoint>();
        readonly HashSet<FetchOrder2> seenLines=new HashSet<FetchOrder2>();
        readonly HashSet<Tinkerable> seenTools=new HashSet<Tinkerable>();

        void NoteDrop(int category,Component target,int at,int tile,Tag tag,
            FetchList2 list=null,FetchOrder2 line=null)
        {
            possibleDrops.Add(new DropPoint{category=category,target=target,at=at,tile=tile,tag=tag,
                list=list,line=line,task=NativeTask(target,line),store=list==null?target.GetComponent<Storage>():list.Destination});
        }
        string TripLabel()=>remainingDrops.Count==0?"":SlimeText.Fmt("（本趟剩 {0} 处）",
                                                           " ({0} stops left)",remainingDrops.Count+1);

        // Use the exact same order, station, crop, material and native constraints
        // as a single delivery. A new order at the same position is a new job.
        float DropNeed(DropPoint d,Pickupable item)
        {
            if(d.target==null || !d.target.gameObject.activeInHierarchy || item==null || item.wasAbsorbed ||
                !Inside(d.tile) || d.store==null || d.task==null || !d.task.IsValid() ||
                d.task!=NativeTask(d.target,d.line))return 0;
            if(d.target is Tinkerable tool){
                if(tool.GetComponent<Storage>()!=d.store || tool.tinkerMaterialTag!=d.tag ||
                    item.gameObject.PrefabID()!=d.tag || !CanTend(tool,d.at,d.tile,true))return 0;
                float kg=ToolMass(tool);
                return item.FetchTotalAmount>=kg && d.store.RemainingCapacity()>=kg?kg:0;
            }
            if(d.list==null || d.list.Destination!=d.store || d.line.Destination!=d.store)return 0;
            if(d.category==3 && d.target is ManualDeliveryKG plant){
                if(plant.DebugFetchList!=d.list || plant.RequestedItemTag!=d.tag ||
                    !d.list.FetchOrders.Contains(d.line) || !Reach(d.at,d.tile))return 0;
                float need=FarmNeed(plant,d.tile);
                return need>0 && NutrientMatches(plant,item)?need:0;
            }
            return InputOpen(d.target,d.at,d.list,d.line,d.tag) && MatchesMaterial(d.line,d.tag,item)
                ?Missing(d.target,d.line,d.tag):0;
        }

        void ReleaseDrop(Component target)
        {
            if(!ReferenceEquals(target,null))claimed.Remove(target);
            for(int i=gates.Count-1;i>=0;i--){
                var g=gates[i];
                if(!ReferenceEquals(g.owner,target))continue;
                g.held=false;g.owner=null;gates.RemoveAt(i);
            }
        }
        bool SameRun(DropPoint d,Tag material,PrioritySetting rank){
            return d.target!=null && d.target!=job && d.category==kind && d.tag==material &&
                !claimed.Contains(d.target) && d.task!=null &&
                d.task.masterPriority.priority_class==rank.priority_class &&
                d.task.masterPriority.priority_value==rank.priority_value &&
                (job is ManualDeliveryKG)==(d.target is ManualDeliveryKG) &&
                (job is Tinkerable)==(d.target is Tinkerable);
        }
        int SourceClass(Pickupable p){
            if(p.targetWorkable is Bottler)return 3;
            if(p.storage==null)return 1;
            return p.storage==Home.GetComponent<Storage>()?0:2;
        }
        int PickupCost(int at){
            // Add the shortest possible second leg without flooding from every pile.
            int dx=Mathf.Abs(at%width-deliveryStand%width),dy=Mathf.Abs(at/width-deliveryStand/width);
            return distance[at]+Mathf.Max(Mathf.Max((dx+1)/2,(dy+1)/2),(dx+dy+1)/2);
        }
        void ImprovePickup(){
            if(seed==null || materials.Count<2 || (supplyOrder==null && farmOrder==null && !(job is Tinkerable)))return;
            var task=NativeTask(job,supplyOrder);
            if(task==null)return;
            Tag tag=job is ManualDeliveryKG req?req.RequestedItemTag:job is Tinkerable tool?tool.tinkerMaterialTag:supplyTag;
            float first=kind==3 && job is ManualDeliveryKG plant?FarmNeed(plant,goal):
                job is Tinkerable device?ToolMass(device):Missing(job,supplyOrder,tag);
            if(first<=0)return;
            float demand=first;
            foreach(var d in possibleDrops)
                if(SameRun(d,tag,task.masterPriority))demand+=DropNeed(d,seed);
            int group=SourceClass(seed),cost=PickupCost(stand);
            float best=cargo.AmountFor(seed,demand);
            for(int pair=0;pair<materials.Count;pair++){
                var p=materials[pair];
                int at=materialStands[pair];
                if(p==seed || p==null || !p.gameObject.HasTag(tag) || SourceClass(p)!=group)continue;
                if(best>=demand && PickupCost(at)>=cost)continue;
                float amount=cargo.AmountFor(p,demand);
                if(amount<best || (amount==best && PickupCost(at)>=cost))continue;
                if(!(kind==3 && job is ManualDeliveryKG farm?FertilizerMatches(farm,p,at):
                    job is Tinkerable t?IsTool(t,p,at):MatchesInput(supplyOrder,tag,p,at)) ||
                    !cargo.CanSplit(p,first))continue;
                seed=p;stand=at;best=amount;cost=PickupCost(at);
            }
        }
        float ReserveRun(Pickupable source,float first)
        {
            float max=cargo.AmountFor(source,source.FetchTotalAmount);
            if(first>=max || source.OnTake==null)return first;
            var task=NativeTask(job,supplyOrder);
            if(task==null)return first;
            var rank=task.masterPriority;
            Tag material=job is ManualDeliveryKG req?req.RequestedItemTag:
                job is Tinkerable t?t.tinkerMaterialTag:supplyTag;
            float total=first;
            foreach(var d in possibleDrops){
                if(!SameRun(d,material,rank))continue;
                float amount=DropNeed(d,source);
                if(amount<=0 || (d.target is Tinkerable && amount>max-total))continue;
                if(!claimed.Add(d.target))continue;
                if(!(d.line==null?HoldChore(d.task,d.target):HoldRequest(d.line,d.target))){
                    ReleaseDrop(d.target);continue;
                }
                remainingDrops.Add(d);
                total+=Mathf.Min(amount,max-total);
                if(total>=max)break;
            }
            return total;
        }

        // Called after rechecking the route from the pickup cell. Respect a
        // smaller shortfall, even if the original pickup ticket was larger.
        float TripAmount(Pickupable source,float first)
        {
            float total=first;
            for(int i=remainingDrops.Count-1;i>=0;i--){
                var d=remainingDrops[i];
                float kg=parent.ContainsKey(d.at)?DropNeed(d,source):0;
                if(kg>0){total+=kg;continue;}
                ReleaseDrop(d.target);remainingDrops.RemoveAt(i);
            }
            return Mathf.Min(reservedKg,total);
        }

        // The closest job to the original search cell need not be the closest
        // to the pickup. The pickup search has already found all of these cells.
        void StartFreightRoute(){
            if(remainingDrops.Count==0){stand=deliveryStand;Route(stand);return;}
            var line=supplyOrder??farmOrder;
            var list=supplyList??(job as ManualDeliveryKG)?.DebugFetchList;
            remainingDrops.Add(new DropPoint{category=kind,target=job,at=deliveryStand,tile=goal,
                task=NativeTask(job,line),line=line,list=list,
                store=list==null?job.GetComponent<Storage>():list.Destination,
                tag=job is ManualDeliveryKG req?req.RequestedItemTag:
                    job is Tinkerable tool?tool.tinkerMaterialTag:supplyTag});
            job=null;
            NextDrop(stand,true);
        }
        void NextDrop(int c,bool pickup=false)
        {
            if(remainingDrops.Count==0 || !cargo.HoldsSupply(seed) || !battery.HasEnergy ||
                (battery.Low && !RedAlert())){ReleaseJob();return;}
            ClearTaskMeter();
            if(working)motion.StopAction(battery.CanAnimate);
            working=false;progress=0;
            if(!pickup){
                ReleaseDrop(job);job=null;
                ExploreDelivery(c,-1);
            }
            if(!parent.ContainsKey(anchor)){ReleaseJob();Strand();return;}
            int best=-1;
            JobScore bestScore=default;
            for(int i=remainingDrops.Count-1;i>=0;i--){
                var d=remainingDrops[i];
                if(!distance.TryGetValue(d.at,out int steps) || DropNeed(d,seed)<=0){
                    ReleaseDrop(d.target);remainingDrops.RemoveAt(i);
                    if(best>i)best--;
                    continue;
                }
                var score=BionicSchedule.Score(d.task,Priority(kind),steps);
                if(BionicSchedule.Better(score,bestScore)){best=i;bestScore=score;}
            }
            if(best<0){ReleaseJob();return;}
            var next=remainingDrops[best];remainingDrops.RemoveAt(best);
            job=next.target;goal=next.tile;stand=deliveryStand=next.at;
            if(kind==3 && job is ManualDeliveryKG){
                farmOrder=next.line;farmDestination=next.store;
            }else if(next.line!=null){
                supplyList=next.list;supplyOrder=next.line;supplyTag=next.tag;
            }
            lastCell=c;stalled=0;
            Route(stand);
        }
    }
}
