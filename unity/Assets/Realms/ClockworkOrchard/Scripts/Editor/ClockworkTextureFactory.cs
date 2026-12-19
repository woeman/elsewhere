#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard.Editor
{
    /// <summary>
    /// Generates smooth 512x512 procedural textures and tangent-space normal maps for
    /// The Clockwork Orchard (brushed brass filigree, velvet orchard earth, ornate enamel watch dial,
    /// weathered garden stone, and automaton porcelain). Zero pixel art; trilinear filtered.
    /// </summary>
    public static class ClockworkTextureFactory
    {
        public struct TextureBundle
        {
            public Texture2D BrassAlbedo, BrassNormal;
            public Texture2D EarthAlbedo, EarthNormal;
            public Texture2D StoneAlbedo, StoneNormal;
            public Texture2D WatchDialAlbedo;
            public Texture2D PorcelainAlbedo, PorcelainNormal;
        }

        public static TextureBundle GenerateAll(string texDir)
        {
            Directory.CreateDirectory(texDir);
            var b = new TextureBundle();

            BuildBrassPair(texDir, "T_OrchardBrass", 512, out b.BrassAlbedo, out b.BrassNormal);
            BuildEarthPair(texDir, "T_OrchardEarth", 512, out b.EarthAlbedo, out b.EarthNormal);
            BuildStonePair(texDir, "T_OrchardStone", 512, out b.StoneAlbedo, out b.StoneNormal);
            b.WatchDialAlbedo = BuildWatchDial(texDir, "T_WatchDial", 512);
            BuildPorcelainPair(texDir, "T_AutomatonPorcelain", 512, out b.PorcelainAlbedo, out b.PorcelainNormal);

            return b;
        }

        static void BuildBrassPair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float brushed = TileFbm(u * 16f, v * 3f, 3, 21.4f);
                    float tarnish = TileFbm(u * 5f, v * 5f, 4, 63.2f);
                    float scroll = Mathf.Sin((u * 6f + Mathf.Sin(v * Mathf.PI * 4f) * 0.25f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float groove = Mathf.SmoothStep(0.84f, 0.96f, scroll);

                    Color brass = Color.Lerp(new Color(0.58f, 0.39f, 0.16f), new Color(0.92f, 0.72f, 0.34f), brushed);
                    Color verdigris = new Color(0.18f, 0.48f, 0.42f);
                    float ox = Mathf.SmoothStep(0.56f, 0.84f, tarnish);
                    Color c = Color.Lerp(brass, verdigris, ox * 0.52f);
                    c = Color.Lerp(c, new Color(0.32f, 0.21f, 0.10f), groove * 0.48f);

                    height[y * size + x] = Mathf.Clamp01(0.55f + brushed * 0.18f - groove * 0.28f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 2.8f);
        }

        static void BuildEarthPair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n1 = TileFbm(u * 4f, v * 4f, 4, 14.1f);
                    float n2 = TileFbm(u * 12f, v * 12f, 3, 77.8f);

                    Color darkSoil = new Color(0.10f, 0.08f, 0.15f);
                    Color plumMoss = new Color(0.22f, 0.14f, 0.26f);
                    Color warmMoss = new Color(0.24f, 0.28f, 0.22f);
                    Color c = Color.Lerp(darkSoil, plumMoss, n1);
                    c = Color.Lerp(c, warmMoss, Mathf.SmoothStep(0.52f, 0.82f, n2) * 0.48f);

                    float petal = Mathf.SmoothStep(0.84f, 0.94f, TileFbm(u * 18f, v * 18f, 2, 131.5f));
                    c = Color.Lerp(c, new Color(0.82f, 0.56f, 0.22f), petal * 0.55f);

                    height[y * size + x] = Mathf.Clamp01(0.45f + n1 * 0.35f + n2 * 0.20f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 2.4f);
        }

        static void BuildStonePair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n1 = TileFbm(u * 5f, v * 5f, 4, 38.6f);
                    float vein = Mathf.SmoothStep(0.68f, 0.84f, TileFbm(u * 8f + n1 * 0.6f, v * 8f, 3, 95.3f));
                    Color stone = Color.Lerp(new Color(0.18f, 0.14f, 0.22f), new Color(0.32f, 0.25f, 0.34f), n1);
                    Color goldVein = new Color(0.76f, 0.54f, 0.24f);
                    Color c = Color.Lerp(stone, goldVein, vein * 0.42f);

                    height[y * size + x] = Mathf.Clamp01(0.5f + n1 * 0.32f - vein * 0.12f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 2.5f);
        }

        static Texture2D BuildWatchDial(string dir, string baseName, int size)
        {
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y / (float)size - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)size - 0.5f) * 2f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u) + Mathf.PI;

                    Color cream = Color.Lerp(new Color(0.98f, 0.93f, 0.78f), new Color(0.76f, 0.96f, 0.94f), Mathf.Clamp01(r * 0.45f));
                    Color brass = new Color(0.76f, 0.54f, 0.20f);
                    Color ink   = new Color(0.14f, 0.08f, 0.22f);

                    float outerRim = Mathf.SmoothStep(0.86f, 0.92f, r);
                    float chapterRing = Mathf.SmoothStep(0.025f, 0.005f, Mathf.Abs(r - 0.72f))
                                      + Mathf.SmoothStep(0.018f, 0.004f, Mathf.Abs(r - 0.54f));

                    float hourWave = Mathf.Abs(Mathf.Sin(ang * 6f));
                    float hourTick = Mathf.SmoothStep(0.14f, 0.03f, hourWave) * (r > 0.56f && r < 0.82f ? 1f : 0f);

                    float minWave = Mathf.Abs(Mathf.Sin(ang * 30f));
                    float minTick = Mathf.SmoothStep(0.22f, 0.05f, minWave) * (r > 0.73f && r < 0.81f ? 0.65f : 0f);

                    float guilloche = Mathf.Sin(r * 28f + Mathf.Sin(ang * 12f) * 0.8f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(cream, cream * 0.90f, guilloche * (r < 0.52f ? 0.35f : 0f));
                    c = Color.Lerp(c, ink, Mathf.Clamp01(hourTick + minTick));
                    c = Color.Lerp(c, brass, Mathf.Clamp01(chapterRing + outerRim));
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }
            return SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
        }

        static void BuildPorcelainPair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n = TileFbm(u * 6f, v * 6f, 3, 55.2f);
                    float crack = Mathf.SmoothStep(0.03f, 0.005f, Mathf.Abs(TileFbm(u * 4f, v * 4f, 3, 19.8f) - 0.5f));
                    Color ivory = Color.Lerp(new Color(0.84f, 0.79f, 0.71f), new Color(0.95f, 0.92f, 0.86f), n);
                    Color gold = new Color(0.88f, 0.66f, 0.28f);
                    Color c = Color.Lerp(ivory, gold, crack * 0.72f);
                    height[y * size + x] = 0.5f + n * 0.1f - crack * 0.12f;
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }
            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 1.8f);
        }

        static Texture2D SaveTexture(string assetPath, int size, Color[] pixels, bool isNormal)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, isNormal);
            tex.SetPixels(pixels);
            tex.Apply(true);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (imp != null)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static Texture2D SaveNormalFromHeight(string assetPath, int size, float[] height, float strength)
        {
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (height[y * size + xp] - height[y * size + xm]) * strength;
                    float dy = (height[yp * size + x] - height[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    cols[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            return SaveTexture(assetPath, size, cols, true);
        }

        static float TileFbm(float x, float y, int octaves, float seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float v = SmoothPeriodicNoise(x * freq, y * freq, Mathf.RoundToInt(4 * freq), seed + i * 17.3f);
                sum += v * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        static float SmoothPeriodicNoise(float x, float y, int period, float seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float ux = xf * xf * (3f - 2f * xf);
            float uy = yf * yf * (3f - 2f * yf);

            int x0 = ((xi % period) + period) % period;
            int y0 = ((yi % period) + period) % period;
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;

            float a = Hash(x0, y0, seed);
            float b = Hash(x1, y0, seed);
            float c = Hash(x0, y1, seed);
            float d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        static float Hash(int x, int y, float seed)
        {
            float h = Mathf.Sin(x * 127.1f + y * 311.7f + seed * 74.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }
    }
}
#endif
