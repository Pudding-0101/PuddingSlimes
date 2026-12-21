using UnityEngine;

namespace Pudding.Slimes
{
    // Flight ownership is persisted by PrincessFlight on SaveGame, never by a static flag.
    internal static class QueenFlight
    {
        internal static bool Called => PrincessFlight.Current?.QueenCalled==true;
        internal static bool Rescued => PrincessFlight.Current?.QueenRescued==true;
        internal static bool TryLaunch(int worldId) => PrincessFlight.Current?.RequestQueen(worldId)==true;

        internal static bool TryRescue(PrincessWreck wreck)
        {
            var flight=PrincessFlight.Current;
            if(!wreck || !flight || !wreck.Queen) return false;
            int worldId=wreck.GetMyWorldId();
            if(!flight.IsLanded(true,worldId)) return false;
            var prefab=Assets.TryGetPrefab(QueenConfig.ID);
            if(!prefab) return false;

            // The native 2x2 footprint can face either way. Check both halves of the
            // satellite before activating the queen, including after a saved inspection.
            int cell=PodLayout.Outlet(wreck.gameObject);
            if(!Grid.IsValidCellInWorld(cell,worldId)) return false;
            for(int dx=-1;dx<=1;dx++)
                for(int dy=0;dy<2;dy++)
                {
                    int c=Grid.OffsetCell(cell,dx,dy);
                    if(!Grid.IsValidCellInWorld(c,worldId) || Grid.Solid[c]) return false;
                }

            var queen=Util.KInstantiate(prefab,Grid.CellToPosCBC(cell,Grid.SceneLayer.Creatures));
            if(!queen) return false;
            // Claim the rescue before SetActive dispatches any spawn listeners.
            queen.GetComponent<PrincessCare>().MarkRescued();
            flight.Rescued(true);
            queen.SetActive(true);
            return true;
        }
    }
}
