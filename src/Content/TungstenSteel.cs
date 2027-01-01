using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class TungstenSteel
    {
        internal const string Id="PuddingTungstenSteel";
        internal static string Title=>SlimeText.Pick("钨钢合金","Tungsten Steel");
        internal const string Key="STRINGS.ELEMENTS.PUDDINGTUNGSTENSTEEL.";
        internal static string Description=>SlimeText.Pick("用钢、钨、复合熔剂和精炼合金凝胶炼成的银蓝色合金。用作建筑主材时，过热温度提高 125 ℃。","A silver-blue alloy made from Steel, Tungsten, Composite Flux and Refined Alloy Gel. Raises building overheat temperature by 125 °C when used as the primary material.");
        internal static string Recipe=>SlimeText.Pick("在金属精炼器中用 40 kg 钢、40 kg 钨、10 kg 复合熔剂和 20 kg 精炼合金凝胶炼制 100 kg 钨钢合金。每批用时 40 秒，加工损耗 10 kg。","Refine 40 kg of Steel, 40 kg of Tungsten, 10 kg of Composite Flux and 20 kg of Refined Alloy Gel into 100 kg of Tungsten Steel at a Metal Refinery. Each batch takes 40 seconds and consumes 10 kg in processing losses.");
        internal const float Overheat=125f;
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static ElementEntry Entry() => new ElementEntry {
            elementId=Id, localizationID=Key+"NAME", description=Key+"DESC", dlcId="",
            state=Element.State.Solid, materialCategory="ManufacturedMaterial",
            // MetalRefineryConfig would otherwise register a second, automatic
            // 100 kg tungsten steel -> steel order through MoltenSteel's cooling product.
            tags=new[]{"Metal","RefinedMetal","BuildableAny","Noncrushable","HideFromCodex",Construction.HighStrengthAlloy},
            specificHeatCapacity=.312f, thermalConductivity=57f,
            solidSurfaceAreaMultiplier=1f, liquidSurfaceAreaMultiplier=1f, gasSurfaceAreaMultiplier=1f,
            highTemp=3197.5f, highTempTransitionTarget="MoltenSteel",
            defaultTemperature=300f, defaultMass=300f, maxMass=5500f,
            strength=1.45f, hardness=125, molarMass=119.405f, lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.545f, buildMenuSort=7
        };
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.Load))]
    internal static class TungstenSteelSubstance
    {
        static void Prefix(Dictionary<string,SubstanceTable> substanceTablesByDlc)
        {
            Strings.Add(TungstenSteel.Key+"NAME",TungstenSteel.Title);
            Strings.Add(TungstenSteel.Key+"DESC",TungstenSteel.Description);
            var tags=(Dictionary<SimHashes,Tag>)AccessTools.Field(typeof(GameTagExtensions),"simHashToTag").GetValue(null);
            tags[TungstenSteel.HashId]=TagManager.Create(TungstenSteel.Id,TungstenSteel.Title);
            var table=substanceTablesByDlc[""];
            if(table.GetSubstance(TungstenSteel.HashId)!=null) return;
            var steel=table.GetSubstance(SimHashes.Steel);
            var tint=new Color32(147,168,192,255);
            table.GetList().Add(ModUtil.CreateSubstance(TungstenSteel.Id,Element.State.Solid,
                steel.anim,steel.material,tint,tint,tint));
        }
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.CollectElementsFromYAML))]
    internal static class TungstenSteelEntry
    {
        static void Postfix(ref List<ElementEntry> __result)
        {
            if(!__result.Exists(e=>e.elementId==TungstenSteel.Id)) __result.Add(TungstenSteel.Entry());
        }
    }

    public sealed class TungstenSteelOre : IOreConfig
    {
        public SimHashes ElementID=>TungstenSteel.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(TungstenSteel.Id,TungstenSteel.Title,TungstenSteel.Description,
                Goods.MaterialArt(TungstenSteel.Id),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }

    [HarmonyPatch(typeof(LegacyModMain),"ConfigElements")]
    internal static class TungstenSteelBonuses
    {
        static void Postfix()
        {
            var element=ElementLoader.FindElementByHash(TungstenSteel.HashId);
            if(element==null) return;
            element.attributeModifiers.Add(new AttributeModifier(Db.Get().BuildingAttributes.OverheatTemperature.Id,TungstenSteel.Overheat,element.name));
        }
    }

}
