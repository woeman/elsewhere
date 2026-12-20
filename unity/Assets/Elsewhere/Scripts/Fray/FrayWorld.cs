using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Car;
using static Elsewhere.Fray.FrayRng;

namespace Elsewhere.Fray
{
    /// <summary>
    /// One battlefield's land (preview/fray-ride/world.js): heights on a grid, the coloured terrain, a ring of
    /// far mountains, the sky, water, trees, rocks and bushes, grass that follows the camera, weather and mist,
    /// and the field's own things (the wall across the pass, the bowmen's stakes, the wagon ring, the yurts).
    /// Shape from FrayField, every colour from FrayArt.Looks.
    /// </summary>
    public class FrayWorld : MonoBehaviour
    {
        public FrayField f;
        public FrayArt.Look look;
        float q;
        int n; float[] H;
        public Material skyMat, grassMat;
        Texture2D hTex;
        public Vector3 sunDir;
        readonly List<Light> flames = new List<Light>();
        Transform sky;
        public float flash;

        public static FrayWorld Build(Transform parent, FrayField field, FrayArt.Look look, float quality)
        {
            var go = new GameObject("Field " + field.id); go.transform.SetParent(parent, false);
            var w = go.AddComponent<FrayWorld>();
            w.f = field; w.look = look; w.q = quality;
            w.BuildHeights(); w.BuildTerrain(); w.BuildFarRing(); w.BuildSky();
            if (field.hasWater) w.BuildWater();
            w.BuildScenery(); w.BuildGrass(); w.BuildWeather(); w.BuildSpecials();
            return w;
        }

        static Color C(string hex) => FrayArt.Hex(hex);

        void BuildHeights()
        {
            n = f.res + 1; H = new float[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    H[j * n + i] = f.height(-f.size / 2 + i / (float)f.res * f.size, -f.size / 2 + j / (float)f.res * f.size);
        }

        /// <summary>Bilinear height: everything that stands on the ground asks this.</summary>
        public float GroundY(float x, float z)
        {
            float gx = (x / f.size + 0.5f) * f.res, gz = (z / f.size + 0.5f) * f.res;
            gx = Mathf.Min(f.res - 0.001f, Mathf.Max(0, gx)); gz = Mathf.Min(f.res - 0.001f, Mathf.Max(0, gz));
            int i = (int)gx, j = (int)gz; float u = gx - i, v = gz - j;
            float a = H[j * n + i], b = H[j * n + i + 1], c = H[(j + 1) * n + i], d = H[(j + 1) * n + i + 1];
            return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v;
        }
        public float SlopeAt(float x, float z)
        {
            float e = f.size / f.res;
            float dx = GroundY(x + e, z) - GroundY(x - e, z), dz = GroundY(x, z + e) - GroundY(x, z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2 * e);
        }
        public float WaterDepth(float x, float z) => f.hasWater ? Mathf.Max(0, f.water - GroundY(x, z)) : 0;

        Vector3 NormalAt(int i, int j)
        {
            float e = f.size / f.res;
            float hl = H[j * n + Mathf.Max(0, i - 1)], hr = H[j * n + Mathf.Min(n - 1, i + 1)];
            float hd = H[Mathf.Max(0, j - 1) * n + i], hu = H[Mathf.Min(n - 1, j + 1) * n + i];
            float sx = (i > 0 && i < n - 1) ? 2 * e : e, sz = (j > 0 && j < n - 1) ? 2 * e : e;
            return new Vector3(-(hr - hl) / sx, 1, -(hu - hd) / sz).normalized;
        }

        void BuildTerrain()
        {
            var nz = new FrayNoise(5);
            Color grass = C(look.grass), dry = C(look.dry), accent = C(look.accent), mud = C(look.mud), sand = C(look.sand), rock = C(look.rock), snow = C(look.snow);
            var verts = new Vector3[n * n]; var norms = new Vector3[n * n]; var cols = new Color[n * n];
            var tex = new Color[n * n];
            float snowLine = f.id == "pass" ? 70 : f.id == "steppe" ? 260 : 170;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    float x = -f.size / 2 + i / (float)f.res * f.size, z = -f.size / 2 + j / (float)f.res * f.size, y = H[k];
                    var nn = NormalAt(i, j);
                    float slope = Mathf.Sqrt(1 - Mathf.Min(1, nn.y * nn.y)) / Mathf.Max(0.05f, nn.y);
                    var g = f.ground(x, z, y, slope);
                    var tmp = Color.Lerp(grass, dry, Smooth(-0.3f, 0.6f, nz.Fbm(x / 90.0, z / 90.0, 3)) * 0.7f);
                    if (g.accent > 0) tmp = Color.Lerp(tmp, accent, Mathf.Min(1, g.accent));
                    if (g.mud > 0) tmp = Color.Lerp(tmp, mud, Mathf.Min(1, g.mud));
                    if (g.sand > 0) tmp = Color.Lerp(tmp, sand, Mathf.Min(1, g.sand));
                    tmp = Color.Lerp(tmp, rock, Smooth(0.55f, 1.1f, slope));
                    tmp = Color.Lerp(tmp, snow, Smooth(snowLine, snowLine + 40, y + nz.Fbm(x / 50.0, z / 50.0) * 25) * (1 - Smooth(0.9f, 1.4f, slope) * 0.6f));
                    float ao = 0.88f + 0.12f * nz.Fbm(x / 9.0, z / 9.0, 2);
                    verts[k] = new Vector3(x, y, z); norms[k] = nn; cols[k] = new Color(tmp.r * ao, tmp.g * ao, tmp.b * ao, 1);
                    // heights + grass amount for the grass shader
                    float gr = f.grass(x, z, y) * (1 - Smooth(0.5f, 0.8f, slope)) * (1 - Mathf.Min(1, g.mud * 1.2f)) * (1 - Mathf.Min(1, g.sand * 1.5f));
                    if (f.hasWater && y < f.water + 0.1f) gr = 0;
                    tex[k] = new Color(y, gr, g.accent, 1);
                }
            var tris = new int[f.res * f.res * 6]; int t = 0;
            for (int j = 0; j < f.res; j++)
                for (int i = 0; i < f.res; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var m = new Mesh { name = "Fray terrain", indexFormat = IndexFormat.UInt32 };
            m.vertices = verts; m.normals = norms; m.colors = cols; m.triangles = tris; m.RecalculateBounds();
            var go = new GameObject("Terrain"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = CarArt.Lit(Color.white, 0.03f); mr.shadowCastingMode = ShadowCastingMode.On;
            hTex = new Texture2D(n, n, TextureFormat.RGBAFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Fray heights" };
            hTex.SetPixels(tex); hTex.Apply(false);
        }

        void BuildFarRing()
        {
            var nz = new FrayNoise(77 + f.id.Length);
            float inner = f.size * 0.45f, outer = f.size * 2.4f; int segA = 160, segR = 24;
            Color rock = C(look.rock), snow = C(look.snow), haze = C(look.fog);
            float tall = f.id == "steppe" ? 1.3f : 1;
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            for (int j = 0; j <= segR; j++)
                for (int i = 0; i <= segA; i++)
                {
                    float r = inner + (outer - inner) * j / segR, a = i / (float)segA * Mathf.PI * 2;
                    float x = Mathf.Cos(a) * r, z = -Mathf.Sin(a) * r;
                    float tt = Smooth(inner, inner + f.size * 0.6f, r);
                    float ridge = Mathf.Pow(nz.Ridge(x / 700.0, z / 700.0, 5), 1.3f);
                    float h = -40 + tt * (120 + ridge * 620 * tall) - 0.5f;
                    v.Add(new Vector3(x, h, z));
                    var col = Color.Lerp(Color.Lerp(rock, snow, Smooth(260, 420, h + ridge * 60)), haze, 0.35f + 0.4f * Smooth(inner, outer, r));
                    c.Add(col);
                }
            for (int j = 0; j < segR; j++)
                for (int i = 0; i < segA; i++)
                {
                    int a = j * (segA + 1) + i, b = a + 1, cc = a + segA + 1, d = cc + 1;
                    tr.Add(a); tr.Add(b); tr.Add(cc); tr.Add(b); tr.Add(d); tr.Add(cc);
                }
            var m = new Mesh { name = "Far mountains" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds();
            // make sure faces point up whichever way the ring was wound
            if (m.normals[segA + 2].y < 0) { for (int i = 0; i < tr.Count; i += 3) (tr[i + 1], tr[i + 2]) = (tr[i + 2], tr[i + 1]); m.SetTriangles(tr, 0); m.RecalculateNormals(); }
            var go = new GameObject("Far mountains"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = CarArt.Lit(Color.white, 0.02f); mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void BuildSky()
        {
            sunDir = look.sunDir.normalized;
            skyMat = new Material(Resources.Load<Shader>("Fray/FraySky")) { name = "Fray sky" };
            skyMat.SetColor("_Zen", C(look.zenith)); skyMat.SetColor("_Hor", C(look.horizon)); skyMat.SetColor("_Sun", C(look.sun));
            skyMat.SetVector("_SunDir", sunDir); skyMat.SetFloat("_Glow", look.sunGlow); skyMat.SetFloat("_Night", f.id == "pass" ? 1 : 0);
            var m = new CarMesh().Sphere(5000, 32, 16, Vector3.one).ToMesh("Sky");
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            var go = new GameObject("Sky"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = skyMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            sky = go.transform;
        }

        void BuildWater()
        {
            float s = f.size * 1.2f;
            var m = new Mesh { name = "Water" };
            m.vertices = new[] { new Vector3(-s, 0, -s), new Vector3(-s, 0, s), new Vector3(s, 0, s), new Vector3(s, 0, -s) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.RecalculateBounds();
            var c = C(look.water);
            var go = new GameObject("Water"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, f.water, 0);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = FrayFxKit.Mat(FrayFxKit.Water, new Color(c.r, c.g, c.b, 0.86f)); mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Scatter(int count, System.Func<float, float, float, float, float> density, int seed, System.Action<float, float, float, System.Func<double>> cb)
        {
            var r = FrayRng.Make(seed); int placed = 0;
            for (int t = 0; t < count * 8 && placed < count; t++)
            {
                float x = (float)(r() - 0.5) * f.size * 0.98f, z = (float)(r() - 0.5) * f.size * 0.98f;
                float h = GroundY(x, z), s = SlopeAt(x, z);
                if (f.hasWater && h < f.water + 0.3f) continue;
                if (r() > density(x, z, h, s)) continue;
                cb(x, h, z, r); placed++;
            }
        }

        static Matrix4x4 M(float x, float y, float z, float s, float yaw, float tilt = 0)
            => Matrix4x4.TRS(new Vector3(x, y, z), CarMesh.Rxyz(tilt, yaw, tilt * 0.5f), new Vector3(s, s * (0.85f + 0.3f * Random.value), s));

        void Instanced(Mesh mesh, List<Matrix4x4> list, bool shadows = true)
        {
            if (list.Count == 0) return;
            Instances.Add(gameObject, mesh.name, mesh, CarArt.Lit(Color.white, 0.05f), list, shadows);
        }

        void BuildScenery()
        {
            string kind = look.trees;
            if (kind != "none")
            {
                var variants = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
                Scatter(Mathf.RoundToInt(5000 * q), f.trees, 101, (x, h, z, r) => variants[(int)(r() * 3)].Add(M(x, h - 0.3f, z, 0.8f + (float)r() * 0.9f, (float)r() * 6.28f)));
                for (int i = 0; i < 3; i++) Instanced(FrayArt.Tree(kind, i), variants[i]);
            }
            var rocks = new List<Matrix4x4>();
            Scatter(Mathf.RoundToInt(1400 * q), f.rocks, 202, (x, h, z, r) => { float a = (float)r(), b = (float)r(); rocks.Add(M(x, h - 0.4f, z, 0.6f + a * b * 5, (float)r() * 6.28f, (float)r() * 0.4f)); });
            Instanced(FrayArt.Rock(3), rocks);
            if (f.bushes != null)
            {
                var b = new List<Matrix4x4>();
                Scatter(Mathf.RoundToInt(3500 * q), f.bushes, 303, (x, h, z, r) => b.Add(M(x, h - 0.1f, z, 0.35f + (float)r() * 0.5f, (float)r() * 6.28f)));
                Instanced(FrayArt.Bush(look.accent), b, false);
            }
        }

        void BuildGrass()
        {
            int count = Mathf.RoundToInt(42000 * Mathf.Min(1, q));
            const float W = 90;
            var r = FrayRng.Make(9);
            var blade = new[] { new Vector3(-0.06f, 0, 0), new Vector3(0.06f, 0, 0), new Vector3(-0.04f, 0.5f, 0.02f), new Vector3(0.04f, 0.5f, 0.02f), new Vector3(0, 1, 0.08f) };
            int[] bi = { 0, 1, 2, 1, 3, 2, 2, 3, 4 };
            var v = new Vector3[count * 5]; var off = new Vector4[count * 5]; var t = new int[count * 9];
            for (int i = 0; i < count; i++)
            {
                var o = new Vector4((float)r() * W, (float)r() * W, (float)r() * 6.28f, 0.5f + (float)r());
                for (int k = 0; k < 5; k++) { v[i * 5 + k] = blade[k]; off[i * 5 + k] = o; }
                for (int k = 0; k < 9; k++) t[i * 9 + k] = i * 5 + bi[k];
            }
            var m = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.SetUVs(1, off); m.triangles = t;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            grassMat = new Material(Resources.Load<Shader>("Fray/FrayGrass")) { name = "Fray grass" };
            grassMat.SetColor("_Base", C(look.grassBase)); grassMat.SetColor("_Tip", C(look.grassTip)); grassMat.SetColor("_Accent", C(look.accent));
            grassMat.SetColor("_SunTint", C(look.lightSun) * 0.55f);
            Shader.SetGlobalTexture("_FyH", hTex); Shader.SetGlobalFloat("_FySize", f.size); Shader.SetGlobalFloat("_FyGrassW", W);
            var go = new GameObject("Grass"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = grassMat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void BuildWeather()
        {
            string w = look.weather;
            if (w != "none")
            {
                int count = w == "rain" ? 2600 : w == "drizzle" ? 1400 : w == "snow" ? 2600 : 500;
                float box = w == "dust" ? 160 : 70;
                var r = FrayRng.Make(4);
                bool streak = w == "rain" || w == "drizzle";
                float size = w == "rain" ? 0.9f : w == "drizzle" ? 0.5f : w == "snow" ? 0.22f : 2.5f;
                var v = new Vector3[count * 4]; var uv = new Vector2[count * 4]; var uv2 = new Vector4[count * 4]; var t = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    var s = new Vector3((float)r() * box, (float)r() * 40, (float)r() * box);
                    var seed = new Vector4((float)r() * 0.999f, size, 0, 0);
                    for (int k = 0; k < 4; k++) { v[i * 4 + k] = s; uv2[i * 4 + k] = seed; }
                    if (streak) { uv[i * 4] = new Vector2(-0.5f, 0); uv[i * 4 + 1] = new Vector2(0.5f, 0); uv[i * 4 + 2] = new Vector2(0.5f, 1); uv[i * 4 + 3] = new Vector2(-0.5f, 1); }
                    else { uv[i * 4] = new Vector2(-0.5f, -0.5f); uv[i * 4 + 1] = new Vector2(0.5f, -0.5f); uv[i * 4 + 2] = new Vector2(0.5f, 0.5f); uv[i * 4 + 3] = new Vector2(-0.5f, 0.5f); }
                    t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 2; t[i * 6 + 2] = i * 4 + 1; t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 3; t[i * 6 + 5] = i * 4 + 2;
                }
                var m = new Mesh { name = "Weather" }; m.vertices = v; m.uv = uv; m.SetUVs(1, uv2); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
                float alpha = w == "rain" ? 0.35f : w == "drizzle" ? 0.22f : w == "snow" ? 0.9f : 0.12f;
                var mat = FrayFxKit.Mat(FrayFxKit.Weather, new Color(1, 1, 1, alpha));
                Shader.SetGlobalFloat("_FyWxMode", streak ? 0 : w == "snow" ? 1 : 2);
                Shader.SetGlobalFloat("_FyWxFall", w == "rain" ? 16 : w == "drizzle" ? 9 : w == "snow" ? 1.6f : 0.4f);
                Shader.SetGlobalFloat("_FyWxBox", box); Shader.SetGlobalFloat("_FyWxAmt", 1);
                Shader.SetGlobalVector("_FyWxColor", (Vector4)(w == "snow" ? C("#eef2ff") : w == "dust" ? C(FrayArt.Dust) : C("#c8d0d8")).linear);
                var go = new GameObject("Weather"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (look.mist > 0)
            {
                var rr = FrayRng.Make(8);
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector4>(); var t = new List<int>();
                for (int i = 0; i < 40; i++)
                {
                    float x = (float)(rr() - 0.5) * f.size * 0.7f, z = (float)(rr() - 0.5) * f.size * 0.7f;
                    var p = new Vector3(x, GroundY(x, z) + 8 + (float)rr() * 10, z);
                    var size = new Vector4(140 + (float)rr() * 120, 30 + (float)rr() * 20, 0, 0);
                    int o = v.Count;
                    foreach (var c in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) }) { v.Add(p); uv.Add(c); uv2.Add(size); }
                    t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o); t.Add(o + 3); t.Add(o + 2);
                }
                var m = new Mesh { name = "Mist" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
                var fc = C(look.fog);
                var go = new GameObject("Mist"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = FrayFxKit.Mat(FrayFxKit.Mist, new Color(fc.r, fc.g, fc.b, 0.35f * look.mist)); mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void BuildSpecials()
        {
            if (f.wall != null)
            {
                var braziers = new List<Vector3>();
                FrayArt.BuildWall(transform, f.wall, braziers);
                foreach (var b in braziers)
                {
                    var l = new GameObject("Brazier light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = b;
                    l.type = LightType.Point; l.color = C("#ff8a3a"); l.range = 60; l.intensity = 2.5f; l.shadows = LightShadows.None;
                    flames.Add(l);
                }
            }
            if (f.hasStakes)
            {
                var list = new List<Matrix4x4>();
                for (float x = f.stakesX0; x <= f.stakesX1; x += 0.9f)
                {
                    float z = f.stakesZ + Mathf.Sin(x * 1.7f) * 0.4f;
                    list.Add(Matrix4x4.TRS(new Vector3(x, GroundY(x, z), z), Quaternion.Euler(0, (Random.value - 0.5f) * 0.3f * Mathf.Rad2Deg, 0), Vector3.one));
                }
                Instanced(FrayArt.Stake(), list);
            }
            if (f.hasWagons)
            {
                var list = new List<Matrix4x4>();
                for (int i = 0; i < f.wagonsN; i++)
                {
                    float a = i / (float)f.wagonsN * Mathf.PI * 2; if (i % 8 == 0) continue;
                    float x = Mathf.Sin(a) * f.wagonsR, z = Mathf.Cos(a) * f.wagonsR;
                    list.Add(Matrix4x4.TRS(new Vector3(x, GroundY(x, z), z), Quaternion.Euler(0, (a + Mathf.PI / 2) * Mathf.Rad2Deg, 0), Vector3.one));
                }
                Instanced(FrayArt.Wagon(), list);
            }
            if (f.hasYurts)
            {
                var list = new List<Matrix4x4>(); var r = FrayRng.Make(12);
                for (int i = 0; i < f.yurtsN; i++)
                {
                    float x = f.yurtsX + (float)(r() - 0.5) * 90, z = f.yurtsZ + (float)(r() - 0.5) * 90;
                    list.Add(Matrix4x4.TRS(new Vector3(x, GroundY(x, z), z), Quaternion.Euler(0, (float)r() * 6 * Mathf.Rad2Deg, 0), Vector3.one));
                }
                Instanced(FrayArt.Yurt(), list);
            }
        }

        public void Tick(float dt, Camera cam, float time, Vector3? player)
        {
            Shader.SetGlobalFloat("_FyTime", time);
            if (cam)
            {
                Shader.SetGlobalVector("_FyCam", cam.transform.position);
                if (sky) sky.position = cam.transform.position;
            }
            Shader.SetGlobalVector("_FyPlayer", player ?? new Vector3(0, -999, 0));
            flash = Mathf.Max(0, flash - dt * 3);
            skyMat.SetFloat("_Flash", flash);
            foreach (var l in flames) l.intensity = 2.5f + Mathf.Sin(time * 11 + l.transform.position.x) * 0.4f + Mathf.Sin(time * 23) * 0.25f;
        }

        void OnDestroy() { if (hTex) Destroy(hTex); }
    }
}
