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
            // Each fruiting branch owns a native FarmTinker job, like an Arbor Tree branch.
            // Only the trunk needs rooting, irrigation and the recurring sulfur supply.
            EntityTemplates.ExtendEntityToBasicPlant(plant,new Crop.CropVal(L.Fruit,branch?L.FruitTime:L.TrunkTime),
                258.15f,L.MinTemp,L.MaxTemp,398.15f,
                new[]{SimHashes.Oxygen,SimHashes.ContaminatedOxygen,SimHashes.CarbonDioxide},
                pressure_sensitive:true,pressure_warning_low:.15f,can_drown:true,can_tinker:true,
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
            string care=Pick("主干占 1×2 格，树冠完全展开占 3×3 格。主干成熟需要 7.5 周期（人工种植）或 30 周期（野生）。人工种植时，整棵树每周期消耗 "+L.NutrientKg+" kg 初级营养液和 "+L.SulfurKg+" kg 硫。每枝每 5 周期结 1 颗柠檬，在厨房备料台剥皮后方可食用。枝条生长 4.5 周期后可砍取 75 kg 木材。",
                "The trunk needs 1×2 cells and the full canopy fits in 3×3. The trunk matures in 7.5 cycles when farmed or 30 cycles in the wild. The entire domestic tree uses "+L.NutrientKg+" kg of Basic Nutrient Solution and "+L.SulfurKg+" kg of Sulfur per cycle. Each branch bears one lemon every 5 cycles. Peel it at a Kitchen Prep Table before eating. A branch can be cut for 75 kg of Wood after 4.5 cycles.");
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
                tag=TagManager.Create(ValeRules.Nutrient),massConsumptionRate=L.NutrientKg/L.Cycle }});
            EntityTemplates.ExtendPlantToFertilizable(tree,new[]{new PlantElementAbsorber.ConsumeInfo {
                tag=SimHashes.Sulfur.CreateTag(),massConsumptionRate=L.SulfurKg/L.Cycle }});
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
            string desc=Pick("在温室内，每根枝杈可单独用微肥照料。每枝摘果时有 10% 的基础概率额外获得 1 粒柠檬籽，收割者的农业属性可提高概率。用挖掘命令砍下长成的枝条可获得 75 千克木材，未摘的果实会损失。幼枝不产木材。",
                "Each branch can be tended separately with Micronutrient Fertilizer in a Greenhouse. Picking a lemon has a 10% base chance to yield one extra Lemon Seed. The harvester's Agriculture increases the chance. Dig cuts a mature branch for 75 kg of Wood and discards unpicked fruit. Young shoots yield no Wood.");
            string label=LemonPlant.Register(L.Branch,Pick("柠檬树枝杈","Lemon Tree Branch"),desc,desc);
            var branch=LemonPlant.Create(true,label,desc);
            // StandardCropPlant emits CropPicked only for the branch which bore fruit.
            // Keep the trunk's DigOnly seed. Pruning a branch must never refund another one.
            branch.AddOrGet<SeedProducer>().Configure(L.Seed,SeedProducer.ProductionType.HarvestOnly,1);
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
            // The greenhouse may predate the shoot. Replay the trunk's current room
            // on attachment and save restoration, just as PlantBranchGrower does on room changes.
            var room=parent.GetComponent<RoomTracker>()?.room;
            if(room!=null)branch.gameObject.Trigger((int)GameHashes.UpdateRoom,room);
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
            return Goods.Food(L.Fruit,Pick("柠檬","Lemon"),
                Pick("先在厨房备料台剥皮。去皮柠檬可以直接吃、制作缤纷果冻，或在备料台加等重清水榨成果浆酿酒。柠檬皮与植物纤维加水粉碎后可静置提取植物精油。",
                    "Peel at a Kitchen Prep Table first. Eat the Peeled Lemon, use it in Rainbow Jelly or blend with an equal mass of Water at the table to make pulp for brewing. Use the peel to make Plant Oil."),
                "pudding_lemon_kanim",0f,0,L.FreshCycles,width:.5f,height:.44f);
        }
        public void OnPrefabInit(GameObject inst){}
        public void OnSpawn(GameObject inst){}
    }
}
