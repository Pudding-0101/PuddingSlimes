using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ObjectCloner;
using ProcGen;
using ProcGenGame;
using UnityEngine;
using Planet=ProcGen.World;

namespace Pudding.Slimes
{
    // Settle applies POI and start-template cells after the terrain has been painted.
    // Rewrite both inputs on the home world only, keeping shared template assets intact.
    [HarmonyPatch(typeof(WorldGenSimUtil),nameof(WorldGenSimUtil.DoSettleSim))]
    internal static class DewdropMaterials
    {
        internal static string Band(string id) => id=="SandStone"?Dewdrop.Rock:
            id=="ToxicSand"?"Dirt":id=="Cuprite"?SlimeField.TinOre:id;
        static readonly SimHashes Gel=(SimHashes)Hash.SDBMLower(Dewdrop.Rock);
        static SimHashes Map(SimHashes id) => id==SimHashes.SandStone?Gel:
            id==SimHashes.ToxicSand?SimHashes.Dirt:id;

        internal static List<TemplateClasses.Cell> ConvertCells(List<TemplateClasses.Cell> source)
        {
            List<TemplateClasses.Cell> result=null;
            for(int i=0;i<source.Count;i++){
                var c=source[i];
                var next=Map(c.element);
                if(next==c.element)continue;
                if(result==null)result=new List<TemplateClasses.Cell>(source);
                result[i]=new TemplateClasses.Cell(c.location_x,c.location_y,next,c.temperature,c.mass,
                    c.diseaseName,c.diseaseCount,c.preventFoWReveal,c.backwallElement,c.backwallMass,c.backwallTemperature);
            }
            return result??source;
        }

        // Budget each connected outcrop separately. Keep its exposed rim intact.
        internal static List<int> TinVeins(bool[] rock,int width,uint seed)
        {
            var ore=new List<int>();
            if(width<3 || rock.Length%width!=0)return ore;
            var random=new System.Random(unchecked((int)seed ^ 0x5192a7));
            var seen=new bool[rock.Length];
            var inner=new bool[rock.Length];
            var delta=new[]{1,-1,width,-width};
            var body=new List<int>();
            var starts=new List<int>();
            var vein=new List<int>(6);
            var frontier=new List<int>();
            for(int i=0;i<rock.Length;i++){
                if(!rock[i] || seen[i])continue;
                body.Clear(); starts.Clear();
                body.Add(i); seen[i]=true;
                for(int k=0;k<body.Count;k++){
                    int p=body[k],x=p%width;
                    bool inside=true;
                    foreach(int d in delta){
                        int q=p+d;
                        if((d==-1 && x==0)||(d==1 && x==width-1)||q<0||q>=rock.Length||!rock[q]){
                            inside=false; continue;
                        }
                        if(!seen[q]){seen[q]=true;body.Add(q);}
                    }
                    if(inside){inner[p]=true;starts.Add(p);}
                }
                if(body.Count<48)continue;
                int budget=(body.Count*7+50)/100;
                for(int n=starts.Count;n>0 && budget>=3;){
                    int j=random.Next(n),p=starts[j];
                    starts[j]=starts[--n];
                    if(!inner[p])continue;
                    int size=budget<=6?budget:random.Next(3,Math.Min(6,budget-3)+1);
                    vein.Clear();frontier.Clear();frontier.Add(p);
                    while(frontier.Count>0 && vein.Count<size){
                        j=random.Next(frontier.Count);
                        int cell=frontier[j];
                        frontier.RemoveAt(j);
                        vein.Add(cell);inner[cell]=false;
                        foreach(int d in delta)
                            if(inner[cell+d] && !frontier.Contains(cell+d))frontier.Add(cell+d);
                    }
                    if(vein.Count<3)continue;
                    foreach(int cell in vein)foreach(int d in delta)inner[cell+d]=false;
                    ore.AddRange(vein);budget-=vein.Count;
                }
            }
            return ore;
        }

        static void Prefix(WorldGenSettings settings,uint simSeed,Klei.Data data,ref WorldgenSimData simData,
            ref List<TemplateSpawning.TemplateSpawner> templateSpawnTargets)
        {
            if(!Dewdrop.IsHome(settings.world.filePath))return;
            var sand=ElementLoader.GetElementIndex(SimHashes.SandStone);
            var polluted=ElementLoader.GetElementIndex(SimHashes.ToxicSand);
            var gel=ElementLoader.FindElementByHash(Gel);
            var dirt=ElementLoader.FindElementByHash(SimHashes.Dirt);
            int rocks=0,soil=0,templates=0;
            for(int i=0;i<simData.cells.Length;i++){
                var id=simData.cells[i].elementIdx;
                if(id==sand && gel!=null){simData.cells[i].elementIdx=gel.idx;rocks++;}
                else if(id==polluted){simData.cells[i].elementIdx=dirt.idx;soil++;}
            }
            var tin=ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(SlimeField.TinOre));
            int tinCells=0;
            if(gel!=null && tin!=null){
                var rock=new bool[simData.cells.Length];
                for(int i=0;i<rock.Length;i++)rock[i]=simData.cells[i].elementIdx==gel.idx;
                var veins=TinVeins(rock,Grid.WidthInCells,simSeed);
                foreach(int i in veins)simData.cells[i].elementIdx=tin.idx;
                tinCells=veins.Count;
            }
            if(templateSpawnTargets!=null){
                var local=new List<TemplateSpawning.TemplateSpawner>(templateSpawnTargets);
                for(int i=0;i<local.Count;i++){
                    var t=local[i];
                    var cells=t.container.cells;
                    if(cells==null)continue;
                    var converted=ConvertCells(cells);
                    if(converted==cells)continue;
                    var copy=(TemplateContainer)AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(t.container,null);
                    copy.cells=converted;
                    local[i]=new TemplateSpawning.TemplateSpawner(t.position,t.bounds,copy,t.terrainCell);
                    templates++;
                }
                templateSpawnTargets=local;
            }
            if(settings.world.filePath==Dewdrop.ClassicHome)
                SulfurBasins.Gather(data,templateSpawnTargets,ref simData);
            Debug.Log($"[PuddingSlimes] Dewdrop materials rock={rocks} soil={soil} tin={tinCells} templates={templates}");
        }
    }

    internal static partial class Dewdrop
    {
        internal const string Melt=Root+"subworlds/slime/Melt", MeltSmall=Melt+"Small";
        const string MeltText="STRINGS.SUBWORLDS.PUDDING_MELT.";
        const string Bottom="subworlds/magma/Bottom",BottomSmall=Root+Bottom+"Small";

        static void AddDepths(Dictionary<string,SubWorld> zones,List<SubWorld> regions,Dictionary<string,ElementBandConfiguration> strata)
        {
            // A solid, thermally stable substrate is carved only after the real core outline is known.
            strata[Origin+"Seal"]=Layers(("Katairite",1f,500f));
            foreach(string name in new[]{Bottom,BottomSmall}){
                var z=SerializingCloner.Copy(zones[name]);
                z.name=name==Bottom?Melt:MeltSmall;
                Set(z,"nameKey",MeltText+"NAME");
                Set(z,"descriptionKey",MeltText+"DESCRIPTION");
                Set(z,"borderOverride","hardToDig");
                Set(z,"borderSizeOverride",new ProcGen.MinMax(3,4));
                z.biomes.Clear();z.biomes.Add(RegionBand("Seal",1f));
                z.features?.Clear();z.subworldTemplateRules?.Clear();
                if(!z.tags.Contains("NoGravitasFeatures"))z.tags.Add("NoGravitasFeatures");
                regions.Add(z);
            }
        }
        static void ReplaceBottom(Planet world,bool classic)
        {
            string original=classic?Bottom:BottomSmall,id=classic?Melt:MeltSmall;
            Set(world.subworldFiles.Single(x=>x.name==original),"name",id);
            Remap(world.unknownCellsAllowedSubworlds,original,id);
            foreach(var rule in world.worldTemplateRules)Remap(rule.allowedCellsFilter,original,id);
            foreach(var rule in world.modifyLayoutTags)Remap(rule.allowedCellsFilter,original,id);
            foreach(var rule in world.worldTraitRules){
                if(rule.forbiddenTraits==null)Set(rule,"forbiddenTraits",new List<string>());
                if(!rule.forbiddenTraits.Contains("traits/FrozenCore"))rule.forbiddenTraits.Add("traits/FrozenCore");
            }
        }
        internal static int Habitat(string id)
        {
            if(id==Melt || id==MeltSmall)return -1;
            if(id.Contains("/space/"))return -2;
            if(id.StartsWith(Valley,StringComparison.Ordinal))return 1;
            if(id==Grotto)return 2;
            if(id==Cold || id==Orchard || id==Terrace)return 3;
            return 0;
        }
    }

    // Apply changes after the final power diagram, before edge tags, child generation and POI selection.
    [HarmonyPatch(typeof(WorldLayout),"FlattenOverworld")]
    internal static class DewdropDistribution
    {
        internal sealed class Patch
        {
            internal string id;
            internal int area;
            internal bool available;
            internal VoronoiTree.Node site;
            internal ProcGen.Map.Cell cell;
            internal int kind=>Dewdrop.Habitat(id);
        }
        static bool CanConvert(string id)
        {
            return Dewdrop.IsSea(id) || id=="subworlds/frozen/Frozen" || id=="subworlds/ocean/Ocean" ||
                id=="subworlds/rust/Rust" || id=="expansion1::subworlds/swamp/Swamp" ||
                id=="expansion1::subworlds/barren/CoalyGranite" ||
                Dewdrop.Sources.Contains(id);
        }
        internal static void Balance(List<Patch> cells,bool classic=false)
        {
            var total=cells.Where(x=>x.kind>=0).Sum(x=>x.area);
            if(total<=0)return;
            var unclaimed=new List<Patch>();
            foreach(var group in cells.Where(x=>CanConvert(x.id)).GroupBy(x=>x.id)){
                // Preserve the five largest sea sites, including candidates for the original geysers.
                int keep=Dewdrop.IsSea(group.Key)?5:group.Key.EndsWith("/FrozenSlush")?3:
                    group.Key.Contains("/rust/")?2:1;
                unclaimed.AddRange(group.OrderByDescending(x=>x.area).Skip(keep).Where(x=>x.available));
            }
            int target=(int)Math.Round(total*.60);
            int[] used=new int[4];
            var choices=new[]{Dewdrop.Valley+"Mini",Dewdrop.Grotto,Dewdrop.Cold,Dewdrop.Orchard,Dewdrop.Terrace};
            var goals=new[]{.22,.19,.10,.05,.04};
            var amounts=new int[5];
            foreach(var c in cells.Where(x=>x.kind>0)){
                used[c.kind]+=c.area;
                amounts[c.kind==1?0:Array.IndexOf(choices,c.id)]+=c.area;
            }
            int left=target-used.Sum();
            // Preserve wet starter rooms and each region's last patch when a seed rolls excessive coverage.
            var anchors=classic?new[]{Dewdrop.ClassicSea,Dewdrop.ClassicSea,"subworlds/frozen/Frozen",
                Dewdrop.ClassicSea,Dewdrop.ClassicSea}:
                new[]{Dewdrop.Sources[3],Dewdrop.Sources[3],Dewdrop.Sources[1],Dewdrop.Sources[2],Dewdrop.Sources[3]};
            while(left<0){
                var surplus=cells.Where(c=>c.available && c.kind>0 && c.area< -2*left &&
                    (c.kind!=1 || c.id==choices[0]) && amounts[Array.IndexOf(choices,c.id)]>c.area)
                    .OrderByDescending(c=>amounts[Array.IndexOf(choices,c.id)]-goals[Array.IndexOf(choices,c.id)]*total)
                    .ThenBy(c=>Math.Abs(c.area+left)).FirstOrDefault();
                if(surplus==null)break;
                int key=Array.IndexOf(choices,surplus.id);
                surplus.id=anchors[key];amounts[key]-=surplus.area;left+=surplus.area;
            }
            var neighbours=cells.Where(c=>c.site!=null).ToDictionary(c=>c.site.site.id);
            // Only replace complete polygons. Prefer non-adjacent patches and never duplicate a start.
            while(unclaimed.Count>0 && left>0){
                int k=0;
                double need=double.MinValue;
                for(int i=0;i<choices.Length;i++){
                    double score=(amounts[i]==0?1:0)+goals[i]-(double)amounts[i]/total;
                    if(score>need){need=score;k=i;}
                }
                int group=k<2?k+1:3;
                int Score(Patch c){
                    int value=Math.Abs(c.area-Math.Min(left,total/45));
                    if(c.site!=null)
                        foreach(var n in c.site.GetNeighbors())
                            if(neighbours.TryGetValue(n.site.id,out var p) && p.kind==group)value+=total/110;
                    return value;
                }
                var pick=unclaimed.Where(c=>c.area<2*left).OrderBy(Score).FirstOrDefault();
                if(pick==null)break;
                pick.id=choices[k];amounts[k]+=pick.area;left-=pick.area;unclaimed.Remove(pick);
            }
        }
        static void Prefix(WorldLayout __instance)
        {
            var settings=__instance.worldGen.Settings;
            // The escape route uses exact regional filters, without the normal biome quotas.
            if(settings.world.filePath!=Dewdrop.Home && settings.world.filePath!=Dewdrop.ClassicHome)return;
            var patches=new List<Patch>();
            foreach(var node in __instance.GetVoronoiTree().ImmediateChildren()){
                var c=__instance.overworldGraph.FindNodeByID(node.site.id);
                if(c==null || node.site.poly==null || string.IsNullOrEmpty(c.type))continue;
                patches.Add(new Patch{id=c.type,site=node,cell=c,area=Math.Max(1,(int)Math.Round(node.site.poly.Area())),available=c.type!=Dewdrop.Valley+"Mini" || !node.minDistanceToTag.TryGetValue(WorldGenTags.AtStart,out int distance) || distance>1});
            }
            Balance(patches,settings.world.filePath==Dewdrop.ClassicHome);
            foreach(var p in patches){
                if(p.cell.type==p.id)continue;
                var old=settings.GetSubWorld(p.cell.type);
                var next=settings.GetSubWorld(p.id);
                var remove=new List<string>(old.tags){old.zoneType.ToString()};
                foreach(var tag in remove){
                    p.site.tags.Remove(new Tag(tag));
                    p.cell.tags.Remove(new Tag(tag));
                }
                p.cell.SetType(p.id);
                foreach(var tag in next.tags)p.site.AddTag(new Tag(tag));
                p.site.AddTag(new Tag(next.zoneType.ToString()));
            }
        }
    }
}

namespace Pudding.Slimes
{
    // Rasterize only after borders and native noise are resolved. The template pass follows
    // RenderToMap, so this code never edits a placed teleporter, geyser, or save file.
    [HarmonyPatch(typeof(WorldGen),nameof(WorldGen.RenderToMap))]
    internal static class DewdropMelt
    {
        internal const int Wall=3;
        internal static readonly int[] Shares={30,25,5,20,10,5,5};
        static readonly SimHashes[] Elements={SimHashes.MoltenIron,SimHashes.MoltenCopper,SimHashes.MoltenGold,
            SimHashes.LeadGas,SimHashes.CopperGas,(SimHashes)Hash.SDBMLower("PuddingTinGas"),SimHashes.IronGas};

        // One temperature per connected volume, including its contact layer of abyssalite.
        // Liquid Cu and gaseous Fe have disjoint stable intervals; never connect them.
        internal static readonly float[] Kelvin={2200f,2200f,2200f,2200f,3200f,3200f,3200f};
        internal const float Margin=100f;
        internal static bool Stable(float t,float low,float high)=>t>low+Margin && t<high-Margin;
        internal static void SealFamily(int[] slots,int k)
        {
            for(int i=0;i<slots.Length;i++)
                if(slots[i]>0 && (slots[i]<=4)==(k<4))slots[i]=0;
        }
        internal static float[] Temperatures(int[] slots,int w)
        {
            var heat=new float[slots.Length];
            for(int c=0;c<slots.Length;c++){
                if(slots[c]==0)continue;
                float t=Kelvin[slots[c]-1];
                for(int dy=-1;dy<=1;dy++)
                    for(int dx=-1;dx<=1;dx++)heat[c+dy*w+dx]=t;
            }
            return heat;
        }

        // Split each element's remaining quota across this family's remaining pockets.
        // Use neighboring cells for each phase instead of a checkerboard of droplets.
        static void Mix(List<int> cells,bool vapor,int[] left,int[] slots,int w,System.Random rng)
        {
            int first=vapor?4:0,end=vapor?7:4;
            int total=0;
            for(int k=first;k<end;k++)total+=left[k];
            var count=new int[Shares.Length];
            int missing=cells.Count;
            for(int k=first;k<end;k++){
                count[k]=cells.Count*left[k]/total;
                missing-=count[k];
            }
            foreach(int k in Enumerable.Range(first,end-first)
                .OrderByDescending(i=>cells.Count*left[i]%total).Take(missing))count[k]++;
            for(int k=first;k<end;k++)left[k]-=count[k];

            double angle=rng.NextDouble()*Math.PI*2;
            double a=Math.Cos(angle),b=Math.Sin(angle);
            double Axis(int c)=>a*(c%w)+b*(c/w)+1.3*Math.Sin(.6*(c%w)+.4*(c/w)+angle);
            if(!vapor){
                // Lead vapor sits above the three liquid phases. Keep gold near the floor.
                var sorted=cells.OrderBy(c=>c/w).ThenBy(Axis).ToList();
                for(int i=0;i<count[2];i++)slots[sorted[i]]=3;
                for(int i=0;i<count[3];i++)slots[sorted[sorted.Count-1-i]]=4;
                cells=sorted.GetRange(count[2],count[0]+count[1]);
            }
            int[] order=vapor?new[]{4,5,6}:new[]{0,1};
            int index=0;
            var band=cells.OrderBy(Axis).ToArray();
            foreach(int k in order)
                for(int j=0;j<count[k];j++)slots[band[index++]]=k+1;
        }

        // Fill by volume. The three metals have very different cell capacities.
        // With 24% of the eroded mask open (formerly ~89%), concentrate the gas
        // in the reduced volume. Leave headroom for gravity without emptying the pools.
        static readonly float[] Fill={.53f,.86f,.50f};
        internal static float Mass(int k,float capacity)=>k<3?capacity*Fill[k]:11.1f;

        // Derive local variation from the seed-specific raster, without consuming world RNG.
        internal static int[] Chambers(bool[] core,int width,int height)
        {
            var inside=new List<int>();
            int seed=width;
            for(int y=Wall;y<height-Wall;y++)
                for(int x=Wall;x<width-Wall;x++){
                    int c=x+y*width;
                    if(!core[c])continue;
                    seed=unchecked(seed*16777619 ^ c);
                    bool clear=true;
                    for(int d=-Wall;d<=Wall && clear;d++)
                        for(int i=c+d*width-Wall;i<=c+d*width+Wall;i++)if(!core[i]){clear=false;break;}
                    if(clear)inside.Add(c);
                }
            var rng=new System.Random(seed);
            var best=new int[core.Length];
            int covered=0;
            // Retry smaller pockets in shallow or broken cores. Never relax the rock seal.
            for(int attempt=0;attempt<6 && inside.Count>0;attempt++){
                int budget=(int)(inside.Count*.24*Math.Pow(.77,attempt));
                var plan=new List<KeyValuePair<int,int>>();
                var left=Array.ConvertAll(Shares,share=>Math.Max(1,(budget*share+50)/100));
                for(int k=0;k<2;k++){
                    int area=k==0?left.Take(4).Sum():left.Skip(4).Sum();
                    int pieces=Math.Max(1,(area+45)/90);
                    for(int p=pieces;p>0;p--){
                        int target=p==1?area:Math.Min(116,(int)(area/(double)p*(.75+.5*rng.NextDouble())));
                        plan.Add(new KeyValuePair<int,int>(k+1,target));
                        area-=target;
                    }
                }
                var slots=new int[core.Length];
                var free=new bool[core.Length];
                foreach(int c in inside)free[c]=true;
                int placed=0;
                foreach(var pocket in plan.OrderByDescending(p=>p.Value)){
                    var cells=Grow(inside,free,width,pocket.Value,rng);
                    if(cells==null)continue;
                    placed++;
                    Mix(cells,pocket.Key==2,left,slots,width,rng);
                    foreach(int c in cells){
                        for(int dy=-Wall;dy<=Wall;dy++)
                            for(int dx=-Wall;dx<=Wall;dx++)free[c+dy*width+dx]=false;
                    }
                }
                if(placed==plan.Count)return slots;
                int types=slots.Distinct().Count()-1;
                if(types>covered){covered=types;best=slots;}
            }
            return best;
        }

        // Connected growth around an inclined, lobed ellipse. Select from inner cells
        // first, but vary the elevation even when the floor itself is completely flat.
        static List<int> Grow(List<int> inside,bool[] free,int w,int target,System.Random rng)
        {
            int depth=Math.Min(Wall,(int)Math.Sqrt(target)/3);
            var starts=new List<int>();
            for(;depth>=0;depth--){
                starts.Clear();
                foreach(int c in inside)if(free[c] && free[c-depth*w] && free[c+depth*w] &&
                    free[c-depth] && free[c+depth])starts.Add(c);
                int tries=Math.Min(16,starts.Count);
                for(int j=0;j<tries;j++){
                    int index=rng.Next(j,starts.Count),start=starts[index];
                    starts[index]=starts[j];starts[j]=start;
                    double tilt=rng.NextDouble()-.5,phase=rng.NextDouble()*6.283;
                    double aspect=1.05+.85*rng.NextDouble();
                    int rx=Math.Min(11,2+(int)Math.Sqrt(target*.75)),ry=Math.Min(9,2+(int)Math.Sqrt(target*.5));
                    var visited=new HashSet<int>{start};
                    var queue=new SortedSet<KeyValuePair<double,int>>(Order);
                    var cells=new List<int>();
                    queue.Add(new KeyValuePair<double,int>(0,start));
                    void Visit(int c){
                        if(!free[c] || !visited.Add(c))return;
                        int x=c%w-start%w,y=c/w-start/w;
                        if(Math.Abs(x)>rx || Math.Abs(y)>ry)return;
                        double u=x/aspect,v=y-tilt*x;
                        double radial=1+.21*Math.Sin(3*Math.Atan2(v,u)+phase)+.09*Math.Cos(x*1.5+y+phase);
                        queue.Add(new KeyValuePair<double,int>((u*u+v*v)*radial,c));
                    }
                    while(queue.Count>0){
                        var next=queue.Min;queue.Remove(next);
                        int c=next.Value;cells.Add(c);
                        if(cells.Count==target)return cells;
                        Visit(c-1);Visit(c+1);Visit(c-w);Visit(c+w);
                    }
                }
            }
            return null;
        }
        static readonly IComparer<KeyValuePair<double,int>> Order=Comparer<KeyValuePair<double,int>>.Create(
            (a,b)=>a.Key==b.Key?a.Value.CompareTo(b.Value):a.Key.CompareTo(b.Key));


        static void Postfix(WorldGen __instance,ref bool __result,ref WorldgenSimData simData,ref HashSet<int> borderCells)
        {
            var world=__instance.Settings.world;
            if(!__result || (!Dewdrop.IsHome(world.filePath) && world.filePath!=Dewdrop.EscapeOil))return;
            int width=world.worldsize.X,height=world.worldsize.Y;
            var core=new bool[width*height];
            var counts=new int[6];var seen=new bool[core.Length];
            // Native features can paint additional rock after the biome bands are applied.
            var granite=ElementLoader.GetElementIndex(SimHashes.Granite);
            var soil=ElementLoader.FindElementByHash(Chemistry.ValeSoil.SoilHash);
            var naturalDirt=ElementLoader.GetElementIndex(SimHashes.Dirt);
            var pockets=new List<int>();
            var igneous=ElementLoader.GetElementIndex(SimHashes.IgneousRock);
            var fluorite=ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(Dewdrop.Fluorite));
            var frostRock=ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(Dewdrop.FrostRock));
            foreach(var cell in __instance.OverworldCells){
                int kind=Dewdrop.Habitat(cell.node.type);
                var poly=cell.poly;
                var bounds=poly.bounds;
                for(int x=Math.Max(0,(int)bounds.xMin);x<width && x<=bounds.xMax;x++)
                    for(int y=Math.Max(0,(int)bounds.yMin);y<height && y<=bounds.yMax;y++){
                        int i=x+width*y;
                        if(seen[i] || !poly.Contains(new Vector2(x,y)))continue;
                        seen[i]=true;
                        if(borderCells.Contains(i))continue;
                        if(kind==2 && simData.cells[i].elementIdx==granite && fluorite!=null)
                            simData.cells[i].elementIdx=fluorite.idx;
                        else if(kind==3 && simData.cells[i].elementIdx==igneous && frostRock!=null)
                            simData.cells[i].elementIdx=frostRock.idx;
                        if(kind==1 && soil!=null && simData.cells[i].elementIdx==naturalDirt)pockets.Add(i);
                        counts[kind+2]++;
                        if(kind==-1)core[i]=true;
                    }
            }
            if(soil!=null && Chemistry.ValeSoil.DirtFraction.HasValue)
                foreach(int index in Chemistry.ValeSoil.SelectSoil(pockets,width,Chemistry.ValeSoil.DirtFraction.Value))
                    simData.cells[index].elementIdx=soil.idx;
            int custom=counts[3]+counts[4]+counts[5],usable=custom+counts[2];
            Debug.Log($"[PuddingSlimes] Dewdrop terrain {world.filePath} {width}x{height} Vale={counts[3]} Grotto={counts[4]} Frosting={counts[5]} Other={counts[2]} Habitat={custom}/{usable} ({100d*custom/Math.Max(1,usable):F2}%) Core={counts[1]} Surface={counts[0]}");
            if(world.filePath==Dewdrop.EscapeOil)return;
            var slots=Chambers(core,width,height);
            var elements=Array.ConvertAll(Elements,hash=>ElementLoader.FindElementByHash(hash));
            var rock=ElementLoader.FindElementByHash(SimHashes.Katairite);
            var byType=new int[elements.Length];
            if(rock==null){
                Debug.LogWarning("[PuddingSlimes] Melt: missing element, retaining seal");return;
            }
            // Respect actual loaded definitions, including changes by other mods.
            for(int k=0;k<elements.Length;k++){
                var e=elements[k];
                float high=e==null || (k>=3 && e.highTempTransition==null)?float.PositiveInfinity:e.highTemp;
                if(e==null || !(k<3?e.IsLiquid:e.IsGas) || !Stable(Kelvin[k],e.lowTemp,high) ||
                    !Stable(Kelvin[k],0,rock.highTemp)){
                    Debug.LogWarning("[PuddingSlimes] Melt: unsafe phase interval for "+Elements[k]+", sealing affected pockets");
                    SealFamily(slots,k);
                }
            }
            var heat=Temperatures(slots,width);
            for(int i=0;i<core.Length;i++){
                if(!core[i])continue;
                int k=slots[i]-1;
                var element=k<0?rock:elements[k];
                var pd=element.defaultValues;
                if(k>=0){pd.temperature=Kelvin[k];pd.mass=Mass(k,element.maxMass);byType[k]++;}
                else {pd.temperature=heat[i]>0?heat[i]:315;pd.mass=500;}
                simData.cells[i].SetValues(element,pd,ElementLoader.elements);
                simData.diseaseCells[i]=default(Sim.DiseaseCell);
                simData.diseaseCells[i].diseaseIdx=byte.MaxValue;
            }
            Debug.Log("[PuddingSlimes] Melt Fe(l),Cu(l),Au(l),Pb(g),Cu(g),Sn(g),Fe(g)="+string.Join(",",byType)+" wall="+Wall);
        }
    }
}
