// The world: sky, planet, sea, islands, cloud deck, ozone layer, aurora, the ringed giant, and the
// quarters with the launch pad. Everything that hugs the planet near the ship (sea, clouds, ozone)
// is a disc that follows the ship and is bent onto the sphere in the vertex shader.
import * as THREE from 'three';
import { ART } from './art.js';
import { ATMO, HASH, CLOUDS, BEND, LOGV, LOGF } from './shaders.js';
import { noiseTex, sample, CLOUD, cloudCov, slabDensity } from './noise.js';

export const R = ART.planetRadius;
export const C = new THREE.Vector3(0, -R, 0); // planet centre

// Shared uniforms: every material points at these same objects, so one update moves the whole world.
export const U = {
  uSunDir: { value: new THREE.Vector3(0, 1, 0) },
  uPC: { value: C },
  uSunI: { value: 20 },
  uTime: { value: 0 },
  uNoise: { value: noiseTex },
  uCloudScale: { value: new THREE.Vector4(CLOUD.scaleA, CLOUD.scaleB, 0, 0) },
  uWind: { value: new THREE.Vector4(CLOUD.windA[0], CLOUD.windA[1], CLOUD.windB[0], CLOUD.windB[1]) },
  uPix: { value: 0.001 },
  uCamAlt: { value: 0 },
};

const f = (n) => n.toFixed(1);
const V3 = (a) => new THREE.Vector3(a[0], a[1], a[2]);
const glslV3 = (a) => `vec3(${a.map((x) => x.toFixed(4)).join(',')})`;

// ---------- Mapping between the flat island plans and the sphere ----------
export function toWorld(x, h, z, out = new THREE.Vector3()) {
  out.set(x, R, z).normalize().multiplyScalar(R + h);
  return out.add(C);
}
export function altitudeOf(p) { return p.distanceTo(C) - R; }
export function upAt(p, out = new THREE.Vector3()) { return out.copy(p).sub(C).normalize(); }

// ---------- Islands ----------
export const ISLANDS = [
  { x: 0, z: 0, r: 700, h: 120, seed: 0.1, home: true },
  { x: -2600, z: -3400, r: 950, h: 280, seed: 0.33 },
  { x: 4200, z: -1800, r: 420, h: 60, seed: 0.51 },
  { x: -5400, z: 2600, r: 1400, h: 460, seed: 0.72 },
  { x: 1700, z: 5600, r: 330, h: 170, seed: 0.91, stack: true },
  { x: 2500, z: 6400, r: 200, h: 120, seed: 0.13, stack: true },
  { x: 7800, z: 6200, r: 750, h: 95, seed: 0.27 },
  { x: -1200, z: 9600, r: 900, h: 380, seed: 0.64 },
  { x: -9800, z: -7000, r: 1200, h: 220, seed: 0.44 },
];
// The pad and the quarters sit on the home island's sunset shore; their height is set once the terrain exists.
export const PAD = { x: 140, z: 505, r: 15, h: 8 };
export const QUARTERS = { x: 78, z: 532 };

function islandShape(isl, x, z) {
  const dx = x - isl.x, dz = z - isl.z;
  const d = Math.hypot(dx, dz) / isl.r;
  if (d > 1.25) return -30;
  const n = sample(x / 2300 + isl.seed, z / 2300 + isl.seed * 3, 2);
  const n2 = sample(x / 600 + isl.seed * 7, z / 600, 2);
  const edge = d + (n - 0.5) * 0.55;
  let hgt;
  if (isl.stack) {
    hgt = isl.h * (1 - THREE.MathUtils.smoothstep(edge, 0.55, 0.75)) * (0.85 + n2 * 0.3);
  } else {
    const dome = Math.pow(Math.max(0, 1 - edge), 1.6);
    const ridge = Math.pow(Math.max(0, 1 - Math.abs(n2 - 0.5) * 3), 2) * 0.25;
    hgt = isl.h * (dome * (0.75 + n * 0.5) + ridge * dome);
    // Cliffs: a step up from the beach.
    hgt += THREE.MathUtils.smoothstep(edge, 0.98, 0.82) * isl.h * 0.08;
  }
  return hgt - 14 * THREE.MathUtils.smoothstep(edge, 0.85, 1.2);
}

function naturalHeight(x, z) {
  let h = -30;
  for (const isl of ISLANDS) h = Math.max(h, islandShape(isl, x, z));
  return h;
}
PAD.h = Math.max(4, naturalHeight(PAD.x, PAD.z) + 0.5);

export function groundHeight(x, z) {
  let h = -30;
  for (const isl of ISLANDS) {
    if (Math.abs(x - isl.x) > isl.r * 1.3 || Math.abs(z - isl.z) > isl.r * 1.3) continue;
    h = Math.max(h, islandShape(isl, x, z));
  }
  // Flatten the launch pad and the quarters' yard.
  const dp = Math.hypot(x - PAD.x, z - PAD.z);
  if (dp < PAD.r * 2.2) h = THREE.MathUtils.lerp(PAD.h, h, THREE.MathUtils.smoothstep(dp, PAD.r * 1.05, PAD.r * 2.2));
  const dq = Math.hypot(x - QUARTERS.x, z - QUARTERS.z);
  if (dq < 34) h = THREE.MathUtils.lerp(PAD.h + 2, h, THREE.MathUtils.smoothstep(dq, 16, 34));
  return h;
}

// Flat-plan coordinates of a world point (valid on the near side of the planet).
export function planOf(p) {
  const rx = p.x - C.x, ry = p.y - C.y, rz = p.z - C.z;
  if (ry < R * 0.5) return null;
  return { x: (rx / ry) * R, z: (rz / ry) * R };
}

// ---------- Materials ----------
function mat(opts) {
  return new THREE.ShaderMaterial({ uniforms: U, ...opts });
}

const terrainMat = mat({
  vertexShader: `#include <common>\n${LOGV}\n${ATMO}
    attribute vec3 color;
    varying vec3 vCol; varying vec3 vN; varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS;
    void main(){
      vec4 w = modelMatrix * vec4(position,1.0);
      vW = w.xyz; vN = normalize(mat3(modelMatrix) * normal); vCol = color;
      vec3 ro = cameraPosition - uPC; vec3 d = w.xyz - cameraPosition;
      atmo(ro, normalize(d), length(d), 6, vL, vT);
      vS = sunTrans(w.xyz - uPC);
      gl_Position = projectionMatrix * viewMatrix * w;
      #include <logdepthbuf_vertex>
    }`,
  fragmentShader: `#include <common>\n${LOGF}\n${ATMO}
    varying vec3 vCol; varying vec3 vN; varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS;
    void main(){
      #include <logdepthbuf_fragment>
      vec3 n = normalize(vN);
      float nl = max(dot(n, uSunDir), 0.0);
      vec3 c = vCol * (vS * uSunI * nl / PI + skyAmbient(vW - uPC, n));
      gl_FragColor = vec4(c * vT + vL, 1.0);
    }`,
});

function buildIsland(isl) {
  const size = isl.r * 2.6, seg = isl.home ? 220 : 140;
  const g = new THREE.PlaneGeometry(size, size, seg, seg);
  g.rotateX(-Math.PI / 2);
  const pos = g.attributes.position, cols = new Float32Array(pos.count * 3);
  const L = ART.land, tmp = new THREE.Vector3(), origin = toWorld(isl.x, 0, isl.z);
  const hs = new Float32Array(pos.count);
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i) + isl.x, z = pos.getZ(i) + isl.z;
    hs[i] = groundHeight(x, z);
  }
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i) + isl.x, z = pos.getZ(i) + isl.z, h = hs[i];
    toWorld(x, h, z, tmp).sub(origin);
    pos.setXYZ(i, tmp.x, tmp.y, tmp.z);
    // Colour by height and slope.
    const ix = i % (seg + 1), iz = Math.floor(i / (seg + 1));
    const hx = hs[Math.min(i + 1, pos.count - 1)] - hs[Math.max(i - 1, 0)];
    const hz = hs[Math.min(i + seg + 1, pos.count - 1)] - hs[Math.max(i - seg - 1, 0)];
    const slope = Math.hypot(hx, hz) / (2 * size / seg);
    const n = sample(x / 180, z / 180, 2);
    let c;
    if (h < 3.5) c = L.sand.map((v) => v * (h < 0.8 ? 0.55 : 1));
    else c = L.grass.map((v, k) => v * (0.75 + n * 0.5) + (k === 0 ? 0.03 : 0) * n);
    const rock = THREE.MathUtils.smoothstep(slope, 0.55, 1.1);
    c = c.map((v, k) => v + (L.rock[k] * (0.8 + n * 0.4) - v) * rock);
    if (h > 340) c = c.map((v, k) => v + (L.snow[k] - v) * THREE.MathUtils.smoothstep(h, 340, 420) * (1 - rock * 0.6));
    if (h < -2) c = c.map((v) => v * 0.6);
    cols[i * 3] = c[0]; cols[i * 3 + 1] = c[1]; cols[i * 3 + 2] = c[2];
  }
  g.setAttribute('color', new THREE.BufferAttribute(cols, 3));
  g.computeVertexNormals();
  const m = new THREE.Mesh(g, terrainMat);
  m.position.copy(origin);
  m.frustumCulled = false;
  return m;
}

// ---------- Sky ----------
function nebulaGLSL() {
  return ART.nebulas.map((n, i) => `
    { vec3 nd = normalize(${glslV3(n.dir)}); float a = acos(clamp(dot(d, nd), -1.0, 1.0)) / ${n.size.toFixed(3)};
      float m = exp(-a * a * 1.6);
      if (m > 0.002) {
        float w = fbm3(d * 5.0 + ${i * 7}.0);
        float s = fbm3(d * 3.2 + w * 1.6 + ${i * 3}.0);
        float fil = pow(max(0.0, 1.0 - abs(fbm3(d * 9.0 + w * 2.0) - 0.5) * 5.0), 3.0);
        vec3 nc = ${glslV3(n.col)};
        col += nc * m * (smoothstep(0.42, 0.8, s + m * 0.25) * 0.09 + fil * 0.05 * m);
        col += mix(nc, vec3(1.0), 0.5) * m * m * smoothstep(0.62, 0.9, s) * 0.06;
        col *= 1.0 - m * smoothstep(0.55, 0.75, fbm3(d * 14.0 + ${i}.0)) * 0.6; // dark dust
      }
    }`).join('\n');
}

const skyMat = mat({
  side: THREE.BackSide, depthWrite: false, depthTest: false,
  vertexShader: `#include <common>\n${LOGV}
    varying vec3 vW;
    void main(){ vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz;
      gl_Position = projectionMatrix * viewMatrix * w; gl_Position.z = gl_Position.w * 0.99999;
      #include <logdepthbuf_vertex>
    }`,
  fragmentShader: `#include <common>\n${LOGF}\n${ATMO}\n${HASH}
    uniform float uPix;
    varying vec3 vW;
    vec3 stars(vec3 d, float sc, float thr, float gain) {
      vec3 p = d * sc; vec3 i = floor(p); vec3 f = fract(p) - 0.5;
      float h = h13(i);
      if (h < thr) return vec3(0.0);
      vec3 o = vec3(h13(i + 7.1), h13(i + 3.3), h13(i + 1.7)) - 0.5;
      float dist = length(f - o * 0.8) / sc;
      float b = pow(h13(i + 11.0), 10.0) * 7.0 + 0.12;
      vec3 c = mix(vec3(1.0, 0.7, 0.5), vec3(0.6, 0.78, 1.0), h13(i + 5.0));
      float tw = 1.0 + 0.5 * sin(uTime * (3.0 + h * 9.0) + h * 40.0) * (1.0 - smoothstep(4000.0, 15000.0, length(cameraPosition - uPC) - PR));
      return c * b * gain * tw * exp(-pow(dist / uPix, 2.0) * 1.4);
    }
    vec3 space(vec3 d) {
      vec3 col = vec3(0.0);
      // Milky Way band.
      vec3 gn = normalize(vec3(0.3, 0.45, -0.84));
      float g = dot(d, gn);
      float band = exp(-g * g * 14.0);
      float core = pow(max(0.0, dot(d, normalize(vec3(0.85, 0.1, 0.5)))), 3.0);
      float mw = fbm3(d * 4.0) * 0.75 + fbm3(d * 11.0) * 0.35;
      float dust = smoothstep(0.45, 0.75, fbm3(d * 7.0 + 3.0)) * exp(-g * g * 60.0);
      col += band * (0.012 + 0.06 * core) * mw * mix(vec3(0.55, 0.62, 0.9), vec3(1.0, 0.82, 0.6), core) * (1.0 - dust * 0.85);
      ${nebulaGLSL()}
      col += stars(d, 220.0, 0.962 - band * 0.05, 0.8);
      col += stars(d, 520.0, 0.985 - band * 0.05, 0.5);
      col += stars(d, 80.0, 0.975, 1.6);
      // Shooting stars.
      for (int k = 0; k < 3; k++) {
        float tt = uTime / 5.5 + float(k) * 0.37; float id = floor(tt) + float(k) * 17.0; float ph = fract(tt);
        if (h11(id * 1.37) > 0.55 || ph > 0.12) continue;
        vec3 a = normalize(vec3(h11(id * 3.1) - 0.5, h11(id * 1.7) - 0.3, h11(id * 5.3) - 0.5));
        vec3 b = normalize(cross(a, vec3(h11(id * 2.3) - 0.5, 1.0, 0.2)));
        float s = ph / 0.12;
        vec3 p1 = normalize(a + b * s * 0.35), p0 = normalize(a + b * max(s - 0.25, 0.0) * 0.35);
        vec3 ab = p1 - p0; float tq = clamp(dot(d - p0, ab) / dot(ab, ab), 0.0, 1.0);
        float dd = length(d - (p0 + ab * tq));
        col += vec3(0.8, 0.9, 1.0) * exp(-pow(dd / (uPix * 1.2), 2.0)) * tq * (1.0 - s) * 5.0;
      }
      return col;
    }
    void main(){
      #include <logdepthbuf_fragment>
      vec3 rd = normalize(vW - cameraPosition);
      vec3 ro = cameraPosition - uPC;
      vec3 L, T; atmo(ro, rd, 1e12, 12, L, T);
      vec2 hp = rsph(ro, rd, PR - 60.0);
      float open = hp.x > 0.0 ? 0.0 : 1.0;
      float mu = dot(rd, uSunDir);
      vec3 col = L;
      col += T * open * uSunI * vec3(1.0, 0.96, 0.9) * (smoothstep(0.99988, 0.99993, mu) * 14.0 + pow(max(mu, 0.0), 900.0) * 0.25);
      float lum = dot(L, vec3(0.3, 0.55, 0.15));
      if (open > 0.0 && lum < 0.06) col += T * space(rd) / (1.0 + lum * 260.0);
      gl_FragColor = vec4(col, 1.0);
    }`,
});

export function makeSky() {
  const m = new THREE.Mesh(new THREE.SphereGeometry(1e7, 64, 32), skyMat);
  m.frustumCulled = false; m.renderOrder = -100;
  return m;
}

// ---------- Planet (seen from altitude; also the far sea beyond the near disc) ----------
const planetMat = mat({
  vertexShader: `#include <common>\n${LOGV}\n${ATMO}
    varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS;
    void main(){
      vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz;
      vec3 ro = cameraPosition - uPC; vec3 d = w.xyz - cameraPosition;
      atmo(ro, normalize(d), length(d), 8, vL, vT);
      vS = sunTrans(normalize(w.xyz - uPC) * (PR + 20.0));
      gl_Position = projectionMatrix * viewMatrix * w;
      #include <logdepthbuf_vertex>
    }`,
  fragmentShader: `#include <common>\n${LOGF}\n${ATMO}\n${HASH}\n${CLOUDS}
    varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS;
    float tri(vec3 P, vec3 w, float sc, int ch) {
      vec4 a = texture2D(uNoise, P.xz * sc), b = texture2D(uNoise, P.zy * sc + 0.3), c = texture2D(uNoise, P.xy * sc + 0.7);
      return ch == 1 ? a.g * w.y + b.g * w.x + c.g * w.z : (ch == 2 ? a.b * w.y + b.b * w.x + c.b * w.z : a.a * w.y + b.a * w.x + c.a * w.z);
    }
    float triCloud(vec3 P, vec3 w) { return cloudCov(P.xz) * w.y + cloudCov(P.zy + 900.0) * w.x + cloudCov(P.xy + 1700.0) * w.z; }
    float storm(vec3 N, vec3 S, float id, out float eye) {
      vec3 t1 = normalize(cross(S, vec3(0.0, 1.0, 0.13))); vec3 t2 = cross(S, t1);
      vec2 q = vec2(dot(N, t1), dot(N, t2)); float r = length(q);
      eye = 0.0;
      if (dot(N, S) < 0.8) return 0.0;
      float th = atan(q.y, q.x) + log(r + 0.002) * 3.2 - uTime * 0.05;
      float arms = 0.5 + 0.5 * sin(th * 2.0 + texture2D(uNoise, q * 3.0 + id).b * 4.0);
      eye = smoothstep(0.02, 0.008, r);
      return smoothstep(0.34, 0.03, r) * (0.35 + 0.75 * arms) * (1.0 - eye);
    }
    void main(){
      #include <logdepthbuf_fragment>
      vec3 N = normalize(vW - uPC);
      vec3 P = uPC + N * PR;
      vec3 w = pow(abs(N), vec3(6.0)); w /= w.x + w.y + w.z;
      vec3 V = normalize(cameraPosition - vW);
      float nl = dot(N, uSunDir);
      float landV = tri(P, w, 1.0 / 90000.0, 1);
      float det = tri(P, w, 1.0 / 9000.0, 2);
      float land = smoothstep(0.7, 0.72, landV + (det - 0.5) * 0.12);
      vec3 sea = mix(${glslV3(ART.sea.deep)}, ${glslV3(ART.sea.shallow)}, smoothstep(0.55, 0.7, landV) * 0.8);
      vec3 grd = mix(${glslV3(ART.land.sand)}, ${glslV3(ART.land.grass)}, smoothstep(0.72, 0.76, landV));
      grd = mix(grd, ${glslV3(ART.land.rock)}, smoothstep(0.55, 0.8, det) * smoothstep(0.78, 0.85, landV));
      vec3 alb = mix(sea, grd * (0.8 + det * 0.4), land);
      vec3 E = vS * uSunI * max(nl, 0.0);
      vec3 col = alb * (E / PI + skyAmbient(N * PR, N) * 0.6);
      // Sun glint on the open sea.
      vec3 H = normalize(uSunDir + V);
      float fres = 0.02 + 0.98 * pow(1.0 - max(dot(N, V), 0.0), 5.0);
      col += (1.0 - land) * vS * uSunI * (pow(max(dot(N, H), 0.0), 220.0) * 1.2 + pow(max(dot(N, H), 0.0), 18.0) * 0.02) * fres * 6.0 * step(0.0, nl);
      // Clouds and storms.
      float cov = triCloud(P, w);
      float cl = smoothstep(0.6, 0.82, cov) * 0.92;
      float e1, e2;
      float s1 = storm(N, normalize(vec3(0.62, 0.55, -0.56)), 0.3, e1);
      float s2 = storm(N, normalize(vec3(-0.35, -0.2, 0.92)), 0.7, e2);
      float st = max(s1, s2);
      cl = max(cl, st);
      cl *= 1.0 - max(e1, e2);
      // City lights on the night side.
      float night = smoothstep(0.04, -0.16, nl);
      float spk = tri(P, w, 1.0 / 2200.0, 3);
      vec3 cityC = ${glslV3(ART.cityLights)};
      vec3 lights = cityC * spk * land * smoothstep(0.73, 0.8, landV) * night * 2.2;
      lights += cityC * 0.25 * land * night * smoothstep(0.75, 0.9, landV) * det;
      col += lights * (1.0 - cl * 0.85);
      vec3 cE = E * (0.75 + 0.25 * det);
      vec3 cloudC = vec3(0.95) * (cE / PI * 1.15 + skyAmbient(N * PR, N) * 0.8);
      // Lightning inside the storms, at night.
      float flash = step(0.93, h11(floor(uTime * 7.0) + (s1 > s2 ? 3.0 : 8.0))) * st * night;
      cloudC += vec3(0.6, 0.7, 1.0) * flash * 1.5 * smoothstep(0.4, 0.9, texture2D(uNoise, N.xz * 40.0 + uTime).b);
      col = mix(col, cloudC, cl);
      gl_FragColor = vec4(col * vT + vL, 1.0);
    }`,
});

export function makePlanet() {
  const m = new THREE.Mesh(new THREE.SphereGeometry(R - 6, 384, 192), planetMat);
  m.position.copy(C);
  m.frustumCulled = false;
  return m;
}

// ---------- Discs that follow the ship ----------
function discGeometry(radius, rings, segs) {
  const pos = [], idx = [];
  pos.push(0, 0, 0);
  for (let i = 1; i <= rings; i++) {
    const r = radius * Math.pow(i / rings, 2.2);
    for (let j = 0; j < segs; j++) {
      const a = (j / segs) * Math.PI * 2;
      pos.push(Math.cos(a) * r, 0, Math.sin(a) * r);
    }
  }
  for (let j = 0; j < segs; j++) idx.push(0, 1 + ((j + 1) % segs), 1 + j);
  for (let i = 1; i < rings; i++) {
    const a0 = 1 + (i - 1) * segs, a1 = 1 + i * segs;
    for (let j = 0; j < segs; j++) {
      const j1 = (j + 1) % segs;
      idx.push(a0 + j, a0 + j1, a1 + j, a0 + j1, a1 + j1, a1 + j);
    }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setIndex(idx);
  return g;
}

export const SEA_R = 32000;
const seaU = { uEnv: { value: null }, uShellR: { value: R } };
const seaMat = mat({
  uniforms: Object.assign({}, U, seaU),
  transparent: true,
  vertexShader: `#include <common>\n${LOGV}\n${ATMO}\n${BEND}
    varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vR;
    void main(){
      vec3 p = bend(position);
      vec4 w = modelMatrix * vec4(p, 1.0); vW = w.xyz;
      vR = length(position.xz) / ${SEA_R.toFixed(1)};
      vec3 ro = cameraPosition - uPC; vec3 d = w.xyz - cameraPosition;
      atmo(ro, normalize(d), length(d), 6, vL, vT);
      vS = sunTrans(w.xyz - uPC);
      gl_Position = projectionMatrix * viewMatrix * w;
      #include <logdepthbuf_vertex>
    }`,
  fragmentShader: `#include <common>\n${LOGF}\n${ATMO}
    uniform samplerCube uEnv; uniform float uCamAlt; uniform sampler2D uNoise;
    varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vR;
    float wv(vec2 p) { return texture2D(uNoise, p).b; }
    void main(){
      #include <logdepthbuf_fragment>
      vec3 up = normalize(vW - uPC);
      vec3 t1 = normalize(cross(up, vec3(0.0, 0.0, 1.0))); vec3 t2 = cross(t1, up);
      vec2 xz = vW.xz;
      float dist = length(cameraPosition - vW);
      float k = 1.0 / (1.0 + dist / 900.0);
      vec2 g = vec2(0.0);
      // Four octaves of drifting swell, finite-differenced into a normal.
      vec2 sc[4]; sc[0] = vec2(1.0/420.0, 0.9); sc[1] = vec2(1.0/150.0, 0.55); sc[2] = vec2(1.0/47.0, 0.35); sc[3] = vec2(1.0/13.0, 0.2);
      vec2 dr[4]; dr[0] = vec2(0.011, 0.004); dr[1] = vec2(-0.016, 0.01); dr[2] = vec2(0.03, -0.022); dr[3] = vec2(-0.05, -0.04);
      for (int i = 0; i < 4; i++) {
        vec2 q = xz * sc[i].x + dr[i] * uTime;
        float e = 1.0 / 512.0;
        float h0 = wv(q), hx = wv(q + vec2(e, 0.0)), hz = wv(q + vec2(0.0, e));
        float amp = sc[i].y * (i >= 2 ? k : 1.0);
        g += vec2(hx - h0, hz - h0) * amp * 512.0 * sc[i].x * 18.0;
      }
      g *= 1.0 / (1.0 + dist / 6000.0);
      vec3 n = normalize(up - t1 * g.x - t2 * g.y);
      vec3 V = normalize(cameraPosition - vW);
      vec3 Rf = reflect(-V, n);
      if (dot(Rf, up) < 0.02) Rf = normalize(Rf + up * (0.02 - dot(Rf, up)));
      float fres = 0.02 + 0.98 * pow(1.0 - max(dot(n, V), 0.0), 5.0);
      vec3 sky = textureCube(uEnv, Rf).rgb;
      float nl = max(dot(up, uSunDir), 0.0);
      vec3 body = mix(${glslV3(ART.sea.deep)}, ${glslV3(ART.sea.shallow)}, 0.25 + 0.5 * pow(max(0.0, dot(n, uSunDir) * 0.5 + 0.5 - dot(V, up) * 0.3), 3.0));
      vec3 c = body * (vS * uSunI * nl / PI * 0.6 + skyAmbient(vW - uPC, up) * 0.5);
      c = mix(c, sky, fres);
      float sp = max(dot(Rf, uSunDir), 0.0);
      c += vS * uSunI * (pow(sp, 900.0) * 9.0 + pow(sp, 90.0) * 0.18) * step(0.0, dot(up, uSunDir) + 0.02);
      float a = (1.0 - smoothstep(0.62, 1.0, vR)) * (1.0 - smoothstep(16000.0, 26000.0, uCamAlt));
      gl_FragColor = vec4(c * vT + vL, a);
    }`,
});

export function makeSea() {
  const m = new THREE.Mesh(discGeometry(SEA_R, 140, 160), seaMat);
  m.frustumCulled = false;
  m.renderOrder = 1;
  return { mesh: m, uniforms: seaU };
}

// Cloud deck: stacked bent discs, each a slice through the same coverage field.
const CLOUD_LAYERS = 10;
export const CLOUD_R = 34000;
function cloudLayerMat(i) {
  const f = (i + 0.5) / CLOUD_LAYERS;
  const alt = ART.cloudBase + (ART.cloudTop - ART.cloudBase) * f;
  return mat({
    uniforms: Object.assign({}, U, { uShellR: { value: R + alt }, uF: { value: f } }),
    transparent: true, depthWrite: false, side: THREE.DoubleSide,
    vertexShader: `#include <common>\n${LOGV}\n${ATMO}\n${BEND}
      varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vR;
      void main(){
        vec3 p = bend(position);
        vec4 w = modelMatrix * vec4(p, 1.0); vW = w.xyz;
        vR = length(position.xz) / ${CLOUD_R.toFixed(1)};
        vec3 ro = cameraPosition - uPC; vec3 d = w.xyz - cameraPosition;
        atmo(ro, normalize(d), length(d), 6, vL, vT);
        vS = sunTrans(w.xyz - uPC);
        gl_Position = projectionMatrix * viewMatrix * w;
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}\n${ATMO}\n${CLOUDS}
      uniform float uF; uniform float uCamAlt;
      varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vR;
      void main(){
        #include <logdepthbuf_fragment>
        float cov = cloudCov(vW.xz);
        float d = slabDensity(cov, uF);
        float a = smoothstep(0.0, 0.1, d);
        if (a < 0.003) discard;
        vec3 V = normalize(cameraPosition - vW);
        vec3 up = normalize(vW - uPC);
        float mu = dot(-V, uSunDir);
        float g = 0.6;
        float hg = (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * mu, 1.5) / (4.0 * PI);
        float edge = 1.0 - smoothstep(0.0, 0.25, d);
        float top = mix(0.22, 0.85, uF) * (0.7 + 0.3 * smoothstep(0.0, 0.3, d));
        vec3 sunC = vS * uSunI * 0.72 * max(dot(up, uSunDir) + 0.15, 0.0);
        vec3 c = sunC * (top / PI * 0.95 + hg * edge * 1.2) + skyAmbient(vW - uPC, up) * mix(0.55, 0.9, uF);
        a *= 0.52 * (1.0 - smoothstep(0.6, 1.0, vR)) * (1.0 - smoothstep(26000.0, 40000.0, uCamAlt));
        gl_FragColor = vec4(c * vT + vL, a);
      }`,
  });
}

export function makeClouds() {
  const g = discGeometry(CLOUD_R, 110, 140);
  const layers = [];
  for (let i = 0; i < CLOUD_LAYERS; i++) {
    const m = new THREE.Mesh(g, cloudLayerMat(i));
    m.frustumCulled = false;
    layers.push(m);
  }
  return layers;
}

// The ozone layer: a faint, shimmering sheet of light you fly through.
export const ozoneU = { uFlash: { value: 0 }, uShellR: { value: R + ART.ozone } };
export function makeOzone() {
  const m = new THREE.Mesh(discGeometry(30000, 60, 120), mat({
    uniforms: Object.assign({}, U, ozoneU),
    transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
    vertexShader: `#include <common>\n${LOGV}\n${ATMO}\n${BEND}
      varying vec3 vW; varying float vR; varying vec3 vS;
      void main(){ vec3 p = bend(position); vec4 w = modelMatrix * vec4(p,1.0); vW = w.xyz; vR = length(position.xz)/30000.0;
        vS = sunTrans(w.xyz - uPC);
        gl_Position = projectionMatrix * viewMatrix * w;
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}\n${ATMO}
      uniform float uFlash; uniform float uCamAlt; uniform sampler2D uNoise;
      varying vec3 vW; varying float vR; varying vec3 vS;
      void main(){
        #include <logdepthbuf_fragment>
        vec3 V = normalize(cameraPosition - vW); vec3 up = normalize(vW - uPC);
        float graze = 1.0 - abs(dot(V, up));
        vec2 q = vW.xz / 2600.0;
        float r1 = texture2D(uNoise, q + vec2(uTime * 0.004, 0.0)).b;
        float r2 = texture2D(uNoise, q * 2.7 - vec2(0.0, uTime * 0.007)).b;
        float bands = smoothstep(0.35, 0.8, r1 * 0.6 + r2 * 0.5 + 0.08 * sin(uTime * 0.5 + r1 * 6.0));
        float near = 1.0 - smoothstep(600.0, 4200.0, abs(uCamAlt - ${f(ART.ozone)}));
        vec3 col = mix(vec3(1.0, 0.5, 0.22), vec3(0.55, 0.35, 1.0), r2) * (0.15 + bands);
        float a = near * (0.012 + 0.16 * pow(graze, 4.0)) * (1.0 - smoothstep(0.5, 1.0, vR));
        a += uFlash * 0.35 * (1.0 - smoothstep(0.0, 0.25, vR));
        gl_FragColor = vec4(col * a * (0.4 + vS * 1.3), 1.0);
      }`,
  }));
  m.frustumCulled = false;
  return m;
}

// Aurora: curtains of light ringing the planet's pole, only on the night side.
export function makeAurora() {
  const axis = new THREE.Vector3(0.18, 0.52, -0.84).normalize();
  const lat = THREE.MathUtils.degToRad(64);
  const ringR = R * Math.cos(lat), centre = C.clone().addScaledVector(axis, R * Math.sin(lat));
  const segs = 512, pos = [], uv = [], idx = [];
  const t1 = new THREE.Vector3().crossVectors(axis, new THREE.Vector3(1, 0, 0)).normalize();
  const t2 = new THREE.Vector3().crossVectors(axis, t1);
  for (let i = 0; i <= segs; i++) {
    const a = (i / segs) * Math.PI * 2;
    const wob = 1 + 0.05 * Math.sin(a * 5) + 0.03 * Math.sin(a * 13 + 1);
    const p = centre.clone().addScaledVector(t1, Math.cos(a) * ringR * wob).addScaledVector(t2, Math.sin(a) * ringR * wob);
    const out = p.clone().sub(C).normalize();
    const lo = C.clone().addScaledVector(out, R + 900), hi = C.clone().addScaledVector(out, R + 5200);
    pos.push(lo.x, lo.y, lo.z, hi.x, hi.y, hi.z);
    uv.push(i / segs, 0, i / segs, 1);
    if (i < segs) { const k = i * 2; idx.push(k, k + 1, k + 2, k + 1, k + 3, k + 2); }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.setIndex(idx);
  const m = new THREE.Mesh(g, mat({
    transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
    vertexShader: `#include <common>\n${LOGV}
      varying vec2 vUv; varying vec3 vW;
      void main(){ vUv = uv; vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz; gl_Position = projectionMatrix * viewMatrix * w;
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}
      uniform sampler2D uNoise; uniform float uTime; uniform vec3 uSunDir; uniform vec3 uPC;
      varying vec2 vUv; varying vec3 vW;
      void main(){
        #include <logdepthbuf_fragment>
        float x = vUv.x * 40.0;
        float n = texture2D(uNoise, vec2(x * 0.05 + uTime * 0.003, 0.2)).b;
        float streak = texture2D(uNoise, vec2(x * 0.9 + n * 3.0 - uTime * 0.02, 0.5)).b;
        float curtain = pow(streak, 3.0) * 3.0 + 0.15;
        float v = vUv.y;
        float shape = smoothstep(0.0, 0.08, v) * pow(1.0 - v, 1.8);
        float night = smoothstep(0.05, -0.2, dot(normalize(vW - uPC), uSunDir));
        vec3 col = mix(${glslV3(ART.aurora[0])}, ${glslV3(ART.aurora[1])}, smoothstep(0.3, 0.9, v));
        gl_FragColor = vec4(col * curtain * shape * night * (0.6 + 0.4 * sin(uTime * 0.7 + x * 0.3)) * 0.5, 1.0);
      }`,
  }));
  m.frustumCulled = false;
  return m;
}

// The ringed giant in the sky.
export function makeGiant() {
  const G = ART.giant, dir = V3(G.dir).normalize();
  const centre = dir.clone().multiplyScalar(G.distance);
  const axis = new THREE.Vector3(0.3, 1, 0.2).normalize();
  const group = new THREE.Group();
  const bodyU = Object.assign({}, U, { uGC: { value: centre }, uAxis: { value: axis }, uGR: { value: G.radius } });
  const body = new THREE.Mesh(new THREE.SphereGeometry(G.radius, 96, 48), mat({
    uniforms: bodyU,
    vertexShader: `#include <common>\n${LOGV}\n${ATMO}
      varying vec3 vW; varying vec3 vL; varying vec3 vT;
      void main(){ vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz;
        atmo(cameraPosition - uPC, normalize(w.xyz - cameraPosition), 1e12, 8, vL, vT);
        gl_Position = projectionMatrix * viewMatrix * w;
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}\n${ATMO}
      uniform vec3 uGC; uniform vec3 uAxis; uniform float uGR; uniform sampler2D uNoise;
      varying vec3 vW; varying vec3 vL; varying vec3 vT;
      void main(){
        #include <logdepthbuf_fragment>
        vec3 n = normalize(vW - uGC);
        float lat = dot(n, uAxis);
        float turb = texture2D(uNoise, vec2(lat * 2.0 + atan(n.x, n.z) * 0.02, lat * 0.5 + uTime * 0.0004)).b;
        float b = sin(lat * 26.0 + turb * 5.0) * 0.5 + 0.5;
        float b2 = sin(lat * 61.0 + turb * 9.0) * 0.5 + 0.5;
        vec3 c = mix(${glslV3(G.bands[0])}, ${glslV3(G.bands[1])}, b);
        c = mix(c, ${glslV3(G.bands[2])}, b2 * 0.4);
        float nl = dot(n, uSunDir);
        vec3 lit = c * (smoothstep(-0.05, 0.6, nl) * uSunI / PI * 0.12 + 0.002);
        float rim = pow(1.0 - max(dot(n, normalize(cameraPosition - vW)), 0.0), 3.0);
        lit += vec3(0.9, 0.7, 0.5) * rim * smoothstep(-0.2, 0.3, nl) * uSunI * 0.05;
        gl_FragColor = vec4(lit * vT + vL, 1.0);
      }`,
  }));
  body.position.copy(centre);
  group.add(body);
  const ring = new THREE.Mesh(new THREE.RingGeometry(G.radius * 1.35, G.radius * 2.35, 256, 1), mat({
    uniforms: bodyU, transparent: true, depthWrite: false, side: THREE.DoubleSide,
    vertexShader: `#include <common>\n${LOGV}\n${ATMO}
      varying vec3 vW; varying vec3 vL; varying vec3 vT;
      void main(){ vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz;
        atmo(cameraPosition - uPC, normalize(w.xyz - cameraPosition), 1e12, 6, vL, vT);
        gl_Position = projectionMatrix * viewMatrix * w;
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}\n${ATMO}
      uniform vec3 uGC; uniform float uGR; uniform sampler2D uNoise;
      varying vec3 vW; varying vec3 vL; varying vec3 vT;
      void main(){
        #include <logdepthbuf_fragment>
        float r = (length(vW - uGC) / uGR - 1.35) / 1.0;
        float dens = texture2D(uNoise, vec2(r * 3.0, 0.13)).b;
        dens = smoothstep(0.3, 0.7, dens) * (0.4 + 0.6 * texture2D(uNoise, vec2(r * 11.0, 0.71)).b);
        dens *= smoothstep(0.0, 0.05, r) * smoothstep(1.0, 0.9, r) * (1.0 - smoothstep(0.42, 0.46, r) * smoothstep(0.5, 0.46, r));
        // Planet's shadow on the rings.
        vec3 toS = uSunDir; vec3 rel = vW - uGC;
        float b = dot(rel, toS); float sh = (b < 0.0 && length(rel - toS * b) < uGR) ? 0.08 : 1.0;
        vec3 c = vec3(0.92, 0.8, 0.62) * uSunI / PI * 0.22 * sh;
        gl_FragColor = vec4(c * vT + vL * 0.3, dens * 0.85);
      }`,
  }));
  ring.position.copy(centre);
  ring.quaternion.setFromUnitVectors(new THREE.Vector3(0, 0, 1), axis);
  group.add(ring);
  group.traverse((o) => (o.frustumCulled = false));
  return group;
}

// Cloud puffs: soft billboards near the ship, placed on the same coverage field as the deck.
const PUFF_GRID = 26, PUFF_CELL = 190, PUFFS = PUFF_GRID * PUFF_GRID * 2;
export function makePuffs() {
  const quad = new THREE.PlaneGeometry(1, 1);
  const g = new THREE.InstancedBufferGeometry();
  g.index = quad.index; g.attributes.position = quad.attributes.position; g.attributes.uv = quad.attributes.uv;
  const ip = new Float32Array(PUFFS * 3), id = new Float32Array(PUFFS * 4);
  g.setAttribute('iPos', new THREE.InstancedBufferAttribute(ip, 3));
  g.setAttribute('iDat', new THREE.InstancedBufferAttribute(id, 4));
  g.instanceCount = 0;
  const m = new THREE.Mesh(g, mat({
    uniforms: Object.assign({}, U, { uPuffSun: { value: new THREE.Color(1, 1, 1) }, uPuffAmb: { value: new THREE.Color(0.3, 0.35, 0.45) } }),
    transparent: true, depthWrite: false,
    vertexShader: `#include <common>\n${LOGV}
      attribute vec3 iPos; attribute vec4 iDat;
      varying vec2 vUv; varying vec4 vD; varying float vFade;
      void main(){
        vUv = uv; vD = iDat;
        vec3 right = vec3(viewMatrix[0][0], viewMatrix[1][0], viewMatrix[2][0]);
        vec3 upv = vec3(viewMatrix[0][1], viewMatrix[1][1], viewMatrix[2][1]);
        vec3 w = iPos + (right * position.x + upv * position.y) * iDat.x;
        float dist = length(w - cameraPosition);
        vFade = smoothstep(4.0, 60.0, dist) * (1.0 - smoothstep(2000.0, 2600.0, dist));
        gl_Position = projectionMatrix * viewMatrix * vec4(w, 1.0);
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}
      uniform sampler2D uNoise; uniform vec3 uPuffSun; uniform vec3 uPuffAmb;
      varying vec2 vUv; varying vec4 vD; varying float vFade;
      void main(){
        #include <logdepthbuf_fragment>
        vec2 c = vUv - 0.5;
        float n = texture2D(uNoise, vUv * 0.6 + vD.w).b;
        float r = length(c) * 2.0 + (n - 0.5) * 0.7;
        float a = smoothstep(1.0, 0.25, r) * vD.y * vFade;
        if (a < 0.004) discard;
        float lit = clamp(0.5 + c.y * 1.2 + (n - 0.5) * 0.6, 0.0, 1.0) * vD.z;
        gl_FragColor = vec4(mix(uPuffAmb, uPuffSun, lit), a);
      }`,
  }));
  m.frustumCulled = false;
  m.renderOrder = 3;

  const tmp = new THREE.Vector3();
  function update(camPos, t) {
    const plan = planOf(camPos);
    const alt = altitudeOf(camPos);
    if (!plan || alt < ART.cloudBase - 900 || alt > ART.cloudTop + 900) { g.instanceCount = 0; return; }
    const cx = Math.floor(plan.x / PUFF_CELL), cz = Math.floor(plan.z / PUFF_CELL);
    let k = 0;
    const half = PUFF_GRID / 2;
    for (let gz = -half; gz < half; gz++) for (let gx = -half; gx < half; gx++) {
      const ix = cx + gx, iz = cz + gz;
      for (let s = 0; s < 2; s++) {
        const h1 = hash2(ix, iz, s * 7 + 1), h2 = hash2(ix, iz, s * 7 + 2), h3 = hash2(ix, iz, s * 7 + 3);
        const x = (ix + h1) * PUFF_CELL, z = (iz + h2) * PUFF_CELL;
        const f = 0.15 + h3 * 0.7;
        const d = slabDensity(cloudCov(x, z, t), f);
        if (d < 0.015) continue;
        const a = ART.cloudBase + (ART.cloudTop - ART.cloudBase) * f;
        toWorld(x, a, z, tmp);
        ip[k * 3] = tmp.x; ip[k * 3 + 1] = tmp.y; ip[k * 3 + 2] = tmp.z;
        id[k * 4] = 160 + h1 * 260; id[k * 4 + 1] = Math.min(1, d * 7) * 0.5; id[k * 4 + 2] = 0.5 + f * 0.5; id[k * 4 + 3] = h2;
        k++;
      }
    }
    g.instanceCount = k;
    g.attributes.iPos.needsUpdate = true; g.attributes.iDat.needsUpdate = true;
  }
  return { mesh: m, update };
}
function hash2(x, z, s) {
  let h = (x * 374761393 + z * 668265263 + s * 2147483647) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

// Density of cloud at a world point (for whiteout and buffeting).
export function cloudAt(p, t) {
  const plan = planOf(p); if (!plan) return 0;
  const alt = altitudeOf(p);
  if (alt < ART.cloudBase || alt > ART.cloudTop) return 0;
  const f = (alt - ART.cloudBase) / (ART.cloudTop - ART.cloudBase);
  return Math.max(0, slabDensity(cloudCov(plan.x, plan.z, t), f));
}

// ---------- Islands, quarters and the launch pad ----------
export function makeIslands() {
  const g = new THREE.Group();
  for (const isl of ISLANDS) g.add(buildIsland(isl));
  return g;
}

export function makeQuarters(envMap) {
  const g = new THREE.Group();
  const stone = new THREE.MeshStandardMaterial({ color: 0x8a8174, roughness: 0.92, envMap, envMapIntensity: 0.4 });
  const dark = new THREE.MeshStandardMaterial({ color: 0x2c2a2f, roughness: 0.7, metalness: 0.3, envMap });
  const slate = new THREE.MeshStandardMaterial({ color: 0x3b3f4a, roughness: 0.6, envMap, envMapIntensity: 0.6 });
  const glow = new THREE.MeshBasicMaterial({ color: new THREE.Color(5.0, 2.6, 1.1) });
  const padGlow = new THREE.MeshBasicMaterial({ color: new THREE.Color(0.3, 1.8, 1.6) });
  const place = (obj, x, h, z) => {
    toWorld(x, h, z, obj.position);
    obj.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), upAt(obj.position));
    g.add(obj);
    return obj;
  };
  // The pad: a stone disc with a ring of lights and two pylons.
  const pad = new THREE.Group();
  const disc = new THREE.Mesh(new THREE.CylinderGeometry(PAD.r, PAD.r + 2, 1.6, 64), new THREE.MeshStandardMaterial({ color: 0x77716a, roughness: 0.85, metalness: 0.1, envMap }));
  disc.position.y = 0.2; pad.add(disc);
  for (let i = 0; i < 24; i++) {
    const a = (i / 24) * Math.PI * 2;
    const l = new THREE.Mesh(new THREE.SphereGeometry(0.14, 8, 6), padGlow);
    l.position.set(Math.cos(a) * (PAD.r - 1.2), 1.1, Math.sin(a) * (PAD.r - 1.2));
    pad.add(l);
  }
  const ringM = new THREE.Mesh(new THREE.TorusGeometry(PAD.r * 0.55, 0.07, 6, 64), padGlow);
  ringM.rotation.x = Math.PI / 2; ringM.position.y = 1.05; pad.add(ringM);
  for (const s of [-1, 1]) {
    const py = new THREE.Mesh(new THREE.BoxGeometry(1.4, 12, 1.4), slate);
    py.position.set(s * (PAD.r + 4), 6, 0); pad.add(py);
    const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.9, 10, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(6, 0.6, 0.4) }));
    lamp.position.set(s * (PAD.r + 4), 12.6, 0); pad.add(lamp);
  }
  place(pad, PAD.x, PAD.h, PAD.z);

  // The quarters: a squat stone tower with a slate cone roof, warm windows and a small hall.
  const q = new THREE.Group();
  const tower = new THREE.Mesh(new THREE.CylinderGeometry(7, 8.5, 26, 24), stone);
  tower.position.y = 13; q.add(tower);
  const roof = new THREE.Mesh(new THREE.ConeGeometry(9.5, 13, 24), slate);
  roof.position.y = 32.5; q.add(roof);
  const hall = new THREE.Mesh(new THREE.BoxGeometry(18, 10, 11), stone);
  hall.position.set(14, 5, 0); q.add(hall);
  const hroof = new THREE.Mesh(new THREE.CylinderGeometry(0.01, 8.2, 18.6, 4, 1), slate);
  hroof.rotation.z = Math.PI / 2; hroof.rotation.x = Math.PI / 4; hroof.scale.set(1, 1, 0.75); hroof.position.set(14, 12.5, 0); q.add(hroof);
  for (let i = 0; i < 10; i++) {
    const a = (i / 10) * Math.PI * 2, y = 8 + (i % 3) * 6.5;
    const w = new THREE.Mesh(new THREE.BoxGeometry(1.2, 2.6, 0.4), glow);
    w.position.set(Math.cos(a) * 7.6, y, Math.sin(a) * 7.6); w.lookAt(0, y, 0); q.add(w);
  }
  for (let i = 0; i < 4; i++) {
    const w = new THREE.Mesh(new THREE.BoxGeometry(1.4, 3, 0.3), glow);
    w.position.set(8 + i * 4.2, 5.5, 5.6); q.add(w);
  }
  const beacon = new THREE.Mesh(new THREE.SphereGeometry(1.1, 12, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(8, 4, 1.5) }));
  beacon.position.y = 39.8; q.add(beacon);
  q.rotation.y = 0.6;
  const qWrap = new THREE.Group(); qWrap.add(q);
  place(qWrap, QUARTERS.x, PAD.h + 1.5, QUARTERS.z);

  // A jetty running out to sea from the quarters (where the other worlds' boats tie up).
  const jetty = new THREE.Mesh(new THREE.BoxGeometry(4, 1, 70), new THREE.MeshStandardMaterial({ color: 0x4a3626, roughness: 0.95 }));
  jetty.position.set(0, 0.6, 35);
  const jw = new THREE.Group(); jw.add(jetty);
  for (let i = 0; i < 8; i++) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.3, 0.3, 6, 6), dark);
    post.position.set(i % 2 ? 2.2 : -2.2, -1.5, 6 + Math.floor(i / 2) * 18); jw.add(post);
  }
  const lantern = new THREE.Mesh(new THREE.SphereGeometry(0.5, 8, 6), glow);
  lantern.position.set(2.2, 2.2, 69); jw.add(lantern);
  // Walk from the quarters toward the sunset until the land gives way to sea, and start the jetty there.
  const dir = new THREE.Vector2(0.25, 1).normalize();
  let sx = QUARTERS.x, sz = QUARTERS.z;
  for (let i = 0; i < 400 && groundHeight(sx, sz) > 0.3; i++) { sx += dir.x * 4; sz += dir.y * 4; }
  jw.rotation.y = Math.atan2(dir.x, dir.y);
  const inner = new THREE.Group(); inner.add(jw);
  place(inner, sx - dir.x * 8, 0.9, sz - dir.y * 8);
  return g;
}
