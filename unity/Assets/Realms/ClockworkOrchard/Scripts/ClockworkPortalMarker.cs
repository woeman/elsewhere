using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Visual beacon, turning portal gear rings, and proximity prompt for the orchard's RealmReturn arch.
    /// Walking within 2.2 m returns the warlock to Haven Isle's castle gateway via Elsewhere.RealmGate.
    /// </summary>
    public class ClockworkPortalMarker : MonoBehaviour
    {
        public Transform outerGearRing;
        public Light portalLight;
        public float promptRadius = 5.8f;

        public string ActivePrompt { get; private set; } = "";

        public void UpdateMarker(Transform player, bool standalone, float dt)
        {
            if (outerGearRing != null)
                outerGearRing.Rotate(Vector3.forward, 14f * dt, Space.Self);

            if (portalLight != null)
                portalLight.intensity = 3.1f + 0.6f * Mathf.Sin(Time.time * 2.2f);

            if (player == null)
            {
                ActivePrompt = "";
                return;
            }

            float d = Vector3.Distance(player.position, transform.position);
            if (d <= promptRadius)
            {
                ActivePrompt = standalone
                    ? "Brass Return Archway to Haven Isle Castle Gateway (step into the veil via RealmGate)"
                    : "Step through the brass clockwork arch to return to the Castle Gateway";
            }
            else
            {
                ActivePrompt = "";
            }
        }
    }
}
