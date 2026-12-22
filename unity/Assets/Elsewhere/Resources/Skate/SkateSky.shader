// The skate planets' sky: near-black, a tilted Milky Way band with a warm core and dark dust lanes,
// and three faint nebulae. Drawn on a sphere that follows the camera, behind everything.
// Port of the web preview's art.js buildSky shader (same colours, from SkateTheme).
Shader "Elsewhere/SkateSky"
{
    Properties
    {
        _Base ("Base", Color) = (0, 0, 0, 1)
        _Hor ("Horizon glow", Color) = (0, 0, 0, 1)
        _A ("Band A", Color) = (1, 0, 1, 1)
        _B ("Band B", Color) = (1, 0, 1, 1)
        _Core ("Core", Color) = (1, 1, 1, 1)
        _N ("Band normal", Vector) = (0, 1, 0, 0)
        _CoreDir ("Core direction", Vector) = (1, 0, 0, 0)
        _W ("Band width", Float) = 0.2
        _Neb0 ("Nebula 0 dir", Vector) = (1, 0, 0, 0)
        _Neb1 ("Nebula 1 dir", Vector) = (0, 1, 0, 0)
        _Neb2 ("Nebula 2 dir", Vector) = (0, 0, 1, 0)
        _Nc0 ("Nebula 0", Color) = (0, 0, 0, 1)
        _Nc1 ("Nebula 1", Color) = (0, 0, 0, 1)
        _Nc2 ("Nebula 2", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            Name "SkateSky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SkateNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Base, _Hor, _A, _B, _Core, _Nc0, _Nc1, _Nc2;
                float4 _N, _CoreDir, _Neb0, _Neb1, _Neb2;
                float _W;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = _Base.rgb;
                float b = dot(d, _N.xyz);
                float band = exp(-b * b / (_W * _W));
                float n = SkFbm(d * 3.5 + float3(1.7, 0.2, 3.1));
                float n2 = SkFbm(d * 11.0 + 5.0);
                float dust = SkFbm(d * 7.0 + float3(9.0, 1.0, 2.0));
                float3 mw = lerp(_A.rgb, _B.rgb, 0.5 + 0.5 * sin(dot(d, float3(2.3, 1.1, 3.7)) * 2.0 + n * 3.0));
                float coreA = acos(clamp(dot(d, _CoreDir.xyz), -1.0, 1.0));
                float core = exp(-coreA * coreA / 0.18) * band;
                c += mw * band * (0.18 + 0.55 * n * n2) * 1.2;
                c += _Core.rgb * core * (0.35 + 0.6 * n2);
                c *= 1.0 - smoothstep(0.42, 0.68, dust) * band * 0.85;
                float e0 = max(0.0, dot(d, _Neb0.xyz)), e1 = max(0.0, dot(d, _Neb1.xyz)), e2 = max(0.0, dot(d, _Neb2.xyz));
                c += _Nc0.rgb * pow(e0, 9.0) * (0.5 + n) * 0.55 + _Nc1.rgb * pow(e1, 12.0) * (0.5 + n) * 0.5 + _Nc2.rgb * pow(e2, 10.0) * (0.5 + n2) * 0.5;
                c += _Hor.rgb * 0.25 * (1.0 - abs(b));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
