using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Car;

namespace Elsewhere.Veil
{
    /// <summary>
    /// The Veil's world (preview/space-ascent/world.js): sky, planet, sea, islands, cloud deck, ozone layer,
    /// aurora, the ringed giant, cloud puffs, and the quarters with the launch pad. Everything that hugs the
    /// planet near the camera (sea, clouds, ozone) is a disc that follows the point under the camera and is
    /// bent onto the sphere in its shader. Numbers are the web's (planet centre 30 km below the pad).
    /// </summary>
    public class VeilWorld : MonoBehaviour
    {
        public const float R = VeilArt.PlanetRadius;
        public static readonly Vector3 C = new Vector3(0, -R, 0);
        public const float SEA_R = 32000, CLOUD_R = 34000;
        const int CLOUD_LAYERS = 10;

        // ---------- the flat island plans and the sphere ----------
        public static Vector3 ToWorld(float x, float h, float z) => new Vector3(x, R, z).normalized * (R + h) + C;
        public static float AltitudeOf(Vector3 p) => (p - C).magnitude - R;
        public static Vector3 UpAt(Vector3 p) => (p - C).normalized;
        /// <summary>Flat-plan coordinates of a world point (near side of the planet only).</summary>
        public static bool PlanOf(Vector3 p, out float x, out float z)
        {
            float rx = p.x - C.x, ry = p.y - C.y, rz = p.z - C.z;
            x = z = 0;
            if (ry < R * 0.5f) return false;
            x = rx / ry * R; z = rz / ry * R; return true;
        }

        struct Isle { public float x, z, r, h, seed; public bool home, stack; }
        static readonly Isle[] ISLANDS =
        {
            new Isle { x = 0, z = 0, r = 700, h = 120, seed = 0.1f, home = true },
            new Isle { x = -2600, z = -3400, r = 950, h = 280, seed = 0.33f },
            new Isle { x = 4200, z = -1800, r = 420, h = 60, seed = 0.51f },
            new Isle { x = -5400, z = 2600, r = 1400, h = 460, seed = 0.72f },
            new Isle { x = 1700, z = 5600, r = 330, h = 170, seed = 0.91f, stack = true },
            new Isle { x = 2500, z = 6400, r = 200, h = 120, seed = 0.13f, stack = true },
            new Isle { x = 7800, z = 6200, r = 750, h = 95, seed = 0.27f },
            new Isle { x = -1200, z = 9600, r = 900, h = 380, seed = 0.64f },
            new Isle { x = -9800, z = -7000, r = 1200, h = 220, seed = 0.44f },
        };
        // The pad and the quarters sit on the home island's sunset shore.
        public const float PadX = 140, PadZ = 505, PadR = 15, QuartersX = 78, QuartersZ = 532;
        public static float PadH;

        static float SS(float x, float a, float b) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }   // THREE.MathUtils.smoothstep(x, min, max)

        static float IslandShape(Isle isl, float x, float z)
        {
            float dx = x - isl.x, dz = z - isl.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz) / isl.r;
            if (d > 1.25f) return -30;
            float n = VeilNoise.Sample(x / 2300.0 + isl.seed, z / 2300.0 + isl.seed * 3, 2);
            float n2 = VeilNoise.Sample(x / 600.0 + isl.seed * 7, z / 600.0, 2);
            float edge = d + (n - 0.5f) * 0.55f;
            float hgt;
            if (isl.stack) hgt = isl.h * (1 - SS(edge, 0.55f, 0.75f)) * (0.85f + n2 * 0.3f);
            else
            {
                float dome = Mathf.Pow(Mathf.Max(0, 1 - edge), 1.6f);
                float ridge = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Abs(n2 - 0.5f) * 3), 2) * 0.25f;
                hgt = isl.h * (dome * (0.75f + n * 0.5f) + ridge * dome);
                hgt += SS(edge, 0.98f, 0.82f) * isl.h * 0.08f;   // cliffs: a step up from the beach
            }
            return hgt - 14 * SS(edge, 0.85f, 1.2f);
        }

        static float NaturalHeight(float x, float z) { float h = -30; foreach (var isl in ISLANDS) h = Mathf.Max(h, IslandShape(isl, x, z)); return h; }

        static bool padReady;
        static void EnsurePad() { if (padReady) return; PadH = Mathf.Max(4, NaturalHeight(PadX, PadZ) + 0.5f); padReady = true; }

        public static float GroundHeight(float x, float z)
        {
            EnsurePad();
            float h = -30;
            foreach (var isl in ISLANDS)
            {
                if (Mathf.Abs(x - isl.x) > isl.r * 1.3f || Mathf.Abs(z - isl.z) > isl.r * 1.3f) continue;
                h = Mathf.Max(h, IslandShape(isl, x, z));
            }
            float dp = Mathf.Sqrt((x - PadX) * (x - PadX) + (z - PadZ) * (z - PadZ));
            if (dp < PadR * 2.2f) h = Mathf.Lerp(PadH, h, SS(dp, PadR * 1.05f, PadR * 2.2f));
            float dq = Mathf.Sqrt((x - QuartersX) * (x - QuartersX) + (z - QuartersZ) * (z - QuartersZ));
            if (dq < 34) h = Mathf.Lerp(PadH + 2, h, SS(dq, 16, 34));
            return h;
        }

        /// <summary>Density of cloud at a world point (whiteout and buffeting).</summary>
        public static float CloudAt(Vector3 p, float t)
        {
            if (!PlanOf(p, out float x, out float z)) return 0;
            float alt = AltitudeOf(p);
            if (alt < VeilArt.CloudBase || alt > VeilArt.CloudTop) return 0;
            float f = (alt - VeilArt.CloudBase) / (VeilArt.CloudTop - VeilArt.CloudBase);
            return Mathf.Max(0, VeilNoise.SlabDensity(VeilNoise.CloudCov(x, z, t), f));
        }

        // ---------- building ----------
        public Transform sky, sea, ozone; public Transform[] clouds;
        public Material[] cloudMats; public Material ozoneMat, puffMat, seaMat;
        Mesh puffMesh; Vector3[] puffPos; Vector2[] puffUv; Vector4[] puffData;
        const int PUFF_GRID = 26, PUFF_CELL = 190, PUFFS = PUFF_GRID * PUFF_GRID * 2;

        static Shader S(string n) => Resources.Load<Shader>("Veil/" + n);
        static readonly Bounds Huge = new Bounds(Vector3.zero, Vector3.one * 1e9f);

        GameObject Put(string name, Mesh mesh, Material mat, Transform parent = null, bool shadows = false)
        {
            var go = new GameObject(name); go.transform.SetParent(parent ? parent : transform, false);
            mesh.bounds = Huge;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = shadows;
            return go;
        }

        public static VeilWorld Build(Transform parent)
        {
            EnsurePad();
            var go = new GameObject("The Veil"); go.transform.SetParent(parent, false);
            var w = go.AddComponent<VeilWorld>();
            w.BuildAll();
            return w;
        }

        void BuildAll()
        {
            Shader.SetGlobalTexture("_VNoise", VeilNoise.Texture);
            Shader.SetGlobalVector("_VCloudScale", new Vector4(VeilNoise.ScaleA, VeilNoise.ScaleB, 0, 0));
            Shader.SetGlobalVector("_VWind", new Vector4(VeilNoise.WindA.x, VeilNoise.WindA.y, VeilNoise.WindB.x, VeilNoise.WindB.y));
            Shader.SetGlobalVector("_VPC", C);

            sky = Put("Sky", SphereMesh(1e7f, 64, 32), new Material(S("VeilSky"))).transform;

            var pm = new Material(S("VeilPlanet"));
            SetColours(pm);
            var planet = Put("Planet", SphereMesh(R - 6, 384, 192), pm);
            planet.transform.position = C;

            seaMat = new Material(S("VeilSea")); SetColours(seaMat);
            seaMat.SetFloat("_ShellR", R); seaMat.SetFloat("_DiscR", SEA_R);
            sea = Put("Near sea", DiscMesh(SEA_R, 140, 160), seaMat).transform;

            var terrain = new Material(S("VeilTerrain"));
            foreach (var isl in ISLANDS) BuildIsland(isl, terrain);

            clouds = new Transform[CLOUD_LAYERS]; cloudMats = new Material[CLOUD_LAYERS];
            var cg = DiscMesh(CLOUD_R, 110, 140);
            for (int i = 0; i < CLOUD_LAYERS; i++)
            {
                float f = (i + 0.5f) / CLOUD_LAYERS, alt = VeilArt.CloudBase + (VeilArt.CloudTop - VeilArt.CloudBase) * f;
                var m = new Material(S("VeilCloud")); m.SetFloat("_ShellR", R + alt); m.SetFloat("_F", f); m.SetFloat("_DiscR", CLOUD_R);
                cloudMats[i] = m;
                clouds[i] = Put("Cloud layer " + i, cg, m).transform;
            }
            ozoneMat = new Material(S("VeilOzone")); ozoneMat.SetFloat("_ShellR", R + VeilArt.Ozone); ozoneMat.SetFloat("_Ozone", VeilArt.Ozone);
            ozone = Put("Ozone layer", DiscMesh(30000, 60, 120), ozoneMat).transform;
            BuildAurora();
            BuildGiant();
            BuildPuffs();
            BuildQuarters();
        }

        static void SetColours(Material m)
        {
            m.SetVector("_SeaDeep", VeilArt.SeaDeep); m.SetVector("_SeaShallow", VeilArt.SeaShallow);
            m.SetVector("_Sand", VeilArt.Sand); m.SetVector("_Grass", VeilArt.Grass); m.SetVector("_Rock", VeilArt.Rock);
            m.SetVector("_City", VeilArt.CityLights);
        }

        public static Material Glow(int kind, Color a, Color b, bool additive)
        {
            var m = new Material(S("VeilGlow"));
            m.SetFloat("_Kind", kind); m.SetColor("_ColA", a); m.SetColor("_ColB", b);
            m.SetFloat("_Src", additive ? (float)BlendMode.One : (float)BlendMode.SrcAlpha);
            m.SetFloat("_Dst", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            return m;
        }

        // ---- meshes, built as three.js builds them (index winding carried over)
        public static Mesh SphereMesh(float r, int wSeg, int hSeg)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var grid = new int[hSeg + 1, wSeg + 1];
            for (int iy = 0; iy <= hSeg; iy++)
            {
                float vv = iy / (float)hSeg;
                for (int ix = 0; ix <= wSeg; ix++)
                {
                    float u = ix / (float)wSeg;
                    v.Add(new Vector3(-r * Mathf.Cos(u * Mathf.PI * 2) * Mathf.Sin(vv * Mathf.PI), r * Mathf.Cos(vv * Mathf.PI), r * Mathf.Sin(u * Mathf.PI * 2) * Mathf.Sin(vv * Mathf.PI)));
                    grid[iy, ix] = v.Count - 1;
                }
            }
            for (int iy = 0; iy < hSeg; iy++)
                for (int ix = 0; ix < wSeg; ix++)
                {
                    int a = grid[iy, ix + 1], b = grid[iy, ix], c = grid[iy + 1, ix], d = grid[iy + 1, ix + 1];
                    if (iy != 0) { t.Add(a); t.Add(b); t.Add(d); }
                    if (iy != hSeg - 1) { t.Add(b); t.Add(c); t.Add(d); }
                }
            var m = new Mesh { name = "Veil sphere", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetTriangles(t, 0);
            var n = new Vector3[v.Count]; for (int i = 0; i < n.Length; i++) n[i] = v[i].normalized; m.normals = n;
            m.bounds = Huge;
            return m;
        }

        public static Mesh DiscMesh(float radius, int rings, int segs)
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 1; i <= rings; i++)
            {
                float r = radius * Mathf.Pow(i / (float)rings, 2.2f);
                for (int j = 0; j < segs; j++) { float a = j / (float)segs * Mathf.PI * 2; v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
            }
            for (int j = 0; j < segs; j++) { t.Add(0); t.Add(1 + (j + 1) % segs); t.Add(1 + j); }
            for (int i = 1; i < rings; i++)
            {
                int a0 = 1 + (i - 1) * segs, a1 = 1 + i * segs;
                for (int j = 0; j < segs; j++)
                {
                    int j1 = (j + 1) % segs;
                    t.Add(a0 + j); t.Add(a0 + j1); t.Add(a1 + j); t.Add(a0 + j1); t.Add(a1 + j1); t.Add(a1 + j);
                }
            }
            var m = new Mesh { name = "Veil disc", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetTriangles(t, 0); m.bounds = Huge;
            return m;
        }

        void BuildIsland(Isle isl, Material mat)
        {
            float size = isl.r * 2.6f; int seg = isl.home ? 220 : 140, n = seg + 1;
            var origin = ToWorld(isl.x, 0, isl.z);
            var pos = new Vector3[n * n]; var cols = new Color[n * n]; var hs = new float[n * n];
            for (int iy = 0; iy < n; iy++)
                for (int ix = 0; ix < n; ix++)
                {
                    int i = iy * n + ix;
                    float x = ix * size / seg - size / 2 + isl.x, z = iy * size / seg - size / 2 + isl.z;   // PlaneGeometry turned flat: z = -y
                    hs[i] = GroundHeight(x, z);
                }
            for (int iy = 0; iy < n; iy++)
                for (int ix = 0; ix < n; ix++)
                {
                    int i = iy * n + ix;
                    float x = ix * size / seg - size / 2 + isl.x, z = iy * size / seg - size / 2 + isl.z, h = hs[i];
                    pos[i] = ToWorld(x, h, z) - origin;
                    float hx = hs[Mathf.Min(i + 1, hs.Length - 1)] - hs[Mathf.Max(i - 1, 0)];
                    float hz = hs[Mathf.Min(i + seg + 1, hs.Length - 1)] - hs[Mathf.Max(i - seg - 1, 0)];
                    float slope = Mathf.Sqrt(hx * hx + hz * hz) / (2 * size / seg);
                    float nn = VeilNoise.Sample(x / 180.0, z / 180.0, 2);
                    Vector3 c;
                    if (h < 3.5f) c = VeilArt.Sand * (h < 0.8f ? 0.55f : 1);
                    else c = VeilArt.Grass * (0.75f + nn * 0.5f) + new Vector3(0.03f * nn, 0, 0);
                    float rock = SS(slope, 0.55f, 1.1f);
                    c += (VeilArt.Rock * (0.8f + nn * 0.4f) - c) * rock;
                    if (h > 340) c += (VeilArt.Snow - c) * SS(h, 340, 420) * (1 - rock * 0.6f);
                    if (h < -2) c *= 0.6f;
                    cols[i] = new Color(c.x, c.y, c.z, 1);
                }
            var t = new int[seg * seg * 6]; int k = 0;
            for (int iy = 0; iy < seg; iy++)
                for (int ix = 0; ix < seg; ix++)
                {
                    // PlaneGeometry's faces, winding carried over as is (Unity's mirrored view and its clockwise
                    // front faces cancel out, as in the other ports)
                    int a = ix + n * iy, b = ix + n * (iy + 1), c = ix + 1 + n * (iy + 1), d = ix + 1 + n * iy;
                    t[k++] = a; t[k++] = b; t[k++] = d; t[k++] = b; t[k++] = c; t[k++] = d;
                }
            var m = new Mesh { name = "Island", indexFormat = IndexFormat.UInt32 };
            m.vertices = pos; m.colors = cols; m.triangles = t; m.RecalculateNormals();
            var go = Put(isl.home ? "Home island" : "Island", m, mat);
            go.transform.position = origin;
        }

        void BuildAurora()
        {
            var axis = new Vector3(0.18f, 0.52f, -0.84f).normalized;
            float lat = 64 * Mathf.Deg2Rad, ringR = R * Mathf.Cos(lat);
            var centre = C + axis * (R * Mathf.Sin(lat));
            const int segs = 512;
            var t1 = Vector3.Cross(axis, Vector3.right).normalized; var t2 = Vector3.Cross(axis, t1);
            var pos = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2;
                float wob = 1 + 0.05f * Mathf.Sin(a * 5) + 0.03f * Mathf.Sin(a * 13 + 1);
                var p = centre + t1 * (Mathf.Cos(a) * ringR * wob) + t2 * (Mathf.Sin(a) * ringR * wob);
                var o = (p - C).normalized;
                pos.Add(C + o * (R + 900)); pos.Add(C + o * (R + 5200));
                uv.Add(new Vector2(i / (float)segs, 0)); uv.Add(new Vector2(i / (float)segs, 1));
                if (i < segs) { int kk = i * 2; idx.AddRange(new[] { kk, kk + 1, kk + 2, kk + 1, kk + 3, kk + 2 }); }
            }
            var m = new Mesh { name = "Aurora", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(pos); m.SetUVs(0, uv); m.SetTriangles(idx, 0);
            m.normals = new Vector3[pos.Count];
            Put("Aurora", m, Glow(0, VeilArt.AuroraA, VeilArt.AuroraB, true));
        }

        void BuildGiant()
        {
            var dir = VeilArt.GiantDir.normalized;
            var centre = dir * VeilArt.GiantDistance;
            var axis = new Vector3(0.3f, 1, 0.2f).normalized;
            Material M(int kind, float cull)
            {
                var m = new Material(S("VeilGiant"));
                m.SetFloat("_Kind", kind); m.SetFloat("_Cull", cull);
                m.SetVector("_GC", centre); m.SetVector("_Axis", axis); m.SetFloat("_GR", VeilArt.GiantRadius);
                m.SetVector("_Band0", VeilArt.GiantBands[0]); m.SetVector("_Band1", VeilArt.GiantBands[1]); m.SetVector("_Band2", VeilArt.GiantBands[2]);
                return m;
            }
            var body = Put("Ringed giant", SphereMesh(VeilArt.GiantRadius, 96, 48), M(0, (float)CullMode.Back));
            body.transform.position = centre;
            // RingGeometry(1.35 R, 2.35 R, 256, 1) in its own XY plane, turned so its normal is the axis
            const int th = 256;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= 1; j++)
            {
                float r = VeilArt.GiantRadius * (1.35f + j * 1.0f);
                for (int i = 0; i <= th; i++) { float a = i / (float)th * Mathf.PI * 2; v.Add(new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), 0)); }
            }
            for (int i = 0; i < th; i++) { int a = i, b = i + th + 1, c = i + th + 2, d = i + 1; t.AddRange(new[] { a, b, d, b, c, d }); }
            var rm = new Mesh { name = "Rings" }; rm.SetVertices(v); rm.SetTriangles(t, 0);
            var ring = Put("Rings", rm, M(1, (float)CullMode.Off));
            ring.transform.position = centre;
            ring.transform.rotation = Quaternion.FromToRotation(Vector3.forward, axis);
            ring.GetComponent<MeshRenderer>().sharedMaterial.renderQueue = 2460;
        }

        void BuildPuffs()
        {
            puffPos = new Vector3[PUFFS * 4]; puffUv = new Vector2[PUFFS * 4]; puffData = new Vector4[PUFFS * 4];
            var tri = new int[PUFFS * 6];
            for (int i = 0; i < PUFFS; i++)
            {
                puffUv[i * 4] = new Vector2(-0.5f, -0.5f); puffUv[i * 4 + 1] = new Vector2(0.5f, -0.5f); puffUv[i * 4 + 2] = new Vector2(0.5f, 0.5f); puffUv[i * 4 + 3] = new Vector2(-0.5f, 0.5f);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1; tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 3; tri[i * 6 + 5] = i * 4 + 2;
            }
            puffMesh = new Mesh { name = "Cloud puffs" }; puffMesh.MarkDynamic();
            puffMesh.vertices = puffPos; puffMesh.uv = puffUv; puffMesh.SetUVs(1, puffData); puffMesh.normals = new Vector3[PUFFS * 4]; puffMesh.triangles = tri;
            puffMat = Glow(3, Color.white, new Color(0.3f, 0.35f, 0.45f), false);
            puffMat.renderQueue = 3010;
            Put("Cloud puffs", puffMesh, puffMat);
        }

        static float Hash2(int x, int z, int s)
        {
            int h = unchecked(x * 374761393 + z * 668265263 + s * 2147483647);
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f;
        }

        /// <summary>Soft billboards near the camera, placed on the same coverage field as the deck.</summary>
        public void UpdatePuffs(Vector3 camPos, float t)
        {
            int k = 0;
            float alt = AltitudeOf(camPos);
            if (PlanOf(camPos, out float px, out float pz) && alt >= VeilArt.CloudBase - 900 && alt <= VeilArt.CloudTop + 900)
            {
                int cx = Mathf.FloorToInt(px / PUFF_CELL), cz = Mathf.FloorToInt(pz / PUFF_CELL), half = PUFF_GRID / 2;
                for (int gz = -half; gz < half; gz++)
                    for (int gx = -half; gx < half; gx++)
                    {
                        int ix = cx + gx, iz = cz + gz;
                        for (int s = 0; s < 2; s++)
                        {
                            float h1 = Hash2(ix, iz, s * 7 + 1), h2 = Hash2(ix, iz, s * 7 + 2), h3 = Hash2(ix, iz, s * 7 + 3);
                            float x = (ix + h1) * PUFF_CELL, z = (iz + h2) * PUFF_CELL;
                            float f = 0.15f + h3 * 0.7f;
                            float d = VeilNoise.SlabDensity(VeilNoise.CloudCov(x, z, t), f);
                            if (d < 0.015f) continue;
                            var p = ToWorld(x, VeilArt.CloudBase + (VeilArt.CloudTop - VeilArt.CloudBase) * f, z);
                            var data = new Vector4(160 + h1 * 260, Mathf.Min(1, d * 7) * 0.5f, 0.5f + f * 0.5f, h2);
                            for (int q = 0; q < 4; q++) { puffPos[k * 4 + q] = p; puffData[k * 4 + q] = data; }
                            k++;
                        }
                    }
            }
            for (int i = k; i < PUFFS; i++) { if (puffData[i * 4].x == 0) break; for (int q = 0; q < 4; q++) puffData[i * 4 + q] = Vector4.zero; }
            puffMesh.vertices = puffPos; puffMesh.SetUVs(1, puffData);
        }

        // ---------- the quarters, the pad and the jetty ----------
        public Vector3 padTop;
        void BuildQuarters()
        {
            var root = new GameObject("The quarters").transform; root.SetParent(transform, false);
            var stone = CarArt.Lit(new Color32(0x8a, 0x81, 0x74, 255), 0.08f);
            var dark = CarArt.Lit(new Color32(0x2c, 0x2a, 0x2f, 255), 0.3f, 0.3f);
            var slate = CarArt.Lit(new Color32(0x3b, 0x3f, 0x4a, 255), 0.4f);
            var padStone = CarArt.Lit(new Color32(0x77, 0x71, 0x6a, 255), 0.15f, 0.1f);
            var glow = CarArt.Lit(Color.black, 0, 0, 0, new Color(5.0f, 2.6f, 1.1f));
            var padGlow = CarArt.Lit(Color.black, 0, 0, 0, new Color(0.3f, 1.8f, 1.6f));
            var red = CarArt.Lit(Color.black, 0, 0, 0, new Color(6, 0.6f, 0.4f));
            var beaconM = CarArt.Lit(Color.black, 0, 0, 0, new Color(8, 4, 1.5f));
            var wood = CarArt.Lit(new Color32(0x4a, 0x36, 0x26, 255), 0.05f);

            Transform Place(string name, float x, float h, float z, float yaw = 0)
            {
                var g = new GameObject(name).transform; g.SetParent(root, false);
                g.position = ToWorld(x, h, z);
                g.rotation = Quaternion.FromToRotation(Vector3.up, UpAt(g.position)) * CarMesh.Ry(yaw);
                return g;
            }
            // the pad: a stone disc with a ring of lights and two pylons
            var pad = Place("Launch pad", PadX, PadH, PadZ);
            padTop = ToWorld(PadX, PadH + 0.9f + 1.95f, PadZ);
            new CarMesh().At(new Vector3(0, 0.2f, 0)).Cylinder(PadR, PadR + 2, 1.6f, 64).Make(pad, "Pad", padStone);
            var lights = new CarMesh();
            for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2; lights.At(new Vector3(Mathf.Cos(a) * (PadR - 1.2f), 1.1f, Mathf.Sin(a) * (PadR - 1.2f))).Sphere(0.14f, 8, 6, Vector3.one); }
            lights.At(new Vector3(0, 1.05f, 0), CarMesh.Rxyz(Mathf.PI / 2, 0, 0)).Torus(PadR * 0.55f, 0.07f, 6, 64);
            lights.Make(pad, "Pad lights", padGlow, false);
            var py = new CarMesh(); var lamps = new CarMesh();
            foreach (var s in new[] { -1f, 1f }) { py.At(new Vector3(s * (PadR + 4), 6, 0)).Box(1.4f, 12, 1.4f); lamps.At(new Vector3(s * (PadR + 4), 12.6f, 0)).Sphere(0.9f, 10, 8, Vector3.one); }
            py.Make(pad, "Pylons", slate); lamps.Make(pad, "Pylon lamps", red, false);

            // the quarters: a squat stone tower with a slate cone roof, warm windows and a small hall
            var q = Place("Quarters", QuartersX, PadH + 1.5f, QuartersZ, 0.6f);
            var tw = new CarMesh(); tw.At(new Vector3(0, 13, 0)).Cylinder(7, 8.5f, 26, 24); tw.At(new Vector3(14, 5, 0)).Box(18, 10, 11); tw.Make(q, "Tower and hall", stone);
            var rf = new CarMesh(); rf.At(new Vector3(0, 32.5f, 0)).Cone(9.5f, 13, 24);
            rf.At(Matrix4x4.TRS(new Vector3(14, 12.5f, 0), CarMesh.Rxyz(Mathf.PI / 4, 0, Mathf.PI / 2), new Vector3(1, 1, 0.75f))).Cylinder(0.01f, 8.2f, 18.6f, 4);
            rf.Make(q, "Roofs", slate);
            var win = new CarMesh();
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2, y = 8 + (i % 3) * 6.5f;
                var p = new Vector3(Mathf.Cos(a) * 7.6f, y, Mathf.Sin(a) * 7.6f);
                win.At(p, Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z))).Box(1.2f, 2.6f, 0.4f);
            }
            for (int i = 0; i < 4; i++) win.At(new Vector3(8 + i * 4.2f, 5.5f, 5.6f)).Box(1.4f, 3, 0.3f);
            win.Make(q, "Windows", glow, false);
            new CarMesh().At(new Vector3(0, 39.8f, 0)).Sphere(1.1f, 12, 8, Vector3.one).Make(q, "Beacon", beaconM, false);

            // a jetty running out to sea from the quarters (where the other worlds' boats tie up)
            var dir = new Vector2(0.25f, 1).normalized;
            float sx = QuartersX, sz = QuartersZ;
            for (int i = 0; i < 400 && GroundHeight(sx, sz) > 0.3f; i++) { sx += dir.x * 4; sz += dir.y * 4; }
            var jw = Place("Jetty", sx - dir.x * 8, 0.9f, sz - dir.y * 8, Mathf.Atan2(dir.x, dir.y));
            new CarMesh().At(new Vector3(0, 0.6f, 35)).Box(4, 1, 70).Make(jw, "Boards", wood);
            var posts = new CarMesh();
            for (int i = 0; i < 8; i++) posts.At(new Vector3(i % 2 == 1 ? 2.2f : -2.2f, -1.5f, 6 + (i / 2) * 18)).Cylinder(0.3f, 0.3f, 6, 6);
            posts.Make(jw, "Posts", dark);
            new CarMesh().At(new Vector3(2.2f, 2.2f, 69)).Sphere(0.5f, 8, 6, Vector3.one).Make(jw, "Lantern", glow, false);
        }

        /// <summary>Per frame: the sky follows the camera, the near-planet discs follow the point under it.</summary>
        public void Follow(Vector3 camPos)
        {
            sky.position = camPos;
            var camUp = UpAt(camPos);
            var foot = C + camUp * R;
            var q = Quaternion.FromToRotation(Vector3.up, camUp);
            sea.SetPositionAndRotation(foot, q); ozone.SetPositionAndRotation(foot, q);
            foreach (var c in clouds) c.SetPositionAndRotation(foot, q);
            // draw the cloud layers back to front
            bool below = AltitudeOf(camPos) < (VeilArt.CloudBase + VeilArt.CloudTop) / 2;
            for (int i = 0; i < cloudMats.Length; i++) cloudMats[i].renderQueue = 3000 + (below ? cloudMats.Length - i : i);
        }
    }
}
