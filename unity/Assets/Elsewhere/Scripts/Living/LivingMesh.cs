using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Living
{
    /// <summary>
    /// Turns a creature's shape list into one smooth-shaded mesh. Every vertex carries its colour, its own light,
    /// the hinge it turns on and how far it bends, for LivingCrowd.shader to move. preview/living-worlds/world.js does the same.
    /// </summary>
    public class LivingMesh
    {
        readonly List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<Vector4> joints = new List<Vector4>();
        readonly List<Vector2> waves = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        Vector3 at; Vector4 joint; float wave, lead; Color col;

        public static Mesh Make(string name, object parts)
        {
            var b = new LivingMesh();
            foreach (var p in Json.List(parts)) b.Part(p);
            var m = new Mesh { name = name };
            if (b.verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(b.verts); m.SetNormals(b.norms); m.SetColors(b.cols); m.SetUVs(0, b.joints); m.SetUVs(1, b.waves);
            m.SetTriangles(b.tris, 0);
            m.RecalculateBounds();
            return m;
        }

        void Part(object p)
        {
            var a = Json.List(Json.Get(p, "at"));
            at = new Vector3(Json.Num(a[0]), Json.Num(a[1]), Json.Num(a[2]));
            int j = Json.Text(p, "j") switch { "wingL" => 1, "wingR" => 2, "legA" => 3, "legB" => 4, "bell" => 5, _ => 0 };
            joint = new Vector4(at.x, at.y, at.z, j);
            wave = Json.Num(p, "w"); lead = Json.Num(p, "lead");
            col = ColorUtility.TryParseHtmlString(Json.Text(p, "m"), out var c) ? c.linear : Color.magenta;
            col.a = Json.Num(p, "glow");
            foreach (var o in Json.List(Json.Get(p, "s")))
            {
                var s = Json.List(o);
                float F(int k) => k < s.Count ? Json.Num(s[k]) : 0f;
                switch ((string)s[0])
                {
                    case "e": Ellipsoid(new Vector3(F(1), F(2), F(3)), new Vector3(F(4), F(5), F(6)), Quaternion.Euler(F(7), 0f, 0f)); break;
                    case "c": Cone(new Vector3(F(1), F(2), F(3)), F(4), F(5), Quaternion.Euler(F(6), F(7), 0f)); break;
                    case "f":
                    {
                        var pts = new Vector3[s.Count - 1];
                        for (int k = 0; k < pts.Length; k++) { var q = Json.List(s[k + 1]); pts[k] = new Vector3(Json.Num(q[0]), Json.Num(q[1]), Json.Num(q[2])); }
                        Fan(pts);
                        break;
                    }
                }
            }
        }

        int Add(Vector3 p, Vector3 n)
        {
            verts.Add(at + p); norms.Add(n); cols.Add(col); joints.Add(joint); waves.Add(new Vector2(wave, lead));
            return verts.Count - 1;
        }

        void Ellipsoid(Vector3 c, Vector3 r, Quaternion q)
        {
            float big = Mathf.Max(r.x, r.y, r.z);
            int seg = big > .25f ? 16 : big > .06f ? 11 : 6, rings = big > .25f ? 10 : big > .06f ? 7 : 4, first = verts.Count;
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= seg; j++)
                {
                    float a = Mathf.PI * i / rings, t = Mathf.PI * 2f * j / seg;
                    var u = new Vector3(Mathf.Sin(a) * Mathf.Cos(t), -Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(t));
                    Add(c + q * Vector3.Scale(u, r), q * new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized);
                }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = first + i * (seg + 1) + j, b = a + 1, d = a + seg + 1, e = d + 1;
                    if (i > 0) { tris.Add(a); tris.Add(e); tris.Add(b); }
                    if (i < rings - 1) { tris.Add(a); tris.Add(d); tris.Add(e); }
                }
        }

        void Cone(Vector3 c, float r, float h, Quaternion q)
        {
            const int seg = 7;
            for (int j = 0; j < seg; j++)
            {
                float t0 = Mathf.PI * 2f * j / seg, t1 = Mathf.PI * 2f * (j + 1) / seg, tm = (t0 + t1) / 2f;
                Vector3 N(float t) => q * new Vector3(Mathf.Cos(t) * h, r, Mathf.Sin(t) * h).normalized;
                int a = Add(c + q * new Vector3(Mathf.Cos(t0) * r, 0f, Mathf.Sin(t0) * r), N(t0)), b = Add(c + q * new Vector3(Mathf.Cos(t1) * r, 0f, Mathf.Sin(t1) * r), N(t1));
                int top = Add(c + q * new Vector3(0f, h, 0f), N(tm));
                tris.Add(a); tris.Add(top); tris.Add(b);
            }
        }

        /// <summary>A thin blade seen from both sides.</summary>
        void Fan(Vector3[] p)
        {
            Vector3 n = Vector3.zero;
            for (int k = 1; k < p.Length - 1; k++) n += Vector3.Cross(p[k] - p[0], p[k + 1] - p[0]);
            n = n.normalized;
            for (int side = 0; side < 2; side++)
            {
                int first = verts.Count;
                foreach (var v in p) Add(v, side == 0 ? n : -n);
                for (int k = 1; k < p.Length - 1; k++)
                {
                    tris.Add(first); tris.Add(first + (side == 0 ? k : k + 1)); tris.Add(first + (side == 0 ? k + 1 : k));
                }
            }
        }
    }
}
