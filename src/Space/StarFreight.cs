using UnityEngine;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    [SkipSaveFileSerialization]
    public sealed class StarFreight:KMonoBehaviour
    {
        static readonly ConduitType[] types={ConduitType.Solid,ConduitType.Liquid,ConduitType.Gas};
        readonly int[] cells=new int[6];
        readonly FlowUtilityNetwork.NetworkItem[] ends=new FlowUtilityNetwork.NetworkItem[6];
        StarLink link;
        internal static CellOffset Offset(int n)=>new CellOffset(n%2==0?-2:2,n/2);
        internal static void Install(GameObject go){
            for(int i=0;i<6;i++){
                var port=new ConduitPortInfo(types[i/2],Offset(i));
                if(i%2==0)go.AddComponent<ConduitSecondaryInput>().portInfo=port;
                else go.AddComponent<ConduitSecondaryOutput>().portInfo=port;
            }
        }
        // Conduit.GetNetworkManager maps everything except gas to liquid.
        static IUtilityNetworkMgr Network(ConduitType type)=>type==ConduitType.Solid?
            Game.Instance.solidConduitSystem:Conduit.GetNetworkManager(type);
        protected override void OnSpawn(){
            base.OnSpawn();
            link=GetComponent<StarLink>();
            var b=GetComponent<Building>();
            for(int i=0;i<6;i++){
                int cell=cells[i]=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(Offset(i)));
                var type=types[i/2];
                ends[i]=new FlowUtilityNetwork.NetworkItem(type,i%2==0?Endpoint.Sink:Endpoint.Source,cell,gameObject);
                Network(type).AddToNetworks(cell,ends[i],true);
            }
        }
        protected override void OnCleanUp(){
            if(Game.Instance!=null)for(int i=0;i<6;i++)
                if(ends[i]!=null)Network(types[i/2]).RemoveFromNetworks(cells[i],ends[i],true);
            base.OnCleanUp();
        }
        internal string LiquidState(){
            var flow=Game.Instance.liquidConduitFlow;
            if(!flow.HasConduit(cells[3]))return Pick("未连接液管","No pipe connected");
            if(!link.Online)return link.Label();
            if(flow.IsConduitFull(cells[3]))return Pick("出口已满，等待下游","Outlet full, waiting for downstream flow");
            if(flow.GetContents(cells[3]).mass>0)return Pick("出口有余量，可接收同种液体","Space available for the same liquid");
            return Pick("出口已连接，等待对端来液","Connected, waiting for incoming liquid");
        }
        // Use the native merge limit. Split at the source first so integer germs
        // follow the actual packet even when the destination has partial capacity.
        static bool Fluid(ConduitFlow flow,int from,int to,bool send){
            if(!flow.HasConduit(from) || !flow.HasConduit(to))return false;
            var p=flow.GetContents(from);
            var target=flow.GetContents(to);
            if(!(p.mass>0) || !flow.CanMergeContents(p,target,p.mass))return false;
            float take=flow.GetAmountAllowedForMerging(p,target,p.mass);
            if(take<=0 || p.mass-take==p.mass || target.mass+take==target.mass)return false;
            if(send){
                var packet=flow.RemoveElement(from,take);
                if(packet.mass<=0)return false;
                float moved=flow.AddElement(to,packet.element,packet.mass,packet.temperature,packet.diseaseIdx,packet.diseaseCount);
                if(moved<packet.mass){
                    int left=packet.diseaseCount-(int)(moved/packet.mass*packet.diseaseCount);
                    flow.AddElement(from,packet.element,packet.mass-moved,packet.temperature,packet.diseaseIdx,left);
                }
                return moved>0;
            }
            return true;
        }
        static bool Rail(int from,int to,bool send){
            var flow=Game.Instance.solidConduitFlow;
            if(!flow.HasConduit(from) || !flow.HasConduit(to) || flow.GetContents(to).pickupableHandle.IsValid())return false;
            var handle=flow.GetContents(from).pickupableHandle;
            if(!handle.IsValid())return false;
            var item=flow.GetPickupable(handle);
            if(!item || item.GetComponent<MinionIdentity>()!=null || item.GetComponent<CreatureBrain>()!=null)return false;
            if(send){
                var packet=flow.RemovePickupable(from);
                if(!packet)return false;
                packet.transform.SetPosition(Grid.CellToPosCCC(to,Grid.SceneLayer.SolidConduitContents));
                flow.AddPickupable(to,packet);
            }
            return true;
        }
        internal bool Pump(StarFreight other,bool send){
            if(other==null || other.ends[5]==null || ends[5]==null)return false;
            bool demand=Rail(cells[0],other.cells[1],send);
            demand|=Fluid(Game.Instance.liquidConduitFlow,cells[2],other.cells[3],send);
            demand|=Fluid(Game.Instance.gasConduitFlow,cells[4],other.cells[5],send);
            if(send && demand)link.Transit();
            return demand;
        }
    }
}
