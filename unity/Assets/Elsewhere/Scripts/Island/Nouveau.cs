using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// ChatGPT's second art batch on Haven Isle (branch chatgpt/art-batch-2, 17 Dec 2026): the Elsewhere
    /// fairy and six Art Nouveau props, all modelled at fairy scale (the fairy is 4 cm sole to crown).
    /// Here they are grown to suit the warlock, so the fae corners of the island read like a storybook:
    ///  - lantern caps (peacock-enamel mushrooms with glowing gills) stand round the fae trees;
    ///  - bell lilies nod in the breeze round the fae trees and the mushroom rings;
    ///  - harp roots arch out of the ground beside every other fae tree;
    ///  - mirror dew (a silvered water bead on a jade leaf) lines the waterfall lagoon;
    ///  - pilgrim beetles wander the meadows, stopping to rest;
    ///  - lead fairies (the Daylily) flit between the fae trees and come to look the warlock in the eye;
    ///  - the vesper bell hangs in a timber frame at the longship jetty: E / X rings it.
    /// Every model is looked up by name in Resources/Models/Nouveau, so a later batch can replace a file
    /// without code changes. A missing file just leaves that piece out. All passable (no colliders) except
    /// the bell frame's posts.
    /// </summary>
    public static class Nouveau
    {
        public const string Folder = "Models/Nouveau/";

        // How big each piece is drawn on the island (the files are at fairy scale).
        public const float LanternCap = 6f, BellLily = 5f, HarpRoot = 10f, MirrorDew = 9f, Beetle = 4f, Fairy = 8.5f, VesperBell = 6f;

        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        public static GameObject Model(string name)
        {
            if (cache.TryGetValue(name, out var p)) return p;
            try { p = Resources.Load<GameObject>(Folder + name); } catch { p = null; }
            if (!p) Debug.LogWarning("Elsewhere: no ChatGPT model at Resources/" + Folder + name + "; leaving it out.");
            cache[name] = p;
            return p;
        }

        /// <summary>A copy of a model, scaled, on the ground at a Unity position. Null if the file is missing.</summary>
        public static Transform Place(Transform parent, string name, Vector3 at, float scale, float yawDeg, bool grounded = true)
        {
            var prefab = Model(name);
            if (!prefab) return null;
            if (grounded) at.y = HavenIsle.HeightUnity(at.x, at.z) - 0.02f;
            var go = Object.Instantiate(prefab, at, Quaternion.Euler(0, yawDeg, 0), parent);
            go.name = name;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<Passable>().why = "ChatGPT fairy-tale dressing; walk through it";
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            return go.transform;
        }

        /// <summary>Make the materials whose name contains <paramref name="part"/> glow (URP Lit and glTFast's own shaders).</summary>
        public static void Glow(Transform root, string part, Color emission)
        {
            if (!root) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || m.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (!glowCache.TryGetValue(m, out var g))
                    {
                        g = new Material(m) { name = m.name + " (glowing)" };
                        g.EnableKeyword("_EMISSION");
                        g.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                        if (g.HasProperty("_EmissionColor")) g.SetColor("_EmissionColor", emission);
                        if (g.HasProperty("emissiveFactor")) g.SetColor("emissiveFactor", emission);
                        glowCache[m] = g;
                    }
                    mats[i] = g; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
        static readonly Dictionary<Material, Material> glowCache = new Dictionary<Material, Material>();

        public static void Make(Transform parent)
        {
            if (!Model("lantern-cap") && !Model("fairy") && !Model("bell-lily")) return;   // batch not in this project
            var root = Build.Group(parent, "ChatGPT art batch 2 (Art Nouveau)");
            var rnd = new System.Random(2002);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var sway = root.gameObject.AddComponent<NouveauSway>();
            var faeTrees = new List<Vector3>();
            int tree = 0;

            foreach (var (at, size, fae) in Flora.Anchors)
            {
                if (!fae) continue;
                bool ring = size < 2f;   // a mushroom ring rather than a fae tree
                if (!ring) faeTrees.Add(at);
                int caps = ring ? 0 : 2, lilies = ring ? 2 : 3;
                for (int i = 0; i < caps; i++)
                {
                    float a = R(0, 6.28f), d = R(2.6f, 4.4f);
                    var p = at + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                    if (HavenIsle.HeightUnity(p.x, p.z) < 0.3f) continue;
                    var c = Place(root, "lantern-cap", p, LanternCap * R(0.8f, 1.25f), R(0, 360));
                    Glow(c, "lamellae", new Color(1.6f, 0.95f, 0.45f));
                    Glow(c, "Peacock", new Color(0.02f, 0.08f, 0.1f));
                }
                for (int i = 0; i < lilies; i++)
                {
                    float a = R(0, 6.28f), d = ring ? R(0.9f, 1.6f) : R(1.6f, 3.6f);
                    var p = at + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                    if (HavenIsle.HeightUnity(p.x, p.z) < 0.3f) continue;
                    var l = Place(root, "bell-lily", p, BellLily * (ring ? R(0.55f, 0.8f) : R(0.85f, 1.3f)), R(0, 360));
                    if (l) { Glow(l, "Amber", new Color(0.5f, 0.3f, 0.08f)); sway.Add(l, R(0, 6.28f), R(2.5f, 5f)); }
                }
                if (!ring && (tree++ % 2 == 0))
                {
                    float a = R(0, 6.28f), d = R(4.5f, 6f);
                    var p = at + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                    if (HavenIsle.HeightUnity(p.x, p.z) > 0.3f)
                    {
                        var h = Place(root, "harp-root", p, HarpRoot * R(0.85f, 1.15f), a * Mathf.Rad2Deg + 90f);
                        Glow(h, "Amber", new Color(0.8f, 0.45f, 0.1f));
                    }
                }
            }

            // Mirror dew along the waterfall lagoon's banks (island file coordinates round (-37, -8)).
            for (int i = 0, placed = 0; i < 40 && placed < 7; i++)
            {
                float a = R(0, 6.28f), d = R(5f, 11f);
                float x = -37f + Mathf.Cos(a) * d, z = -8f + Mathf.Sin(a) * d, g = HavenIsle.Height(x, z);
                if (g < 0.35f || g > 3.5f) continue;
                var m = Place(root, "mirror-dew", Build.U(x, g, z), MirrorDew * R(0.8f, 1.2f), R(0, 360));
                Glow(m, "Glints", new Color(0.6f, 0.75f, 1f));
                placed++;
            }

            // Pilgrim beetles on the meadows and terraces.
            var beetles = new GameObject("Pilgrim beetles").AddComponent<PilgrimBeetles>();
            beetles.transform.SetParent(root, false);
            foreach (var (x, z) in new[] { (-48f, -35f), (-44f, -30f), (1f, -54f), (55f, -9f), (-40.5f, 22f), (33f, 18f) })
            {
                var b = Place(root, "pilgrim-beetle", Build.U(x, 0, z), Beetle * R(0.85f, 1.15f), R(0, 360));
                if (b) beetles.Add(b, Build.U(x, 0, z));
            }

            // Lead fairies: the Daylily, flitting between the fae trees.
            if (faeTrees.Count > 0 && Model("fairy"))
            {
                var flock = new GameObject("Lead fairies").AddComponent<LeadFairies>();
                flock.transform.SetParent(root, false);
                for (int i = 0; i < Mathf.Min(6, faeTrees.Count); i++)
                {
                    var home = faeTrees[(i * 7) % faeTrees.Count] + Vector3.up * 2.2f;
                    var f = Place(root, "fairy", home, Fairy, 0, false);
                    if (f) flock.Add(f, home, faeTrees);
                }
            }

            VesperBellFrame.Make(root);
        }
    }

    /// <summary>Nods the bell lilies in the breeze, all from one Update.</summary>
    public class NouveauSway : MonoBehaviour
    {
        readonly List<(Transform t, Quaternion rest, float ph, float amp)> items = new List<(Transform, Quaternion, float, float)>();
        public void Add(Transform t, float phase, float amp) => items.Add((t, t.localRotation, phase, amp));

        void Update()
        {
            var cam = Camera.main;
            Vector3 c = cam ? cam.transform.position : Vector3.zero;
            float time = Time.time;
            foreach (var (t, rest, ph, amp) in items)
            {
                if ((t.position - c).sqrMagnitude > 60f * 60f) continue;
                float w = Mathf.Sin(time * 1.3f + ph) * amp + Mathf.Sin(time * 2.9f + ph * 1.7f) * amp * 0.35f;
                t.localRotation = rest * Quaternion.Euler(w, 0, w * 0.4f);
            }
        }
    }

    /// <summary>
    /// The pilgrim beetles amble a few metres, stop to rest, turn and amble on, never far from home.
    /// They shy away from a running warlock. Static models, so they walk slowly and bob a little.
    /// </summary>
    public class PilgrimBeetles : MonoBehaviour
    {
        class B { public Transform t; public Vector3 home, target; public float rest, yaw, bob; }
        readonly List<B> list = new List<B>();
        System.Random rnd = new System.Random(5);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public void Add(Transform t, Vector3 home) => list.Add(new B { t = t, home = home, target = t.position, rest = R(0, 4), yaw = t.eulerAngles.y, bob = R(0, 6) });

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var w = WarlockController.Current;
            Vector3 player = w ? w.transform.position : new Vector3(0, -9999, 0);
            foreach (var b in list)
            {
                var p = b.t.position;
                if ((p - player).sqrMagnitude > 90f * 90f) continue;
                Vector3 away = p - player; away.y = 0;
                bool scared = away.magnitude < 4f;
                if (scared) { b.target = p + away.normalized * 5f; b.rest = 0; }
                if (b.rest > 0) { b.rest -= dt; continue; }
                Vector3 to = b.target - p; to.y = 0;
                if (to.magnitude < 0.3f)
                {
                    b.rest = R(2f, 7f);
                    float a = R(0, 6.28f), d = R(1f, 6f);
                    b.target = b.home + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                    continue;
                }
                float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                b.yaw = Mathf.MoveTowardsAngle(b.yaw, want, (scared ? 220f : 70f) * dt);
                float speed = Mathf.Abs(Mathf.DeltaAngle(b.yaw, want)) < 30f ? (scared ? 1.6f : 0.45f) : 0.05f;
                b.bob += dt * speed * 14f;
                p += Quaternion.Euler(0, b.yaw, 0) * Vector3.forward * speed * dt;
                p.y = HavenIsle.HeightUnity(p.x, p.z) + Mathf.Abs(Mathf.Sin(b.bob)) * 0.015f;
                if (HavenIsle.HeightUnity(p.x, p.z) < 0.2f) { b.target = b.home; continue; }   // never into the sea
                b.t.SetPositionAndRotation(p, Quaternion.Euler(0, b.yaw, Mathf.Sin(b.bob) * 1.5f));
            }
        }
    }

    /// <summary>
    /// The Daylily fairies: each drifts round a fae tree, now and then darts to another, and when the
    /// warlock stands still nearby she comes to hover in front of his face, then flits home.
    /// Her wings (Wings.L / Wings.R in the file) beat fast; a faint glowing trail follows her.
    /// </summary>
    public class LeadFairies : MonoBehaviour
    {
        class F
        {
            public Transform t, wl, wr; public Quaternion wlRest, wrRest;
            public Vector3 home, pos, vel; public float ph, curious, nextHop;
        }
        readonly List<F> list = new List<F>();
        List<Vector3> trees;
        Vector3 lastPlayer; float playerSpeed;

        public void Add(Transform t, Vector3 home, List<Vector3> faeTrees)
        {
            trees = faeTrees;
            var f = new F { t = t, home = home, pos = home, ph = list.Count * 1.7f, nextHop = 8f + list.Count * 3f };
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
            {
                if (c.name.StartsWith("Wings.L")) f.wl = c;
                else if (c.name.StartsWith("Wings.R")) f.wr = c;
            }
            if (f.wl) f.wlRest = f.wl.localRotation;
            if (f.wr) f.wrRest = f.wr.localRotation;
            var tr = t.gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.6f; tr.minVertexDistance = 0.05f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.05f), new Keyframe(1, 0f));
            tr.sharedMaterial = MagicFx.Glow;
            tr.colorGradient = Trail();
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            list.Add(f);
        }

        static Gradient Trail()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.6f), 0), new GradientColorKey(new Color(1f, 0.85f, 0.5f), 1) },
                      new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) });
            return g;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), time = Time.time;
            var w = WarlockController.Current;
            bool has = w != null;
            Vector3 player = has ? w.transform.position : Vector3.zero;
            Vector3 face = player + Vector3.up * 1.65f;
            if (has && dt > 0)
            {
                float sp = (player - lastPlayer).magnitude / dt;
                playerSpeed = Mathf.Lerp(playerSpeed, sp > 60f ? 0f : sp, 4f * dt);
                lastPlayer = player;
            }
            var cam = Camera.main;
            foreach (var f in list)
            {
                float ph = f.ph + time;
                // Drift round home; now and then hop to another fae tree.
                f.nextHop -= dt;
                if (f.nextHop <= 0 && trees != null && trees.Count > 1)
                {
                    f.nextHop = 18f + Mathf.Repeat(ph * 7.3f, 20f);
                    var next = trees[(int)Mathf.Repeat(ph * 13.1f, trees.Count)] + Vector3.up * 2.2f;
                    if ((next - f.home).magnitude < 120f) f.home = next;
                }
                var target = f.home + new Vector3(Mathf.Sin(ph * 0.7f) * 2.4f, Mathf.Sin(ph * 1.3f) * 0.6f, Mathf.Cos(ph * 0.55f) * 2.4f);
                float dp = has ? (f.pos - face).magnitude : 999f;
                bool calm = playerSpeed < 2f;
                if (has && dp < 9f && calm) f.curious = Mathf.Min(1f, f.curious + dt * 0.5f);
                else f.curious = Mathf.Max(0f, f.curious - dt * (playerSpeed > 7f ? 2f : 0.4f));
                if (f.curious > 0.2f && cam)
                {
                    // Hover just in front of his face, a little to the side, bobbing.
                    var fw = w.transform.forward; fw.y = 0; fw.Normalize();
                    var side = Vector3.Cross(Vector3.up, fw);
                    var spot = face + fw * 1.1f + side * Mathf.Sin(ph * 0.9f) * 0.5f + Vector3.up * Mathf.Sin(ph * 2.1f) * 0.12f;
                    target = Vector3.Lerp(target, spot, Mathf.Clamp01(f.curious * 1.5f));
                }
                if (has && dp < 5f && playerSpeed > 7f) target = f.pos + (f.pos - face).normalized * 4f + Vector3.up * 2.5f;   // startled
                f.vel += (target - f.pos) * 2.6f * dt;
                f.vel *= 1f - Mathf.Min(1f, 2.2f * dt);
                f.pos += f.vel * dt;
                float ground = HavenIsle.HeightUnity(f.pos.x, f.pos.z) + 0.4f;
                if (f.pos.y < ground) { f.pos.y = ground; f.vel.y = Mathf.Abs(f.vel.y); }
                // Face where she's going, or him when she's close and slow.
                Vector3 look = f.vel.sqrMagnitude > 0.2f ? f.vel : (has ? face - f.pos : Vector3.forward);
                look.y *= 0.3f;
                if (look.sqrMagnitude > 1e-4f)
                    f.t.rotation = Quaternion.Slerp(f.t.rotation, Quaternion.LookRotation(look.normalized) * Quaternion.Euler(Mathf.Clamp(f.vel.magnitude * 4f, 0, 35f), 0, 0), Mathf.Min(1, dt * 6));
                f.t.position = f.pos;
                // Wings: a fast beat, slower when she hovers.
                float beat = Mathf.Sin(time * (f.vel.magnitude > 1.5f ? 34f : 22f) + f.ph) * 38f;
                if (f.wl) f.wl.localRotation = f.wlRest * Quaternion.Euler(0, beat, 0);
                if (f.wr) f.wr.localRotation = f.wrRest * Quaternion.Euler(0, -beat, 0);
            }
        }
    }

    /// <summary>
    /// The vesper bell in a timber frame beside the longship jetty's ramp. E / X rings it: the bell swings
    /// on its top pivot and tolls, a bronze note with a long hum.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after WarlockController, which clears the prompt each frame
    public class VesperBellFrame : MonoBehaviour
    {
        Transform bell;
        float swing, swingVel, cooldown;
        AudioSource src;
        AudioClip toll;

        public static void Make(Transform parent)
        {
            if (!Longship.JettyReady || !Nouveau.Model("vesper-bell")) return;
            var at = Longship.OnJetty(Longship.JettyStart - 6f, 3.6f, 0f);
            at.y = HavenIsle.HeightUnity(at.x, at.z);
            if (at.y < 0.2f) return;
            var go = new GameObject("Vesper bell");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            // Face along the jetty.
            var along = Longship.OnJetty(Longship.JettyStart, 3.6f, 0f) - at; along.y = 0;
            if (along.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(along.normalized);
            go.AddComponent<VesperBellFrame>();
        }

        void Start()
        {
            var posts = new MeshBuilder();
            const float half = 0.75f, top = 2.6f;
            posts.Slab(-half - 0.09f, -half + 0.09f, -0.09f, 0.09f, -0.3f, top);
            posts.Slab(half - 0.09f, half + 0.09f, -0.09f, 0.09f, -0.3f, top);
            // Braces down to the ground.
            posts.Beam(new Vector3(-half, 0.9f, 0), new Vector3(-half - 0.55f, -0.2f, 0), 0.08f, 0.08f);
            posts.Beam(new Vector3(half, 0.9f, 0), new Vector3(half + 0.55f, -0.2f, 0), 0.08f, 0.08f);
            Build.Solid(transform, "Bell frame posts", posts, "darkwood");
            var beam = new MeshBuilder();
            beam.Slab(-half - 0.25f, half + 0.25f, -0.11f, 0.11f, top, top + 0.2f);
            beam.GableRoof(-half - 0.4f, half + 0.4f, -0.35f, 0.35f, top + 0.2f, 0.35f, 0.05f, true);
            Build.Soft(transform, "Bell frame beam", beam, "darkwood", "the beam is overhead");

            var pivot = new GameObject("Bell pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0, top - 0.02f, 0);
            bell = pivot;
            var b = Nouveau.Place(pivot, "vesper-bell", pivot.position, Nouveau.VesperBell, 0, false);
            if (b) { b.localPosition = Vector3.zero; b.localRotation = Quaternion.identity; }
            src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0.85f; src.minDistance = 4f; src.maxDistance = 120f; src.playOnAwake = false;
            toll = Toll(AudioSettings.outputSampleRate);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            cooldown -= dt;
            swingVel += (-swing * 9f - swingVel * 0.7f) * dt;
            swing += swingVel * dt;
            if (bell) bell.localRotation = Quaternion.Euler(swing, 0, 0);
            var w = WarlockController.Current;
            if (w && w.Riding == null && Vector3.Distance(w.transform.position, transform.position) < 3f)
            {
                PlaceHud.Prompt = "E / X: ring the vesper bell";
                if (WarlockInput.Interact && cooldown <= 0f) Ring();
            }
        }

        public void Ring()
        {
            cooldown = 0.8f;
            swingVel += 70f;
            if (toll) src.PlayOneShot(toll);
        }

        /// <summary>A bronze bell: inharmonic partials (hum, prime, tierce, quint, nominal...) with long decays.</summary>
        static AudioClip Toll(int sr)
        {
            int n = sr * 6;
            var d = new float[n];
            var parts = new[] { (0.5, 0.5, 5.5), (1.0, 0.8, 3.2), (1.19, 0.45, 2.6), (1.5, 0.3, 2.2), (2.0, 0.55, 1.9), (2.51, 0.25, 1.4), (2.66, 0.2, 1.2), (3.01, 0.18, 0.9), (4.1, 0.12, 0.6) };
            const double f0 = 392.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr, s = 0;
                foreach (var (ratio, amp, decay) in parts)
                    s += System.Math.Sin(2 * System.Math.PI * f0 * ratio * t + ratio) * amp * System.Math.Exp(-t / decay);
                double strike = System.Math.Exp(-t * 60) * 0.6;
                d[i] = (float)(s * 0.22 * (1 - System.Math.Exp(-t * 900)) + strike * System.Math.Sin(2 * System.Math.PI * 2200 * t) * 0.15);
            }
            var clip = AudioClip.Create("Vesper bell", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
