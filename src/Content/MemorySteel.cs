using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class MemorySteel
    {
        internal const string Id="PuddingMemorySteel";
        internal static string Title=>SlimeText.Pick("记忆钢","Memory Steel");
        internal const string Key="STRINGS.ELEMENTS.PUDDINGMEMORYSTEEL.";
        internal static string Description=>SlimeText.Pick("以钢和精炼合金凝胶制成的银蓝色合金。建筑过热温度 +225 ℃，装饰度 +10%。用作主材的建筑连续 10 秒未受损后，每秒恢复最大耐久度的 1%。完全损坏后无法自行修复。","A silver-blue alloy. Raises overheat temperature by 225 °C and decor by 10%. Buildings made primarily of Memory Steel recover 1% of maximum durability per second after 10 seconds without damage. Broken buildings cannot self-repair.");
        internal const float Decor=.10f, Overheat=225f;
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static ElementEntry Entry() => new ElementEntry {
            elementId=Id, localizationID=Key+"NAME", description=Key+"DESC", dlcId="",
            state=Element.State.Solid, materialCategory="ManufacturedMaterial",
            // MetalRefineryConfig would otherwise register a second, automatic
            // 100 kg memory steel -> steel order through MoltenSteel's cooling product.
            tags=new[]{"Metal","RefinedMetal","BuildableAny","Noncrushable","HideFromCodex",Construction.HighStrengthAlloy},
            specificHeatCapacity=.52f, thermalConductivity=40f,
            solidSurfaceAreaMultiplier=1f, liquidSurfaceAreaMultiplier=1f, gasSurfaceAreaMultiplier=1f,
            highTemp=2073.15f, highTempTransitionTarget="MoltenSteel",
            defaultTemperature=300f, defaultMass=400f, maxMass=10000f,
            strength=2f, hardness=50, molarMass=54.97f, lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.74f, buildMenuSort=10
        };
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.Load))]
    internal static class MemorySteelSubstance
    {
        static void Prefix(Dictionary<string,SubstanceTable> substanceTablesByDlc)
        {
            Strings.Add(MemorySteel.Key+"NAME",MemorySteel.Title);
            Strings.Add(MemorySteel.Key+"DESC",MemorySteel.Description);
            var tags=(Dictionary<SimHashes,Tag>)AccessTools.Field(typeof(GameTagExtensions),"simHashToTag").GetValue(null);
            tags[MemorySteel.HashId]=TagManager.Create(MemorySteel.Id,MemorySteel.Title);
            var table=substanceTablesByDlc[""];
            if(table.GetSubstance(MemorySteel.HashId)!=null) return;
            var steel=table.GetSubstance(SimHashes.Steel);
            var tint=new Color32(177,208,232,255);
            table.GetList().Add(ModUtil.CreateSubstance(MemorySteel.Id,Element.State.Solid,
                steel.anim,steel.material,tint,tint,tint));
        }
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.CollectElementsFromYAML))]
    internal static class MemorySteelEntry
    {
        static void Postfix(ref List<ElementEntry> __result)
        {
            if(!__result.Exists(e=>e.elementId==MemorySteel.Id)) __result.Add(MemorySteel.Entry());
        }
    }

    public sealed class MemorySteelOre : IOreConfig
    {
        public SimHashes ElementID=>MemorySteel.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(MemorySteel.Id,MemorySteel.Title,MemorySteel.Description,
                Goods.MaterialArt(MemorySteel.Id),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }

    [HarmonyPatch(typeof(LegacyModMain),"ConfigElements")]
    internal static class MemorySteelBonuses
    {
        static void Postfix()
        {
            var element=ElementLoader.FindElementByHash(MemorySteel.HashId);
            if(element==null) return;
            element.attributeModifiers.Add(new AttributeModifier("Decor",MemorySteel.Decor,element.name,is_multiplier:true));
            element.attributeModifiers.Add(new AttributeModifier(Db.Get().BuildingAttributes.OverheatTemperature.Id,MemorySteel.Overheat,element.name));
        }
    }

    // BuildingDef.Create sets the primary element before activation. Only the
    // finished building needs the repair timer. Preserve it when loading a save.
    [HarmonyPatch(typeof(BuildingHP),"OnSpawn")]
    internal static class MemorySteelRepair
    {
        static void Postfix(BuildingHP __instance)
        {
            var primary=__instance.GetComponent<PrimaryElement>();
            if(primary!=null && primary.ElementID==MemorySteel.HashId &&
                __instance.GetComponent<BuildingComplete>()!=null)
                __instance.gameObject.AddOrGet<AlloyRepair>();
        }
    }
}
