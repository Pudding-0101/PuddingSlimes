using System;
using System.Collections.Generic;
using System.Linq;
using ObjectCloner;
using ProcGen;
using Planet = ProcGen.World;
using Override = ProcGen.SampleDescriber.Override;
using Range = ProcGen.Temperature.Range;

namespace Pudding.Slimes
{
    // The sea uses Ocean rendering, with its own placement filters and terrain.
    internal static partial class Dewdrop
    {
        internal const string Grotto=Root+"subworlds/slime/Glimmer", Cold=Root+"subworlds/slime/Frosting",
            Orchard=Cold+"Orchard", Terrace=Cold+"Terrace";
        internal const string Fluorite="PuddingFluorite", FrostRock="PuddingFrostRock",
            Glowcap="PuddingGlowcap", Firefly="PuddingFireflySlime", Cat="PuddingCatSlime";
        internal const string GlowText="STRINGS.SUBWORLDS.PUDDING_GLIMMER.", FrostText="STRINGS.SUBWORLDS.PUDDING_FROSTING.";
        internal const string CaveBase=Root+"features/wasteland/BeetleCave", DenBase=Root+"features/wasteland/WormPlantCave";
        internal const string GlowBed=Root+"features/slime/GlowBed", Sump=Root+"features/slime/Sump",
            OrchardBed=Root+"features/slime/Grove", WormBed=Root+"features/slime/WormBed", Drift=Root+"features/slime/Drift";
        const string Origin=Root+"biomes/PuddingSlime/";
        internal const string SmallJungle=Root+"subworlds/jungle/JungleGassy",ClassicJungle="subworlds/jungle/Jungle";
        internal const string SmallSea=Root+"subworlds/slime/SulfurSeaSmall",ClassicSea=Root+"subworlds/slime/SulfurSea";
        internal const string SeaWater="PuddingSulfurSeawater", Lagoon=Root+"features/slime/SulfurLagoon",
            ReedBank=Root+"features/slime/ReedBank", Shoal=Root+"features/slime/SulfurShoal";
        internal const string SeaVent="poi/pudding/sea_vent_";
        internal const string Palm="PuddingCoconutTree", Spring="poi/pudding/sulfur_spring";
        internal const string SpringId="pudding_sulfur_spring";
        const string SeaText="STRINGS.SUBWORLDS.PUDDING_SULFUR_SEA.";
        internal static bool IsSea(string id)=>id==SmallSea || id==ClassicSea;
        internal static readonly string[] Sources={"subworlds/marsh/HotMarsh",Root+"subworlds/frozen/FrozenSlush",
            Root+"subworlds/wasteland/WastelandBeetle",Root+"subworlds/wasteland/WastelandWorm"};
        internal static readonly string[] Replacements={Grotto,Cold,Orchard,Terrace};

        // Native background generation overwrites band temperatures. Only narrow the noise
        // interval for the new subworlds and keep global temperature presets unchanged.
        internal static void Climate(string id,ref float min,ref float range)
        {
            if(IsSea(id)){min=297.15f;range=9f;}
            else if(id==Grotto){min=288.15f;range=15f;}
            else if(id==Cold){min=258.15f;range=15f;}
            else if(id==Orchard || id==Terrace){min=293.15f;range=10f;}
        }
        // A free-standing adult can only be placed if its creature config exists.
        static bool HasCat=>Species.Lookup(Cat)?.Id==Cat;
        static void RegionNames()
        {
            Strings.Add(SeaText+"NAME",SlimeText.Pick("硫磺海","Sulfur Sea"));
            Strings.Add(SeaText+"DESCRIPTION",SlimeText.Pick(
                "工业排水在沉积岩盆地里积成了黄绿色的海。泥岸上长着绒囊蒲，沙岸上生长着椰子树。岩层下埋着一座 95 °C 的含硫海水泉。每 100 kg 含硫海水需要 1 kg 絮凝剂才能在沉降桶中分离。",
                "Industrial runoff pools in sedimentary basins. Puffpods grow in the mud and Coconut Palms on the sand. A buried geyser erupts 95 °C Sulfurous Seawater. A Settling Tank needs 1 kg of Flocculant per 100 kg of Sulfurous Seawater."));
            Strings.Add(MeltText+"NAME",SlimeText.Pick("熔胶深层","Molten Gel Depths"));
            Strings.Add(MeltText+"DESCRIPTION",SlimeText.Pick("深渊晶石封住熔融金属和高温金属蒸气。开掘前请做好隔热。","Abyssalite seals in molten metals and superheated metal vapors. Insulate before digging."));
            Strings.Add(GlowText+"NAME",SlimeText.Pick("流光洞窟","Glimmer Grotto"));
            Strings.Add(GlowText+"DESCRIPTION",SlimeText.Pick("萤石沿岩缝结晶。成熟的荧光菇照亮了菌泥上的小径，流萤史莱姆循着磷矿的气味钻进暗处。",
                "Fluorite lines the cracks. Ripe Glowcaps light a path over the slime, where Firefly Slimes follow the scent of phosphorite into the dark."));
            Strings.Add(FrostText+"NAME",SlimeText.Pick("糖霜丘陵","Frosting Hills"));
            Strings.Add(FrostText+"DESCRIPTION",SlimeText.Pick((HasCat?"圣诞猫猫跳过雪地，留下了一串浅坑。":"")+"积雪下的糖霜岩藏着糖粒。",
                (HasCat?"Jinglepaws leaves a trail of dimples in the snow. ":"")+"Crush the rock beneath the snow for sugar."));
            Strings.Add("STRINGS.SUBWORLDS.PUDDING_WASTELAND.DESCRIPTION",SlimeText.Pick(
                "在凝露星的荒地，泥土和硫之间夹着糖霜岩。甜素甲虫在虫果芽间觅食。",
                "In Dewdrop's wasteland, Frosting Stone lies between dirt and sulfur. Sweetles forage among Grubfruit Plants."));
        }
        static ElementBandConfiguration Layers(params (string id,float weight,float? kg)[] spec)
        {
            var band=new ElementBandConfiguration();
            foreach(var e in spec)band.Add(new ElementGradient(e.id,e.weight,new Override(e.kg,null,null,null,null,null)));
            band.ConvertBandSizeToMaxSize();
            return band;
        }
        static WeightedBiome RegionBand(string name,float weight,params string[] mobs)
        {
            var b=new WeightedBiome(Origin+name,weight);
            b.tags.AddRange(mobs);
            return b;
        }
        static void AddLife(MobSettings all,MobSettings extra,string key,string template,string prefab,float min,float max)
        {
            var source=all.GetMob(template);
            if(source==null)throw new InvalidOperationException("Missing ecology reference "+template);
            var mob=SerializingCloner.Copy(source);
            mob.name=key;
            Set(mob,"prefabName",prefab);
            Set<SampleDescriber>(mob,"density",new ProcGen.MinMax(min,max));
            extra.MobLookupTable.Add(key,mob);
        }
        static MobReference Residents(string type,int lo,int hi,int order)
        {
            var item=new MobReference();
            Set(item,"type",type);
            Set(item,"count",new ProcGen.MinMax(lo,hi));
            Set(item,"spawnOrder",order);
            return item;
        }
        // HorizontalSlice walks from the ceiling to the floor, then paints the border.
        static FeatureSettings Pocket(FeatureSettings basis,float radius,float top,float temp,string gas,string floor,string shell,
            params MobReference[] residents)
        {
            var f=SerializingCloner.Copy(basis);
            Set(f,"blobSize",new ProcGen.MinMax(radius,radius+2));
            // The native flag permits a room to span adjacent nodes of the same zone.
            // TerrainCell.IsFeaturePointContainedInBorder then clips it at other zone types.
            if(!f.tags.Contains("AllowExceedNodeBorders"))f.tags.Add("AllowExceedNodeBorders");
            f.internalMobs.Clear();
            f.internalMobs.AddRange(residents);
            f.ReorganizeMobs();
            void Paint(string group,params (string id,float weight,float? kg)[] entries)
            {
                var choices=f.ElementChoiceGroups[group].choices;
                choices.Clear();
                foreach(var e in entries)choices.Add(new WeightedSimHash(e.id,e.weight,new Override(e.kg,null,temp,null,null,null)));
            }
            Paint("RoomCenterElements",(gas,top,1.25f),(floor,1-top,floor==SeaWater?1150f:floor=="DirtyWater"?350f:(float?)null));
            for(int i=0;i<f.borders.Count;i++) Paint("RoomBorderChoices"+i,(shell,1,shell==Fluorite?480f:shell==FrostRock?500f:(float?)null));
            return f;
        }
        static string SeaVentTemplate(string name)
        {
            // Preserve the source world's vent types, counts and placement priorities.
            // Steam stays open. Gas outlets are capped so the new rooms stay clear until mined.
            switch(name){
                case "poi/jungle/geyser_steam":return SeaVent+"steam";
                case "poi/jungle/geyser_chlorine":return SeaVent+"chlorine_gas";
                case "poi/jungle/geyser_methane":return SeaVent+"methane";
                case Root+"poi/jungle/geyser_hydrogen":return SeaVent+"hot_hydrogen";
                default:return name;
            }
        }
        static void ReplaceJungle(Planet planet,string old,string id)
        {
            // Preserve min/max, weight, mixing order and the original distance filters.
            Set(planet.subworldFiles.Single(f=>f.name==old),"name",id);
            Remap(planet.unknownCellsAllowedSubworlds,old,id);
            foreach(var rule in planet.worldTemplateRules){
                Remap(rule.allowedCellsFilter,old,id);
                for(int i=0;i<rule.names.Count;i++)rule.names[i]=SeaVentTemplate(rule.names[i]);
                foreach(var filter in rule.allowedCellsFilter){
                    var zones=filter.zoneTypes;
                    if(zones==null || !zones.Remove(SubWorld.ZoneType.ToxicJungle))continue;
                    // Dedicated vents must not migrate to the classic salt ocean.
                    if(zones.Count==0)filter.subworldNames.Add(id);
                    // Warp sites already allow Ocean in both starting layouts.
                    else if(!zones.Contains(SubWorld.ZoneType.Ocean))zones.Add(SubWorld.ZoneType.Ocean);
                }
                // Preserve the stock salt spring's original ocean candidates, including
                // trait-added oceans. This exception only removes the new Sulfur Sea.
                if(rule.names.Contains("poi/poi_ocean_geyser_saltwater")){
                    var skip=new Planet.AllowedCellsFilter();
                    Set(skip,"command",Planet.AllowedCellsFilter.Command.ExceptWith);
                    skip.subworldNames.Add(id);
                    rule.allowedCellsFilter.Add(skip);
                }
            }
            foreach(var rule in planet.modifyLayoutTags)Remap(rule.allowedCellsFilter,old,id);

            // One per starting world, not per node. Reserve the original vents and warp POIs first.
            // Exact subworld matching avoids picking any other ToxicJungle added by world mixing.
            var spring=new Planet.TemplateSpawnRules();
            Set(spring,"names",new List<string>{Spring});
            Set(spring,"listRule",Planet.TemplateSpawnRules.ListRule.GuaranteeOne);
            Set(spring,"priority",85f);
            var site=new Planet.AllowedCellsFilter();
            site.subworldNames.Add(id);
            spring.allowedCellsFilter.Add(site);
            planet.worldTemplateRules.Add(spring);
        }

        static void AddSea(Dictionary<string,SubWorld> zones,List<SubWorld> regions,
            Dictionary<string,ElementBandConfiguration> strata,Dictionary<string,FeatureSettings> pockets,
            FeatureSettings cave,FeatureSettings den)
        {
            // Retain mineral access in a solid ridge, without the old gas biome.
            // Both the normal noise and a central short-wide basin carry real seawater.
            strata[Origin+"SulfurBasin"]=Layers(("IgneousRock",.14f,null),("IronOre",.08f,null),
                ("Sulfur",.08f,null),("SedimentaryRock",.12f,null),(SeaWater,.32f,1150f),
                ("SedimentaryRock",.10f,null),("Phosphorite",.06f,null),("CarbonDioxide",.10f,1.25f));
            strata[Origin+"ReedShore"]=Layers(("SedimentaryRock",.16f,null),("Sand",.08f,null),
                ("Clay",.12f,null),("Algae",.09f,null),("Dirt",.13f,null),("DirtyWater",.08f,650f),
                ("Dirt",.08f,null),("ContaminatedOxygen",.14f,1.2f),("Oxygen",.12f,1.3f));
            strata[Origin+"SulfurRidge"]=Layers(("IgneousRock",.19f,null),("Carbon",.12f,null),
                ("IronOre",.14f,null),("Phosphorite",.16f,null),("Sulfur",.16f,null),
                ("BleachStone",.04f,null),("IgneousRock",.07f,null),("SedimentaryRock",.12f,null));
            pockets[Lagoon]=Pocket(cave,9f,.32f,301.15f,"CarbonDioxide",SeaWater,"SedimentaryRock");
            pockets[Lagoon].tags.Add("Wet");
#if PUDDING_VALE_LOCAL
            pockets[ReedBank]=Pocket(den,5f,.76f,300.15f,"Oxygen","Dirt","Clay",Residents("PuddingPuffpod",1,2,0));
#else
            pockets[ReedBank]=Pocket(den,5f,.76f,300.15f,"Oxygen","Dirt","Clay",Residents("BasicFabricPlant",1,2,0));
#endif
            pockets[Shoal]=Pocket(den,5f,.56f,300.15f,"CarbonDioxide",SeaWater,"SedimentaryRock");
            pockets[Shoal].tags.Add("Wet");

            foreach(string original in new[]{SmallJungle,ClassicJungle}){
                var zone=SerializingCloner.Copy(zones[original]);
                zone.name=original==SmallJungle?SmallSea:ClassicSea;
                Set(zone,"nameKey",SeaText+"NAME");
                Set(zone,"descriptionKey",SeaText+"DESCRIPTION");
                Set(zone,"temperatureRange",Range.Room);
                Set(zone,"zoneType",SubWorld.ZoneType.Ocean);
                Set(zone,"biomeNoise","noise/subworldOcean");
                zone.biomes.Clear();
                zone.biomes.Add(RegionBand("SulfurBasin",5));
                var shore=RegionBand("ReedShore",3,"BasicFabricPlant",Palm);
#if PUDDING_VALE_LOCAL
                shore.tags.Add("PuddingPuffpod");
#endif
                zone.biomes.Add(shore);
                zone.biomes.Add(RegionBand("SulfurRidge",2));
                Set(zone,"centralFeature",new Feature{type=Lagoon});
                zone.features.Clear();
                foreach(var name in new[]{Lagoon,ReedBank,Shoal})zone.features.Add(new Feature{type=name});
                // Draw the optional ruins from installed labs. Never replace a guaranteed template.
                if(zone.subworldTemplateRules!=null){
                    foreach(var rule in zone.subworldTemplateRules){
                        // The loader inserts an implicit original-subworld filter before Worlds.Validate.
                        Remap(rule.allowedCellsFilter,original,zone.name);
                        // These installed ruins retain a gene shuffler, lockers and vending
                        // machines without any jungle gas or jungle plant spawns.
                        rule.names.Clear();
                        rule.names.AddRange(new[]{"poi/hotmarsh/lab_burrow","poi/poi_old_pool",
                            "poi/poi_broken_farm",Root+"poi/genericGravitas/poi_gift_shop"});
                    }
                }
                regions.Add(zone);
            }
        }

        static void PlaceRegions(Planet planet,bool classic)
        {
            ReplaceBottom(planet,classic);
            // Keep native zones available to required geysers. Add our own choices alongside them.
            foreach(string id in Replacements){
                string anchor=classic?(id==Cold?"subworlds/frozen/Frozen":ClassicJungle):
                    (id==Cold?Sources[1]:id==Orchard?Sources[2]:Sources[3]);
                var clone=SerializingCloner.Copy(planet.subworldFiles.Single(w=>w.name==anchor));
                Set(clone,"name",id);
                Set(clone,"minCount",0);
                Set(clone,"maxCount",classic?6:3);
                planet.subworldFiles.Add(clone);
                foreach(var filter in planet.unknownCellsAllowedSubworlds)
                    if(filter.subworldNames!=null && filter.subworldNames.Contains(anchor))filter.subworldNames.Add(id);
            }
        }
        static bool Regions(Planet planet,Dictionary<string,SubWorld> zones,Dictionary<string,ElementBandConfiguration> bands,
            MobSettings fauna,MobSettings extra,Dictionary<string,FeatureSettings> features,List<SubWorld> regions,
            out Dictionary<string,ElementBandConfiguration> strata,out Dictionary<string,FeatureSettings> pockets)
        {
            strata=new Dictionary<string,ElementBandConfiguration>();
            pockets=new Dictionary<string,FeatureSettings>();
            if(!zones.ContainsKey(SmallJungle) || !zones.ContainsKey(ClassicJungle) ||
                Sources.Any(k=>!zones.ContainsKey(k))
                || !features.TryGetValue(CaveBase,out var cave) || !features.TryGetValue(DenBase,out var den)
                || new[]{"ForestTree","DivergentBeetle","WormPlant","WormPlantSeed","ColdBreather","LightBug","MushroomPlant"}.Any(k=>!fauna.HasMob(k)))
                return false;

            AddLife(fauna,extra,Palm,"ForestTree",Palm,.025f,.05f);
            var palm=extra.GetMob(Palm);
            Set(palm,"width",3);
            Set(palm,"height",4);
            AddLife(fauna,extra,Glowcap,"MushroomPlant",Glowcap,.065f,.11f);
            AddLife(fauna,extra,Firefly,"Hatch",Firefly,.012f,.022f);
            // Explicit room placement only. Do not add an ambient spawn or modify native zones.
            if(HasCat && !fauna.HasMob(Cat))AddLife(fauna,extra,Cat,"DivergentBeetle",Cat,0f,0f);
            AddLife(fauna,extra,"PuddingSparseBug","LightBug","LightBug",.003f,.007f);
            AddLife(fauna,extra,"PuddingSparseWort","ColdBreather","ColdBreather",.015f,.035f);

            strata[Origin+"Shelf"]=Layers((Fluorite,.17f,480f),("Phosphorite",.15f,null),
                ("Clay",.11f,null),("SlimeMold",.29f,null),(Fluorite,.065f,480f),
                (Fluorite,.10f,480f),("SlimeMold",.12f,null),("CarbonDioxide",.35f,1.1f));
            strata[Origin+"Hollow"]=Layers((Fluorite,.19f,480f),("SlimeMold",.23f,null),
                ("Phosphorite",.085f,null),(Fluorite,.085f,480f),("SlimeMold",.21f,null),
                ("ContaminatedOxygen",.14f,1.2f),("CarbonDioxide",.42f,1.2f));
            strata[Origin+"Snow"]=Layers(("Granite",.19f,null),("Ice",.34f,null),
                (FrostRock,.105f,500f),("CrushedIce",.11f,null),("Ice",.18f,null),
                ("Snow",.16f,null),("CarbonDioxide",.25f,1.35f));
            strata[Origin+"Garden"]=Layers((FrostRock,.24f,500f),("Dirt",.18f,null),
                ("Sulfur",.17f,null),("Dirt",.17f,null),("Sucrose",.012f,20f),
                ("Dirt",.09f,null),("Oxygen",.23f,1.3f));
            strata[Origin+"Loam"]=Layers((FrostRock,.22f,500f),("Dirt",.13f,null),
                ("Sulfur",.27f,null),("Dirt",.21f,null),("CarbonDioxide",.25f,1.3f));

            pockets[GlowBed]=Pocket(cave,8,.70f,294f,"CarbonDioxide","SlimeMold",Fluorite,
                Residents(Glowcap,1,2,0),Residents(Firefly,1,1,1));
            pockets[Sump]=Pocket(den,4.5f,.80f,295f,"CarbonDioxide","DirtyWater","Clay");
            var snowResidents=new List<MobReference>();
            if(HasCat)snowResidents.Add(Residents(Cat,1,1,0));
            snowResidents.Add(Residents("ColdBreather",0,1,1));
            pockets[Drift]=Pocket(den,5.5f,.68f,264f,"CarbonDioxide","Ice",FrostRock,snowResidents.ToArray());
            pockets[OrchardBed]=Pocket(cave,9,.68f,297f,"Oxygen","Dirt",FrostRock,
                Residents("WormPlant",2,3,0),Residents("DivergentBeetle",1,2,1));
            pockets[WormBed]=Pocket(cave,8,.67f,299f,"CarbonDioxide","Dirt",FrostRock,
                Residents("WormPlant",1,2,0),Residents("DivergentBeetle",1,1,1));

            AddSea(zones,regions,strata,pockets,cave,den);
            AddDepths(zones,regions,strata);
            if(strata.Keys.Any(bands.ContainsKey)||pockets.Keys.Any(features.ContainsKey))return false;
            for(int n=0;n<Sources.Length;n++)
            {
                string old=Sources[n],id=Replacements[n],text=n==0?GlowText:FrostText;
                bool wasteland=id==Orchard || id==Terrace;
                var z=SerializingCloner.Copy(zones[old]);
                z.name=id;
                Set(z,"nameKey",wasteland?"STRINGS.SUBWORLDS.WASTELAND.NAME":text+"NAME");
                Set(z,"descriptionKey",wasteland?"STRINGS.SUBWORLDS.PUDDING_WASTELAND.DESCRIPTION":text+"DESCRIPTION");
                Set(z,"temperatureRange",n==1?Range.Cool:Range.Room);
                z.biomes.Clear();
                z.features.Clear();
                z.subworldTemplateRules?.Clear();
                void Room(string room)=>z.features.Add(new Feature{type=room});
                if(n==0)
                {
                    z.biomes.Add(RegionBand("Hollow",3,Glowcap,Firefly,"PuddingSparseBug"));
                    z.biomes.Add(RegionBand("Shelf",2,Glowcap));
                    Room(GlowBed); Room(Sump);
                }
                else if(n==1)
                {
                    Set(z,"borderOverride","hardToDig");
                    Set(z,"borderSizeOverride",new ProcGen.MinMax(2,3));
                    z.biomes.Add(RegionBand("Snow",1,"PuddingSparseWort"));
                    Room(Drift);
                }
                else
                {
                    z.biomes.Add(RegionBand(n==2?"Garden":"Loam",1,"WormPlant","WormPlantSeed"));
                    Room(OrchardBed);
                    if(n==3)Room(WormBed);
                }
                regions.Add(z);
            }
            return true;
        }
    }
}
