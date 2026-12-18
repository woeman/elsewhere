#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard.Editor
{
    /// <summary>
    /// Procedural smooth low-poly mesh factory for The Clockwork Orchard.
    /// Builds organic terraced terrain, spiralling tapered brass tree trunks &amp; canopies,
    /// genuine spoked toothed clockwork gears, hinged pocket-watch fruit shells, watch hands,
    /// the colossal mechanical sunset track &amp; sun core, Conservatory Gazebo dome, Vesper-IX
    /// Gardener Automaton parts, Astrolabe Familiar, and Rust-Moths — strictly zero cubes or voxels.
    /// </summary>
    public static class ClockworkMeshFactory
    {
        public struct MeshBundle
        {
            public Mesh OrchardTerrain;
            public Mesh MeridianRing;
            public Mesh BrassTreeTrunk;
            public Mesh TreeCanopy;
            public Mesh ToothedGearLarge;
            public Mesh ToothedGearSmall;
            public Mesh PendulumBob;
            public Mesh WatchShellHalf;
            public Mesh WatchDialDisc;
            public Mesh WatchHand;
            public Mesh JewelCore;
            public Mesh HorizonTrackArc;
            public Mesh HorizonPylon;
            public Mesh MechanicalSunCore;
            public Mesh SunHaloDisc;
            public Mesh GazeboDome;
            public Mesh GazeboFloor;
            public Mesh GardenerBody;
            public Mesh GardenerHeadDome;
            public Mesh GardenerShearsArm;
            public Mesh AstrolabeFamiliar;
            public Mesh RustMoth;
            public Mesh PortalArch;
            public Mesh PortalVeil;
            public Mesh OrchardPedestal;
            public Mesh QuestBeamPlume;
        }

        public static MeshBundle GenerateAll(string meshDir)
        {
            Directory.CreateDirectory(meshDir);
            return new MeshBundle
            {
                OrchardTerrain    = SaveMesh(meshDir, "M_OrchardTerrain",     BuildOrchardTerrain()),
                MeridianRing      = SaveMesh(meshDir, "M_MeridianRing",       BuildFlatRing(15.5f, 16.4f, 56, 0.14f)),
                BrassTreeTrunk    = SaveMesh(meshDir, "M_BrassTreeTrunk",     BuildBrassTreeTrunk()),
                TreeCanopy        = SaveMesh(meshDir, "M_TreeCanopy",         BuildTreeCanopy()),
                ToothedGearLarge  = SaveMesh(meshDir, "M_ToothedGearLarge",   BuildToothedGear(1.35f, 0.92f, 0.22f, 16, 4)),
                ToothedGearSmall  = SaveMesh(meshDir, "M_ToothedGearSmall",   BuildToothedGear(0.68f, 0.44f, 0.16f, 12, 3)),
                PendulumBob       = SaveMesh(meshDir, "M_PendulumBob",        BuildPendulumBob()),
                WatchShellHalf    = SaveMesh(meshDir, "M_WatchShellHalf",     BuildWatchShellHalf()),
                WatchDialDisc     = SaveMesh(meshDir, "M_WatchDialDisc",      BuildWatchDialDisc()),
                WatchHand         = SaveMesh(meshDir, "M_WatchHand",          BuildWatchHand()),
                JewelCore         = SaveMesh(meshDir, "M_JewelCore",          BuildJewelCore()),
                HorizonTrackArc   = SaveMesh(meshDir, "M_HorizonTrackArc",    BuildHorizonTrackArc()),
                HorizonPylon      = SaveMesh(meshDir, "M_HorizonPylon",       BuildHorizonPylon()),
                MechanicalSunCore = SaveMesh(meshDir, "M_MechanicalSunCore",  BuildMechanicalSunCore()),
                SunHaloDisc       = SaveMesh(meshDir, "M_SunHaloDisc",        BuildDisc(18f, 32)),
                GazeboDome        = SaveMesh(meshDir, "M_GazeboDome",         BuildGazeboDome()),
                GazeboFloor       = SaveMesh(meshDir, "M_GazeboFloor",        BuildGazeboFloor()),
                GardenerBody      = SaveMesh(meshDir, "M_GardenerBody",       BuildGardenerBody()),
                GardenerHeadDome  = SaveMesh(meshDir, "M_GardenerHeadDome",   BuildGardenerHeadDome()),
                GardenerShearsArm = SaveMesh(meshDir, "M_GardenerShearsArm",  BuildGardenerShearsArm()),
                AstrolabeFamiliar = SaveMesh(meshDir, "M_AstrolabeFamiliar",  BuildAstrolabeFamiliar()),
                RustMoth          = SaveMesh(meshDir, "M_RustMoth",           BuildRustMoth()),
                PortalArch        = SaveMesh(meshDir, "M_BrassPortalArch",    BuildPortalArch()),
                PortalVeil        = SaveMesh(meshDir, "M_ClockworkPortalVeil",BuildPortalVeil()),
                OrchardPedestal   = SaveMesh(meshDir, "M_OrchardPedestal",    BuildOrchardPedestal()),
                QuestBeamPlume    = SaveMesh(meshDir, "M_QuestBeamPlume",     BuildLightCone(0.65f, 0.25f, 11f, 14))
            };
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

        public static float OrchardHeight(float x, float z)
        {
            float arrivalDist = Vector2.Distance(new Vector2(x, z), new Vector2(0f, -28f));
            float arrivalRise = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(6f, 14f, arrivalDist)) * 1.45f;

            float r = Vector2.Distance(new Vector2(x, z), new Vector2(0f, 6f));
            float bowlRim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 66f, r)) * 9.5f;

            float northVista = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 44f, z))
                             * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(16f, 42f, Mathf.Abs(x)));
            bowlRim *= (1f - northVista * 0.72f);

            float roll = (Mathf.Sin(x * 0.085f) * Mathf.Cos(z * 0.075f) * 1.15f
                        + Mathf.Sin((x + z) * 0.055f) * 0.65f)
                        * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 24f, r));

            float gazDist = Vector2.Distance(new Vector2(x, z), new Vector2(8.5f, 6.0f));
            float gazFlatten = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(4.5f, 9.5f, gazDist));

            float h = arrivalRise + bowlRim + roll;
            return Mathf.Lerp(h, 0.35f, gazFlatten);
        }

        static Mesh BuildOrchardTerrain()
        {
            int n = 72;
            float half = 76f;
            var verts = new Vector3[(n + 1) * (n + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(n * n * 6);

            for (int iz = 0; iz <= n; iz++)
            {
                float z = Mathf.Lerp(-half, half + 18f, iz / (float)n);
                for (int ix = 0; ix <= n; ix++)
                {
                    float x = Mathf.Lerp(-half, half, ix / (float)n);
                    int idx = iz * (n + 1) + ix;
                    verts[idx] = new Vector3(x, OrchardHeight(x, z), z);
                    uvs[idx] = new Vector2(x * 0.09f, z * 0.09f);
                }
            }

            for (int iz = 0; iz < n; iz++)
            {
                for (int ix = 0; ix < n; ix++)
                {
                    int a = iz * (n + 1) + ix;
                    int b = a + 1;
                    int c = a + (n + 1);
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

        static Mesh BuildBrassTreeTrunk()
        {
            var combine = new List<CombineInstance>();
            var trunkPts = new List<Vector3>();
            var trunkRads = new List<float>();
            int steps = 12;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float y = t * 5.8f;
                float twist = t * 2.2f;
                float x = Mathf.Sin(twist) * 0.32f * t;
                float z = Mathf.Cos(twist) * 0.24f * t;
                float rad = Mathf.Lerp(0.88f, 0.28f, Mathf.Pow(t, 0.72f));
                if (i == 0) rad = 1.25f;
                trunkPts.Add(new Vector3(x, y, z));
                trunkRads.Add(rad);
            }
            combine.Add(MakeCI(BuildTaperedSweptTube(trunkPts, trunkRads, 12)));

            for (int r = 0; r < 4; r++)
            {
                float a = r * (Mathf.PI * 0.5f) + 0.35f;
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                var rootPts = new List<Vector3>
                {
                    new Vector3(cx * 0.55f, 1.35f, cz * 0.55f),
                    new Vector3(cx * 1.15f, 0.55f, cz * 1.15f),
                    new Vector3(cx * 1.85f, -0.25f, cz * 1.85f)
                };
                combine.Add(MakeCI(BuildTaperedSweptTube(rootPts, new List<float> { 0.34f, 0.24f, 0.12f }, 8)));
            }

            for (int b = 0; b < 5; b++)
            {
                float a = b * (Mathf.PI * 2f / 5f) + 0.25f;
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float startY = 3.9f + (b % 2) * 0.65f;
                float reach = 3.2f + (b % 3) * 0.45f;
                var brPts = new List<Vector3>
                {
                    new Vector3(cx * 0.22f, startY, cz * 0.22f),
                    new Vector3(cx * reach * 0.45f, startY + 1.35f, cz * reach * 0.45f),
                    new Vector3(cx * reach * 0.82f, startY + 1.95f, cz * reach * 0.82f),
                    new Vector3(cx * reach, startY + 1.48f, cz * reach)
                };
                combine.Add(MakeCI(BuildTaperedSweptTube(brPts, new List<float> { 0.28f, 0.20f, 0.13f, 0.06f }, 8)));
            }

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildTreeCanopy()
        {
            var combine = new List<CombineInstance>();
            Vector3[] centers =
            {
                new Vector3(0.0f,  6.7f,  0.0f),
                new Vector3(2.4f,  5.7f,  0.9f),
                new Vector3(-2.3f, 5.9f,  1.1f),
                new Vector3(1.1f,  5.6f, -2.2f),
                new Vector3(-1.5f, 5.8f, -1.9f),
                new Vector3(0.2f,  6.1f,  2.3f)
            };
            float[] radii = { 2.35f, 1.85f, 1.90f, 1.75f, 1.80f, 1.70f };
            for (int i = 0; i < centers.Length; i++)
            {
                var puff = BuildSculptedFoliageDome(radii[i], radii[i] * 0.68f, 14, 7, i * 1.7f);
                combine.Add(MakeCI(puff, Matrix4x4.Translate(centers[i])));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildToothedGear(float outerR, float innerR, float thickness, int teeth, int spokes)
        {
            var combine = new List<CombineInstance>();
            int samples = teeth * 4;
            var poly = new Vector2[samples];
            float toothTip = outerR * 1.15f;
            float toothRoot = outerR * 0.96f;
            for (int i = 0; i < samples; i++)
            {
                float a = (i / (float)samples) * Mathf.PI * 2f;
                int phase = i % 4;
                float r = (phase == 1 || phase == 2) ? toothTip : toothRoot;
                poly[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            combine.Add(MakeCI(BuildHollowGearRing(poly, innerR, thickness)));

            Vector2[] hubProf =
            {
                new Vector2(innerR * 0.42f, -thickness * 0.72f),
                new Vector2(innerR * 0.48f, -thickness * 0.50f),
                new Vector2(innerR * 0.48f,  thickness * 0.50f),
                new Vector2(innerR * 0.42f,  thickness * 0.72f),
                new Vector2(0.02f,           thickness * 0.75f)
            };
            var hub = BuildLathe(hubProf, 14);
            combine.Add(MakeCI(hub, Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))));

            for (int s = 0; s < spokes; s++)
            {
                float a = s * (Mathf.PI * 2f / spokes);
                float aMid = a + 0.16f;
                var sp = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(Mathf.Cos(a) * innerR * 0.35f, Mathf.Sin(a) * innerR * 0.35f, 0f),
                    new Vector3(Mathf.Cos(aMid) * innerR * 0.72f, Mathf.Sin(aMid) * innerR * 0.72f, 0f),
                    new Vector3(Mathf.Cos(a) * (innerR + 0.06f), Mathf.Sin(a) * (innerR + 0.06f), 0f)
                }, thickness * 0.34f, 6, true);
                combine.Add(MakeCI(sp));
            }

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildPendulumBob()
        {
            var combine = new List<CombineInstance>();
            var rod = BuildSweptTube(new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, -1.75f, 0f)
            }, 0.035f, 6, true);
            combine.Add(MakeCI(rod));

            Vector2[] bob =
            {
                new Vector2(0.02f, -2.18f),
                new Vector2(0.24f, -1.96f),
                new Vector2(0.32f, -1.78f),
                new Vector2(0.22f, -1.62f),
                new Vector2(0.02f, -1.52f)
            };
            combine.Add(MakeCI(BuildLathe(bob, 14)));

            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildWatchShellHalf()
        {
            int rings = 8, segs = 20;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float R = 0.48f;

            for (int r = 0; r <= rings; r++)
            {
                float tr = r / (float)rings;
                float phi = tr * Mathf.PI * 0.5f;
                float rad = Mathf.Sin(phi) * R;
                float y = -Mathf.Cos(phi) * R * 0.62f;
                for (int s = 0; s <= segs; s++)
                {
                    float ts = s / (float)segs;
                    float a = ts * Mathf.PI * 2f;
                    float flute = 1f + Mathf.Cos(a * 8f) * 0.045f * Mathf.Sin(phi);
                    verts.Add(new Vector3(Mathf.Cos(a) * rad * flute, y, Mathf.Sin(a) * rad * flute));
                    uvs.Add(new Vector2(ts * 2f, tr));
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
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildWatchDialDisc() { return BuildDisc(0.44f, 24); }

        static Mesh BuildWatchHand()
        {
            Vector2[] poly =
            {
                new Vector2(0.0f, -0.05f),
                new Vector2(0.028f, 0.02f),
                new Vector2(0.016f, 0.28f),
                new Vector2(0.0f, 0.36f),
                new Vector2(-0.016f, 0.28f),
                new Vector2(-0.028f, 0.02f)
            };
            return BuildHorizontalSlab(poly, 0.018f);
        }

        static Mesh BuildJewelCore()
        {
            Vector2[] prof =
            {
                new Vector2(0.01f, -0.18f),
                new Vector2(0.14f, -0.06f),
                new Vector2(0.16f,  0.04f),
                new Vector2(0.09f,  0.16f),
                new Vector2(0.01f,  0.24f)
            };
            return BuildLathe(prof, 8);
        }

        static Mesh BuildHorizonTrackArc()
        {
            var combine = new List<CombineInstance>();
            for (int rail = -1; rail <= 1; rail += 2)
            {
                var pts = new List<Vector3>();
                int steps = 36;
                for (int i = 0; i <= steps; i++)
                {
                    float ang = Mathf.Lerp(14f, 166f, i / (float)steps) * Mathf.Deg2Rad;
                    float rX = 46f + rail * 1.4f;
                    float y = Mathf.Lerp(6.5f, 34f, Mathf.Sin(ang)) + rail * 0.9f;
                    pts.Add(new Vector3(Mathf.Cos(ang) * rX, y, 0f));
                }
                combine.Add(MakeCI(BuildSweptTube(pts, 0.65f, 10, true)));
            }
            for (int i = 1; i < 12; i++)
            {
                float ang = Mathf.Lerp(18f, 162f, i / 12f) * Mathf.Deg2Rad;
                Vector3 p0 = new Vector3(Mathf.Cos(ang) * 44.6f, Mathf.Lerp(6.5f, 34f, Mathf.Sin(ang)) - 0.9f, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(ang) * 47.4f, Mathf.Lerp(6.5f, 34f, Mathf.Sin(ang)) + 0.9f, 0f);
                combine.Add(MakeCI(BuildSweptTube(new List<Vector3> { p0, p1 }, 0.38f, 8, true)));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildHorizonPylon()
        {
            Vector2[] prof =
            {
                new Vector2(4.2f, 0.0f),
                new Vector2(3.6f, 3.0f),
                new Vector2(2.4f, 10.5f),
                new Vector2(2.8f, 11.4f),
                new Vector2(1.9f, 18.0f),
                new Vector2(2.4f, 19.6f),
                new Vector2(0.4f, 22.5f)
            };
            return BuildLathe(prof, 16);
        }

        static Mesh BuildMechanicalSunCore()
        {
            int rings = 14, segs = 24;
            var verts = new Vector3[(rings + 1) * (segs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(rings * segs * 6);
            float R = 5.2f;
            for (int r = 0; r <= rings; r++)
            {
                float tr = r / (float)rings;
                float phi = tr * Mathf.PI;
                for (int s = 0; s <= segs; s++)
                {
                    float ts = s / (float)segs;
                    float theta = ts * Mathf.PI * 2f;
                    float flute = 1f + Mathf.Cos(theta * 12f) * 0.05f * Mathf.Sin(phi);
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta) * R * flute,
                        Mathf.Cos(phi) * R,
                        Mathf.Sin(phi) * Mathf.Sin(theta) * R * flute);
                    uvs[idx] = new Vector2(ts, tr);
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
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildGazeboDome()
        {
            var combine = new List<CombineInstance>();
            float R = 4.6f, eaveY = 3.8f, apexY = 6.9f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * 2f / 8f);
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                var rib = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(cx * R, 0.0f, cz * R),
                    new Vector3(cx * R, eaveY, cz * R),
                    new Vector3(cx * R * 0.72f, eaveY + 1.85f, cz * R * 0.72f),
                    new Vector3(cx * R * 0.24f, apexY - 0.35f, cz * R * 0.24f),
                    new Vector3(0f, apexY, 0f)
                }, 0.13f, 8, true);
                combine.Add(MakeCI(rib));
            }
            combine.Add(MakeCI(BuildTorus(R, 0.16f, 32, 8), Matrix4x4.Translate(new Vector3(0f, eaveY, 0f))));
            combine.Add(MakeCI(BuildTorus(R * 0.56f, 0.11f, 28, 8), Matrix4x4.Translate(new Vector3(0f, eaveY + 2.0f, 0f))));
            Vector2[] spire =
            {
                new Vector2(0.45f, apexY - 0.1f),
                new Vector2(0.28f, apexY + 0.55f),
                new Vector2(0.36f, apexY + 0.85f),
                new Vector2(0.03f, apexY + 1.95f)
            };
            combine.Add(MakeCI(BuildLathe(spire, 12)));
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildGazeboFloor()
        {
            Vector2[] prof =
            {
                new Vector2(5.4f, -0.35f),
                new Vector2(5.2f,  0.0f),
                new Vector2(4.9f,  0.22f),
                new Vector2(0.05f, 0.24f)
            };
            return BuildLathe(prof, 32);
        }

        static Mesh BuildGardenerBody()
        {
            Vector2[] prof =
            {
                new Vector2(0.62f, 0.00f),
                new Vector2(0.56f, 0.35f),
                new Vector2(0.42f, 0.82f),
                new Vector2(0.28f, 1.08f),
                new Vector2(0.44f, 1.38f),
                new Vector2(0.46f, 1.62f),
                new Vector2(0.26f, 1.78f),
                new Vector2(0.18f, 1.88f)
            };
            var torso = BuildLathe(prof, 20);
            var collar = BuildTorus(0.30f, 0.06f, 20, 8);
            var m = new Mesh();
            m.CombineMeshes(new[]
            {
                MakeCI(torso),
                MakeCI(collar, Matrix4x4.Translate(new Vector3(0f, 1.80f, 0f)))
            }, true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildGardenerHeadDome()
        {
            var combine = new List<CombineInstance>();
            Vector2[] domeProf =
            {
                new Vector2(0.24f, 0.00f),
                new Vector2(0.32f, 0.16f),
                new Vector2(0.31f, 0.42f),
                new Vector2(0.22f, 0.62f),
                new Vector2(0.02f, 0.72f)
            };
            combine.Add(MakeCI(BuildLathe(domeProf, 18)));
            combine.Add(MakeCI(BuildTorus(0.28f, 0.045f, 18, 6), Matrix4x4.Translate(new Vector3(0f, 0.04f, 0f))));
            var band = BuildSweptTube(new List<Vector3>
            {
                new Vector3(-0.24f, 0.34f, 0.22f),
                new Vector3(0.0f,   0.36f, 0.33f),
                new Vector3(0.24f,  0.34f, 0.22f)
            }, 0.045f, 6, true);
            combine.Add(MakeCI(band));
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildGardenerShearsArm()
        {
            var combine = new List<CombineInstance>();
            var arm = BuildSweptTube(new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0.18f, -0.26f, 0.18f),
                new Vector3(0.12f, -0.32f, 0.56f)
            }, 0.075f, 8, true);
            combine.Add(MakeCI(arm));
            for (int b = -1; b <= 1; b += 2)
            {
                var blade = BuildSweptTube(new List<Vector3>
                {
                    new Vector3(0.12f, -0.32f, 0.56f),
                    new Vector3(0.12f + b * 0.14f, -0.28f, 0.78f),
                    new Vector3(0.12f + b * 0.03f, -0.26f, 1.02f)
                }, 0.035f, 6, true);
                combine.Add(MakeCI(blade));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildAstrolabeFamiliar()
        {
            var combine = new List<CombineInstance>
            {
                MakeCI(BuildJewelCore()),
                MakeCI(BuildTorus(0.46f, 0.036f, 22, 6)),
                MakeCI(BuildTorus(0.58f, 0.032f, 24, 6), Matrix4x4.Rotate(Quaternion.Euler(58f, 22f, 0f))),
                MakeCI(BuildTorus(0.70f, 0.028f, 26, 6), Matrix4x4.Rotate(Quaternion.Euler(-44f, 68f, 30f)))
            };
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildRustMoth()
        {
            var combine = new List<CombineInstance>();
            Vector2[] bodyProf =
            {
                new Vector2(0.02f, -0.45f),
                new Vector2(0.12f, -0.15f),
                new Vector2(0.16f,  0.15f),
                new Vector2(0.11f,  0.38f),
                new Vector2(0.02f,  0.48f)
            };
            var body = BuildLathe(bodyProf, 10);
            combine.Add(MakeCI(body, Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2[] wing =
                {
                    new Vector2(side * 0.10f,  0.18f),
                    new Vector2(side * 0.92f,  0.42f),
                    new Vector2(side * 0.78f, -0.18f),
                    new Vector2(side * 0.42f, -0.42f),
                    new Vector2(side * 0.10f, -0.20f)
                };
                combine.Add(MakeCI(BuildHorizontalSlab(wing, 0.045f)));
            }
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, true);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildPortalArch()
        {
            var combine = new List<CombineInstance>();
            combine.Add(MakeCI(BuildPointedArch(4.8f, 5.8f, 0.42f)));
            combine.Add(MakeCI(BuildPointedArch(5.6f, 6.4f, 0.24f)));
            Vector2[] step =
            {
                new Vector2(3.8f, 0.0f),
                new Vector2(3.6f, 0.24f),
                new Vector2(3.0f, 0.28f),
                new Vector2(0.05f, 0.30f)
            };
            combine.Add(MakeCI(BuildLathe(step, 28)));
            var m = new Mesh();
            m.CombineMeshes(combine.ToArray(), true, false);
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildPortalVeil()
        {
            var verts = new List<Vector3> { new Vector3(0f, 2.6f, 0f) };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.46f) };
            var tris = new List<int>();
            int halfSteps = 14;
            float halfW = 2.25f, rise = 5.5f;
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

        static Mesh BuildOrchardPedestal()
        {
            Vector2[] prof =
            {
                new Vector2(0.86f, 0.00f),
                new Vector2(0.76f, 0.22f),
                new Vector2(0.46f, 0.45f),
                new Vector2(0.40f, 1.05f),
                new Vector2(0.72f, 1.24f),
                new Vector2(0.64f, 1.38f),
                new Vector2(0.04f, 1.34f)
            };
            return BuildLathe(prof, 18);
        }

        static CombineInstance MakeCI(Mesh mesh, Matrix4x4? xf = null)
        {
            return new CombineInstance { mesh = mesh, transform = xf ?? Matrix4x4.identity };
        }

        static Mesh BuildPointedArch(float span, float rise, float radius)
        {
            var path = new List<Vector3>();
            int half = 14;
            float hw = span * 0.5f;
            for (int i = 0; i <= half; i++)
            {
                float a = (i / (float)half) * Mathf.PI * 0.5f;
                path.Add(new Vector3(-hw * Mathf.Cos(a), rise * Mathf.Pow(Mathf.Sin(a), 0.82f), 0f));
            }
            for (int i = 1; i <= half; i++)
            {
                float a = (1f - i / (float)half) * Mathf.PI * 0.5f;
                path.Add(new Vector3(hw * Mathf.Cos(a), rise * Mathf.Pow(Mathf.Sin(a), 0.82f), 0f));
            }
            return BuildSweptTube(path, radius, 10, true);
        }

        static Mesh BuildFlatRing(float innerR, float outerR, int segs, float height)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = t * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                verts.Add(new Vector3(ca * innerR, 0f, sa * innerR));
                verts.Add(new Vector3(ca * outerR, 0f, sa * outerR));
                verts.Add(new Vector3(ca * innerR, height, sa * innerR));
                verts.Add(new Vector3(ca * outerR, height, sa * outerR));
                uvs.Add(new Vector2(t * 10f, 0f)); uvs.Add(new Vector2(t * 10f, 1f));
                uvs.Add(new Vector2(t * 10f, 0f)); uvs.Add(new Vector2(t * 10f, 1f));
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 4, n = (i + 1) * 4;
                tris.Add(b + 2); tris.Add(n + 2); tris.Add(b + 3);
                tris.Add(b + 3); tris.Add(n + 2); tris.Add(n + 3);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(n + 1);
                tris.Add(n + 1); tris.Add(b + 3); tris.Add(n + 3);
                tris.Add(b); tris.Add(n); tris.Add(b + 2);
                tris.Add(n); tris.Add(n + 2); tris.Add(b + 2);
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildSculptedFoliageDome(float rx, float ry, int segs, int rings, float seed)
        {
            var verts = new Vector3[(rings + 1) * (segs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(rings * segs * 6);
            for (int r = 0; r <= rings; r++)
            {
                float tr = r / (float)rings;
                float phi = tr * Mathf.PI;
                for (int s = 0; s <= segs; s++)
                {
                    float ts = s / (float)segs;
                    float theta = ts * Mathf.PI * 2f;
                    float ripple = 1f + 0.14f * Mathf.Sin(theta * 5f + seed) * Mathf.Sin(phi)
                                      + 0.08f * Mathf.Cos(theta * 3f - phi * 2f + seed);
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta) * rx * ripple,
                        Mathf.Cos(phi) * ry * ripple,
                        Mathf.Sin(phi) * Mathf.Sin(theta) * rx * ripple);
                    uvs[idx] = new Vector2(ts, 1f - tr);
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildHollowGearRing(Vector2[] outerPoly, float innerR, float thickness)
        {
            int n = outerPoly.Length;
            float hz = thickness * 0.5f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                int idx = i % n;
                Vector2 op = outerPoly[idx];
                Vector2 ip = op.normalized * innerR;
                float u = i / (float)n;
                verts.Add(new Vector3(ip.x, ip.y, -hz));
                verts.Add(new Vector3(op.x, op.y, -hz));
                verts.Add(new Vector3(ip.x, ip.y,  hz));
                verts.Add(new Vector3(op.x, op.y,  hz));
                uvs.Add(new Vector2(u * 4f, 0f)); uvs.Add(new Vector2(u * 4f, 1f));
                uvs.Add(new Vector2(u * 4f, 0f)); uvs.Add(new Vector2(u * 4f, 1f));
            }
            for (int i = 0; i < n; i++)
            {
                int b = i * 4, nx = (i + 1) * 4;
                tris.Add(b); tris.Add(nx + 1); tris.Add(b + 1);
                tris.Add(b); tris.Add(nx); tris.Add(nx + 1);
                tris.Add(b + 2); tris.Add(b + 3); tris.Add(nx + 3);
                tris.Add(b + 2); tris.Add(nx + 3); tris.Add(nx + 2);
                tris.Add(b + 1); tris.Add(nx + 1); tris.Add(b + 3);
                tris.Add(nx + 1); tris.Add(nx + 3); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 2); tris.Add(nx);
                tris.Add(nx); tris.Add(b + 2); tris.Add(nx + 2);
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildLathe(Vector2[] profile, int segs)
        {
            int rings = profile.Length;
            var verts = new Vector3[rings * (segs + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>((rings - 1) * segs * 6);
            for (int r = 0; r < rings; r++)
            {
                float rad = profile[r].x, y = profile[r].y, v = r / (float)(rings - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                    uvs[idx] = new Vector2(u * 2f, v * 2f);
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s, b = a + 1, c = a + (segs + 1), d = c + 1;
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

        static Mesh BuildTaperedSweptTube(List<Vector3> path, List<float> radii, int segs)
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
                float r = radii[i], v = i / (float)Mathf.Max(1, n - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(path[i] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
                    uvs.Add(new Vector2(u * 2f, v * 4f));
                }
            }
            int stride = segs + 1;
            for (int i = 0; i < n - 1; i++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = i * stride + s, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            int tc = verts.Count;
            verts.Add(path[n - 1]);
            uvs.Add(new Vector2(0.5f, 1f));
            int baseEnd = (n - 1) * stride;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(tc); tris.Add(baseEnd + s); tris.Add(baseEnd + s + 1);
            }
            var m = new Mesh();
            m.vertices = verts.ToArray();
            m.uv = uvs.ToArray();
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildSweptTube(List<Vector3> path, float radius, int segs, bool capEnds)
        {
            var radii = new List<float>(path.Count);
            for (int i = 0; i < path.Count; i++) radii.Add(radius);
            return BuildTaperedSweptTube(path, radii, segs);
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
                    int a = i * stride + j, b = a + 1, c = a + stride, d = c + 1;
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

        static Mesh BuildDisc(float radius, int segs)
        {
            var verts = new Vector3[segs + 2];
            var uvs = new Vector2[segs + 2];
            var tris = new int[segs * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                uvs[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
            }
            for (int i = 0; i < segs; i++)
            {
                tris[i * 3] = 0; tris[i * 3 + 1] = i + 2; tris[i * 3 + 2] = i + 1;
            }
            var m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            return m;
        }

        static Mesh BuildLightCone(float rBot, float rTop, float h, int segs)
        {
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(segs * 6);
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float a = t * Mathf.PI * 2f;
                verts[i] = new Vector3(Mathf.Cos(a) * rBot, 0f, Mathf.Sin(a) * rBot);
                uvs[i] = new Vector2(t, 0f);
                verts[i + segs + 1] = new Vector3(Mathf.Cos(a) * rTop, h, Mathf.Sin(a) * rTop);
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

        static Mesh BuildHorizontalSlab(Vector2[] polyXZ, float height)
        {
            int n = polyXZ.Length;
            Vector2 c = Vector2.zero;
            for (int i = 0; i < n; i++) c += polyXZ[i];
            c /= n;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int tc = verts.Count;
            verts.Add(new Vector3(c.x, height, c.y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(polyXZ[i].x, height, polyXZ[i].y));
                uvs.Add(new Vector2(0.5f + polyXZ[i].x, 0.5f + polyXZ[i].y));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(tc); tris.Add(tc + 1 + ((i + 1) % n)); tris.Add(tc + 1 + i);
            }
            int bc = verts.Count;
            verts.Add(new Vector3(c.x, 0f, c.y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(polyXZ[i].x, 0f, polyXZ[i].y));
                uvs.Add(new Vector2(0.5f + polyXZ[i].x, 0.5f + polyXZ[i].y));
            }
            for (int i = 0; i < n; i++)
            {
                tris.Add(bc); tris.Add(bc + 1 + i); tris.Add(bc + 1 + ((i + 1) % n));
            }
            for (int i = 0; i < n; i++)
            {
                int nx = (i + 1) % n;
                int s0 = verts.Count;
                verts.Add(new Vector3(polyXZ[i].x, 0f, polyXZ[i].y));
                verts.Add(new Vector3(polyXZ[nx].x, 0f, polyXZ[nx].y));
                verts.Add(new Vector3(polyXZ[i].x, height, polyXZ[i].y));
                verts.Add(new Vector3(polyXZ[nx].x, height, polyXZ[nx].y));
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.up); uvs.Add(Vector2.one);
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
