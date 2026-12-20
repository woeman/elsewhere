// The Veil's shared atmosphere (preview/space-ascent/shaders.js). One model of single Rayleigh and Mie
// scattering drives the sky, the sea, the islands, the clouds and the planet from orbit, so the sky
// gradient, the haze on the sea, the gold on the clouds and the thin blue rim from orbit all agree.
// VeilGame sets the globals every frame. Numbers are the web's; the world is drawn mirrored like the
// other ports (Unity is left-handed), which changes nothing here.
#ifndef VEIL_COMMON_INCLUDED
#define VEIL_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float3 _VSunDir;
float3 _VPC;          // planet centre
float _VSunI;
float _VTime;
float _VPix;          // radians per pixel (star size)
float _VCamAlt;
float4 _VCloudScale;
float4 _VWind;
TEXTURE2D(_VNoise); SAMPLER(sampler_VNoise);

#define PR 30000.0
#define PA 46000.0
#define HR 3000.0
#define HM 900.0
static const float3 BR = float3(5.8e-6, 13.5e-6, 33.1e-6) * 3.4;
static const float3 BM = float3(2.1e-5, 2.1e-5, 2.1e-5) * 1.6;

float2 rsph(float3 ro, float3 rd, float r)
{
    float b = dot(ro, rd);
    float c = dot(ro, ro) - r * r;
    float h = b * b - c;
    if (h < 0.0) return float2(-1.0, -1.0);
    h = sqrt(h);
    return float2(-b - h, -b + h);
}

// Optical depth (Rayleigh, Mie) from x toward the sun. Inside the planet's shadow: opaque.
float2 sunOD(float3 x)
{
    float2 hp = rsph(x, _VSunDir, PR - 60.0);
    if (hp.x > 0.0) return float2(1e6, 1e6);
    float T = rsph(x, _VSunDir, PA).y;
    float2 od = 0;
    [unroll] for (int j = 0; j < 4; j++)
    {
        float u0 = j / 4.0, u1 = (j + 1) / 4.0, um = 0.5 * (u0 + u1);
        float t = T * um * um, dt = T * (u1 * u1 - u0 * u0);
        float h = max(length(x + _VSunDir * t) - PR, 0.0);
        od += float2(exp(-h / HR), exp(-h / HM)) * dt;
    }
    // Artistic: low air gets longer sunlight paths, so low suns glow warm while the zenith stays blue.
    return od * (1.0 + 2.2 * exp(-max(length(x) - PR, 0.0) / 1800.0));
}

float3 sunTrans(float3 x)
{
    float2 s = sunOD(x);
    return exp(-(BR * s.x + BM * 1.1 * s.y));
}

// Light scattered toward the eye (L) and what survives of the background (T) along a ray.
void atmo(float3 ro, float3 rd, float tMax, int N, out float3 L, out float3 T)
{
    L = 0; T = 1;
    float2 a = rsph(ro, rd, PA);
    if (a.y <= 0.0) return;
    float t0 = max(a.x, 0.0), t1 = min(a.y, tMax);
    float2 p = rsph(ro, rd, PR - 60.0);
    if (p.x > 0.0) t1 = min(t1, p.x);
    if (t1 <= t0) return;
    float len = t1 - t0;
    float3 sR = 0, sM = 0;
    float2 od = 0;
    [loop] for (int i = 0; i < 16; i++)
    {
        if (i >= N) break;
        float u0 = (float)i / N, u1 = (float)(i + 1) / N, um = 0.5 * (u0 + u1);
        float t = t0 + len * um * um, dt = len * (u1 * u1 - u0 * u0);
        float3 x = ro + rd * t;
        float h = max(length(x) - PR, 0.0);
        float2 d = float2(exp(-h / HR), exp(-h / HM)) * dt;
        od += d;
        float2 s = sunOD(x);
        float3 att = exp(-(BR * (od.x + s.x) + BM * 1.1 * (od.y + s.y)));
        sR += d.x * att; sM += d.y * att;
    }
    float mu = dot(rd, _VSunDir);
    float pR = 3.0 / (16.0 * PI) * (1.0 + mu * mu);
    float g = 0.8;
    float pM = 3.0 / (8.0 * PI) * ((1.0 - g * g) * (1.0 + mu * mu)) / ((2.0 + g * g) * pow(abs(1.0 + g * g - 2.0 * g * mu), 1.5));
    // A little multiple-scattering fill so shadowed air is never pure black, plus faint night airglow.
    float3 fill = float3(0.18, 0.3, 0.6) * 1.2e-6 * od.x * smoothstep(-0.35, 0.2, dot(normalize(ro), _VSunDir));
    L = _VSunI * (sR * BR * pR + sM * BM * pM) + _VSunI * fill + float3(0.0004, 0.0007, 0.0012) * od.x * 0.0004;
    T = exp(-(BR * od.x + BM * 1.1 * od.y));
}

// Ambient light from the sky dome at a point with normal n.
float3 skyAmbient(float3 x, float3 n)
{
    float3 up = normalize(x);
    float s = dot(up, _VSunDir);
    float day = smoothstep(-0.25, 0.25, s);
    float3 c = lerp(float3(0.004, 0.006, 0.014), float3(0.11, 0.18, 0.32), day) * _VSunI * 0.06;
    c += float3(0.35, 0.18, 0.1) * _VSunI * 0.01 * (1.0 - abs(s - 0.05) * 4.0) * step(-0.2, s);
    return c * (0.6 + 0.4 * dot(n, up));
}

// ---- hashes and value noise
float h13(float3 p3) { p3 = frac(p3 * 0.1031); p3 += dot(p3, p3.zyx + 31.32); return frac((p3.x + p3.y) * p3.z); }
float h11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }
float vn3(float3 p)
{
    float3 i = floor(p); float3 f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(h13(i), h13(i + float3(1, 0, 0)), f.x), lerp(h13(i + float3(0, 1, 0)), h13(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(h13(i + float3(0, 0, 1)), h13(i + float3(1, 0, 1)), f.x), lerp(h13(i + float3(0, 1, 1)), h13(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm3(float3 p) { float s = 0.0, a = 0.5; [unroll] for (int i = 0; i < 5; i++) { s += a * vn3(p); p = p * 2.03 + 1.7; a *= 0.5; } return s; }

// ---- the one noise texture (VeilNoise.cs): R cloud cover, G land masses, B detail, A city speckle
float4 nz(float2 uv) { return SAMPLE_TEXTURE2D(_VNoise, sampler_VNoise, uv); }
float4 nzLod(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_VNoise, sampler_VNoise, uv, 0); }

// ---- clouds (must match VeilNoise.CloudCov / SlabDensity on the CPU)
float cloudCov(float2 xz)
{
    float a = nz((xz + _VWind.xy * _VTime) * _VCloudScale.x).r;
    float b = nz((xz + _VWind.zw * _VTime) * _VCloudScale.y + float2(0.37, 0.61)).r;
    return a * 0.72 + b * 0.38 - 0.05;
}
float slabDensity(float cov, float f)
{
    float shape = 0.6 + 0.3 * pow(2.0 * f - 1.0, 2.0) + 0.06 * f;
    return cov - shape;
}

// ---- the sea, clouds and ozone are discs that follow the camera and bend onto the sphere
float3 bend(float3 p, float shellR)
{
    float3 q = normalize(float3(p.x, PR, p.z)) * shellR;
    return q - float3(0.0, PR, 0.0);
}

// Sky behind everything, for shaders that draw on a big sphere around the camera.
float4 FarPlane(float4 p)
{
#if UNITY_REVERSED_Z
    p.z = p.w * 1e-6;
#else
    p.z = p.w * (1 - 1e-6);
#endif
    return p;
}

#endif
