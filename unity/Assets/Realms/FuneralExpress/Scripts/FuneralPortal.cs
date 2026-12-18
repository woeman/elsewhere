using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// The arrival and return arches (the RealmArrival and RealmReturn markers).
    /// Gently animates the gothic runic rings and, at the return arch, tells the warlock the way home.
    /// </summary>
    public class FuneralPortal : MonoBehaviour
    {
        public bool isReturnPortal;
        public float interactRadius = 3.2f;
        public Transform rotatingRuneRing;
        public Light portalLight;
        public float baseLightIntensity = 3.6f;

        public string ActivePrompt { get; private set; }
        public string StatusMessage { get; private set; }
        float statusTimer;

        Transform playerTransform;

        void Update()
        {
            float t = Time.time;
            if (rotatingRuneRing != null)
                rotatingRuneRing.localRotation = Quaternion.Euler(0f, 0f, t * (isReturnPortal ? -26f : 22f));

            if (portalLight != null)
                portalLight.intensity = baseLightIntensity + Mathf.Sin(t * 2.7f) * 0.55f;

            if (statusTimer > 0f)
            {
                statusTimer -= Time.deltaTime;
                if (statusTimer <= 0f) StatusMessage = "";
            }

            ActivePrompt = "";
            if (!isReturnPortal) return;

            if (playerTransform == null)
            {
                var ctl = WarlockController.Current != null ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
                if (ctl != null) playerTransform = ctl.transform;
            }
            if (playerTransform == null) return;

            // Going home is the castle gateway's job (RealmGate): walking into this arch, the RealmReturn
            // marker, takes the warlock back to the great hall. This only shows the way.
            float d = Vector3.Distance(playerTransform.position, transform.position);
            if (d <= interactRadius)
                ActivePrompt = RealmGate.InRealm
                    ? "Walk into the arch to return to Haven Isle"
                    : "This arch leads home when you come through the castle gateway";
        }
    }
}
