using System;
using System.Collections.Generic;
using System.Linq;
using ObjectCloner;
using ProcGen;
using Planet=ProcGen.World;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static partial class Remnant
    {
        internal const int W=128,H=192,X=30,Y=115;
    }

    // Dedicated worlds: no changes to the normal little Dewdrop or the 64x96 destination.
    internal static partial class Dewdrop
    {
        internal const string EscapeCluster=Root+"clusters/PuddingTitanEscape";
        internal const string Wreck=Root+"worlds/PuddingTitanRemnant";
        internal const string Refuge=Root+"worlds/PuddingDewdropRefuge";
        internal const string OilSource=Root+"worlds/OilRichWarpTarget";
        internal const string EscapeOil=Root+"worlds/PuddingRemoteOil";
        internal const string MetalSource=Root+"worlds/MetalHeavyLandingSite";
        internal const string OilFields=Root+"subworlds/oil/OilSparse", Wells=Root+"subworlds/oil/OilWells";
        internal const string Rad=Root+"subworlds/radioactive/med_Radioactive", Uranium=Root+"subworlds/radioactive/med_UraniumFields";
        const string OpenSky="subworlds/space/Space";
        internal const string ShardArt="pudding_dewdrop_shard_kanim";
        internal const string RidgeArt="pudding_frost_ridge_kanim";
        const string ShardKeys="STRINGS.WORLDS.PUDDING_DEWDROP_REFUGE.";
        const string RidgeKeys="STRINGS.WORLDS.PUDDING_REMOTE_OIL.";
        const string LabKeys="STRINGS.CLUSTER_NAMES.PUDDING_TITAN_ESCAPE.";
        const string WreckKeys="STRINGS.WORLDS.PUDDING_TITAN_REMNANT.";
        const string Brief="STRINGS.UI.WELCOMEMESSAGEBODY_PUDDING_TITAN_ESCAPE";

        internal static string DestinationTitle(string path) =>
            path==Refuge?ShardKeys+"NAME":path==EscapeOil?RidgeKeys+"NAME":null;

        static void EscapeNames()
        {
            var name=Pick("富钛星残骸","Titanium Remnant");
            Strings.Add(LabKeys+"NAME",name);
            Strings.Add(WreckKeys+"NAME",name);
            Strings.Add(LabKeys+"DESCRIPTION",Pick(
                "实验事故撕裂了富钛星。守住仅存的史莱姆湿谷，利用废弃发射场尽快撤往三格外的凝露星碎片。没有传送器。",
                "An experiment fractured the Titanium Asteroid. Keep its last Slime Vale alive and launch from the abandoned pad to Dewdrop Shard, three hexes away. There are no teleporters."));
            Strings.Add(WreckKeys+"DESCRIPTION",Pick(
                "真空将四块残骸隔开。氮气空洞与钛矿脉之间，冷藏库、矿场和组构实验室仍在等待救援。",
                "Four fragments are separated by vacuum. A cold store, a mine and an assembly lab survive among the nitrogen pockets and titanium seams."));
            Strings.Add(ShardKeys+"NAME",Pick("凝露星碎片","Dewdrop Shard"));
            Strings.Add(ShardKeys+"DESCRIPTION",Pick(
                "凝露星碎片上有一座可供降落的火箭平台。史莱姆湿谷和硫磺海覆盖着炽热的熔融金属层。",
                "A Rocket Platform awaits on Dewdrop Shard. Slime Vale and the Sulfur Sea sit above a bed of molten metals."));
            Strings.Add(RidgeKeys+"NAME",Pick("霜脊星","Frost Ridge"));
            Strings.Add(RidgeKeys+"DESCRIPTION",Pick(
                "糖霜丘陵下埋着放射性矿脉。越过寒冷的矿层，深处的油田值得再飞一程。",
                "Radioactive seams lie beneath the Frosting Hills. Beyond the cold ore beds, deep oil fields reward a second flight."));
            Strings.Add(Brief,Pick(
                "打印舱恢复供电时，自动矿场已经没了回音。事故撕裂了星体，泄漏的凝胶却在水潭边养活了一小片湿谷。\n\n打印舱右侧的应急技术档案库保存着普通培养皿和仿生史莱姆充电站的蓝图。地表还有一座火箭平台。研究「太空计划」和「高级气体流动」，用发射场下方的二氧化碳给引擎加注。凝露星碎片距离三格，那里有一座可供降落的平台。石油和铀矿要去霜脊星寻找。\n\n对岸的组构实验室曾发来最后一条讯息。还有一只初级仿生史莱姆等着充电。",
                "The automated mine fell silent before the Printing Pod came back online. The accident split the asteroid, but spilled gel sustained a little valley by the pool.\n\nRecover the Culture Dish and Bionic Slime Charging Station blueprints from the archive beside the Printing Pod. Research Space Program and Advanced Gas Flow. Pump carbon dioxide from beneath the launch site into an engine. Dewdrop Shard has a landing pad three hexes away. Look for oil and uranium on Frost Ridge.\n\nOne last signal came from the assembly lab across the gap. A stranded Bionic Slime I needs charging."));
        }

        internal static bool MetalTrait(string id)=>id=="traits/MetalRich" || id=="traits/MetalPoor";

        static void EscapeTraitRules(Planet world)
        {
            Set(world,"disableWorldTraits",false);
            world.worldTraitRules.Clear();
            var rule=new Planet.TraitRule(1,1);
            Set(rule,"requiredTags",new List<string>{"Metal"});
            // MetalCaves shares the Metal tag. Filter by ID as well, even if the
            // trait cache hasn't finished loading when Worlds.Validate is called.
            var blocked=SettingsCache.GetCachedWorldTraitNames().Where(id=>!MetalTrait(id)).ToList();
            foreach(string id in new[]{Root+"traits/MetalCaves","traits/FrozenCore",Root+"traits/LushCore"})
                if(!blocked.Contains(id))blocked.Add(id);
            Set(rule,"forbiddenTraits",blocked);
            world.worldTraitRules.Add(rule);
        }

        // Discard inherited POI and mixing filters that could reintroduce removed biomes.
        static void RemoteWorld(Planet world,string path,string start)
        {
            world.filePath=path;
            world.startingBaseTemplate="";
            Set(world,"startSubworldName",start);
            Set(world,"worldsize",new Vector2I(128,192));
            EscapeTraitRules(world);
            world.subworldMixingRules.Clear();
            world.globalFeatures?.Clear();
            world.modifyLayoutTags.Clear();
            world.unknownCellsAllowedSubworlds.Clear();
            world.subworldFiles.Clear();
        }

        static void Region(Planet world,Planet source,string id,int minimum=0)
        {
            var entry=SerializingCloner.Copy(source.subworldFiles.Single(n=>n.name==id));
            Set(entry,"minCount",minimum);
            Set(entry,"maxCount",int.MaxValue);
            world.subworldFiles.Add(entry);
        }

        static void BandAt(Planet world,string tag,int min,int max,params string[] zones)
        {
            var rule=new Planet.AllowedCellsFilter();
            Set(rule,"command",Planet.AllowedCellsFilter.Command.Replace);
            Set(rule,"tagcommand",tag==null?Planet.AllowedCellsFilter.TagCommand.Default:
                Planet.AllowedCellsFilter.TagCommand.DistanceFromTag);
            if(tag!=null){
                Set(rule,"tag",tag);
                Set(rule,"minDistance",min);
                Set(rule,"maxDistance",max);
            }
            rule.subworldNames.AddRange(zones);
            world.unknownCellsAllowedSubworlds.Add(rule);
        }

        static Planet SmallRefuge(Planet home)
        {
            var world=SerializingCloner.Copy(home);
            RemoteWorld(world,Refuge,Valley+"Start");
            // Default 72-tile start exclusion can consume the sea on a compact map.
            world.defaultsOverrides.data["OverworldAvoidRadius"]=5f;
            Set(world,"name",ShardKeys+"NAME");
            Set(world,"description",ShardKeys+"DESCRIPTION");
            Set(world,"asteroidIcon",ShardArt);
            world.worldTemplateRules.RemoveAll(r=>r.names==null || !r.names.Contains(Spring));
            Region(world,home,Valley+"Start");
            Region(world,home,Valley+"Mini");
            Region(world,home,SmallSea,3);
            Region(world,home,MeltSmall);
            Region(world,home,OpenSky);
            BandAt(world,null,0,0,Valley+"Mini",SmallSea);
            BandAt(world,"AtStart",1,1,Valley+"Mini");
            BandAt(world,"AtDepths",0,1,MeltSmall);
            BandAt(world,"AtSurface",0,1,OpenSky);
            return world;
        }

        static Planet FrostRidge(Planet home,Planet oil,Planet metal)
        {
            var world=SerializingCloner.Copy(oil);
            RemoteWorld(world,EscapeOil,"");
            Set(world,"name",RidgeKeys+"NAME");
            Set(world,"description",RidgeKeys+"DESCRIPTION");
            Set(world,"asteroidIcon",RidgeArt);
            // Keep the stock oil-pocket guarantee, including its original depth filter.
            world.worldTemplateRules.RemoveAll(r=>r.names==null ||
                !r.names.Any(n=>n.StartsWith("poi/oil/small_oilpockets_geyser_",StringComparison.Ordinal)));
            // Orchard and Terrace are wasteland biomes despite their Frosting IDs.
            Region(world,home,Cold,2);
            Region(world,metal,Rad,2);
            Region(world,metal,Uranium,2);
            Region(world,oil,OilFields,2);
            Region(world,oil,Wells);
            Region(world,oil,OpenSky);
            BandAt(world,null,0,0,Cold,Rad,Uranium);
            BandAt(world,"AtSurface",2,2,Cold);
            BandAt(world,"AtDepths",2,2,Rad,Uranium);
            BandAt(world,"AtDepths",1,1,OilFields,Wells);
            BandAt(world,"AtDepths",0,0,Wells);
            BandAt(world,"AtSurface",0,1,OpenSky);
            return world;
        }

        internal static void InstallEscape(Dictionary<string,ClusterLayout> layouts,Dictionary<string,Planet> worlds)
        {
            if(layouts.ContainsKey(EscapeCluster))return;
            var map=SerializingCloner.Copy(layouts[Cluster]);
            map.filePath=EscapeCluster;
            map.clusterCategory=ClusterLayout.ClusterCategory.Special;
            map.difficulty=5;
            map.menuOrder=11;
            map.name=LabKeys+"NAME";
            map.description=LabKeys+"DESCRIPTION";
            map.welcomeMessage=Brief;
            Set(map,"coordinatePrefix","TIREM-C");
            var origin=map.worldPlacements[map.startWorldIndex];
            origin.world=Wreck;
            origin.worldMixing=new WorldPlacement.WorldMixing();
            // Use the existing ring-3 landing slot. Consolidate radioactive and oil
            // resources in the ring-4 slot. No duplicate titanium or metal destination.
            map.worldPlacements.Remove(map.worldPlacements.Single(p=>p.world==Moon));
            var target=map.worldPlacements.Single(p=>p.world==MetalSource);
            target.world=Refuge;
            target.locationType=WorldPlacement.LocationType.InnerCluster;
            target.allowedRings=new MinMaxI(3,3);
            target.worldMixing=new WorldPlacement.WorldMixing();
            var oilSlot=map.worldPlacements.Single(p=>p.world==OilSource);
            oilSlot.world=EscapeOil;
            oilSlot.allowedRings=new MinMaxI(4,4);
            oilSlot.worldMixing=new WorldPlacement.WorldMixing();
            var arrival=SmallRefuge(worlds[Home]);
            var oil=FrostRidge(worlds[Home],worlds[OilSource],worlds[MetalSource]);

            var rock=SerializingCloner.Copy(worlds[Home]);
            rock.filePath=Wreck;
            Set(rock,"name",WreckKeys+"NAME");
            Set(rock,"description",WreckKeys+"DESCRIPTION");
            Set(rock,"nameTables",new[]{TitaniumNames});
            Set(rock,"asteroidIcon",MoonArt);
            Set(rock,"worldsize",new Vector2I(Remnant.W,Remnant.H));
            Set(rock,"startingBasePositionHorizontal",new MinMax(Remnant.X/(float)Remnant.W,Remnant.X/(float)Remnant.W));
            Set(rock,"startingBasePositionVertical",new MinMax(Remnant.Y/(float)Remnant.H,Remnant.Y/(float)Remnant.H));
            EscapeTraitRules(rock);
            rock.subworldMixingRules.Clear();
            rock.globalFeatures?.Clear();
            rock.modifyLayoutTags.Clear();
            rock.seasons.Clear();
            rock.worldTemplateRules.Clear();
            // Reuse the actual Vale noise, resource bands, flora and features, with a bounded footprint.
            var crust=worlds[Moon];
            var ring=rock.unknownCellsAllowedSubworlds.First(f=>f.subworldNames!=null &&
                f.subworldNames.Contains(Valley+"Mini") && f.tag=="AtStart");
            ring.subworldNames.Clear();
            ring.subworldNames.Add(Valley+"Mini");
            ring.subworldNames.Add(Crust);
            rock.subworldFiles.RemoveAll(n=>n.name!=Valley+"Start" && n.name!=Valley+"Mini");
            var mini=rock.subworldFiles.Single(n=>n.name==Valley+"Mini");
            Set(mini,"minCount",1);
            Set(mini,"maxCount",1);
            rock.subworldFiles.AddRange(SerializingCloner.Copy(crust.subworldFiles));
            rock.unknownCellsAllowedSubworlds.Clear();
            rock.unknownCellsAllowedSubworlds.AddRange(SerializingCloner.Copy(crust.unknownCellsAllowedSubworlds));
            rock.unknownCellsAllowedSubworlds.Add(ring);
            worlds.Add(Wreck,rock);
            worlds.Add(Refuge,arrival);
            worlds.Add(EscapeOil,oil);
            layouts.Add(EscapeCluster,map);
        }
    }
}
