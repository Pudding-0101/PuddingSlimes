using HarmonyLib;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public class StarGateConfig:IBuildingConfig
    {
        public const string ID="PuddingStarGate";
        protected virtual bool Freight=>false;
        public override string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public override BuildingDef CreateBuildingDef(){
            var b=BuildingTemplates.CreateBuildingDef(Freight?StarFreightConfig.ID:ID,5,Freight?3:4,
                Freight?"pudding_star_freight_kanim":"pudding_star_gate_kanim",100,90f,
                new[]{800f,200f},new[]{"RefinedMetal",RocketSpecs.Alloy},1600f,BuildLocationRule.OnFloor,
                BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.RequiresPowerInput=true;
            b.PowerInputOffset=new CellOffset(0,0);
            b.EnergyConsumptionWhenActive=StarLink.Watts(Freight,1);
            b.SelfHeatKilowattsWhenActive=Freight?4f:8f;
            b.DefaultAnimState="idle";
            b.AudioCategory="Metal";
            b.PermittedRotations=PermittedRotations.FlipH;
            b.InputConduitType=b.OutputConduitType=ConduitType.None;
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){}
        void Ports(GameObject go){
            go.AddOrGet<BuildingCellVisualizer>();
            if(Freight)StarFreight.Install(go);
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>Ports(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>Ports(go);
        public override void DoPostConfigureComplete(GameObject go){
            Ports(go);
            if(Freight)go.AddOrGet<StarFreight>();
            else{
                go.AddTag(GameTags.NotRoomAssignable);
                var owner=go.AddOrGet<Ownable>();
                owner.slotID=Db.Get().AssignableSlots.WarpPortal.Id;
                owner.tintWhenUnassigned=false;
                Prioritizable.AddRef(go);
                // The native creature tree reads its categories from Storage. This
                // zero-capacity adapter never accepts cargo or creates delivery chores.
                var list=go.AddOrGet<Storage>();
                list.capacityKg=0;
                list.showInUI=false;
                list.showDescriptor=false;
                list.allowSettingOnlyFetchMarkedItems=false;
                list.storageFilters=new System.Collections.Generic.List<Tag>{GameTags.BagableCreature,GameTags.SwimmingCreature};
                go.AddOrGet<CopyBuildingSettings>().copyGroupTag=TagManager.Create(ID);
                var filter=go.AddOrGet<TreeFilterable>();
                filter.showUserMenu=false;
                filter.tintOnNoFiltersSet=false;
                filter.autoSelectStoredOnLoad=false;
                filter.dropIncorrectOnFilterChange=false;
                filter.preventAutoAddOnDiscovery=true;
                filter.filterByStorageCategoriesOnSpawn=false;
                filter.allResourceFilterLabelString=Pick("允许输送 · 全部小动物","Allow all critters");
                go.AddOrGet<StarPassenger>();
            }
            go.AddOrGet<StarLink>();
        }
    }
    public sealed class StarFreightConfig:StarGateConfig
    {
        public new const string ID="PuddingStarFreight";
        protected override bool Freight=>true;
    }
    static class StarGatePlan
    {
        internal static void RegisterBuildings(){
            if(!DlcManager.FeatureClusterSpaceEnabled())return;
            Strings.Add(StarLink.Key+"PANEL",Pick("星际配对","Interstellar Link"));
            Strings.Add(StarLink.Key+"TITLE",Pick("频道","Channel"));
            Strings.Add(StarLink.Key+"TIP",Pick("0 关闭。两个星球各放一台同类设备，设置相同频道。","Zero disables the link. Match two devices of the same type on different asteroids."));
            Add(StarGateConfig.ID,Pick("星际传送门","Interstellar Portal"),
                Pick("光在门框边缘绕了个弯。","Light takes a detour around the rim."),
                Pick("两颗星球各建一座同频道传送门。两端各充能 5 秒，每端功率为 4 千瓦加星图距离每格 1 千瓦。分配复制人，或在「动物」页勾选允许的种类后开启「是否启用动物输送」。每次成功传送后两端共用 60 秒冷却。禁止货物通行。",
                "Pair portals on two asteroids using the same channel. Each end charges for 5 s at 4 kW plus 1 kW per starmap hex. Assign a Duplicant or select allowed types in Critters and turn on Enable Animal Transport. Both ends share a 60 s cooldown after each transfer. No freight."));
            Add(StarFreightConfig.ID,Pick("星际物流通道","Interstellar Freight Link"),
                Pick("货物在另一颗星球上接着走。","The next section of pipe is on another asteroid."),
                Pick("在不同星球配对同频道物流通道。发送端消耗 2 千瓦加星图距离每格 0.5 千瓦，三路共用，需两端通电。上层气体、中层液体、下层固体轨道，三路独立双向传输。堵塞时物资留在入口。不能运送活体。",
                "Match freight channels on different asteroids. Each sending end draws 2 kW plus 0.5 kW per starmap hex, shared by all three lines. Both ends need power. Gas above, liquid in the middle, rail below. Each route works independently in both directions. Blocked packets stay at the inlet. No live passengers."));
        }
        internal static string Category(string id)=>id==StarFreightConfig.ID?"Conveyance":"Equipment";
        internal static string Section(string id)=>id==StarFreightConfig.ID?"conveyancestructures":"research";
        static void Add(string id,string name,string desc,string effect){
            string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",name);Strings.Add(key+"DESC",desc);Strings.Add(key+"EFFECT",effect);
            string section=Section(id);
            ModUtil.AddBuildingToPlanScreen(Category(id),id,section,
                id==StarFreightConfig.ID?"SolidConduitOutbox":RoyalLabConfig.ID);
            BUILDINGS.PLANSUBCATEGORYSORTING[id]=section;
        }
    }
}
