using System;
using System.Collections.Generic;
using static Elsewhere.Fray.FrayRng;

namespace Elsewhere.Fray
{
    /// <summary>What the ground is like at a point, for colour and footing (fields.js ground()).</summary>
    public struct GroundInfo { public float accent, sand, mud; }

    /// <summary>One regiment in an order of battle. Role: foot, archer, pike, rider, horsebow. Face is a
    /// yaw (0 = looking along +Z). Cols = soldiers per rank.</summary>
    public class RegSpec
    {
        public string role; public int n; public float x, z, face; public int cols;
        public bool hold, heavy, onWall, inner, fire;
        public float torches, circle; public int dir = 1;
        public RegSpec Clone() => (RegSpec)MemberwiseClone();
    }

    public class HostSpec
    {
        public float face, rearX, rearZ;
        public bool wall, siege;
        public List<RegSpec> regiments = new List<RegSpec>(), reserves = new List<RegSpec>();
    }

    public class WallSpec { public float z, x0, x1, baseY, height, thick, top, gateX; public float[] towers, ladders; }

    /// <summary>
    /// A battlefield (preview/fray-ride/fields.js): its terrain, water, wall, stakes and wagons, and its
    /// order of battle. The four fields are all original: no real or borrowed places, hosts or people.
    /// Mechanics only; the look is in FrayArt, the words in FrayWords.
    /// </summary>
    public class FrayField
    {
        public string id;
        public float size = 1600; public int res = 256;
        public bool hasWater; public float water;
        public Func<float, float, float> height;
        public Func<float, float, float, float, GroundInfo> ground = (x, z, h, s) => default;
        public Func<float, float, float, float, float> trees = (x, z, h, s) => 0, rocks = (x, z, h, s) => 0, bushes;
        public Func<float, float, float, float> grass = (x, z, h) => 1;
        public float spawnX, spawnZ, spawnYaw;
        public HostSpec[] hosts;
        public float warmup = 15;
        public WallSpec wall;
        public bool hasStakes; public float stakesZ, stakesX0, stakesX1;
        public bool hasWagons; public float wagonsR; public int wagonsN;
        public bool hasYurts; public float yurtsX, yurtsZ; public int yurtsN;

        public static readonly string[] Order = { "ford", "longbow", "steppe", "pass" };
        const float TAU = MathF.PI * 2;
        static float YawTo(float x, float z, float tx, float tz) => MathF.Atan2(tx - x, tz - z);
        static float Hypot(float a, float b) => MathF.Sqrt(a * a + b * b);

        static RegSpec R(string role, int n, float x, float z, float face, int cols) => new RegSpec { role = role, n = n, x = x, z = z, face = face, cols = cols };
        static List<RegSpec> Line(string role, int count, int n, float x0, float x1, float z, float face, int cols, Action<RegSpec> extra = null)
        {
            var o = new List<RegSpec>();
            for (int i = 0; i < count; i++)
            {
                var r = R(role, n, count == 1 ? (x0 + x1) / 2 : x0 + (x1 - x0) * i / (count - 1), z, face, cols);
                extra?.Invoke(r); o.Add(r);
            }
            return o;
        }
        static List<RegSpec> L(params object[] parts)
        {
            var o = new List<RegSpec>();
            foreach (var p in parts) { if (p is RegSpec r) o.Add(r); else if (p is IEnumerable<RegSpec> e) o.AddRange(e); }
            return o;
        }
        static RegSpec With(RegSpec r, Action<RegSpec> f) { f(r); return r; }

        public static FrayField Make(string id, float quality = 1)
        {
            float q = quality;
            int N(float n) => Math.Max(12, (int)Math.Round(n * q, MidpointRounding.AwayFromZero));
            var f = new FrayField { id = id };

            if (id == "ford")
            {
                var nz = new FrayNoise(21);
                f.size = 1700; f.hasWater = true; f.water = -0.4f;
                float RiverZ(float x) => 14 * MathF.Sin(x / 110) + 6 * MathF.Sin(x / 37);
                f.height = (x, z) =>
                {
                    float r = Hypot(x * 0.8f, z);
                    float h = 0.00012f * r * r;
                    h += nz.Fbm(x / 260.0, z / 260.0, 4) * 22 * Smooth(150, 420, r);
                    h += MathF.Pow(nz.Ridge(x / 420.0, z / 420.0, 6), 1.5f) * 300 * Smooth(430, 800, r);
                    h += nz.Fbm(x / 45.0, z / 45.0, 3) * 1.4f;
                    float w = 1 - Smooth(200, 330, MathF.Max(MathF.Abs(x) * 0.75f, MathF.Abs(z)));
                    h = h * (1 - w) + (0.8f + nz.Fbm(x / 70.0, z / 70.0, 3) * 0.9f) * w;
                    float d = MathF.Abs(z - RiverZ(x));
                    float bed = MathF.Abs(x) < 230 ? -0.95f : -2.2f;
                    h = h + (bed - h) * Smooth(11, 4, d) * (h > bed ? 1 : 0);
                    float dl = Hypot(x - 560, z + 160);
                    h -= 16 * Smooth(170, 60, dl);
                    return h;
                };
                f.ground = (x, z, h, s) => new GroundInfo
                {
                    accent = Smooth(0.15f, 0.45f, nz.Fbm(x / 70.0 + 9, z / 70.0)) * Smooth(2, 10, h) * (1 - Smooth(0.45f, 0.7f, s)),
                    sand = Smooth(0.4f, -0.6f, h) * 0.8f,
                    mud = Smooth(220, 120, MathF.Abs(z - RiverZ(x)) * 6 + MathF.Abs(x) * 0.25f) * 0.5f,
                };
                f.trees = (x, z, h, s) => h > 18 && h < 150 && s < 0.7f ? Smooth(0.05f, 0.35f, nz.Fbm(x / 140.0, z / 140.0)) * 0.6f : 0;
                f.rocks = (x, z, h, s) => s > 0.55f ? 0.6f : h > 8 ? 0.04f : 0;
                f.bushes = (x, z, h, s) => h > 3 && h < 80 && s < 0.5f ? Smooth(0.2f, 0.5f, nz.Fbm(x / 70.0 + 9, z / 70.0)) : 0;
                f.spawnX = -250; f.spawnZ = -190; f.spawnYaw = YawTo(f.spawnX, f.spawnZ, 0, 0);
                // 0 = the Thistle Host (south, facing north), 1 = the Ironwold Legion (north, facing south)
                f.hosts = new[]
                {
                    new HostSpec { face = 0, rearX = 0, rearZ = -380,
                        regiments = L(Line("foot", 6, N(150), -250, 250, -55, 0, 25), Line("archer", 2, N(90), -150, 150, -110, 0, 30),
                            R("rider", N(50), -330, -70, 0.3f, 10), R("rider", N(50), 330, -70, -0.3f, 10)),
                        reserves = L(Line("foot", 4, N(150), -200, 200, -360, 0, 25), R("rider", N(60), 0, -380, 0, 12), Line("foot", 3, N(140), -150, 150, -380, 0, 25)) },
                    new HostSpec { face = MathF.PI, rearX = 0, rearZ = 380,
                        regiments = L(Line("foot", 6, N(160), -260, 260, 60, MathF.PI, 26), Line("archer", 2, N(90), -160, 160, 115, MathF.PI, 30),
                            R("rider", N(55), -340, 80, MathF.PI - 0.3f, 11), R("rider", N(55), 340, 80, MathF.PI + 0.3f, 11)),
                        reserves = L(Line("pike", 3, N(150), -180, 180, 360, MathF.PI, 20), Line("foot", 4, N(150), -200, 200, 380, MathF.PI, 25), R("rider", N(60), 0, 390, MathF.PI, 12)) },
                };
                f.warmup = 26;
                return f;
            }

            if (id == "longbow")
            {
                var nz = new FrayNoise(33);
                f.size = 1500;
                bool InField(float x, float z) => MathF.Abs(x) < 125 + nz.Fbm(z / 80.0, 1) * 15 && z > -190 && z < 330;
                f.height = (x, z) =>
                {
                    float r = Hypot(x, z);
                    float h = nz.Fbm(x / 300.0, z / 300.0, 4) * 12 * Smooth(110, 280, MathF.Abs(x)) + 0.00005f * r * r;
                    h += MathF.Pow(nz.Ridge(x / 380.0, z / 380.0, 5), 1.6f) * 160 * Smooth(500, 720, r);
                    h += 3.5f * MathF.Exp(-((z + 165) * (z + 165)) / 1800) * (1 - Smooth(120, 200, MathF.Abs(x)));   // the bowmen's low rise
                    h += nz.Fbm(x / 30.0, z / 30.0, 2) * 0.5f;
                    return h;
                };
                f.ground = (x, z, h, s) => new GroundInfo
                {
                    mud = InField(x, z) ? 0.35f + 0.65f * Smooth(-0.2f, 0.4f, nz.Fbm(x / 25.0, z / 25.0, 3)) * Smooth(-140, 40, z) : 0,
                    accent = InField(x, z) ? 0 : 0.35f,
                };
                f.trees = (x, z, h, s) =>
                {
                    float ax = MathF.Abs(x);
                    if (ax > 140 && ax < 520 && z > -420 && z < 420) return 0.95f;
                    return (ax > 140 || z < -230 || z > 360) && s < 0.7f ? 0.18f : 0;
                };
                f.rocks = (x, z, h, s) => s > 0.6f ? 0.4f : 0.003f;
                f.grass = (x, z, h) => InField(x, z) ? 0.25f : 1;
                f.spawnX = 0; f.spawnZ = -330; f.spawnYaw = YawTo(f.spawnX, f.spawnZ, 0, 40);
                f.hasStakes = true; f.stakesZ = -140; f.stakesX0 = -115; f.stakesX1 = 115;
                Action<RegSpec> hold = r => r.hold = true, heavy = r => r.heavy = true;
                f.hosts = new[]
                {
                    new HostSpec { face = 0, rearX = 0, rearZ = -340,
                        regiments = L(With(R("archer", N(130), -95, -152, 0, 44), hold), With(R("archer", N(130), 95, -152, 0, 44), hold),
                            With(R("archer", N(110), -30, -158, 0, 36), hold), With(R("archer", N(110), 30, -158, 0, 36), hold), With(R("foot", N(110), 0, -172, 0, 22), hold)),
                        reserves = L(R("foot", N(120), 0, -320, 0, 24), R("archer", N(120), -60, -330, 0, 40), R("archer", N(120), 60, -330, 0, 40), R("foot", N(120), 0, -340, 0, 24)) },
                    new HostSpec { face = MathF.PI, rearX = 0, rearZ = 420,
                        regiments = L(Line("foot", 4, N(150), -90, 90, 120, MathF.PI, 20, heavy), R("rider", N(60), -85, 210, MathF.PI, 12), R("rider", N(60), 85, 210, MathF.PI, 12),
                            Line("foot", 3, N(150), -70, 70, 240, MathF.PI, 22, heavy)),
                        reserves = L(Line("foot", 4, N(150), -80, 80, 400, MathF.PI, 20, heavy), R("rider", N(70), 0, 420, MathF.PI, 14), Line("foot", 3, N(150), -60, 60, 430, MathF.PI, 20, heavy)) },
                };
                f.warmup = 14;
                return f;
            }

            if (id == "steppe")
            {
                var nz = new FrayNoise(47);
                f.size = 2800; f.res = 256;
                f.height = (x, z) =>
                {
                    float r = Hypot(x, z);
                    float h = nz.Fbm(x / 520.0, z / 520.0, 4) * 9 + nz.Fbm(x / 130.0, z / 130.0, 2) * 1.4f;
                    h += 10 * MathF.Exp(-((x + 330) * (x + 330) + (z + 220) * (z + 220)) / (150 * 150));
                    h += MathF.Pow(nz.Ridge(x / 520.0, z / 520.0, 6), 1.4f) * 520 * Smooth(950, 1350, r);
                    return h;
                };
                f.ground = (x, z, h, s) => new GroundInfo { accent = Smooth(0.1f, 0.5f, nz.Fbm(x / 200.0, z / 200.0)) * 0.6f, mud = Smooth(60, 30, Hypot(x, z)) * 0.5f };
                f.rocks = (x, z, h, s) => s > 0.5f ? 0.5f : 0.002f;
                f.spawnX = -330; f.spawnZ = -220; f.spawnYaw = YawTo(f.spawnX, f.spawnZ, 0, 0);
                f.hasWagons = true; f.wagonsR = 52; f.wagonsN = 30;
                f.hasYurts = true; f.yurtsX = 380; f.yurtsZ = 260; f.yurtsN = 14;
                var ring = new List<RegSpec>();
                for (int i = 0; i < 4; i++) { float a = i * TAU / 4 + 0.4f; ring.Add(With(R("pike", N(110), MathF.Sin(a) * 30, MathF.Cos(a) * 30, a, 11), r => r.hold = true)); }
                var bows = new List<RegSpec>();
                for (int i = 0; i < 8; i++) { float a = i * TAU / 8; int ii = i; bows.Add(With(R("horsebow", N(60), MathF.Sin(a) * 140, MathF.Cos(a) * 140, a + MathF.PI / 2, 10), r => { r.circle = 105 + (ii % 3) * 18; r.dir = ii % 2 == 1 ? 1 : -1; })); }
                var rbows = new List<RegSpec>();
                for (int i = 0; i < 6; i++) { int ii = i; rbows.Add(With(R("horsebow", N(60), 520 + i * 10, 380, -2.2f, 10), r => { r.circle = 110 + (ii % 3) * 18; r.dir = ii % 2 == 1 ? 1 : -1; })); }
                f.hosts = new[]
                {
                    new HostSpec { face = 0, rearX = 520, rearZ = 380,
                        regiments = L(bows, R("rider", N(70), 250, 200, -2.3f, 14), R("rider", N(70), -250, 220, 2.3f, 14)),
                        reserves = L(rbows, R("rider", N(80), 520, 400, -2.2f, 14), R("rider", N(80), 540, 360, -2.2f, 14)) },
                    new HostSpec { face = 0, rearX = 0, rearZ = 0,
                        regiments = L(ring, With(R("archer", N(90), 0, 8, 0, 15), r => r.hold = true), With(R("archer", N(90), 0, -8, MathF.PI, 15), r => r.hold = true), With(R("foot", N(80), 12, 0, MathF.PI / 2, 10), r => r.hold = true)),
                        reserves = L(R("pike", N(110), -620, -560, 0.8f, 11), R("foot", N(110), -640, -540, 0.8f, 12), R("pike", N(110), -600, -580, 0.8f, 11)) },
                };
                f.warmup = 18;
                return f;
            }

            if (id == "pass")
            {
                var nz = new FrayNoise(59);
                f.size = 1700;
                float Meander(float z) => 40 * MathF.Sin(z / 260) * Smooth(60, 250, MathF.Abs(z));
                float Floor(float z) => z < 0 ? -z * 0.05f : 0.00008f * z * z + 0.02f * z;
                f.height = (x, z) =>
                {
                    float dx = MathF.Abs(x - Meander(z));
                    float h = Floor(z) + nz.Fbm(x / 60.0, z / 60.0, 3) * 1.6f;
                    h += 170 * Smooth(75, 180, dx) * (0.7f + 0.3f * nz.Ridge(x / 90.0, z / 90.0, 4));
                    h += MathF.Pow(nz.Ridge(x / 300.0, z / 300.0, 6), 1.4f) * 320 * Smooth(160, 520, dx);
                    return h;
                };
                float baseY = f.height(0, 0) - 1;
                f.wall = new WallSpec { z = 0, x0 = -105, x1 = 105, baseY = baseY, height = 14, thick = 8, towers = new float[] { -62, 62 }, gateX = 0, ladders = new float[] { -88, -75, -48, -32, 26, 42, 76, 90 } };
                f.wall.top = baseY + f.wall.height;
                f.ground = (x, z, h, s) => new GroundInfo { accent = Smooth(0.4f, 0.8f, s) * 0.5f, mud = MathF.Abs(x) < 90 && z > 0 && z < 320 ? 0.5f : 0 };
                f.trees = (x, z, h, s) => s < 0.55f && h > 30 && h < 170 ? 0.22f : 0;
                f.rocks = (x, z, h, s) => s > 0.45f ? 0.7f : 0.02f;
                f.grass = (x, z, h) => 0;
                f.spawnX = 25; f.spawnZ = 300; f.spawnYaw = YawTo(f.spawnX, f.spawnZ, 0, 0);
                var W = f.wall;
                Action<RegSpec> onWall = r => r.onWall = true;
                var reserves = new List<RegSpec>();
                for (int i = 0; i < 12; i++) reserves.Add(With(R("foot", N(170), -60 + (i % 5) * 30, 470 + (i % 3) * 20, MathF.PI, 26), r => r.torches = 0.25f));
                f.hosts = new[]
                {
                    new HostSpec { face = 0, wall = true, rearX = 0, rearZ = -200,
                        regiments = L(Line("foot", 4, N(70), -80, 80, W.z, 0, 35, onWall), Line("archer", 2, N(60), -50, 50, W.z - 1.5f, 0, 30, onWall),
                            Line("foot", 2, N(120), -40, 40, -60, 0, 24, r => { r.hold = true; r.inner = true; })),
                        reserves = L(Line("foot", 3, N(70), -70, 70, W.z, 0, 35, onWall), Line("archer", 2, N(60), -50, 50, W.z - 1.5f, 0, 30, onWall), Line("foot", 2, N(70), -60, 60, W.z, 0, 35, onWall)) },
                    new HostSpec { face = MathF.PI, siege = true, rearX = 0, rearZ = 520,
                        regiments = L(Line("foot", 6, N(170), -70, 70, 60, MathF.PI, 26, r => r.torches = 0.18f), Line("foot", 5, N(170), -60, 60, 150, MathF.PI, 26, r => r.torches = 0.2f),
                            Line("archer", 3, N(110), -60, 60, 95, MathF.PI, 36, r => r.fire = true)),
                        reserves = reserves },
                };
                f.warmup = 42;
                return f;
            }
            throw new ArgumentException("unknown field " + id);
        }
    }
}
