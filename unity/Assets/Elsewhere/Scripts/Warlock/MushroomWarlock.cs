using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The player's warlock in buffoon mode (Will, 18 Dec 2026): "the entire body ... an isosceles spherical
    /// cone triangle thing", "a big bulbous circular head", "a mushroom style hat", "a massive stupid smile
    /// plastered on the guy's face", and "make him look like a total buffoon". So: an oversized, lopsided,
    /// drooping mushroom hat, mismatched googly eyes that jiggle, a huge toothy grin with buck teeth, a
    /// bulb nose, rosy cheeks and a waddle when he walks. Built in code, no colliders (the
    /// CharacterController is the body). Faces +z; feet at y 0.
    /// </summary>
    public static class MushroomWarlock
    {
        const float HeadY = 1.42f, HeadR = 0.46f;

        public static GameObject Make(Transform parent) => Make(parent, out _);

        public static GameObject Make(Transform parent, out WarlockWings wingRig)
        {
            var root = new GameObject("Buffoon warlock");
            root.transform.SetParent(parent, false);
            root.AddComponent<Passable>().why = "the warlock (CharacterController is the body)";

            // Everything that waddles hangs off one pivot at the feet.
            var body = new GameObject("Waddle");
            body.transform.SetParent(root.transform, false);

            // Body: a tall isosceles cone with a rounded, slightly too-wide base.
            var cone = new MeshBuilder();
            cone.Lathe(Vector3.zero, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(0.55f, 0.05f), new Vector2(0.58f, 0.15f),
                new Vector2(0.54f, 0.28f), new Vector2(0.38f, 0.62f), new Vector2(0.22f, 0.94f),
                new Vector2(0.14f, 1.08f), new Vector2(0.10f, 1.14f), new Vector2(0f, 1.16f)
            }, 24);
            Part(body, "Body", cone, "robe");
            var hem = new MeshBuilder();
            hem.Torus(new Vector3(0, 0.13f, 0), 0.575f, 0.04f, 24, 5);
            Part(body, "Hem", hem, "gold");
            // Three silly buttons down the front.
            var buttons = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                float y = 0.42f + i * 0.2f, r = Mathf.Lerp(0.47f, 0.31f, (y - 0.28f) / 0.34f) - 0.04f;
                buttons.Sphere(new Vector3(0, y, r + 0.03f), new Vector3(0.05f, 0.05f, 0.03f), 8, 5);
            }
            Part(body, "Buttons", buttons, "gold");

            // Head: big, round, sat on the cone's point.
            var head = new MeshBuilder();
            head.Sphere(new Vector3(0, HeadY, 0), HeadR, 20, 14);
            Part(body, "Head", head, "skin");

            // Mismatched googly eyes: a big left one and a little right one, set unevenly.
            MakeEye(body, "Left eye", OnHead(-25f, 16f, 0.93f), 0.135f, new Vector2(0.035f, 0.02f));
            MakeEye(body, "Right eye", OnHead(23f, 9f, 0.95f), 0.085f, new Vector2(-0.025f, -0.012f));

            // Bulb nose and big rosy cheeks.
            var nose = new MeshBuilder();
            nose.Sphere(OnHead(0f, -3f, 1.02f), new Vector3(0.1f, 0.085f, 0.09f), 12, 8);
            Part(body, "Nose", nose, "nose");
            var cheeks = new MeshBuilder();
            foreach (float side in new[] { -1f, 1f })
                cheeks.Sphere(OnHead(side * 50f, -10f, 0.97f), new Vector3(0.11f, 0.07f, 0.05f), 10, 6);
            Part(body, "Cheeks", cheeks, "blush");

            // The grin: a huge dark crescent from cheek to cheek, a row of teeth along the top,
            // two enormous buck teeth, and dimples at the corners.
            var mouth = new MeshBuilder();
            var teeth = new MeshBuilder();
            const int n = 30;
            const float yawMax = 74f;
            for (int i = 0; i < n; i++)
            {
                float t0 = -1f + 2f * i / n, t1 = -1f + 2f * (i + 1) / n;
                Vector3 u0 = OnHead(t0 * yawMax, Upper(t0), 1.004f), u1 = OnHead(t1 * yawMax, Upper(t1), 1.004f);
                Vector3 l0 = OnHead(t0 * yawMax, Lower(t0), 1.004f), l1 = OnHead(t1 * yawMax, Lower(t1), 1.004f);
                mouth.TriBoth(u0, l0, l1);
                mouth.TriBoth(u0, l1, u1);
                if (Mathf.Abs(t0) < 0.88f && Mathf.Abs(t1) < 0.88f)
                {
                    Vector3 a0 = OnHead(t0 * yawMax, Upper(t0) - 0.5f, 1.012f), a1 = OnHead(t1 * yawMax, Upper(t1) - 0.5f, 1.012f);
                    Vector3 b0 = OnHead(t0 * yawMax, Upper(t0) - 6f, 1.012f), b1 = OnHead(t1 * yawMax, Upper(t1) - 6f, 1.012f);
                    teeth.TriBoth(a0, b0, b1);
                    teeth.TriBoth(a0, b1, a1);
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                // Buck teeth, a little crooked.
                Vector3 top = OnHead(side * 5.5f, Upper(0f) - 1f, 1.02f);
                teeth.Sphere(top + new Vector3(0, -0.065f + side * 0.008f, 0.01f), new Vector3(0.045f, 0.075f, 0.022f), 8, 6);
                mouth.Sphere(OnHead(side * (yawMax + 4f), Upper(1f) + 2f, 0.99f), new Vector3(0.028f, 0.028f, 0.02f), 6, 4);
            }
            Part(body, "Grin", mouth, "mouth");
            Part(body, "Teeth", teeth, "teeth");

            // The hat: an oversized mushroom cap, jammed on crooked, its rim drooping over one ear.
            var hat = new GameObject("Hat");
            hat.transform.SetParent(body.transform, false);
            hat.transform.localPosition = new Vector3(0.06f, HeadY + HeadR * 0.55f, -0.03f);
            hat.transform.localRotation = Quaternion.Euler(-8f, 0f, -16f);
            var cap = new MeshBuilder();
            cap.Lathe(Vector3.zero, new[]
            {
                new Vector2(0.98f, -0.30f), new Vector2(1.10f, -0.14f), new Vector2(1.12f, 0.02f),
                new Vector2(1.02f, 0.22f), new Vector2(0.80f, 0.42f), new Vector2(0.48f, 0.56f), new Vector2(0f, 0.62f)
            }, 32);
            Part(hat, "Cap", cap, "capred");
            var gills = new MeshBuilder();
            gills.Lathe(Vector3.zero, new[] { new Vector2(0f, 0.04f), new Vector2(0.5f, 0f), new Vector2(0.98f, -0.30f) }, 32);
            for (int g = 0; g < 32; g++)
            {
                float a = g * Mathf.PI * 2f / 32f;
                gills.Beam(new Vector3(Mathf.Cos(a) * 0.46f, -0.005f, Mathf.Sin(a) * 0.46f),
                           new Vector3(Mathf.Cos(a) * 0.96f, -0.28f, Mathf.Sin(a) * 0.96f), 0.014f, 0.035f);
            }
            Part(hat, "Gills", gills, "gills");
            var spots = new MeshBuilder();
            var spotAt = new[] { (0f, 0.08f), (40f, 0.3f), (110f, 0.2f), (170f, 0.36f), (215f, 0.1f), (260f, 0.33f),
                                 (320f, 0.24f), (75f, 0.48f), (150f, 0.52f), (290f, 0.5f), (20f, 0.5f), (230f, 0.55f) };
            foreach (var (deg, h) in spotAt)
            {
                float a = deg * Mathf.Deg2Rad, r = CapRadiusAt(h);
                float s = 0.08f + 0.04f * Mathf.Sin(deg * 1.7f);
                spots.Sphere(new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), new Vector3(s, s * 0.45f, s), 8, 4);
            }
            Part(hat, "Cap spots", spots, "capspot");
            hat.AddComponent<HatFlop>();

            // A little glowing wisp that circles him (the old staff's orb, set free).
            var wisp = new GameObject("Wisp");
            wisp.transform.SetParent(root.transform, false);
            var wm = new MeshBuilder();
            wm.Sphere(Vector3.zero, 0.09f, 8, 5);
            Part(wisp, "Orb", wm, "orb");
            var l = wisp.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.35f, 1f, 0.6f); l.range = 5f; l.intensity = 1.2f;
            wisp.AddComponent<WispOrbit>();

            // Dragon wings on his back (Will: "I want them on the back of my warlock so that I can fly
            // myself"). Folded flat behind him until he flies. A stand-in until the Meshy wings arrive.
            wingRig = body.AddComponent<WarlockWings>();
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = new GameObject(s < 0 ? "Left wing" : "Right wing");
                wing.transform.SetParent(body.transform, false);
                wing.transform.localPosition = new Vector3(s * 0.1f, 0.92f, -0.2f);
                Vector3 elbow = new Vector3(s * 0.55f, 0.18f, -0.05f), wrist = new Vector3(s * 1.05f, 0.38f, 0.05f);
                var tips = new[]
                {
                    new Vector3(s * 1.85f, 0.22f, -0.15f), new Vector3(s * 1.6f, -0.12f, -0.5f),
                    new Vector3(s * 1.1f, -0.3f, -0.62f), new Vector3(s * 0.5f, -0.28f, -0.42f)
                };
                var bones = new MeshBuilder();
                bones.Beam(Vector3.zero, elbow, 0.07f, 0.07f);
                bones.Beam(elbow, wrist, 0.055f, 0.055f);
                for (int f = 0; f < 3; f++) bones.Beam(wrist, tips[f], 0.03f, 0.03f);
                bones.Cone(wrist, 0.035f, 0.14f, 5);
                Part(wing, "Bones", bones, "dragon");
                var skin = new MeshBuilder();
                skin.TriBoth(Vector3.zero, elbow, tips[3]);
                skin.TriBoth(elbow, wrist, tips[3]);
                skin.TriBoth(wrist, tips[2], tips[3]);
                skin.TriBoth(wrist, tips[1], tips[2]);
                skin.TriBoth(wrist, tips[0], tips[1]);
                Part(wing, "Membrane", skin, "wing");
                if (s < 0) wingRig.left = wing.transform; else wingRig.right = wing.transform;
            }

            body.AddComponent<Waddle>();
            return root;
        }

        static void MakeEye(GameObject body, string name, Vector3 centre, float r, Vector2 look)
        {
            var eye = new GameObject(name);
            eye.transform.SetParent(body.transform, false);
            eye.transform.localPosition = centre;
            // Turn the eye to face out from the head's centre.
            eye.transform.localRotation = Quaternion.LookRotation(centre - new Vector3(0, HeadY, 0));
            var white = new MeshBuilder();
            white.Sphere(Vector3.zero, new Vector3(r, r * 1.1f, r * 0.6f), 12, 8);
            Part(eye, "White", white, "teeth");
            var pupilGo = new GameObject("Pupil");
            pupilGo.transform.SetParent(eye.transform, false);
            var pupil = new MeshBuilder();
            pupil.Sphere(Vector3.zero, new Vector3(r * 0.42f, r * 0.42f, r * 0.2f), 10, 6);
            Part(pupilGo, "Pupil", pupil, "pupil");
            var g = pupilGo.AddComponent<GooglyPupil>();
            g.rest = new Vector3(look.x, look.y, r * 0.5f);
            g.range = r * 0.45f;
        }

        static float Upper(float t) => -13f + 8f * t * t;
        static float Lower(float t) => -42f + 35f * t * t;

        static Vector3 OnHead(float yawDeg, float pitchDeg, float k)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(p) * Mathf.Sin(y), Mathf.Sin(p), Mathf.Cos(p) * Mathf.Cos(y)) * (HeadR * k) + new Vector3(0, HeadY, 0);
        }

        static float CapRadiusAt(float h)
        {
            if (h <= 0.02f) return 1.12f;
            if (h <= 0.22f) return Mathf.Lerp(1.12f, 1.02f, (h - 0.02f) / 0.2f);
            if (h <= 0.42f) return Mathf.Lerp(1.02f, 0.80f, (h - 0.22f) / 0.2f);
            if (h <= 0.56f) return Mathf.Lerp(0.80f, 0.48f, (h - 0.42f) / 0.14f);
            return Mathf.Lerp(0.48f, 0f, (h - 0.56f) / 0.06f);
        }

        static GameObject Part(GameObject root, string name, MeshBuilder mb, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat);
            go.layer = 2;
            return go;
        }
    }

    /// <summary>Rocks side to side and bobs as he walks (by the player's speed), a gentle bob when standing.</summary>
    public class Waddle : MonoBehaviour
    {
        CharacterController cc;
        WarlockController ctl;
        float phase, speed, lean;
        void Start() { cc = GetComponentInParent<CharacterController>(); ctl = GetComponentInParent<WarlockController>(); }
        void Update()
        {
            if (ctl != null && ctl.Flying)
            {
                // In the air he leans into the flight and bobs with the wingbeats.
                lean = Mathf.Lerp(lean, 25f, Time.deltaTime * 4f);
                transform.localPosition = new Vector3(0, 0.35f + Mathf.Sin(Time.time * 7f) * 0.08f, 0);
                transform.localRotation = Quaternion.Euler(lean, 0, Mathf.Sin(Time.time * 1.7f) * 4f);
                return;
            }
            lean = 0f;
            float v = 0f;
            if (cc != null) { var h = cc.velocity; h.y = 0; v = h.magnitude; }
            speed = Mathf.Lerp(speed, Mathf.Min(v / 6.5f, 2.2f), Time.deltaTime * 6f);
            phase += Time.deltaTime * (2f + speed * 7f);
            float roll = Mathf.Sin(phase) * 9f * Mathf.Min(speed, 1.4f);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.09f * Mathf.Min(speed, 1.4f) + Mathf.Sin(Time.time * 2f) * 0.02f;
            transform.localPosition = new Vector3(0, bob, 0);
            transform.localRotation = Quaternion.Euler(-4f * Mathf.Min(speed, 1f), 0, roll);
        }
    }

    /// <summary>Folds the wings flat behind him, half opens them to glide, and beats them to fly.</summary>
    public class WarlockWings : MonoBehaviour
    {
        public Transform left, right;
        /// <summary>0 folded, 0.8 gliding, 1 flying.</summary>
        public float target;
        float open, beat;
        void Update()
        {
            open = Mathf.MoveTowards(open, target, Time.deltaTime * 3f);
            beat += Time.deltaTime * (target >= 1f ? 7f : 1.2f);
            float flap = target >= 1f ? Mathf.Sin(beat) * 38f : Mathf.Sin(beat) * 4f * open;
            float yaw = Mathf.Lerp(78f, 8f, open), roll = Mathf.Lerp(-20f, 10f, open) + flap;
            if (left) { left.localRotation = Quaternion.Euler(0, -yaw, -roll); left.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, open); }
            if (right) { right.localRotation = Quaternion.Euler(0, yaw, roll); right.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, open); }
        }
    }

    /// <summary>The hat lags behind the waddle and flops.</summary>
    public class HatFlop : MonoBehaviour
    {
        Quaternion rest; float t;
        void Start() => rest = transform.localRotation;
        void Update()
        {
            t += Time.deltaTime;
            transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(t * 3.1f) * 3f, 0, Mathf.Sin(t * 4.3f + 1f) * 5f);
        }
    }

    /// <summary>A googly pupil that rattles round inside its eye.</summary>
    public class GooglyPupil : MonoBehaviour
    {
        public Vector3 rest; public float range;
        Vector3 off, vel; Vector3 lastWorld;
        void Start() { lastWorld = transform.parent.position; transform.localPosition = rest; }
        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            Vector3 move = transform.parent.InverseTransformVector(transform.parent.position - lastWorld);
            lastWorld = transform.parent.position;
            vel += new Vector3(-move.x, -move.y, 0) * 40f;
            vel += new Vector3(0, -0.6f, 0) * dt;          // a little gravity
            vel += -off * 30f * dt;                        // springs back
            vel *= Mathf.Pow(0.02f, dt);
            off += vel * dt;
            Vector2 o = new Vector2(off.x, off.y);
            if (o.magnitude > range) { o = o.normalized * range; vel *= -0.5f; }
            off = new Vector3(o.x, o.y, 0);
            transform.localPosition = rest + off;
        }
    }

    /// <summary>The wisp circles the warlock's shoulders, bobbing.</summary>
    public class WispOrbit : MonoBehaviour
    {
        void Update()
        {
            float t = Time.time * 1.3f;
            transform.localPosition = new Vector3(Mathf.Cos(t) * 0.8f, 1.25f + Mathf.Sin(t * 2.1f) * 0.12f, Mathf.Sin(t) * 0.8f);
        }
    }
}
