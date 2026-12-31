using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // AccessControl saves the numeric model ID, so these must survive reloads
    // and changes to DLC, prefab iteration order and the number of units.
    [HarmonyPatch(typeof(GridRestrictionSerializer),"OnPrefabInit")]
    internal static class BionicDoorModels
    {
        private static readonly int[] ids=new int[BionicRules.MaxTier];
        internal static int RobotId {get;private set;}
        internal static int Id(int tier)=>ids[tier-1];
        internal static Tag Model(int i)=>BionicParts.Frames[i];

        static void Postfix(GridRestrictionSerializer __instance,
            List<KeyValuePair<Tag,int>> ___tagToId,ref Tag[] ___robotTypeTags)
        {
            RobotId=__instance.GetTagId(GameTags.Robot);
            var models=new List<Tag>(___robotTypeTags);
            for(int i=0;i<ids.Length;i++){
                Tag tag=Model(i);
                int key=-0x50554401-i;
                ids[i]=0;
                bool collision=false;
                foreach(var pair in ___tagToId){
                    if(pair.Key==tag){ids[i]=pair.Value;break;}
                    if(pair.Value==key)collision=true;
                }
                if(ids[i]==0){
                    if(collision){
                        Debug.LogWarning("[PuddingSlimes] Door ID in use, skipping "+tag.Name);
                        continue;
                    }
                    ___tagToId.Add(new KeyValuePair<Tag,int>(tag,key));
                    ids[i]=key;
                }
                if(!models.Contains(tag))models.Add(tag);
            }
            ___robotTypeTags=models.ToArray();
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(AccessControlSideScreen),"PopulateRows")]
    internal static class BionicDoorRows
    {
        // Use the stock row pool and its default/custom toggles, click handlers and save path.
        private static readonly System.Reflection.MethodInfo row=AccessTools.Method(typeof(AccessControlSideScreen),"ConfigureRow",new[]{typeof(object)});
        static void Postfix(AccessControlSideScreen __instance,Door ___doorTarget,Dictionary<Tag,GameObject> ___robotRows)
        {
            if(___doorTarget==null || row==null)return;
            for(int i=0;i<BionicRules.MaxTier;i++){
                Tag tag=BionicDoorModels.Model(i);
                if(BionicDoorModels.Id(i+1)==0 || ___robotRows.ContainsKey(tag))continue;
                row.Invoke(__instance,new object[]{tag});
            }
        }
    }
}
