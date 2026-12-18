using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Pocket-watch orchard fruit: a sculpted bivalve brass fruit whose hinged upper dome springs open
    /// like a pocket watch to reveal an illuminated enamel clock face, whirling brass hands, and a
    /// glowing opal/ruby Chronos-Nectar core. Supports both continuous idle harvesting and the
    /// Gardener Automaton's 3 Meridian Mainspring quest pickups.
    /// </summary>
    public class ClockworkWatchFruit : MonoBehaviour
    {
        public string fruitTitle = "Pocket-Watch Fruit";
        public bool isQuestMainspring;
        public string mainspringName = "";

        public Transform lidPivot;
        public Transform minuteHand;
        public Transform hourHand;
        public Transform jewelCore;
        public Light coreLight;
        public MeshRenderer coreRenderer;

        public float openDuration = 7.5f;
        public float closedDuration = 6.0f;
        public float interactRadius = 4.2f;

        public bool IsOpen { get; private set; }
        public bool IsQuestCollected { get; private set; }
        public bool ReadyToHarvest => IsOpen && harvestCooldown <= 0f;
        public bool ForceGoldenBloom { get; set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        float cycleTimer;
        float lidAngle;
        float harvestCooldown;
        float swayPhase;
        Vector3 baseLocalPos;
        MaterialPropertyBlock propBlock;

        void Awake()
        {
            baseLocalPos = transform.localPosition;
            Vector3 p = transform.position;
            swayPhase = Mathf.Abs(p.x * 1.13f + p.z * 0.71f) % 6.2831f;
            cycleTimer = (Mathf.Abs(p.x * 0.91f + p.z * 1.43f) % (openDuration + closedDuration));
            IsOpen = isQuestMainspring || cycleTimer < openDuration;
            propBlock = new MaterialPropertyBlock();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (harvestCooldown > 0f) harvestCooldown -= dt;

            // Gentle breeze sway on hanging stem
            swayPhase += dt * 1.35f;
            transform.localPosition = baseLocalPos + new Vector3(Mathf.Sin(swayPhase) * 0.04f, Mathf.Cos(swayPhase * 1.3f) * 0.03f, 0f);

            if (ForceGoldenBloom || (isQuestMainspring && !IsQuestCollected))
            {
                IsOpen = true;
            }
            else
            {
                cycleTimer += dt;
                float limit = IsOpen ? openDuration : closedDuration;
                if (cycleTimer >= limit)
                {
                    cycleTimer = 0f;
                    IsOpen = !IsOpen;
                }
            }

            // Spring-hinged pocket-watch lid animation (0 deg closed -> 108 deg popped open!)
            float targetLid = IsOpen ? 108f : 0f;
            lidAngle = Mathf.Lerp(lidAngle, targetLid, 1f - Mathf.Exp(-7.5f * dt));
            if (lidPivot != null)
                lidPivot.localRotation = Quaternion.Euler(-lidAngle, 0f, 0f);

            // Whirling pocket-watch hands tick faster while open
            float handRate = IsOpen ? 68f : 12f;
            if (minuteHand != null) minuteHand.Rotate(Vector3.up, handRate * dt, Space.Self);
            if (hourHand != null) hourHand.Rotate(Vector3.up, (handRate / 12f) * dt, Space.Self);

            // Glowing opal-cyan or golden-ruby jewel core inside the open watch fruit
            float openT = Mathf.Clamp01(lidAngle / 95f);
            float pulse = 0.85f + 0.20f * Mathf.Sin(Time.time * 3.2f + swayPhase);
            if (jewelCore != null)
            {
                float s = IsQuestCollected ? 0.35f : Mathf.Lerp(0.65f, 1.15f, openT);
                jewelCore.localScale = Vector3.one * s;
                jewelCore.Rotate(Vector3.up, 42f * dt, Space.Self);
            }
            if (coreLight != null)
            {
                coreLight.intensity = (isQuestMainspring && !IsQuestCollected ? 3.4f : 1.8f) * openT * pulse;
                coreLight.color = isQuestMainspring ? ClockworkPalette.SunsetGold : ClockworkPalette.OpalCyan;
            }
            if (coreRenderer != null)
            {
                coreRenderer.GetPropertyBlock(propBlock);
                Color em = (isQuestMainspring && !IsQuestCollected)
                    ? ClockworkPalette.SunsetGold * (2.6f * openT * pulse)
                    : ClockworkPalette.OpalCyan * (2.0f * openT * pulse);
                propBlock.SetColor(EmissionId, em);
                coreRenderer.SetPropertyBlock(propBlock);
            }
        }

        public bool HarvestNectar(ClockworkAudio audio)
        {
            if (harvestCooldown > 0f) return false;
            IsOpen = true;
            cycleTimer = 0f;
            harvestCooldown = 6.5f;
            if (audio != null) audio.PlayWatchOpen();
            return true;
        }

        public bool CollectQuestMainspring(ClockworkAudio audio)
        {
            if (!isQuestMainspring || IsQuestCollected) return false;
            IsQuestCollected = true;
            harvestCooldown = 4f;
            if (audio != null) audio.PlayWatchOpen();
            return true;
        }
    }
}
