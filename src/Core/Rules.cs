using System;

namespace Pudding.Slimes
{
    internal static class LandingSite
    {
        // Heights are the first free cells above the terrain. A dry platform
        // always beats a submerged one. A narrow peak cannot support the wreck.
        internal static int Choose(int[] heights,bool[] wet,int width,int preferred,Func<int,int,bool> clear)
        {
            int best=-1,bestRank=int.MaxValue;
            int left=(width-1)/2;
            int maxDrop=width==6 ? 2 : 1;
            for(int start=0;start+width<=heights.Length;start++)
            {
                int anchor=start+left,y=heights[anchor];
                if(y<0) continue;
                int drop=0;
                bool submerged=false;
                for(int j=start;j<start+width;j++)
                {
                    if(heights[j]<0 || heights[j]>y ||
                        (j>start && Math.Abs(heights[j]-heights[j-1])>1))
                    {
                        drop=int.MaxValue;
                        break;
                    }
                    drop=Math.Max(drop,y-heights[j]);
                    submerged|=wet[j];
                }
                if(drop>maxDrop) continue;
                // Prefer level ground, then shallow terraces. Even the least
                // level dry site must precede a perfectly flat seabed.
                int rank=(submerged ? maxDrop+1 : 0)+drop;
                if(best>=0 && (rank>bestRank || (rank==bestRank && (y<heights[best] ||
                    (y==heights[best] && Math.Abs(anchor-preferred)>=Math.Abs(best-preferred)))))) continue;
                if(!clear(anchor,y)) continue;
                best=anchor;
                bestRank=rank;
            }
            return best;
        }
    }

    public static class CoreExchange
    {
        public static float Amount(float mass,float available)
        {
            float kg=Math.Min(mass,available);
            return kg>=1f ? kg : 0f;
        }
    }

    public static class Comfort
    {
        public const int DayLux=1000;
        public static bool Chlorophyll(int lux) => lux>=200;
        public static bool Bright(int lux,bool night) => !night && lux>=DayLux*3/2;
        public static bool Irradiated(float rads) => rads>=500;
        public static bool Hungry(float calories,float max) => max>0 && calories<max*.9f;
        internal static bool HungryExpression(float calories,float max,bool dying,bool dormant,string clip) =>
            !dying && !dormant && clip!="sleep_pre" && clip!="sleep_loop" && clip!="sleep_pst" &&
            Hungry(calories,max);
        public static bool Refined(string tag) =>
            tag=="Copper" || tag=="Iron" || tag=="Gold" || tag=="Aluminum" ||
            tag=="Cobalt" || tag=="Nickel" || tag=="Zinc" || tag=="Tungsten" || tag=="PuddingTin" || tag=="PuddingTitanium";
    }

    public static class MealPreference
    {
        public const string RoyalJelly="PuddingRainbowJelly";
        public const int Bonus=2;
        public static float Credit(float remaining,bool preferred,float calories) =>
            preferred && calories>0 ? remaining+calories/1000f : remaining;
        public static float Spend(float remaining,float delta) =>
            delta<0 ? Math.Max(0,remaining+delta/1000f) : remaining;
    }

    public static class QueenProduction
    {
        public const float Duration=5*Rules.Cycle, EnergyFraction=.85f, Happiness=10f;
        [Flags] public enum Pause { None=0, Unavailable=1, LowEnergy=2, LowMood=4 }

        public static Pause Reasons(bool free,float calories,float capacity,float happiness)
        {
            Pause result=free ? Pause.None : Pause.Unavailable;
            if(capacity<=0 || calories<=EnergyFraction*capacity) result|=Pause.LowEnergy;
            if(happiness<Happiness) result|=Pause.LowMood;
            return result;
        }
        public static bool Advance(ref float seconds,float dt,Pause pause)
        {
            if(pause!=Pause.None || dt<=0) return false;
            seconds+=dt;
            if(seconds<Duration) return false;
            seconds-=Duration;
            return true;
        }

        public static string Label(float seconds,Pause pause)
        {
            string state=pause==Pause.None ? SlimeText.Pick("生产中","In production") : (pause&Pause.Unavailable)!=0 ? SlimeText.Pick("暂停","Paused") :
                pause==Pause.LowMood ? SlimeText.Pick("幸福度不足","Low Happiness") : pause==Pause.LowEnergy ? SlimeText.Pick("热量不足","Low energy") : SlimeText.Pick("条件不足","Requirements unmet");
            double percent=Math.Floor(seconds*1000d/Duration)/10d;
            return (SlimeText.Fmt("彩虹核心 {0:0.#}% · {1}","Rainbow Core {0:0.#}% · {1}",percent,state));
        }
    }

    // 纯规则只使用千卡、千克、周期和秒。ONI 的内部热量单位只在适配层换算。
    public static class ReunionRules
    {
        public const float Duration=4.8f;
        public enum Step { Wait, Start, Resume, Continue, Finish }
        public static Step Decide(bool met,float elapsed,bool contact,bool playing)
        {
            if(!met) return contact ? Step.Start : Step.Wait;
            if(elapsed>=Duration) return Step.Wait;
            if(!contact) return Step.Finish;
            return playing ? Step.Continue : Step.Resume;
        }
        public static bool RestoreMet(bool met,bool achievement) => !met && achievement;
        public static bool Touching(int motherWorld,int daughterWorld,float dx,float dy,bool sameRow)
            => motherWorld>=0 && motherWorld==daughterWorld && sameRow &&
               Math.Abs(dx)<=1.5f && Math.Abs(dy)<=.2f;
    }

    public static class HopTiming
    {
        // Navigator runs on SIM_EVERY_TICK. A 30 frame clip leaves the ground
        // at frame 6 and touches down at 23 (zero based).
        public const int Hz = 60;
        public const int LongTicks = 72, ShortTicks = 60;
        public const int RestTicks = 36, BusyRestTicks = 18;
        public const int Frames = 30, Lift = 6, Touch = 23;
        public static int Midpoint => (LongTicks * (Lift + Touch) + 2*Frames - 1) / (2*Frames);
        public static float Progress(int tick, int duration)
        {
            float frame = (float)(tick * Frames) / duration;
            return Math.Max(0f, Math.Min(1f, (frame - Lift) / (Touch - Lift)));
        }

        // The engine completes a step on strictly crossing the target, then
        // snaps to it. Stay a few millimetres short while the body rebounds.
        public static float Speed(float remaining, float span, float fraction, bool finish)
        {
            const float margin = .004f;
            float distance = finish ? remaining + margin : remaining - Math.Max(margin, span*(1f-fraction));
            return Math.Max(0f, distance) * Hz;
        }
    }

    public static class Rules
    {
        public const int ReserveCycles = 5;
        public const float Cycle = 600, Capacity = DailyIntake * ReserveCycles, FirstMeal = Capacity * .9f;
        public const int TenderGelKg=40, TenderKcal=3000, TenderQuality=3, TenderDays=30;
        public const float GelThreshold = 500, DailyIntake = 500;
        public const float BabyAge = 5, InitialLifespan = 50, EggMass = 10;
        public const float EggCost = 2000;
        public const float RawEggKg = 2f, EggGelKg = EggMass - RawEggKg;

        // Viability can expire on a stack. Use its actual mass, not a rounded egg count.
        public static void SplitEgg(float mass, out float rawEgg, out float gel)
        {
            rawEgg = mass * (RawEggKg / EggMass);
            gel = mass - rawEgg;
        }

        public static float GelKg(float kcal) => kcal / 50f;
        public static float DailyKcal(bool baby) => baby ? DailyIntake / 10 : DailyIntake;
        public static bool WantsFood(float kcal, bool waiting, bool splitting, float threshold=FirstMeal)
            => !splitting && (kcal < threshold || (waiting && kcal == threshold));

        public static bool Reproduces(float age, float life, bool wild, float happiness)
            => life!=150 && !wild && age >= BabyAge && age < life - 1 && happiness > -10;

        public static int Count(bool wild, double happySeconds, int years)
        {
            if (wild || years == 150) return 1;
            double span = (years - 1 - BabyAge) * Cycle;
            return happySeconds >= span * .9 ? 4 : happySeconds >= span * .5 ? 3 : 2;
        }

        public enum Phase { Growing, Failed, Waiting, Splitting }

        // HappinessMonitor distinguishes Miserable (<= -10) from Glum.
        // Only Confined blocks the start; ordinary overcrowding is not a veto.
        public static bool CanBeginSplit(float happiness,bool confined) => happiness > -10f && !confined;

        // 进入准备期只抽取一次快照。被捆绑时仍会锁定结果，获释前不得进入分裂。
        public static Phase Advance(Phase phase, double age, int years, bool wild,
            float happiness, double happySeconds, float kcal, bool carried, ref int locked, float threshold=FirstMeal, bool confined=false)
        {
            if (age < years - 1 || age >= years || phase == Phase.Failed || phase == Phase.Splitting)
                return phase;
            if (phase == Phase.Growing)
            {
                if (!wild && years != 150 && happiness < 1) return Phase.Failed;
                locked = Count(wild, happySeconds, years);
                phase = Phase.Waiting;
            }
            return !carried && CanBeginSplit(happiness,confined) &&
                (wild || years == 150 || kcal > threshold) ? Phase.Splitting : phase;
        }

        public readonly struct Loot
        {
            public readonly int Eggs, Core, Gel;
            public Loot(int eggs, int core, int gel) { Eggs = eggs; Core = core; Gel = gel; }
        }

        public static Loot RoyalDrops(bool queen) => new Loot(0,10,queen ? 390 : 90);

        public static Loot Drops(bool baby, bool pudding, bool natural, Phase phase, int locked)
        {
            if (baby) return new Loot(0,0,10);
            int n = natural && phase == Phase.Splitting ? locked : 0;
            if (n < 0 || n > 4) throw new ArgumentOutOfRangeException(nameof(locked));
            return new Loot(n, pudding ? 0 : 10, (pudding ? 100 : 90) - n * 10);
        }

        public const float TakeoffFoam=28f;
        public static bool Moisture(float kg, bool brine) => kg > (brine ? 385f : 350f);
        public static bool FrostComfort(float kelvin) => kelvin >= 243.15f && kelvin <= 259.15f;

        public static double JoyProbability(double happiness, double seconds)
        {
            if (happiness < 8 || seconds <= 0) return 0;
            double x = Math.Min(13, happiness) - 8;
            return 1 - Math.Pow(1 - (.20 + .06*x - .004*x*x), seconds / Cycle);
        }
        public static int ProjectedCount(bool wild,double happySeconds,double age,int life=50)
        {
            if(wild || life==150) return 1;
            double span=Math.Max(0,Math.Min(life-6,age-BabyAge))*Cycle;
            if(span<=0) return 2;
            return happySeconds>=.9*span ? 4 : happySeconds>=.5*span ? 3 : 2;
        }
    }

    public readonly struct Gift
    {
        public readonly string Material;
        public readonly int Weight;
        public readonly float Kg;
        public Gift(string material,int weight,float kg)
        { Material=material; Weight=weight; Kg=kg; }
        public static Gift[] Pool(string species)
        {
            switch(species)
            {
                case "Blue": return new Gift[]{new Gift("SandStone",20,10),new Gift("Sand",15,10),new Gift("Dirt",15,10),
                    new Gift("Algae",15,2.5f),new Gift("Carbon",12,2.5f),new Gift("Cuprite",12,2),
                    new Gift("Fertilizer",6,1),new Gift("OxyRock",5,1)};
                case "Verdant": return new Gift[]{new Gift("IgneousRock",30,10),new Gift("Dirt",25,10),
                    new Gift("WoodLog",25,2.5f),new Gift("AluminumOre",15,2),new Gift("OxyRock",5,1)};
                case "Mud": return new Gift[]{new Gift("SedimentaryRock",20,10),new Gift("Dirt",15,10),
                    new Gift("ToxicSand",15,10),new Gift("Mud",15,5),new Gift("ToxicMud",12,5),
                    new Gift("Cobaltite",12,2),new Gift("Fertilizer",6,1),new Gift("Fossil",5,1)};
                case "Frost": return new Gift[]{new Gift("Ice",30,5),new Gift("Snow",25,5),new Gift("Dirt",20,10),
                    new Gift("Cinnabar",15,2),new Gift("OxyRock",10,1)};
                case "Amber": return new Gift[]{new Gift("Shale",22,10),new Gift("Peat",20,2.5f),new Gift("Dirt",15,10),
                    new Gift("Algae",15,2.5f),new Gift("NickelOre",15,2),new Gift("Fertilizer",8,1),new Gift("OxyRock",5,1)};
                case "Tidal": return new Gift[]{new Gift("SiltStone",20,10),new Gift("Sand",20,10),new Gift("Salt",15,5),
                    new Gift("Dirt",15,10),new Gift("ZincOre",15,2),new Gift("Sulfur",10,2.5f),new Gift("OxyRock",5,1)};
                case "Mossy": return new[]{new Gift("BasicFabric",100,.1f)};
                case "Smooth": return new[]{new Gift("Obsidian",100,10)};
                case "Firefly": return new[]{new Gift("Phosphorus",100,1)};
                case "Resin": return new[]{new Gift("Polypropylene",100,1)};
                case "BlazingSteel": return new[]{new Gift("RefinedCarbon",100,5)};
                case "Gamma": return new[]{new Gift("SolidNuclearWaste",100,1)};
                case "Bubble": case "ChargedPop": case "Pop": case "Cat": case "Lightning": case "Starlight": case "Experiment": case "Pudding": return Array.Empty<Gift>();
                default: throw new ArgumentOutOfRangeException(nameof(species));
            }
        }
        public static Gift Pick(Gift[] choices,int draw)
        {
            if(draw<0) throw new ArgumentOutOfRangeException(nameof(draw));
            foreach(var gift in choices)
            {
                if(draw<gift.Weight) return gift;
                draw-=gift.Weight;
            }
            throw new ArgumentOutOfRangeException(nameof(draw));
        }
    }

    public static class UltimateRules
    {
        // Keep the 1,500 kcal headroom for one full night of summoning.
        public const int StarCapacity=NightKcal*Rules.ReserveCycles, MinLux=20000, SkyReserve=StarCapacity-1500;
        public const int DaySeconds=525, NightSeconds=75, SunKcal=2, NightKcal=1000;
        public const double NightRate=(double)NightKcal/NightSeconds;
        public const double FullProgress=.1d;
        public static string StarDescription(bool baby) =>
            (SlimeText.Fmt("白天达到 {0:N0} 勒克斯时，每秒补充 {1} 千卡，日光和灯光都有效。","During the day, sunlight or artificial light of at least {0:N0} lux provides {1} kcal/s. ",MinLux,SunKcal))+
            (SlimeText.Fmt("夜间每秒消耗约 {0:0.00} 千卡，整晚最多消耗 {1:N0} 千卡。","At night, it consumes about {0:0.00} kcal/s, up to {1:N0} kcal per night. ",NightRate,NightKcal))+
            (SlimeText.Fmt("每天照足 {0} 秒即可抵消整晚消耗，最多储存 {1:N0} 千卡。","Just {0} seconds of light offsets a full night's consumption. It can store {1:N0} kcal. ",NightKcal/SunKcal,StarCapacity))+
            (baby ? SlimeText.Pick("成年后才能召唤流星。","Only adults can summon meteors.") :
             (SlimeText.Fmt("夜间可见太空时，只有高于 {0:N0} 千卡的部分在消化时能推进召唤。","At night, summoning advances only while the sky is clear and the Slime spends energy above its {0:N0} kcal reserve. ",SkyReserve))+
             (SlimeText.Fmt("白天达标 {0} 秒且当晚有效消化 {1:N0} 千卡，召唤进度增加 10 个百分点。","With {0} seconds of adequate light and {1:N0} kcal spent above the reserve that night, progress increases by 10 percentage points.",DaySeconds,NightKcal)));

        public static double StarRate(bool paused,bool night,int lux,double stored)
        {
            if(paused) return 0;
            if(night) return stored>0 ? -NightRate : 0;
            return lux>=MinLux && stored<StarCapacity ? SunKcal : 0;
        }
        public static string RateText(double rate) =>
            rate.ToString("+0.##;-0.##;0",System.Globalization.CultureInfo.InvariantCulture)+SlimeText.Pick(" 千卡/秒"," kcal/s");
        public static float Bite(float remaining,float eaten,bool baby) =>
            Math.Max(0,Math.Min(Math.Min(remaining,baby?.5f:5f),(baby?3f:30f)-eaten));
        public static double Resin(double kcal) => Math.Max(0,kcal)*.01;
        public static bool CanVent(double resin) => resin>=100-1e-6;
        public static double AfterVent(double resin) => CanVent(resin) ? Math.Max(0,resin-100) : resin;
        public static double ExposeCore(double seconds,int lux,double dt) =>
            Math.Min(600,seconds+(lux>=100000?dt:0));
        public static bool Rest(bool sleeping,bool empty,bool reachable,double dt,ref double time)
        {
            bool active=sleeping ? reachable : empty && !reachable;
            time=active ? time+dt : 0;
            if(time+1e-6<(sleeping?5:10))return sleeping;
            time=0;
            return !sleeping;
        }
        public static void SkyStep(bool night,bool adult,bool exposed,int lux,double dt,
            ref double kcal,ref double daylight,ref double progress)
        {
            if(!night)
            {
                if(lux>=MinLux) {
                    kcal=Math.Min(StarCapacity,kcal+SunKcal*dt);
                    daylight=Math.Min(DaySeconds,daylight+dt);
                }
                return;
            }
            double used=Math.Min(kcal,(double)NightKcal*dt/NightSeconds);
            double valid=Math.Min(used,Math.Max(0,kcal-SkyReserve));
            if(adult && exposed)progress=Math.Min(1,progress+FullProgress*(daylight/DaySeconds)*valid/NightKcal);
            if(progress>=.99999999)progress=1;
            kcal=Math.Max(0,kcal-used);
        }
        // Only solid payloads from the loot table may be spawned by a saved comet.
        public static bool ValidMeteorElement(string material)
        {
            switch(material)
            {
                case "Tungsten": case "Diamond": case "Graphite": case "Niobium":
                case "Fullerene": case "Iridium": return true;
                default: return false;
            }
        }
        public static Gift Meteor(int roll,bool prehistoric)
        {
            if(roll<0 || roll>=100)throw new ArgumentOutOfRangeException(nameof(roll));
            if(roll<25)return new Gift("Tungsten",25,200);
            if(roll<45)return new Gift("Diamond",20,100);
            if(roll<60)return new Gift("Graphite",15,100);
            if(roll<75 || (roll>=85 && roll<95 && !prehistoric))return new Gift("Niobium",prehistoric?15:25,25);
            if(roll<85)return new Gift("Fullerene",10,10);
            if(roll<95)return new Gift("Iridium",10,25);
            return new Gift("PuddingStarDust",5,5);
        }
    }

    // ExtendEntityToBasicCreature sets body temperature to the comfort midpoint.
    // Keep the original offsets from that midpoint for both life stages (kelvin).
    public static class SmoothTemperature
    {
        public const float Birth=323.15f;
        public const float ComfortLow=Birth-90f, ComfortHigh=Birth+90f;
        public const float LethalLow=Birth-160f, LethalHigh=Birth+390f;
    }

    internal static class LightningDay
    {
        internal static bool Update(bool night,int cycle,float calories,float max,ref int checkedDay,ref bool grumpy)
        {
            if(night){grumpy=false;return false;}
            if(checkedDay!=cycle && max>0){
                grumpy=calories<max*.85f;
                checkedDay=cycle;
            }
            return grumpy;
        }
    }

    public sealed class Species
    {
        public readonly string Key, Name, Favourite;
        public readonly string[] Crops;
        public string Id { get; }
        public string Baby { get; }
        public string Egg { get; }
        public bool Creeper => Key=="Pop" || Key=="ChargedPop";
        public string Anim => Key=="ChargedPop" ? "pudding_pop_charged_slime" : "pudding_" + Key.ToLowerInvariant() + "_slime";
        public bool SeeksMoisture => Bubble || Key=="Blue" || Key=="Verdant" || Key=="Mud" || Key=="Tidal" || Key=="Amber" || Key=="Resin";
        public Rules.Loot Remains(bool baby,bool natural,Rules.Phase phase,int count)
        {
            var loot=Rules.Drops(baby,IsPudding,natural,phase,count);
            return Bubble && !baby ? new Rules.Loot(loot.Eggs,loot.Core,loot.Gel-50) : loot;
        }
        public bool Bubble => Key=="Bubble";
        public bool IsCat => Key=="Cat";
        public bool Cold => Key == "Frost" || IsCat;
        public Species(string key, string name, string favourite, params string[] crops)
        {
            Key = key; Name = key=="Cat" ? SlimeText.Pick("圣诞猫猫","Jinglepaws") : name; Favourite = favourite; Crops = crops;
            Id = "Pudding" + key + "Slime";
            Baby = Id + "Baby";
            Egg = key=="ChargedPop" ? "PuddingPopSlimeCrystal" : Id + "Crystal";
        }
        public static readonly string[] Forage = { "BasicForagePlant", "ForestForagePlant",
            "SwampForagePlant", "IceCavesForagePlant", "GardenForagePlant", "MusselTongue", "PuddingStickyTuber" };
        const string CreeperFavourite="PuddingTNT";
        public static readonly Species[] All = {
            new Species("Blue",SlimeText.Pick("蓝史莱姆","Blue Slime"),"PickledMeal","BasicPlantFood","PrickleFruit","PuddingBubbleberry"),
            new Species("Verdant",SlimeText.Pick("翠绿史莱姆","Verdant Slime"),"PickledMeal","BasicPlantFood"),
            new Species("Mud",SlimeText.Pick("淤泥史莱姆","Mud Slime"),"SwampDelights","SwampFruit"),
            new Species("Frost",SlimeText.Pick("霜晶史莱姆","Frost Slime"),"CookedPikeapple","HardSkinBerry"),
            new Species("Amber",SlimeText.Pick("琥珀史莱姆","Amber Slime"),"SmokedVegetables","GardenFoodPlantFood"),
            new Species("Tidal",SlimeText.Pick("潮汐史莱姆","Tidal Slime"),"Edamame","SaltySticksFood"),
            new Species("Mossy",SlimeText.Pick("绒苔史莱姆","Mossy Slime"),"","Dirt","PuddingPlasticFeed"),
            new Species("Smooth",SlimeText.Pick("光滑史莱姆","Smooth Slime"),"","IronOre","Iron","PuddingSteelFeed"),
            new Species("Firefly",SlimeText.Pick("流萤史莱姆","Firefly Slime"),"FruitCake","PrickleFruit","PuddingBubbleberry","WormSuperFood","GrilledPrickleFruit","Phosphorite"),
            new Species("Resin",SlimeText.Pick("脂晶史莱姆","Resin Slime"),"","PhytoOil","SugarWater","NaturalResin"),
            new Species("BlazingSteel",SlimeText.Pick("炽钢史莱姆","Blazing Steel Slime"),"","IronOre"),
            new Species("Gamma",SlimeText.Pick("伽马史莱姆","Gamma Slime"),"","UraniumOre","EnrichedUranium"),
            new Species("Pudding",SlimeText.Pick("布丁史莱姆","Pudding Slime"),"PuddingCaramelCustard","PuddingPlainCustard",
                "PuddingSlimeJelly","PuddingBerryJelly","PuddingRainbowJelly","PuddingSlimeGummy",
                  "FruitCake","BerryPie","WormSuperFood","Pancakes","SwampFruit","GrilledPrickleFruit"),
            new Species("Starlight",SlimeText.Pick("星辉史莱姆","Starlight Slime"),""),
            new Species("Experiment",SlimeText.Pick("实验体史莱姆","Experiment Slime"),""),
            new Species("Cat",SlimeText.Pick("圣诞猫猫","Jinglepaws"),"FishMeat","Meat","FishMeat","RawEgg","ShellfishMeat","DinosaurMeat"),
            new Species("Lightning",SlimeText.Pick("闪电史莱姆","Lightning Slime"),""),
            new Species("Bubble",SlimeText.Pick("泡泡史莱姆","Bubble Slime"),"","Polypropylene"),
            new Species("Pop",SlimeText.Pick("苦力怕史莱姆","Creeper Slime"),CreeperFavourite,"PuddingGunpowder",CreeperFavourite)
        };
        // All enumerates hatchable lines. The rod-only creature shares Pop's crystal.
        public static readonly Species ChargedPop = new Species("ChargedPop",SlimeText.Pick("闪电苦力怕史莱姆","Lightning Creeper Slime"),CreeperFavourite,CreeperFavourite);
        public static readonly Species[] Creatures = new System.Collections.Generic.List<Species>(All){ChargedPop}.ToArray();
        private static readonly System.Collections.Generic.Dictionary<string, Species> ById = IndexSpecies();
        private static System.Collections.Generic.Dictionary<string, Species> IndexSpecies()
        {
            var index = new System.Collections.Generic.Dictionary<string, Species>(All.Length * 3, StringComparer.Ordinal);
            foreach (var spec in All)
            {
                index.Add(spec.Id, spec);
                index.Add(spec.Baby, spec);
                index.Add(spec.Egg, spec);
            }
            index.Add(ChargedPop.Id,ChargedPop);
            index.Add(ChargedPop.Baby,ChargedPop);
            return index;
        }
        public static Species Lookup(string id) =>
            id != null && ById.TryGetValue(id, out var match) ? match : null;
        // Liquid mass for 500 kcal. Only phyto oil has reduced energy density.
        public static float PlasticMealKg(bool phytoOil) => phytoOil ? 120f : 60f;
        public static float ResinCaloriesPerKg(bool oil) => Rules.DailyIntake*1000f/PlasticMealKg(oil);
        public static float ResinLiquidKg(float kcal,bool oil) => kcal*1000f/ResinCaloriesPerKg(oil);
        internal const int ResinComfortMinC = -85;
        internal const int ResinSurvivalMinC = -100;
        public static string ResinDietHint() => SlimeText.Fmt(
            "基础代谢每周期用量（任选一种）\n成体　植物润滑油 {0:0.##} kg，或花蜜、树脂 {1:0.##} kg。\n幼体　植物润滑油 {2:0.##} kg，或花蜜、树脂 {3:0.##} kg。\n每产一枚晶体额外消耗 {4:N0} 千卡，补回这些热量需 {5:0.##} kg 油，或 {6:0.##} kg 花蜜、树脂。\n每秒最多吸食 4 kg，每轮最多 12 秒。实际用量取决于缺少的热量、代谢和液面供给。不能吸食树液。\n成体和幼体的舒适温度为 {7}～40 ℃，能在谷神星的低温下吸食花蜜。",
            "Base intake per cycle (choose one liquid)\nAdult    {0:0.##} kg Phyto Oil or {1:0.##} kg Nectar or Resin.\nHatchling    {2:0.##} kg Phyto Oil or {3:0.##} kg Nectar or Resin.\nEach Crystal costs another {4:N0} kcal. Replacing that energy takes {5:0.##} kg of oil or {6:0.##} kg of Nectar or Resin.\nDrinks up to 4 kg/s for up to 12 s at a time. Actual intake depends on missing calories, metabolism and available liquid. Cannot drink Sap.\nAdults and hatchlings are comfortable from {7} to 40 °C and can drink cold Nectar on Ceres.",
            ResinLiquidKg(Rules.DailyKcal(false),true),ResinLiquidKg(Rules.DailyKcal(false),false),
            ResinLiquidKg(Rules.DailyKcal(true),true),ResinLiquidKg(Rules.DailyKcal(true),false),
            Rules.EggCost,ResinLiquidKg(Rules.EggCost,true),ResinLiquidKg(Rules.EggCost,false),ResinComfortMinC);
        public bool Lightning=>Key=="Lightning";
        public bool SplitsAtOldAge=>true;
        public bool Star => Key=="Starlight";
        internal string NightInfo()
        {
            string condition=SlimeText.Pick(
                "成年后，热量需高于 2,125 千卡，幸福度需高于 −10。被捕获、收纳或正在分裂时，夜间能力暂停。\n",
                "Adults need more than 2,125 kcal and Happiness above −10. They must be free, outside storage and not splitting. ");
            if(Key=="Firefly")return condition+SlimeText.Pick(
                "白天至少 90% 的时间光照达到 1,000 勒克斯，夜晚就会发出 10,000 勒克斯的光。\n吃下偏爱的浆果糕或虫果果酱后，在这份热量耗尽前，亮度会提高到 12,000 勒克斯。",
                "With at least 1,000 lux for 90% or more of the day, they glow at 10,000 lux at night.\nThey shine at 12,000 lux while they still have calories from their favorites, Berry Sludge or Grubfruit Preserve.");
            if(Key=="Gamma")return condition+SlimeText.Pick(
                "只要体内还有铀矿或浓缩铀提供的热量，夜晚就会释放辐射。\n累计工作 3 晚后，会休息 1 晚。",
                "They emit radiation at night while they still have calories from Uranium Ore or Enriched Uranium.\nAfter three nights of emitting radiation, they take one night off.");
            return "";
        }
        public bool Experiment => Key=="Experiment";
        public bool Ultimate => Star || Experiment;
        public bool CanHug => !Ultimate && !Creeper;
        public string UltimateSummary(bool wild,bool baby)
        {
            string state=wild ? SlimeText.Pick("野生","Wild") : SlimeText.Pick("温顺","Tame");
            string stage=baby ? (SlimeText.Fmt("幼体满 {0:0} 周期长大。","Hatchlings mature at {0:0} cycles. ",Rules.BabyAge)) : (SlimeText.Fmt("寿命 {0} 周期。","Lifespan of {0} cycles. ",Life));
            return (SlimeText.Fmt("{0} · {1} · 究极阶\n{2}究极阶不进行常规繁殖。\n","{0} · {1} · Ultimate\n{2}Ultimate Slimes do not breed normally.\n",Name,state,stage))+
                SlimeText.Pick("成功分裂后固定留下 1 枚同种晶体。\n痛苦或封闭时不能开始分裂，已开始则不受影响。","Successful splitting leaves one Crystal of the same species.\nMiserable or Confined Slimes cannot start splitting. These conditions do not interrupt a split.");
        }
        public int Space => Ultimate ? 24 : Life==100 ? 16 : 12;
        public int Size(bool baby) => Experiment && !baby ? 2 : 1;
        public int Life => Ultimate ? 150 : Key=="Mossy" || Key=="Smooth" || Key=="Firefly" || IsCat ? 75 :
            Key=="Gamma" || Key=="Resin" || Key=="BlazingSteel" || Creeper || Lightning || Bubble || IsPudding ? 100 : 50;
        public bool IsPudding => Key=="Pudding";
        // Starlight spends its nightly budget directly, without a second metabolism modifier.
        public float CapacityFor(bool baby) => Star ? UltimateRules.StarCapacity : DailyKcal(baby)*Rules.ReserveCycles;
        public float Capacity => CapacityFor(false);
        public float FirstMeal => Capacity*.9f;
        public float EggCost => Rules.EggCost;
        public float DailyKcal(bool baby) => Star ? 0 : Rules.DailyKcal(baby)*(IsPudding ? 2 : 1);
        public const float CreeperKcalPerKg = 50f;
        public float GelForFood(float kcal) => IsPudding ? kcal/200f : Basic ? Rules.GelKg(kcal) : 0;
        public static bool CoolDessert(float kelvin) => kelvin>=273.15f && kelvin<=278.15f;
        public bool Basic => Life==50;
        public string Core => IsPudding ? null : (Ultimate || Lightning) ? "Pudding"+Key+"Core" : Basic ? "PuddingBasicCore" : "Pudding"+(Key=="Firefly" ? "Light" : Key=="Gamma" ? "Nuclear" :
            Key=="BlazingSteel" ? "Steel" : Life==75 ? "Mid" : "High")+"Core";
        public bool Eats(string id) => Edible(id) || Array.IndexOf(Crops,id)>=0 || (Basic && (id=="PuddingFiberFeed" || id=="PuddingMetalFeed"));
        public bool Prefers(string id) => (!string.IsNullOrEmpty(Favourite) && id==Favourite) || (Key=="Firefly" && id=="WormSuperFood");
        public bool Edible(string id) => (Basic || IsCat || Key=="Firefly" || IsPudding) && (Prefers(id) || Array.IndexOf(Crops,id)>=0 || (Basic && Array.IndexOf(Forage,id)>=0));
        public string[] Targets => Basic ? new[]{"Mossy","Smooth","Firefly"} : Key=="Mossy" ? new[]{"Resin"} : Key=="Resin" ? new[]{"Bubble"} :
            Key=="Smooth" ? new[]{"BlazingSteel"} : Key=="Firefly" ? new[]{"Gamma"} : Array.Empty<string>();
        // Each reference intensity accumulates one mutation step per cycle.
        // Any positive exposure contributes, including values below the reference.
        internal const int FireflyReferenceLux=10000, GammaReferenceRadsPerCycle=100;
        public static double Exposure(double intensity,double reference,double seconds) =>
            .01*Math.Log(1+Math.Max(0,intensity)/reference,2)*seconds/600;
        public float Mutation(string tag,float kcal,out string target)
        {
            target=Basic ? (tag=="PuddingFiberFeed" ? "Mossy" : tag=="PuddingMetalFeed" ? "Smooth" : null) :
                Key=="Mossy" && tag=="PuddingPlasticFeed" ? "Resin" :
                Key=="Smooth" && (tag=="Iron" || tag=="IronOre" || tag=="PuddingSteelFeed") ? "BlazingSteel" : null;
            return target==null ? 0 : Math.Max(0,kcal)/500f*(tag=="Iron" ? .03f : tag=="IronOre" ? .01f : .1f);
        }
    }
}
