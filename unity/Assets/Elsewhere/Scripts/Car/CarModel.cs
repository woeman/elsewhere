using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Car
{
    /// <summary>
    /// Builds an original car from its look (CarTheme.Cars), as carmodel.js does: a lofted body whose
    /// livery is painted per vertex by rule (plain, rally, stripes, two-tone, side stripe), a glasshouse
    /// cabin, lamps, grille, plates, mirrors, the extras (wings, scoops, louvres, intakes, diffuser,
    /// exhausts, side pipes, chrome bumpers, mud flaps, light pods, arch flares, rally numbers), and four
    /// wheels with tyres, rims (spoked, aero discs or wire), discs and calipers. Local frame: +Z is the
    /// nose, +Y up, origin on the ground under the middle of the wheelbase.
    /// </summary>
    public class CarModel
    {
        public Transform root;
        public CarLook look;
        public readonly List<(Transform pivot, Transform spin)> wheels = new List<(Transform, Transform)>();
        public Transform driverSeat;
        public float driverHeight;
        Material headMat, tailMat;
        Light[] beams;

        const int K = 9;   // points per rounded corner

        static List<Vector2> HalfSection(float hw, float yb, float yt, float rTop, float rBot, float tumble)
        {
            var pts = new List<Vector2>();
            float H = Mathf.Max(0.01f, yt - yb);
            rTop = Mathf.Min(rTop, Mathf.Min(H * 0.6f, hw * 0.9f)); rBot = Mathf.Min(rBot, Mathf.Min(H * 0.3f, hw * 0.5f));
            float SideX(float y) => hw * (1 - tumble * Mathf.Max(0, (y - yb) / H - 0.45f));
            pts.Add(new Vector2(0, yb));
            for (int k = 0; k <= K; k++)
            {
                float a = -Mathf.PI / 2 + k / (float)K * Mathf.PI / 2;
                float cx = hw - rBot, cy = yb + rBot;
                pts.Add(new Vector2(cx + Mathf.Cos(a) * rBot, cy + Mathf.Sin(a) * rBot));
            }
            for (int k = 0; k <= K; k++)
            {
                float a = k / (float)K * Mathf.PI / 2;
                float top = yt - rTop;
                float cx = SideX(top) - rTop;
                pts.Add(new Vector2(cx + Mathf.Cos(a) * rTop, top + Mathf.Sin(a) * rTop));
            }
            pts.Add(new Vector2(0, yt));
            return pts;
        }

        class Sec { public float u, z, yb, yt, hw, rise; public List<Vector2> half; }

        delegate Color Painter(float u, float x, float y, float k, Sec s);

        static Mesh Loft(List<Sec> sections, Painter paint, string name)
        {
            int m = sections[0].half.Count;
            int ring = m * 2 - 2;
            var pos = new List<Vector3>(); var col = new List<Color>(); var idx = new List<int>();
            foreach (var s in sections)
            {
                var pts = new List<(float x, float y, int k)>();
                for (int k = 0; k < m; k++) pts.Add((s.half[k].x, s.half[k].y, k));
                for (int k = m - 2; k >= 1; k--) pts.Add((-s.half[k].x, s.half[k].y, k));
                foreach (var (x, y, k) in pts) { pos.Add(new Vector3(x, y, s.z)); col.Add(paint(s.u, x, y, k / (float)(m - 1), s)); }
            }
            for (int si = 0; si < sections.Count - 1; si++)
                for (int k = 0; k < ring; k++)
                {
                    int a = si * ring + k, b = si * ring + (k + 1) % ring, d = (si + 1) * ring + k, e = (si + 1) * ring + (k + 1) % ring;
                    idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(b); idx.Add(e); idx.Add(d);
                }
            foreach (var (si, flip) in new[] { (0, true), (sections.Count - 1, false) })
            {
                int centre = pos.Count;
                var s = sections[si];
                float cy = 0; foreach (var p in s.half) cy += p.y; cy /= s.half.Count;
                pos.Add(new Vector3(0, cy, s.z)); col.Add(paint(s.u, 0, cy, 0.5f, s));
                for (int k = 0; k < ring; k++)
                {
                    int a = si * ring + k, b = si * ring + (k + 1) % ring;
                    if (flip) { idx.Add(centre); idx.Add(b); idx.Add(a); } else { idx.Add(centre); idx.Add(a); idx.Add(b); }
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(pos); mesh.SetColors(col); mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static Color L(string hex) => CarTheme.Hex(hex).linear;

        public static CarModel Build(string id, Transform parent)
        {
            var T = CarTheme.Current;
            var A = T.Cars.TryGetValue(id, out var look) ? look : T.Cars["kestrel"];
            var cm = new CarModel { look = A };
            var group = new GameObject("Car " + id).transform;
            group.SetParent(parent, false);
            cm.root = group;
            float Ln = A.length, half = Ln / 2, R = A.wheelR, WB = A.wheelbase;
            float[] axles = { -WB / 2, WB / 2 };
            float archR = R * 1.18f;
            var ex = A.extras;
            float TopAt(float u) => A.TopAt(u);
            float HwAt(float u) => A.HwAt(u);
            float BottomAt(float u)
            {
                float z = -half + u * Ln;
                float b = A.ride;
                b += Mathf.Max(0, (u - 0.9f) / 0.1f) * 0.08f + Mathf.Max(0, (0.06f - u) / 0.06f) * 0.06f;
                foreach (var az in axles)
                {
                    float dz = Mathf.Abs(z - az);
                    if (dz < archR) b = Mathf.Max(b, R + Mathf.Sqrt(archR * archR - dz * dz) * 0.95f);
                }
                return Mathf.Min(b, TopAt(u) - 0.12f);
            }
            Color cBody = L(A.body), cAccent = L(A.accent), cStripe = L(A.stripe), cTrim = L(A.trim), cGlass = L(A.glass), cGrille = L(T.Grille);

            // --- Body ---
            const int STN = 72;
            var bodySecs = new List<Sec>();
            for (int s = 0; s <= STN; s++)
            {
                float u = s / (float)STN;
                float ease = Mathf.Sin(Mathf.Min(u, 1 - u) / 0.5f * Mathf.PI / 2);
                float hw = HwAt(u) * (0.86f + 0.14f * Mathf.Min(1, ease * 3));
                if (u > 0.93f) { float k = (u - 0.93f) / 0.07f; hw *= 0.6f + 0.4f * Mathf.Sqrt(Mathf.Max(0, 1 - k * k)); }
                if (u < 0.05f) { float k = (0.05f - u) / 0.05f; hw *= 0.72f + 0.28f * Mathf.Sqrt(Mathf.Max(0, 1 - k * k)); }
                float yb = BottomAt(u), yt = TopAt(u);
                bodySecs.Add(new Sec { u = u, z = -half + u * Ln, half = HalfSection(hw, yb, yt, 0.16f + 0.1f * (1 - Mathf.Min(1, ease * 3)), 0.07f, 0.18f), yb = yb, yt = yt, hw = hw });
            }
            string liv = A.livery;
            Color BodyColor(float u, float x, float y, float k, Sec s)
            {
                float y01 = (y - s.yb) / Mathf.Max(0.01f, s.yt - s.yb);
                float lat = Mathf.Abs(x) / Mathf.Max(0.01f, s.hw);
                bool onTop = k > 0.78f;
                Color c = cBody;
                if (y01 < 0.12f && !onTop) c = cTrim;
                if (liv == "rally")
                {
                    float band = 0.38f + (u - 0.5f) * 0.55f;
                    if (!onTop && Mathf.Abs(y01 - band) < 0.11f) c = cStripe;
                    if (onTop && u > 0.8f && lat < 0.55f) c = cAccent;
                }
                else if (liv == "twoTone") { if (y01 < 0.42f && !onTop) c = cAccent; }
                else if (liv == "stripes")
                {
                    if (onTop && lat > 0.07f && lat < 0.24f) c = cStripe;
                    if (!onTop && u > 0.1f && u < 0.9f && Mathf.Abs(y01 - 0.3f) < 0.04f) c = cStripe;
                }
                else if (liv == "sideStripe") { if (!onTop && Mathf.Abs(y01 - 0.58f) < 0.05f) c = cStripe; }
                if (!ex.Contains("noGrille") && u > 0.985f && lat < 0.55f && y01 > 0.25f && y01 < 0.6f) c = cGrille;
                if (u < 0.015f && y01 < 0.35f) c = cGrille;
                return c;
            }
            var paint = CarArt.Lit(Color.white, 0.82f, 0.35f);
            paint.name = "Car paint";
            CarArt.Put(group, "Body", Loft(bodySecs, BodyColor, "Car body"), paint);

            // --- Cabin (glasshouse) ---
            var cabSecs = new List<Sec>();
            const int CST = 40;
            for (int s = 0; s <= CST; s++)
            {
                float u = A.cu0 + (A.cu1 - A.cu0) * (s / (float)CST);
                float belt = TopAt(u) - 0.03f;
                float rise;
                if (u < A.cr0) rise = (u - A.cu0) / (A.cr0 - A.cu0);
                else if (u > A.cr1) rise = (A.cu1 - u) / (A.cu1 - A.cr1);
                else rise = 1;
                rise = Mathf.Sin(Mathf.Clamp01(rise) * Mathf.PI / 2);
                float top = belt + Mathf.Max(0.005f, (A.roof - belt) * rise);
                float hw = HwAt(u) * 0.93f;
                cabSecs.Add(new Sec { u = u, z = -half + u * Ln, half = HalfSection(hw, belt, top, 0.12f + 0.18f * rise, 0.02f, 1 - A.roofW), yb = belt, yt = top, hw = hw, rise = rise });
            }
            Color CabColor(float u, float x, float y, float k, Sec s)
            {
                float y01 = (y - s.yb) / Mathf.Max(0.01f, s.yt - s.yb);
                bool isRoof = s.rise > 0.97f && k > 0.86f;
                Color c = cGlass;
                if (isRoof && !A.glassRoof) c = cBody;
                if (liv == "rally" && isRoof) c = cAccent;
                if (liv == "stripes" && isRoof && Mathf.Abs(x) / s.hw > 0.07f && Mathf.Abs(x) / s.hw < 0.24f) c = cStripe;
                if (y01 < 0.06f) c = cBody;
                return c;
            }
            var glass = CarArt.Lit(Color.white, 0.95f, 0.5f);
            glass.name = "Car glass";
            CarArt.Put(group, "Cabin", Loft(cabSecs, CabColor, "Car cabin"), glass);

            Material Mat(string hex, float smooth = 0.5f, float metal = 0) => CarArt.Lit(CarTheme.Hex(hex), smooth, metal);
            var trimMat = Mat(A.trim, 0.4f);
            var chromeMat = Mat(T.Chrome, 0.9f, 1);
            var darkMat = Mat(T.Grille, 0.3f);
            var bodyMat = CarArt.Lit(CarTheme.Hex(A.body), 0.82f, 0.35f);
            var accentMat = CarArt.Lit(CarTheme.Hex(A.accent), 0.8f, 0.3f);
            cm.headMat = CarArt.Lit(CarTheme.Hex(T.Head), 0.6f, 0, 0, CarTheme.Hex(T.Head) * 0.4f);
            cm.tailMat = CarArt.Lit(CarTheme.Hex(T.Tail), 0.6f, 0, 0, CarTheme.Hex(T.Tail) * 0.6f);
            var parts = new Dictionary<Material, CarMesh>();
            CarMesh P(Material m) { if (!parts.TryGetValue(m, out var b)) parts[m] = b = new CarMesh(); return b; }

            // --- Lights ---
            float uN = 0.975f, yN = TopAt(uN), hwN = HwAt(uN);
            foreach (var sx in new[] { -1f, 1f })
            {
                var lp = new Vector3(sx * hwN * 0.62f, yN - 0.12f, half - 0.06f);
                if (ex.Contains("roundLights")) P(cm.headMat).At(lp).Sphere(0.11f, 14, 10, new Vector3(1, 1, 0.5f));
                else P(cm.headMat).At(lp).Sphere(0.1f, 14, 8, new Vector3(2.1f, 0.6f, 0.6f));
                if (ex.Contains("chromeBumpers") && ex.Contains("roundLights")) P(chromeMat).At(lp + new Vector3(0, 0, 0.03f)).Torus(0.115f, 0.018f, 6, 16);
                P(cm.tailMat).At(new Vector3(sx * HwAt(0.02f) * 0.62f, TopAt(0.02f) - 0.14f, -half + 0.04f)).Sphere(0.1f, 12, 8, new Vector3(2.4f, 0.5f, 0.4f));
            }
            if (!ex.Contains("noGrille")) P(darkMat).At(new Vector3(0, yN * 0.55f, half - 0.01f)).Sphere(0.1f, 12, 6, new Vector3(hwN * 4.5f, 1.2f, 0.3f));
            var plateMat = Mat(T.Plate, 0.4f);
            P(plateMat).At(new Vector3(0, A.ride + 0.22f, half + 0.035f)).Plane(0.5f, 0.12f);
            P(plateMat).At(new Vector3(0, TopAt(0) - 0.42f, -half - 0.035f), Quaternion.AngleAxis(180, Vector3.up)).Plane(0.5f, 0.12f);

            // --- Mirrors ---
            float uM = A.cr1 + 0.02f;
            foreach (var sx in new[] { -1f, 1f })
                P(ex.Contains("chromeBumpers") ? chromeMat : bodyMat).At(new Vector3(sx * (HwAt(uM) + 0.08f), TopAt(uM) + 0.12f, -half + uM * Ln)).Sphere(0.08f, 10, 6, new Vector3(1.4f, 0.9f, 0.7f));

            // --- Extras ---
            void Wing(float w, float chord, float y, float z, bool endplates, bool stalks, Material m)
            {
                var b = P(m);
                // aerofoil profile (x along the chord, y up), as the web's quadratic-curve shape
                var prof = new List<Vector2>();
                for (int i = 0; i <= 6; i++) { float t = i / 6f; prof.Add(QB(new Vector2(0, 0), new Vector2(chord * 0.4f, 0.07f), new Vector2(chord, 0.01f), t)); }
                prof.Add(new Vector2(chord, -0.01f));
                for (int i = 1; i <= 6; i++) { float t = i / 6f; prof.Add(QB(new Vector2(chord, -0.01f), new Vector2(chord * 0.4f, 0.02f), new Vector2(0, -0.02f), t)); }
                b.M = Matrix4x4.identity;
                Vector3 At(Vector2 p, float x) => new Vector3(x, y + p.y, z - p.x);
                for (int i = 0; i < prof.Count; i++)
                {
                    var p0 = prof[i]; var p1 = prof[(i + 1) % prof.Count];
                    b.Quad(At(p0, -w / 2), At(p1, -w / 2), At(p1, w / 2), At(p0, w / 2));
                }
                for (int i = 1; i < prof.Count - 1; i++) { b.Tri(At(prof[0], -w / 2), At(prof[i + 1], -w / 2), At(prof[i], -w / 2)); b.Tri(At(prof[0], w / 2), At(prof[i], w / 2), At(prof[i + 1], w / 2)); }
                if (endplates) foreach (var sx in new[] { -1f, 1f }) b.At(new Vector3(sx * w / 2, y, z - chord / 2)).Box(0.02f, 0.16f, chord * 1.05f);
                if (stalks) foreach (var sx in new[] { -0.32f, 0.32f }) b.At(new Vector3(sx * w, (y + TopAt(0.06f)) / 2, z - chord * 0.5f)).Cylinder(0.02f, 0.025f, y - TopAt(0.06f) + 0.02f, 6);
                b.M = Matrix4x4.identity;
            }
            float tailY = TopAt(0.05f);
            if (ex.Contains("bigWing")) Wing(HwAt(0.05f) * 2 * 0.98f, 0.34f, tailY + 0.32f, -half + 0.42f, true, true, liv == "twoTone" ? accentMat : trimMat);
            if (ex.Contains("tableWing")) Wing(HwAt(0.05f) * 2 * 1.02f, 0.55f, tailY + 0.12f, -half + 0.6f, true, true, bodyMat);
            if (ex.Contains("activeWing")) Wing(HwAt(0.05f) * 2 * 0.95f, 0.3f, tailY + 0.12f, -half + 0.35f, false, true, trimMat);
            if (ex.Contains("roofWing")) Wing(HwAt(A.cu0) * 2 * A.roofW * 1.05f, 0.3f, A.roof - 0.02f, -half + A.cu0 * Ln + 0.32f, true, false, bodyMat);
            if (ex.Contains("duckTail") || ex.Contains("lipSpoiler"))
            {
                float h = ex.Contains("duckTail") ? 0.07f : 0.035f;
                P(bodyMat).At(new Vector3(0, tailY + h * 0.6f, -half + 0.12f), Quaternion.identity, new Vector3(1, 1, 1.6f)).CapsuleX(h, HwAt(0.04f) * 1.8f);
            }
            if (ex.Contains("hoodScoop")) P(bodyMat).At(new Vector3(0, TopAt(0.78f) + 0.02f, -half + 0.78f * Ln)).Sphere(0.2f, 12, 8, new Vector3(1.3f, 0.4f, 2.2f));
            if (ex.Contains("roofScoop")) P(accentMat).At(new Vector3(0, A.roof + 0.03f, -half + (A.cr0 + A.cr1) / 2 * Ln + 0.3f)).Sphere(0.12f, 10, 6, new Vector3(1.4f, 0.6f, 1.8f));
            if (ex.Contains("roofSnorkel")) P(bodyMat).At(new Vector3(0, A.roof + 0.04f, -half + A.cr0 * Ln + 0.2f)).Sphere(0.14f, 10, 6, new Vector3(1.2f, 0.8f, 2.6f));
            if (ex.Contains("hoodVents")) foreach (var sx in new[] { -1f, 1f }) P(darkMat).At(new Vector3(sx * 0.32f, TopAt(0.82f) + 0.012f, -half + 0.82f * Ln), Quaternion.AngleAxis((-Mathf.PI / 2 + 0.1f) * Mathf.Rad2Deg, Vector3.right)).Plane(0.22f, 0.35f);
            if (ex.Contains("louvres")) for (int k = 0; k < 5; k++) { float u = A.cu0 + 0.02f + k * 0.022f; P(darkMat).At(new Vector3(0, TopAt(u) + 0.04f + k * 0.035f, -half + u * Ln)).Box(HwAt(0.2f) * 1.0f, 0.015f, 0.05f); }
            if (ex.Contains("sideIntakes")) foreach (var sx in new[] { -1f, 1f })
                    P(darkMat).At(new Vector3(sx * (HwAt(0.33f) + 0.003f), (TopAt(0.33f) + BottomAt(0.33f)) / 2 + 0.05f, -half + 0.33f * Ln), Quaternion.AngleAxis(sx * 90, Vector3.up), new Vector3(1.6f, 0.6f, 1)).Disc(0.22f, 16);
            if (ex.Contains("diffuser")) for (int k = -2; k <= 2; k++) P(darkMat).At(new Vector3(k * 0.25f, A.ride + 0.08f, -half + 0.12f)).Box(0.02f, 0.14f, 0.35f);
            float[] exhausts = ex.Contains("quadExhaust") ? new[] { -0.55f, -0.42f, 0.42f, 0.55f } : ex.Contains("sidePipes") ? new float[0] : new[] { 0.45f };
            foreach (var e in exhausts) P(chromeMat).At(new Vector3(e * HwAt(0.02f), A.ride + 0.12f, -half + 0.05f), Quaternion.AngleAxis(90, Vector3.right)).Cylinder(0.045f, 0.05f, 0.25f, 10);
            if (ex.Contains("sidePipes")) foreach (var sx in new[] { -1f, 1f }) P(chromeMat).At(new Vector3(sx * (HwAt(0.5f) + 0.02f), A.ride + 0.06f, 0), Quaternion.AngleAxis(90, Vector3.right)).Cylinder(0.05f, 0.05f, WB * 0.6f, 10);
            if (ex.Contains("chromeBumpers")) foreach (var (u, z) in new[] { (0.99f, half + 0.03f), (0.01f, -half - 0.03f) }) P(chromeMat).At(new Vector3(0, A.ride + 0.2f, z)).CapsuleX(0.045f, HwAt(u) * 1.9f);
            if (ex.Contains("mudflaps"))
            {
                var flap = CarArt.Lit(liv == "rally" ? CarTheme.Hex(A.stripe) : CarTheme.Hex("#111111"), 0.2f, 0, 0, null, true);
                foreach (var az in axles) foreach (var sx in new[] { -1f, 1f }) P(flap).At(new Vector3(sx * (HwAt(0.5f) - A.wheelW * 0.5f), 0.2f, az - R - 0.08f)).Plane(A.wheelW * 1.1f, 0.3f, true);
            }
            if (ex.Contains("lightPod")) for (int k = 0; k < 4; k++)
                {
                    var lp = new Vector3((k - 1.5f) * 0.22f, yN - 0.02f, half + 0.1f);
                    P(cm.headMat).At(lp, Quaternion.AngleAxis(90, Vector3.right)).Cylinder(0.085f, 0.085f, 0.06f, 14);
                    P(trimMat).At(lp).Torus(0.088f, 0.014f, 5, 14);
                }
            if (ex.Contains("flares")) foreach (var az in axles) foreach (var sx in new[] { -1f, 1f })
                        P(bodyMat).At(new Vector3(sx * (HwAt(0.5f) + 0.01f), R, az), Quaternion.AngleAxis(90, Vector3.up)).Torus(archR * 0.98f, 0.04f, 6, 16, Mathf.PI);
            if (!string.IsNullOrEmpty(A.number))
            {
                var disc = Mat(T.Plate, 0.4f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    float u = 0.52f;
                    var dp = new Vector3(sx * (HwAt(u) * 0.98f + 0.02f), (TopAt(u) + BottomAt(u)) / 2 + 0.06f, -half + u * Ln);
                    P(disc).At(dp, Quaternion.AngleAxis(sx * 90, Vector3.up)).Disc(0.22f, 24);
                    var tgo = new GameObject("Number");
                    tgo.transform.SetParent(group, false);
                    tgo.transform.localPosition = dp + new Vector3(sx * 0.005f, -0.01f, 0);
                    tgo.transform.localRotation = Quaternion.AngleAxis(sx * -90, Vector3.up);
                    var tm = tgo.AddComponent<TextMesh>();
                    var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    tm.text = A.number; tm.font = font; tm.fontSize = 64; tm.characterSize = 0.0045f * 1.4f;
                    tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.color = new Color(0.07f, 0.07f, 0.07f);
                    if (font) tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                }
            }

            // --- Wheels ---
            var tyreMat = Mat(T.Tyre, 0.08f);
            var rimMat = Mat(A.wheel, 0.7f, 0.8f);
            var brakeMat = Mat(T.Brake, 0.5f);
            var discMat = Mat(T.Disc, 0.6f, 0.8f);
            float track = A.Track;
            foreach (var az in axles)
                foreach (var sx in new[] { -1f, 1f })
                {
                    var pivot = new GameObject("Wheel").transform; pivot.SetParent(group, false); pivot.localPosition = new Vector3(sx * track, R, az);
                    var spin = new GameObject("Spin").transform; spin.SetParent(pivot, false);
                    var wm = new Dictionary<Material, CarMesh>();
                    CarMesh Q(Material m) { if (!wm.TryGetValue(m, out var b)) wm[m] = b = new CarMesh(); return b; }
                    var axisX = Quaternion.AngleAxis(90, Vector3.forward);
                    Q(tyreMat).At(Vector3.zero, axisX).Cylinder(R, R, A.wheelW, 24);
                    Q(tyreMat).At(new Vector3(sx * A.wheelW * 0.5f, 0, 0), Quaternion.AngleAxis(90, Vector3.up)).Torus(R - 0.02f, 0.035f, 6, 24);
                    float face = sx * (A.wheelW / 2 + 0.002f);
                    if (ex.Contains("aeroWheels")) Q(rimMat).At(new Vector3(face, 0, 0), axisX).Cylinder(R * 0.72f, R * 0.72f, 0.02f, 24);
                    else if (ex.Contains("wireWheels"))
                    {
                        Q(rimMat).At(new Vector3(face, 0, 0), Quaternion.AngleAxis(90, Vector3.up)).Torus(R * 0.66f, 0.025f, 6, 24);
                        for (int k = 0; k < 18; k++)
                        {
                            var rot = Quaternion.AngleAxis(k / 18f * 360, Vector3.right);
                            Q(rimMat).At(new Vector3(face, 0, 0) + rot * new Vector3(0, R * 0.31f, 0), rot).Cylinder(0.006f, 0.006f, R * 0.62f, 3);
                        }
                        Q(chromeMat).At(new Vector3(face + sx * 0.03f, 0, 0), axisX).Cylinder(0.06f, 0.08f, 0.08f, 6);
                    }
                    else
                    {
                        Q(darkMat).At(new Vector3(face - sx * 0.01f, 0, 0), axisX).Cylinder(R * 0.7f, R * 0.7f, 0.03f, 24);
                        Q(rimMat).At(new Vector3(face, 0, 0), Quaternion.AngleAxis(90, Vector3.up)).Torus(R * 0.69f, 0.018f, 6, 24);
                        int spokes = ex.Contains("chromeBumpers") ? 8 : 5;
                        for (int k = 0; k < spokes; k++)
                        {
                            var rot = Quaternion.AngleAxis(k / (float)spokes * 360, Vector3.right);
                            Q(rimMat).At(new Vector3(face, 0, 0) + rot * new Vector3(0, R * 0.31f, 0), rot).Box(0.03f, R * 0.62f, 0.06f);
                        }
                        Q(rimMat).At(new Vector3(face, 0, 0), axisX).Cylinder(0.06f, 0.06f, 0.04f, 10);
                    }
                    foreach (var kv in wm) kv.Value.Make(spin, "Wheel " + kv.Key.name, kv.Key);
                    new CarMesh().At(new Vector3(sx * (A.wheelW / 2 - 0.06f), 0, 0), axisX).Cylinder(R * 0.58f, R * 0.58f, 0.03f, 20).Make(pivot, "Brake disc", discMat);
                    new CarMesh().At(new Vector3(sx * (A.wheelW / 2 - 0.03f), R * 0.32f, -0.08f * Mathf.Sign(az))).Box(0.05f, 0.18f, 0.12f).Make(pivot, "Caliper", brakeMat);
                    cm.wheels.Add((pivot, spin));
                }

            // interior silhouette so the glass isn't see-through to nothing
            var seatPos = new Vector3(0, TopAt(0.5f) - 0.1f, -half + (A.cr0 + A.cr1) / 2 * Ln);
            P(Mat(T.Interior, 0.1f)).At(seatPos).Box(HwAt(0.5f) * 1.5f, 0.3f, 1.2f);
            foreach (var kv in parts) kv.Value.Make(group, kv.Key.name, kv.Key);

            // Where the driver sits (right-hand drive; in the mirrored Unity world that's -x) and how tall he can be.
            cm.driverSeat = new GameObject("Driver seat").transform;
            cm.driverSeat.SetParent(group, false);
            cm.driverSeat.localPosition = new Vector3(-HwAt(0.5f) * 0.34f, R * 0.85f, seatPos.z);
            cm.driverHeight = Mathf.Clamp(TopAt(0.5f) - R * 0.85f - 0.12f, 0.7f, 1.45f);

            // headlamp beams for dusk and winter
            cm.beams = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var lg = new GameObject("Headlamp").AddComponent<Light>();
                lg.transform.SetParent(group, false);
                lg.transform.localPosition = new Vector3((i == 0 ? -1 : 1) * hwN * 0.62f, yN - 0.1f, half + 0.1f);
                lg.transform.localRotation = Quaternion.AngleAxis(6, Vector3.right);
                lg.type = LightType.Spot; lg.spotAngle = 55; lg.innerSpotAngle = 25; lg.range = 60; lg.intensity = 0;
                lg.color = CarTheme.Hex(T.Head); lg.shadows = LightShadows.None;
                cm.beams[i] = lg;
            }
            foreach (var r in group.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return cm;
        }

        static Vector2 QB(Vector2 a, Vector2 c, Vector2 b, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;

        public void SetBrake(float v) { if (tailMat) tailMat.SetColor("_EmissionColor", CarTheme.Hex(CarTheme.Current.Tail) * (0.6f + v * 2.4f)); }

        public void SetHeadlights(float v)
        {
            if (headMat) headMat.SetColor("_EmissionColor", CarTheme.Hex(CarTheme.Current.Head) * (0.4f + v * 2.5f));
            if (beams != null) foreach (var b in beams) if (b) b.intensity = v * 6f;
        }

        public void Destroy() { if (root) Object.Destroy(root.gameObject); }
    }
}
