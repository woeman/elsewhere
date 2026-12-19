using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Streams the endless Pale around a focus point: faceted terrain chunks (with scenery shards up the
    /// walls), the ice features near the rider, rime wisps and the Turn markers. Shapes come from
    /// PaleLand, looks from PaleArt. Builds a couple of chunks a frame, nearest first.
    /// </summary>
    public class PaleStreamer
    {
        public const int Chunk = 96, Cell = 2, N = Chunk / Cell, Radius = 3;

        public class Wisp { public GameObject go; public Vector3 pos; public string chain; public int i, n; public float spin; }

        readonly PaleArt art;
        readonly Transform root;
        readonly Dictionary<long, GameObject> chunks = new Dictionary<long, GameObject>();
        readonly Dictionary<string, GameObject> features = new Dictionary<string, GameObject>();
        readonly Dictionary<string, GameObject> turns = new Dictionary<string, GameObject>();
        public readonly Dictionary<string, Wisp> wisps = new Dictionary<string, Wisp>();
        public readonly HashSet<string> collected = new HashSet<string>();
        readonly List<(int d, int i, int j)> todo = new List<(int, int, int)>();
        readonly HashSet<long> want = new HashSet<long>();
        readonly List<long> drop = new List<long>();

        public PaleStreamer(PaleArt art, Transform parent)
        {
            this.art = art;
            root = new GameObject("Pale land").transform;
            root.SetParent(parent, false);
        }

        static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        GameObject BuildChunk(int ci, int cj)
        {
            float x0 = ci * Chunk, z0 = cj * Chunk;
            int W = N + 1;
            var H = new float[W * W];
            var D = new float[W * W];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    double x = x0 + i * Cell, z = z0 + j * Cell;
                    double h = PaleLand.Height(x, z);
                    H[j * W + i] = (float)h;
                    D[j * W + i] = (float)System.Math.Max(0, PaleLand.BaseHeight(x, z) - h);
                }
            var m = new PaleMesh();
            void Tri(Vector3 a, Vector3 b, Vector3 c, float depth)
            {
                // Front face up: Unity's front is Cross(b - a, c - a) pointing out.
                var n = Vector3.Cross(b - a, c - a);
                if (n.y < 0) { var t = b; b = c; c = t; n = -n; }
                var mid = (a + b + c) / 3f;
                m.Tri(a, b, c, art.TerrainColour(mid.x, mid.y, mid.z, Mathf.Abs(n.normalized.y), depth));
            }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int i00 = j * W + i, i10 = i00 + 1, i01 = i00 + W, i11 = i01 + 1;
                    float xa = x0 + i * Cell, xb = xa + Cell, za = z0 + j * Cell, zb = za + Cell;
                    float dep = (D[i00] + D[i10] + D[i01] + D[i11]) / 4;
                    var p00 = new Vector3(xa, H[i00], za); var p10 = new Vector3(xb, H[i10], za);
                    var p01 = new Vector3(xa, H[i01], zb); var p11 = new Vector3(xb, H[i11], zb);
                    if (((i + j) & 1) == 0) { Tri(p00, p01, p10, dep); Tri(p10, p01, p11, dep); }
                    else { Tri(p00, p11, p10, dep); Tri(p00, p01, p11, dep); }
                }
            // Scenery shards up the steeper walls (no collision).
            int seed = unchecked(ci * 73856093 ^ cj * 19349663);
            for (int s = 0; s < 7; s++)
            {
                float x = x0 + (float)PaleNoise.Hash2(seed, s, 1) * Chunk, z = z0 + (float)PaleNoise.Hash2(seed, s, 2) * Chunk;
                var fr = PaleLand.ValleyFrame(x, z);
                if (System.Math.Abs(fr.l) < fr.floor + 25) continue;
                float r = 2 + (float)PaleNoise.Hash2(seed, s, 3) * 5;
                art.AddWallShard(m, new Vector3(x, PaleLand.H(x, z) - 1.5f, z), r, r * (2 + (float)PaleNoise.Hash2(seed, s, 4) * 3), (seed + s) & 0x7fffffff);
            }
            var go = m.Make(root, $"Chunk {ci},{cj}", art.Terrain);
            return go;
        }

        public void Update(Vector3 focus)
        {
            int ci = Mathf.FloorToInt(focus.x / Chunk), cj = Mathf.FloorToInt(focus.z / Chunk);
            want.Clear(); todo.Clear();
            for (int dj = -Radius; dj <= Radius; dj++)
                for (int di = -Radius; di <= Radius; di++)
                {
                    if (di * di + dj * dj > (Radius + 0.5f) * (Radius + 0.5f)) continue;
                    long k = Key(ci + di, cj + dj);
                    want.Add(k);
                    if (!chunks.ContainsKey(k)) todo.Add((di * di + dj * dj, ci + di, cj + dj));
                }
            todo.Sort((a, b) => a.d.CompareTo(b.d));
            int budget = chunks.Count < 4 ? 40 : 2;
            foreach (var t in todo)
            {
                if (budget-- <= 0) break;
                chunks[Key(t.i, t.j)] = BuildChunk(t.i, t.j);
            }
            drop.Clear();
            foreach (var kv in chunks) if (!want.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var k in drop) { Kill(chunks[k]); chunks.Remove(k); }
            UpdateFeatures(focus);
            UpdateTurns(focus);
        }

        static void Kill(GameObject go)
        {
            if (!go) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh) Object.Destroy(mf.sharedMesh);
            Object.Destroy(go);
        }

        readonly HashSet<string> wantF = new HashSet<string>();
        readonly List<string> dropS = new List<string>();

        void UpdateFeatures(Vector3 focus)
        {
            int k = PaleLand.ValleyFrame(focus.x, focus.z).k;
            int j0 = Mathf.FloorToInt(focus.z / (float)PaleLand.SlotLength);
            wantF.Clear();
            for (int kk = k - 1; kk <= k + 1; kk++)
                for (int j = j0 - 3; j <= j0 + 5; j++)
                {
                    var f = PaleLand.FeatureAt(kk, j);
                    if (f.type == PaleLand.Kind.None && (j & 1) != 0) continue;
                    // Only the neighbour valleys' features if they're close in x.
                    if (kk != k && System.Math.Abs(PaleLand.ValleyX(kk, f.side, f.z0) - focus.x) > 380) continue;
                    wantF.Add(f.id);
                    if (!features.ContainsKey(f.id)) features[f.id] = MakeFeature(f);
                }
            dropS.Clear();
            foreach (var kv in features) if (!wantF.Contains(kv.Key)) dropS.Add(kv.Key);
            foreach (var id in dropS)
            {
                Kill(features[id]); features.Remove(id);
                var gone = new List<string>();
                foreach (var w in wisps) if (w.Value.chain == id) gone.Add(w.Key);
                foreach (var g in gone) wisps.Remove(g);
            }
        }

        // Rime wisps: a chain of seven along a weaving line (or arcing over a kicker's lip).
        void AddWisps(PaleLand.Feature f, Transform g)
        {
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                double z, l, lift;
                if (f.type == PaleLand.Kind.Kicker) { z = f.zk + f.len + 3 + i * 3.2; l = f.side; lift = 1.6 + 5.5 * System.Math.Sin(System.Math.PI * (i + 0.5) / n); }
                else { z = f.z0 + 12 + i * 8; l = f.side * 0.6 + 7 * System.Math.Sin(i * 0.9 + f.j); lift = 1.3; }
                double x = PaleLand.ValleyX(f.k, l, z);
                string id = f.id + "#" + i;
                if (collected.Contains(id)) continue;
                var go = art.MakeWisp(g);
                var p = new Vector3((float)x, (float)(PaleLand.Height(x, z) + lift), (float)z);
                go.transform.position = p;
                wisps[id] = new Wisp { go = go, pos = p, chain = f.id, i = i, n = n, spin = (i * 1.7f + f.j) % 6.28f };
            }
        }

        GameObject MakeFeature(PaleLand.Feature f)
        {
            var g = new GameObject("Feature " + f.id).transform;
            g.SetParent(root, false);
            if (f.type == PaleLand.Kind.None || f.type == PaleLand.Kind.Kicker) AddWisps(f, g);
            switch (f.type)
            {
                case PaleLand.Kind.Tunnel: art.MakeTunnel(g, f); break;
                case PaleLand.Kind.Seracs: foreach (var s in f.shards) art.MakeSerac(g, s); break;
                case PaleLand.Kind.Frozen: art.MakeFrozen(g, f.block); break;
                case PaleLand.Kind.Falls: art.MakeFalls(g, f.rail); break;
                case PaleLand.Kind.Crevasse:
                    foreach (var b in f.bridges)
                    {
                        double z = f.zc + f.skew * (b.l - f.side);
                        double x = PaleLand.ValleyX(f.k, b.l, z);
                        art.MakeBridge(g, new Vector3((float)x, (float)PaleLand.BaseHeight(x, z), (float)z), (float)b.half, (float)f.width, 0);
                    }
                    break;
                case PaleLand.Kind.Kicker:
                    {
                        double z = f.zk + f.len;
                        double xl = PaleLand.ValleyX(f.k, f.side - f.halfWidth - 1, z), xr = PaleLand.ValleyX(f.k, f.side + f.halfWidth + 1, z);
                        art.MakeKickerFlags(g, new Vector3((float)xl, (float)PaleLand.Height(xl, z), (float)z), new Vector3((float)xr, (float)PaleLand.Height(xr, z), (float)z));
                    }
                    break;
            }
            return g.gameObject;
        }

        readonly HashSet<string> wantT = new HashSet<string>();

        void UpdateTurns(Vector3 focus)
        {
            double zt = PaleLand.NextTurnZ(focus.z - 400);
            wantT.Clear();
            foreach (double z in new[] { zt, zt + PaleLand.BottomEvery })
            {
                if (System.Math.Abs(z - focus.z) > 700) continue;
                int k = PaleLand.ValleyFrame(focus.x, z).k;
                string id = k + ":" + z;
                wantT.Add(id);
                if (!turns.ContainsKey(id))
                {
                    double x = PaleLand.ValleyX(k, 0, z);
                    turns[id] = art.MakeTurnMarker(root, new Vector3((float)x, (float)PaleLand.Height(x, z), (float)z));
                }
            }
            dropS.Clear();
            foreach (var kv in turns) if (!wantT.Contains(kv.Key)) dropS.Add(kv.Key);
            foreach (var id in dropS) { Kill(turns[id]); turns.Remove(id); }
        }

        /// <summary>Take a wisp (it has been collected).</summary>
        public void Collect(string id)
        {
            if (!wisps.TryGetValue(id, out var w)) return;
            collected.Add(id);
            if (w.go) Object.Destroy(w.go);
            wisps.Remove(id);
        }
    }
}
