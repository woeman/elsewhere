#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    public class GardenAssetBundle
    {
        public Material SkyMat;
        public Material TerrainMat;
        public Material GodWetStoneMat;
        public Material AlabasterStoneMat;
        public Material BarkMat;
        public Material RottingWoodMat;
        public Material CorrodedBronzeMat;
        public Material MossCanopyMat;
        public Material LichenMat;
        public Material MothClothMat;
        public Material MushroomStalkMat;
        public Material[] MushroomCapMats;     // 5 jewel tones: Amethyst, Teal, Crimson, Amber, Sapphire
        public Material[] MushroomGillMats;    // 3 glowing stained-glass gills: HoneyAmber, CyanEmerald, OrchidRose
        public Material EmberAccentMat;
        public Material RuneAccentMat;
        public Material GlowingPoolTealMat;
        public Material GlowingPoolVioletMat;
        public Material VolumetricShaftMat;
        public Material VolumetricMistMat;
        public Material PortalVortexArrivalMat;
        public Material PortalVortexReturnMat;
        public Material WaterfallMat;
        public Material ParticleSporeMat;
        public Material ParticleMistMat;

        public VolumeProfile VolumeProfile;

        // Prefabs
        public GameObject PortalArrivalPrefab;
        public GameObject PortalReturnPrefab;
        public GameObject[] ParasolPrefabs;
        public GameObject InkCapPrefab;
        public GameObject ChalicePrefab;
        public GameObject BracketPrefab;
        public GameObject LanternCapPrefab;
        public GameObject ColonyPrefab;
        public GameObject GnarledTreePrefab;
        public GameObject HarpRootPrefab;
        public GameObject MossyBoulderPrefab;
        public GameObject GothicShrinePrefab;
        public GameObject VesperHutPrefab;
    }

    /// <summary>
    /// Generates and persists all smooth procedural PBR textures, URP materials, VolumeProfile,
    /// organic low-poly meshes, and Prefab assets strictly under Assets/Realms/GardenOfSleepingGods/.
    /// </summary>
    public static class GardenPrefabFactory
    {
        public const string RootPath = "Assets/Realms/GardenOfSleepingGods";
        public const string MaterialsPath = RootPath + "/Materials";
        public const string TexturesPath = MaterialsPath + "/Textures";
        public const string PrefabsPath = RootPath + "/Prefabs";
        public const string MeshesPath = PrefabsPath + "/Meshes";

        public static GardenAssetBundle BuildAllAssets()
        {
            EnsureDir(RootPath);
            EnsureDir(MaterialsPath);
            EnsureDir(TexturesPath);
            EnsureDir(PrefabsPath);
            EnsureDir(MeshesPath);

            var bundle = new GardenAssetBundle();
            BuildTexturesAndMaterials(bundle);
            bundle.VolumeProfile = BuildVolumeProfile();
            BuildPrefabs(bundle);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return bundle;
        }

        static void EnsureDir(string assetPath)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(full);
        }

        public static Mesh SaveMeshAsset(Mesh mesh, string fileName)
        {
            mesh.name = fileName;
            string path = MeshesPath + "/" + fileName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = fileName;
                // Explicitly dirty GPU index/vertex buffers so live Editor immediately renders updated geometry!
                existing.SetTriangles(existing.triangles, 0);
                existing.UploadMeshData(false);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Material SaveMat(Material mat, string fileName)
        {
            string path = MaterialsPath + "/" + fileName + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = mat.shader;
                existing.CopyPropertiesFromMaterial(mat);
                UnityEngine.Object.DestroyImmediate(mat);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Shader RequireShader(string name)
        {
            var sh = Shader.Find(name);
            if (sh == null)
            {
                Debug.LogWarning("GardenPrefabFactory: shader not found: " + name + ", falling back to URP/Lit");
                sh = Shader.Find("Universal Render Pipeline/Lit");
            }
            return sh;
        }

        // =========================================================================
        // 1. SMOOTH PROCEDURAL PBR TEXTURES & URP MATERIALS
        // =========================================================================
        static void BuildTexturesAndMaterials(GardenAssetBundle b)
        {
            // Smooth velvety moss & forest loam PBR set (512px fine grain, zero pixel art)
            GardenNoise.GenerateAndSavePBRSet(TexturesPath, "tex_moss_floor", 512, (u, v) =>
            {
                float macro = GardenNoise.TileFbm(u, v, 6, 4);
                float micro = GardenNoise.TileFbm(u + 0.17f, v + 0.31f, 24, 3);
                float lichen = GardenNoise.SmoothStep(0.68f, 0.90f, GardenNoise.TileNoise(u + 0.4f, v + 0.2f, 20));
                float r = Mathf.Lerp(0.74f, 0.92f, macro * 0.5f + 0.5f) + micro * 0.07f;
                float g = Mathf.Lerp(0.82f, 0.98f, macro * 0.5f + 0.5f) + micro * 0.08f;
                float bl = Mathf.Lerp(0.72f, 0.86f, macro * 0.5f + 0.5f) + micro * 0.05f;
                r = Mathf.Lerp(r, 0.84f, lichen * 0.20f);
                g = Mathf.Lerp(g, 0.94f, lichen * 0.20f);
                bl = Mathf.Lerp(bl, 0.82f, lichen * 0.20f);
                float h = 0.5f + macro * 0.22f + micro * 0.18f;
                return (new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(bl), 1f), h);
            }, 2.2f, out var mossAlb, out var mossNrm);

            // Fine-grained weathered ancient basalt/granite stone PBR set (512px)
            GardenNoise.GenerateAndSavePBRSet(TexturesPath, "tex_wet_stone", 512, (u, v) =>
            {
                float strata = GardenNoise.TileFbm(u, v * 0.5f, 8, 4);
                float grain = GardenNoise.TileFbm(u, v, 32, 3);
                float vein = Mathf.Pow(1f - Mathf.Abs(GardenNoise.TileFbm(u * 1.5f + 0.2f, v * 1.5f, 10, 3)), 7f);
                float shade = Mathf.Clamp01(0.76f + strata * 0.14f + grain * 0.07f - vein * 0.22f);
                float h = 0.5f + strata * 0.18f + grain * 0.14f - vein * 0.26f;
                return (new Color(shade * 0.94f, shade * 0.96f, shade * 1.02f, 1f), h);
            }, 2.0f, out var stoneAlb, out var stoneNrm);

            // Velvety dark-fantasy mushroom cap PBR set with organic radial silk & subtle glowing speckles (512px)
            GardenNoise.GenerateAndSavePBRSet(TexturesPath, "tex_mushroom_cap", 512, (u, v) =>
            {
                float mottle = GardenNoise.TileFbm(u, v, 8, 4);
                float striae = Mathf.Sin(u * Mathf.PI * 2f * 36f + mottle * 2.4f) * 0.5f + 0.5f;
                float spots = GardenNoise.SmoothStep(0.80f, 0.94f, GardenNoise.TileNoise(u, v, 14));
                float val = Mathf.Clamp01(0.74f + mottle * 0.15f + striae * 0.07f + spots * 0.26f);
                float h = 0.5f + mottle * 0.18f + striae * 0.12f + spots * 0.14f;
                return (new Color(val, val * 0.98f, val * 1.02f, 1f), h);
            }, 1.7f, out var capAlb, out var capNrm);

            // Fine-furrowed gnarled ancient bark & root PBR set (512px)
            GardenNoise.GenerateAndSavePBRSet(TexturesPath, "tex_gnarled_bark", 512, (u, v) =>
            {
                float furrow = Mathf.Sin(u * Mathf.PI * 2f * 22f + GardenNoise.TileFbm(u, v, 6, 3) * 3.5f) * 0.5f + 0.5f;
                float fine = GardenNoise.TileFbm(u, v, 28, 3);
                float s = Mathf.Clamp01(0.54f + furrow * 0.30f + fine * 0.12f);
                float h = 0.45f + furrow * 0.32f + fine * 0.14f;
                return (new Color(s * 1.00f, s * 0.92f, s * 0.84f, 1f), h);
            }, 2.8f, out var barkAlb, out var barkNrm);

            // Radiant Stained-Glass Cathedral Gill Emission Mask (smooth radial lamellae)
            var gillTex = GardenNoise.GenerateAndSaveSingleTex(TexturesPath + "/tex_cathedral_gills.png", 256, (u, v) =>
            {
                float ribs = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 44f), 2.4f);
                float fineRibs = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 88f), 3.0f) * 0.45f;
                float radialGrad = GardenNoise.SmoothStep(0.02f, 0.25f, v) * (1f - GardenNoise.SmoothStep(0.84f, 1.0f, v) * 0.35f);
                float glow = Mathf.Clamp01((0.35f + (ribs + fineRibs) * 0.65f) * radialGrad);
                return new Color(glow, glow * 0.96f, glow * 0.90f, 1f);
            }, clampWrap: false);

            // Ultra-smooth Gaussian soft radial sprite for drifting spores & volumetric mist particles
            var sporeTex = GardenNoise.GenerateAndSaveSingleTex(TexturesPath + "/tex_soft_spore.png", 128, (u, v) =>
            {
                float dx = u * 2f - 1f, dy = v * 2f - 1f;
                float r2 = dx * dx + dy * dy;
                float a = Mathf.Exp(-r2 * 4.4f) * GardenNoise.SmoothStep(1.0f, 0.65f, Mathf.Sqrt(r2));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }, clampWrap: true);

            // --- Skybox Material ---
            var skyMat = new Material(RequireShader("Custom/Garden/Sky")) { name = "Mat_GardenSky" };
            skyMat.SetColor("_TopColor", Hex(0x0E1126));
            skyMat.SetColor("_MidColor", Hex(0x2B1D3F));
            skyMat.SetColor("_HorizonColor", Hex(0x354D4E));
            skyMat.SetColor("_GroundColor", Hex(0x100E1B));
            skyMat.SetColor("_AuroraColorA", new Color(0.32f, 0.10f, 0.28f, 1f));
            skyMat.SetColor("_AuroraColorB", new Color(0.08f, 0.28f, 0.30f, 1f));
            skyMat.SetColor("_SunColor", Hex(0xF5B678));
            skyMat.SetVector("_SunDir", new Vector4(-0.56f, 0.28f, 0.78f, 0f));
            skyMat.SetFloat("_AuroraStrength", 0.72f);
            skyMat.SetFloat("_StarIntensity", 0.58f);
            b.SkyMat = SaveMat(skyMat, "Mat_GardenSky");

            // --- Organic Lit Materials (Deep Moody Dark-Fantasy Palette) ---
            Shader orgLit = RequireShader("Custom/Garden/OrganicLit");

            b.TerrainMat = SaveMat(MakeOrganicMat(orgLit, "Mat_TerrainMoss", Hex(0xA6B8A6), mossAlb, mossNrm, 1.10f, 0.14f, 0.03f, 1.0f, Color.black, 0f, 0f, Color.black, 3f, 34f), "Mat_TerrainMoss");
            b.GodWetStoneMat = SaveMat(MakeOrganicMat(orgLit, "Mat_GodWetStone", Hex(0xA8B2BC), stoneAlb, stoneNrm, 1.15f, 0.30f, 0.08f, 1.0f, Color.black, 0f, 0f, new Color(0.05f, 0.12f, 0.15f, 1f), 4.0f, 2.4f), "Mat_GodWetStone");
            b.AlabasterStoneMat = SaveMat(MakeOrganicMat(orgLit, "Mat_AlabasterStone", Hex(0xBEB9AE), stoneAlb, stoneNrm, 0.95f, 0.34f, 0.06f, 1.0f, Color.black, 0f, 0f, new Color(0.07f, 0.11f, 0.16f, 1f), 3.8f, 2.2f), "Mat_AlabasterStone");
            b.BarkMat = SaveMat(MakeOrganicMat(orgLit, "Mat_GnarledBark", Hex(0x4A3F37), barkAlb, barkNrm, 1.25f, 0.12f, 0.02f, 1.0f, Color.black, 0f, 0f, Color.black, 3f, 1.5f), "Mat_GnarledBark");
            b.RottingWoodMat = SaveMat(MakeOrganicMat(orgLit, "Mat_RottingWood", Hex(0x584E44), barkAlb, barkNrm, 1.15f, 0.15f, 0.03f, 1.0f, Color.black, 0f, 0f, Color.black, 3f, 1.5f), "Mat_RottingWood");
            b.CorrodedBronzeMat = SaveMat(MakeOrganicMat(orgLit, "Mat_CorrodedBronze", Hex(0x7A6248), stoneAlb, stoneNrm, 0.9f, 0.45f, 0.76f, 0.5f, Color.black, 0f, 0f, new Color(0.08f, 0.14f, 0.14f, 1f), 3.5f, 1.5f), "Mat_CorrodedBronze");
            b.MossCanopyMat = SaveMat(MakeOrganicMat(orgLit, "Mat_MossCanopy", Hex(0x27402E), mossAlb, mossNrm, 0.90f, 0.12f, 0.02f, 1.0f, Color.black, 0f, 0f, new Color(0.04f, 0.11f, 0.10f, 1f), 3.6f, 2.5f), "Mat_MossCanopy");
            b.LichenMat = SaveMat(MakeOrganicMat(orgLit, "Mat_DrapingLichen", Hex(0x5D9468), mossAlb, mossNrm, 0.5f, 0.12f, 0.0f, 1.0f, new Color(0.06f, 0.24f, 0.18f, 1f), 0.7f, 0.15f, Color.black, 3f, 1f, cullMode: 0), "Mat_DrapingLichen");
            b.MothClothMat = SaveMat(MakeOrganicMat(orgLit, "Mat_MothVelvet", Hex(0x887C72), capAlb, capNrm, 0.6f, 0.22f, 0.05f, 1.0f, new Color(0.14f, 0.26f, 0.24f, 1f), 1.0f, 0.15f, new Color(0.22f, 0.36f, 0.34f, 1f), 2.5f, 1f, cullMode: 0), "Mat_MothVelvet");
            b.MushroomStalkMat = SaveMat(MakeOrganicMat(orgLit, "Mat_MushroomStalk", Hex(0x7B7770), barkAlb, barkNrm, 0.95f, 0.20f, 0.02f, 1.0f, new Color(0.015f, 0.04f, 0.05f, 1f), 0.8f, 0.14f, new Color(0.08f, 0.20f, 0.22f, 1f), 3.2f, 1.4f), "Mat_MushroomStalk");

            // 5 Rich Moody Dark-Fantasy Jewel Mushroom Cap Materials (velvet dark crowns + electric bioluminescent Fresnel rims!)
            (string name, int hex, Color emit, Color rim)[] capDefs =
            {
                ("Mat_Cap_Amethyst", 0x3A154D, new Color(0.11f, 0.03f, 0.20f, 1f), new Color(0.68f, 0.26f, 1.18f, 1f)),
                ("Mat_Cap_Teal",     0x0C484E, new Color(0.02f, 0.18f, 0.20f, 1f), new Color(0.20f, 1.15f, 1.05f, 1f)),
                ("Mat_Cap_Crimson",  0x541028, new Color(0.18f, 0.03f, 0.08f, 1f), new Color(1.08f, 0.22f, 0.52f, 1f)),
                ("Mat_Cap_Amber",    0x7C4012, new Color(0.20f, 0.09f, 0.015f, 1f), new Color(1.18f, 0.72f, 0.22f, 1f)),
                ("Mat_Cap_Sapphire", 0x162C5E, new Color(0.04f, 0.10f, 0.26f, 1f), new Color(0.34f, 0.70f, 1.28f, 1f))
            };
            b.MushroomCapMats = new Material[capDefs.Length];
            for (int i = 0; i < capDefs.Length; i++)
            {
                var d = capDefs[i];
                b.MushroomCapMats[i] = SaveMat(MakeOrganicMat(
                    orgLit, d.name, Hex(d.hex), capAlb, capNrm,
                    1.15f, 0.50f, 0.06f, 0.90f,
                    d.emit, 1.05f + i * 0.13f, 0.18f,
                    d.rim * 0.78f, 2.7f, 1.6f), d.name);
            }

            // 3 Radiant Stained-Glass Cathedral Gill Materials (rich saturated bioluminescent glow, never washed white!)
            (string name, Color baseCol, Color hdrEmit)[] gillDefs =
            {
                ("Mat_Gills_HoneyAmber",  Hex(0x9E6424), new Color(1.25f, 0.68f, 0.16f, 1f)),
                ("Mat_Gills_CyanEmerald", Hex(0x1E7E76), new Color(0.18f, 1.18f, 1.06f, 1f)),
                ("Mat_Gills_OrchidRose",  Hex(0x882858), new Color(1.15f, 0.24f, 0.72f, 1f))
            };
            b.MushroomGillMats = new Material[gillDefs.Length];
            for (int i = 0; i < gillDefs.Length; i++)
            {
                var gd = gillDefs[i];
                var m = MakeOrganicMat(orgLit, gd.name, gd.baseCol, gillTex, capNrm, 0.4f, 0.35f, 0.0f, 0.4f, gd.hdrEmit, 1.35f + i * 0.25f, 0.20f, gd.hdrEmit * 0.25f, 2.5f, 1f, cullMode: 0);
                m.SetTexture("_EmissionMap", gillTex);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                b.MushroomGillMats[i] = SaveMat(m, gd.name);
            }

            // Ember & Arcane Rune Accent Materials (HDR Bloom accents + Baked GI emission)
            var emberMat = MakeOrganicMat(orgLit, "Mat_EmberAccent", Hex(0xF0A84E), capAlb, capNrm, 0.3f, 0.4f, 0.1f, 0.2f, new Color(2.8f, 1.55f, 0.45f, 1f), 2.2f, 0.22f, Color.black, 3f, 1f);
            emberMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            b.EmberAccentMat = SaveMat(emberMat, "Mat_EmberAccent");

            var runeMat = MakeOrganicMat(orgLit, "Mat_RuneAccent", Hex(0x52D8C8), capAlb, capNrm, 0.3f, 0.5f, 0.2f, 0.2f, new Color(0.45f, 2.35f, 2.15f, 1f), 1.6f, 0.20f, Color.black, 3f, 1f);
            runeMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            b.RuneAccentMat = SaveMat(runeMat, "Mat_RuneAccent");

            // --- Glowing Pool Water Materials ---
            Shader poolSh = RequireShader("Custom/Garden/GlowingPool");
            var tealPool = new Material(poolSh) { name = "Mat_GlowingPool_Teal" };
            tealPool.SetColor("_DeepColor", new Color(0.045f, 0.095f, 0.125f, 0.93f));
            tealPool.SetColor("_ShallowColor", new Color(0.08f, 0.26f, 0.28f, 0.86f));
            tealPool.SetColor("_GlowColor", new Color(0.24f, 1.25f, 1.12f, 1f));
            tealPool.SetColor("_SecondaryGlow", new Color(0.62f, 0.35f, 1.05f, 1f));
            tealPool.SetColor("_SkyReflectColor", new Color(0.28f, 0.22f, 0.42f, 1f));
            tealPool.SetFloat("_WaveScale", 0.26f);
            tealPool.SetFloat("_WaveSpeed", 0.42f);
            tealPool.SetFloat("_GlowStrength", 1.25f);
            b.GlowingPoolTealMat = SaveMat(tealPool, "Mat_GlowingPool_Teal");

            var violetPool = new Material(poolSh) { name = "Mat_GlowingPool_Violet" };
            violetPool.SetColor("_DeepColor", new Color(0.06f, 0.055f, 0.135f, 0.92f));
            violetPool.SetColor("_ShallowColor", new Color(0.18f, 0.14f, 0.34f, 0.85f));
            violetPool.SetColor("_GlowColor", new Color(0.75f, 0.40f, 1.35f, 1f));
            violetPool.SetColor("_SecondaryGlow", new Color(0.28f, 1.15f, 1.05f, 1f));
            violetPool.SetColor("_SkyReflectColor", new Color(0.32f, 0.20f, 0.44f, 1f));
            violetPool.SetFloat("_WaveScale", 0.30f);
            violetPool.SetFloat("_WaveSpeed", 0.38f);
            violetPool.SetFloat("_GlowStrength", 1.35f);
            b.GlowingPoolVioletMat = SaveMat(violetPool, "Mat_GlowingPool_Violet");

            // --- Volumetric Light Shafts, Valley Mist & Portal Vortexes ---
            Shader volSh = RequireShader("Custom/Garden/VolumetricFog");

            var shaftMat = new Material(volSh) { name = "Mat_VolumetricShaft" };
            shaftMat.SetColor("_Color", new Color(0.95f, 0.80f, 0.56f, 1f));
            shaftMat.SetColor("_SecondaryColor", new Color(0.36f, 0.86f, 0.80f, 1f));
            shaftMat.SetFloat("_Opacity", 0.14f);
            shaftMat.SetFloat("_FresnelPow", 1.15f);
            shaftMat.SetFloat("_ScrollSpeed", 0.22f);
            shaftMat.SetFloat("_Mode", 0f);
            shaftMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shaftMat.SetFloat("_DstBlend", (float)BlendMode.One);
            b.VolumetricShaftMat = SaveMat(shaftMat, "Mat_VolumetricShaft");

            var mistMat = new Material(volSh) { name = "Mat_VolumetricMist" };
            mistMat.SetColor("_Color", new Color(0.22f, 0.42f, 0.44f, 1f));
            mistMat.SetColor("_SecondaryColor", new Color(0.34f, 0.22f, 0.46f, 1f));
            mistMat.SetFloat("_Opacity", 0.20f);
            mistMat.SetFloat("_FresnelPow", 0.65f);
            mistMat.SetFloat("_ScrollSpeed", 0.18f);
            mistMat.SetFloat("_Mode", 1f);
            mistMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mistMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            b.VolumetricMistMat = SaveMat(mistMat, "Mat_VolumetricMist");

            var arrVortex = new Material(volSh) { name = "Mat_PortalVortex_Arrival" };
            arrVortex.SetColor("_Color", new Color(0.22f, 0.95f, 0.92f, 1f));
            arrVortex.SetColor("_SecondaryColor", new Color(0.62f, 0.24f, 1.12f, 1f));
            arrVortex.SetFloat("_Opacity", 0.88f);
            arrVortex.SetFloat("_FresnelPow", 0.25f);
            arrVortex.SetFloat("_ScrollSpeed", 0.55f);
            arrVortex.SetFloat("_Mode", 2f);
            arrVortex.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            arrVortex.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            b.PortalVortexArrivalMat = SaveMat(arrVortex, "Mat_PortalVortex_Arrival");

            var retVortex = new Material(volSh) { name = "Mat_PortalVortex_Return" };
            retVortex.SetColor("_Color", new Color(1.18f, 0.72f, 0.24f, 1f));
            retVortex.SetColor("_SecondaryColor", new Color(0.24f, 1.02f, 0.90f, 1f));
            retVortex.SetFloat("_Opacity", 0.90f);
            retVortex.SetFloat("_FresnelPow", 0.25f);
            retVortex.SetFloat("_ScrollSpeed", 0.62f);
            retVortex.SetFloat("_Mode", 2f);
            retVortex.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            retVortex.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            b.PortalVortexReturnMat = SaveMat(retVortex, "Mat_PortalVortex_Return");

            // --- Tear Waterfall Material ---
            var wfMat = new Material(RequireShader("Custom/Garden/Waterfall")) { name = "Mat_TearWaterfall" };
            wfMat.SetColor("_WaterColor", new Color(0.55f, 0.88f, 0.88f, 1f));
            wfMat.SetColor("_FoamColor", new Color(0.92f, 1.05f, 1.02f, 1f));
            wfMat.SetFloat("_Speed", 1.55f);
            wfMat.SetFloat("_Opacity", 0.68f);
            b.WaterfallMat = SaveMat(wfMat, "Mat_TearWaterfall");

            // --- Particle Materials (URP Particles/Unlit with smooth Gaussian spore halo!) ---
            Shader partSh = RequireShader("Universal Render Pipeline/Particles/Unlit");
            var spMat = new Material(partSh) { name = "Mat_ParticleSpore" };
            spMat.SetTexture("_BaseMap", sporeTex);
            spMat.SetColor("_BaseColor", Color.white);
            spMat.SetFloat("_Surface", 1f); // Transparent
            spMat.SetFloat("_Blend", 2f);   // Additive
            spMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            spMat.SetInt("_DstBlend", (int)BlendMode.One);
            spMat.SetInt("_ZWrite", 0);
            spMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            spMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            spMat.renderQueue = (int)RenderQueue.Transparent + 20;
            b.ParticleSporeMat = SaveMat(spMat, "Mat_ParticleSpore");

            var pmMat = new Material(partSh) { name = "Mat_ParticleMist" };
            pmMat.SetTexture("_BaseMap", sporeTex);
            pmMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.32f));
            pmMat.SetFloat("_Surface", 1f);
            pmMat.SetFloat("_Blend", 0f); // Alpha
            pmMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            pmMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            pmMat.SetInt("_ZWrite", 0);
            pmMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pmMat.renderQueue = (int)RenderQueue.Transparent + 15;
            b.ParticleMistMat = SaveMat(pmMat, "Mat_ParticleMist");
        }

        static Material MakeOrganicMat(
            Shader shader, string name, Color baseCol, Texture2D baseMap, Texture2D normalMap,
            float bumpScale, float smooth, float metallic, float vertColStr,
            Color emission, float pulseSpeed, float pulseAmp, Color rimColor, float rimPow,
            float tile = 1f, int cullMode = 2)
        {
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", baseCol);
            m.SetTexture("_BaseMap", baseMap);
            m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
            m.SetTexture("_BumpMap", normalMap);
            m.SetFloat("_BumpScale", bumpScale);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_VertexColorStrength", vertColStr);
            m.SetColor("_EmissionColor", emission);
            m.SetFloat("_PulseSpeed", pulseSpeed);
            m.SetFloat("_PulseAmp", pulseAmp);
            m.SetColor("_RimColor", rimColor);
            m.SetFloat("_RimPower", rimPow);
            m.SetFloat("_Cull", cullMode);
            m.enableInstancing = true;
            return m;
        }

        // =========================================================================
        // 2. URP GLOBAL POST-PROCESSING VOLUME PROFILE
        // =========================================================================
        static VolumeProfile BuildVolumeProfile()
        {
            string path = MaterialsPath + "/GardenVolumeProfile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.04f;
            bloom.intensity.value = 0.52f;
            bloom.scatter.value = 0.66f;
            bloom.tint.value = new Color(0.88f, 0.95f, 1.0f, 1f);
            bloom.highQualityFiltering.value = false; // Mobile-friendly!

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.08f;
            colorAdj.contrast.value = 16f;
            colorAdj.saturation.value = 16f;
            colorAdj.colorFilter.value = Color.white;

            var vig = profile.Add<Vignette>(true);
            vig.color.value = new Color(0.05f, 0.04f, 0.10f, 1f);
            vig.intensity.value = 0.28f;
            vig.smoothness.value = 0.46f;
            vig.rounded.value = false;

            var split = profile.Add<SplitToning>(true);
            split.shadows.value = new Color(0.18f, 0.14f, 0.28f, 1f);
            split.highlights.value = new Color(1.0f, 0.88f, 0.72f, 1f);
            split.balance.value = -10f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // =========================================================================
        // 3. ORGANIC LOW-POLY PREFABS (ALL SOLID PARTS HAVE EXACT MESHCOLLIDERS)
        // =========================================================================
        static void BuildPrefabs(GardenAssetBundle b)
        {
            // --- A. Giant Bioluminescent Parasol Mushrooms (5 jewel variants) ---
            Mesh parasolStalk = SaveMeshAsset(BuildParasolStalkMesh(), "Mesh_ParasolStalk");
            Mesh parasolCap = SaveMeshAsset(BuildParasolCapMesh(), "Mesh_ParasolCap");
            Mesh parasolGill = SaveMeshAsset(BuildParasolGillMesh(), "Mesh_ParasolGill");

            string[] names = { "Amethyst", "Teal", "Crimson", "Amber", "Sapphire" };
            int[] gillMap = { 2, 1, 2, 0, 1 };
            b.ParasolPrefabs = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                var root = new GameObject("MushroomParasol_" + names[i]);
                AddSolidPart(root.transform, "Stalk", parasolStalk, b.MushroomStalkMat);
                AddSolidPart(root.transform, "Cap", parasolCap, b.MushroomCapMats[i]);
                AddPassablePart(root.transform, "GlowingGills", parasolGill, b.MushroomGillMats[gillMap[i]], "glowing gills tucked under solid cap");
                b.ParasolPrefabs[i] = SavePrefab(root, "MushroomParasol_" + names[i]);
            }

            // --- B. Weeping Ink-Cap Bell Mushroom ---
            Mesh inkStalk = SaveMeshAsset(BuildInkCapStalkMesh(), "Mesh_InkCapStalk");
            Mesh inkBell = SaveMeshAsset(BuildInkCapBellMesh(), "Mesh_InkCapBell");
            {
                var root = new GameObject("MushroomInkCap");
                AddSolidPart(root.transform, "Stalk", inkStalk, b.MushroomStalkMat);
                AddSolidPart(root.transform, "BellCap", inkBell, b.MushroomCapMats[4]);
                b.InkCapPrefab = SavePrefab(root, "MushroomInkCap");
            }

            // --- C. Gilded Chalice / Trumpet Fungus ---
            Mesh chaliceMesh = SaveMeshAsset(BuildChaliceMesh(), "Mesh_ChaliceFungus");
            Mesh chaliceInner = SaveMeshAsset(BuildChaliceGlowCoreMesh(), "Mesh_ChaliceCore");
            {
                var root = new GameObject("MushroomChalice");
                AddSolidPart(root.transform, "Chalice", chaliceMesh, b.MushroomCapMats[3]);
                AddPassablePart(root.transform, "InnerGlow", chaliceInner, b.MushroomGillMats[0], "bioluminescent chalice glow");
                b.ChalicePrefab = SavePrefab(root, "MushroomChalice");
            }

            // --- D. Velvet Bracket / Shelf Fungus (grows on gods & ancient trees) ---
            Mesh bracketMesh = SaveMeshAsset(BuildBracketMesh(), "Mesh_BracketFungus");
            {
                var root = new GameObject("MushroomBracket");
                AddSolidPart(root.transform, "Shelf", bracketMesh, b.MushroomCapMats[1]);
                b.BracketPrefab = SavePrefab(root, "MushroomBracket");
            }

            // --- E. Pathside Glowing Lantern-Cap Guide Mushroom ---
            Mesh lanternStalk = SaveMeshAsset(BuildLanternStalkMesh(), "Mesh_LanternStalk");
            Mesh lanternCap = SaveMeshAsset(BuildLanternCapMesh(), "Mesh_LanternCap");
            Mesh lanternGill = SaveMeshAsset(BuildLanternGillMesh(), "Mesh_LanternGill");
            {
                var root = new GameObject("MushroomLanternCap");
                AddSolidPart(root.transform, "Stalk", lanternStalk, b.MushroomStalkMat);
                AddSolidPart(root.transform, "Cap", lanternCap, b.MushroomCapMats[1]);
                AddPassablePart(root.transform, "HoneyGills", lanternGill, b.MushroomGillMats[0], "glowing lantern gills");
                b.LanternCapPrefab = SavePrefab(root, "MushroomLanternCap");
            }

            // --- F. Jewel Toadstool Colony Cluster ---
            Mesh colStalk = SaveMeshAsset(BuildColonyStalksMesh(), "Mesh_ColonyStalks");
            Mesh colCaps = SaveMeshAsset(BuildColonyCapsMesh(), "Mesh_ColonyCaps");
            {
                var root = new GameObject("MushroomColony");
                AddSolidPart(root.transform, "Stalks", colStalk, b.MushroomStalkMat);
                AddSolidPart(root.transform, "Caps", colCaps, b.MushroomCapMats[2]);
                b.ColonyPrefab = SavePrefab(root, "MushroomColony");
            }

            // --- G. Ancient Gnarled Tree with Soft Mossy Canopy & Draping Lichen ---
            Mesh treeTrunk = SaveMeshAsset(BuildGnarledTreeTrunkMesh(), "Mesh_GnarledTreeTrunk");
            Mesh treeCanopy = SaveMeshAsset(BuildGnarledTreeCanopyMesh(), "Mesh_GnarledTreeCanopy");
            Mesh treeLichen = SaveMeshAsset(BuildDrapingLichenMesh(), "Mesh_DrapingLichen");
            {
                var root = new GameObject("AncientGnarledTree");
                AddSolidPart(root.transform, "GnarledTrunk", treeTrunk, b.BarkMat);
                AddPassablePart(root.transform, "MossCanopy", treeCanopy, b.MossCanopyMat, "soft overhead tree foliage");
                AddPassablePart(root.transform, "DrapingLichen", treeLichen, b.LichenMat, "soft hanging lichen tendrils");
                b.GnarledTreePrefab = SavePrefab(root, "AncientGnarledTree");
            }

            // --- H. Harp-Root Path Arch ---
            Mesh rootArch = SaveMeshAsset(BuildHarpRootArchMesh(), "Mesh_HarpRootArch");
            {
                var root = new GameObject("HarpRootArch");
                AddSolidPart(root.transform, "RootArch", rootArch, b.BarkMat);
                b.HarpRootPrefab = SavePrefab(root, "HarpRootArch");
            }

            // --- I. Smooth Eroded Mossy River Boulder ---
            Mesh boulder = SaveMeshAsset(BuildMossyBoulderMesh(), "Mesh_MossyBoulder");
            {
                var root = new GameObject("MossyBoulder");
                AddSolidPart(root.transform, "Boulder", boulder, b.GodWetStoneMat);
                b.MossyBoulderPrefab = SavePrefab(root, "MossyBoulder");
            }

            // --- J. Gothic Temple Shrine (on Aethelgard, Cernun-Vael, Ophaniel) ---
            Mesh shrineStone = SaveMeshAsset(BuildGothicShrineStoneMesh(), "Mesh_GothicShrineStone");
            Mesh ringOuter = SaveMeshAsset(BuildTorusMesh(1.65f, 0.085f, 24, 8, "Mesh_AstrolabeOuter"), "Mesh_AstrolabeOuter");
            Mesh ringInner = SaveMeshAsset(BuildTorusMesh(1.18f, 0.068f, 20, 8, "Mesh_AstrolabeInner"), "Mesh_AstrolabeInner");
            Mesh runeCore = SaveMeshAsset(BuildCrystalCoreMesh(0.42f, "Mesh_RuneCore"), "Mesh_RuneCore");
            {
                var root = new GameObject("GothicShrine");
                AddSolidPart(root.transform, "ShrineStone", shrineStone, b.AlabasterStoneMat);
                var astrolabe = new GameObject("Astrolabe");
                astrolabe.transform.SetParent(root.transform, false);
                astrolabe.transform.localPosition = new Vector3(0f, 3.85f, 0f);
                AddPassablePart(astrolabe.transform, "OuterRing", ringOuter, b.CorrodedBronzeMat, "rotating shrine astrolabe");
                var inner = AddPassablePart(astrolabe.transform, "InnerRing", ringInner, b.CorrodedBronzeMat, "rotating shrine astrolabe");
                inner.transform.localRotation = Quaternion.Euler(58f, 20f, 0f);
                AddPassablePart(astrolabe.transform, "RuneCore", runeCore, b.RuneAccentMat, "floating shrine rune core");
                b.GothicShrinePrefab = SavePrefab(root, "GothicShrine");
            }

            // --- K. Vesperhaven Organic Dry-Stone Fungal Cottage ---
            Mesh hutWall = SaveMeshAsset(BuildVesperHutWallMesh(), "Mesh_VesperHutWall");
            Mesh hutRoof = SaveMeshAsset(BuildVesperHutRoofMesh(), "Mesh_VesperHutRoof");
            Mesh hutLantern = SaveMeshAsset(BuildCrystalCoreMesh(0.28f, "Mesh_HutEmber"), "Mesh_HutEmber");
            {
                var root = new GameObject("VesperhavenHut");
                AddSolidPart(root.transform, "DryStoneWall", hutWall, b.GodWetStoneMat);
                AddSolidPart(root.transform, "BellThatchRoof", hutRoof, b.RottingWoodMat);
                var emb = AddPassablePart(root.transform, "HearthLantern", hutLantern, b.EmberAccentMat, "glowing cottage lantern ember");
                emb.transform.localPosition = new Vector3(0f, 2.3f, 2.85f);
                b.VesperHutPrefab = SavePrefab(root, "VesperhavenHut");
            }

            // --- L. PortalArrival & PortalReturn Prefabs ---
            Mesh portalStone = SaveMeshAsset(BuildPortalArchStoneMesh(), "Mesh_PortalArchStone");
            Mesh portalRoots = SaveMeshAsset(BuildPortalArchRootsMesh(), "Mesh_PortalArchRoots");
            Mesh portalVortex = SaveMeshAsset(BuildPortalVortexDiscMesh(2.05f), "Mesh_PortalVortexDisc");
            Mesh portalRingOut = SaveMeshAsset(BuildTorusMesh(2.25f, 0.08f, 28, 8, "Mesh_PortalRingOuter"), "Mesh_PortalRingOuter");
            Mesh portalRingIn = SaveMeshAsset(BuildTorusMesh(1.88f, 0.055f, 24, 8, "Mesh_PortalRingInner"), "Mesh_PortalRingInner");

            b.PortalArrivalPrefab = BuildPortalPrefab(
                "PortalArrival", false, portalStone, portalRoots, portalVortex, portalRingOut, portalRingIn,
                b.AlabasterStoneMat, b.BarkMat, b.PortalVortexArrivalMat, b.CorrodedBronzeMat,
                new Color(0.32f, 0.92f, 0.88f), 2.8f, b.ParticleSporeMat);

            b.PortalReturnPrefab = BuildPortalPrefab(
                "PortalReturn", true, portalStone, portalRoots, portalVortex, portalRingOut, portalRingIn,
                b.AlabasterStoneMat, b.BarkMat, b.PortalVortexReturnMat, b.CorrodedBronzeMat,
                new Color(1.0f, 0.78f, 0.36f), 3.4f, b.ParticleSporeMat);
        }

        static GameObject BuildPortalPrefab(
            string prefabName, bool isReturn,
            Mesh stoneMesh, Mesh rootMesh, Mesh vortexMesh, Mesh ringOutMesh, Mesh ringInMesh,
            Material stoneMat, Material barkMat, Material vortexMat, Material bronzeMat,
            Color lightCol, float lightIntensity, Material sporeMat)
        {
            var root = new GameObject(prefabName);
            AddSolidPart(root.transform, "PortalStoneArch", stoneMesh, stoneMat);
            AddSolidPart(root.transform, "IntertwinedRoots", rootMesh, barkMat);

            var vortex = AddPassablePart(root.transform, "PortalVortex", vortexMesh, vortexMat, "swirling portal energy vortex");
            vortex.transform.localPosition = new Vector3(0f, 2.65f, 0f);

            var outRing = AddPassablePart(root.transform, "OuterRuneRing", ringOutMesh, bronzeMat, "rotating portal ring");
            outRing.transform.localPosition = new Vector3(0f, 2.65f, 0f);
            outRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var inRing = AddPassablePart(root.transform, "InnerRuneRing", ringInMesh, bronzeMat, "rotating portal ring");
            inRing.transform.localPosition = new Vector3(0f, 2.65f, 0f);
            inRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.65f, 0.4f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = lightCol;
            pl.intensity = lightIntensity;
            pl.range = 18f;
            pl.shadows = LightShadows.None;
            pl.lightmapBakeType = LightmapBakeType.Realtime;

            // Gentle swirling portal motes ParticleSystem
            var psGo = new GameObject("PortalMotes");
            psGo.transform.SetParent(root.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 2.65f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 4f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(lightCol, Color.Lerp(lightCol, new Color(0.75f, 0.45f, 1f), 0.5f));
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission;
            em.rateOverTime = 12f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 2.0f;
            shape.donutRadius = 0.25f;
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;
            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = sporeMat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;

            var portal = root.AddComponent<GardenPortal>();
            portal.isReturnPortal = isReturn;
            portal.outerRing = outRing.transform;
            portal.innerRing = inRing.transform;
            portal.portalLight = pl;
            portal.baseLightIntensity = lightIntensity;

            return SavePrefab(root, prefabName);
        }

        static GameObject AddSolidPart(Transform parent, string name, Mesh mesh, Material mat)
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
            return go;
        }

        static GameObject AddPassablePart(Transform parent, string name, Mesh mesh, Material mat, string reason)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            go.AddComponent<GardenPassableTag>().reason = reason;
            return go;
        }

        static GameObject SavePrefab(GameObject tempGo, string prefabName)
        {
            string path = PrefabsPath + "/" + prefabName + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(tempGo, path);
            UnityEngine.Object.DestroyImmediate(tempGo);
            return prefab;
        }

        // =========================================================================
        // 4. ORGANIC MESH GENERATORS (ZERO CUBES / ZERO BLOCKY GEOMETRY)
        // =========================================================================

        static Mesh BuildParasolStalkMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Slender, graceful curving cathedral stalk with flared organic mycelial volva/root tendrils gripping the moss!
            Vector3[] pts =
            {
                new Vector3(0f, -0.15f, 0f),
                new Vector3(0.11f, 0.30f, 0.04f),
                new Vector3(0.05f, 0.68f, -0.04f),
                new Vector3(-0.03f, 0.98f, 0.02f)
            };
            mb.AddSplineTube(
                pts,
                t =>
                {
                    float bulb = Mathf.Exp(-t * 7.0f) * 0.13f;
                    float ring = Mathf.Exp(-Mathf.Pow((t - 0.78f) / 0.045f, 2f)) * 0.045f;
                    return Mathf.Lerp(0.145f, 0.068f, t) + bulb + ring;
                },
                16, 12,
                (t, ang) => Color.Lerp(new Color(0.36f, 0.48f, 0.40f), new Color(0.88f, 0.84f, 0.78f), GardenNoise.SmoothStep(0.0f, 0.48f, t)),
                1.5f, 5f, true,
                (t, ang, off) =>
                {
                    float flute = 1f + Mathf.Sin(ang * 7f) * 0.08f * Mathf.Exp(-t * 3.5f);
                    return off * flute;
                });

            // 4 short curving mossy mycelial root tendrils anchoring the stalk base smoothly into the forest floor
            for (int r = 0; r < 4; r++)
            {
                float a = r * Mathf.PI * 0.5f + 0.4f;
                Vector3[] rPts =
                {
                    new Vector3(Mathf.Cos(a) * 0.09f, 0.14f, Mathf.Sin(a) * 0.09f),
                    new Vector3(Mathf.Cos(a + 0.12f) * 0.22f, 0.05f, Mathf.Sin(a + 0.12f) * 0.22f),
                    new Vector3(Mathf.Cos(a + 0.24f) * 0.36f, -0.06f, Mathf.Sin(a + 0.24f) * 0.36f)
                };
                mb.AddSplineTube(rPts, t => Mathf.Lerp(0.058f, 0.018f, t), 6, 6, (t, an) => new Color(0.32f, 0.46f, 0.36f), 1f, 2f, true);
            }
            return mb.ToMesh("Mesh_ParasolStalk", true);
        }

        static Mesh BuildParasolCapMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Graceful wide sweeping gothic parasol umbrella with fleshy rolled wavy rim & pointed umbo crown
            Vector2[] profile =
            {
                new Vector2(0.06f, 0.89f),
                new Vector2(0.50f, 0.91f),
                new Vector2(0.96f, 0.94f),
                new Vector2(1.06f, 1.00f),
                new Vector2(0.92f, 1.12f),
                new Vector2(0.62f, 1.25f),
                new Vector2(0.26f, 1.36f),
                new Vector2(0.0f,  1.42f)
            };
            mb.AddLathe(
                new Vector3(-0.03f, 0f, 0.02f),
                profile, 24,
                (v, ang) => 1f + (Mathf.Sin(ang * 5f) * 0.075f + Mathf.Cos(ang * 9f) * 0.035f) * GardenNoise.SmoothStep(0.15f, 0.55f, v) * (1f - GardenNoise.SmoothStep(0.75f, 1.0f, v)),
                (v, ang) =>
                {
                    // Dark velvety crown fading to vibrant translucent bioluminescent rim
                    float crown = GardenNoise.SmoothStep(0.48f, 1.0f, v);
                    float rim = Mathf.Exp(-Mathf.Pow((v - 0.42f) / 0.16f, 2f));
                    return Color.Lerp(new Color(0.68f, 0.66f, 0.76f), new Color(1.18f, 1.12f, 1.22f), rim) * Mathf.Lerp(0.92f, 0.58f, crown);
                },
                3f, 2f, false);
            return mb.ToMesh("Mesh_ParasolCap", true);
        }

        static Mesh BuildParasolGillMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] profile =
            {
                new Vector2(0.07f, 0.875f),
                new Vector2(0.55f, 0.90f),
                new Vector2(0.96f, 0.94f)
            };
            mb.AddLathe(
                new Vector3(-0.03f, 0f, 0.02f),
                profile, 24,
                (v, ang) => 1f + Mathf.Sin(ang * 5f) * 0.06f * v,
                (v, ang) => Color.white,
                1f, 1f, true);
            return mb.ToMesh("Mesh_ParasolGill", true);
        }

        static Mesh BuildInkCapStalkMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[] pts =
            {
                new Vector3(0f, -0.08f, 0f),
                new Vector3(0.08f, 0.36f, 0.03f),
                new Vector3(0.18f, 0.76f, 0.01f),
                new Vector3(0.24f, 0.96f, 0f)
            };
            mb.AddSplineTube(pts, t => Mathf.Lerp(0.085f, 0.042f, t), 10, 8, (t, a) => Color.Lerp(new Color(0.65f, 0.70f, 0.65f), Color.white, t), 1f, 4f, true);
            return mb.ToMesh("Mesh_InkCapStalk", true);
        }

        static Mesh BuildInkCapBellMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] prof =
            {
                new Vector2(0.42f, 0.54f),
                new Vector2(0.36f, 0.68f),
                new Vector2(0.28f, 0.88f),
                new Vector2(0.18f, 1.06f),
                new Vector2(0.08f, 1.18f),
                new Vector2(0.0f,  1.22f)
            };
            mb.AddLathe(
                new Vector3(0.24f, 0f, 0f), prof, 18,
                (v, ang) => 1f + Mathf.Sin(ang * 12f) * 0.09f * (1f - v),
                (v, ang) => Color.Lerp(new Color(1.15f, 1.08f, 1.25f), new Color(0.65f, 0.62f, 0.78f), v),
                2f, 2f, true);
            return mb.ToMesh("Mesh_InkCapBell", true);
        }

        static Mesh BuildChaliceMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] prof =
            {
                new Vector2(0.0f,  0.0f),
                new Vector2(0.16f, 0.02f),
                new Vector2(0.11f, 0.28f),
                new Vector2(0.26f, 0.58f),
                new Vector2(0.58f, 0.86f),
                new Vector2(0.72f, 0.98f),
                new Vector2(0.60f, 1.00f),
                new Vector2(0.28f, 0.72f),
                new Vector2(0.0f,  0.54f)
            };
            mb.AddLathe(
                Vector3.zero, prof, 18,
                (v, ang) => 1f + Mathf.Sin(ang * 6f) * 0.06f * GardenNoise.SmoothStep(0.3f, 0.7f, v),
                (v, ang) => Color.Lerp(new Color(0.75f, 0.70f, 0.68f), new Color(1.12f, 1.04f, 0.92f), GardenNoise.SmoothStep(0.4f, 0.9f, v)),
                2f, 2f, false);
            return mb.ToMesh("Mesh_ChaliceFungus", true);
        }

        static Mesh BuildChaliceGlowCoreMesh()
        {
            var mb = new SmoothMeshBuilder();
            mb.AddDisplacedSphere(new Vector3(0f, 0.74f, 0f), new Vector3(0.42f, 0.14f, 0.42f), 14, 8, null, u => Color.white, Mathf.PI, 1f);
            return mb.ToMesh("Mesh_ChaliceCore", true);
        }

        static Mesh BuildBracketMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Half-fan velvet shelf fungus extending out along +Z with scalloped edge
            mb.AddDisplacedSphere(
                new Vector3(0f, 0f, 0.45f),
                new Vector3(1.1f, 0.24f, 0.85f),
                18, 10,
                local =>
                {
                    float ang = Mathf.Atan2(local.z, local.x);
                    float scallop = 1f + Mathf.Sin(ang * 7f) * 0.09f;
                    float y = local.y > 0 ? local.y * 0.85f : local.y * 0.55f;
                    return new Vector3(local.x * scallop, y + (local.x * local.x + local.z * local.z) * 0.06f, local.z * scallop);
                },
                unit => Color.Lerp(new Color(0.62f, 0.76f, 0.70f), new Color(1.08f, 1.05f, 0.98f), GardenNoise.SmoothStep(-0.3f, 0.8f, unit.z)),
                Mathf.PI, 2f);
            return mb.ToMesh("Mesh_BracketFungus", true);
        }

        static Mesh BuildLanternStalkMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[] pts =
            {
                new Vector3(0f, -0.05f, 0f),
                new Vector3(0.06f, 0.42f, 0.02f),
                new Vector3(0.02f, 0.86f, 0f)
            };
            mb.AddSplineTube(pts, t => Mathf.Lerp(0.11f, 0.06f, t), 10, 9, (t, a) => Color.white, 1f, 3f, true);
            return mb.ToMesh("Mesh_LanternStalk", true);
        }

        static Mesh BuildLanternCapMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] prof =
            {
                new Vector2(0.08f, 0.76f),
                new Vector2(0.56f, 0.78f),
                new Vector2(0.62f, 0.86f),
                new Vector2(0.46f, 1.06f),
                new Vector2(0.18f, 1.24f),
                new Vector2(0.0f,  1.30f)
            };
            mb.AddLathe(new Vector3(0.02f, 0f, 0f), prof, 18, (v, a) => 1f + Mathf.Sin(a * 6f) * 0.04f, (v, a) => Color.white, 2f, 2f, false);
            return mb.ToMesh("Mesh_LanternCap", true);
        }

        static Mesh BuildLanternGillMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] prof = { new Vector2(0.08f, 0.73f), new Vector2(0.56f, 0.77f) };
            mb.AddLathe(new Vector3(0.02f, 0f, 0f), prof, 18, null, (v, a) => Color.white, 1f, 1f, true);
            return mb.ToMesh("Mesh_LanternGill", true);
        }

        static Mesh BuildColonyStalksMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[] offsets = { new Vector3(-0.34f, 0f, -0.10f), new Vector3(0.04f, 0f, 0.26f), new Vector3(0.32f, 0f, -0.14f) };
            float[] hs = { 0.62f, 0.92f, 0.48f };
            for (int c = 0; c < 3; c++)
            {
                Vector3 o = offsets[c];
                float h = hs[c];
                mb.AddSplineTube(
                    new[] { o + new Vector3(0f, -0.05f, 0f), o + new Vector3(o.x * 0.25f, h * 0.55f, o.z * 0.25f), o + new Vector3(o.x * 0.4f, h, o.z * 0.4f) },
                    t => Mathf.Lerp(0.085f, 0.045f, t), 8, 8, (t, a) => Color.white, 1f, 2f, true);
            }
            return mb.ToMesh("Mesh_ColonyStalks", true);
        }

        static Mesh BuildColonyCapsMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[] centers = { new Vector3(-0.47f, 0.62f, -0.14f), new Vector3(0.06f, 0.92f, 0.36f), new Vector3(0.45f, 0.48f, -0.20f) };
            float[] rs = { 0.28f, 0.36f, 0.24f };
            for (int c = 0; c < 3; c++)
            {
                mb.AddDisplacedSphere(centers[c], new Vector3(rs[c], rs[c] * 0.54f, rs[c]), 14, 9, null, u => Color.white, Mathf.PI, 2f);
            }
            return mb.ToMesh("Mesh_ColonyCaps", true);
        }

        static Mesh BuildGnarledTreeTrunkMesh()
        {
            var mb = new SmoothMeshBuilder();
            var rng = new System.Random(101);
            Vector3[] trunkPts =
            {
                new Vector3(0f, -1.25f, 0f),
                new Vector3(0.35f, 3.2f, 0.25f),
                new Vector3(-0.22f, 6.8f, 0.55f),
                new Vector3(0.42f, 10.6f, 0.32f),
                new Vector3(0.15f, 14.2f, -0.18f)
            };
            mb.AddSplineTube(
                trunkPts,
                t =>
                {
                    float flare = Mathf.Exp(-t * 7.5f) * 0.95f;
                    return Mathf.Lerp(1.05f, 0.24f, Mathf.Pow(t, 0.72f)) + flare * 0.55f;
                },
                16, 10,
                (t, ang) => Color.Lerp(new Color(0.55f, 0.68f, 0.52f), new Color(0.86f, 0.80f, 0.74f), GardenNoise.SmoothStep(0.0f, 0.35f, t)),
                2f, 6f, true,
                (t, ang, off) => off * (1f + Mathf.Sin(t * 18f + ang * 3f) * 0.12f));

            // 4 flaring buttress roots gripping the earth
            for (int r = 0; r < 4; r++)
            {
                float a = r * Mathf.PI * 0.5f + 0.3f;
                float len = 2.8f + (float)rng.NextDouble() * 1.4f;
                Vector3[] rPts =
                {
                    new Vector3(Mathf.Cos(a) * 0.45f, 2.2f, Mathf.Sin(a) * 0.45f),
                    new Vector3(Mathf.Cos(a) * len * 0.55f, 0.85f, Mathf.Sin(a) * len * 0.55f),
                    new Vector3(Mathf.Cos(a + 0.2f) * len, -1.35f, Mathf.Sin(a + 0.2f) * len)
                };
                mb.AddSplineTube(rPts, t => Mathf.Lerp(0.42f, 0.14f, t), 8, 7, (t, an) => new Color(0.62f, 0.72f, 0.56f), 1f, 3f, true);
            }

            // 4 crooked upper bough limbs
            for (int b = 0; b < 4; b++)
            {
                float a = b * Mathf.PI * 0.5f + 0.65f;
                Vector3 start = GardenNoise.CatmullRom(trunkPts, 0.62f + b * 0.08f);
                float reach = 3.8f + (b % 2) * 1.4f;
                Vector3 mid = start + new Vector3(Mathf.Cos(a) * reach * 0.5f, 1.4f, Mathf.Sin(a) * reach * 0.5f);
                Vector3 tip = start + new Vector3(Mathf.Cos(a + 0.25f) * reach, 2.5f, Mathf.Sin(a + 0.25f) * reach);
                mb.AddSplineTube(new[] { start, mid, tip }, t => Mathf.Lerp(0.32f, 0.10f, t), 8, 7, (t, an) => new Color(0.82f, 0.78f, 0.72f), 1f, 3f, true);
            }
            return mb.ToMesh("Mesh_GnarledTreeTrunk", true);
        }

        static Mesh BuildGnarledTreeCanopyMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector3[] centers =
            {
                new Vector3(0.1f, 15.2f, 0f),
                new Vector3(3.4f, 13.4f, 2.4f),
                new Vector3(-3.2f, 13.8f, 2.2f),
                new Vector3(-2.8f, 13.2f, -2.8f),
                new Vector3(3.0f, 12.8f, -2.6f)
            };
            float[] rads = { 4.2f, 3.4f, 3.6f, 3.2f, 3.5f };
            for (int i = 0; i < centers.Length; i++)
            {
                int idx = i;
                mb.AddDisplacedSphere(
                    centers[i], new Vector3(rads[i] * 1.25f, rads[i] * 0.58f, rads[i] * 1.2f),
                    12, 8,
                    local =>
                    {
                        float n = 1f + GardenNoise.Fbm(local.x * 0.45f + idx * 3f, local.z * 0.45f, 2) * 0.28f;
                        return local * n;
                    },
                    unit => Color.Lerp(new Color(0.45f, 0.58f, 0.50f), new Color(0.88f, 0.98f, 0.85f), unit.y * 0.5f + 0.5f),
                    Mathf.PI, 2f);
            }
            return mb.ToMesh("Mesh_GnarledTreeCanopy", true);
        }

        static Mesh BuildDrapingLichenMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Graceful thin tapered hanging organic moss tendrils from the boughs (smooth tubes, zero flat square cards!)
            for (int i = 0; i < 10; i++)
            {
                float a = i * (Mathf.PI * 2f / 10f) + 0.2f;
                float r = 2.6f + (i % 3) * 1.1f;
                float topY = 12.6f + (i % 2) * 1.1f;
                float len = 2.4f + (i % 4) * 0.85f;
                Vector3 top = new Vector3(Mathf.Cos(a) * r, topY, Mathf.Sin(a) * r);
                Vector3 mid = top + new Vector3(Mathf.Sin(i) * 0.25f, -len * 0.5f, Mathf.Cos(i) * 0.25f);
                Vector3 bot = top + new Vector3(-Mathf.Sin(i) * 0.18f, -len, Mathf.Cos(i) * 0.18f);
                mb.AddSplineTube(new[] { top, mid, bot }, t => Mathf.Lerp(0.11f, 0.02f, t), 5, 5, (t, an) => Color.Lerp(new Color(0.82f, 0.96f, 0.78f), new Color(0.55f, 0.82f, 0.72f), t), 1f, 2f, false);
            }
            return mb.ToMesh("Mesh_DrapingLichen", true);
        }

        static Mesh BuildHarpRootArchMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Two intertwined curving mossy root arches spanning 6.4m wide and 4.4m tall — walkable right underneath!
            Vector3[] mainArch =
            {
                new Vector3(-3.3f, -0.45f, 0f),
                new Vector3(-2.3f, 2.8f, 0.35f),
                new Vector3(0f, 4.35f, 0f),
                new Vector3(2.3f, 2.8f, -0.35f),
                new Vector3(3.3f, -0.45f, 0f)
            };
            mb.AddSplineTube(mainArch, t => 0.34f + Mathf.Abs(t - 0.5f) * 0.28f, 18, 9, (t, a) => Color.Lerp(new Color(0.62f, 0.76f, 0.58f), new Color(0.88f, 0.80f, 0.72f), 1f - Mathf.Abs(t - 0.5f) * 1.5f), 1.5f, 5f, true);

            Vector3[] twinArch =
            {
                new Vector3(-2.9f, -0.4f, 0.65f),
                new Vector3(-1.6f, 3.2f, -0.28f),
                new Vector3(0.4f, 4.05f, 0.38f),
                new Vector3(2.1f, 2.2f, 0.55f),
                new Vector3(2.9f, -0.4f, 0.35f)
            };
            mb.AddSplineTube(twinArch, t => 0.20f + Mathf.Abs(t - 0.5f) * 0.16f, 16, 8, (t, a) => new Color(0.75f, 0.78f, 0.66f), 1f, 4f, true);
            return mb.ToMesh("Mesh_HarpRootArch", true);
        }

        static Mesh BuildMossyBoulderMesh()
        {
            var mb = new SmoothMeshBuilder();
            mb.AddDisplacedSphere(
                new Vector3(0f, 0.32f, 0f),
                new Vector3(1.18f, 0.68f, 1.0f),
                16, 12,
                local =>
                {
                    float d = 1f + GardenNoise.Fbm(local.x * 1.15f + 2.1f, local.z * 1.15f + local.y * 1.1f, 3) * 0.26f;
                    return local * d;
                },
                unit => Color.Lerp(new Color(0.58f, 0.62f, 0.66f), new Color(0.28f, 0.45f, 0.28f), GardenNoise.SmoothStep(0.1f, 0.75f, unit.y)),
                Mathf.PI, 2f);
            return mb.ToMesh("Mesh_MossyBoulder", true);
        }

        static Mesh BuildGothicShrineStoneMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Smooth round stepped dais plinth (easy walk-on step!)
            Vector2[] plinth =
            {
                new Vector2(0f, -0.25f),
                new Vector2(4.4f, -0.25f),
                new Vector2(4.1f, 0.16f),
                new Vector2(3.5f, 0.28f),
                new Vector2(3.2f, 0.52f),
                new Vector2(0f, 0.54f)
            };
            mb.AddLathe(Vector3.zero, plinth, 22, (v, a) => 1f + Mathf.Sin(a * 6f) * 0.02f, (v, a) => Color.Lerp(new Color(0.32f, 0.48f, 0.34f), new Color(0.84f, 0.84f, 0.86f), v), 3f, 2f, false);

            // 4 Curved Gothic stone lancet arches radiating around the astrolabe
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f;
                float rad = ang * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(rad) * 1.85f, 0.45f, Mathf.Cos(rad) * 1.85f);
                mb.AddGothicArch(p, ang, 3.3f, 5.4f, 0.24f, new Color(0.84f, 0.84f, 0.86f), new Color(0.28f, 0.44f, 0.30f));
            }
            return mb.ToMesh("Mesh_GothicShrineStone", true);
        }

        static Mesh BuildVesperHutWallMesh()
        {
            var mb = new SmoothMeshBuilder();
            Vector2[] prof =
            {
                new Vector2(0f, -0.2f),
                new Vector2(2.75f, -0.2f),
                new Vector2(2.60f, 1.0f),
                new Vector2(2.42f, 2.2f),
                new Vector2(2.26f, 3.1f),
                new Vector2(0f, 3.15f)
            };
            mb.AddLathe(Vector3.zero, prof, 18, (v, a) => 1f + GardenNoise.Fbm(Mathf.Cos(a) * 1.8f, v * 3f + Mathf.Sin(a) * 1.8f, 2) * 0.06f,
                (v, a) => Color.Lerp(new Color(0.30f, 0.45f, 0.30f), new Color(0.76f, 0.78f, 0.80f), GardenNoise.SmoothStep(0.0f, 0.65f, v)), 4f, 2f, false);
            return mb.ToMesh("Mesh_VesperHutWall", true);
        }

        static Mesh BuildVesperHutRoofMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Sagging organic bell-curved fungal thatch roof
            Vector2[] prof =
            {
                new Vector2(2.10f, 2.85f),
                new Vector2(3.55f, 2.95f),
                new Vector2(3.25f, 3.45f),
                new Vector2(2.15f, 4.55f),
                new Vector2(1.10f, 5.80f),
                new Vector2(0.35f, 6.75f),
                new Vector2(0.0f,  7.15f)
            };
            mb.AddLathe(Vector3.zero, prof, 20, (v, a) => 1f + Mathf.Sin(a * 7f) * 0.04f * (1f - v),
                (v, a) => Color.Lerp(new Color(0.45f, 0.56f, 0.42f), new Color(0.84f, 0.74f, 0.64f), v), 3f, 3f, false);
            return mb.ToMesh("Mesh_VesperHutRoof", true);
        }

        static Mesh BuildPortalArchStoneMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Smooth circular stepped arrival dais (max step 0.24m)
            Vector2[] dais =
            {
                new Vector2(0f, -0.35f),
                new Vector2(4.2f, -0.35f),
                new Vector2(4.0f, 0.08f),
                new Vector2(3.3f, 0.22f),
                new Vector2(0f, 0.24f)
            };
            mb.AddLathe(Vector3.zero, dais, 24, (v, a) => 1f + Mathf.Sin(a * 8f) * 0.015f,
                (v, a) => Color.Lerp(new Color(0.28f, 0.46f, 0.36f), new Color(0.84f, 0.86f, 0.90f), v), 3f, 2f, false);

            // Outer & inner paired curved Gothic moonstone ribs framing the swirling portal vortex
            mb.AddGothicArch(new Vector3(0f, 0.15f, 0f), 0f, 4.6f, 5.8f, 0.34f, new Color(0.86f, 0.88f, 0.92f), new Color(0.28f, 0.48f, 0.42f));
            mb.AddGothicArch(new Vector3(0f, 0.15f, 0f), 0f, 4.0f, 5.2f, 0.18f, new Color(0.68f, 0.86f, 0.86f), new Color(0.32f, 0.52f, 0.48f));
            return mb.ToMesh("Mesh_PortalArchStone", true);
        }

        static Mesh BuildPortalArchRootsMesh()
        {
            var mb = new SmoothMeshBuilder();
            // Ancient gnarled mycelial roots twining organically around both sides of the portal arch
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3[] rPts =
                {
                    new Vector3(s * 3.8f, -0.25f, 0.95f),
                    new Vector3(s * 2.6f, 1.4f, -0.45f),
                    new Vector3(s * 2.3f, 3.1f, 0.42f),
                    new Vector3(s * 1.1f, 5.0f, -0.22f),
                    new Vector3(0f, 5.95f, 0.12f)
                };
                mb.AddSplineTube(rPts, t => Mathf.Lerp(0.36f, 0.12f, t), 16, 8, (t, a) => Color.Lerp(new Color(0.55f, 0.70f, 0.56f), new Color(0.86f, 0.78f, 0.68f), t), 1f, 5f, true);
            }
            return mb.ToMesh("Mesh_PortalArchRoots", true);
        }

        static Mesh BuildPortalVortexDiscMesh(float radius)
        {
            var mb = new SmoothMeshBuilder();
            int segs = 28;
            int center = mb.AddVertex(Vector3.zero, new Vector2(0.5f, 0.5f), Color.white);
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                // Slightly pointed Gothic vesica/oval shape matching the stone lancet arch!
                float rx = ca * radius * 0.92f;
                float ry = sa * radius * 1.12f;
                mb.AddVertex(new Vector3(rx, ry, 0f), new Vector2(ca * 0.5f + 0.5f, sa * 0.5f + 0.5f), Color.white);
            }
            for (int i = 0; i < segs; i++)
            {
                mb.AddTri(center, center + 1 + i, center + 2 + i);
                mb.AddTri(center, center + 2 + i, center + 1 + i);
            }
            return mb.ToMesh("Mesh_PortalVortexDisc", false);
        }

        static Mesh BuildTorusMesh(float majorR, float minorR, int majSegs, int minSegs, string name)
        {
            var mb = new SmoothMeshBuilder();
            mb.AddTorus(Vector3.zero, Quaternion.identity, majorR, minorR, majSegs, minSegs, Color.white);
            return mb.ToMesh(name, false);
        }

        static Mesh BuildCrystalCoreMesh(float radius, string name)
        {
            var mb = new SmoothMeshBuilder();
            mb.AddDisplacedSphere(Vector3.zero, new Vector3(radius * 0.78f, radius * 1.25f, radius * 0.78f), 10, 8, null, u => Color.white, Mathf.PI, 1f);
            return mb.ToMesh(name, false);
        }

        public static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
#endif
