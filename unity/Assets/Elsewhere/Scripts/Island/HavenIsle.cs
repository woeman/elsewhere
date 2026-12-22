using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Haven Isle's ground, ported line by line from Will's Gemini file
    /// (realms/original/haven-isle-citadel-portal.html, function terrainH). All numbers here are in
    /// that file's coordinates: x east, z south (so north is -z). Build.U converts a point to Unity.
    ///
    /// Changes from the original, each asked for by Will on 18 Dec 2026:
    ///  - the cliff round the castle is jagged and rocky (Crags), not smooth;
    ///  - the switchback trail is cut narrower so it reads as a ledge with drops beside it;
    ///  - the old lodge's terraces are gone; the castle sits on its own built floors (CastleFloor),
    ///    with the ground inside the walls lowered so there is room for a dungeon;
    ///  - the shallow gorge east of the castle is now a deep chasm crossed by a stone bridge.
    /// </summary>
    public static class HavenIsle
    {
        // ---- Places (island file coordinates) ----
        public const float FloorY = 3.10f;               // homestead floor
        public const float CastleFloor = 17.7f;          // courtyard, gate and great hall floor (top)
        public const float CastleGround = 11.5f;         // ground inside the walls, under the dungeon
        public const float DungeonFloor = 11.9f;
        public const float SeaLevel = 0.02f;

        // Castle outer walls x[-20, 14], z[-136, -107.5]; inner yard x[-18, 12], z[-134, -109.5].
        public const float CastleX0 = -20f, CastleX1 = 14f, CastleZ0 = -136f, CastleZ1 = -107.5f;

        public static readonly Vector3[] MountainTrail =
        {
            new Vector3(1.5f, 4.95f, -49.0f), new Vector3(-3.5f, 6.25f, -62.0f), new Vector3(-11.5f, 8.65f, -74.0f),
            new Vector3(-17.5f, 11.20f, -84.5f), new Vector3(-14.5f, 13.50f, -92.0f), new Vector3(4.5f, 15.70f, -97.5f),
            new Vector3(6.8f, 16.95f, -103.2f), new Vector3(-1.8f, 17.66f, -106.2f)
        };

        public static readonly Vector3[] TwinTrail =
        {
            new Vector3(23.2f, 21.82f, -123.3f), new Vector3(29.2f, 24.35f, -119.6f),
            new Vector3(35.4f, 27.05f, -122.4f), new Vector3(36.0f, 28.72f, -128.0f)
        };

        // ---- Helpers that behave exactly like the file's JavaScript ----
        static float SS(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t; // unclamped, like the file
        static float Hypot(float a, float b) => Mathf.Sqrt(a * a + b * b);
        static float Sq(float a) => a * a;

        public static float DistToSegment(float px, float pz, float ax, float az, float bx, float bz, out float t)
        {
            float vx = bx - ax, vz = bz - az, wx = px - ax, wz = pz - az;
            float L2 = vx * vx + vz * vz;
            t = L2 > 1e-6f ? Mathf.Clamp01((wx * vx + wz * vz) / L2) : 0f;
            return Hypot(px - (ax + vx * t), pz - (az + vz * t));
        }

        /// <summary>Distance from a point to the main mountain trail, and the trail's height there.</summary>
        public static float TrailDistance(float x, float z, out float trailY)
        {
            float best = 1e9f; trailY = 0f;
            for (int i = 0; i < MountainTrail.Length - 1; i++)
            {
                var a = MountainTrail[i]; var b = MountainTrail[i + 1];
                float d = DistToSegment(x, z, a.x, a.z, b.x, b.z, out float t);
                if (d < best) { best = d; trailY = Lerp(a.y, b.y, t); }
            }
            return best;
        }

        public static float CoastRadius(float ang)
        {
            const float PI = Mathf.PI;
            float southCove = -9.5f * Mathf.Exp(-Sq((ang - PI / 2) * 2.2f));
            float westBay = -8.5f * Mathf.Exp(-Sq((Mathf.Abs(ang) - 2.94f) * 2.5f));
            float eastHeadland = 9.0f * Mathf.Exp(-Sq(ang * 2.1f));
            float northPeninsula = 54.0f * Mathf.Exp(-Sq((ang + PI / 2) * 1.54f));
            return 115.0f + 7.2f * Mathf.Sin(2 * ang + 0.45f) + 5.2f * Mathf.Cos(3 * ang - 0.7f) + 3.1f * Mathf.Sin(5 * ang + 1.1f)
                   + southCove + westBay + eastHeadland + northPeninsula;
        }

        /// <summary>Distance outside the castle's outer walls (0 inside).</summary>
        public static float CastleDistance(float x, float z)
            => Hypot(Mathf.Max(0, Mathf.Abs(x + 3f) - 17f), Mathf.Max(0, Mathf.Abs(z + 121.75f) - 14.25f));

        /// <summary>Sharp ridged noise for the castle cliff: broken faces, not smooth hills.</summary>
        static float Crags(float x, float z)
        {
            float n1 = 1f - Mathf.Abs(Mathf.Sin(x * 0.23f + Mathf.Sin(z * 0.11f) * 2.1f));
            float n2 = 1f - Mathf.Abs(Mathf.Sin(z * 0.29f + Mathf.Cos(x * 0.13f) * 1.7f));
            float n3 = 1f - Mathf.Abs(Mathf.Sin((x + z) * 0.41f + 1.3f));
            float n4 = 1f - Mathf.Abs(Mathf.Sin((x - z) * 0.67f));
            return n1 * n1 * 0.42f + n2 * n2 * 0.3f + n3 * n3 * 0.16f + n4 * n4 * 0.12f; // 0..1, peaks are sharp
        }

        /// <summary>Ground height at (x, z) in the island file's coordinates.</summary>
        public static float Height(float x, float z)
        {
            float r = Hypot(x, z), ang = Mathf.Atan2(z, x), R = CoastRadius(ang);
            float u = r / R;
            if (u > 1.36f) return -4.8f;
            float h = 2.65f * (1 - SS(0.70f, 1.02f, u)) - 4.3f * SS(0.98f, 1.34f, u);
            h += 2.45f * Mathf.Exp(-(Sq(x - 2) + Sq(z + 54)) / 920f);
            h += 2.15f * Mathf.Exp(-(Sq(x - 48) + Sq(z + 52)) / 780f);
            h += 3.95f * Mathf.Exp(-(Sq(x - 92) + Sq(z + 9)) / 360f);
            h += 1.45f * Mathf.Exp(-(Sq(x + 46) + Sq(z + 52)) / 880f);
            h += 4.85f * Mathf.Exp(-(Sq(x + 43) + Sq(z + 17.5f)) / 135f);
            h += 1.65f * Mathf.Exp(-(Sq(x + 68) + Sq(z - 54)) / 360f);
            h += 0.24f * Mathf.Sin(x * 0.065f) * Mathf.Cos(z * 0.065f) + 0.11f * Mathf.Sin(x * 0.15f + z * 0.12f);

            if (z < -50 && u < 1.15f)
            {
                float coastFade = 1 - SS(0.84f, 1.01f, u);
                float foothills = 10.3f * Mathf.Exp(-(Sq((x - 10.0f) / 50.0f) + Sq((z + 115.0f) / 34.0f)));
                float peakA = 14.5f * Mathf.Exp(-(Sq((x + 5.4f) / 25.5f) + Sq((z + 126.0f) / 22.0f)));
                float southShoulder = 5.4f * Mathf.Exp(-(Sq((x + 4.0f) / 24.0f) + Sq((z + 98.0f) / 18.0f)));
                float peakB = 19.2f * Mathf.Exp(-(Sq((x - 36.0f) / 17.5f) + Sq((z + 128.0f) / 16.5f)));
                float saddleDip = -4.9f * Mathf.Exp(-(Sq((x - 16.2f) / 7.4f) + Sq((z + 123.3f) / 12.5f)));
                float crags = (0.65f * Mathf.Sin(x * 0.19f + z * 0.14f) + 0.42f * Mathf.Cos(x * 0.31f - z * 0.27f)) * SS(-78, -112, z);
                h += (foothills + peakA + southShoulder + peakB + saddleDip + crags) * coastFade;

                // New: jagged rock round the castle (Will: "a lot more jagged, rockier").
                float dc = CastleDistance(x, z);
                float twin = Hypot(x - 36f, z + 128f);
                float jag = SS(1.5f, 5f, dc) * (1 - SS(42f, 62f, dc)) * SS(-92f, -100f, z) * SS(5f, 9f, twin) * coastFade;
                if (jag > 0) h += jag * (Crags(x, z) - 0.32f) * 6.5f;

                // Trail: cut narrower than the original (full grade within 1.1 m instead of 1.5 m,
                // fading out by 2.6 m instead of 4.4 m), so the drop starts right beside your feet.
                for (int i = 0; i < MountainTrail.Length - 1; i++)
                {
                    var a = MountainTrail[i]; var b = MountainTrail[i + 1];
                    float d = DistToSegment(x, z, a.x, a.z, b.x, b.z, out float t);
                    if (d < 2.6f) h = Lerp(h, Lerp(a.y, b.y, t), (1 - SS(1.1f, 2.6f, d)) * 0.96f);
                }

                // East bridgehead (kept from the original).
                float wBrE = 1 - SS(0, 1.6f, Hypot(Mathf.Max(0, Mathf.Abs(x - 23.4f) - 1.3f), Mathf.Max(0, Mathf.Abs(z + 123.3f) - 1.7f)));
                h = Lerp(h, 21.58f, wBrE);

                // Arrival terrace outside the gate (kept from the original).
                float dXC = Mathf.Max(0, Mathf.Abs(x + 4.1f) - 10.2f);
                float wCourt = (1 - SS(0, 2.4f, dXC)) * SS(-109.5f, -107.6f, z) * (1 - SS(-104.8f, -101.6f, z));
                h = Lerp(h, 17.64f, wCourt);

                // Twin-peak trail and lookout (kept from the original).
                {
                    float bestD = 99, bestY = h;
                    for (int i = 0; i < TwinTrail.Length - 1; i++)
                    {
                        var a = TwinTrail[i]; var b = TwinTrail[i + 1];
                        float d = DistToSegment(x, z, a.x, a.z, b.x, b.z, out float t);
                        if (d < bestD) { bestD = d; bestY = Lerp(a.y, b.y, t); }
                    }
                    if (bestD < 4.4f && x > 23.15f) h = Lerp(h, bestY, (1 - SS(1.85f, 4.4f, bestD)) * SS(23.15f, 23.7f, x) * 0.96f);
                }
                float wTwinTop = 1 - SS(3.3f, 6.5f, Hypot(x - 36.0f, z + 128.0f));
                h = Lerp(h, 28.72f, wTwinTop);

                // New: the ground inside the castle walls drops to 11.5 m. The walls are 2 m thick,
                // so this edge stays hidden inside them, and the floors above are built.
                float inner = Hypot(Mathf.Max(0, Mathf.Abs(x + 3f) - 15f), Mathf.Max(0, Mathf.Abs(z + 121.75f) - 12.25f));
                h = Lerp(h, CastleGround, 1 - SS(0f, 1.0f, inner));

                // Fix (Will, 18 Dec: "the gate is sort of blocked"): the crags rose about 2 m above the floor
                // inside the gate passage and the postern. Keep the rock under the floor there.
                if (x > -5.1f && x < 1.5f && z > -110.5f && z < -106.9f) h = Mathf.Min(h, CastleFloor - 0.15f);
                if (x > 11.0f && x < 14.6f && z > -125.6f && z < -121.0f) h = Mathf.Min(h, CastleFloor - 0.15f);

                // New: a deep chasm between the castle's east wall and the east bridgehead.
                float cm = SS(14.2f, 15.4f, x) * SS(22.6f, 21.6f, x) * (1 - SS(7f, 9f, Mathf.Abs(z + 123.3f)));
                if (cm > 0) h = Mathf.Min(h, Lerp(h, 6.0f, cm));
            }

            float dxH = Mathf.Max(0, Mathf.Abs(x + 7.5f) - 16.0f), dzH = Mathf.Max(0, Mathf.Abs(z + 5.5f) - 8.5f);
            float wHouse = 1 - SS(0, 6.5f, Hypot(dxH, dzH));
            h = Lerp(h, 2.65f, wHouse);

            float wPool = 1 - SS(3.4f, 7.8f, Hypot((x + 34.5f) * 0.78f, (z + 7.4f) * 1.05f));
            h = Lerp(h, 1.30f, wPool * (1 - wHouse));
            float wJBank = 1 - SS(0.8f, 3.0f, Mathf.Min(Hypot(x + 29.0f, z + 3.5f), Hypot(x + 29.0f, z + 10.9f)));
            h = Lerp(h, 2.20f, wJBank * 0.75f);
            if (x < -36 && x > -118)
            {
                float creekZ = CreekZ(x);
                float cd = Mathf.Abs(z - creekZ);
                float bedY = Lerp(1.28f, -0.72f, SS(-38, -104, x));
                if (cd < 5.2f)
                {
                    float cw = (1 - SS(1.4f, 4.9f, cd)) * SS(-35, -40, x);
                    h = Lerp(h, Mathf.Min(h, bedY), cw);
                }
                float wWBank = 1 - SS(1.0f, 3.8f, Mathf.Min(Hypot(x + 66.0f, z + 3.2f), Hypot(x + 66.0f, z + 12.3f)));
                h = Lerp(h, 2.16f, wWBank * 0.85f);
            }

            float dxK = Mathf.Max(0, Mathf.Abs(x - 19.0f) - 9.5f), dzK = Mathf.Max(0, Mathf.Abs(z + 10.0f) - 13.5f);
            float wPotager = 1 - SS(0, 5.2f, Hypot(dxK, dzK));
            h = Lerp(h, 2.32f, wPotager * (1 - wHouse * 0.92f));

            float dxB = Mathf.Max(0, Mathf.Abs(x + 11.6f) - 9.2f), dzB = Mathf.Max(0, Mathf.Abs(z + 34.0f) - 7.5f);
            float wBarn = 1 - SS(0, 5.5f, Hypot(dxB, dzB));
            h = Lerp(h, 2.80f, wBarn);

            float dxE = Mathf.Max(0, Mathf.Abs(x - 44.0f) - 33.0f), dzE = Mathf.Max(0, Mathf.Abs(z - 13.0f) - 36.0f);
            float wEastCrops = 1 - SS(0, 8.0f, Hypot(dxE, dzE));
            h = Lerp(h, 2.35f + 0.10f * Mathf.Sin(x * 0.06f) * Mathf.Cos(z * 0.06f), wEastCrops * (1 - wPotager * 0.85f) * (1 - wHouse));

            float dxW = Mathf.Max(0, Mathf.Abs(x + 40.5f) - 25.0f), dzW = Mathf.Max(0, Mathf.Abs(z - 32.0f) - 21.5f);
            float wWheat = 1 - SS(0, 7.5f, Hypot(dxW, dzW));
            h = Lerp(h, 2.28f + 0.16f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.07f), wWheat * (1 - wHouse));

            float wGaz = 1 - SS(3.6f, 8.5f, Hypot(x - 92.0f, z + 9.0f));
            h = Lerp(h, 5.85f, wGaz);

            float wJetty = 1 - SS(3.0f, 12.0f, Hypot(x + 1.5f, Mathf.Max(0, Mathf.Abs(z - 84) - 6)));
            h = Lerp(h, Mathf.Max(h, 0.84f * (1 - SS(82, 92, z))), wJetty * 0.55f);
            return h;
        }

        public static float CreekZ(float x) => -7.2f + Mathf.Sin((x + 38) * 0.085f) * 3.2f;

        /// <summary>Height in Unity coordinates (north is +z).</summary>
        public static float HeightUnity(float ux, float uz) => Height(ux, -uz);

        /// <summary>Named places for the HUD (island file coordinates), nearest one wins.</summary>
        public static readonly (string name, float x, float z, string about)[] Places =
        {
            ("Launch pad", 68f, 22f, "The spaceship. E / X to board, then up into space"),
            ("Rooster yard", -3f, 26f, "A massive, furious rooster. Don't make eye contact"),
            ("Homestead", -9.5f, -7.8f, "The farmhouse, the well and the front lane"),
            ("Red barn and silo", -12.5f, -34.5f, "Walk-in timber barn and the stone grain silo"),
            ("Windmill", -24f, -24.5f, "The old mill above the farmyard"),
            ("Potager and glasshouse", 17.5f, -13.8f, "Glasshouse, birdbath and six raised beds"),
            ("Wheat paddock", -40.5f, 32f, "Wind-rippled wheat and a scarecrow"),
            ("Sweetcorn paddock", 33f, 30f, "Rows of tall maize"),
            ("Sunflowers and pumpkins", 55f, -9f, "The east terrace"),
            ("Vineyard and lavender", 47f, -43f, "Trellised vines on the north-east slope"),
            ("Sheep meadow", -48f, -35f, "Ewes on the north-west downs"),
            ("Cattle downs", -37f, -66.5f, "Cattle on the northern ridge"),
            ("Orchard ridge", 1f, -54f, "Fruit trees where the trail begins"),
            ("Waterfall gorge", -37f, -8f, "Two-tier falls, the lagoon and the willow"),
            ("Cliff gazebo", 92f, -9f, "Pavilion on the eastern bluff"),
            ("Boatshed and jetty", 0f, 95f, "The cove, the pier and a rowboat"),
            ("Sea grotto", -18.5f, 93.2f, "A cave in the rocks. Sealed for now."),
            ("Lighthouse", -174f, -9.5f, "Out on its own islet. Swim for it."),
            ("Switchback trail", -12f, -88f, "A narrow ledge up the cliff. Mind the drop."),
            ("Castle gate", -1.8f, -105.2f, "The gatehouse of the castle on the cliff"),
            ("Courtyard", -3f, -114.5f, "Cold stone, braziers and the arcane well"),
            ("Great hall", -6f, -127f, "Vaulted hall, hearth, banners and the sleeping portal"),
            ("Tower stair", 8f, -127f, "A spiral stair to the battlements"),
            ("Stone bridge", 18.5f, -123.3f, "Over the chasm to the twin peak"),
            ("Longship jetty", 54f, 84f, "Stone jetty and the longship. E / X to board. The vesper bell hangs by the ramp"),
            ("Practice range", 76f, 48f, "Targets and straw dummies. Take the bow, or throw fireballs"),
            ("Feasting hall", -6f, -131f, "Long tables, a roaring hearth and the beer maid"),
            ("Twin peak lookout", 35f, -126.8f, "A telescope facing the castle, and the dragon horn: E / X to call the dragon"),
        };
    }
}
