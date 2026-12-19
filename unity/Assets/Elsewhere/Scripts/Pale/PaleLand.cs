using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Pale
{
    /// <summary>
    /// The Pale: an endless, foggy glacial range as pure functions of position (no art in here).
    /// Ported from the web preview's world.js with the same numbers and seed.
    /// Axes: y up, +z down the mountain. Valleys run along +z every ValleySpacing metres in x, so the
    /// range never ends. Every BottomEvery metres in z the slope eases into a flat hollow: the Turn.
    /// </summary>
    public static class PaleLand
    {
        public const int Seed = 1219;
        public const double Slope = 0.30;
        public const double ValleySpacing = 700;
        public const double BottomEvery = 2400;
        public const double HollowWidth = 240;
        public const double SlotLength = 80;
        public const double StartClear = 160;

        public enum Kind { None, Kicker, Crevasse, Tunnel, Seracs, Falls, Frozen }
        public static readonly string[] FrozenKinds = { "mammoth", "longship", "hand", "eye", "serpent", "bell" };

        public struct Pillar { public float x, y, z, r, h; public int seed; public string kind; }
        public struct Bridge { public double l, half; }
        public struct Rail { public Vector3 a, b; }

        /// <summary>One feature slot: what sits in slot j of valley k.</summary>
        public class Feature
        {
            public int k, j; public Kind type; public double z0, side; public string id;
            // kicker
            public double zk, len, height, halfWidth;
            // crevasse
            public double zc, width, depth, skew, reach; public Bridge[] bridges;
            // tunnel (a/b are axis end points, dir the unit axis)
            public double R, shell; public Vector3 a, b, dir; public double tubeLen;
            // seracs / frozen
            public Pillar[] shards; public Pillar block;
            // falls
            public Rail rail;
        }

        // ---- The bones of the range ----------------------------------------------------

        static double Meander(double z) => 70 * Math.Sin(z / 430) + 34 * Math.Sin(z / 171 + 1.3);

        public struct Frame { public int k; public double l, floor; }

        public static Frame ValleyFrame(double x, double z)
        {
            double u = x - Meander(z);
            // JavaScript's Math.round rounds halves up; match it.
            int k = (int)Math.Floor(u / ValleySpacing + 0.5);
            double lRaw = u - k * ValleySpacing;
            double own = 38 * Math.Sin(z / 260 + k * 2.1);
            double l = lRaw - own;
            double floor = 46 + 22 * PaleNoise.Noise2(z / 310, k * 7.3, Seed + 3);
            return new Frame { k = k, l = l, floor = floor };
        }

        public static double ValleyX(int k, double l, double z) => Meander(z) + k * ValleySpacing + 38 * Math.Sin(z / 260 + k * 2.1) + l;

        static double HollowB(double z)
        {
            double D = BottomEvery, W = HollowWidth;
            double n = Math.Floor(z / D);
            double t = z - n * D;
            double I = 0;
            if (t > D - W)
            {
                double x = t - (D - W);
                I = 0.5 * x - (W / (4 * Math.PI)) * Math.Sin(2 * Math.PI * x / W);
            }
            return n * (W / 2) + I;
        }

        /// <summary>0 on the slopes, 1 at the very bottom of a hollow.</summary>
        public static double Hollowness(double z)
        {
            double D = BottomEvery, W = HollowWidth;
            double t = ((z % D) + D) % D;
            if (t < D - W) return 0;
            double x = t - (D - W);
            return 0.5 - 0.5 * Math.Cos(2 * Math.PI * x / W);
        }

        /// <summary>z of the next Turn (the bottom) at or after z.</summary>
        public static double NextTurnZ(double z)
        {
            double D = BottomEvery, W = HollowWidth;
            double n = Math.Floor((z + W / 2) / D);
            return (n + 1) * D - W / 2;
        }

        static double Tilt(double z) => -Slope * (z - HollowB(z));

        /// <summary>Snow height without features (kickers, crevasses, tunnel beds).</summary>
        public static double BaseHeight(double x, double z)
        {
            var f = ValleyFrame(x, z);
            double d = Math.Max(0, Math.Abs(f.l) - f.floor);
            double wall = 250 * Math.Pow(PaleNoise.Smoothstep(0, 310, d), 1.25) + 0.08 * d;
            double peaks = PaleNoise.Ridged(x / 230, z / 230, 4, Seed) * 170 * PaleNoise.Smoothstep(20, 230, d);
            double rollers = PaleNoise.Fbm(x / 46, z / 46, 3, Seed + 9) * 2.2 + PaleNoise.Noise2(x / 11, z / 11, Seed + 5) * 0.35;
            double lean = 0.04 * f.l * PaleNoise.Noise2(z / 500, f.k, Seed + 11);
            return Tilt(z) + wall + peaks + rollers + lean;
        }

        // ---- Features --------------------------------------------------------------------

        static readonly Dictionary<long, Feature> cache = new Dictionary<long, Feature>();
        static readonly (double, Kind)[] Table =
        {
            (0.17, Kind.Kicker), (0.29, Kind.Crevasse), (0.43, Kind.Tunnel), (0.59, Kind.Seracs),
            (0.73, Kind.Falls), (0.84, Kind.Frozen), (1.00, Kind.None),
        };

        public static Feature FeatureAt(int k, int j)
        {
            long key = (long)k * 100003L + j;
            if (cache.TryGetValue(key, out var f)) return f;
            f = Make(k, j);
            if (cache.Count > 4000) cache.Clear();
            cache[key] = f;
            return f;
        }

        static Feature Make(int k, int j)
        {
            double z0 = j * SlotLength;
            double R(int n) => PaleNoise.Hash2(k * 977 + n, j, Seed + 101);
            double roll = R(1);
            var type = Kind.None;
            foreach (var (t, name) in Table) if (roll < t) { type = name; break; }

            double zMid = z0 + SlotLength / 2;
            if (Hollowness(z0) > 0.02 || Hollowness(z0 + SlotLength) > 0.02 || Hollowness(zMid) > 0.02) type = Kind.None;
            if (k == 0 && z0 < StartClear && z0 > -400) type = Kind.None;

            double floor = 46 + 22 * PaleNoise.Noise2(zMid / 310, k * 7.3, Seed + 3);
            double side = (R(2) * 2 - 1) * Math.Max(0, floor - 14);
            var f = new Feature { k = k, j = j, type = type, z0 = z0, side = side, id = k + ":" + j };

            switch (type)
            {
                case Kind.Kicker:
                    f.zk = z0 + 10 + R(3) * 40; f.len = 11 + R(4) * 6; f.height = 2.2 + R(5) * 2.2; f.halfWidth = 5 + R(6) * 3;
                    break;
                case Kind.Crevasse:
                {
                    f.zc = z0 + 30 + R(3) * 20; f.width = 5 + R(4) * 3.5; f.depth = 34; f.skew = (R(5) * 2 - 1) * 0.25; f.reach = floor + 40;
                    int nb = 1 + (R(6) > 0.45 ? 1 : 0);
                    f.bridges = new Bridge[nb];
                    for (int b = 0; b < nb; b++) f.bridges[b] = new Bridge { l = (R(7 + b) * 2 - 1) * (floor - 12), half = 1.5 + R(9 + b) * 0.8 };
                    break;
                }
                case Kind.Tunnel:
                {
                    f.R = 6.2 + R(3) * 1.6;
                    double len = 46 + R(4) * 22;
                    double za = z0 + 6, zb = za + len, lat = side * 0.6;
                    double xa = ValleyX(k, lat, za), xb = ValleyX(k, lat, zb);
                    const double sink = 0.15;
                    double ya = BaseHeight(xa, za) + f.R - sink, yb = BaseHeight(xb, zb) + f.R - sink;
                    f.a = new Vector3((float)xa, (float)ya, (float)za);
                    f.b = new Vector3((float)xb, (float)yb, (float)zb);
                    f.tubeLen = (f.b - f.a).magnitude;
                    f.dir = (f.b - f.a).normalized;
                    f.shell = 0.55;
                    break;
                }
                case Kind.Seracs:
                {
                    int n = 3 + (int)Math.Floor(R(3) * 4);
                    double cz = z0 + 20 + R(4) * 40;
                    f.shards = new Pillar[n];
                    for (int s = 0; s < n; s++)
                    {
                        double l = side + (R(10 + s) * 2 - 1) * 9, z = cz + (R(20 + s) * 2 - 1) * 9;
                        double x = ValleyX(k, l, z), rad = 1.4 + R(30 + s) * 2.6;
                        f.shards[s] = new Pillar { x = (float)x, z = (float)z, y = (float)(BaseHeight(x, z) - 1.2), r = (float)rad, h = (float)(rad * (2.2 + R(40 + s) * 2.4)), seed = k * 31 + j * 7 + s };
                    }
                    break;
                }
                case Kind.Falls:
                {
                    double len = 30 + R(3) * 18, za = z0 + 14, zb = za + len;
                    double xa = ValleyX(k, side, za), xb = ValleyX(k, side, zb);
                    double ya = BaseHeight(xa, za) + 0.55, yb = BaseHeight(xb, zb) + 1.9, lift = 0;
                    for (int i = 1; i < 10; i++)
                    {
                        double t = i / 10.0, x = xa + (xb - xa) * t, z = za + (zb - za) * t;
                        double need = BaseHeight(x, z) + 0.45 - (ya + (yb - ya) * t);
                        if (need > lift) lift = need;
                    }
                    ya += lift; yb += lift;
                    f.rail = new Rail { a = new Vector3((float)xa, (float)ya, (float)za), b = new Vector3((float)xb, (float)yb, (float)zb) };
                    break;
                }
                case Kind.Frozen:
                {
                    double z = z0 + 25 + R(3) * 30, x = ValleyX(k, side, z), rad = 4 + R(4) * 3;
                    f.block = new Pillar { x = (float)x, z = (float)z, y = (float)(BaseHeight(x, z) - 1), r = (float)rad, h = (float)(rad * 1.6), kind = FrozenKinds[(int)Math.Floor(R(5) * FrozenKinds.Length)], seed = k * 13 + j };
                    break;
                }
            }
            return f;
        }

        /// <summary>The features whose footprint could reach z in valley k (slot j and its neighbours).</summary>
        public static Feature[] FeaturesNear(int k, double z)
        {
            int j = (int)Math.Floor(z / SlotLength);
            return new[] { FeatureAt(k, j - 1), FeatureAt(k, j), FeatureAt(k, j + 1) };
        }

        static void SegXZ(double x, double z, Vector3 a, Vector3 b, out double d, out double t)
        {
            double dx = b.x - a.x, dz = b.z - a.z, L2 = dx * dx + dz * dz;
            t = ((x - a.x) * dx + (z - a.z) * dz) / L2;
            double tc = Math.Min(1, Math.Max(0, t));
            double px = a.x + dx * tc, pz = a.z + dz * tc;
            d = Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz));
        }

        /// <summary>Full snow height: kickers, crevasses (with their cornice lips) and the beds under tunnels.</summary>
        public static double Height(double x, double z)
        {
            double h = BaseHeight(x, z);
            var fr = ValleyFrame(x, z);
            double l = fr.l;
            foreach (var f in FeaturesNear(fr.k, z))
            {
                if (f.type == Kind.Kicker)
                {
                    double s = z - f.zk, lat = Math.Abs(l - f.side);
                    if (s > 0 && s < f.len + 1.4 && lat < f.halfWidth + 2.5)
                    {
                        double w = 1 - PaleNoise.Smoothstep(f.halfWidth, f.halfWidth + 2.5, lat);
                        double bump = s <= f.len ? f.height * Math.Pow(s / f.len, 2) : f.height * (1 - (s - f.len) / 1.4);
                        h += bump * w;
                    }
                }
                else if (f.type == Kind.Crevasse)
                {
                    double zl = z - (f.zc + f.skew * (l - f.side));
                    double dz = Math.Abs(zl);
                    if (dz < f.width / 2 + 0.8 && Math.Abs(l) < f.reach)
                    {
                        double open = PaleNoise.Smoothstep(f.width / 2 + 0.6, f.width / 2 - 0.4, dz);
                        foreach (var b in f.bridges) open *= PaleNoise.Smoothstep(b.half - 0.3, b.half + 0.4, Math.Abs(l - b.l));
                        open *= 1 - PaleNoise.Smoothstep(f.reach - 25, f.reach, Math.Abs(l));
                        h -= f.depth * open;
                    }
                    if (zl < -f.width / 2 && zl > -f.width / 2 - 4 && Math.Abs(l) < f.reach - 20)
                    {
                        double u = (zl + f.width / 2 + 4) / 4;
                        h += 0.9 * u * u;
                    }
                }
                else if (f.type == Kind.Tunnel)
                {
                    SegXZ(x, z, f.a, f.b, out double d, out double t);
                    if (t > -0.02 && t < 1.02 && d < f.R * 0.95)
                    {
                        double ay = f.a.y + (f.b.y - f.a.y) * Math.Min(1, Math.Max(0, t));
                        double floorY = ay - Math.Sqrt(Math.Max(0, f.R * f.R - d * d)) - 0.9;
                        h = Math.Min(h, floorY);
                    }
                }
            }
            return h;
        }

        public static float H(float x, float z) => (float)Height(x, z);

        public static Vector3 Normal(float x, float z)
        {
            const float e = 0.45f;
            double hx = Height(x + e, z) - Height(x - e, z);
            double hz = Height(x, z + e) - Height(x, z - e);
            return new Vector3((float)-hx, 2 * e, (float)-hz).normalized;
        }

        /// <summary>The open crevasse under a point (with a margin round its edge), or null.</summary>
        public static Feature CrevasseUnder(double x, double z, double margin = 0)
        {
            var fr = ValleyFrame(x, z);
            foreach (var f in FeaturesNear(fr.k, z))
            {
                if (f.type != Kind.Crevasse) continue;
                double dz = Math.Abs(z - (f.zc + f.skew * (fr.l - f.side)));
                if (dz < f.width / 2 + margin && Math.Abs(fr.l) < f.reach - 10)
                {
                    bool open = true;
                    foreach (var b in f.bridges) if (Math.Abs(fr.l - b.l) < b.half + 0.2) open = false;
                    if (open) return f;
                }
            }
            return null;
        }

        /// <summary>A crevasse under a point, open or bridged (for scoring gaps and bridges).</summary>
        public static Feature CrevasseInfo(double x, double z, out bool bridged)
        {
            bridged = false;
            var fr = ValleyFrame(x, z);
            foreach (var f in FeaturesNear(fr.k, z))
            {
                if (f.type != Kind.Crevasse) continue;
                double dz = Math.Abs(z - (f.zc + f.skew * (fr.l - f.side)));
                if (dz < f.width / 2 && Math.Abs(fr.l) < f.reach - 10)
                {
                    foreach (var b in f.bridges) if (Math.Abs(fr.l - b.l) < b.half + 0.2) bridged = true;
                    return f;
                }
            }
            return null;
        }

        public struct TubeLocal { public double s, d; public Vector3 r, c; }

        public static TubeLocal TunnelLocal(Feature f, Vector3 p)
        {
            Vector3 v = p - f.a;
            float s = Vector3.Dot(v, f.dir);
            Vector3 c = f.a + f.dir * s;
            Vector3 r = p - c;
            return new TubeLocal { s = s, d = r.magnitude, r = r, c = c };
        }

        public static IEnumerable<Feature> Near(double x, double z, Kind kind)
        {
            var fr = ValleyFrame(x, z);
            foreach (var f in FeaturesNear(fr.k, z)) if (f.type == kind) yield return f;
        }

        /// <summary>The warlock's quarters: a tower on a spire above the first valley, where the run begins.</summary>
        public static Vector3 Quarters
        {
            get
            {
                const double z = -40;
                double x = ValleyX(0, -118, z);
                return new Vector3((float)x, (float)(BaseHeight(x, z) + 36), (float)z);
            }
        }
    }
}
