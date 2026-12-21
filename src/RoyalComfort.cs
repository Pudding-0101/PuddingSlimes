using System;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class RoyalReunion
    {
        // Independent of the story pair. Sandbox duplicates can never stack the bonus.
        internal bool SharesPen(GameObject actor)
        {
            var pen=Pen(actor);
            if(pen==null) return false;
            var others=actor.PrefabID()==QueenConfig.ID ? princesses : queens;
            foreach(var other in others)
                if(other && Pen(other.gameObject)==pen) return true;
            return false;
        }
        private static CavityInfo Pen(GameObject actor)
        {
            if(!actor.activeInHierarchy || actor.HasTag(GameTags.Stored) || actor.HasTag(GameTags.Dead) ||
                actor.HasTag(GameTags.Dying)) return null;
            int cell=Grid.PosToCell(actor);
            if(!Grid.IsWorldValidCell(cell)) return null;
            var cavity=Game.Instance.roomProber?.GetCavityForCell(cell);
            return cavity?.room?.roomType==Db.Get().RoomTypes.CreaturePen ? cavity : null;
        }
    }

    public sealed partial class PrincessCare
    {
        private static StatusItem togetherStatus;
        private AttributeModifier togetherBonus;
        private Guid familyLine;
        [Serialize] private bool wasTogether;
        private bool together;
        private RoyalReunion family;
        private void UpdateFamily()
        {
            if(!family) family=SaveGame.Instance.GetComponent<RoyalReunion>();
            if(!family) return;
            bool next=family.SharesPen(gameObject);
            if(next!=together)
            {
                if(togetherStatus==null)
                    togetherStatus=new StatusItem("PuddingRoyalTogether",SlimeText.Pick("母女共处","Together in the Stable"),SlimeText.Pick("公主和皇后在同一间畜舍，双方幸福度各 +1。","The Princess and Queen each gain 1 Happiness while sharing a Stable."),"",
                        StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                if(togetherBonus==null) togetherBonus=new AttributeModifier(mood.Id,1f,SlimeText.Pick("母女共处","Together in the Stable"));
                if(next)
                {
                    mood.Add(togetherBonus);
                    familyLine=GetComponent<KSelectable>().AddStatusItem(togetherStatus,this);
                    if(!wasTogether) GetComponent<Delight>().Request();
                }
                else
                {
                    mood.Remove(togetherBonus);
                    familyLine=GetComponent<KSelectable>().RemoveStatusItem(familyLine);
                }
                together=next;
            }
            wasTogether=next;
        }
    }
}
