using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The warlock's Norse longship (Will, 18 Dec 2026: "I want a long ship, honestly ... I'm steering it
    /// with magic"). Built in code as a stand-in until the Meshy longship arrives (it goes under "Model"):
    /// a clinker hull with a dragon-headed prow and a curled stern, a striped square sail, shields along
    /// both sides and seven oars a side that row themselves with a spectral glow.
    ///
    /// It waits at a stone jetty on the island's south-east shore. Walk up and press E (pad X) to board:
    /// the warlock stands at the stern with a rune circle under him and a glowing orb between his hands,
    /// the sail fills with magic wind and rune light trails behind. W calls the wind, Shift a gale, S
    /// backs her off, A and D steer. F (pad B) opens a portal ahead to another sea (SeaRealms); press F
    /// again for a different one, then sail through. Back home, sail up to the jetty and press E to dock;
    /// Home (R / Y) puts her straight back at the jetty from anywhere.
    /// </summary>
    public class Longship : MonoBehaviour, IRide
    {
        static readonly List<Longship> all = new List<Longship>();
        enum Mode { Docked, CastOff, Sailing, Docking }

        Mode mode = Mode.Docked;
        Vector3 berth, alightAt, from;
        float berthYaw, fromYaw, yaw, speed, turn, t, rowPhase, lean, trailClock, toast;
        string toastText;
        Transform seat, sail, magic, runeRing, orb, model;
        readonly List<Transform> oars = new List<Transform>();
        readonly List<float> oarSide = new List<float>();
        Light handLight;
        Portal portal;
        int nextRealm = 1;
        WaveSea waves;
        RuneTrail trail;
        WindMotes motes;

        public const float Cruise = 16f, Gale = 28f;
        public string Label => "aboard the longship, " + (SeaRealms.Current != null ? SeaRealms.Current.Name : "at sea");
        public float FollowDistance => 24f;
        public float FollowHeight => 5f;
        public Transform Seat => seat;
        public bool Docked => mode == Mode.Docked;
        /// <summary>Heading in degrees and speed in m/s (the Wend's surfboard starts with them).</summary>
        public float Yaw => yaw;
        public float Speed => speed;
        /// <summary>The longship (there is one).</summary>
        public static Longship Main => all.Count > 0 ? all[0] : null;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // The jetty's line, so others (the Slavic fellow on his crate) can find a place on it.
        public static bool JettyReady;
        public static float JettyStart;
        public const float JettyEnd = 152f;
        static Vector2 jDir, jSide;
        /// <summary>A point on the jetty: r metres out along it, s across it (negative is the north side), y high.</summary>
        public static Vector3 OnJetty(float r, float s, float y) => Build.U(jDir.x * r + jSide.x * s, y, jDir.y * r + jSide.y * s);

        // ------------------------------------------------------------------ building

        /// <summary>The jetty and the ship at her berth.</summary>
        public static Longship Make(Transform parent)
        {
            // The jetty runs out to sea along this bearing from the island's middle (three coordinates).
            const float ang = 1.0f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), side = new Vector2(-dir.y, dir.x);
            float rStart = 80f;
            while (rStart < 140f && HavenIsle.Height(dir.x * rStart, dir.y * rStart) > 1.05f) rStart += 1f;
            const float rEnd = JettyEnd, deck = 1.3f, half = 1.7f;

            var g = Build.Group(parent, "Longship jetty");

            Vector3 P(float r, float s, float y) => Build.U(dir.x * r + side.x * s, y, dir.y * r + side.y * s);
            jDir = dir; jSide = side; JettyStart = rStart; JettyReady = true;
            // A stone pier: flagstone deck on stone piers, with a kerb either side and a ramp up from the sand.
            var top = new MeshBuilder();
            var stone = new MeshBuilder();
            var kerb = new MeshBuilder();
            var post = new MeshBuilder();
            var lamp = new MeshBuilder();
            for (float r = rStart; r < rEnd; r += 4f)
            {
                float r1 = Mathf.Min(r + 4f, rEnd);
                top.PrismBetween(
                    new[] { P(r, -half, deck - 0.35f), P(r, half, deck - 0.35f), P(r, half, deck), P(r, -half, deck) },
                    new[] { P(r1, -half, deck - 0.35f), P(r1, half, deck - 0.35f), P(r1, half, deck), P(r1, -half, deck) });
                foreach (float s in new[] { -1f, 1f })
                    kerb.PrismBetween(
                        new[] { P(r, s * half, deck), P(r, s * (half - 0.3f), deck), P(r, s * (half - 0.3f), deck + 0.3f), P(r, s * half, deck + 0.3f) },
                        new[] { P(r1, s * half, deck), P(r1, s * (half - 0.3f), deck), P(r1, s * (half - 0.3f), deck + 0.3f), P(r1, s * half, deck + 0.3f) });
            }
            for (float r = rStart + 6f; r <= rEnd; r += 7f)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 b = P(r, s * (half - 0.45f), 0f);
                    stone.Cylinder(V(b.x, -5f, b.z), 0.75f, deck - 0.3f + 5f, 8);
                }
            // Ramp from the sand.
            float g0 = HavenIsle.Height(dir.x * (rStart - 5f), dir.y * (rStart - 5f));
            top.PrismBetween(
                new[] { P(rStart - 5f, -half, g0 - 0.4f), P(rStart - 5f, half, g0 - 0.4f), P(rStart - 5f, half, g0 + 0.05f), P(rStart - 5f, -half, g0 + 0.05f) },
                new[] { P(rStart, -half, deck - 0.35f), P(rStart, half, deck - 0.35f), P(rStart, half, deck), P(rStart, -half, deck) });
            // Mooring posts and lanterns at the end.
            foreach (float r in new[] { rEnd - 18f, rEnd - 2f })
            {
                Vector3 b = P(r, -half + 0.4f, deck);
                post.Cylinder(V(b.x, deck, b.z), 0.22f, 1.0f, 8);
                Vector3 lp = P(r, half - 0.4f, deck);
                stone.Cylinder(V(lp.x, deck, lp.z), 0.14f, 1.9f, 6);
                lamp.Sphere(V(lp.x, deck + 2.05f, lp.z), 0.24f, 8, 6);
                Build.PointLight(g, "Jetty lantern", V(lp.x, deck + 2.05f, lp.z), new Color(1f, 0.72f, 0.4f), 9f, 1.6f, true);
            }
            Build.Solid(g, "Jetty deck", top, "flagstone");
            Build.Solid(g, "Jetty piers", stone, "stone");
            Build.Solid(g, "Jetty kerbs", kerb, "trim");
            Build.Solid(g, "Mooring posts", post, "darkwood");
            Build.Soft(g, "Jetty lanterns", lamp, "lantern", "jetty lantern");

            // The ship lies alongside the end of the jetty, bow out to sea.
            Vector3 c = P(rEnd - 4f, 5.4f, 0f);
            Vector3 fwd = P(rEnd + 10f, 5.4f, 0f) - c; fwd.y = 0f;
            float y = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            var root = new GameObject("Longship");
            root.transform.SetParent(parent, false);
            root.layer = 2;
            var ship = root.AddComponent<Longship>();
            ship.berth = V(c.x, 0f, c.z);
            ship.berthYaw = y;
            ship.yaw = y;
            ship.alightAt = P(rEnd - 6f, 0f, deck + 0.15f);
            ship.alightAt.y = deck + 0.15f;
            root.transform.position = ship.berth;   // at her berth by the jetty (she was left at the island's origin, by the farmhouse)
            ship.BuildModel();
            ship.Float(0f);
            ship.waves = WaveSea.Make(parent);
            ship.trail = RuneTrail.Make(parent);
            return ship;
        }

        void BuildModel()
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            var standIn = new GameObject("Stand-in longship").transform;
            standIn.SetParent(model, false);

            // Hull: sections from stern (-z) to bow (+z), a convex solid between each pair.
            const float L = 10.5f, deck = 1.05f;
            var hull = new MeshBuilder();
            var strakes = new MeshBuilder();
            Vector3[] Ring(float z)
            {
                float u = z / L, w = 2.35f * Mathf.Pow(Mathf.Max(0.0001f, 1f - u * u), 0.55f) + 0.06f;
                float sheer = 0.55f * u * u * u * u, keel = -0.8f * (1f - u * u) - 0.1f;
                return new[] { V(-w, deck + sheer, z), V(-0.82f * w, -0.15f, z), V(0f, keel, z), V(0.82f * w, -0.15f, z), V(w, deck + sheer, z) };
            }
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float z0 = Mathf.Lerp(-L * 0.97f, L * 0.97f, i / (float)n), z1 = Mathf.Lerp(-L * 0.97f, L * 0.97f, (i + 1) / (float)n);
                var a = Ring(z0); var b = Ring(z1);
                hull.PrismBetween(a, b);
                // Clinker lines: thin battens along the sides.
                for (int s = 0; s < 2; s++)
                    for (int h = 0; h < 3; h++)
                    {
                        float f = 0.25f + h * 0.25f;
                        int i0 = s == 0 ? 0 : 4, i1 = s == 0 ? 1 : 3;
                        Vector3 pa = Vector3.Lerp(a[i0], a[i1], f), pb = Vector3.Lerp(b[i0], b[i1], f);
                        float off = s == 0 ? -0.05f : 0.05f;
                        strakes.Beam(pa + V(off, 0, 0), pb + V(off, 0, 0), 0.12f, 0.08f);
                    }
                strakes.Beam(a[0] + V(0, 0.08f, 0), b[0] + V(0, 0.08f, 0), 0.22f, 0.16f);
                strakes.Beam(a[4] + V(0, 0.08f, 0), b[4] + V(0, 0.08f, 0), 0.22f, 0.16f);
            }
            // Stem rising to the dragon's neck, and the stern curling up and back.
            var posts = new MeshBuilder();
            Vector3 Stem(float s) => V(0f, deck + 0.3f + 4.6f * Mathf.Pow(s, 1.5f), L * 0.97f + 2.4f * Mathf.Sin(s * Mathf.PI * 0.5f));
            Vector3 Stern(float s) => V(0f, deck + 0.3f + 4.0f * Mathf.Pow(s, 1.4f), -L * 0.97f - 1.9f * Mathf.Sin(s * Mathf.PI * 0.5f) + 1.2f * s * s * s);
            for (int i = 0; i < 8; i++)
            {
                float s0 = i / 8f, s1 = (i + 1) / 8f, w = Mathf.Lerp(0.55f, 0.32f, s0);
                posts.Beam(Stem(s0), Stem(s1), 0.28f, w);
                posts.Beam(Stern(s0), Stern(s1), 0.28f, w);
            }
            posts.Torus(Stern(1f) + V(0f, 0.25f, 0.45f), 0.45f, 0.13f, 12, 5); // the curl (in the deck plane)
            // Dragon head on the prow.
            Vector3 hd = Stem(1f) + V(0f, 0.45f, 0.55f);
            posts.Sphere(hd, V(0.48f, 0.55f, 0.75f), 10, 6);
            posts.Lathe(hd + V(0f, -0.05f, 0.5f), Quaternion.Euler(90, 0, 0), V(1f, 1f, 1f), new[]
                { new Vector2(0.38f, 0f), new Vector2(0.33f, 0.6f), new Vector2(0.22f, 1.2f), new Vector2(0f, 1.35f) }, 8);
            posts.Beam(hd + V(0f, -0.35f, 0.3f), hd + V(0f, -0.42f, 1.6f), 0.4f, 0.14f); // lower jaw
            foreach (float s in new[] { -1f, 1f })
            {
                posts.Beam(hd + V(s * 0.25f, 0.35f, -0.2f), hd + V(s * 0.5f, 1.3f, -1.0f), 0.12f, 0.12f); // horns
                posts.Beam(hd + V(s * 0.3f, 0.1f, -0.5f), hd + V(s * 0.55f, -0.4f, -1.2f), 0.06f, 0.35f); // frills
            }
            Part(standIn, "Hull", hull, Mats.Get("darkwood"), null);
            Part(standIn, "Strakes", strakes, Mats.Get("wood"), "hull planking");
            Part(standIn, "Prow and stern", posts, Mats.Get("darkwood"), null);
            var teeth = new MeshBuilder();
            for (int i = 0; i < 5; i++)
                foreach (float s in new[] { -1f, 1f })
                    teeth.Cone(hd + V(s * 0.18f, -0.32f, 0.5f + i * 0.25f), 0.06f, 0.18f, 4);
            Part(standIn, "Teeth", teeth, Mats.Get("bone"), "dragon's teeth");
            var eyes = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f }) eyes.Sphere(hd + V(s * 0.38f, 0.2f, 0.25f), 0.12f, 6, 4);
            Part(standIn, "Dragon eyes", eyes, Mats.Get("arcane"), "glowing eyes");

            // Mast, yard and the striped square sail (its own pivot, so the magic wind can fill it).
            var mast = new MeshBuilder();
            mast.Tapered(V(0f, 0.2f, 0.8f), 0.24f, 0.16f, 9.6f, 8);
            mast.Beam(V(-4.6f, 8.7f, 0.8f), V(4.6f, 8.7f, 0.8f), 0.24f, 0.24f);
            Part(standIn, "Mast", mast, Mats.Get("wood"), null);
            sail = new GameObject("Sail").transform;
            sail.SetParent(standIn, false);
            sail.localPosition = V(0f, 8.6f, 0.95f);
            var red = new MeshBuilder(); var cream = new MeshBuilder();
            const int cols = 7, rows = 6;
            for (int cI = 0; cI < cols; cI++)
            {
                var mb = cI % 2 == 0 ? red : cream;
                for (int r = 0; r < rows; r++)
                {
                    Vector3 S(int ci, int ri)
                    {
                        float x = -4.3f + ci * 8.6f / cols, yv = -ri * 6.2f / rows;
                        float bulge = Mathf.Sin(Mathf.PI * ri / rows) * Mathf.Cos(Mathf.PI * x / 8.6f) * 1.0f;
                        return V(x, yv, bulge);
                    }
                    mb.TriBoth(S(cI, r), S(cI + 1, r), S(cI + 1, r + 1));
                    mb.TriBoth(S(cI, r), S(cI + 1, r + 1), S(cI, r + 1));
                }
            }
            Part(sail, "Red stripes", red, Mats.Get("barnred"), "sail");
            Part(sail, "Cream stripes", cream, Mats.Get("apron"), "sail");
            var rig = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                rig.Beam(V(0f, 9.7f, 0.8f), V(s * 2.1f, deck + 0.1f, -2.5f), 0.04f, 0.04f);
                rig.Beam(V(0f, 9.7f, 0.8f), V(s * 2.0f, deck + 0.1f, 4.8f), 0.04f, 0.04f);
            }
            rig.Beam(V(0f, 9.7f, 0.8f), Stem(0.9f), 0.04f, 0.04f);
            Part(standIn, "Rigging", rig, Mats.Get("rope"), "rope");

            // Shields along both gunwales.
            string[] paint = { "barnred", "gold", "banner", "apron" };
            var faces = new MeshBuilder[paint.Length];
            for (int i = 0; i < faces.Length; i++) faces[i] = new MeshBuilder();
            var bosses = new MeshBuilder();
            for (int i = 0; i < 9; i++)
            {
                float z = -6.8f + i * 1.65f, u = z / L, w = 2.35f * Mathf.Pow(1f - u * u, 0.55f) + 0.1f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var at = V(s * w, deck + 0.05f, z);
                    faces[(i + (s > 0 ? 0 : 2)) % paint.Length].Lathe(at, Quaternion.Euler(0, 0, -s * 90f), Vector3.one, new[]
                        { new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.62f, 0.05f), new Vector2(0.3f, 0.1f), new Vector2(0f, 0.12f) }, 14);
                    bosses.Sphere(at + V(s * 0.12f, 0f, 0f), 0.15f, 6, 4);
                }
            }
            for (int i = 0; i < faces.Length; i++) Part(standIn, "Shields " + paint[i], faces[i], Mats.Get(paint[i]), "shield");
            Part(standIn, "Shield bosses", bosses, Mats.Get("iron"), "shield boss");

            // Seven spectral oars a side, each on its own pivot so they can row.
            var ghost = NoFog.Plain(new Color(0.35f, 0.95f, 0.85f), new Color(0.35f, 1.8f, 1.5f));
            for (int i = 0; i < 7; i++)
            {
                float z = -6.2f + i * 1.9f, u = z / L, w = 2.35f * Mathf.Pow(1f - u * u, 0.55f) + 0.06f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var pv = new GameObject("Oar").transform;
                    pv.SetParent(standIn, false);
                    pv.localPosition = V(s * w, deck + 0.15f, z);
                    var oar = new MeshBuilder();
                    oar.Beam(V(-s * 1.2f, 0.25f, 0f), V(s * 5.2f, -1.4f, 0f), 0.11f, 0.11f);
                    oar.Beam(V(s * 4.8f, -1.3f, 0f), V(s * 6.3f, -1.72f, 0f), 0.48f, 0.06f);
                    Part(pv, "Oar", oar, ghost, "spectral oar");
                    oars.Add(pv); oarSide.Add(s);
                }
            }

            // The warlock's place at the stern, and his steering magic.
            seat = new GameObject("Steering place").transform;
            seat.SetParent(transform, false);
            seat.localPosition = V(0f, deck + 0.15f, -7.6f);
            magic = new GameObject("Steering magic").transform;
            magic.SetParent(transform, false);
            magic.localPosition = seat.localPosition;
            var runes = new MeshBuilder();
            runes.Torus(V(0f, 0.05f, 0f), 1.15f, 0.05f, 32, 4);
            runes.Torus(V(0f, 0.05f, 0f), 0.8f, 0.035f, 28, 4);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 p = V(Mathf.Cos(a) * 0.98f, 0.06f, Mathf.Sin(a) * 0.98f);
                runes.TriBoth(p + V(0, 0, 0.12f), p + V(0.08f, 0, -0.06f), p + V(-0.08f, 0, -0.06f));
            }
            runeRing = new GameObject("Rune circle").transform;
            runeRing.SetParent(magic, false);
            Part(runeRing, "Runes", runes, NoFog.Plain(new Color(0.5f, 0.9f, 1f), new Color(0.6f, 2.2f, 2.8f)), "rune light");
            var o = new MeshBuilder();
            o.Sphere(Vector3.zero, 0.2f, 10, 7);
            orb = new GameObject("Steering orb").transform;
            orb.SetParent(magic, false);
            orb.localPosition = V(0f, 1.15f, 0.55f);
            Part(orb, "Orb", o, NoFog.Plain(new Color(0.7f, 1f, 1f), new Color(1.5f, 3f, 3.2f)), "magic");
            handLight = Build.PointLight(magic, "Steering glow", magic.position + V(0, 1.2f, 0.5f), new Color(0.45f, 0.95f, 1f), 9f, 0f, false);
            motes = WindMotes.Make(transform, sail);
            magic.gameObject.SetActive(false);
            Stow();
            LoadMeshy();
        }

        /// <summary>
        /// If a Meshy longship has been added (Resources/Models/Longship/Longship), it replaces the stand-in
        /// hull, sail and shields; the magic, the oars' glow and the steering place stay.
        /// </summary>
        /// <summary>Turn the Meshy model by this many degrees if its bow comes in facing backwards (try 180).</summary>
        public static float ModelYaw = 0f;

        /// <summary>The trireme's length from bow to stern in metres (Will: the main vessel, "I wouldn't like it to be enormous").</summary>
        public const float TriremeLength = 17f;

        void LoadMeshy()
        {
            // Will's Meshy trireme is the main vessel (18 Dec 2026); the Meshy longship slot is the fallback.
            string name = "Trireme";
            float length = TriremeLength;
            var prefab = Resources.Load<GameObject>("Models/Trireme/Trireme");
            if (prefab == null) { name = "Longship"; length = 23f; prefab = Resources.Load<GameObject>("Models/Longship/Longship"); }
            if (prefab == null) return;
            var go = Instantiate(prefab, model);
            go.name = "Meshy " + name.ToLowerInvariant();
            var tex = Resources.Load<Texture2D>("Models/" + name + "/" + name + "_texture");
            if (tex != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mats.Textured(name, tex, 0.25f);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return;
            float s = length / Mathf.Max(b.size.x, b.size.z);
            go.transform.localScale *= s;
            if (b.size.x > b.size.z) go.transform.localRotation = Quaternion.Euler(0, 90f, 0) * go.transform.localRotation;
            go.transform.localPosition = V(0f, -b.min.y * s - 0.6f, 0f);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (ModelYaw != 0f) go.transform.localRotation = Quaternion.Euler(0, ModelYaw, 0) * go.transform.localRotation;
            var standIn = model.Find("Stand-in longship");
            if (standIn)
                foreach (Transform c in standIn)
                    if (c.name != "Oar") c.gameObject.SetActive(false);
        }

        static void Part(Transform parent, string name, MeshBuilder mb, Material mat, string why)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var mesh = mb.ToMesh(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (why == null) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            else go.AddComponent<Passable>().why = why;
        }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>The nearest docked longship within r metres of its boarding place, if any.</summary>
        public static Longship Nearest(Vector3 p, float r)
        {
            Longship best = null; float bd = r * r;
            foreach (var s in all)
            {
                if (!s.Docked) continue;
                Vector3 d = s.alightAt - p; d.y *= 0.3f;
                Vector3 d2 = s.transform.position - p; d2.y *= 0.3f;
                float q = Mathf.Min(d.sqrMagnitude, d2.sqrMagnitude * 0.25f);
                if (q < bd) { bd = q; best = s; }
            }
            return best;
        }

        // ------------------------------------------------------------------ sailing

        public void Launch()
        {
            // Climbing back aboard at sea (from the Wend's surfboard): carry on sailing.
            if (mode == Mode.Sailing) { Say("Back aboard."); return; }
            mode = Mode.CastOff; t = 0f; speed = 0f;
            from = transform.position; fromYaw = yaw;
            magic.gameObject.SetActive(true);
            if (waves) waves.gameObject.SetActive(true);
            Say("The runes wake. W calls the wind.");
        }

        public void Drive(float camYaw, float camPitch, WarlockController ctl)
        {
            float dt = Time.deltaTime;
            t += dt;
            Magic(dt);
            switch (mode)
            {
                case Mode.CastOff:
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 2.5f);
                    Vector3 fwd = Quaternion.Euler(0, berthYaw, 0) * Vector3.forward;
                    Vector3 p = from + fwd * 10f * k;
                    transform.position = V(p.x, transform.position.y, p.z);
                    speed = 4f * k;
                    Float(dt);
                    if (t >= 2.5f) { mode = Mode.Sailing; t = 0f; }
                    Prompt("Casting off...");
                    return;
                }
                case Mode.Docking:
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 4f);
                    Vector3 p = Vector3.Lerp(from, berth, k);
                    transform.position = V(p.x, transform.position.y, p.z);
                    yaw = Mathf.LerpAngle(fromYaw, berthYaw, k);
                    speed = Mathf.Lerp(speed, 0f, k);
                    Float(dt);
                    Prompt("Coming alongside...");
                    if (t >= 4f) Dock(ctl);
                    return;
                }
                case Mode.Sailing:
                    Sail(dt);
                    break;
            }
        }

        void Sail(float dt)
        {
            Vector2 m = WarlockInput.Move;
            float target = m.y > 0.1f ? (WarlockInput.Run ? Gale : Cruise) * m.y : m.y < -0.1f ? -4f : 0f;
            Move(target, m.x, dt, true);
            SailExtras();
        }

        /// <summary>
        /// The Wend: while the warlock is off surfing, the seafarer sails her after him (roughly; he's
        /// had a few), trailing behind and beside him and steering round rocks. travel is the way he's
        /// going (unit, flat); wobble grows as the seafarer drinks. Called each frame by WendSurfboard.
        /// </summary>
        public void SailTowards(Vector3 target, Vector3 travel, float dt, float wobble = 1f)
        {
            if (mode != Mode.Sailing) { mode = Mode.Sailing; magic.gameObject.SetActive(true); if (waves) waves.gameObject.SetActive(true); }
            // Aim for a spot trailing behind and beside him, not at him.
            Vector3 aim = target - travel * 30f + new Vector3(travel.z, 0f, -travel.x) * 14f;
            Vector3 d = aim - transform.position; d.y = 0f;
            float dist = d.magnitude;
            bool close = new Vector2(target.x - transform.position.x, target.z - transform.position.z).magnitude < 16f;
            float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Mathf.Sin(Time.time * 0.3f) * 8f * wobble;
            float steer = Mathf.Clamp(Mathf.DeltaAngle(yaw, want) / 35f, -1f, 1f);
            float go = close ? 0f : dist > 140f ? Gale + 4f : dist > 30f ? Mathf.Clamp(dist * 0.3f, 6f, Gale) : dist > 10f ? 5f : 0f;
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            if (SeaRealms.Blocked(transform.position + fwd * 30f, 6f)) steer = steer >= 0f ? -1f : 1f;
            Move(go, steer, dt, false);
            Magic(dt);
        }

        void Move(float target, float steerIn, float dt, bool player)
        {
            speed = Mathf.MoveTowards(speed, target, (target > speed ? 3.5f : 2.5f) * dt);
            float steer = Mathf.Lerp(9f, 30f, Mathf.Clamp01(Mathf.Abs(speed) / Cruise));
            turn = Mathf.Lerp(turn, steerIn * steer, dt * 2.5f);
            yaw += turn * dt;
            lean = Mathf.Lerp(lean, -turn * 0.35f, dt * 2f);

            var realm = SeaRealms.Current;
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 next = transform.position + fwd * speed * dt;
            // Whirlpools spin her round and draw her in.
            foreach (var w in realm.Whirls)
            {
                Vector2 d = new Vector2(w.x - next.x, w.y - next.z);
                float dist = d.magnitude;
                if (dist < w.z * 1.6f)
                {
                    float pull = 1f - dist / (w.z * 1.6f);
                    yaw += 55f * pull * dt;
                    next += new Vector3(d.x, 0, d.y).normalized * 3f * pull * dt;
                    if (player && dist < w.z * 0.5f) Prompt("The whirlpool has you! Call a gale (Shift) to break free");
                }
            }
            // Rocks and shore: bounce off gently.
            Vector3 bow = next + fwd * 10f, stern = next - fwd * 9f;
            if (SeaRealms.Blocked(bow, 1.5f) || SeaRealms.Blocked(next, 2.5f) || SeaRealms.Blocked(stern, 1.5f))
            {
                speed = -speed * 0.3f;
                next = transform.position;
                if (player) Say("Thud. Rocks.");
            }
            // The edge of this sea: an invisible current turns her back.
            Vector3 fromC = next - realm.Centre; fromC.y = 0f;
            if (fromC.magnitude > realm.Range)
            {
                next = realm.Centre + fromC.normalized * realm.Range;
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(-fromC.x, -fromC.z) * Mathf.Rad2Deg, 30f * dt);
                if (player) Say("A strange current turns you back. Open a portal (F) to go further.");
            }
            transform.position = V(next.x, transform.position.y, next.z);
            Float(dt);
        }

        void SailExtras()
        {
            var realm = SeaRealms.Current;

            // Portal.
            if (WarlockInput.FlyToggle)
            {
                if (portal == null) { nextRealm = NextRealm(nextRealm - 1); portal = Portal.Open(transform, SeaRealms.All[nextRealm]); }
                else { nextRealm = NextRealm(nextRealm); portal.Retarget(SeaRealms.All[nextRealm]); }
            }
            if (portal != null)
            {
                if (portal.Crossed(transform.position)) GoThrough(portal.Dest);
                else if (portal.Expired(transform.position)) { portal.Close(); portal = null; }
            }

            // Prompts.
            if (toast > 0f) { toast -= Time.deltaTime; PlaceHud.Prompt = toastText; }
            else if (portal != null) Prompt("Sail through the portal to " + portal.Dest.Name + "  (F: another sea)");
            else if (realm == SeaRealms.Home && (transform.position - berth).magnitude < 40f)
            {
                Prompt("E / X: come alongside the jetty");
                if (WarlockInput.Interact) { mode = Mode.Docking; t = 0f; from = transform.position; fromYaw = yaw; }
            }
            else Prompt("W wind, Shift gale, A/D steer, F open a portal" + (realm == SeaRealms.Home ? "" : ", Home sails you back to Haven Isle"));
        }

        int NextRealm(int after)
        {
            int n = SeaRealms.All.Count;
            for (int i = 1; i <= n; i++)
            {
                int k = (after + i) % n;
                if (SeaRealms.All[k] != SeaRealms.Current) return k;
            }
            return 0;
        }

        void GoThrough(SeaRealm dest)
        {
            portal.Close();
            portal = null;
            SeaRealms.Enter(dest);
            Sfx.Cue("portal-through", 0.7f);
            Vector3 p = dest.ArrivePoint;
            transform.position = V(p.x, transform.position.y, p.z);
            yaw = dest.ArriveYaw;
            if (trail) trail.Clear();
            Portal.Flash(transform, dest);
            Say(dest.Name + ". " + dest.Blurb + ".", 6f);
        }

        /// <summary>Rides the waves: height from the sea, pitch and roll from the slope under her.</summary>
        void Float(float dt)
        {
            float tm = Time.time;
            Vector3 p = transform.position;
            Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, r = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            float hc = SeaRealms.Wave(p.x, p.z, tm);
            float hb = SeaRealms.Wave(p.x + f.x * 9f, p.z + f.z * 9f, tm), hs = SeaRealms.Wave(p.x - f.x * 9f, p.z - f.z * 9f, tm);
            float hl = SeaRealms.Wave(p.x - r.x * 2.4f, p.z - r.z * 2.4f, tm), hr = SeaRealms.Wave(p.x + r.x * 2.4f, p.z + r.z * 2.4f, tm);
            float pitch = Mathf.Atan2(hb - hs, 18f) * Mathf.Rad2Deg, roll = Mathf.Atan2(hl - hr, 4.8f) * Mathf.Rad2Deg;
            transform.position = V(p.x, (hc + hb + hs) / 3f - 0.15f, p.z);
            transform.rotation = Quaternion.Euler(-pitch, yaw, roll + lean);
        }

        void Magic(float dt)
        {
            float go = Mathf.Clamp01(Mathf.Abs(speed) / Cruise);
            rowPhase += dt * (1.2f + 2.4f * go) * (speed >= 0f ? 1f : -1f);
            for (int i = 0; i < oars.Count; i++)
            {
                float s = oarSide[i], ph = rowPhase + i / 2 * 0.12f;
                float sweep = Mathf.Sin(ph) * 26f * Mathf.Max(0.25f, go), lift = (Mathf.Cos(ph) * 8f + 4f) * Mathf.Max(0.3f, go);
                oars[i].localRotation = Quaternion.Euler(0f, s * sweep, s * lift);
            }
            if (sail) sail.localScale = V(1f, 1f, 0.35f + 0.9f * go + Mathf.Sin(Time.time * 2.1f) * 0.06f);
            if (runeRing) runeRing.localRotation = Quaternion.Euler(0f, Time.time * (40f + 120f * go), 0f);
            if (orb) orb.localPosition = V(Mathf.Sin(Time.time * 1.3f) * 0.05f, 1.15f + Mathf.Sin(Time.time * 2.7f) * 0.06f, 0.55f);
            if (handLight) handLight.intensity = 1.6f + go * 2.4f + Mathf.Sin(Time.time * 9f) * 0.3f;
            if (motes) motes.Run(go, dt);
            if (trail && mode != Mode.Docked)
            {
                trailClock += dt;
                if (Mathf.Abs(speed) > 1f && trailClock > 0.22f)
                {
                    trailClock = 0f;
                    Vector3 back = transform.position - (Quaternion.Euler(0, yaw, 0) * Vector3.forward) * 11.5f;
                    trail.Drop(V(back.x, SeaRealms.Wave(back.x, back.z, Time.time) + 0.05f, back.z), yaw);
                }
            }
            if (waves) waves.Follow(transform.position);
        }

        void Stow()
        {
            for (int i = 0; i < oars.Count; i++) oars[i].localRotation = Quaternion.Euler(0f, 0f, oarSide[i] * 50f);
            if (sail) sail.localScale = V(1f, 0.35f, 0.2f);
        }

        void Dock(WarlockController ctl)
        {
            if (portal != null) { portal.Close(); portal = null; }
            if (SeaRealms.Current != SeaRealms.Home) SeaRealms.Enter(SeaRealms.Home);
            mode = Mode.Docked;
            speed = 0f; turn = 0f; lean = 0f; yaw = berthYaw;
            transform.position = berth;
            Float(0f);
            magic.gameObject.SetActive(false);
            if (motes) motes.Run(0f, 0f);
            if (waves) waves.gameObject.SetActive(false);
            if (trail) trail.Clear();
            Stow();
            toast = 0f;
            if (ctl) ctl.Alight(alightAt);
        }

        public void ReturnHome(WarlockController ctl) => Dock(ctl);

        void Say(string s, float secs = 3f) { toastText = s; toast = secs; }
        void Prompt(string s) { if (toast > 0f) { toast -= Time.deltaTime; PlaceHud.Prompt = toastText; } else PlaceHud.Prompt = s; }
    }

    /// <summary>A shimmering ring opened ahead of the ship, leading to another sea.</summary>
    public class Portal : MonoBehaviour
    {
        public SeaRealm Dest { get; private set; }
        Vector3 plane, normal, opened;
        float age, closing = -1f;
        Transform swirl;
        MeshRenderer ringR, swirlR, armsR;
        Light light;
        const float Radius = 9f;

        public static Portal Open(Transform ship, SeaRealm dest)
        {
            Vector3 f = ship.forward; f.y = 0f; f.Normalize();
            var go = new GameObject("Portal");
            go.layer = 2;
            var p = go.AddComponent<Portal>();
            p.opened = ship.position;
            p.normal = f;
            p.plane = ship.position + f * 45f;
            go.transform.position = new Vector3(p.plane.x, HavenIsle.SeaLevel + 7.5f, p.plane.z);
            go.transform.rotation = Quaternion.LookRotation(f);
            p.Make();
            p.Retarget(dest);
            Sfx.Play("portal-open", go.transform.position, 0.8f, 0.9f, 260f);
            return p;
        }

        /// <summary>A brief ring closing behind the ship as it arrives somewhere new.</summary>
        public static void Flash(Transform ship, SeaRealm from)
        {
            var go = new GameObject("Portal (closing)");
            go.layer = 2;
            var p = go.AddComponent<Portal>();
            Vector3 f = ship.forward; f.y = 0f; f.Normalize();
            p.normal = f; p.plane = ship.position - f * 30f; p.opened = ship.position;
            go.transform.position = new Vector3(p.plane.x, HavenIsle.SeaLevel + 7.5f, p.plane.z);
            go.transform.rotation = Quaternion.LookRotation(f);
            p.Make();
            p.Retarget(from);
            p.age = 1f;
            p.Close();
        }

        void Make()
        {
            var ring = new MeshBuilder();
            ring.Torus(Vector3.zero, Radius, 0.7f, 48, 8);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector3 c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Radius + 1.1f);
                ring.Cone(c, 0.35f, 0.9f, 4);
            }
            ringR = Add("Ring", ring, transform, Quaternion.Euler(90f, 0f, 0f));
            swirl = new GameObject("Swirl").transform;
            swirl.SetParent(transform, false);
            swirl.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var disc = new MeshBuilder();
            var arms = new MeshBuilder();
            int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                disc.TriBoth(Vector3.zero, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * Radius, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * Radius);
            }
            for (int arm = 0; arm < 4; arm++)
                for (int i = 0; i < 18; i++)
                {
                    float s0 = i / 18f, s1 = (i + 1) / 18f;
                    float a0 = arm * Mathf.PI / 2f + s0 * 4f, a1 = arm * Mathf.PI / 2f + s1 * 4f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0), 0.02f, Mathf.Sin(a0)) * s0 * Radius;
                    Vector3 p1 = new Vector3(Mathf.Cos(a1), 0.02f, Mathf.Sin(a1)) * s1 * Radius;
                    Vector3 w0 = new Vector3(-Mathf.Sin(a0), 0, Mathf.Cos(a0)) * (0.2f + s0 * 0.9f);
                    Vector3 w1 = new Vector3(-Mathf.Sin(a1), 0, Mathf.Cos(a1)) * (0.2f + s1 * 0.9f);
                    arms.TriBoth(p0 - w0, p1 - w1, p1 + w1);
                    arms.TriBoth(p0 - w0, p1 + w1, p0 + w0);
                }
            swirlR = Add("Depths", disc, swirl, Quaternion.identity);
            armsR = Add("Arms", arms, swirl, Quaternion.identity);
            light = Build.PointLight(transform, "Portal light", transform.position, Color.white, 40f, 4f, false);
            transform.localScale = Vector3.one * 0.01f;
        }

        MeshRenderer Add(string name, MeshBuilder mb, Transform parent, Quaternion rot)
        {
            var go = new GameObject(name);
            go.layer = 2;
            go.transform.SetParent(parent, false);
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Passable>().why = "portal (sail through it)";
            return r;
        }

        public void Retarget(SeaRealm dest)
        {
            Dest = dest;
            Color c = dest.PortalColour;
            ringR.sharedMaterial = NoFog.Plain(c * 0.8f, c * 2.6f);
            swirlR.sharedMaterial = NoFog.Plain(dest.HasAir ? dest.Sky : new Color(0.1f, 0.2f, 0.25f), dest.HasAir ? dest.Water * 0.8f : new Color(0.05f, 0.2f, 0.2f));
            armsR.sharedMaterial = NoFog.Plain(c, c * 1.8f);
            if (light) light.color = c;
        }

        public bool Crossed(Vector3 ship)
        {
            if (closing >= 0f || age < 0.8f) return false;
            float d = Vector3.Dot(ship - plane, normal);
            Vector3 onPlane = ship - normal * d; onPlane.y = 0f;
            Vector3 c = plane; c.y = 0f;
            return d > 0f && d < 6f && (onPlane - c).magnitude < Radius + 1.5f;
        }

        public bool Expired(Vector3 ship) => age > 45f || Vector3.Dot(ship - plane, normal) > 60f || (ship - opened).magnitude > 220f;

        public void Close() { if (closing < 0f) closing = 0f; }

        void Update()
        {
            age += Time.deltaTime;
            if (swirl) swirl.Rotate(0f, 160f * Time.deltaTime, 0f, Space.Self);
            float s;
            if (closing >= 0f)
            {
                closing += Time.deltaTime;
                s = Mathf.Max(0.001f, 1f - closing / 0.8f);
                if (closing > 0.8f) { Destroy(gameObject); return; }
            }
            else s = Mathf.SmoothStep(0.01f, 1f, age / 0.8f);
            transform.localScale = Vector3.one * s * (1f + Mathf.Sin(age * 3f) * 0.03f);
            if (light) light.intensity = 4f * s + Mathf.Sin(age * 11f) * 0.5f;
        }
    }

    /// <summary>The rolling sea round the ship while sailing: a grid that follows her and rises with the waves.</summary>
    public class WaveSea : MonoBehaviour
    {
        const int N = 64;
        const float Size = 380f;
        Mesh mesh;
        Vector3[] verts;
        MeshRenderer rend;

        public static WaveSea Make(Transform parent)
        {
            var go = new GameObject("Rolling sea");
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var w = go.AddComponent<WaveSea>();
            w.mesh = new Mesh { name = "Rolling sea" };
            w.mesh.MarkDynamic();
            w.verts = new Vector3[(N + 1) * (N + 1)];
            var tris = new int[N * N * 6];
            int k = 0;
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int i = z * (N + 1) + x;
                    tris[k++] = i; tris[k++] = i + N + 1; tris[k++] = i + 1;
                    tris[k++] = i + 1; tris[k++] = i + N + 1; tris[k++] = i + N + 2;
                }
            w.mesh.vertices = w.verts;
            w.mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = w.mesh;
            w.rend = go.AddComponent<MeshRenderer>();
            w.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Passable>().why = "waves (the ship floats on them)";
            go.SetActive(false);
            return w;
        }

        public void Follow(Vector3 ship)
        {
            // The Wend draws its own water (WendWater).
            bool endless = SeaRealms.Current != null && SeaRealms.Current.Endless;
            if (rend.enabled == endless) rend.enabled = !endless;
            if (endless) return;
            float step = Size / N;
            float ox = Mathf.Round(ship.x / step) * step - Size * 0.5f, oz = Mathf.Round(ship.z / step) * step - Size * 0.5f;
            float tm = Time.time;
            float sea = HavenIsle.SeaLevel + 0.03f;
            for (int z = 0; z <= N; z++)
                for (int x = 0; x <= N; x++)
                {
                    float wx = ox + x * step, wz = oz + z * step;
                    float ex = Mathf.Min(x, N - x) / (N * 0.18f), ez = Mathf.Min(z, N - z) / (N * 0.18f);
                    float fade = Mathf.Clamp01(Mathf.Min(ex, ez));
                    float h = SeaRealms.Wave(wx, wz, tm);
                    verts[z * (N + 1) + x] = new Vector3(wx, Mathf.Lerp(sea, h, fade), wz);
                }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var realm = SeaRealms.Current;
            if (realm != null && realm.water != null && rend.sharedMaterial != realm.water) rend.sharedMaterial = realm.water;
        }
    }

    /// <summary>Glowing runes left on the water behind the ship, shrinking away.</summary>
    public class RuneTrail : MonoBehaviour
    {
        readonly List<Transform> pool = new List<Transform>();
        readonly List<float> born = new List<float>();
        int next;
        const float Life = 5f;

        public static RuneTrail Make(Transform parent)
        {
            var go = new GameObject("Rune trail");
            go.transform.SetParent(parent, false);
            var tr = go.AddComponent<RuneTrail>();
            var mb = new MeshBuilder();
            // A rune: a diamond with a cross-stroke.
            mb.TriBoth(new Vector3(0, 0, 0.9f), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 0));
            mb.TriBoth(new Vector3(0, 0, -0.9f), new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0));
            mb.TriBoth(new Vector3(-1.1f, 0, 0.12f), new Vector3(1.1f, 0, 0.12f), new Vector3(1.1f, 0, -0.12f));
            mb.TriBoth(new Vector3(-1.1f, 0, 0.12f), new Vector3(1.1f, 0, -0.12f), new Vector3(-1.1f, 0, -0.12f));
            var mesh = mb.ToMesh("Rune");
            var mat = NoFog.Plain(new Color(0.45f, 0.95f, 1f), new Color(0.6f, 2.4f, 2.8f));
            for (int i = 0; i < 40; i++)
            {
                var r = new GameObject("Rune");
                r.layer = 2;
                r.transform.SetParent(go.transform, false);
                r.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rd = r.AddComponent<MeshRenderer>();
                rd.sharedMaterial = mat;
                rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.AddComponent<Passable>().why = "rune light on the water";
                r.SetActive(false);
                tr.pool.Add(r.transform);
                tr.born.Add(-99f);
            }
            return tr;
        }

        public void Drop(Vector3 at, float yaw)
        {
            var r = pool[next];
            r.position = at + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
            r.rotation = Quaternion.Euler(0f, yaw + Random.Range(-40f, 40f), 0f);
            r.gameObject.SetActive(true);
            born[next] = Time.time;
            next = (next + 1) % pool.Count;
        }

        public void Clear() { foreach (var r in pool) r.gameObject.SetActive(false); }

        void Update()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].gameObject.activeSelf) continue;
                float a = (Time.time - born[i]) / Life;
                if (a >= 1f) { pool[i].gameObject.SetActive(false); continue; }
                pool[i].localScale = Vector3.one * (1f - a) * (1f + a * 0.6f);
                Vector3 p = pool[i].position;
                pool[i].position = new Vector3(p.x, SeaRealms.Wave(p.x, p.z, Time.time) + 0.05f, p.z);
            }
        }
    }

    /// <summary>Motes of magic wind streaming from the stern into the sail.</summary>
    public class WindMotes : MonoBehaviour
    {
        readonly List<Transform> motes = new List<Transform>();
        readonly List<float> phase = new List<float>();
        Transform sail;
        float t;

        public static WindMotes Make(Transform ship, Transform sail)
        {
            var go = new GameObject("Magic wind");
            go.transform.SetParent(ship, false);
            var w = go.AddComponent<WindMotes>();
            w.sail = sail;
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, 0.12f, 6, 4);
            var mesh = mb.ToMesh("Mote");
            var mat = NoFog.Plain(new Color(0.8f, 1f, 1f), new Color(1.2f, 2.8f, 3f));
            for (int i = 0; i < 18; i++)
            {
                var m = new GameObject("Mote");
                m.layer = 2;
                m.transform.SetParent(go.transform, false);
                m.AddComponent<MeshFilter>().sharedMesh = mesh;
                m.AddComponent<MeshRenderer>().sharedMaterial = mat;
                m.AddComponent<Passable>().why = "magic wind";
                w.motes.Add(m.transform);
                w.phase.Add(i / 18f);
            }
            go.SetActive(false);
            return w;
        }

        public void Run(float strength, float dt)
        {
            gameObject.SetActive(strength > 0.05f);
            if (strength <= 0.05f) return;
            t += dt * (0.35f + strength * 0.6f);
            for (int i = 0; i < motes.Count; i++)
            {
                float s = (phase[i] + t) % 1f;
                float lane = (i % 6) / 5f - 0.5f;
                Vector3 a = new Vector3(lane * 3f, 2.5f + (i % 3), -12f);
                Vector3 b = new Vector3(lane * 7f, 5.5f + (i % 4) * 0.6f, 0.6f);
                Vector3 p = Vector3.Lerp(a, b, s) + new Vector3(Mathf.Sin(s * 9f + i) * 0.5f, Mathf.Sin(s * 6f + i * 2f) * 0.4f, 0f);
                motes[i].localPosition = p;
                motes[i].localScale = Vector3.one * Mathf.Sin(s * Mathf.PI) * (0.6f + strength);
            }
        }
    }

    /// <summary>
    /// The sky for whichever sea the ship is in. Haven Isle keeps the island theme's fog and sky; the far
    /// seas bring their own, and the Howling Deep brings rain and lightning. Lives on the camera.
    /// </summary>
    public class SeaSky : MonoBehaviour
    {
        Camera cam;
        bool saved;
        float baseFog;
        Color baseFogColour, baseBg, baseAmbient;
        Transform rain;
        GameObject bolt;
        float nextFlash = 5f, flash, thunderIn = -1f;

        void Start()
        {
            cam = GetComponent<Camera>();
            SeaRealms.Entered += Apply;
            Look.Changed += _ => { saved = false; if (SeaRealms.Current != null && SeaRealms.Current.HasAir) Apply(SeaRealms.Current); };
            MakeRain();
        }

        void Save()
        {
            baseFog = RenderSettings.fogDensity; baseFogColour = RenderSettings.fogColor;
            baseBg = cam.backgroundColor; baseAmbient = RenderSettings.ambientLight; saved = true;
        }

        void Apply(SeaRealm r)
        {
            if (!cam) return;
            if (r.HasAir)
            {
                if (!saved) Save();
                RenderSettings.fogDensity = r.FogDensity; RenderSettings.fogColor = r.Fog;
                cam.backgroundColor = r.Sky; RenderSettings.ambientLight = r.Ambient;
            }
            else if (saved)
            {
                RenderSettings.fogDensity = baseFog; RenderSettings.fogColor = baseFogColour;
                cam.backgroundColor = baseBg; RenderSettings.ambientLight = baseAmbient;
                saved = false;
            }
        }

        void MakeRain()
        {
            var go = new GameObject("Rain");
            go.layer = 2;
            rain = go.transform;
            var mb = new MeshBuilder();
            var rng = new System.Random(5);
            for (int i = 0; i < 900; i++)
            {
                float x = (float)rng.NextDouble() * 80f - 40f, z = (float)rng.NextDouble() * 80f - 40f, y = (float)rng.NextDouble() * 20f;
                foreach (float dy in new[] { 0f, 20f })
                {
                    Vector3 a = new Vector3(x, y + dy, z), b = a + new Vector3(0.4f, -1.6f, 0f);
                    mb.TriBoth(a, b, b + new Vector3(0.03f, 0, 0.03f));
                }
            }
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Rain");
            var rd = go.AddComponent<MeshRenderer>();
            rd.sharedMaterial = NoFog.Plain(new Color(0.6f, 0.7f, 0.8f), new Color(0.15f, 0.18f, 0.22f));
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Passable>().why = "rain";
            go.SetActive(false);

            bolt = new GameObject("Lightning");
            bolt.layer = 2;
            var bm = new MeshBuilder();
            Vector3 p = new Vector3(0, 260f, 0);
            var rr = new System.Random(9);
            for (int i = 0; i < 14; i++)
            {
                Vector3 q = p + new Vector3((float)rr.NextDouble() * 24f - 12f, -18.5f, (float)rr.NextDouble() * 10f - 5f);
                bm.Beam(p, q, 1.4f, 1.4f);
                p = q;
            }
            bolt.AddComponent<MeshFilter>().sharedMesh = bm.ToMesh("Lightning");
            bolt.AddComponent<MeshRenderer>().sharedMaterial = NoFog.Plain(Color.white, new Color(4f, 4f, 5f));
            bolt.AddComponent<Passable>().why = "lightning";
            bolt.SetActive(false);
        }

        void LateUpdate()
        {
            var r = SeaRealms.Current;
            bool storm = r != null && r.Storm && SpaceSky.Amount <= 0f;
            if (rain) rain.gameObject.SetActive(storm);
            if (!storm) { if (bolt) bolt.SetActive(false); return; }
            Vector3 c = transform.position;
            rain.position = new Vector3(c.x, c.y - 10f - (Time.time * 26f) % 20f, c.z);
            nextFlash -= Time.deltaTime;
            if (thunderIn > 0f && (thunderIn -= Time.deltaTime) <= 0f) Sfx.Play(Random.value < 0.4f ? "thunder" : "thunder-far", bolt.transform.position, 1f, 0.95f, 900f);
            if (nextFlash <= 0f)
            {
                nextFlash = Random.Range(3.5f, 9f);
                flash = 0.25f;
                float a = Random.Range(0f, Mathf.PI * 2f);
                bolt.transform.position = new Vector3(c.x + Mathf.Cos(a) * 320f, 0f, c.z + Mathf.Sin(a) * 320f);
                bolt.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                thunderIn = 0.95f;      // the bolt is 320 m off, so the sound follows it
            }
            if (flash > 0f)
            {
                flash -= Time.deltaTime;
                bolt.SetActive(flash > 0.08f);
                float k = Mathf.Clamp01(flash / 0.25f);
                RenderSettings.ambientLight = Color.Lerp(r.Ambient, new Color(0.9f, 0.95f, 1.1f), k);
                cam.backgroundColor = Color.Lerp(r.Sky, new Color(0.5f, 0.55f, 0.65f), k);
            }
            else { bolt.SetActive(false); RenderSettings.ambientLight = r.Ambient; cam.backgroundColor = r.Sky; }
        }
    }
}
