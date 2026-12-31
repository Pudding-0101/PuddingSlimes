using System;
using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class SuperGrid
    {
        internal const string WireId="PuddingSuperWire",BridgeId="PuddingSuperBridge",TransformerId="PuddingSuperTransformer";
        internal const string Jacket="Rubber&Plastic";
        internal static string[] Materials()=>new[]{NitrideMaterial.Conductor,Jacket};
        internal static float[] Costs(string id)
        {
            switch(id){
                case WireId:return new[]{10f,1f};
                case BridgeId:return new[]{20f,2f};
                case TransformerId:return new[]{200f,20f};
                default:throw new ArgumentException(nameof(id));
            }
        }
        static void Menu(string id,string title,string desc,string effect,string group,string after)
        {
            string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",title);
            Strings.Add(key+"DESC",desc);
            Strings.Add(key+"EFFECT",effect);
            ModUtil.AddBuildingToPlanScreen("Power",id,group,after);
            BUILDINGS.PLANSUBCATEGORYSORTING[id]=group;
        }
        static void Prefix()
        {
            Strings.Add(SuperPowerLimit.Key+"TITLE",Pick("输出功率上限","Output Power Limit"));
            Strings.Add(SuperPowerLimit.Key+"TIP",Pick("按下游线路的承载能力设置输出功率。","Set the limit to suit the downstream circuit."));
            Menu(WireId,Pick("超导电线","Superconducting Wire"),
                Pick("氮化钛线芯让大功率线路也能穿过墙壁。","A Titanium Nitride core carries heavy loads through walls."),
                Pick("可穿过墙壁和地板，最大负载 100 kW，无装饰度惩罚。混接时整条电路受最弱的电线或电线桥限制。",
                    "Carries up to 100 kW through walls and floors without a Decor penalty. The weakest wire or bridge limits the circuit."),
                "wires","WireRefined");
            Menu(BridgeId,Pick("超导电线桥","Superconducting Wire Bridge"),
                Pick("让两条线路交叉，各走各的。","Lets two circuits cross while keeping them separate."),
                Pick("最大负载 100 kW。连接两端的电线，不接通中间跨过的线路。",
                    "Carries up to 100 kW between the ends without connecting the wire underneath."),
                "wires","WireRefinedBridge");
            Menu(TransformerId,Pick("超导变压器","Superconducting Transformer"),
                Pick("用一个滑块给下游电路分配功率。","One slider sets the power budget for the downstream circuit."),
                Pick("输出上限可在 0.1 至 100 kW 之间调节，默认 2 kW。实际供电取决于输入和负载。仅向下游送电时产热。多个电源并联时输出会叠加。",
                    "Limit output to 0.1–100 kW. Defaults to 2 kW. Supply and demand determine the actual output. Generates heat only while delivering power downstream. Parallel sources add together."),
                "powercontrol","PowerTransformer");
        }
    }

    public sealed class SuperWireConfig:BaseWireConfig
    {
        public const string ID=SuperGrid.WireId;
        public override BuildingDef CreateBuildingDef()
        {
            var d=CreateBuildingDef(ID,"pudding_super_wire_kanim",3f,SuperGrid.Costs(ID),.05f,
                BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            d.MaterialCategory=SuperGrid.Materials();
            return d;
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            DoPostConfigureComplete(GridRating.Rating,go);
        }
    }

    public sealed class SuperBridgeConfig:WireBridgeConfig
    {
        public new const string ID=SuperGrid.BridgeId;
        protected override string GetID()=>ID;
        public override BuildingDef CreateBuildingDef()
        {
            var d=base.CreateBuildingDef();
            d.AnimFiles=new[]{Assets.GetAnim("pudding_super_bridge_kanim")};
            d.BaseDecor=d.BaseDecorRadius=0f;
            d.Mass=SuperGrid.Costs(ID);
            d.MaterialCategory=SuperGrid.Materials();
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.WireIDs,ID);
            return d;
        }
        protected override WireUtilityNetworkLink AddNetworkLink(GameObject go)
        {
            var link=base.AddNetworkLink(go);
            link.maxWattageRating=GridRating.Rating;
            return link;
        }
    }

    public sealed class SuperTransformerConfig:PowerTransformerConfig
    {
        public new const string ID=SuperGrid.TransformerId;
        public override BuildingDef CreateBuildingDef()
        {
            var d=BuildingTemplates.CreateBuildingDef(ID,3,2,"pudding_super_transformer_kanim",30,30f,SuperGrid.Costs(ID),
                SuperGrid.Materials(),800f,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NOISY.TIER5);
            d.RequiresPowerInput=d.RequiresPowerOutput=true;
            d.PowerInputOffset=new CellOffset(-1,1);
            d.PowerOutputOffset=d.ElectricalArrowOffset=new CellOffset(1,0);
            d.ViewMode=OverlayModes.Power.ID;
            d.AudioCategory="Metal";
            d.SelfHeatKilowattsWhenActive=1f;
            d.GeneratorWattageRating=d.GeneratorBaseCapacity=GridRating.Watts;
            d.PermittedRotations=PermittedRotations.FlipH;
            return d;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            // CircuitManager identifies the stock PowerTransformer by exact type.
            base.ConfigureBuildingTemplate(go,prefab_tag);
            go.GetComponent<Battery>().chargeWattage=SuperPowerLimit.DefaultWatts;
            go.AddOrGet<SuperPowerLimit>();
            go.AddOrGet<CopyBuildingSettings>();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SuperPowerLimit:KMonoBehaviour,ISaveLoadable,ISingleSliderControl
    {
        internal const string Key="STRINGS.UI.UISIDESCREENS.PUDDING_SUPER_POWER.";
        internal const int DefaultWatts=2000;
        [Serialize] int watts=DefaultWatts;
        // Transient output offer, separate from the rechargeable input battery.
        [NonSerialized] internal float offeredJoules;
        internal int Watts=>watts;
        internal static int Normalize(float kW)
        {
            if(float.IsNaN(kW)||float.IsInfinity(kW))return DefaultWatts;
            return (int)Math.Round(Math.Max(.1,Math.Min(100.0,kW))*10,MidpointRounding.AwayFromZero)*100;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            SetSliderValue(watts/1000f,0);
            Subscribe((int)GameHashes.CopySettings,CopyFrom);
        }
        void CopyFrom(object data)
        {
            if(data is GameObject other && other.TryGetComponent<SuperPowerLimit>(out var source))
                SetSliderValue(source.GetSliderValue(0),0);
        }
        public string SliderTitleKey=>Key+"TITLE";
        public string SliderUnits=>"kW";
        public int SliderDecimalPlaces(int index)=>1;
        public float GetSliderMin(int index)=>.1f;
        public float GetSliderMax(int index)=>GridRating.Watts/1000f;
        public float GetSliderValue(int index)=>watts/1000f;
        public string GetSliderTooltipKey(int index)=>Key+"TIP";
        public string GetSliderTooltip(int index)=>Fmt("每秒最多输出 {0} W。并联电源需要分别限功率。",
            "Outputs up to {0} W. Limit parallel sources individually.",watts);
        public void SetSliderValue(float value,int index)
        {
            watts=Normalize(value);
            GetComponent<Battery>().chargeWattage=watts;
        }
    }

    // The shared BuildingDef is the design ceiling. Per-unit wattage is also used
    // by the network's downstream load estimate and by EnergySim200ms.
    [HarmonyPatch(typeof(Generator),"get_WattageRating")]
    internal static class SuperTransformerRating
    {
        static void Postfix(Generator __instance,ref float __result)
        {
            if(__instance is PowerTransformer && __instance.TryGetComponent<SuperPowerLimit>(out var limit))
                __result=Math.Min(__result,limit.Watts);
        }
    }

    // Vanilla Battery.SetConnectionStatus also activates any charged battery.
    // Keep its connection bookkeeping but let the output meter drive activity.
    [HarmonyPatch(typeof(Battery),nameof(Battery.SetConnectionStatus))]
    internal static class SuperTransformerConnection
    {
        static bool Prefix(Battery __instance,CircuitManager.ConnectionStatus __0,
            ref CircuitManager.ConnectionStatus ___connectionStatus)
        {
            if(__instance.powerTransformer==null || !__instance.TryGetComponent<SuperPowerLimit>(out _))return true;
            ___connectionStatus=__0;
            return false;
        }
    }

    // A direct cap on the per-tick energy offer also covers runtimes that inline
    // the rating getter. Only the battery debits energy, when the grid draws it.
    [HarmonyPatch(typeof(PowerTransformer),nameof(PowerTransformer.EnergySim200ms))]
    internal static class SuperTransformerOutput
    {
        internal static float Cap(float available,int watts,float dt)=>Math.Min(available,watts*dt);
        internal static bool Delivered(float offered,float left)=>offered>0f && left<offered;

        // Read the previous offer before the native method overwrites it.
        // Both consumer draws and charging downstream storage debit this balance.
        static void Prefix(PowerTransformer __instance)
        {
            if(!__instance.TryGetComponent<SuperPowerLimit>(out var limit))return;
            var power=__instance.GetComponent<Operational>();
            power.SetActive(power.IsOperational && Delivered(limit.offeredJoules,__instance.JoulesAvailable));
        }
        static void Postfix(PowerTransformer __instance,float __0)
        {
            if(__instance.TryGetComponent<SuperPowerLimit>(out var limit)){
                limit.offeredJoules=Cap(__instance.JoulesAvailable,limit.Watts,__0);
                __instance.AssignJoulesAvailable(limit.offeredJoules);
            }
        }
    }
}
