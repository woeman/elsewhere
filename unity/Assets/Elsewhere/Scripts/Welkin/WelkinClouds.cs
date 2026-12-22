using System;
using UnityEngine;
using UnityEngine.Rendering;
using static Elsewhere.Welkin.WelkinNoise;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// The Fleece and its towers: thousands of soft camera-facing puffs in a grid that follows the camera
    /// (the ordinary cloud deck, small fair-weather cumulus under it, and towering cumulus, some with
    /// anvils, to weave between), plus a far cloud sheet out to the horizon. Ported from the web preview.
    /// All the puffs are one mesh, re-sorted back to front every few frames.
    /// </summary>
    public class WelkinClouds
    {
        const int Cell = 300, GN = 19, Cap = 12, TCell = 1500, TN = 7, TCap = 54;
        const int NPuff = GN * GN * Cap + TN * TN * TCap;

        // Per puff: centre, and (size, spin, shade, fade distance).
        readonly Vector3[] pos = new Vector3[NPuff];
        readonly Vector4[] dat = new Vector4[NPuff];
        struct Slot { public int ci, cj; }
        readonly Slot[] slots = new Slot[GN * GN];

        public class Tower { public float x, z, y0, y1, rad0; public bool anvil; public float Prof(float t) => anvil && t > 0.82f ? rad0 * (0.55f + (t - 0.82f) * 5f) : rad0 * (1f - t * 0.55f); }
        readonly Slot[] tslots = new Slot[TN * TN];
        readonly Tower[] towers = new Tower[TN * TN];

        readonly Mesh mesh;
        readonly Vector3[] mv = new Vector3[NPuff * 4];
        readonly Vector2[] mc = new Vector2[NPuff * 4];
        readonly Vector4[] md = new Vector4[NPuff * 4];
        readonly int[] order = new int[NPuff];
        readonly float[] dist2 = new float[NPuff];
        readonly int[] tris;
        bool dirty = true;
        int frame;
        public readonly Transform Deck;
        public readonly Material PuffMat, DeckMat;

        public WelkinClouds(Transform parent)
        {
            for (int i = 0; i < slots.Length; i++) slots[i] = new Slot { ci = int.MaxValue, cj = int.MaxValue };
            for (int i = 0; i < tslots.Length; i++) tslots[i] = new Slot { ci = int.MaxValue, cj = int.MaxValue };

            mesh = new Mesh { name = "Welkin puffs", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            tris = new int[NPuff * 6];
            var corner = new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            for (int i = 0; i < NPuff; i++)
            {
                for (int k = 0; k < 4; k++) mc[i * 4 + k] = corner[k];
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            mesh.vertices = mv; mesh.uv = mc; mesh.SetUVs(1, md);
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200000f);

            PuffMat = new Material(Shader("WelkinPuff")) { name = "Welkin puffs", mainTexture = PuffTexture() };
            PuffMat.SetFloat("_WkFar", Cell * GN / 2f);
            var go = new GameObject("The Fleece (near puffs)");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = PuffMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;

            DeckMat = new Material(Shader("WelkinDeck")) { name = "Welkin deck" };
            var deck = new GameObject("The Fleece (far sheet)");
            deck.transform.SetParent(parent, false);
            deck.AddComponent<MeshFilter>().sharedMesh = PolarGrid(WelkinArt.SeaR, 70, 96, 200f, "Deck");
            var dr = deck.AddComponent<MeshRenderer>();
            dr.sharedMaterial = DeckMat; dr.shadowCastingMode = ShadowCastingMode.Off; dr.receiveShadows = false;
            Deck = deck.transform;
        }

        public static Shader Shader(string name)
        {
            var s = Resources.Load<Shader>("Welkin/" + name);
            if (!s) { Debug.LogWarning("Elsewhere: shader Welkin/" + name + " missing; using Unlit."); s = UnityEngine.Shader.Find("Universal Render Pipeline/Unlit"); }
            return s;
        }

        /// <summary>A flat polar grid, dense in the middle and sparse far out (the sea and the far cloud sheet).</summary>
        public static Mesh PolarGrid(float rMax, int rings, int segs, float r0, string name)
        {
            var v = new Vector3[1 + rings * segs];
            v[0] = Vector3.zero;
            for (int i = 0; i < rings; i++)
            {
                float r = r0 * Mathf.Pow(rMax / r0, i / (float)(rings - 1));
                for (int j = 0; j < segs; j++) { float a = j / (float)segs * Mathf.PI * 2f; v[1 + i * segs + j] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            }
            var t = new System.Collections.Generic.List<int>();
            for (int j = 0; j < segs; j++) { t.Add(0); t.Add(1 + j); t.Add(1 + (j + 1) % segs); }
            for (int i = 0; i < rings - 1; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = 1 + i * segs + j, b = 1 + i * segs + (j + 1) % segs, c = a + segs, d = b + segs;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(rMax * 2, 4000, rMax * 2));
            return m;
        }

        static Texture2D PuffTexture()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false, true) { name = "Welkin puff", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s - 0.5f, v = 0.5f - y / (float)s;   // canvas y runs down; Unity's up
                    float r = Mathf.Sqrt(u * u + v * 1.15f * v * 1.15f) * 2f;
                    float n = Fbm(u * 5 + 11, v * 5 + 3), n2 = Fbm(u * 12 + 40, v * 12 - 7);
                    float a = Mathf.Clamp01((1 - r) * 1.9f + (n - 0.5f) * 1.6f + (n2 - 0.5f) * 0.5f - 0.25f);
                    float lum = Mathf.Clamp01(0.55f + (n2 - 0.5f) * 0.9f - v * 0.7f);
                    byte l = (byte)(lum * 255);
                    px[y * s + x] = new Color32(l, l, l, (byte)Mathf.Clamp(Mathf.Pow(a, 1.4f) * 255 * Mathf.Min(1, (1 - r) * 4), 0, 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return tex;
        }

        // Small deterministic random numbers per cell (the web preview's mulberry32 seeded by cell).
        struct Rng
        {
            uint s;
            public Rng(int a, int b, int salt) { unchecked { s = (uint)((a * 73856093) ^ (b * 19349663) ^ salt); } }
            public float Next()
            {
                unchecked
                {
                    s += 0x6D2B79F5; uint t = s;
                    t = (t ^ (t >> 15)) * (t | 1);
                    t ^= t + (t ^ (t >> 7)) * (t | 61);
                    return ((t ^ (t >> 14))) / 4294967296f;
                }
            }
        }

        static bool IslandNear(float x, float z) => Mathf.Sqrt(x * x + z * z) < WelkinArt.IsleR + 200;
        void Put(int i, float x, float y, float z, float size, float rot, float shade, float far = 0) { pos[i] = new Vector3(x, y, z); dat[i] = new Vector4(size, rot, shade, far); }

        void FillCell(int slot, int ci, int cj)
        {
            var r = new Rng(ci, cj, 1234); int b = slot * Cap, k = 0;
            float B = WelkinArt.CloudBase, T = WelkinArt.CloudTop;
            for (; k < Cap - 5; k++)
            {
                float x = (ci + r.Next()) * Cell, z = (cj + r.Next()) * Cell, c = Cover(x, z);
                if (r.Next() > c * 1.15f || c < 0.28f) { dat[b + k].x = 0; continue; }
                float top = B + (T - B) * (0.45f + 0.55f * c);
                float u = Mathf.Pow(r.Next(), 0.6f), size = (120 + r.Next() * 120) * (0.6f + 0.5f * c);
                float y = Mathf.Min(B + 25 + (top - B - 25) * u, top - size * 0.28f);
                Put(b + k, x, y, z, size, r.Next() * 6.28f, Mathf.Clamp01((y - B) / (top - B)) * 0.9f + 0.1f);
            }
            {
                // Now and then a small fair-weather cumulus under the deck.
                float x = (ci + 0.2f + r.Next() * 0.6f) * Cell, z = (cj + 0.2f + r.Next() * 0.6f) * Cell, y = 150 + r.Next() * 60, w = 80 + r.Next() * 60;
                bool on = r.Next() < 0.1f && !IslandNear(x, z);
                for (int m = 0; k < Cap; k++, m++)
                {
                    if (!on) { dat[b + k].x = 0; continue; }
                    float a = m * 1.3f + r.Next(), d = m == 0 ? 0 : w * (0.45f + r.Next() * 0.3f), h = m == 0 ? 0.35f : r.Next();
                    Put(b + k, x + Mathf.Cos(a) * d, y + h * w * 0.5f, z + Mathf.Sin(a) * d * 0.7f, w * (1.2f - d / w * 0.4f), r.Next() * 6.28f, 0.25f + h * 0.7f);
                }
            }
        }

        void FillTower(int ts, int ci, int cj)
        {
            var r = new Rng(ci, cj, 999); int b = GN * GN * Cap + ts * TCap;
            towers[ts] = null;
            for (int k = 0; k < TCap; k++) dat[b + k].x = 0;
            if (r.Next() > 0.42f) return;
            float x = (ci + 0.2f + r.Next() * 0.6f) * TCell, z = (cj + 0.2f + r.Next() * 0.6f) * TCell;
            if (Mathf.Sqrt(x * x + z * z) < 1500) return;
            float H = 500 + r.Next() * 1700, y0 = WelkinArt.CloudBase + 40, rad0 = 220 + r.Next() * 160;
            int levels = Mathf.Min(17, Mathf.FloorToInt(H / 85) + 2);
            var tw = new Tower { x = x, z = z, y0 = y0, y1 = y0 + H, rad0 = rad0, anvil = H > 1400 };
            towers[ts] = tw;
            int kk = 0;
            for (int L = 0; L < levels && kk < TCap; L++)
            {
                float t = L / (float)(levels - 1), y = y0 + H * t, rr = tw.Prof(t);
                int n = t > 0.82f && tw.anvil ? 5 : 3;
                for (int m = 0; m < n && kk < TCap; m++, kk++)
                {
                    float a = r.Next() * 6.28f, d = rr * (0.25f + r.Next() * 0.55f);
                    Put(b + kk, x + Mathf.Cos(a) * d, y + (r.Next() - 0.5f) * 40, z + Mathf.Sin(a) * d, rr * (1.3f + r.Next() * 0.7f), r.Next() * 6.28f,
                        0.3f + 0.7f * Mathf.Min(1, t * 1.3f + 0.2f), TCell * TN / 2f);
                }
            }
        }

        static int Mod(int a, int n) => ((a % n) + n) % n;

        void UpdateGrid(float px, float pz)
        {
            int ci0 = Mathf.FloorToInt(px / Cell), cj0 = Mathf.FloorToInt(pz / Cell), h = (GN - 1) / 2;
            for (int a = -h; a <= h; a++)
                for (int b = -h; b <= h; b++)
                {
                    int ci = ci0 + a, cj = cj0 + b, s = Mod(ci, GN) * GN + Mod(cj, GN);
                    if (slots[s].ci != ci || slots[s].cj != cj) { slots[s] = new Slot { ci = ci, cj = cj }; FillCell(s, ci, cj); dirty = true; }
                }
            int ti0 = Mathf.FloorToInt(px / TCell), tj0 = Mathf.FloorToInt(pz / TCell), th = (TN - 1) / 2;
            for (int a = -th; a <= th; a++)
                for (int b = -th; b <= th; b++)
                {
                    int ci = ti0 + a, cj = tj0 + b, s = Mod(ci, TN) * TN + Mod(cj, TN);
                    if (tslots[s].ci != ci || tslots[s].cj != cj) { tslots[s] = new Slot { ci = ci, cj = cj }; FillTower(s, ci, cj); dirty = true; }
                }
        }

        sealed class ByDistance : System.Collections.Generic.IComparer<int>
        {
            public float[] d;
            public int Compare(int p, int q) => d[q].CompareTo(d[p]);   // far first
        }
        readonly ByDistance byDist = new ByDistance();

        void Sort(Vector3 cam)
        {
            int n = 0;
            for (int i = 0; i < NPuff; i++)
                if (dat[i].x > 0.5f) { dist2[i] = (pos[i] - cam).sqrMagnitude; order[n++] = i; }
            byDist.d = dist2;
            Array.Sort(order, 0, n, byDist);
            for (int j = 0; j < NPuff; j++)
            {
                int v = j * 4;
                if (j < n)
                {
                    int i = order[j];
                    for (int k = 0; k < 4; k++) { mv[v + k] = pos[i]; md[v + k] = dat[i]; }
                }
                else for (int k = 0; k < 4; k++) { mv[v + k] = Vector3.zero; md[v + k] = Vector4.zero; }   // size 0: hidden
            }
            mesh.vertices = mv;
            mesh.SetUVs(1, md);
            mesh.bounds = new Bounds(cam, Vector3.one * 200000f);
        }

        /// <summary>Call once a frame after the camera has moved.</summary>
        public void Tick(Vector3 cam)
        {
            frame++;
            UpdateGrid(cam.x, cam.z);
            if (dirty || frame % 10 == 0) { Sort(cam); dirty = false; }
            Deck.position = new Vector3(Mathf.Round(cam.x / 50) * 50, WelkinArt.CloudBase + (WelkinArt.CloudTop - WelkinArt.CloudBase) * 0.7f, Mathf.Round(cam.z / 50) * 50);
        }

        /// <summary>How deep in cloud a point is, 0..1 (the deck and the towers).</summary>
        public float CloudAt(Vector3 p)
        {
            float c = Cover(p.x, p.z), top = WelkinArt.CloudBase + (WelkinArt.CloudTop - WelkinArt.CloudBase) * (0.45f + 0.55f * c);
            float d = Smooth(0.12f, 0.45f, c) * Smooth(WelkinArt.CloudBase, WelkinArt.CloudBase + 45, p.y) * (1 - Smooth(top - 35, top + 15, p.y));
            foreach (var t in towers)
            {
                if (t == null || p.y < t.y0 || p.y > t.y1) continue;
                float rr = t.Prof((p.y - t.y0) / (t.y1 - t.y0)) * 0.9f, dd = Mathf.Sqrt((p.x - t.x) * (p.x - t.x) + (p.z - t.z) * (p.z - t.z));
                if (dd < rr) d = Mathf.Max(d, Smooth(rr, rr * 0.55f, dd));
            }
            return d;
        }
    }
}
