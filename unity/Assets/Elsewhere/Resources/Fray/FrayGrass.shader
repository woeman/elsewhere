// Grass that follows the camera (preview/fray-ride/world.js buildGrass): a field of tapered blades in a 90 m
// square that wraps round the camera, standing on the heights in _FyH (r = height, g = how much grass,
// b = heather/accent), swaying, fading out at the edge, and parting round the horse.
// Each blade's offset, turn and size come in uv2 (x, z in the square, turn, size); its shape in the vertex.
Shader "Elsewhere/FrayGrass"
{
    Properties
    {
        _Base ("Base", Color) = (0.24, 0.33, 0.15, 1)
        _Tip ("Tip", Color) = (0.5, 0.54, 0.27, 1)
        _Accent ("Accent", Color) = (0.37, 0.27, 0.35, 1)
        _SunTint ("Sun tint", Color) = (0.5, 0.45, 0.4, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "FrayGrass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Base, _Tip, _Accent, _SunTint;
            CBUFFER_END
            TEXTURE2D(_FyH); SAMPLER(sampler_FyH);
            float _FySize, _FyGrassW, _FyTime;
            float3 _FyCam, _FyPlayer;

            struct Attributes { float4 positionOS : POSITION; float4 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float y : TEXCOORD0; float acc : TEXCOORD1; float fog : TEXCOORD2; float3 posWS : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float W = _FyGrassW;
                float4 off = i.uv2;
                float2 wp = _FyCam.xz + (fmod(fmod(off.xy - _FyCam.xz + W * 0.5, W) + W, W)) - W * 0.5;
                float2 uv = wp / _FySize + 0.5;
                float4 t = SAMPLE_TEXTURE2D_LOD(_FyH, sampler_FyH, uv, 0);
                float d = length(wp - _FyCam.xz);
                float fade = 1.0 - smoothstep(W * 0.32, W * 0.5, d);
                float hgt = off.w * t.g * fade * 0.6 * smoothstep(2.5, 6.0, d);
                float3 p = i.positionOS.xyz;
                float c = cos(off.z), s = sin(off.z);
                p = float3(p.x * c - p.z * s, p.y, p.x * s + p.z * c);
                p.y *= hgt; p.x *= 1.1; p.z *= 1.1;
                float py = i.positionOS.y;
                float sway = sin(_FyTime * 1.7 + wp.x * 0.15 + wp.y * 0.11) * 0.18 + sin(_FyTime * 3.1 + wp.x * 0.9) * 0.05;
                p.x += sway * py * py * hgt;
                float2 away = wp - _FyPlayer.xz; float pd = length(away);
                if (pd < 1.6) { p.xz += normalize(away + 0.001) * (1.6 - pd) * py * 0.8; p.y *= 0.6 + pd * 0.25; }
                float3 world = float3(wp.x, t.r - 0.05, wp.y) + p;
                o.y = py; o.acc = t.b; o.posWS = world;
                o.positionCS = TransformWorldToHClip(world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 col = lerp(_Base.rgb, _Tip.rgb, i.y);
                col = lerp(col, _Accent.rgb * 1.2, i.acc * 0.5 * i.y);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                col *= (0.6 + 0.5 * i.y) * (0.75 + 0.25 * L.shadowAttenuation);
                col += _SunTint.rgb * i.y * 0.12 * L.shadowAttenuation;
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
