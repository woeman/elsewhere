#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral.Editor
{
    /// <summary>
    /// Generates smooth 512x512 procedural textures and tangent-space normal maps
    /// for The Drowned Cathedral. Zero pixel art; smooth trilinear filtering everywhere.
    /// </summary>
    public static class DrownedTextureFactory
    {
        public struct TextureBundle
        {
            public Texture2D StoneAlbedo, StoneNormal;
            public Texture2D MosaicAlbedo, MosaicNormal;
            public Texture2D BronzeAlbedo, BronzeNormal;
            public Texture2D StainedGlassAlbedo;
            public Texture2D CryptAlbedo, CryptNormal;
        }

        public static TextureBundle GenerateAll(string texDir)
        {
            Directory.CreateDirectory(texDir);
            var b = new TextureBundle();

            BuildStonePair(texDir, "T_CathedralStone", 512,
                new Color(0.16f, 0.14f, 0.24f), new Color(0.27f, 0.23f, 0.39f), new Color(0.08f, 0.14f, 0.17f),
                out b.StoneAlbedo, out b.StoneNormal);

            BuildMosaicPair(texDir, "T_NaveMosaic", 512, out b.MosaicAlbedo, out b.MosaicNormal);

            BuildBronzePair(texDir, "T_BellBronze", 512, out b.BronzeAlbedo, out b.BronzeNormal);

            b.StainedGlassAlbedo = BuildStainedGlass(texDir, "T_StainedGlass", 512);

            BuildStonePair(texDir, "T_CryptStone", 512,
                new Color(0.09f, 0.09f, 0.15f), new Color(0.18f, 0.16f, 0.27f), new Color(0.11f, 0.26f, 0.29f),
                out b.CryptAlbedo, out b.CryptNormal);

            return b;
        }

        static void BuildStonePair(string dir, string baseName, int size, Color darkCol, Color lightCol, Color mossTint,
            out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n1 = TileFbm(u * 4f, v * 4f, 4, 17.3f);
                    float n2 = TileFbm(u * 10f, v * 10f, 3, 51.9f);
                    // Soft organic ashlar courses with gently weathered joints (never hard voxel edges)
                    float courseY = Mathf.Sin(v * Mathf.PI * 8f);
                    float jointH = Mathf.SmoothStep(0f, 1f, Mathf.Abs(courseY));
                    float rowOffset = (Mathf.FloorToInt(v * 4f) % 2) * 0.5f;
                    float jointV = Mathf.SmoothStep(0f, 1f, Mathf.Abs(Mathf.Sin((u + rowOffset) * Mathf.PI * 4f)));
                    float bevel = Mathf.Lerp(0.72f, 1.0f, jointH * jointV);

                    float hVal = Mathf.Clamp01(bevel * (0.58f + 0.30f * n1 + 0.12f * n2));
                    height[y * size + x] = hVal;

                    Color c = Color.Lerp(darkCol, lightCol, n1 * 0.72f + n2 * 0.28f);
                    // Damp lichen / verdigris in recessed damp streaks
                    float damp = Mathf.SmoothStep(0.56f, 0.85f, TileFbm(u * 3f + 2.1f, v * 6f, 3, 91.1f));
                    c = Color.Lerp(c, mossTint, damp * 0.42f);
                    c *= Mathf.Lerp(0.68f, 1.08f, bevel);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 3.2f);
        }

        static void BuildMosaicPair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float gx = Mathf.Repeat(u * 3f, 1f) - 0.5f;
                    float gy = Mathf.Repeat(v * 3f, 1f) - 0.5f;
                    float r = Mathf.Sqrt(gx * gx + gy * gy);
                    float ang = Mathf.Atan2(gy, gx);

                    // Flowing gothic rosette stone medallion inlays
                    float rosette = Mathf.Abs(Mathf.Sin(ang * 4f)) * 0.16f + 0.22f;
                    float ring = Mathf.SmoothStep(0.03f, 0.0f, Mathf.Abs(r - rosette))
                               + Mathf.SmoothStep(0.025f, 0.0f, Mathf.Abs(r - 0.42f));
                    float n = TileFbm(u * 6f, v * 6f, 4, 29.4f);

                    Color stone = Color.Lerp(new Color(0.11f, 0.10f, 0.19f), new Color(0.24f, 0.20f, 0.36f), n);
                    Color inlay = Color.Lerp(new Color(0.42f, 0.26f, 0.64f), new Color(0.26f, 0.62f, 0.68f), Mathf.Sin((u + v) * Mathf.PI * 2f) * 0.5f + 0.5f);
                    Color c = Color.Lerp(stone, inlay, Mathf.Clamp01(ring) * 0.68f);

                    height[y * size + x] = Mathf.Clamp01(0.55f + n * 0.28f - ring * 0.18f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 2.8f);
        }

        static void BuildBronzePair(string dir, string baseName, int size, out Texture2D albedo, out Texture2D normal)
        {
            var height = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float brushed = TileFbm(u * 14f, v * 3f, 3, 44.2f);
                    float patina = TileFbm(u * 5f, v * 5f, 4, 83.7f);
                    float band = Mathf.Exp(-Mathf.Pow((Mathf.Repeat(v * 3f, 1f) - 0.5f) * 14f, 2f));

                    Color bronze = Color.Lerp(new Color(0.36f, 0.27f, 0.16f), new Color(0.68f, 0.54f, 0.31f), brushed);
                    Color verdigris = new Color(0.18f, 0.52f, 0.48f);
                    float ox = Mathf.SmoothStep(0.50f, 0.78f, patina);
                    Color c = Color.Lerp(bronze, verdigris, ox * 0.65f);
                    c = Color.Lerp(c, new Color(0.84f, 0.68f, 0.40f), band * 0.35f);

                    height[y * size + x] = Mathf.Clamp01(0.5f + brushed * 0.22f + band * 0.26f - ox * 0.12f);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            albedo = SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
            normal = SaveNormalFromHeight(Path.Combine(dir, baseName + "_N.png"), size, height, 2.6f);
        }

        static Texture2D BuildStainedGlass(string dir, string baseName, int size)
        {
            var cols = new Color[size * size];
            Color[] jewels =
            {
                new Color(0.66f, 0.22f, 0.98f), // rich amethyst
                new Color(0.95f, 0.22f, 0.58f), // stained rose-magenta
                new Color(0.18f, 0.68f, 0.98f), // cathedral cerulean
                new Color(0.98f, 0.74f, 0.24f), // sacred amber gold
                new Color(0.24f, 0.92f, 0.84f)  // abyssal turquoise
            };

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    // Radial mandala & gothic petal leadwork
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) + Mathf.PI;

                    float petal = Mathf.Sin(ang * 8f) * 0.08f;
                    float ringIdx = Mathf.Floor((r + petal) * 5.2f);
                    float wedgeIdx = Mathf.Floor(ang / (Mathf.PI * 2f) * 16f);

                    float ringFrac = Mathf.Abs(Mathf.Repeat((r + petal) * 5.2f, 1f) - 0.5f);
                    float wedgeFrac = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 2f) * 16f, 1f) - 0.5f);

                    float leadLine = Mathf.Max(
                        Mathf.SmoothStep(0.43f, 0.485f, ringFrac),
                        Mathf.SmoothStep(0.43f, 0.485f, wedgeFrac));

                    int pick = Mathf.Abs(Mathf.RoundToInt(ringIdx * 3f + wedgeIdx * 5f)) % jewels.Length;
                    float glassGlow = 0.78f + 0.22f * TileFbm(u * 8f, v * 8f, 3, 11.7f);
                    Color glassCol = jewels[pick] * glassGlow;
                    Color leadCol = new Color(0.05f, 0.04f, 0.08f);

                    Color c = Color.Lerp(glassCol, leadCol, leadLine);
                    cols[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            return SaveTexture(Path.Combine(dir, baseName + ".png"), size, cols, false);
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
                float v = SmoothPeriodicNoise(x * freq, y * freq, Mathf.RoundToInt(4 * freq), seed + i * 19.1f);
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
