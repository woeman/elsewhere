using System;
using UnityEngine;
using UnityEngine.SceneManagement;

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

            if (dist < interactRadius)
            {
                GardenPlaceHud.PortalPrompt = "E / X: Step through PortalReturn to Haven Isle";
                if (WarlockInput.Interact || dist < stepThroughRadius)
                {
                    TriggerReturn();
                }
            }
        }

        void TriggerReturn()
        {
            cooldownTimer = 3.5f;
            ReturnRequested?.Invoke();

            var audioSys = FindAnyObjectByType<GardenAudio>();
            if (audioSys != null) audioSys.PlayPortalChime();

            if (!string.IsNullOrEmpty(returnSceneName) && Application.CanStreamedLevelBeLoaded(returnSceneName))
            {
                SceneManager.LoadScene(returnSceneName);
            }
            else
            {
                GardenPlaceHud.ShowToast("The portal shimmers toward Haven Isle's castle...");
            }
        }
    }
}
