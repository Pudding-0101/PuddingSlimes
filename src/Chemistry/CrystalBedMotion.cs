using System;

namespace Pudding.Slimes.Chemistry
{
    // One instance per completed bed. Only the production controller owns progress.
    // Bind the same animator on load and call Show again to restore the pose.
    public sealed class CrystalBedMotion
    {
        public const string OrdinaryBank = "pudding_crystal_bed_kanim";
        public const string RoyalBank = "pudding_royal_crystal_bed_kanim";
        public enum Stage { Empty, Growing, Mature, Harvest, Off }

        public readonly bool RoyalBed;
        KBatchedAnimController lastAnimator;
        string lastClip;
        int lastFrame = -1;

        public CrystalBedMotion(bool royalBed) { RoyalBed = royalBed; }

        // frames == 0 denotes a native looping animation. Growth/harvest remain
        // frozen on the controller's last committed normalized progress.
        public bool TryPose(Stage stage, bool royalProduct, double progress,
            out string clip, out int frames, out int frame)
        {
            clip = null;
            frame = frames = 0;
            if (royalProduct && !RoyalBed) return false;
            switch (stage)
            {
                case Stage.Empty: clip = "idle"; return true;
                case Stage.Off: clip = "off"; frames = 1; return true;
                case Stage.Mature: clip = royalProduct ? "ready_royal" : "ready_slime"; return true;
                case Stage.Growing: clip = royalProduct ? "growth_royal" : "growth_slime"; frames = 97; break;
                case Stage.Harvest: clip = royalProduct ? "harvest_royal" : "harvest_slime"; frames = 33; break;
                default: return false;
            }
            if (!(progress >= 0 && progress <= 1)) return false;
            frame = (int)Math.Round(progress * (frames - 1), MidpointRounding.AwayFromZero);
            return true;
        }

        public bool Show(KBatchedAnimController animator, Stage stage,
            bool royalProduct = false, double progress = 0)
        {
            if (animator == null || !TryPose(stage, royalProduct, progress,
                out string clip, out int frames, out int frame)) return false;
            bool loop = frames == 0;
            if (animator != lastAnimator || lastClip != clip || animator.CurrentAnim?.name != clip ||
                (animator.GetPlaySpeed() == 0f) == loop)
            {
                animator.Play(clip, loop ? KAnim.PlayMode.Loop : KAnim.PlayMode.Once, loop ? 1f : 0f);
                lastAnimator = animator;
                lastClip = clip;
                lastFrame = -1;
            }
            if (!loop && lastFrame != frame)
            {
                animator.SetPositionPercent((frame + .5f) / frames);
                lastFrame = frame;
            }
            return true;
        }
    }
}
