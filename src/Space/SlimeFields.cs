using System;
using System.Collections.Generic;
using System.Linq;
using ProcGen;
using HarmonyLib;
using static Pudding.Slimes.SlimeText;
using POI=HarvestablePOIConfig.HarvestablePOIParams;
using POIType=HarvestablePOIConfigurator.HarvestablePOIType;

namespace Pudding.Slimes
{
    // HarvestablePOIParams adds HarvestableSpacePOI_ to the type ID.
    internal sealed class SlimeField
    {
        internal const string Prefix="HarvestableSpacePOI_";
        internal const string TinOre="PuddingTinOre",MoltenTin="PuddingMoltenTin",Fluorite="PuddingFluorite",TitaniumOre="PuddingTitaniumOre";
        internal readonly string id,cn,en,anim,zhList,enList;
        internal readonly int min,max;
        internal readonly string[] ore;
        internal readonly float[] weight;
        internal string Prefab=>Prefix+id;
        SlimeField(string key,string chinese,string english,string art,int from,int to,string zh,string eng,string[] keys,float[] weights){
            id="Pudding"+key+"Field";cn=chinese;en=english;anim=art;min=from;max=to;
            ore=keys;weight=weights;zhList=zh;enList=eng;
        }
        internal static readonly SlimeField[] Home={
            new SlimeField("Gels","凝胶矿带","Gel Ore Field","sandy_ore_field",2,3,"凝胶岩、清水和锡矿","Gelstone, Water and Tin Ore",
                new[]{Dewdrop.Rock,"Water",TinOre},new[]{5f,3f,2f}),
            new SlimeField("Glow","流光矿带","Glimmer Ore Field","glimmering_asteroid_field",5,7,"萤石、花岗岩和菌泥","Fluorite, Granite and Slime",
                new[]{Fluorite,"Granite","SlimeMold"},new[]{4f,4f,2f}),
            new SlimeField("Melt","熔胶矿带","Molten Gel Field","rocky_asteroid_field",7,10,"熔融铁、熔融锡和岩浆","Molten Iron, Molten Tin and Magma",
                new[]{"MoltenIron",MoltenTin,"Magma"},new[]{4f,2f,4f}),
            new SlimeField("Titanium","富钛矿带","Titanium-Rich Ore Field","metallic_asteroid_field",8,11,"钛矿、氮气和深渊晶石","Titanium Ore, Nitrogen and Abyssalite",
                new[]{TitaniumOre,"PuddingNitrogen","Katairite"},new[]{4f,3f,3f})
        };
        internal static readonly SlimeField Mixed=new SlimeField("SlimeMixing","史莱姆综合矿带","Mixed Slime Ore Field","foresty_ore_field",5,11,
            "凝胶岩、萤石、锡矿、钛矿、氮气和含硫海水","Gelstone, Fluorite, Tin Ore, Titanium Ore, Nitrogen and Sulfurous Seawater",
            new[]{Dewdrop.Rock,Fluorite,TinOre,TitaniumOre,"PuddingNitrogen",Dewdrop.SeaWater},new[]{2.4f,1.6f,1.6f,.8f,1.6f,2f});
        internal Dictionary<SimHashes,float> Resources(){
            var result=new Dictionary<SimHashes,float>();
            for(int i=0;i<ore.Length;i++){
                SimHashes key=ore[i].StartsWith("Pudding",StringComparison.Ordinal)?(SimHashes)Hash.SDBMLower(ore[i]):(SimHashes)Enum.Parse(typeof(SimHashes),ore[i]);
                result.Add(key,weight[i]);
            }
            return result;
        }
        internal SpaceMapPOIPlacement Place(int last){
            var p=new SpaceMapPOIPlacement{numToSpawn=1,guarantee=true,canSpawnDuplicates=false,avoidClumping=false,
                allowedRings=new MinMaxI(min,Math.Min(max,last))};
            typeof(SpaceMapPOIPlacement).GetProperty("pois").SetValue(p,new List<string>{Prefab},null);
            return p;
        }
        internal static void Install(ClusterLayout layout){
            var list=layout.poiPlacements;
            if(list==null)throw new InvalidOperationException("Missing Dewdrop POI table");
            // Replace the parent-specific deposit, keeping its accompanying organic mass field.
            foreach(var row in list){
                if(row.pois==null)continue;
                int n=row.pois.RemoveAll(p=>p==Prefix+"SwampyOreField" || p==Prefix+"ForestyOreField");
                if(n>0)row.numToSpawn=Math.Max(0,row.numToSpawn-n);
            }
            list.RemoveAll(p=>p.numToSpawn==0 && p.pois!=null && p.pois.Count==0);
            int k=0;
            foreach(var field in Home){
                if(list.Any(p=>p.pois!=null && p.pois.Contains(field.Prefab)))continue;
                list.Insert(k++,field.Place(layout.numRings-1));
            }
        }
        internal static bool Mix(ClusterLayout layout,int seed,string level){
            if(layout==null || layout.poiPlacements==null || Dewdrop.IsCluster(layout.filePath) ||
                layout.numRings<=Mixed.min || layout.poiPlacements.Any(p=>p.pois!=null && p.pois.Any(id=>id.StartsWith(Prefix+"Pudding",StringComparison.Ordinal))))return false;
            if(level!=Klei.CustomSettings.SubworldMixingSettingConfig.GuaranteeMixingLevelId &&
                (level!=Klei.CustomSettings.SubworldMixingSettingConfig.TryMixingLevelId || new System.Random(seed^0x512acd).Next(2)!=0))return false;
            layout.poiPlacements.Add(Mixed.Place(layout.numRings-1));return true;
        }
    }

    [HarmonyPatch(typeof(HarvestablePOIClusterGridEntity),"get_AnimConfigs")]
    internal static class SlimeFieldArt
    {
        internal const string MixedBank="pudding_mixed_ore_field";
        static readonly string[] Art={"pudding_gel_ore_field","pudding_glow_ore_field","pudding_molten_ore_field","pudding_titanium_ore_field",MixedBank};
        static void Postfix(HarvestablePOIClusterGridEntity __instance,ref List<ClusterGridEntity.AnimConfig> __result){
            if(__result==null || __result.Count==0)return;
            var key=__instance.gameObject.PrefabID().Name;
            for(int i=0;i<Art.Length;i++){
                var field=i==SlimeField.Home.Length?SlimeField.Mixed:SlimeField.Home[i];
                if(field.Prefab!=key)continue;
                if(Assets.TryGetAnim(Art[i]+"_kanim",out var file) && file!=null){
                    var row=__result[0];
                    row.animFile=file;row.initialAnim=Art[i];__result[0]=row;
                }
                return;
            }
        }
    }

    // Patching HarvestablePOIConfig during Entry.OnLoad JITs GenerateConfigs and runs its
    // static constructor, which calls Db.Get() before AsyncLoadManager<IGlobalAsyncLoader>
    // has been populated. CreatePrefabs runs right after the loaders and immediately before
    // the first Db.Get(), so install the POI patch there instead.
    [HarmonyPatch(typeof(Assets),"CreatePrefabs")]
    internal static class SlimeFieldPatch
    {
        static bool installed;
        static void Prefix(){
            if(installed)return;
            installed=true;
            Db.Get();
            Entry.Patching.Patch(AccessTools.Method(typeof(HarvestablePOIConfig),"GenerateConfigs"),
                postfix:new HarmonyMethod(typeof(SlimeFieldPrefabs),nameof(SlimeFieldPrefabs.Postfix)));
        }
    }

    internal static class SlimeFieldPrefabs
    {
        internal static void Postfix(ref List<POI> __result){
            var model=__result.Find(p=>p.id==SlimeField.Prefix+"SandyOreField");
            if(model.poiType==null)throw new InvalidOperationException("Missing vanilla SandyOreField");
            var src=model.poiType;
            foreach(var f in SlimeField.Home.Concat(new[]{SlimeField.Mixed})){
                if(__result.Exists(p=>p.id==f.Prefab))continue;
                string key="STRINGS.UI.SPACEDESTINATIONS.HARVESTABLE_POI."+f.id.ToUpperInvariant()+".";
                Strings.Add(key+"NAME",Pick(f.cn,f.en));
                Strings.Add(key+"DESC",SlimeText.Fmt("这片矿带含有{0}。使用钻头前锥开采，并配备能储存对应物态的货舱。",
                    "Contains {0}. Equip a Drillcone and cargo modules for the harvested materials.",Pick(f.zhList,f.enList))+FieldCurio.Hint(f));
                var type=new POIType(f.id,f.Resources(),src.initialDataBanks,new Dictionary<SimHashes,float>(),
                    src.poiCapacityMin,src.poiCapacityMax,src.poiRechargeMin,src.poiRechargeMax,
                    true,src.orbitalObject,src.maxNumOrbitingObjects,src.requiredDlcIds,src.forbiddenDlcIds);
                __result.Add(new POI(f.anim,type));
            }
        }
    }
}
