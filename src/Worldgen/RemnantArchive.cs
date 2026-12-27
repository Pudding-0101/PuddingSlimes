using System.Collections.Generic;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // A non-buildable research POI. The native state machine owns the button,
    // research chore, cancellation, progress, saved state and unlock notification.
    public sealed class RemnantArchiveConfig : IEntityConfig,IHasDlcRestrictions
    {
        internal const string ID="PuddingRemnantArchive";
        internal static List<string> Blueprints()=>new List<string>{"PuddingDish",BionicChargerConfig.ID};
        public string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public string[] GetForbiddenDlcIds()=>null;
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go)
        {
            // POIUnlocked uses Research.Get, which can be null before either
            // parent has ever been queued. A record alone grants no research.
            var research=Research.Instance;
            if(research==null)return;
            foreach(string id in Blueprints()){
                var tech=Db.Get().TechItems.TryGet(id)?.ParentTech;
                if(tech!=null)research.GetOrAdd(tech);
            }
        }
        public GameObject CreatePrefab()
        {
            string label=Pick("应急技术档案库","Emergency Research Archive");
            string desc=Pick("实验室最后上传的两张蓝图仍保存在这里。指派复制人查阅档案，提前解锁普通培养皿和仿生史莱姆充电站。建造材料和运行条件不变。",
                "Two blueprints survived the accident. Assign a Duplicant to recover the Culture Dish and Bionic Slime Charging Station early. Construction and operating requirements still apply.");
            var go=EntityTemplates.CreatePlacedEntity(ID,label,desc,100f,Assets.GetAnim("pudding_remnant_archive_kanim"),
                "on",Grid.SceneLayer.Building,3,3,TUNING.BUILDINGS.DECOR.BONUS.TIER0,
                NOISE_POLLUTION.NOISY.TIER0,SimHashes.Unobtanium,
                additionalTags:new List<Tag>{GameTags.Gravitas,GameTags.RoomProberBuilding,GameTags.LightSource});
            go.GetComponent<PrimaryElement>().Temperature=294.15f;
            go.AddOrGet<OccupyArea>().objectLayers=new[]{ObjectLayer.Building};
            go.AddOrGet<Demolishable>();
            go.AddOrGet<Prioritizable>();
            var job=go.AddOrGet<POITechItemUnlockWorkable>();
            job.overrideAnims=new[]{Assets.GetAnim("anim_interacts_research_unlock_kanim")};
            job.workTime=5f;
            var def=go.AddOrGetDef<POITechItemUnlocks.Def>();
            def.POITechUnlockIDs=Blueprints();
            def.PopUpName=label;
            // EventInfoScreen requests the event clip on this separate illustration.
            def.animName="pudding_archive_reveal_kanim";
            var light=go.AddOrGet<Light2D>();
            light.Color=LIGHT2D.POI_TECH_UNLOCK_COLOR;
            light.Range=5f;
            light.Angle=2.6f;
            light.Direction=LIGHT2D.POI_TECH_DIRECTION;
            light.Offset=LIGHT2D.POI_TECH_UNLOCK_OFFSET;
            light.overlayColour=LIGHT2D.POI_TECH_UNLOCK_OVERLAYCOLOR;
            light.shape=LightShape.Cone;
            light.drawOverlay=true;
            light.Lux=1800;
            return go;
        }
    }
}
