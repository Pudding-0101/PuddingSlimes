using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Database;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // Presentation belongs to a colony's currently selected card. Do not
    // write the masked text or the victory flag back to the shared database.
    internal static class SlimeAchievements
    {
        internal static string Unknown => SlimeText.Pick("？","?");
        internal const string QuestionIcon="PuddingUnknownGoal";
        internal const string ModBadge="PuddingModBadge";
        internal sealed class Card
        {
            internal readonly bool Major, Secret;
            internal readonly Func<bool> Pending;
            internal Card(bool major,bool secret=false,Func<bool> pending=null)
            {Major=major;Secret=secret;Pending=pending;}
        }
        // Future achievements opt in by their exact ID. Leave other mods alone.
        internal static readonly Dictionary<string,Card> Cards=new Dictionary<string,Card>
        {
            {FamilyAchievement.Id,new Card(major:true,secret:true,pending:()=>FamilyAchievement.Playing)}
        };
        internal static bool UseLargeCard(ColonyAchievement goal) =>
            goal.isVictoryCondition || (Cards.TryGetValue(goal.Id,out var card) && card.Major);

        internal static bool Completed(string id,Card card,RetiredColonyData data,string[] newly,
            RetiredColonyData[] history)
        {
            bool Contains(string[] list)=>list!=null && Array.IndexOf(list,id)>=0;
            var save=SaveGame.Instance;
            if(save!=null)
            {
                // Old saves could already mark success on the first frame.
                if(card.Pending!=null && card.Pending()) return false;
                var tracker=save.ColonyAchievementTracker;
                if(tracker!=null && tracker.achievements.TryGetValue(id,out var state))
                    return state.success || Contains(newly);
                return Contains(newly) || (data!=null && Contains(data.achievements));
            }
            if(Contains(newly)) return true;
            if(data!=null) return Contains(data.achievements);
            if(history!=null)
                foreach(var colony in history)
                    if(colony!=null && Contains(colony.achievements)) return true;
            return false;
        }

        internal static void SetCard(GameObject row,ColonyAchievement goal,bool reveal,bool showReceipt)
        {
            var refs=row.GetComponent<HierarchyReferences>();
            refs.GetReference<LocText>("nameLabel").SetText(reveal ? goal.Name : Unknown);
            var detail=showReceipt ? ClusterReceipt.Caption : goal.description;
            refs.GetReference<LocText>("descriptionLabel").SetText(reveal ? detail : Unknown);
            var icon=refs.GetReference<Image>("icon");
            icon.sprite=reveal ? Assets.GetSprite(goal.icon) : StationIcons.Get(QuestionIcon);
            icon.enabled=icon.sprite!=null;
            var corner=refs.GetReference<KImage>("dlc_overlay");
            // Both prefabs fit a square sprite into the top right of their own overlay.
            corner.sprite=StationIcons.Get(ModBadge);
            corner.color=Color.white;
            corner.preserveAspect=true;
            corner.raycastTarget=false;
            corner.gameObject.SetActive(corner.sprite!=null);
        }
    }

    // Only the list's prefab selection and sibling order read this replacement.
    // A true victory condition would launch a new endgame and affect the telepad.
    [HarmonyPatch(typeof(RetiredColonyInfoScreen),"PopulateAchievements")]
    internal static class SlimeAchievementSize
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var flag=AccessTools.Field(typeof(ColonyAchievement),nameof(ColonyAchievement.isVictoryCondition));
            var useLarge=AccessTools.Method(typeof(SlimeAchievements),nameof(SlimeAchievements.UseLargeCard));
            foreach(var op in instructions)
            {
                if(op.opcode==OpCodes.Ldfld && flag.Equals(op.operand))
                {
                    op.opcode=OpCodes.Call;
                    op.operand=useLarge;
                }
                yield return op;
            }
        }
    }

    [HarmonyPatch(typeof(RetiredColonyInfoScreen),"UpdateAchievementData")]
    internal static class SlimeAchievementDisplay
    {
        static void Prefix(RetiredColonyInfoScreen __instance,Dictionary<string,GameObject> ___achievementEntries,
            RetiredColonyData data,string[] newlyAchieved)
        {
            foreach(var e in SlimeAchievements.Cards)
            {
                if(!___achievementEntries.TryGetValue(e.Key,out var row) || row==null) continue;
                var goal=Db.Get().ColonyAchievements.TryGet(e.Key);
                if(goal==null) continue;
                bool receipt=e.Key==ClusterReceipt.Id;
                bool completed=(e.Value.Secret || receipt) &&
                    SlimeAchievements.Completed(e.Key,e.Value,data,newlyAchieved,__instance.retiredColonyData);
                SlimeAchievements.SetCard(row,goal,!e.Value.Secret || completed,receipt && completed);
            }
        }
    }

    [HarmonyPatch(typeof(AchievementWidget),"ConfigureToolTip")]
    internal static class SlimeAchievementTooltip
    {
        static void Postfix(AchievementWidget __instance,ToolTip tooltip)
        {
            var refs=__instance.GetComponent<HierarchyReferences>();
            var corner=refs?.GetReference<KImage>("dlc_overlay");
            if(corner==null || corner.sprite==null || corner.sprite.name!=SlimeAchievements.ModBadge) return;
            // Some large-card layouts only show the title until expanded.
            var description=refs.GetReference<LocText>("descriptionLabel");
            if(!description.isActiveAndEnabled) tooltip.AddMultiStringTooltip(description.text,null);
            tooltip.AddMultiStringTooltip(SlimeText.Pick("史莱姆 MOD 成就","slime · Mod Achievement"),null);
        }
    }

    [HarmonyPatch(typeof(RetiredColonyInfoScreen),"FilterAchievements")]
    internal static class SlimeAchievementSearch
    {
        static void Postfix(string search,Dictionary<string,GameObject> ___achievementEntries)
        {
            if(string.IsNullOrEmpty(search)) return;
            foreach(var e in SlimeAchievements.Cards)
            {
                if(!e.Value.Secret || !___achievementEntries.TryGetValue(e.Key,out var row) || row==null) continue;
                var label=row.GetComponent<HierarchyReferences>().GetReference<LocText>("nameLabel");
                if(label.text==SlimeAchievements.Unknown)
                    row.SetActive(search=="?" || search=="？");
            }
        }
    }
}
