using KSerialization;
using UnityEngine;
using static Pudding.Slimes.Chemistry.ChemLayouts;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Wear belongs to the delivered mesh. Removing it or dismantling a tank
    // therefore never resets a partial charge or transfers wear to the next mesh.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class FilterWear:KMonoBehaviour
    {
        internal const int CapacityKg=5000;
        internal const int Batches=CapacityKg/WetSeparation.SettlingBatchKg;
        [Serialize] int spent;
        internal int Remaining=>System.Math.Max(0,Batches-System.Math.Max(0,spent));
        internal string Life=>Pick("滤网耐久 ","Filter durability ")+(100*Remaining/Batches)+
            "% · "+Remaining+"/"+Batches+Pick(" 批"," batches");
        internal static bool MayStack(FilterWear a,FilterWear b)
            =>a!=null && b!=null && a.Remaining==Batches && b.Remaining==Batches;
        internal void Use(Storage slot)
        {
            if(Remaining<=0 || !slot.items.Contains(gameObject))return;
            spent=Batches-Remaining+1;
            if(Remaining==0)slot.ConsumeIgnoringDisease(gameObject);
        }
    }

    public sealed partial class WetSeparation
    {
        [SerializeField] Storage meshSlot;
        [SerializeField] ManualDeliveryKG meshFetch;
        [Serialize] bool plantBlend;
        internal bool PlantMode=>!distiller && plantBlend;
        static SimHashes BlendHash=>WetIds.HashOf(PlantBlend.Id);
        static SimHashes OilHash=>WetIds.HashOf(Solvents.PlantOil);
        internal FilterWear Mesh
        {
            get{
                if(meshSlot!=null)foreach(var item in meshSlot.items){
                    if(item==null)continue;
                    var mesh=item.GetComponent<FilterWear>();
                    if(mesh!=null && mesh.Remaining>0 &&
                       item.GetComponent<PrimaryElement>().Mass>=FiberFilter.FiberKg)return mesh;
                }
                return null;
            }
        }
        // A batch already converted to products must be allowed to empty even
        // when it exhausted the filter. Disabled buildings stop requesting supplies.
        bool NeedsFilter=>Batch.Stage==Phase.Empty || Batch.Stage==Phase.Fill || Batch.Stage==Phase.Process;
        internal string FilterStatus {
            get{
                var mesh=Mesh;
                return mesh!=null?mesh.Life:Pick("等待配送滤网","Waiting for Filter Mesh");
            }
        }
        string PlantStatus(){
            if(Batch.Stage==Phase.Empty)return Pick("植物混合液 ","Plant Blend ")+
                ports.Stored(SettlerFeed).ToString("0.##")+" / "+SettlingBatchKg+" kg";
            if(Batch.Stage==Phase.Fill || Batch.Stage==Phase.Process)
                return (Batch.Stage==Phase.Fill?Pick("注液","Filling"):Pick("油水静置分层","Separating oil and water"))+
                    " · "+(Batch.Progress*100).ToString("0")+"% · "+Batch.Remaining.ToString("0.0")+" s";
            return Pick("待排 · 植物精油 ","Remaining · Plant Oil ")+ports.Stored(SettledLiquid).ToString("0.##")+
                Pick(" kg · 污染水 "," kg · Polluted Water ")+ports.Stored(SettledWaste).ToString("0.##")+
                Pick(" kg · 底泥 "," kg · Sediment ")+sediment.ExactMassStored().ToString("0.##")+" kg";
        }
    }
}
