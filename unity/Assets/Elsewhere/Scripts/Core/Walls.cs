using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>An opening in a wall: from a0 to a1 along the wall, y0 (sill) to y1 (top, or apex if pointed).</summary>
    public struct Hole
    {
        public float a0, a1, y0, y1;
        public bool pointed;
        public bool glazed;

        public Hole(float a0, float a1, float y0, float y1, bool pointed = true, bool glazed = false)
        {
            this.a0 = Mathf.Min(a0, a1); this.a1 = Mathf.Max(a0, a1);
            this.y0 = y0; this.y1 = y1; this.pointed = pointed; this.glazed = glazed;
        }
    }

    /// <summary>
    /// Solid walls with doorways and windows cut through them. A pointed hole gets a real
    /// pointed (gothic) top, built from two triangular spandrels. Walls are solid all the way
    /// through, so a MeshCollider on them blocks you everywhere except the holes.
    /// </summary>
    public static class Walls
    {
        /// <summary>Wall running along x, occupying z0..z1.</summary>
        public static void AlongX(MeshBuilder mb, float x0, float x1, float z0, float z1, float y0, float y1, MeshBuilder glass = null, params Hole[] holes)
            => Run(mb, glass, x0, x1, z0, z1, y0, y1, holes, true);

        /// <summary>Wall running along z, occupying x0..x1.</summary>
        public static void AlongZ(MeshBuilder mb, float z0, float z1, float x0, float x1, float y0, float y1, MeshBuilder glass = null, params Hole[] holes)
            => Run(mb, glass, z0, z1, x0, x1, y0, y1, holes, false);

        static void Box(MeshBuilder mb, bool alongX, float a0, float a1, float t0, float t1, float y0, float y1)
        {
            if (a1 - a0 < 1e-3f || y1 - y0 < 1e-3f) return;
            if (alongX) mb.Slab(a0, a1, t0, t1, y0, y1); else mb.Slab(t0, t1, a0, a1, y0, y1);
        }

        static void Poly(MeshBuilder mb, bool alongX, IList<Vector2> pts, float t0, float t1)
        {
            if (alongX) mb.ExtrudeZ(pts, t0, t1); else mb.ExtrudeX(pts, t0, t1);
        }

        static void Run(MeshBuilder mb, MeshBuilder glass, float a0, float a1, float t0, float t1, float y0, float y1, Hole[] holes, bool alongX)
        {
            if (a1 < a0) (a0, a1) = (a1, a0);
            if (t1 < t0) (t0, t1) = (t1, t0);
            var list = new List<Hole>(holes ?? new Hole[0]);
            list.Sort((p, q) => p.a0.CompareTo(q.a0));
            float cur = a0;
            foreach (var hole in list)
            {
                float h0 = Mathf.Max(hole.a0, a0), h1 = Mathf.Min(hole.a1, a1);
                if (h1 <= h0) continue;
                Box(mb, alongX, cur, h0, t0, t1, y0, y1);
                float sill = Mathf.Max(hole.y0, y0);
                Box(mb, alongX, h0, h1, t0, t1, y0, sill);
                float w = h1 - h0, mid = (h0 + h1) * 0.5f;
                float apex = Mathf.Min(hole.y1, y1);
                if (hole.pointed)
                {
                    float spring = Mathf.Max(sill + 0.05f, apex - w * 0.55f);
                    Box(mb, alongX, h0, h1, t0, t1, apex, y1);
                    Poly(mb, alongX, new[] { new Vector2(h0, spring), new Vector2(mid, apex), new Vector2(h0, apex) }, t0, t1);
                    Poly(mb, alongX, new[] { new Vector2(h1, spring), new Vector2(h1, apex), new Vector2(mid, apex) }, t0, t1);
                    if (hole.glazed && glass != null)
                    {
                        float m0 = (t0 + t1) * 0.5f - 0.04f, m1 = m0 + 0.08f;
                        Box(glass, alongX, h0, h1, m0, m1, sill, spring);
                        Poly(glass, alongX, new[] { new Vector2(h0, spring), new Vector2(h1, spring), new Vector2(mid, apex) }, m0, m1);
                    }
                }
                else
                {
                    Box(mb, alongX, h0, h1, t0, t1, apex, y1);
                    if (hole.glazed && glass != null)
                    {
                        float m0 = (t0 + t1) * 0.5f - 0.04f, m1 = m0 + 0.08f;
                        Box(glass, alongX, h0, h1, m0, m1, sill, apex);
                    }
                }
                cur = h1;
            }
            Box(mb, alongX, cur, a1, t0, t1, y0, y1);
        }

        /// <summary>Battlement teeth (merlons) along a line, on top of a wall at height y.</summary>
        public static void Merlons(MeshBuilder mb, Vector3 from, Vector3 to, float y, float thick, float tall = 1.0f, float width = 0.9f, float gap = 0.7f)
        {
            Vector3 d = to - from; d.y = 0;
            float len = d.magnitude;
            if (len < 0.1f) return;
            Vector3 f = d / len;
            int n = Mathf.Max(1, Mathf.FloorToInt((len + gap) / (width + gap)));
            float used = n * width + (n - 1) * gap, start = (len - used) * 0.5f;
            for (int k = 0; k < n; k++)
            {
                float s = start + k * (width + gap);
                Vector3 a = from + f * s, b = from + f * (s + width);
                a.y = y; b.y = y;
                Vector3 side = new Vector3(-f.z, 0, f.x) * (thick * 0.5f);
                mb.PrismBetween(new[] { a - side, b - side, b + side, a + side },
                                new[] { a - side + Vector3.up * tall, b - side + Vector3.up * tall, b + side + Vector3.up * tall, a + side + Vector3.up * tall });
            }
        }

        /// <summary>Round battlement teeth on top of a tower.</summary>
        public static void RingMerlons(MeshBuilder mb, Vector3 centre, float rOut, float rIn, float y, int count = 10, float tall = 1.0f)
        {
            for (int k = 0; k < count; k++)
            {
                float a0 = k * Mathf.PI * 2f / count, a1 = a0 + Mathf.PI * 2f / count * 0.55f;
                mb.Wedge(new Vector3(centre.x, y, centre.z), rIn, rOut, a0, a1, 0f, tall);
            }
        }
    }
}
