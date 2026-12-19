#if UNITY_EDITOR
using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods.Editor
{
    /// <summary>
    /// Sculpts the four colossal walkable sleeping gods in smooth organic geometry with
    /// anatomical contours, rain-bleached crests, mossy crevices, and walkable slopes (< 38 deg).
    /// Unity coordinates: +Z is North, +X is East.
    /// </summary>
    public static class GardenGodSculptor
    {
        // =========================================================================
        // 1. AETHELGARD: COLOSSAL SLEEPING STONE HEAD, FOREARM, OPEN PALM & FINGER BRIDGE
        // =========================================================================

        /// <summary>
        /// Continuous smooth anatomical sleeping stone head, closed eyelids, classical nose,
        /// lips, chin, ears, neck tendons & shoulders overlooking the Weeping Mirror-Lake.
        /// Faces South (-Z) toward the arriving Warlock!
        /// </summary>
        public static Mesh BuildAethelgardHead()
        {
            const int uSegs = 76;
            const int vSegs = 64;
            const float scale = 0.62f; // ~96m shoulder span, ~58m above the lake — monumental yet crisp in fog!

            var mb = new SmoothMeshBuilder();
            int stride = uSegs + 1;

            for (int iv = 0; iv <= vSegs; iv++)
            {
                float v = iv / (float)vSegs;
                float s = -1f + 2f * v;
                float yBase = s * 76f;

                for (int iu = 0; iu <= uSegs; iu++)
                {
                    float u = iu / (float)uSegs;
                    float theta = (u - 0.5f) * Mathf.PI * 2f;
                    float sinT = Mathf.Sin(theta), cosT = Mathf.Cos(theta), absT = Mathf.Abs(theta);

                    float rx, rzFront, rzBack;
                    if (s >= 0.24f)
                    {
                        // Classical monumental cranium (slightly broader, less egg-tall!)
                        float dome = Mathf.Sqrt(Mathf.Max(0.0004f, 1f - Mathf.Pow((s - 0.24f) / 0.76f, 2.15f)));
                        float crownHair = 1f + 0.085f * Mathf.Sin(theta * 14f + s * 6f) * GardenNoise.SmoothStep(0.65f, 1.35f, absT) * (1f - GardenNoise.SmoothStep(0.75f, 0.96f, s));
                        rx = 48.5f * dome * crownHair;
                        rzFront = 46.5f * dome;
                        rzBack = 54.0f * dome * crownHair;
                    }
                    else if (s >= -0.42f)
                    {
                        float jt = (0.24f - s) / 0.66f;
                        // Strong classical cheekbones & sculpted noble jawline
                        rx = 48.5f + 2.4f * Mathf.Exp(-Mathf.Pow((jt - 0.20f) / 0.17f, 2f))
                             - 6.2f * GardenNoise.SmoothStep(0.32f, 0.70f, jt)
                             - 14.5f * Mathf.Pow(GardenNoise.SmoothStep(0.64f, 1f, jt), 1.30f);
                        rzFront = 46.5f - 2.4f * jt - 3.8f * Mathf.Pow(GardenNoise.SmoothStep(0.78f, 1f, jt), 2f);
                        rzBack = 54.0f - 18.0f * GardenNoise.SmoothStep(0.15f, 0.95f, jt);
                    }
                    else
                    {
                        // Broad monumental mossy stone shoulders & draped chest emerging out of the Mirror-Lake!
                        float nt = (-0.42f - s) / 0.58f;
                        float flare = Mathf.Pow(GardenNoise.SmoothStep(0.10f, 1f, nt), 1.32f);
                        rx = Mathf.Lerp(30.0f, 134.0f, flare);
                        rzFront = Mathf.Lerp(40.5f, 34.0f, GardenNoise.SmoothStep(0f, 0.16f, nt)) + flare * 56f;
                        rzBack = Mathf.Lerp(36.0f, 76.0f, flare);
                    }

                    float px = sinT * rx;
                    float py = yBase * 0.90f; // Slightly broader, less stretched classical head height!
                    float pz = cosT * (cosT >= 0f ? rzFront : rzBack);
                    float ao = 0.98f, tearWet = 0f;

                    // Sculpted ancient stone ears & flowing weathered hair locks framing the temples
                    if (s > -0.25f && s < 0.45f && absT > 1.25f && absT < 2.25f)
                    {
                        float ear = GardenNoise.Gauss2(absT - 1.56f, 0.22f, py - 2f, 11.5f);
                        px += Mathf.Sign(sinT) * ear * 5.2f;
                        pz -= ear * 1.6f;
                        float lockWave = Mathf.Sin(theta * 18f + py * 0.08f) * 0.5f + 0.5f;
                        float hairMantle = GardenNoise.SmoothStep(1.22f, 1.58f, absT) * GardenNoise.SmoothStep(-32f, 10f, py) * (1f - GardenNoise.SmoothStep(44f, 64f, py));
                        px += Mathf.Sign(sinT) * hairMantle * (3.2f + lockWave * 3.8f);
                        pz += Mathf.Sign(cosT) * hairMantle * (1.8f + lockWave * 2.2f);
                        ao -= hairMantle * (1f - lockWave) * 0.24f;
                    }

                    float faceMask = GardenNoise.SmoothStep(1.48f, 0.95f, absT)
                                   * GardenNoise.SmoothStep(-0.62f, -0.44f, s)
                                   * (1f - GardenNoise.SmoothStep(0.72f, 0.94f, s));

                    if (faceMask > 0.001f)
                    {
                        float fx = px, fy = py, afx = Mathf.Abs(fx);
                        float dx = 0f, dy = 0f, dz = 0f;

                        // Temples & supraorbital brow
                        float temple = GardenNoise.Gauss2(afx - 37f, 9.5f, fy - 25f, 14f);
                        dz -= temple * 3.1f; ao -= temple * 0.10f;

                        float browY = 22f + 2.6f * Mathf.Sin(Mathf.Clamp01((afx - 4f) / 26f) * Mathf.PI);
                        dz += GardenNoise.Gauss2(afx - 19f, 17.5f, fy - browY, 4.8f) * 5.4f;
                        dz += GardenNoise.Gauss2(fx, 6.2f, fy - 21.2f, 4.6f) * 3.1f;
                        dz -= GardenNoise.Gauss2(fx, 1.8f, fy - 21.5f, 4.2f) * 0.95f;

                        // Deep sleeping eye sockets, closed eyelids & tear channels
                        float socket = GardenNoise.Gauss2(afx - 19.5f, 12.2f, fy - 13f, 7.4f);
                        dz -= socket * 7.8f; ao -= socket * 0.36f;

                        float eyeball = GardenNoise.Gauss2(afx - 19.4f, 9.0f, fy - 12.8f, 5.4f);
                        dz += eyeball * 6.8f; ao += eyeball * 0.14f;

                        float lidFoldY = 17.2f - 1.5f * Mathf.Pow((afx - 19.2f) / 10.5f, 2f);
                        float upperFold = GardenNoise.Gauss2(afx - 19.2f, 9.4f, fy - lidFoldY, 1.15f);
                        dz -= upperFold * 1.95f; ao -= upperFold * 0.34f;

                        float lashY = 11.2f + 1.8f * Mathf.Pow((afx - 19.4f) / 10.2f, 2f);
                        float lashSpan = GardenNoise.SmoothStep(30f, 27.2f, afx) * GardenNoise.SmoothStep(8.6f, 11.2f, afx);
                        if (lashSpan > 0.001f)
                        {
                            dz += Mathf.Exp(-Mathf.Pow((fy - (lashY + 0.95f)) / 0.85f, 2f)) * lashSpan * 1.55f;
                            float seam = Mathf.Exp(-Mathf.Pow((fy - lashY) / 0.6f, 2f)) * lashSpan;
                            dz -= seam * 2.25f; ao -= seam * 0.48f;
                            dz += Mathf.Exp(-Mathf.Pow((fy - (lashY - 1.15f)) / 1.1f, 2f)) * lashSpan * 0.85f;
                        }

                        float tearTrackX = 18.8f + (11f - Mathf.Clamp(fy, -35f, 11f)) * 0.06f;
                        if (fy < 12.2f)
                        {
                            float riv = 0.72f + 0.28f * Mathf.Sin(afx * 4.4f + fy * 0.25f);
                            float tg = Mathf.Exp(-Mathf.Pow((afx - tearTrackX) / 3.2f, 2f)) * GardenNoise.SmoothStep(-40f, 10f, fy) * riv;
                            dz -= tg * 1.1f; ao -= tg * 0.22f;
                            tearWet = Mathf.Max(tearWet, Mathf.Clamp01(tg * 1.35f));
                        }

                        // Cheekbones & buccal hollow
                        float malar = GardenNoise.Gauss2(afx - 26.5f, 13.5f, fy - (3.5f + (afx - 16f) * 0.24f), 7.6f);
                        dz += malar * 5.0f; dx += Mathf.Sign(fx) * malar * 2.2f;
                        float buccal = GardenNoise.Gauss2(afx - 25.5f, 10.5f, fy + 12.5f, 8.5f);
                        dz -= buccal * 3.1f; ao -= buccal * 0.16f;

                        // Classical nose bridge, tip, nostrils (bold dramatic relief in raking twilight!)
                        if (fy > -11f && fy < 23f && afx < 18f)
                        {
                            float nt = Mathf.Clamp01((19.5f - fy) / 23.5f);
                            float prof = (0.40f + 0.60f * Mathf.Pow(nt, 0.80f))
                                       * GardenNoise.SmoothStep(22.5f, 18f, fy)
                                       * GardenNoise.SmoothStep(-8.2f, -3.6f, fy);
                            float bw = Mathf.Lerp(4.2f, 3.6f, nt) + 4.4f * (1f - GardenNoise.SmoothStep(-8f, 10f, fy)) * 0.35f;
                            dz += Mathf.Exp(-(fx * fx) / (8.4f * 8.4f)) * prof * 8.2f
                                + Mathf.Exp(-(fx * fx) / (bw * bw)) * prof * 10.2f;
                        }
                        float noseTip = GardenNoise.Gauss2(fx, 4.9f, fy + 3.8f, 4.1f);
                        dz += noseTip * 6.4f; dy -= noseTip * 0.9f;

                        float ala = GardenNoise.Gauss2(afx - 7.6f, 3.6f, fy + 5.0f, 3.4f);
                        dz += ala * 5.8f; dx += Mathf.Sign(fx) * ala * 1.4f;

                        float nostril = GardenNoise.Gauss2(afx - 4.9f, 2.6f, fy + 7.1f, 2.4f);
                        dz -= nostril * 2.4f; dy += nostril * 0.8f; ao -= nostril * 0.48f;

                        // Serene sleeping lips & chin (smooth continuous seam, zero pinhole)
                        dz += GardenNoise.Gauss2(fx, 16.5f, fy + 14.2f, 8.8f) * 4.2f;
                        float mouthSpan = GardenNoise.SmoothStep(16.8f, 13.6f, afx);
                        if (mouthSpan > 0.001f)
                        {
                            float cupid = 0.85f * Mathf.Exp(-Mathf.Pow((afx - 2.9f) / 2.2f, 2f)) - 0.25f * Mathf.Exp(-(fx * fx) / 3.8f);
                            float uLipY = -13.6f + cupid - 1.8f * Mathf.Pow(afx / 15f, 2f);
                            dz += Mathf.Exp(-Mathf.Pow((fy - uLipY) / 2.15f, 2f)) * mouthSpan * 4.2f;
                            float seam = Mathf.Exp(-Mathf.Pow((fy - (-15.8f - 1.05f * Mathf.Pow(afx / 15f, 2f))) / 0.92f, 2f))
                                       * GardenNoise.SmoothStep(16.4f, 14.2f, afx);
                            dz -= seam * 3.1f; ao -= seam * 0.50f;
                            dz += Mathf.Exp(-Mathf.Pow((fy - (-18.5f - 0.5f * Mathf.Pow(afx / 13.5f, 2f))) / 2.45f, 2f))
                                * GardenNoise.SmoothStep(14.8f, 11.2f, afx) * 4.6f;
                        }
                        float lm = GardenNoise.Gauss2(fx, 11.2f, fy + 23.2f, 2.6f);
                        dz -= lm * 2.6f; ao -= lm * 0.24f;
                        float chin = GardenNoise.Gauss2(fx, 10.2f, fy + 30.2f, 5.8f);
                        dz += chin * 5.2f; dy -= chin * 0.9f;

                        px += dx * faceMask;
                        py += dy * faceMask;
                        pz += dz * faceMask;
                    }

                    // Collarbones & neck tendons
                    if (s < -0.44f && absT < 1.35f)
                    {
                        float scmX = 6f + (py + 76f) * 0.38f;
                        float scm = Mathf.Exp(-Mathf.Pow((Mathf.Abs(px) - scmX) / 4.8f, 2f))
                                  * GardenNoise.SmoothStep(-74f, -66f, py) * (1f - GardenNoise.SmoothStep(-48f, -43f, py));
                        pz += scm * 2.6f;
                        float clav = Mathf.Exp(-Mathf.Pow((py - (-68f + Mathf.Abs(px) * 0.09f)) / 3.4f, 2f))
                                   * GardenNoise.SmoothStep(5f, 12f, Mathf.Abs(px)) * (1f - GardenNoise.SmoothStep(52f, 68f, Mathf.Abs(px)));
                        pz += clav * 3.8f;
                    }

                    // Weathering strata & mossy fractures
                    float strata = GardenNoise.Fbm(px * 0.06f + py * 0.10f, pz * 0.06f, 3);
                    float roughZ = Mathf.Lerp(1f, 0.25f, faceMask);
                    float crack = Mathf.Max(0f, 1f - Mathf.Abs(strata) * 14f) * (0.4f + 0.6f * roughZ);
                    float disp = strata * 1.4f * roughZ - crack * 0.95f;
                    float rOut = Mathf.Sqrt(px * px + pz * pz) + 0.001f;
                    px += (px / rOut) * disp;
                    pz += (pz / rOut) * disp;
                    ao = Mathf.Clamp(ao - crack * 0.36f, 0.16f, 1.02f);

                    // Vertex colors: ancient wet slate-basalt stone, rain-washed highlights on brow/nose, deep glowing teal tear tracks, lush emerald moss on crown/temples/shoulders!
                    float sheltered = GardenNoise.SmoothStep(0.86f, 0.48f, ao) * (0.55f + 0.45f * GardenNoise.ValueNoise(px * 0.22f, py * 0.22f));
                    float exposedPale = GardenNoise.SmoothStep(0.88f, 1.01f, ao) * GardenNoise.SmoothStep(-10f, 30f, py) * (1f - tearWet) * 0.30f;
                    float crownMoss = GardenNoise.SmoothStep(18f, 42f, py) * (0.52f + 0.48f * (strata * 0.5f + 0.5f));
                    float shoulderMoss = GardenNoise.SmoothStep(-34f, -56f, py) * (0.62f + 0.38f * (strata * 0.5f + 0.5f));
                    float templeMoss = GardenNoise.SmoothStep(0.95f, 1.55f, absT) * 0.68f;
                    float mossMask = Mathf.Clamp01(crownMoss + shoulderMoss + templeMoss + sheltered * 0.85f) * (1f - tearWet * 0.80f);

                    Color stoneCol = Color.Lerp(new Color(0.52f * ao, 0.55f * ao, 0.60f * ao), new Color(0.74f, 0.76f, 0.79f), exposedPale);
                    stoneCol = Color.Lerp(stoneCol, new Color(0.14f, 0.36f, 0.40f), tearWet * 0.76f);
                    stoneCol = Color.Lerp(stoneCol, new Color(0.16f, 0.33f, 0.20f), mossMask * 0.86f);

                    // Face looks South (-Z) in Unity space: map local +Z -> -Z (and flip X to preserve right-handedness!)
                    mb.AddVertex(new Vector3(-px * scale, py * scale, -pz * scale), new Vector2(u * 14f, v * 14f), stoneCol);
                }
            }

            for (int iv = 0; iv < vSegs; iv++)
            {
                for (int iu = 0; iu < uSegs; iu++)
                {
                    int a = iv * stride + iu;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Outward winding facing South (-Z) toward the Mirror-Lake & arriving Warlock
                    mb.AddQuad(a, b, d, c);
                }
            }

            return mb.ToMesh("Aethelgard_Head", false, 1f / 14f);
        }

        /// <summary>
        /// Aethelgard's Walkable Mossy Forearm, Upturned Open Palm, 4 Curled Stone Fingers,
        /// AND the Walkable Extended Index Finger Bridge ascending all the way to Aethelgard's Shoulder/Brow Terrace!
        /// Every slope is smoothly graded (< 32 deg) so the Warlock walks across the colossal god effortlessly!
        /// </summary>
        public static Mesh BuildAethelgardArmPalmAndFingers()
        {
            var mb = new SmoothMeshBuilder();

            // 1. Forearm & Upturned Open Palm sweeping gently from (-60, 0.8, -16) up to (-48, 21.0, 48)
            Vector3[] armSpine =
            {
                new Vector3(-60f, 0.8f, -16f),
                new Vector3(-56f, 6.2f, 0f),
                new Vector3(-52f, 12.6f, 16f),
                new Vector3(-50f, 17.8f, 28f),
                new Vector3(-49f, 20.4f, 38f),
                new Vector3(-48f, 21.0f, 52f)
            };

            const int spineSegs = 48;
            const int ringSegs = 28;
            int baseIdx = mb.VertexCount;
            int stride = ringSegs + 1;

            for (int iseg = 0; iseg <= spineSegs; iseg++)
            {
                float t = iseg / (float)spineSegs;
                Vector3 pt = GardenNoise.CatmullRom(armSpine, t);
                Vector3 pPrev = GardenNoise.CatmullRom(armSpine, Mathf.Max(0f, t - 0.02f));
                Vector3 pNext = GardenNoise.CatmullRom(armSpine, Mathf.Min(1f, t + 0.02f));
                Vector3 tang = (pNext - pPrev).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;
                Vector3 up = Vector3.Cross(tang, right).normalized;

                float wristDip = Mathf.Exp(-Mathf.Pow((t - 0.56f) / 0.09f, 2f));
                float inPalm = GardenNoise.SmoothStep(0.54f, 0.68f, t);
                float palmProg = Mathf.Clamp01((t - 0.56f) / 0.44f);
                float tipCap = t > 0.94f ? Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow((t - 0.94f) / 0.06f, 2f))) : 1f;

                float halfW = Mathf.Lerp(8.2f, 6.2f, GardenNoise.SmoothStep(0f, 0.56f, t)) * (1f - 0.14f * wristDip);
                halfW = Mathf.Lerp(halfW, 15.8f + 1.8f * Mathf.Sin(palmProg * Mathf.PI * 0.85f), inPalm) * tipCap;

                float halfH = Mathf.Lerp(5.2f, 3.8f, GardenNoise.SmoothStep(0f, 0.58f, t));
                halfH = Mathf.Lerp(halfH, 3.8f - palmProg * 0.5f, inPalm) * tipCap;

                for (int ir = 0; ir <= ringSegs; ir++)
                {
                    float uRing = ir / (float)ringSegs;
                    float ang = uRing * Mathf.PI * 2f;
                    float cosA = Mathf.Cos(ang), sinA = Mathf.Sin(ang);

                    float sx = Mathf.Sign(sinA) * Mathf.Pow(Mathf.Abs(sinA), 0.78f) * halfW;
                    float sy = Mathf.Sign(cosA) * Mathf.Pow(Mathf.Abs(cosA), 0.84f) * halfH;
                    float ao = 0.96f;

                    if (cosA > 0.1f)
                    {
                        float topM = Mathf.Pow(cosA, 1.3f) * tipCap;
                        // Flatten top slightly so it forms a broad natural walkable stone highway & palm sanctuary
                        sy *= Mathf.Lerp(0.86f, 0.74f, inPalm);
                        if (inPalm > 0.05f)
                        {
                            // Thenar & hypothenar mounds framing the cupped cloister plaza
                            sy += GardenNoise.Gauss2(sinA - 0.62f, 0.32f, palmProg - 0.34f, 0.24f) * inPalm * 2.1f * topM;
                            sy += GardenNoise.Gauss2(sinA + 0.64f, 0.28f, palmProg - 0.46f, 0.32f) * inPalm * 1.5f * topM;
                            float cup = GardenNoise.Gauss2(sinA, 0.44f, palmProg - 0.48f, 0.26f) * inPalm;
                            sy -= cup * 0.9f * topM; ao -= cup * 0.16f * topM;
                        }
                    }

                    Vector3 wp = pt + right * sx + up * sy;
                    float pn = GardenNoise.Fbm(wp.x * 0.14f, wp.z * 0.14f + wp.y * 0.1f, 2);
                    wp.y += pn * 0.22f * tipCap;
                    ao = Mathf.Clamp(ao - Mathf.Max(0f, 1f - Mathf.Abs(pn) * 14f) * 0.25f, 0.22f, 1.0f);

                    float moss = Mathf.Clamp01(Mathf.Max(0f, cosA) * 0.62f * (0.55f + pn * 0.6f) + GardenNoise.SmoothStep(0.84f, 0.54f, ao) * 0.55f);
                    Color col = Color.Lerp(new Color(0.68f * ao, 0.70f * ao, 0.74f * ao), new Color(0.24f, 0.40f, 0.26f), moss * 0.78f);
                    mb.AddVertex(wp, new Vector2(uRing * 5f, t * 10f), col);
                }
            }

            for (int iseg = 0; iseg < spineSegs; iseg++)
            {
                for (int ir = 0; ir < ringSegs; ir++)
                {
                    int a = baseIdx + iseg * stride + ir;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    mb.AddQuad(a, c, d, b);
                }
            }

            // 2. Four Sculpted Curled Monumental Stone Fingers + Thumb Framing the Open Palm
            Vector3[][] curledDigits =
            {
                // Middle finger (curling gracefully skyward)
                new[] { new Vector3(-47f, 21.2f, 54f), new Vector3(-45f, 27.5f, 64f), new Vector3(-43f, 34.0f, 66f), new Vector3(-42f, 37.5f, 60f) },
                // Ring finger
                new[] { new Vector3(-54f, 21.0f, 53f), new Vector3(-56f, 26.8f, 62f), new Vector3(-57f, 32.5f, 62f), new Vector3(-55f, 35.2f, 56f) },
                // Little finger
                new[] { new Vector3(-60f, 20.6f, 48f), new Vector3(-64f, 25.0f, 54f), new Vector3(-66f, 29.2f, 52f), new Vector3(-63f, 31.0f, 47f) },
                // Thumb (extending east toward the Mirror-Lake)
                new[] { new Vector3(-35f, 20.4f, 38f), new Vector3(-27f, 23.0f, 43f), new Vector3(-22f, 26.2f, 49f), new Vector3(-20f, 28.4f, 54f) }
            };
            float[] digitRadii = { 3.3f, 3.0f, 2.5f, 3.6f };

            for (int d = 0; d < curledDigits.Length; d++)
            {
                float r0 = digitRadii[d];
                mb.AddSplineTube(
                    curledDigits[d],
                    t =>
                    {
                        float kn = 1f + 0.11f * Mathf.Exp(-Mathf.Pow((t - 0.34f) / 0.06f, 2f))
                                      + 0.09f * Mathf.Exp(-Mathf.Pow((t - 0.68f) / 0.06f, 2f));
                        return Mathf.Lerp(r0, r0 * 0.56f, t) * kn;
                    },
                    16, 12,
                    (t, ang) =>
                    {
                        float top = Mathf.Clamp01(Mathf.Sin(ang) * 0.5f + 0.5f);
                        float moss = top * 0.45f * (1f - t * 0.4f);
                        return Color.Lerp(new Color(0.70f, 0.72f, 0.76f), new Color(0.24f, 0.40f, 0.25f), moss);
                    },
                    2f, 6f, true);
            }

            // 3. WALKABLE EXTENDED INDEX FINGER BRIDGE sweeping from Open Palm (-38, 21.8, 52) -> Aethelgard's Shoulder/Brow Terrace (-20, 32.5, 92)
            Vector3[] bridgeFinger =
            {
                new Vector3(-39f, 21.6f, 52f),
                new Vector3(-34f, 25.0f, 64f),
                new Vector3(-28f, 28.6f, 77f),
                new Vector3(-22f, 31.6f, 89f),
                new Vector3(-16f, 33.4f, 100f)
            };
            mb.AddSplineTube(
                bridgeFinger,
                t => Mathf.Lerp(4.2f, 3.4f, t) * (1f + 0.08f * Mathf.Sin(t * Mathf.PI * 3f)),
                24, 14,
                (t, ang) =>
                {
                    float moss = Mathf.Clamp01(0.45f + 0.35f * Mathf.Sin(t * 9f + ang));
                    return Color.Lerp(new Color(0.72f, 0.74f, 0.78f), new Color(0.26f, 0.42f, 0.27f), moss * 0.65f);
                },
                2f, 8f, true,
                (t, ang, offset) =>
                {
                    // Broaden slightly and gently flatten the upper dorsal walking path along the finger bridge
                    if (offset.y > 0f) offset.y *= 0.68f;
                    return offset;
                });

            // 4. Walkable Mossy Shoulder Terrace connecting the fingertip landing (-16, 33.4, 100) to the Brow Shrine (-26, 36.2, 106)
            mb.AddDisplacedSphere(
                new Vector3(-24f, 32.2f, 104f),
                new Vector3(16f, 4.8f, 12f),
                20, 14,
                local =>
                {
                    float n = GardenNoise.Fbm(local.x * 0.16f, local.z * 0.16f, 2);
                    if (local.y > 1.8f) local.y = Mathf.Lerp(local.y, 3.8f, 0.65f);
                    return local + new Vector3(n * 0.7f, n * 0.35f, n * 0.7f);
                },
                unit => Color.Lerp(new Color(0.64f, 0.67f, 0.71f), new Color(0.25f, 0.42f, 0.25f), GardenNoise.SmoothStep(0.1f, 0.75f, unit.y)),
                Mathf.PI, 4f);

            return mb.ToMesh("Aethelgard_ArmPalmBridge", true);
        }

        // =========================================================================
        // 2. CERNUN-VAEL: WALKABLE MOSSY STAG-LEVIATHAN SPINE & BRANCHING ANTLERS
        // =========================================================================

        public static Mesh BuildCernunVaelBody()
        {
            var mb = new SmoothMeshBuilder();

            // Broad mossy spine curving gently from eastern shore (108, 1.8, -14) up to (74, 16.2, 28) -> cervine head resting at (62, 10.5, 36)
            Vector3[] spine =
            {
                new Vector3(110f, 1.2f, -16f),
                new Vector3(102f, 5.2f, -4f),
                new Vector3(93f, 9.8f, 8f),
                new Vector3(84f, 14.0f, 19f),
                new Vector3(76f, 16.0f, 28f),
                new Vector3(68f, 14.0f, 34f),
                new Vector3(58f, 9.2f, 38f)
            };

            mb.AddSplineTube(
                spine,
                t =>
                {
                    float body = Mathf.Sin(Mathf.Clamp(t * 0.86f + 0.10f, 0.08f, 0.96f) * Mathf.PI);
                    float r = 9.2f * body;
                    if (t > 0.76f) r = Mathf.Lerp(5.4f, 2.2f, (t - 0.76f) / 0.24f); // elongated cervine skull/muzzle
                    float ribs = 1f + Mathf.Sin(t * 34f) * 0.045f * GardenNoise.SmoothStep(0.15f, 0.65f, t) * (1f - GardenNoise.SmoothStep(0.65f, 0.78f, t));
                    return Mathf.Max(2.1f, r * ribs);
                },
                38, 18,
                (t, ang) =>
                {
                    float moss = Mathf.Clamp01(0.45f + 0.45f * Mathf.Sin(ang) + GardenNoise.Fbm(t * 6f, ang, 2) * 0.25f);
                    return Color.Lerp(new Color(0.56f, 0.59f, 0.63f), new Color(0.24f, 0.41f, 0.26f), moss * 0.82f);
                },
                3f, 9f, true,
                (t, ang, offset) =>
                {
                    // Gently flatten dorsal ridge for smooth walkable footing along the entire mossy spine!
                    if (offset.y > 0f) offset.y *= 0.72f;
                    float n = GardenNoise.Fbm(t * 9f + offset.x * 0.1f, offset.z * 0.1f, 2);
                    return offset * (1f + n * 0.07f);
                });

            return mb.ToMesh("CernunVael_Body", true);
        }

        public static Mesh BuildCernunVaelAntlers(out Vector3[] lanternHangPoints)
        {
            var mb = new SmoothMeshBuilder();
            var hangList = new System.Collections.Generic.List<Vector3>();
            Color boneBase = new Color(0.84f, 0.82f, 0.76f);
            Color boneTip = new Color(0.92f, 0.90f, 0.85f);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3[] mainBeam =
                {
                    new Vector3(74f, 16.5f, 29f + side * 3.0f),
                    new Vector3(78f, 28.0f, 30f + side * 12.5f),
                    new Vector3(73f, 42.5f, 27f + side * 23.0f),
                    new Vector3(64f, 54.0f, 23f + side * 20.5f),
                    new Vector3(56f, 62.0f, 19f + side * 13.5f)
                };

                mb.AddSplineTube(
                    mainBeam,
                    t => Mathf.Lerp(1.65f, 0.26f, t),
                    22, 9,
                    (t, ang) => Color.Lerp(boneBase, boneTip, t),
                    1f, 6f, true);

                // Branching crown tines (4 primary + forked sub-tines)
                for (int k = 1; k <= 4; k++)
                {
                    Vector3 b = mainBeam[k];
                    Vector3 t1 = b + new Vector3(-3.8f * k * 0.45f, 7.2f + k * 1.8f, side * (5.0f - k * 0.8f));
                    Vector3 t2 = b + new Vector3(-8.5f - k * 0.9f, 14.0f + k * 2.2f, side * (2.4f - k * 0.5f));
                    float rTine = Mathf.Max(0.24f, 0.88f - k * 0.13f);
                    mb.AddSplineTube(
                        new[] { b, t1, t2 },
                        u => Mathf.Lerp(rTine, rTine * 0.22f, u),
                        10, 7,
                        (u, ang) => Color.Lerp(boneBase, boneTip, u),
                        1f, 3f, true);

                    // Secondary forked royal sub-tine
                    Vector3 forkStart = Vector3.Lerp(b, t1, 0.65f);
                    Vector3 forkMid = forkStart + new Vector3(3.2f, 4.8f, side * 3.6f);
                    Vector3 forkTip = forkStart + new Vector3(6.2f, 9.8f, side * 5.8f);
                    mb.AddSplineTube(
                        new[] { forkStart, forkMid, forkTip },
                        u => Mathf.Lerp(rTine * 0.62f, 0.14f, u),
                        8, 6,
                        (u, ang) => Color.Lerp(boneBase, boneTip, u),
                        1f, 2f, true);

                    if (k <= 3) hangList.Add(b);
                }
            }

            lanternHangPoints = hangList.ToArray();
            return mb.ToMesh("CernunVael_Antlers", true);
        }

        // =========================================================================
        // 3. OPHANIEL: SLEEPING ALABASTER SERAPH & 6 SHINGLED STONE WINGS
        // =========================================================================

        public static Mesh BuildOphanielSeraph()
        {
            var mb = new SmoothMeshBuilder();
            Vector3 headCenter = new Vector3(-92f, 7.2f, -28f);

            // Serene sculpted sleeping alabaster seraph head facing South-East (132 deg) toward the arriving player!
            Quaternion headTilt = Quaternion.Euler(14f, 132f, -12f);
            mb.AddDisplacedSphere(
                headCenter,
                new Vector3(10.6f, 12.6f, 10.8f),
                36, 26,
                local =>
                {
                    Vector3 p = local;
                    if (p.z > 0f)
                    {
                        float brow = GardenNoise.Gauss2(Mathf.Abs(p.x) - 3.6f, 3.0f, p.y - 4.4f, 1.3f) * 1.45f;
                        float sockets = GardenNoise.Gauss2(Mathf.Abs(p.x) - 3.7f, 2.5f, p.y - 2.6f, 1.65f) * -2.2f;
                        float lids = GardenNoise.Gauss2(Mathf.Abs(p.x) - 3.7f, 1.9f, p.y - 2.5f, 0.85f) * 1.65f;
                        float nose = GardenNoise.Gauss2(p.x, 1.65f, p.y - 0.6f, 3.8f) * 3.4f;
                        float cheeks = GardenNoise.Gauss2(Mathf.Abs(p.x) - 5.4f, 2.8f, p.y + 0.5f, 2.4f) * 1.3f;
                        float lips = GardenNoise.Gauss2(p.x, 2.8f, p.y + 4.3f, 1.15f) * 1.65f
                                   - GardenNoise.Gauss2(p.x, 2.5f, p.y + 4.5f, 0.38f) * 0.95f;
                        float chin = GardenNoise.Gauss2(p.x, 2.8f, p.y + 7.6f, 2.0f) * 1.5f;
                        p.z += brow + sockets + lids + nose + cheeks + lips + chin;
                    }
                    else
                    {
                        // Sculpted flowing stone hair waves sweeping back from Ophaniel's temples
                        float wave = Mathf.Sin(p.y * 0.95f + Mathf.Atan2(p.x, p.z) * 5f) * 0.75f;
                        p.x += Mathf.Sign(p.x) * (0.9f + wave * 0.45f);
                        p.z -= 0.7f + wave * 0.35f;
                    }
                    float wr = GardenNoise.Fbm(p.x * 0.16f, p.y * 0.16f + p.z * 0.16f, 2) * 0.22f;
                    p += new Vector3(wr, wr * 0.5f, wr);
                    return headTilt * p;
                },
                unit =>
                {
                    float moss = GardenNoise.SmoothStep(0.28f, 0.88f, unit.y) * 0.48f;
                    float hollow = unit.z > 0.35f ? GardenNoise.Gauss2(Mathf.Abs(unit.x) - 0.34f, 0.18f, unit.y - 0.20f, 0.12f) * 0.28f : 0f;
                    Color baseStone = Color.Lerp(new Color(0.84f, 0.83f, 0.82f), new Color(0.42f, 0.46f, 0.52f), hollow);
                    return Color.Lerp(baseStone, new Color(0.24f, 0.40f, 0.30f), moss);
                },
                Mathf.PI, 4f);

            // Six majestic sweeping cathedral-stone wings built from broad overlapping sculpted feather blades!
            for (int w = 0; w < 6; w++)
            {
                int side = (w % 2 == 0) ? 1 : -1;
                int tier = w / 2;
                Vector3 root = new Vector3(-95f, 3.8f + tier * 2.8f, -28f + side * (9.0f + tier * 5.0f));
                Quaternion wingRot = Quaternion.Euler(0f, side * (24f + tier * 18f), 12f + tier * 8f);

                Vector3[] archBone =
                {
                    root + wingRot * new Vector3(1.5f, -2.0f, 0f),
                    root + wingRot * new Vector3(-6.0f, 5.2f, side * 1.2f),
                    root + wingRot * new Vector3(-15.5f, 6.8f, side * 2.2f),
                    root + wingRot * new Vector3(-24.5f, 3.2f, side * 2.8f)
                };
                mb.AddSplineTube(
                    archBone,
                    t => Mathf.Lerp(1.35f, 0.55f, t),
                    12, 8,
                    (t, ang) => Color.Lerp(new Color(0.32f, 0.44f, 0.38f), new Color(0.84f, 0.83f, 0.82f), GardenNoise.SmoothStep(0.0f, 0.5f, t)),
                    1f, 4f, true);

                // 11 broad overlapping sculpted primary feather blades + 7 lush covert blades per wing!
                // Align blade width along the wing arch direction so BOTH left & right wings read broad & angelic from all angles!
                Vector3 archDir = (archBone[3] - archBone[0]).normalized;
                Vector3 widthDir = new Vector3(archDir.x, 0.12f, archDir.z).normalized;
                Vector3 normDir = Vector3.Cross(Vector3.up, widthDir).normalized;

                for (int f = 0; f < 11; f++)
                {
                    float ft = f / 10f;
                    Vector3 bPt = GardenNoise.CatmullRom(archBone, 0.05f + ft * 0.90f);
                    float len = 12.5f + Mathf.Sin(ft * Mathf.PI * 0.75f) * 14.5f + ft * 4.5f;
                    Vector3 mid = bPt + wingRot * new Vector3(-2.6f - ft * 3.4f, len * 0.54f, side * (0.8f + ft * 2.8f) * 0.5f);
                    Vector3 tip = bPt + wingRot * new Vector3(-6.8f - ft * 7.2f, len, side * (1.2f + ft * 3.8f));
                    mb.AddFeatherBlade(
                        bPt, mid, tip,
                        widthDir, normDir,
                        Mathf.Lerp(2.45f, 1.75f, ft),
                        Mathf.Lerp(0.62f, 0.36f, ft),
                        new Color(0.58f, 0.64f, 0.70f),
                        new Color(0.90f, 0.89f, 0.86f));
                }
                for (int c = 0; c < 7; c++)
                {
                    float ct = c / 6f;
                    Vector3 bPt = GardenNoise.CatmullRom(archBone, 0.08f + ct * 0.78f) + normDir * (side * 0.55f);
                    float len = 7.5f + ct * 7.5f;
                    Vector3 mid = bPt + wingRot * new Vector3(-1.8f - ct * 2.2f, len * 0.52f, side * (0.5f + ct * 1.6f) * 0.5f);
                    Vector3 tip = bPt + wingRot * new Vector3(-4.2f - ct * 4.5f, len, side * (0.8f + ct * 2.2f));
                    mb.AddFeatherBlade(
                        bPt, mid, tip,
                        widthDir, normDir,
                        2.25f, 0.52f,
                        new Color(0.40f, 0.52f, 0.46f),
                        new Color(0.84f, 0.84f, 0.84f));
                }
            }

            // WALKABLE FEATHERED STONE RAMP sweeping gently around Ophaniel's South flank so her sleeping face stays 100% unobstructed!
            Vector3[] wingRamp =
            {
                new Vector3(-56f, 1.4f, -38f),
                new Vector3(-67f, 5.2f, -40f),
                new Vector3(-78f, 9.4f, -41f),
                new Vector3(-88f, 12.6f, -39f)
            };
            mb.AddSplineTube(
                wingRamp,
                t => Mathf.Lerp(5.4f, 6.4f, Mathf.Sin(t * Mathf.PI * 0.7f)),
                22, 16,
                (t, ang) =>
                {
                    float top = Mathf.Clamp01(Mathf.Sin(ang) * 0.5f + 0.5f);
                    float featherVein = Mathf.Sin(t * 26f + Mathf.Cos(ang) * 3.5f) * 0.08f;
                    Color stone = Color.Lerp(new Color(0.70f, 0.72f, 0.76f), new Color(0.86f, 0.85f, 0.83f), top + featherVein);
                    return Color.Lerp(stone, new Color(0.24f, 0.40f, 0.30f), top * 0.34f);
                },
                2f, 6f, true,
                (t, ang, off) => new Vector3(off.x, off.y * 0.34f, off.z));

            return mb.ToMesh("Ophaniel_Seraph", true);
        }

        // =========================================================================
        // 4. CHELONIA-NYX: CARAPACE SHELL ISLANDS, HEAD & WALKABLE SEA ARCHES
        // =========================================================================

        public static readonly Vector4[] TurtleShellIsles =
        {
            // (x, z, radius, height)
            new Vector4(74f, -80f, 15.5f, 8.2f),  // High Carapace Summit
            new Vector4(58f, -72f, 9.2f, 4.8f),   // Western Shell Isle (connects to Vesperhaven shore)
            new Vector4(88f, -74f, 9.5f, 5.2f),   // Eastern Shell Isle
            new Vector4(68f, -94f, 8.8f, 4.4f),   // Southern Shell Isle
            new Vector4(84f, -91f, 8.2f, 4.0f)    // Mossy Scute Isle
        };

        public static Mesh BuildCheloniaNyxShells()
        {
            var mb = new SmoothMeshBuilder();

            // Primordial sleeping turtle head emerging peacefully toward Vesperhaven (50, 1.2, -62)
            mb.AddDisplacedSphere(
                new Vector3(50f, 1.0f, -62f),
                new Vector3(7.4f, 4.4f, 6.2f),
                20, 14,
                local =>
                {
                    float f = Mathf.Sin(local.x * 0.9f) * 0.22f + GardenNoise.Fbm(local.x * 0.22f, local.z * 0.22f, 2) * 0.55f;
                    return local + new Vector3(f, f * 0.4f, f);
                },
                unit => Color.Lerp(new Color(0.54f, 0.58f, 0.56f), new Color(0.24f, 0.42f, 0.27f), GardenNoise.SmoothStep(0.05f, 0.7f, unit.y)),
                Mathf.PI, 3f);

            // Five terraced mossy carapace shell-scute domes
            for (int idx = 0; idx < TurtleShellIsles.Length; idx++)
            {
                var ti = TurtleShellIsles[idx];
                float r = ti.z, h = ti.w;
                mb.AddDisplacedSphere(
                    new Vector3(ti.x, -1.6f, ti.y),
                    new Vector3(r, h + 1.8f, r),
                    24, 14,
                    local =>
                    {
                        float r2d = Mathf.Sqrt(local.x * local.x + local.z * local.z);
                        float scuteStep = Mathf.Sin((r2d / r) * Mathf.PI * 3f) * 0.28f;
                        float er = GardenNoise.Fbm(local.x * 0.14f + idx * 3.1f, local.z * 0.14f, 3) * 0.85f;
                        return new Vector3(local.x + er * 0.35f, local.y + scuteStep + er * 0.35f, local.z + er * 0.35f);
                    },
                    unit =>
                    {
                        float moss = GardenNoise.SmoothStep(0.12f, 0.72f, unit.y);
                        return Color.Lerp(new Color(0.50f, 0.54f, 0.54f), new Color(0.22f, 0.40f, 0.25f), moss * 0.85f);
                    },
                    Mathf.PI * 0.62f, 4f);
            }

            // Two walkable curved carapace stone arches bridging the shell archipelago
            Vector3[][] arches =
            {
                // Shore / Western Isle -> High Carapace Summit
                new[] { new Vector3(58f, 3.6f, -72f), new Vector3(65f, 6.8f, -76f), new Vector3(74f, 7.6f, -80f) },
                // High Carapace Summit -> Eastern Shell Isle
                new[] { new Vector3(74f, 7.4f, -80f), new Vector3(81f, 6.4f, -77f), new Vector3(88f, 4.4f, -74f) },
                // Vesperhaven shore (49, 2.2, -55) -> Turtle Head -> Western Shell Isle
                new[] { new Vector3(50f, 2.0f, -54f), new Vector3(51f, 3.4f, -63f), new Vector3(58f, 4.2f, -71f) }
            };
            for (int a = 0; a < arches.Length; a++)
            {
                mb.AddSplineTube(
                    arches[a],
                    t => 2.2f,
                    14, 10,
                    (t, ang) => Color.Lerp(new Color(0.58f, 0.60f, 0.62f), new Color(0.25f, 0.42f, 0.28f), 0.5f),
                    2f, 4f, true,
                    (t, ang, off) => new Vector3(off.x, off.y * 0.45f, off.z));
            }

            return mb.ToMesh("CheloniaNyx_ShellIsles", true);
        }
    }
}
#endif
