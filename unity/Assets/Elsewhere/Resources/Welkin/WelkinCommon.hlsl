// Shared by the Welkin's shaders: the cloud noise (the same maths as WelkinNoise.cs), fog, the
// planet's curve and the glory. All values arrive as globals set each frame by WelkinGame.
#ifndef WELKIN_COMMON
#define WELKIN_COMMON

float3 _WkSun;        // direction to the sun
float3 _WkSunCol;     // sun colour (linear, scaled by power)
float3 _WkFogCol;
float  _WkFogDensity;
float  _WkR;          // planet radius for the curve
float  _WkTime;
float  _WkAlt;
float3 _WkCloudLit, _WkCloudShade, _WkCloudUnder;
float3 _WkDragon;     // the dragon's position (its shadow and glory on the cloud tops)
float  _WkGlory;

float wk_h2(float2 p) { return frac(sin(p.x * 127.1 + p.y * 311.7) * 43758.5453); }
float wk_vnoise(float2 p)
{
    float2 i = floor(p), f = p - i; float2 u = f * f * (3.0 - 2.0 * f);
    float a = wk_h2(i), b = wk_h2(i + float2(1, 0)), c = wk_h2(i + float2(0, 1)), d = wk_h2(i + float2(1, 1));
    return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
}
float wk_fbm(float2 p)
{
    float s = 0.0, a = 0.5;
    [unroll] for (int i = 0; i < 4; i++) { s += a * wk_vnoise(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; }
    return s;
}
float wk_cover(float2 p)
{
    return smoothstep(0.30, 0.52, wk_fbm(p / 1700.0 + float2(3.3, -1.7))) * (0.35 + 0.65 * smoothstep(900.0, 3200.0, length(p)));
}
float3 wk_fog(float3 col, float d)
{
    float f = 1.0 - exp(-d * _WkFogDensity);
    return lerp(col, _WkFogCol, saturate(f));
}
// The world falls away with distance, as on a planet.
float3 wk_curve(float3 w)
{
    float2 d = w.xz - _WorldSpaceCameraPos.xz;
    w.y -= dot(d, d) / (2.0 * _WkR);
    return w;
}
// A small rainbow ring round the dragon's shadow, opposite the sun. V = camera to fragment.
float3 wk_glory(float3 V)
{
    float ang = acos(clamp(dot(V, -_WkSun), -1.0, 1.0));
    float3 rb = float3(smoothstep(0.045, 0.06, ang) * smoothstep(0.085, 0.07, ang),
                       smoothstep(0.035, 0.05, ang) * smoothstep(0.07, 0.055, ang),
                       smoothstep(0.025, 0.04, ang) * smoothstep(0.058, 0.045, ang));
    rb += smoothstep(0.1, 0.115, ang) * smoothstep(0.14, 0.125, ang) * float3(0.6, 0.4, 0.7);
    return rb * _WkGlory;
}
float wk_dragonShadow(float3 w)
{
    float t = (w.y - _WkDragon.y) / max(_WkSun.y, 0.05);
    float3 c = _WkDragon + _WkSun * t;
    float d = distance(w.xz, c.xz);
    float h = _WkDragon.y - w.y;
    return (1.0 - smoothstep(5.0, 11.0 + h * 0.02, d)) * smoothstep(400.0, 40.0, abs(h));
}
#endif
