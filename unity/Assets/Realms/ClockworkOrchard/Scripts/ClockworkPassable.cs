using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Serializable pass-through marker for Clockwork Orchard prefabs and scene objects.
    /// Bridges onto Elsewhere.Passable at runtime so Elsewhere.ColliderAudit recognises
    /// sun halos, portal veils, quest light plumes, and floating familiars/moths cleanly.
    /// </summary>
    public class ClockworkPassable : MonoBehaviour
    {
        public string reason = "passable clockwork effect";

        public void EnsurePassable()
        {
            var p = GetComponent<Passable>();
            if (p == null) p = gameObject.AddComponent<Passable>();
            p.why = reason;
        }
    }
}
