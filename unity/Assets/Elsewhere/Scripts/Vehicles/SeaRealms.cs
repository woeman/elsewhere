using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// One sea the longship can sail: Haven Isle's own waters, or a far sea reached through a portal
    /// (Will, 18 Dec 2026: "open a portal in front of the ship, and sail to different locations so that I
    /// can get super creative with sea roamers"). Each sea sits far from the others in the scene with its
    /// own water, sky, fog, swell, wind and props. To invent a new one, add a SeaRealm to SeaRealms.All
    /// (see the four below): a name, a place in the world, colours, and a Build that puts props round it.
    /// </summary>
    public class SeaRealm
    {
        public string Name, Blurb;
        /// <summary>Middle of this sea (Unity coordinates). Haven Isle's is the world origin.</summary>
        public Vector3 Centre;
        /// <summary>Where a portal drops the ship, relative to Centre, and which way it faces.</summary>
        public Vector3 Arrive;
        public float ArriveYaw;
        public Color Water = new Color(0.05f, 0.2f, 0.3f), WaterGlow = Color.black;
        /// <summary>Fog and sky; HasAir false keeps the island theme's own (Haven Isle).</summary>
        public bool HasAir = true;
        public Color Fog = Color.grey, Sky = Color.grey, Ambient = Color.grey;
        public float FogDensity = 0.006f;
        /// <summary>Wave height in metres, and the direction the wind blows towards (degrees, like yaw).</summary>
        public float Swell = 1f, WindYaw = 0f;
        public bool Storm;
        public Color PortalColour = new Color(0.3f, 0.9f, 1f);
        /// <summary>Puts this sea's props (islands, rocks, wrecks...) under the given group.</summary>
        public Action<Transform, SeaRealm> Build;
        /// <summary>Things the ship bumps into: x, z (Unity) and radius.</summary>
        public readonly List<Vector3> Rocks = new List<Vector3>();
        /// <summary>Whirlpools: x, z and radius; they spin the ship round.</summary>
        public readonly List<Vector3> Whirls = new List<Vector3>();
        public float Range = 2600f;
        /// <summary>An endless sea (the Wend): no edge, and it draws its own water and streams its own
        /// props round the ship (Scripts/Wend). Wave() asks WendSea for its height.</summary>
        public bool Endless;

        internal Transform root;
        internal Material water, portalMat;

        public Vector3 ArrivePoint => Centre + Arrive;
        public void Rock(float x, float z, float r) => Rocks.Add(new Vector3(Centre.x + x, Centre.z + z, r));
    }

    public static class SeaRealms
    {
        public static readonly List<SeaRealm> All = new List<SeaRealm>();
        public static SeaRealm Current { get; private set; }
        public static SeaRealm Home => All.Count > 0 ? All[0] : null;
        /// <summary>Raised when the ship arrives in another sea.</summary>
        public static event Action<SeaRealm> Entered;

        static Transform world;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            world = Build.Group(parent, "Seas");
            All.Clear();

            // ---- Haven Isle's own sea, with far islands to sail out to ----
            float a = 1.0f; // the longship jetty's bearing from the island's middle (three coordinates)
            Vector3 off = new Vector3(Mathf.Cos(a) * 300f, 0f, -Mathf.Sin(a) * 300f);
            All.Add(new SeaRealm
            {
                Name = "Haven Isle", Blurb = "Home waters", HasAir = false, Swell = 0.9f, WindYaw = 40f,
                Arrive = off, ArriveYaw = Mathf.Atan2(-off.x, -off.z) * Mathf.Rad2Deg,
                PortalColour = new Color(0.45f, 1f, 0.6f), Range = 2200f, Build = HomeWaters
            });
            // ---- The Wend: endless, first through the portal (Scripts/Wend/WendRove.cs). ----
            All.Add(WendRove.MakeRealm());
            // ---- The far seas. Add new ones here. ----
            All.Add(new SeaRealm
            {
                Name = "The Howling Deep", Blurb = "Open ocean in a storm without end",
                Centre = V(9000, 0, 0), Arrive = V(0, 0, -700), ArriveYaw = 0f,
                Water = new Color(0.04f, 0.07f, 0.08f), Fog = new Color(0.14f, 0.16f, 0.18f), Sky = new Color(0.08f, 0.09f, 0.11f),
                Ambient = new Color(0.16f, 0.18f, 0.22f), FogDensity = 0.0075f, Swell = 3.2f, WindYaw = 70f, Storm = true,
                PortalColour = new Color(0.55f, 0.7f, 1f), Build = HowlingDeep
            });
            All.Add(new SeaRealm
            {
                Name = "The Drowned Cove", Blurb = "A misty cove ringed by cliffs and wrecks",
                Centre = V(0, 0, 9000), Arrive = V(0, 0, -700), ArriveYaw = 0f,
                Water = new Color(0.06f, 0.12f, 0.11f), Fog = new Color(0.42f, 0.47f, 0.45f), Sky = new Color(0.38f, 0.43f, 0.42f),
                Ambient = new Color(0.34f, 0.38f, 0.37f), FogDensity = 0.016f, Swell = 0.45f, WindYaw = 10f,
                PortalColour = new Color(0.75f, 0.9f, 0.8f), Build = DrownedCove
            });
            All.Add(new SeaRealm
            {
                Name = "The Lumen Sea", Blurb = "A glowing psychedelic sea of giant mushrooms",
                Centre = V(-9000, 0, 0), Arrive = V(0, 0, -700), ArriveYaw = 0f,
                Water = new Color(0.05f, 0.25f, 0.35f), WaterGlow = new Color(0.05f, 0.45f, 0.55f),
                Fog = new Color(0.22f, 0.07f, 0.32f), Sky = new Color(0.10f, 0.02f, 0.18f), Ambient = new Color(0.45f, 0.2f, 0.6f),
                FogDensity = 0.0035f, Swell = 1.1f, WindYaw = -30f,
                PortalColour = new Color(1f, 0.35f, 0.95f), Build = LumenSea
            });

            Current = All[0];
            Raise(All[0]);
        }

        static void Raise(SeaRealm r)
        {
            if (r.root) return;
            r.root = Build.Group(world, r.Name);
            if (r == All[0]) r.water = Mats.Get("sea");
            else
            {
                r.water = new Material(Mats.Get("sea")) { name = "Sea: " + r.Name };
                r.water.SetColor("_BaseColor", r.Water);
                r.water.SetColor("_Color", r.Water);
                if (r.WaterGlow.maxColorComponent > 0.001f)
                {
                    r.water.EnableKeyword("_EMISSION");
                    r.water.SetColor("_EmissionColor", r.WaterGlow);
                }
            }
            // A wide flat sea; Haven Isle's sits just under the island's own.
            if (!r.Endless)
            {
                var mb = new MeshBuilder();
                float top = r == All[0] ? HavenIsle.SeaLevel - 0.06f : HavenIsle.SeaLevel;
                float R = r.Range + 900f;
                mb.Slab(r.Centre.x - R, r.Centre.x + R, r.Centre.z - R, r.Centre.z + R, top - 0.3f, top);
                Piece(r.root, "Open sea", mb, r.water, "water: sail it");
            }
            r.Build?.Invoke(r.root, r);
        }

        /// <summary>Sail into another sea (called by the portal).</summary>
        public static void Enter(SeaRealm r)
        {
            Raise(r);
            Current = r;
            Entered?.Invoke(r);
        }

        public static Material PortalMat(SeaRealm r)
        {
            if (r.portalMat == null) r.portalMat = NoFog.Plain(r.PortalColour * 0.6f, r.PortalColour * 2.2f);
            return r.portalMat;
        }

        /// <summary>How calm the water is here: Haven Isle's shallows are glassy, the open sea is not.</summary>
        static float Calm(Vector3 p)
        {
            if (Current != All[0]) return 1f;
            float d = new Vector2(p.x, p.z).magnitude;
            return 0.08f + 0.92f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(170f, 430f, d));
        }

        /// <summary>The sea's surface height at a point (the ship floats on this, the waves draw it).</summary>
        public static float Wave(float x, float z, float time)
        {
            var r = Current ?? (All.Count > 0 ? All[0] : null);
            if (r != null && r.Endless) return HavenIsle.SeaLevel + WendSea.Sample(x, z, time, false);
            float A = (r != null ? r.Swell : 0.5f) * Calm(new Vector3(x, 0, z));
            float w = (r != null ? r.WindYaw : 0f) * Mathf.Deg2Rad;
            float d1 = Mathf.Sin(w) * x + Mathf.Cos(w) * z;
            float d2 = Mathf.Sin(w + 0.6f) * x + Mathf.Cos(w + 0.6f) * z;
            float d3 = Mathf.Sin(w - 0.9f) * x + Mathf.Cos(w - 0.9f) * z;
            float h = 0.55f * Mathf.Sin(d1 * 0.165f - time * 1.27f)
                    + 0.30f * Mathf.Sin(d2 * 0.30f - time * 1.71f + 1.3f)
                    + 0.15f * Mathf.Sin(d3 * 0.57f - time * 2.36f + 2.1f);
            return HavenIsle.SeaLevel + 0.03f + A * (1f + h);
        }

        /// <summary>Would the ship run aground or into a rock here?</summary>
        public static bool Blocked(Vector3 p, float pad)
        {
            var r = Current;
            if (r == All[0] && HavenIsle.HeightUnity(p.x, p.z) > -1.3f) return true;
            foreach (var k in r.Rocks)
            {
                float dx = p.x - k.x, dz = p.z - k.y;
                if (dx * dx + dz * dz < (k.z + pad) * (k.z + pad)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ the seas' props

        static void HomeWaters(Transform g, SeaRealm r)
        {
            // Haven Isle's sea stacks and the lighthouse islet (three coordinates in IslandBuilder).
            foreach (var (x, z, rad) in new[] { (-138f, -42f, 7.5f), (-152f, 34f, 6.2f), (146f, -38f, 8f), (136f, 48f, 5.8f), (-174f, -9.5f, 17f) })
                r.Rocks.Add(new Vector3(x, -z, rad + 1f));

            // A volcano isle to the north-east, smoking.
            var rock = new MeshBuilder();
            var fire = new MeshBuilder();
            Vector3 vol = V(820, 0, 640);
            rock.Tapered(vol + V(0, -4, 0), 120f, 26f, 70f, 16);
            rock.Rock(vol + V(60, 0, -70), V(40, 22, 34), 11);
            fire.Ring(vol + V(0, 65.5f, 0), 24f, 14f, 1.2f, 16);
            fire.Sphere(vol + V(0, 64f, 0), V(15, 3, 15), 10, 4);
            r.Rocks.Add(new Vector3(vol.x, vol.z, 125f));
            // A rocky isle with a broken arch to the south-west.
            Vector3 arch = V(-760, 0, -560);
            rock.Rock(arch, V(70, 26, 55), 21, 0.4f);
            rock.Rock(arch + V(-70, 0, 20), V(14, 40, 14), 22, 0.3f);
            rock.Rock(arch + V(-30, 0, 30), V(14, 40, 14), 23, 0.3f);
            rock.Beam(arch + V(-70, 36, 20), arch + V(-30, 38, 30), 12f, 9f);
            r.Rocks.Add(new Vector3(arch.x, arch.z, 72f));
            r.Rocks.Add(new Vector3(arch.x - 70, arch.z + 20, 16f));
            r.Rocks.Add(new Vector3(arch.x - 30, arch.z + 30, 16f));
            // A cluster of stacks to the north-west and one to the east.
            foreach (var (x, z, rad, h) in new[] { (-620f, 720f, 18f, 46f), (-570f, 690f, 11f, 30f), (-655f, 655f, 9f, 24f), (930f, -260f, 16f, 38f), (975f, -300f, 8f, 22f) })
            {
                rock.Rock(V(x, h * 0.4f - 4f, z), V(rad, h, rad), (int)(x + z), 0.3f);
                r.Rocks.Add(new Vector3(x, z, rad + 2f));
            }
            Piece(g, "Far isles", rock, Mats.Get("basalt"), null);
            Piece(g, "Volcano glow", fire, NoFog.Plain(new Color(1f, 0.35f, 0.08f), new Color(3f, 0.9f, 0.15f)), "lava");
            Build.PointLight(g, "Volcano light", vol + V(0, 80, 0), new Color(1f, 0.45f, 0.15f), 220f, 3f, true);
            // A little sand cay with palms to the south-east.
            Vector3 cay = V(560, 0, -880);
            var sand = new MeshBuilder();
            sand.Sphere(cay + V(0, -9f, 0), V(46, 11, 34), 16, 6);
            Piece(g, "Sand cay", sand, Mats.Get("wheat"), null);
            var palms = new MeshBuilder();
            var fronds = new MeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                Vector3 b = cay + V(-18 + i * 9, 1.5f, (i % 2) * 8 - 4);
                Vector3 top = b + V(2.5f * Mathf.Sin(i), 11f, 1.5f);
                palms.Beam(b, top, 0.7f, 0.7f);
                for (int f = 0; f < 6; f++)
                {
                    float an = f * Mathf.PI / 3f + i;
                    fronds.Beam(top, top + V(Mathf.Cos(an) * 5.5f, -1.8f, Mathf.Sin(an) * 5.5f), 1.3f, 0.15f);
                }
            }
            Piece(g, "Palms", palms, Mats.Get("bark"), "palm trunks");
            Piece(g, "Palm fronds", fronds, Mats.Get("leaf"), "palm leaves");
            r.Rocks.Add(new Vector3(cay.x, cay.z, 44f));
        }

        static void HowlingDeep(Transform g, SeaRealm r)
        {
            var rock = new MeshBuilder();
            var rng = new System.Random(7);
            for (int i = 0; i < 18; i++)
            {
                float an = (float)rng.NextDouble() * Mathf.PI * 2f, d = 250f + (float)rng.NextDouble() * 1500f;
                float x = Mathf.Cos(an) * d, z = Mathf.Sin(an) * d;
                if (Mathf.Abs(x) < 60f && z < -400f) continue; // keep the arrival clear
                float rad = 10f + (float)rng.NextDouble() * 20f, h = 18f + (float)rng.NextDouble() * 40f;
                rock.Rock(r.Centre + V(x, h * 0.35f - 5f, z), V(rad, h, rad * 0.8f), 100 + i, 0.5f);
                r.Rock(x, z, rad + 2f);
            }
            // The lone lighthouse on its crag, light sweeping the storm.
            Vector3 lh = r.Centre + V(140, 0, 520);
            rock.Rock(lh + V(0, 2, 0), V(34, 20, 30), 55, 0.45f);
            r.Rock(140, 520, 36f);
            Piece(g, "Black rocks", rock, Mats.Get("obsidian"), null);
            var tower = new MeshBuilder();
            tower.Tapered(lh + V(0, 14, 0), 5f, 3.4f, 26f, 12);
            Piece(g, "Storm lighthouse", tower, Mats.Get("trim"), null);
            var lamp = new MeshBuilder();
            lamp.Cylinder(lh + V(0, 40, 0), 2.6f, 3f, 10);
            Piece(g, "Storm lamp", lamp, NoFog.Plain(new Color(1f, 0.9f, 0.6f), new Color(3f, 2.6f, 1.4f)), "lamp");
            var beamGo = new GameObject("Sweeping beam");
            beamGo.transform.SetParent(g, false);
            beamGo.transform.position = lh + V(0, 41.5f, 0);
            var beam = new MeshBuilder();
            beam.Beam(V(0, 0, 0), V(0, -6, 240), 5f, 5f);
            Piece(beamGo.transform, "Beam", beam, NoFog.Plain(new Color(1f, 0.95f, 0.7f), new Color(1.6f, 1.4f, 0.8f)), "light");
            beamGo.AddComponent<Spin>().degPerSec = 40f;
            Build.PointLight(g, "Storm lamp light", lh + V(0, 41.5f, 0), new Color(1f, 0.9f, 0.6f), 120f, 4f, false);

            // A whirlpool that spins the ship round.
            Whirlpool(g, r, V(-420, 0, 360), 75f, new Color(0.03f, 0.05f, 0.06f), new Color(0.6f, 0.75f, 0.8f));
            // A drowned mast sticking up out of the swell.
            var wreck = new MeshBuilder();
            Vector3 wr = r.Centre + V(300, 0, -180);
            wreck.Beam(wr + V(0, -3, 0), wr + V(4, 20, 2), 0.9f, 0.9f);
            wreck.Beam(wr + V(-3, 15, 1), wr + V(9, 17, 3), 0.5f, 0.5f);
            Piece(g, "Drowned mast", wreck, Mats.Get("darkwood"), null);
            r.Rock(300, -180, 4f);
        }

        static void DrownedCove(Transform g, SeaRealm r)
        {
            var cliffs = new MeshBuilder();
            for (int i = 0; i < 26; i++)
            {
                float an = i / 26f * Mathf.PI * 2f;
                // Leave the mouth of the cove open towards the arrival (south, -z).
                if (Mathf.Abs(Mathf.DeltaAngle(an * Mathf.Rad2Deg, -90f)) < 22f) continue;
                float d = 420f + 25f * Mathf.Sin(i * 2.3f);
                float x = Mathf.Cos(an) * d, z = Mathf.Sin(an) * d, h = 60f + 30f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                cliffs.Rock(r.Centre + V(x, h * 0.4f - 6f, z), V(58, h, 44), 300 + i, 0.35f);
                r.Rock(x, z, 55f);
            }
            foreach (var (x, z, rad, h) in new[] { (-120f, 60f, 12f, 34f), (90f, 140f, 9f, 26f), (160f, -60f, 14f, 30f), (-200f, -120f, 10f, 22f) })
            {
                cliffs.Rock(r.Centre + V(x, h * 0.4f - 4f, z), V(rad, h, rad), (int)(x * 3 + z), 0.3f);
                r.Rock(x, z, rad + 2f);
            }
            Piece(g, "Cove cliffs", cliffs, Mats.Get("cliff"), null);
            // A ruined tower on its rock with one window still lit.
            Vector3 tw = r.Centre + V(-40, 0, 230);
            var tower = new MeshBuilder();
            tower.Rock(tw + V(0, 2, 0), V(30, 16, 26), 77, 0.4f);
            tower.Tapered(tw + V(0, 10, 0), 7f, 6f, 28f, 10);
            for (int i = 0; i < 6; i++) tower.Slab(tw.x - 7 + i * 2.4f, tw.x - 6 + i * 2.4f, tw.z - 2, tw.z + 2, tw.y + 38, tw.y + 40 + (i % 2) * 2);
            Piece(g, "Ruined tower", tower, Mats.Get("dungeonstone"), null);
            var win = new MeshBuilder();
            win.Slab(tw.x - 1.2f, tw.x + 1.2f, tw.z - 6.3f, tw.z - 5.9f, tw.y + 26, tw.y + 29.5f);
            Piece(g, "Lit window", win, Mats.Get("window"), "window");
            Build.PointLight(g, "Tower window", tw + V(0, 27, -9), new Color(1f, 0.7f, 0.35f), 40f, 2.5f, true);
            r.Rock(-40, 230, 30f);
            // A wreck on the shingle: ribs and a broken keel.
            var wreck = new MeshBuilder();
            Vector3 w = r.Centre + V(170, 0, 230);
            wreck.Beam(w + V(-14, -1, 0), w + V(14, 1.5f, 3), 1.2f, 1.2f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 k = w + V(-12 + i * 3.4f, 0, 0.4f * i);
                wreck.Beam(k, k + V(0.5f, 6f, 4.5f), 0.5f, 0.5f);
                wreck.Beam(k, k + V(0.5f, 6f - (i % 3), -4.5f), 0.5f, 0.5f);
            }
            Piece(g, "Wreck", wreck, Mats.Get("darkwood"), null);
            r.Rock(170, 230, 16f);
        }

        static void LumenSea(Transform g, SeaRealm r)
        {
            var rng = new System.Random(42);
            var stems = new MeshBuilder();
            var caps = new MeshBuilder();
            var spots = new MeshBuilder();
            for (int i = 0; i < 14; i++)
            {
                float an = (float)rng.NextDouble() * Mathf.PI * 2f, d = 220f + (float)rng.NextDouble() * 1300f;
                float x = Mathf.Cos(an) * d, z = Mathf.Sin(an) * d;
                if (Mathf.Abs(x) < 70f && z < -350f) continue;
                float h = 25f + (float)rng.NextDouble() * 55f, cr = h * (0.5f + (float)rng.NextDouble() * 0.3f);
                Vector3 b = r.Centre + V(x, -3f, z);
                stems.Tapered(b, h * 0.16f, h * 0.11f, h, 10);
                caps.Lathe(b + V(0, h - cr * 0.15f, 0), new[]
                    { new Vector2(0f, 0f), new Vector2(cr, 0f), new Vector2(cr * 0.92f, cr * 0.25f), new Vector2(cr * 0.6f, cr * 0.5f), new Vector2(0f, cr * 0.6f) }, 18);
                for (int s = 0; s < 6; s++)
                {
                    float sa = s * 1.05f + i;
                    spots.Sphere(b + V(Mathf.Cos(sa) * cr * 0.6f, h + cr * 0.26f, Mathf.Sin(sa) * cr * 0.6f), cr * 0.09f, 6, 4);
                }
                r.Rock(x, z, h * 0.17f + 3f);
            }
            Piece(g, "Mushroom stems", stems, NoFog.Plain(new Color(0.85f, 0.8f, 0.95f), new Color(0.3f, 0.25f, 0.45f)), "stalk");
            Piece(g, "Mushroom caps", caps, NoFog.Plain(new Color(0.9f, 0.2f, 0.8f), new Color(1.6f, 0.25f, 1.4f)), "cap");
            Piece(g, "Cap spots", spots, NoFog.Plain(new Color(0.6f, 1f, 0.9f), new Color(1.2f, 2.6f, 2.2f)), "spots");
            // Crystal spires in clusters.
            var crystal = new MeshBuilder();
            for (int i = 0; i < 9; i++)
            {
                float an = i * 0.7f + 0.3f, d = 300f + i * 110f;
                Vector3 c = r.Centre + V(Mathf.Cos(an) * d, -2f, Mathf.Sin(an) * d);
                if (Mathf.Abs(c.x - r.Centre.x) < 70f && c.z - r.Centre.z < -350f) continue;
                for (int k = 0; k < 4; k++)
                    crystal.Cone(c + V(k * 5f - 7f, 0, (k % 2) * 6f - 3f), 3f + k, 18f + k * 9f, 6);
                r.Rocks.Add(new Vector3(c.x, c.z, 16f));
            }
            Piece(g, "Crystal spires", crystal, NoFog.Plain(new Color(0.3f, 0.9f, 1f), new Color(0.6f, 2.4f, 2.8f)), "crystal");
            // A rainbow arch, half sunk, to sail under.
            Vector3 arc = r.Centre + V(0, -2f, 380f);
            Color[] bands = { new Color(1f, .2f, .2f), new Color(1f, .6f, .1f), new Color(1f, 1f, .2f), new Color(.2f, 1f, .4f), new Color(.2f, .6f, 1f), new Color(.7f, .3f, 1f) };
            var archGo = new GameObject("Rainbow arch");
            archGo.transform.SetParent(g, false);
            archGo.transform.position = arc;
            archGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            for (int b = 0; b < bands.Length; b++)
            {
                var band = new MeshBuilder();
                band.Torus(Vector3.zero, 120f - b * 4.2f, 2.1f, 48, 6);
                Piece(archGo.transform, "Band " + b, band, NoFog.Plain(bands[b] * 0.7f, bands[b] * 2.2f), "light");
            }
            r.Rock(-118, 380, 6f); r.Rock(118, 380, 6f);
            // Lantern orbs bobbing over the water.
            for (int i = 0; i < 24; i++)
            {
                float an = (float)rng.NextDouble() * Mathf.PI * 2f, d = 80f + (float)rng.NextDouble() * 700f;
                var orb = new MeshBuilder();
                orb.Sphere(Vector3.zero, 1.2f + (float)rng.NextDouble() * 1.5f, 8, 6);
                var go = new GameObject("Lantern orb");
                go.transform.SetParent(g, false);
                go.transform.position = r.Centre + V(Mathf.Cos(an) * d, 6f + (float)rng.NextDouble() * 10f, Mathf.Sin(an) * d);
                Color c = bands[i % bands.Length];
                Piece(go.transform, "Orb", orb, NoFog.Plain(c, c * 2.6f), "light");
                var bob = go.AddComponent<Bob>();
                bob.height = 1.5f; bob.speed = 0.6f + (float)rng.NextDouble() * 0.6f; bob.phase = i;
            }
            Whirlpool(g, r, V(380, 0, 120), 60f, new Color(0.25f, 0.05f, 0.4f), new Color(1f, 0.4f, 1f));
        }

        static void Whirlpool(Transform g, SeaRealm r, Vector3 at, float radius, Color dark, Color glow)
        {
            var go = new GameObject("Whirlpool");
            go.transform.SetParent(g, false);
            go.transform.position = r.Centre + at + V(0, HavenIsle.SeaLevel + 0.1f, 0);
            for (int i = 0; i < 6; i++)
            {
                var ring = new MeshBuilder();
                float R = radius * (1f - i * 0.15f);
                ring.Torus(V(0, -i * 1.2f, 0), R, 1.2f + i * 0.2f, 40, 4);
                Piece(go.transform, "Swirl " + i, ring, i % 2 == 0 ? NoFog.Plain(dark, dark * 0.5f) : NoFog.Plain(glow * 0.5f, glow * 0.8f), "water");
            }
            go.AddComponent<Spin>().degPerSec = 55f;
            r.Whirls.Add(new Vector3(go.transform.position.x, go.transform.position.z, radius));
        }

        static void Piece(Transform parent, string name, MeshBuilder mb, Material mat, string why)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var mesh = mb.ToMesh(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rd = go.AddComponent<MeshRenderer>();
            rd.sharedMaterial = mat;
            if (why == null) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            else go.AddComponent<Passable>().why = why;
        }
    }

    /// <summary>Turns something round its own up axis.</summary>
    public class Spin : MonoBehaviour
    {
        public float degPerSec = 30f;
        void Update() { transform.Rotate(0f, degPerSec * Time.deltaTime, 0f, Space.Self); }
    }

    /// <summary>Bobs something up and down.</summary>
    public class Bob : MonoBehaviour
    {
        public float height = 1f, speed = 1f, phase;
        Vector3 home;
        void Start() { home = transform.localPosition; }
        void Update() { transform.localPosition = home + Vector3.up * Mathf.Sin(Time.time * speed + phase) * height; }
    }
}
