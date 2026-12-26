// The Drowned Cathedral: a ruined gothic nave standing to its knees in a black lake that hangs in space, its
// windows still lit, the lake pouring off its rim into nothing.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { KM, V, rng, stone, uni, HEAD, halo, motes, n3, rock } from './kit.js';
import { LOGV, LOGF } from '../../shaders.js';

const PI = Math.PI;
// A pointed arch as an outline: w wide, straight to ys, then two arcs meeting.
function arch(p, cx, y0, w, ys, k = 1) {
  const r = w * k, a = Math.acos((r - w / 2) / r); p.moveTo(cx - w / 2, y0); p.lineTo(cx - w / 2, ys); p.absarc(cx - w / 2 + r, ys, r, PI, PI - a, true); p.absarc(cx + w / 2 - r, ys, r, a, 0, true); p.lineTo(cx + w / 2, y0); p.closePath(); return p;
}
const hole = (...a) => arch(new THREE.Path(), ...a), pane = (...a) => arch(new THREE.Shape(), ...a);
function ext(shape, depth, bevel = 5) { const g = new THREE.ExtrudeGeometry(shape, { depth, curveSegments: 9, bevelEnabled: bevel > 0, bevelThickness: bevel, bevelSize: bevel * 0.8, bevelOffset: -bevel * 0.8, bevelSegments: 2 }); g.translate(0, 0, -depth / 2); return g; }
function lathe(pts, n = 16, lobes = 0) { const g = new THREE.LatheGeometry(pts.map(([x, y]) => new THREE.Vector2(x, y)), n); if (lobes) { const p = g.attributes.position; for (let i = 0; i < p.count; i++) { const a = Math.atan2(p.getZ(i), p.getX(i)), k = 1 + 0.13 * Math.cos(a * lobes); p.setX(i, p.getX(i) * k); p.setZ(i, p.getZ(i) * k); } g.computeVertexNormals(); } return g; }
function tube(pts, r, n = 6, segs = 18) { return new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), segs, r, n, false); }
// A spire with ribs and small thorns up its edges.
function spire(h, r, sides, list, m) {
  const c = new THREE.ConeGeometry(r, h, sides, 10); c.translate(0, h / 2, 0); list.push(c.applyMatrix4(m));
  for (let i = 0; i < sides; i++) { const a = (i / sides) * PI * 2 + PI / 2; for (let k = 0; k < 9; k++) { const u = k / 9, q = new THREE.ConeGeometry(r * 0.075 * (1.2 - u), r * 0.36 * (1.2 - u), 5); q.rotateZ(-0.9); q.translate(r * (1 - u) * 1.02, h * u, 0); q.rotateY(a); list.push(q.applyMatrix4(m)); } }
  const f = new THREE.OctahedronGeometry(r * 0.13, 1); f.scale(1, 1.7, 1); f.translate(0, h * 1.01, 0); list.push(f.applyMatrix4(m));
}

const GLASS = `
  vec3 gem(float h){ return h < 0.24 ? vec3(0.95, 0.03, 0.06) : h < 0.46 ? vec3(0.05, 0.12, 1.0) : h < 0.62 ? vec3(1.0, 0.45, 0.04) : h < 0.76 ? vec3(0.5, 0.04, 0.85) : h < 0.9 ? vec3(0.02, 0.6, 0.62) : vec3(1.0, 0.8, 0.45); }
  float sdr(float d, float w){ return smoothstep(w, w * 1.9 + 0.004, abs(d)); }
  // A rose of tracery: heart, petals, a ring of roundels, long outer lights.
  vec3 rose(vec2 q, float soft){
    float r = length(q), a = atan(q.y, q.x) + 3.14159265; if (r > 1.0) return vec3(0.0); float lead = 1.0; vec3 c;
    float n12 = a / 6.2831853 * 12.0, n24 = a / 6.2831853 * 24.0;
    if (r < 0.15) { c = vec3(1.0, 0.72, 0.3); lead = sdr(r - 0.15, 0.012) * sdr(sin(a * 4.0) * r - 0.0, 0.006); }
    else if (r < 0.5) { float f = fract(n12) - 0.5, x = f * 6.2831853 / 12.0 * r, y = (r - 0.15) / 0.35; float half_ = 0.085 * sqrt(max(sin(y * 3.1), 0.0)) * (0.5 + y * 0.6); float id = floor(n12); c = abs(x) < half_ ? mix(gem(h11(id * 3.7 + 1.0)), gem(h11(id + 9.0)), step(0.55, y)) : vec3(0.02, 0.05, 0.6); lead = sdr(abs(x) - half_, 0.007) * sdr(y - 0.55, 0.02) * sdr(r - 0.5, 0.01); }
    else if (r < 0.68) { float f = fract(n12 + 0.5) - 0.5; vec2 p = vec2(f * 6.2831853 / 12.0 * r, r - 0.59); float d = length(p) - 0.075; float id = floor(n12 + 0.5); c = d < 0.0 ? gem(h11(id * 5.3 + 2.0)) : vec3(0.35, 0.02, 0.08); lead = sdr(d, 0.007) * sdr(length(p) - 0.03, 0.005) * sdr(r - 0.68, 0.01); }
    else { float f = fract(n24) - 0.5, x = f * 6.2831853 / 24.0 * r, y = (r - 0.68) / 0.3, h2 = 0.1 * sqrt(max(0.0, 1.0 - pow(max(y - 0.35, 0.0) / 0.62, 2.0))); float id = floor(n24); c = abs(x) < h2 ? mix(gem(h11(id * 2.3 + 4.0)), gem(h11(id * 1.7 + 6.0)), smoothstep(0.4, 0.5, y)) : vec3(0.03, 0.05, 0.35); lead = sdr(abs(x) - h2, 0.008) * sdr(y - 0.45, 0.02) * sdr(r - 0.985, 0.012); }
    return c * mix(lead, 1.0, soft);
  }`;

export function cathedral(at) {
  const g = new THREE.Group(); g.position.copy(at); const rd = rng(77);
  const parts = [], glass = [], M = new THREE.Matrix4(), put = (geo, x, y, z, ry = 0, rx = 0, rz = 0, s = 1) => { M.compose(V(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz)), V(s, s, s)); parts.push(geo.clone().applyMatrix4(M)); };
  const lit = (geo, x, y, z, ry = 0) => { M.compose(V(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(0, ry, 0)), V(1, 1, 1)); glass.push(geo.clone().applyMatrix4(M)); };
  const BAY = 210, N = 12, W = 175, L0 = -BAY * N / 2;
  // ---- The nave walls, bay by bay: arcade, gallery, tall window. Some bays have fallen.
  const bay = (broken) => { const s = new THREE.Shape(); s.moveTo(-BAY / 2, -120); if (broken) { s.lineTo(-BAY / 2, 470); s.lineTo(-60, 520); s.lineTo(-38, 455); s.lineTo(14, 480); s.lineTo(40, 420); s.lineTo(BAY / 2, 440); } else { s.lineTo(-BAY / 2, 800); s.lineTo(BAY / 2, 800); } s.lineTo(BAY / 2, -120); s.closePath();
    s.holes.push(hole(0, -110, 140, 215, 0.95)); for (const x of [-60, 0, 60]) s.holes.push(hole(x, 385 - (broken ? 60 : 0), 38, 425 - (broken ? 60 : 0))); if (!broken) for (const x of [-34, 34]) s.holes.push(hole(x, 510, 56, 660, 1.1)); if (!broken) { const o = new THREE.Path(); o.absarc(0, 742, 22, 0, PI * 2, true); s.holes.push(o); } return ext(s, 34, 6); };
  const bA = bay(false), bB = bay(true), cw = new THREE.ShapeGeometry(pane(0, 512, 54, 660, 1.1), 8), ocu = new THREE.CircleGeometry(21, 20);
  const aisle = (() => { const s = new THREE.Shape(); s.moveTo(-BAY / 2, -120); s.lineTo(-BAY / 2, 330); s.lineTo(BAY / 2, 330); s.lineTo(BAY / 2, -120); s.closePath(); s.holes.push(hole(0, 40, 84, 190, 1.05)); return ext(s, 26, 5); })(), aw = new THREE.ShapeGeometry(pane(0, 42, 80, 190, 1.05), 8);
  const col = lathe([[34, -120], [34, 0], [27, 14], [21, 26], [20, 190], [24, 200], [33, 216], [30, 226]], 32, 8), shaft = lathe([[8, 0], [8, 380], [13, 392], [13, 400]], 10);
  const but = (() => { const s = new THREE.Shape(); s.moveTo(0, 560); s.quadraticCurveTo(120, 520, 250, 300); s.lineTo(250, 372); s.quadraticCurveTo(130, 580, 0, 630); s.closePath(); return ext(s, 18, 4); })();
  const pier = lathe([[30, -120], [30, 140], [25, 150], [25, 330], [30, 342], [22, 356], [22, 460], [27, 470], [18, 480]], 8);
  const gone = (i, sd) => (sd > 0 ? [3, 4] : [7, 8]).includes(i);
  for (let i = 0; i < N; i++) for (const sd of [-1, 1]) {
    const z = L0 + (i + 0.5) * BAY, b = gone(i, sd); put(b ? bB : bA, sd * W, 0, z, PI / 2);
    if (!b) { for (const o of [-34, 34]) lit(cw, sd * W, 0, z + o, PI / 2); lit(ocu, sd * W, 742, z, PI / 2); }
    if (!b || i % 2) { put(aisle, sd * (W + 170), 0, z, PI / 2); lit(aw, sd * (W + 170), 0, z, PI / 2); }
    const zc = L0 + i * BAY; put(col, sd * W, 0, zc); put(shaft, sd * (W - 26), 226, zc);
    if (!gone(i, sd) || i === 4) { put(but, sd * (W + 14), 0, zc, sd > 0 ? 0 : PI); put(but, sd * (W + 14), -210, zc, sd > 0 ? 0 : PI, 0, 0, 0.98); }
    put(pier, sd * (W + 272), 0, zc); spire(150, 24, 8, parts, new THREE.Matrix4().makeTranslation(sd * (W + 272), 478, zc));
    if (!b) spire(90, 12, 6, parts, new THREE.Matrix4().makeTranslation(sd * W, 800, zc));
  }
  // ---- Ribbed vaults over the bays that still hold.
  const SP = 640, H = 235, rib = (x0, z0, x1, z1) => tube(Array.from({ length: 13 }, (_, k) => { const u = k / 12, m = 1 - Math.pow(Math.abs(u * 2 - 1), 2.1); return V(x0 + (x1 - x0) * u, SP + H * Math.pow(m, 0.72), z0 + (z1 - z0) * u); }), 9);
  for (let i = 0; i < N; i++) {
    const z0 = L0 + i * BAY, z1 = z0 + BAY, a = W - 18, holed = [3, 4, 7, 8].includes(i); parts.push(rib(-a, z0, a, z0)); if (holed && i % 2 === 0) continue; if (!holed) { parts.push(rib(-a, z0, a, z1)); parts.push(rib(a, z0, -a, z1)); } else continue;
    const seg = 14, p = [], ix = []; for (let s = 0; s <= seg; s++) for (let t = 0; t <= seg; t++) { const u = s / seg * 2 - 1, v = t / seg * 2 - 1, m = Math.max(1 - Math.pow(Math.abs(u), 2.1), 0), q = Math.max(1 - Math.pow(Math.abs(v), 2.1), 0); p.push(u * a, SP + H * Math.pow(Math.max(m, q), 0.72) + 8, z0 + (v + 1) / 2 * BAY); if (s < seg && t < seg) { const k = s * (seg + 1) + t; ix.push(k, k + 1, k + seg + 1, k + 1, k + seg + 2, k + seg + 1); } }
    const vg = new THREE.BufferGeometry(); vg.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); vg.setIndex(ix); vg.computeVertexNormals(); parts.push(vg);
  }
  // ---- The west front: three doors, the great rose, two towers (one broken).
  const ZW = -L0 + 20, fs = new THREE.Shape(); fs.moveTo(-W - 30, -120); fs.lineTo(-W - 30, 940); fs.lineTo(-60, 1090); fs.lineTo(0, 1180); fs.lineTo(60, 1090); fs.lineTo(W + 30, 940); fs.lineTo(W + 30, -120); fs.closePath();
  fs.holes.push(hole(0, -110, 150, 210, 0.95)); { const o = new THREE.Path(); o.absarc(0, 620, 158, 0, PI * 2, true); fs.holes.push(o); } for (let i = -4; i <= 4; i++) fs.holes.push(hole(i * 38, 850, 24, 890));
  put(ext(fs, 60, 9), 0, 0, ZW); for (const r of [160, 172, 186]) { const t = new THREE.TorusGeometry(r, 7, 8, 64); put(t, 0, 620, ZW + 34); put(t, 0, 620, ZW - 34); }
  for (let k = 0; k < 4; k++) { const o = 88 + k * 14, pts = []; const s = new THREE.Shape(); arch(s, 0, -110, o * 2, 210, 0.95); s.getPoints(14).forEach((q) => pts.push(V(q.x, q.y, 0))); put(tube(pts, 6, 6, 60), 0, 0, ZW + 34 + k * 7); }
  const tier = (w, h, wins, top) => { const s = new THREE.Shape(); s.moveTo(-w / 2, 0); s.lineTo(-w / 2, h); s.lineTo(w / 2, h); s.lineTo(w / 2, 0); s.closePath(); const ww = w / (wins + 0.6); for (let i = 0; i < wins; i++) s.holes.push(hole((i - (wins - 1) / 2) * ww, h * 0.12, ww * 0.58, h * 0.62, 1.1)); return ext(s, 22, 5); };
  const tower = (x, tiers) => { let y = -120; tiers.forEach(([w, h, n]) => { const t = tier(w, h, n); for (let k = 0; k < 4; k++) { const a = k * PI / 2; put(t, x + Math.sin(a) * (w / 2 - 11), y, ZW - 90 + Math.cos(a) * (w / 2 - 11), a); } const cor = lathe([[w * 0.09, 0], [w * 0.09, h], [w * 0.11, h + 8]], 8); for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { put(cor, x + a * w / 2, y, ZW - 90 + b * w / 2); spire(h * 0.42, w * 0.085, 6, parts, new THREE.Matrix4().makeTranslation(x + a * w / 2, y + h + 6, ZW - 90 + b * w / 2)); } y += h; }); return y; };
  { const y = tower(-W - 150, [[270, 420, 1], [255, 330, 2], [235, 330, 3], [205, 300, 2]]); spire(820, 122, 8, parts, new THREE.Matrix4().makeTranslation(-W - 150, y - 4, ZW - 90)); }
  tower(W + 150, [[270, 420, 1], [255, 330, 2], [235, 250, 3]]);
  // Its spire hangs where it stopped falling.
  { const m = new THREE.Matrix4().compose(V(W + 620, 1180, ZW + 160), new THREE.Quaternion().setFromEuler(new THREE.Euler(0.5, 0.3, -0.95)), V(1, 1, 1)); spire(760, 115, 8, parts, m); }
  // ---- The east end: a half ring of tall lights.
  const ZE = L0, ap = tier(150, 800, 1), al = new THREE.ShapeGeometry(pane(0, 98, 52, 494, 1.1), 8);
  for (let k = 0; k < 7; k++) { const a = PI / 2 + (k + 0.5) / 7 * PI, R = 205; const x = Math.cos(a - PI / 2 + PI) * R * -1, z = ZE - Math.sin((k + 0.5) / 7 * PI) * R - 10, dx = Math.cos((k + 0.5) / 7 * PI) * R, ry = Math.atan2(dx, z - ZE); const s = new THREE.Shape(); s.moveTo(-50, -120); s.lineTo(-50, 800); s.lineTo(50, 800); s.lineTo(50, -120); s.closePath(); s.holes.push(hole(0, 90, 58, 560, 1.1)); put(ext(s, 24, 5), dx, 0, z, ry); lit(new THREE.ShapeGeometry(pane(0, 92, 56, 560, 1.1), 8), dx, 0, z, ry); const e = (k / 7) * PI; put(pier, Math.cos(e) * 262, 0, ZE - Math.sin(e) * 262 - 10); spire(190, 24, 8, parts, new THREE.Matrix4().makeTranslation(Math.cos(e) * 262, 478, ZE - Math.sin(e) * 262 - 10)); }

  // Bake it: one mesh of stone. Worn edges, and darker where the walls shade each other.
  const flat = parts.map((p) => { const q = p.index ? p.toNonIndexed() : p; for (const k of Object.keys(q.attributes)) if (k !== 'position' && k !== 'normal') q.deleteAttribute(k); if (!q.attributes.normal) q.computeVertexNormals(); return q; });
  const sg = mergeGeometries(flat); const sp = sg.attributes.position, ax = new Float32Array(sp.count * 2);
  for (let i = 0; i < sp.count; i++) {
    const x = sp.getX(i), y = sp.getY(i), z = sp.getZ(i), k = 9; sp.setXYZ(i, x + (n3(x / 700, y / 700, z / 700, 2) - 0.5) * k, y + (n3(x / 700 + 0.3, y / 700, z / 700, 2) - 0.5) * k, z + (n3(x / 700, y / 700 + 0.6, z / 700, 2) - 0.5) * k);
    const inside = Math.abs(x) < W - 4 && Math.abs(z) < -L0; ax[i * 2] = inside ? 1 : 0; ax[i * 2 + 1] = (inside ? 0.45 : 0.72 + 0.28 * Math.min(1, y / 900));
  }
  sg.setAttribute('aux', new THREE.BufferAttribute(ax, 2));
  const opt = { a: [0.062, 0.061, 0.08], b: [0.043, 0.042, 0.058], dirt: 0.3, scale: 1 / 420, bump: 0.3, amb: [0.13, 0.2, 0.52], rim: [0.1, 0.2, 0.42], glowAt: at.clone().add(V(0, 260, 0)), glow: [3.2, 1.5, 0.7], glowR: 420,
    albedo: `{ vec3 an = abs(normalize(vM[0]) * 0.0 + inverse(vM) * normalize(vN)); vec2 m = an.y > 0.75 ? vP.xz : vec2(an.x > an.z ? vP.z : vP.x, vP.y); float row = floor(m.y / 5.2); vec2 b = vec2(fract(m.x / 11.0 + row * 0.5) * 11.0, fract(m.y / 5.2) * 5.2); vec2 e2 = min(b, vec2(11.0, 5.2) - b); float d = min(e2.x, e2.y), w = fwidth(m.x) + fwidth(m.y); float id = h13(vec3(floor(m.x / 11.0 + row * 0.5), row, 2.0)); float vis = smoothstep(2.6, 0.5, w); alb *= 1.0 + vis * ((id - 0.5) * 0.45 - 0.35 * (1.0 - smoothstep(0.05, 0.5 + w, d)));
      // Centuries of rain: dark runs down the walls, pale where nothing reached.
      float run = texture(uN3, vec3(m.x * 0.0085, m.y * 0.0007, 0.37)).b * 0.6 + texture(uN3, vec3(m.x * 0.0026, m.y * 0.0004, 0.8)).r * 0.55; alb *= mix(0.42, 1.18, smoothstep(0.36, 0.72, run)); }`,
    extra: `float yy = vP.y; if (yy < 0.0) discard; float wet = smoothstep(140.0, -20.0, yy); col *= 1.0 - wet * 0.55; col += aux.x * alb * vec3(1.1, 0.42, 0.75) * (0.55 + 0.45 * sin(vP.z * 0.012 + vP.y * 0.004)) * 0.9;
      // Light off the water runs up the walls.
      float ca = pow(texture(uN3, vec3(vP.xz * 0.0011 + vP.y * 0.0004, uTime * 0.012)).a, 5.0); col += vec3(0.1, 0.5, 0.75) * ca * smoothstep(520.0, 0.0, yy) * 0.55;` };
  const solid = stone({ ...opt, side: THREE.DoubleSide }), nave = new THREE.Mesh(sg, solid); nave.frustumCulled = false; g.add(nave);
  const flip = new THREE.Mesh(sg, solid); flip.scale.y = -1; flip.frustumCulled = false; g.add(flip);

  // ---- Lit glass.
  const gg = mergeGeometries(glass.map((p) => { const q = p.toNonIndexed(); q.deleteAttribute('uv'); return q; }));
  const gm = new THREE.ShaderMaterial({ side: THREE.DoubleSide, uniforms: uni({}), vertexShader: `#include <common>\n${LOGV}\nvarying vec3 vP; varying vec3 vN; void main(){ vP = position; vN = normal; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\n${GLASS}\nvarying vec3 vP; varying vec3 vN; void main(){\n#include <logdepthbuf_fragment>\nvec2 q = vec2(abs(vN.x) > 0.7 ? vP.z : dot(vP.xz, normalize(vec2(vN.z, -vN.x))), vP.y) / 21.0; vec2 i = floor(q), f = fract(q); float d1 = 9.0, d2 = 9.0; vec2 id = vec2(0.0); for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++) { vec2 o = vec2(x, y), c = o + 0.2 + 0.6 * vec2(h13(vec3(i + o, 1.0)), h13(vec3(i + o, 5.0))); float d = length(c - f); if (d < d1) { d2 = d1; d1 = d; id = i + o; } else if (d < d2) d2 = d; }
      float lead = smoothstep(0.02, 0.09, d2 - d1); vec3 c = gem(h13(vec3(id, 3.0))); float life = 0.75 + 0.35 * sin(uTime * 0.4 + vP.z * 0.006 + h13(vec3(id, 8.0)) * 1.4); gl_FragColor = vec4((c * c * 3.4 + c * 0.5) * (0.12 + 0.88 * lead) * life * uSpaceK, 1.0); }` });
  for (const s of [1, -1]) { const m = new THREE.Mesh(gg, gm); m.scale.y = s; m.frustumCulled = false; g.add(m); }
  // ---- The rose and its beam.
  const rv = (o) => `#include <common>\n${LOGV}\nvarying vec2 vQ; ${o ? 'flat' : ''} varying float vL; ${o ? 'attribute float len;' : ''} void main(){ vQ = position.xy; vec3 p = position; vL = 0.0; ${o || 'p = vec3(position.xy * 158.0, 0.0);'} gl_Position = projectionMatrix * modelViewMatrix * vec4(p, 1.0);\n#include <logdepthbuf_vertex>\n}`;
  const roseM = new THREE.ShaderMaterial({ side: THREE.DoubleSide, uniforms: uni({}), vertexShader: rv(''), fragmentShader: `${HEAD}\n${GLASS}\nvarying vec2 vQ; varying float vL; void main(){\n#include <logdepthbuf_fragment>\nvec3 c = rose(vQ, 0.0); if (length(vQ) > 1.0) discard; gl_FragColor = vec4((c * c * 5.0 + c * 0.7) * (0.85 + 0.15 * sin(uTime * 0.5 + length(vQ) * 5.0)) * uSpaceK, 1.0); }` });
  for (const s of [1, -1]) { const m = new THREE.Mesh(new THREE.CircleGeometry(1, 48), roseM); m.position.set(0, 620 * s, ZW); m.scale.y = s; m.frustumCulled = false; g.add(m); }
  const slices = 44, bp = [], bl = [], bi = []; for (let k = 0; k < slices; k++) { const u = (k + 1) / slices, o = bp.length / 3; for (const [x, y] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { bp.push(x, y, 0); bl.push(u); } bi.push(o, o + 1, o + 2, o, o + 2, o + 3); }
  const bg = new THREE.BufferGeometry(); bg.setAttribute('position', new THREE.Float32BufferAttribute(bp, 3)); bg.setAttribute('len', new THREE.Float32BufferAttribute(bl, 1)); bg.setIndex(bi);
  const beamM = new THREE.ShaderMaterial({ side: THREE.DoubleSide, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: uni({}), vertexShader: rv('vL = len; float s = 158.0 * (1.0 + len * 0.9); p = vec3(position.xy * s, 1500.0 * len); p.y -= len * 260.0; vec3 vd = normalize((modelViewMatrix * vec4(p, 1.0)).xyz); vL += 10.0 * floor(clamp(abs(dot(vd, normalize((modelViewMatrix * vec4(0.0, 0.0, 1.0, 0.0)).xyz))) * 1.6, 0.0, 0.99) * 10.0);'), fragmentShader: `${HEAD}\n${GLASS}\nvarying vec2 vQ; flat varying float vL; void main(){\n#include <logdepthbuf_fragment>\nif (length(vQ) > 1.0) discard; float face = floor(vL / 10.0) / 9.0, vL2 = mod(vL, 10.0); vec3 c = rose(vQ, 0.7) * face * face; float n = texture(uN3, vec3(vQ * 0.4, vL2 * 0.7 - uTime * 0.006)).r; gl_FragColor = vec4(c * c * 0.095 * pow(1.0 - vL2, 1.3) * (0.25 + 1.3 * n) * smoothstep(1.0, 0.75, length(vQ)) * uSpaceK, 1.0); }` });
  const out = new THREE.Mesh(bg, beamM), inn = new THREE.Mesh(bg, beamM); out.position.set(0, 620, ZW + 30); inn.position.set(0, 620, ZW - 30); inn.rotation.y = PI; for (const m of [out, inn]) { m.frustumCulled = false; m.renderOrder = 7; g.add(m); }

  // ---- The lake: black glass with slow rings, coloured by what stands in it, falling off its own edge.
  const LR = 3300, lake = new THREE.Mesh(new THREE.CircleGeometry(LR, 128), new THREE.ShaderMaterial({ transparent: true, side: THREE.DoubleSide, uniforms: uni({ uC: at.clone() }), vertexShader: `#include <common>\n${LOGV}\nvarying vec3 vW; varying vec2 vQ; void main(){ vQ = position.xy; vW = (modelMatrix * vec4(position, 1.0)).xyz; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\nuniform samplerCube uCosmos; varying vec3 vW; varying vec2 vQ; void main(){\n#include <logdepthbuf_fragment>\nfloat r = length(vQ) / ${LR.toFixed(1)}; float e = 0.004; vec3 p = vec3(vQ * 0.0016, uTime * 0.01), p2 = vec3(vQ * 0.007, uTime * 0.03); float h = texture(uN3, p).r + texture(uN3, p2).b * 0.25; vec2 dg = vec2(texture(uN3, p + vec3(e, 0.0, 0.0)).r + texture(uN3, p2 + vec3(e, 0.0, 0.0)).b * 0.25 - h, texture(uN3, p + vec3(0.0, e, 0.0)).r + texture(uN3, p2 + vec3(0.0, e, 0.0)).b * 0.25 - h) / e;
      vec3 V = normalize(cameraPosition - vW); vec3 N = normalize(vec3(-dg.x * 0.035, 1.0, dg.y * 0.035)); if (V.y < 0.0) N.y = -N.y; float fr = 0.04 + 0.96 * pow(1.0 - abs(dot(N, V)), 5.0); vec3 R = reflect(-V, N); vec3 sky = textureLod(uCosmos, R, 0.0).rgb;
      float d = length(vQ * vec2(1.0, 0.55)); vec3 c = vec3(0.004, 0.02, 0.045) + sky * (0.3 + fr) + vec3(0.9, 0.35, 0.15) * exp(-d / 300.0) * 0.14 + vec3(0.1, 0.25, 0.8) * exp(-d / 900.0) * 0.05; c += vec3(0.25, 0.6, 0.9) * pow(smoothstep(0.55, 0.95, texture(uN3, p * 1.7).a), 3.0) * 0.35 * (1.0 - r * 0.6); c += vec3(0.4, 0.75, 1.0) * smoothstep(0.93, 1.0, r) * 0.5 * (0.4 + h); gl_FragColor = vec4(c * uSpaceK, mix(0.58, 0.95, fr) + smoothstep(0.9, 1.0, r) * 0.2); }` }));
  lake.rotation.x = -PI / 2; lake.renderOrder = 3; lake.frustumCulled = false; g.add(lake);
  const fall = new THREE.Mesh(new THREE.CylinderGeometry(LR, LR * 1.16, 3000, 160, 12, true), new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, uniforms: uni({}), vertexShader: `#include <common>\n${LOGV}\nvarying vec2 vU; void main(){ vU = uv; vec3 p = position; float k = 1.0 - uv.y; p.xz *= 1.0 + 0.09 * sqrt(k) * (1.0 + 0.4 * sin(uv.x * 88.0)); gl_Position = projectionMatrix * modelViewMatrix * vec4(p, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\nvarying vec2 vU; void main(){\n#include <logdepthbuf_fragment>\nfloat k = 1.0 - vU.y; float a = vU.x * 6.2831853; vec2 c = vec2(cos(a), sin(a)); float s = texture(uN3, vec3(c * 3.2, k * 0.35 - uTime * 0.05 / (0.5 + k))).b, s2 = texture(uN3, vec3(c * 9.0, k * 0.5 - uTime * 0.09)).r, big = texture(uN3, vec3(c * 0.7, 0.3)).r; float f = smoothstep(0.35, 0.8, s * 0.6 + s2 * 0.5) * smoothstep(0.3, 0.62, big) * pow(1.0 - k, 2.2) * smoothstep(0.0, 0.01, k + 0.004); gl_FragColor = vec4(mix(vec3(0.4, 0.75, 1.0), vec3(0.12, 0.2, 0.75), k) * f * 0.75 * uSpaceK, 1.0); }` }));
  fall.position.y = -1500; fall.renderOrder = 7; fall.frustumCulled = false; g.add(fall);
  // Drifting masonry, mist on the water, sparks of candle-light.
  const rg = rock(9, 31); rg.setAttribute('aux', new THREE.BufferAttribute(new Float32Array(rg.attributes.position.count * 2).map((_, i) => i & 1), 2)); const cnt = 130, im = new THREE.InstancedMesh(rg, stone({ ...opt, scale: 1, bump: 0.4, tumble: true, extra: '' }), cnt), spn = new Float32Array(cnt * 4), Q = new THREE.Quaternion();
  for (let i = 0; i < cnt; i++) { const a = rd() * PI * 2, r = 500 + rd() * 2300, s = 8 + 90 * Math.pow(rd(), 4); im.setMatrixAt(i, M.compose(V(Math.cos(a) * r, 40 + rd() * 1500, Math.sin(a) * r), Q.set(rd() - 0.5, rd() - 0.5, rd() - 0.5, rd()).normalize(), V(s, s, s))); const u = V(rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(); spn.set([u.x, u.y, u.z, (rd() - 0.5) * 0.3], i * 4); }
  rg.setAttribute('aSpin', new THREE.InstancedBufferAttribute(spn, 4)); im.frustumCulled = false; g.add(im);
  const n = 1500, mp = new Float32Array(n * 3), md = new Float32Array(n * 4); for (let i = 0; i < n; i++) { const big = i < 260, a = rd() * PI * 2, r = big ? 300 + rd() * 2900 : 60 + rd() * 1800; mp.set([Math.cos(a) * r, big ? 20 + rd() * 160 : 20 + Math.pow(rd(), 2) * 1500, Math.sin(a) * r], i * 3); md.set([big ? 500 + rd() * 700 : 5 + rd() * 7, big ? 0.02 + rd() * 0.03 : 0.8 + rd() * 2, big ? 1 : rd() * 0.4, rd()], i * 4); }
  g.add(motes(mp, md, { c0: [1.0, 0.55, 0.2], c1: [0.2, 0.42, 0.8], soft: 1.8, near: 12, vert: 'p.y += mod(uTime * (6.0 + dat.w * 10.0) + dat.w * 900.0, 700.0) * step(dat.x, 30.0); p.x += sin(uTime * 0.2 + dat.w * 40.0) * 24.0;' }));
  g.add(halo(5200, `c = vec3(0.12, 0.2, 0.6) * pow(1.0 - r, 3.0) * 0.16 + vec3(0.9, 0.35, 0.2) * pow(1.0 - r, 9.0) * 0.06;`, {}, 5));
  const solids = []; for (let i = 0; i < 12; i++) for (const s of [-1, 1]) solids.push({ c: V(s * (W + 85), 250, L0 + (i + 0.5) * BAY), r: 60 });
  return { group: g, name: 'The Drowned Cathedral', reach: 6200, core: 3600, light: [0.75, 0.5, 0.95], power: 1.0, solids: [], ZW, W, L0 };
}
