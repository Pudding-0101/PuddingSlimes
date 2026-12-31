using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class VentMatter
    {
        internal const string Gas="PuddingNitrogen", Vapor="PuddingTitaniumGas";
        static readonly string[] Ids={"PuddingSolidNitrogen","PuddingLiquidNitrogen",Gas,
            BionicParts.Titanium,"PuddingMoltenTitanium",Vapor};
        static readonly SimHashes[] Sources={SimHashes.SolidOxygen,SimHashes.LiquidOxygen,SimHashes.Oxygen,
            SimHashes.Iron,SimHashes.MoltenIron,SimHashes.IronGas};
        internal static readonly SimHashes Nitrogen=(SimHashes)Hash.SDBMLower(Gas);
        internal static readonly SimHashes Steam=(SimHashes)Hash.SDBMLower(Vapor);
        internal static readonly SimHashes Metal=(SimHashes)Hash.SDBMLower(BionicParts.Titanium);
        static string Key(string id)=>"STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            AmmoniaMatter.Register(table,tags);
            string[] names={"固态氮","液氮","氮气","钛","熔融钛","钛蒸气"};
            string[] en={"Solid Nitrogen","Liquid Nitrogen","Nitrogen","Titanium","Molten Titanium","Titanium Vapor"};
            string[] desc={"在极低温下凝固的氮。升温后会融化为液氮。","深冷的液态氮。吸热后很容易汽化。","不可呼吸的气体。富钛小星球的岩层中封存着大量氮气。",
                "轻巧坚韧的金属，可用来组构仿生史莱姆。","银亮的液态钛。冷却后可回收钛。","钛氮喷孔偶尔会喷出这种极热的金属蒸气。降温后凝结成熔融钛。"};
            string[] english={"Frozen nitrogen melts into liquid nitrogen.","A cryogenic liquid that readily boils when warmed.",
                "An unbreathable gas trapped in the rocks of the titanium-rich asteroid.","A light, strong metal used to build Bionic Slimes.",
                "Liquid titanium solidifies as it cools.","Extremely hot metal vapor from a Titanium-Nitrogen Vent. It condenses into molten titanium."};
            for(int i=0;i<Ids.Length;i++){
                string id=Ids[i],name=Pick(names[i],en[i]);
                Strings.Add(Key(id)+"NAME",name);
                Strings.Add(Key(id)+"DESC",Pick(desc[i],english[i]));
                var hash=(SimHashes)Hash.SDBMLower(id);
                tags[hash]=TagManager.Create(id,name);
                if(table.GetSubstance(hash)!=null) continue;
                var src=table.GetSubstance(Sources[i]);
                var tint=i<3?NitrogenSurface.Tint(i):new Color32(191,180,219,255);
                var phase=i%3==0?Element.State.Solid:i%3==1?Element.State.Liquid:Element.State.Gas;
                var matter=ModUtil.CreateSubstance(id,phase,src.anim,src.material,tint,tint,tint);
                if(i==1) NitrogenSurface.SetLiquid(matter);
                table.GetList().Add(matter);
            }
        }
        internal static void BindArt()
        {
            AmmoniaMatter.BindArt();
            var s=ElementLoader.FindElementByHash(Nitrogen)?.substance;
            var a=Assets.GetAnim("pudding_nitrogen_kanim");
            if(s!=null && s.elementID==Nitrogen && a!=null){s.anim=a;s.Anims=new[]{a};}
        }
        internal static void Entries(List<ElementEntry> entries)
        {
            AmmoniaMatter.Entries(entries);
            var clone=AccessTools.Method(typeof(object),"MemberwiseClone");
            for(int i=0;i<Ids.Length;i++){
                if(entries.Exists(e=>e.elementId==Ids[i])) continue;
                string basis=Sources[i].ToString();
                var src=entries.Find(e=>e.elementId==basis);
                if(src==null) throw new System.InvalidOperationException("Missing base substance "+basis);
                var e=(ElementEntry)clone.Invoke(src,null);
                e.elementId=Ids[i]; e.localizationID=Key(Ids[i])+"NAME"; e.description=Key(Ids[i])+"DESC";e.dlcId="";
                int phase=i%3;
                // Nitrogen freezes 5 K below and boils 10 K above the corresponding hydrogen thresholds.
                float melt=i<3?9f:1941.15f,boil=i<3?31f:3560.15f;
                if(phase>0){e.lowTemp=phase==1?melt:boil;e.lowTempTransitionTarget=Ids[i-1];}
                if(phase<2){e.highTemp=phase==0?melt:boil;e.highTempTransitionTarget=Ids[i+1];}
                e.defaultTemperature=new[]{5f,18f,295.15f,295.15f,2400f,TitaniumVent.HotMetal}[i];
                e.molarMass=i<3?28.014f:47.867f;
                e.specificHeatCapacity=i<3?1.04f:.52f;
                e.thermalConductivity=new[]{.2f,.14f,.253f,160f,22f,1f}[i];
                if(i<3) e.tags=new string[0];
                if(i==2) e.materialCategory="Unbreathable";
                if(i==3) e.tags=new[]{"BuildableAny","Metal"};
                if(i==4) e.maxMass=4100;
                entries.Add(e);
            }
        }
    }

    [HarmonyPatch(typeof(GeyserGenericConfig),"GenerateConfigs")]
    internal static class TitaniumVent
    {
        internal const string Id="pudding_titanium_nitrogen";
        internal const float HotGas=2700f,HotMetal=4300f;
        const float MinKgPerCycle=300f,MaxKgPerCycle=600f;
        internal static int Chance(int layers)=>30+12*System.Math.Max(0,System.Math.Min(5,layers));
        internal static bool PickMetal(int roll)=>Wins(roll,0);
        internal static bool Wins(int roll,int layers)=>roll>=0 && roll<Chance(layers);
        internal static float Kelvin(bool metal,int layers)=>(metal?HotMetal:HotGas)+100f*System.Math.Max(0,System.Math.Min(5,layers));
        static void Postfix(ref List<GeyserGenericConfig.GeyserPrefabParams> __result)
        {
            if(__result.Exists(p=>p.geyserType.id==Id)) return;
            string k="STRINGS.CREATURES.SPECIES.GEYSER."+Id.ToUpperInvariant()+".";
            Strings.Add(k+"NAME",Pick("钛氮喷孔","Titanium-Nitrogen Vent"));
            Strings.Add(k+"DESC",SlimeText.Fmt("活跃期每周期的基础产量为 {0}～{1} kg。每次喷发有 70% 的概率喷出 2,700 K（2,426.85 °C）的氮气，30% 的概率喷出 4,300 K（4,026.85 °C）的钛蒸气。每轮只抽取一次。每层地质调谐使用 80 kg 深渊晶石，钛蒸气概率增加 12 个百分点，产量增加 20%，温度升高 100 °C，最多 5 层。",
                                     "Base output during the active period is {0}–{1} kg per cycle. Each eruption emits either nitrogen at 2,700 K (2,426.85 °C) (70%) or titanium vapor at 4,300 K (4,026.85 °C) (30%). Each geotuner uses 80 kg of Abyssalite and adds 12 percentage points to the vapor chance, 20% output and 100 °C, up to five tuners.",MinKgPerCycle,MaxKgPerCycle));
            var type=new GeyserConfigurator.GeyserType(Id,VentMatter.Nitrogen,GeyserConfigurator.GeyserShape.Gas,
                HotGas,MinKgPerCycle,MaxKgPerCycle,5f,null,null,600f,900f,.1f,.13333333f,15000f,135000f,.4f,.6f);
            __result.Add(new GeyserGenericConfig.GeyserPrefabParams("pudding_titanium_nitrogen_vent_kanim",2,4,type,false));
        }
    }

    [HarmonyPatch(typeof(GeyserGenericConfig),nameof(GeyserGenericConfig.CreatePrefabs))]
    internal static class InstallVent
    {
        static void Postfix(ref List<GameObject> __result)
        {
            foreach(var go in __result)
                if(go.PrefabID()=="GeyserGeneric_"+TitaniumVent.Id) go.AddOrGet<TitaniumEruption>();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class TitaniumEruption : KMonoBehaviour
    {
        internal int Layers;
        [Serialize] private float lastKelvin;
        internal float LastKelvin=>lastKelvin>0 ? lastKelvin:TitaniumVent.Kelvin(lastMetal,0);
        [Serialize] private bool selected,metal;
        [Serialize] private bool hasLast,lastMetal;
        internal void ResetRound()=>selected=false;
        internal bool Selected=>selected;
        internal bool Metal=>metal;
        internal bool HasLast=>hasLast;
        internal bool LastMetal=>lastMetal;

        internal void Select(int roll)
        {
            if(selected)return;
            metal=TitaniumVent.Wins(roll,Layers);
            selected=true;
        }
        internal void Begin(ElementEmitter emitter)
        {
            if(!selected)Select(Random.Range(0,100));
            Apply(emitter);
        }
        internal void Apply(ElementEmitter emitter)
        {
            if(!selected)return;
            emitter.outputElement=Configure(emitter.outputElement,metal,Layers);
        }
        internal static ElementConverter.OutputElement Configure(ElementConverter.OutputElement output,bool titanium,int layers)
        {
            output.elementHash=titanium?VentMatter.Steam:VentMatter.Nitrogen;
            output.minOutputTemperature=TitaniumVent.Kelvin(titanium,layers);
            output.useEntityTemperature=false;
            return output;
        }
        internal void Commit(ElementEmitter emitter)
        {
            Begin(emitter);
            if(emitter.outputElement.massGenerationRate>0 && emitter.emissionFrequency>0){
                hasLast=true;
                lastMetal=metal;
                lastKelvin=emitter.outputElement.minOutputTemperature;
            }
        }
    }

    [HarmonyPatch(typeof(Geyser.States),nameof(Geyser.States.InitializeStates))]
    internal static class VentCycle
    {
        static void Postfix(Geyser.States __instance)
        {
            __instance.erupt.Enter(s=>{
                var vent=s.master.GetComponent<TitaniumEruption>();
                if(vent!=null){vent.Layers=s.master.GetAmountOfGeotunersAffectingThisGeyser();vent.Begin(s.master.GetComponent<ElementEmitter>());}
            });
            __instance.post_erupt.Enter(s=>s.master.GetComponent<TitaniumEruption>()?.ResetRound());
            __instance.idle.Enter(s=>s.master.GetComponent<TitaniumEruption>()?.ResetRound());
            __instance.dormant.Enter(s=>s.master.GetComponent<TitaniumEruption>()?.ResetRound());
        }
    }
    [HarmonyPatch(typeof(Geyser),nameof(Geyser.ApplyConfigurationEmissionValues))]
    internal static class VentReconfigure
    {
        static void Postfix(Geyser __instance)
        {
            if(__instance.PrefabID()!="GeyserGeneric_"+TitaniumVent.Id)return;
            var vent=__instance.gameObject.AddOrGet<TitaniumEruption>();
            vent.Layers=__instance.GetAmountOfGeotunersAffectingThisGeyser();
            vent.Apply(__instance.GetComponent<ElementEmitter>());
        }
    }

    // Native OnSimActivate is the last read of outputElement before ModifyElementEmitter.
    // Keep the native pressure limit, mass flow, offset, disease and simulation handle.
    [HarmonyPatch(typeof(ElementEmitter),"OnSimActivate")]
    internal static class VentEmission
    {
        [HarmonyPriority(Priority.Last)]
        static void Prefix(ElementEmitter __instance)
        {
            var vent=__instance.GetComponent<TitaniumEruption>();
            if(vent==null)return;
            var geyser=__instance.GetComponent<Geyser>();
            if(geyser!=null)vent.Layers=geyser.GetAmountOfGeotunersAffectingThisGeyser();
            vent.Commit(__instance);
            var output=__instance.outputElement;
            Debug.Log($"[PuddingSlimes] TiVent activation layers={vent.Layers} chance={TitaniumVent.Chance(vent.Layers)} cell={Grid.PosToCell(__instance.gameObject)} element={(vent.Metal?VentMatter.Vapor:VentMatter.Gas)} K={output.minOutputTemperature} kg/s={output.massGenerationRate} pressureLimit={__instance.maxPressure} blocked={__instance.isEmitterBlocked}");
        }
    }

    [HarmonyPatch(typeof(Geyser),nameof(Geyser.CollectDescriptors))]
    internal static class VentDetails
    {
        static void Prefix(List<Descriptor> descriptors,out int __state)=>__state=descriptors.Count;
        static string Name(bool metal)=>metal?Pick("钛蒸气","Titanium Vapor"):Pick("氮气","Nitrogen");
        static void Postfix(Geyser __instance,List<Descriptor> descriptors,int __state)
        {
            var vent=__instance.GetComponent<TitaniumEruption>();
            if(vent==null || descriptors.Count<=__state)return;
            var config=__instance.configuration;
            var rate=GameUtil.GetFormattedMass(config.GetEmitRate(),GameUtil.TimeSlice.PerSecond);
            string label=Pick("每轮喷发","Per eruption");
            int layers=__instance.GetAmountOfGeotunersAffectingThisGeyser();
            int chance=TitaniumVent.Chance(layers);
            string odds=SlimeText.Fmt("氮气 {0}% / 钛蒸气 {1}%","{0}% Nitrogen / {1}% Titanium Vapor",100-chance,chance);
            string value=odds;
            if(vent.Selected || vent.HasLast){
                bool metal=vent.Selected?vent.Metal:vent.LastMetal;
                label=vent.Selected?Pick("本轮设定","Current selection"):Pick("上轮设定","Last selection");
                value=Name(metal)+" · "+GameUtil.GetFormattedTemperature(vent.Selected?TitaniumVent.Kelvin(metal,layers):vent.LastKelvin);
            }
            string tip=odds+"\n"+SlimeText.Fmt("生效调谐 {0}/5。每轮开始独立抽取一次。超压或掩埋时没有实际产出。钛蒸气冷却后可回收钛。",
                                     "Active tuners {0}/5. One selection per eruption. Pressure or entombment can block flow. Cool the vapor to recover Titanium.",layers);
            descriptors[__state]=new Descriptor(label+"  "+value+"  "+rate,tip);
            var study=__instance.GetComponent<Studyable>();
            if(study!=null && !study.Studied)return;
            int expected=config.GetDiseaseIdx()==byte.MaxValue?5:6;
            if(descriptors.Count-__state==expected){
                var average=GameUtil.GetFormattedMass(config.GetAverageEmission(),GameUtil.TimeSlice.PerSecond);
                descriptors[descriptors.Count-1]=new Descriptor(Pick("两种气体合计平均产量  ","Combined average output  ")+average,tip);
            }
        }
    }
}
