using System;
using static Pudding.Slimes.Chemistry.ValeSoil;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeMatter
    {
        internal const string Dirty="PuddingDirtyGel";
        // Null means no map replacement or unapproved heat transition.
        internal static float? EvaporationK {get;set;}
        internal static float? ConcentrateFraction {get;set;}
        static partial void Configure();
        static ValeMatter(){Configure();}

        struct Material
        {
            internal readonly string Id,Zh,En,Info,Description,Bank,IconSymbol;
            internal readonly Color32 Color;
            internal Material(string id,string zh,string en,string info,string desc,string bank,byte r,byte g,byte b,int quality=0)
            {
                IconSymbol=quality==0?"ui":"ui_q"+quality;
                Id=id; Zh=zh; En=en; Info=info; Description=desc; Bank="pudding_"+bank+"_kanim";
                Color=new Color32(r,g,b,255);
            }
            internal string Key => "STRINGS.ELEMENTS."+Id.ToUpperInvariant()+".";
            internal SimHashes Hash => (SimHashes)global::Hash.SDBMLower(Id);
            internal SimHashes Base => Id==Soil || Id==Seawater.Sludge?SimHashes.Dirt:SimHashes.Water;
        }
        static readonly Material[] All=AddExtraction(new Material[]{
            new Material(Seawater.Sea,"含硫海水","Sulfurous Seawater","无法自然沉降。沉降桶每处理 100 kg 含硫海水需要 1 kg 絮凝剂。","Does not settle naturally. A Settling Tank requires 1 kg of Flocculant per 100 kg of Sulfurous Seawater.","sulfur_seawater",146,146,48),
            new Material(Seawater.Sludge,"工业污泥","Industrial Sludge","分离含硫海水时沉积的工业废物。","Industrial waste left behind when separating Sulfurous Seawater.","industrial_sludge",105,96,71),
            new Material(Soil,"凝胶土","Gel Soil","夹杂污浊凝胶的湿谷泥土。可在泥浆分离器中分离。","Soil containing Dirty Gel. Process in a Sludge Press.","gelsoil",135,112,78),
            new Material(Dirty,"污浊凝胶","Dirty Gel","从凝胶土分离出的黏稠液体。在基础化学调配台将 40 kg 污浊凝胶与 60 kg 清水混合，可制成 100 kg 稀释凝胶液。","A thick liquid separated from Gel Soil. Mix 40 kg of Dirty Gel with 60 kg of Water at the Basic Chemical Station to make 100 kg of Diluted Gel.","dirtygel",24,107,97),
            new Material(WetIds.Diluted,"稀释凝胶液","Diluted Gel","在沉降桶中静置，可分离成初级营养液与凝胶底泥。","Settles into Basic Nutrient Solution and Gel Sediment.","dilutedgel",83,171,162),
            new Material(WetIds.Nutrient,"初级营养液","Basic Nutrient Solution","可直接灌溉泡泡莓，也可蒸馏浓缩。","Irrigates Bubbleberries or feeds a Distiller.","basicnutrient",145,243,215),
            new Material(WetIds.AlcoholGel,"醇基稀释凝胶液","Ethanol-Diluted Gel","以乙醇配制。在沉降桶选择醇基，分离出醇基营养液和凝胶底泥。","Set a Settling Tank to Ethanol to separate this mixture into Ethanol Nutrient Solution and Gel Sediment.","dilutedgel",130,146,217),
            new Material(WetIds.AlcoholFeed,"醇基营养液","Ethanol Nutrient Solution","用于低温蒸馏，回收乙醇。不能直接灌溉泡泡莓。","Distill at a lower temperature to recover Ethanol. Unsuitable for irrigating Bubbleberries.","basicnutrient",172,174,255),
            new Material(WetIds.Rich,"浓缩营养液","Concentrated Nutrient Solution","供晶床培育结晶。作物无法直接使用。","Feeds crystal beds. Unsuitable for crop irrigation.","concentratednutrient",45,189,170),
            Solution(1,65,177,155), Solution(2,142,116,201), Solution(3,229,169,71),
            Slurry(1,"活性","active",78,208,177),
            Slurry(2,"活性和聚合","active and polymer",164,133,223),
            Slurry(3,"活性、聚合和奇异","active, polymer and exotic",238,155,76)
        });
        static Material Slurry(int tier,string zh,string en,byte r,byte g,byte b)
        {
            string grade=ValeGoods.Tiers[tier-1];
            return new Material(CoreProcessing.Slurry(tier),grade+"级史莱姆精华原浆","Slime Essence Slurry "+grade,
                "可分馏出"+zh+"成分。各层温度和上行流量决定实际产量。",
                "Can yield "+en+" fractions. Actual yields depend on each layer's temperature and upward flow.",
                "slurry_"+tier,r,g,b);
        }
        static Material Solution(int i,byte r,byte g,byte b)
        {
            string tier=ValeGoods.Tiers[i-1];
            return new Material(CoreProcessing.Solution(i),tier+"级核心溶液","Core Solution "+tier,
                "由同级核心粉末与清水调配，可供萃取。","A solution of Core Powder in Water, ready for extraction.",
                "coresolution_"+i,r,g,b);
        }
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            foreach(var m in All)
            {
                string title=Pick(m.Zh,m.En);
                Strings.Add(m.Key+"NAME",title);
                Strings.Add(m.Key+"DESC",Pick(m.Info,m.Description));
                tags[m.Hash]=TagManager.Create(m.Id,title);
                if(table.GetSubstance(m.Hash)!=null)continue;
                var src=table.GetSubstance(m.Base);
                table.GetList().Add(ModUtil.CreateSubstance(m.Id,m.Base==SimHashes.Dirt?Element.State.Solid:Element.State.Liquid,
                    src.anim,src.material,m.Color,m.Color,m.Color));
            }
            RegisterIce(table,tags);
            SolventCategory.Register();
        }
        internal static Sprite Icon(SimHashes id,bool centered)
        {
            foreach(var m in All)
                if(m.Hash==id && m.Id!=Soil && Assets.TryGetAnim(m.Bank,out var bank) && bank!=null)
                    return Def.GetUISpriteFromMultiObjectAnim(bank,m.IconSymbol,centered);
            return null;
        }
        internal static void Entries(List<ElementEntry> entries)
        {
            var clone=AccessTools.Method(typeof(object),"MemberwiseClone");
            foreach(var m in All)
            {
                if(entries.Exists(x=>x.elementId==m.Id))continue;
                // Native transport properties only. Never inherit vanilla conversion,
                // crush, drinking-water, irrigation or automatic mud-press recipes.
                var original=entries.Find(x=>x.elementId==m.Base.ToString());
                if(original==null)continue;
                var e=(ElementEntry)clone.Invoke(original,null);
                e.elementId=m.Id;e.localizationID=m.Key+"NAME";e.description=m.Key+"DESC";e.dlcId="";
                e.tags=Array.Empty<string>();e.composition=null;e.convertId=null;e.refinedMetalTarget=null;
                e.highTemp=e.lowTemp=null;e.highTempTransitionTarget=e.lowTempTransitionTarget=null;
                e.lowTempTransitionOreId=e.highTempTransitionOreId=null;
                e.highTempTransitionOreMassConversion=e.lowTempTransitionOreMassConversion=0f;
                if(m.Id==WetIds.Nutrient && EvaporationK is float temp && temp>368.15f && temp<float.MaxValue &&
                    ConcentrateFraction is float rich && rich>0 && rich<1)
                {
                    e.highTemp=temp;e.highTempTransitionTarget="Steam";
                    e.highTempTransitionOreId=WetIds.Rich;e.highTempTransitionOreMassConversion=rich;
                }
                if(m.Id.StartsWith("PuddingRichExtract",StringComparison.Ordinal) &&
                    (!ExtractOrder.Find(m.Hash,out var assay) || !assay.Representative))
                    e.tags=new[]{"HideFromSpawnTool","HideFromCodex"};
                ApplyPhysics(e);
                entries.Add(e);
            }
            AddIce(entries);
            SolventCategory.Apply(entries);
        }
    }
}
