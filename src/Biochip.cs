using UnityEngine;
using KSerialization;
using Ruleset=Pudding.Design.Biochip.Rules;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BiochipAllocation : KMonoBehaviour
    {
        [Serialize] int[] allocation;
        [Serialize] internal int Socket=-1;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            // EntitySplitter re-enables merging during prefab init. Storage uses
            // CanAbsorb directly even when loose-item absorption is disabled.
            var pickup=GetComponent<Pickupable>();
            pickup.absorbable=false;
            pickup.CanAbsorb=other=>false;
            if(Ruleset.TryRemaining(allocation,out _))return;
            allocation=new int[5];
            // A legacy module keeps its former bonus, with the rest available to assign.
            for(int i=0;i<5;i++)
                if(gameObject.PrefabID()==BionicParts.Module(i))allocation[i]=BionicRules.Bonus(i);
        }
        internal void ResetSplitPoints()=>allocation=new int[5];
        internal int Value(int i)=>allocation==null?0:allocation[i];
        internal int Free=>Ruleset.TryRemaining(allocation,out int n)?n:0;
        internal int[] Allocation=>allocation;
    }

    public sealed class TitaniumWelder : ComplexFabricator
    {
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)
        {
            if(!base.HasIngredients(recipe,storage))return false;
            if(recipe.results[0].material!=BionicParts.Chip)return true;
            // Only manually delivered pickupables in the ingredient storage count.
            // No conduit consumer, room sampler or GasSource tag dependency.
            float kg=0;
            foreach(var obj in storage.items){
                if(obj==null || obj.GetComponent<Pickupable>()==null)continue;
                var pe=obj.GetComponent<PrimaryElement>();
                if(pe!=null && pe.ElementID==TitaniumTerrain.Gas)kg+=pe.Mass;
            }
            return kg>=1f;
        }
    }
}
