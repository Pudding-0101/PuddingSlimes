using System;
using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;
using Status = STRINGS.CREATURES.STATUSITEMS;

namespace Pudding.Slimes
{
    public sealed class Entry : KMod.UserMod2
    {
        // Harmony may JIT the original method during patching. Species tags and
        // room constraints capture translated strings once, including when a
        // patched method touches them indirectly through the codex.
        internal const string AfterLocalization="PuddingSlimes.AfterLocalization";
        [HarmonyPatch(typeof(Localization),nameof(Localization.Initialize))]
        internal static class LocalizedPatches
        {
            static bool installed;
            static void Postfix()
            {
                if(installed)return;
                Patching.PatchCategory(typeof(Entry).Assembly,AfterLocalization);
                installed=true;
            }
        }

        // On Unity Mono, patching Edible can initialize FoodRehydratorConfig.
        // Its effect constructor reads Db.Get(), which needs the async loaders.
        internal const string AfterDatabase="PuddingSlimes.AfterDatabase";
        [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
        internal static class DatabasePatches
        {
            static bool installed;
            static void Postfix()
            {
                if(installed)return;
                Patching.PatchCategory(typeof(Entry).Assembly,AfterDatabase);
                installed=true;
                Debug.Log("[PuddingSlimes] Database patches ready");
            }
        }

        internal static Harmony Patching;
        public override void OnAllModsLoaded(Harmony harmony,IReadOnlyList<KMod.Mod> mods)
        {
            base.OnAllModsLoaded(harmony,mods);
            Chemistry.MoreFoodDrinks.Install(harmony,mod.ContentPath);
        }

        public override void OnLoad(Harmony harmony)
        {
            Patching=harmony;
            ResourceRecovery.Initialize(mod);
            SlimeText.Initialize(mod.ContentPath);
            PrincessCinema.DirectoryPath=System.IO.Path.Combine(mod.ContentPath,"movies");
            harmony.PatchAllUncategorized(typeof(Entry).Assembly);
            TinVolcano.Install(harmony);
            Construction.Register(NitrideMaterial.Conductor,NitrideMaterial.Title,NitrideMaterial.Description);
            Construction.Register(Construction.HighStrengthAlloy,Construction.AlloyTitle,BlastGuide.AlloyProtection);
            Construction.Register("PuddingAlloyMaterial",SlimeText.Pick("皇家合金","Royal Alloy"));
            Construction.Register("PuddingGelMaterial",SlimeText.Pick("精炼合金凝胶","Refined Alloy Gel"));
            Construction.Register(RocketSpecs.DustMaterial,SlimeText.Pick("星尘","Stardust"));
            Construction.Register(Chemistry.TrialFacilities.Seed,SlimeText.Pick("高阶核心","Advanced Core"));
            Construction.Register(RocketSpecs.CoreMaterial,SlimeText.Pick("彩虹核心","Rainbow Core"));
            Construction.Register(RocketSpecs.CeramicMaterial,SlimeText.Pick("凝釉瓷","Gel-Glazed Ceramic"));
            SlimeFamily.RegisterNames();
            Strings.Add("STRINGS.CREATURES.SPECIES.PUDDINGCATSLIME.NAME",SlimeText.Pick("圣诞猫猫","Jinglepaws"));
            Debug.Log("[PuddingSlimes] 0.8.6 loaded");
        }
    }

    // IMultiEntityConfig does not accept IHasDlcRestrictions. The mod manifest restricts
    // loading to EXPANSION1_ID. Use the game's sorted pass, never Db.Initialize postfix.
    [EntityConfigOrder(2)]
    public sealed class Adults : IMultiEntityConfig
    {
        public List<GameObject> CreatePrefabs() => SlimeFactory.Make(false);
        public void OnPrefabInit(GameObject go) {}
        public void OnSpawn(GameObject go) {}
    }
    [EntityConfigOrder(4)]
    public sealed class Babies : IMultiEntityConfig
    {
        public List<GameObject> CreatePrefabs() => SlimeFactory.Make(true);
        public void OnPrefabInit(GameObject go) {}
        public void OnSpawn(GameObject go) {}
    }

    internal static class SlimeFactory
    {
        internal static readonly Tag Split = TagManager.Create("PuddingSlimeDividing");
        internal static readonly Tag Marker = TagManager.Create("PuddingSlimeCreature");
        internal static List<GameObject> Make(bool baby)
        {
            var result = new List<GameObject>();
            if (!Art.Ready())
            {
                Debug.LogError("[PuddingSlimes] Missing slime KAnim. Creature registration skipped.");
                return result;
            }
            foreach (var s in Species.Creatures)
            {
                if (baby && Assets.TryGetPrefab(s.Id) == null) continue;
                if(s.Creeper && !Art.HasSpecies(s))continue;
                result.Add(MakeOne(s, baby, result.Count));
            }
            Debug.Log("[PuddingSlimes] registered " + result.Count + (baby ? " babies" : " adults"));
            return result;
        }

        private static GameObject MakeOne(Species s, bool baby, int index)
        {
            string id = baby ? s.Baby : s.Id;
            string name = s.Name + (baby ? SlimeText.Pick("幼体"," Hatchling") : "");
            string desc = baby ? SlimeText.Pick("幼年史莱姆会贴着地面移动，满 5 周期后长大。","Young Slimes scoot along the floor. They reach adulthood at 5 cycles.") :
                SlimeText.Pick("友善的凝胶生物，吃下食物后排出凝胶。成年后保持快乐，并在寿终前备足食物，有助于分裂出更多晶体。","A friendly blob that turns food into Gel. Keep it happy throughout adulthood and well fed in its final days to help it split into more Crystals.");
            if(!baby && (s.Key=="Firefly" || s.Key=="Gamma"))
                desc+="\n"+s.NightInfo();
            if(s.Creeper)desc=SlimeBook.Special(s);
            if(s.IsPudding) desc=SlimeText.Pick("披着焦糖的甜品爱好者。偏爱焦糖布丁，喜欢 0 至 5 °C 的凉爽环境。进食后产出焦糖凝胶。","A dessert lover in a caramel coat. It prefers Caramel Pudding, thrives at 0 to 5 °C and produces Caramel Gel after eating.");
            if(s.IsCat) desc=SlimeText.Pick("爱吃鱼片的耐寒史莱姆。成年后会在雀跃拥抱时送出圣诞帽。","A cold-loving Slime that loves Fish Fillets. Overjoyed adults give Santa Hats after hugs.");
            if(s.Bubble) desc=baby?SlimeText.Pick("只能贴地弹跳，满 5 周期后才会吹泡飞行。吃塑料，吐出同等质量的泡沫凝胶。","Grounded until age 5. Eats Plastic and expels an equal mass of Foam Gel."):SlimeBook.Special(s);
            if(s.Lightning) desc=SlimeBook.Special(s);
            if(s.Star) desc=UltimateRules.StarDescription(baby);
            if(s.Key=="BlazingSteel") desc=baby ? SlimeText.Pick("吃铁矿，只产出铁。满 5 周期长大后才会吸氧炼钢。","Youngsters eat Iron Ore and produce only Iron. They learn to breathe in Oxygen and make Steel at 5 cycles.") :
                SlimeText.Pick("吃铁矿后会寻找可达的高温氧气，从自身和上下左右吸入超过 200 °C 的氧气炼钢。开炼前找不到氧气则产铁。","Seeks reachable Oxygen hotter than 200 °C after eating Iron Ore. Draws from its own cell and the four adjacent cells to make Steel. Produces Iron if none is found before starting.");
            if(s.Key=="Resin") desc=(baby?SlimeText.Pick("幼体满 5 周期后长大。","Hatchlings mature at 5 cycles. "):SlimeText.Pick("成年后可剪取塑料。","Adults can be sheared for Plastic. "))+
                SlimeText.Pick("饥饿时会主动寻找可达的液面。每 60 kg 植物润滑油提供 250 千卡，同量花蜜或树脂提供 500 千卡。不能吸收树液。","When hungry, it seeks out a reachable liquid surface. Each 60 kg supplies 250 kcal from Phyto Oil or 500 kcal from Nectar or Resin. It can't absorb Sap.");
            if(s.Experiment) desc=baby?SlimeText.Pick("爱吃各种食物，长大后占据两格宽、两格高的空间。","Eats a bit of everything. Once grown, it needs two tiles of width and two of height."):SlimeText.Pick("吸食脚下的食物，每摄入 1,000 千卡产生 10 kg 树液。饥肠辘辘又找不到食物时会休眠。","Draws in food from the ground and produces 10 kg of Sap per 1,000 kcal consumed. If it runs out of food while starving, it goes dormant.");
            int size=s.Size(baby);
            string traitId = id + "BaseTrait";
            string animName = s.Anim + (baby ? "_baby_kanim" : "_kanim");
            var art = Assets.GetAnim(animName);
            SlimePortraits.Register(art,animName);
            if(!baby)
            {
                Strings.Add("STRINGS.CREATURES.SPECIES."+s.Id.ToUpperInvariant()+".BABY.NAME",s.Name+SlimeText.Pick("幼体"," Hatchling"));
                Strings.Add("STRINGS.CREATURES.SPECIES."+s.Id.ToUpperInvariant()+".EGG_NAME",SlimeEggGuide.Name(s));
            }
            Strings.Add("STRINGS.CREATURES.SPECIES." + id.ToUpperInvariant() + ".NAME", name);
            Strings.Add("STRINGS.CREATURES.SPECIES." + id.ToUpperInvariant() + ".DESC", desc);
            var go = EntityTemplates.CreatePlacedEntity(id, name, desc, baby ? 10 : s.Bubble ? 50 : 100,
                art, "idle_loop", Grid.SceneLayer.Creatures, size,size, s.IsPudding ? new EffectorValues(30,5) : new EffectorValues(5,2),
                defaultTemperature:s.Key=="Smooth" ? SmoothTemperature.Birth : s.Key=="BlazingSteel" ? 423.15f : s.Key=="Gamma" ? 248.15f : s.IsCat ? 265.65f : s.Cold ? 251.15f : 293.15f);
            EntityTemplates.ExtendEntityToBasicCreature(false, go, animName,
                faction:FactionManager.FactionID.Prey, initialTraitID:traitId,
                NavGridName:baby ? SlimeSurfaceGrids.Young : size==2 ? SlimeSurfaceGrids.Large : SlimeSurfaceGrids.Small, moveSpeed:1f,
                onDeathDropID:null, onDeathDropCount:0f, drownVulnerable:true, entombVulnerable:true,
                warningLowTemperature:s.IsPudding?273.15f:s.Key=="Smooth"?SmoothTemperature.ComfortLow:s.Key=="BlazingSteel"?373.15f:s.Key=="Gamma"?223.15f:s.IsCat ? 258.15f : s.Cold ? 243.15f : 283.15f, warningHighTemperature:s.Bubble?318.15f:s.IsPudding?298.15f:s.Key=="Smooth"?SmoothTemperature.ComfortHigh:s.Key=="BlazingSteel"?773.15f:s.Key=="Gamma"?273.15f:s.IsCat ? 273.15f : s.Cold ? 259.15f : 313.15f,
                lethalLowTemperature:s.Bubble?253.15f:s.IsPudding?243.15f:s.Key=="Smooth"?SmoothTemperature.LethalLow:s.Key=="BlazingSteel"?223.15f:s.Key=="Gamma"?173.15f:s.Cold ? 213.15f : 228.15f, lethalHighTemperature:s.Bubble?353.15f:s.IsPudding?333.15f:s.Key=="Smooth"?SmoothTemperature.LethalHigh:s.Key=="BlazingSteel"?1273.15f:s.Key=="Gamma"?283.15f:s.Cold ? 303.15f : 373.15f);
            Variants.ConfigureColdTolerance(s,go.GetDef<CritterTemperatureMonitor.Def>());
            var k = go.GetComponent<KPrefabID>();
            go.AddOrGet<SlimeSurface>();
            k.AddTag(Marker);
            k.AddTag(GameTags.Creatures.Walker);
            if (!baby && s.Key == "Blue") k.AddTag(GameTags.OriginalCreature);
            if (s.Creeper || (s.Bubble && !baby)) k.prefabSpawnFn += PopTurn.Attach;
            k.prefabSpawnFn += SlimeHop.Attach;
            k.prefabInitFn += inst => inst.GetAttributes().Add(Db.Get().Attributes.MaxUnderwaterTravelCost);
            go.AddOrGet<Pickupable>().sortOrder = TUNING.CREATURES.SORTING.CRITTER_ORDER["Hatch"] + 2 + index*2;
            go.AddOrGet<Trappable>();
            go.AddOrGetDef<CreatureFallMonitor.Def>();
            go.AddOrGetDef<ThreatMonitor.Def>();
            go.AddOrGetDef<WorldSpawnableMonitor.Def>();
            EntityTemplates.CreateAndRegisterBaggedCreature(go,true,true);
            EntityTemplates.ExtendEntityToWildCreature(go,s.Space);
            if(s.Experiment && go.GetComponent<SymbolOverrideController>()==null)
                SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<SlimeLife>();
            if(s.Bubble && !baby)go.AddOrGet<BubbleFlight>();
            if(s.Lightning){
                go.AddOrGet<LightningPort>();
                go.AddOrGet<LightningJack>();
            }
            go.AddOrGet<Delight>();
            if(!baby && s.CanHug) go.AddOrGet<SlimeJoy>();
            if(s.Star && !baby) {
                Variants.Light(go,0);
                go.GetComponent<Light2D>().Color=new Color(.71f,.45f,1f);
            }
            bool nocturnal=s.Key=="Firefly" || s.Key=="Gamma";
            if(nocturnal) go.AddOrGetDef<CreatureSleepMonitor.Def>();
            var trait = Db.Get().CreateTrait(traitId,name,desc,null,false,null,true,true);
            var a = Db.Get().Amounts;
            trait.Add(new AttributeModifier(a.Calories.maxAttribute.Id, s.CapacityFor(baby)*1000f, name));
            trait.Add(new AttributeModifier(a.Calories.deltaAttribute.Id, -s.DailyKcal(baby)*1000f/Rules.Cycle, name));
            trait.Add(new AttributeModifier(a.HitPoints.maxAttribute.Id,s.Key=="Smooth" ? 200 : s.Key=="BlazingSteel" ? 300 : 25,name));
            trait.Add(new AttributeModifier(a.Age.maxAttribute.Id,s.Life,name));
            var diet = new List<Diet.Info>();
            foreach(var f in EdiblesManager.GetAllLoadedFoodTypes())
            {
                if(s.IsCat && f.Id=="DinosaurMeat" && !Extras.Prehistoric) continue;
                if (!s.Edible(f.Id) || f.CaloriesPerUnit <= 0) continue;
                Tag product=s.IsPudding ? (Tag)Goods.CaramelGel : s.Basic ? (Tag)Goods.Gel : Tag.Invalid;
                diet.Add(new Diet.Info(new HashSet<Tag>{ f.Id },product,f.CaloriesPerUnit,
                    s.GelForFood(f.CaloriesPerUnit/1000f),eat_anims:s.Prefers(f.Id)?PreferredMeal.Anims:null));
            }
            Variants.Configure(go,s,baby,diet);
            if(s.Key=="Mossy") go.GetComponent<Modifiers>().initialAmounts.Add(MossWater.Id);
            if(s.Ultimate)
            {
                // These two do not use the hatch hunger, starvation or excretion states.
                go.GetComponent<Modifiers>().initialAmounts.Add(a.Calories.Id);
            }
            else if(s.Key=="Resin" || s.Lightning)
            {
                // Expose the liquid diet and keep vanilla hunger without hunting bottles as solids.
                var calories=go.AddOrGetDef<CreatureCalorieMonitor.Def>();
                calories.diet=new Diet(diet.ToArray());
                calories.minConsumedCaloriesBeforePooping=Rules.GelThreshold*1000f;
            }
            else
            {
                if (diet.Count==0) throw new InvalidOperationException("Empty slime diet " + id);
                BaseHatchConfig.SetupDiet(go,diet,Rules.GelThreshold*1000,1f);
            }
            // No burrow, weapon, attack or sleep chore for adults. Fall and damage still work during fission.
            var table = new ChoreTable.Builder()
                .Add(new DeathStates.Def()).Add(new AnimInterruptStates.Def())
                .Add(new GrowUpStates.Def(),baby).Add(new TrappedStates.Def())
                .Add(new IncubatingStates.Def(),baby).Add(new BaggedStates.Def())
                .Add(new FallStates.Def()).Add(new StunnedStates.Def()).Add(new DrowningStates.Def())
                .Add(new PlayAnimsStates.Def(Split,true,"split_loop",SlimeText.Pick("分裂中","Splitting"),s.Bubble?SlimeText.Pick("自然寿终时留下泡泡史莱姆蛋。","A natural split leaves Bubble Slime Eggs."):s.Lightning?SlimeText.Pick("等待自然寿终。若提前死亡，无法留下闪电史莱姆蛋。","An early death prevents this Slime from leaving Lightning Slime Eggs."):SlimeText.Pick("等待自然寿终。若提前死亡，无法产出晶体。","Waiting for the end of its natural lifespan. An early death will prevent it from leaving Crystals.")),!baby)
                .Add(new DebugGoToStates.Def()).Add(new FleeStates.Def())
                .Add(new BubbleTrip.Def(true),s.Bubble && !baby);
            AddActivities(table,s,baby,nocturnal,go,art);
            EntityTemplates.AddCreatureBrain(go,table,SlimeFamily.Id,null);
            if (baby)
            {
                // A baby can mature on the surface in Hover. Adults use Floor there.
                EntityTemplates.ExtendEntityToBeingABaby(go,s.Id,force_adult_nav_type:true,adult_threshold:Rules.BabyAge);
            }
            else if(s==Species.ChargedPop)
            {
                // The ordinary creature owns the only egg prefab and its hatch target.
                var fertility=go.AddOrGetDef<FertilityMonitor.Def>();
                fertility.baseFertileCycles=s.Life*.6f;
                fertility.eggPrefab=s.Egg;
                fertility.initialBreedingWeights=new List<FertilityMonitor.BreedingChance>{
                    new FertilityMonitor.BreedingChance{egg=s.Egg,weight=1f}};
                go.AddOrGetDef<RanchableMonitor.Def>();
            }
            else
            {
                string eggArt = s.Anim+"_crystal_kanim";
                var chances = new List<FertilityMonitor.BreedingChance> {
                    new FertilityMonitor.BreedingChance { egg=s.Egg, weight=1f } };
                foreach(string target in s.Targets)
                    chances.Add(new FertilityMonitor.BreedingChance {egg="Pudding"+target+"SlimeCrystal",weight=0f});
                // Allow native incubation, suppress shells. Cracking and spoilage are handled separately.
                EntityTemplates.ExtendEntityToFertileCreature(go,null,s.Egg,SlimeEggGuide.Name(s),
                    SlimeText.Pick("孵化后会出现一只","Hatches into one ")+s.Name+SlimeText.Pick("幼体。"," Hatchling."),eggArt,Rules.EggMass,.5f,s.Baby,s.Life*.6f,s.Life*.2f,
                    chances,600+index,true,false,1f,false,true,Rules.EggMass,false);
                if(s.Egg==PopTrial.Input)
                {
                    var egg=Assets.GetPrefab(s.Egg);
                    egg.AddOrGet<PopProgress>();
                    egg.GetComponent<Pickupable>().absorbable=false;
                }
            }
            return go;
        }

        // The order in this builder also determines which activities can interrupt power work.
        internal static void AddActivities(ChoreTable.Builder table,Species s,bool baby,bool nocturnal,GameObject go,KAnimFile art)
        {
            // Emergency states above may preempt a committed batch. Ordinary chores wait.
            table.Add(new SlimeSmelt.Def(),!baby && s.Key=="BlazingSteel")
                .Add(new BurstTrip.Def(),!baby && s.Creeper).PushInterruptGroup()
                .Add(new CreatureSleepStates.Def(),(baby && !s.Ultimate && !s.Lightning) || nocturnal).Add(new FixedCaptureStates.Def())
                // Only a real nighttime wire reservation ranks above ranching. Passive
                // sleep, button pressing and rod use share the slot just before idle.
                .Add(new LightningTask.Def(true),s.Lightning)
                .Add(new UltimateActivity.Def(),s.Ultimate)
                .Add(new RanchedStates.Def(),!baby).Add(new LayEggStates.Def(),!baby && !s.Ultimate)
                .Add(new EatStates.Def(),!s.Ultimate && !s.Lightning && s.Key!="Resin")
                .Add(new DelightStates.Def(),!s.Lightning)
                .Add(new VisitPool.Def(),s.SeeksMoisture)
                .Add(new SlimeInhale.Def(),s.Key=="Resin" || s.Key=="Mossy")
                .Add(SlimeFacility.Drink(go,s.Size(baby)==2,baby));
            if(!s.Ultimate && !s.Lightning)
                table.Add(new PoopStates.Def(art,Status.EXPELLING_SOLID.NAME,Status.EXPELLING_SOLID.TOOLTIP,false));
            table.Add(new CallAdultStates.Def(),baby)
                .Add(new CritterCondoStates.Def(),!baby && s.Lightning)
                .Add(new JoyWait.Def(),!baby && s.CanHug)
                .Add(new CritterCondoStates.Def(),!baby && !s.Lightning)
                .PopInterruptGroup().Add(new LightningTask.Def(),s.Lightning)
                .Add(new BubbleTrip.Def(),s.Bubble && !baby).Add(new IdleStates.Def());
        }
    }

    internal static class Art
    {
        internal static bool HasSpecies(Species s) => Assets.TryGetAnim(s.Anim+"_kanim",out _)
            && Assets.TryGetAnim(s.Anim+"_baby_kanim",out _) && Assets.TryGetAnim(s.Anim+"_crystal_kanim",out _);
        internal static bool Ready()
        {
            foreach(var s in Species.All)
                if(s.Key!="Pop" && !HasSpecies(s))return false;
            foreach(string suffix in new[]{"slimegel","core","jelly","berry","gummy","rainbow","custard","caramel","caramelgel"})
                if(!Assets.TryGetAnim("pudding_item_"+suffix+"_kanim",out _)) return false;
            return true;
        }
    }
}
