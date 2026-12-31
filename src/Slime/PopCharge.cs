using KSerialization;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // Legacy saves and discharges pending the next safe simulation tick.
        [Serialize] private bool popCharged;
        internal bool PopCharged => species==Species.ChargedPop || (popCharged && species?.Key=="Pop");

        internal static int ChargeNearbyPops(int center)
        {
            int converted=0;
            // Defer replacement until after this live brain collection has finished iterating.
            foreach(var brain in Components.Brains.Items){
                if(!brain || !brain.gameObject.activeInHierarchy ||
                    !brain.TryGetComponent<SlimeLife>(out var target) || target.species?.Key!="Pop" ||
                    target.popCharged || target.Held || target.deathStarted || target.paid ||
                    target.gameObject.HasTag(GameTags.Dead) || target.gameObject.HasTag(GameTags.Dying))continue;
                int c=Grid.PosToCell(target.gameObject);
                if(!StaticCharge.Reaches(center,c))continue;
                target.popCharged=true;
                converted++;
                LightningEffects.Connect(center,target.gameObject,target.baby);
            }
            return converted;
        }

    }
}
