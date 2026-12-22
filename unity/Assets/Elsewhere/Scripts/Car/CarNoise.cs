using System;

namespace Elsewhere.Car
{
    /// <summary>
    /// Seeded 2D simplex noise with fbm and ridged helpers, ported number for number from the web
    /// preview's noise.js (preview/car-world), so the Braes are the same hills, glens and roads in both.
    /// Doubles throughout, like JavaScript.
    /// </summary>
    public static class CarRng
    {
        /// <summary>The mulberry-style generator from noise.js: same seed, same sequence.</summary>
        public static Func<double> Make(uint seed)
        {
            uint s = seed;
            return () =>
            {
                s = unchecked(s + 0x6D2B79F5u);
                uint t = s;
                t = unchecked((t ^ (t >> 15)) * (t | 1u));
                t ^= unchecked(t + (t ^ (t >> 7)) * (t | 61u));
                return (t ^ (t >> 14)) / 4294967296.0;
            };
        }

        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Smooth(double a, double b, double v) { double t = Clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
        /// <summary>JavaScript's Math.round (halves go up), not C#'s banker's rounding.</summary>
        public static int Round(double v) => (int)Math.Floor(v + 0.5);
    }

    public class CarNoise
    {
        readonly byte[] perm = new byte[512];
        static readonly int[,] Grad = { { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 }, { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
        static readonly double F2 = 0.5 * (Math.Sqrt(3) - 1), G2 = (3 - Math.Sqrt(3)) / 6;

        public CarNoise(uint seed)
        {
            var r = CarRng.Make(seed);
            var p = new byte[256];
            for (int i = 0; i < 256; i++) p[i] = (byte)i;
            for (int i = 255; i > 0; i--) { int j = (int)Math.Floor(r() * (i + 1)); (p[i], p[j]) = (p[j], p[i]); }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
        }

        public double N2(double xin, double yin)
        {
            double s = (xin + yin) * F2;
            double fi = Math.Floor(xin + s), fj = Math.Floor(yin + s);
            double t = (fi + fj) * G2;
            double x0 = xin - (fi - t), y0 = yin - (fj - t);
            int i1 = x0 > y0 ? 1 : 0, j1 = x0 > y0 ? 0 : 1;
            double x1 = x0 - i1 + G2, y1 = y0 - j1 + G2;
            double x2 = x0 - 1 + 2 * G2, y2 = y0 - 1 + 2 * G2;
            int ii = (int)(long)fi & 255, jj = (int)(long)fj & 255;
            double n = 0;
            double t0 = 0.5 - x0 * x0 - y0 * y0;
            if (t0 > 0) { int g = perm[ii + perm[jj]] & 7; t0 *= t0; n += t0 * t0 * (Grad[g, 0] * x0 + Grad[g, 1] * y0); }
            double t1 = 0.5 - x1 * x1 - y1 * y1;
            if (t1 > 0) { int g = perm[ii + i1 + perm[jj + j1]] & 7; t1 *= t1; n += t1 * t1 * (Grad[g, 0] * x1 + Grad[g, 1] * y1); }
            double t2 = 0.5 - x2 * x2 - y2 * y2;
            if (t2 > 0) { int g = perm[ii + 1 + perm[jj + 1]] & 7; t2 *= t2; n += t2 * t2 * (Grad[g, 0] * x2 + Grad[g, 1] * y2); }
            return 70 * n;
        }

        public double Fbm(double x, double y, int oct = 5, double lac = 2, double gain = 0.5)
        {
            double a = 1, f = 1, s = 0, norm = 0;
            for (int o = 0; o < oct; o++) { s += a * N2(x * f, y * f); norm += a; a *= gain; f *= lac; }
            return s / norm;
        }

        public double Ridged(double x, double y, int oct = 5, double lac = 2.1, double gain = 0.5)
        {
            double a = 1, f = 1, s = 0, norm = 0, w = 1;
            for (int o = 0; o < oct; o++)
            {
                double v = 1 - Math.Abs(N2(x * f, y * f));
                v *= v; v *= w; w = Math.Min(1, v * 1.6);
                s += a * v; norm += a; a *= gain; f *= lac;
            }
            return s / norm;
        }
    }
}
