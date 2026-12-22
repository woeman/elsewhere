// The Fray's sky (preview/fray-ride/world.js buildSky): horizon to zenith, a sun glow, a soft cloud deck that
// thins toward the zenith and drifts, stars at dusk in the pass, and a lightning flash. Drawn on a big sphere
// that follows the camera, behind everything.
Shader "Elsewhere/FraySky"
{
    Properties
    {
        _Zen ("Zenith", Color) = (0.3, 0.4, 0.6, 1)
        _Hor ("Horizon", Color) = (0.86, 0.8, 0.7, 1)
        _Sun ("Sun", Color) = (1, 0.9, 0.7, 1)
        _SunDir ("Sun direction", Vector) = (0, 0.5, 0.8, 0)
        _Glow ("Sun glow", Float) = 0.8
        _Night ("Stars", Float) = 0
        _Flash ("Flash", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            Name "FraySky"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Zen, _Hor, _Sun, _SunDir;
                float _Glow, _Night, _Flash;
            CBUFFER_END
            float _FyTime;
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.dir = i.positionOS.xyz;
                float4 p = TransformObjectToHClip(i.positionOS.xyz);
                #if UNITY_REVERSED_Z
                    p.z = p.w * 1e-6;
                #else
                    p.z = p.w * (1 - 1e-6);
                #endif
                o.positionCS = p;
                return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y); }
            float Fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * N(p); p *= 2.03; a *= 0.5; } return s; }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir); float e = max(d.y, 0.0);
                float3 col = lerp(_Hor.rgb, _Zen.rgb, pow(e, 0.55));
                float sd = max(dot(d, normalize(_SunDir.xyz)), 0.0);
                col += _Sun.rgb * (pow(sd, 8.0) * 0.35 * _Glow + pow(sd, 400.0) * 3.0);
                float2 cp = d.xz / max(d.y, 0.08) * 1.6 + float2(_FyTime * 0.004, _FyTime * 0.002);
                float c = smoothstep(0.48, 0.85, Fbm(cp));
                float3 cloudCol = lerp(_Hor.rgb * 0.95, float3(1, 1, 1), 0.35) * (0.75 + 0.5 * pow(sd, 3.0));
                col = lerp(col, cloudCol, c * smoothstep(0.0, 0.18, d.y) * 0.75);
                if (_Night > 0.5) { float s = step(0.9985, H(floor(d.xz / max(d.y, 0.05) * 220.0))); col += s * smoothstep(0.15, 0.6, d.y) * 0.9; }
                col = lerp(col, _Hor.rgb * 0.85, smoothstep(0.02, -0.12, d.y));
                col += float3(0.75, 0.85, 1.0) * _Flash;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
