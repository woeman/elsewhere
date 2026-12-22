// Value noise and fbm shared by the skate planets' sky and effects (Resources/Skate).
#ifndef SKATE_NOISE_INCLUDED
#define SKATE_NOISE_INCLUDED
float SkHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float SkNoise(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(SkHash(i + float3(0, 0, 0)), SkHash(i + float3(1, 0, 0)), f.x),
                     lerp(SkHash(i + float3(0, 1, 0)), SkHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(SkHash(i + float3(0, 0, 1)), SkHash(i + float3(1, 0, 1)), f.x),
                     lerp(SkHash(i + float3(0, 1, 1)), SkHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
float SkFbm(float3 p)
{
    float v = 0.0, a = 0.5;
    for (int k = 0; k < 4; k++) { v += a * SkNoise(p); p = p * 2.03 + 11.7; a *= 0.5; }
    return v;
}
#endif
