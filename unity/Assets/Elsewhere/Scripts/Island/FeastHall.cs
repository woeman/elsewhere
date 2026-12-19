using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Turns the great hall into a feasting hall (Will, 18 Dec 2026: "I have a feasting hall in my
    /// castle... I want her in my feasting castle"): two more tables by the doors, a feast laid on every
    /// table, ale barrels in the corner and banners on the walls. The beer maid lives in BeerMaid.cs.
    /// Island (three) coordinates, like CastleBuilder; the hall floor is CastleFloor.
    /// </summary>
    public static class FeastHall
    {
        static float F => HavenIsle.CastleFloor;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            var k = new Kit(parent, "Feasting hall");
            var wood = k.S("darkwood");
            // Two shorter tables either side of the doorway path, with benches.
            foreach (var (x0, x1) in new[] { (-11.4f, -7.4f), (-2.6f, 2.6f) })
            {
                wood.Slab(x0, x1, -123.2f, -122.0f, F + 0.75f, F + 0.85f);
                foreach (float lx in new[] { x0 + 0.3f, x1 - 0.3f })
                    foreach (float lz in new[] { -123.0f, -122.2f })
                        wood.Cylinder(V(lx, F, lz), 0.07f, 0.75f, 5);
                foreach (float bz in new[] { -124.0f, -121.3f })
                {
                    wood.Slab(x0, x1, bz - 0.2f, bz + 0.2f, F + 0.42f, F + 0.5f);
                    foreach (float lx in new[] { x0 + 0.3f, x1 - 0.3f }) wood.Cylinder(V(lx, F, bz), 0.06f, 0.42f, 5);
                }
                Feast(k, x0, x1, -122.6f, (int)(x0 * 7));
            }
            Feast(k, -9f, -1f, -127f, 3);

            // Ale barrels on their sides in the south-west corner, and one standing.
            var barrel = k.S("wood");
            var hoops = k.S("iron");
            foreach (var (bx, bz) in new[] { (-11.0f, -132.6f), (-9.9f, -132.6f) })
            {
                barrel.Lathe(V(bx, F + 0.42f, bz + 0.5f), Quaternion.Euler(90, 0, 0), Vector3.one, new[]
                    { new Vector2(0f, 0f), new Vector2(0.36f, 0f), new Vector2(0.44f, 0.5f), new Vector2(0.36f, 1f), new Vector2(0f, 1f) }, 12);
                hoops.Ring(V(bx, F + 0.42f, bz + 0.2f), 0.43f, 0.4f, 0.05f, 12);
            }
            barrel.Lathe(V(-10.45f, F, -131.6f), new[]
                { new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.42f, 0.5f), new Vector2(0.34f, 1f), new Vector2(0f, 1f) }, 12);
            k.S("iron").Cylinder(V(-10.45f, F + 0.4f, -131.2f), 0.04f, 0.08f, 5); // tap

            // Banners down the walls between the windows.
            var banner = k.P("banner", "hanging cloth");
            var gold = k.P("gold", "embroidery");
            foreach (float bx in new[] { -13.5f, -8.0f, -2.4f, 1.8f })
            {
                banner.Slab(bx - 0.6f, bx + 0.6f, -121.05f, -121.0f, F + 2.2f, F + 5.2f);
                gold.Slab(bx - 0.15f, bx + 0.15f, -121.08f, -121.04f, F + 3.4f, F + 4.4f);
            }
            foreach (float bx in new[] { -12.5f, -9.5f, -1.5f })
            {
                banner.Slab(bx - 0.6f, bx + 0.6f, -133.0f, -132.95f, F + 2.6f, F + 5.6f);
                gold.Slab(bx - 0.15f, bx + 0.15f, -132.99f, -132.94f, F + 3.8f, F + 4.8f);
            }
            k.Finish();

            BeerMaid.Make(parent);
        }

        /// <summary>A feast down a table: platters, a roast, bread, apples, candles and tankards.</summary>
        static void Feast(Kit k, float x0, float x1, float z, int seed)
        {
            float top = F + 0.85f;
            var rng = new System.Random(seed + 101);
            var plate = k.P("gold", "tableware");
            var food = k.P("hide", "roast");
            var bread = k.P("wheat", "bread");
            var fruit = k.P("barnred", "apples");
            var mug = k.P("wood", "tankards");
            var foam = k.P("foam", "ale froth");
            var candle = k.P("lantern", "candles");
            int n = Mathf.Max(2, (int)((x1 - x0) / 1.6f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0 + 0.6f, x1 - 0.6f, n == 1 ? 0.5f : i / (float)(n - 1));
                switch (i % 3)
                {
                    case 0:
                        plate.Cylinder(V(x, top, z), 0.32f, 0.03f, 12);
                        food.Sphere(V(x, top + 0.13f, z), new Vector3(0.22f, 0.12f, 0.15f), 10, 6);
                        food.Beam(V(x + 0.15f, top + 0.12f, z), V(x + 0.32f, top + 0.2f, z + 0.03f), 0.04f, 0.04f);
                        break;
                    case 1:
                        bread.Sphere(V(x - 0.1f, top + 0.07f, z + 0.05f), new Vector3(0.16f, 0.07f, 0.09f), 8, 5);
                        bread.Sphere(V(x + 0.15f, top + 0.06f, z - 0.08f), new Vector3(0.12f, 0.06f, 0.08f), 8, 5);
                        break;
                    default:
                        plate.Cylinder(V(x, top, z), 0.22f, 0.03f, 10);
                        for (int a = 0; a < 4; a++) fruit.Sphere(V(x + (a - 1.5f) * 0.07f, top + 0.07f, z + ((a & 1) * 0.08f - 0.04f)), 0.05f, 6, 4);
                        break;
                }
                foreach (float side in new[] { -0.42f, 0.42f })
                {
                    float mx = x + (float)(rng.NextDouble() - 0.5) * 0.5f;
                    mug.Cylinder(V(mx, top, z + side), 0.07f, 0.18f, 8);
                    foam.Sphere(V(mx, top + 0.19f, z + side), new Vector3(0.075f, 0.035f, 0.075f), 8, 4);
                }
                if (i % 2 == 1) candle.Cylinder(V(x + 0.6f, top, z), 0.03f, 0.25f, 5);
            }
        }
    }
}
