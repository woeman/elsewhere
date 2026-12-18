using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Serializable prefab marker for non-solid visual layers (draping lichen, canopy leaves,
    /// glowing mushroom gills, swirling portal vortexes, moving rings). Automatically attaches
    /// Elsewhere.Passable at startup and during scene construction so ColliderAudit verifies 0 missing colliders.
    /// </summary>
    public class GardenPassableTag : MonoBehaviour
    {
        public string reason = "decorative passable visual";

        void Awake()
        {
            EnsurePassable();
        }

        public void EnsurePassable()
        {
            var p = GetComponent<Passable>();
            if (p == null) p = gameObject.AddComponent<Passable>();
            p.why = reason;
        }
    }
}
