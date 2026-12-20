// See-through and glowing bits of the Fray, by _Kind:
//  0 particles: camera-facing soft dots (corner in uv -0.5..0.5, size in uv2.x, colour and alpha per vertex)
//  1 flat colour (times vertex colour), alpha from _Color.a: shock rings, lightning, the hearten pillar, the aim ring
//  2 the Hoofstone's veil: a swirl drawn from the quad's uv (0..1), meant for additive blend
//  3 water: a glossy sheet with the sky in it and a little alpha
//  4 mist banks: big soft camera-facing blobs (corner in uv, size in uv2.xy)
//  5 weather round the camera: rain and drizzle streaks, snow or dust (_WxMode 0 rain, 1 snow, 2 dust); seed in uv2.x
Shader "Elsewhere/FrayFx"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "FrayFx"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off Cull [_Cull] ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
                float4 _Color;
                float _Intensity, _Src, _Dst, _Cull, _ZTest;
            CBUFFER_END
            float _FyTime, _FyWxMode, _FyWxFall, _FyWxBox, _FyWxAmt;
            float3 _FyCam, _FyWxColor, _CwSkyTop, _CwSkyHor;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; float4 color : COLOR; float fog : TEXCOORD2; float3 posWS : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.uv = i.uv; o.data = i.uv2; o.color = i.color;
                float3 camR = UNITY_MATRIX_V[0].xyz, camU = UNITY_MATRIX_V[1].xyz;
                float3 w;
                if (_Kind == 0)
                {
                    float3 c = TransformObjectToWorld(i.positionOS.xyz);
                    w = c + (camR * i.uv.x + camU * i.uv.y) * i.uv2.x;
                }
                else if (_Kind == 4)
                {
                    float3 c = TransformObjectToWorld(i.positionOS.xyz);
                    w = c + camR * i.uv.x * i.uv2.x + float3(0, 1, 0) * i.uv.y * i.uv2.y;
                }
                else if (_Kind == 5)
                {
                    // seeds live in a box of _FyWxBox around the camera, 40 m tall; each falls and wraps
                    float seed = i.uv2.x, B = _FyWxBox;
                    float3 s = i.positionOS.xyz;
                    float drift = _FyWxMode == 2 ? 6.0 : 1.5;
                    float sx = s.x + _FyTime * drift, sz = s.z + (_FyWxMode == 1 ? sin(_FyTime * 0.5 + seed * 40.0) * 2.0 : 0.0);
                    float x = _FyCam.x + (fmod(fmod(sx - _FyCam.x, B) + B, B) - B * 0.5);
                    float z = _FyCam.z + (fmod(fmod(sz - _FyCam.z, B) + B, B) - B * 0.5);
                    float y = _FyCam.y + fmod(fmod(s.y - _FyTime * _FyWxFall, 40.0) + 40.0, 40.0) - 18.0 + (_FyWxMode == 2 ? -10.0 : 0.0);
                    float3 base = float3(x, y, z);
                    float on = step(seed, _FyWxAmt);
                    if (_FyWxMode == 0)
                    {
                        // a streak: uv.y 0 at the bottom, 1 at the top, uv.x across; length in uv2.y
                        float3 side = normalize(cross(float3(0, 1, 0), _FyCam - base + 0.001));
                        w = base + side * i.uv.x * 0.02 * on + float3(0.12, 1, 0.06) * i.uv.y * i.uv2.y * on;
                    }
                    else w = base + (camR * i.uv.x + camU * i.uv.y) * i.uv2.y * on;
                }
                else w = TransformObjectToWorld(i.positionOS.xyz);
                o.posWS = w;
                o.positionCS = TransformWorldToHClip(w);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Kind == 0)
                {
                    float d = length(i.uv) * 2.0; if (d > 1.0) discard;
                    float g = 1.0 - d; float a = g * (0.5 + 0.5 * g);
                    float3 col = i.color.rgb * _Intensity;
                    return half4(_Dst == 1 ? col : MixFog(col, i.fog), a * i.color.a);   // additive glows skip the fog
                }
                if (_Kind == 1) return half4(_Color.rgb * i.color.rgb * _Intensity, _Color.a * i.color.a);
                if (_Kind == 2)
                {
                    float2 c = i.uv - 0.5; float r = length(c * float2(1.0, 0.8)); float a = atan2(c.y, c.x);
                    float swirl = 0.5 + 0.5 * sin(a * 5.0 + r * 22.0 - _FyTime * 2.5);
                    float edge = smoothstep(0.5, 0.18, r); float core = smoothstep(0.25, 0.0, r);
                    float3 col = _Color.rgb * (0.6 + swirl * 0.8) + core;
                    return half4(col * edge * (0.35 + 0.4 * swirl) * _Intensity, 1);
                }
                if (_Kind == 3)
                {
                    float3 V = normalize(_WorldSpaceCameraPos - i.posWS);
                    float3 n = normalize(float3(sin(i.posWS.x * 0.3 + _FyTime * 0.9) * 0.03, 1, cos(i.posWS.z * 0.27 + _FyTime * 0.7) * 0.03));
                    Light L = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                    float3 R = reflect(-V, n);
                    float3 sky = lerp(_CwSkyHor, _CwSkyTop, pow(saturate(R.y), 0.55));
                    float fres = 0.04 + 0.96 * pow(1 - saturate(dot(n, V)), 5);
                    float spec = pow(saturate(dot(R, L.direction)), 220) * 3.0 * L.shadowAttenuation;
                    float3 col = lerp(_Color.rgb * (0.35 + 0.5 * L.shadowAttenuation), sky, fres) + L.color * spec;
                    return half4(MixFog(col, i.fog), lerp(_Color.a, 1, fres));
                }
                if (_Kind == 4)
                {
                    float d = length(i.uv) * 2.0; if (d > 1.0) discard;
                    float g = 1.0 - d;
                    return half4(MixFog(_Color.rgb, i.fog), g * g * 0.55 * _Color.a);
                }
                // weather
                if (_FyWxMode == 0) return half4(MixFog(_FyWxColor, i.fog), _Color.a);
                float d = length(i.uv) * 2.0; if (d > 1.0) discard;
                return half4(MixFog(_FyWxColor, i.fog), (1.0 - d) * _Color.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
