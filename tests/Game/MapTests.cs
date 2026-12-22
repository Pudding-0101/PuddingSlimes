using System;
using System.IO;
using Path=System.IO.Path;
using System.Linq;
using ProcGen;
using Pudding.Slimes;
using System.Collections.Generic;
using System.Reflection;
class MapTests
{
    static string root;
    // Replay the world phase of Cluster.AssignClusterLocations using native ring and RNG helpers.
    static void CheckMoonOrbit(ClusterLayout cluster)
    {
        var rows=cluster.worldPlacements;
        var rings=rows.Select(p=>AxialUtil.GetRings(AxialI.ZERO,p.allowedRings.min,
            Math.Min(cluster.numRings-1,p.allowedRings.max)).ToArray()).ToArray();
        int moon=rows.FindIndex(p=>p.world==Dewdrop.Moon);
        var positions=new AxialI[rows.Count];
        var seen=new HashSet<AxialI>();
        var valid=new List<AxialI>();
        int fallback=0;
        for(int seed=0;seed<1024;seed++){
            var random=new SeededRandom(seed);
            for(int i=0;i<rows.Count;i++){
                valid.Clear();
                for(int pass=0;pass<2 && valid.Count==0;pass++){
                    if(pass==1){
                        if(i==moon)throw new Exception("Moon needs relaxed spacing "+seed);
                        fallback++;
                    }
                    foreach(var cell in rings[i]){
                        bool clear=true;
                        for(int j=0;j<i;j++){
                            int gap=pass==0?Math.Max(rows[j].buffer,rows[i].buffer):2;
                            if(AxialUtil.GetDistance(positions[j],cell)<=gap){clear=false;break;}
                        }
                        if(clear)valid.Add(cell);
                    }
                }
                if(valid.Count==0)throw new Exception("No place for "+rows[i].world+" seed "+seed);
                positions[i]=valid[random.RandomRange(0,valid.Count)];
            }
            if(AxialUtil.GetDistance(positions[cluster.startWorldIndex],positions[moon])!=3)
                throw new Exception("Wrong titanium distance "+seed);
            for(int i=0;i<rows.Count;i++)
                if(i!=moon && AxialUtil.GetDistance(positions[i],positions[moon])<3)
                    throw new Exception("Titanium spacing "+seed);
            seen.Add(positions[moon]);
        }
        if(seen.Count!=18)throw new Exception("Moon direction coverage "+seen.Count);
        Console.WriteLine("PASS "+cluster.filePath+" 1024 layouts, ring 3, 18 positions; other world spacing fallbacks "+fallback);
    }
    static void Main(string[] args)
    {
        root=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
            var path=System.IO.Path.Combine(root,new AssemblyName(e.Name).Name+".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        try{Materials();Run();}catch(Exception e){for(;e!=null;e=e.InnerException)Console.WriteLine(e.GetType()+" "+e.Message+" "+e.StackTrace); Environment.ExitCode=1;}
    }
    static void Materials(){
        for(uint seed=0;seed<128;seed++){
            const int width=40;
            var rock=new bool[width*24];
            for(int y=0;y<20;y++)for(int x=0;x<20;x++)rock[x+y*width]=true;
            for(int y=4;y<9;y++)for(int x=25;x<30;x++)rock[x+y*width]=true;
            var ore=DewdropMaterials.TinVeins(rock,width,seed);
            if(ore.Count!=28 || !ore.SequenceEqual(DewdropMaterials.TinVeins(rock,width,seed)))
                throw new Exception("Tin budget or repeatability");
            var left=new HashSet<int>(ore);
            while(left.Count>0){
                var part=new List<int>{left.First()}; left.Remove(part[0]);
                for(int k=0;k<part.Count;k++){
                    int p=part[k];
                    if(p%width<1 || p%width>18 || p/width<1 || p/width>18)throw new Exception("Tin outside core");
                    foreach(int d in new[]{-width,width,-1,1})if(left.Remove(p+d))part.Add(p+d);
                }
                if(part.Count<3 || part.Count>6)throw new Exception("Tin vein size");
            }
        }
        Console.WriteLine("PASS 128 tin vein seeds: budget, size, edge, small outcrop, repeatability");
        var input=new List<TemplateClasses.Cell>{
            new TemplateClasses.Cell(5,6,SimHashes.SandStone,295.95f,901.3f,null,0),
            new TemplateClasses.Cell(2,4,SimHashes.ToxicSand,293f,120f,null,0),
            new TemplateClasses.Cell(1,1,SimHashes.Sand,292f,200f,null,0)};
        var output=DewdropMaterials.ConvertCells(input);
        if(input[0].element!=SimHashes.SandStone || input[1].element!=SimHashes.ToxicSand ||
            output[0].element!=(SimHashes)Hash.SDBMLower(Dewdrop.Rock) || output[1].element!=SimHashes.Dirt ||
            output[0].mass!=901.3f || output[0].temperature!=295.95f || input[2]!=output[2] ||
            DewdropMaterials.ConvertCells(output)!=output)throw new Exception("Dewdrop template materials");
    }
    static T Read<T>(string name)
    {
        string path=System.IO.Path.Combine(root,"../StreamingAssets",name.StartsWith("expansion1::")?"dlc/expansion1/worldgen":"worldgen",name.Replace("expansion1::","")+".yaml");
        Console.WriteLine(name); return Klei.YamlIO.Parse<T>(File.ReadAllText(path),default,(error,warn)=>{throw new Exception(error.message);});
    }
    static void Run()
    {
        const string c=Dewdrop.SmallBase;
        var layout=Read<ClusterLayout>(c);
        var w=layout.worldPlacements[layout.startWorldIndex].world;
        var planet=Read<ProcGen.World>(w);
        var worlds=new Dictionary<string,ProcGen.World>{{w,planet}};
        var layouts=new Dictionary<string,ClusterLayout>{{c,layout}};
        var zones=new Dictionary<string,SubWorld>();
        var large=Read<ClusterLayout>(Dewdrop.ClassicBase);
        layouts.Add(Dewdrop.ClassicBase,large);
        var forest=Read<ProcGen.World>(large.GetStartWorld());
        worlds.Add(large.GetStartWorld(),forest);
        foreach(var zone in Read<ProcGen.World>("expansion1::worlds/TerraMoonlet").subworldFiles.Where(s=>s.name.Contains("/sandstone/")))
        {
            zones[zone.name]=Read<SubWorld>(zone.name);
            zones[zone.name].name=zone.name;
        }
        worlds.Add(Dewdrop.MoonBase,Read<ProcGen.World>(Dewdrop.MoonBase));
        foreach(string id in Dewdrop.Sources.Concat(new[]{Dewdrop.CrustBase,"subworlds/magma/Bottom","expansion1::subworlds/magma/BottomSmall"})){zones[id]=Read<SubWorld>(id);zones[id].name=id;}
        var fauna=Read<MobSettings>("mobs");
        fauna.Merge(Read<MobSettings>("expansion1::mobs"));
        const string b="expansion1::biomes/Sedimentary";
        var bands=Read<BiomeSettings>(b).TerrainBiomeLookupTable.add.ToDictionary(k=>b+"/"+k.Key,k=>k.Value);
        foreach(var pair in Read<BiomeSettings>("biomes/Sedimentary").TerrainBiomeLookupTable.add)
            bands.Add("biomes/Sedimentary/"+pair.Key,pair.Value);
        var original=Read<FeatureSettings>(Dewdrop.BasePool);
        original.ReorganizeMobs();
        var features=new Dictionary<string,FeatureSettings>{{Dewdrop.BasePool,original}};
        foreach(var id in zones.Values.SelectMany(z=>z.features).Select(f=>f.type).Where(t=>t.Contains("MetalVacuumBlob")).Distinct()){
            var feature=Read<FeatureSettings>(id);
            feature.ReorganizeMobs();
            features.Add(id,feature);
        }
        foreach(string id in new[]{Dewdrop.CaveBase,Dewdrop.DenBase}){
            var feature=Read<FeatureSettings>(id);feature.ReorganizeMobs();features.Add(id,feature);
        }
        if(!Dewdrop.Install(layouts,worlds,zones,bands,fauna,features))throw new Exception("no map");
        var map=layouts[Dewdrop.Cluster];
        var home=worlds[Dewdrop.Home];
        if(bands.Where(x=>x.Key.StartsWith(Dewdrop.Band)).Any(x=>x.Value.Any(y=>y.content=="SandStone" || y.content=="ToxicSand")))throw new Exception("Vale strata");
        SlimeField.Install(map);
        var names=new[]{"PuddingGelstone Water PuddingTinOre","PuddingFluorite Granite SlimeMold","MoltenIron PuddingMoltenTin Magma","PuddingTitaniumOre PuddingNitrogen Katairite","PuddingGelstone PuddingFluorite PuddingTinOre PuddingTitaniumOre PuddingNitrogen"};
        var fields=SlimeField.Home.Concat(new[]{SlimeField.Mixed}).ToArray();
        for(int i=0;i<5;i++){
            var f=fields[i];
            if(string.Join(" ",f.ore)!=names[i] || f.Resources().Values.Sum()!=10 || f.Resources().Values.Any(v=>v<=0))throw new Exception("resources "+f.id);
            var row=i<4?map.poiPlacements.Single(p=>p.pois.Contains(f.Prefab)):f.Place(11);
            if(row.allowedRings.min!=new[]{2,5,7,8,5}[i] || row.allowedRings.max!=new[]{3,7,10,11,11}[i] ||
                !row.guarantee || row.numToSpawn!=1 || row.pois.Single()!=f.Prefab)throw new Exception("rings "+f.id);
        }
        var model=new HarvestablePOIConfigurator.HarvestablePOIType("SandyOreField",new Dictionary<SimHashes,float>{{SimHashes.Sand,1f}},100,200,1,2,false,new List<string>(),0,new[]{"EXPANSION1_ID"},new string[0]);
        var configs=new List<HarvestablePOIConfig.HarvestablePOIParams>{new HarvestablePOIConfig.HarvestablePOIParams("sandy_ore_field",model)};
        var register=typeof(SlimeFieldPrefabs).GetMethod("Postfix",BindingFlags.Static|BindingFlags.NonPublic);
        register.Invoke(null,new object[]{configs});
        register.Invoke(null,new object[]{configs});
        if(configs.Count!=6)throw new Exception("duplicate field configs");
        foreach(var f in fields){
            var cfg=configs.Single(x=>x.id==f.Prefab);
            if(cfg.anim!=f.anim || cfg.poiType.harvestableElements.Count!=f.ore.Length ||
                !cfg.nameStringKey.String.EndsWith(f.id.ToUpperInvariant()+".NAME"))throw new Exception("native field "+f.id);
        }
        Console.WriteLine("PASS native POI registration");
        var guarantee=Klei.CustomSettings.SubworldMixingSettingConfig.GuaranteeMixingLevelId;
        var attempt=Klei.CustomSettings.SubworldMixingSettingConfig.TryMixingLevelId;
        if(SlimeField.Mix(map,1,guarantee) || SlimeField.Mix(layout,1,"Disabled") ||
            !layout.poiPlacements.Any(p=>p.pois.Contains(SlimeField.Prefix+"SwampyOreField")) ||
            map.poiPlacements.Any(p=>p.pois.Contains(SlimeField.Prefix+"SwampyOreField")) ||
            !map.poiPlacements.Any(p=>p.pois.Contains(SlimeField.Prefix+"OrganicMassField") && p.numToSpawn>0))throw new Exception("placement isolation");
        int hits=0;
        for(int seed=0;seed<1000;seed++){
            var copy=new ClusterLayout{poiPlacements=layout.poiPlacements.ToList(),numRings=8};
            bool mixed=SlimeField.Mix(copy,seed,attempt);
            if(mixed)hits++;
            if(SlimeField.Mix(copy,seed,guarantee)==mixed || copy.poiPlacements.Last().allowedRings.max!=7 ||
                SlimeField.Mix(copy,seed,guarantee))throw new Exception("mixing");
        }
        if(hits<450 || hits>550)throw new Exception("try frequency");
        Console.WriteLine("PASS 5 fields, Try "+hits+"/1000, Guarantee, Disabled and cluster isolation");
        if(map.GetStartWorld()!=Dewdrop.Home || map.GetCoordinatePrefix()!="SLIME-C" || layout.GetStartWorld()!=w ||
           home.startSubworldName!=Dewdrop.Valley+"Start" || planet.startSubworldName==home.startSubworldName ||
           home.subworldFiles.Count!=planet.subworldFiles.Count+4 || home.subworldFiles.Count(r=>r.name.StartsWith(Dewdrop.Valley))!=2 ||
           map.worldPlacements.Skip(1).Where(wp=>wp.world!=Dewdrop.Moon).Where((r,i)=>r.world!=layout.worldPlacements[i+1].world).Any()) throw new Exception("cluster isolation");
        if(home.unknownCellsAllowedSubworlds.Any(f=>f.subworldNames.Any(n=>n.Contains("/sandstone/"))))throw new Exception("old filters");
        var classic=layouts[Dewdrop.ClassicCluster];
        var blocked=new List<string>{Dewdrop.DedicatedFieldsTag};
        foreach(var candidate in new[]{layout,map,large,classic,layout,large}){
            bool expected=candidate==map || candidate==classic;
            if(candidate.HasAnyTags(blocked)!=expected || candidate.clusterTags.Contains(Dewdrop.DedicatedFieldsTag)!=expected)
                throw new Exception("Mixed field lock leaked or missing");
        }
        if(!map.clusterTags.SequenceEqual(layout.clusterTags.Concat(blocked)) ||
           !classic.clusterTags.SequenceEqual(large.clusterTags.Concat(blocked)))throw new Exception("Unrelated mixing tags");
        Console.WriteLine("PASS mixed field lock: both Dewdrop starts, both original starts and return");
        var big=worlds[Dewdrop.ClassicHome];
        if(map.clusterCategory.ToString()!="SpacedOutStyle" || classic.clusterCategory.ToString()!="SpacedOutVanillaStyle")
            throw new Exception("Dewdrop start categories");
        if(planet.nameTables.Single()!="SWAMP" || forest.nameTables.Single()!="FOREST" ||
           worlds[Dewdrop.MoonBase].nameTables.Single()!="MAGMA")throw new Exception("altered vanilla table");
        var titanium=worlds[Dewdrop.Moon];
        if(home.nameTables.Single()!="PUDDING_DEWDROP" || big.nameTables.Single()!=home.nameTables.Single() ||
           titanium.nameTables.Single()!="PUDDING_TITANIUM")throw new Exception("wrong planet roots");
        foreach(var lang in new[]{"en","zh_klei"}){
            SlimeText.Select(lang);
            Dewdrop.Names();
            bool zh=lang=="zh_klei";
            string smallTitle=zh?"小凝露星":"Little Dewdrop";
            string classicTitle=zh?"凝露星（经典）":"Dewdrop (Classic)";
            if(Strings.Get(map.name).String!=smallTitle || Strings.Get(home.name).String!=smallTitle ||
               Strings.Get(classic.name).String!=classicTitle || Strings.Get(big.name).String!=classicTitle ||
               Strings.Get(titanium.name).String!=(zh?"富钛星":"Titanium Asteroid"))
                throw new Exception("menu and world mismatch "+lang);
            var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var namePool in new[]{home.nameTables.Single(),titanium.nameTables.Single()}){
                string text=Strings.Get("STRINGS.NAMEGEN.WORLD.ROOTS."+namePool).String;
                if(!text.EndsWith("\n",StringComparison.Ordinal))throw new Exception("unreachable final root "+namePool);
                var values=text.TrimEnd('\n').Split('\n');
                if(values.Length<2 || values.Any(v=>string.IsNullOrWhiteSpace(v) || v!=v.Trim() ||
                    !used.Add(v) || v.EndsWith("星",StringComparison.Ordinal) || v=="木头"))
                    throw new Exception("invalid or overlapping root "+namePool);
            }
            Console.WriteLine("PASS "+lang+" menu labels, two name pools, "+used.Count+" unique roots and vanilla isolation");
        }
        if(home.asteroidIcon!=Dewdrop.HomeArt || big.asteroidIcon!=Dewdrop.ClassicArt ||
            home.asteroidIcon==big.asteroidIcon || worlds[w].asteroidIcon==home.asteroidIcon)
            throw new Exception("Dewdrop destination icons");
        Console.WriteLine("PASS distinct Dewdrop icons and untouched original");
        if(classic.GetCoordinatePrefix()!="V-SLIME-C" || classic.GetStartWorld()!=Dewdrop.ClassicHome ||
            big.subworldFiles.Count(r=>r.name.StartsWith(Dewdrop.Valley))!=5 ||
            !big.subworldFiles.Any(r=>r.name=="subworlds/oil/OilPockets") ||
            classic.worldPlacements.Skip(1).Where(wp=>wp.world!=Dewdrop.Moon).Where((r,i)=>r.world!=large.worldPlacements[i+1].world).Any() ||
            SlimeField.Mix(classic,0,guarantee) || SlimeField.Home.Any(f=>classic.poiPlacements.Count(r=>r.pois.Contains(f.Prefab))!=1))
            throw new Exception("classic isolation");
        foreach(var world in new[]{big,home}){
            if(world.disableWorldTraits || world.worldTraitRules.Count==0 || world.startSubworldName!=Dewdrop.Valley+"Start")throw new Exception("traits");
            var ids=world.subworldFiles.Select(r=>r.name).ToList();
            foreach(var name in Dewdrop.Replacements){
                if(ids.Count(n=>n==name)!=1 || !world.unknownCellsAllowedSubworlds.Any(f=>f.subworldNames.Contains(name)))throw new Exception("missing placement "+name);
                var area=zones[name];
                if(area.biomes.Count==0 || area.biomes.Any(biome=>!bands.ContainsKey(biome.name)) || area.features.Any(f=>!features.ContainsKey(f.type)))throw new Exception("missing habitat data "+name);
            }
            if(!features[Dewdrop.Drift].internalMobs.Any(m=>m.type==Dewdrop.Cat) ||
               !features[Dewdrop.GlowBed].internalMobs.Any(m=>m.type==Dewdrop.Glowcap) ||
               !features[Dewdrop.OrchardBed].internalMobs.Any(m=>m.type=="DivergentBeetle"))throw new Exception("habitat occupants");
            foreach(var name in Dewdrop.Replacements){
                var area=zones[name];
                bool glow=name==Dewdrop.Grotto;
                string excluded=glow?"Granite":"IgneousRock", expected=glow?Dewdrop.Fluorite:Dewdrop.FrostRock;
                foreach(var biome in area.biomes){
                    var layer=bands[biome.name];
                    int expectedLayers=biome.name.EndsWith("/Shelf")?3:biome.name.EndsWith("/Hollow")?2:1;
                    if(layer.Any(e=>e.content==excluded) || layer.Count(e=>e.content==expected)!=expectedLayers)
                        throw new Exception("unexpected rock in "+biome.name);
                    if(name==Dewdrop.Cold && !layer.Any(e=>e.content=="Granite"))throw new Exception("snow granite lost");
                }
                foreach(var f in area.features){
                    var room=features[f.type];
                    var shell=f.type==Dewdrop.Sump?"Clay":expected;
                    for(int n=0;n<room.borders.Count;n++)
                        if(room.ElementChoiceGroups["RoomBorderChoices"+n].choices.Single().element!=shell)
                            throw new Exception("unexpected shell "+f.type);
                }
            }
            Console.WriteLine("PASS Grotto fluorite, Frosting stone, room borders, snow granite and clay sump");
            Console.WriteLine("PASS 4 habitat placements, beds, cat, beetle and glowcap");
            if(world.unknownCellsAllowedSubworlds.Any(f=>f.subworldNames.Any(n=>n.StartsWith(Dewdrop.Valley) && !ids.Contains(n) || n.Contains("/forest/Forest") || n.EndsWith("/SwampMini"))))throw new Exception("stale filter");
            Console.WriteLine("PASS "+world.filePath+" "+world.worldsize.X+"x"+world.worldsize.Y+" traits and habitat filters");
        }
        if(!bands[Dewdrop.Band].Any(e=>e.content==SlimeField.TinOre) || !bands[b+"/Basic_Dense"].Any(e=>e.content=="Cuprite") ||
            features.Where(q=>q.Key.Contains("/slime/") && q.Key.Contains("MetalVacuumBlob")).Count(q=>q.Value.ElementChoiceGroups.Values.Any(g=>g.choices.Any(x=>x.element==SlimeField.TinOre)))!=2) throw new Exception("tin");
        var stockTraits=(Dictionary<string,WorldTrait>)typeof(SettingsCache).GetField("worldTraits",(BindingFlags)60).GetValue(null);
        foreach(string prefix in new[]{"","expansion1::"}){
            string folder=Path.Combine(root,"../StreamingAssets",prefix==""?"worldgen":"dlc/expansion1/worldgen","traits");
            foreach(var file in Directory.GetFiles(folder,"*.yaml").OrderBy(x=>x)){
                var trait=Read<WorldTrait>(prefix+"traits/"+Path.GetFileNameWithoutExtension(file));
                if(trait.forbiddenDLCIds!=null && trait.forbiddenDLCIds.Contains("EXPANSION1_ID"))continue;
                trait.filePath=prefix+"traits/"+Path.GetFileNameWithoutExtension(file);
                stockTraits.Add(trait.filePath,trait);
            }
        }
        TitaniumMixTests.Run(root,classic,map);
        var satellite=worlds[Dewdrop.Moon];
        foreach(var cluster in new[]{classic,map}){
            CheckMoonOrbit(cluster);
            var orbit=cluster.worldPlacements.Single(wp=>wp.world==Dewdrop.Moon);
            // The destination screen resets mixing on every placement before checking eligibility.
            orbit.UndoWorldMixing();
            if(orbit.buffer!=2 || orbit.allowedRings.min!=3 || orbit.allowedRings.max!=3 || orbit.IsMixingPlacement() || orbit.world!=Dewdrop.Moon ||
                satellite.worldsize.X!=64 || satellite.worldsize.Y!=96 || satellite.worldTemplateRules.Count!=0 || satellite.seasons.Count!=0 ||
                !satellite.subworldFiles.Any(sw=>sw.name==Dewdrop.Crust) || satellite.unknownCellsAllowedSubworlds.Any(f=>f.subworldNames.Any(n=>!satellite.subworldFiles.Any(sw=>sw.name==n))))
                throw new Exception("satellite placement");
        }
        var tiers=new HashSet<string>();
        for(int seed=1;seed<=1000;seed++){
            var trait=SettingsCache.GetRandomTraits(seed,satellite).SingleOrDefault()??"-";
            if(trait!="-" && trait!="traits/MetalRich" && trait!="traits/MetalPoor")throw new Exception("unexpected moon trait "+trait);
            tiers.Add(trait);
        }
        if(tiers.Count!=3)throw new Exception("missing titanium tier");
        Console.WriteLine("PASS moon 64x96 in both clusters, 1000 trait rolls");
        foreach(var world in new[]{big,home}){
            var seen=new HashSet<string>();
            for(int seed=1;seed<=1000;seed++){
                var traits=SettingsCache.GetRandomTraits(seed,world);
                if(traits.Contains("traits/FrozenCore") || traits.Count<2 || traits.Count>4)
                    throw new Exception("trait mismatch "+seed);
                seen.UnionWith(traits);
            }
            Console.WriteLine("PASS "+world.filePath+" 1000 trait rolls: "+string.Join(",",seen));
        }
        int count=0;
        foreach(var zone in zones.Values){
            if(Dewdrop.Replacements.Contains(zone.name))continue;
            bool custom=zone.name.StartsWith(Dewdrop.Valley);
            if(custom && (!zone.features.Any(f=>f.type==Dewdrop.Pool) || zone.biomes.First().name!=Dewdrop.Band)) throw new Exception("ecology");
            foreach(var biome in zone.biomes){
                var entries=biome.tags.Where(t=>t.StartsWith("Pudding")).ToList();
                if(!custom && entries.Count>0)throw new Exception("leak");
                if(!custom)continue;
                if(entries.Count!=3 || entries.Any(t=>fauna.GetMob(t).prefabName!=t) ||
                    Math.Abs(entries.Sum(t=>fauna.GetMob(t).density.min)/fauna.GetMob("Hatch").density.min-5.5)>0.001||
                    Math.Abs(entries.Sum(t=>fauna.GetMob(t).density.max)/fauna.GetMob("Hatch").density.max-5.5)>0.001)throw new Exception("density");
                count++;
            }
        }
        if(count!=15||Dewdrop.Install(layouts,worlds,zones,bands,fauna,features)||layouts.Count!=4)throw new Exception("reload");
        var pool=features[Dewdrop.Pool];
        if(pool.ElementChoiceGroups["RoomBorderChoices1"].choices.Single().element!=Dewdrop.Rock ||
           original.ElementChoiceGroups["RoomBorderChoices1"].choices.Any(o=>o.element==Dewdrop.Rock) ||
           !bands[Dewdrop.Band].Any(e=>e.content==Dewdrop.Rock) || bands[b+"/Basic_Dense"].Any(e=>e.content==Dewdrop.Rock))
            throw new Exception("rock isolation");
        foreach(var pair in original.ElementChoiceGroups.Where(p=>p.Key!="RoomBorderChoices1")){
            var other=pool.ElementChoiceGroups[pair.Key].choices;
            if(other.Count!=pair.Value.choices.Count || other.Where((o,i)=>o.element!=pair.Value.choices[i].element ||
               o.weight!=pair.Value.choices[i].weight || o.overrides?.massOverride!=pair.Value.choices[i].overrides?.massOverride).Any())
              throw new Exception("water or outer bank changed");
        }
        var start=zones[Dewdrop.Valley+"Start"];
        if(start.features.Count(f=>f.type.EndsWith("Lake"))!=3 || start.centralFeature.type!="features/generic/StartLocation")throw new Exception("starter protection");
        var index=new byte[]{3,8,3, 3,5,3, 2,9,2, 255,255,255, 3,4,3};
        var color=new byte[index.Length];
        if(!Dewdrop.Tint(index,color,5,1,0,3,1,19)||!index.SequenceEqual(new byte[]{3,8,3, 19,5,3, 2,9,2, 255,255,255, 3,4,3})||
           !color.SequenceEqual(new byte[]{0,0,0,112,190,174,0,0,0,0,0,0,0,0,0}))throw new Exception("zone filter isolation");
        if(Dewdrop.Tint(index,color,5,1,1,3,1,19))throw new Exception("bounds");
        index[3]=3;
        if(!Dewdrop.Tint(index,color,5,1,0,3,1,-1)||index[3]!=3)throw new Exception("colour fallback");
        Console.WriteLine("PASS background layer, colour filter, zone isolation, fallback");
        Console.WriteLine("PASS gelstone, lake lining, native water, spawn feature");
        Console.WriteLine("PASS Dewdrop: native YAML, 15 biome entries, density, isolation, reload");
    }
}

