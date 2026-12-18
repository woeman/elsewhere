using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Lightweight draft-reactive flame shimmer for candle groups and optional flicker light.
    /// </summary>
    public class FuneralCandleFlicker : MonoBehaviour
    {
        public Transform[] flames;
        public Light optionalLight;
        public float baseIntensity = 2.4f;
        public float flickerAmount = 0.28f;
        public float seedOffset;

        Vector3[] baseScales;

        void Start()
        {
            if (flames != null)
            {
                baseScales = new Vector3[flames.Length];
                for (int i = 0; i < flames.Length; i++)
                {
                    if (flames[i] != null)
                        baseScales[i] = flames[i].localScale;
                }
            }
        }

        void Update()
        {
            float t = Time.time;
            float gust = Mathf.Sin(t * 1.85f) * Mathf.Max(0f, Mathf.Sin(t * 0.41f + seedOffset));

            if (flames != null && baseScales != null)
            {
                for (int i = 0; i < flames.Length; i++)
                {
                    Transform fl = flames[i];
                    if (fl == null) continue;
                    float s = seedOffset + i * 2.17f;
                    float flk = Mathf.Sin(t * 13.5f + s) * 0.14f + Mathf.Cos(t * 21.1f + s * 1.7f) * 0.08f;
                    Vector3 bs = baseScales[i];
                    fl.localScale = new Vector3(
                        bs.x * (0.94f + flk * 0.28f),
                        bs.y * (1.0f + flk * 0.45f - Mathf.Abs(gust) * 0.15f),
                        bs.z * (0.94f + flk * 0.28f));
                    fl.localRotation = Quaternion.Euler(gust * 12f, 0f, -gust * 18f);
                }
            }

            if (optionalLight != null)
            {
                float lf = Mathf.Sin(t * 12.3f + seedOffset) * 0.6f + Mathf.Cos(t * 19.7f + seedOffset) * 0.4f;
                optionalLight.intensity = baseIntensity + lf * flickerAmount + gust * 0.22f;
            }
        }
    }
}
