using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Car;

namespace Elsewhere.Fray
{
    /// <summary>
    /// ART: how the Fray looks (preview/fray-ride/art.js). Palettes and skies per battlefield, the host
    /// liveries, and builders for the soldiers, the warlock's horse, banners, trees, rocks, stakes, wagons,
    /// yurts, the Hoofstone and the siege wall. Mechanics only ask for things by name, so an art pass
    /// (ChatGPT's direction, Meshy CC0 models later) can replace this file without touching gameplay.
    /// Solid things use the Braes' lit shader (CarLit: vertex colour, sun with shadows, a sky hemisphere,
    /// fog); FrayGame sets its sky and hemisphere from the Look.
    /// </summary>
    public static class FrayArt
    {
        public class Look
        {
            public string zenith, horizon, sun; public Vector3 sunDir; public float sunGlow;
            public string fog; public float fogDensity;
            public string lightSun, lightSky, lightGround; public float sunI, hemiI;
            public string grass, dry, rock, snow, sand, mud, accent;
            public string water, waterDeep;
            public string grassBase, grassTip;
            public string trees; public float mist; public string weather;
            public float exposure = 1;
        }

        public static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            { "ford", new Look { zenith = "#4a6a8e", horizon = "#dccfb4", sun = "#ffe3b0", sunDir = new Vector3(-0.55f, 0.32f, -0.5f), sunGlow = 0.8f,
                fog = "#a9b4b8", fogDensity = 0.0016f, lightSun = "#ffe2bc", sunI = 2.2f, lightSky = "#a9bed2", lightGround = "#4b4a36", hemiI = 1.0f,
                grass = "#5d7739", dry = "#857a45", rock = "#6f6b68", snow = "#eef0f3", sand = "#9b8f6c", mud = "#5b4a36", accent = "#5e4458",   // accent = heather
                water = "#3b5562", waterDeep = "#1b2a33", grassBase = "#3c5426", grassTip = "#7f8a46", trees = "pine", mist = 0.7f, weather = "drizzle" } },
            { "longbow", new Look { zenith = "#6f7f91", horizon = "#dcc69c", sun = "#ffd9a0", sunDir = new Vector3(0.6f, 0.28f, 0.4f), sunGlow = 0.5f,
                fog = "#b8ab95", fogDensity = 0.0021f, lightSun = "#ffd8a8", sunI = 1.9f, lightSky = "#b0b6bb", lightGround = "#4f4030", hemiI = 1.1f,
                grass = "#66733b", dry = "#8b7a42", rock = "#77706a", snow = "#eeeeee", sand = "#8e7a58", mud = "#4e3b2a", accent = "#8e5a2a",
                water = "#4a5550", waterDeep = "#222a26", grassBase = "#4d5a2a", grassTip = "#a8954f", trees = "autumn", mist = 0.4f, weather = "rain" } },
            { "steppe", new Look { zenith = "#3569a6", horizon = "#f3c98a", sun = "#ffcf7a", sunDir = new Vector3(-0.75f, 0.14f, 0.3f), sunGlow = 1.2f,
                fog = "#e2bf90", fogDensity = 0.0009f, lightSun = "#ffc985", sunI = 2.6f, lightSky = "#9fb8d6", lightGround = "#7a6440", hemiI = 0.9f,
                grass = "#a39a4e", dry = "#c9b064", rock = "#8a7d6c", snow = "#f4f1ec", sand = "#c4ab78", mud = "#7c6648", accent = "#8f9a52",
                water = "#4f7f99", waterDeep = "#26465a", grassBase = "#6d6a30", grassTip = "#b9a65a", trees = "none", mist = 0, weather = "dust" } },
            { "pass", new Look { zenith = "#151b36", horizon = "#b85a36", sun = "#ff8a4a", sunDir = new Vector3(0.2f, 0.06f, -0.98f), sunGlow = 1.4f,
                fog = "#2d3046", fogDensity = 0.0024f, lightSun = "#ff9a62", sunI = 1.8f, lightSky = "#6a78a8", lightGround = "#4a3a40", hemiI = 1.9f,
                grass = "#5e6456", dry = "#6e6a5c", rock = "#5c5a66", snow = "#c6cfdf", sand = "#6a645c", mud = "#5a4a40", accent = "#6a7080",
                water = "#2a3445", waterDeep = "#101520", grassBase = "#2c302c", grassTip = "#4f5248", trees = "pine", mist = 0.5f, weather = "snow", exposure = 1.25f } },
        };

        /// <summary>Host liveries: [cloth, trim, metal]. Order matches FrayWords hosts.</summary>
        public static readonly Dictionary<string, string[][]> Liveries = new Dictionary<string, string[][]>
        {
            { "ford", new[] { new[] { "#2c4d8c", "#d9a42b", "#9aa0a6" }, new[] { "#8a2626", "#c9c9c9", "#8d969e" } } },
            { "longbow", new[] { new[] { "#3c6a36", "#c7b48a", "#8c8f8a" }, new[] { "#e6dcc4", "#c99c2e", "#d8d2c0" } } },
            { "steppe", new[] { new[] { "#a63a26", "#e0c48a", "#9a7a52" }, new[] { "#2a5b5b", "#c28b2c", "#b08a44" } } },
            { "pass", new[] { new[] { "#3a5a8c", "#c9cfda", "#c4c9d2" }, new[] { "#3a2626", "#d4561f", "#4a4446" } } },
        };

        public const string Fire = "#ff8a2a", FireCore = "#fff0b0", Smoke = "#8f877f", Thunder = "#cfe4ff", GaleCol = "#d8f0ff",
            HeartenCol = "#ffd76a", PortalCol = "#9fe8ff", AimCol = "#ffe6a0", Torch = "#ff9a3a", Dust = "#b8a888", SpellHand = "#9fe0ff";

        public static Color Hex(string h) => CarTheme.Hex(h);
        static Material Lit(string hex, float smooth = 0.1f, float metal = 0, Color? glow = null, bool twoSided = false) => CarArt.Lit(Hex(hex), smooth, metal, 0, glow, twoSided);
        static Matrix4x4 TRS(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = 1, float sz = 1)
            => Matrix4x4.TRS(new Vector3(x, y, z), CarMesh.Rxyz(rx, ry, rz), new Vector3(sx, sy, sz));

        // ---------------------------------------------------------------- soldiers
        // Parts carry vertex colours plus two flags the crowd shader reads (uv2.x part, uv2.y tint):
        // part 0 still, 1 left leg (front-left / back-right on a horse), 2 right leg, 3 weapon arm, 4 shield arm;
        // tint 1 = take the host's cloth colour.
        class Kit
        {
            public readonly CarMesh m = new CarMesh();
            public Kit Part(string hex, int part = 0, int tint = 0, Matrix4x4? at = null)
            {
                m.col = tint == 1 ? Color.white : Hex(hex);
                m.extra = new Vector4(part, tint, 0, 0);
                m.M = at ?? Matrix4x4.identity;
                return this;
            }
        }

        /// <summary>A soldier of the given kind ('foot', 'archer', 'pike', 'rider', 'horsebow'). +Z forward, feet at y 0.</summary>
        public static Mesh Soldier(string kind)
        {
            var k = new Kit(); var m = k.m;
            string skin = "#c9a184", dark = "#3a3330", leather = "#5b4330", wood = "#6b4f33", steel = "#b9bec4";
            const float PI = Mathf.PI;
            if (kind == "rider" || kind == "horsebow")
            {
                string coat = kind == "horsebow" ? "#7a5a3c" : "#4a3a30";
                k.Part(coat, 0, 0, TRS(0, 1.3f, 0, PI / 2)); m.Cylinder(0.38f, 0.42f, 1.5f, 7);
                k.Part("#ffffff", 0, 1, TRS(0, 1.25f, -0.1f, PI / 2)); m.Cylinder(0.44f, 0.46f, 1.1f, 7);
                k.Part(coat, 0, 0, TRS(0, 1.75f, 0.82f, -0.7f)); m.Cylinder(0.16f, 0.24f, 0.8f, 6);
                k.Part(coat, 0, 0, TRS(0, 2.0f, 1.12f, 0.5f)); m.Box(0.2f, 0.22f, 0.55f);
                k.Part(dark, 0, 0, TRS(0, 1.65f, -0.85f, 0.5f)); m.Box(0.06f, 0.5f, 0.08f);
                foreach (var (x, z, p) in new[] { (-0.22f, 0.55f, 1), (0.22f, 0.55f, 2), (-0.22f, -0.55f, 2), (0.22f, -0.55f, 1) })
                { k.Part(coat, p, 0, TRS(x, 0.55f, z)); m.Cylinder(0.07f, 0.06f, 1.05f, 5); }
                k.Part("#ffffff", 0, 1, TRS(0, 2.1f, -0.05f)); m.Cylinder(0.2f, 0.24f, 0.7f, 6);
                k.Part(skin, 0, 0, TRS(0, 2.6f, -0.05f)); m.Sphere(0.14f, 6, 4, Vector3.one);
                k.Part(steel, 0, 0, TRS(0, 2.78f, -0.05f)); m.Cone(0.17f, 0.3f, 6);
                if (kind == "rider") { k.Part(wood, 3, 0, TRS(0.3f, 2.3f, 0.6f, 1.25f)); m.Cylinder(0.03f, 0.03f, 3.0f, 4); }
                else { k.Part(wood, 4, 0, TRS(-0.3f, 2.25f, 0.2f, 0, PI / 2, PI / 2)); m.Torus(0.42f, 0.025f, 3, 8, PI); }
                return m.ToMesh("Fray " + kind, true);
            }
            k.Part(dark, 1, 0, TRS(-0.12f, 0.45f, 0)); m.Cylinder(0.085f, 0.07f, 0.9f, 5);
            k.Part(dark, 2, 0, TRS(0.12f, 0.45f, 0)); m.Cylinder(0.085f, 0.07f, 0.9f, 5);
            k.Part("#ffffff", 0, 1, TRS(0, 1.15f, 0)); m.Cylinder(0.2f, 0.27f, 0.62f, 7);         // tunic
            k.Part("#ffffff", 0, 1, TRS(0, 0.85f, 0)); m.Cylinder(0.29f, 0.31f, 0.22f, 7);        // skirt / kilt
            k.Part(skin, 0, 0, TRS(0, 1.6f, 0)); m.Sphere(0.14f, 7, 5, Vector3.one);
            if (kind == "archer")
            {
                k.Part(leather, 0, 0, TRS(0, 1.66f, 0)); m.Sphere(0.16f, 7, 4, new Vector3(1, 0.7f, 1));
                k.Part(wood, 4, 0, TRS(-0.28f, 1.3f, 0.2f, 0, PI / 2, PI / 2)); m.Torus(0.55f, 0.02f, 3, 10, PI);
                k.Part(leather, 0, 0, TRS(0.1f, 1.3f, -0.22f, 0.3f)); m.Cylinder(0.07f, 0.07f, 0.55f, 5);
            }
            else
            {
                k.Part(steel, 0, 0, TRS(0, 1.79f, 0)); m.Cone(0.17f, 0.26f, 7);
                if (kind == "pike") { k.Part(wood, 3, 0, TRS(0.25f, 1.6f, 0.9f, 1.15f)); m.Cylinder(0.025f, 0.025f, 4.2f, 4); }
                else
                {
                    k.Part(wood, 3, 0, TRS(0.28f, 1.45f, 0.25f, 0.25f)); m.Cylinder(0.025f, 0.025f, 2.2f, 4);
                    k.Part(steel, 3, 0, TRS(0.28f, 2.54f, 0.52f, 0.25f)); m.Cone(0.05f, 0.22f, 4);
                    k.Part("#ffffff", 4, 1, TRS(-0.3f, 1.2f, 0.12f, 0, 0, PI / 2)); m.Cylinder(0.34f, 0.34f, 0.06f, 8);
                }
            }
            return m.ToMesh("Fray " + kind, true);
        }

        // ---------------------------------------------------------------- the warlock's horse
        public class Leg { public Transform hip, knee; public bool front; }
        public class Horse { public Transform root, body, neckPivot, head, tail, seat; public List<Leg> legs = new List<Leg>(); }

        static void CapsuleY(CarMesh m, Matrix4x4 at, float r, float len, int seg)
        {
            m.M = at; m.Cylinder(r, r, len, seg, false, 1, false);
            m.M = at * Matrix4x4.Translate(new Vector3(0, len / 2, 0)); m.Sphere(r, seg, 6, Vector3.one);
            m.M = at * Matrix4x4.Translate(new Vector3(0, -len / 2, 0)); m.Sphere(r, seg, 6, Vector3.one);
        }

        static Transform Node(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        /// <summary>Brannoch: a proper rig with leg pivots the ride code animates.</summary>
        public static Horse BuildHorse(Transform parent)
        {
            var coat = Lit("#6a4128", 0.3f); var mane = Lit("#0e0b0a", 0.05f); var tack = Lit("#4a2f22", 0.2f);
            var cloth = Lit("#3b2650", 0.1f, 0, null, true);
            var glow = CarArt.Lit(Hex("#9fe0ff"), 0.4f, 0, 0, Hex("#4fb6ff") * 1.6f);
            var h = new Horse();
            h.root = new GameObject("Brannoch").transform; h.root.SetParent(parent, false);
            h.body = Node(h.root, "Body", new Vector3(0, 1.45f, 0));
            var b = new CarMesh();
            CapsuleY(b, TRS(0, 0, 0, Mathf.PI / 2, 0, 0, 1, 1, 1.08f), 0.42f, 1.25f, 12);
            b.M = TRS(0, 0.05f, -0.62f, 0, 0, 0, 0.82f, 0.95f, 1.05f); b.Sphere(0.47f, 14, 10, Vector3.one);
            b.M = TRS(0, 0.02f, 0.6f); b.Sphere(0.45f, 14, 10, Vector3.one);
            b.Make(h.body, "Torso", coat);
            var sd = new CarMesh(); sd.M = TRS(0, 0.08f, -0.05f, 0, Mathf.PI / 2, Mathf.PI / 2); sd.Cylinder(0.46f, 0.46f, 0.5f, 12, false, 1, false, -1.2f, 2.4f);
            sd.Make(h.body, "Saddle cloth", cloth);
            h.neckPivot = Node(h.body, "Neck", new Vector3(0, 0.25f, 0.75f));
            var nk = new CarMesh(); CapsuleY(nk, TRS(0, 0.42f, 0.22f, 0.62f), 0.2f, 0.75f, 10); nk.Make(h.neckPivot, "Neck", coat);
            var mn = new CarMesh(); mn.M = TRS(0, 0.5f, 0.06f, 0.62f); mn.Box(0.07f, 0.95f, 0.22f); mn.Make(h.neckPivot, "Mane", mane);
            h.head = Node(h.neckPivot, "Head", new Vector3(0, 0.86f, 0.5f));
            var hd = new CarMesh(); CapsuleY(hd, TRS(0, -0.05f, 0.16f, 1.9f), 0.15f, 0.42f, 10);
            foreach (var s in new[] { -1f, 1f }) { hd.M = TRS(0.08f * s, 0.17f, -0.02f); hd.Cone(0.05f, 0.16f, 5); }
            hd.Make(h.head, "Skull", coat);
            var ey = new CarMesh(); foreach (var s in new[] { -1f, 1f }) { ey.M = TRS(0.13f * s, 0.03f, 0.12f); ey.Sphere(0.03f, 6, 4, Vector3.one); }
            ey.Make(h.head, "Eyes", glow, false);
            var br = new CarMesh(); br.M = TRS(0, -0.08f, 0.26f, 0.3f); br.Torus(0.15f, 0.015f, 4, 12); br.Make(h.head, "Bridle", tack);
            h.tail = Node(h.body, "Tail", new Vector3(0, 0.25f, -1.02f));
            var tl = new CarMesh(); tl.M = TRS(0, -0.42f, -0.1f, Mathf.PI + 0.3f); tl.Cone(0.12f, 0.95f, 6); tl.Make(h.tail, "Tail", mane);
            foreach (var (x, z, front) in new[] { (-0.24f, 0.6f, true), (0.24f, 0.6f, true), (-0.24f, -0.62f, false), (0.24f, -0.62f, false) })
            {
                var hip = Node(h.body, "Hip", new Vector3(x, -0.15f, z));
                var up = new CarMesh(); CapsuleY(up, TRS(0, -0.32f, 0), 0.1f, 0.5f, 8); up.Make(hip, "Upper leg", coat);
                var knee = Node(hip, "Knee", new Vector3(0, -0.65f, 0));
                var lo = new CarMesh(); CapsuleY(lo, TRS(0, -0.3f, 0), 0.06f, 0.5f, 8); lo.Make(knee, "Lower leg", coat);
                var hf = new CarMesh(); hf.M = TRS(0, -0.62f, 0); hf.Cylinder(0.08f, 0.1f, 0.1f, 8); hf.Make(knee, "Hoof", mane);
                h.legs.Add(new Leg { hip = hip, knee = knee, front = front });
            }
            h.seat = Node(h.body, "Seat", new Vector3(0, 0.42f, -0.05f));
            return h;
        }

        /// <summary>The rider: The Commuter in the stirrups (a hooded stand-in until his model loads), with a glowing casting hand.</summary>
        public static GltfWarlock BuildRider(Transform seat, out Transform armR, out Transform hand, out GameObject standIn)
        {
            var robe = Lit("#45335c", 0.15f); var skin = Lit("#b8957a", 0.2f);
            var glowM = CarArt.Lit(Hex("#bfefff"), 0.4f, 0, 0, Hex("#5fc8ff") * 2.2f);
            standIn = new GameObject("Stand-in rider"); standIn.transform.SetParent(seat, false);
            var s = new CarMesh();
            s.M = TRS(0, 0.38f, 0); s.Cylinder(0.2f, 0.3f, 0.75f, 10);
            s.M = TRS(0, 0.3f, -0.08f); s.Cone(0.42f, 1.0f, 10);
            s.M = TRS(0, 1.03f, 0); s.Cylinder(0.36f, 0.36f, 0.03f, 16);
            s.M = TRS(0, 1.32f, -0.06f, -0.35f); s.Cone(0.2f, 0.62f, 10);
            s.Make(standIn.transform, "Robe and hat", robe);
            var hs = new CarMesh(); hs.M = TRS(0, 0.92f, 0); hs.Sphere(0.15f, 10, 8, Vector3.one); hs.Make(standIn.transform, "Head", skin);
            armR = Node(seat, "Casting arm", new Vector3(0.26f, 0.68f, 0));
            var sl = new CarMesh(); sl.M = TRS(0, -0.26f, 0); sl.Cylinder(0.06f, 0.09f, 0.55f, 6);
            var sleeve = sl.Make(armR, "Sleeve", robe);
            hand = Node(armR, "Hand", new Vector3(0, -0.56f, 0));
            var hm = new CarMesh(); hm.Sphere(0.07f, 8, 6, Vector3.one); hm.Make(hand, "Glow", glowM, false);
            var c = GltfWarlock.Load(seat, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            if (c)
            {
                c.transform.localPosition = new Vector3(0, -0.3f, 0); c.transform.localScale = Vector3.one * 0.78f;   // 1.35 m in the stirrups, as the web
                standIn.SetActive(false); sleeve.SetActive(false);
                armR.localPosition = new Vector3(0.3f, 0.95f, 0.12f); hand.localPosition = new Vector3(0, -0.22f, 0); hand.localScale = Vector3.one * 0.7f;
            }
            return c;
        }

        // ---------------------------------------------------------------- banners
        public class Banner { public Transform root; public Mesh cloth; public Vector3[] basePos, work; }
        public static Banner BuildBanner(Transform parent, string cloth, string trim)
        {
            var b = new Banner { root = new GameObject("Banner").transform };
            b.root.SetParent(parent, false);
            var pole = new CarMesh(); pole.M = TRS(0, 2.6f, 0); pole.Cylinder(0.04f, 0.05f, 5.2f, 5);
            pole.M = TRS(0, 5.35f, 0); pole.Paint(Hex(trim)); pole.Cone(0.08f, 0.3f, 5);
            pole.Make(b.root, "Pole", CarArt.Lit(Hex("#4a3826"), 0.1f));
            // the cloth: 1.5 x 1.9, 8 x 4 segments, hanging off the pole; the game waves it
            var m = new Mesh { name = "Banner cloth" };
            int sx = 8, sy = 4; var v = new List<Vector3>(); var t = new List<int>(); var c = new List<Color>();
            for (int j = 0; j <= sy; j++)
                for (int i = 0; i <= sx; i++)
                {
                    float y = 1.9f / 2 - j * 1.9f / sy, x = i * 1.5f / sx;
                    v.Add(new Vector3(x, y, 0));
                    c.Add(y > 0.3f && y < 0.55f ? Hex(trim) : Hex(cloth));
                }
            for (int j = 0; j < sy; j++)
                for (int i = 0; i < sx; i++)
                {
                    int a = j * (sx + 1) + i, bb = a + 1, cc = a + sx + 1, d = cc + 1;
                    t.Add(a); t.Add(cc); t.Add(bb); t.Add(bb); t.Add(cc); t.Add(d);
                }
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.MarkDynamic();
            var go = new GameObject("Cloth"); go.transform.SetParent(b.root, false); go.transform.localPosition = new Vector3(0.05f, 4.2f, 0);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = CarArt.Lit(Color.white, 0.05f, 0, 0, null, true);
            b.cloth = m; b.basePos = v.ToArray(); b.work = v.ToArray();
            return b;
        }

        // ---------------------------------------------------------------- scenery
        public static Mesh Tree(string kind, int variant)
        {
            var m = new CarMesh();
            if (kind == "pine")
            {
                m.Paint(Hex("#4a3828")); m.M = TRS(0, 1.2f, 0); m.Cylinder(0.18f, 0.28f, 2.4f, 5);
                string[] greens = { "#2f4a33", "#34503a", "#2a4030" };
                for (int i = 0; i < 4; i++) { m.Paint(Hex(greens[(i + variant) % 3])); m.M = TRS(0, 2.6f + i * 1.55f, 0); m.Cone(2.1f - i * 0.42f, 2.6f, 7); }
            }
            else if (kind == "autumn")
            {
                m.Paint(Hex("#4b3a2c")); m.M = TRS(0, 1.6f, 0); m.Cylinder(0.22f, 0.34f, 3.2f, 6);
                var fol = new[] { new[] { "#b5642a", "#c98a35", "#8f3f1f" }, new[] { "#c9a03a", "#a87a2a", "#d0b050" }, new[] { "#7d5a2a", "#9a4a24", "#b87a3a" } }[variant % 3];
                m.Paint(Hex(fol[0])); m.M = TRS(0, 4.6f, 0); m.Ico(2.3f, 1, new Vector3(1, 0.85f, 1));
                m.Paint(Hex(fol[1])); m.M = TRS(1.2f, 4.0f, 0.4f); m.Ico(1.6f, 1, Vector3.one);
                m.Paint(Hex(fol[2])); m.M = TRS(-1.0f, 4.2f, -0.6f); m.Ico(1.5f, 1, Vector3.one);
            }
            else
            {
                m.Paint(Hex("#d8d2c4")); m.M = TRS(0, 2, 0); m.Cylinder(0.12f, 0.16f, 4, 5);
                m.Paint(Hex("#7c8a3a")); m.M = TRS(0, 4.4f, 0); m.Ico(1.4f, 1, new Vector3(0.8f, 1.3f, 0.8f));
            }
            return m.ToMesh("Fray tree " + kind);
        }

        public static Mesh Rock(int seed)
        {
            var m = new CarMesh(); m.Paint(Hex("#8a847a"));
            double s = seed * 77.7;
            // lumpy: an icosphere squashed and jittered per corner, like the web's (shared corners move together)
            m.Ico(1, 1, new Vector3(1.3f, 0.8f, 1), 0.4f, () => { s = (s * 16807) % 2147483647; return (s % 1000) / 1000; });
            return m.ToMesh("Fray rock");
        }

        public static Mesh Bush(string hex) { var m = new CarMesh(); m.Paint(Hex(hex)); m.M = TRS(0, 0.35f, 0); m.Ico(0.7f, 0, new Vector3(1.2f, 0.6f, 1.1f)); return m.ToMesh("Fray bush"); }

        public static Mesh Stake() { var m = new CarMesh(); m.Paint(Hex("#7a5a3a")); m.M = TRS(0, 0.6f, 0.35f, 0.75f); m.Cylinder(0.02f, 0.08f, 1.8f, 4); return m.ToMesh("Fray stake"); }

        public static Mesh Wagon()
        {
            var m = new CarMesh();
            m.Paint(Hex("#6b4a2c")); m.M = TRS(0, 1.1f, 0); m.Box(1.8f, 0.7f, 4.0f);
            m.Paint(Hex("#d8ccb0")); m.M = TRS(0, 1.45f, 0, Mathf.PI / 2, 0, 0, 0.95f, 1, 1); m.Cylinder(1.0f, 1.0f, 3.6f, 10, false, 1, false, 0, Mathf.PI);
            m.Paint(Hex("#3a2a1a"));
            foreach (var (x, z) in new[] { (-0.95f, 1.3f), (0.95f, 1.3f), (-0.95f, -1.3f), (0.95f, -1.3f) }) { m.M = TRS(x, 0.55f, z, 0, Mathf.PI / 2); m.Torus(0.55f, 0.06f, 4, 12); }
            return m.ToMesh("Fray wagon");
        }

        public static Mesh Yurt()
        {
            var m = new CarMesh();
            m.Paint(Hex("#e8dcc4")); m.M = TRS(0, 1.1f, 0); m.Cylinder(3.2f, 3.2f, 2.2f, 14);
            m.Paint(Hex("#d6c7a8")); m.M = TRS(0, 3.1f, 0); m.Cone(3.5f, 1.8f, 14);
            m.Paint(Hex("#a63a26")); m.M = TRS(0, 0.8f, 3.15f); m.Box(1.0f, 1.6f, 0.2f);
            return m.ToMesh("Fray yurt");
        }

        // ---------------------------------------------------------------- the Hoofstone
        /// <summary>Two standing stones and a lintel, with runes and a glowing veil between them.</summary>
        public static Transform BuildPortal(Transform parent, out Material veil)
        {
            var g = new GameObject("The Hoofstone").transform; g.SetParent(parent, false);
            var stone = new CarMesh();
            foreach (var s in new[] { -1f, 1f })
            {
                int start = stone.Count;
                stone.M = TRS(3.2f * s, 3.75f, 0, 0, 0, -0.04f * s);
                // taper toward the top (before the lean): x shrinks 3% per metre of height
                var box = new CarMesh(); box.Box(1.4f, 7.5f, 1.3f);
                for (int i = 0; i < box.v.Count; i++) { var p = box.v[i]; p.x *= 1 - (p.y + 3.75f) * 0.03f; box.v[i] = stone.M.MultiplyPoint3x4(p); box.n[i] = stone.M.MultiplyVector(box.n[i]); }
                stone.Append(box);
            }
            stone.M = TRS(0, 8.0f, 0); stone.Box(8.6f, 1.2f, 1.5f);
            stone.Make(g, "Stones", Lit("#6e6a66", 0.05f));
            var runes = new CarMesh();
            foreach (var s in new[] { -1f, 1f }) for (int r = 0; r < 3; r++) { runes.M = TRS(3.2f * s, 2 + r * 1.4f, 0.68f); runes.Box(0.12f, 0.5f, 0.05f); runes.M = TRS(3.2f * s, 2 + r * 1.4f, -0.68f); runes.Box(0.12f, 0.5f, 0.05f); }
            runes.Make(g, "Runes", CarArt.Lit(Hex("#9fe8ff"), 0.4f, 0, 0, Hex("#4fc8ff") * 1.8f), false);
            var vm = new CarMesh(); vm.M = TRS(0, 3.9f, 0); vm.Plane(5.4f, 7.2f);
            veil = FrayFxKit.Mat(FrayFxKit.Veil, Hex(PortalCol), true);
            vm.Make(g, "Veil", veil, false);
            return g;
        }

        // ---------------------------------------------------------------- the wall across the pass
        public static Transform BuildWall(Transform parent, WallSpec W, List<Vector3> braziers)
        {
            var g = new GameObject("The wall").transform; g.SetParent(parent, false);
            var stone = new CarMesh(); var dark = new CarMesh();
            float w = W.x1 - W.x0;
            // the curtain, battered (wider at the foot)
            var cur = new CarMesh(); cur.Box(w, W.height, W.thick);
            var at = TRS((W.x0 + W.x1) / 2, W.baseY + W.height / 2, W.z);
            for (int i = 0; i < cur.v.Count; i++) { var p = cur.v[i]; if (p.y < 0) p.z *= 1.25f; cur.v[i] = at.MultiplyPoint3x4(p); cur.n[i] = at.MultiplyVector(cur.n[i]); }
            stone.Append(cur);
            int n = Mathf.FloorToInt(w / 2.2f);
            for (int i = 0; i < n; i++) { stone.M = TRS(W.x0 + 1.1f + i * 2.2f, W.baseY + W.height + 0.6f, W.z + W.thick / 2 - 0.3f); stone.Box(1.1f, 1.2f, 0.6f); }
            foreach (var tx in W.towers)
            {
                stone.M = TRS(tx, W.baseY + (W.height + 8) / 2, W.z); stone.Cylinder(4.2f, 5, W.height + 8, 10);
                dark.M = TRS(tx, W.baseY + W.height + 11, W.z); dark.Cone(5, 6, 10);
                braziers.Add(new Vector3(tx, W.baseY + W.height + 8.6f, W.z + 4.6f));
            }
            stone.M = TRS(W.gateX, W.baseY + (W.height + 4) / 2, W.z); stone.Box(14, W.height + 4, W.thick + 4);
            var sm = stone.ToMesh("Wall stone"); sm.RecalculateNormals();   // the batter tilts the faces
            var sgo = new GameObject("Wall stone"); sgo.transform.SetParent(g, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = sm; sgo.AddComponent<MeshRenderer>().sharedMaterial = Lit("#5d5a62", 0.05f);
            var doors = new CarMesh(); doors.M = TRS(W.gateX, W.baseY + 4, W.z + W.thick / 2 + 2.1f); doors.Box(6, 8, 0.4f); doors.Make(g, "Gate doors", Lit("#3a2a1e", 0.05f));
            foreach (var x in W.ladders)
            {
                var lad = TRS(x, W.baseY, W.z + W.thick / 2 + 1.6f, -0.12f);
                foreach (var s in new[] { -0.35f, 0.35f }) { dark.M = lad * TRS(s, (W.height + 2) / 2, 0); dark.Box(0.1f, W.height + 2, 0.1f); }
                for (int r = 0; r < 10; r++) { dark.M = lad * TRS(0, 0.8f + r * 1.4f, 0); dark.Box(0.7f, 0.06f, 0.06f); }
            }
            dark.Make(g, "Tower roofs and ladders", Lit("#2c2a30", 0.05f));
            var fire = new CarMesh(); foreach (var b in braziers) { fire.M = Matrix4x4.Translate(b); fire.Sphere(0.5f, 8, 6, Vector3.one); }
            fire.Make(g, "Braziers", CarArt.Lit(Hex("#ffb060"), 0.2f, 0, 0, Hex("#ff7a2a") * 3), false);
            return g;
        }
    }
}
