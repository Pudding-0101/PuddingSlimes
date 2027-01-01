using System;
using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WineKeg
    {
        // Only the ingredient bin for the next charge needs a shortage indicator.
        // These are runtime UI handles. The saved fermentation batch is authoritative.
        Guid shortageId;
        Dictionary<Tag,float> displayedShortage,shortageScratch;
        static StatusItem kegWork,kegQueue;

        void SetKegStatusItems()
        {
            if(kegWork==null){
                kegWork=new StatusItem("PuddingKegWork",Pick("接种","Inoculation"),
                    Pick("厨师将酵母和主料混合。接种后，这一批无需补料。",
                         "A cook mixes the yeast with the ingredients. No more ingredients are needed for this batch."),
                    "",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                kegWork.resolveStringCallback=(text,data)=>data is WineKeg keg && keg.batch>=0
                    ?Pick("本批已接种","Batch inoculated"):text;
                kegQueue=new StatusItem("PuddingKegQueue",Pick("配方已排队","Recipe queued"),
                    Pick("酿酒桶每次只为一批备料。取完酒后才开始备下一批。",
                         "The keg accepts one batch at a time. The next batch can load once the keg is empty."),
                    "",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
            }
            // After inoculation the native working order has no product name to format.
            workingStatusItem=kegWork;
            if(fabricatorSM!=null){
                // Prefetch is deliberately zero during fermentation, even for continuous orders.
                // The keg's own Label covers true idle, filling, fermentation and draining.
                fabricatorSM.idleQueue_StatusItem=null;
                fabricatorSM.waitingForMaterial_StatusItem=kegQueue;
            }
        }

        void ClearKegShortage()
        {
            if(shortageId!=Guid.Empty)GetComponent<KSelectable>().RemoveStatusItem(shortageId,false);
            shortageId=Guid.Empty;
            displayedShortage=null;
        }
        void RefreshKegShortage()
        {
            // Use the same gate as the liquid inlet, deliveries and inoculation. A queued
            // repeat does not become a real demand until the previous batch is drained.
            var recipe=QueuedBatch();
            if(recipe==null){ClearKegShortage();return;}
            var world=ClusterUtil.GetMyWorld(this);
            if(world==null || world.worldInventory==null){ClearKegShortage();return;}
            if(shortageScratch==null)shortageScratch=new Dictionary<Tag,float>(3);
            shortageScratch.Clear();
            bool changed=false;
            foreach(var part in recipe.ingredients){
                Tag tag=part.material;
                float have=inStorage.GetAmountAvailable(tag)+buildStorage.GetAmountAvailable(tag)
                    +world.worldInventory.GetTotalAmount(tag,true);
                float need=part.amount-have;
                if(need<=.00001f)continue;
                shortageScratch[tag]=need;
                if(displayedShortage==null || !displayedShortage.TryGetValue(tag,out float old) ||
                    Math.Abs(old-need)>.00001f)changed=true;
            }
            if(shortageScratch.Count==0){ClearKegShortage();return;}
            if(!changed && displayedShortage!=null && shortageScratch.Count==displayedShortage.Count)return;
            ClearKegShortage();
            // The status item retains its data. Keep its dictionary stable until removal.
            displayedShortage=new Dictionary<Tag,float>(shortageScratch);
            shortageId=GetComponent<KSelectable>().AddStatusItem(Db.Get().BuildingStatusItems.MaterialsUnavailable,displayedShortage);
        }
    }
}
