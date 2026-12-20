// The skate planets' faceted ground, ramps, props and boards: lit by the black hole's light and the
// ambient sky, with a little self-light so the dark sides still read, and a glow per facet carried in
// the vertex colour's alpha (contour lines, bowl floors, Gyre ramps). No fog: it's space.
// Loaded from Resources, so builds always include it.
Shader "Elsewhere/SkateLit"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _EmissionColor ("Glow", Color) = (0, 0, 0, 0)
        _SelfLight ("Self light", Range(0, 1)) = 0.18
        _GlowGain ("Facet glow strength", Float) = 1.6
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "SkateForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _SelfLight;
                half _GlowGain;
                half _Cull;
            CBUFFER_END
            half _SkPulse;   // set by SkateGame: 0..1, a slow breath on the glow

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                n = IS_FRONT_VFACE(face, n, -n);
                Light sun = GetMainLight();
                half3 albedo = _BaseColor.rgb * i.color.rgb;
                half3 lit = SampleSH(n) + sun.color * saturate(dot(n, sun.direction));
                half glow = i.color.a * _GlowGain * (0.85 + 0.3 * _SkPulse);
                half3 c = albedo * (lit + _SelfLight + glow) + _EmissionColor.rgb;
                return half4(c, 1);
            }
            ENDHLSL
        }
        // Depth only, so bloom and other depth readers see the planets.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half4 _EmissionColor; half _SelfLight; half _GlowGain; half _Cull;
            CBUFFER_END
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
