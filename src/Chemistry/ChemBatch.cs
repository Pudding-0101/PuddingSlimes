using System;
using KSerialization;

namespace Pudding.Slimes.Chemistry
{
    // Values are persisted. Add new phases without renumbering old ones.
    public enum Phase { Empty=0, Fill=1, Heat=2, Process=3, Finish=4, Ready=5, Drain=6, Residue=7 }
    public enum Route { Bottle=0, Pipe=1 }

    // Only progress belongs here. All material, including work in progress,
    // remains in dedicated Storage components and is serialized by ONI.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class ChemBatch
    {
        [Serialize] private string recipe;
        [Serialize] private Phase phase;
        [Serialize] private double seconds, duration;
        [Serialize] private bool accelerated;
        [Serialize] private long sequence;
        private bool committing;
        public string Recipe => recipe;
        public Phase Stage => phase;
        public bool Accelerated => accelerated;
        public long Sequence => sequence;
        public double Remaining => Math.Max(0,duration-seconds);
        public double Progress => phase==Phase.Empty ? 0 : duration>0 ? ChemMath.Unit(seconds/duration) : 1;
        public bool Due => phase!=Phase.Empty && seconds>=duration;
        public bool Busy => committing;

        // A failed transition must leave inventories unchanged. Keep transfers
        // synchronous, reserve capacity first and never settle via animation events.
        public bool Begin(string id, bool fast, double fillTime, Func<bool> reserve)
        {
            if(committing || phase!=Phase.Empty || string.IsNullOrWhiteSpace(id)
                || !ChemMath.Valid(fillTime) || reserve==null) return false;
            committing=true;
            try {
                if(!reserve())return false;
                recipe=id; accelerated=fast; sequence++;
                Set(Phase.Fill,fillTime);
                return true;
            } finally { committing=false; }
        }
        public bool Tick(double dt, bool enabled)
        {
            if(!enabled || committing || phase==Phase.Empty || !ChemMath.Valid(dt))return false;
            seconds=Math.Min(duration,seconds+dt);
            return Due;
        }
        public bool Move(long batch,Phase from,Phase next,double time,Func<bool> transfer=null)
        {
            if(committing || !Due || batch!=sequence || phase!=from ||
               !ChemMath.Valid(time) || !Allowed(from,next))return false;
            if((next==Phase.Ready || next==Phase.Empty) && transfer==null)return false;
            committing=true;
            try {
                if(transfer!=null && !transfer())return false;
                Set(next,next==Phase.Empty?0:time);
                if(next==Phase.Empty){recipe=null;accelerated=false;}
                return true;
            } finally { committing=false; }
        }
        static bool Allowed(Phase f,Phase t)
        {
            switch(f){
                case Phase.Fill: return t==Phase.Heat || t==Phase.Process;
                case Phase.Heat: return t==Phase.Process;
                case Phase.Process: return t==Phase.Finish || t==Phase.Ready;
                case Phase.Finish: return t==Phase.Ready;
                case Phase.Ready: return t==Phase.Drain;
                case Phase.Drain: return t==Phase.Residue || t==Phase.Empty;
                case Phase.Residue: return t==Phase.Empty;
                default:return false;
            }
        }
        void Set(Phase value,double time){phase=value;seconds=0;duration=time;}
    }

    public static class ChemMath
    {
        internal static bool Valid(double x)=> x>=0 && !double.IsInfinity(x);
        public static double Unit(double x)=> x>0 ? Math.Min(x,1) : 0;
        public static int Frame(double progress,int count)
        {
            if(count<1)throw new ArgumentOutOfRangeException(nameof(count));
            return (int)Math.Round(Unit(progress)*(count-1),MidpointRounding.AwayFromZero);
        }
        public static float Position(int frame,int count)
        {
            if(frame<0 || frame>=count)throw new ArgumentOutOfRangeException(nameof(frame));
            return (frame+.5f)/count;
        }
        public static int GridFrame(double column,double row,int columns,int rows)
            => checked(Frame(row,rows)*columns + Frame(column,columns));
        public static double Released(double remaining,double initial)
        {
            if(!Valid(remaining) || !Valid(initial) || initial==0)throw new ArgumentOutOfRangeException();
            return Unit(1-remaining/initial);
        }
        public static float Intake(float packet,float capacity,float stored,float reserved=0)
        {
            if(!Valid(packet)||!Valid(capacity)||!Valid(stored)||!Valid(reserved))return 0;
            return Math.Min(packet,Math.Max(0,capacity-stored-reserved));
        }
        public static int Germs(int total,float actual,float mass)
        {
            if(total<=0 || !Valid(mass) || !Valid(actual) || actual<=0 || mass<=0)return 0;
            return actual>=mass ? total : (int)((actual/mass)*total);
        }
        // kg, K, kDTU and DTU/(g K). No conversion by 1000 required.
        public static double Heat(double kg,double shc,double fromK,double toK)
        {
            if(!Valid(kg)||!Valid(shc)||shc==0||!Valid(fromK)||!Valid(toK))
                throw new ArgumentOutOfRangeException();
            double q=kg*shc*(toK-fromK);
            if(!Valid(Math.Abs(q)))throw new OverflowException();
            return q;
        }
        public static double Mix(double kgA,double cpA,double kA,double kgB,double cpB,double kB)
        {
            double q=Heat(kgA,cpA,0,kA)+Heat(kgB,cpB,0,kB);
            double cap=kgA*cpA+kgB*cpB;
            if(cap<=0||!Valid(q)||!Valid(cap))throw new ArgumentOutOfRangeException();
            return q/cap;
        }
        // All-or-nothing. Do not debit the hot side unless the cold side accepts the full tick.
        public static bool TryWarm(double mass,double cp,double startK,double energy,double limitK,out double endK)
        {
            endK=startK;
            if(!Valid(mass)||!Valid(cp)||!Valid(startK)||!Valid(energy)||!Valid(limitK)||
               mass<=0||cp<=0||!Valid(mass*cp)||limitK<=startK)return false;
            double next=startK+energy/(mass*cp);
            if(!Valid(next)||next>=limitK||(energy>0 && (float)next<=(float)startK)||(float)next>=(float)limitK)return false;
            endK=next;return true;
        }
    }
}
