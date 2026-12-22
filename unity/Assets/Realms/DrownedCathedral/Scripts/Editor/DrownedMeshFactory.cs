#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral.Editor
{
    /// <summary>
    /// Procedural smooth low-poly mesh factory for The Drowned Cathedral.
    /// Every mesh is built from lathed profiles, spline-swept ribs, smooth contoured terrain,
    /// pointed gothic arches, and sculpted shells — strictly zero cubes, voxels, or blocky shapes.
    /// </summary>
    public static class DrownedMeshFactory
    {
        public struct MeshBundle
        {
            public Mesh NaveFloor;
            public Mesh WaterSurface;
            public Mesh OuterBasaltShell;
            public Mesh GothicPier;
            public Mesh PointedArchRib;
            public Mesh VaultRibSpan;
            public Mesh LancetFrame;
            public Mesh BrokenGlassShard;
            public Mesh RoseWindowTracery;
            public Mesh RoseWindowGlass;
            public Mesh CathedralBell;
            public Mesh CurvedPew;
            public Mesh AltarDais;
            public Mesh AltarTable;
            public Mesh OrganPipes;
            public Mesh PortalArch;
            public Mesh PortalVeil;
            public Mesh LightShaft;
            public Mesh CryptVaultRoom;
            public Mesh CryptStairStep;
            public Mesh CryptDoorSlab;
            public Mesh Sarcophagus;
            public Mesh RelicCrystal;
            public Mesh ChoirOrb;
            public Mesh AbyssalShade;
            public Mesh SteppingDais;
            public Mesh GlowRing;
        }

        public static MeshBundle GenerateAll(string meshDir)
        {
            Directory.CreateDirectory(meshDir);
            var b = new MeshBundle
            {
                NaveFloor        = SaveMesh(meshDir, "M_NaveBasinFloor",     BuildNaveFloor()),
                WaterSurface     = SaveMesh(meshDir, "M_WaterSurface",       BuildWaterSurface()),
                OuterBasaltShell = SaveMesh(meshDir, "M_OuterBasaltShell",   BuildOuterBasaltShell()),
                GothicPier       = SaveMesh(meshDir, "M_GothicPier",         BuildGothicPier()),
                PointedArchRib   = SaveMesh(meshDir, "M_PointedArchRib",     BuildPointedArchRib(7.5f, 5.2f, 0.42f)),
                VaultRibSpan     = SaveMesh(meshDir, "M_VaultRibSpan",       BuildPointedArchRib(18.5f, 9.4f, 0.36f)),
                LancetFrame      = SaveMesh(meshDir, "M_LancetWindowFrame",  BuildPointedArchRib(3.6f, 8.8f, 0.28f)),
                BrokenGlassShard = SaveMesh(meshDir, "M_BrokenGlassShard",   BuildBrokenGlassShard()),
                RoseWindowTracery= SaveMesh(meshDir, "M_GreatRoseTracery",   BuildRoseWindowTracery()),
                RoseWindowGlass  = SaveMesh(meshDir, "M_GreatRoseGlass",     BuildRoseWindowGlass()),
                CathedralBell    = SaveMesh(meshDir, "M_CathedralBell",      BuildCathedralBell()),
                CurvedPew        = SaveMesh(meshDir, "M_CurvedStonePew",     BuildCurvedPew()),
                AltarDais        = SaveMesh(meshDir, "M_AltarDais",          BuildAltarDais()),
                AltarTable       = SaveMesh(meshDir, "M_AltarTable",         BuildAltarTable()),
                OrganPipes       = SaveMesh(meshDir, "M_OrganPipes",         BuildOrganPipes()),
                PortalArch       = SaveMesh(meshDir, "M_PortalArch",         BuildPortalArch()),
                PortalVeil       = SaveMesh(meshDir, "M_PortalVeil",         BuildPortalVeil()),
                LightShaft       = SaveMesh(meshDir, "M_LightShaft",         BuildLightShaft()),
                CryptVaultRoom   = SaveMesh(meshDir, "M_CryptVaultRoom",     BuildCryptVaultRoom()),
                CryptStairStep   = SaveMesh(meshDir, "M_CryptStairStep",     BuildCryptStairStep()),
                CryptDoorSlab    = SaveMesh(meshDir, "M_CryptDoorSlab",      BuildCryptDoorSlab()),
                Sarcophagus      = SaveMesh(meshDir, "M_Sarcophagus",        BuildSarcophagus()),
                RelicCrystal     = SaveMesh(meshDir, "M_RelicCrystal",       BuildRelicCrystal()),
                ChoirOrb         = SaveMesh(meshDir, "M_ChoirOrb",           BuildChoirOrb()),
                AbyssalShade     = SaveMesh(meshDir, "M_AbyssalShade",       BuildAbyssalShade()),
                SteppingDais     = SaveMesh(meshDir, "M_SteppingDais",       BuildSteppingDais()),
                GlowRing         = SaveMesh(meshDir, "M_GlowRing",           BuildTorus(1.65f, 0.085f, 28, 10))
            };
            return b;
        }

        static Mesh SaveMesh(string dir, string name, Mesh mesh)
        {
            mesh.name = name;
            mesh.RecalculateBounds();
            string path = Path.Combine(dir, name + ".asset");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        // Smooth contoured height function for the cathedral nave floor + dry narthex + sunken bell basin + raised apse
        public static float NaveHeight(float x, float z)
        {
            // Narthex dry threshold at south end (z <= -22 -> Y = 1.6)
            float narthex = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-18.5f, -24.5f, z)) * 1.6f;

            // Raised sanctuary apse platform at north end (z >= 33 -> Y = 1.75)
            float apseRadial = Mathf.Sqrt(x * x * 0.45f + Mathf.Pow(Mathf.Max(0f, 38f - z), 2f));
            float apse = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(8.5f, 13.5f, apseRadial)) * 1.75f;

            // Sunken central bell basin around (0, 10) where underwater bells rest visibly beneath water (Y = -1.75m)
            float basinDist = Mathf.Sqrt(x * x * 0.9f + Mathf.Pow((z - 10f) * 0.72f, 2f));
            float basin = -1.75f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(3.2f, 9.8f, basinDist));

            // Gentle organic flagstone undulation along side aisles
            float gentleRoll = Mathf.Sin(x * 0.22f) * Mathf.Cos(z * 0.17f) * 0.09f;
            // Side aisle curb rises gently at |x| > 12.5
            float sideRise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11.5f, 17.5f, Mathf.Abs(x))) * 1.15f;

            return narthex + apse + basin + sideRise + gentleRoll;
        }

        static Mesh BuildNaveFloor()
        {
            int nx = 48, nz = 76;
            float minX = -20f, maxX = 20f, minZ = -38f, maxZ = 52f;
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(nx * nz * 6);

            for (int iz = 0; iz <= nz; iz++)
            {
                float tz = iz / (float)nz;
                float z = Mathf.Lerp(minZ, maxZ, tz);
                for (int ix = 0; ix <= nx; ix++)
                {
                    float tx = ix / (float)nx;
                    float x = Mathf.Lerp(minX, maxX, tx);
                    float y = NaveHeight(x, z);

                    // Leave clean circular opening on east apse crypt stairwell (x in [8.5, 13.5], z in [32, 37.5])
                    int idx = iz * (nx + 1) + ix;
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(x * 0.16f, z * 0.16f);
                }
            }

            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    float cx = Mathf.Lerp(minX, maxX, (ix + 0.5f) / nx);
                    float cz = Mathf.Lerp(minZ, maxZ, (iz + 0.5f) / nz);
                    // Open smooth cutout for the hidden crypt stair shaft behind the east apse organ pipes
                    float dxHole = cx - 10.6f;
                    float dzHole = cz - 34.4f;
                    if (dxHole * dxHole + dzHole * dzHole < 5.6f) continue;

                    int a = iz * (nx + 1) + ix;
                    int b = a + 1;
                    int c = a + (nx + 1);
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildWaterSurface()
        {
            int nx = 44, nz = 60;
            float minX = -19.5f, maxX = 19.5f, minZ = -24f, maxZ = 42f;
            var verts = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(nx * nz * 6);

            for (int iz = 0; iz <= nz; iz++)
            {
                float z = Mathf.Lerp(minZ, maxZ, iz / (float)nz);
                for (int ix = 0; ix <= nx; ix++)
                {
                    float x = Mathf.Lerp(minX, maxX, ix / (float)nx);
                    int idx = iz * (nx + 1) + ix;
                    verts[idx] = new Vector3(x, 0f, z);
                    uvs[idx] = new Vector2(ix / (float)nx, iz / (float)nz);
                }
            }
            for (int iz = 0; iz < nz; iz++)
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    float cx = Mathf.Lerp(minX, maxX, (ix + 0.5f) / nx);
                    float cz = Mathf.Lerp(minZ, maxZ, (iz + 0.5f) / nz);
                    float dxHole = cx - 10.6f;
                    float dzHole = cz - 34.4f;
                    if (dxHole * dxHole + dzHole * dzHole < 6.5f) continue;

                    int a = iz * (nx + 1) + ix;
                    int b = a + 1;
                    int c = a + (nx + 1);
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildOuterBasaltShell()
        {
            // Smooth ring of organic sea-eroded dark basalt crags enclosing the cathedral ruin
            int rings = 10, segs = 48;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float tr = r / (float)rings;
                float radius = Mathf.Lerp(32f, 92f, tr);
                for (int s = 0; s <= segs; s++)
                {
                    float ts = s / (float)segs;
                    float ang = ts * Mathf.PI * 2f;
                    float crag = Mathf.Sin(ang * 5f + tr * 3f) * 4.5f + Mathf.Cos(ang * 9f - tr * 2f) * 2.2f;
                    float rad = radius + crag * tr;
                    float x = Mathf.Cos(ang) * rad;
                    float z = Mathf.Sin(ang) * rad * 1.35f + 6f;
                    float y = Mathf.Lerp(-2.5f, 22f, Mathf.Pow(tr, 1.35f))
                            + Mathf.Sin(ang * 7f) * 3.8f * tr
                            + Mathf.Cos(ang * 11f + 1.2f) * 2.1f * tr;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(ts * 12f, tr * 4f));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildGothicPier()
        {
            // Compound fluted gothic pillar (height 15.2 m) built via fluted lathe
            Vector2[] profile =
            {
                new Vector2(1.38f, 0.0f),
                new Vector2(1.32f, 0.65f),
                new Vector2(1.08f, 1.25f),
                new Vector2(0.86f, 1.85f),
                new Vector2(0.78f, 5.5f),
                new Vector2(0.85f, 6.0f),
                new Vector2(0.76f, 6.4f),
                new Vector2(0.74f, 12.8f),
                new Vector2(0.95f, 13.7f),
                new Vector2(1.28f, 14.5f),
                new Vector2(1.18f, 15.2f)
            };
            return BuildFlutedLathe(profile, 24, 6, 0.14f, 1.8f, 13.2f);
        }

        static Mesh BuildPointedArchRib(float span, float rise, float ribRadius)
        {
            // Gothic pointed lancet arch swept smoothly along two circular-ogive curves meeting at a sharp apex
            var path = new List<Vector3>();
            int halfSteps = 14;
            float halfSpan = span * 0.5f;
            for (int i = 0; i <= halfSteps; i++)
            {
                float t = i / (float)halfSteps;
                float ang = t * Mathf.PI * 0.5f;
                float x = -halfSpan * Mathf.Cos(ang);
                float y = rise * Mathf.Pow(Mathf.Sin(ang), 0.82f);
                path.Add(new Vector3(x, y, 0f));
            }
            for (int i = 1; i <= halfSteps; i++)
            {
                float t = i / (float)halfSteps;
                float ang = (1f - t) * Mathf.PI * 0.5f;
                float x = halfSpan * Mathf.Cos(ang);
                float y = rise * Mathf.Pow(Mathf.Sin(ang), 0.82f);
                path.Add(new Vector3(x, y, 0f));
            }
            return BuildSweptTube(path, ribRadius, 10, true);
        }

        static Mesh BuildBrokenGlassShard()
        {
            // Jagged sculpted beveled stained-glass fragment with organic fracture silhouette (never a cube!)
            Vector2[] poly =
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(0.72f, 0.28f),
                new Vector2(0.95f, 1.45f),
                new Vector2(0.32f, 2.35f),
                new Vector2(-0.18f, 2.85f),
                new Vector2(-0.78f, 1.82f),
                new Vector2(-0.64f, 0.55f)
            };
            return BuildExtrudedPolygon(poly, 0.09f);
        }

        static Mesh BuildRoseWindowTracery()
        {
            // Monumental 12m diameter shattered gothic rose window stone frame (upper-right arc broken away!)
            var combine = new List<CombineInstance>();
            float outerR = 6.0f;
            float innerR = 2.0f;

            // Outer broken ring: spans 42 deg to 342 deg (leaves dramatic shattered gap in upper-right!)
            combine.Add(MakeCI(BuildArcTube(outerR, 0.42f, 42f, 342f, 32, 10)));
            // Inner wheel ring (intact)
            combine.Add(MakeCI(BuildArcTube(innerR, 0.26f, 0f, 360f, 28, 8)));

            // 12 radial tracery mullions (3 in the shattered quadrant snapped off short!)
            for (int i = 0; i < 12; i++)
            {
                float deg = i * 30f;
                float rad = deg * Mathf.Deg2Rad;
                bool snapped = (deg >= 350f || deg <= 45f);
                float endR = snapped ? 3.1f : outerR;
                var spoke = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(Mathf.Cos(rad) * innerR, Mathf.Sin(rad) * innerR, 0f),
                    new Vector3(Mathf.Cos(rad) * endR, Mathf.Sin(rad) * endR, 0f)
                }, 0.16f, 8, true);
                combine.Add(MakeCI(spoke));
            }

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildRoseWindowGlass()
        {
            // Matching glowing stained glass disc missing the broken upper-right crescent
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            int segs = 36;
            float r = 5.75f;

            for (int i = 0; i <= segs; i++)
            {
                float deg = i * (360f / segs);
                float rad = deg * Mathf.Deg2Rad;
                float localR = (deg >= 345f || deg <= 45f) ? 2.65f + 0.55f * Mathf.Sin(deg * 0.25f) : r;
                verts.Add(new Vector3(Mathf.Cos(rad) * localR, Mathf.Sin(rad) * localR, 0f));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(rad) * (localR / r) * 0.48f, 0.5f + Mathf.Sin(rad) * (localR / r) * 0.48f));
            }
            for (int i = 1; i <= segs; i++)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildCathedralBell()
        {
            // Classic flared gothic cathedral bronze bell + internal hanging clapper
            Vector2[] profile =
            {
                new Vector2(0.02f, 2.55f),
                new Vector2(0.28f, 2.48f),
                new Vector2(0.22f, 2.28f),
                new Vector2(0.58f, 2.15f),
                new Vector2(0.76f, 1.85f),
                new Vector2(0.84f, 1.25f),
                new Vector2(1.06f, 0.55f),
                new Vector2(1.42f, 0.14f),
                new Vector2(1.48f, 0.0f),
                new Vector2(1.30f, 0.02f),
                new Vector2(0.94f, 0.55f),
                new Vector2(0.68f, 1.85f),
                new Vector2(0.05f, 2.02f)
            };
            var shell = BuildLathe(profile, 28);

            // Sculpted clapper suspended inside
            Vector2[] clapperProfile =
            {
                new Vector2(0.05f, 1.95f),
                new Vector2(0.06f, 0.35f),
                new Vector2(0.22f, 0.14f),
                new Vector2(0.18f, -0.08f),
                new Vector2(0.02f, -0.18f)
            };
            var clapper = BuildLathe(clapperProfile, 12);

            var m = new Mesh();
            m.CombineMeshes(new[] { MakeCI(shell), MakeCI(clapper) }, true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildCurvedPew()
        {
            // Smooth gothic scroll-ended cathedral bench (zero boxy edges)
            var combine = new List<CombineInstance>();
            var seatPath = new List<Vector3>
            {
                new Vector3(-2.1f, 0.55f, 0f),
                new Vector3(-1.0f, 0.58f, 0.08f),
                new Vector3(0.0f,  0.59f, 0.11f),
                new Vector3(1.0f,  0.58f, 0.08f),
                new Vector3(2.1f,  0.55f, 0f)
            };
            combine.Add(MakeCI(BuildSweptTube(seatPath, 0.24f, 10, true)));

            var backPath = new List<Vector3>
            {
                new Vector3(-2.15f, 1.18f, -0.22f),
                new Vector3(-1.0f,  1.24f, -0.14f),
                new Vector3(0.0f,   1.28f, -0.11f),
                new Vector3(1.0f,   1.24f, -0.14f),
                new Vector3(2.15f,  1.18f, -0.22f)
            };
            combine.Add(MakeCI(BuildSweptTube(backPath, 0.16f, 10, true)));

            // Curved end scrolls
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 2.05f;
                var scroll = new List<Vector3>
                {
                    new Vector3(sx, 0.0f, 0.28f),
                    new Vector3(sx, 0.52f, 0.18f),
                    new Vector3(sx, 1.18f, -0.18f),
                    new Vector3(sx, 1.44f, -0.26f)
                };
                combine.Add(MakeCI(BuildSweptTube(scroll, 0.19f, 10, true)));
            }

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildAltarDais()
        {
            // Three concentric smooth curved circular sanctuary steps
            Vector2[] profile =
            {
                new Vector2(6.8f, 0.0f),
                new Vector2(6.6f, 0.34f),
                new Vector2(5.7f, 0.38f),
                new Vector2(5.5f, 0.72f),
                new Vector2(4.6f, 0.76f),
                new Vector2(4.4f, 1.08f),
                new Vector2(0.05f, 1.10f)
            };
            return BuildLathe(profile, 36);
        }

        static Mesh BuildAltarTable()
        {
            // Sculpted chalice-pedestal gothic sanctuary altar
            Vector2[] profile =
            {
                new Vector2(1.45f, 0.0f),
                new Vector2(1.30f, 0.28f),
                new Vector2(0.74f, 0.62f),
                new Vector2(0.68f, 1.12f),
                new Vector2(1.38f, 1.38f),
                new Vector2(1.52f, 1.56f),
                new Vector2(1.22f, 1.62f),
                new Vector2(0.05f, 1.56f)
            };
            return BuildFlutedLathe(profile, 24, 8, 0.08f, 0.3f, 1.35f);
        }

        static Mesh BuildOrganPipes()
        {
            // Sweeping fan of 9 tapered cathedral organ pipes curving like silver-bronze ribs
            var combine = new List<CombineInstance>();
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float x = (t - 0.5f) * 4.4f;
                float z = Mathf.Sin(t * Mathf.PI) * 0.85f;
                float h = 4.2f + Mathf.Sin(t * Mathf.PI) * 5.8f;
                float r = 0.14f + Mathf.Sin(t * Mathf.PI) * 0.11f;
                var pipe = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(x, 0f, z),
                    new Vector3(x, h * 0.65f, z + 0.12f),
                    new Vector3(x * 1.06f, h, z + 0.25f)
                }, r, 10, true);
                combine.Add(MakeCI(pipe));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildPortalArch()
        {
            // Monumental gothic return archway with stepped circular threshold + twin fluted jambs + pointed crown
            var combine = new List<CombineInstance>();
            combine.Add(MakeCI(BuildPointedArchRib(4.6f, 5.6f, 0.42f)));
            combine.Add(MakeCI(BuildPointedArchRib(5.4f, 6.2f, 0.26f)));

            Vector2[] stepProfile =
            {
                new Vector2(3.6f, 0.0f),
                new Vector2(3.4f, 0.24f),
                new Vector2(2.8f, 0.28f),
                new Vector2(0.05f, 0.30f)
            };
            combine.Add(MakeCI(BuildLathe(stepProfile, 28)));

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildPortalVeil()
        {
            // Pointed-arch translucent vortex sheet fitting neatly inside PortalArch
            var verts = new List<Vector3> { new Vector3(0f, 2.5f, 0f) };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.46f) };
            var tris = new List<int>();

            int halfSteps = 14;
            float halfW = 2.15f, rise = 5.35f;
            var rim = new List<Vector3>();
            for (int i = 0; i <= halfSteps; i++)
            {
                float ang = (i / (float)halfSteps) * Mathf.PI * 0.5f;
                rim.Add(new Vector3(-halfW * Mathf.Cos(ang), 0.28f + (rise - 0.28f) * Mathf.Pow(Mathf.Sin(ang), 0.82f), 0f));
            }
            for (int i = 1; i <= halfSteps; i++)
            {
                float ang = (1f - i / (float)halfSteps) * Mathf.PI * 0.5f;
                rim.Add(new Vector3(halfW * Mathf.Cos(ang), 0.28f + (rise - 0.28f) * Mathf.Pow(Mathf.Sin(ang), 0.82f), 0f));
            }
            rim.Add(new Vector3(halfW, 0.28f, 0f));
            rim.Add(new Vector3(-halfW, 0.28f, 0f));

            for (int i = 0; i < rim.Count; i++)
            {
                verts.Add(rim[i]);
                uvs.Add(new Vector2(0.5f + rim[i].x / (halfW * 2.1f), rim[i].y / rise));
            }
            for (int i = 1; i < rim.Count; i++)
            {
                tris.Add(0); tris.Add(i); tris.Add(i + 1);
            }
            tris.Add(0); tris.Add(rim.Count); tris.Add(1);

            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildLightShaft()
        {
            // Gently flared open volumetric light cone (length 22m)
            int segs = 16;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(segs * 6);
            float rTop = 1.15f, rBot = 3.2f, height = 22f;

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = t * Mathf.PI * 2f;
                verts[i] = new Vector3(Mathf.Cos(a) * rBot, 0f, Mathf.Sin(a) * rBot);
                uvs[i] = new Vector2(t, 0f);
                verts[i + segs + 1] = new Vector3(Mathf.Cos(a) * rTop, height, Mathf.Sin(a) * rTop);
                uvs[i + segs + 1] = new Vector2(t, 1f);
            }
            for (int i = 0; i < segs; i++)
            {
                int a = i, b = i + 1, c = i + segs + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildCryptVaultRoom()
        {
            // Smooth vaulted circular subterranean gothic crypt (radius 9.2 m, height 6.4 m)
            // Built with inward-facing dome walls, flat smooth floor, and stair entry arch gap on the west-south side!
            var combine = new List<CombineInstance>();

            // Solid smooth circular floor disc (top facing +Y)
            Vector2[] floorProf =
            {
                new Vector2(9.4f, -0.35f),
                new Vector2(9.4f, 0.0f),
                new Vector2(0.05f, 0.0f)
            };
            combine.Add(MakeCI(BuildLathe(floorProf, 32)));

            // Domed vaulted gothic crypt ceiling + curved walls (with smooth arch opening where stairs enter!)
            int segs = 32, rings = 12;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float R = 9.2f, H = 6.4f;

            for (int r = 0; r <= rings; r++)
            {
                float tr = r / (float)rings;
                float y = tr * H;
                // Pointed gothic dome curve
                float rad = tr < 0.45f ? R : R * Mathf.Cos(((tr - 0.45f) / 0.55f) * Mathf.PI * 0.49f);
                rad = Mathf.Max(0.25f, rad);
                for (int s = 0; s <= segs; s++)
                {
                    float ts = s / (float)segs;
                    float ang = ts * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(ts * 6f, tr * 3f));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    float deg = (s + 0.5f) / segs * 360f;
                    float yMid = (r + 0.5f) / rings * H;
                    // Open smooth spiral-stair landing entry on north-west rim (deg 130..215, y < 5.9)
                    if (deg > 130f && deg < 215f && yMid > 0.05f && yMid < 5.9f) continue;

                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Inward-facing triangles so the crypt interior is solid and walkable
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var dome = new Mesh();
            dome.vertices = verts.ToArray();
            dome.uv = uvs.ToArray();
            dome.triangles = tris.ToArray();
            dome.RecalculateNormals();
            combine.Add(MakeCI(dome));

            // 6 curved gothic ceiling ribs inside the crypt
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                var rib = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(Mathf.Cos(ang) * 8.9f, 0f, Mathf.Sin(ang) * 8.9f),
                    new Vector3(Mathf.Cos(ang) * 8.7f, 3.0f, Mathf.Sin(ang) * 8.7f),
                    new Vector3(Mathf.Cos(ang) * 5.2f, 5.2f, Mathf.Sin(ang) * 5.2f),
                    new Vector3(Mathf.Cos(ang) * 0.4f, 6.2f, Mathf.Sin(ang) * 0.4f)
                }, 0.24f, 8, true);
                combine.Add(MakeCI(rib));
            }

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildCryptStairStep()
        {
            // Curved wedge stone stair step (width 2.4m, smooth rounded nosing, rise 0.22m)
            Vector2[] poly =
            {
                new Vector2(-1.2f, -0.35f),
                new Vector2(1.2f, -0.35f),
                new Vector2(1.28f, 0.0f),
                new Vector2(1.16f, 0.36f),
                new Vector2(-1.16f, 0.36f),
                new Vector2(-1.28f, 0.0f)
            };
            // Extrude along Y so it sits flat horizontally
            var m = BuildExtrudedHorizontalSlab(poly, 0.24f);
            return m;
        }

        static Mesh BuildCryptDoorSlab()
        {
            // Pointed gothic arched stone reliquary door slab (no rectangular rectangle!)
            var poly = new List<Vector2>();
            int half = 8;
            float w = 1.65f, h = 3.4f;
            poly.Add(new Vector2(-w, 0f));
            for (int i = 0; i <= half; i++)
            {
                float t = i / (float)half;
                float a = t * Mathf.PI * 0.5f;
                poly.Add(new Vector2(-w * Mathf.Cos(a), 1.4f + (h - 1.4f) * Mathf.Pow(Mathf.Sin(a), 0.8f)));
            }
            for (int i = 1; i <= half; i++)
            {
                float t = i / (float)half;
                float a = (1f - t) * Mathf.PI * 0.5f;
                poly.Add(new Vector2(w * Mathf.Cos(a), 1.4f + (h - 1.4f) * Mathf.Pow(Mathf.Sin(a), 0.8f)));
            }
            poly.Add(new Vector2(w, 0f));
            return BuildExtrudedPolygon(poly.ToArray(), 0.38f);
        }

        static Mesh BuildSarcophagus()
        {
            // Tapered chamfered gothic stone tomb of Cantor Orelion (elongated octagonal sculpted vessel)
            Vector2[] basePoly =
            {
                new Vector2(-1.05f, -2.0f),
                new Vector2(1.05f, -2.0f),
                new Vector2(1.32f, -0.7f),
                new Vector2(1.25f, 1.5f),
                new Vector2(0.75f, 2.2f),
                new Vector2(-0.75f, 2.2f),
                new Vector2(-1.25f, 1.5f),
                new Vector2(-1.32f, -0.7f)
            };
            var body = BuildExtrudedHorizontalSlab(basePoly, 0.92f);

            // Crowned beveled lid
            Vector2[] lidPoly =
            {
                new Vector2(-0.85f, -1.78f),
                new Vector2(0.85f, -1.78f),
                new Vector2(1.08f, -0.6f),
                new Vector2(1.02f, 1.32f),
                new Vector2(0.58f, 1.92f),
                new Vector2(-0.58f, 1.92f),
                new Vector2(-1.02f, 1.32f),
                new Vector2(-1.08f, -0.6f)
            };
            var lid = BuildExtrudedHorizontalSlab(lidPoly, 0.32f);
            var m = new Mesh();
            m.CombineMeshes(new[]
            {
                MakeCI(body),
                MakeCI(lid, Matrix4x4.Translate(new Vector3(0f, 0.90f, 0f)))
            }, true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildRelicCrystal()
        {
            // Cantor's Tuning Fork: twin slender curved crystal prongs rising from a faceted amethyst base
            var combine = new List<CombineInstance>();
            Vector2[] stemProf =
            {
                new Vector2(0.02f, 0.0f),
                new Vector2(0.24f, 0.35f),
                new Vector2(0.14f, 0.72f),
                new Vector2(0.04f, 0.90f)
            };
            combine.Add(MakeCI(BuildLathe(stemProf, 8)));

            for (int side = -1; side <= 1; side += 2)
            {
                var prong = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(0f, 0.65f, 0f),
                    new Vector3(side * 0.28f, 0.95f, 0f),
                    new Vector3(side * 0.32f, 1.55f, 0f),
                    new Vector3(side * 0.26f, 2.05f, 0f)
                }, 0.065f, 6, true);
                combine.Add(MakeCI(prong));
            }
            combine.Add(MakeCI(BuildTorus(0.45f, 0.032f, 20, 6), Matrix4x4.Translate(new Vector3(0f, 1.35f, 0f))));

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildChoirOrb()
        {
            // Smooth faceted teardrop resonance orb wrapped by a delicate tilted halo ring
            Vector2[] drop =
            {
                new Vector2(0.02f, -0.62f),
                new Vector2(0.32f, -0.35f),
                new Vector2(0.46f, 0.0f),
                new Vector2(0.36f, 0.38f),
                new Vector2(0.14f, 0.66f),
                new Vector2(0.02f, 0.82f)
            };
            var core = BuildLathe(drop, 14);
            var halo = BuildTorus(0.68f, 0.045f, 22, 6);

            var m = new Mesh();
            m.CombineMeshes(new[]
            {
                MakeCI(core),
                MakeCI(halo, Matrix4x4.Rotate(Quaternion.Euler(38f, 0f, 24f)))
            }, true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildAbyssalShade()
        {
            // Organic fluted gothic sea-wraith bell-medusa with curling tendrils (smooth low-poly dark fantasy!)
            var combine = new List<CombineInstance>();
            Vector2[] hood =
            {
                new Vector2(0.02f, 0.92f),
                new Vector2(0.42f, 0.72f),
                new Vector2(0.68f, 0.32f),
                new Vector2(0.56f, -0.05f),
                new Vector2(0.32f, -0.18f),
                new Vector2(0.04f, -0.05f)
            };
            combine.Add(MakeCI(BuildFlutedLathe(hood, 18, 6, 0.14f, -0.1f, 0.85f)));

            for (int i = 0; i < 5; i++)
            {
                float a = i * (Mathf.PI * 2f / 5f);
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                var tendril = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(cx * 0.34f, 0.05f, cz * 0.34f),
                    new Vector3(cx * 0.46f, -0.45f, cz * 0.46f),
                    new Vector3(cx * 0.24f, -0.95f, cz * 0.24f),
                    new Vector3(cx * 0.38f, -1.35f, cz * 0.38f)
                }, 0.06f, 6, true);
                combine.Add(MakeCI(tendril));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildSteppingDais()
        {
            Vector2[] profile =
            {
                new Vector2(2.35f, -0.45f),
                new Vector2(2.22f, 0.0f),
                new Vector2(2.05f, 0.18f),
                new Vector2(0.05f, 0.20f)
            };
            return BuildLathe(profile, 24);
        }

        // =========================================================================
        // CORE SMOOTH GEOMETRY BUILDERS
        // =========================================================================

        static CombineInstance MakeCI(Mesh mesh, Matrix4x4? xform = null)
        {
            return new CombineInstance { mesh = mesh, transform = xform ?? Matrix4x4.identity };
        }

        static Mesh BuildLathe(Vector2[] profile, int segs)
        {
            return BuildFlutedLathe(profile, segs, 0, 0f, 0f, 0f);
        }

        static Mesh BuildFlutedLathe(Vector2[] profile, int segs, int flutes, float fluteDepth, float minY, float maxY)
        {
            int rings = profile.Length;
            var verts = new Vector3[rings * (segs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>((rings - 1) * segs * 6);

            for (int r = 0; r < rings; r++)
            {
                float radBase = profile[r].x;
                float y = profile[r].y;
                float vCoord = r / (float)(rings - 1);
                bool inFlute = flutes > 0 && y >= minY && y <= maxY;

                for (int s = 0; s <= segs; s++)
                {
                    float uCoord = s / (float)segs;
                    float ang = uCoord * Mathf.PI * 2f;
                    float rad = radBase;
                    if (inFlute)
                        rad *= (1f + Mathf.Cos(ang * flutes) * fluteDepth);
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                    uvs[idx] = new Vector2(uCoord * 2f, vCoord * 3f);
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildSweptTube(List<Vector3> path, float radius, int segs, bool capEnds)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int n = path.Count;

            for (int i = 0; i < n; i++)
            {
                Vector3 tan = (i == 0) ? (path[1] - path[0])
                            : (i == n - 1) ? (path[n - 1] - path[n - 2])
                            : (path[i + 1] - path[i - 1]);
                if (tan.sqrMagnitude < 1e-6f) tan = Vector3.up;
                tan.Normalize();

                Vector3 refUp = Mathf.Abs(Vector3.Dot(tan, Vector3.forward)) > 0.9f ? Vector3.up : Vector3.forward;
                Vector3 right = Vector3.Cross(refUp, tan).normalized;
                Vector3 up = Vector3.Cross(tan, right).normalized;

                float v = i / (float)Mathf.Max(1, n - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    Vector3 offset = (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius;
                    verts.Add(path[i] + offset);
                    uvs.Add(new Vector2(u, v * 4f));
                }
            }

            int stride = segs + 1;
            for (int i = 0; i < n - 1; i++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = i * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            if (capEnds && n >= 2)
            {
                int startCenter = verts.Count;
                verts.Add(path[0]);
                uvs.Add(new Vector2(0.5f, 0f));
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(startCenter); tris.Add(s + 1); tris.Add(s);
                }

                int endCenter = verts.Count;
                verts.Add(path[n - 1]);
                uvs.Add(new Vector2(0.5f, 1f));
                int baseEnd = (n - 1) * stride;
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(endCenter); tris.Add(baseEnd + s); tris.Add(baseEnd + s + 1);
                }
            }

            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildArcTube(float radius, float tubeRadius, float startDeg, float endDeg, int steps, int segs)
        {
            var path = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float deg = Mathf.Lerp(startDeg, endDeg, i / (float)steps);
                float rad = deg * Mathf.Deg2Rad;
                path.Add(new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f));
            }
            return BuildSweptTube(path, tubeRadius, segs, true);
        }

        static Mesh BuildTorus(float majorR, float minorR, int majorSegs, int minorSegs)
        {
            var verts = new Vector3[(majorSegs + 1) * (minorSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(majorSegs * minorSegs * 6);

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i / (float)majorSegs;
                float phi = u * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(phi) * majorR, 0f, Mathf.Sin(phi) * majorR);
                Vector3 radDir = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j / (float)minorSegs;
                    float theta = v * Mathf.PI * 2f;
                    int idx = i * (minorSegs + 1) + j;
                    verts[idx] = c + (radDir * Mathf.Cos(theta) + Vector3.up * Mathf.Sin(theta)) * minorR;
                    uvs[idx] = new Vector2(u * 4f, v);
                }
            }

            int stride = minorSegs + 1;
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildExtrudedPolygon(Vector2[] poly, float thickness)
        {
            int n = poly.Length;
            float hz = thickness * 0.5f;
            Vector2 center = Vector2.zero;
            for (int i = 0; i < n; i++) center += poly[i];
            center /= n;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Front face
            int fc = verts.Count;
            verts.Add(new Vector3(center.x, center.y, -hz));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(poly[i].x, poly[i].y, -hz));
                uvs.Add(new Vector2(0.5f + (poly[i].x - center.x) * 0.25f, 0.5f + (poly[i].y - center.y) * 0.25f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(fc); tris.Add(fc + 1 + ((i + 1) % n)); tris.Add(fc + 1 + i);
            }

            // Back face
            int bc = verts.Count;
            verts.Add(new Vector3(center.x, center.y, hz));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(poly[i].x, poly[i].y, hz));
                uvs.Add(new Vector2(0.5f + (poly[i].x - center.x) * 0.25f, 0.5f + (poly[i].y - center.y) * 0.25f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(bc); tris.Add(bc + 1 + i); tris.Add(bc + 1 + ((i + 1) % n));
            }

            // Side rim
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int s0 = verts.Count;
                verts.Add(new Vector3(poly[i].x, poly[i].y, -hz));
                verts.Add(new Vector3(poly[next].x, poly[next].y, -hz));
                verts.Add(new Vector3(poly[i].x, poly[i].y, hz));
                verts.Add(new Vector3(poly[next].x, poly[next].y, hz));
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f));
                tris.Add(s0); tris.Add(s0 + 1); tris.Add(s0 + 2);
                tris.Add(s0 + 1); tris.Add(s0 + 3); tris.Add(s0 + 2);
            }

            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildExtrudedHorizontalSlab(Vector2[] polyXZ, float height)
        {
            int n = polyXZ.Length;
            Vector2 center = Vector2.zero;
            for (int i = 0; i < n; i++) center += polyXZ[i];
            center /= n;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Top face (+Y)
            int tc = verts.Count;
            verts.Add(new Vector3(center.x, height, center.y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(polyXZ[i].x, height, polyXZ[i].y));
                uvs.Add(new Vector2(polyXZ[i].x * 0.25f + 0.5f, polyXZ[i].y * 0.25f + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(tc); tris.Add(tc + 1 + ((i + 1) % n)); tris.Add(tc + 1 + i);
            }

            // Bottom face (-Y)
            int bc = verts.Count;
            verts.Add(new Vector3(center.x, 0f, center.y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(polyXZ[i].x, 0f, polyXZ[i].y));
                uvs.Add(new Vector2(polyXZ[i].x * 0.25f + 0.5f, polyXZ[i].y * 0.25f + 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(bc); tris.Add(bc + 1 + i); tris.Add(bc + 1 + ((i + 1) % n));
            }

            // Sides
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int s0 = verts.Count;
                verts.Add(new Vector3(polyXZ[i].x, 0f, polyXZ[i].y));
                verts.Add(new Vector3(polyXZ[next].x, 0f, polyXZ[next].y));
                verts.Add(new Vector3(polyXZ[i].x, height, polyXZ[i].y));
                verts.Add(new Vector3(polyXZ[next].x, height, polyXZ[next].y));
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f));
                tris.Add(s0); tris.Add(s0 + 2); tris.Add(s0 + 1);
                tris.Add(s0 + 1); tris.Add(s0 + 2); tris.Add(s0 + 3);
            }

            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }
    }
}
#endif
