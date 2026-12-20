using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// The dragon you ride: the same shapes as Haven Isle's dragon (Dragon.cs) at riding size, about 14 m
    /// long with a 20 m wingspan, plus a saddle and The Commuter in it. Its wings, neck and tail are moved
    /// by WelkinGame from the flight state. A code stand-in until a modelled dragon arrives: swap the
    /// whole thing by replacing Build (the game only needs Root, Model, Neck, Wings, Tail and Tips).
    /// </summary>
    public class WelkinDragon
    {
        public Transform Root, Model, Neck, Rider;
        public Transform[] Wings = new Transform[2];
        public readonly float[] WingSide = { -1f, 1f };
        public readonly List<(Transform t, float phase, float amount)> Tail = new List<(Transform, float, float)>();
        public Transform[] Tips = new Transform[2];
        public Material WingMat;
        public GltfWarlock Commuter;
        GameObject standIn;
        Transform cloak;

        public static Material Lit(string hex, float smooth = 0.4f, float metal = 0f, string emitHex = null, float emit = 0f, bool twoSided = false)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { name = "Welkin " + hex };
            var c = WelkinArt.Hex(hex);
            m.SetColor("_BaseColor", c); m.SetColor("_Color", c);
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emitHex != null)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", WelkinArt.Hex(emitHex) * emit);
            }
            if (twoSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            return m;
        }

        public static WelkinDragon Build(Transform parent)
        {
            var d = new WelkinDragon();
            var body = Lit(WelkinArt.DragonBody, 0.58f, 0.15f);
            var belly = Lit(WelkinArt.DragonBelly, 0.4f);
            d.WingMat = Lit(WelkinArt.DragonWing, 0.35f, 0f, WelkinArt.DragonWing, 0f, true);
            d.WingMat.EnableKeyword("_EMISSION");
            var spines = Lit(WelkinArt.DragonSpines, 0.4f);
            var bone = Lit(WelkinArt.DragonBone, 0.55f);
            var eyes = Lit("#000000", 0.8f, 0f, WelkinArt.DragonEyes, 6f);
            var saddle = Lit(WelkinArt.Saddle, 0.45f);
            var gold = Lit(WelkinArt.SaddleGold, 0.7f, 0.9f);

            d.Root = new GameObject("The dragon").transform;
            d.Root.SetParent(parent, false);
            d.Root.localScale = Vector3.one * WelkinArt.DragonScale;
            d.Model = new GameObject("Model").transform;
            d.Model.SetParent(d.Root, false);

            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, new Vector3(1.5f, 1.3f, 3.6f), 24, 14);
            mb.Sphere(new Vector3(0, 0.2f, 2.4f), new Vector3(1.3f, 1.25f, 1.8f), 20, 12);
            Part(d.Model, "Body", mb, body);
            mb = new MeshBuilder(); mb.Sphere(new Vector3(0, -0.45f, 0.6f), new Vector3(1.15f, 0.95f, 3.2f), 20, 10); Part(d.Model, "Belly", mb, belly);
            mb = new MeshBuilder();
            for (int i = 0; i < 7; i++) { if (i == 1) continue; mb.Cone(new Vector3(0, 1.15f - Mathf.Abs(i - 2) * 0.05f, 3f - i * 0.9f), 0.22f, 0.7f - i * 0.05f, 6); }
            Part(d.Model, "Spines", mb, spines);
            mb = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(s, -0.9f, 2.1f), new Vector3(0.35f, 0.35f, 0.8f), 8, 6);
                mb.Sphere(new Vector3(s, -0.8f, -1.8f), new Vector3(0.45f, 0.45f, 1.0f), 8, 6);
                for (int c = -1; c <= 1; c++) mb.Cone(new Vector3(s + c * 0.12f, -0.95f, -2.7f), 0.06f, -0.35f, 5);
            }
            Part(d.Model, "Legs", mb, body);
            // The saddle, between the first spines, with a gold rail and pommel.
            mb = new MeshBuilder(); mb.Sphere(new Vector3(0, 1.32f, 2.05f), new Vector3(0.72f, 0.2f, 0.85f), 14, 8); Part(d.Model, "Saddle", mb, saddle);
            mb = new MeshBuilder(); mb.Beam(new Vector3(-0.75f, 1.3f, 2.05f), new Vector3(0.75f, 1.3f, 2.05f), 0.08f, 0.08f); mb.Sphere(new Vector3(0, 1.5f, 2.75f), new Vector3(0.12f, 0.18f, 0.1f), 8, 6);
            Part(d.Model, "Saddle gold", mb, gold);

            d.Neck = new GameObject("Neck").transform; d.Neck.SetParent(d.Model, false); d.Neck.localPosition = new Vector3(0, 0.6f, 3.6f);
            mb = new MeshBuilder();
            for (int i = 0; i < 6; i++) { float t = i / 5f, r = Mathf.Lerp(0.85f, 0.5f, t); mb.Sphere(new Vector3(0, t * 1.3f, t * 2.6f), Vector3.one * r, 14, 9); }
            Part(d.Neck, "Neck", mb, body);
            mb = new MeshBuilder(); mb.Sphere(new Vector3(0, 1.55f, 3.2f), new Vector3(0.65f, 0.6f, 0.85f), 16, 10); mb.Sphere(new Vector3(0, 1.35f, 4.1f), new Vector3(0.45f, 0.35f, 0.8f), 14, 9);
            Part(d.Neck, "Head", mb, body);
            mb = new MeshBuilder(); mb.Sphere(new Vector3(0, 1.08f, 3.9f), new Vector3(0.4f, 0.16f, 0.75f), 12, 6); Part(d.Neck, "Jaw", mb, belly);
            mb = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Beam(new Vector3(s * 0.35f, 1.95f, 2.9f), new Vector3(s * 0.55f, 2.6f, 1.9f), 0.14f, 0.14f);
                mb.Beam(new Vector3(s * 0.55f, 2.6f, 1.9f), new Vector3(s * 0.5f, 2.85f, 1.3f), 0.08f, 0.08f);
            }
            Part(d.Neck, "Horns", mb, bone);
            mb = new MeshBuilder(); foreach (float s in new[] { -1f, 1f }) mb.Sphere(new Vector3(s * 0.42f, 1.72f, 3.65f), new Vector3(0.08f, 0.1f, 0.14f), 8, 5);
            Part(d.Neck, "Eyes", mb, eyes);

            Transform link = d.Model;
            for (int i = 0; i < 9; i++)
            {
                var seg = new GameObject("Tail " + (i + 1)).transform;
                seg.SetParent(link, false);
                seg.localPosition = i == 0 ? new Vector3(0, 0.1f, -3.3f) : new Vector3(0, 0, -1.1f);
                float r = Mathf.Lerp(0.8f, 0.18f, i / 8f);
                mb = new MeshBuilder(); mb.Sphere(new Vector3(0, 0, -0.55f), new Vector3(r, r * 0.9f, 0.75f), 12, 7);
                Part(seg, "Segment", mb, body);
                if (i == 8)
                {
                    mb = new MeshBuilder();
                    mb.TriBoth(new Vector3(0, 0, -0.9f), new Vector3(-0.7f, 0, -1.5f), new Vector3(0, 0, -2.3f));
                    mb.TriBoth(new Vector3(0, 0, -0.9f), new Vector3(0, 0, -2.3f), new Vector3(0.7f, 0, -1.5f));
                    Part(seg, "Spade", mb, d.WingMat);
                }
                d.Tail.Add((seg, i * 0.45f, (3f + i * 1.2f) * Mathf.Deg2Rad));
                link = seg;
            }

            for (int w = 0; w < 2; w++)
            {
                float s = d.WingSide[w];
                var wing = new GameObject(s < 0 ? "Left wing" : "Right wing").transform;
                wing.SetParent(d.Model, false);
                wing.localPosition = new Vector3(s * 1.1f, 0.85f, 1.6f);
                Vector3 elbow = new Vector3(s * 3.6f, 0.6f, 0.4f), wrist = new Vector3(s * 6.2f, 0.9f, 1.2f);
                var tp = new[] { new Vector3(s * 10.2f, 0.3f, -0.2f), new Vector3(s * 9.0f, 0.1f, -2.6f), new Vector3(s * 6.6f, 0f, -4.4f), new Vector3(s * 3.0f, 0f, -4.6f) };
                mb = new MeshBuilder();
                mb.Beam(Vector3.zero, elbow, 0.32f, 0.32f); mb.Beam(elbow, wrist, 0.24f, 0.24f);
                for (int f = 0; f < 3; f++) mb.Beam(wrist, tp[f], 0.12f, 0.12f);
                mb.Cone(wrist, 0.12f, 0.6f, 5);
                Part(wing, "Bones", mb, body);
                mb = new MeshBuilder();
                mb.TriBoth(Vector3.zero, elbow, tp[3]); mb.TriBoth(elbow, wrist, tp[3]); mb.TriBoth(wrist, tp[2], tp[3]);
                mb.TriBoth(wrist, tp[1], tp[2]); mb.TriBoth(wrist, tp[0], tp[1]); mb.TriBoth(Vector3.zero, tp[3], new Vector3(s * 0.2f, -0.2f, -2.6f));
                Part(wing, "Membrane", mb, d.WingMat);
                var tip = new GameObject("Tip").transform; tip.SetParent(wing, false); tip.localPosition = tp[0];
                d.Tips[w] = tip;
                d.Wings[w] = wing;
            }

            // The rider: The Commuter in the saddle, or a hooded stand-in if his model isn't in the project.
            d.Rider = new GameObject("Rider").transform;
            d.Rider.SetParent(d.Model, false);
            d.Rider.localPosition = new Vector3(0, 1.42f, 2.0f);
            d.standIn = new GameObject("Stand-in rider");
            d.standIn.transform.SetParent(d.Rider, false);
            var robe = Lit("#2c2238", 0.2f);
            mb = new MeshBuilder(); mb.Cone(new Vector3(0, -0.1f, 0), 0.42f, 1.2f, 10); mb.Sphere(new Vector3(0, 1.2f, 0), 0.2f, 10, 8);
            Part(d.standIn.transform, "Robe", mb, robe);
            d.cloak = new GameObject("Cloak").transform; d.cloak.SetParent(d.standIn.transform, false); d.cloak.localPosition = new Vector3(0, 1.2f, -0.3f);
            mb = new MeshBuilder(); mb.TriBoth(new Vector3(-0.4f, 0, 0), new Vector3(0.4f, 0, 0), new Vector3(0.4f, -1.2f, 0)); mb.TriBoth(new Vector3(-0.4f, 0, 0), new Vector3(0.4f, -1.2f, 0), new Vector3(-0.4f, -1.2f, 0));
            Part(d.cloak, "Cloak", mb, Lit("#4a1f3a", 0.2f, 0f, null, 0f, true));

            d.Commuter = GltfWarlock.Load(d.Rider, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            if (d.Commuter)
            {
                d.Commuter.transform.localPosition = new Vector3(0, -0.1f, 0);
                d.standIn.SetActive(false);
            }
            return d;
        }

        static void Part(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            go.layer = 2;
        }

        /// <summary>Wings, neck, tail, bob and rider from the flight state (the same beat as DragonFlight,
        /// but driven by the stick). Returns the wingbeat value so the game can time its whooshes.</summary>
        public float Animate(float dt, float t, float effort, float fold, float bank, float pitch, float speed, float roar, ref float flapPhase, float sunThrough, Color sunCol)
        {
            flapPhase += dt * (0.55f + 2.2f * effort) * (1 - fold * 0.8f);
            float s = Mathf.Sin(flapPhase * Mathf.PI * 2);
            float amp = (0.12f + 0.62f * effort) * (1 - fold);
            float beat = s * amp + 0.06f - fold * 0.25f;
            for (int w = 0; w < 2; w++)
            {
                float side = WingSide[w];
                // Positive beat is the downstroke; folding sweeps the wings back along the body.
                Wings[w].localRotation = Quaternion.Euler(0, side * fold * 1.05f * Mathf.Rad2Deg, -side * beat * Mathf.Rad2Deg);
                Wings[w].localScale = new Vector3(1 - fold * 0.35f, 1, 1);
            }
            Model.localPosition = new Vector3(0, -s * 0.35f * effort, 0);
            Neck.localRotation = Quaternion.Euler((Mathf.Sin(flapPhase * Mathf.PI * 2 + 1) * 0.05f - (roar > 0 ? 0.35f * Mathf.Min(1, roar) : 0)) * Mathf.Rad2Deg, bank * 0.4f * Mathf.Rad2Deg, 0);
            foreach (var (tr, phase, amount) in Tail)
            {
                float q = t * 1.6f + phase;
                tr.localRotation = Quaternion.Euler((Mathf.Sin(q * 0.7f) * amount * 0.4f + fold * 0.03f) * Mathf.Rad2Deg, (Mathf.Sin(q) * amount - bank * 0.05f) * Mathf.Rad2Deg, 0);
            }
            Rider.localRotation = Quaternion.Euler(pitch * 0.3f * Mathf.Rad2Deg, 0, -bank * 0.25f * Mathf.Rad2Deg);
            if (cloak && standIn.activeSelf) cloak.localRotation = Quaternion.Euler((0.4f + Mathf.Min(1.1f, speed / 60f) + Mathf.Sin(t * 13) * 0.05f) * Mathf.Rad2Deg, 0, 0);
            // The wing membranes glow when the sun shines through them toward you.
            WingMat.SetColor("_EmissionColor", sunCol * WelkinArt.Hex(WelkinArt.DragonWing) * sunThrough * 0.9f);
            if (Commuter) Commuter.Drive(new WarlockMotion { grounded = true, riding = true });
            return s;
        }

        public void Roar()
        {
            if (Commuter) Commuter.TryCast(null);
        }
    }
}
