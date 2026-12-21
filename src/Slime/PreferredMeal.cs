using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    // The saved amount of preferred food is the clock. Do not also persist
    // a timed effect, or grant the bonus a second time when reloading.
    internal static class PreferredMeal
    {
        private const string Id="PuddingPreferredMeal";
        internal static readonly string[] Anims={"yum_pre","yum_loop","yum_pst"};

        internal static void Register(Db db)
        {
            if(db.effects.TryGet(Id)!=null) return;
            string title=SlimeText.Pick("喜爱的食物","Favorite Food");
            var effect=new Effect(Id,title,SlimeText.Pick("吃到了喜欢的食物。消耗完这部分热量后，幸福度加成结束。","Ate a favorite food. The Happiness bonus lasts until all calories from favorite foods are used up."),0f,true,false,false);
            effect.Add(new AttributeModifier(db.CritterAttributes.Happiness.Id,MealPreference.Bonus,title));
            db.effects.Add(effect);
        }

        internal static void Sync(GameObject actor,float remaining)
        {
            var effects=actor.GetComponent<Effects>();
            bool active=effects.HasEffect(Id);
            if(remaining>0 && !active) effects.Add(Db.Get().effects.Get(Id),false,Tooltip);
            else if(remaining<=0 && active) effects.Remove(Id);
        }

        internal static void Credit(GameObject actor,ref float remaining,bool favourite,float calories)
        {
            if(!favourite || calories<=0) return;
            bool first=remaining<=0;
            remaining=MealPreference.Credit(remaining,favourite,calories);
            Sync(actor,remaining);
            var fx=PopFXManager.Instance;
            if(fx!=null) fx.SpawnFX(fx.sprite_Plus,first?SlimeText.Pick("喜爱的食物　幸福度 +2","Favorite Food   +2 Happiness"):SlimeText.Pick("喜爱的食物　效果延长","Favorite Food   Duration extended"),actor.transform);
        }

        internal static void Spend(GameObject actor,ref float remaining,float delta)
        {
            if(remaining<=0 || delta>=0) return;
            remaining=MealPreference.Spend(remaining,delta);
            if(remaining<=0) Sync(actor,remaining);
        }

        private static string Tooltip(string text,object data)
        {
            var effect=(EffectInstance)data;
            var actor=effect.gameObject;
            if(actor==null) return text;
            float left=actor.TryGetComponent<PrincessCare>(out var royal) ? royal.PreferredKcal :
                actor.GetComponent<SlimeLife>()?.PreferredKcal ?? 0;
            return effect.ResolveTooltip(text,data)+(SlimeText.English ? $"\n{left:N1} kcal of favorite food left. Another helping extends the effect without increasing the bonus." : $"\n剩余偏好热量 {left:N1} 千卡。再次进食只延长效果。");
        }
    }
}
