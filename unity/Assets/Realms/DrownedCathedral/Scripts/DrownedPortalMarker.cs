using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Visual beacon and proximity prompt for the cathedral's RealmReturn gateway arch.
    /// Walking within 2.2 m of RealmReturn triggers Elsewhere.RealmGate to return to the castle.
    /// </summary>
    public class DrownedPortalMarker : MonoBehaviour
    {
        public Light portalLight;
        public float promptRadius = 5.8f;

        public string ActivePrompt { get; private set; } = "";

        public void UpdatePrompt(Transform player, bool standalone)
        {
            if (portalLight != null)
            {
                portalLight.intensity = 3.2f + 0.7f * Mathf.Sin(Time.time * 2.5f);
            }

            if (player == null)
            {
                ActivePrompt = "";
                return;
            }

            float d = Vector3.Distance(player.position, transform.position);
            if (d <= promptRadius)
            {
                ActivePrompt = standalone
                    ? "Return Archway to Haven Isle Castle Gateway (step into the veil via RealmGate)"
                    : "Step through the violet archway to return to the Castle Gateway";
            }
            else
            {
                ActivePrompt = "";
            }
        }
    }
}
