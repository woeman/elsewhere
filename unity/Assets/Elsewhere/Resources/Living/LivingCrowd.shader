// The creatures of the roaming worlds, a whole flock in one draw (Scripts/Living/LivingGroup.cs fills _Creatures).
// Wings beat, legs run, fish bend and jellyfish pulse in the vertex shader. Each vertex says how it moves:
// uv0.xyz the hinge, uv0.w the joint (0 still, 1 left wing, 2 right wing, 3 and 4 legs in pairs, 5 bell),
// uv1.x how much of the body's wave it takes (+ side to side, - up and down), uv1.y how many of the group have this part (0 all). Colour alpha is its own light.
Shader "Elsewhere/LivingCrowd"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Creature { float4 at; float4 turn; float4 move; };   // position and scale, quaternion, (phase, swing in radians, alarm, own)
            StructuredBuffer<Creature> _Creatures;
            float4 _LvSky, _LvGround;
            float _LvGain;

            float3 Spin(float3 p, float4 q) { return p + 2.0 * cross(q.xyz, cross(q.xyz, p) + q.w * p); }
            float3 RotX(float3 p, float a) { float c = cos(a), s = sin(a); return float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c); }
            float3 RotZ(float3 p, float a) { float c = cos(a), s = sin(a); return float3(p.x * c - p.y * s, p.x * s + p.y * c, p.z); }

            void Pose(inout float3 p, inout float3 n, float4 joint, float2 bends, uint id, Creature C)
            {
                float wave = bends.x, ph = C.move.x, swing = C.move.y, j = joint.w;
                if (j > 0.5 && j < 2.5)
                {
                    float a = (j < 1.5 ? -1.0 : 1.0) * (sin(ph) * swing + 0.08);
                    p = RotZ(p - joint.xyz, a) + joint.xyz; n = RotZ(n, a);
                }
                else if (j > 2.5 && j < 4.5)
                {
                    float a = (j < 3.5 ? 1.0 : -1.0) * sin(ph) * swing;
                    p = RotX(p - joint.xyz, a) + joint.xyz; n = RotX(n, a);
                }
                else if (j > 4.5) { float k = sin(ph); p.xz *= 1.0 + 0.16 * k; p.y *= 1.0 - 0.1 * k; }
                float tail = saturate(0.25 - p.z) + saturate(-p.y - 0.2), bend = sin(ph + p.z * 4.0 + p.y * 3.0) * 0.16 * abs(wave) * tail;
                if (wave > 0.0) p.x += bend; else p.y += bend;
                if (bends.y > 0.0 && id >= (uint)bends.y) p = 0;   // antlers are for the stags
            }
        ENDHLSL
        Pass
        {
            Name "LivingCrowd"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 joint : TEXCOORD0; float2 wave : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 n : TEXCOORD1; float4 col : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert(Attributes i, uint id : SV_InstanceID)
            {
                Creature C = _Creatures[id];
                float3 p = i.positionOS.xyz, n = i.normalOS;
                Pose(p, n, i.joint, i.wave, id, C);
                Varyings o;
                o.posWS = C.at.xyz + Spin(p * C.at.w, C.turn);
                o.n = Spin(n, C.turn);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.col = float4(i.color.rgb * (0.9 + 0.2 * C.move.w), i.color.a);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.n);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                float3 hemi = lerp(_LvGround.rgb, _LvSky.rgb, n.y * 0.5 + 0.5);
                float3 c = i.col.rgb * (hemi + L.color * saturate(dot(n, L.direction)) * L.shadowAttenuation) + i.col.rgb * i.col.a * 1.8;
                return half4(MixFog(c * _LvGain, i.fog), 1);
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 joint : TEXCOORD0; float2 wave : TEXCOORD1; };
            float4 vert(Attributes i, uint id : SV_InstanceID) : SV_POSITION
            {
                Creature C = _Creatures[id];
                float3 p = i.positionOS.xyz, n = i.normalOS;
                Pose(p, n, i.joint, i.wave, id, C);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(C.at.xyz + Spin(p * C.at.w, C.turn), Spin(n, C.turn), _LightDirection));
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
