#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Deterministic continuous noise, splines, terrain heightfield, winding path distances,
    /// and smooth procedural PBR texture generation (zero pixel textures).
    /// </summary>
    public static class GardenNoise
    {
        public static float Hash2(int x, int z)
        {
            uint n = (uint)(x * 374761393 + z * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            n ^= n >> 16;
            return (n & 0x00FFFFFFu) / 16777215f;
        }

        public static float ValueNoise(float x, float z)
        {
            int ix = Mathf.FloorToInt(x);
            int iz = Mathf.FloorToInt(z);
            float fx = x - ix;
            float fz = z - iz;
            float ux = fx * fx * (3f - 2f * fx);
            float uz = fz * fz * (3f - 2f * fz);
            float a = Hash2(ix, iz);
            float b = Hash2(ix + 1, iz);
            float c = Hash2(ix, iz + 1);
            float d = Hash2(ix + 1, iz + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uz);
        }

        public static float Fbm(float x, float z, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += (ValueNoise(x * freq, z * freq) * 2f - 1f) * amp;
                norm += amp;
                freq *= 2.03f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float Ridged(float x, float z, int octaves = 3)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float v = 1f - Mathf.Abs(ValueNoise(x * freq, z * freq) * 2f - 1f);
                sum += v * v * amp;
                norm += amp;
                freq *= 2.07f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float TileNoise(float u, float v, int period)
        {
            float x = u * period;
            float y = v * period;
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            int x0 = ((ix % period) + period) % period;
            int x1 = (x0 + 1) % period;
            int y0 = ((iy % period) + period) % period;
            int y1 = (y0 + 1) % period;
            float a = Hash2(x0, y0);
            float b = Hash2(x1, y0);
            float c = Hash2(x0, y1);
            float d = Hash2(x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        public static float TileFbm(float u, float v, int basePeriod, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += (TileNoise(u, v, p) * 2f - 1f) * amp;
                norm += amp;
                p *= 2;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        public static float Gauss2(float dx, float sx, float dy, float sy)
            => Mathf.Exp(-((dx * dx) / (sx * sx) + (dy * dy) / (sy * sy)));

        public static float DistToSegment2D(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            t = lenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        public static Vector3 CatmullRom(Vector3[] pts, float t)
        {
            if (pts == null || pts.Length == 0) return Vector3.zero;
            if (pts.Length == 1) return pts[0];
            int n = pts.Length - 1;
            float scaled = Mathf.Clamp01(t) * n;
            int idx = Mathf.Min(n - 1, Mathf.FloorToInt(scaled));
            float u = scaled - idx;
            Vector3 p0 = pts[Mathf.Max(0, idx - 1)];
            Vector3 p1 = pts[idx];
            Vector3 p2 = pts[Mathf.Min(n, idx + 1)];
            Vector3 p3 = pts[Mathf.Min(n, idx + 2)];
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * u
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        // ---- Winding Pilgrim Paths (in Unity X/Z coordinates, North = +Z) ----
        public static readonly Vector2[][] WindingPaths =
        {
            // 1. Main Arrival Path: Portal Glade (0, -56) -> Mirror-Lake Overlook -> Aethelgard Forearm Base (-60, -16)
            new[]
            {
                new Vector2(0f, -56f),
                new Vector2(-4f, -42f),
                new Vector2(-12f, -29f),
                new Vector2(-26f, -24f),
                new Vector2(-44f, -20f),
                new Vector2(-60f, -15f)
            },
            // 2. Mirror-Lake North Overlook Spur: (-12, -29) -> Lake Shore Promenade (0, -18) -> East Vesperhaven (36, -34)
            new[]
            {
                new Vector2(-12f, -29f),
                new Vector2(2f, -22f),
                new Vector2(18f, -26f),
                new Vector2(36f, -34f),
                new Vector2(48f, -48f),
                new Vector2(58f, -62f)
            },
            // 3. West Fen Path: (-26, -24) -> Ophaniel Feathered Wing Ramp (-58, -38)
            new[]
            {
                new Vector2(-26f, -24f),
                new Vector2(-40f, -34f),
                new Vector2(-58f, -38f)
            },
            // 4. East Antler Trail: (36, -34) -> Glowing Emerald Spring -> Cernun-Vael Tail Ramp (106, -16)
            new[]
            {
                new Vector2(36f, -34f),
                new Vector2(56f, -28f),
                new Vector2(78f, -24f),
                new Vector2(96f, -20f),
                new Vector2(108f, -15f)
            },
            // 5. Portal Return Loop: (0, -56) -> (-8, -62) -> (12, -52) -> (36, -34)
            new[]
            {
                new Vector2(-7f, -61f),
                new Vector2(0f, -56f),
                new Vector2(15f, -48f),
                new Vector2(28f, -40f),
                new Vector2(36f, -34f)
            }
        };

        // 6 Glowing Forest Spring Pools nestled along the winding trails
        public static readonly Vector4[] SpringPools =
        {
            // (x, z, radius, secondaryTintMix 0=cyan-emerald, 1=orchid-violet)
            new Vector4(-18f, -44f, 6.2f, 0.75f),
            new Vector4(16f, -40f, 5.8f, 0.15f),
            new Vector4(-42f, -46f, 6.8f, 0.85f),
            new Vector4(56f, -16f, 7.2f, 0.10f),
            new Vector4(26f, -62f, 6.0f, 0.45f),
            new Vector4(-32f, 6f, 6.5f, 0.25f)
        };

        public static float PathProximity(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = 999f;
            for (int i = 0; i < WindingPaths.Length; i++)
            {
                var path = WindingPaths[i];
                for (int k = 0; k < path.Length - 1; k++)
                {
                    float d = DistToSegment2D(p, path[k], path[k + 1], out _);
                    if (d < best) best = d;
                }
            }
            return best;
        }

        /// <summary>
        /// Continuous smooth organic terrain heightfield in Unity coordinates (North = +Z).
        /// Dry mossy land sits safely above y = 1.8m; glowing lakes dip below y = 0.0m;
        /// outer enclosing valley ridge rises smoothly around r > 135m so the player never leaves the world.
        /// </summary>
        public static float TerrainHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);

            float hills = Fbm(x * 0.011f + 3.1f, z * 0.011f - 1.7f, 4) * 5.2f;
            float erosion = (Ridged(x * 0.022f - 4.5f, z * 0.022f + 2.3f, 3) - 0.5f) * 2.1f;
            float rootVeins = Mathf.Pow(Ridged(x * 0.09f, z * 0.09f, 2), 2.3f) * 0.45f;
            float h = 3.1f + hills + erosion + rootVeins;

            // Gentle Portal Glade clearing at (0, -56)
            float dPortal = Vector2.Distance(new Vector2(x, z), new Vector2(0f, -56f));
            h = Mathf.Lerp(2.85f + rootVeins * 0.28f, h, SmoothStep(10f, 28f, dPortal));

            // Vesperhaven rise at (42, -40)
            float dVillage = Vector2.Distance(new Vector2(x, z), new Vector2(44f, -42f));
            h = Mathf.Lerp(3.6f + Fbm(x * 0.06f, z * 0.06f, 2) * 0.25f, h, SmoothStep(12f, 26f, dVillage));

            // Lake 1: The Weeping Mirror-Lake at (0, 34) extending right up to Aethelgard's chest & shoulders!
            float dL1 = Vector2.Distance(new Vector2(x * 0.78f, z - 36f), Vector2.zero);
            if (dL1 < 62f)
            {
                h = Mathf.Lerp(-2.6f, h, SmoothStep(28f, 62f, dL1));
                // Small mossy contemplation islet in the lake
                float dIsle = Vector2.Distance(new Vector2(x, z), new Vector2(14f, 12f));
                if (dIsle < 10f) h = Mathf.Max(h, Mathf.Lerp(1.65f, -2.0f, SmoothStep(3f, 10f, dIsle)));
            }

            // Lake 2: Reed-Glass Pool around Cernun-Vael at (88, 22)
            float dL2 = Vector2.Distance(new Vector2((x - 88f) * 0.85f, z - 22f), Vector2.zero);
            if (dL2 < 46f)
            {
                h = Mathf.Lerp(-2.3f, h, SmoothStep(22f, 46f, dL2));
            }
            // Keep Cernun-Vael's tail ramp approach at (108, -15) comfortably above water
            float dStagRamp = Vector2.Distance(new Vector2(x, z), new Vector2(108f, -15f));
            h = Mathf.Lerp(2.3f, h, SmoothStep(7f, 18f, dStagRamp));

            // Lake 3: Western Luminous Fen around Ophaniel at (-92, -28)
            float dL3 = Vector2.Distance(new Vector2((x + 92f) * 0.88f, (z + 28f) * 0.92f), Vector2.zero);
            if (dL3 < 44f)
            {
                h = Mathf.Lerp(-2.1f, h, SmoothStep(20f, 44f, dL3));
            }
            // Keep Ophaniel's wing ramp approach at (-58, -38) comfortably dry
            float dWingRamp = Vector2.Distance(new Vector2(x, z), new Vector2(-58f, -38f));
            h = Mathf.Lerp(2.2f, h, SmoothStep(6f, 16f, dWingRamp));

            // Lake 4: Southern Glowing Tarn around Chelonia-Nyx at (72, -78)
            float dL4 = Vector2.Distance(new Vector2((x - 72f) * 0.80f, (z + 78f) * 0.84f), Vector2.zero);
            if (dL4 < 50f)
            {
                h = Mathf.Lerp(-2.5f, h, SmoothStep(24f, 50f, dL4));
            }

            // Shallow glowing spring basins along the paths
            for (int i = 0; i < SpringPools.Length; i++)
            {
                var sp = SpringPools[i];
                float ds = Vector2.Distance(new Vector2(x, z), new Vector2(sp.x, sp.y));
                if (ds < sp.z * 1.45f)
                {
                    float basin = Mathf.Lerp(1.15f, h, SmoothStep(sp.z * 0.55f, sp.z * 1.45f, ds));
                    h = Mathf.Min(h, basin);
                }
            }

            // Smoothly grade the winding pilgrim paths so walking is fluid and clear
            float pDist = PathProximity(x, z);
            if (pDist < 5.5f)
            {
                float pathBlend = 1f - SmoothStep(1.8f, 5.5f, pDist);
                float targetPathH = Mathf.Max(2.25f, Mathf.Min(h, 4.4f));
                h = Mathf.Lerp(h, targetPathH, pathBlend * 0.72f);
            }

            // Keep Aethelgard's Forearm ramp base (-60, -15) cleanly grounded
            float dArmBase = Vector2.Distance(new Vector2(x, z), new Vector2(-60f, -15f));
            h = Mathf.Lerp(2.35f, h, SmoothStep(6f, 16f, dArmBase));

            // Northern Sleeping Mountain Massif cradling behind Aethelgard's shoulders (z > 106 so chest & neck emerge cleanly from the Mirror-Lake!)
            if (z > 104f)
            {
                float nt = SmoothStep(104f, 188f, z);
                float dome = Mathf.Exp(-(x * x) / (115f * 115f));
                float wings = Mathf.Exp(-Mathf.Pow(Mathf.Abs(x) - 85f, 2f) / (75f * 75f));
                h += nt * (24f + dome * 34f + wings * 28f + Ridged(x * 0.02f, z * 0.02f, 3) * 10f);
            }

            // Natural misty enclosing horizon bowl ridge (r > 132m) so player can never fall off the world
            if (r > 130f)
            {
                float rt = SmoothStep(130f, 192f, r);
                h += rt * rt * (48f + Ridged(x * 0.018f, z * 0.018f, 3) * 20f);
            }

            return h;
        }

        public static float SpringPoolSurfaceY(int idx)
        {
            var sp = SpringPools[idx];
            // Sit cleanly above the shallow depressed basin floor (1.15m)
            return 1.68f + (idx % 2) * 0.06f;
        }

        // ---- Smooth Continuous PBR Texture Generators (Zero Pixel Art!) ----
        public static void GenerateAndSavePBRSet(
            string folderAssetPath, string baseName, int size,
            Func<float, float, (Color albedo, float height)> eval,
            float normalStrength,
            out Texture2D albedoTex, out Texture2D normalTex)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var hMap = new float[size * size];
            var cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    var res = eval(u, v);
                    cols[y * size + x] = res.albedo;
                    hMap[y * size + x] = res.height;
                }
            }
            alb.SetPixels(cols);
            alb.Apply();

            var nrm = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var nCols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (hMap[y * size + xp] - hMap[y * size + xm]) * normalStrength;
                    float dy = (hMap[yp * size + x] - hMap[ym * size + x]) * normalStrength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nCols[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            nrm.SetPixels(nCols);
            nrm.Apply();

            string albPath = folderAssetPath + "/" + baseName + "_albedo.png";
            string nrmPath = folderAssetPath + "/" + baseName + "_normal.png";
            SavePng(alb, albPath, isNormal: false, clampWrap: false);
            SavePng(nrm, nrmPath, isNormal: true, clampWrap: false);
            UnityEngine.Object.DestroyImmediate(alb);
            UnityEngine.Object.DestroyImmediate(nrm);

            albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
        }

        public static Texture2D GenerateAndSaveSingleTex(string assetPath, int size, Func<float, float, Color> eval, bool clampWrap)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    cols[y * size + x] = eval(u, v);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            SavePng(tex, assetPath, isNormal: false, clampWrap: clampWrap);
            UnityEngine.Object.DestroyImmediate(tex);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static void SavePng(Texture2D tex, string assetPath, bool isNormal, bool clampWrap)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 6;
                imp.wrapMode = clampWrap ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
            }
        }
    }
}
#endif
