using System;
using HarmonyLib;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class CellarBuildings
    {
        static void Prefix()
        {
            Strings.Add(CaskSealSlider.Title,Pick("自动封桶比例","Seal at Fill"));
            Strings.Add(CaskSealSlider.Tip,Pick("设定装入多少酒后停止配送并开始陈化。","Set the fill level at which deliveries stop and aging starts."));
            Strings.Add(KegBatch.SliderKey,Pick("每批主料用量","Ingredients per Batch"));
            Strings.Add(KegBatch.HintKey,Pick("按主料质量设定每桶用量。","Set the mass of ingredients for one batch."));
            Add(KegConfig.ID,Pick("酿酒桶","Fermentation Keg"),
                Pick($"装入 10～50 kg 主料，另加 1% 活性酵母。左下白口接收配方所需的汁液，未接管时配送瓶装原料。蔗糖和酵母另行配送。厨师接种后全速发酵 0.8～4 周期。可选每瓶 2 kg 或管道出酒。桶内酒温 15～25 ℃ 时全速发酵，10～30 ℃ 内其余温度半速。全速时桶身自产热 {FermentRule.FullHeatDtu} DTU/s，减速时按比例降低。\n{KegPressure.Summary}",
                    $"Load 10–50 kg plus 1% Active Yeast. Supply juice or wort through the lower left inlet or deliver bottles when disconnected. Deliver sugar and yeast separately. Ferment for 0.8–4 cycles at full speed after inoculation. Choose 2 kg bottles or a pipe. Full speed at 15–25 °C, half speed in the rest of the 10–30 °C range. The keg produces {FermentRule.FullHeatDtu} DTU/s at full speed. Heat scales with fermentation speed.\n{KegPressure.Summary}"));
            Add(CaskConfig.ID,Pick("储酒桶","Wine Cask"),
                Pick("每桶最多 100 kg。选好普通酒并允许配送，左下白口接收同款酒液，断管后改送瓶装酒。达到设定比例自动封桶，默认 100%。也可点击「封桶陈化」提前封桶。封桶后只可取酒，剩余酒液陈化满 50 周期成为珍品窖藏。",
                    "Holds 100 kg. Select a standard wine and allow deliveries. The lower left inlet accepts that wine. Disconnect for bottles. The cask seals at the target fill (default 100%). Press Seal and Age to seal early. Once sealed, only withdrawals are allowed. The remainder becomes Cellar Reserve after 50 sealed cycles."));
            Add(TavernConfig.ID,Pick("吧台","Bar Counter"),
                Pick("休息时可独饮，也可两三人碰杯。每杯 500 g，饮用需 15 秒。普通酒使士气 +2，窖藏酒使士气 +4。微醺时艺术 +5，走路可能滑倒。",
                    "One to three Duplicants can drink together during downtime. A 500 g glass takes 15 s and grants +2 Morale, or +4 for reserve. Tipsy Duplicants gain +5 Creativity and may slip while walking."));
        }
        static void Add(string id,string title,string effect)
        {
            string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",STRINGS.UI.FormatAsLink(title,CodexCache.FormatLinkID(id)));
            Strings.Add(key+"DESC",Pick("酒温超过 50 ℃ 会变质成等质量的污染水。",
                "Wine above 50 °C turns into an equal mass of Polluted Water."));
            Strings.Add(key+"EFFECT",effect);
            ModUtil.AddBuildingToPlanScreen("Food",id,"cooking","MicrobeMusher");
            BUILDINGS.PLANSUBCATEGORYSORTING[id]="cooking";
        }
        internal static BuildingDef Def(string id,string bank,int width,float wood,float metal)
        {
            var def=BuildingTemplates.CreateBuildingDef(id,width,2,"pudding_"+bank+"_kanim",30,20,
                new[]{wood,metal},new[]{"WoodLog","RefinedMetal"},1600,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            def.DefaultAnimState="idle";def.Overheatable=false;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.FOOD);
            return def;
        }
        internal static void Button(GameObject obj,string title,System.Action fn,string hint,bool ready=true)
        {
            Game.Instance.userMenu.AddButton(obj,new KIconButtonMenu.ButtonInfo("action_empty_contents",
                title,fn,tooltipText:hint,is_interactable:ready));
        }
        internal static void Play(GameObject go,string name)
        {
            var anim=go.GetComponent<KBatchedAnimController>();
            if(anim!=null && anim.currentAnim!=new HashedString(name))anim.Play(name,KAnim.PlayMode.Loop);
        }
        internal static void Effects(Db db)=>DrinkBuffs.Register(db);
    }

    public sealed class KegConfig:IBuildingConfig
    {
        internal const string ID="PuddingFermentationKeg";
        public override BuildingDef CreateBuildingDef()
        {
            var b=CellarBuildings.Def(ID,"wine_keg",3,150,50);
            b.RequiredSkillPerkID=Db.Get().SkillPerks.CanElectricGrill.Id;
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            var fab=go.AddOrGet<WineKeg>();
            fab.duplicantOperated=true;
            fab.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            // WineKeg reports only the next fillable batch. The generic manager checks every queued recipe.
            go.AddOrGet<CopyBuildingSettings>();
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            work.overrideAnims=new[]{Assets.GetAnim("anim_interacts_cookstation_kanim")};
            StationMotion.ConfigureWorker(work);
            work.requiredSkillPerk=Db.Get().SkillPerks.CanElectricGrill.Id;
            BuildingTemplates.CreateComplexFabricatorStorage(go,fab);
            fab.outStorage.allowItemRemoval=false;
            fab.outStorage.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<KegFinish>();
            WineKeg.ConfigureOutlet(go);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
    }

    public sealed class CaskConfig:IBuildingConfig
    {
        internal const string ID="PuddingWineCask";
        public override BuildingDef CreateBuildingDef()=>CellarBuildings.Def(ID,"wine_cask",2,100,25);
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)=>Prioritizable.AddRef(go);
        public override void DoPostConfigureComplete(GameObject go)
        {
            WineStore.Install(go,WineSet.CaskKg);
            go.AddOrGet<CaskSealSlider>();
            CaskFeed.Configure(go);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
    }

    public sealed class TavernConfig:IBuildingConfig
    {
        internal const string ID="PuddingTavern";
        public override BuildingDef CreateBuildingDef()=>CellarBuildings.Def(ID,"tavern",5,50,25);
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.RecBuilding);
            Prioritizable.AddRef(go);
            var tracker=go.AddOrGet<RoomTracker>();
            tracker.requiredRoomType=Db.Get().RoomTypes.RecRoom.Id;
            tracker.requirement=RoomTracker.Requirement.Recommended;
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            WineStore.Install(go,5);
            go.AddOrGet<Tavern>();
        }
    }
}
