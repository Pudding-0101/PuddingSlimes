using System;
using System.Collections.Generic;
using UnityEngine;
using Pudding.Slimes.Chemistry;

namespace Pudding.Slimes
{
    // Optional water inlet and common juice outlet. Preview and network use the same offsets.
    [SkipSaveFileSerialization]
    public sealed class PrepLiquidPorts:KMonoBehaviour
    {
        internal static readonly CellOffset Port=new CellOffset(1,0);
        internal static readonly CellOffset Outlet=new CellOffset(-1,0);
        FlowUtilityNetwork.NetworkItem endpoint,source;
        ConduitFlow flow;
        Operational op;
        PrepTable table;
        Tag water;
        int cell,output;
        bool connected,busy;
        internal static void Install(GameObject go)
        {
            ChemLayouts.Preview(go);
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Port);
            go.AddComponent<ConduitSecondaryOutput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Outlet);
            go.AddOrGet<PrepLiquidPorts>();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            table=GetComponent<PrepTable>();
            op=GetComponent<Operational>();
            water=SimHashes.Water.CreateTag();
            var b=GetComponent<Building>();
            cell=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Port));
            output=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Outlet));
            if(!Grid.IsValidCell(cell) || !Grid.IsValidCell(output))return;
            flow=Game.Instance.liquidConduitFlow;
            endpoint=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,cell,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(cell,endpoint,true);
            source=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Source,output,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(output,source,true);
            flow.AddConduitUpdater(Tick);
            flow.AddConduitUpdater(Dispense,ConduitFlowPriority.Dispense);
            SyncConnection();
        }
        protected override void OnCleanUp()
        {
            busy=true;
            if(flow!=null){flow.RemoveConduitUpdater(Tick);flow.RemoveConduitUpdater(Dispense);}
            if(source!=null && Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(output,source,true);
            if(endpoint!=null && Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(cell,endpoint,true);
            if(table)table.Inlet=null;
            base.OnCleanUp();
        }
        internal void Filter(Dictionary<Tag,float> needs)
        {
            if(connected)needs.Remove(water);
        }
        void SyncConnection()
        {
            bool next=flow.HasConduit(cell);
            if(next==connected)return;
            connected=next;
            if(next){
                var tasks=table.DebugFetchLists;
                for(int i=tasks.Count-1;i>=0;i--){
                    var task=tasks[i];
                    if(!task.MinimumAmount.ContainsKey(water))continue;
                    tasks.RemoveAt(i);
                    task.Cancel("Kitchen Prep Table water supply connected");
                }
            }
            table.SetQueueDirty();
        }
        internal static float Take(SimHashes element,float packet,float need,float stored,float room)
            =>element==SimHashes.Water?AdvancedInlets.Limit(need,stored,room,1,packet):0;
        // outStorage is serialized by the native fabricator. Never reconstruct the amount
        // from the active recipe, which may already refer to the next order on reload.
        internal static float Remainder(float mass,float accepted)=>Math.Max(0,mass-Math.Max(0,accepted));
        internal bool BottleIfDisconnected()
        {
            if(flow==null || flow.HasConduit(output))return false;
            var bin=table.outStorage;
            if(bin==null || bin.items.Count==0)return false;
            bin.DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
            table.SetQueueDirty();
            return true;
        }
        void Dispense(float dt)
        {
            if(busy || dt<=0 || !table || table.Inlet!=this)return;
            var bin=table.outStorage;
            if(bin==null || bin.items.Count==0)return;
            busy=true;
            try{
                if(BottleIfDisconnected())return;
                var obj=bin.items[0];
                var pe=obj?.GetComponent<PrimaryElement>();
                if(pe==null || !pe.Element.IsLiquid || !(pe.Mass>0))return;
                var packet=flow.GetContents(output);
                if(packet.mass>0 && packet.element!=pe.ElementID)return;
                float mass=pe.Mass,offer=Math.Min(mass,10f*dt);
                if(offer<=0 || mass-offer==mass)return;
                int germs=ChemMath.Germs(pe.DiseaseCount,offer,mass);
                float sent=flow.AddElement(output,pe.ElementID,offer,pe.Temperature,pe.DiseaseIdx,germs);
                if(!(sent>0))return;
                float left=Remainder(mass,sent);
                if(left==0){
                    bin.Remove(obj,do_disease_transfer:false);
                    Util.KDestroyGameObject(obj);
                    table.SetQueueDirty();
                }else{
                    pe.ModifyDiseaseCount(-ChemMath.Germs(germs,sent,offer),"Juice outlet");
                    pe.Mass=left;
                    bin.Trigger((int)GameHashes.OnStorageChange,obj);
                }
            }finally{busy=false;}
        }
        void Tick(float dt)
        {
            if(busy || dt<=0 || !table || table.Inlet!=this)return;
            busy=true;
            try{
                SyncConnection();
                var bin=table.inStorage;
                if(!connected || !op.IsOperational || !table.HasAnyOrder || bin==null)return;
                var packet=flow.GetContents(cell);
                if(packet.element!=SimHashes.Water || packet.mass<=0)return;
                float need=0;
                foreach(var recipe in table.GetRecipes()){
                    int n=table.GetRecipePrefetchCount(recipe);
                    if(n>0)foreach(var part in recipe.ingredients)if(part.material==water)need+=part.amount*n;
                }
                float kg=Take(packet.element,packet.mass,need,bin.GetAmountAvailable(water),bin.capacityKg-bin.ExactMassStored());
                if(kg<=0 || packet.mass-kg==packet.mass)return;
                var p=flow.RemoveElement(cell,kg);
                if(p.mass>0)bin.AddLiquid(p.element,p.mass,p.temperature,p.diseaseIdx,p.diseaseCount,false,false);
            }finally{busy=false;}
        }
    }
}
