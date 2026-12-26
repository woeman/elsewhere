// Watch me play: richer looks for the camera. Loaded only by watch-run.js, so ordinary play is unchanged.
// Everything here is drawn in code: no downloads. It dresses what art.js and world.js have already built.
import * as THREE from 'three';
import { LOOKS } from './art.js';
import { rng, makeNoise, smooth, clamp } from './noise.js';

const V3 = THREE.Vector3, C = (h) => new THREE.Color(h);
export const shared = { uTime: { value: 0 }, uGust: { value: 1 } };

// Light and colour for each place, for the watched ride only.
export const MOOD = {
  ford: { sun: 5.2, hemi: 2.0, sunC: '#ffdfb0', dir: [-0.62, 0.34, 0.45], fog: '#a9b9c4', fogD: 0.0013, zen: '#2f5f96', mid: '#8fb0c8', hor: '#e9dcc0', cloudLit: '#fff3dc', cloudDark: '#7a8794', cover: 0.5, exp: 1.0, sat: 1.12, tint: [1.0, 1.0, 1.02] },
  longbow: { sun: 4.4, hemi: 2.0, sunC: '#ffc987', dir: [0.7, 0.24, 0.35], fog: '#bcab94', fogD: 0.0018, zen: '#5d7088', mid: '#a9aaa4', hor: '#f0d3a0', cloudLit: '#ffe3b8', cloudDark: '#726c6c', cover: 0.64, exp: 1.02, sat: 1.16, tint: [1.03, 1.0, 0.95] },
  steppe: { sun: 5.6, hemi: 1.7, sunC: '#ffbd72', dir: [-0.78, 0.17, 0.3], fog: '#d0a48e', fogD: 0.00062, zen: '#24509a', mid: '#a99cb4', hor: '#ffb672', cloudLit: '#ffcf98', cloudDark: '#80657c', cover: 0.5, exp: 0.95, sat: 1.08, tint: [1.02, 0.99, 0.98] },
  pass: { sun: 3.4, hemi: 3.6, sunC: '#ff8f58', dir: [0.34, 0.13, -0.9], fog: '#474b74', fogD: 0.0017, zen: '#0b1230', mid: '#3a3564', hor: '#e0703c', cloudLit: '#ff9a62', cloudDark: '#262845', cover: 0.46, exp: 1.45, sat: 1.12, tint: [1.0, 0.98, 1.06], night: 1 },
};

const NOISE = `
float wh(vec2 p){ p = fract(p * vec2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x * 7.13); }
float wn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
  return mix(mix(wh(i), wh(i+vec2(1,0)), f.x), mix(wh(i+vec2(0,1)), wh(i+vec2(1,1)), f.x), f.y); }
float wf(vec2 p){ float s=0.0,a=0.5; for(int i=0;i<4;i++){ s+=a*wn(p); p=mat2(1.6,1.2,-1.2,1.6)*p; a*=0.5; } return s/0.9375; }`;
const BUMP = `
vec3 wBump(vec3 N, vec3 p, float h){ vec3 sx=dFdx(p), sy=dFdy(p); vec3 r1=cross(sy,N), r2=cross(N,sx); float det=dot(sx,r1);
  vec2 dh=vec2(dFdx(h),dFdy(h)); vec3 g=sign(det)*(dh.x*r1+dh.y*r2); return normalize(abs(det)*N - g + N*1e-7); }`;

// Haze that thins with height, so far peaks keep their snow and rock instead of becoming paper cut-outs.
export function hazeEverywhere() {
  const K = THREE.ShaderChunk;
  K.fog_pars_vertex = '#ifdef USE_FOG\n varying float vFogDepth; varying float vFogY;\n#endif\n';
  K.fog_vertex = '#ifdef USE_FOG\n vFogDepth = -mvPosition.z; vFogY = (inverse(viewMatrix) * mvPosition).y;\n#endif\n';
  K.fog_pars_fragment = '#ifdef USE_FOG\n uniform vec3 fogColor; varying float vFogDepth; varying float vFogY; uniform float fogDensity;\n#endif\n';
  K.fog_fragment = `#ifdef USE_FOG
    float hazeT = 1.0 - exp(-pow(fogDensity * vFogDepth, 1.35));
    hazeT *= mix(0.46, 0.93, exp(-max(vFogY, 0.0) * 0.0048));
    gl_FragColor.rgb = mix(gl_FragColor.rgb, fogColor, clamp(hazeT, 0.0, 1.0));
  #endif`;
}

// World-space detail for the big surfaces (ground, rock, stone wall).
function detail(mat, kind, wet = 0, sky = '#9fb4c8') {
  mat.onBeforeCompile = (s) => {
    s.uniforms.uSkyC = { value: C(sky) };
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP; varying vec3 vWN;')
      .replace('#include <fog_vertex>', `#include <fog_vertex>
        vec4 wpD = vec4(transformed, 1.0); vec3 wnD = objectNormal;
        #ifdef USE_INSTANCING
          wpD = instanceMatrix * wpD; wnD = mat3(instanceMatrix) * wnD;
        #endif
        vWP = (modelMatrix * wpD).xyz; vWN = normalize(mat3(modelMatrix) * wnD);`);
    let col = '', bump = '';
    if (kind === 'ground') {
      col = `
        float dst = length(vViewPosition); vec2 q = vWP.xz;
        float na = wf(q * 0.85), nb = wf(q * 0.09 + 7.0), nc = wn(q * 5.0), nd = wf(q * 0.021 + 3.0);
        float slope = 1.0 - normalize(vWN).y;
        float nearK = 1.0 - smoothstep(60.0, 260.0, dst);
        diffuseColor.rgb *= mix(1.0, 0.62 + 0.5 * na + 0.26 * nc, 0.45 + 0.55 * nearK) * (0.74 + 0.52 * nb);
        diffuseColor.rgb = mix(diffuseColor.rgb, diffuseColor.rgb * vec3(1.22, 1.06, 0.7), smoothstep(0.45, 0.8, nd) * 0.55);
        float strata = wf(vec2(vWP.y * 0.22 + wn(q * 0.05) * 3.0, (q.x + q.y) * 0.02));
        float rk = smoothstep(0.2, 0.36, slope + (wf(q * 0.06) - 0.5) * 0.22);
        vec3 rockC = mix(vec3(0.115, 0.11, 0.112), vec3(0.31, 0.29, 0.275), strata * 0.65 + 0.35 * wf(vec2(q.x + q.y, vWP.y) * 0.35));
        float snowy = smoothstep(0.42, 0.62, min(diffuseColor.b, diffuseColor.g) * 1.15);
        diffuseColor.rgb = mix(diffuseColor.rgb, rockC, rk * (1.0 - 0.75 * snowy));
        float mudK = smoothstep(0.012, 0.045, diffuseColor.r - diffuseColor.g) * (1.0 - rk);
        float pud = ${wet.toFixed(2)} * mudK * smoothstep(0.6, 0.66, wf(q * 0.21 + 11.0)) * (1.0 - smoothstep(90.0, 200.0, dst));
        diffuseColor.rgb *= 1.0 - 0.62 * pud;`;
      bump = `
        float hb = (na * 0.34 + nc * 0.05) * (1.0 - pud) * nearK + (strata * 1.8 + wf(vec2(q.x - q.y, vWP.y) * 0.3) * 1.2) * rk;
        normal = wBump(normal, -vViewPosition, hb);
        float frD = pow(1.0 - clamp(dot(normal, normalize(vViewPosition)), 0.0, 1.0), 3.0);
        totalEmissiveRadiance += uSkyC * pud * (0.08 + 0.75 * frD);`;
    } else if (kind === 'rock') {
      col = `
        vec3 w = abs(normalize(vWN)); vec2 q = w.y > 0.6 ? vWP.xz : vec2(vWP.x + vWP.z, vWP.y);
        float na = wf(q * 1.4), nb = wf(q * 0.4 + 5.0); float slope = 0.0;
        diffuseColor.rgb *= 0.45 + 0.8 * na;
        diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.12, 0.15, 0.06), smoothstep(0.5, 0.95, vWN.y) * smoothstep(0.42, 0.62, nb) * 0.7);`;
      bump = 'normal = wBump(normal, -vViewPosition, na * 0.3);';
    } else if (kind === 'stone') {
      col = `
        vec3 w = abs(normalize(vWN)); vec2 q = w.y > 0.7 ? vWP.xz : vec2(w.x > w.z ? vWP.z : vWP.x, vWP.y);
        float row = floor(q.y / 0.85); vec2 b = vec2(q.x / 1.7 + (mod(row, 2.0) * 0.5) + wh(vec2(row, 3.0)) * 0.3, q.y / 0.85);
        vec2 id = floor(b), fr = fract(b); float tone = wh(id + 17.0);
        float edge = min(min(fr.x, 1.0 - fr.x) * 1.7, min(fr.y, 1.0 - fr.y) * 0.85);
        float far = smoothstep(120.0, 320.0, length(vViewPosition));
        float joint = mix(smoothstep(0.02, 0.075, edge + (wn(q * 6.0) - 0.5) * 0.05), 0.9, far);
        float na = wf(q * 1.6), nb = wf(q * 0.12 + 4.0);
        diffuseColor.rgb = mix(vec3(0.16, 0.155, 0.175), vec3(0.36, 0.33, 0.33), tone * 0.55 + na * 0.45) * (0.4 + 0.6 * joint) * (0.62 + 0.7 * nb);
        diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.62, 0.66, 0.76), smoothstep(0.6, 0.9, vWN.y) * smoothstep(0.35, 0.55, nb + na * 0.3) * 0.75);
        diffuseColor.rgb *= 1.0 - 0.45 * smoothstep(0.55, 0.8, wf(vec2(q.x * 0.9, q.y * 0.07)));`;
      bump = 'normal = wBump(normal, -vViewPosition, (joint * 0.12 + na * 0.09) * (1.0 - far));';
    }
    s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP; varying vec3 vWN; uniform vec3 uSkyC;\n' + NOISE + BUMP)
      .replace('#include <color_fragment>', '#include <color_fragment>\n' + col)
      .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n' + bump);
  };
  mat.customProgramCacheKey = () => 'wd-' + kind + wet;
  mat.needsUpdate = true;
  return mat;
}

// ------------------------------------------------------------------ mountains
// Loose rock slides off anything too steep: the needles become ridges, buttresses and scree.
function weather(H, w, h, cell, limit, rounds, keep, blur = 3) {
  for (let b = 0; b < blur; b++) { const S = H.slice(); for (let j = 1; j < h - 1; j++) for (let i = 1; i < w - 1; i++) { const k = j * w + i; if (keep && keep[k]) continue; H[k] = S[k] * 0.36 + (S[k - 1] + S[k + 1] + S[k - w] + S[k + w]) * 0.16; } }
  const N = [-1, 1, -w, w, -w - 1, w + 1, -w + 1, w - 1];
  for (let r = 0; r < rounds; r++) {
    const fwd = r & 1;
    for (let jj = 1; jj < h - 1; jj++) { const j = fwd ? jj : h - 1 - jj; for (let ii = 1; ii < w - 1; ii++) {
      const i = fwd ? ii : w - 1 - ii, k = j * w + i; if (keep && keep[k]) continue;
      let best = 0, bk = -1; const c = H[k];
      for (let n = 0; n < 8; n++) { const d = (c - H[k + N[n]]) - limit * cell * (n > 3 ? 1.41 : 1); if (d > best) { best = d; bk = k + N[n]; } }
      if (bk >= 0) { H[k] -= best * 0.5; if (!keep || !keep[bk]) H[bk] += best * 0.42; }
    } }
  }
  // the outermost rows and columns were never touched above
  for (let j = 0; j < h; j++) { H[j * w] = H[j * w + 1]; H[j * w + w - 1] = H[j * w + w - 2]; } for (let i = 0; i < w; i++) { H[i] = H[w + i]; H[(h - 1) * w + i] = H[(h - 2) * w + i]; }
}
// Palettes nudged for the lens: snow on the pass, silver in the steppe grass, less orange in the mud.
if (window.Watch) {
  Object.assign(LOOKS.pass.ground, { grass: '#8d96a8', dry: '#767c8c', mud: '#54484c', accent: '#9aa6bb' });
  Object.assign(LOOKS.steppe.ground, { grass: '#858a52', dry: '#ab9a6a', accent: '#6f8350', mud: '#7a6750' });
  Object.assign(LOOKS.longbow.ground, { mud: '#4a3c30', dry: '#877a4a', accent: '#7f5f33', grass: '#5f6e3a' });
  Object.assign(LOOKS.ford.ground, { accent: '#54404f', grass: '#567238' });
}
export function shape(world) {
  const f = world.f, n = world.n, H = world.H, keep = new Uint8Array(n * n), cell = f.size / f.res;
  const play = { ford: 330, longbow: 430, steppe: 800, pass: 0, home: 200 }[f.id];
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
    const x = -f.size / 2 + i * cell, z = -f.size / 2 + j * cell;
    if (f.id === 'pass' ? Math.abs(x - 40 * Math.sin(z / 260) * smooth(60, 250, Math.abs(z))) < 82 : Math.hypot(x, z) < play) keep[j * n + i] = 1;
  }
  weather(H, n, n, cell, f.id === 'pass' ? 1.35 : 0.75, 60, keep, 7);
}
function farRange(world, look, mood) {
  const f = world.f, nz = makeNoise(77 + f.id.length), S = f.size;
  const inner = S * 0.455, outer = S * 2.7, A = 420, R = 46;
  const tall = { steppe: 1.15, ford: 0.95, longbow: 0.62, pass: 1.25, home: 0.5 }[f.id];
  const H = new Float32Array((A + 1) * (R + 1)), pos = [], idx = [], rad = (r) => inner + (outer - inner) * Math.pow(r / R, 1.5);
  for (let r = 0; r <= R; r++) for (let a = 0; a <= A; a++) {
    const th = (a % A) / A * Math.PI * 2, rr = rad(r), x = Math.cos(th) * rr, z = Math.sin(th) * rr;
    const wx = x + nz.fbm(x / 900, z / 900, 3) * 260, wz = z + nz.fbm(x / 900 + 9, z / 900, 3) * 260;
    const t = smooth(inner, inner + S * 0.75, rr);
    const big = nz.ridge(wx / 1500, wz / 1500, 6), mass = 0.5 + 0.5 * nz.fbm(x / 2400 + 4, z / 2400, 2);
    H[r * (A + 1) + a] = -46 + t * (70 + big * mass * 1150 * tall + nz.fbm(x / 160, z / 160, 4) * 26);
  }
  weather(H, A + 1, R + 1, 40, 0.75, 110, null, 9);
  for (let r = 0; r <= R; r++) { const q = r * (A + 1), m = (H[q + 1] + H[q + A - 1]) / 2; H[q] = H[q + A] = m; H[q + 1] = (H[q + 2] + m) / 2; H[q + A - 1] = (H[q + A - 2] + m) / 2; for (let a = 0; a <= A; a++) { const th = a / A * Math.PI * 2, rr = rad(r); pos.push(Math.cos(th) * rr, H[r * (A + 1) + a], Math.sin(th) * rr); } }
  for (let r = 0; r < R; r++) for (let a = 0; a < A; a++) { const k = r * (A + 1) + a; idx.push(k, k + 1, k + A + 1, k + 1, k + A + 2, k + A + 1); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals();
  const N = g.attributes.normal, col = new Float32Array(N.count * 3), c = new THREE.Color();
  const low = C(look.ground.grass).multiplyScalar(0.75), rock = C('#6b6866'), snow = C('#eef2f8');
  const line = { steppe: 430, ford: 330, longbow: 330, pass: 190, home: 300 }[f.id];
  for (let i = 0; i < N.count; i++) {
    if (N.getY(i) < 0) { N.setXYZ(i, -N.getX(i), -N.getY(i), -N.getZ(i)); }
    const x = pos[i * 3], y = pos[i * 3 + 1], z = pos[i * 3 + 2], up = N.getY(i);
    c.copy(low).lerp(rock, smooth(60, 200, y + nz.fbm(x / 120, z / 120, 3) * 70)).lerp(snow, smooth(line - 40, line + 90, y + nz.fbm(x / 90, z / 90, 3) * 110) * smooth(0.45, 0.74, up));
    c.toArray(col, i * 3);
  }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  const m = new THREE.Mesh(g, detail(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 1, side: THREE.DoubleSide }), 'ground'));
  m.position.y = -0.5; m.renderOrder = -0.5; return m;
}

// ------------------------------------------------------------------ sky
function sky(world, mood) {
  const m = world.sky.material, u = m.uniforms;
  world.sunDir.set(...mood.dir).normalize();
  Object.assign(u, { uMid: { value: C(mood.mid) }, uLit: { value: C(mood.cloudLit) }, uDark: { value: C(mood.cloudDark) }, uCover: { value: mood.cover } });
  u.uZen.value.set(mood.zen); u.uHor.value.set(mood.hor); u.uSun.value.set(mood.sunC); u.uNight.value = mood.night || 0;
  m.fragmentShader = `uniform vec3 uZen, uMid, uHor, uSun, uSunDir, uLit, uDark; uniform float uTime, uFlash, uNight, uCover; varying vec3 vDir;
    ${NOISE}
    float cl(vec2 p){ float s=0.0,a=0.52; for(int i=0;i<6;i++){ s+=a*wn(p); p=mat2(1.6,1.2,-1.2,1.6)*p+0.7; a*=0.5; } return s; }
    void main(){
      vec3 d = normalize(vDir); float e = max(d.y, 0.0), sd = max(dot(d, uSunDir), 0.0);
      vec3 col = mix(uHor, uMid, smoothstep(0.0, 0.2, e)); col = mix(col, uZen, smoothstep(0.1, 0.75, e));
      float side = 0.5 + 0.5 * dot(normalize(d.xz + 1e-4), normalize(uSunDir.xz));
      col = mix(col, uMid * 0.8 + uZen * 0.25, (1.0 - side) * 0.55 * (1.0 - smoothstep(0.0, 0.5, e)));
      col += uSun * (pow(sd, 5.0) * 0.28 + pow(sd, 48.0) * 0.8 + smoothstep(0.99955, 0.9998, sd) * 9.0);
      if (uNight > 0.5) {
        vec3 sp = d * 210.0; vec2 sc = floor(vec2(atan(d.z, d.x) * 260.0, d.y * 260.0)); float st = wh(sc + 3.7);
        float tw = 0.6 + 0.4 * sin(uTime * (2.0 + st * 3.0) + st * 90.0);
        vec2 sf = fract(vec2(atan(d.z, d.x) * 260.0, d.y * 260.0)) - 0.5;
        col += step(0.983, st) * smoothstep(0.32, 0.0, length(sf)) * smoothstep(0.16, 0.5, d.y) * tw * 1.3;
        // a curtain of northern light over the dark side of the pass
        float az = atan(d.x, d.z); float cu = wf(vec2(az * 2.6 + uTime * 0.012, 2.0 + uTime * 0.02));
        float base = 0.3 + 0.16 * sin(az * 1.7 + uTime * 0.03) + 0.12 * cu; float up = (d.y - base) / 0.34;
        float ray = 0.55 + 0.45 * wn(vec2(az * 46.0 + cu * 9.0, uTime * 0.25));
        float au = smoothstep(0.0, 0.12, up) * exp(-max(up, 0.0) * 2.6) * ray * smoothstep(0.35, 0.7, cu);
        col += mix(vec3(0.1, 0.95, 0.55), vec3(0.45, 0.2, 0.9), smoothstep(0.1, 0.8, up)) * au * 0.62 * smoothstep(-0.1, 0.9, 1.0 - side + 0.25);
      }
      vec2 cp = d.xz / (e + 0.16) * 1.15 + vec2(uTime * 0.006, uTime * 0.003);
      float den = cl(cp), lit = cl(cp + uSunDir.xz * 0.16);
      float c = smoothstep(1.0 - uCover, 1.28 - uCover, den);
      float shade = clamp(0.55 + (den - lit) * 3.4, 0.0, 1.0);
      vec3 cc = mix(uDark, uLit, shade) + uSun * pow(sd, 6.0) * 0.6 * (1.0 - c * 0.6);
      cc = mix(cc, uHor, (1.0 - smoothstep(0.02, 0.3, e)) * 0.55);
      col = mix(col, cc, c * smoothstep(0.0, 0.12, d.y) * 0.93);
      // high thin cloud
      float hi = smoothstep(0.5, 0.95, wf(vec2(cp.x * 0.5 + cp.y * 0.2, cp.y * 2.4) + 20.0)); col = mix(col, uLit, hi * 0.2 * smoothstep(0.1, 0.4, e) * (1.0 - c));
      col = mix(col, uHor * 0.8, smoothstep(0.02, -0.1, d.y));
      col += vec3(0.75, 0.85, 1.0) * uFlash * (0.4 + 0.9 * c);
      gl_FragColor = vec4(max(col, 0.0), 1.0);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
    }`;
  m.needsUpdate = true;
}

// ------------------------------------------------------------------ grass, heather and flowers
function meadow(world, look, mood, small) {
  const n = world.n, col = world.terrain.geometry.attributes.color.array, t = new Float32Array(n * n * 4);
  for (let i = 0; i < n * n; i++) { t[i * 4] = col[i * 3]; t[i * 4 + 1] = col[i * 3 + 1]; t[i * 4 + 2] = col[i * 3 + 2]; t[i * 4 + 3] = 1; }
  const cTex = new THREE.DataTexture(t, n, n, THREE.RGBAFormat, THREE.FloatType); cTex.magFilter = cTex.minFilter = THREE.LinearFilter; cTex.needsUpdate = true;
  world.wTex = cTex;
  const old = world.grassMat.uniforms, id = world.f.id;
  const tall = { ford: 0.8, longbow: 0.72, steppe: 1.05, pass: 0.3, home: 0.6 }[id];
  const flower = { ford: ['#8a4a8f', '#c07ac4'], longbow: ['#c9a24a', '#e0c070'], steppe: ['#cdb98a', '#e6d6ae'], pass: ['#8a8f9a', '#c0c6d2'], home: ['#e8d060', '#ffffff'] }[id];
  const make = (count, W, geo, o) => {
    const g = new THREE.InstancedBufferGeometry(); for (const k in geo.attributes) g.setAttribute(k, geo.attributes[k]); g.setIndex(geo.index);
    g.instanceCount = count; const r = rng(o.seed), off = new Float32Array(count * 4);
    for (let i = 0; i < count; i++) { off[i * 4] = r() * W; off[i * 4 + 1] = r() * W; off[i * 4 + 2] = r() * 6.28; off[i * 4 + 3] = r(); }
    g.setAttribute('aOff', new THREE.InstancedBufferAttribute(off, 4));
    const m = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide, vertexColors: true });
    m.onBeforeCompile = (s) => {
      Object.assign(s.uniforms, { uH: old.uH, uC: { value: cTex }, uSize: old.uSize, uCam: old.uCam, uTime: shared.uTime, uPlayer: old.uPlayer, uW: { value: W }, uTall: { value: tall * o.tall }, uF1: { value: C(flower[0]) }, uF2: { value: C(flower[1]) }, uGust: shared.uGust });
      s.vertexShader = s.vertexShader.replace('#include <common>', `#include <common>
        uniform sampler2D uH, uC; uniform float uSize, uW, uTime, uTall, uGust; uniform vec3 uCam, uPlayer, uF1, uF2; attribute vec4 aOff;
        ${NOISE}`)
        .replace('#include <color_vertex>', '')
        .replace('#include <beginnormal_vertex>', 'vec3 objectNormal = normalize(vec3(0.0, 1.0, 0.0));')
        .replace('#include <begin_vertex>', `
          vec2 wp = uCam.xz + mod(aOff.xy - uCam.xz + uW * 0.5, uW) - uW * 0.5; vec2 guv = (wp / uSize + 0.5) * ${((n - 1) / n).toFixed(6)} + ${(0.5 / n).toFixed(6)};
          vec4 ht = texture2D(uH, guv); vec3 gc = texture2D(uC, guv).rgb; float d = length(wp - uCam.xz);
          float clump = wn(wp * 0.35), patchy = wn(wp * 0.06 + 5.0), rn = aOff.w;
          float fade = (1.0 - smoothstep(uW * 0.36, uW * 0.5, d)) * smoothstep(${o.from}, d);
          float amount = ${o.flower ? 'smoothstep(0.3, 0.75, ht.b * 0.9 + patchy * 0.55) * step(rn, 0.35 + ht.b)' : 'ht.g'};
          float hgt = (0.45 + 0.8 * rn) * (0.55 + 0.9 * clump) * amount * fade * uTall * smoothstep(1.2, 5.5, d);
          vec3 p = position; float cs = cos(aOff.z), sn = sin(aOff.z);
          p.xz *= ${o.wide} * step(0.02, hgt); p.y *= hgt; float bend = position.y * position.y * hgt;
          p = vec3(p.x * cs - p.z * sn, p.y, p.x * sn + p.z * cs);
          float gust = wn(wp * 0.028 - vec2(uTime * 0.42, uTime * 0.2)); 
          float lean = (0.12 + 0.75 * gust * gust * uGust) + 0.08 * sin(uTime * 2.6 + wp.x * 0.7 + rn * 6.0);
          p.x += lean * bend * 0.9; p.z += lean * bend * 0.4; p.y -= lean * lean * bend * 0.25;
          vec2 away = wp - uPlayer.xz; float pd = length(away);
          if (pd < 1.7) { p.xz += normalize(away + 0.001) * (1.7 - pd) * position.y * 0.55; p.y *= 0.35 + pd * 0.38; }
          vec3 transformed = vec3(wp.x, ht.r - 0.04, wp.y) + p;
          vec3 tip = gc * vec3(1.75, 1.6, 1.25) + vec3(0.03, 0.028, 0.0); tip = mix(tip, tip * vec3(1.28, 1.05, 0.7), patchy);
          vColor = mix(gc * (0.68 + 0.25 * clump), tip * (0.75 + 0.5 * rn) * (0.85 + 0.45 * gust), position.y);
          ${o.flower ? 'vColor = mix(vColor, mix(uF1, uF2, rn * 2.0), color.r);' : ''}`);
    };
    const vs = m.onBeforeCompile; m.onBeforeCompile = (s) => { vs(s); s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')); };
    m.customProgramCacheKey = () => 'wg' + o.seed + id;
    const mesh = new THREE.Mesh(g, m); mesh.frustumCulled = false; mesh.receiveShadow = true; world.root.add(mesh); return mesh;
  };
  const blade = new THREE.BufferGeometry();
  const bp = [], bc = [], bi = [];
  for (const [ox, oz, a, h] of [[0, 0, 0, 1], [0.07, 0.05, 1.4, 0.82], [-0.06, 0.06, 2.6, 0.9]]) {
    const b = bp.length / 3, ca = Math.cos(a), sa = Math.sin(a);
    for (const [x, y, z] of [[-0.015, 0, 0], [0.015, 0, 0], [-0.012, 0.5, 0.03], [0.012, 0.5, 0.03], [0, 1, 0.12]]) { bp.push(ox + x * ca - z * sa, y * h, oz + x * sa + z * ca); bc.push(0, 0, 0); }
    bi.push(b, b + 1, b + 2, b + 1, b + 3, b + 2, b + 2, b + 3, b + 4);
  }
  blade.setAttribute('position', new THREE.Float32BufferAttribute(bp, 3)); blade.setAttribute('color', new THREE.Float32BufferAttribute(bc, 3)); blade.setIndex(bi);
  const head = new THREE.BufferGeometry(); const hp = [], hc = [], hi = [];
  for (const a of [0, 1.57]) { const b = hp.length / 3, ca = Math.cos(a), sa = Math.sin(a); for (const [x, y, k] of [[-0.006, 0, 0], [0.006, 0, 0], [-0.022, 0.6, 1], [0.022, 0.6, 1], [-0.024, 0.82, 1], [0.024, 0.82, 1], [0, 1.08, 1]]) { hp.push(x * ca, y, x * sa); hc.push(k, k, k); } hi.push(b, b + 1, b + 2, b + 1, b + 3, b + 2, b + 2, b + 3, b + 4, b + 3, b + 5, b + 4, b + 4, b + 5, b + 6); }
  head.setAttribute('position', new THREE.Float32BufferAttribute(hp, 3)); head.setAttribute('color', new THREE.Float32BufferAttribute(hc, 3)); head.setIndex(hi);
  const k = small ? 0.45 : 1;
  world.grass.visible = false;
  make(Math.round(84000 * k), 72, blade, { seed: 9, tall: 1, wide: '1.0', from: '-1.0, 0.0' });
  make(Math.round(52000 * k), 320, blade, { seed: 10, tall: 1.15, wide: '(1.8 + d * 0.035)', from: '24.0, 40.0' });
  make(Math.round(34000 * k), 96, head, { seed: 11, tall: 0.8, wide: '1.1', from: '-1.0, 0.0', flower: 1 });
}

// ------------------------------------------------------------------ trees and rocks
class Mesher {
  constructor() { this.p = []; this.n = []; this.c = []; this.u = []; }
  tri(a, b, c, ca, cb, cc, na, nb, nc, ua = [0.02, 0.02], ub = ua, uc = ua) { this.p.push(...a, ...b, ...c); this.n.push(...na, ...nb, ...nc); this.c.push(...ca, ...cb, ...cc); this.u.push(...ua, ...ub, ...uc); }
  limb(a, b, ra, rb, col, seg = 6) {
    const A = new V3(...a), B = new V3(...b), d = B.clone().sub(A).normalize(), x = new V3(d.y, d.z, d.x).cross(d).normalize(), y = d.clone().cross(x);
    for (let i = 0; i < seg; i++) { const t0 = i / seg * 6.283, t1 = (i + 1) / seg * 6.283, n0 = x.clone().multiplyScalar(Math.cos(t0)).addScaledVector(y, Math.sin(t0)), n1 = x.clone().multiplyScalar(Math.cos(t1)).addScaledVector(y, Math.sin(t1));
      const p = (P, n, r) => P.clone().addScaledVector(n, r).toArray(); const a0 = p(A, n0, ra), a1 = p(A, n1, ra), b0 = p(B, n0, rb), b1 = p(B, n1, rb), N0 = n0.toArray(), N1 = n1.toArray();
      this.tri(a0, a1, b0, col, col, col, N0, N1, N0); this.tri(a1, b1, b0, col, col, col, N1, N1, N0); }
  }
  build() { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(this.u, 2)); g.computeBoundingSphere(); return g; }
}
function boughTexture() {
  const c = document.createElement('canvas'); c.width = 128; c.height = 128; const x = c.getContext('2d'), r = rng(12); x.lineCap = 'round';
  const twig = (x0, y0, a, len, w) => { const x1 = x0 + Math.cos(a) * len, y1 = y0 + Math.sin(a) * len; x.strokeStyle = '#6b5a48'; x.lineWidth = w; x.beginPath(); x.moveTo(x0, y0); x.lineTo(x1, y1); x.stroke();
    const n = Math.round(len / 1.5); for (let i = 0; i <= n; i++) { const u = i / n, px = x0 + (x1 - x0) * u, py = y0 + (y1 - y0) * u; for (const s of [-1, 1]) { const l = Math.round(120 + r() * 135); x.strokeStyle = `rgb(${l},${l},${l})`; x.lineWidth = 1.7; const b = a + s * (0.75 + r() * 0.35), q = 6.5 * (1 - u * 0.35); x.beginPath(); x.moveTo(px, py); x.lineTo(px + Math.cos(b) * q, py + Math.sin(b) * q); x.stroke(); } } };
  twig(8, 64, 0, 112, 3); for (let i = 0; i < 9; i++) { const u = i / 9, px = 16 + u * 88, l = 46 * Math.pow(1 - u, 0.75) + 9; twig(px, 64, 0.85, l, 1.6); twig(px, 64, -0.85, l, 1.6); }
  x.fillStyle = '#fff'; x.fillRect(0, 118, 10, 10);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
let boughTex = null;
function pine(v, frost) {
  const M = new Mesher(), r = rng(50 + v), H = 9.5 + v * 1.6, tiers = 12;
  M.limb([0, -0.4, 0], [0, H * 0.55, 0], 0.22, 0.12, C('#4a382a').toArray(), 6); M.limb([0, H * 0.55, 0], [0, H * 0.99, 0], 0.12, 0.02, C('#4a382a').toArray(), 5);
  const dark = C(['#1d3524', '#223a22', '#263a26'][v]), tip = C(['#5b8550', '#6b8c4e', '#5f8a5e'][v]), snow = C('#dbe5f2');
  for (let t = 0; t < tiers; t++) {
    const k = t / (tiers - 1), y = H * (0.13 + 0.83 * k), R = (2.75 - 2.35 * Math.pow(k, 0.85)) * (0.88 + r() * 0.24), n = k > 0.8 ? 5 : 8, off = r() * 6;
    for (let i = 0; i < n; i++) {
      const a = off + i / n * 6.283 + (r() - 0.5) * 0.3, L = R * (0.82 + r() * 0.36), dr = 0.32 + r() * 0.22 - k * 0.35, w = L * 0.44 + 0.12, y0 = y + (r() - 0.5) * 0.3, ca = Math.cos(a), sa = Math.sin(a), tw = (r() - 0.5) * 0.5;
      const at = (u, s) => [ca * L * u - sa * w * s, y0 - dr * L * u * u + Math.abs(s) * -0.14 * w + s * tw * w * 0.6, sa * L * u + ca * w * s];
      const n0 = [ca * 0.35, 0.93, sa * 0.35], n1 = [ca * 0.75, 0.66, sa * 0.75], c0 = dark.clone().toArray(), c1 = dark.clone().lerp(tip, 0.75 + r() * 0.25); if (frost) c1.lerp(snow, 0.3 + r() * 0.35); const c2 = c1.toArray();
      for (const s of [-1, 1]) { const A = at(0, 0), D = at(1, 0), E = at(1, s), B = at(0, s), v0 = 0.5, v1 = 0.5 + s * 0.5; M.tri(A, D, E, c0, c2, c2, n0, n1, n1, [0.06, v0], [1, v0], [1, v1]); M.tri(A, E, B, c0, c2, c0, n0, n1, n0, [0.06, v0], [1, v1], [0.06, v1]); }
    }
  }
  return M.build();
}
function leafTexture() {
  const c = document.createElement('canvas'); c.width = c.height = 128; const x = c.getContext('2d'), r = rng(31);
  for (let i = 0; i < 62; i++) { const a = r() * 6.28, d = Math.sqrt(r()) * 50, px = 66 + Math.cos(a) * d, py = 66 + Math.sin(a) * d, s = 0.62 + r() * 0.38, l = Math.round(165 + r() * 90);
    x.save(); x.translate(px, py); x.rotate(r() * 6.28); x.scale(s, s); x.fillStyle = `rgb(${l},${l},${l})`; x.beginPath(); x.moveTo(0, -11); x.quadraticCurveTo(9, -3, 0, 12); x.quadraticCurveTo(-9, -3, 0, -11); x.fill(); x.restore(); }
  x.fillStyle = '#fff'; x.fillRect(0, 118, 10, 10);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
let leafTex = null;
function broadleaf(v) {
  const M = new Mesher(), r = rng(80 + v), bark = C(['#4a3a2e', '#574a3e', '#3f3228'][v]).toArray();
  const pal = [['#c2521c', '#e08a2c', '#8f2f16'], ['#d9a52e', '#efc958', '#a8701e'], ['#a4461f', '#cf7a2a', '#6f3a1a']][v].map(C);
  const H = 3.4 + v * 0.5; M.limb([0, -0.4, 0], [0.1, H, 0.05], 0.34, 0.2, bark, 7);
  const blobs = [[0, H + 2.3, 0, 1.9]]; const nb = 6;
  for (let i = 0; i < nb; i++) { const a = i / nb * 6.283 + r(), l = 1.7 + r() * 0.9, y = H + 0.5 + r() * 2; const e = [Math.cos(a) * l, y, Math.sin(a) * l]; M.limb([0.05, H - 0.9 + r() * 0.8, 0], e, 0.13, 0.05, bark, 4); blobs.push([...e, 1.25 + r() * 0.55]); }
  const mid = new V3(0, H + 1.5, 0);
  for (const [bx, by, bz, br] of blobs) for (let i = 0; i < Math.round(br * 9); i++) {
    const d = new V3(r() - 0.5, r() - 0.42, r() - 0.5).normalize(), p = new V3(bx, by, bz).addScaledVector(d, br * (0.55 + r() * 0.45));
    const s = 0.72 + r() * 0.5, q = new THREE.Quaternion().setFromEuler(new THREE.Euler(r() * 6, r() * 6, r() * 6)), ux = new V3(s, 0, 0).applyQuaternion(q), uy = new V3(0, s, 0).applyQuaternion(q);
    const n = p.clone().sub(mid).normalize().multiplyScalar(0.75).add(d.multiplyScalar(0.35)).add(new V3(0, 0.25, 0)).normalize().toArray();
    const depth = clamp((p.y - H) / 4.4, 0, 1), c = pal[(r() * 3) | 0].clone().multiplyScalar(0.5 + 0.65 * depth + r() * 0.12).toArray();
    const P = (a, b) => p.clone().addScaledVector(ux, a).addScaledVector(uy, b).toArray();
    const A = P(-1, -1), B = P(1, -1), D = P(1, 1), E = P(-1, 1);
    M.tri(A, B, D, c, c, c, n, n, n, [0.03, 0], [1, 0], [1, 1]); M.tri(A, D, E, c, c, c, n, n, n, [0.03, 0], [1, 1], [0.03, 1]);
  }
  return M.build();
}
function boulder(seed) {
  const g = new THREE.IcosahedronGeometry(1, 3), p = g.attributes.position, nz = makeNoise(seed), cut = []; const r = rng(seed * 7);
  for (let i = 0; i < 9; i++) cut.push(new V3(r() - 0.5, r() - 0.3, r() - 0.5).normalize().multiplyScalar(0.72 + r() * 0.2));
  const v = new V3(), c = new Float32Array(p.count * 3);
  for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); for (const k of cut) { const L = k.length(), d = v.dot(k) / L - L; if (d > 0) v.addScaledVector(k, -d / L * 0.92); }
    const f = 1 + nz.fbm(v.x * 2 + v.y, v.z * 2 - v.y, 3) * 0.1; p.setXYZ(i, v.x * 1.35 * f, v.y * 0.85 * f, v.z * f); c.fill(0.27, i * 3, i * 3 + 3); }
  g.setAttribute('color', new THREE.BufferAttribute(c, 3)); g.computeVertexNormals();
  // smooth normals across the split vertices, then lean them back to the faces a little
  return g;
}
function plant(world, look, id) {
  leafTex ||= leafTexture();
  for (const m of world.root.children) {
    const k = m.userData.kind; if (!k) continue; let g = null, mat = null;
    if (k === 'tree') {
      if (look.trees === 'autumn') {
        g = broadleaf(m.userData.v); mat = new THREE.MeshLambertMaterial({ vertexColors: true, map: leafTex, alphaTest: 0.42, side: THREE.DoubleSide });
        mat.onBeforeCompile = (s) => { s.uniforms.uTime = shared.uTime; s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')).replace('#include <map_fragment>', '#include <map_fragment>\n diffuseColor.a *= 1.0 + 0.6 * smoothstep(40.0, 200.0, length(vViewPosition));');
          s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nuniform float uTime;').replace('#include <begin_vertex>', '#include <begin_vertex>\n float wo = instanceMatrix[3][0]; transformed.xz += vec2(sin(uTime * 1.3 + wo + position.y), cos(uTime * 1.1 + wo * 1.7 + position.x)) * 0.05 * max(0.0, position.y - 2.0) * 0.5;'); };
      } else { boughTex ||= boughTexture(); g = pine(m.userData.v, id === 'pass'); mat = new THREE.MeshLambertMaterial({ vertexColors: true, map: boughTex, alphaTest: 0.36, side: THREE.DoubleSide });
        mat.onBeforeCompile = (s) => { s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')).replace('#include <map_fragment>', '#include <map_fragment>\n diffuseColor.a *= 1.0 + 1.1 * smoothstep(30.0, 180.0, length(vViewPosition));'); }; }
    } else if (k === 'rock') { g = boulder(3); mat = detail(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95 }), 'rock'); }
    else if (k === 'bush') { m.visible = false; continue; }
    if (g) { m.geometry.dispose(); m.geometry = g; m.material.dispose(); m.material = mat; }
  }
}

// ------------------------------------------------------------------ water
function river(world, mood) {
  if (!world.water) return;
  const m = new THREE.ShaderMaterial({
    transparent: true, fog: true,
    uniforms: THREE.UniformsUtils.merge([THREE.UniformsLib.fog, { uSize: { value: world.f.size }, uLevel: { value: world.f.water }, uDeep: { value: C('#16303a') }, uShal: { value: C('#4d6a66') }, uSkyL: { value: C(mood.hor) }, uSkyH: { value: C(mood.zen).lerp(C(mood.cloudLit), 0.42) }, uSunC: { value: C(mood.sunC).multiplyScalar(mood.sun) }, uSunD: { value: world.sunDir.clone() } }]),
    vertexShader: `varying vec3 vW; #include <fog_pars_vertex>
      void main(){ vW = (modelMatrix * vec4(position, 1.0)).xyz; vec4 mvPosition = viewMatrix * vec4(vW, 1.0); gl_Position = projectionMatrix * mvPosition; #include <fog_vertex>
      }`.replace(/; #include/g, ';\n#include').replace(/> *\n/g, '>\n'),
    fragmentShader: `uniform sampler2D uH; uniform float uSize, uLevel, uTime; uniform vec3 uDeep, uShal, uSkyL, uSkyH, uSunC, uSunD; varying vec3 vW;
      #include <fog_pars_fragment>
      ${NOISE}
      float wave(vec2 p){ return wn(p * vec2(0.5, 1.3) + vec2(-uTime * 0.9, 0.0)) * 0.6 + wn(p * vec2(1.4, 3.1) + vec2(-uTime * 1.7, uTime * 0.3)) * 0.3 + wn(p * 5.0 - uTime * 1.2) * 0.12; }
      void main(){
        vec3 V = normalize(cameraPosition - vW); float dist = length(cameraPosition - vW); float k = 0.5 / (1.0 + dist * 0.02);
        vec2 p = vW.xz; float e = 0.12, h0 = wave(p); vec3 N = normalize(vec3((h0 - wave(p + vec2(e, 0.0))) * k / e * 0.55, 1.0, (h0 - wave(p + vec2(0.0, e))) * k / e * 0.55));
        float depth = uLevel - texture2D(uH, p / uSize + 0.5).r;
        float fr = 0.03 + 0.97 * pow(1.0 - clamp(dot(N, V), 0.0, 1.0), 5.0);
        vec3 R = reflect(-V, N); vec3 sky = mix(uSkyL, uSkyH, smoothstep(0.0, 0.5, R.y)); 
        vec3 body = mix(uShal, uDeep, smoothstep(0.1, 1.6, depth)) * 0.6;
        vec3 col = mix(body, sky, fr * 0.9) + uSunC * pow(max(dot(R, uSunD), 0.0), 240.0) * 1.2;
        float edge = 1.0 - smoothstep(0.0, 0.4, depth); float foam = smoothstep(0.52, 0.8, edge * 0.55 + wf(p * vec2(0.8, 2.2) + vec2(-uTime * 0.8, 0.0)) * 0.72);
        col = mix(col, vec3(0.8, 0.84, 0.85), foam * 0.6 * step(dist, 400.0));
        gl_FragColor = vec4(col, smoothstep(-0.05, 0.35, depth) * 0.93);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
        #include <fog_fragment>
      }` });
  m.uniforms.uH = { value: world.hTex }; m.uniforms.uTime = shared.uTime;
  world.water.material.dispose(); world.water.material = m;
}

// ------------------------------------------------------------------ things in the air
function motes(world, id) {
  const o = { ford: { n: 200, c: ['#e8e0c8', '#ffffff'], s: 0.012, fall: 0.15, drift: 1.2 }, longbow: { n: 520, c: ['#c8551e', '#e8b040'], s: 0.13, fall: 0.9, drift: 2.2, leaf: 1 }, steppe: { n: 700, c: ['#ffe9bd', '#fff6e0'], s: 0.022, fall: 0.1, drift: 3.4, glow: 0.8 }, pass: { n: 620, c: ['#ff7a24', '#ffc060'], s: 0.026, fall: -1.3, drift: 1.6, glow: 4 } }[id];
  if (!o) return;
  const g = new THREE.InstancedBufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([-1, 0, -0.6, 1, 0, -0.6, 1, 0, 0.6, -1, 0, 0.6], 3)); g.setIndex([0, 1, 2, 0, 2, 3]); g.instanceCount = o.n;
  const r = rng(77), a = new Float32Array(o.n * 4); for (let i = 0; i < o.n * 4; i++) a[i] = r(); g.setAttribute('aR', new THREE.InstancedBufferAttribute(a, 4));
  const m = new THREE.ShaderMaterial({ side: THREE.DoubleSide, transparent: true, depthWrite: false, uniforms: { uTime: shared.uTime, uCam: world.grassMat.uniforms.uCam, uA: { value: C(o.c[0]).multiplyScalar(o.glow || 0.8) }, uB: { value: C(o.c[1]).multiplyScalar(o.glow || 0.8) } },
    vertexShader: `uniform float uTime; uniform vec3 uCam; attribute vec4 aR; varying float vK; varying vec2 vQ; varying float vD;
      void main(){ vec3 B = vec3(56.0, 22.0, 56.0); vec3 s = aR.xyz * B + vec3(uTime * ${o.drift.toFixed(2)} * (0.6 + aR.w), -uTime * ${o.fall.toFixed(2)} * (0.6 + aR.w), uTime * ${(o.drift * 0.4).toFixed(2)});
        s.x += sin(uTime * 1.3 + aR.w * 40.0) * 1.2; vec3 w = uCam + mod(s - uCam + B * 0.5, B) - B * 0.5; vK = aR.w; vQ = position.xz;
        float t = uTime * (1.5 + aR.x * 3.0) + aR.y * 6.28; vec3 p = position * ${o.s.toFixed(3)} * (0.6 + aR.w * 0.8); float c = cos(t), n = sin(t); 
        ${o.leaf ? 'p = vec3(p.x, p.y * c - p.z * n, p.y * n + p.z * c); p = vec3(p.x * c - p.y * n, p.x * n + p.y * c, p.z);' : ''}
        vec4 mv = viewMatrix * vec4(w, 1.0); ${o.leaf ? 'mv = viewMatrix * vec4(w + p, 1.0);' : `mv.xy += position.xz * vec2(1.0, 1.66) * ${o.s.toFixed(3)} * (0.6 + aR.w);`} vD = smoothstep(0.6, 2.5, -mv.z) * (1.0 - smoothstep(18.0, 28.0, -mv.z)); gl_Position = projectionMatrix * mv; }`,
    fragmentShader: `uniform vec3 uA, uB; varying float vK; varying vec2 vQ; varying float vD; void main(){ float a = 1.0 - smoothstep(0.5, 1.0, length(vQ * vec2(1.0, 1.66))); gl_FragColor = vec4(mix(uA, uB, vK), a * vD * ${o.leaf ? '1.0' : '0.75'}); }` });
  const mesh = new THREE.Mesh(g, m); mesh.frustumCulled = false; mesh.renderOrder = 4; world.root.add(mesh);
}

// ------------------------------------------------------------------ armies: shadows under the far ranks, men not all alike
function ranks(crowd, world, mood) {
  const L = world.sunDir, len = Math.min(3.4, Math.hypot(L.x, L.z) / Math.max(0.12, L.y));
  const g = new THREE.PlaneGeometry(0.9, 1); g.rotateX(-Math.PI / 2); g.translate(0, 0, 0.42); g.rotateY(Math.atan2(-L.x, -L.z)); 
  const m = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4, uniforms: { uLen: { value: new THREE.Vector2(-L.x, -L.z).normalize().multiplyScalar(len * 1.6) } },
    vertexShader: 'uniform vec2 uLen; varying vec2 vU; varying float vD; void main(){ vU = uv - 0.5; vec3 c = instanceMatrix[3].xyz; vec2 a = normalize(uLen), b = vec2(-a.y, a.x); vec2 o = a * (uv.y - 0.12) * length(uLen) + b * (uv.x - 0.5) * 1.0; vec4 mv = viewMatrix * vec4(c.x + o.x, c.y + 0.12, c.z + o.y, 1.0); vD = -mv.z; gl_Position = projectionMatrix * mv; }',
    fragmentShader: `varying vec2 vU; varying float vD; void main(){ float a = 1.0 - smoothstep(0.12, 0.5, length(vU)); gl_FragColor = vec4(0.02, 0.02, 0.035, a * ${mood.night ? '0.4' : '0.6'} * (1.0 - smoothstep(250.0, 700.0, vD))); }` });
  const s = crowd.shade = new THREE.InstancedMesh(g, m, 1); s.instanceMatrix = crowd.imp.instanceMatrix; s.frustumCulled = false; s.renderOrder = 1; crowd.root.add(s);
}

// ------------------------------------------------------------------ camps behind the lines: pavilions, pennants, fires
const CAMPS = { ford: [[-150, -232, 0], [40, -236, 0], [-60, 226, 1], [170, 224, 1]], longbow: [[-70, -276, 0], [66, -282, 0], [-50, 402, 1], [50, 410, 1]], steppe: [], pass: [[-34, 356, 1], [44, 372, 1], [0, 420, 1], [-40, 470, 1], [40, 490, 1]] };
export function camp(world, id, liveries, blocked) {
  const r = rng(91), tents = [], fires = [], mats = [], h = new THREE.Matrix4(), up = new V3(0, 1, 0);
  const T = (stripe) => { const M = new Mesher(), n = 16, R = 2.5, W = 1.75, H = 3.9; for (let i = 0; i < n; i++) { const a = i / n * 6.283, b = (i + 1) / n * 6.283, c = i % 2 ? stripe : [0.62, 0.56, 0.44], d = c.map((v) => v * 0.55), P = (t, rr, y) => [Math.cos(t) * rr, y, Math.sin(t) * rr], na = [Math.cos(a) * 0.9, 0.3, Math.sin(a) * 0.9], nb = [Math.cos(b) * 0.9, 0.3, Math.sin(b) * 0.9], ra = [Math.cos(a) * 0.6, 0.8, Math.sin(a) * 0.6], rb = [Math.cos(b) * 0.6, 0.8, Math.sin(b) * 0.6];
      M.tri(P(a, R, 0), P(a, R * 0.96, W), P(b, R, 0), d, c, d, na, na, nb); M.tri(P(b, R, 0), P(a, R * 0.96, W), P(b, R * 0.96, W), d, c, c, nb, na, nb); M.tri(P(a, R * 1.08, W - 0.12), P(a, R * 0.42, 2.7), P(b, R * 1.08, W - 0.12), c, c, c, ra, ra, rb); M.tri(P(b, R * 1.08, W - 0.12), P(a, R * 0.42, 2.7), P(b, R * 0.42, 2.7), c, c, c, rb, ra, rb); M.tri(P(a, R * 0.42, 2.7), [0, H, 0], P(b, R * 0.42, 2.7), c, c, c, ra, ra, rb); }
    M.limb([0, H - 0.2, 0], [0, H + 1.1, 0], 0.04, 0.03, [0.25, 0.17, 0.1], 5); M.tri([0, H + 1.05, 0], [1.1, H + 0.85, 0.1], [0, H + 0.6, 0], stripe, stripe, stripe, [0, 0, 1], [0, 0, 1], [0, 0, 1]); M.tri([-0.55, 0, R + 0.03], [0, 1.6, R + 0.02], [0.55, 0, R + 0.03], [0.03, 0.02, 0.02], [0.03, 0.02, 0.02], [0.03, 0.02, 0.02], [0, 0, 1], [0, 0, 1], [0, 0, 1]); return M.build(); };
  const by = [[], []];
  for (const [x0, z0, s] of CAMPS[id] || []) { for (let i = 0; i < 9; i++) { const x = x0 + ((i % 3) - 1) * 13 + (r() - 0.5) * 6, z = z0 + (((i / 3) | 0) - 1) * 11 + (r() - 0.5) * 5; if (blocked(x, z)) continue; if (i === 4) { fires.push([x, z]); continue; } by[s].push(h.clone().compose(new V3(x, world.groundY(x, z) - 0.05, z), new THREE.Quaternion().setFromAxisAngle(up, r() * 6.28), new V3(1, 1, 1).multiplyScalar(0.9 + r() * 0.35))); } }
  by.forEach((L, s) => { if (!L.length) return; const m = new THREE.InstancedMesh(T(C(liveries[s][0]).multiplyScalar(0.8).toArray()), new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95, side: THREE.DoubleSide }), L.length); L.forEach((q, i) => m.setMatrixAt(i, q)); m.castShadow = m.receiveShadow = true; world.root.add(m); });
  for (const [x, z] of fires) { const y = world.groundY(x, z), M = new Mesher(); for (let i = 0; i < 7; i++) { const a = i / 7 * 6.283; M.limb([Math.cos(a) * 0.7, 0, Math.sin(a) * 0.7], [Math.cos(a) * -0.1, 0.75, Math.sin(a) * -0.1], 0.08, 0.05, [0.08, 0.05, 0.03], 5); } const o = new THREE.Mesh(M.build(), new THREE.MeshLambertMaterial({ vertexColors: true })); o.position.set(x, y, z); world.root.add(o); if (id === 'pass' && mats.length < 3) { const l = new THREE.PointLight('#ff8a3a', 90, 40, 1.7); l.position.set(x, y + 2, z); world.root.add(l); mats.push(l); } }
  world.wFires = fires.map(([x, z]) => new V3(x, world.groundY(x, z), z)); world.wCamp = by.flat().map((m) => [m.elements[12], m.elements[14]]);
}

// ------------------------------------------------------------------ the horse
function loft(sections, seg, colour, bend = 2) {
  const p = [], idx = [], col = [], n = sections.length, c = new THREE.Color();
  for (let i = 0; i < n; i++) {
    const s = sections[i], a = sections[Math.max(0, i - 1)], b = sections[Math.min(n - 1, i + 1)];
    const d = new V3(0, b[1] - a[1], b[2] - a[2]).normalize(), up = new V3(0, d.z, -d.y); // across the path, in the horse's plane
    for (let k = 0; k <= seg; k++) {
      const t = k / seg * Math.PI * 2, ct = Math.cos(t), st = Math.sin(t), rx = s[3], ry = st > 0 ? s[4] : (s[5] ?? s[4]);
      const ex = Math.sign(ct) * Math.pow(Math.abs(ct), 2 / bend), ey = Math.sign(st) * Math.pow(Math.abs(st), 2 / bend);
      const q = [s[0] + ex * rx, s[1] + up.y * ey * ry, s[2] + up.z * ey * ry]; p.push(...q); colour(c, i / (n - 1), st, q); col.push(c.r, c.g, c.b);
    }
  }
  const W = seg + 1; for (let i = 0; i < n - 1; i++) for (let k = 0; k < seg; k++) { const a = i * W + k; idx.push(a, a + W, a + 1, a + 1, a + W, a + W + 1); }
  for (const [i, f] of [[0, 1], [n - 1, 0]]) { const s = sections[i], b = p.length / 3; p.push(s[0], s[1], s[2]); colour(c, i ? 1 : 0, 0, s); col.push(c.r, c.g, c.b); for (let k = 0; k < seg; k++) f ? idx.push(b, i * W + k, i * W + k + 1) : idx.push(b, i * W + k + 1, i * W + k); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3)); g.setIndex(idx); g.computeVertexNormals();
  const N = g.attributes.normal; for (let i = 0; i < n; i++) { const a = i * W, b = a + seg, x = N.getX(a) + N.getX(b), y = N.getY(a) + N.getY(b), z = N.getZ(a) + N.getZ(b), l = Math.hypot(x, y, z) || 1; N.setXYZ(a, x / l, y / l, z / l); N.setXYZ(b, x / l, y / l, z / l); }
  // outward everywhere, whichever way the path ran
  const P = g.attributes.position; let out = 0; const mid = (n >> 1) * W; for (let k = 0; k < seg; k++) out += N.getX(mid + k) * (P.getX(mid + k) - sections[n >> 1][0]);
  if (out < 0) { for (let i = 0; i < N.count; i++) N.setXYZ(i, -N.getX(i), -N.getY(i), -N.getZ(i)); const ix = g.index.array; for (let i = 0; i < ix.length; i += 3) { const t = ix[i]; ix[i] = ix[i + 1]; ix[i + 1] = t; } }
  return g;
}
function hair(strands, uT) {
  // each strand: root, tip direction, length, width, colour
  const p = [], c = [], k = [], idx = [], S = 5;
  for (const s of strands) { const b = p.length / 3; for (let i = 0; i <= S; i++) { const t = i / S, w = s.w * (1 - 0.75 * t * t); const q = new V3(...s.root).addScaledVector(new V3(...s.dir), s.len * t).add(new V3(0, -s.drop * t * t, 0));
      p.push(q.x - s.side[0] * w, q.y - s.side[1] * w, q.z - s.side[2] * w, q.x + s.side[0] * w, q.y + s.side[1] * w, q.z + s.side[2] * w); for (let j = 0; j < 2; j++) { c.push(s.c, s.c * 0.86, s.c * 0.76); k.push(t, s.ph); }
      if (i < S) { const a = b + i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } } }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); g.setAttribute('aK', new THREE.Float32BufferAttribute(k, 2)); g.setIndex(idx); g.computeVertexNormals();
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.5, side: THREE.DoubleSide });
  m.onBeforeCompile = (s) => { s.uniforms.uTime = shared.uTime; s.uniforms.uRush = uT; s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nuniform float uTime, uRush; attribute vec2 aK;').replace('#include <begin_vertex>', `#include <begin_vertex>
    float q2 = aK.x * aK.x; transformed.z -= q2 * uRush * 0.55; transformed.y += q2 * uRush * (0.3 + 0.12 * sin(uTime * 11.0 + aK.y)); transformed.x += q2 * (0.05 + 0.1 * uRush) * sin(uTime * (3.0 + 6.0 * uRush) + aK.y * 1.7 + aK.x * 2.0);`); };
  const mesh = new THREE.Mesh(g, m); mesh.castShadow = true; return mesh;
}
// Men and horses of the hosts: helms, mail, shields, cloaks. Same flags as art.js, so crowd.js animates them the same way.
class Forge {
  constructor() { this.a = { position: [], normal: [], color: [], aPart: [], aTint: [] }; }
  put(geo, hex, { part = 0, tint = 0, pos, rot, dim = 0 } = {}) {
    let g = geo.index ? geo.toNonIndexed() : geo; const m = new THREE.Matrix4().compose(new V3(...(pos || [0, 0, 0])), new THREE.Quaternion().setFromEuler(new THREE.Euler(...(rot || [0, 0, 0]))), new V3(1, 1, 1)); g = g.clone(); g.applyMatrix4(m); g.computeBoundingBox();
    const P = g.attributes.position, N = g.attributes.normal, c = C(hex), b = g.boundingBox, A = this.a;
    for (let i = 0; i < P.count; i++) { const u = (P.getY(i) - b.min.y) / Math.max(0.01, b.max.y - b.min.y), k = 1 - dim * (1 - u); A.position.push(P.getX(i), P.getY(i), P.getZ(i)); A.normal.push(N.getX(i), N.getY(i), N.getZ(i)); A.color.push(c.r * k, c.g * k, c.b * k); A.aPart.push(part); A.aTint.push(tint); }
    return this;
  }
  done() { const g = new THREE.BufferGeometry(); for (const k in this.a) g.setAttribute(k, new THREE.Float32BufferAttribute(this.a[k], k[0] === 'a' ? 1 : 3)); g.computeBoundingSphere(); return g; }
}
const plain = (c) => c.set('#ffffff'), lf = (s, n = 7) => loft(s, n, plain);
export function soldier(kind) {
  const F = new Forge(), skin = '#b98a6a', steel = '#8f979e', mail = '#5d646b', hide = '#4a3424', wood = '#5d432b', cloth = '#ffffff';
  const man = (y, z, seated, hood) => {
    F.put(lf([[0, 0.8, 0, 0.2, 0.15], [0, 0.98, 0, 0.185, 0.135], [0, 1.2, 0.01, 0.225, 0.155], [0, 1.38, 0, 0.215, 0.13], [0, 1.47, 0, 0.09, 0.08]], 9), cloth, { tint: 1, pos: [0, y, z], dim: 0.35 });
    if (!seated) F.put(lf([[0, 0.5, -0.01, 0.27, 0.23], [0, 0.72, 0, 0.225, 0.18], [0, 0.93, 0, 0.19, 0.145]], 9), cloth, { tint: 1, pos: [0, y, z], dim: 0.55 });
    F.put(lf([[0, 0.93, 0, 0.198, 0.15], [0, 0.985, 0, 0.196, 0.148]], 9), hide, { pos: [0, y, z] });
    F.put(new THREE.SphereGeometry(0.115, 8, 6), skin, { pos: [0, y + 1.59, z + 0.04] });
    F.put(new THREE.PlaneGeometry(0.42, 0.85, 2, 2), cloth, { tint: 1, pos: [0, y + 1.02, z - 0.2], rot: [0.14, Math.PI, 0], dim: 0.5 });
    if (hood) { F.put(lf([[0, 1.4, 0, 0.17, 0.14], [0, 1.52, -0.02, 0.14, 0.13], [0, 1.64, -0.03, 0.14, 0.135], [0, 1.74, -0.04, 0.08, 0.09], [0, 1.77, -0.09, 0.02, 0.02]], 8), cloth, { tint: 1, pos: [0, y, z], dim: 0.3 }); }
    else { F.put(lf([[0, 1.38, 0, 0.2, 0.15], [0, 1.48, -0.02, 0.13, 0.12], [0, 1.6, -0.05, 0.13, 0.115]], 8), mail, { pos: [0, y, z] }); }
  };
  const leg = (x, part) => { F.put(lf([[0, 0.92, 0, 0.1, 0.11], [0, 0.5, 0.01, 0.07, 0.075], [0, 0.12, 0, 0.052, 0.058]], 6), '#3b322b', { part, pos: [x, 0, 0] }); F.put(lf([[0, 0.3, 0, 0.066, 0.07], [0, 0.1, 0, 0.058, 0.065], [0, 0.05, 0.06, 0.055, 0.05], [0, 0.04, 0.17, 0.04, 0.03]], 6), '#2a1d14', { part, pos: [x, 0, 0] }); };
  const limb = (a, b, r0, r1, hex, o) => { const d = new V3(b[0] - a[0], b[1] - a[1], b[2] - a[2]), L = d.length(), g = new THREE.CylinderGeometry(r1, r0, L, 6, 1); g.applyQuaternion(new THREE.Quaternion().setFromUnitVectors(new V3(0, 1, 0), d.normalize())); g.translate((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2); F.put(g, hex, o); };
  const arms = (y, z, hl, hr) => { for (const [s, h, part] of [[1, hr, 3], [-1, hl, 4]]) { const el = [s * 0.3, y + 1.13, z + 0.04]; limb([s * 0.2, y + 1.38, z], el, 0.075, 0.058, cloth, { part, tint: 1 }); limb(el, h, 0.055, 0.042, mail, { part }); F.put(new THREE.SphereGeometry(0.05, 6, 4), hide, { part, pos: h }); } };
  const kettle = (y, z) => { F.put(lf([[0, 1.625, 0, 0.225, 0.235], [0, 1.655, 0, 0.14, 0.15], [0, 1.72, 0, 0.125, 0.135], [0, 1.8, 0, 0.07, 0.08], [0, 1.815, 0, 0.01, 0.01]], 10), steel, { pos: [0, y, z], dim: 0.45 }); };
  const nasal = (y, z) => { F.put(lf([[0, 1.62, 0, 0.137, 0.145], [0, 1.72, 0, 0.118, 0.13], [0, 1.82, -0.005, 0.06, 0.07], [0, 1.88, -0.01, 0.01, 0.01]], 9), steel, { pos: [0, y, z], dim: 0.4 }); F.put(new THREE.BoxGeometry(0.03, 0.12, 0.02), steel, { pos: [0, y + 1.59, z + 0.16] }); };
  if (kind === 'rider' || kind === 'horsebow') {
    const war = kind === 'rider', coat = war ? '#3a2c24' : '#7a5636', dk = '#1d1511';
    F.put(lf([[0, 1.36, -0.86, 0.1, 0.12, 0.2], [0, 1.32, -0.6, 0.27, 0.28, 0.32], [0, 1.27, -0.15, 0.27, 0.26, 0.33], [0, 1.28, 0.3, 0.26, 0.3, 0.36], [0, 1.32, 0.62, 0.2, 0.26, 0.32], [0, 1.33, 0.78, 0.06, 0.1, 0.12]], 10), coat, { dim: 0.45 });
    F.put(lf([[0, 1.25, 0.5, 0.15, 0.24], [0, 1.55, 0.72, 0.115, 0.19], [0, 1.85, 0.9, 0.09, 0.14], [0, 2.0, 0.99, 0.06, 0.07]], 8), coat); F.put(lf([[0, 2.02, 0.94, 0.07, 0.08], [0, 1.96, 1.08, 0.085, 0.12], [0, 1.82, 1.25, 0.06, 0.075], [0, 1.72, 1.38, 0.05, 0.05]], 7), coat);
    F.put(new THREE.BoxGeometry(0.035, 0.62, 0.13), dk, { pos: [0, 1.82, 0.73], rot: [0.6, 0, 0] }); F.put(lf([[0, 1.4, -0.86, 0.05, 0.05], [0, 1.15, -1.02, 0.07, 0.07], [0, 0.75, -1.05, 0.02, 0.02]], 6), dk);
    for (const s of [-1, 1]) F.put(new THREE.ConeGeometry(0.03, 0.12, 4), coat, { pos: [s * 0.05, 2.1, 0.96] });
    for (const [x, z, p] of [[-0.17, 0.5, 1], [0.17, 0.5, 2], [-0.17, -0.62, 2], [0.17, -0.62, 1]]) F.put(lf([[0, 1.2, 0, 0.1, 0.14], [0, 0.85, 0, 0.075, 0.09], [0, 0.6, 0, 0.05, 0.055], [0, 0.2, 0, 0.034, 0.04], [0, 0.1, 0.01, 0.05, 0.05], [0, 0, 0.03, 0.06, 0.07]], 6), coat, { part: p, pos: [x, 0, z], dim: 0.65 });
    if (war) { F.put(lf([[0, 0.78, -0.95, 0.37, 0.05], [0, 1.0, -0.86, 0.34, 0.1], [0, 1.45, -0.8, 0.2, 0.2]], 8), cloth, { tint: 1, dim: 0.4 }); for (const s of [-1, 1]) for (const [z0, l] of [[-0.45, 0.75], [0.47, 0.5]]) F.put(new THREE.PlaneGeometry(l, 0.72, 3, 2), cloth, { tint: 1, pos: [s * 0.32, 1.12, z0], rot: [0, s * Math.PI / 2, 0], dim: 0.45 }); F.put(lf([[0, 0.8, 0.76, 0.3, 0.05], [0, 1.3, 0.74, 0.26, 0.1], [0, 1.75, 0.92, 0.12, 0.13]], 8), cloth, { tint: 1, dim: 0.4 }); }
    else F.put(lf([[0, 1.4, -0.35, 0.29, 0.21, 0.02], [0, 1.41, 0.2, 0.28, 0.22, 0.02]], 10), cloth, { tint: 1 });
    man(0.78, -0.06, 1, 0); war ? nasal(0.78, -0.06) : kettle(0.78, -0.06);
    for (const s of [-1, 1]) { limb([s * 0.14, 1.62, -0.05], [s * 0.36, 1.3, 0.16], 0.1, 0.075, '#3b322b', {}); limb([s * 0.36, 1.3, 0.16], [s * 0.36, 0.9, 0.05], 0.065, 0.05, '#2a1d14', {}); }
    arms(0.78, -0.06, [-0.24, 1.86, 0.32], war ? [0.32, 1.86, 0.24] : [0.2, 2.0, 0.2]);
    if (war) { limb([0.33, 1.6, -0.75], [0.33, 2.55, 2.35], 0.03, 0.018, wood, { part: 3 }); limb([0.33, 2.55, 2.35], [0.33, 2.61, 2.55], 0.035, 0.002, steel, { part: 3 }); F.put(new THREE.PlaneGeometry(0.02, 0.26).rotateY(0), cloth, { part: 3, tint: 1, pos: [0.33, 2.4, 1.9] }); F.put(new THREE.PlaneGeometry(0.6, 0.26), cloth, { part: 3, tint: 1, pos: [0.33, 2.32, 1.8], rot: [0, Math.PI / 2, 0] }); shield(-0.4, 1.95, 0.12); }
    else { bow(-0.28, 1.95, 0.42, 0.55); }
    return F.done();
  }
  function shield(x, y, z) { const d = lf([[0, -0.03, 0, 0.36, 0.36], [0, 0.02, 0, 0.33, 0.33], [0, 0.05, 0, 0.12, 0.12], [0, 0.1, 0, 0.09, 0.09], [0, 0.13, 0, 0.02, 0.02]], 14); const o = { part: 4, pos: [x, y, z], rot: [0, 0.25, Math.PI / 2] }; F.put(d, cloth, { ...o, tint: 1 }); F.put(new THREE.TorusGeometry(0.355, 0.018, 4, 16), steel, { part: 4, pos: [x, y, z], rot: [0, Math.PI / 2 + 0.25, 0] }); F.put(new THREE.SphereGeometry(0.075, 7, 5), steel, { part: 4, pos: [x - 0.075, y, z] }); for (const a of [0, Math.PI / 2]) F.put(new THREE.BoxGeometry(0.012, 0.6, 0.07), '#cbbf9f', { part: 4, pos: [x - 0.052, y, z], rot: [a, 0.25, 0] }); }
  function bow(x, y, z, h) { const c = new THREE.QuadraticBezierCurve3(new V3(0, -h, -0.14), new V3(0, 0, 0.24), new V3(0, h, -0.14)); F.put(new THREE.TubeGeometry(c, 10, 0.016, 4), wood, { part: 4, pos: [x, y, z] }); limb([x, y - h, z - 0.14], [x, y + h, z - 0.14], 0.004, 0.004, '#d8cfb8', { part: 4 }); }
  leg(-0.11, 1); leg(0.11, 2);
  if (kind === 'archer') { man(0, 0, 0, 1); arms(0, 0, [-0.27, 1.28, 0.42], [0.18, 1.32, 0.24]); bow(-0.27, 1.28, 0.46, 0.86); F.put(new THREE.CylinderGeometry(0.06, 0.05, 0.55, 6), hide, { pos: [0.1, 1.2, -0.24], rot: [0.1, 0, -0.35] }); for (let i = 0; i < 4; i++) F.put(new THREE.BoxGeometry(0.02, 0.12, 0.02), '#d9d2c0', { pos: [0.18 + (i % 2) * 0.04, 1.52, -0.25 + (i >> 1) * 0.04], rot: [0.1, 0, -0.35] }); }
  else if (kind === 'pike') { man(0, 0, 0, 0); kettle(0, 0); arms(0, 0, [-0.02, 1.26, 0.5], [0.26, 1.18, 0.1]); limb([0.34, 1.02, -0.5], [-0.3, 2.35, 3.6], 0.026, 0.018, wood, { part: 3 }); limb([-0.3, 2.35, 3.6], [-0.345, 2.44, 3.88], 0.035, 0.002, steel, { part: 3 }); }
  else { man(0, 0, 0, 0); nasal(0, 0); arms(0, 0, [-0.26, 1.14, 0.26], [0.33, 1.2, 0.22]); limb([0.34, 0.3, 0.05], [0.32, 2.35, 0.42], 0.02, 0.016, wood, { part: 3 }); limb([0.32, 2.35, 0.42], [0.315, 2.62, 0.47], 0.042, 0.002, steel, { part: 3 }); shield(-0.36, 1.12, 0.24); }
  return F.done();
}

export function groom(g) {
  const { horse, rider } = g, r = rng(5), rush = { value: 0 };
  for (const part of [horse.body, horse.neckPivot, horse.head, horse.tail, ...horse.legs.flatMap((L) => [L.hip, L.knee])]) for (const o of [...part.children]) if (o.isMesh) o.visible = false;
  const base = C('#54321f'), dark = C('#140c09'), light = C('#7d5232'), white = C('#d8cfc2');
  const coat = new THREE.MeshPhysicalMaterial({ vertexColors: true, roughness: 0.58, sheen: 0.35, sheenRoughness: 0.5, sheenColor: C('#8a6040') });
  const nz = makeNoise(4), shade = (c, st, q, d = 0) => { c.copy(base).lerp(light, clamp(0.35 + 0.35 * st + nz.fbm(q[1] * 3 + q[0], q[2] * 3, 2) * 0.25, 0, 0.8)).lerp(dark, d); };
  const add = (to, geo, mat = coat) => { const m = new THREE.Mesh(geo, mat); m.castShadow = true; m.receiveShadow = true; to.add(m); return m; };
  add(horse.body, loft([[0, 0.17, -1.03, 0.05, 0.05, 0.1], [0, 0.13, -0.99, 0.17, 0.13, 0.27], [0, 0.09, -0.88, 0.265, 0.26, 0.38], [0, 0.06, -0.7, 0.315, 0.335, 0.4], [0, 0.03, -0.48, 0.3, 0.33, 0.36], [0, 0.0, -0.22, 0.305, 0.3, 0.37], [0, -0.02, 0.05, 0.315, 0.3, 0.4], [0, -0.02, 0.3, 0.3, 0.35, 0.42], [0, 0.0, 0.5, 0.28, 0.4, 0.44], [0, 0.02, 0.7, 0.255, 0.36, 0.42], [0, 0.03, 0.86, 0.2, 0.28, 0.34], [0, 0.02, 0.97, 0.12, 0.16, 0.22], [0, 0.02, 1.01, 0.03, 0.05, 0.06]], 26, (c, t, st, q) => shade(c, st, q, st < -0.6 ? 0.25 : 0)));
  add(horse.neckPivot, loft([[0, -0.3, -0.3, 0.17, 0.2, 0.26], [0, -0.14, -0.14, 0.175, 0.27, 0.36], [0, 0.1, 0.06, 0.15, 0.25, 0.32], [0, 0.34, 0.2, 0.12, 0.2, 0.25], [0, 0.56, 0.31, 0.1, 0.165, 0.2], [0, 0.75, 0.4, 0.092, 0.14, 0.17], [0, 0.88, 0.47, 0.085, 0.09, 0.14], [0, 0.93, 0.52, 0.05, 0.03, 0.06]], 20, (c, t, st, q) => shade(c, st * 0.6, q)));
  add(horse.head, loft([[0, 0.05, -0.08, 0.06, 0.06, 0.08], [0, 0.04, 0.0, 0.1, 0.09, 0.15], [0, 0.0, 0.11, 0.112, 0.1, 0.17], [0, -0.07, 0.22, 0.098, 0.09, 0.15], [0, -0.15, 0.32, 0.075, 0.075, 0.1], [0, -0.23, 0.42, 0.062, 0.066, 0.074], [0, -0.3, 0.5, 0.064, 0.064, 0.07], [0, -0.345, 0.555, 0.056, 0.05, 0.056], [0, -0.365, 0.585, 0.025, 0.02, 0.03]], 18, (c, t, st, q) => { shade(c, st * 0.5, q, smooth(0.72, 1, t) * 0.75); if (st > 0.72 && Math.abs(q[0]) < 0.045 && t > 0.2 && t < 0.82) c.copy(white); }));
  const eyeM = new THREE.MeshStandardMaterial({ color: '#120a06', roughness: 0.08, emissive: '#2a7fb0', emissiveIntensity: 0.06 }), hoofM = new THREE.MeshStandardMaterial({ color: '#2b211b', roughness: 0.5 }), dkM = new THREE.MeshStandardMaterial({ color: '#0c0706', roughness: 0.9 });
  for (const s of [-1, 1]) {
    const e = add(horse.head, new THREE.SphereGeometry(0.03, 12, 8), eyeM); e.position.set(0.097 * s, 0.0, 0.12);
    const ear = add(horse.head, loft([[0, 0, 0, 0.034, 0.02], [0, 0.07, 0.0, 0.036, 0.017], [0, 0.14, 0.01, 0.02, 0.01], [0, 0.18, 0.02, 0.004, 0.003]], 10, (c, t, st, q) => shade(c, 0, q, t * 0.6))); ear.position.set(0.058 * s, 0.1, -0.03); ear.rotation.z = -0.16 * s;
    const no = add(horse.head, new THREE.SphereGeometry(0.014, 8, 6), dkM); no.position.set(0.045 * s, -0.31, 0.55); no.scale.set(0.7, 1.2, 1);
  }
  for (const L of horse.legs) {
    const f = L.front, sock = L === horse.legs[1] || L === horse.legs[2], inn = L.hip.position.x > 0 ? -1 : 1;
    add(L.hip, loft(f ? [[0.05 * inn, 0.22, 0, 0.08, 0.12], [0.03 * inn, 0.08, 0, 0.115, 0.17], [0.01 * inn, -0.1, 0.0, 0.105, 0.15], [0, -0.3, 0, 0.078, 0.105], [0, -0.48, 0, 0.056, 0.07], [0, -0.6, 0.005, 0.055, 0.062], [0, -0.68, 0.0, 0.05, 0.055]] : [[0.08 * inn, 0.28, 0.0, 0.07, 0.16], [0.05 * inn, 0.12, 0.0, 0.135, 0.26], [0.02 * inn, -0.08, 0.0, 0.135, 0.23], [0, -0.28, -0.02, 0.095, 0.15], [0, -0.45, -0.045, 0.06, 0.092], [0, -0.58, -0.03, 0.052, 0.075], [0, -0.68, 0.0, 0.046, 0.06]], 16, (c, t, st, q) => shade(c, 0.1, q, smooth(0.45, 1, t) * 0.7)));
    add(L.knee, loft([[0, 0.05, 0, 0.05, 0.056], [0, -0.03, 0, 0.052, 0.058], [0, -0.12, 0, 0.037, 0.045], [0, -0.28, 0, 0.032, 0.041], [0, -0.42, 0, 0.034, 0.044], [0, -0.49, -0.005, 0.044, 0.054], [0, -0.55, 0.012, 0.04, 0.046], [0, -0.59, 0.02, 0.05, 0.056]], 14, (c, t, st, q) => { shade(c, 0, q, 0.78); if (sock && t > 0.38) c.lerp(white, 0.9); }));
    const h = add(L.knee, new THREE.CylinderGeometry(0.053, 0.072, 0.085, 14), hoofM); h.position.set(0, -0.625, 0.022); h.rotation.x = 0.0;
  }
  // mane, forelock, tail and feathered heels
  const st = []; const crest = [[-0.14, -0.14, 0.27], [0.1, 0.06, 0.25], [0.34, 0.2, 0.2], [0.56, 0.31, 0.165], [0.75, 0.4, 0.14], [0.9, 0.47, 0.09]];
  for (let i = 0; i < 190; i++) { const t = r() * (crest.length - 1.001), k = t | 0, u = t - k, a = crest[k], b = crest[k + 1], y = a[0] + (b[0] - a[0]) * u, z = a[1] + (b[1] - a[1]) * u, h = a[2] + (b[2] - a[2]) * u; const s = r() < 0.8 ? 1 : -1;
    st.push({ root: [0.012 * s * r(), y + h * 0.55, z - h * 0.84 + 0.01], dir: [0.32 * s + (r() - 0.5) * 0.14, -0.35, -0.12 + (r() - 0.5) * 0.3], side: [0.15, 0.25, 0.95], len: 0.3 + r() * 0.2, drop: 0.22 + r() * 0.1, w: 0.012 + r() * 0.012, c: 0.012 + r() * 0.03, ph: r() * 6 }); }
  horse.neckPivot.add(hair(st, rush));
  const fl = []; for (let i = 0; i < 26; i++) fl.push({ root: [(r() - 0.5) * 0.05, 0.14, 0.0 + r() * 0.03], dir: [(r() - 0.5) * 0.3, -0.25, 0.75], side: [1, 0, 0], len: 0.2 + r() * 0.1, drop: 0.12, w: 0.008 + r() * 0.008, c: 0.014 + r() * 0.03, ph: r() * 6 });
  horse.head.add(hair(fl, { value: 0 }));
  const tl = []; for (let i = 0; i < 150; i++) { const a = r() * 6.28; tl.push({ root: [Math.cos(a) * 0.03, -0.06 + Math.sin(a) * 0.03, 0.0], dir: [(r() - 0.5) * 0.16, -0.5 + (r() - 0.5) * 0.1, -0.42 + (r() - 0.5) * 0.18], side: [1, 0.05, (r() - 0.5) * 1.2], len: 0.72 + r() * 0.35, drop: 0.5 + r() * 0.22, w: 0.013 + r() * 0.014, c: 0.012 + r() * 0.03, ph: r() * 6 }); }
  horse.tail.add(hair(tl, { get value() { return rush.value * 0.9; } }));
  // tack
  const cloth = new THREE.MeshStandardMaterial({ color: '#4a2550', roughness: 0.9, side: THREE.DoubleSide }), gold = new THREE.MeshStandardMaterial({ color: '#c99a3c', roughness: 0.35, metalness: 0.6 }), leather = new THREE.MeshStandardMaterial({ color: '#3a2014', roughness: 0.5 });
  const wrap = (z0, z1, from, to, puff, mat, lift = 0) => { const P = [], I = [], A = 16, Z = 6; const sec = (z) => { const T = [[-0.7, 0.06, 0.315, 0.335], [-0.48, 0.03, 0.3, 0.33], [-0.22, 0, 0.305, 0.3], [0.05, -0.02, 0.315, 0.3], [0.3, -0.02, 0.3, 0.35], [0.5, 0, 0.28, 0.4], [0.7, 0.02, 0.255, 0.36]]; let i = 0; while (i < T.length - 2 && T[i + 1][0] < z) i++; const u = clamp((z - T[i][0]) / (T[i + 1][0] - T[i][0]), 0, 1); return T[i].map((v, j) => v + (T[i + 1][j] - v) * u); };
    for (let j = 0; j <= Z; j++) { const z = z0 + (z1 - z0) * j / Z, s = sec(z); for (let i = 0; i <= A; i++) { const a = from + (to - from) * i / A, sn = Math.sin(a), ry = (sn > 0 ? s[3] : 0.41) + puff; P.push(Math.cos(a) * (s[2] + puff), s[1] + sn * ry + lift, z); } }
    for (let j = 0; j < Z; j++) for (let i = 0; i < A; i++) { const a = j * (A + 1) + i; I.push(a, a + 1, a + A + 1, a + 1, a + A + 2, a + A + 1); } const gg = new THREE.BufferGeometry(); gg.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); gg.setIndex(I); gg.computeVertexNormals(); const N = gg.attributes.normal; if (N.getY(A / 2) < 0) for (let i = 0; i < N.count; i++) N.setXYZ(i, -N.getX(i), -N.getY(i), -N.getZ(i)); const m = add(horse.body, gg, mat); mat.side = THREE.DoubleSide; return m; };
  wrap(-0.46, 0.3, -0.22, Math.PI + 0.22, 0.014, cloth); wrap(-0.47, -0.43, -0.23, Math.PI + 0.23, 0.02, gold); wrap(0.28, 0.32, -0.23, Math.PI + 0.23, 0.02, gold);
  wrap(-0.3, 0.2, 0.42, Math.PI - 0.42, 0.045, leather); wrap(0.04, 0.12, -Math.PI, Math.PI, 0.012, leather);
  const can = add(horse.body, loft([[0, 0.34, -0.36, 0.17, 0.03], [0, 0.42, -0.34, 0.16, 0.03], [0, 0.46, -0.33, 0.1, 0.02]], 12, (c) => c.set('#3a2014'))); can.material = leather;
  const tube = (to, pts, rad, mat) => add(to, new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map((q) => new V3(...q))), 14, rad, 5), mat);
  for (const s of [-1, 1]) {
    tube(horse.head, [[0.07 * s, -0.24, 0.42], [0.105 * s, -0.08, 0.18], [0.1 * s, 0.09, -0.02]], 0.008, leather);
    tube(horse.neckPivot, [[0.075 * s, 0.6, 0.92], [0.19 * s, 0.42, 0.42], [0.2 * s, 0.38, 0.02], [0.1 * s, 0.5, -0.42]], 0.009, leather);
    tube(horse.body, [[0.3 * s, 0.28, 0.0], [0.36 * s, 0.0, 0.03], [0.4 * s, -0.24, 0.06]], 0.014, leather);
    const ir = add(horse.body, new THREE.TorusGeometry(0.075, 0.012, 6, 16), gold); ir.position.set(0.4 * s, -0.31, 0.06); ir.rotation.y = 0.2 * s;
  }
  tube(horse.head, [[-0.075, -0.17, 0.33], [0, -0.09, 0.36], [0.075, -0.17, 0.33]], 0.008, leather); tube(horse.head, [[-0.1, 0.07, 0.03], [0, 0.125, 0.05], [0.1, 0.07, 0.03]], 0.008, leather);
  const bit = new THREE.MeshStandardMaterial({ color: '#c99a3c', roughness: 0.3, metalness: 0.7 }); for (const s of [-1, 1]) { const b = add(horse.head, new THREE.TorusGeometry(0.024, 0.006, 5, 12), bit); b.position.set(0.068 * s, -0.25, 0.42); b.rotation.y = Math.PI / 2; }
  // The Commuter sits down: robe in the saddle, his two unattached feet in the stirrups.
  const bones = {}; const find = () => { const m = rider.commuter && rider.commuter.model; if (!m) return false; m.traverse((o) => { if (o.isBone || /^(Foot|Current|Hips)/.test(o.name)) bones[o.name.replace(/[.]/g, '')] = o; }); return !!bones.Hips; };
  let ok = false; const lamp = rider.hand;
  return {
    pose(P, dt, time) {
      rush.value += (clamp(P.speed / 17, 0, 1) - rush.value) * Math.min(1, dt * 2.5);
      ok = ok || find(); if (!ok) return;
      const post = P.gait === 2 ? Math.max(0, Math.sin(P.phase * Math.PI * 4)) * 0.07 : 0;
      rider.group.position.set(0, -0.5 + post, -0.12); rider.commuter.root.position.set(0, 0, 0);
      for (const s of ['L', 'R']) { const k = s === 'L' ? 1 : -1, F = bones['Foot' + s], U = bones['Current' + s];
        if (F) { F.position.set(0.52 * k, 0.12 - post, 0.12); F.scale.setScalar(0.72); } if (U) U.position.set(0.44 * k, 0.36, 0.1); }
      lamp.scale.setScalar(0.32);
    },
  };
}

// ------------------------------------------------------------------ finishing: bloom, sun shafts, colour
export class Finish {
  constructor(renderer) {
    this.r = renderer; const o = { type: THREE.HalfFloatType, depthBuffer: false };
    this.main = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, samples: 4 });
    this.a = [0, 1, 2, 3].map(() => new THREE.WebGLRenderTarget(4, 4, o)); this.b = [0, 1, 2, 3].map(() => new THREE.WebGLRenderTarget(4, 4, o));
    this.sc = new THREE.Scene(); this.cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); this.q = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), null); this.q.frustumCulled = false; this.sc.add(this.q);
    const vs = 'varying vec2 vU; void main(){ vU = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }', mk = (u, f) => new THREE.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: f, depthTest: false, depthWrite: false });
    this.bright = mk({ t: { value: null }, uE: { value: 1 } }, 'uniform sampler2D t; uniform float uE; varying vec2 vU; void main(){ vec3 c = min(texture2D(t, vU).rgb * uE, vec3(12.0)); float l = max(c.r, max(c.g, c.b)); gl_FragColor = vec4(c * smoothstep(0.75, 1.9, l), 1.0); }');
    this.blur = mk({ t: { value: null }, d: { value: new THREE.Vector2() } }, 'uniform sampler2D t; uniform vec2 d; varying vec2 vU; void main(){ vec3 c = texture2D(t, vU).rgb * 0.227; c += (texture2D(t, vU + d * 1.385).rgb + texture2D(t, vU - d * 1.385).rgb) * 0.316; c += (texture2D(t, vU + d * 3.23).rgb + texture2D(t, vU - d * 3.23).rgb) * 0.0703; gl_FragColor = vec4(c, 1.0); }');
    this.mix = mk({ t: { value: null }, b0: { value: null }, b1: { value: null }, b2: { value: null }, b3: { value: null }, uSun: { value: new THREE.Vector3() }, uSunC: { value: new THREE.Color() }, uE: { value: 1 }, uSat: { value: 1 }, uTint: { value: new THREE.Vector3(1, 1, 1) }, uT: { value: 0 }, uAsp: { value: 1 }, uWhite: { value: 0 } }, `
      uniform sampler2D t, b0, b1, b2, b3; uniform vec3 uSun, uSunC, uTint; uniform float uE, uSat, uT, uAsp, uWhite; varying vec2 vU;
      vec3 aces(vec3 v){ v *= 0.72; return clamp((v * (2.51 * v + 0.03)) / (v * (2.43 * v + 0.59) + 0.14), 0.0, 1.0); }
      void main(){
        vec3 c = texture2D(t, vU).rgb * uE;
        vec3 bl = texture2D(b0, vU).rgb * 0.3 + texture2D(b1, vU).rgb * 0.3 + texture2D(b2, vU).rgb * 0.26 + texture2D(b3, vU).rgb * 0.24; c += bl * 0.42;
        if (uSun.z > 0.0) { vec2 dv = (uSun.xy - vU) / 22.0, p = vU + dv * fract(sin(dot(vU, vec2(12.9, 78.2))) * 43758.5); vec3 s = vec3(0.0); float w = 1.0; for (int i = 0; i < 22; i++) { s += texture2D(b1, clamp(p, 0.0, 1.0)).rgb * w; w *= 0.94; p += dv; } c += s / 22.0 * 0.6 * uSun.z; }
        c *= uTint; c = aces(c); c = pow(c, vec3(1.0 / 2.2));
        float l = dot(c, vec3(0.3, 0.59, 0.11)); c = mix(vec3(l), c, uSat); c = mix(c, c * c * (3.0 - 2.0 * c), 0.28);
        vec2 q = (vU - 0.5) * vec2(min(uAsp, 1.8) / 1.5, 1.0); c *= 1.0 - 0.5 * smoothstep(0.32, 1.05, length(q));
        c += (fract(sin(dot(vU + fract(uT), vec2(41.3, 289.1))) * 45758.5) - 0.5) * 0.018;
        gl_FragColor = vec4(mix(c, vec3(1.0, 0.99, 0.96), uWhite), 1.0); }`);
    this.size = new THREE.Vector2(); this.v = new V3();
  }
  pass(m, to) { this.q.material = m; this.r.setRenderTarget(to); this.r.render(this.sc, this.cam); }
  draw(scene, camera, mood, sunDir, time, white) {
    const r = this.r, s = r.getDrawingBufferSize(this.size); if (window.Watch.g.px) window.Watch.g.px.value = s.y / 400; if (this.main.width !== s.x || this.main.height !== s.y) { this.main.setSize(s.x, s.y); for (let i = 0; i < 4; i++) { const k = 4 << i; this.a[i].setSize(Math.max(2, s.x / k | 0), Math.max(2, s.y / k | 0)); this.b[i].setSize(this.a[i].width, this.a[i].height); } }
    r.setRenderTarget(this.main); r.render(scene, camera);
    const sh = r.shadowMap.autoUpdate; r.shadowMap.autoUpdate = false;
    this.bright.uniforms.t.value = this.main.texture; this.bright.uniforms.uE.value = mood.exp; this.pass(this.bright, this.a[0]);
    for (let i = 0; i < 4; i++) { const u = this.blur.uniforms, w = this.a[i].width, h = this.a[i].height; if (i) { u.t.value = this.a[i - 1].texture; u.d.value.set(0.5 / w, 0); this.pass(this.blur, this.a[i]); }
      for (let k = 0; k < 2; k++) { u.t.value = this.a[i].texture; u.d.value.set((1 + k) / w, 0); this.pass(this.blur, this.b[i]); u.t.value = this.b[i].texture; u.d.value.set(0, (1 + k) / h); this.pass(this.blur, this.a[i]); } }
    const u = this.mix.uniforms; u.t.value = this.main.texture; for (let i = 0; i < 4; i++) u['b' + i].value = this.a[i].texture;
    const v = this.v.copy(camera.position).addScaledVector(sunDir, 1000).project(camera); const f = camera.getWorldDirection(new V3()).dot(sunDir);
    const edge = Math.max(Math.abs(v.x), Math.abs(v.y)); u.uSun.value.set(v.x * 0.5 + 0.5, v.y * 0.5 + 0.5, f > 0 ? smooth(1.7, 0.8, edge) * smooth(0.1, 0.4, f) : 0);
    u.uE.value = mood.exp; u.uSat.value = mood.sat; u.uTint.value.set(...mood.tint); u.uT.value = time % 10; u.uAsp.value = s.x / s.y; u.uWhite.value = white || 0;
    r.setRenderTarget(null); this.pass(this.mix, null); r.shadowMap.autoUpdate = sh;
  }
}

// ------------------------------------------------------------------ everything for one place
function rainSoft(world, id) {
  if (!world.wMesh || !world.wMesh.isLineSegments) return;
  world.wMesh.material.opacity = id === 'ford' ? 0.07 : 0.16; world.wMesh.material.color.set('#dfe6ec');
}
export function dress(g, id, small) {
  const { world, crowd, scene, sun, hemi, look } = g, mood = MOOD[id];
  scene.fog.color.set(mood.fog); scene.fog.density = mood.fogD; sun.color.set(mood.sunC); sun.intensity = mood.sun; hemi.intensity = mood.hemi;
  sky(world, mood);
  world.terrain.material.dispose(); world.terrain.material = detail(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.96 }), 'ground', id === 'longbow' ? 1 : id === 'ford' ? 0.7 : 0, mood.mid);
  const ring = world.root.children.find((o) => o.geometry && o.geometry.type === 'RingGeometry'); if (ring) { world.root.remove(ring); ring.geometry.dispose(); ring.material.dispose(); world.root.add(farRange(world, look, mood)); }
  plant(world, look, id); meadow(world, look, mood, small); river(world, mood); motes(world, id);
  rainSoft(world, id);
  if (crowd) { ranks(crowd, world, mood); crowd.fireArrows.geometry.dispose(); crowd.fireArrows.geometry = new THREE.BoxGeometry(0.035, 0.035, 0.9); crowd.arrows.geometry.dispose(); crowd.arrows.geometry = new THREE.BoxGeometry(0.034, 0.034, 1.25); crowd.arrows.material.color.set(id === 'longbow' ? '#241a12' : '#3a2c1e'); }
  world.root.traverse((o) => { if (o.isMesh && o.material.isMeshStandardMaterial && o.material.color.getHexString() === '5d5a62' && !o.userData.done) { o.userData.done = 1; detail(o.material, 'stone'); } });
  g.portal.group.traverse((o) => { if (o.isMesh && o.material.isMeshStandardMaterial && o.material.color.getHexString() === '6e6a66') detail(o.material, 'rock'); });
  return mood;
}

// Fallen trunks to jump on the way.
export function trunks(world, list) {
  if (world.wLogs) { world.root.remove(world.wLogs); }
  const G = world.wLogs = new THREE.Group(); const m = detail(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95 }), 'rock');
  for (const [x, z, yaw] of list) {
    const M = new Mesher(), r = rng(Math.abs(x * 7 + z * 13) | 1), b = [0.34, 0.24, 0.17];
    M.limb([-2.9, 0, 0], [2.7, 0.06, 0.1], 0.42, 0.3, b, 10); for (let i = 0; i < 5; i++) { const u = -2 + r() * 4.4, a = r() * 3.1; M.limb([u, 0, 0], [u + 0.4, Math.sin(a) * 0.62, Math.cos(a) * 0.62], 0.08, 0.03, b, 5); }
    for (const e of [-1, 1]) for (let i = 0; i < 10; i++) { const a = i / 10 * 6.283, c = (i + 1) / 10 * 6.283, q = e < 0 ? 0.42 : 0.3, X = e < 0 ? -2.9 : 2.7, Y = e < 0 ? 0 : 0.06, Z = e < 0 ? 0 : 0.1; M.tri([X, Y, Z], [X, Y + Math.sin(a) * q, Z + Math.cos(a) * q], [X, Y + Math.sin(c) * q, Z + Math.cos(c) * q], [0.6, 0.45, 0.28], [0.5, 0.36, 0.22], [0.5, 0.36, 0.22], [e, 0, 0], [e, 0, 0], [e, 0, 0]); }
    const o = new THREE.Mesh(M.build(), m); m.side = THREE.DoubleSide; o.position.set(x, world.groundY(x, z) + 0.28, z); o.rotation.y = yaw; o.castShadow = o.receiveShadow = true; G.add(o);
  }
  world.root.add(G);
}

// More men, closer together, so the press of it reads from the hill.
export const MEN = { ford: 1.45, longbow: 2, steppe: 2.1, pass: 1.75, home: 1 };
export function muster(f, k) {
  if (!f.hosts) return; const H = f.hosts;
  if (f.id === 'ford') for (const [s, h] of H.entries()) {
    for (const r of h.regiments) r.x *= r.role === 'rider' ? 0.82 : 0.72;
    const foot = h.regiments.filter((r) => r.role === 'foot').slice(0, 5); for (const r of foot) h.regiments.push({ ...r, x: r.x + 32, z: r.z + (s ? 74 : -74) }); for (const r of h.reserves) r.x *= 0.72;
  }
  if (f.id === 'longbow') { const h = H[1]; for (const r of h.regiments.slice(0, 4)) h.regiments.push({ ...r, z: r.z + 60 }); }
  if (f.id === 'steppe') { const h = H[0], hb = h.regiments.filter((r) => r.role === 'horsebow'); hb.slice(0, 6).forEach((r, i) => { const a = i / 6 * 6.283 + 0.5; h.regiments.push({ ...r, x: Math.sin(a) * 150, z: Math.cos(a) * 150, face: a + Math.PI / 2, circle: 150 + (i % 2) * 14 }); }); }
  f.warmup = { ford: 38, longbow: 44, steppe: 18, pass: 42 }[f.id];
  const n = (h) => h.regiments.reduce((a, r) => a + r.n, 0); f.maxMen = Math.round((n(H[0]) + n(H[1])) * 1.55 + 900);
}
