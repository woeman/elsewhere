#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Creates all PBR / custom URP materials and reusable prefabs under
    /// Assets/Elsewhere/Realms/GardenOfSleepingGods/Materials & Prefabs.
    /// Every solid prefab has colliders; passable foliage/effects use GardenPassable
    /// (single-class standalone script safe for prefab serialization).
    /// </summary>
    public static class GardenPrefabFactory
    {
        public const string RootFolder = "Assets/Elsewhere/Realms/GardenOfSleepingGods";
        public const string MatFolder = RootFolder + "/Materials";
        public const string PrefabFolder = RootFolder + "/Prefabs";

        public struct MaterialCatalog
        {
            public Material Skybox;
            public Material BlackLake;
            public Material Terrain;
            public Material GodStone;
            public Material GodMoss;
            public Material Flagstone;
            public Material ObsidianArch;
            public Material AncientBark;
            public Material WillowCanopy;
            public Material YewCanopy;
            public Material OakCanopy;
            public Material HedgeFoliage;
            public Material FernFoliage;
            public Material ReedFoliage;
            public Material MoonbloomPetal;
            public Material MoonbloomCore;
            public Material OrchidPetal;
            public Material OrchidCore;
            public Material FlowerStem;
            public Material PortalVortex;
            public Material DuskLightShaft;
            public Material PollenGold;
            public Material PollenTeal;
        }

        public struct PrefabCatalog
        {
            public GameObject WeepingWillow;
            public GameObject TempleYew;
            public GameObject SentinelOak;
            public GameObject BreathingHedge;
            public GameObject MoonbloomFlower;
            public GameObject DuskOrchidFlower;
            public GameObject FernCluster;
            public GameObject ReedCluster;
            public GameObject BoulderA;
            public GameObject BoulderB;
            public GameObject LoreStoneSpot;
            public GameObject ObsidianReturnPortal;
            public GameObject FlagstoneDisk;
            public GameObject StepSlab;
            public GameObject GardenParapet;
            public GameObject GnarledRootClutch;
            public GameObject DuskLightShaft;
        }

        public static MaterialCatalog BuildMaterials(GardenTextureFactory.TextureSet tex)
        {
            EnsureDir(MatFolder);
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var skyShader = Shader.Find("Elsewhere/GardenOfSleepingGods/GardenSky");
            var lakeShader = Shader.Find("Elsewhere/GardenOfSleepingGods/GardenBlackLake");
            var foliageShader = Shader.Find("Elsewhere/GardenOfSleepingGods/GardenFoliage");
            var shaftShader = Shader.Find("Elsewhere/GardenOfSleepingGods/GardenLightShaft");
            var portalShader = Shader.Find("Elsewhere/GardenOfSleepingGods/GardenPortalVortex");
            var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            var initSky = GardenPalette.EvaluateSky(0.04f);

            var m = new MaterialCatalog();

            // 1. Slowly turning twilight skybox (initialized to Phase 0 so Edit Mode & Lightmap Bake match runtime!)
            m.Skybox = SaveMat("Mat_GardenSky", skyShader, mat =>
            {
                mat.SetColor("_SkyZenith", initSky.Zenith);
                mat.SetColor("_SkyMid", initSky.Mid);
                mat.SetColor("_SkyHorizon", initSky.Horizon);
                mat.SetColor("_SkyNadir", new Color(0.04f, 0.05f, 0.07f, 1f));
                mat.SetColor("_SkyAuroraA", initSky.AuroraA);
                mat.SetColor("_SkyAuroraB", initSky.AuroraB);
                mat.SetColor("_SunColor", initSky.SunColor);
                mat.SetVector("_SunDir", new Vector4(initSky.SunDir.x, initSky.SunDir.y, initSky.SunDir.z, 0f));
                mat.SetFloat("_SkyPhase", initSky.PhaseRadians);
                mat.SetFloat("_StarIntensity", 0.90f);
                mat.SetFloat("_AuroraIntensity", 0.46f);
            });

            // 2. Still black mirror lake reflecting exact live turning sky
            m.BlackLake = SaveMat("Mat_BlackLake", lakeShader, mat =>
            {
                mat.SetColor("_ObsidianDeep", new Color(0.002f, 0.003f, 0.006f, 1f));
                mat.SetColor("_ObsidianEdge", new Color(0.015f, 0.022f, 0.028f, 1f));
                mat.SetFloat("_ReflectionStrength", 0.76f);
                mat.SetFloat("_RippleScale", 0.20f);
                mat.SetFloat("_RippleStrength", 0.022f);
                mat.SetFloat("_RippleSpeed", 0.20f);
                mat.SetVector("_RippleCenterA", new Vector4(-14.5f, 18.5f, 1f, 0.55f));
                mat.SetVector("_RippleCenterB", new Vector4(16f, -6f, 1f, 0.35f));
                mat.SetColor("_SkyZenith", initSky.Zenith);
                mat.SetColor("_SkyMid", initSky.Mid);
                mat.SetColor("_SkyHorizon", initSky.Horizon);
                mat.SetColor("_SkyAuroraA", initSky.AuroraA);
                mat.SetColor("_SkyAuroraB", initSky.AuroraB);
                mat.SetColor("_SunColor", initSky.SunColor);
                mat.SetVector("_SunDir", new Vector4(initSky.SunDir.x, initSky.SunDir.y, initSky.SunDir.z, 0f));
            });

            // 3. PBR Opaque Surfaces
            m.Terrain = SaveMat("Mat_GardenTerrain", litShader, mat =>
            {
                ConfigureLit(mat, tex.MossyEarth, tex.MossyEarthN, new Color(0.84f, 0.88f, 0.84f, 1f), smoothness: 0.14f, metallic: 0f, bumpScale: 1.0f);
            });

            m.GodStone = SaveMat("Mat_GodStone", litShader, mat =>
            {
                ConfigureLit(mat, tex.GodStone, tex.GodStoneN, new Color(0.86f, 0.90f, 0.91f, 1f), smoothness: 0.22f, metallic: 0.04f, bumpScale: 1.25f);
            });

            m.GodMoss = SaveMat("Mat_GodMoss", litShader, mat =>
            {
                ConfigureLit(mat, tex.MossyEarth, tex.MossyEarthN, new Color(0.76f, 0.86f, 0.76f, 1f), smoothness: 0.12f, metallic: 0f, bumpScale: 1.15f);
            });

            m.Flagstone = SaveMat("Mat_Flagstone", litShader, mat =>
            {
                ConfigureLit(mat, tex.Flagstone, tex.FlagstoneN, new Color(0.82f, 0.84f, 0.86f, 1f), smoothness: 0.24f, metallic: 0.02f, bumpScale: 1.1f);
            });

            m.ObsidianArch = SaveMat("Mat_ObsidianArch", litShader, mat =>
            {
                ConfigureLit(mat, tex.Obsidian, tex.ObsidianN, new Color(0.58f, 0.52f, 0.68f, 1f), smoothness: 0.78f, metallic: 0.30f, bumpScale: 1.15f);
            });

            m.AncientBark = SaveMat("Mat_AncientBark", litShader, mat =>
            {
                ConfigureLit(mat, tex.Bark, tex.BarkN, new Color(0.82f, 0.78f, 0.80f, 1f), smoothness: 0.14f, metallic: 0f, bumpScale: 1.35f);
            });

            // 4. Real-Silhouette Botanical Foliage (GardenFoliage alpha-cutout shader — moody dusk hues, never neon orange)
            m.WillowCanopy = SaveMat("Mat_WillowCanopy", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.WillowFrondAlpha, new Color(0.14f, 0.24f, 0.22f, 1f), new Color(0.28f, 0.42f, 0.40f, 1f), new Color(0.42f, 0.56f, 0.58f, 1f), cutoff: 0.36f, windSpeed: 0.72f, windStr: 0.24f, breathStr: 0.14f);
            });

            m.YewCanopy = SaveMat("Mat_YewCanopy", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.YewBranchAlpha, new Color(0.11f, 0.18f, 0.17f, 1f), new Color(0.24f, 0.32f, 0.31f, 1f), new Color(0.38f, 0.44f, 0.52f, 1f), cutoff: 0.38f, windSpeed: 0.65f, windStr: 0.14f, breathStr: 0.08f);
            });

            m.OakCanopy = SaveMat("Mat_OakCanopy", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.YewBranchAlpha, new Color(0.11f, 0.15f, 0.20f, 1f), new Color(0.26f, 0.27f, 0.36f, 1f), new Color(0.44f, 0.38f, 0.54f, 1f), cutoff: 0.38f, windSpeed: 0.58f, windStr: 0.12f, breathStr: 0.05f);
            });

            m.HedgeFoliage = SaveMat("Mat_HedgeFoliage", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.HedgeSprigAlpha, new Color(0.11f, 0.20f, 0.16f, 1f), new Color(0.26f, 0.38f, 0.31f, 1f), new Color(0.42f, 0.54f, 0.46f, 1f), cutoff: 0.36f, windSpeed: 0.60f, windStr: 0.09f, breathStr: 0.62f);
            });

            m.FernFoliage = SaveMat("Mat_FernFoliage", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.FernFrondAlpha, new Color(0.14f, 0.25f, 0.18f, 1f), new Color(0.28f, 0.42f, 0.29f, 1f), new Color(0.44f, 0.58f, 0.40f, 1f), cutoff: 0.36f, windSpeed: 0.90f, windStr: 0.11f, breathStr: 0.18f);
            });

            m.ReedFoliage = SaveMat("Mat_ReedFoliage", foliageShader, mat =>
            {
                ConfigureFoliage(mat, tex.ReedBladeAlpha, new Color(0.17f, 0.23f, 0.19f, 1f), new Color(0.36f, 0.39f, 0.33f, 1f), new Color(0.52f, 0.48f, 0.44f, 1f), cutoff: 0.34f, windSpeed: 1.05f, windStr: 0.19f, breathStr: 0.06f);
            });

            // 5. Reactive Night-Flowers
            m.FlowerStem = SaveMat("Mat_FlowerStem", litShader, mat =>
            {
                ConfigureLit(mat, tex.MossyEarth, null, new Color(0.14f, 0.22f, 0.19f, 1f), smoothness: 0.32f, metallic: 0f, bumpScale: 0.5f);
            });

            m.MoonbloomPetal = SaveMat("Mat_MoonbloomPetal", litShader, mat =>
            {
                ConfigureLit(mat, tex.Petal, null, GardenPalette.MoonbloomPetal, smoothness: 0.46f, metallic: 0.04f, bumpScale: 0.4f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.24f, 0.16f, 0.26f, 1f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            });

            m.MoonbloomCore = SaveMat("Mat_MoonbloomCore", litShader, mat =>
            {
                ConfigureLit(mat, null, null, new Color(0.95f, 0.82f, 0.64f, 1f), smoothness: 0.55f, metallic: 0f, bumpScale: 0f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", GardenPalette.MoonbloomCoreGlow);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            });

            m.OrchidPetal = SaveMat("Mat_OrchidPetal", litShader, mat =>
            {
                ConfigureLit(mat, tex.Petal, null, GardenPalette.OrchidPetal, smoothness: 0.42f, metallic: 0.06f, bumpScale: 0.4f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.18f, 0.10f, 0.24f, 1f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            });

            m.OrchidCore = SaveMat("Mat_OrchidCore", litShader, mat =>
            {
                ConfigureLit(mat, null, null, new Color(0.68f, 0.96f, 0.90f, 1f), smoothness: 0.55f, metallic: 0f, bumpScale: 0f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", GardenPalette.OrchidCoreGlow);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            });

            // 6. Portal Vortex, Light Shafts, Glowing Pollen Particles
            m.PortalVortex = SaveMat("Mat_PortalVortex", portalShader, mat =>
            {
                mat.SetColor("_CoreColor", new Color(0.04f, 0.03f, 0.08f, 1f));
                mat.SetColor("_SwirlColorA", new Color(0.32f, 0.82f, 0.86f, 1f));
                mat.SetColor("_SwirlColorB", new Color(0.70f, 0.34f, 0.84f, 1f));
                mat.SetFloat("_RimGlow", 1.20f);
                mat.SetFloat("_SwirlSpeed", 0.55f);
                mat.SetFloat("_Opacity", 0.92f);
            });

            m.DuskLightShaft = SaveMat("Mat_DuskLightShaft", shaftShader, mat =>
            {
                mat.SetColor("_ShaftColor", new Color(0.95f, 0.72f, 0.56f, 1f));
                mat.SetFloat("_Opacity", 0.065f);
                mat.SetFloat("_EdgeSoftness", 2.6f);
                mat.SetFloat("_DriftSpeed", 0.16f);
            });

            m.PollenGold = SaveMat("Mat_PollenGold", particleShader, mat => ConfigurePollenParticle(mat, tex.PollenDisc, GardenPalette.PollenGold));
            m.PollenTeal = SaveMat("Mat_PollenTeal", particleShader, mat => ConfigurePollenParticle(mat, tex.PollenDisc, GardenPalette.PollenTeal));

            AssetDatabase.SaveAssets();
            return m;
        }

        public static PrefabCatalog BuildPrefabs(GardenMeshFactory.MeshCatalog meshes, MaterialCatalog mats)
        {
            EnsureDir(PrefabFolder);
            var p = new PrefabCatalog
            {
                WeepingWillow = BuildTreePrefab("PF_WeepingWillow", meshes.WillowTrunk, mats.AncientBark, meshes.WillowCanopy, mats.WillowCanopy, "weeping willow canopy"),
                TempleYew = BuildTreePrefab("PF_TempleYew", meshes.YewTrunk, mats.AncientBark, meshes.YewCanopy, mats.YewCanopy, "gnarled yew boughs"),
                SentinelOak = BuildTreePrefab("PF_SentinelOak", meshes.OakTrunk, mats.AncientBark, meshes.OakCanopy, mats.OakCanopy, "ancient oak canopy"),
                BreathingHedge = BuildBreathingHedgePrefab(meshes, mats),
                MoonbloomFlower = BuildReactiveFlowerPrefab("PF_MoonbloomFlower", meshes.MoonbloomStem, meshes.MoonbloomPetal, meshes.MoonbloomCore, mats.FlowerStem, mats.MoonbloomPetal, mats.MoonbloomCore, mats.PollenGold, 6, 1.26f, 12f, 68f, new Color(0.24f, 0.15f, 0.14f), GardenPalette.MoonbloomCoreGlow),
                DuskOrchidFlower = BuildReactiveFlowerPrefab("PF_DuskOrchidFlower", meshes.OrchidBase, meshes.OrchidPetal, meshes.OrchidCore, mats.FlowerStem, mats.OrchidPetal, mats.OrchidCore, mats.PollenTeal, 8, 0.42f, 16f, 74f, new Color(0.14f, 0.22f, 0.24f), GardenPalette.OrchidCoreGlow),
                FernCluster = BuildPassableMeshPrefab("PF_FernCluster", meshes.FernCluster, mats.FernFoliage, "fern fronds"),
                ReedCluster = BuildPassableMeshPrefab("PF_ReedCluster", meshes.ReedCluster, mats.ReedFoliage, "lakeside reeds"),
                BoulderA = BuildSolidMeshPrefab("PF_BoulderA", meshes.BoulderA, mats.GodStone, convex: false),
                BoulderB = BuildSolidMeshPrefab("PF_BoulderB", meshes.BoulderB, mats.GodMoss, convex: false),
                LoreStoneSpot = BuildLoreStoneSpotPrefab(meshes, mats),
                ObsidianReturnPortal = BuildReturnPortalPrefab(meshes, mats),
                FlagstoneDisk = BuildSolidMeshPrefab("PF_FlagstoneDisk", meshes.FlagstoneDisk, mats.Flagstone, convex: false),
                StepSlab = BuildSolidMeshPrefab("PF_StepSlab", meshes.StepSlab, mats.Flagstone, convex: false),
                GardenParapet = BuildSolidMeshPrefab("PF_GardenParapet", meshes.GardenParapet, mats.GodStone, convex: false),
                GnarledRootClutch = BuildSolidMeshPrefab("PF_GnarledRootClutch", meshes.GnarledRootClutch, mats.AncientBark, convex: false),
                DuskLightShaft = BuildPassableMeshPrefab("PF_DuskLightShaft", meshes.DuskLightShaft, mats.DuskLightShaft, "dusk volumetric light shaft", castShadows: false),
            };
            AssetDatabase.SaveAssets();
            return p;
        }

        // ---- Material Config Helpers ----

        static void ConfigureLit(Material mat, Texture2D albedo, Texture2D normal, Color color, float smoothness, float metallic, float bumpScale)
        {
            mat.SetColor("_BaseColor", color);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Cull", 2f); // Back
        }

        static void ConfigureFoliage(Material mat, Texture2D alphaMap, Color baseCol, Color tipCol, Color translucencyCol, float cutoff, float windSpeed, float windStr, float breathStr)
        {
            mat.SetTexture("_BaseMap", alphaMap);
            mat.SetColor("_BaseColor", baseCol);
            mat.SetColor("_TipColor", tipCol);
            mat.SetColor("_TranslucencyColor", translucencyCol);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Translucency", 0.20f);
            mat.SetFloat("_WindSpeed", windSpeed);
            mat.SetFloat("_WindStrength", windStr);
            mat.SetFloat("_BreathStrength", breathStr);
        }

        static void ConfigurePollenParticle(Material mat, Texture2D disc, Color tint)
        {
            mat.SetTexture("_BaseMap", disc);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Surface", 1f);     // Transparent
            mat.SetFloat("_Blend", 2f);       // Additive soft glow
            mat.SetFloat("_ColorMode", 0f);   // Multiply
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material SaveMat(string name, Shader shader, System.Action<Material> configure)
        {
            string path = MatFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                configure(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                configure(mat);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        // ---- Prefab Builders ----

        static GameObject SavePrefab(string name, GameObject tempRoot)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            Object.DestroyImmediate(tempRoot);
            if (saved == null) Debug.LogError("GardenPrefabFactory: failed to save prefab " + path);
            return saved;
        }

        static GameObject BuildTreePrefab(string name, Mesh trunkMesh, Material barkMat, Mesh canopyMesh, Material canopyMat, string passWhy)
        {
            var root = new GameObject(name);

            var trunk = new GameObject("Trunk");
            trunk.transform.SetParent(root.transform, false);
            trunk.AddComponent<MeshFilter>().sharedMesh = trunkMesh;
            trunk.AddComponent<MeshRenderer>().sharedMaterial = barkMat;
            trunk.AddComponent<MeshCollider>().sharedMesh = trunkMesh;

            var canopy = new GameObject("Canopy");
            canopy.transform.SetParent(root.transform, false);
            canopy.AddComponent<MeshFilter>().sharedMesh = canopyMesh;
            var mr = canopy.AddComponent<MeshRenderer>();
            mr.sharedMaterial = canopyMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            canopy.AddComponent<GardenPassable>().why = passWhy;

            return SavePrefab(name, root);
        }

        static GameObject BuildBreathingHedgePrefab(GardenMeshFactory.MeshCatalog meshes, MaterialCatalog mats)
        {
            var root = new GameObject("PF_BreathingHedge");

            var core = new GameObject("HedgeCore");
            core.transform.SetParent(root.transform, false);
            core.AddComponent<MeshFilter>().sharedMesh = meshes.HedgeCore;
            core.AddComponent<MeshRenderer>().sharedMaterial = mats.GodMoss;
            var mc = core.AddComponent<MeshCollider>();
            mc.sharedMesh = meshes.HedgeCore;
            mc.convex = true; // Clean PhysX collider for gently breathing hedges!

            var foliage = new GameObject("HedgeSprigs");
            foliage.transform.SetParent(root.transform, false);
            foliage.AddComponent<MeshFilter>().sharedMesh = meshes.HedgeFoliage;
            foliage.AddComponent<MeshRenderer>().sharedMaterial = mats.HedgeFoliage;
            foliage.AddComponent<GardenPassable>().why = "breathing hedge leaf sprigs";

            return SavePrefab("PF_BreathingHedge", root);
        }

        static GameObject BuildReactiveFlowerPrefab(
            string name, Mesh stemMesh, Mesh petalMesh, Mesh coreMesh,
            Material stemMat, Material petalMat, Material coreMat, Material pollenMat,
            int petalCount, float headY, float closedPitch, float openPitch, Color closedEm, Color openEm)
        {
            var root = new GameObject(name);
            root.AddComponent<GardenPassable>().why = "strange reactive garden flower";

            var stem = new GameObject("Stem");
            stem.transform.SetParent(root.transform, false);
            stem.AddComponent<MeshFilter>().sharedMesh = stemMesh;
            stem.AddComponent<MeshRenderer>().sharedMaterial = stemMat;

            var head = new GameObject("HeadPivot");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, headY, 0f);

            var core = new GameObject("LuminousCore");
            core.transform.SetParent(head.transform, false);
            core.AddComponent<MeshFilter>().sharedMesh = coreMesh;
            var coreMr = core.AddComponent<MeshRenderer>();
            coreMr.sharedMaterial = coreMat;
            coreMr.shadowCastingMode = ShadowCastingMode.Off;

            var petalTransforms = new Transform[petalCount];
            for (int i = 0; i < petalCount; i++)
            {
                float yaw = i * (360f / petalCount);
                var pGo = new GameObject("Petal_" + i);
                pGo.transform.SetParent(head.transform, false);
                pGo.transform.localRotation = Quaternion.Euler(closedPitch, yaw, 0f);
                pGo.AddComponent<MeshFilter>().sharedMesh = petalMesh;
                var pmr = pGo.AddComponent<MeshRenderer>();
                pmr.sharedMaterial = petalMat;
                pmr.shadowCastingMode = ShadowCastingMode.Off;
                petalTransforms[i] = pGo.transform;
            }

            // Delicate puff of glowing pollen when flower opens
            var psGo = new GameObject("BloomPollen");
            psGo.transform.SetParent(head.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            var ps = ConfigureSmallPollenSystem(psGo, pollenMat);

            var reactive = root.AddComponent<GardenReactiveFlower>();
            reactive.headPivot = head.transform;
            reactive.petals = petalTransforms;
            reactive.closedPitch = closedPitch;
            reactive.openPitch = openPitch;
            reactive.coreRenderer = coreMr;
            reactive.closedEmission = closedEm;
            reactive.openEmission = openEm;
            reactive.pollenEmitter = ps;

            return SavePrefab(name, root);
        }

        static ParticleSystem ConfigureSmallPollenSystem(GameObject go, Material pollenMat)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = -0.04f;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.42f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = pollenMat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            return ps;
        }

        static GameObject BuildLoreStoneSpotPrefab(GardenMeshFactory.MeshCatalog meshes, MaterialCatalog mats)
        {
            var root = new GameObject("PF_LoreStoneSpot");

            var plinth = new GameObject("EmptyPlinth");
            plinth.transform.SetParent(root.transform, false);
            plinth.AddComponent<MeshFilter>().sharedMesh = meshes.LoreStonePlinth;
            plinth.AddComponent<MeshRenderer>().sharedMaterial = mats.ObsidianArch;
            plinth.AddComponent<MeshCollider>().sharedMesh = meshes.LoreStonePlinth;

            // Quiet empty marker child showing where a future lore stone will stand (no stone, no text!)
            var slot = new GameObject("FutureLoreStoneAnchor");
            slot.transform.SetParent(root.transform, false);
            slot.transform.localPosition = new Vector3(0f, 0.16f, 0f);

            // Two weathered moss rim stones cradling the plinth softly
            for (int i = 0; i < 2; i++)
            {
                var r = new GameObject("RimStone_" + i);
                r.transform.SetParent(root.transform, false);
                float side = i == 0 ? -1.45f : 1.38f;
                r.transform.localPosition = new Vector3(side, 0.05f, i == 0 ? 0.55f : -0.62f);
                r.transform.localRotation = Quaternion.Euler(0f, i * 115f + 22f, 0f);
                r.transform.localScale = new Vector3(0.42f, 0.36f, 0.38f);
                r.AddComponent<MeshFilter>().sharedMesh = meshes.BoulderA;
                r.AddComponent<MeshRenderer>().sharedMaterial = mats.GodStone;
                r.AddComponent<MeshCollider>().sharedMesh = meshes.BoulderA;
            }

            return SavePrefab("PF_LoreStoneSpot", root);
        }

        static GameObject BuildReturnPortalPrefab(GardenMeshFactory.MeshCatalog meshes, MaterialCatalog mats)
        {
            var root = new GameObject("PF_ObsidianReturnPortal");

            var arch = new GameObject("ObsidianArch");
            arch.transform.SetParent(root.transform, false);
            arch.AddComponent<MeshFilter>().sharedMesh = meshes.ReturnPortalArch;
            arch.AddComponent<MeshRenderer>().sharedMaterial = mats.ObsidianArch;
            arch.AddComponent<MeshCollider>().sharedMesh = meshes.ReturnPortalArch;

            var vortex = new GameObject("PortalVortex");
            vortex.transform.SetParent(root.transform, false);
            vortex.AddComponent<MeshFilter>().sharedMesh = meshes.ReturnPortalVortex;
            var vmr = vortex.AddComponent<MeshRenderer>();
            vmr.sharedMaterial = mats.PortalVortex;
            vmr.shadowCastingMode = ShadowCastingMode.Off;
            vmr.receiveShadows = false;
            vortex.AddComponent<GardenPassable>().why = "return portal energy plane";

            // Exact marker name required by RealmGate.cs!
            var marker = new GameObject("RealmReturn");
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0f, 1.35f, 0f);

            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.75f, 1.25f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.52f, 0.80f, 0.96f, 1f);
            pl.range = 14f;
            pl.intensity = 24f;
            pl.shadows = LightShadows.None;

            var portal = root.AddComponent<GardenReturnPortal>();
            portal.realmReturnMarker = marker.transform;
            portal.portalLight = pl;

            return SavePrefab("PF_ObsidianReturnPortal", root);
        }

        static GameObject BuildSolidMeshPrefab(string name, Mesh mesh, Material mat, bool convex)
        {
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = root.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = convex;
            return SavePrefab(name, root);
        }

        static GameObject BuildPassableMeshPrefab(string name, Mesh mesh, Material mat, string why, bool castShadows = true)
        {
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            root.AddComponent<GardenPassable>().why = why;
            return SavePrefab(name, root);
        }

        static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }
    }
}
#endif
