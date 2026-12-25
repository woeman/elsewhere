using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The castle's guard: a squad of fighter chickens in the courtyard (Will, 18 Dec 2026: "I would like
    /// them as like guards in my castle courtyard"). Two stand post inside the gate, two at the great
    /// hall doors, and two march patrols, one round the arcane well and one up and down the east yard.
    /// They turn to face the warlock and raise their spears when he comes close, then go back to duty.
    ///
    /// Stand-ins built in code until Will's Meshy fighter chickens are chosen. Each guard is a root that
    /// holds the post or patrol (GuardChicken) with the bird under "Model" and its kit (helmet with plume,
    /// spear, shield) under "Guard kit", so a Meshy chicken can go in under Model and keep its post,
    /// its patrol and, if wanted, the kit.
    /// </summary>
    public static class ChickenGuards
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            var squad = Build.Group(parent, "Fighter chicken guards");
            float F = HavenIsle.CastleFloor;
            // Posts: island (three) coordinates, facing given as a point to look at.
            Post(squad, "Gate guard west", -6.2f, -110.4f, -1.8f, -104f, 0);
            Post(squad, "Gate guard east", 2.6f, -110.4f, -1.8f, -104f, 1);
            Post(squad, "Hall guard west", -8.4f, -119.2f, -5f, -112f, 2);
            Post(squad, "Hall guard east", -1.6f, -119.2f, -5f, -112f, 3);
            // Patrols.
            var well = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                well[i] = new Vector2(-3f + Mathf.Cos(a) * 4.8f, -114.5f + Mathf.Sin(a) * 3.4f);
            }
            Patrol(squad, "Well patrol", well, 4);
            Patrol(squad, "East yard patrol", new[] { new Vector2(8f, -111f), new Vector2(8.5f, -118f), new Vector2(8f, -126f), new Vector2(8.5f, -118f) }, 5);
        }

        static void Post(Transform parent, string name, float x, float z, float lookX, float lookZ, int seed)
        {
            var g = One(parent, name, x, z, seed);
            Vector3 to = Build.U(lookX, 0, lookZ) - g.transform.position; to.y = 0;
            g.transform.rotation = Quaternion.LookRotation(to);
            g.GetComponent<GuardChicken>().Init(null);
        }

        static void Patrol(Transform parent, string name, Vector2[] route, int seed)
        {
            var g = One(parent, name, route[0].x, route[0].y, seed);
            g.GetComponent<GuardChicken>().Init(route);
        }

        static GameObject One(Transform parent, string name, float x, float z, int seed)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = Build.U(x, HavenIsle.CastleFloor, z);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = V(0, 0.65f, 0); col.radius = 0.35f; col.height = 1.3f;
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            var gc = root.AddComponent<GuardChicken>();
            gc.seed = seed;

            // ---- The bird: stout, ginger-red, ready for trouble ----
            var body = Pivot(model, "Body", Vector3.zero);
            var torso = new MeshBuilder();
            torso.Sphere(V(0, 0.62f, 0), new Vector3(0.3f, 0.3f, 0.38f), 12, 8);
            torso.Sphere(V(0, 0.66f, 0.17f), new Vector3(0.27f, 0.3f, 0.24f), 12, 8);
            Part(body, "Torso", torso, "hide");
            var tail = new MeshBuilder();
            for (int f = -2; f <= 2; f++)
                tail.Beam(V(f * 0.05f, 0.7f, -0.3f), V(f * 0.12f, 1.02f, -0.48f), 0.08f, 0.02f);
            Part(body, "Tail", tail, "plumagesheen");
            var neck = Pivot(body, "Neck", V(0, 0.85f, 0.2f));
            var head = new MeshBuilder();
            head.Sphere(V(0, 0.1f, 0.03f), new Vector3(0.12f, 0.14f, 0.12f), 10, 7);
            head.Sphere(V(0, 0.27f, 0.06f), new Vector3(0.1f, 0.12f, 0.12f), 10, 7);
            Part(neck, "Head", head, "hide");
            var comb = new MeshBuilder();
            comb.Sphere(V(0, 0.15f, 0.2f), new Vector3(0.035f, 0.06f, 0.035f), 6, 4); // wattle
            Part(neck, "Wattle", comb, "comb");
            var beak = new MeshBuilder();
            beak.Lathe(V(0, 0.27f, 0.16f), Quaternion.Euler(90, 0, 0), new Vector3(1f, 1f, 0.7f), new[] { new Vector2(0.04f, 0f), new Vector2(0f, 0.12f) }, 8);
            Part(neck, "Beak", beak, "beak");
            var eyes = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f }) eyes.Sphere(V(s * 0.08f, 0.3f, 0.12f), Vector3.one * 0.022f, 6, 4);
            Part(neck, "Eyes", eyes, "pupil");
            var brow = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f }) brow.Beam(V(s * 0.11f, 0.35f, 0.11f), V(s * 0.03f, 0.32f, 0.15f), 0.025f, 0.02f);
            Part(neck, "Stern brows", brow, "pupil");
            var legL = Leg(body, -1f);
            var legR = Leg(body, 1f);

            // ---- Guard kit (add-ons, kept apart from the bird) ----
            var kit = Pivot(model, "Guard kit", Vector3.zero);
            var helmAnchor = Pivot(neck, "Helmet anchor", Vector3.zero);
            var helm = new MeshBuilder();
            helm.Sphere(V(0, 0.33f, 0.04f), new Vector3(0.13f, 0.09f, 0.14f), 10, 6);
            helm.Ring(V(0, 0.31f, 0.04f), 0.19f, 0.12f, 0.025f, 14);
            Part(helmAnchor, "Helmet", helm, "iron");
            var plume = new MeshBuilder();
            for (int i = 0; i < 5; i++)
                plume.Sphere(V(0, 0.44f + Mathf.Sin(i * 0.5f) * 0.04f, 0.1f - i * 0.06f), new Vector3(0.03f, 0.06f, 0.05f), 6, 4);
            Part(helmAnchor, "Plume", plume, "banner");
            var spearArm = Pivot(kit, "Spear wing", V(0.3f, 0.66f, 0.05f));
            var spear = new MeshBuilder();
            spear.Cylinder(V(0.06f, -0.62f, 0.1f), 0.022f, 1.95f, 6);
            spear.Cone(V(0.06f, 1.33f, 0.1f), 0.06f, 0.24f, 6);
            Part(spearArm, "Spear", spear, "wood");
            var tip = new MeshBuilder();
            tip.Cone(V(0.06f, 1.33f, 0.1f), 0.065f, 0.26f, 6);
            Part(spearArm, "Spear tip", tip, "iron");
            var wingR = new MeshBuilder();
            wingR.Sphere(V(0.02f, 0f, 0f), new Vector3(0.07f, 0.17f, 0.23f), 8, 6);
            Part(spearArm, "Wing", wingR, "hide");
            var shield = new MeshBuilder();
            shield.Lathe(V(-0.34f, 0.62f, 0.05f), Quaternion.Euler(0, 0, 90), new Vector3(1f, 1f, 1f), new[] { new Vector2(0f, 0f), new Vector2(0.24f, 0.02f), new Vector2(0.26f, 0.05f), new Vector2(0f, 0.07f) }, 14);
            Part(kit, "Shield", shield, "darkwood");
            var boss = new MeshBuilder();
            boss.Sphere(V(-0.42f, 0.62f, 0.05f), new Vector3(0.04f, 0.07f, 0.07f), 8, 5);
            Part(kit, "Shield boss", boss, "gold");

            gc.body = body; gc.neck = neck; gc.legL = legL; gc.legR = legR; gc.spear = spearArm;
            return root;
        }

        static Transform Leg(Transform body, float s)
        {
            var hip = Pivot(body, s < 0 ? "Left leg" : "Right leg", V(s * 0.12f, 0.38f, 0.02f));
            var leg = new MeshBuilder();
            leg.Beam(V(0, 0, 0), V(0, -0.37f, 0.02f), 0.05f, 0.05f);
            foreach (float yaw in new[] { -30f, 0f, 30f })
                leg.Beam(V(0, -0.37f, 0.02f), V(0, -0.37f, 0.02f) + Quaternion.Euler(0, yaw, 0) * V(0, -0.01f, 0.15f), 0.03f, 0.025f);
            Part(hip, "Leg", leg, "beak");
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

    /// <summary>Stand post or march a route; face and challenge the warlock when he comes close.</summary>
    public class GuardChicken : MonoBehaviour
    {
        public Transform body, neck, legL, legR, spear;
        public int seed;
        Vector2[] route;
        int next = 1;
        float pause, clock, postYaw, alert, nextCluck;
        // Startled by a spell: drop all dignity, flap and run, then march back to post.
        float flee, hop, hopV, baseY = float.NaN;
        Vector3 fleeDir;
        public static readonly System.Collections.Generic.List<GuardChicken> All = new System.Collections.Generic.List<GuardChicken>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Vector3 post;
        public void Init(Vector2[] patrol) { route = patrol; postYaw = transform.eulerAngles.y; clock = seed * 1.3f; post = transform.position; }

        public void Startle(Vector3 from, float strength)
        {
            Vector3 d = transform.position - from; d.y = 0f;
            fleeDir = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * (d.sqrMagnitude > 0.01f ? d.normalized : -transform.forward);
            flee = 1.5f + strength;
            hopV = 4f + strength * 2f;
            Sfx.Play("cluck", transform.position, 0.7f, 0.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            if (clock > nextCluck) { if (nextCluck > 0f) Sfx.Play("cluck", transform.position + Vector3.up, 0.3f, 0.75f, 28f); nextCluck = clock + Random.Range(8f, 26f); }
            bool walking = false;
            if (float.IsNaN(baseY)) baseY = transform.position.y;
            if (flee > 0f || hop > 0f)
            {
                flee -= dt;
                hopV -= 18f * dt;
                hop = Mathf.Max(0f, hop + hopV * dt);
                if (hop <= 0f) hopV = flee > 0f ? 3f : 0f;
                var fp = transform.position;
                if (flee > 0f)
                {
                    fp += fleeDir * 6f * dt;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fleeDir), 500f * dt);
                }
                fp.y = baseY + hop;
                transform.position = fp;
                float panic = Mathf.Sin(clock * 30f);
                if (legL) legL.localRotation = Quaternion.Euler(panic * 50f, 0, 0);
                if (legR) legR.localRotation = Quaternion.Euler(-panic * 50f, 0, 0);
                if (neck) neck.localRotation = Quaternion.Euler(-20f + panic * 15f, panic * 30f, 0);
                if (spear) spear.localRotation = Quaternion.Euler(-60f + panic * 40f, 0, panic * 30f);   // flailing
                return;
            }

            // Is the warlock close? (The camera stands in for him.)
            Vector3 toCam = Vector3.zero;
            bool near = false;
            if (Look.Cam)
            {
                toCam = Look.Cam.transform.position - transform.position; toCam.y = 0f;
                near = toCam.magnitude < 6f && Mathf.Abs(Look.Cam.transform.position.y - transform.position.y) < 6f;
            }
            alert = Mathf.MoveTowards(alert, near ? 1f : 0f, dt * 3f);

            if (near && toCam.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toCam), 240f * dt);
            else if (route != null && route.Length > 1)
            {
                if (pause > 0f) pause -= dt;
                else
                {
                    Vector2 here = new Vector2(transform.position.x, -transform.position.z);
                    Vector2 to = route[next] - here;
                    if (to.magnitude < 0.2f) { next = (next + 1) % route.Length; pause = 1.2f; }
                    else
                    {
                        walking = true;
                        Vector3 dir = new Vector3(to.x, 0, -to.y).normalized;
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 200f * dt);
                        transform.position += transform.forward * 1.3f * dt;
                    }
                }
            }
            else
            {
                // Back to post after a fright, then face the way the post faces.
                Vector3 back = post - transform.position; back.y = 0f;
                if (back.magnitude > 0.25f)
                {
                    walking = true;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(back), 200f * dt);
                    transform.position += transform.forward * 1.3f * dt;
                }
                else transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, postYaw, 0), 90f * dt);
            }

            // Marching legs and a proud bob; on post, a sharp look left and right now and then.
            float march = walking ? Mathf.Sin(clock * 9f) : 0f;
            if (legL) legL.localRotation = Quaternion.Euler(march * 35f, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-march * 35f, 0, 0);
            if (body) body.localPosition = new Vector3(0, walking ? Mathf.Abs(march) * 0.04f : 0f, 0);
            float glance = !walking && alert < 0.5f ? Mathf.Round(Mathf.Sin(clock * 0.6f) * 1.4f) * 30f : 0f;
            if (neck) neck.localRotation = Quaternion.Euler(walking ? Mathf.Sin(clock * 9f) * 10f : -alert * 10f, glance, 0);
            // Spear upright on post, sloped on the march, levelled forward when challenging.
            if (spear) spear.localRotation = Quaternion.Euler(walking ? -15f : 0f, 0, 0) * Quaternion.Euler(alert * 70f, 0, 0);
        }
    }
}
