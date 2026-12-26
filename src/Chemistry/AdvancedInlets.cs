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
        const int Clean=1, Dirty=2, Rail=4;
        static readonly CellOffset[] Ports={new CellOffset(-1,2),new CellOffset(-1,1),new CellOffset(2,2)};
        static ConduitType Kind(int index)=>index==2?ConduitType.Solid:ConduitType.Liquid;
        readonly FlowUtilityNetwork.NetworkItem[] ends=new FlowUtilityNetwork.NetworkItem[3];
        readonly int[] cells=new int[3];
        AdvancedMixer mixer;
        Operational power;
        ConduitFlow liquids;
        SolidConduitFlow solids;
        Tag water,ethanol,gel;
        int mask;
        bool updating;
        internal static void Install(GameObject go)
        {
            ChemLayouts.Preview(go);
            for(int i=0;i<Ports.Length;i++)
                go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(Kind(i),Ports[i]);
            go.AddOrGet<AdvancedInlets>();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            mixer=GetComponent<AdvancedMixer>();
            power=GetComponent<Operational>();
            var build=GetComponent<Building>();
            water=SimHashes.Water.CreateTag();ethanol=SimHashes.Ethanol.CreateTag();gel=ValeMatter.Dirty;
            for(int i=0;i<3;i++){
                cells[i]=Grid.OffsetCell(build.NaturalBuildingCell(),build.GetRotatedOffset(Ports[i]));
                if(!Grid.IsValidCell(cells[i]))throw new InvalidOperationException("Invalid advanced mixer inlet");
            }
            liquids=Game.Instance.liquidConduitFlow;
            solids=Game.Instance.solidConduitFlow;
            for(int i=0;i<3;i++){
                var kind=Kind(i);
                var endpoint=ends[i]=new FlowUtilityNetwork.NetworkItem(kind,Endpoint.Sink,cells[i],gameObject);
                if(kind==ConduitType.Solid)Game.Instance.solidConduitSystem.AddToNetworks(cells[i],endpoint,true);
                else Game.Instance.liquidConduitSystem.AddToNetworks(cells[i],endpoint,true);
            }
            liquids.AddConduitUpdater(ReceiveLiquid);
            solids.AddConduitUpdater(ReceiveSolid);
            Refresh();
        }
        protected override void OnCleanUp()
        {
            updating=true;
            if(liquids!=null)liquids.RemoveConduitUpdater(ReceiveLiquid);
            if(solids!=null)solids.RemoveConduitUpdater(ReceiveSolid);
            for(int i=0;i<3;i++){
                if(ends[i]==null || Game.Instance==null)continue;
                if(Kind(i)==ConduitType.Solid)Game.Instance.solidConduitSystem.RemoveFromNetworks(cells[i],ends[i],true);
                else Game.Instance.liquidConduitSystem.RemoveFromNetworks(cells[i],ends[i],true);
                ends[i]=null;
            }
            if(mixer)mixer.Lines=null;
            base.OnCleanUp();
        }
        bool Wired(Tag item)=> (mask & ((item==water || item==ethanol)?Clean:item==gel?Dirty:Rail))!=0;
        void Refresh()
        {
            int next=(liquids.HasConduit(cells[0])?Clean:0)|(liquids.HasConduit(cells[1])?Dirty:0)|
                (solids.HasConduit(cells[2])?Rail:0);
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
            if((mask&Clean)!=0){needs.Remove(water);needs.Remove(ethanol);}
            if((mask&Dirty)!=0)needs.Remove(gel);
            if((mask&Rail)==0)return;
            foreach(var recipe in mixer.GetRecipes())
                foreach(var part in recipe.ingredients)
                    if(part.material!=water && part.material!=ethanol && part.material!=gel)needs.Remove(part.material);
        }
        internal static float Limit(float want,float stocked,float roomKg,float kgPerUnit,float packetUnits)
        {
            if(!(want>stocked) || !(stocked>=0) || !(roomKg>0) || !(kgPerUnit>0) || !(packetUnits>0))return 0;
            return Math.Min(want-stocked,Math.Min(roomKg/kgPerUnit,packetUnits));
        }
        float Demand(Tag tag,float unit,float available)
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
            return Limit(need,bin.GetAmountAvailable(tag),bin.capacityKg-bin.ExactMassStored(),unit,available);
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
                    if(liquids.GetContents(cells[0]).element==SimHashes.Ethanol)Receive(0,ethanol,SimHashes.Ethanol);
                    else Receive(0,water,SimHashes.Water);
                }
                if((mask&Dirty)!=0)Receive(1,gel,WetIds.HashOf(ValeMatter.Dirty));
            }finally{updating=false;}
        }
        void Receive(int i,Tag tag,SimHashes type)
        {
            var p=liquids.GetContents(cells[i]);
            if(p.element!=type || p.mass<=0)return;
            float take=Demand(tag,1,p.mass);
            if(take<=0 || p.mass-take==p.mass)return;
            var removed=liquids.RemoveElement(cells[i],take);
            if(removed.mass>0)mixer.inStorage.AddLiquid(removed.element,removed.mass,
                removed.temperature,removed.diseaseIdx,removed.diseaseCount,false,false);
        }
        void ReceiveSolid(float dt)
        {
            if(updating || dt<=0)return;
            updating=true;
            try{
                if(!Enabled() || (mask&Rail)==0)return;
                int cell=cells[2];
                var h=solids.GetContents(cell).pickupableHandle;
                if(!h.IsValid())return;
                var packet=solids.GetPickupable(h);
                if(!packet || !packet.PrimaryElement)return;
                var pe=packet.PrimaryElement;
                var tag=packet.gameObject.PrefabID();
                if(tag==water || tag==ethanol || tag==gel || pe.Element.IsLiquid || pe.Element.IsGas)return;
                float units=pe.Units;
                float take=Demand(tag,pe.MassPerUnit,units);
                if(take<=0 || units-take==units)return;
                var part=take>=units?solids.RemovePickupable(cell):packet.OnTake!=null?packet.Take(take):null;
                if(part)mixer.inStorage.Store(part.gameObject,hide_popups:true,do_disease_transfer:false);
            }finally{updating=false;}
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
        }
    }
    [HarmonyPatch(typeof(ComplexFabricator),"UpdateMaterialNeeds")]
    internal static class AdvancedNeeds
    {
        static void Prefix(ComplexFabricator __instance,Dictionary<Tag,float> __0)
        {
            if(__instance is AdvancedMixer mixer && mixer.Lines)mixer.Lines.Filter(__0);
            else if(__instance is PrepTable table && table.Inlet)table.Inlet.Filter(__0);
            else if(__instance is WineKeg keg)KegFeed.Filter(__0,!keg.allowManualFluidDelivery);
        }
    }
}
