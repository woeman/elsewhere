// Soft round particles for spells, puffs and splashes: a round falloff drawn in the shader (no texture,
// no keywords), tinted by the particle's colour. Blend mode comes from _SrcBlend/_DstBlend:
// SrcAlpha + One for glowing sparks, SrcAlpha + OneMinusSrcAlpha for smoke and water.
// Loaded from Resources, so builds always include it.
Shader "Elsewhere/FxParticle"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Softness ("Edge softness", Range(0.05, 1)) = 0.6
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "FxParticle"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Softness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color * _BaseColor;
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv * 2.0 - 1.0);
                half a = saturate((1.0 - d) / max(_Softness, 0.01));
                a = a * a * (3.0 - 2.0 * a);
                return half4(i.color.rgb, i.color.a * a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
