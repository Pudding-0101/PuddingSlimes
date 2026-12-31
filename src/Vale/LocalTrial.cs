using UnityEngine;

namespace Pudding.Slimes
{
    // ValeNext only. All non-final values for the local playtest live here.
    internal static partial class ValeRules
    {
        static partial void Configure()
        {
            BerryCycles=3; BerryYield=1; WiltAt500=false; ShadeKg=10;
            BellDecor=15; BloomDecor=25; DecorRadius=3; TriggerRadius=3; CloseDelaySeconds=10;
            WildOnly=true; TuberKcal=800; TuberQuality=-1; TuberShelfCycles=0;
            StatueHP=30; CarveBuildSeconds=30; StoneMeltingK=1483; StoneKg=200; StatueTech="";
            StoneDecor=5; StatueRadius=3; CarvingBonuses=new[]{5,10,20};
        }
    }

    internal static partial class LemonRules
    {
        internal static float TrunkTime=>7.5f*Cycle;
        internal static float NutrientKg=>20;
        internal static float SulfurKg=>5;
        internal static float MinTemp=>288.15f;
        internal static float MaxTemp=>308.15f;
    }

    public sealed partial class PuddingPuffpodConfig
    {
        static partial void ResolveCultivation(ref Cultivation settings)
        {
            settings=new Cultivation(2400,40,SeedProducer.ProductionType.Harvest,1,
                SlimeText.Fmt("15～35 ℃，人工种植时每周期消耗 {0} kg 含硫海水。每 4 周期产 40 kg 植物纤维。",
                    "15–35 °C. Uses {0} kg of Sulfurous Seawater per cycle when farmed. Yields 40 kg of Plant Fiber every 4 cycles.",SeaKg),
                (plant,crop,name)=>{
                    EntityTemplates.ExtendEntityToBasicPlant(plant,crop,253.15f,288.15f,308.15f,373.15f,
                        new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},
                        can_drown:false,can_tinker:true,baseTraitId:PlantId+"Original",baseTraitName:name);
                    EntityTemplates.ExtendPlantToIrrigated(plant,new PlantElementAbsorber.ConsumeInfo{
                        tag=TagManager.Create(Chemistry.Seawater.Sea),massConsumptionRate=SeaKg/600f});
                });
        }
    }
}
namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeSoil
    {
        static partial void Configure(){ DirtFraction=.25; }
    }
    internal static partial class WetChemSettings
    {
        static partial void Configure()
        {
            Setup(Bench,200,"Metal");
            Setup(Tank,200,"Metal");
            Setup(Still,400,"RefinedMetal");
            Reactor.MeltK=1600; // Conventional template field. Native melting follows the primary alloy.
            DissolveSeconds=30; DiluteSeconds=40; FlocSeconds=20;
            SettleSeconds=300; AcceleratedSeconds=20; TankOutputKgS=10; TankOutlet=new CellOffset(1,0);
            Watts=2000; HeatSeconds=20; DistillSeconds=40;
            HeaterKDTUPerSecond=Watts*WetSeparation.HeatPerWatt;
            CoolantBufferKg=10; CoolantKgS=10; ProductKgS=10; CoolantLimitK=368.15f;
        }
        static void Setup(Build spec,float kg,string tag)
        {
            spec.HP=60; spec.Seconds=30; spec.MeltK=1600;
            spec.Materials=new[]{tag}; spec.Mass=new[]{kg};
        }
    }
}
