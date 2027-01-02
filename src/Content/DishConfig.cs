using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using Item = ComplexRecipe.RecipeElement;

namespace Pudding.Slimes
{
    internal static class DishMenu
    {
        static void Add(string id,string name,string desc,string effect)
        {
            var key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",name);
            Strings.Add(key+"DESC",desc);
            Strings.Add(key+"EFFECT",effect);
            string group="Farm",section="ranching",after="EggIncubator";
            if(id==BionicParts.Bench || id==BionicParts.Assembly || id==TradeStationConfig.ID){
                group="Equipment";section="manufacturing";after="CraftingTable";
            }else if(id==BigButtonConfig.ID || id==LightningRodConfig.ID){
                group="Power";section="generators";after=id==BigButtonConfig.ID?"ManualGenerator":BigButtonConfig.ID;
            }else if(id==BionicChargerConfig.ID){
                group="Power";section="batteries";after="BatteryMedium";
            }else if(id==PrepTableConfig.ID){
                group="Food";section="cooking";after="MicrobeMusher";
            }
            ModUtil.AddBuildingToPlanScreen(group,id,section,after);
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id]=section;
        }
        internal static void RegisterBuildings()
        {
            Add(TradeStationConfig.ID,STRINGS.UI.FormatAsLink(SlimeText.Pick("无限贸易站","Infinite Trading Post"),CodexCache.FormatLinkID(TradeStationConfig.ID)),
                SlimeText.Pick("殖民地之间流通的不止是信号，还有一箱箱好东西。","A busy counter for shipments between distant colonies."),
                SlimeText.Pick("在「配置」中出售精华原浆、结晶、酒、藏品和食物，或与其他殖民地交易。原浆和酒走左上液管，固体走右上运输轨道。未接管时可人工配送。商店常售 17 种物资，研究对应科技后即可购买。全星群共用余额，每周期刷新 9 笔易货，种子、材料和史莱姆蛋各 3 笔。",
                    "Sell slurry, crystals, wine, collectibles or food in Config. You can also shop or barter. Slurry and wine enter by pipe at top left and solids by rail at top right. Disconnected inputs allow deliveries. Research unlocks 17 shop items. All posts share credits and 9 deals per cycle, 3 each for seeds, materials and Slime eggs."));
            Add(PrepTableConfig.ID,STRINGS.UI.FormatAsLink(SlimeText.Pick("厨房备料台","Kitchen Prep Table"),CodexCache.FormatLinkID(PrepTableConfig.ID)),
                SlimeText.Pick("刀具挂在手边，案板够厚，连椰子也敲得开。","A rack of utensils and a board sturdy enough to crack coconuts on."),
                SlimeText.Fmt("复制人给柠檬剥皮或给椰子开壳，基础用时均为 {0} 秒。果肉保留新鲜度，果皮和椰壳可分开收集。原料和等重清水备齐后自动榨汁，每批 10 秒，无需复制人操作。右下方液体输入口只收清水，未接管时可送瓶装水。左下绿口输出原汁，未接管时装瓶落地。复制人还能用瓶装原汁和椰壳调制饮品，每批 4 份，成品直接落地。无需电力。",
                    "A Duplicant peels a lemon or cracks a coconut in {0} s at base speed. The flesh retains its freshness. Collect peels and shells separately. Juicing runs automatically in 10 s batches once the ingredient and an equal mass of Water are available. Connect a Water pipe at the lower right or leave it disconnected for bottled deliveries. Juice leaves through the lower left outlet or in bottles if unconnected. Duplicants can mix bottled juices using a Coconut Shell. Four servings drop per batch. No power required.",FruitPrep.PrepSeconds));
            Add(BigButtonConfig.ID,SlimeText.Pick("大按钮","Big Button"),SlimeText.Pick("为闪电史莱姆准备的弹簧踏板。","A spring pad for Lightning Slimes."),SlimeText.Pick("白天空闲的成年闪电史莱姆踩下时发电。","Idle adult Lightning Slimes generate electricity by jumping on it during daytime."));
            Add(LightningRodConfig.ID,SlimeText.Pick("引雷针","Lightning Rod"),
                SlimeText.Pick("给攒了一肚子静电的小家伙一个放电的地方。","A place for little critters to let off some static."),
                SlimeText.Pick("储存闪电史莱姆送来的电荷，最多 10 次。顶部储满时输出绿信号，未满时输出红信号。底部输入每次由红转绿，消耗 1 次储能，使附近的苦力怕史莱姆永久带电，并充满 4 格内最近的一节可用空-生物电池。","Stores up to 10 charges from Lightning Slimes. The top output is green only when full. Each red-to-green transition at the bottom input spends one charge to permanently charge nearby Creeper Slimes and fill the nearest available Bio Battery within 4 tiles."));
            string desc=SlimeText.Pick("左侧给归来的小家伙充电，右侧收好它们带回的物品。","Recharge on the left and store collected items on the right.");
            string effect=SlimeText.Pick("在「配置」分配最多 3 只机体，在「储存」勾选要主动清扫的物品。机体按供应优先级收集工作范围内的地面物品。工作范围以左下角充电基座为中心。每次充一只，其余在旁边排队，消耗待机电量。储货上限 10,000 kg。仓满仍可充电，断电仍可卸货。","Assign up to 3 units in Config. In Storage, select loose items for automatic collection at Supply priority. Work range starts at the lower-left charging bay. One unit charges while others wait at idle power. Holds 10,000 kg. Full storage allows charging and power outages allow unloading.");
            Add(BionicChargerConfig.ID,SlimeText.Pick("仿生史莱姆充电站","Bionic Slime Charging Station"),desc,effect);
            string old="STRINGS.BUILDINGS.PREFABS."+LegacyBionicChargerConfig.ID.ToUpperInvariant()+".";
            Strings.Add(old+"NAME",SlimeText.Pick("仿生史莱姆充电站（旧式）","Bionic Slime Charging Station (Legacy)"));
            Strings.Add(old+"DESC",SlimeText.Pick("保留原有占地，支持储存与主动清扫。","Retains its original footprint with storage and automatic collection."));
            Strings.Add(old+"EFFECT",effect);
            Add(BionicParts.Bench,STRINGS.UI.FormatAsLink(SlimeText.Pick("钛金焊接台","Titanium Welding Station"),CodexCache.FormatLinkID(BionicParts.Bench)),SlimeText.Pick("助焊剂清除金属表面的氧化物，让焊料更容易铺开。瓶装氮气排开空气，减轻焊点受热时的氧化。","Soldering Flux removes surface oxides so solder can spread across the metal. Bottled nitrogen displaces air to limit oxidation during soldering."),SlimeText.Pick("制作生物芯片和空-生物电池都需要助焊剂。芯片另需瓶装氮气，可由复制人或中级及以上机体配送。","Both biochips and bio-batteries require Soldering Flux. Duplicants and units of Mk II or higher can deliver bottled Nitrogen for chips."));
            Add(BionicParts.Assembly,SlimeText.Pick("仿生史莱姆组构仪","Bionic Slime Assembler"),SlimeText.Pick("修复富钛星上的遗迹设备后解锁。","Restore the derelict assembler to recover its plans."),SlimeText.Pick("直接选择机体等级组装。初级、中级、高级和皇家机体分别有 1、2、3 和 5 个芯片槽。","Select the chassis grade directly. Mk I, Mk II, Mk III and Royal units have 1, 2, 3 and 5 chip slots, respectively."));
            string ruin="STRINGS.BUILDINGS.PREFABS."+BionicParts.Ruin.ToUpperInvariant()+".";
            Strings.Add(ruin+"NAME",SlimeText.Pick("遗迹组构仪","Derelict Assembler"));
            Strings.Add(ruin+"DESC",SlimeText.Pick("舱内的钛制支架依然完好。","The titanium supports are still intact."));
            Strings.Add(ruin+"EFFECT",SlimeText.Pick("修复后可在基地建造仿生史莱姆组构仪。","Repair to recover the Bionic Slime Assembler plans."));
            Add("PuddingNursery",SlimeText.Pick("晶体保育柜","Crystal Nursery"),SlimeText.Pick("建议放在牧场外，柜中的蛋仍占用牧场空间。","Keep this outside the Stable. Eggs inside still count toward the room's population."),SlimeText.Pick("首次注入 100 kg 皇家凝胶。通电运行时暂停最多 100 枚动物蛋或晶体的孵化和活性衰减。","Requires an initial charge of 100 kg of Royal Gel. While powered, suspends incubation and prevents viability loss for up to 100 Critter Eggs or Crystals."));
            Add("PuddingAdvancedDish",SlimeText.Pick("高级培养皿","Advanced Culture Dish"),SlimeText.Pick("皇家合金制成的培养设备。","A culture dish made from Royal Alloy."),SlimeText.Pick("由牧民制作诱变食物或复苏化石蛋，基础工时均减半。可用自动化信号控制。","Lets Ranchers make mutagenic food or revive fossil eggs in half the usual time. Accepts Automation signals."));
            Add("PuddingDish",SlimeText.Pick("普通培养皿","Culture Dish"),SlimeText.Pick("牧民可以用亲代留下的核心培育新的品种。","Ranchers can use the Cores left behind by adult Slimes to raise new varieties."),SlimeText.Pick("每批制作 5 份诱变核心。喂食对应亲代可提高常规繁殖时出现变种的概率。","Produces 5 servings of Mutagenic Cores per batch. Feeding them to the right parents increases the chance of a variant during regular breeding."));
        }
    }

    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class DishResearch
    {
        static void Postfix(Db __instance)
        {
            MossWater.Register(__instance);
            SlimeJoy.RegisterHug(__instance);
            DessertBonus.Register(__instance);
            Chemistry.AdvancedFarmConfig.Register(__instance);
            PreferredMeal.Register(__instance);
            // Keep the POI unlock record on AnimalControl for colonies that already repaired the ruin.
            Add(__instance,"Smelting",BionicParts.Bench);
            foreach(var id in new[]{SuperGrid.WireId,SuperGrid.BridgeId,SuperGrid.TransformerId})
                Add(__instance,"PrettyGoodConductors",id);
            Add(__instance,"FineDining",PrepTableConfig.ID);
            Chemistry.CellarBuildings.Effects(__instance);
            Add(__instance,"Acoustics",BionicChargerConfig.ID);
            Add(__instance,"Acoustics",TradeStationConfig.ID);
            Add(__instance,"Ranching",BigButtonConfig.ID);
            Add(__instance,"Ranching",LightningRodConfig.ID);
            Add(__instance,"AnimalControl",BionicParts.Assembly);
            Add(__instance,"AnimalControl","PuddingDish");
        }
        static void Add(Db db,string techId,string id)
        {
            var tech=db.Techs.TryGet(techId) ?? db.Techs.Get("AnimalControl");
            if(!tech.unlockedItemIDs.Contains(id)) tech.AddUnlockedItemIDs(id);
        }
    }

    public sealed class DishBasicConfig : DishBase { protected override bool Advanced => false; }
    public sealed class DishAdvancedConfig : DishBase { protected override bool Advanced => true; }

    public abstract class DishBase : IBuildingConfig
    {
        protected abstract bool Advanced {get;}
        internal static int RevivalSeconds(bool advanced)=>advanced?300:600;
        string Station => Advanced ? "PuddingAdvancedDish" : "PuddingDish";
        public override BuildingDef CreateBuildingDef()
        {
            int size=Advanced?3:2;
            var b=BuildingTemplates.CreateBuildingDef(Station,size,size,Advanced?"pudding_advanced_dish_kanim":"pudding_dish_kanim",30,30f,
                new[]{Advanced?1000f:200f},new[]{Advanced?"PuddingAlloyMaterial":"RefinedMetal"},
                1600f,BuildLocationRule.OnFloor,noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            b.RequiresPowerInput=true;
            b.POIUnlockable=!Advanced;
            b.EnergyConsumptionWhenActive=Advanced?960:120;
            b.RequiredSkillPerkID=Db.Get().SkillPerks.CanUseRanchStation.Id;
            b.AudioCategory="Glass";
            if(Advanced)
            {
                b.OverheatTemperature=348.15f; // Royal alloy adds 1000 K once.
                b.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(0,0));
            }
            return b;
        }

        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<DropAllWorkable>();
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            var machine=go.AddOrGet<ComplexFabricator>();
            machine.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            machine.duplicantOperated=true;
            machine.outputOffset=new Vector3(1,1,0);
            go.AddOrGet<FabricatorIngredientStatusManager>();
            go.AddOrGet<CopyBuildingSettings>();
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            BuildingTemplates.CreateComplexFabricatorStorage(go,machine);
            work.overrideAnims=new[]{Assets.GetAnim(Advanced?"anim_interacts_musher_kanim":"anim_interacts_egg_cracker_kanim")};
            StationMotion.ConfigureWorker(work);
            work.requiredSkillPerk=Db.Get().SkillPerks.CanUseRanchStation.Id;
            // The building loader normally adds the controller after this callback.
            if(!Advanced) go.AddOrGet<KBatchedAnimController>().SetSymbolVisiblity("snapto_egg",false);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            if(Advanced) { go.AddOrGet<LogicOperationalController>(); go.AddOrGet<AlloyRepair>(); }
            go.AddOrGet<StationMotion>();go.AddOrGet<Chemistry.YeastCulture>();
            go.GetComponent<KPrefabID>().prefabSpawnFn+=obj=>{
                // Override Fabricate after prefab initialization, leaving ingredient delivery unchanged.
                obj.GetComponent<ComplexFabricator>().choreType=Db.Get().ChoreTypes.Ranch;
                var work=obj.GetComponent<ComplexFabricatorWorkable>();
                work.AttributeConverter=Db.Get().AttributeConverters.CapturableSpeed;
                work.SkillExperienceSkillGroup=Db.Get().SkillGroups.Ranching.Id;
            };
        }

        static string Register(string station,Item[] input,string output,float mass,float time,string desc,string tech=null,
            ComplexRecipe.RecipeNameDisplay display=ComplexRecipe.RecipeNameDisplay.Result)
        {
            var result=new[]{new Item(output,mass,Item.TemperatureOperation.AverageTemperature)};
            var id=ComplexRecipeManager.MakeRecipeID(station,input,result);
            if(ComplexRecipeManager.Get().GetRecipe(id)!=null) return id;
            SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,result){time=time,description=desc,requiredTech=tech,
                nameDisplay=display,fabricators=new List<Tag>{station}});
            return id;
        }
        internal static void RegisterMetallurgy()
        {
            var fuels=GameTags.BasicWoods.Append(new[]{SimHashes.Carbon.CreateTag(),SimHashes.Peat.CreateTag()});
            Register(KilnConfig.ID,new[]{new Item("Ceramic",100),new Item(Goods.Gel,50),new Item(fuels,25)},
                Goods.GelCeramic,100,40,SlimeText.Pick("用 100 kg 陶瓷、50 kg 史莱姆凝胶与 25 kg 燃料二次烧制 100 kg 凝釉瓷。","Fire 100 kg of Ceramic again with 50 kg of Slime Gel and 25 kg of fuel to make 100 kg of Gel-Glazed Ceramic."));
            // The two gel grades have different yields. Keep separate, identifiable orders.
            const string lime="Lime";
            Register(MetalRefineryConfig.ID,new[]{new Item("PuddingRefinedGel",10),new Item(lime,10)},
                Goods.MetalAdhesive,10,40,SlimeText.Pick("10 kg 精炼合金凝胶与 10 kg 石灰制成 10 kg 复合熔剂。","Mix 10 kg of Refined Alloy Gel with 10 kg of Lime to make 10 kg of Composite Flux."),
                display:ComplexRecipe.RecipeNameDisplay.IngredientToResult);
            Register(MetalRefineryConfig.ID,new[]{new Item("PuddingPoorGel",30),new Item(lime,10)},
                Goods.MetalAdhesive,10,40,SlimeText.Pick("30 kg 贫瘠合金凝胶与 10 kg 石灰制成 10 kg 复合熔剂。","Mix 30 kg of Low-Grade Alloy Gel with 10 kg of Lime to make 10 kg of Composite Flux."),
                display:ComplexRecipe.RecipeNameDisplay.IngredientToResult);
            Register(MetalRefineryConfig.ID,new[]{new Item("Steel",50),new Item("PuddingRefinedGel",40),
                new Item(Goods.MetalAdhesive,10)},MemorySteel.Id,60,40,
                SlimeText.Pick("将 50 kg 钢、40 kg 精炼合金凝胶和 10 kg 复合熔剂炼成 60 kg 记忆钢。加工损耗 40 kg。","Refine 50 kg of Steel, 40 kg of Refined Alloy Gel and 10 kg of Composite Flux into 60 kg of Memory Steel. Processing loss is 40 kg."));
            var tungsten=Register(MetalRefineryConfig.ID,new[]{new Item("Steel",40),new Item("Tungsten",40),
                new Item(Goods.MetalAdhesive,10),new Item("PuddingRefinedGel",20)},TungstenSteel.Id,100,40,TungstenSteel.Recipe);
            ComplexRecipeManager.Get().AddObsoleteIDMapping(
                "MetalRefinery_I_IronOre_Wolframite_PuddingMetalAdhesive_O_PuddingTungstenSteel",tungsten);
            const string furnace=SupermaterialRefineryConfig.ID;
            const string alloy="PuddingRoyalAlloy";
            // Cores are stored by mass. A steel core weighs 10 kg, as does the rainbow core.
            var input=new[]{new Item("TempConductorSolid",2000),new Item("Isoresin",100),
                new Item("Diamond",500),new Item("PuddingRainbowCore",10),
                new Item(Goods.MetalAdhesive,300),new Item("PuddingSteelCore",100)};
            var current=Register(furnace,input,alloy,3000,120,
                SlimeText.Pick("每批消耗 300 kg 复合熔剂、10 枚钢化核心（100 kg）和 1 枚彩虹核心（10 kg）等原料，产出 3,000 kg 皇家合金。","Each batch produces 3,000 kg of Royal Alloy. Key ingredients include 300 kg of Composite Flux, 10 Tempered Cores (100 kg) and 1 Rainbow Core (10 kg)."),"PuddingRoyalMetallurgy");
            // Preserve the old recipe ID for the game's obsolete-ID lookup, without
            // registering a second recipe that could bypass the new ingredients.
            var previous=ComplexRecipeManager.MakeRecipeID(furnace,
                new[]{input[0],input[1],input[2],input[3],new Item("PuddingRefinedGel",400)},
                new[]{new Item(alloy,3000)});
            ComplexRecipeManager.Get().AddObsoleteIDMapping(previous,current);
        }
        public override void ConfigurePost(BuildingDef def)
        {
            base.ConfigurePost(def);
            if(Assets.TryGetPrefab(Goods.Core)==null) return;
            Register(Station,new[]{new Item(FossilLockerConfig.Egg,1),new Item(Goods.Gel,50),new Item("Water",100)},
                "PuddingLightningSlimeCrystal",1,RevivalSeconds(Advanced),SlimeText.Pick("复苏尘封化石蛋，得到一枚闪电史莱姆蛋。","Revive a fossil to obtain a Lightning Slime Egg."));
            void Feed(string core,Item ingredient,string product,string target)
                =>Register(Station,new[]{new Item(core,10),ingredient},product,5,Advanced?30:60,SlimeText.Pick("每份 500 千卡。","Each serving provides 500 kcal. ")+target);
            Feed(Goods.Core,new Item(BasicFabricConfig.ID,2),"PuddingFiberFeed",SlimeText.Pick("喂给初阶史莱姆以培育绒苔史莱姆。","Feed to a Basic Slime to breed Mossy Slimes."));
            Feed(Goods.Core,new Item(new Tag[]{"Copper","Iron","Gold","Aluminum","Cobalt","Nickel","Zinc","Tungsten",FieldMinerals.Tin,BionicParts.Titanium},50),
                "PuddingMetalFeed",SlimeText.Pick("喂给初阶史莱姆以培育光滑史莱姆。","Feed to a Basic Slime to breed Smooth Slimes."));
            Feed("PuddingMidCore",new Item("Polypropylene",50),"PuddingPlasticFeed",SlimeText.Pick("喂给绒苔史莱姆以培育脂晶史莱姆。","Feed to a Mossy Slime to breed Resin Slimes."));
            Feed("PuddingMidCore",new Item("PuddingRefinedGel",50),"PuddingSteelFeed",SlimeText.Pick("喂给光滑史莱姆以培育炽钢史莱姆。","Feed to a Smooth Slime to breed Blazing Steel Slimes."));
            if(Advanced)
            {
                foreach(var kind in Species.All)
                    if(kind.Ultimate)
                        Register(Station,new[]{new Item(kind.Core,10),new Item("PuddingRoyalGel",100)},
                            kind.Egg,1,300,SlimeText.Pick("培育一枚","Grow one ")+kind.Name+SlimeText.Pick("晶体，30 周期后孵出温顺幼体。"," Crystal. A tame hatchling will emerge after 30 cycles."),RoyalKnowledge.Bio);
                Register(Station,new[]{new Item("PuddingRainbowCore",10),new Item(Goods.Plain,1)},
                    "PuddingPuddingSlimeCrystal",1,150,SlimeText.Pick("培育一枚布丁史莱姆晶体，孵化出温顺幼体。","Grow a Pudding Slime Crystal that hatches into a tame baby."));
                RegisterMetallurgy();
            }
        }
    }

    // Wildness normally starts at 100. Set it only on freshly cultured eggs, never on a loaded or laid egg.
    [HarmonyPatch(typeof(ComplexFabricator),"SpawnOrderProduct")]
    static class CulturedPudding
    {
        static void Postfix(ComplexFabricator __instance,ref List<GameObject> __result)
        {
            if(__result==null)return;
            var station=__instance.gameObject.PrefabID();
            if(station!="PuddingAdvancedDish" && station!="PuddingDish")return;
            foreach(var egg in __result)
            {
                if(!egg)continue;
                var s=Species.Lookup(egg.PrefabID().Name);
                if(s==null || !(s.Lightning || (station=="PuddingAdvancedDish" && (s.IsPudding || s.Ultimate))) || egg.PrefabID()!=s.Egg)continue;
                var wild=Db.Get().Amounts.Wildness.Lookup(egg);
                if(wild!=null)wild.value=0;
            }
        }
    }
}


