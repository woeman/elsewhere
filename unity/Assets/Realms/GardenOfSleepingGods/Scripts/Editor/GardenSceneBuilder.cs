#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Builds the complete, finished, explorable Unity scene:
    /// Assets/Realms/GardenOfSleepingGods/GardenOfSleepingGods.unity
    /// with zero blocky geometry, full MeshColliders on all solid surfaces, PortalArrival & PortalReturn,
    /// baked + mixed lighting, Light Probes, URP post-processing, volumetric fog/shafts, and drifting spores.
    /// </summary>
    public static class GardenSceneBuilder
    {
        public const string ScenePath = GardenPrefabFactory.RootPath + "/GardenOfSleepingGods.unity";

        const StaticEditorFlags StaticWorldFlags =
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic |
            StaticEditorFlags.BatchingStatic;

        [MenuItem("Elsewhere/Build Garden of Sleeping Gods Scene")]
        public static void BuildScene()
        {
            var assets = GardenPrefabFactory.BuildAllAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureRenderSettings(assets.SkyMat);

            var rootGo = new GameObject("GardenOfSleepingGods");
            var bootstrap = rootGo.AddComponent<GardenRealmBootstrap>();
            bootstrap.skyboxMaterial = assets.SkyMat;
            var motion = rootGo.AddComponent<GardenAmbientMotion>();

            // 1. Lighting & URP Global Volume
            BuildLightingAndVolume(rootGo.transform, assets, bootstrap, motion);

            // 2. Smooth Organic Valley Terrain (with carved winding paths & glowing pool basins)
            BuildTerrain(rootGo.transform, assets);

            // 3. Glowing Mirror-Lake, Fen, Tarn, Reed-Glass Pool + 6 Forest Spring Pools
            BuildGlowingPools(rootGo.transform, assets);

            // 4. PortalArrival & PortalReturn in Portal Glade (facing North toward Mirror-Lake & Aethelgard)
            BuildPortals(rootGo.transform, assets, bootstrap);

            // 5. The Four Colossal Walkable Sleeping Gods (half overgrown by roots, trees & glowing shelf fungi!)
            BuildSleepingGods(rootGo.transform, assets, motion);

            // 6. Vesperhaven Organic Hamlet & Warped Timber Pier
            BuildVesperhaven(rootGo.transform, assets, motion);

            // 7. Winding Pilgrim Paths (Smooth Stepping Stones, Harp-Root Arches & Lantern-Cap Guides)
            BuildWindingPathDetails(rootGo.transform, assets);

            // 8. Giant Bioluminescent Mushroom Forest, Ancient Gnarled Trees & Smooth River Boulders
            BuildMushroomForestAndGroves(rootGo.transform, assets);

            // 9. Volumetric Tyndall Light Shafts, Low-Lying Valley Mist & Drifting Psychedelic Spores
            BuildAtmosphereAndParticles(rootGo.transform, assets, motion);

            // 10. Light Probe Network covering every walkable path, glade, pool & sleeping god
            BuildLightProbes(rootGo.transform);

            // 11. Hero Main Camera framed at PortalArrival looking North down the glowing path to Aethelgard
            BuildHeroCamera(bootstrap);

            // 12. Configure mobile-friendly Progressive Lightmapper settings
            ConfigureLightmapping();

            // Ensure all prefab passable markers carry Elsewhere.Passable before running ColliderAudit
            foreach (var tag in rootGo.GetComponentsInChildren<GardenPassableTag>(true))
                tag.EnsurePassable();

            // Audit colliders right in Edit Mode
            int missing = ColliderAudit.Run(rootGo.transform);
            if (missing > 0)
                Debug.LogWarning($"GardenSceneBuilder: ColliderAudit flagged {missing} meshes without colliders!");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("GardenSceneBuilder: Built and saved " + ScenePath + $" (ColliderAudit missing={missing}).");
        }

        static void ConfigureRenderSettings(Material skyMat)
        {
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.20f, 0.38f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.16f, 0.18f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.09f, 0.08f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.082f, 0.072f, 0.135f, 1f); // Deep twilight indigo-plum mist
            RenderSettings.fogDensity = 0.0052f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.55f;
        }

        static void BuildLightingAndVolume(Transform parent, GardenAssetBundle assets, GardenRealmBootstrap boot, GardenAmbientMotion motion)
        {
            var group = NewGroup(parent, "LightingAndPost");

            // 1. Low Warm Raking Twilight Key Light from West-South-West (carves dramatic nose, eyelid & cheek relief on Aethelgard + warm gold on mushrooms!)
            var keyGo = new GameObject("TwilightKeyLight");
            keyGo.transform.SetParent(group, false);
            keyGo.transform.rotation = Quaternion.Euler(24f, 52f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = GardenPrefabFactory.Hex(0xF7BE7C);
            key.intensity = 2.05f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.78f;
            key.shadowBias = 0.04f;
            key.shadowNormalBias = 0.35f;
            key.lightmapBakeType = LightmapBakeType.Mixed;
            RenderSettings.sun = key;

            // 2. Cool Peacock-Teal Rim Fill from North-East (Baked only -> zero mobile runtime cost!)
            var rimGo = new GameObject("CoolRimFillLight_Baked");
            rimGo.transform.SetParent(group, false);
            rimGo.transform.rotation = Quaternion.Euler(30f, -130f, 0f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = GardenPrefabFactory.Hex(0x46B6B4);
            rim.intensity = 0.72f;
            rim.shadows = LightShadows.None;
            rim.lightmapBakeType = LightmapBakeType.Baked;

            // 3. Baked Bioluminescent Pool, Grove & Shrine Point Lights (ZERO mobile runtime cost!)
            (Vector3 pos, Color col, float range, float intensity)[] bakedPools =
            {
                // Aethelgard Tear-Waterfall Peacock-Emerald Pool & Brow Shrine (out over the lake so they illuminate water & mist!)
                (new Vector3(0f, 8f, 62f),      GardenPrefabFactory.Hex(0x38CCB8), 55f, 16f),
                (new Vector3(-16f, 8f, 64f),    GardenPrefabFactory.Hex(0x4AE0CC), 46f, 13f),
                (new Vector3(16f, 8f, 64f),     GardenPrefabFactory.Hex(0x4AE0CC), 46f, 13f),
                (new Vector3(-26f, 40f, 106f),  GardenPrefabFactory.Hex(0x52D8C8), 34f, 12f),
                // Aethelgard Open Palm Cloister & Finger Bridge
                (new Vector3(-48f, 25f, 46f),   GardenPrefabFactory.Hex(0xE84A76), 34f, 14f),
                (new Vector3(-28f, 32f, 76f),   GardenPrefabFactory.Hex(0x62D8C8), 32f, 10f),
                (new Vector3(-55f, 11f, 4f),    GardenPrefabFactory.Hex(0x9B5DE5), 32f, 10f),
                // Cernun-Vael Stag Spine & Amber Antler Glow
                (new Vector3(84f, 21f, 24f),    GardenPrefabFactory.Hex(0xF0A248), 42f, 15f),
                (new Vector3(72f, 34f, 28f),    GardenPrefabFactory.Hex(0xF5BE5E), 46f, 14f),
                (new Vector3(102f, 8f, -6f),    GardenPrefabFactory.Hex(0x40C8A8), 32f, 10f),
                // Ophaniel Western Indigo Fen & Alabaster Wings
                (new Vector3(-88f, 18f, -26f),  GardenPrefabFactory.Hex(0x8E68F0), 42f, 15f),
                (new Vector3(-72f, 9f, -34f),   GardenPrefabFactory.Hex(0x52C8E8), 34f, 11f),
                // Chelonia-Nyx Emerald Tarn & Shell Isles
                (new Vector3(74f, 12f, -80f),   GardenPrefabFactory.Hex(0x38D4A8), 44f, 14f),
                (new Vector3(54f, 6f, -66f),    GardenPrefabFactory.Hex(0x58E0C0), 30f, 10f),
                // Vesperhaven Hamlet & Lantern Pier
                (new Vector3(44f, 9f, -42f),    GardenPrefabFactory.Hex(0xF09B46), 34f, 13f),
                (new Vector3(36f, 6f, -18f),    GardenPrefabFactory.Hex(0xF2A852), 28f, 10f),
                // Portal Glade & Winding Path Mushroom Groves
                (new Vector3(-16f, 7f, -44f),   GardenPrefabFactory.Hex(0x9B5DE5), 30f, 12f),
                (new Vector3(16f, 7f, -40f),    GardenPrefabFactory.Hex(0x38CCB8), 30f, 12f),
                (new Vector3(-10f, 7f, -24f),   GardenPrefabFactory.Hex(0xE8A852), 28f, 10f),
                (new Vector3(4f, 6f, -14f),     GardenPrefabFactory.Hex(0x46D8C8), 32f, 10f),
                (new Vector3(-38f, 7f, -44f),   GardenPrefabFactory.Hex(0xA65EE8), 30f, 11f),
                (new Vector3(56f, 6f, -16f),    GardenPrefabFactory.Hex(0x42D4A0), 30f, 11f),
                (new Vector3(-32f, 6f, 6f),     GardenPrefabFactory.Hex(0x4ED8C4), 30f, 11f),
                (new Vector3(26f, 6f, -62f),    GardenPrefabFactory.Hex(0xB862E8), 28f, 10f)
            };

            for (int i = 0; i < bakedPools.Length; i++)
            {
                var bp = bakedPools[i];
                var lGo = new GameObject("BakedBioLight_" + i);
                lGo.transform.SetParent(group, false);
                lGo.transform.position = bp.pos;
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = bp.col;
                l.range = bp.range;
                l.intensity = bp.intensity;
                l.shadows = LightShadows.None;
                l.lightmapBakeType = LightmapBakeType.Baked;
            }

            // 4. One subtle Realtime non-shadowed Hero Grove Fill Light for dynamic rim on the Warlock near spawn
            var heroLightGo = new GameObject("HeroGroveAccentLight");
            heroLightGo.transform.SetParent(group, false);
            heroLightGo.transform.position = new Vector3(-2f, 6.2f, -44f);
            var hl = heroLightGo.AddComponent<Light>();
            hl.type = LightType.Point;
            hl.color = GardenPrefabFactory.Hex(0x64E0CC);
            hl.range = 24f;
            hl.intensity = 2.6f;
            hl.shadows = LightShadows.None;
            hl.lightmapBakeType = LightmapBakeType.Realtime;
            motion.pulsingLights.Add(hl);

            // 5. Global URP Post-Processing Volume
            var volGo = new GameObject("GlobalPostProcessVolume");
            volGo.transform.SetParent(group, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = assets.VolumeProfile;
            boot.globalVolume = vol;
        }

        // =========================================================================
        // 2. SMOOTH CONTINUOUS ORGANIC VALLEY TERRAIN
        // =========================================================================
        static void BuildTerrain(Transform parent, GardenAssetBundle assets)
        {
            const int segs = 120;
            const float size = 380f;
            var mb = new SmoothMeshBuilder();

            Color cWetSilt = GardenPrefabFactory.Hex(0x364A52);
            Color cPathSlate = GardenPrefabFactory.Hex(0x524A46);
            Color cForestLoam = GardenPrefabFactory.Hex(0x564A3E);
            Color cDeepMoss = GardenPrefabFactory.Hex(0x32573A);
            Color cGlowMoss = GardenPrefabFactory.Hex(0x285B52);
            Color cHighRock = GardenPrefabFactory.Hex(0x2A3046);

            int stride = segs + 1;
            for (int iz = 0; iz <= segs; iz++)
            {
                float vz = iz / (float)segs;
                float z = (vz - 0.5f) * size;
                for (int ix = 0; ix <= segs; ix++)
                {
                    float vx = ix / (float)segs;
                    float x = (vx - 0.5f) * size;
                    float y = GardenNoise.TerrainHeight(x, z);

                    Color vc;
                    if (y < 0.75f)
                    {
                        float shore = GardenNoise.SmoothStep(-1.4f, 0.75f, y);
                        vc = Color.Lerp(cWetSilt, cGlowMoss, shore * 0.85f);
                    }
                    else if (y > 16f)
                    {
                        float rockT = GardenNoise.SmoothStep(16f, 36f, y);
                        vc = Color.Lerp(cDeepMoss, cHighRock, rockT);
                    }
                    else
                    {
                        float mossNoise = GardenNoise.SmoothStep(-0.22f, 0.42f, GardenNoise.Fbm(x * 0.045f, z * 0.045f, 3));
                        vc = Color.Lerp(cForestLoam, cDeepMoss, mossNoise);

                        // Subtle bioluminescent turquoise moss near glowing spring pools
                        for (int sp = 0; sp < GardenNoise.SpringPools.Length; sp++)
                        {
                            var pool = GardenNoise.SpringPools[sp];
                            float ds = Vector2.Distance(new Vector2(x, z), new Vector2(pool.x, pool.y));
                            if (ds < pool.z * 1.65f)
                            {
                                float bt = 1f - GardenNoise.SmoothStep(pool.z * 0.8f, pool.z * 1.65f, ds);
                                vc = Color.Lerp(vc, cGlowMoss, bt * 0.72f);
                            }
                        }

                        // Winding Pilgrim Path damp slate-ochre surface blend
                        float pd = GardenNoise.PathProximity(x, z);
                        if (pd < 3.6f)
                        {
                            float pt = 1f - GardenNoise.SmoothStep(1.4f, 3.6f, pd);
                            vc = Color.Lerp(vc, cPathSlate, pt * 0.85f);
                        }
                    }

                    mb.AddVertex(new Vector3(x, y, z), new Vector2(vx, vz), vc);
                }
            }

            for (int iz = 0; iz < segs; iz++)
            {
                for (int ix = 0; ix < segs; ix++)
                {
                    int a = iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    mb.AddQuad(a, c, d, b);
                }
            }

            Mesh terrainMesh = GardenPrefabFactory.SaveMeshAsset(mb.ToMesh("Mesh_GardenTerrain", false, 1f), "Mesh_GardenTerrain");
            var go = CreateStaticSolid(parent, "GardenTerrain", terrainMesh, assets.TerrainMat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // =========================================================================
        // 3. GLOWING BIOLUMINESCENT MIRROR-LAKE & FOREST SPRING POOLS
        // =========================================================================
        static void BuildGlowingPools(Transform parent, GardenAssetBundle assets)
        {
            var group = NewGroup(parent, "GlowingPools");

            // Major interconnected water plane at y = 0.0 (covers Weeping Mirror-Lake, Reed-Glass Pool, Western Fen, Southern Tarn)
            Mesh mainLake = GardenPrefabFactory.SaveMeshAsset(BuildOrganicWaterSheetMesh(300f, 52), "Mesh_MainMirrorLake");
            var lakeGo = CreatePassableVisual(group, "WeepingMirrorLake_Water", mainLake, assets.GlowingPoolTealMat, "glowing mirror lake water");
            lakeGo.transform.position = new Vector3(0f, 0.0f, 0f);

            // 6 Glowing Forest Spring Pools nestled into meadows along the winding paths
            for (int i = 0; i < GardenNoise.SpringPools.Length; i++)
            {
                var sp = GardenNoise.SpringPools[i];
                float surfY = GardenNoise.SpringPoolSurfaceY(i);
                Mesh disc = GardenPrefabFactory.SaveMeshAsset(BuildOrganicPoolDiscMesh(sp.z * 1.15f, sp.w, i * 17 + 5), "Mesh_SpringPool_" + i);
                var mat = sp.w > 0.5f ? assets.GlowingPoolVioletMat : assets.GlowingPoolTealMat;
                var pGo = CreatePassableVisual(group, "GlowingSpringPool_" + i, disc, mat, "shallow glowing spring pool");
                pGo.transform.position = new Vector3(sp.x, surfY, sp.y);
            }
        }

        static Mesh BuildOrganicWaterSheetMesh(float size, int segs)
        {
            var mb = new SmoothMeshBuilder();
            int stride = segs + 1;
            for (int iz = 0; iz <= segs; iz++)
            {
                float vz = iz / (float)segs;
                float z = (vz - 0.5f) * size;
                for (int ix = 0; ix <= segs; ix++)
                {
                    float vx = ix / (float)segs;
                    float x = (vx - 0.5f) * size;
                    float th = GardenNoise.TerrainHeight(x, z);
                    // R = shallow shore glow factor (brightest where terrain approaches y=0!), G = violet tint in Western Fen
                    float shore = 1f - GardenNoise.SmoothStep(-2.2f, 0.1f, Mathf.Min(th, 0.1f));
                    shore = 1f - shore; // 1 near shore (th ~ 0), 0 in deep center (th ~ -2.5)
                    float fenViolet = 1f - GardenNoise.SmoothStep(24f, 58f, Vector2.Distance(new Vector2(x, z), new Vector2(-92f, -28f)));
                    mb.AddVertex(new Vector3(x, 0f, z), new Vector2(vx, vz), new Color(shore, fenViolet, 0f, 1f));
                }
            }
            for (int iz = 0; iz < segs; iz++)
            {
                for (int ix = 0; ix < segs; ix++)
                {
                    int a = iz * stride + ix;
                    mb.AddQuad(a, a + stride, a + stride + 1, a + 1);
                }
            }
            return mb.ToMesh("Mesh_MainMirrorLake", false);
        }

        static Mesh BuildOrganicPoolDiscMesh(float radius, float violetMix, int seed)
        {
            var mb = new SmoothMeshBuilder();
            const int rings = 4;
            const int segs = 24;
            int center = mb.AddVertex(Vector3.zero, new Vector2(0.5f, 0.5f), new Color(0.28f, violetMix, 0f, 0.94f));

            for (int r = 1; r <= rings; r++)
            {
                float t = r / (float)rings;
                for (int s = 0; s <= segs; s++)
                {
                    float ang = s / (float)segs * Mathf.PI * 2f;
                    float wobble = 1f + Mathf.Sin(ang * 3f + seed) * 0.11f + Mathf.Cos(ang * 5f - seed * 0.7f) * 0.06f;
                    float rr = radius * t * wobble;
                    float shore = GardenNoise.SmoothStep(0.25f, 0.95f, t);
                    float alpha = t < 0.85f ? 0.92f : Mathf.Lerp(0.92f, 0f, (t - 0.85f) / 0.15f);
                    mb.AddVertex(new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr),
                        new Vector2(0.5f + Mathf.Cos(ang) * 0.5f * t, 0.5f + Mathf.Sin(ang) * 0.5f * t),
                        new Color(shore, violetMix, 0f, alpha));
                }
            }

            int stride = segs + 1;
            for (int s = 0; s < segs; s++)
                mb.AddTri(center, center + 1 + s + 1, center + 1 + s);

            for (int r = 0; r < rings - 1; r++)
            {
                int rowA = center + 1 + r * stride;
                int rowB = rowA + stride;
                for (int s = 0; s < segs; s++)
                    mb.AddQuad(rowA + s, rowA + s + 1, rowB + s + 1, rowB + s);
            }
            return mb.ToMesh("Mesh_SpringPool", false);
        }

        // =========================================================================
        // 4. PORTAL ARRIVAL & PORTAL RETURN
        // =========================================================================
        static void BuildPortals(Transform parent, GardenAssetBundle assets, GardenRealmBootstrap boot)
        {
            // PortalArrival: frames the southern edge of Portal Glade (0, y, -58.5) so arriving Warlock steps out facing North (+Z) directly into the grand vista!
            float ax = 0f, az = -58.5f;
            float ay = GardenNoise.TerrainHeight(ax, az);
            var arrGo = (GameObject)PrefabUtility.InstantiatePrefab(assets.PortalArrivalPrefab, parent);
            arrGo.name = "PortalArrival";
            arrGo.transform.SetPositionAndRotation(new Vector3(ax, ay, az), Quaternion.Euler(0f, 0f, 0f));
            MarkStaticSafe(arrGo);
            boot.portalArrival = arrGo.transform;

            // PortalReturn: gleaming golden-emerald twin threshold angled squarely toward the arrival vista (-8.8, y, -40.5) so its swirling vortex shines immediately!
            float rx = -8.8f, rz = -40.5f;
            float ry = GardenNoise.TerrainHeight(rx, rz);
            var retGo = (GameObject)PrefabUtility.InstantiatePrefab(assets.PortalReturnPrefab, parent);
            retGo.name = "PortalReturn";
            retGo.transform.SetPositionAndRotation(new Vector3(rx, ry, rz), Quaternion.Euler(0f, 18f, 0f));
            MarkStaticSafe(retGo);
            boot.portalReturn = retGo.transform;
        }

        // =========================================================================
        // 5. THE FOUR COLOSSAL WALKABLE SLEEPING GODS
        // =========================================================================
        static void BuildSleepingGods(Transform parent, GardenAssetBundle assets, GardenAmbientMotion motion)
        {
            var group = NewGroup(parent, "SleepingGods");

            // --- GOD 1: AETHELGARD, THE WEEPING STONE TITAN ---
            var aethelRoot = NewGroup(group, "God_Aethelgard");

            Mesh aethelHead = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildAethelgardHead(), "Mesh_AethelgardHead");
            var headGo = CreateStaticSolid(aethelRoot, "Aethelgard_HeadAndShoulders", aethelHead, assets.GodWetStoneMat);
            headGo.transform.position = new Vector3(0f, 24.5f, 114f);
            headGo.transform.rotation = Quaternion.Euler(8f, 0f, 0f);

            Mesh aethelArm = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildAethelgardArmPalmAndFingers(), "Mesh_AethelgardArmPalmBridge");
            var armGo = CreateStaticSolid(aethelRoot, "Aethelgard_WalkableForearmPalmAndFingerBridge", aethelArm, assets.GodWetStoneMat);

            // Sync colliders so brow trees, shelf fungi, shrines & roots snap directly onto sculpted god stone with ZERO floating!
            Physics.SyncTransforms();

            // Ruined Gothic Cloister Arches nestled snugly inside Aethelgard's Open Palm (-48, 22.8, 46)
            Mesh cloisterMesh = GardenPrefabFactory.SaveMeshAsset(BuildPalmCloisterMesh(), "Mesh_PalmCloister");
            CreateStaticSolid(aethelRoot, "OpenPalm_RuinedCloister", cloisterMesh, assets.AlabasterStoneMat);

            // Glowing crimson-amber altar ember resting on the central cloister pedestal
            var palmAltar = CreatePassableVisual(aethelRoot, "OpenPalm_AltarEmber",
                AssetDatabase.LoadAssetAtPath<Mesh>(GardenPrefabFactory.MeshesPath + "/Mesh_RuneCore.asset"),
                assets.EmberAccentMat, "glowing cloister ember");
            palmAltar.transform.position = new Vector3(-48f, 24.6f, 46f);
            palmAltar.transform.localScale = Vector3.one * 1.45f;

            // Temple of Weeping Stone shrine perched cleanly on Aethelgard's walkable Western Shoulder/Brow Terrace
            Vector3 browShrinePos = SnapDownToGod(new Vector3(-24f, 46f, 104f), new Vector3(-24f, 35.8f, 104f));
            PlaceShrine(aethelRoot, "Shrine_WeepingStone", browShrinePos, 22f, assets, motion);

            // Misty Tear Waterfalls emerging directly below Aethelgard's closed stone eyelids and cascading cleanly in front of his cheeks into the Mirror-Lake!
            Mesh wfLeft = GardenPrefabFactory.SaveMeshAsset(BuildTearWaterfallMesh(-11.6f), "Mesh_TearWaterfall_L");
            Mesh wfRight = GardenPrefabFactory.SaveMeshAsset(BuildTearWaterfallMesh(11.6f), "Mesh_TearWaterfall_R");
            CreatePassableVisual(aethelRoot, "TearWaterfall_Left", wfLeft, assets.WaterfallMat, "weeping stone tear waterfall");
            CreatePassableVisual(aethelRoot, "TearWaterfall_Right", wfRight, assets.WaterfallMat, "weeping stone tear waterfall");

            // Ancient gnarled trees crowning Aethelgard's upper forehead & mossy shoulders (raycast-grounded flush into his crown!)
            Vector2[] browTreeXZ =
            {
                new Vector2(-15f, 114f), new Vector2(-3f, 116f), new Vector2(10f, 115f),
                new Vector2(21f, 112f), new Vector2(-29f, 112f), new Vector2(31f, 110f)
            };
            for (int i = 0; i < browTreeXZ.Length; i++)
            {
                Vector3 hitP = SnapDownToGod(new Vector3(browTreeXZ[i].x, 82f, browTreeXZ[i].y), new Vector3(browTreeXZ[i].x, 48f, browTreeXZ[i].y));
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(assets.GnarledTreePrefab, aethelRoot);
                tr.name = "Aethelgard_BrowTree_" + i;
                tr.transform.SetPositionAndRotation(hitP + Vector3.down * 1.1f, Quaternion.Euler(0f, i * 67f, (i % 2 == 0 ? 4f : -5f)));
                tr.transform.localScale = Vector3.one * (0.95f + (i % 3) * 0.24f);
                MarkStaticSafe(tr);
            }

            // --- GOD 2: CERNUN-VAEL, THE MOSSY STAG-LEVIATHAN ---
            var cernunRoot = NewGroup(group, "God_CernunVael");
            Mesh cernunBody = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildCernunVaelBody(), "Mesh_CernunVaelBody");
            CreateStaticSolid(cernunRoot, "CernunVael_WalkableSpine", cernunBody, assets.GodWetStoneMat);

            Mesh cernunAntlers = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildCernunVaelAntlers(out var lanternHangs), "Mesh_CernunVaelAntlers");
            CreateStaticSolid(cernunRoot, "CernunVael_BranchingAntlers", cernunAntlers, assets.AlabasterStoneMat);

            // Hanging corroded bronze lanterns dangling from Cernun-Vael's royal antlers
            Mesh chainLanternMesh = GardenPrefabFactory.SaveMeshAsset(BuildHangingLanternsMesh(lanternHangs), "Mesh_AntlerLanternCages");
            CreatePassableVisual(cernunRoot, "AntlerLantern_Chains", chainLanternMesh, assets.CorrodedBronzeMat, "high hanging antler lantern chains");
            Mesh emberCore = AssetDatabase.LoadAssetAtPath<Mesh>(GardenPrefabFactory.MeshesPath + "/Mesh_HutEmber.asset");
            for (int i = 0; i < lanternHangs.Length; i++)
            {
                float drop = 5.5f + (i % 3) * 2.2f;
                var eg = CreatePassableVisual(cernunRoot, "AntlerEmber_" + i, emberCore, assets.EmberAccentMat, "high glowing antler lantern ember");
                eg.transform.position = lanternHangs[i] + Vector3.down * drop;
                eg.transform.localScale = Vector3.one * 2.1f;
            }

            // --- GOD 3: OPHANIEL, THE SLEEPING ALABASTER SERAPH ---
            var ophanRoot = NewGroup(group, "God_Ophaniel");
            Mesh ophanMesh = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildOphanielSeraph(), "Mesh_OphanielSeraph");
            CreateStaticSolid(ophanRoot, "Ophaniel_HeadAndFeatheredWings", ophanMesh, assets.AlabasterStoneMat);

            // Majestic corroded bronze halo framing BEHIND Ophaniel's sleeping head (clear of walkable wing ramp!)
            Mesh haloMesh = GardenPrefabFactory.SaveMeshAsset(BuildTorusMeshStatic(15.2f, 0.58f, 36, 10, "Mesh_SeraphHalo"), "Mesh_SeraphHalo");
            var haloGo = CreateStaticSolid(ophanRoot, "Ophaniel_BronzeHalo", haloMesh, assets.CorrodedBronzeMat);
            haloGo.transform.SetPositionAndRotation(new Vector3(-99.5f, 15.8f, -23.5f), Quaternion.Euler(76f, 132f, 0f));

            // --- GOD 4: CHELONIA-NYX, THE SHELL-ISLE TURTLE GOD ---
            var turtleRoot = NewGroup(group, "God_CheloniaNyx");
            Mesh turtleMesh = GardenPrefabFactory.SaveMeshAsset(GardenGodSculptor.BuildCheloniaNyxShells(), "Mesh_CheloniaNyxShells");
            CreateStaticSolid(turtleRoot, "CheloniaNyx_ShellArchipelago", turtleMesh, assets.GodWetStoneMat);

            // Sync all 4 god colliders before snapping shrines, shelf fungi, roots & shell bonsai trees!
            Physics.SyncTransforms();

            Vector3 cernunShrinePos = SnapDownToGod(new Vector3(76f, 32f, 28f), new Vector3(76f, 18.8f, 28f));
            PlaceShrine(cernunRoot, "Shrine_AntlerCrown", cernunShrinePos, -55f, assets, motion);

            Vector3 ophanShrinePos = SnapDownToGod(new Vector3(-87f, 26f, -38.5f), new Vector3(-87f, 14.0f, -38.5f));
            PlaceShrine(ophanRoot, "Shrine_SeraphWing", ophanShrinePos, 54f, assets, motion);

            // Overgrowing curved roots hugging Aethelgard's arm, brow/temples, Cernun-Vael & Ophaniel!
            Mesh godRoots = GardenPrefabFactory.SaveMeshAsset(BuildGodOvergrowthRootsMesh(), "Mesh_GodOvergrowthRoots");
            CreateStaticSolid(group, "SleepingGods_OvergrowthRoots", godRoots, assets.BarkMat);

            // Bioluminescent shelf fungi snapped cleanly onto god flanks via Physics.Raycast (ZERO floating discs!)
            (Vector3 from, Vector3 dir, float s)[] shelfProbes =
            {
                (new Vector3(-68f, 9.5f, 4f),   Vector3.right,  2.8f),
                (new Vector3(-38f, 15.0f, 20f), Vector3.left,   3.0f),
                (new Vector3(-28f, 24.0f, 58f), Vector3.left,   2.4f),
                (new Vector3(-40f, 29.0f, 78f), Vector3.right,  2.6f),
                (new Vector3(-44f, 24.0f, 92f), new Vector3(0.85f, 0f, 0.52f).normalized, 4.0f),
                (new Vector3(44f, 26.0f, 92f),  new Vector3(-0.85f, 0f, 0.52f).normalized, 4.2f),
                (new Vector3(106f, 11.5f, 14f), Vector3.left,   2.8f),
                (new Vector3(82f, 12.5f, -4f),  Vector3.forward, 2.6f),
                (new Vector3(-76f, 9.5f, -54f), Vector3.forward, 2.5f),
                (new Vector3(72f, 5.5f, -60f),  Vector3.back,   2.4f)
            };
            for (int i = 0; i < shelfProbes.Length; i++)
            {
                if (Physics.Raycast(shelfProbes[i].from, shelfProbes[i].dir, out var hit, 40f))
                {
                    var sh = (GameObject)PrefabUtility.InstantiatePrefab(assets.BracketPrefab, group);
                    sh.name = "GodOvergrowth_ShelfFungus_" + i;
                    Vector3 horizN = new Vector3(hit.normal.x, 0f, hit.normal.z);
                    if (horizN.sqrMagnitude < 0.01f) horizN = -shelfProbes[i].dir;
                    Quaternion rot = Quaternion.LookRotation(horizN.normalized, Vector3.up);
                    sh.transform.SetPositionAndRotation(hit.point - horizN.normalized * (0.45f * shelfProbes[i].s), rot);
                    sh.transform.localScale = Vector3.one * shelfProbes[i].s;
                    var mr = sh.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = assets.MushroomCapMats[i % assets.MushroomCapMats.Length];
                    MarkStaticSafe(sh);
                }
            }

            // Bonsai gnarled ancient trees & jewel mushrooms raycast-grounded onto Chelonia-Nyx's mossy shell islands!
            for (int i = 0; i < GardenGodSculptor.TurtleShellIsles.Length; i++)
            {
                var ti = GardenGodSculptor.TurtleShellIsles[i];
                Vector3 treeP = SnapDownToGod(new Vector3(ti.x + 2.2f, 24f, ti.y + 1.5f), new Vector3(ti.x + 2.2f, ti.w - 0.5f, ti.y + 1.5f));
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(assets.GnarledTreePrefab, turtleRoot);
                tr.name = "Chelonia_ShellTree_" + i;
                tr.transform.SetPositionAndRotation(treeP + Vector3.down * 0.45f, Quaternion.Euler(0f, i * 82f, 0f));
                tr.transform.localScale = Vector3.one * (i == 0 ? 0.92f : 0.65f);
                MarkStaticSafe(tr);

                Vector3 mushP = SnapDownToGod(new Vector3(ti.x - 2.6f, 24f, ti.y - 1.8f), new Vector3(ti.x - 2.6f, ti.w - 0.8f, ti.y - 1.8f));
                var mp = (GameObject)PrefabUtility.InstantiatePrefab(assets.ParasolPrefabs[i % assets.ParasolPrefabs.Length], turtleRoot);
                mp.name = "Chelonia_ShellMushroom_" + i;
                mp.transform.SetPositionAndRotation(mushP + Vector3.down * 0.35f, Quaternion.Euler(0f, i * 115f, 0f));
                mp.transform.localScale = new Vector3((i == 0 ? 3.5f : 2.5f), (i == 0 ? 7.5f : 5.2f), (i == 0 ? 3.5f : 2.5f));
                MarkStaticSafe(mp);
            }
        }

        static Vector3 SnapDownToGod(Vector3 probeOrigin, Vector3 fallback)
        {
            if (Physics.Raycast(probeOrigin, Vector3.down, out var hit, 95f))
                return hit.point;
            return fallback;
        }

        static void PlaceShrine(Transform parent, string name, Vector3 pos, float yawDeg, GardenAssetBundle assets, GardenAmbientMotion motion)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.GothicShrinePrefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yawDeg, 0f));

            // Mark stone part static, wire spinning astrolabe rings into GardenAmbientMotion
            var stone = go.transform.Find("ShrineStone");
            if (stone != null) GameObjectUtility.SetStaticEditorFlags(stone.gameObject, StaticWorldFlags);

            var astro = go.transform.Find("Astrolabe");
            if (astro != null)
            {
                motion.shrines.Add(new GardenAmbientMotion.ShrineSpinner
                {
                    outerRing = astro.Find("OuterRing"),
                    innerRing = astro.Find("InnerRing"),
                    core = astro.Find("RuneCore"),
                    speed = 18f
                });
            }
        }

        static Mesh BuildPalmCloisterMesh()
        {
            var mb = new SmoothMeshBuilder();
            Color st = new Color(0.80f, 0.80f, 0.84f);
            Color ms = new Color(0.24f, 0.42f, 0.27f);

            // Recessed mossy circular stepped stone sanctuary floor & central altar pedestal
            Vector2[] floorPlinth =
            {
                new Vector2(0f,   21.2f),
                new Vector2(7.8f, 21.2f),
                new Vector2(7.4f, 22.3f),
                new Vector2(6.5f, 22.55f),
                new Vector2(0f,   22.6f)
            };
            mb.AddLathe(new Vector3(-48f, 0f, 46f), floorPlinth, 24, (v, a) => 1f + Mathf.Sin(a * 6f) * 0.03f,
                (v, a) => Color.Lerp(ms, st, GardenNoise.SmoothStep(0.15f, 0.8f, v)), 3f, 2f, false);

            Vector2[] altarPed =
            {
                new Vector2(0f,   22.4f),
                new Vector2(1.5f, 22.4f),
                new Vector2(1.1f, 23.1f),
                new Vector2(1.35f, 23.6f),
                new Vector2(0.95f, 23.8f),
                new Vector2(0f,   23.8f)
            };
            mb.AddLathe(new Vector3(-48f, 0f, 46f), altarPed, 16, null, (v, a) => Color.Lerp(ms, st, v), 2f, 2f, false);

            // Monumental ancient stone Gothic cloister colonnade (thick weathered stone ribs + buttressed column bases!)
            for (int i = -1; i <= 1; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = new Vector3(-48f + s * 6.0f, 21.8f, 46f + i * 5.2f);
                    mb.AddGothicArch(p, 90f, 4.8f, 7.8f - Mathf.Abs(i) * 0.65f, 0.54f, st, ms);
                    // Carved organic buttress stone plinths anchoring the colonnade legs into the palm
                    mb.AddDisplacedSphere(p + new Vector3(0f, 0.6f, -2.4f), new Vector3(0.95f, 0.85f, 0.95f), 8, 6, null, u => Color.Lerp(ms, st, u.y * 0.5f + 0.5f), Mathf.PI, 1f);
                    mb.AddDisplacedSphere(p + new Vector3(0f, 0.6f,  2.4f), new Vector3(0.95f, 0.85f, 0.95f), 8, 6, null, u => Color.Lerp(ms, st, u.y * 0.5f + 0.5f), Mathf.PI, 1f);
                }
            }
            return mb.ToMesh("Mesh_PalmCloister", true);
        }

        static Mesh BuildTearWaterfallMesh(float xOff)
        {
            var mb = new SmoothMeshBuilder();
            // Raycast directly against Aethelgard's actual face at eyelid & cheek heights so tear cascades pour cleanly outside his cheeks all the way to the Mirror-Lake!
            float zEye = 80.0f;
            if (Physics.Raycast(new Vector3(xOff, 32.0f, 40f), Vector3.forward, out var hitEye, 70f))
                zEye = hitEye.point.z - 0.35f;
            float zCheek = zEye - 4.5f;
            if (Physics.Raycast(new Vector3(xOff * 1.03f, 22.5f, 40f), Vector3.forward, out var hitCheek, 70f))
                zCheek = Mathf.Min(zCheek, hitCheek.point.z - 1.45f);
            float zLower = zCheek - 3.6f;
            float zSplash = zLower - 2.8f;

            Vector3[] pts =
            {
                new Vector3(xOff,         32.0f, zEye),
                new Vector3(xOff * 1.03f, 22.5f, zCheek),
                new Vector3(xOff * 1.06f, 11.0f, zLower),
                new Vector3(xOff * 1.08f, -0.8f, zSplash)
            };
            // uvScaleV = 1.0f so GardenWaterfall.shader endFade (0..1) keeps the waterfall flowing ALL the way down into the Mirror-Lake!
            mb.AddSplineTube(pts, t => Mathf.Lerp(0.88f, 2.45f, t), 24, 12, (t, a) => Color.white, 1f, 1.0f, false);
            return mb.ToMesh("Mesh_TearWaterfall", false);
        }

        static Mesh BuildGodOvergrowthRootsMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[][] rootSplines =
            {
                // Thick sinuous mossy roots gripping Aethelgard's forearm & wrist
                new[] { new Vector3(-66f, 0.5f, -12f), new Vector3(-58f, 6.2f, -4f), new Vector3(-52f, 9.6f, 8f), new Vector3(-46f, 1.5f, 12f) },
                new[] { new Vector3(-58f, 9f, 18f), new Vector3(-50f, 16.5f, 24f), new Vector3(-45f, 19.5f, 32f), new Vector3(-40f, 8f, 34f) },
                // Thick sinuous ancient roots hugging Aethelgard's mossy temples & crown organically (never straight poles!)
                new[] { new Vector3(-34f, 6f, 114f), new Vector3(-30f, 22f, 108f), new Vector3(-25f, 38f, 103f), new Vector3(-16f, 49f, 104f), new Vector3(-6f, 54f, 109f) },
                new[] { new Vector3(34f, 6f, 114f),  new Vector3(30f, 22f, 108f),  new Vector3(25f, 38f, 103f),  new Vector3(16f, 49f, 104f),  new Vector3(6f, 54f, 109f) },
                // Roots anchoring Cernun-Vael's ribs to the shore
                new[] { new Vector3(106f, 0.2f, -8f), new Vector3(98f, 8.2f, 2f), new Vector3(90f, 12.2f, 12f), new Vector3(84f, 2.5f, 14f) },
                // Roots twining up Ophaniel's lower wing ramp
                new[] { new Vector3(-62f, 0.2f, -42f), new Vector3(-70f, 6.0f, -41f), new Vector3(-78f, 10.0f, -40f), new Vector3(-84f, 4.0f, -34f) }
            };
            for (int i = 0; i < rootSplines.Length; i++)
            {
                mb.AddSplineTube(rootSplines[i], t => Mathf.Lerp(1.05f, 0.42f, Mathf.Abs(t - 0.5f) * 1.4f),
                    18, 9, (t, a) => Color.Lerp(new Color(0.45f, 0.62f, 0.44f), new Color(0.76f, 0.68f, 0.58f), 0.5f + 0.5f * Mathf.Sin(a)), 1.5f, 6f, true);
            }
            return mb.ToMesh("Mesh_GodOvergrowthRoots", true);
        }

        static Mesh BuildHangingLanternsMesh(Vector3[] anchors)
        {
            var mb = new SmoothMeshBuilder();
            for (int i = 0; i < anchors.Length; i++)
            {
                float drop = 5.5f + (i % 3) * 2.2f;
                Vector3 top = anchors[i];
                Vector3 bot = top + Vector3.down * drop;
                mb.AddSplineTube(new[] { top, Vector3.Lerp(top, bot, 0.5f), bot }, t => 0.08f, 6, 5, (t, a) => Color.white, 1f, 3f, false);
                mb.AddTorus(bot, Quaternion.identity, 0.55f, 0.07f, 10, 5, Color.white);
                mb.AddTorus(bot, Quaternion.Euler(90f, 0f, 0f), 0.55f, 0.07f, 10, 5, Color.white);
            }
            return mb.ToMesh("Mesh_AntlerLanternCages", false);
        }

        static Mesh BuildTorusMeshStatic(float majorR, float minorR, int majSegs, int minSegs, string name)
        {
            var mb = new SmoothMeshBuilder();
            mb.AddTorus(Vector3.zero, Quaternion.identity, majorR, minorR, majSegs, minSegs, Color.white);
            return mb.ToMesh(name, true);
        }

        // =========================================================================
        // 6. VESPERHAVEN ORGANIC HAMLET & WARPED TIMBER PIER
        // =========================================================================
        static void BuildVesperhaven(Transform parent, GardenAssetBundle assets, GardenAmbientMotion motion)
        {
            var group = NewGroup(parent, "Vesperhaven");

            (float x, float z, float s, float yaw)[] huts =
            {
                (40f, -48f, 1.02f, -35f),
                (52f, -45f, 1.12f, -72f),
                (48f, -34f, 0.94f, -110f),
                (34f, -42f, 0.90f, 22f)
            };
            for (int i = 0; i < huts.Length; i++)
            {
                float hy = GardenNoise.TerrainHeight(huts[i].x, huts[i].z) - 0.15f;
                var h = (GameObject)PrefabUtility.InstantiatePrefab(assets.VesperHutPrefab, group);
                h.name = "Vesperhaven_Hut_" + i;
                h.transform.SetPositionAndRotation(new Vector3(huts[i].x, hy, huts[i].z), Quaternion.Euler(0f, huts[i].yaw, 0f));
                h.transform.localScale = Vector3.one * huts[i].s;
                MarkStaticSafe(h);
            }

            // Central Thurible Gothic Arch + Swinging Bronze Censer
            float ty = GardenNoise.TerrainHeight(44f, -41f);
            var thurible = new SmoothMeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f;
                float r = ang * Mathf.Deg2Rad;
                thurible.AddGothicArch(new Vector3(44f + Mathf.Sin(r) * 1.6f, ty - 0.1f, -41f + Mathf.Cos(r) * 1.6f),
                    ang, 3.2f, 6.2f, 0.24f, new Color(0.80f, 0.80f, 0.84f), new Color(0.28f, 0.44f, 0.30f));
            }
            Mesh thuribleMesh = GardenPrefabFactory.SaveMeshAsset(thurible.ToMesh("Mesh_VesperThuribleArch", true), "Mesh_VesperThuribleArch");
            CreateStaticSolid(group, "Vesperhaven_ThuribleArch", thuribleMesh, assets.GodWetStoneMat);

            // Swinging Bronze Censer hanging inside the thurible arch
            var censerPivot = new GameObject("SwingingCenserPivot");
            censerPivot.transform.SetParent(group, false);
            censerPivot.transform.position = new Vector3(44f, ty + 5.8f, -41f);
            var cMb = new SmoothMeshBuilder();
            cMb.AddSplineTube(new[] { Vector3.zero, new Vector3(0f, -1.5f, 0f), new Vector3(0f, -2.8f, 0f) }, t => 0.045f, 6, 6, (t, a) => Color.white, 1f, 3f, false);
            cMb.AddDisplacedSphere(new Vector3(0f, -3.0f, 0f), new Vector3(0.42f, 0.32f, 0.42f), 10, 8, null, u => Color.white, Mathf.PI, 1f);
            Mesh censerMesh = GardenPrefabFactory.SaveMeshAsset(cMb.ToMesh("Mesh_VesperCenser", false), "Mesh_VesperCenser");
            CreatePassableVisual(censerPivot.transform, "CenserBowl", censerMesh, assets.CorrodedBronzeMat, "swinging bronze censer");
            var cEmber = CreatePassableVisual(censerPivot.transform, "CenserEmber",
                AssetDatabase.LoadAssetAtPath<Mesh>(GardenPrefabFactory.MeshesPath + "/Mesh_HutEmber.asset"),
                assets.EmberAccentMat, "glowing censer ember");
            cEmber.transform.localPosition = new Vector3(0f, -3.0f, 0f);
            motion.censers.Add(new GardenAmbientMotion.SwingingCenser { pivot = censerPivot.transform, maxAngle = 14f, speed = 0.85f, phase = 0.4f });

            // Organic Warped Timber Pier extending from (34, 1.4, -30) out over the Mirror-Lake to (24, 1.4, -10)
            Mesh pierMesh = GardenPrefabFactory.SaveMeshAsset(BuildWarpedTimberPierMesh(), "Mesh_VesperhavenPier");
            CreateStaticSolid(group, "Vesperhaven_TimberPier", pierMesh, assets.RottingWoodMat);

            // Pier lantern embers
            Mesh embMesh = AssetDatabase.LoadAssetAtPath<Mesh>(GardenPrefabFactory.MeshesPath + "/Mesh_HutEmber.asset");
            Vector3[] postLights = { new Vector3(31.5f, 3.1f, -24f), new Vector3(26.5f, 3.1f, -14f), new Vector3(22.2f, 3.1f, -10.2f) };
            for (int i = 0; i < postLights.Length; i++)
            {
                var eg = CreatePassableVisual(group, "PierLanternEmber_" + i, embMesh, assets.EmberAccentMat, "glowing pier lantern ember");
                eg.transform.position = postLights[i];
                eg.transform.localScale = Vector3.one * 1.05f;
            }
        }

        static Mesh BuildWarpedTimberPierMesh()
        {
            var mb = new SmoothMeshBuilder();
            var rng = new System.Random(773);
            Vector3 start = new Vector3(35f, 1.6f, -31f);
            Vector3 end = new Vector3(23f, 1.4f, -10f);
            Vector3 dir = (end - start).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            // Organic rounded log planks (smooth flattened cylinders — zero boxy rectangular boards!)
            for (int i = 0; i <= 18; i++)
            {
                float t = i / 18f;
                Vector3 c = Vector3.Lerp(start, end, t);
                float halfW = 2.4f + ((float)rng.NextDouble() - 0.5f) * 0.35f;
                float yWob = ((float)rng.NextDouble() - 0.5f) * 0.06f;
                Vector3 a = c - right * halfW + Vector3.up * yWob;
                Vector3 b = c + right * halfW - Vector3.up * yWob;
                mb.AddSplineTube(new[] { a, c + Vector3.up * (yWob * 0.3f), b }, u => 0.42f, 4, 8,
                    (u, an) => Color.Lerp(new Color(0.55f, 0.62f, 0.52f), new Color(0.84f, 0.78f, 0.72f), 0.5f + 0.5f * Mathf.Sin(an)),
                    1f, 2f, true,
                    (u, an, off) => new Vector3(off.x, off.y * 0.32f, off.z));
            }
            // Leaning weathered log pilings along both edges
            for (int i = 2; i <= 18; i += 4)
            {
                float t = i / 18f;
                Vector3 c = Vector3.Lerp(start, end, t);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 pBase = c + right * (s * 2.25f) + Vector3.down * 3.0f;
                    Vector3 pTop = c + right * (s * 2.32f) + Vector3.up * 1.65f;
                    mb.AddSplineTube(new[] { pBase, Vector3.Lerp(pBase, pTop, 0.5f), pTop }, u => Mathf.Lerp(0.24f, 0.17f, u), 5, 8, (u, an) => new Color(0.75f, 0.70f, 0.62f), 1f, 3f, true);
                }
            }
            return mb.ToMesh("Mesh_VesperhavenPier", true);
        }

        // =========================================================================
        // 7. WINDING PILGRIM PATH DETAILS (STEPPING STONES, ROOT ARCHES & LANTERN CAPS)
        // =========================================================================
        static void BuildWindingPathDetails(Transform parent, GardenAssetBundle assets)
        {
            var group = NewGroup(parent, "WindingPaths");
            var rng = new System.Random(2026);
            var stoneMb = new SmoothMeshBuilder();

            int lanternIdx = 0;
            int archIdx = 0;

            for (int p = 0; p < GardenNoise.WindingPaths.Length; p++)
            {
                var path = GardenNoise.WindingPaths[p];
                for (int k = 0; k < path.Length - 1; k++)
                {
                    Vector2 a = path[k], b = path[k + 1];
                    float segLen = Vector2.Distance(a, b);
                    Vector2 dir = (b - a).normalized;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    int steps = Mathf.Max(2, Mathf.RoundToInt(segLen / 3.2f));

                    for (int s = 0; s < steps; s++)
                    {
                        float t = (s + 0.5f) / steps;
                        Vector2 pt = Vector2.Lerp(a, b, t) + perp * (((float)rng.NextDouble() - 0.5f) * 1.1f);
                        float y = GardenNoise.TerrainHeight(pt.x, pt.y);
                        if (y < 0.8f) continue;

                        // Smooth organic rounded mossy stepping stone embedded flush in the path
                        float rx = 0.75f + (float)rng.NextDouble() * 0.55f;
                        float rz = 0.65f + (float)rng.NextDouble() * 0.45f;
                        stoneMb.AddDisplacedSphere(
                            new Vector3(pt.x, y - 0.08f, pt.y),
                            new Vector3(rx, 0.24f, rz),
                            8, 6,
                            loc => loc * (1f + GardenNoise.Fbm(loc.x + pt.x, loc.z + pt.y, 2) * 0.14f),
                            u => Color.Lerp(new Color(0.55f, 0.60f, 0.58f), new Color(0.32f, 0.48f, 0.34f), GardenNoise.SmoothStep(0.3f, 0.9f, u.y) * 0.35f),
                            Mathf.PI, 1f);

                        // Glowing Lantern-Cap guide mushroom flanking every 3rd stepping stone!
                        if ((s + k) % 3 == 0)
                        {
                            float side = ((lanternIdx % 2) == 0 ? 1f : -1f);
                            Vector2 lp = pt + perp * (side * (2.6f + (float)rng.NextDouble() * 1.6f));
                            float ly = GardenNoise.TerrainHeight(lp.x, lp.y);
                            if (ly > 1.2f && Vector2.Distance(lp, new Vector2(0f, -56f)) > 5.5f && Vector2.Distance(lp, new Vector2(-8.2f, -42.5f)) > 5.0f)
                            {
                                var lc = (GameObject)PrefabUtility.InstantiatePrefab(assets.LanternCapPrefab, group);
                                lc.name = "PathLanternCap_" + lanternIdx++;
                                lc.transform.SetPositionAndRotation(new Vector3(lp.x, ly - 0.06f, lp.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                                lc.transform.localScale = Vector3.one * (1.5f + (float)rng.NextDouble() * 1.3f);
                                MarkStaticSafe(lc);
                            }
                        }
                    }

                    // Place dramatic Harp-Root Arches spanning the winding paths at key scenic thresholds!
                    if (k % 2 == 0 && segLen > 10f)
                    {
                        Vector2 mid = Vector2.Lerp(a, b, 0.5f);
                        float my = GardenNoise.TerrainHeight(mid.x, mid.y);
                        if (my > 1.4f && Vector2.Distance(mid, new Vector2(0f, -56f)) > 9f)
                        {
                            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                            var arch = (GameObject)PrefabUtility.InstantiatePrefab(assets.HarpRootPrefab, group);
                            arch.name = "HarpRootArch_" + archIdx++;
                            arch.transform.SetPositionAndRotation(new Vector3(mid.x, my - 0.1f, mid.y), Quaternion.Euler(0f, yaw, 0f));
                            arch.transform.localScale = Vector3.one * (1.15f + (float)rng.NextDouble() * 0.45f);
                            MarkStaticSafe(arch);
                        }
                    }
                }
            }

            Mesh stepMesh = GardenPrefabFactory.SaveMeshAsset(stoneMb.ToMesh("Mesh_PathSteppingStones", true), "Mesh_PathSteppingStones");
            CreateStaticSolid(group, "PilgrimPath_SteppingStones", stepMesh, assets.GodWetStoneMat);
        }

        // =========================================================================
        // 8. GIANT BIOLUMINESCENT MUSHROOM FOREST, ANCIENT TREES & BOULDERS
        // =========================================================================
        static void BuildMushroomForestAndGroves(Transform parent, GardenAssetBundle assets)
        {
            var mushGroup = NewGroup(parent, "BioluminescentMushroomForest");
            var treeGroup = NewGroup(parent, "AncientGnarledForest");
            var rockGroup = NewGroup(parent, "MossyRiverBoulders");

            var rng = new System.Random(552109);

            // Clear sightline & landmark clearance helper (generous vistas around every sleeping god!)
            bool IsClearForFoliage(float x, float z, float pad)
            {
                if (GardenNoise.PathProximity(x, z) < 3.8f + pad) return false;
                // Wide grand cathedral sightline from Portal Glade (0,-58) straight North across Mirror-Lake to Aethelgard!
                if (Mathf.Abs(x) < 13.5f + pad && z > -64f && z < 84f) return false;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -58.5f)) < 11f + pad) return false;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-8.2f, -42.5f)) < 9.0f + pad) return false;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(44f, -42f)) < 19f + pad) return false;  // Vesperhaven
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, 114f)) < 54f + pad) return false;   // Aethelgard head
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-49f, 44f)) < 28f + pad) return false;  // Aethelgard palm
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-54f, 6f)) < 18f + pad) return false;   // Aethelgard forearm
                if (Vector2.Distance(new Vector2(x, z), new Vector2(82f, 18f)) < 42f + pad) return false;   // Cernun-Vael vista & approach
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-88f, -28f)) < 38f + pad) return false; // Ophaniel vista
                if (Vector2.Distance(new Vector2(x, z), new Vector2(74f, -80f)) < 36f + pad) return false;  // Chelonia-Nyx vista
                return true;
            }

            // A. Hero Framing Cathedral Giant Mushrooms flanking Portal Glade & Mirror-Lake Overlook!
            (float x, float z, float h, int colorIdx)[] heroMushrooms =
            {
                (-16.5f, -44f, 16.5f, 0), (15.5f, -46f, 17.5f, 1),
                (-19.5f, -28f, 20.5f, 2), (18.5f, -30f, 19.0f, 3),
                (-24.0f, -56f, 18.0f, 4), (22.5f, -56f, 16.5f, 0),
                (-18.5f, -10f, 22.0f, 1), (21.5f, -12f, 21.0f, 2),
                (-31.0f, -6f,  24.0f, 0), (32.0f, -4f,  23.0f, 4),
                (-19.0f, -68f, 15.0f, 3), (12.5f, -66f, 14.5f, 1)
            };
            for (int i = 0; i < heroMushrooms.Length; i++)
            {
                var hm = heroMushrooms[i];
                float y = GardenNoise.TerrainHeight(hm.x, hm.z);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.ParasolPrefabs[hm.colorIdx], mushGroup);
                go.name = "HeroCathedralMushroom_" + i;
                go.transform.SetPositionAndRotation(new Vector3(hm.x, y - 0.35f, hm.z), Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 7f, (float)rng.NextDouble() * 360f, (float)(rng.NextDouble() - 0.5) * 7f));
                go.transform.localScale = new Vector3(hm.h * 0.44f, hm.h, hm.h * 0.44f);
                MarkStaticSafe(go);
            }

            // B. 76 Towering Wild Cathedral Parasol Mushrooms across the entire valley
            int placedParasols = 0;
            for (int tries = 0; tries < 520 && placedParasols < 76; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 16f + Mathf.Pow((float)rng.NextDouble(), 0.78f) * 124f;
                float mx = Mathf.Cos(ang) * rad;
                float mz = Mathf.Sin(ang) * rad - 8f;
                if (!IsClearForFoliage(mx, mz, 2.2f)) continue;
                float my = GardenNoise.TerrainHeight(mx, mz);
                if (my < 1.1f || my > 17f) continue;

                float h = 7.5f + Mathf.Pow((float)rng.NextDouble(), 1.25f) * 16.5f;
                float rScale = h * (0.44f + (float)rng.NextDouble() * 0.22f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.ParasolPrefabs[placedParasols % assets.ParasolPrefabs.Length], mushGroup);
                go.name = "GiantParasol_" + placedParasols;
                go.transform.SetPositionAndRotation(
                    new Vector3(mx, my - 0.3f, mz),
                    Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 9f, (float)rng.NextDouble() * 360f, (float)(rng.NextDouble() - 0.5) * 9f));
                go.transform.localScale = new Vector3(rScale, h, rScale * (0.92f + (float)rng.NextDouble() * 0.16f));
                MarkStaticSafe(go);
                placedParasols++;
            }

            // C. 44 Weeping Ink-Cap Bell Mushrooms
            int placedInks = 0;
            for (int tries = 0; tries < 320 && placedInks < 44; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 11f + (float)rng.NextDouble() * 110f;
                float mx = Mathf.Cos(ang) * rad;
                float mz = Mathf.Sin(ang) * rad - 12f;
                if (!IsClearForFoliage(mx, mz, 0.8f)) continue;
                float my = GardenNoise.TerrainHeight(mx, mz);
                if (my < 1.0f || my > 16f) continue;

                float sc = 4.0f + (float)rng.NextDouble() * 7.5f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.InkCapPrefab, mushGroup);
                go.name = "InkCapBell_" + placedInks;
                go.transform.SetPositionAndRotation(new Vector3(mx, my - 0.15f, mz), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = new Vector3(sc * 0.9f, sc, sc * 0.9f);
                var bell = go.transform.Find("BellCap");
                if (bell != null) bell.GetComponent<MeshRenderer>().sharedMaterial = assets.MushroomCapMats[(placedInks + 2) % assets.MushroomCapMats.Length];
                MarkStaticSafe(go);
                placedInks++;
            }

            // D. 36 Gilded Chalice Trumpet Fungi + 44 Jewel Toadstool Colonies carpeting clearings & springs
            int placedChalices = 0;
            for (int tries = 0; tries < 260 && placedChalices < 36; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 10f + (float)rng.NextDouble() * 98f;
                float mx = Mathf.Cos(ang) * rad;
                float mz = Mathf.Sin(ang) * rad - 18f;
                if (!IsClearForFoliage(mx, mz, 0.5f)) continue;
                float my = GardenNoise.TerrainHeight(mx, mz);
                if (my < 1.0f || my > 15f) continue;

                float sc = 2.2f + (float)rng.NextDouble() * 4.2f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.ChalicePrefab, mushGroup);
                go.name = "ChaliceFungus_" + placedChalices;
                go.transform.SetPositionAndRotation(new Vector3(mx, my - 0.12f, mz), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = new Vector3(sc, sc * (0.85f + (float)rng.NextDouble() * 0.3f), sc);
                MarkStaticSafe(go);
                placedChalices++;
            }

            int placedColonies = 0;
            for (int tries = 0; tries < 260 && placedColonies < 44; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 7f + (float)rng.NextDouble() * 92f;
                float mx = Mathf.Cos(ang) * rad;
                float mz = Mathf.Sin(ang) * rad - 24f;
                if (GardenNoise.PathProximity(mx, mz) < 2.2f) continue;
                if (Vector2.Distance(new Vector2(mx, mz), new Vector2(0f, -56f)) < 5.0f) continue;
                float my = GardenNoise.TerrainHeight(mx, mz);
                if (my < 1.0f || my > 14f) continue;

                float sc = 1.2f + (float)rng.NextDouble() * 2.1f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.ColonyPrefab, mushGroup);
                go.name = "ToadstoolColony_" + placedColonies;
                go.transform.SetPositionAndRotation(new Vector3(mx, my - 0.08f, mz), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = Vector3.one * sc;
                var caps = go.transform.Find("Caps");
                if (caps != null) caps.GetComponent<MeshRenderer>().sharedMaterial = assets.MushroomCapMats[placedColonies % assets.MushroomCapMats.Length];
                MarkStaticSafe(go);
                placedColonies++;
            }

            // E. Ancient Gnarled Trees (44 mid-valley + 36 outer horizon skyline ring so the forest feels infinite!)
            int placedTrees = 0;
            for (int tries = 0; tries < 360 && placedTrees < 44; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 26f + (float)rng.NextDouble() * 102f;
                float tx = Mathf.Cos(ang) * rad;
                float tz = Mathf.Sin(ang) * rad - 8f;
                if (!IsClearForFoliage(tx, tz, 4.5f)) continue;
                float ty = GardenNoise.TerrainHeight(tx, tz);
                if (ty < 1.6f || ty > 20f) continue;

                float sc = 1.45f + (float)rng.NextDouble() * 1.45f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.GnarledTreePrefab, treeGroup);
                go.name = "AncientGnarledTree_" + placedTrees;
                go.transform.SetPositionAndRotation(new Vector3(tx, ty - 1.1f, tz), Quaternion.Euler((float)(rng.NextDouble() - 0.5) * 6f, (float)rng.NextDouble() * 360f, (float)(rng.NextDouble() - 0.5) * 6f));
                go.transform.localScale = Vector3.one * sc;
                MarkStaticSafe(go);
                placedTrees++;
            }

            for (int i = 0; i < 36; i++)
            {
                float ang = i / 36f * Mathf.PI * 2f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
                float rad = 134f + (float)rng.NextDouble() * 28f;
                float tx = Mathf.Cos(ang) * rad;
                float tz = Mathf.Sin(ang) * rad;
                if (Mathf.Abs(tx) < 42f && tz > 75f) continue; // Keep Aethelgard's towering silhouette framed cleanly!
                float ty = GardenNoise.TerrainHeight(tx, tz);
                float sc = 2.3f + (float)rng.NextDouble() * 1.6f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.GnarledTreePrefab, treeGroup);
                go.name = "HorizonTree_" + i;
                go.transform.SetPositionAndRotation(new Vector3(tx, ty - 1.0f, tz), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = Vector3.one * sc;
                MarkStaticSafe(go);
            }

            // F. 72 Smooth Eroded Mossy River Boulders (framing pools, shorelines & god bases)
            int placedRocks = 0;
            for (int tries = 0; tries < 360 && placedRocks < 72; tries++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = 10f + (float)rng.NextDouble() * 124f;
                float rx = Mathf.Cos(ang) * rad;
                float rz = Mathf.Sin(ang) * rad - 8f;
                if (GardenNoise.PathProximity(rx, rz) < 3.4f) continue;
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(0f, -56f)) < 8f) continue;
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(0f, 108f)) < 48f) continue; // Keep clear of Aethelgard's chest & face!
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(-92f, -28f)) < 26f) continue;
                float ry = GardenNoise.TerrainHeight(rx, rz);
                if (ry < -0.5f || ry > 16f) continue;

                float sx = 1.2f + Mathf.Pow((float)rng.NextDouble(), 1.5f) * 3.8f;
                float sy = sx * (0.55f + (float)rng.NextDouble() * 0.45f);
                float sz = sx * (0.75f + (float)rng.NextDouble() * 0.45f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(assets.MossyBoulderPrefab, rockGroup);
                go.name = "MossyBoulder_" + placedRocks;
                go.transform.SetPositionAndRotation(new Vector3(rx, ry - sy * 0.18f, rz), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                go.transform.localScale = new Vector3(sx, sy, sz);
                MarkStaticSafe(go);
                placedRocks++;
            }
        }

        // =========================================================================
        // 9. VOLUMETRIC LIGHT SHAFTS, LOW-LYING VALLEY MIST, SPORES & VELVET MOTHS
        // =========================================================================
        static void BuildAtmosphereAndParticles(Transform parent, GardenAssetBundle assets, GardenAmbientMotion motion)
        {
            var group = NewGroup(parent, "VolumetricAtmosphere");

            // A. Smooth Volumetric Tyndall Light Shafts (aligned strictly with raking warm twilight key light!)
            Mesh shaftMesh = GardenPrefabFactory.SaveMeshAsset(BuildSmoothRibbonQuad(1f, 1f), "Mesh_VolumetricShaftQuad");
            (Vector3 pos, Vector2 scale, float yaw)[] shafts =
            {
                (new Vector3(-6f,  34f,  66f), new Vector2(36f, 105f),  18f),  // Over Weeping Mirror-Lake & Aethelgard
                (new Vector3(-44f, 36f,  46f), new Vector2(28f,  92f),  48f),  // Over Aethelgard's Open Palm Cloister
                (new Vector3(-4f,  20f, -26f), new Vector2(24f,  70f),  26f),  // Over Main Arrival Pilgrim Glade
                (new Vector3(78f,  32f,  22f), new Vector2(30f,  90f), -28f),  // Over Cernun-Vael's Antlers
                (new Vector3(-86f, 26f, -26f), new Vector2(28f,  84f),  62f),  // Over Ophaniel's Stone Wings
                (new Vector3(70f,  24f, -76f), new Vector2(28f,  80f), -44f)   // Over Chelonia-Nyx's Shell Tarn
            };
            for (int i = 0; i < shafts.Length; i++)
            {
                var sGo = CreatePassableVisual(group, "VolumetricLightShaft_" + i, shaftMesh, assets.VolumetricShaftMat, "volumetric Tyndall light shaft");
                sGo.transform.position = shafts[i].pos;
                sGo.transform.rotation = Quaternion.Euler(-10f, shafts[i].yaw, 28f);
                sGo.transform.localScale = new Vector3(shafts[i].scale.x, shafts[i].scale.y, 1f);
            }

            // B. Low-Lying Volumetric Valley Mist Blankets drifting softly over lakes & valleys
            Mesh mistMesh = GardenPrefabFactory.SaveMeshAsset(BuildHorizontalMistBlanketMesh(), "Mesh_VolumetricMistBlanket");
            (Vector3 pos, float r)[] mistPatches =
            {
                (new Vector3(0f,   1.8f,  26f), 64f), // Mirror-Lake mist
                (new Vector3(0f,   4.2f,  62f), 54f), // Base of Aethelgard tear waterfalls
                (new Vector3(-86f, 2.2f, -28f), 48f), // Western Seraph Fen mist
                (new Vector3(84f,  2.2f,  18f), 48f), // Reed-Glass Pool mist
                (new Vector3(72f,  2.0f, -76f), 52f), // Southern Turtle Tarn mist
                (new Vector3(-2f,  3.8f, -38f), 38f)  // Portal Glade gentle low mist
            };
            for (int i = 0; i < mistPatches.Length; i++)
            {
                var mGo = CreatePassableVisual(group, "VolumetricValleyMist_" + i, mistMesh, assets.VolumetricMistMat, "volumetric low-lying valley mist");
                mGo.transform.position = mistPatches[i].pos;
                mGo.transform.localScale = new Vector3(mistPatches[i].r, 1f, mistPatches[i].r);
            }

            // C. Psychedelic Drifting Spores ParticleSystem (5 jewel colors rising lazily across the mushroom forest!)
            var sporeGo = new GameObject("DriftingPsychedelicSpores");
            sporeGo.transform.SetParent(group, false);
            sporeGo.transform.position = new Vector3(0f, 9f, -12f);
            var sp = sporeGo.AddComponent<ParticleSystem>();
            var spMain = sp.main;
            spMain.loop = true;
            spMain.prewarm = true;
            spMain.duration = 12f;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(8f, 15f);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.62f);
            spMain.maxParticles = 420; // Crisp & lush, yet super smooth on mobile!
            var sporeGrad = new Gradient();
            sporeGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(GardenPrefabFactory.Hex(0x7FDCC8), 0.00f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0xA6E878), 0.25f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0xB88AE6), 0.50f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0xF0C96E), 0.75f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0xE38AAD), 1.00f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.9f, 1f) });
            spMain.startColor = new ParticleSystem.MinMaxGradient(sporeGrad) { mode = ParticleSystemGradientMode.RandomColor };
            var spEm = sp.emission;
            spEm.rateOverTime = 36f;
            var spShape = sp.shape;
            spShape.shapeType = ParticleSystemShapeType.Box;
            spShape.scale = new Vector3(170f, 16f, 175f);
            var spVel = sp.velocityOverLifetime;
            spVel.enabled = true;
            spVel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            spVel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            spVel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var spNoise = sp.noise;
            spNoise.enabled = true;
            spNoise.strength = 0.85f;
            spNoise.frequency = 0.25f;
            var spCol = sp.colorOverLifetime;
            spCol.enabled = true;
            var fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) });
            spCol.color = fadeGrad;
            var spRend = sporeGo.GetComponent<ParticleSystemRenderer>();
            spRend.sharedMaterial = assets.ParticleSporeMat;

            // D. Fluffy Volumetric Spore-Mist Cloud Plumes (soft drifting haze puffs across the valley)
            var mistPsGo = new GameObject("VolumetricSporeMistClouds");
            mistPsGo.transform.SetParent(group, false);
            mistPsGo.transform.position = new Vector3(0f, 6.5f, -6f);
            var mps = mistPsGo.AddComponent<ParticleSystem>();
            var mMain = mps.main;
            mMain.loop = true;
            mMain.prewarm = true;
            mMain.duration = 18f;
            mMain.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
            mMain.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            mMain.startSize = new ParticleSystem.MinMaxCurve(12f, 24f);
            mMain.maxParticles = 64;
            var mistGrad = new Gradient();
            mistGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(GardenPrefabFactory.Hex(0x4CA676), 0.0f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0x449B92), 0.45f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0x7E5EA8), 0.85f),
                    new GradientColorKey(GardenPrefabFactory.Hex(0xC8A258), 1.0f)
                },
                new[] { new GradientAlphaKey(0.14f, 0f), new GradientAlphaKey(0.14f, 1f) });
            mMain.startColor = new ParticleSystem.MinMaxGradient(mistGrad) { mode = ParticleSystemGradientMode.RandomColor };
            var mEm = mps.emission;
            mEm.rateOverTime = 4.2f;
            var mShape = mps.shape;
            mShape.shapeType = ParticleSystemShapeType.Box;
            mShape.scale = new Vector3(175f, 9f, 175f);
            var mCol = mps.colorOverLifetime;
            mCol.enabled = true;
            var mFade = new Gradient();
            mFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.3f), new GradientAlphaKey(0f, 1f) });
            mCol.color = mFade;
            var mRend = mistPsGo.GetComponent<ParticleSystemRenderer>();
            mRend.sharedMaterial = assets.ParticleMistMat;

            // E. Waterfall Mist Plumes right where Aethelgard's twin tear waterfalls plunge into the Mirror-Lake
            for (int side = -1; side <= 1; side += 2)
            {
                var wpsGo = new GameObject("WaterfallMist_" + (side < 0 ? "L" : "R"));
                wpsGo.transform.SetParent(group, false);
                wpsGo.transform.position = new Vector3(side * 12.6f, 1.2f, 64.0f);
                var wps = wpsGo.AddComponent<ParticleSystem>();
                var wm = wps.main;
                wm.loop = true; wm.prewarm = true;
                wm.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
                wm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
                wm.startSize = new ParticleSystem.MinMaxCurve(6.5f, 13.0f);
                wm.startColor = new Color(0.70f, 0.92f, 0.92f, 0.24f);
                wm.maxParticles = 24;
                var we = wps.emission; we.rateOverTime = 4.5f;
                var ws = wps.shape; ws.shapeType = ParticleSystemShapeType.Sphere; ws.radius = 3.2f;
                var wc = wps.colorOverLifetime; wc.enabled = true; wc.color = mFade;
                wpsGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = assets.ParticleMistMat;
            }

            // F. 8 Giant Circling Velvet Moths drifting through the misty mushroom canopy
            Mesh mothBodyMesh = GardenPrefabFactory.SaveMeshAsset(BuildMothBodyMesh(), "Mesh_VelvetMothBody");
            Mesh mothWingMesh = GardenPrefabFactory.SaveMeshAsset(BuildMothWingMesh(), "Mesh_VelvetMothWing");
            (Vector3 center, float rad, float spd)[] mothAnchors =
            {
                (new Vector3(-6f,  11f, -38f), 16f,  0.18f),
                (new Vector3(12f,  13f, -24f), 18f, -0.15f),
                (new Vector3(-46f, 29f,  46f), 19f,  0.16f),
                (new Vector3(0f,   24f,  68f), 26f, -0.14f),
                (new Vector3(80f,  26f,  24f), 22f,  0.17f),
                (new Vector3(-86f, 18f, -26f), 20f, -0.16f),
                (new Vector3(72f,  14f, -76f), 22f,  0.15f),
                (new Vector3(38f,  10f, -34f), 15f, -0.19f)
            };
            for (int i = 0; i < mothAnchors.Length; i++)
            {
                var mRoot = new GameObject("GiantVelvetMoth_" + i);
                mRoot.transform.SetParent(group, false);
                mRoot.transform.position = mothAnchors[i].center;
                var mTag = mRoot.AddComponent<GardenPassableTag>();
                mTag.reason = "drifting giant velvet moth";
                mTag.EnsurePassable();

                CreatePassableVisual(mRoot.transform, "Body", mothBodyMesh, assets.BarkMat, "moth body");
                var lwPiv = new GameObject("LeftWing"); lwPiv.transform.SetParent(mRoot.transform, false);
                var lw = CreatePassableVisual(lwPiv.transform, "WingMesh", mothWingMesh, assets.MothClothMat, "moth wing");
                lw.transform.localScale = new Vector3(-1f, 1f, 1f);

                var rwPiv = new GameObject("RightWing"); rwPiv.transform.SetParent(mRoot.transform, false);
                CreatePassableVisual(rwPiv.transform, "WingMesh", mothWingMesh, assets.MothClothMat, "moth wing");

                motion.moths.Add(new GardenAmbientMotion.MothOrbiter
                {
                    root = mRoot.transform,
                    leftWing = lwPiv.transform,
                    rightWing = rwPiv.transform,
                    center = mothAnchors[i].center,
                    radius = mothAnchors[i].rad,
                    speed = mothAnchors[i].spd,
                    phase = i * 1.13f,
                    bobAmp = 1.6f
                });
            }
        }

        static Mesh BuildSmoothRibbonQuad(float w, float h)
        {
            var mb = new SmoothMeshBuilder();
            int a = mb.AddVertex(new Vector3(-w * 0.5f, -h * 0.5f, 0f), new Vector2(0f, 0f), Color.white);
            int b = mb.AddVertex(new Vector3( w * 0.5f, -h * 0.5f, 0f), new Vector2(1f, 0f), Color.white);
            int c = mb.AddVertex(new Vector3( w * 0.5f,  h * 0.5f, 0f), new Vector2(1f, 1f), Color.white);
            int d = mb.AddVertex(new Vector3(-w * 0.5f,  h * 0.5f, 0f), new Vector2(0f, 1f), Color.white);
            mb.AddQuad(a, b, c, d);
            return mb.ToMesh("Mesh_VolumetricShaftQuad", false);
        }

        static Mesh BuildHorizontalMistBlanketMesh()
        {
            var mb = new SmoothMeshBuilder();
            const int segs = 6;
            int stride = segs + 1;
            for (int iz = 0; iz <= segs; iz++)
            {
                float v = iz / (float)segs;
                for (int ix = 0; ix <= segs; ix++)
                {
                    float u = ix / (float)segs;
                    float x = (u - 0.5f) * 2f;
                    float z = (v - 0.5f) * 2f;
                    float y = Mathf.Sin(x * 2.5f) * Mathf.Cos(z * 2.5f) * 0.5f;
                    mb.AddVertex(new Vector3(x, y, z), new Vector2(u, v), Color.white);
                }
            }
            for (int iz = 0; iz < segs; iz++)
                for (int ix = 0; ix < segs; ix++)
                {
                    int a = iz * stride + ix;
                    mb.AddQuad(a, a + stride, a + stride + 1, a + 1);
                }
            return mb.ToMesh("Mesh_VolumetricMistBlanket", false);
        }

        static Mesh BuildMothBodyMesh()
        {
            var mb = new SmoothMeshBuilder();
            mb.AddDisplacedSphere(Vector3.zero, new Vector3(0.14f, 0.14f, 0.65f), 8, 6, null, u => Color.white, Mathf.PI, 1f);
            return mb.ToMesh("Mesh_VelvetMothBody", false);
        }

        static Mesh BuildMothWingMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Curved graceful organic moth wing fan extending along +X
            int rootA = mb.AddVertex(new Vector3(0.05f, 0f,  0.32f), new Vector2(0f, 1f), new Color(0.85f, 0.80f, 0.72f));
            int rootB = mb.AddVertex(new Vector3(0.05f, 0f, -0.35f), new Vector2(0f, 0f), new Color(0.85f, 0.80f, 0.72f));
            int midTop = mb.AddVertex(new Vector3(0.95f, 0.10f,  0.65f), new Vector2(0.55f, 1f), new Color(1.0f, 0.95f, 0.85f));
            int tip    = mb.AddVertex(new Vector3(1.65f, 0.04f,  0.18f), new Vector2(1f, 0.65f), new Color(0.65f, 0.92f, 0.88f));
            int lower  = mb.AddVertex(new Vector3(1.10f, -0.04f, -0.58f), new Vector2(0.75f, 0f), new Color(0.76f, 0.65f, 0.88f));
            mb.AddTri(rootA, midTop, tip);
            mb.AddTri(rootA, tip, lower);
            mb.AddTri(rootA, lower, rootB);
            return mb.ToMesh("Mesh_VelvetMothWing", false);
        }

        // =========================================================================
        // 10. LIGHT PROBE NETWORK & HERO CAMERA & LIGHTMAP SETTINGS
        // =========================================================================
        static void BuildLightProbes(Transform parent)
        {
            var go = new GameObject("GardenLightProbes");
            go.transform.SetParent(parent, false);
            var lpg = go.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();

            // Uniform walkable valley grid (2 vertical tiers: player torso + overhead canopy bounce)
            for (float x = -112f; x <= 112f; x += 22.4f)
            {
                for (float z = -104f; z <= 112f; z += 21.6f)
                {
                    float y = Mathf.Max(0.2f, GardenNoise.TerrainHeight(x, z));
                    pts.Add(new Vector3(x, y + 1.4f, z));
                    pts.Add(new Vector3(x, y + 7.5f, z));
                }
            }

            // Extra dense probes along Portal Glade & walkable sleeping god ramps/platforms!
            Vector3[] heroSamples =
            {
                new Vector3(0f, 4.2f, -56f), new Vector3(-8f, 4.2f, -60f), new Vector3(-4f, 4.2f, -42f),
                new Vector3(-56f, 9f, 0f), new Vector3(-52f, 15.5f, 16f), new Vector3(-49f, 23.5f, 44f),
                new Vector3(-34f, 28f, 64f), new Vector3(-24f, 34.5f, 88f), new Vector3(-24f, 38.5f, 104f),
                new Vector3(102f, 8f, -4f), new Vector3(92f, 13f, 8f), new Vector3(80f, 18.5f, 24f),
                new Vector3(-68f, 8.5f, -34f), new Vector3(-84f, 17f, -27f),
                new Vector3(58f, 6.8f, -72f), new Vector3(74f, 10.5f, -80f), new Vector3(44f, 6.2f, -41f)
            };
            foreach (var p in heroSamples)
            {
                pts.Add(p);
                pts.Add(p + Vector3.up * 4.5f);
            }

            lpg.probePositions = pts.ToArray();
        }

        static void BuildHeroCamera(GardenRealmBootstrap boot)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camData.allowHDROutput = true;

            // Framed right in front of PortalArrival looking North across Portal Glade (PortalReturn gleaming on left, winding stepping-stone path, cathedral mushrooms, Mirror-Lake & weeping Aethelgard!)
            float ay = GardenNoise.TerrainHeight(0f, -54f);
            camGo.transform.position = new Vector3(1.4f, ay + 3.1f, -54.0f);
            camGo.transform.LookAt(new Vector3(-2.0f, 14f, 55f));
            // Off in the saved scene: the castle's camera is used through the gateway (realm spec), and
            // the bootstrap makes its own when the scene is played alone.
            camGo.SetActive(false);
        }

        static void ConfigureLightmapping()
        {
            var settings = new LightingSettings();
            settings.name = "GardenLightingSettings";
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.Subtractive;
            settings.lightmapResolution = 1.8f;       // Lean mobile-friendly texel density across 380m valley (~2-3 atlases, <12MB!)
            settings.lightmapMaxSize = 1024;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 64;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 2;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.ao = true;
            settings.aoMaxDistance = 4.0f;
            settings.aoExponentIndirect = 1.2f;
            settings.aoExponentDirect = 0.35f;
            settings.prioritizeView = false;

            string lsPath = GardenPrefabFactory.MaterialsPath + "/GardenLightingSettings.lighting";
            var existing = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (existing != null) AssetDatabase.DeleteAsset(lsPath);
            AssetDatabase.CreateAsset(settings, lsPath);
            Lightmapping.lightingSettings = settings;
            LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional;
        }

        // ---- Small Scene Helpers ----
        static Transform NewGroup(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject CreateStaticSolid(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticWorldFlags);
            return go;
        }

        static GameObject CreatePassableVisual(Transform parent, string name, Mesh mesh, Material mat, string reason)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            var tag = go.AddComponent<GardenPassableTag>();
            tag.reason = reason;
            tag.EnsurePassable();
            return go;
        }

        static void MarkStaticSafe(GameObject root)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.GetComponent<Passable>() != null || mr.GetComponent<GardenPassableTag>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticWorldFlags);
            }
        }
    }
}
#endif
