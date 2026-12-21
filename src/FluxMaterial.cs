using ElementData;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class FluxMaterial
    {
        internal const string Id=Goods.MetalAdhesive;
        internal static string Title=>SlimeText.Pick("复合熔剂","Composite Flux");
        internal static string Description=>SlimeText.Pick("在金属精炼器中将合金凝胶和石灰混合制成。每批记忆钢或钨钢合金需要 10 kg，每批皇家合金需要 300 kg。","Combine Alloy Gel and Lime at a Metal Refinery. Each batch of Memory Steel or Tungsten Steel needs 10 kg and Royal Alloy needs 300 kg.");
        internal const string Key="STRINGS.ELEMENTS.PUDDINGMETALADHESIVE.";
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);

        // Lime-based thermal profile. Keep the manufactured ingredient out of ore and steel recipes.
        internal static ElementEntry Entry() => new ElementEntry {
            elementId=Id,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="ManufacturedMaterial",tags=new[]{"HideFromCodex"},
            specificHeatCapacity=.834f,thermalConductivity=2f,
            solidSurfaceAreaMultiplier=1f,liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,
            highTemp=1330f,highTempTransitionTarget="Magma",
            defaultTemperature=290f,defaultMass=1000f,maxMass=1840f,
            strength=.2f,hardness=50,molarMass=200f,lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.75f,buildMenuSort=4
        };
    }

    public sealed class FluxOre : IOreConfig
    {
        public SimHashes ElementID=>FluxMaterial.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(FluxMaterial.Id,FluxMaterial.Title,FluxMaterial.Description,
                Goods.MaterialArt(FluxMaterial.Id),1f,ElementID);
            return item;
        }
    }
}
