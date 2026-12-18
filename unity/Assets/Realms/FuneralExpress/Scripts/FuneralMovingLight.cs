using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Races eerie wayside signal beacons along the viaduct past the train at full speed,
    /// sweeping dynamic streaks of moving light across the carriage roofs, wet iron rivets,
    /// stained glass windows, and the warlock.
    /// </summary>
    public class FuneralMovingLight : MonoBehaviour
    {
        public FuneralTrainMotion trainMotion;
        public Light sweepingLight;
        public Transform lanternOrb;

        public float loopLength = 220f;
        public float startZ = 145f;
        public float lateralX = -5.6f;
        public float heightY = 10.4f;
        public float baseIntensity = 9.5f;
        public bool alternateSides = true;

        int lastCycle = -1;

        void Update()
        {
            float scroll = trainMotion != null ? trainMotion.TrackScroll : Time.time * 38f;
            float cycleFloat = scroll / Mathf.Max(10f, loopLength);
            int cycle = Mathf.FloorToInt(cycleFloat);
            float frac = cycleFloat - cycle;

            float side = (alternateSides && (cycle % 2 != 0)) ? -1f : 1f;
            float z = startZ - frac * loopLength;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 5.2f);

            // Fade smoothly at extreme ends of the sweep so light never pops in/out
            float edgeFade = Mathf.Clamp01(frac * 10f) * Mathf.Clamp01((1f - frac) * 10f);

            Vector3 pos = new Vector3(lateralX * side, heightY + Mathf.Sin(frac * Mathf.PI) * 0.6f, z);
            transform.position = pos;

            if (sweepingLight != null)
                sweepingLight.intensity = baseIntensity * pulse * edgeFade;

            if (lanternOrb != null)
            {
                float s = 0.85f + 0.25f * pulse;
                lanternOrb.localScale = Vector3.one * s;
            }

            if (cycle != lastCycle)
                lastCycle = cycle;
        }
    }
}
