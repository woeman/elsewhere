using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere
{
    /// <summary>
    /// The Wend's water: a faceted, vertex-coloured grid that follows the ship or the surfboard, drawn
    /// from WendSea every frame (crests pale, troughs deep, wave shapes glowing in their magic colour,
    /// whirlpools streaked with foam), over a flat far sea that runs to the fog.
    /// </summary>
    public class WendWater : MonoBehaviour
    {
        const int N = 110;
        const float Size = 440f;
        Mesh mesh;
        Vector3[] verts, norms;
        Color[] cols;
        float[] gh; Color[] gc;
        float[] edge;
        Transform far;
        Color deep, shallow, crest, foam;
        Color[] magic = new Color[4];

        public static WendWater Make(Transform parent)
        {
            var go = new GameObject("Wend water");
            go.transform.SetParent(parent, false);
            go.layer = 2;
            var w = go.AddComponent<WendWater>();
            w.Build();
            return w;
        }

        void Build()
        {
            int g = N + 1;
            gh = new float[g * g]; gc = new Color[g * g]; edge = new float[g * g];
            for (int z = 0; z <= N; z++)
                for (int x = 0; x <= N; x++)
                {
                    float r = Mathf.Max(Mathf.Abs(x - N / 2f), Mathf.Abs(z - N / 2f)) / (N / 2f);
                    edge[z * g + x] = 1f - Mathf.Clamp01((r - 0.78f) / 0.22f);
                }
            int nv = N * N * 6;
            verts = new Vector3[nv]; norms = new Vector3[nv]; cols = new Color[nv];
            var tris = new int[nv];
            for (int i = 0; i < nv; i++) tris[i] = i;
            mesh = new Mesh { name = "Wend water", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.normals = norms; mesh.colors = cols;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(Size, 60f, Size));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rd = gameObject.AddComponent<MeshRenderer>();
            rd.sharedMaterial = WendLook.Lit(Color.white, default, false, true, WendArt.D.look.seaSelfLight);
            rd.shadowCastingMode = ShadowCastingMode.Off;
            gameObject.AddComponent<Passable>().why = "Wend water (the board and ship float on WendSea)";

            var fg = new GameObject("Wend far sea");
            fg.transform.SetParent(transform.parent, false);
            fg.layer = 2;
            var fm = new MeshBuilder();
            fm.Slab(-6000f, 6000f, -6000f, 6000f, -0.65f, -0.35f);
            fg.AddComponent<MeshFilter>().sharedMesh = fm.ToMesh("Wend far sea");
            var frd = fg.AddComponent<MeshRenderer>();
            frd.shadowCastingMode = ShadowCastingMode.Off;
            fg.AddComponent<Passable>().why = "far water";
            far = fg.transform;
        }

        /// <summary>Takes the colours of the current mood (Wend, Hush or Brine).</summary>
        public void SetMood(WendArt.Sea s)
        {
            // Vertex colours skip Unity's colour-space conversion, so convert them here.
            bool lin = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color L(string hex) { var c = WendArt.C(hex); return lin ? c.linear : c; }
            deep = L(s.waterDeep); shallow = L(s.waterShallow); crest = L(s.waterCrest); foam = L(s.foam);
            var m = WendArt.D.magic;
            magic[0] = L(m.ramp); magic[1] = L(m.bowl); magic[2] = L(m.roller); magic[3] = L(m.bowl);
            if (far) far.GetComponent<MeshRenderer>().sharedMaterial = WendLook.Lit(WendArt.C(s.waterDeep), WendArt.C(s.waterGlow) * 0.2f);
            // The grid's own material: vertex colours carry the hue; a faint glow from the mood.
            var rd = GetComponent<MeshRenderer>();
            rd.sharedMaterial = WendLook.Lit(Color.white, WendArt.C(s.waterGlow) * 0.25f, false, true, WendArt.D.look.seaSelfLight);
        }

        public void Follow(Vector3 focus, float seaLevel)
        {
            float step = Size / N;
            float cx = Mathf.Round(focus.x / step) * step, cz = Mathf.Round(focus.z / step) * step;
            transform.position = new Vector3(cx, seaLevel, cz);
            if (far) far.position = new Vector3(focus.x, seaLevel, focus.z);
            float a = Mathf.Max(0.3f, WendSea.A);
            int g = N + 1;
            for (int z = 0; z <= N; z++)
                for (int x = 0; x <= N; x++)
                {
                    int i = z * g + x;
                    float lx = (x - N / 2f) * step, lz = (z - N / 2f) * step, e = edge[i];
                    float h = WendSea.Sample(cx + lx, cz + lz, true);
                    gh[i] = h * e - 0.35f * (1f - e);
                    float k = Mathf.Clamp01((h + a) / (2.5f * a));
                    Color c = Color.Lerp(deep, shallow, k);
                    c = Color.Lerp(c, crest, Mathf.Clamp01((h - 0.7f * a) / (0.8f * a)) * 0.75f);
                    if (WendSea.Glow > 0f) c = Color.Lerp(c, magic[(int)WendSea.GlowKind], Mathf.Min(0.9f, WendSea.Glow));
                    if (WendSea.Foam > 0f) c = Color.Lerp(c, foam, Mathf.Min(1f, WendSea.Foam));
                    gc[i] = c;
                }
            int v = 0;
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int i00 = z * g + x, i10 = i00 + 1, i01 = i00 + g, i11 = i01 + 1;
                    float x0 = (x - N / 2f) * step, x1 = x0 + step, z0 = (z - N / 2f) * step, z1 = z0 + step;
                    Vector3 p00 = new Vector3(x0, gh[i00], z0), p10 = new Vector3(x1, gh[i10], z0), p01 = new Vector3(x0, gh[i01], z1), p11 = new Vector3(x1, gh[i11], z1);
                    v = Tri(v, p00, p01, p10, gc[i00], gc[i01], gc[i10]);
                    v = Tri(v, p10, p01, p11, gc[i10], gc[i01], gc[i11]);
                }
            mesh.vertices = verts; mesh.normals = norms; mesh.colors = cols;
        }

        int Tri(int v, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            verts[v] = a; verts[v + 1] = b; verts[v + 2] = c;
            norms[v] = n; norms[v + 1] = n; norms[v + 2] = n;
            cols[v] = ca; cols[v + 1] = cb; cols[v + 2] = cc;
            return v + 3;
        }

        void OnDisable() { if (far) far.gameObject.SetActive(false); }
        void OnEnable() { if (far) far.gameObject.SetActive(true); }
    }
}
