using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;
using TUNING;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes.Chemistry
{
    public sealed class AdvancedToolsConfig:IEntityConfig
    {
        public const string ID="PuddingAdvancedFarmTools";
        internal static string Title=>Pick("高级微肥","Advanced Micronutrient Fertilizer");
        internal static string Description=>Pick("提供普通微肥两倍的生长加成，持续时间相同。","Twice the normal micronutrient growth bonus for the same duration.");
        public GameObject CreatePrefab(){
            var go=EntityTemplates.CreateLooseEntity(ID,Title,Description,10f,true,Assets.GetAnim("pudding_item_advanced_farm_tools_kanim"),
                "object",Grid.SceneLayer.Front,EntityTemplates.CollisionShape.RECTANGLE,.8f,.6f,true,0,SimHashes.Creature,
                new List<Tag>{GameTags.MiscPickupable});
            go.AddOrGet<EntitySplitter>();
            return go;
        }
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
    }

    // Both TinkerStation and bionic operators drive the same Operational flag.
    // The worker keeps its own interaction bank. Only the machine changes here.
    public sealed class AdvancedFarmMotion:KMonoBehaviour
    {
        Operational power;
        KBatchedAnimController view;
        enum Pose { Unknown, Off, Idle, Working }
        Pose pose;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            power=GetComponent<Operational>();
            view=GetComponent<KBatchedAnimController>();
            Subscribe((int)GameHashes.ActiveChanged,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            Refresh(null);
        }

        void Refresh(object data)
        {
            var next=!power.IsOperational?Pose.Off:power.IsActive?Pose.Working:Pose.Idle;
            if(next==pose)return;
            var old=pose;
            pose=next;
            if(next==Pose.Off)view.Play("off",KAnim.PlayMode.Loop);
            else if(next==Pose.Working){
                view.Play("working_pre",KAnim.PlayMode.Once);
                view.Queue("working_loop",KAnim.PlayMode.Loop);
            }else if(old==Pose.Working){
                view.Play("working_pst",KAnim.PlayMode.Once);
                view.Queue("idle",KAnim.PlayMode.Loop);
            }else view.Play("idle",KAnim.PlayMode.Loop);
        }
    }

    public sealed class AdvancedFarmConfig:IBuildingConfig
    {
        public const string ID="PuddingAdvancedFarmStation";
        internal const string Boost="PuddingAdvancedFarmTinker";
        internal static readonly CellOffset Water=new CellOffset(1,0);
        static StatusItem stock;
        internal static StatusItem Stock(){
            if(stock!=null)return stock;
            stock=new StatusItem("PuddingAdvancedFarmStock","{Stock}",FarmRules.StockInfo,"",
                StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
            stock.resolveStringCallback=(_,data)=>{
                var bin=(Storage)data;
                return Fmt("肥料 {0:0.#} / {3} kg\n尿素 {1:0.#} / {4} kg\n氨水 {2:0.#} / {5} kg",
                    "Fertilizer {0:0.#} / {3} kg\nUrea {1:0.#} / {4} kg\nAqueous ammonia {2:0.#} / {5} kg",
                    bin.GetMassAvailable(FarmStationConfig.MATERIAL_FOR_TINKER),bin.GetMassAvailable(AmmoniaMatter.Granules),bin.GetMassAvailable(AmmoniaMatter.Aqueous),
                    FarmRules.FertilizerCapacity,FarmRules.UreaCapacity,FarmRules.SolutionCapacity);
            };
            return stock;
        }
        internal static void Register(Db db){
            var original=db.effects.Get("FarmTinker");
            if(db.effects.TryGet(Boost)!=null)return;
            var effect=new Effect(Boost,AdvancedToolsConfig.Title,AdvancedToolsConfig.Description,original.duration,true,true,false);
            foreach(var m in original.SelfModifiers)
                effect.Add(new AttributeModifier(m.AttributeId,FarmRules.Bonus(m.Value,m.AttributeId),
                    AdvancedToolsConfig.Title,m.IsMultiplier,m.UIOnly,m.IsReadonly));
            db.effects.Add(effect);
        }
        public override BuildingDef CreateBuildingDef(){
            var b=BuildingTemplates.CreateBuildingDef(ID,2,3,"pudding_advanced_farm_station_kanim",30,30f,new[]{200f},new[]{"RefinedMetal"},
                1600f,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NOISY.TIER1);
            b.RequiresPowerInput=true;b.EnergyConsumptionWhenActive=60;b.PowerInputOffset=new CellOffset(0,0);
            b.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(0,1));
            b.RequiredSkillPerkID=Db.Get().SkillPerks.CanFarmStation.Id;
            b.ViewMode=OverlayModes.Rooms.ID;
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){
            new FarmStationConfig().ConfigureBuildingTemplate(go,tag);
            FarmSupply.Port(go,ConduitType.Liquid,Water);
            ChemLayouts.Preview(go);
        }
        public override void DoPostConfigureComplete(GameObject go){
            new FarmStationConfig().DoPostConfigureComplete(go);
            var station=go.GetComponent<TinkerStation>();
            station.outputPrefab=AdvancedToolsConfig.ID;
            var bin=go.GetComponent<Storage>();
            bin.capacityKg=FarmRules.FertilizerCapacity+FarmRules.UreaCapacity+FarmRules.SolutionCapacity;
            bin.allowItemRemoval=false;
            // Get the original station's fertilizer request before adding the urea slot.
            var fertilizer=go.GetComponent<ManualDeliveryKG>();
            var feed=go.AddComponent<ManualDeliveryKG>();
            feed.SetStorage(bin);feed.RequestedItemTag=AmmoniaMatter.Granules.CreateTag();
            FarmRules.ConfigureStock(fertilizer,feed);
            feed.choreTypeIDHash=Db.Get().ChoreTypes.FarmFetch.IdHash;
            go.AddOrGet<FarmFeed>();
            go.AddOrGet<AdvancedFarmMotion>();
        }
        internal static bool Ready(Storage bin)=>bin!=null &&
            FarmRules.Ready(bin.FindFirstWithMass(FarmStationConfig.MATERIAL_FOR_TINKER,5)!=null,
                bin.GetMassAvailable(AmmoniaMatter.Granules),bin.GetMassAvailable(AmmoniaMatter.Aqueous));
    }

    [HarmonyPatch(typeof(TinkerStation),"HasMaterial")]
    internal static class FarmInputs
    {
        static void Postfix(TinkerStation __instance,ref bool __result){
            if(__result && __instance.outputPrefab==AdvancedToolsConfig.ID)
                __result=AdvancedFarmConfig.Ready(__instance.GetComponent<Storage>());
        }
    }

    [HarmonyPatch(typeof(TinkerStation),"OnCompleteWork")]
    internal static class MakeAdvancedTools
    {
        static bool Prefix(TinkerStation __instance,ref Chore ___chore){
            if(__instance.outputPrefab!=AdvancedToolsConfig.ID)return true;
            var bin=__instance.GetComponent<Storage>();
            if(___chore==null || !__instance.GetComponent<Operational>().IsOperational || !AdvancedFarmConfig.Ready(bin)){
                ___chore=null;return false;
            }
            // The native task consumes its own 5 kg of Fertilizer and creates one tool.
            bin.ConsumeIgnoringDisease(AmmoniaMatter.Granules.CreateTag(),3);
            bin.ConsumeIgnoringDisease(AmmoniaMatter.Aqueous.CreateTag(),2);
            return true;
        }
    }

    [HarmonyPatch(typeof(Tinkerable),"UpdateChore")]
    internal static class ChooseFarmTool
    {
        static void Prefix(Tinkerable __instance,ref Chore ___chore,ref bool ___hasReservedMaterial){
            var crop=__instance;
            if(crop.addedEffect!="FarmTinker" && crop.addedEffect!=AdvancedFarmConfig.Boost)return;
            // Only redirect unclaimed deliveries when the greenhouse changes.
            if(___chore!=null && (!(___chore is FetchChore fetch) || fetch.driver!=null || fetch.fetcher!=null))return;
            var effects=crop.GetComponent<Effects>();
            var bin=crop.GetComponent<Storage>();
            bool advanced=effects.HasEffect(AdvancedFarmConfig.Boost);
            if(!advanced && !effects.HasEffect("FarmTinker")){
                advanced=bin.GetAmountAvailable(AdvancedToolsConfig.ID)>=1;
                if(!advanced && bin.GetAmountAvailable(FarmStationConfig.TINKER_TOOLS)<1){
                    var room=crop.GetComponent<RoomTracker>()?.room;
                    bool basic=false,found=false,ready=false;
                    if(room!=null)foreach(var building in room.buildings){
                        if(!building || !building.TryGetComponent<TinkerStation>(out var station))continue;
                        if(station.outputPrefab==FarmStationConfig.TINKER_TOOLS)basic=true;
                        if(station.outputPrefab==AdvancedToolsConfig.ID){
                            found=true;
                            if(station.GetComponent<Operational>().IsOperational && AdvancedFarmConfig.Ready(station.GetComponent<Storage>()))ready=true;
                        }
                    }
                    advanced=FarmRules.PreferAdvanced(basic,found,ready);
                }
            }
            if(advanced==(crop.addedEffect==AdvancedFarmConfig.Boost))return;
            if(___hasReservedMaterial){
                MaterialNeeds.UpdateNeed(crop.tinkerMaterialTag,-crop.tinkerMaterialAmount,crop.gameObject.GetMyWorldId());
                ___hasReservedMaterial=false;
            }
            var previous=___chore;
            ___chore=null;
            previous?.Cancel("Farm station changed");
            crop.tinkerMaterialTag=advanced?(Tag)AdvancedToolsConfig.ID:FarmStationConfig.TINKER_TOOLS;
            crop.tinkerMass=advanced?10:5;
            crop.addedEffect=advanced?AdvancedFarmConfig.Boost:"FarmTinker";
        }
    }
}
