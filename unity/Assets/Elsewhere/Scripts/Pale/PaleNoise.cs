using System;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Deterministic noise and hashing for the Pale, ported line for line from the web preview
    /// (preview/pale-ski/noise.js) so the same seed gives the same mountains in both. The hash copies
    /// JavaScript's number rules exactly (doubles, then ToInt32), so features land in the same places.
    /// </summary>
    public static class PaleNoise
    {
        static int ToInt32(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) return 0;
            d = Math.Truncate(d);
            const double two32 = 4294967296.0;
            double t = d - Math.Floor(d / two32) * two32;
            if (t >= 2147483648.0) t -= two32;
            return (int)t;
        }

        /// <summary>Integer hash to [0, 1).</summary>
        public static double Hash2(int x, int y, int seed = 0)
        {
            int h = ToInt32((double)x * 374761393.0 + (double)y * 668265263.0 + (double)seed * 2147483647.0);
            h = ToInt32((double)(h ^ (int)((uint)h >> 13)) * 1274126177.0);
            h = h ^ (int)((uint)h >> 16);
            return (uint)h / 4294967296.0;
        }

        static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);

        /// <summary>2D gradient noise, roughly [-1, 1].</summary>
        public static double Noise2(double x, double y, int seed = 0)
        {
            double xi = Math.Floor(x), yi = Math.Floor(y);
            double xf = x - xi, yf = y - yi;
            int ix = (int)xi, iy = (int)yi;
            double G(int gx, int gy, double dx, double dy)
            {
                double a = Hash2(gx, gy, seed) * Math.PI * 2;
                return Math.Cos(a) * dx + Math.Sin(a) * dy;
            }
            double u = Fade(xf), v = Fade(yf);
            double n00 = G(ix, iy, xf, yf);
            double n10 = G(ix + 1, iy, xf - 1, yf);
            double n01 = G(ix, iy + 1, xf, yf - 1);
            double n11 = G(ix + 1, iy + 1, xf - 1, yf - 1);
            double nx0 = n00 + (n10 - n00) * u;
            double nx1 = n01 + (n11 - n01) * u;
            return (nx0 + (nx1 - nx0) * v) * 1.414;
        }

        public static double Fbm(double x, double y, int octaves = 4, int seed = 0)
        {
            double sum = 0, amp = 0.5, f = 1, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise2(x * f, y * f, seed + i * 31) * amp;
                norm += amp; amp *= 0.5; f *= 2.03;
            }
            return sum / norm;
        }

        /// <summary>Ridged noise: sharp crests for glacial aretes. [0, 1].</summary>
        public static double Ridged(double x, double y, int octaves = 4, int seed = 0)
        {
            double sum = 0, amp = 0.5, f = 1, norm = 0, prev = 1;
            for (int i = 0; i < octaves; i++)
            {
                double n = 1 - Math.Abs(Noise2(x * f, y * f, seed + i * 17));
                n *= n;
                sum += n * amp * prev;
                prev = n;
                norm += amp; amp *= 0.5; f *= 2.1;
            }
            return sum / norm;
        }

        public static double Smoothstep(double a, double b, double x)
        {
            double t = Math.Min(1, Math.Max(0, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }
    }
}
