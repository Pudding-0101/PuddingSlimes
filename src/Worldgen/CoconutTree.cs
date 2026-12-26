using HarmonyLib;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Maturity is the native saved amount (0..16). A harvested palm keeps the first ten
    // cycles of growth, so both wild growth and growth modifiers use the same clock.
    public sealed class CoconutTree : KMonoBehaviour
    {
        internal const float Trunk=10f, Fruit=6f, First=Trunk+Fruit, Wood=300f;
        internal const int Cluster=3;
        internal const float WaterKg=40f, SandKg=10f;
        const string Bank="pudding_coconut_tree_kanim";
        [Serialize] bool mature;
        [Serialize] bool removed;

        internal static CellOffset[] Footprint()=>new[]{
            new CellOffset(0,0),new CellOffset(0,1),
            new CellOffset(-1,2),new CellOffset(0,2),new CellOffset(1,2),
            new CellOffset(-1,3),new CellOffset(0,3),new CellOffset(1,3)
        };

        internal static GameObject Create(GameObject fruit)
        {
            string care=Pick(
                $"每周期消耗 {WaterKg} kg 污染水和 {SandKg} kg 沙子。人工种植第 10 周期主干成熟，第 16 周期首熟，此后每 6 周期结 3 颗。野生生长期为四倍。熟果 1 周期后自动掉落。",
                $"Requires {WaterKg} kg of Polluted Water and {SandKg} kg of Sand per cycle. The trunk matures in 10 cycles. Harvest three Coconuts after 16 cycles, then every 6. Wild growth takes four times as long. Ripe fruit falls after one cycle.");
            string desc=Pick("硫磺海沙岸上的果树。整颗椰子可播种。采果后树干保留，挖除成熟树干可获得 300 kg 木材。",
                "A palm from the shores of the Sulfur Sea. Plant a whole Coconut to grow a new tree. The trunk survives harvest. Uproot a mature palm for 300 kg of Lumber.");
            string name=LemonPlant.Register(Dewdrop.Palm,Pick("椰子树","Coconut Palm"),desc,care);
            var art=Assets.GetAnim(Bank);
            var tree=EntityTemplates.CreatePlacedEntity(Dewdrop.Palm,name,desc,Wood,art,"idle_empty",
                Grid.SceneLayer.Building,3,4,default(EffectorValues),default(EffectorValues),SimHashes.Creature,null,301.15f);
            EntityTemplates.ExtendEntityToBasicPlant(tree,new Crop.CropVal(Goods.Coconut,First*600f,Cluster,true),
                258.15f,293.15f,313.15f,398.15f,
                new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},
                pressure_warning_low:.15f,can_drown:true,should_grow_old:true,max_age:600f,
                baseTraitId:Dewdrop.Palm+"Original",baseTraitName:name);
            tree.GetComponent<OccupyArea>().SetCellOffsets(Footprint());
            tree.AddOrGet<StandardCropPlant>().anims=new StandardCropPlant.AnimSet(StandardCropPlant.defaultAnimSet){
                wilt_recover_base="recover"
            };
            tree.AddOrGet<CoconutTree>();
            EntityTemplates.ExtendPlantToIrrigated(tree,new[]{new PlantElementAbsorber.ConsumeInfo{
                tag=ElementLoader.FindElementByHash(SimHashes.DirtyWater).tag,massConsumptionRate=WaterKg/600f}});
            EntityTemplates.ExtendPlantToFertilizable(tree,new[]{new PlantElementAbsorber.ConsumeInfo{
                tag=ElementLoader.FindElementByHash(SimHashes.Sand).tag,massConsumptionRate=SandKg/600f}});

            // The whole 4 kg cooking ingredient also serves as the crop seed.
            // Creating a second registered seed prefab would duplicate its ID and default to 1 kg.
            const string key="STRINGS.CREATURES.SPECIES.SEEDS.PUDDINGCOCONUTTREE.";
            Strings.Add(key+"NAME",Pick("椰子","Coconut"));
            Strings.Add(key+"DESC",Pick("整颗椰子可播种。在厨房备料台开壳后，椰肉可生吃或榨成椰汁酿酒。","Plant whole Coconuts. Crack them at a Kitchen Prep Table to eat the flesh or press it for brewing."));
            var seed=fruit.AddOrGet<PlantableSeed>();
            seed.PlantID=new Tag(Dewdrop.Palm);
            seed.direction=SingleEntityReceptacle.ReceptacleDirection.Top;
            seed.domesticatedDescription=care;
            fruit.AddTag(GameTags.CropSeed);
            fruit.AddTag(GameTags.PedestalDisplayable);
            if(tree.TryGetComponent<MutantPlant>(out var plant)){
                fruit.AddOrGet<MutantPlant>().SpeciesID=plant.SpeciesID;
                var compost=fruit.GetComponent<Compostable>();
                if(compost!=null && compost.compostPrefab!=null)
                    compost.compostPrefab.AddOrGet<MutantPlant>().SpeciesID=plant.SpeciesID;
            }
            tree.AddOrGet<SeedProducer>().Configure(Goods.Coconut,SeedProducer.ProductionType.Crop,0);
            var preview=EntityTemplates.CreateAndRegisterPreviewForPlant(fruit,Dewdrop.Palm+"_preview",art,"place",3,4);
            preview.GetComponent<OccupyArea>().SetCellOffsets(Footprint());
            return tree;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Growing registers its reset in OnPrefabInit. This runs after it for both
            // harvesting and native old-age drop. StandardCropPlant alone spawns the crop.
            Subscribe((int)GameHashes.Harvest,Picked);
            Subscribe((int)GameHashes.Uprooted,Felled);
            // Growing.grown.idle explicitly zeroes maturity again after auto-harvest.
            // Grow fires as the next growing state starts. Also cover a save between those ticks.
            Subscribe((int)GameHashes.Grow,RetainTrunk);
            RetainTrunk(null);
        }

        void Picked(object data)
        {
            if(removed)return;
            mature=true;
            GetComponent<Growing>().OverrideMaturityLevel(Trunk/First);
        }

        internal static bool NeedsTrunk(bool harvested,float growth)=>harvested && growth<Trunk/First;
        void RetainTrunk(object data)
        {
            if(removed || !mature)return;
            var growing=GetComponent<Growing>();
            if(NeedsTrunk(mature,growing.PercentGrown()))growing.OverrideMaturityLevel(Trunk/First);
        }

        internal static bool HasWood(bool harvested,float growth)=>harvested || growth>=Trunk/First;
        void Felled(object data)
        {
            if(removed || !(data is Uprootable))return;
            removed=true;
            if(HasWood(mature,GetComponent<Growing>().PercentGrown()))
                Goods.Drop(WoodLogConfig.ID,transform.GetPosition(),Wood,GetComponent<PrimaryElement>().Temperature);
        }

        internal static bool Whole(GameObject fruit)=>fruit.GetComponent<PrimaryElement>().Units>=1f;
    }

    // Old saves can contain partly eaten coconuts. A fragment cannot grow a tree.
    [HarmonyPatch(typeof(PlantableSeed),nameof(PlantableSeed.TryPlant))]
    static class CoconutWildSeed
    {
        static bool Prefix(PlantableSeed __instance)=>__instance.PlantID!=Dewdrop.Palm || CoconutTree.Whole(__instance.gameObject);
    }

    [HarmonyPatch(typeof(SingleEntityReceptacle),"OnDepositObject")]
    static class CoconutFarmSeed
    {
        static bool Prefix(SingleEntityReceptacle __instance,GameObject depositedObject,Storage ___storage)
        {
            if(!(__instance is PlantablePlot) || depositedObject==null ||
                depositedObject.PrefabID()!=Goods.Coconut || CoconutTree.Whole(depositedObject))return true;
            __instance.CancelActiveRequest();
            if(___storage!=null && ___storage.items.Contains(depositedObject))___storage.Drop(depositedObject);
            return false;
        }
    }
}
