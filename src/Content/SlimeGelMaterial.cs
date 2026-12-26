using System.Collections.Generic;
using ElementData;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class SlimeGelMaterial
    {
        internal const string Id=Goods.Gel;
        internal const float RecoveryK=343.15f;
        internal const SimHashes RecoveryProduct=SimHashes.Mucus;
        internal const string Key="STRINGS.ELEMENTS.PUDDINGSLIMEGEL.";
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static string Title=>SlimeText.Pick("史莱姆凝胶","Slime Gel");
        internal static string Description=>SlimeText.Pick(
            "史莱姆产出的有机固体，可加工成甜点。散放在地面加热至 70 °C，可回收等质量的粘蛋白。",
            "An organic solid produced by Slimes. Use it in desserts or heat loose Gel on the ground to 70 °C to recover an equal mass of Mucin.");

        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            Strings.Add(Key+"NAME",Title);
            Strings.Add(Key+"DESC",Description);
            tags[HashId]=TagManager.Create(Id,Title);
            if(table.GetSubstance(HashId)!=null)return;
            // Only a rendering template. Goods.Loose binds the dedicated bank on our own substance.
            var source=table.GetSubstance(SimHashes.SolidMucus);
            var tint=new Color32(104,206,225,255);
            table.GetList().Add(ModUtil.CreateSubstance(Id,Element.State.Solid,
                source.anim,source.material,tint,tint,tint));
        }

        // Use the approved gel heat capacity. RecoverGel alone handles loose items;
        // a second generic melting rule would also affect stored ingredients.
        internal static ElementEntry Entry()=>new ElementEntry {
            elementId=Id,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="Organics",
            tags=new[]{"IndustrialIngredient","HideFromCodex"},
            specificHeatCapacity=3.25f,thermalConductivity=.6f,
            solidSurfaceAreaMultiplier=1f,liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,
            defaultTemperature=310f,defaultMass=40f,maxMass=200f,
            strength=1f,hardness=10,molarMass=25f,lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.25f,buildMenuSort=1
        };

        internal static bool IsLegacy(SimHashes old,Tag prefab)=>
            old==SimHashes.Creature && prefab==Id;
    }

    public sealed class SlimeGelOre : IOreConfig
    {
        public SimHashes ElementID=>SlimeGelMaterial.HashId;
        public GameObject CreatePrefab()
        {
            var gel=Goods.Loose(Goods.Gel,SlimeGelMaterial.Title,SlimeGelMaterial.Description,
                Goods.MaterialArt(Goods.Gel),1f,ElementID);
            gel.GetComponent<PrimaryElement>().UpdateTags();
            gel.AddOrGet<RecoverGel>();
            return gel;
        }
    }
}
