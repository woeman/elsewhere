// The Welkin's sky: a gradient that darkens with altitude toward space, the sun, a ringed moon,
// stars and a faint Milky Way that come out as the air thins, and a thin blue limb on the horizon.
Shader "Elsewhere/WelkinSky"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Pass
        {
            Name "WelkinSky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WelkinCommon.hlsl"

            float3 _WkZen0, _WkHor0, _WkZen1, _WkHor1, _WkLimb, _WkGlow, _WkMoon;
            float _WkStarBoost, _WkSpace;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.dir = w - _WorldSpaceCameraPos;
                o.positionCS = TransformWorldToHClip(w);
                // Pin it to the far plane so it never cuts through the world.
                #if UNITY_REVERSED_Z
                    o.positionCS.z = o.positionCS.w * 1e-6;
                #else
                    o.positionCS.z = o.positionCS.w * (1.0 - 1e-6);
                #endif
                return o;
            }

            float hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float3 stars(float3 d)
            {
                float3 p = d * 300.0; float3 c = floor(p); float3 f = frac(p) - 0.5; float h = hash3(c);
                if (h < 0.92) return 0;
                float3 o = float3(hash3(c + 7.1), hash3(c + 3.3), hash3(c + 1.7)) - 0.5; float r = length(f - o * 0.6);
                float b = smoothstep(0.16, 0.0, r) * pow((h - 0.92) / 0.08, 2.5) * 2.6 * (0.75 + 0.25 * sin(_WkTime * 2.0 + h * 60.0));
                return b * lerp(float3(1.0, 0.82, 0.7), float3(0.75, 0.85, 1.0), hash3(c + 2.2));
            }
            float band(float3 d) { float3 ax = normalize(float3(0.3, 0.25, -0.92)); float g = 1.0 - abs(dot(d, ax)); return pow(g, 6.0); }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = saturate(_WkAlt / _WkSpace); float tt = smoothstep(0.0, 1.0, pow(t, 0.8));
                float dip = acos(saturate(_WkR / (_WkR + max(_WkAlt, 0.0))));
                float a = asin(clamp(d.y, -1.0, 1.0)) + dip;
                float3 zen = lerp(_WkZen0, _WkZen1, tt), hor = lerp(_WkHor0, _WkHor1, tt);
                float k = saturate(a / (1.5708 + dip));
                float3 col = lerp(hor, zen, pow(k, lerp(0.42, 0.22, tt)));
                float sd = max(dot(d, _WkSun), 0.0);
                col += _WkLimb * exp(-max(a, 0.0) * lerp(9.0, 70.0, tt)) * (0.15 + 0.85 * tt);
                col += _WkGlow * (pow(sd, 5.0) * 0.38 * (1.0 - 0.5 * tt) + pow(sd, 48.0) * 0.7);
                col += _WkSunCol * smoothstep(0.99962, 0.99985, sd) * 30.0;
                // A ringed moon.
                float md = dot(d, _WkMoon); float mr = 0.045;
                float3 mx = normalize(cross(_WkMoon, float3(0, 1, 0))), my = cross(mx, _WkMoon);
                float2 q = float2(dot(d, mx), dot(d, my));
                float moonVis = lerp(0.18, 1.0, saturate(tt + _WkStarBoost * 0.5));
                if (md > 0.0)
                {
                    float r = length(q);
                    float2 rq = float2(q.x * 0.94 + q.y * 0.34, (q.y * 0.94 - q.x * 0.34) * 3.4); float rr = length(rq);
                    float ring = smoothstep(0.074, 0.07, rr) * smoothstep(0.058, 0.062, rr) * ((r > mr || rq.y > 0.0) ? 1.0 : 0.0);
                    if (r < mr)
                    {
                        float l = saturate(dot(normalize(_WkMoon * 0.6 + (q.x * mx + q.y * my) / mr), _WkSun) * 0.8 + 0.25);
                        col = lerp(col, float3(0.86, 0.82, 0.78) * (0.15 + l) * 1.2, moonVis * smoothstep(mr, mr * 0.96, r));
                    }
                    col += float3(0.9, 0.8, 0.7) * ring * 0.45 * moonVis;
                }
                float sv = saturate(smoothstep(0.3, 0.95, t) + _WkStarBoost) * smoothstep(0.0, 0.06, a) * (1.0 - pow(sd, 3.0));
                col += stars(d) * sv;
                col += float3(0.55, 0.5, 0.7) * band(d) * 0.12 * sv * (0.6 + 0.4 * wk_fbm(float2(atan2(d.z, d.x) * 8.0, d.y * 20.0)));
                if (a < 0.0) col = lerp(_WkFogCol, _WkFogCol * 0.8, smoothstep(0.0, -0.4, a));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
