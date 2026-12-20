using System;
using System.Collections.Generic;
using UnityEngine;
using static Elsewhere.Car.CarRng;

namespace Elsewhere.Car
{
    public enum Surface { Grass, Tarmac, Verge, Gravel, Ice }

    public class Road
    {
        public string id, joinStart, joinEnd;
        public Surface surface;
        public float half;
        public bool closed;
        public double[,] pts;
        public float[] xs, zs, ys, extra;
        public int n;
        public double len;
        public float Y(int i) => ys[i] + extra[i];
    }

    public struct RoadHit
    {
        public double d, t, y, side, tx, tz;
        public Road road;
        public int i;
    }

    public struct Ground
    {
        public double y, water;
        public Surface surface;
        public Road road;
        public bool ice;
    }

    public struct Collider2
    {
        public float x, z, r;
        public string kind;
    }

    public enum ActKind { Trap, Danger, Drift }

    public class Activity
    {
        public ActKind kind;
        public string name;
        public Road r;
        public int i, i0, i1, crestI;
        public float x, z, y;
    }

    public struct Building { public string kind; public float x, z, r, rot; }

    /// <summary>One placed thing (tree, rock, beast): position, scale, yaw, plus a spare value.</summary>
    public struct Placed { public float x, y, z, s, yaw, extra; }

    /// <summary>
    /// The Braes: a 3.2 km Scottish-borders island of highlands, glen and loch, moor, forest and chalk downs
    /// that drop sheer into the sea. Height field, roads, surfaces, landmarks, activities and colliders,
    /// ported number for number from the web preview's world.js so it's the same land in both (Unity
    /// draws it mirrored, like every port here: x stays x, but Unity is left-handed).
    /// Everything here is mechanics; looks live in CarTheme and CarArt.
    /// </summary>
    public class CarWorld
    {
        public const double SIZE = 3200, HALF = SIZE / 2;
        public const int N = 640;
        public const double STEP = SIZE / N;
        public const double SEA = 0;
        public static readonly double LochX = -40, LochZ = -150, LochRx = 380, LochRz = 115, LochLevel = 32, LochRot = 0.12;
        public static readonly double IslandX = 150, IslandZ = -165, IslandR = 42;
        public const float ROAD_LIFT = 0.12f;

        public static CarWorld Current;

        readonly CarNoise NZ = new CarNoise(11), NZ2 = new CarNoise(97);
        public readonly List<Road> roads = new List<Road>();
        readonly Dictionary<int, List<int>> roadHash = new Dictionary<int, List<int>>();
        const int RCELL = 24;
        static int HKey(int cx, int cz) => (cx + 4096) * 8192 + (cz + 4096);

        public readonly float[] H = new float[(N + 1) * (N + 1)];
        public readonly float[] BIOME = new float[(N + 1) * (N + 1) * 4];   // moor, forest, downs, road verge

        public double PortalX = 236, PortalZ = 352, PortalHeading;
        public readonly List<Activity> Activities = new List<Activity>();
        public readonly List<double[]> PlacesClear = new List<double[]>();

        public static readonly Building[] Buildings =
        {
            new Building { kind = "cottage", x = 610, z = 400, r = 10, rot = 0.3f },
            new Building { kind = "cottage", x = 980, z = 300, r = 10, rot = 1.1f },
            new Building { kind = "cottage", x = -420, z = 40, r = 10, rot = -0.2f },
            new Building { kind = "cottage", x = -700, z = 640, r = 10, rot = 0.8f },
            new Building { kind = "cottage", x = 330, z = -820, r = 10, rot = 2.0f },
            new Building { kind = "lighthouse", x = 850, z = 838, r = 12, rot = 0 },
            new Building { kind = "stones", x = 900, z = -10, r = 18, rot = 0 },
        };

        struct Crest { public string road; public double at; public int len; public double h; }
        static readonly Crest[] Crests =
        {
            new Crest { road = "ring", at = 0.075, len = 26, h = 2.6 },
            new Crest { road = "ring", at = 0.83, len = 22, h = 2.2 },
            new Crest { road = "stage", at = 0.42, len = 18, h = 2.0 },
        };

        static readonly double[,] PASS = { { 1140, -180 }, { 1010, -450 }, { 800, -560 }, { 650, -720 }, { 470, -860 }, { 300, -770 }, { 120, -870 }, { -80, -790 }, { -320, -710 }, { -560, -570 }, { -820, -430 }, { -1000, -170 } };

        // ---- Height field ------------------------------------------------------------------------------
        public double CoastZ(double x) => 930 + 55 * Math.Sin(x / 260 + 1) + 22 * NZ.N2(x / 120, 3.3) + 10 * NZ.N2(x / 40, 8.1);

        public double LochD(double x, double z)
        {
            double c = Math.Cos(LochRot), s = Math.Sin(LochRot);
            double dx = x - LochX, dz = z - LochZ;
            double u = (dx * c + dz * s) / LochRx, v = (-dx * s + dz * c) / LochRz;
            return Math.Sqrt(u * u + v * v + 0.0) + 0.06 * NZ.N2(x / 60, z / 60);
        }

        public bool InLoch(double x, double z) => LochD(x, z) < 0.985 && Hypot(x - IslandX, z - IslandZ) > IslandR;

        static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        double PassDist(double x, double z)
        {
            double best = 1e9;
            for (int k = 0; k < PASS.GetLength(0) - 1; k++)
            {
                double ax = PASS[k, 0], az = PASS[k, 1], bx = PASS[k + 1, 0], bz = PASS[k + 1, 1];
                double ex = bx - ax, ez = bz - az, L2 = ex * ex + ez * ez;
                double t = Clamp(((x - ax) * ex + (z - az) * ez) / L2, 0, 1);
                double d = Hypot(x - ax - ex * t, z - az - ez * t);
                if (d < best) best = d;
            }
            return best + NZ.N2(x / 140, z / 140) * 30;
        }

        public double RawHeight(double x, double z)
        {
            double roll = NZ.Fbm(x / 900, z / 900, 4) * 48 + NZ.Fbm(x / 230, z / 230, 3) * 12 + NZ2.Fbm(x / 70, z / 70, 2) * 2.2;
            double h = 52 + roll;

            // Highlands to the north, with a glen carved where the pass road threads through
            double m = Smooth(120, 950, -z) * (1 - 0.72 * (1 - Smooth(40, 230, PassDist(x, z))));
            double ridge = NZ2.Ridged(x / 720 + 3.1, z / 720 - 1.7, 6);
            h += m * (ridge * 380 + NZ.Fbm(x / 300, z / 300, 3) * 50);

            // Rolling moor east, forest hills west
            h += Smooth(300, 900, x) * (NZ.Fbm(x / 400 + 9, z / 400, 3) * 30 + 12);
            h += Smooth(300, 900, -x) * (NZ2.Ridged(x / 500, z / 500, 4) * 70);

            // Border mountains keep you in (east, west, north)
            double edge = Math.Max(Math.Abs(x), -z);
            h += Smooth(1180, 1560, edge) * (220 + NZ2.Ridged(x / 300, z / 300, 4) * 220);

            // Chalk downs toward the southern sea: gentle, high, then a sheer drop
            double cz = CoastZ(x);
            double downs = Smooth(420, 820, z);
            h = Lerp(h, 58 + NZ.Fbm(x / 350, z / 350, 3) * 16 + (cz - z) * 0.015, downs * 0.85);
            if (z > cz - 4)
            {
                double t = Clamp((z - (cz - 4)) / 10, 0, 1);
                h = Lerp(h, -16 - NZ.N2(x / 50, z / 50) * 3, t * t * (3 - 2 * t));
            }
            if (z > cz + 6) h = Math.Min(h, -14 - (z - cz) * 0.02);

            // The glen and the loch
            double d = LochD(x, z);
            if (d < 2.6)
            {
                double floor = LochLevel - 14 * Clamp(1 - d, 0, 1) - 1.5;
                double shore = LochLevel + 3 + (d - 1) * 8;
                double target = d < 1 ? floor : shore;
                h = Lerp(target, h, Smooth(1.0, 2.6, d));
            }
            // Castle island
            double di = Hypot(x - IslandX, z - IslandZ);
            if (di < IslandR * 1.6) h = Lerp(LochLevel + 7, h, Smooth(IslandR * 0.7, IslandR * 1.6, di));
            return h;
        }

        // ---- Roads -----------------------------------------------------------------------------------
        static Road Def(string id, Surface s, float half, bool closed, string js, string je, double[,] pts)
            => new Road { id = id, surface = s, half = half, closed = closed, joinStart = js, joinEnd = je, pts = pts };

        static List<Road> RoadDefs() => new List<Road>
        {
            Def("ring", Surface.Tarmac, 4.6f, true, null, null, new double[,] {
                { 250, 330 }, { 560, 370 }, { 880, 300 }, { 1080, 120 }, { 1140, -180 }, { 1010, -450 }, { 800, -560 }, { 650, -720 },
                { 470, -860 }, { 300, -770 }, { 120, -870 }, { -80, -790 }, { -320, -710 }, { -560, -570 }, { -820, -430 }, { -1000, -170 },
                { -1060, 150 }, { -950, 430 }, { -720, 640 }, { -450, 832 }, { -160, 892 }, { 150, 925 }, { 450, 893 }, { 690, 845 },
                { 640, 560 }, { 430, 470 } }),
            Def("glen", Surface.Tarmac, 4.0f, false, "ring", "ring", new double[,] {
                { 250, 330 }, { 300, 140 }, { 230, -5 }, { 60, 0 }, { -160, 10 }, { -380, -40 }, { -520, -170 }, { -620, -360 }, { -820, -430 } }),
            Def("stage", Surface.Gravel, 3.4f, false, "ring", "ring", new double[,] {
                { -1000, -170 }, { -860, -90 }, { -760, 60 }, { -860, 200 }, { -760, 330 }, { -900, 380 }, { -1150, 330 }, { -1230, 120 },
                { -1180, -40 }, { -1060, 150 } }),
            Def("moor", Surface.Gravel, 3.2f, false, "ring", "ring", new double[,] {
                { 880, 300 }, { 760, 160 }, { 820, -40 }, { 960, -120 }, { 1140, -180 } }),
        };

        const double ROAD_STEP = 2;
        const double GRADE = 0.13;

        /// <summary>three.js's CatmullRomCurve3 ('centripetal', 0.5), spaced by arc length exactly as
        /// getSpacedPoints does it (200 arc-length divisions), so the roads land where the web's do.</summary>
        static List<double[]> SplinePoints(Road def, out double len)
        {
            int l = def.pts.GetLength(0);
            bool closed = def.closed;
            double[] P(int k) => new[] { def.pts[k, 0], 0.0, def.pts[k, 1] };
            double[] GetPoint(double t)
            {
                double p = (l - (closed ? 0 : 1)) * t;
                int intPoint = (int)Math.Floor(p);
                double weight = p - intPoint;
                if (closed) intPoint += intPoint > 0 ? 0 : ((int)Math.Floor(Math.Abs(intPoint) / (double)l) + 1) * l;
                else if (weight == 0 && intPoint == l - 1) { intPoint = l - 2; weight = 1; }
                double[] p0, p3;
                if (closed || intPoint > 0) p0 = P((intPoint - 1) % l);
                else { var a = P(0); var b = P(1); p0 = new[] { a[0] - b[0] + a[0], 0.0, a[2] - b[2] + a[2] }; }
                var p1 = P(intPoint % l); var p2 = P((intPoint + 1) % l);
                if (closed || intPoint + 2 < l) p3 = P((intPoint + 2) % l);
                else { var a = P(l - 1); var b = P(l - 2); p3 = new[] { a[0] - b[0] + a[0], 0.0, a[2] - b[2] + a[2] }; }
                double D2(double[] u, double[] v) { double dx = u[0] - v[0], dy = u[1] - v[1], dz = u[2] - v[2]; return dx * dx + dy * dy + dz * dz; }
                double dt0 = Math.Pow(D2(p0, p1), 0.25), dt1 = Math.Pow(D2(p1, p2), 0.25), dt2 = Math.Pow(D2(p2, p3), 0.25);
                if (dt1 < 1e-4) dt1 = 1.0;
                if (dt0 < 1e-4) dt0 = dt1;
                if (dt2 < 1e-4) dt2 = dt1;
                var o = new double[3];
                for (int c = 0; c < 3; c++)
                {
                    double x0 = p0[c], x1 = p1[c], x2 = p2[c], x3 = p3[c];
                    double t1 = (x1 - x0) / dt0 - (x2 - x0) / (dt0 + dt1) + (x2 - x1) / dt1;
                    double t2 = (x2 - x1) / dt1 - (x3 - x1) / (dt1 + dt2) + (x3 - x2) / dt2;
                    t1 *= dt1; t2 *= dt1;
                    double c0 = x1, c1 = t1, c2 = -3 * x1 + 3 * x2 - 2 * t1 - t2, c3 = 2 * x1 - 2 * x2 + t1 + t2;
                    double w = weight;
                    o[c] = c0 + c1 * w + c2 * w * w + c3 * w * w * w;
                }
                return o;
            }
            const int div = 200;
            var lengths = new double[div + 1];
            var last = GetPoint(0); double sum = 0;
            for (int p = 1; p <= div; p++)
            {
                var cur = GetPoint(p / (double)div);
                double dx = cur[0] - last[0], dy = cur[1] - last[1], dz = cur[2] - last[2];
                sum += Math.Sqrt(dx * dx + dy * dy + dz * dz);
                lengths[p] = sum; last = cur;
            }
            len = lengths[div];
            double UtoT(double u)
            {
                int il = lengths.Length;
                double target = u * lengths[il - 1];
                int low = 0, high = il - 1, i;
                while (low <= high)
                {
                    i = (int)Math.Floor(low + (high - low) / 2.0);
                    double cmp = lengths[i] - target;
                    if (cmp < 0) low = i + 1;
                    else if (cmp > 0) high = i - 1;
                    else { high = i; break; }
                }
                i = high;
                if (lengths[i] == target) return i / (double)(il - 1);
                double before = lengths[i], after = lengths[i + 1];
                return (i + (target - before) / (after - before)) / (il - 1);
            }
            int n = Math.Max(8, Round(len / ROAD_STEP));
            var pts = new List<double[]>(n + 1);
            for (int d = 0; d <= n; d++) pts.Add(GetPoint(UtoT(d / (double)n)));
            if (closed) pts.RemoveAt(pts.Count - 1);
            return pts;
        }

        void BuildRoads()
        {
            foreach (var def in RoadDefs())
            {
                var pts = SplinePoints(def, out double len);
                int n = pts.Count;
                var xs = new float[n]; var zs = new float[n]; var ys = new float[n];
                for (int i = 0; i < n; i++) { xs[i] = (float)pts[i][0]; zs[i] = (float)pts[i][2]; ys[i] = (float)RawHeight(xs[i], zs[i]); }
                for (int i = 0; i < n; i++)
                {
                    if (LochD(xs[i], zs[i]) < 1.5) ys[i] = (float)Math.Max(ys[i], LochLevel + 2.5);
                    ys[i] = Math.Max(ys[i], 6f);
                }
                const int W = 14;
                for (int pass = 0; pass < 3; pass++)
                {
                    var src = (float[])ys.Clone();
                    for (int i = 0; i < n; i++)
                    {
                        double s = 0; int c = 0;
                        for (int k = -W; k <= W; k++)
                        {
                            int j = i + k;
                            if (def.closed) j = ((j % n) + n) % n; else if (j < 0 || j >= n) continue;
                            s += src[j]; c++;
                        }
                        ys[i] = (float)(s / c);
                    }
                }
                double g = GRADE * ROAD_STEP;
                for (int rep = 0; rep < (def.closed ? 2 : 1); rep++)
                {
                    for (int i = 1; i < n + (def.closed ? n : 0); i++)
                    {
                        int a = (i - 1) % n, b = i % n; ys[b] = (float)Clamp(ys[b], ys[a] - g, ys[a] + g);
                    }
                    for (int i = n - 2 + (def.closed ? n : 0); i >= 0; i--)
                    {
                        int a = (i + 1) % n, b = i % n; ys[b] = (float)Clamp(ys[b], ys[a] - g, ys[a] + g);
                    }
                }
                def.xs = xs; def.zs = zs; def.ys = ys; def.n = n; def.len = len; def.extra = new float[n];
                roads.Add(def);
            }
            foreach (var r in roads)
            {
                if (r.closed) continue;
                const int blend = 40;
                foreach (var (end, joinId) in new[] { (0, r.joinStart), (r.n - 1, r.joinEnd) })
                {
                    var host = roads.Find(q => q.id == joinId);
                    if (host == null) continue;
                    double target = NearestOnRoadY(host, r.xs[end], r.zs[end]);
                    double diff = target - r.ys[end];
                    for (int k = 0; k < blend; k++)
                    {
                        int i = end == 0 ? k : r.n - 1 - k;
                        double w = 1 - k / (double)blend;
                        r.ys[i] = (float)(r.ys[i] + diff * w * w * (3 - 2 * w));
                    }
                }
            }
            for (int ri = 0; ri < roads.Count; ri++)
            {
                var r = roads[ri];
                for (int i = 0; i < r.n; i++)
                {
                    int k = HKey((int)Math.Floor(r.xs[i] / (double)RCELL), (int)Math.Floor(r.zs[i] / (double)RCELL));
                    if (!roadHash.TryGetValue(k, out var a)) roadHash[k] = a = new List<int>();
                    a.Add(ri); a.Add(i);
                }
            }
        }

        static double NearestOnRoadY(Road r, double x, double z)
        {
            double best = 1e9; int bi = 0;
            for (int i = 0; i < r.n; i++) { double dx = r.xs[i] - x, dz = r.zs[i] - z, d = dx * dx + dz * dz; if (d < best) { best = d; bi = i; } }
            return r.ys[bi] + (double)r.extra[bi];
        }

        public Road RoadById(string id) => roads.Find(q => q.id == id);

        /// <summary>Nearest road point to (x, z) within range. road is null if there's none.</summary>
        public RoadHit RoadAt(double x, double z, double range = 30)
        {
            var res = new RoadHit { d = 1e9 };
            int cx = (int)Math.Floor(x / RCELL), cz = (int)Math.Floor(z / RCELL);
            int reach = (int)Math.Ceiling(range / RCELL);
            double best = range * range; int br = -1, bi = 0;
            for (int a = -reach; a <= reach; a++)
                for (int b = -reach; b <= reach; b++)
                {
                    if (!roadHash.TryGetValue(HKey(cx + a, cz + b), out var arr)) continue;
                    for (int k = 0; k < arr.Count; k += 2)
                    {
                        var rr = roads[arr[k]]; int i = arr[k + 1];
                        double dx = rr.xs[i] - x, dz = rr.zs[i] - z, d = dx * dx + dz * dz;
                        if (d < best) { best = d; br = arr[k]; bi = i; }
                    }
                }
            if (br < 0) return res;
            var r = roads[br];
            int j = r.closed ? (bi + 1) % r.n : Math.Min(bi + 1, r.n - 1);
            int h = r.closed ? (bi - 1 + r.n) % r.n : Math.Max(bi - 1, 0);
            int i0 = bi, i1 = j;
            double Proj(int p, int q)
            {
                double ex = r.xs[q] - r.xs[p], ez = r.zs[q] - r.zs[p];
                double L2 = ex * ex + ez * ez; if (L2 == 0) L2 = 1;
                return Clamp(((x - r.xs[p]) * ex + (z - r.zs[p]) * ez) / L2, 0, 1);
            }
            double t = Proj(bi, j);
            if (t <= 0 && h != bi) { i0 = h; i1 = bi; t = Proj(h, bi); }
            double px = Lerp(r.xs[i0], r.xs[i1], t), pz = Lerp(r.zs[i0], r.zs[i1], t);
            double tx = r.xs[i1] - r.xs[i0], tz = r.zs[i1] - r.zs[i0];
            double tl = Hypot(tx, tz); if (tl == 0) tl = 1;
            res.d = Hypot(x - px, z - pz);
            res.side = ((x - px) * (-tz) + (z - pz) * tx) / tl;
            res.road = r; res.i = i0; res.t = t;
            res.y = Lerp(r.ys[i0] + (double)r.extra[i0], r.ys[i1] + (double)r.extra[i1], t);
            res.tx = tx / tl; res.tz = tz / tl;
            return res;
        }

        // ---- Grid ------------------------------------------------------------------------------------
        void BuildGrid()
        {
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    double x = -HALF + i * STEP, z = -HALF + j * STEP;
                    H[j * (N + 1) + i] = (float)RawHeight(x, z);
                }
            foreach (var c in Crests)
            {
                var r = RoadById(c.road);
                int i0 = Round(c.at * r.n);
                for (int k = -c.len; k <= c.len; k++)
                {
                    int i = ((i0 + k + r.n) % r.n + r.n) % r.n;
                    double u = k / (double)c.len;
                    double bump = u < 0 ? c.h * Math.Pow(1 + u, 1.6) : c.h * Math.Pow(Math.Max(0, 1 - u * 3.2), 2);
                    r.extra[i] = (float)Math.Max(r.extra[i], bump);
                }
            }
            { var q = RoadAt(PortalX, PortalZ, 80); FlattenDisc(PortalX, PortalZ, 16, q.road != null ? q.y - 0.15 : (double?)null); }
            foreach (var b in Buildings) FlattenDisc(b.x, b.z, b.r, null);
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    double x = -HALF + i * STEP, z = -HALF + j * STEP;
                    var q = RoadAt(x, z, 40);
                    if (q.road == null) continue;
                    double half = q.road.half;
                    double w = 1 - Smooth(half + 1.5, half + 30, q.d);
                    if (w <= 0) continue;
                    int k = j * (N + 1) + i;
                    H[k] = (float)Lerp(H[k], q.y - 0.12, w);
                    BIOME[k * 4 + 3] = (float)Math.Max(BIOME[k * 4 + 3], 1 - Smooth(half + 1, half + 7, q.d));
                }
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    double x = -HALF + i * STEP, z = -HALF + j * STEP; int k = (j * (N + 1) + i) * 4;
                    BIOME[k] = (float)Smooth(250, 700, x + NZ.N2(x / 200, z / 200) * 150);
                    BIOME[k + 1] = (float)(Smooth(250, 650, -x + NZ.N2(x / 180, z / 180 + 4) * 160) * (1 - Smooth(500, 800, z)));
                    BIOME[k + 2] = (float)Smooth(450, 800, z);
                }
        }

        void FlattenDisc(double x0, double z0, double r, double? y)
        {
            double y0 = y ?? GroundRaw(x0, z0);
            int i0 = (int)Math.Floor((x0 - r * 2 + HALF) / STEP), i1 = (int)Math.Ceiling((x0 + r * 2 + HALF) / STEP);
            int j0 = (int)Math.Floor((z0 - r * 2 + HALF) / STEP), j1 = (int)Math.Ceiling((z0 + r * 2 + HALF) / STEP);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    if (i < 0 || j < 0 || i > N || j > N) continue;
                    double x = -HALF + i * STEP, z = -HALF + j * STEP;
                    double w = 1 - Smooth(r, r * 2, Hypot(x - x0, z - z0));
                    int k = j * (N + 1) + i;
                    H[k] = (float)Lerp(H[k], y0, w);
                }
        }

        /// <summary>Terrain height, interpolated exactly like the mesh triangles.</summary>
        public double GroundRaw(double x, double z)
        {
            double fx = (x + HALF) / STEP, fz = (z + HALF) / STEP;
            int i = (int)Math.Floor(fx), j = (int)Math.Floor(fz);
            if (i < 0) i = 0; if (j < 0) j = 0; if (i > N - 1) i = N - 1; if (j > N - 1) j = N - 1;
            double u = Clamp(fx - i, 0, 1), v = Clamp(fz - j, 0, 1);
            const int W = N + 1;
            double ha = H[j * W + i], hb = H[j * W + i + 1], hc = H[(j + 1) * W + i], hd = H[(j + 1) * W + i + 1];
            if (u + v < 1) return ha + (hb - ha) * u + (hc - ha) * v;
            return hd + (hc - hd) * (1 - u) + (hb - hd) * (1 - v);
        }

        /// <summary>Drivable surface at (x, z): height, surface kind, and water level if any.</summary>
        public Ground At(double x, double z, bool frozen = false)
        {
            var g = new Ground { y = GroundRaw(x, z), surface = Surface.Grass };
            var q = RoadAt(x, z, 12);
            if (q.road != null)
            {
                double half = q.road.half;
                if (q.d < half + 0.4)
                {
                    g.y = Math.Max(g.y, q.y + ROAD_LIFT);
                    g.surface = q.road.surface; g.road = q.road;
                }
                else if (q.d < half + 1.6)
                {
                    g.y = Math.Max(g.y, Lerp(q.y + ROAD_LIFT, g.y, (q.d - half - 0.4) / 1.2));
                    g.surface = Surface.Verge;
                }
            }
            g.water = -1e9;
            if (z > CoastZ(x) - 10) g.water = SEA;
            if (LochD(x, z) < 1.05)
            {
                g.water = LochLevel;
                if (frozen && InLoch(x, z)) { g.y = Math.Max(g.y, LochLevel + 0.05); g.surface = Surface.Ice; g.ice = true; }
            }
            return g;
        }

        public Vector3 NormalAt(double x, double z, bool frozen)
        {
            const double e = 1.2;
            double hl = At(x - e, z, frozen).y, hr = At(x + e, z, frozen).y;
            double hd = At(x, z - e, frozen).y, hu = At(x, z + e, frozen).y;
            double nx = hl - hr, ny = 2 * e, nz = hd - hu, L = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            return new Vector3((float)(nx / L), (float)(ny / L), (float)(nz / L));
        }

        // ---- Activities --------------------------------------------------------------------------------
        void PlaceActivities()
        {
            var ring = RoadById("ring"); var glen = RoadById("glen"); var stage = RoadById("stage");
            Activity At(ActKind k, string name, Road r, double f)
            {
                int i = Round(f * (r.n - 1));
                return new Activity { kind = k, name = name, r = r, i = i, x = r.xs[i], z = r.zs[i], y = r.ys[i] + r.extra[i] };
            }
            Activities.Add(At(ActKind.Trap, "Glen straight", glen, 0.55));
            Activities.Add(At(ActKind.Trap, "Cliff top", ring, 0.74));
            Activities.Add(At(ActKind.Trap, "Moor mile", ring, 0.045));
            foreach (var c in Crests)
            {
                var r = RoadById(c.road);
                var a = At(ActKind.Danger, c.road == "stage" ? "Forest yump" : (c.at < 0.5 ? "Moor crest" : "Downs leap"), r, c.at - 1.0 / r.n * 30);
                a.crestI = Round(c.at * r.n);
                Activities.Add(a);
            }
            var d1 = At(ActKind.Drift, "Pass hairpins", ring, 0.3); d1.i0 = Round(0.3 * ring.n); d1.i1 = Round(0.42 * ring.n); Activities.Add(d1);
            var d2 = At(ActKind.Drift, "Stage switchbacks", stage, 0.05); d2.i0 = Round(0.05 * stage.n); d2.i1 = Round(0.35 * stage.n); Activities.Add(d2);
        }

        // ---- Colliders: circles in a spatial hash --------------------------------------------------------
        const int CCELL = 8;
        readonly Dictionary<int, List<int>> colHash = new Dictionary<int, List<int>>();
        public readonly List<Collider2> Colliders = new List<Collider2>();

        public void AddCollider(double x, double z, double r, string kind = "solid")
        {
            int id = Colliders.Count;
            Colliders.Add(new Collider2 { x = (float)x, z = (float)z, r = (float)r, kind = kind });
            int x0 = (int)Math.Floor((x - r) / CCELL), x1 = (int)Math.Floor((x + r) / CCELL);
            int z0 = (int)Math.Floor((z - r) / CCELL), z1 = (int)Math.Floor((z + r) / CCELL);
            for (int a = x0; a <= x1; a++)
                for (int b = z0; b <= z1; b++)
                {
                    int k = HKey(a, b);
                    if (!colHash.TryGetValue(k, out var arr)) colHash[k] = arr = new List<int>();
                    arr.Add(id);
                }
        }

        public void CollidersNear(double x, double z, List<int> outIds)
        {
            outIds.Clear();
            int cx = (int)Math.Floor(x / CCELL), cz = (int)Math.Floor(z / CCELL);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    if (colHash.TryGetValue(HKey(cx + a, cz + b), out var arr))
                        foreach (var c in arr) if (!outIds.Contains(c)) outIds.Add(c);
        }

        bool NearClear(double x, double z)
        {
            foreach (var c in PlacesClear) { double dx = x - c[0], dz = z - c[1]; if (dx * dx + dz * dz < c[2] * c[2]) return true; }
            return false;
        }

        // ---- Placement: everything with a collider gets placed here, so art and mechanics agree -------------
        public readonly Dictionary<string, List<Placed>> Trees = new Dictionary<string, List<Placed>>
        { { "pine", new List<Placed>() }, { "birch", new List<Placed>() }, { "oak", new List<Placed>() }, { "rowan", new List<Placed>() } };
        public static readonly Dictionary<string, float> TreeRadius = new Dictionary<string, float> { { "pine", 0.4f }, { "birch", 0.3f }, { "oak", 0.6f }, { "rowan", 0.3f } };
        public readonly List<Placed> Rocks = new List<Placed>();
        public readonly List<Placed> Sheep = new List<Placed>(), Coos = new List<Placed>();
        public readonly List<Vector3> Posts = new List<Vector3>();
        public readonly List<List<Vector3[]>> Dykes = new List<List<Vector3[]>>();   // per stretch: [foot L, top L, top R, foot R]
        public readonly List<Placed> Stones = new List<Placed>();
        public Vector3[] PortalPillars = new Vector3[2];

        void PlaceRoadside(Func<double> R)
        {
            foreach (var r in roads)
            {
                if (r.surface != Surface.Tarmac) continue;
                for (int i = 0; i < r.n; i += 25)
                {
                    int ip = (i + 1) % r.n;
                    double tx = r.xs[ip] - r.xs[i], tz = r.zs[ip] - r.zs[i], L = Hypot(tx, tz); if (L == 0) L = 1;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        double x = r.xs[i] - tz / L * (r.half + 1.6) * sd, z = r.zs[i] + tx / L * (r.half + 1.6) * sd;
                        if (RoadAt(x, z, 8).d < r.half + 1) continue;
                        Posts.Add(new Vector3((float)x, (float)GroundRaw(x, z), (float)z));
                    }
                }
            }
            var ring = RoadById("ring");
            var stretches = new[] { (0.66, 0.8, 1), (0.86, 0.95, -1), (0.02, 0.06, -1) };
            foreach (var (f0, f1, sd) in stretches)
            {
                var list = new List<Vector3[]>();
                int i0 = Round(f0 * ring.n), i1 = Round(f1 * ring.n);
                for (int i = i0; i <= i1; i += 2)
                {
                    int a = i % ring.n, b = (i + 1) % ring.n;
                    double tx = ring.xs[b] - ring.xs[a], tz = ring.zs[b] - ring.zs[a], L = Hypot(tx, tz); if (L == 0) L = 1;
                    double off = ring.half + 7 + NZ.N2(i / 30.0, 2) * 1.5;
                    double x = ring.xs[a] - tz / L * off * sd, z = ring.zs[a] + tx / L * off * sd;
                    double y = GroundRaw(x, z) - 0.2;
                    double hgt = 1.05 + R() * 0.25;
                    double nx = -tz / L * 0.35, nz = tx / L * 0.35;
                    list.Add(new[]
                    {
                        new Vector3((float)(x - nx), (float)y, (float)(z - nz)),
                        new Vector3((float)(x - nx * 0.6), (float)(y + hgt), (float)(z - nz * 0.6)),
                        new Vector3((float)(x + nx * 0.6), (float)(y + hgt + 0.05), (float)(z + nz * 0.6)),
                        new Vector3((float)(x + nx), (float)y, (float)(z + nz)),
                    });
                    AddCollider(x, z, 0.6, "wall");
                }
                Dykes.Add(list);
            }
        }

        void PlaceLandmarks(Func<double> R)
        {
            PlacesClear.Add(new[] { IslandX, IslandZ, 34.0 });
            foreach (var b in Buildings)
            {
                if (b.kind == "cottage")
                {
                    AddCollider(b.x, b.z, 4.2, "building");
                    AddCollider(b.x + Math.Cos(b.rot) * 3, b.z - Math.Sin(b.rot) * 3, 3.2, "building");
                    AddCollider(b.x - Math.Cos(b.rot) * 3, b.z + Math.Sin(b.rot) * 3, 3.2, "building");
                }
                else if (b.kind == "lighthouse") AddCollider(b.x, b.z, 2.8, "building");
                else if (b.kind == "stones")
                {
                    for (int k = 0; k < 11; k++)
                    {
                        double a = k / 11.0 * Math.PI * 2;
                        double x = b.x + Math.Cos(a) * 12, z = b.z + Math.Sin(a) * 12;
                        double h = 2.4 + R() * 2.2;
                        Stones.Add(new Placed { x = (float)x, y = (float)GroundRaw(x, z), z = (float)z, s = (float)h, yaw = (float)(R() * 3), extra = (float)R() });
                        AddCollider(x, z, 0.8, "stone");
                    }
                }
            }
            // The portal faces the road.
            var q = RoadAt(PortalX, PortalZ, 60);
            PortalHeading = Math.Atan2(q.road.xs[q.i] - PortalX, q.road.zs[q.i] - PortalZ);
            int pi = 0;
            foreach (var sx in new[] { -5.6, 5.6 })
            {
                double px = PortalX + Math.Cos(PortalHeading) * sx, pz = PortalZ - Math.Sin(PortalHeading) * sx;
                PortalPillars[pi++] = new Vector3((float)px, 0, (float)pz);
                AddCollider(px, pz, 1.2, "stone");
            }
            foreach (var a in Activities)
            {
                if (a.kind == ActKind.Drift) continue;
                SignSpot(a, out double sx, out double sz, out _);
                AddCollider(sx, sz, a.kind == ActKind.Trap ? 0.3 : 0.2, "post");
            }
        }

        /// <summary>Where an activity's camera or sign stands beside the road, and the road's heading there.</summary>
        public void SignSpot(Activity a, out double sx, out double sz, out double heading)
        {
            var r = a.r; int i = a.i, ip = (i + 1) % r.n;
            double tx = r.xs[ip] - r.xs[i], tz = r.zs[ip] - r.zs[i], L = Hypot(tx, tz); if (L == 0) L = 1;
            sx = r.xs[i] - tz / L * (r.half + 3); sz = r.zs[i] + tx / L * (r.half + 3);
            heading = Math.Atan2(tx, tz);
        }

        void PlaceScenery(Func<double> R)
        {
            for (int t = 0; t < 150000; t++)
            {
                double x = (R() - 0.5) * (SIZE - 60), z = (R() - 0.5) * (SIZE - 60);
                if (z > CoastZ(x) - 30) continue;
                double h = GroundRaw(x, z);
                if (h < 3 || h > 270) continue;
                if (LochD(x, z) < 1.15 && Hypot(x - IslandX, z - IslandZ) > IslandR) continue;
                var q = RoadAt(x, z, 14); if (q.road != null && q.d < q.road.half + 7) continue;
                if (NearClear(x, z)) continue;
                const double e = 3;
                double sl = Math.Abs(GroundRaw(x + e, z) - GroundRaw(x - e, z)) / (2 * e) + Math.Abs(GroundRaw(x, z + e) - GroundRaw(x, z - e)) / (2 * e);
                if (sl > 0.9) continue;
                double forest = Smooth(250, 650, -x + NZ.N2(x / 180, z / 180 + 4) * 160) * (1 - Smooth(500, 800, z));
                double clump = Smooth(0.0, 0.45, NZ2.Fbm(x / 260, z / 260, 3));
                double glen = 1 - Smooth(1.2, 3.2, LochD(x, z));
                double high = Smooth(160, 260, h);
                double dens = forest * (0.35 + clump * 0.65) + clump * 0.06 + glen * 0.12;
                dens *= 1 - high * 0.9;
                dens *= 1 - Smooth(450, 800, z) * 0.85;
                if (R() > dens) continue;
                string kind;
                double k = R();
                if (forest > 0.5) kind = k < 0.75 ? "pine" : "birch";
                else if (glen > 0.3) kind = k < 0.4 ? "birch" : k < 0.75 ? "oak" : k < 0.9 ? "rowan" : "pine";
                else kind = k < 0.4 ? "pine" : k < 0.65 ? "birch" : k < 0.85 ? "rowan" : "oak";
                double s = 0.75 + R() * 0.6;
                Trees[kind].Add(new Placed { x = (float)x, y = (float)(h - 0.2), z = (float)z, s = (float)s, yaw = (float)(R() * 6.28), extra = (float)(0.82 + R() * 0.3) });
                AddCollider(x, z, TreeRadius[kind] * s + 0.15, "tree");
            }
            for (int t = 0; t < 12000 && Rocks.Count < 1400; t++)
            {
                double x = (R() - 0.5) * (SIZE - 60), z = (R() - 0.5) * (SIZE - 60);
                if (z > CoastZ(x) - 20) continue;
                double h = GroundRaw(x, z); if (h < 4) continue;
                if (LochD(x, z) < 1.05) continue;
                var qq = RoadAt(x, z, 14); if (qq.road != null && qq.d < qq.road.half + 5) continue;
                if (NearClear(x, z)) continue;
                double want = Smooth(120, 260, h) * 0.5 + Smooth(300, 800, x) * 0.15 + 0.02;
                if (R() > want) continue;
                double s = 0.6 + R() * R() * 3.5;
                Rocks.Add(new Placed { x = (float)x, y = (float)(h - s * 0.3), z = (float)z, s = (float)s, yaw = (float)(R() * 6.28), extra = (float)R() });
                AddCollider(x, z, s * 0.85, "rock");
            }
            var spots = new List<(double, double, bool)>();
            for (int t = 0; t < 3000 && spots.Count < 60; t++)
            {
                double x = (R() - 0.5) * 2600, z = (R() - 0.5) * 2600;
                double h = GroundRaw(x, z); if (h < 5 || h > 160) continue;
                if (z > CoastZ(x) - 40 || LochD(x, z) < 1.2) continue;
                var qq = RoadAt(x, z, 30); if (qq.road != null && qq.d < 22) continue;
                if (NearClear(x, z)) continue;
                spots.Add((x, z, x > 300));
            }
            foreach (var (x0, z0, coo) in spots)
            {
                int n = coo ? 3 + (int)Math.Floor(R() * 3) : 4 + (int)Math.Floor(R() * 6);
                for (int k = 0; k < n; k++)
                {
                    double x = x0 + (R() - 0.5) * 24, z = z0 + (R() - 0.5) * 24;
                    var qq = RoadAt(x, z, 14); if (qq.road != null && qq.d < 10) continue;
                    var p = new Placed { x = (float)x, y = (float)GroundRaw(x, z), z = (float)z, yaw = (float)(R() * 6.28), s = (float)(0.85 + R() * 0.3) };
                    (coo ? Coos : Sheep).Add(p);
                    AddCollider(x, z, coo ? 1.1 : 0.6, "animal");
                }
            }
        }

        // ---- Seasons ---------------------------------------------------------------------------------
        /// <summary>Hold each season, then turn: A is this season, B the next, f how far through the turn.</summary>
        public static (int a, int b, float f, int index) SeasonBlend(double T)
        {
            int i = ((int)Math.Floor(T) % 4 + 4) % 4, j = (i + 1) % 4;
            float f = (float)Smooth(0.7, 1.0, T - Math.Floor(T));
            return (i, j, f, f < 0.5f ? i : j);
        }

        // ---- Build -----------------------------------------------------------------------------------
        public static CarWorld Build()
        {
            var w = new CarWorld();
            var R = CarRng.Make(2026);
            w.BuildRoads();
            w.PlaceActivities();
            w.PlacesClear.Add(new[] { w.PortalX, w.PortalZ, 26.0 });
            foreach (var b in Buildings) w.PlacesClear.Add(new[] { (double)b.x, b.z, b.r + 8.0 });
            foreach (var a in w.Activities) w.PlacesClear.Add(new[] { (double)a.x, a.z, 14.0 });
            w.BuildGrid();
            w.PlaceRoadside(R);
            w.PlaceLandmarks(R);
            w.PlaceScenery(R);
            Current = w;
            return w;
        }
    }
}
