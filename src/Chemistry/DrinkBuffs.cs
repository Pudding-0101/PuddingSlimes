using HarmonyLib;
using Klei.AI;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class DrinkBuffs
    {
        const string ReserveFinish="PuddingWineReserveFinish";
        internal const int Art=5;
        internal const int Cycle=(int)WineSet.Day;
        internal static int Duration(bool reserve)=>reserve?3*Cycle:Cycle;
        internal static int TipsySeconds(bool reserve)=>reserve?120:60;
        internal static int Morale(bool reserve)=>reserve?4:2;
        internal static int Company(int count)=>count>=3?2:count==2?1:0;
        internal static string Finish(bool reserve)=>reserve?ReserveFinish:TavernSeat.EffectId(1);
        internal static string Tipsy(bool reserve)=>reserve?"PuddingWineTipsyReserve":"PuddingWineTipsy";
        internal static string Flavor(int i,bool reserve)=>WineSet.All[i].Element(reserve)+"Aftertaste";
        static string Toast(int bonus)=>"PuddingWineToast"+bonus;
        static readonly HashedString normal=new HashedString(Tipsy(false)),aged=new HashedString(Tipsy(true));
        static readonly string[] cooldowns={Finish(false),TavernSeat.EffectId(2),TavernSeat.EffectId(3),ReserveFinish};

        internal static bool IsTipsy(Effects fx)=>fx!=null && (fx.HasEffect(normal) || fx.HasEffect(aged));
        internal static bool CoolingDown(Effects fx)
        {
            foreach(string id in cooldowns)if(fx.HasEffect(id))return true;
            return false;
        }

        // Keep the wine-specific benefit separate from both the lockout and the short tipsy interval.
        internal static float Amount(int i,bool reserve)
        {
            float scale=reserve?2f:1f;
            switch(i){
                case 0:return -5f*scale/Cycle;
                case 2:return .15f*scale;
                default:return 2f*scale;
            }
        }
        static string AttributeId(Db db,int i)
        {
            switch(i){
                case 0:return db.Amounts.Stress.deltaAttribute.Id;
                case 1:return db.Attributes.Learning.Id;
                case 2:return db.Amounts.HitPoints.deltaAttribute.Id;
                case 3:return db.Attributes.Strength.Id;
                case 4:return db.Attributes.Athletics.Id;
                default:throw new System.ArgumentOutOfRangeException(nameof(i));
            }
        }
        internal static string Name(int i)
        {
            switch(i){
                case 0:return Pick("心情雀跃","Bubbly");
                case 1:return Pick("神清气爽","Clear Head");
                case 2:return Pick("椰香滋养","Coconut Comfort");
                case 3:return Pick("浑身是劲","Full of Vigor");
                case 4:return Pick("步履轻盈","Light Feet");
                default:throw new System.ArgumentOutOfRangeException(nameof(i));
            }
        }
        internal static string Benefit(int i,bool reserve)
        {
            int scale=reserve?2:1;
            switch(i){
                case 0:return SlimeText.Fmt("压力 −{0}%/周期","Stress −{0}%/cycle",5*scale);
                case 1:return SlimeText.Fmt("学习 +{0}","Science +{0}",2*scale);
                case 2:return SlimeText.Fmt("生命恢复速度 +{0}%","Health recovery +{0}%",15*scale);
                case 3:return SlimeText.Fmt("力量 +{0}","Strength +{0}",2*scale);
                case 4:return SlimeText.Fmt("运动 +{0}","Athletics +{0}",2*scale);
                default:throw new System.ArgumentOutOfRangeException(nameof(i));
            }
        }
        static void Add(Db db,string id,string name,string text,int seconds,string attribute,float value,bool multiplier=false)
        {
            if(db.effects.TryGet(id)!=null)return;
            // All benefits remain visible in the effects list. Float one label per serving.
            bool popup=id==Tipsy(false) || id==Tipsy(true);
            var fx=new Effect(id,name,text,seconds,true,popup,false);
            fx.Add(new AttributeModifier(attribute,value,name,multiplier));
            db.effects.Add(fx);
        }
        internal static void Register(Db db)
        {
            string morale=db.Attributes.QualityOfLife.Id;
            // Finish 2 and 3 remain valid for old saves. Only 1 is granted to new standard servings.
            for(int i=1;i<=3;i++)
                Add(db,TavernSeat.EffectId(i),Pick("余韵","Lingering Finish"),
                    Pick("杯底留香。余韵结束后可再次饮酒。","A lingering aroma. Drinking is available again when this ends."),
                    i*Cycle,morale,Morale(false));
            Add(db,ReserveFinish,Pick("窖藏余韵","Reserve Finish"),
                Pick("窖藏酒的香气久久未散。余韵结束后可再次饮酒。","The bouquet lingers. Drinking is available again when this ends."),
                Duration(true),morale,Morale(true));
            for(int bonus=1;bonus<=2;bonus++)
                Add(db,Toast(bonus),Pick("欢聚一堂","Good Company"),
                    SlimeText.Fmt("和另外 {0} 名复制人碰了杯。","Shared a toast in a group of {1}.",bonus,bonus+1),
                    Cycle,morale,bonus);
            foreach(bool reserve in new[]{false,true}){
                Add(db,Tipsy(reserve),Pick("微醺","Tipsy"),
                    Pick("灵感来了，脚下却有些打滑。走路时可能滑倒。","Feeling inspired but unsteady. May slip while walking."),
                    TipsySeconds(reserve),db.Attributes.Art.Id,Art);
                for(int i=0;i<WineSet.All.Length;i++)
                    Add(db,Flavor(i,reserve),Name(i),Benefit(i,reserve),Duration(reserve),
                        AttributeId(db,i),Amount(i,reserve),i==2);
            }
        }
        internal static void Grant(GameObject guest,int style,bool reserve,int group)
        {
            // The persisted finish itself is the per-guest cooldown, including after a reload.
            var fx=guest.GetComponent<Effects>();
            fx.Add(Finish(reserve),true);
            fx.Add(Flavor(style,reserve),true);
            int bonus=Company(group);
            if(bonus>0)fx.Add(Toast(bonus),true);
            fx.Add(Tipsy(reserve),true);
            if(IsTipsy(fx))guest.AddOrGet<TipsyAppearance>();
        }
    }

    // Only expand the native terrain predicate. Navigation, rolls, immunity, animation,
    // stress and recent-slip protection stay with SlipperyMonitor.
    [HarmonyPatch(typeof(SlipperyMonitor),"IsStandingOnASlipperyCell")]
    internal static class TipsyFloor
    {
        static void Postfix(SlipperyMonitor.Instance __0,ref bool __result)
        {
            if(__result || __0==null || !__0.IsWalking || !DrinkBuffs.IsTipsy(__0.effects) || __0.IsImmune)return;
            int cell=Grid.PosToCell(__0);
            if(!Grid.IsValidCell(cell))return;
            int below=Grid.OffsetCell(cell,0,-1);
            if(!Grid.IsValidCell(below))return;
            var floor=Grid.Objects[below,(int)ObjectLayer.FoundationTile];
            __result=floor==null || !floor.HasTag(GameTags.PreventsSlipping);
        }
    }
}
