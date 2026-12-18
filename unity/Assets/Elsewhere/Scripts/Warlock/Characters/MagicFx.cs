using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere
{
    /// <summary>
    /// Shared one-shot effects made in code: particle bursts (glowing sparks, soft smoke, water drops),
    /// expanding rings, flashes of light and camera shake. Particles use URP's Particles/Unlit shader
    /// (kept in builds by ElsewhereBuild) with a soft round texture drawn once at start.
    /// </summary>
    public static class MagicFx
    {
        static Material glowMat, smokeMat;
        static Texture2D soft;

        public static Material Glow => glowMat ? glowMat : (glowMat = Make(true));
        public static Material Smoke => smokeMat ? smokeMat : (smokeMat = Make(false));

        static Material Make(bool additive)
        {
            // Our own particle shader (Resources/ElsewhereFxParticle.shader): soft and round with no
            // texture or keywords, so a build can't strip the transparent version and leave squares.
            var sh = Resources.Load<Shader>("ElsewhereFxParticle");
            if (!sh) sh = Shader.Find("Elsewhere/FxParticle");
            if (!sh) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = new Material(sh) { name = additive ? "Elsewhere fx glow" : "Elsewhere fx smoke" };
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Softness", additive ? 0.9f : 0.75f);
            if (!soft) soft = SoftDot();
            m.mainTexture = soft;
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        static Texture2D SoftDot()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Elsewhere soft dot", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public struct Burst
        {
            public int count;
            public float speed, speedJitter, size, life, gravity, drag, spread;
            public Color a, b;
            public bool glow;
            public Vector3 dir;          // zero for every direction
            public float spin;           // degrees a second, for leaves and pages
            public float radius;         // emit from a sphere of this radius
        }

        /// <summary>One burst of particles; the object cleans itself up.</summary>
        public static ParticleSystem Emit(Vector3 at, Burst b)
        {
            var go = new GameObject("Fx burst");
            go.layer = 2;
            go.transform.position = at;
            if (b.dir.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(b.dir);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(b.life * 0.6f, b.life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Max(0f, b.speed - b.speedJitter), b.speed + b.speedJitter);
            main.startSize = new ParticleSystem.MinMaxCurve(b.size * 0.5f, b.size);
            main.startColor = new ParticleSystem.MinMaxGradient(b.a, b.b);
            main.gravityModifier = b.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(8, b.count);
            main.stopAction = ParticleSystemStopAction.Destroy;
            if (b.spin != 0f) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)b.count) });
            var sh = ps.shape;
            sh.enabled = true;
            if (b.dir.sqrMagnitude > 0.001f) { sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = b.spread > 0 ? b.spread : 25f; sh.radius = Mathf.Max(0.01f, b.radius); }
            else { sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Max(0.01f, b.radius); }
            if (b.drag > 0f)
            {
                var lim = ps.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.drag = b.drag;
                lim.limit = 1000f;
            }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, b.glow ? AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f) : AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            if (b.spin != 0f)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-b.spin * Mathf.Deg2Rad, b.spin * Mathf.Deg2Rad);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = b.glow ? Glow : Smoke;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>A trail of particles that follows <paramref name="follow"/> while it lives.</summary>
        public static ParticleSystem Trail(Transform follow, Color a, Color b, float rate, float size, float life, float gravity, bool glow, float spread = 0.3f)
        {
            var go = new GameObject("Fx trail");
            go.layer = 2;
            go.transform.SetParent(follow, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.rateOverDistance = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = spread;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = glow ? Glow : Smoke;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Lets a trail finish its last particles after what it followed is gone.</summary>
        public static void Detach(ParticleSystem ps, float linger)
        {
            if (!ps) return;
            ps.transform.SetParent(null, true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Object.Destroy(ps.gameObject, linger);
        }

        /// <summary>A bright light that fades out.</summary>
        public static void Flash(Vector3 at, Color c, float range, float intensity, float life)
        {
            var go = new GameObject("Fx flash");
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            go.AddComponent<FxFade>().Init(life, l, null, Vector3.zero, 0f);
        }

        /// <summary>A flat ring on the ground (or in the air) that spreads and fades.</summary>
        public static void Ring(Vector3 at, Quaternion rot, string mat, float from, float to, float life, float thickness = 0.06f)
        {
            var mb = new MeshBuilder();
            mb.Torus(Vector3.zero, 1f, thickness, 32, 4);
            var go = Build.Piece(null, "Fx ring", mb, mat, at, rot, "a spell effect");
            if (!go) return;
            go.layer = 2;
            go.transform.localScale = Vector3.one * from;
            go.AddComponent<FxFade>().Init(life, null, go.transform, Vector3.one * to, from);
        }

        public static void Shake(float amount) => WarlockCamera.AddShake(amount);
    }

    /// <summary>Fades a light and/or grows a transform over a short life, then removes the object.</summary>
    public class FxFade : MonoBehaviour
    {
        float life, t, i0, from;
        Light l; Transform grow; Vector3 to;

        public void Init(float life, Light light, Transform grow, Vector3 to, float from)
        {
            this.life = Mathf.Max(0.01f, life); l = light; this.grow = grow; this.to = to; this.from = from;
            if (l) i0 = l.intensity;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            if (l) l.intensity = i0 * (1f - k) * (1f - k);
            if (grow)
            {
                float e = 1f - (1f - k) * (1f - k);
                grow.localScale = Vector3.Lerp(Vector3.one * from, to, e) * 1f;
                grow.localScale = new Vector3(grow.localScale.x, grow.localScale.y * (1f - k * 0.9f), grow.localScale.z);
            }
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
