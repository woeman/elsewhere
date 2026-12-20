using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Car;
using Random = UnityEngine.Random;

namespace Elsewhere.Fray
{
    /// <summary>Materials for the Fray's see-through and glowing things (Resources/Fray/FrayFx.shader).</summary>
    public static class FrayFxKit
    {
        public const int Particle = 0, Flat = 1, Veil = 2, Water = 3, Mist = 4, Weather = 5;
        static Shader sh;
        public static Material Mat(int kind, Color colour, bool additive = false, float intensity = 1)
        {
            if (!sh) sh = Resources.Load<Shader>("Fray/FrayFx");
            var m = new Material(sh) { name = "Fray fx " + kind };
            m.SetFloat("_Kind", kind); m.SetColor("_Color", colour); m.SetFloat("_Intensity", intensity);
            m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
            return m;
        }
    }

    /// <summary>A pool of soft dots with per-particle colour, size and life (fx.js Particles), drawn as one
    /// dynamic mesh of camera-facing quads.</summary>
    public class FrayParticles
    {
        readonly int max; int n;
        readonly Vector3[] p, v; readonly Color[] c; readonly float[] s, life, age, grow, drag, grav, amax;
        readonly Vector3[] verts; readonly Color[] cols; readonly Vector2[] uvs; readonly Vector4[] uv2;
        readonly Mesh mesh;
        public FrayParticles(Transform parent, string name, int max, bool additive)
        {
            this.max = max;
            p = new Vector3[max]; v = new Vector3[max]; c = new Color[max]; s = new float[max]; life = new float[max]; age = new float[max]; grow = new float[max]; drag = new float[max]; grav = new float[max]; amax = new float[max];
            verts = new Vector3[max * 4]; cols = new Color[max * 4]; uvs = new Vector2[max * 4]; uv2 = new Vector4[max * 4];
            var tris = new int[max * 6];
            for (int i = 0; i < max; i++)
            {
                uvs[i * 4] = new Vector2(-0.5f, -0.5f); uvs[i * 4 + 1] = new Vector2(0.5f, -0.5f); uvs[i * 4 + 2] = new Vector2(0.5f, 0.5f); uvs[i * 4 + 3] = new Vector2(-0.5f, 0.5f);
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 2; tris[i * 6 + 2] = i * 4 + 1; tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 3; tris[i * 6 + 5] = i * 4 + 2;
            }
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uvs; mesh.colors = cols; mesh.SetUVs(1, uv2); mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = FrayFxKit.Mat(FrayFxKit.Particle, Color.white, additive);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Emit(Vector3 pos, Vector3 vel, Color colour, float size, float lifeS, float growK = 0, float dragK = 0.5f, float gravK = 0, float alpha = 1)
        {
            if (n >= max) return;
            int i = n++;
            p[i] = pos; v[i] = vel; c[i] = colour; s[i] = size; life[i] = lifeS; age[i] = 0; grow[i] = growK; drag[i] = dragK; grav[i] = gravK; amax[i] = alpha;
        }

        public void Update(float dt)
        {
            int w = 0;
            for (int i = 0; i < n; i++)
            {
                age[i] += dt; if (age[i] >= life[i]) continue;
                float k = Mathf.Max(0, 1 - drag[i] * dt);
                v[i] = new Vector3(v[i].x * k, v[i].y * k - grav[i] * dt, v[i].z * k);
                if (w != i) { p[w] = p[i]; v[w] = v[i]; c[w] = c[i]; s[w] = s[i]; life[w] = life[i]; age[w] = age[i]; grow[w] = grow[i]; drag[w] = drag[i]; grav[w] = grav[i]; amax[w] = amax[i]; }
                p[w] += v[w] * dt;
                w++;
            }
            n = w;
            for (int i = 0; i < max; i++)
            {
                if (i < n)
                {
                    float t = age[i] / life[i];
                    // three's points were sized in pixels at 420 / distance; as world quads, 1.4 x their size reads the same
                    float size = s[i] * (1 + grow[i] * t) * 1.4f;
                    float a = Mathf.Min(1, (1 - t) * 1.6f) * Mathf.Min(1, age[i] * 12) * amax[i];
                    var col = new Color(c[i].r, c[i].g, c[i].b, a);
                    for (int q = 0; q < 4; q++) { verts[i * 4 + q] = p[i]; cols[i * 4 + q] = col; uv2[i * 4 + q] = new Vector4(size, 0, 0, 0); }
                }
                else if (uv2[i * 4].x != 0) for (int q = 0; q < 4; q++) { uv2[i * 4 + q] = Vector4.zero; cols[i * 4 + q] = Color.clear; }
            }
            mesh.vertices = verts; mesh.colors = cols; mesh.SetUVs(1, uv2);
        }
    }

    /// <summary>
    /// Spell and battle effects (fx.js): fireballs, explosions, lightning, the gale, the hearten pillar,
    /// shock rings, the aim ring, flashes of light, hoof dust and splashes, smoke from burning ground,
    /// and ravens circling over the thickest fighting.
    /// </summary>
    public class FrayFx
    {
        public readonly Transform root;
        public readonly FrayParticles glow, smoke;
        public readonly Transform aim;
        readonly Light light;
        class Ball { public Transform t; public Vector3 v; public float time, T; public Action<Vector3> onHit; }
        class Fade { public Transform t; public Material m; public float time, dur, r; public int kind; }
        struct FlashL { public Vector3 p; public Color c; public float I, t, dur; }
        class Raven { public Transform t; public float a, r, h, s, ph; }
        readonly List<Ball> balls = new List<Ball>();
        readonly List<Fade> fades = new List<Fade>();
        readonly List<FlashL> flashes = new List<FlashL>();
        readonly List<Raven> ravens = new List<Raven>();
        static Color H(string h) => FrayArt.Hex(h);
        readonly Mesh ringMesh, sphereMesh;

        public FrayFx(Transform parent)
        {
            root = new GameObject("Spells and dust").transform; root.SetParent(parent, false);
            glow = new FrayParticles(root, "Glow", 6000, true);
            smoke = new FrayParticles(root, "Smoke", 5000, false);
            ringMesh = Ring(0.85f, 1, 48);
            var am = FrayFxKit.Mat(FrayFxKit.Flat, new Color(H(FrayArt.AimCol).r, H(FrayArt.AimCol).g, H(FrayArt.AimCol).b, 0.6f));
            am.SetFloat("_ZTest", (float)CompareFunction.Always); am.renderQueue = 3100;
            aim = Put("Aim", ringMesh, am).transform;
            light = new GameObject("Spell light").AddComponent<Light>(); light.transform.SetParent(root, false);
            light.type = LightType.Point; light.range = 70; light.intensity = 0; light.shadows = LightShadows.None;
            sphereMesh = new CarMesh().Sphere(0.45f, 12, 8, Vector3.one).ToMesh("Fireball");
        }

        static Mesh Ring(float r0, float r1, int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; v.Add(new Vector3(Mathf.Cos(a) * r0, 0, Mathf.Sin(a) * r0)); v.Add(new Vector3(Mathf.Cos(a) * r1, 0, Mathf.Sin(a) * r1)); }
            for (int i = 0; i < seg; i++) { int a = i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); t.Add(a + 2); }
            var m = new Mesh { name = "Ring" }; m.SetVertices(v); m.SetTriangles(t, 0);
            var cs = new Color[v.Count]; for (int i = 0; i < cs.Length; i++) cs[i] = Color.white; m.colors = cs;
            m.RecalculateBounds(); return m;
        }

        GameObject Put(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static Vector3 Rnd3(float k) => new Vector3((Random.value - 0.5f) * k, (Random.value - 0.5f) * k, (Random.value - 0.5f) * k);

        void BurstSprite(Vector3 p, Color c, float size, float dur) => glow.Emit(p, Vector3.zero, c, size / 1.4f * 0.7f, dur, 0.8f, 0);

        public void Fireball(Vector3 from, Vector3 to, Action<Vector3> onHit)
        {
            var go = Put("Fireball", sphereMesh, FrayFxKit.Mat(FrayFxKit.Flat, H(FrayArt.FireCore), false, 3));
            go.transform.position = from;
            float d = Vector3.Distance(from, to), T = Mathf.Max(0.35f, d / 48);
            var v = (to - from) / T; v.y += 0.5f * 14 * T;
            balls.Add(new Ball { t = go.transform, v = v, T = T, onHit = onHit });
        }

        public void Explosion(Vector3 p, float scale = 1)
        {
            Color fire = H(FrayArt.Fire), core = H(FrayArt.FireCore), sm = H(FrayArt.Smoke);
            for (int i = 0; i < 160 * scale; i++)
            {
                float a = Random.value * 6.28f, e = Random.value * 1.2f, s = 6 + Random.value * 16;
                glow.Emit(p + Vector3.up * 0.5f, new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * s, Mathf.Sin(e) * s + 3, Mathf.Sin(a) * Mathf.Cos(e) * s), Random.value < 0.3f ? core : fire, 1.2f + Random.value * 2.2f, 0.5f + Random.value * 0.9f, 0.8f, 2.2f, 4);
            }
            for (int i = 0; i < 60 * scale; i++)
            {
                float a = Random.value * 6.28f, s = 2 + Random.value * 5;
                smoke.Emit(p + new Vector3(Mathf.Cos(a) * 2, 1 + Random.value * 2, Mathf.Sin(a) * 2), new Vector3(Mathf.Cos(a) * s, 2 + Random.value * 4, Mathf.Sin(a) * s), sm, 2.5f + Random.value * 2.5f, 2.5f + Random.value * 2.5f, 1.8f, 1.2f, -0.6f, 0.55f);
            }
            Flash(p, fire, 600 * scale, 0.5f);
            BurstSprite(p + Vector3.up * 2, fire, 26 * scale, 0.5f);
            BurstSprite(p + Vector3.up * 1.5f, core, 12 * scale, 0.3f);
            Shock(p, core, 12 * scale, 0.45f);
        }

        public void Flash(Vector3 p, Color c, float I, float dur) => flashes.Add(new FlashL { p = p, c = c, I = I, dur = dur });

        public void Shock(Vector3 p, Color c, float radius, float dur)
        {
            var m = FrayFxKit.Mat(FrayFxKit.Flat, new Color(c.r, c.g, c.b, 0.8f), false, 2);
            var go = Put("Shock", Ring(0.7f, 1, 48), m); go.transform.position = p + Vector3.up * 0.4f;
            fades.Add(new Fade { t = go.transform, m = m, dur = dur, r = radius, kind = 0 });
        }

        public void Lightning(Vector3 p)
        {
            var pts = new List<Vector3>();
            float x = p.x + (Random.value - 0.5f) * 30, z = p.z + (Random.value - 0.5f) * 30, y = p.y + 140;
            while (y > p.y) { pts.Add(new Vector3(x, y, z)); y -= 6 + Random.value * 10; x += (p.x - x) * 0.18f + (Random.value - 0.5f) * 9; z += (p.z - z) * 0.18f + (Random.value - 0.5f) * 9; }
            pts.Add(p);
            var m = new CarMesh();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1]; float len = Vector3.Distance(a, b);
                m.M = Matrix4x4.TRS((a + b) / 2, Quaternion.FromToRotation(Vector3.up, (b - a).normalized), Vector3.one); m.Cylinder(0.45f, 0.45f, len, 5);
                if (Random.value < 0.3f) { m.M = Matrix4x4.TRS((a + b) / 2 + new Vector3((Random.value - 0.5f) * 6, -2, (Random.value - 0.5f) * 6), Quaternion.Euler(Random.value * 57, 0, Random.value * 57), Vector3.one); m.Cylinder(0.12f, 0.12f, len * 1.2f, 3); }
            }
            var mat = FrayFxKit.Mat(FrayFxKit.Flat, H(FrayArt.Thunder), true, 4);
            var go = Put("Lightning", m.ToMesh("Bolt"), mat);
            fades.Add(new Fade { t = go.transform, m = mat, dur = 0.35f, kind = 1 });
            Color th = H(FrayArt.Thunder), sm = H(FrayArt.Smoke);
            for (int i = 0; i < 120; i++) { float a = Random.value * 6.28f, s = 4 + Random.value * 14; glow.Emit(p + Vector3.up * 0.3f, new Vector3(Mathf.Cos(a) * s, 2 + Random.value * 8, Mathf.Sin(a) * s), th, 0.3f + Random.value * 0.4f, 0.3f + Random.value * 0.5f, 0, 3, 8); }
            for (int i = 0; i < 30; i++) { float a = Random.value * 6.28f; smoke.Emit(p + new Vector3(Mathf.Cos(a), 1, Mathf.Sin(a)), new Vector3(Mathf.Cos(a) * 3, 2, Mathf.Sin(a) * 3), sm, 3, 3, 1.5f, 1, -0.5f); }
            Flash(p + Vector3.up * 10, th, 2500, 0.25f);
            BurstSprite(p + Vector3.up * 2, th, 30, 0.4f);
            Shock(p, th, 9, 0.35f);
        }

        public void Gale(Vector3 p, Vector3 dir)
        {
            var c = H(FrayArt.GaleCol);
            for (int i = 0; i < 260; i++)
            {
                float side = (Random.value - 0.5f) * 2, s = 22 + Random.value * 14;
                float rx = -dir.z * side * 3, rz = dir.x * side * 3;
                smoke.Emit(p + new Vector3(rx, 0.6f + Random.value * 2.5f, rz), new Vector3(dir.x * s + rx * 2, Random.value * 2, dir.z * s + rz * 2), c, 0.5f + Random.value * 0.5f, 0.8f + Random.value * 0.5f, 2, 1.4f, 0, 0.22f);
            }
        }

        public void Hearten(Vector3 p)
        {
            var c = H(FrayArt.HeartenCol);
            var m = new CarMesh(); m.Cylinder(6, 9, 90, 24, false, 1, false);
            var mat = FrayFxKit.Mat(FrayFxKit.Flat, new Color(c.r, c.g, c.b, 0), true, 1.5f);
            var go = Put("Hearten pillar", m.ToMesh("Pillar"), mat); go.transform.position = p + Vector3.up * 45;
            fades.Add(new Fade { t = go.transform, m = mat, dur = 3, kind = 2 });
            for (int i = 0; i < 300; i++) { float a = Random.value * 6.28f, r = Random.value * 30; glow.Emit(p + new Vector3(Mathf.Cos(a) * r, Random.value * 4, Mathf.Sin(a) * r), new Vector3(0, 2 + Random.value * 5, 0), c, 0.35f + Random.value * 0.3f, 2 + Random.value * 2, 0, 0.2f); }
        }

        public void HoofDust(Vector3 p, bool mud, Color dry)
        {
            var c = mud ? H(FrayArt.Smoke) : dry;
            smoke.Emit(p + new Vector3(Random.value - 0.5f, 0.1f, Random.value - 0.5f), new Vector3((Random.value - 0.5f) * 1.5f, 0.5f + Random.value * 0.6f, (Random.value - 0.5f) * 1.5f), c, 0.35f + Random.value * 0.35f, 0.7f + Random.value * 0.6f, 1.5f, 1.5f, 0, mud ? 0.5f : 0.3f);
        }
        public void Splash(Vector3 p) { for (int i = 0; i < 4; i++) smoke.Emit(p, new Vector3((Random.value - 0.5f) * 4, 2 + Random.value * 3, (Random.value - 0.5f) * 4), H("#dfe9ee"), 0.4f + Random.value * 0.4f, 0.6f, 0, 0.5f, 9); }
        public void HandSpark(Vector3 p) => glow.Emit(p, new Vector3((Random.value - 0.5f) * 0.6f, 0.6f + Random.value * 0.6f, (Random.value - 0.5f) * 0.6f), H(FrayArt.SpellHand), 0.12f + Random.value * 0.1f, 0.5f, 0, 1);
        public void FireSmoke(Vector3 p)
        {
            smoke.Emit(p + new Vector3((Random.value - 0.5f) * 2, 1, (Random.value - 0.5f) * 2), new Vector3(0, 1.5f + Random.value, 0), H(FrayArt.Smoke), 2, 4, 2, 0.2f);
            if (Random.value < 0.5f) glow.Emit(p + new Vector3((Random.value - 0.5f) * 2, 0.4f, (Random.value - 0.5f) * 2), new Vector3(0, 2 + Random.value * 2, 0), H(FrayArt.Fire), 0.5f, 0.6f, 0, 0.5f);
        }

        /// <summary>Ravens circle over wherever the fighting is thickest.</summary>
        public void BuildRavens(int n)
        {
            var m = new CarMesh();
            m.Tri(new Vector3(0, 0, 0.4f), new Vector3(-0.9f, 0.05f, -0.1f), new Vector3(0, 0, -0.3f));
            m.Tri(new Vector3(0, 0, 0.4f), new Vector3(0, 0, -0.3f), new Vector3(0.9f, 0.05f, -0.1f));
            var mesh = m.ToMesh("Raven");
            var mat = CarArt.Lit(H("#141214"), 0.1f, 0, 0, null, true);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Raven"); go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                ravens.Add(new Raven { t = go.transform, a = Random.value * 6.28f, r = 25 + Random.value * 40, h = 35 + Random.value * 25, s = 0.25f + Random.value * 0.2f, ph = Random.value * 6 });
            }
        }

        public void Update(float dt, float time, Vector3? ravenCentre)
        {
            glow.Update(dt); smoke.Update(dt);
            Color fire = H(FrayArt.Fire), core = H(FrayArt.FireCore), sm = H(FrayArt.Smoke);
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var f = balls[i]; f.time += dt; f.v.y -= 14 * dt; f.t.position += f.v * dt;
                var p = f.t.position;
                for (int k = 0; k < 6; k++) glow.Emit(p, Rnd3(2), k % 2 == 1 ? fire : core, 0.9f + Random.value * 0.7f, 0.4f, 0, 2);
                smoke.Emit(p, new Vector3(0, 0.5f, 0), sm, 0.5f, 0.9f, 1.5f, 0.5f, 0, 0.35f);
                if (f.time >= f.T) { UnityEngine.Object.Destroy(f.t.gameObject); balls.RemoveAt(i); f.onHit(p); }
            }
            for (int i = fades.Count - 1; i >= 0; i--)
            {
                var w = fades[i]; w.time += dt; float k = w.time / w.dur;
                var c = w.m.GetColor("_Color");
                if (w.kind == 0) { w.t.localScale = Vector3.one * (1 + k * w.r); c.a = 0.8f * (1 - k); }
                else if (w.kind == 1) c.a = Mathf.Max(0, 1 - k) * (0.6f + 0.4f * Mathf.Sin(w.time * 80));
                else { c.a = Mathf.Sin(Mathf.Min(1, k) * Mathf.PI) * 0.35f; w.t.Rotate(0, dt * 0.5f * Mathf.Rad2Deg, 0); }
                w.m.SetColor("_Color", c);
                if (k >= 1) { UnityEngine.Object.Destroy(w.t.gameObject); UnityEngine.Object.Destroy(w.m); fades.RemoveAt(i); }
            }
            int best = -1;
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i]; f.t += dt; flashes[i] = f;
                if (f.t > f.dur) { flashes.RemoveAt(i); best = -1; continue; }
            }
            for (int i = 0; i < flashes.Count; i++) if (best < 0 || flashes[i].I > flashes[best].I) best = i;
            if (best >= 0)
            {
                var f = flashes[best];
                light.transform.position = f.p; light.color = f.c;
                // three's point light candela (decay 1.4) to Unity's intensity: about 1/40 reads the same
                light.intensity = f.I / 40f * (1 - f.t / f.dur);
            }
            else light.intensity = 0;
            if (ravenCentre.HasValue)
            {
                var rc = ravenCentre.Value;
                foreach (var r in ravens)
                {
                    r.a += r.s * dt;
                    r.t.position = new Vector3(rc.x + Mathf.Cos(r.a) * r.r, rc.y + r.h + Mathf.Sin(time + r.ph) * 2, rc.z + Mathf.Sin(r.a) * r.r);
                    // fly along the circle (tangent), banked and flapping
                    var tan = new Vector3(-Mathf.Sin(r.a), 0, Mathf.Cos(r.a));
                    r.t.rotation = Quaternion.LookRotation(tan, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(time * 9 + r.ph) * 0.5f * Mathf.Rad2Deg);
                    r.t.localScale = new Vector3(1.3f, 1.3f * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(time * 9 + r.ph))), 1.3f);
                }
            }
        }
    }
}
