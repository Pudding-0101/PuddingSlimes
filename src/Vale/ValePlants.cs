using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using V=Pudding.Slimes.ValeRules;

namespace Pudding.Slimes
{
    // Register food before the adult and hatchling diet passes. Empty lists are
    // intentional until the associated design has all required numbers.
    [EntityConfigOrder(1)]
    public sealed class ValePlants : IMultiEntityConfig
    {
        private sealed class SeedDlc : IHasDlcRestrictions
        {
            public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
            public string[] GetForbiddenDlcIds()=>null;
        }
        internal static bool CanBerry=>Chemistry.ValeSoil.CanBerry;
        public List<GameObject> CreatePrefabs()
        {
            var list=new List<GameObject>();
            if(CanBerry)
                list.Add(Plant(true));
            if(V.BellReady)list.Add(Plant(false));
            if(V.TuberReady){list.Add(Food());list.Add(Forage());}
            return list;
        }
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
        static string Label(string id,string name,string desc,string key)
        {
            string linked=STRINGS.UI.FormatAsLink(name,CodexCache.FormatLinkID(id));
            Strings.Add(key+".NAME",linked);
            Strings.Add(key+".DESC",desc);
            return linked;
        }
        static GameObject Plant(bool berry)
        {
            string id=berry?V.Berry:V.Bell, seedId=id+"Seed";
            string key="STRINGS.CREATURES.SPECIES."+id.ToUpperInvariant();
            string desc=berry?
                Pick("宽叶为果串遮光。黑暗中生长最快，微光下叶片收缩，生长速度减半。强光会使植株萎蔫。",
                    "Broad leaves shade the berries. Growth is fastest in darkness. Dim light folds the leaves and halves growth. Bright light causes wilting."):
                Pick("附近有史莱姆或雕好的史莱姆雕像时，花朵会绽放，提升周围的装饰度。",
                    "Blooms near a Slime or a finished Slime Sculpture, increasing nearby Decor.");
            string growth=berry?Pick("适温 10～25 ℃。人工种植时，黑暗中每周期消耗 20 千克初级营养液。采收后可再次结果。",
                "Grows at 10–25 °C. A farmed plant uses 20 kg of Basic Nutrient Solution per cycle in darkness. Fruits again after harvest."):desc;
            string name=Label(id,berry?Pick("泡泡莓植株","Bubbleberry Bush"):Pick("垂露铃","Dewbell"),desc,key);
            Strings.Add(key+".DOMESTICATEDDESC",growth);
            string seedName=Label(seedId,berry?Pick("泡泡莓种子","Bubbleberry Seed"):Pick("垂露铃种子","Dewbell Seed"),
                growth,"STRINGS.CREATURES.SPECIES.SEEDS."+id.ToUpperInvariant());
            string bank=berry?"pudding_bubbleberry":"pudding_dewbell";
            var anim=Assets.GetAnim(bank+"_kanim");
            int height=berry?2:1;
            var decor=berry?TUNING.DECOR.BONUS.TIER1:DewbellBloom.Decor(false);
            var go=EntityTemplates.CreatePlacedEntity(id,name,desc,1f,anim,berry?"idle_empty":"grow_seed",
                Grid.SceneLayer.BuildingFront,1,height,decor);
            var harvest=berry?new Crop.CropVal(V.Fruit,V.BerryCycles.Value*600f,V.BerryYield.Value,true):null;
            // Keep the native counterpart's general survival envelope.
            EntityTemplates.ExtendEntityToBasicPlant(go,harvest,temperature_warning_low:V.LowK,
                temperature_warning_high:berry?V.HighK:303.15f,
                safe_elements:new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},
                can_tinker:berry,max_radiation:berry?4600f:900f,baseTraitId:id+"Original",baseTraitName:name);
            if(berry){
                EntityTemplates.ExtendPlantToIrrigated(go,new PlantElementAbsorber.ConsumeInfo{
                    tag=TagManager.Create(V.Nutrient),massConsumptionRate=V.NormalKg/600f});
                go.AddOrGet<StandardCropPlant>().anims=new StandardCropPlant.AnimSet{
                    grow="grow",grow_pst="grow_pst",idle_full="idle_full",harvest="harvest",
                    wilt_base="wilt",wilt_recover_base="wilt_recover",waning="waning"};
                go.AddOrGet<BerryLight>();
            }else{
                var grass=go.AddOrGet<PrickleGrass>();
                grass.positive_decor_effect=decor;
                grass.negative_decor_effect=TUNING.BUILDINGS.DECOR.NONE;
                go.AddOrGetDef<DecorPlantMonitor.Def>();
                go.AddOrGet<DewbellBloom>();
            }
            var seed=EntityTemplates.CreateAndRegisterSeedForPlant(go,new SeedDlc(),
                berry?SeedProducer.ProductionType.Harvest:SeedProducer.ProductionType.Hidden,
                seedId,seedName,growth,Assets.GetAnim(bank+"_seed_kanim"),
                additionalTags:new List<Tag>{berry?GameTags.CropSeed:GameTags.DecorSeed},
                domesticatedDescription:growth);
            EntityTemplates.CreateAndRegisterPreviewForPlant(seed,id+"_preview",anim,"place",1,height);
            return go;
        }
        static GameObject Food()
        {
            string desc=Pick("湿谷出产的糯泥薯不会腐败。复制人和六种初始史莱姆都可以直接食用。",
                "Sticky Tubers from Slime Vale never spoil. Duplicants and all six starter Slimes can eat them raw.");
            string name=Label(V.Tuber,Pick("糯泥薯","Sticky Tuber"),desc,"STRINGS.ITEMS.FOOD."+V.Tuber.ToUpperInvariant());
            float days=V.TuberShelfCycles.Value;
            var info=EdiblesManager.GetFoodInfo(V.Tuber) ?? new EdiblesManager.FoodInfo(V.Tuber,
                V.TuberKcal.Value*1000f,V.TuberQuality.Value,255.15f,277.15f,days*600f,days>0,false);
            var go=EntityTemplates.CreateLooseEntity(V.Tuber,name,desc,1f,false,
                Assets.GetAnim("pudding_item_stickytuber_kanim"),"object",Grid.SceneLayer.Front,
                EntityTemplates.CollisionShape.CIRCLE,.4f,.4f,true);
            return EntityTemplates.ExtendEntityToFood(go,info);
        }
        static GameObject Forage()
        {
            string desc=Pick("采集后获得糯泥薯。","Harvest to collect a Sticky Tuber.");
            string name=Label(V.Root,Pick("糯泥薯植株","Sticky Tuber Plant"),desc,
                "STRINGS.CREATURES.SPECIES."+V.Root.ToUpperInvariant());
            var go=EntityTemplates.CreatePlacedEntity(V.Root,name,desc,100f,Assets.GetAnim("pudding_stickytuber_kanim"),
                "idle",Grid.SceneLayer.BuildingBack,1,1,TUNING.DECOR.BONUS.TIER1);
            go.AddOrGet<SimTemperatureTransfer>();
            go.AddOrGet<OccupyArea>().objectLayers=new[]{ObjectLayer.Building};
            go.AddOrGet<EntombVulnerable>();
            go.AddOrGet<DrowningMonitor>();
            go.AddOrGet<Prioritizable>();
            go.AddOrGet<Uprootable>();
            go.AddOrGet<UprootedMonitor>();
            go.AddOrGet<Harvestable>();
            go.AddOrGet<HarvestDesignatable>();
            go.AddOrGet<SeedProducer>().Configure(V.Tuber,SeedProducer.ProductionType.DigOnly);
            go.AddOrGet<BasicForagePlantPlanted>().Pre_Death_Anim="harvest";
            return go;
        }
    }
}
