#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.FuneralExpress.Editor
{
    /// <summary>
    /// Generates smooth, anti-aliased 512x512 procedural PBR textures (Albedo, Normal, Emission,
    /// Soft Particle Alpha) saved as PNG assets with Trilinear filtering and anisotropic sampling.
    /// Zero pixel-art / blocky textures.
    /// </summary>
    public static class FuneralTextureFactory
    {
        static readonly byte[] Perm = new byte[512];

        static FuneralTextureFactory()
        {
            byte[] p = new byte[256];
            for (int i = 0; i < 256; i++) p[i] = (byte)i;
            uint seed = 18971337u;
            for (int i = 255; i > 0; i--)
            {
                seed = seed * 1664525u + 1013904223u;
                int j = (int)(seed % (uint)(i + 1));
                (p[i], p[j]) = (p[j], p[i]);
            }
            for (int i = 0; i < 512; i++) Perm[i] = p[i & 255];
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        static float Hash2(float x, float y)
        {
            int ix = ((int)Mathf.Floor(x * 17f)) & 255;
            int iy = ((int)Mathf.Floor(y * 31f)) & 255;
            return Perm[ix + Perm[iy]] / 255f;
        }

        static float PeriodicNoise(float x, float y, int period)
        {
            int p = Mathf.Max(1, period);
            int fx0 = Mathf.FloorToInt(x);
            int fy0 = Mathf.FloorToInt(y);
            float tx = x - fx0;
            float ty = y - fy0;
            int ix0 = ((fx0 % p) + p) % p;
            int iy0 = ((fy0 % p) + p) % p;
            int ix1 = (ix0 + 1) % p;
            int iy1 = (iy0 + 1) % p;
            float ux = tx * tx * (3f - 2f * tx);
            float uy = ty * ty * (3f - 2f * ty);
            float a = Perm[(ix0 & 255) + Perm[iy0 & 255]] / 255f;
            float b = Perm[(ix1 & 255) + Perm[iy0 & 255]] / 255f;
            float c = Perm[(ix0 & 255) + Perm[iy1 & 255]] / 255f;
            float d = Perm[(ix1 & 255) + Perm[iy1 & 255]] / 255f;
            return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
        }

        static float TileFbm(float u, float v, float scale, int octaves = 4)
        {
            int baseP = Mathf.Max(2, Mathf.RoundToInt(scale));
            float val = 0f, amp = 0.5f;
            int mult = 1;
            for (int o = 0; o < octaves; o++)
            {
                int per = baseP * mult;
                val += amp * PeriodicNoise(u * per, v * per, per);
                mult *= 2;
                amp *= 0.5f;
            }
            return val;
        }

        public struct TexSet
        {
            public Texture2D Albedo;
            public Texture2D Normal;
            public Texture2D Emission;
        }

        public static void GenerateAll(string texFolder, out TexSet iron, out TexSet rosewood,
            out TexSet blackVelvet, out TexSet oxbloodVelvet, out TexSet carpet, out TexSet brass,
            out TexSet stone, out TexSet stainedGlass, out Texture2D bookSpines, out TexSet bark,
            out Texture2D softSmoke, out Texture2D softGlow)
        {
            Directory.CreateDirectory(texFolder);

            // 1. Lacquered riveted funeral wrought-iron
            iron = GeneratePbrPair(texFolder, "Tex_IronLacquered", 512, 2.8f, (u, v) =>
            {
                float n = TileFbm(u, v, 8f);
                float streak = TileFbm(u * 2f, v * 0.5f, 16f);
                float plateSeam = (Mathf.Abs(Frac(u * 2f) - 0.5f) > 0.486f || Mathf.Abs(Frac(v * 2f) - 0.5f) > 0.486f) ? 1f : 0f;

                // Subtle smooth embossed rivets along plate margins
                float ru = Frac(u * 12f) - 0.5f;
                float rv = Frac(v * 12f) - 0.5f;
                bool nearEdge = Mathf.Abs(Frac(u * 2f) - 0.5f) > 0.41f || Mathf.Abs(Frac(v * 2f) - 0.5f) > 0.41f;
                float rDist = Mathf.Sqrt(ru * ru + rv * rv);
                float rivet = nearEdge ? Mathf.Clamp01(1f - rDist * 3.8f) : 0f;
                rivet = rivet * rivet;

                float b = 0.085f + n * 0.055f + streak * 0.03f - plateSeam * 0.05f + rivet * 0.045f;
                return (new Color(b * 0.92f, b * 0.98f, b * 1.12f, 1f), 0.5f + n * 0.15f - plateSeam * 0.35f + rivet * 0.42f);
            });

            // 2. Polished Victorian mourning rosewood / mahogany
            rosewood = GeneratePbrPair(texFolder, "Tex_Rosewood", 512, 2.2f, (u, v) =>
            {
                int plank = Mathf.FloorToInt(u * 6f);
                float seam = Mathf.Abs(Frac(u * 6f) - 0.5f) > 0.478f ? 1f : 0f;
                float grain = TileFbm(u * 2f + plank * 0.19f, v * 0.35f, 12f);
                float swirl = Mathf.Sin((u * 34f + grain * 4.2f) * Mathf.PI) * 0.5f + 0.5f;
                float tone = 0.88f + Hash2(plank, 3.7f) * 0.24f;
                float r = ((0.18f + swirl * 0.11f) * tone) * (1f - seam * 0.55f);
                float g = ((0.085f + swirl * 0.05f) * tone) * (1f - seam * 0.55f);
                float bl = ((0.072f + swirl * 0.042f) * tone) * (1f - seam * 0.55f);
                return (new Color(r, g, bl, 1f), seam > 0.5f ? 0.15f : (0.52f + swirl * 0.22f));
            });

            // 3. Deep mourning black-plum velvet with subtle Art Nouveau damask sheen
            blackVelvet = GeneratePbrPair(texFolder, "Tex_BlackVelvet", 512, 2.0f, (u, v) =>
            {
                float nap = TileFbm(u, v, 20f);
                float floral = Mathf.Sin(u * Mathf.PI * 6f) * Mathf.Cos(v * Mathf.PI * 6f);
                float damask = Mathf.SmoothStep(0.32f, 0.78f, Mathf.Abs(floral) + nap * 0.2f);
                float baseL = 0.068f + nap * 0.032f + damask * 0.042f;
                return (new Color(baseL * 1.05f, baseL * 0.86f, baseL * 1.24f, 1f), 0.45f + damask * 0.28f + nap * 0.15f);
            });

            // 4. Diamond button-tufted royal oxblood velvet
            oxbloodVelvet = GeneratePbrPair(texFolder, "Tex_OxbloodVelvet", 512, 3.4f, (u, v) =>
            {
                float du = Frac((u + v) * 4f) - 0.5f;
                float dv = Frac((u - v) * 4f) - 0.5f;
                float d = Mathf.Sqrt(du * du + dv * dv);
                float pillow = Mathf.Clamp01(Mathf.Pow(d * 2.1f, 0.62f));
                float button = d < 0.075f ? 0.25f : pillow;
                float nap = TileFbm(u, v, 24f);
                return (new Color((0.38f + nap * 0.12f) * button, (0.065f + nap * 0.03f) * button, (0.115f + nap * 0.045f) * button, 1f),
                        0.18f + button * 0.68f + nap * 0.1f);
            });

            // 5. Woven gothic oxblood & tarnished-gold aisle runner carpet
            carpet = GeneratePbrPair(texFolder, "Tex_CarpetRunner", 512, 2.0f, (u, v) =>
            {
                float edge = Mathf.Abs(u - 0.5f);
                bool goldTrim = edge > 0.36f && edge < 0.44f;
                bool outerBlack = edge >= 0.44f;
                float motif = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 8f) * Mathf.Cos((u - 0.5f) * Mathf.PI * 6f));
                float weave = TileFbm(u, v, 32f);
                if (outerBlack)
                    return (new Color(0.08f + weave * 0.03f, 0.06f + weave * 0.02f, 0.09f + weave * 0.03f, 1f), 0.45f + weave * 0.15f);
                if (goldTrim || motif > 0.72f)
                    return (new Color(0.54f + weave * 0.1f, 0.41f + weave * 0.08f, 0.22f + weave * 0.05f, 1f), 0.62f + weave * 0.14f);
                return (new Color(0.29f + motif * 0.11f + weave * 0.05f, 0.065f + motif * 0.035f, 0.105f + motif * 0.05f, 1f),
                        0.42f + motif * 0.22f + weave * 0.14f);
            });

            // 6. Antique tarnished vermeil / brass with subtle verdigris patina
            brass = GeneratePbrPair(texFolder, "Tex_TarnishedBrass", 512, 2.4f, (u, v) =>
            {
                float pat = TileFbm(u, v, 8f);
                float brush = TileFbm(u * 0.5f, v * 3f, 20f);
                float verdigris = Mathf.Clamp01((pat - 0.60f) * 2.5f);
                float r = Mathf.Lerp(0.56f + brush * 0.18f, 0.20f, verdigris * 0.55f);
                float g = Mathf.Lerp(0.44f + brush * 0.14f, 0.38f, verdigris * 0.45f);
                float b = Mathf.Lerp(0.24f + brush * 0.09f, 0.34f, verdigris * 0.45f);
                return (new Color(r, g, b, 1f), 0.5f + brush * 0.22f - verdigris * 0.18f);
            });

            // 7. Rain-slicked wet viaduct masonry stone with moss in mortar
            stone = GeneratePbrPair(texFolder, "Tex_ViaductStone", 512, 3.6f, (u, v) =>
            {
                float n = TileFbm(u, v, 8f);
                float fine = TileFbm(u, v, 24f);
                int row = Mathf.FloorToInt(v * 6f);
                float jY = Mathf.Abs(Frac(v * 6f) - 0.5f) > 0.465f ? 1f : 0f;
                float jX = Mathf.Abs(Frac(u * 3f + (row % 2) * 0.5f) - 0.5f) > 0.472f ? 1f : 0f;
                float mortar = Mathf.Max(jY, jX);
                float moss = Mathf.Clamp01((n - 0.56f) * 2.0f);
                float baseL = 0.14f + n * 0.14f + fine * 0.055f - mortar * 0.07f;
                float r = baseL * (1f - moss * 0.22f) + moss * 0.09f;
                float g = (baseL + 0.01f) * (1f - moss * 0.1f) + moss * 0.15f;
                float b = (baseL + 0.025f) * (1f - moss * 0.28f) + moss * 0.08f;
                return (new Color(r, g, b, 1f), mortar > 0.5f ? 0.14f : (0.5f + n * 0.32f + fine * 0.14f));
            });

            // 8. Radiant gothic stained glass (ruby garnet, candlelight amber, spectral teal, twilight violet)
            stainedGlass = GenerateStainedGlass(texFolder, "Tex_StainedGlass", 512);

            // 9. Antique gilt-spined grimoire bookshelves
            bookSpines = GenerateColorTex(texFolder, "Tex_BookSpines", 512, (u, v) =>
            {
                float shelf = Frac(v * 4f);
                if (shelf < 0.11f) return new Color(0.18f, 0.09f, 0.07f, 1f);
                int rowIdx = Mathf.FloorToInt(v * 4f);
                int bookIdx = Mathf.FloorToInt(u * 18f) + rowIdx * 19;
                float seam = Mathf.Abs(Frac(u * 18f) - 0.5f) > 0.44f ? 1f : 0f;
                float hLim = 0.74f + Hash2(bookIdx, 9.1f) * 0.22f;
                if (shelf > hLim || seam > 0.5f) return new Color(0.05f, 0.04f, 0.05f, 1f);
                bool gilt = Mathf.Abs(shelf - 0.65f) < 0.028f || Mathf.Abs(shelf - 0.30f) < 0.022f;
                if (gilt) return new Color(0.66f, 0.52f, 0.26f, 1f);
                float pick = Hash2(bookIdx, 4.3f);
                if (pick < 0.32f) return new Color(0.34f, 0.08f, 0.12f, 1f); // oxblood leather
                if (pick < 0.62f) return new Color(0.11f, 0.21f, 0.20f, 1f); // verdigris cloth
                if (pick < 0.82f) return new Color(0.20f, 0.13f, 0.26f, 1f); // twilight plum
                return new Color(0.24f, 0.17f, 0.11f, 1f);                   // aged vellum/walnut
            });

            // 10. Deeply fissured ancient tree bark
            bark = GeneratePbrPair(texFolder, "Tex_Bark", 512, 4.5f, (u, v) =>
            {
                float warp = TileFbm(u * 1.5f, v * 0.4f, 8f);
                float fissure = Mathf.Abs(Mathf.Sin((u * 10f + warp * 2.4f) * Mathf.PI));
                float plate = Mathf.Pow(fissure, 0.55f);
                float crag = TileFbm(u * 2f, v * 2f, 20f);
                float moss = Mathf.Clamp01((1f - plate) * 0.85f - 0.35f + (warp - 0.5f) * 0.35f);
                float lum = 0.09f + plate * 0.14f + crag * 0.05f;
                return (new Color(lum * (1f - moss) + moss * 0.11f + 0.02f,
                                  lum * (1f - moss) + moss * 0.18f + 0.01f,
                                  (lum - 0.015f) * (1f - moss) + moss * 0.10f, 1f),
                        0.15f + plate * 0.68f + crag * 0.15f);
            });

            // 11. Smooth soft smoke puff particle texture
            softSmoke = GenerateColorTex(texFolder, "Tex_SoftSmoke", 256, (u, v) =>
            {
                float dx = (u - 0.5f) * 2f;
                float dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float radial = Mathf.Clamp01(1f - r);
                radial = radial * radial * (3f - 2f * radial);
                float cloud = TileFbm(u, v, 4f);
                float a = Mathf.Clamp01(radial * (0.55f + cloud * 0.65f));
                return new Color(0.78f + cloud * 0.18f, 0.82f + cloud * 0.15f, 0.88f + cloud * 0.12f, a);
            }, clamp: true, alphaIsTransparency: true);

            // 12. Smooth soft glow / ember / spore particle texture
            softGlow = GenerateColorTex(texFolder, "Tex_SoftGlow", 256, (u, v) =>
            {
                float dx = (u - 0.5f) * 2f;
                float dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Exp(-r * r * 5.5f);
                float halo = Mathf.Clamp01(1f - r);
                float a = Mathf.Clamp01(core * 0.85f + halo * halo * 0.35f);
                return new Color(1f, 0.98f, 0.94f, a);
            }, clamp: true, alphaIsTransparency: true);
        }

        static TexSet GeneratePbrPair(string folder, string baseName, int size, float normalStrength, Func<float, float, (Color col, float h)> eval)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var nrm = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var cols = new Color[size * size];
            var heights = new float[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    var res = eval(u, v);
                    cols[y * size + x] = res.col;
                    heights[y * size + x] = res.h;
                }
            }
            alb.SetPixels(cols);
            alb.Apply();

            var nCols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (heights[y * size + xp] - heights[y * size + xm]) * normalStrength;
                    float dy = (heights[yp * size + x] - heights[ym * size + x]) * normalStrength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nCols[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            nrm.SetPixels(nCols);
            nrm.Apply();

            string albPath = Path.Combine(folder, baseName + "_Albedo.png").Replace("\\", "/");
            string nrmPath = Path.Combine(folder, baseName + "_Normal.png").Replace("\\", "/");
            File.WriteAllBytes(albPath, alb.EncodeToPNG());
            File.WriteAllBytes(nrmPath, nrm.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(alb);
            UnityEngine.Object.DestroyImmediate(nrm);

            AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(nrmPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(albPath, isNormal: false, clamp: false, alphaTrans: false);
            ConfigureImporter(nrmPath, isNormal: true, clamp: false, alphaTrans: false);

            return new TexSet
            {
                Albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath),
                Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath)
            };
        }

        static TexSet GenerateStainedGlass(string folder, string baseName, int size)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var emi = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var cols = new Color[size * size];
            var eCols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float arch = Mathf.Abs(u - 0.5f) * 2f;
                    float trefoil = Mathf.Sin(u * Mathf.PI * 4f) * Mathf.Cos(v * Mathf.PI * 6f + arch * 2.2f);
                    float roseDist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.72f));
                    float roseLead = Mathf.Abs(roseDist - 0.22f) < 0.015f ? 1f : 0f;
                    bool lead = Mathf.Abs(trefoil) < 0.075f || Mathf.Abs(Frac(v * 5f) - 0.5f) > 0.468f || arch > 0.93f || roseLead > 0.5f;
                    float n = TileFbm(u, v, 10f);

                    if (lead)
                    {
                        cols[y * size + x] = new Color(0.06f, 0.07f, 0.08f, 1f);
                        eCols[y * size + x] = new Color(0.01f, 0.01f, 0.01f, 1f);
                        continue;
                    }

                    // Smooth jewel-toned gothic glass: warm amber heart, garnet ruby arch, spectral teal & violet filigree
                    Color jewel;
                    if (roseDist < 0.21f)
                        jewel = Color.Lerp(FuneralPalette.CrimsonGarnet, FuneralPalette.CandleAmber, 0.45f + n * 0.35f);
                    else if (v > 0.62f)
                        jewel = Color.Lerp(FuneralPalette.EtherealViolet, FuneralPalette.CrimsonGarnet, 0.45f + n * 0.4f);
                    else if (arch > 0.58f)
                        jewel = Color.Lerp(FuneralPalette.SpectralTeal, FuneralPalette.EtherealViolet, 0.35f + n * 0.35f);
                    else
                        jewel = Color.Lerp(FuneralPalette.CandleAmber, FuneralPalette.CrimsonGarnet, 0.28f + n * 0.32f);

                    float lum = 0.78f + n * 0.35f;
                    Color finalCol = new Color(jewel.r * lum, jewel.g * lum, jewel.b * lum, 1f);
                    cols[y * size + x] = finalCol * 0.85f;
                    eCols[y * size + x] = finalCol;
                }
            }

            alb.SetPixels(cols);
            alb.Apply();
            emi.SetPixels(eCols);
            emi.Apply();

            string albPath = Path.Combine(folder, baseName + "_Albedo.png").Replace("\\", "/");
            string emiPath = Path.Combine(folder, baseName + "_Emission.png").Replace("\\", "/");
            File.WriteAllBytes(albPath, alb.EncodeToPNG());
            File.WriteAllBytes(emiPath, emi.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(alb);
            UnityEngine.Object.DestroyImmediate(emi);

            AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(emiPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(albPath, isNormal: false, clamp: false, alphaTrans: false);
            ConfigureImporter(emiPath, isNormal: false, clamp: false, alphaTrans: false);

            return new TexSet
            {
                Albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath),
                Emission = AssetDatabase.LoadAssetAtPath<Texture2D>(emiPath)
            };
        }

        static Texture2D GenerateColorTex(string folder, string name, int size, Func<float, float, Color> eval,
            bool clamp = false, bool alphaIsTransparency = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                    cols[y * size + x] = eval((float)x / size, v);
            }
            tex.SetPixels(cols);
            tex.Apply();

            string path = Path.Combine(folder, name + ".png").Replace("\\", "/");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(path, isNormal: false, clamp: clamp, alphaTrans: alphaIsTransparency);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ConfigureImporter(string assetPath, bool isNormal, bool clamp, bool alphaTrans)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.alphaIsTransparency = alphaTrans;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
    }
}
#endif
