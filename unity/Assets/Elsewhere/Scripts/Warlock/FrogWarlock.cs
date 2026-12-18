using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The player's warlock as a frog wizard (Will, 18 Dec 2026, on a call: "I want a frog with a wizard's
    /// cloak", with a frog-wizard sticker as a mood reference only). His face notes from the same call:
    /// no toothy grin, a small closed-mouth smile set high on the face, eyes looking straight ahead with
    /// heavy drooped lids, completely bloodshot whites, and no nose. So: a round, chunky frog with a pale
    /// belly and throat, eyes on bumps on top of the head, a purple cloak with gold stars tied at the
    /// throat, and a tall pointed wizard hat whose tip droops. Built in code, no colliders (the
    /// CharacterController is the body). Faces +z; feet at y 0. Shares Waddle, WarlockWings, HatFlop and
    /// WispOrbit with the old mushroom warlock (MushroomWarlock.cs), which is kept but not used.
    /// </summary>
    public static class FrogWarlock
    {
        // The head is a squashed ball sat on the body; the face is its +z side.
        static readonly Vector3 HeadC = new Vector3(0f, 1.18f, 0.06f);
        static readonly Vector3 HeadR = new Vector3(0.60f, 0.42f, 0.52f);
        const float EyeR = 0.15f;

        public static GameObject Make(Transform parent) => Make(parent, out _);

        public static GameObject Make(Transform parent, out WarlockWings wingRig)
        {
            var root = new GameObject("Frog warlock");
            root.transform.SetParent(parent, false);
            root.AddComponent<Passable>().why = "the warlock (CharacterController is the body)";

            var body = new GameObject("Waddle");
            body.transform.SetParent(root.transform, false);

            // Body, belly, head and throat.
            var skin = new MeshBuilder();
            skin.Sphere(new Vector3(0f, 0.62f, 0f), new Vector3(0.62f, 0.60f, 0.55f), 22, 12);
            skin.Sphere(HeadC, HeadR, 24, 12);
            // The bumps the eyes sit in.
            foreach (float s in new[] { -1f, 1f })
                skin.Sphere(new Vector3(s * 0.28f, 1.47f, 0.22f), new Vector3(0.2f, 0.19f, 0.2f), 14, 8);
            Part(body, "Frog", skin, "frog");
            var pale = new MeshBuilder();
            pale.Sphere(new Vector3(0f, 0.58f, 0.15f), new Vector3(0.50f, 0.48f, 0.45f), 20, 10);
            pale.Sphere(new Vector3(0f, 1.00f, 0.22f), new Vector3(0.42f, 0.19f, 0.39f), 18, 8);
            Part(body, "Belly and throat", pale, "froglight");

            // Eyes: bloodshot whites, dark pupils looking straight ahead, heavy lids drooping over the
            // top of each, lower at the outer corner.
            foreach (float s in new[] { -1f, 1f })
                MakeEye(body, s < 0 ? "Left eye" : "Right eye", new Vector3(s * 0.28f, 1.50f, 0.32f), s);

            // A small closed smile, set high on the face just under the eyes. No nose.
            var mouth = new MeshBuilder();
            const int n = 10;
            Vector3 prev = Face(-MouthYaw, MouthPitch(-1f), 1.0f);
            for (int i = 1; i <= n; i++)
            {
                float t = -1f + 2f * i / n;
                Vector3 p = Face(t * MouthYaw, MouthPitch(t), 1.0f);
                mouth.Beam(prev, p, 0.026f, 0.02f, (p - HeadC).normalized);
                prev = p;
            }
            foreach (float s in new[] { -1f, 1f })   // little upturned tucks at the corners
                mouth.Beam(Face(s * MouthYaw, MouthPitch(1f), 1.0f), Face(s * (MouthYaw + 2.4f), MouthPitch(1f) + 2.4f, 1.0f), 0.022f, 0.018f);
            Part(body, "Smile", mouth, "mouth");

            // Arms: short, held a little forward, with three round-tipped fingers.
            var limbs = new MeshBuilder();
            var pads = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 shoulder = new Vector3(s * 0.48f, 0.86f, 0.22f), elbow = new Vector3(s * 0.66f, 0.62f, 0.36f), hand = new Vector3(s * 0.58f, 0.46f, 0.52f);
                Limb(limbs, shoulder, elbow, 0.075f, 0.065f);
                Limb(limbs, elbow, hand, 0.065f, 0.055f);
                for (int f = -1; f <= 1; f++)
                {
                    Vector3 tip = hand + new Vector3(s * (0.04f + f * 0.07f), -0.11f + Mathf.Abs(f) * 0.03f, 0.10f - Mathf.Abs(f) * 0.03f);
                    Limb(limbs, hand, tip, 0.024f, 0.02f);
                    pads.Sphere(tip, 0.032f, 8, 5);
                }

                // Back legs folded at his sides, and long webbed feet flat on the ground.
                limbs.Sphere(new Vector3(s * 0.46f, 0.30f, -0.06f), new Vector3(0.22f, 0.25f, 0.38f), 14, 8);
                Vector3 heel = new Vector3(s * 0.44f, 0.05f, 0.10f);
                limbs.Sphere(heel, new Vector3(0.11f, 0.06f, 0.13f), 10, 5);
                var toes = new List<Vector3>();
                for (int f = 0; f < 4; f++)
                {
                    float a = (s > 0 ? 18f : -18f) + (f - 1.5f) * 17f * s;
                    Vector3 tip = heel + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.02f, 0.34f - Mathf.Abs(f - 1.5f) * 0.05f);
                    Limb(limbs, heel, tip, 0.026f, 0.02f);
                    pads.Sphere(tip, 0.038f, 8, 5);
                    toes.Add(tip);
                }
                var web = new MeshBuilder();
                for (int f = 0; f < 3; f++)
                    web.TriBoth(heel + Vector3.up * 0.005f, toes[f] + new Vector3(0, 0.005f, 0) - (toes[f] - heel) * 0.25f,
                                toes[f + 1] + new Vector3(0, 0.005f, 0) - (toes[f + 1] - heel) * 0.25f);
                Part(body, s < 0 ? "Left webbing" : "Right webbing", web, "froglight");
            }
            Part(body, "Limbs", limbs, "frog");
            Part(body, "Toe pads", pads, "frogdark");

            MakeCloak(body);
            MakeHat(body);

            // A little glowing wisp that circles him.
            var wisp = new GameObject("Wisp");
            wisp.transform.SetParent(root.transform, false);
            var wm = new MeshBuilder();
            wm.Sphere(Vector3.zero, 0.09f, 8, 5);
            Part(wisp, "Orb", wm, "orb");
            var l = wisp.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.35f, 1f, 0.6f); l.range = 5f; l.intensity = 1.2f;
            wisp.AddComponent<WispOrbit>();

            // Dragon wings on his back, folded behind the cloak until he flies.
            wingRig = body.AddComponent<WarlockWings>();
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = new GameObject(s < 0 ? "Left wing" : "Right wing");
                wing.transform.SetParent(body.transform, false);
                wing.transform.localPosition = new Vector3(s * 0.14f, 0.92f, -0.66f);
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
                var membrane = new MeshBuilder();
                membrane.TriBoth(Vector3.zero, elbow, tips[3]);
                membrane.TriBoth(elbow, wrist, tips[3]);
                membrane.TriBoth(wrist, tips[2], tips[3]);
                membrane.TriBoth(wrist, tips[1], tips[2]);
                membrane.TriBoth(wrist, tips[0], tips[1]);
                Part(wing, "Membrane", membrane, "wing");
                if (s < 0) wingRig.left = wing.transform; else wingRig.right = wing.transform;
            }

            body.AddComponent<Waddle>();
            return root;
        }

        static void MakeEye(GameObject body, string name, Vector3 centre, float side)
        {
            var eye = new GameObject(name);
            eye.transform.SetParent(body.transform, false);
            eye.transform.localPosition = centre;

            var white = new MeshBuilder();
            white.Sphere(Vector3.zero, EyeR, 16, 10);
            Part(eye, "White", white, "bloodshot");

            // Red veins creeping in from the edges towards the pupil.
            var veins = new MeshBuilder();
            var rnd = new System.Random(side > 0 ? 7 : 11);
            for (int v = 0; v < 14; v++)
            {
                float yaw = (v / 14f) * 320f - 160f + (float)rnd.NextDouble() * 20f;
                float pitch = -30f + (float)rnd.NextDouble() * 30f;
                Vector3 a = OnEye(yaw * 0.55f + (yaw > 0 ? 40f : -40f), pitch - 8f);
                Vector3 b = OnEye(yaw * 0.25f + (yaw > 0 ? 22f : -22f), pitch * 0.6f);
                Vector3 c = OnEye(yaw * 0.12f + (yaw > 0 ? 12f : -12f) + ((float)rnd.NextDouble() - 0.5f) * 8f, pitch * 0.4f + 4f);
                veins.Beam(a, b, 0.008f, 0.004f, a.normalized);
                veins.Beam(b, c, 0.006f, 0.003f, b.normalized);
                if (v % 2 == 0) veins.Beam(b, OnEye(yaw * 0.3f + (yaw > 0 ? 18f : -18f), pitch - 14f), 0.005f, 0.003f, b.normalized);
            }
            Part(eye, "Veins", veins, "vein");

            // Pupil straight ahead: a dark disc with a tiny highlight.
            var pupil = new MeshBuilder();
            pupil.Sphere(new Vector3(0f, -0.01f, EyeR * 0.93f), new Vector3(0.068f, 0.072f, 0.03f), 14, 6);
            Part(eye, "Pupil", pupil, "pupil");
            var shine = new MeshBuilder();
            shine.Sphere(new Vector3(-0.022f, -0.028f, EyeR * 1.0f), new Vector3(0.014f, 0.014f, 0.008f), 8, 4);
            Part(eye, "Shine", shine, "froglight");

            // The heavy lid: a cap of skin down to just above the pupil's middle, tilted so the
            // outer corner droops lower, with a dark rim along its edge.
            const float cover = 84f;
            var lid = new MeshBuilder();
            var rot = Quaternion.Euler(-6f, 0f, side > 0 ? -14f : 14f);
            var prof = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float phi = cover * Mathf.Deg2Rad * i / 8f;
                prof.Add(new Vector2(Mathf.Sin(phi), Mathf.Cos(phi)) * (EyeR * 1.1f));
            }
            prof.Reverse();   // bottom to top
            lid.Lathe(Vector3.zero, rot, Vector3.one, prof, 20);
            Part(eye, "Lid", lid, "frog");
            var rim = new MeshBuilder();
            float rr = EyeR * 1.1f * Mathf.Sin(cover * Mathf.Deg2Rad), ry = EyeR * 1.1f * Mathf.Cos(cover * Mathf.Deg2Rad);
            for (int i = 0; i < 24; i++)
            {
                float a0 = i * Mathf.PI * 2f / 24f, a1 = (i + 1) * Mathf.PI * 2f / 24f;
                Vector3 p0 = rot * new Vector3(Mathf.Cos(a0) * rr, ry, Mathf.Sin(a0) * rr);
                Vector3 p1 = rot * new Vector3(Mathf.Cos(a1) * rr, ry, Mathf.Sin(a1) * rr);
                rim.Beam(p0, p1, 0.024f, 0.022f, p0.normalized);
            }
            Part(eye, "Lid rim", rim, "frogdark");
        }

        static Vector3 OnEye(float yawDeg, float pitchDeg)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(p) * Mathf.Sin(y), Mathf.Sin(p), Mathf.Cos(p) * Mathf.Cos(y)) * (EyeR * 1.012f);
        }

        // The smile sits about level with the head's middle, a little below the eyes.
        const float MouthYaw = 9f;
        static float MouthPitch(float t) => 10f + 3.5f * t * t;

        static Vector3 Face(float yawDeg, float pitchDeg, float k)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDeg * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(p) * Mathf.Sin(y), Mathf.Sin(p), Mathf.Cos(p) * Mathf.Cos(y));
            return HeadC + Vector3.Scale(dir, HeadR) * k;
        }

        /// <summary>A purple cloak over his shoulders and back, open at the front and tied at the throat.</summary>
        static void MakeCloak(GameObject body)
        {
            const int cols = 36, rows = 12;
            const float top = 1.04f, bottom = 0.10f;
            var outer = new MeshBuilder();
            var inner = new MeshBuilder();
            var pts = new Vector3[rows + 1, cols + 1];
            var nrm = new Vector3[rows + 1, cols + 1];
            for (int i = 0; i <= rows; i++)
            {
                float v = (float)i / rows, y = Mathf.Lerp(top, bottom, v);
                float open = Mathf.Lerp(10f, 82f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 4f)));
                float r = CloakRadius(v);
                for (int j = 0; j <= cols; j++)
                {
                    float a = Mathf.Lerp(open, 360f - open, (float)j / cols) * Mathf.Deg2Rad;   // 0 is straight ahead
                    float wave = v * v * 0.05f * Mathf.Sin(a * 7f);
                    var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    pts[i, j] = new Vector3(0f, y - v * v * 0.04f * Mathf.Cos(a * 5f), 0f) + d * (r + wave);
                    nrm[i, j] = d;
                }
            }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    Vector3 a = pts[i, j], b = pts[i, j + 1], c = pts[i + 1, j + 1], d = pts[i + 1, j];
                    Vector3 mid = (a + c) * 0.5f, axis = new Vector3(0f, mid.y, 0f);
                    outer.QuadOut(a, b, c, d, axis);
                    Vector3 k = -nrm[i, j] * 0.018f, kk = -nrm[i, j + 1] * 0.018f, k2 = -nrm[i + 1, j + 1] * 0.018f, k3 = -nrm[i + 1, j] * 0.018f;
                    // The lining faces inwards.
                    inner.QuadOut(a + k, b + kk, c + k2, d + k3, axis + (mid - axis) * 2f);
                }
            Part(body, "Cloak", outer, "cloak");
            Part(body, "Cloak lining", inner, "cloakin");

            // Gold stars scattered over it.
            var stars = new MeshBuilder();
            var at = new[] { (55f, .62f, .13f), (90f, .36f, .11f), (130f, .70f, .14f), (150f, .30f, .10f), (180f, .55f, .15f),
                             (205f, .25f, .12f), (230f, .72f, .13f), (270f, .40f, .14f), (305f, .64f, .11f), (110f, .14f, .08f),
                             (250f, .12f, .09f), (300f, .30f, .08f), (70f, .80f, .09f), (195f, .85f, .09f), (160f, .92f, .07f) };
            foreach (var (deg, v, size) in at)
            {
                float a = deg * Mathf.Deg2Rad, r = CloakRadius(v) + 0.012f, y = Mathf.Lerp(top, bottom, v) - v * v * 0.04f * Mathf.Cos(a * 5f);
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float tilt = Mathf.Atan2(CloakRadius(Mathf.Min(v + 0.05f, 1f)) - CloakRadius(Mathf.Max(v - 0.05f, 0f)), (top - bottom) * 0.1f);
                var normal = (d * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)).normalized;
                Star(stars, new Vector3(0f, y, 0f) + d * r, normal, size, deg * 0.7f);
            }
            Part(body, "Cloak stars", stars, "stargold");

            // A cord bow at the throat.
            var cord = new MeshBuilder();
            Vector3 knot = new Vector3(0f, 0.93f, 0.6f);
            cord.Sphere(knot, 0.035f, 8, 5);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 loop = knot + new Vector3(s * 0.09f, 0.03f, -0.01f);
                cord.Beam(knot, loop + new Vector3(0, 0.04f, 0), 0.025f, 0.02f, Vector3.forward);
                cord.Beam(loop + new Vector3(0, 0.04f, 0), loop + new Vector3(s * 0.03f, -0.03f, 0), 0.025f, 0.02f, Vector3.forward);
                cord.Beam(loop + new Vector3(s * 0.03f, -0.03f, 0), knot, 0.025f, 0.02f, Vector3.forward);
                cord.Beam(knot, knot + new Vector3(s * 0.05f, -0.17f, 0.02f), 0.022f, 0.018f, Vector3.forward);
                cord.Sphere(knot + new Vector3(s * 0.05f, -0.18f, 0.02f), 0.025f, 6, 4);
                // The cord running back round the neck into the cloak's edge.
                cord.Beam(knot, new Vector3(s * 0.2f, 0.96f, 0.55f), 0.02f, 0.02f, Vector3.forward);
            }
            Part(body, "Cloak cord", cord, "stargold");
        }

        static float CloakRadius(float v)
        {
            // Snug round the neck, flaring over the shoulders, then hanging wide to the hem.
            if (v < 0.25f) return Mathf.Lerp(0.58f, 0.74f, v / 0.25f);
            return Mathf.Lerp(0.74f, 0.86f, (v - 0.25f) / 0.75f);
        }

        /// <summary>A tall pointed wizard hat with a brim, a band and stars, its tip flopped over to one side.</summary>
        static void MakeHat(GameObject body)
        {
            var hat = new GameObject("Hat");
            hat.transform.SetParent(body.transform, false);
            hat.transform.localPosition = new Vector3(0.02f, 1.66f, -0.12f);
            hat.transform.localRotation = Quaternion.Euler(-12f, 0f, -6f);

            var brim = new MeshBuilder();
            brim.Lathe(Vector3.zero, new[] { new Vector2(0.30f, -0.01f), new Vector2(0.60f, -0.035f), new Vector2(0.62f, -0.01f), new Vector2(0.60f, 0.01f), new Vector2(0.30f, 0.03f) }, 32);
            Part(hat, "Brim", brim, "cloak");

            // The cone follows a spine that bends over near the top.
            const int rings = 18, seg = 18;
            const float height = 1.15f, baseR = 0.36f;
            var side = new Vector3(0.75f, 0f, -0.66f).normalized;
            var spine = new Vector3[rings + 1];
            var tang = new Vector3[rings + 1];
            var p = new Vector3(0f, -0.08f, 0f);
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float bend = 2.1f * t * t * t;                       // radians from upright
                var dir = (Vector3.up * Mathf.Cos(bend) + side * Mathf.Sin(bend)).normalized;
                spine[i] = p; tang[i] = dir;
                p += dir * (height + 0.08f) / rings;
            }
            var crown = new MeshBuilder();
            var ringPts = new Vector3[rings + 1, seg];
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float r = Mathf.Max(baseR * Mathf.Pow(1f - t, 1.05f), 0.012f);
                var q = Quaternion.FromToRotation(Vector3.up, tang[i]);
                for (int j = 0; j < seg; j++)
                {
                    float a = j * Mathf.PI * 2f / seg;
                    // A few soft dents so it reads as felt, not a perfect cone.
                    float dent = 1f + 0.05f * Mathf.Sin(a * 3f + t * 5f) * Mathf.Sin(t * Mathf.PI);
                    ringPts[i, j] = spine[i] + q * new Vector3(Mathf.Cos(a) * r * dent, 0f, Mathf.Sin(a) * r * dent);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                    crown.QuadOut(ringPts[i, j], ringPts[i, (j + 1) % seg], ringPts[i + 1, (j + 1) % seg], ringPts[i + 1, j], (spine[i] + spine[i + 1]) * 0.5f);
            for (int j = 0; j < seg; j++)
                crown.TriOut(ringPts[rings, j], ringPts[rings, (j + 1) % seg], spine[rings] + tang[rings] * 0.02f, spine[rings] - tang[rings] * 0.05f);
            Part(hat, "Crown", crown, "cloak");

            // A gold band round the base.
            var band = new MeshBuilder();
            band.Torus(new Vector3(0f, 0.035f, 0f), baseR * 0.97f, 0.03f, 28, 5);
            Part(hat, "Band", band, "stargold");

            // Stars on the crown.
            var stars = new MeshBuilder();
            var at = new[] { (20f, .22f, .09f), (130f, .30f, .08f), (250f, .20f, .085f), (75f, .48f, .07f), (190f, .55f, .065f), (320f, .42f, .07f), (100f, .70f, .05f) };
            foreach (var (deg, t, size) in at)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(t * rings), 0, rings);
                float r = Mathf.Max(baseR * Mathf.Pow(1f - (float)i / rings, 1.05f), 0.012f) + 0.008f;
                var q = Quaternion.FromToRotation(Vector3.up, tang[i]);
                float a = deg * Mathf.Deg2Rad;
                var outward = q * new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)).normalized;
                Star(stars, spine[i] + q * new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), outward, size, deg);
            }
            Part(hat, "Hat stars", stars, "stargold");
            hat.AddComponent<HatFlop>();
        }

        /// <summary>A flat five-pointed star facing <paramref name="normal"/>, both sides.</summary>
        static void Star(MeshBuilder mb, Vector3 centre, Vector3 normal, float size, float spinDeg)
        {
            var q = Quaternion.FromToRotation(Vector3.forward, normal) * Quaternion.Euler(0f, 0f, spinDeg);
            var pts = new Vector3[10];
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.PI * 0.5f + k * Mathf.PI / 5f, r = k % 2 == 0 ? size : size * 0.42f;
                pts[k] = centre + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            for (int k = 0; k < 10; k++) mb.TriBoth(centre, pts[k], pts[(k + 1) % 10]);
        }

        /// <summary>A rounded, tapering limb from a to b.</summary>
        static void Limb(MeshBuilder mb, Vector3 a, Vector3 b, float r0, float r1)
        {
            Vector3 d = b - a;
            var rot = Quaternion.FromToRotation(Vector3.up, d);
            float len = d.magnitude;
            mb.Lathe(a, rot, Vector3.one, new[]
            {
                new Vector2(0f, -r0 * 0.6f), new Vector2(r0 * 0.8f, -r0 * 0.4f), new Vector2(r0, 0f),
                new Vector2(r1, len), new Vector2(r1 * 0.8f, len + r1 * 0.4f), new Vector2(0f, len + r1 * 0.6f)
            }, 8);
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
}
