#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Generates smooth, high-resolution analytical PBR surface maps and anti-aliased
    /// alpha-cutout botanical silhouette sprites (willow fronds, yew branches, ferns,
    /// reeds, hedge sprigs, soft pollen discs). Zero pixel art, zero blocky textures.
    /// </summary>
    public static class GardenTextureFactory
    {
        public const string RootFolder = "Assets/Elsewhere/Realms/GardenOfSleepingGods";
        public const string TexFolder = RootFolder + "/Textures";

        public struct TextureSet
        {
            public Texture2D MossyEarth, MossyEarthN;
            public Texture2D GodStone, GodStoneN;
            public Texture2D Flagstone, FlagstoneN;
            public Texture2D Obsidian, ObsidianN;
            public Texture2D Bark, BarkN;
            public Texture2D Petal;
            public Texture2D WillowFrondAlpha;
            public Texture2D YewBranchAlpha;
            public Texture2D HedgeSprigAlpha;
            public Texture2D FernFrondAlpha;
            public Texture2D ReedBladeAlpha;
            public Texture2D PollenDisc;
        }

        public static TextureSet GenerateAll()
        {
            EnsureDir(TexFolder);
            var set = new TextureSet();

            BuildSurfacePair("T_MossyEarth", 512, 11, SampleMossyEarth, out set.MossyEarth, out set.MossyEarthN, 2.2f);
            BuildSurfacePair("T_GodStone", 512, 23, SampleGodStone, out set.GodStone, out set.GodStoneN, 3.0f);
            BuildSurfacePair("T_Flagstone", 512, 37, SampleFlagstone, out set.Flagstone, out set.FlagstoneN, 2.8f);
            BuildSurfacePair("T_Obsidian", 512, 53, SampleObsidian, out set.Obsidian, out set.ObsidianN, 1.8f);
            BuildSurfacePair("T_AncientBark", 512, 71, SampleBark, out set.Bark, out set.BarkN, 3.4f);

            set.Petal = BuildPetalTexture("T_FlowerPetal", 256);
            set.WillowFrondAlpha = BuildWillowFrondAlpha("T_WillowFrond_Alpha", 512);
            set.YewBranchAlpha = BuildYewBranchAlpha("T_YewBranch_Alpha", 512);
            set.HedgeSprigAlpha = BuildHedgeSprigAlpha("T_HedgeSprig_Alpha", 512);
            set.FernFrondAlpha = BuildFernFrondAlpha("T_FernFrond_Alpha", 512);
            set.ReedBladeAlpha = BuildReedBladeAlpha("T_ReedBlade_Alpha", 512);
            set.PollenDisc = BuildPollenDisc("T_PollenSoftDisc", 128);

            AssetDatabase.Refresh();
            return set;
        }

        static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        // ---- Tileable Smooth Noise Helpers ----

        static float Hash2(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }

        static float TileNoise(float u, float v, int period, int seed)
        {
            float fx = u * period;
            float fy = v * period;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            int ix0 = ((x0 % period) + period) % period;
            int iy0 = ((y0 % period) + period) % period;
            int ix1 = (ix0 + 1) % period;
            int iy1 = (iy0 + 1) % period;

            float a = Hash2(ix0, iy0, seed);
            float b = Hash2(ix1, iy0, seed);
            float c = Hash2(ix0, iy1, seed);
            float d = Hash2(ix1, iy1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float TileFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * TileNoise(u, v, p, seed + i * 31);
                norm += amp;
                p *= 2;
                amp *= 0.5f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        static float SS(float edge0, float edge1, float x)
        {
            float d = edge1 - edge0;
            if (Mathf.Abs(d) < 1e-6f) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / d);
            return t * t * (3f - 2f * t);
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float lenSq = Vector2.Dot(ab, ab);
            t = lenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        // ---- Opaque Smooth PBR Surface Generators ----

        delegate void SurfaceSampler(float u, float v, int seed, out Color albedo, out float height);

        static void BuildSurfacePair(string name, int size, int seed, SurfaceSampler sampler, out Texture2D albedoTex, out Texture2D normalTex, float normalStrength)
        {
            var albedoPixels = new Color[size * size];
            var heights = new float[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    sampler(u, v, seed, out Color c, out float h);
                    albedoPixels[y * size + x] = c;
                    heights[y * size + x] = h;
                }
            }

            var normalPixels = new Color[size * size];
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
                    normalPixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            albedoTex = SaveTexturePng(name + ".png", size, size, albedoPixels, isNormal: false, clamp: false, alphaClip: false);
            normalTex = SaveTexturePng(name + "_N.png", size, size, normalPixels, isNormal: true, clamp: false, alphaClip: false);
        }

        static void SampleMossyEarth(float u, float v, int seed, out Color c, out float h)
        {
            float macro = TileFbm(u, v, 4, 4, seed);
            float patch = TileFbm(u + macro * 0.08f, v - macro * 0.06f, 8, 4, seed + 101);
            float fine = TileFbm(u, v, 24, 3, seed + 211);
            float lichen = SS(0.66f, 0.84f, TileFbm(u, v, 10, 3, seed + 307));

            Color earth = new Color(0.14f, 0.13f, 0.14f);
            Color deepMoss = new Color(0.16f, 0.25f, 0.18f);
            Color velvetMoss = new Color(0.24f, 0.34f, 0.24f);
            Color duskLichen = new Color(0.32f, 0.36f, 0.33f);

            c = Color.Lerp(earth, deepMoss, SS(0.26f, 0.65f, patch));
            c = Color.Lerp(c, velvetMoss, SS(0.45f, 0.85f, macro * 0.6f + fine * 0.4f));
            c = Color.Lerp(c, duskLichen, lichen * 0.32f);
            c *= 0.88f + fine * 0.22f;
            c.a = 1f;
            h = patch * 0.55f + fine * 0.45f;
        }

        static void SampleGodStone(float u, float v, int seed, out Color c, out float h)
        {
            float macro = TileFbm(u, v, 4, 4, seed);
            float grain = TileFbm(u, v, 16, 4, seed + 59);
            float streak = TileFbm(u * 1.4f, v * 0.35f + macro * 0.12f, 6, 4, seed + 131);
            float crackField = Mathf.Abs(TileFbm(u + macro * 0.07f, v - macro * 0.05f, 6, 3, seed + 223) - 0.5f);
            float crevice = 1f - SS(0.012f, 0.065f, crackField);
            float mossInCrevice = SS(0.54f, 0.78f, streak) * 0.55f + crevice * 0.45f;

            Color stoneDark = new Color(0.30f, 0.35f, 0.37f);
            Color stoneLight = new Color(0.56f, 0.58f, 0.59f);
            Color mossTint = new Color(0.19f, 0.28f, 0.21f);

            c = Color.Lerp(stoneDark, stoneLight, SS(0.22f, 0.82f, macro * 0.65f + grain * 0.35f));
            c = Color.Lerp(c, mossTint, Mathf.Clamp01(mossInCrevice * 0.58f));
            c *= 1f - crevice * 0.34f;
            c.a = 1f;
            h = macro * 0.45f + grain * 0.55f - crevice * 0.42f;
        }

        static void SampleFlagstone(float u, float v, int seed, out Color c, out float h)
        {
            // Smooth Voronoi organic stepping slabs (never square grid tiles)
            const int cells = 4;
            float gx = u * cells;
            float gy = v * cells;
            int cx = Mathf.FloorToInt(gx);
            int cy = Mathf.FloorToInt(gy);

            float d1 = 10f, d2 = 10f;
            float bestTint = 0.5f;

            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = cx + ox;
                    int ny = cy + oy;
                    int wx = ((nx % cells) + cells) % cells;
                    int wy = ((ny % cells) + cells) % cells;
                    float px = nx + 0.2f + Hash2(wx, wy, seed + 17) * 0.6f;
                    float py = ny + 0.2f + Hash2(wx, wy, seed + 43) * 0.6f;
                    float dist = Vector2.Distance(new Vector2(gx, gy), new Vector2(px, py));
                    if (dist < d1)
                    {
                        d2 = d1;
                        d1 = dist;
                        bestTint = Hash2(wx, wy, seed + 89);
                    }
                    else if (dist < d2)
                    {
                        d2 = dist;
                    }
                }
            }

            float edge = d2 - d1;
            float noise = TileFbm(u, v, 12, 4, seed + 149);
            float slabMask = SS(0.055f, 0.145f, edge + (noise - 0.5f) * 0.045f);

            Color mossSeam = new Color(0.14f, 0.22f, 0.16f);
            Color slab = Color.Lerp(new Color(0.32f, 0.35f, 0.38f), new Color(0.48f, 0.49f, 0.50f), bestTint * 0.6f + noise * 0.4f);

            c = Color.Lerp(mossSeam, slab, slabMask);
            c.a = 1f;
            h = slabMask * 0.72f + noise * 0.28f;
        }

        static void SampleObsidian(float u, float v, int seed, out Color c, out float h)
        {
            float flow = TileFbm(u * 0.6f, v * 2.0f, 6, 4, seed);
            float sheen = TileFbm(u + flow * 0.14f, v * 1.6f, 10, 4, seed + 79);
            float flute = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 16f);

            Color darkObs = new Color(0.07f, 0.06f, 0.10f);
            Color violetVein = new Color(0.20f, 0.15f, 0.28f);
            c = Color.Lerp(darkObs, violetVein, SS(0.48f, 0.86f, sheen) * 0.55f);
            c *= 0.85f + flute * 0.15f;
            c.a = 1f;
            h = sheen * 0.55f + flute * 0.25f + flow * 0.20f;
        }

        static void SampleBark(float u, float v, int seed, out Color c, out float h)
        {
            float twist = TileFbm(u, v * 0.5f, 4, 3, seed) * 0.16f;
            float ridges = TileFbm(u + twist, v * 0.25f, 14, 4, seed + 61);
            float fine = TileFbm(u, v, 24, 3, seed + 137);
            float mossStreak = SS(0.62f, 0.84f, TileFbm(u, v, 6, 3, seed + 251));

            Color barkCrevice = new Color(0.12f, 0.09f, 0.11f);
            Color barkRidge = new Color(0.29f, 0.23f, 0.23f);
            Color barkMoss = new Color(0.18f, 0.27f, 0.20f);

            float furrow = SS(0.24f, 0.78f, ridges);
            c = Color.Lerp(barkCrevice, barkRidge, furrow);
            c = Color.Lerp(c, barkMoss, mossStreak * (1f - furrow * 0.6f) * 0.55f);
            c *= 0.88f + fine * 0.22f;
            c.a = 1f;
            h = furrow * 0.75f + fine * 0.25f;
        }

        static Texture2D BuildPetalTexture(string name, int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 = base, 1 = tip
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float cx = Mathf.Abs(u - 0.5f) * 2f;
                    float veins = 0.5f + 0.5f * Mathf.Sin((u - 0.5f) * 28f * (1f + v * 0.4f) + Mathf.Sin(v * 6f) * 0.8f);
                    float midrib = Mathf.Exp(-cx * cx * 28f);
                    float grad = SS(0.05f, 0.92f, v);

                    Color baseCol = new Color(0.32f, 0.22f, 0.38f, 1f);
                    Color tipCol = new Color(0.92f, 0.88f, 0.96f, 1f);
                    Color c = Color.Lerp(baseCol, tipCol, grad);
                    c *= 0.88f + veins * 0.10f + midrib * 0.09f;
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            return SaveTexturePng(name + ".png", size, size, pixels, isNormal: false, clamp: true, alphaClip: false);
        }

        // ---- Smooth Anti-Aliased Alpha-Cutout Botanical Silhouettes ----

        static void PaintLeafEllipse(Color[] buf, int size, Vector2 center, float angleRad, float length, float width, Color leafBase, Color leafTip)
        {
            float cosA = Mathf.Cos(angleRad);
            float sinA = Mathf.Sin(angleRad);
            float pad = Mathf.Max(length, width) + 0.02f;
            int xMin = Mathf.Clamp(Mathf.FloorToInt((center.x - pad) * size), 0, size - 1);
            int xMax = Mathf.Clamp(Mathf.CeilToInt((center.x + pad) * size), 0, size - 1);
            int yMin = Mathf.Clamp(Mathf.FloorToInt((center.y - pad) * size), 0, size - 1);
            int yMax = Mathf.Clamp(Mathf.CeilToInt((center.y + pad) * size), 0, size - 1);

            for (int py = yMin; py <= yMax; py++)
            {
                float v = (py + 0.5f) / size;
                for (int px = xMin; px <= xMax; px++)
                {
                    float u = (px + 0.5f) / size;
                    float dx = u - center.x;
                    float dy = v - center.y;
                    float lx = dx * cosA + dy * sinA; // along leaf axis (-length..+length)
                    float ly = -dx * sinA + dy * cosA;

                    float nx = lx / Mathf.Max(0.001f, length);
                    if (Mathf.Abs(nx) > 1.05f) continue;

                    // Tapered pointed botanical leaf silhouette (wider near base, tapering to pointed tip)
                    float t01 = nx * 0.5f + 0.5f;
                    float profile = Mathf.Sin(Mathf.Clamp01(t01) * Mathf.PI) * Mathf.Lerp(1.18f, 0.72f, t01);
                    float halfW = width * profile;
                    float d = Mathf.Abs(ly) - halfW;
                    float endCap = (Mathf.Abs(nx) - 1f) * length;
                    float sdf = Mathf.Max(d, endCap);

                    float alpha = 1f - SS(-0.0035f, 0.0035f, sdf);
                    if (alpha <= 0.005f) continue;

                    float vein = Mathf.Exp(-Mathf.Pow(ly / Mathf.Max(0.002f, width * 0.25f), 2f)) * 0.14f;
                    Color col = Color.Lerp(leafBase, leafTip, t01);
                    col.r = Mathf.Clamp01(col.r + vein * 0.45f);
                    col.g = Mathf.Clamp01(col.g + vein * 0.55f);
                    col.b = Mathf.Clamp01(col.b + vein * 0.40f);
                    col.a = alpha;

                    int idx = py * size + px;
                    if (alpha > buf[idx].a)
                    {
                        buf[idx] = new Color(
                            Mathf.Lerp(buf[idx].r, col.r, alpha),
                            Mathf.Lerp(buf[idx].g, col.g, alpha),
                            Mathf.Lerp(buf[idx].b, col.b, alpha),
                            Mathf.Max(buf[idx].a, alpha));
                    }
                }
            }
        }

        static void PaintBranchSegment(Color[] buf, int size, Vector2 a, Vector2 b, float rA, float rB, Color col)
        {
            float pad = Mathf.Max(rA, rB) + 0.015f;
            int xMin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, b.x) - pad) * size), 0, size - 1);
            int xMax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.x, b.x) + pad) * size), 0, size - 1);
            int yMin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y, b.y) - pad) * size), 0, size - 1);
            int yMax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.y, b.y) + pad) * size), 0, size - 1);

            for (int py = yMin; py <= yMax; py++)
            {
                float v = (py + 0.5f) / size;
                for (int px = xMin; px <= xMax; px++)
                {
                    float u = (px + 0.5f) / size;
                    float d = DistToSegment(new Vector2(u, v), a, b, out float t);
                    float r = Mathf.Lerp(rA, rB, t);
                    float alpha = 1f - SS(r - 0.0025f, r + 0.0025f, d);
                    if (alpha <= 0.005f) continue;

                    int idx = py * size + px;
                    buf[idx] = new Color(
                        Mathf.Lerp(buf[idx].r, col.r, alpha),
                        Mathf.Lerp(buf[idx].g, col.g, alpha),
                        Mathf.Lerp(buf[idx].b, col.b, alpha),
                        Mathf.Max(buf[idx].a, alpha));
                }
            }
        }

        static void DilateAlphaColors(Color[] buf, int size, int passes = 6)
        {
            // Prevent black fringes on mipmaps of alpha-cutout textures by bleeding RGB outward
            var tmp = new Color[buf.Length];
            for (int p = 0; p < passes; p++)
            {
                System.Array.Copy(buf, tmp, buf.Length);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int idx = y * size + x;
                        if (buf[idx].a > 0.15f) continue;
                        Vector3 sum = Vector3.zero;
                        int cnt = 0;
                        for (int oy = -1; oy <= 1; oy++)
                        {
                            int ny = y + oy;
                            if (ny < 0 || ny >= size) continue;
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                int nx = x + ox;
                                if (nx < 0 || nx >= size) continue;
                                Color nc = buf[ny * size + nx];
                                if (nc.a > 0.15f || (nc.r + nc.g + nc.b) > 0.02f)
                                {
                                    sum += new Vector3(nc.r, nc.g, nc.b);
                                    cnt++;
                                }
                            }
                        }
                        if (cnt > 0)
                        {
                            sum /= cnt;
                            tmp[idx] = new Color(sum.x, sum.y, sum.z, buf[idx].a);
                        }
                    }
                }
                System.Array.Copy(tmp, buf, buf.Length);
            }
        }

        /// <summary>Graceful hanging weeping-willow strands lined with narrow lanceolate leaves.</summary>
        static Texture2D BuildWillowFrondAlpha(string name, int size)
        {
            var buf = new Color[size * size];
            Color twig = new Color(0.28f, 0.25f, 0.24f, 1f);
            Color leafDark = new Color(0.58f, 0.72f, 0.66f, 1f);
            Color leafLight = new Color(0.86f, 0.94f, 0.88f, 1f);

            // Top hanging branchlet
            PaintBranchSegment(buf, size, new Vector2(0.08f, 0.95f), new Vector2(0.92f, 0.94f), 0.014f, 0.008f, twig);

            float[] strandXs = { 0.14f, 0.26f, 0.38f, 0.50f, 0.63f, 0.75f, 0.87f };
            float[] strandLens = { 0.74f, 0.84f, 0.90f, 0.92f, 0.88f, 0.82f, 0.70f };

            for (int s = 0; s < strandXs.Length; s++)
            {
                float sx = strandXs[s];
                float len = strandLens[s];
                float swayDir = (s % 2 == 0 ? 1f : -1f) * 0.028f;
                int segs = 12;
                Vector2 prev = new Vector2(sx, 0.94f);

                for (int i = 1; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    float nx = sx + Mathf.Sin(t * Mathf.PI * 1.2f + s) * swayDir;
                    float ny = 0.94f - t * len;
                    Vector2 curr = new Vector2(nx, ny);
                    PaintBranchSegment(buf, size, prev, curr, 0.0045f * (1f - t * 0.5f), 0.003f, twig);

                    // Paired slender willow leaves drooping cleanly along each hanging vine
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float lt = Mathf.Clamp01(t - 0.03f);
                        Vector2 attach = Vector2.Lerp(prev, curr, 0.5f);
                        float ang = -Mathf.PI * 0.5f + side * (0.48f + 0.14f * Mathf.Sin(i * 1.7f + s));
                        float lLen = Mathf.Lerp(0.068f, 0.044f, lt);
                        float lWid = Mathf.Lerp(0.015f, 0.010f, lt);
                        Vector2 leafCenter = attach + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (lLen * 0.82f);
                        PaintLeafEllipse(buf, size, leafCenter, ang, lLen, lWid, leafDark, leafLight);
                    }
                    prev = curr;
                }
            }

            DilateAlphaColors(buf, size, 8);
            return SaveTexturePng(name + ".png", size, size, buf, isNormal: false, clamp: true, alphaClip: true);
        }

        /// <summary>Crooked gothic yew & ancient oak bough sprays with delicate forked twigs and airy leaf clusters.</summary>
        static Texture2D BuildYewBranchAlpha(string name, int size)
        {
            var buf = new Color[size * size];
            Color twig = new Color(0.26f, 0.21f, 0.22f, 1f);
            Color leafDark = new Color(0.56f, 0.68f, 0.62f, 1f);
            Color leafLight = new Color(0.84f, 0.92f, 0.84f, 1f);

            // Central gnarled stem rising from bottom-center (u=0.5, v=0.04) and forking outward
            Vector2 root = new Vector2(0.50f, 0.04f);
            Vector2 mid = new Vector2(0.48f, 0.36f);
            Vector2 tip = new Vector2(0.52f, 0.88f);
            PaintBranchSegment(buf, size, root, mid, 0.018f, 0.011f, twig);
            PaintBranchSegment(buf, size, mid, tip, 0.011f, 0.004f, twig);

            Vector2[] subStarts = { new Vector2(0.49f, 0.22f), new Vector2(0.49f, 0.26f), new Vector2(0.48f, 0.44f), new Vector2(0.49f, 0.50f), new Vector2(0.50f, 0.68f), new Vector2(0.51f, 0.72f) };
            Vector2[] subEnds   = { new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.48f), new Vector2(0.12f, 0.72f), new Vector2(0.88f, 0.74f), new Vector2(0.24f, 0.92f), new Vector2(0.78f, 0.90f) };

            void DressTwig(Vector2 a, Vector2 b, int pairs, float leafLen, float leafWid)
            {
                PaintBranchSegment(buf, size, a, b, 0.008f, 0.003f, twig);
                Vector2 dir = (b - a).normalized;
                float baseAng = Mathf.Atan2(dir.y, dir.x);
                for (int i = 1; i <= pairs; i++)
                {
                    float t = i / (float)(pairs + 0.5f);
                    Vector2 p = Vector2.Lerp(a, b, t);
                    float scale = Mathf.Lerp(1.05f, 0.62f, t);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ang = baseAng + side * (0.68f + 0.16f * Mathf.Sin(i * 2.1f));
                        float ll = leafLen * scale;
                        float lw = leafWid * scale;
                        Vector2 c = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (ll * 0.8f);
                        PaintLeafEllipse(buf, size, c, ang, ll, lw, leafDark, leafLight);
                    }
                }
                // Terminal leaf
                Vector2 tipC = b + dir * (leafLen * 0.45f);
                PaintLeafEllipse(buf, size, tipC, baseAng, leafLen * 0.7f, leafWid * 0.7f, leafDark, leafLight);
            }

            for (int i = 0; i < subStarts.Length; i++)
                DressTwig(subStarts[i], subEnds[i], 7, 0.078f, 0.024f);

            DressTwig(mid, tip, 8, 0.074f, 0.023f);

            DilateAlphaColors(buf, size, 8);
            return SaveTexturePng(name + ".png", size, size, buf, isNormal: false, clamp: true, alphaClip: true);
        }

        /// <summary>Tangled ancient ivy & yew hedge sprigs for organic breathing hedge silhouettes.</summary>
        static Texture2D BuildHedgeSprigAlpha(string name, int size)
        {
            var buf = new Color[size * size];
            Color stem = new Color(0.22f, 0.20f, 0.19f, 1f);
            Color leafDark = new Color(0.52f, 0.66f, 0.58f, 1f);
            Color leafLight = new Color(0.80f, 0.90f, 0.80f, 1f);

            var rng = new System.Random(421);
            for (int r = 0; r < 6; r++)
            {
                float bx = 0.22f + r * 0.112f;
                Vector2 p0 = new Vector2(bx, 0.04f);
                Vector2 p1 = new Vector2(bx + ((float)rng.NextDouble() - 0.5f) * 0.22f, 0.48f);
                Vector2 p2 = new Vector2(Mathf.Clamp(p1.x + ((float)rng.NextDouble() - 0.5f) * 0.28f, 0.10f, 0.90f), 0.84f + (float)rng.NextDouble() * 0.10f);
                PaintBranchSegment(buf, size, p0, p1, 0.008f, 0.005f, stem);
                PaintBranchSegment(buf, size, p1, p2, 0.005f, 0.003f, stem);

                for (int k = 0; k < 10; k++)
                {
                    float t = (k + 0.5f) / 10f;
                    Vector2 pt = t < 0.5f ? Vector2.Lerp(p0, p1, t * 2f) : Vector2.Lerp(p1, p2, (t - 0.5f) * 2f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ang = Mathf.PI * 0.5f + side * (0.55f + (float)rng.NextDouble() * 0.65f);
                        float ll = 0.055f + (float)rng.NextDouble() * 0.035f;
                        float lw = 0.025f + (float)rng.NextDouble() * 0.014f;
                        PaintLeafEllipse(buf, size, pt + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (ll * 0.72f), ang, ll, lw, leafDark, leafLight);
                    }
                }
            }

            DilateAlphaColors(buf, size, 8);
            return SaveTexturePng(name + ".png", size, size, buf, isNormal: false, clamp: true, alphaClip: true);
        }

        /// <summary>Graceful pinnate dark-fantasy fern frond silhouette.</summary>
        static Texture2D BuildFernFrondAlpha(string name, int size)
        {
            var buf = new Color[size * size];
            Color rachis = new Color(0.32f, 0.36f, 0.26f, 1f);
            Color pinnaBase = new Color(0.58f, 0.74f, 0.60f, 1f);
            Color pinnaTip = new Color(0.86f, 0.94f, 0.78f, 1f);

            int steps = 18;
            Vector2 prev = new Vector2(0.50f, 0.03f);
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 curr = new Vector2(0.50f + Mathf.Sin(t * Mathf.PI) * 0.025f, 0.03f + t * 0.91f);
                PaintBranchSegment(buf, size, prev, curr, Mathf.Lerp(0.011f, 0.0025f, t), Mathf.Lerp(0.009f, 0.002f, t), rachis);

                if (i >= 2)
                {
                    // Pinnae widest near lower third, gracefully tapering to fine tip
                    float envelope = Mathf.Sin(Mathf.Pow(t, 0.82f) * Mathf.PI);
                    float len = Mathf.Lerp(0.035f, 0.21f, envelope);
                    float wid = Mathf.Lerp(0.010f, 0.024f, envelope);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ang = Mathf.PI * 0.5f - side * Mathf.Lerp(1.22f, 0.58f, t);
                        Vector2 c = curr + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (len * 0.88f);
                        PaintLeafEllipse(buf, size, c, ang, len, wid, pinnaBase, pinnaTip);
                    }
                }
                prev = curr;
            }

            DilateAlphaColors(buf, size, 8);
            return SaveTexturePng(name + ".png", size, size, buf, isNormal: false, clamp: true, alphaClip: true);
        }

        /// <summary>Slender arching lakeside sedge reeds and feathery dusk seed plumes.</summary>
        static Texture2D BuildReedBladeAlpha(string name, int size)
        {
            var buf = new Color[size * size];
            Color baseC = new Color(0.54f, 0.62f, 0.52f, 1f);
            Color tipC = new Color(0.88f, 0.86f, 0.74f, 1f);
            Color plumeC = new Color(0.92f, 0.84f, 0.72f, 1f);

            float[] xs = { 0.14f, 0.24f, 0.34f, 0.44f, 0.54f, 0.64f, 0.74f, 0.85f };
            float[] hs = { 0.72f, 0.88f, 0.94f, 0.82f, 0.96f, 0.86f, 0.90f, 0.74f };
            float[] bends = { -0.10f, -0.06f, 0.08f, -0.09f, 0.07f, 0.11f, -0.05f, 0.10f };

            for (int r = 0; r < xs.Length; r++)
            {
                Vector2 prev = new Vector2(xs[r], 0.01f);
                int segs = 14;
                for (int i = 1; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    Vector2 curr = new Vector2(xs[r] + bends[r] * t * t, 0.01f + hs[r] * t);
                    float w0 = Mathf.Lerp(0.012f, 0.002f, t);
                    float w1 = Mathf.Lerp(0.011f, 0.0015f, t);
                    PaintBranchSegment(buf, size, prev, curr, w0, w1, Color.Lerp(baseC, tipC, t));
                    prev = curr;
                }
                // Delicate dusk seed plume on tall reeds
                if (r == 2 || r == 4 || r == 6)
                {
                    PaintLeafEllipse(buf, size, prev - new Vector2(bends[r] * 0.08f, 0.05f), Mathf.PI * 0.5f - bends[r] * 1.4f, 0.085f, 0.022f, tipC, plumeC);
                }
            }

            DilateAlphaColors(buf, size, 8);
            return SaveTexturePng(name + ".png", size, size, buf, isNormal: false, clamp: true, alphaClip: true);
        }

        /// <summary>Smooth radial Gaussian disc for glowing pollen particles — zero squares.</summary>
        static Texture2D BuildPollenDisc(string name, int size)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    float a = Mathf.Exp(-r2 * 5.2f) * Mathf.Clamp01(1f - r2);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return SaveTexturePng(name + ".png", size, size, pixels, isNormal: false, clamp: true, alphaClip: false);
        }

        static Texture2D SaveTexturePng(string fileName, int w, int h, Color[] pixels, bool isNormal, bool clamp, bool alphaClip)
        {
            string assetPath = TexFolder + "/" + fileName;
            string fullPath = Path.GetFullPath(assetPath);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, isNormal);
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !isNormal;
                imp.alphaIsTransparency = alphaClip || fileName.Contains("Pollen");
                imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 4;
                imp.mipmapEnabled = true;
                imp.mipMapsPreserveCoverage = alphaClip;
                imp.alphaTestReferenceValue = 0.42f;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }
    }
}
#endif
