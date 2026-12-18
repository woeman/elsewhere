using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere
{
    /// <summary>
    /// Builds flat-shaded low-poly meshes from triangles. Every triangle gets its own three
    /// vertices, so RecalculateNormals gives hard facets (the low-poly look, never voxels).
    /// Unity's front face is the one whose normal is Cross(b - a, c - a).
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<int> tris = new List<int>();
        readonly List<Vector2> uvs = new List<Vector2>();

        /// <summary>
        /// When true, every point given to this builder is in the island file's own (three.js)
        /// coordinates, where north is -z. ToMesh flips z so north becomes Unity's +z, and
        /// reverses each triangle so the faces still point outwards.
        /// </summary>
        public bool ThreeCoords;

        /// <summary>UV given to the next triangles (used by the terrain to pick one colour per facet).</summary>
        public Vector2 CurrentUV;

        public int TriangleCount => tris.Count / 3;
        public bool IsEmpty => tris.Count == 0;

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f) return; // skip slivers
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            uvs.Add(CurrentUV); uvs.Add(CurrentUV); uvs.Add(CurrentUV);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Adds a triangle facing away from <paramref name="inside"/>.</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f) Tri(a, c, b); else Tri(a, b, c);
        }

        /// <summary>Quad a-b-c-d in order round its edge, facing away from <paramref name="inside"/>.</summary>
        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            TriOut(a, b, c, inside);
            TriOut(a, c, d, inside);
        }

        /// <summary>
        /// Lathe: profile points are (radius, height), listed from the bottom to the top.
        /// A profile that starts and ends on the axis makes a closed solid.
        /// </summary>
        public void Lathe(Vector3 pos, Quaternion rot, Vector3 scale, IList<Vector2> profile, int segments, float startAngle = 0f)
        {
            for (int i = 0; i < profile.Count - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    float t0 = startAngle + j * Mathf.PI * 2f / segments;
                    float t1 = startAngle + (j + 1) * Mathf.PI * 2f / segments;
                    Vector3 a = LP(pos, rot, scale, profile[i], t0);
                    Vector3 b = LP(pos, rot, scale, profile[i], t1);
                    Vector3 c = LP(pos, rot, scale, profile[i + 1], t0);
                    Vector3 d = LP(pos, rot, scale, profile[i + 1], t1);
                    Tri(a, c, d);
                    Tri(a, d, b);
                }
            }
        }

        static Vector3 LP(Vector3 pos, Quaternion rot, Vector3 scale, Vector2 p, float t)
        {
            var local = new Vector3(p.x * Mathf.Cos(t) * scale.x, p.y * scale.y, p.x * Mathf.Sin(t) * scale.z);
            return pos + rot * local;
        }

        public void Lathe(Vector3 pos, IList<Vector2> profile, int segments, float startAngle = 0f)
            => Lathe(pos, Quaternion.identity, Vector3.one, profile, segments, startAngle);

        public void Cylinder(Vector3 basePos, float r, float h, int seg = 8)
            => Lathe(basePos, new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, h), new Vector2(0, h) }, seg);

        public void Tapered(Vector3 basePos, float r0, float r1, float h, int seg = 8)
            => Lathe(basePos, new[] { new Vector2(0, 0), new Vector2(r0, 0), new Vector2(r1, h), new Vector2(0, h) }, seg);

        public void Cone(Vector3 basePos, float r, float h, int seg = 8)
            => Lathe(basePos, new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(0, h) }, seg);

        public void Sphere(Vector3 centre, Vector3 radii, int seg = 7, int rings = 5)
        {
            var prof = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float phi = Mathf.PI * i / rings;
                prof[i] = new Vector2(Mathf.Sin(phi), -Mathf.Cos(phi));
            }
            Lathe(centre, Quaternion.identity, radii, prof, seg);
        }

        public void Sphere(Vector3 centre, float r, int seg = 7, int rings = 5) => Sphere(centre, Vector3.one * r, seg, rings);

        /// <summary>Hollow ring wall (a tube): outer radius, inner radius, height.</summary>
        public void Ring(Vector3 basePos, float rOut, float rIn, float h, int seg = 12)
            => Lathe(basePos, new[] { new Vector2(rOut, 0), new Vector2(rOut, h), new Vector2(rIn, h), new Vector2(rIn, 0), new Vector2(rOut, 0) }, seg);

        /// <summary>Convex prism: polygon in world x/z, from y0 to y1.</summary>
        public void Prism(IList<Vector2> polyXZ, float y0, float y1)
        {
            int n = polyXZ.Count;
            Vector2 c2 = Vector2.zero;
            foreach (var p in polyXZ) c2 += p;
            c2 /= n;
            var inside = new Vector3(c2.x, (y0 + y1) * 0.5f, c2.y);
            for (int k = 0; k < n; k++)
            {
                Vector2 p = polyXZ[k], q = polyXZ[(k + 1) % n];
                QuadOut(new Vector3(p.x, y0, p.y), new Vector3(q.x, y0, q.y), new Vector3(q.x, y1, q.y), new Vector3(p.x, y1, p.y), inside);
            }
            for (int k = 1; k < n - 1; k++)
            {
                Vector2 a = polyXZ[0], b = polyXZ[k], c = polyXZ[k + 1];
                TriOut(new Vector3(a.x, y1, a.y), new Vector3(b.x, y1, b.y), new Vector3(c.x, y1, c.y), inside);
                TriOut(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(c.x, y0, c.y), inside);
            }
        }

        /// <summary>Axis-aligned slab in world coordinates (planks, walls, floors).</summary>
        public void Slab(float x0, float x1, float z0, float z1, float y0, float y1)
        {
            if (x1 < x0) (x0, x1) = (x1, x0);
            if (z1 < z0) (z0, z1) = (z1, z0);
            Prism(new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) }, y0, y1);
        }

        /// <summary>Oriented beam from a to b with a width and thickness (planks, ropes, ribs, posts).</summary>
        public void Beam(Vector3 a, Vector3 b, float width, float thick, Vector3? upHint = null)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            Vector3 f = dir / len;
            Vector3 up = upHint ?? Vector3.up;
            if (Mathf.Abs(Vector3.Dot(f, up.normalized)) > 0.98f) up = Vector3.forward;
            Vector3 r = Vector3.Cross(up, f).normalized * (width * 0.5f);
            Vector3 u = Vector3.Cross(f, r).normalized * (thick * 0.5f);
            Vector3 inside = (a + b) * 0.5f;
            Vector3[] p = { a - r - u, a + r - u, a + r + u, a - r + u };
            Vector3[] q = { b - r - u, b + r - u, b + r + u, b - r + u };
            for (int k = 0; k < 4; k++)
                QuadOut(p[k], p[(k + 1) % 4], q[(k + 1) % 4], q[k], inside);
            QuadOut(p[0], p[1], p[2], p[3], inside);
            QuadOut(q[0], q[1], q[2], q[3], inside);
        }

        /// <summary>Wedge step of a spiral stair: ring sector between two angles.</summary>
        public void Wedge(Vector3 centre, float rIn, float rOut, float a0, float a1, float y0, float y1)
        {
            Vector2 P(float r, float a) => new Vector2(centre.x + r * Mathf.Cos(a), centre.z + r * Mathf.Sin(a));
            Prism(new[] { P(rIn, a0), P(rOut, a0), P(rOut, a1), P(rIn, a1) }, centre.y + y0, centre.y + y1);
        }

        /// <summary>Triangular gable roof. Ridge runs along x when ridgeAlongX, otherwise along z.</summary>
        public void GableRoof(float x0, float x1, float z0, float z1, float yBase, float height, float overhang, bool ridgeAlongX)
        {
            if (x1 < x0) (x0, x1) = (x1, x0);
            if (z1 < z0) (z0, z1) = (z1, z0);
            x0 -= overhang; x1 += overhang; z0 -= overhang; z1 += overhang;
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, yT = yBase + height;
            var inside = new Vector3(cx, yBase + height * 0.3f, cz);
            var b00 = new Vector3(x0, yBase, z0); var b10 = new Vector3(x1, yBase, z0);
            var b11 = new Vector3(x1, yBase, z1); var b01 = new Vector3(x0, yBase, z1);
            QuadOut(b00, b10, b11, b01, inside);
            if (ridgeAlongX)
            {
                var r0 = new Vector3(x0, yT, cz); var r1 = new Vector3(x1, yT, cz);
                QuadOut(b00, b10, r1, r0, inside);
                QuadOut(b01, b11, r1, r0, inside);
                TriOut(b00, b01, r0, inside);
                TriOut(b10, b11, r1, inside);
            }
            else
            {
                var r0 = new Vector3(cx, yT, z0); var r1 = new Vector3(cx, yT, z1);
                QuadOut(b00, b01, r1, r0, inside);
                QuadOut(b10, b11, r1, r0, inside);
                TriOut(b00, b10, r0, inside);
                TriOut(b01, b11, r1, inside);
            }
        }

        /// <summary>Jagged low-poly rock: a lumpy, stretched sphere with seeded random radii.</summary>
        public void Rock(Vector3 centre, Vector3 size, int seed, float jag = 0.35f, int seg = 6, int rings = 4)
        {
            var rnd = new System.Random(seed);
            var pts = new Vector3[rings + 1, seg];
            float twist = (float)rnd.NextDouble() * 6.28f;
            float topK = 1f + jag * (float)rnd.NextDouble();
            for (int i = 0; i <= rings; i++)
            {
                float phi = Mathf.PI * i / rings;
                for (int j = 0; j < seg; j++)
                {
                    float th = twist + j * Mathf.PI * 2f / seg + (i % 2) * Mathf.PI / seg;
                    float k = (i == 0 || i == rings) ? 1f : 1f - jag + 2f * jag * (float)rnd.NextDouble();
                    pts[i, j] = centre + new Vector3(Mathf.Sin(phi) * Mathf.Cos(th) * size.x * k, -Mathf.Cos(phi) * size.y * (i == rings ? topK : 1f), Mathf.Sin(phi) * Mathf.Sin(th) * size.z * k);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    Vector3 a = pts[i, j], b = pts[i, (j + 1) % seg], c = pts[i + 1, j], d = pts[i + 1, (j + 1) % seg];
                    TriOut(a, c, d, centre);
                    TriOut(a, d, b, centre);
                }
        }

        /// <summary>Two-sided thin triangle (cobwebs, banners): one face each way.</summary>
        public void TriBoth(Vector3 a, Vector3 b, Vector3 c)
        {
            Tri(a, b, c);
            Tri(a, c, b);
        }

        /// <summary>Convex solid between two matching rings of points (same count, same order).</summary>
        public void PrismBetween(IList<Vector3> ringA, IList<Vector3> ringB)
        {
            int n = ringA.Count;
            Vector3 inside = Vector3.zero;
            for (int k = 0; k < n; k++) inside += ringA[k] + ringB[k];
            inside /= 2 * n;
            for (int k = 0; k < n; k++)
                QuadOut(ringA[k], ringA[(k + 1) % n], ringB[(k + 1) % n], ringB[k], inside);
            for (int k = 1; k < n - 1; k++)
            {
                TriOut(ringA[0], ringA[k], ringA[k + 1], inside);
                TriOut(ringB[0], ringB[k], ringB[k + 1], inside);
            }
        }

        /// <summary>Convex outline in the x-y plane, pushed through from z0 to z1 (walls along x).</summary>
        public void ExtrudeZ(IList<Vector2> polyXY, float z0, float z1)
        {
            var a = new Vector3[polyXY.Count]; var b = new Vector3[polyXY.Count];
            for (int k = 0; k < polyXY.Count; k++)
            {
                a[k] = new Vector3(polyXY[k].x, polyXY[k].y, z0);
                b[k] = new Vector3(polyXY[k].x, polyXY[k].y, z1);
            }
            PrismBetween(a, b);
        }

        /// <summary>Convex outline in the z-y plane (x = z, y = height), pushed through from x0 to x1 (walls along z).</summary>
        public void ExtrudeX(IList<Vector2> polyZY, float x0, float x1)
        {
            var a = new Vector3[polyZY.Count]; var b = new Vector3[polyZY.Count];
            for (int k = 0; k < polyZY.Count; k++)
            {
                a[k] = new Vector3(x0, polyZY[k].y, polyZY[k].x);
                b[k] = new Vector3(x1, polyZY[k].y, polyZY[k].x);
            }
            PrismBetween(a, b);
        }

        /// <summary>Ring tube (torus) round the local y axis, centred on <paramref name="centre"/>.</summary>
        public void Torus(Vector3 centre, float R, float r, int segR = 16, int segr = 5)
        {
            for (int i = 0; i < segR; i++)
            {
                float t0 = i * Mathf.PI * 2f / segR, t1 = (i + 1) * Mathf.PI * 2f / segR;
                Vector3 c0 = centre + new Vector3(Mathf.Cos(t0), 0, Mathf.Sin(t0)) * R;
                Vector3 c1 = centre + new Vector3(Mathf.Cos(t1), 0, Mathf.Sin(t1)) * R;
                for (int j = 0; j < segr; j++)
                {
                    float p0 = j * Mathf.PI * 2f / segr, p1 = (j + 1) * Mathf.PI * 2f / segr;
                    Vector3 P(float t, float p) => centre + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * (R + r * Mathf.Cos(p)) + Vector3.up * (r * Mathf.Sin(p));
                    Vector3 a = P(t0, p0), b = P(t1, p0), c = P(t1, p1), d = P(t0, p1);
                    Vector3 inside = (c0 + c1) * 0.5f;
                    QuadOut(a, b, c, d, inside);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            if (ThreeCoords)
            {
                for (int i = 0; i < verts.Count; i++) { var v = verts[i]; v.z = -v.z; verts[i] = v; }
                for (int i = 0; i < tris.Count; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
                ThreeCoords = false; // the points are now in Unity's coordinates
            }
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
