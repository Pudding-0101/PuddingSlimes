using System.Collections.Generic;
using ElementData;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // ExtractOrder.Solvent is the only discriminator left after freezing.
    // All three grades feed the same spent solid. No solvent or essence survives.
    internal sealed class ExtractPhases
    {
        internal static readonly ExtractPhases[] BySolvent={
            new ExtractPhases("PuddingEthanolExtractWaste","乙醇萃取废料","Spent Ethanol Extract",-90,84,
                "BasicNutrient",new Color32(142,201,225,255)),
            new ExtractPhases("PuddingPlantOilExtractWaste","植物精油萃取废料","Spent Plant Oil Extract",-18,160,
                "DilutedGel",new Color32(106,157,129,255)),
            new ExtractPhases("PuddingRoyalExtractWaste","皇家溶剂萃取废料","Spent Royal Solvent Extract",-36,215,
                "WineWheat",new Color32(179,118,74,255))
        };

        internal const int RaffinateFreezeC=-12,RaffinateBoilC=110,SludgePercent=10;
        internal const float SludgeFraction=SludgePercent/100f;
        internal readonly int ColdC,HotC;
        internal readonly string Waste,Art;
        readonly string zh,en;
        readonly Color32 tint;
        internal SimHashes Hash=>WetIds.HashOf(Waste);
        string Key=>"STRINGS.ELEMENTS."+Waste.ToUpperInvariant()+".";

        ExtractPhases(string waste,string zh,string en,int cold,int hot,string art,Color32 color)
        {
            Waste=waste;this.zh=zh;this.en=en;ColdC=cold;HotC=hot;Art=art;tint=color;
        }

        internal void Apply(ElementEntry e)
        {
            e.lowTemp=ColdC+273.15f;e.lowTempTransitionTarget=Waste;
            e.highTemp=HotC+273.15f;e.highTempTransitionTarget="CarbonDioxide";
            e.highTempTransitionOreId=Seawater.Sludge;
            e.highTempTransitionOreMassConversion=SludgeFraction;
        }

        internal void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            string title=Pick(zh,en);
            Strings.Add(Key+"NAME",title);
            Strings.Add(Key+"DESC",Pick("精华萃取液冻结后留下的失活固体。升温后融为萃余液，无法回收原浆或溶剂。","Freezing deactivates the extract. This residue melts into Raffinate, yielding neither slurry nor solvent."));
            tags[Hash]=TagManager.Create(Waste,title);
            if(table.GetSubstance(Hash)!=null)return;
            var source=table.GetSubstance(SimHashes.Ice);
            table.GetList().Add(ModUtil.CreateSubstance(Waste,Element.State.Solid,
                source.anim,source.material,tint,tint,tint));
        }

        internal void ConfigureSolid(ElementEntry e)
        {
            e.elementId=Waste;e.localizationID=Key+"NAME";e.description=Key+"DESC";e.dlcId="";
            e.composition=null;e.convertId=null;e.refinedMetalTarget=null;
            e.defaultTemperature=273.15f+ColdC-15f;
            e.lowTemp=null;e.lowTempTransitionTarget=null;
            e.lowTempTransitionOreId=e.highTempTransitionOreId=null;
            e.lowTempTransitionOreMassConversion=e.highTempTransitionOreMassConversion=0f;
            e.tags=new[]{"Slippery"};
            // The melt point belongs to Raffinate, not the original extract.
            e.highTemp=273.15f+RaffinateFreezeC;e.highTempTransitionTarget=ExtractOrder.Spent;
        }
    }
}
