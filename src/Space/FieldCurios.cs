using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // These use native artifact storage, collection, analysis and pedestals. Register
    // them outside ArtifactConfig.CreatePrefabs so they never enter its global lists.
    internal sealed class FieldCurio
    {
        internal const int First=103;
        internal readonly string field,id,bank,slug,zh,en,storyZh,storyEn;
        internal readonly int sale,credits,tier;
        internal readonly SimHashes material;
        internal string Name=>Pick(zh,en);
        FieldCurio(int index,string fieldKey,string item,string cn,string english,int value,int quality,
            SimHashes mat,string story,string description)
        {
            sale=First+index;
            field=SlimeField.Prefix+"Pudding"+fieldKey+"Field";
            slug="pudding_"+item;
            id="artifact_"+slug;
            bank="pudding_item_"+item;
            zh=cn;en=english;credits=value;tier=quality;material=mat;storyZh=story;storyEn=description;
        }
        internal static readonly FieldCurio[] All={
            new FieldCurio(0,"Gels","slime_figurine","史莱姆手办","Slime Figurine",360,1,SimHashes.Polypropylene,
                "底座上有一道小小的弧线。设计师连它起跳前压扁自己的样子都记得。",
                "A tiny arc on the base marks how far this little Slime flattened itself before jumping."),
            new FieldCurio(1,"Glow","crystal_goblet","水晶雕花酒杯","Engraved Crystal Goblet",480,2,SimHashes.Glass,
                "迎着光转动杯身，刻在水晶里的叶脉会一片接一片地亮起来。",
                "Turn it toward the light and the veins of the engraved leaves shine one by one."),
            new FieldCurio(2,"Melt","royal_jewel","皇家凝胶珠宝","Royal Gel Pendant",800,4,SimHashes.Gold,
                "金丝兜住一滴凝胶。无论把吊坠翻向哪边，里面那顶小皇冠总能浮正。",
                "Gold filigree holds a drop of Gel. Turn the pendant upside down and its tiny crown rights itself."),
            new FieldCurio(3,"Titanium","reserve_case","珍品葡萄酒礼盒","Vintage Wine Gift Box",600,3,SimHashes.Aluminum,
                "酒庄早已停业，礼盒上的封蜡却完好如初。保持原封才有收藏价值。",
                "The winery closed long ago. Its wax seal is still intact, and collectors prefer to keep it that way.")
        };
        internal static FieldCurio Sale(int key)=>key>=First && key<First+All.Length?All[key-First]:null;
        internal static FieldCurio ForField(string prefab)
        {
            foreach(var item in All)if(item.field==prefab)return item;
            return null;
        }
        internal static bool Mixed(string prefab)=>prefab==SlimeField.Mixed.Prefab;
        // The game serializes numHarvests on each POI and increments it AFTER spawning.
        // Never roll on opening a panel, arriving, mining or loading a save.
        internal static FieldCurio Select(string prefab,int spawned,int seed)
        {
            if(spawned<0)return null;
            if(Mixed(prefab)){
                // One separate, reproducible draw per artifact refresh. Repeats are allowed.
                // Scatter consecutive counter values before choosing the two-bit index.
                unchecked{
                    uint draw=(uint)seed+((uint)spawned+1u)*0x9e3779b9u;
                    draw=(draw^(draw>>16))*0x7feb352du;
                    draw=(draw^(draw>>15))*0x846ca68bu;
                    return All[(draw^(draw>>16))&3u];
                }
            }
            return spawned%3==0?ForField(prefab):null;
        }
        internal static string Hint(SlimeField f)
        {
            if(Mixed(f.Prefab))return Pick(
                " 备好工艺品运输舱。每次工艺品刷新时，从史莱姆手办、水晶雕花酒杯、皇家凝胶珠宝、珍品葡萄酒礼盒中等概率随机出现一件，可能重复。",
                " Bring an Artifact Transport Module. Each artifact refresh yields one of four equally likely collectibles. The Slime Figurine, Engraved Crystal Goblet, Royal Gel Pendant and Vintage Wine Gift Box can each appear more than once.");
            var item=ForField(f.Prefab);
            return item==null?"":SlimeText.Fmt(
                " 用工艺品运输舱带回{0}，每件可卖 {1} 贸易点。首轮出现，此后每三轮出现一次。",
                " Bring an Artifact Transport Module for the {0} ({1} credits). It appears first, then every third artifact.",item.Name,item.credits);
        }
        internal static void AddItems(List<GameObject> items)
        {
            foreach(var item in All){
                if(!Assets.TryGetAnim(item.bank+"_kanim",out var art) || art==null)continue;
                var tier=item.tier==1?TUNING.DECOR.SPACEARTIFACT.TIER1:item.tier==2?TUNING.DECOR.SPACEARTIFACT.TIER2:
                    item.tier==3?TUNING.DECOR.SPACEARTIFACT.TIER3:TUNING.DECOR.SPACEARTIFACT.TIER4;
                string source="";
                foreach(var f in SlimeField.Home)if(item.field==f.Prefab)source=Pick(f.cn,f.en);
                string desc=Pick(item.storyZh,item.storyEn)+SlimeText.Fmt("\n仅在{0}或史莱姆综合矿带中发现。可展示，或在无限贸易站的「藏品」中出售，每件 {1} 贸易点。",
                                                                "\nFound only in the {0} or Mixed Slime Ore Field. Display it or sell it under Collectibles for {1} credits.",source,item.credits);
                var go=ArtifactConfig.CreateArtifact(item.slug,item.Name,desc,"idle_curio","ui",tier,
                    DlcManager.EXPANSION1,null,item.bank+"_kanim",null,item.material,ArtifactType.Space);
                if(go!=null)items.Add(go);
            }
        }
    }

    [HarmonyPatch(typeof(ArtifactPOIStates.Instance),nameof(ArtifactPOIStates.Instance.PickNewArtifactToHarvest))]
    internal static class FieldCurioSelection
    {
        static bool Prefix(ArtifactPOIStates.Instance __instance,int ___numHarvests,ref string __result)
        {
            // Respect existing or explicitly assigned cargo. Never replace an item in the hex inventory.
            if(__instance==null || !string.IsNullOrEmpty(__instance.artifactToHarvest))return true;
            string field=__instance.gameObject.PrefabID().Name;
            if(!FieldCurio.Mixed(field) && FieldCurio.ForField(field)==null)return true;
            if(___numHarvests==0 && __instance.configuration!=null &&
                !string.IsNullOrEmpty(__instance.configuration.GetArtifactID()))return true;
            var loader=SaveLoader.Instance;
            int seed=loader!=null && loader.clusterDetailSave!=null?loader.clusterDetailSave.globalWorldSeed:0;
            var chosen=FieldCurio.Select(field,___numHarvests,seed);
            if(chosen==null || Assets.TryGetPrefab(chosen.id)==null)return true;
            __result=chosen.id;
            return false;
        }
    }
}
