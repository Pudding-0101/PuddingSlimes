using System;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class RoyalMaterial
    {
        internal const string Id="PuddingRoyalAlloy";
        internal static string Title=>SlimeText.Pick("皇家合金","Royal Alloy");
        internal static string Description=>SlimeText.Pick("皇家建筑和航天舱块的主材。硬度 240，导热率 250，比热容 0.8，熔点 4,000 ℃。","Used in royal buildings and rocket modules. Hardness 240, conductivity 250, specific heat capacity 0.8, melting point 4,000 °C.");
        internal const string Key="STRINGS.ELEMENTS.PUDDINGROYALALLOY.";
        internal static readonly SimHashes HashId=(SimHashes)Hash.SDBMLower(Id);

        // Native construction takes selected_elements[0]. Every alloy recipe
        // puts the main component first. Do not reorder the delivery/refund array.
        internal static bool UsesAlloy(string id)
        {
            if(id==StarGateConfig.ID || id==StarFreightConfig.ID)return true;
            if(id=="PuddingAdvancedDish" || id=="PuddingNursery") return true;
            if(id==RocketSpecs.CeramicOxygen.Id)return true;
            foreach(var part in RocketSpecs.Parts) if(part.Id==id) return true;
            return false;
        }
        internal static ElementEntry Entry() => new ElementEntry {
            elementId=Id, localizationID=Key+"NAME", description=Key+"DESC", dlcId="",
            state=Element.State.Solid, materialCategory="ManufacturedMaterial",
            // A Metal that melts to MoltenSteel would otherwise get a refinery recipe back to Steel.
            tags=new[]{RocketSpecs.Alloy,"Metal","RefinedMetal","Noncrushable","HideFromCodex",Construction.HighStrengthAlloy},
            specificHeatCapacity=.8f, thermalConductivity=250f,
            solidSurfaceAreaMultiplier=1f, liquidSurfaceAreaMultiplier=1f, gasSurfaceAreaMultiplier=1f,
            highTemp=4273.15f, highTempTransitionTarget="MoltenSteel",
            defaultTemperature=300f, defaultMass=400f, maxMass=10000f,
            strength=2f, hardness=240, molarMass=54.97f, lightAbsorptionFactor=1f,
            radiationAbsorptionFactor=.74f, buildMenuSort=10
        };
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.Load))]
    internal static class AlloySubstance
    {
        static void Prefix(Dictionary<string,SubstanceTable> substanceTablesByDlc)
        {
            Strings.Add(RoyalMaterial.Key+"NAME",RoyalMaterial.Title);
            Strings.Add(RoyalMaterial.Key+"DESC",RoyalMaterial.Description);
            // Unknown enum values stringify to decimal IDs. Seed the native
            // lookup so CreateTag, stacking and material orders use the prefab.
            var map=(Dictionary<SimHashes,Tag>)AccessTools.Field(typeof(GameTagExtensions),"simHashToTag").GetValue(null);
            map[RoyalMaterial.HashId]=TagManager.Create(RoyalMaterial.Id,RoyalMaterial.Title);
            var table=substanceTablesByDlc[""];
            Strings.Add(GelCeramicMaterial.Key+"NAME",GelCeramicMaterial.Title);
            Strings.Add(GelCeramicMaterial.Key+"DESC",GelCeramicMaterial.Description);
            map[GelCeramicMaterial.HashId]=TagManager.Create(Goods.GelCeramic,GelCeramicMaterial.Title);
            if(table.GetSubstance(GelCeramicMaterial.HashId)==null){
                var ceramic=table.GetSubstance(SimHashes.Ceramic);
                var glaze=new Color32(144,200,195,255);
                table.GetList().Add(ModUtil.CreateSubstance(Goods.GelCeramic,Element.State.Solid,
                    ceramic.anim,ceramic.material,glaze,glaze,glaze));
            }
            NitrideMaterial.Register(table,map);
            SlimeGelMaterial.Register(table,map);
            Gelstone.Register(table,map);
            FoamMatter.Register(table,map);
            Chemistry.ValeMatter.Register(table,map);
            VentMatter.Register(table,map);
            FieldMinerals.Register(table,map);
            DewMaterials.Register(table,map);
            Strings.Add(FluxMaterial.Key+"NAME",FluxMaterial.Title);
            Strings.Add(FluxMaterial.Key+"DESC",FluxMaterial.Description);
            map[FluxMaterial.HashId]=TagManager.Create(FluxMaterial.Id,FluxMaterial.Title);
            if(table.GetSubstance(FluxMaterial.HashId)==null)
            {
                var lime=table.GetSubstance(SimHashes.Lime);
                var tint=new Color32(225,218,239,255);
                table.GetList().Add(ModUtil.CreateSubstance(FluxMaterial.Id,Element.State.Solid,
                    lime.anim,lime.material,tint,tint,tint));
            }
            if(table.GetSubstance(RoyalMaterial.HashId)!=null) return;
            var metal=table.GetSubstance(SimHashes.Steel);
            var color=new Color32(206,178,232,255);
            table.GetList().Add(ModUtil.CreateSubstance(RoyalMaterial.Id,Element.State.Solid,
                metal.anim,metal.material,color,color,color));
        }
    }

    [HarmonyPatch(typeof(ElementLoader),nameof(ElementLoader.CollectElementsFromYAML))]
    internal static class AlloyEntry
    {
        static void Postfix(ref List<ElementEntry> __result)
        {
            Construction.TagNativeAlloys(__result);
            if(!__result.Exists(e=>e.elementId==NitrideMaterial.Id)) __result.Add(NitrideMaterial.Entry());
            if(!__result.Exists(e=>e.elementId==FoamMatter.Foam)) __result.Add(FoamMatter.Entry());
            if(!__result.Exists(e=>e.elementId==Dewdrop.Rock)) __result.Add(Gelstone.Entry());
            if(!__result.Exists(e=>e.elementId==Goods.GelCeramic)) __result.Add(GelCeramicMaterial.Entry());
            if(!__result.Exists(e=>e.elementId==Goods.Gel)) __result.Add(SlimeGelMaterial.Entry());
            Chemistry.ValeMatter.Entries(__result);
            VentMatter.Entries(__result);
            FieldMinerals.Entries(__result);
            DewMaterials.Entries(__result);
            if(!__result.Exists(e=>e.elementId==RoyalMaterial.Id)) __result.Add(RoyalMaterial.Entry());
            if(!__result.Exists(e=>e.elementId==FluxMaterial.Id)) __result.Add(FluxMaterial.Entry());
        }
    }

    // An IOreConfig prevents GeneratedOre from also creating a generic chunk
    // with this ID. Keep the original prefab ID, sprite and recipe tags.
    public sealed class RoyalAlloyOre : IOreConfig
    {
        public SimHashes ElementID=>RoyalMaterial.HashId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(RoyalMaterial.Id,RoyalMaterial.Title,RoyalMaterial.Description,
                Goods.MaterialArt(RoyalMaterial.Id),1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }

    [HarmonyPatch(typeof(LegacyModMain),"ConfigElements")]
    internal static class AlloyBonuses
    {
        static void Postfix()
        {
            var glaze=ElementLoader.FindElementByHash(GelCeramicMaterial.HashId);
            if(glaze!=null){
                glaze.attributeModifiers.Add(new AttributeModifier("Decor",.2f,glaze.name,is_multiplier:true));
                glaze.attributeModifiers.Add(new AttributeModifier(Db.Get().BuildingAttributes.OverheatTemperature.Id,250f,glaze.name));
            }
            var e=ElementLoader.FindElementByHash(RoyalMaterial.HashId);
            if(e==null) return;
            e.attributeModifiers.Add(new AttributeModifier("Decor",1f,e.name,is_multiplier:true));
            e.attributeModifiers.Add(new AttributeModifier(Db.Get().BuildingAttributes.OverheatTemperature.Id,1000f,e.name));
        }
    }

    [HarmonyPatch(typeof(PrimaryElement),"OnDeserialized")]
    internal static class RestoreAlloy
    {
        static readonly System.Reflection.FieldInfo Cached=AccessTools.Field(typeof(PrimaryElement),"_Element");
        static void Prefix(PrimaryElement __instance)
        {
            var old=__instance.ElementID;
            if(old!=SimHashes.Steel && old!=SimHashes.Creature && old!=SimHashes.Ceramic) return;
            var g=__instance.gameObject;
            var replacement=RoyalMaterial.HashId;
            if(old==SimHashes.Ceramic){
                // Old loose glaze used the vanilla ceramic backing element.
                if(g.PrefabID()!=Goods.GelCeramic) return;
                replacement=GelCeramicMaterial.HashId;
            }
            else if(old==SimHashes.Steel && g.PrefabID()==FluxMaterial.Id) replacement=FluxMaterial.HashId;
            else if(old==SimHashes.Creature)
            {
                if(SlimeGelMaterial.IsLegacy(old,g.PrefabID())) replacement=SlimeGelMaterial.HashId;
                // Legacy loose pulps used Creature as a backing material. Keep the original
                // prefab IDs and restore only their material, retaining quantity and heat.
                else if(g.PrefabID()==Chemistry.BrewingGoods.Berry) replacement=Chemistry.WetIds.HashOf(Chemistry.BrewingGoods.Berry);
                else if(g.PrefabID()==Chemistry.BrewingGoods.Lemon) replacement=Chemistry.WetIds.HashOf(Chemistry.BrewingGoods.Lemon);
                else if(g.PrefabID()!=RoyalMaterial.Id) return;
            }
            else
            {
                var def=g.GetComponent<Building>()?.Def;
                if(def==null || !RoyalMaterial.UsesAlloy(def.PrefabID)) return;
            }
            var material=ElementLoader.FindElementByHash(replacement);
            if(material==null) return;
            __instance.ElementID=material.id;
            Cached.SetValue(__instance,material);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class AlloyRepair : KMonoBehaviour, ISim1000ms
    {
        [Serialize] private float wait=10f;
        [Serialize] private float fraction;
        private BuildingHP hp;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            hp=GetComponent<BuildingHP>();
            Subscribe((int)GameHashes.BuildingReceivedDamage,_=>{wait=10f;fraction=0f;});
        }
        public void Sim1000ms(float dt)
        {
            if(hp==null || hp.IsBroken || !hp.NeedsRepairs) {wait=10f;fraction=0f;return;}
            float active=Math.Max(0f,dt-wait);
            wait=Math.Max(0f,wait-dt);
            fraction+=hp.MaxHitPoints*active/100f;
            int whole=(int)(fraction+.00001f);
            if(whole<1) return;
            fraction=Math.Max(0f,fraction-whole);
            hp.Repair(whole);
        }
    }
}
