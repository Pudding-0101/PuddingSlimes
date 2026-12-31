using System;
using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // The mod manifest limits multi-entity configs to Spaced Out.
    [EntityConfigOrder(1)]
    public sealed partial class PuddingPuffpodConfig : IMultiEntityConfig
    {
        public const string PlantId = "PuddingPuffpod";
        public const string SeedId = "PuddingPuffpodSeed";
        public const string FiberId = "PuddingPlantFiber";
        internal const float SeaKg = 40f;

        private sealed class SeedDlc : IHasDlcRestrictions
        {
            public string[] GetRequiredDlcIds() => DlcManager.EXPANSION1;
            public string[] GetForbiddenDlcIds() => null;
        }

        // No inferred crop rate, seed yield, environment or fertilizer. The companion
        // partial must provide the complete farming policy before this can go live.
        internal sealed class Cultivation
        {
            internal readonly float Seconds;
            internal readonly int Kilograms, SeedCount;
            internal readonly SeedProducer.ProductionType SeedMode;
            internal readonly string Description;
            internal readonly Action<GameObject, Crop.CropVal, string> ConfigurePlant;

            internal Cultivation(float seconds, int kilograms, SeedProducer.ProductionType seedMode,
                int seedCount, string description, Action<GameObject, Crop.CropVal, string> configurePlant)
            {
                if (!(seconds > 0f) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
                if (kilograms <= 0) throw new ArgumentOutOfRangeException(nameof(kilograms));
                if (seedCount < 0) throw new ArgumentOutOfRangeException(nameof(seedCount));
                if (string.IsNullOrEmpty(description)) throw new ArgumentException(nameof(description));
                Seconds = seconds;
                Kilograms = kilograms;
                SeedMode = seedMode;
                SeedCount = seedCount;
                Description = description;
                ConfigurePlant = configurePlant ?? throw new ArgumentNullException(nameof(configurePlant));
            }
        }

        static partial void ResolveCultivation(ref Cultivation settings);

        public List<GameObject> CreatePrefabs()
        {
            var prefabs = new List<GameObject>();
            var fiberArt = Assets.GetAnim("pudding_plant_fiber_kanim");
            if (fiberArt == null) return prefabs;
            prefabs.Add(CreateFiber(fiberArt));
            Cultivation settings = null;
            ResolveCultivation(ref settings);
#if !PUDDING_PUFFPOD_PREVIEW
            if (settings == null) return prefabs;
#endif
            var art = Assets.GetAnim("pudding_puffpod_kanim");
            var seedArt = Assets.GetAnim("pudding_puffpod_seed_kanim");
            if (art != null && seedArt != null)
                prefabs.Add(CreatePlant(art, seedArt, settings));
            return prefabs;
        }

        private static GameObject CreateFiber(KAnimFile art)
        {
            string name = STRINGS.UI.FormatAsLink(Pick("植物纤维", "Plant Fiber"), CodexCache.FormatLinkID(FiberId));
            string desc = Pick("绒囊蒲的柔软纤维，可编织滤网、制备植物混合液或包装火药。不能替代芦苇纤维。", "Soft Puffpod fibers used to weave Filter Mesh, make Plant Blend and package gunpowder. Cannot replace Reed Fiber.");
            const string key = "STRINGS.ITEMS.INDUSTRIAL_PRODUCTS.PUDDINGPLANTFIBER.";
            Strings.Add(key + "NAME", name);
            Strings.Add(key + "DESC", desc);
            // One kilogram per unit for native Crop and mass splitting. No fabric aliases.
            var item = EntityTemplates.CreateLooseEntity(FiberId, name, desc, 1f, false, art, "object",
                Grid.SceneLayer.Ore, EntityTemplates.CollisionShape.RECTANGLE, .65f, .5f, true);
            item.AddOrGet<EntitySplitter>();
            item.AddOrGet<SimpleMassStatusItem>();
            item.AddTag(GameTags.IndustrialIngredient);
            return item;
        }

        private static GameObject CreatePlant(KAnimFile art, KAnimFile seedArt, Cultivation settings)
        {
            string name = STRINGS.UI.FormatAsLink(Pick("绒囊蒲", "Puffpod"), CodexCache.FormatLinkID(PlantId));
            string desc = Pick("绒囊蒲的两枚橙色果囊先后裂开，露出成团的白色纤维。采收后，叶丛会重新抽茎。",
                "Two orange pods split open in turn, revealing tufts of white fiber. New stalks emerge from the leaves after harvest.");
            string seedName = STRINGS.UI.FormatAsLink(Pick("绒囊蒲种子", "Puffpod Seed"), CodexCache.FormatLinkID(SeedId));
            string seedDesc = Pick("这种种子能长成绒囊蒲。", "This seed grows into a Puffpod.");
            string care = settings?.Description ?? Pick("外观预览，暂不生长或产出。", "Art preview only. No growth or yield.");
            const string plantKey = "STRINGS.CREATURES.SPECIES.PUDDINGPUFFPOD.";
            const string seedKey = "STRINGS.CREATURES.SPECIES.SEEDS.PUDDINGPUFFPOD.";
            Strings.Add(plantKey + "NAME", name);
            Strings.Add(plantKey + "DESC", desc);
            Strings.Add(plantKey + "DOMESTICATEDDESC", care);
            Strings.Add(seedKey + "NAME", seedName);
            Strings.Add(seedKey + "DESC", seedDesc);
            var plant = EntityTemplates.CreatePlacedEntity(PlantId, name, desc, 1f, art,
                settings == null ? "idle_full" : "idle_empty", Grid.SceneLayer.BuildingFront, 1, 3, default(EffectorValues));
            if (settings == null)
            {
                // Visual test only. No growing, harvesting, irrigation or fertilizer.
                EntityTemplates.ExtendEntityToBasicPlant(plant, (Crop.CropVal)null, can_tinker: false,
                    baseTraitId: PlantId + "Original", baseTraitName: name);
            }
            else
            {
                var crop = new Crop.CropVal(FiberId, settings.Seconds, settings.Kilograms, true);
                // The supplied callback applies ExtendEntityToBasicPlant and the approved inputs.
                settings.ConfigurePlant(plant, crop, name);
                if (plant.GetComponent<Crop>() == null || plant.GetComponent<Growing>() == null ||
                    plant.GetComponent<Harvestable>() == null)
                    throw new InvalidOperationException("Puffpod cultivation must configure a harvestable crop.");
                plant.AddOrGet<PuffpodRegrowth>();
                plant.AddOrGet<StandardCropPlant>().anims = PuffpodRegrowth.Animations(false);
            }
            // EntityTemplates registers the seed and the placement preview itself.
            var seed = EntityTemplates.CreateAndRegisterSeedForPlant(plant, new SeedDlc(),
                settings?.SeedMode ?? SeedProducer.ProductionType.DigOnly, SeedId, seedName, seedDesc, seedArt,
                numberOfSeeds: settings?.SeedCount ?? 1, additionalTags: new List<Tag> { GameTags.CropSeed },
                domesticatedDescription: care);
            EntityTemplates.CreateAndRegisterPreviewForPlant(seed, PlantId + "_preview", art, "place", 1, 3);
            return plant;
        }

        public void OnPrefabInit(GameObject inst) { }
        public void OnSpawn(GameObject inst) { }
    }

    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    public sealed class PuffpodRegrowth : KMonoBehaviour
    {
        [KSerialization.Serialize] private bool picked;
        private int harvestHandle;
        internal static StandardCropPlant.AnimSet Animations(bool harvested) =>
            new StandardCropPlant.AnimSet
            {
                grow = harvested ? "regrow" : "grow", grow_pst = "grow_pst", idle_full = "idle_full",
                wilt_base = "wilt", wilt_recover_base = "recover", harvest = "harvest", waning = "waning"
            };

        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponent<StandardCropPlant>().anims = Animations(picked);
            harvestHandle = Subscribe((int)GameHashes.Harvest, OnHarvest);
        }

        private void OnHarvest(object data)
        {
            if (picked) return;
            picked = true;
            // Native StandardCropPlant owns the entire yield. Only the visual state changes.
            GetComponent<StandardCropPlant>().anims = Animations(true);
        }

        protected override void OnCleanUp()
        {
            Unsubscribe(ref harvestHandle);
            base.OnCleanUp();
        }
    }
}
