using UnityEngine;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// The noise the cloud shaders use, done the same way on the CPU (in floats, like the GPU), so the
    /// puffs, the far sheet, the light on the sea and the "am I in a cloud" test all agree.
    /// The matching HLSL is in Resources/Welkin/WelkinCommon.hlsl.
    /// </summary>
    public static class WelkinNoise
    {
        static float Fract(float x) => x - Mathf.Floor(x);
        public static float H2(float x, float y) => Fract(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f);

        public static float VNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            float ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy);
            float a = H2(ix, iy), b = H2(ix + 1, iy), c = H2(ix, iy + 1), d = H2(ix + 1, iy + 1);
            return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
        }

        public static float Fbm(float x, float y)
        {
            float s = 0, a = 0.5f;
            for (int i = 0; i < 4; i++) { s += a * VNoise(x, y); x = x * 2.03f + 17.1f; y = y * 2.03f + 9.2f; a *= 0.5f; }
            return s;
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Cloud cover 0..1: mostly covered, with rivers of open sky, and clearer round the isle.</summary>
        public static float Cover(float x, float z)
        {
            return Smooth(0.30f, 0.52f, Fbm(x / 1700f + 3.3f, z / 1700f - 1.7f))
                   * (0.35f + 0.65f * Smooth(900f, 3200f, Mathf.Sqrt(x * x + z * z)));
        }

        /// <summary>Haven Isle's stand-in ground height (metres; -20 means open sea).</summary>
        public static float IsleH(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z) / WelkinArt.IsleR;
            if (r > 1.15f) return -20f;
            float b = Mathf.Max(0f, 1f - r * r);
            return 78f * Mathf.Pow(b, 1.25f) + (VNoise(x / 40f, z / 40f) - 0.5f) * 14f * b - 6f + (r > 1f ? -14f * (r - 1f) : 0f);
        }
    }
}
