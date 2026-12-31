using System;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // Display units only. The process owns the gas state and the coolant mass.
    internal sealed class ReactorGauges
    {
        internal const int LoopFrames=36, PressureFrames=121;
        internal const float DialMPa=30f, HotK=723.15f, ColdK=293.15f, FlowKgS=10f;
        double ram,water;
        internal float Load, Flow;
        internal int Pressure, Heat;
        internal int RamFrame=>(int)ram;
        internal int FlowFrame=>(int)water;

        static float Unit(float value)=>float.IsNaN(value)||float.IsInfinity(value)?0f:Mathf.Clamp01(value);

        internal void Set(float compressorLoad,float pressureMPa,float chamberK,float actualCoolantKgS)
        {
            Load=Unit(compressorLoad);
            Flow=Unit(actualCoolantKgS/FlowKgS);
            Pressure=(int)Math.Round(Unit(pressureMPa/DialMPa)*(PressureFrames-1));
            Heat=(int)Math.Round(Unit((chamberK-ColdK)/(HotK-ColdK))*255f);
        }

        internal void Advance(float dt)
        {
            if(!(dt>0f) || float.IsInfinity(dt))return;
            // Travel follows work actually done. Preserve phase at zero speed.
            double step=30.0*dt;
            if(Load>0f)ram=(ram+step*Load)%LoopFrames;
            if(Flow>0f)water=(water+step*Flow)%LoopFrames;
        }
    }

    [SkipSaveFileSerialization]
    public sealed class ReactorMotion:KMonoBehaviour,ISim33ms
    {
        internal const string Bank="pudding_gas_reactor_kanim";
        readonly ReactorGauges state=new ReactorGauges();
        KBatchedAnimController body;
        MeterController dial,flow;
        int ram=-1,pressure=-1,heat=-1,water=-1;
        bool? flowing;

        // Supply the measured throughflow even when the automation port stops the compressor.
        internal void SetReadings(float compressorLoad,float pressureMPa,float chamberK,float actualCoolantKgS)
            =>state.Set(compressorLoad,pressureMPa,chamberK,actualCoolantKgS);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            body=GetComponent<KBatchedAnimController>();
            if(body==null || !body.HasAnimation("working_loop") ||
                !body.HasAnimation("pressure") || !body.HasAnimation("coolant_flow"))return;
            body.Play("working_loop",KAnim.PlayMode.Once,0f);
            dial=new MeterController(body,"pressure_target","pressure",Meter.Offset.Infront,Grid.SceneLayer.NoLayer);
            flow=new MeterController(body,"coolant_target","coolant_flow",Meter.Offset.Infront,Grid.SceneLayer.NoLayer);
            Sim33ms(0f);
        }

        static void Seek(KBatchedAnimController view,int index,int count,ref int last)
        {
            if(view==null || view.CurrentAnim==null || last==index)return;
            view.SetPositionPercent((index+.5f)/count);
            last=index;
        }

        public void Sim33ms(float dt)
        {
            if(dial==null || flow==null || body==null)return;
            state.Advance(dt);
            Seek(body,state.RamFrame,ReactorGauges.LoopFrames,ref ram);
            Seek(dial.meterController,state.Pressure,ReactorGauges.PressureFrames,ref pressure);
            bool moving=state.Flow>0f;
            if(flowing!=moving && flow.meterController!=null && flow.meterController.symbolInstanceGpuData!=null){
                flow.meterController.SetSymbolVisiblity("water_trace",moving);
                flowing=moving;
            }
            if(moving)Seek(flow.meterController,state.FlowFrame,ReactorGauges.LoopFrames,ref water);
            if(heat!=state.Heat && body.symbolInstanceGpuData!=null){
                heat=state.Heat;
                body.SetSymbolTint("heat_window",Color.Lerp(new Color32(68,51,59,255),
                    new Color32(255,102,53,255),heat/255f));
            }
        }

        protected override void OnCleanUp()
        {
            dial?.Unlink();flow?.Unlink();
            dial=flow=null;body=null;
            base.OnCleanUp();
        }
    }
}
