// Watch me play, the trees: real branches with sprays of leaf and needle on them, in place of the game's
// simple crowns. Same trees, same places. Leaves turn, thin out and fall; snow lies on what is left.
import * as THREE from 'three';
import { treeMats } from './world.js';
import { rng } from './noise.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);

function sprayTexture(kind) { // white leaves on nothing, their brightness in the colour, their shape in the alpha
  const S = 256, c = document.createElement('canvas'); c.width = c.height = S; const g = c.getContext('2d'), r = rng(kind === 'pine' ? 5 : kind === 'oak' ? 9 : 14);
  g.fillStyle = 'rgba(120,120,120,0)'; g.fillRect(0, 0, S, S); g.lineCap = 'round';
  const leaf = (x, y, a, l, w, b) => { g.save(); g.translate(x, y); g.rotate(a); g.fillStyle = `rgb(${b},${b},${b})`; g.beginPath(); g.moveTo(0, 0); g.quadraticCurveTo(l * 0.45, -w, l, 0); g.quadraticCurveTo(l * 0.45, w, 0, 0); g.fill(); g.restore(); };
  if (kind === 'pine') { // a flat fan: stem along +x from the left middle, twigs off it, needles off them
    const twig = (x, y, a, L, d) => { const n = Math.round(L / 3.2); g.strokeStyle = 'rgb(70,60,52)'; g.lineWidth = d ? 1.6 : 3.4; g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.cos(a) * L, y + Math.sin(a) * L); g.stroke();
      for (let i = 1; i <= n; i++) { const t = i / n, px = x + Math.cos(a) * L * t, py = y + Math.sin(a) * L * t; for (const s of [-1, 1]) { const q = 120 + r() * 125 | 0; g.strokeStyle = `rgb(${q},${q},${q})`; g.lineWidth = 2.1; const na = a + s * (0.75 + r() * 0.35), nl = (d ? 15 : 13) * (0.7 + r() * 0.5) * (1 - t * 0.35); g.beginPath(); g.moveTo(px, py); g.lineTo(px + Math.cos(na) * nl, py + Math.sin(na) * nl); g.stroke(); }
        if (!d && i % 5 === 0 && t < 0.93) for (const s of [-1, 1]) twig(px, py, a + s * (0.75 + r() * 0.2), (1 - t) * 105 * (0.7 + r() * 0.4) + 14, 1); } };
    twig(4, S / 2, 0, S - 24, 0);
  } else { const n = kind === 'birch' ? 150 : 120;
    for (let k = 0; k < 9; k++) { g.strokeStyle = 'rgb(66,56,48)'; g.lineWidth = 2; g.beginPath(); g.moveTo(S / 2, S / 2); const a = r() * 6.28; g.lineTo(S / 2 + Math.cos(a) * 88, S / 2 + Math.sin(a) * 88); g.stroke(); }
    for (let k = 0; k < n; k++) { const a = r() * 6.28, d = Math.sqrt(r()) * 104, b = 105 + r() * 150 | 0, s = kind === 'birch' ? 15 : kind === 'rowan' ? 17 : 21; leaf(S / 2 + Math.cos(a) * d, S / 2 + Math.sin(a) * d, r() * 6.28, s * (0.8 + r() * 0.6), s * (kind === 'rowan' ? 0.26 : 0.46), b); } }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}

class Mesher { // position, normal, uv, and k = (sway, random, how far along the branch)
  constructor() { this.p = []; this.n = []; this.u = []; this.k = []; this.i = []; }
  geo() { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(this.u, 2)); g.setAttribute('aK', new THREE.Float32BufferAttribute(this.k, 3)); g.setIndex(this.i); return g; }
  tube(pts, rad, sides) { const base = this.p.length / 3, d = V(), a = V(), b = V(); for (let i = 0; i < pts.length; i++) { d.copy(pts[Math.min(i + 1, pts.length - 1)]).sub(pts[Math.max(0, i - 1)]).normalize(); a.set(d.y, -d.x, 0.3).cross(d).normalize(); b.crossVectors(d, a); for (let s = 0; s < sides; s++) { const w = s / sides * 6.283, cx = Math.cos(w), sx = Math.sin(w), nx = a.x * cx + b.x * sx, ny = a.y * cx + b.y * sx, nz = a.z * cx + b.z * sx; this.p.push(pts[i].x + nx * rad[i], pts[i].y + ny * rad[i], pts[i].z + nz * rad[i]); this.n.push(nx, ny, nz); this.u.push(s / sides, i); this.k.push(0, 0, i / pts.length); } }
    for (let i = 0; i < pts.length - 1; i++) for (let s = 0; s < sides; s++) { const q = base + i * sides + s, e = base + i * sides + (s + 1) % sides; this.i.push(q, e, q + sides, e, e + sides, q + sides); } }
  card(c, x, y, nrm, rnd, bend = 0) { const o = this.p.length / 3; for (const [s, t] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { this.p.push(c.x + x.x * s + y.x * t, c.y + x.y * s + y.y * t + (s > 0 ? bend : 0), c.z + x.z * s + y.z * t); this.n.push(nrm.x, nrm.y, nrm.z); this.u.push(s * 0.5 + 0.5, t * 0.5 + 0.5); this.k.push(1, rnd, s * 0.5 + 0.5); } this.i.push(o, o + 1, o + 2, o, o + 2, o + 3); }
}

function growBroad(kind) {
  const r = rng(kind === 'oak' ? 31 : kind === 'birch' ? 57 : 83), wood = new Mesher(), full = new Mesher(), thin = new Mesher(), w2 = new Mesher(), tips = [];
  const S = { oak: { h: 3.0, r: 0.42, n: 6, len: 3.4, up: 0.45, droop: 0, card: 0.98, cy: 6.4 }, birch: { h: 4.4, r: 0.17, n: 8, len: 1.7, up: 0.75, droop: -0.35, card: 0.72, cy: 6.2 }, rowan: { h: 2.2, r: 0.17, n: 6, len: 2.0, up: 0.7, droop: 0, card: 0.72, cy: 4.5 } }[kind];
  const limb = (from, dir, len, rad, depth) => { const pts = [from.clone()], rs = [rad], d = dir.clone(), n = depth === 0 ? 4 : 3; for (let i = 1; i <= n; i++) { d.x += (r() - 0.5) * 0.35; d.z += (r() - 0.5) * 0.35; d.y += depth ? 0.12 + S.droop * 0.4 * (depth > 1 ? 1 : 0) : 0; d.normalize(); pts.push(pts[i - 1].clone().addScaledVector(d, len / n)); rs.push(rad * (1 - i / n * (depth === 0 ? 0.45 : 0.7))); } wood.tube(pts, rs, depth === 0 ? 7 : depth === 1 ? 5 : 3); return { pts, d }; };
  const trunk = limb(V(0, -0.3, 0), V(0, 1, 0), S.h + 0.3 + (kind === 'birch' ? 3 : kind === 'oak' ? 2.6 : 1.8), S.r, 0), top = trunk.pts[trunk.pts.length - 1];
  for (let i = 0; i < S.n; i++) { const t = i / (S.n - 1), a = i * 2.4 + r() * 0.6, y0 = trunk.pts[0].clone().lerp(top, (S.h / (top.y)) * (1 - t) + t * 0.97); const len = S.len * (1 - t * 0.35) * (0.85 + r() * 0.3), b = limb(y0, V(Math.cos(a), S.up + t * 0.7, Math.sin(a)).normalize(), len, S.r * 0.42 * (1 - t * 0.4), 1);
    for (let j = 0; j < 4; j++) { const q = 0.35 + j * 0.2, from = b.pts[0].clone().lerp(b.pts[3], q), aa = a + (j % 2 ? 1 : -1) * (0.7 + r() * 0.6), tw = limb(from, V(Math.cos(aa), 0.35 + r() * 0.5, Math.sin(aa)).normalize(), len * 0.45 * (0.8 + r() * 0.4), S.r * 0.14, 2); tips.push(tw.pts[3], tw.pts[2]); if (j % 2) w2.tube([tw.pts[0], tw.pts[3]], [S.r * 0.16, 0.02], 3); } tips.push(b.pts[3], b.pts[2]); w2.tube([b.pts[0], b.pts[3]], [S.r * 0.4, 0.03], 3); }
  tips.push(top); const C = V(0, S.cy, 0), n = V(), x = V(), y = V(), q = new THREE.Quaternion(); let idx = 0;
  for (const p of tips) for (let k = 0; k < 2; k++) { const c = p.clone().add(V(r() - 0.5, (r() - 0.5) * 0.7 + (S.droop ? -0.25 : 0.1), r() - 0.5).multiplyScalar(0.9)); n.copy(c).sub(C).normalize(); n.y += 0.25; n.normalize(); q.setFromEuler(new THREE.Euler(r() * 6.28, r() * 6.28, r() * 6.28)); const s = S.card * (0.8 + r() * 0.5); x.set(s, 0, 0).applyQuaternion(q); y.set(0, s, 0).applyQuaternion(q); const rnd = r(); full.card(c, x, y, n, rnd); if (idx++ % 4 === 0) thin.card(c, x.multiplyScalar(1.75), y.multiplyScalar(1.75), n, rnd); }
  w2.tube([V(0, -0.3, 0), top.clone()], [S.r, S.r * 0.4], 4);
  return { wood: wood.geo(), full: full.geo(), thinWood: w2.geo(), thin: thin.geo() };
}
function growPine() {
  const r = rng(7), wood = new Mesher(), full = new Mesher(), thin = new Mesher(), H = 11.6; wood.tube([V(0, -0.4, 0), V(0.05, H * 0.5, 0), V(0, H, 0)], [0.3, 0.18, 0.03], 6); const x = V(), y = V(), n = V();
  const put = (m, layers, per, wide) => { for (let i = 0; i < layers; i++) { const t = i / (layers - 1), h = 1.5 + t * (H - 2.0), L = (2.75 * Math.pow(1 - t, 0.85) + 0.3) * (0.88 + r() * 0.2), droop = -0.36 + t * 0.55; const nn = Math.max(3, Math.round(per * (1 - t * 0.45)));
    for (let k = 0; k < nn; k++) { const a = k / nn * 6.283 + i * 1.1 + (r() - 0.5) * 0.4, l = L * (0.82 + r() * 0.3); const d = V(Math.cos(a), droop, Math.sin(a)).normalize(); const s = V(-Math.sin(a), (r() - 0.5) * 0.5, Math.cos(a)); x.copy(d).multiplyScalar(l * 0.5); y.copy(s).multiplyScalar(l * 0.36 * wide + 0.12); n.set(Math.cos(a) * 0.75, 0.8, Math.sin(a) * 0.75).normalize(); m.card(d.clone().multiplyScalar(l * 0.5).add(V(0, h, 0)), x, y, n, r() * 0.5, l * 0.07); } } n.set(0, 1, 0); for (const a of [0, 1.57]) m.card(V(0, H - 0.1, 0), V(0, 0.75, 0), V(Math.cos(a) * 0.32, 0, Math.sin(a) * 0.32), n, 0.1); };
  put(full, 17, 9, 1); put(thin, 9, 5, 1.7); const w2 = new Mesher(); w2.tube([V(0, -0.4, 0), V(0, H, 0)], [0.28, 0.03], 3);
  return { wood: wood.geo(), full: full.geo(), thinWood: w2.geo(), thin: thin.geo() };
}

export function makeTrees(scene, U) { // U: { uTime, uSunC, uSunD, uWind } shared with the grass
  const kinds = [], snow = { value: 0 }, leaf = {}; const fake = { uniforms: {}, vertexShader: '', fragmentShader: '' };
  for (const [name, old] of Object.entries(treeMats)) {
    let canopy = null, trunk = null; scene.traverse((o) => { if (o.isInstancedMesh && o.material === old) canopy = o; }); if (!canopy) continue; trunk = canopy.parent.children[canopy.parent.children.indexOf(canopy) + 1];
    if (name !== 'pine') { fake.uniforms = {}; old.onBeforeCompile(fake); leaf.u = fake.uniforms.uLeaf; }
    const N = canopy.count, pos = new Float32Array(N * 3), mats = canopy.instanceMatrix.array.slice(), cols = canopy.instanceColor.array.slice(); for (let i = 0; i < N; i++) { pos[i * 3] = mats[i * 16 + 12]; pos[i * 3 + 1] = mats[i * 16 + 13]; pos[i * 3 + 2] = mats[i * 16 + 14]; }
    const G = name === 'pine' ? growPine() : growBroad(name), tex = sprayTexture(name), pine = name === 'pine';
    const lm = new THREE.MeshStandardMaterial({ map: tex, roughness: 0.85, side: THREE.DoubleSide, alphaTest: 0.4 }); const uL = { value: 1 };
    lm.onBeforeCompile = (s) => { Object.assign(s.uniforms, { uTime: U.uTime, uWind: U.uWind, uSunC: U.uSunC, uSunD: U.uSunD, uSnow: snow, uL });
      s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 aK; uniform float uTime, uWind, uL; varying float vR, vUp; varying vec3 vWp;')
        .replace('#include <begin_vertex>', `#include <begin_vertex>
          float sd = instanceMatrix[3].x * 0.37 + instanceMatrix[3].z * 0.71; vR = fract(sin(sd * 12.9) * 4375.5); float gone = step(uL + 0.001, fract(aK.y * 7.31 + vR)); ${pine ? 'gone = 0.0;' : ''}
          transformed = mix(transformed, vec3(0.0, 1.0, 0.0), gone); transformed.xz += vec2(sin(uTime * 1.3 + sd + position.y * 0.4), cos(uTime * 1.1 + sd * 1.3)) * 0.012 * position.y * uWind + vec2(sin(uTime * 3.7 + aK.y * 40.0), cos(uTime * 4.3 + aK.y * 31.0)) * ${pine ? '0.012' : '0.03'} * uWind; vWp = (modelMatrix * instanceMatrix * vec4(transformed, 1.0)).xyz; vUp = aK.y;`);
      s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 uSunC, uSunD; uniform float uSnow; varying float vR, vUp; varying vec3 vWp;')
        .replace('#include <map_fragment>', `vec4 tx = texture2D(map, vMapUv); vec2 dx = dFdx(vMapUv * 256.0), dy = dFdy(vMapUv * 256.0); float lod = max(0.0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy)))); tx.a *= 1.0 + lod * ${pine ? '0.42' : '0.24'};
          float lum = tx.r; diffuseColor *= vec4(vec3(0.35 + lum * 1.0), tx.a); diffuseColor.rgb *= mix(vec3(1.16, 0.95, 0.8), vec3(0.84, 1.04, 0.95), vR) * (0.8 + 0.4 * vUp);
          ${pine ? 'float sn = uSnow * smoothstep(0.2, 0.62, lum) * (0.55 + 0.45 * fract(vUp * 9.0)); diffuseColor.rgb = mix(diffuseColor.rgb * 0.7, vec3(0.86, 0.9, 0.96), sn * 0.85);' : 'diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.86, 0.9, 0.96), uSnow * 0.75);'}`)
        .replace('#include <normal_fragment_begin>', '#include <normal_fragment_begin>\n normal = normalize(vNormal);') // the crown's own roundness, not each card's facing
        .replace('#include <opaque_fragment>', 'vec3 tV = normalize(vWp - cameraPosition); outgoingLight += diffuseColor.rgb * uSunC * (pow(max(dot(tV, uSunD), 0.0), 5.0) * 0.55 + 0.05);\n#include <opaque_fragment>'); };
    const bm = new THREE.MeshStandardMaterial({ color: name === 'birch' ? '#cfcabd' : '#4d3d2e', roughness: 1 });
    bm.onBeforeCompile = (s) => { s.uniforms.uSnow = snow; s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vLo, vWn;').replace('#include <begin_vertex>', '#include <begin_vertex>\n vLo = position; vWn = normalize(mat3(instanceMatrix) * normal);');
      s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform float uSnow; varying vec3 vLo, vWn; float bh(vec2 p){ return fract(sin(dot(p, vec2(12.9, 78.2))) * 43758.5); } float bn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f); return mix(mix(bh(i), bh(i+vec2(1,0)), f.x), mix(bh(i+vec2(0,1)), bh(i+vec2(1,1)), f.x), f.y); }')
        .replace('#include <color_fragment>', `#include <color_fragment>\n float ba = atan(vLo.z, vLo.x); ${name === 'birch' ? 'float bk = smoothstep(0.66, 0.8, bn(vec2(ba * 1.5, vLo.y * 6.0))); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.05), bk * 0.85);' : 'diffuseColor.rgb *= 0.55 + 0.8 * bn(vec2(ba * 5.0, vLo.y * 1.6));'} diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.86, 0.9, 0.96), uSnow * smoothstep(0.1, 0.65, vWn.y + bn(vLo.xz * 9.0 + vLo.y * 3.0) * 0.4 - 0.1));`); };
    const dm = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, map: tex, alphaTest: 0.4 });
    dm.onBeforeCompile = (s) => { s.uniforms.uL = uL; s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 aK; uniform float uL;').replace('#include <begin_vertex>', `#include <begin_vertex>\n float sd = instanceMatrix[3].x * 0.37 + instanceMatrix[3].z * 0.71, vR = fract(sin(sd * 12.9) * 4375.5); ${pine ? '' : 'transformed = mix(transformed, vec3(0.0, 1.0, 0.0), step(uL + 0.001, fract(aK.y * 7.31 + vR)));'}`); };
    lm.customProgramCacheKey = () => 'leaf' + name; bm.customProgramCacheKey = () => 'wood' + name; dm.customProgramCacheKey = () => 'leafd' + name;
    const im = (g, m, cap, shadow) => { const o = new THREE.InstancedMesh(g, m, cap); o.instanceColor = m === lm ? new THREE.InstancedBufferAttribute(new Float32Array(cap * 3), 3) : null; o.frustumCulled = false; o.castShadow = shadow; o.receiveShadow = true; o.count = 0; scene.add(o); return o; };
    const cap = Math.min(N, 700), K = { name, old, lm, uL, N, pos, mats, cols, cap, near: im(G.full, lm, cap, true), nearW: im(G.wood, bm, cap, true), far: im(G.thin, lm, N, false), farW: im(G.thinWood, bm, N, false) }; K.near.customDepthMaterial = dm; kinds.push(K);
    canopy.visible = trunk.visible = false;
  }
  const at = V(1e9, 0, 0);
  function sort(p) { // full trees near the eye, lighter ones beyond
    for (const K of kinds) { let a = 0, b = 0; const R2 = 75 * 75; for (let i = 0; i < K.N; i++) { const d = (K.pos[i * 3] - p.x) ** 2 + (K.pos[i * 3 + 2] - p.z) ** 2, near = d < R2 && a < K.cap, m = K.mats.subarray(i * 16, i * 16 + 16), c = K.cols.subarray(i * 3, i * 3 + 3); if (near) { K.near.instanceMatrix.array.set(m, a * 16); K.nearW.instanceMatrix.array.set(m, a * 16); K.near.instanceColor.array.set(c, a * 3); a++; } else { K.far.instanceMatrix.array.set(m, b * 16); K.farW.instanceMatrix.array.set(m, b * 16); K.far.instanceColor.array.set(c, b * 3); b++; } }
      K.near.count = K.nearW.count = a; K.far.count = K.farW.count = b; for (const o of [K.near, K.nearW, K.far, K.farW]) { o.instanceMatrix.needsUpdate = true; if (o.instanceColor) o.instanceColor.needsUpdate = true; } }
  }
  function update(p, winter) { if (Math.abs(p.x - at.x) + Math.abs(p.z - at.z) > 14) { at.copy(p); sort(p); } snow.value = winter; for (const K of kinds) { K.lm.color.copy(K.old.color).multiplyScalar(1.15); K.uL.value = K.name === 'pine' ? 1 : leaf.u ? leaf.u.value : 1; } }
  return { update, get count() { return kinds.map((k) => k.name + ' ' + k.N).join(', '); }, tris: () => kinds.map((k) => [k.name, k.near.geometry.index.count / 3, k.nearW.geometry.index.count / 3, k.far.geometry.index.count / 3].join(' ')).join(' | ') };
}
