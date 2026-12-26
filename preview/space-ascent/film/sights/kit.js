// Shared pieces for the sights: smooth sphere meshes, CPU noise, the stone material, halos, soft dust.
import * as THREE from 'three';
import { U } from '../world.js';
import { HASH, LOGV, LOGF } from '../../shaders.js';
import { noise3 } from '../cosmos.js';

export const KM = 1000;
export const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);
export function rng(seed) { let s = seed >>> 0; return () => { s = (s + 0x6D2B79F5) >>> 0; let t = s; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }

// The same 3D noise the shaders read, on the CPU (0..1, tiles at 1).
const D = noise3.image.data, S3 = noise3.image.width;
export function n3(x, y, z, ch = 0) {
  x = (x - Math.floor(x)) * S3 - 0.5; y = (y - Math.floor(y)) * S3 - 0.5; z = (z - Math.floor(z)) * S3 - 0.5;
  const xi = Math.floor(x), yi = Math.floor(y), zi = Math.floor(z), tx = x - xi, ty = y - yi, tz = z - zi, M = S3 - 1;
  const a = xi & M, b = (xi + 1) & M, c = (yi & M) * S3, d = ((yi + 1) & M) * S3, e = (zi & M) * S3 * S3, f = ((zi + 1) & M) * S3 * S3;
  const g = (i) => D[i * 4 + ch];
  const u = g(a + c + e) + (g(b + c + e) - g(a + c + e)) * tx, v = g(a + d + e) + (g(b + d + e) - g(a + d + e)) * tx;
  const w = g(a + c + f) + (g(b + c + f) - g(a + c + f)) * tx, q = g(a + d + f) + (g(b + d + f) - g(a + d + f)) * tx;
  const r = u + (v - u) * ty, s = w + (q - w) * ty; return (r + (s - r) * tz) / 255;
}
export const fbmC = (x, y, z, o = 4, ch = 0) => { let s = 0, a = 0.5, n = 0; for (let i = 0; i < o; i++) { s += a * n3(x, y, z, ch); n += a; a *= 0.5; x = x * 2.03 + 0.17; y = y * 2.03 + 0.43; z = z * 2.03 + 0.71; } return s / n; };

// A sphere of evenly spread points with no seams and no poles (a relaxed cube). Shared and cached.
const spheres = {};
export function ball(n) {
  if (spheres[n]) return spheres[n];
  const map = new Map(), dirs = [], idx = [], at = (x, y, z) => {
    const k = x * 1e6 + y * 1e3 + z; let i = map.get(k);
    if (i === undefined) {
      const f = (v) => Math.tan(((v / n) * 2 - 1) * Math.PI / 4), a = f(x), b = f(y), c = f(z), l = Math.hypot(a, b, c);
      i = dirs.length / 3; dirs.push(a / l, b / l, c / l); map.set(k, i);
    }
    return i;
  };
  const face = (p) => { for (let i = 0; i < n; i++) for (let j = 0; j < n; j++) { const a = p(i, j), b = p(i + 1, j), c = p(i + 1, j + 1), d = p(i, j + 1); if ((i + j) & 1) idx.push(a, b, c, a, c, d); else idx.push(a, b, d, b, c, d); } };
  face((i, j) => at(n, j, i)); face((i, j) => at(0, i, j)); face((i, j) => at(i, n, j)); face((i, j) => at(j, 0, i)); face((i, j) => at(i, j, n)); face((i, j) => at(j, i, 0));
  // Make every face look outwards.
  const o = idx; for (let k = 0; k < o.length; k += 3) {
    const [a, b, c] = [o[k] * 3, o[k + 1] * 3, o[k + 2] * 3];
    const ux = dirs[b] - dirs[a], uy = dirs[b + 1] - dirs[a + 1], uz = dirs[b + 2] - dirs[a + 2], vx = dirs[c] - dirs[a], vy = dirs[c + 1] - dirs[a + 1], vz = dirs[c + 2] - dirs[a + 2];
    if ((uy * vz - uz * vy) * dirs[a] + (uz * vx - ux * vz) * dirs[a + 1] + (ux * vy - uy * vx) * dirs[a + 2] < 0) { const t = o[k + 1]; o[k + 1] = o[k + 2]; o[k + 2] = t; }
  }
  return (spheres[n] = { dirs: new Float32Array(dirs), index: idx, count: dirs.length / 3 });
}
export function geo(attrs, index) {
  const g = new THREE.BufferGeometry();
  for (const k in attrs) g.setAttribute(k, new THREE.BufferAttribute(attrs[k][0], attrs[k][1]));
  if (index) g.setIndex(index); return g;
}
// A weathered rock about 1 across.
export function rock(n, seed) {
  const b = ball(n), p = new Float32Array(b.count * 3), r = rng(seed), o = [r() * 9, r() * 9, r() * 9], s = [0.75 + r() * 0.5, 0.55 + r() * 0.4, 0.7 + r() * 0.6];
  const cuts = Array.from({ length: 7 }, () => { const v = V(r() - 0.5, r() - 0.5, r() - 0.5).normalize(); return [v.x, v.y, v.z, 0.55 + r() * 0.3]; });
  for (let i = 0; i < b.count; i++) {
    const x = b.dirs[i * 3], y = b.dirs[i * 3 + 1], z = b.dirs[i * 3 + 2];
    let q = 1; for (const c of cuts) { const d = x * c[0] + y * c[1] + z * c[2]; if (d > 0.01) q = Math.min(q, Math.max(0.35, c[3] / d) * 0.5 + q * 0.5); }
    const h = q * (0.62 + 0.55 * fbmC(x * 0.23 + o[0], y * 0.23 + o[1], z * 0.23 + o[2], 4, 3));
    p[i * 3] = x * h * s[0] * 0.5; p[i * 3 + 1] = y * h * s[1] * 0.5; p[i * 3 + 2] = z * h * s[2] * 0.5;
  }
  const g = geo({ position: [p, 3] }, b.index); g.computeVertexNormals(); return g;
}

export const uni = (o) => { const r = Object.assign({}, U); for (const k in o) r[k] = { value: o[k] }; return r; };
export const HEAD = `#include <common>\n${LOGF}\nprecision highp sampler3D;\nuniform sampler3D uN3; uniform float uTime; uniform vec3 uSunDir; uniform float uSunI; uniform float uSpaceK;\n${HASH}`;

/* Stone: sunlight, a warm or cold light inside the sight, coloured shadow, a thin rim, and relief from the
   shared noise. attribute vec2 aux = (how hot or lit from within, how shaded by its own folds).
   opts.extra adds GLSL that may change `col` (it sees P, N, W, Vw, aux). */
export function stone(o = {}) {
  const m = new THREE.ShaderMaterial({
    side: o.side || THREE.FrontSide, defines: { ...(o.tumble ? { TUMBLE: 1 } : {}), ...(o.defines || {}) },
    uniforms: Object.assign(uni({
      uA: new THREE.Color(...(o.a || [0.2, 0.19, 0.2])), uB: new THREE.Color(...(o.b || [0.08, 0.075, 0.09])), uSc: o.scale || 1, uBump: o.bump === undefined ? 0.5 : o.bump,
      uGlowW: o.glowAt || V(), uGlowC: new THREE.Color(...(o.glow || [0, 0, 0])), uGlowR: o.glowR || 1, uAmb: new THREE.Color(...(o.amb || [0.05, 0.05, 0.09])), uRimC: new THREE.Color(...(o.rim || [0.2, 0.25, 0.45])),
    }), o.uniforms || {}),
    vertexShader: `#include <common>\n${LOGV}
      attribute vec2 aux; uniform float uTime; varying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec2 vAux; varying mat3 vM; ${o.vhead || ''}
      #ifdef TUMBLE
      attribute vec4 aSpin;
      #endif
      void main(){
        vec3 p = position, n = normal; vAux = aux; vP = position;
        mat4 mm = modelMatrix;
        #ifdef USE_INSTANCING
          vP += instanceMatrix[3].xyz * 0.37;
          #ifdef TUMBLE
            { float a = aSpin.w * uTime, c = cos(a), s = sin(a); vec3 k = aSpin.xyz; p = p * c + cross(k, p) * s + k * dot(k, p) * (1.0 - c); n = n * c + cross(k, n) * s + k * dot(k, n) * (1.0 - c); }
          #endif
          mm = modelMatrix * instanceMatrix;
        #endif
        ${o.vert || ''}
        vM = mat3(mm); vN = normalize(vM * n); vec4 w = mm * vec4(p, 1.0); vW = w.xyz;
        #ifdef USE_INSTANCING
          gl_Position = projectionMatrix * modelViewMatrix * (instanceMatrix * vec4(p, 1.0));
        #else
          gl_Position = projectionMatrix * modelViewMatrix * vec4(p, 1.0);
        #endif
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `${HEAD}
      uniform vec3 uA, uB, uGlowW, uGlowC, uAmb, uRimC; uniform float uSc, uBump, uGlowR;
      varying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec2 vAux; varying mat3 vM; ${o.fhead || ''}
      // Smooth steps between the noise's cells, so a wall you can touch shows no weave.
      vec3 cell(vec3 p){ p = p * 64.0 + 0.5; vec3 i = floor(p), f = p - i; return (i + f * f * f * (f * (f * 6.0 - 15.0) + 10.0) - 0.5) / 64.0; }
      float relief(vec3 p){ return texture(uN3, cell(p)).r * 0.42 + texture(uN3, cell(p * 2.7 + 0.3)).a * 0.3 + texture(uN3, cell(p * 7.9)).g * 0.18 + texture(uN3, cell(vec3(p.y + p.z * 0.3, p.z - p.x * 0.3, p.x + p.y * 0.3) * 27.0)).a * 0.1; }
      void main(){
        #include <logdepthbuf_fragment>
        vec3 P = vP * uSc, N = normalize(vN), W = vW, Vw = normalize(cameraPosition - vW); vec2 aux = vAux;
        if (!gl_FrontFacing) N = -N;
        float h = relief(P); float e = 0.006;
        vec3 g = vec3(relief(P + vec3(e, 0.0, 0.0)), relief(P + vec3(0.0, e, 0.0)), relief(P + vec3(0.0, 0.0, e))) - h;
        g = normalize(vM[0]) * g.x + normalize(vM[1]) * g.y + normalize(vM[2]) * g.z;
        N = normalize(N - (g - N * dot(g, N)) * uBump * 9.0);
        float crev = mix(1.0, smoothstep(0.25, 0.62, h), ${(o.dirt === undefined ? 0.6 : o.dirt).toFixed(2)}) * aux.y;
        vec3 alb = mix(uB, uA, smoothstep(0.25, 0.8, h + (texture(uN3, P * 0.31).r - 0.5) * 0.8));
        ${o.albedo || ''}
        float nl = max(dot(N, uSunDir), 0.0);
        vec3 L = uSunI / PI * vec3(1.0, 0.95, 0.88) * nl * smoothstep(0.0, 0.5, aux.y);
        vec3 tg = uGlowW - W; float gd = length(tg); tg /= gd;
        L += uGlowC * (max(dot(N, tg), 0.0) * 0.8 + 0.2) / (1.0 + gd * gd / (uGlowR * uGlowR));
        L += uAmb * (0.55 + 0.45 * N.y);
        vec3 col = alb * L * (0.25 + 0.75 * crev);
        col += uRimC * pow(1.0 - max(dot(N, Vw), 0.0), 4.0) * (0.35 + 0.65 * aux.y);
        ${o.extra || ''}
        gl_FragColor = vec4(${o.ground ? 'col' : 'col * uSpaceK'}, 1.0);
      }`,
  });
  return m;
}

const quadG = new THREE.PlaneGeometry(2, 2);
// A soft light that always faces the pilot. GLSL `body` sets vec3 c from vec2 q (-1..1), float r.
export function halo(radius, body, u = {}, order = 6) {
  const m = new THREE.Mesh(quadG, new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: Object.assign(uni({ uR: radius }), u),
    vertexShader: `#include <common>\n${LOGV}\nuniform float uR; varying vec2 vQ; varying float vF; void main(){ vQ = position.xy; vec4 mv = modelViewMatrix * vec4(0.0, 0.0, 0.0, 1.0); vF = smoothstep(0.12, 0.75, length(mv.xyz) / uR); mv.xy += position.xy * uR; gl_Position = projectionMatrix * mv;\n#include <logdepthbuf_vertex>\n#ifdef USE_LOGDEPTHBUF_EXT\nvFragDepth = 1.0 + max(1.0, gl_Position.w - uR * 0.8);\n#endif\n}`,
    fragmentShader: `${HEAD}\nuniform float uR; varying vec2 vQ; varying float vF; ${u.head || ''} void main(){\n#include <logdepthbuf_fragment>\nvec2 q = vQ; float r = length(q); if (r > 1.0) discard; vec3 c = vec3(0.0); ${body} gl_FragColor = vec4(c * uSpaceK * vF, 1.0); }`,
  }));
  m.frustumCulled = false; m.renderOrder = order; return m;
}
// Soft round motes: positions Float32Array xyz, data Float32Array (size in metres, brightness, hue 0..1, phase).
export function motes(pos, dat, o = {}) {
  const g = geo({ position: [pos, 3], dat: [dat, 4] });
  const m = new THREE.Points(g, new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: o.blending || THREE.AdditiveBlending,
    uniforms: Object.assign(uni({ uC0: new THREE.Color(...o.c0), uC1: new THREE.Color(...o.c1), uSoft: o.soft || 2, uNear: o.near || 40 }), o.uniforms || {}),
    vertexShader: `#include <common>\n${LOGV}\nattribute vec4 dat; uniform float uPix, uTime, uNear, uSpaceK; uniform vec3 uC0, uC1; varying vec3 vC; ${o.vhead || ''}
      void main(){ vec3 p = position; float k = 1.0; ${o.vert || ''} vec4 mv = modelViewMatrix * vec4(p, 1.0); gl_Position = projectionMatrix * mv; float d = length(mv.xyz);
        float s = dat.x / d / uPix; gl_PointSize = clamp(s, 1.6, 420.0); k *= min(1.0, s * s / 2.56 + ${(o.floor || 0).toFixed(3)}) * smoothstep(uNear, uNear * 6.0, d);
        vC = mix(uC0, uC1, dat.z) * dat.y * k * uSpaceK; if (k < 0.002) gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
        #include <logdepthbuf_vertex>
      }`,
    fragmentShader: `#include <common>\n${LOGF}\nuniform float uSoft; varying vec3 vC; void main(){\n#include <logdepthbuf_fragment>\nfloat r = length(gl_PointCoord - 0.5) * 2.0; float a = pow(max(0.0, 1.0 - r), uSoft); if (a < 0.004) discard; gl_FragColor = vec4(vC * a, 1.0); }`,
  }));
  m.renderOrder = 7; m.frustumCulled = false; return m;
}
