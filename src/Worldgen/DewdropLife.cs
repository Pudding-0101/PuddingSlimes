using System;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using ProcGenGame;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(TerrainCell),"ApplyBackground")]
    internal static class DewClimate
    {
        static void Prefix(TerrainCell __instance,WorldGen worldGen,ref float temperatureMin,ref float temperatureRange)
        {
            var world=worldGen.Settings.world.filePath;
            if(!Dewdrop.IsHome(world) && world!=Dewdrop.EscapeOil)return;
            var centre=__instance.site.poly.Centroid();
            var region=worldGen.GetSubWorldType(new Vector2I((int)centre.x,(int)centre.y));
            Dewdrop.Climate(region,ref temperatureMin,ref temperatureRange);
        }
    }

    internal static class DewMaterials
    {
        static string Key(string id)=>"STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";
        internal static readonly SimHashes Crystal=(SimHashes)Hash.SDBMLower(Dewdrop.Fluorite);
        internal static readonly SimHashes Crust=(SimHashes)Hash.SDBMLower(Dewdrop.FrostRock);
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            void Rock(string id,SimHashes hash,string name,string desc,Color32 tint)
            {
                Strings.Add(Key(id)+"NAME",name);
                Strings.Add(Key(id)+"DESC",desc);
                tags[hash]=TagManager.Create(id,name);
                if(table.GetSubstance(hash)!=null)return;
                var baseRock=table.GetSubstance(SimHashes.IgneousRock);
                table.GetList().Add(ModUtil.CreateSubstance(id,Element.State.Solid,baseRock.anim,baseRock.material,tint,tint,tint));
            }
            Rock(Dewdrop.FrostRock,Crust,Pick("糖霜岩","Frosting Stone"),
                Pick("砂岩的细孔中积满了蔗糖晶粒。用碎石机可以把糖和沙子分开。",
                    "Sugar crystals fill the pores of this sandstone. A Rock Crusher can separate the Sucrose from the sand."),
                new Color32(232,164,144,255));
        }

        internal static void Entries(List<ElementEntry> all)
        {
            foreach(string id in new[]{Dewdrop.FrostRock})
            {
                if(all.Exists(e=>e.elementId==id))continue;
                bool crystal=id==Dewdrop.Fluorite;
                all.Add(new ElementEntry {
                    elementId=id,localizationID=Key(id)+"NAME",description=Key(id)+"DESC",dlcId="",
                    state=Element.State.Solid, materialCategory="BuildableRaw",
                    tags=crystal?new[]{"BuildableAny","Plumbable","Crushable"}:new[]{"BuildableAny","Plumbable"},
                    specificHeatCapacity=crystal?.83f:.90f,thermalConductivity=crystal?1.6f:.6f,
                    solidSurfaceAreaMultiplier=1f,liquidSurfaceAreaMultiplier=1f,gasSurfaceAreaMultiplier=1f,
                    highTemp=883f,highTempTransitionTarget="Magma",defaultTemperature=crystal?294f:264f,
                    defaultMass=crystal?480f:500f,maxMass=1840f,strength=1f,hardness=(byte)(crystal?25:10),
                    molarMass=crystal?78f:60f,lightAbsorptionFactor=crystal?.65f:1f,radiationAbsorptionFactor=.6f,buildMenuSort=6
                });
            }
        }

        static Texture2D fluorite,frost;
        internal static void Texture(Material material,SimHashes id)
        {
            bool crystal=id==Crystal;
            if(!crystal && id!=Crust)return;
            if(crystal && fluorite==null)fluorite=ValleyArt.Load("Fluorite.png");
            if(!crystal && frost==null)frost=ValleyArt.Load("FrostRock.png");
            material.mainTexture=crystal?fluorite:frost;
            material.SetColor("_Color",Color.white);
            material.SetColor("_ColourTint",Color.white);
            material.SetColor("_CrackedColor",crystal?new Color(.25f,.28f,.46f):new Color(.59f,.31f,.25f));
        }
    }

    public sealed class PuddingGlowcapConfig : IEntityConfig,IHasDlcRestrictions
    {
        public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public string[] GetForbiddenDlcIds()=>null;
        internal const string Seed="PuddingGlowcapSeed";
        public GameObject CreatePrefab()
        {
            string name=STRINGS.UI.FormatAsLink(Pick("荧光菇","Glowcap"),CodexCache.FormatLinkID(Dewdrop.Glowcap));
            string desc=Pick("荧光菇成熟且未萎蔫时，菌伞会发出 200 勒克斯的光，照亮周围 2 格。采收或萎蔫后熄灭。孢子可用于种植，也可与萤石粉一起在香料研磨器中制成夜光香料。",
                "A ripe Glowcap emits 200 lux within a two-tile radius until harvested or wilted. Plant the spores or combine them with Fluorite Powder in a Spice Grinder to make Nightglow Spice.");
            string seedName=STRINGS.UI.FormatAsLink(Pick("荧光菇孢子","Glowcap Spore"),CodexCache.FormatLinkID(Seed));
            string growth=Pick("每株占 1×2 格。适宜温度为 15～30 ℃，需要氧气、污染氧或二氧化碳，气压至少 150 克。人工种植时，每周期消耗 4 千克菌泥，每 7.5 周期可收获 1 份荧光菇伞。",
                "Allow 1×2 tiles per plant. Grows at 15–30 °C in Oxygen, Polluted Oxygen or Carbon Dioxide. A farmed plant consumes 4 kg of Slime per cycle and yields one Glowcap Crown every 7.5 cycles. Minimum gas pressure is 150 g.");
            string key="STRINGS.CREATURES.SPECIES.PUDDINGGLOWCAP.";
            string spores="STRINGS.CREATURES.SPECIES.SEEDS.PUDDINGGLOWCAP.";
            Strings.Add(key+"NAME",name);Strings.Add(key+"DESC",desc);Strings.Add(key+"DOMESTICATEDDESC",growth);
            Strings.Add(spores+"NAME",seedName);Strings.Add(spores+"DESC",growth);
            var anim=Assets.GetAnim("pudding_glowcap_kanim");
            var plant=EntityTemplates.CreatePlacedEntity(Dewdrop.Glowcap,name,desc,1f,anim,"idle_empty",
                Grid.SceneLayer.BuildingFront,1,2,TUNING.DECOR.BONUS.TIER1);
            EntityTemplates.ExtendEntityToBasicPlant(plant,new Crop.CropVal(Goods.Cap,4500f),228.15f,288.15f,303.15f,398.15f,
                new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},pressure_sensitive:true,
                pressure_warning_low:.15f,max_radiation:4600f,baseTraitId:Dewdrop.Glowcap+"Original",baseTraitName:name);
            EntityTemplates.ExtendPlantToFertilizable(plant,new[]{new PlantElementAbsorber.ConsumeInfo{
                tag=GameTags.SlimeMold,massConsumptionRate=4f/600f}});
            plant.AddOrGet<StandardCropPlant>();
            var lamp=plant.AddOrGet<Light2D>();
            lamp.Range=2f;
            lamp.shape=LightShape.Circle;
            lamp.Color=new Color(.35f,.95f,1f);
            lamp.Offset=new Vector2(0f,1.1f);
            lamp.Lux=0;
            lamp.autoRespondToOperational=false;
            plant.AddOrGet<GlowcapLight>();
            var seed=EntityTemplates.CreateAndRegisterSeedForPlant(plant,this,SeedProducer.ProductionType.Harvest,
                Seed,seedName,growth,Assets.GetAnim("pudding_glowcap_seed_kanim"),additionalTags:new List<Tag>{GameTags.CropSeed},
                domesticatedDescription:growth,sortOrder:3);
            EntityTemplates.CreateAndRegisterPreviewForPlant(seed,Dewdrop.Glowcap+"_preview",anim,"place",1,2);
            return plant;
        }
        public void OnPrefabInit(GameObject inst){}
        public void OnSpawn(GameObject inst){}
    }

    public sealed class GlowcapLight : KMonoBehaviour,ISim200ms
    {
        Growing plant;
        WiltCondition wilt;
        Light2D lamp;
        internal static int Brightness(bool ripe,bool wilted)=>ripe && !wilted?200:0;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            plant=GetComponent<Growing>();
            wilt=GetComponent<WiltCondition>();
            lamp=GetComponent<Light2D>();
            // First simulation tick runs after plant maturity has been restored.
        }
        public void Sim200ms(float dt)
        {
            if(plant==null || lamp==null)return;
            int lux=Brightness(plant.IsGrown(),wilt!=null && wilt.IsWilting());
            if(lamp.Lux==lux)return;
            lamp.Lux=lux;
            lamp.FullRefresh();
        }
    }
}
