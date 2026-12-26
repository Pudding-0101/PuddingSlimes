using System;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WineKeg
    {
        // The output route is a saved user choice. Merely building a pipe never changes it.
        internal static readonly CellOffset Outlet=new CellOffset(1,0);
        FlowUtilityNetwork.NetworkItem sink;
        ConduitFlow flow;
        int outlet;
        bool sending;
        internal static void ConfigureOutlet(GameObject go)
        {
            ChemLayouts.Preview(go);
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Inlet);
            go.AddComponent<ConduitSecondaryOutput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Outlet);
        }
        void StartOutlet()
        {
            var b=GetComponent<Building>();
            outlet=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Outlet));
            if(!Grid.IsValidCell(outlet))return;
            flow=Game.Instance.liquidConduitFlow;
            StartInlet(b);
            sink=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Source,outlet,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(outlet,sink,true);
            flow.AddConduitUpdater(Pump,ConduitFlowPriority.Dispense);
        }
        protected override void OnCleanUp()
        {
            sending=true;
            StopInlet();
            if(flow!=null)flow.RemoveConduitUpdater(Pump);
            if(sink!=null && Game.Instance!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(outlet,sink,true);
            base.OnCleanUp();
        }
        PrimaryElement Waiting
        {
            get{
                if(batch>=0 || outStorage==null)return null;
                foreach(var o in outStorage.items){
                    if(o==null)continue;
                    var p=o.GetComponent<PrimaryElement>();
                    if(p!=null && p.Mass>0 && p.Element.IsLiquid && WineCargo.Match(p.ElementID))return p;
                }
                return null;
            }
        }
        string RouteName=>pipe?Pick("管道","Pipe"):Pick("瓶装","Bottles");
        void OutputButton()
        {
            CellarBuildings.Button(gameObject,pipe?Pick("改为瓶装出酒","Switch to bottles"):Pick("改为管道出酒","Switch to pipe"),()=>{
                if(sending)return;
                pipe=!pipe;
                if(!pipe)BottleRemainder();
                SetQueueDirty();
            },Pick("管道模式下，未接管或堵管会暂停出酒。切回瓶装时，仅装瓶尚未排出的酒。",
                "Pipe mode holds wine if disconnected or blocked. Switching to bottles packages only the remainder."));
        }
        void BottleRemainder()
        {
            var p=Waiting;
            if(p==null)return;
            WineCargo.Bottle(p.ElementID,p.Mass,p.Temperature,p.DiseaseIdx,p.DiseaseCount,
                transform.GetPosition()+new Vector3(.7f,.3f,0));
            outStorage.ConsumeIgnoringDisease(p.gameObject);
            SetQueueDirty();
        }
        // The cook has finished. Change the actual must into finished wine before
        // queuing pipe delivery. A save during discharge contains only the remaining liquid.
        void OpenTap(PrimaryElement p)
        {
            var id=WetIds.HashOf(WineSet.All[batch].Id);
            float mass=p.Mass,k=p.Temperature;
            byte germ=p.DiseaseIdx;int count=p.DiseaseCount;
            outStorage.ConsumeIgnoringDisease(p.gameObject);
            outStorage.AddLiquid(id,mass,k,germ,count,false,false);
            Clear();
        }
        internal static float Balance(float stored,float sent)=>Math.Max(0,stored-Math.Max(0,sent));
        void Pump(float dt)
        {
            if(!pipe || sending || dt<=0 || batch>=0 || !flow.HasConduit(outlet))return;
            var p=Waiting;
            if(p==null || WineSet.Hot(p.Temperature))return;
            var line=flow.GetContents(outlet);
            if(line.mass>0 && line.element!=p.ElementID)return;
            float mass=p.Mass,offer=Math.Min(mass,10f*dt);
            if(offer<=0 || mass-offer==mass)return;
            sending=true;
            try{
                int germs=ChemMath.Germs(p.DiseaseCount,offer,mass);
                float sent=flow.AddElement(outlet,p.ElementID,offer,p.Temperature,p.DiseaseIdx,germs);
                if(!(sent>0))return;
                var rest=Balance(mass,sent);
                if(rest==0){
                    outStorage.ConsumeIgnoringDisease(p.gameObject);
                    SetQueueDirty();
                }else{
                    p.ModifyDiseaseCount(-ChemMath.Germs(germs,sent,offer),"Keg outlet");
                    p.Mass=rest;
                    outStorage.Trigger((int)GameHashes.OnStorageChange,p.gameObject);
                }
            }finally{sending=false;}
        }
    }
}
