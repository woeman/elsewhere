using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The farm sandbox: harmless, temporary reactions to the warlocks' spells. Chickens scatter, cows
    /// startle, wheat and grass throw up chaff, loose things fly, water leaps. Nothing is destroyed:
    /// creatures calm down and wander back, and every loose thing drifts home on its own after a while.
    /// </summary>
    public static class FarmReactions
    {
        public enum Kind { Fire, Water, Gravity }

        // Island-file rectangles of the crop fields (see IslandBuilder.Fields).
        static readonly Rect Wheat = new Rect(-66.5f, 10f, 52f, 44f), Corn = new Rect(8f, 10f, 50f, 40f);

        /// <summary>A blast at <paramref name="p"/>: scare the animals, stir the crops, ripple the water.</summary>
        public static void Impact(Vector3 p, float radius, float strength, Kind kind)
        {
            float scare = radius * 1.8f;
            foreach (var c in CowWander.All) if (c && (c.transform.position - p).sqrMagnitude < scare * scare) c.Startle(p, strength);
            foreach (var h in GuardChicken.All) if (h && (h.transform.position - p).sqrMagnitude < scare * scare) h.Startle(p, strength);
            foreach (var h in FarmHen.All) if (h && (h.transform.position - p).sqrMagnitude < scare * scare * 1.5f) h.Startle(p, strength);

            float ground = HavenIsle.HeightUnity(p.x, p.z);
            bool near = p.y - ground < 3f;
            Vector2 isl = new Vector2(p.x, -p.z);
            if (near && (Wheat.Contains(isl) || Corn.Contains(isl)))
            {
                bool wheat = Wheat.Contains(isl);
                Color a = wheat ? new Color(0.95f, 0.8f, 0.4f) : new Color(0.5f, 0.68f, 0.25f), b = wheat ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.85f, 0.75f, 0.35f);
                MagicFx.Emit(new Vector3(p.x, ground + 0.6f, p.z), new MagicFx.Burst
                {
                    count = Mathf.RoundToInt(120 * strength), speed = 9f * strength, speedJitter = 4f, size = 0.28f, life = 3f,
                    gravity = 0.18f, drag = 1.6f, spin = 720f, radius = radius * 0.35f, a = a, b = b
                });
                MagicFx.Ring(new Vector3(p.x, ground + 0.9f, p.z), Quaternion.identity, "wheat", 0.5f, radius * 1.1f, 0.6f, 0.12f);
            }
            else if (near && ground > HavenIsle.SeaLevel + 0.3f)
            {
                // Grass and clover clippings.
                MagicFx.Emit(new Vector3(p.x, ground + 0.2f, p.z), new MagicFx.Burst
                {
                    count = Mathf.RoundToInt(70 * strength), speed = 6f * strength, speedJitter = 3f, size = 0.18f, life = 2.2f,
                    gravity = 0.3f, drag = 1.5f, spin = 600f, radius = radius * 0.25f,
                    a = new Color(0.35f, 0.62f, 0.22f), b = new Color(0.55f, 0.75f, 0.3f)
                });
            }
            if (ground < HavenIsle.SeaLevel + 0.5f && p.y < HavenIsle.SeaLevel + 4f) WaterBurst(new Vector3(p.x, HavenIsle.SeaLevel, p.z), strength);
            foreach (var r in AngryRooster.All) if (r && (r.transform.position - p).sqrMagnitude < scare * scare * 2f) r.Enrage();
        }

        /// <summary>The sea or lagoon answering a spell: a geyser and ripples spreading out.</summary>
        public static void WaterBurst(Vector3 p, float strength)
        {
            p.y = HavenIsle.SeaLevel + 0.05f;
            MagicFx.Emit(p, new MagicFx.Burst
            {
                count = Mathf.RoundToInt(160 * strength), speed = 16f * strength, speedJitter = 5f, size = 0.5f, life = 2f, gravity = 1.4f,
                dir = Vector3.up, spread = 18f, radius = 1f,
                a = new Color(0.75f, 0.95f, 1f, 0.85f), b = new Color(0.3f, 0.7f, 0.85f, 0.7f)
            });
            for (int i = 0; i < 4; i++) MagicFx.Ring(p + Vector3.up * 0.02f * i, Quaternion.identity, "foam", 0.5f + i * 0.4f, 6f + i * 4f, 1.2f + i * 0.35f, 0.06f);
            Sfx.Play("splash", p, 0.7f, 0.8f);
        }

        /// <summary>While a gravity well is open, animals nearby are dragged towards it, scrabbling.</summary>
        public static void Pull(Vector3 p, float radius, float dt)
        {
            foreach (var c in CowWander.All) if (c) c.Drag(p, radius, dt);
            foreach (var h in FarmHen.All) if (h) h.Drag(p, radius, dt);
        }
    }

    /// <summary>A loose farm thing (bale, barrel, bucket, pumpkin, crate, churn) that physics can fling.
    /// When it's been knocked away and has lain still for a while, it vanishes in a puff and reappears
    /// where it started, so the farm never stays wrecked.</summary>
    public class LooseProp : MonoBehaviour
    {
        public static readonly List<LooseProp> All = new List<LooseProp>();
        Vector3 home; Quaternion homeRot;
        Rigidbody rb;
        float still;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            rb = GetComponent<Rigidbody>();
            home = transform.position; homeRot = transform.rotation;
        }

        void Update()
        {
            if (!rb) return;
            bool away = (transform.position - home).sqrMagnitude > 1.5f || Quaternion.Angle(transform.rotation, homeRot) > 50f;
            bool lost = transform.position.y < HavenIsle.SeaLevel - 6f || transform.position.y < -40f;
            still = away && rb.linearVelocity.sqrMagnitude < 0.05f ? still + Time.deltaTime : 0f;
            if (still > 9f || lost) GoHome();
        }

        void GoHome()
        {
            MagicFx.Emit(transform.position, new MagicFx.Burst { count = 14, speed = 1.5f, size = 0.8f, life = 0.7f, drag = 2f, a = new Color(1f, 1f, 1f, 0.4f), b = new Color(0.9f, 0.85f, 1f, 0.3f), radius = 0.3f });
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(home + Vector3.up * 0.4f, homeRot);
            rb.position = home + Vector3.up * 0.4f; rb.rotation = homeRot;
            MagicFx.Emit(home + Vector3.up * 0.5f, new MagicFx.Burst { count = 14, speed = 1.5f, size = 0.8f, life = 0.7f, drag = 2f, a = new Color(1f, 1f, 1f, 0.4f), b = new Color(0.9f, 0.85f, 1f, 0.3f), radius = 0.3f });
            still = 0f;
        }

        /// <summary>Scatters loose things round the farmyard and the front lane (island coordinates).</summary>
        public static void Make(Transform parent)
        {
            var root = Build.Group(parent, "Loose farm things");
            var rng = new System.Random(2026);
            // Clusters: the front lane by the start, the yard by the rooster, the edge of the wheat, the cow field gate.
            var spots = new[] { new Vector2(-6f, 9f), new Vector2(-15f, 12f), new Vector2(1f, 16f), new Vector2(-19f, 22f), new Vector2(-2f, 28f), new Vector2(-12f, 18f) };
            int made = 0;
            foreach (var s in spots)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = s.x + (float)(rng.NextDouble() * 2 - 1) * 3.5f, z = s.y + (float)(rng.NextDouble() * 2 - 1) * 3.5f;
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(-10.55f, 5.8f)) < 3f) continue;   // keep the start clear
                    float g = HavenIsle.Height(x, z);
                    if (g < HavenIsle.SeaLevel + 0.6f) continue;
                    One(root, (made + i) % 6, Build.U(x, g + 0.6f, z), (float)rng.NextDouble() * 360f);
                    made++;
                }
            }
        }

        static void One(Transform parent, int kind, Vector3 at, float yaw)
        {
            var mb = new MeshBuilder();
            string mat, name; float mass;
            switch (kind)
            {
                case 0: name = "Hay bale"; mat = "wheat"; mass = 25f; mb.Slab(-0.55f, 0.55f, -0.35f, 0.35f, -0.3f, 0.3f); break;
                case 1: name = "Barrel"; mat = "wood"; mass = 18f; mb.Tapered(new Vector3(0, -0.45f, 0), 0.32f, 0.36f, 0.45f, 10); mb.Tapered(Vector3.zero, 0.36f, 0.32f, 0.45f, 10); break;
                case 2: name = "Pumpkin"; mat = "pumpkin"; mass = 6f; mb.Sphere(Vector3.zero, new Vector3(0.38f, 0.3f, 0.38f), 12, 7); mb.Cylinder(new Vector3(0, 0.26f, 0), 0.04f, 0.14f, 5); break;
                case 3: name = "Bucket"; mat = "iron"; mass = 2f; mb.Tapered(new Vector3(0, -0.2f, 0), 0.15f, 0.2f, 0.4f, 10); break;
                case 4: name = "Crate"; mat = "darkwood"; mass = 12f; mb.Slab(-0.35f, 0.35f, -0.35f, 0.35f, -0.35f, 0.35f); break;
                default: name = "Milk churn"; mat = "trim"; mass = 9f; mb.Tapered(new Vector3(0, -0.4f, 0), 0.22f, 0.18f, 0.55f, 10); mb.Cylinder(new Vector3(0, 0.15f, 0), 0.1f, 0.2f, 8); break;
            }
            var piece = Build.Piece(parent, name, mb, mat, at, Quaternion.Euler(0f, yaw, 0f), "a loose farm thing; its own primitive collider");
            if (!piece) return;
            Object.Destroy(piece.GetComponent<Passable>());
            switch (kind)
            {
                case 0: case 4: piece.AddComponent<BoxCollider>(); break;
                case 2: piece.AddComponent<SphereCollider>(); break;
                default: var cap = piece.AddComponent<CapsuleCollider>(); cap.radius = kind == 3 ? 0.2f : 0.34f; cap.height = kind == 3 ? 0.4f : 0.95f; break;
            }
            var rb = piece.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            piece.AddComponent<LooseProp>();
        }
    }

    /// <summary>A farmyard hen: pecks, potters about near home, and scatters in a flap of feathers
    /// when the warlock barrels past or a spell goes off. Then she comes back.</summary>
    public class FarmHen : MonoBehaviour
    {
        public static readonly List<FarmHen> All = new List<FarmHen>();
        public Transform body, head, wingL, wingR;
        Vector3 home, target, fleeDir;
        float wait, flee, hopV, hop, clock, peck;
        System.Random rng;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            home = transform.position;
            rng = new System.Random(Mathf.RoundToInt(transform.position.x * 73f + transform.position.z * 191f));
            Pick();
        }

        void Pick()
        {
            target = home + new Vector3((float)rng.NextDouble() * 8f - 4f, 0f, (float)rng.NextDouble() * 8f - 4f);
            wait = 1f + (float)rng.NextDouble() * 4f;
        }

        public void Startle(Vector3 from, float strength)
        {
            Vector3 d = transform.position - from; d.y = 0f;
            fleeDir = d.sqrMagnitude > 0.01f ? d.normalized : Random.insideUnitSphere.normalized;
            fleeDir = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * fleeDir;
            flee = 1.6f + strength * 1.4f;
            hopV = 4f + strength * 2.5f;
            if (Random.value < 0.6f) Sfx.Play("cluck", transform.position, 0.6f, Random.Range(0.9f, 1.3f));
            MagicFx.Emit(transform.position + Vector3.up * 0.4f, new MagicFx.Burst
            {
                count = 8, speed = 2f, speedJitter = 1f, size = 0.08f, life = 1.2f, gravity = 0.15f, drag = 2f, spin = 400f, radius = 0.15f,
                a = new Color(0.95f, 0.9f, 0.8f), b = new Color(0.75f, 0.45f, 0.2f)
            });
        }

        public void Drag(Vector3 p, float radius, float dt)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.magnitude > radius || d.magnitude < 1.5f) return;
            transform.position += d.normalized * 3f * dt;
            flee = Mathf.Max(flee, 0.3f); fleeDir = -d.normalized;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            // The warlock running past is enough to cause a scene.
            var w = WarlockController.Current;
            if (w && flee <= 0f)
            {
                Vector3 to = transform.position - w.transform.position; to.y = 0f;
                if (to.magnitude < 2.6f && w.Speed > 4f) Startle(w.transform.position, 0.5f);
            }

            Vector3 p = transform.position;
            bool moving = false;
            float speed = 0f;
            Vector3 dir = Vector3.zero;
            if (flee > 0f) { flee -= dt; dir = fleeDir; speed = 6.5f; moving = true; }
            else if (wait > 0f) { wait -= dt; peck += dt; }
            else
            {
                Vector3 to = target - p; to.y = 0f;
                if (to.magnitude < 0.3f) Pick();
                else { dir = to.normalized; speed = 1.1f; moving = true; }
                // Wandered too far (or was flung)? Head home.
                if ((p - home).sqrMagnitude > 200f) target = home;
            }
            if (moving)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * dt);
                p += dir * speed * dt;
            }
            hopV -= 18f * dt;
            hop = Mathf.Max(0f, hop + hopV * dt);
            if (hop <= 0f) hopV = flee > 0f ? 3.2f : 0f;
            p.y = HavenIsle.HeightUnity(p.x, p.z) + hop;
            transform.position = p;

            float flap = flee > 0f ? Mathf.Sin(clock * 38f) * 60f : 0f;
            if (wingL) wingL.localRotation = Quaternion.Euler(0f, 0f, 10f + flap);
            if (wingR) wingR.localRotation = Quaternion.Euler(0f, 0f, -10f - flap);
            if (head) head.localRotation = Quaternion.Euler(!moving ? Mathf.Max(0f, Mathf.Sin(peck * 5f)) * 60f : Mathf.Sin(clock * 14f) * 10f, 0f, 0f);
            if (body) body.localRotation = Quaternion.Euler(moving ? 8f : 0f, 0f, flee > 0f ? Mathf.Sin(clock * 20f) * 10f : 0f);
        }

        /// <summary>A small flock pottering about the farmyard.</summary>
        public static void Make(Transform parent)
        {
            var flock = Build.Group(parent, "Farm hens");
            var rng = new System.Random(11);
            for (int i = 0; i < 9; i++)
            {
                float x = -5f + (float)(rng.NextDouble() * 2 - 1) * 5f, z = 14f + (float)(rng.NextDouble() * 2 - 1) * 4f;
                float g = HavenIsle.Height(x, z);
                if (g < HavenIsle.SeaLevel + 0.5f) continue;
                One(flock, "Hen " + (i + 1), Build.U(x, g, z), (float)rng.NextDouble() * 360f, i % 3 == 0);
            }
        }

        static void One(Transform parent, string name, Vector3 at, float yaw, bool brown)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            root.AddComponent<Passable>().why = "a hen (she gets out of the way)";
            var hen = root.AddComponent<FarmHen>();
            string feathers = brown ? "hide" : "wool";
            hen.body = Pivot(root.transform, "Body", new Vector3(0f, 0.22f, 0f));
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, new Vector3(0.16f, 0.15f, 0.21f), 10, 7);
            mb.Cone(new Vector3(0f, 0.04f, -0.16f), 0.08f, 0.18f, 6);   // tail
            Part(hen.body, "Feathers", mb, feathers);
            hen.head = Pivot(hen.body, "Head", new Vector3(0f, 0.14f, 0.15f));
            var hm = new MeshBuilder(); hm.Sphere(new Vector3(0f, 0.04f, 0.02f), 0.07f, 8, 6);
            Part(hen.head, "Head", hm, feathers);
            var comb = new MeshBuilder(); comb.Sphere(new Vector3(0f, 0.11f, 0.02f), new Vector3(0.015f, 0.04f, 0.05f), 6, 4);
            comb.Sphere(new Vector3(0f, -0.01f, 0.08f), new Vector3(0.015f, 0.03f, 0.02f), 6, 4);
            Part(hen.head, "Comb", comb, "barnred");
            var beak = new MeshBuilder(); beak.Sphere(new Vector3(0f, 0.03f, 0.1f), new Vector3(0.02f, 0.015f, 0.04f), 6, 4);
            Part(hen.head, "Beak", beak, "gold");
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = Pivot(hen.body, s < 0 ? "Wing L" : "Wing R", new Vector3(s * 0.14f, 0.04f, 0f));
                var wm = new MeshBuilder(); wm.Sphere(new Vector3(s * 0.03f, -0.02f, -0.02f), new Vector3(0.03f, 0.09f, 0.14f), 8, 5);
                Part(wing, "Wing", wm, feathers);
                if (s < 0) hen.wingL = wing; else hen.wingR = wing;
                var leg = new MeshBuilder(); leg.Cylinder(new Vector3(s * 0.06f, -0.22f, 0f), 0.012f, 0.12f, 4);
                Part(hen.body, "Leg", leg, "gold");
            }
        }

        static Transform Pivot(Transform parent, string name, Vector3 local)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        static void Part(Transform parent, string name, MeshBuilder mb, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            go.layer = 2;
        }
    }
}
