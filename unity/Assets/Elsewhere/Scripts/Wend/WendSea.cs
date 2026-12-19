using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The Wend's surface. One height function drives everything: the drawn water, the longship's bob,
    /// the surfboard and the air off a ramp. The warlock's wave shapes (Will: "morph the waves into
    /// shapes, I can make ramps out of them") and the whirlpools sit on top of the swell. Same numbers
    /// as the web prototype (prototypes/wend/sea.js). Heights are relative to sea level.
    /// </summary>
    public static class WendSea
    {
        public enum Kind { Ramp, Bowl, Roller, Splash }

        public class Shape
        {
            public Kind kind; public float x, z, dx, dz, born, env;
        }

        // Sizes and lives of the shapes (metres, seconds).
        public const float RampLife = 16f, RampGrow = 0.9f, RampH = 7f, RampL = 26f, RampW = 16f;
        public const float BowlLife = 22f, BowlGrow = 1.2f, BowlH = 6.5f, BowlR = 26f;
        public const float RollerLife = 20f, RollerGrow = 1.5f, RollerH = 5f, RollerW = 70f, RollerSpeed = 10.5f;
        public const float SplashLife = 6f, SplashGrow = 0.1f, SplashH = 2.2f;
        public const int MaxShapes = 7;
        public const float WhirlDepth = 5.5f, WhirlPull = 1.7f;

        public static readonly List<Shape> Shapes = new List<Shape>();
        /// <summary>Whirlpools near the ship: x, z, radius (filled by WendWorld).</summary>
        public static readonly List<Vector3> Whirls = new List<Vector3>();
        public static float A = 1.25f;
        public static float T;
        /// <summary>Tint outputs of Sample(tint: true): magic glow 0..1 and which kind, whirlpool foam 0..1.</summary>
        public static float Glow, Foam; public static Kind GlowKind;

        static float x1, z1, x2, z2, x3, z3, x4, z4;

        public static void SetSwell(float amp, float windYawDeg)
        {
            A = amp;
            float w = windYawDeg * Mathf.Deg2Rad;
            x1 = Mathf.Sin(w); z1 = Mathf.Cos(w);
            x2 = Mathf.Sin(w + 0.6f); z2 = Mathf.Cos(w + 0.6f);
            x3 = Mathf.Sin(w - 0.9f); z3 = Mathf.Cos(w - 0.9f);
            x4 = Mathf.Sin(w + 1.7f); z4 = Mathf.Cos(w + 1.7f);
        }

        static WendSea() { SetSwell(1.25f, 35f); }

        public static float Swell(float x, float z, float t)
        {
            return A * (0.55f * Mathf.Sin((x1 * x + z1 * z) * 0.11f - t * 1.05f)
                      + 0.30f * Mathf.Sin((x2 * x + z2 * z) * 0.20f - t * 1.45f + 1.3f)
                      + 0.15f * Mathf.Sin((x3 * x + z3 * z) * 0.41f - t * 2.10f + 2.1f)
                      + 0.06f * Mathf.Sin((x4 * x + z4 * z) * 0.62f - t * 2.90f + 0.4f));
        }

        static float Life(Kind k) => k == Kind.Ramp ? RampLife : k == Kind.Bowl ? BowlLife : k == Kind.Roller ? RollerLife : SplashLife;
        static float Grow(Kind k) => k == Kind.Ramp ? RampGrow : k == Kind.Bowl ? BowlGrow : k == Kind.Roller ? RollerGrow : SplashGrow;
        public static float Height(Kind k) => k == Kind.Ramp ? RampH : k == Kind.Bowl ? BowlH : k == Kind.Roller ? RollerH : SplashH;

        static float Smooth(float a, float b, float x) { float k = Mathf.Clamp01((x - a) / (b - a)); return k * k * (3f - 2f * k); }

        /// <summary>Surface height at (x, z) above sea level. With tint, also sets Glow, GlowKind and Foam.</summary>
        public static float Sample(float x, float z, bool tint = false) => Sample(x, z, T, tint);

        public static float Sample(float x, float z, float t, bool tint)
        {
            float h = Swell(x, z, t);
            float glow = 0f, foam = 0f; Kind kind = Kind.Ramp;
            for (int i = 0; i < Shapes.Count; i++)
            {
                var s = Shapes[i];
                if (s.env <= 0f) continue;
                float c = 0f, dx = x - s.x, dz = z - s.z;
                switch (s.kind)
                {
                    case Kind.Ramp:
                    {
                        float u = dx * s.dx + dz * s.dz, v = Mathf.Abs(-dx * s.dz + dz * s.dx);
                        if (u < -RampL - 1f || u > 9f || v > RampW / 2f + 7f) continue;
                        float across = 1f - Smooth(RampW / 2f, RampW / 2f + 7f, v);
                        float along = u <= 0f ? (u < -RampL ? 0f : Mathf.Pow((u + RampL) / RampL, 2.2f)) : Mathf.Exp(-(u * u) / 6.5f);
                        c = RampH * along * across;
                        break;
                    }
                    case Kind.Bowl:
                    {
                        float r = Mathf.Sqrt(dx * dx + dz * dz);
                        if (r > BowlR + 16f) continue;
                        c = r < BowlR ? BowlH * Mathf.Pow(r / BowlR, 2.5f) - 0.8f * (1f - r / BowlR) : BowlH * Mathf.Exp(-((r - BowlR) * (r - BowlR)) / 30f);
                        break;
                    }
                    case Kind.Roller:
                    {
                        float age = t - s.born, cx = s.x + s.dx * RollerSpeed * age, cz = s.z + s.dz * RollerSpeed * age;
                        float ex = x - cx, ez = z - cz;
                        float u = ex * s.dx + ez * s.dz, v = Mathf.Abs(-ex * s.dz + ez * s.dx);
                        if (u < -45f || u > 22f || v > RollerW / 2f + 16f) continue;
                        float across = 1f - Smooth(RollerW / 2f, RollerW / 2f + 16f, v);
                        float along = u > 0f ? Mathf.Exp(-(u * u) / 40f) : Mathf.Exp(-(u * u) / 220f);
                        c = RollerH * along * across;
                        break;
                    }
                    default:
                    {
                        float age = t - s.born, r0 = age * 15f, r = Mathf.Sqrt(dx * dx + dz * dz);
                        if (Mathf.Abs(r - r0) > 10f) continue;
                        c = SplashH * Mathf.Exp(-((r - r0) * (r - r0)) / 9f) * Mathf.Exp(-age * 0.45f);
                        break;
                    }
                }
                c *= s.env;
                h += c;
                if (tint && c > 0.05f)
                {
                    float g = c / Height(s.kind);
                    if (g > glow) { glow = g; kind = s.kind; }
                }
            }
            for (int i = 0; i < Whirls.Count; i++)
            {
                var w = Whirls[i];
                float dx = x - w.x, dz = z - w.y, rr = dx * dx + dz * dz;
                if (rr > w.z * w.z) continue;
                float r = Mathf.Sqrt(rr), k = 1f - r / w.z;
                h -= WhirlDepth * k * k;
                if (tint)
                {
                    float arm = 0.5f + 0.5f * Mathf.Sin(3f * Mathf.Atan2(dz, dx) + r * 0.32f - t * 2.6f);
                    foam = Mathf.Max(foam, arm * arm * arm * k * 1.4f);
                }
            }
            if (tint) { Glow = glow; GlowKind = kind; Foam = foam; }
            return h;
        }

        public static Vector2 Slope(float x, float z)
        {
            const float e = 0.6f;
            return new Vector2((Sample(x + e, z) - Sample(x - e, z)) / (2f * e), (Sample(x, z + e) - Sample(x, z - e)) / (2f * e));
        }

        /// <summary>The warlock bends the sea. (dx, dz) is the way the shape faces.</summary>
        public static Shape Make(Kind kind, float x, float z, float dx, float dz)
        {
            var s = new Shape { kind = kind, x = x, z = z, dx = dx, dz = dz, born = T };
            Shapes.Add(s);
            while (Shapes.Count > MaxShapes) Shapes.RemoveAt(0);
            return s;
        }

        public static void Tick(float t)
        {
            T = t;
            for (int i = Shapes.Count - 1; i >= 0; i--)
            {
                var s = Shapes[i];
                float age = t - s.born, life = Life(s.kind);
                if (age > life) { Shapes.RemoveAt(i); continue; }
                float up = Mathf.Min(1f, age / Grow(s.kind)), down = Mathf.Min(1f, (life - age) / 2f), k = Mathf.Clamp01(Mathf.Min(up, down));
                s.env = k * k * (3f - 2f * k);
            }
        }

        /// <summary>Whirlpool flow at a point: push (x, z) and how deep in one you are (0..1).</summary>
        public static Vector3 WhirlFlow(float x, float z)
        {
            float fx = 0f, fz = 0f, best = 0f;
            foreach (var w in Whirls)
            {
                float dx = w.x - x, dz = w.y - z, r = Mathf.Sqrt(dx * dx + dz * dz), R = w.z * WhirlPull;
                if (r > R || r < 0.01f) continue;
                float k = 1f - r / R, nx = dx / r, nz = dz / r;
                fx += (-nz * 9f + nx * 3.2f) * k; fz += (nx * 9f + nz * 3.2f) * k;
                if (r < w.z) best = Mathf.Max(best, 1f - r / w.z);
            }
            return new Vector3(fx, fz, best);
        }
    }
}
