using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// The endless Wend: the sea is cut into square chunks, made as the ship nears them and thrown away
    /// behind it. Each chunk is seeded from its square, so the same water always holds the same
    /// archipelago (faceted islands with beaches, glowing moss, mushrooms, crooked pines, crystals and
    /// ruined gothic spires), lone skerries, sea stacks and whirlpools. Same rules as prototypes/wend/world.js.
    /// </summary>
    public class WendWorld : MonoBehaviour
    {
        public const float Chunk = 380f;
        const int Keep = 2;

        class Bit { public GameObject go; public List<Vector3> rocks = new List<Vector3>(), whirls = new List<Vector3>(), isles = new List<Vector3>(); public List<Transform> spin = new List<Transform>(); public List<Bottle> bottles = new List<Bottle>(); }

        /// <summary>A message in a bottle, bobbing. Sail or surf through it to read it.</summary>
        public class Bottle { public Transform t; public float x, z, bob; public bool taken; }
        public readonly List<Bottle> Bottles = new List<Bottle>();

        readonly Dictionary<long, Bit> chunks = new Dictionary<long, Bit>();
        readonly List<Transform> spinners = new List<Transform>();
        int seed = 1;
        Vector3 origin;   // the realm's centre; chunks near it are left clear for the arrival
        SeaRealm realm;

        /// <summary>Archipelago centres nearby (x, z, radius), for the seafarer's "land ho".</summary>
        public readonly List<Vector3> Isles = new List<Vector3>();

        public static WendWorld Make(Transform parent, SeaRealm r)
        {
            var go = new GameObject("Wend world");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WendWorld>();
            w.realm = r; w.origin = r.Centre;
            return w;
        }

        public void Reseed(int s)
        {
            foreach (var b in chunks.Values) WendLook.Kill(b.go);
            chunks.Clear();
            seed = s;
        }

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        public void Stream(Vector3 focus)
        {
            int cx = Mathf.FloorToInt(focus.x / Chunk), cz = Mathf.FloorToInt(focus.z / Chunk);
            var want = new HashSet<long>();
            for (int i = -Keep; i <= Keep; i++)
                for (int j = -Keep; j <= Keep; j++)
                {
                    long k = Key(cx + i, cz + j);
                    want.Add(k);
                    if (!chunks.ContainsKey(k)) chunks[k] = MakeChunk(cx + i, cz + j);
                }
            var drop = new List<long>();
            foreach (var kv in chunks) if (!want.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var k in drop) { WendLook.Kill(chunks[k].go); chunks.Remove(k); }

            realm.Rocks.Clear(); realm.Whirls.Clear(); WendSea.Whirls.Clear(); Isles.Clear(); spinners.Clear(); Bottles.Clear();
            foreach (var b in chunks.Values)
            {
                realm.Rocks.AddRange(b.rocks);
                realm.Whirls.AddRange(b.whirls);
                foreach (var w in b.whirls)
                    if (Mathf.Abs(w.x - focus.x) < 420f && Mathf.Abs(w.y - focus.z) < 420f) WendSea.Whirls.Add(w);
                Isles.AddRange(b.isles);
                spinners.AddRange(b.spin);
                foreach (var bt in b.bottles) if (!bt.taken) Bottles.Add(bt);
            }
        }

        void Update()
        {
            float t = Time.time;
            foreach (var s in spinners) if (s) s.localRotation = Quaternion.Euler(0f, -t * 80f, 0f);
            foreach (var b in Bottles)
                if (b.t) b.t.position = new Vector3(b.x, HavenIsle.SeaLevel + WendSea.Sample(b.x, b.z) + 0.15f + Mathf.Sin(t * 2f + b.bob) * 0.1f, b.z);
        }

        /// <summary>The rock or island at (x, z), padded, if any: (x, z, radius).</summary>
        public Vector3? Hit(float x, float z, float pad)
        {
            foreach (var k in realm.Rocks)
            {
                float dx = x - k.x, dz = z - k.y, R = k.z + pad;
                if (dx * dx + dz * dz < R * R) return k;
            }
            return null;
        }

        // ------------------------------------------------------------------ making a chunk

        class Paint
        {
            readonly Dictionary<Material, MeshBuilder> by = new Dictionary<Material, MeshBuilder>();
            public MeshBuilder this[Material m] { get { if (!by.TryGetValue(m, out var b)) by[m] = b = new MeshBuilder(); return b; } }
            public void Emit(Transform parent) { int i = 0; foreach (var kv in by) WendLook.Piece(parent, "Wend chunk part " + i++, kv.Value, kv.Key); }
        }

        Bit MakeChunk(int cx, int cz)
        {
            var b = new Bit();
            b.go = new GameObject("Wend chunk " + cx + "," + cz);
            b.go.transform.SetParent(transform, false);
            b.go.layer = 2;
            var r = new System.Random(unchecked(cx * 73856093 ^ cz * 19349663 ^ seed * 83492791));
            float R() => (float)r.NextDouble();
            float ox = cx * Chunk, oz = cz * Chunk;
            bool nearStart = new Vector2(ox + Chunk / 2f - origin.x, oz + Chunk / 2f - origin.z).magnitude < Chunk * 0.9f;
            var I = WendArt.D.isles;
            var p = new Paint();

            if (R() < 0.42f && !nearStart)
            {
                float ax = ox + 70f + R() * (Chunk - 140f), az = oz + 70f + R() * (Chunk - 140f);
                int n = 3 + (int)(R() * 6f);
                b.isles.Add(new Vector3(ax, az, 120f));
                for (int i = 0; i < n; i++)
                {
                    float a = R() * Mathf.PI * 2f, d = i == 0 ? 0f : 30f + R() * 95f;
                    float x = ax + Mathf.Cos(a) * d, z = az + Mathf.Sin(a) * d, rad = (i == 0 ? 26f : 8f) + R() * 20f;
                    if (Overlaps(b.rocks, x, z, rad + 6f)) continue;
                    Island(p, x, z, rad, r);
                    b.rocks.Add(new Vector3(x, z, rad * 0.92f));
                }
                int stacks = 4 + (int)(R() * 6f);
                for (int i = 0; i < stacks; i++)
                {
                    float a = R() * Mathf.PI * 2f, d = 90f + R() * 60f, x = ax + Mathf.Cos(a) * d, z = az + Mathf.Sin(a) * d, rad = 2f + R() * 4f;
                    if (Overlaps(b.rocks, x, z, rad + 4f)) continue;
                    float h = 8f + R() * 14f;
                    p[WendLook.Lit(I.rock)].Tapered(new Vector3(x, -4f, z), rad, rad * 0.55f, h + 4f, 6);
                    p[WendLook.Lit(I.moss)].Rock(new Vector3(x, h, z), new Vector3(rad * 0.6f, 1.2f, rad * 0.6f), r.Next(), 0.3f, 6, 3);
                    b.rocks.Add(new Vector3(x, z, rad + 0.5f));
                }
            }
            else if (R() < 0.35f && !nearStart)
            {
                float x = ox + 60f + R() * (Chunk - 120f), z = oz + 60f + R() * (Chunk - 120f), rad = 6f + R() * 10f;
                Island(p, x, z, rad, r);
                b.rocks.Add(new Vector3(x, z, rad * 0.92f));
            }

            // Will: "Make sure there are some whirlpools."
            if (R() < 0.38f)
                for (int tries = 0; tries < 6; tries++)
                {
                    float x = ox + 50f + R() * (Chunk - 100f), z = oz + 50f + R() * (Chunk - 100f), rad = 22f + R() * 14f;
                    if (Overlaps(b.rocks, x, z, rad * 1.8f)) continue;
                    if (new Vector2(x - origin.x, z - origin.z).magnitude < 160f) continue;
                    b.whirls.Add(new Vector3(x, z, rad));
                    b.spin.Add(WhirlFx(b.go.transform, x, z, rad));
                    break;
                }

            // Messages in bottles: about one chunk in two has one adrift.
            if (R() < 0.5f)
            {
                float x = ox + 30f + R() * (Chunk - 60f), z = oz + 30f + R() * (Chunk - 60f);
                if (!Overlaps(b.rocks, x, z, 8f)) b.bottles.Add(MakeBottle(b.go.transform, x, z, R() * 6f));
            }

            p.Emit(b.go.transform);
            return b;
        }

        static bool Overlaps(List<Vector3> rocks, float x, float z, float pad)
        {
            foreach (var k in rocks) if (new Vector2(k.x - x, k.y - z).magnitude < k.z + pad) return true;
            return false;
        }

        void Island(Paint p, float x, float z, float rad, System.Random r)
        {
            float R() => (float)r.NextDouble();
            var I = WendArt.D.isles;
            float height = rad * (0.35f + R() * 0.55f);
            int seg = rad > 20f ? 11 : 8;
            // Beach skirt, rocky body, glowing moss crown: three faceted lumps.
            p[WendLook.Lit(I.sand)].Rock(new Vector3(x, -1.2f, z), new Vector3(rad * 1.08f, 1.9f, rad * 1.08f), r.Next(), 0.22f, seg, 3);
            p[WendLook.Lit(I.rock)].Rock(new Vector3(x, -2.5f, z), new Vector3(rad * 0.95f, height, rad * 0.95f), r.Next(), 0.32f, seg, 5);
            p[WendLook.Lit(WendArt.C(I.moss), WendArt.C(I.mossGlow) * 0.15f)].Rock(new Vector3(x, -2.5f + height * 0.72f, z), new Vector3(rad * 0.62f, height * 0.38f, rad * 0.62f), r.Next(), 0.3f, seg, 4);
            float top = -2.5f + height * 0.95f;
            int props = Mathf.FloorToInt(rad / 5f);
            for (int k = 0; k < props; k++)
            {
                float a = R() * Mathf.PI * 2f, d = R() * rad * 0.5f, px = x + Mathf.Cos(a) * d, pz = z + Mathf.Sin(a) * d;
                float py = Mathf.Max(0.5f, top - (d / rad) * height * 0.8f);
                float roll = R();
                if (roll < I.mushroomChance * 0.6f)
                {
                    float s = 1f + R() * 2.6f;
                    string cap = I.mushroomCap[r.Next(I.mushroomCap.Length)];
                    p[WendLook.Lit(I.mushroomStem)].Tapered(new Vector3(px, py, pz), 0.4f * s, 0.25f * s, 2.6f * s, 6);
                    p[WendLook.Glow(cap, 0.9f)].Sphere(new Vector3(px, py + 2.6f * s, pz), new Vector3(1.25f * s, 0.55f * s, 1.25f * s), 7, 3);
                }
                else if (roll < 0.8f)
                {
                    float s = 1f + R() * 1.6f;
                    p[WendLook.Lit(I.rock)].Tapered(new Vector3(px, py, pz), 0.2f * s, 0.12f * s, 2f * s, 5);
                    for (int t = 0; t < 3; t++) p[WendLook.Lit(I.pine)].Cone(new Vector3(px, py + (0.7f + t * 1.25f) * s, pz), (1.5f - t * 0.38f) * s, 2.2f * s, 6);
                }
                else if (R() < I.crystalChance * 2f)
                {
                    float s = 1f + R() * 2f;
                    p[WendLook.Glow(I.crystal, 1.2f)].Sphere(new Vector3(px, py + 1.6f * s, pz), new Vector3(0.5f * s, 2f * s, 0.5f * s), 4, 2);
                }
            }
            if (rad > 18f && R() < I.spireChance + 0.25f)
            {
                float sx = x + (R() - 0.5f) * rad * 0.4f, sz = z + (R() - 0.5f) * rad * 0.4f, sy = top - 1f, h = 14f + R() * 16f;
                p[WendLook.Lit(I.ruin)].Tapered(new Vector3(sx, sy - 2f, sz), 3.2f, 2.2f, h + 2f, 8);
                p[WendLook.Lit(I.rock)].Cone(new Vector3(sx, sy + h, sz), 2.6f, h * 0.55f, 8);
                for (int w = 0; w < 4; w++)
                {
                    float a = w * Mathf.PI / 2f;
                    p[WendLook.Glow(I.ruinGlow, 1.4f)].Sphere(new Vector3(sx + Mathf.Cos(a) * 2.4f, sy + h * 0.72f, sz + Mathf.Sin(a) * 2.4f), new Vector3(0.45f, 1.2f, 0.45f), 4, 2);
                }
            }
            else if (rad > 14f && R() < I.arch)
            {
                float a = R() * Mathf.PI;
                Vector3 c = new Vector3(x + Mathf.Cos(a) * rad * 0.9f, -1f, z + Mathf.Sin(a) * rad * 0.9f);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * rad * 0.45f;
                var mb = p[WendLook.Lit(I.rockLight)];
                Vector3 prev = c - side;
                for (int k = 1; k <= 8; k++)
                {
                    float t = k / 8f * Mathf.PI;
                    Vector3 q = c - side * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t) * rad * 0.45f;
                    mb.Beam(prev, q, 3.4f, 3.4f);
                    prev = q;
                }
            }
        }

        Bottle MakeBottle(Transform parent, float x, float z, float bob)
        {
            var B = WendArt.D.bottle;
            var t = new GameObject("Message in a bottle").transform;
            t.SetParent(parent, false);
            t.position = new Vector3(x, HavenIsle.SeaLevel, z);
            var lie = new GameObject("Bottle").transform; lie.SetParent(t, false); lie.localRotation = Quaternion.Euler(0f, bob * 60f, 72f);
            var glass = new MeshBuilder(); glass.Tapered(new Vector3(0f, -0.5f, 0f), 0.32f, 0.28f, 1f, 7); glass.Tapered(new Vector3(0f, 0.5f, 0f), 0.22f, 0.1f, 0.45f, 7);
            WendLook.Piece(lie, "Glass", glass, WendLook.Lit(WendArt.C(B.glass), WendArt.C(B.glow) * 0.6f));
            var cork = new MeshBuilder(); cork.Cylinder(new Vector3(0f, 0.95f, 0f), 0.1f, 0.18f, 6);
            WendLook.Piece(lie, "Cork", cork, WendLook.Lit(B.cork));
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(t, false); light.transform.localPosition = Vector3.up * 0.8f;
            light.type = LightType.Point; light.range = 8f; light.intensity = 1.2f; light.color = WendArt.C(B.glow);
            return new Bottle { t = t, x = x, z = z, bob = bob };
        }

        Transform WhirlFx(Transform parent, float x, float z, float rad)
        {
            var go = new GameObject("Whirlpool");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, HavenIsle.SeaLevel + 0.4f, z);
            go.layer = 2;
            var mb = new MeshBuilder();
            // Three foam arms spiralling down into the funnel.
            for (int arm = 0; arm < 3; arm++)
            {
                Vector3 prevIn = Vector3.zero, prevOut = Vector3.zero;
                for (int i = 0; i <= 40; i++)
                {
                    float k = i / 40f, a = arm * Mathf.PI * 2f / 3f + k * Mathf.PI * 3f, r = rad * (1f - k * 0.9f);
                    float y = -WendSea.WhirlDepth * (1f - r / rad) * (1f - r / rad);
                    float wdt = 0.6f + 1.6f * (1f - k);
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 pin = dir * (r - wdt) + Vector3.up * y, pout = dir * (r + wdt) + Vector3.up * y;
                    if (i > 0) { mb.TriBoth(prevIn, prevOut, pout); mb.TriBoth(prevIn, pout, pin); }
                    prevIn = pin; prevOut = pout;
                }
            }
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Whirlpool foam");
            var rd = go.AddComponent<MeshRenderer>();
            rd.sharedMaterial = WendLook.Glow(WendArt.D.magic.whirl, 0.8f);
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Passable>().why = "whirlpool foam";
            return go.transform;
        }
    }
}
