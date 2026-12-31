namespace Pudding.Slimes
{
    internal static class BionicRules
    {
        internal const int Cooking=5,StatCount=6; // Ordinary job priorities
        internal const int Research=6,Piloting=7,AttributeCount=8;
        internal const int MaxLoad=20,MaxTier=4,MaxSlots=5;
        internal static int Slots(int tier)=>tier==4?5:tier>=1 && tier<=3?tier:0;
        internal static int Load(int tier)=>tier==4?6:tier>=1 && tier<=3?tier:0;
        internal static int Growth(int tier,int level)=>level;
        internal const int SolderingSkill=11, BlastshotSkill=21, PowerSkill=30;
        internal static int DigHardness(int tier)=>tier==1?10:50;
        internal const float Watts=1200f,Cell=36000f;
        internal static float Drain(float joules,int tier,float dt,bool idle){
            float watts=tier==1?20f:tier==2?24f:tier==4?36f:30f;
            return System.Math.Max(0f,joules-dt*(idle ? .1f : 1f)*watts);
        }
        internal static bool ForceCharge(float joules,float capacity)=>joules<capacity*.2f;
        internal static bool IdleCharge(float joules,float capacity)=>joules<capacity*.9f;
        internal static float Charge(float joules,int tier,float dt,bool powered)
        {
            if(!powered || dt<=0 || tier<1 || tier>4) return joules;
            return System.Math.Min(tier*Cell,joules+Watts*.8f*dt);
        }
        internal static bool Fits(int used,int tier)=>Load(tier)>0 && used>=0 && used<=MaxLoad-Load(tier);
        internal static int LimitOrder(int committedElsewhere,int tier,int count){
            if(!Fits(committedElsewhere,tier) || count<=0)return 0;
            return System.Math.Min(count,(MaxLoad-committedElsewhere)/Load(tier));
        }
        internal const float DockCapacity=10000f;
        internal static int CarryLimit(int tier,int extraStrength)=>(tier==1?300:tier==2?600:tier==4?1200:1000)+10*System.Math.Max(0,extraStrength);
        internal static bool WaitForSpace(float carried,float free)=>carried>0 && carried>free;
        internal const float MovementMultiplier=1f;
        // Strength, Digging, Construction, Botany, Machinery, Cooking, Research, Piloting. -1 means locked.
        private static readonly int[,] BaseStats={{2,2,-1,-1,-1,-1,-1,-1},{3,3,2,-1,-1,2,-1,-1},{4,4,3,2,2,3,-1,-1},{5,5,4,3,5,4,0,0}};
        internal static int Initial(int tier,int stat)
            =>tier<1 || tier>4 || stat<0 || stat>=AttributeCount ? -1 : BaseStats[tier-1,stat];
        internal static int Bonus(int stat)=>stat>=0 && stat<5?5:0;
        internal static float BlinkDelay(float sample)=>3f+4f*System.Math.Max(0f,System.Math.Min(1f,sample));
        internal static string Face(bool charging,float joules,bool queued=false)
            =>charging?"charging_loop":joules<=0?"sleep_loop":queued?"queue_loop":"idle_loop";
        internal static string Transition(string previous,string next)
        {
            if(previous==next || next=="queue_loop" || (previous=="queue_loop" && next=="idle_loop")) return null;
            if(next=="charging_loop") return previous=="sleep_loop"?"charge_from_sleep":"charge_pre";
            if(next=="sleep_loop") return previous=="charging_loop"?"sleep_from_charge":"sleep_pre";
            return previous=="charging_loop"?"charge_pst":"wake_up";
        }
    }
}

