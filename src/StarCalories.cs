using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.UltimateRules;

namespace Pudding.Slimes
{
    // The standard panel reads a constant metabolism modifier. SkyStep instead
    // updates the stored calories every simulation tick of SlimeLife (200 ms).
    // Restrict the display override to this one row on the selected actor.
    [HarmonyPatch(typeof(MinionVitalsPanel),nameof(MinionVitalsPanel.Refresh))]
    internal static class StarCalories
    {
        private static void Postfix(MinionVitalsPanel __instance, GameObject selectedEntity)
        {
            var life=Own.Of(selectedEntity);
            if(life==null || !life.HasStarEnergy || __instance==null || __instance.amountsLines==null) return;
            foreach(var row in __instance.amountsLines)
            {
                if(row.amount!=Db.Get().Amounts.Calories || row.go==null || !row.go.activeSelf ||
                    row.locText==null || row.toolTip==null) continue;
                string line=life.StarLine();
                if(row.locText.text!=line) row.locText.SetContent(line);
                if(!ReferenceEquals(row.toolTip.OnToolTip?.Target,life)) row.toolTip.OnToolTip=life.StarTooltip;
                break;
            }
        }
    }

    public sealed partial class SlimeLife
    {
        internal bool HasStarEnergy => species?.Star==true && ultimateStarted && energy!=null;

        private double shownEnergy,shownRate;
        private string shownState,shownLine;

        private double ReadStarRate(out int lux,out string state)
        {
            int cell=Grid.PosToCell(this);
            bool valid=Grid.IsValidCell(cell);
            bool paused=!valid || Held || Splitting || deathStarted || paid;
            lux=valid ? Grid.LightIntensity[cell] : 0;
            bool night=GameClock.Instance.IsNighttime();
            double rate=StarRate(paused,night,lux,starEnergy);
            state=paused ? SlimeText.Pick("暂停","Paused") : night ? (starEnergy>0 ? SlimeText.Pick("夜间消化","Night digestion") : SlimeText.Pick("耗尽","Depleted")) :
                lux<MinLux ? SlimeText.Pick("缺光","Too little light") : starEnergy>=StarCapacity ? SlimeText.Pick("储满","Fully charged") : SlimeText.Pick("光合作用","Photosynthesis");
            return rate;
        }

        internal string StarLine()
        {
            double rate=ReadStarRate(out _,out string state);
            if(shownLine==null || shownEnergy!=starEnergy || shownRate!=rate || shownState!=state)
            {
                shownEnergy=starEnergy;
                shownRate=rate;
                shownState=state;
                shownLine=(SlimeText.English ? $"Calories {starEnergy:N1} kcal  {RateText(rate)}" : $"卡路里 {starEnergy:N1} 千卡  {RateText(rate)}")+(rate==0 ? " · "+state : "");
            }
            return shownLine;
        }

        internal string StarTooltip() => StarTooltip(false);

        private string StarTooltip(bool brief)
        {
            if(this==null || !HasStarEnergy) return "";
            string rate=RateText(ReadStarRate(out int lux,out string state));
            string info=(SlimeText.English ? $"Energy {starEnergy:N1} / {StarCapacity:N0} kcal\n{state}   {rate}\n" : $"储能 {starEnergy:N1} / {StarCapacity:N0} 千卡\n{state}　{rate}\n")+
                (SlimeText.English ? $"Light {lux:N0} lux   Time in range {daylight:0.#}/{DaySeconds} s" : $"当前照度 {lux:N0} 勒克斯　达标 {daylight:0.#}/{DaySeconds} 秒");
            if(!brief) info+=(SlimeText.English ? $"\n\nDay ≥ {MinLux:N0} lux   +{SunKcal} kcal/s\n" : $"\n\n白天 ≥ {MinLux:N0} 勒克斯　+{SunKcal} 千卡/秒\n")+
                (SlimeText.English ? $"Night −{NightRate:0.00} kcal/s, up to −{NightKcal:N0} kcal per night\n" : $"夜间 −{NightRate:0.00} 千卡/秒，整晚最多 −{NightKcal:N0} 千卡\n")+
                (SlimeText.English ? $"{NightKcal/SunKcal} s of light offsets a full night's energy use.\nDaylight time counts even at full charge. Light at night provides no energy." : $"照足 {NightKcal/SunKcal} 秒可抵消整晚消耗。\n储满后仍累计达标时间，夜间照明不补能。");
            if(baby) return info+SlimeText.Pick("\n成年后才能召唤流星。","\nOnly adults can summon meteors.");
            string sky=Held || Splitting || deathStarted || paid ? SlimeText.Pick("暂停","Paused") : !skyVisible ? SlimeText.Pick("太空被遮挡","Sky blocked") :
                summon>=1 ? SlimeText.Pick("等待召唤","Ready to summon") : starEnergy<=SkyReserve ? SlimeText.Pick("储能不足","Low energy") :
                !dark ? SlimeText.Pick("等待夜晚","Waiting for night") : daylight<=0 ? SlimeText.Pick("白天未达标","Insufficient daylight") : SlimeText.Pick("正在转化","Converting energy");
            info+=(SlimeText.English ? $"\nMeteor summoning {summon*100:0.0}%   {sky}" : $"\n流星召唤 {summon*100:0.0}%　{sky}");
            if(brief) return info;
            return info+(SlimeText.English ? $"\nAt night with a clear view of space, only energy spent\nabove the {SkyReserve:N0} kcal reserve advances summoning.\n" : $"\n夜间可见太空且储能高于 {SkyReserve:N0} 千卡时，\n消耗超出部分才会推进召唤。\n")+
                (SlimeText.English ? $"Progress = {FullProgress*100:0}% × daylight fraction × eligible kcal ÷ {NightKcal:N0} kcal" : $"进度增量 = {FullProgress*100:0}% × 达标率 × 有效消耗 ÷ {NightKcal:N0} 千卡");
        }
    }
}
