using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // Only the native effects are saved. Rebuild the renderer helper for a load mid-drink.
    [HarmonyPatch(typeof(Effects),"OnSpawn")]
    internal static class RestoreTipsyAppearance
    {
        static void Postfix(Effects __instance)
        {
            if(DrinkBuffs.IsTipsy(__instance))__instance.gameObject.AddOrGet<TipsyAppearance>();
        }
    }

    [SkipSaveFileSerialization]
    public sealed class TipsyAppearance:KMonoBehaviour,ISim33ms
    {
        static readonly System.Reflection.PropertyInfo colors=AccessTools.Property(typeof(SymbolInstanceGpuData),"symbolInstances");
        static readonly HashedString pre=new HashedString("slip_pre"),loop=new HashedString("slip_loop"),post=new HashedString("slip_pst");
        KBatchedAnimController actor;
        Navigator nav;
        Effects fx;
        float seconds,tilt;
        SymbolInstanceGpuData painted;
        SymbolInstanceGpuData.SymbolInstance[] symbols;
        int cheek;
        Color original,blush;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            actor=GetComponent<KBatchedAnimController>();
            nav=GetComponent<Navigator>();
            fx=GetComponent<Effects>();
        }
        void Tint()
        {
            var data=actor.symbolInstanceGpuData;
            if(data==null || data==painted || colors==null)return;
            painted=data;
            symbols=null;
            var group=KAnimBatchManager.Instance().GetBatchGroupData(actor.GetBatchGroupID());
            var symbol=group?.GetSymbol("snapto_cheek");
            if(symbol==null)return;
            var array=colors.GetValue(data,null) as SymbolInstanceGpuData.SymbolInstance[];
            cheek=symbol.symbolIndexInSourceBuild;
            if(array==null || cheek<0 || cheek>=array.Length)return;
            symbols=array;
            original=symbols[cheek].color;
            blush=original*new Color(1f,.65f,.66f,1f);
            actor.SetSymbolTint("snapto_cheek",blush);
        }
        void ResetLook()
        {
            if(actor==null)return;
            if(tilt!=0 && actor.Rotation==tilt)actor.Rotation=0;
            tilt=0;
            if(symbols!=null && actor.symbolInstanceGpuData==painted && symbols[cheek].color==blush)
                actor.SetSymbolTint("snapto_cheek",original);
            symbols=null;
        }
        public void Sim33ms(float dt)
        {
            if(actor==null || !DrinkBuffs.IsTipsy(fx)){
                ResetLook();
                UnityEngine.Object.Destroy(this);
                return;
            }
            Tint();
            // Do not move the root, modify speed or overwrite rotation owned by another animation.
            if(actor.Rotation!=tilt && actor.Rotation!=0){tilt=0;return;}
            var anim=actor.currentAnim;
            bool walking=nav!=null && nav.CurrentNavType==NavType.Floor && nav.IsMoving() &&
                anim!=pre && anim!=loop && anim!=post;
            seconds=walking?seconds+dt:0;
            float next=walking?1.5f*Mathf.Sin(seconds*6f):0;
            if(next!=tilt)actor.Rotation=next;
            tilt=next;
        }
        protected override void OnCleanUp()
        {
            ResetLook();
            base.OnCleanUp();
        }
    }
}
