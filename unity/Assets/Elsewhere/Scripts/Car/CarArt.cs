using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Elsewhere.Car.CarRng;

namespace Elsewhere.Car
{
    /// <summary>
    /// Everything you see on the Braes, built in code from CarWorld's mechanics and CarTheme's looks, as
    /// world.js does it: the height field in chunks, the roads with painted tarmac and gravel, marker posts
    /// and dry-stone dykes, sea and loch, trees, rocks, sheep and Highland cattle (GPU instanced), the castle
    /// on its island, cottages, the lighthouse, standing stones, the portal arch, speed-trap cameras and
    /// danger signs, the sky, clouds and weather. ApplySeason blends two seasons' looks and sets them all.
    /// </summary>
    public class CarArt : MonoBehaviour
    {
        CarWorld W;
        CarTheme T;
        public Light sun;
        public Transform sky, lighthouseLamp, portal;
        Material terrainMat, tarmacMat, gravelMat, seaMat, lochMat, skyMat, cloudMat, weatherMat, castleWinMat, portalMat;
        readonly Dictionary<string, Material> canopyMats = new Dictionary<string, Material>();
        Material pineSnowMat;
        Vector3 sunDir = Vector3.up;
        public bool Frozen { get; private set; }
        float waterTime;

        static Shader shLit, shTerrain, shWater, shSky, shFx;
        static Shader Find(string name, ref Shader cache)
        {
            if (cache) return cache;
            cache = Resources.Load<Shader>("Car/" + name);
            if (!cache) { Debug.LogWarning("Elsewhere: Car/" + name + " shader missing; using URP Lit."); cache = Shader.Find("Universal Render Pipeline/Lit"); }
            return cache;
        }

        public static Color Lin(string hex) => CarTheme.Hex(hex).linear;

        /// <summary>The Braes' everyday material. Colours in sRGB, as written in the theme.</summary>
        /// <summary>
        /// On Haven Isle (the garage door, the Hoofstone) nothing runs the Braes' seasons, so the lit shaders'
        /// globals would sit at zero and draw black. Give them the island's own ambient light, once per load.
        /// </summary>
        public static void HubGlobals()
        {
            float k = 0.9f;
            Color sky = RenderSettings.ambientSkyColor, ground = RenderSettings.ambientGroundColor;
            if (sky.maxColorComponent < 0.05f) sky = CarTheme.Hex("#9fb4cc");
            if (ground.maxColorComponent < 0.02f) ground = CarTheme.Hex("#3a342a");
            Shader.SetGlobalVector("_CwHemiSky", (Vector4)(sky.linear * k));
            Shader.SetGlobalVector("_CwHemiGround", (Vector4)(ground.linear * k));
            Shader.SetGlobalVector("_CwSkyTop", (Vector4)sky.linear); Shader.SetGlobalVector("_CwSkyHor", (Vector4)RenderSettings.fogColor.linear);
            Shader.SetGlobalFloat("_CwSnowCover", 0);
            Shader.SetGlobalFloat("_CwExposure", 1);
        }

        public static Material Lit(Color baseColor, float smooth = 0.15f, float metal = 0, float snowTake = 0, Color? glow = null, bool twoSided = false)
        {
            var m = new Material(Find("CarLit", ref shLit)) { name = "Braes lit", enableInstancing = true };
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Smooth", smooth); m.SetFloat("_Metal", metal); m.SetFloat("_SnowTake", snowTake);
            if (glow.HasValue) m.SetColor("_EmissionColor", glow.Value);
            m.SetFloat("_Cull", twoSided ? 0 : 2);
            return m;
        }

        public static Material Fx(int kind, Color colour, float intensity = 1, bool additive = false)
        {
            var m = new Material(Find("CarFx", ref shFx)) { name = "Braes fx " + kind };
            m.SetFloat("_Kind", kind); m.SetColor("_Color", colour); m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Src", additive ? 1 : 5); m.SetFloat("_Dst", additive ? 1 : 10);
            m.renderQueue = 3000;
            return m;
        }

        public static GameObject Put(Transform parent, string name, Mesh mesh, Material mat, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static CarArt Build(Transform parent, CarWorld world)
        {
            var go = new GameObject("The Braes");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<CarArt>();
            a.W = world; a.T = CarTheme.Current;
            a.BuildAll();
            return a;
        }

        void BuildAll()
        {
            var R = CarRng.Make(4049);
            BuildTerrain();
            BuildRoads();
            BuildRoadside();
            BuildWater();
            BuildCastle();
            foreach (var b in CarWorld.Buildings)
            {
                if (b.kind == "cottage") BuildCottage(b);
                else if (b.kind == "lighthouse") BuildLighthouse(b);
                else if (b.kind == "stones") BuildStones(R);
            }
            BuildPortal();
            BuildActivityProps();
            BuildScenery(R);
            BuildSky(R);

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.6f;
            RenderSettings.sun = sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = null;
        }

        // ---- Terrain -----------------------------------------------------------------------------------
        void BuildTerrain()
        {
            terrainMat = new Material(Find("CarTerrain", ref shTerrain)) { name = "Braes ground" };
            const int N = CarWorld.N, CH = 8, per = N / CH, Wd = N + 1;
            float step = (float)CarWorld.STEP, half = (float)CarWorld.HALF;
            var H = W.H; var B = W.BIOME;
            var root = new GameObject("Ground").transform; root.SetParent(transform, false);
            for (int cj = 0; cj < CH; cj++)
                for (int ci = 0; ci < CH; ci++)
                {
                    int cnt = (per + 1) * (per + 1);
                    var pos = new Vector3[cnt]; var nor = new Vector3[cnt]; var col = new Color[cnt];
                    int v = 0;
                    for (int j = 0; j <= per; j++)
                        for (int i = 0; i <= per; i++)
                        {
                            int gi = ci * per + i, gj = cj * per + j, k = gj * Wd + gi;
                            pos[v] = new Vector3(-half + gi * step, H[k], -half + gj * step);
                            float l = H[gj * Wd + Math.Max(0, gi - 1)], r = H[gj * Wd + Math.Min(N, gi + 1)];
                            float d = H[Math.Max(0, gj - 1) * Wd + gi], u = H[Math.Min(N, gj + 1) * Wd + gi];
                            nor[v] = new Vector3(l - r, 2 * step, d - u).normalized;
                            col[v] = new Color(B[k * 4], B[k * 4 + 1], B[k * 4 + 2], B[k * 4 + 3]);
                            v++;
                        }
                    var idx = new int[per * per * 6]; int t = 0;
                    for (int j = 0; j < per; j++)
                        for (int i = 0; i < per; i++)
                        {
                            int a = j * (per + 1) + i, b = a + 1, c = a + per + 1, d = c + 1;
                            idx[t++] = a; idx[t++] = c; idx[t++] = b;
                            idx[t++] = b; idx[t++] = c; idx[t++] = d;
                        }
                    var m = new Mesh { name = "Braes ground " + ci + "," + cj };
                    m.vertices = pos; m.normals = nor; m.colors = col; m.triangles = idx;
                    m.RecalculateBounds();
                    Put(root, m.name, m, terrainMat, false);
                }
        }

        // ---- Roads -------------------------------------------------------------------------------------
        Texture2D RoadTexture(bool tarmac)
        {
            const int w = 256, h = 512;
            var R = CarRng.Make(tarmac ? 3u : 5u);
            var px = new Color32[w * h];
            Color baseC = CarTheme.Hex(tarmac ? T.TarmacBase : T.GravelBase);
            for (int i = 0; i < px.Length; i++) px[i] = baseC;
            void Rect(float x, float y, float rw, float rh, Color c, float alpha)
            {
                for (int yy = Mathf.Max(0, (int)y); yy < Mathf.Min(h, (int)(y + rh)); yy++)
                    for (int xx = Mathf.Max(0, (int)x); xx < Mathf.Min(w, (int)(x + rw)); xx++)
                    {
                        int k = yy * w + xx; Color o = px[k];
                        px[k] = Color.Lerp(o, c, alpha);
                    }
            }
            if (tarmac)
            {
                for (int i = 0; i < 9000; i++) { bool white = R() < 0.5; float al = (float)(0.05 + R() * 0.06); Rect((float)(R() * w), (float)(R() * h), (float)(1 + R() * 2), (float)(1 + R() * 2), white ? Color.white : Color.black, al); }
                Rect(52, 0, 40, h, Color.black, 0.06f); Rect(164, 0, 40, h, Color.black, 0.06f);
                Rect(10, 0, 7, h, CarTheme.Hex(T.TarmacEdge), 1); Rect(239, 0, 7, h, CarTheme.Hex(T.TarmacEdge), 1);
                Rect(125, 0, 6, 150, CarTheme.Hex(T.TarmacCentre), 1);
            }
            else
            {
                Color stones = CarTheme.Hex(T.GravelStones), ruts = CarTheme.Hex(T.GravelRuts);
                for (int i = 0; i < 14000; i++) { Color c = R() < 0.5 ? stones : ruts; Rect((float)(R() * w), (float)(R() * h), (float)(1 + R() * 3), (float)(1 + R() * 3), c, (float)(0.25 + R() * 0.4)); }
                Rect(55, 0, 34, h, ruts, 0.5f); Rect(167, 0, 34, h, ruts, 0.5f);
                Rect(0, 0, 14, h, CarTheme.Hex("#5d6b3a"), 0.35f); Rect(242, 0, 14, h, CarTheme.Hex("#5d6b3a"), 0.35f);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = tarmac ? "Tarmac" : "Gravel", wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat, anisoLevel = 8 };
            tex.SetPixels32(px); tex.Apply(true);
            return tex;
        }

        void BuildRoads()
        {
            tarmacMat = Lit(Color.white, 0.12f); tarmacMat.SetTexture("_MainTex", RoadTexture(true)); tarmacMat.name = "Tarmac";
            gravelMat = Lit(Color.white, 0.02f); gravelMat.SetTexture("_MainTex", RoadTexture(false)); gravelMat.name = "Gravel";
            var root = new GameObject("Roads").transform; root.SetParent(transform, false);
            foreach (var r in W.roads)
            {
                int n = r.n, segs = r.closed ? n : n - 1;
                const int cols = 4;
                var pos = new Vector3[(segs + 1) * cols]; var uv = new Vector2[(segs + 1) * cols]; var col = new Color[pos.Length];
                double s = 0;
                for (int k = 0; k <= segs; k++)
                {
                    int i = k % n, ip = r.closed ? (i + 1) % n : Math.Min(i + 1, n - 1), im = r.closed ? (i - 1 + n) % n : Math.Max(i - 1, 0);
                    double tx = r.xs[ip] - r.xs[im], tz = r.zs[ip] - r.zs[im]; double L = Math.Sqrt(tx * tx + tz * tz); if (L == 0) L = 1; tx /= L; tz /= L;
                    double nx = -tz, nz = tx;
                    double y = r.ys[i] + r.extra[i] + CarWorld.ROAD_LIFT;
                    double[] offs = { -(r.half + 1.0), -r.half, r.half, r.half + 1.0 };
                    for (int c = 0; c < cols; c++)
                    {
                        double x = r.xs[i] + nx * offs[c], z = r.zs[i] + nz * offs[c];
                        double yy = (c == 0 || c == 3) ? Math.Min(y - 0.3, W.GroundRaw(x, z) - 0.25) : y;
                        int o = k * cols + c;
                        pos[o] = new Vector3((float)x, (float)yy, (float)z);
                        uv[o] = new Vector2(c == 0 ? -0.04f : c == 3 ? 1.04f : (c == 1 ? 0 : 1), (float)(s / 12));
                        col[o] = Color.white;
                    }
                    if (k < segs) { double dx = r.xs[ip] - r.xs[i], dz = r.zs[ip] - r.zs[i]; s += Math.Sqrt(dx * dx + dz * dz); }
                }
                var idx = new List<int>();
                for (int k = 0; k < segs; k++)
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int a = k * cols + c, b = a + 1, d = a + cols, e = d + 1;
                        idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(b); idx.Add(e); idx.Add(d);
                    }
                var m = new Mesh { name = "Road " + r.id };
                if (pos.Length > 65000) m.indexFormat = IndexFormat.UInt32;
                m.vertices = pos; m.uv = uv; m.colors = col; m.SetTriangles(idx, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                Put(root, m.name, m, r.surface == Surface.Tarmac ? tarmacMat : gravelMat, false);
            }
        }

        void BuildRoadside()
        {
            var post = new CarMesh().Paint(Color.white).At(new Vector3(0, 0.55f, 0)).Cylinder(0.07f, 0.09f, 1.1f, 6);
            var postMat = Lit(CarTheme.Hex(T.Posts), 0.3f, 0, 0.6f);
            var mats = new List<Matrix4x4>();
            foreach (var p in W.Posts) mats.Add(Matrix4x4.Translate(p));
            Instances.Add(gameObject, "Marker posts", post.ToMesh("Marker post"), postMat, mats, true);

            var wallMat = Lit(CarTheme.Hex(T.WallStone), 0.05f, 0, 0.8f, null, true);
            var root = new GameObject("Dykes").transform; root.SetParent(transform, false);
            foreach (var list in W.Dykes)
            {
                var m = new CarMesh();
                for (int k = 1; k < list.Count; k++)
                {
                    var p = list[k - 1]; var q = list[k];
                    for (int c = 0; c < 3; c++) { m.Tri(p[c], q[c], p[c + 1]); m.Tri(p[c + 1], q[c], q[c + 1]); }
                }
                m.Make(root, "Dry-stone dyke", wallMat);
            }
        }

        // ---- Water -------------------------------------------------------------------------------------
        void BuildWater()
        {
            var sh = Find("CarWater", ref shWater);
            seaMat = new Material(sh) { name = "Sea" }; seaMat.SetFloat("_Loch", 0);
            lochMat = new Material(sh) { name = "Loch" }; lochMat.SetFloat("_Loch", 1);
            var sea = new CarMesh().At(Vector3.zero, Quaternion.AngleAxis(-90, Vector3.right)).Plane(9000, 9000);
            var sg = Put(transform, "Sea", sea.ToMesh("Sea"), seaMat, false);
            sg.transform.position = new Vector3(0, (float)CarWorld.SEA, 2600);
            var loch = new CarMesh().At(Vector3.zero, Quaternion.AngleAxis(-90, Vector3.right)).Disc(1, 96);
            var lg = Put(transform, "Loch Ruadh", loch.ToMesh("Loch"), lochMat, false);
            lg.transform.localScale = new Vector3((float)(CarWorld.LochRx * 1.12), 1, (float)(CarWorld.LochRz * 1.25));
            lg.transform.rotation = Quaternion.AngleAxis((float)(-CarWorld.LochRot * Mathf.Rad2Deg), Vector3.up);
            lg.transform.position = new Vector3((float)CarWorld.LochX, (float)CarWorld.LochLevel, (float)CarWorld.LochZ);
            // surf at the cliff foot
            var foam = new CarMesh();
            float prevX = 0, prevZ = 0; bool first = true;
            for (double x = -CarWorld.HALF; x <= CarWorld.HALF; x += 6)
            {
                float z = (float)(W.CoastZ(x) + 4), fx = (float)x;
                if (!first)
                {
                    var a = new Vector3(prevX, 0.15f, prevZ - 2); var b = new Vector3(prevX, 0.15f, prevZ + 7);
                    var c = new Vector3(fx, 0.15f, z - 2); var d = new Vector3(fx, 0.15f, z + 7);
                    foam.Tri(a, b, c); foam.Tri(c, b, d);
                }
                prevX = fx; prevZ = z; first = false;
            }
            var fm = Fx(3, new Color(0.957f, 0.965f, 0.957f, 0.55f));
            Put(transform, "Surf", foam.ToMesh("Surf"), fm, false);
        }

        // ---- Landmarks ---------------------------------------------------------------------------------
        void BuildCastle()
        {
            var g = new GameObject("Caisteal Dubh").transform; g.SetParent(transform, false);
            var stone = new CarMesh(); var roof = new CarMesh(); var win = new CarMesh();
            Color cs = Color.white;
            float b0 = (float)CarWorld.LochLevel + 6;
            void Tower(float x, float z, float r, float h, bool cone = true)
            {
                stone.At(new Vector3(x, b0 + h / 2, z)).Cylinder(r, r * 1.08f, h, 14, true);
                if (cone) roof.At(new Vector3(x, b0 + h + r * 1.2f, z)).Cone(r * 1.25f, r * 2.4f, 14, true);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f;
                    var p = new Vector3(x + Mathf.Cos(a) * (r + 0.02f), b0 + h * 0.7f, z + Mathf.Sin(a) * (r + 0.02f));
                    var look = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    win.At(p, Quaternion.LookRotation(look, Vector3.up)).Plane(0.6f, 1.4f);
                }
            }
            stone.At(new Vector3(0, b0 + 8, 0)).Box(18, 16, 11);
            roof.At(new Vector3(0, b0 + 19.5f, 0), Quaternion.identity, new Vector3(1.55f, 1, 1));
            roof.M = roof.M * Matrix4x4.Rotate(Quaternion.AngleAxis(45, Vector3.up));
            roof.Cylinder(0.01f, 8.2f, 7, 4, true);
            Tower(-10, -6, 3.4f, 22); Tower(10, -6, 3.0f, 19); Tower(10, 6, 3.2f, 20); Tower(-10, 6, 2.6f, 17); Tower(0, 12, 2.2f, 26);
            stone.At(new Vector3(0, b0 + 2.5f, 0), Quaternion.AngleAxis(90, Vector3.right), new Vector3(1, 1, 4.5f));
            // torus rotated about X then scaled along y in three; here scale the tube's local z (which becomes world y)
            stone.Torus(26, 1.2f, 6, 40, Mathf.PI * 2, true);
            var stoneMat = Lit(CarTheme.Hex(T.CastleStone), 0.05f, 0, 0.7f);
            var roofMat = Lit(CarTheme.Hex(T.CastleRoof), 0.2f, 0, 0.9f);
            castleWinMat = Lit(CarTheme.Hex(T.CastleWindow), 0.3f);
            stone.Make(g, "Castle stone", stoneMat); roof.Make(g, "Castle roofs", roofMat); win.Make(g, "Castle windows", castleWinMat, false);
            g.position = new Vector3((float)CarWorld.IslandX, 0, (float)CarWorld.IslandZ);
            g.rotation = Quaternion.AngleAxis(0.4f * Mathf.Rad2Deg, Vector3.up);
        }

        void BuildCottage(Building b)
        {
            var g = new GameObject("Cottage").transform; g.SetParent(transform, false);
            var wall = new CarMesh(); var roof = new CarMesh(); var door = new CarMesh(); var win = new CarMesh();
            wall.At(new Vector3(0, 1.7f, 0)).Box(9, 3.4f, 5.5f);
            // the pitched roof: a triangular prism along x, eaves at 3.4 m, ridge 2.6 m higher
            {
                Vector3 l0 = new Vector3(-4.8f, 3.4f, -3.1f), l1 = new Vector3(-4.8f, 6.0f, 0), l2 = new Vector3(-4.8f, 3.4f, 3.1f);
                Vector3 r0 = new Vector3(4.8f, 3.4f, -3.1f), r1 = new Vector3(4.8f, 6.0f, 0), r2 = new Vector3(4.8f, 3.4f, 3.1f);
                roof.Quad(l0, l1, r1, r0); roof.Quad(l1, l2, r2, r1);
                roof.Tri(l0, l2, l1); roof.Tri(r0, r1, r2);
                roof.Quad(l0, r0, r2, l2);
            }
            foreach (var sx in new[] { -4.2f, 4.2f }) wall.At(new Vector3(sx, 5.2f, 0)).Box(0.9f, 2.2f, 1.2f);
            door.At(new Vector3(0, 1, 2.76f)).Plane(1, 2);
            foreach (var wx in new[] { -2.6f, 2.6f }) win.At(new Vector3(wx, 1.8f, 2.76f)).Plane(1, 1);
            wall.Make(g, "Cottage walls", Lit(CarTheme.Hex(T.CottageWall), 0.1f, 0, 0.4f));
            roof.Make(g, "Cottage roof", Lit(CarTheme.Hex(T.CottageRoof), 0.25f, 0, 1f));
            door.Make(g, "Cottage door", Lit(CarTheme.Hex(T.CottageDoor), 0.2f), false);
            win.Make(g, "Cottage windows", Lit(CarTheme.Hex("#2b3440"), 0.6f, 0, 0, CarTheme.Hex("#ffcf80") * 0.15f), false);
            g.position = new Vector3(b.x, (float)W.GroundRaw(b.x, b.z) - 0.1f, b.z);
            g.rotation = CarMesh.Ry(b.rot);
        }

        void BuildLighthouse(Building b)
        {
            var g = new GameObject("Gull Head light").transform; g.SetParent(transform, false);
            var white = new CarMesh(); var red = new CarMesh(); var dark = new CarMesh();
            for (int k = 0; k < 6; k++)
                (k % 2 == 1 ? red : white).At(new Vector3(0, 1.8f + k * 3.6f, 0)).Cylinder(2.6f - k * 0.22f - 0.22f, 2.6f - k * 0.22f, 3.6f, 18);
            dark.At(new Vector3(0, 21.8f, 0)).Cylinder(2.3f, 2.3f, 0.3f, 18);
            red.At(new Vector3(0, 25.1f, 0)).Cone(1.6f, 1.8f, 12);
            white.Make(g, "Lighthouse white", Lit(CarTheme.Hex(T.LighthouseWhite), 0.2f, 0, 0.3f));
            red.Make(g, "Lighthouse red", Lit(CarTheme.Hex(T.LighthouseRed), 0.25f, 0, 0.5f));
            dark.Make(g, "Lighthouse gallery", Lit(CarTheme.Hex("#2b2b2b"), 0.3f));
            var lamp = new CarMesh().Cylinder(1.2f, 1.2f, 2.2f, 12);
            var lg = lamp.Make(g, "Lamp", Lit(CarTheme.Hex(T.Lamp), 0.4f, 0, 0, CarTheme.Hex(T.Lamp) * 1.5f), false);
            lg.transform.localPosition = new Vector3(0, 23.1f, 0);
            lighthouseLamp = lg.transform;
            // a sweeping beam, brighter when the light is low
            var beam = new CarMesh();
            beam.At(new Vector3(0, 0, 30), Quaternion.AngleAxis(90, Vector3.right)).Cylinder(3.5f, 0.4f, 60, 10, false, 1, false);
            var bm = Fx(3, new Color(1f, 0.95f, 0.75f, 0.0f));
            bm.name = "Lighthouse beam";
            Put(lg.transform, "Beam", beam.ToMesh("Beam"), bm, false);
            beamMat = bm;
            g.position = new Vector3(b.x, (float)W.GroundRaw(b.x, b.z) - 0.2f, b.z);
        }
        Material beamMat;

        void BuildStones(Func<double> R)
        {
            var m = new CarMesh();
            foreach (var s in W.Stones)
            {
                var piece = new CarMesh();
                piece.Cylinder(0.45f, 0.7f, s.s, 6, false, 2);
                // lumpy: shared corners move together
                var moved = new Dictionary<Vector3Int, Vector3>();
                for (int i = 0; i < piece.v.Count; i++)
                {
                    var p = piece.v[i];
                    var key = new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
                    if (!moved.TryGetValue(key, out var d)) moved[key] = d = new Vector3((float)(R() - 0.5) * 0.25f, (float)(R() - 0.5) * 0.25f, (float)(R() - 0.5) * 0.25f);
                    piece.v[i] = p + d;
                }
                var flat = new CarMesh();
                flat.At(new Vector3(s.x, s.y + s.s / 2 - 0.3f, s.z), CarMesh.Rxyz((s.extra - 0.5f) * 0.12f, s.yaw, (float)(R() - 0.5) * 0.12f));
                flat.Add(piece.v, piece.n, piece.t, null, true);
                m.Append(flat);
            }
            m.Make(transform, "Standing stones", Lit(CarTheme.Hex(T.StandingStone), 0.05f, 0, 0.6f));
        }

        void BuildPortal()
        {
            var g = new GameObject("Portal arch").transform; g.SetParent(transform, false);
            var stone = new CarMesh();
            stone.At(new Vector3(0, 1.2f, 0)).Torus(5.6f, 0.9f, 8, 28, Mathf.PI, true);
            foreach (var sx in new[] { -5.6f, 5.6f }) stone.At(new Vector3(sx, 0.6f, 0)).Cylinder(0.95f, 1.1f, 2.4f, 8, true);
            stone.Make(g, "Arch", Lit(CarTheme.Hex(T.PortalStone), 0.1f, 0, 0.7f));
            portalMat = Fx(0, Color.white);
            portalMat.SetColor("_ColorA", CarTheme.Hex(T.PortalA)); portalMat.SetColor("_ColorB", CarTheme.Hex(T.PortalB)); portalMat.SetColor("_ColorC", CarTheme.Hex(T.PortalCore));
            var disc = new CarMesh().At(new Vector3(0, 1.2f, 0)).Disc(5.0f, 48, true);
            Put(g, "Swirl", disc.ToMesh("Swirl"), portalMat, false);
            var pad = new CarMesh().At(new Vector3(0, 0.05f, 0), Quaternion.AngleAxis(-90, Vector3.right)).Disc(14, 40);
            for (int i = 0; i < pad.uv.Count; i++) pad.uv[i] = new Vector2(pad.uv[i].x * 2.3f, pad.uv[i].y * 4.6f);
            Put(g, "Lay-by", pad.ToMesh("Lay-by"), gravelMat, false);
            g.position = new Vector3((float)W.PortalX, (float)W.GroundRaw(W.PortalX, W.PortalZ), (float)W.PortalZ);
            g.rotation = CarMesh.Ry((float)W.PortalHeading);
            var lt = new GameObject("Portal glow").AddComponent<Light>();
            lt.transform.SetParent(g, false); lt.transform.localPosition = new Vector3(0, 3, 1.5f);
            lt.type = LightType.Point; lt.color = CarTheme.Hex(T.PortalA); lt.range = 18; lt.intensity = 2.5f; lt.shadows = LightShadows.None;
            portal = g;
        }

        void BuildActivityProps()
        {
            var postMat = Lit(CarTheme.Hex(T.SignPost), 0.4f, 0.6f);
            foreach (var a in W.Activities)
            {
                W.SignSpot(a, out double sx, out double sz, out double heading);
                float y = (float)W.GroundRaw(sx, sz);
                var g = new GameObject(a.name).transform; g.SetParent(transform, false);
                if (a.kind == ActKind.Trap)
                {
                    new CarMesh().At(new Vector3(0, 2.5f, 0)).Cylinder(0.12f, 0.14f, 5, 8).Make(g, "Pole", Lit(CarTheme.Hex(T.TrapPole), 0.5f, 0.5f));
                    new CarMesh().At(new Vector3(0, 5, 0)).CapsuleX(0.35f, 0.8f).Make(g, "Camera", Lit(CarTheme.Hex(T.TrapHead), 0.4f));
                    new CarMesh().At(new Vector3(0.7f, 5, 0)).Sphere(0.16f, 8, 6, Vector3.one).Make(g, "Lamp", Lit(CarTheme.Hex(T.TrapLamp), 0.5f, 0, 0, CarTheme.Hex(T.TrapLamp) * 2), false);
                    g.rotation = CarMesh.Ry((float)heading);
                }
                else
                {
                    new CarMesh().At(new Vector3(0, 1.2f, 0)).Cylinder(0.07f, 0.07f, 2.4f, 6).Make(g, "Post", postMat);
                    Sign(g, a.kind == ActKind.Danger ? "DANGER" : "DRIFT", a.kind == ActKind.Danger ? "jump ahead" : "zone");
                    g.rotation = CarMesh.Ry((float)heading + Mathf.PI);
                }
                g.position = new Vector3((float)sx, y, (float)sz);
            }
        }

        void Sign(Transform g, string word, string sub)
        {
            var board = new CarMesh();
            board.Paint(Lin(T.SignInk)).At(new Vector3(0, 2.6f, 0), Quaternion.AngleAxis(45, Vector3.forward)).Box(1.27f, 1.27f, 0.04f);
            board.Paint(Lin(T.SignBoard)).At(new Vector3(0, 2.6f, 0), Quaternion.AngleAxis(45, Vector3.forward)).Box(1.12f, 1.12f, 0.06f);
            board.Make(g, "Sign board", Lit(Color.white, 0.3f));
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var face in new[] { 1f, -1f })
            {
                foreach (var (text, yy, size) in new[] { (word, 2.68f, 0.16f), (sub, 2.47f, 0.1f) })
                {
                    var tgo = new GameObject("Sign words");
                    tgo.transform.SetParent(g, false);
                    tgo.transform.localPosition = new Vector3(0, yy, 0.045f * face);
                    tgo.transform.localRotation = face > 0 ? Quaternion.AngleAxis(180, Vector3.up) : Quaternion.identity;
                    var tm = tgo.AddComponent<TextMesh>();
                    tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = size * 0.16f;
                    tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontStyle = yy > 2.6f ? FontStyle.Bold : FontStyle.Normal;
                    tm.color = CarTheme.Hex(T.SignInk);
                    var mr = tgo.GetComponent<MeshRenderer>(); if (font) mr.sharedMaterial = font.material;
                }
            }
        }

        // ---- Trees, rocks, beasts (instanced) -------------------------------------------------------------
        void BuildScenery(Func<double> R)
        {
            // tree kinds, as treeKinds() in world.js
            var pineC = new CarMesh(); for (int k = 0; k < 4; k++) pineC.At(new Vector3(0, 3.2f + k * 2.1f, 0)).Cone(2.4f - k * 0.5f, 3.6f, 8, true);
            var pineT = new CarMesh().At(new Vector3(0, 1.7f, 0)).Cylinder(0.18f, 0.3f, 3.4f, 6);
            var birchC = new CarMesh(); birchC.At(new Vector3(0, 6.5f, 0)).Ico(1.7f, 1, new Vector3(1, 1.6f, 1), 0.5f, R); birchC.At(new Vector3(0.8f, 5.2f, 0.3f)).Ico(1.2f, 1, Vector3.one, 0.5f, R);
            var birchT = new CarMesh().At(new Vector3(0, 3.1f, 0)).Cylinder(0.12f, 0.2f, 6.2f, 6);
            var oakC = new CarMesh();
            oakC.At(new Vector3(0, 6.4f, 0)).Ico(2.8f, 1, Vector3.one, 0.6f, R); oakC.At(new Vector3(1.9f, 5.6f, 0.6f)).Ico(2.1f, 1, Vector3.one, 0.6f, R);
            oakC.At(new Vector3(-1.7f, 5.9f, -0.8f)).Ico(2.0f, 1, Vector3.one, 0.6f, R); oakC.At(new Vector3(0.2f, 8.1f, 0.4f)).Ico(1.8f, 1, Vector3.one, 0.6f, R);
            var oakT = new CarMesh(); oakT.At(new Vector3(0, 2.5f, 0)).Cylinder(0.35f, 0.55f, 5, 7);
            oakT.At(new Vector3(1.1f, 5.2f, 0), Quaternion.AngleAxis(0.8f * Mathf.Rad2Deg, Vector3.forward)).Cylinder(0.12f, 0.2f, 3, 5);
            oakT.At(new Vector3(-1.1f, 5.2f, 0), Quaternion.AngleAxis(-0.9f * Mathf.Rad2Deg, Vector3.forward)).Cylinder(0.12f, 0.2f, 3, 5);
            var rowanC = new CarMesh(); rowanC.At(new Vector3(0, 4.6f, 0)).Ico(1.7f, 1, Vector3.one, 0.45f, R); rowanC.At(new Vector3(1, 3.9f, 0.4f)).Ico(1.3f, 1, Vector3.one, 0.45f, R);
            var rowanT = new CarMesh().At(new Vector3(0, 2, 0)).Cylinder(0.12f, 0.22f, 4, 6);
            var kinds = new Dictionary<string, (CarMesh canopy, CarMesh trunk, float cy, bool deciduous, string trunkCol)>
            {
                { "pine", (pineC, pineT, 5, false, T.Trunk) }, { "birch", (birchC, birchT, 6, true, T.BirchTrunk) },
                { "oak", (oakC, oakT, 6.5f, true, T.Trunk) }, { "rowan", (rowanC, rowanT, 4.4f, true, T.Trunk) },
            };
            foreach (var kv in kinds)
            {
                var list = W.Trees[kv.Key];
                var mats = new List<Matrix4x4>();
                foreach (var t in list) mats.Add(Matrix4x4.TRS(new Vector3(t.x, t.y, t.z), Quaternion.AngleAxis(t.yaw * Mathf.Rad2Deg, Vector3.up), Vector3.one * t.s));
                var cm = Lit(Color.white, 0.05f, 0, kv.Key == "pine" ? 0.5f : 0.25f);
                cm.name = kv.Key + " canopy";
                cm.SetFloat("_TintVar", 1); cm.SetFloat("_LeafCY", kv.Value.cy);
                canopyMats[kv.Key] = cm;
                var tm = Lit(CarTheme.Hex(kv.Value.trunkCol), 0.05f);
                Instances.Add(gameObject, kv.Key + " canopies", kv.Value.canopy.ToMesh(kv.Key + " canopy"), cm, mats, true);
                Instances.Add(gameObject, kv.Key + " trunks", kv.Value.trunk.ToMesh(kv.Key + " trunk"), tm, mats, true);
            }
            // rocks and boulders
            var rock = new CarMesh().Ico(1, 1, Vector3.one, 0.5f, R);
            var rmats = new List<Matrix4x4>();
            foreach (var r in W.Rocks)
            {
                var q = Quaternion.Euler((float)R() * 172, (float)R() * 172, (float)R() * 172);
                var sc = new Vector3(r.s * (0.8f + (float)R() * 0.5f), r.s * (0.6f + (float)R() * 0.4f), r.s * (0.8f + (float)R() * 0.5f));
                rmats.Add(Matrix4x4.TRS(new Vector3(r.x, r.y, r.z), q, sc));
            }
            Instances.Add(gameObject, "Rocks", rock.ToMesh("Rock"), Lit(CarTheme.Hex(T.Rock), 0.05f, 0, 0.6f), rmats, true);

            // sheep on the downs and glen, Highland cattle on the moor: simple shapes, no blocks
            var sheep = new CarMesh();
            sheep.Paint(Lin(T.SheepWool)).At(new Vector3(0, 0.75f, 0)).Ico(0.55f, 1, new Vector3(1.35f, 0.95f, 0.9f));
            sheep.Paint(Lin(T.SheepFace)).At(new Vector3(0.78f, 0.9f, 0)).Ico(0.2f, 1, new Vector3(1.3f, 1, 0.9f));
            foreach (var (a, b) in new[] { (-0.4f, -0.25f), (-0.4f, 0.25f), (0.4f, -0.25f), (0.4f, 0.25f) }) sheep.At(new Vector3(a, 0.25f, b)).Cylinder(0.06f, 0.06f, 0.5f, 5);
            var coo = new CarMesh();
            coo.Paint(Lin(T.CooCoat)).At(new Vector3(0, 1.05f, 0)).Ico(0.8f, 1, new Vector3(1.5f, 0.95f, 0.85f));
            coo.Paint(Lin(T.CooFringe)).At(new Vector3(1.25f, 1.2f, 0)).Ico(0.36f, 1, new Vector3(1.2f, 1, 1));
            coo.Paint(Lin(T.CooHorns)).At(new Vector3(1.3f, 1.42f, 0), Quaternion.AngleAxis(90, Vector3.up)).Torus(0.42f, 0.05f, 5, 10, Mathf.PI, true);
            coo.Paint(Lin(T.CooFringe));
            foreach (var (a, b) in new[] { (-0.7f, -0.35f), (-0.7f, 0.35f), (0.7f, -0.35f), (0.7f, 0.35f) }) coo.At(new Vector3(a, 0.35f, b)).Cylinder(0.1f, 0.09f, 0.7f, 5);
            List<Matrix4x4> Herd(List<Placed> l) { var o = new List<Matrix4x4>(); foreach (var a in l) o.Add(Matrix4x4.TRS(new Vector3(a.x, a.y, a.z), Quaternion.AngleAxis(a.yaw * Mathf.Rad2Deg, Vector3.up), Vector3.one * a.s)); return o; }
            Instances.Add(gameObject, "Sheep", sheep.ToMesh("Sheep"), Lit(Color.white, 0.02f), Herd(W.Sheep), true);
            Instances.Add(gameObject, "Highland cattle", coo.ToMesh("Highland coo"), Lit(Color.white, 0.02f), Herd(W.Coos), true);
        }

        // ---- Sky, clouds, weather ----------------------------------------------------------------------
        void BuildSky(Func<double> R)
        {
            skyMat = new Material(Find("CarSky", ref shSky)) { name = "Braes sky" };
            var s = new CarMesh().Sphere(5200, 32, 16, Vector3.one);
            var sg = Put(transform, "Sky", s.ToMesh("Sky"), skyMat, false);
            sg.GetComponent<MeshRenderer>().receiveShadows = false;
            sky = sg.transform;

            var cl = new CarMesh();
            for (int k = 0; k < 46; k++)
            {
                double a = R() * Math.PI * 2, d = 900 + R() * 2600;
                var centre = new Vector3((float)(Math.Cos(a) * d), (float)(520 + R() * 380), (float)(Math.Sin(a) * d));
                float sc = (float)(500 + R() * 700);
                cl.extra = new Vector4((float)R(), sc, sc * 0.45f, 0);
                int o = cl.v.Count;
                foreach (var c in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) })
                { cl.v.Add(centre); cl.n.Add(Vector3.up); cl.c.Add(Color.white); cl.uv.Add(c); cl.uv2.Add(cl.extra); }
                cl.t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            cloudMat = Fx(1, Color.white);
            var cm = cl.ToMesh("Clouds", true); cm.bounds = new Bounds(Vector3.zero, Vector3.one * 12000);
            Put(transform, "Clouds", cm, cloudMat, false);

            var wx = new CarMesh();
            for (int i = 0; i < 2200; i++)
            {
                var p = new Vector3((float)((R() - 0.5) * 90), (float)(R() * 40), (float)((R() - 0.5) * 90));
                float seed = (float)R();
                int o = wx.v.Count;
                foreach (var c in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) })
                { wx.v.Add(p); wx.n.Add(Vector3.up); wx.c.Add(Color.white); wx.uv.Add(c); wx.uv2.Add(new Vector4(seed, 0, 0, 0)); }
                wx.t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            weatherMat = Fx(2, Color.white);
            var wm = wx.ToMesh("Weather", true); wm.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            Put(transform, "Weather", wm, weatherMat, false);
        }

        // ---- Seasons ---------------------------------------------------------------------------------
        static Color Mix(string a, string b, float f) => Color.Lerp(CarTheme.Hex(a), CarTheme.Hex(b), f);
        static void G(string name, Color srgb) { var l = srgb.linear; Shader.SetGlobalVector(name, new Vector4(l.r, l.g, l.b, 1)); }

        /// <summary>Blend the season pair at T (see CarWorld.SeasonBlend) into every material and the light.</summary>
        public void ApplySeason(double Tt)
        {
            var (ai, bi, f, _) = CarWorld.SeasonBlend(Tt);
            var A = T.Seasons[ai]; var B = T.Seasons[bi];
            float L(float a, float b) => Mathf.Lerp(a, b, f);
            G("_TGrass", Mix(A.grass, B.grass, f)); G("_TGrass2", Mix(A.grass2, B.grass2, f));
            G("_TMoor", Mix(A.moor, B.moor, f)); G("_THeather", Mix(A.heather, B.heather, f));
            G("_TForest", Mix(A.forest, B.forest, f)); G("_TRock", Mix(A.rock, B.rock, f));
            G("_TChalk", Mix(A.chalk, B.chalk, f)); G("_TSand", Mix(A.sand, B.sand, f));
            G("_TVerge", Mix(A.verge, B.verge, f)); G("_TFlowers", Mix(A.flowers, B.flowers, f));
            Shader.SetGlobalFloat("_TFlowerAmt", L(A.flowerAmount, B.flowerAmount));
            float snowLine = L(A.snowLine, B.snowLine), snowAmt = L(A.snowAmount, B.snowAmount);
            Shader.SetGlobalFloat("_TSnowLine", snowLine); Shader.SetGlobalFloat("_TSnowAmt", snowAmt);
            G("_CwSnow", CarTheme.Hex(T.SnowColor));
            bool lowSnow = snowLine < 50;
            Shader.SetGlobalFloat("_CwSnowCover", lowSnow ? snowAmt : 0);

            Color top = Mix(A.skyTop, B.skyTop, f), hor = Mix(A.skyHorizon, B.skyHorizon, f), glow = Mix(A.sunGlow, B.sunGlow, f);
            G("_CwSkyTop", top); G("_CwSkyHor", hor); G("_CwSunGlow", glow);
            RenderSettings.fogColor = Mix(A.fog, B.fog, f);
            RenderSettings.fogStartDistance = L(A.fogNear, B.fogNear); RenderSettings.fogEndDistance = L(A.fogFar, B.fogFar);
            float elev = L(A.sunElev, B.sunElev), az = L(A.sunAzim, B.sunAzim);
            sunDir = new Vector3(Mathf.Cos(elev) * Mathf.Cos(az), Mathf.Sin(elev), Mathf.Cos(elev) * Mathf.Sin(az));
            Shader.SetGlobalVector("_CwSunDir", sunDir);
            if (sun)
            {
                sun.transform.rotation = Quaternion.LookRotation(-sunDir, Vector3.up);
                sun.color = Mix(A.sun, B.sun, f);
                // three.js lights are physical (Lambert divides by pi); these shaders don't, so scale to match.
                sun.intensity = L(A.sunIntensity, B.sunIntensity) / Mathf.PI * 1.15f;
            }
            float hemiI = L(A.hemiIntensity, B.hemiIntensity) / Mathf.PI * 1.15f;
            Color hs = Mix(A.hemiSky, B.hemiSky, f), hg = Mix(A.hemiGround, B.hemiGround, f);
            Shader.SetGlobalVector("_CwHemiSky", (Vector4)(hs.linear * hemiI));
            Shader.SetGlobalVector("_CwHemiGround", (Vector4)(hg.linear * hemiI));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = hs * hemiI; RenderSettings.ambientEquatorColor = Color.Lerp(hs, hg, 0.5f) * hemiI; RenderSettings.ambientGroundColor = hg * hemiI;
            Shader.SetGlobalFloat("_CwExposure", L(A.exposure, B.exposure));

            foreach (var k in new[] { "pine", "birch", "oak", "rowan" })
            {
                if (!canopyMats.TryGetValue(k, out var m)) continue;
                Color ca = CarTheme.Hex(k == "pine" ? A.pine : k == "birch" ? A.birch : k == "oak" ? A.oak : A.rowan);
                Color cb = CarTheme.Hex(k == "pine" ? B.pine : k == "birch" ? B.birch : k == "oak" ? B.oak : B.rowan);
                Color c = Color.Lerp(ca, cb, f);
                if (k == "pine") c = Color.Lerp(c, CarTheme.Hex(T.SnowColor), snowAmt * 0.45f * (lowSnow ? 1 : 0));
                m.SetColor("_BaseColor", c);
                if (k != "pine") m.SetFloat("_Leaf", L(A.leaf, B.leaf));
            }
            G("_WDeep", Mix(A.waterDeep, B.waterDeep, f)); G("_WShallow", Mix(A.waterShallow, B.waterShallow, f)); G("_WLoch", Mix(A.waterLoch, B.waterLoch, f));
            float ice = (float)Smooth(0.75, 0.95, snowAmt * (lowSnow ? 1 : 0));
            Shader.SetGlobalFloat("_WIce", ice);
            Frozen = ice > 0.6f;
            if (tarmacMat) tarmacMat.SetColor("_BaseColor", Color.Lerp(Color.white, CarTheme.Hex(T.TarmacWinter), ice * 0.7f));
            if (gravelMat) gravelMat.SetColor("_BaseColor", Color.Lerp(Color.white, CarTheme.Hex(T.GravelWinter), ice * 0.6f));
            bool dusk = L(A.sunElev < 0.35f ? 1 : 0, B.sunElev < 0.35f ? 1 : 0) > 0.5f;
            if (castleWinMat) castleWinMat.SetColor("_EmissionColor", CarTheme.Hex(T.CastleWindow) * L(A.sunElev < 0.35f ? 1.2f : 0, B.sunElev < 0.35f ? 1.2f : 0));
            if (beamMat) beamMat.SetColor("_Color", new Color(1f, 0.95f, 0.75f, dusk ? 0.18f : 0.05f));
            if (cloudMat) cloudMat.SetColor("_Color", Color.Lerp(hor, Color.white, 0.6f).linear);
            // weather
            string wA = A.weather, wB = B.weather;
            float amtA = 1 - f, amtB = f;
            string w = amtA >= amtB ? wA : wB;
            float amt = wA == wB ? 1 : Mathf.Abs(amtA - amtB);
            (string c1, string c2, float fall, float size) look =
                w == "snow" ? ("#ffffff", "#e8eef8", 1.6f, 2.6f) : w == "leaves" ? ("#d0782a", "#e8b23a", 1.1f, 4.0f) : w == "blossom" ? ("#f7dbe4", "#ffffff", 0.7f, 1.1f) : ("#ffffff", "#ffffff", 1f, 0f);
            G("_WxColor", CarTheme.Hex(look.c1)); G("_WxColor2", CarTheme.Hex(look.c2));
            Shader.SetGlobalFloat("_WxFall", look.fall); Shader.SetGlobalFloat("_WxSize", look.size);
            Shader.SetGlobalFloat("_WxAmt", w == "none" ? 0 : (w == "snow" ? 0.9f : w == "leaves" ? 0.22f : 0.1f) * amt);
        }

        /// <summary>Every frame: water time, the sun's shadow over the car, sky on the camera, the lighthouse.</summary>
        public void Tick(float dt, Vector3 focus, Camera cam)
        {
            waterTime += dt;
            Shader.SetGlobalFloat("_WTime", waterTime);
            if (cam)
            {
                Shader.SetGlobalVector("_WCam", cam.transform.position);
                if (sky) sky.position = cam.transform.position;
            }
            if (lighthouseLamp) lighthouseLamp.Rotate(0, dt * 1.5f * Mathf.Rad2Deg, 0, Space.Self);
        }
    }

    /// <summary>
    /// Draws big sets of the same mesh with GPU instancing, chunked into 200 m cells so whole cells cull
    /// together. Shadows on. One per set, on the world's root.
    /// </summary>
    public class Instances : MonoBehaviour
    {
        Mesh mesh; Material mat; bool shadows;
        readonly List<Matrix4x4[]> batches = new List<Matrix4x4[]>();
        readonly List<Bounds> bounds = new List<Bounds>();

        public static Instances Add(GameObject host, string name, Mesh mesh, Material mat, List<Matrix4x4> all, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(host.transform, false);
            var ins = go.AddComponent<Instances>();
            ins.mesh = mesh; ins.mat = mat; ins.shadows = shadows;
            mat.enableInstancing = true;
            var cells = new Dictionary<long, List<Matrix4x4>>();
            foreach (var m in all)
            {
                var p = m.GetColumn(3);
                long key = (long)Mathf.FloorToInt(p.x / 200f) * 100000 + Mathf.FloorToInt(p.z / 200f);
                if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<Matrix4x4>();
                l.Add(m);
            }
            foreach (var l in cells.Values)
                for (int i = 0; i < l.Count; i += 1023)
                {
                    var arr = l.GetRange(i, Math.Min(1023, l.Count - i)).ToArray();
                    var b = new Bounds(arr[0].GetColumn(3), Vector3.one);
                    foreach (var m in arr) b.Encapsulate(m.MultiplyPoint3x4(mesh.bounds.center) );
                    b.Expand(mesh.bounds.size.magnitude * 3f);
                    ins.batches.Add(arr); ins.bounds.Add(b);
                }
            return ins;
        }

        void LateUpdate()
        {
            if (!mesh || !mat) return;
            for (int i = 0; i < batches.Count; i++)
            {
                var rp = new RenderParams(mat)
                {
                    worldBounds = bounds[i],
                    shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = true,
                    layer = gameObject.layer,
                };
                Graphics.RenderMeshInstanced(rp, mesh, 0, batches[i]);
            }
        }
    }
}
