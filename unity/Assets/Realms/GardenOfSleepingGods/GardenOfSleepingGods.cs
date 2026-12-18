using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// STAND-IN for The Garden of Sleeping Gods, built in code so the castle's gateway has somewhere to go.
    /// Gemini's Antigravity build replaces it: once a scene called GardenOfSleepingGods is in the build's
    /// scene list, the gateway loads that instead and this file is never used (see README.md beside it).
    ///
    /// Unity coordinates, north = +z. The warlock arrives at the south end on a mossy rise, looking north
    /// over a mirror lake to the sleeping stone god whose head lies in the hills and whose open hand rests
    /// in the water. Towering honey-gilled mushrooms, a stag's spine, a seraph's fallen wings, a turtle-shell
    /// island, a rotting pier and six crimson vigil lanterns to light (E). Everything solid has a collider.
    /// Nothing is blocky: every shape is lathed, rounded or rough-cut.
    /// </summary>
    public static class GardenOfSleepingGods
    {
        static readonly Vector3 Arrival = new Vector3(0f, 0f, -92f);
        static readonly Vector3 ReturnArch = new Vector3(0f, 0f, -104f);
        static readonly Vector2 Lake = new Vector2(0f, -30f);
        const float LakeR = 30f, WaterY = -1.0f, Size = 165f, Step = 3.3f;

        /// <summary>The ground height: gentle rolls, a shallow lake bowl, hills rising to the north where the god sleeps.</summary>
        public static float Height(float x, float z)
        {
            float h = 2.8f + 1.6f * Mathf.Sin(x * 0.045f + 1.3f) * Mathf.Cos(z * 0.038f) + 0.9f * Mathf.Sin((x + z) * 0.09f);
            float north = Mathf.InverseLerp(30f, 140f, z);
            h += north * north * 26f;
            float rim = Mathf.InverseLerp(120f, 165f, new Vector2(x, z).magnitude);
            h += rim * rim * 22f;
            float d = Vector2.Distance(new Vector2(x, z), Lake);
            if (d < LakeR + 8f) h = Mathf.Lerp(-2.0f, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LakeR - 6f, LakeR + 8f, d)));
            float a = Vector2.Distance(new Vector2(x, z), new Vector2(Arrival.x, Arrival.z));
            if (a < 16f) h = Mathf.Lerp(3.6f, h, Mathf.InverseLerp(9f, 16f, a)); // a level rise to arrive on
            return h;
        }

        static Vector3 On(float x, float z, float up = 0f) => new Vector3(x, Height(x, z) + up, z);

        public static RealmSite Build(Transform root)
        {
            var rnd = new System.Random(7031);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            Ground(root);
            Water(root);
            var god = SleepingGod(root);
            Mushrooms(root, rnd);
            Relics(root, rnd);
            Pier(root);
            Knight(root);
            var gate = ReturnGate(root);
            var vigils = Vigils(root, god);

            // Soft crimson motes drifting low over the water and between the stalks: a few, not a carnival.
            var motes = new MeshBuilder();
            for (int i = 0; i < 70; i++)
            {
                float x = R(-90f, 90f), z = R(-80f, 90f);
                motes.Sphere(On(x, z, R(0.8f, 5f)), 0.06f, 5, 3);
            }
            Elsewhere.Build.Soft(root, "Crimson motes", motes, "crimson", "drifting light");

            return new RealmSite
            {
                Arrive = On(Arrival.x, Arrival.z, 0.2f),
                ArriveYaw = 0f,
                Return = gate,
                ReturnRadius = 2.0f,
                Fog = new Color(0.30f, 0.37f, 0.37f),
                Sky = new Color(0.33f, 0.40f, 0.40f),
                FogDensity = 0.011f,
                Ambient = new Color(0.22f, 0.27f, 0.28f),
                SunColour = new Color(1f, 0.70f, 0.44f),
                SunIntensity = 1.15f,
                SunEuler = new Vector3(11f, 250f, 0f), // low, raking, amber, from the west
                Status = () => "Vigils " + vigils.Lit + " / " + vigils.Count + (vigils.Lit == vigils.Count ? "  (the god stirs)" : "")
            };
        }

        // ---------------------------------------------------------------- ground and water

        static void Ground(Transform root)
        {
            int n = Mathf.CeilToInt(Size * 2f / Step);
            var moss = new MeshBuilder();
            var earth = new MeshBuilder();
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float x0 = -Size + i * Step, z0 = -Size + j * Step, x1 = x0 + Step, z1 = z0 + Step;
                    var a = On(x0, z0); var b = On(x1, z0); var c = On(x1, z1); var d = On(x0, z1);
                    float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
                    bool lakebed = Vector2.Distance(new Vector2(cx, cz), Lake) < LakeR - 2f;
                    var mb = lakebed ? earth : moss;
                    mb.Tri(a, d, c); mb.Tri(a, c, b);
                }
            Elsewhere.Build.Solid(root, "Garden ground", moss, "gmoss");
            Elsewhere.Build.Solid(root, "Lake bed", earth, "gearth");
        }

        static void Water(Transform root)
        {
            // The Weeping Mirror-Lake: a still, dark, glassy sheet you can wade through (the bed is solid beneath).
            var w = new MeshBuilder();
            var prof = new List<Vector2> { new Vector2(LakeR + 4f, 0f), new Vector2(0f, 0f) };
            w.Lathe(new Vector3(Lake.x, WaterY, Lake.y), prof, 48);
            Elsewhere.Build.Soft(root, "Mirror lake", w, "gmirror", "still water, shallow enough to wade");

            // Reeds round the edge.
            var reeds = new MeshBuilder();
            for (int i = 0; i < 160; i++)
            {
                float t = i * 2.399f, r = LakeR + Mathf.Sin(i * 1.7f) * 3f + 1f;
                float x = Lake.x + Mathf.Cos(t) * r, z = Lake.y + Mathf.Sin(t) * r;
                var b = On(x, z, -0.2f);
                reeds.Beam(b, b + new Vector3(Mathf.Sin(i) * 0.3f, 1.4f + (i % 5) * 0.25f, Mathf.Cos(i) * 0.3f), 0.04f, 0.04f);
            }
            Elsewhere.Build.Soft(root, "Reeds", reeds, "reed", "reeds bend round you");
        }

        // ---------------------------------------------------------------- the sleeping god

        public class God
        {
            public Transform Lids, Finger, Chest;
        }

        static God SleepingGod(Transform root)
        {
            var g = new God();
            var stone = new MeshBuilder();
            var moss = new MeshBuilder();

            // The head lies on its side in the northern hills, face turned towards the lake.
            var head = new Vector3(-12f, Height(-12f, 82f) + 6f, 82f);
            stone.Sphere(head, new Vector3(15f, 17f, 13f), 18, 12);                          // skull
            stone.Sphere(head + new Vector3(2f, -9f, -9f), new Vector3(9f, 7f, 8f), 14, 9);   // jaw
            stone.Sphere(head + new Vector3(1f, 5.5f, -11.5f), new Vector3(10f, 2.2f, 2.5f), 12, 6); // brow ridge
            stone.Lathe(head + new Vector3(1f, -0.5f, -13.5f), Quaternion.Euler(-80f, 0f, 0f), Vector3.one,
                new[] { new Vector2(0f, 0f), new Vector2(2.2f, 0f), new Vector2(1.6f, 3.5f), new Vector2(0.4f, 5.0f), new Vector2(0f, 5.2f) }, 10); // nose
            stone.Sphere(head + new Vector3(1f, -5.5f, -11.8f), new Vector3(4.5f, 0.9f, 1.4f), 10, 5); // lips
            moss.Sphere(head + new Vector3(-4f, 12f, 2f), new Vector3(11f, 5f, 10f), 14, 6); // moss cap over the crown
            moss.Rock(head + new Vector3(10f, -12f, 4f), new Vector3(10f, 6f, 10f), 3, 0.3f, 8, 5); // buried shoulder

            // Closed lids that glow crimson underneath once all six vigils burn.
            var lids = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
                lids.Sphere(new Vector3(s * 4.6f, 1.8f, -11.6f), new Vector3(3.4f, 1.0f, 1.2f), 10, 5);
            var lidGo = Elsewhere.Build.Piece(root, "God's eyelids", lids, "crimsondim", head, Quaternion.identity, null);
            g.Lids = lidGo.transform;

            // The forearm comes down out of the hill and the open hand rests in the lake, palm up.
            var elbow = On(-34f, 30f, 3f);
            var wrist = new Vector3(-20f, WaterY + 2.6f, -14f);
            stone.Beam(elbow, wrist, 7.5f, 6f);
            stone.Sphere(elbow, new Vector3(5f, 4.5f, 5f), 12, 8);
            var palm = new Vector3(-14f, WaterY + 1.6f, -20f);
            stone.Sphere(palm, new Vector3(8f, 1.8f, 7f), 16, 8); // the palm, flat enough to stand on
            stone.Sphere(wrist, new Vector3(4f, 3f, 4f), 10, 6);
            // Four still fingers you can walk along, curling slightly at the tips.
            float[] fx = { -4.5f, -1.5f, 1.5f, 4.5f };
            for (int i = 0; i < 4; i++)
            {
                if (i == 1) continue; // the index finger moves (below)
                var a = palm + new Vector3(fx[i] * 1.3f, 0.6f, -5f);
                var b = a + new Vector3(fx[i] * 0.6f, 0.2f, -8f - (i == 3 ? -2f : 0f));
                var c = b + new Vector3(0f, 1.2f, -3f);
                stone.Beam(a, b, 2.4f, 1.9f); stone.Beam(b, c, 2.1f, 1.7f);
                stone.Sphere(b, 1.2f, 8, 5); stone.Sphere(c, 1.05f, 8, 5);
            }
            stone.Beam(palm + new Vector3(8f, 0.4f, 1f), palm + new Vector3(15f, 1.5f, -3f), 2.6f, 2.0f); // thumb

            // The index finger: a long stone bridge across the lake's corner, which lifts and settles very slowly.
            var fing = new MeshBuilder();
            fing.Beam(Vector3.zero, new Vector3(-2f, 0.6f, -22f), 2.6f, 2.0f);
            fing.Sphere(new Vector3(-2f, 0.6f, -22f), 1.3f, 10, 6);
            fing.Beam(new Vector3(-2f, 0.6f, -22f), new Vector3(-2.5f, 2.2f, -26f), 2.3f, 1.8f);
            var fingGo = Elsewhere.Build.Piece(root, "God's index finger (bridge)", fing, "godstone",
                palm + new Vector3(-2.5f, 0.7f, -5f), Quaternion.identity, null);
            g.Finger = fingGo.transform;

            // A swell of chest under the turf beside the head, which rises and falls with the god's breath.
            var chest = new MeshBuilder();
            chest.Sphere(Vector3.zero, new Vector3(20f, 8f, 14f), 16, 8);
            var chestGo = Elsewhere.Build.Piece(root, "God's chest", chest, "godmoss", new Vector3(18f, Height(18f, 78f) - 2f, 78f), Quaternion.Euler(0f, 20f, 0f), null);
            g.Chest = chestGo.transform;

            Elsewhere.Build.Solid(root, "Sleeping god", stone, "godstone");
            Elsewhere.Build.Solid(root, "Moss on the god", moss, "godmoss");

            var breath = root.gameObject.AddComponent<GodBreath>();
            breath.god = g;
            return g;
        }

        // ---------------------------------------------------------------- mushrooms

        static void Mushrooms(Transform root, System.Random rnd)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var stalk = new MeshBuilder(); var cap = new MeshBuilder(); var gills = new MeshBuilder();
            int made = 0, tries = 0;
            var placed = new List<Vector3>();
            while (made < 48 && tries++ < 900)
            {
                float x = R(-140f, 140f), z = R(-110f, 120f);
                var p2 = new Vector2(x, z);
                if (Vector2.Distance(p2, Lake) < LakeR + 6f) continue;
                if (Vector2.Distance(p2, new Vector2(Arrival.x, Arrival.z)) < 16f) continue;
                if (Vector2.Distance(p2, new Vector2(-12f, 82f)) < 30f) continue; // keep the god's face clear
                if (Vector2.Distance(p2, new Vector2(46f, -78f)) < 16f) continue; // the pier
                bool close = false;
                foreach (var q in placed) if ((new Vector2(q.x, q.z) - p2).sqrMagnitude < 14f * 14f) { close = true; break; }
                if (close) continue;
                float h = made < 6 ? R(20f, 28f) : R(6f, 18f), r = h * R(0.32f, 0.45f), sr = h * 0.055f;
                var b = On(x, z, -0.4f);
                // A gently leaning, slightly swollen stalk, lathed so it is round, never square.
                float lean = R(-0.12f, 0.12f), lean2 = R(-0.12f, 0.12f);
                var top = b + new Vector3(lean * h, h, lean2 * h);
                stalk.Lathe(b, Quaternion.FromToRotation(Vector3.up, (top - b).normalized), Vector3.one, new[]
                {
                    new Vector2(sr * 1.8f, 0f), new Vector2(sr * 1.2f, h * 0.1f), new Vector2(sr, h * 0.5f),
                    new Vector2(sr * 1.1f, h * 0.85f), new Vector2(sr * 0.9f, (top - b).magnitude)
                }, 12);
                // A bell-shaped cap with a softly rolled edge, and glowing honey gills under it.
                cap.Lathe(top, new[]
                {
                    new Vector2(r * 1.02f, -h * 0.03f), new Vector2(r, h * 0.04f), new Vector2(r * 0.85f, h * 0.12f),
                    new Vector2(r * 0.55f, h * 0.18f), new Vector2(r * 0.2f, h * 0.21f), new Vector2(0f, h * 0.215f)
                }, 18, R(0f, 1f));
                gills.Lathe(top + new Vector3(0f, -h * 0.02f, 0f), new[] { new Vector2(0f, 0f), new Vector2(r * 0.98f, -0.02f) }, 18);
                placed.Add(b);
                made++;
            }
            // Little lantern-caps in clusters at the feet of the big ones.
            for (int i = 0; i < placed.Count; i++)
                for (int k = 0; k < 5; k++)
                {
                    var b = placed[i]; float a = R(0f, 6.28f), d = R(2.5f, 6f);
                    var p = On(b.x + Mathf.Cos(a) * d, b.z + Mathf.Sin(a) * d, -0.1f);
                    float h = R(0.4f, 1.3f);
                    stalk.Tapered(p, h * 0.12f, h * 0.08f, h, 7);
                    gills.Sphere(p + new Vector3(0f, h, 0f), new Vector3(h * 0.4f, h * 0.22f, h * 0.4f), 8, 4);
                }
            Elsewhere.Build.Solid(root, "Mushroom stalks", stalk, "stalk");
            Elsewhere.Build.Solid(root, "Mushroom caps", cap, "cap");
            Elsewhere.Build.Soft(root, "Mushroom gills", gills, "gills", "the glowing underside of the caps");
            // A few warm lights under the tallest caps: the honey glow that fills the forest's shade.
            for (int i = 0; i < Mathf.Min(6, placed.Count); i++)
                Elsewhere.Build.PointLight(root, "Gill glow", placed[i] + new Vector3(0f, 4f, 0f), new Color(1f, 0.72f, 0.38f), 22f, 0.9f, false);
        }

        // ---------------------------------------------------------------- the other sleepers

        static void Relics(Transform root, System.Random rnd)
        {
            var bone = new MeshBuilder(); var feather = new MeshBuilder(); var shell = new MeshBuilder(); var rocks = new MeshBuilder();

            // The stag-leviathan's spine, arching out of the eastern reed-meadow like a broken colonnade.
            for (int i = 0; i < 14; i++)
            {
                float z = -40f + i * 6f, x = 92f + Mathf.Sin(i * 0.5f) * 5f;
                var b = On(x, z, -1f);
                float h = 6f + Mathf.Sin(i / 13f * Mathf.PI) * 9f;
                bone.Sphere(b + new Vector3(0f, 1.5f, 0f), new Vector3(2.2f, 2.6f, 2.0f), 10, 6); // vertebra
                for (int s = -1; s <= 1; s += 2)
                {
                    var tip = b + new Vector3(s * (h * 0.6f), h, Mathf.Sin(i) * 0.5f);
                    bone.Beam(b + new Vector3(0f, 2f, 0f), tip, 0.9f, 0.7f, Vector3.forward); // rib
                }
            }
            // Its antlered skull at the north end of the spine.
            var sk = On(98f, 48f, 2f);
            bone.Sphere(sk, new Vector3(5f, 4f, 7f), 12, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                var a0 = sk + new Vector3(s * 3f, 3f, 2f);
                var a1 = a0 + new Vector3(s * 6f, 8f, 2f); var a2 = a1 + new Vector3(s * 4f, 6f, -2f);
                bone.Beam(a0, a1, 0.8f, 0.8f); bone.Beam(a1, a2, 0.6f, 0.6f);
                bone.Beam(a1, a1 + new Vector3(s * 1f, 5f, 3f), 0.5f, 0.5f);
            }
            Elsewhere.Build.Solid(root, "Stag-leviathan bones", bone, "bonewhite");

            // The seraph's wings, fallen in the western fen: two great stone fans of carved feathers.
            var wingRoot = On(-98f, 18f, 0f);
            for (int s = -1; s <= 1; s += 2)
                for (int f = 0; f < 11; f++)
                {
                    float a = (20f + f * 9f) * Mathf.Deg2Rad;
                    var dir = new Vector3(s * Mathf.Cos(a) * 0.6f, Mathf.Sin(a), s * 0.25f).normalized;
                    var tip = wingRoot + new Vector3(0f, 2f, s * 4f) + dir * (12f + f * 1.1f);
                    feather.Beam(wingRoot + new Vector3(0f, 2f, s * 4f), tip, 2.2f - f * 0.08f, 0.35f, new Vector3(0f, 0f, 1f));
                }
            Elsewhere.Build.Solid(root, "Seraph wings", feather, "featherstone");

            // The turtle's shell: a low domed island in the lake, scuted, with a moss crown.
            var tc = new Vector3(14f, WaterY - 1f, -40f);
            shell.Lathe(tc, new[] { new Vector2(9f, 0f), new Vector2(9.2f, 1.2f), new Vector2(7.5f, 3.4f), new Vector2(4f, 4.8f), new Vector2(0f, 5.2f) }, 14);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                rocks.Rock(tc + new Vector3(Mathf.Cos(a) * 5.5f, 3.5f, Mathf.Sin(a) * 5.5f), new Vector3(2.6f, 0.7f, 2.6f), 40 + i, 0.15f, 6, 3);
            }
            Elsewhere.Build.Solid(root, "Turtle shell island", shell, "godstone");

            // Mossy river boulders scattered about.
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 40; i++)
            {
                float x = R(-140f, 140f), z = R(-110f, 110f);
                if (Vector2.Distance(new Vector2(x, z), new Vector2(Arrival.x, Arrival.z)) < 12f) continue;
                float s = R(0.8f, 3.2f);
                rocks.Rock(On(x, z, s * 0.3f), new Vector3(s * 1.4f, s, s * 1.2f), 100 + i, 0.3f, 7, 4);
            }
            Elsewhere.Build.Solid(root, "Boulders", rocks, "godmoss");
        }

        static void Pier(Transform root)
        {
            // Vesperhaven: a rotting timber pier and two huts on stilts at the lake's south-east shore.
            var wood = new MeshBuilder();
            var start = On(40f, -62f, 0.6f);
            var end = new Vector3(22f, WaterY + 0.9f, -46f);
            var along = (end - start); along.y = 0f; var side = Vector3.Cross(Vector3.up, along.normalized);
            int planks = Mathf.CeilToInt(along.magnitude / 0.55f);
            for (int i = 0; i < planks; i++)
            {
                if (i % 9 == 7) continue; // a missing plank here and there
                float t = i / (float)planks;
                var c = Vector3.Lerp(start, end, t);
                wood.Beam(c - side * 1.3f, c + side * 1.3f + new Vector3(0f, (i % 3) * 0.03f, 0f), 0.45f, 0.08f, along.normalized);
            }
            for (int i = 0; i <= planks; i += 6)
            {
                var c = Vector3.Lerp(start, end, i / (float)planks);
                for (int s = -1; s <= 1; s += 2) wood.Cylinder(new Vector3(c.x, -2.2f, c.z) + side * s * 1.2f, 0.16f, c.y + 3.2f, 7);
            }
            for (int h = 0; h < 2; h++)
            {
                var hc = On(52f + h * 11f, -72f - h * 7f, 2.2f);
                for (int s = 0; s < 4; s++)
                    wood.Cylinder(hc + new Vector3((s & 1) * 4f - 2f, -3f, (s >> 1) * 4f - 2f), 0.18f, 3f, 6);
                wood.Lathe(hc, new[] { new Vector2(2.6f, 0f), new Vector2(2.6f, 2.8f), new Vector2(0f, 2.8f) }, 8, 0.4f); // walls
                wood.Lathe(hc + new Vector3(0f, 2.8f, 0f), new[] { new Vector2(3.4f, 0f), new Vector2(0f, 2.4f) }, 8, 0.4f); // roof
            }
            Elsewhere.Build.Solid(root, "Vesperhaven pier and huts", wood, "rotwood");
            Elsewhere.Build.PointLight(root, "Hut lamp", On(52f, -72f, 4f), new Color(1f, 0.62f, 0.35f), 10f, 1.0f, true);
        }

        static void Knight(Transform root)
        {
            // The nameless knight in sealed ebony plate keeps watch near the arrival. The helm never opens.
            var k = new MeshBuilder();
            var b = On(9f, -82f, 0f);
            k.Lathe(b, new[] { new Vector2(0.45f, 0f), new Vector2(0.38f, 0.9f), new Vector2(0.46f, 1.35f), new Vector2(0.52f, 1.75f), new Vector2(0.30f, 1.95f), new Vector2(0f, 2.0f) }, 12);
            k.Lathe(b + new Vector3(0f, 1.95f, 0f), new[] { new Vector2(0.20f, 0f), new Vector2(0.24f, 0.2f), new Vector2(0.22f, 0.42f), new Vector2(0.12f, 0.55f), new Vector2(0f, 0.58f) }, 12); // sealed helm
            k.Beam(b + new Vector3(0.35f, 0.1f, -0.25f), b + new Vector3(0.35f, 1.35f, -0.25f), 0.08f, 0.05f); // sword point-down
            k.Beam(b + new Vector3(0.18f, 1.3f, -0.25f), b + new Vector3(0.52f, 1.3f, -0.25f), 0.06f, 0.06f);   // crossguard
            Elsewhere.Build.Solid(root, "The nameless knight", k, "ebony");
            var dew = new MeshBuilder();
            dew.Sphere(b + new Vector3(-0.9f, 0.25f, -0.6f), new Vector3(0.22f, 0.26f, 0.22f), 10, 7);
            Elsewhere.Build.Soft(root, "Dewdrop", dew, "dew", "a single dewdrop");
        }

        static Vector3 ReturnGate(Transform root)
        {
            // The way home: a slender gothic lancet arch of the castle's white stone, standing behind the arrival.
            var g = new MeshBuilder();
            var b = On(ReturnArch.x, ReturnArch.z, -0.3f);
            for (int s = -1; s <= 1; s += 2)
                g.Cylinder(b + new Vector3(s * 1.6f, 0f, 0f), 0.32f, 4.2f, 10);
            for (int i = 0; i < 10; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float t0 = i / 10f, t1 = (i + 1) / 10f;
                    Vector3 P(float t) => b + new Vector3(s * 1.6f * (1f - Mathf.Sin(t * Mathf.PI * 0.5f)), 4.2f + 2.2f * Mathf.Sin(t * Mathf.PI * 0.5f) * 1.0f + t * 0.4f, 0f);
                    g.Beam(P(t0), P(t1), 0.5f, 0.5f, Vector3.forward);
                }
            }
            Elsewhere.Build.Solid(root, "The way home", g, "castle");
            var pane = new MeshBuilder();
            pane.Slab(b.x - 1.3f, b.x + 1.3f, b.z - 0.02f, b.z + 0.02f, b.y, b.y + 4.6f);
            Elsewhere.Build.Soft(root, "Way home glow", pane, "arcane", "step through to go home");
            Elsewhere.Build.PointLight(root, "Way home light", b + new Vector3(0f, 2.4f, 1.5f), new Color(0.45f, 0.85f, 1f), 8f, 0.8f, false);
            return b + new Vector3(0f, 1.2f, 0f);
        }

        // ---------------------------------------------------------------- the vigils

        static VigilLamps Vigils(Transform root, God god)
        {
            var v = root.gameObject.AddComponent<VigilLamps>();
            v.god = god;
            Vector2[] at = { new Vector2(-16f, -70f), new Vector2(30f, -14f), new Vector2(-48f, -4f), new Vector2(70f, 30f), new Vector2(-70f, 52f), new Vector2(14f, 60f) };
            foreach (var p in at)
            {
                var b = On(p.x, p.y, -0.1f);
                var post = new MeshBuilder();
                post.Tapered(Vector3.zero, 0.22f, 0.12f, 2.4f, 8);
                post.Beam(new Vector3(0f, 2.3f, 0f), new Vector3(0.6f, 2.5f, 0f), 0.08f, 0.08f);
                Elsewhere.Build.Piece(root, "Vigil post", post, "ebony", b, Quaternion.identity, null);
                var lamp = new MeshBuilder();
                lamp.Lathe(Vector3.zero, new[] { new Vector2(0f, -0.35f), new Vector2(0.2f, -0.2f), new Vector2(0.24f, 0.1f), new Vector2(0.12f, 0.3f), new Vector2(0f, 0.36f) }, 10);
                var lampGo = Elsewhere.Build.Piece(root, "Vigil lantern", lamp, "crimsondim", b + new Vector3(0.6f, 2.05f, 0f), Quaternion.identity, "a hanging lantern");
                var light = Elsewhere.Build.PointLight(root, "Vigil light", b + new Vector3(0.6f, 2.05f, 0f), new Color(1f, 0.18f, 0.3f), 9f, 0f, true);
                v.Add(b, lampGo.GetComponent<MeshRenderer>(), light);
            }
            return v;
        }
    }

    /// <summary>Slow breathing, the index finger lifting and settling, and the lids glowing once the vigils burn.</summary>
    public class GodBreath : MonoBehaviour
    {
        public GardenOfSleepingGods.God god;
        Vector3 chest0; Quaternion finger0; bool init;
        public float wake;

        void Update()
        {
            if (god == null || !god.Chest) return;
            if (!init) { chest0 = god.Chest.position; finger0 = god.Finger.rotation; init = true; }
            float t = Time.time;
            float breath = Mathf.Sin(t * Mathf.PI * 2f / 14f);                 // one breath every 14 seconds
            god.Chest.position = chest0 + new Vector3(0f, 0.6f * breath, 0f);
            god.Finger.rotation = finger0 * Quaternion.Euler(-3.5f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 40f)), 0f, 0f);
            var r = god.Lids ? god.Lids.GetComponent<MeshRenderer>() : null;
            if (r && wake > 0f)
            {
                if (r.sharedMaterial.name.StartsWith("Elsewhere")) r.sharedMaterial = new Material(r.sharedMaterial) { name = "God's waking eyes" };
                var m = r.sharedMaterial;
                float pulse = 0.6f + 0.4f * Mathf.Sin(t * 0.9f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(2.4f, 0.25f, 0.55f) * wake * pulse);
            }
        }
    }

    /// <summary>Six crimson vigil lanterns: stand by one and press E to light it.</summary>
    public class VigilLamps : MonoBehaviour
    {
        public GardenOfSleepingGods.God god;
        readonly List<(Vector3 at, MeshRenderer lamp, Light light, bool lit)> lamps = new List<(Vector3, MeshRenderer, Light, bool)>();
        public int Lit { get; private set; }
        public int Count => lamps.Count;
        string said = "";

        public void Add(Vector3 at, MeshRenderer lamp, Light light) => lamps.Add((at, lamp, light, false));

        void Update()
        {
            var w = WarlockController.Current;
            if (!w) return;
            int near = -1;
            for (int i = 0; i < lamps.Count; i++)
                if (!lamps[i].lit && (lamps[i].at - w.transform.position).sqrMagnitude < 3.2f * 3.2f) { near = i; break; }
            string say = near >= 0 ? "E: light the vigil" : "";
            if (say != said) { if (said.Length > 0 && PlaceHud.Prompt == said) PlaceHud.Prompt = ""; if (say.Length > 0) PlaceHud.Prompt = say; said = say; }
            if (near >= 0 && WarlockInput.Interact)
            {
                var l = lamps[near];
                if (l.lamp) l.lamp.sharedMaterial = Mats.Get("crimson");
                if (l.light) l.light.intensity = 1.6f;
                lamps[near] = (l.at, l.lamp, l.light, true);
                Lit++;
                if (Lit == lamps.Count) { var b = GetComponent<GodBreath>(); if (b) b.wake = 1f; }
            }
        }

        void OnDisable() { if (said.Length > 0 && PlaceHud.Prompt == said) PlaceHud.Prompt = ""; }
    }
}
