using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Serializable pass-through marker for Drowned Cathedral prefabs and scene objects.
    /// Bridges onto Elsewhere.Passable at runtime so Elsewhere.ColliderAudit recognises
    /// water surfaces, light shafts, portal veils, and glow rings with zero missing scripts.
    /// </summary>
    public class DrownedPassable : MonoBehaviour
    {
        public string reason = "passable realm effect";

        public void EnsurePassable()
        {
            var p = GetComponent<Passable>();
            if (p == null) p = gameObject.AddComponent<Passable>();
            p.why = reason;
        }
    }
}
