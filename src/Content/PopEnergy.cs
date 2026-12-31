using System;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // All counters count ISim200ms steps. Neither gifts nor raw animation playback dispatch an event.
        [Serialize] bool popSpent;
        [Serialize] int popCooldown,popCheck,popAnger;
        Guid warning;
        static StatusItem popWarning;
        void Warn(bool show)
        {
            if(show==(warning!=Guid.Empty))return;
            if(popWarning==null)
            {
                popWarning=new StatusItem("PuddingPopWarning",Pick("暴躁","Agitated"),
                    Pick("幸福度低于 −10。恢复到 −10 即可解除，持续超过 30 秒将自爆。","Happiness below −10. Reach −10 to calm down before 30 seconds elapse."),"",StatusItem.IconType.Info,NotificationType.BadMinor,false,default(HashedString),showWorldIcon:true);
                popWarning.resolveStringCallback=(_,data)=>Fmt("暴躁 · 剩余 {0:0.0} 秒","Agitated · {0:0.0} s left",Math.Max(0,150-((SlimeLife)data).popAnger)*.2f);
            }
            warning=GetComponent<KSelectable>().ToggleStatusItem(popWarning,warning,show,this);
        }
        bool TickPop(float dt)
        {
            if(popSpent)return true;
            bool cooling=popCooldown>0;
            if(cooling)popCooldown--;
            if(baby || Held || Splitting || !Grid.IsWorldValidCell(Grid.PosToCell(gameObject)))
            {
                popCheck=popAnger=0;Warn(false);return false;
            }
            popAnger=BlastMath.AdvanceAnger(Happiness,popAnger);
            Warn(popAnger>0);
            if(popAnger>150)
            {
                popSpent=true;locked=0;pendingNatural=false;phase=Rules.Phase.Failed;
                int at=Grid.PosToCell(gameObject);
                var hp=GetComponent<Health>();
                if(hp)hp.Damage(hp.hitPoints+1);
                BlastWorld.StartPop(at,PopCharged,false,gameObject);
                return true;
            }
            if(!BlastMath.CanRoll(cooling,Happiness,ref popCheck))return false;
            if(UnityEngine.Random.value>=BlastMath.HappyChance(Happiness))return false;
            popCooldown=50;
            gameObject.GetSMI<AnimInterruptMonitor.Instance>()?.PlayAnim("react_happy");
            BlastWorld.StartPop(Grid.PosToCell(gameObject),PopCharged,true,gameObject);
            return false;
        }

    }
}
