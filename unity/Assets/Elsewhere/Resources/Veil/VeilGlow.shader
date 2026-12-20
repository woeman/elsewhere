// Additive glows for the Veil: kind 0 the aurora's curtains (uv along and up the ring, night side only),
// kind 1 the engine flames (uv.y 0 at the tip), kind 2 the heat sheath, kind 3 soft round sprites
// (sea spray, cloud puffs) drawn as camera-facing quads from a centre and a corner in uv.
Shader "Elsewhere/VeilGlow"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _ColA ("Colour A", Color) = (1, 1, 1, 1)
        _ColB ("Colour B", Color) = (1, 1, 1, 1)
        _Power ("Power", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind, _Power, _Src, _Dst; float4 _ColA, _ColB;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float3 w : TEXCOORD3; float4 data : TEXCOORD4; float fade : TEXCOORD5; };
            V vert(A i)
            {
                V o;
                o.uv = i.uv; o.data = i.data; o.fade = 1;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                if (_Kind > 2.5 && _Kind < 4.5)
                {
                    // sprite: positionOS is the centre, uv the corner (-0.5..0.5), data.x the size
                    float3 right = UNITY_MATRIX_V[0].xyz, upv = UNITY_MATRIX_V[1].xyz;
                    w += (right * i.uv.x + upv * i.uv.y) * i.data.x;
                    o.uv = i.uv + 0.5;
                    float dist = length(w - _WorldSpaceCameraPos);
                    o.fade = _Kind < 3.5 ? smoothstep(4.0, 60.0, dist) * (1.0 - smoothstep(2000.0, 2600.0, dist)) : 1.0;
                }
                o.w = w;
                o.n = TransformObjectToWorldNormal(i.normalOS);
                o.v = normalize(_WorldSpaceCameraPos - w);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                if (_Kind < 0.5)
                {
                    float x = i.uv.x * 40.0;
                    float n = nz(float2(x * 0.05 + _VTime * 0.003, 0.2)).b;
                    float streak = nz(float2(x * 0.9 + n * 3.0 - _VTime * 0.02, 0.5)).b;
                    float curtain = pow(streak, 3.0) * 3.0 + 0.15;
                    float v = i.uv.y;
                    float shape = smoothstep(0.0, 0.08, v) * pow(1.0 - v, 1.8);
                    float night = smoothstep(0.05, -0.2, dot(normalize(i.w - _VPC), _VSunDir));
                    float3 col = lerp(_ColA.rgb, _ColB.rgb, smoothstep(0.3, 0.9, v));
                    return half4(col * curtain * shape * night * (0.6 + 0.4 * sin(_VTime * 0.7 + x * 0.3)) * 0.5, 1);
                }
                if (_Kind < 1.5)
                {
                    float v = 1.0 - i.uv.y;
                    float rim = abs(dot(normalize(i.n), normalize(i.v)));
                    float flick = 0.8 + 0.2 * sin(_VTime * 60.0 + v * 20.0) * sin(_VTime * 37.0);
                    float diamonds = 0.75 + 0.25 * sin(v * 38.0 - _VTime * 30.0);
                    float3 c = lerp(_ColB.rgb, _ColA.rgb, pow(v, 1.5)) * pow(rim, 1.2) * pow(max(v, 0), 0.9) * flick * diamonds;
                    return half4(c * _Power * 2.6, 1);
                }
                if (_Kind < 2.5)
                {
                    float f = pow(1.0 - abs(dot(normalize(i.n), normalize(i.v))), 2.5);
                    float front = smoothstep(0.2, 0.9, i.uv.y);
                    float wob = 0.7 + 0.3 * sin(i.uv.x * 40.0 + _VTime * 25.0) * sin(i.uv.y * 17.0 - _VTime * 13.0);
                    float3 c = lerp(float3(1.0, 0.35, 0.08), float3(1.0, 0.8, 0.55), front) * f * wob * _Power * 3.0;
                    return half4(c, 1);
                }
                if (_Kind > 4.5)
                {
                    // canopy glass: a dark mirror at a glance, see-through enough to show the pilot
                    float fr = pow(1.0 - abs(dot(normalize(i.n), normalize(i.v))), 3.0);
                    float3 up = normalize(i.w - _VPC);
                    float3 skyC = lerp(float3(0.02, 0.03, 0.05), float3(0.35, 0.5, 0.7), saturate(dot(reflect(-normalize(i.v), normalize(i.n)), up) * 0.5 + 0.5)) * smoothstep(-0.3, 0.3, dot(up, _VSunDir));
                    return half4(_ColA.rgb * 0.12 + skyC * (0.3 + fr), 0.42 + fr * 0.4);
                }
                if (_Kind > 3.5)
                {
                    float dd = length(i.uv - 0.5) * 2.0;
                    float aa = smoothstep(1.0, 0.0, dd) * i.data.y;
                    clip(aa - 0.01);
                    return half4(_ColA.rgb, aa);
                }
                // sprites: data.y alpha, data.z light (0 = ambient .. 1 = sun), data.w noise seed
                float2 c2 = i.uv - 0.5;
                float n2 = nz(i.uv * 0.6 + i.data.w).b;
                float r = length(c2) * 2.0 + (n2 - 0.5) * 0.7;
                float a = smoothstep(1.0, 0.25, r) * i.data.y * i.fade;
                clip(a - 0.004);
                float lit = clamp(0.5 + c2.y * 1.2 + (n2 - 0.5) * 0.6, 0.0, 1.0) * i.data.z;
                return half4(lerp(_ColB.rgb, _ColA.rgb, lit), a);
            }
            ENDHLSL
        }
    }
}
