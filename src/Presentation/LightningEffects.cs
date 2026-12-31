using UnityEngine;

namespace Pudding.Slimes
{
    // Use one-shot effects rather than interrupting the critter's current chore.
    internal static class LightningEffects
    {
        private const string Bank="pudding_lightning_rod_kanim";
        private const Grid.SceneLayer Layer=Grid.SceneLayer.FXFront2;

        internal static void Connect(int center,GameObject target,bool baby)
        {
            if(!target || !Assets.TryGetAnim(Bank,out var file) || file==null)return;
            var start=Grid.CellToPosCBC(center,Layer);
            start.y+=1.81f;
            var end=target.transform.GetPosition();
            end.z=start.z;
            end.y+=baby ? .29f : .49f;
            var delta=end-start;
            float length=delta.magnitude;
            // The drawn bolt spans three tiles with its pivot at the midpoint.
            if(length>.05f)
                Play("link",(start+end)*.5f,length/3f,Mathf.Clamp(length*.6f,.32f,1f),
                    Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            float scale=baby ? .63f : 1f;
            Play("spark",end,scale,scale,0);
        }

        private static void Play(string clip,Vector3 position,float width,float height,float rotation)
        {
            var fx=FXHelpers.CreateEffect(Bank,position,layer:Layer);
            if(!fx)return;
            fx.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            fx.forceUseGameTime=true;
            fx.animWidth=width;
            fx.animHeight=height;
            fx.Pivot=Vector3.zero;
            fx.Rotation=rotation;
            fx.gameObject.Subscribe((int)GameHashes.AnimQueueComplete,_=>{
                if(fx)Util.KDestroyGameObject(fx.gameObject);
            });
            fx.Play(clip,KAnim.PlayMode.Once);
        }
    }
}
