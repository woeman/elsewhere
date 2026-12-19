// GLSL shared by the sky, sea, land, clouds and planet. One atmosphere model drives all of them,
// so the sky gradient, the haze on the sea, the golden light on the clouds and the thin blue line
// on the planet's rim from orbit all come from the same physics (single Rayleigh + Mie scattering).

import { ART } from './art.js';

const f = (n) => n.toFixed(1);

export const ATMO = /* glsl */ `
uniform vec3 uSunDir;
uniform vec3 uPC;
uniform float uSunI;
uniform float uTime;
#define PR ${f(ART.planetRadius)}
#define PA ${f(ART.planetRadius + 16000)}
#define HR 3000.0
#define HM 900.0
const vec3 BR = vec3(5.8e-6, 13.5e-6, 33.1e-6) * 3.4;
const vec3 BM = vec3(2.1e-5) * 1.6;

vec2 rsph(vec3 ro, vec3 rd, float r) {
  float b = dot(ro, rd);
  float c = dot(ro, ro) - r * r;
  float h = b * b - c;
  if (h < 0.0) return vec2(-1.0);
  h = sqrt(h);
  return vec2(-b - h, -b + h);
}

// Optical depth (Rayleigh, Mie) from x toward the sun. Inside the planet's shadow: opaque.
vec2 sunOD(vec3 x) {
  vec2 hp = rsph(x, uSunDir, PR - 60.0);
  if (hp.x > 0.0) return vec2(1e6);
  float T = rsph(x, uSunDir, PA).y;
  vec2 od = vec2(0.0);
  for (int j = 0; j < 4; j++) {
    float u0 = float(j) / 4.0, u1 = float(j + 1) / 4.0, um = 0.5 * (u0 + u1);
    float t = T * um * um, dt = T * (u1 * u1 - u0 * u0);
    float h = max(length(x + uSunDir * t) - PR, 0.0);
    od += vec2(exp(-h / HR), exp(-h / HM)) * dt;
  }
  // Artistic: low air gets longer sunlight paths, so low suns glow warm while the zenith stays blue.
  return od * (1.0 + 2.2 * exp(-max(length(x) - PR, 0.0) / 1800.0));
}

vec3 sunTrans(vec3 x) {
  vec2 s = sunOD(x);
  return exp(-(BR * s.x + BM * 1.1 * s.y));
}

// Light scattered toward the eye (L) and what survives of the background (T) along a ray.
void atmo(vec3 ro, vec3 rd, float tMax, int N, out vec3 L, out vec3 T) {
  L = vec3(0.0); T = vec3(1.0);
  vec2 a = rsph(ro, rd, PA);
  if (a.y <= 0.0) return;
  float t0 = max(a.x, 0.0), t1 = min(a.y, tMax);
  vec2 p = rsph(ro, rd, PR - 60.0);
  if (p.x > 0.0) t1 = min(t1, p.x);
  if (t1 <= t0) return;
  float len = t1 - t0;
  vec3 sR = vec3(0.0), sM = vec3(0.0);
  vec2 od = vec2(0.0);
  for (int i = 0; i < 16; i++) {
    if (i >= N) break;
    float u0 = float(i) / float(N), u1 = float(i + 1) / float(N), um = 0.5 * (u0 + u1);
    float t = t0 + len * um * um, dt = len * (u1 * u1 - u0 * u0);
    vec3 x = ro + rd * t;
    float h = max(length(x) - PR, 0.0);
    vec2 d = vec2(exp(-h / HR), exp(-h / HM)) * dt;
    od += d;
    vec2 s = sunOD(x);
    vec3 att = exp(-(BR * (od.x + s.x) + BM * 1.1 * (od.y + s.y)));
    sR += d.x * att; sM += d.y * att;
  }
  float mu = dot(rd, uSunDir);
  float pR = 3.0 / (16.0 * PI) * (1.0 + mu * mu);
  float g = 0.8;
  float pM = 3.0 / (8.0 * PI) * ((1.0 - g * g) * (1.0 + mu * mu)) / ((2.0 + g * g) * pow(1.0 + g * g - 2.0 * g * mu, 1.5));
  // A little multiple-scattering fill so shadowed air is never pure black, plus faint night airglow.
  vec3 fill = vec3(0.18, 0.3, 0.6) * 1.2e-6 * od.x * smoothstep(-0.35, 0.2, dot(normalize(ro), uSunDir));
  L = uSunI * (sR * BR * pR + sM * BM * pM) + uSunI * fill + vec3(0.0004, 0.0007, 0.0012) * od.x * 0.0004;
  T = exp(-(BR * od.x + BM * 1.1 * od.y));
}

// Ambient light from the sky dome at a point with normal n.
vec3 skyAmbient(vec3 x, vec3 n) {
  vec3 up = normalize(x);
  float s = dot(up, uSunDir);
  float day = smoothstep(-0.25, 0.25, s);
  vec3 c = mix(vec3(0.004, 0.006, 0.014), vec3(0.11, 0.18, 0.32), day) * uSunI * 0.06;
  c += vec3(0.35, 0.18, 0.1) * uSunI * 0.01 * (1.0 - abs(s - 0.05) * 4.0) * step(-0.2, s);
  return c * (0.6 + 0.4 * dot(n, up));
}
`;

export const HASH = /* glsl */ `
float h13(vec3 p3) { p3 = fract(p3 * 0.1031); p3 += dot(p3, p3.zyx + 31.32); return fract((p3.x + p3.y) * p3.z); }
float h11(float p) { p = fract(p * 0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
float vn3(vec3 p) {
  vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
  return mix(mix(mix(h13(i), h13(i + vec3(1, 0, 0)), f.x), mix(h13(i + vec3(0, 1, 0)), h13(i + vec3(1, 1, 0)), f.x), f.y),
             mix(mix(h13(i + vec3(0, 0, 1)), h13(i + vec3(1, 0, 1)), f.x), mix(h13(i + vec3(0, 1, 1)), h13(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm3(vec3 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * vn3(p); p = p * 2.03 + 1.7; a *= 0.5; } return s; }
`;

export const CLOUDS = /* glsl */ `
uniform sampler2D uNoise;
uniform vec4 uCloudScale;
uniform vec4 uWind;
float cloudCov(vec2 xz) {
  float a = texture2D(uNoise, (xz + uWind.xy * uTime) * uCloudScale.x).r;
  float b = texture2D(uNoise, (xz + uWind.zw * uTime) * uCloudScale.y + vec2(0.37, 0.61)).r;
  return a * 0.72 + b * 0.38 - 0.05;
}
float slabDensity(float cov, float f) {
  float shape = 0.6 + 0.3 * pow(2.0 * f - 1.0, 2.0) + 0.06 * f;
  return cov - shape;
}
`;

// Vertex helper: the sea, clouds and ozone are discs that follow the ship and are bent onto the sphere.
export const BEND = /* glsl */ `
uniform float uShellR;
vec3 bend(vec3 p) {
  vec3 q = normalize(vec3(p.x, PR, p.z)) * uShellR;
  return q - vec3(0.0, PR, 0.0);
}
`;

export const LOGV = `#include <logdepthbuf_pars_vertex>`;
export const LOGF = `#include <logdepthbuf_pars_fragment>`;
