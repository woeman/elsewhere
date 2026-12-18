using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Code-drawn stand-in people, each waiting for a Meshy model: Dart the Ranger practising at the range,
    /// the archer guard on the main tower top, and the Slavic fellow taking it easy on the longship jetty.
    /// One figure builder (jointed: hips and knees, shoulders and elbows, neck) dressed per person, one idle
    /// animator, and a loader that swaps in a model from Resources/Models/&lt;Name&gt;/&lt;Name&gt; if it's there.
    /// Each has a capsule collider; the parts ride inside it.
    /// </summary>
    public static class Folk
    {
        public enum Style { Ranger, TowerGuard, Slav }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Make(Transform parent)
        {
            // Dart the Ranger: his own lane at the north end of the range, shooting at his own butt.
            float x = 64f, z = 61f, g = HavenIsle.Height(x, z);
            var dart = One(parent, "Dart the Ranger (stand-in)", Style.Ranger, Build.U(x, g, z), Build.U(80f, 0, 61f), "DartTheRanger");
            var butt = Build.U(80f, HavenIsle.Height(80f, 61f) + 1.35f, 61f);
            dart.target = butt;
            dart.mode = FolkIdle.Mode.Shoot;
            RangeButt(parent, 80f, 61f);

            // The archer guard on the main tower top, watching the land north of the castle.
            const float top = 33.7f;
            var guard = One(parent, "Tower archer guard (stand-in)", Style.TowerGuard, Build.U(7.9f, top, -129f), Build.U(7.9f, top, -160f), "TowerArcher");
            guard.mode = FolkIdle.Mode.Watch;

            // The Slavic fellow, sitting on a crate on the jetty near the longship's berth.
            if (Longship.JettyReady)
            {
                var seat = Longship.OnJetty(Longship.JettyEnd - 14f, -1.0f, 1.3f);
                var sea = Longship.OnJetty(Longship.JettyEnd - 14f, -12f, 1.3f);
                var crate = new MeshBuilder();
                crate.Slab(-0.3f, 0.3f, -0.3f, 0.3f, 0f, 0.48f);
                Build.Piece(parent, "Jetty crate", crate, "darkwood", seat, Quaternion.LookRotation(sea - seat), null);
                var slav = One(parent, "Slavic fellow (stand-in)", Style.Slav, seat + V(0, 0.48f, 0), sea, "Slavic");
                slav.mode = FolkIdle.Mode.Sit;
            }
        }

        static void RangeButt(Transform parent, float x, float z)
        {
            // Dart's own butt, a big straw boss on a stand (solid; his arrows stick in it).
            float g = HavenIsle.Height(x, z);
            var mb = new MeshBuilder();
            mb.Lathe(V(0.4f, 0, 0), Quaternion.Euler(0, 0, 90), Vector3.one,
                new[] { new Vector2(0f, 0f), new Vector2(0.7f, 0f), new Vector2(0.75f, 0.06f), new Vector2(0.75f, 0.38f), new Vector2(0f, 0.4f) }, 20);
            Build.Piece(parent, "Dart's butt", mb, "wheat", Build.U(x, g + 1.35f, z), Quaternion.identity, null);
            var mark = new MeshBuilder();
            for (int k = 0; k < 16; k++)
            {
                float a0 = k / 16f * Mathf.PI * 2f, a1 = (k + 1) / 16f * Mathf.PI * 2f;
                mark.TriBoth(V(-0.01f, 0, 0), V(-0.01f, Mathf.Sin(a0) * 0.2f, Mathf.Cos(a0) * 0.2f), V(-0.01f, Mathf.Sin(a1) * 0.2f, Mathf.Cos(a1) * 0.2f));
            }
            Build.Piece(parent, "Dart's mark", mark, "gold", Build.U(x, g + 1.35f, z), Quaternion.identity, "paint");
            var stand = new MeshBuilder();
            stand.Beam(Build.U(x + 0.2f, g - 0.2f, z - 0.6f), Build.U(x + 0.3f, g + 2f, z - 0.4f), 0.1f, 0.1f);
            stand.Beam(Build.U(x + 0.2f, g - 0.2f, z + 0.6f), Build.U(x + 0.3f, g + 2f, z + 0.4f), 0.1f, 0.1f);
            Build.Solid(parent, "Dart's butt stand", stand, "darkwood");
        }

        static FolkIdle One(Transform parent, string name, Style style, Vector3 at, Vector3 facing, string model)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var flat = facing - at; flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(flat);
            root.layer = 2; // arrows and the camera look past people
            var col = root.AddComponent<CapsuleCollider>();
            col.center = V(0, style == Style.Slav ? 0.45f : 0.9f, 0);
            col.radius = 0.32f;
            col.height = style == Style.Slav ? 1.1f : 1.8f;

            var body = Pivot(root.transform, "Stand-in", Vector3.zero);
            var idle = root.AddComponent<FolkIdle>();
            Dress(body, style, idle);
            idle.rest = root.transform.rotation;
            if (TryModel(root.transform, model, style == Style.Slav ? 1.25f : 1.82f)) { body.gameObject.SetActive(false); idle.modelOnly = true; }
            return idle;
        }

        /// <summary>The figure: legs, torso, arms, head, then each person's clothes and kit.</summary>
        static void Dress(Transform t, Style s, FolkIdle a)
        {
            string top = s == Style.Ranger ? "hide" : s == Style.TowerGuard ? "iron" : "apron";
            string legs = s == Style.Ranger ? "darkwood" : s == Style.TowerGuard ? "iron" : "dress";
            string boots = "hide";

            a.hipL = Pivot(t, "Hip L", V(-0.11f, 0.92f, 0)); a.hipR = Pivot(t, "Hip R", V(0.11f, 0.92f, 0));
            foreach (var hip in new[] { a.hipL, a.hipR })
            {
                var th = new MeshBuilder(); th.Tapered(V(0, -0.46f, 0), 0.065f, 0.085f, 0.46f, 8);
                Part(hip, "Thigh", th, legs);
                var knee = Pivot(hip, "Knee", V(0, -0.46f, 0));
                var sh = new MeshBuilder(); sh.Tapered(V(0, -0.44f, 0), 0.055f, 0.065f, 0.44f, 8);
                Part(knee, "Shin", sh, legs);
                var bt = new MeshBuilder(); bt.Tapered(V(0, -0.46f, 0), 0.075f, 0.07f, 0.2f, 8); bt.Sphere(V(0, -0.43f, 0.07f), V(0.07f, 0.05f, 0.12f), 7, 4);
                Part(knee, "Boot", bt, boots);
                if (hip == a.hipL) a.kneeL = knee; else a.kneeR = knee;
            }

            a.torso = Pivot(t, "Torso", V(0, 0.9f, 0));
            var torso = new MeshBuilder();
            torso.Lathe(Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.19f, 0.2f), new Vector2(0.21f, 0.48f), new Vector2(0.15f, 0.6f), new Vector2(0f, 0.62f) }, 12);
            Part(a.torso, "Body", torso, top);
            var belt = new MeshBuilder(); belt.Torus(V(0, 0.06f, 0), 0.175f, 0.03f, 14, 4);
            Part(a.torso, "Belt", belt, s == Style.Slav ? "barnred" : "darkwood");

            a.neck = Pivot(a.torso, "Neck", V(0, 0.62f, 0));
            var head = new MeshBuilder(); head.Sphere(V(0, 0.15f, 0.01f), V(0.11f, 0.13f, 0.12f), 10, 7);
            Part(a.neck, "Head", head, "skin");
            var nose = new MeshBuilder(); nose.Sphere(V(0, 0.13f, 0.12f), V(0.025f, 0.035f, 0.03f), 5, 3);
            Part(a.neck, "Nose", nose, "skin");
            var eyes = new MeshBuilder(); foreach (float e in new[] { -0.042f, 0.042f }) eyes.Sphere(V(e, 0.17f, 0.11f), 0.016f, 5, 3);
            Part(a.neck, "Eyes", eyes, "pupil");

            a.shL = Pivot(a.torso, "Shoulder L", V(-0.25f, 0.54f, 0)); a.shR = Pivot(a.torso, "Shoulder R", V(0.25f, 0.54f, 0));
            foreach (var sh in new[] { a.shL, a.shR })
            {
                var up = new MeshBuilder(); up.Tapered(V(0, -0.32f, 0), 0.05f, 0.065f, 0.32f, 8);
                Part(sh, "Upper arm", up, top);
                var el = Pivot(sh, "Elbow", V(0, -0.32f, 0));
                var fo = new MeshBuilder(); fo.Tapered(V(0, -0.28f, 0), 0.042f, 0.05f, 0.28f, 8);
                Part(el, "Forearm", fo, s == Style.Slav ? "apron" : s == Style.Ranger ? "hide" : "iron");
                var hand = new MeshBuilder(); hand.Sphere(V(0, -0.32f, 0), V(0.045f, 0.06f, 0.04f), 6, 4);
                Part(el, "Hand", hand, s == Style.TowerGuard ? "iron" : "skin");
                if (sh == a.shL) a.elL = el; else a.elR = el;
            }

            switch (s)
            {
                case Style.Ranger:
                    {
                        // Deep green hood and cloak, leather jerkin, quiver on the back, a longbow.
                        var hood = new MeshBuilder();
                        hood.Sphere(V(0, 0.17f, -0.01f), V(0.145f, 0.165f, 0.155f), 10, 6);
                        hood.Cone(V(0, 0.24f, -0.1f), 0.1f, 0.22f, 8);
                        Part(a.neck, "Hood", hood, "pine");
                        var cloak = new MeshBuilder();
                        for (int i = 0; i < 6; i++)
                        {
                            float a0 = Mathf.PI * (0.15f + 0.7f * i / 6f) + Mathf.PI, a1 = Mathf.PI * (0.15f + 0.7f * (i + 1) / 6f) + Mathf.PI;
                            Vector3 t0 = V(Mathf.Cos(a0) * 0.2f, 0.58f, Mathf.Sin(a0) * 0.18f), t1 = V(Mathf.Cos(a1) * 0.2f, 0.58f, Mathf.Sin(a1) * 0.18f);
                            Vector3 b0 = V(Mathf.Cos(a0) * 0.33f, -0.55f, Mathf.Sin(a0) * 0.3f - 0.06f), b1 = V(Mathf.Cos(a1) * 0.33f, -0.55f, Mathf.Sin(a1) * 0.3f - 0.06f);
                            cloak.TriBoth(t0, b0, b1); cloak.TriBoth(t0, b1, t1);
                        }
                        Part(a.torso, "Cloak", cloak, "pine");
                        var quiver = new MeshBuilder();
                        quiver.Beam(V(-0.12f, 0.05f, -0.2f), V(0.14f, 0.62f, -0.23f), 0.13f, 0.11f);
                        for (int i = 0; i < 5; i++) quiver.Beam(V(0.11f + i * 0.012f, 0.6f, -0.23f), V(0.13f + i * 0.015f, 0.8f, -0.22f), 0.03f, 0.008f);
                        Part(a.torso, "Quiver", quiver, "hide");
                        a.bow = LongBow(a.elL, 1.0f);
                        break;
                    }
                case Style.TowerGuard:
                    {
                        // Gleaming white tabard with a gold border, a polished helm with a plume, a longbow.
                        var tab = new MeshBuilder();
                        tab.Slab(-0.17f, 0.17f, 0.2f, 0.225f, -0.35f, 0.52f);
                        tab.Slab(-0.17f, 0.17f, -0.225f, -0.2f, -0.35f, 0.52f);
                        Part(a.torso, "Tabard", tab, "apron");
                        var trim = new MeshBuilder();
                        trim.Slab(-0.03f, 0.03f, 0.226f, 0.232f, -0.3f, 0.45f);
                        trim.Slab(-0.12f, 0.12f, 0.226f, 0.232f, 0.2f, 0.26f);
                        Part(a.torso, "Gold cross", trim, "gold");
                        var helm = new MeshBuilder();
                        helm.Sphere(V(0, 0.19f, 0), V(0.135f, 0.12f, 0.14f), 10, 5);
                        helm.Ring(V(0, 0.13f, 0), 0.15f, 0.12f, 0.03f, 12);
                        helm.Slab(-0.012f, 0.012f, 0.1f, 0.16f, 0.06f, 0.2f);
                        Part(a.neck, "Helm", helm, "iron");
                        var plume = new MeshBuilder();
                        plume.Sphere(V(0, 0.33f, -0.04f), V(0.03f, 0.08f, 0.12f), 6, 4);
                        Part(a.neck, "Plume", plume, "apron");
                        var cape = new MeshBuilder();
                        cape.TriBoth(V(-0.2f, 0.55f, -0.17f), V(-0.3f, -0.5f, -0.28f), V(0.3f, -0.5f, -0.28f));
                        cape.TriBoth(V(-0.2f, 0.55f, -0.17f), V(0.3f, -0.5f, -0.28f), V(0.2f, 0.55f, -0.17f));
                        Part(a.torso, "Cape", cape, "apron");
                        a.bow = LongBow(a.elL, 1.0f);
                        break;
                    }
                case Style.Slav:
                    {
                        // Embroidered linen shirt, red sash, fur hat, a big beard, and a pipe.
                        var band = new MeshBuilder();
                        band.Torus(V(0, 0.5f, 0), 0.185f, 0.022f, 14, 4);
                        band.Slab(-0.03f, 0.03f, 0.19f, 0.205f, 0.25f, 0.55f);
                        Part(a.torso, "Embroidery", band, "barnred");
                        var hat = new MeshBuilder();
                        hat.Tapered(V(0, 0.21f, 0), 0.14f, 0.15f, 0.16f, 12);
                        hat.Sphere(V(0, 0.37f, 0), V(0.15f, 0.03f, 0.15f), 10, 3);
                        Part(a.neck, "Fur hat", hat, "wool");
                        var beard = new MeshBuilder();
                        beard.Sphere(V(0, 0.06f, 0.07f), V(0.1f, 0.12f, 0.07f), 8, 5);
                        beard.Sphere(V(0, 0.115f, 0.11f), V(0.07f, 0.02f, 0.025f), 6, 3);
                        Part(a.neck, "Beard", beard, "hair");
                        var pipe = new MeshBuilder();
                        pipe.Beam(V(0, -0.33f, 0.02f), V(0, -0.33f, 0.18f), 0.018f, 0.018f);
                        pipe.Tapered(V(0, -0.36f, 0.18f), 0.03f, 0.035f, 0.07f, 6);
                        Part(a.elR, "Pipe", pipe, "darkwood");
                        a.smokeFrom = Pivot(a.elR, "Pipe bowl", V(0, -0.28f, 0.18f));
                        break;
                    }
            }
        }

        /// <summary>A longbow held in the left hand, limbs up and down, string towards the body.</summary>
        static Transform LongBow(Transform hand, float s)
        {
            var bow = Pivot(hand, "Longbow", V(0, -0.32f, 0.02f));
            var limb = new MeshBuilder();
            Vector3 prev = default;
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f * 2f - 1f;
                var p = V(0, t * 0.85f * s, 0.12f * (1f - t * t) * s);
                if (i > 0) limb.Beam(prev, p, 0.035f, 0.03f);
                prev = p;
            }
            Part(bow, "Limbs", limb, "darkwood");
            var str = new MeshBuilder(); str.Beam(V(0, -0.84f * s, 0), V(0, 0.84f * s, 0), 0.007f, 0.007f);
            Part(bow, "String", str, "rope");
            return bow;
        }

        /// <summary>Swaps in a Meshy model from Resources/Models/&lt;name&gt;/&lt;name&gt; (FBX or GLB) if one is there.</summary>
        static bool TryModel(Transform root, string name, float height)
        {
            GameObject prefab = null;
            try { prefab = Resources.Load<GameObject>("Models/" + name + "/" + name); } catch { }
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab);
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) { Object.Destroy(go); return false; }
            Texture2D tex = null;
            try { tex = Resources.Load<Texture2D>("Models/" + name + "/" + name + "_texture"); } catch { }
            if (tex) { var m = Mats.Textured(name, tex, 0.2f); foreach (var rd in rends) rd.sharedMaterial = m; }
            var holder = Pivot(root, "Model", Vector3.zero);
            go.transform.SetParent(holder, false);
            Bounds b = Measure(rends);
            if (b.size.y < b.size.z * 0.8f) { go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); b = Measure(rends); }
            holder.localScale = Vector3.one * (b.size.y > 0.01f ? height / b.size.y : 1f);
            b = Measure(rends);
            holder.position += root.position - new Vector3(b.center.x, b.min.y, b.center.z);
            return true;
        }

        static Bounds Measure(Renderer[] rends)
        {
            Bounds b = rends[0].bounds;
            foreach (var rd in rends) b.Encapsulate(rd.bounds);
            return b;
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
            go.layer = 2;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
        }
    }

    /// <summary>Breathing, glancing at the warlock, and each person's own business: shooting, watching, sitting with a pipe.</summary>
    public class FolkIdle : MonoBehaviour
    {
        public enum Mode { Shoot, Watch, Sit }
        public Mode mode;
        public Transform hipL, hipR, kneeL, kneeR, torso, neck, shL, shR, elL, elR, bow, smokeFrom;
        public Vector3 target;
        public Quaternion rest;
        public bool modelOnly;
        float clock, seed;
        bool loosed;
        Transform[] puffs;
        int puff;

        void Start()
        {
            seed = Random.Range(0f, 10f);
            clock = seed;
            if (mode == Mode.Sit && smokeFrom)
            {
                puffs = new Transform[6];
                for (int i = 0; i < puffs.Length; i++)
                {
                    var mb = new MeshBuilder(); mb.Sphere(Vector3.zero, 0.05f, 6, 4);
                    var go = Build.Piece(transform, "Pipe smoke", mb, "foam", transform.position, Quaternion.identity, "smoke");
                    go.layer = 2;
                    go.SetActive(false);
                    puffs[i] = go.transform;
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            if (modelOnly) { LookAtPlayer(0f); return; }
            if (torso) torso.localScale = new Vector3(1f, 1f + Mathf.Sin(clock * 1.7f) * 0.012f, 1f + Mathf.Sin(clock * 1.7f) * 0.02f);
            switch (mode)
            {
                case Mode.Shoot: Shoot(); break;
                case Mode.Watch: Watch(); break;
                case Mode.Sit: Sit(dt); break;
            }
        }

        void LookAtPlayer(float otherwise)
        {
            if (!neck) return;
            var cam = Camera.main;
            float yaw = otherwise;
            if (cam)
            {
                var d = transform.InverseTransformVector(cam.transform.position - neck.position);
                if (d.magnitude < 9f && d.z > 0f) yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60f, 60f);
            }
            neck.localRotation = Quaternion.Slerp(neck.localRotation, Quaternion.Euler(0f, yaw, 0f), 3f * Time.deltaTime);
        }

        /// <summary>Nock, draw, hold, loose, pause: one arrow every five seconds or so.</summary>
        void Shoot()
        {
            const float cycle = 5.2f;
            float t = (clock % cycle) / cycle;
            if (t < 0.05f) loosed = false;
            // Stand side-on to the target: the body turns, bow arm out towards it.
            float draw = t < 0.2f ? t / 0.2f : t < 0.55f ? 1f : t < 0.6f ? 1f - (t - 0.55f) / 0.05f : 0f;
            float raise = t < 0.15f ? t / 0.15f : t < 0.7f ? 1f : Mathf.Max(0f, 1f - (t - 0.7f) / 0.15f);
            if (torso) torso.localRotation = Quaternion.Euler(0f, -70f * raise, 0f);
            if (neck) neck.localRotation = Quaternion.Euler(0f, 70f * raise, 0f);
            if (shL) shL.localRotation = Quaternion.Euler(-90f * raise, 0f, -20f * raise);
            if (elL) elL.localRotation = Quaternion.Euler(0f, 0f, 0f);
            if (shR) shR.localRotation = Quaternion.Euler(-90f * raise, 0f, 60f * raise);
            if (elR) elR.localRotation = Quaternion.Euler(0f, -120f * draw * raise, 0f);
            if (bow) bow.localRotation = Quaternion.Euler(0f, 90f, 0f);
            if (!loosed && t >= 0.55f)
            {
                loosed = true;
                Vector3 from = bow ? bow.position : transform.position + Vector3.up * 1.4f;
                Vector3 to = target + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.2f, 0.25f), Random.Range(-0.25f, 0.25f));
                Vector3 d = to - from;
                float speed = 42f, time = d.magnitude / speed;
                Vector3 v = d / time + Vector3.up * (9.81f * 0.55f * time * 0.5f);
                Arrow.Loose(from + d.normalized * 0.4f, v, false);
            }
        }

        /// <summary>Turns slowly along the parapet, scanning; now and then raises the bow at something far off.</summary>
        void Watch()
        {
            float scan = Mathf.Sin(clock * 0.18f) * 55f + Mathf.Sin(clock * 0.47f) * 10f;
            transform.rotation = rest * Quaternion.Euler(0f, scan, 0f);
            float t = (clock % 23f) / 23f;
            float raise = t > 0.7f && t < 0.9f ? Mathf.Sin((t - 0.7f) / 0.2f * Mathf.PI) : 0f;
            if (shL) shL.localRotation = Quaternion.Euler(-85f * raise, 0f, -10f * raise);
            if (shR) shR.localRotation = Quaternion.Euler(-80f * raise, 0f, 50f * raise);
            if (elR) elR.localRotation = Quaternion.Euler(0f, -110f * raise, 0f);
            if (torso) torso.localRotation = Quaternion.Euler(0f, -60f * raise, 0f);
            if (bow) bow.localRotation = Quaternion.Euler(0f, 90f * raise, 0f);
            LookAtPlayer(60f * raise);
        }

        /// <summary>Sits on his crate, feet out, now and then a puff on the pipe and a glance at the warlock.</summary>
        void Sit(float dt)
        {
            if (hipL) hipL.localRotation = Quaternion.Euler(-82f, 0f, -6f);
            if (hipR) hipR.localRotation = Quaternion.Euler(-82f, 0f, 6f);
            if (kneeL) kneeL.localRotation = Quaternion.Euler(70f, 0f, 0f);
            if (kneeR) kneeR.localRotation = Quaternion.Euler(76f, 0f, 0f);
            if (torso) torso.localPosition = new Vector3(0f, 0.04f, 0f);
            if (hipL) hipL.localPosition = new Vector3(-0.11f, 0.06f, 0f);
            if (hipR) hipR.localPosition = new Vector3(0.11f, 0.06f, 0f);
            if (torso) torso.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            if (shL) shL.localRotation = Quaternion.Euler(-35f, 0f, -8f);
            if (elL) elL.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            float t = (clock % 9f) / 9f;
            float lift = t > 0.6f && t < 0.85f ? Mathf.Sin((t - 0.6f) / 0.25f * Mathf.PI) : 0f;
            if (shR) shR.localRotation = Quaternion.Euler(-30f - 45f * lift, 0f, 10f);
            if (elR) elR.localRotation = Quaternion.Euler(-60f - 70f * lift, 0f, 0f);
            LookAtPlayer(Mathf.Sin(clock * 0.2f) * 25f);
            if (puffs != null)
            {
                if (lift > 0.95f && Random.value < dt * 6f && smokeFrom)
                {
                    var p = puffs[puff++ % puffs.Length];
                    p.position = smokeFrom.position;
                    p.localScale = Vector3.one;
                    p.gameObject.SetActive(true);
                }
                foreach (var p in puffs)
                {
                    if (!p.gameObject.activeSelf) continue;
                    p.position += new Vector3(0.12f, 0.35f, 0.05f) * dt;
                    p.localScale += Vector3.one * dt * 1.4f;
                    if (p.localScale.x > 3.5f) p.gameObject.SetActive(false);
                }
            }
        }
    }
}
