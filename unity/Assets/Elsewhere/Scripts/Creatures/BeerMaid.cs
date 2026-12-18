using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The beer maid in the feasting hall (Will, 18 Dec 2026: "I've just liked a Beer Girl by K Dog 420...
    /// I want her in my feasting castle"). She walks the aisles between the long tables, stops to serve
    /// (leans in, sets a tankard down on the table), goes back to the ale barrels to fill up, and turns
    /// to give the warlock a look when he comes close.
    ///
    /// Model: Meshy's "Alpine Beer Fraulein" by K_Dawg420 (CC0 1.0), loaded from
    /// Resources/Models/BeerGirl (a static mesh, no rig, so she glides with a walking bob and sway).
    /// If the model can't be loaded, the code-made stand-in under "Model/Stand-in" shows instead, with
    /// her tray of tankards under "Serving kit" (the Meshy model holds her own steins, so the kit hides).
    /// </summary>
    public static class BeerMaid
    {
        /// <summary>Turn the Meshy model if she turns out to face backwards in the editor.</summary>
        public const float ModelYaw = 0f;
        public const float Height = 1.68f;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            float F = HavenIsle.CastleFloor;
            var root = new GameObject("Beer maid");
            root.transform.SetParent(parent, false);
            root.transform.position = Build.U(-10.2f, F, -124.75f);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = V(0, 0.85f, 0); col.radius = 0.3f; col.height = 1.7f;
            var model = Pivot(root.transform, "Model", Vector3.zero);
            var standIn = Pivot(model, "Stand-in", Vector3.zero);
            var kit = Pivot(root.transform, "Serving kit", Vector3.zero);
            StandIn(standIn, kit);

            bool meshy = LoadMeshy(model);
            if (meshy) { standIn.gameObject.SetActive(false); kit.gameObject.SetActive(false); }

            var walker = root.AddComponent<BeerMaidWalker>();
            walker.body = model;
            walker.tray = kit;
            walker.Route = Route(F);
        }

        /// <summary>The aisles round the tables (island coordinates), with stops to serve and to refill.</summary>
        static List<BeerMaidWalker.Stop> Route(float F)
        {
            const float south = -124.75f, north = -129.6f;
            var r = new List<BeerMaidWalker.Stop>();
            void Go(float x, float z) => r.Add(new BeerMaidWalker.Stop { at = Build.U(x, F, z) });
            void Serve(float x, float z, float lx, float lz) =>
                r.Add(new BeerMaidWalker.Stop { at = Build.U(x, F, z), look = Build.U(lx, F, lz), wait = 2.6f, serve = true });
            void Fill(float x, float z, float lx, float lz) =>
                r.Add(new BeerMaidWalker.Stop { at = Build.U(x, F, z), look = Build.U(lx, F, lz), wait = 3.2f });

            Serve(-9.4f, south, -9.4f, -122.6f);   // west small table
            Serve(-7.0f, south, -7.0f, -127.0f);   // the long table
            Go(-5.0f, south);
            Serve(-3.0f, south, -3.0f, -127.0f);
            Serve(-1.2f, south, -1.2f, -122.6f);   // east small table
            Go(-0.4f, south);
            Go(-0.4f, north);
            Serve(-2.6f, north, -2.6f, -127.0f);
            Serve(-5.4f, north, -5.4f, -127.0f);
            Serve(-8.2f, north, -8.2f, -127.0f);
            Go(-9.8f, north);
            Fill(-10.2f, -130.7f, -10.45f, -131.6f); // the ale barrel
            Go(-10.2f, south);
            return r;
        }

        static bool LoadMeshy(Transform model)
        {
            GameObject prefab = null;
            try { prefab = Resources.Load<GameObject>("Models/BeerGirl/BeerGirl"); } catch { }
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab);
            go.name = "Alpine Beer Fraulein (K_Dawg420, CC0)";
            var holder = Pivot(model, "Meshy", Vector3.zero);
            go.transform.SetParent(holder, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            Texture2D tex = null;
            try { tex = Resources.Load<Texture2D>("Models/BeerGirl/BeerGirl_texture"); } catch { }
            var mat = tex ? Mats.Textured("Beer girl", tex, 0.2f) : null;
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) { Object.Destroy(go); return false; }
            foreach (var rd in rends) if (mat) rd.sharedMaterial = mat;

            // Stand her up, size her to the hall and put her feet on the floor, whatever the import did.
            Bounds b = Measure(rends);
            if (b.size.y < b.size.z * 0.8f)
            {
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                b = Measure(rends);
            }
            float s = b.size.y > 0.01f ? Height / b.size.y : 1f;
            holder.localScale = Vector3.one * s;
            b = Measure(rends);
            Vector3 off = holder.position - new Vector3(b.center.x, b.min.y, b.center.z);
            holder.position += off;
            holder.localRotation = Quaternion.Euler(0f, ModelYaw, 0f) * holder.localRotation;
            return true;
        }

        static Bounds Measure(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            foreach (var rd in rends) b.Encapsulate(rd.bounds);
            return b;
        }

        /// <summary>The code-made maid: dirndl, apron, bodice, sleeves, braided hair, and her tray.</summary>
        static void StandIn(Transform t, Transform kit)
        {
            var dress = new MeshBuilder();
            dress.Lathe(V(0, 0.02f, 0), new[]
            {
                new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.3f, 0.35f), new Vector2(0.22f, 0.8f),
                new Vector2(0.16f, 0.92f), new Vector2(0f, 0.92f)
            }, 14);
            Part(t, "Skirt", dress, "dress");
            var bodice = new MeshBuilder();
            bodice.Lathe(V(0, 0.9f, 0), new[]
            {
                new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.17f, 0.2f), new Vector2(0.18f, 0.36f),
                new Vector2(0.12f, 0.44f), new Vector2(0f, 0.46f)
            }, 12);
            Part(t, "Bodice", bodice, "darkwood");
            var blouse = new MeshBuilder();
            blouse.Sphere(V(-0.21f, 1.3f, 0), new Vector3(0.09f, 0.08f, 0.09f), 8, 5);
            blouse.Sphere(V(0.21f, 1.3f, 0), new Vector3(0.09f, 0.08f, 0.09f), 8, 5);
            blouse.Cylinder(V(0, 1.34f, 0), 0.07f, 0.06f, 8);
            Part(t, "Blouse", blouse, "apron");
            var apron = new MeshBuilder();
            apron.Slab(-0.17f, 0.17f, 0.2f, 0.24f, 0.25f, 0.9f);
            apron.Beam(V(-0.17f, 0.92f, 0.12f), V(0.17f, 0.92f, 0.12f), 0.05f, 0.02f);
            Part(t, "Apron", apron, "apron");
            var skin = new MeshBuilder();
            skin.Sphere(V(0, 1.53f, 0.01f), new Vector3(0.11f, 0.13f, 0.12f), 10, 7);
            skin.Cylinder(V(0, 1.36f, 0), 0.05f, 0.08f, 6);
            Part(t, "Head", skin, "skin");
            var hair = new MeshBuilder();
            hair.Sphere(V(0, 1.58f, -0.02f), new Vector3(0.12f, 0.11f, 0.12f), 10, 6);
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    hair.Sphere(V(s * 0.1f, 1.46f - i * 0.08f, -0.02f), 0.035f, 6, 4);
            Part(t, "Braids", hair, "hair");
            var eyes = new MeshBuilder();
            eyes.Sphere(V(-0.04f, 1.55f, 0.11f), 0.014f, 5, 3);
            eyes.Sphere(V(0.04f, 1.55f, 0.11f), 0.014f, 5, 3);
            Part(t, "Eyes", eyes, "pupil");

            // Arms: the left carries the tray, the right a tankard.
            var arms = new MeshBuilder();
            arms.Beam(V(-0.22f, 1.28f, 0), V(-0.26f, 1.05f, 0.05f), 0.08f, 0.08f);
            arms.Beam(V(-0.26f, 1.05f, 0.05f), V(-0.22f, 1.12f, 0.3f), 0.07f, 0.07f);
            arms.Beam(V(0.22f, 1.28f, 0), V(0.26f, 1.02f, 0.04f), 0.08f, 0.08f);
            arms.Beam(V(0.26f, 1.02f, 0.04f), V(0.26f, 0.98f, 0.22f), 0.07f, 0.07f);
            Part(t, "Arms", arms, "skin");

            var tray = new MeshBuilder();
            tray.Cylinder(V(-0.22f, 1.14f, 0.34f), 0.22f, 0.025f, 14);
            Part(kit, "Tray", tray, "iron");
            var mugs = new MeshBuilder();
            var foam = new MeshBuilder();
            foreach (var p in new[] { V(-0.3f, 1.165f, 0.3f), V(-0.14f, 1.165f, 0.3f), V(-0.22f, 1.165f, 0.45f), V(0.27f, 0.9f, 0.26f) })
            {
                mugs.Cylinder(p, 0.055f, 0.15f, 8);
                foam.Sphere(p + V(0, 0.155f, 0), new Vector3(0.06f, 0.03f, 0.06f), 7, 4);
            }
            Part(kit, "Tankards", mugs, "wood");
            Part(kit, "Froth", foam, "foam");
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

    /// <summary>Walks the beer maid round her route, serving at each table stop.</summary>
    public class BeerMaidWalker : MonoBehaviour
    {
        public struct Stop { public Vector3 at; public Vector3? look; public float wait; public bool serve; }
        public List<Stop> Route = new List<Stop>();
        public Transform body, tray;
        public float speed = 1.1f;

        int next;
        float waited, walked, yaw;
        bool waiting;
        readonly Queue<GameObject> served = new Queue<GameObject>();

        void Start() { yaw = transform.eulerAngles.y; }

        void Update()
        {
            if (Route.Count == 0) return;
            float dt = Time.deltaTime;
            var stop = Route[next];
            Vector3 to = stop.at - transform.position; to.y = 0f;
            float lean = 0f;
            float faceYaw = yaw;

            if (!waiting)
            {
                if (to.magnitude < 0.08f)
                {
                    transform.position = new Vector3(stop.at.x, transform.position.y, stop.at.z);
                    if (stop.wait > 0f) { waiting = true; waited = 0f; }
                    else next = (next + 1) % Route.Count;
                }
                else
                {
                    Vector3 step = to.normalized * Mathf.Min(speed * dt, to.magnitude);
                    transform.position += step;
                    walked += step.magnitude;
                    faceYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }
            else
            {
                waited += dt;
                if (stop.look.HasValue)
                {
                    Vector3 l = stop.look.Value - transform.position;
                    faceYaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg;
                }
                float k = Mathf.Clamp01(waited / stop.wait);
                lean = Mathf.Sin(k * Mathf.PI) * 14f;
                if (stop.serve && waited - dt < stop.wait * 0.5f && waited >= stop.wait * 0.5f && stop.look.HasValue)
                    SetDown(stop);
                if (waited >= stop.wait) { waiting = false; next = (next + 1) % Route.Count; }
            }

            // A glance at the warlock when he's close.
            var cam = Look.Cam;
            if (cam && !waiting)
            {
                Vector3 c = cam.transform.position - transform.position; c.y = 0f;
                if (c.magnitude < 3.5f) faceYaw = Mathf.LerpAngle(faceYaw, Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, 0.6f);
            }

            yaw = Mathf.MoveTowardsAngle(yaw, faceYaw, 220f * dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float stepPhase = walked * 5.2f;
            float bob = waiting ? 0f : Mathf.Abs(Mathf.Sin(stepPhase)) * 0.035f;
            float sway = waiting ? 0f : Mathf.Sin(stepPhase) * 3f;
            if (body)
            {
                body.localPosition = new Vector3(0f, bob, 0f);
                body.localRotation = Quaternion.Euler(lean, 0f, sway);
            }
            if (tray)
            {
                tray.localPosition = new Vector3(0f, bob - lean * 0.006f, 0f);
                tray.localRotation = Quaternion.Euler(lean * 0.4f, 0f, sway * 0.5f);
            }
        }

        /// <summary>Put a fresh tankard on the table in front of her; old ones are cleared away.</summary>
        void SetDown(Stop stop)
        {
            Vector3 dir = stop.look.Value - transform.position; dir.y = 0f;
            Vector3 p = transform.position + dir.normalized * Mathf.Min(dir.magnitude, 0.75f);
            p.y = HavenIsle.CastleFloor + 0.85f;
            var mb = new MeshBuilder();
            mb.Cylinder(Vector3.zero, 0.07f, 0.18f, 8);
            var foam = new MeshBuilder();
            foam.Sphere(new Vector3(0, 0.19f, 0), new Vector3(0.075f, 0.035f, 0.075f), 8, 4);
            var go = new GameObject("Served tankard");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = p + new Vector3(Random.Range(-0.2f, 0.2f), 0f, Random.Range(-0.1f, 0.1f));
            go.AddComponent<Passable>().why = "a tankard";
            Add(go.transform, mb, "wood");
            Add(go.transform, foam, "foam");
            served.Enqueue(go);
            while (served.Count > 10) Destroy(served.Dequeue());
        }

        static void Add(Transform t, MeshBuilder mb, string mat)
        {
            var go = new GameObject(mat);
            go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(mat);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            go.AddComponent<Passable>().why = "a tankard";
        }
    }
}
