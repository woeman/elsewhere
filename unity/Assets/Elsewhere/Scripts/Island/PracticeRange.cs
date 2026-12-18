using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The practice range on the east downs, south of the launch pad: a stone firing line, a bow rack,
    /// butts at three distances (about 9, 17 and 27 m), a target sliding on a rail, one swinging on a
    /// gallows, and straw dummies that wobble when hit and catch fire when a spell lands. Arrows and
    /// fireballs both score; the tally shows on the HUD while you're near. Island (three) coordinates:
    /// you shoot east (+x). Everything is drawn in code; colliders on all of it.
    /// </summary>
    public static class PracticeRange
    {
        // The range box (three coordinates) and the firing line.
        public const float X0 = 58f, X1 = 98f, Z0 = 36f, Z1 = 62f, LineX = 63f;
        static readonly Vector2 rackAt = new Vector2(62.2f, 38.6f);
        static Transform rackBow, heldBow, owner;
        public static bool HasBow { get; private set; }

        // The tally.
        public static int Score, ArrowsShot, ArrowHits, SpellsCast, SpellHits, Best;
        static string last = "";
        static float lastAt = -10f;

        static float G(float x, float z) => HavenIsle.Height(x, z);
        static Vector3 U(float x, float y, float z) => Build.U(x, y, z);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static bool Inside(Vector3 unityPos, float pad = 0f)
        {
            float x = unityPos.x, z = -unityPos.z;
            return x > X0 - pad && x < X1 + pad && z > Z0 - pad && z < Z1 + pad;
        }

        public static void Make(Transform parent)
        {
            var root = Build.Group(parent, "Practice range");

            // Firing line: a long stone step with a low kerb, and a flagstone apron behind it.
            float gl = G(LineX, 48f);
            var line = new MeshBuilder();
            for (float z = Z0 + 1f; z < Z1 - 1f; z += 4f)
            {
                float z1 = Mathf.Min(z + 4f, Z1 - 1f);
                float g = Mathf.Min(G(LineX - 2f, (z + z1) * 0.5f), G(LineX + 0.5f, (z + z1) * 0.5f));
                line.Slab(LineX - 3f, LineX + 0.6f, -z1, -z, g - 0.6f, gl + 0.12f);
            }
            Build.Solid(root, "Firing line", line, "flagstone");
            var kerb = new MeshBuilder();
            kerb.Slab(LineX + 0.6f, LineX + 1.0f, -(Z1 - 1f), -(Z0 + 1f), gl - 0.5f, gl + 0.45f);
            Build.Solid(root, "Firing kerb", kerb, "trim");
            // Lane posts and rope between the lanes, out to the far butts.
            var posts = new MeshBuilder();
            var ropes = new MeshBuilder();
            foreach (float z in new[] { 40.5f, 45.5f, 50.5f, 55.5f })
            {
                Vector3 prev = default;
                for (float x = LineX + 3f; x <= 94f; x += 7.5f)
                {
                    float g = G(x, z);
                    posts.Cylinder(U(x, g - 0.3f, z), 0.08f, 1.25f, 6);
                    var top = U(x, g + 0.85f, z);
                    if (x > LineX + 3f) ropes.Beam(prev, top, 0.04f, 0.04f);
                    prev = top;
                }
            }
            Build.Solid(root, "Lane posts", posts, "darkwood");
            Build.Soft(root, "Lane ropes", ropes, "rope", "a rope you can duck under");

            // Bow rack with a bow on it.
            float gr = G(rackAt.x, rackAt.y);
            var rack = new MeshBuilder();
            foreach (float dz in new[] { -0.7f, 0.7f })
                rack.Beam(U(rackAt.x, gr - 0.2f, rackAt.y + dz), U(rackAt.x, gr + 1.5f, rackAt.y + dz), 0.12f, 0.12f);
            rack.Beam(U(rackAt.x, gr + 1.1f, rackAt.y - 0.8f), U(rackAt.x, gr + 1.1f, rackAt.y + 0.8f), 0.1f, 0.1f);
            rack.Beam(U(rackAt.x, gr + 0.5f, rackAt.y - 0.8f), U(rackAt.x, gr + 0.5f, rackAt.y + 0.8f), 0.1f, 0.1f);
            Build.Solid(root, "Bow rack", rack, "darkwood");
            var quiver = new MeshBuilder();
            quiver.Cylinder(U(rackAt.x + 0.3f, gr, rackAt.y + 1.3f), 0.16f, 0.75f, 8);
            Build.Solid(root, "Arrow barrel", quiver, "hide");
            var fletch = new MeshBuilder();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f, r = 0.08f;
                var b = U(rackAt.x + 0.3f + Mathf.Cos(a) * r, gr + 0.7f, rackAt.y + 1.3f + Mathf.Sin(a) * r);
                fletch.Beam(b, b + V(0, 0.22f, 0), 0.03f, 0.02f);
            }
            Build.Soft(root, "Arrow fletchings", fletch, "plumage", "feathers");
            rackBow = Bow(root, "Bow (on the rack)", U(rackAt.x + 0.08f, gr + 1.0f, rackAt.y), Quaternion.Euler(0, 0, 0), 1f).transform;

            // Butts at three distances, one per lane.
            Butt(root, 72f, 43f, "Near butt");
            Butt(root, 80f, 48f, "Middle butt");
            Butt(root, 90f, 53f, "Far butt");
            // A target sliding back and forth on a rail across the lanes.
            Slider(root, 85f, 40f, 56f);
            // A target swinging on a gallows.
            Swinger(root, 77f, 57.5f);
            // Straw dummies to throw fireballs at (and shoot).
            Dummy(root, 69f, 39.5f, 0);
            Dummy(root, 70.5f, 51f, 1);
            Dummy(root, 75f, 46f, 2);
            Dummy(root, 84f, 58.5f, 3);

            // A lantern by the line for evenings.
            Build.PointLight(root, "Range lantern", U(LineX - 1.5f, gl + 2.6f, 48f), new Color(1f, 0.75f, 0.45f), 18f, 1.6f, true);
            var lamp = new MeshBuilder();
            lamp.Cylinder(U(LineX - 1.5f, gl - 0.2f, 48f), 0.07f, 2.6f, 6);
            Build.Solid(root, "Lantern post", lamp, "iron");
            var glass = new MeshBuilder();
            glass.Sphere(U(LineX - 1.5f, gl + 2.55f, 48f), 0.18f, 8, 5);
            Build.Soft(root, "Lantern glass", glass, "lantern", "a lamp");

            Fireball.Hit -= OnFireballHit;
            Fireball.Hit += OnFireballHit;
        }

        // ------------------------------------------------------------------ the bow

        /// <summary>A recurve bow drawn round its grip, limbs along local y, string behind on -x.</summary>
        static GameObject Bow(Transform parent, string name, Vector3 at, Quaternion rot, float s)
        {
            var limb = new MeshBuilder();
            Vector3 prev = default;
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f * 2f - 1f;               // -1 bottom tip .. +1 top tip
                float y = t * 0.72f * s;
                float x = (0.16f * (1f - t * t) - 0.05f * Mathf.Pow(Mathf.Abs(t), 6f) * 3f) * s;
                var p = V(x, y, 0);
                if (i > 0) limb.Beam(prev, p, 0.05f * s, 0.035f * s);
                prev = p;
            }
            var grip = new MeshBuilder();
            grip.Beam(V(0.16f * s, -0.09f * s, 0), V(0.16f * s, 0.09f * s, 0), 0.07f * s, 0.06f * s);
            var str = new MeshBuilder();
            str.Beam(V(-0.15f * s, -0.71f * s, 0), V(-0.15f * s, 0.71f * s, 0), 0.008f * s, 0.008f * s);
            var go = Build.Piece(parent, name, limb, "darkwood", at, rot, "a bow");
            Build.Piece(go.transform, "Grip", grip, "hide", at, rot, "a bow").transform.SetParent(go.transform, true);
            Build.Piece(go.transform, "String", str, "rope", at, rot, "a bow").transform.SetParent(go.transform, true);
            go.layer = 2;
            return go;
        }

        public static bool NearRack(Vector3 unityPos)
        {
            var r = U(rackAt.x, unityPos.y, rackAt.y);
            return (new Vector2(unityPos.x - r.x, unityPos.z - r.z)).sqrMagnitude < 2.4f * 2.4f;
        }

        public static void ToggleBow(Transform player)
        {
            HasBow = !HasBow;
            owner = player;
            if (HasBow)
            {
                if (!heldBow)
                {
                    heldBow = Bow(player, "Bow (held)", player.position, player.rotation, 0.95f).transform;
                    heldBow.SetParent(player, true);
                }
                heldBow.localPosition = V(0.42f, 1.15f, 0.25f);
                heldBow.localRotation = Quaternion.Euler(0f, -90f, 8f);
                heldBow.gameObject.SetActive(true);
                Score = ArrowsShot = ArrowHits = SpellsCast = SpellHits = 0;
                Say("Bow in hand. Left click / RT to loose. Fresh tally.");
            }
            else
            {
                if (heldBow) heldBow.gameObject.SetActive(false);
                Say("Bow back on the rack. Left click / RT throws fireballs again.");
            }
            if (rackBow) rackBow.gameObject.SetActive(!HasBow);
        }

        public static void Shoot(Vector3 start, Vector3 dir)
        {
            ArrowsShot++;
            Arrow.Loose(start, dir.normalized * 46f, true);
        }

        public static void SpellCast(Vector3 from)
        {
            if (Inside(from, 6f)) SpellsCast++;
        }

        static void OnFireballHit(RaycastHit hit)
        {
            if (!hit.collider) return;
            var t = hit.collider.GetComponentInParent<RangeTarget>();
            if (t == null) return;
            int pts = t.Struck(hit.point, true);
            SpellHits++;
            Add(pts, t.Kind == RangeTarget.Sort.Dummy ? "Dummy set alight" : "Scorched the target");
        }

        /// <summary>A signature spell's blast (the Commuter's koi, the Committee's gravity well): every
        /// target and dummy within <paramref name="radius"/> is struck once, scored like a fireball hit.</summary>
        public static void AreaStruck(Vector3 point, float radius, string what)
        {
            var seen = new HashSet<RangeTarget>();
            int total = 0;
            foreach (var c in Physics.OverlapSphere(point, radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var t = c.GetComponentInParent<RangeTarget>();
                if (t == null || !seen.Add(t)) continue;
                total += t.Struck(c.bounds.center, true);
            }
            if (seen.Count == 0) return;
            SpellHits++;   // one spell, one hit, however many targets it caught
            Add(total, what + (seen.Count > 1 ? " x" + seen.Count : ""));
        }

        public static void ArrowStruck(RangeTarget t, Vector3 point, bool byPlayer)
        {
            int pts = t.Struck(point, false);
            if (!byPlayer) return;
            ArrowHits++;
            string what = t.Kind == RangeTarget.Sort.Dummy ? "Dummy hit" :
                pts >= 10 + (t.Moving ? 5 : 0) ? "Bullseye!" : pts >= 8 ? "Gold ring" : "On the target";
            Add(pts, what);
        }

        static void Add(int pts, string what)
        {
            Score += pts;
            if (Score > Best) Best = Score;
            last = what + "  +" + pts;
            lastAt = Time.time;
        }

        static void Say(string s) { last = s; lastAt = Time.time; }

        /// <summary>The HUD line while the warlock is near the range, or "" elsewhere.</summary>
        public static string Readout(Vector3 playerPos)
        {
            if (!Inside(playerPos, 25f)) return "";
            string s = "Range score " + Score + " (best " + Best + ")   Arrows " + ArrowHits + "/" + ArrowsShot +
                       "   Spells " + SpellHits + "/" + SpellsCast;
            if (Time.time - lastAt < 4f) s += "\n" + last;
            return s;
        }

        // ------------------------------------------------------------------ targets

        /// <summary>A painted target face built round its centre, facing -x (towards the firing line).</summary>
        static Transform Face(Transform parent, string name, Vector3 centre, float r)
        {
            var boss = new MeshBuilder();
            boss.Lathe(V(0.32f, 0, 0), Quaternion.Euler(0, 0, 90), Vector3.one,
                new[] { new Vector2(0f, 0f), new Vector2(r * 0.95f, 0f), new Vector2(r, 0.05f), new Vector2(r, 0.3f), new Vector2(r * 0.9f, 0.32f), new Vector2(0f, 0.32f) }, 22);
            var go = Build.Piece(parent, name, boss, "wheat", centre, Quaternion.identity, null);
            string[] paint = { "apron", "iron", "dress", "barnred", "gold" };
            for (int i = 0; i < 5; i++)
            {
                float r0 = r * (5 - i - 1) / 5f, r1 = r * (5 - i) / 5f * 0.98f;
                var ring = new MeshBuilder();
                for (int k = 0; k < 28; k++)
                {
                    float a0 = k / 28f * Mathf.PI * 2f, a1 = (k + 1) / 28f * Mathf.PI * 2f;
                    Vector3 i0 = V(-0.012f - i * 0.002f, Mathf.Sin(a0) * r0, Mathf.Cos(a0) * r0), i1 = V(-0.012f - i * 0.002f, Mathf.Sin(a1) * r0, Mathf.Cos(a1) * r0);
                    Vector3 o0 = V(-0.012f - i * 0.002f, Mathf.Sin(a0) * r1, Mathf.Cos(a0) * r1), o1 = V(-0.012f - i * 0.002f, Mathf.Sin(a1) * r1, Mathf.Cos(a1) * r1);
                    ring.TriBoth(i0, o0, o1); ring.TriBoth(i0, o1, i1);
                }
                var rg = Build.Piece(go.transform, "Ring " + (i + 1), ring, paint[i], centre, Quaternion.identity, "paint on the target");
                rg.transform.SetParent(go.transform, true);
            }
            var t = go.AddComponent<RangeTarget>();
            t.Kind = RangeTarget.Sort.Target;
            t.radius = r;
            t.flash = Build.PointLight(go.transform, "Scorch", centre + V(-0.5f, 0, 0), new Color(1f, 0.55f, 0.2f), 6f, 0f, false);
            return go.transform;
        }

        static void Butt(Transform root, float x, float z, string name)
        {
            float g = G(x, z);
            var c = U(x, g + 1.35f, z);
            Face(root, name, c, 0.62f);
            var stand = new MeshBuilder();
            stand.Beam(U(x + 0.1f, g - 0.2f, z - 0.55f), U(x + 0.25f, g + 1.9f, z - 0.35f), 0.1f, 0.1f);
            stand.Beam(U(x + 0.1f, g - 0.2f, z + 0.55f), U(x + 0.25f, g + 1.9f, z + 0.35f), 0.1f, 0.1f);
            stand.Beam(U(x + 1.3f, g - 0.2f, z), U(x + 0.4f, g + 1.7f, z), 0.1f, 0.1f);
            Build.Solid(root, name + " stand", stand, "darkwood");
        }

        static void Slider(Transform root, float x, float z0, float z1)
        {
            float g = Mathf.Max(G(x, z0), G(x, z1), G(x, (z0 + z1) * 0.5f));
            var rail = new MeshBuilder();
            rail.Beam(U(x + 0.5f, g + 0.25f, z0), U(x + 0.5f, g + 0.25f, z1), 0.14f, 0.1f);
            for (float z = z0; z <= z1 + 0.01f; z += 4f) rail.Beam(U(x + 0.5f, G(x, z) - 0.3f, z), U(x + 0.5f, g + 0.25f, z), 0.12f, 0.12f);
            Build.Solid(root, "Target rail", rail, "iron");
            var mid = U(x, g + 1.25f, (z0 + z1) * 0.5f);
            var face = Face(root, "Sliding target", mid, 0.5f);
            var cart = new MeshBuilder();
            cart.Beam(V(0.45f, -1.0f, 0), V(0.4f, -0.4f, 0), 0.1f, 0.1f);
            cart.Slab(0.3f, 0.7f, -0.3f, 0.3f, -1.1f, -0.9f);
            Build.Piece(face, "Sliding cart", cart, "iron", mid, Quaternion.identity, null).transform.SetParent(face, true);
            var m = face.gameObject.AddComponent<RangeMover>();
            m.slideFrom = U(x, g + 1.25f, z0 + 0.8f);
            m.slideTo = U(x, g + 1.25f, z1 - 0.8f);
            m.speed = 0.22f;
            face.GetComponent<RangeTarget>().Moving = true;
        }

        static void Swinger(Transform root, float x, float z)
        {
            float g = G(x, z);
            var frame = new MeshBuilder();
            frame.Beam(U(x + 0.3f, g - 0.3f, z - 1.4f), U(x + 0.3f, g + 3.6f, z - 1.4f), 0.16f, 0.16f);
            frame.Beam(U(x + 0.3f, g - 0.3f, z + 1.4f), U(x + 0.3f, g + 3.6f, z + 1.4f), 0.16f, 0.16f);
            frame.Beam(U(x + 0.3f, g + 3.6f, z - 1.6f), U(x + 0.3f, g + 3.6f, z + 1.6f), 0.16f, 0.16f);
            Build.Solid(root, "Gallows frame", frame, "darkwood");
            var pivot = new GameObject("Swing pivot").transform;
            pivot.SetParent(root, false);
            pivot.position = U(x, g + 3.5f, z);
            var face = Face(root, "Swinging target", U(x, g + 1.7f, z), 0.45f);
            face.SetParent(pivot, true);
            var chain = new MeshBuilder();
            chain.Beam(V(0, 0.45f, -0.3f), V(0, 1.8f, 0), 0.03f, 0.03f);
            chain.Beam(V(0, 0.45f, 0.3f), V(0, 1.8f, 0), 0.03f, 0.03f);
            Build.Piece(face, "Chains", chain, "iron", face.position, Quaternion.identity, "thin chains").transform.SetParent(face, true);
            var m = pivot.gameObject.AddComponent<RangeMover>();
            m.swing = 32f;
            m.speed = 0.55f;
            face.GetComponent<RangeTarget>().Moving = true;
        }

        static void Dummy(Transform root, float x, float z, int n)
        {
            float g = G(x, z);
            var at = U(x, g, z);
            var post = new MeshBuilder();
            post.Cylinder(V(0, -0.4f, 0), 0.07f, 2.0f, 6);
            var go = Build.Piece(root, "Straw dummy " + (n + 1), post, "darkwood", at, Quaternion.Euler(0, -90f + (n - 1.5f) * 14f, 0), null);
            var body = new MeshBuilder();
            body.Sphere(V(0, 1.15f, 0), V(0.34f, 0.5f, 0.26f), 9, 6);
            body.Sphere(V(0, 1.86f, 0), V(0.2f, 0.23f, 0.2f), 8, 5);
            body.Beam(V(-0.75f, 1.45f, 0), V(0.75f, 1.45f, 0), 0.12f, 0.12f);
            foreach (float s in new[] { -1f, 1f }) body.Sphere(V(s * 0.78f, 1.45f, 0), 0.1f, 6, 4);
            Build.Piece(go.transform, "Straw", body, "wheat", at, go.transform.rotation, null).transform.SetParent(go.transform, true);
            var bits = new MeshBuilder();
            bits.Torus(V(0, 0.95f, 0), 0.3f, 0.035f, 12, 4);
            bits.Torus(V(0, 1.68f, 0), 0.17f, 0.03f, 10, 4);
            bits.Sphere(V(-0.07f, 1.9f, 0.19f), 0.03f, 5, 3);
            bits.Sphere(V(0.07f, 1.9f, 0.19f), 0.03f, 5, 3);
            Build.Piece(go.transform, "Rope and button eyes", bits, "rope", at, go.transform.rotation, "rope ties").transform.SetParent(go.transform, true);
            // A painted target on its chest.
            var spot = new MeshBuilder();
            for (int k = 0; k < 14; k++)
            {
                float a0 = k / 14f * Mathf.PI * 2f, a1 = (k + 1) / 14f * Mathf.PI * 2f;
                spot.TriBoth(V(0, 1.2f, 0.27f), V(Mathf.Cos(a0) * 0.14f, 1.2f + Mathf.Sin(a0) * 0.14f, 0.27f), V(Mathf.Cos(a1) * 0.14f, 1.2f + Mathf.Sin(a1) * 0.14f, 0.27f));
            }
            Build.Piece(go.transform, "Chest mark", spot, "barnred", at, go.transform.rotation, "paint").transform.SetParent(go.transform, true);
            // Flames, hidden until a spell lands.
            var fire = new MeshBuilder();
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f;
                fire.Cone(V(Mathf.Cos(a) * 0.22f, 0.9f + (i % 3) * 0.3f, Mathf.Sin(a) * 0.16f), 0.13f, 0.55f + (i % 2) * 0.25f, 6);
            }
            var flames = Build.Piece(go.transform, "Flames", fire, "flame", at, go.transform.rotation, "fire");
            flames.transform.SetParent(go.transform, true);
            flames.SetActive(false);
            var t = go.AddComponent<RangeTarget>();
            t.Kind = RangeTarget.Sort.Dummy;
            t.flames = flames.transform;
            t.flash = Build.PointLight(go.transform, "Burn light", at + V(0, 1.3f, 0), new Color(1f, 0.5f, 0.15f), 7f, 0f, true);
        }
    }

    /// <summary>Something on the range that takes hits: a painted target or a straw dummy.</summary>
    public class RangeTarget : MonoBehaviour
    {
        public enum Sort { Target, Dummy }
        public Sort Kind;
        public bool Moving;
        public float radius = 0.6f;
        public Transform flames;
        public Light flash;
        float wobble, wobbleVel, burn, flashT;
        Quaternion rest;
        bool rested;

        /// <summary>Points for a hit at <paramref name="p"/>, and the target's reaction.</summary>
        public int Struck(Vector3 p, bool spell)
        {
            if (!rested) { rest = transform.localRotation; rested = true; }
            wobbleVel += spell ? 260f : 140f;
            flashT = spell ? 0.5f : 0f;
            if (Kind == Sort.Dummy)
            {
                if (spell) { burn = 4.5f; if (flames) flames.gameObject.SetActive(true); }
                return spell ? 5 : 3;
            }
            if (spell) return 5 + (Moving ? 5 : 0);
            Vector3 local = transform.InverseTransformPoint(p);
            float d = new Vector2(local.y, local.z).magnitude / Mathf.Max(0.05f, radius);
            int pts = d < 0.2f ? 10 : d < 0.4f ? 8 : d < 0.6f ? 6 : d < 0.8f ? 4 : 2;
            return pts + (Moving ? 5 : 0);
        }

        void Update()
        {
            if (!rested) { rest = transform.localRotation; rested = true; }
            float dt = Time.deltaTime;
            wobbleVel += -wobble * 60f * dt - wobbleVel * 4f * dt;
            wobble += wobbleVel * dt;
            if (Kind == Sort.Dummy || !Moving)
                transform.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Clamp(wobble, -25f, 25f) * (Kind == Sort.Dummy ? 1f : 0.25f));
            if (burn > 0f)
            {
                burn -= dt;
                if (flames)
                {
                    flames.localScale = Vector3.one * (0.85f + Mathf.Sin(Time.time * 17f) * 0.15f) * Mathf.Clamp01(burn);
                    if (burn <= 0f) flames.gameObject.SetActive(false);
                }
                if (flash) flash.intensity = Mathf.Clamp01(burn) * 2.6f;
            }
            else if (flashT > 0f)
            {
                flashT -= dt;
                if (flash) flash.intensity = Mathf.Max(0f, flashT * 8f);
            }
        }
    }

    /// <summary>Moves a target: back and forth between two points, or swinging on its pivot.</summary>
    public class RangeMover : MonoBehaviour
    {
        public Vector3 slideFrom, slideTo;
        public float swing, speed = 0.3f;
        float phase;

        void Update()
        {
            phase += Time.deltaTime * speed;
            if (swing > 0f) transform.localRotation = Quaternion.Euler(Mathf.Sin(phase * Mathf.PI * 2f) * swing, 0f, 0f);
            else transform.position = Vector3.Lerp(slideFrom, slideTo, 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f));
        }
    }

    /// <summary>An arrow with simple physics: it arcs under gravity and sticks in whatever it hits.</summary>
    public class Arrow : MonoBehaviour
    {
        static readonly Queue<Arrow> live = new Queue<Arrow>();
        Vector3 vel;
        bool stuck, byPlayer;
        float life = 40f;

        public static Arrow Loose(Vector3 start, Vector3 velocity, bool byPlayer)
        {
            var mb = new MeshBuilder();
            mb.Beam(new Vector3(0, 0, -0.42f), new Vector3(0, 0, 0.34f), 0.022f, 0.022f);
            var go = Build.Piece(null, "Arrow", mb, "darkwood", start, Quaternion.LookRotation(velocity), "an arrow");
            if (!go) return null;
            go.layer = 2;
            // The cone points up y; turn its tip forward by rebuilding the head along z.
            var head = new MeshBuilder();
            head.Lathe(new Vector3(0, 0, 0.32f), Quaternion.Euler(90, 0, 0), Vector3.one,
                new[] { new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0f, 0.13f) }, 5);
            var h = Build.Piece(go.transform, "Head", head, "iron", start, go.transform.rotation, "an arrowhead");
            h.transform.SetParent(go.transform, true); h.layer = 2;
            var fl = new MeshBuilder();
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                var q = Quaternion.Euler(0, 0, a);
                fl.TriBoth(q * new Vector3(0, 0.012f, -0.4f), q * new Vector3(0, 0.07f, -0.36f), q * new Vector3(0, 0.012f, -0.22f));
            }
            var f = Build.Piece(go.transform, "Fletching", fl, "plumage", start, go.transform.rotation, "feathers");
            f.transform.SetParent(go.transform, true); f.layer = 2;
            var arrow = go.AddComponent<Arrow>();
            arrow.vel = velocity;
            arrow.byPlayer = byPlayer;
            live.Enqueue(arrow);
            while (live.Count > 40) { var old = live.Dequeue(); if (old) Object.Destroy(old.gameObject); }
            return arrow;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (stuck)
            {
                life -= dt;
                if (life <= 0f) Destroy(gameObject);
                return;
            }
            vel += Vector3.down * 9.81f * 0.55f * dt;
            float step = vel.magnitude * dt;
            Vector3 dir = vel.normalized;
            if (Physics.Raycast(transform.position, dir, out var hit, step + 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                transform.rotation = Quaternion.LookRotation(dir);
                transform.position = hit.point - dir * 0.18f;
                if (hit.collider) transform.SetParent(hit.collider.transform, true);
                stuck = true;
                var t = hit.collider ? hit.collider.GetComponentInParent<RangeTarget>() : null;
                if (t != null) PracticeRange.ArrowStruck(t, hit.point, byPlayer);
                return;
            }
            transform.position += vel * dt;
            transform.rotation = Quaternion.LookRotation(dir);
            life -= dt;
            if (life < 32f) Destroy(gameObject);
        }
    }
}
