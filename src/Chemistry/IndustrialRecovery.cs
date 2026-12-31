using KSerialization;
using UnityEngine;
using static Pudding.Slimes.Chemistry.ChemLayouts;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WetSeparation
    {
        [Serialize] bool industrial;
        [SerializeField] Storage recoveredGas;
        internal bool Recovery=>distiller && industrial && !EssenceMode;
        internal bool WasteMode=>!distiller && industrial;
        internal static readonly CellOffset GasOffset=new CellOffset(0,2);
        FlowUtilityNetwork.NetworkItem gasEnd;
        ConduitFlow gas;
        int gasCell;

        void ConnectRecovery()
        {
            var building=GetComponent<Building>();
            gasCell=Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(GasOffset));
            gas=Game.Instance.gasConduitFlow;
            gasEnd=new FlowUtilityNetwork.NetworkItem(ConduitType.Gas,Endpoint.Source,gasCell,gameObject);
            Game.Instance.gasConduitSystem.AddToNetworks(gasCell,gasEnd,true);
            gas.AddConduitUpdater(DispenseRecovered,ConduitFlowPriority.Dispense);
        }

        protected override void OnCleanUp()
        {
            if(gas!=null){
                gas.RemoveConduitUpdater(DispenseRecovered);
                if(Game.Instance!=null)Game.Instance.gasConduitSystem.RemoveFromNetworks(gasCell,gasEnd,true);
            }
            base.OnCleanUp();
        }

        // One committed parcel must leave before a new one can be made. This
        // saved bin is never routed through liquid bottles, even after a switch.
        bool GasOutletReady {
            get{
                if(gas==null || recoveredGas.ExactMassStored()>0 || !gas.HasConduit(gasCell) || gas.IsConduitFull(gasCell))return false;
                var p=gas.GetContents(gasCell);
                return p.mass<=0 || p.element==AmmoniaMatter.Vapor;
            }
        }

        void DispenseRecovered(float dt)
        {
            if(!(dt>0) || !power.IsOperational || !gas.HasConduit(gasCell))return;
            foreach(var item in recoveredGas.items){
                if(item==null)continue;
                var p=item.GetComponent<PrimaryElement>();
                if(p==null || p.ElementID!=AmmoniaMatter.Vapor || !(p.Mass>0))continue;
                float kg=Mathf.Min(dt,p.Mass);
                int germs=ChemMath.Germs(p.DiseaseCount,kg,p.Mass);
                float sent=gas.AddElement(gasCell,p.ElementID,kg,p.Temperature,p.DiseaseIdx,germs);
                if(sent>0)recoveredGas.ConsumeAndGetDisease(AmmoniaMatter.Vapor.CreateTag(),sent,out _,out _,out _);
                return;
            }
        }

        bool TreatWaste(long ticket)
        {
            if(!SeaEmpty || !ReadHeat(solution,DilutionId.CreateTag(),150,out double energy,out double capacity))return false;
            float k=(float)(energy/capacity);
            if(!LiquidAt(ElementLoader.FindElementByHash(SimHashes.DirtyWater),k))return false;
            return ChemInventory.Produce(Batch,ticket,Phase.Process,
                new[]{new ChemLot(solution,DilutionId,150)},
                new[]{new ChemLot(ports.Tank(SettledLiquid),SimHashes.DirtyWater,125,k),
                      new ChemLot(sediment,MudHash,25,k)});
        }

        string WasteStatus()
        {
            if(Batch.Stage==Phase.Empty)return Fmt("混合废液 {0:0.##} / 150 kg","Mixed Effluent {0:0.##} / 150 kg",solution.ExactMassStored());
            if(Batch.Stage==Phase.Process || Batch.Stage==Phase.Fill)
                return Fmt("废液沉降 · 剩余 {0:0.0} 秒","Effluent settling · {0:0.0} s remaining",Batch.Remaining);
            return Fmt("待排 · 污染水 {0:0.##} kg · 工业污泥 {1:0.##} kg","Remaining · Polluted Water {0:0.##} kg · Industrial Sludge {1:0.##} kg",
                ports.Stored(SettledLiquid),sediment.ExactMassStored());
        }
    }
}
