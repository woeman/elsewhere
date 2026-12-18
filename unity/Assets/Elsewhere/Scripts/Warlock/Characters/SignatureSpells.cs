using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The playable warlocks' signature spells (right click / RB), launched at the Cast clip's release
    /// frame from the same koi or lance the clip has just grown, so the hand-over can't be seen.
    /// </summary>
    public static class SignatureSpells
    {
        public const float Cooldown = 0.9f;

        public static void Release(GltfWarlock w, Vector3 aim)
        {
            Vector3 from = w.SpellHead();
            // Never start inside him or the ground: if the clip's koi/planet is low, behind or far off,
            // start just in front of his chest instead.
            var body = w.transform.position;
            Vector3 safe = body + Vector3.up * 1.5f + new Vector3(aim.x, 0f, aim.z).normalized * 0.9f;
            Vector3 rel = from - body;
            if (rel.y < 0.9f || rel.magnitude > 3f || Vector3.Dot(new Vector3(rel.x, 0f, rel.z), aim) < -0.2f) from = safe;
            PracticeRange.SpellCast(w.transform.position);
            if (w.Kind == WarlockKind.Commuter) EarlGreyKoi.Launch(from, aim, w);
            else MotionCarried.Launch(from, aim, w);
        }

        /// <summary>Builds the projectile's look from the baked Cast pieces (the head stays still, the rest
        /// swirls round it), or from simple shapes if the pieces aren't there.</summary>
        public static Transform Body(Transform parent, GltfWarlock w, string fallbackMat, out Transform swirl)
        {
            var look = new GameObject("Look").transform;
            look.SetParent(parent, false);
            swirl = new GameObject("Swirl").transform;
            swirl.SetParent(look, false);
            Transform head = null;
            var pieces = w ? w.SpellPieces : null;
            if (pieces != null && pieces.Pieces.Count > 0)
            {
                foreach (var p in pieces.Pieces)
                {
                    var go = new GameObject(p.name);
                    go.layer = 2;
                    go.transform.SetParent(p.head ? look : swirl, false);
                    go.transform.localPosition = p.offset;
                    go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = p.mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (p.head) head = go.transform;
                }
            }
            if (!head)
            {
                var mb = new MeshBuilder();
                mb.Sphere(Vector3.zero, new Vector3(0.14f, 0.16f, 0.36f), 12, 8);
                mb.Cone(new Vector3(0f, 0f, -0.34f), 0.12f, -0.22f, 6);
                var go = Build.Piece(look, "Head", mb, fallbackMat, parent.position, parent.rotation, "a spell");
                if (go) { go.layer = 2; head = go.transform; }
                var ring = new MeshBuilder();
                ring.Torus(Vector3.zero, 0.42f, 0.04f, 18, 4);
                var rg = Build.Piece(swirl, "Ring", ring, fallbackMat == "koigold" ? "teawater" : "starlight", parent.position, parent.rotation * Quaternion.Euler(90f, 0f, 0f), "a spell");
                if (rg) rg.layer = 2;
            }
            return head;
        }

        /// <summary>Moves a projectile one step; true (with the hit) when it strikes something solid or water.</summary>
        public static bool Step(Transform t, Vector3 dir, float speed, float radius, out Vector3 point, out Vector3 normal, out bool water)
        {
            float step = speed * Time.deltaTime;
            water = false;
            var me = WarlockController.Current ? WarlockController.Current.transform : null;
            var hits = Physics.SphereCastAll(t.position, radius, dir, step, ~(1 << 2), QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; int bi = -1;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                // Skip the caster (and anything he carries), and overlaps at the very start of the sweep
                // (distance 0, no real contact point) which would burst the spell in his hands.
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                if (me && h.collider.transform.IsChildOf(me)) continue;
                if (h.distance < best) { best = h.distance; bi = i; }
            }
            if (bi >= 0)
            {
                point = hits[bi].point; normal = hits[bi].normal;
                return true;
            }
            Vector3 next = t.position + dir * step;
            if (next.y < HavenIsle.SeaLevel + 0.1f && HavenIsle.HeightUnity(next.x, next.z) < HavenIsle.SeaLevel)
            {
                point = new Vector3(next.x, HavenIsle.SeaLevel, next.z); normal = Vector3.up; water = true;
                return true;
            }
            t.position = next;
            point = normal = Vector3.zero;
            return false;
        }
    }

    /// <summary>
    /// THE COMMUTER: Earl Grey Catastrophe. An enormous golden koi in a spiral of turquoise tea-water
    /// swims out of his cup, grows as it goes, wriggles through the air, and bursts on whatever it hits
    /// in a wholly unnecessary splash of water, steam, tea leaves and gold.
    /// </summary>
    public class EarlGreyKoi : MonoBehaviour
    {
        Vector3 dir;
        Transform look, head, swirl, fish;
        ParticleSystem drips, sparkle, steam;
        Light glow;
        float t, life = 3.2f;
        const float Speed = 26f, Grow = 6f;

        public static void Launch(Vector3 from, Vector3 aim, GltfWarlock w)
        {
            var go = new GameObject("Earl Grey Catastrophe");
            go.layer = 2;
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(aim);
            var k = go.AddComponent<EarlGreyKoi>();
            k.dir = aim.normalized;
            k.head = SignatureSpells.Body(go.transform, w, "koigold", out k.swirl);
            k.look = go.transform.Find("Look");
            k.look.localScale = Vector3.one * 0.6f;   // the size the clip's koi is at the release frame
            k.fish = Fish(k.look, go.transform);
            k.swirl.localScale = Vector3.one * 0.8f;   // the water ribbons frame the fish rather than hide it
            k.glow = go.AddComponent<Light>();
            k.glow.type = LightType.Point; k.glow.color = new Color(1f, 0.8f, 0.45f); k.glow.range = 9f; k.glow.intensity = 3f;
            k.drips = MagicFx.Trail(go.transform, new Color(0.3f, 0.95f, 0.95f, 0.8f), new Color(0.1f, 0.6f, 0.8f, 0.6f), 3f, 0.3f, 0.9f, 1.2f, false, 1.2f);
            k.sparkle = MagicFx.Trail(go.transform, new Color(3f, 2.2f, 0.6f), new Color(0.8f, 3f, 3f), 3f, 0.14f, 0.6f, -0.1f, true, 1.1f);
            k.steam = MagicFx.Trail(go.transform, new Color(1f, 1f, 1f, 0.25f), new Color(0.85f, 0.95f, 1f, 0.15f), 0.8f, 1.0f, 0.9f, -0.15f, false, 0.8f);
            MagicFx.Emit(from, new MagicFx.Burst
            {
                count = 40, speed = 6f, speedJitter = 3f, size = 0.25f, life = 0.7f, gravity = 1.2f, dir = aim, spread = 35f,
                a = new Color(0.3f, 0.95f, 0.95f, 0.8f), b = new Color(1f, 0.85f, 0.3f, 0.8f)
            });
            Sfx.Play("whoosh", from, 0.7f, 0.9f);
        }

        /// <summary>A solid koi inside the water ribbons, so it reads as a fish and not just a swirl:
        /// a fat orange body, pale flowing fins and tail, little black eyes. Nose along +Z.</summary>
        static Transform Fish(Transform look, Transform at)
        {
            var root = new GameObject("Koi").transform;
            root.SetParent(look, false);
            root.localScale = Vector3.one * 1.45f;
            root.gameObject.layer = 2;
            var body = new MeshBuilder();
            body.Sphere(new Vector3(0f, 0f, 0.05f), new Vector3(0.13f, 0.15f, 0.36f), 12, 8);
            body.Sphere(new Vector3(0f, 0.01f, -0.26f), new Vector3(0.08f, 0.10f, 0.2f), 10, 6);
            var fins = new MeshBuilder();
            fins.Sphere(new Vector3(0f, 0.13f, -0.6f), new Vector3(0.02f, 0.2f, 0.2f), 8, 5);    // a big fan tail, two flowing lobes
            fins.Sphere(new Vector3(0f, -0.13f, -0.6f), new Vector3(0.02f, 0.2f, 0.2f), 8, 5);
            fins.Cylinder(new Vector3(0.06f, -0.06f, 0.4f), 0.012f, 0.16f, 4);                    // barbels
            fins.Cylinder(new Vector3(-0.06f, -0.06f, 0.4f), 0.012f, 0.16f, 4);
            fins.Sphere(new Vector3(0f, 0.16f, -0.02f), new Vector3(0.015f, 0.08f, 0.2f), 8, 5);     // dorsal fin
            fins.Sphere(new Vector3(0.15f, -0.1f, 0.14f), new Vector3(0.1f, 0.015f, 0.08f), 8, 4);    // pectoral fins
            fins.Sphere(new Vector3(-0.15f, -0.1f, 0.14f), new Vector3(0.1f, 0.015f, 0.08f), 8, 4);
            var eyes = new MeshBuilder();
            eyes.Sphere(new Vector3(0.09f, 0.05f, 0.3f), 0.028f, 6, 4);
            eyes.Sphere(new Vector3(-0.09f, 0.05f, 0.3f), 0.028f, 6, 4);
            foreach (var (mb, mat, name) in new[] { (body, "koiscale", "Koi body"), (fins, "koifin", "Koi fins"), (eyes, "iron", "Koi eyes") })
            {
                var go = Build.Piece(root, name, mb, mat, at.position, at.rotation, "a spell");
                if (!go) continue;
                go.layer = 2;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                var r = go.GetComponent<Renderer>();
                if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (fish) fish.localRotation = Quaternion.Euler(Mathf.Sin(t * 5f) * 6f, Mathf.Sin(t * 16f) * 18f, Mathf.Sin(t * 8f) * 8f);
            // Grows to enormous in its first third of a second, then swims: a wiggle and a bob.
            float g = Mathf.Lerp(0.6f, Grow, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f));
            look.localScale = Vector3.one * g;
            if (head) head.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 16f) * 14f, Mathf.Sin(t * 8f) * 6f);
            swirl.localRotation = Quaternion.Euler(0f, 0f, t * 540f);
            look.localPosition = new Vector3(0f, Mathf.Sin(t * 6f) * 0.15f, 0f);

            if (SignatureSpells.Step(transform, dir, Speed, 0.3f + g * 0.05f, out var p, out var n, out bool water))
            { Burst(p, n, water); return; }
            life -= dt;
            if (life <= 0f) Burst(transform.position, Vector3.up, false);
        }

        void Burst(Vector3 p, Vector3 n, bool water)
        {
            MagicFx.Detach(drips, 1.2f); MagicFx.Detach(sparkle, 1f); MagicFx.Detach(steam, 1.5f);
            Splash(p, n, water);
            Destroy(gameObject);
        }

        /// <summary>The unnecessarily dramatic splash.</summary>
        public static void Splash(Vector3 p, Vector3 n, bool water)
        {
            Vector3 up = Vector3.Lerp(n, Vector3.up, 0.5f).normalized;
            MagicFx.Emit(p, new MagicFx.Burst   // a crown of tea-water
            {
                count = 180, speed = 13f, speedJitter = 6f, size = 0.4f, life = 1.6f, gravity = 1.6f, dir = up, spread = 55f, radius = 0.6f,
                a = new Color(0.35f, 0.95f, 0.95f, 0.85f), b = new Color(0.12f, 0.55f, 0.75f, 0.7f)
            });
            MagicFx.Emit(p + up * 0.5f, new MagicFx.Burst   // steam
            {
                count = 50, speed = 4f, speedJitter = 2f, size = 3.2f, life = 2.2f, gravity = -0.12f, drag = 1.5f, radius = 1.2f,
                a = new Color(1f, 1f, 1f, 0.45f), b = new Color(0.8f, 0.95f, 1f, 0.3f)
            });
            MagicFx.Emit(p, new MagicFx.Burst   // gold and turquoise magic
            {
                count = 140, speed = 10f, speedJitter = 5f, size = 0.22f, life = 1.2f, gravity = 0.25f, drag = 1.2f, glow = true, radius = 0.5f,
                a = new Color(3.2f, 2.3f, 0.6f), b = new Color(0.6f, 3f, 3f)
            });
            MagicFx.Emit(p, new MagicFx.Burst   // tea leaves
            {
                count = 40, speed = 7f, speedJitter = 3f, size = 0.22f, life = 2.4f, gravity = 0.35f, drag = 1.8f, spin = 540f, radius = 0.5f,
                a = new Color(0.25f, 0.16f, 0.06f, 1f), b = new Color(0.4f, 0.3f, 0.1f, 1f)
            });
            MagicFx.Ring(p + n * 0.08f, Quaternion.FromToRotation(Vector3.up, n), "teawater", 0.5f, 9f, 0.7f, 0.08f);
            MagicFx.Ring(p + n * 0.12f, Quaternion.FromToRotation(Vector3.up, n), "koigold", 0.3f, 5.5f, 0.5f, 0.05f);
            MagicFx.Flash(p + n, new Color(0.45f, 1f, 0.95f), 26f, 9f, 0.6f);
            MagicFx.Shake(0.55f);
            Sfx.Play("splash", p, 1f);
            if (water) FarmReactions.WaterBurst(p, 1.2f);
            FarmReactions.Impact(p, 9f, 1f, FarmReactions.Kind.Water);
            Push(p, 9f, 13f);
            PracticeRange.AreaStruck(p, 4.5f, "Drenched in Earl Grey");
        }

        static void Push(Vector3 p, float radius, float speed)
        {
            foreach (var c in Physics.OverlapSphere(p, radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (!rb || rb.isKinematic) continue;
                rb.WakeUp();
                rb.AddExplosionForce(speed, p, radius, 1.6f, ForceMode.VelocityChange);
                rb.AddTorque(Random.onUnitSphere * 8f, ForceMode.VelocityChange);
            }
        }
    }

    /// <summary>
    /// THE COMMITTEE: Motion Carried. The top gnome charges the ringed planet into a purple-and-gold
    /// stellar lance and throws it. Where it lands it opens a gravity well that hauls loose things in
    /// for a long, worrying moment, then flings them all violently out again.
    /// </summary>
    public class MotionCarried : MonoBehaviour
    {
        Vector3 dir;
        Transform look, swirl;
        ParticleSystem stars, dust;
        float t, life = 3f;
        const float Speed = 38f;

        public static void Launch(Vector3 from, Vector3 aim, GltfWarlock w)
        {
            var go = new GameObject("Motion Carried");
            go.layer = 2;
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(aim);
            var m = go.AddComponent<MotionCarried>();
            m.dir = aim.normalized;
            SignatureSpells.Body(go.transform, w, "nova", out m.swirl);
            m.look = go.transform.Find("Look");
            m.look.localScale = Vector3.one * 0.9f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.75f, 0.45f, 1f); l.range = 10f; l.intensity = 3.5f;
            m.stars = MagicFx.Trail(go.transform, new Color(3f, 2.4f, 0.9f), new Color(2.2f, 0.9f, 3.6f), 9f, 0.22f, 0.9f, 0f, true, 0.5f);
            m.dust = MagicFx.Trail(go.transform, new Color(0.45f, 0.2f, 0.7f, 0.4f), new Color(0.15f, 0.08f, 0.3f, 0.3f), 2f, 1.4f, 1.2f, 0f, false, 0.3f);
            MagicFx.Emit(from, new MagicFx.Burst
            {
                count = 50, speed = 7f, speedJitter = 3f, size = 0.2f, life = 0.6f, dir = aim, spread = 30f, glow = true,
                a = new Color(3f, 2.4f, 0.9f), b = new Color(2.2f, 0.9f, 3.6f)
            });
            Sfx.Play("lance", from, 0.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            look.localScale = Vector3.one * Mathf.Lerp(0.9f, 3.2f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 3f));
            swirl.localRotation = Quaternion.Euler(0f, 0f, -t * 720f);
            if (SignatureSpells.Step(transform, dir, Speed, 0.35f, out var p, out var n, out bool water)) { Land(p, n, water); return; }
            life -= dt;
            if (life <= 0f) Land(transform.position, Vector3.up, false);
        }

        void Land(Vector3 p, Vector3 n, bool water)
        {
            MagicFx.Detach(stars, 1f); MagicFx.Detach(dust, 1.3f);
            GravityWell.Open(p + n * 1.2f, water);
            Destroy(gameObject);
        }
    }

    /// <summary>The well itself: pull everything loose inward, then throw it all out.</summary>
    public class GravityWell : MonoBehaviour
    {
        public const float Radius = 14f, PullTime = 0.75f;
        float t;
        bool blown, water;
        Transform core, shell;

        public static void Open(Vector3 at, bool water)
        {
            var go = new GameObject("Gravity well");
            go.layer = 2;
            go.transform.position = at;
            var g = go.AddComponent<GravityWell>();
            g.water = water;
            var mb = new MeshBuilder(); mb.Sphere(Vector3.zero, 1f, 16, 10);
            var c = Build.Piece(go.transform, "Core", mb, "voidwell", at, Quaternion.identity, "a spell");
            var s = Build.Piece(go.transform, "Shell", mb, "nova", at, Quaternion.identity, "a spell");
            if (c) { c.layer = 2; g.core = c.transform; g.core.localScale = Vector3.zero; }
            if (s) { s.layer = 2; g.shell = s.transform; g.shell.localScale = Vector3.zero; }
            MagicFx.Emit(at, new MagicFx.Burst   // stars spiralling in
            {
                count = 160, speed = -11f, speedJitter = 3f, size = 0.25f, life = PullTime, radius = 9f, glow = true,
                a = new Color(3f, 2.4f, 0.9f), b = new Color(2.2f, 0.9f, 3.6f)
            });
            MagicFx.Emit(at, new MagicFx.Burst   // dust and chaff drawn in
            {
                count = 60, speed = -8f, speedJitter = 2f, size = 1.4f, life = PullTime, radius = 8f,
                a = new Color(0.4f, 0.25f, 0.55f, 0.4f), b = new Color(0.7f, 0.6f, 0.4f, 0.35f)
            });
            MagicFx.Flash(at, new Color(0.7f, 0.4f, 1f), 18f, 4f, PullTime);
            Sfx.Play("implode", at, 1f);
            MagicFx.Shake(0.2f);
        }

        void Update()
        {
            t += Time.deltaTime;
            if (!blown)
            {
                float k = Mathf.Clamp01(t / PullTime);
                if (core) core.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.6f, k);
                if (shell) shell.localScale = Vector3.one * (Mathf.Lerp(0.3f, 2.4f, k) + Mathf.Sin(t * 40f) * 0.08f);
                FarmReactions.Pull(transform.position, Radius, Time.deltaTime);
                if (t >= PullTime) Blow();
            }
            else
            {
                float k = Mathf.Clamp01((t - PullTime) / 0.3f);
                if (core) core.localScale = Vector3.one * Mathf.Lerp(1.6f, 0f, k);
                if (shell) shell.localScale = Vector3.one * Mathf.Lerp(2.4f, 7f, k);
                if (k >= 1f) Destroy(gameObject);
            }
        }

        void FixedUpdate()
        {
            if (blown) return;
            foreach (var c in Physics.OverlapSphere(transform.position, Radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (!rb || rb.isKinematic) continue;
                rb.WakeUp();
                Vector3 to = transform.position - rb.worldCenterOfMass;
                float d = Mathf.Max(0.5f, to.magnitude);
                // Hauled in and lifted, with a little sideways swirl so they orbit as they come.
                rb.AddForce(to / d * 38f + Vector3.up * 9f + Vector3.Cross(Vector3.up, to / d) * 10f, ForceMode.Acceleration);
                rb.AddTorque(Random.onUnitSphere * 2f, ForceMode.Acceleration);
            }
        }

        void Blow()
        {
            blown = true;
            Vector3 p = transform.position;
            foreach (var c in Physics.OverlapSphere(p, Radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (!rb || rb.isKinematic) continue;
                rb.AddExplosionForce(30f, p, Radius, 2.2f, ForceMode.VelocityChange);
                rb.AddTorque(Random.onUnitSphere * 14f, ForceMode.VelocityChange);
            }
            MagicFx.Emit(p, new MagicFx.Burst   // the nova
            {
                count = 220, speed = 18f, speedJitter = 8f, size = 0.3f, life = 1.3f, drag = 1.4f, glow = true, radius = 0.8f,
                a = new Color(3.2f, 2.5f, 1f), b = new Color(2.4f, 1f, 4f)
            });
            MagicFx.Emit(p, new MagicFx.Burst   // the shockwave's dust
            {
                count = 70, speed = 9f, speedJitter = 3f, size = 3f, life = 1.8f, drag = 2f, gravity = -0.05f, radius = 1.5f,
                a = new Color(0.55f, 0.4f, 0.7f, 0.45f), b = new Color(0.85f, 0.75f, 0.55f, 0.35f)
            });
            MagicFx.Ring(p, Quaternion.identity, "starlight", 1f, 16f, 0.7f, 0.07f);
            MagicFx.Ring(p, Quaternion.Euler(70f, 30f, 0f), "nova", 0.8f, 11f, 0.6f, 0.05f);
            MagicFx.Ring(p, Quaternion.Euler(-50f, 110f, 0f), "nova", 0.6f, 9f, 0.55f, 0.05f);
            MagicFx.Flash(p, new Color(0.85f, 0.6f, 1f), 34f, 12f, 0.7f);
            MagicFx.Shake(1f);
            Sfx.Play("boom", p, 1f);
            if (water) FarmReactions.WaterBurst(p, 1.4f);
            FarmReactions.Impact(p, Radius, 1.4f, FarmReactions.Kind.Gravity);
            PracticeRange.AreaStruck(p, 6f, "Motion carried");
        }
    }
}
