// Shared lighting for the Braes (the car world): the season's sun with URP shadows, a hemisphere of sky
// and ground light, a cheap sky reflection for paint and glass, snow that settles on upward faces in
// winter, and Unity's linear fog. CarArt sets the _Cw* globals from the season every frame.
#ifndef CAR_COMMON_INCLUDED
#define CAR_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float3 _CwHemiSky;      // already times intensity
float3 _CwHemiGround;
float3 _CwSkyTop;
float3 _CwSkyHor;
float3 _CwSnow;
float _CwSnowCover;     // 0..1: how much snow lies on upward faces of things that take it
float _CwExposure;

float CwHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float CwVn(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(CwHash(i), CwHash(i + float2(1, 0)), f.x), lerp(CwHash(i + float2(0, 1)), CwHash(i + float2(1, 1)), f.x), f.y);
}

float3 CwHemi(float3 n) { return lerp(_CwHemiGround, _CwHemiSky, n.y * 0.5 + 0.5); }

float3 CwSkyAt(float3 d)
{
    float h = saturate(d.y);
    float3 c = lerp(_CwSkyHor, _CwSkyTop, pow(h, 0.55));
    return lerp(c, _CwHemiGround * 0.6, smoothstep(0.0, -0.3, d.y));
}

// Diffuse + specular. smooth 0..1, metal 0..1. Returns linear colour before fog.
float3 CwLight(float3 posWS, float3 n, float3 albedo, float smooth, float metal, float occl)
{
    float4 sc = TransformWorldToShadowCoord(posWS);
    Light L = GetMainLight(sc);
    float sh = L.shadowAttenuation;
    float3 V = normalize(_WorldSpaceCameraPos - posWS);
    float nl = saturate(dot(n, L.direction));
    float3 diff = albedo * (1 - metal * 0.85) * (CwHemi(n) * occl + L.color * nl * sh);
    float3 Hh = normalize(L.direction + V);
    float gloss = exp2(2 + smooth * 10);
    float3 specC = lerp(float3(0.04, 0.04, 0.04), albedo, metal);
    float spec = pow(saturate(dot(n, Hh)), gloss) * (gloss + 8) / 25.0;
    float fres = pow(1 - saturate(dot(n, V)), 5);
    float3 R = reflect(-V, n);
    float3 env = CwSkyAt(R) * lerp(specC, float3(1, 1, 1), fres * smooth) * smooth * smooth;
    return diff + L.color * specC * spec * nl * sh * smooth + env * occl;
}

float3 CwFog(float3 c, float fogCoord) { return MixFog(c, fogCoord); }

// Point and spot lights (the garage's bay lamps, headlamps at dusk, the portal's glow). Works with
// Forward and Forward+ (the light loop macros pick the right one). positionCS is the pixel's SV_POSITION.
float3 CwExtraLights(float3 posWS, float3 n, float3 albedo, float smooth, float4 positionCS)
{
    float3 sum = 0;
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = posWS;
    inputData.normalWS = n;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    float3 V = normalize(_WorldSpaceCameraPos - posWS);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, posWS, half4(1, 1, 1, 1));
        float att = l.distanceAttenuation * l.shadowAttenuation;
        float nl = saturate(dot(n, l.direction));
        float3 Hh = normalize(l.direction + V);
        float gloss = exp2(2 + smooth * 10);
        sum += l.color * att * nl * (albedo + pow(saturate(dot(n, Hh)), gloss) * (gloss + 8) / 25.0 * 0.04 * smooth);
    LIGHT_LOOP_END
#endif
    return sum;
}

#endif
