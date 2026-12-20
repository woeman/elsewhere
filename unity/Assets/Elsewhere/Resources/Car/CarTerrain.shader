// The Braes' ground: one shader for the whole height field, ported from world.js's terrain material.
// Vertex colour carries the biome weights (r moor, g forest, b downs, a road verge); the season sets the
// palette (_T* globals, from CarTheme via CarArt) and the colour is worked out per pixel: grass patches,
// moor and heather, forest floor, rock on steep and high ground, chalk on the cliffs, sand at the shore,
// verges, wild flowers, and snow above the snow line in winter.
Shader "Elsewhere/CarTerrain"
{
    Properties { _Dummy ("Unused", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
            #include "CarCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dummy;
            CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "TerrainForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            float3 _TGrass, _TGrass2, _TMoor, _THeather, _TForest, _TRock, _TChalk, _TSand, _TVerge, _TFlowers;
            float _TFlowerAmt, _TSnowLine, _TSnowAmt;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 biome : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.biome = i.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float slope = 1.0 - n.y;
                float h = i.posWS.y;
                float2 p = i.posWS.xz;
                float4 B = i.biome;
                float patchN = CwVn(p * 0.012) * 0.65 + CwVn(p * 0.05) * 0.35;
                float3 col = lerp(_TGrass, _TGrass2, smoothstep(0.35, 0.75, patchN));
                float3 moor = lerp(_TMoor, _THeather, smoothstep(0.45, 0.7, CwVn(p * 0.03 + 7.0)));
                col = lerp(col, moor, B.x);
                col = lerp(col, _TForest, B.y * smoothstep(0.3, 0.6, CwVn(p * 0.02 + 3.0)));
                // high ground goes to moor and rock
                col = lerp(col, moor, smoothstep(130.0, 220.0, h + CwVn(p * 0.02) * 40.0) * 0.7);
                float rock = smoothstep(0.32, 0.55, slope + CwVn(p * 0.08) * 0.12) + smoothstep(230.0, 330.0, h + CwVn(p * 0.01) * 60.0) * smoothstep(0.08, 0.3, slope);
                float3 rockC = _TRock * (0.8 + 0.4 * CwVn(p * 0.2 + float2(0.0, h * 0.15)));
                col = lerp(col, rockC, saturate(rock));
                // chalk cliffs: white, with faint strata
                float chalk = B.z * smoothstep(0.35, 0.6, slope);
                float3 chalkC = _TChalk * (0.9 + 0.1 * sin(h * 1.7 + CwVn(p * 0.1) * 3.0));
                col = lerp(col, chalkC, chalk);
                // shore and sea bed
                col = lerp(_TSand, col, smoothstep(1.0, 4.0, h));
                col = lerp(col, _TSand * 0.7, step(h, -1.0) * 0.8);
                // verge beside roads
                col = lerp(col, _TVerge, B.w * 0.55 * (1.0 - smoothstep(0.2, 0.4, slope)));
                // wild flowers, gorse and heather: soft drifts of colour, never hard cells
                float fl = smoothstep(0.62, 0.82, CwVn(p * 0.045 + 11.0)) * smoothstep(0.45, 0.75, CwVn(p * 0.9)) * _TFlowerAmt;
                fl *= (1.0 - smoothstep(0.15, 0.3, slope)) * step(3.0, h) * (1.0 - B.y * 0.7);
                col = lerp(col, _TFlowers, saturate(fl) * 0.75);
                // hollows a little darker and lusher, crests a little paler
                col *= 0.9 + 0.2 * CwVn(p * 0.006 + 2.0);
                // snow settles on flat ground above the snow line
                float sn = _TSnowAmt * smoothstep(_TSnowLine - 35.0, _TSnowLine + 35.0, h + CwVn(p * 0.03) * 50.0);
                sn *= 1.0 - smoothstep(0.42, 0.62, slope + CwVn(p * 0.1) * 0.1);
                sn *= smoothstep(0.5, 2.5, h);
                col = lerp(col, _CwSnow * (0.92 + 0.08 * n.y), saturate(sn));
                float3 c = CwLight(i.posWS, n, col, lerp(0.05, 0.25, saturate(sn)), 0, 1) + CwExtraLights(i.posWS, n, col, 0.05, i.positionCS);
                return half4(CwFog(c * _CwExposure, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
