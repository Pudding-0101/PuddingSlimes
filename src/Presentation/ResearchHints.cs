using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // ResearchEntry.SetTech fills the tooltip immediately before ResearchEntryIcon.Setup.
    // Change only this view. Building effects, search terms and the Codex keep the details.
    [HarmonyPatch(typeof(ResearchEntry), nameof(ResearchEntry.SetTech))]
    internal static class ResearchHints
    {
        internal static string Summary(string id)
        {
            switch(id)
            {
                case WetIds.Mix: return Pick("调制稀释凝胶液和絮凝剂。","Makes Diluted Gel and Flocculant.");
                case WetIds.Settle: return Pick("将稀释凝胶液分离成初级营养液和底泥。\n\n也可处理含硫海水和植物混合液。",
                    "Separates Diluted Gel into Basic Nutrient Solution and sediment.\n\nAlso processes Sulfurous Seawater and Plant Blend.");
                case WetIds.Distill: return Pick("浓缩营养液，或从精华萃取液中提取原浆。\n\n冷凝并回收溶剂。",
                    "Concentrates Nutrient Solution or refines Essence Extract into Essence Slurry.\n\nCondenses and recovers the solvent.");
                case PulseReactorConfig.ID: return Pick("用 TNT 培养苦力怕晶体，\n或用满-生物电池冶炼中子合金。",
                    "Use TNT to culture Creeper Crystals or\ncharged Bio Batteries to forge Neutron Alloy.");

                case AlgaeReactorConfig.ID: return Pick("使用藻类和泡沫凝胶制取氧气或氮气。","Use Algae and Foam Gel to make Oxygen or Nitrogen.");
                case AdvancedFarmConfig.ID: return Pick("在温室制作高级微肥，生长加成翻倍。","Makes advanced micronutrients in a Greenhouse for twice the usual growth bonus.");
                case WetIds.Reactor: return Pick("合成氨或尿素。\n\n合成氨需要冷却液。",
                    "Produces ammonia or Urea.\n\nAmmonia synthesis requires coolant.");
                case TrialFacilities.Extractor: return Pick("用溶剂从核心溶液中萃取精华。\n\n加入结晶可提高萃取率。",
                    "Extracts essence from Core Solution using a solvent.\n\nCrystals increase the yield.");
                case AdvancedMix.Id: return Pick("加快基础化学调配。\n\n还可制作肥料和助焊剂。",
                    "Speeds up basic chemical mixing.\n\nAlso makes Fertilizer and Soldering Flux.");
                case TrialFacilities.Bed: return Pick("用史莱姆凝胶和浓缩营养液培育史莱姆结晶。",
                    "Grows Slime Crystals from Slime Gel and Concentrated Nutrient Solution.");
                case TrialFacilities.Royal: return Pick("以彩虹核心为晶种，培育皇家结晶。","Grows Royal Crystals from a Rainbow Core.");
                case PrepTableConfig.ID: return Pick("切配水果、榨汁并调制果饮。","Prepares fruit, extracts juice and makes fruit drinks.");
                case KegConfig.ID: return Pick("用活性酵母将果浆、椰汁或麦汁酿成酒。","Ferments fruit pulp, coconut juice or wort with Active Yeast.");
                case CaskConfig.ID: return Pick("储存酿好的酒。\n\n封桶陈化后可获得珍品窖藏。","Stores finished drinks.\n\nSeal the cask to age them into Cellar Reserve.");
                case TavernConfig.ID: return Pick("供复制人在休息时一起喝酒，提高士气。","Lets Duplicants share a drink during downtime to boost Morale.");
                case TradeStationConfig.ID: return Pick("与其他殖民地买卖物资，或以物易物。","Buys, sells and barters goods with other colonies.");
                case BionicParts.Bench: return Pick("制作生物芯片和空-生物电池。","Makes Biochips and Bio-Batteries.");
                case BionicParts.Assembly: return Pick("组装不同等级的仿生史莱姆。","Assembles Bionic Slimes of different tiers.");
                case BionicChargerConfig.ID: return Pick("为仿生史莱姆充电。\n\n收纳它们带回的物品。","Recharges Bionic Slimes.\n\nStores the items they bring back.");
                case BlastGeneratorConfig.ID: return Pick("收能范围 3×3 格，功率 2 kW。\n大量 TNT 同格引爆时最多扩至 11×11 格。","Generates 2 kW. Base area 3×3, up to 11×11 for TNT.");
                case RoyalBlastGeneratorConfig.ID: return Pick("双倍收能，范围 5×5 格，功率 8 kW。\n大量 TNT 同格引爆时最多扩至 13×13 格。","Generates 8 kW and collects double energy. Base area 5×5, up to 13×13 for TNT.");
                case SuperGrid.WireId: return Pick("可穿墙，额定负载 100 kW。\n无装饰度惩罚。","Carries 100 kW through walls.\nNo Decor penalty.");
                case SuperGrid.BridgeId: return Pick("跨越另一条电线，额定负载 100 kW。","Crosses another wire without connecting. Rated for 100 kW.");
                case SuperGrid.TransformerId: return Pick("输出上限可调，最高 100 kW。","Adjust the output limit up to 100 kW.");
                case TntDispenserConfig.ID: return Pick("接收绿色信号，水平发射 TNT。","Launches TNT horizontally on a rising signal.");
                case BigButtonConfig.ID: return Pick("成年闪电史莱姆在白天踩踏发电。","Adult Lightning Slimes step on it to generate Power during the day.");
                case LightningRodConfig.ID: return Pick("储存闪电史莱姆的电荷。\n顶部储满输出绿色，底部红转绿放电。","Stores charges from Lightning Slimes.\nTop output turns green when full. Bottom input discharges on a rising edge.");
                case "PuddingDish": return Pick("将史莱姆核心制成诱变饲料。","Turns Slime Cores into feed that encourages mutations.");
                case "PuddingAdvancedDish": return Pick("更快地制作诱变饲料。\n\n还能复苏化石蛋。","Makes mutation feed faster.\n\nAlso revives fossil eggs.");
                case "PuddingNursery": return Pick("暂停动物蛋和晶体的孵化，保持活性。","Pauses incubation and preserves the viability of eggs and crystals.");
                case StarGateConfig.ID: return Pick("跨星球双向传送复制人和活体小动物。","Transfer Duplicants and living critters between asteroids.");
                case StarFreightConfig.ID: return Pick("通过同频道的轨道、液管和气管双向运输。","Link rails, liquid pipes and gas pipes across asteroids in both directions.");
                case InterstellarPhoneConfig.ID: return Pick("帮助获救的公主联系皇后。","Helps the rescued Princess call the Queen.");
                case ValeRules.Statue: return Pick("雕刻完成后，附近的垂露铃会开花。","Once carved, the sculpture makes nearby Dewbells bloom.");
                case RoyalLabConfig.ID: return Pick("消耗皇家凝胶，进行皇族研究。","Uses Royal Gel to conduct Royal Research.");
                case RoyalKnowledge.Point: return Pick("在史莱姆研究台获得，用于解锁皇族科技。\n帮助公主殿下和母亲团聚，便可得到皇室的赠礼",
                    "Earned at the Slime Research Station to unlock royal technologies.\nHelp the Princess reunite with her mother to receive a gift from the royal family.");
                case "PuddingRoyalAlloy": return Pick("在分子熔炉中冶炼皇家合金。","Forge Royal Alloy in the Molecular Forge.");
            }
            if(id==RocketSpecs.Solid.Id) return Pick("为火箭储存固体货物。","Stores solid cargo aboard a rocket.");
            if(id==RocketSpecs.Liquid.Id) return Pick("为火箭储存液体货物。","Stores liquid cargo aboard a rocket.");
            if(id==RocketSpecs.Gas.Id) return Pick("为火箭储存气体货物。","Stores gaseous cargo aboard a rocket.");
            if(id==RocketSpecs.Orbital.Id) return Pick("从轨道向小行星空投固体物资。","Drops solid supplies onto a planetoid from orbit.");
            if(id==RocketSpecs.Drill.Id) return Pick("消耗钻石，开采太空矿带。","Uses Diamond to mine space deposits.");
            if(id==RocketSpecs.Engine.Id) return Pick("消耗星尘和氧气推动火箭。\n\n飞行时为火箭发电。","Burns Stardust and Oxygen to propel a rocket.\n\nGenerates Power during flight.");
            if(id==RocketSpecs.Habitat.Id) return Pick("为火箭乘员提供更大的生活空间。","Gives the rocket crew more living space.");
            if(id==RocketSpecs.SolidOxygen.Id) return Pick("为火箭储存固态氧化剂。","Stores solid oxidizer for a rocket.");
            if(id==RocketSpecs.Accumulator.Id) return Pick("为火箭电网储存电力。","Stores Power for a rocket's electrical grid.");
            if(id==RocketSpecs.Nosecone.Id) return Pick("封闭火箭顶部，使火箭可以发射。","Caps the top of a rocket for launch.");
            return null;
        }

        // Restore the original sizing when a pooled control switches to a vanilla item.
        private sealed class Sizing
        {
            internal ToolTip.ToolTipSizeSetting mode;
            internal float width;
        }
        private static readonly ConditionalWeakTable<ToolTip,Sizing> Defaults = new ConditionalWeakTable<ToolTip,Sizing>();
        private static void Wrap(ToolTip tip,bool ours)
        {
            if(tip==null)return;
            if(ours)
            {
                Defaults.GetValue(tip,t=>new Sizing{mode=t.SizingSetting,width=t.WrapWidth});
                tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
                tip.WrapWidth=300f;
            }
            else if(Defaults.TryGetValue(tip,out var old))
            {
                tip.SizingSetting=old.mode;
                tip.WrapWidth=old.width;
                Defaults.Remove(tip);
            }
        }

        internal static string ReplaceEffect(string native,string effect,string brief)
        {
            if(string.IsNullOrEmpty(brief) || string.IsNullOrEmpty(native) || string.IsNullOrEmpty(effect))return native;
            int start=native.IndexOf('\n')+1;
            if(start==0 || native.IndexOf(effect,start,StringComparison.Ordinal)!=start)return native;
            // Preserve the localized title and any DLC notice appended by the game.
            return native.Substring(0,start)+brief+native.Substring(start+effect.Length);
        }

        internal static string WithSource(string text)
        {
            if(string.IsNullOrEmpty(text))return text;
            var source=Pick("<color=#FA5296>《史莱姆》</color> 模组内容","<color=#FA5296>Slime</color> mod content");
            return text.Contains(source)?text:text.TrimEnd('\r','\n')+"\n\n"+source;
        }

        internal static void Icon(ResearchEntryIcon icon,string id,bool ours)
        {
            var tip=icon.GetComponent<ToolTip>();
            Wrap(tip,ours);
            if(!ours || tip==null || tip.multiStringCount!=1)return;
            string text=tip.GetMultiString(0);
            string result=ReplaceEffect(text,Db.Get()?.TechItems?.TryGet(id)?.description,Summary(id));
            result=WithSource(result);
            if(result!=text)tip.SetSimpleTooltip(result);
        }

        static void Postfix(Tech __0, LocText ___researchName)
        {
            if(__0==null || ___researchName==null)return;
            Wrap(___researchName.GetComponent<ToolTip>(),Array.IndexOf(RoyalKnowledge.Ids,__0.Id)>=0 ||
                __0.Id==ChemistryResearch.Basic || __0.Id==ChemistryResearch.Brewing || __0.Id==ChemistryResearch.GasSynthesis ||
                __0.Id=="PuddingDistillation" || __0.Id=="PuddingSolventExtraction" ||
                __0.Id=="PuddingAdvancedChemistry" || __0.Id=="PuddingRoyalCrystallization");
        }
    }
}

