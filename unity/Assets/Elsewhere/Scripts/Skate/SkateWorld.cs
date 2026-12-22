using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Skate
{
    public enum Feat { Pad, Cone, Bowl, Quarter, Kicker, Bank, Spine, Ringpipe, Snake }

    /// <summary>One shape on a planet: a pad, bowl, ramp, the equator halfpipe or the volcano's snake run.</summary>
    public class Feature
    {
        public Feat type;
        public bool hasAt; public float lat, lon, yaw;
        public float r, D, w, L, H, deck, rad, W, flatW, fromRho, toRho, turns, lon0, exp;
        public bool coping, gyre;
        // Prepared
        public Vector3 c, t1, t2, pole;
        public float ext, cosCull;
        public Vector3[] path;

        public static Feature Pad(float lat, float lon, float r) => new Feature { type = Feat.Pad, hasAt = true, lat = lat, lon = lon, r = r };
        public static Feature Bowl(float lat, float lon, float r, float D) => new Feature { type = Feat.Bowl, hasAt = true, lat = lat, lon = lon, r = r, D = D, coping = true };
        public static Feature Quarter(float lat, float lon, float yaw, float w, float L, float H, float deck) => new Feature { type = Feat.Quarter, hasAt = true, lat = lat, lon = lon, yaw = yaw, w = w, L = L, H = H, deck = deck };
        public static Feature Bank(float lat, float lon, float yaw, float w, float L, float H, float deck) => new Feature { type = Feat.Bank, hasAt = true, lat = lat, lon = lon, yaw = yaw, w = w, L = L, H = H, deck = deck };
        public static Feature Kicker(float lat, float lon, float yaw, float w, float L, float H) => new Feature { type = Feat.Kicker, hasAt = true, lat = lat, lon = lon, yaw = yaw, w = w, L = L, H = H };
        public static Feature Spine(float lat, float lon, float yaw, float w, float L, float H) => new Feature { type = Feat.Spine, hasAt = true, lat = lat, lon = lon, yaw = yaw, w = w, L = L, H = H };
        /// <summary>A Gyre ramp: a tall glowing kicker that carries you up it and launches you to the next planet.</summary>
        public static Feature Gyre(float lat, float lon, float yaw) => new Feature { type = Feat.Kicker, hasAt = true, lat = lat, lon = lon, yaw = yaw, w = 3.2f, L = 7.5f, H = 3.2f, gyre = true, exp = 2.2f };
        public static Feature Cone(float lat, float lon, float H, float rad) => new Feature { type = Feat.Cone, hasAt = true, lat = lat, lon = lon, H = H, rad = rad };
        public static Feature Ringpipe(float W, float flatW, float D) => new Feature { type = Feat.Ringpipe, W = W, flatW = flatW, D = D, coping = true };
        public static Feature Snake(float fromRho, float toRho, float turns, float W, float flatW, float D, float lon0) => new Feature { type = Feat.Snake, fromRho = fromRho, toRho = toRho, turns = turns, W = W, flatW = flatW, D = D, lon0 = lon0 };
    }

    /// <summary>A grindable line: a rail on posts, or the coping round a bowl or the Prism Ring.</summary>
    public class Rail
    {
        public Vector3[] pts;   // planet-relative positions
        public bool closed, coping;
        public float h, rad, total;
        public Vector3 center;
    }

    public struct Orbit { public float a, w, phase, inc, bob; }

    public class Planet
    {
        public string id, name, blurb;
        public float radius, gravity, hillAmp, hillFreq; public int seed;
        public Orbit orbit;
        public float spawnLat, spawnLon, spawnYaw; public bool snakeStart;
        public List<Feature> feats = new List<Feature>();
        public List<(Vector2[] pts, float h)> railDefs = new List<(Vector2[], float)>();
        public List<Rail> rails = new List<Rail>();
        public int idx;
        public Vector3 center, spawnDir, spawnFwd;
    }

    /// <summary>What the ground is under a point (for the terrain colours and the Gyre ramps).</summary>
    public struct Ground { public float mask, dig, raise; public string kind; public bool gyre; }

    /// <summary>
    /// The skate planets' mechanics: five park layouts, the ridable height field, rails, orbits round the
    /// black hole and launch windows. No colours or meshes here (SkateArt dresses it). Ported from the web
    /// preview's world.js with the same numbers, so the parks ride the same. Positions are planet-relative.
    /// The maths is the web's number for number; Unity draws it mirrored (left-handed), which only matters
    /// where a button turns something, and SkateSkater / SkateGame take care of that.
    /// </summary>
    public static class SkateWorld
    {
        public const float LaunchWindow = 135f;   // surface-to-surface metres
        public const float BlackHoleRadius = 60f;
        const float D2R = Mathf.Deg2Rad;

        public static readonly Planet[] Planets = Make();

        // ---- Noise (doubles, to match the web's sin hash) ----------------------------------------
        static double Hash3(double x, double y, double z, double s)
        {
            double h = Math.Sin(x * 127.1 + y * 311.7 + z * 74.7 + s * 19.19) * 43758.5453123;
            return h - Math.Floor(h);
        }

        static double VNoise(double x, double y, double z, double s)
        {
            double ix = Math.Floor(x), iy = Math.Floor(y), iz = Math.Floor(z);
            double fx = x - ix, fy = y - iy, fz = z - iz;
            double ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy), uz = fz * fz * (3 - 2 * fz);
            double a = Hash3(ix, iy, iz, s), b = Hash3(ix + 1, iy, iz, s);
            double c = Hash3(ix, iy + 1, iz, s), d = Hash3(ix + 1, iy + 1, iz, s);
            double e = Hash3(ix, iy, iz + 1, s), f = Hash3(ix + 1, iy, iz + 1, s);
            double g = Hash3(ix, iy + 1, iz + 1, s), h = Hash3(ix + 1, iy + 1, iz + 1, s);
            double x1 = a + (b - a) * ux, x2 = c + (d - c) * ux, x3 = e + (f - e) * ux, x4 = g + (h - g) * ux;
            double y1 = x1 + (x2 - x1) * uy, y2 = x3 + (x4 - x3) * uy;
            return y1 + (y2 - y1) * uz;
        }

        public static float Fbm(float x, float y, float z, float s)
        {
            double v = 0, amp = 0.5, fr = 1.6;
            for (int i = 0; i < 4; i++)
            {
                v += amp * (VNoise(x * fr, y * fr, z * fr, s) * 2 - 1);
                fr *= 2.03; amp *= 0.5;
            }
            return (float)v;
        }

        public static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Latitude and longitude in degrees to a unit direction (+Y = north pole).</summary>
        public static Vector3 DirLL(float lat, float lon)
        {
            float la = lat * D2R, lo = lon * D2R;
            return new Vector3(Mathf.Cos(la) * Mathf.Cos(lo), Mathf.Sin(la), Mathf.Cos(la) * Mathf.Sin(lo));
        }

        /// <summary>Tangent frame at c, turned by yaw degrees. t1 is a ramp's "forward".</summary>
        public static void FrameAt(Vector3 c, float yawDeg, out Vector3 t1, out Vector3 t2)
        {
            Vector3 rf = Mathf.Abs(c.y) < 0.95f ? Vector3.up : Vector3.right;
            Vector3 e = Vector3.Cross(rf, c).normalized;
            Vector3 n = Vector3.Cross(c, e).normalized;
            float y = yawDeg * D2R;
            t1 = e * Mathf.Cos(y) + n * Mathf.Sin(y);
            t2 = Vector3.Cross(c, t1).normalized;
        }

        /// <summary>Local metres round a feature's centre (lx along t1, ly along t2) to a direction.</summary>
        public static Vector3 LocalToDir(Feature f, float R, float lx, float ly)
        {
            float rho = Mathf.Sqrt(lx * lx + ly * ly);
            if (rho < 1e-6f) return f.c;
            float a = rho / R, cphi = lx / rho, sphi = ly / rho;
            return (f.c * Mathf.Cos(a) + f.t1 * (cphi * Mathf.Sin(a)) + f.t2 * (sphi * Mathf.Sin(a))).normalized;
        }

        // ---- The five parks (gameplay only; their looks are in SkateTheme) -------------------------
        static Planet[] Make()
        {
            var list = new[]
            {
                new Planet
                {
                    id = "ossuary", name = "The Ossuary Pool", blurb = "Small, floaty. Bone-white pools and a kidney bowl.",
                    radius = 34, gravity = 13, hillAmp = 0.7f, hillFreq = 2.0f, seed = 3,
                    orbit = new Orbit { a = 330, w = 0.052f, phase = 0.2f, inc = 2.5f, bob = 6 },
                    spawnLat = 52, spawnLon = 0, spawnYaw = 90,
                    feats =
                    {
                        Feature.Pad(90, 0, 16), Feature.Bowl(90, 0, 11, 4.4f), Feature.Bowl(-50, 30, 7.5f, 3.0f), Feature.Bowl(-58, 58, 6.0f, 2.6f),
                        Feature.Quarter(8, 0, 0, 5, 4, 3.6f, 1.6f), Feature.Quarter(8, 32, 180, 5, 4, 3.6f, 1.6f),
                        Feature.Kicker(20, 120, 90, 2.2f, 4, 1.5f), Feature.Kicker(-15, 200, 270, 2.2f, 4.5f, 1.8f),
                        Feature.Spine(-20, 300, 0, 5, 3.2f, 2.6f),
                        Feature.Gyre(10, 160, 40), Feature.Gyre(-10, 250, 200), Feature.Gyre(30, 270, 300), Feature.Gyre(-85, 0, 0),
                    },
                    railDefs = { (new[] { new Vector2(30, 60), new Vector2(30, 100) }, 0.55f), (new[] { new Vector2(-30, 120), new Vector2(-25, 160) }, 0.6f) },
                },
                new Planet
                {
                    id = "vesper", name = "Vesper Plaza", blurb = "Gothic plaza. Ledges, rails, banks and a spine.",
                    radius = 55, gravity = 15, hillAmp = 0.6f, hillFreq = 1.8f, seed = 11,
                    orbit = new Orbit { a = 470, w = -0.037f, phase = 2.4f, inc = -3, bob = 9 },
                    spawnLat = 10, spawnLon = 0, spawnYaw = 90,
                    feats =
                    {
                        Feature.Pad(10, 20, 40), Feature.Pad(-20, 160, 30), Feature.Bowl(90, 0, 7, 2.4f),
                        Feature.Bank(4, 14, 0, 6, 5, 1.8f, 2.5f), Feature.Bank(4, 40, 180, 6, 5, 1.8f, 2.5f),
                        Feature.Spine(22, 27, 90, 6, 3.5f, 2.8f), Feature.Kicker(-6, 27, 0, 2.5f, 4.5f, 1.7f),
                        Feature.Quarter(-25, 150, 90, 7, 4.5f, 4.0f, 2), Feature.Quarter(-25, 175, 270, 7, 4.5f, 4.0f, 2),
                        Feature.Kicker(40, 200, 0, 2.5f, 5, 2.2f),
                        Feature.Gyre(0, 90, 0), Feature.Gyre(0, 270, 180), Feature.Gyre(-55, 60, 90), Feature.Gyre(50, 300, 270),
                    },
                    railDefs =
                    {
                        (new[] { new Vector2(0, 2), new Vector2(0, 12) }, 0.5f), (new[] { new Vector2(14, 6), new Vector2(14, 18) }, 0.75f),
                        (new[] { new Vector2(-8, 40), new Vector2(-8, 56) }, 0.45f), (new[] { new Vector2(28, 10), new Vector2(36, 30) }, 0.6f),
                        (new[] { new Vector2(-20, 130), new Vector2(-20, 140) }, 0.6f), (new[] { new Vector2(60, 30), new Vector2(60, 120) }, 0.6f),
                    },
                },
                new Planet
                {
                    id = "prism", name = "The Prism Ring", blurb = "A halfpipe that wraps the whole equator.",
                    radius = 72, gravity = 16, hillAmp = 1.4f, hillFreq = 1.7f, seed = 23,
                    orbit = new Orbit { a = 640, w = 0.030f, phase = 4.1f, inc = 3.5f, bob = 10 },
                    spawnLat = 14, spawnLon = 0, spawnYaw = 180,
                    feats =
                    {
                        Feature.Ringpipe(10.5f, 3.2f, 4.8f), Feature.Pad(90, 0, 16), Feature.Bowl(90, 0, 9, 3.6f),
                        Feature.Kicker(40, 0, 270, 2.4f, 5, 2), Feature.Kicker(-40, 90, 90, 2.4f, 5, 2),
                        Feature.Quarter(-60, 200, 0, 6, 4.5f, 4.2f, 2),
                        Feature.Gyre(30, 120, 90), Feature.Gyre(-30, 240, 270), Feature.Gyre(30, 300, 90), Feature.Gyre(-30, 30, 270),
                    },
                    railDefs = { (new[] { new Vector2(60, 180), new Vector2(45, 180) }, 0.6f) },
                },
                new Planet
                {
                    id = "cinder", name = "Cinder Spiral", blurb = "A volcano with a snake run spiralling down it.",
                    radius = 95, gravity = 17, hillAmp = 2.2f, hillFreq = 1.5f, seed = 41,
                    orbit = new Orbit { a = 860, w = -0.022f, phase = 1.1f, inc = -2, bob = 12 },
                    snakeStart = true,
                    feats =
                    {
                        Feature.Cone(90, 0, 30, 95), Feature.Pad(90, 0, 9), Feature.Snake(4, 92, 1.6f, 5.5f, 1.4f, 2.6f, 0),
                        Feature.Pad(-60, 90, 30), Feature.Bowl(-60, 90, 10, 4),
                        Feature.Quarter(-20, 200, 0, 7, 4.5f, 4, 2), Feature.Kicker(-15, 260, 90, 2.6f, 5.5f, 2.4f),
                        Feature.Gyre(-5, 140, 0), Feature.Gyre(-5, 320, 180), Feature.Gyre(-45, 20, 90), Feature.Gyre(-88, 0, 0),
                    },
                    railDefs = { (new[] { new Vector2(-35, 190), new Vector2(-35, 220) }, 0.6f) },
                },
                new Planet
                {
                    id = "hush", name = "The Long Hush", blurb = "Huge. Long hill bombs, kicker lines and a deep basin.",
                    radius = 150, gravity = 19, hillAmp = 8.5f, hillFreq = 1.25f, seed = 57,
                    orbit = new Orbit { a = 1150, w = 0.016f, phase = 5.3f, inc = 2, bob = 14 },
                    spawnLat = 86, spawnLon = 0, spawnYaw = -90,
                    feats =
                    {
                        Feature.Cone(90, 0, 34, 170), Feature.Pad(90, 0, 12),
                        Feature.Kicker(72, 0, -90, 3, 6, 2.4f), Feature.Kicker(58, 0, -90, 3, 7, 3.4f), Feature.Kicker(44, 0, -90, 3.5f, 9, 4.6f),
                        Feature.Quarter(62, 120, 90, 8, 5, 4.5f, 2), Feature.Quarter(62, 240, -90, 8, 5, 4.5f, 2),
                        Feature.Pad(-90, 0, 30), Feature.Bowl(-90, 0, 17, 6.5f),
                        Feature.Gyre(0, 0, -90), Feature.Gyre(0, 90, 0), Feature.Gyre(0, 180, 90), Feature.Gyre(0, 270, 180), Feature.Gyre(30, 60, -90),
                    },
                    railDefs =
                    {
                        (new[] { new Vector2(80, 60), new Vector2(66, 60) }, 0.6f), (new[] { new Vector2(64, 60), new Vector2(50, 60) }, 0.6f),
                        (new[] { new Vector2(70, 300), new Vector2(50, 300) }, 0.7f),
                    },
                },
            };
            for (int i = 0; i < list.Length; i++) { Prep(list[i], i); BuildRails(list[i]); }
            return list;
        }

        static void Prep(Planet P, int idx)
        {
            P.idx = idx;
            float R = P.radius;
            foreach (var f in P.feats)
            {
                if (f.hasAt) { f.c = DirLL(f.lat, f.lon); FrameAt(f.c, f.yaw, out f.t1, out f.t2); }
                float ext = 0;
                switch (f.type)
                {
                    case Feat.Pad: ext = f.r; break;
                    case Feat.Bowl: ext = f.r + 1.5f; break;
                    case Feat.Quarter: ext = Hyp(f.L + f.deck + f.H * 1.3f + 1, f.w + 2); break;
                    case Feat.Kicker: ext = Hyp(f.L + f.H * 0.8f + 1, f.w + 1.5f); break;
                    case Feat.Bank: ext = Hyp(f.L + (f.deck > 0 ? f.deck : 2) + f.H * 1.3f + 1, f.w + 2); break;
                    case Feat.Spine: ext = Hyp(f.L + 1, f.w + 2); break;
                    case Feat.Cone: ext = f.rad; break;
                }
                f.ext = ext;
                f.cosCull = ext > 0 ? Mathf.Cos(Mathf.Min(Mathf.PI, (ext + 8) / R)) : -2;
                if (f.type == Feat.Snake) BuildSnake(P, f);
                if (f.type == Feat.Ringpipe) f.pole = Vector3.up;
            }
            if (P.snakeStart)
            {
                var sn = P.feats.Find(f => f.type == Feat.Snake);
                Vector3 a = sn.path[2], b = sn.path[6], ab = b - a;
                P.spawnDir = a;
                P.spawnFwd = (ab - a * Vector3.Dot(ab, a)).normalized;
            }
            else
            {
                P.spawnDir = DirLL(P.spawnLat, P.spawnLon);
                FrameAt(P.spawnDir, P.spawnYaw, out P.spawnFwd, out _);
            }
        }

        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);

        static void BuildSnake(Planet P, Feature f)
        {
            float R = P.radius; const int n = 420;
            f.c = Vector3.up;
            FrameAt(f.c, f.lon0, out f.t1, out f.t2);
            f.path = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float s = i / (float)n;
                float rho = f.fromRho + (f.toRho - f.fromRho) * s;
                float ang = s * f.turns * Mathf.PI * 2;
                f.path[i] = LocalToDir(f, R, rho * Mathf.Cos(ang), rho * Mathf.Sin(ang));
            }
            f.cosCull = -2;
        }

        // ---- The height field ----------------------------------------------------------------------
        // Quarter-circle transition 0..1 → 0..D: flat at the bottom, near vertical (about 74°) at the
        // top, and reaching exactly D so there's no step at the lip.
        const float TC = 0.975f;
        static readonly float TC_H = 1 - Mathf.Sqrt(1 - TC * TC), TC_S = TC / Mathf.Sqrt(1 - TC * TC);
        static readonly float TC_END = TC_H + (1 - TC) * TC_S;

        public static float Transition(float t, float D)
        {
            t = Mathf.Clamp01(t);
            float c = t < TC ? 1 - Mathf.Sqrt(1 - t * t) : TC_H + (t - TC) * TC_S;
            return D * c / TC_END;
        }

        static void EvalLocal(Feature f, float R, Vector3 d, out float lx, out float ly, out float rho)
        {
            float dc = Mathf.Clamp(Vector3.Dot(d, f.c), -1, 1);
            float a = Mathf.Acos(dc);
            float p1 = Vector3.Dot(d, f.t1), p2 = Vector3.Dot(d, f.t2);
            float s = Mathf.Sqrt(p1 * p1 + p2 * p2); if (s == 0) s = 1e-9f;
            lx = R * a * p1 / s; ly = R * a * p2 / s; rho = R * a;
        }

        public static float HeightAt(Planet P, Vector3 d) { Ground g; return HeightAt(P, d, out g); }

        /// <summary>Surface radius in direction d (a unit vector).</summary>
        public static float HeightAt(Planet P, Vector3 d, out Ground info)
        {
            float R = P.radius;
            float macro = 0, mask = 0, dig = 0, raise = 0; string kind = ""; bool gyre = false, kindSet = false;
            var feats = P.feats;
            for (int i = 0; i < feats.Count; i++)
            {
                var f = feats[i];
                if (f.type == Feat.Ringpipe)
                {
                    float sd = R * Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, f.pole), -1, 1));
                    float as_ = Mathf.Abs(sd);
                    mask = Mathf.Max(mask, 1 - Smooth(f.W + 2, f.W + 9, as_));
                    if (as_ < f.W)
                    {
                        float t = (as_ - f.flatW) / (f.W - f.flatW);
                        float h = as_ < f.flatW ? -f.D : -f.D + Transition(Mathf.Max(0, t), f.D);
                        if (h < dig) dig = h;
                        kind = "pipe"; kindSet = true;
                    }
                    continue;
                }
                if (f.type == Feat.Snake)
                {
                    float best = -2; int bi = 0;
                    var path = f.path;
                    for (int k = 0; k < path.Length; k += 6) { float v = Vector3.Dot(d, path[k]); if (v > best) { best = v; bi = k; } }
                    if (best < Mathf.Cos((f.W + 30) / R)) continue;
                    int lo = Mathf.Max(0, bi - 6), hi = Mathf.Min(path.Length - 1, bi + 6);
                    for (int k = lo; k <= hi; k++) { float v = Vector3.Dot(d, path[k]); if (v > best) { best = v; bi = k; } }
                    float dist = R * Mathf.Acos(Mathf.Min(1, best));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int j = bi + s;
                        if (j < 0 || j >= path.Length) continue;
                        Vector3 A = path[j] - path[bi], B = d - path[bi];
                        float t = Mathf.Clamp01(Vector3.Dot(B, A) / A.sqrMagnitude);
                        dist = Mathf.Min(dist, R * (B - A * t).magnitude);
                    }
                    float prog = bi / (float)(path.Length - 1);
                    float endFade = Smooth(0, 0.02f, prog) * (1 - Smooth(0.97f, 1.0f, prog));
                    mask = Mathf.Max(mask, (1 - Smooth(f.W + 1, f.W + 6, dist)) * endFade);
                    if (dist < f.W)
                    {
                        float t = (dist - f.flatW) / (f.W - f.flatW);
                        float h = dist < f.flatW ? -f.D : -f.D + Transition(Mathf.Max(0, t), f.D);
                        h *= endFade;
                        if (h < dig) dig = h;
                        kind = "snake"; kindSet = true;
                    }
                    continue;
                }
                if (Vector3.Dot(d, f.c) < f.cosCull) continue;
                EvalLocal(f, R, d, out float lx, out float ly, out float rho);
                switch (f.type)
                {
                    case Feat.Pad:
                        mask = Mathf.Max(mask, 1 - Smooth(f.r, f.r + 10, rho));
                        break;
                    case Feat.Cone:
                    {
                        float t = Mathf.Min(1, rho / f.rad);
                        macro += f.H * (1 - t * t * (3 - 2 * t));
                        break;
                    }
                    case Feat.Bowl:
                    {
                        mask = Mathf.Max(mask, 1 - Smooth(f.r + 1, f.r + 7, rho));
                        if (rho < f.r)
                        {
                            float flat = f.r * 0.42f;
                            float h = rho < flat ? -f.D : -f.D + Transition((rho - flat) / (f.r - flat), f.D);
                            if (h < dig) dig = h;
                            kind = "bowl"; kindSet = true;
                        }
                        break;
                    }
                    case Feat.Quarter:
                    case Feat.Bank:
                    {
                        float u = lx, v = Mathf.Abs(ly);
                        mask = Mathf.Max(mask, 1 - Smooth(f.ext * 0.8f, f.ext + 6, rho));
                        if (v > f.w + 1.6f || u < 0) break;
                        float deck = f.deck > 0 ? f.deck : 2, h, top;
                        if (f.type == Feat.Quarter)
                        {
                            top = Transition(1, f.H);
                            if (u < f.L) h = Transition(u / f.L, f.H);
                            else if (u < f.L + deck) h = top;
                            else h = Mathf.Max(0, top - (u - f.L - deck) * 0.85f);
                        }
                        else
                        {
                            top = f.H;
                            if (u < f.L) h = f.H * u / f.L;
                            else if (u < f.L + deck) h = top;
                            else h = Mathf.Max(0, top - (u - f.L - deck) * 0.7f);
                        }
                        h *= 1 - Smooth(f.w, f.w + 1.6f, v);
                        if (h > raise) { raise = h; if (h > 0.05f) { kind = "ramp"; kindSet = true; } }
                        break;
                    }
                    case Feat.Kicker:
                    {
                        float u = lx, v = Mathf.Abs(ly);
                        mask = Mathf.Max(mask, 1 - Smooth(f.ext * 0.8f, f.ext + 6, rho));
                        if (v > f.w + 1.0f || u < 0) break;
                        float h = u < f.L ? f.H * Mathf.Pow(u / f.L, f.exp > 0 ? f.exp : 1.7f) : Mathf.Max(0, f.H - (u - f.L) * 1.6f);
                        h *= 1 - Smooth(f.w, f.w + 0.9f, v);
                        if (h > raise) { raise = h; if (h > 0.05f) { kind = "ramp"; kindSet = true; gyre = f.gyre; } }
                        break;
                    }
                    case Feat.Spine:
                    {
                        float u = Mathf.Abs(lx), v = Mathf.Abs(ly);
                        mask = Mathf.Max(mask, 1 - Smooth(f.ext * 0.8f, f.ext + 6, rho));
                        if (v > f.w + 1.6f || u > f.L) break;
                        float h = Transition((f.L - u) / f.L, f.H);
                        h *= 1 - Smooth(f.w, f.w + 1.6f, v);
                        if (h > raise) { raise = h; if (h > 0.05f) { kind = "ramp"; kindSet = true; } }
                        break;
                    }
                }
            }
            float noise = P.hillAmp * Fbm(d.x * P.hillFreq + P.seed, d.y * P.hillFreq, d.z * P.hillFreq - P.seed, P.seed);
            info.mask = mask; info.dig = dig; info.raise = raise; info.gyre = gyre;
            info.kind = kindSet ? kind : (mask > 0.5f ? "pad" : "ground");
            return R + macro + noise * (1 - mask) + dig + raise;
        }

        /// <summary>
        /// Surface normal by finite differences. With a travel direction it looks only backwards along the
        /// path, so the lip of a ramp never tips the board before it gets there (that's what lets kickers
        /// launch you).
        /// </summary>
        public static Vector3 NormalAt(Planet P, Vector3 d, Vector3? travel = null)
        {
            float eps = 0.16f / P.radius;
            Vector3 p0 = d * HeightAt(P, d);
            Vector3 t1 = Vector3.zero; bool haveT = false;
            if (travel.HasValue)
            {
                t1 = travel.Value - d * Vector3.Dot(travel.Value, d);
                if (t1.sqrMagnitude >= 1e-8f) { t1.Normalize(); haveT = true; }
            }
            if (!haveT)
            {
                Vector3 rf = Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right;
                t1 = Vector3.Cross(rf, d).normalized;
            }
            Vector3 t2 = Vector3.Cross(d, t1).normalized;
            Vector3 nb = (d - t1 * eps).normalized; Vector3 pa = nb * HeightAt(P, nb) - p0;
            nb = (d + t2 * eps).normalized; Vector3 pb = nb * HeightAt(P, nb);
            nb = (d - t2 * eps).normalized; pb -= nb * HeightAt(P, nb);
            Vector3 n = Vector3.Cross(pb, pa).normalized;
            if (Vector3.Dot(n, d) < 0) n = -n;
            return n;
        }

        // ---- Rails ---------------------------------------------------------------------------------
        static void RailFromDirs(Planet P, List<Vector3> dirs, float h, bool closed, bool coping)
        {
            var pts = new List<Vector3>();
            int n = dirs.Count, segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector3 a = dirs[i], b = dirs[(i + 1) % n];
                float ang = Vector3.Angle(a, b) * D2R;
                int m = Mathf.Max(1, Mathf.CeilToInt(ang * P.radius / 1.0f));
                for (int k = 0; k < m; k++) pts.Add(Vector3.Lerp(a, b, k / (float)m).normalized);
            }
            if (!closed) pts.Add(dirs[n - 1]);
            var world = new Vector3[pts.Count];
            for (int i = 0; i < pts.Count; i++) world[i] = pts[i] * (HeightAt(P, pts[i]) + h);
            var r = new Rail { pts = world, closed = closed, coping = coping, h = h };
            Vector3 c = Vector3.zero;
            foreach (var p in world) c += p;
            c /= world.Length;
            float rad = 0; foreach (var p in world) rad = Mathf.Max(rad, Vector3.Distance(p, c));
            r.center = c; r.rad = rad;
            float acc = 0;
            for (int i = 0; i < world.Length - 1 + (closed ? 1 : 0); i++) acc += Vector3.Distance(world[i], world[(i + 1) % world.Length]);
            r.total = acc;
            P.rails.Add(r);
        }

        static void BuildRails(Planet P)
        {
            float R = P.radius;
            foreach (var rd in P.railDefs)
            {
                var dirs = new List<Vector3>();
                foreach (var ll in rd.pts) dirs.Add(DirLL(ll.x, ll.y));
                RailFromDirs(P, dirs, rd.h, false, false);
            }
            foreach (var f in P.feats)
            {
                if (!f.coping) continue;
                if (f.type == Feat.Bowl)
                {
                    var dirs = new List<Vector3>();
                    int n = Mathf.Max(24, Mathf.RoundToInt(2 * Mathf.PI * f.r / 1.2f));
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2;
                        dirs.Add(LocalToDir(f, R, Mathf.Cos(a) * (f.r + 0.12f), Mathf.Sin(a) * (f.r + 0.12f)));
                    }
                    RailFromDirs(P, dirs, 0.08f, true, true);
                }
                else if (f.type == Feat.Ringpipe)
                {
                    for (int sgn = 1; sgn >= -1; sgn -= 2)
                    {
                        float lat = sgn * (f.W + 0.12f) / R;
                        var dirs = new List<Vector3>();
                        int n = Mathf.RoundToInt(2 * Mathf.PI * R / 1.5f);
                        for (int i = 0; i < n; i++)
                        {
                            float lo = i / (float)n * Mathf.PI * 2;
                            dirs.Add(new Vector3(Mathf.Cos(lat) * Mathf.Cos(lo), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lo)));
                        }
                        RailFromDirs(P, dirs, 0.08f, true, true);
                    }
                }
            }
        }

        // ---- Orbits round the black hole -----------------------------------------------------------
        public static Vector3 OrbitPos(Planet P, double t)
        {
            var o = P.orbit;
            double ang = o.phase + o.w * t;
            double r = o.a * (1 + 0.018 * Math.Cos(2 * ang));
            double x = r * Math.Cos(ang), z = r * Math.Sin(ang);
            double y0 = o.bob * Math.Sin(ang * 2 + P.idx);
            double inc = o.inc * D2R;
            return new Vector3((float)x, (float)(y0 * Math.Cos(inc) - z * Math.Sin(inc)), (float)(y0 * Math.Sin(inc) + z * Math.Cos(inc)));
        }

        public static float GapBetween(Planet A, Planet B, double t) => Vector3.Distance(OrbitPos(A, t), OrbitPos(B, t)) - A.radius - B.radius;

        /// <summary>Next time (from t) the gap to B drops under the launch window; null past the horizon.</summary>
        public static double? NextWindow(Planet A, Planet B, double t, double horizon)
        {
            if (GapBetween(A, B, t) < LaunchWindow) return t;
            for (double s = 0.5; s < horizon; s += 0.5)
                if (GapBetween(A, B, t + s) < LaunchWindow) return t + s;
            return null;
        }
    }
}
