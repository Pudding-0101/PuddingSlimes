using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProcGen;
using ObjectCloner;
using UnityEngine;
using Planet = ProcGen.World;

namespace Pudding.Slimes
{
    // All native noise, features and terrain bands have been resolved at this point.
    [HarmonyPatch(typeof(ProcGen.Worlds), nameof(ProcGen.Worlds.Validate))]
    internal static partial class Dewdrop
    {
        const string Root = "expansion1::";
        const string Sand = Root+"subworlds/sandstone/Sandstone";
        internal const string Cluster = Root+"clusters/PuddingDewdrop";
        internal const string Home = Root+"worlds/PuddingDewdrop";
        internal const string Moon=Root+"worlds/PuddingTitaniumMoonlet", MoonBase=Root+"worlds/NiobiumMoonlet";
        internal const string Crust=Root+"subworlds/slime/TitaniumCrust",CrustBase=Root+"subworlds/magma/MagmaSurface";
        internal const string HomeArt="pudding_dewdrop_moonlet_kanim", ClassicArt="pudding_dewdrop_classic_kanim";
        internal const string MoonArt="pudding_titanium_moon_kanim";
        const string MoonText="STRINGS.WORLDS.PUDDING_TITANIUM_MOONLET.";
        internal const string ClassicCluster=Cluster+"Classic", ClassicHome=Home+"Classic";
        internal const string SmallBase=Root+"clusters/SwampStartCluster", ClassicBase=Root+"clusters/VanillaArboriaCluster";
        internal static bool IsHome(string world)=>world==Home || world==ClassicHome || world==Wreck || world==Refuge;
        internal const string DedicatedFieldsTag="PuddingDewdropDedicatedOreFields";
        internal static bool IsCluster(string id)=>id==Cluster || id==ClassicCluster || id==EscapeCluster;
        internal const string Valley = Root+"subworlds/slime/Dewdrop";
        internal const string ValeBase = "bases/pudding_vale";
        internal const string ClassicValeBase = "bases/pudding_vale_classic";
        internal const string Rock="PuddingGelstone";
        internal const string Pool=Root+"features/slime/GelLake";
        internal const string BasePool="features/sedimentary/FlatLake";
        internal const string Band = Root+"biomes/PuddingSlime/Meadow";
        const string Title="STRINGS.CLUSTER_NAMES.PUDDING_DEWDROP.";
        const string SmallWelcome="STRINGS.UI.WELCOMEMESSAGEBODY_PUDDING_DEWDROP";
        const string ClassicWelcome=SmallWelcome+"_CLASSIC";
        const string PlanetText="STRINGS.WORLDS.PUDDING_DEWDROP.";
        const string ValleyText="STRINGS.SUBWORLDS.PUDDING_VALLEY.";
        const string DewNames="PUDDING_DEWDROP", TitaniumNames="PUDDING_TITANIUM";
        const string RootKeys="STRINGS.NAMEGEN.WORLD.ROOTS.";

        // The menu uses the localized title. The native world generator draws
        // a root and a localized suffix separately, counting only newline-ended roots.
        static void RegisterPlanetNames()
        {
            string small=SlimeText.Pick("小凝露星","Little Dewdrop");
            string classic=SlimeText.Pick("凝露星（经典）","Dewdrop (Classic)");
            Strings.Add(Title+"NAME",small);
            Strings.Add(Title+"CLASSIC_NAME",classic);
            Strings.Add(PlanetText+"SMALL_NAME",small);
            Strings.Add(PlanetText+"CLASSIC_NAME",classic);
            Strings.Add(MoonText+"NAME",SlimeText.Pick("富钛星","Titanium Asteroid"));
            Strings.Add(RootKeys+DewNames,SlimeText.Pick(
                "凝露\n晨露\n甘露\n露珠\n露华\n晶露\n凝珠\n碧潭\n清涟\n滴翠\n"+
                "苔泉\n雾溪\n浅湾\n蓝泉\n水镜\n泡泡\n布丁\n果冻\n软糖\n团子\n",
                "Dew\nMistr\nNect\nPearl\nDewl\nGliss\nDropl\nLagoon\nRippl\nJad\n"+
                "Moss\nBrook\nCove\nAzur\nMirr\nBubbl\nPudd\nJell\nGumm\nGlob\n"));
            Strings.Add(RootKeys+TitaniumNames,SlimeText.Pick(
                "富钛\n钛晶\n钛辉\n钛核\n钛脉\n金红石\n灰岚\n钛锋\n银砂\n板钛\n"+
                "孤峰\n钛棱\n银霜\n灰砾\n钛盾\n玄钛\n青钛\n寒钛\n锐钛\n银钛\n",
                "Titan\nRutil\nIlmen\nSphen\nVein\nArgent\nAlloy\nFerr\nGrav\nLith\n"+
                "Crag\nPrism\nFrost\nShard\nAeg\nUmbrit\nCyan\nCryot\nGlint\nSilv\n"));
        }

        internal static void Names()
        {
            RegionNames();
            RegisterPlanetNames();
            EscapeNames();
            Strings.Add(ClassicWelcome,SlimeText.Pick(
                "打印舱在凝露星的湿谷里重新启动了。这里有许多从未见过的可爱外星生物，它们或许能帮我重建家园。\n\n"+
                "我把舱外那只蓝史莱姆登记为“小型生物”。然而，当我看到岩壁上那块巨型化石也露着一模一样的笑容时，我默默删掉了“小型”两个字。",
                "The Printing Pod is back online in Slime Vale on Dewdrop. The valley is full of adorable alien creatures I've never seen before. Maybe they can help me rebuild our home.\n\n"+
                "I logged the Blue Slime outside as a “small critter.” When I saw the very same grin on a giant fossil in the cave wall, I quietly crossed out “small.”"));
            Strings.Add(SmallWelcome,SlimeText.Pick(
                "我刚刚见证了小凝露星上的第一次“远航”。这颗未知的黏糊小星球，还有那些可可爱爱的小家伙们，或许是一段全新的开始。\n\n"+
                "湿谷里的物资勉强够我们安顿下来，可若要建设殖民地，开发附近那些矿藏丰富的小行星，恐怕就需要精打细算了。",
                "I've just witnessed Little Dewdrop's first “voyage.” This strange, sticky little world and its adorable inhabitants might be just the fresh start we need.\n\n"+
                "Slime Vale has barely enough supplies to get us settled. To build a colony and mine the mineral-rich planetoids nearby, I'll have to make every gram count."));
            Strings.Add(MoonText+"DESCRIPTION",SlimeText.Pick("这颗没有生命的小行星富含钛矿。氮气腔之间埋着一座废弃的组构实验室。","A lifeless asteroid rich in Titanium Ore. An abandoned assembly lab lies between pockets of nitrogen."));
            const string index="STRINGS.SUBWORLDS.SLIME.";
            Strings.Add(index+"NAME",SlimeText.Pick("凝露星","Dewdrop"));
            Strings.Add(index+"DESC",SlimeText.Pick("蓝绿色的凝胶岩沿着清水潭露出地面。","Blue-green Gelstone lines the freshwater pools."));
            Strings.Add(index+"UTILITY",SlimeText.Pick("在湿谷收集食物和建材，也可派火箭开采矿带。","Find food and materials in Slime Vale or send a rocket to the ore fields."));
            Strings.Add(Title+"CLASSIC_DESCRIPTION",SlimeText.Pick("广阔的史莱姆湿谷环绕着打印舱。越过谷缘可见硫磺海，向下开掘可以找到原油区。","The Printing Pod lies in a wide Slime Vale. The Sulfur Sea lies beyond the valley, with oil pockets deep below."));
            Strings.Add(Title+"DESCRIPTION",SlimeText.Pick(
                "打印舱落在了史莱姆湿谷。蓝史莱姆和翠绿史莱姆在清水潭边觅食，远处的湿谷里还生活着绒苔史莱姆。谷外的硫磺海由工业排水汇成。",
                "The Printing Pod sits in Slime Vale. Blue and Verdant Slimes forage by freshwater pools, while Mossy Slimes live farther out in the vale. Beyond the valley, industrial runoff has collected in the Sulfur Sea."));
            Strings.Add(PlanetText+"NAME",SlimeText.Pick("凝露星","Dewdrop"));
            Strings.Add(PlanetText+"DESCRIPTION",SlimeText.Pick(
                "清澈的水潭在半透明的凝胶岩上汇聚。蓝史莱姆、翠绿史莱姆和绒苔史莱姆在远古同伴的巨型化石旁繁衍。",
                "Fresh water pools on translucent gelstone. Blue, Verdant and Mossy Slimes roam beneath the giant fossils of their ancestors."));
            Strings.Add(ValleyText+"NAME",SlimeText.Pick("史莱姆湿谷","Slime Vale"));
            Strings.Add(ValleyText+"DESCRIPTION",SlimeText.Pick("蓝绿色的凝胶岩环绕着清水潭。巨大的史莱姆化石偶尔从岩壁上探出笑脸。","Translucent gelstone rims the freshwater pools. Giant Slime fossils smile from the cave walls."));
        }

        // The three sandstone regions in the Dewdrop start are all Slime Vale.
        // Change only the visual layer and its RGB filter. Never rewrite simulation IDs.
        internal static bool Tint(byte[] index,byte[] colour,int stride,int ox,int oy,int width,int height,int layer)
        {
            if(stride<=0 || ox<0 || oy<0 || width<=0 || height<=0 || width>stride-ox ||
                index.Length!=colour.Length || ((long)oy+height)*stride*3>index.Length)return false;
            bool changed=false;
            for(int y=oy;y<oy+height;y++)
            for(int i=(y*stride+ox)*3,end=i+width*3;i<end;i+=3)
            {
                if(index[i+2]!=(byte)SubWorld.ZoneType.Sandstone || index[i]==255)continue;
                if(layer>=0 && layer<255)index[i]=(byte)layer;
                colour[i]=112;colour[i+1]=190;colour[i+2]=174;
                changed=true;
            }
            return changed;
        }

        static void Postfix()
        {
            try
            {
                if (Install(SettingsCache.clusterLayouts.clusterCache,SettingsCache.worlds.worldCache,
                    SettingsCache.subworlds,SettingsCache.biomes.BiomeBackgroundElementBandConfigurations,SettingsCache.mobs,
                    (Dictionary<string,FeatureSettings>)AccessTools.Field(typeof(SettingsCache),"featureSettings").GetValue(null)))
                {
                    Names();
                    InstallEscape(SettingsCache.clusterLayouts.clusterCache,SettingsCache.worlds.worldCache);
                    Debug.Log("[PuddingSlimes] Dewdrop SLIME-C and V-SLIME-C registered");
                }
            }
            catch(Exception ex){ Debug.LogWarning("[PuddingSlimes] Cannot register Dewdrop: "+ex); }
        }

        static void Set<T>(T obj,string field,object value)
        {
            typeof(T).GetProperty(field).SetValue(obj,value,null);
        }
        static void Remap(List<Planet.AllowedCellsFilter> filters,string from,string to)
        {
            if(filters==null)return;
            foreach(var filter in filters)
                if(filter.subworldNames!=null)
                    for(int i=0;i<filter.subworldNames.Count;i++)
                        if(filter.subworldNames[i]==from) filter.subworldNames[i]=to;
        }

        // The host has the same dimensions and native surface masks. Replace its underground
        // zones and all template rules before the seed is assigned to our own world instance.
        static Planet CreateMoon(Planet source,SubWorld bed,out SubWorld crust)
        {
            var moon=SerializingCloner.Copy(source);
            moon.filePath=Moon;
            Set(moon,"asteroidIcon",MoonArt);
            Set(moon,"name",MoonText+"NAME");
            Set(moon,"nameTables",new[]{TitaniumNames});
            Set(moon,"description",MoonText+"DESCRIPTION");
            moon.seasons.Clear();
            moon.worldTemplateRules.Clear();
            moon.subworldMixingRules.Clear();
            moon.globalFeatures?.Clear();
            moon.modifyLayoutTags?.Clear();
            var rule=moon.worldTraitRules.Single();
            Set(rule,"requiredTags",new List<string>{"Metal"});
            Set(rule,"min",0);Set(rule,"max",1);
            crust=SerializingCloner.Copy(bed);
            crust.name=Crust;
            Set(crust,"nameKey",MoonText+"NAME");
            Set(crust,"descriptionKey",MoonText+"DESCRIPTION");
            Set(crust,"temperatureRange",ProcGen.Temperature.Range.Room);
            Set(crust,"zoneType",SubWorld.ZoneType.Barren);
            crust.biomes.Clear();
            crust.biomes.Add(new WeightedBiome(Origin+"TitaniumCrust",1f));
            var surface=moon.subworldFiles.Single(w=>w.name==CrustBase);
            moon.subworldFiles.RemoveAll(w=>w!=surface && !w.name.Contains("/space/"));
            Set(surface,"name",Crust);
            moon.unknownCellsAllowedSubworlds.RemoveAll(f=>f.subworldNames!=null && f.subworldNames.Any(n=>n!=CrustBase && !n.Contains("/space/")));
            Remap(moon.unknownCellsAllowedSubworlds,CrustBase,Crust);
            return moon;
        }

        static ClusterLayout CreateStart(ClusterLayout original,Dictionary<string,Planet> worlds,bool classic,out Planet result)
        {
            var layout=SerializingCloner.Copy(original);
            var start=layout.worldPlacements[layout.startWorldIndex];
            var planet=SerializingCloner.Copy(worlds[start.world]);
            layout.filePath=classic?ClassicCluster:Cluster;
            // Native mixing panel locks the row, and RemoveInvalidMixingSettings clears imported choices.
            if(!layout.clusterTags.Contains(DedicatedFieldsTag))layout.clusterTags.Add(DedicatedFieldsTag);
            layout.name=Title+(classic?"CLASSIC_NAME":"NAME");
            layout.description=Title+(classic?"CLASSIC_DESCRIPTION":"DESCRIPTION");
            layout.welcomeMessage=classic?ClassicWelcome:SmallWelcome;
            layout.menuOrder=original.menuOrder+1;
            Set(layout,"coordinatePrefix",classic?"V-SLIME-C":"SLIME-C");
            SlimeField.Install(layout);
            var orbit=SerializingCloner.Copy(layout.worldPlacements.Single(p=>p.world==MoonBase));
            orbit.world=Moon;
            // Empty tags keep the moon fixed while allowing the menu to undo mixing.
            orbit.worldMixing=new WorldPlacement.WorldMixing();
            Set(orbit,"allowedRings",new MinMaxI(3,3));
            Set(orbit,"buffer",2);
            // Leave the starter, its rocket neighbor and the warp target in place.
            // Reserve a third-ring slot before large outer-world buffers cover it.
            int outer=layout.worldPlacements.FindIndex(p=>p.allowedRings.min>4);
            layout.worldPlacements.Insert(outer<0?layout.worldPlacements.Count:outer,orbit);
            start.world=classic?ClassicHome:Home;
            planet.filePath=start.world;
            Set(planet,"asteroidIcon",classic?ClassicArt:HomeArt);
            Set(planet,"name",PlanetText+(classic?"CLASSIC_NAME":"SMALL_NAME"));
            Set(planet,"nameTables",new[]{DewNames});
            Set(planet,"description",PlanetText+"DESCRIPTION");
            Set(planet,"startSubworldName",Valley+"Start");
            Set(planet,"startingBaseTemplate",classic?ClassicValeBase:ValeBase);
            // Preserve the parent world's counts, start weights, warp rules and trait exclusions.
            string prefix=classic?"subworlds/forest/Forest":Root+"subworlds/swamp/Swamp";
            foreach(string role in classic?new[]{"Start","MiniWater","MiniOxy","MiniMetal",""}:new[]{"Start","Mini"}){
                string old=prefix+role, id=Valley+(role==""?"Mini":role);
                Set(planet.subworldFiles.Single(r=>r.name==old),"name",id);
                Remap(planet.unknownCellsAllowedSubworlds,old,id);
                foreach(var rule in planet.worldTemplateRules) Remap(rule.allowedCellsFilter,old,id);
                foreach(var rule in planet.modifyLayoutTags) Remap(rule.allowedCellsFilter,old,id);
            }
            result=planet;
            return layout;
        }

        internal static bool Install(Dictionary<string,ClusterLayout> clusters,Dictionary<string,Planet> worlds,
            Dictionary<string,SubWorld> zones,Dictionary<string,ElementBandConfiguration> bands,MobSettings fauna,Dictionary<string,FeatureSettings> features)
        {
            if(clusters.ContainsKey(Cluster)||clusters.ContainsKey(ClassicCluster)||worlds.ContainsKey(ClassicHome)||
                !clusters.TryGetValue(SmallBase,out var small)||!clusters.TryGetValue(ClassicBase,out var big))return false;
            var layout=CreateStart(small,worlds,false,out var planet);
            var classic=CreateStart(big,worlds,true,out var classicPlanet);

            if(worlds.ContainsKey(Moon)||zones.ContainsKey(Crust)||bands.ContainsKey(Origin+"TitaniumCrust"))return false;
            var moon=CreateMoon(worlds[MoonBase],zones[CrustBase],out var crust);
            var pool=SerializingCloner.Copy(features[BasePool]);
            var lining=pool.ElementChoiceGroups["RoomBorderChoices1"].choices;
            lining.Clear();
            lining.Add(new WeightedSimHash(Rock,1f,new SampleDescriber.Override(400f,null,null,null,null,null)));
            var meadow=new ElementBandConfiguration();
            foreach(var layer in bands[Root+"biomes/Sedimentary/Basic_Dense"])
            {
                float width=layer.content=="Dirt" ? .34f : layer.content=="Algae" ? .48f :
                    layer.content=="Oxygen" ? 1.52f : layer.bandSize;
                meadow.Add(new ElementGradient(DewdropMaterials.Band(layer.content),width,SerializingCloner.Copy(layer).overrides));
                if(layer.content=="Dirt") meadow.Add(new ElementGradient(Rock,.095f,
                    new SampleDescriber.Override(600f,null,null,null,null,null)));
            }
            meadow.ConvertBandSizeToMaxSize();
            var extra=new MobSettings();
            var hatch=fauna.GetMob("Hatch");
            foreach(var item in new Dictionary<string,float>{{"Blue",3f},{"Verdant",1.5f},{"Mossy",1f}})
            {
                var mob=SerializingCloner.Copy(hatch);
                mob.name="Pudding"+item.Key+"Slime";
                Set(mob,"prefabName",mob.name);
                Set<SampleDescriber>(mob,"density",new ProcGen.MinMax(hatch.density.min*item.Value,hatch.density.max*item.Value));
                extra.MobLookupTable.Add(mob.name,mob);
            }
            var wetlands=new List<SubWorld>();
            var tinBands=new Dictionary<string,ElementBandConfiguration>();
            var deposits=new Dictionary<string,FeatureSettings>();
            foreach(string suffix in new[]{"Start","MiniWater","Mini","MiniOxy","MiniMetal"})
            {
                string source=suffix=="MiniOxy" || suffix=="MiniMetal"?"Mini":suffix;
                var zone=SerializingCloner.Copy(zones[Sand+source]);
                zone.name=Valley+suffix;
                Set(zone,"nameKey",ValleyText+"NAME");
                Set(zone,"descriptionKey",ValleyText+"DESCRIPTION");
                foreach(var biome in zone.biomes.Skip(1)){
                    string key=Band+"_"+biome.name.Substring(biome.name.LastIndexOf('/')+1);
                    if(!tinBands.ContainsKey(key)){
                        var layers=new ElementBandConfiguration();
                        foreach(var layer in bands[biome.name])layers.Add(new ElementGradient(
                            DewdropMaterials.Band(layer.content),layer.bandSize,SerializingCloner.Copy(layer).overrides));
                        layers.ConvertBandSizeToMaxSize();
                        tinBands.Add(key,layers);
                    }
                    Set(biome,"name",key);
                }
                foreach(var feature in zone.features.Where(f=>f.type.Contains("MetalVacuumBlob"))){
                    string key=Root+"features/slime/"+feature.type.Substring(feature.type.LastIndexOf('/')+1);
                    if(!deposits.ContainsKey(key)){
                        var deposit=SerializingCloner.Copy(features[feature.type]);
                        foreach(var group in deposit.ElementChoiceGroups.Values)
                            for(int i=0;i<group.choices.Count;i++){
                                var choice=group.choices[i];
                                if(choice.element=="Cuprite")group.choices[i]=new WeightedSimHash(SlimeField.TinOre,choice.weight,choice.overrides);
                            }
                        deposits.Add(key,deposit);
                    }
                    feature.type=key;
                }
                var green=zone.biomes.First();
                Set(green,"name",Band);
                green.weight=7;
                foreach(var biome in zone.biomes)
                {
                    // This list belongs to the deep copy. Hatch still supplies the slime placement profile.
                    biome.tags.RemoveAll(tag=>tag=="Hatch" || tag=="HatchBuried" ||
                        (suffix=="Start" && (tag=="PuddingMossySlime" || tag=="PuddingLemonTree")));
                    foreach(var tag in extra.MobLookupTable.Keys.Concat(new[]{"BasicSingleHarvestPlant","PrickleFlower","LightBug"})){
                        if(suffix=="Start" && tag=="PuddingMossySlime")continue;
                        if(!biome.tags.Contains(tag))biome.tags.Add(tag);
                    }
                }
                // Keep the two ordinary starter lakes. Only the extra pool has a gelstone lining.
                if(suffix=="Start") zone.features.Add(new Feature{type=Pool});
                else
                {
                    zone.features.RemoveAll(f=>f.type.EndsWith("/TinyEmptyLake",StringComparison.Ordinal));
                    zone.features.Add(new Feature{type=Pool});
                    zone.features.Add(new Feature{type="expansion1::features/sedimentary/DirtBall"});
                }
                wetlands.Add(zone);
            }
#if PUDDING_VALE_LOCAL
            // The starter band has food and flowers. Keep full trees away from the pod.
            AddLife(fauna,extra,"PuddingLemonTree","ForestTree","PuddingLemonTree",.025f,.05f);
            // Register for Sulfur Sea ReedShore and ReedBank only. Never assign to Vale bands.
            AddLife(fauna,extra,"PuddingPuffpod","BasicFabricPlant","PuddingPuffpod",.045f,.075f);

            foreach(var zone in wetlands){
                var tags=zone.biomes.First().tags;
                foreach(var key in new[]{"BasicForagePlant","BasicForagePlantPlanted","PrickleGrass","PrickleFlower"})
                    if(!tags.Contains(key))tags.Add(key);
                if(zone.name!=Valley+"Start" && !tags.Contains("PuddingLemonTree"))tags.Add("PuddingLemonTree");
            }
#endif
            // Isolate Vale seeds and crop densities from the native registry.
            // Preserve the source placement mode and every other region.
            // World settings can be loaded on a worker before the element table.
#if PUDDING_VALE_LOCAL
            bool valeBerry=ValeRules.BerryReady;
#else
            bool valeBerry=Chemistry.ValeSoil.CanBerry;
#endif
            // Mealwood also changes in builds without the optional crop prefabs.
            foreach(var wetland in wetlands)
            foreach(var biome in wetland.biomes){
                for(int i=0;i<biome.tags.Count;i++){
                    string key=biome.tags[i];
                    if(!fauna.HasMob(key))continue;
                    var sourceMob=fauna.GetMob(key);
                    if(sourceMob==null)continue;
                    string native=string.IsNullOrEmpty(sourceMob.prefabName)?key:sourceMob.prefabName;
                    string replacement=ValeRules.Replacement(native,valeBerry,ValeRules.BellReady,ValeRules.TuberReady);
                    bool mealwood=native=="BasicSingleHarvestPlant";
                    if(!mealwood && replacement==null)continue;
                    string cloneKey="PuddingVale_"+key;
                    if(fauna.HasMob(cloneKey))continue;
                    if(!extra.HasMob(cloneKey)){
                        var copy=SerializingCloner.Copy(sourceMob);
                        copy.name=cloneKey;
                        Set(copy,"prefabName",replacement??native);
                        if(mealwood){
                            const float rate=.5f;
                            Set<SampleDescriber>(copy,"density",new ProcGen.MinMax(
                                sourceMob.density.min*rate,sourceMob.density.max*rate));
                        }
                        extra.MobLookupTable.Add(cloneKey,copy);
                    }
                    biome.tags[i]=cloneKey;
                }
            }
            if(!Regions(planet,zones,bands,fauna,extra,features,wetlands,out var strata,out var pockets))return false;
            PlaceRegions(planet,false);
            PlaceRegions(classicPlanet,true);
            // PlaceRegions first borrows the native jungle eligibility for the other biomes.
            // Rewrite only the two cloned starter worlds, after that borrowing is complete.
            ReplaceJungle(planet,SmallJungle,SmallSea);
            ReplaceJungle(classicPlanet,ClassicJungle,ClassicSea);
            if(features.ContainsKey(Pool)||worlds.ContainsKey(Home)||bands.ContainsKey(Band)||wetlands.Any(z=>zones.ContainsKey(z.name))||
                extra.MobLookupTable.Keys.Any(fauna.HasMob)) return false;
            if(tinBands.Keys.Any(bands.ContainsKey)||deposits.Keys.Any(features.ContainsKey))return false;
            foreach(var pair in tinBands)bands.Add(pair.Key,pair.Value);
            foreach(var pair in deposits)features.Add(pair.Key,pair.Value);
            foreach(var pair in strata)bands.Add(pair.Key,pair.Value);
            foreach(var pair in pockets)features.Add(pair.Key,pair.Value);
            fauna.Merge(extra);
            features.Add(Pool,pool);
            bands.Add(Band,meadow);
            foreach(var wetland in wetlands) zones.Add(wetland.name,wetland);
            bands.Add(Origin+"TitaniumCrust",Layers(("Granite",1f,1500f)));
            zones.Add(Crust,crust);
            worlds.Add(Moon,moon);
            worlds.Add(Home,planet);
            clusters.Add(Cluster,layout);
            worlds.Add(ClassicHome,classicPlanet);
            clusters.Add(ClassicCluster,classic);
            return true;
        }
    }
}
