using System.Collections.Generic;
using ElementData;
using UnityEngine;

namespace Pudding.Slimes
{
    // Keep the ID used by the existing Pulse Reactor recipe and loose stock.
    // Only this material satisfies the core slot, irrespective of other metal tags.
    internal static class NitrideMaterial
    {
        internal const string Id=Chemistry.PulseOrder.Nitride,Conductor="PuddingNitrideConductor";
        internal const string Key="STRINGS.ELEMENTS.PUDDINGTITANIUMNITRIDE.";
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);
        internal static string Title=>SlimeText.Pick("氮化钛","Titanium Nitride");
        internal static string Description=>SlimeText.Pick("在脉冲反应釜中用钛和瓶装氮气合成。用作超导电线、电线桥和变压器的主材。",
            "Produced from Titanium and bottled Nitrogen in a Pulse Reactor. Used in superconducting wires, bridges and transformers.");
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> map)
        {
            Strings.Add(Key+"NAME",Title);
            Strings.Add(Key+"DESC",Description);
            map[HashId]=TagManager.Create(Id,Title);
            if(table.GetSubstance(HashId)!=null)return;
            var ceramic=table.GetSubstance(SimHashes.Ceramic);
            var tint=new Color32(223,184,93,255);
            table.GetList().Add(ModUtil.CreateSubstance(Id,Element.State.Solid,ceramic.anim,ceramic.material,tint,tint,tint));
        }
        internal static ElementEntry Entry()=>new ElementEntry{
            elementId=Id,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="ManufacturedMaterial",
            tags=new[]{Conductor,"Noncrushable"},
            specificHeatCapacity=.52f,thermalConductivity=18f,
            solidSurfaceAreaMultiplier=1f,liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,
            highTemp=3203.15f,highTempTransitionTarget="PuddingMoltenTitanium",
            highTempTransitionOreId=VentMatter.Gas,highTempTransitionOreMassConversion=.23f,
            defaultTemperature=300f,defaultMass=100f,maxMass=5400f,
            strength=1f,hardness=100,molarMass=61.87f,lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.5f,buildMenuSort=7
        };
    }

    public sealed class NitrideOre:IOreConfig
    {
        public SimHashes ElementID=>NitrideMaterial.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(NitrideMaterial.Id,NitrideMaterial.Title,NitrideMaterial.Description,
                Goods.MaterialArt(NitrideMaterial.Id),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            // Earlier saves used a loose prefab backed by Creature. Preserve units and temperature.
            item.GetComponent<KPrefabID>().prefabSpawnFn+=obj=>{
                var pe=obj.GetComponent<PrimaryElement>();
                if(pe.ElementID==SimHashes.Creature)pe.SetElement(NitrideMaterial.HashId);
            };
            return item;
        }
    }
}
