using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Car;

namespace Elsewhere.Veil
{
    /// <summary>
    /// The Rebethan (ship.js): a drawn stand-in for Meshy's "Rustwave Courier" (Bitslayer, CC0) with the
    /// web's proportions, nose along +Z, about 11 m long: a rusted lathe hull with a painted band, swept
    /// wings, engine pods, a see-through canopy with The Commuter at the controls, cargo pods, folding legs,
    /// engine flames, a heat sheath for fast climbs and a strobe. The real model swaps in by itself if a
    /// Rebethan prefab or glTF is added at Resources/Models/Rebethan (sized to 14 m, nose forward).
    /// </summary>
    public class VeilShip
    {
        public readonly Transform root;
        readonly Transform body, legs, strobe, plasma;
        readonly List<Transform> flames = new List<Transform>();
        readonly Material flameMat, plasmaMat;
        readonly GltfWarlock pilot;
        float legsOut = 1;
        public static readonly Vector3 Cockpit = new Vector3(0, 0.95f, 2.3f);

        public VeilShip(Transform parent)
        {
            root = new GameObject("The Rebethan").transform; root.SetParent(parent, false);
            body = new GameObject("Stand-in").transform; body.SetParent(root, false);
            var rust = RustTexture();
            var hullM = CarArt.Lit(Color.white, 0.45f, 0.55f); hullM.SetTexture("_MainTex", rust);
            var hullW = CarArt.Lit(Color.white, 0.45f, 0.55f, 0, null, true); hullW.SetTexture("_MainTex", rust);
            var ironM = CarArt.Lit(new Color32(0x3a, 0x36, 0x34, 255), 0.6f, 0.8f);
            var trimM = CarArt.Lit(Color.black, 0, 0, 0, VeilArt.Hex(VeilArt.HullTrim) * 3.2f);
            var glassM = VeilWorld.Glow(5, VeilArt.Hex(VeilArt.Canopy), Color.white, false);
            glassM.renderQueue = 3050;

            // the hull: a lathe turned nose-forward and flattened a little
            var hull = new CarMesh();
            hull.M = Matrix4x4.Scale(new Vector3(1, 0.82f, 1)) * Matrix4x4.Rotate(CarMesh.Rxyz(Mathf.PI / 2, 0, 0));
            Lathe(hull, new[] { new Vector2(0, -5.6f), new Vector2(0.7f, -5.5f), new Vector2(1.15f, -4.6f), new Vector2(1.3f, -2.6f), new Vector2(1.32f, -0.6f), new Vector2(1.12f, 1.6f), new Vector2(0.8f, 3.3f), new Vector2(0.42f, 4.7f), new Vector2(0.12f, 5.5f), new Vector2(0, 5.65f) }, 28);
            hull.Make(body, "Hull", hullM);
            var canopy = new CarMesh(); canopy.At(new Vector3(0, 0.72f, 2.0f)).Sphere(1, 24, 14, new Vector3(0.78f, 0.55f, 1.8f));
            canopy.Make(body, "Canopy", glassM, false);

            // The Commuter at the controls, nightcap and all (hidden in the cockpit view)
            var seat = new GameObject("Pilot seat").transform; seat.SetParent(body, false); seat.localPosition = new Vector3(0, 0.26f, 1.75f);
            pilot = GltfWarlock.Load(seat, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            if (pilot) pilot.transform.localScale = Vector3.one * 0.98f / 1.75f;   // 0.98 m seated, as the web

            var wings = new CarMesh(); var iron = new CarMesh(); var lamps = new CarMesh(); var trim = new CarMesh(); var noz = new CarMesh();
            foreach (var s in new[] { -1f, 1f })
            {
                // wing: the web's extruded shape (x, y in plan), 0.2 thick, laid flat with a slight droop
                wings.M = Matrix4x4.Rotate(CarMesh.Rxyz(0, 0, s * -0.06f));
                var shape = new[] { new Vector2(s * 1.0f, 1.4f), new Vector2(s * 6.4f, -3.4f), new Vector2(s * 6.6f, -4.5f), new Vector2(s * 1.0f, -3.9f) };
                if (s < 0) System.Array.Reverse(shape);   // keep the top face facing up on both sides
                Prism(wings, shape, -0.05f, 0.32f);
                iron.At(new Vector3(s * 6.5f, 0.55f, -4.1f), CarMesh.Rxyz(-0.35f, 0, 0)).Box(0.14f, 1.5f, 1.4f);
                trim.At(new Vector3(s * 1.31f * 0.98f, 0.05f, -0.6f)).Box(0.08f, 0.08f, 7.5f);
                var pod = new CarMesh(); pod.M = Matrix4x4.TRS(new Vector3(s * 2.5f, -0.35f, -5.8f), CarMesh.Rxyz(Mathf.PI / 2, 0, 0), Vector3.one);
                Lathe(pod, new[] { new Vector2(0.5f, 0), new Vector2(0.72f, 0.4f), new Vector2(0.68f, 4.0f), new Vector2(0.35f, 5.0f), new Vector2(0, 5.25f) }, 16);
                iron.Append(pod);
                noz.At(new Vector3(s * 2.5f, -0.35f, -5.78f)).Torus(0.52f, 0.09f, 8, 24);
                var tip = new CarMesh(); tip.At(new Vector3(s * 6.6f, 0, -4.0f)).Sphere(0.16f, 8, 6, Vector3.one);
                tip.Make(body, s > 0 ? "Wing light (red)" : "Wing light (green)", CarArt.Lit(Color.black, 0, 0, 0, s > 0 ? new Color(6, 0.3f, 0.2f) : new Color(0.3f, 6, 0.6f)), false);
            }
            // tail fin: the web's shape turned edge-on along the spine
            wings.M = Matrix4x4.Translate(new Vector3(-0.08f, 0.7f, -1.2f)) * Matrix4x4.Rotate(CarMesh.Rxyz(0, -Mathf.PI / 2, 0));
            PrismXY(wings, new[] { new Vector2(0, 0), new Vector2(-3.4f, 2.4f), new Vector2(-4.4f, 2.5f), new Vector2(-3.8f, 0) }, 0.16f);
            wings.Make(body, "Wings and tail", hullW);
            for (int i = 0; i < 3; i++) iron.At(new Vector3(0, 1.05f, -0.6f - i * 1.25f)).Box(1.2f, 0.55f, 1.1f);
            iron.Make(body, "Pods, fins and cargo", ironM);
            trim.Make(body, "Trim", trimM, false);
            noz.Make(body, "Nozzles", CarArt.Lit(Color.black, 0, 0, 0, new Color(0.8f, 2.5f, 3.0f)), false);

            legs = new GameObject("Landing legs").transform; legs.SetParent(body, false);
            var lg = new CarMesh();
            foreach (var (x, z) in new[] { (-1.5f, 2.6f), (1.5f, 2.6f), (-2.2f, -3.2f), (2.2f, -3.2f) })
            {
                lg.At(new Vector3(x * 0.8f, -1.05f, z)).Cylinder(0.14f, 0.14f, 1.9f, 6);
                lg.At(new Vector3(x * 0.8f, -1.95f, z)).Cylinder(0.45f, 0.5f, 0.15f, 10);
            }
            lg.Make(legs, "Legs", ironM);

            strobe = new CarMesh().At(new Vector3(0, 3.0f, -4.3f)).Sphere(0.2f, 8, 6, Vector3.one).Make(body, "Strobe", CarArt.Lit(Color.black, 0, 0, 0, new Color(8, 8, 8)), false).transform;

            // engine flames: open cones, tip back along -Z, uv.y 0 at the tip
            var fx = new GameObject("Engines").transform; fx.SetParent(root, false);
            flameMat = VeilWorld.Glow(1, VeilArt.FlameCore, VeilArt.FlameEdge, true);
            foreach (var s in new[] { -1f, 1f })
            {
                var t = new GameObject("Flame").transform; t.SetParent(fx, false); t.localPosition = new Vector3(s * 2.5f, -0.35f, -5.85f);
                var m = new CarMesh(); m.M = Matrix4x4.Rotate(CarMesh.Rxyz(-Mathf.PI / 2, 0, 0)) * Matrix4x4.Translate(new Vector3(0, 0.5f, 0));
                OpenCone(m, 0.5f, 1, 20);
                m.Make(t, "Flame", flameMat, false);
                flames.Add(t);
            }
            plasmaMat = VeilWorld.Glow(2, Color.white, Color.white, true);
            var pl = new CarMesh(); pl.M = Matrix4x4.Rotate(CarMesh.Rxyz(Mathf.PI / 2, 0, 0)); SphereUv(pl, 1, 32, 20);
            plasma = pl.Make(fx, "Heat sheath", plasmaMat, false).transform;
            plasma.localScale = new Vector3(3.0f, 2.0f, 7.4f); plasma.localPosition = new Vector3(0, 0, 0.8f);

            TryRealModel();
        }

        void TryRealModel()
        {
            var prefab = Resources.Load<GameObject>("Models/Rebethan");
            if (!prefab) return;
            var m = Object.Instantiate(prefab);
            var holder = new GameObject("Rebethan model").transform; holder.SetParent(root, false);
            m.transform.SetParent(holder, false);
            var rs = m.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = 14 / Mathf.Max(0.01f, Mathf.Max(b.size.z, b.size.x));
            m.transform.localScale *= k;
            m.transform.localPosition = -(b.center - m.transform.position) * k;
            body.Find("Hull").gameObject.SetActive(false);
            foreach (Transform c in body) if (c.name != "Pilot seat" && c.name != "Landing legs") c.gameObject.SetActive(false);
        }

        // ---- geometry helpers
        /// <summary>three.js LatheGeometry: profile (radius, height) turned round Y, uv u around, v along.</summary>
        static void Lathe(CarMesh m, Vector2[] pts, int seg)
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uvs = new List<Vector2>(); var idx = new List<int>();
            int np = pts.Length;
            for (int i = 0; i <= seg; i++)
            {
                float phi = i / (float)seg * Mathf.PI * 2, sn = Mathf.Sin(phi), cs = Mathf.Cos(phi);
                for (int j = 0; j < np; j++)
                {
                    var p = pts[j];
                    pos.Add(new Vector3(p.x * sn, p.y, p.x * cs));
                    var tA = pts[Mathf.Min(np - 1, j + 1)] - pts[Mathf.Max(0, j - 1)];
                    var n2 = new Vector2(tA.y, -tA.x).normalized;
                    nor.Add(new Vector3(n2.x * sn, n2.y, n2.x * cs));
                    uvs.Add(new Vector2(i / (float)seg, j / (float)(np - 1)));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < np - 1; j++)
                {
                    int bse = j + i * np, a = bse, b = bse + np, c = bse + np + 1, d = bse + 1;
                    idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(c); idx.Add(d); idx.Add(b);
                }
            m.Add(pos, nor, idx, uvs);
        }

        /// <summary>A flat convex shape in plan (x, z), thickness t, its top at y0.</summary>
        static void Prism(CarMesh m, Vector2[] s, float y0, float t)
        {
            int n = s.Length;
            Vector3 T(int i) => new Vector3(s[i].x, y0, s[i].y);
            Vector3 B(int i) => new Vector3(s[i].x, y0 - t, s[i].y);
            for (int i = 1; i < n - 1; i++) { m.Tri(T(0), T(i), T(i + 1)); m.Tri(B(0), B(i + 1), B(i)); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; m.Quad(T(i), B(i), B(j), T(j)); }
        }
        /// <summary>A flat convex shape in its own XY plane, extruded depth along +Z (ExtrudeGeometry).</summary>
        static void PrismXY(CarMesh m, Vector2[] s, float depth)
        {
            int n = s.Length;
            Vector3 F(int i) => new Vector3(s[i].x, s[i].y, 0);
            Vector3 K(int i) => new Vector3(s[i].x, s[i].y, depth);
            for (int i = 1; i < n - 1; i++) { m.Tri(F(0), F(i + 1), F(i)); m.Tri(K(0), K(i), K(i + 1)); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; m.Quad(F(i), F(j), K(j), K(i)); }
        }
        /// <summary>ConeGeometry(r, h, seg, 1, open-ended) with uv.y 0 at the tip.</summary>
        static void OpenCone(CarMesh m, float r, float h, int seg)
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uvs = new List<Vector2>(); var idx = new List<int>();
            for (int y = 0; y <= 1; y++)
            {
                float rad = y * r;   // y 0 the tip (top), 1 the base
                for (int x = 0; x <= seg; x++)
                {
                    float u = x / (float)seg, th = u * Mathf.PI * 2;
                    pos.Add(new Vector3(rad * Mathf.Sin(th), -y * h + h / 2, rad * Mathf.Cos(th)));
                    nor.Add(new Vector3(Mathf.Sin(th), r / h, Mathf.Cos(th)).normalized);
                    uvs.Add(new Vector2(u, 1 - y));
                }
            }
            for (int x = 0; x < seg; x++)
            {
                int a = x, b = x + seg + 1, c = x + seg + 2, d = x + 1;
                idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(b); idx.Add(c); idx.Add(d);
            }
            m.Add(pos, nor, idx, uvs);
        }
        /// <summary>SphereGeometry with its uvs (the heat sheath reads them).</summary>
        static void SphereUv(CarMesh m, float r, int w, int hS)
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uvs = new List<Vector2>(); var idx = new List<int>();
            for (int iy = 0; iy <= hS; iy++)
                for (int ix = 0; ix <= w; ix++)
                {
                    float u = ix / (float)w, v = iy / (float)hS;
                    var p = new Vector3(-Mathf.Cos(u * Mathf.PI * 2) * Mathf.Sin(v * Mathf.PI), Mathf.Cos(v * Mathf.PI), Mathf.Sin(u * Mathf.PI * 2) * Mathf.Sin(v * Mathf.PI));
                    pos.Add(p * r); nor.Add(p); uvs.Add(new Vector2(u, 1 - v));
                }
            for (int iy = 0; iy < hS; iy++)
                for (int ix = 0; ix < w; ix++)
                {
                    int a = iy * (w + 1) + ix + 1, b = iy * (w + 1) + ix, c = (iy + 1) * (w + 1) + ix, d = (iy + 1) * (w + 1) + ix + 1;
                    if (iy != 0) { idx.Add(a); idx.Add(b); idx.Add(d); }
                    if (iy != hS - 1) { idx.Add(b); idx.Add(c); idx.Add(d); }
                }
            m.Add(pos, nor, idx, uvs);
        }

        /// <summary>The worn paint and rust (ship.js rustTexture), drawn into a texture.</summary>
        static Texture2D RustTexture()
        {
            const int W = 1024, H = 512;
            var px = new Color32[W * H];
            Color bse = VeilArt.Hex(VeilArt.HullBase), paint = VeilArt.Hex(VeilArt.HullPaint);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = bse;
                    int cy = H - 1 - y;   // canvas rows run down
                    if (cy >= 180 && cy < 250) c = Color.Lerp(c, paint, 0.85f);
                    px[y * W + x] = c;
                }
            long s = 7;
            float R() { s = s * 16807 % 2147483647; return s / 2147483647f; }
            void Blend(int x, int y, Color c, float a)
            {
                if (x < 0 || x >= W || y < 0 || y >= H) return;
                int i = (H - 1 - y) * W + x;
                px[i] = Color.Lerp(px[i], c, a);
            }
            for (int i = 0; i < 900; i++)
            {
                float x = R() * W, y = R() * H, rad = 2 + R() * R() * 40, sx = rad * (1 + R()), rot = R() * 3;
                var col = new Color((60 + R() * 40) / 255f, (28 + R() * 20) / 255f, (16 + R() * 10) / 255f); float a = 0.12f + R() * 0.3f;
                float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot); int ext = Mathf.CeilToInt(Mathf.Max(sx, rad));
                for (int dy = -ext; dy <= ext; dy++)
                    for (int dx = -ext; dx <= ext; dx++)
                    {
                        float u = (dx * cr + dy * sr) / sx, v = (-dx * sr + dy * cr) / rad;
                        if (u * u + v * v <= 1) Blend((int)x + dx, (int)y + dy, col, a);
                    }
            }
            var streak = new Color(70 / 255f, 30 / 255f, 14 / 255f);
            for (int i = 0; i < 160; i++)
            {
                float x = R() * W, y = R() * H, len = 60 + R() * 140, th = 1 + R() * 3;
                for (int dx = 0; dx < 200; dx++) for (int dy = 0; dy < th; dy++) Blend((int)x + dx, (int)y + dy, streak, 0.45f * Mathf.Max(0, 1 - dx / len));
            }
            var seam = new Color(20 / 255f, 10 / 255f, 6 / 255f);
            for (int x = 0; x < W; x += 64 + Mathf.FloorToInt(R() * 3) * 32) for (int y = 0; y < H; y++) { Blend(x, y, seam, 0.55f); Blend(x + 1, y, seam, 0.55f); }
            for (int y = 40; y < H; y += 90) for (int x = 0; x < W; x++) { Blend(x, y, seam, 0.55f); Blend(x, y + 1, seam, 0.55f); }
            var rivet = new Color(30 / 255f, 16 / 255f, 10 / 255f);
            for (int i = 0; i < 400; i++) { int x = (int)(R() * W), y = (int)(R() * H); Blend(x, y, rivet, 0.7f); Blend(x + 1, y, rivet, 0.7f); Blend(x, y + 1, rivet, 0.7f); Blend(x + 1, y + 1, rivet, 0.7f); }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Rebethan rust", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            t.SetPixels32(px); t.Apply(true, false);
            return t;
        }

        // ---- per frame
        public void SetFlame(float power, float boost, float t)
        {
            flameMat.SetFloat("_Power", power);
            float len = 1.0f + power * 4.5f + boost * 6, w = 0.9f + power * 0.25f;
            foreach (var f in flames) { f.localScale = new Vector3(w, w, len); f.gameObject.SetActive(power > 0.005f); }
        }
        public void SetHeat(float h) { plasmaMat.SetFloat("_Power", h); plasma.gameObject.SetActive(h > 0.01f); }
        public void SetLegs(bool down, float dt)
        {
            legsOut += ((down ? 1 : 0) - legsOut) * Mathf.Min(1, dt * 2.5f);
            legs.localScale = new Vector3(1, Mathf.Max(0.02f, legsOut), 1); legs.localPosition = new Vector3(0, (1 - legsOut) * 0.8f, 0);
            legs.gameObject.SetActive(legsOut > 0.05f);
        }
        public void Tick(float t, float dt, bool showPilot)
        {
            strobe.gameObject.SetActive(t % 1.4f < 0.08f);
            if (pilot)
            {
                pilot.gameObject.SetActive(showPilot);
                if (showPilot) pilot.Drive(new WarlockMotion { riding = true, grounded = true });
            }
        }
    }
}
