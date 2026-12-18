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

        void Start() { rng = new System.Random(seed * 31 + 9); wait = (float)rng.NextDouble() * 6f; Pick(); }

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
            Vector2 here = new Vector2(p.x, -p.z);
            bool walking = false;
            if (wait > 0f) wait -= dt;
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
            p.y = HavenIsle.HeightUnity(p.x, p.z);
            transform.position = p;
            if (model) model.localPosition = new Vector3(0, walking ? Mathf.Abs(Mathf.Sin(clock * 7f)) * 0.03f : 0f, 0);
            if (head) head.localRotation = Quaternion.Euler(walking ? Mathf.Sin(clock * 7f) * 4f : 38f + Mathf.Sin(clock * 2.5f) * 6f, 0, 0);
            if (tail) tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(clock * 3f + seed) * 25f);
        }
    }
}
