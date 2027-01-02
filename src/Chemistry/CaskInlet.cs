using System;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class CaskFeed
    {
        internal static readonly CellOffset Inlet=new CellOffset(0,0); // lower left on the 2×2 cask
        internal static readonly CellOffset Outlet=new CellOffset(1,0);
        internal static bool Manual(bool enabled,bool sealedBatch,bool connected)
            =>enabled && !sealedBatch && !connected;
        internal static bool Matches(int selection,SimHashes element)
            =>selection>=0 && selection<WineSet.All.Length &&
              element==WetIds.HashOf(WineSet.All[selection].Id);
        internal static float Intake(int selection,bool enabled,bool sealedBatch,int percent,
            float kg,float space,SimHashes element,float kelvin,float packet,float dt)
        {
            if(!enabled || sealedBatch || !(dt>0) || !(packet>0) ||
               !Matches(selection,element) || !(kelvin>0) || WineSet.Hot(kelvin))return 0;
            float take=AdvancedInlets.Limit(CaskRules.Target(percent),kg,space,1f,Math.Min(packet,10f*dt));
            // Don't remove a float-sized remainder that cannot change the receiving stack.
            return kg+take>kg && packet-take<packet?take:0;
        }
        internal static void Configure(GameObject go)
        {
            ChemLayouts.Preview(go);
            go.AddComponent<ConduitSecondaryOutput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Outlet);
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Inlet);
        }
    }

    public sealed partial class WineStore
    {
        // WineStore is shared with the bar. Only a cask creates or services this endpoint.
        ConduitFlow inletFlow;
        FlowUtilityNetwork.NetworkItem inletEnd;
        Operational inletOperational;
        int inletCell;
        bool receivingWine;
        bool Piped=>inletEnd!=null && inletFlow!=null && inletFlow.HasConduit(inletCell);
        // Prevent in-flight bottles merging before OnCargo can return them to the floor.
        internal bool ProtectBatch=>Locked || (cask && Piped && !receivingWine);

        void StartCaskInlet()
        {
            var b=GetComponent<Building>();
            inletCell=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(CaskFeed.Inlet));
            if(!Grid.IsValidCell(inletCell))return;
            inletOperational=GetComponent<Operational>();
            inletFlow=Game.Instance.liquidConduitFlow;
            inletEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,inletCell,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(inletCell,inletEnd,true);
            inletFlow.AddConduitUpdater(ReceiveWine);
            outletCell=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(CaskFeed.Outlet));
            if(!Grid.IsValidCell(outletCell))return;
            outletEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Source,outletCell,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(outletCell,outletEnd,true);
            inletFlow.AddConduitUpdater(DispenseReserve,ConduitFlowPriority.Dispense);
        }
        void StopCaskInlet()
        {
            if(outletEnd!=null){
                inletFlow?.RemoveConduitUpdater(DispenseReserve);
                if(Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(outletCell,outletEnd,true);
                outletEnd=null;
            }
            if(inletEnd==null)return;
            if(inletFlow!=null)inletFlow.RemoveConduitUpdater(ReceiveWine);
            if(Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(inletCell,inletEnd,true);
            inletEnd=null;
            inletFlow=null;
        }
        void SyncCaskDelivery(bool connected)
        {
            // Keep the user's saved permission separate from whether a hauler is needed.
            fetch.Pause(!CaskFeed.Manual(accepting,Locked,connected),"Wine cask inlet");
        }
        void ReceiveWine(float dt)
        {
            if(inletEnd==null || receivingWine || changing || bin==null || !(dt>0))return;
            bool connected=Piped;
            SyncCaskDelivery(connected);
            if(!connected || !accepting || Locked || Reserve ||
                (inletOperational!=null && !inletOperational.IsOperational))return;
            var packet=inletFlow.GetContents(inletCell);
            if(!(packet.mass>0))return;
            float take=CaskFeed.Intake(choice,accepting,Locked,FillPercent,Kg,
                bin.capacityKg-bin.ExactMassStored(),packet.element,packet.temperature,packet.mass,dt);
            if(!(take>0))return;
            // Never cool an already spoiled batch before the existing spoilage handler runs.
            foreach(var item in bin.items){
                if(item==null)continue;
                var pe=item.GetComponent<PrimaryElement>();
                if(pe==null || pe.ElementID!=packet.element || WineSet.Hot(pe.Temperature))return;
            }
            receivingWine=true;
            try{
                var got=inletFlow.RemoveElement(inletCell,take);
                if(!(got.mass>0))return;
                // The same Storage.OnStorageChange handler used by bottles seals immediately.
                bin.AddLiquid(got.element,got.mass,got.temperature,got.diseaseIdx,got.diseaseCount,false,false);
            }finally{receivingWine=false;}
        }
        FlowUtilityNetwork.NetworkItem outletEnd;
        int outletCell;
        bool OutputConnected=>outletEnd!=null && inletFlow!=null && inletFlow.HasConduit(outletCell);
        string MatureLabel(){
            if(OutputMode==1)return Pick("已熟成 · 自动装瓶","Mature · Auto-bottling");
            if(OutputMode!=2)return Pick("已熟成 · 手动取酒","Mature · Manual draw");
            if(!OutputConnected)return Pick("已熟成 · 等待连接右下绿口","Mature · Connect lower right outlet");
            var packet=inletFlow.GetContents(outletCell);
            if(packet.mass>0 && (packet.element!=WetIds.HashOf(W.Reserve) || packet.mass>=10f))
                return Pick("已熟成 · 等待管道畅通","Mature · Waiting for pipe space");
            return Pick("已熟成 · 管道输出","Mature · Pipe output");
        }
        void DispenseReserve(float dt)
        {
            if(outputMode!=2 || !CanDischarge(dt) || !OutputConnected)return;
            var id=WetIds.HashOf(W.Reserve);
            var line=inletFlow.GetContents(outletCell);
            if(line.mass>0 && line.element!=id)return;
            for(int i=0;i<bin.items.Count;i++){
                var obj=bin.items[i];
                if(obj==null)continue;
                var p=obj.GetComponent<PrimaryElement>();
                if(p==null || p.ElementID!=id || !(p.Mass>0))continue;
                float mass=p.Mass,offer=PipeOffer(mass,p.Temperature,dt);
                if(!(offer>0))return;
                changing=true;
                try{
                    int germs=ChemMath.Germs(p.DiseaseCount,offer,mass);
                    float sent=inletFlow.AddElement(outletCell,id,offer,p.Temperature,p.DiseaseIdx,germs);
                    if(!(sent>0))return;
                    float rest=WineKeg.Balance(mass,sent);
                    if(rest==0)bin.ConsumeIgnoringDisease(obj);
                    else{
                        p.ModifyDiseaseCount(-ChemMath.Germs(germs,sent,offer),"Wine cask outlet");
                        p.Mass=rest;
                        bin.Trigger((int)GameHashes.OnStorageChange,obj);
                    }
                    Reconcile(0,autoSent:sent);
                    if(!Locked)Refresh();
                }finally{changing=false;}
                return;
            }
        }
        internal static float PipeOffer(float mass,float kelvin,float dt){
            float offer=Math.Min(mass,10f*dt);
            return kelvin>0 && !WineSet.Hot(kelvin) && offer>0 && mass-offer<mass?offer:0;
        }
        string InletLabel()
        {
            if(!Piped)return Pick(" · 瓶装配送"," · Bottled delivery");
            var p=inletFlow.GetContents(inletCell);
            if(p.mass>0 && (!CaskFeed.Matches(choice,p.element) || WineSet.Hot(p.temperature)))
                return Pick(" · 白口酒款或温度不符"," · Check inlet wine or temperature");
            return Pick(" · 管道入酒"," · Piped wine");
        }
    }
}
