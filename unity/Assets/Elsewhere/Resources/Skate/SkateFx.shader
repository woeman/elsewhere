// Every additive glow on the skate planets, one shader with a _Kind switch:
// 0 sprites and lines (stars, motes, trails, rings, sparks, beams, the tether): vertex colour × tint,
//   optionally a soft round dot from the UVs and a twinkle phase in the vertex alpha;
// 1 the black hole's accretion disk (swirling bands, hotter inside, Doppler-bright on the near side);
// 2 the photon ring, halo and lensed arcs, on a camera-facing quad;
// 3 a planet's atmosphere rim (fresnel);
// 4 aurora curtains round a planet's poles.
// Ports of the web preview's art.js shaders. Colours come from SkateTheme via SkateArt.
Shader "Elsewhere/SkateFx"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Color2 ("Colour 2", Color) = (1, 1, 1, 1)
        _Color3 ("Colour 3", Color) = (1, 1, 1, 1)
        _Color4 ("Colour 4", Color) = (1, 1, 1, 1)
        _P0 ("Params", Vector) = (0, 0, 0, 0)
        _Intensity ("Intensity", Float) = 1
        _Kind ("Kind", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "SkateFx"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SkateNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Color2, _Color3, _Color4;
                float4 _P0;
                float _Intensity, _Kind, _Cull;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR;
                float3 posOS : TEXCOORD1; float3 posWS : TEXCOORD2; float3 normalWS : TEXCOORD3; float3 tanWS : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 p = i.positionOS.xyz;
                float t = _Time.y;
                if (_Kind > 3.5)
                {
                    float a = i.uv.x * 6.2831;
                    float w = sin(a * 5.0 + t * 0.35 + _P0.y) * 0.08 + sin(a * 11.0 - t * 0.5) * 0.04;
                    p.xz *= 1.0 + w;
                }
                o.posOS = p;
                o.posWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.uv = i.uv;
                o.color = i.color;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tanWS = TransformObjectToWorldDir(normalize(float3(-p.z, 0, p.x) + 1e-5));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float3 c = 0;
                if (_Kind < 0.5)
                {
                    c = i.color.rgb * _BaseColor.rgb;
                    if (_P0.x > 0.5) { float d = length(i.uv - 0.5); float a = smoothstep(0.5, 0.0, d); c *= a * a; }
                    if (_P0.y > 0.5) { float ph = i.color.a * 100.0; c *= (0.65 + 0.35 * sin(t * (1.5 + frac(ph) * 3.0) + ph)) * 1.4; }
                    else c *= i.color.a;
                }
                else if (_Kind < 1.5)
                {
                    float2 q = i.posOS.xz;
                    float r = length(q), a = atan2(q.y, q.x);
                    float x = (r - _P0.x) / (_P0.y - _P0.x);
                    float sw = a + _P0.z * t * (2.2 / (0.25 + x));
                    float n = SkFbm(float3(cos(sw) * 3.0, sin(sw) * 3.0, log(r) * 6.0));
                    float n2 = SkFbm(float3(cos(sw) * 9.0, sin(sw) * 9.0, r * 0.08));
                    float bands = 0.55 + 0.45 * sin(log(r) * 38.0 + n * 6.0);
                    float3 col = lerp(_BaseColor.rgb, _Color2.rgb, smoothstep(0.0, 0.35, x));
                    col = lerp(col, _Color3.rgb, smoothstep(0.3, 0.75, x));
                    col = lerp(col, _Color4.rgb, smoothstep(0.75, 1.0, x));
                    float inten = (1.0 - smoothstep(0.0, 1.0, x)) * 1.6 + 0.15;
                    inten *= 0.45 + 0.9 * n * bands + 0.3 * n2;
                    inten *= smoothstep(0.0, 0.04, x) * (1.0 - smoothstep(0.88, 1.0, x));
                    float3 v = normalize(GetCameraPositionWS() - i.posWS);
                    float dop = 1.0 + 0.65 * dot(normalize(i.tanWS), v);
                    c = col * inten * dop * dop;
                }
                else if (_Kind < 2.5)
                {
                    float2 p = i.uv - 0.5;
                    float r = length(p) / _P0.x, a = atan2(p.y, p.x);
                    float ring = exp(-pow((r - 1.55) / 0.07, 2.0)) * 1.6 + exp(-pow((r - 1.62) / 0.25, 2.0)) * 0.35;
                    float halo = exp(-max(0.0, r - 1.4) * 0.9) * 0.22 * smoothstep(1.0, 1.5, r);
                    float side = abs(dot(normalize(p + 1e-5), _P0.yz));
                    float n = SkFbm(float3(cos(a + t * 0.3) * 4.0, sin(a + t * 0.3) * 4.0, r * 2.0));
                    float arc = smoothstep(0.25, 0.95, side) * exp(-pow((r - 1.95) / 0.35, 2.0)) * (0.5 + n);
                    c = _BaseColor.rgb * ring + _Color2.rgb * halo + lerp(_Color4.rgb, _Color3.rgb, n) * arc;
                    c *= 1.0 - smoothstep(0.38, 0.5, length(p));
                }
                else if (_Kind < 3.5)
                {
                    float3 v = normalize(GetCameraPositionWS() - i.posWS);
                    float f = pow(1.0 - max(0.0, dot(normalize(i.normalWS), v)), 3.0);
                    c = _BaseColor.rgb * f * 0.9;
                }
                else
                {
                    float x = i.uv.x * 6.2831, y = i.uv.y;
                    float s = 0.5 + 0.5 * sin(x * 40.0 + sin(x * 7.0 + t * 0.6 + _P0.y) * 3.0 + t * 0.25);
                    s *= 0.55 + 0.45 * sin(x * 13.0 - t * 0.4 + _P0.y * 2.0);
                    float curtain = pow(s, 2.2);
                    float fade = smoothstep(0.0, 0.12, y) * pow(1.0 - y, 1.6);
                    float3 col = lerp(_BaseColor.rgb, _Color2.rgb, smoothstep(0.1, 0.55, y));
                    col = lerp(col, _Color3.rgb, smoothstep(0.5, 1.0, y));
                    float pulse = 0.75 + 0.25 * sin(t * 0.7 + _P0.y + x * 2.0);
                    c = col * curtain * fade * _P0.x * pulse * 0.9;
                }
                return half4(c * _Intensity, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
