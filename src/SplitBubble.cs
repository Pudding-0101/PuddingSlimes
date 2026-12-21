using System;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // Runtime UI handles only. Reacquire them when a saved creature is spawned.
        private NameDisplayScreen.Entry splitEntry;
        private Sprite splitCrystal;
        private int splitSecond=-1;

        private int SplitSecondsLeft()
        {
            const double finish=3;
            if(!deathStarted)
                return (int)Math.Ceiling(Math.Max(0d,(double)species.Life-age.value)*Rules.Cycle+finish);
            // deathElapsed is a save snapshot, not the live playback clock.
            float elapsed=anim!=null && anim.CurrentAnim!=null && anim.CurrentAnim.name=="split_pst"
                ? anim.GetElapsedTime() : deathElapsed;
            return (int)Math.Ceiling(Math.Max(0d,finish-Math.Max(0f,elapsed)));
        }

        private bool OwnsSplitBubble()
        {
            if(splitSecond<0 || splitCrystal==null || splitEntry==null || splitEntry.world_go!=gameObject ||
                splitEntry.thoughtBubble==null || !splitEntry.thoughtBubble.gameObject.activeSelf) return false;
            var icon=splitEntry.thoughtBubble.GetReference<Image>("icon_sprite");
            return icon!=null && icon.sprite==splitCrystal;
        }

        private void ClearSplitBubble()
        {
            var screen=NameDisplayScreen.Instance;
            if(screen!=null && OwnsSplitBubble())
                screen.SetThoughtBubbleDisplay(gameObject,false,null,null,null);
            splitEntry=null;
            splitCrystal=null;
            splitSecond=-1;
        }

        private void UpdateSplitBubble()
        {
            if(!Splitting || baby || paid || (deathStarted && !pendingNatural))
            {
                if(splitEntry!=null) ClearSplitBubble();
                return;
            }
            var screen=NameDisplayScreen.Instance;
            if(screen==null) return;
            if(splitEntry==null || splitEntry.world_go!=gameObject || splitEntry.thoughtBubble==null)
            {
                splitEntry=null;
                splitSecond=-1;
                foreach(var entry in screen.entries)
                    if(entry.world_go==gameObject && entry.thoughtBubble!=null) { splitEntry=entry; break; }
                if(splitEntry==null) return;
            }
            // Let the creature's own urgent thoughts take priority. Restore on the next free tick.
            bool own=OwnsSplitBubble();
            if(splitEntry.thoughtBubbleConvo!=null && splitEntry.thoughtBubbleConvo.gameObject.activeSelf)
            {
                if(own) ClearSplitBubble();
                return;
            }
            if(!own && splitEntry.thoughtBubble.gameObject.activeSelf) { splitSecond=-1; return; }
            int seconds=SplitSecondsLeft();
            if(own && splitSecond==seconds) return;
            if(splitCrystal==null)
            {
                var art=Assets.GetAnim(species.Anim+"_crystal_kanim");
                if(art==null) return;
                splitCrystal=global::Def.GetUISpriteFromMultiObjectAnim(art,"ui",true);
                if(splitCrystal==null) return;
            }
            string text=SlimeText.Pick("正在分裂，剩余 ","Splitting, remaining time  ")+seconds+SlimeText.Pick(" 秒"," s");
            if(own) splitEntry.thoughtBubble.GetComponent<KSelectable>().entityName=text;
            else screen.SetThoughtBubbleDisplay(gameObject,true,text,Assets.GetSprite("bubble_alert"),splitCrystal);
            splitSecond=seconds;
        }
    }
}
