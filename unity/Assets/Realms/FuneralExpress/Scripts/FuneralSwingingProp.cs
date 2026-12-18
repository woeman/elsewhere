using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Smooth pendulum sway for hanging chandeliers, exterior brass lanterns, mourning drapes,
    /// sympathetic leaning armour suits, and gently turning grimoire folio pages.
    /// </summary>
    public class FuneralSwingingProp : MonoBehaviour
    {
        public Vector3 swayAmplitudeDeg = new Vector3(2.2f, 0f, 5.5f);
        public float frequency = 1.85f;
        public float phaseOffset;
        public bool pageTurnMode;

        Quaternion baseLocalRot;

        void Start()
        {
            baseLocalRot = transform.localRotation;
        }

        void Update()
        {
            float t = Time.time;
            if (pageTurnMode)
            {
                float cyc = Mathf.Repeat(t / 10.5f, 1f);
                float ang;
                if (cyc < 0.25f)
                {
                    float u = cyc / 0.25f;
                    float s = u * u * (3f - 2f * u);
                    ang = Mathf.Lerp(4f, 174f, s);
                }
                else if (cyc < 0.80f)
                {
                    ang = 174f + Mathf.Sin(t * 1.5f) * 1.5f;
                }
                else
                {
                    float u = (cyc - 0.80f) / 0.20f;
                    float s = u * u * (3f - 2f * u);
                    ang = Mathf.Lerp(174f, 4f, s);
                }
                transform.localRotation = baseLocalRot * Quaternion.Euler(0f, 0f, ang);
                return;
            }

            float sx = Mathf.Cos(t * frequency * 0.78f + phaseOffset) * swayAmplitudeDeg.x;
            float sy = Mathf.Sin(t * frequency * 0.45f + phaseOffset) * swayAmplitudeDeg.y;
            float sz = Mathf.Sin(t * frequency + phaseOffset) * swayAmplitudeDeg.z;
            transform.localRotation = baseLocalRot * Quaternion.Euler(sx, sy, sz);
        }
    }
}
