using UnityEngine;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    // One physical bin for all routes. Connecting the relevant input pauses
    // native fetches; an unrelated rail never blocks a bottled slurry order.
    [SkipSaveFileSerialization]
    public sealed class TradeInputs:KMonoBehaviour
    {
        static readonly CellOffset Pipe=new CellOffset(-1,2),Rail=new CellOffset(1,2);
        FlowUtilityNetwork.NetworkItem liquidEnd,solidEnd;
        ConduitFlow liquid;
        SolidConduitFlow solid;
        TradeStation station;
        Storage bin;
        int pipe,rail;
        internal static void Install(GameObject go)
        {
            ChemLayouts.Preview(go);
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,Pipe);
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Solid,Rail);
            go.AddOrGet<TradeInputs>();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            bin=GetComponent<Storage>();
            station=GetComponent<TradeStation>();
            var b=GetComponent<Building>();
            pipe=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Pipe));
            rail=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Rail));
            if(!Grid.IsValidCell(pipe) || !Grid.IsValidCell(rail))return;
            liquid=Game.Instance.liquidConduitFlow;
            solid=Game.Instance.solidConduitFlow;
            liquidEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,pipe,gameObject);
            solidEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Solid,Endpoint.Sink,rail,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(pipe,liquidEnd,true);
            Game.Instance.solidConduitSystem.AddToNetworks(rail,solidEnd,true);
            liquid.AddConduitUpdater(ReceiveLiquid);
            solid.AddConduitUpdater(ReceiveSolid);
            station.RefreshSource();
        }
        protected override void OnCleanUp()
        {
            if(liquid!=null)liquid.RemoveConduitUpdater(ReceiveLiquid);
            if(solid!=null)solid.RemoveConduitUpdater(ReceiveSolid);
            if(Game.Instance!=null){
                if(liquidEnd!=null)Game.Instance.liquidConduitSystem.RemoveFromNetworks(pipe,liquidEnd,true);
                if(solidEnd!=null)Game.Instance.solidConduitSystem.RemoveFromNetworks(rail,solidEnd,true);
            }
            base.OnCleanUp();
        }
        internal bool Connected(bool pipeRoute)
        {
            if(pipeRoute)return liquid!=null && liquid.HasConduit(pipe);
            return solid!=null && solid.HasConduit(rail);
        }
        float Need(float kgPerUnit,float available)
            =>AdvancedInlets.Limit(station.Required,station.Deposited,bin.capacityKg-bin.ExactMassStored(),kgPerUnit,available);
        void ReceiveLiquid(float dt)
        {
            if(dt<=0 || !station || !station.CanReceive || !station.UsesPipe)return;
            station.RefreshSource();
            if(!station.Connected || !station.Ready)return;
            var packet=liquid.GetContents(pipe);
            if(packet.mass<=0 || packet.element!=WetIds.HashOf(station.InputId))return;
            if(Wine(station.Key) && WineSet.Hot(packet.temperature))return;
            float take=Need(1f,packet.mass);
            if(take<=0 || packet.mass-take==packet.mass)return;
            var got=liquid.RemoveElement(pipe,take);
            if(got.mass>0)bin.AddLiquid(got.element,got.mass,got.temperature,got.diseaseIdx,got.diseaseCount,false,false);
        }
        void ReceiveSolid(float dt)
        {
            if(dt<=0 || !station || !station.CanReceive || station.UsesPipe)return;
            station.RefreshSource();
            if(!station.Connected || !station.Ready)return;
            var handle=solid.GetContents(rail).pickupableHandle;
            if(!handle.IsValid())return;
            var cargo=solid.GetPickupable(handle);
            if(!cargo || !cargo.PrimaryElement || !cargo.gameObject.HasTag(station.InputId))return;
            float available=cargo.PrimaryElement.Units;
            float take=Need(cargo.PrimaryElement.MassPerUnit,available);
            if(station.ByPiece)take=Mathf.Floor(take);
            if(take<=0 || available-take==available)return;
            var part=take>=available?solid.RemovePickupable(rail):cargo.OnTake!=null?cargo.Take(take):null;
            if(part)bin.Store(part.gameObject,hide_popups:true,do_disease_transfer:false);
        }
    }
}
