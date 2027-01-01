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
        static readonly Material[] All=AddWines(AddExtraction(new Material[]{
            new Material(Seawater.Sea,"含硫海水","Sulfurous Seawater","加热至 112 ℃ 可分离出污染水、硫和工业污泥。无法自然沉降，沉降桶每处理 100 kg 海水需要 1 kg 絮凝剂。","Separates into Polluted Water, Sulfur and Industrial Sludge at 112 °C. Does not settle naturally. A Settling Tank requires 1 kg of Flocculant per 100 kg of seawater.","sulfur_seawater",146,146,48),
            new Material(Seawater.Sludge,"工业污泥","Industrial Sludge","分离含硫海水、处理萃余液或植物混合液时产生的可堆肥物。精华萃取液和原浆过热也会留下污泥。可堆肥制泥土，或送入碎石机回收钾盐和黏土。","Compostable waste from Sulfurous Seawater, Raffinate and Plant Blend. Overheating Essence Extract or Slurry also leaves sludge. Compost it for Dirt or crush it to recover Potash and Clay.","industrial_sludge",105,96,71),
            new Material(Soil,"凝胶土","Gel Soil","夹杂污浊凝胶的湿谷泥土。可在泥浆分离器中分离。","Soil containing Dirty Gel. Process in a Sludge Press.","gelsoil",135,112,78),
            new Material(Dirty,"污浊凝胶","Dirty Gel","从凝胶土分离出的黏稠液体。在基础化学调配台将 40 kg 污浊凝胶与 60 kg 清水混合，可制成 100 kg 稀释凝胶液。","A thick liquid separated from Gel Soil. Mix 40 kg of Dirty Gel with 60 kg of Water at the Basic Chemical Station to make 100 kg of Diluted Gel.","dirtygel",24,107,97),
            new Material(WetIds.Diluted,"稀释凝胶液","Diluted Gel","在沉降桶中静置，可分离成初级营养液与凝胶底泥。","Settles into Basic Nutrient Solution and Gel Sediment.","dilutedgel",83,171,162),
            new Material(WetIds.Nutrient,"初级营养液","Basic Nutrient Solution","可直接灌溉泡泡莓，也可蒸馏浓缩。","Irrigates Bubbleberries or feeds a Distiller.","basicnutrient",145,243,215),
            new Material(WetIds.AlcoholGel,"醇基稀释凝胶液","Ethanol-Diluted Gel","以乙醇配制。在沉降桶选择醇基，分离出醇基营养液和凝胶底泥。","Set a Settling Tank to Ethanol to separate this mixture into Ethanol Nutrient Solution and Gel Sediment.","dilutedgel",130,146,217),
            new Material(WetIds.AlcoholFeed,"醇基营养液","Ethanol Nutrient Solution","用于低温蒸馏，回收乙醇。不能直接灌溉泡泡莓。","Distill at a lower temperature to recover Ethanol. Unsuitable for irrigating Bubbleberries.","basicnutrient",172,174,255),
            new Material(WetIds.Rich,"浓缩营养液","Concentrated Nutrient Solution","供晶床培育结晶。单格达到 35%（423.5 kg）时，泡泡史莱姆可在此泡澡。作物无法直接使用。","Feeds crystal beds. Bubble Slimes can bathe in a tile at least 35% full (423.5 kg). Unsuitable for crop irrigation.","concentratednutrient",45,189,170),
            new Material(BrewingGoods.Berry,"泡泡莓果浆","Bubbleberry Pulp","泡泡莓加等重清水榨出的果浆。可酿造泡泡莓气泡酒和莓柠果酒。","Pressed with an equal mass of Water for Sparkling Bubbleberry and Berry Lemon Wine.","item_berrypulp",181,67,125),
            new Material(BrewingGoods.Lemon,"柠檬果浆","Lemon Pulp","去皮柠檬加等重清水榨出的果浆。可酿造柠檬轻酿和莓柠果酒。","Peeled Lemons pressed with an equal mass of Water for Light Lemon Wine and Berry Lemon Wine.","item_lemonpulp",247,173,53),
            new Material(BrewingGoods.CoconutJuice,"椰汁","Coconut Juice","在厨房备料台将椰肉与等重清水搅打，得到乳白色的椰汁。加入蔗糖和活性酵母可酿成鲜椰酒。","Blend Coconut Meat with an equal mass of Water at a Kitchen Prep Table. Add Sucrose and Active Yeast for Young Coconut Wine.","item_coconutjuice",181,228,208),
            new Material(PlantBlend.Id,"植物混合液","Plant Blend","柠檬皮与植物纤维加清水粉碎制成。在沉降桶中静置 300 秒，分离为 25% 植物精油、60% 污染水和 15% 凝胶底泥。冻结或沸腾会失去精油。","Pulverized Lemon Peel, Plant Fiber and Water. Settles in 300 s in a Settling Tank into 25% Plant Oil, 60% Polluted Water and 15% Gel Sediment. Freezing or boiling destroys the oil.","dilutedgel",144,172,57),
            new Material(BrewingGoods.Wort,"麦汁","Wort","冰霜小麦谷粒加等重清水搅打制成。加入活性酵母即可酿造冰霜麦啤。","Sleet Wheat Grain blended with an equal mass of Water. Add Active Yeast to brew Sleet Wheat Ale.","item_wort",192,107,42),
            Solution(1,65,177,155), Solution(2,142,116,201), Solution(3,229,169,71),
            Slurry(1,"活性","active",78,208,177),
            Slurry(2,"活性和聚合","active and polymer",164,133,223),
            Slurry(3,"活性、聚合和奇异","active, polymer and exotic",238,155,76)
        }));
        static Material Slurry(int tier,string zh,string en,byte r,byte g,byte b)
        {
            string grade=ValeGoods.Tiers[tier-1];
            return new Material(CoreProcessing.Slurry(tier),grade+"级史莱姆精华原浆","Slime Essence Slurry "+grade,
                "可分馏出"+zh+"成分。各层温度和上行流量决定实际产量。冻融后保留等级，过热分解后无法回收。",
                "Can yield "+en+" fractions. Actual yields depend on each layer's temperature and upward flow. Thawing preserves the tier. Overheating destroys the slurry.",
                "slurry_"+tier,r,g,b);
        }
        static Material Solution(int i,byte r,byte g,byte b)
        {
            string tier=ValeGoods.Tiers[i-1];
            return new Material(CoreProcessing.Solution(i),tier+"级核心溶液","Core Solution "+tier,
                "由同级核心粉末与清水调配，可供萃取。冻结或沸腾可回收同级粉末。","Core Powder dissolved in Water for extraction. Freezing or boiling recovers powder of the same grade.",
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
            PhaseSolids.Register(table,tags);
            RegisterIce(table,tags);
            SolventCategory.Register();
            RegisterWineTag();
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
            PhaseSolids.AddSolids(entries);
            AddIce(entries);
            SolventCategory.Apply(entries);
        }
    }
}
