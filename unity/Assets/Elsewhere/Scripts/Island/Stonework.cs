using System;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Dressed-stone pieces shared by the island and the castle: arched bridges with parapets, drystone walls,
    /// gate piers. Low-poly, chunky, slightly irregular so it reads as hand-laid stone, never as blocks.
    /// Everything is solid (MeshCollider) through the Kit, in the island file's coordinates.
    /// </summary>
    public static class Stonework
    {
        /// <summary>
        /// A single-span stone arch bridge. deck(t) is the walking line from one bank (t 0) to the other (t 1);
        /// across is the horizontal unit vector across the deck. The arch ring shows on both faces, the deck is
        /// paved, and a parapet with a coping runs along each side.
        /// </summary>
        public static void ArchBridge(Kit k, string stone, string paving, Func<float, Vector3> deck, Vector3 across,
            float half, int n, float archDepth, float crown = 0.4f, float parapet = 0.75f)
        {
            float Thick(float t) => crown + Mathf.Pow(1f - Mathf.Sin(Mathf.PI * t), 1.6f) * archDepth;
            var body = k.S(stone);
            var pave = k.S(paving);
            var rim = k.S(stone);
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                Vector3 a = deck(t0), b = deck(t1);
                // Body of the bridge, down to the arch's underside.
                body.PrismBetween(
                    new[] { a - across * half + Vector3.down * Thick(t0), a + across * half + Vector3.down * Thick(t0), a + across * half + Vector3.down * 0.12f, a - across * half + Vector3.down * 0.12f },
                    new[] { b - across * half + Vector3.down * Thick(t1), b + across * half + Vector3.down * Thick(t1), b + across * half + Vector3.down * 0.12f, b - across * half + Vector3.down * 0.12f });
                // Paving on top, one slab per step with a hairline gap so it reads as laid stones.
                pave.PrismBetween(
                    new[] { Vector3.Lerp(a, b, 0.03f) - across * (half - 0.25f) + Vector3.down * 0.12f, Vector3.Lerp(a, b, 0.03f) + across * (half - 0.25f) + Vector3.down * 0.12f, Vector3.Lerp(a, b, 0.03f) + across * (half - 0.25f), Vector3.Lerp(a, b, 0.03f) - across * (half - 0.25f) },
                    new[] { Vector3.Lerp(a, b, 0.97f) - across * (half - 0.25f) + Vector3.down * 0.12f, Vector3.Lerp(a, b, 0.97f) + across * (half - 0.25f) + Vector3.down * 0.12f, Vector3.Lerp(a, b, 0.97f) + across * (half - 0.25f), Vector3.Lerp(a, b, 0.97f) - across * (half - 0.25f) });
                foreach (float s in new[] { -1f, 1f })
                {
                    // Parapet wall and its overhanging coping.
                    Vector3 o0 = across * s * half, i0 = across * s * (half - 0.25f);
                    body.PrismBetween(
                        new[] { a + i0, a + o0, a + o0 + Vector3.up * parapet, a + i0 + Vector3.up * parapet },
                        new[] { b + i0, b + o0, b + o0 + Vector3.up * parapet, b + i0 + Vector3.up * parapet });
                    Vector3 c0 = across * s * (half + 0.06f), c1 = across * s * (half - 0.31f), up = Vector3.up * parapet;
                    rim.PrismBetween(
                        new[] { a + c1 + up, a + c0 + up, a + c0 + up + Vector3.up * 0.12f, a + c1 + up + Vector3.up * 0.12f },
                        new[] { b + c1 + up, b + c0 + up, b + c0 + up + Vector3.up * 0.12f, b + c1 + up + Vector3.up * 0.12f });
                    // The arch ring: voussoirs standing proud of each face.
                    if (i > 0 && i < n)
                    {
                        float yi = Thick(t0);
                        var face = a + across * s * (half + 0.04f) + Vector3.down * yi;
                        var dirAlong = (b - a).normalized;
                        rim.Beam(face, face + Vector3.up * 0.55f, 0.14f, 0.38f, dirAlong);
                    }
                }
            }
            // Piers at each end: squat newels with a cap.
            foreach (float t in new[] { 0f, 1f })
            {
                var c = deck(t);
                foreach (float s in new[] { -1f, 1f })
                {
                    var p = c + across * s * (half - 0.05f);
                    k.S(stone).Cylinder(p + Vector3.down * 0.6f, 0.36f, parapet + 0.85f, 6);
                    k.S(stone).Cone(p + Vector3.up * (parapet + 0.25f), 0.42f, 0.45f, 6);
                }
            }
        }

        /// <summary>A low drystone wall from a to b on the ground (heights from ground), with rough capstones.</summary>
        public static void DryWall(Kit k, string stone, Vector3 a, Vector3 b, Func<float, float, float> ground, float height, int seed, bool gaps = false)
        {
            var rnd = new System.Random(seed);
            var d = b - a; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.1f) return;
            d /= len;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 1.6f));
            var mb = k.S(stone);
            for (int i = 0; i < n; i++)
            {
                if (gaps && rnd.NextDouble() < 0.18) continue;
                var p0 = Vector3.Lerp(a, b, i / (float)n);
                var p1 = Vector3.Lerp(a, b, (i + 1) / (float)n);
                float g0 = ground(p0.x, p0.z), g1 = ground(p1.x, p1.z);
                float h = height * (0.85f + (float)rnd.NextDouble() * 0.3f);
                float mid = -0.25f + (h + 0.25f) * 0.5f;
                mb.Beam(new Vector3(p0.x, g0 + mid, p0.z), new Vector3(p1.x, g1 + mid, p1.z), 0.55f, h + 0.25f, Vector3.up);
                var m = Vector3.Lerp(p0, p1, 0.5f);
                mb.Rock(new Vector3(m.x, ground(m.x, m.z) + h + 0.02f, m.z), new Vector3(0.55f, 0.22f, 0.55f) + d * 0.45f, rnd.Next(), 0.25f, 5, 3);
            }
        }

        /// <summary>A square gate pier with a ball on top.</summary>
        public static void Pier(Kit k, string stone, Vector3 at, float height)
        {
            k.S(stone).Slab(at.x - 0.3f, at.x + 0.3f, at.z - 0.3f, at.z + 0.3f, at.y - 0.3f, at.y + height);
            k.S(stone).Slab(at.x - 0.36f, at.x + 0.36f, at.z - 0.36f, at.z + 0.36f, at.y + height, at.y + height + 0.1f);
            k.S(stone).Sphere(new Vector3(at.x, at.y + height + 0.32f, at.z), 0.22f, 7, 4);
        }
        /// <summary>
        /// A carved gothic archway standing proud of a wall: clustered shafts with bases and capitals, a pointed
        /// (equilateral) arch with a moulded hood, crockets climbing the hood, a finial at the apex and pinnacles
        /// over the shafts. baseCentre is on the wall face at floor level in the middle of the opening; along runs
        /// along the wall, outward points away from it.
        /// </summary>
        public static void GothicArch(Kit k, string mat, Vector3 baseCentre, Vector3 along, Vector3 outward, float span, float spring, float depth = 0.32f)
        {
            var st = k.S(mat);
            float half = span * 0.5f;
            Vector3 front = outward * (depth * 0.5f);
            foreach (float s in new[] { -1f, 1f })
            {
                var c = baseCentre + along * s * (half + 0.12f) + front;
                // Plinth, three shafts, capital with a band of foliage.
                st.Slab(c.x - 0.22f, c.x + 0.22f, c.z - 0.22f, c.z + 0.22f, c.y, c.y + 0.35f);
                foreach (float o in new[] { -0.11f, 0f, 0.11f })
                {
                    var sh = c + along * o + outward * (o == 0f ? 0.08f : 0f);
                    st.Cylinder(sh, o == 0f ? 0.1f : 0.075f, spring, 7);
                }
                st.Tapered(c + Vector3.up * (spring - 0.25f), 0.16f, 0.27f, 0.25f, 8);
                st.Torus(c + Vector3.up * (spring - 0.12f), 0.2f, 0.06f, 10, 4);
                st.Slab(c.x - 0.28f, c.x + 0.28f, c.z - 0.28f, c.z + 0.28f, c.y + spring, c.y + spring + 0.1f);
            }
            // The arch itself and the hood above it.
            const int seg = 9;
            float rise = span * 0.866f;
            Vector3 Pt(float side, float t, float grow)
            {
                // Two-centred arch: each half is an arc centred on the opposite springing point.
                float r = span + grow;
                float a = Mathf.Lerp(Mathf.PI, Mathf.PI * 2f / 3f, t);
                float x = half + Mathf.Cos(a) * r;
                float y = Mathf.Sin(a) * r;
                if (side > 0) x = -x;
                return baseCentre + along * x + Vector3.up * (spring + 0.1f + y) + front;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < seg; i++)
                {
                    float t0 = i / (float)seg, t1 = (i + 1) / (float)seg;
                    st.Beam(Pt(side, t0, 0.14f), Pt(side, t1, 0.14f), 0.28f, depth, outward);
                    st.Beam(Pt(side, t0, 0.42f) + outward * 0.06f, Pt(side, t1, 0.42f) + outward * 0.06f, 0.14f, depth + 0.1f, outward);
                    if (i % 2 == 1)
                    {
                        // A crocket: a curled stone leaf on the back of the hood.
                        var cp = Pt(side, t0, 0.5f) + outward * 0.1f;
                        st.Sphere(cp, new Vector3(0.09f, 0.11f, 0.09f), 5, 3);
                        st.Cone(cp + Vector3.up * 0.05f, 0.06f, 0.16f, 4);
                    }
                }
            }
            // Finial at the apex and pinnacles over the shafts.
            var apex = baseCentre + Vector3.up * (spring + 0.1f + rise + 0.45f) + front + outward * 0.06f;
            st.Cylinder(apex, 0.08f, 0.25f, 6);
            st.Sphere(apex + Vector3.up * 0.32f, new Vector3(0.16f, 0.12f, 0.16f), 6, 3);
            st.Cone(apex + Vector3.up * 0.38f, 0.1f, 0.4f, 6);
            foreach (float s in new[] { -1f, 1f })
            {
                var c = baseCentre + along * s * (half + 0.12f) + front + Vector3.up * (spring + 0.1f);
                st.Slab(c.x - 0.16f, c.x + 0.16f, c.z - 0.16f, c.z + 0.16f, c.y, c.y + 0.5f);
                st.Cone(c + Vector3.up * 0.5f, 0.16f, 0.9f, 4);
            }
        }
    }
}
