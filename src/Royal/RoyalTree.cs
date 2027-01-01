using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    public static class RoyalKnowledge
    {
        internal const string Root = "PuddingRoyalKnowledge", Metal = "PuddingRoyalMetallurgy",
            Bio = "PuddingRoyalBiology", Space = "PuddingRoyalSpace", Point = "PuddingRoyalResearch";
        internal static readonly string[] Ids = { Root, Metal, Bio, Space };
        internal static bool Open => Db.Get().Techs.TryGet(Root)?.IsComplete() == true;
        internal static bool CanSelect(Tech tech) => tech==null || !Ids.Contains(tech.Id) || Open;

        // A saved reunion may predate the native research record.
        public static void OnReunion()
        {
            var root = Db.Get().Techs.TryGet(Root);
            if(root == null || Research.Instance == null || root.IsComplete()) return;
            Research.Instance.GetOrAdd(root).Purchased();
            Game.Instance.Trigger((int)GameHashes.ResearchComplete, root);
        }
    }

    [HarmonyPatch(typeof(Techs), nameof(Techs.Load))]
    internal static class RoyalTree
    {
        static void Postfix(Techs __instance)
        {
            if(!DlcManager.IsExpansion1Active() || __instance.TryGet(RoyalKnowledge.Root)!=null) return;
            var anchor = __instance.TryGet("CryoFuelPropulsion");
            if(anchor==null) anchor=__instance.resources.LastOrDefault(t=>t.FoundNode && !string.IsNullOrEmpty(t.category));
            if(anchor==null) { Debug.LogWarning("[PuddingSlimes] No research tree layout loaded"); return; }
            var ids = RoyalKnowledge.Ids;
            string[][] parents = {
                new string[0],
                new[]{ids[0],"Catalytics","HighTempForging"},
                new[]{ids[1],"AnimalControl","Bioengineering"},
                new[]{ids[0],"Catalytics","SolidManagement","SpaceProgram","HighVelocityDestruction","CryoFuelPropulsion"}
            };
            // A disabled optional branch must not remove all four story nodes.
            var layout=__instance.resources.Where(t=>t.FoundNode).ToList();
            // ResearchEntry grows beyond the layout node for five cost bars and three rows of unlocks.
            // Reserve room for both selection frames before native prerequisite lines are built.
            float rowStep = Mathf.Max(420f,anchor.height+100f);
            float y = layout.Min(t=>t.center.y) - rowStep;
            float x = layout.Max(t=>t.center.x);
            float step = Mathf.Max(420f,anchor.width+120f);
            string[] names = {SlimeText.Pick("皇族知识","Royal Knowledge"),SlimeText.Pick("皇家冶金","Royal Metallurgy"),SlimeText.Pick("皇家生物技术","Royal Biotechnology"),SlimeText.Pick("皇家航天技术","Royal Spaceflight")};
            string[] desc = {SlimeText.Pick("皇后与公主重逢时自动完成，解锁史莱姆研究台。","Completes automatically when the Queen and Princess reunite, unlocking the Slime Research Station."),SlimeText.Pick("在分子熔炉中冶炼皇家合金。","Forge Royal Alloy in the Molecular Forge."),SlimeText.Pick("解锁高级培养皿和晶体保育柜。","Unlock the Advanced Culture Dish and Crystal Nursery."),SlimeText.Pick("用星尘驱动火箭。\n扩充载货、采矿和居住空间。","Power rockets with Stardust.\nExpand cargo, mining and living space.")};
            string requirement=SlimeText.Pick("需先让皇后与公主重逢，解锁「皇族知识」。","Reunite the Queen and Princess to unlock Royal Knowledge first.");
            string[][] unlocks = {new[]{RoyalLabConfig.ID,RoyalKnowledge.Point},new[]{"PuddingRoyalAlloy",RoyalBlastGeneratorConfig.ID},new[]{"PuddingAdvancedDish","PuddingNursery"},RocketSpecs.Ids.Concat(new[]{StarGateConfig.ID,StarFreightConfig.ID}).ToArray()};
            string[] types = {"basic","advanced","nuclear","orbital",RoyalKnowledge.Point};
            int[,] costs = {{0,0,0,0,1},{50,70,40,30,50},{70,100,80,50,100},{150,150,100,100,150}};
            for(int i=0;i<4;i++)
            {
                string k="STRINGS.RESEARCH.TECHS."+ids[i].ToUpperInvariant();
                Strings.Add(k+".NAME",names[i]);
                Strings.Add(k+".DESC",i==0 ? desc[i] : desc[i]+"\n"+requirement);
                var prices = new Dictionary<string,float>();
                for(int j=0;j<5;j++) if(costs[i,j]>0) prices.Add(types[j],costs[i,j]);
                var t = new Tech(ids[i],new List<string>(unlocks[i]),__instance,prices);
                t.SetNode(new ResourceTreeNode {
                    width=anchor.width,height=anchor.height,
                    nodeX=x+(i==3 ? 1:i)*step-anchor.width/2,
                    nodeY=y+anchor.height/2-(i==3 ? rowStep:0)
                },anchor.category);
                foreach(var id in parents[i])
                {
                    var p=__instance.TryGet(id);
                    if(p==null)
                    {
                        Debug.LogWarning("[PuddingSlimes] Inactive research prerequisite "+id+" for "+ids[i]);
                        continue;
                    }
                    p.unlockedTech.Add(t);
                    t.requiredTech.Add(p);
                }
                t.tier=Techs.GetTier(t);
            }
            Debug.Log("[PuddingSlimes] Registered 4 royal technologies");
        }
    }

    [HarmonyPatch(typeof(TechItems),nameof(TechItems.Init))]
    internal static class RoyalUnlocks
    {
        static void Postfix(TechItems __instance)
        {
            if(!DlcManager.IsExpansion1Active() || Db.Get().Techs.TryGet(RoyalKnowledge.Root)==null) return;
            if(__instance.TryGet(RoyalKnowledge.Point)==null)
                __instance.AddTechItem(RoyalKnowledge.Point,SlimeText.Pick("皇族研究","Royal Research"),SlimeText.Pick("在史莱姆研究台消耗 5 kg 皇家凝胶，获得 1 点皇族研究。","Consume 5 kg of Royal Gel at the Slime Research Station to earn 1 Royal Research point."),
                    (id,ui)=>StationIcons.Get(RoyalKnowledge.Point) ?? Assets.GetSprite("research_type_beta_icon"));
            if(__instance.TryGet("PuddingRoyalAlloy")==null)
                __instance.AddTechItem("PuddingRoyalAlloy",SlimeText.Pick("皇家合金","Royal Alloy"),SlimeText.Pick("解锁分子熔炉中的皇家合金配方。","Unlock the Royal Alloy recipe at the Molecular Forge."),
                    (id,ui)=>StationIcons.Get(RoyalKnowledge.Metal) ?? Assets.GetSprite("research_type_beta_icon"));
        }
    }

    [HarmonyPatch(typeof(Research),"OnPrefabInit")]
    internal static class RoyalPoints
    {
        static void Postfix(Research __instance)
        {
            if(!DlcManager.IsExpansion1Active() || __instance.researchTypes.Types.Any(type=>type.id==RoyalKnowledge.Point)) return;
            __instance.researchTypes.Types.Add(new ResearchType(RoyalKnowledge.Point,SlimeText.Pick("皇族研究","Royal Research"),
                SlimeText.Pick("在史莱姆研究台观察皇家凝胶。","Study Royal Gel at the Slime Research Station."),StationIcons.Get(RoyalKnowledge.Point) ?? Assets.GetSprite("research_type_beta_icon"),
                new Color(.9f,.6f,.95f),new[]{new Recipe.Ingredient(RoyalLabConfig.Gel.ToTag(),5f)},
                60f,RoyalLabConfig.Animation,new[]{RoyalLabConfig.ID},SlimeText.Pick("观察 5 kg 皇家凝胶获得 1 点皇族研究。","Study 5 kg of Royal Gel to earn 1 Royal Research point.")));
        }
    }

    [HarmonyPatch(typeof(Research),nameof(Research.SetActiveResearch))]
    internal static class RoyalGate
    {
        static bool Prefix(Tech tech) => RoyalKnowledge.CanSelect(tech);
    }

    // OnResearchClicked cancels the current queue before calling SetActiveResearch.
    // Keep the entry interactive for hover, prerequisite lines and sidebar navigation.
    [HarmonyPatch(typeof(ResearchEntry),"OnResearchClicked")]
    internal static class RoyalEntryGate
    {
        static bool Prefix(Tech ___targetTech,KToggle ___toggle)
        {
            if(RoyalKnowledge.CanSelect(___targetTech)) return true;
            ___toggle.isOn=false;
            return false;
        }
    }

    internal static class RoyalPlan
    {
        internal static void RegisterBuildings()
        {
            StationIcons.Register();
            if(DlcManager.IsExpansion1Active()) RoyalModuleConfig.Register();
            const string key="STRINGS.BUILDINGS.PREFABS.PUDDINGROYALLAB";
            Strings.Add(key+".NAME",SlimeText.Pick("史莱姆研究台","Slime Research Station"));
            Strings.Add(key+".DESC",SlimeText.Pick("一小滴皇家凝胶里藏着皇族的秘密。","A single drop of Royal Gel holds the secrets of the royal family."));
            Strings.Add(key+".EFFECT",SlimeText.Pick("可由具备高级研究技能的复制人或启用研究的皇家机体操作。每消耗 5 kg 皇家凝胶获得 1 点皇族研究，基础用时 60 秒。","Requires a Duplicant with Advanced Research or a Royal chassis with research enabled. Each Royal Research point costs 5 kg of Royal Gel and takes 60 seconds at base speed."));
            ModUtil.AddBuildingToPlanScreen("Equipment",RoyalLabConfig.ID,"research","AdvancedResearchCenter");
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[RoyalLabConfig.ID]="research";
        }
    }

    public sealed class RoyalLabConfig : IBuildingConfig
    {
        public const string ID="PuddingRoyalLab", Gel="PuddingRoyalGel";
        internal const string Animation="pudding_royal_lab_kanim";
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(ID,4,3,Animation,30,30f,
                new float[]{200,100,50},new[]{"Steel","Glass","PuddingGelMaterial"},1600f,BuildLocationRule.OnFloor,
                decor:TUNING.BUILDINGS.DECOR.NONE,noise:TUNING.NOISE_POLLUTION.NOISY.TIER1);
            def.RequiresPowerInput=true;
            def.EnergyConsumptionWhenActive=480;
            def.SelfHeatKilowattsWhenActive=4;
            def.ExhaustKilowattsWhenActive=.5f;
            def.RequiredSkillPerkID=Db.Get().SkillPerks.AllowAdvancedResearch.Id;
            def.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(0,0));
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.ScienceBuilding);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            Prioritizable.AddRef(go);
            var storage=go.AddOrGet<Storage>();
            storage.capacityKg=50;
            storage.showInUI=true;
            storage.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
            var fetch=go.AddOrGet<ManualDeliveryKG>();
            fetch.SetStorage(storage);
            fetch.RequestedItemTag=Gel;
            fetch.refillMass=10.001f;
            fetch.capacity=0;
            fetch.MinimumMass=5;
            fetch.choreTypeIDHash=Db.Get().ChoreTypes.ResearchFetch.IdHash;
            var lab=go.AddOrGet<RoyalLab>();
            lab.requiredSkillPerk=Db.Get().SkillPerks.AllowAdvancedResearch.Id;
            lab.overrideAnims=new[]{Assets.GetAnim("anim_interacts_research2_kanim")};
            StationMotion.ConfigureWorker(lab);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<StationMotion>();
        }
    }
}

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(ResearchScreenSideBar),"GetTechMatchScore")]
    internal static class RoyalSidebar
    {
        // The root has no tech prerequisites, but only the reunion can complete it.
        static readonly System.Reflection.FieldInfo Filter=AccessTools.Field(typeof(ResearchScreenSideBar),"completionFilter");

        static void Postfix(ResearchScreenSideBar __instance,string techID,ref int __result)
        {
            if(__result>0 && techID==RoyalKnowledge.Root && Filter?.GetValue(__instance)?.ToString()=="Available")
                __result=0;
        }
    }

    [HarmonyPatch(typeof(ResearchSideScreen),nameof(ResearchSideScreen.IsValidForTarget))]
    internal static class RoyalLabTarget
    {
        static void Postfix(GameObject target,ref bool __result)
        {
            if(target!=null && target.GetComponent<RoyalLab>()!=null) __result=true;
        }
    }

    [HarmonyPatch(typeof(ResearchSideScreen),"RefreshDisplayState")]
    internal static class RoyalLabDisplay
    {
        static void Postfix(ResearchSideScreen __instance)
        {
            if(SelectTool.Instance==null || SelectTool.Instance.selected==null) return;
            var lab=SelectTool.Instance.selected.GetComponent<RoyalLab>();
            if(lab==null) return;
            __instance.researchButtonIcon.sprite=Research.Instance.GetResearchType(RoyalKnowledge.Point).sprite;
            lab.Attach(__instance);
        }
    }
}
