#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere.Realms.DrownedCathedral.Editor
{
    /// <summary>
    /// Deterministic Unity Editor builder for The Drowned Cathedral realm.
    /// Generates all procedural textures, smooth low-poly meshes, URP materials, VolumeProfile,
    /// prefabs, and DrownedCathedral.unity strictly inside Assets/Realms/DrownedCathedral/.
    /// </summary>
    public static class DrownedSceneBuilder
    {
        const string RootDir   = "Assets/Realms/DrownedCathedral";
        const string TexDir    = RootDir + "/Textures";
        const string MatDir    = RootDir + "/Materials";
        const string MeshDir   = RootDir + "/Meshes";
        const string PrefabDir = RootDir + "/Prefabs";
        const string ScenePath = RootDir + "/DrownedCathedral.unity";

        struct MatBundle
        {
            public Material Sky;
            public Material CathedralStone;
            public Material NaveMosaic;
            public Material CryptStone;
            public Material BellBronze;
            public Material OrganSilver;
            public Material PortalStone;
            public Material Water;
            public Material StainedGlass;
            public Material LightShaft;
            public Material PortalVortex;
            public Material ChoirOrb;
            public Material EchoMote;
            public Material AbyssalShade;
            public Material RelicCrystal;
            public Material GlowRing;
        }

        [MenuItem("Elsewhere/Realms/Build Drowned Cathedral")]
        public static void BuildAllAndSave()
        {
            Directory.CreateDirectory(RootDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(PrefabDir);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var textures = DrownedTextureFactory.GenerateAll(TexDir);
            var meshes   = DrownedMeshFactory.GenerateAll(MeshDir);
            var mats     = BuildMaterials(textures);
            var volume   = BuildVolumeProfile();

            // Save key reusable prefabs so the realm follows clean Unity prefab craft
            var pfPier   = SavePrefab("PF_GothicPier", CreatePierObject(meshes, mats));
            var pfBell   = SavePrefab("PF_SubmergedBell", CreateBellObject(meshes, mats));
            var pfPew    = SavePrefab("PF_CurvedStonePew", CreateSimpleMeshObject("PF_CurvedStonePew", meshes.CurvedPew, mats.CathedralStone, true));
            var pfShard  = SavePrefab("PF_BrokenGlassShard", CreateSimpleMeshObject("PF_BrokenGlassShard", meshes.BrokenGlassShard, mats.StainedGlass, true));
            var pfPortal = SavePrefab("PF_GatewayReturnArch", CreatePortalArchObject(meshes, mats));

            // Create fresh scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureRenderSettings(mats.Sky);

            // Root container for clean hierarchy and ColliderAudit
            var realmRoot = new GameObject("DrownedCathedralRoot");
            var controller = realmRoot.AddComponent<DrownedCathedralController>();
            var audioSys   = realmRoot.AddComponent<DrownedAudio>();
            var idleLoop   = realmRoot.AddComponent<DrownedIdleChoirLoop>();

            controller.skyboxMaterial = mats.Sky;
            controller.drownedAudio   = audioSys;
            controller.idleLoop       = idleLoop;

            idleLoop.orbMesh       = meshes.ChoirOrb;
            idleLoop.shadeMesh     = meshes.AbyssalShade;
            idleLoop.orbMaterial   = mats.ChoirOrb;
            idleLoop.shadeMaterial = mats.AbyssalShade;
            idleLoop.echoMaterial  = mats.EchoMote;

            // Global URP Post-Processing Volume (rich psychedelic bloom + ACES tonemapping + vignette)
            var volGo = new GameObject("DrownedGlobalVolume");
            volGo.transform.SetParent(realmRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 12f;
            vol.sharedProfile = volume;

            // Lighting: Ultraviolet slanted cathedral key light + deep plum fill
            var keyLightGo = new GameObject("KeyVioletLight");
            keyLightGo.transform.SetParent(realmRoot.transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(36f, -34f, 0f);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = DrownedPalette.VioletKey;
            keyLight.intensity = 1.65f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.78f;
            keyLight.shadowBias = 0.04f;
            keyLight.shadowNormalBias = 0.35f;
            controller.keyVioletLight = keyLight;

            var fillLightGo = new GameObject("AbyssalTealRimLight");
            fillLightGo.transform.SetParent(realmRoot.transform, false);
            fillLightGo.transform.rotation = Quaternion.Euler(22f, 148f, 0f);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = DrownedPalette.BiolumeTeal;
            fillLight.intensity = 0.55f;
            fillLight.shadows = LightShadows.None;

            // =========================================================================
            // 1. TERRAIN, FLOODED FLOOR, WATER & OUTER BASALT CLIFFS
            // =========================================================================
            var envRoot = MakeGroup(realmRoot.transform, "Environment");

            var floorGo = CreateSimpleMeshObject("NaveBasinFloor", meshes.NaveFloor, mats.NaveMosaic, true);
            floorGo.transform.SetParent(envRoot, false);
            floorGo.isStatic = true;

            var waterGo = CreateSimpleMeshObject("FloodedNaveWater", meshes.WaterSurface, mats.Water, false);
            waterGo.transform.SetParent(envRoot, false);
            waterGo.transform.position = new Vector3(0f, 0.42f, 0f);
            waterGo.AddComponent<DrownedPassable>().reason = "wadeable flooded cathedral nave water";

            var cliffGo = CreateSimpleMeshObject("OuterBasaltRuins", meshes.OuterBasaltShell, mats.CathedralStone, true);
            cliffGo.transform.SetParent(envRoot, false);
            cliffGo.isStatic = true;

            // Dry curved stepping dais medallions along the flooded central promenade
            Vector3[] steppingPos =
            {
                new Vector3(0f, 0.34f, -15.5f),
                new Vector3(-1.4f, 0.34f, -9.2f),
                new Vector3(1.5f, 0.34f, -2.8f),
                new Vector3(-6.2f, 0.36f, 6.5f),
                new Vector3(6.2f, 0.36f, 9.8f),
                new Vector3(-1.8f, 0.34f, 22.8f),
                new Vector3(0.4f, 0.36f, 28.5f)
            };
            for (int i = 0; i < steppingPos.Length; i++)
            {
                var step = CreateSimpleMeshObject("SteppingDais_" + i, meshes.SteppingDais, mats.NaveMosaic, true);
                step.transform.SetParent(envRoot, false);
                step.transform.position = steppingPos[i];
                step.isStatic = true;
            }

            // =========================================================================
            // 2. GATEWAY ENTRY (RealmArrival) & CLEAR EXIT ARCH (RealmReturn)
            // =========================================================================
            var arrivalGo = new GameObject("RealmArrival");
            arrivalGo.transform.SetParent(realmRoot.transform, false);
            arrivalGo.transform.position = new Vector3(0f, 1.82f, -25.8f);
            arrivalGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f); // faces +Z straight down the nave!
            controller.realmArrival = arrivalGo.transform;

            var returnGo = (GameObject)PrefabUtility.InstantiatePrefab(pfPortal, realmRoot.transform);
            returnGo.name = "RealmReturn";
            returnGo.transform.position = new Vector3(0f, 1.60f, -32.2f);
            returnGo.transform.rotation = Quaternion.identity;
            controller.realmReturnMarker = returnGo.GetComponent<DrownedPortalMarker>();

            // =========================================================================
            // 3. GOTHIC NAVE ARCHITECTURE (PIERS, POINTED ARCHES, BROKEN VAULTS, WINDOWS)
            // =========================================================================
            var archRoot = MakeGroup(realmRoot.transform, "GothicArchitecture");
            float[] bayZ = { -22f, -13f, -4f, 5f, 14f, 23f, 32f };
            float pierX = 9.4f;

            for (int i = 0; i < bayZ.Length; i++)
            {
                float z = bayZ[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * pierX;
                    float y = DrownedMeshFactory.NaveHeight(x, z) - 0.55f;
                    var pier = (GameObject)PrefabUtility.InstantiatePrefab(pfPier, archRoot);
                    pier.name = $"GothicPier_{(side < 0 ? "W" : "E")}_{i}";
                    pier.transform.position = new Vector3(x, y, z);
                    pier.isStatic = true;

                    // Outer aisle wall buttress piers with broken stained-glass lancets
                    float outerX = side * 16.2f;
                    float outerY = DrownedMeshFactory.NaveHeight(outerX, z) - 0.5f;
                    var outerPier = (GameObject)PrefabUtility.InstantiatePrefab(pfPier, archRoot);
                    outerPier.name = $"AisleButtress_{(side < 0 ? "W" : "E")}_{i}";
                    outerPier.transform.position = new Vector3(outerX, outerY, z);
                    outerPier.transform.localScale = new Vector3(0.85f, 0.88f, 0.85f);
                    outerPier.isStatic = true;

                    // Side arcade longitudinal pointed arches between consecutive bays
                    if (i < bayZ.Length - 1)
                    {
                        float midZ = (z + bayZ[i + 1]) * 0.5f;
                        var arcadeArch = CreateSimpleMeshObject($"ArcadeArch_{(side < 0 ? "W" : "E")}_{i}", meshes.PointedArchRib, mats.CathedralStone, true);
                        arcadeArch.transform.SetParent(archRoot, false);
                        arcadeArch.transform.position = new Vector3(x, 11.4f, midZ);
                        arcadeArch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                        arcadeArch.transform.localScale = new Vector3(1.18f, 1.05f, 1.0f);
                        arcadeArch.isStatic = true;

                        // Broken stained-glass lancet windows along the outer aisle bays
                        var lancet = CreateSimpleMeshObject($"LancetWindow_{(side < 0 ? "W" : "E")}_{i}", meshes.LancetFrame, mats.CathedralStone, true);
                        lancet.transform.SetParent(archRoot, false);
                        lancet.transform.position = new Vector3(outerX, 2.6f, midZ);
                        lancet.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                        lancet.isStatic = true;

                        // Jagged broken stained-glass shards remaining inside each lancet window!
                        for (int s = 0; s < 3; s++)
                        {
                            var shard = (GameObject)PrefabUtility.InstantiatePrefab(pfShard, archRoot);
                            shard.name = $"LancetGlassShard_{(side < 0 ? "W" : "E")}_{i}_{s}";
                            float sy = 3.2f + s * 2.25f + ((i + s) % 2) * 0.45f;
                            float sz = midZ + (s - 1) * 0.88f;
                            shard.transform.position = new Vector3(outerX - side * 0.12f, sy, sz);
                            shard.transform.rotation = Quaternion.Euler(0f, 90f, (s - 1) * 19f + (i % 3) * 8f);
                            shard.transform.localScale = new Vector3(0.95f, 1.15f - s * 0.14f, 1f);
                            shard.isStatic = true;
                        }
                    }
                }

                // Overhead nave transverse vault ribs (leave bays 2 and 4 dramatically broken open to violet sky!)
                if (i != 2 && i != 4)
                {
                    var vault = CreateSimpleMeshObject($"NaveVaultRib_{i}", meshes.VaultRibSpan, mats.CathedralStone, true);
                    vault.transform.SetParent(archRoot, false);
                    vault.transform.position = new Vector3(0f, 13.6f, z);
                    vault.isStatic = true;
                }
            }

            // Volumetric violet god-rays streaming down through the shattered ceiling & side lancets
            var shaftsRoot = MakeGroup(realmRoot.transform, "VioletLightShafts");
            Vector3[] shaftPositions =
            {
                new Vector3(-7.5f, 0.2f, -10f),
                new Vector3(6.8f,  0.2f, -1f),
                new Vector3(-4.2f, 0.2f, 10.5f),
                new Vector3(5.2f,  0.2f, 18.5f),
                new Vector3(0.0f,  1.2f, 35.0f)
            };
            for (int i = 0; i < shaftPositions.Length; i++)
            {
                var shaft = CreateSimpleMeshObject("VioletLightShaft_" + i, meshes.LightShaft, mats.LightShaft, false);
                shaft.transform.SetParent(shaftsRoot, false);
                shaft.transform.position = shaftPositions[i];
                shaft.transform.rotation = Quaternion.Euler(18f, -26f + i * 7f, -22f + (i % 2) * 44f);
                shaft.AddComponent<DrownedPassable>().reason = "volumetric violet cathedral light shaft";
            }

            // Fallen glowing stained-glass shards jutting out of the flooded nave floor
            Vector3[] fallenGlassPos =
            {
                new Vector3(-11.2f, 0.15f, -7.5f),
                new Vector3(11.4f,  0.18f, -2.0f),
                new Vector3(-10.8f, 0.12f, 11.2f),
                new Vector3(10.6f,  0.20f, 16.4f),
                new Vector3(-5.8f,  0.65f, 31.2f),
                new Vector3(4.9f,   0.72f, 33.4f)
            };
            for (int i = 0; i < fallenGlassPos.Length; i++)
            {
                var fg = (GameObject)PrefabUtility.InstantiatePrefab(pfShard, archRoot);
                fg.name = "FallenStainedGlass_" + i;
                fg.transform.position = fallenGlassPos[i];
                fg.transform.rotation = Quaternion.Euler(28f + i * 9f, i * 54f, -18f + (i % 2) * 36f);
                fg.transform.localScale = Vector3.one * (0.85f + (i % 3) * 0.22f);
                fg.isStatic = true;
            }

            // Half-submerged curved gothic pews along both sides of the flooded nave
            var pewsRoot = MakeGroup(realmRoot.transform, "FloodedPews");
            float[] pewZ = { -14f, -8.5f, -3f, 20.5f, 25.5f };
            for (int i = 0; i < pewZ.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * 5.6f;
                    float py = DrownedMeshFactory.NaveHeight(px, pewZ[i]) - 0.08f;
                    var pew = (GameObject)PrefabUtility.InstantiatePrefab(pfPew, pewsRoot);
                    pew.name = $"CurvedPew_{(side < 0 ? "W" : "E")}_{i}";
                    pew.transform.position = new Vector3(px, py, pewZ[i]);
                    pew.transform.rotation = Quaternion.Euler(((i + side) % 2 == 0 ? 4f : -5f), side * 6f, (i % 3 - 1) * 5f);
                    pew.isStatic = true;
                }
            }

            // =========================================================================
            // 4. SHATTERED APSE, ALTAR, ORGAN PIPES & GREAT ROSE WINDOW
            // =========================================================================
            var apseRoot = MakeGroup(realmRoot.transform, "ShatteredApse");

            var daisGo = CreateSimpleMeshObject("SanctuaryAltarDais", meshes.AltarDais, mats.NaveMosaic, true);
            daisGo.transform.SetParent(apseRoot, false);
            daisGo.transform.position = new Vector3(0f, 1.65f, 38.5f);
            daisGo.isStatic = true;

            var altarGo = CreateSimpleMeshObject("DrownedAltar", meshes.AltarTable, mats.CathedralStone, true);
            altarGo.transform.SetParent(apseRoot, false);
            altarGo.transform.position = new Vector3(0f, 2.74f, 38.5f);
            altarGo.isStatic = true;

            // Twin sweeping cathedral organ pipe banks flanking the apse (east bank conceals the hidden crypt entrance!)
            for (int side = -1; side <= 1; side += 2)
            {
                var organ = CreateSimpleMeshObject($"CathedralOrgan_{(side < 0 ? "W" : "E")}", meshes.OrganPipes, mats.OrganSilver, true);
                organ.transform.SetParent(apseRoot, false);
                organ.transform.position = new Vector3(side * 7.2f, 1.72f, 40.5f);
                organ.transform.rotation = Quaternion.Euler(0f, -side * 34f, 0f);
                organ.isStatic = true;
            }

            // Monumental Shattered Great Rose Window towering behind the sanctuary altar
            var roseRoot = MakeGroup(apseRoot, "ShatteredGreatRoseWindow");
            roseRoot.position = new Vector3(0f, 11.4f, 45.2f);

            var roseFrame = CreateSimpleMeshObject("RoseWindowTracery", meshes.RoseWindowTracery, mats.CathedralStone, true);
            roseFrame.transform.SetParent(roseRoot, false);
            roseFrame.isStatic = true;

            var roseGlass = CreateSimpleMeshObject("RoseWindowStainedGlass", meshes.RoseWindowGlass, mats.StainedGlass, true);
            roseGlass.transform.SetParent(roseRoot, false);
            roseGlass.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            roseGlass.isStatic = true;

            // Glowing amethyst backlighting from the shattered rose window
            var roseLightGo = new GameObject("RoseWindowGlow");
            roseLightGo.transform.SetParent(roseRoot, false);
            roseLightGo.transform.localPosition = new Vector3(0f, -1.0f, -3.2f);
            var roseLight = roseLightGo.AddComponent<Light>();
            roseLight.type = LightType.Point;
            roseLight.color = DrownedPalette.RoseMagenta;
            roseLight.range = 28f;
            roseLight.intensity = 4.6f;
            roseLight.shadows = LightShadows.None;

            // =========================================================================
            // 5. SUBMERGED CATHEDRAL BELLS UNDER WATER (5 BELLS, 3 ATTUNABLE + GREAT BOURDON)
            // =========================================================================
            var bellsRoot = MakeGroup(realmRoot.transform, "SubmergedBells");
            var interactiveBells = new List<DrownedBell>();

            // 3 attunable submerged bells along the flooded nave & bell-well rim
            var b1 = PlaceBell(pfBell, bellsRoot, "Bell of Vespers", 0, false,
                new Vector3(-5.8f, -0.58f, -3.8f), Quaternion.Euler(14f, 22f, -18f), 1.05f);
            var b2 = PlaceBell(pfBell, bellsRoot, "Bell of Matins", 1, false,
                new Vector3(5.9f, -0.56f, 2.8f), Quaternion.Euler(-16f, -30f, 14f), 1.08f);
            var b3 = PlaceBell(pfBell, bellsRoot, "Bell of Compline", 2, false,
                new Vector3(-4.5f, -0.72f, 18.8f), Quaternion.Euler(12f, 48f, 20f), 1.02f);

            interactiveBells.Add(b1);
            interactiveBells.Add(b2);
            interactiveBells.Add(b3);

            // Colossal sunken Great Bourdon resting visibly underwater in the central nave basin
            var bourdon = PlaceBell(pfBell, bellsRoot, "The Great Abyssal Bourdon", 4, true,
                new Vector3(0.0f, -1.85f, 10.2f), Quaternion.Euler(26f, 15f, -24f), 1.72f);
            controller.greatBourdon = bourdon;

            // Extra submerged choir bell leaning beside the Great Bourdon for rich visual storytelling
            PlaceBell(pfBell, bellsRoot, "Bell of None", 3, true,
                new Vector3(4.6f, -1.25f, 13.8f), Quaternion.Euler(-28f, -62f, 22f), 0.92f);

            controller.bells = interactiveBells.ToArray();

            // =========================================================================
            // 6. HIDDEN CRYPT BEHIND EAST APSE ORGAN PIPES (Y = -6.2m)
            // =========================================================================
            var cryptRoot = MakeGroup(realmRoot.transform, "HiddenCrypt");
            var sealComp = cryptRoot.gameObject.AddComponent<DrownedCryptSeal>();
            controller.cryptSeal = sealComp;

            // Crypt entrance arch & sliding carved stone door at the top of the east apse stairwell
            var cryptPortalFrame = CreateSimpleMeshObject("CryptEntranceArch", meshes.PortalArch, mats.CryptStone, true);
            cryptPortalFrame.transform.SetParent(cryptRoot, false);
            cryptPortalFrame.transform.position = new Vector3(8.5f, 1.55f, 34.4f);
            cryptPortalFrame.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            cryptPortalFrame.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
            cryptPortalFrame.isStatic = true;

            var doorSlab = CreateSimpleMeshObject("CryptSlidingDoorSlab", meshes.CryptDoorSlab, mats.CryptStone, false);
            doorSlab.transform.SetParent(cryptRoot, false);
            doorSlab.transform.position = new Vector3(8.55f, 1.72f, 34.4f);
            doorSlab.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            // Convex MeshCollider on moving door so PhysX slides cleanly without warnings
            var doorCol = doorSlab.AddComponent<MeshCollider>();
            doorCol.sharedMesh = meshes.CryptDoorSlab;
            doorCol.convex = true;

            sealComp.slidingDoorSlab = doorSlab.transform;
            sealComp.doorClosedLocalPos = doorSlab.transform.localPosition;
            sealComp.doorOpenLocalPos = doorSlab.transform.localPosition + new Vector3(0f, 3.6f, 0f);

            // Three glowing bell-sigil lenses embedded beside the crypt entrance arch
            var sigils = new MeshRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var sig = CreateSimpleMeshObject("CryptBellSigil_" + i, meshes.ChoirOrb, mats.GlowRing, true);
                sig.transform.SetParent(cryptRoot, false);
                sig.transform.position = new Vector3(8.15f, 3.05f + (i == 1 ? 0.55f : 0f), 33.4f + i * 1.0f);
                sig.transform.localScale = Vector3.one * 0.28f;
                sigils[i] = sig.GetComponent<MeshRenderer>();
            }
            sealComp.sigilLenses = sigils;

            var sealLightGo = new GameObject("CryptSealLight");
            sealLightGo.transform.SetParent(cryptRoot, false);
            sealLightGo.transform.position = new Vector3(7.4f, 3.2f, 34.4f);
            var sealLight = sealLightGo.AddComponent<Light>();
            sealLight.type = LightType.Point;
            sealLight.color = DrownedPalette.DeepAmethyst;
            sealLight.range = 10f;
            sealLight.intensity = 1.6f;
            sealLight.shadows = LightShadows.None;
            sealComp.sealLight = sealLight;

            // Smooth curved stone spiral staircase descending from (10.6, 1.65, 34.4) down to Crypt floor (Y = -6.2m)
            var stairsRoot = MakeGroup(cryptRoot, "CryptSpiralStairs");
            int stepCount = 36;
            Vector3 shaftCenter = new Vector3(10.6f, 0f, 34.4f);
            float stairRadius = 1.55f;
            for (int i = 0; i < stepCount; i++)
            {
                float t = i / (float)(stepCount - 1);
                float y = Mathf.Lerp(1.52f, -6.20f, t);
                float angleDeg = 180f - i * 14f; // spirals cleanly down and exits facing +X into the crypt vault
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(
                    shaftCenter.x + Mathf.Cos(rad) * stairRadius,
                    y,
                    shaftCenter.z + Mathf.Sin(rad) * stairRadius);
                var st = CreateSimpleMeshObject("CryptStair_" + i, meshes.CryptStairStep, mats.CryptStone, true);
                st.transform.SetParent(stairsRoot, false);
                st.transform.position = pos;
                st.transform.rotation = Quaternion.Euler(0f, -angleDeg + 90f, 0f);
                st.transform.localScale = new Vector3(0.95f, 1.0f, 0.92f);
                st.isStatic = true;
            }

            // Central sculpted stone spiral newel column supporting the crypt staircase
            var newel = CreateSimpleMeshObject("CryptStairNewel", meshes.GothicPier, mats.CryptStone, true);
            newel.transform.SetParent(stairsRoot, false);
            newel.transform.position = new Vector3(shaftCenter.x, -6.4f, shaftCenter.z);
            newel.transform.localScale = new Vector3(0.45f, 0.56f, 0.45f);
            newel.isStatic = true;

            // Solid curved stepping bridge connecting stair bottom (10.6, -6.2, 34.4) into Crypt Vault (18.2, -6.2, 34.4)
            for (int i = 0; i < 3; i++)
            {
                var bridge = CreateSimpleMeshObject("CryptLandingSlab_" + i, meshes.SteppingDais, mats.CryptStone, true);
                bridge.transform.SetParent(stairsRoot, false);
                bridge.transform.position = new Vector3(10.2f + i * 2.1f, -6.22f, 34.4f);
                bridge.transform.localScale = new Vector3(1.05f, 1.0f, 1.15f);
                bridge.isStatic = true;
            }

            // Subterranean Vaulted Crypt Chamber of Cantor Orelion
            var cryptChamber = CreateSimpleMeshObject("CryptVaultChamber", meshes.CryptVaultRoom, mats.CryptStone, true);
            cryptChamber.transform.SetParent(cryptRoot, false);
            cryptChamber.transform.position = new Vector3(19.0f, -6.20f, 34.4f);
            cryptChamber.isStatic = true;

            // Sculpted Sarcophagus of Cantor Orelion
            var tomb = CreateSimpleMeshObject("CantorOrelionSarcophagus", meshes.Sarcophagus, mats.CathedralStone, true);
            tomb.transform.SetParent(cryptRoot, false);
            tomb.transform.position = new Vector3(20.2f, -6.20f, 34.4f);
            tomb.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            tomb.isStatic = true;

            // Floating glowing Cantor's Tuning Fork relic above the sarcophagus
            var relic = CreateSimpleMeshObject("CantorsTuningForkRelic", meshes.RelicCrystal, mats.RelicCrystal, false);
            relic.transform.SetParent(cryptRoot, false);
            relic.transform.position = new Vector3(20.2f, -4.45f, 34.4f);
            relic.transform.localScale = Vector3.one * 0.72f;
            relic.AddComponent<DrownedPassable>().reason = "floating collectible quest reliquary crystal";
            sealComp.relicCrystal = relic.transform;

            var relicLightGo = new GameObject("CryptRelicLight");
            relicLightGo.transform.SetParent(cryptRoot, false);
            relicLightGo.transform.position = new Vector3(20.2f, -3.4f, 34.4f);
            var relicLight = relicLightGo.AddComponent<Light>();
            relicLight.type = LightType.Point;
            relicLight.color = DrownedPalette.BiolumeTeal;
            relicLight.range = 18f;
            relicLight.intensity = 4.2f;
            relicLight.shadows = LightShadows.None;
            sealComp.relicLight = relicLight;

            // Secondary moody violet lamp lighting the crypt stair landing
            var stairLightGo = new GameObject("CryptStairLight");
            stairLightGo.transform.SetParent(cryptRoot, false);
            stairLightGo.transform.position = new Vector3(12.2f, -3.2f, 34.4f);
            var stairLight = stairLightGo.AddComponent<Light>();
            stairLight.type = LightType.Point;
            stairLight.color = DrownedPalette.VioletKey;
            stairLight.range = 14f;
            stairLight.intensity = 2.8f;
            stairLight.shadows = LightShadows.None;

            // =========================================================================
            // 7. AUDIT COLLIDERS (SERIALIZABLE PASSABLE CHECK) & SAVE SCENE
            // =========================================================================
            int missing = AuditSceneColliders(realmRoot.transform);
            if (missing != 0)
                throw new InvalidOperationException($"DrownedCathedral build failed ColliderAudit: {missing} solid meshes missing colliders!");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[DrownedSceneBuilder] Built and saved {ScenePath} cleanly with 0 missing colliders.");
        }

        static int AuditSceneColliders(Transform root)
        {
            int missing = 0, total = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                total++;
                if (r.GetComponentInParent<DrownedPassable>() != null) continue;
                if (r.GetComponentInParent<Passable>() != null) continue;
                if (r.GetComponentInParent<Collider>() != null) continue;
                Debug.LogWarning($"[DrownedSceneBuilder] Missing collider on {r.name}");
                missing++;
            }
            Debug.Log($"[DrownedSceneBuilder] Collider check: {total} meshes inspected, {missing} missing colliders.");
            return missing;
        }

        static DrownedBell PlaceBell(GameObject pfBell, Transform parent, string bellName, int index,
            bool isBourdon, Vector3 pos, Quaternion rot, float scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pfBell, parent);
            go.name = bellName.Replace(" ", "");
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * scale;
            var b = go.GetComponent<DrownedBell>();
            b.bellName = bellName;
            b.bellIndex = index;
            b.isGreatBourdon = isBourdon;
            b.interactRadius = isBourdon ? 7.5f : 5.5f;
            return b;
        }

        static GameObject CreatePierObject(DrownedMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var go = CreateSimpleMeshObject("PF_GothicPier", meshes.GothicPier, mats.CathedralStone, true);
            go.isStatic = true;
            return go;
        }

        static GameObject CreateBellObject(DrownedMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_SubmergedBell");
            var bell = root.AddComponent<DrownedBell>();

            var body = new GameObject("BellBody");
            body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = meshes.CathedralBell;
            body.AddComponent<MeshRenderer>().sharedMaterial = mats.BellBronze;
            // Convex MeshCollider so animated swaying bronze bells stay 100% PhysX compliant and solid!
            var col = body.AddComponent<MeshCollider>();
            col.sharedMesh = meshes.CathedralBell;
            col.convex = true;

            var ring = new GameObject("ResonanceRing");
            ring.transform.SetParent(body.transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            ring.AddComponent<MeshFilter>().sharedMesh = meshes.GlowRing;
            var ringMr = ring.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = mats.GlowRing;
            ring.AddComponent<DrownedPassable>().reason = "bell resonance light halo";

            var lightGo = new GameObject("BellGlowLight");
            lightGo.transform.SetParent(body.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = DrownedPalette.DeepAmethyst;
            lt.range = 12f;
            lt.intensity = 2.2f;
            lt.shadows = LightShadows.None;

            bell.bellBody = body.transform;
            bell.glowRingRenderer = ringMr;
            bell.resonanceLight = lt;
            return root;
        }

        static GameObject CreatePortalArchObject(DrownedMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_GatewayReturnArch");
            var marker = root.AddComponent<DrownedPortalMarker>();

            var arch = CreateSimpleMeshObject("ObsidianArchFrame", meshes.PortalArch, mats.PortalStone, true);
            arch.transform.SetParent(root.transform, false);

            var veil = CreateSimpleMeshObject("PortalVortexVeil", meshes.PortalVeil, mats.PortalVortex, false);
            veil.transform.SetParent(root.transform, false);
            veil.AddComponent<DrownedPassable>().reason = "gateway return portal vortex curtain";

            var lightGo = new GameObject("PortalBeaconLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.0f, 1.1f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = DrownedPalette.VioletKey;
            lt.range = 16f;
            lt.intensity = 3.4f;
            lt.shadows = LightShadows.None;
            marker.portalLight = lt;

            return root;
        }

        static GameObject CreateSimpleMeshObject(string name, Mesh mesh, Material mat, bool withMeshCollider)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (withMeshCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            return go;
        }

        static GameObject SavePrefab(string name, GameObject template)
        {
            string path = Path.Combine(PrefabDir, name + ".prefab");
            var prefab = PrefabUtility.SaveAsPrefabAsset(template, path);
            UnityEngine.Object.DestroyImmediate(template);
            return prefab;
        }

        static Transform MakeGroup(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static MatBundle BuildMaterials(DrownedTextureFactory.TextureBundle tex)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var b = new MatBundle
            {
                Sky            = SaveMat("Mat_DrownedSky", Shader.Find("Elsewhere/DrownedCathedral/DrownedSky")),
                Water          = SaveMat("Mat_DrownedWater", Shader.Find("Elsewhere/DrownedCathedral/DrownedWater")),
                LightShaft     = SaveMat("Mat_VioletLightShaft", Shader.Find("Elsewhere/DrownedCathedral/DrownedLightShaft")),
                PortalVortex   = SaveMat("Mat_PortalVortex", Shader.Find("Elsewhere/DrownedCathedral/DrownedPortalVortex")),
                StainedGlass   = SaveMat("Mat_StainedGlass", Shader.Find("Elsewhere/DrownedCathedral/DrownedStainedGlass")),
                CathedralStone = SaveLitMat("Mat_CathedralStone", lit, DrownedPalette.CathedralSlate, tex.StoneAlbedo, tex.StoneNormal, 0.08f, 0.42f),
                NaveMosaic     = SaveLitMat("Mat_NaveMosaic", lit, Color.white, tex.MosaicAlbedo, tex.MosaicNormal, 0.14f, 0.62f),
                CryptStone     = SaveLitMat("Mat_CryptStone", lit, Color.white, tex.CryptAlbedo, tex.CryptNormal, 0.10f, 0.48f),
                BellBronze     = SaveLitMat("Mat_BellBronze", lit, Color.white, tex.BronzeAlbedo, tex.BronzeNormal, 0.78f, 0.62f),
                OrganSilver    = SaveLitMat("Mat_OrganSilver", lit, DrownedPalette.OrganSilver, null, null, 0.85f, 0.72f),
                PortalStone    = SaveLitMat("Mat_PortalObsidian", lit, DrownedPalette.CryptObsidian, tex.StoneAlbedo, tex.StoneNormal, 0.35f, 0.78f, DrownedPalette.DeepAmethyst * 0.45f),
                ChoirOrb       = SaveLitMat("Mat_ChoirFamiliar", lit, DrownedPalette.BiolumeTeal, null, null, 0.4f, 0.85f, DrownedPalette.BiolumeTeal * 2.4f),
                EchoMote       = SaveLitMat("Mat_ChoirEchoMote", lit, DrownedPalette.VioletKey, null, null, 0.2f, 0.8f, DrownedPalette.VioletKey * 2.6f),
                AbyssalShade   = SaveLitMat("Mat_AbyssalShade", lit, new Color(0.10f, 0.04f, 0.18f), null, null, 0.25f, 0.65f, DrownedPalette.RoseMagenta * 1.45f),
                RelicCrystal   = SaveLitMat("Mat_RelicCrystal", lit, DrownedPalette.BiolumeTeal, null, null, 0.2f, 0.92f, DrownedPalette.ChimeGold * 2.8f),
                GlowRing       = SaveLitMat("Mat_BellGlowRing", lit, DrownedPalette.DeepAmethyst, null, null, 0.3f, 0.85f, DrownedPalette.DeepAmethyst * 1.8f)
            };

            if (b.StainedGlass != null && tex.StainedGlassAlbedo != null)
            {
                b.StainedGlass.SetTexture("_BaseMap", tex.StainedGlassAlbedo);
                EditorUtility.SetDirty(b.StainedGlass);
            }

            return b;
        }

        static Material SaveMat(string name, Shader shader)
        {
            if (shader == null) throw new InvalidOperationException($"Shader missing for material {name}");
            string path = Path.Combine(MatDir, name + ".mat");
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static Material SaveLitMat(string name, Shader lit, Color baseCol, Texture2D albedo, Texture2D normal,
            float metallic, float smoothness, Color? emission = null)
        {
            var mat = SaveMat(name, lit);
            mat.SetColor("_BaseColor", baseCol);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static VolumeProfile BuildVolumeProfile()
        {
            string path = Path.Combine(RootDir, "DrownedPostProcessProfile.asset");
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.58f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(0.92f, 0.80f, 1.0f));

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var vig = profile.Add<Vignette>(true);
            vig.color.Override(new Color(0.05f, 0.02f, 0.12f));
            vig.intensity.Override(0.32f);
            vig.smoothness.Override(0.42f);

            var adj = profile.Add<ColorAdjustments>(true);
            adj.postExposure.Override(0.12f);
            adj.contrast.Override(12f);
            adj.saturation.Override(14f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void ConfigureRenderSettings(Material sky)
        {
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DrownedPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = DrownedPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = DrownedPalette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = DrownedPalette.FogViolet;
            RenderSettings.fogDensity = DrownedPalette.FogDensity;
        }
    }
}
#endif
