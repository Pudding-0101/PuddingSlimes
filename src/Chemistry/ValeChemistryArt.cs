using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeMatter
    {
        // Native liquid UI bypasses the bottle animation. The UI symbol is selected by
        // material identity, while the physical bottle only needs its tier and solvent.
        internal static void BindArt()
        {
            foreach(var f in Fluids)
                BindBank(WetIds.HashOf(f.Ice),f.Id==Seawater.Sea?"pudding_sulfur_sea_ice_kanim":
                    "pudding_frozen_"+ArtBase(f.Id).Substring("Pudding".Length).ToLowerInvariant()+"_kanim",false);
            foreach(var waste in ExtractPhases.BySolvent)
                BindBank(waste.Hash,"pudding_frozen_"+waste.Art.ToLowerInvariant()+"_kanim",false);
            for(int tier=1;tier<=3;tier++)
                BindBank(WetIds.HashOf(PhaseSolids.Residue(tier)),"pudding_corepowder_"+tier+"_kanim",false);
            foreach(var m in All)
            {
                if(m.Id==ValeSoil.Soil)continue;
                // Preserve the original UI jars. Only the three fill states need a new world bank.
                string bank=m.Bank.Replace("pudding_coresolution_","pudding_solution_bottle_");
                BindBank(m.Hash,bank,m.Id!=Seawater.Sludge);
            }
        }

        static void BindBank(SimHashes id,string key,bool liquid)
        {
            var element=ElementLoader.FindElementByHash(id);
            var sub=element?.substance;
            if(sub==null || sub.elementID!=id || (liquid?!element.IsLiquid:!element.IsSolid))return;
            if(!Assets.TryGetAnim(key,out var bank) || bank==null)return;
            if(sub.anim!=bank){sub.anim=bank;sub.Anims=new[]{bank};}
        }
    }
}
