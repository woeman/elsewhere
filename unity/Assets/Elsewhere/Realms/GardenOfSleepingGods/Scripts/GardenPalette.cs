using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Single art-bible source of truth for The Garden of Sleeping Gods:
    /// dusk psychedelic low-poly dark-fantasy palette, slowly turning sky keyframes,
    /// shared shader property IDs, and deterministic basin terrain height function.
    /// </summary>
    public static class GardenPalette
    {
        // Shared spatial constants (y >= 2.0f everywhere so HavenIsle.SeaLevel (-1.03f) never triggers swimming)
        public const float WaterY = 2.0f;
        public const float TerrainHalfSize = 112f;
        public static readonly Vector2 LakeCenter = new Vector2(0f, 10f);
        public const float LakeRadiusX = 34f;
        public const float LakeRadiusZ = 27f;

        public static readonly Vector3 ArrivalXZ = new Vector3(0f, 0f, -45f);
        public static readonly Vector3 ReturnArchXZ = new Vector3(0f, 0f, -56.5f);

        // Three unnamed monumental sleeping stone gods framing the garden hollow close to the black mirror lake
        public static readonly Vector2 NorthGodXZ = new Vector2(-3f, 47.5f);
        public static readonly Vector2 WestGodXZ = new Vector2(-43f, 11f);
        public static readonly Vector2 EastGodXZ = new Vector2(44f, 8f);

        // Four quiet empty lore-stone spots (no named characters, no knight)
        public static readonly Vector2[] LoreStoneSpots =
        {
            new Vector2(-11.5f, -34.5f), // South-west terrace overlooking the black lake
            new Vector2(-28.5f, -8.5f),  // Beside the outstretched stone hand by the western shore
            new Vector2(32.5f, -15.5f),  // Whispering willow bend on the eastern trail
            new Vector2(16.5f, 39.5f),   // High mossy overlook facing the northern sleeping god
        };

        // Core material swatches (painterly moody dusk dark-fantasy, never cute or neon)
        public static readonly Color MossDeep = new Color(0.11f, 0.17f, 0.13f, 1f);
        public static readonly Color MossVelvet = new Color(0.16f, 0.24f, 0.17f, 1f);
        public static readonly Color MossDuskTip = new Color(0.24f, 0.31f, 0.24f, 1f);
        public static readonly Color EarthWet = new Color(0.10f, 0.09f, 0.11f, 1f);
        public static readonly Color GodStone = new Color(0.32f, 0.36f, 0.38f, 1f);
        public static readonly Color GodStonePale = new Color(0.44f, 0.46f, 0.48f, 1f);
        public static readonly Color BasaltDark = new Color(0.14f, 0.15f, 0.18f, 1f);
        public static readonly Color ObsidianArch = new Color(0.06f, 0.05f, 0.09f, 1f);
        public static readonly Color BarkAncient = new Color(0.17f, 0.13f, 0.14f, 1f);
        public static readonly Color WillowLeafBase = new Color(0.16f, 0.25f, 0.23f, 1f);
        public static readonly Color WillowLeafTip = new Color(0.32f, 0.44f, 0.42f, 1f);
        public static readonly Color YewLeafBase = new Color(0.12f, 0.19f, 0.16f, 1f);
        public static readonly Color YewLeafTip = new Color(0.27f, 0.34f, 0.31f, 1f);
        public static readonly Color HedgeBase = new Color(0.11f, 0.18f, 0.15f, 1f);
        public static readonly Color HedgeTip = new Color(0.25f, 0.33f, 0.29f, 1f);
        public static readonly Color FernBase = new Color(0.15f, 0.25f, 0.18f, 1f);
        public static readonly Color FernTip = new Color(0.32f, 0.44f, 0.30f, 1f);
        public static readonly Color ReedBase = new Color(0.22f, 0.25f, 0.20f, 1f);
        public static readonly Color ReedTip = new Color(0.45f, 0.42f, 0.34f, 1f);

        // Eerie flower & pollen accents
        public static readonly Color MoonbloomPetal = new Color(0.68f, 0.62f, 0.78f, 1f);
        public static readonly Color MoonbloomCoreGlow = new Color(1.55f, 1.05f, 0.62f, 1f);
        public static readonly Color OrchidPetal = new Color(0.48f, 0.22f, 0.46f, 1f);
        public static readonly Color OrchidCoreGlow = new Color(0.75f, 1.45f, 1.38f, 1f);
        public static readonly Color PollenGold = new Color(1.0f, 0.82f, 0.48f, 0.85f);
        public static readonly Color PollenTeal = new Color(0.55f, 0.94f, 0.88f, 0.75f);

        // Shared shader global property IDs (synced between GardenSky & GardenBlackLake)
        public static readonly int SkyLiveId = Shader.PropertyToID("_GardenSkyLive");
        public static readonly int SkyPhaseId = Shader.PropertyToID("_GardenSkyPhase");
        public static readonly int SkyZenithId = Shader.PropertyToID("_GardenSkyZenith");
        public static readonly int SkyMidId = Shader.PropertyToID("_GardenSkyMid");
        public static readonly int SkyHorizonId = Shader.PropertyToID("_GardenSkyHorizon");
        public static readonly int SkyAuroraAId = Shader.PropertyToID("_GardenSkyAuroraA");
        public static readonly int SkyAuroraBId = Shader.PropertyToID("_GardenSkyAuroraB");
        public static readonly int SkySunColorId = Shader.PropertyToID("_GardenSkySunColor");
        public static readonly int SkySunDirId = Shader.PropertyToID("_GardenSkySunDir");
        public static readonly int BreathPulseId = Shader.PropertyToID("_GardenBreathPulse");

        public struct SkyState
        {
            public Color Zenith;
            public Color Mid;
            public Color Horizon;
            public Color AuroraA;
            public Color AuroraB;
            public Color SunColor;
            public Color FogColor;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public Vector3 SunDir;
            public float PhaseRadians;
        }

        static readonly SkyState[] Keyframes =
        {
            // 0: Amethyst-Ember Dusk
            new SkyState
            {
                Zenith = new Color(0.06f, 0.07f, 0.17f),
                Mid = new Color(0.21f, 0.13f, 0.30f),
                Horizon = new Color(0.46f, 0.25f, 0.31f),
                AuroraA = new Color(0.28f, 0.60f, 0.58f),
                AuroraB = new Color(0.64f, 0.28f, 0.56f),
                SunColor = new Color(1.00f, 0.65f, 0.42f),
                FogColor = new Color(0.20f, 0.21f, 0.27f),
                AmbientSky = new Color(0.32f, 0.35f, 0.46f),
                AmbientEquator = new Color(0.25f, 0.23f, 0.29f),
                AmbientGround = new Color(0.11f, 0.13f, 0.14f),
            },
            // 1: Verdigris-Plum Gloaming
            new SkyState
            {
                Zenith = new Color(0.05f, 0.10f, 0.17f),
                Mid = new Color(0.15f, 0.20f, 0.30f),
                Horizon = new Color(0.33f, 0.37f, 0.40f),
                AuroraA = new Color(0.34f, 0.68f, 0.56f),
                AuroraB = new Color(0.66f, 0.24f, 0.44f),
                SunColor = new Color(0.95f, 0.68f, 0.50f),
                FogColor = new Color(0.17f, 0.24f, 0.26f),
                AmbientSky = new Color(0.29f, 0.39f, 0.44f),
                AmbientEquator = new Color(0.22f, 0.26f, 0.29f),
                AmbientGround = new Color(0.10f, 0.14f, 0.13f),
            },
            // 2: Nocturnal Orchid-Gold
            new SkyState
            {
                Zenith = new Color(0.08f, 0.05f, 0.16f),
                Mid = new Color(0.25f, 0.13f, 0.30f),
                Horizon = new Color(0.48f, 0.28f, 0.36f),
                AuroraA = new Color(0.74f, 0.54f, 0.32f),
                AuroraB = new Color(0.48f, 0.28f, 0.70f),
                SunColor = new Color(0.98f, 0.60f, 0.46f),
                FogColor = new Color(0.22f, 0.18f, 0.26f),
                AmbientSky = new Color(0.34f, 0.30f, 0.44f),
                AmbientEquator = new Color(0.27f, 0.22f, 0.28f),
                AmbientGround = new Color(0.12f, 0.12f, 0.14f),
            },
            // 3: Slate-Sapphire Twilight
            new SkyState
            {
                Zenith = new Color(0.05f, 0.08f, 0.16f),
                Mid = new Color(0.14f, 0.21f, 0.29f),
                Horizon = new Color(0.38f, 0.30f, 0.38f),
                AuroraA = new Color(0.30f, 0.58f, 0.68f),
                AuroraB = new Color(0.60f, 0.28f, 0.52f),
                SunColor = new Color(0.96f, 0.66f, 0.44f),
                FogColor = new Color(0.18f, 0.22f, 0.27f),
                AmbientSky = new Color(0.30f, 0.37f, 0.46f),
                AmbientEquator = new Color(0.23f, 0.24f, 0.30f),
                AmbientGround = new Color(0.11f, 0.13f, 0.15f),
            },
        };

        /// <summary>Evaluates smoothly turning dusk sky colours for normalized cycle t in [0, 1).</summary>
        public static SkyState EvaluateSky(float normalizedCycle)
        {
            float c = normalizedCycle - Mathf.Floor(normalizedCycle);
            float scaled = c * Keyframes.Length;
            int idxA = Mathf.FloorToInt(scaled) % Keyframes.Length;
            int idxB = (idxA + 1) % Keyframes.Length;
            float frac = scaled - Mathf.Floor(scaled);
            float s = frac * frac * (3f - 2f * frac);

            SkyState a = Keyframes[idxA];
            SkyState b = Keyframes[idxB];

            float phaseRad = c * Mathf.PI * 2f;
            float sunYaw = -124f + Mathf.Sin(phaseRad) * 18f;
            float sunPitch = 13.5f + Mathf.Cos(phaseRad) * 2.5f;
            Vector3 sunDir = -(Quaternion.Euler(sunPitch, sunYaw, 0f) * Vector3.forward);

            return new SkyState
            {
                Zenith = Color.Lerp(a.Zenith, b.Zenith, s),
                Mid = Color.Lerp(a.Mid, b.Mid, s),
                Horizon = Color.Lerp(a.Horizon, b.Horizon, s),
                AuroraA = Color.Lerp(a.AuroraA, b.AuroraA, s),
                AuroraB = Color.Lerp(a.AuroraB, b.AuroraB, s),
                SunColor = Color.Lerp(a.SunColor, b.SunColor, s),
                FogColor = Color.Lerp(a.FogColor, b.FogColor, s),
                AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, s),
                AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, s),
                AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, s),
                SunDir = sunDir.normalized,
                PhaseRadians = phaseRad,
            };
        }

        public static void PushSkyGlobals(SkyState s, bool live)
        {
            Shader.SetGlobalFloat(SkyLiveId, live ? 1f : 0f);
            Shader.SetGlobalFloat(SkyPhaseId, s.PhaseRadians);
            Shader.SetGlobalColor(SkyZenithId, s.Zenith);
            Shader.SetGlobalColor(SkyMidId, s.Mid);
            Shader.SetGlobalColor(SkyHorizonId, s.Horizon);
            Shader.SetGlobalColor(SkyAuroraAId, s.AuroraA);
            Shader.SetGlobalColor(SkyAuroraBId, s.AuroraB);
            Shader.SetGlobalColor(SkySunColorId, s.SunColor);
            Shader.SetGlobalVector(SkySunDirId, new Vector4(s.SunDir.x, s.SunDir.y, s.SunDir.z, 0f));
        }

        /// <summary>
        /// Normalized radial distance from the elliptical black lake center (1.0 = exact shoreline).
        /// Includes subtle organic shoreline undulation so the lake is never a rigid geometric oval.
        /// </summary>
        public static float LakeRadial(float x, float z)
        {
            float dx = (x - LakeCenter.x) / LakeRadiusX;
            float dz = (z - LakeCenter.y) / LakeRadiusZ;
            float angle = Mathf.Atan2(dz, dx);
            float warp = 1f
                + 0.085f * Mathf.Sin(angle * 3f + 0.6f)
                + 0.055f * Mathf.Cos(angle * 5f - 1.1f)
                + 0.030f * Mathf.Sin(angle * 7f + 2.3f);
            return Mathf.Sqrt(dx * dx + dz * dz) / warp;
        }

        /// <summary>
        /// Smooth rolling organic basin terrain for The Garden of Sleeping Gods.
        /// Strictly non-blocky, continuous, and elevated safely above HavenIsle.SeaLevel.
        /// </summary>
        public static float TerrainHeight(float x, float z)
        {
            // Base undulating mossy garden floor
            float h = 4.6f
                + 1.15f * Mathf.Sin(x * 0.048f + 0.7f) * Mathf.Cos(z * 0.042f - 0.4f)
                + 0.55f * Mathf.Sin((x * 0.075f - z * 0.068f) + 1.2f)
                + 0.28f * Mathf.Cos(x * 0.13f + z * 0.11f);

            // Gentle elevated northern sanctuary rise where the sovereign sleeping god rests
            float northSlope = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 88f, z));
            h += northSlope * northSlope * 11.5f;

            // Gentle east & west overgrown garden terraces framing the sleeping gods
            float sideRise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f, 92f, Mathf.Abs(x)));
            h += sideRise * sideRise * 7.8f;

            // Organic asymmetrical enclosing ridge silhouette (with a scenic twilight saddle open behind the northern god!)
            float radial = Mathf.Sqrt(x * x + z * z);
            float ang = Mathf.Atan2(z, x);
            float ridgeShape = 0.68f + 0.34f * Mathf.Sin(ang * 3f + 0.7f) + 0.24f * Mathf.Cos(ang * 5f - 1.1f) + 0.14f * Mathf.Sin(ang * 8f + 2.1f);
            // Lower northern sky-saddle behind the Sovereign Sleeping God so the turning twilight sky frames its stone crown
            float northSaddle = 1f - 0.52f * Mathf.Exp(-Mathf.Pow((x + 3f) / 28f, 2f)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40f, 75f, z));
            float outerRim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(74f, 108f, radial));
            h += outerRim * outerRim * 23.0f * ridgeShape * northSaddle;

            // Carve the still black mirror lake basin cleanly down below WaterY (2.0f)
            float lr = LakeRadial(x, z);
            if (lr < 1.28f)
            {
                float shoreBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 1.28f, lr));
                float lakeBed = 0.65f + 0.35f * Mathf.SmoothStep(0f, 1f, lr);
                h = Mathf.Lerp(lakeBed, h, shoreBlend);
            }

            // Smooth level arrival terrace & obsidian return portal court on the southern rise
            float arriveDist = Vector2.Distance(new Vector2(x, z), new Vector2(ArrivalXZ.x, ArrivalXZ.z));
            if (arriveDist < 18f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.5f, 18f, arriveDist));
                h = Mathf.Lerp(5.2f, h, t);
            }

            float returnDist = Vector2.Distance(new Vector2(x, z), new Vector2(ReturnArchXZ.x, ReturnArchXZ.z));
            if (returnDist < 12f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.5f, 12f, returnDist));
                h = Mathf.Lerp(5.55f, h, t);
            }

            // Gently flatten the 4 empty lore-stone clearings so plinths sit cleanly flush
            for (int i = 0; i < LoreStoneSpots.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(x, z), LoreStoneSpots[i]);
                if (d < 6.5f)
                {
                    float spotTarget = i == 3 ? 6.8f : (i == 0 ? 4.8f : 4.3f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 6.5f, d));
                    h = Mathf.Lerp(spotTarget, h, t);
                }
            }

            return h;
        }

        public static Vector3 OnGround(float x, float z, float yOffset = 0f)
        {
            return new Vector3(x, TerrainHeight(x, z) + yOffset, z);
        }

        public static Vector3 GroundNormal(float x, float z)
        {
            const float eps = 0.6f;
            float hL = TerrainHeight(x - eps, z);
            float hR = TerrainHeight(x + eps, z);
            float hD = TerrainHeight(x, z - eps);
            float hU = TerrainHeight(x, z + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }
    }
}
