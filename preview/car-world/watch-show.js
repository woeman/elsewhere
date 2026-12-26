// Watch me play, the look: sky, light, weather, dust, smoke, tyre marks, verges and the film grade.
// Only loaded with ?watch=1. It dresses the world that world.js built and changes no rules.
import * as THREE from 'three';
import { makeCinema } from '../shared/cinema.js';
import { ground, groundRaw, roadAt, coastZ, inLoch, seasonUniforms, skyUniforms, waterUniforms, roadMaterials, seasonBlend, HALF, roads } from './world.js';
import { makeTrees } from './watch-trees.js';
import { makeGlass } from './watch-glass.js';
import { makeNoise, rng, clamp, lerp, smooth } from './noise.js';

const C = (h) => new THREE.Color(h);
const NZ = makeNoise(23);

// ---------------------------------------------------------------------------------------------
// Light. Each mood is a whole look; a chapter can drift from one to another.
// elev/azim: where the sun (or moon) stands. az 0 = +X, PI/2 = +Z (south, over the sea).
// ---------------------------------------------------------------------------------------------
const base = { elev: 0.7, az: 2.2, sun: '#fff0d8', sunI: 3.4, hemi: '#cfe0f5', earth: '#5c6448', hemiI: 0.5, env: 0.55, top: '#3d74bd', hor: '#cfdfec', glow: '#ffeec8', fog: '#c6d6e2', near: 180, far: 2700,
  cloud: 0.45, cloudLit: '#ffffff', cloudDark: '#9fb0c4', stars: 0, aurora: 0, rain: 0, wet: 0, bolt: 0, lamps: 0, moon: 0,
  exposure: 0.92, glowK: 0.5, shafts: 0.45, warmth: 0.05, sat: 1.06, contrast: 1.07, shade: [0, 0.004, 0.012], tint: '#fffaf0', vig: 0.3 };
export const MOODS = {
  day: base,
  morning: { ...base, elev: 0.3, az: 0.35, sun: '#ffdcae', sunI: 3.5, top: '#4f82c0', hor: '#f0dcc0', glow: '#ffd9a0', fog: '#dcd3c4', near: 90, far: 2100, cloud: 0.35, cloudLit: '#fff0dc', cloudDark: '#b7aebc', shafts: 0.8, warmth: 0.16 },
  mist: { ...base, elev: 0.2, az: 0.2, sun: '#ffd3a4', sunI: 2.6, hemiI: 0.6, top: '#7b9cc0', hor: '#efdcc6', glow: '#ffdcb0', fog: '#e0d5c8', near: 12, far: 900, cloud: 0.2, cloudLit: '#fff2e2', cloudDark: '#c4bcc4', shafts: 1.0, warmth: 0.12, sat: 0.98, contrast: 1.0 },
  gold: { ...base, elev: 0.17, az: 2.5, sun: '#ffb068', sunI: 4.4, hemi: '#a8bede', earth: '#6b5236', hemiI: 0.42, env: 0.5, top: '#3f6cab', hor: '#ffd19a', glow: '#ffb668', fog: '#edc79c', near: 120, far: 2300, cloud: 0.5, cloudLit: '#ffdcae', cloudDark: '#9c8ba0', exposure: 0.9, glowK: 0.6, shafts: 0.95, warmth: 0.3, shade: [0.004, 0.004, 0.018], tint: '#fff2dc' },
  sunset: { ...base, elev: 0.065, az: 1.95, sun: '#ff8648', sunI: 4.4, hemi: '#8b93c6', earth: '#5a3c3a', hemiI: 0.42, env: 0.55, top: '#2f4a8e', hor: '#ff9d5c', glow: '#ff7c3a', fog: '#d9907a', near: 90, far: 2300, cloud: 0.62, cloudLit: '#ffa671', cloudDark: '#6e5a86', lamps: 0.5, exposure: 0.95, glowK: 0.7, shafts: 1.0, warmth: 0.28, sat: 1.1, shade: [0.008, 0.002, 0.024], tint: '#ffeeda' },
  dusk: { ...base, elev: 0.14, az: 2.1, sun: '#a88fd0', sunI: 0.9, hemi: '#6f86c4', earth: '#3a3448', hemiI: 0.55, env: 0.6, top: '#1c2c62', hor: '#d98a86', glow: '#ff9a70', fog: '#74709c', near: 60, far: 1900, cloud: 0.5, cloudLit: '#e79a9a', cloudDark: '#41477a', stars: 0.35, lamps: 1, exposure: 1.12, glowK: 0.85, shafts: 0.3, warmth: -0.05, shade: [0.006, 0.006, 0.03], tint: '#fff0f0' },
  night: { ...base, elev: 0.55, az: 2.6, sun: '#9db8ff', sunI: 0.75, hemi: '#4a66aa', earth: '#1c2233', hemiI: 0.42, env: 0.5, top: '#060b20', hor: '#1d2d58', glow: '#8fb0ff', fog: '#182443', near: 60, far: 1700, cloud: 0.28, cloudLit: '#5d74a8', cloudDark: '#0f1733', stars: 1, moon: 1, lamps: 1, exposure: 1.25, glowK: 1.0, shafts: 0.12, warmth: -0.12, sat: 1.05, shade: [0, 0.006, 0.026], tint: '#f2f6ff', vig: 0.4 },
  aurora: { ...base, elev: 0.62, az: 2.9, sun: '#a9c8ff', sunI: 0.7, hemi: '#4f8fa8', earth: '#24324a', hemiI: 0.55, env: 0.6, top: '#050a1e', hor: '#17335a', glow: '#8fd0ff', fog: '#1c3454', near: 90, far: 2000, cloud: 0.05, cloudLit: '#5d8fa8', cloudDark: '#0f2033', stars: 1, aurora: 1, moon: 1, lamps: 1, exposure: 1.3, glowK: 1.0, shafts: 0, warmth: -0.14, sat: 1.12, shade: [0, 0.01, 0.026], tint: '#eefaff', vig: 0.4 },
  storm: { ...base, elev: 0.4, az: 2.2, sun: '#aeb9cc', sunI: 1.0, hemi: '#8b99ae', earth: '#3f443e', hemiI: 0.6, env: 0.6, top: '#2b3340', hor: '#77828e', glow: '#b8c0cc', fog: '#6d7883', near: 25, far: 1100, cloud: 1.0, cloudLit: '#8d96a4', cloudDark: '#2a303a', rain: 1, wet: 1, bolt: 1, lamps: 1, exposure: 1.3, glowK: 0.7, shafts: 0, warmth: -0.12, sat: 0.95, contrast: 1.1, shade: [0, 0.006, 0.014], tint: '#f2f6fa', vig: 0.42 },
  rain: { ...base, elev: 0.34, az: 0.5, sun: '#ffe6c4', sunI: 2.0, hemi: '#aebccc', earth: '#565f48', hemiI: 0.6, env: 0.65, top: '#5c7898', hor: '#d9d6cc', glow: '#ffe2b4', fog: '#bcc4c8', near: 50, far: 1700, cloud: 0.85, cloudLit: '#f2eee6', cloudDark: '#76828f', rain: 0.55, wet: 1, lamps: 0.6, exposure: 0.98, glowK: 0.65, shafts: 0.6, warmth: 0.02, sat: 0.98 },
  snow: { ...base, elev: 0.26, az: 0.9, sun: '#ffdcc0', sunI: 2.5, hemi: '#b9cbe8', earth: '#a4aec2', hemiI: 0.4, env: 0.45, top: '#6d8cbc', hor: '#eee2dc', glow: '#ffdcc0', fog: '#dfe2ea', near: 60, far: 1600, cloud: 0.55, cloudLit: '#fff4ee', cloudDark: '#a8b2c8', exposure: 0.72, glowK: 0.45, shafts: 0.6, warmth: 0.02, contrast: 1.12, shade: [0, 0.006, 0.02] },
};
const COLS = ['sun', 'hemi', 'earth', 'top', 'hor', 'glow', 'fog', 'cloudLit', 'cloudDark', 'tint'];
const NUMS = ['elev', 'az', 'sunI', 'hemiI', 'env', 'near', 'far', 'cloud', 'stars', 'aurora', 'rain', 'wet', 'bolt', 'lamps', 'moon', 'exposure', 'glowK', 'shafts', 'warmth', 'sat', 'contrast', 'vig'];
const now = { shade: [0, 0, 0] }; for (const k of COLS) now[k] = C('#fff'); for (const k of NUMS) now[k] = 0;
function mixMood(a, b, t) {
  for (const k of NUMS) now[k] = lerp(a[k], b[k], t);
  for (const k of COLS) now[k].set(a[k]).lerp(tmpC.set(b[k]), t);
  for (let i = 0; i < 3; i++) now.shade[i] = lerp(a.shade[i], b.shade[i], t);
}
const tmpC = C('#fff');

// ---------------------------------------------------------------------------------------------
export function makeShow(G) {
  const { scene, renderer, camera } = G;
  const film = makeCinema(THREE, renderer, { scale: 1 });
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  let hemi, sun, skyMesh, terrainMat = null; const lamps = [], hide = [];
  scene.traverse((o) => {
    if (o.isHemisphereLight) hemi = o; else if (o.isDirectionalLight) sun = o;
    else if (o.isMesh && o.geometry.attributes.aBiome) terrainMat = o.material;
    else if (o.isMesh && o.material.uniforms?.uTop) skyMesh = o;
    else if (o.isPoints) hide.push(o);
    else if (o.isGroup && o.children.length > 30 && o.children[0].isSprite) hide.push(o);
    if (o.isMesh && o.material.emissive && o.material.emissiveIntensity > 0.1 && o.material.emissiveIntensity < 0.2) lamps.push(o.material);
  });
  for (const o of hide) o.visible = false;

  // ------------------------------------------------------------------ sky
  const skyU = { ...skyUniforms, uTime: { value: 0 }, uCloud: { value: 0.4 }, uLit: { value: C('#fff') }, uDark: { value: C('#99a') }, uStars: { value: 0 }, uAur: { value: 0 }, uMoon: { value: 0 }, uFlash: { value: 0 }, uSunK: { value: 1 } };
  const skyMat = new THREE.ShaderMaterial({
    uniforms: skyU, side: THREE.BackSide, depthWrite: false, fog: false, toneMapped: false,
    vertexShader: 'varying vec3 vD; void main(){ vD = position; vec4 p = projectionMatrix * modelViewMatrix * vec4(position, 1.0); gl_Position = p; }',
    fragmentShader: `uniform vec3 uTop, uHor, uGlow, uSun, uLit, uDark; uniform float uTime, uCloud, uStars, uAur, uMoon, uFlash, uSunK; varying vec3 vD;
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
        c = mix(c, uHor * 0.85, smoothstep(0.0, -0.12, d.y));
        gl_FragColor = vec4(c, 1.0); }`,
  });
  if (skyMesh) { skyMesh.material = skyMat; skyMesh.geometry = new THREE.SphereGeometry(5200, 48, 32); }
  // the world mirrored in paint and wet tarmac: the sky, baked small, remade now and then
  const pm = new THREE.PMREMGenerator(renderer), envScene = new THREE.Scene();
  const envSky = new THREE.Mesh(new THREE.SphereGeometry(50, 32, 20), skyMat); envSky.frustumCulled = false; envScene.add(envSky);
  const envLand = new THREE.Mesh(new THREE.SphereGeometry(40, 32, 8, 0, Math.PI * 2, Math.PI * 0.503, Math.PI * 0.497), new THREE.MeshBasicMaterial({ color: '#556', side: THREE.BackSide })); envScene.add(envLand);
  let envRT = null, envAge = 1e9;
  function bakeEnv() {
    envLand.material.color.copy(now.fog).lerp(seasonUniforms.uGrass.value, 0.65).multiplyScalar(0.55 * Math.min(1, 0.25 + now.sunI * 0.3));
    const keep = skyU.uFlash.value; skyU.uFlash.value = 0;
    const next = pm.fromScene(envScene, 0.015, 0.1, 100); skyU.uFlash.value = keep;
    scene.environment = next.texture; envRT?.dispose(); envRT = next; envAge = 0;
  }

  // ------------------------------------------------------------------ land: detail, and wet when it rains
  const landU = { uWet: { value: 0 }, uSnowy: { value: 0 } };
  if (terrainMat) {
    const first = terrainMat.onBeforeCompile;
    terrainMat.onBeforeCompile = (sh) => {
      first(sh); Object.assign(sh.uniforms, landU);
      sh.fragmentShader = sh.fragmentShader
        .replace('uniform float uFlowerAmt,', 'uniform float uWet; uniform float uFlowerAmt,')
        .replace('vec4 diffuseColor = vec4( col, opacity );', `
  float camD = length(vWPos - cameraPosition); float nearK = 1.0 - smoothstep(14.0, 150.0, camD);
  float d1 = vn(p * 1.7), d2 = vn(p * 6.3 + 4.0), d3 = vn(p * 0.35 + 9.0);
  col *= mix(1.0, 0.62 + 0.36 * d1 + 0.4 * d2, nearK * 0.8) * (0.86 + 0.28 * d3);
  col *= 1.0 - uWet * 0.28;
  vec4 diffuseColor = vec4( col, opacity );`)
        .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
  { float e = 0.35; float hh = vn(vWPos.xz * 1.6); vec2 g = vec2(vn((vWPos.xz + vec2(e, 0.0)) * 1.6) - hh, vn((vWPos.xz + vec2(0.0, e)) * 1.6) - hh);
    float kk = 0.42 * (1.0 - smoothstep(10.0, 120.0, length(vWPos - cameraPosition)));
    normal = normalize(normal - (viewMatrix * vec4(g.x, 0.0, g.y, 0.0)).xyz * kk); }`);
    };
    terrainMat.needsUpdate = true;
  }
  // roads: packed snow with the wheel tracks worn through, puddles in the rain
  for (const [name, m] of Object.entries(roadMaterials)) {
    m.onBeforeCompile = (sh) => { Object.assign(sh.uniforms, landU);
      sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWR; varying vec2 vUR;').replace('#include <begin_vertex>', '#include <begin_vertex>\n vWR = position; vUR = uv;');
      sh.fragmentShader = sh.fragmentShader.replace('#include <common>', `#include <common>
        uniform float uWet, uSnowy; varying vec3 vWR; varying vec2 vUR; float gPud, gSno;
        float rh(vec2 p){ return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); } float rn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f); return mix(mix(rh(i), rh(i+vec2(1,0)), f.x), mix(rh(i+vec2(0,1)), rh(i+vec2(1,1)), f.x), f.y); }`)
        .replace('#include <map_fragment>', `#include <map_fragment>
          float r1 = rn(vWR.xz * 0.33), r2 = rn(vWR.xz * 1.9 + 3.0), r3 = rn(vWR.xz * 7.0), lane = abs(fract(vUR.x * 2.0) - 0.5) * 2.0, track = smoothstep(0.42, 0.12, abs(lane - 0.5));
          diffuseColor.rgb *= 0.86 + 0.28 * rn(vWR.xz * 0.12 + 5.0) * (0.7 + 0.6 * r3);
          gPud = uWet * smoothstep(0.50, 0.78, r1 * 0.6 + r2 * 0.12 + track * 0.24); diffuseColor.rgb *= 1.0 - gPud * 0.45;
          gSno = uSnowy * clamp(1.05 - track * (0.42 + 0.5 * r1) + (r2 - 0.5) * 0.5, 0.0, 1.0); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.70, 0.75, 0.83) * (0.82 + 0.26 * r3), smoothstep(0.25, 0.75, gSno) * 0.93);`)
        .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = mix(roughnessFactor, 0.14, gPud); roughnessFactor = mix(roughnessFactor, 0.9, gSno);'); };
    m.needsUpdate = true;
  }

  // ------------------------------------------------------------------ grass, heather and gorse beside the road
  const TILE = 14, GN = 9, PER = 330;
  const tuft = new THREE.BufferGeometry();
  { const p = [], y = [], ix = []; const r = rng(4); let v = 0;
    for (let b = 0; b < 6; b++) { const a = r() * 6.28, lean = 0.25 + r() * 0.5, wd = 0.035 + r() * 0.03, ox = (r() - 0.5) * 0.36, oz = (r() - 0.5) * 0.36, h = 0.6 + r() * 0.5, cx = Math.cos(a), sx = Math.sin(a);
      for (const [t, w] of [[0, 1], [0.5, 0.75], [1, 0]]) for (const sd of (t === 1 ? [0] : [-1, 1])) { p.push(ox + cx * wd * w * sd - sx * lean * t * t * 0.7, h * t, oz + sx * wd * w * sd + cx * lean * t * t * 0.7); y.push(t); }
      ix.push(v, v + 1, v + 2, v + 1, v + 3, v + 2, v + 2, v + 3, v + 4); v += 5; }
    tuft.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); tuft.setAttribute('aY', new THREE.Float32BufferAttribute(y, 1)); tuft.setIndex(ix); }
  const gN = GN * GN * PER, gGeo = new THREE.InstancedBufferGeometry(); gGeo.index = tuft.index; gGeo.setAttribute('position', tuft.attributes.position); gGeo.setAttribute('aY', tuft.attributes.aY);
  const gPos = new THREE.InstancedBufferAttribute(new Float32Array(gN * 4), 4), gCol = new THREE.InstancedBufferAttribute(new Float32Array(gN * 4), 4); gPos.setUsage(THREE.DynamicDrawUsage); gCol.setUsage(THREE.DynamicDrawUsage);
  gGeo.setAttribute('aP', gPos); gGeo.setAttribute('aC', gCol); gGeo.instanceCount = gN;
  const lightU = { uSunC: { value: C('#fff') }, uSunD: skyUniforms.uSun, uAmb: { value: C('#889') }, uFogC: { value: scene.fog.color }, uFogN: { value: 100 }, uFogF: { value: 2000 }, uLampP: { value: new THREE.Vector3() }, uLampD: { value: new THREE.Vector3(0, 0, 1) }, uLampK: { value: 0 } };
  const lampGLSL = 'uniform vec3 uLampP, uLampD; uniform float uLampK; float lampAt(vec3 w){ vec3 q = w - uLampP; float d = length(q); return uLampK * smoothstep(0.86, 0.97, dot(q / max(d, 0.1), uLampD)) * 26.0 / (30.0 + d * d * 0.35); }';
  const gMat = new THREE.ShaderMaterial({ side: THREE.DoubleSide,
    uniforms: { ...seasonUniforms, ...lightU, uTime: { value: 0 }, uAt: { value: new THREE.Vector3() }, uWind: { value: 1 }, uReach: { value: TILE * GN * 0.5 } },
    vertexShader: `attribute float aY; attribute vec4 aP, aC; uniform float uTime, uWind, uReach; uniform vec3 uAt; varying vec3 vC; varying float vY, vF, vL; varying vec3 vW;
      uniform vec3 uGrass, uGrass2, uMoor, uHeather, uForest, uVerge, uFlowers, uSnow; uniform float uSnowAmt, uSnowLine, uFlowerAmt;
      void main(){
        float a = aC.y * 6.28, c = cos(a), s = sin(a); vec3 p = position; p.xz = vec2(p.x * c - p.z * s, p.x * s + p.z * c);
        float d = length(aP.xz - uAt.xz); float k = aP.w * (1.0 - smoothstep(uReach * 0.62, uReach * 0.95, d)) * smoothstep(0.9, 4.2, distance(aP.xz, cameraPosition.xz));
        float bush = step(0.5, aC.z); p *= vec3(0.8 + bush * 0.7, 0.62 + aC.x * 0.45, 0.8 + bush * 0.7) * k;
        float w = sin(uTime * 1.9 + aP.x * 0.21 + aP.z * 0.17) + 0.6 * sin(uTime * 4.3 + aP.x * 0.9); p.xz += vec2(0.09, 0.05) * w * aY * aY * k * uWind;
        vec3 q = aP.xyz + p; vW = q; vY = aY;
        float biomeMoor = aC.w; vec3 g = mix(uGrass, uGrass2, aC.x); g = mix(g, uMoor, biomeMoor * 0.7); g = mix(g, uVerge, 0.25);
        vec3 fl = mix(mix(uHeather, uFlowers, 0.5), uFlowers, fract(aC.x * 7.0)); g = mix(g, fl, bush * uFlowerAmt * smoothstep(0.35, 0.8, aY));
        float sn = uSnowAmt * smoothstep(uSnowLine - 35.0, uSnowLine + 35.0, aP.y); g = mix(g, uSnow * 0.9, sn * (0.45 + 0.5 * aY));
        vC = g; vec4 mv = viewMatrix * vec4(q, 1.0); vF = -mv.z; vL = 0.0; gl_Position = projectionMatrix * mv; }`,
    fragmentShader: `uniform vec3 uSunC, uSunD, uAmb, uFogC; uniform float uFogN, uFogF; varying vec3 vC, vW; varying float vY, vF, vL; ${lampGLSL}
      void main(){ vec3 V = normalize(cameraPosition - vW); float thru = pow(max(dot(-V, uSunD), 0.0), 3.0);
        vec3 c = vC * (0.34 + 0.8 * vY) * (uAmb + uSunC * (0.30 + 0.5 * max(uSunD.y, 0.12)) + uSunC * thru * vY * 1.3 + vec3(1.0, 0.93, 0.8) * lampAt(vW) * 3.0);
        gl_FragColor = vec4(mix(c, uFogC, smoothstep(uFogN, uFogF, vF)), 1.0); }` });
  const grass = new THREE.Mesh(gGeo, gMat); grass.frustumCulled = false; scene.add(grass);
  const slots = new Array(GN * GN).fill(null); const gq = new THREE.Vector3();
  function fillTile(tx, tz, slot) {
    slots[slot] = tx + ',' + tz; const r = rng((tx * 73856093) ^ (tz * 19349663)); const o = slot * PER;
    for (let i = 0; i < PER; i++) {
      const x = (tx + r()) * TILE, z = (tz + r()) * TILE, a = r(), b = r(), c = r(); let ok = Math.abs(x) < HALF - 10 && Math.abs(z) < HALF - 10 && z < coastZ(x) - 5 && !inLoch(x, z), y = 0, moor = 0, bush = 0, sz = 1;
      if (ok) { y = groundRaw(x, z); const q = roadAt(x, z, 14); const half = q.road ? q.road.half : 0;
        if (q.road && q.d < half + 1.0) ok = false; else { if (q.road) sz = smooth(half + 0.8, half + 4, q.d) * 0.55 + 0.45; const sl = Math.abs(groundRaw(x + 2, z) - y) + Math.abs(groundRaw(x, z + 2) - y); if (sl > 2.2 || y < 2) ok = false; } }
      if (ok) { moor = smooth(250, 700, x + NZ.n2(x / 200, z / 200) * 150); bush = NZ.n2(x / 11, z / 11) > 0.28 - moor * 0.22 && c > 0.45 ? 1 : 0; sz *= 0.65 + 0.55 * (NZ.n2(x / 6, z / 6) * 0.5 + 0.5) + bush * 0.12; }
      gPos.array.set([x, y - 0.03, z, ok ? sz * 0.8 : 0], (o + i) * 4); gCol.array.set([a, b, bush, moor], (o + i) * 4);
    }
    gPos.addUpdateRange(o * 4, PER * 4); gCol.addUpdateRange(o * 4, PER * 4); gPos.needsUpdate = gCol.needsUpdate = true;
  }
  function growGrass(at, all) {
    const cx = Math.round(at.x / TILE - 0.5), cz = Math.round(at.z / TILE - 0.5), h = (GN - 1) / 2; let left = all ? 999 : 5;
    for (let ring = 0; ring <= h && left > 0; ring++) for (let a = -ring; a <= ring && left > 0; a++) for (let b = -ring; b <= ring && left > 0; b++) {
      if (Math.max(Math.abs(a), Math.abs(b)) !== ring) continue; const tx = cx + a, tz = cz + b, s = ((tx % GN) + GN) % GN * GN + ((tz % GN) + GN) % GN;
      if (slots[s] !== tx + ',' + tz) { fillTile(tx, tz, s); left--; }
    }
  }

  // ------------------------------------------------------------------ puffs: smoke, dust, spray, powder, leaves
  const PN = 1100, puffTex = (() => { const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d'), r = rng(8);
    for (let k = 0; k < 46; k++) { const a = r() * 6.28, d = r() ** 0.7 * 34, x = 64 + Math.cos(a) * d, y = 64 + Math.sin(a) * d, s = 10 + r() * 20; const gr = g.createRadialGradient(x, y, 0, x, y, s); gr.addColorStop(0, `rgba(255,255,255,${0.10 + r() * 0.16})`); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(0, 0, 128, 128); }
    return new THREE.CanvasTexture(c); })();
  const pg = new THREE.InstancedBufferGeometry(); pg.setIndex([0, 1, 2, 0, 2, 3]); pg.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0], 3));
  const pA = new THREE.InstancedBufferAttribute(new Float32Array(PN * 4), 4), pB = new THREE.InstancedBufferAttribute(new Float32Array(PN * 4), 4), pC = new THREE.InstancedBufferAttribute(new Float32Array(PN * 2), 2);
  for (const a of [pA, pB, pC]) a.setUsage(THREE.DynamicDrawUsage); pg.setAttribute('aA', pA); pg.setAttribute('aB', pB); pg.setAttribute('aK', pC); pg.instanceCount = 0;
  const pm2 = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { ...lightU, uMap: { value: puffTex } },
    vertexShader: `attribute vec4 aA, aB; attribute vec2 aK; varying vec2 vU; varying vec4 vB; varying float vF, vLeaf; varying vec3 vW;
      void main(){ float c = cos(aK.x), s = sin(aK.x); vec2 q = position.xy; vec2 r = vec2(q.x * c - q.y * s, q.x * s + q.y * c); if (aK.y > 0.5) r.x *= abs(cos(aK.x * 1.7)) * 0.75 + 0.2;
        vec4 mv = viewMatrix * vec4(aA.xyz, 1.0); mv.xy += r * aA.w; vU = q * 0.5 + 0.5; vB = aB; vF = -mv.z; vLeaf = aK.y; vW = aA.xyz + vec3(0.0, r.y * aA.w, 0.0); gl_Position = projectionMatrix * mv; }`,
    fragmentShader: `uniform sampler2D uMap; uniform vec3 uSunC, uSunD, uAmb, uFogC; uniform float uFogN, uFogF; varying vec2 vU; varying vec4 vB; varying float vF, vLeaf; varying vec3 vW; ${lampGLSL}
      void main(){ float a; if (vLeaf > 0.5) { vec2 q = vU * 2.0 - 1.0; a = step(abs(q.x), 0.62 * (1.0 - q.y * q.y)); } else a = texture2D(uMap, vU).a;
        a *= vB.a * (vLeaf > 0.5 ? smoothstep(0.4, 1.4, vF) : smoothstep(1.2, 10.0, vF) * 0.9 + 0.1 * smoothstep(0.4, 1.6, vF)); if (a < 0.004) discard;
        vec3 V = normalize(cameraPosition - vW); float thru = pow(max(dot(-V, uSunD), 0.0), 4.0);
        vec3 lt = uAmb * 1.1 + uSunC * (0.34 + 0.22 * vU.y) + uSunC * thru * 0.9; if (vLeaf > 0.2 && vLeaf < 0.3) lt = mix(lt, vec3(dot(lt, vec3(0.3, 0.5, 0.2))) * vec3(0.94, 1.0, 1.1), 0.6);
        vec3 c = vB.rgb * (lt + vec3(1.0, 0.93, 0.82) * lampAt(vW) * 2.6);
        gl_FragColor = vec4(mix(c, uFogC, smoothstep(uFogN, uFogF, vF)), a); }` });
  const puffs = new THREE.Mesh(pg, pm2); puffs.frustumCulled = false; puffs.renderOrder = 5; scene.add(puffs);
  const P = []; // live puffs
  function puff(x, y, z, vx, vy, vz, size, grow, life, col, alpha, leaf = 0, fall = 0) {
    if (P.length >= PN) P.shift();
    P.push({ x, y, z, vx, vy, vz, size, grow, life, t: 0, r: col.r, g: col.g, b: col.b, alpha, leaf, fall, rot: Math.random() * 6.28, spin: (Math.random() - 0.5) * (leaf > 0.5 ? 9 : 0.8) });
  }
  function movePuffs(dt) {
    let n = 0; const wind = 0.6 + now.rain * 1.5;
    for (let i = 0; i < P.length; i++) { const p = P[i]; p.t += dt; if (p.t >= p.life) continue; P[n] = p;
      const drag = Math.max(0, 1 - dt * (p.leaf > 0.5 ? 1.2 : 1.7)); p.vx = p.vx * drag + wind * dt; p.vz *= drag; p.vy = p.vy * drag - p.fall * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; p.rot += p.spin * dt;
      if (p.leaf > 0.5) { const g = groundRaw(p.x, p.z) + 0.15; if (p.y < g) { p.y = g; p.vy = 0; p.spin = 0; } }
      const k = p.t / p.life; pA.array.set([p.x, p.y, p.z, p.size + p.grow * (1 - (1 - k) * (1 - k))], n * 4); pB.array.set([p.r, p.g, p.b, p.alpha * Math.min(1, p.t * 9) * (1 - k) * (p.leaf > 0.5 ? 1 / Math.max(0.35, 1 - k) : 1)], n * 4); pC.array.set([p.rot, p.leaf], n * 2); n++; }
    P.length = n; pg.instanceCount = n; for (const a of [pA, pB, pC]) { a.clearUpdateRanges(); a.addUpdateRange(0, n * a.itemSize); a.needsUpdate = true; }
  }

  // ------------------------------------------------------------------ tyre marks
  const SN = 2600, sPos = new Float32Array(SN * 12), sCol = new Float32Array(SN * 16), sIdx = new Uint32Array(SN * 6);
  for (let i = 0; i < SN; i++) sIdx.set([i * 4, i * 4 + 1, i * 4 + 2, i * 4 + 1, i * 4 + 3, i * 4 + 2], i * 6);
  const sg = new THREE.BufferGeometry(); const sA = new THREE.BufferAttribute(sPos, 3), sB = new THREE.BufferAttribute(sCol, 4); sA.setUsage(THREE.DynamicDrawUsage); sB.setUsage(THREE.DynamicDrawUsage); sg.setAttribute('position', sA); sg.setAttribute('color', sB); sg.setIndex(new THREE.BufferAttribute(sIdx, 1));
  const marks = new THREE.Mesh(sg, new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -6, polygonOffsetUnits: -6, side: THREE.DoubleSide })); marks.frustumCulled = false; marks.renderOrder = 1; scene.add(marks);
  let sHead = 0; const last = [null, null, null, null];
  const mk = C('#000');
  function mark(i, x, y, z, nx, nz, wd, a, col) {
    const l = last[i]; const cur = { x, y, z, ax: x - nx * wd, az: z - nz * wd, bx: x + nx * wd, bz: z + nz * wd, a };
    if (!l || a < 0.02) { last[i] = a < 0.02 ? null : cur; return; }
    const d = Math.hypot(x - l.x, z - l.z); if (d < 0.35) return; if (d > 5) { last[i] = cur; return; }
    const s = sHead; sHead = (sHead + 1) % SN;
    sPos.set([l.ax, l.y, l.az, l.bx, l.y, l.bz, cur.ax, y, cur.az, cur.bx, y, cur.bz], s * 12);
    for (let k = 0; k < 4; k++) sCol.set([col.r, col.g, col.b, k < 2 ? l.a : a], s * 16 + k * 4);
    sA.addUpdateRange(s * 12, 12); sB.addUpdateRange(s * 16, 16); sA.needsUpdate = sB.needsUpdate = true; last[i] = cur;
  }

  // ------------------------------------------------------------------ falling weather
  const RN = 3600, rp = new Float32Array(RN * 6), re = new Float32Array(RN * 2); { const r = rng(6); for (let i = 0; i < RN; i++) { const x = r(), y = r(), z = r(); rp.set([x, y, z, x, y, z], i * 6); re[i * 2 + 1] = 1; } }
  const rg = new THREE.BufferGeometry(); rg.setAttribute('position', new THREE.BufferAttribute(rp, 3)); rg.setAttribute('aE', new THREE.BufferAttribute(re, 1));
  const rainMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uT: { value: 0 }, uCam: { value: new THREE.Vector3() }, uV: { value: new THREE.Vector3() }, uK: { value: 0 }, uC: { value: C('#cdd8e4') }, ...lightU },
    vertexShader: `attribute float aE; uniform float uT, uK; uniform vec3 uCam, uV; varying float vA; varying vec3 vW; const vec3 B = vec3(46.0, 26.0, 46.0);
      void main(){ vec3 p = position * B; p.y -= uT * 21.0; p.x += uT * 2.5; p = uCam + mod(p - uCam, B) - B * 0.5; vec3 st = (vec3(2.5, -21.0, 0.0) - uV) * 0.022; p += st * aE; vW = p;
        vec4 mv = viewMatrix * vec4(p, 1.0); vA = (1.0 - aE * 0.75) * step(fract(position.x * 37.0), uK) * smoothstep(0.6, 3.0, -mv.z) * smoothstep(24.0, 8.0, -mv.z); gl_Position = projectionMatrix * mv; }`,
    fragmentShader: `uniform vec3 uC, uAmb; varying float vA; varying vec3 vW; ${lampGLSL} void main(){ gl_FragColor = vec4(uC * (uAmb * 1.3 + 0.12 + lampAt(vW) * 3.0), vA * 0.34); }` });
  const rain = new THREE.LineSegments(rg, rainMat); rain.frustumCulled = false; rain.renderOrder = 6; scene.add(rain);
  const FN = 2600, fp = new Float32Array(FN * 3); { const r = rng(12); for (let i = 0; i < FN * 3; i++) fp[i] = r(); }
  const fg = new THREE.BufferGeometry(); fg.setAttribute('position', new THREE.BufferAttribute(fp, 3));
  const fallMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uT: { value: 0 }, uCam: { value: new THREE.Vector3() }, uK: { value: 0 }, uLeafy: { value: 0 }, uC1: { value: C('#fff') }, uC2: { value: C('#fff') }, uSpeed: { value: 1.4 }, uSize: { value: 0.05 }, uPx: { value: 900 }, ...lightU },
    vertexShader: `uniform float uT, uK, uSpeed, uSize, uPx; uniform vec3 uCam; varying float vS, vA; varying vec3 vW; const vec3 B = vec3(60.0, 26.0, 60.0);
      void main(){ vec3 p = position * B; float s = fract(position.x * 91.7 + position.z * 13.1); vS = s; p.y -= uT * uSpeed * (0.6 + s); p.x += sin(uT * (0.6 + s) + s * 20.0) * 1.3 + uT * 0.8; p.z += cos(uT * (0.5 + s) + s * 13.0) * 1.1;
        p = uCam + mod(p - uCam, B) - B * 0.5; vW = p; vec4 mv = viewMatrix * vec4(p, 1.0); vA = step(s, uK) * smoothstep(0.5, 2.0, -mv.z) * smoothstep(30.0, 14.0, -mv.z); gl_Position = projectionMatrix * mv; gl_PointSize = clamp(uSize * (0.6 + s * 0.8) * uPx / max(-mv.z, 0.5), 1.0, 26.0); }`,
    fragmentShader: `uniform float uLeafy, uT; uniform vec3 uC1, uC2, uAmb, uSunC; varying float vS, vA; varying vec3 vW; ${lampGLSL}
      void main(){ vec2 q = gl_PointCoord * 2.0 - 1.0; float a; if (uLeafy > 0.5) { float r = vS * 40.0 + uT * (2.0 + vS * 3.0); q = mat2(cos(r), -sin(r), sin(r), cos(r)) * q; q.x /= 0.25 + 0.6 * abs(cos(r * 0.7)); a = step(abs(q.x), 0.75 * (1.0 - q.y * q.y)); } else a = smoothstep(1.0, 0.1, length(q));
        a *= vA; if (a < 0.02) discard; vec3 c = mix(uC1, uC2, fract(vS * 7.0)); gl_FragColor = vec4(c * (uAmb * 1.2 + uSunC * 0.45 + lampAt(vW) * 3.0), a * 0.9); }` });
  const fall = new THREE.Points(fg, fallMat); fall.frustumCulled = false; fall.renderOrder = 6; scene.add(fall);

  // ------------------------------------------------------------------ lightning, headlights, lighthouse
  const bolt = new THREE.Mesh(new THREE.BufferGeometry(), new THREE.MeshBasicMaterial({ color: new THREE.Color(9, 11, 15), side: THREE.DoubleSide, fog: false, toneMapped: false })); bolt.visible = false; bolt.frustumCulled = false; scene.add(bolt);
  let boltT = 3, boltLife = 0, flash = 0; const heard = [];
  function strike() {
    const f = camera.getWorldDirection(gq); const a = Math.atan2(f.x, f.z) + (Math.random() - 0.5) * 1.1, d = 900 + Math.random() * 900; let x = camera.position.x + Math.sin(a) * d, z = camera.position.z + Math.cos(a) * d; const y0 = Math.max(0, groundRaw(clamp(x, -HALF, HALF), clamp(z, -HALF, HALF)));
    const px = Math.cos(a), pz = -Math.sin(a), pos = [], idx = []; let v = 0;
    const run = (x, z, y, wd, steps, dy) => { for (let k = 0; k <= steps; k++) { const w = wd * (1 - k / steps * 0.6); pos.push(x - px * w, y, z - pz * w, x + px * w, y, z + pz * w); if (k) idx.push(v - 2, v - 1, v, v - 1, v + 1, v); v += 2; const j = (Math.random() - 0.5) * 52; x += px * j; z += pz * j; y -= dy * (0.6 + Math.random() * 0.8); if (wd > 2 && Math.random() < 0.2) run(x, z, y, wd * 0.4, 5, dy * 0.8), v = pos.length / 3; } };
    run(x, z, y0 + 640, 3.4, 18, 36); bolt.geometry.dispose(); bolt.geometry = new THREE.BufferGeometry(); bolt.geometry.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); bolt.geometry.setIndex(idx);
    boltLife = 0.34; flash = 1;
  }
  const spot = new THREE.SpotLight('#fff0d4', 0, 130, 0.5, 0.65, 1.1); scene.add(spot, spot.target);
  const beamMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, uniforms: { uK: { value: 0 }, uC: { value: C('#ffe9c4') } },
    vertexShader: 'varying float vZ; varying vec3 vN, vV; void main(){ vZ = uv.y; vN = normalize(normalMatrix * normal); vec4 mv = modelViewMatrix * vec4(position, 1.0); vV = normalize(-mv.xyz); gl_Position = projectionMatrix * mv; }',
    fragmentShader: 'uniform float uK; uniform vec3 uC; varying float vZ; varying vec3 vN, vV; void main(){ float e = pow(abs(dot(normalize(vN), vV)), 1.6); gl_FragColor = vec4(uC * uK * e * pow(vZ, 2.2) * 0.30, 1.0); }' });
  const beamGeo = new THREE.CylinderGeometry(0.1, 2.6, 16, 20, 1, true).translate(0, -8, 0).rotateX(-Math.PI / 2 + 0.035); // apex at the lamp, opening forward
  const beams = [new THREE.Mesh(beamGeo, beamMat), new THREE.Mesh(beamGeo, beamMat)]; for (const b of beams) { b.frustumCulled = false; b.renderOrder = 7; scene.add(b); }
  const tower = new THREE.Group(); { const m = beamMat.clone(); m.uniforms.uC.value = C('#fff2cc'); tower.userData.m = m; for (const r of [0, Math.PI]) { const b = new THREE.Mesh(new THREE.CylinderGeometry(0.6, 17, 260, 24, 1, true).translate(0, -130, 0).rotateX(-Math.PI / 2), m); b.rotation.y = r; b.frustumCulled = false; tower.add(b); } tower.position.set(850, groundRaw(850, 838) + 23, 838); scene.add(tower); }
  const flare = []; { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d'), gr = g.createRadialGradient(32, 32, 0, 32, 32, 32); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.15, 'rgba(255,245,220,.7)'); gr.addColorStop(1, 'rgba(255,230,190,0)'); g.fillStyle = gr; g.fillRect(0, 0, 64, 64); const t = new THREE.CanvasTexture(c);
    for (let i = 0; i < 4; i++) { const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: t, color: i < 2 ? new THREE.Color(3, 2.7, 2.2) : new THREE.Color(2.6, 0.12, 0.06), blending: THREE.AdditiveBlending, depthWrite: false, transparent: true, fog: false })); s.renderOrder = 8; scene.add(s); flare.push(s); } }

  // ------------------------------------------------------------------ gulls
  const birds = []; { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0.35, -0.55, 0.06, 0.02, 0, 0, -0.22, 0, 0, 0.35, 0, 0, -0.22, 0.55, 0.06, 0.02, -0.55, 0.06, 0.02, -1.15, -0.02, -0.16, 0, 0, -0.22, 0.55, 0.06, 0.02, 0, 0, -0.22, 1.15, -0.02, -0.16], 3)); g.computeVertexNormals(); const m = new THREE.MeshBasicMaterial({ color: '#e8ebee', side: THREE.DoubleSide });
    for (let i = 0; i < 16; i++) { const b = new THREE.Mesh(g, m); b.userData = { r: 16 + Math.random() * 50, h: 14 + Math.random() * 24, s: (0.12 + Math.random() * 0.14) * (i % 2 ? 1 : -1), a: Math.random() * 6.28, p: Math.random() * 6 }; scene.add(b); birds.push(b); } birds.mat = m; }

  const glass = makeGlass(scene, renderer), trees = makeTrees(scene, { uTime: gMat.uniforms.uTime, uWind: gMat.uniforms.uWind, uSunC: lightU.uSunC, uSunD: lightU.uSunD });
  console.log('trees', trees.count, '|', trees.tris());

  // ------------------------------------------------------------------ every frame
  let T = 0, moodA = MOODS.day, moodB = MOODS.day, moodSecs = 60, moodT = 0, shadowR = 60;
  const DUST = C('#a08560'), SMOKE = C('#e6e6ea'), POWDER = C('#f3f7ff'), MIST = C('#dfe7ee'), CLOD = C('#5a4630'), LEAF = [C('#c8661f'), C('#d99a26'), C('#a83a1c'), C('#8a7a2a')], PETAL = [C('#f4d5de'), C('#ffffff')];
  const wv = new THREE.Vector3(), nv = new THREE.Vector3(), camV = new THREE.Vector3(), camP = new THREE.Vector3(), rgt = new THREE.Vector3(), amb = C('#000');
  function setMood(a, b, secs) { moodA = MOODS[a] || MOODS.day; moodB = MOODS[b] || moodA; moodSecs = secs; moodT = 0; }
  function reset(focus) { P.length = 0; sCol.fill(0); sB.clearUpdateRanges(); sB.needsUpdate = true; last.fill(null); growGrass(focus, true); envAge = 1e9; flash = 0; boltT = 2.5; camP.copy(camera.position); }

  function polish(car) { car.model.group.traverse((o) => { if (o.isMesh) for (const m of [].concat(o.material)) if (m.isMeshStandardMaterial) m.envMapIntensity = 3.2; }); } // paint and glass take the sky

  function kick(car, dt, winter, season) { // what the wheels throw up
    const v = car.speed; rgt.set(1, 0, 0).applyQuaternion(car.q); const f = car.forward(nv);
    for (let i = 0; i < 4; i++) {
      const w = car.wheels[i], m = car.model.wheels[i]; if (!w.contact) { last[i] = null; continue; }
      m.pivot.getWorldPosition(wv); const gr = ground(wv.x, wv.z, G.world.isFrozen()); const y = gr.y + 0.03, sf = gr.surface; const tar = sf === 'tarmac', dirt = sf === 'gravel', ice = sf === 'ice', snowy = winter > 0.5;
      const slide = clamp(w.slip * (0.4 + Math.abs(car.drift) * 1.6), 0, 1.3), rear = !w.front;
      if (snowy) mark(i, wv.x, y + 0.02, wv.z, rgt.x, rgt.z, ice ? 0.085 : 0.13, ice ? 0.10 + slide * 0.3 : tar ? 0.2 : 0.34, mk.set(ice ? '#ffffff' : '#4d525c'));
      else if (tar) mark(i, wv.x, y + 0.02, wv.z, rgt.x, rgt.z, 0.115, slide > 0.16 ? Math.min(0.62, slide * 0.75) : 0, mk.set('#08080a'));
      else mark(i, wv.x, y + 0.02, wv.z, rgt.x, rgt.z, 0.13, clamp(0.12 + slide * 0.4, 0, 0.5) * Math.min(1, v / 6), mk.set(dirt ? '#3b2d1d' : '#2f2a18'));
      const go = (rate) => Math.random() < rate * dt; const j = () => Math.random() - 0.5; const back = Math.min(0.35, 0.1 + v * 0.006);
      if (snowy) { for (let k = 0; k < 2; k++) if (go((v * 0.8 + slide * 34) * (ice ? 0.8 : 1))) puff(wv.x + j() * 0.3, y + 0.12, wv.z + j() * 0.3, car.vel.x * back + rgt.x * j() * 3, 0.6 + Math.random() * (1 + slide * 2), car.vel.z * back + rgt.z * j() * 3, 0.16, 0.9 + slide * 1.5, 0.8 + Math.random() * 0.8, POWDER, 0.10 + slide * 0.13, 0.25); }
      else if (tar) {
        if (now.wet > 0.4) { if (go(v * 1.0)) puff(wv.x, y + 0.15, wv.z, car.vel.x * 0.35 + rgt.x * j() * 2, 0.7 + Math.random() * 1.1, car.vel.z * 0.35 + rgt.z * j() * 2, 0.22, 1.5, 0.75, MIST, 0.2 + Math.min(0.14, v * 0.004)); }
        if (slide > 0.2 && v > 5 && (rear || slide > 0.6) && go((26 + slide * 34) * (now.wet > 0.4 ? 0.35 : 1))) puff(wv.x + j() * 0.25, y + 0.16, wv.z + j() * 0.25, car.vel.x * 0.16 + rgt.x * j() * 1.2, 0.5 + Math.random() * 0.8, car.vel.z * 0.16 + rgt.z * j() * 1.2, 0.3, 2.3 + slide * 1.6, 1.6 + Math.random() * 1.3, SMOKE, 0.22 + slide * 0.22);
      } else {
        const wetK = now.wet > 0.4 ? 0.3 : 1;
        if (v > 3 && go((v * 1.35 + slide * 26) * wetK * (rear ? 1.2 : 0.6))) puff(wv.x + j() * 0.4, y + 0.15, wv.z + j() * 0.4, car.vel.x * back * 0.8 + rgt.x * j() * 1.8, 0.5 + Math.random() * (0.8 + slide), car.vel.z * back * 0.8 + rgt.z * j() * 1.8, 0.35, 2.2 + v * 0.05 + slide, 1.6 + Math.random() * 1.6, DUST, 0.26 + slide * 0.16);
        if (rear && go(v * 0.6 + slide * 30)) puff(wv.x, y + 0.1, wv.z, car.vel.x * 0.25 + rgt.x * j() * 4, 1.6 + Math.random() * 2.6, car.vel.z * 0.25 + rgt.z * j() * 4, 0.035 + Math.random() * 0.045, 0, 0.7, CLOD, 1, 1, 9.5);
      }
      if ((season === 2 || season === 0) && !snowy && rear && v > 6 && go(v * (season === 2 ? 0.55 : 0.22))) { const L = season === 2 ? LEAF : PETAL; puff(wv.x + rgt.x * j() * 2, y + 0.1, wv.z + rgt.z * j() * 2, car.vel.x * 0.4 + j() * 4, 1.4 + Math.random() * 2.4, car.vel.z * 0.4 + j() * 4, season === 2 ? 0.075 : 0.045, 0, 2.6, L[(Math.random() * L.length) | 0], 1, 1, 2.6); }
    }
    if (car.landed > 0.35) { for (let k = 0; k < 26; k++) { const a = k / 26 * 6.28; puff(car.pos.x + Math.cos(a) * 1.2, car.pos.y - 0.45, car.pos.z + Math.sin(a) * 1.6, car.vel.x * 0.3 + Math.cos(a) * 3.4, 0.6 + Math.random(), car.vel.z * 0.3 + Math.sin(a) * 3.4, 0.4, 2.4, 1.6, winter > 0.5 ? POWDER : DUST, 0.36, winter > 0.5 ? 0.25 : 0); } }
  }

  function frame(dt, car, opt = {}) {
    T += dt; moodT += dt; const k = smooth(0, 1, moodT / moodSecs); mixMood(moodA, moodB, k);
    const { index } = seasonBlend(G.state.seasonT); const winter = opt.winter || 0;
    // calmer flowers: the seasons' own purples are strong on a big screen
    for (const [u, t, a] of [['uFlowers', '#7d6470', 0.8], ['uHeather', '#5f4c52', 0.8], ['uMoor', '#5a5a3c', 0.4]]) if (index === 1) seasonUniforms[u].value.lerp(tmpC.set(t), a); if (index === 1) seasonUniforms.uFlowerAmt.value *= 0.6;
    // sun, sky, haze
    const e = now.elev, az = now.az; skyUniforms.uSun.value.set(Math.cos(e) * Math.cos(az), Math.sin(e), Math.cos(e) * Math.sin(az));
    skyUniforms.uTop.value.copy(now.top); skyUniforms.uHor.value.copy(now.hor); skyUniforms.uGlow.value.copy(now.glow);
    skyU.uTime.value = T; skyU.uCloud.value = now.cloud; skyU.uLit.value.copy(now.cloudLit); skyU.uDark.value.copy(now.cloudDark); skyU.uStars.value = now.stars; skyU.uAur.value = now.aurora; skyU.uMoon.value = now.moon; skyU.uSunK.value = Math.min(1, 0.15 + now.sunI * 0.35) * (1 - now.rain * 0.7);
    scene.fog.color.copy(now.fog); scene.fog.near = now.near; scene.fog.far = now.far; scene.background = null;
    // lightning
    if (now.bolt > 0.4) { boltT -= dt; if (boltT <= 0) { strike(); boltT = 3.5 + Math.random() * 6; } }
    boltLife -= dt; bolt.visible = boltLife > 0 && (boltLife > 0.22 || boltLife < 0.13); flash = Math.max(0, flash - dt * (boltLife > 0 ? 1.2 : 3.4)); const fl = flash * (0.6 + 0.4 * Math.sin(T * 70)); skyU.uFlash.value = fl; film.look.flash = fl * 0.05;
    hemi.color.copy(now.hemi); hemi.groundColor.copy(now.earth); hemi.intensity = now.hemiI * (winter > 0.5 ? 1.8 : 2.7) + fl * 3; scene.environmentIntensity = now.env;
    sun.color.copy(now.sun); sun.intensity = now.sunI * (1 - now.rain * 0.4);
    // shadows: follow the car in whole texels so edges don't crawl
    const sc = sun.shadow.camera, R = opt.wide ? 150 : 58; if (R !== shadowR || sc.right !== R) { shadowR = R; sc.left = sc.bottom = -R; sc.right = sc.top = R; sc.updateProjectionMatrix(); }
    const tx = R * 2 / sun.shadow.mapSize.x * 4; const fx = Math.round((opt.focus || car.pos).x / tx) * tx, fz = Math.round((opt.focus || car.pos).z / tx) * tx, fy = Math.round(car.pos.y / 2) * 2;
    sun.target.position.set(fx, fy, fz); sun.position.set(fx, fy, fz).addScaledVector(skyUniforms.uSun.value, 300); sun.target.updateMatrixWorld();
    waterUniforms.uSky.value.copy(now.hor).lerp(now.top, 0.35); waterUniforms.uSunDir.value.copy(skyUniforms.uSun.value); waterUniforms.uSunCol.value.copy(now.sun).multiplyScalar(Math.min(2.2, now.sunI * 0.8));
    if (now.stars > 0.2) for (const u of ['uDeep', 'uShallow', 'uLochCol']) waterUniforms[u].value.multiplyScalar(1 - now.stars * 0.75);
    if (skyMesh) skyMesh.position.copy(camera.position);
    // lit things
    for (const m of lamps) m.emissiveIntensity = 0.15 + now.lamps * 2.6;
    const rm = roadMaterials.tarmac; rm.roughness = lerp(0.9, 0.24, now.wet); rm.color.multiplyScalar(1 - now.wet * 0.35); rm.envMapIntensity = 1; roadMaterials.gravel.roughness = lerp(1, 0.55, now.wet); roadMaterials.gravel.color.multiplyScalar(1 - now.wet * 0.3);
    landU.uWet.value = now.wet; landU.uSnowy.value = winter;
    // what the hand-made shaders need to know about the light
    lightU.uSunC.value.copy(now.sun).multiplyScalar(sun.intensity / Math.PI); amb.copy(now.hemi).multiplyScalar(hemi.intensity / Math.PI * 0.9).add(tmpC.copy(now.hor).multiplyScalar(now.env * 0.22)); lightU.uAmb.value.copy(amb); lightU.uFogN.value = now.near; lightU.uFogF.value = now.far;
    // headlights
    const on = now.lamps, L = car.model.spec.length / 2, hw = car.model.spec.width * 0.33; car.model.setHeadlights(on); car.forward(nv); rgt.set(1, 0, 0).applyQuaternion(car.q);
    const nose = wv.copy(car.model.group.position).addScaledVector(nv, L); nose.y += 0.62; lightU.uLampP.value.copy(nose).addScaledVector(nv, -1.5); lightU.uLampD.value.copy(nv); lightU.uLampD.value.y -= 0.03; lightU.uLampK.value = on * 0.6;
    spot.intensity = on * 180; spot.position.copy(nose); spot.target.position.copy(nose).addScaledVector(nv, 20); spot.target.position.y -= 1.0; spot.target.updateMatrixWorld();
    const toCam = gq.copy(camera.position).sub(nose).normalize().dot(nv); beamMat.uniforms.uK.value = on * (now.fog.r + now.fog.g + now.fog.b < 1.6 ? 1 : 0.35) * (0.6 + now.rain * 0.6);
    for (let i = 0; i < 2; i++) { const s = i ? 1 : -1; beams[i].position.copy(nose).addScaledVector(rgt, s * hw); beams[i].quaternion.copy(car.q); beams[i].visible = on > 0.05 && !opt.inside;
      flare[i].position.copy(beams[i].position).addScaledVector(nv, 0.12); const a = Math.max(0, toCam); flare[i].scale.setScalar((0.26 + a * a * a * 0.95 * clamp(camera.position.distanceTo(nose) / 22, 0.14, 1)) * on); flare[i].visible = on > 0.05 && a > 0.02;
      const t = flare[i + 2]; t.position.copy(car.model.group.position).addScaledVector(nv, -L - 0.06).addScaledVector(rgt, s * hw * 1.1); t.position.y += 0.82; t.scale.setScalar((0.35 + Math.min(1, opt.brake || 0) * 0.7) * Math.max(on, (opt.brake || 0) * 0.5)); t.visible = toCam < 0.1 && !opt.inside; }
    tower.rotation.y = T * 0.55; tower.userData.m.uniforms.uK.value = now.lamps * (now.stars > 0.1 || now.rain > 0.5 ? 0.9 : 0.25); tower.visible = now.lamps > 0.05;
    // ground cover, dust, weather
    gMat.uniforms.uTime.value = T; gMat.uniforms.uWind.value = 1 + now.rain * 1.6; const at = opt.grassAt || camera.position; gMat.uniforms.uAt.value.copy(at); growGrass(at, false);
    if (dt > 0) { kick(car, dt, winter, index); movePuffs(dt); } car.landed = 0;
    if (dt > 0) { camV.copy(camera.position).sub(camP).divideScalar(dt); if (camV.length() > 120) camV.set(0, 0, 0); } camP.copy(camera.position);
    rain.visible = now.rain > 0.02; rainMat.uniforms.uT.value = T; rainMat.uniforms.uCam.value.copy(camera.position); rainMat.uniforms.uV.value.lerp(camV, 0.3); rainMat.uniforms.uK.value = now.rain;
    const fu = fallMat.uniforms; fu.uT.value = T; fu.uCam.value.copy(camera.position); fu.uPx.value = renderer.domElement.height / 1.15; let amt = 0;
    if (winter > 0.4) { amt = 0.85 * winter * (1 - now.aurora * 0.8); fu.uLeafy.value = 0; fu.uC1.value.set('#ffffff'); fu.uC2.value.set('#e6eefc'); fu.uSpeed.value = 1.7; fu.uSize.value = 0.05; }
    else if (index === 2 && now.rain < 0.3) { amt = 0.13; fu.uLeafy.value = 1; fu.uC1.value.set('#c8661f'); fu.uC2.value.set('#dba02c'); fu.uSpeed.value = 1.2; fu.uSize.value = 0.13; }
    else if (index === 0 && now.rain < 0.3) { amt = 0.1; fu.uLeafy.value = 1; fu.uC1.value.set('#f4d5de'); fu.uC2.value.set('#ffffff'); fu.uSpeed.value = 0.8; fu.uSize.value = 0.075; }
    else if (now.stars < 0.2 && now.rain < 0.1 && now.elev < 0.32) { amt = 0.16; fu.uLeafy.value = 0; fu.uC1.value.set('#ffe9b8'); fu.uC2.value.set('#ffffff'); fu.uSpeed.value = 0.12; fu.uSize.value = 0.022; }
    fu.uK.value = amt; fall.visible = amt > 0.01;
    birds.mat.color.set('#e8ebee').multiplyScalar(clamp(now.sunI * 0.3, 0.12, 1)); for (const b of birds) { const u = b.userData; u.a += u.s * dt; const bx = clamp(car.pos.x + 60, -500, 1000), bz = coastZ(bx) + 30; b.visible = car.pos.z > 560 && now.stars < 0.5; if (!b.visible) continue; b.position.set(bx + Math.cos(u.a) * u.r * 1.8, 58 + u.h + Math.sin(T * 0.5 + u.p) * 4, bz + Math.sin(u.a) * u.r); b.rotation.set(0, -u.a + (u.s > 0 ? 0 : Math.PI), u.s > 0 ? -0.3 : 0.3); const w = Math.sin(T * 5 + u.p) * smooth(-0.3, 0.6, Math.sin(T * 0.4 + u.p)); b.scale.set(1.3, 1.3 + w * 7, 1.3); }
    // film
    const F = film.look; F.exposure = now.exposure * (winter > 0.5 ? 1 : 1.12); F.glow = now.glowK; F.shafts = now.shafts; F.warmth = now.warmth; F.saturation = now.sat; F.contrast = now.contrast; F.vignette = now.vig * 0.75; F.shadows.setRGB(...now.shade); F.lights.copy(now.tint); F.shaftTint.copy(now.glow); F.fringe = 0.0005; F.rush = opt.rush || 0; film.sun.copy(skyUniforms.uSun.value);
    envAge += dt; if (envAge > 14) bakeEnv();
    trees.update(camera.position, winter);
    glass.render(camera, dt, winter > 0.5, 0.7 + now.rain * 1.6, [marks, rain, fall]);
    film.render(scene, camera, dt || 1 / 60);
    for (const a of [gPos, gCol, sA, sB]) a.clearUpdateRanges();
  }
  addEventListener('resize', () => film.resize());
  return { film, setMood, reset, polish, frame, bakeEnv, now, get puffs() { return P.length; } };
}
