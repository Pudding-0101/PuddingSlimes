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
    // Keep the source world's zone types and placement rules for geysers, POIs and teleporters.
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
        internal static readonly string[] Sources={"subworlds/marsh/HotMarsh",Root+"subworlds/frozen/FrozenSlush",
            Root+"subworlds/wasteland/WastelandBeetle",Root+"subworlds/wasteland/WastelandWorm"};
        internal static readonly string[] Replacements={Grotto,Cold,Orchard,Terrace};

        // Native background generation overwrites band temperatures. Only narrow the noise
        // interval for the new subworlds and keep global temperature presets unchanged.
        internal static void Climate(string id,ref float min,ref float range)
        {
            if(id==Grotto){min=288.15f;range=15f;}
            else if(id==Cold){min=258.15f;range=15f;}
            else if(id==Orchard || id==Terrace){min=293.15f;range=10f;}
        }
        // A free-standing adult can only be placed if its creature config exists.
        static bool HasCat=>Species.Lookup(Cat)?.Id==Cat;
        static void RegionNames()
        {
            Strings.Add(MeltText+"NAME",SlimeText.Pick("熔胶深层","Molten Gel Depths"));
            Strings.Add(MeltText+"DESCRIPTION",SlimeText.Pick("深渊晶石封住熔融金属和高温金属蒸气。开掘前请做好隔热。","Abyssalite seals in molten metals and superheated metal vapors. Insulate before digging."));
            Strings.Add(GlowText+"NAME",SlimeText.Pick("流光洞窟","Glimmer Grotto"));
            Strings.Add(GlowText+"DESCRIPTION",SlimeText.Pick("萤石沿岩缝结晶。成熟的荧光菇照亮了菌泥上的小径，流萤史莱姆循着磷矿的气味钻进暗处。",
                "Fluorite lines the cracks. Ripe Glowcaps light a path over the slime, where Firefly Slimes follow the scent of phosphorite into the dark."));
            Strings.Add(FrostText+"NAME",SlimeText.Pick("糖霜丘陵","Frosting Hills"));
            Strings.Add(FrostText+"DESCRIPTION",SlimeText.Pick((HasCat?"圣诞猫猫跳过雪地，留下了一串浅坑。":"")+"积雪下的糖霜岩藏着糖粒。越过深渊晶石，甜素甲虫正在暖洞里照料虫果芽。",
                (HasCat?"Jinglepaws leaves a trail of dimples in the snow. ":"")+"Crush the rock beneath the snow for sugar. Beyond the abyssalite, Sweetles tend Grubfruit Plants in warm pockets of air."));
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
            Paint("RoomCenterElements",(gas,top,1.25f),(floor,1-top,floor=="DirtyWater"?350f:(float?)null));
            for(int i=0;i<f.borders.Count;i++) Paint("RoomBorderChoices"+i,(shell,1,shell==Fluorite?480f:shell==FrostRock?500f:(float?)null));
            return f;
        }
        static void PlaceRegions(Planet planet,bool classic)
        {
            ReplaceBottom(planet,classic);
            // Keep native zones available to required geysers. Add our own choices alongside them.
            foreach(string id in Replacements){
                string anchor=classic?(id==Cold?"subworlds/frozen/Frozen":"subworlds/jungle/Jungle"):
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
            if(Sources.Any(k=>!zones.ContainsKey(k))
                || !features.TryGetValue(CaveBase,out var cave) || !features.TryGetValue(DenBase,out var den)
                || new[]{"DivergentBeetle","WormPlant","WormPlantSeed","ColdBreather","LightBug","MushroomPlant"}.Any(k=>!fauna.HasMob(k)))
                return false;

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

            AddDepths(zones,regions,strata);
            if(strata.Keys.Any(bands.ContainsKey)||pockets.Keys.Any(features.ContainsKey))return false;
            for(int n=0;n<Sources.Length;n++)
            {
                string old=Sources[n],id=Replacements[n],text=n==0?GlowText:FrostText;
                var z=SerializingCloner.Copy(zones[old]);
                z.name=id;
                Set(z,"nameKey",text+"NAME");
                Set(z,"descriptionKey",text+"DESCRIPTION");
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
