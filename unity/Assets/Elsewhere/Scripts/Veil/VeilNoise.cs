using System;
using UnityEngine;

namespace Elsewhere.Veil
{
    /// <summary>
    /// One tiling noise texture shared by the GPU and the CPU (noise.js), so the clouds the shaders draw and
    /// the clouds the flight feels (whiteout, buffeting, cloud puffs) are the same clouds.
    /// R: cloud coverage, G: land masses (seen from orbit), B: fine detail, A: city speckle.
    /// </summary>
    public static class VeilNoise
    {
        public const int N = 512;
        static byte[] data;
        static Texture2D tex;

        // Cloud scale and wind: the shader gets the same numbers (_VCloudScale, _VWind).
        public const float ScaleA = 1 / 26000f, ScaleB = 1 / 7000f;
        public static readonly Vector2 WindA = new Vector2(3.2f, 1.1f), WindB = new Vector2(5.5f, 2.0f);

        static Func<double> Rng(uint seed)
        {
            uint s = seed;
            return () => (s = s * 1664525u + 1013904223u) / 4294967296.0;
        }

        static Func<double, double, double> Lattice(int period, uint seed)
        {
            var r = Rng(seed);
            var g = new double[period * period];
            for (int i = 0; i < g.Length; i++) g[i] = r();
            return (x, y) =>
            {
                double fx = x * period, fy = y * period;
                double ix = Math.Floor(fx), iy = Math.Floor(fy);
                double tx = fx - ix, ty = fy - iy;
                tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
                int x0 = (((int)ix % period) + period) % period, y0 = (((int)iy % period) + period) % period;
                int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
                double a = g[y0 * period + x0], b = g[y0 * period + x1], c = g[y1 * period + x0], d = g[y1 * period + x1];
                return a + (b - a) * tx + (c - a) * ty + (a - b - c + d) * tx * ty;
            };
        }

        static Func<double, double, double> Fbm(int[] periods, uint seed)
        {
            var ls = new Func<double, double, double>[periods.Length];
            for (int i = 0; i < periods.Length; i++) ls[i] = Lattice(periods[i], seed + (uint)(i * 101));
            return (x, y) =>
            {
                double s = 0, a = 0.5, n = 0;
                foreach (var l in ls) { s += l(x, y) * a; n += a; a *= 0.5; }
                return s / n;
            };
        }

        static byte B(double v) => (byte)Math.Max(0, Math.Min(255, v));

        static void Make()
        {
            if (data != null) return;
            data = new byte[N * N * 4];
            var cloud = Fbm(new[] { 4, 8, 16, 32, 64, 128 }, 7);
            var landN = Fbm(new[] { 3, 6, 12, 24, 48, 96 }, 911);
            var detail = Fbm(new[] { 16, 32, 64, 128, 256 }, 3331);
            var speck = Lattice(256, 77);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    double u = x / (double)N, v = y / (double)N; int i = (y * N + x) * 4;
                    double c = cloud(u, v);
                    data[i] = B((c - 0.5) * 2.4 * 255 + 128);           // stretched: clear holes and clear decks
                    data[i + 1] = B((landN(u, v) - 0.5) * 2.6 * 255 + 128);
                    data[i + 2] = B(detail(u, v) * 255);
                    double s = speck(u, v);
                    data[i + 3] = s > 0.72 ? B(Math.Min(255, (s - 0.72) * 900)) : (byte)0;
                }
        }

        public static Texture2D Texture
        {
            get
            {
                if (tex) return tex;
                Make();
                tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Veil noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                tex.SetPixelData(data, 0);
                tex.Apply(true, false);
                return tex;
            }
        }

        /// <summary>Bilinear sample of one channel at texture coords (u, v), wrapping. 0..1.</summary>
        public static float Sample(double u, double v, int ch)
        {
            Make();
            double fx = (u - Math.Floor(u)) * N - 0.5, fy = (v - Math.Floor(v)) * N - 0.5;
            double ix = Math.Floor(fx), iy = Math.Floor(fy);
            double tx = fx - ix, ty = fy - iy;
            int W(int a) => ((a % N) + N) % N;
            double G(int xx, int yy) => data[(W(yy) * N + W(xx)) * 4 + ch] / 255.0;
            int X = (int)ix, Y = (int)iy;
            double a0 = G(X, Y), b = G(X + 1, Y), c = G(X, Y + 1), d = G(X + 1, Y + 1);
            return (float)(a0 + (b - a0) * tx + (c - a0) * ty + (a0 - b - c + d) * tx * ty);
        }

        /// <summary>Cloud coverage at plan (x, z) and time t, 0..1. Matches cloudCov() in VeilCommon.hlsl.</summary>
        public static float CloudCov(double x, double z, double t)
        {
            float a = Sample((x + WindA.x * t) * ScaleA, (z + WindA.y * t) * ScaleA, 0);
            float b = Sample((x + WindB.x * t) * ScaleB + 0.37, (z + WindB.y * t) * ScaleB + 0.61, 0);
            return a * 0.72f + b * 0.38f - 0.05f;
        }

        /// <summary>Density inside the cloud slab: f = 0 at the base, 1 at the top.</summary>
        public static float SlabDensity(float cov, float f) => cov - (0.6f + 0.3f * Mathf.Pow(2 * f - 1, 2) + 0.06f * f);
    }
}
