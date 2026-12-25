using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Will: "encounters with enormous sea creatures" and "albatrosses". Every minute or so something
    /// vast turns up ahead of the ship: a sea serpent arching through the swell, a whale breaching and
    /// barrel-rolling, or a kraken's arms rising round you and slamming the water (which throws out a
    /// ring wave you can surf). Albatrosses glide round the ship all the while. Same timings as
    /// prototypes/wend/game.js. Placeholder shapes, built in code, until Meshy models replace them.
    /// </summary>
    public class WendCreatures : MonoBehaviour
    {
        enum Kind { Serpent, Whale, Kraken }

        class Encounter
        {
            public Kind kind; public float t, life, s;
            public GameObject go;
            public Vector3 b, d;                 // base point and heading (serpent), centre and heading (whale, kraken)
            public readonly List<Transform> segs = new List<Transform>();
            public Transform head, body;
            public readonly List<Transform[]> arms = new List<Transform[]>();
            public readonly List<float> armPh = new List<float>(), armSlam = new List<float>();
            public readonly HashSet<string> splashed = new HashSet<string>();
        }

        Encounter live;
        float next = 22f;
        int kindIx;
        float sea;

        class Bird { public Transform t; public Transform[] inner = new Transform[2], outer = new Transform[2]; public float r, h, w, a, flapAt; }
        readonly List<Bird> birds = new List<Bird>();

        public static WendCreatures Make(Transform parent)
        {
            var go = new GameObject("Wend creatures");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<WendCreatures>();
            c.MakeBirds();
            return c;
        }

        public void Clear()
        {
            if (live != null && live.go) WendLook.Kill(live.go);
            live = null; next = 20f;
        }

        public Vector3? Where => live == null ? (Vector3?)null : (live.kind == Kind.Serpent ? live.b + live.d * live.s : live.b);

        /// <summary>Call every frame with where the warlock is, which way he's heading and how fast.</summary>
        public void Run(Vector3 focus, float headingRad, float speed)
        {
            float dt = Time.deltaTime;
            sea = HavenIsle.SeaLevel;
            Birds(dt, focus);
            if (live == null)
            {
                next -= dt;
                if (next <= 0f) Begin(focus, headingRad, speed);
                return;
            }
            live.t += dt;
            switch (live.kind)
            {
                case Kind.Serpent: Serpent(dt); break;
                case Kind.Whale: Whale(); break;
                default: Kraken(dt); break;
            }
            if (live.t > live.life) { WendLook.Kill(live.go); live = null; next = 45f + Random.value * 35f; }
        }

        void Begin(Vector3 focus, float heading, float speed)
        {
            var e = live = new Encounter { kind = (Kind)(kindIx++ % 3) };
            Vector3 f = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)), side = new Vector3(f.z, 0f, -f.x) * (Random.value < 0.5f ? -1f : 1f);
            focus += f * speed * 3f;
            focus.y = 0f;
            e.go = new GameObject("Wend " + e.kind);
            e.go.transform.SetParent(transform, false);
            e.go.layer = 2;
            var L = WendArt.L;
            if (e.kind == Kind.Serpent)
            {
                BuildSerpent(e, 30);
                e.b = focus + f * 75f + side * 55f; e.d = -side; e.s = -70f; e.life = 32f;
                WendRove.Bark(WendArt.Pick(L.serpent), 5f, true);
            }
            else if (e.kind == Kind.Whale)
            {
                e.body = BuildWhale(e.go.transform);
                e.b = focus + f * 80f + side * 26f; e.d = f; e.life = 27f;
                WendRove.Bark(WendArt.Pick(L.whale), 5f, true);
                WendRove.Moan(e.b);
            }
            else
            {
                e.b = focus + f * 55f + side * 16f; e.life = 26f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    var root = BuildTentacle(e.go.transform, 14f + Random.value * 6f);
                    root.position = e.b + new Vector3(Mathf.Cos(a) * 16f, sea - 16f, Mathf.Sin(a) * 16f);
                    root.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                    e.armPh.Add(Random.value * 6f); e.armSlam.Add(4f + Random.value * 10f);
                }
                var eye = new MeshBuilder(); eye.Sphere(new Vector3(e.b.x, sea - 4f, e.b.z), new Vector3(9f, 1.2f, 9f), 10, 3);
                WendLook.Piece(e.go.transform, "Kraken eye glow", eye, WendLook.Glow(WendArt.D.creatures.kraken.glow, 1.2f));
                WendRove.Bark(WendArt.Pick(L.kraken), 5f, true);
                Sfx.Play("kraken", e.b, 1f, 1f, 420f);
            }
        }

        // ------------------------------------------------------------------ the serpent

        void BuildSerpent(Encounter e, int n)
        {
            var A = WendArt.D.creatures.serpent;
            var segMesh = new MeshBuilder(); segMesh.Sphere(Vector3.zero, new Vector3(1f, 1f, 1.35f), 8, 5);
            var finMesh = new MeshBuilder(); finMesh.Cone(new Vector3(0f, 0.7f, 0f), 0.35f, 1.4f, 4);
            for (int i = 0; i < n; i++)
            {
                var seg = new GameObject("Segment " + i).transform;
                seg.SetParent(e.go.transform, false);
                WendLook.Piece(seg, "Body", segMesh, WendLook.Lit(WendArt.C(A.body), WendArt.C(A.belly) * 0.12f));
                if (i % 2 == 0) WendLook.Piece(seg, "Fin", finMesh, WendLook.Lit(WendArt.C(A.fin), WendArt.C(A.fin) * 0.4f));
                seg.localScale = Vector3.one * 3.6f * (1f - Mathf.Pow(i / (float)n, 1.6f) * 0.82f);
                e.segs.Add(seg);
            }
            e.head = new GameObject("Head").transform;
            e.head.SetParent(e.go.transform, false);
            var jaw = new MeshBuilder();
            jaw.Lathe(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(1.1f, 1f, 0.7f), new[] { new Vector2(0f, -0.2f), new Vector2(1f, 0f), new Vector2(0f, 3.4f) }, 6);
            WendLook.Piece(e.head, "Jaw", jaw, WendLook.Lit(A.body));
            var eyes = new MeshBuilder(); eyes.Sphere(new Vector3(0.62f, 0.35f, 0.9f), 0.28f, 4, 2); eyes.Sphere(new Vector3(-0.62f, 0.35f, 0.9f), 0.28f, 4, 2);
            WendLook.Piece(e.head, "Eyes", eyes, WendLook.Glow(A.eye, 2.5f));
            e.head.localScale = Vector3.one * 3.6f;
            // MeshBuilder pieces don't own their meshes once shared; segMesh made per piece via ToMesh.
        }

        Vector3 SerpentAt(Encounter e, float s)
        {
            Vector3 q = new Vector3(-e.d.z, 0f, e.d.x);
            return e.b + e.d * s + q * Mathf.Sin(s * 0.045f) * 14f + Vector3.up * (sea + Mathf.Sin(s * 0.11f + 1f) * 7.5f - 2.2f);
        }

        void Serpent(float dt)
        {
            var e = live;
            e.s += 9f * dt;
            for (int k = 0; k < e.segs.Count; k++)
            {
                float s = e.s - (k + 1) * 5.4f;
                Vector3 p = SerpentAt(e, s), p2 = SerpentAt(e, s + 1f);
                e.segs[k].position = p;
                e.segs[k].rotation = Quaternion.LookRotation(p2 - p);
                if (Mathf.Abs(p.y - (sea + WendSea.Sample(p.x, p.z))) < 1.2f && Random.value < dt * 2f)
                    MagicFx.Emit(p + Vector3.up, new MagicFx.Burst { count = 6, speed = 3f, speedJitter = 1f, size = 0.6f, life = 1f, gravity = 0.6f, a = WendArt.C(WendRove.Mood.foam), b = Color.white });
            }
            Vector3 hp = SerpentAt(e, e.s) + Vector3.up, hp2 = SerpentAt(e, e.s + 1f) + Vector3.up;
            e.head.position = hp; e.head.rotation = Quaternion.LookRotation(hp2 - hp);
        }

        // ------------------------------------------------------------------ the whale

        Transform BuildWhale(Transform parent)
        {
            var A = WendArt.D.creatures.whale;
            var t = new GameObject("Whale").transform; t.SetParent(parent, false);
            var body = new MeshBuilder();
            var prof = new[] { new Vector2(0f, -17f), new Vector2(2.2f, -15f), new Vector2(4.4f, -9f), new Vector2(5.2f, -2f), new Vector2(4.8f, 5f), new Vector2(3f, 11f), new Vector2(1.1f, 15f), new Vector2(0.5f, 17f) };
            // Lathe along y, then lay it along z with the head forward (+z).
            body.Lathe(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), Vector3.one, prof, 9);
            WendLook.Piece(t, "Body", body, WendLook.Lit(A.body));
            var belly = new MeshBuilder(); belly.Sphere(new Vector3(0f, -2.4f, 2f), new Vector3(3.6f, 2.2f, 11f), 9, 4);
            WendLook.Piece(t, "Belly", belly, WendLook.Lit(A.belly));
            var fins = new MeshBuilder();
            fins.Beam(new Vector3(0f, 0f, -16f), new Vector3(5.5f, 0.6f, -19f), 3f, 0.5f);
            fins.Beam(new Vector3(0f, 0f, -16f), new Vector3(-5.5f, 0.6f, -19f), 3f, 0.5f);
            fins.Beam(new Vector3(4.5f, -2f, 6f), new Vector3(8.5f, -3.5f, 2f), 2f, 0.4f);
            fins.Beam(new Vector3(-4.5f, -2f, 6f), new Vector3(-8.5f, -3.5f, 2f), 2f, 0.4f);
            WendLook.Piece(t, "Fins", fins, WendLook.Lit(A.body));
            var glow = new MeshBuilder();
            // Two rows of glowing spots down the flanks.
            for (int k = 0; k < 7; k++)
                foreach (float sd in new[] { -1f, 1f })
                    glow.Sphere(new Vector3(sd * (4.7f - Mathf.Abs(k - 3) * 0.45f), -0.8f, -9f + k * 3.2f), 0.45f, 4, 2);
            glow.Sphere(new Vector3(4.3f, 0.8f, 11f), 0.5f, 4, 2); glow.Sphere(new Vector3(-4.3f, 0.8f, 11f), 0.5f, 4, 2);
            WendLook.Piece(t, "Glow", glow, WendLook.Glow(A.glow, 2f));
            t.localScale = Vector3.one * 1.3f;
            return t;
        }

        void Whale()
        {
            var e = live;
            const float cycle = 9f;
            float tt = e.t + 1.5f;
            int n = Mathf.FloorToInt(tt / cycle); float p = (tt % cycle) / cycle;
            Vector3 c = e.b + e.d * n * 35f;
            float k = Mathf.Clamp01((p - 0.1f) / 0.8f);
            float along = (p - 0.5f) * 60f, y = -22f + Mathf.Sin(Mathf.PI * k) * 36f;
            float dy = Mathf.Cos(Mathf.PI * k) * 36f * Mathf.PI / 0.8f / 60f;
            e.body.position = c + e.d * along + Vector3.up * (sea + y);
            e.body.rotation = Quaternion.LookRotation(e.d) * Quaternion.Euler(-Mathf.Atan(dy) * Mathf.Rad2Deg * 0.9f, 0f, p * 160f);
            foreach (float at in new[] { 0.24f, 0.82f })
            {
                string key = n + ":" + at;
                if (p > at && !e.splashed.Contains(key))
                {
                    e.splashed.Add(key);
                    Vector3 s = c + e.d * (at - 0.5f) * 60f;
                    MagicFx.Emit(new Vector3(s.x, sea + 1f, s.z), new MagicFx.Burst { count = 120, speed = 14f, speedJitter = 6f, size = 1.4f, life = 2.2f, gravity = 1f, dir = Vector3.up, spread = 50f, radius = 4f, a = WendArt.C(WendRove.Mood.foam), b = WendArt.C(WendArt.D.creatures.whale.glow) });
                    WendSea.Make(WendSea.Kind.Splash, s.x, s.z, 0f, 1f);
                    Sfx.Play("big-splash", s, 0.9f, 0.8f, 260f);
                    if (at < 0.5f && n > 0) WendRove.Moan(s);
                }
            }
        }

        // ------------------------------------------------------------------ the kraken

        Transform BuildTentacle(Transform parent, float len)
        {
            var A = WendArt.D.creatures.kraken;
            var root = new GameObject("Tentacle").transform; root.SetParent(parent, false);
            var joints = new Transform[11];
            Transform at = root;
            float h = len / 11f * 1.6f;
            for (int i = 0; i < 11; i++)
            {
                var j = new GameObject("Joint " + i).transform;
                j.SetParent(at, false);
                j.localPosition = i == 0 ? Vector3.zero : new Vector3(0f, h, 0f);
                float r0 = 1.25f * (1f - i / 11f) + 0.12f, r1 = 1.25f * (1f - (i + 1) / 11f) + 0.1f;
                var mb = new MeshBuilder(); mb.Tapered(Vector3.zero, r0, r1, h, 7);
                WendLook.Piece(j, "Arm", mb, WendLook.Lit(A.body));
                var su = new MeshBuilder(); su.Sphere(new Vector3(0f, h * 0.5f, r0 * 0.85f), Mathf.Max(0.12f, r0 * 0.35f), 5, 3);
                WendLook.Piece(j, "Sucker", su, WendLook.Glow(A.sucker, 1.2f));
                joints[i] = j; at = j;
            }
            live.arms.Add(joints);
            return root;
        }

        void Kraken(float dt)
        {
            var e = live;
            float rise = Mathf.Clamp01(e.t / 3f) * Mathf.Clamp01((e.life - e.t) / 3f), t = Time.time;
            for (int i = 0; i < e.arms.Count; i++)
            {
                var joints = e.arms[i];
                var root = joints[0].parent;
                Vector3 rp = root.position; rp.y = sea + Mathf.Lerp(-20f, -3f, rise); root.position = rp;
                float ph = e.armPh[i], slamPhase = (e.t + ph) % e.armSlam[i];
                float slam = slamPhase < 1.2f ? Mathf.Sin(slamPhase / 1.2f * Mathf.PI) : 0f;
                for (int k = 0; k < joints.Length; k++)
                    joints[k].localRotation = Quaternion.Euler((Mathf.Sin(t * 1.3f + ph + k * 0.55f) * 0.22f + 0.05f * k + slam * 0.18f) * Mathf.Rad2Deg, 0f,
                                                                Mathf.Cos(t * 1.1f + ph * 1.7f + k * 0.4f) * 0.16f * Mathf.Rad2Deg);
                if (slamPhase > 1f && slamPhase < 1f + dt && rise > 0.8f)
                {
                    Vector3 tip = joints[joints.Length - 1].position;
                    WendSea.Make(WendSea.Kind.Splash, tip.x, tip.z, 0f, 1f);
                    Sfx.Play("big-splash", tip, 0.8f, 0.9f, 260f);
                    MagicFx.Emit(new Vector3(tip.x, sea + 0.5f, tip.z), new MagicFx.Burst { count = 50, speed = 10f, speedJitter = 4f, size = 1f, life = 1.6f, gravity = 1f, dir = Vector3.up, spread = 60f, a = WendArt.C(WendRove.Mood.foam), b = WendArt.C(WendArt.D.creatures.kraken.glow) });
                }
            }
        }

        // ------------------------------------------------------------------ albatrosses

        void MakeBirds()
        {
            var A = WendArt.D.creatures.albatross;
            for (int i = 0; i < 7; i++)
            {
                var b = new Bird { r = 35f + Random.value * 55f, h = 16f + Random.value * 24f, w = (0.16f + Random.value * 0.12f) * (i % 2 == 1 ? 1f : -1f), a = Random.value * 7f, flapAt = Random.value * 5f };
                b.t = new GameObject("Albatross " + i).transform; b.t.SetParent(transform, false);
                var body = new MeshBuilder();
                body.Sphere(Vector3.zero, new Vector3(0.24f, 0.22f, 0.62f), 7, 5);
                body.Sphere(new Vector3(0f, 0.08f, 0.62f), 0.16f, 5, 3);
                body.Cone(new Vector3(0f, 0.05f, 0.75f), 0.05f, 0.32f, 4);
                WendLook.Piece(b.t, "Body", body, WendLook.Lit(A.body));
                for (int s = 0; s < 2; s++)
                {
                    float sg = s == 0 ? -1f : 1f;
                    var inner = new GameObject("Wing").transform; inner.SetParent(b.t, false); inner.localPosition = new Vector3(sg * 0.18f, 0.05f, 0.08f);
                    var im = new MeshBuilder();
                    im.TriBoth(new Vector3(0, 0, 0.18f), new Vector3(sg * 1f, 0, 0.1f), new Vector3(sg * 1f, 0, -0.22f));
                    im.TriBoth(new Vector3(0, 0, 0.18f), new Vector3(sg * 1f, 0, -0.22f), new Vector3(0, 0, -0.28f));
                    WendLook.Piece(inner, "Inner", im, WendLook.Lit(WendArt.C(A.body), default, true));
                    var outer = new GameObject("Tip").transform; outer.SetParent(inner, false); outer.localPosition = new Vector3(sg * 1f, 0f, 0f);
                    var om = new MeshBuilder();
                    om.TriBoth(new Vector3(0, 0, 0.1f), new Vector3(sg * 0.75f, 0, 0f), new Vector3(sg * 0.62f, 0, -0.18f));
                    om.TriBoth(new Vector3(0, 0, 0.1f), new Vector3(sg * 0.62f, 0, -0.18f), new Vector3(0, 0, -0.22f));
                    WendLook.Piece(outer, "Outer", om, WendLook.Lit(WendArt.C(A.wingTip), default, true));
                    b.inner[s] = inner; b.outer[s] = outer;
                }
                b.t.localScale = Vector3.one * 1.6f;
                birds.Add(b);
            }
        }

        void Birds(float dt, Vector3 focus)
        {
            float t = Time.time;
            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i];
                b.a += b.w * dt;
                Vector3 p = focus + new Vector3(Mathf.Cos(b.a) * b.r, 0f, Mathf.Sin(b.a) * b.r);
                p.y = sea + b.h + Mathf.Sin(t * 0.4f + i) * 3f;
                Vector3 n = focus + new Vector3(Mathf.Cos(b.a + b.w * 0.5f) * b.r, 0f, Mathf.Sin(b.a + b.w * 0.5f) * b.r);
                b.t.position = Vector3.Lerp(b.t.position, p, 1f - Mathf.Exp(-dt * 1.5f));
                Vector3 d = n - new Vector3(p.x, focus.y, p.z); d.y = 0f;
                if (d.sqrMagnitude > 0.01f) b.t.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, -Mathf.Sign(b.w) * 20f);
                // Albatrosses mostly glide; now and then a few slow beats.
                float beat = (t + b.flapAt) % 9f < 1.6f ? Mathf.Sin(t * 6f + i) * 32f : Mathf.Sin(t * 0.8f + i) * 3f;
                for (int s = 0; s < 2; s++)
                {
                    float sg = s == 0 ? -1f : 1f;
                    b.inner[s].localRotation = Quaternion.Euler(0f, 0f, sg * beat);
                    b.outer[s].localRotation = Quaternion.Euler(0f, 0f, sg * beat * 0.6f);
                }
            }
        }
    }
}
