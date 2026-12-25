using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// A green dragon far off in the sky over Haven Isle (Will, 18 Dec 2026: "I just want him distant in
    /// the sky. Really. You'll see him."). Ambient only: no colliders, no combat yet. A stand-in built in
    /// code until Will's Meshy dragon arrives: a body, a neck and horned head with glowing eyes, a
    /// swaying tail and two membrane wings that flap on the climbs and glide on the dives. Drawn three
    /// times life size (about 42 m long, 60 m wingspan) and with fog-free materials, so it shows
    /// clearly against the sky a few hundred metres out even in the gothic theme's fog.
    /// </summary>
    public static class Dragon
    {
        public static GameObject Make(Transform parent)
        {
            var root = new GameObject("Dragon");
            root.transform.SetParent(parent, false);
            root.AddComponent<Passable>().why = "the dragon flies overhead; ambient, never touchable";
            var size = new GameObject("Size");
            size.transform.SetParent(root.transform, false);
            size.transform.localScale = Vector3.one * 3f;
            var model = new GameObject("Model");
            model.transform.SetParent(size.transform, false);

            // Body, chest and belly.
            var body = new MeshBuilder();
            body.Sphere(Vector3.zero, new Vector3(1.5f, 1.3f, 3.6f), 16, 10);
            body.Sphere(new Vector3(0, 0.2f, 2.4f), new Vector3(1.3f, 1.25f, 1.8f), 14, 9);
            Part(model, "Body", body, "dragon");
            var belly = new MeshBuilder();
            belly.Sphere(new Vector3(0, -0.45f, 0.6f), new Vector3(1.15f, 0.95f, 3.2f), 14, 8);
            Part(model, "Belly", belly, "dragonbelly");
            // Spines along the back.
            var spines = new MeshBuilder();
            for (int i = 0; i < 7; i++)
                spines.Cone(new Vector3(0, 1.15f - Mathf.Abs(i - 2) * 0.05f, 3f - i * 0.9f), 0.22f, 0.7f - i * 0.05f, 6);
            Part(model, "Spines", spines, "darkwood");
            // Legs tucked up for flight.
            var legs = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                legs.Sphere(new Vector3(s * 1.0f, -0.9f, 2.1f), new Vector3(0.35f, 0.35f, 0.8f), 8, 6);
                legs.Sphere(new Vector3(s * 1.0f, -0.8f, -1.8f), new Vector3(0.45f, 0.45f, 1.0f), 8, 6);
                for (int c = -1; c <= 1; c++)
                    legs.Cone(new Vector3(s * 1.0f + c * 0.12f, -0.95f, -2.7f), 0.06f, -0.35f, 5);
            }
            Part(model, "Legs", legs, "dragon");

            // Neck and head, which turns a little into the bank.
            var neckGo = new GameObject("Neck");
            neckGo.transform.SetParent(model.transform, false);
            neckGo.transform.localPosition = new Vector3(0, 0.6f, 3.6f);
            var neck = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                neck.Sphere(new Vector3(0, t * 1.3f, t * 2.6f), Vector3.one * Mathf.Lerp(0.85f, 0.5f, t), 10, 7);
            }
            Part(neckGo, "Neck", neck, "dragon");
            var head = new MeshBuilder();
            head.Sphere(new Vector3(0, 1.55f, 3.2f), new Vector3(0.65f, 0.6f, 0.85f), 12, 8);
            head.Sphere(new Vector3(0, 1.35f, 4.1f), new Vector3(0.45f, 0.35f, 0.8f), 10, 7);
            Part(neckGo, "Head", head, "dragon");
            var jaw = new MeshBuilder();
            jaw.Sphere(new Vector3(0, 1.08f, 3.9f), new Vector3(0.4f, 0.16f, 0.75f), 10, 6);
            Part(neckGo, "Jaw", jaw, "dragonbelly");
            var horns = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                horns.Beam(new Vector3(s * 0.35f, 1.95f, 2.9f), new Vector3(s * 0.55f, 2.6f, 1.9f), 0.14f, 0.14f);
                horns.Beam(new Vector3(s * 0.55f, 2.6f, 1.9f), new Vector3(s * 0.5f, 2.85f, 1.3f), 0.08f, 0.08f);
            }
            Part(neckGo, "Horns", horns, "bone");
            var eyes = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
                eyes.Sphere(new Vector3(s * 0.42f, 1.72f, 3.65f), new Vector3(0.08f, 0.1f, 0.14f), 8, 5);
            Part(neckGo, "Eyes", eyes, "eyes");

            // Tail: a chain of segments, each swaying a little more than the last.
            Transform link = model.transform;
            var tailStart = new Vector3(0, 0.1f, -3.3f);
            for (int i = 0; i < 9; i++)
            {
                var seg = new GameObject("Tail " + (i + 1));
                seg.transform.SetParent(link, false);
                seg.transform.localPosition = i == 0 ? tailStart : new Vector3(0, 0, -1.1f);
                float r = Mathf.Lerp(0.8f, 0.18f, i / 8f);
                var tm = new MeshBuilder();
                tm.Sphere(new Vector3(0, 0, -0.55f), new Vector3(r, r * 0.9f, 0.75f), 10, 6);
                if (i == 8)
                {
                    // A spade at the tip.
                    tm.TriBoth(new Vector3(0, 0, -0.9f), new Vector3(-0.7f, 0, -1.5f), new Vector3(0, 0, -2.3f));
                    tm.TriBoth(new Vector3(0, 0, -0.9f), new Vector3(0, 0, -2.3f), new Vector3(0.7f, 0, -1.5f));
                }
                Part(seg, "Segment", tm, "dragon");
                var sw = seg.AddComponent<TailSway>();
                sw.phase = i * 0.45f; sw.amount = 3f + i * 1.2f;
                link = seg.transform;
            }

            // Wings: an arm, three long fingers and a membrane between them, hinged at the shoulder.
            var wings = new Transform[2];
            foreach (float s in new[] { -1f, 1f })
            {
                var wing = new GameObject(s < 0 ? "Left wing" : "Right wing");
                wing.transform.SetParent(model.transform, false);
                wing.transform.localPosition = new Vector3(s * 1.1f, 0.85f, 1.6f);
                Vector3 elbow = new Vector3(s * 3.6f, 0.6f, 0.4f), wrist = new Vector3(s * 6.2f, 0.9f, 1.2f);
                var tips = new[]
                {
                    new Vector3(s * 10.2f, 0.3f, -0.2f), new Vector3(s * 9.0f, 0.1f, -2.6f),
                    new Vector3(s * 6.6f, 0f, -4.4f), new Vector3(s * 3.0f, 0f, -4.6f)
                };
                var bones = new MeshBuilder();
                bones.Beam(Vector3.zero, elbow, 0.32f, 0.32f);
                bones.Beam(elbow, wrist, 0.24f, 0.24f);
                for (int f = 0; f < 3; f++) bones.Beam(wrist, tips[f], 0.12f, 0.12f);
                bones.Cone(wrist, 0.12f, 0.6f, 5);
                Part(wing, "Bones", bones, "dragon");
                var skin = new MeshBuilder();
                skin.TriBoth(Vector3.zero, elbow, tips[3]);
                skin.TriBoth(elbow, wrist, tips[3]);
                skin.TriBoth(wrist, tips[2], tips[3]);
                skin.TriBoth(wrist, tips[1], tips[2]);
                skin.TriBoth(wrist, tips[0], tips[1]);
                skin.TriBoth(Vector3.zero, tips[3], new Vector3(s * 0.2f, -0.2f, -2.6f));
                Part(wing, "Membrane", skin, "wing");
                wings[s < 0 ? 0 : 1] = wing.transform;
            }

            var fly = root.AddComponent<DragonFlight>();
            fly.model = model.transform; fly.neck = neckGo.transform;
            fly.leftWing = wings[0]; fly.rightWing = wings[1];
            return root;
        }

        static GameObject Part(GameObject root, string name, MeshBuilder mb, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = NoFog.Get(mat);
            go.layer = 2;
            return go;
        }
    }

    /// <summary>
    /// Flies a slow, wide loop well out from the island (300 to 400 m from its middle, 130 to 190 m up),
    /// rising and falling as it goes, banking into the turns, flapping on the climbs and gliding down.
    /// </summary>
    public class DragonFlight : MonoBehaviour
    {
        public Transform model, neck, leftWing, rightWing;
        public float lap = 150f;          // seconds for one lap
        float t, flap, bank, nextRoar = 15f;

        // Path in island-file coordinates (three.js, north is -z), turned to Unity by Build.U.
        static Vector3 PathAt(float a)
        {
            float x = Mathf.Cos(a) * 360f + Mathf.Sin(a * 2f) * 40f;
            float z3 = -40f + Mathf.Sin(a) * 320f;
            float y = 160f + Mathf.Sin(a * 3f + 0.6f) * 25f + Mathf.Sin(a * 5f) * 6f;
            return Build.U(x, y, z3);
        }

        void Update()
        {
            t += Time.deltaTime;
            float a = t / lap * Mathf.PI * 2f;
            Vector3 p = PathAt(a), ahead = PathAt(a + 0.02f), further = PathAt(a + 0.06f);
            transform.position = p;
            Vector3 dir = (ahead - p).normalized;
            float climb = dir.y;

            // Bank into the turn: how much the heading swings over the next stretch.
            Vector3 h0 = ahead - p, h1 = further - ahead; h0.y = 0; h1.y = 0;
            float turn = Vector3.SignedAngle(h0, h1, Vector3.up);
            bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 6f, -40f, 40f), Time.deltaTime * 1.5f);
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 0, bank);

            // Flap harder climbing, glide when diving.
            float effort = Mathf.Clamp01(0.35f + climb * 6f);
            flap += Time.deltaTime * Mathf.Lerp(1.2f, 3.6f, effort);
            if (Mathf.Floor(flap) != Mathf.Floor(flap - Time.deltaTime * Mathf.Lerp(1.2f, 3.6f, effort)) && effort > 0.4f) Sfx.Play("wingbeat", p, 0.6f * effort, 0.8f, 240f);
            if (t > nextRoar) { nextRoar = t + Random.Range(45f, 100f); Sfx.Play("dragon-far", p, 0.8f, 0.95f, 900f); }
            float beat = Mathf.Sin(flap * Mathf.PI * 2f) * Mathf.Lerp(8f, 42f, effort) + 6f;
            if (leftWing) leftWing.localRotation = Quaternion.Euler(0, 0, beat);
            if (rightWing) rightWing.localRotation = Quaternion.Euler(0, 0, -beat);
            if (model) model.localPosition = new Vector3(0, -Mathf.Sin(flap * Mathf.PI * 2f) * 0.35f * effort, 0);
            if (neck) neck.localRotation = Quaternion.Euler(Mathf.Sin(flap * Mathf.PI * 2f + 1f) * 3f, -bank * 0.4f, 0);
        }
    }

    /// <summary>Each tail segment swings a little, later ones more.</summary>
    public class TailSway : MonoBehaviour
    {
        public float phase, amount;
        void Update()
        {
            float s = Time.time * 1.6f + phase;
            transform.localRotation = Quaternion.Euler(Mathf.Sin(s * 0.7f) * amount * 0.4f, Mathf.Sin(s) * amount, 0);
        }
    }
}
