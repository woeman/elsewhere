// Near cloud puffs: soft camera-facing cards. Each card's four corners share its centre; the vertex
// shader spreads them out along the camera's right and up. uv = corner (-0.5..0.5),
// uv2 = (size, spin, shade, fade distance or 0 for the default).
Shader "Elsewhere/WelkinPuff"
{
    Properties { _MainTex ("Puff", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+2" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "WelkinPuff"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WelkinCommon.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _WkFar;

            struct Attributes { float4 positionOS : POSITION; float2 corner : TEXCOORD0; float4 dat : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 scr : TEXCOORD1;
                float shade : TEXCOORD2; float alpha : TEXCOORD3; float3 w : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 centre = TransformObjectToWorld(i.positionOS.xyz);
                float3 w = wk_curve(centre);
                float s = i.dat.x, r = i.dat.y; float2 c = i.corner;
                float2 rc = float2(c.x * cos(r) - c.y * sin(r), c.x * sin(r) + c.y * cos(r));
                float d = distance(w, _WorldSpaceCameraPos);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                w += (right * c.x + up * c.y) * s;
                o.w = w; o.uv = rc + 0.5; o.scr = c; o.shade = i.dat.z;
                float far = i.dat.w > 0.0 ? i.dat.w : _WkFar;
                o.alpha = smoothstep(s * 0.3, s * 1.05, d) * (1.0 - smoothstep(far * 0.78, far * 0.97, length(centre.xz - _WorldSpaceCameraPos.xz))) * step(0.5, s);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 tx = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float a = tx.a * i.alpha;
                clip(a - 0.003);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, fwd = -UNITY_MATRIX_V[2].xyz;
                float2 q = i.scr * 2.0;
                float3 n = normalize(right * q.x + up * q.y - fwd * sqrt(max(0.0, 1.0 - dot(q, q))));
                float l = dot(n, _WkSun) * 0.5 + 0.5;
                float amt = saturate(i.shade * 0.75 + l * 0.4 - 0.15 + (tx.r - 0.55) * 0.7);
                float3 col = lerp(_WkCloudShade, _WkCloudLit, amt);
                float3 V = normalize(i.w - _WorldSpaceCameraPos);
                col += _WkSunCol * pow(max(dot(V, _WkSun), 0.0), 10.0) * (1.0 - tx.a) * 0.6 * i.shade;   // silver lining
                if (_WorldSpaceCameraPos.y > i.w.y) { col += wk_glory(V) * 0.8; col *= 1.0 - wk_dragonShadow(i.w) * 0.5; }
                return half4(wk_fog(col, distance(_WorldSpaceCameraPos, i.w)), min(a * 1.15, 1.0));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
