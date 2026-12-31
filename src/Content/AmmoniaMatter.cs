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
        internal const float MeltK=195.42f, BoilK=239.81f;
        internal static readonly SimHashes Vapor=(SimHashes)Hash.SDBMLower(Gas);
        internal static readonly SimHashes Fluid=(SimHashes)Hash.SDBMLower(Liquid);
        internal static readonly SimHashes Ice=(SimHashes)Hash.SDBMLower(Solid);
        static readonly Color32 Tint=new Color32(215,227,252,255);
        static string Key(string id) => "STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";
        static string ArtKey(SimHashes id) => id==Vapor ? "pudding_item_ammoniagas_kanim"
            : id==Fluid ? "pudding_item_liquidammonia_kanim" : id==Ice ? "pudding_item_solidammonia_kanim" : null;
        static void Add(SubstanceTable table, Dictionary<SimHashes,Tag> tags,
            string id, SimHashes hash, SimHashes basis, Element.State state, string title, string desc)
        {
            Strings.Add(Key(id)+"NAME",title);
            Strings.Add(Key(id)+"DESC",desc);
            tags[hash]=TagManager.Create(id,title);
            if(table.GetSubstance(hash)!=null)return;
            var source=table.GetSubstance(basis);
            var sub=ModUtil.CreateSubstance(id,state,source.anim,source.material,Tint,Tint,Tint);
            if(state==Element.State.Liquid)
            {
                sub.Gradient.colorKeys=new[]{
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
            foreach(var id in new[]{Vapor,Fluid,Ice}){
                var e=ElementLoader.FindElementByHash(id);
                if(e?.substance==null || e.substance.elementID!=id)continue;
                if(id==Vapor && e.IsGas)ApplyPreservation(Rottable.AtmosphereModifier);
                if(!Assets.TryGetAnim(ArtKey(id),out var file) || file==null)continue;
                e.substance.anim=file;
                e.substance.Anims=new[]{file};
            }
        }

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
