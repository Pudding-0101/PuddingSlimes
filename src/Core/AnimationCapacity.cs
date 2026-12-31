using System;
using HarmonyLib;

namespace Pudding.Slimes
{
    // ANIM v5 already declares these sizes. The game reads them but grows its
    // lists by doubling. Only reserve an empty group, never resize a shared
    // non-empty list for each subsequent bank.
    [HarmonyPatch(typeof(KGlobalAnimParser),"ParseAnimData")]
    internal static class AnimationCapacity
    {
        internal static bool Sizes(byte[] bytes,int start,out int elements,out int frames,out int clips)
        {
            elements=frames=clips=0;
            if(bytes==null || start<0 || start>bytes.Length-20 ||
               BitConverter.ToUInt32(bytes,start)!=0x4d494e41u || BitConverter.ToInt32(bytes,start+4)!=5)return false;
            elements=BitConverter.ToInt32(bytes,start+8);
            frames=BitConverter.ToInt32(bytes,start+12);
            clips=BitConverter.ToInt32(bytes,start+16);
            return elements>0 && frames>0 && clips>0 && clips<=frames &&
                60L*elements+20L*frames+16L*clips<=bytes.Length-start-20;
        }
        static void Prefix(KBatchGroupData __0,FastReader __2,KAnimFileData __3)
        {
            if(__3.name==null || !__3.name.StartsWith("pudding_",StringComparison.OrdinalIgnoreCase) ||
               __0.frameElements.Count!=0 ||
               !Sizes(__2.RawBytes(),__2.Position,out int elements,out int frames,out int clips))return;
            if(__0.frameElements.Capacity<elements)__0.frameElements.Capacity=elements;
            if(__0.animFrames.Count==0 && __0.animFrames.Capacity<frames)__0.animFrames.Capacity=frames;
            if(__0.anims.Count==0 && __0.anims.Capacity<clips)__0.anims.Capacity=clips;
        }
    }
}
