using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    // A native transition can emit only one secondary ore. Give the 15% solids
    // their own internal ID so ordinary sludge (including tank output) never splits.
    internal static class SeaHeat
    {
        internal const string Precipitate="PuddingSeaHeatSolids";
        internal const int Celsius=112;
        internal const float Kelvin=273.15f+Celsius;
        internal const int DryKg=Seawater.MudKg-Seawater.FlocKg;
        internal const int SolidsKg=Seawater.SulfurKg+DryKg;
        internal const float SolidFraction=(float)SolidsKg/WetSeparation.SettlingBatchKg;
        internal static readonly SimHashes SeaId=WetIds.HashOf(Seawater.Sea);
        internal static readonly SimHashes SolidId=WetIds.HashOf(Precipitate);
        internal static readonly SimHashes MudId=WetIds.HashOf(Seawater.Sludge);

        internal static float SulfurMass(float solids)=>(float)((double)solids*Seawater.SulfurKg/SolidsKg);

        // Use the actual packet, never a fixed 100 kg batch. Keep the remainder in
        // the pipe and change its ID before any more callbacks can see the packet.
        internal static bool Split(float kg,float k,int count,out float solids,out int solidGerms)
        {
            solids=0;solidGerms=0;
            if(!(kg>0 && k>=Kelvin) || float.IsInfinity(kg) || float.IsInfinity(k))return false;
            solids=(float)((double)kg*SolidsKg/WetSeparation.SettlingBatchKg);
            solidGerms=(int)((long)count*SolidsKg/WetSeparation.SettlingBatchKg);
            return solids>0;
        }

        internal static bool SeparatePipe(ConduitFlow manager,int i,ref ConduitFlow.ConduitContents packet)
        {
            if(packet.element!=SeaId || !Split(packet.mass,packet.temperature,packet.diseaseCount,
                out float solids,out int germs))return false;
            var net=manager.soaInfo;
            int cell=net.GetCell(i);
            if(!Grid.IsValidCell(cell))return false;
            var position=Grid.CellToPosCCC(cell,Grid.SceneLayer.Ore);
            packet=new ConduitFlow.ConduitContents(SimHashes.DirtyWater,packet.mass-solids,
                packet.temperature,packet.diseaseIdx,packet.diseaseCount-germs);
            net.GetConduit(i).SetContents(manager,packet);
            Drop(position,solids,packet.temperature,packet.diseaseIdx,germs,false,false,false);
            return true;
        }

        // For a bottle the native temperature handler activates the returned object
        // and adds all secondary germs to it. Keep those germs on the sludge only.
        internal static GameObject Drop(Vector3 pos,float kg,float k,byte disease,int germs,
            bool separate,bool forceTemperature,bool manual)
        {
            float sulfur=SulfurMass(kg);
            ElementLoader.FindElementByHash(SimHashes.Sulfur).substance.SpawnResource(
                pos,sulfur,k,byte.MaxValue,0,separate,forceTemperature);
            return ElementLoader.FindElementByHash(MudId).substance.SpawnResource(
                pos,kg-sulfur,k,disease,germs,separate,forceTemperature,manual);
        }
    }

    // The native thermal callback can precede the normal network update.
    // This transition leaves liquid in the pipe, so don't rupture it as boiling steam.
    [HarmonyPatch(typeof(ConduitFlow),nameof(ConduitFlow.MeltConduitContents))]
    internal static class SeaHeatPipe
    {
        static bool Prefix(ConduitFlow __instance,int conduit_idx)
        {
            if(__instance.conduitType!=ConduitType.Liquid || conduit_idx<0 ||
                conduit_idx>=__instance.soaInfo.NumEntries)return true;
            var packet=__instance.soaInfo.GetConduit(conduit_idx).GetContents(__instance);
            return !SeaHeat.SeparatePipe(__instance,conduit_idx,ref packet);
        }
    }
}
