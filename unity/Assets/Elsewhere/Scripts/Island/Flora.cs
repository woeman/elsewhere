using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The island's trees, drawn in code as stand-ins until Will's chosen Meshy trees arrive.
    /// Five kinds: oak, pine, birch, blossom and the rare fae tree with glowing caps.
    /// Trunks and branches are solid; crowns, ferns and flowers are soft (you can walk through leaves).
    /// To swap a kind for a real model, drop it in Resources/Models/Trees/&lt;Kind&gt;/&lt;Kind&gt;.glb
    /// (Oak, Pine, Birch, Blossom, Fae): every tree of that kind then uses it, with a trunk collider.
    /// Every tree also leaves an anchor that the fairies live around.
    /// </summary>
    public static class Flora
    {
        public enum Kind { Oak, Pine, Birch, Blossom, Fae }

        /// <summary>Places fairies can call home, in Unity coordinates, with how big the plant is.</summary>
        public static readonly List<(Vector3 at, float size, bool fae)> Anchors = new List<(Vector3, float, bool)>();

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float G(float x, float z) => HavenIsle.Height(x, z);

        static readonly Dictionary<Kind, GameObject> models = new Dictionary<Kind, GameObject>();
        static readonly HashSet<Kind> looked = new HashSet<Kind>();

        static GameObject Model(Kind kind)
        {
            if (looked.Add(kind)) models[kind] = Resources.Load<GameObject>("Models/Trees/" + kind + "/" + kind);
            return models.TryGetValue(kind, out var m) ? m : null;
        }

        /// <summary>Picks a kind for a scattered tree from a seed.</summary>
        public static Kind Pick(System.Random rnd, bool pine)
        {
            if (pine) return Kind.Pine;
            double r = rnd.NextDouble();
            if (r < 0.10) return Kind.Fae;
            if (r < 0.45) return Kind.Oak;
            if (r < 0.75) return Kind.Birch;
            return Kind.Blossom;
        }

        public static void Tree(Kit k, float x, float z, Kind kind, float s, int seed)
        {
            float g = G(x, z);
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float height = kind switch { Kind.Pine => 7f, Kind.Birch => 6f, Kind.Fae => 5.5f, Kind.Blossom => 4f, _ => 5.5f } * s;
            Anchors.Add((Build.U(x, g, z), height, kind == Kind.Fae));

            var model = Model(kind);
            if (model)
            {
                var go = Object.Instantiate(model, k.Root);
                go.name = kind + " tree";
                go.transform.position = Build.U(x, g - 0.2f, z);
                go.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                var b = Bounds(go);
                if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
                var trunk = go.AddComponent<CapsuleCollider>();
                trunk.radius = 0.35f * s / Mathf.Max(0.01f, go.transform.localScale.x);
                trunk.height = height * 0.6f / Mathf.Max(0.01f, go.transform.localScale.y);
                trunk.center = new Vector3(0f, trunk.height * 0.5f, 0f);
                Undergrowth(k, x, z, s, rnd);
                return;
            }

            switch (kind)
            {
                case Kind.Pine:
                {
                    k.S("bark").Tapered(V(x, g - 0.4f, z), 0.34f * s, 0.12f * s, 6.4f * s, 7);
                    for (int i = 0; i < 5; i++)
                    {
                        float r0 = (2.3f - i * 0.38f) * s * R(0.9f, 1.1f);
                        k.P("pine", "leaves").Cone(V(x + R(-.1f, .1f), g + (1.4f + i * 1.15f) * s, z + R(-.1f, .1f)), r0, 1.9f * s, 8);
                    }
                    break;
                }
                case Kind.Birch:
                {
                    int stems = rnd.NextDouble() < 0.5 ? 2 : 3;
                    for (int i = 0; i < stems; i++)
                    {
                        float a = i * Mathf.PI * 2f / stems + R(0f, 1f);
                        var top = V(x + Mathf.Cos(a) * 0.9f * s, g + 5.2f * s * R(0.85f, 1.05f), z + Mathf.Sin(a) * 0.9f * s);
                        k.S("birch").Beam(V(x, g - 0.3f, z), top, 0.2f * s, 0.2f * s);
                        for (int j = 0; j < 3; j++)
                            k.P("birchleaf", "leaves").Sphere(top + V(R(-.9f, .9f), R(-1.4f, .2f), R(-.9f, .9f)) * s, V(1.2f, 1.6f, 1.2f) * s * R(0.8f, 1.1f), 7, 4);
                    }
                    break;
                }
                case Kind.Blossom:
                {
                    var fork = V(x, g + 1.5f * s, z);
                    k.S("bark").Tapered(V(x, g - 0.3f, z), 0.28f * s, 0.2f * s, 1.9f * s, 7);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f + R(0f, .6f);
                        var tip = fork + V(Mathf.Cos(a) * 1.5f, R(1.2f, 1.8f), Mathf.Sin(a) * 1.5f) * s;
                        k.S("bark").Beam(fork, tip, 0.18f * s, 0.18f * s);
                        k.P("blossom", "leaves").Sphere(tip + V(0, 0.4f * s, 0), V(1.5f, 1.1f, 1.5f) * s * R(0.85f, 1.15f), 8, 4);
                    }
                    // Petals on the grass under it.
                    for (int i = 0; i < 6; i++)
                    {
                        float a = R(0f, 6.28f), r = R(0.6f, 2.4f) * s;
                        float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                        k.P("blossom", "petals").Cylinder(V(px, G(px, pz) + 0.02f, pz), R(0.15f, 0.3f), 0.03f, 6);
                    }
                    break;
                }
                case Kind.Fae:
                {
                    // A twisted trunk that swells at the root, a wide umbrella crown and glowing caps hung beneath it.
                    var prof = new[] { V2(0.75f, 0f), V2(0.45f, 0.5f), V2(0.32f, 1.6f), V2(0.4f, 3.0f), V2(0.25f, 4.2f), V2(0f, 4.4f) };
                    for (int i = 0; i < prof.Length; i++) prof[i] = new Vector2(prof[i].x * s, prof[i].y * s);
                    k.S("bark").Lathe(V(x, g - 0.3f, z), Quaternion.Euler(0f, R(0f, 360f), R(-4f, 4f)), Vector3.one, prof, 9);
                    var crownC = V(x, g + 4.6f * s, z);
                    k.P("faeleaf", "leaves").Lathe(crownC, new[] { V2(0f, -0.5f * s), V2(3.6f * s, -0.2f * s), V2(3.3f * s, 0.6f * s), V2(1.8f * s, 1.5f * s), V2(0f, 1.8f * s) }, 12);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 0.7f + R(0f, .4f), r = R(1.2f, 3.1f) * s;
                        var hang = crownC + V(Mathf.Cos(a) * r, -0.5f * s, Mathf.Sin(a) * r);
                        var drop = hang - V(0, R(0.5f, 1.6f) * s, 0);
                        k.P("faeleaf", "vines").Beam(hang, drop, 0.04f, 0.04f);
                        k.P("glowcap", "glowing caps").Sphere(drop, V(0.22f, 0.16f, 0.22f) * s, 6, 3);
                    }
                    Build.PointLight(k.Root, "Fae tree glow", Build.U(x, g + 3.2f * s, z), new Color(.55f, .95f, 1f), 9f, 1.4f, true);
                    break;
                }
                default: // Oak
                {
                    k.S("bark").Tapered(V(x, g - 0.4f, z), 0.48f * s, 0.3f * s, 3.0f * s, 8);
                    var top = V(x, g + 2.6f * s, z);
                    k.P("leaf", "leaves").Sphere(top + V(0, 1.6f * s, 0), V(2.1f, 1.6f, 2.1f) * s, 8, 4);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 1.57f + R(0f, .8f);
                        var tip = top + V(Mathf.Cos(a) * 1.9f, R(0.8f, 1.5f), Mathf.Sin(a) * 1.9f) * s;
                        k.S("bark").Beam(top, tip, 0.2f * s, 0.2f * s);
                        k.P("leaf", "leaves").Sphere(tip + V(0, 0.3f * s, 0), V(1.5f, 1.15f, 1.5f) * s * R(0.85f, 1.15f), 7, 4);
                    }
                    break;
                }
            }
            Undergrowth(k, x, z, s, rnd);
        }

        /// <summary>Ferns, a few flowers and, now and then, a ring of glowing mushrooms at a tree's foot.</summary>
        static void Undergrowth(Kit k, float x, float z, float s, System.Random rnd)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int ferns = rnd.Next(2, 5);
            for (int i = 0; i < ferns; i++)
            {
                float a = R(0f, 6.28f), r = R(1.0f, 2.2f) * s;
                float fx = x + Mathf.Cos(a) * r, fz = z + Mathf.Sin(a) * r;
                k.P("fern", "ferns").Cone(V(fx, G(fx, fz) - 0.05f, fz), R(0.35f, 0.6f), R(0.4f, 0.8f), 6);
            }
            if (rnd.NextDouble() < 0.35)
            {
                float a0 = R(0f, 6.28f), cx = x + Mathf.Cos(a0) * 2.4f * s, cz = z + Mathf.Sin(a0) * 2.4f * s;
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f, mx = cx + Mathf.Cos(a) * 0.7f, mz = cz + Mathf.Sin(a) * 0.7f, mg = G(mx, mz);
                    k.P("bone", "mushrooms").Cylinder(V(mx, mg - 0.02f, mz), 0.035f, 0.18f, 5);
                    k.P("glowcap", "mushrooms").Sphere(V(mx, mg + 0.2f, mz), V(0.12f, 0.06f, 0.12f), 6, 3);
                }
                Anchors.Add((Build.U(cx, G(cx, cz), cz), 1.2f, true));
            }
        }

        static Vector2 V2(float x, float y) => new Vector2(x, y);

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
