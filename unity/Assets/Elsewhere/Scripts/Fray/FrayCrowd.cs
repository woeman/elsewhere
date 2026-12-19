using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Car;

namespace Elsewhere.Fray
{
    /// <summary>
    /// Draws the armies (preview/fray-ride/crowd.js): every soldier as an instance of his kind's mesh, animated
    /// in the vertex shader (FrayCrowd.shader) from a buffer filled here each frame. Soldiers within 70 m cast
    /// shadows; further ones are drawn without (the web baked far soldiers into sprites; a Mac GPU takes the
    /// real meshes). The fallen beyond 120 m and anything behind the camera are skipped. Also arrows, torch
    /// glows and the regiments' banners.
    /// </summary>
    public class FrayCrowd
    {
        const float NEAR = 70, CORPSE_FAR = 120;
        const int KINDS = 5;
        [StructLayout(LayoutKind.Sequential)] struct Soldier { public Vector4 a, b, c; }

        readonly FrayArmy A;
        readonly Transform root;
        readonly Mesh[] meshes = new Mesh[KINDS];
        readonly Material[] mats = new Material[KINDS];
        readonly GraphicsBuffer[] nearBuf = new GraphicsBuffer[KINDS], farBuf = new GraphicsBuffer[KINDS];
        readonly Soldier[][] nearData = new Soldier[KINDS][], farData = new Soldier[KINDS][];
        readonly int[] nearN = new int[KINDS], farN = new int[KINDS];
        readonly MaterialPropertyBlock[] nearProps = new MaterialPropertyBlock[KINDS], farProps = new MaterialPropertyBlock[KINDS];
        static readonly float[] Hips = { 0.9f, 0.9f, 0.9f, 1.08f, 1.08f };
        readonly Color[] cloth = new Color[2];
        readonly string[][] livery;
        // arrows
        readonly Mesh arrowMesh, fireArrowMesh; readonly Material arrowMat, fireArrowMat;
        readonly List<Matrix4x4> arrows = new List<Matrix4x4>(), fireArrows = new List<Matrix4x4>();
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        // torches
        const int TORCHES = 1500;
        readonly Mesh torchMesh; readonly Vector3[] torchPos; readonly Vector4[] torchSize;
        // banners
        readonly Dictionary<int, FrayArt.Banner> banners = new Dictionary<int, FrayArt.Banner>();
        public int statNear, statFar, statArrows;

        public FrayCrowd(Transform parent, FrayArmy army, string[][] liveries)
        {
            A = army; livery = liveries;
            root = new GameObject("The hosts").transform; root.SetParent(parent, false);
            var sh = Resources.Load<Shader>("Fray/FrayCrowd");
            int stride = Marshal.SizeOf<Soldier>();
            for (int k = 0; k < KINDS; k++)
            {
                meshes[k] = FrayArt.Soldier(FrayArmy.KindNames[k]);
                mats[k] = new Material(sh) { name = "Fray " + FrayArmy.KindNames[k] };
                mats[k].SetFloat("_Hip", Hips[k]);
                nearBuf[k] = new GraphicsBuffer(GraphicsBuffer.Target.Structured, army.max, stride);
                farBuf[k] = new GraphicsBuffer(GraphicsBuffer.Target.Structured, army.max, stride);
                nearData[k] = new Soldier[army.max]; farData[k] = new Soldier[army.max];
                nearProps[k] = new MaterialPropertyBlock(); nearProps[k].SetBuffer("_Soldiers", nearBuf[k]);
                farProps[k] = new MaterialPropertyBlock(); farProps[k].SetBuffer("_Soldiers", farBuf[k]);
            }
            for (int s = 0; s < 2; s++) cloth[s] = FrayArt.Hex(liveries[s][0]).linear;
            var am = new CarMesh(); am.Box(0.035f, 0.035f, 0.95f); arrowMesh = am.ToMesh("Arrow");
            var fm = new CarMesh(); fm.Box(0.09f, 0.09f, 1.3f); fireArrowMesh = fm.ToMesh("Fire arrow");
            arrowMat = CarArt.Lit(FrayArt.Hex("#2a2018"), 0.05f);
            fireArrowMat = CarArt.Lit(FrayArt.Hex(FrayArt.Torch), 0.1f, 0, 0, FrayArt.Hex(FrayArt.Torch) * 3);
            // torch glows: a fixed set of soft quads moved each frame
            torchPos = new Vector3[TORCHES * 4]; torchSize = new Vector4[TORCHES * 4];
            var uv = new Vector2[TORCHES * 4]; var col = new Color[TORCHES * 4]; var t = new int[TORCHES * 6];
            var tc = FrayArt.Hex(FrayArt.Torch);
            for (int i = 0; i < TORCHES; i++)
            {
                uv[i * 4] = new Vector2(-0.5f, -0.5f); uv[i * 4 + 1] = new Vector2(0.5f, -0.5f); uv[i * 4 + 2] = new Vector2(0.5f, 0.5f); uv[i * 4 + 3] = new Vector2(-0.5f, 0.5f);
                for (int q = 0; q < 4; q++) col[i * 4 + q] = new Color(tc.r, tc.g, tc.b, 0.85f);
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 2; t[i * 6 + 2] = i * 4 + 1; t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 3; t[i * 6 + 5] = i * 4 + 2;
            }
            torchMesh = new Mesh { name = "Torches" }; torchMesh.MarkDynamic();
            torchMesh.vertices = torchPos; torchMesh.uv = uv; torchMesh.colors = col; torchMesh.SetUVs(1, torchSize); torchMesh.triangles = t;
            torchMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            var tg = new GameObject("Torches"); tg.transform.SetParent(root, false);
            tg.AddComponent<MeshFilter>().sharedMesh = torchMesh;
            var tr = tg.AddComponent<MeshRenderer>(); tr.sharedMaterial = FrayFxKit.Mat(FrayFxKit.Particle, Color.white, true, 2.5f); tr.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Update(Camera cam, float time)
        {
            Vector3 cp = cam.transform.position, fwd = cam.transform.forward;
            float fx = fwd.x, fz = fwd.z, fl = Mathf.Sqrt(fx * fx + fz * fz); if (fl == 0) fl = 1;
            for (int k = 0; k < KINDS; k++) { nearN[k] = 0; farN[k] = 0; }
            int ti = 0;
            for (int i = 0; i < A.max; i++)
            {
                var st = A.state[i]; if (st == St.Free) continue;
                float x = A.px[i], z = A.pz[i], y = A.py[i] + A.oy[i];
                float dx = x - cp.x, dz = z - cp.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 24 && (dx * fx + dz * fz) / (d * fl) < 0.25f) continue;   // behind the camera
                int k = A.kind[i], side = A.side[i];
                if (st == St.Dead && d > CORPSE_FAR) continue;
                if (A.torch[i] == 1 && st == St.Alive && ti < TORCHES)
                {
                    float s = A.face[i], fl2 = Mathf.Sin(time * 13 + i) * 0.05f;
                    var p = new Vector3(x + Mathf.Cos(s) * 0.35f, y + 2.25f + fl2, z - Mathf.Sin(s) * 0.35f);
                    for (int q = 0; q < 4; q++) { torchPos[ti * 4 + q] = p; torchSize[ti * 4 + q] = new Vector4(1.6f * 1.4f, 0, 0, 0); }
                    ti++;
                }
                float pitch = 0, roll = 0;
                if (st == St.Dead) { if (k >= 3) roll = A.fall[i] * 1.45f; else pitch = -A.fall[i] * 1.5f; }
                else if (st == St.Fly) pitch = -A.flyRot[i];
                else if (A.stun[i] > 0) pitch = -1.45f;
                float yaw = st == St.Dead || st == St.Fly ? A.fallDir[i] + Mathf.PI : A.face[i];
                var c = cloth[side];
                float heart = A.regs[A.reg[i]].heartenT > 0 ? 0.25f : 0;
                float amp = st == St.Alive ? Mathf.Min(1, A.speed[i] / (k >= 3 ? 6 : 2.2f)) : 0;
                var S = new Soldier
                {
                    a = new Vector4(x, y + (st == St.Dead ? 0.1f : 0), z, yaw),
                    b = new Vector4(pitch, roll, A.phase[i], amp),
                    c = new Vector4(A.atk[i], c.r + heart, c.g + heart * 0.8f, c.b),
                };
                if (d < NEAR || st != St.Alive) nearData[k][nearN[k]++] = S;
                else farData[k][farN[k]++] = S;
            }
            for (int i = ti; i < TORCHES; i++) { if (torchSize[i * 4].x == 0) break; for (int q = 0; q < 4; q++) torchSize[i * 4 + q] = Vector4.zero; }
            torchMesh.vertices = torchPos; torchMesh.SetUVs(1, torchSize);

            statNear = 0; statFar = 0;
            var bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
            for (int k = 0; k < KINDS; k++)
            {
                statNear += nearN[k]; statFar += farN[k];
                if (nearN[k] > 0)
                {
                    nearBuf[k].SetData(nearData[k], 0, 0, nearN[k]);
                    var rp = new RenderParams(mats[k]) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, matProps = nearProps[k] };
                    Graphics.RenderMeshPrimitives(rp, meshes[k], 0, nearN[k]);
                }
                if (farN[k] > 0)
                {
                    farBuf[k].SetData(farData[k], 0, 0, farN[k]);
                    var rp = new RenderParams(mats[k]) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = farProps[k] };
                    Graphics.RenderMeshPrimitives(rp, meshes[k], 0, farN[k]);
                }
            }
            DrawArrows();
            UpdateBanners(time);
        }

        void DrawArrows()
        {
            arrows.Clear(); fireArrows.Clear();
            for (int a = 0; a < FrayArmy.AMAX; a++)
            {
                byte s = A.aState[a]; if (s == 0 || (s == 1 && A.aDelay[a] > 0)) continue;
                var dir = new Vector3(A.avx[a], A.avy[a], A.avz[a]).normalized;
                if (dir == Vector3.zero) continue;
                var q = Quaternion.FromToRotation(Vector3.forward, dir);
                float back = s == 2 ? 0.35f : 0;
                var m = Matrix4x4.TRS(new Vector3(A.ax[a], A.ay[a], A.az[a]) - dir * back, q, Vector3.one);
                if (A.aFire[a] == 1 && s == 1) fireArrows.Add(m); else arrows.Add(m);
            }
            statArrows = arrows.Count + fireArrows.Count;
            Draw(arrowMesh, arrowMat, arrows, true);
            Draw(fireArrowMesh, fireArrowMat, fireArrows, false);
        }

        void Draw(Mesh mesh, Material mat, List<Matrix4x4> list, bool shadows)
        {
            var rp = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 20000), shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true };
            for (int i = 0; i < list.Count; i += 1023)
            {
                int n = Mathf.Min(1023, list.Count - i);
                list.CopyTo(i, batch, 0, n);
                Graphics.RenderMeshInstanced(rp, mesh, 0, batch, n);
            }
        }

        void UpdateBanners(float time)
        {
            foreach (var r in A.regs)
            {
                if (!banners.TryGetValue(r.id, out var b)) { b = FrayArt.BuildBanner(root, livery[r.side][0], livery[r.side][1]); banners[r.id] = b; }
                if (r.gone || r.alive < 3) { if (b.root.gameObject.activeSelf) b.root.gameObject.SetActive(false); continue; }
                if (!b.root.gameObject.activeSelf) b.root.gameObject.SetActive(true);
                float fx = Mathf.Sin(r.face), fz = Mathf.Cos(r.face);
                float x = r.cx + fx * 1.5f, z = r.cz + fz * 1.5f;
                float y = r.onWall ? A.f.wall.top : A.groundY(x, z);
                b.root.position = new Vector3(x, y, z);
                b.root.rotation = CarMesh.Rxyz(r.mode == "rout" ? 0.5f : 0, r.face + Mathf.PI / 2, 0);
                for (int v = 0; v < b.basePos.Length; v++)
                {
                    float bx = b.basePos[v].x, by = b.basePos[v].y;
                    b.work[v] = new Vector3(bx, by, Mathf.Sin(bx * 2.6f - time * 5 + r.id) * 0.22f * bx + Mathf.Sin(by * 3 + time * 3) * 0.04f * bx);
                }
                b.cloth.vertices = b.work; b.cloth.RecalculateNormals();
            }
            // regiments are rebuilt when a battle renews: drop banners whose regiment is gone from the list
            if (banners.Count > A.regs.Count)
            {
                var drop = new List<int>();
                foreach (var kv in banners) if (kv.Key >= A.regs.Count) drop.Add(kv.Key);
                foreach (var id in drop) { Object.Destroy(banners[id].root.gameObject); banners.Remove(id); }
            }
        }

        public void Dispose()
        {
            for (int k = 0; k < KINDS; k++) { nearBuf[k]?.Release(); farBuf[k]?.Release(); }
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
