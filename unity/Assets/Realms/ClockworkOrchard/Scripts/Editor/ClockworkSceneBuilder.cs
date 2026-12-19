#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere.Realms.ClockworkOrchard.Editor
{
    /// <summary>
    /// Deterministic Unity Editor builder for The Clockwork Orchard realm.
    /// Generates all procedural textures, smooth low-poly meshes, URP materials, VolumeProfile,
    /// prefabs, and ClockworkOrchard.unity strictly inside Assets/Realms/ClockworkOrchard/.
    /// </summary>
    public static class ClockworkSceneBuilder
    {
        const string RootDir   = "Assets/Realms/ClockworkOrchard";
        const string TexDir    = RootDir + "/Textures";
        const string MatDir    = RootDir + "/Materials";
        const string MeshDir   = RootDir + "/Meshes";
        const string PrefabDir = RootDir + "/Prefabs";
        const string ScenePath = RootDir + "/ClockworkOrchard.unity";

        struct MatBundle
        {
            public Material Sky;
            public Material Brass;
            public Material AgedCopper;
            public Material VerdigrisBrass;
            public Material OrchardEarth;
            public Material OrchardStone;
            public Material Foliage;
            public Material WatchDial;
            public Material Porcelain;
            public Material SunCore;
            public Material SunHalo;
            public Material PortalVortex;
            public Material MeridianGlow;
            public Material OpalJewel;
            public Material QuestGoldJewel;
            public Material Astrolabe;
            public Material RustMoth;
            public Material QuestPlume;
        }

        [MenuItem("Elsewhere/Realms/Build Clockwork Orchard")]
        public static void BuildAllAndSave()
        {
            Directory.CreateDirectory(RootDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(PrefabDir);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var textures = ClockworkTextureFactory.GenerateAll(TexDir);
            var meshes   = ClockworkMeshFactory.GenerateAll(MeshDir);
            var mats     = BuildMaterials(textures);
            var volume   = BuildVolumeProfile();

            // Build reusable prefabs
            var pfTree       = SavePrefab("PF_BrassClockworkTree", CreateBrassTreePrefab(meshes, mats));
            var pfWatchFruit = SavePrefab("PF_PocketWatchFruit", CreateWatchFruitPrefab(meshes, mats));
            var pfPortal     = SavePrefab("PF_ClockworkReturnArch", CreatePortalArchPrefab(meshes, mats));
            var pfGardener   = SavePrefab("PF_GardenerAutomaton", CreateGardenerPrefab(meshes, mats));

            // Create clean scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureRenderSettings(mats.Sky);

            var realmRoot = new GameObject("ClockworkOrchardRoot");
            var controller = realmRoot.AddComponent<ClockworkOrchardController>();
            var audioSys   = realmRoot.AddComponent<ClockworkAudio>();
            var sunset     = realmRoot.AddComponent<ClockworkMechanicalSunset>();
            var idleLoop   = realmRoot.AddComponent<ClockworkIdleOrchardLoop>();

            controller.skyboxMaterial   = mats.Sky;
            controller.clockworkAudio   = audioSys;
            controller.mechanicalSunset = sunset;
            controller.idleLoop         = idleLoop;

            idleLoop.astrolabeMesh     = meshes.AstrolabeFamiliar;
            idleLoop.rustMothMesh      = meshes.RustMoth;
            idleLoop.astrolabeMaterial = mats.Astrolabe;
            idleLoop.rustMothMaterial  = mats.RustMoth;

            // Global URP Volume (golden sunset bloom + ACES tonemapping + vignette)
            var volGo = new GameObject("ClockworkGlobalVolume");
            volGo.transform.SetParent(realmRoot.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 12f;
            vol.sharedProfile = volume;

            // Lighting: Raking molten sunset key light + twilight plum-opal counter rim
            var sunLightGo = new GameObject("MechanicalSunsetKeyLight");
            sunLightGo.transform.SetParent(realmRoot.transform, false);
            sunLightGo.transform.rotation = Quaternion.Euler(22f, 18f, 0f);
            var sunLight = sunLightGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = ClockworkPalette.SunsetGold;
            sunLight.intensity = 1.95f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.78f;
            sunLight.shadowBias = 0.04f;
            sunLight.shadowNormalBias = 0.35f;
            sunset.sunsetKeyLight = sunLight;

            var rimLightGo = new GameObject("TwilightPlumRimLight");
            rimLightGo.transform.SetParent(realmRoot.transform, false);
            rimLightGo.transform.rotation = Quaternion.Euler(26f, -152f, 0f);
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = ClockworkPalette.TwilightPlum;
            rimLight.intensity = 0.68f;
            rimLight.shadows = LightShadows.None;
            sunset.twilightRimLight = rimLight;

            // =========================================================================
            // 1. SMOOTH ROLLING ORCHARD TERRAIN & GLOWING BRASS MERIDIAN RINGS
            // =========================================================================
            var envRoot = MakeGroup(realmRoot.transform, "OrchardTerrainAndRings");

            var terrain = CreateMeshGo("OrchardVelvetTerrain", meshes.OrchardTerrain, mats.OrchardEarth, true);
            terrain.transform.SetParent(envRoot, false);
            terrain.isStatic = true;

            // Glowing inlaid concentric brass meridian rings on the central orchard floor
            float[] ringScales = { 0.52f, 1.0f, 1.48f };
            for (int i = 0; i < ringScales.Length; i++)
            {
                var ring = CreateMeshGo("MeridianInlayRing_" + i, meshes.MeridianRing, mats.MeridianGlow, true);
                ring.transform.SetParent(envRoot, false);
                ring.transform.position = new Vector3(0f, 0.14f, 6f);
                ring.transform.localScale = new Vector3(ringScales[i], 1f, ringScales[i]);
                ring.isStatic = true;
            }

            // =========================================================================
            // 2. GATEWAY ENTRY (RealmArrival) & CLEAR EXIT ARCH (RealmReturn)
            // =========================================================================
            float arriveY = ClockworkMeshFactory.OrchardHeight(0f, -25.6f);
            var arrivalGo = new GameObject("RealmArrival");
            arrivalGo.transform.SetParent(realmRoot.transform, false);
            arrivalGo.transform.position = new Vector3(0f, arriveY + 0.22f, -25.6f);
            arrivalGo.transform.rotation = Quaternion.identity; // faces +Z straight into the ticking brass grove & sunset!
            controller.realmArrival = arrivalGo.transform;

            float retY = ClockworkMeshFactory.OrchardHeight(0f, -32.2f);
            var returnGo = (GameObject)PrefabUtility.InstantiatePrefab(pfPortal, realmRoot.transform);
            returnGo.name = "RealmReturn";
            returnGo.transform.position = new Vector3(0f, retY - 0.08f, -32.2f);
            returnGo.transform.rotation = Quaternion.identity;
            controller.realmReturnMarker = returnGo.GetComponent<ClockworkPortalMarker>();

            // =========================================================================
            // 3. GROVE OF 14 TICKING BRASS TREES & 18 POCKET-WATCH FRUITS
            // =========================================================================
            var groveRoot = MakeGroup(realmRoot.transform, "TickingBrassGrove");
            var fruitsList = new List<ClockworkWatchFruit>();

            // Three iconic Ancient Meridian Trees holding the 3 Quest Ripened Mainspring Watch-Fruits
            var questTrees = new (string name, string springName, Vector2 xz, float scale)[]
            {
                ("Tree_DawnBentPear",    "Dawn-Bent Pear Mainspring",    new Vector2(-17.5f, -5.5f), 1.24f),
                ("Tree_NoonCrownedFig",  "Noon-Crowned Fig Mainspring",  new Vector2(-2.5f,  23.5f), 1.32f),
                ("Tree_DuskWeepingPlum", "Dusk-Weeping Plum Mainspring", new Vector2(19.5f,  17.5f), 1.26f)
            };

            for (int q = 0; q < questTrees.Length; q++)
            {
                var qt = questTrees[q];
                float ty = ClockworkMeshFactory.OrchardHeight(qt.xz.x, qt.xz.y);
                var treeGo = (GameObject)PrefabUtility.InstantiatePrefab(pfTree, groveRoot);
                treeGo.name = qt.name;
                treeGo.transform.position = new Vector3(qt.xz.x, ty - 0.15f, qt.xz.y);
                treeGo.transform.rotation = Quaternion.Euler(0f, q * 115f + 20f, 0f);
                treeGo.transform.localScale = Vector3.one * qt.scale;

                // Pedestal & golden-opal Ripened Mainspring Watch-Fruit right beside each Meridian tree!
                Vector3 toCenter = (new Vector3(0f, 0f, 6f) - new Vector3(qt.xz.x, 0f, qt.xz.y)).normalized;
                Vector3 pedXZ = new Vector3(qt.xz.x, 0f, qt.xz.y) + toCenter * 3.1f;
                float pedY = ClockworkMeshFactory.OrchardHeight(pedXZ.x, pedXZ.z);

                var ped = CreateMeshGo("MeridianPedestal_" + q, meshes.OrchardPedestal, mats.OrchardStone, true);
                ped.transform.SetParent(groveRoot, false);
                ped.transform.position = new Vector3(pedXZ.x, pedY - 0.08f, pedXZ.z);
                ped.isStatic = true;

                var qFruitGo = (GameObject)PrefabUtility.InstantiatePrefab(pfWatchFruit, groveRoot);
                qFruitGo.name = "QuestWatchFruit_" + q;
                qFruitGo.transform.position = new Vector3(pedXZ.x, pedY + 1.62f, pedXZ.z);
                qFruitGo.transform.localScale = Vector3.one * 1.38f;
                var qFruit = qFruitGo.GetComponent<ClockworkWatchFruit>();
                qFruit.fruitTitle = qt.springName;
                qFruit.isQuestMainspring = true;
                qFruit.mainspringName = qt.springName;
                qFruit.interactRadius = 4.6f;
                fruitsList.Add(qFruit);

                // Tall shimmering beacon plume rising above each quest Watch-Fruit so players can spot them easily
                var plume = CreateMeshGo("QuestBeaconPlume_" + q, meshes.QuestBeamPlume, mats.QuestPlume, false);
                plume.transform.SetParent(groveRoot, false);
                plume.transform.position = new Vector3(pedXZ.x, pedY + 1.4f, pedXZ.z);
                plume.AddComponent<ClockworkPassable>().reason = "meridian quest fruit beacon beam";
            }

            // 11 additional ticking brass orchard trees framing the amphitheatre & terraces
            Vector3[] treePlacements =
            {
                new Vector3(-11.5f, 0f, -17.5f),
                new Vector3( 11.8f, 0f, -16.2f),
                new Vector3(-19.5f, 0f,   8.5f),
                new Vector3(-13.8f, 0f,  19.5f),
                new Vector3( 18.2f, 0f,  -4.5f),
                new Vector3( 14.5f, 0f,  29.5f),
                new Vector3(-24.5f, 0f, -14.0f),
                new Vector3( 25.5f, 0f,   6.0f),
                new Vector3(-25.0f, 0f,  24.0f),
                new Vector3( -8.5f, 0f,  34.0f),
                new Vector3(  8.8f, 0f,  35.5f)
            };

            string[] fruitFlavours =
            {
                "Chronos Quince", "Escapement Fig", "Pendulum Pear", "Sun-Dial Plum", "Amber Apricot"
            };

            for (int i = 0; i < treePlacements.Length; i++)
            {
                Vector3 tp = treePlacements[i];
                float ty = ClockworkMeshFactory.OrchardHeight(tp.x, tp.z);
                float scale = 0.88f + (i % 4) * 0.12f;

                var treeGo = (GameObject)PrefabUtility.InstantiatePrefab(pfTree, groveRoot);
                treeGo.name = "BrassTree_" + i;
                treeGo.transform.position = new Vector3(tp.x, ty - 0.16f, tp.z);
                treeGo.transform.rotation = Quaternion.Euler(0f, i * 67f, 0f);
                treeGo.transform.localScale = Vector3.one * scale;

                var ticker = treeGo.GetComponent<ClockworkTreeTick>();
                if (ticker != null)
                    ticker.ticksPerSecond = (i % 3 == 0) ? 1.0f : ((i % 3 == 1) ? 0.75f : 1.25f);

                // Hang 1–2 blooming Pocket-Watch Fruits at warlock-visible heights beneath each tree's curved boughs
                int fruitsPerTree = i < 4 ? 2 : 1;
                for (int f = 0; f < fruitsPerTree; f++)
                {
                    float ang = (i * 1.3f + f * 2.8f);
                    float fx = tp.x + Mathf.Cos(ang) * 2.4f;
                    float fz = tp.z + Mathf.Sin(ang) * 2.4f;
                    float fy = ClockworkMeshFactory.OrchardHeight(fx, fz) + 1.85f + (f * 0.55f);

                    var fruitGo = (GameObject)PrefabUtility.InstantiatePrefab(pfWatchFruit, groveRoot);
                    fruitGo.name = $"WatchFruit_{i}_{f}";
                    fruitGo.transform.position = new Vector3(fx, fy, fz);
                    fruitGo.transform.rotation = Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f);
                    var wf = fruitGo.GetComponent<ClockworkWatchFruit>();
                    wf.fruitTitle = fruitFlavours[(i + f) % fruitFlavours.Length];
                    wf.isQuestMainspring = false;
                    fruitsList.Add(wf);
                }
            }
            controller.watchFruits = fruitsList.ToArray();

            // =========================================================================
            // 4. CONSERVATORY GAZEBO & VESPER-IX THE GARDENER AUTOMATON
            // =========================================================================
            var gazeboRoot = MakeGroup(realmRoot.transform, "ConservatoryGazebo");
            Vector3 gazPos = new Vector3(8.5f, ClockworkMeshFactory.OrchardHeight(8.5f, 6.0f), 6.0f);
            gazeboRoot.position = gazPos;

            var gazFloor = CreateMeshGo("GazeboStoneFloor", meshes.GazeboFloor, mats.OrchardStone, true);
            gazFloor.transform.SetParent(gazeboRoot, false);
            gazFloor.isStatic = true;

            var gazDome = CreateMeshGo("GazeboBrassDome", meshes.GazeboDome, mats.Brass, true);
            gazDome.transform.SetParent(gazeboRoot, false);
            gazDome.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            gazDome.isStatic = true;

            var gazLightGo = new GameObject("GazeboLanternLight");
            gazLightGo.transform.SetParent(gazeboRoot, false);
            gazLightGo.transform.localPosition = new Vector3(0f, 5.4f, 0f);
            var gazLight = gazLightGo.AddComponent<Light>();
            gazLight.type = LightType.Point;
            gazLight.color = ClockworkPalette.SunsetGold;
            gazLight.range = 18f;
            gazLight.intensity = 3.6f;
            gazLight.shadows = LightShadows.None;

            var gardenerGo = (GameObject)PrefabUtility.InstantiatePrefab(pfGardener, gazeboRoot);
            gardenerGo.name = "VesperIX_GardenerAutomaton";
            gardenerGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            gardenerGo.transform.localRotation = Quaternion.Euler(0f, -125f, 0f); // faces arrival promenade!
            controller.gardener = gardenerGo.GetComponent<GardenerAutomaton>();

            // =========================================================================
            // 5. COLOSSAL NORTHERN HORIZON MECHANICAL SUNSET ORRERY
            // =========================================================================
            var horizonRoot = MakeGroup(realmRoot.transform, "MechanicalSunsetOrrery");
            horizonRoot.position = new Vector3(0f, 0f, 88f);

            var track = CreateMeshGo("HorizonMeridianTrackArc", meshes.HorizonTrackArc, mats.Brass, true);
            track.transform.SetParent(horizonRoot, false);
            track.isStatic = true;

            // Twin monumental stone-and-copper horizon pylons supporting the sunset arc
            for (int side = -1; side <= 1; side += 2)
            {
                var pylon = CreateMeshGo($"HorizonPylon_{(side < 0 ? "W" : "E")}", meshes.HorizonPylon, mats.AgedCopper, true);
                pylon.transform.SetParent(horizonRoot, false);
                pylon.transform.localPosition = new Vector3(side * 44.5f, -4f, 0f);
                pylon.isStatic = true;
            }

            // Moving Mechanical Sun Carriage riding along the northern meridian track
            var sunCarriage = MakeGroup(horizonRoot, "MechanicalSunCarriage");
            sunCarriage.localPosition = new Vector3(18f, 24f, 0f);
            sunset.sunCarriage = sunCarriage;

            var sunCore = CreateMeshGo("MoltenSolarCore", meshes.MechanicalSunCore, mats.SunCore, false);
            sunCore.transform.SetParent(sunCarriage, false);
            var sunCoreCol = sunCore.AddComponent<SphereCollider>();
            sunCoreCol.radius = 5.2f;

            var outerSunGear = CreateMeshGo("SolarOuterToothedRing", meshes.ToothedGearLarge, mats.Brass, false);
            outerSunGear.transform.SetParent(sunCarriage, false);
            outerSunGear.transform.localScale = Vector3.one * 7.2f;
            var osgCol = outerSunGear.AddComponent<MeshCollider>();
            osgCol.sharedMesh = meshes.ToothedGearLarge;
            osgCol.convex = true;
            sunset.sunOuterGear = outerSunGear.transform;

            var innerSunGear = CreateMeshGo("SolarInnerToothedRing", meshes.ToothedGearSmall, mats.AgedCopper, false);
            innerSunGear.transform.SetParent(sunCarriage, false);
            innerSunGear.transform.localPosition = new Vector3(0f, 0f, -1.8f);
            innerSunGear.transform.localScale = Vector3.one * 10.4f;
            var isgCol = innerSunGear.AddComponent<MeshCollider>();
            isgCol.sharedMesh = meshes.ToothedGearSmall;
            isgCol.convex = true;
            sunset.sunInnerGear = innerSunGear.transform;

            var counterGear = CreateMeshGo("SolarCounterweightGear", meshes.ToothedGearSmall, mats.VerdigrisBrass, false);
            counterGear.transform.SetParent(sunCarriage, false);
            counterGear.transform.localPosition = new Vector3(10.8f, -3.2f, -0.8f);
            counterGear.transform.localScale = Vector3.one * 4.5f;
            var cgCol = counterGear.AddComponent<MeshCollider>();
            cgCol.sharedMesh = meshes.ToothedGearSmall;
            cgCol.convex = true;
            sunset.counterweightGear = counterGear.transform;

            var halo = CreateMeshGo("SolarAtmosphericHalo", meshes.SunHaloDisc, mats.SunHalo, false);
            halo.transform.SetParent(sunCarriage, false);
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            halo.AddComponent<ClockworkPassable>().reason = "mechanical sunset corona halo";
            sunset.sunHaloBillboard = halo.transform;

            // =========================================================================
            // 6. AUDIT COLLIDERS & SAVE SCENE
            // =========================================================================
            int missing = AuditSceneColliders(realmRoot.transform);
            if (missing != 0)
                throw new InvalidOperationException($"ClockworkOrchard build failed ColliderAudit: {missing} solid meshes missing colliders!");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ClockworkSceneBuilder] Built and saved {ScenePath} cleanly with 0 missing colliders.");
        }

        static int AuditSceneColliders(Transform root)
        {
            int missing = 0, total = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                total++;
                if (r.GetComponentInParent<ClockworkPassable>() != null) continue;
                if (r.GetComponentInParent<Passable>() != null) continue;
                if (r.GetComponentInParent<Collider>() != null) continue;
                Debug.LogWarning($"[ClockworkSceneBuilder] Missing collider on {r.name}");
                missing++;
            }
            Debug.Log($"[ClockworkSceneBuilder] Collider check: {total} meshes inspected, {missing} missing colliders.");
            return missing;
        }

        static GameObject CreateBrassTreePrefab(ClockworkMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_BrassClockworkTree");
            var ticker = root.AddComponent<ClockworkTreeTick>();

            var trunk = CreateMeshGo("BrassTrunkAndBoughs", meshes.BrassTreeTrunk, mats.Brass, true);
            trunk.transform.SetParent(root.transform, false);

            var canopy = CreateMeshGo("GildedFoliageCanopy", meshes.TreeCanopy, mats.Foliage, false);
            canopy.transform.SetParent(root.transform, false);
            canopy.AddComponent<ClockworkPassable>().reason = "high orchard canopy foliage";

            // Embedded ticking brass trunk gears (convex colliders on rotating solid gears)
            var gear1 = CreateMeshGo("PrimaryTrunkGear", meshes.ToothedGearLarge, mats.AgedCopper, false);
            gear1.transform.SetParent(root.transform, false);
            gear1.transform.localPosition = new Vector3(0f, 3.1f, 0.55f);
            gear1.transform.localScale = Vector3.one * 0.72f;
            var g1c = gear1.AddComponent<MeshCollider>();
            g1c.sharedMesh = meshes.ToothedGearLarge;
            g1c.convex = true;

            var gear2 = CreateMeshGo("SecondaryTrunkGear", meshes.ToothedGearSmall, mats.VerdigrisBrass, false);
            gear2.transform.SetParent(root.transform, false);
            gear2.transform.localPosition = new Vector3(0.95f, 4.15f, 0.58f);
            gear2.transform.localScale = Vector3.one * 0.85f;
            var g2c = gear2.AddComponent<MeshCollider>();
            g2c.sharedMesh = meshes.ToothedGearSmall;
            g2c.convex = true;

            var crownGear = CreateMeshGo("CrownEscapementWheel", meshes.ToothedGearLarge, mats.Brass, false);
            crownGear.transform.SetParent(root.transform, false);
            crownGear.transform.localPosition = new Vector3(0f, 5.4f, 0f);
            crownGear.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            crownGear.transform.localScale = Vector3.one * 1.15f;
            var cgc = crownGear.AddComponent<MeshCollider>();
            cgc.sharedMesh = meshes.ToothedGearLarge;
            cgc.convex = true;

            var pend = CreateMeshGo("TreePendulum", meshes.PendulumBob, mats.Brass, false);
            pend.transform.SetParent(root.transform, false);
            pend.transform.localPosition = new Vector3(0f, 3.85f, -0.52f);
            pend.AddComponent<ClockworkPassable>().reason = "swinging decorative brass pendulum";

            ticker.primaryGear   = gear1.transform;
            ticker.secondaryGear = gear2.transform;
            ticker.crownWheel    = crownGear.transform;
            ticker.pendulumArm   = pend.transform;
            return root;
        }

        static GameObject CreateWatchFruitPrefab(ClockworkMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_PocketWatchFruit");
            var wf = root.AddComponent<ClockworkWatchFruit>();
            // Solid convex sphere collider around the pocket-watch fruit
            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.52f;

            // Lower bivalve brass fruit bowl
            var lower = CreateMeshGo("LowerWatchShell", meshes.WatchShellHalf, mats.Brass, false);
            lower.transform.SetParent(root.transform, false);

            // Illuminated ornate enamel clock dial seated inside the lower shell
            var dial = CreateMeshGo("EnamelWatchDial", meshes.WatchDialDisc, mats.WatchDial, false);
            dial.transform.SetParent(root.transform, false);
            dial.transform.localPosition = new Vector3(0f, -0.02f, 0f);

            // Sweeping minute & hour brass hands
            var minHand = CreateMeshGo("MinuteHand", meshes.WatchHand, mats.AgedCopper, false);
            minHand.transform.SetParent(root.transform, false);
            minHand.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            minHand.transform.localScale = new Vector3(1f, 1f, 1.0f);

            var hrHand = CreateMeshGo("HourHand", meshes.WatchHand, mats.AgedCopper, false);
            hrHand.transform.SetParent(root.transform, false);
            hrHand.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            hrHand.transform.localScale = new Vector3(1.15f, 1f, 0.68f);

            // Glowing Chronos-Nectar jewel core rising from the watch center
            var jewel = CreateMeshGo("ChronosJewelCore", meshes.JewelCore, mats.OpalJewel, false);
            jewel.transform.SetParent(root.transform, false);
            jewel.transform.localPosition = new Vector3(0f, 0.14f, 0f);

            // Hinged upper pocket-watch lid pivot on the back edge (+Z = 0.46)
            var lidPivot = new GameObject("WatchLidHingePivot");
            lidPivot.transform.SetParent(root.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 0.0f, 0.46f);

            var upperShell = CreateMeshGo("UpperWatchLid", meshes.WatchShellHalf, mats.Brass, false);
            upperShell.transform.SetParent(lidPivot.transform, false);
            upperShell.transform.localPosition = new Vector3(0f, 0.0f, -0.46f);
            upperShell.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);

            var lightGo = new GameObject("WatchCoreLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = ClockworkPalette.OpalCyan;
            lt.range = 7.5f;
            lt.intensity = 1.8f;
            lt.shadows = LightShadows.None;

            wf.lidPivot     = lidPivot.transform;
            wf.minuteHand   = minHand.transform;
            wf.hourHand     = hrHand.transform;
            wf.jewelCore    = jewel.transform;
            wf.coreLight    = lt;
            wf.coreRenderer = jewel.GetComponent<MeshRenderer>();
            return root;
        }

        static GameObject CreateGardenerPrefab(ClockworkMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_GardenerAutomaton");
            var gard = root.AddComponent<GardenerAutomaton>();
            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = 0.62f;
            cap.height = 2.55f;
            cap.center = new Vector3(0f, 1.28f, 0f);

            var body = CreateMeshGo("PorcelainBrassBody", meshes.GardenerBody, mats.Porcelain, false);
            body.transform.SetParent(root.transform, false);

            var head = CreateMeshGo("GlassBonsaiHeadDome", meshes.GardenerHeadDome, mats.Brass, false);
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.84f, 0f);

            // Tiny luminous bonsai bud visible at the crown of Vesper-IX's dome
            var bonsaiGem = CreateMeshGo("CrownBonsaiBloom", meshes.JewelCore, mats.OpalJewel, false);
            bonsaiGem.transform.SetParent(head.transform, false);
            bonsaiGem.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            bonsaiGem.transform.localScale = Vector3.one * 0.72f;

            var lGear = CreateMeshGo("LeftShoulderGear", meshes.ToothedGearSmall, mats.Brass, false);
            lGear.transform.SetParent(root.transform, false);
            lGear.transform.localPosition = new Vector3(-0.52f, 1.56f, 0f);
            lGear.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            lGear.transform.localScale = Vector3.one * 0.34f;

            var rGear = CreateMeshGo("RightShoulderGear", meshes.ToothedGearSmall, mats.Brass, false);
            rGear.transform.SetParent(root.transform, false);
            rGear.transform.localPosition = new Vector3(0.52f, 1.56f, 0f);
            rGear.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            rGear.transform.localScale = Vector3.one * 0.34f;

            var shears = CreateMeshGo("BrassPruningShearsArm", meshes.GardenerShearsArm, mats.AgedCopper, false);
            shears.transform.SetParent(root.transform, false);
            shears.transform.localPosition = new Vector3(0.46f, 1.50f, 0.08f);

            var pend = CreateMeshGo("ChestPendulum", meshes.PendulumBob, mats.Brass, false);
            pend.transform.SetParent(root.transform, false);
            pend.transform.localPosition = new Vector3(0f, 1.55f, 0.44f);
            pend.transform.localScale = Vector3.one * 0.22f;

            var beacon = CreateMeshGo("QuestFloatingBeacon", meshes.AstrolabeFamiliar, mats.QuestGoldJewel, false);
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            beacon.transform.localScale = Vector3.one * 0.42f;
            beacon.AddComponent<ClockworkPassable>().reason = "floating gardener quest indicator";

            var chestLightGo = new GameObject("AutomatonChestLantern");
            chestLightGo.transform.SetParent(root.transform, false);
            chestLightGo.transform.localPosition = new Vector3(0f, 1.48f, 0.62f);
            var lt = chestLightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = ClockworkPalette.OpalCyan;
            lt.range = 9f;
            lt.intensity = 2.2f;
            lt.shadows = LightShadows.None;

            gard.headDome          = head.transform;
            gard.leftShoulderGear  = lGear.transform;
            gard.rightShoulderGear = rGear.transform;
            gard.shearsArm         = shears.transform;
            gard.chestPendulum     = pend.transform;
            gard.questBeacon       = beacon.transform;
            gard.chestLight        = lt;
            return root;
        }

        static GameObject CreatePortalArchPrefab(ClockworkMeshFactory.MeshBundle meshes, MatBundle mats)
        {
            var root = new GameObject("PF_ClockworkReturnArch");
            var marker = root.AddComponent<ClockworkPortalMarker>();

            var frame = CreateMeshGo("BrassArchFrame", meshes.PortalArch, mats.Brass, true);
            frame.transform.SetParent(root.transform, false);

            var gearCrown = CreateMeshGo("PortalCrownGear", meshes.ToothedGearLarge, mats.AgedCopper, false);
            gearCrown.transform.SetParent(root.transform, false);
            gearCrown.transform.localPosition = new Vector3(0f, 6.1f, 0f);
            gearCrown.transform.localScale = Vector3.one * 0.95f;
            var gc = gearCrown.AddComponent<MeshCollider>();
            gc.sharedMesh = meshes.ToothedGearLarge;
            gc.convex = true;

            var veil = CreateMeshGo("PortalVortexVeil", meshes.PortalVeil, mats.PortalVortex, false);
            veil.transform.SetParent(root.transform, false);
            veil.AddComponent<ClockworkPassable>().reason = "clockwork gateway return portal vortex";

            var lightGo = new GameObject("PortalBeaconLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.1f, 1.2f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = ClockworkPalette.SunsetGold;
            lt.range = 16f;
            lt.intensity = 3.2f;
            lt.shadows = LightShadows.None;

            marker.outerGearRing = gearCrown.transform;
            marker.portalLight   = lt;
            return root;
        }

        static GameObject CreateMeshGo(string name, Mesh mesh, Material mat, bool withMeshCollider)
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

        static MatBundle BuildMaterials(ClockworkTextureFactory.TextureBundle tex)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var b = new MatBundle
            {
                Sky            = SaveMat("Mat_ClockworkSky", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkSky")),
                Foliage        = SaveMat("Mat_BrassFoliage", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkBrassFoliage")),
                SunHalo        = SaveMat("Mat_MechanicalSunHalo", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkSunHalo")),
                PortalVortex   = SaveMat("Mat_ClockworkPortalVortex", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkPortalVortex")),
                MeridianGlow   = SaveMat("Mat_MeridianGlow", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkMeridianGlow")),
                Brass          = SaveLitMat("Mat_BurnishedBrass", lit, Color.white, tex.BrassAlbedo, tex.BrassNormal, 0.86f, 0.70f),
                AgedCopper     = SaveLitMat("Mat_AgedCopper", lit, new Color(0.86f, 0.56f, 0.36f), tex.BrassAlbedo, tex.BrassNormal, 0.82f, 0.62f),
                VerdigrisBrass = SaveLitMat("Mat_VerdigrisBrass", lit, new Color(0.45f, 0.86f, 0.78f), tex.BrassAlbedo, tex.BrassNormal, 0.64f, 0.52f),
                OrchardEarth   = SaveLitMat("Mat_OrchardEarth", lit, Color.white, tex.EarthAlbedo, tex.EarthNormal, 0.06f, 0.34f),
                OrchardStone   = SaveLitMat("Mat_OrchardStone", lit, Color.white, tex.StoneAlbedo, tex.StoneNormal, 0.14f, 0.46f),
                WatchDial      = SaveLitMat("Mat_WatchDial", lit, Color.white, tex.WatchDialAlbedo, null, 0.10f, 0.78f, ClockworkPalette.EnamelCream * 0.55f),
                Porcelain      = SaveLitMat("Mat_AutomatonPorcelain", lit, Color.white, tex.PorcelainAlbedo, tex.PorcelainNormal, 0.18f, 0.84f),
                SunCore        = SaveLitMat("Mat_MechanicalSunCore", lit, ClockworkPalette.SunsetGold, null, null, 0.35f, 0.85f, ClockworkPalette.SunsetGold * 3.8f),
                OpalJewel      = SaveLitMat("Mat_OpalWatchJewel", lit, ClockworkPalette.OpalCyan, null, null, 0.2f, 0.94f, ClockworkPalette.OpalCyan * 2.4f),
                QuestGoldJewel = SaveLitMat("Mat_QuestGoldJewel", lit, ClockworkPalette.SunsetGold, null, null, 0.4f, 0.92f, ClockworkPalette.SunsetGold * 2.8f),
                Astrolabe      = SaveLitMat("Mat_AstrolabeFamiliar", lit, ClockworkPalette.SunsetGold, null, null, 0.85f, 0.82f, ClockworkPalette.SunsetGold * 1.9f),
                RustMoth       = SaveLitMat("Mat_RustMoth", lit, new Color(0.22f, 0.10f, 0.16f), null, null, 0.72f, 0.58f, ClockworkPalette.RubyBearing * 1.65f),
                QuestPlume     = SaveMat("Mat_QuestBeaconPlume", Shader.Find("Elsewhere/ClockworkOrchard/ClockworkSunHalo"))
            };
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
                mat.SetFloat("_BumpScale", 1.05f);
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
            string path = Path.Combine(RootDir, "ClockworkPostProcessProfile.asset");
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.86f);
            bloom.intensity.Override(0.56f);
            bloom.scatter.Override(0.70f);
            bloom.tint.Override(new Color(1.0f, 0.86f, 0.72f));

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var vig = profile.Add<Vignette>(true);
            vig.color.Override(new Color(0.10f, 0.04f, 0.14f));
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.42f);

            var adj = profile.Add<ColorAdjustments>(true);
            adj.postExposure.Override(0.10f);
            adj.contrast.Override(11f);
            adj.saturation.Override(15f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static void ConfigureRenderSettings(Material sky)
        {
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ClockworkPalette.AmbientSkyWarm;
            RenderSettings.ambientEquatorColor = ClockworkPalette.AmbientEqWarm;
            RenderSettings.ambientGroundColor = ClockworkPalette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ClockworkPalette.FogWarmSunset;
            RenderSettings.fogDensity = ClockworkPalette.FogDensity;
        }
    }
}
#endif
