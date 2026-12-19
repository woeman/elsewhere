using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Skate
{
    /// <summary>
    /// Flat-shaded low-poly meshes for the skate planets: every facet has its own colour and glow (the
    /// glow rides in the vertex colour's alpha, which Elsewhere/SkateLit turns into light). Colours are
    /// given as theme colours (sRGB) and stored linear. Front face = Cross(b - a, c - a).
    /// </summary>
    public class SkateMesh
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> nrm = new List<Vector3>();
        readonly List<Color> col = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity;
        public Color Colour = Color.white;
        public float Glow;

        public int Count => t.Count / 3;

        public SkateMesh At(Vector3 pos, Quaternion rot, Vector3 scale) { M = Matrix4x4.TRS(pos, rot, scale); return this; }
        public SkateMesh At(Vector3 pos) => At(pos, Quaternion.identity, Vector3.one);
        public SkateMesh Paint(Color c, float glow = 0) { Colour = c; Glow = glow; return this; }
        public SkateMesh Paint(string hex, float glow = 0) => Paint(SkateTheme.Hex(hex), glow);

        public void Tri(Vector3 a, Vector3 b, Vector3 c) => Tri(a, b, c, Colour, Glow);

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color colour, float glow)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            n.Normalize();
            int i = v.Count;
            var lin = colour.linear; lin.a = glow;
            v.Add(a); v.Add(b); v.Add(c);
            nrm.Add(n); nrm.Add(n); nrm.Add(n);
            col.Add(lin); col.Add(lin); col.Add(lin);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>A facet facing away from inside (local space).</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) < 0) Tri(a, c, b); else Tri(a, b, c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>A quad with UVs 0..1 (for soft additive sprites), facing Cross(b - a, d - a).</summary>
        public void Sprite(Vector3 centre, Vector3 right, Vector3 up, Color colour, float alpha)
        {
            Vector3 a = M.MultiplyPoint3x4(centre - right - up), b = M.MultiplyPoint3x4(centre - right + up);
            Vector3 c = M.MultiplyPoint3x4(centre + right + up), d = M.MultiplyPoint3x4(centre + right - up);
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            int i = v.Count;
            var lin = colour.linear; lin.a = alpha;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) { nrm.Add(n); col.Add(lin); }
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        // ---- Shapes (local space, then moved by M) -------------------------------------------------

        /// <summary>Lathe round y: profile (radius, height) bottom to top.</summary>
        public void Lathe(IList<Vector2> prof, int seg, float a0 = 0)
        {
            for (int i = 0; i < prof.Count - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    float t0 = a0 + j * Mathf.PI * 2 / seg, t1 = a0 + (j + 1) * Mathf.PI * 2 / seg;
                    Vector3 p00 = LP(prof[i], t0), p01 = LP(prof[i], t1), p10 = LP(prof[i + 1], t0), p11 = LP(prof[i + 1], t1);
                    // Outward for a profile going up: (p00, p10, p11) faces out in Unity's winding.
                    Tri(p00, p10, p11); Tri(p00, p11, p01);
                }
        }

        static Vector3 LP(Vector2 p, float a) => new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a));

        public void Column(float rBottom, float rTop, float h, int seg, bool capTop = true, bool capBottom = false)
        {
            var prof = new List<Vector2>();
            if (capBottom) prof.Add(new Vector2(0, 0));
            prof.Add(new Vector2(rBottom, 0));
            prof.Add(new Vector2(rTop, h));
            if (capTop) prof.Add(new Vector2(0, h));
            Lathe(prof, seg);
        }

        public void Cone(float r, float h, int seg, float y0 = 0) => Lathe(new[] { new Vector2(0, y0), new Vector2(r, y0), new Vector2(0, y0 + h) }, seg);

        static readonly Vector3[] IcoV;
        static readonly int[] IcoF =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        static SkateMesh()
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            IcoV = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
            };
            for (int i = 0; i < IcoV.Length; i++) IcoV[i] = IcoV[i].normalized;
        }

        public static Vector3 IcoVertex(int i) => IcoV[i];
        public static int[] IcoFaces => IcoF;

        /// <summary>A twenty-faced rock or gem of radius r (stretch pulls it out along y).</summary>
        public void Ico(float r, float stretch = 1, float jitter = 0, int seed = 0)
        {
            var rng = new System.Random(seed);
            var pts = new Vector3[12];
            for (int i = 0; i < 12; i++)
            {
                float k = 1 + (float)(rng.NextDouble() * 2 - 1) * jitter;
                pts[i] = Vector3.Scale(IcoV[i] * r * k, new Vector3(1, stretch, 1));
            }
            for (int f = 0; f < 20; f++) TriOut(pts[IcoF[f * 3]], pts[IcoF[f * 3 + 1]], pts[IcoF[f * 3 + 2]], Vector3.zero);
        }

        /// <summary>An eight-faced crystal (stretch along y).</summary>
        public void Octa(float r, float stretch = 1)
        {
            Vector3 top = new Vector3(0, r * stretch, 0), bot = new Vector3(0, -r * stretch, 0);
            var ring = new[] { new Vector3(r, 0, 0), new Vector3(0, 0, r), new Vector3(-r, 0, 0), new Vector3(0, 0, -r) };
            for (int i = 0; i < 4; i++)
            {
                TriOut(top, ring[i], ring[(i + 1) % 4], Vector3.zero);
                TriOut(bot, ring[i], ring[(i + 1) % 4], Vector3.zero);
            }
        }

        /// <summary>A four-faced shard.</summary>
        public void Tetra(float r, float stretch = 1)
        {
            Vector3 a = new Vector3(0, r * stretch, 0);
            Vector3 b = new Vector3(r * 0.94f, -r * 0.33f, 0), c = new Vector3(-r * 0.47f, -r * 0.33f, r * 0.82f), d = new Vector3(-r * 0.47f, -r * 0.33f, -r * 0.82f);
            TriOut(a, b, c, Vector3.zero); TriOut(a, c, d, Vector3.zero); TriOut(a, d, b, Vector3.zero); TriOut(b, c, d, Vector3.zero);
        }

        /// <summary>Half a torus standing up in the xy plane (an arch or a rib).</summary>
        public void Arch(float R, float r, int seg, int sides, float arc = Mathf.PI)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = arc * i / seg, a1 = arc * (i + 1) / seg;
                for (int j = 0; j < sides; j++)
                {
                    float b0 = Mathf.PI * 2 * j / sides, b1 = Mathf.PI * 2 * (j + 1) / sides;
                    Vector3 c0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), c1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                    Vector3 p00 = c0 * (R + r * Mathf.Cos(b0)) + Vector3.forward * (r * Mathf.Sin(b0));
                    Vector3 p01 = c0 * (R + r * Mathf.Cos(b1)) + Vector3.forward * (r * Mathf.Sin(b1));
                    Vector3 p10 = c1 * (R + r * Mathf.Cos(b0)) + Vector3.forward * (r * Mathf.Sin(b0));
                    Vector3 p11 = c1 * (R + r * Mathf.Cos(b1)) + Vector3.forward * (r * Mathf.Sin(b1));
                    Vector3 mid0 = c0 * R, mid1 = c1 * R;
                    TriOut(p00, p10, p11, (mid0 + mid1) / 2);
                    TriOut(p00, p11, p01, (mid0 + mid1) / 2);
                }
            }
        }

        /// <summary>A tube along points (already in this mesh's local space; M is ignored).</summary>
        public void Tube(IList<Vector3> pts, float radius, int sides, bool closed)
        {
            var keep = M; M = Matrix4x4.identity;
            int n = pts.Count, segs = closed ? n : n - 1;
            if (n < 2) { M = keep; return; }
            var rings = new Vector3[n][];
            for (int i = 0; i < n; i++)
            {
                Vector3 prev = pts[closed ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], next = pts[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                Vector3 tan = (next - prev).normalized;
                Vector3 up = pts[i].sqrMagnitude > 1e-6f ? pts[i].normalized : Vector3.up;   // planet up
                if (Mathf.Abs(Vector3.Dot(up, tan)) > 0.95f) up = Vector3.Cross(tan, Vector3.right).normalized;
                Vector3 s1 = Vector3.Cross(tan, up).normalized, s2 = Vector3.Cross(s1, tan).normalized;
                rings[i] = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float a = Mathf.PI * 2 * k / sides;
                    rings[i][k] = pts[i] + (s1 * Mathf.Cos(a) + s2 * Mathf.Sin(a)) * radius;
                }
            }
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n;
                Vector3 mid = (pts[i] + pts[j]) / 2;
                for (int k = 0; k < sides; k++)
                {
                    int k2 = (k + 1) % sides;
                    TriOut(rings[i][k], rings[j][k], rings[j][k2], mid);
                    TriOut(rings[i][k], rings[j][k2], rings[i][k2], mid);
                }
            }
            M = keep;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public GameObject Make(Transform parent, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
