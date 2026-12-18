using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Blocks out everything on Haven Isle that isn't the castle: the farm, the water, the coast,
    /// and the dressing on the switchback trail (flagstones, a broken rope rail, loose stones and
    /// jagged rock shards on the cliff). Positions follow the island file (three.js coordinates).
    /// Solid things get MeshColliders through Kit.S; crops, leaves and water are Kit.P on purpose.
    /// </summary>
    public static class IslandBuilder
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float G(float x, float z) => HavenIsle.Height(x, z);

        public static void Make(Transform parent)
        {
            var root = Build.Group(parent, "Island");
            Sea(root);
            Homestead(root);
            Barnyard(root);
            Garden(root);
            Fields(root);
            Paddocks(root);
            Trees(root);
            Water(root);
            Coast(root);
            Trail(root);
            Shards(root);
        }

        // ---------------------------------------------------------------- sea
        static void Sea(Transform p)
        {
            var k = new Kit(p, "Sea");
            k.P("sea", "water: swim").Slab(-700, 700, -700, 700, -0.4f, HavenIsle.SeaLevel);
            k.Finish();
        }

        // ---------------------------------------------------------------- homestead
        static void Homestead(Transform p)
        {
            var k = new Kit(p, "Homestead");
            float f = HavenIsle.FloorY, top = f + 3.2f;
            var wall = k.S("wood");
            var glass = k.S("window");
            // Floor and stone footing.
            k.S("stone").Slab(-21.8f, 2.8f, -12.6f, -3.0f, f - 0.9f, f - 0.1f);
            k.S("darkwood").Slab(-21.6f, 2.6f, -12.4f, -3.2f, f - 0.1f, f);
            // Front wall (south, z -3.2): door at x -10.55, four windows.
            Walls.AlongX(wall, -21.6f, 2.6f, -3.31f, -3.09f, f, top, glass,
                new Hole(-18.9f, -17.5f, f + 0.8f, f + 2.4f, false, true),
                new Hole(-13.75f, -12.35f, f + 0.8f, f + 2.4f, false, true),
                new Hole(-11.3f, -9.8f, f, f + 2.3f, false),
                new Hole(-7.5f, -6.1f, f + 0.8f, f + 2.4f, false, true),
                new Hole(-2.1f, -0.7f, f + 0.8f, f + 2.4f, false, true));
            Walls.AlongX(wall, -21.6f, 2.6f, -12.51f, -12.29f, f, top, glass,
                new Hole(-16.7f, -15.3f, f + 0.8f, f + 2.4f, false, true),
                new Hole(-7.7f, -6.3f, f + 0.8f, f + 2.4f, false, true));
            Walls.AlongZ(wall, -12.4f, -3.2f, -21.71f, -21.49f, f, top, glass,
                new Hole(-9.6f, -5.2f, f + 0.72f, f + 2.48f, false, true));
            // East wall opens onto the side verandah.
            Walls.AlongZ(wall, -12.4f, -3.2f, 2.49f, 2.71f, f, top, glass,
                new Hole(-11.5f, -9.9f, f + 1.12f, f + 2.52f, false, true),
                new Hole(-8.2f, -5.0f, f, f + 2.3f, false));
            // Inside walls with doorways.
            Walls.AlongZ(k.S("trim"), -12.4f, -3.2f, -14.9f, -14.7f, f, top, null, new Hole(-9.2f, -5.47f, f, f + 2.3f, false));
            Walls.AlongZ(k.S("trim"), -12.4f, -3.2f, -4.5f, -4.3f, f, top, null, new Hole(-6.25f, -4.85f, f, f + 2.3f, false));
            // Roof (ceiling + slate gable) and chimney.
            k.S("slate").GableRoof(-21.6f, 2.6f, -12.4f, -3.2f, top, 2.6f, 0.45f, true);
            k.S("stone").Slab(-16.0f, -14.9f, -8.6f, -7.4f, f, top + 3.8f);
            k.S("stone").Slab(-15.4f, -14.9f, -8.4f, -7.6f, f, f + 0.25f);
            k.P("flame", "fire").Sphere(V(-15.2f, f + 0.4f, -8.0f), V(0.25f, 0.3f, 0.3f), 6, 4);
            Build.PointLight(k.Root, "Homestead hearth", Build.U(-15.6f, f + 0.8f, -8f), new Color(1f, 0.6f, 0.3f), 7, 1.6f, true);
            Build.PointLight(k.Root, "Homestead lamp", Build.U(-6f, f + 2.4f, -8f), new Color(1f, 0.8f, 0.55f), 9, 1.0f, false);
            // Kitchen table and two benches.
            var w = k.S("darkwood");
            w.Slab(-9.2f, -6.8f, -9.2f, -8.0f, f + 0.72f, f + 0.8f);
            foreach (var (x, z) in new[] { (-9.0f, -9.0f), (-7.0f, -9.0f), (-9.0f, -8.2f), (-7.0f, -8.2f) })
                w.Slab(x - 0.06f, x + 0.06f, z - 0.06f, z + 0.06f, f, f + 0.72f);
            w.Slab(-9.2f, -6.8f, -9.85f, -9.5f, f, f + 0.45f);
            w.Slab(-9.2f, -6.8f, -7.7f, -7.35f, f, f + 0.45f);
            // Front verandah with steps, posts and a lean-to roof.
            k.S("darkwood").Slab(-21.6f, 2.6f, -3.1f, -0.4f, f - 0.15f, f - 0.02f);
            for (float x = -21.4f; x <= 2.5f; x += 3.0f)
                k.S("trim").Slab(x - 0.08f, x + 0.08f, -0.6f, -0.44f, f, top - 0.05f);
            k.S("slate").Beam(V(-21.9f, top + 0.4f, -3.2f), V(2.9f, top + 0.4f, -3.2f), 0.1f, 0.1f);
            k.S("slate").Prism(new[] { new Vector2(-21.9f, -3.3f), new Vector2(2.9f, -3.3f), new Vector2(2.9f, -0.2f), new Vector2(-21.9f, -0.2f) }, top - 0.05f, top + 0.08f);
            for (int s = 0; s < 4; s++)
            {
                float y1 = f - 0.15f - s * 0.18f;
                k.S("stone").Slab(-11.5f, -9.6f, -0.4f + s * 0.35f, -0.05f + s * 0.35f, Mathf.Min(y1 - 0.3f, G(-10.55f, s * 0.35f) - 0.2f), y1);
            }
            // Side verandah on the east.
            k.S("darkwood").Slab(2.6f, 5.2f, -12.4f, -3.2f, f - 0.15f, f - 0.02f);
            // Stone well by the front lane.
            float gw = G(-14.2f, 4.4f);
            k.S("stone").Ring(V(-14.2f, gw - 0.2f, 4.4f), 1.1f, 0.85f, 1.1f, 12);
            k.S("iron").Cylinder(V(-14.2f, gw + 0.6f, 4.4f), 0.86f, 0.06f, 12);
            k.S("darkwood").Slab(-15.3f, -15.15f, 4.33f, 4.47f, gw, gw + 2.4f);
            k.S("darkwood").Slab(-13.25f, -13.1f, 4.33f, 4.47f, gw, gw + 2.4f);
            k.S("slate").GableRoof(-15.5f, -12.9f, 3.6f, 5.2f, gw + 2.4f, 0.8f, 0.1f, true);
            k.Finish();
        }

        // ---------------------------------------------------------------- barn, silo, windmill
        static void Barnyard(Transform p)
        {
            var k = new Kit(p, "Barnyard");
            float b = 2.86f, h = 4.2f;
            k.S("stone").Slab(-18.15f, -6.85f, -39.65f, -29.35f, b - 0.6f, b - 0.09f);
            k.S("wood").Slab(-18f, -7f, -39.5f, -29.5f, b - 0.09f, b);
            var red = k.S("barnred");
            Walls.AlongX(red, -18f, -7f, -39.61f, -39.39f, b, b + h);
            Walls.AlongZ(red, -39.5f, -29.5f, -18.11f, -17.89f, b, b + h);
            Walls.AlongZ(red, -39.5f, -29.5f, -7.11f, -6.89f, b, b + h);
            Walls.AlongX(red, -18f, -7f, -29.61f, -29.39f, b, b + h, null, new Hole(-14.4f, -10.6f, b, b + 3.4f, false));
            k.S("slate").GableRoof(-18f, -7f, -39.5f, -29.5f, b + h, 3.0f, 0.4f, false);
            // Barn doors slid open, hay bales.
            k.S("barnred").Slab(-18.4f, -14.4f, -29.3f, -29.15f, b, b + 3.4f);
            k.S("barnred").Slab(-10.6f, -6.6f, -29.3f, -29.15f, b, b + 3.4f);
            foreach (var (x, z, y) in new[] { (-16.5f, -38f, 0f), (-15.2f, -38f, 0f), (-15.8f, -38f, 0.6f), (-8.6f, -37.6f, 0f), (-8.6f, -36.2f, 0f) })
                k.S("wheat").Slab(x - 0.6f, x + 0.6f, z - 0.4f, z + 0.4f, b + y, b + y + 0.6f);
            // Silo.
            float gs = G(-5.5f, -36f);
            k.S("iron").Cylinder(V(-5.5f, gs - 0.3f, -36f), 2.0f, 9.5f, 14);
            k.S("slate").Cone(V(-5.5f, gs + 9.2f, -36f), 2.2f, 1.8f, 14);
            // Windmill tower (solid) and sails (turning, out of reach).
            float gm = G(-24f, -24.5f);
            k.S("wood").Tapered(V(-24f, gm - 0.3f, -24.5f), 1.6f, 0.75f, 9.6f, 6);
            k.S("slate").Cone(V(-24f, gm + 9.2f, -24.5f), 1.1f, 1.2f, 6);
            var sails = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f;
                var tip = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 5.2f;
                sails.Beam(Vector3.zero, tip, 0.12f, 0.08f, Vector3.forward);
                sails.Beam(tip * 0.25f + Rot(a) * 0.45f, tip + Rot(a) * 0.45f, 0.9f, 0.04f, Vector3.forward);
            }
            var go = Build.Piece(k.Root, "Windmill sails", sails, "wool", Build.U(-24f, gm + 8.6f, -23.2f), Quaternion.identity, "turns, out of reach");
            if (go) { var sp = go.AddComponent<Spinner>(); sp.axis = Vector3.forward; sp.degreesPerSecond = 25f; }
            k.Finish();
        }

        static Vector3 Rot(float a) => new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);

        // ---------------------------------------------------------------- potager and glasshouse
        static void Garden(Transform p)
        {
            var k = new Kit(p, "Garden");
            float y = 2.38f, gh = 2.35f;
            k.S("stone").Slab(14.0f, 21.0f, -22.6f, -16.6f, y - 0.6f, y);
            var gl = k.S("glass");
            Walls.AlongX(gl, 14.1f, 20.9f, -22.55f, -22.45f, y, y + gh);
            Walls.AlongX(gl, 14.1f, 20.9f, -16.75f, -16.65f, y, y + gh, null, new Hole(16.8f, 18.2f, y, y + 2.1f, false));
            Walls.AlongZ(gl, -22.5f, -16.7f, 14.05f, 14.15f, y, y + gh);
            Walls.AlongZ(gl, -22.5f, -16.7f, 20.85f, 20.95f, y, y + gh);
            foreach (var x in new[] { 14.1f, 16.8f, 18.2f, 20.9f })
                foreach (var z in new[] { -22.5f, -16.7f })
                    k.S("trim").Slab(x - 0.06f, x + 0.06f, z - 0.06f, z + 0.06f, y, y + gh);
            k.S("glass").GableRoof(14.1f, 20.9f, -22.5f, -16.7f, y + gh, 1.4f, 0.05f, true);
            k.S("wood").Slab(14.6f, 16.2f, -22.0f, -17.4f, y, y + 0.8f);
            k.S("wood").Slab(18.8f, 20.4f, -22.0f, -17.4f, y, y + 0.8f);
            k.P("leaf", "plants").Slab(14.7f, 16.1f, -21.9f, -17.5f, y + 0.8f, y + 1.1f);
            k.P("leaf", "plants").Slab(18.9f, 20.3f, -21.9f, -17.5f, y + 0.8f, y + 1.1f);
            // Birdbath and six raised beds.
            float gb = G(17.5f, -7.6f);
            k.S("stone").Lathe(V(17.5f, gb - 0.2f, -7.6f), new[] { new Vector2(0.5f, 0), new Vector2(0.18f, 0.3f), new Vector2(0.15f, 0.9f), new Vector2(0.7f, 1.05f), new Vector2(0.75f, 1.2f), new Vector2(0f, 1.15f) }, 10);
            foreach (var (x, z) in new[] { (11.5f, -11f), (11.5f, -4.5f), (23.5f, -11f), (23.5f, -4.5f), (17.5f, -12.6f), (17.5f, -2.6f) })
            {
                float g = G(x, z);
                k.S("wood").Slab(x - 1.5f, x + 1.5f, z - 0.7f, z + 0.7f, g - 0.3f, g + 0.5f);
                k.P("leaf", "plants").Slab(x - 1.35f, x + 1.35f, z - 0.55f, z + 0.55f, g + 0.5f, g + 0.85f);
            }
            k.Finish();
        }

        // ---------------------------------------------------------------- crops (walk through them)
        static void Rows(MeshBuilder mb, float x0, float x1, float z0, float z1, float gap, float hgt, float wid, bool alongX)
        {
            for (float r = (alongX ? z0 : x0) + gap * 0.5f; r < (alongX ? z1 : x1); r += gap)
            {
                float a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1;
                for (float a = a0; a < a1 - 0.1f; a += 3f)
                {
                    float b = Mathf.Min(a + 3f, a1);
                    Vector3 pa = alongX ? V(a, 0, r) : V(r, 0, a), pb = alongX ? V(b, 0, r) : V(r, 0, b);
                    pa.y = G(pa.x, pa.z) + hgt * 0.5f; pb.y = G(pb.x, pb.z) + hgt * 0.5f;
                    if (pa.y - hgt * 0.5f < 0.3f) continue;
                    mb.Beam(pa, pb, wid, hgt);
                }
            }
        }

        static void Fields(Transform p)
        {
            var k = new Kit(p, "Fields");
            Rows(k.P("wheat", "crops"), -66.5f, -14.5f, 10f, 54f, 1.6f, 1.0f, 0.9f, true);
            Rows(k.P("corn", "crops"), 8f, 58f, 10f, 50f, 1.8f, 2.1f, 0.7f, false);
            // Scarecrow in the wheat.
            float gs = G(-40f, 32f);
            k.S("darkwood").Slab(-40.08f, -39.92f, 31.92f, 32.08f, gs - 0.3f, gs + 2.3f);
            k.S("darkwood").Slab(-41.0f, -39.0f, 31.94f, 32.06f, gs + 1.6f, gs + 1.72f);
            k.S("wheat").Sphere(V(-40f, gs + 2.5f, 32f), 0.3f, 6, 4);
            k.S("hood").Cone(V(-40f, gs + 2.7f, 32f), 0.45f, 0.5f, 7);
            // Sunflowers and pumpkins.
            var rnd = new System.Random(7);
            for (float x = 33f; x < 78f; x += 3f)
                for (float z = -23f; z < 6f; z += 3f)
                {
                    float g = G(x, z);
                    if (g < 0.4f) continue;
                    if (((int)(x + z)) % 2 == 0)
                    {
                        k.P("leaf", "crops").Cylinder(V(x, g - 0.1f, z), 0.06f, 2.2f, 5);
                        k.P("sunhead", "crops").Sphere(V(x, g + 2.25f, z + 0.1f), V(0.45f, 0.45f, 0.12f), 7, 3);
                    }
                    else
                        k.P("pumpkin", "crops").Sphere(V(x + (float)rnd.NextDouble(), g + 0.25f, z), V(0.45f, 0.32f, 0.45f), 7, 4);
                }
            // Vineyard: solid trellis posts, vines and lavender you can brush through.
            for (float z = -57f; z < -28f; z += 3f)
            {
                for (float x = 27f; x <= 67f; x += 4f)
                {
                    float g = G(x, z);
                    if (g < 0.4f) continue;
                    k.S("darkwood").Cylinder(V(x, g - 0.3f, z), 0.07f, 1.9f, 5);
                }
                Rows(k.P("vine", "crops"), 27f, 67f, z - 0.4f, z + 0.4f, 0.8f, 1.1f, 0.5f, true);
                Rows(k.P("lavender", "crops"), 27f, 67f, z + 1.1f, z + 1.9f, 0.8f, 0.5f, 0.6f, true);
            }
            k.Finish();
        }

        // ---------------------------------------------------------------- paddocks and stock
        static void Fence(Kit k, float x0, float x1, float z0, float z1, float gateX)
        {
            var c = new[] { V(x0, 0, z0), V(x1, 0, z0), V(x1, 0, z1), V(x0, 0, z1) };
            for (int e = 0; e < 4; e++)
            {
                Vector3 a = c[e], b = c[(e + 1) % 4];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 p0 = Vector3.Lerp(a, b, (float)i / n), p1 = Vector3.Lerp(a, b, (float)(i + 1) / n);
                    float g0 = G(p0.x, p0.z), g1 = G(p1.x, p1.z);
                    k.S("darkwood").Slab(p0.x - 0.08f, p0.x + 0.08f, p0.z - 0.08f, p0.z + 0.08f, g0 - 0.3f, g0 + 1.2f);
                    bool gate = e == 2 && Mathf.Abs((p0.x + p1.x) * 0.5f - gateX) < 1.6f;
                    if (gate) continue;
                    foreach (var y in new[] { 0.55f, 1.05f })
                        k.S("wood").Beam(V(p0.x, g0 + y, p0.z), V(p1.x, g1 + y, p1.z), 0.08f, 0.12f);
                }
            }
        }

        static void Paddocks(Transform p)
        {
            var k = new Kit(p, "Paddocks");
            Fence(k, -68f, -28f, -50f, -20f, -40f);
            Fence(k, -54f, -20f, -80f, -53f, -30f);
            var rnd = new System.Random(11);
            for (int i = 0; i < 9; i++)
            {
                float x = -64f + (float)rnd.NextDouble() * 32f, z = -46f + (float)rnd.NextDouble() * 22f, g = G(x, z);
                k.S("wool").Sphere(V(x, g + 0.7f, z), V(0.55f, 0.45f, 0.8f), 7, 4);
                k.S("hide").Sphere(V(x, g + 0.9f, z + 0.85f), V(0.2f, 0.22f, 0.28f), 6, 3);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -50f + (float)rnd.NextDouble() * 26f, z = -76f + (float)rnd.NextDouble() * 19f, g = G(x, z);
                k.S("hide").Sphere(V(x, g + 1.0f, z), V(0.65f, 0.62f, 1.25f), 7, 4);
                k.S("hide").Sphere(V(x, g + 1.3f, z + 1.35f), V(0.3f, 0.32f, 0.42f), 6, 3);
                foreach (var (dx, dz) in new[] { (-0.35f, -0.8f), (0.35f, -0.8f), (-0.35f, 0.8f), (0.35f, 0.8f) })
                    k.S("hide").Cylinder(V(x + dx, g - 0.1f, z + dz), 0.1f, 0.8f, 5);
            }
            k.Finish();
        }

        // ---------------------------------------------------------------- trees (solid trunks, soft crowns)
        static readonly Rect[] Busy =
        {
            new Rect(-70, 8, 58, 48), new Rect(6, 8, 54, 44), new Rect(31, -26, 49, 34), new Rect(25, -60, 44, 34),
            new Rect(-70, -52, 44, 34), new Rect(-56, -82, 38, 31), new Rect(-24, -42, 26, 44), new Rect(8, -25, 20, 25),
            new Rect(-40, -20, 14, 18), new Rect(-10, 75, 16, 40),
            new Rect(60, 14, 16, 16), new Rect(-12, 14, 17, 33),  // launch pad; rooster yard and small cows
            new Rect(40, 64, 24, 30), new Rect(58, 36, 40, 26)    // longship jetty foot; practice range
        };

        static bool Clear(float x, float z, float pad)
        {
            foreach (var r in Busy) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return false;
            if (HavenIsle.TrailDistance(x, z, out _) < 4f) return false;
            if (HavenIsle.CastleDistance(x, z) < 4f) return false;
            return true;
        }

        static void Tree(Kit k, float x, float z, bool pine, float s)
        {
            float g = G(x, z);
            k.S("bark").Tapered(V(x, g - 0.4f, z), 0.32f * s, 0.18f * s, (pine ? 3.2f : 2.6f) * s, 6);
            if (pine)
                for (int i = 0; i < 3; i++)
                    k.P("pine", "leaves").Cone(V(x, g + (1.6f + i * 1.3f) * s, z), (2.0f - i * 0.5f) * s, 2.0f * s, 7);
            else
                k.P("leaf", "leaves").Sphere(V(x, g + 3.2f * s, z), V(2.0f, 1.6f, 2.0f) * s, 7, 4);
        }

        static void Trees(Transform p)
        {
            var k = new Kit(p, "Trees");
            // Orchard by the foot of the trail.
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                {
                    float x = -4f + i * 4.5f, z = -60f + j * 4.5f;
                    if (HavenIsle.TrailDistance(x, z, out _) < 3.5f) continue;
                    Tree(k, x, z, false, 0.8f);
                }
            // Weeping willow over the lagoon.
            float gw = G(-37.5f, -1.8f);
            k.S("bark").Tapered(V(-37.5f, gw - 0.4f, -1.8f), 0.55f, 0.3f, 4.2f, 7);
            k.P("leaf", "leaves").Lathe(V(-37.5f, gw + 1.4f, -1.8f), new[] { new Vector2(3.6f, 0), new Vector2(4.0f, 1.6f), new Vector2(3.0f, 3.6f), new Vector2(0f, 4.6f) }, 10);
            // Scattered trees round the island, kept off fields, buildings, the trail and the castle.
            var rnd = new System.Random(23);
            int placed = 0;
            for (int t = 0; t < 600 && placed < 46; t++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float rr = 18f + (float)rnd.NextDouble() * (HavenIsle.CoastRadius(a) - 30f);
                float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr;
                if (!Clear(x, z, 3f) || G(x, z) < 1.2f || z < -88f) continue;
                Tree(k, x, z, rnd.NextDouble() < 0.5, 0.8f + (float)rnd.NextDouble() * 0.6f);
                placed++;
            }
            k.Finish();
        }

        // ---------------------------------------------------------------- lagoon, creek, waterfall, bridges
        static void Water(Transform p)
        {
            var k = new Kit(p, "Water");
            var water = k.P("lagoon", "water");
            var disc = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.02f), new Vector2(0f, 0.02f) };
            water.Lathe(V(-34.5f, 1.86f, -7.4f), Quaternion.identity, V(6.3f * 1.22f, 1f, 6.3f * 0.88f), disc, 16);
            water.Lathe(V(-42.8f, 6.30f, -16.1f), Quaternion.identity, V(1.65f, 1f, 1.65f), disc, 10);
            water.Lathe(V(-40.5f, 3.97f, -13.6f), Quaternion.identity, V(2.55f, 1f, 2.15f), disc, 10);
            var falls = k.P("falls", "water");
            falls.Beam(V(-42.5f, 6.32f, -15.6f), V(-40.7f, 3.98f, -13.9f), 1.4f, 0.12f);
            falls.Beam(V(-40.1f, 3.98f, -13.1f), V(-37.6f, 1.88f, -10.8f), 1.8f, 0.12f);
            // Basalt round the pools.
            var rnd = new System.Random(31);
            foreach (var (cx, cz, r) in new[] { (-42.8f, -16.1f, 2.4f), (-40.5f, -13.6f, 3.1f) })
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f + 0.4f;
                    float x = cx + Mathf.Cos(a) * r, z = cz + Mathf.Sin(a) * r;
                    if (Mathf.Abs(Mathf.Atan2(z - cz, x - cx) - 0.75f) < 0.4f) continue; // leave the outflow
                    k.S("basalt").Rock(V(x, G(x, z), z), V(1.0f, 1.3f, 1.0f), rnd.Next(), 0.3f);
                }
            // Creek to the west sea.
            for (float x = -38f; x > -106f; x -= 2f)
            {
                float t = (-38f - x) / 68f, xb = x - 2f, tb = (-38f - xb) / 68f;
                float hw = Mathf.Lerp(2.15f, 2.85f, t), y0 = Mathf.Lerp(1.87f, -0.05f, t), y1 = Mathf.Lerp(1.87f, -0.05f, tb);
                float za = HavenIsle.CreekZ(x), zb = HavenIsle.CreekZ(xb);
                water.QuadOut(V(x, y0, za - hw), V(xb, y1, zb - hw), V(xb, y1, zb + hw), V(x, y0, za + hw), V((x + xb) * 0.5f, y0 - 1f, za));
            }
            // Footbridge over the lagoon outflow (x -29) and the farm bridge (x -66).
            Bridge(k, -29f, -12.05f, -3.45f, 14);
            float cz66 = HavenIsle.CreekZ(-66f);
            Bridge(k, -66f, cz66 - 4.0f, cz66 + 4.0f, 12);
            k.Finish();
        }

        static void Bridge(Kit k, float x, float z0, float z1, int planks)
        {
            float g0 = G(x, z0), g1 = G(x, z1);
            for (int i = 0; i < planks; i++)
            {
                float t = (i + 0.5f) / planks, z = Mathf.Lerp(z0, z1, t);
                float y = Mathf.Lerp(g0, g1, t) + Mathf.Sin(t * Mathf.PI) * 0.6f + 0.1f;
                float dz = (z1 - z0) / planks * 0.45f;
                k.S("wood").Slab(x - 1.0f, x + 1.0f, z - dz, z + dz, y - 0.08f, y + 0.08f);
                if (i % 3 == 0)
                    foreach (var sx in new[] { -1.05f, 1.05f })
                        k.S("darkwood").Slab(x + sx - 0.06f, x + sx + 0.06f, z - 0.06f, z + 0.06f, y, y + 1.0f);
            }
            foreach (var sx in new[] { -1.05f, 1.05f })
                for (int i = 0; i < 6; i++)
                {
                    float ta = i / 6f, tb = (i + 1) / 6f;
                    float ya = Mathf.Lerp(g0, g1, ta) + Mathf.Sin(ta * Mathf.PI) * 0.6f + 1.05f;
                    float yb = Mathf.Lerp(g0, g1, tb) + Mathf.Sin(tb * Mathf.PI) * 0.6f + 1.05f;
                    k.S("darkwood").Beam(V(x + sx, ya, Mathf.Lerp(z0, z1, ta)), V(x + sx, yb, Mathf.Lerp(z0, z1, tb)), 0.08f, 0.1f);
                }
        }

        // ---------------------------------------------------------------- gazebo, boatshed, jetty, lighthouse, stacks, grotto
        static void Coast(Transform p)
        {
            var k = new Kit(p, "Coast");
            // Sunrise gazebo on the east cliff.
            float gy = 6.02f;
            k.S("stone").Cylinder(V(92f, Mathf.Min(gy - 1.5f, G(92f, -9f) - 0.5f), -9f), 3.8f, gy - Mathf.Min(gy - 1.5f, G(92f, -9f) - 0.5f), 8);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + Mathf.PI / 8f, b = a + Mathf.PI / 4f;
                var pa = V(92f + Mathf.Cos(a) * 3.4f, gy, -9f + Mathf.Sin(a) * 3.4f);
                var pb = V(92f + Mathf.Cos(b) * 3.4f, gy, -9f + Mathf.Sin(b) * 3.4f);
                k.S("trim").Slab(pa.x - 0.08f, pa.x + 0.08f, pa.z - 0.08f, pa.z + 0.08f, gy, gy + 2.65f);
                bool entrance = Mathf.Cos((a + b) * 0.5f) < -0.9f; // west side, facing the path
                if (!entrance) k.S("trim").Beam(pa + Vector3.up * 0.95f, pb + Vector3.up * 0.95f, 0.08f, 0.12f);
            }
            k.S("slate").Cone(V(92f, gy + 2.65f, -9f), 4.2f, 2.2f, 8);
            k.S("wood").Slab(93.5f, 95f, -10.2f, -7.8f, gy, gy + 0.45f);
            // Boatshed and jetty.
            float gb = Mathf.Max(G(-5.8f, 80.5f), 0.6f);
            k.S("stone").Slab(-9.6f, -2.0f, 77.2f, 83.8f, gb - 1.5f, gb);
            Walls.AlongX(k.S("wood"), -9.4f, -2.2f, 77.3f, 77.5f, gb, gb + 3.2f);
            Walls.AlongZ(k.S("wood"), 77.4f, 83.6f, -9.5f, -9.3f, gb, gb + 3.2f);
            Walls.AlongZ(k.S("wood"), 77.4f, 83.6f, -2.3f, -2.1f, gb, gb + 3.2f);
            Walls.AlongX(k.S("wood"), -9.4f, -2.2f, 83.5f, 83.7f, gb, gb + 3.2f, null, new Hole(-7.6f, -4.0f, gb, gb + 2.8f, false));
            k.S("slate").GableRoof(-9.4f, -2.2f, 77.4f, 83.6f, gb + 3.2f, 1.8f, 0.35f, false);
            k.S("wood").Slab(-1.7f, 1.7f, 80.6f, 110.1f, 0.68f, 0.83f);
            for (float z = 82f; z < 110f; z += 4f)
                foreach (var x in new[] { -1.5f, 1.5f })
                    k.S("darkwood").Cylinder(V(x, -2.5f, z), 0.16f, 4.1f, 6);
            k.S("wood").Lathe(V(-3.5f, -0.3f, 102f), Quaternion.Euler(0, 0, 0), V(0.55f, 1f, 1.6f),
                new[] { new Vector2(0f, 0f), new Vector2(0.75f, 0.12f), new Vector2(1f, 0.55f), new Vector2(0.95f, 0.6f), new Vector2(0f, 0.25f) }, 10);
            // Lighthouse islet out west.
            k.S("cliff").Tapered(V(-174f, -3f, -9.5f), 16.5f, 11.5f, 7.1f, 12);
            k.S("trim").Tapered(V(-174f, 3.75f, -9.5f), 2.75f, 1.9f, 15.5f, 12);
            k.S("glass").Cylinder(V(-174f, 19.25f, -9.5f), 1.6f, 1.6f, 10);
            k.S("slate").Cone(V(-174f, 20.85f, -9.5f), 2.1f, 1.6f, 10);
            k.S("iron").Ring(V(-174f, 19.2f, -9.5f), 2.4f, 1.6f, 0.12f, 12);
            Build.PointLight(k.Root, "Lighthouse lamp", Build.U(-174f, 20.1f, -9.5f), new Color(1f, 0.9f, 0.6f), 40, 3f, false);
            var beam = new MeshBuilder();
            beam.Beam(new Vector3(-9f, 0, 0), new Vector3(9f, 0, 0), 0.5f, 0.5f);
            var bgo = Build.Piece(k.Root, "Lighthouse beam", beam, "lantern", Build.U(-174f, 20.1f, -9.5f), Quaternion.identity, "light");
            if (bgo) { var sp = bgo.AddComponent<Spinner>(); sp.axis = Vector3.up; sp.degreesPerSecond = 40f; }
            Walls.AlongX(k.S("stone"), -170.4f, -166.4f, -10.0f, -9.8f, 4.1f, 6.6f);
            Walls.AlongX(k.S("stone"), -170.4f, -166.4f, -6.2f, -6.0f, 4.1f, 6.6f, null, new Hole(-168.9f, -167.9f, 4.1f, 6.1f, false));
            Walls.AlongZ(k.S("stone"), -10f, -6f, -170.6f, -170.4f, 4.1f, 6.6f);
            Walls.AlongZ(k.S("stone"), -10f, -6f, -166.4f, -166.2f, 4.1f, 6.6f);
            k.S("slate").GableRoof(-170.6f, -166.2f, -10f, -6f, 6.6f, 1.4f, 0.25f, true);
            // Sea stacks.
            int seed = 41;
            foreach (var (x, z, r, h) in new[] { (-138f, -42f, 7.5f, 11.5f), (-152f, 34f, 6.2f, 9.2f), (146f, -38f, 8f, 12f), (136f, 48f, 5.8f, 8.4f) })
                k.S("cliff").Rock(V(x, h * 0.35f - 2f, z), V(r, h, r), seed++, 0.3f, 8, 5);
            // The sea grotto stays sealed for now: a rockfall over its mouth.
            for (int i = 0; i < 7; i++)
                k.S("basalt").Rock(V(-18.5f + (i - 3) * 1.3f, G(-18.5f, 93.2f) + 0.6f + (i % 2) * 0.8f, 93.2f + (i % 3) * 0.4f), V(1.4f, 1.3f, 1.2f), 60 + i, 0.35f);
            // Bench at the foot of the trail; lookout on the twin peak with a telescope.
            float gbn = G(4.6f, -47.2f);
            k.S("wood").Slab(3.6f, 5.6f, -47.45f, -46.95f, gbn + 0.42f, gbn + 0.5f);
            k.S("wood").Slab(3.7f, 3.85f, -47.4f, -47.0f, gbn - 0.2f, gbn + 0.42f);
            k.S("wood").Slab(5.35f, 5.5f, -47.4f, -47.0f, gbn - 0.2f, gbn + 0.42f);
            float gl = G(36f, -128f);
            k.S("stone").Ring(V(36f, gl - 0.3f, -128f), 3.4f, 3.0f, 1.35f, 16);
            float gt = G(33.3f, -127.6f);
            k.S("iron").Beam(V(33.3f, gt, -127.6f), V(33.3f, gt + 1.3f, -127.6f), 0.08f, 0.08f);
            k.S("gold").Beam(V(33.0f, gt + 1.3f, -127.6f), V(34.0f, gt + 1.65f, -128.4f), 0.16f, 0.16f);
            k.Finish();
        }

        // ---------------------------------------------------------------- the switchback trail
        static void Trail(Transform p)
        {
            var k = new Kit(p, "Switchback trail");
            var tr = HavenIsle.MountainTrail;
            var rnd = new System.Random(53);
            int post = 0;
            for (int s = 0; s < tr.Length - 1; s++)
            {
                Vector3 a = tr[s], b = tr[s + 1];
                var d = new Vector3(b.x - a.x, 0, b.z - a.z);
                float len = d.magnitude;
                d /= len;
                var n = new Vector3(-d.z, 0, d.x);
                // Which side drops away? That's where the rail goes.
                var mid = (a + b) * 0.5f;
                float side = G(mid.x + n.x * 2.5f, mid.z + n.z * 2.5f) < G(mid.x - n.x * 2.5f, mid.z - n.z * 2.5f) ? 1f : -1f;
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / 1.9f));
                Vector3 lastTop = Vector3.zero;
                bool haveLast = false;
                for (int i = 0; i < steps; i++)
                {
                    float t0 = (i + 0.08f) / steps, t1 = (i + 0.92f) / steps;
                    var p0 = Vector3.Lerp(a, b, t0); var p1 = Vector3.Lerp(a, b, t1);
                    p0.y = G(p0.x, p0.z) - 0.04f; p1.y = G(p1.x, p1.z) - 0.04f;
                    k.S("flagstone").Beam(p0, p1, 1.35f + (float)rnd.NextDouble() * 0.3f, 0.2f);
                    // Rope rail: a post every other flagstone, some leaning, some spans snapped.
                    if (i % 2 != 0) continue;
                    var pp = Vector3.Lerp(a, b, (float)i / steps) + n * side * 1.05f;
                    float g = G(pp.x, pp.z);
                    bool lean = rnd.NextDouble() < 0.25;
                    var foot = V(pp.x, g - 0.3f, pp.z);
                    var topP = V(pp.x, g + 1.0f, pp.z) + (lean ? n * side * 0.35f : Vector3.zero);
                    k.S("darkwood").Beam(foot, topP, 0.14f, 0.14f, d);
                    post++;
                    if (haveLast)
                    {
                        bool snapped = post % 3 == 0;
                        if (!snapped)
                        {
                            k.S("rope").Beam(lastTop - Vector3.up * 0.1f, topP - Vector3.up * 0.1f, 0.05f, 0.05f);
                            k.S("rope").Beam(lastTop - Vector3.up * 0.55f, topP - Vector3.up * 0.55f, 0.05f, 0.05f);
                        }
                        else // a broken end left hanging
                            k.S("rope").Beam(topP - Vector3.up * 0.1f, topP - Vector3.up * 0.9f + n * side * 0.2f, 0.05f, 0.05f);
                    }
                    lastTop = topP;
                    haveLast = true;
                    // Loose stones at the edge, small enough to step over.
                    if (rnd.NextDouble() < 0.5)
                    {
                        var q = Vector3.Lerp(a, b, (i + 0.5f) / steps) + n * side * 0.8f;
                        k.S("cliff").Rock(V(q.x, G(q.x, q.z) + 0.05f, q.z), V(0.35f, 0.25f, 0.3f), rnd.Next(), 0.4f, 5, 3);
                    }
                }
            }
            k.Finish();
        }

        // ---------------------------------------------------------------- jagged shards on the cliff
        static float TwinDistance(float x, float z)
        {
            float best = 1e9f;
            var t = HavenIsle.TwinTrail;
            for (int i = 0; i < t.Length - 1; i++)
                best = Mathf.Min(best, HavenIsle.DistToSegment(x, z, t[i].x, t[i].z, t[i + 1].x, t[i + 1].z, out _));
            best = Mathf.Min(best, HavenIsle.DistToSegment(x, z, 14.6f, -123.3f, 22.6f, -123.3f, out _)); // rope bridge
            return best;
        }

        static void Shards(Transform p)
        {
            var k = new Kit(p, "Cliff shards");
            var rnd = new System.Random(71);
            int placed = 0;
            for (int t = 0; t < 4000 && placed < 120; t++)
            {
                float x = -45f + (float)rnd.NextDouble() * 95f, z = -140f + (float)rnd.NextDouble() * 95f;
                float g = G(x, z);
                if (g < 2f) continue;
                float sx = G(x + 1f, z) - G(x - 1f, z), sz = G(x, z + 1f) - G(x, z - 1f);
                float slope = Mathf.Sqrt(sx * sx + sz * sz) * 0.5f;
                if (slope < 0.55f) continue;
                if (HavenIsle.TrailDistance(x, z, out _) < 3f) continue;
                if (HavenIsle.CastleDistance(x, z) < 3f) continue;
                if (TwinDistance(x, z) < 3f) continue;
                float w = 0.8f + (float)rnd.NextDouble() * 1.4f, h = 1.6f + (float)rnd.NextDouble() * 3.2f;
                k.S("cliff").Rock(V(x, g + h * 0.25f, z), V(w, h, w * 0.8f), rnd.Next(), 0.5f, 5, 4);
                placed++;
            }
            // Teeth at the bottom of the chasm under the rope bridge.
            for (int i = 0; i < 9; i++)
            {
                float x = 15.5f + i * 0.85f, z = -124.5f + (i % 3) * 1.0f;
                float g = G(x, z);
                k.S("basalt").Rock(V(x, g + 0.8f, z), V(0.6f, 2.2f + (i % 2), 0.6f), 90 + i, 0.5f, 5, 4);
            }
            k.Finish();
        }
    }
}
