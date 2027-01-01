using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using Item = ComplexRecipe.RecipeElement;

namespace Pudding.Slimes
{
    [EntityConfigOrder(1)]
    public sealed class Goods : IMultiEntityConfig
    {
        public const string Gel = "PuddingSlimeGel", Core = "PuddingBasicCore";
        public const string MetalAdhesive = "PuddingMetalAdhesive";
        public const string GelCeramic = "PuddingGelCeramic";
        public const string Bubbleberry="PuddingBubbleberry";
        public const string Coconut="PuddingCoconut";
        internal const float CoconutKg=4f;
        internal const int CoconutKcal=1600,CoconutDays=20;
        public const string Cap="PuddingGlowcapCrown";
        public const string TenderGel="PuddingTenderGel", TenderCan="PuddingTenderCan";
        public const string Jelly = "PuddingSlimeJelly", Berry = "PuddingBerryJelly";
        public const string Gummy = "PuddingSlimeGummy", RoyalFood = MealPreference.RoyalJelly;
        public const string CaramelGel="PuddingCaramelGel", Plain="PuddingPlainCustard", Caramel="PuddingCaramelCustard";

        internal static string EggGel(Species s) => s.IsPudding ? CaramelGel : Gel;

        // Death drops are independent of the product of an ordinary meal.
        internal static string DeathGel(Species s)=>s.Bubble?FoamMatter.Foam:s.IsCat?TenderGel:s.IsPudding?CaramelGel:
            s.Key=="BlazingSteel"?"PuddingRefinedGel":Gel;

        public List<GameObject> CreatePrefabs()
        {
            if(!Art.Ready()) return new List<GameObject>();
            // SlimeGelOre owns the same prefab ID through GeneratedOre.
            var core = Loose(Core,SlimeText.Pick("初阶史莱姆核心","Basic Slime Core"),SlimeText.Pick("初阶史莱姆留下的核心，可供后续培养研究。","Left behind by a Basic Slime. Useful for breeding and research."),
                MaterialArt(Core),10f);
            core.AddTag(GameTags.Organics);
            var items=new List<GameObject> { core,
                Food(Coconut,SlimeText.Pick("椰子","Coconut"),
                    SlimeText.Pick("整颗椰子是烹饪原料，可播种。在厨房备料台开壳后，椰肉可生吃或榨成椰汁酿酒。",
                        "A whole Coconut is a cooking ingredient. Plant it or crack it at a Kitchen Prep Table. Eat the flesh or press it into Coconut Juice for wine."),
                    "pudding_coconut_kanim",0f,0,CoconutDays,CoconutKg),
                Food(Bubbleberry,SlimeText.Pick("泡泡莓","Bubbleberry"),SlimeText.Pick("一串酸甜的泡泡莓。可以直接食用，也可制作浆果果冻、缤纷果冻，或加等重清水榨成果浆。","A cluster of sweet, tart Bubbleberries. Eat them fresh, make Berry Jelly or Rainbow Jelly, or blend with equal parts Water for pulp."),"pudding_item_bubbleberry_kanim",1600,0,8),
                Food(Cap,SlimeText.Pick("荧光菇伞","Glowcap Crown"),SlimeText.Pick("刚摘下的菌伞还缀着几粒亮斑。咬开脆嫩的菌褶，舌尖会泛起一丝清甜。","A few bright flecks linger on the freshly picked cap. Its crisp gills taste faintly sweet."),"pudding_item_glowcapcrown_kanim",2400,0,8),
                Food(TenderCan,SlimeText.Pick("鲜嫩罐头","Canned Tender Gel"),SlimeText.Pick("揭开锡盖，里面的鲜嫩凝胶还在轻轻晃动。基础保质期为 30 周期。食用后计入「肉食主义者」成就。","Pull back the tin lid to reveal a delicate, wobbly gel. Its base shelf life is 30 cycles. Counts as meat for Carnivore."),"pudding_item_tendercan_kanim",Rules.TenderKcal,Rules.TenderQuality,Rules.TenderDays),
                Food(Jelly,SlimeText.Pick("史莱姆果冻","Slime Jelly"),SlimeText.Pick("轻轻一碰，整盘果冻就会跟着晃起来。","One little poke sets the whole plate quivering."),"pudding_item_jelly_kanim",1200,0,8),
                Food(Berry,SlimeText.Pick("浆果果冻","Berry Jelly"),SlimeText.Pick("泡泡莓的酸甜味留在了果冻里。","Bubbleberries give this jelly a sweet, tart bite."),"pudding_item_berry_kanim",3000,2,12),
                Food(Gummy,SlimeText.Pick("史莱姆软糖","Slime Gummies"),SlimeText.Pick("适合带上火箭，嚼起来很有弹性。","Chewy enough to keep a rocket crew busy for a few hexes."),"pudding_item_gummy_kanim",1600,1,30),
                Food(RoyalFood,SlimeText.Pick("缤纷果冻","Rainbow Jelly"),SlimeText.Pick("去皮柠檬的清酸衬出泡泡莓的甜味，最后还有一点火椒的辣味。","Peeled lemons balance sweet Bubbleberries with a hint of Pincha Peppernut. A royal favorite."),"pudding_item_rainbow_kanim",8000,6,20),
                Food(Plain,SlimeText.Pick("普通布丁","Plain Pudding"),SlimeText.Pick("轻轻一碰就会摇晃的柔软甜品。它看起来似乎有点眼熟。","A soft dessert that wobbles at the slightest touch. Haven't we met somewhere before?"),"pudding_item_custard_kanim",4000,3,8),
                Food(Caramel,SlimeText.Pick("焦糖布丁","Caramel Pudding"),SlimeText.Pick("覆盖着一层香甜浓郁的焦糖凝胶。没有一只布丁史莱姆能够抵挡它的诱惑。","A thick layer of sweet Caramel Gel makes this dessert irresistible to Pudding Slimes."),"pudding_item_caramel_kanim",6000,6,16)
            };
            var syrup=Loose(CaramelGel,SlimeText.Pick("焦糖凝胶","Caramel Gel"),SlimeText.Pick("布丁史莱姆产出的焦糖。可用于制作焦糖布丁、琥珀糖莓和焦糖烤椰盏。","Sweet caramel produced by Pudding Slimes. Use it in Caramel Pudding, Amber Berries and Caramel Coconut Cups."),
                MaterialArt(CaramelGel),1f);
            syrup.AddTag(GameTags.Organics);
            items.Add(syrup);
            void Add(string key,string name)
            {
                string id="Pudding"+key;
                var item=Loose(id,name,Array.Find(SlimeGuide.Materials,m=>m.Id==id).Intro,MaterialArt(id),key.EndsWith("Core")?10f:1f);
                if(key=="HighCore") item.AddTag(Chemistry.TrialFacilities.Seed);
                if(key=="StarDust") item.AddTag(RocketSpecs.DustMaterial);
                if(key=="RefinedGel") item.AddTag("PuddingGelMaterial");
                if(key=="LightCore") {Variants.Light(item,CoreLife.LuxPerKg); item.AddOrGet<FadingCore>();}
                if(key=="NuclearCore") {Variants.NuclearSource(item.AddOrGet<RadiationEmitter>()); item.AddOrGet<FadingCore>();}
                if(key=="RainbowCore") {
                    item.AddTag(RocketSpecs.CoreMaterial);
                    item.GetComponent<Pickupable>().absorbable=false;
                    item.AddOrGet<RainbowExposure>();
                }
                if(key.EndsWith("Core",StringComparison.Ordinal) || OrganicExtra(key)) item.AddTag(GameTags.Organics);
                items.Add(item);
            }
            Add("MidCore",SlimeText.Pick("中阶核心","Intermediate Core")); Add("HighCore",SlimeText.Pick("高阶核心","Advanced Core")); Add("LightCore",SlimeText.Pick("荧光核心","Luminous Core"));
            Add("LightningCore",SlimeText.Pick("闪电核心","Lightning Core"));
            Add("SteelCore",SlimeText.Pick("钢化核心","Tempered Core")); Add("NuclearCore",SlimeText.Pick("核能核心","Nuclear Core")); Add("RainbowCore",SlimeText.Pick("彩虹核心","Rainbow Core"));
            Add("ExperimentCore",SlimeText.Pick("实验体核心","Experiment Core")); Add("StarlightCore",SlimeText.Pick("星辉核心","Starlight Core"));
            Add("StarDust",SlimeText.Pick("星尘","Stardust"));
            items.Add(Starfall.Create());
            Add("RefinedGel",SlimeText.Pick("精炼合金凝胶","Refined Alloy Gel")); Add("PoorGel",SlimeText.Pick("贫瘠合金凝胶","Low-Grade Alloy Gel"));
            // FluxOre registers the same item ID as an independent element.
            Add("TenderGel",SlimeText.Pick("鲜嫩凝胶","Tender Gel"));
            Add("RoyalGel",SlimeText.Pick("皇家凝胶","Royal Gel"));
            Add("FiberFeed",SlimeText.Pick("纤维核心","Fiber Core")); Add("MetalFeed",SlimeText.Pick("金属化核心","Metallic Core"));
            Add("PlasticFeed",SlimeText.Pick("塑料核心","Plastic Core")); Add("SteelFeed",SlimeText.Pick("高阶金属化核心","Advanced Metallic Core"));
            items.Add(FossilLockerConfig.Counted(FossilLockerConfig.Egg,SlimeText.Pick("尘封化石蛋","Dusty Fossil Egg"),
                SlimeText.Pick("用培养皿中的水和凝胶复苏。","Revive with water and gel in a culture dish."),"pudding_item_fossil_egg_kanim",10));
            var emptyCell=FossilLockerConfig.Counted(FossilLockerConfig.Battery,SlimeText.Pick("空-生物电池","Empty Bio Battery"),
                SlimeText.Pick("可装入仿生机体，也可放在引雷针附近充入 1 BE。","Install during assembly or charge near a Lightning Rod for 1 BE."),"pudding_item_empty_bio_battery_kanim",40);
            emptyCell.AddOrGet<ChargeableCell>();
            items.Add(emptyCell);
            items.Add(FossilLockerConfig.Counted(Chemistry.PulseOrder.FullCell,SlimeText.Pick("满-生物电池","Charged Bio Battery"),
                SlimeText.Pick("储存 1 BE。脉冲反应釜完成电击后返还空电池。","Stores 1 BE. The Pulse Reactor returns an empty cell after use."),"pudding_item_bio_battery_kanim",40));
            Extras.AddItems(items);
            FieldCurio.AddItems(items);
            BionicParts.AddItems(items);
            Chemistry.ValeGoods.AddItems(items);
            FruitPrep.AddItems(items); Chemistry.BrewingGoods.Items(items);
            items.Add(CoconutTree.Create(items.Find(item=>item.PrefabID()==Coconut)));
            return items;
        }
        internal static bool OrganicExtra(string key) =>
            key=="TenderGel" || key=="RoyalGel" || key=="RefinedGel" || key=="PoorGel" ||
            key=="FiberFeed" || key=="MetalFeed" || key=="PlasticFeed" || key=="SteelFeed";
        internal static string MaterialArt(string id)
        {
            if(id==BionicParts.Chip)return "pudding_item_biochip_kanim";
            if(id=="PuddingLightningCore")return "pudding_item_lightning_core_kanim";
            foreach(var gift in RoyalGift.All)
                if(gift.id==id) return gift.art+"_kanim";
            if(id=="PuddingStarDust") return "pudding_item_stardust_kanim";
            if(id==NitrideMaterial.Id) return "pudding_item_titaniumnitride_kanim";
            if(id==NeutronAlloy.Id) return "pudding_item_neutronalloy_kanim";
            if(id==TungstenSteel.Id) return "pudding_item_tungstensteel_kanim";
            if(id==MemorySteel.Id) return "pudding_item_memorysteel_kanim";
            if(id=="PuddingRoyalAlloy") return "pudding_item_royalalloy_kanim";
            if(id=="PuddingRoyalGel") return "pudding_item_royalgel_kanim";
            if(id==TenderGel) return "pudding_item_tendergel_kanim";
            if(id==Gel) return "pudding_item_slimegel_kanim";
            if(id==CaramelGel) return "pudding_item_caramelgel_kanim";
            if(id=="PuddingRefinedGel") return "pudding_item_refinedgel_kanim";
            if(id=="PuddingPoorGel") return "pudding_item_poorgel_kanim";
            if(id==GelCeramic) return "pudding_item_gelceramic_kanim";
            if(id==MetalAdhesive) return "pudding_item_metaladhesive_kanim";
            return "pudding_item_core_kanim";
        }
        internal static GameObject Loose(string id,string name,string desc,string anim,float mass,SimHashes element=SimHashes.Creature)
        {
            var art=Assets.GetAnim(anim);
            // Def.GetUISprite resolves element IDs before consulting the loose prefab.
            // Bind after the mod animation banks load, without touching the vanilla material.
            if(id==FoamMatter.Foam || id==Gel || id==GelCeramic || id==MetalAdhesive || id==RoyalMaterial.Id || id==MemorySteel.Id || id==TungstenSteel.Id || id==NeutronAlloy.Id || id==NitrideMaterial.Id)
            {
                var substance=ElementLoader.FindElementByHash(element)?.substance;
                if(substance!=null && art!=null && substance.elementID==element)
                {
                    substance.anim=art;
                    substance.Anims=new[]{art};
                    Debug.Log("[PuddingSlimes] Element art "+id+" = "+anim);
                }
                else Debug.LogWarning("[PuddingSlimes] Missing element art for "+id);
            }
            var go=EntityTemplates.CreateLooseEntity(id,name,desc,mass,false,art,"object",
                Grid.SceneLayer.Ore,EntityTemplates.CollisionShape.RECTANGLE,.65f,.5f,true,element:element);
            go.AddOrGet<EntitySplitter>();
            go.AddOrGet<SimpleMassStatusItem>();
            // Sandbox lists industrial ingredients, but not organics alone.
            go.AddTag(GameTags.IndustrialIngredient);
            return go;
        }
        internal static GameObject Food(string id,string name,string desc,string anim,float kcal,int quality,float days,float unitKg=0f,
            float? width=null,float? height=null)
        {
            if(DessertBonus.Applies(id))desc+="\n\n"+DessertBonus.Description;
            string key="STRINGS.ITEMS.FOOD."+id.ToUpperInvariant();
            // Native conversion and recipe panels extract the article ID from the display name.
            name=STRINGS.UI.FormatAsLink(name,CodexCache.FormatLinkID(id));
            Strings.Add(key+".NAME",name);
            Strings.Add(key+".DESC",desc);
            // ExtendEntityToFood gives zero-calorie items CookingIngredient and rot,
            // without the Edible component, calorie display or ration entry.
            var info=EdiblesManager.GetFoodInfo(id) ?? new EdiblesManager.FoodInfo(id,kcal*1000f,
                quality,255.15f,277.15f,days*Rules.Cycle,true,kcal>0f && id!=Cap && id!=Bubbleberry);
            // Recipes and Edible use units. Keep one serving per fruit even when its mass changes.
            bool counted=unitKg>0f;
            var go=EntityTemplates.CreateLooseEntity(id,name,desc,counted ? unitKg : 1f,counted,Assets.GetAnim(anim),"object",
                Grid.SceneLayer.Front,EntityTemplates.CollisionShape.RECTANGLE,width??(counted ? .62f : .8f),height??(counted ? .56f : .6f),true);
            if(id==Caramel) go.AddOrGet<CaramelDiner>();
            // "Meat" itself is a raw ingredient ID and would also enable its recipes.
            if(id==TenderCan)go.AddTag(TagManager.Create("PuddingMeatFood",SlimeText.Pick("肉类","Meat dishes")));
            return EntityTemplates.ExtendEntityToFood(go,info);
        }
        public void OnPrefabInit(GameObject go) {}
        public void OnSpawn(GameObject go)
        {
            if(SlimeGoal.IsIntermediate(go.PrefabID().ToString())) SlimeGoal.Record(Milestone.Core);
        }

        internal static GameObject Drop(string id, Vector3 pos, float kg, float temperature)
        {
            pos.z=Grid.GetLayerZ(Grid.SceneLayer.Ore);
            var go=Util.KInstantiate(Assets.GetPrefab(id),pos);
            var mass=go.GetComponent<PrimaryElement>();
            mass.Mass=kg;
            mass.Temperature=temperature;
            go.SetActive(true);
            return go;
        }
    }

    // Gel is a movable material prefab. Use vanilla physics once it has become liquid.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class RecoverGel : KMonoBehaviour, ISim1000ms
    {
        private bool converted;
        public void Sim1000ms(float dt)
        {
            if(converted || gameObject.HasTag(GameTags.Stored)) return;
            var matter=GetComponent<PrimaryElement>();
            if(matter.Mass<=0 || matter.Temperature < SlimeGelMaterial.RecoveryK) return;
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(cell) || Grid.Solid[cell] || FallingWater.instance==null) return;
            var target=ElementLoader.FindElementByHash(SlimeGelMaterial.RecoveryProduct);
            if(target==null || !target.IsLiquid) return;
            converted=true;
            FallingWater.instance.AddParticle(cell,target.idx,matter.Mass,matter.Temperature,matter.DiseaseIdx,matter.DiseaseCount);
            gameObject.DeleteObject();
        }
    }

    // Entity registration finishes before BuildingConfigManager.ConfigurePost.
    [HarmonyPatch(typeof(EntityConfigManager),nameof(EntityConfigManager.LoadGeneratedEntities))]
    internal static class Recipes
    {
        static Item Input(string id,float amount=1) => new Item(id,amount);
        static Item Output(string id,float amount=1) => new Item(id,amount,Item.TemperatureOperation.AverageTemperature);
        static void Register(string station,Item[] input,Item[] output,float seconds,string text,int order,bool replaceBristle=false)
        {
            string id=ComplexRecipeManager.MakeRecipeID(station,input,output);
            if(replaceBristle)
            {
                // Migrate queued dessert orders without registering a second recipe.
                var previous=Array.ConvertAll(input,i=>i.material==Goods.Bubbleberry ? new Item("PrickleFruit",1f) : i);
                ComplexRecipeManager.Get().AddObsoleteIDMapping(ComplexRecipeManager.MakeRecipeID(station,previous,output),id);
            }
            if(ComplexRecipeManager.Get().GetRecipe(id)!=null) return;
            SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,output) { time=seconds,description=text,
                nameDisplay=ComplexRecipe.RecipeNameDisplay.Result, fabricators=new List<Tag>{station},sortOrder=order });
        }
        static void Postfix()
        {
            // This guard follows Goods.CreatePrefabs even if ore registration runs separately.
            if(Assets.TryGetPrefab(Goods.Core)==null) return;
            BionicParts.Recipes();
            Chemistry.ValeGoods.CrushingAndSeparation();
            FruitPrep.Register(); Chemistry.BrewingGoods.Orders();
            Register("CookingStation",new[]{Input(Goods.Cap)},new[]{new Item("FriedMushroom",1f,Item.TemperatureOperation.Heated)},
                TUNING.FOOD.RECIPES.STANDARD_COOK_TIME,SlimeText.Pick("将一份荧光菇伞煎至菌褶微微卷起。","Fry a Glowcap Crown until its gills curl at the edges."),809);
            Register("RockCrusher",new[]{Input(SlimeField.Fluorite,100)},new[]{Output(Extras.Powder,5),Output("Sand",95)},40,
                SlimeText.Pick("将 100 kg 萤石磨成 5 kg 萤石粉和 95 kg 沙子。","Grind 100 kg of Fluorite into 5 kg of Fluorite Powder and 95 kg of Sand."),869);
            Register("RockCrusher",new[]{Input(Dewdrop.FrostRock,100)},new[]{Output("Sucrose",5),Output("Sand",95)},40,
                SlimeText.Pick("敲碎糖霜岩，筛出岩缝里结晶的蔗糖。","Crush Frosting Stone and sift crystallized Sucrose from the sand."),807);
            Register("MicrobeMusher",new[]{Input(Goods.TenderGel,Rules.TenderGelKg),Input("Water",5),Input(FieldMinerals.Tin,1)},new[]{Output(Goods.TenderCan)},30,
                SlimeText.Pick("将鲜嫩凝胶和水压入锡罐，密封保存。","Press Tender Gel and Water into a tin can and seal it."),808);
            Register("MicrobeMusher",new[]{Input(Goods.Gel,40),Input("Water",5)},new[]{Output(Goods.Jelly)},15,SlimeText.Pick("将凝胶和水压成史莱姆果冻。","Press Slime Gel and Water into a serving of Slime Jelly."),801);
            Register("CookingStation",new[]{Input(Goods.Jelly),Input(Goods.Bubbleberry)},new[]{Output(Goods.Berry)},40,SlimeText.Pick("用泡泡莓为果冻增添酸甜味。","Give Slime Jelly a sweet, tart bite with a cluster of Bubbleberries."),802,replaceBristle:true);
            Register("CookingStation",new[]{Input(Goods.Gel,40),Input("Sucrose",2)},new[]{Output(Goods.Gummy)},40,SlimeText.Pick("用蔗糖熬制耐储存的软糖。","Boil Slime Gel with Sucrose to make long-lasting gummies."),803);
            Register("CookingStation",new[]{Input("Milk",10),Input("Sucrose",2),Input("RawEgg"),Input("ColdWheatSeed")},
                new[]{Output(Goods.Plain)},40,SlimeText.Pick("烤制一份普通布丁，也可用于高级培养皿。","Bake a Plain Pudding. It can also be used in an Advanced Culture Dish."),805);
            Register("GourmetCookingStation",new[]{Input(Goods.Plain),Input(Goods.CaramelGel,5),Input("TableSalt",.001f)},
                new[]{Output(Goods.Caramel)},30,SlimeText.Pick("浇上焦糖凝胶，制成布丁史莱姆最爱的甜品。","Pour Caramel Gel over the pudding to make a Pudding Slime's favorite dessert."),806);
            int order=850;
            foreach(var s in Species.All)
                if(Assets.TryGetPrefab(s.Egg)!=null)
                    RegisterEgg(s,order++);
        }

        static void RegisterEgg(Species s,int order)
        {
            string name=SlimeEggGuide.Name(s);
            string gel=s.IsPudding?SlimeText.Pick("焦糖凝胶","Caramel Gel"):SlimeText.Pick("史莱姆凝胶","Slime Gel");
            Register("EggCracker",new[]{Input(s.Egg)},new[]{Output("RawEgg",Rules.RawEggKg),Output(Goods.EggGel(s),Rules.EggGelKg)},5,
                SlimeText.Fmt("打开一枚{0}，得到 {1} kg 生蛋和 {2} kg {3}。",
                    "Crack open one {0} to get {1} kg of Raw Egg and {2} kg of {3}.",name,Rules.RawEggKg,Rules.EggGelKg,gel),order);
        }
    }

    [HarmonyPatch(typeof(IncubationMonitor),"SpawnGenericEgg")]
    internal static class InactiveCrystal
    {
        static bool Prefix(IncubationMonitor.Instance smi)
        {
            string id=smi.gameObject.PrefabID().Name;
            var s=Species.Lookup(id);
            if(s==null || id!=s.Egg) return true;
            var pe=smi.GetComponent<PrimaryElement>();
            var pos=smi.transform.GetPosition();
            Rules.SplitEgg(pe.Mass,out float rawEgg,out float gel);
            Goods.Drop("RawEgg",pos,rawEgg,pe.Temperature);
            Goods.Drop(Goods.EggGel(s),pos,gel,pe.Temperature);
            return false;
        }
    }
}
