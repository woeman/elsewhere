using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Flat-shaded low-poly meshes with a colour on every facet. URP Lit ignores vertex colours, so each
    /// facet's colour is looked up in one shared palette texture (a 64-step colour cube laid out on a
    /// 512 x 512 sRGB texture, point filtered): the UV of a facet IS its colour. One material can then
    /// draw a whole chunk of terrain, or a whole saucer, in as many colours as the art pack likes.
    /// </summary>
    public class PaleMesh
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity;
        public Color Colour = Color.white;

        public bool Empty => t.Count == 0;

        public PaleMesh At(Vector3 pos, Quaternion rot, Vector3 scale) { M = Matrix4x4.TRS(pos, rot, scale); return this; }
        public PaleMesh At(Vector3 pos) => At(pos, Quaternion.identity, Vector3.one);
        public PaleMesh Paint(Color c) { Colour = c; return this; }

        /// <summary>One facet, front face Cross(b - a, c - a), in the current colour.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c) => Tri(a, b, c, Colour);

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c);
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return;
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            var u = Palette.UV(col);
            uv.Add(u); uv.Add(u); uv.Add(u);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>A facet facing away from <paramref name="inside"/> (in local space).</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) < 0) Tri(a, c, b); else Tri(a, b, c);
        }

        /// <summary>Both faces (thin things: sails, flags).</summary>
        public void TwoSided(Vector3 a, Vector3 b, Vector3 c) { Tri(a, b, c); Tri(a, c, b); }

        // ---- Shapes (all in local space, then moved by M) -------------------------------------

        /// <summary>Lathe round y: profile is (radius, height) from bottom to top.</summary>
        public void Lathe(IList<Vector2> prof, int seg, float a0 = 0)
        {
            for (int i = 0; i < prof.Count - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    float t0 = a0 + j * Mathf.PI * 2 / seg, t1 = a0 + (j + 1) * Mathf.PI * 2 / seg;
                    Vector3 p00 = LP(prof[i], t0), p01 = LP(prof[i], t1), p10 = LP(prof[i + 1], t0), p11 = LP(prof[i + 1], t1);
                    Tri(p00, p10, p11); Tri(p00, p11, p01);
                }
        }

        static Vector3 LP(Vector2 p, float a) => new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a));

        /// <summary>A tapered n-sided column centred on the y axis, bottom at 0.</summary>
        public void Column(float rBottom, float rTop, float h, int seg, bool capTop = true, bool capBottom = false, float twist = 0)
        {
            var prof = new List<Vector2>();
            if (capBottom) prof.Add(new Vector2(0, 0));
            prof.Add(new Vector2(rBottom, 0));
            prof.Add(new Vector2(rTop, h));
            if (capTop) prof.Add(new Vector2(0, h));
            Lathe(prof, seg, twist);
        }

        public void Cone(float r, float h, int seg) => Lathe(new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(0, h) }, seg);

        public void Octa(float r)
        {
            var p = new[] { Vector3.right * r, Vector3.left * r, Vector3.up * r, Vector3.down * r, Vector3.forward * r, Vector3.back * r };
            int[,] f = { { 0, 2, 4 }, { 4, 2, 1 }, { 1, 2, 5 }, { 5, 2, 0 }, { 0, 4, 3 }, { 4, 1, 3 }, { 1, 5, 3 }, { 5, 0, 3 } };
            for (int i = 0; i < 8; i++) TriOut(p[f[i, 0]], p[f[i, 1]], p[f[i, 2]], Vector3.zero);
        }

        /// <summary>A lumpy faceted ball (icosphere, one subdivision), each corner pushed by the seed.</summary>
        public void Rock(float r, int seed, float jitter = 0.3f, int subdiv = 1)
        {
            var (pts, faces) = Ico(subdiv);
            var rnd = new Rng(seed);
            var cache = new Dictionary<int, Vector3>();
            for (int i = 0; i < pts.Count; i++) pts[i] = pts[i] * r * (1 - jitter / 2 + rnd.Next() * jitter);
            foreach (var f in faces) TriOut(pts[f.x], pts[f.y], pts[f.z], Vector3.zero);
        }

        public void Ring(float R, float r, int seg, int tube)
        {
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tube; j++)
                {
                    Vector3 P(int a, int b)
                    {
                        float u = a * Mathf.PI * 2 / seg, w = b * Mathf.PI * 2 / tube;
                        float rr = R + r * Mathf.Cos(w);
                        return new Vector3(rr * Mathf.Cos(u), r * Mathf.Sin(w), rr * Mathf.Sin(u));
                    }
                    Vector3 c = new Vector3(R * Mathf.Cos((i + 0.5f) * Mathf.PI * 2 / seg), 0, R * Mathf.Sin((i + 0.5f) * Mathf.PI * 2 / seg));
                    TriOut(P(i, j), P(i + 1, j), P(i + 1, j + 1), c);
                    TriOut(P(i, j), P(i + 1, j + 1), P(i, j + 1), c);
                }
        }

        /// <summary>A jagged prism (never a box): n sides, tapered, with a crooked tip. Base at y = 0.</summary>
        public void Shard(float radius, float height, int seed, int sides = 6)
        {
            var rnd = new Rng(seed);
            var top = new Vector3((rnd.Next() - 0.5f) * radius * 0.8f, height, (rnd.Next() - 0.5f) * radius * 0.8f);
            var r0 = new Vector3[sides]; var r1 = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2 + rnd.Next() * 0.4f;
                float q0 = radius * (0.75f + rnd.Next() * 0.45f), q1 = q0 * (0.35f + rnd.Next() * 0.3f);
                r0[i] = new Vector3(Mathf.Cos(a) * q0, 0, Mathf.Sin(a) * q0);
                r1[i] = new Vector3(Mathf.Cos(a) * q1 + top.x * 0.4f, height * (0.55f + rnd.Next() * 0.2f), Mathf.Sin(a) * q1 + top.z * 0.4f);
            }
            var mid = new Vector3(top.x * 0.3f, height * 0.4f, top.z * 0.3f);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                TriOut(r0[i], r1[i], r0[j], mid);
                TriOut(r0[j], r1[i], r1[j], mid);
                TriOut(r1[i], top, r1[j], mid);
            }
        }

        static (List<Vector3>, List<Vector3Int>) Ico(int subdiv)
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var p = new List<Vector3>
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
            };
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            var f = new List<Vector3Int>
            {
                new Vector3Int(0,11,5), new Vector3Int(0,5,1), new Vector3Int(0,1,7), new Vector3Int(0,7,10), new Vector3Int(0,10,11),
                new Vector3Int(1,5,9), new Vector3Int(5,11,4), new Vector3Int(11,10,2), new Vector3Int(10,7,6), new Vector3Int(7,1,8),
                new Vector3Int(3,9,4), new Vector3Int(3,4,2), new Vector3Int(3,2,6), new Vector3Int(3,6,8), new Vector3Int(3,8,9),
                new Vector3Int(4,9,5), new Vector3Int(2,4,11), new Vector3Int(6,2,10), new Vector3Int(8,6,7), new Vector3Int(9,8,1),
            };
            for (int s = 0; s < subdiv; s++)
            {
                var mids = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mids.TryGetValue(key, out int m)) return m;
                    p.Add(((p[a] + p[b]) * 0.5f).normalized);
                    return mids[key] = p.Count - 1;
                }
                var nf = new List<Vector3Int>();
                foreach (var t in f)
                {
                    int a = Mid(t.x, t.y), b = Mid(t.y, t.z), c = Mid(t.z, t.x);
                    nf.Add(new Vector3Int(t.x, a, c)); nf.Add(new Vector3Int(t.y, b, a)); nf.Add(new Vector3Int(t.z, c, b)); nf.Add(new Vector3Int(a, b, c));
                }
                f = nf;
            }
            return (p, f);
        }

        // ---- Out ----------------------------------------------------------------------------

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Make a child object with this mesh and material (no collider: the Pale collides by maths).</summary>
        public GameObject Make(Transform parent, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (Empty) return go;
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>The shared colour-cube texture every Pale mesh is painted from.</summary>
    public static class Palette
    {
        const int Steps = 64, Size = 512;
        static Texture2D tex;

        public static Texture2D Texture
        {
            get
            {
                if (tex) return tex;
                tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false)
                {
                    name = "Pale palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0,
                };
                var px = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        int r = x % Steps, g = y % Steps, b = (x / Steps) + (y / Steps) * 8;
                        px[y * Size + x] = new Color32((byte)(r * 255 / 63), (byte)(g * 255 / 63), (byte)(b * 255 / 63), 255);
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                return tex;
            }
        }

        /// <summary>UV of the nearest texel to a colour given in gamma (sRGB) space, like a hex colour.</summary>
        public static Vector2 UV(Color c)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 63), 0, 63), g = Mathf.Clamp(Mathf.RoundToInt(c.g * 63), 0, 63), b = Mathf.Clamp(Mathf.RoundToInt(c.b * 63), 0, 63);
            int x = r + (b % 8) * Steps, y = g + (b / 8) * Steps;
            return new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size);
        }
    }

    /// <summary>Small deterministic random numbers (the web preview's mulberry32), so shapes match it.</summary>
    public struct Rng
    {
        uint a;
        public Rng(int seed) { a = (uint)seed; if (a == 0) a = 1; }
        public float Next()
        {
            unchecked
            {
                a += 0x6D2B79F5;
                uint t = a;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296f;
            }
        }
    }
}
