using System;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ValeSoil;

namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeMatter
    {
        // Use the element boiling points in both direct heating and the still.
        // The trial ethanol route preserves the game's 21 K solvent difference.
        static partial void Configure()
        {
            EvaporationK=378.15f;
            ConcentrateFraction=.05f;
        }

        private sealed class Fluid
        {
            internal readonly string Id,Ice,Zh,En;
            internal readonly float Mass,Molar,Speed,MinFlow,Cp,K,Freeze,Boil,Residue,IceCp,IceK,Opacity;
            internal readonly int[] Palette;
            internal string BreakdownSolid;
            internal Fluid(string id,string zh,string en,float mass,float molar,float speed,float minFlow,
                float cp,float k,float freeze,float boil,float residue,float iceCp,float iceK,float opacity,params int[] palette)
            {
                Id=id;Ice=FrozenId(id);Zh=zh;En=en;
                Mass=mass;Molar=molar;Speed=speed;MinFlow=minFlow;Cp=cp;K=k;
                Freeze=273.15f+freeze;Boil=273.15f+boil;Residue=residue;
                IceCp=iceCp;IceK=iceK;Opacity=opacity;Palette=palette;
            }
            internal string Key=>"STRINGS.ELEMENTS."+Ice.ToUpperInvariant()+".";
            internal Color32 Tint(int n)
            {
                int rgb=Palette[n];
                return new Color32((byte)((rgb>>16)&255),(byte)((rgb>>8)&255),(byte)(rgb&255),255);
            }
        }

        static readonly Properties[] Carriers={
            // Ethanol is for mixture calculations only. Read the pure element
            // from its native entry; never alter it or the game's Water.
            new Properties(790,46.07f,2.46f,.171f,145,.01f,.15f),
            new Properties(880,136,2.05f,.16f,62,.4f,.36f),
            new Properties(1120,98,2.72f,.27f,86,.12f,.48f)
        };

        static readonly Properties[] Slurries={
            new Properties(1160,51,3.15f,.34f,60,.50f,.54f),
            new Properties(1250,68,2.92f,.31f,44,.85f,.65f),
            new Properties(1360,87,2.68f,.28f,32,1.2f,.76f)
        };

        internal const int BlendFreezeC=-5,BlendBoilC=105;
        internal const int BlendSolidsKg=PlantBlend.PeelKg+PlantBlend.FiberKg;
        internal static int SlurryFreezeC(int tier)=>-12-6*(tier-1);
        internal static int SlurryBreakdownC(int tier)=>350+100*(tier-1);
        internal static string FrozenId(string id)=>id==Seawater.Sea?Seawater.Ice:"PuddingFrozen"+id.Substring("Pudding".Length);
        internal const int OilFreezeC=-20,OilBreakdownC=170,RoyalFreezeC=-40,RoyalBreakdownC=230;
        internal const int CoalPercent=20;
        // Keep the same heat capacity and conductivity during reversible freezing.
        static Fluid ReversibleFluid(string id,string zh,string en,Properties p,int freeze,int hot,string solid,float residue,params int[] colors)
            =>new Fluid(id,zh,en,p.Mass,p.Molar,p.Speed,p.MinFlow,p.Cp,p.Conductivity,
                freeze,hot,residue,p.Cp,p.Conductivity,p.Opacity,colors){BreakdownSolid=solid};

        static Fluid SlurryFluid(int tier,params int[] colors)
        {
            string grade=ValeGoods.Tiers[tier-1];
            return ReversibleFluid(CoreProcessing.Slurry(tier),"冻结"+grade+"级史莱姆精华原浆","Frozen Slime Essence Slurry "+grade,
                Slurries[tier-1],SlurryFreezeC(tier),SlurryBreakdownC(tier),Seawater.Sludge,ExtractPhases.SludgeFraction,colors);
        }

        // Palette order is surface to deep. Nutrient boiling is controlled by Configure.
        private static readonly Fluid[] Fluids=AddWinePhysics(new Fluid[]{
            SlurryFluid(1,0xc8fff2,0x86ebd2,0x4ed0b1,0x289e8a,0x176d68),
            SlurryFluid(2,0xebe1ff,0xc6aff3,0xa485df,0x7855ba,0x503683),
            SlurryFluid(3,0xffe4b0,0xffbc75,0xee9b4c,0xb87032,0x7c4722),
            ReversibleFluid(Solvents.PlantOil,"冻结植物精油","Frozen Plant Oil",Carriers[1],OilFreezeC,OilBreakdownC,"Carbon",CoalPercent/100f,
                0xeaf4ac,0xa7c161,0x8da644,0x728830,0x515e26),
            ReversibleFluid(Solvents.Royal,"冻结皇家溶剂","Frozen Royal Solvent",Carriers[2],RoyalFreezeC,RoyalBreakdownC,"Carbon",CoalPercent/100f,
                0xffdfa1,0xf4a057,0xdb7737,0xaf502b,0x7f3522),
            new Fluid(Seawater.Sea,"含硫海冰","Sulfurous Sea Ice",1150,24,85,.1f,3.65f,.58f,-15,SeaHeat.Celsius,SeaHeat.SolidFraction,3.65f,2.18f,.76f,
                0xd8cd59,0xb7b144,0x929230,0x7d802c,0x696e28),
            new Fluid(Dirty,"冻结污浊凝胶","Frozen Dirty Gel",1140,24,30,10,3.10f,.38f,-20,125,.50f,1.78f,1.12f,.79f,
                0x97d6a8,0x4a9076,0x326755,0x24524c,0x143438),
            new Fluid(WetIds.Diluted,"冻结稀释凝胶液","Frozen Diluted Gel",1050,20,95,.10f,3.95f,.56f,-6,110,5f/102f,2.01f,1.92f,.42f,
                0xceebcc,0x91c9ac,0x66a598,0x43807b,0x255457),
            new Fluid(WetIds.Nutrient,"冻结初级营养液","Frozen Basic Nutrient Solution",1020,19,120,.01f,4.10f,.60f,-3,0,0,2.04f,2.09f,.23f,
                0xe5fff3,0xc1f3dc,0x99dfcd,0x79bfb8,0x5197a0),
            new Fluid(WetIds.AlcoholGel,"冻结醇基稀释凝胶液","Frozen Ethanol-Diluted Gel",920,40,95,.10f,2.55f,.24f,-45,89,10f/102f,1.65f,1f,.42f,
                0xc8d9ff,0xa6bde9,0x8292d9,0x6476b1,0x374479),
            new Fluid(WetIds.AlcoholFeed,"冻结醇基营养液","Frozen Ethanol Nutrient Solution",850,43,120,.01f,2.49f,.19f,-55,84,.05f,1.6f,1f,.23f,
                0xeeeaff,0xc6baff,0xacaeff,0x8185d4,0x58518d),
            new Fluid(WetIds.Rich,"冻结浓缩营养液","Frozen Concentrated Nutrient Solution",1210,25,45,1,3.00f,.40f,-24,135,.40f,1.70f,1.08f,.64f,
                0x8be1bf,0x43b59f,0x238681,0x155865,0x103950)
        });

        private static void RegisterIce(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            var ice=table.GetSubstance(SimHashes.Ice);
            foreach(var waste in ExtractPhases.BySolvent)waste.Register(table,tags);
            foreach(var f in Fluids)
            {
                var hash=WetIds.HashOf(f.Ice);
                string title=Pick(f.Zh,f.En);
                Strings.Add(f.Key+"NAME",title);
                Strings.Add(f.Key+"DESC",f.Id==Seawater.Sea?
                    Pick("升温融化后还原为含硫海水。","Melts back into Sulfurous Seawater."):SlimeText.Fmt("升温融化后还原为{0}。","Melts back into {0}.",Pick(f.Zh.Substring(2),f.En.Substring(7))));
                tags[hash]=TagManager.Create(f.Ice,title);
                if(table.GetSubstance(hash)==null)
                    table.GetList().Add(ModUtil.CreateSubstance(f.Ice,Element.State.Solid,
                        ice.anim,ice.material,f.Tint(1),f.Tint(1),f.Tint(1)));
                var liquid=table.GetSubstance(WetIds.HashOf(f.Id));
                if(liquid==null)continue;
                var keys=new GradientColorKey[5];
                for(int i=0;i<5;i++)keys[i]=new GradientColorKey(f.Tint(i),i*.25f);
                liquid.Gradient.colorKeys=keys;
                AccessTools.Field(typeof(Substance),"usesCaustics")?.SetValue(liquid,
                    f.Id==WetIds.Nutrient || f.Id==WetIds.Diluted);
            }
        }

        // Trial transport data for the industrial liquids. A chemical recipe is
        // not a temperature-only phase transition: no vanilla Water conversions.
        readonly struct Properties
        {
            internal readonly float Mass,Molar,Cp,Conductivity,Speed,MinFlow,Opacity;
            internal Properties(float mass,float molar,float cp,float conductivity,float speed,float minFlow,float opacity)
            { Mass=mass;Molar=molar;Cp=cp;Conductivity=conductivity;Speed=speed;MinFlow=minFlow;Opacity=opacity; }
            internal void Apply(ElementEntry e)
            {
                e.defaultMass=e.maxMass=Mass;e.molarMass=Molar;
                e.specificHeatCapacity=Cp;e.thermalConductivity=Conductivity;
                e.speed=Speed;e.minHorizontalFlow=e.minVerticalFlow=MinFlow;
                e.lightAbsorptionFactor=Opacity;
            }

            // Native SugarWater-style separation. No frozen juice ID: both routes
            // irreversibly split the same share of sucrose from the water.
            internal void ApplyJuice(ElementEntry e,int freezeC,int boilC,int sugarPer100Kg)
            {
                ApplySolution(e,freezeC,boilC,"Sucrose",sugarPer100Kg/100f);
            }

            internal void ApplySolution(ElementEntry e,int freezeC,int boilC,string product,float fraction)
            {
                Apply(e);
                e.lowTemp=273.15f+freezeC;e.lowTempTransitionTarget="Ice";
                e.highTemp=273.15f+boilC;e.highTempTransitionTarget="Steam";
                e.lowTempTransitionOreId=e.highTempTransitionOreId=product;
                e.lowTempTransitionOreMassConversion=e.highTempTransitionOreMassConversion=fraction;
            }
        }
        static readonly Properties Raffinate=new Properties(1060,29,3.55f,.42f,94,.12f,.53f);
        static readonly Properties[] Solutions={
            new Properties(1040,21,3.91f,.55f,112,.03f,.29f),
            new Properties(1090,25,3.74f,.51f,101,.06f,.36f),
            new Properties(1150,31,3.57f,.47f,88,.12f,.44f)
        };
        static Properties Blend(ExtractOrder order)
        {
            var carrier=Carriers[order.Solvent];
            var essence=Slurries[order.Tier-1];
            // Match the total heat capacity of the three streams at the split.
            double active=Extraction.SlurryKg,solvent=Extraction.ExtractCapacity-active,recover=Extraction.RecoveredKg;
            double charge=active+solvent;
            double capacity=active*essence.Cp+recover*carrier.Cp+(solvent-recover)*Raffinate.Cp;
            float mean(float solventValue,float activeValue)=>(float)((solvent*solventValue+active*activeValue)/charge);
            return new Properties((float)(charge/(solvent/carrier.Mass+active/essence.Mass)),
                (float)(charge/(solvent/carrier.Molar+active/essence.Molar)),(float)(capacity/charge),
                mean(carrier.Conductivity,essence.Conductivity),mean(carrier.Speed,essence.Speed),
                mean(carrier.MinFlow,essence.MinFlow),mean(carrier.Opacity,essence.Opacity));
        }

        private static void ApplyPhysics(ElementEntry e)
        {
            if(e.elementId==Seawater.Sludge)
            {
                // Follow the native compost feedstock classification, without off-gassing.
                e.materialCategory="Organics";
                e.tags=new[]{"Compostable"};
                e.defaultTemperature=293.15f;
                return;
            }
            if(e.elementId==Soil)
            {
                e.defaultMass=e.maxMass=1840f;e.specificHeatCapacity=1.642f;e.thermalConductivity=1.32f;
                e.highTemp=398.15f;e.highTempTransitionTarget="Steam";
                e.highTempTransitionOreId="Dirt";e.highTempTransitionOreMassConversion=.95f;
                return;
            }
            e.defaultTemperature=293.15f;
            e.liquidCompression=1.01f;
            switch(e.elementId){
                // Use the existing liquid transport profile only. Never copy its products, tags or phase thresholds.
                case PlantBlend.Id:
                    new Properties(1040,23,3.18f,.48f,73,.08f,.46f).ApplySolution(e,BlendFreezeC,BlendBoilC,
                        Seawater.Sludge,(float)BlendSolidsKg/(BlendSolidsKg+PlantBlend.WaterKg));
                    return;
                case BrewingGoods.Berry: new Properties(1060,21,3.88f,.54f,90,.08f,.32f).ApplyJuice(e,-4,102,8);return;
                case BrewingGoods.Lemon: new Properties(1030,20,4.01f,.56f,106,.04f,.21f).ApplyJuice(e,-3,101,2);return;
                case BrewingGoods.CoconutJuice: new Properties(1010,22,3.75f,.49f,93,.06f,.44f).ApplyJuice(e,-2,101,3);return;
                case BrewingGoods.Wort: new Properties(1050,21,3.91f,.53f,96,.05f,.29f).ApplyJuice(e,-5,103,6);return;
            }
            if(e.elementId==ExtractOrder.Spent){
                Raffinate.ApplySolution(e,ExtractPhases.RaffinateFreezeC,ExtractPhases.RaffinateBoilC,
                    Seawater.Sludge,ExtractPhases.SludgeFraction);
                return;
            }
            for(int i=0;i<3;i++){
                int tier=i+1;
                if(e.elementId==CoreProcessing.Solution(tier)){
                    // Reverse the 1 kg powder + 9 kg water recipe, without extracting essence.
                    Solutions[i].ApplySolution(e,-4-2*i,104+2*i,PhaseSolids.Residue(tier),
                        (float)CoreProcessing.PowderKg/CoreProcessing.SolutionKg);
                    return;
                }
            }
            if(ExtractOrder.Find(WetIds.HashOf(e.elementId),out var order)){
                Blend(order).Apply(e);
                ExtractPhases.BySolvent[order.Solvent].Apply(e);
                return;
            }
            foreach(var f in Fluids)
            {
                if(e.elementId!=f.Id)continue;
                e.defaultMass=e.maxMass=f.Mass;e.molarMass=f.Molar;
                e.specificHeatCapacity=f.Cp;e.thermalConductivity=f.K;
                e.speed=f.Speed;e.minHorizontalFlow=e.minVerticalFlow=f.MinFlow;
                e.lightAbsorptionFactor=f.Opacity;
                e.lowTemp=f.Freeze;e.lowTempTransitionTarget=f.Ice;
                if(WineSet.Find(f.Id)!=null)
                {
                    e.tags=new[]{WineSet.Category};
                    e.highTemp=WineSet.SpoilK;e.highTempTransitionTarget="DirtyWater";
                    e.highTempTransitionOreId=null;e.highTempTransitionOreMassConversion=0f;
                }
                else if(f.BreakdownSolid!=null)
                {
                    // Heating a pure solvent leaves coal. Overheating slurry leaves sludge.
                    e.highTemp=f.Boil;e.highTempTransitionTarget="CarbonDioxide";
                    e.highTempTransitionOreId=f.BreakdownSolid;e.highTempTransitionOreMassConversion=f.Residue;
                }
                else if(f.Id==Seawater.Sea)
                {
                    e.highTemp=f.Boil;e.highTempTransitionTarget="DirtyWater";
                    e.highTempTransitionOreId=SeaHeat.Precipitate;
                    e.highTempTransitionOreMassConversion=f.Residue;
                }
                else if(f.Id!=WetIds.Nutrient)
                {
                    bool alcohol=f.Id==WetIds.AlcoholGel || f.Id==WetIds.AlcoholFeed;
                    e.highTemp=f.Boil;e.highTempTransitionTarget=alcohol?"EthanolGas":"Steam";
                    e.highTempTransitionOreId=f.Id==WetIds.AlcoholFeed?WetIds.Rich:"Dirt";e.highTempTransitionOreMassConversion=f.Residue;
                }
                return;
            }
        }

        private static void AddIce(List<ElementEntry> entries)
        {
            var ice=entries.Find(e=>e.elementId=="Ice");
            if(ice==null)return;
            var clone=AccessTools.Method(typeof(object),"MemberwiseClone");
            foreach(var f in Fluids)
            {
                if(entries.Exists(x=>x.elementId==f.Ice))continue;
                var e=(ElementEntry)clone.Invoke(ice,null);
                e.elementId=f.Ice;e.localizationID=f.Key+"NAME";e.description=f.Key+"DESC";e.dlcId="";
                e.tags=new[]{"Slippery"};e.composition=null;e.convertId=null;e.refinedMetalTarget=null;
                e.defaultMass=f.Mass;e.maxMass=f.Mass*1.1f;e.molarMass=f.Molar;
                e.specificHeatCapacity=f.IceCp;e.thermalConductivity=f.IceK;
                e.defaultTemperature=f.Freeze-15f;
                e.lowTemp=null;e.lowTempTransitionTarget=null;
                e.highTemp=f.Freeze;e.highTempTransitionTarget=f.Id;
                e.lowTempTransitionOreId=e.highTempTransitionOreId=null;
                e.lowTempTransitionOreMassConversion=e.highTempTransitionOreMassConversion=0f;
                entries.Add(e);
            }
            foreach(var waste in ExtractPhases.BySolvent)
            {
                if(entries.Exists(x=>x.elementId==waste.Waste))continue;
                var e=(ElementEntry)clone.Invoke(ice,null);
                waste.ConfigureSolid(e);
                // Keep the thermal mass of the spent material across the thaw.
                e.defaultMass=Raffinate.Mass;e.maxMass=Raffinate.Mass*1.1f;e.molarMass=Raffinate.Molar;
                e.specificHeatCapacity=Raffinate.Cp;e.thermalConductivity=Raffinate.Conductivity;
                entries.Add(e);
            }
        }

        // Reuse the corresponding shapes, never the element or phase targets.
        static string ArtBase(string id)=>id==WetIds.AlcoholFeed?WetIds.Nutrient:
            id==WetIds.AlcoholGel?WetIds.Diluted:
            id==CoreProcessing.Slurry(1)?WetIds.Rich:
            id==CoreProcessing.Slurry(2)?"PuddingWineBlend":
            id==CoreProcessing.Slurry(3)?"PuddingWineLemonReserve":
            id==Solvents.PlantOil?Dirty:id==Solvents.Royal?"PuddingWineLemon":id;
        internal static string FrozenTile(SimHashes id)
        {
            if(id==WetIds.HashOf(Seawater.Sludge))return Seawater.Sludge+".png";
            foreach(var waste in ExtractPhases.BySolvent)if(id==waste.Hash)return "PuddingFrozen"+waste.Art+".png";
            if(id==WetIds.HashOf(Seawater.Ice))return Seawater.Ice+".png";
            foreach(var f in Fluids)if(WetIds.HashOf(f.Ice)==id)return "PuddingFrozen"+ArtBase(f.Id).Substring("Pudding".Length)+".png";
            return null;
        }
    }

    [HarmonyPatch(typeof(GroundRenderer),"InitOpaqueMaterial")]
    internal static class ValeIceArt
    {
        static readonly Dictionary<SimHashes,Texture2D> Cache=new Dictionary<SimHashes,Texture2D>();
        static void Postfix(Material material,Element element)
        {
            if(element==null || material==null || material==element.substance.material)return;
            string name=element.id==SlimeGelMaterial.HashId?"PuddingSlimeGel.png":ValeMatter.FrozenTile(element.id);
            if(name==null)return;
            if(!Cache.TryGetValue(element.id,out var texture)||texture==null)
                Cache[element.id]=texture=ValleyArt.Load(name);
            material.mainTexture=texture;
            material.SetColor("_Color",Color.white);
            material.SetColor("_ColourTint",Color.white);
        }
    }
}
