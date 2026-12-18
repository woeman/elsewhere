#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Builds the complete, explorable Unity scene for The Garden of Sleeping Gods at
    /// Assets/Elsewhere/Realms/GardenOfSleepingGods/GardenOfSleepingGods.unity,
    /// registers it in EditorBuildSettings, creates the URP Volume & LightingSettings,
    /// and optionally bakes Progressive GPU lightmaps, Light Probes, and Reflection Probe.
    ///
    /// Rules enforced:
    /// - No camera, no player, no AudioListener, no EventSystem in the scene.
    /// - Exact RealmArrival & RealmReturn markers matching RealmGate.cs.
    /// - No named characters, no armoured knight. Four empty spots for future lore stones.
    /// - Colliders on ground, sleeping gods, trees, rocks, hedges, architecture, and lake edge.
    /// </summary>
    public static class GardenSceneBuilder
    {
        public const string RootFolder = "Assets/Elsewhere/Realms/GardenOfSleepingGods";
        public const string ScenePath = RootFolder + "/GardenOfSleepingGods.unity";
        public const string VolumeProfilePath = RootFolder + "/GardenPostProcessProfile.asset";
        public const string LightingSettingsPath = RootFolder + "/GardenLightingSettings.asset";

        [MenuItem("Elsewhere/Realms/Build Garden of Sleeping Gods (No Bake)")]
        public static void BuildSceneOnly()
        {
            BuildAll(bakeLighting: false);
        }

        [MenuItem("Elsewhere/Realms/Build Garden of Sleeping Gods (Full + Bake)")]
        public static void BuildSceneAndBake()
        {
            BuildAll(bakeLighting: true);
        }

        public static void BuildAll(bool bakeLighting)
        {
            Debug.Log("GardenSceneBuilder: Generating smooth analytical PBR & botanical alpha textures...");
            var textures = GardenTextureFactory.GenerateAll();

            Debug.Log("GardenSceneBuilder: Sculpting low-poly sleeping gods, real-silhouette trees, hedges, flowers, lake & terrain meshes...");
            var meshes = GardenMeshFactory.GenerateAll();

            Debug.Log("GardenSceneBuilder: Creating materials & modular prefabs...");
            var mats = GardenPrefabFactory.BuildMaterials(textures);
            var prefabs = GardenPrefabFactory.BuildPrefabs(meshes, mats);

            Debug.Log("GardenSceneBuilder: Assembling GardenOfSleepingGods.unity...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("GardenOfSleepingGods").transform;

            // 1. Lighting, Sky, Fog, Global Volume & Realm Controller
            var controller = BuildAtmosphereAndController(root, mats);

            // 2. Terrain Basin, Still Black Mirror Lake, Carved Stone Lake Rim & Colliders
            BuildTerrainAndLake(root, meshes, mats);

            // 3. Arrival Terrace, RealmArrival, Obsidian Return Portal Arch (with RealmReturn) & Pathways
            BuildArrivalAndReturnCourt(root, prefabs, controller);
            BuildGardenPathways(root, prefabs);

            // 4. Three Monumental Unnamed Sleeping Stone Gods + Breathing Overgrown Hedges + Roots
            BuildNorthSleepingGod(root, meshes, mats, prefabs);
            BuildWestSleepingGod(root, meshes, mats, prefabs);
            BuildEastSleepingGod(root, meshes, mats, prefabs);

            // 5. Four Empty Lore Stone Spots (no named characters, no knight!)
            BuildEmptyLoreStoneSpots(root, prefabs);

            // 6. Real-Silhouette Gnarled Trees (Weeping Willows, Temple Yews, Sentinel Dusk-Oaks), Ferns, Reeds, Boulders
            BuildBotanicalForestAndFlora(root, prefabs);

            // 7. Strange Reactive Night-Flowers Along Pathways, Overlooks & Lake Rim
            BuildReactiveFlowers(root, prefabs);

            // 8. Drifting Glowing Pollen & Soft Dusk Light Shafts
            BuildDriftingPollenAndShafts(root, mats, prefabs);

            // 9. Baked Light Probes & Reflection Probe over the Black Lake
            BuildProbes(root);

            // 10. Save Scene & Register in Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuildSettings();

            // 11. LightingSettings & Optional Progressive GPU Bake
            var ls = CreateOrUpdateLightingSettings();
            Lightmapping.lightingSettings = ls;

            if (bakeLighting)
            {
                Debug.Log("GardenSceneBuilder: Baking lightmaps, light probes, and reflection probe...");
                var initSky = GardenPalette.EvaluateSky(0.04f);
                GardenPalette.PushSkyGlobals(initSky, false);
                Lightmapping.Bake();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("GardenSceneBuilder: Completed " + ScenePath + " (registered in EditorBuildSettings).");
        }

        // ---- 1. Atmosphere, Turning Dusk Sky, Lighting & Post-Processing ----

        static GardenRealmController BuildAtmosphereAndController(Transform root, GardenPrefabFactory.MaterialCatalog mats)
        {
            var initSky = GardenPalette.EvaluateSky(0.04f);
            GardenPalette.PushSkyGlobals(initSky, false);

            RenderSettings.skybox = mats.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = initSky.FogColor;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = initSky.AmbientSky;
            RenderSettings.ambientEquatorColor = initSky.AmbientEquator;
            RenderSettings.ambientGroundColor = initSky.AmbientGround;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.85f;

            var envGroup = new GameObject("AtmosphereAndLighting").transform;
            envGroup.SetParent(root, false);

            // Low raking dusk sun (Mixed mode so static shadows bake + dynamic warlock & flowers cast crisp shadows!)
            var keyGo = new GameObject("DuskKeySun");
            keyGo.transform.SetParent(envGroup, false);
            keyGo.transform.rotation = Quaternion.LookRotation(-initSky.SunDir, Vector3.up);
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.lightmapBakeType = LightmapBakeType.Mixed;
            keyLight.color = initSky.SunColor;
            keyLight.intensity = 2.15f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.78f;
            keyLight.shadowBias = 0.04f;
            keyLight.shadowNormalBias = 0.4f;
            RenderSettings.sun = keyLight;

            // Cool twilight sky rim directional light (prevents dark sleeping god shadows from crushing to black)
            var rimGo = new GameObject("TwilightRimLight");
            rimGo.transform.SetParent(envGroup, false);
            rimGo.transform.rotation = Quaternion.Euler(26f, 48f, 0f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.lightmapBakeType = LightmapBakeType.Realtime;
            rimLight.color = Color.Lerp(initSky.AuroraA, initSky.AuroraB, 0.45f) * 1.15f;
            rimLight.intensity = 0.65f;
            rimLight.shadows = LightShadows.None;

            // Soft baked sculptural dusk lights placed cleanly IN FRONT of each sleeping stone god's face (never inside!)
            CreateBakedAccentLight(envGroup, "NorthGodSculptLight", new Vector3(-3f, GardenPalette.WaterY + 8.5f, 30f), new Color(0.76f, 0.84f, 0.96f), 46f, 44f);
            CreateBakedAccentLight(envGroup, "NorthGodCrownRim", new Vector3(-15f, 22.5f, 44f), new Color(0.96f, 0.72f, 0.58f), 38f, 36f);
            CreateBakedAccentLight(envGroup, "NorthHandGlowLight", new Vector3(-14.5f, GardenPalette.WaterY + 3.4f, 18.5f), new Color(0.95f, 0.76f, 0.56f), 22f, 34f);
            CreateBakedAccentLight(envGroup, "WestGodSculptLight", new Vector3(-28f, 9.5f, 9f), new Color(0.76f, 0.68f, 0.94f), 36f, 44f);
            CreateBakedAccentLight(envGroup, "EastGodSculptLight", new Vector3(29f, 9.5f, 9f), new Color(0.60f, 0.86f, 0.84f), 36f, 44f);
            CreateBakedAccentLight(envGroup, "ArrivalCourtGlow", GardenPalette.OnGround(0f, -45f, 4.2f), new Color(0.96f, 0.74f, 0.54f), 22f, 30f);

            // Global URP Volume (ACES Tonemapping + controlled Bloom + subtle Vignette + Color Adjustments)
            var volGo = new GameObject("GardenPostProcessVolume");
            volGo.transform.SetParent(envGroup, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = CreateOrUpdateVolumeProfile();

            // Realm Controller + Sparse Ambient Dusk Soundscape
            var ctrlGo = new GameObject("GardenRealmController");
            ctrlGo.transform.SetParent(root, false);
            var ctrl = ctrlGo.AddComponent<GardenRealmController>();
            ctrl.gardenRoot = root;
            ctrl.duskKeyLight = keyLight;
            ctrl.duskRimLight = rimLight;
            ctrl.skyboxMaterial = mats.Skybox;
            ctrl.skyCycleSeconds = 96f;
            ctrl.startPhase = 0.04f;
            ctrl.fogDensity = 0.0085f;
            ctrl.keyLightIntensity = 2.15f;
            ctrl.rimLightIntensity = 0.65f;

            ctrlGo.AddComponent<GardenAudio>();

            return ctrl;
        }

        static void CreateBakedAccentLight(Transform parent, string name, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.96f, 0.90f, 1.0f, 1f));

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.18f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(8f);
            colorAdj.colorFilter.Override(new Color(0.97f, 0.96f, 1.0f, 1f));

            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.04f, 0.03f, 0.07f, 1f));
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.42f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---- 2. Terrain Basin, Black Mirror Lake, Stone Rim & Colliders ----

        static void BuildTerrainAndLake(Transform root, GardenMeshFactory.MeshCatalog meshes, GardenPrefabFactory.MaterialCatalog mats)
        {
            var group = new GameObject("TerrainAndBlackLake").transform;
            group.SetParent(root, false);

            var terrainGo = new GameObject("GardenTerrain");
            terrainGo.transform.SetParent(group, false);
            terrainGo.AddComponent<MeshFilter>().sharedMesh = meshes.Terrain;
            terrainGo.AddComponent<MeshRenderer>().sharedMaterial = mats.Terrain;
            terrainGo.AddComponent<MeshCollider>().sharedMesh = meshes.Terrain;
            SetStaticFlags(terrainGo, true);

            var lakeGo = new GameObject("StillBlackLake");
            lakeGo.transform.SetParent(group, false);
            lakeGo.AddComponent<MeshFilter>().sharedMesh = meshes.BlackLakeSurface;
            var lakeMr = lakeGo.AddComponent<MeshRenderer>();
            lakeMr.sharedMaterial = mats.BlackLake;
            lakeMr.shadowCastingMode = ShadowCastingMode.Off;
            lakeMr.receiveShadows = false;
            lakeGo.AddComponent<GardenPassable>().why = "still black mirror lake surface (bordered by solid lake edge collider)";

            var rimGo = new GameObject("LakeStoneRim");
            rimGo.transform.SetParent(group, false);
            rimGo.AddComponent<MeshFilter>().sharedMesh = meshes.LakeEdgeRim;
            rimGo.AddComponent<MeshRenderer>().sharedMaterial = mats.GodStone;
            rimGo.AddComponent<MeshCollider>().sharedMesh = meshes.LakeEdgeRim;
            SetStaticFlags(rimGo, true);

            // Solid invisible lake-edge collider ring so the warlock cannot step off into the deep black lake
            var lakeBarrier = new GameObject("LakeEdgeCollider");
            lakeBarrier.transform.SetParent(group, false);
            lakeBarrier.AddComponent<MeshCollider>().sharedMesh = meshes.LakeEdgeCollider;

            // Solid invisible outer cliff rim barrier so the warlock can never fall out of the world
            var outerBarrier = new GameObject("OuterWorldBoundaryCollider");
            outerBarrier.transform.SetParent(group, false);
            outerBarrier.AddComponent<MeshCollider>().sharedMesh = meshes.OuterPerimeterCollider;
        }

        // ---- 3. Arrival Terrace, Obsidian Return Portal & Mossy Flagstone Pathways ----

        static void BuildArrivalAndReturnCourt(Transform root, GardenPrefabFactory.PrefabCatalog prefabs, GardenRealmController controller)
        {
            var court = new GameObject("ArrivalAndReturnCourt").transform;
            court.SetParent(root, false);

            // EXACT marker name expected by RealmGate.cs — facing +Z (North) over the garden & sleeping gods!
            var arrival = new GameObject("RealmArrival");
            arrival.transform.SetParent(court, false);
            arrival.transform.position = GardenPalette.OnGround(GardenPalette.ArrivalXZ.x, GardenPalette.ArrivalXZ.z, 0.16f);
            arrival.transform.rotation = Quaternion.identity;

            // Obsidian Return Portal Arch 11.5m behind arrival (contains child RealmReturn & GardenReturnPortal!)
            var portalGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.ObsidianReturnPortal, court);
            portalGo.name = "ObsidianReturnPortal";
            portalGo.transform.position = GardenPalette.OnGround(GardenPalette.ReturnArchXZ.x, GardenPalette.ReturnArchXZ.z, -0.02f);
            portalGo.transform.rotation = Quaternion.identity; // facing +Z toward the garden & arriving warlock

            var returnScript = portalGo.GetComponent<GardenReturnPortal>();
            if (returnScript != null)
                returnScript.realmController = controller;

            // Creeping ancient roots embracing the flanks of the return obsidian portal arch
            for (int side = -1; side <= 1; side += 2)
            {
                var rGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, court);
                rGo.name = side < 0 ? "PortalRoot_West" : "PortalRoot_East";
                rGo.transform.position = portalGo.transform.position + new Vector3(side * 3.1f, -0.35f, -0.6f);
                rGo.transform.rotation = Quaternion.Euler(0f, side * 42f, 0f);
                rGo.transform.localScale = new Vector3(0.45f, 0.42f, 0.45f);
                SetStaticFlags(rGo, true);
            }

            // Curved weathered stone garden parapets framing the arrival overlook terrace (human scale 1.05m)
            Vector3[] parapetPos =
            {
                GardenPalette.OnGround(-7.8f, -43.5f, -0.10f),
                GardenPalette.OnGround(7.8f, -43.5f, -0.10f),
                GardenPalette.OnGround(-9.5f, -52.5f, -0.10f),
                GardenPalette.OnGround(9.5f, -52.5f, -0.10f),
            };
            float[] parapetYaw = { 24f, -24f, 64f, -64f };
            for (int i = 0; i < parapetPos.Length; i++)
            {
                var pGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GardenParapet, court);
                pGo.name = "ArrivalParapet_" + i;
                pGo.transform.position = parapetPos[i];
                pGo.transform.rotation = Quaternion.Euler(0f, parapetYaw[i], 0f);
                SetStaticFlags(pGo, true);
            }

            // Gentle mossy stone steps descending from the Return Portal to the Arrival Terrace and toward the lake rim
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(-53.0f, -47.8f, i / 3f);
                var sGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.StepSlab, court);
                sGo.name = "PortalApproachStep_" + i;
                sGo.transform.position = GardenPalette.OnGround(0f, z, -0.05f);
                sGo.transform.rotation = Quaternion.Euler(0f, (i % 2 == 0 ? 3f : -3f), 0f);
                sGo.transform.localScale = new Vector3(1.15f, 0.9f, 1.0f);
                SetStaticFlags(sGo, true);
            }
        }

        static void BuildGardenPathways(Transform root, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var paths = new GameObject("GardenPathways").transform;
            paths.SetParent(root, false);

            // Smooth organic stepping-stone trails looping around the black mirror lake & connecting all 4 lore-stone clearings
            Vector2[][] loops =
            {
                // Arrival court straight toward South Lake Overlook (starts cleanly ahead of arrival camera)
                new[] { new Vector2(0f, -41.5f), new Vector2(0f, -36.5f), new Vector2(0f, -30.5f), new Vector2(0f, -23.5f) },
                // West shore trail via LoreStoneSpot_01 & LoreStoneSpot_02 up to the Walkable God Hand approach
                new[] { new Vector2(-3f, -34f), new Vector2(-11.5f, -34.5f), new Vector2(-21f, -26f), new Vector2(-28.5f, -16f), new Vector2(-28.5f, -8.5f), new Vector2(-34f, 4f), new Vector2(-32f, 19f), new Vector2(-25f, 30f) },
                // East shore trail via LoreStoneSpot_03 & northern overlook LoreStoneSpot_04
                new[] { new Vector2(3f, -34f), new Vector2(14f, -31f), new Vector2(25f, -24f), new Vector2(32.5f, -15.5f), new Vector2(36f, -3f), new Vector2(34f, 14f), new Vector2(26f, 29f), new Vector2(16.5f, 39.5f), new Vector2(4f, 41f) },
            };

            var rng = new System.Random(519);
            int idx = 0;
            foreach (var trail in loops)
            {
                for (int s = 0; s < trail.Length - 1; s++)
                {
                    Vector2 a = trail[s];
                    Vector2 b = trail[s + 1];
                    float dist = Vector2.Distance(a, b);
                    int stones = Mathf.Max(2, Mathf.RoundToInt(dist / 2.25f));
                    for (int k = 0; k < stones; k++)
                    {
                        float t = k / (float)stones;
                        Vector2 pt = Vector2.Lerp(a, b, t);
                        if (GardenPalette.LakeRadial(pt.x, pt.y) < 1.03f) continue;

                        pt.x += ((float)rng.NextDouble() - 0.5f) * 0.65f;
                        pt.y += ((float)rng.NextDouble() - 0.5f) * 0.65f;

                        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.FlagstoneDisk, paths);
                        go.name = "SteppingStone_" + (idx++);
                        Vector3 pos = GardenPalette.OnGround(pt.x, pt.y, -0.02f);
                        Vector3 norm = GardenPalette.GroundNormal(pt.x, pt.y);
                        go.transform.position = pos;
                        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, norm) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        float sc = 0.85f + (float)rng.NextDouble() * 0.50f;
                        go.transform.localScale = new Vector3(sc, 0.8f, sc * (0.85f + (float)rng.NextDouble() * 0.25f));
                        SetStaticFlags(go, true);
                    }
                }
            }
        }

        // ---- 4. Three Monumental Sleeping Stone Gods + Breathing Overgrown Hedges ----

        static void BuildNorthSleepingGod(Transform root, GardenMeshFactory.MeshCatalog meshes, GardenPrefabFactory.MaterialCatalog mats, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var godRoot = new GameObject("SleepingGod_North").transform;
            godRoot.SetParent(root, false);
            Vector3 anchor = GardenPalette.OnGround(GardenPalette.NorthGodXZ.x, GardenPalette.NorthGodXZ.y, 0f);
            godRoot.position = anchor;

            // Colossal serene sleeping stone head rising majestically behind the still black mirror lake
            CreateSolidMeshChild(godRoot, "StoneHead_Sovereign", meshes.GodHeadSovereign, mats.GodStone,
                new Vector3(0f, 5.8f, 0f), Quaternion.Euler(10f, 8f, -14f), Vector3.one * 1.56f, isStatic: true);

            // Grounded gnarled roots cradling the god's mossy cheek and buried collarbone (hugging terrain, zero floating poles)
            var headRoots = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, godRoot);
            headRoots.name = "CollarRoots_West";
            headRoots.transform.position = GardenPalette.OnGround(GardenPalette.NorthGodXZ.x - 6.8f, GardenPalette.NorthGodXZ.y - 2.5f, 0.4f);
            headRoots.transform.rotation = Quaternion.Euler(0f, 32f, 0f);
            headRoots.transform.localScale = Vector3.one * 0.92f;
            SetStaticFlags(headRoots, true);

            var headRootsEast = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, godRoot);
            headRootsEast.name = "CollarRoots_East";
            headRootsEast.transform.position = GardenPalette.OnGround(GardenPalette.NorthGodXZ.x + 7.2f, GardenPalette.NorthGodXZ.y - 3.2f, 0.3f);
            headRootsEast.transform.rotation = Quaternion.Euler(0f, -42f, 0f);
            headRootsEast.transform.localScale = Vector3.one * 0.88f;
            SetStaticFlags(headRootsEast, true);

            // Colossal sunken breathing chest & shoulder terrace beside the head (non-convex collider avoids PhysX 256-poly warning)
            var chestGo = CreateSolidMeshChild(godRoot, "BreathingTorso", meshes.GodChestBreathing, mats.GodMoss,
                new Vector3(15.5f, 0.6f, -3.5f), Quaternion.Euler(6f, -18f, -8f), new Vector3(1.28f, 1.22f, 1.24f), isStatic: false, convexCollider: false);

            // Outstretched walkable stone forearm & open hand emerging from the NW bank (-25.5, 34.8) out onto the black mirror lake!
            CreateSolidMeshChild(root, "SleepingGod_WalkableStoneHand", meshes.GodWalkableArmHand, mats.GodStone,
                new Vector3(-14.5f, GardenPalette.WaterY + 0.55f, 18.5f), Quaternion.Euler(0f, -34f, 0f), new Vector3(1.12f, 1.0f, 1.12f), isStatic: true);

            // Mossy root clutch anchoring the forearm smoothly into the NW hillside bank
            var armRoots = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, godRoot);
            armRoots.name = "ForearmRoots";
            armRoots.transform.position = GardenPalette.OnGround(-25.5f, 34.5f, 1.2f);
            armRoots.transform.rotation = Quaternion.Euler(0f, -34f, 10f);
            armRoots.transform.localScale = Vector3.one * 1.25f;
            SetStaticFlags(armRoots, true);

            // 7 overgrown mossy hedges draped across & beside the god's chest that physically heave & sway with its breathing!
            Vector3[] hedgeOffsets =
            {
                new Vector3(8.5f, 2.6f, -11.5f),
                new Vector3(15.2f, 3.1f, -10.8f),
                new Vector3(21.5f, 2.2f, -7.2f),
                new Vector3(11.8f, 3.8f, -3.5f),
                new Vector3(18.8f, 3.4f, -1.2f),
                new Vector3(5.2f, 1.8f, -8.8f),
                new Vector3(-7.8f, 1.2f, -7.4f),
            };
            float[] hedgeYaws = { -16f, -28f, -52f, -10f, -34f, 18f, 44f };
            var hedges = SpawnBreathingHedges(godRoot, prefabs.BreathingHedge, hedgeOffsets, hedgeYaws, 1.25f);

            // Breath-lifted golden-teal pollen rising gently from the sleeping god's chest hedges
            var breathPs = CreateAmbientPollenVolume(godRoot, "NorthGodBreathPollen", new Vector3(13.5f, 4.5f, -5.5f), new Vector3(16f, 2.5f, 11f), mats.PollenGold, rate: 5f, maxParticles: 65);

            var breather = godRoot.gameObject.AddComponent<GardenGodBreathing>();
            breather.breathPeriod = 14.4f;
            breather.phaseOffset = 0f;
            breather.chestRoot = chestGo.transform;
            breather.chestLiftMeters = 0.52f;
            breather.chestScalePulse = 0.028f;
            breather.breathingHedges = hedges;
            breather.hedgeLiftMeters = 0.42f;
            breather.hedgeSwayDegrees = 4.8f;
            breather.breathPollen = breathPs;
        }

        static void BuildWestSleepingGod(Transform root, GardenMeshFactory.MeshCatalog meshes, GardenPrefabFactory.MaterialCatalog mats, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var godRoot = new GameObject("SleepingGod_West").transform;
            godRoot.SetParent(root, false);
            godRoot.position = GardenPalette.OnGround(GardenPalette.WestGodXZ.x, GardenPalette.WestGodXZ.y, 0f);

            // Veiled reclining stone head half-buried in the western mossy slope, angled gracefully across the mirror lake
            CreateSolidMeshChild(godRoot, "StoneHead_VeiledWest", meshes.GodHeadVeiled, mats.GodStone,
                new Vector3(-0.5f, 5.4f, -2.0f), Quaternion.Euler(-18f, -104f, 14f), Vector3.one * 1.48f, isStatic: true);

            var roots = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, godRoot);
            roots.name = "WestGodRoots";
            roots.transform.position = GardenPalette.OnGround(GardenPalette.WestGodXZ.x + 2.5f, GardenPalette.WestGodXZ.y - 4.8f, 0.2f);
            roots.transform.rotation = Quaternion.Euler(0f, 110f, 0f);
            roots.transform.localScale = Vector3.one * 0.95f;
            SetStaticFlags(roots, true);

            var chestGo = CreateSolidMeshChild(godRoot, "BreathingTorso_West", meshes.GodChestBreathing, mats.GodMoss,
                new Vector3(1.5f, 0.2f, 10.5f), Quaternion.Euler(4f, 76f, 6f), new Vector3(1.02f, 0.98f, 1.02f), isStatic: false, convexCollider: false);

            Vector3[] hedgeOffsets =
            {
                new Vector3(7.2f, 1.4f, 6.2f),
                new Vector3(8.5f, 1.8f, 12.8f),
                new Vector3(4.5f, 2.8f, 9.5f),
                new Vector3(5.6f, 1.5f, 17.5f),
                new Vector3(4.8f, 0.9f, -1.8f),
            };
            float[] hedgeYaws = { 82f, 96f, 72f, 112f, 58f };
            var hedges = SpawnBreathingHedges(godRoot, prefabs.BreathingHedge, hedgeOffsets, hedgeYaws, 1.12f);

            var breathPs = CreateAmbientPollenVolume(godRoot, "WestGodBreathPollen", new Vector3(4f, 3.5f, 10f), new Vector3(10f, 2f, 14f), mats.PollenTeal, rate: 4f, maxParticles: 55);

            var breather = godRoot.gameObject.AddComponent<GardenGodBreathing>();
            breather.breathPeriod = 16.2f;
            breather.phaseOffset = 2.1f;
            breather.chestRoot = chestGo.transform;
            breather.chestLiftMeters = 0.42f;
            breather.chestScalePulse = 0.025f;
            breather.breathingHedges = hedges;
            breather.hedgeLiftMeters = 0.36f;
            breather.hedgeSwayDegrees = 4.4f;
            breather.breathPollen = breathPs;
        }

        static void BuildEastSleepingGod(Transform root, GardenMeshFactory.MeshCatalog meshes, GardenPrefabFactory.MaterialCatalog mats, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var godRoot = new GameObject("SleepingGod_East").transform;
            godRoot.SetParent(root, false);
            godRoot.position = GardenPalette.OnGround(GardenPalette.EastGodXZ.x, GardenPalette.EastGodXZ.y, 0f);

            // Serene sleeping stone god nested into the eastern fern bank, facing westward across the mirror lake
            CreateSolidMeshChild(godRoot, "StoneHead_VeiledEast", meshes.GodHeadVeiled, mats.GodStone,
                new Vector3(0.6f, 5.6f, 2.8f), Quaternion.Euler(-14f, 102f, -14f), Vector3.one * 1.50f, isStatic: true);

            var chestGo = CreateSolidMeshChild(godRoot, "BreathingTorso_East", meshes.GodChestBreathing, mats.GodMoss,
                new Vector3(-1.2f, 0.2f, -10.2f), Quaternion.Euler(-4f, -84f, -5f), new Vector3(1.04f, 1.00f, 1.04f), isStatic: false, convexCollider: false);

            // Colossal weathered stone forearm arching over mossy ferns beside the eastern trail
            CreateSolidMeshChild(godRoot, "StoneArchingArm", meshes.GodArchingArm, mats.GodStone,
                new Vector3(-10.5f, 1.4f, 11.5f), Quaternion.Euler(0f, -24f, 0f), Vector3.one * 1.05f, isStatic: true);

            var roots = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.GnarledRootClutch, godRoot);
            roots.name = "EastGodRoots";
            roots.transform.position = GardenPalette.OnGround(GardenPalette.EastGodXZ.x - 9.2f, GardenPalette.EastGodXZ.y + 11.2f, 0.25f);
            roots.transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            roots.transform.localScale = Vector3.one * 0.90f;
            SetStaticFlags(roots, true);

            Vector3[] hedgeOffsets =
            {
                new Vector3(-7.6f, 1.4f, -6.4f),
                new Vector3(-8.4f, 1.9f, -13.2f),
                new Vector3(-4.2f, 2.7f, -9.8f),
                new Vector3(-5.8f, 1.3f, -18.2f),
                new Vector3(-6.4f, 1.1f, 0.8f),
            };
            float[] hedgeYaws = { -84f, -102f, -76f, -118f, -64f };
            var hedges = SpawnBreathingHedges(godRoot, prefabs.BreathingHedge, hedgeOffsets, hedgeYaws, 1.14f);

            var breathPs = CreateAmbientPollenVolume(godRoot, "EastGodBreathPollen", new Vector3(-4f, 3.5f, -10f), new Vector3(10f, 2f, 14f), mats.PollenGold, rate: 4f, maxParticles: 55);

            var breather = godRoot.gameObject.AddComponent<GardenGodBreathing>();
            breather.breathPeriod = 13.4f;
            breather.phaseOffset = 4.3f;
            breather.chestRoot = chestGo.transform;
            breather.chestLiftMeters = 0.44f;
            breather.chestScalePulse = 0.026f;
            breather.breathingHedges = hedges;
            breather.hedgeLiftMeters = 0.38f;
            breather.hedgeSwayDegrees = 4.6f;
            breather.breathPollen = breathPs;
        }

        static Transform[] SpawnBreathingHedges(Transform godRoot, GameObject hedgePrefab, Vector3[] localOffsets, float[] yaws, float baseScale)
        {
            var list = new Transform[localOffsets.Length];
            for (int i = 0; i < localOffsets.Length; i++)
            {
                var hGo = (GameObject)PrefabUtility.InstantiatePrefab(hedgePrefab, godRoot);
                hGo.name = "BreathingHedge_" + i;
                Vector3 wp = godRoot.position + localOffsets[i];
                float groundY = GardenPalette.TerrainHeight(wp.x, wp.z);
                // Always plant breathing hedges firmly into the mossy terrain/chest bank (never floating!)
                hGo.transform.position = new Vector3(wp.x, groundY - 0.25f, wp.z);
                hGo.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                float sc = baseScale * (0.90f + (i % 3) * 0.12f);
                hGo.transform.localScale = new Vector3(sc, sc * 0.96f, sc);
                list[i] = hGo.transform;
            }
            return list;
        }

        // ---- 5. Four Empty Lore Stone Spots (NO Named Characters, NO Knight!) ----

        static void BuildEmptyLoreStoneSpots(Transform root, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var group = new GameObject("EmptyLoreStoneSpots").transform;
            group.SetParent(root, false);

            for (int i = 0; i < GardenPalette.LoreStoneSpots.Length; i++)
            {
                Vector2 xz = GardenPalette.LoreStoneSpots[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.LoreStoneSpot, group);
                go.name = "LoreStoneSpot_0" + (i + 1);
                go.transform.position = GardenPalette.OnGround(xz.x, xz.y, 0.0f);

                // Face gently toward the center of the still black mirror lake
                Vector3 toLake = new Vector3(GardenPalette.LakeCenter.x - xz.x, 0f, GardenPalette.LakeCenter.y - xz.y);
                if (toLake.sqrMagnitude > 0.1f)
                    go.transform.rotation = Quaternion.LookRotation(toLake.normalized, Vector3.up);

                SetStaticFlags(go, true);

                // Soft baked twilight glow marking each quiet empty lore clearing
                CreateBakedAccentLight(go.transform, "ClearingGlow", go.transform.position + Vector3.up * 2.1f, new Color(0.76f, 0.86f, 0.95f), 11f, 16f);
            }
        }

        // ---- 6. Real-Silhouette Gnarled Trees, Ferns, Reeds & Smooth Mossy Boulders ----

        static void BuildBotanicalForestAndFlora(Transform root, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var treesGroup = new GameObject("AncientTrees").transform;
            treesGroup.SetParent(root, false);

            var floraGroup = new GameObject("FernsAndReeds").transform;
            floraGroup.SetParent(root, false);

            var rocksGroup = new GameObject("WeatheredBoulders").transform;
            rocksGroup.SetParent(root, false);

            // Hand-composed hero weeping willows leaning gracefully over the black mirror lake & arrival vistas
            (float x, float z, float yaw, float scale)[] willows =
            {
                (-16.5f, -24.5f,  28f, 1.05f),
                ( 19.5f, -23.0f, -35f, 1.12f),
                (-38.5f,  -4.0f,  68f, 1.18f),
                ( 39.0f, -12.5f, -72f, 1.15f),
                ( 34.5f,  24.5f, -128f, 1.10f),
                (-35.5f,  34.0f, 134f, 1.16f),
                ( 24.0f,  46.0f, -155f, 1.08f),
                (-19.0f, -49.0f,  15f, 1.04f),
                ( 18.5f, -51.0f, -18f, 1.08f),
            };
            for (int i = 0; i < willows.Length; i++)
            {
                var w = willows[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.WeepingWillow, treesGroup);
                go.name = "WeepingWillow_" + i;
                go.transform.position = GardenPalette.OnGround(w.x, w.z, -0.15f);
                go.transform.rotation = Quaternion.Euler(0f, w.yaw, 0f);
                go.transform.localScale = Vector3.one * w.scale;
                SetStaticFlags(go, true);
            }

            // Gnarled ancient temple yews with crooked lacy gothic silhouettes framing paths & god terraces
            (float x, float z, float yaw, float scale)[] yews =
            {
                (-13.5f, -58.5f,  14f, 1.10f),
                ( 14.0f, -59.0f, -22f, 1.15f),
                (-28.0f, -36.5f,  45f, 1.08f),
                ( 30.5f, -34.0f, -55f, 1.12f),
                (-46.5f, -20.5f,  72f, 1.22f),
                ( 52.0f, -24.0f, -84f, 1.18f),
                (-56.0f,  30.0f, 118f, 1.25f),
                ( 55.5f,  32.0f, -112f, 1.20f),
                (-26.5f,  58.5f, 148f, 1.22f),
                ( 32.0f,  56.0f, -142f, 1.18f),
                ( -1.5f,  72.0f, 175f, 1.28f),
                (-38.0f, -52.0f,  30f, 1.16f),
                ( 40.0f, -49.0f, -40f, 1.14f),
            };
            for (int i = 0; i < yews.Length; i++)
            {
                var y = yews[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.TempleYew, treesGroup);
                go.name = "TempleYew_" + i;
                go.transform.position = GardenPalette.OnGround(y.x, y.z, -0.18f);
                go.transform.rotation = Quaternion.Euler(0f, y.yaw, 0f);
                go.transform.localScale = Vector3.one * y.scale;
                SetStaticFlags(go, true);
            }

            // Monumental ancient dusk-oaks ringing the outer mossy ridges for layered silhouette horizon depth
            const int ringOaks = 16;
            for (int i = 0; i < ringOaks; i++)
            {
                float ang = (i / (float)ringOaks) * Mathf.PI * 2f + 0.14f;
                float r = 74f + (i % 3) * 5.5f;
                float x = Mathf.Cos(ang) * r;
                float z = Mathf.Sin(ang) * r;
                // Keep direct sightline right behind North Sleeping God's crown open to the turning sky
                if (z > 64f && Mathf.Abs(x + 4f) < 15f) continue;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.SentinelOak, treesGroup);
                go.name = "SentinelOak_" + i;
                go.transform.position = GardenPalette.OnGround(x, z, -0.25f);
                go.transform.rotation = Quaternion.Euler(0f, i * 67f, 0f);
                go.transform.localScale = Vector3.one * (1.05f + (i % 4) * 0.14f);
                SetStaticFlags(go, true);
            }

            // Delicate sedge reeds framing the obsidian black mirror lake shoreline
            const int reedCount = 58;
            for (int i = 0; i < reedCount; i++)
            {
                float ang = (i / (float)reedCount) * Mathf.PI * 2f;
                float deg = ang * Mathf.Rad2Deg;
                // Keep south scenic overlook & walkable god hand clear
                if (deg > 252f && deg < 288f) continue;
                if (deg > 126f && deg < 168f) continue;

                float warp = 1f + 0.085f * Mathf.Sin(ang * 3f + 0.6f) + 0.055f * Mathf.Cos(ang * 5f - 1.1f) + 0.030f * Mathf.Sin(ang * 7f + 2.3f);
                float radScale = 0.99f + ((i % 3) * 0.035f);
                float x = GardenPalette.LakeCenter.x + Mathf.Cos(ang) * GardenPalette.LakeRadiusX * radScale * warp;
                float z = GardenPalette.LakeCenter.y + Mathf.Sin(ang) * GardenPalette.LakeRadiusZ * radScale * warp;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.ReedCluster, floraGroup);
                go.name = "ShoreReeds_" + i;
                go.transform.position = new Vector3(x, Mathf.Max(GardenPalette.WaterY - 0.12f, GardenPalette.TerrainHeight(x, z) - 0.08f), z);
                go.transform.rotation = Quaternion.Euler(0f, i * 53f, 0f);
                float sc = 0.85f + (i % 4) * 0.16f;
                go.transform.localScale = new Vector3(sc, sc * (0.9f + (i % 3) * 0.15f), sc);
            }

            // Lush arching pinnate fern clusters tucked along paths, tree roots, and sleeping god bases
            var rng = new System.Random(904);
            int fernsPlaced = 0;
            for (int tries = 0; tries < 360 && fernsPlaced < 68; tries++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 66f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * 62f;
                if (GardenPalette.LakeRadial(x, z) < 1.10f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(GardenPalette.ArrivalXZ.x, GardenPalette.ArrivalXZ.z)) < 5.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(GardenPalette.ReturnArchXZ.x, GardenPalette.ReturnArchXZ.z)) < 6.5f) continue;
                if (NearAnyLoreSpot(x, z, 3.2f)) continue;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.FernCluster, floraGroup);
                go.name = "FernCluster_" + fernsPlaced;
                Vector3 pos = GardenPalette.OnGround(x, z, -0.05f);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, GardenPalette.GroundNormal(x, z)) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float sc = 0.78f + (float)rng.NextDouble() * 0.65f;
                go.transform.localScale = Vector3.one * sc;
                fernsPlaced++;
            }

            // Smooth weathered mossy boulders grounding the shore, hills & sleeping gods (solid MeshColliders!)
            int rocksPlaced = 0;
            for (int tries = 0; tries < 320 && rocksPlaced < 52; tries++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 76f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * 70f;
                float lr = GardenPalette.LakeRadial(x, z);
                if (lr < 1.05f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(GardenPalette.ArrivalXZ.x, GardenPalette.ArrivalXZ.z)) < 9.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(GardenPalette.ReturnArchXZ.x, GardenPalette.ReturnArchXZ.z)) < 8.5f) continue;
                if (NearAnyLoreSpot(x, z, 4.5f)) continue;
                // Keep direct central approach unobstructed
                if (Mathf.Abs(x) < 4.5f && z > -55f && z < -20f) continue;

                var prefab = (rocksPlaced % 2 == 0) ? prefabs.BoulderA : prefabs.BoulderB;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rocksGroup);
                go.name = "MossyBoulder_" + rocksPlaced;
                float sc = 0.65f + (float)rng.NextDouble() * 1.45f;
                go.transform.position = GardenPalette.OnGround(x, z, -sc * 0.22f);
                go.transform.rotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 18f, (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 18f);
                go.transform.localScale = Vector3.one * sc;
                SetStaticFlags(go, true);
                rocksPlaced++;
            }
        }

        static bool NearAnyLoreSpot(float x, float z, float minDist)
        {
            var pt = new Vector2(x, z);
            for (int i = 0; i < GardenPalette.LoreStoneSpots.Length; i++)
                if (Vector2.Distance(pt, GardenPalette.LoreStoneSpots[i]) < minDist) return true;
            return false;
        }

        // ---- 7. Strange Reactive Night-Flowers (Open as You Approach, Close as You Pass) ----

        static void BuildReactiveFlowers(Transform root, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var group = new GameObject("StrangeReactiveFlowers").transform;
            group.SetParent(root, false);

            // Hand-placed clusters flanking the arrival path, lake overlooks, lore spots, and sleeping god approaches
            // so blooms immediately unfurl right beside the warlock from the very first steps!
            (float x, float z, bool moonbloom, float scale)[] blooms =
            {
                // Foreground right beside Arrival Terrace & South Lake Path
                (-3.8f, -41.5f, true,  1.15f),
                (-5.2f, -40.2f, false, 1.05f),
                ( 4.1f, -41.0f, true,  1.08f),
                ( 5.4f, -39.4f, false, 1.12f),
                (-3.4f, -34.2f, false, 1.18f),
                ( 3.6f, -33.6f, true,  1.22f),
                (-4.8f, -26.5f, true,  1.10f),
                ( 4.5f, -25.8f, false, 1.16f),
                (-2.8f, -21.8f, false, 1.02f),
                ( 3.2f, -21.4f, true,  1.14f),

                // Flanking the Return Obsidian Portal Court
                (-5.6f, -53.2f, true,  1.18f),
                ( 5.8f, -53.0f, true,  1.12f),
                (-4.2f, -51.4f, false, 1.06f),
                ( 4.4f, -51.2f, false, 1.04f),

                // Framing Empty LoreStoneSpot_01 & West Shore Trail
                (-14.2f, -35.8f, true,  1.16f),
                ( -8.8f, -32.2f, false, 1.10f),
                (-18.5f, -28.0f, true,  1.08f),
                (-24.8f, -20.5f, false, 1.18f),
                (-31.2f, -11.4f, true,  1.22f),
                (-26.4f,  -6.2f, false, 1.10f),
                (-35.4f,   1.8f, true,  1.14f),
                (-36.2f,  11.5f, false, 1.20f),
                (-32.8f,  21.5f, true,  1.18f),
                (-26.5f,  28.2f, false, 1.14f),
                (-22.2f,  31.4f, true,  1.12f),

                // Framing East Shore Trail, Whispering Willow Bend & LoreStoneSpot_03
                ( 12.2f, -32.4f, false, 1.12f),
                ( 19.5f, -27.2f, true,  1.20f),
                ( 28.4f, -20.6f, false, 1.15f),
                ( 35.0f, -13.2f, true,  1.22f),
                ( 30.2f, -17.8f, false, 1.08f),
                ( 38.4f,  -4.8f, true,  1.12f),
                ( 37.5f,   7.5f, false, 1.18f),
                ( 35.8f,  17.6f, true,  1.16f),
                ( 29.8f,  26.5f, false, 1.14f),

                // High Northern Sanctuary Overlook & LoreStoneSpot_04 facing the Sovereign Sleeping God
                ( 20.4f,  38.2f, true,  1.24f),
                ( 13.4f,  41.2f, false, 1.15f),
                (  8.4f,  41.8f, true,  1.18f),
                (  2.6f,  42.2f, false, 1.12f),
                ( -4.2f,  41.4f, true,  1.20f),
                (-11.4f,  39.6f, false, 1.16f),
                (-17.8f,  35.4f, true,  1.14f),
            };

            for (int i = 0; i < blooms.Length; i++)
            {
                var fl = blooms[i];
                var prefab = fl.moonbloom ? prefabs.MoonbloomFlower : prefabs.DuskOrchidFlower;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                go.name = (fl.moonbloom ? "Moonbloom_" : "DuskOrchid_") + i;
                go.transform.position = GardenPalette.OnGround(fl.x, fl.z, -0.02f);
                go.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                go.transform.localScale = Vector3.one * fl.scale;
            }
        }

        // ---- 8. Drifting Glowing Pollen & Soft Dusk Light Shafts ----

        static void BuildDriftingPollenAndShafts(Transform root, GardenPrefabFactory.MaterialCatalog mats, GardenPrefabFactory.PrefabCatalog prefabs)
        {
            var vfx = new GameObject("GlowingPollenAndLightShafts").transform;
            vfx.SetParent(root, false);

            // 5 overlapping slow-drifting glowing pollen clouds across the entire garden & black lake
            (string name, Vector3 pos, Vector3 box, bool gold, float rate)[] clouds =
            {
                ("PollenCloud_ArrivalAndSouth", new Vector3(0f, 8.5f, -34f),  new Vector3(36f, 6.5f, 30f), true,  14f),
                ("PollenCloud_BlackLakeMist",   new Vector3(0f, 6.5f, 10f),   new Vector3(64f, 6.0f, 52f), false, 18f),
                ("PollenCloud_WestGrove",       new Vector3(-34f, 9.5f, 8f),  new Vector3(28f, 7.0f, 44f), true,  12f),
                ("PollenCloud_EastGrove",       new Vector3(34f, 9.5f, 6f),   new Vector3(28f, 7.0f, 44f), false, 12f),
                ("PollenCloud_NorthSanctuary",  new Vector3(0f, 12.5f, 46f),  new Vector3(48f, 8.0f, 28f), true,  15f),
            };

            for (int i = 0; i < clouds.Length; i++)
            {
                var c = clouds[i];
                var ps = CreateAmbientPollenVolume(vfx, c.name, c.pos, c.box, c.gold ? mats.PollenGold : mats.PollenTeal, c.rate, maxParticles: 140);
                var drift = ps.gameObject.AddComponent<GardenPollenDrift>();
                drift.driftRadiusX = 3.2f;
                drift.driftRadiusZ = 2.8f;
                drift.driftHeight = 0.65f;
                drift.speed = 0.12f + i * 0.02f;
                drift.phaseOffset = i * 1.3f;
            }

            // 6 delicate slanted dusk sunbeams drifting through the gnarled tree canopies
            Vector3[] shaftPos =
            {
                GardenPalette.OnGround(-12f, -34f, 0.2f),
                GardenPalette.OnGround( 18f, -22f, 0.2f),
                new Vector3(-16f, GardenPalette.WaterY + 0.1f, 18f),
                GardenPalette.OnGround( 32f,  12f, 0.2f),
                GardenPalette.OnGround( -6f,  42f, 0.2f),
                GardenPalette.OnGround( 14f,  38f, 0.2f),
            };

            Quaternion shaftAngle = Quaternion.Euler(26f, 54f, 14f);
            for (int i = 0; i < shaftPos.Length; i++)
            {
                var sGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.DuskLightShaft, vfx);
                sGo.name = "DuskLightShaft_" + i;
                sGo.transform.position = shaftPos[i];
                sGo.transform.rotation = shaftAngle;
                float w = 0.85f + (i % 3) * 0.22f;
                sGo.transform.localScale = new Vector3(w, 1.15f, w);
            }
        }

        static ParticleSystem CreateAmbientPollenVolume(Transform parent, string name, Vector3 localPos, Vector3 boxSize, Material mat, float rate, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 12.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.20f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            // All 3 axes share TwoConstants curve mode so Unity emits zero curve-mode warnings
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.26f, 0.34f);
            vel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.28f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.30f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.82f, 0.22f), new GradientAlphaKey(0.75f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f), new Keyframe(0.3f, 1f), new Keyframe(0.75f, 0.85f), new Keyframe(1f, 0.1f)));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        // ---- 9. Light Probes & Reflection Probe ----

        static void BuildProbes(Transform root)
        {
            var group = new GameObject("Probes").transform;
            group.SetParent(root, false);

            var lpgGo = new GameObject("GardenLightProbes");
            lpgGo.transform.SetParent(group, false);
            var lpg = lpgGo.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();
            for (float x = -64f; x <= 64f; x += 16f)
            {
                for (float z = -60f; z <= 64f; z += 16f)
                {
                    float gy = Mathf.Max(GardenPalette.WaterY + 0.5f, GardenPalette.TerrainHeight(x, z));
                    pts.Add(new Vector3(x, gy + 1.4f, z));
                    pts.Add(new Vector3(x, gy + 5.5f, z));
                }
            }
            lpg.probePositions = pts.ToArray();

            var rpGo = new GameObject("BlackLakeReflectionProbe");
            rpGo.transform.SetParent(group, false);
            rpGo.transform.position = new Vector3(0f, GardenPalette.WaterY + 4.0f, 10f);
            var rp = rpGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.size = new Vector3(180f, 70f, 180f);
            rp.resolution = 256;
            rp.boxProjection = false;
            rp.intensity = 1.0f;
        }

        // ---- Helpers & Build Settings Registration ----

        static GameObject CreateSolidMeshChild(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale, bool isStatic, bool convexCollider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = convexCollider;
            if (isStatic) SetStaticFlags(go, true);
            return go;
        }

        static void SetStaticFlags(GameObject go, bool contributeGI)
        {
            var solidFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;
            if (contributeGI) solidFlags |= StaticEditorFlags.ContributeGI;

            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                // Keep passable animated foliage / shafts non-lightmapped so they sample LightProbes cleanly & sway smoothly
                if (t.GetComponent<GardenPassable>() != null)
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0);
                    continue;
                }
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, solidFlags);
            }
        }

        public static void RegisterInBuildSettings()
        {
            var list = EditorBuildSettings.scenes.ToList();
            // Ensure Haven Isle is present at index 0 if it exists, and our Garden scene is enabled in the build list
            const string islandPath = "Assets/Elsewhere/Scenes/Island.unity";
            if (File.Exists(Path.GetFullPath(islandPath)) && !list.Any(s => s.path == islandPath))
                list.Insert(0, new EditorBuildSettingsScene(islandPath, true));

            int existing = list.FindIndex(s => s.path == ScenePath);
            if (existing >= 0)
            {
                list[existing].enabled = true;
            }
            else
            {
                list.Add(new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        static LightingSettings CreateOrUpdateLightingSettings()
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (ls == null)
            {
                ls = new LightingSettings { name = "GardenLightingSettings" };
                AssetDatabase.CreateAsset(ls, LightingSettingsPath);
            }
            ls.bakedGI = true;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 8f; // Mobile-light crisp 512-1024 lightmaps, fast GPU bake!
            ls.lightmapMaxSize = 1024;
            ls.directSampleCount = 16;
            ls.indirectSampleCount = 64;
            ls.environmentSampleCount = 64;
            ls.maxBounces = 2;
            ls.ao = true;
            ls.aoMaxDistance = 2.5f;
            ls.aoExponentDirect = 0.55f;
            ls.aoExponentIndirect = 1.0f;
            ls.mixedBakeMode = MixedLightingMode.Shadowmask;
            EditorUtility.SetDirty(ls);
            return ls;
        }
    }
}
#endif
