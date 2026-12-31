using System.Collections.Generic;
using HarmonyLib;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(GameUtil),nameof(GameUtil.CollectSignificantMaterialPropertyDescriptors))]
    internal static class BlastMaterialProperty
    {
        static void Postfix(Element element,List<Descriptor> results)
        {
            if(ElementLoader.elementTable==null)return;
            var obsidian=ElementLoader.FindElementByHash(SimHashes.Obsidian);
            if(obsidian!=null)Append(element,results,obsidian.hardness);
        }

        internal static void Append(Element element,List<Descriptor> results,int threshold)
        {
            if(!BlastWorld.ResistsBlast(element,threshold))return;
            var item=default(Descriptor);
            item.SetupDescriptor(Pick("防爆性","Blast Resistance"),Pick(
                "用作建筑主材时，建筑能抵御 TNT 爆炸和苦力怕史莱姆自爆。容器内的 TNT 仍可能被引爆。",
                "As a primary building material, this protects the building from TNT and Creeper Slime blasts. Stored TNT can still detonate."));
            item.IncreaseIndent();
            results.Add(item);
        }
    }
}
