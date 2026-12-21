using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Restrict the shortcut to a previously selected loose core under the cursor.
    // Regular click selection and all other hover-card groups remain untouched.
    [HarmonyPatch(typeof(SelectTool),nameof(SelectTool.OnLeftClickDown))]
    internal static class CoreCardSelection
    {
        private static bool Prefix(SelectTool __instance,Vector3 __0)
        {
            var current=__instance.selected;
            if(!current || !current.TryGetComponent<FadingCore>(out var stack)) return true;
            if(!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            {
                stack.Overview();
                return true;
            }
            int cell=Grid.PosToCell(__0);
            if(!Grid.IsValidCell(cell) || cell!=Grid.PosToCell(current) ||
                current.gameObject.HasTag(GameTags.Stored)) return true;

            // A merged pickup still has only one KSelectable. Index its portions
            // without spawning debris, splitting it or changing reservations.
            if(stack.NextPortion()) return false;
            var go=Grid.Objects[cell,(int)ObjectLayer.Pickupables];
            var first=go?go.GetComponent<Pickupable>():null;
            bool seen=false;
            KSelectable wrap=null;
            for(var n=first?.objectLayerListItem;n!=null;n=n.nextItem)
            {
                var p=n.pickupable;
                if(!p || p.wasAbsorbed || p.storage!=null || !p.gameObject.activeInHierarchy ||
                    p.gameObject.HasTag(GameTags.Stored) || !p.TryGetComponent<FadingCore>(out _) ||
                    !p.TryGetComponent<KSelectable>(out var candidate) || !candidate.IsSelectable) continue;
                if(candidate==current) {seen=true;continue;}
                if(seen) {__instance.Select(candidate);return false;}
                if(!wrap) wrap=candidate;
            }
            if(seen && wrap) {__instance.Select(wrap);return false;}
            // End the cycle on the overview of a single merged pile.
            return current.GetComponent<PrimaryElement>().Mass<=1f;
        }
    }
}
