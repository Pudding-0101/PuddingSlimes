using System;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // Only the cask owns the timer. A sealed batch can shrink but never grow.
    internal static class CaskRules
    {
        internal static int Percent(int p)=>p<=0?100:Math.Min(p,100);
        internal static float Target(int p)=>WineSet.CaskKg*Percent(p)/100f;
        internal static bool Ready(float kg,int p)=>kg>=Target(p);
        internal static bool CanSeal(bool cask,bool reserve,float locked,float kg)
            =>cask && !reserve && locked==0 && kg>0;
        internal static bool Late(float locked,float kg)=>locked>0 && kg>locked;
        internal enum State { Empty,Filling,Sealed,Aging,ReturnExcess,Convert,Reserve }
        // The saved mass and time are the complete state. Reconfigure the next
        // threshold at any time without opening or accelerating a sealed batch.
        internal static State Update(ref float locked,ref double elapsed,float kg,int percent,bool reserve,float dt)
            =>UpdateBatch(ref locked,ref elapsed,kg,percent,reserve,dt,false);
        internal static State UpdateBatch(ref float locked,ref double elapsed,float kg,int percent,bool reserve,float dt,bool manual)
        {
            if(!(kg>0)){
                locked=0;elapsed=0;
                return State.Empty;
            }
            if(Late(locked,kg))return State.ReturnExcess;
            if(reserve){
                locked=kg;elapsed=WineSet.Cap;
                return State.Reserve;
            }
            if(!(locked>0)){
                elapsed=0;
                // A manual seal includes amounts below the 1% slider minimum.
                if(!manual && !Ready(kg,percent))return State.Filling;
                locked=kg;
                return State.Sealed;
            }
            locked=kg;
            elapsed=WineSet.Advance(elapsed,dt,true);
            return WineSet.Mature(elapsed)?State.Convert:State.Aging;
        }
    }

    // Separate component: the wine bar also uses WineStore, but has no fill slider.
    [SkipSaveFileSerialization]
    public sealed class CaskSealSlider:KMonoBehaviour,ISingleSliderControl
    {
        internal const string Title="STRINGS.UI.UISIDESCREENS.PUDDING_CASK.FILL";
        internal const string Tip="STRINGS.UI.UISIDESCREENS.PUDDING_CASK.TOOLTIP";
        public string SliderTitleKey=>Title;
        public string SliderUnits=>"%";
        public int SliderDecimalPlaces(int index)=>0;
        public float GetSliderMin(int index)=>1;
        public float GetSliderMax(int index)=>100;
        public float GetSliderValue(int index)=>GetComponent<WineStore>().FillPercent;
        public void SetSliderValue(float percent,int index)
            =>GetComponent<WineStore>().SetFill(Mathf.Clamp(Mathf.RoundToInt(percent),1,100));
        public string GetSliderTooltipKey(int index)=>Tip;
        public string GetSliderTooltip(int index)
        {
            var c=GetComponent<WineStore>();
            string kg=CaskRules.Target(c.FillPercent).ToString("0")+" kg";
            return c.Locked?SlimeText.Fmt("本桶已封闭。下一批装到 {0} 开始陈化。","This batch is sealed. The next batch seals at {0}.",kg):
                SlimeText.Fmt("装到 {0} 自动封桶。封桶后可取酒，不能补酒。","Seal at {0}. Drawing is allowed, refilling is blocked.",kg);
        }
    }
}
