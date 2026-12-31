using KSerialization;

namespace Pudding.Slimes
{
    // Save-compatible progress belongs to the crystal, even when moved between machines.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PopProgress : KMonoBehaviour
    {
        [Serialize] internal int failures = 0;
        // Legacy dish save field. Only the failure count transfers between reactors.
        [Serialize] internal float elapsed = 0f;
    }
}
