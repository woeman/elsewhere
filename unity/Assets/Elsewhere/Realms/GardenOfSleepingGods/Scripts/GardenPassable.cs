using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Standalone single-class marker safe for serialization inside .prefab files.
    /// GardenRealmController bridges every GardenPassable to Elsewhere.Passable at runtime
    /// before running ColliderAudit so foliage, light shafts, water, and petals pass cleanly.
    /// </summary>
    public class GardenPassable : MonoBehaviour
    {
        public string why = "passable garden foliage or atmosphere";
    }
}
