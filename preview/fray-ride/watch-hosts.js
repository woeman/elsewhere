// Watch me play, the hosts for the big battles: horses that gallop, knights with lances and dyed cloth, soldiers with
// armour, cloaks and painted shields. Only used by watch-battles.js. Colours still come from art.js liveries.
import * as THREE from 'three';

const V = (x, y, z) => new THREE.Vector3(x, y, z), col = new THREE.Color();

// ------------------------------------------------------------------ a small sculpting kit
// Every vertex can hang from two joints: b1 = (hip y, hip z, step offset, swing), b2 = (knee y, knee z, bend, kind)
// kind: 0 body or leg, 3 weapon arm, 4 shield arm, 5 cloth that streams behind
class Sculpt {
  constructor() { this.p = []; this.n = []; this.c = []; this.t = []; this.b1 = []; this.b2 = []; this.bone = [0, 0, 0, 0]; this.joint = [0, 0, 0, 0]; }
  hang(b1 = [0, 0, 0, 0], b2 = [0, 0, 0, 0]) { this.bone = b1; this.joint = b2; return this; }
  vert(p, n, c, tint, b2) { this.p.push(p.x, p.y, p.z); this.n.push(n.x, n.y, n.z); this.c.push(c.r, c.g, c.b); this.t.push(tint); this.b1.push(...this.bone); this.b2.push(...(b2 || this.joint)); }
  // a tube through points, each [x, y, z, radius]; sx/sy squash it across; colour may be a list, one per ring
  tube(pts, sides, colour, { tint = 0, sx = 1, sy = 1, from = 0, to = Math.PI * 2, knee = null, cap = true, dense = 0 } = {}) {
    if (dense) { const cat = (a, b, c, d, t) => 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t), q = [], cc = Array.isArray(colour) ? [] : colour, n = pts.length; for (let i = 0; i < n - 1; i++) for (let s = 0; s < dense; s++) { const A = pts[Math.max(0, i - 1)], D = pts[Math.min(n - 1, i + 2)]; q.push([0, 1, 2, 3].map((k) => { const v = cat(A[k], pts[i][k], pts[i + 1][k], D[k], s / dense); return k === 3 ? Math.max(0.004, v) : v; })); if (cc !== colour) cc.push(colour[s / dense < 0.5 ? i : i + 1]); } q.push(pts[n - 1]); if (cc !== colour) cc.push(colour[n - 1]); pts = q; colour = cc; }
    const rings = [], P = pts.map((q) => V(q[0], q[1], q[2])), d = V(0, 0, 0), a = V(0, 0, 0), b = V(0, 0, 0), full = to - from > 6.28;
    P.forEach((p, i) => {
      d.copy(P[Math.min(i + 1, P.length - 1)]).sub(P[Math.max(i - 1, 0)]).normalize();
      a.set(1, 0, 0); if (Math.abs(d.x) > 0.9) a.set(0, 0, 1); b.crossVectors(d, a).normalize(); a.crossVectors(b, d).normalize();
      const ring = [], m = full ? sides : sides + 1;
      for (let s = 0; s < m; s++) { const w = from + (to - from) * s / sides, cx = Math.cos(w) * sx, cy = Math.sin(w) * sy; const n = V(0, 0, 0).addScaledVector(a, Math.cos(w) / sx).addScaledVector(b, Math.sin(w) / sy).normalize(); ring.push({ p: p.clone().addScaledVector(a, cx * pts[i][3]).addScaledVector(b, cy * pts[i][3]), n }); }
      const i0 = Math.max(i - 1, 0), i1 = Math.min(i + 1, P.length - 1), L = P[i0].distanceTo(P[i1]) || 1, sl = Math.max(-2, Math.min(2, (pts[i1][3] - pts[i0][3]) / L)); for (const v of ring) v.n.addScaledVector(d, -sl).normalize();
      rings.push(ring);
    });
    const cs = Array.isArray(colour) ? colour : pts.map(() => colour);
    const put = (i, s) => { const r = rings[i][s % rings[i].length]; this.vert(r.p, r.n, col.set(cs[i]), Array.isArray(tint) ? tint[i] : tint, knee ? (pts[i][1] < knee[0] + 0.02 ? [knee[0], knee[1], knee[2], this.joint[3]] : [0, 0, 0, this.joint[3]]) : null); };
    const m = full ? sides : sides;
    for (let i = 0; i < rings.length - 1; i++) for (let s = 0; s < m; s++) { put(i, s); put(i + 1, s); put(i, s + 1); put(i, s + 1); put(i + 1, s); put(i + 1, s + 1); }
    if (cap && full) for (const [i, f] of [[0, 1], [rings.length - 1, 0]]) { if (pts[i][3] < 0.03) continue; const n = P[i].clone().sub(P[i ? i - 1 : 1]).normalize(), c = col.set(cs[i]).clone(), tt = Array.isArray(tint) ? tint[i] : tint; const kb = knee ? (pts[i][1] < knee[0] + 0.02 ? [knee[0], knee[1], knee[2], this.joint[3]] : [0, 0, 0, this.joint[3]]) : null;
      for (let s = 0; s < sides; s++) { const A = rings[i][s].p, B = rings[i][(s + 1) % sides].p; const o = f ? [A, B] : [B, A]; this.vert(P[i], n, c, tt, kb); this.vert(o[0], n, c, tt, kb); this.vert(o[1], n, c, tt, kb); } }
    return this;
  }
  ball(x, y, z, r, colour, { tint = 0, sx = 1, sy = 1, sz = 1, w = 8, h = 6 } = {}) { return this.mesh(new THREE.SphereGeometry(r, w, h).scale(sx, sy, sz).translate(x, y, z), colour, tint); }
  mesh(g, colour, tint = 0) { g = g.index ? g.toNonIndexed() : g; const p = g.attributes.position, n = g.attributes.normal, a = V(0, 0, 0), b = V(0, 0, 0); col.set(colour); const c = col.clone(); for (let i = 0; i < p.count; i++) this.vert(a.fromBufferAttribute(p, i), b.fromBufferAttribute(n, i), c, tint); return this; }
  // a sheet: rows of points, two sided through the material
  sheet(rows, colour, tint = 1, trim = null) {
    const nrm = (i, j) => { const A = rows[Math.min(i + 1, rows.length - 1)][j], B = rows[Math.max(i - 1, 0)][j], C = rows[i][Math.min(j + 1, rows[i].length - 1)], D = rows[i][Math.max(j - 1, 0)]; return A.clone().sub(B).cross(C.clone().sub(D)).normalize(); };
    for (let i = 0; i < rows.length - 1; i++) for (let j = 0; j < rows[i].length - 1; j++) for (const [a, b] of [[i, j], [i + 1, j], [i, j + 1], [i, j + 1], [i + 1, j], [i + 1, j + 1]]) { const edge = trim && i === rows.length - 2; this.vert(rows[a][b], nrm(a, b), col.set(edge ? trim : colour), edge ? 0 : tint); }
    return this;
  }
  build() {
    const g = new THREE.BufferGeometry(); const at = (k, a, n) => g.setAttribute(k, new THREE.Float32BufferAttribute(a, n));
    at('position', this.p, 3); at('normal', this.n, 3); at('color', this.c, 3); at('aTint', this.t, 1); at('aB1', this.b1, 4); at('aB2', this.b2, 4); g.computeBoundingSphere(); return g;
  }
}

const SKIN = '#c79a7c', STEEL = '#c3c9d1', DARKSTEEL = '#7e868f', LEATHER = '#573d2a', WOOD = '#7a5a3a', BOOT = '#2e241e', GOLD = '#d8b060', MAIL = '#83898f';
const disc = (r, bulge, sides = 14) => { const g = new THREE.SphereGeometry(r, sides, 5, 0, Math.PI * 2, 0, 0.62); g.scale(1 / Math.sin(0.62), bulge, 1 / Math.sin(0.62)); g.translate(0, -r * Math.cos(0.62) * bulge, 0); return g; };

function headAndHelm(k, x, y, z, kind) {
  k.hang(); k.ball(x, y, z, 0.115, SKIN, { sy: 1.2, w: 8, h: 6 });
  if (kind === 'archer' || kind === 'horsebow') { // a hood or a fur cap
    if (kind === 'archer') { k.tube([[x, y - 0.2, z - 0.02, 0.2], [x, y - 0.06, z - 0.03, 0.15], [x, y + 0.08, z - 0.02, 0.15], [x, y + 0.17, z - 0.05, 0.1], [x, y + 0.2, z - 0.14, 0.03]], 8, '#ffffff', { tint: 1, cap: false }); }
    else { k.tube([[x, y + 0.02, z, 0.165], [x, y + 0.1, z, 0.175], [x, y + 0.13, z, 0.13], [x, y + 0.3, z, 0.02]], 9, ['#5a3d26', '#6b4a2e', '#ffffff', GOLD], { tint: [0, 0, 1, 0], cap: false }); }
  } else if (kind === 'pike') { k.tube([[x, y + 0.03, z, 0.27], [x, y + 0.07, z, 0.16], [x, y + 0.17, z, 0.13], [x, y + 0.24, z, 0.03]], 10, STEEL, { cap: false }); }
  else { k.tube([[x, y - 0.17, z - 0.02, 0.17], [x, y - 0.03, z - 0.01, 0.145]], 9, MAIL, { cap: false }); k.tube([[x, y + 0.0, z, 0.15], [x, y + 0.1, z, 0.142], [x, y + 0.21, z, 0.08], [x, y + 0.29, z, 0.012]], 10, [DARKSTEEL, STEEL, STEEL, GOLD], { cap: false }); k.tube([[x, y + 0.05, z + 0.145, 0.018], [x, y - 0.09, z + 0.15, 0.014]], 4, STEEL); }
}
function cloak(k, y0, z0, len, wide, spread) { // hangs from the shoulders and streams behind
  k.hang([y0, z0, 0, 0], [0, 0, 0, 5]); const rows = [];
  for (let i = 0; i <= 4; i++) { const t = i / 4, row = []; for (let j = 0; j <= 5; j++) { const s = j / 5 * 2 - 1; row.push(V(s * (wide + spread * t), y0 - len * t, z0 - 0.05 - (1 - s * s) * 0.07 - t * 0.16)); } rows.push(row); }
  k.sheet(rows, '#d8d8d8', 1, GOLD);
}

export function soldierGeometry(kind) {
  const k = new Sculpt();
  if (kind === 'rider' || kind === 'horsebow') return horseman(k, kind);
  const heavy = kind === 'foot' || kind === 'pike';
  for (const [s, off] of [[-1, 0], [1, 0.5]]) { // legs: thigh, knee, shin, boot
    const x = s * 0.11; k.hang([0.9, 0, off, 0.62], [0, 0, 0, 0]);
    k.tube([[x, 0.92, 0, 0.1], [x, 0.5, 0.02, 0.07], [x, 0.46, 0.02, 0.07], [x, 0.3, -0.01, 0.068], [x, 0.09, -0.02, 0.05]], 6, heavy ? [MAIL, MAIL, BOOT, BOOT, BOOT] : ['#5b4a3a', '#5b4a3a', BOOT, BOOT, BOOT], { knee: [0.48, 0.02, 0.9] });
    k.tube([[x, 0.05, -0.06, 0.055], [x, 0.05, 0.05, 0.06], [x, 0.035, 0.15, 0.035]], 6, BOOT, { knee: [0.48, 0.02, 0.9] });
  }
  k.hang();
  k.tube([[0, 0.66, 0, 0.27], [0, 0.86, 0, 0.215], [0, 0.99, 0, 0.18], [0, 1.02, 0, 0.18], [0, 1.24, 0, 0.215], [0, 1.4, -0.01, 0.2], [0, 1.47, -0.01, 0.09]], 10, ['#ffffff', '#f0f0f0', LEATHER, '#ffffff', '#ffffff', heavy ? MAIL : '#ffffff', SKIN], { tint: [1, 1, 0, 1, 1, heavy ? 0 : 1, 0], sy: 0.76, cap: false });
  headAndHelm(k, 0, 1.6, 0.01, kind);
  if (heavy) cloak(k, 1.42, -0.12, 0.95, 0.17, 0.13);
  k.hang([1.4, 0, 0, 0], [0, 0, 0, 3]); // weapon arm
  k.tube([[0.22, 1.4, 0, 0.075], [0.29, 1.18, 0.02, 0.06], [0.28, 1.08, 0.2, 0.05], [0.28, 1.08, 0.26, 0.045]], 6, [heavy ? MAIL : '#ffffff', '#e8e8e8', LEATHER, SKIN], { tint: [heavy ? 0 : 1, 1, 0, 0] });
  if (kind === 'foot') { k.tube([[0.28, 0.1, 0.13, 0.017], [0.28, 2.2, 0.36, 0.015]], 5, WOOD); k.tube([[0.28, 2.18, 0.358, 0.02], [0.28, 2.27, 0.367, 0.05], [0.28, 2.5, 0.39, 0.004]], 5, STEEL, { sx: 1, sy: 0.35 }); }
  else if (kind === 'pike') { k.tube([[0.27, 0.95, -0.7, 0.02], [0.26, 1.5, 1.2, 0.02], [0.25, 2.05, 3.2, 0.015]], 5, WOOD); k.tube([[0.25, 2.04, 3.18, 0.02], [0.25, 2.07, 3.3, 0.045], [0.25, 2.13, 3.55, 0.004]], 5, STEEL, { sy: 0.35 }); }
  k.hang([1.4, 0, 0, 0], [0, 0, 0, 4]); // shield or bow arm
  k.tube([[-0.22, 1.4, 0, 0.075], [-0.29, 1.18, 0.05, 0.06], [-0.26, 1.12, 0.24, 0.048]], 6, [heavy ? MAIL : '#ffffff', '#e8e8e8', SKIN], { tint: [heavy ? 0 : 1, 1, 0] });
  if (kind === 'foot') { const m = new THREE.Matrix4().makeRotationZ(Math.PI / 2 - 0.12).setPosition(-0.36, 1.1, 0.17); const m2 = new THREE.Matrix4().makeRotationY(-0.55); const place = (g) => g.applyMatrix4(m).applyMatrix4(m2); k.mesh(place(disc(0.38, 0.34)), '#ffffff', 1); k.mesh(place(new THREE.TorusGeometry(0.37, 0.02, 4, 16).rotateX(Math.PI / 2).translate(0, 0.0, 0)), GOLD); k.mesh(place(new THREE.SphereGeometry(0.075, 8, 5).translate(0, 0.09, 0)), STEEL); for (let i = 0; i < 4; i++) k.mesh(place(new THREE.BoxGeometry(0.05, 0.02, 0.27).translate(0, 0.055, 0.17).rotateX(0.18).rotateY(i * Math.PI / 2 + 0.78)), '#efe6cf'); }
  else if (kind === 'archer') { const b = []; for (let i = 0; i <= 8; i++) { const a = -1.15 + i / 8 * 2.3; b.push([-0.27, 1.14 + Math.sin(a) * 0.92, 0.0 + Math.cos(a) * 0.36, 0.013 + 0.008 * Math.cos(a)]); } k.tube(b, 5, '#9a6f42'); k.tube([[-0.27, 0.3, 0.147, 0.004], [-0.27, 1.98, 0.147, 0.004]], 3, '#e8e0cc'); k.hang(); k.tube([[0.12, 1.0, -0.2, 0.06], [0.2, 1.48, -0.24, 0.07]], 7, LEATHER); k.tube([[0.2, 1.46, -0.24, 0.055], [0.22, 1.62, -0.25, 0.06]], 7, '#efe6d2'); }
  return k.build();
}

// Horse body shared by the crowd's horses and the warlock's: rings from tail to chest
const BARREL = [[-0.98, 1.36, 0.06], [-0.92, 1.36, 0.22], [-0.74, 1.37, 0.335], [-0.5, 1.37, 0.355], [-0.2, 1.31, 0.335], [0.1, 1.29, 0.345], [0.38, 1.31, 0.35], [0.6, 1.34, 0.315], [0.76, 1.37, 0.2], [0.82, 1.38, 0.05]];
function horseman(k, kind) {
  const bow = kind === 'horsebow', coat = bow ? '#8a6242' : '#54392a', dark = bow ? '#3a2a20' : '#1c1613';
  k.hang(); k.tube(BARREL.map(([z, y, r]) => [0, y, z, r]), 9, coat, { sy: 1.12, cap: false });
  k.tube([[0, 1.4, 0.52, 0.29], [0, 1.62, 0.76, 0.215], [0, 1.88, 0.95, 0.155], [0, 2.03, 1.03, 0.12]], 8, coat, { sx: 0.72, cap: false });
  k.tube([[0, 2.1, 0.96, 0.05], [0, 2.08, 1.05, 0.125], [0, 1.97, 1.2, 0.108], [0, 1.83, 1.37, 0.075], [0, 1.78, 1.43, 0.068], [0, 1.75, 1.46, 0.02]], 7, [coat, coat, coat, coat, dark, dark], { sx: 0.8 });
  for (const s of [-1, 1]) k.tube([[s * 0.055, 2.14, 1.0, 0.035], [s * 0.065, 2.28, 0.99, 0.004]], 4, coat);
  k.tube([[0, 1.62, 0.5, 0.05], [0, 1.86, 0.7, 0.09], [0, 2.1, 0.88, 0.08], [0, 2.18, 1.0, 0.03]], 5, dark, { sx: 0.42 });
  k.hang([1.45, -0.95, 0, 0], [0, 0, 0, 5]); k.tube([[0, 1.46, -0.94, 0.045], [0, 1.4, -1.06, 0.08], [0, 1.1, -1.15, 0.1], [0, 0.72, -1.17, 0.03]], 6, dark);
  for (const [s, front, off] of [[-1, 1, 0.5], [1, 1, 0.62], [-1, 0, 0], [1, 0, 0.12]]) {
    const x = s * 0.17, z = front ? 0.5 : -0.62; k.hang([1.2, z, off, front ? 0.72 : 0.66]);
    if (front) k.tube([[x, 1.28, z, 0.16], [x, 0.98, z + 0.02, 0.095], [x, 0.7, z + 0.02, 0.066], [x, 0.66, z + 0.02, 0.066], [x, 0.36, z, 0.043], [x, 0.17, z, 0.055], [x, 0.1, z + 0.04, 0.05], [x, 0.0, z + 0.05, 0.075]], 6, [coat, coat, coat, coat, coat, dark, dark, dark], { knee: [0.68, z + 0.02, 1.25] });
    else k.tube([[x, 1.36, z, 0.24], [x, 1.02, z + 0.02, 0.15], [x, 0.76, z - 0.12, 0.08], [x, 0.7, z - 0.14, 0.07], [x, 0.36, z - 0.08, 0.045], [x, 0.17, z - 0.06, 0.057], [x, 0.1, z - 0.02, 0.05], [x, 0.0, z - 0.01, 0.075]], 6, [coat, coat, coat, coat, coat, dark, dark, dark], { knee: [0.73, z - 0.13, -0.95] });
  }
  if (!bow) { // caparison: a dyed cloth over the back that hangs down both flanks
    k.hang([1.3, 0, 0, 0], [0, 0, 0, 6]); const rows = []; const zs = [-0.94, -0.7, -0.4, -0.1, 0.2, 0.5, 0.74];
    for (const s of [-1, 1]) { const rr = []; for (let i = 0; i <= 5; i++) { const t = i / 5; rr.push(zs.map((z) => { const b = 0.4 * (Math.abs(z) > 0.85 ? 0.75 : 1); const a = Math.min(1, t * 1.8) * 1.5; const drop = Math.max(0, t - 0.55) / 0.45; return V(s * (Math.sin(a) * b + drop * 0.07), 1.33 + Math.cos(a) * b * 1.12 - drop * 0.62, z + (z < 0 ? -1 : 1) * drop * 0.05); })); } if (s < 0) rr.forEach((r) => r.reverse()); rows.push(rr); }
    for (const rr of rows) k.sheet(rr, '#ffffff', 1, GOLD);
    k.tube([[0, 2.14, 1.0, 0.128], [0, 2.0, 1.2, 0.125], [0, 1.9, 1.32, 0.095]], 7, STEEL, { sx: 0.84, cap: false });
  } else { k.hang(); k.tube([[0, 1.36, -0.3, 0.39], [0, 1.35, 0.2, 0.39]], 9, '#ffffff', { tint: 1, sy: 1.12, cap: false, from: -2.6, to: 2.6 }); }
  k.hang(); // the rider
  k.tube([[0, 1.68, -0.36, 0.1], [0, 1.72, -0.2, 0.13], [0, 1.7, 0.08, 0.12], [0, 1.78, 0.2, 0.06]], 7, LEATHER, { sx: 1.7, sy: 0.6 });
  for (const s of [-1, 1]) k.tube([[s * 0.12, 1.82, -0.06, 0.12], [s * 0.38, 1.62, 0.2, 0.085], [s * 0.42, 1.58, 0.2, 0.08], [s * 0.42, 1.18, 0.08, 0.055], [s * 0.42, 1.12, 0.22, 0.05]], 6, bow ? ['#6a5540', '#6a5540', BOOT, BOOT, BOOT] : [MAIL, STEEL, STEEL, DARKSTEEL, DARKSTEEL]);
  k.tube([[0, 1.74, -0.08, 0.26], [0, 1.9, -0.09, 0.19], [0, 2.14, -0.06, 0.215], [0, 2.32, -0.06, 0.2], [0, 2.4, -0.06, 0.08]], 9, ['#ffffff', LEATHER, '#ffffff', bow ? '#ffffff' : STEEL, SKIN], { tint: [1, 0, 1, bow ? 1 : 0, 0], sy: 0.78, cap: false });
  headAndHelm(k, 0, 2.52, -0.04, kind); if (!bow) k.tube([[0, 2.8, -0.04, 0.02], [0, 2.92, -0.12, 0.06], [0, 2.8, -0.34, 0.05], [0, 2.62, -0.42, 0.01]], 5, '#ffffff', { tint: 1, sx: 0.5 });
  cloak(k, 2.32, -0.2, bow ? 0.55 : 0.85, 0.17, 0.16);
  k.hang([2.3, 0, 0, 0], [0, 0, 0, 3]);
  k.tube([[0.22, 2.3, -0.06, 0.08], [0.33, 2.06, -0.04, 0.065], [0.33, 1.98, 0.2, 0.052]], 6, bow ? ['#ffffff', '#ffffff', SKIN] : [STEEL, MAIL, STEEL], { tint: bow ? [1, 1, 0] : 0 });
  if (!bow) { k.tube([[0.34, 1.78, -0.9, 0.025], [0.34, 1.97, 0.18, 0.03], [0.32, 2.42, 2.75, 0.014]], 5, ['#efe6cf', '#ffffff', '#efe6cf'], { tint: [0, 1, 0] }); k.tube([[0.32, 2.41, 2.73, 0.02], [0.32, 2.43, 2.84, 0.045], [0.32, 2.47, 3.05, 0.004]], 5, STEEL, { sy: 0.35 }); k.sheet([[V(0.32, 2.4, 2.66), V(0.32, 2.34, 2.3), V(0.32, 2.3, 1.95)], [V(0.32, 2.14, 2.7), V(0.34, 2.18, 2.3), V(0.32, 2.29, 1.94)]], '#ffffff', 1); }
  k.hang([2.3, 0, 0, 0], [0, 0, 0, 4]);
  k.tube([[-0.22, 2.3, -0.06, 0.08], [-0.33, 2.06, -0.02, 0.065], [-0.28, 1.98, 0.22, 0.052]], 6, bow ? ['#ffffff', '#ffffff', SKIN] : [STEEL, MAIL, STEEL], { tint: bow ? [1, 1, 0] : 0 });
  if (bow) { const b = []; for (let i = 0; i <= 8; i++) { const a = -1.2 + i / 8 * 2.4; b.push([-0.32, 2.02 + Math.sin(a) * 0.56, 0.04 + Math.cos(a) * 0.3 + (Math.abs(a) > 1 ? 0.05 : 0), 0.015]); } k.tube(b, 5, '#8a5a34'); }
  else { const m = new THREE.Matrix4().makeRotationZ(Math.PI / 2).setPosition(-0.42, 2.0, 0.08); k.mesh(disc(0.33, 0.3).applyMatrix4(m), '#ffffff', 1); k.mesh(new THREE.TorusGeometry(0.32, 0.018, 4, 14).rotateX(Math.PI / 2).applyMatrix4(m), GOLD); k.mesh(new THREE.SphereGeometry(0.07, 7, 5).translate(0, 0.08, 0).applyMatrix4(m), GOLD); }
  return k.build();
}

// The moving parts, in the vertex shader. Same instance attributes as the game's own crowd.
export const crowdLight = { uSunD: { value: V(0, 1, 0) }, uRim: { value: new THREE.Color(0, 0, 0) } };
export function crowdMaterial(hip) {
  const horse = hip > 1, m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.72, metalness: 0.0, side: THREE.DoubleSide });
  const move = `
    float ph = aAnim.x, amp = aAnim.y, atk = aAnim.z, run = smoothstep(0.55, 1.0, amp);
    float kind = aB2.w, a1 = 0.0;
    if (aB2.z != 0.0) { float w = ph + aB1.z * 6.2832; float bend = max(0.0, sin(w + 1.75)) * aB2.z * amp; vec2 pv = aB2.xy; transformed.yz = rot2(transformed.yz - pv, bend) + pv; nn.yz = rot2(nn.yz, bend); }
    if (aB1.w > 0.0) { float w = ph + aB1.z * 6.2832; a1 = -sin(w) * aB1.w * amp ${horse ? '* (0.75 + 0.35 * run)' : ''}; transformed.yz = rot2(transformed.yz - aB1.xy, a1) + aB1.xy; nn.yz = rot2(nn.yz, a1); }
    else if (kind > 2.5 && kind < 3.5) { float a = -atk * ${horse ? '0.45' : '1.15'} + sin(ph) * 0.09 * amp ${horse ? '+ run * 0.0' : ''}; transformed.yz = rot2(transformed.yz - aB1.xy, a) + aB1.xy; nn.yz = rot2(nn.yz, a); transformed.z += atk * 0.3; }
    else if (kind > 3.5 && kind < 4.5) { float a = sin(ph) * 0.1 * amp - atk * 0.25; transformed.yz = rot2(transformed.yz - aB1.xy, a) + aB1.xy; nn.yz = rot2(nn.yz, a); }
    else if (kind > 4.5 && kind < 5.5) { float dn = max(0.0, aB1.x - transformed.y); float lift = amp * ${horse ? '1.05' : '0.45'}; float wv = sin(ph * 1.3 + dn * 5.0 + aAnim.x * 0.1) * 0.1 * (0.35 + amp) * dn; float a = lift * min(1.0, dn * 1.6) + wv; transformed.yz = rot2(transformed.yz - aB1.xy, a) + aB1.xy; nn.yz = rot2(nn.yz, a); transformed.x += sin(ph * 0.9 + dn * 4.0) * 0.05 * dn * amp; }
    else if (kind > 5.5) { float dn = clamp((1.2 - transformed.y) * 2.0, 0.0, 1.0); transformed.x += sign(transformed.x) * (0.04 + 0.05 * sin(ph * 1.0 + transformed.z * 5.0)) * dn * amp; transformed.z -= dn * amp * 0.1; }
    ${horse ? 'float rock = sin(ph + 0.6) * 0.075 * run; transformed.yz = rot2(transformed.yz - vec2(1.2, 0.0), rock) + vec2(1.2, 0.0); transformed.y += (0.5 + 0.5 * sin(ph * 1.0 + 2.2)) * 0.14 * run + abs(sin(ph)) * 0.05 * amp;' : 'transformed.y += abs(sin(ph)) * 0.05 * amp; transformed.x += sin(ph) * 0.02 * amp;'}`;
  const head = `#include <common>
    attribute float aTint; attribute vec4 aB1, aB2, aAnim; varying vec3 vWN, vWP; vec2 rot2(vec2 p, float a){ float c = cos(a), s = sin(a); return vec2(p.x * c - p.y * s, p.x * s + p.y * c); }`;
  m.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, crowdLight);
    s.vertexShader = s.vertexShader.replace('#include <common>', head)
      .replace('#include <beginnormal_vertex>', 'vec3 nn = normal; vec3 transformed = position;' + move + '\n vec3 objectNormal = nn;')
      .replace('#include <begin_vertex>', '')
      .replace('#include <color_vertex>', 'vColor = color;\n#ifdef USE_INSTANCING_COLOR\n vColor = mix(color, color * instanceColor, aTint);\n#endif')
      .replace('#include <worldpos_vertex>', '#include <worldpos_vertex>\n vWP = (modelMatrix * instanceMatrix * vec4(transformed, 1.0)).xyz; vWN = normalize(mat3(instanceMatrix) * nn);');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 uSunD, uRim; varying vec3 vWN, vWP;')
      .replace('#include <lights_physical_fragment>', '#include <lights_physical_fragment>\n material.specularF90 = 0.06; material.specularColor *= 0.4;') // cloth and hide, not wax: no mirror glare against a low sun
      // light catching the edges when the sun is behind them, and darker toward the feet
      .replace('#include <opaque_fragment>', `vec3 tV = normalize(cameraPosition - vWP); vec3 wn = normalize(vWN) * (gl_FrontFacing ? 1.0 : -1.0); float edge = pow(1.0 - abs(dot(tV, wn)), 2.6); float back = 0.25 + 0.75 * pow(max(0.0, dot(-tV, uSunD)), 2.0);
        outgoingLight += uRim * edge * back * (1.0 - 0.88 * smoothstep(14.0, 60.0, distance(cameraPosition, vWP))) * (0.35 + diffuseColor.rgb);\n#include <opaque_fragment>`);
  };
  m.customProgramCacheKey = () => 'watchcrowd' + horse;
  return m;
}
// shadows need the same pose
export function crowdDepth(hip) {
  const src = crowdMaterial(hip), d = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, side: THREE.DoubleSide }); let body = '';
  const probe = { uniforms: {}, vertexShader: '#include <common>\n#include <beginnormal_vertex>\n', fragmentShader: '#include <common>\n#include <opaque_fragment>' }; src.onBeforeCompile(probe);
  body = probe.vertexShader.split('vec3 nn = normal;')[1].split('vec3 objectNormal')[0]; src.dispose();
  d.onBeforeCompile = (s) => { s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute vec4 aB1, aB2, aAnim; vec2 rot2(vec2 p, float a){ float c = cos(a), s = sin(a); return vec2(p.x * c - p.y * s, p.x * s + p.y * c); }').replace('#include <begin_vertex>', 'vec3 nn = vec3(0.0, 1.0, 0.0);' + body); };
  d.customProgramCacheKey = () => 'watchcrowdd' + (hip > 1); return d;
}

export const cloth = (hip) => crowdMaterial(hip); cloth.depth = crowdDepth; // what crowd.js dresses them in
