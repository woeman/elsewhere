using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Pale;
using static Elsewhere.Welkin.WelkinNoise;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// Haven Isle seen from the dragon: a low-poly stand-in (the real island is its own scene) with the
    /// castle and its spired towers and lit windows, the cathedral spire, the feasting hall and the jetty.
    /// Flat-shaded facets coloured from the Pale's palette texture, so one material draws the ground.
    /// </summary>
    public static class WelkinIsle
    {
        public static Transform Build(Transform parent)
        {
            var root = new GameObject("Haven Isle (from the air)").transform;
            root.SetParent(parent, false);

            // Ground.
            var ground = new PaleMesh();
            Color sand = WelkinArt.Hex(WelkinArt.IsleSand), grass = WelkinArt.Hex(WelkinArt.IsleGrass), rock = WelkinArt.Hex(WelkinArt.IsleRock);
            const int N = 120; float size = WelkinArt.IsleR * 2.4f, step = size / N, h0 = -size / 2;
            Vector3 P(int i, int j) { float x = h0 + i * step, z = h0 + j * step; return new Vector3(x, IsleH(x, z), z); }
            Color Col(Vector3 a, Vector3 b, Vector3 c)
            {
                var m = (a + b + c) / 3f;
                float slope = Mathf.Abs(IsleH(m.x + 3, m.z) - m.y) + Mathf.Abs(IsleH(m.x, m.z + 3) - m.y);
                return Color.Lerp(m.y < 4 ? sand : grass, rock, Mathf.Clamp01((slope - 1.6f) / 2.5f));
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), c = P(i, j + 1), d = P(i + 1, j + 1);
                    if (a.y < -15 && b.y < -15 && c.y < -15 && d.y < -15) continue;   // open sea: the sea shader draws it
                    ground.Tri(a, c, b, Col(a, c, b));
                    ground.Tri(b, c, d, Col(b, c, d));
                }
            var atlas = WelkinDragon.Lit("#ffffff", 0.05f);
            atlas.SetTexture("_BaseMap", Palette.Texture); atlas.mainTexture = Palette.Texture;
            atlas.SetFloat("_EnvironmentReflections", 0);
            var g = ground.Make(root, "Ground", atlas);
            g.GetComponent<MeshRenderer>().receiveShadows = true;

            var stone = WelkinDragon.Lit(WelkinArt.IsleStone, 0.1f);
            var roof = WelkinDragon.Lit(WelkinArt.IsleRoof, 0.3f);
            var win = WelkinDragon.Lit("#000000", 0.5f, 0f, WelkinArt.IsleWindow, 3f);
            var wood = WelkinDragon.Lit(WelkinArt.IsleWood, 0.1f);
            var stoneMb = new MeshBuilder(); var roofMb = new MeshBuilder(); var winMb = new MeshBuilder(); var woodMb = new MeshBuilder();
            void Box(MeshBuilder mb, float x, float y, float z, float w, float h, float d) => mb.Slab(x - w / 2, x + w / 2, z - d / 2, z + d / 2, y - h / 2, y + h / 2);

            float gy = IsleH(0, -30) - 2;
            Box(stoneMb, 0, gy + 15, -30, 34, 30, 26);   // the keep
            foreach (var (dx, dz) in new[] { (-22f, -48f), (22f, -48f), (-22f, -12f), (22f, -12f) })
            {
                stoneMb.Tapered(new Vector3(dx, gy, dz), 7f, 6f, 44f, 12);
                roofMb.Cone(new Vector3(dx, gy + 44, dz), 7.5f, 22f, 12);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f;
                    Box(winMb, dx + Mathf.Sin(a) * 6.6f, gy + 28 + k * 4, dz + Mathf.Cos(a) * 6.6f, 1.2f, 2.4f, 1.2f);
                }
            }
            stoneMb.Tapered(new Vector3(0, gy, -30), 4f, 3f, 60f, 8);    // cathedral spire
            roofMb.Cone(new Vector3(0, gy + 60, -30), 4.5f, 40f, 8);
            float hy = IsleH(48, 20);
            Box(stoneMb, 48, hy + 4, 20, 22, 12, 44);                   // the feasting hall
            roofMb.GableRoof(37, 59, -2, 42, hy + 10, 11, 0.6f, false);
            for (int k = 0; k < 5; k++) Box(winMb, 59.2f, hy + 6, 4 + k * 8, 0.4f, 3, 1.6f);
            // The jetty on the south shore, the shared waterside start for the roaming worlds.
            float jz = WelkinArt.IsleR * 0.95f;
            Box(woodMb, 30, 1.6f, jz + 25, 6, 1, 70);
            for (int k = 0; k < 8; k++) { woodMb.Cylinder(new Vector3(27, -5, jz - 6 + k * 9), 0.4f, 8, 6); woodMb.Cylinder(new Vector3(33, -5, jz - 6 + k * 9), 0.4f, 8, 6); }

            Make(root, "Castle stone", stoneMb, stone);
            Make(root, "Roofs", roofMb, roof);
            Make(root, "Lit windows", winMb, win);
            Make(root, "Jetty", woodMb, wood);
            return root;
        }

        static void Make(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
