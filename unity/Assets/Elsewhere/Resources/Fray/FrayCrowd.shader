// The Fray's soldiers, thousands at once (preview/fray-ride/crowd.js crowdMaterial). One draw per soldier
// kind: FrayCrowd fills _Soldiers each frame with where every soldier stands, which way he faces, how he
// has fallen, his stride and swing, and his host's colour. Legs swing and arms strike in the vertex shader
// from the part flags in uv2 (x: 0 still, 1 left leg, 2 right leg, 3 weapon arm, 4 shield arm; y: 1 takes the
// host's cloth colour). Lit like the rest of the Fray (sun with shadows, sky hemisphere, fog).
Shader "Elsewhere/FrayCrowd"
{
    Properties { _Hip ("Hip height", Float) = 0.9 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Soldier { float4 a; float4 b; float4 c; };   // a: pos.xyz, yaw  b: pitch, roll, phase, amp  c: atk, cloth rgb (linear)
            StructuredBuffer<Soldier> _Soldiers;
            float _Hip;
            float3 _CwHemiSky, _CwHemiGround;

            float3 RotX(float3 p, float a) { float c = cos(a), s = sin(a); return float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c); }
            float3 RotY(float3 p, float a) { float c = cos(a), s = sin(a); return float3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c); }
            float3 RotZ(float3 p, float a) { float c = cos(a), s = sin(a); return float3(p.x * c - p.y * s, p.x * s + p.y * c, p.z); }
            // three's 'YXZ' Euler (and Unity's Quaternion.Euler): roll, then pitch, then yaw
            float3 Orient(float3 p, Soldier S) { return RotY(RotX(RotZ(p, S.b.y), S.b.x), S.a.w); }

            float3 Animate(float3 p, float part, Soldier S)
            {
                float ph = S.b.z, amp = S.b.w, atk = S.c.x;
                if (part > 0.5 && part < 2.5)
                {
                    float sw = (part < 1.5 ? 1.0 : -1.0) * sin(ph) * 0.6 * amp;
                    float3 pv = float3(0, _Hip, 0);
                    p = RotX(p - pv, sw) + pv;
                }
                else if (part > 2.5 && part < 3.5)
                {
                    float3 pv = float3(0, _Hip + 0.55, 0);
                    p = RotX(p - pv, -atk * 1.1 + sin(ph) * 0.08 * amp) + pv;
                    p.z += atk * 0.35;
                }
                else if (part > 3.5)
                {
                    float3 pv = float3(0, _Hip + 0.5, 0);
                    p = RotX(p - pv, sin(ph) * 0.12 * amp - atk * 0.3) + pv;
                }
                p.y += abs(sin(ph)) * 0.06 * amp;
                return p;
            }
        ENDHLSL
        Pass
        {
            Name "FrayCrowd"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 n : TEXCOORD1; float3 col : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert(Attributes i, uint id : SV_InstanceID)
            {
                Soldier S = _Soldiers[id];
                Varyings o;
                float3 p = Animate(i.positionOS.xyz, i.uv2.x, S);
                o.posWS = S.a.xyz + Orient(p, S);
                o.n = Orient(i.normalOS, S);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.col = lerp(i.color.rgb, i.color.rgb * S.c.yzw, i.uv2.y);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.n);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                float nl = saturate(dot(n, L.direction));
                float3 hemi = lerp(_CwHemiGround, _CwHemiSky, n.y * 0.5 + 0.5);
                float3 c = i.col * (hemi + L.color * nl * L.shadowAttenuation);
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv2 : TEXCOORD1; };
            float4 vert(Attributes i, uint id : SV_InstanceID) : SV_POSITION
            {
                Soldier S = _Soldiers[id];
                float3 posWS = S.a.xyz + Orient(Animate(i.positionOS.xyz, i.uv2.x, S), S);
                float3 nWS = Orient(i.normalOS, S);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
