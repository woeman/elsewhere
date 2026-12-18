#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.FuneralExpress.Editor
{
    /// <summary>
    /// Smooth, detailed low-poly sculptural mesh builder for The Funeral Express.
    /// Zero cubes, zero voxels, zero blocky terrain: builds smooth lathed forms, curved beveled
    /// extrusions, pointed gothic lancet arches, swept Catmull-Rom iron scrollwork &amp; trees,
    /// hexagonal coffins, pleated velvet swags, and sculpted figures — with clean normals, UVs,
    /// and Unity baked-lightmap UV2 generation.
    /// </summary>
    public class FuneralMeshFactory
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public bool IsEmpty => tris.Count == 0;

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Vector3? forcedNormal = null)
        {
            Vector3 n = forcedNormal ?? Vector3.Cross(b - a, c - a).normalized;
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a).normalized;
            if (n.sqrMagnitude < 1e-10f) return;

            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector3? forcedNormal = null)
        {
            Vector3 n = forcedNormal ?? Vector3.Cross(b - a, c - a).normalized;
            if (n.sqrMagnitude < 1e-10f) return;
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            norms.Add(n); norms.Add(n); norms.Add(n);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>
        /// Smooth rotational lathe around local Y axis. Profile points are (radius, y) from bottom to top.
        /// Uses smooth radial normals along rings and splits normals across sharp profile corners (&gt;42 deg).
        /// </summary>
        public void AddLathe(Vector3 pos, Quaternion rot, Vector3 scale, IList<Vector2> profile, int segments,
            float startRad = 0f, float arcRad = Mathf.PI * 2f, float uvScale = 0.5f)
        {
            if (profile == null || profile.Count < 2 || segments < 3) return;
            int pCount = profile.Count;
            bool fullCircle = Mathf.Abs(arcRad - Mathf.PI * 2f) < 0.01f;

            // Compute profile tangent normals per segment
            var segNorms = new Vector2[pCount - 1];
            float[] vCoord = new float[pCount];
            vCoord[0] = 0f;
            for (int i = 0; i < pCount - 1; i++)
            {
                Vector2 dp = profile[i + 1] - profile[i];
                float len = dp.magnitude;
                vCoord[i + 1] = vCoord[i] + len * uvScale;
                if (len > 1e-6f)
                    segNorms[i] = new Vector2(dp.y / len, -dp.x / len); // outward normal (r, y)
                else
                    segNorms[i] = new Vector2(1f, 0f);
            }

            // Emit smooth ring strips; split vertex normals where profile bends sharply
            for (int i = 0; i < pCount - 1; i++)
            {
                Vector2 n0 = segNorms[i];
                Vector2 n1 = segNorms[i];
                if (i > 0 && Vector2.Dot(segNorms[i - 1], segNorms[i]) > 0.72f)
                    n0 = (segNorms[i - 1] + segNorms[i]).normalized;
                if (i < pCount - 2 && Vector2.Dot(segNorms[i], segNorms[i + 1]) > 0.72f)
                    n1 = (segNorms[i] + segNorms[i + 1]).normalized;

                int baseIdx = verts.Count;
                int cols = segments + 1;

                for (int r = 0; r < 2; r++)
                {
                    Vector2 pr = profile[i + r];
                    Vector2 nr = (r == 0) ? n0 : n1;
                    float v = vCoord[i + r];

                    for (int s = 0; s <= segments; s++)
                    {
                        float frac = (float)s / segments;
                        float ang = startRad + frac * arcRad;
                        if (fullCircle && s == segments) ang = startRad;
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);

                        Vector3 localP = new Vector3(pr.x * ca * scale.x, pr.y * scale.y, pr.x * sa * scale.z);
                        Vector3 localN = new Vector3(nr.x * ca / Mathf.Max(0.001f, scale.x),
                                                     nr.y / Mathf.Max(0.001f, scale.y),
                                                     nr.x * sa / Mathf.Max(0.001f, scale.z)).normalized;
                        if (localN.sqrMagnitude < 1e-6f) localN = Vector3.up;

                        verts.Add(pos + rot * localP);
                        norms.Add((rot * localN).normalized);
                        uvs.Add(new Vector2(frac * (arcRad * 0.5f), v));
                    }
                }

                for (int s = 0; s < segments; s++)
                {
                    int a = baseIdx + s;
                    int b = baseIdx + s + 1;
                    int c = baseIdx + cols + s;
                    int d = baseIdx + cols + s + 1;

                    // Winding: outward facing
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            }
        }

        public void AddSmoothSphere(Vector3 center, Vector3 radii, int seg = 14, int rings = 10)
        {
            var prof = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float phi = Mathf.PI * i / rings;
                prof[i] = new Vector2(Mathf.Sin(phi), -Mathf.Cos(phi));
            }
            AddLathe(center, Quaternion.identity, radii, prof, seg);
        }

        public void AddSmoothCylinder(Vector3 pos, Quaternion rot, float rBottom, float rTop, float height, int seg = 16, bool capBottom = true, bool capTop = true)
        {
            var prof = new List<Vector2>();
            if (capBottom) prof.Add(new Vector2(0f, 0f));
            prof.Add(new Vector2(rBottom, 0f));
            prof.Add(new Vector2(rTop, height));
            if (capTop) prof.Add(new Vector2(0f, height));
            AddLathe(pos, rot, Vector3.one, prof, seg);
        }

        /// <summary>Smooth torus centered at pos, lying in local XZ plane (normal along local Y).</summary>
        public void AddTorus(Vector3 pos, Quaternion rot, float majorR, float minorR, int majorSeg = 24, int minorSeg = 10,
            float startArc = 0f, float arcRad = Mathf.PI * 2f)
        {
            int cols = minorSeg + 1;
            int baseIdx = verts.Count;
            bool fullMajor = Mathf.Abs(arcRad - Mathf.PI * 2f) < 0.01f;

            for (int i = 0; i <= majorSeg; i++)
            {
                float u = (float)i / majorSeg;
                float theta = startArc + u * arcRad;
                if (fullMajor && i == majorSeg) theta = startArc;
                float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                Vector3 ringCenter = new Vector3(ct * majorR, 0f, st * majorR);

                for (int j = 0; j <= minorSeg; j++)
                {
                    float v = (float)j / minorSeg;
                    float phi = (j == minorSeg ? 0f : v * Mathf.PI * 2f);
                    float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                    Vector3 nLocal = new Vector3(ct * cp, sp, st * cp);
                    Vector3 pLocal = ringCenter + nLocal * minorR;

                    verts.Add(pos + rot * pLocal);
                    norms.Add((rot * nLocal).normalized);
                    uvs.Add(new Vector2(u * majorR * 0.5f, v));
                }
            }

            for (int i = 0; i < majorSeg; i++)
            {
                for (int j = 0; j < minorSeg; j++)
                {
                    int a = baseIdx + i * cols + j;
                    int b = baseIdx + (i + 1) * cols + j;
                    int c = baseIdx + (i + 1) * cols + j + 1;
                    int d = baseIdx + i * cols + j + 1;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }
        }

        /// <summary>
        /// Smooth tapered tube swept along a Catmull-Rom spline with parallel-transport frames.
        /// Used for gnarled tree trunks/boughs, Art Nouveau scrollwork, chains, lantern brackets, roots.
        /// </summary>
        public void AddTubeAlongPath(IList<Vector3> controlPts, int steps, float rStart, float rEnd, int radialSeg = 10, bool capEnds = true)
        {
            if (controlPts == null || controlPts.Count < 2) return;
            var pts = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
                pts[i] = EvalCatmullRom(controlPts, (float)i / steps);

            Vector3 prevTan = (pts[1] - pts[0]).normalized;
            if (prevTan.sqrMagnitude < 1e-6f) prevTan = Vector3.up;
            Vector3 refUp = Mathf.Abs(Vector3.Dot(prevTan, Vector3.up)) > 0.92f ? Vector3.right : Vector3.up;
            Vector3 normal = Vector3.Cross(prevTan, refUp).normalized;
            Vector3 binormal = Vector3.Cross(prevTan, normal).normalized;

            int cols = radialSeg + 1;
            int baseIdx = verts.Count;
            float distAccum = 0f;

            for (int i = 0; i <= steps; i++)
            {
                float frac = (float)i / steps;
                if (i > 0) distAccum += Vector3.Distance(pts[i], pts[i - 1]);
                Vector3 tan = i < steps ? (pts[i + 1] - pts[i]).normalized : (pts[i] - pts[i - 1]).normalized;
                if (tan.sqrMagnitude < 1e-6f) tan = prevTan;

                Quaternion align = Quaternion.FromToRotation(prevTan, tan);
                normal = (align * normal).normalized;
                binormal = Vector3.Cross(tan, normal).normalized;
                prevTan = tan;

                float radius = Mathf.Lerp(rStart, rEnd, frac);
                for (int s = 0; s <= radialSeg; s++)
                {
                    float ang = (s == radialSeg ? 0f : (float)s / radialSeg * Mathf.PI * 2f);
                    Vector3 n = normal * Mathf.Cos(ang) + binormal * Mathf.Sin(ang);
                    verts.Add(pts[i] + n * radius);
                    norms.Add(n.normalized);
                    uvs.Add(new Vector2((float)s / radialSeg, distAccum * 0.45f));
                }
            }

            for (int i = 0; i < steps; i++)
            {
                for (int s = 0; s < radialSeg; s++)
                {
                    int a = baseIdx + i * cols + s;
                    int b = baseIdx + i * cols + s + 1;
                    int c = baseIdx + (i + 1) * cols + s + 1;
                    int d = baseIdx + (i + 1) * cols + s;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }

            if (capEnds)
            {
                // Start cap
                Vector3 startTan = (pts[0] - pts[1]).normalized;
                int c0 = verts.Count;
                verts.Add(pts[0]); norms.Add(startTan); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s < radialSeg; s++)
                {
                    Vector3 pA = verts[baseIdx + s];
                    Vector3 pB = verts[baseIdx + s + 1];
                    AddTri(pts[0], pA, pB, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.right, startTan);
                }
                // End cap
                Vector3 endTan = (pts[steps] - pts[steps - 1]).normalized;
                int lastRow = baseIdx + steps * cols;
                for (int s = 0; s < radialSeg; s++)
                {
                    Vector3 pA = verts[lastRow + s];
                    Vector3 pB = verts[lastRow + s + 1];
                    AddTri(pts[steps], pB, pA, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.right, endTan);
                }
            }
        }

        static Vector3 EvalCatmullRom(IList<Vector3> pts, float t)
        {
            int n = pts.Count;
            if (n == 2) return Vector3.Lerp(pts[0], pts[1], t);
            float scaled = t * (n - 1);
            int idx = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, n - 2);
            float u = scaled - idx;
            Vector3 p0 = pts[Mathf.Max(0, idx - 1)];
            Vector3 p1 = pts[idx];
            Vector3 p2 = pts[Mathf.Min(n - 1, idx + 1)];
            Vector3 p3 = pts[Mathf.Min(n - 1, idx + 2)];
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * u
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        /// <summary>
        /// Extrudes a closed 2D polygon (counter-clockwise in XY) along Z from -depth/2 to +depth/2
        /// with chamfered bevels on both caps so NO sharp blocky cube edges ever exist.
        /// Works for convex and star-shaped polygons (centroid inside), plus ring-strips via AddExtrudedRing.
        /// </summary>
        public void AddBeveledExtrusion(IList<Vector2> polyCCW, float depth, float bevel, Matrix4x4 xform, float uvScale = 0.25f)
        {
            int n = polyCCW.Count;
            if (n < 3) return;

            Vector2 center = Vector2.zero;
            for (int i = 0; i < n; i++) center += polyCCW[i];
            center /= n;

            float hz = depth * 0.5f;
            float bv = Mathf.Min(bevel, hz * 0.45f);

            // Create 4 rings along Z: front cap inset, front full, back full, back cap inset
            var innerPoly = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = polyCCW[i] - center;
                float len = dir.magnitude;
                innerPoly[i] = len > bv * 1.5f ? center + dir * ((len - bv) / len) : Vector2.Lerp(polyCCW[i], center, 0.2f);
            }

            Vector2[][] rings = bv > 0.001f
                ? new[] { innerPoly, ToArray(polyCCW), ToArray(polyCCW), innerPoly }
                : new[] { ToArray(polyCCW), ToArray(polyCCW) };
            float[] zs = bv > 0.001f
                ? new[] { -hz, -hz + bv, hz - bv, hz }
                : new[] { -hz, hz };

            // Side strips
            for (int r = 0; r < rings.Length - 1; r++)
            {
                float z0 = zs[r], z1 = zs[r + 1];
                float acc = 0f;
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Vector2 a2 = rings[r][i], b2 = rings[r][next];
                    Vector2 c2 = rings[r + 1][next], d2 = rings[r + 1][i];
                    float segLen = Vector2.Distance(a2, b2);

                    Vector3 a = xform.MultiplyPoint3x4(new Vector3(a2.x, a2.y, z0));
                    Vector3 b = xform.MultiplyPoint3x4(new Vector3(b2.x, b2.y, z0));
                    Vector3 c = xform.MultiplyPoint3x4(new Vector3(c2.x, c2.y, z1));
                    Vector3 d = xform.MultiplyPoint3x4(new Vector3(d2.x, d2.y, z1));

                    AddQuad(a, b, c, d,
                        new Vector2(acc * uvScale, z0 * uvScale),
                        new Vector2((acc + segLen) * uvScale, z0 * uvScale),
                        new Vector2((acc + segLen) * uvScale, z1 * uvScale),
                        new Vector2(acc * uvScale, z1 * uvScale));
                    acc += segLen;
                }
            }

            // Front (-Z) and Back (+Z) caps
            Vector3 fCenter = xform.MultiplyPoint3x4(new Vector3(center.x, center.y, -hz));
            Vector3 bCenter = xform.MultiplyPoint3x4(new Vector3(center.x, center.y, hz));
            Vector3 fNorm = xform.MultiplyVector(Vector3.back).normalized;
            Vector3 bNorm = xform.MultiplyVector(Vector3.forward).normalized;
            var capPoly = rings[0];

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector2 pA = capPoly[i], pB = capPoly[next];
                Vector3 fA = xform.MultiplyPoint3x4(new Vector3(pA.x, pA.y, -hz));
                Vector3 fB = xform.MultiplyPoint3x4(new Vector3(pB.x, pB.y, -hz));
                AddTri(fCenter, fB, fA, center * uvScale, pB * uvScale, pA * uvScale, fNorm);

                Vector3 bA = xform.MultiplyPoint3x4(new Vector3(pA.x, pA.y, hz));
                Vector3 bB = xform.MultiplyPoint3x4(new Vector3(pB.x, pB.y, hz));
                AddTri(bCenter, bA, bB, center * uvScale, pA * uvScale, pB * uvScale, bNorm);
            }
        }

        /// <summary>
        /// Extrudes a matched pair of outer &amp; inner ribbons (e.g. pointed Gothic arch molding,
        /// vaulted glass dome shell, arched wall with doorway cutout) along Z from -depth/2 to +depth/2.
        /// Both arrays must have identical length in matching order from left base over apex to right base.
        /// </summary>
        public void AddArchRibbonExtrusion(Vector2[] outerPts, Vector2[] innerPts, float depth, Matrix4x4 xform,
            bool capBases = true, float uvScale = 0.25f)
        {
            int n = outerPts.Length;
            float hz = depth * 0.5f;
            Vector3 fNorm = xform.MultiplyVector(Vector3.back).normalized;
            Vector3 bNorm = xform.MultiplyVector(Vector3.forward).normalized;

            float acc = 0f;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 o0 = outerPts[i], o1 = outerPts[i + 1];
                Vector2 i0 = innerPts[i], i1 = innerPts[i + 1];
                float seg = Vector2.Distance(o0, o1);

                Vector3 fo0 = xform.MultiplyPoint3x4(new Vector3(o0.x, o0.y, -hz));
                Vector3 fo1 = xform.MultiplyPoint3x4(new Vector3(o1.x, o1.y, -hz));
                Vector3 fi0 = xform.MultiplyPoint3x4(new Vector3(i0.x, i0.y, -hz));
                Vector3 fi1 = xform.MultiplyPoint3x4(new Vector3(i1.x, i1.y, -hz));

                Vector3 bo0 = xform.MultiplyPoint3x4(new Vector3(o0.x, o0.y, hz));
                Vector3 bo1 = xform.MultiplyPoint3x4(new Vector3(o1.x, o1.y, hz));
                Vector3 bi0 = xform.MultiplyPoint3x4(new Vector3(i0.x, i0.y, hz));
                Vector3 bi1 = xform.MultiplyPoint3x4(new Vector3(i1.x, i1.y, hz));

                // Front face (-Z outward)
                AddQuad(fo0, fo1, fi1, fi0,
                    o0 * uvScale, o1 * uvScale, i1 * uvScale, i0 * uvScale, fNorm);
                // Back face (+Z outward)
                AddQuad(bo0, bi0, bi1, bo1,
                    o0 * uvScale, i0 * uvScale, i1 * uvScale, o1 * uvScale, bNorm);
                // Outer rim (outward)
                AddQuad(fo0, bo0, bo1, fo1,
                    new Vector2(acc * uvScale, 0f), new Vector2(acc * uvScale, depth * uvScale),
                    new Vector2((acc + seg) * uvScale, depth * uvScale), new Vector2((acc + seg) * uvScale, 0f));
                // Inner soffit (facing into arch opening)
                AddQuad(fi0, fi1, bi1, bi0,
                    new Vector2(acc * uvScale, 0f), new Vector2((acc + seg) * uvScale, 0f),
                    new Vector2((acc + seg) * uvScale, depth * uvScale), new Vector2(acc * uvScale, depth * uvScale));

                acc += seg;
            }

            if (capBases)
            {
                // Left base cap (-Y outward)
                AddQuad(
                    xform.MultiplyPoint3x4(new Vector3(outerPts[0].x, outerPts[0].y, -hz)),
                    xform.MultiplyPoint3x4(new Vector3(innerPts[0].x, innerPts[0].y, -hz)),
                    xform.MultiplyPoint3x4(new Vector3(innerPts[0].x, innerPts[0].y, hz)),
                    xform.MultiplyPoint3x4(new Vector3(outerPts[0].x, outerPts[0].y, hz)),
                    Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                // Right base cap (-Y outward)
                int last = n - 1;
                AddQuad(
                    xform.MultiplyPoint3x4(new Vector3(innerPts[last].x, innerPts[last].y, -hz)),
                    xform.MultiplyPoint3x4(new Vector3(outerPts[last].x, outerPts[last].y, -hz)),
                    xform.MultiplyPoint3x4(new Vector3(outerPts[last].x, outerPts[last].y, hz)),
                    xform.MultiplyPoint3x4(new Vector3(innerPts[last].x, innerPts[last].y, hz)),
                    Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }

        // =========================================================================
        // HIGH-LEVEL SCULPTED GOTHIC ARCHITECTURAL & FUNERAL SHAPES
        // =========================================================================

        public static Vector2[] BuildRoundedRectPoly(float w, float h, float r, int cornerSeg = 4)
        {
            float hw = w * 0.5f, hh = h * 0.5f;
            r = Mathf.Min(r, hw * 0.45f, hh * 0.45f);
            var pts = new List<Vector2>();
            // Counter-clockwise starting bottom-right
            Vector2[] centers =
            {
                new Vector2(hw - r, -hh + r),
                new Vector2(hw - r,  hh - r),
                new Vector2(-hw + r, hh - r),
                new Vector2(-hw + r, -hh + r)
            };
            float[] startAngles = { -Mathf.PI * 0.5f, 0f, Mathf.PI * 0.5f, Mathf.PI };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= cornerSeg; s++)
                {
                    float a = startAngles[c] + (Mathf.PI * 0.5f) * s / cornerSeg;
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                }
            }
            return pts.ToArray();
        }

        public void AddRoundedSlab(Vector3 center, Quaternion rot, float w, float h, float depth, float cornerR = 0.06f, float bevel = 0.025f)
        {
            var poly = BuildRoundedRectPoly(w, h, cornerR, 3);
            AddBeveledExtrusion(poly, depth, bevel, Matrix4x4.TRS(center, rot, Vector3.one));
        }

        /// <summary>Pointed Gothic Lancet Arch frame (real hollow arch, never blocky).</summary>
        public void AddGothicArch(Vector3 baseCenter, Quaternion rot, float halfSpan, float springH, float apexH,
            float mouldThick, float depth, int curveSeg = 8)
        {
            var outer = new List<Vector2>();
            var inner = new List<Vector2>();
            float ow = halfSpan + mouldThick;
            float oa = apexH + mouldThick * 1.25f;

            // Left jamb bottom -> spring
            outer.Add(new Vector2(-ow, 0f)); inner.Add(new Vector2(-halfSpan, 0f));
            outer.Add(new Vector2(-ow, springH)); inner.Add(new Vector2(-halfSpan, springH));

            // Left pointed curve -> apex
            Vector2 oCtrlL = new Vector2(-ow * 0.88f, springH + (oa - springH) * 0.66f);
            Vector2 iCtrlL = new Vector2(-halfSpan * 0.86f, springH + (apexH - springH) * 0.64f);
            for (int s = 1; s <= curveSeg; s++)
            {
                float t = (float)s / curveSeg;
                outer.Add(QuadBezier(new Vector2(-ow, springH), oCtrlL, new Vector2(0f, oa), t));
                inner.Add(QuadBezier(new Vector2(-halfSpan, springH), iCtrlL, new Vector2(0f, apexH), t));
            }

            // Apex -> right spring
            Vector2 oCtrlR = new Vector2(ow * 0.88f, springH + (oa - springH) * 0.66f);
            Vector2 iCtrlR = new Vector2(halfSpan * 0.86f, springH + (apexH - springH) * 0.64f);
            for (int s = 1; s <= curveSeg; s++)
            {
                float t = (float)s / curveSeg;
                outer.Add(QuadBezier(new Vector2(0f, oa), oCtrlR, new Vector2(ow, springH), t));
                inner.Add(QuadBezier(new Vector2(0f, apexH), iCtrlR, new Vector2(halfSpan, springH), t));
            }

            // Right jamb -> bottom
            outer.Add(new Vector2(ow, 0f)); inner.Add(new Vector2(halfSpan, 0f));

            AddArchRibbonExtrusion(outer.ToArray(), inner.ToArray(), depth, Matrix4x4.TRS(baseCenter, rot, Vector3.one));
        }

        /// <summary>Solid wall bulkhead with a centered pointed Gothic doorway cutout.</summary>
        public void AddWallWithGothicDoorway(Vector3 baseCenter, Quaternion rot, float totalW, float totalH,
            float doorHalfW, float doorSpringH, float doorApexH, float depth, int curveSeg = 8)
        {
            var outer = new List<Vector2>();
            var inner = new List<Vector2>();
            float hw = totalW * 0.5f;

            // Map left base, left corner, top edge, right corner, right base cleanly to inner doorway curve
            int totalCurvePts = curveSeg * 2 + 1;
            var doorPts = new List<Vector2> { new Vector2(-doorHalfW, 0f), new Vector2(-doorHalfW, doorSpringH) };
            Vector2 ctrlL = new Vector2(-doorHalfW * 0.86f, doorSpringH + (doorApexH - doorSpringH) * 0.64f);
            Vector2 ctrlR = new Vector2(doorHalfW * 0.86f, doorSpringH + (doorApexH - doorSpringH) * 0.64f);
            for (int s = 1; s <= curveSeg; s++)
                doorPts.Add(QuadBezier(new Vector2(-doorHalfW, doorSpringH), ctrlL, new Vector2(0f, doorApexH), (float)s / curveSeg));
            for (int s = 1; s <= curveSeg; s++)
                doorPts.Add(QuadBezier(new Vector2(0f, doorApexH), ctrlR, new Vector2(doorHalfW, doorSpringH), (float)s / curveSeg));
            doorPts.Add(new Vector2(doorHalfW, 0f));

            int count = doorPts.Count;
            for (int i = 0; i < count; i++)
            {
                inner.Add(doorPts[i]);
                if (i == 0) outer.Add(new Vector2(-hw, 0f));
                else if (i == 1) outer.Add(new Vector2(-hw, Mathf.Min(totalH, doorSpringH)));
                else if (i == count - 2) outer.Add(new Vector2(hw, Mathf.Min(totalH, doorSpringH)));
                else if (i == count - 1) outer.Add(new Vector2(hw, 0f));
                else
                {
                    float u = (float)(i - 2) / Mathf.Max(1, totalCurvePts - 1);
                    float ox = Mathf.Lerp(-hw, hw, u);
                    // Subtle curved crown matching coach ceiling profile
                    float archLift = Mathf.Sin(u * Mathf.PI) * 0.25f;
                    outer.Add(new Vector2(ox, totalH + archLift));
                }
            }

            AddArchRibbonExtrusion(outer.ToArray(), inner.ToArray(), depth, Matrix4x4.TRS(baseCenter, rot, Vector3.one));
        }

        /// <summary>Solid lancet stained-glass pane fitting inside AddGothicArch.</summary>
        public void AddLancetPane(Vector3 baseCenter, Quaternion rot, float halfSpan, float springH, float apexH, float depth, int curveSeg = 7)
        {
            var poly = new List<Vector2>
            {
                new Vector2(-halfSpan, 0f),
                new Vector2(halfSpan, 0f),
                new Vector2(halfSpan, springH)
            };
            Vector2 ctrlR = new Vector2(halfSpan * 0.86f, springH + (apexH - springH) * 0.64f);
            Vector2 ctrlL = new Vector2(-halfSpan * 0.86f, springH + (apexH - springH) * 0.64f);
            for (int s = 1; s <= curveSeg; s++)
                poly.Add(QuadBezier(new Vector2(halfSpan, springH), ctrlR, new Vector2(0f, apexH), (float)s / curveSeg));
            for (int s = 1; s <= curveSeg; s++)
                poly.Add(QuadBezier(new Vector2(0f, apexH), ctrlL, new Vector2(-halfSpan, springH), (float)s / curveSeg));

            AddBeveledExtrusion(poly, depth, 0.01f, Matrix4x4.TRS(baseCenter, rot, Vector3.one), uvScale: 0.34f);
        }

        /// <summary>Curved tumblehome Victorian railway carriage underframe hull.</summary>
        public void AddCoachHull(float length, float halfW = 3.85f)
        {
            var poly = new List<Vector2>
            {
                new Vector2(-halfW * 0.86f, 0.95f),
                new Vector2(0f, 0.78f),
                new Vector2(halfW * 0.86f, 0.95f),
                new Vector2(halfW * 1.02f, 1.52f),
                new Vector2(halfW * 0.98f, 2.20f),
                new Vector2(-halfW * 0.98f, 2.20f),
                new Vector2(-halfW * 1.02f, 1.52f)
            };
            AddBeveledExtrusion(poly, length, 0.07f, Matrix4x4.identity, uvScale: 0.25f);
        }

        /// <summary>Double-curved Victorian clerestory bell roof (walkable crown + sweeping eaves).</summary>
        public void AddClerestoryRoof(float length, float baseY = 7.05f, float halfW = 4.18f)
        {
            var poly = new List<Vector2>
            {
                new Vector2(-halfW, baseY - 0.08f),
                new Vector2(0f, baseY + 0.14f),
                new Vector2(halfW, baseY - 0.08f),
                new Vector2(halfW * 0.96f, baseY + 0.24f),
                new Vector2(halfW * 0.68f, baseY + 0.72f),
                new Vector2(1.48f, baseY + 0.94f),
                new Vector2(1.36f, baseY + 1.32f),
                new Vector2(0.88f, baseY + 1.44f),
                new Vector2(-0.88f, baseY + 1.44f),
                new Vector2(-1.36f, baseY + 1.32f),
                new Vector2(-1.48f, baseY + 0.94f),
                new Vector2(-halfW * 0.68f, baseY + 0.72f),
                new Vector2(-halfW * 0.96f, baseY + 0.24f)
            };
            AddBeveledExtrusion(poly, length, 0.07f, Matrix4x4.identity, uvScale: 0.22f);
        }

        /// <summary>Thick curved radial barrel-vault greenhouse glass dome for the Conservatory.</summary>
        public void AddBarrelVaultShell(Vector3 center, float rOut, float rIn, float length, int seg = 16, float heightRatio = 1f)
        {
            var outer = new Vector2[seg + 1];
            var inner = new Vector2[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI - (Mathf.PI * i / seg);
                outer[i] = new Vector2(Mathf.Cos(a) * rOut, Mathf.Sin(a) * rOut * heightRatio);
                inner[i] = new Vector2(Mathf.Cos(a) * rIn, Mathf.Sin(a) * rIn * heightRatio);
            }
            AddArchRibbonExtrusion(outer, inner, length, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one));
        }

        /// <summary>Classic hexagonal Victorian mourning coffin (tapered foot, wide shoulders, beveled stepped lid).</summary>
        public void AddVictorianCoffin(Vector3 baseCenter, Quaternion rot, float length = 2.45f, float shoulderW = 0.88f, float height = 0.68f, bool lidOnly = false)
        {
            float hl = length * 0.5f;
            float shZ = hl * 0.36f;
            float footW = shoulderW * 0.52f * 0.5f;
            float headW = shoulderW * 0.62f * 0.5f;
            float shW = shoulderW * 0.5f;

            // Counter-clockwise hexagonal casket silhouette in XY (rotated horizontally onto XZ via Matrix)
            Vector2[] hex =
            {
                new Vector2(-footW, -hl),
                new Vector2(footW, -hl),
                new Vector2(shW, shZ),
                new Vector2(headW, hl),
                new Vector2(-headW, hl),
                new Vector2(-shW, shZ)
            };

            Quaternion layFlat = rot * Quaternion.Euler(90f, 0f, 0f);
            if (!lidOnly)
            {
                // Lower molded plinth + flared body
                AddBeveledExtrusion(ScalePoly(hex, 1.08f), 0.12f, 0.03f,
                    Matrix4x4.TRS(baseCenter + rot * new Vector3(0f, 0.06f, 0f), layFlat, Vector3.one), 0.5f);
                AddBeveledExtrusion(hex, height - 0.18f, 0.04f,
                    Matrix4x4.TRS(baseCenter + rot * new Vector3(0f, 0.12f + (height - 0.18f) * 0.5f, 0f), layFlat, Vector3.one), 0.5f);
            }
            else
            {
                // Stepped beveled casket lid
                AddBeveledExtrusion(ScalePoly(hex, 1.04f), 0.10f, 0.035f,
                    Matrix4x4.TRS(baseCenter + rot * new Vector3(0f, height - 0.05f, 0f), layFlat, Vector3.one), 0.5f);
                AddBeveledExtrusion(ScalePoly(hex, 0.82f), 0.09f, 0.035f,
                    Matrix4x4.TRS(baseCenter + rot * new Vector3(0f, height + 0.04f, 0f), layFlat, Vector3.one), 0.5f);
            }
        }

        /// <summary>Smooth pleated black-velvet mourning drape / canopy swag with organic sinusoidal folds.</summary>
        public void AddDrapedVelvetCurtain(Vector3 topCenter, Quaternion rot, float width, float height, float foldDepth = 0.09f, int segX = 14, int segY = 10)
        {
            int cols = segX + 1;
            int baseIdx = verts.Count;
            var grid = new Vector3[segY + 1, cols];

            for (int y = 0; y <= segY; y++)
            {
                float v = (float)y / segY;
                float pinch = Mathf.Lerp(1f, 0.78f, Mathf.Sin(v * Mathf.PI) * 0.55f); // graceful waist tie-in
                for (int x = 0; x <= segX; x++)
                {
                    float u = (float)x / segX;
                    float lx = (u - 0.5f) * width * pinch;
                    float ly = -v * height;
                    float lz = Mathf.Sin(u * Mathf.PI * 6f) * foldDepth * (0.4f + v * 0.6f)
                             + Mathf.Sin(v * Mathf.PI) * 0.08f;
                    grid[y, x] = topCenter + rot * new Vector3(lx, ly, lz);
                }
            }

            // Emit double-sided smooth draped fabric
            for (int side = 0; side < 2; side++)
            {
                int bIdx = verts.Count;
                for (int y = 0; y <= segY; y++)
                {
                    for (int x = 0; x <= segX; x++)
                    {
                        Vector3 dx = x < segX ? grid[y, x + 1] - grid[y, x] : grid[y, x] - grid[y, x - 1];
                        Vector3 dy = y < segY ? grid[y + 1, x] - grid[y, x] : grid[y, x] - grid[y - 1, x];
                        Vector3 n = Vector3.Cross(dy, dx).normalized;
                        if (side == 1) n = -n;
                        verts.Add(grid[y, x] + n * (side == 0 ? 0.008f : 0.008f));
                        norms.Add(n);
                        uvs.Add(new Vector2((float)x / segX, (float)y / segY));
                    }
                }
                for (int y = 0; y < segY; y++)
                {
                    for (int x = 0; x < segX; x++)
                    {
                        int a = bIdx + y * cols + x;
                        int b = bIdx + y * cols + x + 1;
                        int c = bIdx + (y + 1) * cols + x + 1;
                        int d = bIdx + (y + 1) * cols + x;
                        if (side == 0) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c); }
                        else           { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
                    }
                }
            }
        }

        /// <summary>Open smooth tapered cone for volumetric light shafts (UV.y = 0 at source -> 1 at far end).</summary>
        public void AddVolumetricCone(float rNear, float rFar, float length, int seg = 20)
        {
            int cols = seg + 1;
            int baseIdx = verts.Count;
            float slopeY = (rNear - rFar) / Mathf.Max(0.01f, length);
            for (int ring = 0; ring < 2; ring++)
            {
                float v = ring;
                float r = ring == 0 ? rNear : rFar;
                float y = ring * length;
                for (int s = 0; s <= seg; s++)
                {
                    float u = (float)s / seg;
                    float ang = (s == seg ? 0f : u * Mathf.PI * 2f);
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    verts.Add(new Vector3(ca * r, y, sa * r));
                    norms.Add(new Vector3(ca, slopeY, sa).normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }
            for (int s = 0; s < seg; s++)
            {
                int a = baseIdx + s, b = baseIdx + s + 1, c = baseIdx + cols + s + 1, d = baseIdx + cols + s;
                tris.Add(a); tris.Add(d); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
        }

        /// <summary>Smooth radial portal disc in XY plane with centered UVs (0..1) for FuneralPortalVortex.shader.</summary>
        public void AddPortalDisc(float radiusX, float radiusY, int seg = 32, int rings = 6)
        {
            int centerIdx = verts.Count;
            verts.Add(Vector3.zero);
            norms.Add(Vector3.forward);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int r = 1; r <= rings; r++)
            {
                float rf = (float)r / rings;
                for (int s = 0; s < seg; s++)
                {
                    float a = (float)s / seg * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    verts.Add(new Vector3(ca * radiusX * rf, sa * radiusY * rf, 0f));
                    norms.Add(Vector3.forward);
                    uvs.Add(new Vector2(0.5f + ca * 0.5f * rf, 0.5f + sa * 0.5f * rf));
                }
            }

            for (int s = 0; s < seg; s++)
            {
                int next = (s + 1) % seg;
                tris.Add(centerIdx);
                tris.Add(centerIdx + 1 + next);
                tris.Add(centerIdx + 1 + s);
            }
            for (int r = 1; r < rings; r++)
            {
                int r0 = centerIdx + 1 + (r - 1) * seg;
                int r1 = centerIdx + 1 + r * seg;
                for (int s = 0; s < seg; s++)
                {
                    int next = (s + 1) % seg;
                    tris.Add(r0 + s); tris.Add(r0 + next); tris.Add(r1 + next);
                    tris.Add(r0 + s); tris.Add(r1 + next); tris.Add(r1 + s);
                }
            }
        }

        /// <summary>Smooth subdivided plane in XZ (for scrolling GPU terrain, river water, and soft mist ribbons).</summary>
        public void AddSubdividedPlane(float sizeX, float sizeZ, int segX, int segZ)
        {
            int cols = segX + 1;
            int baseIdx = verts.Count;
            for (int z = 0; z <= segZ; z++)
            {
                float vz = (float)z / segZ;
                float pz = (vz - 0.5f) * sizeZ;
                for (int x = 0; x <= segX; x++)
                {
                    float ux = (float)x / segX;
                    float px = (ux - 0.5f) * sizeX;
                    verts.Add(new Vector3(px, 0f, pz));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(ux, vz));
                }
            }
            for (int z = 0; z < segZ; z++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int a = baseIdx + z * cols + x;
                    int b = baseIdx + z * cols + x + 1;
                    int c = baseIdx + (z + 1) * cols + x + 1;
                    int d = baseIdx + (z + 1) * cols + x;
                    tris.Add(a); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                }
            }
        }

        /// <summary>Smooth organic dome ridge for distant misty horizon hills (zero sharp pyramids or cubes).</summary>
        public void AddOrganicHillDome(float rx, float ry, float rz, int seg = 16, int rings = 9, int seed = 7)
        {
            int cols = seg + 1;
            int baseIdx = verts.Count;
            for (int r = 0; r <= rings; r++)
            {
                float phi = (Mathf.PI * 0.54f) * r / rings;
                float sp = Mathf.Sin(phi), cp = Mathf.Cos(phi);
                for (int s = 0; s <= seg; s++)
                {
                    float theta = (s == seg ? 0f : (float)s / seg * Mathf.PI * 2f);
                    float ct = Mathf.Cos(theta), st = Mathf.Sin(theta);
                    float und = 0.84f + 0.16f * Mathf.Sin(theta * 3f + seed) + 0.12f * Mathf.Cos(phi * 4f - theta * 2f + seed * 1.7f);
                    Vector3 p = new Vector3(sp * ct * rx * und, cp * ry * und, sp * st * rz * und);
                    verts.Add(p);
                    norms.Add(new Vector3(p.x / (rx * rx), p.y / (ry * ry), p.z / (rz * rz)).normalized);
                    uvs.Add(new Vector2((float)s / seg, (float)r / rings));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int a = baseIdx + r * cols + s;
                    int b = baseIdx + r * cols + s + 1;
                    int c = baseIdx + (r + 1) * cols + s + 1;
                    int d = baseIdx + (r + 1) * cols + s;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }
        }

        public Mesh Build(string meshName, bool generateLightmapUV2 = true)
        {
            var mesh = new Mesh { name = meshName };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            if (generateLightmapUV2 && verts.Count > 0 && tris.Count > 0)
            {
                var p = new UnwrapParam
                {
                    angleError = 0.12f,
                    areaError = 0.18f,
                    hardAngle = 82f,
                    packMargin = 0.015f
                };
                Unwrapping.GenerateSecondaryUVSet(mesh, p);
            }
            return mesh;
        }

        public static Mesh SaveMeshAsset(Mesh mesh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetUVs(0, mesh.uv);
                if (mesh.uv2 != null && mesh.uv2.Length > 0) existing.SetUVs(1, mesh.uv2);
                existing.SetTriangles(mesh.triangles, 0);
                existing.RecalculateBounds();
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        static Vector2 QuadBezier(Vector2 a, Vector2 ctrl, Vector2 b, float t)
        {
            float it = 1f - t;
            return it * it * a + 2f * it * t * ctrl + t * t * b;
        }

        static Vector2[] ScalePoly(Vector2[] poly, float s)
        {
            var outP = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++) outP[i] = poly[i] * s;
            return outP;
        }

        static Vector2[] ToArray(IList<Vector2> list)
        {
            var arr = new Vector2[list.Count];
            for (int i = 0; i < list.Count; i++) arr[i] = list[i];
            return arr;
        }
    }
}
#endif
