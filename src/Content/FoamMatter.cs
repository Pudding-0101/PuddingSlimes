using System.Collections.Generic;
using ElementData;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class FoamMatter
    {
        internal const string Foam="PuddingFoamGel";
        internal const string Art="pudding_item_foamgel_kanim";
        const string Key="STRINGS.ELEMENTS.PUDDINGFOAMGEL.";
        internal static readonly SimHashes FoamId=(SimHashes)Hash.SDBMLower(Foam);
        internal static string Title=>Pick("泡沫凝胶","Foam Gel");
        internal static string Description=>Pick("泡泡史莱姆吃下塑料后吐出的多孔凝胶。160 °C 时熔化为石脑油。",
            "Porous gel produced by Bubble Slimes fed Plastic. Melts into Naphtha at 160 °C.");

        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            Strings.Add(Key+"NAME",Title);
            Strings.Add(Key+"DESC",Description);
            tags[FoamId]=TagManager.Create(Foam,Title);
            if(table.GetSubstance(FoamId)!=null)return;
            var source=table.GetSubstance(SimHashes.Polypropylene);
            var tint=new Color32(109,224,203,255);
            table.GetList().Add(ModUtil.CreateSubstance(Foam,Element.State.Solid,source.anim,source.material,tint,tint,tint));
        }

        internal static ElementEntry Entry()=>new ElementEntry{
            elementId=Foam,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="ManufacturedMaterial",tags=System.Array.Empty<string>(),
            specificHeatCapacity=1.8f,thermalConductivity=.035f,
            solidSurfaceAreaMultiplier=1,liquidSurfaceAreaMultiplier=1,gasSurfaceAreaMultiplier=1,
            defaultTemperature=293.15f,defaultMass=20,maxMass=1000,
            strength=.5f,hardness=2,molarMass=50,lightAbsorptionFactor=.8f,radiationAbsorptionFactor=.1f,
            highTemp=433.15f,highTempTransitionTarget=nameof(SimHashes.Naphtha)
        };
    }

    public sealed class FoamGelOre : IOreConfig
    {
        public SimHashes ElementID=>FoamMatter.FoamId;
        public GameObject CreatePrefab()
        {
            var item=Goods.Loose(FoamMatter.Foam,FoamMatter.Title,FoamMatter.Description,FoamMatter.Art,1f,ElementID);
            item.GetComponent<PrimaryElement>().UpdateTags();
            return item;
        }
    }
}
