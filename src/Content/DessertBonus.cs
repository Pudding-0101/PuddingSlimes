using System;
using HarmonyLib;
using Klei.AI;

namespace Pudding.Slimes
{
    // Stable save key shared by both desserts, regardless of their eventual display name.
    [HarmonyPatchCategory(Entry.AfterDatabase)]
    [HarmonyPatch(typeof(Edible),"AddOnConsumeEffects")]
    internal static class DessertBonus
    {
        internal const string ID="PuddingDessertBonus";
        internal const float Points=3f;
        internal static bool Applies(string food)=>food==Goods.RoyalFood || food==Goods.Caramel;
        internal static string Description=>SlimeText.Pick(
            "复制人食用缤纷果冻或焦糖布丁后获得「甜蜜动力」，全属性 +3。每吃下 1,000 千卡，持续时间增加 1 周期，属性加成不叠加。",
            "Eating Rainbow Jelly or Caramel Pudding grants Duplicants Sweet Motivation (+3 to all attributes). Each 1,000 kcal eaten adds one cycle to its duration. The bonus does not stack.");

        internal static void Register(Db db)
        {
            if(db.effects.TryGet(ID)!=null)return;
            string title=SlimeText.Pick("甜蜜动力","Sweet Motivation");
            var effect=new Effect(ID,title,Description,Rules.Cycle,true,true,false);
            foreach(var skill in db.Attributes.resources)
                if(skill.IsTrainable && skill.IsProfession)
                    effect.Add(new AttributeModifier(skill.Id,Points,title));
            db.effects.Add(effect);
        }

        // Edible reports calories, not kcal. StopConsuming clears this counter after this call.
        internal static float Seconds(string food,float calories)
            =>Applies(food) && calories>0f && !float.IsInfinity(calories)
                ? calories/1000000f*Rules.Cycle : 0f;

        internal static void Credit(EffectInstance active,float seconds,bool fresh)
        {
            if(active!=null && seconds>0f)
                active.timeRemaining=(fresh?0f:Math.Max(0f,active.timeRemaining))+seconds;
        }

        static void Postfix(Edible __instance,WorkerBase __0)
        {
            float seconds=Seconds(__instance.FoodID,__instance.caloriesConsumed);
            if(seconds<=0f || !__0 || !__0.GetComponent<MinionIdentity>())return;
            var effects=__0.GetComponent<Effects>();
            if(!effects)return;
            // Only the eater's saved instance changes. Effects.Add resets existing timers.
            var current=effects.Get(ID);
            Credit(current ?? effects.Add(ID,true),seconds,current==null);
        }
    }
}
