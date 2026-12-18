using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Periodically glides the ghostly parallel Sister Funeral Express along the starboard
    /// viaduct (X = +16.5m) with glowing golden volumetric fog-beams cutting through the mist.
    /// </summary>
    public class FuneralSisterExpress : MonoBehaviour
    {
        public float viaductX = 16.5f;
        public float approachStartZ = -210f;
        public float departEndZ = 240f;
        public float idleDuration = 22f;
        public float alongsideDuration = 20f;
        public float passSpeed = 28f;

        enum Phase { Idle, Approaching, Alongside, Departing }
        Phase phase = Phase.Approaching;
        float timer;
        float zOffset = -150f;

        void Start()
        {
            // Begin with an eerie first pass shortly after arrival so players see the Sister Express!
            phase = Phase.Approaching;
            zOffset = -155f;
            ApplyPos();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            switch (phase)
            {
                case Phase.Idle:
                    timer += dt;
                    if (timer >= idleDuration)
                    {
                        timer = 0f;
                        zOffset = approachStartZ;
                        phase = Phase.Approaching;
                        SetVisible(true);
                    }
                    break;

                case Phase.Approaching:
                    zOffset += passSpeed * dt;
                    if (zOffset >= 0f)
                    {
                        zOffset = 0f;
                        timer = 0f;
                        phase = Phase.Alongside;
                    }
                    break;

                case Phase.Alongside:
                    timer += dt;
                    zOffset = Mathf.Sin(t * 0.52f) * 2.2f;
                    if (timer >= alongsideDuration)
                        phase = Phase.Departing;
                    break;

                case Phase.Departing:
                    zOffset += passSpeed * 1.25f * dt;
                    if (zOffset >= departEndZ)
                    {
                        phase = Phase.Idle;
                        timer = 0f;
                        SetVisible(false);
                    }
                    break;
            }

            if (phase != Phase.Idle)
                ApplyPos();
        }

        void ApplyPos()
        {
            float t = Time.time;
            float roll = Mathf.Sin(t * 1.45f) * 1.05f;
            float heave = Mathf.Sin(t * 6.2f) * 0.03f;
            transform.localPosition = new Vector3(viaductX, heave, zOffset);
            transform.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        void SetVisible(bool on)
        {
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(on);
        }
    }
}
