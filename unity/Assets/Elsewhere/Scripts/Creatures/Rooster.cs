using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A massive, furious black rooster in the yard south of the homestead (Will, 18 Dec 2026: "a massive
    /// rooster", "make the rooster look angry", "give him fire hair"). About 8.5 m tall, so he towers
    /// over the warlock. He stamps, glares at you with glowing red eyes under slanted brows, and every
    /// few seconds pecks the ground and throws his head back to crow with his hackles puffed and his
    /// fire hair roaring.
    ///
    /// The body is a stand-in built in code until Will's black rooster (XCJ34, on Meshy) arrives. The
    /// angry parts are separate add-ons on two anchors, "Head add-ons" (brows, red eyes, fire hair)
    /// and "Neck add-ons" (hackles), so they can be moved onto the Meshy model's head and neck as they are.
    /// </summary>
    public static class Rooster
    {
        public const float X = -3f, Z = 24f, Scale = 4.2f;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static GameObject Make(Transform parent)
        {
            var root = new GameObject("Rooster (massive, angry)");
            root.transform.SetParent(parent, false);
            root.transform.position = Build.U(X, HavenIsle.Height(X, Z), Z);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = V(0, 1.15f * Scale, 0);
            col.radius = 0.6f * Scale;
            col.height = 2.3f * Scale;

            var size = new GameObject("Size").transform;
            size.SetParent(root.transform, false);
            size.localScale = Vector3.one * Scale;

            var a = root.AddComponent<AngryRooster>();

            // ---- Body pivot (bobs and puffs) ----
            var body = Pivot(size, "Body", V(0, 0, 0));
            var torso = new MeshBuilder();
            torso.Sphere(V(0, 1.0f, -0.05f), new Vector3(0.52f, 0.48f, 0.7f), 16, 10);
            torso.Sphere(V(0, 1.0f, 0.32f), new Vector3(0.46f, 0.5f, 0.42f), 14, 9);
            Part(body, "Torso", torso, "plumage");
            var wings = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                wings.Sphere(V(s * 0.44f, 1.05f, -0.1f), new Vector3(0.14f, 0.34f, 0.55f), 10, 7);
            Part(body, "Wings", wings, "plumagesheen");
            // Sickle tail: arcs of feathers sweeping up and back.
            var tail = new MeshBuilder();
            for (int f = 0; f < 7; f++)
            {
                float spread = (f - 3) * 0.09f, reach = 1f - Mathf.Abs(f - 3) * 0.08f;
                Vector3 prev = V(spread * 0.5f, 1.2f, -0.6f);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f;
                    Vector3 p = V(spread * (0.5f + t * 2f), 1.2f + Mathf.Sin(t * 2.4f) * 0.75f * reach, -0.6f - t * 0.85f * reach);
                    tail.Beam(prev, p, Mathf.Lerp(0.14f, 0.05f, t), 0.03f);
                    prev = p;
                }
            }
            Part(body, "Tail", tail, "plumagesheen");

            // ---- Neck and head pivot (pecks and crows) ----
            var neckPivot = Pivot(body, "Neck pivot", V(0, 1.3f, 0.35f));
            var neck = new MeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                neck.Sphere(V(0, t * 0.45f, t * 0.12f), Vector3.one * Mathf.Lerp(0.26f, 0.17f, t), 10, 7);
            }
            Part(neckPivot, "Neck", neck, "plumage");
            var head = Pivot(neckPivot, "Head", V(0, 0.55f, 0.16f));
            var skull = new MeshBuilder();
            skull.Sphere(V(0, 0, 0), new Vector3(0.17f, 0.18f, 0.2f), 12, 9);
            Part(head, "Head", skull, "plumage");
            var comb = new MeshBuilder();
            for (int i = 0; i < 5; i++)
                comb.Sphere(V(0, 0.18f + Mathf.Sin(i / 4f * Mathf.PI) * 0.07f, 0.12f - i * 0.07f), new Vector3(0.035f, 0.1f, 0.05f), 8, 6);
            comb.Sphere(V(0, -0.2f, 0.17f), new Vector3(0.05f, 0.1f, 0.05f), 8, 6); // wattle
            comb.Sphere(V(0.04f, -0.17f, 0.12f), new Vector3(0.04f, 0.08f, 0.04f), 8, 6);
            Part(head, "Comb and wattles", comb, "comb");
            var upper = new MeshBuilder();
            upper.Lathe(V(0, -0.02f, 0.17f), Quaternion.Euler(90, 0, 0), new Vector3(1f, 1f, 0.6f), new[] { new Vector2(0.06f, 0f), new Vector2(0.04f, 0.1f), new Vector2(0f, 0.2f) }, 10);
            Part(head, "Upper beak", upper, "beak");
            var jaw = Pivot(head, "Lower beak", V(0, -0.05f, 0.16f));
            var lower = new MeshBuilder();
            lower.Lathe(V(0, 0, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.8f, 0.8f, 0.4f), new[] { new Vector2(0.05f, 0f), new Vector2(0.03f, 0.08f), new Vector2(0f, 0.15f) }, 8);
            Part(jaw, "Lower beak", lower, "beak");

            // ---- Legs (stamping) ----
            var legL = Leg(body, -1f);
            var legR = Leg(body, 1f);

            // ---- Add-ons: anchors that can sit on the Meshy model's head and neck ----
            var headAdd = Pivot(head, "Head add-ons", Vector3.zero);
            var brows = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                brows.Beam(V(s * 0.17f, 0.1f, 0.15f), V(s * 0.05f, 0.03f, 0.2f), 0.045f, 0.04f);
            Part(headAdd, "Angry brows", brows, "pupil");
            var eyes = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                eyes.Sphere(V(s * 0.13f, 0.02f, 0.12f), Vector3.one * 0.045f, 8, 6);
            Part(headAdd, "Red eyes", eyes, "angryeye");
            var eyeGlow = Build.PointLight(headAdd, "Eye glow", Vector3.zero, new Color(1f, 0.15f, 0.08f), 6f, 1.6f, false);
            eyeGlow.transform.localPosition = V(0, 0.02f, 0.3f);
            var fire = Pivot(headAdd, "Fire hair", V(0, 0.22f, 0.0f));
            var fireHair = fire.gameObject.AddComponent<FireHair>();

            var neckAdd = Pivot(neckPivot, "Neck add-ons", Vector3.zero);
            var hackles = new MeshBuilder();
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 14; i++)
                {
                    float ang = i / 14f * Mathf.PI * 2f + ring * 0.2f;
                    float y = 0.42f - ring * 0.15f, r = 0.17f + ring * 0.04f;
                    Vector3 o = V(Mathf.Sin(ang) * r, y, 0.1f + Mathf.Cos(ang) * r * 0.9f);
                    Vector3 tip = o + V(Mathf.Sin(ang) * 0.22f, -0.22f, Mathf.Cos(ang) * 0.12f - 0.08f);
                    hackles.Beam(o, tip, 0.07f, 0.02f);
                }
            Part(neckAdd, "Hackles", hackles, "plumagesheen");

            a.body = body; a.neck = neckPivot; a.head = head; a.jaw = jaw;
            a.legL = legL; a.legR = legR; a.hackles = neckAdd; a.fire = fireHair; a.eyeGlow = eyeGlow;
            return root;
        }

        static Transform Leg(Transform body, float s)
        {
            var hip = Pivot(body, s < 0 ? "Left leg" : "Right leg", V(s * 0.2f, 0.72f, 0.05f));
            var leg = new MeshBuilder();
            leg.Sphere(V(0, 0.02f, 0), new Vector3(0.15f, 0.2f, 0.17f), 8, 6);
            Part(hip, "Thigh", leg, "plumage");
            var shank = new MeshBuilder();
            shank.Beam(V(0, -0.1f, 0), V(0, -0.7f, 0.04f), 0.07f, 0.07f);
            shank.Beam(V(0, -0.45f, -0.03f), V(0, -0.5f, -0.12f), 0.035f, 0.035f); // spur
            foreach (float yaw in new[] { -30f, 0f, 30f })
                shank.Beam(V(0, -0.7f, 0.04f), V(0, -0.7f, 0.04f) + Quaternion.Euler(0, yaw, 0) * V(0, -0.02f, 0.28f), 0.045f, 0.035f);
            shank.Beam(V(0, -0.7f, 0.04f), V(0, -0.71f, -0.14f), 0.04f, 0.03f);
            Part(hip, "Shank and toes", shank, "beak");
            return hip;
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
        }
    }

    /// <summary>Stamping, glaring, pecking and crowing. Puffs his hackles and his fire hair roars when he crows.</summary>
    public class AngryRooster : MonoBehaviour
    {
        public Transform body, neck, head, jaw, legL, legR, hackles;
        public FireHair fire;
        public Light eyeGlow;
        float clock, yaw, fury;
        bool wasCrowing; int crows;
        Vector3 basePos;
        /// <summary>Roosters in play, for spells that annoy them.</summary>
        public static readonly System.Collections.Generic.List<AngryRooster> All = new System.Collections.Generic.List<AngryRooster>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { basePos = transform.position; yaw = transform.eulerAngles.y; clock = Random.value * 3f; }

        /// <summary>A spell went off near him: he crows at once and his fire hair roars for a few seconds.</summary>
        public void Enrage()
        {
            if (fury > 0.5f) return;
            clock = clock - (clock % 8f) + 1f;
            fury = 4f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            fury = Mathf.Max(0f, fury - dt);
            float cycle = clock % 8f;

            // Turn to glare at whoever is near (the camera stands in for the warlock).
            if (Look.Cam)
            {
                Vector3 to = Look.Cam.transform.position - transform.position; to.y = 0f;
                if (to.magnitude < 60f && to.sqrMagnitude > 1f)
                    yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(to).eulerAngles.y, 40f * dt);
            }

            float peck = 0f, crow = 0f;
            if (cycle < 0.5f) peck = Mathf.Sin(cycle / 0.5f * Mathf.PI);
            else if (cycle > 1f && cycle < 3.4f) crow = Mathf.Sin((cycle - 1f) / 2.4f * Mathf.PI);
            bool stamping = cycle > 3.6f;
            // He is always crowing; you hear every third one, or every one if a spell has annoyed him.
            bool crowing = cycle > 1f && cycle < 3.4f;
            if (crowing && !wasCrowing && (fury > 0f || crows++ % 3 == 0)) Sfx.Play("rooster", transform.position + Vector3.up * 5f, fury > 0f ? 0.9f : 0.55f, 0.85f, 90f);
            wasCrowing = crowing;

            // Angry stamp: alternate feet lift and slam, the body jolts on each landing.
            float step = stamping ? (clock * 2.4f) % 2f : 0f;
            float liftL = stamping && step < 1f ? Mathf.Sin(step * Mathf.PI) : 0f;
            float liftR = stamping && step >= 1f ? Mathf.Sin((step - 1f) * Mathf.PI) : 0f;
            if (legL) legL.localRotation = Quaternion.Euler(-liftL * 35f, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-liftR * 35f, 0, 0);
            float jolt = stamping ? Mathf.Abs(Mathf.Sin(clock * 2.4f * Mathf.PI)) : 0f;

            transform.position = basePos + Vector3.up * (jolt * 0.08f * Rooster.Scale * 0.5f);
            transform.rotation = Quaternion.Euler(0, yaw + (stamping ? Mathf.Sin(clock * 9f) * 3f : 0f), 0);

            if (body)
            {
                body.localRotation = Quaternion.Euler(peck * 28f - crow * 12f, 0, Mathf.Sin(clock * 5f) * (stamping ? 3f : 1f));
                body.localScale = Vector3.one * (1f + crow * 0.08f);
            }
            if (neck) neck.localRotation = Quaternion.Euler(peck * 50f - crow * 40f + Mathf.Sin(clock * 3.1f) * 4f, 0, 0);
            if (head) head.localRotation = Quaternion.Euler(-crow * 25f, Mathf.Sin(clock * 1.7f) * 12f * (1f - crow), 0);
            if (jaw) jaw.localRotation = Quaternion.Euler(crow * 32f + Mathf.Sin(clock * 40f) * crow * 4f, 0, 0);
            if (hackles) hackles.localScale = Vector3.one * (1.1f + crow * 0.6f + jolt * 0.1f);
            if (fire) fire.rage = 1f + crow * 1.6f + jolt * 0.4f + Mathf.Min(fury, 1f) * 2f;
            if (eyeGlow) eyeGlow.intensity = 1.6f + crow * 2f + Mathf.Sin(clock * 11f) * 0.2f;
        }
    }

    /// <summary>
    /// Flames that keep rising off the rooster's head: a pool of glowing blobs that leave the scalp,
    /// drift up and sideways, swell and then shrink away, plus a flickering orange light.
    /// "rage" makes them bigger and faster (he crows, it roars).
    /// </summary>
    public class FireHair : MonoBehaviour
    {
        public float rage = 1f;
        const int N = 30;
        Transform[] blobs;
        Vector3[] drift;
        float[] age, life;
        Light light;

        void Start()
        {
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, 0.5f, 8, 6);
            var mesh = mb.ToMesh("Flame blob");
            blobs = new Transform[N]; drift = new Vector3[N]; age = new float[N]; life = new float[N];
            for (int i = 0; i < N; i++)
            {
                var go = new GameObject("Flame");
                go.transform.SetParent(transform, false);
                go.layer = 2;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mats.Get(i % 3 == 0 ? "flame" : "fireball");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                blobs[i] = go.transform;
                Reset(i);
                age[i] = Random.value * life[i];
            }
            light = Build.PointLight(transform, "Fire hair light", transform.position, new Color(1f, 0.5f, 0.15f), 16f, 2.5f, true);
            light.transform.localPosition = new Vector3(0, 0.3f, 0);
        }

        void Reset(int i)
        {
            age[i] = 0f;
            life[i] = Random.Range(0.45f, 0.9f);
            drift[i] = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.5f, 0.9f), Random.Range(-0.15f, 0.1f));
            blobs[i].localPosition = new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.2f, 0.14f));
        }

        void Update()
        {
            if (blobs == null) return;
            float dt = Time.deltaTime * (0.8f + rage * 0.35f);
            for (int i = 0; i < N; i++)
            {
                age[i] += dt;
                float t = age[i] / life[i];
                if (t >= 1f) { Reset(i); t = 0f; }
                blobs[i].localPosition += drift[i] * dt * rage + new Vector3(Mathf.Sin(Time.time * 9f + i) * 0.05f, 0, 0) * dt;
                float s = Mathf.Sin(Mathf.Clamp01(t * 1.3f) * Mathf.PI) * 0.16f * (0.7f + rage * 0.45f);
                blobs[i].localScale = new Vector3(s * 0.8f, s * 1.4f, s * 0.8f);
            }
        }
    }
}
