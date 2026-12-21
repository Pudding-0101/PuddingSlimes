using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    // SaveGame is shared by the whole cluster. Attach before save deserialization.
    [HarmonyPatch(typeof(SaveGame),"OnPrefabInit")]
    internal static class PrincessTriggerRegistration
    {
        static void Postfix(SaveGame __instance)
        {
            if(DlcManager.IsExpansion1Active())
                __instance.gameObject.AddOrGet<PrincessTrigger>();
        }
    }

    // Both the normal and forced victory checks pass through here. Capture the
    // exact success time before vanilla starts its own victory cinematic.
    [HarmonyPatch(typeof(ColonyAchievementTracker),"TriggerNewAchievementCompleted")]
    internal static class PrincessVictory
    {
        static void Prefix(ColonyAchievementTracker __instance,string achievement)
        {
            if(achievement==PrincessTrigger.Achievement)
                __instance.GetComponent<PrincessTrigger>()?.Observe(__instance);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PrincessTrigger : KMonoBehaviour, ISim33ms
    {
        internal const string Achievement="ReachedDistantPlanet";
        private static string Scan => SlimeText.Pick("时空裂缝中飞出了一个不明物体。根据初步扫描，其内部似乎存在微弱的生命信号。","An unidentified object has emerged from the Temporal Tear. Initial scans have picked up a faint life sign inside.");
        [Serialize] private double dueAt=-1;
        [Serialize] private bool started;
        private ColonyAchievementTracker colony;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Previously completed colonies have no historical timestamp.
            if(colony==null) colony=GetComponent<ColonyAchievementTracker>();
            Observe(colony);
        }

        internal void Observe(ColonyAchievementTracker tracker)
        {
            if(started || dueAt>=0 || tracker==null || GameClock.Instance==null) return;
            // IsAchievementUnlocked updates the achievement itself. Read only.
            if(tracker.achievements.TryGetValue(Achievement,out var state) && state.success && !state.failed)
            {
                dueAt=GameClock.Instance.GetTimeAsDouble()+600d;
                Debug.Log("[PuddingSlimes] Princess anomaly scheduled at "+dueAt);
            }
        }

        public void Sim33ms(float dt)
        {
            if(started || dt<=0 || GameClock.Instance==null) return;
            if(dueAt<0)
            {
                // Covers imported achievements and the game's debug trigger,
                // which updates status without dispatching the victory event.
                if(colony==null) colony=GetComponent<ColonyAchievementTracker>();
                Observe(colony);
                return;
            }
            if(GameClock.Instance.GetTimeAsDouble()<dueAt ||
                SpeedControlScreen.Instance==null || SpeedControlScreen.Instance.IsPaused ||
                Game.Instance==null || NotificationManager.Instance==null) return;
            if(!PrincessCinema.TryShow(Finished)) return;
            // Commit on acceptance, not on dismissal. Both the notification and
            // the escape pod start while the cinematic holds simulation paused.
            started=true;
            PrincessFlight.Launch();
            Game.Instance.gameObject.AddOrGet<Notifier>().Add(new Notification(
                SlimeText.Pick("时空异常","Temporal Anomaly"),NotificationType.MessageImportant,(list,data)=>Scan,
                clear_on_click:true,show_dismiss_button:true));
        }

        private static void Finished()
        {
            Debug.Log("[PuddingSlimes] Princess anomaly cinematic finished");
        }
    }
}

