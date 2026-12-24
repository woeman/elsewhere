using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Draws one islander or creature from its shape list in haven.json (the web version draws the same list)
    /// and moves it: breathing, blinking, looking at the warlock, hovering, flapping, snapping jaws.
    /// If a real model turns up at Resources/Models/Haven/&lt;id&gt; it is used instead.
    /// </summary>
    public class HavenFigure : MonoBehaviour
    {
        public string anim = "";
        public float height = 1.8f;
        /// <summary>Someone to look at (the head turns, within reason); null looks ahead.</summary>
        public Vector3? lookAt;
        public bool talking;
        /// <summary>A battle lunge forward (0 to 1), a flinch (0 to 1) and a slump when it gives in (0 to 1).</summary>
        public float lunge, flinch, slump;
        public Transform Model { get; private set; }

        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();
        readonly Dictionary<string, Quaternion> rest = new Dictionary<string, Quaternion>();
        readonly Dictionary<string, Vector3> home = new Dictionary<string, Vector3>();
        float clock, blinkAt;

        public static HavenFigure Make(Transform parent, string id, object art)
        {
            var go = new GameObject(id + " figure");
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var f = go.AddComponent<HavenFigure>();
            f.Model = Build.Group(go.transform, "Model");
            f.clock = Mathf.Abs(id.GetHashCode() % 100) * 0.1f;
            f.blinkAt = f.clock + 2f;
            f.height = Json.Num(art, "height");
            var prefab = Resources.Load<GameObject>("Models/Haven/" + id);
            if (prefab) { Instantiate(prefab, f.Model, false); return f; }
            f.anim = Json.Text(art, "anim");
            foreach (var p in Json.List(Json.Get(art, "parts"))) f.Part(p);
            float s = Json.Num(art, "scale");
            if (s > 0f) f.Model.localScale = Vector3.one * s;
            return f;
        }

        static Vector3 V3(object o, Vector3 otherwise)
        {
            var l = Json.List(o);
            return l.Count < 3 ? otherwise : new Vector3(Json.Num(l[0]), Json.Num(l[1]), Json.Num(l[2]));
        }

        void Part(object p)
        {
            string n = Json.Text(p, "n"), under = Json.Text(p, "p");
            var go = new GameObject(n);
            go.layer = 2;
            go.transform.SetParent(parts.TryGetValue(under, out var t) ? t : Model, false);
            go.transform.localPosition = V3(Json.Get(p, "at"), Vector3.zero);
            go.transform.localRotation = Quaternion.Euler(V3(Json.Get(p, "rot"), Vector3.zero));
            var mb = new MeshBuilder();
            foreach (var o in Json.List(Json.Get(p, "s"))) Shape(mb, Json.List(o));
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(n);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(Json.Text(p, "m"));
            parts[n] = go.transform; rest[n] = go.transform.localRotation; home[n] = go.transform.localPosition;
        }

        static void Shape(MeshBuilder mb, List<object> s)
        {
            float F(int k) => Json.Num(s[k]);
            Vector3 A(int k) => new Vector3(F(k), F(k + 1), F(k + 2));
            switch ((string)s[0])
            {
                case "sphere": { float r = Mathf.Max(F(4), F(5), F(6)); mb.Sphere(A(1), A(4), r > 0.1f ? 14 : 8, r > 0.1f ? 9 : 5); break; }
                case "cone": mb.Cone(A(1), F(4), F(5), 8); break;
                case "taper": mb.Tapered(A(1), F(4), F(5), F(6), 10); break;
                case "torus": mb.Torus(A(1), F(4), F(5), 16, 5); break;
                case "beam": mb.Beam(A(1), A(4), F(7), F(8)); break;
                case "lathe":
                {
                    var prof = new List<Vector2>();
                    foreach (var q in Json.List(s[5])) { var l = Json.List(q); prof.Add(new Vector2(Json.Num(l[0]), Json.Num(l[1]))); }
                    mb.Lathe(A(1), prof, (int)F(4));
                    break;
                }
            }
        }

        void Turn(string n, float x, float y, float z) { if (parts.TryGetValue(n, out var t)) t.localRotation = rest[n] * Quaternion.Euler(x, y, z); }
        void Shift(string n, float x, float y, float z) { if (parts.TryGetValue(n, out var t)) t.localPosition = home[n] + new Vector3(x, y, z); }
        static float Sin(float a) => Mathf.Sin(a);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            clock += dt;
            float c = clock, up = 0f, sway = 0f, flap = 0f;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 2.5f);
            lunge = Mathf.MoveTowards(lunge, 0f, dt * 2.2f);

            // The head turns to whoever is near, and no further than a neck should.
            float yaw = Sin(c * 0.4f) * 12f, nod = Sin(c * 0.9f) * 2f;
            if (lookAt.HasValue)
            {
                var d = transform.InverseTransformPoint(lookAt.Value); d.y -= height * 0.85f;
                yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -65f, 65f);
                nod = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
            }
            headYaw = Mathf.Lerp(headYaw, yaw, dt * 4f); headNod = Mathf.Lerp(headNod, nod, dt * 4f);

            switch (anim)
            {
                case "person":
                {
                    float talk = talking ? 1f : 0f;
                    Turn("head", headNod + talk * Sin(c * 7f) * 3f, headYaw, talk * Sin(c * 3.1f) * 3f);
                    Turn("armL", Sin(c * 1.3f) * 2f - talk * (10f + Sin(c * 4.3f) * 9f), 0f, Sin(c * 1.1f) * 1.5f);
                    Turn("armR", Sin(c * 1.2f + 1f) * 2f, 0f, Sin(c) * 1.5f);
                    sway = Sin(c * 0.8f) * 0.8f;
                    break;
                }
                case "hop":
                    up = Mathf.Max(0f, Sin(c * 5f)) * (Mathf.Repeat(c, 5f) < 1.3f ? 0.09f : 0f);
                    Turn("head", headNod, headYaw * 0.8f, Sin(c * 2f) * 3f);
                    Turn("tail", 0f, 0f, Sin(c * 3f) * 25f);
                    flap = up > 0.01f ? 40f : 4f;
                    Turn("wingL", 0f, 0f, -flap); Turn("wingR", 0f, 0f, flap);
                    sway = Sin(c * 1.7f) * 1.5f;
                    break;
                case "float":
                    up = Sin(c * 1.9f) * 0.09f + 0.08f;
                    flap = Sin(c * (parts.ContainsKey("sting") ? 55f : 2.4f)) * (parts.ContainsKey("sting") ? 32f : 10f);
                    Turn("wingL", 0f, 0f, -flap); Turn("wingR", 0f, 0f, flap);
                    Turn("head", headNod * 0.6f, headYaw * 0.6f, 0f);
                    sway = Sin(c * 1.2f) * 3f;
                    break;
                case "flock":
                    for (int i = 1; i <= 5; i++)
                    {
                        float ph = i * 1.9f;
                        bool gulls = parts.ContainsKey("g1wingL");
                        Shift("g" + i, 0f, gulls ? Sin(c * 1.8f + ph) * 0.12f : Mathf.Max(0f, Sin(c * 6f + ph)) * 0.05f, gulls ? Sin(c * 0.9f + ph) * 0.08f : 0f);
                        Turn("g" + i, gulls ? 0f : Sin(c * 3f + ph) * 8f, headYaw * 0.5f, 0f);
                        flap = Sin(c * 7f + ph) * 28f;
                        Turn("g" + i + "wingL", 0f, 0f, -flap); Turn("g" + i + "wingR", 0f, 0f, flap);
                    }
                    break;
                case "maw":
                    Turn("jaw", -Mathf.Abs(Sin(c * 1.1f)) * 9f - lunge * 26f, 0f, Sin(c * 0.7f) * 2f);
                    break;
                case "maw2":
                {
                    float open = Mathf.Abs(Sin(c * 0.9f)) * 0.06f + lunge * 0.16f;
                    Shift("jawL", -open, 0f, 0f); Shift("jawR", open, 0f, 0f);
                    break;
                }
                case "chain":
                    for (int i = 0; i < 7; i++) Turn("link" + i, i == 0 ? Sin(c * 1.6f) * 14f - lunge * 60f : 0f, i == 0 ? 0f : Sin(c * 1.6f - i * 0.4f) * 5f, 0f);
                    break;
                case "sway":
                    sway = Sin(c * 1.3f) * 2.5f;
                    Turn("head", headNod * 0.7f, headYaw * 0.7f, Sin(c * 0.9f) * 4f);
                    Turn("wingL", 0f, 0f, Sin(c * 1.6f) * 8f - lunge * 40f); Turn("wingR", 0f, 0f, -Sin(c * 1.6f) * 8f + lunge * 40f);
                    break;
            }

            // Blink: anything with a part called eyes closes it for a moment, now and then.
            if (parts.TryGetValue("eyes", out var eyes) && anim != "chain" && anim != "maw" && anim != "flock")
            {
                if (c > blinkAt + 0.13f) blinkAt = c + 1.8f + Mathf.Repeat(c * 7.3f, 3f);
                eyes.gameObject.SetActive(c < blinkAt);
            }

            float breathe = 1f + Sin(c * 1.8f) * 0.012f;
            Model.localPosition = new Vector3(Sin(c * 60f) * flinch * 0.06f, up, Sin(lunge * Mathf.PI) * 0.9f - flinch * 0.25f);
            Model.localRotation = Quaternion.Euler(lunge * 14f - flinch * 12f + slump * 18f, 0f, sway);
            float s = baseScale > 0f ? baseScale : (baseScale = Model.localScale.x);
            Model.localScale = new Vector3(s, s * breathe * (1f - slump * 0.35f), s);
        }
        float headYaw, headNod, baseScale;
    }
}
