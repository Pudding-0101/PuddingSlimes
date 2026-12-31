using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class LightningPort
    {
        partial void ShowConnection(bool connected)
        {
            var jack=GetComponent<LightningJack>();
            if(jack!=null)jack.Attach(connected?this:null);
        }
    }

    // EntityCellVisualizer uses the critter's cell. BuildingCellVisualizer would
    // require a Building and would also expose a socket while the slime walks.
    [SkipSaveFileSerialization]
    public sealed class LightningJack:EntityCellVisualizer
    {
        internal static readonly HashSet<LightningJack> Active=new HashSet<LightningJack>();
        LightningPort load;
        LocText label,unit;
        int shown=-1;

        protected override void DefinePorts()
        {
            enableRaycast=false;
            AddPort(Ports.PowerIn,default(CellOffset),Resources.electricityInputColor,Color.gray,1f);
        }
        protected override void LoadDiseaseIcon(){}
        bool Docked=>load!=null && load.HasSocket && load.PowerCell==Grid.PosToCell(gameObject);
        protected override void DrawUtilityIcon(PortEntry entry)
        {
            if(Docked)base.DrawUtilityIcon(entry);
            else if(entry.visualizer!=null)entry.visualizer.SetActive(false);
        }
        internal void Attach(LightningPort port)
        {
            load=port;
            if(port==null){
                Active.Remove(this);
                Hide();
                if(icons!=null)DrawIcons(OverlayModes.None.ID);
            }else{
                Active.Add(this);
                if(OverlayScreen.Instance!=null && OverlayScreen.Instance.GetMode()==OverlayModes.Power.ID)
                    DrawIcons(OverlayModes.Power.ID);
            }
        }
        internal void Hide(){
            if(label!=null && label.gameObject.activeSelf)label.gameObject.SetActive(false);
        }
        internal void Display(Canvas parent,LocText prefab,Vector3 offset,Vector2I min,Vector2I max)
        {
            if(!Docked || Grid.WorldIdx[load.PowerCell]!=ClusterManager.Instance.activeWorldId ||
                Grid.Visible[load.PowerCell]==0){Hide();return;}
            var xy=Grid.CellToXY(load.PowerCell);
            if(xy.x<min.x || xy.x>max.x || xy.y<min.y || xy.y>max.y){Hide();return;}
            if(label==null){
                label=Util.KInstantiateUI<LocText>(prefab.gameObject,parent.gameObject);
                unit=label.transform.GetChild(0).GetComponent<LocText>();
                label.enabled=unit.enabled=true;
                label.raycastTarget=unit.raycastTarget=false;
                unit.gameObject.SetActive(true);
                shown=-1;
            }
            if(!label.gameObject.activeSelf)label.gameObject.SetActive(true);
            label.rectTransform.SetPosition(Grid.CellToPos(load.PowerCell,.5f,0f,0f)+offset+Vector3.down*.2f);
            int watts=Mathf.RoundToInt(load.WattsNeededWhenActive);
            if(watts!=shown){shown=watts;label.text="-"+watts;}
            var colors=GlobalAssets.Instance.colorSet;
            var tint=load.IsPowered?colors.powerConsumer:colors.powerBuildingDisabled;
            label.color=unit.color=tint;
            var icon=GetPowerInputIcon();
            if(icon!=null)icon.color=tint;
        }
        protected override void OnCleanUp()
        {
            Active.Remove(this);
            if(label!=null)UnityEngine.Object.Destroy(label.gameObject);
            base.OnCleanUp();
        }
    }

    // The stock overlay enumerates concrete EnergyConsumers only. A second
    // consumer here would double charge the circuit, so borrow just its label UI.
    [HarmonyPatch(typeof(OverlayModes.Power),"UpdatePowerLabels")]
    internal static class LightningPowerLabels
    {
        static void Postfix(Canvas ___powerLabelParent,LocText ___powerLabelPrefab,Vector3 ___powerLabelOffset)
        {
            if(LightningJack.Active.Count==0 || ___powerLabelParent==null || ___powerLabelPrefab==null ||
                ClusterManager.Instance==null)return;
            Grid.GetVisibleExtents(out var min,out var max);
            foreach(var jack in LightningJack.Active)
                if(jack!=null)jack.Display(___powerLabelParent,___powerLabelPrefab,___powerLabelOffset,min,max);
        }
    }
    [HarmonyPatch(typeof(OverlayModes.Power),nameof(OverlayModes.Power.Disable))]
    internal static class LightningPowerHide
    {
        static void Postfix(){
            foreach(var jack in LightningJack.Active)if(jack!=null)jack.Hide();
        }
    }
}
