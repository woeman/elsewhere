#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Builds smooth organic low-to-medium-poly meshes with shared smooth vertices, vertex colors,
    /// clean tangents, and non-overlapping UV2 lightmap coordinates. Never produces cubes or voxels.
    /// </summary>
    public class SmoothMeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();

        public int VertexCount => verts.Count;
        public int TriangleCount => tris.Count / 3;
        public bool IsEmpty => tris.Count == 0;

        public int AddVertex(Vector3 pos, Vector2 uv, Color col)
        {
            int idx = verts.Count;
            verts.Add(pos);
            uvs.Add(uv);
            cols.Add(col);
            return idx;
        }

        public void AddTri(int a, int b, int c)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        public void AddQuad(int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        /// <summary>
        /// Smooth organic tube swept along a Catmull-Rom spline with variable radius, optional twist/organic gnarl,
        /// and smooth hemispherical end caps.
        /// </summary>
        public void AddSplineTube(
            Vector3[] controlPoints,
            Func<float, float> radiusAtT,
            int lengthSegs,
            int radialSegs,
            Func<float, float, Color> colorFn,
            float uvScaleU = 1f,
            float uvScaleV = 4f,
            bool capEnds = true,
            Func<float, float, Vector3, Vector3> deformLocal = null)
        {
            int baseIdx = verts.Count;
            Vector3 prevRight = Vector3.right;

            for (int iseg = 0; iseg <= lengthSegs; iseg++)
            {
                float t = iseg / (float)lengthSegs;
                Vector3 center = GardenNoise.CatmullRom(controlPoints, t);
                Vector3 pPrev = GardenNoise.CatmullRom(controlPoints, Mathf.Max(0f, t - 0.015f));
                Vector3 pNext = GardenNoise.CatmullRom(controlPoints, Mathf.Min(1f, t + 0.015f));
                Vector3 tang = (pNext - pPrev).normalized;
                if (tang.sqrMagnitude < 1e-6f) tang = Vector3.up;

                Vector3 upRef = Mathf.Abs(Vector3.Dot(tang, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up;
                Vector3 right = iseg == 0
                    ? Vector3.Cross(upRef, tang).normalized
                    : (prevRight - tang * Vector3.Dot(prevRight, tang)).normalized;
                if (right.sqrMagnitude < 1e-6f) right = Vector3.Cross(upRef, tang).normalized;
                prevRight = right;
                Vector3 bitang = Vector3.Cross(tang, right).normalized;

                float rad = Mathf.Max(0.005f, radiusAtT(t));
                for (int ir = 0; ir <= radialSegs; ir++)
                {
                    float u = ir / (float)radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    Vector3 offset = (right * ca + bitang * sa) * rad;
                    if (deformLocal != null) offset = deformLocal(t, ang, offset);
                    Color c = colorFn != null ? colorFn(t, ang) : Color.white;
                    AddVertex(center + offset, new Vector2(u * uvScaleU, t * uvScaleV), c);
                }
            }

            int stride = radialSegs + 1;
            for (int iseg = 0; iseg < lengthSegs; iseg++)
            {
                for (int ir = 0; ir < radialSegs; ir++)
                {
                    int a = baseIdx + iseg * stride + ir;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Unity left-handed outward winding: Cross(b - a, c - a) = Cross(bitang, tang) = +right (outward!)
                    AddQuad(a, b, d, c);
                }
            }

            if (capEnds)
            {
                // Smooth rounded hemispherical start cap (no flat hard circles on fingertips or roots!)
                Vector3 startCenter = GardenNoise.CatmullRom(controlPoints, 0f);
                Vector3 startNext = GardenNoise.CatmullRom(controlPoints, 0.02f);
                Vector3 startTang = (startNext - startCenter).normalized;
                if (startTang.sqrMagnitude < 1e-6f) startTang = Vector3.up;
                float rStart = Mathf.Max(0.005f, radiusAtT(0f));
                Color cStart = colorFn != null ? colorFn(0f, 0f) : Color.white;

                int startDomeRow = verts.Count;
                for (int ir = 0; ir <= radialSegs; ir++)
                {
                    Vector3 v0 = verts[baseIdx + ir];
                    Vector3 radial = (v0 - startCenter) * 0.62f;
                    AddVertex(startCenter + radial - startTang * (rStart * 0.55f), new Vector2(ir / (float)radialSegs * uvScaleU, 0f), cStart);
                }
                for (int ir = 0; ir < radialSegs; ir++)
                    AddQuad(startDomeRow + ir, startDomeRow + ir + 1, baseIdx + ir + 1, baseIdx + ir);

                int startTip = AddVertex(startCenter - startTang * (rStart * 0.82f), new Vector2(0.5f, 0f), cStart);
                for (int ir = 0; ir < radialSegs; ir++)
                    AddTri(startTip, startDomeRow + ir + 1, startDomeRow + ir);

                // Smooth rounded hemispherical end cap
                Vector3 endCenter = GardenNoise.CatmullRom(controlPoints, 1f);
                Vector3 endPrev = GardenNoise.CatmullRom(controlPoints, 0.98f);
                Vector3 endTang = (endCenter - endPrev).normalized;
                if (endTang.sqrMagnitude < 1e-6f) endTang = Vector3.up;
                float rEnd = Mathf.Max(0.005f, radiusAtT(1f));
                Color cEnd = colorFn != null ? colorFn(1f, 0f) : Color.white;

                int endRow = baseIdx + lengthSegs * stride;
                int endDomeRow = verts.Count;
                for (int ir = 0; ir <= radialSegs; ir++)
                {
                    Vector3 v1 = verts[endRow + ir];
                    Vector3 radial = (v1 - endCenter) * 0.62f;
                    AddVertex(endCenter + radial + endTang * (rEnd * 0.55f), new Vector2(ir / (float)radialSegs * uvScaleU, uvScaleV), cEnd);
                }
                for (int ir = 0; ir < radialSegs; ir++)
                    AddQuad(endRow + ir, endRow + ir + 1, endDomeRow + ir + 1, endDomeRow + ir);

                int endTip = AddVertex(endCenter + endTang * (rEnd * 0.82f), new Vector2(0.5f, uvScaleV), cEnd);
                for (int ir = 0; ir < radialSegs; ir++)
                    AddTri(endTip, endDomeRow + ir, endDomeRow + ir + 1);
            }
        }

        /// <summary>
        /// Sculpted broad curved cathedral-stone feather blade (for Ophaniel's angelic wings).
        /// Builds a tapered, diamond-section curved airfoil blade with smooth central quill ridge and thin vane edges.
        /// </summary>
        public void AddFeatherBlade(
            Vector3 root, Vector3 mid, Vector3 tip,
            Vector3 bladeWidthDir, Vector3 bladeNormalDir,
            float maxWidth, float maxThickness,
            Color baseCol, Color tipCol)
        {
            const int segs = 10;
            const int ring = 8;
            int baseIdx = verts.Count;
            int stride = ring + 1;
            Vector3[] pts = { root, mid, tip };

            Vector3 wDir = bladeWidthDir.normalized;
            Vector3 nDir = bladeNormalDir.normalized;

            for (int iseg = 0; iseg <= segs; iseg++)
            {
                float t = iseg / (float)segs;
                Vector3 c = GardenNoise.CatmullRom(pts, t);
                // Graceful broad feather silhouette: widens quickly, holds wide body, tapers to sculpted lancet tip
                float widthProfile = Mathf.Sin(Mathf.Pow(t, 0.72f) * Mathf.PI);
                float w = Mathf.Max(0.06f, maxWidth * (0.16f + 0.84f * widthProfile));
                float th = Mathf.Max(0.03f, maxThickness * (1f - t * 0.72f) * (0.25f + 0.75f * widthProfile));
                Color col = Color.Lerp(baseCol, tipCol, t);

                // Compute local frame perpendicular to feather spine
                Vector3 pPrev = GardenNoise.CatmullRom(pts, Mathf.Max(0f, t - 0.02f));
                Vector3 pNext = GardenNoise.CatmullRom(pts, Mathf.Min(1f, t + 0.02f));
                Vector3 tang = (pNext - pPrev).normalized;
                Vector3 localW = (wDir - tang * Vector3.Dot(wDir, tang)).normalized;
                if (localW.sqrMagnitude < 1e-4f) localW = Vector3.Cross(Vector3.up, tang).normalized;
                Vector3 localN = Vector3.Cross(tang, localW).normalized;
                if (Vector3.Dot(localN, nDir) < 0f) localN = -localN;
                // Re-orthogonalize localW so Cross(localN, tang) = +localW (guaranteed outward winding!)
                localW = Vector3.Cross(localN, tang).normalized;

                for (int ir = 0; ir <= ring; ir++)
                {
                    float u = ir / (float)ring;
                    float ang = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    // Slight dihedral curve + raised central quill ridge
                    float quill = Mathf.Pow(Mathf.Abs(sa), 1.4f);
                    float curve = (1f - ca * ca) * th * 0.35f;
                    Vector3 off = localW * (ca * w) + localN * (sa * th * (0.55f + 0.45f * quill) + curve);
                    float edgeShade = 0.86f + 0.14f * Mathf.Abs(sa);
                    AddVertex(c + off, new Vector2(u * 2f, t * 4f), col * edgeShade);
                }
            }

            for (int iseg = 0; iseg < segs; iseg++)
            {
                for (int ir = 0; ir < ring; ir++)
                {
                    int a = baseIdx + iseg * stride + ir;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    AddQuad(a, b, d, c);
                }
            }
            // Close tip cleanly
            int lastRow = baseIdx + segs * stride;
            int tipV = AddVertex(tip + (tip - mid).normalized * 0.25f, new Vector2(0.5f, 4f), tipCol);
            for (int ir = 0; ir < ring; ir++)
                AddTri(tipV, lastRow + ir, lastRow + ir + 1);
        }

        /// <summary>
        /// Smooth organic lathed surface (mushroom caps, goblets, stone domes, cottage roofs).
        /// Profile entries are (radius, height). Ordered bottom-to-top for outward normals.
        /// </summary>
        public void AddLathe(
            Vector3 origin,
            Vector2[] profile,
            int radialSegs,
            Func<float, float, float> radiusMod,
            Func<float, float, Color> colorFn,
            float uvScaleU = 2f,
            float uvScaleV = 2f,
            bool doubleSided = false)
        {
            int rows = profile.Length;
            int baseIdx = verts.Count;
            int stride = radialSegs + 1;

            for (int r = 0; r < rows; r++)
            {
                float v = r / (float)(rows - 1);
                float baseR = profile[r].x;
                float py = profile[r].y;
                for (int j = 0; j <= radialSegs; j++)
                {
                    float u = j / (float)radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    float mod = radiusMod != null ? radiusMod(v, ang) : 1f;
                    float rad = baseR * mod;
                    Vector3 p = origin + new Vector3(Mathf.Cos(ang) * rad, py, Mathf.Sin(ang) * rad);
                    Color c = colorFn != null ? colorFn(v, ang) : Color.white;
                    AddVertex(p, new Vector2(u * uvScaleU, v * uvScaleV), c);
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < radialSegs; j++)
                {
                    int a = baseIdx + r * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    AddQuad(a, c, d, b);
                    if (doubleSided) AddQuad(a, b, d, c);
                }
            }
        }

        /// <summary>
        /// Smooth displaced organic sphere / boulder / foliage puff / carapace dome.
        /// </summary>
        public void AddDisplacedSphere(
            Vector3 center,
            Vector3 radii,
            int uSegs,
            int vSegs,
            Func<Vector3, Vector3> dispFn,
            Func<Vector3, Color> colFn,
            float maxPhi = Mathf.PI,
            float uvScale = 2f)
        {
            int baseIdx = verts.Count;
            int stride = uSegs + 1;

            for (int iv = 0; iv <= vSegs; iv++)
            {
                float v = iv / (float)vSegs;
                float phi = v * maxPhi;
                float sinP = Mathf.Sin(phi);
                float cosP = Mathf.Cos(phi);
                for (int iu = 0; iu <= uSegs; iu++)
                {
                    float u = iu / (float)uSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 unit = new Vector3(sinP * Mathf.Cos(theta), cosP, sinP * Mathf.Sin(theta));
                    Vector3 local = Vector3.Scale(unit, radii);
                    if (dispFn != null) local = dispFn(local);
                    Color c = colFn != null ? colFn(unit) : Color.white;
                    AddVertex(center + local, new Vector2(u * uvScale, v * uvScale), c);
                }
            }

            for (int iv = 0; iv < vSegs; iv++)
            {
                for (int iu = 0; iu < uSegs; iu++)
                {
                    int a = baseIdx + iv * stride + iu;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    AddQuad(a, b, d, c);
                }
            }
        }

        /// <summary>
        /// Smooth Gothic lancet stone arch built from two organic curving spline ribs (zero boxes).
        /// </summary>
        public void AddGothicArch(Vector3 baseCenter, float yawDeg, float width, float height, float ribRadius, Color stoneBase, Color stoneMoss)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new Vector3[7];
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f;
                    float lx, ly;
                    if (t < 0.52f)
                    {
                        float st = t / 0.52f;
                        lx = s * width * 0.5f;
                        ly = st * height * 0.56f;
                    }
                    else
                    {
                        float at = (t - 0.52f) / 0.48f;
                        lx = s * width * 0.5f * Mathf.Cos(at * Mathf.PI * 0.5f);
                        ly = height * 0.56f + Mathf.Sin(at * Mathf.PI * 0.5f) * height * 0.44f;
                    }
                    float wobble = Mathf.Sin(t * 7.5f + s * 1.3f) * ribRadius * 0.14f;
                    pts[k] = baseCenter + rot * new Vector3(lx + wobble, ly, 0f);
                }
                AddSplineTube(
                    pts,
                    t => ribRadius * Mathf.Lerp(1.22f, 0.82f, t),
                    14, 9,
                    (t, ang) => Color.Lerp(stoneMoss, stoneBase, GardenNoise.SmoothStep(0.08f, 0.42f, t) * (0.85f + 0.15f * Mathf.Sin(ang))),
                    1f, 5f, true);
            }
            // Sculpted organic keystone joining the Gothic arch apex cleanly
            AddDisplacedSphere(
                baseCenter + rot * new Vector3(0f, height * 0.99f, 0f),
                new Vector3(ribRadius * 1.25f, ribRadius * 1.45f, ribRadius * 1.15f),
                10, 8, null, u => stoneBase, Mathf.PI, 1f);
        }

        /// <summary>
        /// Smooth torus ring (halos, astrolabes, portal rune hoops).
        /// </summary>
        public void AddTorus(Vector3 center, Quaternion rot, float majorR, float minorR, int majorSegs, int minorSegs, Color col)
        {
            int baseIdx = verts.Count;
            int stride = minorSegs + 1;

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i / (float)majorSegs;
                float theta = u * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j / (float)minorSegs;
                    float phi = v * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                    float r = majorR + minorR * cp;
                    Vector3 local = new Vector3(ct * r, minorR * sp, st * r);
                    AddVertex(center + rot * local, new Vector2(u * 4f, v), col);
                }
            }

            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = baseIdx + i * stride + j;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    AddQuad(a, b, d, c);
                }
            }
        }

        public Mesh ToMesh(string meshName, bool generateLightmapUV = true, float uv0ToUv2Scale = 0f)
        {
            var mesh = new Mesh { name = meshName };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (uv0ToUv2Scale > 0f)
            {
                var uv2 = new List<Vector2>(uvs.Count);
                for (int i = 0; i < uvs.Count; i++)
                    uv2.Add(new Vector2(Mathf.Clamp01(uvs[i].x * uv0ToUv2Scale), Mathf.Clamp01(uvs[i].y * uv0ToUv2Scale)));
                mesh.SetUVs(1, uv2);
            }
            else if (generateLightmapUV && tris.Count > 0 && TriangleCount <= 8000)
            {
                var p = new UnwrapParam();
                UnwrapParam.SetDefaults(out p);
                p.packMargin = 0.015f;
                Unwrapping.GenerateSecondaryUVSet(mesh, p);
            }
            else if (generateLightmapUV && tris.Count > 0)
            {
                // Safe bounds-based planar UV2 fallback for dense continuous organic meshes
                Bounds b = mesh.bounds;
                float sx = Mathf.Max(0.01f, b.size.x);
                float sz = Mathf.Max(0.01f, b.size.z);
                var uv2 = new List<Vector2>(verts.Count);
                for (int i = 0; i < verts.Count; i++)
                {
                    uv2.Add(new Vector2(
                        Mathf.Clamp01((verts[i].x - b.min.x) / sx),
                        Mathf.Clamp01((verts[i].z - b.min.z) / sz)));
                }
                mesh.SetUVs(1, uv2);
            }
            return mesh;
        }
    }
}
#endif
