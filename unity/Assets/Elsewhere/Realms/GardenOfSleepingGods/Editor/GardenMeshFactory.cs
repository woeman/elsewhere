#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Procedural low-poly sculptural mesh factory for The Garden of Sleeping Gods.
    /// Every mesh is smooth, organic, or architecturally carved — zero cubes, zero voxels,
    /// zero cone/blob trees, outward-verified winding, safe PhysX triangle sizes, and
    /// explicit GPU vertex buffer replacement on rebuild.
    /// </summary>
    public static class GardenMeshFactory
    {
        public const string RootFolder = "Assets/Elsewhere/Realms/GardenOfSleepingGods";
        public const string MeshFolder = RootFolder + "/Meshes";

        public struct MeshCatalog
        {
            public Mesh Terrain;
            public Mesh BlackLakeSurface;
            public Mesh LakeEdgeRim;
            public Mesh LakeEdgeCollider;
            public Mesh OuterPerimeterCollider;

            // Monumental Sleeping Stone Gods (anatomical sculpted stone, never cute or blocky)
            public Mesh GodHeadSovereign;
            public Mesh GodHeadVeiled;
            public Mesh GodChestBreathing;
            public Mesh GodWalkableArmHand;
            public Mesh GodArchingArm;
            public Mesh GnarledRootClutch;

            // Breathing Overgrown Hedges (solid core + botanical lacy leaf-sprig cloak)
            public Mesh HedgeCore;
            public Mesh HedgeFoliage;

            // Real-Silhouette Trees & Plants (multi-order gnarled branches + lacy botanical leaf cards)
            public Mesh WillowTrunk;
            public Mesh WillowCanopy;
            public Mesh YewTrunk;
            public Mesh YewCanopy;
            public Mesh OakTrunk;
            public Mesh OakCanopy;
            public Mesh FernCluster;
            public Mesh ReedCluster;

            // Strange Reactive Night-Flowers (hinged petals + sculpted stems & luminous cores)
            public Mesh MoonbloomStem;
            public Mesh MoonbloomPetal;
            public Mesh MoonbloomCore;
            public Mesh OrchidBase;
            public Mesh OrchidPetal;
            public Mesh OrchidCore;

            // Architecture, Return Portal, Empty Lore Stone Plinths, Smooth Boulders, Light Shafts
            public Mesh ReturnPortalArch;
            public Mesh ReturnPortalVortex;
            public Mesh LoreStonePlinth;
            public Mesh BoulderA;
            public Mesh BoulderB;
            public Mesh StepSlab;
            public Mesh GardenParapet;
            public Mesh DuskLightShaft;
            public Mesh FlagstoneDisk;
        }

        public static MeshCatalog GenerateAll()
        {
            EnsureDir(MeshFolder);
            var cat = new MeshCatalog
            {
                Terrain = SaveMesh("M_GardenTerrain", BuildTerrainMesh(), generateUV2: false),
                BlackLakeSurface = SaveMesh("M_BlackLakeSurface", BuildLakeSurfaceMesh(), generateUV2: false),
                LakeEdgeRim = SaveMesh("M_LakeEdgeRim", BuildLakeEdgeRimMesh(), generateUV2: true),
                LakeEdgeCollider = SaveMesh("M_LakeEdgeCollider", BuildLakeEdgeColliderMesh(), generateUV2: false),
                OuterPerimeterCollider = SaveMesh("M_OuterPerimeterCollider", BuildOuterPerimeterColliderMesh(), generateUV2: false),

                GodHeadSovereign = SaveMesh("M_GodHeadSovereign", BuildSovereignGodHeadMesh(), generateUV2: true),
                GodHeadVeiled = SaveMesh("M_GodHeadVeiled", BuildVeiledGodHeadMesh(), generateUV2: true),
                GodChestBreathing = SaveMesh("M_GodChestBreathing", BuildBreathingChestMesh(), generateUV2: true),
                GodWalkableArmHand = SaveMesh("M_GodWalkableArmHand", BuildWalkableArmHandMesh(), generateUV2: true),
                GodArchingArm = SaveMesh("M_GodArchingArm", BuildArchingArmMesh(), generateUV2: true),
                GnarledRootClutch = SaveMesh("M_GnarledRootClutch", BuildRootClutchMesh(), generateUV2: true),

                HedgeCore = SaveMesh("M_HedgeCore", BuildHedgeCoreMesh(), generateUV2: true),
                HedgeFoliage = SaveMesh("M_HedgeFoliage", BuildHedgeFoliageMesh(), generateUV2: false),

                WillowTrunk = SaveMesh("M_WillowTrunk", BuildWillowTree(out Mesh willowCanopy), generateUV2: true),
                WillowCanopy = SaveMesh("M_WillowCanopy", willowCanopy, generateUV2: false),

                YewTrunk = SaveMesh("M_YewTrunk", BuildYewTree(out Mesh yewCanopy), generateUV2: true),
                YewCanopy = SaveMesh("M_YewCanopy", yewCanopy, generateUV2: false),

                OakTrunk = SaveMesh("M_OakTrunk", BuildOakTree(out Mesh oakCanopy), generateUV2: true),
                OakCanopy = SaveMesh("M_OakCanopy", oakCanopy, generateUV2: false),

                FernCluster = SaveMesh("M_FernCluster", BuildFernClusterMesh(), generateUV2: false),
                ReedCluster = SaveMesh("M_ReedCluster", BuildReedClusterMesh(), generateUV2: false),

                MoonbloomStem = SaveMesh("M_MoonbloomStem", BuildMoonbloomStemMesh(), generateUV2: false),
                MoonbloomPetal = SaveMesh("M_MoonbloomPetal", BuildPetalMesh(0.46f, 0.16f, 0.11f), generateUV2: false),
                MoonbloomCore = SaveMesh("M_MoonbloomCore", BuildFlowerCoreMesh(0.11f, 0.26f), generateUV2: false),

                OrchidBase = SaveMesh("M_OrchidBase", BuildOrchidBaseMesh(), generateUV2: false),
                OrchidPetal = SaveMesh("M_OrchidPetal", BuildPetalMesh(0.38f, 0.15f, 0.085f), generateUV2: false),
                OrchidCore = SaveMesh("M_OrchidCore", BuildFlowerCoreMesh(0.10f, 0.18f), generateUV2: false),

                ReturnPortalArch = SaveMesh("M_ReturnPortalArch", BuildReturnPortalArchMesh(), generateUV2: true),
                ReturnPortalVortex = SaveMesh("M_ReturnPortalVortex", BuildReturnPortalVortexMesh(), generateUV2: false),
                LoreStonePlinth = SaveMesh("M_LoreStonePlinth", BuildLoreStonePlinthMesh(), generateUV2: true),
                BoulderA = SaveMesh("M_BoulderA", BuildSmoothBoulderMesh(101, new Vector3(1.6f, 1.05f, 1.35f)), generateUV2: true),
                BoulderB = SaveMesh("M_BoulderB", BuildSmoothBoulderMesh(209, new Vector3(1.3f, 0.82f, 1.65f)), generateUV2: true),
                StepSlab = SaveMesh("M_StepSlab", BuildStepSlabMesh(), generateUV2: true),
                GardenParapet = SaveMesh("M_GardenParapet", BuildCurvedParapetMesh(), generateUV2: true),
                DuskLightShaft = SaveMesh("M_DuskLightShaft", BuildLightShaftMesh(), generateUV2: false),
                FlagstoneDisk = SaveMesh("M_FlagstoneDisk", BuildFlagstoneDiskMesh(), generateUV2: true),
            };
            AssetDatabase.SaveAssets();
            return cat;
        }

        static float SS(float edge0, float edge1, float x)
        {
            float d = edge1 - edge0;
            if (Mathf.Abs(d) < 1e-6f) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / d);
            return t * t * (3f - 2f * t);
        }

        static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        // ---- Safe Mesh Builder Primitive Helpers ----

        class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<Color> Col = new List<Color>();
            public readonly List<int> Tri = new List<int>();

            public int AddVert(Vector3 p, Vector2 uv, Color c)
            {
                int idx = V.Count;
                V.Add(p);
                UV.Add(uv);
                Col.Add(c);
                return idx;
            }

            public void AddTri(int a, int b, int c)
            {
                Tri.Add(a);
                Tri.Add(b);
                Tri.Add(c);
            }

            public void AddQuad(int a, int b, int c, int d)
            {
                Tri.Add(a); Tri.Add(b); Tri.Add(c);
                Tri.Add(a); Tri.Add(c); Tri.Add(d);
            }

            /// <summary>Adds a smooth swept organic tube along polyline points with explicit outward winding.</summary>
            public void AddTube(Vector3[] pts, float[] radii, int sides, float uvTileV = 1f, float fluteAmp = 0f, int fluteFreq = 5, bool capStart = false, bool capEnd = true, Color? vertColor = null)
            {
                if (pts == null || pts.Length < 2) return;
                Color vc = vertColor ?? Color.white;
                int rings = pts.Length;
                int ringVerts = sides + 1;
                int startIdx = V.Count;

                Vector3 prevUp = Vector3.up;
                Vector3 prevTan = (pts[1] - pts[0]).normalized;
                if (Mathf.Abs(Vector3.Dot(prevTan, prevUp)) > 0.92f) prevUp = Vector3.right;
                Vector3 right = Vector3.Cross(prevUp, prevTan).normalized;
                Vector3 up = Vector3.Cross(prevTan, right).normalized;

                float accumLen = 0f;
                for (int r = 0; r < rings; r++)
                {
                    Vector3 p = pts[r];
                    if (r > 0) accumLen += Vector3.Distance(pts[r - 1], p);
                    Vector3 tan = r == 0 ? (pts[1] - pts[0]).normalized
                        : (r == rings - 1 ? (pts[r] - pts[r - 1]).normalized : (pts[r + 1] - pts[r - 1]).normalized);

                    // Parallel transport frame (prevents sudden twist artifacts)
                    Quaternion rot = Quaternion.FromToRotation(prevTan, tan);
                    right = (rot * right).normalized;
                    up = Vector3.Cross(tan, right).normalized;
                    prevTan = tan;

                    float rad = radii[r];
                    for (int s = 0; s <= sides; s++)
                    {
                        float u = s / (float)sides;
                        float ang = u * Mathf.PI * 2f;
                        float flute = fluteAmp > 0f ? (1f + fluteAmp * Mathf.Sin(ang * fluteFreq + accumLen * 0.4f)) : 1f;
                        // In left-handed space: right * cos + up * sin goes clockwise looking along +tan;
                        // winding (r0,s0)-(r0,s1)-(r1,s1) yields outward normal!
                        Vector3 dir = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                        V.Add(p + dir * (rad * flute));
                        UV.Add(new Vector2(u * 2f, accumLen * uvTileV));
                        Col.Add(vc);
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    int row0 = startIdx + r * ringVerts;
                    int row1 = row0 + ringVerts;
                    for (int s = 0; s < sides; s++)
                    {
                        int a = row0 + s;
                        int b = row0 + s + 1;
                        int c = row1 + s + 1;
                        int d = row1 + s;
                        // Left-handed winding check: (b-a) is +dAngle, (d-a) is +tan -> Cross(b-a, d-a) points OUTWARD!
                        AddTri(a, b, c);
                        AddTri(a, c, d);
                    }
                }

                if (capStart)
                {
                    int center = AddVert(pts[0], new Vector2(0.5f, 0f), vc);
                    int row0 = startIdx;
                    for (int s = 0; s < sides; s++)
                        AddTri(center, row0 + s + 1, row0 + s);
                }
                if (capEnd)
                {
                    int center = AddVert(pts[rings - 1], new Vector2(0.5f, accumLen * uvTileV), vc);
                    int lastRow = startIdx + (rings - 1) * ringVerts;
                    for (int s = 0; s < sides; s++)
                        AddTri(center, lastRow + s, lastRow + s + 1);
                }
            }

            /// <summary>Adds a smooth arched double-sided botanical leaf-spray card (for GardenFoliage.shader).</summary>
            public void AddBotanicalCard(Vector3 origin, Quaternion rot, float width, float length, float archBend, float tipWeight0 = 0.08f, float tipWeight1 = 1.0f, float aoBase = 0.55f, bool flipV = false)
            {
                int rows = 4;
                int cols = 2;
                int start = V.Count;
                for (int r = 0; r <= rows; r++)
                {
                    float t = r / (float)rows;
                    float y = t * length;
                    float z = -archBend * t * t;
                    float w = width * (0.72f + 0.28f * Mathf.Sin(t * Mathf.PI));
                    float swayW = Mathf.Lerp(tipWeight0, tipWeight1, t * t);
                    float ao = Mathf.Lerp(aoBase, 1f, t);
                    float uvY = flipV ? (1f - t) : t;

                    for (int c = 0; c <= cols; c++)
                    {
                        float u = c / (float)cols;
                        float x = (u - 0.5f) * w;
                        float cup = (1f - Mathf.Abs(u - 0.5f) * 2f) * width * 0.09f;
                        Vector3 local = new Vector3(x, y, z + cup);
                        V.Add(origin + rot * local);
                        UV.Add(new Vector2(u, uvY));
                        Col.Add(new Color(swayW, ao, 0f, 1f));
                    }
                }

                int stride = cols + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int a = start + r * stride + c;
                        int b = a + 1;
                        int d = a + stride;
                        int e = d + 1;
                        AddQuad(a, d, e, b);
                    }
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V);
                m.SetUVs(0, UV);
                m.SetColors(Col);
                m.SetTriangles(Tri, 0, true);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }
        }

        // ---- 1. Continuous Smooth Basin Terrain & Black Lake ----

        static Mesh BuildTerrainMesh()
        {
            const int N = 112; // 2m vertex spacing across 224m x 224m — silky rolling ground
            float half = GardenPalette.TerrainHalfSize;
            float step = (half * 2f) / N;

            var b = new Builder();
            for (int iz = 0; iz <= N; iz++)
            {
                float z = -half + iz * step;
                for (int ix = 0; ix <= N; ix++)
                {
                    float x = -half + ix * step;
                    float y = GardenPalette.TerrainHeight(x, z);
                    float lr = GardenPalette.LakeRadial(x, z);

                    // Subtle vertex color shading for wet lakebed, mossy shore, and garden turf
                    float wet = 1f - SS(0.88f, 1.18f, lr);
                    Color turf = Color.Lerp(new Color(0.85f, 0.92f, 0.85f, 1f), new Color(0.32f, 0.36f, 0.38f, 1f), wet);
                    b.AddVert(new Vector3(x, y, z), new Vector2(x * 0.11f, z * 0.11f), turf);
                }
            }

            int stride = N + 1;
            for (int iz = 0; iz < N; iz++)
            {
                for (int ix = 0; ix < N; ix++)
                {
                    int a = iz * stride + ix;
                    int r = a + 1;
                    int u = a + stride;
                    int ur = u + 1;
                    // Outward +Y winding in Unity left-handed coords: (a, u, ur) and (a, ur, r)
                    b.AddTri(a, u, ur);
                    b.AddTri(a, ur, r);
                }
            }

            var mesh = b.ToMesh("M_GardenTerrain");
            var uv2 = new Vector2[b.V.Count];
            for (int iz = 0; iz <= N; iz++)
                for (int ix = 0; ix <= N; ix++)
                    uv2[iz * stride + ix] = new Vector2(ix / (float)N, iz / (float)N);
            mesh.SetUVs(1, uv2);
            return mesh;
        }

        static Mesh BuildLakeSurfaceMesh()
        {
            const int segs = 72;
            const int rings = 14;
            var b = new Builder();

            int centerIdx = b.AddVert(new Vector3(GardenPalette.LakeCenter.x, GardenPalette.WaterY, GardenPalette.LakeCenter.y), new Vector2(0.5f, 0.5f), new Color(0f, 0f, 0f, 1f));

            for (int r = 1; r <= rings; r++)
            {
                float frac = r / (float)rings;
                float radialTarget = frac * 1.09f;
                float shoreMask = SS(0.68f, 1.04f, radialTarget);

                for (int s = 0; s < segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    float warp = 1f
                        + 0.085f * Mathf.Sin(ang * 3f + 0.6f)
                        + 0.055f * Mathf.Cos(ang * 5f - 1.1f)
                        + 0.030f * Mathf.Sin(ang * 7f + 2.3f);
                    float x = GardenPalette.LakeCenter.x + Mathf.Cos(ang) * GardenPalette.LakeRadiusX * radialTarget * warp;
                    float z = GardenPalette.LakeCenter.y + Mathf.Sin(ang) * GardenPalette.LakeRadiusZ * radialTarget * warp;
                    b.AddVert(new Vector3(x, GardenPalette.WaterY, z), new Vector2(0.5f + Mathf.Cos(ang) * frac * 0.5f, 0.5f + Mathf.Sin(ang) * frac * 0.5f), new Color(shoreMask, 0f, 0f, 1f));
                }
            }

            // Inner ring fan (upward +Y normal)
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                b.AddTri(centerIdx, 1 + next, 1 + s);
            }

            // Outer rings
            for (int r = 0; r < rings - 1; r++)
            {
                int row0 = 1 + r * segs;
                int row1 = row0 + segs;
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    b.AddTri(row0 + s, row0 + next, row1 + next);
                    b.AddTri(row0 + s, row1 + next, row1 + s);
                }
            }

            return b.ToMesh("M_BlackLakeSurface");
        }

        static Vector3 LakePerimeterPoint(float ang, float radialScale)
        {
            float warp = 1f
                + 0.085f * Mathf.Sin(ang * 3f + 0.6f)
                + 0.055f * Mathf.Cos(ang * 5f - 1.1f)
                + 0.030f * Mathf.Sin(ang * 7f + 2.3f);
            float x = GardenPalette.LakeCenter.x + Mathf.Cos(ang) * GardenPalette.LakeRadiusX * radialScale * warp;
            float z = GardenPalette.LakeCenter.y + Mathf.Sin(ang) * GardenPalette.LakeRadiusZ * radialScale * warp;
            return new Vector3(x, GardenPalette.TerrainHeight(x, z), z);
        }

        /// <summary>Carved mossy stone coping rim following the black lake edge (open smoothly near the walkable stone hand).</summary>
        static Mesh BuildLakeEdgeRimMesh()
        {
            const int segs = 96;
            var b = new Builder();

            for (int s = 0; s < segs; s++)
            {
                float ang0 = (s / (float)segs) * Mathf.PI * 2f;
                float ang1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;

                // Leave natural gap where the North Sovereign's walkable stone forearm/hand enters the NW water (~132..165 deg)
                float deg = ang0 * Mathf.Rad2Deg;
                if (deg > 128f && deg < 166f) continue;

                // Organic weathered stone curb coping segments
                Vector3 p0 = LakePerimeterPoint(ang0, 1.02f);
                Vector3 p1 = LakePerimeterPoint(ang1, 1.02f);
                float h0 = Mathf.Max(GardenPalette.WaterY + 0.34f, p0.y + 0.28f) + 0.08f * Mathf.Sin(ang0 * 11f);
                float h1 = Mathf.Max(GardenPalette.WaterY + 0.34f, p1.y + 0.28f) + 0.08f * Mathf.Sin(ang1 * 11f);

                Vector3 out0 = new Vector3(p0.x - GardenPalette.LakeCenter.x, 0f, p0.z - GardenPalette.LakeCenter.y).normalized;
                Vector3 out1 = new Vector3(p1.x - GardenPalette.LakeCenter.x, 0f, p1.z - GardenPalette.LakeCenter.y).normalized;

                // Smooth bevelled 5-point coping cross-section
                Vector3[] ring0 =
                {
                    new Vector3(p0.x, GardenPalette.WaterY - 0.55f, p0.z) - out0 * 0.55f,
                    new Vector3(p0.x, h0 - 0.08f, p0.z) - out0 * 0.45f,
                    new Vector3(p0.x, h0 + 0.05f, p0.z) + out0 * 0.05f,
                    new Vector3(p0.x, h0 - 0.06f, p0.z) + out0 * 0.62f,
                    new Vector3(p0.x, GardenPalette.WaterY - 0.45f, p0.z) + out0 * 0.92f,
                };
                Vector3[] ring1 =
                {
                    new Vector3(p1.x, GardenPalette.WaterY - 0.55f, p1.z) - out1 * 0.55f,
                    new Vector3(p1.x, h1 - 0.08f, p1.z) - out1 * 0.45f,
                    new Vector3(p1.x, h1 + 0.05f, p1.z) + out1 * 0.05f,
                    new Vector3(p1.x, h1 - 0.06f, p1.z) + out1 * 0.62f,
                    new Vector3(p1.x, GardenPalette.WaterY - 0.45f, p1.z) + out1 * 0.92f,
                };

                int start = b.V.Count;
                for (int k = 0; k < 5; k++)
                {
                    b.AddVert(ring0[k], new Vector2(s * 0.35f, k * 0.25f), Color.white);
                    b.AddVert(ring1[k], new Vector2((s + 1) * 0.35f, k * 0.25f), Color.white);
                }
                for (int k = 0; k < 4; k++)
                {
                    int a = start + k * 2;
                    int bb = a + 1;
                    int c = a + 3;
                    int d = a + 2;
                    // Outward winding (+Y on top coping): Cross(+ang, +out) = +Y
                    b.AddTri(a, bb, c);
                    b.AddTri(a, c, d);
                }
            }

            return b.ToMesh("M_LakeEdgeRim");
        }

        /// <summary>Invisible solid collider ring tracing the black lake edge so the warlock can't wade/fall into the deep lake.</summary>
        static Mesh BuildLakeEdgeColliderMesh()
        {
            const int segs = 96;
            var b = new Builder();

            for (int s = 0; s < segs; s++)
            {
                float ang0 = (s / (float)segs) * Mathf.PI * 2f;
                float ang1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                float deg = ang0 * Mathf.Rad2Deg;
                // Open strictly where the walkable stone forearm/palm extends over the water (NW rim)
                if (deg > 130f && deg < 164f) continue;

                Vector3 p0 = LakePerimeterPoint(ang0, 0.96f);
                Vector3 p1 = LakePerimeterPoint(ang1, 0.96f);

                int a = b.AddVert(new Vector3(p0.x, GardenPalette.WaterY - 1.2f, p0.z), Vector2.zero, Color.white);
                int bb = b.AddVert(new Vector3(p1.x, GardenPalette.WaterY - 1.2f, p1.z), Vector2.right, Color.white);
                int c = b.AddVert(new Vector3(p1.x, GardenPalette.WaterY + 3.8f, p1.z), Vector2.one, Color.white);
                int d = b.AddVert(new Vector3(p0.x, GardenPalette.WaterY + 3.8f, p0.z), Vector2.up, Color.white);

                // Double-sided barrier so neither walking nor jumping passes into the lake abyss
                b.AddTri(a, d, c); b.AddTri(a, c, bb);
                b.AddTri(a, c, d); b.AddTri(a, bb, c);
            }

            return b.ToMesh("M_LakeEdgeCollider");
        }

        /// <summary>Invisible smooth ring boundary along the high outer cliff ridge so the warlock can never fall out of the world.</summary>
        static Mesh BuildOuterPerimeterColliderMesh()
        {
            const int segs = 64;
            const float radius = 89f;
            var b = new Builder();

            for (int s = 0; s < segs; s++)
            {
                float a0 = (s / (float)segs) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                float x0 = Mathf.Cos(a0) * radius, z0 = Mathf.Sin(a0) * radius;
                float x1 = Mathf.Cos(a1) * radius, z1 = Mathf.Sin(a1) * radius;
                float y0 = GardenPalette.TerrainHeight(x0, z0);
                float y1 = GardenPalette.TerrainHeight(x1, z1);

                int i0 = b.AddVert(new Vector3(x0, y0 - 2f, z0), Vector2.zero, Color.white);
                int i1 = b.AddVert(new Vector3(x1, y1 - 2f, z1), Vector2.right, Color.white);
                int i2 = b.AddVert(new Vector3(x1, y1 + 26f, z1), Vector2.one, Color.white);
                int i3 = b.AddVert(new Vector3(x0, y0 + 26f, z0), Vector2.up, Color.white);

                b.AddTri(i0, i1, i2); b.AddTri(i0, i2, i3);
                b.AddTri(i0, i2, i1); b.AddTri(i0, i3, i2);
            }

            return b.ToMesh("M_OuterPerimeterCollider");
        }

        // ---- 2. Sculpted Monumental Sleeping Stone Gods ----

        /// <summary>
        /// Anatomically sculpted colossal serene stone head facing -Z (toward the lake):
        /// high brow, weathered arched temple diadem, deep peaceful closed eyelids, aquiline nose,
        /// sculpted cheekbones, tranquil closed lips, strong chin & stone neck collar.
        /// </summary>
        static Mesh BuildSovereignGodHeadMesh()
        {
            const int lonSegs = 40;
            const int latSegs = 28;
            var b = new Builder();

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = lat / (float)latSegs;
                float phi = (v - 0.5f) * Mathf.PI; // -pi/2 (neck/chin base) .. +pi/2 (crown apex)
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = lon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f; // 0 = -Z (face front!)
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);

                    // Classical monolithic head proportions (facing -Z, height ~13m)
                    float rx = 4.6f * (1f - 0.14f * Mathf.Clamp01(-sinPhi) - 0.08f * Mathf.Clamp01(sinPhi));
                    float ry = 6.7f;
                    float rz = 5.0f;

                    float x = sx * cosPhi * rx;
                    float y = sinPhi * ry;
                    float z = -cz * cosPhi * rz;

                    // Front face mask (cz > 0 is the carved face facing -Z toward the black lake)
                    float front = Mathf.Clamp01(cz);
                    float faceMask = SS(0.18f, 0.78f, front);

                    // Flatten/sculpt cheeks & narrow jawline cleanly toward chin
                    float jawTaper = SS(-0.12f, -0.82f, sinPhi);
                    x *= 1f - jawTaper * 0.28f;
                    if (sinPhi < -0.52f && front > 0.30f)
                        z -= Mathf.Exp(-Mathf.Pow((sinPhi + 0.66f) / 0.16f, 2f)) * Mathf.Exp(-sx * sx * 8f) * 1.45f; // strong sculpted chin

                    // Prominent calm brow ridge
                    float browBand = Mathf.Exp(-Mathf.Pow((sinPhi - 0.24f) / 0.085f, 2f));
                    float browArch = Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.28f) / 0.34f, 2f));
                    z -= browBand * browArch * faceMask * 1.35f;

                    // Deep peaceful orbital eye sockets with clearly readable closed stone eyelids
                    float eyeY = Mathf.Exp(-Mathf.Pow((sinPhi - 0.08f) / 0.095f, 2f));
                    float eyeX = Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.30f) / 0.15f, 2f));
                    float socket = eyeY * eyeX * faceMask;
                    z += socket * 1.38f; // deep shadowed orbital hollow
                    float lid = Mathf.Exp(-Mathf.Pow((sinPhi - 0.075f) / 0.045f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.30f) / 0.11f, 2f)) * faceMask;
                    z -= lid * 0.82f; // serene closed stone eyelid dome
                    float lidSlit = Mathf.Exp(-Mathf.Pow((sinPhi - 0.048f) / 0.016f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.30f) / 0.095f, 2f)) * faceMask;
                    z += lidSlit * 0.36f; // peaceful closed eye seam

                    // Classical tall straight sculpted nose bridge & tip
                    float noseCenter = Mathf.Exp(-sx * sx * 42f);
                    float noseSpan = SS(0.28f, 0.16f, sinPhi) * SS(-0.26f, -0.14f, sinPhi);
                    float noseSlope = Mathf.Lerp(0.75f, 2.35f, Mathf.InverseLerp(0.24f, -0.18f, sinPhi));
                    z -= noseCenter * noseSpan * faceMask * noseSlope;

                    // Sculpted cheekbones
                    float cheekY = Mathf.Exp(-Mathf.Pow((sinPhi + 0.08f) / 0.14f, 2f));
                    float cheekX = Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.50f) / 0.18f, 2f));
                    z -= cheekY * cheekX * faceMask * 0.85f;
                    x += Mathf.Sign(sx) * cheekY * cheekX * faceMask * 0.45f;

                    // Tranquil sculpted stone lips
                    float lipWidth = Mathf.Exp(-sx * sx * 14f);
                    float upperLip = Mathf.Exp(-Mathf.Pow((sinPhi + 0.34f) / 0.045f, 2f)) * lipWidth * faceMask;
                    float lowerLip = Mathf.Exp(-Mathf.Pow((sinPhi + 0.44f) / 0.052f, 2f)) * lipWidth * faceMask;
                    float mouthLine = Mathf.Exp(-Mathf.Pow((sinPhi + 0.39f) / 0.018f, 2f)) * lipWidth * faceMask;
                    z -= (upperLip * 0.78f + lowerLip * 0.68f) - mouthLine * 0.48f;

                    // Weathered carved monolithic temple diadem / stepped stone crown ring encircling the upper brow
                    float crownRing = Mathf.Exp(-Mathf.Pow((sinPhi - 0.48f) / 0.095f, 2f));
                    float crownCrest = 1f + 0.75f * Mathf.Exp(-sx * sx * 10f) * faceMask;
                    float crownRibs = 0.78f + 0.22f * Mathf.Cos(theta * 14f);
                    float crownOut = crownRing * crownCrest * crownRibs * 0.92f;
                    x += sx * cosPhi * crownOut;
                    z -= cz * cosPhi * crownOut;
                    y += crownRing * crownCrest * 0.38f;

                    // Subtle millennia-old weathered stone surface erosion (smooth harmonics, never blocky)
                    float erode = 0.14f * Mathf.Sin(x * 0.85f + y * 0.62f) * Mathf.Cos(z * 0.78f)
                                + 0.07f * Mathf.Sin(x * 1.9f - z * 1.6f);
                    // Preserve facial serenity (less erosion directly on eyes/lips)
                    float faceProtect = 1f - 0.72f * faceMask * SS(0.35f, -0.45f, sinPhi);
                    Vector3 pos = new Vector3(x, y, z);
                    pos += pos.normalized * (erode * faceProtect);

                    b.AddVert(pos, new Vector2(u * 2.5f, v * 2.0f), Color.white);
                }
            }

            int stride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a = lat * stride + lon;
                    int bb = a + 1;
                    int d = a + stride;
                    int c = d + 1;
                    // Outward winding check:
                    // At theta=0, phi=0: p=(0,0,-rz). d/dlon = (+dx,0,0), d/dlat = (0,+dy,0).
                    // Cross((d-a)=(0,+1,0), (b-a)=(+1,0,0)) = (0,0,-1) = OUTWARD!
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            return b.ToMesh("M_GodHeadSovereign");
        }

        /// <summary>Second distinct sleeping stone god head with heavy carved temple veil/hood drapery framing a peaceful upturned visage.</summary>
        static Mesh BuildVeiledGodHeadMesh()
        {
            const int lonSegs = 36;
            const int latSegs = 24;
            var b = new Builder();

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = lat / (float)latSegs;
                float phi = (v - 0.5f) * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = lon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);
                    float front = Mathf.Clamp01(cz);
                    float faceMask = SS(0.28f, 0.82f, front);

                    float x = sx * cosPhi * 3.8f;
                    float y = sinPhi * 5.4f;
                    float z = -cz * cosPhi * 4.2f;

                    // Sweeping fluted stone veil wrapping the sides & back of the head
                    float veilMask = 1f - SS(0.35f, 0.72f, front);
                    float veilFolds = 0.65f + 0.35f * Mathf.Cos(theta * 10f + sinPhi * 3.5f);
                    float flare = Mathf.Lerp(1.35f, 0.55f, v) * veilMask * veilFolds;
                    x += sx * cosPhi * flare;
                    z -= cz * cosPhi * flare;

                    // Carved stone brow, serene closed eyes, nose, and lips inside the hooded cowl
                    float brow = Mathf.Exp(-Mathf.Pow((sinPhi - 0.20f) / 0.085f, 2f)) * faceMask;
                    z -= brow * 1.05f;
                    float socket = Mathf.Exp(-Mathf.Pow((sinPhi - 0.06f) / 0.085f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.28f) / 0.14f, 2f)) * faceMask;
                    z += socket * 1.12f;
                    float lid = Mathf.Exp(-Mathf.Pow((sinPhi - 0.055f) / 0.042f, 2f)) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(sx) - 0.28f) / 0.105f, 2f)) * faceMask;
                    z -= lid * 0.66f;
                    float nose = Mathf.Exp(-sx * sx * 42f) * SS(0.24f, 0.12f, sinPhi) * SS(-0.24f, -0.12f, sinPhi) * faceMask;
                    z -= nose * 1.65f;
                    float lips = Mathf.Exp(-Mathf.Pow((sinPhi + 0.36f) / 0.06f, 2f)) * Mathf.Exp(-sx * sx * 14f) * faceMask;
                    z -= lips * 0.58f;

                    // Hood rim ridge framing the sleeping face
                    float hoodRim = Mathf.Exp(-Mathf.Pow((front - 0.58f) / 0.14f, 2f)) * SS(-0.65f, 0.45f, sinPhi);
                    z -= hoodRim * 0.85f;

                    b.AddVert(new Vector3(x, y, z), new Vector2(u * 2.2f, v * 1.8f), Color.white);
                }
            }

            int stride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a = lat * stride + lon;
                    int bb = a + 1;
                    int d = a + stride;
                    int c = d + 1;
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            return b.ToMesh("M_GodHeadVeiled");
        }

        /// <summary>Monumental sunken stone torso & draped collarbone mound that rises and falls with each god's sleeping breath.</summary>
        static Mesh BuildBreathingChestMesh()
        {
            const int lonSegs = 32;
            const int latSegs = 18;
            var b = new Builder();

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = lat / (float)latSegs;
                float phi = (v - 0.35f) * Mathf.PI * 0.72f; // deep buried base to curved upper chest
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = lon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);

                    float x = sx * cosPhi * 11.5f;
                    float y = sinPhi * 5.2f;
                    float z = -cz * cosPhi * 8.2f;

                    // Carved draped stone robe folds & broad shoulder/sternum contours
                    float drapery = 0.42f * Mathf.Sin(x * 0.65f + z * 0.45f) * Mathf.Clamp01(sinPhi + 0.3f);
                    float sternum = 0.55f * Mathf.Exp(-x * x * 0.04f) * Mathf.Clamp01(sinPhi);
                    float shoulderRidge = 0.65f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(x) - 6.8f) / 2.6f, 2f)) * Mathf.Clamp01(sinPhi + 0.1f);
                    y += drapery + sternum + shoulderRidge;

                    b.AddVert(new Vector3(x, y, z), new Vector2(x * 0.09f, z * 0.09f), Color.white);
                }
            }

            int stride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a = lat * stride + lon;
                    int bb = a + 1;
                    int d = a + stride;
                    int c = d + 1;
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            return b.ToMesh("M_GodChestBreathing");
        }

        /// <summary>
        /// Colossal weathered stone forearm & open palm-up sleeping hand emerging from the NW bank
        /// onto the black mirror lake — smooth flat-topped walkable palm and outstretched stone fingers.
        /// </summary>
        static Mesh BuildWalkableArmHandMesh()
        {
            var b = new Builder();

            // Forearm running from local (0, 2.2, 16) down to wrist (0, 0.3, 4)
            Vector3[] armPts =
            {
                new Vector3(0.0f, 3.2f, 17.5f),
                new Vector3(0.3f, 2.1f, 12.5f),
                new Vector3(0.2f, 1.1f, 7.8f),
                new Vector3(0.0f, 0.45f, 3.8f),
            };
            float[] armR = { 3.3f, 2.85f, 2.35f, 1.95f };
            b.AddTube(armPts, armR, 16, 0.14f, fluteAmp: 0.04f, fluteFreq: 6, capStart: true, capEnd: true);

            // Sculpted broad open palm resting gently above the black lake surface (walkable top!)
            const int pLon = 24, pLat = 12;
            int pStart = b.V.Count;
            for (int lat = 0; lat <= pLat; lat++)
            {
                float v = lat / (float)pLat;
                float phi = (v - 0.5f) * Mathf.PI;
                for (int lon = 0; lon <= pLon; lon++)
                {
                    float u = lon / (float)lonSegsSafe(pLon);
                    float th = u * Mathf.PI * 2f;
                    float x = Mathf.Sin(th) * Mathf.Cos(phi) * 4.4f;
                    float rawY = Mathf.Sin(phi);
                    // Flatten top palm gently so the warlock walks smoothly without awkward steep slope
                    float y = rawY > 0f ? rawY * 0.92f : rawY * 1.45f;
                    float z = -Mathf.Cos(th) * Mathf.Cos(phi) * 4.2f;
                    b.AddVert(new Vector3(x, y + 0.15f, z), new Vector2(x * 0.18f, z * 0.18f), Color.white);
                }
            }
            int pStride = pLon + 1;
            for (int lat = 0; lat < pLat; lat++)
            {
                for (int lon = 0; lon < pLon; lon++)
                {
                    int a = pStart + lat * pStride + lon;
                    int bb = a + 1;
                    int d = a + pStride;
                    int c = d + 1;
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            // Five gracefully curling colossal stone fingers extending over the mirror lake
            Vector3[][] fingers =
            {
                // Thumb (extending right-forward)
                new[] { new Vector3(3.4f, 0.35f, 1.0f), new Vector3(5.8f, 0.55f, -0.4f), new Vector3(7.6f, 0.95f, -2.0f) },
                // Index finger (long graceful walkable stone pier reaching out over the black mirror!)
                new[] { new Vector3(2.2f, 0.40f, -3.2f), new Vector3(2.5f, 0.50f, -7.8f), new Vector3(2.7f, 0.65f, -12.4f), new Vector3(2.6f, 1.05f, -15.6f) },
                // Middle finger (longest resting stone ridge)
                new[] { new Vector3(0.4f, 0.40f, -3.6f), new Vector3(0.4f, 0.52f, -8.6f), new Vector3(0.3f, 0.85f, -13.2f), new Vector3(0.2f, 1.55f, -15.8f) },
                // Ring finger (gently curled upward at tip)
                new[] { new Vector3(-1.4f, 0.38f, -3.4f), new Vector3(-1.8f, 0.62f, -7.6f), new Vector3(-2.0f, 1.45f, -11.0f) },
                // Little finger (curled softly)
                new[] { new Vector3(-3.1f, 0.36f, -2.5f), new Vector3(-3.9f, 0.75f, -5.6f), new Vector3(-4.2f, 1.55f, -7.8f) },
            };

            float[][] fRadii =
            {
                new[] { 1.15f, 0.98f, 0.78f },
                new[] { 1.12f, 1.02f, 0.92f, 0.75f },
                new[] { 1.18f, 1.06f, 0.94f, 0.78f },
                new[] { 1.05f, 0.92f, 0.74f },
                new[] { 0.94f, 0.80f, 0.65f },
            };

            for (int f = 0; f < fingers.Length; f++)
                b.AddTube(fingers[f], fRadii[f], 12, 0.2f, fluteAmp: 0.03f, fluteFreq: 4, capStart: true, capEnd: true);

            return b.ToMesh("M_GodWalkableArmHand");
        }

        static int lonSegsSafe(int n) => Mathf.Max(1, n);

        /// <summary>Half-buried colossal stone arm arching gracefully over mossy ground on the eastern terrace.</summary>
        static Mesh BuildArchingArmMesh()
        {
            var b = new Builder();
            Vector3[] pts =
            {
                new Vector3(0f, -1.5f, -8.5f),
                new Vector3(0.4f, 2.2f, -4.5f),
                new Vector3(0.8f, 4.4f, 0.0f),
                new Vector3(0.3f, 3.2f, 4.8f),
                new Vector3(-0.4f, 0.2f, 8.6f),
                new Vector3(-0.8f, -1.6f, 11.2f),
            };
            float[] rad = { 2.6f, 2.3f, 2.0f, 1.85f, 1.65f, 1.35f };
            b.AddTube(pts, rad, 14, 0.14f, fluteAmp: 0.05f, fluteFreq: 5, capStart: true, capEnd: true);
            return b.ToMesh("M_GodArchingArm");
        }

        /// <summary>Gnarled twisting ancient tree roots clutching over stone gods and garden terraces.</summary>
        static Mesh BuildRootClutchMesh()
        {
            var b = new Builder();
            // 4 braided curving root tendrils radiating down and clamping into the soil
            Vector3[][] tendrils =
            {
                new[] { new Vector3(-0.4f, 4.4f, -0.8f), new Vector3(-1.4f, 3.2f, -2.8f), new Vector3(-2.6f, 1.5f, -5.2f), new Vector3(-3.8f, -0.6f, -7.8f) },
                new[] { new Vector3(0.5f, 4.2f, -0.4f),  new Vector3(1.8f, 2.8f, -2.5f),  new Vector3(3.1f, 1.1f, -4.8f),  new Vector3(4.2f, -0.8f, -7.2f) },
                new[] { new Vector3(0.1f, 4.5f, 0.6f),   new Vector3(0.6f, 3.0f, 2.9f),   new Vector3(1.5f, 1.2f, 5.4f),   new Vector3(2.2f, -0.8f, 7.6f) },
                new[] { new Vector3(-0.3f, 3.8f, 0.4f),  new Vector3(-2.0f, 2.4f, 2.1f),  new Vector3(-3.5f, 0.8f, 4.2f),  new Vector3(-4.6f, -0.9f, 6.2f) },
            };
            float[] rad = { 0.62f, 0.48f, 0.34f, 0.16f };
            for (int i = 0; i < tendrils.Length; i++)
                b.AddTube(tendrils[i], rad, 9, 0.35f, fluteAmp: 0.14f, fluteFreq: 4, capStart: true, capEnd: true);

            return b.ToMesh("M_GnarledRootClutch");
        }

        // ---- 3. Overgrown Breathing Garden Hedges (Solid Core + Lacy Botanical Sprig Cloak) ----

        static Mesh BuildHedgeCoreMesh()
        {
            // Organic undulating terraced mossy hedge bank (never a boxy cuboid or single sphere)
            const int lenSegs = 16;
            const int ringSegs = 14;
            var b = new Builder();

            for (int i = 0; i <= lenSegs; i++)
            {
                float t = i / (float)lenSegs; // 0..1 along hedge length (~7.2m)
                float x = (t - 0.5f) * 7.2f;
                float archZ = Mathf.Sin(t * Mathf.PI) * 0.75f;
                float env = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                float endTaper = Mathf.Pow(Mathf.Max(0.02f, env), 0.42f);
                float undulateH = (1.55f + 0.32f * Mathf.Sin(t * Mathf.PI * 3f)) * endTaper;
                float undulateW = (1.35f + 0.24f * Mathf.Cos(t * Mathf.PI * 2.5f)) * endTaper;

                for (int r = 0; r <= ringSegs; r++)
                {
                    float u = r / (float)ringSegs;
                    float ang = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);
                    float bump = 1f + 0.09f * Mathf.Sin(ang * 4f + t * 9f);
                    float pz = archZ + ca * undulateW * bump;
                    float py = (sa * 0.5f + 0.42f) * undulateH * bump;
                    if (py < -0.25f) py = -0.25f;
                    b.AddVert(new Vector3(x, py, pz), new Vector2(t * 2.4f, u * 1.5f), Color.white);
                }
            }

            int stride = ringSegs + 1;
            for (int i = 0; i < lenSegs; i++)
            {
                for (int r = 0; r < ringSegs; r++)
                {
                    int a = i * stride + r;
                    int bb = a + 1;
                    int d = a + stride;
                    int c = d + 1;
                    // Outward winding (+Z at ang=0): Cross(+X, +Y) = +Z
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            return b.ToMesh("M_HedgeCore");
        }

        static Mesh BuildHedgeFoliageMesh()
        {
            // Layered lacy botanical leaf-sprig cards hugging & crowning the organic hedge core
            var b = new Builder();
            var rng = new System.Random(811);

            for (int i = 0; i < 42; i++)
            {
                float t = (i + 0.5f) / 42f;
                float x = (t - 0.5f) * 6.8f;
                float env = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                float archZ = Mathf.Sin(t * Mathf.PI) * 0.75f;
                float ang = (i * 2.39996f) % (Mathf.PI * 2f);
                float sideZ = Mathf.Cos(ang) * 1.15f * Mathf.Pow(Mathf.Max(0.1f, env), 0.45f);
                float hY = (0.35f + (0.5f + 0.5f * Mathf.Sin(ang)) * 1.1f) * Mathf.Pow(Mathf.Max(0.1f, env), 0.45f);

                Vector3 origin = new Vector3(x, hY, archZ + sideZ);
                Vector3 outward = new Vector3((float)(rng.NextDouble() - 0.5) * 0.4f, 0.75f + (float)rng.NextDouble() * 0.5f, sideZ * 0.7f).normalized;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, outward) * Quaternion.Euler((float)rng.NextDouble() * 24f - 12f, (float)rng.NextDouble() * 360f, 0f);
                float w = 1.15f + (float)rng.NextDouble() * 0.55f;
                float l = 1.25f + (float)rng.NextDouble() * 0.55f;
                b.AddBotanicalCard(origin, rot, w, l, 0.28f, tipWeight0: 0.25f, tipWeight1: 1.0f, aoBase: 0.58f);
            }

            return b.ToMesh("M_HedgeFoliage");
        }

        // ---- 4. Real-Silhouette Sculpted Trees & Botanical Plants (ZERO Cones, ZERO Blobs!) ----

        static Vector3[] SampleCurve(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int steps)
        {
            var pts = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float it = 1f - t;
                pts[i] = it * it * it * p0 + 3f * it * it * t * p1 + 3f * it * t * t * p2 + t * t * t * p3;
            }
            return pts;
        }

        static float[] TaperRadii(int count, float rStart, float rEnd, float flareRoot = 0f)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float val = Mathf.Lerp(rStart, rEnd, Mathf.Pow(t, 0.78f));
                if (flareRoot > 0f && t < 0.25f)
                    val += flareRoot * Mathf.Pow(1f - t / 0.25f, 2f);
                r[i] = val;
            }
            return r;
        }

        /// <summary>Ancient Weeping Dusk-Willow: gnarled buttressed trunk, wide weeping boughs, feathery hanging willow curtains.</summary>
        static Mesh BuildWillowTree(out Mesh canopyMesh)
        {
            var wood = new Builder();
            var leaf = new Builder();
            var rng = new System.Random(1031);

            // 5 Flared buttress roots gripping the earth
            for (int r = 0; r < 5; r++)
            {
                float a = r * (Mathf.PI * 2f / 5f) + 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rPts = SampleCurve(
                    dir * 0.25f + Vector3.up * 1.45f,
                    dir * 1.05f + Vector3.up * 0.75f,
                    dir * 1.95f + Vector3.up * 0.15f,
                    dir * 2.85f + Vector3.down * 0.45f, 5);
                wood.AddTube(rPts, TaperRadii(rPts.Length, 0.34f, 0.08f), 7, 0.35f, fluteAmp: 0.1f, fluteFreq: 4);
            }

            // Sweeping leaning ancient willow trunk (height ~6.2m before major crown fork)
            var trunkPts = SampleCurve(
                new Vector3(0f, -0.35f, 0f),
                new Vector3(0.35f, 2.2f, 0.25f),
                new Vector3(0.85f, 4.4f, -0.15f),
                new Vector3(0.55f, 6.4f, -0.25f), 8);
            wood.AddTube(trunkPts, TaperRadii(trunkPts.Length, 0.68f, 0.38f, flareRoot: 0.28f), 10, 0.25f, fluteAmp: 0.08f, fluteFreq: 5);

            Vector3 crownFork = trunkPts[trunkPts.Length - 1];

            // 6 sweeping arched primary limbs + 18 arching secondary twigs + cascading willow frond curtains!
            for (int p = 0; p < 6; p++)
            {
                float a = p * (Mathf.PI * 2f / 6f) + (float)(rng.NextDouble() * 0.38 - 0.19);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = 4.4f + (float)rng.NextDouble() * 1.8f;
                float peakH = 3.2f + (float)rng.NextDouble() * 1.6f;

                var limbPts = SampleCurve(
                    crownFork - Vector3.up * 0.4f,
                    crownFork + dir * (reach * 0.38f) + Vector3.up * (peakH * 0.85f),
                    crownFork + dir * (reach * 0.78f) + Vector3.up * (peakH * 0.95f),
                    crownFork + dir * reach + Vector3.up * (peakH * 0.45f), 6);
                wood.AddTube(limbPts, TaperRadii(limbPts.Length, 0.26f, 0.07f), 7, 0.35f);

                // Secondary forked branches off each primary limb
                for (int sb = 0; sb < 3; sb++)
                {
                    Vector3 anchor = limbPts[2 + sb];
                    float subA = a + (sb - 1) * 0.65f + (float)(rng.NextDouble() * 0.25 - 0.12);
                    Vector3 subDir = new Vector3(Mathf.Cos(subA), 0f, Mathf.Sin(subA));
                    float subLen = 2.4f + (float)rng.NextDouble() * 1.4f;

                    var subPts = SampleCurve(
                        anchor,
                        anchor + subDir * (subLen * 0.45f) + Vector3.up * 0.95f,
                        anchor + subDir * (subLen * 0.85f) + Vector3.up * 0.45f,
                        anchor + subDir * subLen - Vector3.up * 0.35f, 4);
                    wood.AddTube(subPts, TaperRadii(subPts.Length, 0.11f, 0.03f), 5, 0.4f);

                    // Hang graceful crossed weeping willow frond curtains directly from branch tips!
                    for (int k = 1; k < subPts.Length; k++)
                    {
                        Vector3 hangPos = subPts[k];
                        float drapeLen = 3.2f + (float)rng.NextDouble() * 2.1f;
                        float drapeW = 1.6f + (float)rng.NextDouble() * 0.65f;
                        float yaw = (float)(rng.NextDouble() * 360.0);

                        // Crossed hanging curtain pair oriented downward (-Y), flipV=true so top twig is at attachment
                        Quaternion q1 = Quaternion.Euler(180f, yaw, 0f);
                        Quaternion q2 = Quaternion.Euler(180f, yaw + 78f, 0f);
                        leaf.AddBotanicalCard(hangPos, q1, drapeW, drapeLen, 0.32f, tipWeight0: 0.04f, tipWeight1: 1.0f, aoBase: 0.65f, flipV: true);
                        leaf.AddBotanicalCard(hangPos, q2, drapeW * 0.92f, drapeLen * 0.94f, 0.28f, tipWeight0: 0.04f, tipWeight1: 1.0f, aoBase: 0.62f, flipV: true);
                    }
                }
            }

            canopyMesh = leaf.ToMesh("M_WillowCanopy");
            return wood.ToMesh("M_WillowTrunk");
        }

        /// <summary>Gnarled Ancient Temple Yew: crooked dramatic forked boughs with lacy airy horizontal branchlet sprays.</summary>
        static Mesh BuildYewTree(out Mesh canopyMesh)
        {
            var wood = new Builder();
            var leaf = new Builder();
            var rng = new System.Random(2053);

            // 4 braided roots gripping mossy stone
            for (int r = 0; r < 4; r++)
            {
                float a = r * (Mathf.PI * 0.5f) + 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rPts = SampleCurve(
                    dir * 0.2f + Vector3.up * 1.1f,
                    dir * 0.95f + Vector3.up * 0.55f,
                    dir * 1.85f + Vector3.up * 0.1f,
                    dir * 2.5f + Vector3.down * 0.4f, 4);
                wood.AddTube(rPts, TaperRadii(rPts.Length, 0.28f, 0.06f), 6, 0.4f);
            }

            // Twisted S-curved dark trunk (~8.5m tall)
            var trunkPts = SampleCurve(
                new Vector3(0f, -0.35f, 0f),
                new Vector3(-0.65f, 2.6f, 0.45f),
                new Vector3(0.55f, 5.6f, -0.35f),
                new Vector3(0.15f, 8.6f, 0.15f), 8);
            wood.AddTube(trunkPts, TaperRadii(trunkPts.Length, 0.52f, 0.16f, flareRoot: 0.22f), 9, 0.28f, fluteAmp: 0.10f, fluteFreq: 5);

            // 7 asymmetrical gnarled reaching boughs rising from mid-to-upper trunk
            for (int p = 0; p < 7; p++)
            {
                float hFrac = 0.42f + (p / 6f) * 0.55f;
                int idx = Mathf.Clamp(Mathf.RoundToInt(hFrac * (trunkPts.Length - 1)), 2, trunkPts.Length - 1);
                Vector3 origin = trunkPts[idx];
                float a = p * 2.39996f + 0.3f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = Mathf.Lerp(4.2f, 2.4f, hFrac) + (float)rng.NextDouble() * 0.8f;
                float lift = Mathf.Lerp(1.2f, 2.2f, hFrac);

                var limbPts = SampleCurve(
                    origin,
                    origin + dir * (reach * 0.4f) + Vector3.up * (lift * 0.4f),
                    origin + dir * (reach * 0.78f) + Vector3.up * (lift * 0.95f),
                    origin + dir * reach + Vector3.up * (lift * 0.85f), 5);
                wood.AddTube(limbPts, TaperRadii(limbPts.Length, 0.20f * (1.2f - hFrac * 0.5f), 0.045f), 6, 0.35f);

                // Forked secondary boughs & layered lacy yew-branchlet sprays (NEVER blobs!)
                for (int sb = 0; sb < 3; sb++)
                {
                    Vector3 anchor = limbPts[2 + sb];
                    float subA = a + (sb - 1) * 0.78f;
                    Vector3 subDir = new Vector3(Mathf.Cos(subA), 0.22f, Mathf.Sin(subA)).normalized;
                    float subLen = 1.6f + (float)rng.NextDouble() * 1.0f;
                    Vector3 end = anchor + subDir * subLen;
                    wood.AddTube(new[] { anchor, Vector3.Lerp(anchor, end, 0.5f) + Vector3.up * 0.25f, end }, new[] { 0.075f, 0.05f, 0.025f }, 5, 0.4f);

                    // 3 fanned airy botanical branchlet sprays per terminal fork
                    for (int f = -1; f <= 1; f++)
                    {
                        Vector3 sprayDir = Quaternion.Euler(-12f + f * 10f, f * 38f, 0f) * subDir;
                        Quaternion rot = Quaternion.FromToRotation(Vector3.up, sprayDir) * Quaternion.Euler(0f, f * 35f + (float)rng.NextDouble() * 40f, 0f);
                        float fw = 1.85f + (float)rng.NextDouble() * 0.55f;
                        float fl = 2.05f + (float)rng.NextDouble() * 0.55f;
                        leaf.AddBotanicalCard(Vector3.Lerp(anchor, end, 0.65f), rot, fw, fl, 0.36f, tipWeight0: 0.08f, tipWeight1: 0.95f, aoBase: 0.56f);
                    }
                }
            }

            canopyMesh = leaf.ToMesh("M_YewCanopy");
            return wood.ToMesh("M_YewTrunk");
        }

        /// <summary>Monumental Ancient Dusk-Oak sentinel framing the garden ridges with grand forked limbs & lacy canopies.</summary>
        static Mesh BuildOakTree(out Mesh canopyMesh)
        {
            var wood = new Builder();
            var leaf = new Builder();
            var rng = new System.Random(3089);

            for (int r = 0; r < 6; r++)
            {
                float a = r * (Mathf.PI * 2f / 6f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rPts = SampleCurve(dir * 0.3f + Vector3.up * 1.6f, dir * 1.3f + Vector3.up * 0.8f, dir * 2.4f + Vector3.up * 0.1f, dir * 3.4f + Vector3.down * 0.5f, 5);
                wood.AddTube(rPts, TaperRadii(rPts.Length, 0.42f, 0.09f), 7, 0.3f, fluteAmp: 0.12f, fluteFreq: 4);
            }

            var trunkPts = SampleCurve(
                new Vector3(0f, -0.45f, 0f),
                new Vector3(0.45f, 2.8f, -0.25f),
                new Vector3(-0.35f, 5.8f, 0.35f),
                new Vector3(0.10f, 8.2f, 0.10f), 8);
            wood.AddTube(trunkPts, TaperRadii(trunkPts.Length, 0.85f, 0.42f, flareRoot: 0.34f), 10, 0.22f, fluteAmp: 0.09f, fluteFreq: 6);

            Vector3 fork = trunkPts[trunkPts.Length - 1];
            for (int p = 0; p < 6; p++)
            {
                float a = p * (Mathf.PI * 2f / 6f) + 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = 5.2f + (float)rng.NextDouble() * 1.6f;
                float lift = 3.4f + (float)rng.NextDouble() * 1.8f;

                var limbPts = SampleCurve(
                    fork - Vector3.up * 0.5f,
                    fork + dir * (reach * 0.38f) + Vector3.up * (lift * 0.55f),
                    fork + dir * (reach * 0.78f) + Vector3.up * (lift * 0.95f),
                    fork + dir * reach + Vector3.up * (lift * 0.85f), 6);
                wood.AddTube(limbPts, TaperRadii(limbPts.Length, 0.32f, 0.08f), 7, 0.3f);

                for (int sb = 0; sb < 3; sb++)
                {
                    Vector3 anc = limbPts[2 + sb];
                    float sa = a + (sb - 1) * 0.72f;
                    Vector3 sDir = new Vector3(Mathf.Cos(sa), 0.34f, Mathf.Sin(sa)).normalized;
                    float sLen = 2.3f + (float)rng.NextDouble() * 1.1f;
                    Vector3 sEnd = anc + sDir * sLen;
                    wood.AddTube(new[] { anc, Vector3.Lerp(anc, sEnd, 0.5f) + Vector3.up * 0.35f, sEnd }, new[] { 0.12f, 0.075f, 0.03f }, 5, 0.35f);

                    for (int f = 0; f < 4; f++)
                    {
                        float yaw = sa * Mathf.Rad2Deg + (f - 1.5f) * 44f;
                        Quaternion q = Quaternion.Euler(38f + (float)rng.NextDouble() * 24f, yaw, 0f);
                        float fw = 2.3f + (float)rng.NextDouble() * 0.7f;
                        float fl = 2.5f + (float)rng.NextDouble() * 0.7f;
                        leaf.AddBotanicalCard(Vector3.Lerp(anc, sEnd, 0.55f + f * 0.12f), q, fw, fl, 0.45f, tipWeight0: 0.1f, tipWeight1: 0.9f, aoBase: 0.52f);
                    }
                }
            }

            canopyMesh = leaf.ToMesh("M_OakCanopy");
            return wood.ToMesh("M_OakTrunk");
        }

        static Mesh BuildFernClusterMesh()
        {
            var b = new Builder();
            const int fronds = 9;
            for (int i = 0; i < fronds; i++)
            {
                float yaw = i * (360f / fronds) + (i % 2) * 14f;
                float tilt = i < 5 ? 54f : 32f;
                float len = i < 5 ? 1.32f : 0.96f;
                float wid = i < 5 ? 0.58f : 0.44f;
                Quaternion rot = Quaternion.Euler(tilt, yaw, 0f);
                b.AddBotanicalCard(new Vector3(0f, 0.04f, 0f), rot, wid, len, 0.42f, tipWeight0: 0.04f, tipWeight1: 0.95f, aoBase: 0.45f);
            }
            return b.ToMesh("M_FernCluster");
        }

        static Mesh BuildReedClusterMesh()
        {
            var b = new Builder();
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 45f;
                Vector3 off = new Vector3(Mathf.Cos(i * 1.7f) * 0.22f, -0.05f, Mathf.Sin(i * 1.7f) * 0.22f);
                b.AddBotanicalCard(off, Quaternion.Euler(4f, yaw, 0f), 1.35f, 1.85f + (i % 2) * 0.35f, 0.22f, tipWeight0: 0.02f, tipWeight1: 1.0f, aoBase: 0.52f);
            }
            return b.ToMesh("M_ReedCluster");
        }

        // ---- 5. Strange Reactive Night-Flowers (Sculpted Hinged Petals & Glowing Cores) ----

        static Mesh BuildMoonbloomStemMesh()
        {
            var b = new Builder();
            // Graceful S-curved tall stalk (1.28m tall — human-scale beside the 1.8m warlock!)
            var pts = SampleCurve(
                new Vector3(0f, -0.05f, 0f),
                new Vector3(0.08f, 0.42f, 0.04f),
                new Vector3(-0.06f, 0.90f, -0.03f),
                new Vector3(0.0f, 1.28f, 0.0f), 8);
            b.AddTube(pts, TaperRadii(pts.Length, 0.055f, 0.032f), 8, 1.0f, capStart: false, capEnd: true);

            // Sculpted 6-lobed chalice calyx cup at top of stem (y = 1.28)
            Vector3 top = new Vector3(0f, 1.26f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f;
                b.AddBotanicalCard(top, Quaternion.Euler(42f, yaw, 0f), 0.14f, 0.24f, 0.06f, 0.1f, 0.4f, 0.7f);
            }
            // 3 graceful basal curved ribbon leaves
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f + 24f;
                b.AddBotanicalCard(new Vector3(0f, 0.05f, 0f), Quaternion.Euler(52f, yaw, 0f), 0.20f, 0.65f, 0.24f, 0.05f, 0.6f, 0.6f);
            }

            return b.ToMesh("M_MoonbloomStem");
        }

        static Mesh BuildOrchidBaseMesh()
        {
            var b = new Builder();
            // Short sculpted dark-emerald stem (0.42m tall) + 5 broad curved dark basal leaves
            var pts = SampleCurve(new Vector3(0f, -0.04f, 0f), new Vector3(0.03f, 0.16f, 0.02f), new Vector3(-0.02f, 0.30f, -0.01f), new Vector3(0f, 0.42f, 0f), 5);
            b.AddTube(pts, TaperRadii(pts.Length, 0.06f, 0.045f), 8, 1.0f);
            for (int i = 0; i < 5; i++)
            {
                float yaw = i * 72f;
                b.AddBotanicalCard(new Vector3(0f, 0.04f, 0f), Quaternion.Euler(64f, yaw, 0f), 0.34f, 0.74f, 0.28f, 0.05f, 0.5f, 0.55f);
            }
            return b.ToMesh("M_OrchidBase");
        }

        /// <summary>Smoothly sculpted, cupped, pointed botanical petal hinged at local origin (0,0,0), growing upward +Y.</summary>
        static Mesh BuildPetalMesh(float length, float maxWidth, float cupDepth)
        {
            const int rows = 7;
            const int cols = 4;
            var b = new Builder();

            // Double-sided thin sculpted petal (front & back faces with smooth normals)
            for (int face = 0; face < 2; face++)
            {
                float sideOffset = face == 0 ? 0.004f : -0.004f;
                int start = b.V.Count;
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    float widthEnv = Mathf.Sin(Mathf.Pow(v, 0.72f) * Mathf.PI);
                    float w = maxWidth * (0.14f + 0.86f * widthEnv);
                    float y = v * length;
                    float curveZ = Mathf.Sin(v * Mathf.PI) * cupDepth - v * v * (cupDepth * 0.65f);

                    for (int c = 0; c <= cols; c++)
                    {
                        float u = c / (float)cols;
                        float nx = u * 2f - 1f;
                        float x = nx * w;
                        // Concave scoop inward toward flower heart (-Z)
                        float scoop = (1f - nx * nx) * cupDepth * 0.55f * widthEnv;
                        b.AddVert(new Vector3(x, y, curveZ + scoop + sideOffset), new Vector2(u, v), Color.white);
                    }
                }

                int stride = cols + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int a = start + r * stride + c;
                        int bb = a + 1;
                        int d = a + stride;
                        int e = d + 1;
                        if (face == 0) b.AddQuad(a, d, e, bb);
                        else b.AddQuad(a, bb, e, d);
                    }
                }
            }

            return b.ToMesh("M_ReactivePetal");
        }

        static Mesh BuildFlowerCoreMesh(float radius, float height)
        {
            var b = new Builder();
            // Sculpted teardrop bioluminescent heart + 6 delicate radiating glowing stamen filaments
            const int lon = 12, lat = 8;
            int start = b.V.Count;
            for (int j = 0; j <= lat; j++)
            {
                float v = j / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI;
                for (int i = 0; i <= lon; i++)
                {
                    float u = i / (float)lon;
                    float th = u * Mathf.PI * 2f;
                    float r = radius * Mathf.Cos(phi) * Mathf.Lerp(1.1f, 0.55f, v);
                    b.AddVert(new Vector3(Mathf.Sin(th) * r, (v) * height, -Mathf.Cos(th) * r), new Vector2(u, v), Color.white);
                }
            }
            int stride = lon + 1;
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = start + j * stride + i;
                    b.AddTri(a, a + stride, a + stride + 1);
                    b.AddTri(a, a + stride + 1, a + 1);
                }

            for (int s = 0; s < 6; s++)
            {
                float a = s * (Mathf.PI * 2f / 6f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var pts = SampleCurve(Vector3.up * (height * 0.25f), dir * (radius * 0.9f) + Vector3.up * (height * 0.7f), dir * (radius * 1.4f) + Vector3.up * (height * 1.05f), dir * (radius * 1.65f) + Vector3.up * (height * 1.25f), 4);
                b.AddTube(pts, new[] { 0.014f, 0.010f, 0.008f, 0.018f, 0.022f }, 6, 1f);
            }
            return b.ToMesh("M_FlowerCore");
        }

        // ---- 6. Obsidian Return Portal Arch, Empty Lore Stone Plinths, Smooth Boulders, Light Shafts ----

        /// <summary>Gothic pointed obsidian lancet portal arch matching the castle portal silhouette & scale (3.6m wide, 5.8m tall).</summary>
        static Mesh BuildReturnPortalArchMesh()
        {
            var b = new Builder();

            // Circular stepped mossy stone dais beneath the arch (radius 3.4m, height 0.36m)
            var daisPts = new[] { new Vector3(0f, -0.45f, 0f), new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.24f, 0f), new Vector3(0f, 0.30f, 0f) };
            var daisR = new[] { 3.9f, 3.65f, 3.35f, 3.10f };
            b.AddTube(daisPts, daisR, 28, 0.4f, fluteAmp: 0.015f, fluteFreq: 12, capStart: false, capEnd: true);

            // Two pointed gothic lancet arch halves sweeping smoothly from left & right plinths to apex at y=5.95m
            for (int side = -1; side <= 1; side += 2)
            {
                const int segs = 22;
                var pts = new Vector3[segs + 1];
                var rads = new float[segs + 1];
                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    if (t <= 0.52f)
                    {
                        float k = t / 0.52f;
                        pts[i] = new Vector3(side * Mathf.Lerp(2.15f, 1.98f, k), Mathf.Lerp(0.10f, 3.65f, k), 0f);
                        rads[i] = Mathf.Lerp(0.56f, 0.44f, k);
                    }
                    else
                    {
                        float k = (t - 0.52f) / 0.48f;
                        float ang = k * Mathf.PI * 0.5f;
                        float x = side * 1.98f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 1.15f);
                        float y = 3.65f + 2.38f * Mathf.Sin(ang) + k * 0.22f;
                        pts[i] = new Vector3(x, y, 0f);
                        rads[i] = Mathf.Lerp(0.44f, 0.36f, k);
                    }
                }
                b.AddTube(pts, rads, 14, 0.35f, fluteAmp: 0.10f, fluteFreq: 7, capStart: true, capEnd: true);

                // Inner gothic rib molding
                var innerPts = new Vector3[pts.Length];
                var innerR = new float[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    innerPts[i] = pts[i] + new Vector3(-side * 0.24f, -0.05f, 0f);
                    innerR[i] = rads[i] * 0.48f;
                }
                b.AddTube(innerPts, innerR, 10, 0.45f, capStart: true, capEnd: true);
            }

            // Carved obsidian spire finial at apex (y = 6.1..7.35m)
            b.AddTube(
                new[] { new Vector3(0f, 5.95f, 0f), new Vector3(0f, 6.45f, 0f), new Vector3(0f, 7.25f, 0f) },
                new[] { 0.46f, 0.28f, 0.04f }, 10, 0.4f, fluteAmp: 0.08f, fluteFreq: 6);

            return b.ToMesh("M_ReturnPortalArch");
        }

        static Mesh BuildReturnPortalVortexMesh()
        {
            // Lancet-shaped smooth vortex disc sitting cleanly inside the obsidian arch opening
            const int segs = 32;
            var b = new Builder();
            int center = b.AddVert(new Vector3(0f, 2.85f, 0f), new Vector2(0.5f, 0.5f), Color.white);

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ang = t * Mathf.PI * 2f;
                float sx = Mathf.Sin(ang);
                float cy = Mathf.Cos(ang);
                float x = sx * 1.74f;
                float y;
                if (cy >= 0f)
                    y = 2.85f + Mathf.Pow(Mathf.Max(0f, cy), 0.78f) * 2.95f; // pointed gothic apex
                else
                    y = 2.85f + cy * 2.55f;

                if (y < 0.30f) y = 0.30f;
                b.AddVert(new Vector3(x, y, 0f), new Vector2(0.5f + sx * 0.5f, 0.5f + cy * 0.5f), Color.white);
            }

            for (int i = 0; i < segs; i++)
            {
                b.AddTri(center, 1 + i, 2 + i);
                b.AddTri(center, 2 + i, 1 + i);
            }

            return b.ToMesh("M_ReturnPortalVortex");
        }

        /// <summary>Quiet empty circular mossy carved basalt dais with a recessed empty socket waiting for a future lore stone.</summary>
        static Mesh BuildLoreStonePlinthMesh()
        {
            var b = new Builder();
            // Smooth bevelled circular stone ring-plinth with recessed empty center socket
            const int segs = 24;
            Vector2[] profile =
            {
                new Vector2(1.42f, -0.35f),
                new Vector2(1.32f, 0.14f),
                new Vector2(1.12f, 0.28f),
                new Vector2(0.76f, 0.32f),
                new Vector2(0.58f, 0.32f),
                new Vector2(0.52f, 0.14f), // empty recessed slot rim
                new Vector2(0.01f, 0.12f), // empty socket floor
            };

            int start = b.V.Count;
            for (int p = 0; p < profile.Length; p++)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float wear = 1f + 0.025f * Mathf.Sin(ang * 5f + p);
                    float r = profile[p].x * wear;
                    float y = profile[p].y;
                    b.AddVert(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r), new Vector2(u * 2f, p * 0.22f), Color.white);
                }
            }

            int stride = segs + 1;
            for (int p = 0; p < profile.Length - 1; p++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = start + p * stride + s;
                    int bb = a + 1;
                    int d = a + stride;
                    int c = d + 1;
                    b.AddTri(a, d, c);
                    b.AddTri(a, c, bb);
                }
            }

            return b.ToMesh("M_LoreStonePlinth");
        }

        static Mesh BuildSmoothBoulderMesh(int seed, Vector3 scale)
        {
            const int lon = 18, lat = 12;
            var b = new Builder();
            float s1 = seed * 0.37f, s2 = seed * 0.71f;

            for (int j = 0; j <= lat; j++)
            {
                float v = j / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI;
                for (int i = 0; i <= lon; i++)
                {
                    float u = i / (float)lon;
                    float th = u * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(phi), Mathf.Sin(phi), -Mathf.Cos(th) * Mathf.Cos(phi));
                    float disp = 1f
                        + 0.16f * Mathf.Sin(d.x * 2.4f + s1) * Mathf.Cos(d.z * 2.1f + s2)
                        + 0.09f * Mathf.Cos(d.y * 3.2f - d.x * 2.7f + s1)
                        + 0.05f * Mathf.Sin((d.x + d.y + d.z) * 4.5f);
                    // Slightly flatten underside so rocks sit naturally nested in moss
                    if (d.y < -0.2f) disp *= 0.85f;
                    Vector3 p = Vector3.Scale(d * disp, scale);
                    b.AddVert(p, new Vector2(u * 2f, v * 1.5f), Color.white);
                }
            }

            int stride = lon + 1;
            for (int j = 0; j < lat; j++)
            {
                for (int i = 0; i < lon; i++)
                {
                    int a = j * stride + i;
                    b.AddTri(a, a + stride, a + stride + 1);
                    b.AddTri(a, a + stride + 1, a + 1);
                }
            }

            return b.ToMesh("M_SmoothBoulder");
        }

        static Mesh BuildStepSlabMesh()
        {
            // Rounded worn ancient garden flagstone step (never a sharp cube!)
            var b = new Builder();
            const int segs = 20;
            Vector2[] ring =
            {
                new Vector2(1.05f, -0.22f),
                new Vector2(1.02f, 0.06f),
                new Vector2(0.92f, 0.18f),
                new Vector2(0.01f, 0.20f),
            };
            int start = b.V.Count;
            for (int p = 0; p < ring.Length; p++)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float r = ring[p].x * (1f + 0.04f * Mathf.Sin(ang * 3f));
                    float px = Mathf.Cos(ang) * r * 2.1f;
                    float pz = Mathf.Sin(ang) * r * 0.78f;
                    b.AddVert(new Vector3(px, ring[p].y, pz), new Vector2(px * 0.28f + 0.5f, pz * 0.28f + 0.5f), Color.white);
                }
            }
            int stride = segs + 1;
            for (int p = 0; p < ring.Length - 1; p++)
                for (int s = 0; s < segs; s++)
                {
                    int a = start + p * stride + s;
                    b.AddTri(a, a + stride, a + stride + 1);
                    b.AddTri(a, a + stride + 1, a + 1);
                }
            return b.ToMesh("M_StepSlab");
        }

        static Mesh BuildCurvedParapetMesh()
        {
            // Weathered low curved garden balustrade rail & carved scroll posts (human scale: 1.05m high)
            var b = new Builder();
            var railPts = SampleCurve(
                new Vector3(-3.2f, 0.88f, -0.45f),
                new Vector3(-1.1f, 0.96f, 0.18f),
                new Vector3(1.1f, 0.96f, 0.18f),
                new Vector3(3.2f, 0.86f, -0.45f), 10);
            b.AddTube(railPts, TaperRadii(railPts.Length, 0.24f, 0.24f), 10, 0.35f, fluteAmp: 0.06f, fluteFreq: 4, capStart: true, capEnd: true);

            // 3 lathed weathered stone balusters supporting the curved rail
            float[] xs = { -2.8f, 0f, 2.8f };
            float[] zs = { -0.35f, 0.14f, -0.35f };
            for (int i = 0; i < 3; i++)
            {
                b.AddTube(
                    new[]
                    {
                        new Vector3(xs[i], -0.35f, zs[i]),
                        new Vector3(xs[i], 0.15f, zs[i]),
                        new Vector3(xs[i], 0.52f, zs[i]),
                        new Vector3(xs[i], 0.88f, zs[i]),
                        new Vector3(xs[i], 1.12f, zs[i]),
                    },
                    new[] { 0.36f, 0.30f, 0.22f, 0.28f, 0.18f }, 10, 0.45f, capStart: false, capEnd: true);
            }
            return b.ToMesh("M_GardenParapet");
        }

        static Mesh BuildLightShaftMesh()
        {
            const int segs = 16;
            const float h = 24f;
            const float rTop = 1.6f;
            const float rBot = 6.2f;
            var b = new Builder();

            for (int r = 0; r <= 1; r++)
            {
                float v = r;
                float y = (1f - v) * h;
                float rad = Mathf.Lerp(rTop, rBot, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    b.AddVert(new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad), new Vector2(u, v), Color.white);
                }
            }
            int stride = segs + 1;
            for (int s = 0; s < segs; s++)
            {
                int a = s;
                int bb = s + 1;
                int d = stride + s;
                int c = d + 1;
                b.AddTri(a, d, c);
                b.AddTri(a, c, bb);
            }
            return b.ToMesh("M_DuskLightShaft");
        }

        static Mesh BuildFlagstoneDiskMesh()
        {
            // Organic rounded stepping stone embedded in moss paths
            const int segs = 16;
            var b = new Builder();
            Vector2[] prof = { new Vector2(1.05f, -0.18f), new Vector2(1.0f, 0.04f), new Vector2(0.86f, 0.12f), new Vector2(0.01f, 0.14f) };
            int start = b.V.Count;
            for (int p = 0; p < prof.Length; p++)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float warp = 1f + 0.11f * Mathf.Sin(ang * 3f + 0.7f) + 0.06f * Mathf.Cos(ang * 5f);
                    float r = prof[p].x * warp;
                    float px = Mathf.Cos(ang) * r;
                    float pz = Mathf.Sin(ang) * r * 0.85f;
                    b.AddVert(new Vector3(px, prof[p].y, pz), new Vector2(px * 0.42f + 0.5f, pz * 0.42f + 0.5f), Color.white);
                }
            }
            int stride = segs + 1;
            for (int p = 0; p < prof.Length - 1; p++)
                for (int s = 0; s < segs; s++)
                {
                    int a = start + p * stride + s;
                    b.AddTri(a, a + stride, a + stride + 1);
                    b.AddTri(a, a + stride + 1, a + 1);
                }
            return b.ToMesh("M_FlagstoneDisk");
        }

        /// <summary>
        /// Saves or updates a Mesh asset cleanly by clearing and copying vertex/normal/UV/color/triangle
        /// arrays explicitly so GPU vertex buffers are never stale across rebuilds.
        /// </summary>
        static Mesh SaveMesh(string name, Mesh fresh, bool generateUV2)
        {
            if (generateUV2)
                Unwrapping.GenerateSecondaryUVSet(fresh);

            string assetPath = MeshFolder + "/" + name + ".mesh";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = fresh.indexFormat;
                existing.SetVertices(fresh.vertices);
                existing.SetNormals(fresh.normals);
                existing.SetTangents(fresh.tangents);
                existing.SetUVs(0, fresh.uv);
                if (fresh.uv2 != null && fresh.uv2.Length > 0)
                    existing.SetUVs(1, fresh.uv2);
                if (fresh.colors != null && fresh.colors.Length > 0)
                    existing.SetColors(fresh.colors);
                existing.SetTriangles(fresh.triangles, 0, true);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(fresh);
                return existing;
            }

            AssetDatabase.CreateAsset(fresh, assetPath);
            return fresh;
        }
    }
}
#endif
