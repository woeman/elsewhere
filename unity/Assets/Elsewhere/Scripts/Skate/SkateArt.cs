using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Skate
{
    /// <summary>
    /// Everything the skate planets look like, built from SkateTheme and the park layouts in SkateWorld:
    /// the sky, the black hole, orbit lines, each planet's ground, rails, ramp lights, Gyre beams, props,
    /// motes, aurora and atmosphere. The mechanics never read anything here. Port of the web preview's
    /// art.js. Shaders: Resources/Skate (SkateLit, SkateSky, SkateFx).
    /// </summary>
    public static class SkateArt
    {
        static SkateTheme T => SkateTheme.Current;
        static Color H(string hex) => SkateTheme.Hex(hex);

        // ---- Materials -----------------------------------------------------------------------------
        static Shader lit, fx, skyShader;
        static Shader Find(ref Shader cache, string name, string fallback)
        {
            if (cache) return cache;
            cache = Resources.Load<Shader>("Skate/" + name);
            if (cache == null || !cache.isSupported) cache = Shader.Find(fallback);
            return cache;
        }

        public static Material Lit(float self = 0.18f, float glowGain = 1.6f, bool twoSided = false)
        {
            var m = new Material(Find(ref lit, "SkateLit", "Universal Render Pipeline/Unlit")) { name = "Skate lit" };
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_SelfLight", self); m.SetFloat("_GlowGain", glowGain);
            if (twoSided) m.SetFloat("_Cull", 0);
            return m;
        }

        /// <summary>An additive glow. kind 0 sprites/lines, 1 disk, 2 photon ring, 3 rim, 4 aurora.</summary>
        public static Material Fx(int kind, Color colour, float intensity = 1, bool soft = false, bool twinkle = false, CullMode cull = CullMode.Off)
        {
            var m = new Material(Find(ref fx, "SkateFx", "Universal Render Pipeline/Particles/Unlit")) { name = "Skate fx " + kind };
            m.SetFloat("_Kind", kind);
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Intensity", intensity);
            m.SetVector("_P0", new Vector4(soft ? 1 : 0, twinkle ? 1 : 0, 0, 0));
            m.SetFloat("_Cull", (float)cull);
            m.renderQueue = 3000;
            return m;
        }

        static GameObject Obj(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        // ---- Sky -------------------------------------------------------------------------------------
        public class Sky
        {
            public Transform root;
            public LineRenderer meteor; float metT = 3, metLife; Vector3 metA, metB;

            public void Update(float dt, Vector3 camPos)
            {
                root.position = camPos;
                metT -= dt;
                if (metT < 0)
                {
                    metT = 4 + Random.value * 7;
                    metA = new Vector3(Random.value * 2 - 1, Random.value * 0.8f + 0.1f, Random.value * 2 - 1).normalized * 3400;
                    metB = Random.onUnitSphere * 500;
                    metLife = 0.9f;
                }
                if (metLife > 0)
                {
                    metLife -= dt;
                    float l = metLife;
                    meteor.SetPosition(0, metA + metB * (1 - l));
                    meteor.SetPosition(1, metA + metB * Mathf.Max(0, 1 - l - 0.22f));
                    float a = Mathf.Sin(Mathf.Max(0, l) / 0.9f * Mathf.PI) * 0.9f;
                    meteor.startColor = meteor.endColor = new Color(a, a, a, 1);
                    meteor.enabled = true;
                }
                else meteor.enabled = false;
            }
        }

        static float Rng(ref uint s) { s = s * 1664525u + 1013904223u; return (s >> 8) / 16777216f; }

        public static Sky BuildSky(Transform parent)
        {
            var sky = new Sky();
            sky.root = new GameObject("Sky").transform;
            sky.root.SetParent(parent, false);
            Vector3 mwN = T.MilkyNormal.normalized;
            Vector3 coreDir = (Vector3.right - mwN * mwN.x).normalized;
            uint seed = 7;
            var neb = new Vector3[3];
            for (int i = 0; i < 3; i++) neb[i] = new Vector3(Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1).normalized;

            // The dome.
            var sh = Find(ref skyShader, "SkateSky", "Universal Render Pipeline/Unlit");
            var mat = new Material(sh) { name = "Skate sky", renderQueue = 1000 };
            mat.SetColor("_Base", H(T.SkyBase)); mat.SetColor("_Hor", H(T.HorizonGlow));
            mat.SetColor("_A", H(T.MilkyA)); mat.SetColor("_B", H(T.MilkyB)); mat.SetColor("_Core", H(T.MilkyCore));
            mat.SetVector("_N", mwN); mat.SetVector("_CoreDir", coreDir); mat.SetFloat("_W", T.MilkyWidth);
            mat.SetVector("_Neb0", neb[0]); mat.SetVector("_Neb1", neb[1]); mat.SetVector("_Neb2", neb[2]);
            mat.SetColor("_Nc0", H(T.Nebulae[0])); mat.SetColor("_Nc1", H(T.Nebulae[1])); mat.SetColor("_Nc2", H(T.Nebulae[2]));
            mat.SetColor("_BaseColor", H(T.SkyBase));
            var dome = new MeshBuilder();
            dome.Sphere(Vector3.zero, 4000f, 48, 32);
            var domeGo = Obj(sky.root, "Dome", dome.ToMesh("Skate sky dome"), mat);
            domeGo.GetComponent<MeshRenderer>().allowOcclusionWhenDynamic = false;

            // Stars: half scattered, half crowded into the galaxy band. Alpha carries a twinkle phase.
            var stars = new SkateMesh();
            var bright = new List<Vector3>();
            var pal = new Color[T.StarColours.Length];
            for (int i = 0; i < pal.Length; i++) pal[i] = H(T.StarColours[i]);
            for (int i = 0; i < T.StarCount; i++)
            {
                Vector3 d = new Vector3(Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1).normalized;
                if (i % 2 == 0) d = (d - mwN * (Vector3.Dot(d, mwN) * (0.85f + Rng(ref seed) * 0.15f))).normalized;
                var c = pal[(int)(Rng(ref seed) * pal.Length) % pal.Length];
                bool big = Rng(ref seed) < 0.03f;
                float size = big ? 3.2f + Rng(ref seed) * 2.6f : 0.9f + Mathf.Pow(Rng(ref seed), 3) * 2.2f;
                float ph = Rng(ref seed);
                Billboard(stars, d * 3600, d, size * 4.2f, c, ph);
                if (big) bright.Add(d);
            }
            Obj(sky.root, "Stars", stars.ToMesh("Skate stars"), Fx(0, Color.white, 1, true, true));

            // Constellations: small chains of bright stars, joined by faint lines.
            var lines = new SkateMesh();
            var nodes = new SkateMesh();
            uint cs = 99;
            Color lc = H(T.ConstellationColour);
            for (int k = 0; k < T.Constellations.Length; k++)
            {
                Vector3 c0 = new Vector3(Rng(ref cs) * 2 - 1, Rng(ref cs) * 1.6f - 0.6f, Rng(ref cs) * 2 - 1).normalized;
                var pts = new List<Vector3> { c0 };
                int m = 5 + (int)(Rng(ref cs) * 4);
                for (int i = 1; i < m; i++)
                    pts.Add((pts[i - 1] + new Vector3(Rng(ref cs) - 0.5f, Rng(ref cs) - 0.5f, Rng(ref cs) - 0.5f) * 0.16f).normalized);
                for (int i = 1; i < m; i++)
                {
                    LineQuad(lines, pts[i - 1] * 3500, pts[i] * 3500, 2.2f, lc, T.ConstellationOpacity);
                    if (i == 3 && m > 5) LineQuad(lines, pts[1] * 3500, pts[i + 1] * 3500, 2.2f, lc, T.ConstellationOpacity);
                }
                foreach (var p in pts) Billboard(nodes, p * 3500, p, 24f, H("#dff8ff"), 1f);
            }
            Obj(sky.root, "Constellations", lines.ToMesh("Skate constellations"), Fx(0, Color.white));
            Obj(sky.root, "Constellation stars", nodes.ToMesh("Skate constellation stars"), Fx(0, Color.white, 1, true));

            // A meteor every few seconds.
            var mg = new GameObject("Meteor");
            mg.transform.SetParent(sky.root, false);
            sky.meteor = mg.AddComponent<LineRenderer>();
            sky.meteor.useWorldSpace = false; sky.meteor.positionCount = 2;
            sky.meteor.startWidth = 6; sky.meteor.endWidth = 1;
            sky.meteor.sharedMaterial = Fx(0, Color.white);
            sky.meteor.enabled = false;
            return sky;
        }

        /// <summary>A soft sprite on the inside of the sky sphere, facing its centre.</summary>
        static void Billboard(SkateMesh m, Vector3 at, Vector3 dir, float half, Color c, float alpha)
        {
            Vector3 a = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized * half;
            Vector3 b = Vector3.Cross(dir, a).normalized * half;
            m.Sprite(at, a, b, c, alpha);
        }

        static void LineQuad(SkateMesh m, Vector3 a, Vector3 b, float width, Color c, float alpha)
        {
            Vector3 side = Vector3.Cross((a + b).normalized, b - a).normalized * width * 0.5f;
            m.Paint(c * alpha, alpha);
            m.Tri(a - side, b - side, b + side, c, alpha);
            m.Tri(a - side, b + side, a + side, c, alpha);
        }

        // ---- The black hole ------------------------------------------------------------------------
        public class Hole
        {
            public Transform root, tilt, halo;
            public Material haloMat;
            public void Update(Camera cam)
            {
                halo.rotation = cam.transform.rotation;
                Vector3 n = cam.worldToCameraMatrix.MultiplyVector(tilt.up);
                var v = new Vector2(n.x, n.y);
                v = v.sqrMagnitude < 1e-4f ? Vector2.up : v.normalized;
                haloMat.SetVector("_P0", new Vector4(1f / 8f, v.x, v.y, 0));
            }
        }

        public static Hole BuildBlackHole(Transform parent)
        {
            var h = new Hole();
            h.root = new GameObject("Black hole").transform;
            h.root.SetParent(parent, false);
            h.tilt = new GameObject("Disk tilt").transform;
            h.tilt.SetParent(h.root, false);
            h.tilt.localRotation = Quaternion.Euler(0.12f * Mathf.Rad2Deg, 0, T.DiskTilt);

            var black = Lit(0, 0); black.SetColor("_BaseColor", Color.black);
            var hz = new MeshBuilder(); hz.Sphere(Vector3.zero, T.Horizon, 48, 32);
            Obj(h.root, "Event horizon", hz.ToMesh("Event horizon"), black);

            // The disk: a flat ring in the tilt's xz plane.
            var disk = new SkateMesh();
            int seg = 220, rings = 6;
            for (int r = 0; r < rings; r++)
            {
                float r0 = Mathf.Lerp(T.DiskInner, T.DiskOuter, r / (float)rings), r1 = Mathf.Lerp(T.DiskInner, T.DiskOuter, (r + 1) / (float)rings);
                for (int s = 0; s < seg; s++)
                {
                    float a0 = s * Mathf.PI * 2 / seg, a1 = (s + 1) * Mathf.PI * 2 / seg;
                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0), p01 = new Vector3(Mathf.Cos(a1) * r0, 0, Mathf.Sin(a1) * r0);
                    Vector3 p10 = new Vector3(Mathf.Cos(a0) * r1, 0, Mathf.Sin(a0) * r1), p11 = new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1);
                    disk.Tri(p00, p10, p11, Color.white, 1); disk.Tri(p00, p11, p01, Color.white, 1);
                }
            }
            var dm = Fx(1, H(T.Hot));
            dm.SetColor("_Color2", H(T.Mid)); dm.SetColor("_Color3", H(T.Cool)); dm.SetColor("_Color4", H(T.Edge));
            dm.SetVector("_P0", new Vector4(T.DiskInner, T.DiskOuter, T.DiskSpin, 0));
            Obj(h.tilt, "Accretion disk", disk.ToMesh("Accretion disk"), dm);

            // The photon ring, halo and lensed arcs, on a quad that faces the camera.
            float bb = T.Horizon * 8;
            var q = new SkateMesh();
            q.Sprite(Vector3.zero, Vector3.right * bb / 2, Vector3.up * bb / 2, Color.white, 1);
            h.haloMat = Fx(2, H(T.PhotonRing));
            h.haloMat.SetColor("_Color2", H(T.Halo)); h.haloMat.SetColor("_Color3", H(T.Hot)); h.haloMat.SetColor("_Color4", H(T.Mid));
            h.halo = Obj(h.root, "Photon ring", q.ToMesh("Photon ring"), h.haloMat).transform;
            return h;
        }

        public static void BuildOrbitLines(Transform parent, Planet[] planets)
        {
            var root = new GameObject("Orbit lines").transform;
            root.SetParent(parent, false);
            foreach (var P in planets)
            {
                var go = new GameObject("Orbit of " + P.name);
                go.transform.SetParent(root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.loop = true; lr.positionCount = 256; lr.useWorldSpace = false;
                lr.startWidth = lr.endWidth = 2.2f;
                float per = Mathf.PI * 2 / Mathf.Abs(P.orbit.w);
                for (int i = 0; i < 256; i++) lr.SetPosition(i, SkateWorld.OrbitPos(P, per * i / 256f - P.orbit.phase / P.orbit.w));
                var c = H(T.Planets[P.id].accent ?? T.OrbitLines); c.a = T.OrbitOpacity * 2.5f;
                lr.startColor = lr.endColor = c;
                lr.sharedMaterial = Fx(0, Color.white);
                lr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---- A planet ------------------------------------------------------------------------------
        public class PlanetArt
        {
            public Transform root;
            public Material gyreLip, gyreBeam;
            public void Update(bool windowOpen, float time)
            {
                float k = windowOpen ? 0.5f + 0.5f * Mathf.Sin(time * 8) : 0;
                var c = Color.Lerp(H(T.GyreIdle), H(T.GyreReady), windowOpen ? 0.6f + 0.4f * k : 0);
                gyreLip.SetColor("_BaseColor", c);
                gyreBeam.SetColor("_BaseColor", c);
                gyreBeam.SetFloat("_Intensity", windowOpen ? 0.28f + 0.2f * k : 0.07f);
            }
        }

        public static int TerrainDetail(float R) => Mathf.RoundToInt(Mathf.Min(68, Mathf.Max(26, R / (0.95f + R * 0.0095f))));

        public static PlanetArt BuildPlanet(Transform parent, Planet P)
        {
            var art = new PlanetArt();
            art.root = new GameObject(P.name).transform;
            art.root.SetParent(parent, false);
            var terrain = Terrain(P);
            Obj(art.root, "Ground", terrain.ToMesh(P.name + " ground"), Lit());
            Rails(P, art.root);
            RampLights(P, art, art.root);
            Props(P, art.root);
            Aurora(P, art.root);
            var atm = new MeshBuilder(); atm.Sphere(Vector3.zero, P.radius * 1.12f + 6, 48, 32);
            Obj(art.root, "Atmosphere", atm.ToMesh("Atmosphere"), Fx(3, H(T.Planets[P.id].accent), 1, false, false, CullMode.Back));
            return art;
        }

        static SkateMesh Terrain(Planet P)
        {
            var pal = T.Planets[P.id];
            int n = TerrainDetail(P.radius) + 1;
            var m = new SkateMesh();
            Color[] ground = { H(pal.ground[0]), H(pal.ground[1]), H(pal.ground[2]) };
            Color low = H(pal.low), ramp = H(pal.ramp), edge = H(pal.rampEdge), bowl = H(pal.bowl), deep = H(pal.bowlDeep);
            Color pad = H(pal.pad), snake = H(pal.snake ?? pal.bowlDeep), accent = H(pal.accent);
            uint seed = (uint)(P.idx * 17 + 5);
            var faces = SkateMesh.IcoFaces;
            var grid = new Vector3[(n + 1) * (n + 2) / 2];
            for (int f = 0; f < 20; f++)
            {
                Vector3 A = SkateMesh.IcoVertex(faces[f * 3]), B = SkateMesh.IcoVertex(faces[f * 3 + 1]), C = SkateMesh.IcoVertex(faces[f * 3 + 2]);
                int Idx(int i, int j) => i * (n + 1) - i * (i - 1) / 2 + j;
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n - i; j++)
                    {
                        Vector3 d = (A + (B - A) * (i / (float)n) + (C - A) * (j / (float)n)).normalized;
                        grid[Idx(i, j)] = d * SkateWorld.HeightAt(P, d);
                    }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n - i; j++)
                    {
                        Facet(m, P, grid[Idx(i, j)], grid[Idx(i + 1, j)], grid[Idx(i, j + 1)]);
                        if (j < n - i - 1) Facet(m, P, grid[Idx(i + 1, j)], grid[Idx(i + 1, j + 1)], grid[Idx(i, j + 1)]);
                    }
            }
            return m;

            void Facet(SkateMesh mm, Planet PP, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 cen = (a + b + c) / 3;
                float rad = cen.magnitude;
                Vector3 cd = cen / rad;
                SkateWorld.HeightAt(PP, cd, out var info);
                float h = rad - PP.radius;
                Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(fn, cd) < 0) { var t = b; b = c; c = t; fn = -fn; }
                float slope = 1 - Mathf.Abs(Vector3.Dot(fn, cd));
                float g = 0.07f; Color col;
                switch (info.kind)
                {
                    case "ramp":
                        col = Color.Lerp(ramp, edge, Mathf.Min(1, slope * 1.4f) * 0.45f);
                        g = 0.05f + slope * 0.25f + (info.gyre ? 0.25f : 0);
                        if (info.gyre) col = Color.Lerp(col, accent, 0.35f);
                        break;
                    case "bowl":
                    case "pipe":
                    {
                        float depth = Mathf.Min(1, -info.dig / 6);
                        col = Color.Lerp(bowl, deep, depth * 0.75f);
                        g = 0.05f + depth * 0.32f;
                        break;
                    }
                    case "snake":
                    {
                        float depth = Mathf.Min(1, -info.dig / 3);
                        col = Color.Lerp(ground[1], snake, 0.35f + depth * 0.5f);
                        g = 0.12f + depth * 0.5f;
                        break;
                    }
                    case "pad":
                        col = pad; g = 0.08f;
                        break;
                    default:
                    {
                        float t = SkateWorld.Fbm(cd.x * 3 + 7, cd.y * 3, cd.z * 3, PP.seed + 2) * 0.5f + 0.5f;
                        col = Color.Lerp(ground[0], ground[1], t);
                        if (h < -PP.hillAmp * 0.2f) col = Color.Lerp(col, low, Mathf.Min(1, (-h - PP.hillAmp * 0.2f) / Mathf.Max(1, PP.hillAmp)));
                        col = Color.Lerp(col, ground[2], slope * 0.8f);
                        // Psychedelic contour lines.
                        float contour = Mathf.Abs(Mathf.Repeat(h / 2.2f, 1) - 0.5f);
                        if (contour > 0.43f) { col = Color.Lerp(col, accent, 0.55f); g = 0.3f; }
                        break;
                    }
                }
                float jit = 0.92f + Rng(ref seed) * 0.16f;
                col = new Color(col.r * jit, col.g * jit, col.b * jit);
                mm.Tri(a, b, c, col, g);
            }
        }

        static void Rails(Planet P, Transform parent)
        {
            var pal = T.Planets[P.id];
            var m = new SkateMesh();
            Color rail = Color.Lerp(H("#cfc6d8"), H(pal.accent), 0.25f), cop = Color.Lerp(H("#e8e0f0"), H(pal.rampEdge), 0.3f), post = H("#4b4058");
            foreach (var rl in P.rails)
            {
                m.Paint(rl.coping ? cop : rail, rl.coping ? 0.55f : 0.35f);
                m.Tube(rl.pts, rl.coping ? 0.07f : 0.055f, 6, rl.closed);
                if (rl.coping) continue;
                int step = Mathf.Max(1, rl.pts.Length / Mathf.Max(2, Mathf.RoundToInt(rl.total / 3)));
                for (int i = 0; i < rl.pts.Length; i += step)
                {
                    Vector3 p = rl.pts[i], up = p.normalized;
                    float len = rl.h + 0.3f;
                    m.Paint(post, 0).At(p - up * len, Quaternion.FromToRotation(Vector3.up, up), Vector3.one);
                    m.Column(0.045f, 0.035f, len, 5, false, false);
                    m.M = Matrix4x4.identity;
                }
            }
            Obj(parent, "Rails and coping", m.ToMesh(P.name + " rails"), Lit(0.3f));
        }

        /// <summary>Glowing lips on kickers, quarters and banks; Gyre ramps get a beam to the sky.</summary>
        static void RampLights(Planet P, PlanetArt art, Transform parent)
        {
            var pal = T.Planets[P.id];
            var lips = new SkateMesh(); var gyreLips = new SkateMesh(); var beams = new SkateMesh();
            foreach (var f in P.feats)
            {
                if (!(f.type == Feat.Kicker || f.type == Feat.Quarter || f.type == Feat.Bank)) continue;
                float u = f.type == Feat.Kicker ? f.L - 0.05f : f.L + (f.type == Feat.Quarter ? 0.02f : 0);
                var pts = new List<Vector3>();
                for (float k = -f.w; k <= f.w + 1e-4f; k += f.w / 6)
                {
                    var d = SkateWorld.LocalToDir(f, P.radius, u, k);
                    pts.Add(d * (SkateWorld.HeightAt(P, d) + 0.04f));
                }
                var into = f.gyre ? gyreLips : lips;
                into.Paint(Color.white, 1);
                into.Tube(pts, f.gyre ? 0.09f : 0.05f, 6, false);
                if (f.gyre)
                {
                    var b = SkateWorld.LocalToDir(f, P.radius, f.L * 0.6f, 0);
                    beams.Paint(Color.white, 1).At(b * (SkateWorld.HeightAt(P, b)), Quaternion.FromToRotation(Vector3.up, b), Vector3.one);
                    beams.Column(2.4f, 0.9f, 60, 10, false, false);
                    beams.M = Matrix4x4.identity;
                }
            }
            Obj(parent, "Ramp lips", lips.ToMesh("Ramp lips"), Fx(0, H(pal.rampEdge), 1.4f));
            art.gyreLip = Fx(0, H(T.GyreIdle), 1.6f);
            art.gyreBeam = Fx(0, H(T.GyreIdle), 0.07f);
            Obj(parent, "Gyre lips", gyreLips.ToMesh("Gyre lips"), art.gyreLip);
            Obj(parent, "Gyre beams", beams.ToMesh("Gyre beams"), art.gyreBeam);
        }

        // ---- Props (each planet's style) -----------------------------------------------------------
        class Kit { public System.Action<SkateMesh, float> make; public float min, max, sink, w, glowUp; public string glow; }

        static Kit[] PropKit(string style, PlanetLook pal)
        {
            switch (style)
            {
                case "ossuary": return new[]
                {
                    new Kit { make = (m, s) => { m.Paint("#efe5d2", 0.08f); m.Arch(2.4f, 0.22f, 9, 5); }, min = 0.8f, max = 1.6f, sink = 0.3f, w = 2 },
                    new Kit { make = (m, s) => { m.Paint("#d9ccb4"); m.Ico(0.9f, 1, 0.12f, (int)(s * 100)); }, min = 0.5f, max = 1.4f, sink = 0.2f, w = 3 },
                    new Kit { make = (m, s) => { m.Paint("#fff1d6", 0.9f); m.Column(0.12f, 0.08f, 1.1f, 5); }, min = 0.8f, max = 1.4f, sink = 0, w = 2, glow = "#ffb766", glowUp = 1.2f },
                };
                case "vesper": return new[]
                {
                    new Kit { make = (m, s) => { m.Paint("#2b2442", 0.08f); m.Cone(1.1f, 9, 6); }, min = 0.6f, max = 1.4f, sink = 0.2f, w = 3 },
                    new Kit { make = (m, s) => { m.Paint("#1d1830"); m.Column(0.14f, 0.1f, 4, 6); m.Paint("#ffcf6a", 1.2f); m.M = m.M * Matrix4x4.Translate(new Vector3(0, 4.1f, 0)); m.Octa(0.22f, 1.4f); }, min = 0.9f, max = 1.2f, sink = 0, w = 2, glow = "#ffcf6a", glowUp = 4.1f },
                    new Kit { make = (m, s) => { m.Paint("#3d3557", 0.1f); m.Arch(3.2f, 0.35f, 12, 5); }, min = 0.8f, max = 1.3f, sink = 0.2f, w = 1 },
                };
                case "prism": return new[]
                {
                    new Kit { make = (m, s) => { m.Paint("#7ff6ff", 0.55f); m.Octa(1, 3.2f); }, min = 0.9f, max = 2.4f, sink = 0.6f, w = 3 },
                    new Kit { make = (m, s) => { m.Paint("#ff5cf0", 0.5f); m.Octa(1, 2.5f); }, min = 0.6f, max = 1.6f, sink = 0.5f, w = 2 },
                    new Kit { make = (m, s) => { m.Paint("#12384f"); m.Ico(1.2f, 1, 0.15f, (int)(s * 77)); }, min = 0.6f, max = 1.5f, sink = 0.4f, w = 2 },
                };
                case "cinder": return new[]
                {
                    new Kit { make = (m, s) => { m.Paint("#0d0608", 0.05f); m.Tetra(1.4f, 2.4f); }, min = 0.7f, max = 2.2f, sink = 0.5f, w = 3 },
                    new Kit { make = (m, s) => { m.Paint("#2a1a1e", 0.6f); m.Cone(1.4f, 1.6f, 7); }, min = 0.8f, max = 1.5f, sink = 0.3f, w = 2, glow = "#ff5a1f", glowUp = 1.0f },
                    new Kit { make = (m, s) => { m.Paint("#3b1712"); m.Ico(1.1f, 1, 0.15f, (int)(s * 31)); }, min = 0.6f, max = 1.6f, sink = 0.4f, w = 2 },
                };
                default: return new[]   // hush: snow pines, boulders and floating lamps
                {
                    new Kit { make = (m, s) => { m.Paint("#2b3458"); m.Column(0.26f, 0.18f, 1.4f, 5); m.Paint("#c8d6f0", 0.05f); m.Cone(1.6f, 2.6f, 6, 0.9f); m.Cone(1.25f, 2.2f, 6, 2.5f); m.Cone(0.85f, 1.8f, 6, 3.9f); }, min = 0.8f, max = 1.8f, sink = 0, w = 4 },
                    new Kit { make = (m, s) => { m.Paint("#6f84b0"); m.Ico(1.3f, 1.8f, 0.12f, (int)(s * 53)); }, min = 0.7f, max = 2.0f, sink = 0.6f, w = 1 },
                    new Kit { make = (m, s) => { m.Paint("#e9fbff", 1.2f); m.M = m.M * Matrix4x4.Translate(new Vector3(0, 2.4f, 0)); m.Ico(0.25f); }, min = 0.8f, max = 1.4f, sink = 0, w = 1, glow = "#7dfcff", glowUp = 2.4f },
                };
            }
        }

        static void Props(Planet P, Transform parent)
        {
            var pal = T.Planets[P.id];
            var kit = PropKit(pal.props, pal);
            uint seed = (uint)(P.idx * 131 + 9);
            int count = Mathf.Min(520, Mathf.RoundToInt(P.radius * P.radius * 0.045f));
            float wsum = 0; foreach (var k in kit) wsum += k.w;
            var m = new SkateMesh();
            var glows = new SkateMesh();
            int placed = 0, tries = 0;
            while (placed < count && tries < count * 8)
            {
                tries++;
                Vector3 d = new Vector3(Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1, Rng(ref seed) * 2 - 1);
                if (d.sqrMagnitude > 1 || d.sqrMagnitude < 0.01f) continue;
                d.Normalize();
                float h = SkateWorld.HeightAt(P, d, out var info);
                if (info.mask > 0.02f || info.kind != "ground") continue;
                if (Vector3.Angle(d, P.spawnDir) * Mathf.Deg2Rad * P.radius < 10) continue;
                Vector3 p = d * h;
                if (NearRail(P, p)) continue;
                float x = Rng(ref seed) * wsum; int ki = 0;
                while (ki < kit.Length - 1 && x > kit[ki].w) { x -= kit[ki].w; ki++; }
                var K = kit[ki];
                float s = K.min + Rng(ref seed) * (K.max - K.min);
                float yaw = Rng(ref seed) * 360, tilt = (Rng(ref seed) - 0.5f) * 0.25f * Mathf.Rad2Deg;
                var rot = Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, 0);
                m.At(d * (h - K.sink * s), rot, Vector3.one * s);
                K.make(m, s);
                if (K.glow != null) Billboardish(glows, d * (h + K.glowUp * s), 0.8f, H(K.glow), 1);
                placed++;
            }
            Obj(parent, "Props", m.ToMesh(P.name + " props"), Lit());
            // Floating motes and candle glows.
            uint s2 = (uint)(P.idx * 7 + 3);
            Color acc = H(pal.accent) * 0.55f;
            for (int i = 0; i < count / 2; i++)
            {
                Vector3 d = new Vector3(Rng(ref s2) * 2 - 1, Rng(ref s2) * 2 - 1, Rng(ref s2) * 2 - 1).normalized;
                Billboardish(glows, d * (SkateWorld.HeightAt(P, d) + 1.5f + Rng(ref s2) * 7), 0.45f, acc, 1);
            }
            Obj(parent, "Glows and motes", glows.ToMesh(P.name + " motes"), Fx(0, Color.white, 1.2f));
        }

        /// <summary>A small glowing gem: reads as a point of light from any side (no camera facing needed).</summary>
        static void Billboardish(SkateMesh m, Vector3 at, float r, Color c, float a)
        {
            m.Paint(c, a).At(at, Quaternion.Euler(at.x * 7, at.y * 5, at.z * 3), Vector3.one);
            m.Octa(r * 0.6f, 1.3f);
            m.M = Matrix4x4.identity;
        }

        static bool NearRail(Planet P, Vector3 p)
        {
            foreach (var rl in P.rails)
            {
                if (Vector3.Distance(rl.center, p) > rl.rad + 4) continue;
                foreach (var q in rl.pts) if ((q - p).sqrMagnitude < 16) return true;
            }
            return false;
        }

        static void Aurora(Planet P, Transform parent)
        {
            float R = P.radius;
            for (int i = 0; i < 2; i++)
            {
                int sgn = i == 0 ? 1 : -1;
                float h = T.AuroraHeight * R + 10, r0 = T.AuroraRing * R, r1 = r0 * 1.2f;
                var m = new SkateMesh();
                int seg = 96, rows = 8;
                // Open cylinder with uv.x round, uv.y up (the shader reads them; vertices unshared).
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                for (int y = 0; y <= rows; y++)
                    for (int s = 0; s <= seg; s++)
                    {
                        float a = s / (float)seg * Mathf.PI * 2, t = y / (float)rows;
                        float r = Mathf.Lerp(r1, r0, t);
                        verts.Add(new Vector3(Mathf.Cos(a) * r, (t - 0.5f) * h, Mathf.Sin(a) * r));
                        uvs.Add(new Vector2(s / (float)seg, t));
                    }
                for (int y = 0; y < rows; y++)
                    for (int s = 0; s < seg; s++)
                    {
                        int a = y * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                        tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
                    }
                var mesh = new Mesh { name = "Aurora" };
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var mat = Fx(4, H(T.Aurora[0]));
                mat.SetColor("_Color2", H(T.Aurora[1])); mat.SetColor("_Color3", H(T.Aurora[2]));
                mat.SetVector("_P0", new Vector4(T.AuroraStrength, P.idx * 3.7f + i, 0, 0));
                var go = Obj(parent, i == 0 ? "Aurora (north)" : "Aurora (south)", mesh, mat);
                float b0 = R * Mathf.Cos(Mathf.Asin(Mathf.Min(0.95f, T.AuroraRing))) + 4;
                go.transform.localPosition = new Vector3(0, sgn * (b0 + h / 2 + R * 0.05f), 0);
                if (sgn < 0) go.transform.localRotation = Quaternion.Euler(180, 0, 0);
            }
        }
    }
}
