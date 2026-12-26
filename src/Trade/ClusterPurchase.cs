using System;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed partial class TradeAccount
    {
        // Ownership comes only from a successful purchase. It is not inferred from
        // a loose item or pedestal, and the daily barter reset never clears it.
        [Serialize] bool clusterBought;
        bool deliveringCluster;
        internal bool ClusterBought=>clusterBought;
        internal bool CanBuyCluster=>!clusterBought && !deliveringCluster && points>=BottledCluster.Cost;
        internal bool DeliverCluster(Func<bool> deliver)
        {
            if(!CanBuyCluster || deliver==null)return false;
            deliveringCluster=true;
            try{
                if(!deliver())return false;
                points-=BottledCluster.Cost;
                clusterBought=true;
                return true;
            }finally{deliveringCluster=false;}
        }
    }

    public sealed partial class TradeStation
    {
        internal bool RequestCluster(int confirmedBalance)
        {
            var ledger=Account;
            if(kind!=0 || ledger==null || !ledger.CanBuyCluster || ledger.Points!=confirmedBalance ||
                Assets.TryGetPrefab(BottledCluster.Id)==null)return false;
            kind=Buy;key=BottledCluster.Key;lots=1;repeat=false;
            revisedTerms=balancedOrePrices=true;
            elapsed=0;quoted=ledger.Day;
            ConfigureDelivery();
            return true;
        }
        bool SpawnCluster()
        {
            GameObject output=null;
            bool received=false;
            try{
                var prefab=Assets.TryGetPrefab(BottledCluster.Id);
                int cell=Grid.PosToCell(this);
                if(!prefab || !Grid.IsValidCell(cell) || !prefab.GetComponent<ClusterExhibit>() ||
                    !prefab.GetComponent<PrimaryElement>() || !prefab.GetComponent<Pickupable>())return false;
                var position=Grid.CellToPosCCC(cell,Grid.SceneLayer.Ore)+new Vector3(.7f,0f,0f);
                output=Util.KInstantiate(prefab,position);
                if(!output)return false;
                output.GetComponent<PrimaryElement>().Units=1f;
                output.SetActive(true);
                received=output!=null && output.activeSelf && output.GetComponent<Pickupable>()!=null;
                return received;
            }catch(Exception e){
                Debug.LogWarning("[PuddingSlimes] Cluster delivery failed: "+e.Message);
                return false;
            }finally{
                if(!received && output!=null)Util.KDestroyGameObject(output);
            }
        }
    }
}
