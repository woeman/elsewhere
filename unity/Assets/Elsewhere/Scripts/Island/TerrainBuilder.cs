using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Builds the island ground as one flat-shaded low-poly mesh (facets, never blocks) with a
    /// MeshCollider made from the very same triangles, so you stand exactly on what you see.
    /// Each facet's colour comes from a small texture (one pixel per facet) that is repainted
    /// when the theme changes.
    /// </summary>
    public class TerrainBuilder
    {
        const float X0 = -150f, X1 = 150f, Z0 = -192f, Z1 = 142f; // island file coordinates
        const float Step = 1.25f;

        int nx, nz;
        float[,] h;
        Texture2D tex;

        public GameObject Build(Transform parent)
        {
            nx = Mathf.RoundToInt((X1 - X0) / Step);
            nz = Mathf.RoundToInt((Z1 - Z0) / Step);
            h = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                    h[i, j] = HavenIsle.Height(X0 + i * Step, Z0 + j * Step);

            var mb = Elsewhere.Build.Three();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = X0 + i * Step, z = Z0 + j * Step;
                    var a = new Vector3(x, h[i, j], z);
                    var b = new Vector3(x + Step, h[i + 1, j], z);
                    var c = new Vector3(x, h[i, j + 1], z + Step);
                    var d = new Vector3(x + Step, h[i + 1, j + 1], z + Step);
                    mb.CurrentUV = new Vector2((i + 0.5f) / nx, (j + 0.5f) / nz);
                    var below = (a + b + c + d) * 0.25f + Vector3.down * 5f;
                    // Alternate the diagonal so the facets don't line up in stripes.
                    if (((i + j) & 1) == 0) { mb.TriOut(a, c, b, below); mb.TriOut(b, c, d, below); }
                    else { mb.TriOut(a, c, d, below); mb.TriOut(a, d, b, below); }
                }

            tex = new Texture2D(nx, nz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Haven Isle ground colours" };
            Paint(Mats.Current);

            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            var mesh = mb.ToMesh("Haven Isle ground");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Textured("Haven Isle ground", tex);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Look.Changed += Paint;
            return go;
        }

        public void Unhook() => Look.Changed -= Paint;

        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        void Paint(Theme theme)
        {
            // Palettes: grass, dry grass, sand, rock, dark rock, snow, path, soil.
            Color grass, dry, sand, rock, dark, snow, path, soil, seabed;
            switch (theme)
            {
                case Theme.GothicNight:
                    grass = new Color(0.13f, 0.20f, 0.17f); dry = new Color(0.24f, 0.24f, 0.18f); sand = new Color(0.36f, 0.34f, 0.30f);
                    rock = new Color(0.22f, 0.21f, 0.24f); dark = new Color(0.11f, 0.10f, 0.13f); snow = new Color(0.55f, 0.60f, 0.65f);
                    path = new Color(0.42f, 0.40f, 0.38f); soil = new Color(0.17f, 0.13f, 0.11f); seabed = new Color(0.06f, 0.10f, 0.12f);
                    break;
                case Theme.SunnyFarm:
                    grass = new Color(0.36f, 0.62f, 0.26f); dry = new Color(0.72f, 0.66f, 0.38f); sand = new Color(0.90f, 0.82f, 0.62f);
                    rock = new Color(0.50f, 0.46f, 0.42f); dark = new Color(0.32f, 0.30f, 0.30f); snow = new Color(0.92f, 0.92f, 0.90f);
                    path = new Color(0.80f, 0.70f, 0.52f); soil = new Color(0.45f, 0.32f, 0.20f); seabed = new Color(0.30f, 0.50f, 0.50f);
                    break;
                default:
                    grass = new Color(0.20f, 0.65f, 0.55f); dry = new Color(0.85f, 0.45f, 0.20f); sand = new Color(0.95f, 0.70f, 0.85f);
                    rock = new Color(0.40f, 0.22f, 0.55f); dark = new Color(0.20f, 0.08f, 0.30f); snow = new Color(0.85f, 0.80f, 1.00f);
                    path = new Color(1.00f, 0.80f, 0.35f); soil = new Color(0.40f, 0.15f, 0.35f); seabed = new Color(0.10f, 0.10f, 0.35f);
                    break;
            }

            var px = new Color32[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = X0 + (i + 0.5f) * Step, z = Z0 + (j + 0.5f) * Step;
                    float y = (h[i, j] + h[i + 1, j] + h[i, j + 1] + h[i + 1, j + 1]) * 0.25f;
                    float lo = Mathf.Min(Mathf.Min(h[i, j], h[i + 1, j]), Mathf.Min(h[i, j + 1], h[i + 1, j + 1]));
                    float hi = Mathf.Max(Mathf.Max(h[i, j], h[i + 1, j]), Mathf.Max(h[i, j + 1], h[i + 1, j + 1]));
                    float slope = (hi - lo) / Step;
                    // A little per-facet variation so it reads as hand-cut facets.
                    float v = Mathf.Abs(Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.5453f) % 1f;

                    Color c;
                    if (y < -0.3f) c = seabed;
                    else if (y < 0.95f) c = Mix(sand, grass, (y - 0.6f) / 0.35f);
                    else c = Mix(grass, dry, v * 0.25f);

                    // Fields: dry gold for wheat, darker soil for the vineyard and the potager.
                    if (x > -66.5f && x < -14.5f && z > 10 && z < 54) c = Mix(c, dry, 0.65f);
                    if (x > 27 && x < 67 && z > -58 && z < -28) c = Mix(c, soil, 0.35f);
                    if (x > 8 && x < 58 && z > 10 && z < 50) c = Mix(c, soil, 0.4f);

                    // Mountains: rock on steep faces, darker in the jagged cliff, snow on high flats.
                    if (y > 9f) c = Mix(c, rock, (y - 9f) / 6f);
                    if (slope > 0.75f) c = Mix(rock, dark, v * 0.6f + (slope > 1.6f ? 0.3f : 0f));
                    if (y > 21f && slope < 0.55f) c = Mix(c, snow, (y - 21f) / 4f);

                    // Trails stay clear and readable.
                    float td = HavenIsle.TrailDistance(x, z, out _);
                    if (td < 1.3f && z < -45f) c = Mix(c, path, 0.85f);

                    c = c * (0.92f + 0.16f * v);
                    c.a = 1f;
                    px[j * nx + i] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
        }
    }
}
