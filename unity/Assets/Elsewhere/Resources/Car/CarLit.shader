// The Braes' everyday material: cars, cottages, the castle, trees, rocks, beasts, road and walls. Vertex
// colour times _BaseColor (times _MainTex if set), the season's light and shadows, fog, and optional:
//  - _TintVar: each instance a little lighter or darker (from a hash of where it stands), for trees
//  - _Leaf / _LeafCY: deciduous canopies shrink to their centre as the leaves fall (1 = full, 0 = bare)
//  - _SnowTake: how readily snow settles on its upward faces in winter
// GPU instancing on, so the trees and rocks draw in a few calls. Loaded from Resources.
Shader "Elsewhere/CarLit"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        _Smooth ("Smoothness", Range(0, 1)) = 0.2
        _Metal ("Metal", Range(0, 1)) = 0
        _EmissionColor ("Glow", Color) = (0, 0, 0, 0)
        _TintVar ("Per-instance tint", Range(0, 1)) = 0
        _Leaf ("Leaf (1 full, 0 bare)", Range(0, 1)) = 1
        _LeafCY ("Canopy centre height", Float) = 6
        _SnowTake ("Takes snow", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    HLSLINCLUDE
        #include "CarCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _MainTex_ST;
            float _Smooth, _Metal;
            float4 _EmissionColor;
            float _TintVar, _Leaf, _LeafCY, _SnowTake, _Cull;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

        float3 CwLeafShrink(float3 p)
        {
            return _Leaf < 0.999 ? lerp(float3(0, _LeafCY, 0), p, max(_Leaf, 0.001)) : p;
        }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "CarForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float tint : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 p = CwLeafShrink(i.positionOS.xyz);
                o.posWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.fog = ComputeFogFactor(o.positionCS.z);
                float3 org = TransformObjectToWorld(float3(0, 0, 0));
                o.tint = lerp(1.0, 0.82 + 0.3 * CwHash(org.xz * 0.137), _TintVar);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                n = IS_FRONT_VFACE(face, n, -n);
                float3 albedo = _BaseColor.rgb * i.color.rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * i.tint;
                float snow = _SnowTake * _CwSnowCover * smoothstep(0.35, 0.75, n.y + (CwVn(i.posWS.xz * 0.7) - 0.5) * 0.3);
                albedo = lerp(albedo, _CwSnow, saturate(snow));
                float3 c = CwLight(i.posWS, n, albedo, lerp(_Smooth, 0.3, snow), _Metal * (1 - snow), 1) + CwExtraLights(i.posWS, n, albedo, _Smooth, i.positionCS) + _EmissionColor.rgb;
                return half4(CwFog(c * _CwExposure, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 posWS = TransformObjectToWorld(CwLeafShrink(i.positionOS.xyz));
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - posWS);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, ld));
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
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(CwLeafShrink(i.positionOS.xyz)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
