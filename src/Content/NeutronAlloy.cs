using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class NeutronAlloy
    {
        internal const string Id="PuddingNeutronAlloy";
        internal static string Title=>SlimeText.Pick("中子合金","Neutron Alloy");
        internal const string Key="STRINGS.ELEMENTS.PUDDINGNEUTRONALLOY.";
        internal static string Description=>SlimeText.Fmt(
            "由钨钢合金、深渊晶石和钻石制成的耐高温合金。用作建筑主材时，过热温度提高 {0} ℃。导热率仅为 {1}，不适合快速散热。",
            "A heat-resistant alloy of Tungsten Steel, Abyssalite and Diamond. Raises the building's overheat temperature by {0} °C as its primary material. Its low thermal conductivity of {1} makes it poor at dissipating heat.",
            Overheat,Conductivity);
        internal const float Overheat=1500f, Conductivity=2f;
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static ElementEntry Entry() => new ElementEntry {
            elementId=Id, localizationID=Key+"NAME", description=Key+"DESC", dlcId="",
            state=Element.State.Solid, materialCategory="ManufacturedMaterial",
            // MetalRefineryConfig would otherwise register a second, automatic
            // 100 kg neutron alloy -> steel order through MoltenSteel's cooling product.
            tags=new[]{"Metal","RefinedMetal","BuildableAny","Noncrushable","HideFromCodex",Construction.HighStrengthAlloy},
            specificHeatCapacity=.45f, thermalConductivity=Conductivity,
            solidSurfaceAreaMultiplier=1f, liquidSurfaceAreaMultiplier=1f, gasSurfaceAreaMultiplier=1f,
            highTemp=3573.15f, highTempTransitionTarget="MoltenSteel",
            defaultTemperature=300f, defaultMass=300f, maxMass=5500f,
            strength=1.45f, hardness=220, molarMass=119.405f, lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.545f, buildMenuSort=7
        };
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.Load))]
    internal static class NeutronAlloySubstance
    {
        static void Prefix(Dictionary<string,SubstanceTable> substanceTablesByDlc)
        {
            Strings.Add(NeutronAlloy.Key+"NAME",NeutronAlloy.Title);
            Strings.Add(NeutronAlloy.Key+"DESC",NeutronAlloy.Description);
            var tags=(Dictionary<SimHashes,Tag>)AccessTools.Field(typeof(GameTagExtensions),"simHashToTag").GetValue(null);
            tags[NeutronAlloy.HashId]=TagManager.Create(NeutronAlloy.Id,NeutronAlloy.Title);
            var table=substanceTablesByDlc[""];
            if(table.GetSubstance(NeutronAlloy.HashId)!=null) return;
            var steel=table.GetSubstance(SimHashes.Steel);
            var tint=new Color32(69,63,100,255);
            table.GetList().Add(ModUtil.CreateSubstance(NeutronAlloy.Id,Element.State.Solid,
                steel.anim,steel.material,tint,tint,tint));
        }
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.CollectElementsFromYAML))]
    internal static class NeutronAlloyEntry
    {
        static void Postfix(ref List<ElementEntry> __result)
        {
            if(!__result.Exists(e=>e.elementId==NeutronAlloy.Id)) __result.Add(NeutronAlloy.Entry());
        }
    }

    public sealed class NeutronAlloyOre : IOreConfig
    {
        public SimHashes ElementID=>NeutronAlloy.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(NeutronAlloy.Id,NeutronAlloy.Title,NeutronAlloy.Description,
                Goods.MaterialArt(NeutronAlloy.Id),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }

    [HarmonyPatch(typeof(LegacyModMain),"ConfigElements")]
    internal static class NeutronAlloyBonuses
    {
        static void Postfix()
        {
            var element=ElementLoader.FindElementByHash(NeutronAlloy.HashId);
            if(element==null) return;
            element.attributeModifiers.Add(new AttributeModifier(Db.Get().BuildingAttributes.OverheatTemperature.Id,NeutronAlloy.Overheat,element.name));
        }
    }

}
