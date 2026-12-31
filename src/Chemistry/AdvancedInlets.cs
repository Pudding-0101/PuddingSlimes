using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // No secondary buffer: use the native queue, its in-progress storage,
    // and the exact same inStorage used by duplicant deliveries.
    [SkipSaveFileSerialization]
    public sealed class AdvancedInlets:KMonoBehaviour
    {
        const int Clean=1, Dirty=2;
        static readonly CellOffset[] Ports={new CellOffset(-1,2),new CellOffset(-1,1)};
        const ConduitType InputKind=ConduitType.Liquid;
        readonly FlowUtilityNetwork.NetworkItem[] ends=new FlowUtilityNetwork.NetworkItem[Ports.Length];
        readonly int[] cells=new int[Ports.Length];
        AdvancedMixer mixer;
        Operational power;
        ConduitFlow liquids;
        Tag water,ethanol,gel;
        static Tag Solution=>AmmoniaMatter.Solution;
        static Tag Spent=>ExtractOrder.Spent;
        int mask;
        bool updating;
        internal static void Install(GameObject go)
        {
            ChemLayouts.Preview(go);
            for(int i=0;i<Ports.Length;i++)
                go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(InputKind,Ports[i]);
            go.AddOrGet<AdvancedInlets>();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            mixer=GetComponent<AdvancedMixer>();
            power=GetComponent<Operational>();
            var build=GetComponent<Building>();
            water=SimHashes.Water.CreateTag();ethanol=SimHashes.Ethanol.CreateTag();gel=ValeMatter.Dirty;
            for(int i=0;i<Ports.Length;i++){
                cells[i]=Grid.OffsetCell(build.NaturalBuildingCell(),build.GetRotatedOffset(Ports[i]));
                if(!Grid.IsValidCell(cells[i]))throw new InvalidOperationException("Invalid advanced mixer inlet");
            }
            liquids=Game.Instance.liquidConduitFlow;
            for(int i=0;i<Ports.Length;i++){
                var endpoint=ends[i]=new FlowUtilityNetwork.NetworkItem(InputKind,Endpoint.Sink,cells[i],gameObject);
                Game.Instance.liquidConduitSystem.AddToNetworks(cells[i],endpoint,true);
            }
            liquids.AddConduitUpdater(ReceiveLiquid);
            Refresh();
        }
        protected override void OnCleanUp()
        {
            updating=true;
            if(liquids!=null)liquids.RemoveConduitUpdater(ReceiveLiquid);
            for(int i=0;i<Ports.Length;i++){
                if(ends[i]==null || Game.Instance==null)continue;
                Game.Instance.liquidConduitSystem.RemoveFromNetworks(cells[i],ends[i],true);
                ends[i]=null;
            }
            if(mixer)mixer.Lines=null;
            base.OnCleanUp();
        }
        int FeedFor(Tag item)=>(item==water || item==ethanol || item==Solution)?Clean:(item==gel || item==Spent)?Dirty:0;
        bool Wired(Tag item)=> (mask & FeedFor(item))!=0;
        void Refresh()
        {
            int next=(liquids.HasConduit(cells[0])?Clean:0)|(liquids.HasConduit(cells[1])?Dirty:0);
            if(mask==next)return;
            mask=next;
            // The base class creates exactly one FetchList2 per material.
            // Cancel an in-flight manual job before a newly connected network feeds it.
            var tasks=mixer.DebugFetchLists;
            for(int i=tasks.Count-1;i>=0;i--){
                var task=tasks[i];
                bool cancel=false;
                foreach(var id in task.MinimumAmount.Keys)if(Wired(id)){cancel=true;break;}
                if(cancel){tasks.RemoveAt(i);task.Cancel("Advanced chemical inlet connected");}
            }
            mixer.SetQueueDirty();
        }
        // Only the current station's transient missing-amount maps are filtered.
        // No changes to any recipe, global tag or fetch task type.
        internal void Filter(Dictionary<Tag,float> needs)
        {
            if(mask==0 || needs.Count==0)return;
            if((mask&Clean)!=0){needs.Remove(water);needs.Remove(ethanol);needs.Remove(Solution);}
            if((mask&Dirty)!=0){needs.Remove(gel);needs.Remove(Spent);}
        }
        internal static float Limit(float want,float stocked,float roomKg,float kgPerUnit,float packetUnits)
        {
            if(!(want>stocked) || !(stocked>=0) || !(roomKg>0) || !(kgPerUnit>0) || !(packetUnits>0))return 0;
            return Math.Min(want-stocked,Math.Min(roomKg/kgPerUnit,packetUnits));
        }
        float Demand(Tag tag,float available)
        {
            float need=0;
            foreach(var order in mixer.GetRecipes()){
                int count=mixer.GetRecipePrefetchCount(order);
                if(count<=0)continue;
                foreach(var ingredient in order.ingredients)
                    if(ingredient.material==tag)need+=ingredient.amount*count;
            }
            if(need<=0)return 0;
            var bin=mixer.inStorage;
            return Limit(need,bin.GetAmountAvailable(tag),bin.capacityKg-bin.ExactMassStored(),1f,available);
        }
        bool Enabled()
        {
            if(!mixer || mixer.Lines!=this)return false;
            Refresh();
            return power.IsOperational && mixer.HasAnyOrder && mixer.inStorage!=null;
        }
        void ReceiveLiquid(float dt)
        {
            if(updating || dt<=0)return;
            updating=true;
            try{
                if(!Enabled())return;
                if((mask&Clean)!=0){
                    if(liquids.GetContents(cells[0]).element==AmmoniaMatter.Aqueous)Receive(0,Solution,AmmoniaMatter.Aqueous);
                    else if(liquids.GetContents(cells[0]).element==SimHashes.Ethanol)Receive(0,ethanol,SimHashes.Ethanol);
                    else Receive(0,water,SimHashes.Water);
                }
                if((mask&Dirty)!=0){
                    var id=WetIds.HashOf(ExtractOrder.Spent);
                    if(liquids.GetContents(cells[1]).element==id)Receive(1,Spent,id);
                    else Receive(1,gel,WetIds.HashOf(ValeMatter.Dirty));
                }
            }finally{updating=false;}
        }
        void Receive(int i,Tag tag,SimHashes type)
        {
            var p=liquids.GetContents(cells[i]);
            if(p.element!=type || p.mass<=0)return;
            float take=Demand(tag,p.mass);
            if(take<=0 || p.mass-take==p.mass)return;
            var removed=liquids.RemoveElement(cells[i],take);
            if(removed.mass>0)mixer.inStorage.AddLiquid(removed.element,removed.mass,
                removed.temperature,removed.diseaseIdx,removed.diseaseCount,false,false);
        }
    }

    // Both maps are freshly built per fabricator and recycled after UpdateOpenOrders.
    [HarmonyPatch(typeof(ComplexFabricator),"UpdateFetches")]
    internal static class AdvancedFetches
    {
        static void Prefix(ComplexFabricator __instance,DictionaryPool<Tag,float,ComplexFabricator>.PooledDictionary __0)
        {
            if(__instance is AdvancedMixer mixer && mixer.Lines)mixer.Lines.Filter(__0);
            else if(__instance is PrepTable table && table.Inlet)table.Inlet.Filter(__0);
            else if(__instance is MicrobeMusher musher)musher.GetComponent<MusherInlet>()?.Filter(__0);
        }
    }
    [HarmonyPatch(typeof(ComplexFabricator),"UpdateMaterialNeeds")]
    internal static class AdvancedNeeds
    {
        static void Prefix(ComplexFabricator __instance,Dictionary<Tag,float> __0)
        {
            if(__instance is AdvancedMixer mixer && mixer.Lines)mixer.Lines.Filter(__0);
            else if(__instance is PrepTable table && table.Inlet)table.Inlet.Filter(__0);
            else if(__instance is MicrobeMusher musher)musher.GetComponent<MusherInlet>()?.Filter(__0);
            else if(__instance is WineKeg keg)KegFeed.Filter(__0,!keg.allowManualFluidDelivery);
        }
    }
}
