using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The launch pad east of the cornfield (Will, 18 Dec 2026: "a little helipad that I can launch my
    /// spaceship from"): a raised round concrete pad with a painted ring and H, edge lights and a
    /// windsock, and the spaceship parked on it. Island-file coordinates, like the rest of the island.
    /// </summary>
    public static class LaunchPad
    {
        public const float X = 68f, Z = 22f, Radius = 7f;
        /// <summary>The pad's surface height.</summary>
        public static float Top => HavenIsle.Height(X, Z) + 0.42f;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            var k = new Kit(parent, "Launch pad");
            float g = HavenIsle.Height(X, Z), top = Top;
            // The pad: a low drum with a chamfered edge, sunk into the grass.
            k.S("slate").Lathe(V(X, 0, Z), new[]
            {
                new Vector2(0f, top), new Vector2(Radius - 0.25f, top), new Vector2(Radius, top - 0.18f),
                new Vector2(Radius + 0.05f, g - 0.6f), new Vector2(0f, g - 0.6f)
            }, 32);
            // Painted markings, laid just on the surface: an outer ring and an H.
            var paint = k.P("trim", "painted line");
            paint.Ring(V(X, top - 0.02f, Z), Radius - 0.8f, Radius - 1.2f, 0.04f, 40);
            paint.Slab(X - 2.2f, X - 1.5f, Z - 2.6f, Z + 2.6f, top + 0.005f, top + 0.02f);
            paint.Slab(X + 1.5f, X + 2.2f, Z - 2.6f, Z + 2.6f, top + 0.005f, top + 0.02f);
            paint.Slab(X - 1.5f, X + 1.5f, Z - 0.35f, Z + 0.35f, top + 0.005f, top + 0.02f);
            // Edge lights.
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                k.P("lantern", "small lamp").Sphere(V(X + Mathf.Cos(a) * (Radius - 0.4f), top + 0.08f, Z + Mathf.Sin(a) * (Radius - 0.4f)), 0.12f, 6, 4);
            }
            // A windsock on a pole beside the pad.
            float wx = X + Radius + 2.5f, wz = Z - 3f, wg = HavenIsle.Height(wx, wz);
            k.S("iron").Cylinder(V(wx, wg - 0.3f, wz), 0.07f, 5.3f, 6);
            k.P("barnred", "cloth").Tapered(V(wx + 0.1f, wg + 4.6f, wz), 0.35f, 0.15f, 1.6f, 8);
            k.Finish();

            var lamps = Build.Group(parent, "Launch pad lights");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Build.PointLight(lamps, "Pad light", Build.U(X + Mathf.Cos(a) * (Radius - 0.4f), top + 0.6f, Z + Mathf.Sin(a) * (Radius - 0.4f)),
                    new Color(1f, 0.8f, 0.5f), 6f, 1.2f, false);
            }

            Spaceship.Make(parent, Build.U(X, top, Z), 200f);
        }
    }
}
