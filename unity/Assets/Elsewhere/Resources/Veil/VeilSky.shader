// The sky (world.js skyMat): the atmosphere toward every direction, the sun's disc, and beyond the air the
// Milky Way, four nebulas, three layers of stars and the odd shooting star. Drawn on a big sphere that
// follows the camera, behind everything.
Shader "Elsewhere/VeilSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "VeilCommon.hlsl"
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = FarPlane(TransformWorldToHClip(o.w));
                return o;
            }
            float3 stars(float3 d, float sc, float thr, float gain)
            {
                float3 p = d * sc; float3 i = floor(p); float3 f = frac(p) - 0.5;
                float h = h13(i);
                if (h < thr) return 0;
                float3 o = float3(h13(i + 7.1), h13(i + 3.3), h13(i + 1.7)) - 0.5;
                float dist = length(f - o * 0.8) / sc;
                float b = pow(h13(i + 11.0), 10.0) * 7.0 + 0.12;
                float3 c = lerp(float3(1.0, 0.7, 0.5), float3(0.6, 0.78, 1.0), h13(i + 5.0));
                float tw = 1.0 + 0.5 * sin(_VTime * (3.0 + h * 9.0) + h * 40.0) * (1.0 - smoothstep(4000.0, 15000.0, length(_WorldSpaceCameraPos - _VPC) - PR));
                return c * b * gain * tw * exp(-pow(dist / _VPix, 2.0) * 1.4);
            }
            // ART.nebulas: direction, colour, size (kept in step with VeilArt.Nebulas)
            void nebula(float3 d, float3 nd, float3 nc, float size, float i, inout float3 col)
            {
                nd = normalize(nd);
                float a = acos(clamp(dot(d, nd), -1.0, 1.0)) / size;
                float m = exp(-a * a * 1.6);
                if (m <= 0.002) return;
                float w = fbm3(d * 5.0 + i * 7.0);
                float s = fbm3(d * 3.2 + w * 1.6 + i * 3.0);
                float fil = pow(max(0.0, 1.0 - abs(fbm3(d * 9.0 + w * 2.0) - 0.5) * 5.0), 3.0);
                col += nc * m * (smoothstep(0.42, 0.8, s + m * 0.25) * 0.09 + fil * 0.05 * m);
                col += lerp(nc, 1.0, 0.5) * m * m * smoothstep(0.62, 0.9, s) * 0.06;
                col *= 1.0 - m * smoothstep(0.55, 0.75, fbm3(d * 14.0 + i)) * 0.6;   // dark dust
            }
            float3 space(float3 d)
            {
                float3 col = 0;
                float3 gn = normalize(float3(0.3, 0.45, -0.84));
                float g = dot(d, gn);
                float band = exp(-g * g * 14.0);
                float core = pow(max(0.0, dot(d, normalize(float3(0.85, 0.1, 0.5)))), 3.0);
                float mw = fbm3(d * 4.0) * 0.75 + fbm3(d * 11.0) * 0.35;
                float dust = smoothstep(0.45, 0.75, fbm3(d * 7.0 + 3.0)) * exp(-g * g * 60.0);
                col += band * (0.012 + 0.06 * core) * mw * lerp(float3(0.55, 0.62, 0.9), float3(1.0, 0.82, 0.6), core) * (1.0 - dust * 0.85);
                nebula(d, float3(0.55, 0.62, 0.55), float3(0.9, 0.25, 0.6), 0.38, 0, col);
                nebula(d, float3(-0.7, 0.35, 0.6), float3(0.15, 0.6, 0.85), 0.45, 1, col);
                nebula(d, float3(-0.2, -0.3, -0.93), float3(1.0, 0.5, 0.2), 0.32, 2, col);
                nebula(d, float3(0.4, 0.85, -0.35), float3(0.45, 0.3, 1.0), 0.3, 3, col);
                col += stars(d, 220.0, 0.962 - band * 0.05, 0.8);
                col += stars(d, 520.0, 0.985 - band * 0.05, 0.5);
                col += stars(d, 80.0, 0.975, 1.6);
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float tt = _VTime / 5.5 + k * 0.37; float id = floor(tt) + k * 17.0; float ph = frac(tt);
                    if (h11(id * 1.37) > 0.55 || ph > 0.12) continue;
                    float3 a = normalize(float3(h11(id * 3.1) - 0.5, h11(id * 1.7) - 0.3, h11(id * 5.3) - 0.5));
                    float3 b = normalize(cross(a, float3(h11(id * 2.3) - 0.5, 1.0, 0.2)));
                    float s = ph / 0.12;
                    float3 p1 = normalize(a + b * s * 0.35), p0 = normalize(a + b * max(s - 0.25, 0.0) * 0.35);
                    float3 ab = p1 - p0; float tq = clamp(dot(d - p0, ab) / dot(ab, ab), 0.0, 1.0);
                    float dd = length(d - (p0 + ab * tq));
                    col += float3(0.8, 0.9, 1.0) * exp(-pow(dd / (_VPix * 1.2), 2.0)) * tq * (1.0 - s) * 5.0;
                }
                return col;
            }
            half4 frag(V i) : SV_Target
            {
                float3 rd = normalize(i.w - _WorldSpaceCameraPos);
                float3 ro = _WorldSpaceCameraPos - _VPC;
                float3 L, T; atmo(ro, rd, 1e12, 12, L, T);
                float2 hp = rsph(ro, rd, PR - 60.0);
                float open = hp.x > 0.0 ? 0.0 : 1.0;
                float mu = dot(rd, _VSunDir);
                float3 col = L;
                col += T * open * _VSunI * float3(1.0, 0.96, 0.9) * (smoothstep(0.99988, 0.99993, mu) * 14.0 + pow(max(mu, 0.0), 900.0) * 0.25);
                float lum = dot(L, float3(0.3, 0.55, 0.15));
                if (open > 0.0 && lum < 0.06) col += T * space(rd) / (1.0 + lum * 260.0);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
