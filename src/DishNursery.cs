using System.Collections.Generic;
using Klei.AI;
using UnityEngine;
using TUNING;

namespace Pudding.Slimes
{
    public sealed class DishNurseryConfig : IBuildingConfig
    {
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef("PuddingNursery",3,3,"pudding_nursery_kanim",30,60f,
                new[]{500f,200f},new[]{"PuddingAlloyMaterial","Glass"},1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            b.RequiresPowerInput=true;
            b.EnergyConsumptionWhenActive=480;
            b.OverheatTemperature=348.15f; // Royal alloy adds 1000 K once.
            b.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(0,0));
            b.AudioCategory="Glass";
            return b;
        }

        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            var eggs=go.AddOrGet<Storage>();
            eggs.storageFilters=new List<Tag>{GameTags.Egg};
            eggs.fetchCategory=Storage.FetchCategory.GeneralStorage;
            eggs.showInUI=true;
            eggs.allowItemRemoval=true;
            // FilteredStorage uses IUserControlledCapacity in units. No egg mass limit.
            eggs.capacityKg=100000f;
            eggs.storageFullMargin=0;
            eggs.showCapacityStatusItem=false;
            var gel=go.AddComponent<Storage>();
            gel.capacityKg=100;
            gel.showInUI=true;
            gel.allowItemRemoval=false;
            gel.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
            var load=go.AddOrGet<ManualDeliveryKG>();
            load.SetStorage(gel);
            load.RequestedItemTag="PuddingRoyalGel";
            load.capacity=100;
            load.refillMass=100;
            load.MinimumMass=.001f;
            load.choreTypeIDHash=Db.Get().ChoreTypes.ResearchFetch.IdHash;
            go.AddOrGet<DishNursery>();
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<AlloyRepair>();
            go.AddOrGet<StationMotion>();
        }
    }

    public sealed class DishNursery : KMonoBehaviour,IUserControlledCapacity
    {
        private FilteredStorage filter;
        private Storage eggs,gel;
        private Operational power;
        private readonly List<AmountInstance> held=new List<AmountInstance>();
        private AttributeModifier preserve;
        private static StatusItem status;

        public float MinCapacity=>0;
        public float MaxCapacity=>100;
        public float UserMaxCapacity {get=>100; set{}}
        public float AmountStored=>eggs.UnitsStored();
        public bool WholeValues=>true;
        public LocString CapacityUnits=>SlimeText.Pick("枚","items");
        public bool ControlEnabled()=>false;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            eggs=GetComponent<Storage>();
            filter=new FilteredStorage(this,null,this,false,Db.Get().ChoreTypes.StorageFetch);
            filter.SetHasMeter(false);

        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            gel=GetComponent<ManualDeliveryKG>().DebugStorage;
            power=GetComponent<Operational>();
            // Vanilla IncubationMonitor suppresses incubation in storage and drains 1/60 vitality per second.
            preserve=new AttributeModifier(Db.Get().Amounts.Viability.deltaAttribute.Id,1f/60f,SlimeText.Pick("晶体保育","Crystal Preservation"));
            Subscribe((int)GameHashes.OnStorageChange,Refresh);
            Subscribe((int)GameHashes.OperationalChanged,Refresh);
            filter.SetRequiredTag(GameTags.Egg);
            filter.FilterChanged();
            if(status==null)
            {
                status=new StatusItem("PuddingNurseryCount",SlimeText.Pick("晶体保育","Crystal Preservation"),SlimeText.Pick("停机时按普通储存规则损失活性。","Eggs and Crystals lose viability at the normal storage rate while the nursery is offline."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                status.resolveStringCallback=(_,data)=>{
                    var cabinet=(DishNursery)data;
                    string state=cabinet.gel.MassStored()<100?SlimeText.Pick("等待注入皇家凝胶","Awaiting Royal Gel"):cabinet.power.IsOperational?SlimeText.Pick("保育中","Preserving"):SlimeText.Pick("已暂停","Paused");
                    return state+"　"+cabinet.AmountStored.ToString("0")+SlimeText.Pick(" / 100 枚"," / 100");
                };
            }
            GetComponent<KSelectable>().AddStatusItem(status,this);
            Refresh(null);
        }

        private void Release()
        {
            foreach(var v in held) v.deltaAttribute.Remove(preserve);
            held.Clear();
        }

        private void Refresh(object data)
        {
            Release();
            bool active=power.IsOperational && gel.MassStored()>=100;
            power.SetActive(active);
            if(!active) return;
            foreach(var egg in eggs.items)
            {
                if(!egg) continue;
                var v=Db.Get().Amounts.Viability.Lookup(egg);
                if(v==null) continue;
                v.deltaAttribute.Add(preserve);
                held.Add(v);
            }
        }

        protected override void OnCleanUp()
        {
            Release();
            filter?.CleanUp();
            base.OnCleanUp();
        }
    }
}

