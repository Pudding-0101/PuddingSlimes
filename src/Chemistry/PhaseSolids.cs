using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // The simulator needs an Element ID for a secondary product. These internal IDs
    // carry only the identity of the drop. The normal inventory prefabs stay intact.
    [HarmonyPatch(typeof(Substance),nameof(Substance.SpawnResource))]
    internal static class PhaseSolids
    {
        static readonly string[] Residues={"PuddingCoreDeposit1","PuddingCoreDeposit2","PuddingCoreDeposit3"};
        static readonly SimHashes[] ResidueIds=System.Array.ConvertAll(Residues,WetIds.HashOf);
        internal static string Residue(int tier)=>Residues[tier-1];
        internal static int PowderTier(SimHashes id)=>System.Array.IndexOf(ResidueIds,id)+1;
        static string Key(string id)=>"STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";

        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            void RegisterOne(string id,string title,string description,Color32 tint)
            {
                var hash=WetIds.HashOf(id);
                string key=Key(id);
                Strings.Add(key+"NAME",title);
                Strings.Add(key+"DESC",description);
                tags[hash]=TagManager.Create(id,title);
                if(table.GetSubstance(hash)!=null)return;
                var src=table.GetSubstance(SimHashes.Dirt);
                table.GetList().Add(ModUtil.CreateSubstance(id,Element.State.Solid,
                    src.anim,src.material,tint,tint,tint));
            }
            RegisterOne(SeaHeat.Precipitate,Pick("硫与工业污泥","Sulfur and Industrial Sludge"),
                Pick("含硫海水受热析出的固体。","Solids separated from heated Sulfurous Seawater."),new Color32(156,141,66,255));
            for(int tier=1;tier<=Residues.Length;tier++){
                string grade=ValeGoods.Tiers[tier-1];
                string name=Pick(grade+"级史莱姆核心粉末","Slime Core Powder "+grade);
                RegisterOne(Residue(tier),STRINGS.UI.FormatAsLink(name,CoreProcessing.Powder(tier)),
                    Pick("从同级核心溶液中回收的粉末。","Powder recovered from Core Solution of the same grade."),
                    new Color32(255,255,255,255));
            }
        }

        internal static void AddSolids(List<ElementEntry> entries)
        {
            if(!entries.Exists(e=>e.elementId=="Dirt"))return;
            void Add(string id,float kg,float kelvin)
            {
                if(entries.Exists(e=>e.elementId==id))return;
                string key=Key(id);
                entries.Add(new ElementEntry{
                    elementId=id,localizationID=key+"NAME",description=key+"DESC",dlcId="",
                    state=Element.State.Solid,materialCategory="IgnoreMaterialCategory",
                    tags=new[]{"HideFromCodex","HideFromSpawnTool"},
                    specificHeatCapacity=1f,thermalConductivity=1f,solidSurfaceAreaMultiplier=1f,
                    liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,defaultTemperature=kelvin,
                    defaultMass=kg,maxMass=1840f,strength=.2f,hardness=2,molarMass=50f,
                    lightAbsorptionFactor=1f
                });
            }
            if(entries.Exists(e=>e.elementId==Seawater.Sludge))Add(SeaHeat.Precipitate,SeaHeat.SolidsKg,SeaHeat.Kelvin);
            for(int tier=1;tier<=Residues.Length;tier++){
                string solution=CoreProcessing.Solution(tier);
                if(entries.Exists(e=>e.elementId==solution))Add(Residue(tier),CoreProcessing.PowderKg,293.15f);
            }
        }

        // Map transitions activate immediately. For loose bottles the game activates
        // the returned item and applies its disease count after this method returns.
        static bool Prefix(Substance __instance,Vector3 position,float mass,float temperature,
            byte disease_idx,int disease_count,bool prevent_merge,bool forceTemperature,bool manual_activation,
            ref GameObject __result)
        {
            if(__instance.elementID==SeaHeat.SolidId){
                __result=SeaHeat.Drop(position,mass,temperature,disease_idx,disease_count,
                    prevent_merge,forceTemperature,manual_activation);
                return false;
            }
            int tier=PowderTier(__instance.elementID);
            if(tier==0)return true;
            var prefab=Assets.TryGetPrefab(CoreProcessing.Powder(tier));
            if(prefab==null || prefab.GetComponent<PrimaryElement>()==null)return true;
            var drop=GameUtil.KInstantiate(prefab,Grid.SceneLayer.Ore);
            var pe=drop.GetComponent<PrimaryElement>();
            pe.Mass=mass;
            pe.Temperature=temperature;
            position.z=Grid.GetLayerZ(Grid.SceneLayer.Ore);
            drop.transform.SetPosition(position);
            if(!manual_activation)__instance.ActivateSubstanceGameObject(drop,disease_idx,disease_count);
            __result=drop;
            return false;
        }
    }
}
