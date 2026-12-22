#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Elsewhere.FuneralExpress.Editor
{
    /// <summary>
    /// Deterministic Editor builder for The Funeral Express realm.
    /// Creates all smooth procedural textures, PBR &amp; custom URP materials, URP Volume Profile,
    /// LightingSettings, low-poly smooth meshes, prefabs, and the finished FuneralExpress.unity
    /// scene strictly inside Assets/Realms/FuneralExpress/.
    /// </summary>
    public static class FuneralSceneBuilder
    {
        const string RootDir    = "Assets/Realms/FuneralExpress";
        const string MatDir     = RootDir + "/Materials";
        const string TexDir     = RootDir + "/Materials/Textures";
        const string MeshDir    = RootDir + "/Meshes";
        const string PrefabDir  = RootDir + "/Prefabs";
        const string ScenePath  = RootDir + "/FuneralExpress.unity";

        [MenuItem("Elsewhere/Realms/Build Funeral Express")]
        public static void BuildAllAndSave()
        {
            Directory.CreateDirectory(RootDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(PrefabDir);

            // 1. Textures & Materials
            var mats = BuildMaterials();
            var volProfile = BuildVolumeProfile();
            var lightingSettings = BuildLightingSettings();

            // 2. Meshes & Prefabs
            var prefabs = FuneralPrefabFactory.BuildAll(MeshDir, PrefabDir, mats);

            // 3. Assemble FuneralExpress.unity
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureRenderSettings(mats.Skybox);
            Lightmapping.lightingSettings = lightingSettings;

            // System root
            var sysGo = new GameObject("FuneralExpressSystem");
            var controller = sysGo.AddComponent<FuneralRealmController>();
            var trainMotion = sysGo.AddComponent<FuneralTrainMotion>();
            var worldScroller = sysGo.AddComponent<FuneralWorldScroller>();
            var funeralAudio = sysGo.AddComponent<FuneralAudio>();

            // Global URP Post-Processing Volume
            var volGo = new GameObject("FuneralGlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = volProfile;

            // Mixed Key Moonlight Directional Light + Cool Spectral Moon Rim Light (no shadows, ultra mobile-cheap!)
            var moonGo = new GameObject("KeyMoonLight");
            moonGo.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
            var moonLight = moonGo.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.lightmapBakeType = LightmapBakeType.Mixed;
            moonLight.color = FuneralPalette.Moods[0].KeyColor;
            moonLight.intensity = FuneralPalette.Moods[0].KeyIntensity;
            moonLight.shadows = LightShadows.Soft;
            moonLight.shadowStrength = 0.72f;
            moonLight.shadowBias = 0.04f;
            moonLight.shadowNormalBias = 0.35f;

            var rimGo = new GameObject("SpectralRimLight");
            rimGo.transform.rotation = Quaternion.Euler(24f, 142f, 0f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.lightmapBakeType = LightmapBakeType.Realtime;
            rimLight.color = FuneralPalette.RimMoonLight;
            rimLight.intensity = 1.25f;
            rimLight.shadows = LightShadows.None;

            // Default establishing Preview Camera (automatically hands off to WarlockCamera at runtime)
            var camGo = new GameObject("EstablishingPreviewCamera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-11.5f, 9.8f, -66.0f);
            camGo.transform.LookAt(new Vector3(0f, 5.2f, 18.0f));
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 58f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camData.renderType = CameraRenderType.Base;
            // Off in the saved scene: through the gateway the castle's camera is used (realm spec), and
            // when the scene is played on its own the controller makes a warlock camera.
            camGo.SetActive(false);

            // =========================================================================
            // TRAIN ASSEMBLY (Z = -60 Rear Veranda -> Z = +126 Locomotive Prow)
            // =========================================================================
            var trainRoot = new GameObject("TrainRoot").transform;

            var c0 = InstantiateSection(prefabs.Coach0Arrival,             trainRoot, "Coach0_ArrivalSanctuary",     -48f);
            var c1 = InstantiateSection(prefabs.Coach1Casket,              trainRoot, "Coach1_CasketNave",           -20f);
            var c2 = InstantiateSection(prefabs.Coach2Dining,              trainRoot, "Coach2_DiningWake",             8f);
            var c3 = InstantiateSection(prefabs.Coach3LibraryConservatory, trainRoot, "Coach3_LibraryConservatory",   36f);
            var c4 = InstantiateSection(prefabs.Coach4KnightGallery,       trainRoot, "Coach4_KnightGallery",         64f);
            var ct = InstantiateSection(prefabs.CoalTender,                trainRoot, "Coach5_CoalTender",            85.5f);
            var lo = InstantiateSection(prefabs.CathedralLocomotive,       trainRoot, "Coach6_CathedralLocomotive",  106.5f);

            // The gateway contract (docs/realms/REALM-SPEC.md): "RealmArrival" (flush open archway) & "RealmReturn" (Rear Veranda)
            var portalArrivalGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PortalArrivalArch, c0.transform);
            portalArrivalGo.name = "RealmArrival";
            portalArrivalGo.transform.localPosition = new Vector3(0f, FuneralPrefabFactory.FloorY + 0.02f, -2.2f); // World Z = -50.2, clear inside sanctuary!
            portalArrivalGo.transform.localRotation = Quaternion.identity;

            var portalReturnGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PortalReturnArch, c0.transform);
            portalReturnGo.name = "RealmReturn";
            portalReturnGo.transform.localPosition = new Vector3(0f, FuneralPrefabFactory.FloorY + 0.02f, -9.8f); // World Z = -57.8 on open Rear Veranda!
            portalReturnGo.transform.localRotation = Quaternion.identity;

            // Seamless Walkable Vestibule & Roof-Catwalk Bridges connecting EVERY carriage!
            float[] vestibuleZs = { -34f, -6f, 22f, 50f, 77.8f, 92.2f };
            for (int i = 0; i < vestibuleZs.Length; i++)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.VestibuleGangway, trainRoot);
                v.name = $"VestibuleGangway_{i}";
                v.transform.localPosition = new Vector3(0f, 0f, vestibuleZs[i]);
                if (i >= 4) v.transform.localScale = new Vector3(1f, 1f, 0.72f); // Tighter tender/cab coupling
            }

            // Collect animated wheels, rods & hearth light for FuneralTrainMotion
            var swayingSections = new[] { c0.transform, c1.transform, c2.transform, c3.transform, c4.transform, ct.transform, lo.transform };
            var driverWheels = new List<Transform>();
            var bogieWheels = new List<Transform>();
            var couplingRods = new List<Transform>();
            Light hearthLight = null;

            foreach (var sec in swayingSections)
            {
                foreach (Transform ch in sec.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name.StartsWith("DriverWheel_")) driverWheels.Add(ch);
                    else if (ch.name.StartsWith("BogieWheel_") || ch.name.StartsWith("TenderWheel_")) bogieWheels.Add(ch);
                    else if (ch.name.StartsWith("CouplingRod_")) couplingRods.Add(ch);
                    else if (ch.name == "HearthFireLight") hearthLight = ch.GetComponent<Light>();
                }
            }

            // Endless Trailing Serpentine Coaches receding 800m behind Rear Veranda (-Z)
            var trailingRoot = new GameObject("EndlessTrailingSerpent").transform;
            trailingRoot.SetParent(trainRoot, false);
            const int trailingCount = 28;
            var trailingArr = new Transform[trailingCount];
            for (int i = 0; i < trailingCount; i++)
            {
                var tc = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.TrailingCoach, trailingRoot);
                tc.name = $"TrailingCoach_{i:00}";
                tc.transform.localPosition = new Vector3(0f, 0f, -84f - i * 26f);
                trailingArr[i] = tc.transform;
            }

            // Volumetric Mist Ribbons streaming past the viaduct sides & carriage roofs
            BuildVolumetricMistRibbons(trainRoot, mats.VolumetricMist);

            // Sweeping Moving Wayside Signal Beacon (casts dynamic moving light across roofs & windows!)
            var movingLightGo = new GameObject("MovingWaysideSignalLight");
            movingLightGo.transform.position = new Vector3(-5.6f, 10.4f, 60f);
            var mlComp = movingLightGo.AddComponent<FuneralMovingLight>();
            mlComp.trainMotion = trainMotion;
            var mlLight = movingLightGo.AddComponent<Light>();
            mlLight.type = LightType.Point;
            mlLight.lightmapBakeType = LightmapBakeType.Realtime;
            mlLight.color = FuneralPalette.Moods[0].PassingLightColor;
            mlLight.intensity = 34f;
            mlLight.range = 34f;
            mlLight.shadows = LightShadows.None;
            mlComp.sweepingLight = mlLight;
            mlComp.baseIntensity = 34f;

            Mesh orbMesh = FuneralPrefabFactory.Save(MeshDir, "M_MovingSignalOrb", f =>
                f.AddSmoothSphere(Vector3.zero, Vector3.one * 0.42f, 12, 8), lightmapUV: false);
            var orbGo = FuneralPrefabFactory.AddPart(movingLightGo.transform, "SignalOrb", orbMesh, mats.SpectralTealGlow,
                solid: false, passableWhy: "moving wayside beacon orb", contributeGI: false);
            mlComp.lanternOrb = orbGo.transform;

            // Atmospheric wind-driven mist / fine drizzle particles around the train
            CreateTrainRainMistParticles(trainRoot, mats.ParticleSpore);

            // =========================================================================
            // ENDLESS SCROLLING OTHERWORLD (TERRAIN, RIVER, VIADUCT, FOREST, SISTER)
            // =========================================================================
            var worldRoot = new GameObject("ScrollingOtherworld").transform;

            // Smooth GPU-scrolling valley & misty gorge mesh
            Mesh terrainMesh = FuneralPrefabFactory.Save(MeshDir, "M_ScrollingValleyTerrain",
                f => f.AddSubdividedPlane(280f, 440f, 128, 160), lightmapUV: false);
            var terrainGo = FuneralPrefabFactory.AddPart(worldRoot, "ScrollingGhostlyValley", terrainMesh, mats.TerrainScroll,
                solid: false, passableWhy: "GPU-displaced scrolling distant valley terrain", contributeGI: false);
            terrainGo.transform.localPosition = new Vector3(0f, 0f, 20f);

            // Dark mirror-like gorge river surface beneath twin viaducts (Y = -10.8)
            Mesh waterMesh = FuneralPrefabFactory.Save(MeshDir, "M_GorgeRiverPlane",
                f => f.AddSubdividedPlane(240f, 420f, 4, 4), lightmapUV: false);
            var waterGo = FuneralPrefabFactory.AddPart(worldRoot, "GorgeMirrorRiver", waterMesh, mats.GorgeWater,
                solid: false, passableWhy: "distant gorge river surface", contributeGI: false);
            waterGo.transform.localPosition = new Vector3(0f, -10.8f, 20f);

            // Continuous twin viaduct stone deck & riveted iron rails (tessellated into 40m spans for PhysX precision!)
            Mesh viaductDeckMesh = FuneralPrefabFactory.Save(MeshDir, "M_TwinViaductDeck", f =>
            {
                foreach (float vx in new[] { 0f, 16.5f })
                {
                    var kerb = new[]
                    {
                        new Vector2(vx - 3.65f, -1.15f),
                        new Vector2(vx + 3.65f, -1.15f),
                        new Vector2(vx + 3.95f, -0.35f),
                        new Vector2(vx + 3.55f,  0.04f),
                        new Vector2(vx - 3.55f,  0.04f),
                        new Vector2(vx - 3.95f, -0.35f)
                    };
                    for (float z = -260f; z <= 260f; z += 40f)
                        f.AddBeveledExtrusion(kerb, 40.2f, 0.06f, Matrix4x4.TRS(new Vector3(0f, 0f, z), Quaternion.identity, Vector3.one));
                }
            });
            Mesh railsMesh = FuneralPrefabFactory.Save(MeshDir, "M_TwinRails", f =>
            {
                foreach (float vx in new[] { 0f, 16.5f })
                {
                    foreach (float rx in new[] { -1.78f, 1.78f })
                        f.AddSmoothCylinder(new Vector3(vx + rx, 0.14f, -270f), Quaternion.Euler(90f, 0f, 0f), 0.10f, 0.10f, 560f, 8);
                }
            }, lightmapUV: false);

            FuneralPrefabFactory.AddPart(worldRoot, "TwinViaductStoneDeck", viaductDeckMesh, mats.ViaductStone, solid: true, contributeGI: true);
            FuneralPrefabFactory.AddPart(worldRoot, "TwinIronRails", railsMesh, mats.IronBlack, solid: false, passableWhy: "rails resting on solid viaduct deck", contributeGI: false);

            // Scrolling Pointed-Arch Gothic Viaduct Piers
            const int archCount = 18;
            var arches = new Transform[archCount];
            for (int i = 0; i < archCount; i++)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.ViaductArch, worldRoot);
                a.name = $"ViaductArch_{i:00}";
                a.transform.localPosition = new Vector3(0f, 0f, -180f + (i + 1) * 24f);
                arches[i] = a.transform;
            }

            // Scrolling Bog-Oak Track Sleepers
            const int sleeperCount = 110;
            var sleepers = new Transform[sleeperCount];
            for (int i = 0; i < sleeperCount; i++)
            {
                var sl = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Sleeper, worldRoot);
                sl.name = $"Sleeper_{i:000}";
                sl.transform.localPosition = new Vector3(0f, 0f, -110f + (i + 1) * 2.5f);
                sleepers[i] = sl.transform;
            }

            // 15 Scrolling Ghostly Woodland & Obsidian Monolith Bands flanking BOTH sides of the viaduct!
            const int forestBandCount = 15;
            var forestBands = new Transform[forestBandCount];
            var rng = new System.Random(1897);
            for (int b = 0; b < forestBandCount; b++)
            {
                var band = new GameObject($"ForestBand_{b:00}").transform;
                band.SetParent(worldRoot, false);
                band.localPosition = new Vector3(0f, 0f, -160f + (b + 1) * 26f);
                PopulateForestBand(band, prefabs, rng, b);
                forestBands[b] = band;
            }

            // 12 Far-Parallax Rolling Misty Horizon Ridges
            const int ridgeCount = 12;
            var ridges = new Transform[ridgeCount];
            for (int i = 0; i < ridgeCount; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                var rg = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.HorizonRidge, worldRoot);
                rg.name = $"HorizonRidge_{i:00}";
                float rx = side * (138f + (float)rng.NextDouble() * 58f);
                rg.transform.localPosition = new Vector3(rx, -6f + (float)rng.NextDouble() * 6f, -260f + (i + 1) * 64f);
                rg.transform.localScale = new Vector3(1.1f + (float)rng.NextDouble() * 0.6f, 0.9f + (float)rng.NextDouble() * 0.7f, 1.15f);
                ridges[i] = rg.transform;
            }

            // Ghostly Parallel Sister Funeral Express on adjacent viaduct (X = +16.5)
            var sisterGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.SisterTrain, worldRoot);
            sisterGo.name = "SisterFuneralExpress";
            sisterGo.transform.localPosition = new Vector3(16.5f, 0f, -155f);

            // =========================================================================
            // BAKED LIGHT PROBES & REFLECTION PROBE FOR MOBILE GI QUALITY
            // =========================================================================
            BuildLightProbesAndReflection(trainRoot);

            // Wire up runtime controllers
            trainMotion.swayingSections = swayingSections;
            trainMotion.driverWheels = driverWheels.ToArray();
            trainMotion.bogieWheels = bogieWheels.ToArray();
            trainMotion.couplingRods = couplingRods.ToArray();
            trainMotion.hearthLight = hearthLight;
            trainMotion.hearthBaseIntensity = 38f;
            trainMotion.trailingCoaches = trailingArr;

            worldScroller.trainMotion = trainMotion;
            worldScroller.terrainMaterial = mats.TerrainScroll;
            worldScroller.waterMaterial = mats.GorgeWater;
            worldScroller.viaductArches = arches;
            worldScroller.sleepers = sleepers;
            worldScroller.forestBands = forestBands;
            worldScroller.horizonRidges = ridges;

            funeralAudio.trainMotion = trainMotion;

            controller.portalArrival = portalArrivalGo.transform;
            controller.portalReturn = portalReturnGo.GetComponent<FuneralPortal>();
            controller.trainRoot = trainRoot;
            controller.keyMoonLight = moonLight;
            controller.movingLight = mlComp;
            controller.skyboxMaterial = mats.Skybox;
            controller.funeralAudio = funeralAudio;

            // Verify every solid mesh on the train has a collider!
            int missing = AuditTrainColliders(trainRoot);
            Debug.Log($"[FuneralExpress] Built scene at {ScenePath}. Train ColliderAudit missing count: {missing}");

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }

        static int AuditTrainColliders(Transform root)
        {
            int missing = 0;
            int checkedCount = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                checkedCount++;
                if (r.GetComponentInParent<FuneralPassable>() != null || r.GetComponentInParent<Passable>() != null) continue;
                if (r.GetComponent<Collider>() != null || r.GetComponentInParent<Collider>() != null) continue;
                Debug.LogWarning($"[FuneralExpress] Solid mesh missing collider: {r.name}");
                missing++;
            }
            Debug.Log($"[FuneralExpress] Edit-mode collider audit: checked {checkedCount} meshes, missing={missing}.");
            return missing;
        }

        [MenuItem("Elsewhere/Realms/Bake Funeral Express Lighting")]
        public static void BakeSceneLighting()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);

            Debug.Log("[FuneralExpress] Starting Unity baked lighting pass (lightmaps + light probes + reflection probe)...");
            bool ok = Lightmapping.Bake();
            Debug.Log($"[FuneralExpress] Lighting bake finished (success={ok}). Saving scene...");
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static GameObject InstantiateSection(GameObject prefab, Transform parent, string name, float zPos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = new Vector3(0f, 0f, zPos);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return go;
        }

        static float BankProfileY(float x)
        {
            float leftBank = SmoothStep(8f, 20f, -x);
            float rightBank = SmoothStep(23.5f, 36f, x);
            float outerDist = x < 0f ? -x : Mathf.Max(0f, x - 16.5f);
            float outerRise = SmoothStep(26f, 115f, outerDist);
            float bank = Mathf.Max(leftBank, rightBank);
            return -12.4f + bank * 11.2f + outerRise * 14.5f;
        }

        static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static void PopulateForestBand(Transform band, FuneralPrefabFactory.PrefabLibrary prefabs, System.Random rng, int bandIdx)
        {
            float[] xs = { -19.5f, -29.5f, -43f, -64f, -90f, 28.5f, 40f, 56f, 78f, 102f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i] + ((float)rng.NextDouble() - 0.5f) * 5.2f;
                float y = BankProfileY(x) - 0.85f;
                float zOff = ((float)rng.NextDouble() - 0.5f) * 21f;
                float sc = 1.05f + (float)rng.NextDouble() * 0.78f;
                float yaw = (float)rng.NextDouble() * 360f;

                GameObject proto;
                if ((bandIdx + i) % 9 == 0 && Mathf.Abs(x) > 22f)
                    proto = prefabs.ObsidianMonolith;
                else if ((bandIdx + i) % 2 == 0)
                    proto = prefabs.GnarledOak;
                else
                    proto = prefabs.WeepingGhostPine;

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(proto, band);
                inst.transform.localPosition = new Vector3(x, y, zOff);
                inst.transform.localRotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 5f, yaw, ((float)rng.NextDouble() - 0.5f) * 5f);
                inst.transform.localScale = Vector3.one * sc;
            }
        }

        static void BuildVolumetricMistRibbons(Transform trainRoot, Material mistMat)
        {
            var mistGroup = new GameObject("VolumetricMistRibbons").transform;
            mistGroup.SetParent(trainRoot, false);
            Mesh ribbonMesh = FuneralPrefabFactory.Save(MeshDir, "M_MistRibbon",
                f => f.AddSubdividedPlane(18f, 36f, 2, 2), lightmapUV: false);

            // Soft undulating fog layers skimming low along the viaduct gorge & train wheels (never blocking roof camera!)
            Vector3[] placements =
            {
                new Vector3(-8.5f, 0.4f, -38f), new Vector3(8.5f, 0.4f, -12f),
                new Vector3(-8.8f, 1.0f,  18f), new Vector3(8.8f, 0.8f,  48f),
                new Vector3(-8.5f, 1.2f,  84f), new Vector3(8.5f, 1.0f, 108f),
                new Vector3(0f,   -4.2f, -24f), new Vector3(0f,  -4.4f,  34f),
                new Vector3(8.2f, -4.8f,  86f), new Vector3(8.2f, -5.2f, 20f)
            };

            for (int i = 0; i < placements.Length; i++)
            {
                var r = FuneralPrefabFactory.AddPart(mistGroup, $"MistRibbon_{i:00}", ribbonMesh, mistMat,
                    solid: false, passableWhy: "volumetric mist layer", contributeGI: false);
                r.transform.localPosition = placements[i];
                r.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 12f : -12f));
            }
        }

        static void CreateTrainRainMistParticles(Transform parent, Material mat)
        {
            var go = new GameObject("DriftingOtherworldMotes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 10.5f, 35f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(FuneralPalette.SpectralTeal.r, FuneralPalette.SpectralTeal.g, FuneralPalette.SpectralTeal.b, 0.75f),
                new Color(FuneralPalette.CandleAmber.r, FuneralPalette.CandleAmber.g, FuneralPalette.CandleAmber.b, 0.65f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 140;

            var em = ps.emission;
            em.rateOverTime = 38f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(24f, 12f, 185f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.2f, 0.4f);
            vel.z = new ParticleSystem.MinMaxCurve(-18f, -26f);

            var sizeOL = ps.sizeOverLifetime;
            sizeOL.enabled = true;
            sizeOL.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
        }

        static void BuildLightProbesAndReflection(Transform parent)
        {
            var probeGo = new GameObject("FuneralLightProbeGroup");
            probeGo.transform.SetParent(parent, false);
            var lpg = probeGo.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();

            // Dense lattice along carriage interiors (Y=3.4 & 5.8) and windswept roofs (Y=9.8)
            for (float z = -58f; z <= 116f; z += 7.2f)
            {
                foreach (float x in new[] { -2.4f, 0f, 2.4f })
                {
                    pts.Add(new Vector3(x, 3.5f, z));
                    pts.Add(new Vector3(x, 5.9f, z));
                }
                pts.Add(new Vector3(0f, 9.8f, z));
            }
            lpg.probePositions = pts.ToArray();

            var reflGo = new GameObject("TrainReflectionProbe");
            reflGo.transform.SetParent(parent, false);
            reflGo.transform.localPosition = new Vector3(0f, 5.2f, 18f);
            var rp = reflGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.size = new Vector3(45f, 28f, 210f);
            rp.resolution = 128;
            rp.hdr = true;
            rp.intensity = 0.85f;
        }

        static void ConfigureRenderSettings(Material skyMat)
        {
            var m = FuneralPalette.Moods[0];
            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = m.FogColor;
            RenderSettings.fogDensity = m.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.AmbientSky;
            RenderSettings.ambientEquatorColor = m.AmbientEquator;
            RenderSettings.ambientGroundColor = FuneralPalette.AmbientGround;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.72f;
        }

        static VolumeProfile BuildVolumeProfile()
        {
            string path = MatDir + "/FuneralVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            else
            {
                profile.components.Clear();
            }

            // ACES Filmic Tonemapping
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            // Mobile-friendly HDR Bloom (candles, stained glass, portals, furnace embers)
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.88f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.68f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.72f;
            bloom.downscale.overrideState = true;
            bloom.downscale.value = BloomDownscaleMode.Quarter;

            // Gothic Vignette
            var vig = profile.Add<Vignette>(true);
            vig.color.overrideState = true;
            vig.color.value = FuneralPalette.SkyZenith;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.24f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.48f;

            // Rich Color Adjustments (luminous moonlit contrast without blowing out bright carpet/linen)
            var colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.postExposure.overrideState = true;
            colAdj.postExposure.value = 0.35f;
            colAdj.contrast.overrideState = true;
            colAdj.contrast.value = 12f;
            colAdj.saturation.overrideState = true;
            colAdj.saturation.value = 10f;

            // Cool slate-teal shadows vs warm candlelight highlights
            var split = profile.Add<SplitToning>(true);
            split.shadows.overrideState = true;
            split.shadows.value = FuneralPalette.SkyMid;
            split.highlights.overrideState = true;
            split.highlights.value = FuneralPalette.CandleAmber;
            split.balance.overrideState = true;
            split.balance.value = -10f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static LightingSettings BuildLightingSettings()
        {
            string path = MatDir + "/FuneralLightingSettings.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, path);
            }
            ls.bakedGI = true;
            ls.mixedBakeMode = MixedLightingMode.Shadowmask;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 8f;
            ls.lightmapMaxSize = 1024;
            ls.lightmapCompression = LightmapCompression.NormalQuality;
            ls.directSampleCount = 16;
            ls.indirectSampleCount = 64;
            ls.environmentSampleCount = 64;
            ls.maxBounces = 2;
            ls.ao = true;
            ls.aoMaxDistance = 1.6f;
            ls.aoExponentIndirect = 1.2f;
            ls.aoExponentDirect = 0.45f;
            EditorUtility.SetDirty(ls);
            return ls;
        }

        static FuneralMaterialLibrary BuildMaterials()
        {
            FuneralTextureFactory.GenerateAll(TexDir,
                out var ironTex, out var rosewoodTex, out var blackVelvetTex, out var oxbloodTex,
                out var carpetTex, out var brassTex, out var stoneTex, out var stainedGlassTex,
                out var bookTex, out var barkTex, out var smokeTex, out var glowTex);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Shader particleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader skyShader = Shader.Find("Elsewhere/FuneralExpress/Sky");
            Shader terrainShader = Shader.Find("Elsewhere/FuneralExpress/TerrainScroll");
            Shader shaftShader = Shader.Find("Elsewhere/FuneralExpress/LightShaft");
            Shader mistShader = Shader.Find("Elsewhere/FuneralExpress/VolumetricMist");
            Shader portalShader = Shader.Find("Elsewhere/FuneralExpress/PortalVortex");

            var lib = new FuneralMaterialLibrary();

            lib.IronBlack = MakeLit("Mat_IronBlack", litShader, new Color(1.55f, 1.62f, 1.74f, 1f), 0.78f, 0.68f, ironTex.Albedo, ironTex.Normal, 0.85f, new Vector2(1.4f, 1.4f));
            lib.EbonyPlate = MakeLit("Mat_EbonyPlate", litShader, FuneralPalette.EbonyPlate * 1.85f, 0.84f, 0.76f, null, ironTex.Normal, 0.35f, new Vector2(1.5f, 1.5f));
            lib.Rosewood = MakeLit("Mat_Rosewood", litShader, new Color(1.45f, 1.38f, 1.35f, 1f), 0.06f, 0.56f, rosewoodTex.Albedo, rosewoodTex.Normal, 0.75f, new Vector2(1.0f, 1.0f));
            lib.BlackVelvet = MakeLit("Mat_BlackVelvet", litShader, new Color(1.55f, 1.45f, 1.68f, 1f), 0.04f, 0.18f, blackVelvetTex.Albedo, blackVelvetTex.Normal, 0.85f, new Vector2(1.8f, 1.8f));
            lib.OxbloodVelvet = MakeLit("Mat_OxbloodVelvet", litShader, new Color(1.45f, 1.35f, 1.38f, 1f), 0.04f, 0.24f, oxbloodTex.Albedo, oxbloodTex.Normal, 1.0f, new Vector2(1.8f, 1.8f));
            lib.CarpetRunner = MakeLit("Mat_CarpetRunner", litShader, new Color(0.82f, 0.72f, 0.68f, 1f), 0.02f, 0.14f, carpetTex.Albedo, carpetTex.Normal, 0.65f, new Vector2(1.0f, 4.5f));
            lib.DamaskLinen = MakeLit("Mat_DamaskLinen", litShader, FuneralPalette.DamaskLinen * 0.78f, 0.02f, 0.18f, null, carpetTex.Normal, 0.22f, new Vector2(2f, 2f));
            lib.TarnishedBrass = MakeLit("Mat_TarnishedBrass", litShader, new Color(1.25f, 1.22f, 1.15f, 1f), 0.85f, 0.66f, brassTex.Albedo, brassTex.Normal, 0.72f, new Vector2(1.4f, 1.4f));
            lib.ViaductStone = MakeLit("Mat_ViaductStone", litShader, new Color(1.55f, 1.60f, 1.64f, 1f), 0.06f, 0.46f, stoneTex.Albedo, stoneTex.Normal, 1.0f, new Vector2(1.0f, 1.0f));
            lib.BogOak = MakeLit("Mat_BogOak", litShader, FuneralPalette.BogOak * 1.45f, 0.04f, 0.26f, null, barkTex.Normal, 0.75f, new Vector2(1f, 2f));
            lib.BookSpines = MakeLit("Mat_BookSpines", litShader, new Color(1.35f, 1.32f, 1.28f, 1f), 0.08f, 0.36f, bookTex, null, 0f, new Vector2(1.4f, 1.0f));
            lib.TreeBark = MakeLit("Mat_TreeBark", litShader, new Color(1.55f, 1.52f, 1.48f, 1f), 0.02f, 0.18f, barkTex.Albedo, barkTex.Normal, 1.1f, new Vector2(1.5f, 3.0f));
            lib.TreeFoliage = MakeLit("Mat_TreeFoliage", litShader, FuneralPalette.FoliageDark * 1.35f, 0.02f, 0.24f, null, null, 0f, Vector2.one);
            lib.GhostFoliage = MakeLit("Mat_GhostFoliage", litShader, FuneralPalette.FoliageGhost * 1.25f, 0.04f, 0.28f, null, null, 0f, Vector2.one, FuneralPalette.SpectralTeal * 0.22f);
            lib.DistantRidge = MakeLit("Mat_DistantRidge", litShader, FuneralPalette.RidgeMist * 1.3f, 0.0f, 0.10f, null, null, 0f, Vector2.one);

            // Stained Glass (radiant gothic jewel panes with HDR bloom!)
            lib.StainedGlass = MakeLit("Mat_StainedGlass", litShader, Color.white, 0.12f, 0.84f,
                stainedGlassTex.Albedo, null, 0f, new Vector2(1.0f, 1.0f), Color.white * 2.85f, stainedGlassTex.Emission);

            // Frosted Verdigris Conservatory Glass (translucent with sheen)
            lib.ConservatoryGlass = MakeLit("Mat_ConservatoryGlass", litShader,
                new Color(FuneralPalette.ConservatoryGlass.r, FuneralPalette.ConservatoryGlass.g, FuneralPalette.ConservatoryGlass.b, 0.54f),
                0.15f, 0.88f, null, null, 0f, Vector2.one, FuneralPalette.SpectralTeal * 0.42f, transparent: true);

            // Translucent Spectral Ghost Cloth
            lib.GhostCloth = MakeLit("Mat_GhostCloth", litShader,
                new Color(FuneralPalette.GhostCloth.r, FuneralPalette.GhostCloth.g, FuneralPalette.GhostCloth.b, 0.62f),
                0.05f, 0.30f, null, null, 0f, Vector2.one, FuneralPalette.SpectralTeal * 1.05f, transparent: true);

            // HDR Bloom Emissives
            lib.CandleFlame = MakeLit("Mat_CandleFlame", litShader, FuneralPalette.CandleAmber, 0f, 0.2f, null, null, 0f, Vector2.one, FuneralPalette.CandleAmber * 6.8f);
            lib.FurnaceEmber = MakeLit("Mat_FurnaceEmber", litShader, FuneralPalette.FurnaceEmber, 0.05f, 0.25f, null, null, 0f, Vector2.one, FuneralPalette.FurnaceEmber * 5.8f);
            lib.SpectralTealGlow = MakeLit("Mat_SpectralTealGlow", litShader, FuneralPalette.SpectralTeal, 0.1f, 0.55f, null, null, 0f, Vector2.one, FuneralPalette.SpectralTeal * 3.8f);
            lib.EtherealVioletGlow = MakeLit("Mat_EtherealVioletGlow", litShader, FuneralPalette.EtherealViolet, 0.1f, 0.55f, null, null, 0f, Vector2.one, FuneralPalette.EtherealViolet * 3.6f);
            lib.CrimsonGarnetGlow = MakeLit("Mat_CrimsonGarnetGlow", litShader, FuneralPalette.CrimsonGarnet, 0.1f, 0.55f, null, null, 0f, Vector2.one, FuneralPalette.CrimsonGarnet * 4.2f);

            // Gorge Reflective Dark Water
            lib.GorgeWater = MakeLit("Mat_GorgeWater", litShader,
                new Color(FuneralPalette.GorgeWater.r, FuneralPalette.GorgeWater.g, FuneralPalette.GorgeWater.b, 0.88f),
                0.22f, 0.94f, null, stoneTex.Normal, 0.22f, new Vector2(18f, 36f), transparent: true);

            // Custom Shaders
            lib.Skybox = SaveCustomMat("Mat_FuneralSky", skyShader, m =>
            {
                var md = FuneralPalette.Moods[0];
                m.SetColor("_SkyTop", md.SkyTop);
                m.SetColor("_SkyMid", md.SkyMid);
                m.SetColor("_SkyHorizon", md.SkyHorizon);
                m.SetColor("_AuroraA", md.AuroraTintA);
                m.SetColor("_AuroraB", md.AuroraTintB);
                m.SetColor("_MoonColor", FuneralPalette.MoonPale);
                m.SetVector("_MoonDir", new Vector4(-0.28f, 0.24f, 0.93f, 0f));
                m.SetFloat("_AuroraIntensity", 0.72f);
            });

            lib.TerrainScroll = SaveCustomMat("Mat_TerrainScroll", terrainShader, m =>
            {
                m.SetColor("_BankColor", FuneralPalette.PeatMoss);
                m.SetColor("_GorgeColor", FuneralPalette.GorgeWater);
                m.SetColor("_VeinTeal", FuneralPalette.SpectralTeal);
                m.SetColor("_VeinViolet", FuneralPalette.EtherealViolet);
                m.SetFloat("_VeinGlow", 0.52f);
            });

            lib.LightShaftWarm = SaveCustomMat("Mat_LightShaftWarm", shaftShader, m =>
            {
                m.SetColor("_Color", FuneralPalette.CandleAmber * 1.15f);
                m.SetFloat("_Alpha", 0.15f);
                m.SetFloat("_FresnelPow", 2.1f);
            });

            lib.LightShaftTeal = SaveCustomMat("Mat_LightShaftTeal", shaftShader, m =>
            {
                m.SetColor("_Color", FuneralPalette.SpectralTeal * 1.1f);
                m.SetFloat("_Alpha", 0.14f);
                m.SetFloat("_FresnelPow", 2.1f);
            });

            lib.LightShaftHeadlamp = SaveCustomMat("Mat_LightShaftHeadlamp", shaftShader, m =>
            {
                m.SetColor("_Color", FuneralPalette.CandleAmber * 1.35f);
                m.SetFloat("_Alpha", 0.22f);
                m.SetFloat("_FresnelPow", 1.8f);
            });

            lib.VolumetricMist = SaveCustomMat("Mat_VolumetricMist", mistShader, m =>
            {
                m.SetColor("_MistColor", FuneralPalette.VolumetricMist);
                m.SetColor("_AccentColor", FuneralPalette.SpectralTeal);
                m.SetFloat("_Opacity", 0.16f);
                m.SetFloat("_ScrollSpeed", 2.4f);
            });

            lib.PortalArrivalVortex = SaveCustomMat("Mat_PortalArrivalVortex", portalShader, m =>
            {
                m.SetColor("_CoreColor", FuneralPalette.SkyZenith);
                m.SetColor("_SwirlColorA", FuneralPalette.SpectralTeal * 0.95f);
                m.SetColor("_SwirlColorB", FuneralPalette.EtherealViolet * 1.05f);
                m.SetColor("_RimColor", FuneralPalette.SpectralTeal * 1.25f);
                m.SetFloat("_SwirlSpeed", 1.25f);
            });

            lib.PortalReturnVortex = SaveCustomMat("Mat_PortalReturnVortex", portalShader, m =>
            {
                m.SetColor("_CoreColor", FuneralPalette.SkyZenith);
                m.SetColor("_SwirlColorA", FuneralPalette.CrimsonGarnet * 1.15f);
                m.SetColor("_SwirlColorB", FuneralPalette.EtherealViolet * 1.05f);
                m.SetColor("_RimColor", FuneralPalette.CandleAmber * 1.25f);
                m.SetFloat("_SwirlSpeed", -1.4f);
            });

            // Smooth Transparent Particle Materials (explicit Surface=Transparent per vfx.md!)
            lib.ParticleSmoke = MakeParticleMat("Mat_ParticleSmoke", particleUnlit, smokeTex, additive: false);
            lib.ParticleEmber = MakeParticleMat("Mat_ParticleEmber", particleUnlit, glowTex, additive: true);
            lib.ParticleSpore = MakeParticleMat("Mat_ParticleSpore", particleUnlit, glowTex, additive: true);

            return lib;
        }

        static Material MakeLit(string name, Shader shader, Color baseCol, float metallic, float smooth,
            Texture2D albedo, Texture2D normal, float bumpScale, Vector2 tiling,
            Color? emission = null, Texture2D emissionMap = null, bool transparent = false)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }

            m.SetColor("_BaseColor", baseCol);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling);
            m.enableInstancing = true;

            if (normal != null)
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", tiling);
                m.SetFloat("_BumpScale", bumpScale);
            }
            else
            {
                m.DisableKeyword("_NORMALMAP");
                m.SetTexture("_BumpMap", null);
            }

            if (emission.HasValue || emissionMap != null)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission ?? Color.white);
                m.SetTexture("_EmissionMap", emissionMap);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.SetTexture("_EmissionMap", null);
            }

            if (transparent)
            {
                m.SetFloat("_Surface", 1f); // Transparent
                m.SetFloat("_Blend", 0f);   // Alpha
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);    // Double-sided glass / ghost cloth
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        static Material SaveCustomMat(string name, Shader shader, System.Action<Material> setup)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MakeParticleMat(string name, Shader shader, Texture2D tex, bool additive)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }

            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); // Transparent
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_ColorMode", 0f); // Multiply particle color
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent + 20;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif
