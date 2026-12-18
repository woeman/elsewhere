using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Drives the rhythmic illusion of speed along the train itself: out-of-phase carriage
    /// sway and rail-joint heave, spinning driving &amp; bogie wheels, reciprocating brass
    /// coupling rods, roaring locomotive hearth flicker, and endless trailing ghostly coaches.
    /// </summary>
    public class FuneralTrainMotion : MonoBehaviour
    {
        [Header("Speed & Sway")]
        public float trainSpeed = 38f;
        public float rollAmplitudeDeg = 0.85f;
        public float heaveAmplitude = 0.032f;

        [Header("Train Sections (Rear to Front)")]
        public Transform[] swayingSections;
        public float[] sectionBaseY;
        public float[] sectionPhaseZ;

        [Header("Wheels & Coupling Rods")]
        public Transform[] driverWheels;
        public Transform[] bogieWheels;
        public Transform[] couplingRods;
        public Vector3[] rodBaseLocalPos;

        [Header("Locomotive Furnace")]
        public Light hearthLight;
        public float hearthBaseIntensity = 4.5f;

        [Header("Endless Trailing Serpent")]
        public Transform[] trailingCoaches;

        public float TrackScroll { get; private set; }

        void Start()
        {
            if (swayingSections != null && (sectionBaseY == null || sectionBaseY.Length != swayingSections.Length))
            {
                sectionBaseY = new float[swayingSections.Length];
                sectionPhaseZ = new float[swayingSections.Length];
                for (int i = 0; i < swayingSections.Length; i++)
                {
                    if (swayingSections[i] == null) continue;
                    sectionBaseY[i] = swayingSections[i].localPosition.y;
                    sectionPhaseZ[i] = swayingSections[i].localPosition.z;
                }
            }

            if (couplingRods != null && (rodBaseLocalPos == null || rodBaseLocalPos.Length != couplingRods.Length))
            {
                rodBaseLocalPos = new Vector3[couplingRods.Length];
                for (int i = 0; i < couplingRods.Length; i++)
                {
                    if (couplingRods[i] != null)
                        rodBaseLocalPos[i] = couplingRods[i].localPosition;
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            TrackScroll += trainSpeed * dt;

            // 1. Out-of-phase carriage sway & rail-joint impulse heave
            if (swayingSections != null)
            {
                for (int i = 0; i < swayingSections.Length; i++)
                {
                    Transform sec = swayingSections[i];
                    if (sec == null) continue;

                    float phaseZ = sectionPhaseZ != null && i < sectionPhaseZ.Length ? sectionPhaseZ[i] : i * 28f;
                    float jointFrac = Mathf.Repeat((TrackScroll - phaseZ) / 14f, 1f);
                    float heave = Mathf.Exp(-jointFrac * 8.5f) * Mathf.Sin(jointFrac * Mathf.PI * 5f) * heaveAmplitude;
                    float roll = Mathf.Sin(TrackScroll * 0.048f + i * 0.85f) * rollAmplitudeDeg
                               + Mathf.Sin(t * 1.15f + i * 1.3f) * (rollAmplitudeDeg * 0.28f);

                    Vector3 lp = sec.localPosition;
                    lp.y = (sectionBaseY != null && i < sectionBaseY.Length ? sectionBaseY[i] : 0f) + heave;
                    sec.localPosition = lp;
                    sec.localRotation = Quaternion.Euler(0f, 0f, roll);
                }
            }

            // 2. Spinning locomotive driving wheels (radius ~1.7m)
            float driverDeg = (TrackScroll / 1.7f) * Mathf.Rad2Deg;
            if (driverWheels != null)
            {
                Quaternion qDriver = Quaternion.Euler(driverDeg, 0f, 0f);
                for (int i = 0; i < driverWheels.Length; i++)
                {
                    if (driverWheels[i] != null)
                        driverWheels[i].localRotation = qDriver;
                }
            }

            // 3. Spinning carriage bogie wheels (radius ~0.78m)
            float bogieDeg = (TrackScroll / 0.78f) * Mathf.Rad2Deg;
            if (bogieWheels != null)
            {
                Quaternion qBogie = Quaternion.Euler(bogieDeg, 0f, 0f);
                for (int i = 0; i < bogieWheels.Length; i++)
                {
                    if (bogieWheels[i] != null)
                        bogieWheels[i].localRotation = qBogie;
                }
            }

            // 4. Reciprocating brass coupling rods driven by wheel crank
            if (couplingRods != null && rodBaseLocalPos != null)
            {
                float crankRad = TrackScroll / 1.7f;
                for (int i = 0; i < couplingRods.Length; i++)
                {
                    if (couplingRods[i] == null || i >= rodBaseLocalPos.Length) continue;
                    float phase = (i % 2 == 0) ? 0f : Mathf.PI;
                    Vector3 bp = rodBaseLocalPos[i];
                    bp.z += Mathf.Cos(crankRad + phase) * 0.62f;
                    bp.y += Mathf.Sin(crankRad + phase) * 0.34f;
                    couplingRods[i].localPosition = bp;
                }
            }

            // 5. Flickering roaring furnace hearth inside the cathedral cab
            if (hearthLight != null)
            {
                hearthLight.intensity = hearthBaseIntensity
                    + Mathf.Sin(t * 11.7f) * 0.65f
                    + Mathf.Cos(t * 19.3f) * 0.38f;
            }

            // 6. Endless trailing serpentine coaches receding behind the Rear Veranda (-Z)
            if (trailingCoaches != null)
            {
                int n = trailingCoaches.Length;
                for (int i = 0; i < n; i++)
                {
                    Transform tc = trailingCoaches[i];
                    if (tc == null) continue;
                    float f = (float)(i + 1) / Mathf.Max(1, n);
                    float z = -84f - i * 26f;
                    float cx = Mathf.Sin(i * 0.14f + t * 0.16f) * (6f + f * 92f);
                    float cy = Mathf.Sin(i * 0.09f - t * 0.11f) * (f * 8.5f);
                    float yaw = -Mathf.Cos(i * 0.14f + t * 0.16f) * (6f + f * 18f);
                    tc.localPosition = new Vector3(cx, cy, z);
                    tc.localRotation = Quaternion.Euler(0f, yaw, Mathf.Sin(t * 0.8f + i) * 1.4f);
                }
            }
        }
    }
}
