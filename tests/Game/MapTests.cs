using System;
using System.IO;
using Path=System.IO.Path;
using System.Linq;
using ProcGen;
using Pudding.Slimes;
using System.Collections.Generic;
using System.Reflection;
#if PUDDING_VALE_LOCAL && PUDDING_LEMON_CULTIVATION
using FruitTile=Pudding.Slimes.LemonPlacement.Tile;
#endif
class MapTests
{
    static string root;

#if PUDDING_VALE_LOCAL && PUDDING_LEMON_CULTIVATION
    static void FruitPlacement()
    {
        void Check(bool ok,string why){if(!ok)throw new Exception("Vale fruit: "+why);}
        const string pod="PuddingPuffpod",tree="PuddingLemonTree";
        foreach(string id in new[]{Dewdrop.Home,Dewdrop.ClassicHome}){
            Check(ValeFruitSpawn.Eligible(true,id) && !ValeFruitSpawn.Eligible(false,id),"starting world");
        }
        Check(!ValeFruitSpawn.Eligible(true,Dewdrop.Moon) && !ValeFruitSpawn.Eligible(true,"worlds/Terra"),"other worlds");
        TemplateClasses.Prefab Item(string id,int x)=>new TemplateClasses.Prefab(id,TemplateClasses.Prefab.Type.Other,x,42,(SimHashes)0);
        var items=new List<TemplateClasses.Prefab>{Item(pod,91),Item(pod,91),Item(pod,64),Item(pod,19),Item(pod,20),
            Item(pod,15),Item(pod,12),Item(pod,9),Item(pod,10),Item(Dewdrop.Palm,74),Item(tree,63),Item(pod+"Seed",87)};
        string Where(int x,int y)=>x>30?Dewdrop.Valley+"Start":x<13?Dewdrop.ClassicSea:Dewdrop.SmallSea;
        Check(ValeFruitSpawn.LimitPuffpods(items,1,Where)==3 && items.Count==9 && items[0].location_x==91 &&
            items.Count(p=>p.id==pod)==7 && items.Any(p=>p.id==tree) && items.Any(p=>p.id==Dewdrop.Palm),"ambient filter");
        var air=ValeFruitSpawn.Terrain(SimHashes.Oxygen,false,1,295.15f);
        var dirt=ValeFruitSpawn.Terrain(SimHashes.Dirt,true,1200,295.15f);
        var rock=ValeFruitSpawn.Terrain(SimHashes.Granite,true,1200,295.15f);
        foreach(var gas in new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide}){
            foreach(float k in new[]{288.15f,308.15f})Check((ValeFruitSpawn.Terrain(gas,false,.15f,k)&FruitTile.Air)!=0,"limits");
            Check((ValeFruitSpawn.Terrain(gas,false,.149f,299f)&FruitTile.Air)==0,"low pressure");
            foreach(float k in new[]{288f,309f})Check((ValeFruitSpawn.Terrain(gas,false,1,k)&FruitTile.Air)==0,"temperature");
        }
        Check(ValeFruitSpawn.Terrain(SimHashes.ChlorineGas,false,1,299)==0,"chlorine");
        Check(ValeFruitSpawn.Terrain(SimHashes.Katairite,true,500,299)==0,"abyssalite");
        Check((ValeFruitSpawn.Terrain(SimHashes.Sand,true,500,299)&FruitTile.Ground)==0,"loose support");
        LemonPlacement Build(int width,int seed,int mode)
        {
            int mid=width/2;
            var m=new LemonPlacement(width,24,mid,9,seed);
            for(int x=1;x<width-1;x++){
                var label=FruitTile.Vale|(Math.Abs(x-mid)<13?FruitTile.Starter:0);
                for(int y=8;y<14;y++)m.tiles[m.Cell(x,y)]=label|(y==8?(mode==2?rock:dirt):air);
                if(mode==1 || mode==2)m.tiles[m.Cell(x,11)]|=FruitTile.Blocked;
                if(mode==3 && x>=mid-42 && x<=mid+42)m.tiles[m.Cell(x,10)]|=FruitTile.Blocked;
                if(mode==4)m.tiles[m.Cell(x,9)]|=FruitTile.Starter;
                if(mode==5 && Math.Abs(mid-x)>11)m.tiles[m.Cell(x,9)]|=FruitTile.Blocked;
            }
            m.Reserve(mid-3,8,4,4);m.Reserve(mid+3,8,4,4);
            m.Reserve(mid+20,8,1,4);
            m.Explore();return m;
        }
        var sites=new HashSet<int>();
        foreach(int width in new[]{160,256})for(int seed=0;seed<64;seed++){
            var a=Build(width,seed,0);var b=Build(width,seed,0);a.Complete();b.Complete();
            int t=a.AddedTree,dx=t%width-width/2;
            Check(t>=0 && a.AddedSeeds.Count==1 && a.AddedTree==b.AddedTree && a.AddedSeeds.SequenceEqual(b.AddedSeeds),"repeatable");
            Check(Math.Abs(dx)>=15 && Math.Abs(dx)<=40 && Math.Abs(dx-20)>2,"tree location");
            int s=a.AddedSeeds[0];Check(s/width==8 && Math.Abs(s%width-t%width)>1,"burial");
            sites.Add(t);
            a.Complete();Check(a.AddedSeeds.Count==1 && a.Trees==1 && a.Seeds==1,"repeat call");
            for(int mode=1;mode<=5;mode++){
                var m=Build(width,seed,mode);m.Complete();
                if(mode==3)Check(m.AddedTree>=0 && Math.Abs(m.AddedTree%width-width/2)>40 && m.Seeds==1,"expanded radius");
                else Check(m.Trees==0 && m.AddedSeeds.Distinct().Count()==2,"two backup seeds");
                if(mode==2)Check(m.AddedSeeds.All(k=>k/width==9),"dry floor backup");
            }
        }
        Check(sites.Count>20,"varied seeds");
        var full=Build(160,1,0);full.Trees=2;full.Seeds=3;full.Complete();
        Check(full.AddedTree<0 && full.AddedSeeds.Count==0,"natural surplus");
        var treeOnly=Build(160,2,0);treeOnly.Trees=1;treeOnly.Complete();
        Check(treeOnly.AddedTree<0 && treeOnly.AddedSeeds.Count==1,"natural tree");
        var seedOnly=Build(160,3,0);seedOnly.Seeds=1;seedOnly.Complete();
        Check(seedOnly.AddedTree>=0 && seedOnly.AddedSeeds.Count==0,"natural seed");
        var blocked=new LemonPlacement(80,40,40,12,1);
        blocked.Explore();blocked.Complete();Check(blocked.Trees+blocked.Seeds==0,"invalid map preserved");
        var wall=new LemonPlacement(72,12,12,4,2);
        for(int x=0;x<72;x++)for(int y=3;y<8;y++)if(x!=15 && x!=9)wall.tiles[wall.Cell(x,y)]=FruitTile.Vale|(y==3?dirt:air);
        wall.Explore();wall.Complete();Check(wall.Trees+wall.Seeds==0,"sealed and isolated");
        // Exercise the actual game spawn list, including a second generation pass over the same placements.
        var live=new ProcGenGame.GameSpawnData();
        live.otherEntities.Add(Item(Dewdrop.Palm,74));
        var m1=Build(160,9,0);
        var claimed=new HashSet<int>();
        for(int x=0;x<78;x++)for(int y=8;y<12;y++)claimed.Add(m1.Cell(x,y));
        ValeFruitSpawn.Place(m1,live,claimed,160);
        Check(m1.AddedTree>=0 && m1.AddedTree%160>80 && m1.AddedSeeds.Count==1 &&
            live.otherEntities.Count==3 && live.otherEntities[0].id==Dewdrop.Palm &&
            live.otherEntities[1].id==tree && live.otherEntities[2].id==LemonRules.Seed &&
            live.otherEntities[2].type==TemplateClasses.Prefab.Type.Other,"real placement list");
        var m2=Build(160,9,0);
        ValeFruitSpawn.Place(m2,live,claimed,160);
        Check(m2.Trees==1 && m2.Seeds==1 && m2.AddedTree<0 && m2.AddedSeeds.Count==0 &&
            live.otherEntities.Count==3,"no duplicate in populated list");
        var barren=Build(160,11,1);
        for(int x=0;x<160;x++)barren.tiles[barren.Cell(x,9)]|=FruitTile.Blocked;
        for(int x=55;x<60;x++)barren.tiles[barren.Cell(x,7)]=FruitTile.Vale|dirt;
        for(int i=0;i<barren.tiles.Length;i++)barren.tiles[i]&=~FruitTile.Reachable;
        barren.Explore();barren.Complete();
        Check(barren.Seeds==2 && barren.AddedSeeds.All(i=>i/160==7),"deep soil fallback");
        Console.WriteLine("PASS orchard: game spawn list, existing items, template reservations, no duplicate insertions, buried fallback");
        Console.WriteLine("PASS orchard: 2 layouts x 64 seeds x 6 terrain cases, stable order, POI, starters, independent seeds, climate, isolated, two sea types");
    }
#endif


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
#if PUDDING_VALE_LOCAL
    static void DewdropCards(){
        var native=new List<string>{"slime","oil","swamp","space","rust","frozen","ocean","radioactive"};
        var regions=new List<string>{Dewdrop.Valley+"Start",Dewdrop.Valley+"MiniWater",Dewdrop.Grotto,
            Dewdrop.Cold,Dewdrop.Orchard,Dewdrop.ClassicSea,Dewdrop.Melt,Dewdrop.Terrace,"subworlds/oil/Oil"};
        var expected=new[]{"puddingvalley","puddingglimmer","puddingfrosting","puddingsulfursea","puddingwasteland","puddingmelt"};
        var old=native.ToArray();var paths=regions.ToArray();
        var classic=DewdropBiomeRows.Display(native,regions);
        if(!classic.SequenceEqual(expected.Concat(old.Skip(1))) || !native.SequenceEqual(old) || !regions.SequenceEqual(paths))
            throw new Exception("Classic biome rows or backing list changed");
        if(!ReferenceEquals(classic,DewdropBiomeRows.Display(classic,regions)))throw new Exception("Repeated expansion");
        var small=DewdropBiomeRows.Display(new List<string>{"space","SLIME","slime"},
            new List<string>{Dewdrop.SmallSea,Dewdrop.Valley,Dewdrop.Terrace,Dewdrop.MeltSmall});
        if(!small.SequenceEqual(new[]{"space","puddingvalley","puddingsulfursea","puddingwasteland","puddingmelt"}))
            throw new Exception("Absent biomes, duplicates or warm wasteland mislabelled as Frosting");
        var overlap=DewdropBiomeRows.Display(new List<string>{"slime","wasteland"},new List<string>{Dewdrop.Orchard});
        if(!overlap.SequenceEqual(new[]{"wasteland"}))throw new Exception("Duplicate wasteland");
        if(DewdropBiomeRows.Display(null,regions)!=null ||
           !DewdropBiomeRows.Display(new List<string>{"slime","oil"},null).SequenceEqual(new[]{"puddingvalley","oil"}))
            throw new Exception("Old biome fallback");
        foreach(string icon in new[]{"Vale","Glimmer","Frosting","SulfurSea","Wasteland"})
            if(!File.Exists(Path.Combine("mod","icons","PuddingBiome"+icon+".png")))throw new Exception("Missing "+icon);
        Console.WriteLine("PASS Dewdrop biome rows: classic, small, actual regions, deduplication, icons and immutable save data");
    }

    static void TitaniumCard(){
        var old=new List<string>{"slime","space"};
        var view=TitaniumBiome.Display(Dewdrop.Moon,old);
        if(!view.SequenceEqual(new[]{"puddingtitanium","space"}) || !old.SequenceEqual(new[]{"slime","space"}))
            throw new Exception("Titanium display or saved list changed");
        foreach(var other in new[]{Dewdrop.Home,Dewdrop.ClassicHome,Dewdrop.MoonBase,"玄钛星",null})
            if(!ReferenceEquals(TitaniumBiome.Display(other,old),old))throw new Exception("Biome leaked to "+other);
        var mixed=new List<string>{"space","SLIME","other",TitaniumBiome.Token};
        if(!TitaniumBiome.Display(Dewdrop.Moon,mixed).SequenceEqual(new[]{"space","puddingtitanium","other"}) ||
            TitaniumBiome.Display(Dewdrop.Moon,null)!=null)throw new Exception("Unexpected list order or missing data");
        if(SlimeBiomeCards.Region(Dewdrop.Cold)!=3 || SlimeBiomeCards.Region(Dewdrop.Orchard)!=5 ||
            SlimeBiomeCards.Region(Dewdrop.Terrace)!=5 || SlimeBiomeCards.Region(Dewdrop.SmallSea)!=4 ||
            SlimeBiomeCards.Region(Dewdrop.ClassicSea)!=4)throw new Exception("Dewdrop biome groups");
        if(TitaniumBiomePage.Resources.Distinct().Count()!=7 ||
            !File.Exists(Path.Combine("mod","icons",TitaniumBiome.Icon+".png")))throw new Exception("Titanium card data");
        foreach(string language in new[]{"zh_klei","en"}){
            SlimeText.Select(language);
            if(TitaniumBiome.Title!=(language=="en"?"Titanium Biome":"富钛生态") ||
                !TitaniumBiome.Description.Contains(language=="en"?"nitrogen":"氮气"))throw new Exception("Titanium translation");
        }
        Console.WriteLine("PASS Titanium card: legacy list, space, other worlds, translations, resources and Dewdrop biome groups");
    }
#endif
    static void Main(string[] args)
    {
        root=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
            var path=System.IO.Path.Combine(root,new AssemblyName(e.Name).Name+".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        try{Materials();Run();
#if PUDDING_VALE_LOCAL && PUDDING_LEMON_CULTIVATION
            FruitPlacement();
#endif
#if PUDDING_VALE_LOCAL
            TitaniumCard();
            DewdropCards();
#endif
        }catch(Exception e){for(;e!=null;e=e.InnerException)Console.WriteLine(e.GetType()+" "+e.Message+" "+e.StackTrace); Environment.ExitCode=1;}
    }
    static void BasinTests(){
        const int w=90,h=62;
        for(int seed=0;seed<128;seed++){
            var random=new Random(seed);
            var tiles=new SulfurBasins.Tile[w*h];
            for(int y=4;y<h-4;y++)for(int x=3;x<w-3;x++){
                if((x>34 && x<52) || (x<14 && y>23 && y<37))continue;
                int r=random.Next(100);
                tiles[x+y*w]=r<12?SulfurBasins.Tile.Water:r<22?SulfurBasins.Tile.Gas:SulfurBasins.Tile.Rock;
            }
            var sizes=new List<int>();
            var swaps=SulfurBasins.Plan((SulfurBasins.Tile[])tiles.Clone(),w,sizes);
            var repeat=SulfurBasins.Plan((SulfurBasins.Tile[])tiles.Clone(),w,new List<int>());
            if(!swaps.SequenceEqual(repeat) || sizes.Count<2 || sizes.Max()<100)throw new Exception("Basin placement "+seed);
            var before=tiles.Count(t=>t==SulfurBasins.Tile.Water);
            var original=Enumerable.Range(0,tiles.Length).ToArray();
            foreach(var move in swaps){
                int a=move.a,b=move.b;
                if(tiles[a]==SulfurBasins.Tile.Locked || tiles[b]==SulfurBasins.Tile.Locked)
                    throw new Exception("Overwrote protected terrain");
                var t=tiles[a];tiles[a]=tiles[b];tiles[b]=t;
                int i=original[a];original[a]=original[b];original[b]=i;
            }
            if(original.Distinct().Count()!=tiles.Length || before!=tiles.Count(t=>t==SulfurBasins.Tile.Water))
                throw new Exception("Basin mass or cell loss");
        }
        var empty=new SulfurBasins.Tile[w*h];
        if(SulfurBasins.Plan(empty,w,new List<int>()).Count!=0)throw new Exception("Empty sea");
        Console.WriteLine("PASS classic sulfur basins: 128 deterministic layouts, protected cells, water and permutation");
    }
    static void Materials(){
        BasinTests();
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
    static void CheckSea(ProcGen.World home,ProcGen.World parent,string original,string sea,
        Dictionary<string,SubWorld> zones,Dictionary<string,ElementBandConfiguration> bands,
        Dictionary<string,FeatureSettings> features,MobSettings fauna)
    {
        void Require(bool pass,string note){if(!pass)throw new Exception(sea+" "+note);}
        bool Jungle(string n)=>n==Dewdrop.SmallJungle || n==Dewdrop.ClassicJungle;
        var stock=parent.subworldFiles.Single(x=>x.name==original);
        var target=home.subworldFiles.Single(x=>x.name==sea);
        Require(target.minCount==5 && target.minCount==stock.minCount && target.maxCount==stock.maxCount &&
                target.weight==stock.weight && !home.subworldFiles.Any(x=>Jungle(x.name)) &&
                !parent.subworldFiles.Any(x=>Dewdrop.IsSea(x.name)),"source weights");
        Func<ProcGen.World,string,int[]> slots=(w,id)=>w.unknownCellsAllowedSubworlds.Select((f,i)=>
            f.subworldNames!=null && f.subworldNames.Contains(id)?i:-1).Where(i=>i>=0).ToArray();
        Require(slots(home,sea).Length==(sea==Dewdrop.SmallSea?1:3) && slots(home,sea).SequenceEqual(slots(parent,original)),
                "distance filters");
        var z=zones[sea];var native=zones[original];
        Require(z.nameKey.Contains("SULFUR_SEA") && z.zoneType==SubWorld.ZoneType.Ocean &&
                z.biomeNoise=="noise/subworldOcean" && File.Exists(Path.Combine(root,"../StreamingAssets/worldgen",z.biomeNoise+".yaml")) &&
                native.zoneType==SubWorld.ZoneType.ToxicJungle && native.biomeNoise=="noise/subworldJungle" &&
                z.tags.Contains("IgnoreCaveOverride"),"ocean background and terrain noise");
        Require(native.biomes.All(b=>b.name.StartsWith("biomes/Jungle/")) &&
                native.centralFeature.type=="features/jungle/SmallRoom" && native.features.Count==3,"stock isolation");
        var filters=home.unknownCellsAllowedSubworlds.Concat(home.worldTemplateRules.SelectMany(r=>r.allowedCellsFilter))
            .Concat(home.modifyLayoutTags.SelectMany(r=>r.allowedCellsFilter)).Concat(z.subworldTemplateRules.SelectMany(r=>r.allowedCellsFilter));
        Require(!filters.Any(f=>f.subworldNames!=null && f.subworldNames.Any(Jungle) ||
            f.zoneTypes!=null && f.zoneTypes.Contains(SubWorld.ZoneType.ToxicJungle)),"stale zone or implicit filter");
        var paths=home.subworldFiles.Select(p=>p.name).Concat(home.worldTemplateRules.SelectMany(r=>r.names))
            .Concat(z.subworldTemplateRules.SelectMany(r=>r.names)).Concat(z.features.Select(f=>f.type))
            .Concat(z.biomes.Select(b=>b.name));
        Require(!paths.Any(s=>s.IndexOf("/jungle/",StringComparison.OrdinalIgnoreCase)>=0),"jungle reference");
        var jungleLife=new HashSet<string>(native.biomes.SelectMany(b=>b.tags));
        var jungleGas=new HashSet<SimHashes>{SimHashes.ChlorineGas,SimHashes.Hydrogen};
        Require(!z.biomes.SelectMany(b=>b.tags).Any(jungleLife.Contains) &&
            !z.features.SelectMany(f=>features[f.type].internalMobs).Any(m=>jungleLife.Contains(m.type)),"jungle wildlife");
        Require(features[Dewdrop.Shoal].GetWeightedSimHashAtChoice("RoomCenterElements",.85f).element==Dewdrop.SeaWater,
            "shoal instead of chlorine cavern");
        Require(z.subworldTemplateRules.Any() && z.subworldTemplateRules.All(r=>r.names.Count>=3 &&
            r.allowedCellsFilter.Any(f=>f.subworldNames.Contains(sea))) &&
            native.subworldTemplateRules.All(r=>r.names.Count==7 && r.allowedCellsFilter.Any(f=>f.subworldNames.Contains(original))),"ruins");
        TemplateContainer LoadSite(string name,bool local){
            var folder=local?"mod/templates":Path.Combine(root,"../StreamingAssets",
                name.StartsWith("expansion1::")?"dlc/expansion1/templates":"templates");
            var handle=new Klei.FileHandle{full_path=Path.Combine(folder,name.Replace("expansion1::","")+".yaml")};
            if(!KYaml.LoadFile<TemplateContainer>(handle,out var t,(key,error)=>{throw error;}))
                throw new Exception("failed to load "+name);
            t.ApplyVYamlDefaults();
            Require(!t.cells.Any(c=>jungleGas.Contains(c.element)) &&
                (t.otherEntities==null || !t.otherEntities.Any(e=>jungleLife.Contains(e.id))),"jungle stamp "+name);
            return t;
        }
        var props=new HashSet<string>();
        foreach(var template in z.subworldTemplateRules.SelectMany(r=>r.names)){
            var ruin=LoadSite(template,false);
            if(ruin.otherEntities!=null)foreach(var item in ruin.otherEntities)props.Add(item.id);
        }
        Require(new[]{"GeneShuffler","SetLocker","VendingMachine"}.All(props.Contains),"coastal ruins");
        var coastal=home.worldTemplateRules.Single(r=>r.names.Contains(Dewdrop.Spring));
        Require(coastal.listRule==ProcGen.World.TemplateSpawnRules.ListRule.GuaranteeOne &&
            coastal.times==1 && coastal.names.Count==1 && !coastal.allowDuplicates && !coastal.allowNearStart &&
            coastal.allowedCellsFilter.Single().subworldNames.SequenceEqual(new[]{sea}) &&
            !parent.worldTemplateRules.Any(r=>r.names.Contains(Dewdrop.Spring)),"one sulfur spring per starting world");
        Require(z.biomes.Single(b=>b.tags.Contains(Dewdrop.Palm))==z.biomes[1] &&
            fauna.GetMob(Dewdrop.Palm).width==3 && fauna.GetMob(Dewdrop.Palm).height==4 &&
            !native.biomes.Any(b=>b.tags.Contains(Dewdrop.Palm)),"coastal palm");
        var vents=home.worldTemplateRules.Where(r=>r.names.Any(n=>n.StartsWith(Dewdrop.SeaVent))).ToArray();
        var originalVents=parent.worldTemplateRules.Where(r=>r.names.Any(n=>n.Contains("poi/jungle/geyser_"))).ToArray();
        Require(vents.Length==2 && originalVents.Length==2 &&
                vents.All(r=>r.allowedCellsFilter.Single().subworldNames.SequenceEqual(new[]{sea}) &&
                    r.allowedCellsFilter.Single().zoneTypes.Count==0) &&
                vents.Select(v=>v.listRule).SequenceEqual(originalVents.Select(v=>v.listRule)) &&
                vents.Select(v=>v.priority).SequenceEqual(originalVents.Select(v=>v.priority)) &&
                vents.Select(v=>v.times).SequenceEqual(originalVents.Select(v=>v.times)),"vent slots");
        Require(vents[0].names.SequenceEqual(new[]{Dewdrop.SeaVent+"steam"}) &&
            vents[1].names.SequenceEqual(new[]{Dewdrop.SeaVent+(sea==Dewdrop.SmallSea?"hot_hydrogen":"methane"),
                Dewdrop.SeaVent+"chlorine_gas"}),"vent types and order");
        foreach(var name in vents.SelectMany(r=>r.names)){
            var t=LoadSite(name,true);
            var v=t.otherEntities.Single();
            var pad=t.cells.ToDictionary(c=>(c.location_x,c.location_y));
            var fill=name==Dewdrop.SeaVent+"steam"?SimHashes.CarbonDioxide:SimHashes.IgneousRock;
            Require(v.id=="GeyserGeneric_"+name.Substring(Dewdrop.SeaVent.Length) &&
                t.cells.Count(c=>c.element==(SimHashes)Hash.SDBMLower(Dewdrop.SeaWater))==3 &&
                Enumerable.Range(-1,4).All(dx=>pad[(v.location_x+dx,v.location_y-1)].element==SimHashes.Unobtanium) &&
                Enumerable.Range(0,2).All(dx=>Enumerable.Range(0,4).All(dy=>
                    pad[(v.location_x+dx,v.location_y+dy)].element==fill)), "vent base or cap "+name);
            foreach(var c in t.cells.Where(c=>c.element==SimHashes.CarbonDioxide || c.element==(SimHashes)Hash.SDBMLower(Dewdrop.SeaWater)))
                Require(pad.ContainsKey((c.location_x-1,c.location_y)) && pad.ContainsKey((c.location_x+1,c.location_y)) &&
                    pad.ContainsKey((c.location_x,c.location_y+1)) && pad.ContainsKey((c.location_x,c.location_y-1)),"unsealed "+name);
        }
        if(sea==Dewdrop.ClassicSea){
            var salt=home.worldTemplateRules.Single(r=>r.names.Contains("poi/poi_ocean_geyser_saltwater"));
            Require(salt.allowedCellsFilter.First().zoneTypes.Contains(SubWorld.ZoneType.Ocean) &&
                salt.allowedCellsFilter.Last().command==ProcGen.World.AllowedCellsFilter.Command.ExceptWith &&
                salt.allowedCellsFilter.Last().subworldNames.SequenceEqual(new[]{sea}),"ordinary ocean salt spring isolation");
        }
        Console.WriteLine("PASS "+sea+" ocean noise and zone, four ruins, open steam and sealed gas vents, no jungle tags, terrain, gas or residents");
        Require(home.worldTemplateRules.Any(r=>r.names.Any(n=>n.Contains("poi/warp/")) &&
                r.allowedCellsFilter.Any(f=>f.zoneTypes!=null && f.zoneTypes.Contains(z.zoneType))),"warp filter");
        Require(z.centralFeature.type==Dewdrop.Lagoon && z.features.All(x=>features.ContainsKey(x.type)) &&
            z.biomes.Select(x=>x.weight).SequenceEqual(new[]{5f,3f,2f}),"feature dependencies");
        var pool=features[Dewdrop.Lagoon];
        var water=pool.GetWeightedSimHashAtChoice("RoomCenterElements",.95f);
        Require(water.element==Dewdrop.SeaWater && water.overrides.massOverride==1150f &&
            pool.GetWeightedSimHashAtChoice("RoomCenterElements",.05f).element=="CarbonDioxide" &&
            pool.ElementChoiceGroups["RoomBorderChoices0"].choices.All(x=>x.element=="SedimentaryRock"),"lagoon water or seal");
        Require(z.biomes.All(b=>b.tags.All(fauna.HasMob) && !b.tags.Contains("PuddingLemonTree") &&
            bands.ContainsKey(b.name) && Math.Abs(bands[b.name].Last().maxValue-1f)<1e-5f),"tags and bands");
#if PUDDING_VALE_LOCAL
        Require(z.biomes[1].tags.Contains("PuddingPuffpod") &&
            features[Dewdrop.ReedBank].internalMobs.Any(m=>m.type=="PuddingPuffpod"),"puffpod shore");
#endif
        float min=0,span=0;Dewdrop.Climate(sea,ref min,ref span);
        Require(min==297.15f && span==9f,"climate");
        var strata=z.biomes.SelectMany(b=>bands[b.name]).ToArray();
        var elements=new HashSet<string>(Enum.GetNames(typeof(SimHashes)));
        elements.Add(Dewdrop.SeaWater);
        foreach(var name in strata.Select(a=>a.content).Concat(z.features.SelectMany(f=>
                features[f.type].ElementChoiceGroups.Values.SelectMany(g=>g.choices.Select(c=>c.element)))))
            Require(elements.Contains(name) && name!="Hydrogen" && name!="ChlorineGas","unexpected sea element "+name);
        foreach(var room in z.features.Select(f=>features[f.type]))
            Require(room.internalMobs.All(m=>fauna.HasMob(m.type)),"unknown feature occupant");
        Require(z.tags.SequenceEqual(native.tags) && z.biomes.All(b=>!native.biomes.Any(n=>b.name==n.name)) &&
                !native.subworldTemplateRules.Any(r=>r.allowedCellsFilter.Any(f=>f.subworldNames.Contains(sea))),
                "native isolation and retained subworld tags");
        Require(strata.Single(a=>a.content==Dewdrop.SeaWater).overrides.massOverride==1150f,"background seawater");
        foreach(string resource in new[]{"IronOre","Phosphorite","Carbon","Sulfur","Algae","BleachStone","DirtyWater"})
            Require(strata.Any(e=>e.content==resource),"missing "+resource);
        // Exercise actual weighted bands and the horizontal-slice lookup, not a full Unity render.
        var samples=new int[3];int brine=0;
        int offset=sea==Dewdrop.SmallSea?0:10000;
        for(int seed=0;seed<256;seed++){
            var rng=new SeededRandom(seed+offset);
            int filled=0;
            for(int j=0;j<64;j++){
                float roll=rng.RandomRange(0,10000)*.001f;
                int pick=0;
                while(pick<2 && roll>=z.biomes[pick].weight)roll-=z.biomes[pick++].weight;
                samples[pick]++;
                var band=bands[z.biomes[pick].name];
                float value=rng.RandomRange(0,10000)*.0001f;
                if(band.First(e=>e.maxValue>=value).content==Dewdrop.SeaWater)brine++;
            }
            int height=rng.RandomRange(9,20);
            for(int y=0;y<height;y++)
                if(pool.GetWeightedSimHashAtChoice("RoomCenterElements",(y+.5f)/height).element==Dewdrop.SeaWater)filled++;
            Require(filled>=height*.60f && filled<=height*.76f,"water depth at seed "+seed);
        }
        Require(brine>2100 && brine<3100 && samples.All(n=>n>2000),"band coverage");
        Console.WriteLine("PASS "+sea+" 256 seeded samples, basin/shore/ridge="+string.Join("/",samples)+
            ", brine="+brine+"/16384, five-site minimum, geysers, warp, ruins and unmodified native world");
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
        var originalSmallWelcome=layout.welcomeMessage;
        var originalClassicWelcome=large.welcomeMessage;
        layouts.Add(Dewdrop.ClassicBase,large);
        var forest=Read<ProcGen.World>(large.GetStartWorld());
        worlds.Add(large.GetStartWorld(),forest);
        foreach(var zone in Read<ProcGen.World>("expansion1::worlds/TerraMoonlet").subworldFiles.Where(s=>s.name.Contains("/sandstone/")))
        {
            zones[zone.name]=Read<SubWorld>(zone.name);
            zones[zone.name].name=zone.name;
        }
        worlds.Add(Dewdrop.MoonBase,Read<ProcGen.World>(Dewdrop.MoonBase));
        foreach(string id in Dewdrop.Sources.Concat(new[]{Dewdrop.SmallJungle,Dewdrop.ClassicJungle,Dewdrop.CrustBase,"subworlds/magma/Bottom","expansion1::subworlds/magma/BottomSmall"})){zones[id]=Read<SubWorld>(id);zones[id].name=id;}
        foreach(string id in new[]{Dewdrop.SmallJungle,Dewdrop.ClassicJungle})
            zones[id].EnforceTemplateSpawnRuleSelfConsistency();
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
        var names=new[]{"PuddingGelstone Water PuddingTinOre","PuddingFluorite Granite SlimeMold","MoltenIron PuddingMoltenTin Magma","PuddingTitaniumOre PuddingNitrogen Katairite","PuddingGelstone PuddingFluorite PuddingTinOre PuddingTitaniumOre PuddingNitrogen PuddingSulfurSeawater"};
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
        var sea=(SimHashes)Hash.SDBMLower("PuddingSulfurSeawater");
        var mixedOre=configs.Single(x=>x.id==SlimeField.Mixed.Prefab).poiType.harvestableElements;
        if(mixedOre[sea]!=2f || !SlimeField.Mixed.weight.SequenceEqual(new[]{2.4f,1.6f,1.6f,.8f,1.6f,2f}) ||
           SlimeField.Home.Any(f=>f.Resources().ContainsKey(sea)))throw new Exception("mixed field seawater weights");
        Console.WriteLine("PASS native POI registration and 20% Sulfurous Seawater in mixed field only");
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
        if(layout.welcomeMessage!=originalSmallWelcome || large.welcomeMessage!=originalClassicWelcome ||
           map.welcomeMessage==classic.welcomeMessage || map.welcomeMessage==originalSmallWelcome ||
           classic.welcomeMessage==originalClassicWelcome)throw new Exception("Dewdrop welcome message isolation");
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
        CheckSea(home,planet,Dewdrop.SmallJungle,Dewdrop.SmallSea,zones,bands,features,fauna);
        CheckSea(big,forest,Dewdrop.ClassicJungle,Dewdrop.ClassicSea,zones,bands,features,fauna);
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
            // Same cluster property and lookup used by WattsonMessage.OnPrefabInit.
            foreach(var scenario in new[]{map,classic}){
                if(!Strings.TryGet(scenario.welcomeMessage,out var body))
                    throw new Exception("Missing welcome message "+scenario.filePath);
                string marker=scenario==map?(zh?"小凝露星":"Little Dewdrop"):(zh?"巨型化石":"giant fossil");
                string closing=scenario==map?(zh?"精打细算":"make every gram count"):(zh?"默默删掉":"quietly crossed out");
                var paragraphs=body.String.Split(new[]{"\n\n"},StringSplitOptions.None);
                if(!body.String.Contains(marker) || paragraphs.Length!=2 || paragraphs.Any(string.IsNullOrWhiteSpace) ||
                   !paragraphs[1].Contains(closing) || body.String.Contains("重新重建"))
                    throw new Exception("Invalid "+lang+" welcome message "+scenario.filePath);
            }
            Console.WriteLine("PASS "+lang+" welcome messages, classic and Spaced Out, original clusters preserved");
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
#if PUDDING_VALE_LOCAL
        var folders=satellite.subworldFiles.Select(file=>file.name.Split('/').Reverse().Skip(1).First()).Distinct().ToList();
        if(!folders.Contains("slime") || !TitaniumBiome.Display(satellite.filePath,folders).OrderBy(s=>s)
            .SequenceEqual(new[]{"puddingtitanium","space"}))throw new Exception("Titanium subworld names");
#endif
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
            if(Dewdrop.IsSea(zone.name) || Dewdrop.Replacements.Contains(zone.name))continue;
            bool custom=zone.name.StartsWith(Dewdrop.Valley);
            if(custom && (!zone.features.Any(f=>f.type==Dewdrop.Pool) || zone.biomes.First().name!=Dewdrop.Band)) throw new Exception("ecology");
            foreach(var biome in zone.biomes){
                var entries=biome.tags.Where(t=>t.StartsWith("Pudding")).ToList();
                if(!custom && entries.Count>0)throw new Exception("leak");
                if(!custom)continue;
                bool nearPod=zone.name==Dewdrop.Valley+"Start";
                bool main=biome==zone.biomes.First();
                var slimes=entries.Where(k=>k.EndsWith("Slime")).ToArray();
                string[] types=nearPod?new[]{"Blue","Verdant"}:new[]{"Blue","Verdant","Mossy"};
                if(slimes.Length!=types.Length || types.Any(k=>!slimes.Contains("Pudding"+k+"Slime")))
                    throw new Exception("wrong residents: "+zone.name);
                foreach(var k in slimes) {
                    var m=fauna.GetMob(k);
                    float rate=k=="PuddingBlueSlime"?3f:k=="PuddingVerdantSlime"?1.5f:1f;
                    if(m.prefabName!=k || Math.Abs(m.density.min-.015f*rate)>.00001f ||
                        Math.Abs(m.density.max-.02f*rate)>.00001f)throw new Exception("slime density "+k);
                }
                if(biome.tags.Any(k=>k=="Hatch" || k=="HatchBuried" ||
                    (fauna.HasMob(k) && fauna.GetMob(k).prefabName=="Hatch")))throw new Exception("Vale Hatch");
                if(!biome.tags.Contains("LightBug") || biome.tags.Contains("BasicSingleHarvestPlant") ||
                    !entries.Contains("PuddingVale_BasicSingleHarvestPlant"))throw new Exception("Vale plants");
                var meal=fauna.GetMob("PuddingVale_BasicSingleHarvestPlant");
                if(meal.prefabName!="BasicSingleHarvestPlant" || Math.Abs(meal.density.min-.08f)>.00001f ||
                    Math.Abs(meal.density.max-.125f)>.00001f)throw new Exception("mealwood density");
                if(nearPod && entries.Contains("PuddingLemonTree"))throw new Exception("starter tree");
#if PUDDING_VALE_LOCAL
                if(entries.Contains("PuddingLemonTree")!=(!nearPod && main) ||
                    entries.Contains("PuddingPuffpod") || entries.Contains("PuddingPuffpodSeed"))throw new Exception("Vale lemons only, no Puffpod");
                foreach(string id in new[]{"PrickleFlower","PrickleGrass","PrickleFlowerSeed","PrickleGrassSeed",
                    "BasicForagePlant","BasicForagePlantPlanted"}){
                    bool expect=id=="PrickleGrass" || id=="PrickleGrassSeed" ? main :
                        id=="PrickleFlowerSeed" ? main || nearPod : true;
                    string key="PuddingVale_"+id;
                    if(entries.Contains(key)!=expect || biome.tags.Contains(id))throw new Exception("Vale replacement "+id);
                    if(!expect)continue;
                    var actual=fauna.GetMob(key);
                    var originalMob=fauna.GetMob(id);
                    if(actual.prefabName!=ValeRules.Replacement(id,true,true,true) ||
                        actual.density.min!=originalMob.density.min || actual.density.max!=originalMob.density.max)
                        throw new Exception("wrong plant or seed "+id);
                }
#endif
                count++;
            }
        }
        if(count!=15||Dewdrop.Install(layouts,worlds,zones,bands,fauna,features)||layouts.Count!=4)throw new Exception("reload");
        worlds.Add(Dewdrop.MetalSource,Read<ProcGen.World>(Dewdrop.MetalSource));
        worlds.Add(Dewdrop.OilSource,Read<ProcGen.World>(Dewdrop.OilSource));
        Dewdrop.InstallEscape(layouts,worlds);
        Dewdrop.InstallEscape(layouts,worlds);
        var escape=layouts[Dewdrop.EscapeCluster];
        var remnant=worlds[Dewdrop.Wreck];
        var refuge=escape.worldPlacements.Single(p=>p.world==Dewdrop.Refuge);
        if(layouts.Count!=5 || escape.GetCoordinatePrefix()!="TIREM-C" ||
            escape.clusterCategory!=ClusterLayout.ClusterCategory.Special || escape.difficulty!=5 ||
            escape.GetStartWorld()!=Dewdrop.Wreck || remnant.worldsize.x!=128 || remnant.worldsize.y!=192 ||
            remnant.startingBaseTemplate!=Dewdrop.ValeBase || refuge.allowedRings.min!=3 || refuge.allowedRings.max!=3 ||
            escape.worldPlacements.Any(p=>p.world==Dewdrop.Moon) || TitaniumMix.CanAdd(escape) ||
            worlds[Dewdrop.Home].startingBaseTemplate!=Dewdrop.ValeBase || !map.worldPlacements.Any(p=>p.world==Dewdrop.Moon))
            throw new Exception("Remnant cluster or original map changed");
        foreach(string id in new[]{Dewdrop.Refuge,Dewdrop.EscapeOil})
            if(!String.IsNullOrEmpty(worlds[id].startingBaseTemplate) ||
               worlds[id].worldTemplateRules.Any(r=>r.names.Any(n=>n.Contains("/warp/"))))
                throw new Exception("unwanted second start/warp on "+id);
        var landing=worlds[Dewdrop.Refuge];
        var ridge=worlds[Dewdrop.EscapeOil];
        if(landing.asteroidIcon!="pudding_dewdrop_shard_kanim" || ridge.asteroidIcon!="pudding_frost_ridge_kanim" ||
           landing.name!=Dewdrop.DestinationTitle(Dewdrop.Refuge) || ridge.name!=Dewdrop.DestinationTitle(Dewdrop.EscapeOil) ||
           home.asteroidIcon!=Dewdrop.HomeArt || big.asteroidIcon!=Dewdrop.ClassicArt ||
           worlds[Dewdrop.OilSource].asteroidIcon==ridge.asteroidIcon ||
           new[]{Dewdrop.Home,Dewdrop.ClassicHome,Dewdrop.Moon,Dewdrop.OilSource,Dewdrop.Wreck,null}.Any(k=>Dewdrop.DestinationTitle(k)!=null))
            throw new Exception("Remnant destinations leaked into other asteroids");
        foreach(var language in new[]{"en","zh_klei"}){
            SlimeText.Select(language);
            Dewdrop.Names();
            bool zh=language=="zh_klei";
            string shard=zh?"凝露星碎片":"Dewdrop Shard",frost=zh?"霜脊星":"Frost Ridge";
            if(!Strings.TryGet(landing.name,out var titleA) || titleA.String!=shard ||
               !Strings.TryGet(ridge.name,out var titleB) || titleB.String!=frost ||
               !Strings.TryGet(escape.welcomeMessage,out var opening) ||
               !opening.String.Contains(shard) || !opening.String.Contains(frost) ||
               !Strings.TryGet(home.name,out var homeTitle) || homeTitle.String!=(zh?"小凝露星":"Little Dewdrop"))
                throw new Exception("Remnant localized asteroid names "+language);
        }
        Console.WriteLine("PASS distinct destination art, localized EN/ZH names and unchanged original maps");
        var inner=escape.worldPlacements.Take(3).Select(p=>p.world);
        if(!inner.SequenceEqual(new[]{Dewdrop.Wreck,Dewdrop.Refuge,Dewdrop.EscapeOil}) ||
           escape.worldPlacements[2].allowedRings.min!=4 || escape.worldPlacements[2].allowedRings.max!=4 ||
           escape.worldPlacements.Any(p=>p.world==Dewdrop.MetalSource || p.world==Dewdrop.OilSource) ||
           !escape.worldPlacements.Skip(3).Select(p=>p.world).SequenceEqual(layout.worldPlacements.Skip(3).Select(p=>p.world)))
            throw new Exception("Remnant route or outer worlds changed");
        foreach(var target in new[]{landing,ridge}){
            var allowed=new HashSet<string>(target==landing?
                new[]{"subworlds/space/Space",Dewdrop.Valley+"Start",Dewdrop.Valley+"Mini",Dewdrop.SmallSea,Dewdrop.MeltSmall}:
                new[]{"subworlds/space/Space",Dewdrop.Cold,Dewdrop.OilFields,Dewdrop.Wells,Dewdrop.Rad,Dewdrop.Uranium});
            if(target.worldsize.x!=128 || target.worldsize.y!=192 || target.disableWorldTraits ||
               target.worldTraitRules.Count!=1 || target.subworldMixingRules.Count!=0 ||
               !allowed.SetEquals(target.subworldFiles.Select(r=>r.name)) ||
               target.unknownCellsAllowedSubworlds.Any(f=>f.subworldNames.Any(n=>!allowed.Contains(n))))
                throw new Exception("Remote biome whitelist failed for "+target.filePath);
        }
        foreach(var target in new[]{remnant,landing,ridge}){
            var eligible=stockTraits.Values.Where(target.IsValidTrait).Select(t=>t.filePath).ToList();
            if(eligible.Count!=2 || !eligible.All(Dewdrop.MetalTrait))throw new Exception("Only MetalRich and MetalPoor expected");
            var rolled=new HashSet<string>();
            for(int seed=1;seed<=4096;seed++){
                var picks=SettingsCache.GetRandomTraits(seed,target);
                if(picks.Count!=1 || picks.Any(t=>!eligible.Contains(t)) ||
                   (picks.Contains("traits/MetalRich") && picks.Contains("traits/MetalPoor")))
                    throw new Exception("Unsafe roll "+target.filePath+" "+seed);
                rolled.UnionWith(picks);
            }
            if(!rolled.SetEquals(eligible))throw new Exception("unreachable trait");
            Console.WriteLine("PASS 4096 trait rolls "+target.filePath+" count="+rolled.Count);
        }
        var springRule=landing.worldTemplateRules.Single();
        var oilRule=ridge.worldTemplateRules.Single();
        if(springRule.names.Single()!=Dewdrop.Spring ||
           springRule.listRule!=ProcGen.World.TemplateSpawnRules.ListRule.GuaranteeOne ||
           !springRule.allowedCellsFilter.Single().subworldNames.SequenceEqual(new[]{Dewdrop.SmallSea}) ||
           oilRule.listRule!=ProcGen.World.TemplateSpawnRules.ListRule.GuaranteeSomeTryMore || oilRule.someCount!=2 ||
           oilRule.names.Count!=8 || oilRule.names.Any(n=>!n.StartsWith("poi/oil/small_oilpockets_geyser_")) ||
           home.worldsize.x!=160 || home.worldsize.y!=274 || !home.subworldFiles.Any(f=>f.name==Dewdrop.Grotto) ||
           !worlds[Dewdrop.OilSource].startingBaseTemplate.Contains("warpworld") ||
           !worlds[Dewdrop.MetalSource].subworldFiles.Any(f=>f.name==Dewdrop.Uranium))
            throw new Exception("Remnant resource or source-world guard failed");
        Console.WriteLine("PASS Titanium Remnant: Lab 5, Dewdrop Shard ring 3, Frost Ridge ring 4, exact biome lists, spring and oil rules, unchanged outer worlds");
        var nativeMeal=fauna.GetMob("BasicSingleHarvestPlant");
        if(Math.Abs(nativeMeal.density.min-.16f)>.00001f || Math.Abs(nativeMeal.density.max-.25f)>.00001f ||
            !fauna.HasMob("Hatch") || !fauna.HasMob("HatchBuried") ||
            !zones["expansion1::subworlds/sandstone/SandstoneStart"].biomes.First().tags.Contains("Hatch"))
            throw new Exception("native ecology changed");
        if(home.startingBaseTemplate!=Dewdrop.ValeBase || big.startingBaseTemplate!=Dewdrop.ClassicValeBase ||
           planet.startingBaseTemplate!="expansion1::bases/swampBase" || forest.startingBaseTemplate!="bases/forestBase")
            throw new Exception("pod template leaked");
        var coast=new Klei.FileHandle{full_path=Path.Combine("mod","templates",Dewdrop.Spring+".yaml")};
        if(!KYaml.LoadFile<TemplateContainer>(coast,out var site,(key,error)=>{throw error;}))
            throw new Exception("missing sulfur spring");
        site.ApplyVYamlDefaults();
        var vent=site.otherEntities.Single(x=>x.id=="GeyserGeneric_"+Dewdrop.SpringId);
        var palm=site.otherEntities.Single(x=>x.id==Dewdrop.Palm);
        var pad=site.cells.ToDictionary(c=>(c.location_x,c.location_y));
        if(site.otherEntities.Count!=2 || palm.amounts.Single(a=>a.id=="Maturity").value!=16 ||
            pad[(palm.location_x,palm.location_y-1)].element!=SimHashes.Sand ||
            !Enumerable.Range(-1,4).All(dx=>pad[(vent.location_x+dx,vent.location_y-1)].element==SimHashes.Unobtanium &&
                Enumerable.Range(0,2).All(dy=>pad[(vent.location_x+dx,vent.location_y+dy)].element==SimHashes.IgneousRock)) ||
            !Enumerable.Range(-1,3).All(dx=>Enumerable.Range(0,4).All(dy=>
                pad[(palm.location_x+dx,palm.location_y+dy)].element==SimHashes.Oxygen)))
            throw new Exception("spring cap, platform or palm clearance");
        Console.WriteLine("PASS spring: 4x2 capped geyser, four neutronium tiles, 3x4 ripe coconut tree");
        foreach(string path in new[]{Dewdrop.ValeBase,Dewdrop.ClassicValeBase}){
            // Same SimHashes formatter as TemplateCache. It also understands custom element names.
            var handle=new Klei.FileHandle{full_path=Path.Combine("mod","templates",path+".yaml")};
            if(!KYaml.LoadFile<TemplateContainer>(handle,out var pod,(key,error)=>{throw error;}))
                throw new Exception("could not load "+path);
            pod.ApplyVYamlDefaults();
            var rock=(SimHashes)Hash.SDBMLower(Dewdrop.Rock);
            var soil=Pudding.Slimes.Chemistry.ValeSoil.SoilHash;
            var head=pod.buildings.Single(x=>x.id=="Headquarters");
            var starter=pod.otherEntities.Single(x=>x.id=="PuddingBlueSlime");
            var tiles=pod.buildings.Where(x=>x.id=="Tile").OrderBy(x=>x.location_x).ToList();
            if(pod.cells.Count!=141 || pod.cells.Select(c=>(c.location_x,c.location_y)).Distinct().Count()!=pod.cells.Count ||
                pod.buildings.Count!=10 || (pod.pickupables!=null && pod.pickupables.Count!=0) ||
                head.location_x!=0 || head.location_y!=0 ||
                pod.buildings.Single(x=>x.id=="RationBox").storage.Single(x=>x.id=="FieldRation").units!=20 ||
                pod.otherEntities.Count!=2 ||
                !pod.otherEntities.Any(x=>x.id==(path==Dewdrop.ValeBase?"SwampVista":"ForestVista")))
                throw new Exception("wetland start "+path);
            if(tiles.Count!=8 || tiles.Where((t,i)=>t.location_x!=i-3 || t.location_y!=-1 || t.element!=rock).Any() ||
                tiles.Any(t=>!pod.cells.Any(c=>c.location_x==t.location_x && c.location_y==t.location_y && c.element==rock)) ||
                pod.cells.Count(c=>c.element==soil)!=5 ||
                pod.cells.Any(c=>c.element==SimHashes.IgneousRock) || pod.buildings.Any(t=>t.element==SimHashes.IgneousRock))
                throw new Exception("wetland material "+path);
            if(starter.type!=TemplateClasses.Prefab.Type.Other || starter.units!=1 ||
                starter.location_x!=head.location_x+3 || starter.location_y!=head.location_y ||
                !tiles.Any(t=>t.location_x==starter.location_x && t.location_y==starter.location_y-1) ||
                pod.cells.Count(c=>c.location_x==starter.location_x && c.location_y>=0 && c.location_y<=1 &&
                    c.element==SimHashes.Oxygen)!=2)
                throw new Exception("wetland starter slime "+path);
            Console.WriteLine("PASS "+path+" blue slime (+3,0), 8 Gelstone tiles, 5 Gel Soil cells, zero igneous rock");
        }
        Console.WriteLine("PASS Vale: both starting templates, no Hatch, outer residents and isolated mealwood density");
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

