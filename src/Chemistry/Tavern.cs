using System;
using UnityEngine;
using Klei.AI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // One work locator and at most one live recreation chore per glass.
    internal static class TavernRules
    {
        internal const int Seats=3;
        internal const float Glass=.5f;
        internal const float DrinkSeconds=15f;
        // Match the soda fountain and juicer. The task class is compared before distance.
        internal const PriorityScreen.PriorityClass DrinkClass=PriorityScreen.PriorityClass.high;
        internal static bool DrinkPriority(bool eligible,out int priority)
        {
            priority=eligible?TUNING.RELAXATION.PRIORITY.TIER3:0;
            return eligible;
        }
        internal static int Toast(int peak,int mask,float lean)=>lean>=.99f?Math.Max(peak,Count(mask)):peak;
        static readonly int[] Order={1,0,2};
        internal static int Offers(float kg,int busy,int posted)
        {
            int available=kg>=Seats*Glass?Seats:kg>=2*Glass?2:kg>=Glass?1:0;
            int mask=0;
            // Preserve seated guests first, then those already walking to the counter.
            for(int pass=0;pass<3 && available>0;pass++){
                int candidates=pass==0?busy:pass==1?posted:7;
                foreach(int seat in Order){
                    int bit=1<<seat;
                    if((candidates & bit)==0 || (mask & bit)!=0)continue;
                    mask|=bit;
                    if(--available==0)break;
                }
            }
            return mask;
        }
        internal static int Count(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        internal static int Direction(int index,int mask)=>index==2 || index==1 && (mask&4)==0 && (mask&1)!=0?-1:1;
    }

    [SkipSaveFileSerialization]
    public sealed class Tavern:KMonoBehaviour,ISim1000ms,ISim33ms
    {
        readonly TavernSeat[] seats=new TavernSeat[TavernRules.Seats];
        WineStore stock;
        Operational op;
        KBatchedAnimController front;
        int shown=-1,lastChoice=-1;
        bool closing;
        static StatusItem guests;
        internal bool Busy=>Occupancy()!=0;
        internal bool Ready=>!closing && stock!=null && (op==null || op.IsOperational);
        internal int Occupancy()
        {
            int mask=0;
            for(int i=0;i<seats.Length;i++)if(seats[i]!=null && seats[i].AtCounter)mask|=1<<i;
            return mask;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            stock=GetComponent<WineStore>();op=GetComponent<Operational>();
            int center=Grid.PosToCell(this);
            for(int i=0;i<seats.Length;i++){
                int cell=Grid.OffsetCell(center,new CellOffset(i-1,0));
                var go=ChoreHelpers.CreateLocator("PuddingTavernSeat"+i,Grid.CellToPosCBC(cell,Grid.SceneLayer.Move));
                var select=go.AddOrGet<KSelectable>();
                select.SetName(this.GetProperName());select.IsSelectable=false;
                var seat=go.AddOrGet<TavernSeat>();
                seat.host=this;seat.index=i;seats[i]=seat;
            }
            TrialFacilities.Status(gameObject,ref guests,"PuddingTavernGuests","{Guests}",
                Pick("复制人在休息时自行前来。需能走到吧台座位，且上一次饮酒的余韵已结束。每杯 500 g，喝完才扣酒。",
                     "Duplicants visit during downtime if they can reach a seat and their previous finish has worn off. Each finished glass costs 500 g."),
                (_,obj)=>((Tavern)obj).GuestLabel(),this);
            Refresh();
        }
        string GuestLabel()
        {
            int n=TavernRules.Count(Occupancy()),cups=Mathf.FloorToInt(stock.Kg/TavernRules.Glass);
            string line=SlimeText.Fmt("入座 {0}/3 · 余 {1} 杯","Guests {0}/3 · {1} glasses left",n,cups);
            if(n>0 || cups==0 || !Ready)return line;
            int coming=0,open=0;
            foreach(var seat in seats)if(seat!=null && seat.Offered){
                if(seat.Incoming)coming++;
                else open++;
            }
            if(coming>0)return line+SlimeText.Fmt(" · {0} 人前来"," · {0} on the way",coming);
            return open>0?line+Pick(" · 等待顾客"," · Waiting for guests"):line;
        }
        public void Sim1000ms(float dt)
        {
            if(closing || stock==null)return;
            int posted=0;
            for(int i=0;i<seats.Length;i++)if(seats[i]!=null && seats[i].Offered)posted|=1<<i;
            int mask=Ready?TavernRules.Offers(stock.Kg,Occupancy(),posted):0;
            for(int i=0;i<seats.Length;i++)if(seats[i]!=null && (mask & (1<<i))==0)seats[i].Withdraw();
            for(int i=0;i<seats.Length;i++)if(seats[i]!=null && (mask & (1<<i))!=0)seats[i].Offer();
            Refresh();
        }
        internal bool CanServe(int index)
        {
            if(!Ready || stock.Kg<TavernRules.Glass)return false;
            int remaining=Occupancy() & ~(1<<index);
            return stock.Kg>=(TavernRules.Count(remaining)+1)*TavernRules.Glass;
        }
        internal void Complete(WorkerBase w,int toastSize)
        {
            if(Ready && w!=null && stock.Kg>=TavernRules.Glass)stock.Serve(w,toastSize);
        }
        // The rear cabinet uses the building layer. The counter, three animated
        // sleeves, glassware and contact sparks share ONE foreground time base.
        internal void Refresh()
        {
            if(closing || stock==null)return;
            int mask=Occupancy(),choice=stock.Kg>0?stock.Selection:-1;
            if(mask==shown && lastChoice==choice && (mask==0 || front!=null))return;
            int old=shown;shown=mask;lastChoice=choice;
            var body=GetComponent<KBatchedAnimController>();
            if(mask==0){
                if(front!=null){Util.KDestroyGameObject(front.gameObject);front=null;}
                string idle=choice<0?"idle":"filled_"+choice;
                if(old>0){body.Play("working_pst");body.Queue(idle,KAnim.PlayMode.Loop);}
                else body.Play(idle,KAnim.PlayMode.Loop);
                return;
            }
            if(front==null){
                var pos=Grid.CellToPosCBC(Grid.PosToCell(this),Grid.SceneLayer.FXFront2);
                front=FXHelpers.CreateEffect("pudding_tavern_kanim",pos,layer:Grid.SceneLayer.FXFront2);
                if(front==null)return;
                front.forceUseGameTime=true;front.randomiseLoopedOffset=false;
                front.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            }
            if(old<=0){body.Play("working_pre");body.Queue("working_loop",KAnim.PlayMode.Loop);}
            if(choice>=0){
                var wine=WineSet.All[choice%WineSet.All.Length];
                int rgb=wine.Palette[2];
                front.SetSymbolTint("tavern_pour",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            }
            if(old!=mask || front.currentAnim!=new HashedString("toast_"+mask))
                front.Play("toast_"+mask,KAnim.PlayMode.Loop);
        }
        public void Sim33ms(float dt)
        {
            if(shown<=0 || front==null || closing)return;
            // Lean with the shared glass motion. Offsets affect only the render
            // controller; the navigation and interaction cells do not move.
            float phase=front.GetPositionPercent();
            if(float.IsNaN(phase) || float.IsInfinity(phase))return;
            phase-=Mathf.Floor(phase);
            float lean=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.32f,phase))*
                       (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.55f,phase)));
            float sip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.61f,phase))*
                      (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.81f,phase)));
            for(int i=0;i<seats.Length;i++)if((shown&(1<<i))!=0 && seats[i]!=null)
                seats[i].Pose(shown,lean,sip);
        }
        protected override void OnCleanUp()
        {
            closing=true;
            foreach(var seat in seats)if(seat!=null){
                seat.Withdraw();seat.ClearPose();Util.KDestroyGameObject(seat.gameObject);
            }
            if(front!=null)Util.KDestroyGameObject(front.gameObject);
            base.OnCleanUp();
        }
    }

    [SkipSaveFileSerialization]
    public sealed class TavernSeat:Workable,IWorkerPrioritizable
    {
        internal Tavern host;
        internal int index;
        Chore task;
        WorkerBase guest;
        KBatchedAnimController actor;
        Vector3 shift;
        bool paid;
        int toastSize;
        internal bool AtCounter=>guest!=null && !paid;
        internal bool Offered=>task!=null && task.provider!=null;
        internal bool Incoming=>Offered && task.InProgress() && !AtCounter;
        internal static string EffectId(int n)=>"PuddingWineFinish"+n;
        internal static bool MayDrink(GameObject obj)
        {
            if(obj==null || obj.GetComponent<MinionIdentity>()==null)return false;
            var effects=obj.GetComponent<Effects>();
            if(effects==null)return false;
            return !DrinkBuffs.CoolingDown(effects);
        }
        public bool GetWorkerPriority(WorkerBase worker,out int priority)
        {
            return TavernRules.DrinkPriority(worker!=null && host!=null && host.CanServe(index) &&
                MayDrink(worker.gameObject),out priority);
        }
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            requireMinionToWork=true;showProgressBar=true;resetProgressOnStop=true;
            synchronizeAnims=false;faceTargetWhenWorking=true;
            SetReportType(ReportManager.ReportType.PersonalTime);
            SetOffsets(new[]{new CellOffset(0,0)});
            workingPstComplete=workingPstFailed=Array.Empty<HashedString>();
            workAnimPlayMode=KAnim.PlayMode.Loop;
            SetWorkTime(TavernRules.DrinkSeconds);
        }
        public override HashedString[] GetWorkAnims(WorkerBase w)
        {
            // Retain the actual guest's model and clothing. The toast bank supplies
            // the independent foreground actions instead of a soda-machine override.
            var nav=w.GetComponent<Navigator>();
            if(nav!=null){
                var idle=nav.NavGrid.GetNavTypeData(nav.CurrentNavType).idleAnim;
                if(idle.IsValid)return new HashedString[]{idle};
            }
            return Array.Empty<HashedString>();
        }
        public override Vector3 GetFacingTarget()=>transform.GetPosition()+
            (TavernRules.Direction(index,host!=null?host.Occupancy():0)>0?Vector3.right:Vector3.left);
        internal void Offer()
        {
            if(Offered || guest!=null || host==null || !host.Ready)return;
            SetWorkTime(TavernRules.DrinkSeconds);
            var offer=new WorkChore<TavernSeat>(Db.Get().ChoreTypes.Relax,this,run_until_complete:true,
                allow_in_red_alert:false,schedule_block:Db.Get().ScheduleBlockTypes.Recreation,
                only_when_operational:true,is_preemptable:false,allow_prioritization:false,
                priority_class:TavernRules.DrinkClass);
            offer.AddPrecondition(ChorePreconditions.instance.CanDoWorkerPrioritizable,this);
            // An interrupted run-until-complete chore can stay in the global provider.
            // Release our reference only when the chore itself is removed.
            offer.onCleanup+=OnRemoved;
            task=offer;
        }
        void OnRemoved(Chore removed){if(task==removed)task=null;}
        internal void Withdraw()
        {
            var current=task;task=null;
            current?.Cancel("Counter closed or out of servings");
        }
        protected override void OnStartWork(WorkerBase w)
        {
            base.OnStartWork(w);
            guest=w;paid=false;toastSize=1;actor=w.GetComponent<KBatchedAnimController>();
            if(host!=null)host.Refresh();
        }
        internal void Pose(int mask,float lean,float sip)
        {
            if(!AtCounter)return;
            // Preserve the largest actual toast even as the other seats finish.
            toastSize=TavernRules.Toast(toastSize,mask,lean);
            if(actor==null)return;
            int sign=TavernRules.Direction(index,mask);
            float reach=mask==5 ? .32f : mask==7 && index!=1 ? .16f : .07f;
            var delta=new Vector3(sign*(reach*lean+.018f*sip),(mask==7 && index==1 ? .17f : .028f)*lean+.04f*sip,0);
            actor.Offset+=delta-shift;shift=delta;
        }
        internal void ClearPose()
        {
            if(actor!=null)actor.Offset-=shift;
            actor=null;shift=Vector3.zero;
        }
        protected override void OnCompleteWork(WorkerBase w)
        {
            if(!paid && w==guest && host!=null){
                paid=true;
                ClearPose();host.Complete(w,toastSize);host.Refresh();
            }
            base.OnCompleteWork(w);
        }
        protected override void OnStopWork(WorkerBase w)
        {
            ClearPose();guest=null;toastSize=0;
            if(host!=null)host.Refresh();
            base.OnStopWork(w);
        }
        protected override void OnCleanUp()
        {
            Withdraw();ClearPose();base.OnCleanUp();
        }
    }
}
