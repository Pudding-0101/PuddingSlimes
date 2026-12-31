using System;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Independent element IDs. No lookup by localized name or other mods' identifiers.
    internal static class AmmoniaMatter
    {
        internal const string Gas="PuddingAmmoniaGas", Liquid="PuddingLiquidAmmonia", Solid="PuddingSolidAmmonia";
        internal const string Mixed="PuddingMixedEffluent",Frozen="PuddingFrozenAmmoniaSolution";
        internal static readonly SimHashes Effluent=(SimHashes)Hash.SDBMLower(Mixed),FrozenId=(SimHashes)Hash.SDBMLower(Frozen);
        internal const string Solution="PuddingAmmoniaSolution",Urea="PuddingUrea";
        internal static readonly SimHashes Aqueous=(SimHashes)Hash.SDBMLower(Solution),Granules=(SimHashes)Hash.SDBMLower(Urea);
        internal const float MeltK=195.42f, BoilK=239.81f;
        internal static readonly SimHashes Vapor=(SimHashes)Hash.SDBMLower(Gas);
        internal static readonly SimHashes Fluid=(SimHashes)Hash.SDBMLower(Liquid);
        internal static readonly SimHashes Ice=(SimHashes)Hash.SDBMLower(Solid);
        static readonly Color32 Tint=new Color32(215,227,252,255);
        static string Key(string id) => "STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";
        static string ArtKey(SimHashes id) => id==Aqueous?"pudding_item_aqueousammonia_kanim":
            id==Effluent?"pudding_item_mixedeffluent_kanim":id==FrozenId?"pudding_item_frozenaqueous_kanim":id==Vapor ? "pudding_item_ammoniagas_kanim"
            : id==Fluid ? "pudding_item_liquidammonia_kanim" : id==Ice ? "pudding_item_solidammonia_kanim" : null;
        static void Add(SubstanceTable table, Dictionary<SimHashes,Tag> tags,
            string id, SimHashes hash, SimHashes basis, Element.State state, string title, string desc)
        {
            Strings.Add(Key(id)+"NAME",title);
            Strings.Add(Key(id)+"DESC",desc);
            tags[hash]=TagManager.Create(id,title);
            if(table.GetSubstance(hash)!=null)return;
            var source=table.GetSubstance(basis);
            var tint=hash==Effluent?new Color32(145,126,56,255):hash==Aqueous || hash==FrozenId?new Color32(93,213,219,255):Tint;
            var sub=ModUtil.CreateSubstance(id,state,source.anim,source.material,tint,tint,tint);
            if(state==Element.State.Liquid)
            {
                sub.Gradient.colorKeys=hash==Effluent?new[]{
                    new GradientColorKey(new Color32(235,211,112,255),0f),new GradientColorKey(tint,.46f),
                    new GradientColorKey(new Color32(75,59,37,255),1f)
                }:hash==Aqueous?new[]{
                    new GradientColorKey(new Color32(211,255,250,255),0f),new GradientColorKey(tint,.46f),
                    new GradientColorKey(new Color32(32,119,166,255),1f)
                }:new[]{
                    new GradientColorKey(new Color32(248,252,255,255),0f),
                    new GradientColorKey(new Color32(234,243,255,255),.22f),
                    new GradientColorKey(Tint,.54f),
                    new GradientColorKey(new Color32(184,205,238,255),.84f),
                    new GradientColorKey(new Color32(152,179,218,255),1f)
                };
                AccessTools.Field(typeof(Substance),"usesCaustics")?.SetValue(sub,true);
            }
            table.GetList().Add(sub);
        }

        internal static void Register(SubstanceTable table, Dictionary<SimHashes,Tag> tags)
        {
            Add(table,tags,Mixed,Effluent,SimHashes.Water,Element.State.Liquid,
                Pick("混合废液","Mixed Effluent"),Pick("高级化学调配台将萃余液和氨水按 2∶1 调配。用沉降桶分离污染水和工业污泥。","Mix Raffinate and Aqueous Ammonia in a 2:1 ratio at the Advanced Chemical Station. A Settling Tank separates Polluted Water and Industrial Sludge."));
            Add(table,tags,Frozen,FrozenId,SimHashes.Ice,Element.State.Solid,Pick("冻结氨水","Frozen Aqueous Ammonia"),
                Pick("氨水降至 −30 ℃ 后冻结，融化后还原为氨水。","Aqueous Ammonia freezes at −30 °C and melts back into solution."));
            Add(table,tags,Solution,Aqueous,SimHashes.Water,Element.State.Liquid,
                Pick("氨水","Aqueous Ammonia"),Pick("含氨 20% 的水溶液。高级农业站每份高级微肥消耗 2 kg。可蒸馏回收氨气，也可与萃余液调配。−30 ℃ 冻结，105 ℃ 分解为 80% 蒸汽与 20% 氨气。","A 20% solution of ammonia in water. The Advanced Farm Station uses 2 kg per dose. Distill to recover ammonia or mix with Raffinate. Freezes at −30 °C and splits into 80% Steam and 20% Ammonia Gas at 105 °C."));
            Add(table,tags,Urea,Granules,SimHashes.Fertilizer,Element.State.Solid,
                Pick("尿素","Urea"),Pick("气体反应釜生产的颗粒。高级农业站每份高级微肥消耗 3 kg。","Granules from a Gas Reactor. The Advanced Farm Station uses 3 kg per dose."));
            Add(table,tags,Gas,Vapor,SimHashes.Oxygen,Element.State.Gas,
                Pick("氨气","Ammonia Gas"),
                Pick("氨气（NH₃）不可呼吸，会刺激复制人的眼睛。它能为食物提供无菌环境。降温后凝结为液氨。\n• 气体反应釜用氮气和氢气合成氨。",
                     "Ammonia gas (NH₃) is unbreathable and irritates Duplicants' eyes. It provides a sterile atmosphere for food. Cooling it produces Liquid Ammonia.\n• The Gas Reactor makes ammonia from Nitrogen and Hydrogen."));
            Add(table,tags,Liquid,Fluid,SimHashes.LiquidOxygen,Element.State.Liquid,
                Pick("液氨","Liquid Ammonia"),
                Pick("液氨受热后很容易汽化。输送时须保持低温，进一步冷却可得到固态氨。液氨没有氨气的无菌保鲜效果。",
                     "Liquid Ammonia boils readily. Keep it cold in transit or chill it further to form Solid Ammonia. Only the gas provides a sterile atmosphere for food."));
            Add(table,tags,Solid,Ice,SimHashes.SolidOxygen,Element.State.Solid,
                Pick("固态氨","Solid Ammonia"),
                Pick("液氨凝固形成的浅冰蓝色晶块。吸热后融化为液氨。",
                     "Pale blue crystals formed by freezing Liquid Ammonia. They melt back into liquid when warmed."));
        }

        static ElementEntry Entry(string id, Element.State state, float heat, float conductivity, float temp, float mass)
        {
            return new ElementEntry {
                elementId=id,state=state,localizationID=Key(id)+"NAME",description=Key(id)+"DESC",dlcId="",
                specificHeatCapacity=heat,thermalConductivity=conductivity,molarMass=17.0305f,
                solidSurfaceAreaMultiplier=state==Element.State.Gas?25:1,
                liquidSurfaceAreaMultiplier=state==Element.State.Liquid?25:1,gasSurfaceAreaMultiplier=1,
                defaultTemperature=temp,defaultMass=mass,tags=Array.Empty<string>(),
                lightAbsorptionFactor=state==Element.State.Gas?.15f:1f,
                radiationAbsorptionFactor=state==Element.State.Gas?.07f:.3f
            };
        }
        internal static void Entries(List<ElementEntry> entries)
        {
            if(!entries.Exists(e=>e.elementId==Solution)){
                var v=Entry(Solution,Element.State.Liquid,3.792f,.58f,293.15f,950f);
                v.maxMass=950;v.liquidCompression=1.01f;v.speed=150;v.minHorizontalFlow=v.minVerticalFlow=.1f;
                v.molarMass=17.8f;v.strength=.7f;v.lightAbsorptionFactor=.32f;
                v.lowTemp=243.15f;v.lowTempTransitionTarget=Frozen;
                v.highTemp=378.15f;v.highTempTransitionTarget="Steam";
                v.highTempTransitionOreId=Gas;v.highTempTransitionOreMassConversion=.2f;
                entries.Add(v);
            }
            if(!entries.Exists(e=>e.elementId==Frozen)){
                var v=Entry(Frozen,Element.State.Solid,2.1f,1.9f,233.15f,950f);
                v.molarMass=17.8f;v.maxMass=950;v.strength=.5f;v.hardness=2;v.materialCategory="Liquifiable";
                v.highTemp=243.15f;v.highTempTransitionTarget=Solution;
                entries.Add(v);
            }
            if(!entries.Exists(e=>e.elementId==Mixed)){
                var v=Entry(Mixed,Element.State.Liquid,3.63f,.47f,293.15f,1020f);
                v.maxMass=1020;v.molarMass=24;v.liquidCompression=1.01f;v.speed=88;
                v.minHorizontalFlow=v.minVerticalFlow=.12f;v.strength=.7f;v.lightAbsorptionFactor=.61f;
                v.lowTemp=265.15f;v.lowTempTransitionTarget="Ice";
                v.highTemp=379.15f;v.highTempTransitionTarget="Steam";
                v.lowTempTransitionOreId=v.highTempTransitionOreId=Chemistry.Seawater.Sludge;
                v.lowTempTransitionOreMassConversion=v.highTempTransitionOreMassConversion=.1f;
                entries.Add(v);
            }
            if(!entries.Exists(e=>e.elementId==Urea)){
                var v=Entry(Urea,Element.State.Solid,1.4f,.5f,293.15f,100f);
                v.molarMass=60;v.maxMass=1300;v.strength=.4f;v.hardness=2;v.materialCategory="Agriculture";
                entries.Add(v);
            }
            if(!entries.Exists(e=>e.elementId==Gas)){
                var g=Entry(Gas,Element.State.Gas,2.244f,.02064f,293.15f,.708f);
                g.flow=.1f;g.defaultPressure=101.3f;g.materialCategory="Unbreathable";
                g.lowTemp=BoilK;g.lowTempTransitionTarget=Liquid;
                entries.Add(g);
            }
            if(!entries.Exists(e=>e.elementId==Liquid)){
                var l=Entry(Liquid,Element.State.Liquid,4.414f,.6881f,218.15f,600f);
                l.lowTemp=MeltK;l.lowTempTransitionTarget=Solid;
                l.highTemp=BoilK;l.highTempTransitionTarget=Gas;
                l.maxMass=690.2f;l.liquidCompression=1.01f;l.speed=150f;
                l.minHorizontalFlow=.1f;l.minVerticalFlow=.1f;l.strength=.7f;
                entries.Add(l);
            }
            if(!entries.Exists(e=>e.elementId==Solid)){
                var s=Entry(Solid,Element.State.Solid,2.57f,1.76f,173.15f,690.2f);
                s.highTemp=MeltK;s.highTempTransitionTarget=Liquid;
                s.maxMass=817f;s.strength=.5f;s.hardness=2;s.materialCategory="Liquifiable";
                entries.Add(s);
            }
        }

        internal static void ApplyPreservation(Dictionary<int,Rottable.RotAtmosphereQuality> table)
        {
            // Rottable checks the food cell and the one above it. Only gas grants sterility.
            table[(int)Vapor]=Rottable.RotAtmosphereQuality.Sterilizing;
        }
        internal static void BindArt()
        {
            foreach(var id in new[]{Vapor,Fluid,Ice,Aqueous,Effluent,FrozenId}){
                var e=ElementLoader.FindElementByHash(id);
                if(e?.substance==null || e.substance.elementID!=id)continue;
                if(id==Vapor && e.IsGas)ApplyPreservation(Rottable.AtmosphereModifier);
                if(!Assets.TryGetAnim(ArtKey(id),out var file) || file==null)continue;
                e.substance.anim=file;
                e.substance.Anims=new[]{file};
            }
        }

        [HarmonyPatchCategory(Pudding.Slimes.Entry.AfterLocalization)]
        [HarmonyPatch(typeof(Def),nameof(Def.GetUISprite),new[]{typeof(object),typeof(string),typeof(bool)})]
        internal static class AmmoniaIcon
        {
            static void Postfix(object item,string animName,bool centered,ref Tuple<Sprite,Color> __result)
            {
                if(animName!="ui" || !(item is Element element))return;
                var key=ArtKey(element.id);
                if(key==null || !Assets.TryGetAnim(key,out var anim) || anim==null)return;
                var icon=Def.GetUISpriteFromMultiObjectAnim(anim,"ui",centered);
                if(icon!=null && icon!=Assets.GetSprite("unknown"))__result=new Tuple<Sprite,Color>(icon,Color.white);
            }
        }

        [HarmonyPatch(typeof(GroundRenderer),"InitOpaqueMaterial")]
        internal static class FrozenSurface
        {
            static Texture2D texture;
            static void Postfix(Material material, Element element)
            {
                if(element.id!=Ice)return;
                try{
                    if(texture==null)texture=ValleyArt.Load("icons/PuddingSolidAmmonia_Tile.png");
                    material.mainTexture=texture;
                    material.SetColor("_Color",Color.white);
                    material.SetColor("_ColourTint",Color.white);
                } catch(Exception e){Debug.LogWarning("[PuddingSlimes] Solid Ammonia texture "+e.Message);}
            }
        }

        internal static Color32[] MakeMist()
        {
            var field=new Color32[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                double u=x*Math.PI/32,v=y*Math.PI/32,phi=Math.Cos(3*u-v)+.55*Math.Sin(2*v+u);
                double w=.45*Math.Sin(4*v+2*u+phi)+.31*Math.Sin(6*v-3*u+2*phi)+.24*Math.Cos(7*u+5*v+phi);
                field[64*y+x]=new Color32((byte)(215+w*22),(byte)(227+w*17),(byte)Math.Min(255,252+w*10),255);
            }
            return field;
        }
    }

    // Vanilla defaults unknown gases to a positive exposure rate even with toxicity=0.
    [HarmonyPatch(typeof(GasLiquidExposureMonitor),"InitializeCustomRates")]
    internal static class SlimeAtmosphereRates
    {
        static Dictionary<SimHashes,float> lastTable;
        internal static void Apply(Dictionary<SimHashes,float> rates)
        {
            if(rates==null || ReferenceEquals(lastTable,rates))return;
            rates[VentMatter.Nitrogen]=-.25f; // Same recovery as vanilla CO2.
            rates[AmmoniaMatter.Vapor]=1f;    // Same irritancy as vanilla chlorine gas.
            lastTable=rates;
        }
        static void Postfix(Dictionary<SimHashes,float> ___customExposureRates)=>Apply(___customExposureRates);
    }
}
