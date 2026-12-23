using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // Register tints once, before the game creates its normal PortEntry.
    // The game keeps ownership of drawing, rotation and connection updates.
    [HarmonyPatch(typeof(EntityCellVisualizer),nameof(EntityCellVisualizer.AddPort),
        new[]{typeof(EntityCellVisualizer.Ports),typeof(CellOffset),typeof(Color),typeof(Color),typeof(float),typeof(bool)})]
    internal static class LiquidOutletIcons
    {
        static void Prefix(EntityCellVisualizer __instance,EntityCellVisualizer.Ports type,CellOffset cell,
            ref Color connectedTint,ref Color disconnectedTint)
        {
            if(type!=EntityCellVisualizer.Ports.LiquidOut || !(__instance is BuildingCellVisualizer))return;
            var prefab=__instance.GetComponent<Building>()?.Def?.BuildingComplete;
            if(prefab==null)return;
            var ports=prefab.GetComponent<ChemPorts>();
            if(ports==null)return;
            var line=ports.OutputAt(cell);
            if(line==null || Palette(line.outletNumber)==0)return;
            connectedTint=Tint(line.outletNumber,true);
            disconnectedTint=Tint(line.outletNumber,false);
        }

        internal static int Palette(int number)
        {
            switch(number){
                case 1:return 0x58DC80;
                case 2:return 0x54C5FF;
                case 3:return 0xC995FF;
                default:return 0;
            }
        }

        internal static Color Tint(int number,bool connected)
        {
            int rgb=Palette(number);
            float scale=(connected?1f:0.82f)/255f;
            return new Color((rgb>>16)*scale,((rgb>>8)&255)*scale,(rgb&255)*scale,1f);
        }
    }
}
