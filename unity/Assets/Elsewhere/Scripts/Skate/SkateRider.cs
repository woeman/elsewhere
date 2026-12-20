using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Skate
{
    /// <summary>
    /// The rider and the board, as seen: The Commuter (the player's warlock, as on Haven Isle) standing
    /// sideways on a deck in regular or goofy stance, crouching, leaning, grabbing, and the board turning
    /// under him for flips. A hooded stand-in shows if his model isn't in the project. Art side: the deck
    /// graphic is drawn from a BoardRecipe in SkateTheme (a stand-in until ChatGPT draws real decks).
    /// </summary>
    public class SkateRider
    {
        public Transform root, lean, body, boardPivot, board;
        public GltfWarlock commuter;
        Material boardMat;
        const float DeckTop = 0.095f;

        public static SkateRider Build(Transform parent)
        {
            var r = new SkateRider();
            r.root = new GameObject("Skater").transform;
            r.root.SetParent(parent, false);
            r.boardPivot = new GameObject("Board pivot").transform;
            r.boardPivot.SetParent(r.root, false);
            r.lean = new GameObject("Lean").transform;
            r.lean.SetParent(r.root, false);
            r.body = new GameObject("Body").transform;
            r.body.SetParent(r.lean, false);
            r.body.localPosition = new Vector3(0, DeckTop, 0);
            r.boardMat = SkateArt.Lit(0.25f, 1.2f);
            r.commuter = GltfWarlock.Load(r.body, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            if (!r.commuter) StandIn(r.body);
            return r;
        }

        static void StandIn(Transform body)
        {
            var t = SkateTheme.Current;
            var m = new SkateMesh();
            m.Paint(t.Cloak);
            m.Lathe(new[] { new Vector2(0.12f, 0), new Vector2(0.36f, 0.05f), new Vector2(0.3f, 0.7f), new Vector2(0.2f, 1.3f), new Vector2(0.0f, 1.42f) }, 9);
            m.Paint(t.CloakTrim, 0.3f).At(new Vector3(0, 0.06f, 0));
            m.Column(0.37f, 0.36f, 0.05f, 9, false);
            m.Paint(t.Hood).At(new Vector3(0, 1.5f, 0.02f), Quaternion.identity, new Vector3(1, 1.15f, 1));
            m.Ico(0.2f);
            m.Paint(t.RiderGlow, 2f).At(new Vector3(0, 1.5f, 0.17f));
            m.Octa(0.035f, 0.6f);
            m.Make(body, "Hooded stand-in", SkateArt.Lit(0.3f));
        }

        /// <summary>Swap the deck for this recipe (rebuilds the board mesh).</summary>
        public void SetBoard(BoardRecipe recipe)
        {
            if (board) Object.Destroy(board.gameObject);
            board = BuildBoard(recipe, boardMat).transform;
            board.SetParent(boardPivot, false);
        }

        // ---- The board ------------------------------------------------------------------------------
        const float Half = 0.41f, HalfW = 0.105f, Flat = 0.26f, Thick = 0.025f;

        static float DeckWidth(float z)
        {
            float az = Mathf.Abs(z), body = Half - HalfW;
            if (az <= body) return HalfW;
            float k = az - body;
            return Mathf.Sqrt(Mathf.Max(0, HalfW * HalfW - k * k));
        }

        static float Kick(float z) { float az = Mathf.Abs(z); return az > Flat ? (az - Flat) * 0.45f : 0; }

        /// <summary>0 = deck colour, 1 = colour a, 2 = colour b, for the underside graphic.</summary>
        static int Graphic(string motif, float u, float v)
        {
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            switch (motif)
            {
                case "spiral": { float a = Mathf.Atan2(v, u * 2.5f), r = Mathf.Sqrt(u * u * 6 + v * v); return Mathf.Repeat(r * 3 - a / Mathf.PI, 1) < 0.5f ? 1 : (r < 0.25f ? 2 : 0); }
                case "ribs": return au < 0.7f && Mathf.Repeat(au * 9, 1) < 0.45f && av < 0.75f ? 1 : (av < 0.12f ? 2 : 0);
                case "bell": return au < 0.45f && av < 0.3f + (0.45f - au) * 0.9f ? 1 : (au > 0.75f ? 2 : 0);
                case "waves": return Mathf.Repeat(u * 5 + Mathf.Sin(v * 6) * 0.3f, 1) < 0.35f ? 1 : (Mathf.Repeat(u * 5 + 0.5f, 1) < 0.12f ? 2 : 0);
                case "flame": return av < 0.9f - Mathf.Abs(Mathf.Sin(u * 9)) * 0.5f - au * 0.4f ? (av < 0.35f ? 2 : 1) : 0;
                case "stars": return Mathf.Repeat(u * 13.7f + v * 5.1f, 1) < 0.08f ? 1 : (au < 0.3f && av < 0.3f ? 2 : 0);
                case "visor": return au < 0.18f && av < 0.8f ? 1 : (au < 0.45f ? 2 : 0);
                case "feather": return Mathf.Repeat(u * 7 + av * 1.5f, 1) < 0.4f && av > 0.1f ? 1 : (av < 0.1f ? 2 : 0);
                case "crown": return au < 0.35f && (av < 0.45f || Mathf.Repeat(v * 3, 1) < 0.3f) ? 1 : (au > 0.8f ? 2 : 0);
                case "moth": return au < 0.5f && av < 0.85f - au ? (au < 0.12f ? 2 : 1) : 0;
                case "orbits": { float r = Mathf.Sqrt(u * u * 4 + v * v); return Mathf.Repeat(r * 4, 1) < 0.18f ? 1 : (r < 0.15f ? 2 : 0); }
                case "rails": return av > 0.35f && av < 0.5f ? 1 : (Mathf.Repeat(u * 8, 1) < 0.18f && av < 0.35f ? 2 : 0);
            }
            return au < 0.3f ? 1 : 0;
        }

        internal static GameObject BuildBoard(BoardRecipe r, Material mat)
        {
            var m = new SkateMesh();
            Color deck = SkateTheme.Hex(r.deck), a = SkateTheme.Hex(r.a), b = SkateTheme.Hex(r.b), grip = SkateTheme.Hex("#17131c");
            const int NZ = 28, NX = 4;
            const float baseY = 0.07f;
            Vector3 P(float z, float xf, float dy) => new Vector3(DeckWidth(z) * xf, baseY + Kick(z) + dy, z);
            for (int i = 0; i < NZ; i++)
            {
                float z0 = -Half + 2 * Half * i / NZ, z1 = -Half + 2 * Half * (i + 1) / NZ;
                for (int j = 0; j < NX; j++)
                {
                    float x0 = -1 + 2f * j / NX, x1 = -1 + 2f * (j + 1) / NX;
                    // Top: grip tape, a stripe of deck colour at the very edges.
                    Color top = (j == 0 || j == NX - 1) && (i == 0 || i == NZ - 1) ? deck : grip;
                    m.Paint(top);
                    m.TriOut(P(z0, x0, Thick), P(z1, x0, Thick), P(z1, x1, Thick), new Vector3(0, -1, 0));
                    m.TriOut(P(z0, x0, Thick), P(z1, x1, Thick), P(z0, x1, Thick), new Vector3(0, -1, 0));
                    // Bottom: the graphic.
                    float u = (z0 + z1) / 2 / Half, v = (x0 + x1) / 2;
                    int g = Graphic(r.motif, u, v);
                    m.Paint(g == 1 ? a : g == 2 ? b : deck, g > 0 ? 0.25f : 0);
                    m.TriOut(P(z0, x0, 0), P(z1, x1, 0), P(z1, x0, 0), new Vector3(0, 1, 0));
                    m.TriOut(P(z0, x0, 0), P(z0, x1, 0), P(z1, x1, 0), new Vector3(0, 1, 0));
                }
                // Edges.
                m.Paint(deck);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = new Vector3(0, baseY + Kick((z0 + z1) / 2) + Thick / 2, (z0 + z1) / 2);
                    m.TriOut(P(z0, side, 0), P(z1, side, 0), P(z1, side, Thick), c);
                    m.TriOut(P(z0, side, 0), P(z1, side, Thick), P(z0, side, Thick), c);
                }
            }
            // Trucks and wheels.
            Color metal = SkateTheme.Hex("#b9b3c4"), wheel = SkateTheme.Hex(r.wheels);
            foreach (float tz in new[] { -0.25f, 0.25f })
            {
                m.Paint(metal).At(new Vector3(0.095f, 0.03f, tz), Quaternion.Euler(0, 0, 90), Vector3.one);
                m.Column(0.012f, 0.012f, 0.19f, 5, true, true);
                m.At(new Vector3(0, 0.03f, tz), Quaternion.identity, Vector3.one);
                m.Column(0.02f, 0.014f, 0.045f, 5);
                foreach (float wx in new[] { -0.088f, 0.088f })
                {
                    m.Paint(wheel, 0.15f).At(new Vector3(wx - 0.015f, 0.028f, tz), Quaternion.Euler(0, 0, -90), Vector3.one);
                    m.Column(0.028f, 0.028f, 0.03f, 8, true, true);
                }
            }
            m.M = Matrix4x4.identity;
            return m.Make(null, "Board: " + r.name, mat);
        }

        // ---- Pose -------------------------------------------------------------------------------------
        /// <summary>
        /// Place and pose. up/fwd are world directions (fwd = the board's nose). flip angles in radians.
        /// bail 0..1 tips him over.
        /// </summary>
        public void Pose(Vector3 pos, Vector3 up, Vector3 fwd, int stance, float crouch, float lean, float grab,
                         float roll, float yaw, float pitch, float lift, float bail, bool airy, float t)
        {
            root.position = pos;
            Vector3 f = (fwd - up * Vector3.Dot(fwd, up));
            if (f.sqrMagnitude < 1e-6f) f = Vector3.Cross(up, Vector3.right);
            root.rotation = Quaternion.LookRotation(f.normalized, up);
            boardPivot.localPosition = new Vector3(0, lift, 0) + (bail > 0 ? new Vector3(0.5f * bail, 0, 0.6f * bail) : Vector3.zero);
            boardPivot.localRotation = Quaternion.AngleAxis(yaw * Mathf.Rad2Deg, Vector3.up)
                                       * Quaternion.AngleAxis(pitch * Mathf.Rad2Deg, Vector3.right)
                                       * Quaternion.AngleAxis(roll * Mathf.Rad2Deg + bail * 160, Vector3.forward);
            // He stands sideways: regular (left foot forward) faces the right of the nose.
            float c = Mathf.Max(crouch, grab * 0.9f);
            this.lean.localRotation = Quaternion.AngleAxis(-lean * 12f - bail * 80f, Vector3.forward);
            this.lean.localPosition = new Vector3(0, airy ? lift * 0.9f : 0, 0);
            body.localRotation = Quaternion.Euler(0, stance > 0 ? 90 : -90, 0);
            body.localPosition = new Vector3(0, DeckTop - bail * 0.2f, 0);
            if (commuter)
            {
                commuter.transform.localScale = new Vector3(1, 1 - c * 0.28f, 1);
                commuter.transform.localRotation = Quaternion.Euler(grab > 0.5f ? 18 : c * 8, 0, 0);
                commuter.Drive(new WarlockMotion { grounded = true, riding = true });
            }
            else body.localScale = new Vector3(1, 1 - c * 0.3f, 1);
        }
    }

    /// <summary>Rings on pops and landings, grind sparks, the speed trail and the tether to a passing planet.</summary>
    public class SkateFxKit
    {
        class Ring { public Transform t; public Material m; public float life, max, size; public Color c; }
        class Spark { public Transform t; public Vector3 v; public float life; }
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Spark> sparks = new List<Spark>();
        int ringNext, sparkNext;
        public TrailRenderer trail;
        public LineRenderer tether;
        Color trailColour;

        public static SkateFxKit Build(Transform parent)
        {
            var k = new SkateFxKit();
            var t = SkateTheme.Current;
            var ringMesh = new SkateMesh();
            for (int i = 0; i < 40; i++)
            {
                float a0 = i * Mathf.PI * 2 / 40, a1 = (i + 1) * Mathf.PI * 2 / 40;
                Vector3 i0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.82f, i1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.82f;
                ringMesh.Tri(i0, i0 / 0.82f, i1 / 0.82f, Color.white, 1);
                ringMesh.Tri(i0, i1 / 0.82f, i1, Color.white, 1);
            }
            var mesh = ringMesh.ToMesh("Skate ring");
            for (int i = 0; i < 12; i++)
            {
                var go = new GameObject("Ring");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var m = SkateArt.Fx(0, Color.white);
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
                go.SetActive(false);
                k.rings.Add(new Ring { t = go.transform, m = m });
            }
            var sm = new SkateMesh(); sm.Paint(Color.white, 1); sm.Octa(0.05f, 1.6f);
            var sMesh = sm.ToMesh("Spark");
            var sMat = SkateArt.Fx(0, SkateTheme.Hex(t.GrindSpark), 2f);
            for (int i = 0; i < 60; i++)
            {
                var go = new GameObject("Spark");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = sMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = sMat;
                go.SetActive(false);
                k.sparks.Add(new Spark { t = go.transform });
            }
            var tg = new GameObject("Trail");
            tg.transform.SetParent(parent, false);
            k.trail = tg.AddComponent<TrailRenderer>();
            k.trail.time = 1.1f; k.trail.minVertexDistance = 0.25f;
            k.trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.22f), new Keyframe(1, 0));
            k.trail.sharedMaterial = SkateArt.Fx(0, Color.white, 1.3f);
            k.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            k.trailColour = SkateTheme.Hex(t.Trail);
            var lg = new GameObject("Tether");
            lg.transform.SetParent(parent, false);
            k.tether = lg.AddComponent<LineRenderer>();
            k.tether.positionCount = 2; k.tether.startWidth = 0.35f; k.tether.endWidth = 3f;
            k.tether.sharedMaterial = SkateArt.Fx(0, SkateTheme.Hex(t.Tether));
            k.tether.enabled = false;
            return k;
        }

        public void RingAt(Vector3 pos, Vector3 up, Color c, float size, float life)
        {
            var r = rings[ringNext]; ringNext = (ringNext + 1) % rings.Count;
            r.t.position = pos + up * 0.05f;
            r.t.rotation = Quaternion.FromToRotation(Vector3.up, up);
            r.life = r.max = life; r.size = size; r.c = c;
            r.t.gameObject.SetActive(true);
        }

        public void SparkAt(Vector3 pos, Vector3 dir, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var s = sparks[sparkNext]; sparkNext = (sparkNext + 1) % sparks.Count;
                s.t.position = pos;
                s.v = -dir * (2 + Random.value * 3) + Random.insideUnitSphere * 2.5f;
                s.life = 0.35f + Random.value * 0.25f;
                s.t.gameObject.SetActive(true);
            }
        }

        public void TrailTo(Vector3 pos, float opacity, bool jump)
        {
            if (jump) trail.Clear();
            trail.transform.position = pos;
            var c = trailColour; c.a = opacity;
            trail.startColor = c; trail.endColor = new Color(c.r, c.g, c.b, 0);
        }

        public void Tether(Vector3 from, Vector3 to, bool on, float t)
        {
            tether.enabled = on;
            if (!on) return;
            tether.SetPosition(0, from); tether.SetPosition(1, Vector3.Lerp(from, to, 0.85f));
            float a = 0.25f + 0.15f * Mathf.Sin(t * 6);
            tether.startColor = new Color(1, 1, 1, a); tether.endColor = new Color(1, 1, 1, 0);
        }

        public void Update(float dt)
        {
            foreach (var r in rings)
            {
                if (r.life <= 0) continue;
                r.life -= dt;
                if (r.life <= 0) { r.t.gameObject.SetActive(false); continue; }
                float k = 1 - r.life / r.max;
                r.t.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, 1 - (1 - k) * (1 - k)) * r.size;
                r.m.SetColor("_BaseColor", r.c * (1 - k) * 1.5f);
            }
            foreach (var s in sparks)
            {
                if (s.life <= 0) continue;
                s.life -= dt;
                if (s.life <= 0) { s.t.gameObject.SetActive(false); continue; }
                s.t.position += s.v * dt;
                s.t.localScale = Vector3.one * Mathf.Clamp01(s.life * 3);
            }
        }
    }
}
