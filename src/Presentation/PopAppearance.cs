using UnityEngine;
using Klei.AI;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // SetActive can return before this component's OnSpawn on Moono. Keep the
        // source's unsettled diet entries until the target calorie monitor is ready.
        private CreatureCalorieMonitor.Stomach incomingChargeMeal;
        private void InheritCharge(float sourceAge,CreatureCalorieMonitor.Stomach meal)
        {
            lastAge=sourceAge;
            incomingChargeMeal=meal;
            FinishChargeMeal();
        }
        private void FinishChargeMeal()
        {
            if(incomingChargeMeal==null || stomach?.stomach?.diet==null)return;
            SlimeDigestion.Mature(incomingChargeMeal,stomach.stomach,charging:true);
            incomingChargeMeal=null;
        }

        // Like maturation, create the actual target prefab so saves, filters and the
        // creature index agree. Do not dispatch a death or a growth event.
        private bool ReplaceChargedPop()
        {
            var prefab=Assets.TryGetPrefab(baby ? Species.ChargedPop.Baby : Species.ChargedPop.Id);
            if(!prefab)return false;
            var next=Util.KInstantiate(prefab,transform.GetPosition());
            if(!next)return false;
            var life=next.GetComponent<SlimeLife>();
            life.phase=phase;
            life.locked=locked;
            life.happySeconds=happySeconds;
            life.preferredKcal=preferredKcal;
            life.tameRecorded=tameRecorded;
            life.popCooldown=popCooldown;
            life.burstProgress=burstProgress;
            life.popAnger=popAnger;
            life.popSpent=popSpent;
            next.SetActive(true);
            var source=GetComponent<PrimaryElement>();
            var dest=next.GetComponent<PrimaryElement>();
            dest.Temperature=source.Temperature;
            if(source.DiseaseCount>0)dest.AddDisease(source.DiseaseIdx,source.DiseaseCount,"Lightning Rod");
            foreach(var amount in gameObject.GetAmounts().ModifierList){
                var target=amount.amount.Lookup(next);
                if(target!=null)target.value=amount.value;
            }
            life.InheritCharge(age.value,stomach?.stomach);
            next.GetComponent<Effects>().CopyEffects(GetComponent<Effects>());
            var name=GetComponent<UserNameable>()?.savedName;
            if(!string.IsNullOrEmpty(name))next.GetComponent<UserNameable>()?.SetName(name);
            next.GetComponent<Navigator>().SetCurrentNavType(GetComponent<Navigator>().CurrentNavType);
            var facing=GetComponent<Navigator>().facing;
            if(facing && next.GetComponent<Navigator>().facing)next.GetComponent<Navigator>().facing.SetFacing(facing.GetFacing());
            if(SelectTool.Instance!=null && SelectTool.Instance.selected==GetComponent<KSelectable>())
                SelectTool.Instance.Select(next.GetComponent<KSelectable>());
            ReleaseCall();
            paid=true;
            gameObject.DeleteObject();
            return true;
        }
    }
}
