using System;
using System.Collections.Generic;
using Database;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [Flags]
    internal enum Milestone { Tame=1, Core=2, Princess=4, Knowledge=8, Dessert=16 }

    internal sealed class SlimeGoal : ColonyAchievementRequirement
    {
        internal readonly Milestone Flag;
        internal readonly string Id, Title, Detail;
        internal SlimeGoal(Milestone flag,string title,string detail)
        {
            Flag=flag;
            Id="PuddingGoal"+flag;
            Title=title;
            Detail=detail;
        }
        public override bool Success() => SaveGame.Instance!=null &&
            SaveGame.Instance.GetComponent<RoyalReunion>()?.HasMilestone(Flag)==true;
        public override string GetProgress(bool complete) => Detail+(complete?" (1/1)":" (0/1)");

        internal static SlimeGoal[] Definitions() => new[]{
            new SlimeGoal(Milestone.Tame,SlimeText.Pick("黏上你了","Stuck on You"),
                SlimeText.Pick("驯服第一只史莱姆。","Tame your first Slime.")),
            new SlimeGoal(Milestone.Core,SlimeText.Pick("心有所属","You Have My Heart"),
                SlimeText.Pick("获得中阶核心或荧光核心。","Obtain Intermediate or Luminous Core material.")),
            new SlimeGoal(Milestone.Princess,SlimeText.Pick("令人意外的旅客","An Unexpected Passenger"),
                SlimeText.Pick("让复制人检查飞船残骸，找到公主史莱姆。","Have a Duplicant search the wreckage and find the Slime Princess.")),
            new SlimeGoal(Milestone.Knowledge,SlimeText.Pick("皇家的谢礼","A Royal Thank-You"),
                SlimeText.Pick("解锁皇族科技。","Unlock Royal Knowledge.")),
            new SlimeGoal(Milestone.Dessert,SlimeText.Pick("布丁！！！","PUDDING!!!"),
                SlimeText.Pick("让一名复制人吃下焦糖布丁。","Have a Duplicant eat Caramel Pudding."))
        };
        // Carnivore reads a food-ID list for both progress and completion.
        // Keep the native calorie and cycle requirements, including any other mod's foods.
        internal static bool IncludeTenderCan(ColonyAchievement goal)
        {
            if(goal?.requirementChecklist==null)return false;
            foreach(var requirement in goal.requirementChecklist){
                if(!(requirement is EatXCaloriesFromY calories))continue;
                var field=typeof(EatXCaloriesFromY).GetField("fromFoodType",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                if(!(field?.GetValue(calories) is List<string> ids))return false;
                if(!ids.Contains(Goods.TenderCan))ids.Add(Goods.TenderCan);
                return true;
            }
            return false;
        }
        internal static void Register(Db db)
        {
            ClusterReceipt.Register(db);
            if(!IncludeTenderCan(db.ColonyAchievements.EatkCalFromMeatByCycle100))
                Debug.LogWarning("[PuddingSlimes] Carnivore food list unavailable for Canned Tender Gel");
            foreach(var goal in Definitions())
            {
                SlimeAchievements.Cards[goal.Id]=new SlimeAchievements.Card(major:false);
                if(db.ColonyAchievements.TryGet(goal.Id)!=null) continue;
                StationIcons.Get(goal.Id);
                db.ColonyAchievements.Add(new ColonyAchievement(goal.Id,string.Empty,goal.Title,goal.Detail,false,
                    new List<ColonyAchievementRequirement>{goal},icon:goal.Id,requiredDlcIds:DlcManager.EXPANSION1));
            }
            Debug.Log("[PuddingSlimes] Registered 5 minor colony achievements");
        }
        internal static bool IsIntermediate(string id) => id=="PuddingMidCore" || id=="PuddingLightCore";
        internal static bool AteDessert(bool duplicant,float calories) => duplicant && calories>0;
        internal static void Record(Milestone flag)
        {
            if(SaveGame.Instance!=null) SaveGame.Instance.GetComponent<RoyalReunion>()?.MarkMilestone(flag);
        }
    }

    public sealed partial class RoyalReunion
    {
        [Serialize] private int milestones;
        private bool milestonePending;
        private float storyCheck;
        internal bool HasMilestone(Milestone flag) => (milestones & (int)flag)!=0;
        internal void MarkMilestone(Milestone flag)
        {
            if(HasMilestone(flag)) return;
            milestones|=(int)flag;
            milestonePending=true;
        }
        // Coalesce events until the native tracker has populated old and new saves.
        private bool milestoneLoaded;
        private void CheckMilestones(float dt)
        {
            if((!HasMilestone(Milestone.Princess) || !HasMilestone(Milestone.Knowledge)) && (storyCheck-=dt)<=0)
            {
                storyCheck=1;
                if(PrincessFlight.Current?.PrincessRescued==true) MarkMilestone(Milestone.Princess);
                if(RoyalKnowledge.Open) MarkMilestone(Milestone.Knowledge);
            }
            if(milestoneLoaded && !milestonePending) return;
            var tracker=SaveGame.Instance?.ColonyAchievementTracker;
            if(tracker==null) return;
            foreach(var goal in SlimeGoal.Definitions())
            {
                if(!tracker.achievements.TryGetValue(goal.Id,out var state)) return;
                if(state.success) milestones|=(int)goal.Flag;
                else if(HasMilestone(goal.Flag)) milestonePending=true;
            }
            milestoneLoaded=true;
            if(!milestonePending) return;
            milestonePending=false;
            Game.Instance.Trigger((int)GameHashes.CheckColonyAchievements);
        }
    }

    // Observe only the dessert prefab. Edible sends this event before clearing caloriesConsumed.
    public sealed class CaramelDiner : KMonoBehaviour
    {
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.EatCompleteEdible,Consumed);
        }
        private void Consumed(object data)
        {
            if(data is GameObject eater && eater && SlimeGoal.AteDessert(eater.GetComponent<MinionIdentity>()!=null,
                GetComponent<Edible>().caloriesConsumed)) SlimeGoal.Record(Milestone.Dessert);
        }
    }
}
