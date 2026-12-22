// See-through and glowing bits of the Braes, by _Kind:
//  0 the portal's swirl (on a disc, uv 0..1)       1 a cloud (camera-facing quad, soft procedural puffs)
//  2 weather: blossom, leaves or snow drifting round the camera (camera-facing quads; uv2.x = seed)
//  3 flat colour with alpha (surf at the cliff foot)  4 a soft glow sprite (lamps), meant for additive blend
// Corners of camera-facing quads come in uv (-0.5..0.5); size in uv2.yz.
Shader "Elsewhere/CarFx"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _ColorA ("Colour A", Color) = (0.48, 0.95, 1, 1)
        _ColorB ("Colour B", Color) = (0.69, 0.42, 1, 1)
        _ColorC ("Colour C", Color) = (0.04, 0.06, 0.19, 1)
        _Intensity ("Intensity", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "CarFx"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "CarCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
                float4 _Color, _ColorA, _ColorB, _ColorC;
                float _Intensity, _Src, _Dst, _Cull;
            CBUFFER_END
            float _WTime;
            float3 _WCam;
            float3 _WxColor, _WxColor2;
            float _WxFall, _WxSize, _WxAmt;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; float4 color : COLOR; float fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.uv = i.uv; o.data = i.uv2; o.color = i.color;
                float3 w;
                float3 camR = UNITY_MATRIX_V[0].xyz, camU = UNITY_MATRIX_V[1].xyz;
                if (_Kind == 1 || _Kind == 4)
                {
                    float3 c = TransformObjectToWorld(i.positionOS.xyz);
                    w = c + camR * i.uv.x * i.uv2.y + camU * i.uv.y * i.uv2.z;
                }
                else if (_Kind == 2)
                {
                    float seed = i.uv2.x;
                    float3 p = i.positionOS.xyz;
                    p.y = fmod(fmod(p.y - _WTime * _WxFall * (0.6 + seed), 40.0) + 40.0, 40.0);
                    p.x += sin(_WTime * (0.7 + seed) + seed * 20.0) * 1.5 * (2.0 - _WxFall);
                    p.z += cos(_WTime * (0.5 + seed) + seed * 13.0) * 1.2 * (2.0 - _WxFall);
                    float3 base = float3(_WCam.x + (fmod(fmod(p.x - _WCam.x + 45.0, 90.0) + 90.0, 90.0) - 45.0), _WCam.y - 12.0 + p.y, _WCam.z + (fmod(fmod(p.z - _WCam.z + 45.0, 90.0) + 90.0, 90.0) - 45.0));
                    float size = step(seed, _WxAmt) * _WxSize * 0.045;
                    w = base + (camR * i.uv.x + camU * i.uv.y) * size;
                }
                else w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Kind == 0)
                {
                    float2 p = i.uv * 2.0 - 1.0; float r = length(p); float a = atan2(p.y, p.x);
                    float s = sin(a * 5.0 + r * 14.0 - _WTime * 3.0) * 0.5 + 0.5; float s2 = sin(a * 3.0 - r * 9.0 + _WTime * 2.0) * 0.5 + 0.5;
                    float3 col = lerp(_ColorC.rgb, lerp(_ColorA.rgb, _ColorB.rgb, s2), smoothstep(0.0, 1.0, r) * (0.55 + 0.45 * s));
                    float alpha = smoothstep(1.0, 0.85, r);
                    return half4(col * 1.6 * _Intensity, alpha * 0.92);
                }
                if (_Kind == 1)
                {
                    float seed = i.data.x;
                    float2 p = i.uv * float2(2.0, 2.0);
                    float d = 0;
                    for (int k = 0; k < 6; k++)
                    {
                        float fk = k;
                        float2 c = float2(frac(sin(seed * 12.9 + fk * 7.1) * 43758.5) - 0.5, (frac(sin(seed * 78.2 + fk * 3.7) * 12345.6) - 0.5) * 0.4) * 1.3;
                        float rr = 0.28 + 0.25 * frac(sin(seed * 3.3 + fk * 1.9) * 9876.5);
                        d = max(d, saturate(1.0 - length(p - c) / rr));
                    }
                    d *= 0.75 + 0.25 * CwVn(i.uv * 6.0 + seed * 10.0);
                    float3 col = _Color.rgb * (0.85 + 0.15 * saturate(i.uv.y + 0.5));
                    return half4(col * _CwExposure, smoothstep(0.0, 0.8, d) * 0.9 * _Color.a);
                }
                if (_Kind == 2)
                {
                    float2 c = i.uv; if (dot(c, c) > 0.25) discard;
                    float3 col = lerp(_WxColor, _WxColor2, frac(i.data.x * 7.0));
                    return half4(MixFog(col * _CwExposure, i.fog), 0.9);
                }
                if (_Kind == 3) return half4(MixFog(_Color.rgb * i.color.rgb * _CwExposure, i.fog), _Color.a * i.color.a);
                float g = saturate(1.0 - length(i.uv) * 2.0);
                return half4(_Color.rgb * g * g * _Intensity, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
