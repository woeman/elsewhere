using System;

namespace Elsewhere.Fray
{
    /// <summary>
    /// The Fray's seeded noise (preview/fray-ride/noise.js), bit for bit: the xorshift generator (with
    /// JavaScript's signed shift in the middle step) and 2D simplex noise on a seeded permutation, with
    /// fbm and ridged sums. Mechanics only.
    /// </summary>
    public static class FrayRng
    {
        public static Func<double> Make(long seed)
        {
            uint s = (uint)seed; if (s == 0) s = 1;
            return () =>
            {
                s ^= s << 13;
                int si = (int)s; si ^= si >> 17; s = (uint)si;
                s ^= s << 5;
                return s / 4294967296.0;
            };
        }

        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float a, float b, float v) { float t = Clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
        public static float AngDiff(float a, float b)
        {
            float d = b - a;
            while (d > MathF.PI) d -= 2 * MathF.PI;
            while (d < -MathF.PI) d += 2 * MathF.PI;
            return d;
        }
    }

    public class FrayNoise
    {
        readonly byte[] perm = new byte[512];
        static readonly int[] gx = { 1, -1, 1, -1, 1, -1, 0, 0 }, gy = { 1, 1, -1, -1, 0, 0, 1, -1 };
        static readonly double F2 = 0.5 * (Math.Sqrt(3) - 1), G2 = (3 - Math.Sqrt(3)) / 6;

        public FrayNoise(long seed)
        {
            var r = FrayRng.Make(seed * 9973 + 17);
            var p = new byte[256];
            for (int i = 0; i < 256; i++) p[i] = (byte)i;
            for (int i = 255; i > 0; i--) { int j = (int)(r() * (i + 1)); (p[i], p[j]) = (p[j], p[i]); }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
        }

        public double N2(double xin, double yin)
        {
            double s = (xin + yin) * F2;
            double i = Math.Floor(xin + s), j = Math.Floor(yin + s);
            double t = (i + j) * G2;
            double x0 = xin - (i - t), y0 = yin - (j - t);
            int i1 = x0 > y0 ? 1 : 0, j1 = x0 > y0 ? 0 : 1;
            double x1 = x0 - i1 + G2, y1 = y0 - j1 + G2, x2 = x0 - 1 + 2 * G2, y2 = y0 - 1 + 2 * G2;
            int ii = (int)((long)i & 255), jj = (int)((long)j & 255);
            double n = 0, tt; int g;
            tt = 0.5 - x0 * x0 - y0 * y0;
            if (tt > 0) { g = perm[ii + perm[jj]] & 7; tt *= tt; n += tt * tt * (gx[g] * x0 + gy[g] * y0); }
            tt = 0.5 - x1 * x1 - y1 * y1;
            if (tt > 0) { g = perm[ii + i1 + perm[jj + j1]] & 7; tt *= tt; n += tt * tt * (gx[g] * x1 + gy[g] * y1); }
            tt = 0.5 - x2 * x2 - y2 * y2;
            if (tt > 0) { g = perm[ii + 1 + perm[jj + 1]] & 7; tt *= tt; n += tt * tt * (gx[g] * x2 + gy[g] * y2); }
            return 70 * n;
        }

        public float Fbm(double x, double y, int oct = 5, double lac = 2, double gain = 0.5)
        {
            double a = 1, f = 1, sum = 0, norm = 0;
            for (int o = 0; o < oct; o++) { sum += a * N2(x * f, y * f); norm += a; a *= gain; f *= lac; }
            return (float)(sum / norm);
        }

        public float Ridge(double x, double y, int oct = 5)
        {
            double a = 1, f = 1, sum = 0, norm = 0, w = 1;
            for (int o = 0; o < oct; o++)
            {
                double v = 1 - Math.Abs(N2(x * f, y * f));
                v *= v * w; w = Math.Min(1, v * 1.6);
                sum += a * v; norm += a; a *= 0.5; f *= 2.03;
            }
            return (float)(sum / norm);
        }
    }
}
