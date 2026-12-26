// Watch me play, the weather for the big battles: a sky that changes through a chapter, storms, snow, rainbows and
// northern lights, dust and spray under the horses, fires, mist and the film grade. watch-look.js dresses the land first.
import * as THREE from 'three';
import { makeCinema } from '../shared/cinema.js';
import { crowdLight } from './watch-hosts.js';
import { MOOD } from './watch-look.js';
import { rng, clamp, lerp, smooth } from './noise.js';

const C = (h) => new THREE.Color(h), V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);

// ---------------------------------------------------------------------------------------------
// Light. Each mood is a whole look; a chapter drifts from one to another.
// elev/az: where the sun (or moon) stands. az 0 = +X, PI/2 = +Z.
// ---------------------------------------------------------------------------------------------
const base = { elev: 0.45, az: 2.6, sun: '#fff0d8', sunI: 4.2, hemi: '#bcd2f0', earth: '#5c5a40', hemiI: 0.9, top: '#3a6cb0', hor: '#cfdce8', glow: '#ffeec8', fog: '#b9c9d6', dens: 0.0011,
  cloud: 0.55, cloudLit: '#ffffff', cloudDark: '#8d9cb0', stars: 0, aurora: 0, bow: 0, rain: 0, snow: 0, wet: 0, bolt: 0, moon: 0, fires: 0.4, mist: 0.2, leaves: 0,
  exposure: 0.95, glowK: 0.5, shafts: 0.6, warmth: 0.05, sat: 1.05, contrast: 1.13, shade: [0, 0.004, 0.012], tint: '#fffaf0', vig: 0.26 };
const golden = { ...base, elev: 0.16, sun: '#ffb469', sunI: 6.2, hemi: '#a9bfe8', earth: '#7a6040', hemiI: 1.1, top: '#3c66a8', hor: '#ffd6a2', glow: '#ffb868', fog: '#e6c096', dens: 0.0012, cloud: 0.5, cloudLit: '#ffe0b4', cloudDark: '#a08aa0', shafts: 1.0, warmth: 0.1, exposure: 1.12 };
const night = { ...base, elev: 0.5, sun: '#9db8ff', sunI: 1.5, hemi: '#5a78c0', earth: '#2a2a3c', hemiI: 0.75, top: '#070d26', hor: '#22315f', glow: '#8fb0ff', fog: '#1d294c', dens: 0.0017, cloud: 0.3, cloudLit: '#6d84b8', cloudDark: '#141c38', stars: 1, moon: 1, fires: 1.6, shafts: 0.25, warmth: -0.06, sat: 1.1, exposure: 1.25, glowK: 0.75, vig: 0.42 };
export const MOODS = {
  day: base, golden, night,
  fore: { ...base, elev: 0.05, sun: '#ffb48c', sunI: 1.3, hemi: '#8fa6d8', earth: '#40415a', hemiI: 1.15, top: '#31477e', hor: '#e8b9a4', glow: '#ff9f78', fog: '#8f9dbd', dens: 0.0042, cloud: 0.35, cloudLit: '#ffc9b0', cloudDark: '#5a6690', stars: 0.35, fires: 1.3, mist: 1, shafts: 0.7, warmth: -0.04, exposure: 1.15 },
  dawn: { ...golden, elev: 0.12, dens: 0.0013, fog: '#e0bfa4', mist: 0.8, cloudDark: '#8f86a8' },
  bright: { ...base, elev: 0.5, cloud: 0.62, dens: 0.0009 },
  storm: { ...base, elev: 0.42, sun: '#b8c4d8', sunI: 1.9, hemi: '#93a3bb', earth: '#4a4e46', hemiI: 1.15, top: '#262d3a', hor: '#75818f', glow: '#b8c0cc', fog: '#667280', dens: 0.0023, cloud: 1, cloudLit: '#8b95a5', cloudDark: '#232935', rain: 1, wet: 1, bolt: 1, fires: 0.9, mist: 0.4, shafts: 0.2, warmth: -0.05, sat: 0.94, exposure: 1.08, contrast: 1.12, vig: 0.42 },
  after: { ...golden, elev: 0.24, sun: '#ffd49a', sunI: 6.4, top: '#3f5c86', hor: '#e8d3b4', fog: '#c2b8aa', dens: 0.0014, cloud: 0.8, cloudLit: '#ffe9c8', cloudDark: '#4e586c', bow: 1, rain: 0.22, wet: 1, mist: 0.5 },
  wood: { ...base, elev: 0.3, sun: '#ffd9a0', sunI: 4.4, hemi: '#c4c4c4', earth: '#6a5236', hemiI: 0.85, top: '#7b8ca0', hor: '#e6d2ac', glow: '#ffd694', fog: '#c9b48e', dens: 0.0034, cloud: 0.75, cloudLit: '#fff0d4', cloudDark: '#9a9488', rain: 0.12, wet: 0.5, leaves: 1, mist: 0.7, shafts: 1.1, warmth: 0.12 },
  grey: { ...base, elev: 0.5, sun: '#dcd8cc', sunI: 2.2, hemi: '#b4bcc4', earth: '#5a4c3a', hemiI: 1.15, top: '#69788a', hor: '#c2bfb0', glow: '#dcd4be', fog: '#a8a392', dens: 0.0021, cloud: 0.95, cloudLit: '#d2d0c6', cloudDark: '#5c6470', rain: 0.65, wet: 0.9, leaves: 0.5, mist: 0.5, shafts: 0.4, sat: 0.98 },
  sunset: { ...golden, elev: 0.055, sun: '#ff8a48', sunI: 5.6, hemi: '#8f98d0', earth: '#5a3c3a', hemiI: 0.85, top: '#2c4488', hor: '#ffa060', glow: '#ff7c3a', fog: '#d8906c', dens: 0.0012, cloud: 0.62, cloudLit: '#ffab74', cloudDark: '#5b4a78', fires: 0.9, shafts: 1.2, warmth: 0.18 },
  dusk: { ...golden, elev: 0.1, sun: '#b492d8', sunI: 1.6, hemi: '#7d92d4', earth: '#40384e', hemiI: 1.05, top: '#1c2c66', hor: '#e08e86', glow: '#ff9a70', fog: '#77709e', dens: 0.0016, cloud: 0.5, cloudLit: '#f0a09c', cloudDark: '#3d3f70', stars: 0.6, fires: 1.3, shafts: 0.5, warmth: 0, exposure: 1.15, glowK: 0.65 },
  ember: { ...golden, elev: 0.09, sun: '#ff7a40', sunI: 5.4, hemi: '#7c86c0', earth: '#523a40', hemiI: 1.15, top: '#1b2350', hor: '#f27a4a', glow: '#ff6a30', fog: '#6e4a5a', dens: 0.0019, cloud: 0.6, cloudLit: '#ff8a58', cloudDark: '#362b54', stars: 0.4, fires: 1.5, snow: 0.5, shafts: 0.9, warmth: 0.1, exposure: 1.1, glowK: 0.7 },
  snownight: { ...night, sunI: 2.8, hemiI: 1.0, exposure: 1.55, snow: 1, cloud: 0.55, dens: 0.0025, bolt: 0.35, fires: 1.8 },
  aurora: { ...night, elev: 0.6, sun: '#a4d4ff', sunI: 1.5, hemi: '#58a0b8', earth: '#2c3a52', hemiI: 0.95, top: '#050a20', hor: '#1a3a62', fog: '#1d3a58', dens: 0.0013, cloud: 0.04, aurora: 1.25, snow: 0.25, moon: 0, fires: 1.3 },
  pink: { ...golden, elev: 0.09, sun: '#ffb0a0', sunI: 4.2, hemi: '#b4bfec', earth: '#7a7a94', hemiI: 1.0, top: '#5577bb', hor: '#ffcbbb', glow: '#ffa890', fog: '#d6c2cc', dens: 0.0013, cloud: 0.4, cloudLit: '#ffd6cc', cloudDark: '#8f8ab4', snow: 0.12, fires: 0.7, mist: 0.6 },
};
const COLS = ['sun', 'hemi', 'earth', 'top', 'hor', 'glow', 'fog', 'cloudLit', 'cloudDark', 'tint'], NUMS = ['elev', 'az', 'sunI', 'hemiI', 'dens', 'cloud', 'stars', 'aurora', 'bow', 'rain', 'snow', 'wet', 'bolt', 'moon', 'fires', 'mist', 'leaves', 'exposure', 'glowK', 'shafts', 'warmth', 'sat', 'contrast', 'vig'];
const now = { shade: [0, 0, 0] }; for (const k of COLS) now[k] = C('#fff'); for (const k of NUMS) now[k] = 0; const tmpC = C('#fff');
export { now as light };
MOOD.home ||= { ...MOOD.ford, fogD: 0.0012, sat: 1.05 };

const GLSL_NOISE = 'float hh(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); } float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f); return mix(mix(hh(i), hh(i+vec2(1,0)), f.x), mix(hh(i+vec2(0,1)), hh(i+vec2(1,1)), f.x), f.y); }';

export function makeShow(G) {
  const { scene, renderer, camera, sun, hemi } = G;
  const phone = Math.min(innerWidth, innerHeight) < 600;
  const film = makeCinema(THREE, renderer, { scale: 1 });
  sun.shadow.mapSize.set(phone ? 2048 : 4096, phone ? 2048 : 4096); sun.shadow.map?.dispose(); sun.shadow.map = null; sun.shadow.normalBias = 0.25; sun.shadow.bias = -0.0005;
  let from = MOODS.day, to = MOODS.day, over = 1, went = 0, extra = {};
  const T = { value: 0 }, skyU = { uTop: { value: C('#fff') }, uHor: { value: C('#fff') }, uGlow: { value: C('#fff') }, uSun: { value: V(0, 1, 0) }, uTime: T, uCloud: { value: 0.4 }, uLit: { value: C('#fff') }, uDark: { value: C('#99a') }, uStars: { value: 0 }, uAur: { value: 0 }, uMoon: { value: 0 }, uFlash: { value: 0 }, uSunK: { value: 1 }, uBow: { value: 0 } };
  const skyMat = new THREE.ShaderMaterial({
    uniforms: skyU, side: THREE.BackSide, depthWrite: false, fog: false, toneMapped: false,
    vertexShader: 'varying vec3 vD; void main(){ vD = position; vec4 p = projectionMatrix * modelViewMatrix * vec4(position, 1.0); gl_Position = p.xyww; }',
    fragmentShader: `uniform vec3 uTop, uHor, uGlow, uSun, uLit, uDark; uniform float uTime, uCloud, uStars, uAur, uMoon, uFlash, uSunK, uBow; varying vec3 vD;
      float h2(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
      float n2(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*f*(f*(f*6.-15.)+10.); return mix(mix(h2(i), h2(i+vec2(1,0)), f.x), mix(h2(i+vec2(0,1)), h2(i+vec2(1,1)), f.x), f.y); }
      const mat2 R = mat2(0.8, 0.6, -0.6, 0.8);
      float fb(vec2 p){ float s = 0., a = .5; for (int i = 0; i < 5; i++) { s += a * n2(p); p = R * p * 2.07 + 3.1; a *= .5; } return s; }
      float fb3(vec2 p){ float s = 0., a = .5; for (int i = 0; i < 3; i++) { s += a * n2(p); p = R * p * 2.07 + 3.1; a *= .5; } return s; }
      void main(){
        vec3 d = normalize(vD), s = normalize(uSun); float y = max(d.y, 0.0);
        vec3 c = mix(uHor, uTop, 1.0 - exp(-y * 4.2));
        float sd = max(dot(d, s), 0.0);
        float low = exp(-y * 7.0);
        c += uGlow * uSunK * (pow(sd, 5.0) * 0.32 * (0.35 + low) + pow(sd, 40.0) * 0.45);
        // stars and moon sit behind the clouds
        if (uStars > 0.01) { vec2 q = d.xz / (0.35 + y) * 70.0; vec2 g = floor(q), f = fract(q) - 0.5; float r = h2(g);
          vec2 o = (vec2(h2(g + 7.1), h2(g + 3.7)) - 0.5) * 0.7; float tw = 0.7 + 0.3 * sin(uTime * (1.0 + r * 3.0) + r * 90.0);
          c += vec3(0.85, 0.92, 1.0) * smoothstep(0.09 * r + 0.02, 0.0, length(f - o)) * step(0.72, r) * tw * uStars * smoothstep(0.02, 0.25, y) * (0.5 + 2.2 * pow(r, 12.0)); 
          c += vec3(0.16, 0.2, 0.34) * pow(fb3(d.xz / (0.4 + y) * 3.0 + 4.0) * smoothstep(0.9, 0.0, abs(d.x * 0.7 + d.z * 0.5 - 0.1)), 2.0) * uStars * 0.7 * smoothstep(0.05, 0.4, y); }
        float disc = uMoon > 0.5 ? smoothstep(0.99955, 0.99965, sd) * 1.6 * (0.75 + 0.25 * n2(d.xy * 90.0)) : pow(sd, 1800.0) * 14.0;
        c += mix(uGlow, vec3(1.0), 0.4) * disc * uSunK;
        if (uAur > 0.01 && d.y > 0.02) { // curtains of light
          vec3 a = vec3(0.0); for (int i = 0; i < 14; i++) { float k = float(i) / 14.0; float hh = 0.55 + k * 0.9; vec2 p = d.xz / (d.y + 0.12) * hh;
            float w = fb3(p * vec2(0.7, 0.45) + vec2(uTime * 0.022, uTime * 0.012)); float r = 1.0 - abs(w * 2.0 - 0.94) * 3.4; r = max(r, 0.0); r *= r;
            float ray = 0.55 + 0.45 * n2(vec2(p.x * 9.0 + w * 14.0, uTime * 0.25)); a += mix(vec3(0.10, 0.95, 0.52), vec3(0.55, 0.22, 0.95), smoothstep(0.15, 1.0, k)) * r * ray * (1.0 - k) * (1.0 - k * 0.3); }
          c += a * 0.24 * uAur * smoothstep(0.02, 0.22, d.y) * smoothstep(1.3, 0.55, d.y); }
        // clouds: one deck, lit from the sun's side
        if (d.y > 0.0) {
          vec2 p = d.xz / (d.y + 0.09) * 0.62 + vec2(uTime * 0.006, uTime * 0.003);
          float dens = fb(p * 1.25); float cover = mix(0.72, 0.30, uCloud);
          float k = smoothstep(cover, cover + 0.24, dens);
          float toward = fb3(p * 1.25 + s.xz * 0.16); float lit = clamp(0.62 + (dens - toward) * 3.4 + 0.12, 0.0, 1.0);
          vec3 cc = mix(uDark, uLit, lit) + uGlow * uSunK * pow(sd, 6.0) * (0.55 + (1.0 - k) * 0.9);
          float wisp = smoothstep(0.45, 0.8, fb3(vec2(p.x * 0.35, p.y * 1.5) + 9.0)) * 0.32 * (1.0 - uCloud * 0.6);
          c = mix(c, mix(uLit, uHor, 0.3) + uGlow * uSunK * pow(sd, 8.0) * 0.4, wisp * smoothstep(0.05, 0.35, d.y));
          c = mix(c, cc, k * smoothstep(0.0, 0.13, d.y) * 0.94);
          c += vec3(0.75, 0.82, 1.0) * uFlash * (0.35 + k * 1.3);
        }
        if (uBow > 0.01) { float an = degrees(acos(clamp(dot(d, -s), -1.0, 1.0))); float b = (an - 39.5) / 3.6; vec3 rb = clamp(vec3(1.0 - abs(b - 0.92) * 2.4, 1.0 - abs(b - 0.5) * 2.4, 1.0 - abs(b - 0.12) * 2.4), 0.0, 1.0); c += (rb * 0.34 + step(an, 39.8) * 0.02) * uBow * smoothstep(-0.02, 0.06, d.y) * smoothstep(0.75, 0.3, d.y); }
        c = mix(c, uHor * 0.85, smoothstep(0.0, -0.12, d.y));
        gl_FragColor = vec4(c, 1.0); }`,
  });
  // ------------------------------------------------------------------ rain and snow: drawn round the camera on the graphics card
  const fallU = { uTime: T, uAt: { value: V() }, uAmt: { value: 0 }, uCol: { value: C('#cdd8e6') } };
  const quads = (n, seed) => { const g = new THREE.InstancedBufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([-0.5, 0, 0, 0.5, 0, 0, 0.5, 1, 0, -0.5, 1, 0], 3)); g.setIndex([0, 1, 2, 0, 2, 3]); const r = rng(seed), a = new Float32Array(n * 4); for (let i = 0; i < a.length; i++) a[i] = r(); g.setAttribute('aS', new THREE.InstancedBufferAttribute(a, 4)); g.instanceCount = n; return g; };
  const wrap = 'vec3 box = vec3(BX, 26.0, BX); vec3 w = aS.xyz * box; w.y -= uTime * FALL * (0.8 + aS.w * 0.4); w.xz += DRIFT; w = mod(w - uAt + box * 0.5, box) - box * 0.5 + uAt;';
  const rain = new THREE.Mesh(quads(phone ? 2200 : 5200, 3), new THREE.ShaderMaterial({ uniforms: fallU, transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
    vertexShader: `attribute vec4 aS; uniform float uTime, uAmt; uniform vec3 uAt; varying float vA; void main(){ ${wrap.replace(/BX/g, '46.0').replace('FALL', '24.0').replace('DRIFT', 'vec2(uTime * 3.0, uTime * 1.2)')}
      vec3 up = normalize(vec3(-0.13, 1.0, -0.05)), side = normalize(cross(up, w - cameraPosition)); float d = length(w - cameraPosition); vec3 p = w + side * position.x * (0.010 + d * 0.0009) + up * position.y * 1.3; vA = step(aS.w, uAmt) * smoothstep(1.2, 4.0, d) * (1.0 - smoothstep(14.0, 23.0, d)); gl_Position = projectionMatrix * viewMatrix * vec4(p, 1.0); if (vA < 0.01) gl_Position = vec4(2.0, 2.0, 2.0, 1.0); }`,
    fragmentShader: 'uniform vec3 uCol; varying float vA; void main(){ gl_FragColor = vec4(uCol, vA * 0.2); }' }));
  const flakeFS = 'uniform vec3 uCol; varying float vA; varying vec2 vQ; void main(){ float k = smoothstep(0.5, 0.1, length(vQ)); gl_FragColor = vec4(uCol, vA * k); }';
  const snowU = { ...fallU, uAmt: { value: 0 }, uCol: { value: C('#eef4ff') } };
  const snow = new THREE.Mesh(quads(phone ? 2600 : 6500, 5), new THREE.ShaderMaterial({ uniforms: snowU, transparent: true, depthWrite: false,
    vertexShader: `attribute vec4 aS; uniform float uTime, uAmt; uniform vec3 uAt; varying float vA; varying vec2 vQ; void main(){ ${wrap.replace(/BX/g, '52.0').replace('FALL', '1.9').replace('DRIFT', 'vec2(uTime * 2.2 + sin(uTime * 0.7 + aS.w * 40.0) * 1.2, uTime * 0.7 + cos(uTime * 0.6 + aS.x * 40.0))')}
      vec4 mv = viewMatrix * vec4(w, 1.0); float d = -mv.z; vQ = position.xy - vec2(0.0, 0.5); mv.xy += vQ * (0.035 + aS.w * 0.05); vA = step(aS.w * 0.98, uAmt) * smoothstep(0.8, 2.5, d) * (1.0 - smoothstep(18.0, 26.0, d)) * 0.9; gl_Position = projectionMatrix * mv; }`, fragmentShader: flakeFS }));
  for (const m of [rain, snow]) { m.frustumCulled = false; m.renderOrder = 8; m.visible = false; scene.add(m); }

  // ------------------------------------------------------------------ haze: dust behind the horses, mist on the river, smoke
  const HN = phone ? 900 : 1900, hz = { n: 0, at: 0, p: new Float32Array(HN * 4), c: new Float32Array(HN * 4), v: new Float32Array(HN * 3), life: new Float32Array(HN), age: new Float32Array(HN), s0: new Float32Array(HN), gr: new Float32Array(HN), a0: new Float32Array(HN), rise: new Float32Array(HN) };
  const hazeG = new THREE.InstancedBufferGeometry(); hazeG.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0], 3)); hazeG.setIndex([0, 1, 2, 0, 2, 3]);
  const hpA = new THREE.InstancedBufferAttribute(hz.p, 4).setUsage(THREE.DynamicDrawUsage), hcA = new THREE.InstancedBufferAttribute(hz.c, 4).setUsage(THREE.DynamicDrawUsage); hazeG.setAttribute('aP', hpA); hazeG.setAttribute('aC', hcA); hazeG.instanceCount = HN;
  const hazeU = { uTime: T, uSunC: { value: C('#fff') }, uAmb: { value: C('#fff') }, uSunD: skyU.uSun, uFog: { value: C('#fff') }, uDens: { value: 0.001 } };
  const haze = new THREE.Mesh(hazeG, new THREE.ShaderMaterial({ uniforms: hazeU, transparent: true, depthWrite: false,
    vertexShader: `attribute vec4 aP, aC; varying vec2 vQ; varying vec4 vC; varying float vS, vF; varying vec3 vDr; void main(){ vQ = position.xy; vC = aC; vS = fract(aP.x * 0.37 + aP.z * 0.71 + aP.w); vec4 mv = viewMatrix * vec4(aP.xyz, 1.0); float d = -mv.z; vDr = normalize(aP.xyz - cameraPosition); vF = d; vC.a *= smoothstep(1.0, 7.0, d - aP.w * 0.6); mv.xy += position.xy * aP.w * vec2(1.0, 0.72); gl_Position = projectionMatrix * mv; if (vC.a < 0.004) gl_Position = vec4(2.0); }`,
    fragmentShader: `uniform float uTime, uDens; uniform vec3 uSunC, uAmb, uSunD, uFog; varying vec2 vQ; varying vec4 vC; varying float vS, vF; varying vec3 vDr; ${GLSL_NOISE}
      void main(){ float r = length(vQ); vec2 q = vQ * 1.4 + vS * 37.0 + vec2(uTime * 0.05, -uTime * 0.03); float n = vn(q * 1.6) * 0.6 + vn(q * 3.7) * 0.4; float a = smoothstep(1.0, 0.15, r + (n - 0.5) * 0.75) * vC.a; if (a < 0.003) discard;
        float lit = 0.35 + 0.65 * smoothstep(-0.9, 0.9, vQ.y + (n - 0.5)); float fwd = pow(max(dot(vDr, uSunD), 0.0), 5.0); vec3 c = vC.rgb * (uAmb + uSunC * (0.45 * lit + fwd * 1.5)); c = mix(uFog, c, exp(-uDens * uDens * vF * vF)); gl_FragColor = vec4(c, a); }` }));
  haze.frustumCulled = false; haze.renderOrder = 6; scene.add(haze);
  function puff(x, y, z, size, life, alpha, color, { grow = 1.6, vx = 0, vy = 0.4, vz = 0 } = {}) {
    let i = hz.at; for (let q = 0; q < 14 && hz.life[i] > 4.9 && hz.age[i] < hz.life[i]; q++) i = (i + 1) % HN; hz.at = (i + 1) % HN; // long smoke is not pushed out by hoof dust hz.p.set([x, y, z, size], i * 4); hz.c.set([color.r, color.g, color.b, 0], i * 4); hz.v.set([vx, vy, vz], i * 3); hz.life[i] = life; hz.age[i] = 0; hz.s0[i] = size; hz.gr[i] = grow; hz.a0[i] = alpha;
  }
  function hazeStep(dt) { for (let i = 0; i < HN; i++) { if (hz.life[i] <= 0) continue; hz.age[i] += dt; const t = hz.age[i] / hz.life[i]; if (t >= 1) { hz.life[i] = 0; hz.c[i * 4 + 3] = 0; continue; } const k = 1 - dt * 0.5; for (let a = 0; a < 3; a++) { hz.v[i * 3 + a] *= k; hz.p[i * 4 + a] += hz.v[i * 3 + a] * dt; } hz.p[i * 4 + 3] = hz.s0[i] * (1 + hz.gr[i] * Math.sqrt(t)); hz.c[i * 4 + 3] = hz.a0[i] * Math.min(1, t * 7) * Math.pow(1 - t, 1.3); } hpA.needsUpdate = hcA.needsUpdate = true; }

  // ------------------------------------------------------------------ one place
  let W = null, fires = [], fill = null; const dustC = C('#b8a888'), lens = V();
  function enter(id, world, field, crowd, fx) {
    fires = []; W = { id, world, field, crowd, fx, army: null };
    world.sky.material.dispose(); world.sky.material = skyMat; if (world.wMesh) world.wMesh.visible = false; dustC.set({ ford: '#a59a80', longbow: '#8a7a62', steppe: '#d2b888', pass: '#9a96a4', home: '#b8a888' }[id]);
    fill = scene.children.find((o) => o.isDirectionalLight && o !== sun);
    if (crowd) { crowd.fireArrows.material.color.set('#ff8a30').multiplyScalar(4); crowd.torches.material.color.set('#ff9440').multiplyScalar(1.15); }
  }

  // ------------------------------------------------------------------ the battle's own weather
  const spray = C('#dfe9ee'), smokeC = C('#5a544e'); let boltT = 4, boltLife = 0, flash = 0, wasGame = 0, mistT = 0;
  const lampN = 5, lamps = []; for (let i = 0; i < lampN; i++) { const l = new THREE.PointLight('#ff8a3a', 0, 34, 1.7); scene.add(l); lamps.push(l); }
  function kick(dt, army) { // dust, spray and mud where the horses and the ranks move, near enough to see
    if (!army) return; const cx = camera.position.x, cz = camera.position.z, wetK = 1 - now.wet * 0.7, lvl = W.field.water ?? -999; const tries = Math.round(260 * Math.min(1, dt * 60));
    for (let q = 0; q < tries; q++) { const i = (Math.random() * army.max) | 0; if (army.state[i] !== 1) continue; const sp = army.speed[i]; if (sp < 1.4) continue; const x = army.px[i], z = army.pz[i], d = Math.hypot(x - cx, z - cz); if (d > 260) continue; const horse = army.kind[i] >= 3, y = army.py[i];
      if (y < lvl - 0.1) { if (d < 90) { for (let n = 0; n < 2; n++) W.fx.smoke.emit(x + (Math.random() - 0.5), lvl + 0.1, z + (Math.random() - 0.5), (Math.random() - 0.5) * 3 + army.vx[i] * 0.5, 2.4 + Math.random() * (horse ? 4 : 2), (Math.random() - 0.5) * 3 + army.vz[i] * 0.5, spray, 0.25 + Math.random() * 0.35, 0.7, { grav: 9, drag: 0.6, alpha: 0.7 }); if (horse && Math.random() < 0.4) puff(x, lvl + 0.5, z, 1.4, 1.1, 0.3, spray, { vy: 1.5, grow: 1.4 }); } continue; }
      if (Math.random() < (horse ? 0.5 : 0.07) * wetK) puff(x - army.vx[i] * 0.12, y + 0.35, z - army.vz[i] * 0.12, horse ? 1.3 : 0.8, horse ? 3.6 : 2.2, (horse ? 0.42 : 0.14) * wetK, dustC, { vx: army.vx[i] * 0.25, vz: army.vz[i] * 0.25, vy: 0.5, grow: horse ? 2.6 : 1.8 });
      else if (horse && now.wet > 0.4 && d < 50) W.fx.smoke.emit(x, y + 0.2, z, (Math.random() - 0.5) * 3 - army.vx[i] * 0.1, 2 + Math.random() * 3, (Math.random() - 0.5) * 3 - army.vz[i] * 0.1, C('#3a2d20'), 0.09 + Math.random() * 0.1, 0.8, { grav: 9, drag: 0.2 }); } }
  function mist(dt, focus) { if (now.mist < 0.05) return; mistT -= dt; if (mistT > 0) return; mistT = 0.22 / now.mist; const a = Math.random() * 6.28, r = 25 + Math.random() * 150, x = focus.x + Math.cos(a) * r, z = focus.z + Math.sin(a) * r, y = Math.max(W.world.groundY(x, z), W.field.water ?? -999); puff(x, y + 1.6 + Math.random() * 2, z, 13 + Math.random() * 14, 13, 0.11 * now.mist, C('#ffffff').lerp(now.fog, 0.4), { vx: 1.1, vy: 0.05, grow: 0.5 }); }
  function burn(x, z, size = 1, kind = 'fire') { fires.push({ x, y: W.world.groundY(x, z), z, size, kind, t: Math.random() }); }
  function fireStep(dt) { let L = 0; const near = fires.map((f) => ({ f, d: Math.hypot(f.x - camera.position.x, f.z - camera.position.z) })).sort((a, b) => a.d - b.d);
    for (const { f, d } of near) { f.t -= dt; if (L < lampN && f.kind === 'fire' && d < 140) { const l = lamps[L++]; l.position.set(f.x, f.y + 1.6 * f.size, f.z); l.intensity = (90 + 25 * Math.sin(T.value * 13 + f.x) + 12 * Math.sin(T.value * 29 + f.z)) * f.size * now.fires; }
      if (f.t > 0) continue; f.t = f.kind === 'fire' ? 0.05 : 0.5; if (f.kind === 'fire' && d < 220) { for (let n = 0; n < 2; n++) W.fx.glow.emit(f.x + (Math.random() - 0.5) * 0.7 * f.size, f.y + 0.6, f.z + (Math.random() - 0.5) * 0.7 * f.size, 0, 2.2 + Math.random() * 2, 0, n ? W.fx.col.fireCore : W.fx.col.fire, 0.95 * f.size, 0.5 + Math.random() * 0.4, { drag: 0.6, grow: -0.4 }); if (Math.random() < 0.12) W.fx.glow.emit(f.x, f.y + 1, f.z, (Math.random() - 0.5) * 2, 3 + Math.random() * 3, (Math.random() - 0.5) * 2, W.fx.col.fireCore, 0.07, 2.4, { drag: 0.3 }); }
      if (f.kind === 'smoke' || Math.random() < 0.05) puff(f.x + (Math.random() - 0.5) * 3, f.y + 2 + (f.kind === 'smoke' ? 3 : 0), f.z, f.kind === 'smoke' ? 5 * f.size : 1.2, f.kind === 'smoke' ? 17 : 5, f.kind === 'smoke' ? 0.3 : 0.12, smokeC, { vy: f.kind === 'smoke' ? 5.5 : 2, vx: 2.2, grow: 3 }); }
    for (; L < lampN; L++) lamps[L].intensity = 0; }

  // what a spell leaves hanging in the air
  const bursts = [], ash = C('#6b6058'); function burst(p, wait, k = 1) { bursts.push({ p: p.clone(), t: wait, k }); }
  function burstStep(dt) { for (let i = bursts.length - 1; i >= 0; i--) { const b = bursts[i]; if ((b.t -= dt) > 0) continue; bursts.splice(i, 1); for (let n = 0; n < 20; n++) { const a = Math.random() * 6.28, r = Math.random() * 4; puff(b.p.x + Math.cos(a) * r, b.p.y + 1 + Math.random() * 3, b.p.z + Math.sin(a) * r, 1.6 + Math.random() * 2.2, 5 + Math.random() * 3, 0.42 * b.k, n % 3 ? ash : dustC, { vx: Math.cos(a) * 4, vz: Math.sin(a) * 4, vy: 2 + Math.random() * 4.5, grow: 2.2 }); } } }

  function mood(a, b = a, secs = 1, more = {}) { from = { ...MOODS[a], ...more }; to = { ...MOODS[b], ...more, ...(more.end || {}) }; over = secs; went = 0; extra = more; boltT = 3 + Math.random() * 4; }
  function draw(dt, focus, opt = {}) {
    T.value += dt; went += dt; const t = smooth(0, 1, Math.min(1, went / over)); for (const k of NUMS) now[k] = lerp(from[k], to[k], t); for (const k of COLS) now[k].set(from[k]).lerp(tmpC.set(to[k]), t); for (let i = 0; i < 3; i++) now.shade[i] = lerp(from.shade[i], to.shade[i], t);
    const S = skyU.uSun.value.set(Math.cos(now.elev) * Math.cos(now.az), Math.sin(now.elev), Math.cos(now.elev) * Math.sin(now.az));
    // lightning, near and far
    const mine = skyU.uFlash.value > wasGame + 0.2 ? skyU.uFlash.value : 0; if (mine) flash = Math.max(flash, 0.8); if (now.bolt > 0.05 && !opt.calm) { boltT -= dt; if (boltT <= 0) { boltT = (3 + Math.random() * 8) / now.bolt; flash = 0.9; if (Math.random() < 0.6 && W) { const f = V(); camera.getWorldDirection(f); const d = 170 + Math.random() * 260, a = Math.atan2(f.x, f.z) + (Math.random() - 0.5) * 0.8, x = camera.position.x + Math.sin(a) * d, z = camera.position.z + Math.cos(a) * d; W.fx.lightning(V(x, W.world.groundY(x, z), z), null); } } }
    flash = Math.max(0, flash - dt * 2.4); const fl = flash * (0.6 + 0.4 * Math.sin(T.value * 70)); skyU.uFlash.value = wasGame = fl; 
    skyU.uTop.value.copy(now.top); skyU.uHor.value.copy(now.hor); skyU.uGlow.value.copy(now.glow); skyU.uCloud.value = now.cloud; skyU.uLit.value.copy(now.cloudLit); skyU.uDark.value.copy(now.cloudDark); skyU.uStars.value = now.stars; skyU.uAur.value = now.aurora; skyU.uMoon.value = now.moon; skyU.uBow.value = now.bow * smooth(0.3, 0.9, t); skyU.uSunK.value = Math.min(1, 0.15 + now.sunI * 0.2) * (1 - now.rain * 0.6);
    scene.fog.color.copy(now.fog); scene.fog.density = now.dens; sun.color.copy(now.sun); sun.intensity = now.sunI + fl * 5; hemi.color.copy(now.hemi); hemi.groundColor.copy(now.earth); hemi.intensity = now.hemiI * 2.0 + fl * 1.6;
    // shadows follow what the camera looks at, in whole steps so edges don't crawl
    const f = V(); camera.getWorldDirection(f); const reach = opt.reach || 60, sc = sun.shadow.camera; if (sc.right !== reach) { sc.left = sc.bottom = -reach; sc.right = sc.top = reach; sc.near = 1; sc.far = 700; sc.updateProjectionMatrix(); } const px = reach * 2 / sun.shadow.mapSize.x * 8; let tx = camera.position.x + f.x * reach * 0.62, tz = camera.position.z + f.z * reach * 0.62; tx = Math.round(tx / px) * px; tz = Math.round(tz / px) * px; const ty = W ? W.world.groundY(tx, tz) : 0; sun.target.position.set(tx, ty, tz); sun.position.set(tx, ty, tz).addScaledVector(S, 320); sun.target.updateMatrixWorld();
    if (fill) { fill.position.copy(camera.position); fill.target.position.copy(focus); fill.target.updateMatrixWorld(); fill.color.copy(now.hemi); fill.intensity = 0.35 + now.hemiI * 0.4; }
    const sk = Math.min(1.7, now.sunI * 0.32); hazeU.uSunC.value.copy(now.sun).multiplyScalar(sk); hazeU.uAmb.value.copy(now.hemi).multiplyScalar(now.hemiI * 0.42).addScalar(fl * 0.4); hazeU.uFog.value.copy(now.fog); hazeU.uDens.value = now.dens; crowdLight.uSunD.value.copy(S); crowdLight.uRim.value.copy(now.sun).multiplyScalar(sk * 0.6);
    if (W) { const w = W.world; if (w.water) { const u = w.water.material.uniforms; if (u.uSkyL) { u.uSkyL.value.copy(now.hor); u.uSkyH.value.copy(now.top).lerp(now.cloudLit, 0.4); u.uSunC.value.copy(now.sun).multiplyScalar(now.sunI); u.uSunD.value.copy(S); } } if (W.crowd?.shade) { const len = Math.min(3.4, Math.hypot(S.x, S.z) / Math.max(0.12, S.y)); W.crowd.shade.material.uniforms.uLen.value.set(-S.x, -S.z).normalize().multiplyScalar(len * 1.6); } if (W.crowd) { W.crowd.impMat.uniforms.fogDensity.value = now.dens; W.crowd.impMat.uniforms.uTint.value.copy(now.hemi).multiplyScalar(now.hemiI * 0.4).add(tmpC.copy(now.sun).multiplyScalar(sk * (0.24 - 0.17 * f.dot(S)))); } kick(dt, W.army || null); mist(dt, camera.position); fireStep(dt); }
    if (W?.fx?.light) W.fx.light.intensity = Math.min(W.fx.light.intensity, 150); // a fireball lights the men without bleaching them
    burstStep(dt); hazeStep(dt); if (G.px) G.px.value = renderer.domElement.height / 400; if (G.tone) G.tone.value.set(...[0, 0, 0].map((_, i) => Math.min(1.1, hazeU.uAmb.value.toArray()[i] * 0.8 + hazeU.uSunC.value.toArray()[i] * 0.35)), 0.15);
    fallU.uAt.value.copy(camera.position).addScaledVector(f, 9); fallU.uAmt.value = now.rain; fallU.uCol.value.copy(now.hor).multiplyScalar(0.75); snowU.uAmt.value = now.snow; snowU.uCol.value.copy(now.hemi).multiplyScalar(0.4 + now.hemiI * 0.35).addScalar(0.12); rain.visible = now.rain > 0.02; snow.visible = now.snow > 0.02;
    const L = film.look; L.exposure = now.exposure; L.glow = now.glowK; L.shafts = now.shafts * 0.8; L.warmth = now.warmth; L.saturation = now.sat; L.contrast = now.contrast; L.vignette = now.vig; L.shadows.setRGB(...now.shade); L.lights.copy(now.tint); L.shaftTint.copy(now.glow); L.rush = opt.rush || 0; L.flash = fl * 0.04; L.fringe = 0.0007; film.sun.copy(S);
    film.render(scene, camera, dt);
  }
  addEventListener('resize', () => film.resize());
  return { film, enter, mood, draw, puff, burn, burst, light: now, bolt: () => { boltT = 0; }, set army(a) { if (W) W.army = a; }, get tris() { return renderer.info.render.triangles; } };
}
