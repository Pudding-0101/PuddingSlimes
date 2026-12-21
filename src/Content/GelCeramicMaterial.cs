using ElementData;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class GelCeramicMaterial
    {
        internal const string Id=Goods.GelCeramic;
        internal const string Key="STRINGS.ELEMENTS.PUDDINGGELCERAMIC.";
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static string Title=>SlimeText.Pick("凝釉瓷","Gel-Glazed Ceramic");
        internal static string Description=>SlimeText.Pick("将陶瓷与史莱姆凝胶二次烧制而成。可用作矿物原料，也可用作固态氧化剂舱的隔热层。","Ceramic fired a second time with Slime Gel. A raw mineral for construction that also insulates Solid Oxidizer Tanks.");

        // Match Ceramic in solid.yaml, but retain a distinct prefab and recipe identity.
        internal static ElementEntry Entry()=>new ElementEntry {
            elementId=Id,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="BuildableRaw",
            tags=new[]{"Plumbable","Crushable","BuildableAny","Insulator",RocketSpecs.CeramicMaterial,"HideFromCodex"},
            specificHeatCapacity=.84f,thermalConductivity=.62f,
            solidSurfaceAreaMultiplier=1f,liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,
            highTemp=2123f,highTempTransitionTarget="Magma",
            defaultTemperature=300f,defaultMass=1000f,maxMass=2000f,
            strength=1f,hardness=50,molarMass=25f,lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.65f,buildMenuSort=5
        };
    }

    public sealed class GelCeramicOre : IOreConfig
    {
        public SimHashes ElementID=>GelCeramicMaterial.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(Goods.GelCeramic,GelCeramicMaterial.Title,GelCeramicMaterial.Description,
                Goods.MaterialArt(Goods.GelCeramic),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }
}
