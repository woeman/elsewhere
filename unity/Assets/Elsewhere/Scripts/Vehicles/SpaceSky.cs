using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Space above Haven Isle. Climb past about 450 m (in the spaceship) and the fog thins away, the sky
    /// goes black, stars come out and three far planets appear; come back down and the island's own
    /// theme returns. Lives on the camera; the stars and planets follow it so they always sit at the
    /// edge of the sky. Stand-in for Elsewhere's real space roam (the Drift-style space map comes later).
    /// </summary>
    public class SpaceSky : MonoBehaviour
    {
        const float From = 450f, Full = 1200f, Radius = 20000f;
        Camera cam;
        Transform sky;
        float baseFog, baseFar;
        Color baseBg, baseFogColour;
        bool haveBase;
        float lastT = -1f;

        public static float Amount { get; private set; }

        void Start()
        {
            cam = GetComponent<Camera>();
            Look.Changed += _ => haveBase = false;
            sky = new GameObject("Space sky").transform;
            sky.gameObject.layer = 2;
            Stars();
            Planet(new Vector3(0.55f, 0.35f, 0.75f), 2600f, new Color(0.80f, 0.55f, 0.30f), new Color(0.25f, 0.12f, 0.04f), true);
            Planet(new Vector3(-0.7f, 0.5f, -0.3f), 900f, new Color(0.55f, 0.30f, 0.85f), new Color(0.15f, 0.05f, 0.30f), false);
            Planet(new Vector3(-0.2f, 0.25f, 0.95f), 1500f, new Color(0.20f, 0.55f, 0.65f), new Color(0.03f, 0.15f, 0.12f), false);
            sky.gameObject.SetActive(false);
        }

        void Stars()
        {
            var rng = new System.Random(318);
            var mb = new MeshBuilder();
            for (int i = 0; i < 1500; i++)
            {
                Vector3 d = new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);
                if (d.sqrMagnitude < 0.01f || d.sqrMagnitude > 1f) { i--; continue; }
                d.Normalize();
                Vector3 c = d * Radius;
                float s = 18f + (float)rng.NextDouble() * 50f;
                Vector3 a = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * s;
                Vector3 b = Vector3.Cross(d, a).normalized * s;
                mb.TriBoth(c - a - b, c + a - b, c + a + b);
                mb.TriBoth(c - a - b, c + a + b, c - a + b);
            }
            Piece("Stars", mb, NoFog.Plain(Color.white, new Color(2.2f, 2.2f, 2.4f)));
        }

        void Planet(Vector3 dir, float r, Color colour, Color glow, bool rings)
        {
            var mb = new MeshBuilder();
            Vector3 c = dir.normalized * Radius * 0.8f;
            mb.Sphere(c, r, 32, 18);
            Piece("Planet", mb, NoFog.Plain(colour, glow));
            if (rings)
            {
                var ring = new MeshBuilder();
                int n = 64;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    Vector3 o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0) * 0.25f, Mathf.Sin(a0) * 0.97f);
                    Vector3 o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1) * 0.25f, Mathf.Sin(a1) * 0.97f);
                    ring.TriBoth(c + o0 * r * 1.4f, c + o1 * r * 1.4f, c + o1 * r * 2.2f);
                    ring.TriBoth(c + o0 * r * 1.4f, c + o1 * r * 2.2f, c + o0 * r * 2.2f);
                }
                Piece("Planet rings", ring, NoFog.Plain(new Color(0.75f, 0.65f, 0.50f), new Color(0.30f, 0.24f, 0.16f)));
            }
        }

        void Piece(string name, MeshBuilder mb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(sky, false);
            go.layer = 2;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (!cam) return;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(From, Full, transform.position.y));
            Amount = t;
            if (!haveBase || (t == 0f && lastT != 0f))
            {
                if (lastT > 0f && haveBase) Restore();
                baseFog = RenderSettings.fogDensity; baseFogColour = RenderSettings.fogColor;
                baseBg = cam.backgroundColor; baseFar = cam.farClipPlane; haveBase = true;
            }
            if (t > 0f)
            {
                RenderSettings.fogDensity = Mathf.Lerp(baseFog, 0f, t);
                RenderSettings.fogColor = Color.Lerp(baseFogColour, Color.black, t);
                cam.backgroundColor = Color.Lerp(baseBg, new Color(0.005f, 0.005f, 0.015f), t);
                cam.farClipPlane = Mathf.Lerp(baseFar, Radius * 1.5f, t);
            }
            else if (lastT > 0f) Restore();
            sky.gameObject.SetActive(t > 0.35f);
            sky.position = transform.position;
            lastT = t;
        }

        void Restore()
        {
            RenderSettings.fogDensity = baseFog; RenderSettings.fogColor = baseFogColour;
            cam.backgroundColor = baseBg; cam.farClipPlane = baseFar;
        }
    }
}
