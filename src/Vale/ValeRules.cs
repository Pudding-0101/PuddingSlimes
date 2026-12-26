using System;

namespace Pudding.Slimes
{
    // Deliberately no balance defaults. Supply approved values in Configure()
    // in a separate partial file. Configuration is fixed for the session.
    internal static partial class ValeRules
    {
        internal const string Berry="PuddingBubbleberryPlant", Fruit="PuddingBubbleberry";
        internal const string Nutrient="PuddingBasicNutrient", Bell="PuddingDewbell";
        internal const string Root="PuddingStickyTuberPlant", Tuber="PuddingStickyTuber";
        internal const string Statue="PuddingGelstoneStatue";
        internal const float NormalKg=20f, LowK=283.15f, HighK=298.15f;
        internal enum Light { Dark, Shade, Wilt, Undecided }
        internal static float? BerryCycles { get; set; }
        internal static int? BerryYield { get; set; }
        internal static bool? WiltAt500 { get; set; }
        internal static float? ShadeKg { get; set; }
        internal static int? BellDecor { get; set; }
        internal static int? BloomDecor { get; set; }
        internal static int? DecorRadius { get; set; }
        internal static int? TriggerRadius { get; set; }
        internal static float? CloseDelaySeconds { get; set; }
        internal static bool? WildOnly { get; set; }
        internal static int? TuberKcal { get; set; }
        internal static int? TuberQuality { get; set; }
        // Zero means nonperishable. Null means unresolved.
        internal static float? TuberShelfCycles { get; set; }
        internal static int? StatueHP { get; set; }
        internal static float? CarveBuildSeconds { get; set; }
        internal static float? StoneMeltingK { get; set; }
        internal static float? StoneKg { get; set; }
        internal static string StatueTech { get; set; }
        internal static int? StoneDecor { get; set; }
        internal static int? StatueRadius { get; set; }
        internal static int[] CarvingBonuses { get; set; }
        static ValeRules(){Configure();}
        static partial void Configure();
        internal static bool BerryReady=>BerryCycles>0 && BerryCycles<float.MaxValue/600 &&
            BerryYield>0 && WiltAt500.HasValue && ShadeKg>=0 && ShadeKg<float.MaxValue/600;
        internal static bool BellReady=>BellDecor.HasValue && BloomDecor>BellDecor &&
            DecorRadius>0 && TriggerRadius>0 && CloseDelaySeconds>=0 && CloseDelaySeconds<float.MaxValue;
        internal static bool TuberReady=>WildOnly==true && TuberKcal>0 && TuberQuality.HasValue &&
            TuberShelfCycles>=0 && TuberShelfCycles<float.MaxValue/600;
        internal static bool StatueReady=>StatueHP>0 && CarveBuildSeconds>0 && CarveBuildSeconds<float.MaxValue &&
            StoneMeltingK>0 && StoneMeltingK<float.MaxValue && StoneKg>0 && StoneKg<float.MaxValue && StatueTech!=null &&
            StoneDecor.HasValue && StatueRadius>0 && CarvingBonuses?.Length==3;
        // Match native prefab IDs only. Never reinterpret another plant by its name or biome.
        internal static string Replacement(string original,bool berry,bool bell,bool tuber)
        {
            switch(original){
                case "PrickleFlower":return berry?Berry:null;
                case "PrickleFlowerSeed":return berry?Berry+"Seed":null;
                case "PrickleGrass":return bell?Bell:null;
                case "PrickleGrassSeed":return bell?Bell+"Seed":null;
                case "BasicForagePlantPlanted":return tuber?Root:null;
                case "BasicForagePlant":return tuber?Tuber:null;
                default:return null;
            }
        }
        internal static Light Lighting(int lux,bool? at500)
        {
            if(lux<=0)return Light.Dark;
            if(lux<500)return Light.Shade;
            if(lux>500)return Light.Wilt;
            return !at500.HasValue ? Light.Undecided : at500.Value ? Light.Wilt : Light.Shade;
        }
        internal static float GrowthFactor(Light light)
        {
            switch(light){
                case Light.Dark:return 1f;
                case Light.Shade:return .5f;
                case Light.Wilt:return 0f;
                default:throw new InvalidOperationException("500 lux is undecided");
            }
        }
        internal static string Carving(int grade)
        {
            switch(grade){case 1:return "blue";case 2:return "firefly";case 3:return "cat";default:return null;}
        }
        internal static bool Finished(string stage)=>stage==Statue+"_blue" ||
            stage==Statue+"_firefly" || stage==Statue+"_cat";
        internal static bool Bloom(bool present,bool wilted,float dt,float delay,ref float left)
        {
            if(wilted){left=0;return false;}
            if(present){left=delay;return true;}
            left=Math.Max(0,left-dt);
            return left>0;
        }
    }
}
