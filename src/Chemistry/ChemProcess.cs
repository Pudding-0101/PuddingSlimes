using System;
using UnityEngine;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // Install once on the completed building, not on a preview. Storage owns
    // the physical inventory and already drops it on QueueDestroyObject.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class ChemProcess : KMonoBehaviour
    {
        [Serialize] private ChemBatch batch;
        public ChemBatch Batch => batch ?? (batch=new ChemBatch());
        private KBatchedAnimController animator;
        private string lastClip;
        private int lastFrame=-1;

        public void Pose(string clip,int frame,int frames)
        {
            if(string.IsNullOrEmpty(clip))throw new ArgumentException(nameof(clip));
            float p=ChemMath.Position(frame,frames);
            if(animator==null)animator=GetComponent<KBatchedAnimController>();
            if(animator==null)return;
            if(lastClip!=clip || animator.CurrentAnim?.name!=clip || animator.GetPlaySpeed()!=0f){
                animator.Play(clip,KAnim.PlayMode.Once,0f);
                lastClip=clip;lastFrame=-1;
            }
            if(frame==lastFrame)return;
            animator.SetPositionPercent(p);
            lastFrame=frame;
        }
        public void Follow(string clip,int frames,double p)
            => Pose(clip,ChemMath.Frame(p,frames),frames);
        public void Follow(string clip,int frames) => Follow(clip,frames,Batch.Progress);
        public void HoldOutputs(string clip,double x,double y,int columns,int rows)
            => Pose(clip,ChemMath.GridFrame(x,y,columns,rows),checked(columns*rows));

        // Explicit evacuation for custom dismantle paths only. No new objects
        // are minted. Do NOT run this on world unload or from OnCleanUp.
        public bool ReturnInventory()
        {
            if(Batch.Busy)return false;
            var ports=GetComponent<ChemPorts>();
            if(ports!=null && !ports.CloseForRemoval())return false;
            foreach(Storage s in GetComponents<Storage>())
                if(s.items.Count>0)s.DropAll(vent_gas:true,dump_liquid:false);
            return true;
        }

        // Amounts are kDTU. Refuse a partial tick, a phase change or a
        // floating-point no-op. Charge the caller only for actual heat uptake.
        public static bool WarmLiquid(PrimaryElement coolant,double energy,float ceilingK,out double absorbed)
        {
            absorbed=0;
            if(coolant==null || coolant.Element==null || !coolant.Element.IsLiquid)return false;
            var e=coolant.Element;
            double t=coolant.Temperature, kg=coolant.Mass, cp=e.specificHeatCapacity;
            if(!ChemMath.TryWarm(kg,cp,t,energy,Math.Min(ceilingK,e.highTemp),out double next))return false;
            coolant.Temperature=(float)next;
            absorbed=ChemMath.Heat(kg,cp,t,coolant.Temperature);
            return true;
        }
    }
}
