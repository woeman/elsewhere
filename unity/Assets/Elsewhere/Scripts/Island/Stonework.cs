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
    }
}
