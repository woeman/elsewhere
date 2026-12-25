using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A little herd of small cows grazing by the rooster (Will, 18 Dec 2026: "I want the cows that I
    /// just liked to be small"). About knee to hip height on the warlock. They amble about, stop to
    /// graze and flick their tails. Stand-ins built in code until Will's Meshy cows arrive; the model
    /// sits under each cow's "Model" child, so a Meshy cow can replace it and keep the wandering.
    /// </summary>
    public static class Cows
    {
        public static readonly Rect Field = new Rect(-11f, 30f, 15f, 15f); // island coordinates
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            var herd = Build.Group(parent, "Small cows");
            var rng = new System.Random(77);
            for (int i = 0; i < 5; i++)
            {
                float x = Field.xMin + (float)rng.NextDouble() * Field.width;
                float z = Field.yMin + (float)rng.NextDouble() * Field.height;
                One(herd, "Cow " + (i + 1), x, z, (float)rng.NextDouble() * 360f, 0.85f + (float)rng.NextDouble() * 0.25f, i);
            }
        }

        static void One(Transform parent, string name, float x, float z, float yaw, float scale, int seed)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = Build.U(x, HavenIsle.Height(x, z), z);
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var col = root.AddComponent<CapsuleCollider>();
            col.direction = 2; col.center = V(0, 0.45f * scale, 0); col.radius = 0.25f * scale; col.height = 1.0f * scale;
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            model.localScale = Vector3.one * scale;

            var body = new MeshBuilder();
            body.Sphere(V(0, 0.48f, 0), new Vector3(0.24f, 0.22f, 0.42f), 12, 8);
            Part(model, "Body", body, "cowwhite");
            var patches = new MeshBuilder();
            var r = new System.Random(seed * 13 + 5);
            for (int i = 0; i < 4; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f, zz = -0.3f + (float)r.NextDouble() * 0.55f;
                patches.Sphere(V(Mathf.Cos(a) * 0.2f, 0.5f + Mathf.Sin(a) * 0.16f, zz), new Vector3(0.09f, 0.1f, 0.13f), 8, 5);
            }
            Part(model, "Patches", patches, "cowpatch");
            var legs = new MeshBuilder();
            foreach (var p in new[] { V(-0.13f, 0, 0.27f), V(0.13f, 0, 0.27f), V(-0.13f, 0, -0.27f), V(0.13f, 0, -0.27f) })
            {
                legs.Cylinder(p + V(0, 0.07f, 0), 0.05f, 0.33f, 6);
                legs.Cylinder(p, 0.055f, 0.07f, 6);
            }
            Part(model, "Legs", legs, "cowpatch");

            var headPivot = new GameObject("Head").transform;
            headPivot.SetParent(model, false);
            headPivot.localPosition = V(0, 0.58f, 0.38f);
            var head = new MeshBuilder();
            head.Sphere(V(0, 0.02f, 0.1f), new Vector3(0.12f, 0.13f, 0.15f), 10, 7);
            foreach (float s in new[] { -1f, 1f })
            {
                head.Sphere(V(s * 0.15f, 0.08f, 0.05f), new Vector3(0.07f, 0.03f, 0.04f), 6, 4); // ears
            }
            Part(headPivot, "Head", head, "cowwhite");
            var muzzle = new MeshBuilder();
            muzzle.Sphere(V(0, -0.04f, 0.23f), new Vector3(0.09f, 0.07f, 0.06f), 8, 6);
            Part(headPivot, "Muzzle", muzzle, "nose");
            var horns = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                horns.Beam(V(s * 0.06f, 0.13f, 0.05f), V(s * 0.12f, 0.2f, 0.04f), 0.03f, 0.03f);
            Part(headPivot, "Horns", horns, "bone");
            var eyes = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f }) eyes.Sphere(V(s * 0.08f, 0.06f, 0.2f), Vector3.one * 0.022f, 6, 4);
            Part(headPivot, "Eyes", eyes, "pupil");

            var tailPivot = new GameObject("Tail").transform;
            tailPivot.SetParent(model, false);
            tailPivot.localPosition = V(0, 0.6f, -0.4f);
            var tail = new MeshBuilder();
            tail.Beam(V(0, 0, 0), V(0, -0.3f, -0.05f), 0.025f, 0.025f);
            tail.Sphere(V(0, -0.32f, -0.05f), new Vector3(0.035f, 0.06f, 0.035f), 6, 4);
            Part(tailPivot, "Tail", tail, "cowpatch");

            var w = root.AddComponent<CowWander>();
            w.head = headPivot; w.tail = tailPivot; w.model = model; w.seed = seed;
        }

        static void Part(Transform parent, string name, MeshBuilder mb, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
        }
    }

    /// <summary>Amble to a spot in the field, graze a while, pick another spot.</summary>
    public class CowWander : MonoBehaviour
    {
        public Transform head, tail, model;
        public int seed;
        Vector2 target; float wait, clock;
        System.Random rng;
        // Startled: bolt away with a buck and a moo, then calm down and graze again.
        float startle, hop, hopV, nextMoo;
        Vector3 bolt;
        public static readonly System.Collections.Generic.List<CowWander> All = new System.Collections.Generic.List<CowWander>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { rng = new System.Random(seed * 31 + 9); wait = (float)rng.NextDouble() * 6f; Pick(); }

        public void Startle(Vector3 from, float strength)
        {
            Vector3 d = transform.position - from; d.y = 0f;
            bolt = (d.sqrMagnitude > 0.01f ? d.normalized : transform.forward);
            if (startle <= 0f && Random.value < 0.7f) Sfx.Play("moo", transform.position, 0.6f, Random.Range(0.85f, 1.2f));
            startle = 2.2f + strength;
            hopV = 2.5f + strength * 2f;
        }

        /// <summary>A gravity well nearby slides her towards it, legs braced.</summary>
        public void Drag(Vector3 p, float radius, float dt)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            float m = d.magnitude;
            if (m > radius || m < 2f) return;
            transform.position += d / m * 2.2f * dt;
            startle = Mathf.Max(startle, 0.2f); bolt = -d / m;
        }

        void Pick()
        {
            var f = Cows.Field;
            target = new Vector2(f.xMin + (float)rng.NextDouble() * f.width, f.yMin + (float)rng.NextDouble() * f.height);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            Vector3 p = transform.position;
            if (clock > nextMoo) { if (nextMoo > 0f) Sfx.Play("moo", p + Vector3.up, 0.45f, 1.1f, 60f); nextMoo = clock + Random.Range(25f, 70f); }
            Vector2 here = new Vector2(p.x, -p.z);
            bool walking = false;
            if (startle > 0f)
            {
                startle -= dt;
                walking = true;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(bolt), 360f * dt);
                p += bolt * 4.5f * dt;
                // Stay in the paddock (more or less): turn along the fence rather than through it.
                var f = Cows.Field;
                Vector2 isl = new Vector2(p.x, -p.z);
                if (isl.x < f.xMin - 1f || isl.x > f.xMax + 1f) { bolt.x = -bolt.x; p.x = Mathf.Clamp(p.x, f.xMin - 1f, f.xMax + 1f); }
                if (isl.y < f.yMin - 1f || isl.y > f.yMax + 1f) { bolt.z = -bolt.z; p.z = -Mathf.Clamp(isl.y, f.yMin - 1f, f.yMax + 1f); }
                if (startle <= 0f) { wait = 2f; Pick(); }
            }
            else if (wait > 0f) wait -= dt;
            else
            {
                Vector2 to = target - here;
                if (to.magnitude < 0.3f) { wait = 4f + (float)rng.NextDouble() * 8f; Pick(); }
                else
                {
                    walking = true;
                    Vector3 dir = new Vector3(to.x, 0, -to.y).normalized;
                    var want = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 90f * dt);
                    p += transform.forward * 0.7f * dt;
                }
            }
            hopV -= 20f * dt;
            hop = Mathf.Max(0f, hop + hopV * dt);
            if (hop <= 0f) hopV = 0f;
            p.y = HavenIsle.HeightUnity(p.x, p.z);
            transform.position = p;
            if (model)
            {
                model.localPosition = new Vector3(0, hop + (walking ? Mathf.Abs(Mathf.Sin(clock * (startle > 0f ? 14f : 7f))) * (startle > 0f ? 0.08f : 0.03f) : 0f), 0);
                model.localRotation = Quaternion.Euler(startle > 0f ? -hopV * 4f : 0f, 0f, 0f);   // bucking
            }
            if (head) head.localRotation = Quaternion.Euler(walking ? Mathf.Sin(clock * 7f) * 4f : 38f + Mathf.Sin(clock * 2.5f) * 6f, 0, 0);
            if (tail) tail.localRotation = startle > 0f ? Quaternion.Euler(-80f, 0, Mathf.Sin(clock * 20f) * 15f) : Quaternion.Euler(0, 0, Mathf.Sin(clock * 3f + seed) * 25f);
        }
    }
}
