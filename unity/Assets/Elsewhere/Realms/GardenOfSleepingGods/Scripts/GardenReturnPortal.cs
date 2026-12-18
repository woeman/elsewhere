using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Return portal inside The Garden of Sleeping Gods.
    /// Uses the exact same E key (WarlockInput.Interact) as the castle obsidian portal
    /// AND remains 100% compatible with RealmGate's RealmReturn marker.
    /// Resets sky, camera clear flags, post-processing, and lighting before returning home.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class GardenReturnPortal : MonoBehaviour
    {
        public Transform realmReturnMarker;
        public GardenRealmController realmController;
        public Light portalLight;
        public float interactRadius = 6.2f;
        public float baseLightIntensity = 24f;
        public float nearLightIntensity = 44f;

        float timeInRealm;
        bool pendingReturn;
        string activePrompt = "";

        const float RealmGateGraceSeconds = 2.08f;

        void OnEnable()
        {
            timeInRealm = 0f;
            pendingReturn = false;
        }

        void Update()
        {
            timeInRealm += Time.deltaTime;

            var warlock = WarlockController.Current;
            if (warlock == null) return;

            Transform marker = realmReturnMarker != null ? realmReturnMarker : transform;
            Vector3 delta = warlock.transform.position - marker.position;
            delta.y *= 0.5f;
            float dist = delta.magnitude;

            if (pendingReturn)
            {
                if (timeInRealm >= RealmGateGraceSeconds)
                    ExecuteReturnHome(warlock, marker.position);
                return;
            }

            bool near = dist <= interactRadius;
            if (portalLight != null)
            {
                float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 2.2f);
                float target = near ? nearLightIntensity : baseLightIntensity;
                portalLight.intensity = Mathf.Lerp(portalLight.intensity, target * pulse, 5f * Time.deltaTime);
            }

            if (!near)
            {
                ClearPrompt();
                return;
            }

            ShowPrompt("E: step through the portal back to Haven Isle");

            if (WarlockInput.Interact)
            {
                if (timeInRealm >= RealmGateGraceSeconds)
                    ExecuteReturnHome(warlock, marker.position);
                else
                    pendingReturn = true;
            }
        }

        void ExecuteReturnHome(WarlockController warlock, Vector3 returnPoint)
        {
            pendingReturn = false;
            ClearPrompt();

            if (realmController != null)
                realmController.RestoreHomeAtmosphere();

            // Stepping onto RealmReturn triggers RealmGate.GoHome(warlock) cleanly on the next tick,
            // unloading GardenOfSleepingGods and placing the warlock back at the castle obsidian arch.
            if (RealmGate.InRealm && warlock != null)
                warlock.Teleport(returnPoint);
        }

        void ShowPrompt(string text)
        {
            activePrompt = text;
            PlaceHud.Prompt = text;
        }

        void ClearPrompt()
        {
            if (activePrompt.Length > 0 && PlaceHud.Prompt == activePrompt)
                PlaceHud.Prompt = "";
            activePrompt = "";
        }

        void OnDisable()
        {
            ClearPrompt();
        }
    }
}
