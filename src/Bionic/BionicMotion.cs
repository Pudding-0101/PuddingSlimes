using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // All four bodies use the same locomotion clock. The art has no root motion.
    internal static class BionicActions
    {
        internal const float StepTime=.4f;
        internal static float Duration(int dx,int dy)=> (dy==2 || dy==-2) ? 2*StepTime : (dx==2 || dx==-2) ? .64f : StepTime;
        internal static readonly string[] Work={"pickup","carry_loop","putdown","dig_loop","build_loop","plant_loop","operate_loop","harvest_loop","fertilize_loop"};
        internal static bool Allowed(int tier,string clip)
        {
            if(tier<1 || tier>4) return false;
            switch(clip){
                case "jump_gap": case "fall_loop": case "land": case "walk_loop": case "jump_up": case "jump_down":
                case "pickup": case "carry_loop": case "putdown": case "dig_loop": return true;
                case "build_loop": return tier>=2;
                case "climb_up": case "climb_down": case "fertilize_loop": case "harvest_loop": case "plant_loop": case "operate_loop": return tier>=3;
                default:return false;
            }
        }
        internal static string Step(int tier,int dx,int dy,bool carrying)
        {
            if(tier>=3 && dx==0 && (dy==2 || dy==-2))return dy>0?"climb_up":"climb_down";
            if(tier>=1 && tier<=4 && dy==0 && (dx==2 || dx==-2))return "jump_gap";
            if(tier<1 || tier>4 || dx< -1 || dx>1 || dy< -1 || dy>1) return null;
            if(dx==0) return tier<3 || dy==0?null:dy>0?"climb_up":"climb_down";
            if(dy!=0) return dy>0?"jump_up":"jump_down";
            return carrying?"carry_loop":"walk_loop";
        }
        internal static float Ease(float t)
        {
            if(t<=0) return 0;
            if(t>=1) return 1;
            return t*t*(3-2*t);
        }
    }

    public sealed class BionicMotion : KMonoBehaviour, ISim33ms
    {
        private KBatchedAnimController anim;
        private BionicCharge battery;
        private BionicLeash leash;
        private int tier,from,to,dx,dy,previewIndex;
        private float elapsed;
        private bool moving,falling,handlingFreight;
        private float halfHeight,groundOffset,landing;
        private string work,stepClip;
        private Vector3 origin,baseOffset;
        private bool oldFlip;
        internal bool Moving=>moving;
        // Only count time actually advancing through a horizontal hatch, never waiting for it.
        internal float HatchTravel=>moving && dx==0 && (dy==2 || dy==-2) ? elapsed : 0f;
        internal bool Busy=>moving || falling || landing>0 || work!=null;
        private bool AwakeForAction=>battery!=null && battery.CanAnimate && anim!=null &&
            anim.TintColour.a!=0 && !gameObject.HasTag(GameTags.Stored);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            tier=BionicParts.Tier(gameObject.PrefabID());
            anim=GetComponent<KBatchedAnimController>();
            // Manual steps use bottom anchors. Gravity settles the collider centre above the floor.
            anim.animWidth=anim.animHeight=1.2f;
            // Bottom opaque row of the unit symbol, excluding atlas padding.
            halfHeight=(tier>=3?65.472f:65.088f)*1.2f/200f;
            groundOffset=GravityComponent.GetGroundOffset(GetComponent<KCollider2D>());
            AlignBody(GameComps.Gravities.Has(gameObject));
            anim.SetDirty();
            battery=GetComponent<BionicCharge>();
            leash=GetComponent<BionicLeash>();
            Subscribe((int)GameHashes.RefreshUserMenu,PreviewMenu);
        }
        void AlignBody(bool airborne)
        {
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(cell))return;
            float lift=airborne?groundOffset:transform.position.y-Grid.CellToPosCBC(cell,Grid.SceneLayer.Ore).y;
            var offset=new Vector3(0,halfHeight-lift,0);
            if(anim.Offset!=offset)anim.Offset=offset;
        }
        private void PreviewMenu(object data)
        {
            if(!Game.Instance.SandboxModeActive) return;
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_follow",
                Pick("预览工作动画","Preview Work Animation"),Preview,
                tooltipText:Pick("每次点击切换动作。仅演示，不消耗材料。请先充电并离开充电状态。",
                    "Click to cycle through work clips. No materials consumed. Requires a charged, undocked unit."),is_interactable:!leash.PoweredOff));
        }
        private void Preview()
        {
            if(!Game.Instance.SandboxModeActive || !AwakeForAction || moving || leash.BlockWork || (!Busy && !battery.ReadyToMove)) return;
            var list=BionicActions.Work;
            if(previewIndex>=list.Length || !BionicActions.Allowed(tier,list[previewIndex])) previewIndex=0;
            if(BeginWork(list[previewIndex],false,true)) previewIndex++;
        }
        internal bool BeginWork(string clip,bool left,bool preview=false)
        {
            if(!AwakeForAction || moving || leash.BlockWork || (!preview && work!=null) || !BionicActions.Allowed(tier,clip) ||
                System.Array.IndexOf(BionicActions.Work,clip)<0) return false;
            if(work==null) oldFlip=anim.FlipX;
            work=clip;
            handlingFreight=!preview && (clip=="pickup" || clip=="putdown");
            anim.FlipX=left;
            anim.ClearQueue();
            bool loop=clip.EndsWith("_loop");
            anim.Play(clip,loop && !preview?KAnim.PlayMode.Loop:KAnim.PlayMode.Once);
            if(preview && loop) anim.Queue(clip);
            if(!loop || preview) anim.Queue("idle_loop",KAnim.PlayMode.Loop);
            return true;
        }
        internal bool BeginStep(int cell,int goal,bool carrying=false)
        {
            if(!AwakeForAction || moving || Grid.PosToCell(gameObject)!=cell) return false;
            int width=Grid.WidthInCells;
            dx=goal%width-cell%width;
            dy=goal/width-cell/width;
            string clip=BionicActions.Step(tier,dx,dy,carrying);
            if(clip==null) return false;
            StopAction(false);
            from=cell;to=goal;elapsed=0;
            AlignBody(false);
            origin=Grid.CellToPosCBC(cell,Grid.SceneLayer.Ore);
            baseOffset=anim.Offset;
            oldFlip=anim.FlipX;
            if(dx!=0) anim.FlipX=dx<0;
            moving=true;
            anim.ClearQueue();
            stepClip=clip;
            if(!leash.CheckStep(from,to,out bool ready)){StopAction(true);return false;}
            if(ready)PlayStep();else anim.Play("idle_loop",KAnim.PlayMode.Loop);
            return true;
        }
        private void PlayStep(){
            if(dx!=0 && dy!=0){
                // Both halves of the leap fit in one fixed-duration step.
                anim.Play("jump_up",KAnim.PlayMode.Once,2f);
                anim.Queue("jump_down",KAnim.PlayMode.Once,2f);
            } else if(dy==2 || dy==-2)anim.Play(stepClip,KAnim.PlayMode.Loop);
            else anim.Play(stepClip);
            stepClip=null;
        }
        internal void StopAction(bool idle)
        {
            if(!Busy) return;
            falling=false;landing=0;
            if(anim!=null){
                if(moving) anim.Offset=baseOffset;
                anim.FlipX=oldFlip;
                anim.ClearQueue();
                if(idle) anim.Play("idle_loop",KAnim.PlayMode.Loop);
            }
            work=null;handlingFreight=false;
            moving=false;
        }
        public void Sim33ms(float dt)
        {
            if(anim==null || gameObject.HasTag(GameTags.Stored)){
                if(moving)StopAction(false);
                return;
            }
            if(battery.InTransit){if(moving)StopAction(false);AlignBody(GameComps.Gravities.Has(gameObject));return;}
            bool airborne=GameComps.Gravities.Has(gameObject);
            if(airborne){
                if(!falling){
                    StopAction(false);
                    if(AwakeForAction){
                        oldFlip=anim.FlipX;
                        falling=true;
                        anim.Play("fall_loop",KAnim.PlayMode.Loop);
                    }
                }
                AlignBody(true);
                return;
            }
            if(!moving)AlignBody(false);
            if(falling){
                falling=false;
                if(AwakeForAction){
                    landing=.24f;
                    anim.Play("land");
                    anim.Queue("idle_loop",KAnim.PlayMode.Loop);
                }
            }
            if(landing>0){landing=Mathf.Max(0,landing-dt);return;}
            if(!Busy) return;
            if(!AwakeForAction){
                StopAction(battery!=null && battery.CanAnimate);
                return;
            }
            if(!moving){
                if(leash.BlockWork || anim.currentAnim==new HashedString("idle_loop")) StopAction(true);
                else if(handlingFreight && anim.currentAnim==new HashedString(work))leash.Earn(dt);
                return;
            }
            if(Grid.PosToCell(gameObject)!=from || !leash.CheckStep(from,to,out bool ready)){
                StopAction(true);
                return;
            }
            if(!ready){
                battery.Travel(dt,idle:true);
                return;
            }
            if(stepClip!=null)PlayStep();
            elapsed+=dt;
            float t=Mathf.Clamp01(elapsed/BionicActions.Duration(dx,dy));
            if(t>=.999f){
                StopAction(true);
                leash.Land(from,to);
                AlignBody(false);
                return;
            }
            // Rise before crossing a step edge. On descent, clear the edge first.
            float x=t,y=t;
            if(dy==2 || dy==-2)y=BionicActions.Ease(t);
            else if(dx==0) y=BionicActions.Ease((t-(dy>0?.19f:.1f))/(dy>0?.61f:.58f));
            if(dx!=0 && dy!=0){
                float u=dy>0?t:1-t;
                // Clear the riser before crossing its face, then settle onto the upper tile.
                float across=BionicActions.Ease((u-.42f)/.58f);
                float rise=BionicActions.Ease(u/.52f);
                x=dy>0?across:1-across;
                y=dy>0?rise:1-rise;
            }
            float arc=0;
            if(dx==2 || dx==-2){
                float flight=Mathf.Clamp01((t-.125f)/.75f);
                x=flight;
                arc=4f*.45f*flight*(1-flight);
            }
            var target=Grid.CellToPosCBC(to,Grid.SceneLayer.Ore);
            anim.Offset=baseOffset+new Vector3((target.x-origin.x)*x,(target.y-origin.y)*y+arc,0);
        }
        protected override void OnCleanUp()
        {
            StopAction(false);
            base.OnCleanUp();
        }
    }
}
