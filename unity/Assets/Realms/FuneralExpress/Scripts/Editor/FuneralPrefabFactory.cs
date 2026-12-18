#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elsewhere.FuneralExpress.Editor
{
    /// <summary>
    /// Holds every shared material generated for The Funeral Express.
    /// </summary>
    public class FuneralMaterialLibrary
    {
        public Material IronBlack;
        public Material EbonyPlate;
        public Material Rosewood;
        public Material BlackVelvet;
        public Material OxbloodVelvet;
        public Material CarpetRunner;
        public Material DamaskLinen;
        public Material TarnishedBrass;
        public Material ViaductStone;
        public Material BogOak;
        public Material StainedGlass;
        public Material ConservatoryGlass;
        public Material BookSpines;
        public Material CandleFlame;
        public Material FurnaceEmber;
        public Material SpectralTealGlow;
        public Material EtherealVioletGlow;
        public Material CrimsonGarnetGlow;
        public Material GhostCloth;
        public Material TreeBark;
        public Material TreeFoliage;
        public Material GhostFoliage;
        public Material DistantRidge;
        public Material Skybox;
        public Material TerrainScroll;
        public Material GorgeWater;
        public Material LightShaftWarm;
        public Material LightShaftTeal;
        public Material LightShaftHeadlamp;
        public Material VolumetricMist;
        public Material PortalArrivalVortex;
        public Material PortalReturnVortex;
        public Material ParticleSmoke;
        public Material ParticleEmber;
        public Material ParticleSpore;
    }

    /// <summary>
    /// Builds and saves all smooth low-poly procedural meshes and reusable prefabs inside
    /// Assets/Realms/FuneralExpress/Meshes/ and Assets/Realms/FuneralExpress/Prefabs/.
    /// Every solid walkable/touchable object receives exact MeshColliders; non-solid VFX/cloth
    /// meshes receive Elsewhere.Passable so ColliderAudit reports zero missing colliders.
    /// </summary>
    public static class FuneralPrefabFactory
    {
        public const float CoachLen = 24f;
        public const float CoachHalf = 12f;
        public const float CoachHalfW = 3.78f;
        public const float FloorY = 2.22f;
        public const float RoofDeckY = 8.48f;

        public class PrefabLibrary
        {
            public GameObject PortalArrivalArch;
            public GameObject PortalReturnArch;
            public GameObject OrnateCoffin;
            public GameObject Candelabra;
            public GameObject Chandelier;
            public GameObject SwingingLantern;
            public GameObject VelvetBooth;
            public GameObject EbonyKnight;
            public GameObject GhostMourner;
            public GameObject RoofStaircase;
            public GameObject VestibuleGangway;
            public GameObject ViaductArch;
            public GameObject Sleeper;
            public GameObject GnarledOak;
            public GameObject WeepingGhostPine;
            public GameObject ObsidianMonolith;
            public GameObject HorizonRidge;
            public GameObject TrailingCoach;
            public GameObject SisterTrain;

            public GameObject Coach0Arrival;
            public GameObject Coach1Casket;
            public GameObject Coach2Dining;
            public GameObject Coach3LibraryConservatory;
            public GameObject Coach4KnightGallery;
            public GameObject CoalTender;
            public GameObject CathedralLocomotive;
        }

        public static PrefabLibrary BuildAll(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            Directory.CreateDirectory(meshDir);
            Directory.CreateDirectory(prefabDir);

            var lib = new PrefabLibrary();

            // Shared reusable meshes
            Mesh mCone = Save(meshDir, "M_VolumetricCone", f => f.AddVolumetricCone(0.45f, 2.35f, 9.5f, 18), lightmapUV: false);
            Mesh mHeadlampCone = Save(meshDir, "M_HeadlampCone", f => f.AddVolumetricCone(1.1f, 8.2f, 44f, 22), lightmapUV: false);
            Mesh mPortalDisc = Save(meshDir, "M_PortalDisc", f => f.AddPortalDisc(1.55f, 2.25f, 28, 5), lightmapUV: false);

            // 1. Standalone reusable prop & environment prefabs
            lib.PortalArrivalArch = BuildPortalPrefab(meshDir, prefabDir, mats, mPortalDisc, isReturn: false);
            lib.PortalReturnArch  = BuildPortalPrefab(meshDir, prefabDir, mats, mPortalDisc, isReturn: true);
            lib.OrnateCoffin      = BuildCoffinPrefab(meshDir, prefabDir, mats);
            lib.Candelabra        = BuildCandelabraPrefab(meshDir, prefabDir, mats);
            lib.Chandelier        = BuildChandelierPrefab(meshDir, prefabDir, mats);
            lib.SwingingLantern   = BuildSwingingLanternPrefab(meshDir, prefabDir, mats);
            lib.VelvetBooth       = BuildVelvetBoothPrefab(meshDir, prefabDir, mats);
            lib.EbonyKnight       = BuildEbonyKnightPrefab(meshDir, prefabDir, mats);
            lib.GhostMourner      = BuildGhostMournerPrefab(meshDir, prefabDir, mats);
            lib.RoofStaircase     = BuildRoofStaircasePrefab(meshDir, prefabDir, mats);
            lib.VestibuleGangway  = BuildVestibuleGangwayPrefab(meshDir, prefabDir, mats);

            lib.ViaductArch       = BuildViaductArchPrefab(meshDir, prefabDir, mats);
            lib.Sleeper           = BuildSleeperPrefab(meshDir, prefabDir, mats);
            lib.GnarledOak        = BuildGnarledOakPrefab(meshDir, prefabDir, mats);
            lib.WeepingGhostPine  = BuildWeepingPinePrefab(meshDir, prefabDir, mats);
            lib.ObsidianMonolith  = BuildObsidianMonolithPrefab(meshDir, prefabDir, mats);
            lib.HorizonRidge      = BuildHorizonRidgePrefab(meshDir, prefabDir, mats);
            lib.TrailingCoach     = BuildTrailingCoachPrefab(meshDir, prefabDir, mats);
            lib.SisterTrain       = BuildSisterTrainPrefab(meshDir, prefabDir, mats, mHeadlampCone);

            // 2. Shared carriage shell meshes (used across multiple carriages)
            Mesh mHull      = Save(meshDir, "M_CoachHull", f => f.AddCoachHull(CoachLen, CoachHalfW));
            Mesh mRoofFull  = Save(meshDir, "M_CoachRoofFull", f => f.AddClerestoryRoof(CoachLen + 0.5f, 7.05f, 4.18f));
            Mesh mRoofShort = Save(meshDir, "M_CoachRoofShort", f => f.AddClerestoryRoof(15.6f, 7.05f, 4.18f));
            Mesh mRoofHalf  = Save(meshDir, "M_CoachRoofHalf", f => f.AddClerestoryRoof(9.6f, 7.05f, 4.18f));
            Mesh mFloorDeck = Save(meshDir, "M_CoachFloorDeck", f =>
                f.AddRoundedSlab(new Vector3(0f, FloorY - 0.08f, 0f), Quaternion.Euler(90f, 0f, 0f), 7.36f, CoachLen - 0.1f, 0.16f, 0.08f, 0.02f));
            Mesh mCarpet    = Save(meshDir, "M_AisleCarpet", f =>
                f.AddRoundedSlab(new Vector3(0f, FloorY + 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.95f, CoachLen - 0.8f, 0.024f, 0.04f, 0.008f));
            Mesh mRoofWalk  = Save(meshDir, "M_RoofCatwalk", f => BuildRoofCatwalkMesh(f, CoachLen + 0.4f));
            Mesh mRoofRails = Save(meshDir, "M_RoofCrestRails", f => BuildRoofRailsMesh(f, CoachLen - 0.2f));
            Mesh mBogieWheel = Save(meshDir, "M_BogieWheel", f => BuildSpokedWheelMesh(f, 0.78f, 0.14f, 8), lightmapUV: false);

            // 3. The 6 Bespoke Train Sections (Rear to Front)
            lib.Coach0Arrival = BuildCoach0Arrival(meshDir, prefabDir, mats, lib, mHull, mRoofShort, mFloorDeck, mRoofWalk, mRoofRails, mBogieWheel, mCone);
            lib.Coach1Casket  = BuildCoach1Casket(meshDir, prefabDir, mats, lib, mHull, mRoofFull, mFloorDeck, mCarpet, mRoofWalk, mRoofRails, mBogieWheel, mCone);
            lib.Coach2Dining  = BuildCoach2Dining(meshDir, prefabDir, mats, lib, mHull, mRoofFull, mFloorDeck, mCarpet, mRoofWalk, mRoofRails, mBogieWheel, mCone);
            lib.Coach3LibraryConservatory = BuildCoach3LibraryConservatory(meshDir, prefabDir, mats, lib, mHull, mRoofHalf, mFloorDeck, mRoofWalk, mRoofRails, mBogieWheel, mCone);
            lib.Coach4KnightGallery       = BuildCoach4KnightGallery(meshDir, prefabDir, mats, lib, mHull, mRoofFull, mFloorDeck, mCarpet, mRoofWalk, mRoofRails, mBogieWheel, mCone);
            lib.CoalTender          = BuildCoalTender(meshDir, prefabDir, mats, mBogieWheel);
            lib.CathedralLocomotive = BuildCathedralLocomotive(meshDir, prefabDir, mats, lib, mHeadlampCone);

            return lib;
        }

        // =========================================================================
        // HELPERS
        // =========================================================================

        public static Mesh Save(string meshDir, string name, System.Action<FuneralMeshFactory> buildFn, bool lightmapUV = true)
        {
            var f = new FuneralMeshFactory();
            buildFn(f);
            Mesh m = f.Build(name, lightmapUV);
            string path = Path.Combine(meshDir, name + ".mesh").Replace("\\", "/");
            return FuneralMeshFactory.SaveMeshAsset(m, path);
        }

        public static GameObject AddPart(Transform parent, string name, Mesh mesh, Material mat,
            bool solid = true, string passableWhy = null, bool contributeGI = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            if (contributeGI)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);

            if (solid)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            else
            {
                var p = go.AddComponent<FuneralPassable>();
                p.why = string.IsNullOrEmpty(passableWhy) ? "ornamental / atmospheric" : passableWhy;
            }
            return go;
        }

        static GameObject SavePrefab(GameObject root, string prefabDir, string prefabName)
        {
            string path = Path.Combine(prefabDir, prefabName + ".prefab").Replace("\\", "/");
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static GameObject SpawnPrefabChild(GameObject prefab, Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3? localScale = null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            if (localScale.HasValue) inst.transform.localScale = localScale.Value;
            return inst;
        }

        static void AddBakedPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // =========================================================================
        // SHARED STRUCTURAL MESH GENERATORS
        // =========================================================================

        static void BuildRoofCatwalkMesh(FuneralMeshFactory f, float length)
        {
            // Smooth cambered central walkable roof promenade resting on clerestory crown
            f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.045f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.55f, length, 0.09f, 0.08f, 0.02f);
            // Ornate arched cleats under the catwalk
            for (float z = -length * 0.45f; z <= length * 0.45f; z += 3.2f)
            {
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.13f, z), Quaternion.identity, 2.35f, 0.12f, 0.22f, 0.03f, 0.015f);
            }
        }

        static void BuildRoofRailsMesh(FuneralMeshFactory f, float length)
        {
            float halfL = length * 0.5f;
            float[] xs = { -1.32f, 1.32f };
            foreach (float x in xs)
            {
                // Top and mid brass handrails along roof catwalk
                f.AddSmoothCylinder(new Vector3(x, RoofDeckY + 0.88f, -halfL), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, length, 10);
                f.AddSmoothCylinder(new Vector3(x, RoofDeckY + 0.46f, -halfL), Quaternion.Euler(90f, 0f, 0f), 0.024f, 0.024f, length, 8);

                // Turned gothic roof posts with lily finials
                for (float z = -halfL + 0.4f; z <= halfL - 0.3f; z += 2.6f)
                {
                    f.AddLathe(new Vector3(x, RoofDeckY, z), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.065f, 0f), new Vector2(0.042f, 0.14f), new Vector2(0.032f, 0.85f),
                        new Vector2(0.062f, 0.94f), new Vector2(0.022f, 1.08f), new Vector2(0f, 1.15f)
                    }, 10);
                }
            }
        }

        static void BuildSpokedWheelMesh(FuneralMeshFactory f, float radius, float rimThick, int spokes)
        {
            Quaternion sideRot = Quaternion.Euler(0f, 0f, 90f);
            // Outer iron tire torus
            f.AddTorus(Vector3.zero, sideRot, radius - rimThick * 0.5f, rimThick * 0.6f, 22, 8);
            // Inner flange & hub
            f.AddSmoothCylinder(new Vector3(-0.12f, 0f, 0f), Quaternion.Euler(0f, 0f, -90f), radius * 0.28f, radius * 0.28f, 0.24f, 14);
            // Tapered spokes
            for (int i = 0; i < spokes; i++)
            {
                float a = (float)i / spokes * Mathf.PI * 2f;
                Vector3 end = new Vector3(0f, Mathf.Sin(a) * (radius - rimThick), Mathf.Cos(a) * (radius - rimThick));
                f.AddTubeAlongPath(new[] { Vector3.zero, end * 0.5f, end }, 4, 0.065f, 0.042f, 6, capEnds: false);
            }
        }

        static void BuildCoachSideAndEndWalls(string meshDir, string key, bool openRearVeranda, bool openBaySideWindow,
            bool isConservatory, out Mesh ironWalls, out Mesh woodWalls, out Mesh brassTrim, out Mesh glassPanes)
        {
            // Iron side lancet window arches + bogie frames + doorway trims
            ironWalls = Save(meshDir, "M_" + key + "_IronWalls", f =>
            {
                float[] sides = { -CoachHalfW, CoachHalfW };
                foreach (float sx in sides)
                {
                    int bayCount = 6;
                    for (int i = 0; i < bayCount; i++)
                    {
                        if (openRearVeranda && i == 0) continue; // Rear open veranda bay on Coach 0
                        float az = -9.5f + i * 3.8f;
                        f.AddGothicArch(new Vector3(sx, 3.45f, az), Quaternion.Euler(0f, 90f, 0f),
                            1.48f, 1.95f, 3.35f, 0.42f, 0.30f, 8);
                    }
                }

                // Front & Rear Gothic doorway trims
                if (!openRearVeranda)
                    f.AddGothicArch(new Vector3(0f, FloorY, -CoachHalf + 0.16f), Quaternion.identity, 1.42f, 2.55f, 3.95f, 0.28f, 0.36f, 8);
                else
                    f.AddGothicArch(new Vector3(0f, FloorY, -6.2f), Quaternion.identity, 1.55f, 2.60f, 4.05f, 0.30f, 0.36f, 8);

                f.AddGothicArch(new Vector3(0f, FloorY, CoachHalf - 0.16f), Quaternion.identity, 1.42f, 2.55f, 3.95f, 0.28f, 0.36f, 8);

                // Underframe bogie truck cradles
                foreach (float bz in new[] { -8.6f, 8.6f })
                {
                    f.AddRoundedSlab(new Vector3(0f, 0.86f, bz), Quaternion.identity, 3.9f, 0.65f, 2.8f, 0.14f, 0.04f);
                }
            });

            // Polished mahogany wainscoting & thick solid end bulkheads with arched doorways
            woodWalls = Save(meshDir, "M_" + key + "_WoodWalls", f =>
            {
                float wainLen = openRearVeranda ? 18.2f : CoachLen - 0.2f;
                float wainZ = openRearVeranda ? 2.9f : 0f;
                foreach (float sx in new[] { -CoachHalfW, CoachHalfW })
                {
                    f.AddRoundedSlab(new Vector3(sx, 2.86f, wainZ), Quaternion.Euler(0f, 90f, 0f),
                        wainLen, 1.32f, 0.28f, 0.05f, 0.025f);
                }

                // End bulkheads with arched walkthrough doorways (2.84m wide x 3.95m tall — spacious for Warlock + camera!)
                if (!openRearVeranda)
                {
                    f.AddWallWithGothicDoorway(new Vector3(0f, FloorY, -CoachHalf + 0.16f), Quaternion.identity,
                        CoachHalfW * 2f + 0.24f, 4.95f, 1.42f, 2.55f, 3.95f, 0.32f, 8);
                }
                else
                {
                    f.AddWallWithGothicDoorway(new Vector3(0f, FloorY, -6.2f), Quaternion.identity,
                        CoachHalfW * 2f + 0.24f, 4.95f, 1.55f, 2.60f, 4.05f, 0.32f, 8);
                }

                f.AddWallWithGothicDoorway(new Vector3(0f, FloorY, CoachHalf - 0.16f), Quaternion.identity,
                    CoachHalfW * 2f + 0.24f, 4.95f, 1.42f, 2.55f, 3.95f, 0.32f, 8);
            });

            // Tarnished brass waist rails, exterior moldings, interior luggage rails & hinged-ajar casements
            brassTrim = Save(meshDir, "M_" + key + "_BrassTrim", f =>
            {
                float rLen = openRearVeranda ? 18.2f : CoachLen;
                float rStart = openRearVeranda ? -6.2f : -CoachHalf;
                foreach (float sx in new[] { -CoachHalfW, CoachHalfW })
                {
                    float sgn = Mathf.Sign(sx);
                    foreach (float ry in new[] { 2.34f, 3.48f, 6.95f })
                    {
                        f.AddSmoothCylinder(new Vector3(sx + sgn * 0.17f, ry, rStart),
                            Quaternion.Euler(90f, 0f, 0f), 0.045f, 0.045f, rLen, 8);
                    }

                    // Interior vaulted brass roof ribs arching gracefully overhead!
                    for (float rz = rStart + 1.8f; rz <= CoachHalf - 1.5f; rz += 3.8f)
                    {
                        f.AddTubeAlongPath(new[]
                        {
                            new Vector3(-CoachHalfW + 0.18f, 6.75f, rz),
                            new Vector3(-1.8f, 7.35f, rz),
                            new Vector3(0f, 7.62f, rz),
                            new Vector3(1.8f, 7.35f, rz),
                            new Vector3(CoachHalfW - 0.18f, 6.75f, rz)
                        }, 12, 0.055f, 0.055f, 8);
                    }

                    // Hinged-ajar brass casement window sashes on open bays
                    if (openBaySideWindow)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            if (openRearVeranda && i == 0) continue;
                            bool isAjar = (i == 2 || i == 4);
                            if (!isAjar) continue;
                            float az = -9.5f + i * 3.8f;
                            f.AddGothicArch(new Vector3(sx + sgn * 0.56f, 3.55f, az - 0.62f),
                                Quaternion.Euler(0f, 90f + sgn * 36f, 0f),
                                1.15f, 1.65f, 2.85f, 0.09f, 0.07f, 6);
                        }
                    }
                }
            });

            // Stained-glass lancet panes (solid thick panes on closed bays; ajar bays stay physically open!)
            glassPanes = Save(meshDir, "M_" + key + "_GlassPanes", f =>
            {
                foreach (float sx in new[] { -CoachHalfW, CoachHalfW })
                {
                    for (int i = 0; i < 6; i++)
                    {
                        if (openRearVeranda && i == 0) continue;
                        bool isAjar = openBaySideWindow && (i == 2 || i == 4);
                        if (isAjar) continue;
                        float az = -9.5f + i * 3.8f;
                        f.AddLancetPane(new Vector3(sx, 3.48f, az), Quaternion.Euler(0f, 90f, 0f),
                            1.44f, 1.92f, 3.30f, 0.18f, 7);
                    }
                }
            });
        }

        static void AddCoachBogieWheels(Transform parent, Mesh wheelMesh, Material ironMat)
        {
            foreach (float bz in new[] { -9.5f, -7.7f, 7.7f, 9.5f })
            {
                foreach (float wx in new[] { -1.85f, 1.85f })
                {
                    var w = AddPart(parent, $"BogieWheel_{(wx < 0 ? "L" : "R")}_{bz:0}", wheelMesh, ironMat,
                        solid: false, passableWhy: "spinning underframe bogie wheel", contributeGI: false);
                    w.transform.localPosition = new Vector3(wx, 0.88f, bz);
                }
            }
        }

        static void AddWindowLightShafts(Transform parent, Mesh coneMesh, Material shaftMat, float[] zs)
        {
            foreach (float z in zs)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var sh = AddPart(parent, $"WindowShaft_{(side < 0 ? "L" : "R")}_{z:0}", coneMesh, shaftMat,
                        solid: false, passableWhy: "volumetric window light shaft", contributeGI: false);
                    sh.transform.localPosition = new Vector3(side * 3.95f, 5.15f, z);
                    sh.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 108f);
                    sh.transform.localScale = new Vector3(1.1f, 1.0f, 1.1f);
                }
            }
        }

        // =========================================================================
        // 1. PROP & ENVIRONMENT PREFABS
        // =========================================================================

        static GameObject BuildPortalPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats, Mesh discMesh, bool isReturn)
        {
            string tag = isReturn ? "Return" : "Arrival";
            var root = new GameObject("PF_Portal" + tag);

            Mesh archMesh = Save(meshDir, "M_PortalArchFrame_" + tag, f =>
            {
                f.AddGothicArch(Vector3.zero, Quaternion.identity, 1.65f, 2.45f, 4.15f, 0.36f, 0.42f, 10);
                // Only Return Portal has raised semicircular dais; Arrival stays flush on floor so spawn is 100% clear!
                if (isReturn)
                {
                    f.AddLathe(Vector3.zero, Quaternion.identity, new Vector3(1.15f, 1f, 0.55f), new[]
                    {
                        new Vector2(2.35f, 0f), new Vector2(2.25f, 0.14f), new Vector2(1.95f, 0.18f), new Vector2(0f, 0.18f)
                    }, 20);
                }
            });

            Mesh filigreeMesh = Save(meshDir, "M_PortalFiligree_" + tag, f =>
            {
                // Flowing Art Nouveau wrought-brass lily tendrils wrapping the gothic arch
                foreach (float s in new[] { -1f, 1f })
                {
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(s * 2.1f, 0.25f, 0.18f),
                        new Vector3(s * 2.25f, 1.85f, 0.24f),
                        new Vector3(s * 1.55f, 3.65f, 0.22f),
                        new Vector3(s * 0.28f, 4.65f, 0.16f),
                        new Vector3(0f, 5.05f, 0f)
                    }, 16, 0.085f, 0.03f, 8);

                    // Sculpted finial spire crowning each shoulder
                    f.AddLathe(new Vector3(s * 2.02f, 2.55f, 0f), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.18f, 0f), new Vector2(0.11f, 0.45f), new Vector2(0.16f, 0.62f),
                        new Vector2(0.06f, 1.25f), new Vector2(0f, 1.55f)
                    }, 12);
                }
            });

            Mesh runeRingMesh = Save(meshDir, "M_PortalRuneRing_" + tag, f =>
            {
                if (isReturn)
                {
                    f.AddTorus(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 1.48f, 0.042f, 28, 8);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        f.AddSmoothSphere(new Vector3(Mathf.Cos(a) * 1.48f, Mathf.Sin(a) * 1.48f, 0f), Vector3.one * 0.075f, 8, 6);
                    }
                }
                else
                {
                    // Flush glowing floor-inlaid spectral arrival seal beneath the Warlock's feet!
                    f.AddTorus(Vector3.zero, Quaternion.identity, 1.45f, 0.042f, 28, 8);
                    f.AddTorus(Vector3.zero, Quaternion.identity, 0.96f, 0.028f, 24, 6);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        f.AddSmoothSphere(new Vector3(Mathf.Cos(a) * 1.45f, 0.02f, Mathf.Sin(a) * 1.45f), Vector3.one * 0.07f, 8, 6);
                    }
                }
            }, lightmapUV: false);

            AddPart(root.transform, "PortalStoneArch", archMesh, mats.EbonyPlate, solid: true);
            AddPart(root.transform, "PortalBrassFiligree", filigreeMesh, mats.TarnishedBrass, solid: false, passableWhy: "decorative portal scrollwork");

            var ringGo = AddPart(root.transform, "RotatingRuneRing", runeRingMesh,
                isReturn ? mats.CrimsonGarnetGlow : mats.SpectralTealGlow, solid: false, passableWhy: "floating portal rune ring", contributeGI: false);
            ringGo.transform.localPosition = isReturn ? new Vector3(0f, 2.15f, 0f) : new Vector3(0f, 0.04f, 0f);

            // Return portal has vertical swirling vortex veil; Arrival has subtle luminous floor portal pool!
            var vortexGo = AddPart(root.transform, "PortalVortexVeil", discMesh,
                isReturn ? mats.PortalReturnVortex : mats.PortalArrivalVortex, solid: false, passableWhy: "swirling portal veil", contributeGI: false);
            if (isReturn)
            {
                vortexGo.transform.localPosition = new Vector3(0f, 2.18f, 0f);
            }
            else
            {
                vortexGo.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                vortexGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                vortexGo.transform.localScale = new Vector3(0.92f, 0.64f, 1f);
            }

            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.5f, isReturn ? 1.2f : 0.6f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.lightmapBakeType = isReturn ? LightmapBakeType.Realtime : LightmapBakeType.Baked;
            pl.color = isReturn ? FuneralPalette.CrimsonGarnet : FuneralPalette.SpectralTeal;
            pl.intensity = isReturn ? 18f : 28f;
            pl.range = 14f;
            pl.shadows = LightShadows.None;

            var portal = root.AddComponent<FuneralPortal>();
            portal.isReturnPortal = isReturn;
            portal.rotatingRuneRing = isReturn ? ringGo.transform : null;
            portal.portalLight = isReturn ? pl : null;
            portal.baseLightIntensity = 18f;

            return SavePrefab(root, prefabDir, "PF_Portal" + tag);
        }

        static GameObject BuildCoffinPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_OrnateCoffin");

            // Stepped black-velvet draped catafalque dais
            Mesh daisMesh = Save(meshDir, "M_CatafalqueDais", f =>
            {
                f.AddRoundedSlab(new Vector3(0f, 0.14f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.55f, 3.95f, 0.28f, 0.18f, 0.04f);
                f.AddRoundedSlab(new Vector3(0f, 0.42f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.95f, 3.35f, 0.28f, 0.16f, 0.04f);
                f.AddRoundedSlab(new Vector3(0f, 0.70f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.48f, 2.88f, 0.28f, 0.12f, 0.03f);
            });

            Mesh pallMesh = Save(meshDir, "M_CatafalqueVelvetPall", f =>
            {
                // Pleated mourning black velvet cloth draping over the catafalque sides
                f.AddDrapedVelvetCurtain(new Vector3(-0.76f, 0.86f, 0f), Quaternion.Euler(0f, 90f, 0f), 2.72f, 0.72f, 0.05f, 12, 6);
                f.AddDrapedVelvetCurtain(new Vector3(0.76f, 0.86f, 0f), Quaternion.Euler(0f, -90f, 0f), 2.72f, 0.72f, 0.05f, 12, 6);
            });

            Mesh coffinBody = Save(meshDir, "M_CoffinBody", f => f.AddVictorianCoffin(new Vector3(0f, 0.84f, 0f), Quaternion.identity, 2.52f, 0.96f, 0.72f, lidOnly: false));
            Mesh coffinLid  = Save(meshDir, "M_CoffinLid",  f => f.AddVictorianCoffin(new Vector3(0f, 0.84f, 0f), Quaternion.identity, 2.52f, 0.96f, 0.72f, lidOnly: true));

            Mesh coffinBrass = Save(meshDir, "M_CoffinBrassTrim", f =>
            {
                // Sculpted gothic cross & floral crest on lid
                f.AddRoundedSlab(new Vector3(0f, 1.66f, 0.08f), Quaternion.Euler(90f, 0f, 0f), 0.10f, 1.25f, 0.04f, 0.02f, 0.01f);
                f.AddRoundedSlab(new Vector3(0f, 1.66f, 0.36f), Quaternion.Euler(90f, 0f, 0f), 0.56f, 0.10f, 0.04f, 0.02f, 0.01f);
                f.AddTorus(new Vector3(0f, 1.66f, 0.36f), Quaternion.identity, 0.18f, 0.024f, 16, 6);
                // 6 curved brass carrying handles on flanks
                foreach (float s in new[] { -1f, 1f })
                {
                    foreach (float hz in new[] { -0.72f, 0.05f, 0.72f })
                    {
                        float wx = (hz > 0.4f ? 0.43f : (hz < -0.4f ? 0.36f : 0.48f)) * s;
                        f.AddTubeAlongPath(new[]
                        {
                            new Vector3(wx, 1.26f, hz - 0.14f),
                            new Vector3(wx + s * 0.09f, 1.18f, hz),
                            new Vector3(wx, 1.26f, hz + 0.14f)
                        }, 8, 0.022f, 0.022f, 6);
                    }
                }
            });

            AddPart(root.transform, "CatafalqueDais", daisMesh, mats.BlackVelvet, solid: true);
            AddPart(root.transform, "CatafalquePall", pallMesh, mats.BlackVelvet, solid: false, passableWhy: "draped velvet cloth");
            AddPart(root.transform, "CoffinBody", coffinBody, mats.Rosewood, solid: true);
            AddPart(root.transform, "CoffinLid", coffinLid, mats.EbonyPlate, solid: true);
            AddPart(root.transform, "CoffinBrassCrest", coffinBrass, mats.TarnishedBrass, solid: false, passableWhy: "coffin filigree");

            return SavePrefab(root, prefabDir, "PF_OrnateCoffin");
        }

        static GameObject BuildCandelabraPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_Candelabra");

            Vector3[] candleTips =
            {
                new Vector3(0f, 2.08f, 0f),
                new Vector3(-0.34f, 1.90f, 0f), new Vector3(0.34f, 1.90f, 0f),
                new Vector3(-0.56f, 1.72f, 0.16f), new Vector3(0.56f, 1.72f, 0.16f),
                new Vector3(-0.56f, 1.72f, -0.16f), new Vector3(0.56f, 1.72f, -0.16f)
            };

            Mesh standMesh = Save(meshDir, "M_CandelabraStand", f =>
            {
                // Ornate turned iron & brass pedestal stem
                f.AddLathe(Vector3.zero, Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.36f, 0f), new Vector2(0.32f, 0.08f), new Vector2(0.16f, 0.22f),
                    new Vector2(0.06f, 0.55f), new Vector2(0.12f, 0.85f), new Vector2(0.05f, 1.15f),
                    new Vector2(0.08f, 1.55f), new Vector2(0.045f, 1.78f), new Vector2(0.10f, 1.84f), new Vector2(0f, 1.85f)
                }, 14);

                // Sweeping curved scroll arms supporting outer wax cups
                for (int i = 1; i < candleTips.Length; i++)
                {
                    Vector3 tip = candleTips[i];
                    Vector3 cupBase = tip - new Vector3(0f, 0.22f, 0f);
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(0f, 1.38f, 0f),
                        new Vector3(cupBase.x * 0.55f, 1.24f, cupBase.z * 0.55f),
                        new Vector3(cupBase.x * 0.95f, cupBase.y - 0.16f, cupBase.z * 0.95f),
                        cupBase
                    }, 10, 0.024f, 0.018f, 6);

                    // Wax drip bobeche cup
                    f.AddLathe(cupBase, Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.02f, -0.02f), new Vector2(0.095f, 0.02f), new Vector2(0.075f, 0.05f), new Vector2(0f, 0.03f)
                    }, 10);
                }
            });

            Mesh waxMesh = Save(meshDir, "M_CandelabraWax", f =>
            {
                for (int i = 0; i < candleTips.Length; i++)
                {
                    float h = i == 0 ? 0.28f : (i < 3 ? 0.24f : 0.20f);
                    f.AddSmoothCylinder(candleTips[i] - new Vector3(0f, h, 0f), Quaternion.identity, 0.036f, 0.030f, h, 10);
                }
            });

            Mesh flameMesh = Save(meshDir, "M_CandleFlameDrop", f =>
            {
                f.AddLathe(Vector3.zero, Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.036f, 0.035f), new Vector2(0.024f, 0.095f), new Vector2(0f, 0.155f)
                }, 8);
            }, lightmapUV: false);

            AddPart(root.transform, "Stand", standMesh, mats.TarnishedBrass, solid: true);
            AddPart(root.transform, "BeeswaxCandles", waxMesh, mats.DamaskLinen, solid: false, passableWhy: "candle pillars on solid stand");

            var flameList = new Transform[candleTips.Length];
            for (int i = 0; i < candleTips.Length; i++)
            {
                var fl = AddPart(root.transform, "Flame_" + i, flameMesh, mats.CandleFlame,
                    solid: false, passableWhy: "candle flame", contributeGI: false);
                fl.transform.localPosition = candleTips[i] + new Vector3(0f, 0.01f, 0f);
                flameList[i] = fl.transform;
            }

            var flicker = root.AddComponent<FuneralCandleFlicker>();
            flicker.flames = flameList;

            return SavePrefab(root, prefabDir, "PF_Candelabra");
        }

        static GameObject BuildChandelierPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_HangingChandelier");
            var swing = root.AddComponent<FuneralSwingingProp>();
            swing.swayAmplitudeDeg = new Vector3(1.6f, 0f, 4.2f);
            swing.frequency = 1.65f;

            Mesh ringMesh = Save(meshDir, "M_ChandelierIron", f =>
            {
                // Central suspension rod & crown ring
                f.AddSmoothCylinder(new Vector3(0f, -1.65f, 0f), Quaternion.identity, 0.035f, 0.045f, 1.65f, 8);
                f.AddTorus(new Vector3(0f, -1.65f, 0f), Quaternion.identity, 0.92f, 0.052f, 24, 8);
                f.AddTorus(new Vector3(0f, -1.92f, 0f), Quaternion.identity, 0.48f, 0.032f, 18, 6);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(0f, -0.35f, 0f),
                        new Vector3(Mathf.Cos(a) * 0.45f, -1.15f, Mathf.Sin(a) * 0.45f),
                        new Vector3(Mathf.Cos(a) * 0.92f, -1.65f, Mathf.Sin(a) * 0.92f)
                    }, 8, 0.02f, 0.02f, 6);
                }
            });

            Mesh waxMesh = Save(meshDir, "M_ChandelierCandles", f =>
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    f.AddSmoothCylinder(new Vector3(Mathf.Cos(a) * 0.92f, -1.60f, Mathf.Sin(a) * 0.92f),
                        Quaternion.identity, 0.036f, 0.030f, 0.22f, 8);
                }
            });

            Mesh flameMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path.Combine(meshDir, "M_CandleFlameDrop.mesh").Replace("\\", "/"));

            AddPart(root.transform, "ChandelierRing", ringMesh, mats.TarnishedBrass, solid: false, passableWhy: "high overhead chandelier", contributeGI: false);
            AddPart(root.transform, "ChandelierWax", waxMesh, mats.DamaskLinen, solid: false, passableWhy: "overhead chandelier candles", contributeGI: false);

            var flames = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                var fl = AddPart(root.transform, "CFlame_" + i, flameMesh, mats.CandleFlame,
                    solid: false, passableWhy: "chandelier flame", contributeGI: false);
                fl.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.92f, -1.37f, Mathf.Sin(a) * 0.92f);
                flames[i] = fl.transform;
            }
            var flk = root.AddComponent<FuneralCandleFlicker>();
            flk.flames = flames;

            return SavePrefab(root, prefabDir, "PF_HangingChandelier");
        }

        static GameObject BuildSwingingLanternPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_SwingingLantern");
            var swing = root.AddComponent<FuneralSwingingProp>();
            swing.swayAmplitudeDeg = new Vector3(3.2f, 0f, 7.5f);
            swing.frequency = 2.4f;

            Mesh hoodMesh = Save(meshDir, "M_LanternHood", f =>
            {
                f.AddTubeAlongPath(new[]
                {
                    new Vector3(-0.42f, -0.08f, 0f),
                    new Vector3(-0.18f, 0.16f, 0f),
                    new Vector3(0f, 0.02f, 0f)
                }, 8, 0.03f, 0.024f, 6);
                f.AddLathe(new Vector3(0f, -0.44f, 0f), Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0f, -0.06f), new Vector2(0.08f, 0f), new Vector2(0.19f, 0.14f),
                    new Vector2(0.24f, 0.34f), new Vector2(0.11f, 0.44f), new Vector2(0f, 0.48f)
                }, 12);
            });

            Mesh coreMesh = Save(meshDir, "M_LanternCore", f =>
                f.AddSmoothSphere(new Vector3(0f, -0.26f, 0f), new Vector3(0.11f, 0.15f, 0.11f), 10, 8), lightmapUV: false);

            AddPart(root.transform, "LanternHood", hoodMesh, mats.TarnishedBrass, solid: false, passableWhy: "high swinging exterior lantern", contributeGI: false);
            AddPart(root.transform, "LanternCore", coreMesh, mats.CandleFlame, solid: false, passableWhy: "lantern flame core", contributeGI: false);

            return SavePrefab(root, prefabDir, "PF_SwingingLantern");
        }

        static GameObject BuildVelvetBoothPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_VelvetBooth");

            Mesh woodMesh = Save(meshDir, "M_BoothWood", f =>
            {
                foreach (float dir in new[] { -1f, 1f })
                {
                    float bz = dir * 1.18f;
                    // Carved bench base + high curved backrest frame + rounded armrests
                    f.AddRoundedSlab(new Vector3(0f, 0.22f, bz), Quaternion.identity, 1.92f, 0.44f, 0.68f, 0.06f, 0.02f);
                    f.AddRoundedSlab(new Vector3(0f, 1.05f, bz + dir * 0.30f), Quaternion.identity, 1.98f, 1.32f, 0.14f, 0.09f, 0.025f);
                    foreach (float ax in new[] { -0.92f, 0.92f })
                        f.AddRoundedSlab(new Vector3(ax, 0.58f, bz), Quaternion.identity, 0.12f, 0.36f, 0.66f, 0.04f, 0.015f);
                }
                // Turned central dining table pedestal
                f.AddLathe(Vector3.zero, Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.32f, 0f), new Vector2(0.24f, 0.12f), new Vector2(0.09f, 0.45f),
                    new Vector2(0.13f, 0.72f), new Vector2(0.24f, 0.88f), new Vector2(0f, 0.88f)
                }, 12);
            });

            Mesh velvetMesh = Save(meshDir, "M_BoothVelvet", f =>
            {
                foreach (float dir in new[] { -1f, 1f })
                {
                    float bz = dir * 1.18f;
                    f.AddRoundedSlab(new Vector3(0f, 0.49f, bz - dir * 0.04f), Quaternion.identity, 1.78f, 0.16f, 0.60f, 0.06f, 0.03f);
                    f.AddRoundedSlab(new Vector3(0f, 1.06f, bz + dir * 0.20f), Quaternion.identity, 1.76f, 1.14f, 0.13f, 0.08f, 0.03f);
                }
            });

            Mesh linenMesh = Save(meshDir, "M_BoothDamaskTop", f =>
                f.AddRoundedSlab(new Vector3(0f, 0.94f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.88f, 1.05f, 0.16f, 0.10f, 0.035f));

            Mesh brassMesh = Save(meshDir, "M_BoothTableware", f =>
            {
                // Table candlestick + 2 goblets + 4 plates
                f.AddLathe(new Vector3(0f, 1.02f, 0f), Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.12f, 0f), new Vector2(0.04f, 0.18f), new Vector2(0.07f, 0.30f), new Vector2(0f, 0.30f)
                }, 10);
                foreach (float px in new[] { -0.52f, 0.52f })
                {
                    foreach (float pz in new[] { -0.28f, 0.28f })
                        f.AddSmoothCylinder(new Vector3(px, 1.02f, pz), Quaternion.identity, 0.17f, 0.19f, 0.025f, 12);
                    // Chalice
                    f.AddLathe(new Vector3(px * 0.65f, 1.02f, 0f), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.055f, 0f), new Vector2(0.018f, 0.08f), new Vector2(0.062f, 0.16f), new Vector2(0.052f, 0.21f), new Vector2(0f, 0.17f)
                    }, 10);
                }
            });

            Mesh flameMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path.Combine(meshDir, "M_CandleFlameDrop.mesh").Replace("\\", "/"));

            AddPart(root.transform, "BoothFrame", woodMesh, mats.Rosewood, solid: true);
            AddPart(root.transform, "BoothVelvet", velvetMesh, mats.OxbloodVelvet, solid: true);
            AddPart(root.transform, "TableLinen", linenMesh, mats.DamaskLinen, solid: true);
            AddPart(root.transform, "Tableware", brassMesh, mats.TarnishedBrass, solid: false, passableWhy: "small tableware on solid table");

            var fl = AddPart(root.transform, "TableCandleFlame", flameMesh, mats.CandleFlame,
                solid: false, passableWhy: "table candle flame", contributeGI: false);
            fl.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            var flk = root.AddComponent<FuneralCandleFlicker>();
            flk.flames = new[] { fl.transform };

            return SavePrefab(root, prefabDir, "PF_VelvetBooth");
        }

        static GameObject BuildEbonyKnightPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_EbonyKnight");

            Mesh lowerMesh = Save(meshDir, "M_KnightLower", f =>
            {
                foreach (float lx in new[] { -0.21f, 0.21f })
                {
                    f.AddLathe(new Vector3(lx, 0f, 0f), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.14f, 0f), new Vector2(0.10f, 0.42f), new Vector2(0.14f, 0.72f), new Vector2(0.12f, 1.12f)
                    }, 12);
                    f.AddSmoothSphere(new Vector3(lx, 0.72f, 0.04f), new Vector3(0.13f, 0.12f, 0.15f), 10, 8);
                }
                f.AddLathe(Vector3.zero, Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.36f, 1.05f), new Vector2(0.30f, 1.28f), new Vector2(0.25f, 1.40f)
                }, 14);
            });

            Mesh chestMesh = Save(meshDir, "M_KnightChest", f =>
            {
                f.AddLathe(Vector3.zero, Quaternion.identity, new Vector3(1.04f, 1f, 0.85f), new[]
                {
                    new Vector2(0.26f, 0f), new Vector2(0.42f, 0.34f), new Vector2(0.37f, 0.62f), new Vector2(0.20f, 0.76f)
                }, 14);

                foreach (float s in new[] { -1f, 1f })
                {
                    // Layered Gothic plate pauldrons + gauntleted arms resting on greatsword pommel
                    for (int lame = 0; lame < 3; lame++)
                    {
                        f.AddSmoothSphere(new Vector3(s * (0.44f + lame * 0.04f), 0.56f - lame * 0.09f, 0.02f),
                            new Vector3(0.19f - lame * 0.02f, 0.14f, 0.21f - lame * 0.02f), 10, 8);
                    }
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(s * 0.43f, 0.46f, 0.02f),
                        new Vector3(s * 0.36f, 0.16f, 0.18f),
                        new Vector3(s * 0.09f, -0.02f, 0.36f)
                    }, 10, 0.085f, 0.068f, 8);
                }

                // Ebony greatsword planted vertically before him
                f.AddLathe(new Vector3(0f, -1.36f, 0.37f), Quaternion.identity, new Vector3(1.45f, 1f, 0.32f), new[]
                {
                    new Vector2(0.005f, 0f), new Vector2(0.052f, 0.18f), new Vector2(0.060f, 1.38f), new Vector2(0.03f, 1.40f)
                }, 8);
                f.AddSmoothCylinder(new Vector3(-0.28f, 0.04f, 0.37f), Quaternion.Euler(0f, 0f, -90f), 0.028f, 0.028f, 0.56f, 8);
                f.AddSmoothSphere(new Vector3(0f, 0.24f, 0.37f), Vector3.one * 0.065f, 8, 6);
            });

            Mesh cloakMesh = Save(meshDir, "M_KnightCloak", f =>
                f.AddDrapedVelvetCurtain(new Vector3(0f, 0.70f, -0.22f), Quaternion.identity, 0.88f, 1.92f, 0.06f, 10, 8));

            // 100% SEALED ENCLOSED EBONY ARMET GREAT-HELM (face is NEVER revealed!)
            Mesh helmMesh = Save(meshDir, "M_KnightSealedHelm", f =>
            {
                f.AddLathe(Vector3.zero, Quaternion.identity, new Vector3(0.92f, 1f, 1.12f), new[]
                {
                    new Vector2(0.20f, -0.05f), new Vector2(0.18f, 0.08f), new Vector2(0.21f, 0.23f),
                    new Vector2(0.19f, 0.38f), new Vector2(0.11f, 0.49f), new Vector2(0f, 0.54f)
                }, 16);
                // Solid projecting sparrow-beak closed visor
                f.AddSmoothSphere(new Vector3(0f, 0.22f, 0.14f), new Vector3(0.15f, 0.14f, 0.16f), 12, 8);
                f.AddSmoothCylinder(new Vector3(0f, -0.07f, 0f), Quaternion.identity, 0.21f, 0.19f, 0.12f, 14);
            });

            AddPart(root.transform, "KnightLowerPlate", lowerMesh, mats.EbonyPlate, solid: true);

            var chestPivot = new GameObject("ChestPivot");
            chestPivot.transform.SetParent(root.transform, false);
            chestPivot.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            AddPart(chestPivot.transform, "KnightCuirass", chestMesh, mats.EbonyPlate, solid: true);
            AddPart(chestPivot.transform, "KnightMantel", cloakMesh, mats.BlackVelvet, solid: false, passableWhy: "knight cloak cloth");

            var helmPivot = new GameObject("SealedHelmPivot");
            helmPivot.transform.SetParent(chestPivot.transform, false);
            helmPivot.transform.localPosition = new Vector3(0f, 0.78f, 0.02f);
            AddPart(helmPivot.transform, "SealedArmetHelm", helmMesh, mats.EbonyPlate, solid: false, passableWhy: "animated knight head above solid body");

            var watcher = root.AddComponent<FuneralKnightWatcher>();
            watcher.chestPivot = chestPivot.transform;
            watcher.helmPivot = helmPivot.transform;

            return SavePrefab(root, prefabDir, "PF_EbonyKnight");
        }

        static GameObject BuildGhostMournerPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_GhostMourner");
            Mesh spiritMesh = Save(meshDir, "M_GhostMourner", f =>
            {
                f.AddLathe(Vector3.zero, Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.42f, 0f), new Vector2(0.32f, 0.65f), new Vector2(0.19f, 1.25f),
                    new Vector2(0.25f, 1.56f), new Vector2(0.10f, 1.78f), new Vector2(0.15f, 1.94f),
                    new Vector2(0.14f, 2.08f), new Vector2(0f, 2.16f)
                }, 14);
            }, lightmapUV: false);

            AddPart(root.transform, "SpiritForm", spiritMesh, mats.GhostCloth, solid: false, passableWhy: "incorporeal spectral mourner", contributeGI: false);
            var sw = root.AddComponent<FuneralSwingingProp>();
            sw.swayAmplitudeDeg = new Vector3(2.0f, 5.0f, 2.4f);
            sw.frequency = 0.85f;
            return SavePrefab(root, prefabDir, "PF_GhostMourner");
        }

        static GameObject BuildRoofStaircasePrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            // Sweeping walkable Victorian wrought-iron staircase: rises 6.26m (FloorY 2.22 -> RoofDeckY 8.48) over 8.6m Z!
            var root = new GameObject("PF_RoofStaircase");
            const int steps = 26;
            const float totalRise = 6.28f;
            const float totalRun = 8.4f;
            const float width = 1.25f;

            Mesh treadsMesh = Save(meshDir, "M_StairTreads", f =>
            {
                float stepRise = totalRise / steps;
                float stepRun = totalRun / steps;
                for (int i = 0; i < steps; i++)
                {
                    float y = (i + 0.5f) * stepRise;
                    float z = (i + 0.5f) * stepRun;
                    f.AddRoundedSlab(new Vector3(0f, y, z), Quaternion.Euler(90f, 0f, 0f), width, stepRun + 0.06f, 0.09f, 0.03f, 0.015f);
                }
                // Swept arched iron stringer beams on both sides
                foreach (float sx in new[] { -width * 0.5f, width * 0.5f })
                {
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(sx, 0.05f, 0f),
                        new Vector3(sx, totalRise * 0.5f - 0.15f, totalRun * 0.5f),
                        new Vector3(sx, totalRise - 0.05f, totalRun)
                    }, 12, 0.085f, 0.085f, 8);
                }
            });

            Mesh railMesh = Save(meshDir, "M_StairHandrails", f =>
            {
                foreach (float sx in new[] { -width * 0.52f, width * 0.52f })
                {
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(sx, 0.95f, 0f),
                        new Vector3(sx, totalRise * 0.5f + 0.95f, totalRun * 0.5f),
                        new Vector3(sx, totalRise + 0.95f, totalRun)
                    }, 12, 0.036f, 0.036f, 8);

                    for (int p = 0; p <= 6; p++)
                    {
                        float frac = (float)p / 6f;
                        f.AddSmoothCylinder(new Vector3(sx, frac * totalRise, frac * totalRun),
                            Quaternion.identity, 0.024f, 0.024f, 0.95f, 8);
                    }
                }
            });

            // Smooth walkable ramp collider aligned right on top of the treads so CharacterController glides effortlessly!
            Mesh rampMesh = Save(meshDir, "M_StairWalkRamp", f =>
            {
                float len = Mathf.Sqrt(totalRise * totalRise + totalRun * totalRun);
                float angle = -Mathf.Atan2(totalRise, totalRun) * Mathf.Rad2Deg;
                f.AddRoundedSlab(new Vector3(0f, totalRise * 0.5f, totalRun * 0.5f),
                    Quaternion.Euler(90f + angle, 0f, 0f), width, len + 0.25f, 0.14f, 0.02f, 0.01f);
            }, lightmapUV: false);

            AddPart(root.transform, "IronTreads", treadsMesh, mats.IronBlack, solid: false, passableWhy: "covered by smooth stair walk ramp collider");
            AddPart(root.transform, "BrassHandrails", railMesh, mats.TarnishedBrass, solid: true);

            var rampCol = new GameObject("StairWalkCollider");
            rampCol.transform.SetParent(root.transform, false);
            var mc = rampCol.AddComponent<MeshCollider>();
            mc.sharedMesh = rampMesh;

            return SavePrefab(root, prefabDir, "PF_RoofStaircase");
        }

        static GameObject BuildVestibuleGangwayPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            // Spans the 4.0m gap between adjacent carriages at BOTH interior FloorY (2.22) and RoofDeckY (8.48)!
            var root = new GameObject("PF_VestibuleGangway");

            Mesh ironMesh = Save(meshDir, "M_VestibuleIron", f =>
            {
                // Lower wide gangway bridge deck
                f.AddRoundedSlab(new Vector3(0f, FloorY - 0.06f, 0f), Quaternion.Euler(90f, 0f, 0f), 3.15f, 4.55f, 0.14f, 0.06f, 0.02f);
                // Upper roof-to-roof catwalk bridge deck
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.045f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.55f, 4.45f, 0.10f, 0.06f, 0.02f);
                // Flexible gothic accordion bellows ribs arching overhead
                foreach (float bz in new[] { -1.35f, 0f, 1.35f })
                    f.AddGothicArch(new Vector3(0f, FloorY, bz), Quaternion.identity, 1.56f, 2.55f, 3.92f, 0.24f, 0.34f, 8);
                // Heavy catenary coupling chains slung underneath
                foreach (float cx in new[] { -0.95f, 0.95f })
                {
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(cx, 1.75f, -2.1f),
                        new Vector3(cx * 1.06f, 1.15f, 0f),
                        new Vector3(cx, 1.75f, 2.1f)
                    }, 10, 0.065f, 0.065f, 6);
                }
            });

            Mesh railMesh = Save(meshDir, "M_VestibuleRails", f =>
            {
                // Lower waist balustrades + upper roof bridge handrails
                foreach (float sx in new[] { -1.52f, 1.52f })
                {
                    f.AddSmoothCylinder(new Vector3(sx, FloorY + 0.96f, -2.15f), Quaternion.Euler(90f, 0f, 0f), 0.04f, 0.04f, 4.3f, 8);
                    f.AddSmoothCylinder(new Vector3(sx, FloorY + 0.50f, -2.15f), Quaternion.Euler(90f, 0f, 0f), 0.025f, 0.025f, 4.3f, 8);
                    for (float z = -1.6f; z <= 1.6f; z += 0.8f)
                        f.AddSmoothCylinder(new Vector3(sx, FloorY, z), Quaternion.identity, 0.028f, 0.028f, 0.98f, 6);
                }
                foreach (float rx in new[] { -1.32f, 1.32f })
                {
                    f.AddSmoothCylinder(new Vector3(rx, RoofDeckY + 0.88f, -2.15f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 4.3f, 8);
                    f.AddSmoothCylinder(new Vector3(rx, RoofDeckY + 0.46f, -2.15f), Quaternion.Euler(90f, 0f, 0f), 0.024f, 0.024f, 4.3f, 8);
                    for (float z = -1.5f; z <= 1.5f; z += 1.5f)
                        f.AddSmoothCylinder(new Vector3(rx, RoofDeckY, z), Quaternion.identity, 0.030f, 0.030f, 0.90f, 6);
                }
            });

            AddPart(root.transform, "GangwayIron", ironMesh, mats.IronBlack, solid: true);
            AddPart(root.transform, "GangwayBrassRails", railMesh, mats.TarnishedBrass, solid: true);

            return SavePrefab(root, prefabDir, "PF_VestibuleGangway");
        }

        static GameObject BuildViaductArchPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_ViaductArch");
            Mesh archMesh = Save(meshDir, "M_TwinViaductArch", f =>
            {
                // Twin monumental pointed gothic stone arches beneath Main Track (x=0) & Sister Track (x=16.5)
                foreach (float vx in new[] { 0f, 16.5f })
                {
                    f.AddGothicArch(new Vector3(vx, -13.5f, 0f), Quaternion.Euler(0f, 90f, 0f),
                        9.6f, 7.2f, 12.1f, 1.65f, 5.2f, 9);
                }
            }, lightmapUV: false);

            Mesh lampPostMesh = Save(meshDir, "M_ViaductBollard", f =>
            {
                f.AddLathe(new Vector3(-4.65f, 0f, 0f), Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.32f, 0f), new Vector2(0.18f, 0.55f), new Vector2(0.10f, 2.2f), new Vector2(0.24f, 2.6f), new Vector2(0f, 2.95f)
                }, 10);
            }, lightmapUV: false);

            Mesh orbMesh = Save(meshDir, "M_ViaductLanternOrb", f =>
                f.AddSmoothSphere(new Vector3(-4.65f, 2.65f, 0f), Vector3.one * 0.22f, 8, 6), lightmapUV: false);

            AddPart(root.transform, "StonePiers", archMesh, mats.ViaductStone, solid: false, passableWhy: "scrolling viaduct scenery", contributeGI: false);
            AddPart(root.transform, "ParapetBollard", lampPostMesh, mats.IronBlack, solid: false, passableWhy: "scrolling parapet bollard", contributeGI: false);
            AddPart(root.transform, "ParapetLantern", orbMesh, mats.SpectralTealGlow, solid: false, passableWhy: "scrolling spectral lantern", contributeGI: false);

            return SavePrefab(root, prefabDir, "PF_ViaductArch");
        }

        static GameObject BuildSleeperPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_Sleeper");
            Mesh m = Save(meshDir, "M_BogOakSleeper", f =>
                f.AddRoundedSlab(new Vector3(0f, 0.02f, 0f), Quaternion.Euler(90f, 0f, 0f), 5.2f, 0.36f, 0.16f, 0.06f, 0.025f), lightmapUV: false);
            AddPart(root.transform, "Timber", m, mats.BogOak, solid: false, passableWhy: "scrolling sleeper on solid viaduct deck", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_Sleeper");
        }

        static GameObject BuildGnarledOakPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_GnarledOak");
            Mesh trunk = Save(meshDir, "M_GnarledOakTrunk", f =>
            {
                // Twisted central trunk
                f.AddTubeAlongPath(new[]
                {
                    new Vector3(0f, -0.6f, 0f),
                    new Vector3(0.25f, 2.2f, 0.14f),
                    new Vector3(-0.22f, 5.2f, -0.15f),
                    new Vector3(0.12f, 7.6f, 0.08f)
                }, 12, 0.68f, 0.28f, 9);

                // 4 Flared organic buttress roots
                for (int r = 0; r < 4; r++)
                {
                    float a = r * Mathf.PI * 0.5f + 0.35f;
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(Mathf.Cos(a) * 1.85f, -0.7f, Mathf.Sin(a) * 1.85f),
                        new Vector3(Mathf.Cos(a) * 0.82f, 0.65f, Mathf.Sin(a) * 0.82f),
                        new Vector3(0f, 2.2f, 0f)
                    }, 7, 0.32f, 0.16f, 7);
                }

                // 4 Spreading weeping boughs
                for (int b = 0; b < 4; b++)
                {
                    float a = b * Mathf.PI * 0.5f + 0.75f;
                    float reach = 3.2f + (b % 2) * 0.85f;
                    float topY = 9.4f + (b % 3) * 1.1f;
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(0.05f, 6.2f, 0.05f),
                        new Vector3(Mathf.Cos(a) * reach * 0.58f, topY - 1.2f, Mathf.Sin(a) * reach * 0.58f),
                        new Vector3(Mathf.Cos(a) * reach, topY, Mathf.Sin(a) * reach)
                    }, 8, 0.24f, 0.10f, 7);
                }
            }, lightmapUV: false);

            Mesh canopy = Save(meshDir, "M_GnarledOakCanopy", f =>
            {
                for (int b = 0; b < 4; b++)
                {
                    float a = b * Mathf.PI * 0.5f + 0.75f;
                    float reach = 3.1f + (b % 2) * 0.7f;
                    f.AddSmoothSphere(new Vector3(Mathf.Cos(a) * reach, 9.6f + (b % 3) * 0.8f, Mathf.Sin(a) * reach),
                        new Vector3(2.9f, 1.75f, 2.6f), 11, 7);
                }
                f.AddSmoothSphere(new Vector3(0f, 11.4f, 0f), new Vector3(3.4f, 2.1f, 3.2f), 12, 7);
            }, lightmapUV: false);

            AddPart(root.transform, "Trunk", trunk, mats.TreeBark, solid: false, passableWhy: "scrolling distant forest oak", contributeGI: false);
            AddPart(root.transform, "Canopy", canopy, mats.TreeFoliage, solid: false, passableWhy: "scrolling distant forest canopy", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_GnarledOak");
        }

        static GameObject BuildWeepingPinePrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_WeepingGhostPine");
            Mesh trunk = Save(meshDir, "M_GhostPineTrunk", f =>
            {
                f.AddTubeAlongPath(new[]
                {
                    new Vector3(0f, -0.6f, 0f), new Vector3(0.14f, 5.5f, -0.1f),
                    new Vector3(-0.10f, 11.5f, 0.12f), new Vector3(0f, 16.5f, 0f)
                }, 10, 0.44f, 0.12f, 8);
            }, lightmapUV: false);

            Mesh foliage = Save(meshDir, "M_GhostPineCanopy", f =>
            {
                for (int tier = 0; tier < 5; tier++)
                {
                    float frac = tier / 4f;
                    float y = 4.2f + tier * 2.75f;
                    float rad = 3.65f * (1f - frac * 0.58f);
                    f.AddLathe(new Vector3(0f, y, 0f), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(rad, -0.75f), new Vector2(rad * 0.78f, 0.25f),
                        new Vector2(rad * 0.36f, 1.25f), new Vector2(0.06f, 2.1f)
                    }, 12);
                }
            }, lightmapUV: false);

            AddPart(root.transform, "Trunk", trunk, mats.TreeBark, solid: false, passableWhy: "scrolling distant pine", contributeGI: false);
            AddPart(root.transform, "Boughs", foliage, mats.GhostFoliage, solid: false, passableWhy: "scrolling distant pine boughs", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_WeepingGhostPine");
        }

        static GameObject BuildObsidianMonolithPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_ObsidianMonolith");
            Mesh stone = Save(meshDir, "M_ObsidianMonolith", f =>
            {
                // Tall sculpted tapered gothic obelisk spire with curved organic crown
                f.AddLathe(Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1f, 0.72f), new[]
                {
                    new Vector2(1.85f, -1.0f), new Vector2(1.55f, 2.5f), new Vector2(1.22f, 8.5f),
                    new Vector2(0.88f, 14.5f), new Vector2(0.45f, 18.2f), new Vector2(0f, 20.5f)
                }, 8);
            }, lightmapUV: false);

            Mesh runes = Save(meshDir, "M_MonolithRunes", f =>
            {
                foreach (float ry in new[] { 6.5f, 10.8f, 14.4f })
                    f.AddTorus(new Vector3(0f, ry, 0f), Quaternion.identity, 1.18f - (ry - 6f) * 0.04f, 0.08f, 16, 6);
            }, lightmapUV: false);

            AddPart(root.transform, "MonolithBody", stone, mats.EbonyPlate, solid: false, passableWhy: "scrolling distant obsidian monolith", contributeGI: false);
            AddPart(root.transform, "SpectralRings", runes, mats.EtherealVioletGlow, solid: false, passableWhy: "monolith spectral glow rings", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_ObsidianMonolith");
        }

        static GameObject BuildHorizonRidgePrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_HorizonRidge");
            Mesh dome = Save(meshDir, "M_HorizonRidgeDome", f => f.AddOrganicHillDome(54f, 28f, 78f, 16, 9, seed: 3), lightmapUV: false);
            AddPart(root.transform, "RidgeDome", dome, mats.DistantRidge, solid: false, passableWhy: "distant horizon ridge", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_HorizonRidge");
        }

        static GameObject BuildTrailingCoachPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats)
        {
            var root = new GameObject("PF_TrailingCoach");
            Mesh body = Save(meshDir, "M_TrailingCoachBody", f =>
            {
                f.AddCoachHull(23f, 3.65f);
                f.AddClerestoryRoof(23.2f, 7.05f, 4.05f);
                foreach (float sx in new[] { -3.65f, 3.65f })
                    f.AddRoundedSlab(new Vector3(sx, 4.65f, 0f), Quaternion.Euler(0f, 90f, 0f), 22.6f, 4.9f, 0.25f, 0.06f, 0.02f);
            }, lightmapUV: false);

            Mesh glowBand = Save(meshDir, "M_TrailingCoachWindows", f =>
            {
                foreach (float sx in new[] { -3.82f, 3.82f })
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float az = -8.4f + i * 4.2f;
                        f.AddLancetPane(new Vector3(sx, 3.85f, az), Quaternion.Euler(0f, 90f, 0f), 1.15f, 1.45f, 2.55f, 0.12f, 5);
                    }
                }
            }, lightmapUV: false);

            AddPart(root.transform, "SilhouetteHull", body, mats.IronBlack, solid: false, passableWhy: "distant endless trailing coach", contributeGI: false);
            AddPart(root.transform, "GlowWindows", glowBand, mats.StainedGlass, solid: false, passableWhy: "distant trailing coach windows", contributeGI: false);
            return SavePrefab(root, prefabDir, "PF_TrailingCoach");
        }

        static GameObject BuildSisterTrainPrefab(string meshDir, string prefabDir, FuneralMaterialLibrary mats, Mesh beamMesh)
        {
            var root = new GameObject("PF_SisterTrain");
            root.AddComponent<FuneralSisterExpress>();

            Mesh sisterIron = Save(meshDir, "M_SisterTrainIron", f =>
            {
                // Sister locomotive boiler & 3 gothic coaches
                f.AddSmoothCylinder(new Vector3(0f, 5.1f, 42f), Quaternion.Euler(90f, 0f, 0f), 2.9f, 3.1f, 22f, 18);
                f.AddClerestoryRoof(23f, 7.05f, 4.0f);
                f.AddCoachHull(23f, 3.7f);
                foreach (float cz in new[] { -28f, 0f, 28f })
                {
                    f.AddBeveledExtrusion(FuneralMeshFactory.BuildRoundedRectPoly(7.4f, 4.8f, 0.35f, 3), 22.8f, 0.06f,
                        Matrix4x4.TRS(new Vector3(0f, 4.65f, cz), Quaternion.identity, Vector3.one));
                }
            }, lightmapUV: false);

            Mesh sisterGlass = Save(meshDir, "M_SisterTrainGlass", f =>
            {
                foreach (float cz in new[] { -28f, 0f, 28f })
                {
                    foreach (float sx in new[] { -3.78f, 3.78f })
                    {
                        for (int i = 0; i < 5; i++)
                            f.AddLancetPane(new Vector3(sx, 3.75f, cz - 8.4f + i * 4.2f), Quaternion.Euler(0f, 90f, 0f), 1.2f, 1.55f, 2.75f, 0.14f, 5);
                    }
                }
            }, lightmapUV: false);

            AddPart(root.transform, "SisterIron", sisterIron, mats.EbonyPlate, solid: false, passableWhy: "passing parallel Sister Express", contributeGI: false);
            AddPart(root.transform, "SisterGlass", sisterGlass, mats.StainedGlass, solid: false, passableWhy: "passing Sister Express windows", contributeGI: false);

            // Twin blazing golden fog-beam cones piercing ahead from Sister Express locomotive (+Z)
            foreach (float lx in new[] { -2.1f, 2.1f })
            {
                var cone = AddPart(root.transform, "SisterFogBeam_" + (lx < 0 ? "L" : "R"), beamMesh, mats.LightShaftHeadlamp,
                    solid: false, passableWhy: "Sister Express volumetric fog beam", contributeGI: false);
                cone.transform.localPosition = new Vector3(lx, 5.2f, 64f);
                cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cone.transform.localScale = new Vector3(0.7f, 1.0f, 0.7f);
            }

            return SavePrefab(root, prefabDir, "PF_SisterTrain");
        }

        // =========================================================================
        // 2. THE SIX BESPOKE FUNERAL EXPRESS TRAIN SECTIONS
        // =========================================================================

        static GameObject BuildCoach0Arrival(string meshDir, string prefabDir, FuneralMaterialLibrary mats, PrefabLibrary lib,
            Mesh hull, Mesh roofShort, Mesh floorDeck, Mesh roofWalk, Mesh roofRails, Mesh bogieWheel, Mesh coneMesh)
        {
            var root = new GameObject("PF_Coach0_ArrivalSanctuary");
            BuildCoachSideAndEndWalls(meshDir, "Coach0", openRearVeranda: true, openBaySideWindow: true, isConservatory: false,
                out Mesh ironW, out Mesh woodW, out Mesh brassT, out Mesh glassP);

            // Curved Art Nouveau Rear Veranda Balustrade (Z = -12..-6.2) with open port stair gate
            Mesh verandaRail = Save(meshDir, "M_Coach0_VerandaBalustrade", f =>
            {
                // Rear sweeping arc stops cleanly short of port stair gate so Warlock walks right onto stair!
                f.AddTorus(new Vector3(0f, FloorY + 1.05f, -7.8f), Quaternion.identity, 3.68f, 0.075f, 22, 8, Mathf.PI * 1.12f, Mathf.PI * 0.88f);
                f.AddTorus(new Vector3(0f, FloorY + 0.52f, -7.8f), Quaternion.identity, 3.68f, 0.042f, 22, 6, Mathf.PI * 1.12f, Mathf.PI * 0.88f);
                for (int i = 2; i <= 14; i++)
                {
                    float a = Mathf.PI + Mathf.PI * i / 14f;
                    f.AddSmoothCylinder(new Vector3(Mathf.Cos(a) * 3.68f, FloorY, -7.8f + Mathf.Sin(a) * 3.68f),
                        Quaternion.identity, 0.038f, 0.032f, 1.08f, 8);
                }
                // Starboard side rail connecting veranda to bulkhead
                f.AddSmoothCylinder(new Vector3(3.68f, FloorY + 1.05f, -7.8f), Quaternion.Euler(90f, 0f, 0f), 0.065f, 0.065f, 1.65f, 8);
                // Port lower stair boarding landing connecting Rear Veranda seamlessly to RearRoofStaircase!
                f.AddRoundedSlab(new Vector3(-4.15f, FloorY - 0.07f, -9.5f), Quaternion.Euler(90f, 0f, 0f), 1.85f, 2.85f, 0.16f, 0.08f, 0.02f);
            });

            Mesh canopyDrapes = Save(meshDir, "M_Coach0_VelvetCanopy", f =>
            {
                foreach (float sx in new[] { -3.45f, 3.45f })
                {
                    f.AddDrapedVelvetCurtain(new Vector3(sx, 6.75f, -2.0f), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 3.4f, 4.2f, 0.09f, 12, 8);
                    f.AddDrapedVelvetCurtain(new Vector3(sx, 6.75f, 6.2f), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 3.4f, 4.2f, 0.09f, 12, 8);
                }
            });

            Mesh roofShortWalk = Save(meshDir, "M_Coach0_RoofWalk", f =>
            {
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.045f, 4.1f), Quaternion.Euler(90f, 0f, 0f), 2.55f, 16.0f, 0.09f, 0.08f, 0.02f);
                // Side landing platform connecting exterior stair cleanly onto roof catwalk
                f.AddRoundedSlab(new Vector3(-2.65f, RoofDeckY - 0.045f, -0.5f), Quaternion.Euler(90f, 0f, 0f), 3.25f, 2.35f, 0.10f, 0.08f, 0.02f);
            });

            AddPart(root.transform, "UnderframeHull", hull, mats.IronBlack, solid: true);
            AddPart(root.transform, "FloorDeck", floorDeck, mats.Rosewood, solid: true);
            AddPart(root.transform, "IronWalls", ironW, mats.IronBlack, solid: true);
            AddPart(root.transform, "WoodWalls", woodW, mats.Rosewood, solid: true);
            AddPart(root.transform, "BrassTrim", brassT, mats.TarnishedBrass, solid: false, passableWhy: "wall moldings and overhead ribs");
            AddPart(root.transform, "StainedGlass", glassP, mats.StainedGlass, solid: true);

            var rRoof = AddPart(root.transform, "ClerestoryRoof", roofShort, mats.IronBlack, solid: true);
            rRoof.transform.localPosition = new Vector3(0f, 0f, 4.2f);
            AddPart(root.transform, "RoofCatwalk", roofShortWalk, mats.Rosewood, solid: true);
            AddPart(root.transform, "VerandaBalustrade", verandaRail, mats.TarnishedBrass, solid: true);
            AddPart(root.transform, "VelvetCanopyDrapes", canopyDrapes, mats.BlackVelvet, solid: false, passableWhy: "draped velvet mourning curtains");

            // Exterior curved wrought-iron roof access stair on port side (Z = -9.0 -> -0.6, FloorY -> RoofDeckY)
            SpawnPrefabChild(lib.RoofStaircase, root.transform, "RearRoofStaircase", new Vector3(-4.22f, FloorY, -9.2f), Quaternion.identity);

            // Candelabras & Chandelier welcoming the arriving Warlock
            foreach (float cx in new[] { -2.65f, 2.65f })
            {
                SpawnPrefabChild(lib.Candelabra, root.transform, $"SanctuaryCandelabra_{(cx < 0 ? "L" : "R")}_1", new Vector3(cx, FloorY, -3.5f), Quaternion.identity);
                SpawnPrefabChild(lib.Candelabra, root.transform, $"SanctuaryCandelabra_{(cx < 0 ? "L" : "R")}_2", new Vector3(cx, FloorY, 6.2f), Quaternion.identity);
            }
            SpawnPrefabChild(lib.Chandelier, root.transform, "SanctuaryChandelier", new Vector3(0f, 7.25f, 3.2f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternL", new Vector3(-4.22f, 6.75f, 9.8f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternR", new Vector3(4.22f, 6.75f, 9.8f), Quaternion.Euler(0f, 180f, 0f));

            AddCoachBogieWheels(root.transform, bogieWheel, mats.IronBlack);
            AddWindowLightShafts(root.transform, coneMesh, mats.LightShaftWarm, new[] { -1.9f, 5.7f });

            // Baked warm sanctuary candlelight pools (URP Linear physical intensity!)
            AddBakedPointLight(root.transform, "BakedCandleLight_A", new Vector3(0f, 5.2f, -3.2f), FuneralPalette.CandleAmber, 42f, 18f);
            AddBakedPointLight(root.transform, "BakedCandleLight_B", new Vector3(0f, 5.2f, 5.8f), FuneralPalette.CandleAmber, 42f, 18f);
            AddBakedPointLight(root.transform, "BakedVerandaGlow", new Vector3(0f, 4.8f, -9.2f), FuneralPalette.EtherealViolet, 26f, 15f);

            return SavePrefab(root, prefabDir, "PF_Coach0_ArrivalSanctuary");
        }

        static GameObject BuildCoach1Casket(string meshDir, string prefabDir, FuneralMaterialLibrary mats, PrefabLibrary lib,
            Mesh hull, Mesh roofFull, Mesh floorDeck, Mesh carpet, Mesh roofWalk, Mesh roofRails, Mesh bogieWheel, Mesh coneMesh)
        {
            var root = new GameObject("PF_Coach1_CasketNave");
            BuildCoachSideAndEndWalls(meshDir, "Coach1", openRearVeranda: false, openBaySideWindow: true, isConservatory: false,
                out Mesh ironW, out Mesh woodW, out Mesh brassT, out Mesh glassP);

            // Black velvet mourning drapes & side reliquary alcoves
            Mesh drapes = Save(meshDir, "M_Coach1_MourningDrapes", f =>
            {
                foreach (float sx in new[] { -3.45f, 3.45f })
                {
                    foreach (float dz in new[] { -7.5f, 0f, 7.5f })
                        f.AddDrapedVelvetCurtain(new Vector3(sx, 6.75f, dz), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 2.8f, 4.35f, 0.10f, 12, 8);
                }
            });

            // Velvet-cushioned mourning pews flanking front & rear of the grand catafalque
            Mesh pews = Save(meshDir, "M_Coach1_MourningPews", f =>
            {
                foreach (float sx in new[] { -2.75f, 2.75f })
                {
                    foreach (float pz in new[] { -8.6f, 8.6f })
                    {
                        f.AddRoundedSlab(new Vector3(sx, FloorY + 0.34f, pz), Quaternion.identity, 1.35f, 0.56f, 2.65f, 0.08f, 0.03f);
                        f.AddRoundedSlab(new Vector3(sx + Mathf.Sign(sx) * 0.56f, FloorY + 0.92f, pz), Quaternion.identity, 0.18f, 0.96f, 2.65f, 0.08f, 0.03f);
                    }
                }
            });

            AddPart(root.transform, "UnderframeHull", hull, mats.IronBlack, solid: true);
            AddPart(root.transform, "FloorDeck", floorDeck, mats.Rosewood, solid: true);
            AddPart(root.transform, "AisleCarpet", carpet, mats.CarpetRunner, solid: false, passableWhy: "thin carpet resting on solid floor");
            AddPart(root.transform, "IronWalls", ironW, mats.IronBlack, solid: true);
            AddPart(root.transform, "WoodWalls", woodW, mats.Rosewood, solid: true);
            AddPart(root.transform, "BrassTrim", brassT, mats.TarnishedBrass, solid: false, passableWhy: "interior ribs and moldings");
            AddPart(root.transform, "StainedGlass", glassP, mats.StainedGlass, solid: true);
            AddPart(root.transform, "ClerestoryRoof", roofFull, mats.IronBlack, solid: true);
            AddPart(root.transform, "RoofCatwalk", roofWalk, mats.Rosewood, solid: true);
            AddPart(root.transform, "RoofRails", roofRails, mats.TarnishedBrass, solid: true);
            AddPart(root.transform, "MourningDrapes", drapes, mats.BlackVelvet, solid: false, passableWhy: "draped velvet curtains");
            AddPart(root.transform, "MourningPews", pews, mats.BlackVelvet, solid: true);

            // GRAND CENTERPIECE CATAFALQUE & VICTORIAN FUNERAL COFFIN (leaving generous 1.8m walkways on BOTH sides!)
            SpawnPrefabChild(lib.OrnateCoffin, root.transform, "GrandCatafalqueCoffin", new Vector3(0f, FloorY, 0f), Quaternion.identity, Vector3.one * 1.12f);

            // Two smaller side reliquary coffins resting diagonally in quiet mourning alcoves
            SpawnPrefabChild(lib.OrnateCoffin, root.transform, "SideReliquaryCoffin_L", new Vector3(-2.62f, FloorY, -4.4f), Quaternion.Euler(0f, 12f, 0f), Vector3.one * 0.62f);
            SpawnPrefabChild(lib.OrnateCoffin, root.transform, "SideReliquaryCoffin_R", new Vector3(2.62f, FloorY, 4.4f), Quaternion.Euler(0f, -12f, 0f), Vector3.one * 0.62f);

            // 8 Towering 7-branch Candelabras bathing the caskets in warm candle-gold!
            foreach (float cx in new[] { -2.45f, 2.45f })
            {
                foreach (float cz in new[] { -9.6f, -2.5f, 2.5f, 9.6f })
                    SpawnPrefabChild(lib.Candelabra, root.transform, $"NaveCandelabra_{(cx < 0 ? "L" : "R")}_{cz:0}", new Vector3(cx, FloorY, cz), Quaternion.identity);
            }

            // Twin swinging gothic chandeliers overhead
            SpawnPrefabChild(lib.Chandelier, root.transform, "NaveChandelier_A", new Vector3(0f, 7.25f, -5.8f), Quaternion.identity);
            SpawnPrefabChild(lib.Chandelier, root.transform, "NaveChandelier_B", new Vector3(0f, 7.25f, 5.8f), Quaternion.identity);

            // Subtle overhead volumetric beam crowning the central coffin
            var casketBeam = AddPart(root.transform, "CatafalqueLightBeam", coneMesh, mats.LightShaftWarm,
                solid: false, passableWhy: "volumetric overhead beam", contributeGI: false);
            casketBeam.transform.localPosition = new Vector3(0f, 7.2f, 0f);
            casketBeam.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            casketBeam.transform.localScale = new Vector3(1.1f, 0.62f, 1.1f);

            // Silent spectral mourner bowing beside the coffin
            SpawnPrefabChild(lib.GhostMourner, root.transform, "CoffinMourner", new Vector3(-1.85f, FloorY, 0.35f), Quaternion.Euler(0f, 90f, 0f));

            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternL", new Vector3(-4.22f, 6.75f, -9.8f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternR", new Vector3(4.22f, 6.75f, 9.8f), Quaternion.Euler(0f, 180f, 0f));

            AddCoachBogieWheels(root.transform, bogieWheel, mats.IronBlack);
            AddWindowLightShafts(root.transform, coneMesh, mats.LightShaftWarm, new[] { -1.9f, 5.7f });

            AddBakedPointLight(root.transform, "BakedCasketGlow", new Vector3(0f, 5.3f, 0f), FuneralPalette.CandleAmber, 58f, 20f);
            AddBakedPointLight(root.transform, "BakedCasketLow", new Vector3(0f, 3.9f, 0f), FuneralPalette.CandleAmber, 32f, 14f);
            AddBakedPointLight(root.transform, "BakedNaveRear", new Vector3(0f, 5.1f, -8.2f), FuneralPalette.CandleAmber, 40f, 16f);
            AddBakedPointLight(root.transform, "BakedNaveFront", new Vector3(0f, 5.1f, 8.2f), FuneralPalette.CandleAmber, 40f, 16f);

            return SavePrefab(root, prefabDir, "PF_Coach1_CasketNave");
        }

        static GameObject BuildCoach2Dining(string meshDir, string prefabDir, FuneralMaterialLibrary mats, PrefabLibrary lib,
            Mesh hull, Mesh roofFull, Mesh floorDeck, Mesh carpet, Mesh roofWalk, Mesh roofRails, Mesh bogieWheel, Mesh coneMesh)
        {
            var root = new GameObject("PF_Coach2_DiningWake");
            BuildCoachSideAndEndWalls(meshDir, "Coach2", openRearVeranda: false, openBaySideWindow: true, isConservatory: false,
                out Mesh ironW, out Mesh woodW, out Mesh brassT, out Mesh glassP);

            AddPart(root.transform, "UnderframeHull", hull, mats.IronBlack, solid: true);
            AddPart(root.transform, "FloorDeck", floorDeck, mats.Rosewood, solid: true);
            AddPart(root.transform, "AisleCarpet", carpet, mats.CarpetRunner, solid: false, passableWhy: "aisle runner on solid floor");
            AddPart(root.transform, "IronWalls", ironW, mats.IronBlack, solid: true);
            AddPart(root.transform, "WoodWalls", woodW, mats.Rosewood, solid: true);
            AddPart(root.transform, "BrassTrim", brassT, mats.TarnishedBrass, solid: false, passableWhy: "interior moldings");
            AddPart(root.transform, "StainedGlass", glassP, mats.StainedGlass, solid: true);
            AddPart(root.transform, "ClerestoryRoof", roofFull, mats.IronBlack, solid: true);
            AddPart(root.transform, "RoofCatwalk", roofWalk, mats.Rosewood, solid: true);
            AddPart(root.transform, "RoofRails", roofRails, mats.TarnishedBrass, solid: true);

            // 8 Facing Tufted Oxblood-Velvet Wake Booths with Damask Tables & Brass Candelabras
            for (int b = 0; b < 4; b++)
            {
                float tz = -8.1f + b * 5.4f;
                foreach (float tx in new[] { -2.42f, 2.42f })
                    SpawnPrefabChild(lib.VelvetBooth, root.transform, $"WakeBooth_{(tx < 0 ? "L" : "R")}_{b}", new Vector3(tx, FloorY, tz), Quaternion.identity);
            }

            // Seated & drifting translucent ghostly wake guests
            SpawnPrefabChild(lib.GhostMourner, root.transform, "WakeSpirit_1", new Vector3(-2.35f, FloorY + 0.35f, -3.7f), Quaternion.identity);
            SpawnPrefabChild(lib.GhostMourner, root.transform, "WakeSpirit_2", new Vector3(2.35f, FloorY + 0.35f, 3.8f), Quaternion.Euler(0f, 180f, 0f));
            SpawnPrefabChild(lib.GhostMourner, root.transform, "WakeSpirit_3", new Vector3(-2.35f, FloorY + 0.35f, 7.0f), Quaternion.identity);

            SpawnPrefabChild(lib.Chandelier, root.transform, "DiningChandelier_A", new Vector3(0f, 7.25f, -5.5f), Quaternion.identity);
            SpawnPrefabChild(lib.Chandelier, root.transform, "DiningChandelier_B", new Vector3(0f, 7.25f, 5.5f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternL", new Vector3(-4.22f, 6.75f, -9.8f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternR", new Vector3(4.22f, 6.75f, 9.8f), Quaternion.Euler(0f, 180f, 0f));

            AddCoachBogieWheels(root.transform, bogieWheel, mats.IronBlack);
            AddWindowLightShafts(root.transform, coneMesh, mats.LightShaftWarm, new[] { -1.9f, 5.7f });

            AddBakedPointLight(root.transform, "BakedDining_A", new Vector3(0f, 5.2f, -6.5f), FuneralPalette.CandleAmber, 46f, 18f);
            AddBakedPointLight(root.transform, "BakedDining_Mid", new Vector3(0f, 4.9f, 0f), FuneralPalette.CandleAmber, 38f, 16f);
            AddBakedPointLight(root.transform, "BakedDining_B", new Vector3(0f, 5.2f, 6.5f), FuneralPalette.CandleAmber, 46f, 18f);

            return SavePrefab(root, prefabDir, "PF_Coach2_DiningWake");
        }

        static GameObject BuildCoach3LibraryConservatory(string meshDir, string prefabDir, FuneralMaterialLibrary mats, PrefabLibrary lib,
            Mesh hull, Mesh roofHalf, Mesh floorDeck, Mesh roofWalk, Mesh roofRails, Mesh bogieWheel, Mesh coneMesh)
        {
            var root = new GameObject("PF_Coach3_LibraryConservatory");
            BuildCoachSideAndEndWalls(meshDir, "Coach3", openRearVeranda: false, openBaySideWindow: true, isConservatory: true,
                out Mesh ironW, out Mesh woodW, out Mesh brassT, out Mesh glassP);

            // Split roof: Sleek elliptical vaulted glass conservatory dome (rises cleanly to Y=8.38 below RoofDeckY=8.48!)
            Mesh glassDome = Save(meshDir, "M_Coach3_ConservatoryDome", f =>
                f.AddBarrelVaultShell(new Vector3(0f, 7.00f, -6.2f), 4.02f, 3.78f, 11.4f, 18, heightRatio: 0.34f));

            Mesh domeRibs = Save(meshDir, "M_Coach3_DomeRibs", f =>
            {
                // Graceful arched brass greenhouse ribs curving UPWARD over the elliptical dome!
                for (float rz = -11.5f; rz <= -0.8f; rz += 2.65f)
                {
                    var arcPts = new List<Vector3>();
                    for (int s = 0; s <= 12; s++)
                    {
                        float a = Mathf.PI * s / 12f;
                        arcPts.Add(new Vector3(Mathf.Cos(a) * 3.98f, 7.00f + Mathf.Sin(a) * 1.38f, rz));
                    }
                    f.AddTubeAlongPath(arcPts, 14, 0.068f, 0.068f, 8);
                }
            });

            // Raised cast-iron conservatory planter troughs + botanical weeping tendrils + glowing lantern fungi
            Mesh planters = Save(meshDir, "M_Coach3_Planters", f =>
            {
                foreach (float px in new[] { -2.62f, 2.62f })
                {
                    f.AddRoundedSlab(new Vector3(px, FloorY + 0.36f, -6.2f), Quaternion.Euler(90f, 0f, 0f), 1.55f, 10.2f, 0.72f, 0.14f, 0.03f);
                }
            });

            Mesh rootsMesh = Save(meshDir, "M_Coach3_ConservatoryRoots", f =>
            {
                for (float rz = -10.2f; rz <= -2.2f; rz += 3.8f)
                {
                    foreach (float rx in new[] { -2.62f, 2.62f })
                    {
                        f.AddTubeAlongPath(new[]
                        {
                            new Vector3(rx, FloorY + 0.68f, rz),
                            new Vector3(rx * 0.82f, FloorY + 2.5f, rz + Mathf.Sin(rz) * 0.75f),
                            new Vector3(rx * 0.45f, FloorY + 4.4f, rz - Mathf.Cos(rz) * 0.65f),
                            new Vector3(rx * 0.15f, FloorY + 5.9f, rz)
                        }, 12, 0.16f, 0.055f, 8);
                    }
                }
            });

            Mesh fungiGlow = Save(meshDir, "M_Coach3_LanternFungi", f =>
            {
                // Delicate clustered bioluminescent Art Nouveau fairy-bell blooms on curved S-stems
                for (float rz = -10.0f; rz <= -2.4f; rz += 2.6f)
                {
                    foreach (float rx in new[] { -2.55f, 2.55f })
                    {
                        float sgn = Mathf.Sign(rx);
                        for (int c = 0; c < 3; c++)
                        {
                            float h = 0.42f + c * 0.24f + Mathf.Abs(Mathf.Sin(rz * 1.7f + c)) * 0.22f;
                            float ox = rx - sgn * (c - 1) * 0.22f;
                            float oz = rz + (c - 1) * 0.28f;
                            Vector3 tip = new Vector3(ox - sgn * 0.14f, FloorY + 0.70f + h, oz);
                            f.AddTubeAlongPath(new[]
                            {
                                new Vector3(ox, FloorY + 0.68f, oz),
                                new Vector3(ox + sgn * 0.08f, FloorY + 0.70f + h * 0.55f, oz),
                                tip
                            }, 7, 0.032f, 0.016f, 6);
                            // Delicate translucent lantern-bell blossom cap
                            float cr = 0.12f + (c == 1 ? 0.07f : 0.01f);
                            f.AddLathe(tip, Quaternion.Euler(0f, 0f, sgn * 14f), Vector3.one, new[]
                            {
                                new Vector2(cr * 1.15f, -0.04f), new Vector2(cr, 0.04f),
                                new Vector2(cr * 0.62f, 0.16f), new Vector2(0f, 0.22f)
                            }, 12);
                        }
                    }
                }
            });

            // Forward carved mahogany bookcases + gilt-spined grimoires + brass lectern
            Mesh bookcases = Save(meshDir, "M_Coach3_Bookcases", f =>
            {
                foreach (float bz in new[] { 3.2f, 8.6f })
                {
                    foreach (float bx in new[] { -3.15f, 3.15f })
                        f.AddRoundedSlab(new Vector3(bx, FloorY + 1.95f, bz), Quaternion.Euler(0f, 90f, 0f), 2.8f, 3.9f, 0.68f, 0.06f, 0.025f);
                }
            });

            Mesh tomes = Save(meshDir, "M_Coach3_BookTomes", f =>
            {
                foreach (float bz in new[] { 3.2f, 8.6f })
                {
                    foreach (float bx in new[] { -3.15f, 3.15f })
                        f.AddRoundedSlab(new Vector3(bx - Mathf.Sign(bx) * 0.34f, FloorY + 1.95f, bz), Quaternion.Euler(0f, 90f, 0f), 2.55f, 3.55f, 0.14f, 0.02f, 0.01f);
                }
            });

            Mesh lectern = Save(meshDir, "M_Coach3_Lectern", f =>
            {
                f.AddLathe(new Vector3(0.75f, FloorY, 5.4f), Quaternion.identity, Vector3.one, new[]
                {
                    new Vector2(0.42f, 0f), new Vector2(0.11f, 0.65f), new Vector2(0.14f, 1.18f), new Vector2(0.56f, 1.32f), new Vector2(0f, 1.28f)
                }, 14);
            });

            Mesh folioLeaf = Save(meshDir, "M_TurningFolio", f =>
                f.AddRoundedSlab(new Vector3(0.20f, 0f, 0f), Quaternion.Euler(78f, 0f, 0f), 0.40f, 0.56f, 0.018f, 0.01f, 0.004f), lightmapUV: false);

            // Walkable roof catwalk spanning over the Conservatory dome & around the open stair skylight!
            Mesh catwalkBridge = Save(meshDir, "M_Coach3_RoofBridge", f =>
            {
                // Rear bridge over Conservatory dome + starboard walkway past open stair hatch + top stair landing
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.045f, -6.5f), Quaternion.Euler(90f, 0f, 0f), 2.55f, 11.4f, 0.10f, 0.06f, 0.02f);
                f.AddRoundedSlab(new Vector3(1.15f, RoofDeckY - 0.045f, 5.6f), Quaternion.Euler(90f, 0f, 0f), 2.45f, 13.0f, 0.10f, 0.06f, 0.02f);
                f.AddRoundedSlab(new Vector3(-0.65f, RoofDeckY - 0.045f, 10.6f), Quaternion.Euler(90f, 0f, 0f), 3.65f, 3.4f, 0.10f, 0.06f, 0.02f);
            });

            Mesh coach3RoofRails = Save(meshDir, "M_Coach3_RoofRails", f =>
            {
                // Starboard full rail + port rail over dome only (leaving open entry at top of interior roof stair!)
                f.AddSmoothCylinder(new Vector3(2.35f, RoofDeckY + 0.88f, -12.0f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 24.0f, 8);
                f.AddSmoothCylinder(new Vector3(-1.32f, RoofDeckY + 0.88f, -12.0f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 11.2f, 8);
                for (float z = -11.4f; z <= 11.4f; z += 3.2f)
                    f.AddSmoothCylinder(new Vector3(2.35f, RoofDeckY, z), Quaternion.identity, 0.032f, 0.032f, 0.92f, 6);
                for (float z = -11.4f; z <= -1.2f; z += 3.2f)
                    f.AddSmoothCylinder(new Vector3(-1.32f, RoofDeckY, z), Quaternion.identity, 0.032f, 0.032f, 0.92f, 6);
            });

            AddPart(root.transform, "UnderframeHull", hull, mats.IronBlack, solid: true);
            AddPart(root.transform, "FloorDeck", floorDeck, mats.ViaductStone, solid: true);
            AddPart(root.transform, "IronWalls", ironW, mats.IronBlack, solid: true);
            AddPart(root.transform, "WoodWalls", woodW, mats.Rosewood, solid: true);
            AddPart(root.transform, "BrassTrim", brassT, mats.TarnishedBrass, solid: false, passableWhy: "interior moldings");
            AddPart(root.transform, "ConservatoryGlass", glassP, mats.ConservatoryGlass, solid: true);

            AddPart(root.transform, "GlassVaultDome", glassDome, mats.ConservatoryGlass, solid: true);
            AddPart(root.transform, "GlassDomeRibs", domeRibs, mats.TarnishedBrass, solid: false, passableWhy: "vaulted dome ribs");
            AddPart(root.transform, "RoofCatwalkOverDome", catwalkBridge, mats.Rosewood, solid: true);
            AddPart(root.transform, "RoofRails", coach3RoofRails, mats.TarnishedBrass, solid: true);

            // Forward roof half covering front section (leaving Z = 0..+8 open skylight for ascending stair!)
            var frontRoof = AddPart(root.transform, "ForwardRoofCap", roofHalf, mats.IronBlack, solid: true);
            frontRoof.transform.localPosition = new Vector3(0f, 0f, 7.6f);

            AddPart(root.transform, "PlanterTroughs", planters, mats.IronBlack, solid: true);
            AddPart(root.transform, "WeepingRoots", rootsMesh, mats.TreeBark, solid: false, passableWhy: "overhead botanical tendrils");
            AddPart(root.transform, "BiolumFungi", fungiGlow, mats.SpectralTealGlow, solid: false, passableWhy: "glowing fungi inside solid planter");
            AddPart(root.transform, "Bookcases", bookcases, mats.Rosewood, solid: true);
            AddPart(root.transform, "GrimoireSpines", tomes, mats.BookSpines, solid: false, passableWhy: "recessed books inside solid bookcase");
            AddPart(root.transform, "BrassLectern", lectern, mats.TarnishedBrass, solid: true);

            // Animated turning grimoire page atop the lectern
            var pagePivot = new GameObject("TurningFolioPivot");
            pagePivot.transform.SetParent(root.transform, false);
            pagePivot.transform.localPosition = new Vector3(0.75f, FloorY + 1.35f, 5.4f);
            AddPart(pagePivot.transform, "VellumPage", folioLeaf, mats.DamaskLinen, solid: false, passableWhy: "turning book page", contributeGI: false);
            var pageTurn = pagePivot.AddComponent<FuneralSwingingProp>();
            pageTurn.pageTurnMode = true;

            // INTERIOR ROOF-ACCESS STAIRCASE rising right through the open skylight onto the Roof Promenade!
            SpawnPrefabChild(lib.RoofStaircase, root.transform, "InteriorRoofStaircase", new Vector3(-1.45f, FloorY, 1.2f), Quaternion.identity);

            // Bioluminescent rising spore ParticleSystem inside the Conservatory
            CreateSporeParticleSystem(root.transform, new Vector3(0f, FloorY + 1.2f, -6.2f), mats.ParticleSpore);

            SpawnPrefabChild(lib.GhostMourner, root.transform, "LibraryScholar", new Vector3(0.75f, FloorY, 4.35f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternL", new Vector3(-4.22f, 6.75f, -9.8f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternR", new Vector3(4.22f, 6.75f, 9.8f), Quaternion.Euler(0f, 180f, 0f));

            AddCoachBogieWheels(root.transform, bogieWheel, mats.IronBlack);
            AddWindowLightShafts(root.transform, coneMesh, mats.LightShaftTeal, new[] { -5.7f, 1.9f });

            AddBakedPointLight(root.transform, "BakedConservatoryTeal", new Vector3(0f, 5.2f, -6.2f), FuneralPalette.SpectralTeal, 52f, 19f);
            AddBakedPointLight(root.transform, "BakedLibraryAmber", new Vector3(0f, 5.2f, 6.2f), FuneralPalette.CandleAmber, 48f, 18f);

            return SavePrefab(root, prefabDir, "PF_Coach3_LibraryConservatory");
        }

        static GameObject BuildCoach4KnightGallery(string meshDir, string prefabDir, FuneralMaterialLibrary mats, PrefabLibrary lib,
            Mesh hull, Mesh roofFull, Mesh floorDeck, Mesh carpet, Mesh roofWalk, Mesh roofRails, Mesh bogieWheel, Mesh coneMesh)
        {
            var root = new GameObject("PF_Coach4_KnightGallery");
            BuildCoachSideAndEndWalls(meshDir, "Coach4", openRearVeranda: false, openBaySideWindow: true, isConservatory: false,
                out Mesh ironW, out Mesh woodW, out Mesh brassT, out Mesh glassP);

            // Carved oak armorial plinths + velvet mourning pews
            Mesh plinths = Save(meshDir, "M_Coach4_Plinths", f =>
            {
                foreach (float kz in new[] { -8.0f, -2.8f, 2.4f })
                {
                    foreach (float kx in new[] { -2.85f, 2.85f })
                        f.AddRoundedSlab(new Vector3(kx, FloorY + 0.24f, kz), Quaternion.identity, 0.96f, 0.48f, 0.96f, 0.08f, 0.03f);
                }
            });

            Mesh armourRow = Save(meshDir, "M_Coach4_HollowArmour", f =>
            {
                foreach (float kz in new[] { -8.0f, -2.8f, 2.4f })
                {
                    f.AddLathe(new Vector3(0f, 0f, kz), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.32f, 0f), new Vector2(0.24f, 0.78f), new Vector2(0.38f, 1.32f),
                        new Vector2(0.16f, 1.68f), new Vector2(0.19f, 2.02f), new Vector2(0f, 2.25f)
                    }, 12);
                }
            });

            Mesh banners = Save(meshDir, "M_Coach4_VelvetBanners", f =>
            {
                foreach (float sx in new[] { -3.45f, 3.45f })
                {
                    foreach (float bz in new[] { -5.4f, 0f, 5.4f })
                        f.AddDrapedVelvetCurtain(new Vector3(sx, 6.75f, bz), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 1.45f, 3.85f, 0.08f, 8, 8);
                }
            });

            Mesh sideLanding = Save(meshDir, "M_Coach4_RoofLanding", f =>
            {
                // Upper starboard landing connecting top of ForwardRoofStaircase onto Coach 4 Roof Catwalk
                f.AddRoundedSlab(new Vector3(2.65f, RoofDeckY - 0.045f, 9.6f), Quaternion.Euler(90f, 0f, 0f), 3.25f, 2.35f, 0.10f, 0.08f, 0.02f);
                // Lower starboard exterior gangway deck connecting Coach 4/Tender vestibule cleanly to foot of ForwardRoofStaircase!
                f.AddRoundedSlab(new Vector3(4.22f, FloorY - 0.06f, 7.6f), Quaternion.Euler(90f, 0f, 0f), 1.65f, 13.8f, 0.16f, 0.08f, 0.02f);
                f.AddRoundedSlab(new Vector3(2.95f, FloorY - 0.06f, 13.5f), Quaternion.Euler(90f, 0f, 0f), 3.65f, 2.65f, 0.16f, 0.08f, 0.02f);
            });

            Mesh coach4RoofRails = Save(meshDir, "M_Coach4_RoofRails", f =>
            {
                // Full port rail + starboard rail ending at Z=+8.0 so top of ForwardRoofStaircase opens onto Roof Catwalk!
                f.AddSmoothCylinder(new Vector3(-1.32f, RoofDeckY + 0.88f, -12.0f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 24.0f, 8);
                f.AddSmoothCylinder(new Vector3(1.32f, RoofDeckY + 0.88f, -12.0f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 20.0f, 8);
                for (float z = -11.4f; z <= 11.4f; z += 3.0f)
                    f.AddSmoothCylinder(new Vector3(-1.32f, RoofDeckY, z), Quaternion.identity, 0.032f, 0.032f, 0.92f, 6);
                for (float z = -11.4f; z <= 7.8f; z += 3.0f)
                    f.AddSmoothCylinder(new Vector3(1.32f, RoofDeckY, z), Quaternion.identity, 0.032f, 0.032f, 0.92f, 6);
            });

            AddPart(root.transform, "UnderframeHull", hull, mats.IronBlack, solid: true);
            AddPart(root.transform, "FloorDeck", floorDeck, mats.Rosewood, solid: true);
            AddPart(root.transform, "AisleCarpet", carpet, mats.CarpetRunner, solid: false, passableWhy: "carpet on solid floor");
            AddPart(root.transform, "IronWalls", ironW, mats.IronBlack, solid: true);
            AddPart(root.transform, "WoodWalls", woodW, mats.Rosewood, solid: true);
            AddPart(root.transform, "BrassTrim", brassT, mats.TarnishedBrass, solid: false, passableWhy: "interior moldings");
            AddPart(root.transform, "StainedGlass", glassP, mats.StainedGlass, solid: true);
            AddPart(root.transform, "ClerestoryRoof", roofFull, mats.IronBlack, solid: true);
            AddPart(root.transform, "RoofCatwalk", roofWalk, mats.Rosewood, solid: true);
            AddPart(root.transform, "RoofLanding", sideLanding, mats.Rosewood, solid: true);
            AddPart(root.transform, "RoofRails", coach4RoofRails, mats.TarnishedBrass, solid: true);
            AddPart(root.transform, "ArmorialPlinths", plinths, mats.Rosewood, solid: true);
            AddPart(root.transform, "MourningBanners", banners, mats.BlackVelvet, solid: false, passableWhy: "hanging mourning banners");

            // Sympathetically leaning rows of antique hollow gothic armour harnesses
            foreach (float sx in new[] { -2.85f, 2.85f })
            {
                var pivot = new GameObject("ArmourRow_" + (sx < 0 ? "L" : "R"));
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(sx, FloorY + 0.48f, 0f);
                AddPart(pivot.transform, "HollowHarnesses", armourRow, mats.IronBlack, solid: true);
                var sw = pivot.AddComponent<FuneralSwingingProp>();
                sw.swayAmplitudeDeg = new Vector3(1.8f, 0f, 4.5f);
                sw.frequency = 1.45f;
                sw.phaseOffset = sx;
            }

            // THE SILENT EBONY KNIGHT standing vigil in the forward gallery (100% sealed helm!)
            SpawnPrefabChild(lib.EbonyKnight, root.transform, "SilentEbonyKnight", new Vector3(-1.75f, FloorY, 7.6f), Quaternion.Euler(0f, 148f, 0f));

            // Forward exterior starboard roof staircase climbing onto Coach 4 Roof & Locomotive approach
            SpawnPrefabChild(lib.RoofStaircase, root.transform, "ForwardRoofStaircase", new Vector3(4.22f, FloorY, 1.2f), Quaternion.identity);

            foreach (float cx in new[] { -2.4f, 2.4f })
                SpawnPrefabChild(lib.Candelabra, root.transform, "VigilCandelabra_" + (cx < 0 ? "L" : "R"), new Vector3(cx, FloorY, 6.2f), Quaternion.identity);

            SpawnPrefabChild(lib.Chandelier, root.transform, "GalleryChandelier_A", new Vector3(0f, 7.25f, -4.5f), Quaternion.identity);
            SpawnPrefabChild(lib.Chandelier, root.transform, "GalleryChandelier_B", new Vector3(0f, 7.25f, 5.5f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternL", new Vector3(-4.22f, 6.75f, -9.8f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "LanternR", new Vector3(4.22f, 6.75f, 9.8f), Quaternion.Euler(0f, 180f, 0f));

            AddCoachBogieWheels(root.transform, bogieWheel, mats.IronBlack);
            AddWindowLightShafts(root.transform, coneMesh, mats.LightShaftWarm, new[] { -1.9f, 5.7f });

            AddBakedPointLight(root.transform, "BakedVigil_A", new Vector3(0f, 5.2f, -5.0f), FuneralPalette.CandleAmber, 44f, 18f);
            AddBakedPointLight(root.transform, "BakedVigil_B", new Vector3(0.4f, 4.9f, 6.2f), FuneralPalette.CandleAmber, 46f, 18f);
            AddBakedPointLight(root.transform, "BakedKnightAccent", new Vector3(-0.6f, 4.4f, 7.2f), FuneralPalette.SpectralTeal, 28f, 12f);

            return SavePrefab(root, prefabDir, "PF_Coach4_KnightGallery");
        }

        static GameObject BuildCoalTender(string meshDir, string prefabDir, FuneralMaterialLibrary mats, Mesh bogieWheel)
        {
            // Length 11m (Z = -5.5..+5.5 in local space), wide central walkable corridor through sculpted flared coal bunkers!
            var root = new GameObject("PF_CoalTender");

            Mesh ironMesh = Save(meshDir, "M_TenderIron", f =>
            {
                f.AddCoachHull(11.4f, 3.68f);
                // Walkable floor deck connecting Coach 4 vestibule seamlessly straight into the Engine Cab!
                f.AddRoundedSlab(new Vector3(0f, FloorY - 0.06f, 0f), Quaternion.Euler(90f, 0f, 0f), 7.2f, 11.8f, 0.16f, 0.08f, 0.02f);

                // Flared twin gothic coal bunkers flanking a generous 2.8m wide central walkway
                foreach (float sx in new[] { -2.52f, 2.52f })
                {
                    var bunkerPoly = new[]
                    {
                        new Vector2(sx - 1.05f, FloorY),
                        new Vector2(sx + 1.05f, FloorY),
                        new Vector2(sx + 1.18f, FloorY + 2.75f),
                        new Vector2(sx - 1.18f, FloorY + 2.75f)
                    };
                    f.AddBeveledExtrusion(bunkerPoly, 9.6f, 0.08f, Matrix4x4.identity);
                }

                // Upper tender roof bridge connecting Coach 4 Roof Deck (Y=8.48) onto Locomotive Cab Roof!
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.045f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.55f, 12.2f, 0.10f, 0.06f, 0.02f);
            });

            Mesh emberCoal = Save(meshDir, "M_TenderEmberCoal", f =>
            {
                // Sculpted undulating organic mounds of glowing obsidian furnace coal atop both bunkers
                foreach (float sx in new[] { -2.52f, 2.52f })
                {
                    for (float cz = -3.4f; cz <= 3.4f; cz += 2.2f)
                        f.AddSmoothSphere(new Vector3(sx, FloorY + 2.85f, cz), new Vector3(0.95f, 0.55f, 1.35f), 10, 6);
                }
            });

            Mesh brassRails = Save(meshDir, "M_TenderBrass", f =>
            {
                foreach (float rx in new[] { -1.32f, 1.32f })
                {
                    f.AddSmoothCylinder(new Vector3(rx, RoofDeckY + 0.88f, -5.8f), Quaternion.Euler(90f, 0f, 0f), 0.038f, 0.038f, 11.6f, 8);
                    for (float z = -5.2f; z <= 5.2f; z += 2.6f)
                        f.AddSmoothCylinder(new Vector3(rx, RoofDeckY, z), Quaternion.identity, 0.03f, 0.03f, 0.90f, 6);
                }
                // Arched gothic ribs supporting the tender upper catwalk
                foreach (float rz in new[] { -3.5f, 0f, 3.5f })
                    f.AddGothicArch(new Vector3(0f, FloorY, rz), Quaternion.identity, 1.48f, 3.2f, 6.0f, 0.24f, 0.26f, 8);
            });

            AddPart(root.transform, "TenderHullAndBunkers", ironMesh, mats.IronBlack, solid: true);
            AddPart(root.transform, "GlowingCoalMounds", emberCoal, mats.FurnaceEmber, solid: true);
            AddPart(root.transform, "TenderBrassTrim", brassRails, mats.TarnishedBrass, solid: true);

            foreach (float bz in new[] { -3.4f, 0f, 3.4f })
            {
                foreach (float wx in new[] { -1.85f, 1.85f })
                {
                    var w = AddPart(root.transform, $"TenderWheel_{(wx < 0 ? "L" : "R")}_{bz:0}", bogieWheel, mats.IronBlack,
                        solid: false, passableWhy: "spinning tender wheel", contributeGI: false);
                    w.transform.localPosition = new Vector3(wx, 0.88f, bz);
                }
            }

            return SavePrefab(root, prefabDir, "PF_CoalTender");
        }

        static GameObject BuildCathedralLocomotive(string meshDir, string prefabDir, FuneralMaterialLibrary mats,
            PrefabLibrary lib, Mesh headlampConeMesh)
        {
            // Colossal Gothic Cathedral Locomotive centered at local Z = 0 (extends Z = -14 [Cab Rear] to +20 [Cowcatcher Prow]!)
            var root = new GameObject("PF_CathedralLocomotive");

            Mesh locoIron = Save(meshDir, "M_LocoIron", f =>
            {
                // Heavy curved underframe saddle
                f.AddCoachHull(32f, 3.95f);

                // Walkable Locomotive Cab Floor (Z = -14..-4) + Side Running Boards (Z = -4..+16) so Warlock can walk to the prow!
                f.AddRoundedSlab(new Vector3(0f, FloorY - 0.06f, -9.0f), Quaternion.Euler(90f, 0f, 0f), 7.6f, 11.2f, 0.20f, 0.10f, 0.03f);
                foreach (float sx in new[] { -3.72f, 3.72f })
                    f.AddRoundedSlab(new Vector3(sx, FloorY + 0.14f, 6.2f), Quaternion.Euler(90f, 0f, 0f), 1.35f, 20.4f, 0.16f, 0.06f, 0.02f);

                // Massive Horizontal Riveted Cylindrical Boiler (radius 2.95 -> 3.15, Z = -4.5..+15.5)
                f.AddSmoothCylinder(new Vector3(0f, 5.25f, -4.5f), Quaternion.Euler(90f, 0f, 0f), 3.18f, 2.95f, 20.5f, 24);
                // Domed smokebox prow cap
                f.AddSmoothSphere(new Vector3(0f, 5.25f, 16.0f), new Vector3(2.92f, 2.92f, 1.35f), 20, 12);

                // 3 COLOSSAL FLARED GOTHIC SMOKESTACKS rising above boiler!
                float[] stackZs = { 2.5f, 8.2f, 13.4f };
                for (int i = 0; i < stackZs.Length; i++)
                {
                    float sc = i == 2 ? 1.12f : (i == 1 ? 0.96f : 0.88f);
                    f.AddLathe(new Vector3(0f, 8.05f, stackZs[i]), Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.64f * sc, 0f), new Vector2(0.46f * sc, 2.2f), new Vector2(0.52f * sc, 3.8f),
                        new Vector2(0.86f * sc, 4.55f), new Vector2(0.72f * sc, 4.78f), new Vector2(0.45f * sc, 4.35f)
                    }, 18);
                }

                // Sweeping curved cowcatcher prow bars (9 arched iron ribs)
                for (int r = -4; r <= 4; r++)
                {
                    f.AddTubeAlongPath(new[]
                    {
                        new Vector3(r * 0.34f, 3.35f, 16.2f),
                        new Vector3(r * 0.82f, 1.82f, 19.0f),
                        new Vector3(r * 1.08f, 0.45f, 21.6f)
                    }, 10, 0.095f, 0.085f, 7);
                }

                // 5 Soaring Gothic Cathedral Needle Spires crowning the cab!
                Vector3[] spires =
                {
                    new Vector3(-3.85f, 9.2f, -13.2f), new Vector3(3.85f, 9.2f, -13.2f),
                    new Vector3(-3.85f, 9.2f, -4.8f),  new Vector3(3.85f, 9.2f, -4.8f),
                    new Vector3(0f, 11.4f, -9.0f)
                };
                for (int i = 0; i < spires.Length; i++)
                {
                    float sc = i == 4 ? 1.48f : 0.96f;
                    f.AddLathe(spires[i], Quaternion.identity, Vector3.one, new[]
                    {
                        new Vector2(0.58f * sc, 0f), new Vector2(0.42f * sc, 1.2f * sc),
                        new Vector2(0.52f * sc, 1.55f * sc), new Vector2(0.22f * sc, 3.6f * sc),
                        new Vector2(0f, 5.9f * sc)
                    }, 12);
                }

                // Upper walkable cab roof deck so Warlock can walk directly off Tender roof onto Engine Roof!
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.05f, -9.0f), Quaternion.Euler(90f, 0f, 0f), 4.2f, 10.6f, 0.14f, 0.12f, 0.03f);
                // Side steps down from boiler catwalk / upper roof
                f.AddRoundedSlab(new Vector3(0f, RoofDeckY - 0.10f, 0.2f), Quaternion.Euler(90f, 0f, 0f), 2.1f, 8.5f, 0.10f, 0.08f, 0.02f);
            });

            Mesh locoStone = Save(meshDir, "M_LocoCathedralStone", f =>
            {
                // Vaulted Cathedral Cab Arch (Z = -14..-4)
                f.AddGothicArch(new Vector3(0f, FloorY, -9.0f), Quaternion.identity, 3.85f, 4.6f, 9.4f, 0.56f, 10.2f, 10);
                // Solid Rear Cab Wall with generous walkable doorway
                f.AddWallWithGothicDoorway(new Vector3(0f, FloorY, -13.9f), Quaternion.identity, 7.8f, 6.2f, 1.55f, 2.75f, 4.35f, 0.36f, 8);
                // 4 Flying-Buttress Gothic Boiler Arches marching along the huge boiler!
                foreach (float bz in new[] { -1.5f, 4.0f, 9.5f, 14.5f })
                    f.AddGothicArch(new Vector3(0f, FloorY, bz), Quaternion.identity, 3.65f, 3.1f, 6.95f, 0.34f, 0.52f, 10);
            });

            Mesh locoBrass = Save(meshDir, "M_LocoBrassFiligree", f =>
            {
                // Boiler brass rings & smokestack crown lips
                foreach (float bz in new[] { -1.5f, 4.0f, 9.5f, 14.5f })
                {
                    f.AddTorus(new Vector3(0f, 5.25f, bz), Quaternion.Euler(90f, 0f, 0f), 3.14f, 0.095f, 26, 8);
                    // Buttress pinnacles
                    foreach (float sx in new[] { -3.92f, 3.92f })
                    {
                        f.AddLathe(new Vector3(sx, 7.4f, bz), Quaternion.identity, Vector3.one, new[]
                        {
                            new Vector2(0.28f, 0f), new Vector2(0.18f, 0.85f), new Vector2(0.09f, 1.95f), new Vector2(0f, 2.75f)
                        }, 10);
                    }
                }
                foreach (float sz in new[] { 2.5f, 8.2f, 13.4f })
                {
                    float sc = sz > 12f ? 1.12f : (sz > 7f ? 0.96f : 0.88f);
                    f.AddTorus(new Vector3(0f, 8.05f + 4.55f, sz), Quaternion.identity, 0.84f * sc, 0.075f, 18, 6);
                }

                // Giant Front Rose-Window Smokebox Tracery + Steam Cylinders
                f.AddTorus(new Vector3(0f, 5.25f, 17.2f), Quaternion.Euler(90f, 0f, 0f), 2.15f, 0.13f, 26, 8);
                for (int p = 0; p < 8; p++)
                {
                    float a = p * Mathf.PI * 0.25f;
                    f.AddTorus(new Vector3(Mathf.Cos(a) * 1.12f, 5.25f + Mathf.Sin(a) * 1.12f, 17.32f),
                        Quaternion.Euler(90f, 0f, 0f), 0.62f, 0.055f, 14, 6);
                }
                foreach (float px in new[] { -4.45f, 4.45f })
                {
                    f.AddSmoothCylinder(new Vector3(px, 2.15f, 12.2f), Quaternion.Euler(90f, 0f, 0f), 0.72f, 0.68f, 4.4f, 14);
                    // Side running-board safety handrail
                    f.AddSmoothCylinder(new Vector3(px * 0.96f, FloorY + 1.18f, -4.0f), Quaternion.Euler(90f, 0f, 0f), 0.042f, 0.042f, 20.2f, 8);
                }
            });

            Mesh locoGlass = Save(meshDir, "M_LocoRoseGlass", f =>
            {
                // Front blazing stained-glass rose headlamp pane + rear cab rose window
                f.AddSmoothCylinder(new Vector3(0f, 5.25f, 17.05f), Quaternion.Euler(90f, 0f, 0f), 2.05f, 2.05f, 0.22f, 22);
                f.AddSmoothCylinder(new Vector3(0f, 8.65f, -14.0f), Quaternion.Euler(90f, 0f, 0f), 1.65f, 1.65f, 0.22f, 20);
            });

            Mesh spireRunes = Save(meshDir, "M_LocoSpireRunes", f =>
            {
                Vector3[] spires =
                {
                    new Vector3(-3.85f, 13.8f, -13.2f), new Vector3(3.85f, 13.8f, -13.2f),
                    new Vector3(-3.85f, 13.8f, -4.8f),  new Vector3(3.85f, 13.8f, -4.8f),
                    new Vector3(0f, 18.2f, -9.0f)
                };
                foreach (var s in spires)
                    f.AddTorus(s, Quaternion.identity, 0.34f, 0.048f, 16, 6);
            }, lightmapUV: false);

            Mesh hearthCore = Save(meshDir, "M_LocoFurnaceHearth", f =>
                f.AddSmoothSphere(new Vector3(0f, 3.75f, -5.0f), new Vector3(1.45f, 1.18f, 0.92f), 14, 10), lightmapUV: false);

            Mesh driverWheelMesh = Save(meshDir, "M_DriverWheel", f => BuildSpokedWheelMesh(f, 1.72f, 0.20f, 12), lightmapUV: false);
            Mesh couplingRodMesh = Save(meshDir, "M_CouplingRod", f =>
                f.AddSmoothCylinder(new Vector3(0f, 0f, -9.8f), Quaternion.Euler(90f, 0f, 0f), 0.11f, 0.13f, 19.6f, 10), lightmapUV: false);

            AddPart(root.transform, "LocomotiveIron", locoIron, mats.IronBlack, solid: true);
            AddPart(root.transform, "CathedralStoneVault", locoStone, mats.ViaductStone, solid: true);
            AddPart(root.transform, "LocomotiveBrass", locoBrass, mats.TarnishedBrass, solid: true);
            AddPart(root.transform, "RoseWindows", locoGlass, mats.StainedGlass, solid: true);
            AddPart(root.transform, "SpireRuneRings", spireRunes, mats.SpectralTealGlow, solid: false, passableWhy: "high spire rune glow", contributeGI: false);
            AddPart(root.transform, "FurnaceHearth", hearthCore, mats.FurnaceEmber, solid: true);

            // Roaring realtime flickering Furnace Hearth Point Light inside the Cathedral Cab!
            var hearthLightGo = new GameObject("HearthFireLight");
            hearthLightGo.transform.SetParent(root.transform, false);
            hearthLightGo.transform.localPosition = new Vector3(0f, 4.35f, -7.4f);
            var hl = hearthLightGo.AddComponent<Light>();
            hl.type = LightType.Point;
            hl.lightmapBakeType = LightmapBakeType.Realtime;
            hl.color = FuneralPalette.FurnaceEmber;
            hl.intensity = 38f;
            hl.range = 24f;
            hl.shadows = LightShadows.None;

            // Baked warm & spectral accents illuminating the colossal Cathedral Locomotive exterior!
            AddBakedPointLight(root.transform, "BakedLocoHeadlampGlow", new Vector3(0f, 6.4f, 18.8f), FuneralPalette.CandleAmber, 48f, 22f);
            AddBakedPointLight(root.transform, "BakedLocoBoilerPort", new Vector3(-5.8f, 6.5f, 6.0f), FuneralPalette.SpectralTeal, 36f, 22f);
            AddBakedPointLight(root.transform, "BakedLocoBoilerStarboard", new Vector3(5.8f, 6.5f, 6.0f), FuneralPalette.CandleAmber, 32f, 22f);

            // 4 Pairs of Giant Spoked Iron Driving Wheels + Reciprocating Brass Coupling Rods
            float[] wheelZs = { -2.4f, 3.2f, 8.8f, 14.2f };
            for (int i = 0; i < wheelZs.Length; i++)
            {
                foreach (float wx in new[] { -4.18f, 4.18f })
                {
                    var w = AddPart(root.transform, $"DriverWheel_{(wx < 0 ? "L" : "R")}_{i}", driverWheelMesh, mats.IronBlack,
                        solid: false, passableWhy: "spinning exterior locomotive driving wheel", contributeGI: false);
                    w.transform.localPosition = new Vector3(wx, 1.75f, wheelZs[i]);
                }
            }
            foreach (float rx in new[] { -4.55f, 4.55f })
            {
                var rod = AddPart(root.transform, "CouplingRod_" + (rx < 0 ? "L" : "R"), couplingRodMesh, mats.TarnishedBrass,
                    solid: false, passableWhy: "reciprocating piston coupling rod", contributeGI: false);
                rod.transform.localPosition = new Vector3(rx, 1.85f, 5.9f);
            }

            // Blazing Front Volumetric Headlamp Beam Cone piercing ahead into the misty otherworld (+Z)!
            var headlampBeam = AddPart(root.transform, "HeadlampVolumetricBeam", headlampConeMesh, mats.LightShaftHeadlamp,
                solid: false, passableWhy: "locomotive headlamp volumetric beam", contributeGI: false);
            headlampBeam.transform.localPosition = new Vector3(0f, 5.25f, 17.5f);
            headlampBeam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // 3 Colossal Smokestack Plumes (Billowing Dark Volumetric Smoke + Glowing Furnace Sparks streaming backwards!)
            foreach (float sz in new[] { 2.5f, 8.2f, 13.4f })
            {
                CreateLocomotiveSmokePlume(root.transform, new Vector3(0f, 13.0f, sz), mats.ParticleSmoke, mats.ParticleEmber);
            }

            SpawnPrefabChild(lib.SwingingLantern, root.transform, "CabLanternL", new Vector3(-4.25f, 6.95f, -13.6f), Quaternion.identity);
            SpawnPrefabChild(lib.SwingingLantern, root.transform, "CabLanternR", new Vector3(4.25f, 6.95f, -13.6f), Quaternion.Euler(0f, 180f, 0f));

            return SavePrefab(root, prefabDir, "PF_CathedralLocomotive");
        }

        // =========================================================================
        // PARTICLE SYSTEMS (SMOKE, EMBERS, BIOLUMINESCENT SPORES — PALETTE ONLY!)
        // =========================================================================

        static void CreateLocomotiveSmokePlume(Transform parent, Vector3 localPos, Material smokeMat, Material emberMat)
        {
            // Dark billowing coal smoke racing back (-Z) over the carriage roofs
            var smokeGo = new GameObject("SmokePlume_" + localPos.z.ToString("0"));
            smokeGo.transform.SetParent(parent, false);
            smokeGo.transform.localPosition = localPos;
            var ps = smokeGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 4.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(FuneralPalette.SmokePlume.r, FuneralPalette.SmokePlume.g, FuneralPalette.SmokePlume.b, 0.72f),
                new Color(FuneralPalette.VolumetricMist.r * 0.48f, FuneralPalette.VolumetricMist.g * 0.50f, FuneralPalette.VolumetricMist.b * 0.55f, 0.62f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 70;

            var em = ps.emission;
            em.rateOverTime = 14f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 0.55f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            vel.y = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-26f, -34f); // whips dramatically backwards over roofs!

            var sizeOL = ps.sizeOverLifetime;
            sizeOL.enabled = true;
            sizeOL.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.45f, 2.2f), new Keyframe(1f, 4.1f)));

            var colOL = ps.colorOverLifetime;
            colOL.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(FuneralPalette.SmokePlume, 0f), new GradientColorKey(FuneralPalette.VolumetricMist * 0.55f, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.14f), new GradientAlphaKey(0.42f, 0.65f), new GradientAlphaKey(0f, 1f) });
            colOL.color = grad;

            var r = smokeGo.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = smokeMat;

            // Glowing orange-gold furnace embers streaking out of the chimney into the dark sky
            var emberGo = new GameObject("FurnaceEmbers_" + localPos.z.ToString("0"));
            emberGo.transform.SetParent(parent, false);
            emberGo.transform.localPosition = localPos;
            var eps = emberGo.AddComponent<ParticleSystem>();
            var emain = eps.main;
            emain.loop = true;
            emain.prewarm = true;
            emain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            emain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
            emain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            emain.startColor = new ParticleSystem.MinMaxGradient(FuneralPalette.FurnaceEmber, FuneralPalette.CandleAmber);
            emain.simulationSpace = ParticleSystemSimulationSpace.Local;
            emain.maxParticles = 45;

            var eem = eps.emission;
            eem.rateOverTime = 14f;

            var esh = eps.shape;
            esh.shapeType = ParticleSystemShapeType.Cone;
            esh.angle = 20f;
            esh.radius = 0.48f;
            esh.rotation = new Vector3(-90f, 0f, 0f);

            var evel = eps.velocityOverLifetime;
            evel.enabled = true;
            evel.space = ParticleSystemSimulationSpace.Local;
            evel.x = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            evel.y = new ParticleSystem.MinMaxCurve(1.0f, 4.0f);
            evel.z = new ParticleSystem.MinMaxCurve(-24f, -36f);

            var esize = eps.sizeOverLifetime;
            esize.enabled = true;
            esize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var er = emberGo.GetComponent<ParticleSystemRenderer>();
            er.sharedMaterial = emberMat;
        }

        static void CreateSporeParticleSystem(Transform parent, Vector3 localPos, Material sporeMat)
        {
            var go = new GameObject("BioluminescentSpores");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(FuneralPalette.SpectralTeal, FuneralPalette.EtherealViolet);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 60;

            var em = ps.emission;
            em.rateOverTime = 12f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(4.8f, 1.2f, 8.8f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.2f);

            var sizeOL = ps.sizeOverLifetime;
            sizeOL.enabled = true;
            sizeOL.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(0.8f, 0.85f), new Keyframe(1f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = sporeMat;
        }
    }
}
#endif
