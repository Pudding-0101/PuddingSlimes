using System;
using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // The four press products are the only pipe-delivered ingredients. Do not
    // interpret Water, bottled wine, a solvent, sugar or yeast as a substitute.
    internal static class KegFeed
    {
        static readonly string[] Ids={BrewingGoods.Berry,BrewingGoods.Lemon,BrewingGoods.CoconutJuice,BrewingGoods.Wort};
        static readonly Tag[] Juices=Array.ConvertAll(Ids,id=>(Tag)id);
        static readonly SimHashes[] Elements=Array.ConvertAll(Ids,WetIds.HashOf);
        internal static bool Liquid(Tag tag)=>Array.IndexOf(Juices,tag)>=0;
        internal static void Filter(Dictionary<Tag,float> needs,bool connected)
        {
            if(connected)foreach(var tag in Juices)needs.Remove(tag);
        }
        internal static ComplexRecipe.RecipeElement Match(ComplexRecipe recipe,SimHashes element)
        {
            if(recipe==null)return null;
            int i=Array.IndexOf(Elements,element);
            if(i>=0)foreach(var part in recipe.ingredients)
                if(part.material==Juices[i])return part;
            return null;
        }
        internal static float Intake(ComplexRecipe.RecipeElement part,float stored,float space,float packet,float dt)
        {
            if(part==null || !(dt>0))return 0;
            return AdvancedInlets.Limit(part.amount,stored,space,1f,Math.Min(packet,10f*dt));
        }
    }

    public sealed partial class WineKeg
    {
        internal static readonly CellOffset Inlet=new CellOffset(-1,0);
        FlowUtilityNetwork.NetworkItem inputEnd;
        int inlet;
        bool receiving;
        void StartInlet(Building building)
        {
            inlet=Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(Inlet));
            if(!Grid.IsValidCell(inlet))return;
            inputEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,inlet,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(inlet,inputEnd,true);
            flow.AddConduitUpdater(ReceiveJuice);
            SyncFeed();
        }
        void StopInlet()
        {
            receiving=true;
            if(inputEnd==null)return;
            if(flow!=null)flow.RemoveConduitUpdater(ReceiveJuice);
            if(Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(inlet,inputEnd,true);
            inputEnd=null;
        }
        void SyncFeed()
        {
            bool manual=!flow.HasConduit(inlet);
            if(allowManualFluidDelivery==manual)return;
            // ComplexFabricator.UpdateFetches honours this flag for liquids. Its
            // solid requests, including sugar and yeast, stay active.
            allowManualFluidDelivery=manual;
            if(!manual){
                var tasks=DebugFetchLists;
                for(int i=tasks.Count-1;i>=0;i--){
                    var task=tasks[i];
                    bool juice=false;
                    foreach(var tag in task.MinimumAmount.Keys)
                        if(KegFeed.Liquid(tag)){juice=true;break;}
                    if(!juice)continue;
                    tasks.RemoveAt(i);
                    task.Cancel("Fermentation keg inlet connected");
                }
            }
            SetQueueDirty();
        }
        void ReceiveJuice(float dt)
        {
            if(receiving || dt<=0 || inputEnd==null)return;
            receiving=true;
            try{
                SyncFeed();
                if(allowManualFluidDelivery || !operational.IsOperational || inStorage==null)return;
                var packet=flow.GetContents(inlet);
                if(!(packet.mass>0))return;
                var part=KegFeed.Match(QueuedBatch(),packet.element);
                if(part==null)return;
                // Both routes share the native, saved ingredient bin. Count what is
                // actually present again on every tick, including partial deliveries.
                float amount=KegFeed.Intake(part,inStorage.GetAmountAvailable(part.material),
                    inStorage.capacityKg-inStorage.ExactMassStored(),packet.mass,dt);
                if(amount<=0 || packet.mass-amount==packet.mass)return;
                var removed=flow.RemoveElement(inlet,amount);
                if(removed.mass<=0)return;
                inStorage.AddLiquid(removed.element,removed.mass,removed.temperature,
                    removed.diseaseIdx,removed.diseaseCount,false,false);
                SetQueueDirty();
            }finally{receiving=false;}
        }
        string FeedStatus(ComplexRecipe order)
        {
            if(allowManualFluidDelivery || inputEnd==null)return Pick("瓶装进料","Bottled feed");
            var packet=flow.GetContents(inlet);
            foreach(var part in order.ingredients){
                if(!KegFeed.Liquid(part.material) || inStorage.GetAmountAvailable(part.material)>=part.amount)continue;
                if(packet.mass>0){
                    var active=KegFeed.Match(order,packet.element);
                    if(active==null || inStorage.GetAmountAvailable(active.material)>=active.amount)
                        return Pick("白口原料不符或已足量","Inlet liquid not required");
                }
                break;
            }
            return Pick("管道进料","Piped feed");
        }
    }
}
