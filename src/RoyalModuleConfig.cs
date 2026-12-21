using System.Collections.Generic;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.RocketSpecs;

namespace Pudding.Slimes
{
    public sealed class RoyalBatteryConfig : RoyalModuleConfig
    {
        public RoyalBatteryConfig():base(Accumulator,new BatteryModuleConfig()) {}
    }

    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    public sealed class RoyalModuleBattery : ModuleBattery
    {
        [KSerialization.Serialize] private double leakageCarry;
        public override void EnergySim200ms(float dt)
        {
            float rate=joulesLostPerSecond;
            if(dt<=0f || JoulesAvailable<=0f)
            {
                if(JoulesAvailable<=0f) leakageCarry=0;
                base.EnergySim200ms(dt);
                return;
            }
            float debit=LeakStep(ref leakageCarry,rate,dt);
            // Keep native metering, sound and report accounting, including empty clamping.
            try
            {
                joulesLostPerSecond=debit/dt;
                base.EnergySim200ms(dt);
            }
            finally { joulesLostPerSecond=rate; }
            if(JoulesAvailable<=0f) leakageCarry=0;
        }
    }

    public sealed class RoyalSolidConfig : RoyalModuleConfig
    {
        public RoyalSolidConfig():base(Solid,new SolidCargoBayClusterConfig {CAPACITY=Solid.Capacity}) {}
    }
    public sealed class RoyalLiquidConfig : RoyalModuleConfig
    {
        public RoyalLiquidConfig():base(Liquid,new LiquidCargoBayClusterConfig {CAPACITY=Liquid.Capacity}) {}
    }
    public sealed class RoyalGasConfig : RoyalModuleConfig
    {
        public RoyalGasConfig():base(Gas,new GasCargoBayClusterConfig {CAPACITY=Gas.Capacity}) {}
    }
    public sealed class RoyalOrbitalConfig : RoyalModuleConfig
    {
        public RoyalOrbitalConfig():base(Orbital,new OrbitalCargoModuleConfig()) {}
    }
    public sealed class RoyalNoseconeConfig : RoyalModuleConfig
    {
        public RoyalNoseconeConfig():base(Nosecone,new NoseconeBasicConfig()) {}
    }
    public sealed class RoyalDrillConfig : RoyalModuleConfig
    {
        public RoyalDrillConfig():base(Drill,new NoseconeHarvestConfig()) {}
    }
    public sealed class StardustEngineConfig : RoyalModuleConfig
    {
        public StardustEngineConfig():base(Engine,new HydrogenEngineClusterConfig()) {}
    }
    public sealed class RoyalHabitatConfig : RoyalModuleConfig
    {
        internal const string Interior="interiors/pudding_rocket_habitat";
        public RoyalHabitatConfig():base(Habitat,new HabitatModuleMediumConfig()) {}
    }
    public sealed class RoyalOxygenConfig : RoyalModuleConfig
    {
        public RoyalOxygenConfig():base(SolidOxygen,new OxidizerTankLiquidClusterConfig()) {}
    }
    public sealed class RoyalCeramicOxygenConfig : RoyalModuleConfig
    {
        public RoyalCeramicOxygenConfig():base(CeramicOxygen,new OxidizerTankLiquidClusterConfig()) {}
    }

    // Delegate the native attachment, transfer and checklist setup to a per-config
    // instance. Never edit a vanilla prefab, a shared capacity or a tuning table.
    public abstract class RoyalModuleConfig : IBuildingConfig
    {
        readonly Part part;
        readonly IBuildingConfig template;
        internal RoyalModuleConfig(Part part,IBuildingConfig template) {this.part=part;this.template=template;}
        public override string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;

        internal static void Register()
        {
            var order=SelectModuleSideScreen.moduleButtonSortOrder;
            // Resolve existing ceramic tanks without a second button or tech unlock.
            order.RemoveAll(id=>id==CeramicOxygen.Id);
            foreach(var p in Parts)
            {
                string prefix="STRINGS.BUILDINGS.PREFABS."+p.Id.ToUpperInvariant()+".";
                Strings.Add(prefix+"NAME",p.Name);
                Strings.Add(prefix+"DESC",p.Frozen?SlimeText.Pick("低温下，氧凝结成了淡蓝色的晶体。","At low enough temperatures, Oxygen freezes into pale blue crystals."):
                    p==Accumulator?SlimeText.Pick("两组线圈把白昼的阳光留给漫长的夜航。","Twin coils store a little sunshine for the long flight through the night."):
                    p==Habitat?SlimeText.Pick("透过舷窗看星星，也能给每位太空员留出一张床的位置。","Room for every astronaut to have a bed and a view of the stars."):
                    p==Engine?SlimeText.Pick("星尘在涡流中点亮了一片蓝紫色的夜空。","A swirl of Stardust lights the night in shades of blue and violet."):
                    p==Nosecone?SlimeText.Pick("金色锥帽下，一颗蓝色晶石映着星光。","A blue gem catches the starlight beneath a golden cap."):
                    p==Drill?SlimeText.Pick("皇家合金让每一小粒钻石都能发挥更久的作用。","Royal Alloy makes every grain of Diamond last longer."):SlimeText.Pick("淡紫色的皇家合金外壳镶着金边。","Gold trim frames a pale violet shell of Royal Alloy."));
                Strings.Add(prefix+"EFFECT",p.Effect);
                if(p==SolidOxygen){
                    string old="STRINGS.BUILDINGS.PREFABS."+CeramicOxygen.Id.ToUpperInvariant()+".";
                    Strings.Add(old+"NAME",p.Name);
                    Strings.Add(old+"DESC",Strings.Get(prefix+"DESC"));
                    Strings.Add(old+"EFFECT",p.Effect);
                }
                if(order.Contains(p.Id)) continue;
                int anchor=order.IndexOf(p.Original);
                order.Insert(anchor<0 ? order.Count : anchor+1,p.Id);
            }
            Debug.Log("[PuddingSlimes] Registered "+Parts.Length+" royal rocket modules");
        }

        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(part.Id,part.Width,part.Height,part.File+"_kanim",
                1000,(part==Orbital || part==Accumulator)?30f:60f,part.Mass,part.Materials,9999f,BuildLocationRule.Anywhere,
                noise:NOISE_POLLUTION.NOISY.TIER2,decor:BUILDINGS.DECOR.NONE);
            BuildingTemplates.CreateRocketBuildingDef(b);
            b.SceneLayer=Grid.SceneLayer.Building;
            b.OverheatTemperature=2273.15f;
            b.Floodable=false;
            b.AttachmentSlotTag=GameTags.Rocket;
            b.ObjectLayer=ObjectLayer.Building;
            b.attachablePosition=new CellOffset(0,0);
            b.CanMove=true;
            b.Cancellable=false;
            b.ShowInBuildMenu=false;
            if(part==CeramicOxygen)b.DebugOnly=true; // Omit legacy duplicate from generated building pages.
            b.RequiresPowerInput=b.RequiresPowerOutput=false;
            if(part==Orbital || part==Drill || part==Nosecone || part==Habitat) b.ForegroundLayer=Grid.SceneLayer.Front;
            if(part==Accumulator)
            {
                b.ForegroundLayer=Grid.SceneLayer.Front;
                b.DefaultAnimState="grounded";
                b.PowerInputOffset=b.PowerOutputOffset=new CellOffset(-1,0);
                b.RequiresPowerOutput=b.UseWhitePowerOutputConnectorColour=true;
                b.AddSearchTerms(STRINGS.SEARCH_TERMS.BATTERY);
            }
            if(part==Orbital) b.DefaultAnimState="deployed";
            if(part==Engine || part.Frozen)
            {
                if(part==Engine) b.GeneratorWattageRating=b.GeneratorBaseCapacity=Watts;
                b.InputConduitType=ConduitType.Solid;
                b.UtilityInputOffset=new CellOffset(0,part==Engine ? 1 : 0);
            }
            return b;
        }

        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            template.ConfigureBuildingTemplate(go,prefab_tag);
            // The standard door creates the room once and restores its saved
            // world ID on reload. Only this prefab requests our larger room.
            if(part==Habitat)
                go.GetComponent<ClustercraftExteriorDoor>().interiorTemplateName=RoyalHabitatConfig.Interior;
            if(part==Orbital)
            {
                go.GetComponent<Storage>().capacityKg=OrbitalCapacity;
                go.AddOrGetDef<OrbitalDeployCargoModule.Def>().numCapsules=OrbitalCapacity/PodMass;
            }
            if(part==Drill)
            {
                go.GetComponent<Storage>().capacityKg=DiamondTank;
                var fetch=go.GetComponent<ManualDeliveryKG>();
                fetch.MinimumMass=fetch.capacity=fetch.refillMass=DiamondTank;
                go.AddOrGetDef<ResourceHarvestModule.Def>().harvestSpeed=MiningRate;
            }
        }

        public override void DoPostConfigurePreview(BuildingDef def,GameObject go) =>
            template.DoPostConfigurePreview(def,go);

        public override void DoPostConfigureUnderConstruction(GameObject go) =>
            template.DoPostConfigureUnderConstruction(go);

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<AlloyRepair>();
            if(part.Frozen)
            {
                FrozenOxygen.Configure(go);
                return;
            }
            if(part!=Engine)
            {
                if(part==Accumulator)
                {
                    // Install the subclass first. BatteryModuleConfig.AddOrGet<ModuleBattery>
                    // reuses it and configures the virtual circuit and standard wire link.
                    var battery=go.AddOrGet<RoyalModuleBattery>();
                    template.DoPostConfigureComplete(go);
                    battery.capacity=part.Capacity;
                    battery.joulesLostPerSecond=BatteryLoss;
                }
                else template.DoPostConfigureComplete(go);
                // The width-three automatic cap controller expects extra #cap
                // clips. Our three-wide artwork already draws both end caps.
                if(part==Orbital || part==Accumulator)
                {
                    var caps=go.GetComponent<VerticalModuleTiler>();
                    if(caps!=null) UnityEngine.Object.DestroyImmediate(caps);
                }
                return;
            }
            var engine=go.AddOrGet<RocketEngineCluster>();
            engine.maxHeight=MaxHeight;
            engine.maxModules=MaxHeight;
            engine.fuelTag=Dust.ToTag();
            engine.requireOxidizer=true;
            engine.explosionEffectHash=SpawnFXHashes.MeteorImpactDust;
            engine.exhaustEmitRate=0f;
            engine.exhaustTemperature=Heat;
            go.AddOrGet<ModuleGenerator>();
            var store=go.AddOrGet<Storage>();
            store.capacityKg=DustTank;
            store.storageFilters=new List<Tag>();
            store.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            var tank=go.AddOrGet<FuelTank>();
            tank.storage=store;
            tank.consumeFuelOnLand=false;
            tank.FuelType=engine.fuelTag;
            tank.physicalFuelCapacity=tank.targetFillMass=DustTank;
            go.AddOrGet<CopyBuildingSettings>();
            var fetch=go.AddOrGet<ManualDeliveryKG>();
            fetch.SetStorage(store);
            fetch.RequestedItemTag=engine.fuelTag;
            fetch.capacity=fetch.refillMass=DustTank;
            fetch.operationalRequirement=Operational.State.None;
            fetch.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            go.AddOrGet<StardustRail>();
            BuildingTemplates.ExtendBuildingToRocketModuleCluster(go,null,EngineBurden,EnginePower,FuelPerDistance);
        }
    }
}
