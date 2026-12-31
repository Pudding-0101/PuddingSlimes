using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class GasReactor
    {
        const int AmmoniaIn=9,CarbonIn=10;
        [Serialize] bool urea;
        [Serialize] double ureaSeconds,ureaChamberK,ureaLitres;
        internal bool UreaMode=>urea;
        internal float UreaProgress=>(float)(ureaSeconds/60);
        internal float AmmoniaKg=>bins==null?0:bins[AmmoniaIn].GetMassAvailable(AmmoniaMatter.Vapor);
        internal float CarbonKg=>bins==null?0:bins[CarbonIn].GetMassAvailable(SimHashes.CarbonDioxide);
        internal bool WaterOutlet=>bins!=null && Pending(true)>0?bins[Liquid].GetMassAvailable(SimHashes.Water)>0:urea;
        void SizeLiquidBin(){
            bins[Liquid].capacityKg=urea?4.5f:Mathf.Max(1,Pending(true));
        }
        internal void ChooseUrea(bool enabled){
            urea=enabled;
            if(!connected)return;
            SizeLiquidBin();
            delivery.Pause(paused || urea,"Reaction selection");
        }
        void Circulate(ref ReactorCycle tick,bool through,PrimaryElement coolant){
            CoolantRate=0;
            if(through){
                var id=coolant.ElementID;
                bins[In].ConsumeAndGetDisease(id.CreateTag(),(float)tick.CoolKg,out var actual,out var germs,out float inletK);
                if(actual>0){
                    tick.ReturnK=inletK+tick.HeatRemoved/(actual*tick.CoolCp);
                    bins[Back].AddLiquid(id,actual,(float)tick.ReturnK,germs.idx,germs.count,false,false);
                    CoolantRate=actual/tick.Dt;
                }else {
                    tick.State=ReactionState.Cooling;tick.Cooler=CoolerState.Inlet;
                    tick.CoolKg=tick.CoolK=0;tick.Litres=litres;if(!urea)tick.Plan();
                }
            }
        }

        internal static bool AdvanceUrea(ref double seconds,double dt,bool ready){
            if(!ready || !ReactorCycle.Valid(dt))return false;
            seconds+=dt;
            if(seconds<60-1e-6)return false;
            seconds=0;
            return true;
        }
        internal string UreaStatus(){
            if(paused)return Pick("已暂停","Paused");
            switch(Last.State){
                case ReactionState.Heating:case ReactionState.Compressing:
                case ReactionState.Offline:case ReactionState.Automation:return ReactorLabels.Production(Last.State,false);
                case ReactionState.Product:return Pick("等待排出液体","Liquid outlet blocked");
            }
            if(AmmoniaKg<8.5f)return Pick("缺少氨气","Needs ammonia gas");
            if(CarbonKg<11)return Pick("缺少二氧化碳","Needs carbon dioxide");
            return Fmt("合成尿素 · {0:0.#}/60 秒","Urea · {0:0.#}/60 s",ureaSeconds);
        }
        void RunUrea(float dt,ReactorAutomation.Mode mode){
            var tick=new ReactorCycle{Dt=dt,UreaBatch=true,ChamberK=ureaChamberK,Litres=ureaLitres,
                FeedA=AmmoniaKg,FeedB=CarbonKg};
            var coolant=Head(In);
            bool through=mode!=ReactorAutomation.Mode.Stopped && Cooler(ref tick,coolant);
            if(!through)tick.Cooler=CoolerState.Idle;
            Circulate(ref tick,through,coolant);
            bool open=CanSend(liquidFlow,Liquid,SimHashes.Water) && Pending(true)==0;
            var solid=ElementLoader.FindElementByHash(AmmoniaMatter.Granules)?.substance;
            bool enabled=mode==ReactorAutomation.Mode.Enabled && !paused && solid!=null;
            bool ready=FarmRules.Run(enabled,open,Pending(true),AmmoniaKg,CarbonKg);
            tick.State=mode==ReactorAutomation.Mode.Stopped?ReactionState.Offline:
                mode==ReactorAutomation.Mode.CoolantOnly?ReactionState.Automation:paused?ReactionState.Paused:
                !open?ReactionState.Product:ReactionState.Ready;
            if(ready){
                var a=Head(AmmoniaIn);var b=Head(CarbonIn);
                double ca=Capacity(a),cb=Capacity(b);
                tick.FeedCapacity=ca+cb;
                tick.FeedK=(ca*a.Temperature+cb*b.Temperature)/tick.FeedCapacity;
                tick.PlanUrea();
                ureaChamberK=tick.ChamberK;
                ureaLitres=tick.Litres;
            }
            bool run=tick.State==ReactionState.Running;
            if(AdvanceUrea(ref ureaSeconds,dt,run)){
                ureaChamberK=ureaLitres=0;
                bins[AmmoniaIn].ConsumeAndGetDisease(AmmoniaMatter.Vapor.CreateTag(),8.5f,out _,out var a,out float ta);
                bins[CarbonIn].ConsumeAndGetDisease(SimHashes.CarbonDioxide.CreateTag(),11,out _,out var b,out float tb);
                float k=Mathf.Clamp((8.5f*ta+11*tb)/19.5f,276.15f,369.15f);
                tick.ProductK=k;
                bins[Liquid].AddLiquid(SimHashes.Water,4.5f,k,a.idx,a.count,false,false);
                solid.SpawnResource(transform.GetPosition()+Vector3.up,15,k,b.idx,b.count);
            }
            Last=tick;
            bool active=tick.Watts>0;
            if(consumer!=null)consumer.BaseWattageRating=active?(float)tick.Watts:(float)ReactorCycle.RatedWatts;
            if(power.IsActive!=active)power.SetActive(active);
            motion.SetReadings(run || tick.State==ReactionState.Compressing?1:0,(float)tick.Pressure,(float)tick.ChamberK,(float)CoolantRate);
        }
    }
}
