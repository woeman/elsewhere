using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Interactive behaviour for PortalArrival and PortalReturn.
    /// Gently animates the gothic runic rings and lets the warlock interact with PortalReturn
    /// (E / X) to return to Haven Isle when present in Build Settings.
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
                var ctl = FindAnyObjectByType<WarlockController>();
                if (ctl != null) playerTransform = ctl.transform;
            }
            if (playerTransform == null) return;

            float d = Vector3.Distance(playerTransform.position, transform.position);
            if (d <= interactRadius)
            {
                ActivePrompt = "E / X — Step through Return Portal to Haven Isle";
                if (WarlockInput.Interact)
                    TriggerReturn();
            }
        }

        void TriggerReturn()
        {
            // If Haven Isle / Island scene is registered in Build Settings, load it seamlessly.
            int count = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < count; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (path.EndsWith("Island.unity") || path.Contains("HavenIsle"))
                {
                    SceneManager.LoadScene(i);
                    return;
                }
            }

            StatusMessage = "The Return Portal hums with castle hearthlight — Haven Isle awaits.";
            statusTimer = 4.5f;
        }
    }
}
