using System;

namespace Pudding.Slimes.Chemistry
{
    // Visual phases only. No production, payment, recipe or completion events.
    public enum TowerVisual { Off, Idle, Start, Process, Collect, Stop, Paused }
    public enum ExtractorVisual { Off, Idle, Fill, Mix, Settle, Ready, Split, Drain }

    public readonly struct TowerPose
    {
        public readonly string Bank, Clip;
        public readonly int Frame, Frames;
        public readonly bool Loop;
        internal TowerPose(string bank,string clip,int frames,int frame=0,bool loop=false)
        {
            Bank=bank;Clip=clip;Frames=frames;Frame=frame;Loop=loop;
        }
    }

    // One instance per independent KBatchedAnimController. Bind the cap at the
    // highest completed layer's origin, never at the preview's origin.
    public sealed class TowerMotion
    {
        public const string Base="pudding_fractionator_base_kanim";
        public const string Tier="pudding_fractionator_tier_kanim";
        public const string Cap="pudding_fractionator_cap_kanim";
        public const string Extractor="pudding_extractor_kanim";
        KBatchedAnimController last;
        string lastClip;
        int lastFrame=-1;
        static bool Unit(double p)=>p>=0 && p<=1;

        public static bool TryTower(TowerConstruction plan,int floor,bool cap,
            TowerVisual stage,double progress,out TowerPose pose)
        {
            pose=default;
            if(plan==null || !plan.IsBuilt(floor) || (cap && !plan.IsTop(floor)) || !Unit(progress))
                return false;
            bool lower=!plan.IsTop(floor);
            string clip;
            int frames=1;
            bool loop=false;
            switch(stage){
                case TowerVisual.Off:clip=lower?"off_lower":"off";break;
                case TowerVisual.Idle:clip=lower?"idle_lower":"idle";frames=48;loop=true;break;
                case TowerVisual.Start:clip=lower?"working_pre_lower":"working_pre";frames=25;break;
                case TowerVisual.Process:clip=lower?"working_loop_lower":"working_loop";frames=48;loop=true;break;
                case TowerVisual.Collect:clip=cap?"working_loop":lower?"collect_loop_lower":"collect_loop";frames=48;loop=true;break;
                case TowerVisual.Stop:clip=lower?"working_pst_lower":"working_pst";frames=25;break;
                case TowerVisual.Paused:clip=lower?"paused_lower":"paused";break;
                default:return false;
            }
            pose=new TowerPose(cap?Cap:floor==1?Base:Tier,clip,frames,
                loop?0:ChemMath.Frame(progress,frames),loop);
            return true;
        }

        public static bool TryExtractor(ExtractorVisual stage,bool stopped,double progress,
            double leftReleased,double rightReleased,out TowerPose pose)
        {
            pose=default;
            if(!Unit(progress))return false;
            string clip;
            switch(stage){
                case ExtractorVisual.Off:
                    pose=new TowerPose(Extractor,"off",1);return true;
                case ExtractorVisual.Idle:
                    pose=stopped?new TowerPose(Extractor,"off",1):
                        new TowerPose(Extractor,"idle",48,0,true);return true;
                case ExtractorVisual.Fill:clip=stopped?"fill_hold":"fill";break;
                case ExtractorVisual.Mix:
                    pose=stopped?new TowerPose(Extractor,"paused",1):
                        new TowerPose(Extractor,"working_loop",48,0,true);return true;
                case ExtractorVisual.Settle:clip=stopped?"settle_hold":"settle";break;
                case ExtractorVisual.Ready:
                    pose=stopped?new TowerPose(Extractor,"settle_hold",49,48):
                        new TowerPose(Extractor,"ready",1);return true;
                case ExtractorVisual.Split:clip=stopped?"split_hold":"split";break;
                case ExtractorVisual.Drain:
                    if(!Unit(leftReleased) || !Unit(rightReleased))return false;
                    pose=new TowerPose(Extractor,stopped?"hold_grid":"drain_grid",169,
                        ChemMath.GridFrame(leftReleased,rightReleased,13,13));return true;
                default:return false;
            }
            pose=new TowerPose(Extractor,clip,49,ChemMath.Frame(progress,49));
            return true;
        }

        // A route with zero initial output is already visually empty.
        static bool Released(double initial,double remaining,out double value)
        {
            value=0;
            if(!(remaining>=0 && remaining<=initial && initial<double.PositiveInfinity))return false;
            value=initial==0?1:ChemMath.Released(remaining,initial);
            return true;
        }
        public static bool TryDrain(bool stopped,double initialLeft,double remainingLeft,
            double initialRight,double remainingRight,out TowerPose pose)
        {
            pose=default;
            return Released(initialLeft,remainingLeft,out double l) &&
                   Released(initialRight,remainingRight,out double r) &&
                   TryExtractor(ExtractorVisual.Drain,stopped,0,l,r,out pose);
        }

        public bool Show(KBatchedAnimController animator,TowerPose pose)
        {
            if(animator==null || pose.Frames<1)return false;
            if(last!=animator || lastClip!=pose.Clip || animator.CurrentAnim?.name!=pose.Clip ||
               (animator.GetPlaySpeed()==0f)==pose.Loop){
                animator.Play(pose.Clip,pose.Loop?KAnim.PlayMode.Loop:KAnim.PlayMode.Once,pose.Loop?1f:0f);
                last=animator;lastClip=pose.Clip;lastFrame=-1;
            }
            if(!pose.Loop && pose.Frame!=lastFrame){
                animator.SetPositionPercent(ChemMath.Position(pose.Frame,pose.Frames));
                lastFrame=pose.Frame;
            }
            return true;
        }
    }
}
