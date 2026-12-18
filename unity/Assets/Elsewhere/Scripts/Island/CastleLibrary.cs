using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Dressing for the white castle (Will, 18 Dec 2026): a carved gothic archway over the great hall door, and a
    /// library in the west cloister: bookshelves set into carved blind arches against the curtain wall, lecterns
    /// with open tomes, stacks of books, and a chained grimoire whose loose pages drift round it. All stand-ins
    /// for the arch and book models Will liked on Meshy; colliders on everything solid.
    /// </summary>
    public static class CastleLibrary
    {
        const float F = HavenIsle.CastleFloor;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            var k = new Kit(parent, "Castle library");

            // Carved archway on the courtyard face of the great hall door (the door is a pointed opening to 22.2).
            Stonework.GothicArch(k, "castledark", V(-5f, F, -120f), Vector3.right, Vector3.forward, 3.0f, 22.2f - 2.6f - 0.1f - F);

            // West cloister library: three bays against the curtain wall's inner face (x -18), facing east.
            var rnd = new System.Random(77);
            foreach (float bz in new[] { -118.2f, -115.0f, -111.8f })
            {
                Stonework.GothicArch(k, "castledark", V(-17.5f, F, bz), Vector3.forward, Vector3.right, 2.0f, 2.6f, 0.26f);
                Shelf(k, -18f, bz - 0.95f, bz + 0.95f, rnd);
            }

            // Lecterns in the walk, each with an open tome and a candle.
            Lectern(k, -16.0f, -116.6f, -1f, rnd);
            Lectern(k, -16.0f, -113.4f, -1f, rnd);

            // Stacks of books on the floor at the foot of the shelves.
            foreach (var (x, z) in new[] { (-16.7f, -119.5f), (-17.25f, -113.35f), (-16.8f, -112.2f) })
                Stack(k, x, z, 4 + rnd.Next(4), rnd);

            // The chained grimoire on its own stand by the north end, with pages drifting round it.
            var gx = -16.2f; var gz = -110.9f;
            k.S("castledark").Cylinder(V(gx, F, gz), 0.35f, 0.25f, 8);
            k.S("castledark").Tapered(V(gx, F + 0.25f, gz), 0.22f, 0.12f, 0.75f, 8);
            k.S("castledark").Slab(gx - 0.35f, gx + 0.35f, gz - 0.3f, gz + 0.3f, F + 1.0f, F + 1.08f);
            var bk = k.S("tomeplum");
            bk.Slab(gx - 0.3f, gx + 0.3f, gz - 0.24f, gz + 0.24f, F + 1.08f, F + 1.2f);
            k.S("gold").Slab(gx - 0.31f, gx + 0.31f, gz - 0.05f, gz + 0.05f, F + 1.08f, F + 1.21f);
            k.P("arcane", "glowing sigil").Torus(V(gx, F + 1.22f, gz), 0.12f, 0.015f, 12, 3);
            var chain = k.S("iron");
            for (int i = 0; i < 6; i++)
                chain.Torus(V(gx - 0.32f - i * 0.05f, F + 1.12f - i * 0.17f, gz), 0.04f, 0.012f, 6, 3);
            Build.PointLight(k.Root, "Grimoire glow", Build.U(gx, F + 1.6f, gz), new Color(0.4f, 0.9f, 1f), 4f, 0.9f, true);
            k.Finish();

            var pages = new GameObject("Grimoire pages");
            pages.transform.SetParent(parent, false);
            pages.transform.position = Build.U(gx, F + 1.5f, gz);
            for (int i = 0; i < 7; i++)
            {
                var mb = new MeshBuilder();
                mb.TriBoth(new Vector3(-0.09f, 0, -0.12f), new Vector3(0.09f, 0, -0.12f), new Vector3(0.09f, 0, 0.12f));
                mb.TriBoth(new Vector3(-0.09f, 0, -0.12f), new Vector3(0.09f, 0, 0.12f), new Vector3(-0.09f, 0, 0.12f));
                var go = Build.Piece(pages.transform, "Page", mb, "parchment", pages.transform.position, Quaternion.identity, "a drifting page");
                go.layer = 2;
            }
            pages.AddComponent<DriftingPages>();
        }

        static readonly string[] Bindings = { "tomered", "tomegreen", "tomeblue", "tomeplum", "hide", "tomered", "tomeblue" };

        /// <summary>A tall bookcase against a wall at x (facing +x), from z0 to z1, full of books.</summary>
        static void Shelf(Kit k, float x, float z0, float z1, System.Random rnd)
        {
            var wood = k.S("darkwood");
            float d = 0.45f, top = F + 2.45f;
            wood.Slab(x, x + 0.05f, z0, z1, F, top);                    // back
            wood.Slab(x, x + d, z0 - 0.06f, z0, F, top);                // sides
            wood.Slab(x, x + d, z1, z1 + 0.06f, F, top);
            wood.Slab(x, x + d + 0.05f, z0 - 0.08f, z1 + 0.08f, top, top + 0.1f);   // cornice
            const int rows = 4;
            for (int r = 0; r < rows; r++)
            {
                float y = F + 0.12f + r * 0.56f;
                wood.Slab(x, x + d, z0, z1, y - 0.04f, y);
                float z = z0 + 0.03f;
                while (z < z1 - 0.1f)
                {
                    float w = 0.05f + (float)rnd.NextDouble() * 0.07f;
                    float h = 0.26f + (float)rnd.NextDouble() * 0.2f;
                    if (rnd.NextDouble() < 0.06) { z += 0.12f; continue; } // a gap
                    float inset = 0.03f + (float)rnd.NextDouble() * 0.06f;
                    var mat = Bindings[rnd.Next(Bindings.Length)];
                    if (rnd.NextDouble() < 0.08 && z < z1 - 0.45f)
                    {
                        // One lying flat, a few stacked.
                        k.S(mat).Slab(x + inset, x + d - 0.02f, z, z + 0.34f, y, y + 0.06f);
                        k.S(Bindings[rnd.Next(Bindings.Length)]).Slab(x + inset + 0.02f, x + d - 0.05f, z + 0.02f, z + 0.3f, y + 0.06f, y + 0.11f);
                        z += 0.38f;
                        continue;
                    }
                    k.S(mat).Slab(x + inset, x + d - 0.02f, z, z + w, y, y + h);
                    if (rnd.NextDouble() < 0.35) k.S("gold").Slab(x + d - 0.019f, x + d - 0.012f, z + 0.008f, z + w - 0.008f, y + h * 0.7f, y + h * 0.76f);
                    z += w + 0.004f;
                }
            }
        }

        /// <summary>A carved lectern; its desk slopes down towards the reader, who stands on the -sign side in x.</summary>
        static void Lectern(Kit k, float x, float z, float sign, System.Random rnd)
        {
            var st = k.S("castledark");
            st.Slab(x - 0.3f, x + 0.3f, z - 0.3f, z + 0.3f, F, F + 0.12f);
            st.Tapered(V(x, F + 0.12f, z), 0.12f, 0.09f, 0.95f, 6);
            // Sloping desk (high side away from the shelves).
            var desk = k.S("darkwood");
            desk.PrismBetween(
                new[] { V(x - 0.28f * sign, F + 1.0f, z - 0.32f), V(x + 0.28f * sign, F + 1.22f, z - 0.32f), V(x + 0.28f * sign, F + 1.28f, z - 0.32f), V(x - 0.28f * sign, F + 1.06f, z - 0.32f) },
                new[] { V(x - 0.28f * sign, F + 1.0f, z + 0.32f), V(x + 0.28f * sign, F + 1.22f, z + 0.32f), V(x + 0.28f * sign, F + 1.28f, z + 0.32f), V(x - 0.28f * sign, F + 1.06f, z + 0.32f) });
            // The open book: two page blocks, a cover under them.
            var cover = k.S(Bindings[rnd.Next(4)]);
            cover.PrismBetween(
                new[] { V(x - 0.22f * sign, F + 1.08f, z - 0.26f), V(x + 0.22f * sign, F + 1.255f, z - 0.26f), V(x + 0.22f * sign, F + 1.28f, z - 0.26f), V(x - 0.22f * sign, F + 1.105f, z - 0.26f) },
                new[] { V(x - 0.22f * sign, F + 1.08f, z + 0.26f), V(x + 0.22f * sign, F + 1.255f, z + 0.26f), V(x + 0.22f * sign, F + 1.28f, z + 0.26f), V(x - 0.22f * sign, F + 1.105f, z + 0.26f) });
            var page = k.S("parchment");
            foreach (float s in new[] { -1f, 1f })
            {
                float za = s < 0 ? z - 0.24f : z + 0.01f, zb = s < 0 ? z - 0.01f : z + 0.24f;
                page.PrismBetween(
                    new[] { V(x - 0.19f * sign, F + 1.11f, za), V(x + 0.19f * sign, F + 1.26f, za), V(x + 0.19f * sign, F + 1.3f, za), V(x - 0.19f * sign, F + 1.15f, za) },
                    new[] { V(x - 0.19f * sign, F + 1.11f, zb), V(x + 0.19f * sign, F + 1.26f, zb), V(x + 0.19f * sign, F + 1.3f, zb), V(x - 0.19f * sign, F + 1.15f, zb) });
            }
            // A candle on a little arm.
            k.S("iron").Beam(V(x, F + 0.95f, z + 0.1f), V(x, F + 0.95f, z + 0.45f), 0.03f, 0.03f);
            k.S("bone").Cylinder(V(x, F + 0.95f, z + 0.45f), 0.03f, 0.16f, 5);
            k.P("flame", "candle flame").Cone(V(x, F + 1.11f, z + 0.45f), 0.025f, 0.08f, 4);
            Build.PointLight(k.Root, "Lectern candle", Build.U(x, F + 1.3f, z + 0.45f), new Color(1f, 0.75f, 0.45f), 3.5f, 0.6f, true);
        }

        static void Stack(Kit k, float x, float z, int n, System.Random rnd)
        {
            float y = F;
            for (int i = 0; i < n; i++)
            {
                float w = 0.22f + (float)rnd.NextDouble() * 0.12f, l = 0.3f + (float)rnd.NextDouble() * 0.12f, h = 0.05f + (float)rnd.NextDouble() * 0.05f;
                float ox = ((float)rnd.NextDouble() - 0.5f) * 0.06f, oz = ((float)rnd.NextDouble() - 0.5f) * 0.06f;
                k.S(Bindings[rnd.Next(Bindings.Length)]).Slab(x + ox - w * 0.5f, x + ox + w * 0.5f, z + oz - l * 0.5f, z + oz + l * 0.5f, y, y + h);
                y += h;
            }
        }
    }

    /// <summary>Loose grimoire pages circling slowly round their book, each on its own tilt and height.</summary>
    public class DriftingPages : MonoBehaviour
    {
        Transform[] pages;
        Vector3 centre;
        float t;

        void Start()
        {
            centre = transform.position;
            pages = new Transform[transform.childCount];
            for (int i = 0; i < pages.Length; i++) pages[i] = transform.GetChild(i);
        }

        void Update()
        {
            if (pages == null) return;
            t += Time.deltaTime;
            for (int i = 0; i < pages.Length; i++)
            {
                float a = t * (0.35f + i * 0.04f) + i * 0.9f;
                float r = 0.55f + 0.12f * Mathf.Sin(t * 0.7f + i);
                pages[i].position = centre + new Vector3(Mathf.Cos(a) * r, 0.25f * Mathf.Sin(t * 0.9f + i * 1.7f), Mathf.Sin(a) * r);
                pages[i].rotation = Quaternion.Euler(20f * Mathf.Sin(t + i), a * Mathf.Rad2Deg * -1f, 25f * Mathf.Cos(t * 1.3f + i));
            }
        }
    }
}
