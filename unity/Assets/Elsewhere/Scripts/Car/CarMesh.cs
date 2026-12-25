using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Car
{
    /// <summary>
    /// A small mesh builder for the Braes: three.js-style primitives (cylinder, cone, sphere, icosphere,
    /// torus, box, plane, disc) with the same axes and the same numbers as the web's geometry, each placed by
    /// a matrix and painted a vertex colour. Unity draws the world mirrored (left-handed), which also mirrors
    /// winding, so three.js index order carries over as is: its front faces are Unity's front faces.
    /// </summary>
    public class CarMesh
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Color> c = new List<Color>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Vector4> uv2 = new List<Vector4>();
        public readonly List<int> t = new List<int>();
        public Color col = Color.white;
        public Vector4 extra;               // goes in uv2 for every vertex added (e.g. a tree's canopy centre)
        public Matrix4x4 M = Matrix4x4.identity;

        public int Count => v.Count;

        public CarMesh Paint(Color colour) { col = colour; return this; }
        public CarMesh At(Vector3 p) { M = Matrix4x4.Translate(p); return this; }
        public CarMesh At(Vector3 p, Quaternion r) { M = Matrix4x4.TRS(p, r, Vector3.one); return this; }
        public CarMesh At(Vector3 p, Quaternion r, Vector3 s) { M = Matrix4x4.TRS(p, r, s); return this; }
        public CarMesh At(Matrix4x4 m) { M = m; return this; }

        /// <summary>Rotation from three.js-style radians about X, then Y, then Z (three's default 'XYZ' Euler order).</summary>
        public static Quaternion Rxyz(float x, float y, float z)
            => Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);
        public static Quaternion Ry(float a) => Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.up);

        /// <summary>Adds raw local geometry through the current matrix.</summary>
        public void Add(IList<Vector3> pos, IList<Vector3> nor, IList<int> idx, IList<Vector2> uvs = null, bool flat = false)
        {
            if (flat)
            {
                for (int i = 0; i < idx.Count; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(pos[idx[i]]), b = M.MultiplyPoint3x4(pos[idx[i + 1]]), d = M.MultiplyPoint3x4(pos[idx[i + 2]]);
                    Vector3 fn = Vector3.Cross(b - a, d - a).normalized;
                    int o = v.Count;
                    v.Add(a); v.Add(b); v.Add(d);
                    for (int k = 0; k < 3; k++) { n.Add(fn); c.Add(col); uv2.Add(extra); uv.Add(uvs != null ? uvs[idx[i + k]] : Vector2.zero); }
                    t.Add(o); t.Add(o + 1); t.Add(o + 2);
                }
                return;
            }
            int baseI = v.Count;
            for (int i = 0; i < pos.Count; i++)
            {
                v.Add(M.MultiplyPoint3x4(pos[i]));
                n.Add(M.MultiplyVector(nor[i]).normalized);
                c.Add(col); uv2.Add(extra);
                uv.Add(uvs != null ? uvs[i] : Vector2.zero);
            }
            foreach (var i in idx) t.Add(baseI + i);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 d)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); d = M.MultiplyPoint3x4(d);
            Vector3 fn = Vector3.Cross(b - a, d - a).normalized;
            int o = v.Count;
            v.Add(a); v.Add(b); v.Add(d);
            for (int k = 0; k < 3; k++) { n.Add(fn); c.Add(col); uv.Add(Vector2.zero); uv2.Add(extra); }
            t.Add(o); t.Add(o + 1); t.Add(o + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e) { Tri(a, b, d); Tri(a, d, e); }

        // ---- three.js primitives -------------------------------------------------------------------
        /// <summary>CylinderGeometry: axis Y, centred, radiusTop at +h/2.</summary>
        public CarMesh Cylinder(float rTop, float rBot, float h, int seg, bool flat = false, int hSeg = 1, bool caps = true, float thetaStart = 0, float thetaLen = Mathf.PI * 2)
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var I = new List<int>(); var U = new List<Vector2>();
            float slope = (rBot - rTop) / h;
            var grid = new int[hSeg + 1, seg + 1];
            for (int y = 0; y <= hSeg; y++)
            {
                float vv = y / (float)hSeg, r = vv * (rBot - rTop) + rTop;
                for (int x = 0; x <= seg; x++)
                {
                    float u = x / (float)seg, th = u * thetaLen + thetaStart;
                    float s = Mathf.Sin(th), co = Mathf.Cos(th);
                    grid[y, x] = P.Count;
                    P.Add(new Vector3(r * s, -vv * h + h / 2, r * co));
                    N.Add(new Vector3(s, slope, co).normalized);
                    U.Add(new Vector2(u, 1 - vv));
                }
            }
            for (int x = 0; x < seg; x++)
                for (int y = 0; y < hSeg; y++)
                {
                    int a = grid[y, x], b = grid[y + 1, x], cc = grid[y + 1, x + 1], d = grid[y, x + 1];
                    if (rTop > 0 || y != 0) { I.Add(a); I.Add(b); I.Add(d); }
                    if (rBot > 0 || y != hSeg - 1) { I.Add(b); I.Add(cc); I.Add(d); }
                }
            if (caps)
            {
                foreach (bool top in new[] { true, false })
                {
                    float r = top ? rTop : rBot; if (r <= 0) continue;
                    float sign = top ? 1 : -1;
                    int centre = P.Count;
                    for (int x = 1; x <= seg; x++) { P.Add(new Vector3(0, h / 2 * sign, 0)); N.Add(new Vector3(0, sign, 0)); U.Add(new Vector2(0.5f, 0.5f)); }
                    int ring = P.Count;
                    for (int x = 0; x <= seg; x++)
                    {
                        float th = x / (float)seg * thetaLen + thetaStart;
                        P.Add(new Vector3(r * Mathf.Sin(th), h / 2 * sign, r * Mathf.Cos(th))); N.Add(new Vector3(0, sign, 0));
                        U.Add(new Vector2(Mathf.Cos(th) * 0.5f + 0.5f, Mathf.Sin(th) * 0.5f * sign + 0.5f));
                    }
                    for (int x = 0; x < seg; x++)
                    {
                        int cI = centre + x, i = ring + x;
                        if (top) { I.Add(i); I.Add(i + 1); I.Add(cI); } else { I.Add(i + 1); I.Add(i); I.Add(cI); }
                    }
                }
            }
            Add(P, N, I, U, flat);
            return this;
        }

        public CarMesh Cone(float r, float h, int seg, bool flat = false) => Cylinder(0, r, h, seg, flat);

        /// <summary>SphereGeometry (UV sphere), radius r, then scaled by s.</summary>
        public CarMesh Sphere(float r, int wSeg, int hSeg, Vector3 s, bool flat = false)
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var I = new List<int>();
            var grid = new int[hSeg + 1, wSeg + 1];
            for (int iy = 0; iy <= hSeg; iy++)
            {
                float vv = iy / (float)hSeg;
                for (int ix = 0; ix <= wSeg; ix++)
                {
                    float u = ix / (float)wSeg;
                    var p = new Vector3(-r * Mathf.Cos(u * Mathf.PI * 2) * Mathf.Sin(vv * Mathf.PI), r * Mathf.Cos(vv * Mathf.PI), r * Mathf.Sin(u * Mathf.PI * 2) * Mathf.Sin(vv * Mathf.PI));
                    grid[iy, ix] = P.Count;
                    P.Add(Vector3.Scale(p, s));
                    var nn = new Vector3(p.x / (s.x * s.x), p.y / (s.y * s.y), p.z / (s.z * s.z));
                    N.Add(nn.sqrMagnitude > 0 ? nn.normalized : Vector3.up);
                }
            }
            for (int iy = 0; iy < hSeg; iy++)
                for (int ix = 0; ix < wSeg; ix++)
                {
                    int a = grid[iy, ix + 1], b = grid[iy, ix], cc = grid[iy + 1, ix], d = grid[iy + 1, ix + 1];
                    if (iy != 0) { I.Add(a); I.Add(b); I.Add(d); }
                    if (iy != hSeg - 1) { I.Add(b); I.Add(cc); I.Add(d); }
                }
            Add(P, N, I, null, flat);
            return this;
        }

        static readonly Vector3[] IcoV;
        static readonly int[] IcoF = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        static CarMesh()
        {
            float tt = (1 + Mathf.Sqrt(5)) / 2;
            IcoV = new[] { new Vector3(-1, tt, 0), new Vector3(1, tt, 0), new Vector3(-1, -tt, 0), new Vector3(1, -tt, 0), new Vector3(0, -1, tt), new Vector3(0, 1, tt), new Vector3(0, -1, -tt), new Vector3(0, 1, -tt), new Vector3(tt, 0, -1), new Vector3(tt, 0, 1), new Vector3(-tt, 0, -1), new Vector3(-tt, 0, 1) };
        }

        /// <summary>IcosahedronGeometry(r, detail) as flat facets, scaled by s, optionally with a lumpy jitter
        /// (shared corners move together, like the web's jitterGeo).</summary>
        public CarMesh Ico(float r, int detail, Vector3 s, float jitter = 0, Func<double> R = null)
        {
            var tris = new List<Vector3>();
            int div = detail + 1;
            for (int f = 0; f < IcoF.Length; f += 3)
            {
                Vector3 a = IcoV[IcoF[f]].normalized, b = IcoV[IcoF[f + 1]].normalized, cc = IcoV[IcoF[f + 2]].normalized;
                var rows = new List<Vector3[]>();
                for (int i = 0; i <= div; i++)
                {
                    var aj = Vector3.Lerp(a, cc, i / (float)div); var bj = Vector3.Lerp(b, cc, i / (float)div);
                    int cols = div - i; var row = new Vector3[cols + 1];
                    for (int j = 0; j <= cols; j++) row[j] = j == 0 && i == div ? aj : Vector3.Lerp(aj, bj, cols == 0 ? 0 : j / (float)cols);
                    rows.Add(row);
                }
                for (int i = 0; i < div; i++)
                    for (int j = 0; j < 2 * (div - i) - 1; j++)
                    {
                        int k = j / 2;
                        if (j % 2 == 0) { tris.Add(rows[i][k + 1]); tris.Add(rows[i + 1][k]); tris.Add(rows[i][k]); }
                        else { tris.Add(rows[i][k + 1]); tris.Add(rows[i + 1][k + 1]); tris.Add(rows[i + 1][k]); }
                    }
            }
            var moved = new Dictionary<Vector3Int, Vector3>();
            Vector3 J(Vector3 p)
            {
                p = Vector3.Scale(p.normalized * r, s);
                if (jitter <= 0 || R == null) return p;
                var key = new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
                if (!moved.TryGetValue(key, out var d)) moved[key] = d = new Vector3((float)(R() - 0.5) * jitter, (float)(R() - 0.5) * jitter, (float)(R() - 0.5) * jitter);
                return p + d;
            }
            for (int i = 0; i < tris.Count; i += 3) Tri(J(tris[i]), J(tris[i + 1]), J(tris[i + 2]));
            return this;
        }

        /// <summary>TorusGeometry: ring of radius R in the XY plane, tube radius r, swept over arc radians.</summary>
        public CarMesh Torus(float Rr, float r, int radialSeg, int tubularSeg, float arc = Mathf.PI * 2, bool flat = false)
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var I = new List<int>();
            for (int j = 0; j <= radialSeg; j++)
                for (int i = 0; i <= tubularSeg; i++)
                {
                    float u = i / (float)tubularSeg * arc, vv = j / (float)radialSeg * Mathf.PI * 2;
                    var p = new Vector3((Rr + r * Mathf.Cos(vv)) * Mathf.Cos(u), (Rr + r * Mathf.Cos(vv)) * Mathf.Sin(u), r * Mathf.Sin(vv));
                    var centre = new Vector3(Rr * Mathf.Cos(u), Rr * Mathf.Sin(u), 0);
                    P.Add(p); N.Add((p - centre).normalized);
                }
            for (int j = 1; j <= radialSeg; j++)
                for (int i = 1; i <= tubularSeg; i++)
                {
                    int a = (tubularSeg + 1) * j + i - 1, b = (tubularSeg + 1) * (j - 1) + i - 1, cc = (tubularSeg + 1) * (j - 1) + i, d = (tubularSeg + 1) * j + i;
                    I.Add(a); I.Add(b); I.Add(d); I.Add(b); I.Add(cc); I.Add(d);
                }
            Add(P, N, I, null, flat);
            return this;
        }

        public CarMesh Box(float w, float h, float d)
        {
            float x = w / 2, y = h / 2, z = d / 2;
            void F(Vector3 a, Vector3 b, Vector3 cc, Vector3 e)
            {
                Vector3 nn = Vector3.Cross(b - a, cc - a).normalized;
                Add(new[] { a, b, cc, e }, new[] { nn, nn, nn, nn }, new[] { 0, 1, 2, 0, 2, 3 }, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            }
            // Each face wound so its normal points out (Cross(b-a, c-a)).
            F(new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(x, -y, z));      // +x
            F(new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(-x, y, -z), new Vector3(-x, -y, -z));  // -x
            F(new Vector3(-x, y, -z), new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z));      // +y
            F(new Vector3(-x, -y, z), new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, -y, z));  // -y
            F(new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(-x, y, z), new Vector3(-x, -y, z));      // +z
            F(new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, -y, -z));  // -z
            return this;
        }

        /// <summary>PlaneGeometry: w by h in XY, facing +z, with 0..1 UVs.</summary>
        public CarMesh Plane(float w, float h, bool twoSided = false)
        {
            var P = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) };
            var U = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            Vector3 nn = Vector3.Cross(P[1] - P[0], P[2] - P[0]).normalized;
            Add(P, new[] { nn, nn, nn, nn }, new[] { 0, 1, 2, 0, 2, 3 }, U);
            if (twoSided) Add(P, new[] { -nn, -nn, -nn, -nn }, new[] { 0, 2, 1, 0, 3, 2 }, U);
            return this;
        }

        /// <summary>CircleGeometry: a disc of radius r in XY facing +z, UVs 0..1 across it.</summary>
        public CarMesh Disc(float r, int seg, bool twoSided = false)
        {
            var P = new List<Vector3> { Vector3.zero }; var U = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var I = new List<int>();
            for (int s = 0; s <= seg; s++) { float a = s / (float)seg * Mathf.PI * 2; P.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); U.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f)); }
            for (int s = 1; s <= seg; s++) { I.Add(s); I.Add(s + 1); I.Add(0); }
            Vector3 nn = Vector3.Cross(P[1] - P[0], P[2] - P[0]).normalized;
            if (Vector3.Dot(nn, Vector3.forward) < 0) { for (int i = 0; i < I.Count; i += 3) (I[i], I[i + 1]) = (I[i + 1], I[i]); }
            var N = new List<Vector3>(); foreach (var _ in P) N.Add(Vector3.forward);
            Add(P, N, I, U);
            if (twoSided)
            {
                var I2 = new List<int>(); for (int i = 0; i < I.Count; i += 3) { I2.Add(I[i]); I2.Add(I[i + 2]); I2.Add(I[i + 1]); }
                var N2 = new List<Vector3>(); foreach (var _ in P) N2.Add(Vector3.back);
                Add(P, N2, I2, U);
            }
            return this;
        }

        /// <summary>A capsule lying along X (three's CapsuleGeometry rotated a quarter turn about Z).</summary>
        /// <summary>A flat ring facing +Z, like Disc with a hole in it.</summary>
        public CarMesh Ring(float inner, float outer, int seg)
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var I = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                P.Add(d * inner); P.Add(d * outer); N.Add(Vector3.forward); N.Add(Vector3.forward);
            }
            bool turn = Vector3.Dot(Vector3.Cross(P[1] - P[0], P[3] - P[0]), Vector3.forward) < 0;
            for (int s = 0; s < seg; s++)
            {
                int a = s * 2, b = a + 1, c = a + 3, d = a + 2;
                if (turn) (b, d) = (d, b);
                I.Add(a); I.Add(b); I.Add(c); I.Add(a); I.Add(c); I.Add(d);
            }
            Add(P, N, I);
            return this;
        }

        public CarMesh CapsuleX(float r, float len, int seg = 8)
        {
            var keep = M;
            M = keep * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90));
            Cylinder(r, r, len, seg, false, 1, false);
            M = keep * Matrix4x4.TRS(new Vector3(len / 2, 0, 0), Quaternion.identity, Vector3.one); Sphere(r, seg, 6, Vector3.one);
            M = keep * Matrix4x4.TRS(new Vector3(-len / 2, 0, 0), Quaternion.identity, Vector3.one); Sphere(r, seg, 6, Vector3.one);
            M = keep;
            return this;
        }

        public void Append(CarMesh o)
        {
            int b = v.Count;
            v.AddRange(o.v); n.AddRange(o.n); c.AddRange(o.c); uv.AddRange(o.uv); uv2.AddRange(o.uv2);
            foreach (var i in o.t) t.Add(b + i);
        }

        public Mesh ToMesh(string name = "Braes mesh", bool keepUv2 = false)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv);
            if (keepUv2) m.SetUVs(1, uv2);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public GameObject Make(Transform parent, string name, Material mat, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
