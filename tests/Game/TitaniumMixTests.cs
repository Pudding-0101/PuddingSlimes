using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Klei.CustomSettings;
using ProcGen;
using Pudding.Slimes;
using ClusterGen=ProcGenGame.Cluster;
using Path=System.IO.Path;

internal static class TitaniumMixTests
{
    const string On=WorldMixingSettingConfig.GuaranteeMixingLevelId;
    const string Try=WorldMixingSettingConfig.TryMixingLevelId;
    const string Off=WorldMixingSettingConfig.DisabledLevelId;

    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Titanium mixing: "+name);
    }

    static void Hooks(){
        var target=AccessTools.Method(typeof(ClusterGen),nameof(ClusterGen.AssignClusterLocations));
        var il=PatchProcessor.GetOriginalInstructions(target);
        int count=il.Count;
        var patched=TitaniumLocations.Transpiler(il).ToList();
        var route=AccessTools.Method(typeof(TitaniumLocations),nameof(TitaniumLocations.Select));
        Check(TitaniumLocations.Ready && patched.Count==count+2 && patched.Count(i=>i.Calls(route))==1,"orbit getter");
        var method=AccessTools.Method(typeof(ProcGenGame.WorldgenMixing),"DoWorldMixingInternal");
        Check(method.ReturnType==typeof(MutatedClusterLayout) && method.GetParameters()[0].ParameterType==typeof(MutatedClusterLayout) &&
            method.GetParameters()[1].ParameterType==typeof(int),"preview and worldgen signature");
        Console.WriteLine("PASS titanium mixing hooks in the installed assembly");
    }

    internal static void Run(string managed,params ClusterLayout[] fixedLayouts){
        Hooks();
        var option=new TitaniumOption();
        Check(option.isModded && option.IsDefaultLevel(Off) &&
            option.GetLevels().Select(l=>l.id).SequenceEqual(new[]{Off,Try,On}) &&
            option.forbiddenClusterTags.Contains(Dewdrop.DedicatedFieldsTag),"native option");
        foreach(var fixedLayout in fixedLayouts){
            var preview=new MutatedClusterLayout(fixedLayout);
            TitaniumMix.Prefix(preview);
            Check(!TitaniumMix.Add(preview.layout,42,On) && !TitaniumMix.Add(preview.layout,42,Try) &&
                preview.layout.worldPlacements.Single(w=>w.world==Dewdrop.Moon).allowedRings.max==3,"locked start");
        }
        int clusters=0,total=0,attempts=0,relaxed=0,baseFailures=0;
        var range=new HashSet<int>();
        string dlc=Path.Combine(managed,"../StreamingAssets/dlc");
        foreach(var folder in Directory.GetDirectories(dlc).OrderBy(x=>x)){
            string path=Path.Combine(folder,"worldgen/clusters");
            if(!Directory.Exists(path))continue;
            foreach(var file in Directory.GetFiles(path,"*.yaml").OrderBy(x=>x)){
                var yaml=File.ReadAllText(file);
                if(!yaml.Contains("worldMixing:"))continue;
                var original=Klei.YamlIO.Parse<ClusterLayout>(yaml,default,(error,warn)=>{throw new Exception(error.message);});
                original.filePath=Path.GetFileNameWithoutExtension(file);
                var preview=new MutatedClusterLayout(original);
                var live=preview.layout;
                var rows=live.worldPlacements;
                var before=rows.ToArray();
                var orbitRows=before.Where(TitaniumMix.IsFragmentOrbit).ToList();
                Check(orbitRows.Count>0 && orbitRows.All(p=>!p.worldMixing.requiredTags.Contains("Challenge")),original.filePath);
                // A real DLC substitution changes world/previousWorld but keeps this orbit's rules.
                var slot=orbitRows[0];
                var old=slot.world;
                slot.worldMixing.previousWorld=old;
                slot.worldMixing.mixingWasApplied=true;
                slot.world="dlc2::worlds/MixingCeresAsteroid";
                Check(TitaniumMix.Add(live,17,On) && slot.world=="dlc2::worlds/MixingCeresAsteroid" &&
                    slot.worldMixing.previousWorld==old && slot.worldMixing.mixingWasApplied,"keep DLC substitution");
                TitaniumMix.Prefix(preview);
                slot.UndoWorldMixing();
                Check(slot.world==old && rows.SequenceEqual(before),"restore DLC substitution");
                Check(SlimeField.Mix(live,17,SubworldMixingSettingConfig.GuaranteeMixingLevelId) &&
                    TitaniumMix.Add(live,17,On) && !SlimeField.Mix(live,17,SubworldMixingSettingConfig.GuaranteeMixingLevelId),"independent ore field");
                TitaniumMix.Prefix(preview);
                var cluster=(ClusterGen)Activator.CreateInstance(typeof(ClusterGen),true);
                AccessTools.Field(typeof(ClusterGen),"mutatedClusterLayout").SetValue(cluster,preview);
                var rings=new Dictionary<(int,int),AxialI[]>();
                AxialI[] Cells(WorldPlacement p){
                    var key=(p.allowedRings.min,Math.Min(live.numRings-1,p.allowedRings.max));
                    if(!rings.TryGetValue(key,out var cells))
                        rings[key]=cells=AxialUtil.GetRings(AxialI.ZERO,key.Item1,key.Item2).ToArray();
                    return cells;
                }
                var positions=new AxialI[rows.Count+1];
                var valid=new List<AxialI>();
                // Native world phase with the same two-pass buffers, ring order and seeded RNG.
                int Place(IList<WorldPlacement> list,int seed){
                    var random=new SeededRandom(seed);
                    for(int i=0;i<list.Count;i++){
                        valid.Clear();
                        for(int pass=0;pass<2 && valid.Count==0;pass++){
                            if(pass==1 && list[i] is AddedTitaniumMoon)relaxed++;
                            foreach(var cell in Cells(list[i])){
                                bool clear=true;
                                for(int j=0;j<i;j++){
                                    int buffer=pass==0?Math.Max(list[j].buffer,list[i].buffer):2;
                                    if(AxialUtil.GetDistance(positions[j],cell)<=buffer){clear=false;break;}
                                }
                                if(clear)valid.Add(cell);
                            }
                        }
                            if(valid.Count==0)return i;
                        positions[i]=valid[random.RandomRange(0,valid.Count)];
                    }
                    return -1;
                }
                for(int seed=0;seed<128;seed++){
                    TitaniumMix.Prefix(preview);
                    Check(!TitaniumMix.Add(live,seed,Off) && rows.SequenceEqual(before) &&
                        TitaniumLocations.Select(original.worldPlacements,cluster)==original.worldPlacements,"off/cache");
                    bool attempt=TitaniumMix.Add(live,seed,Try);
                    if(attempt)attempts++;
                    TitaniumMix.Prefix(preview);
                    Check(attempt==TitaniumMix.Add(live,seed,Try),"repeat try");
                    TitaniumMix.Prefix(preview);
                    Check(TitaniumMix.Add(live,seed,On) && !TitaniumMix.Add(live,seed,On),"single moon");
                    var moon=rows.Last();
                    Check(moon.world==Dewdrop.Moon && !moon.IsMixingPlacement() && !moon.worldMixing.mixingWasApplied &&
                        moon.locationType==WorldPlacement.LocationType.Cluster && orbitRows.Any(p=>p.buffer==moon.buffer &&
                            p.allowedRings.min==moon.allowedRings.min && p.allowedRings.max==moon.allowedRings.max),"fragment orbit");
                    Check(orbitRows.All(p=>p.allowedRings.min>=moon.allowedRings.min &&
                        p.allowedRings.max<=moon.allowedRings.max),"full DLC ring range");
                    Check(original.worldPlacements.Count==before.Length && rows.Count==before.Length+1 &&
                        rows.Take(before.Length).SequenceEqual(before) && TitaniumLocations.Select(original.worldPlacements,cluster)==rows,
                        "preserve original worlds and indices");
                    total++;
                    int baseline=Place(before,seed);
                    var previous=positions.Take(before.Length).ToArray();
                    int actual=Place(rows,seed);
                    Check(actual==baseline && positions.Take(baseline<0?before.Length:baseline).SequenceEqual(
                        previous.Take(baseline<0?before.Length:baseline)),original.filePath+" seed "+seed+" failure index "+actual);
                    if(baseline>=0){baseFailures++;continue;}
                    var distance=AxialUtil.GetDistance(AxialI.ZERO,positions.Last());
                    Check(distance>=moon.allowedRings.min && distance<=moon.allowedRings.max,"distance");
                    range.Add(distance);
                }
                TitaniumMix.Prefix(preview);
                live.clusterTags.Add(Dewdrop.DedicatedFieldsTag);
                Check(!TitaniumMix.Add(live,42,On),"imported setting");
                live.clusterTags.Clear();
                rows.RemoveAll(TitaniumMix.IsFragmentOrbit);
                Check(!TitaniumMix.Add(live,42,On),"no fragment slots");
                clusters++;
            }
        }
        Check(clusters>0 && attempts>total*0.35 && attempts<total*0.65,"try probability");
        Console.WriteLine($"PASS titanium mixing: {clusters} clusters, {total} comparisons, {baseFailures} baseline failures, 0 new failures, {attempts} try hits, {relaxed} relaxed, rings {range.Min()}..{range.Max()}");
    }
}
