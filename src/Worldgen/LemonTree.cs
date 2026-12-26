using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using L = Pudding.Slimes.LemonRules;

namespace Pudding.Slimes
{
    internal static class LemonPlant
    {
        internal static string Link(string id,string text)
            => STRINGS.UI.FormatAsLink(text,CodexCache.FormatLinkID(id));

        internal static string Register(string id,string label,string desc,string cultivation)
        {
            string key="STRINGS.CREATURES.SPECIES."+id.ToUpperInvariant()+".";
            string linked=Link(id,label);
            Strings.Add(key+"NAME",linked);
            Strings.Add(key+"DESC",desc);
            Strings.Add(key+"DOMESTICATEDDESC",cultivation);
            return linked;
        }

        internal static GameObject Create(bool branch,string label,string desc)
        {
            string id=branch?L.Branch:L.Tree;
            var tags=new List<Tag>();
            if(branch) tags.AddRange(new Tag[]{GameTags.PlantBranch,GameTags.HideFromSpawnTool,GameTags.HideFromCodex});
            var plant=EntityTemplates.CreatePlacedEntity(id,label,desc,branch?8f:2f,
                Assets.GetAnim(L.Bank),"idle_empty",branch?Grid.SceneLayer.BuildingFront:Grid.SceneLayer.Building,
                1,branch?1:2,default(EffectorValues),default(EffectorValues),SimHashes.Creature,tags,298.15f);
            // ExtendEntityToBasicPlant reuses the Uprootable already present on this branch.
            if(branch) plant.AddOrGet<LemonBranchCut>();
            EntityTemplates.ExtendEntityToBasicPlant(plant,new Crop.CropVal(L.Fruit,branch?L.FruitTime:L.TrunkTime),
                258.15f,L.MinTemp,L.MaxTemp,398.15f,
                new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},
                pressure_sensitive:true,pressure_warning_low:.15f,can_drown:true,can_tinker:!branch,
                require_solid_tile:!branch,should_grow_old:false,max_radiation:9800f,
                baseTraitId:id+"Original",baseTraitName:label);
            return plant;
        }

        internal static StandardCropPlant.AnimSet Clips(string prefix,bool regrow)
        {
            return new StandardCropPlant.AnimSet {
                grow=prefix+(regrow?"regrow":"grow"), grow_pst=prefix+"grow_pst",
                idle_full=prefix+"idle_full", harvest=prefix+"harvest", waning=prefix+"waning",
                wilt_base=prefix+"wilt", wilt_recover_base=prefix+"recover"
            };
        }
    }

    public sealed class PuddingLemonTreeConfig : IHasDlcRestrictions
#if PUDDING_LEMON_CULTIVATION
        , IEntityConfig
#endif
    {
        public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public string[] GetForbiddenDlcIds()=>null;
        public GameObject CreatePrefab()
        {
            string desc=Pick("柠檬树的五根枝条分别开花结果。用收割命令摘果，用挖掘命令砍下选中的枝条。主干会在空出的枝位上长出新枝。",
                "Each of the five branches flowers and fruits separately. Harvest picks lemons. Dig cuts the targeted branch, which regrows from the trunk.");
            string care=Pick("主干占 1×2 格，树冠完全展开占 3×3 格。主干成熟需要 7.5 周期（人工种植）或 30 周期（野生）。人工种植时，整棵树每周期消耗 "+L.Water+" kg 清水和 "+L.Dirt+" kg 泥土。每枝每 5 周期结 1 颗柠檬，五枝合计平均每周期 600 千卡。枝条生长 4.5 周期后可砍取 75 kg 木材。",
                "The trunk needs 1×2 cells and the full canopy fits in 3×3. The trunk matures in 7.5 cycles when farmed or 30 cycles in the wild. The entire domestic tree uses "+L.Water+" kg of Water and "+L.Dirt+" kg of Dirt per cycle. Each branch bears one lemon every 5 cycles. Five branches average 600 kcal per cycle. A branch can be cut for 75 kg of Wood after 4.5 cycles.");
            string label=LemonPlant.Register(L.Tree,Pick("柠檬树","Lemon Tree"),desc,care);
            var tree=LemonPlant.Create(false,label,desc);
            // Like a native branching crop, the trunk propagates harvest designations only.
            tree.UpdateComponentRequirement<Harvestable>(required:false);
            var grower=tree.AddOrGetDef<PlantBranchGrower.Def>();
            grower.preventStartSMIOnSpawn=true;
            grower.BRANCH_PREFAB_NAME=L.Branch;
            grower.MAX_BRANCH_COUNT=L.Sites.Length;
            grower.BRANCH_OFFSETS=System.Array.ConvertAll(L.Sites,s=>new CellOffset(s.X,s.Y));
            grower.propagateHarvestDesignation=true;
            tree.AddOrGet<BuddingTrunk>();
            tree.AddOrGet<StandardCropPlant>().anims=LemonPlant.Clips("",false);
            tree.GetComponent<StandardCropPlant>().wiltsOnReadyToHarvest=true;
            EntityTemplates.ExtendPlantToIrrigated(tree,new[]{new PlantElementAbsorber.ConsumeInfo {
                tag=ElementLoader.FindElementByHash(SimHashes.Water).tag,massConsumptionRate=L.Water/L.Cycle }});
            EntityTemplates.ExtendPlantToFertilizable(tree,new[]{new PlantElementAbsorber.ConsumeInfo {
                tag=GameTags.Dirt,massConsumptionRate=L.Dirt/L.Cycle }});
            string seedName=LemonPlant.Link(L.Seed,Pick("柠檬籽","Lemon Seed"));
            string seedDesc=Pick("种下这颗柠檬籽可以长出柠檬树。","A seed that grows into a Lemon Tree.");
            const string seedKey="STRINGS.CREATURES.SPECIES.SEEDS.PUDDINGLEMONTREE.";
            Strings.Add(seedKey+"NAME",seedName);
            Strings.Add(seedKey+"DESC",seedDesc);
            var seed=EntityTemplates.CreateAndRegisterSeedForPlant(tree,this,SeedProducer.ProductionType.DigOnly,
                L.Seed,seedName,seedDesc,Assets.GetAnim("pudding_lemon_tree_seed_kanim"),
                additionalTags:new List<Tag>{GameTags.CropSeed},domesticatedDescription:care,sortOrder:4);
            EntityTemplates.CreateAndRegisterPreviewForPlant(seed,L.Tree+"_preview",Assets.GetAnim(L.Bank),"place",1,2);
            return tree;
        }
        public void OnPrefabInit(GameObject inst){}
        public void OnSpawn(GameObject inst){}
    }

    public sealed class PuddingLemonTreeBranchConfig : IHasDlcRestrictions
#if PUDDING_LEMON_CULTIVATION
        , IEntityConfig
#endif
    {
        public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public string[] GetForbiddenDlcIds()=>null;
        public GameObject CreatePrefab()
        {
            string desc=Pick("收割只摘柠檬。用挖掘命令砍下长成的枝条可获得 75 千克木材，未摘的果实会损失。幼枝不产木材。",
                "Harvest picks the lemon. Dig cuts a mature branch for 75 kg of Wood and discards unpicked fruit. Young shoots yield no Wood.");
            string label=LemonPlant.Register(L.Branch,Pick("柠檬树枝杈","Lemon Tree Branch"),desc,desc);
            var branch=LemonPlant.Create(true,label,desc);
            branch.AddOrGet<TreeBud>();
            branch.AddOrGet<StandardCropPlant>().wiltsOnReadyToHarvest=true;
            branch.AddOrGet<BudUprootedMonitor>();
            branch.AddOrGet<CodexEntryRedirector>().CodexID=L.Tree;
            var def=branch.AddOrGetDef<PlantBranch.Def>();
            def.preventStartSMIOnSpawn=true;
            def.animationSetupCallback=Position;
            return branch;
        }
        static void Position(PlantBranchGrower.Instance parent,PlantBranch.Instance branch)
        {
            CellOffset delta=Grid.GetOffset(Grid.PosToCell(parent),Grid.PosToCell(branch));
            int i=L.Index(delta.x,delta.y);
            if(i<0) return;
            var view=branch.GetComponent<KBatchedAnimController>();
            view.Offset=new Vector3(-delta.x,-delta.y,0f);
            branch.GetComponent<LemonBranchCut>().Bind(L.Sites[i].Prefix);
        }
        public void OnPrefabInit(GameObject inst)
        {
            inst.GetComponent<Harvestable>().readyForHarvestStatusItem=Db.Get().CreatureStatusItems.ReadyForHarvest_Branch;
        }
        public void OnSpawn(GameObject inst){}
    }

    [EntityConfigOrder(1)]
    public sealed class PuddingLemonConfig : IEntityConfig,IHasDlcRestrictions
    {
        public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public string[] GetForbiddenDlcIds()=>null;
        public GameObject CreatePrefab()
        {
            string name=LemonPlant.Link(L.Fruit,Pick("柠檬","Lemon"));
            string desc=Pick("可以生吃。烹饪前先在厨房备料台剥皮，用去皮柠檬制作缤纷果冻，用柠檬皮调配植物精油。每根枝条每 5 周期结 1 颗柠檬，含 600 千卡。整棵树有 1～5 根结果枝时，平均每周期可收获 120～600 千卡。",
                "Eat it raw or peel it at a Kitchen Prep Table before cooking. Use the peeled fruit in Rainbow Jelly and the peel in Plant Oil. Each branch grows one 600 kcal lemon every 5 cycles. With one to five fruiting branches, a tree averages 120–600 kcal per cycle.");
            const string key="STRINGS.ITEMS.FOOD.PUDDINGLEMON.";
            Strings.Add(key+"NAME",name);
            Strings.Add(key+"DESC",desc);
            var fruit=EntityTemplates.CreateLooseEntity(L.Fruit,name,desc,1f,false,Assets.GetAnim("pudding_lemon_kanim"),
                "object",Grid.SceneLayer.Front,EntityTemplates.CollisionShape.RECTANGLE,.5f,.44f,true);
            var food=EdiblesManager.GetFoodInfo(L.Fruit) ?? new EdiblesManager.FoodInfo(L.Fruit,
                L.Kcal*1000f,L.Quality,255.15f,277.15f,L.FreshCycles*L.Cycle,true,true);
            return EntityTemplates.ExtendEntityToFood(fruit,food);
        }
        public void OnPrefabInit(GameObject inst){}
        public void OnSpawn(GameObject inst){}
    }
}
