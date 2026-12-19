using System;
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Animates PortalArrival and PortalReturn arches and handles Warlock interaction on PortalReturn.
    /// </summary>
    public class GardenPortal : MonoBehaviour
    {
        public static event Action ReturnRequested;

        public bool isReturnPortal;
        public string returnSceneName = "Island";
        public float interactRadius = 4.6f;
        public float stepThroughRadius = 1.45f;
        public Transform outerRing;
        public Transform innerRing;
        public Light portalLight;
        public float baseLightIntensity = 3.2f;

        Transform player;
        float graceTimer = 2.0f;
        float cooldownTimer;
        float seed;

        void Start()
        {
            seed = transform.position.x * 0.37f + transform.position.z * 0.19f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (outerRing != null)
                outerRing.Rotate(Vector3.forward, (isReturnPortal ? -22f : 18f) * dt, Space.Self);
            if (innerRing != null)
                innerRing.Rotate(Vector3.forward, (isReturnPortal ? 36f : -30f) * dt, Space.Self);
            if (portalLight != null)
                portalLight.intensity = baseLightIntensity * (0.86f + 0.14f * Mathf.Sin(t * 2.4f + seed));

            if (!isReturnPortal) return;

            if (graceTimer > 0f) { graceTimer -= dt; return; }
            if (cooldownTimer > 0f) { cooldownTimer -= dt; return; }

            if (player == null)
            {
                var wc = FindAnyObjectByType<WarlockController>();
                if (wc != null) player = wc.transform;
                else return;
            }

            Vector3 delta = player.position - transform.position;
            delta.y *= 0.45f;
            float dist = delta.magnitude;

            // Going home is the castle gateway's job (RealmGate): walking into this arch, where the
            // RealmReturn marker is, takes the warlock back to the great hall. This only shows the way.
            if (dist < interactRadius)
                GardenPlaceHud.PortalPrompt = RealmGate.InRealm
                    ? "Walk into the arch to return to Haven Isle"
                    : "This arch leads home when you come through the castle gateway";
        }
    }
}
