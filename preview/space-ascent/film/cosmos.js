// The deep sky: a big painted cosmos (coloured clouds, dust lanes, the galaxy's band) baked ONCE into a
// cube map in small tiles over the first frames, with crisp stars drawn over it in the sky shader.
// Baking makes a far richer sky cheaper to draw than the old one. Also makes the 3D noise that every
// sight's surface shares.
import * as THREE from 'three';
import { ART } from '../art.js';

// ---------- A small tiling 3D noise. R soft billows, G cells, B fine grain, A ridges ----------
const N3 = 64;
function build3D() {
  const out = new Uint8Array(N3 * N3 * N3 * 4);
  const lat = (p, seed) => {
    let s = seed >>> 0; const g = new Float32Array(p * p * p);
    for (let i = 0; i < g.length; i++) { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; g[i] = ((s ^ (s >>> 15)) >>> 0) / 4294967296; }
    // Per axis lookups, so the inner loop is only multiplies.
    const i0 = new Uint8Array(N3), i1 = new Uint8Array(N3), t = new Float32Array(N3);
    for (let k = 0; k < N3; k++) { const f = (k / N3) * p, i = Math.floor(f), u = f - i; i0[k] = i % p; i1[k] = (i + 1) % p; t[k] = u * u * u * (u * (u * 6 - 15) + 10); }
    return (x, y, z) => {
      const a0 = i0[x], a1 = i1[x], b0 = i0[y] * p, b1 = i1[y] * p, c0 = i0[z] * p * p, c1 = i1[z] * p * p, tx = t[x], ty = t[y], tz = t[z];
      const e = g[a0 + b0 + c0], f = g[a1 + b0 + c0], h = g[a0 + b1 + c0], k = g[a1 + b1 + c0];
      const l = g[a0 + b0 + c1], m = g[a1 + b0 + c1], n = g[a0 + b1 + c1], o = g[a1 + b1 + c1];
      const u = e + (f - e) * tx, v = h + (k - h) * tx, w = l + (m - l) * tx, q = n + (o - n) * tx;
      const r = u + (v - u) * ty, s2 = w + (q - w) * ty; return r + (s2 - r) * tz;
    };
  };
  const cells = (p, seed) => {
    let s = seed >>> 0; const g = new Float32Array(p * p * p * 3);
    for (let i = 0; i < g.length; i++) { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; g[i] = ((s ^ (s >>> 13)) >>> 0) / 4294967296; }
    return (x, y, z) => {
      const X = (x / N3) * p, Y = (y / N3) * p, Z = (z / N3) * p, ix = Math.floor(X), iy = Math.floor(Y), iz = Math.floor(Z); let b = 9;
      for (let c = -1; c < 2; c++) for (let d = -1; d < 2; d++) for (let e = -1; e < 2; e++) {
        const k = (((ix + e + p) % p) + ((iy + d + p) % p) * p + ((iz + c + p) % p) * p * p) * 3;
        const dx = ix + e + g[k] - X, dy = iy + d + g[k + 1] - Y, dz = iz + c + g[k + 2] - Z, q = dx * dx + dy * dy + dz * dz; if (q < b) b = q;
      }
      return Math.sqrt(b);
    };
  };
  const a = [lat(4, 11), lat(8, 23), lat(15, 37), lat(23, 51)], b = [lat(8, 71), lat(15, 83), lat(23, 97)], r = [lat(4, 131), lat(8, 151), lat(16, 171)], w = [cells(5, 7), cells(10, 19)];
  const c8 = (v) => Math.max(0, Math.min(255, v * 255));
  let i = 0;
  for (let z = 0; z < N3; z++) for (let y = 0; y < N3; y++) for (let x = 0; x < N3; x++, i += 4) {
    const s = (a[0](x, y, z) * 0.5 + a[1](x, y, z) * 0.27 + a[2](x, y, z) * 0.19 + a[3](x, y, z) * 0.04 - 0.5) * 1.75 + 0.5;
    out[i] = c8(s);
    out[i + 1] = c8(1 - (w[0](x, y, z) * 0.72 + w[1](x, y, z) * 0.28));
    out[i + 2] = c8((b[0](x, y, z) * 0.4 + b[1](x, y, z) * 0.33 + b[2](x, y, z) * 0.27 - 0.5) * 1.6 + 0.5);
    let q = 0, am = 0.57; for (const f of r) { q += am * (1 - Math.abs(f(x, y, z) * 2 - 1)); am *= 0.5; }
    out[i + 3] = c8(q);
  }
  const t = new THREE.Data3DTexture(out, N3, N3, N3);
  t.format = THREE.RGBAFormat; t.wrapS = t.wrapT = t.wrapR = THREE.RepeatWrapping;
  t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true;
  return t;
}
export const noise3 = build3D();

const q = new URLSearchParams(location.search);
const FACE = +q.get('sky') || (Math.min(innerWidth, innerHeight) < 600 ? 512 : 1024), TILE = 128;
const rt = new THREE.WebGLCubeRenderTarget(FACE, { type: THREE.HalfFloatType, generateMipmaps: false, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter });

// Uniforms every sky-reading shader shares.
export const COSMOS_U = { uCosmos: { value: rt.texture }, uN3: { value: noise3 }, uSpaceK: { value: 0 } };

const v3 = (a) => `vec3(${a.map((x) => Number(x).toFixed(4)).join(',')})`;
const bake = new THREE.ShaderMaterial({
  depthTest: false, depthWrite: false, uniforms: { uFace: { value: 0 }, uRect: { value: new THREE.Vector4() }, uN3: { value: noise3 } },
  vertexShader: `uniform vec4 uRect; varying vec2 vP; void main(){ vP = (uRect.xy + (position.xy * 0.5 + 0.5) * uRect.zw) * 2.0 - 1.0; gl_Position = vec4(position.xy, 0.0, 1.0); }`,
  fragmentShader: `precision highp sampler3D; uniform int uFace; uniform sampler3D uN3; varying vec2 vP;
    float n(vec3 p){ return textureLod(uN3, p, 0.0).r; }
    float fb(vec3 p){ float s = 0.0, a = 0.5; for (int i = 0; i < 6; i++){ s += a * n(p); p = p * 2.07 + vec3(0.31, 0.17, 0.53); a *= 0.5; } return s; }
    float rg(vec3 p){ float s = 0.0, a = 0.5; for (int i = 0; i < 5; i++){ s += a * textureLod(uN3, p, 0.0).a; p = p * 2.13 + vec3(0.11, 0.73, 0.37); a *= 0.5; } return s; }
    // One great cloud: billows folded through each other, bright torn filaments, and dark dust across it.
    void cloud(vec3 d, vec3 c, float size, vec3 hot, vec3 cool, float sd, inout vec3 col){
      float a = acos(clamp(dot(d, c), -1.0, 1.0)) / size;
      vec3 p = d * 0.55 + sd;
      vec3 w = vec3(fb(p), fb(p + 0.37), fb(p + 0.71)) - 0.5;
      a += (w.x + w.y * 0.6) * 0.95;
      float m = exp(-max(a, 0.0) * max(a, 0.0) * 1.5); if (m < 0.004) return;
      float b = fb(p * 1.5 + w * 0.75);
      float f = rg(p * 1.15 + w * 0.6);
      float dust = smoothstep(0.5, 0.72, fb(p * 2.6 + w * 0.9 + 0.4));
      float body = smoothstep(0.38, 0.78, b + m * 0.22);
      float fil = pow(smoothstep(0.6, 0.93, f), 2.0);
      vec3 k = mix(cool, hot, smoothstep(0.35, 0.95, m + (b - 0.5) * 0.9));
      k = k * k * 1.35 + k * 0.12;
      vec3 glow = k * body * body * m * 0.42 + mix(k, vec3(1.0, 0.62, 0.42), 0.3) * fil * m * m * 0.75 * smoothstep(0.35, 0.6, b);
      glow += mix(hot * hot, vec3(1.0, 0.8, 0.66), 0.35) * pow(m, 4.0) * body * smoothstep(0.5, 0.85, b) * 0.9;
      col = col * (1.0 - m * dust * 0.7) + glow * (1.0 - dust * 0.82);
    }
    void main(){
      vec2 p = vP; vec3 d;
      if (uFace == 0) d = vec3(1.0, -p.y, -p.x); else if (uFace == 1) d = vec3(-1.0, -p.y, p.x);
      else if (uFace == 2) d = vec3(p.x, 1.0, p.y); else if (uFace == 3) d = vec3(p.x, -1.0, -p.y);
      else if (uFace == 4) d = vec3(p.x, -p.y, 1.0); else d = vec3(-p.x, -p.y, -1.0);
      d = normalize(d);
      vec3 col = vec3(0.0012, 0.0016, 0.0042);
      // Broad, very dark tides of colour so no part of the sky is plain black.
      float t1 = fb(d * 0.33 + 0.2), t2 = fb(d * 0.41 + 0.7);
      col += vec3(0.02, 0.006, 0.03) * smoothstep(0.45, 0.85, t1) + vec3(0.002, 0.014, 0.022) * smoothstep(0.42, 0.85, t2);
      // The galaxy's band, with its lit heart and the dust that splits it.
      vec3 gn = normalize(vec3(0.3, 0.45, -0.84));
      vec3 wv = vec3(fb(d * 0.5), fb(d * 0.5 + 0.4), fb(d * 0.5 + 0.8)) - 0.5;
      float g = dot(d, gn) + wv.x * 0.22;
      float band = exp(-g * g * 26.0), wide = exp(-g * g * 6.0);
      float core = pow(max(0.0, dot(d, normalize(vec3(0.85, 0.1, 0.5)))), 2.5);
      float mw = fb(d * 1.6 + wv * 0.5), lane = smoothstep(0.47, 0.63, fb(d * 1.05 + wv * 0.8 + 0.23)) * exp(-g * g * 70.0);
      float grain = smoothstep(0.35, 0.8, fb(d * 5.0));
      vec3 bc = mix(vec3(0.42, 0.5, 0.95), vec3(1.0, 0.72, 0.45), core);
      col += bc * (band * (0.055 + 0.2 * core) + wide * 0.012) * smoothstep(0.25, 0.8, mw) * (0.55 + 0.9 * grain) * (1.0 - lane * 0.92);
      col += vec3(1.0, 0.25, 0.42) * band * pow(smoothstep(0.62, 0.9, rg(d * 1.3 + wv)), 2.0) * 0.12;
      ${ART.nebulas.map((nb, i) => `cloud(d, normalize(${v3(nb.dir)}), ${(nb.size * 1.5).toFixed(3)}, ${v3(nb.col)}, ${v3(nb.edge || [nb.col[2] * 0.5, nb.col[0] * 0.35, 0.8])}, ${(0.13 + i * 0.29).toFixed(2)}, col);`).join('\n')}
      float dens = clamp(0.22 + band * 0.85 + wide * 0.2 - lane * 0.6 + (t1 - 0.5) * 0.5, 0.02, 1.0);
      gl_FragColor = vec4(max(col, 0.0), dens);
    }`,
});
const bScene = new THREE.Scene(), bCam = new THREE.Camera();
{ const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 3, -1, 0, -1, 3, 0], 3)); const m = new THREE.Mesh(g, bake); m.frustumCulled = false; bScene.add(m); }
const side = FACE / TILE, TOTAL = side * side * 6; let done = 0;
export const cosmosReady = () => done >= TOTAL;
// Paint a few more tiles. Called every frame until the sky is whole (about half a second), then does nothing.
export function paintCosmos(renderer, tiles = 14) {
  if (done >= TOTAL) return;
  const auto = renderer.autoClear; renderer.autoClear = false;
  for (let k = 0; k < tiles && done < TOTAL; k++, done++) {
    const f = Math.floor(done / (side * side)), i = done % (side * side), x = i % side, y = Math.floor(i / side);
    bake.uniforms.uFace.value = f; bake.uniforms.uRect.value.set(x / side, y / side, 1 / side, 1 / side);
    rt.viewport.set(x * TILE, y * TILE, TILE, TILE); rt.scissor.copy(rt.viewport); rt.scissorTest = true;
    renderer.setRenderTarget(rt, f); renderer.render(bScene, bCam);
  }
  rt.viewport.set(0, 0, FACE, FACE); rt.scissor.copy(rt.viewport); rt.scissorTest = false;
  renderer.setRenderTarget(null); renderer.autoClear = auto;
}

// GLSL: the whole night sky in a direction. Needs HASH, uPix and uTime.
export const SPACE = /* glsl */ `
uniform samplerCube uCosmos;
vec3 starLayer(vec3 d, float sc, float want, float gain, float pw) {
  vec3 p = d * sc; vec3 i = floor(p); float h = h13(i);
  if (h > want) return vec3(0.0);
  vec3 o = vec3(h13(i + 7.1), h13(i + 3.3), h13(i + 1.7)) - 0.5;
  float dist = length(fract(p) - 0.5 - o * 0.7) / sc;
  float b = pow(h13(i + 11.0), pw);
  float k = h13(i + 5.0);
  vec3 c = k < 0.5 ? mix(vec3(1.0, 0.6, 0.38), vec3(1.0, 0.9, 0.78), k * 2.0) : mix(vec3(0.88, 0.94, 1.0), vec3(0.52, 0.7, 1.0), k * 2.0 - 1.0);
  float sz = uPix * (0.8 + b * 0.75);
  return c * (0.05 + b * 6.5) * gain * exp(-dist * dist / (sz * sz) * 1.25);
}
vec3 space(vec3 d) {
  vec4 s = textureCube(uCosmos, d);
  float n = s.a;
  vec3 c = s.rgb;
  c += starLayer(d, 330.0, 0.004 + n * n * 0.085, 0.4, 5.0);
  c += starLayer(d, 140.0, 0.009 + n * n * 0.045, 1.0, 10.0);
  c += starLayer(d, 38.0, 0.03, 2.6, 6.0);
  return c;
}
`;
