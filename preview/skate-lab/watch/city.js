// Skate Lab, the film version: the plaza exactly where the physics says it is, and the city round it.
import * as THREE from '../../pale-ski/vendor/three.module.min.js';
import { mergeGeometries } from '../../pale-ski/vendor/BufferGeometryUtils.js';
import { V, U, stone, facade, SKY } from './look.js';
const C = window.SkateCore;

// Builds with the game's own coordinates; sorts out winding by the way a face should look.
class Build {
  constructor(fac) { this.p = []; this.n = []; this.c = []; this.w = []; this.f = fac ? [] : null; this.i = []; this.k = 0; }
  vert(p, n, c, w, f) { this.p.push(-p[0], p[1], p[2]); this.n.push(-n[0], n[1], n[2]); this.c.push(c.r, c.g, c.b); this.w.push(...(w || [0, 0, 0])); if (this.f) this.f.push(...(f || [0, 0, 0, 0])); return this.k++; }
  face(a, b, d, na) { const P = this.p, g = i => new THREE.Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); const A = g(a), n = g(b).sub(A).cross(g(d).sub(A)); if (n.dot(na) < 0) this.i.push(a, d, b); else this.i.push(a, b, d); }
  quad(ps, out, col, wear, ns, fs) {
    const e1 = [0, 1, 2].map(i => ps[1][i] - ps[0][i]), e2 = [0, 1, 2].map(i => ps[3][i] - ps[0][i]);
    let n = [e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0]]; const l = Math.hypot(...n) || 1; n = n.map(v => v / l); if (n[0] * out[0] + n[1] * out[1] + n[2] * out[2] < 0) n = n.map(v => -v);
    const q = ps.map((p, i) => this.vert(p, ns ? ns[i] : n, col, Array.isArray(wear?.[0]) ? wear[i] : wear, fs && fs[i])), na = new THREE.Vector3(-n[0], n[1], n[2]);
    this.face(q[0], q[1], q[2], na); this.face(q[0], q[2], q[3], na);
  }
  box(x0, x1, y0, y1, z0, z1, col, wear, skip = '') {
    const w = wear || [0, 0, 0];
    if (!skip.includes('t')) this.quad([[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]], [0, 1, 0], col, w);
    if (!skip.includes('w')) this.quad([[x0, y0, z0], [x0, y1, z0], [x0, y1, z1], [x0, y0, z1]], [-1, 0, 0], col, w);
    if (!skip.includes('e')) this.quad([[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], [1, 0, 0], col, w);
    if (!skip.includes('s')) this.quad([[x0, y0, z0], [x1, y0, z0], [x1, y1, z0], [x0, y1, z0]], [0, 0, -1], col, w);
    if (!skip.includes('n')) this.quad([[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], [0, 0, 1], col, w);
  }
  // Extrude a closed plan (list of [x,z]) between two heights, with room for windows.
  prism(plan, y0, y1, col, type, seed, topScale = 1, cap = true, capCol) {
    let u = 0; const cx = plan.reduce((a, p) => a + p[0], 0) / plan.length, cz = plan.reduce((a, p) => a + p[1], 0) / plan.length, up = p => [cx + (p[0] - cx) * topScale, cz + (p[1] - cz) * topScale];
    for (let i = 0; i < plan.length; i++) { const a = plan[i], b = plan[(i + 1) % plan.length], len = Math.hypot(b[0] - a[0], b[1] - a[1]), ta = up(a), tb = up(b), mx = (a[0] + b[0]) / 2 - cx, mz = (a[1] + b[1]) / 2 - cz;
      this.quad([[a[0], y0, a[1]], [b[0], y0, b[1]], [tb[0], y1, tb[1]], [ta[0], y1, ta[1]]], [mx, 0, mz], col, null, null, [[u, y0, seed, type], [u + len, y0, seed, type], [u + len, y1, seed, type], [u, y1, seed, type]]); u += len; }
    if (cap) { const n = [0, 1, 0], c0 = this.vert([cx, y1, cz], n, capCol || col), r = plan.map(p => { const t = up(p); return this.vert([t[0], y1, t[1]], n, capCol || col); }), up3 = new THREE.Vector3(0, 1, 0); for (let i = 0; i < r.length; i++) this.face(c0, r[i], r[(i + 1) % r.length], up3); }
  }
  geo() { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); if (this.f) g.setAttribute('fac', new THREE.Float32BufferAttribute(this.f, 4)); else g.setAttribute('wear', new THREE.Float32BufferAttribute(this.w, 3)); g.setIndex(this.i); return g; }
}
const col = (h, k = 1) => new THREE.Color(h).multiplyScalar(k);
let seed = 77; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; }, rr = (a, b) => a + (b - a) * rnd(), pick = l => l[Math.floor(rnd() * l.length)];

function bakeAO(park) {
  const W = 320, H = 548, h = new Float32Array(W * H), X = i => -14 + (i + .5) / W * 28, Z = j => -12 + (j + .5) / H * 48;
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const z = Z(j); let y = C.surface(park, X(i), z); for (const q of park.quarters) { const d = (z - q.toe) * q.dir - C.quarterLength(q); if (Math.abs(X(i) - q.x) < q.width / 2 && d >= 0 && d < 1.3) y = C.quarterProfile(q, 9).h; } h[j * W + i] = y; }
  const out = new Uint8Array(W * H), dirs = [], cell = 28 / W; for (let a = 0; a < 16; a++) dirs.push([Math.cos(a * Math.PI / 8), Math.sin(a * Math.PI / 8)]);
  for (let j = 0; j < H; j++) for (let i = 0; i < W; i++) { const y = h[j * W + i]; let occ = 0; for (const [dx, dy] of dirs) { let m = 0; for (const r of [1, 2, 4, 7, 12, 20]) { const ii = Math.round(i + dx * r), jj = Math.round(j + dy * r); if (ii < 0 || jj < 0 || ii >= W || jj >= H) break; m = Math.max(m, (h[jj * W + ii] - y) / (r * cell)); } occ += m / Math.sqrt(1 + m * m); } out[j * W + i] = 255 * Math.max(0, 1 - occ / 16 * 1.25); }
  const t = new THREE.DataTexture(out, W, H, THREE.RedFormat); t.magFilter = t.minFilter = THREE.LinearFilter; t.needsUpdate = true; t.unpackAlignment = 1; return t;
}
function paint(w, h, f) { const c = document.createElement('canvas'); c.width = w; c.height = h; f(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; }

// A big sun-and-water mural for the wall behind the north quarter.
function mural(x, w, h) {
  const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#1d1b4b'); g.addColorStop(.45, '#8c2f6b'); g.addColorStop(.75, '#f0784a'); g.addColorStop(1, '#ffc46b'); x.fillStyle = g; x.fillRect(0, 0, w, h);
  const ring = (cx, cy, r, cs) => cs.forEach((c, i) => { x.beginPath(); x.arc(cx, cy, r * (1 - i / cs.length), 0, 7); x.fillStyle = c; x.fill(); });
  ring(w * .5, h * .74, h * .62, ['#2b1f5c', '#5c2a78', '#a8386f', '#e0574f', '#f58a48', '#ffc062', '#ffe9b0']);
  ring(w * .16, h * .3, h * .2, ['#0f4c5c', '#2a8c8c', '#8fd0b8', '#f3e9c8']); ring(w * .86, h * .26, h * .24, ['#33215e', '#e8a33d', '#f7dc8a', '#33215e', '#e2604c']);
  const wave = (y, a, c, ph, k) => { x.beginPath(); x.moveTo(0, h); for (let i = 0; i <= w; i += 8) x.lineTo(i, y + Math.sin(i / w * 6.283 * k + ph) * a + Math.sin(i / w * 17 + ph * 2) * a * .3); x.lineTo(w, h); x.fillStyle = c; x.fill(); };
  [['#12305e', 0], ['#1b5a78', 1], ['#2f8f8f', 2.2], ['#e9dfc0', 2.35], ['#1a3f66', 3.6], ['#101c3f', 5]].forEach(([c, p], i) => wave(h * (.66 + i * .055), h * .035, c, p, 3 + i * .4));
  // a cat-tailed comet of birds
  for (let i = 0; i < 26; i++) { const t = i / 26, px = w * (.26 + .5 * t), py = h * (.36 - .22 * Math.sin(t * 3)), s = 10 + 16 * (1 - t); x.strokeStyle = '#fff3d6'; x.lineWidth = 4; x.beginPath(); x.moveTo(px - s, py - s * .4); x.quadraticCurveTo(px - s * .3, py - s * .5, px, py); x.quadraticCurveTo(px + s * .3, py - s * .5, px + s, py - s * .4); x.stroke(); }
  for (let i = 0; i < 5200; i++) { x.fillStyle = `rgba(${Math.random() < .5 ? '20,15,30' : '255,240,220'},${.03 + .09 * Math.random()})`; x.fillRect(Math.random() * w, Math.random() * h, 1 + Math.random() * 5, 1 + Math.random() * 3); }
  for (let i = 0; i < 46; i++) { const px = Math.random() * w; const gg = x.createLinearGradient(0, 0, 0, h * (.3 + .6 * Math.random())); gg.addColorStop(0, 'rgba(20,16,24,.22)'); gg.addColorStop(1, 'rgba(20,16,24,0)'); x.fillStyle = gg; x.fillRect(px, 0, 3 + Math.random() * 14, h); }
}

export function buildCity(scene, park) {
  const out = { mats: {}, anim: [] }, S = stone(), M = stone({ rough: .3, metal: .9 }); out.stone = S; out.metal = M;
  U.tAO.value = bakeAO(park);
  const add = (geo, mat, o = {}) => { const m = new THREE.Mesh(geo, mat); m.castShadow = o.cast ?? true; m.receiveShadow = o.recv ?? true; if (o.noMirror) m.userData.noMirror = true; scene.add(m); return m; };
  const b = park.bounds, conc = col(0x96948e), light = col(0xa8a49a), warm = col(0xa88f76), pave = col(0x7b7772), dark = col(0x54524f);
  // ------------------------------------------------------------- ground
  { const g = new Build(), up = [0, 1, 0], strip = (x0, x1, z0, z1, c, w, y = 0) => { const nx = Math.max(1, Math.ceil((x1 - x0) / 12)), nz = Math.max(1, Math.ceil((z1 - z0) / 12)); for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) { const a = x0 + (x1 - x0) * i / nx, bb = x0 + (x1 - x0) * (i + 1) / nx, d = z0 + (z1 - z0) * j / nz, e = z0 + (z1 - z0) * (j + 1) / nz; g.quad([[a, y, d], [bb, y, d], [bb, y, e], [a, y, e]], up, c, w); } };
    strip(b.minX, b.maxX, b.minZ - .6, b.maxZ + .6, conc, [.34, 1, 0]);
    strip(-14.5, b.minX, -34, 44, pave, [.1, .5, 0]); strip(b.maxX, 15, -34, 44, pave, [.1, .5, 0]); strip(b.minX, b.maxX, -34, b.minZ - .6, pave, [.1, .5, 0]); strip(b.minX, b.maxX, b.maxZ + .6, 44, pave, [.1, .5, 0]);
    strip(-120, -14.5, -90, 150, col(0x3f3f42), [.25, 0, 0], -.02); strip(-14.5, 15, 44, 150, col(0x3f3f42), [.25, 0, 0], -.02); strip(-14.5, 15, -90, -34, col(0x3f3f42), [.25, 0, 0], -.02);
    const m = add(g.geo(), S, { cast: false }); m.userData.noMirror = true; }
  // ------------------------------------------------------------- the park, from the physics
  const P = new Build(), K = new Build(), tube = [];
  const bar = (a, bb, r, seg = 12) => { const p0 = V(...a), p1 = V(...bb), g = new THREE.CylinderGeometry(r, r, p0.distanceTo(p1), seg, 1); g.translate(0, p0.distanceTo(p1) / 2, 0); g.applyQuaternion(new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), p1.clone().sub(p0).normalize())); g.translate(p0.x, p0.y, p0.z); return g; };
  const painted = (g, c, w = [0, 0, 0]) => { const n = g.attributes.position.count, cc = new Float32Array(n * 3), ww = new Float32Array(n * 3); for (let i = 0; i < n; i++) { cc[i * 3] = c.r; cc[i * 3 + 1] = c.g; cc[i * 3 + 2] = c.b; ww[i * 3] = w[0]; ww[i * 3 + 1] = w[1]; ww[i * 3 + 2] = w[2]; } g.setAttribute('color', new THREE.BufferAttribute(cc, 3)); g.setAttribute('wear', new THREE.BufferAttribute(ww, 3)); g.deleteAttribute('uv'); return g; };
  for (const l of [park.ledge, ...park.ledges]) {
    const x0 = l.x - l.width / 2, x1 = l.x + l.width / 2, side = l.edge === 'right' ? 1 : -1, ex = side > 0 ? x1 : x0, bev = .02, h = l.height;
    const c = l === park.ledge ? col(0xa39e95) : col(0xa37b66);
    // block with a small gap of shadow under it, a darker waxed band by the grinding edge
    P.box(x0 + .03, x1 - .03, 0, .05, l.start + .03, l.end - .03, dark, [0, 0, 0], 't');
    P.box(x0, x1, .05, h - .001, l.start, l.end, c, [.3, 0, 0], 't');
    const n = Math.round(l.end - l.start), band = ex - side * .2;
    for (let i = 0; i < n; i++) { const z0 = l.start + (l.end - l.start) * i / n, z1 = l.start + (l.end - l.start) * (i + 1) / n; P.quad([[band, h, z0], [ex - side * .045, h, z0], [ex - side * .045, h, z1], [band, h, z1]], [0, 1, 0], c, [[.75, 0, .15], [.95, 0, .95], [.95, 0, .95], [.75, 0, .15]]); P.quad([[side > 0 ? x0 : x1, h, z0], [band, h, z0], [band, h, z1], [side > 0 ? x0 : x1, h, z1]], [0, 1, 0], c, [.75, 0, .05]); }
    // steel angle on the edge
    K.box(Math.min(ex, ex - side * .05), Math.max(ex, ex - side * .05), h - .05, h + .002, l.start - .002, l.end + .002, col(0xaab0b4), [.95, 0, 0]);
    for (let z = l.start + 2; z < l.end - .5; z += 2) P.box(x0 - .001, x1 + .001, .05, h + .0006, z - .006, z + .006, dark, [0, 0, 0]);
  }
  // the bank
  { const r = park.ramp, x0 = r.x - r.width / 2, x1 = r.x + r.width / 2, c = col(0x9a968d), up = [0, 1, 0]; const seg = 6;
    for (let i = 0; i < seg; i++) { const a = i / seg, e = (i + 1) / seg, z = t => r.start + (r.end - r.start) * t, zz = t => r.end + (r.runout - r.end) * t; P.quad([[x0, a * r.height, z(a)], [x1, a * r.height, z(a)], [x1, e * r.height, z(e)], [x0, e * r.height, z(e)]], up, c, [.42, 0, 0]); P.quad([[x0, (1 - a) * r.height, zz(a)], [x1, (1 - a) * r.height, zz(a)], [x1, (1 - e) * r.height, zz(e)], [x0, (1 - e) * r.height, zz(e)]], up, c, [.42, 0, 0]); }
    for (const [x, s] of [[x0, -1], [x1, 1]]) { P.quad([[x, 0, r.start], [x, 0, r.end], [x, r.height, r.end], [x, 0, r.start]], [s, 0, 0], light, [.1, 0, 0], [0, 1, 2, 3].map(() => [s, 0, 0])); P.quad([[x, 0, r.end], [x, 0, r.runout], [x, 0, r.runout], [x, r.height, r.end]], [s, 0, 0], light, [.1, 0, 0], [0, 1, 2, 3].map(() => [s, 0, 0])); }
    tube.push(painted(bar([x0, r.height - .012, r.end], [x1, r.height - .012, r.end], .016), col(0xb0b4b8), [.9, 0, 0])); }
  // the stairs
  { const s = park.stairs, x0 = s.x - s.width / 2, x1 = s.x + s.width / 2, c = warm, step = (s.end - s.lip) / s.steps; P.quad([[x0, 0, s.approach], [x1, 0, s.approach], [x1, s.height, s.start], [x0, s.height, s.start]], [0, 1, 0], c, [.4, 0, 0]);
    for (const [x, d] of [[x0, -1], [x1, 1]]) P.quad([[x, 0, s.approach], [x, 0, s.start], [x, s.height, s.start], [x, 0, s.approach]], [d, 0, 0], c, [.15, 0, 0], [0, 1, 2, 3].map(() => [d, 0, 0]));
    P.box(x0, x1, 0, s.height, s.start, s.lip, c, [.4, 0, 0], 's'); P.box(x0 - .001, x1 + .001, s.height - .06, s.height + .0015, s.lip - .055, s.lip + .001, col(0xd9b13c), [.3, 0, .55]);
    for (let i = 0; i < s.steps - 1; i++) { const z = s.lip + i * step, h = (s.steps - 1 - i) * s.height / s.steps; P.box(x0, x1, 0, h, z, z + step, c, [.3, 0, 0], 's'); P.box(x0 - .001, x1 + .001, h - .03, h + .0015, z + step - .05, z + step + .001, col(0x8d8274), [.2, 0, .4]); } }
  // quarter pipes: the same arc the wheels follow, coping, deck, painted sides
  for (const q of park.quarters) {
    const x0 = q.x - q.width / 2, x1 = q.x + q.width / 2, n = 36, d = q.dir, pt = i => { const a = q.angle * i / n; return { z: q.toe + d * q.radius * Math.sin(a), y: q.radius * (1 - Math.cos(a)), n: [0, Math.cos(a), -d * Math.sin(a)] }; }, c = col(0x9b9a97), e = pt(n), dk = 1.15;
    for (let i = 0; i < n; i++) { const a = pt(i), z = pt(i + 1), w = .55; for (let k = 0; k < 3; k++) { const l = x0 + (x1 - x0) * k / 3, r = x0 + (x1 - x0) * (k + 1) / 3; P.quad([[l, a.y, a.z], [r, a.y, a.z], [r, z.y, z.z], [l, z.y, z.z]], [0, 1, -d], c, [w, 0, i > 5 && i < 28 ? .16 : 0], [a.n, a.n, z.n, z.n]); }
      for (const [x, s] of [[x0, -1], [x1, 1]]) P.quad([[x, 0, a.z], [x, 0, z.z], [x, z.y, z.z], [x, a.y, a.z]], [s, 0, 0], col(d > 0 ? 0x8a5aa0 : 0x3f8c9e), [.2, 0, 0]); }
    for (let k = 1; k < 3; k++) { const x = x0 + (x1 - x0) * k / 3; for (let i = 0; i < n; i++) { const a = pt(i), z = pt(i + 1), o = .0012; P.quad([[x - .004, a.y + a.n[1] * o, a.z + a.n[2] * o], [x + .004, a.y + a.n[1] * o, a.z + a.n[2] * o], [x + .004, z.y + z.n[1] * o, z.z + z.n[2] * o], [x - .004, z.y + z.n[1] * o, z.z + z.n[2] * o]], [0, 1, -d], dark, [0, 0, 0]); } }
    const zb = e.z + d * dk, lo = Math.min(e.z, zb), hi = Math.max(e.z, zb); P.box(x0, x1, 0, e.y, lo, hi, col(d > 0 ? 0x8a5aa0 : 0x3f8c9e), [.2, 0, 0], d > 0 ? 's' : 'n'); P.box(x0 - .02, x1 + .02, e.y - .06, e.y + .002, lo + (d > 0 ? .02 : 0), hi - (d > 0 ? 0 : .02), light, [.3, 0, 0]);
    tube.push(painted(bar([x0 - .03, e.y - .012, e.z], [x1 + .03, e.y - .012, e.z], .031, 18), col(0xc3c7c9), [1, 0, 0]));
    const yr = e.y + 1.02, zr = zb - d * .07; for (let x = x0 + .06; x <= x1; x += (q.width - .12) / 5) tube.push(painted(bar([x, e.y, zr], [x, yr, zr], .02), col(0x2b3036), [.5, 0, 0])); for (const y of [yr, e.y + .55]) tube.push(painted(bar([x0 + .06, y, zr], [x1 - .06, y, zr], .022), col(0x2b3036), [.5, 0, 0]));
  }
  // rails
  for (const r of park.rails) { const y = r.height - .024; tube.push(painted(bar([r.x, y, r.start], [r.x, y, r.end], .024, 18), col(0xd5d9da), [1, 0, 0]));
    for (const z of [r.start, r.end]) { const s = new THREE.SphereGeometry(.024, 12, 8); s.translate(-r.x, y, z); tube.push(painted(s, col(0xd5d9da), [1, 0, 0])); }
    for (const z of C.railPosts(r)) { tube.push(painted(bar([r.x, 0, z], [r.x, y, z], .021), col(0x9fa5a8), [.7, 0, 0])); const f = new THREE.CylinderGeometry(.085, .095, .014, 20); f.translate(-r.x, .007, z); tube.push(painted(f, col(0x777c80), [.6, 0, 0])); for (let a = 0; a < 4; a++) { const o = new THREE.CylinderGeometry(.009, .009, .012, 6); o.translate(-r.x + Math.cos(a * 1.57 + .78) * .062, .02, z + Math.sin(a * 1.57 + .78) * .062); tube.push(painted(o, col(0xb0b4b6), [.8, 0, 0])); } } }
  // the plaza's own low fence
  for (const s of [-1, 1]) { const x = s * 7.88; for (let z = b.minZ; z <= b.maxZ + .1; z += 3) { tube.push(painted(bar([x, 0, z], [x, .66, z], .024), col(0x33383d), [.5, 0, 0])); const f = new THREE.SphereGeometry(.036, 12, 8); f.translate(-x, .68, z); tube.push(painted(f, col(0x33383d), [.6, 0, 0])); } tube.push(painted(bar([x, .62, b.minZ], [x, .62, b.maxZ], .022), col(0x33383d), [.6, 0, 0])); tube.push(painted(bar([x, .34, b.minZ], [x, .34, b.maxZ], .013), col(0x33383d), [.6, 0, 0])); P.box(x - .12 + s * .1, x + .12 + s * .1, 0, .07, b.minZ - .5, b.maxZ + .5, light, [.2, 0, 0]); }
  // planters, benches, the mural wall
  const trees = [];
  for (const s of [-1, 1]) for (let i = 0; i < 7; i++) { const z = -13 + i * 8.3 + (s > 0 ? 2 : 0), x = s * (s > 0 ? 11.4 : 11.2); planter(P, x, z, 1.1, .46); trees.push([x, .45, z, rr(.9, 1.2)]); if (i < 6) bench(P, tube, x - s * .2, z + 4.15, s, bar, painted); }
  for (const x of [-9, -3, 3, 9]) { planter(P, x, -19, 1.2, .5); trees.push([x, .5, -19, rr(1, 1.35)]); }
  for (let i = 0; i < 16; i++) trees.push([rr(-13, 13), 0, rr(-60, -27), rr(1.1, 1.7)]);
  for (const x of [-12.2, 12.4]) { planter(P, x, 40.5, 1.2, .5); trees.push([x, .5, 40.5, 1.25]); }
  P.box(-9.2, 9.2, 0, 4.35, 33.2, 33.75, col(0x8a8178), [.15, 0, 0]); P.box(-9.35, 9.35, 4.35, 4.47, 33.05, 33.9, light, [.2, 0, 0]);
  out.mural = add(new THREE.PlaneGeometry(17.6, 3.9), new THREE.MeshStandardMaterial({ map: paint(2048, 454, mural), roughness: .78 }), { cast: false }); out.mural.position.copy(V(0, 2.25, 33.19)); out.mural.rotation.y = Math.PI;
  add(P.geo(), S); add(K.geo(), M); add(mergeGeometries(tube.map(g => g.index ? g : g)), M);
  // ------------------------------------------------------------- lamps & string lights
  const lamps = [], glowM = out.glow = new THREE.MeshBasicMaterial({ color: 0xffffff }), poles = [];
  for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const z = -8.5 + i * 13.6 + (s > 0 ? 3 : 0), x = s * 9.1; const cu = new THREE.CatmullRomCurve3([V(x, 0, z), V(x, 3, z), V(x, 4.6, z), V(x - s * .25, 5.25, z), V(x - s * .85, 5.45, z)]); poles.push(painted(new THREE.TubeGeometry(cu, 26, .05, 8), col(0x24282c), [.5, 0, 0])); const base = new THREE.CylinderGeometry(.09, .14, .5, 12); base.translate(-x, .25, z); poles.push(painted(base, col(0x24282c), [.4, 0, 0])); const cap = new THREE.SphereGeometry(.24, 18, 8, 0, 7, 0, 1.5); cap.scale(1, .55, 1); cap.translate(-(x - s * .95), 5.36, z); poles.push(painted(cap, col(0x24282c), [.5, 0, 0])); lamps.push([x - s * .95, 5.34, z]); }
  add(mergeGeometries(poles), M);
  const bulbs = []; for (const l of lamps) bulbs.push([...l, 1.5]);
  const wires = []; for (let i = 0; i < 4; i++) { const a = lamps[i], c = lamps[4 + i], d = lamps[4 + Math.max(0, i - 1)]; for (const e of i ? [c, d] : [c]) { const pts = []; for (let k = 0; k <= 22; k++) { const t = k / 22, y = 5.25 + (0) - 1.15 * 4 * t * (1 - t); pts.push(V(a[0] + (e[0] - a[0]) * t, y, a[2] + (e[2] - a[2]) * t)); if (k > 0 && k < 22) bulbs.push([a[0] + (e[0] - a[0]) * t, y - .06, a[2] + (e[2] - a[2]) * t, .42]); } wires.push(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 40, .007, 4)); } }
  out.wires = add(mergeGeometries(wires), new THREE.MeshStandardMaterial({ color: 0x15171a, roughness: .7 }), { cast: false });
  const im = out.bulbs = new THREE.InstancedMesh(new THREE.SphereGeometry(.1, 12, 8), glowM, bulbs.length), mm = new THREE.Matrix4(); bulbs.forEach((p, i) => { mm.makeScale(p[3], p[3] * (p[3] > 1 ? .5 : 1), p[3]); mm.setPosition(V(p[0], p[1], p[2])); im.setMatrixAt(i, mm); }); im.frustumCulled = false; scene.add(im); out.lamps = lamps;
  // ------------------------------------------------------------- trees
  out.trees = forest(scene, trees, add);
  // ------------------------------------------------------------- viaduct and its train, west side
  { const sh = new THREE.Shape(), per = 9, hh = 8.2; sh.moveTo(-per / 2, 0); sh.lineTo(-per / 2 + 1.0, 0); sh.lineTo(-per / 2 + 1.0, 3.6); sh.absarc(0, 3.6, per / 2 - 1.0, Math.PI, 0, true); sh.lineTo(per / 2 - 1.0, 0); sh.lineTo(per / 2, 0); sh.lineTo(per / 2, hh); sh.lineTo(-per / 2, hh); const g = new THREE.ExtrudeGeometry(sh, { depth: 4.6, bevelEnabled: true, bevelSize: .06, bevelThickness: .06, bevelSegments: 2, curveSegments: 20 }); g.rotateY(Math.PI / 2); painted(g, col(0x8c6f5e), [.05, 0, 0]);
    const n = 26, inst = new THREE.InstancedMesh(g, S, n); for (let i = 0; i < n; i++) { mm.makeTranslation(22 - 2.3, 0, -88 + i * per); inst.setMatrixAt(i, mm); } inst.castShadow = inst.receiveShadow = true; inst.frustumCulled = false; scene.add(inst);
    const T = new Build(); for (const x of [-19.55, -24.45]) { T.box(x - .2, x + .2, 8.2, 9.15, -92, 142, col(0x7a665a), [.1, 0, 0]); T.box(x - .32, x + .32, 9.15, 9.28, -92, 142, col(0xa09080), [.2, 0, 0]); T.box(x - .3, x + .3, 7.72, 7.95, -92, 142, col(0xa09080), [.2, 0, 0]); } add(T.geo(), S); }
  out.train = train(scene); 
  // ------------------------------------------------------------- buildings
  const F = new Build(true), brick = [0x7c4636, 0x8a5a44, 0x6a4a44, 0x99785c, 0x5c5a60, 0xa68c70, 0x73503e], tall = [0x7d8794, 0x9a8f86, 0x5f6f80, 0xb09a86, 0x86808e, 0x6b7b7a, 0xa88c80];
  const cham = (x, z, w, d, c) => [[x - w / 2 + c, z - d / 2], [x + w / 2 - c, z - d / 2], [x + w / 2, z - d / 2 + c], [x + w / 2, z + d / 2 - c], [x + w / 2 - c, z + d / 2], [x - w / 2 + c, z + d / 2], [x - w / 2, z + d / 2 - c], [x - w / 2, z - d / 2 + c]];
  const round = (x, z, w, d, n = 28, e = 2.6) => Array.from({ length: n }, (_, i) => { const a = i / n * Math.PI * 2, c = Math.cos(a), s = Math.sin(a); return [x + Math.sign(c) * Math.pow(Math.abs(c), 2 / e) * w / 2, z + Math.sign(s) * Math.pow(Math.abs(s), 2 / e) * d / 2]; });
  const roofbits = (x, z, w, d, y) => { const cc = col(0x4a4644); for (let i = 0; i < 2; i++) F.prism(cham(x + rr(-.25, .25) * w, z + rr(-.25, .25) * d, rr(1.6, 3), rr(1.6, 3), .2), y, y + rr(1, 2.4), cc, 0, rnd()); if (rnd() < .55) { const tx = x + rr(-.3, .3) * w, tz = z + rr(-.3, .3) * d; for (const [a, bb] of [[-.7, -.7], [.7, -.7], [.7, .7], [-.7, .7]]) F.prism(cham(tx + a, tz + bb, .14, .14, .02), y, y + 2.2, cc, 0, 0); F.prism(round(tx, tz, 2.3, 2.3, 18, 2), y + 2.2, y + 4.4, col(0x6b4a34), 0, .3); F.prism(round(tx, tz, 2.5, 2.5, 18, 2), y + 4.4, y + 5.4, col(0x3b3634), 0, .3, .05); } };
  const row = (x, z, w, d, h) => { const c = col(pick(brick), rr(.85, 1.15)), s = rnd(); F.prism(cham(x, z, w - .1, d, .25), 0, h, c, 1, s, 1, true, col(0x3c3a3a)); F.prism(cham(x, z, w + .5, d + .6, .2), h - .55, h + .15, col(0xb5a68f, .9), 0, s); F.prism(cham(x, z, w + .16, d + .3, .2), 3.35, 3.7, col(0xa89a86, .9), 0, s); roofbits(x, z, w, d, h + .15); };
  // north street front, west blocks beyond the viaduct
  for (let x = -40; x < 60;) { const w = rr(8, 14); if (x + w / 2 < 14.6) row(x + w / 2, 56 + rr(-.5, .5), w, 13, rr(12, 23)); x += w; }
  for (let z = -70; z < 130;) { const w = rr(9, 15); row(-37 - rr(0, 1), z + w / 2, 12, w - .1, rr(13, 25)); z += w; }
  for (let i = 0; i < 9; i++) row(rr(-30, 12), rr(-96, -70), rr(10, 15), rr(10, 14), rr(12, 24));
  const tower = (x, z, w, h) => { const c = col(pick(tall), rr(.75, 1.15)), s = rnd(), k = rnd(), cap = col(0x3a3d42); let y = 0;
    if (k < .34) { const t = [1, .8, .58, .4], yy = [0, .5, .74, .9, 1]; for (let i = 0; i < 4; i++) { F.prism(cham(x, z, w * t[i], w * t[i] * .92, w * .08 * t[i]), h * yy[i], h * yy[i + 1], c, 2, s, 1, true, cap); F.prism(cham(x, z, w * t[i] + .6, w * t[i] * .92 + .6, w * .08), h * yy[i + 1] - .9, h * yy[i + 1] + .3, c, 0, s); } F.prism(round(x, z, w * .22, w * .22, 10, 2), h, h * 1.13, cap, 0, s, .5); F.prism(round(x, z, .7, .7, 6, 2), h * 1.13, h * 1.36, cap, 0, s, .1); y = h * 1.36; }
    else if (k < .58) { F.prism(round(x, z, w, w * .9, 30, 2.2), 0, h, c, 2, s, .86, true, cap); F.prism(round(x, z, w * .7, w * .62, 24, 2.2), h, h + 4, c, 0, s, .7); y = h + 4; }
    else if (k < .8) { F.prism(round(x, z, w * 1.25, w * .62, 32, 3.4), 0, h * .86, c, 2, s, 1, true, cap); F.prism(round(x, z, w * .95, w * .46, 32, 3.4), h * .86, h, c, 2, s, 1, true, cap); y = h; }
    else { F.prism(cham(x, z, w, w, w * .26), 0, h * .88, c, 2, s, .92, true, cap); for (let i = 0; i < 6; i++) { const a = i / 6 * 1.45, a2 = (i + 1) / 6 * 1.45; F.prism(round(x, z, w * .86 * Math.cos(a), w * .86 * Math.cos(a), 24, 2), h * .88 + Math.sin(a) * w * .5, h * .88 + Math.sin(a2) * w * .5, col(0x3f6b66), 0, s, Math.cos(a2) / Math.cos(a), i === 5); } y = h * .88 + w * .5; } return y; };
  for (let i = 0; i < 26; i++) tower(-60 - rr(0, 130), rr(-150, 210), rr(17, 30), rr(38, 118)); for (let i = 0; i < 20; i++) tower(rr(-70, 60), rr(84, 250), rr(17, 30), rr(34, 125)); for (let i = 0; i < 13; i++) tower(rr(-90, 40), rr(-280, -120), rr(17, 30), rr(34, 100));
  // the far bank, across the river
  for (let i = 0; i < 62; i++) tower(rr(262, 390), -250 + i * 9 + rr(-5, 5), rr(15, 32), rr(18, 62) * (1 + 1.35 * Math.exp(-Math.pow((i - 40) / 9, 2)) + .7 * Math.exp(-Math.pow((i - 17) / 6, 2))));
  const fm = facade(); out.city = add(F.geo(), fm, { recv: true, cast: false }); out.city.userData.city = true;
  // near blocks cast shade on the street through a simple stand-in: the row itself
  // ------------------------------------------------------------- river, its wall and rail
  { const w = new Build(); w.box(14.6, 15.2, -1.6, .42, -90, 150, light, [.2, 0, 0]); w.box(255, 258, -1.6, 1.4, -330, 380, col(0x6b6660), [0, 0, 0]); w.quad([[258, 1.3, -330], [420, 1.3, -330], [420, 1.3, 380], [258, 1.3, 380]], [0, 1, 0], col(0x3e4a38), [0, 0, 0]); add(w.geo(), S);
    const r = []; for (let z = -60; z < 100; z += 2.4) r.push(painted(bar([14.9, .42, z], [14.9, 1.12, z], .02), col(0x2b3036), [.5, 0, 0])); for (const y of [1.12, .78]) r.push(painted(bar([14.9, y, -60], [14.9, y, 100], .024), col(0x2b3036), [.6, 0, 0])); add(mergeGeometries(r), M); }
  out.river = river(scene); bridge(scene, S, M, bar, painted, add);
  return out;
}

function planter(P, x, z, r, h) { const n = 28, c = new THREE.Color(0x9a948a), ring = (r0, y0, r1, y1, w) => { for (let i = 0; i < n; i++) { const a = i / n * 6.2832, b = (i + 1) / n * 6.2832, k = [Math.cos(a), Math.sin(a), Math.cos(b), Math.sin(b)], up = y0 === y1; const N = up ? null : [[k[0], .1, k[1]], [k[2], .1, k[3]], [k[2], .1, k[3]], [k[0], .1, k[1]]]; P.quad([[x + k[0] * r0, y0, z + k[1] * r0], [x + k[2] * r0, y0, z + k[3] * r0], [x + k[2] * r1, y1, z + k[3] * r1], [x + k[0] * r1, y1, z + k[1] * r1]], up ? [0, 1, 0] : [k[0], .1, k[1]], w ? new THREE.Color(0x2c241c) : c, [.25, 0, 0], N); } }; ring(r * .9, 0, r, h, 0); ring(r, h, r * .86, h, 0); ring(r * .86, h, .02, h - .001, 1); }
function bench(P, tube, x, z, s, bar, painted) { const wood = new THREE.Color(0x7a4a2a); for (let i = 0; i < 5; i++) P.box(x - .22 + i * .1, x - .14 + i * .1, .43, .465, z - .95, z + .95, wood, [.55, 0, 0]); for (let i = 0; i < 3; i++) P.box(x + s * (.27 + i * .03) - .015, x + s * (.27 + i * .03) + .015, .56 + i * .12, .65 + i * .12, z - .95, z + .95, wood, [.55, 0, 0]); for (const d of [-.72, .72]) { const c = new THREE.CatmullRomCurve3([V(x - .24, 0, z + d), V(x - .2, .3, z + d), V(x - .1, .42, z + d), V(x + .15, .42, z + d), V(x + s * .28, .5, z + d), V(x + s * .36, .92, z + d)]); tube.push(painted(new THREE.TubeGeometry(c, 18, .018, 6), new THREE.Color(0x22262a), [.5, 0, 0])); } }

function forest(scene, list, add) {
  // three trees, each grown once: branching tubes, then leaves as many small painted sprays
  const leafTex = (() => { const c = document.createElement('canvas'); c.width = c.height = 256; const x = c.getContext('2d'); x.clearRect(0, 0, 256, 256); for (let i = 0; i < 74; i++) { const a = rnd() * 6.28, r = Math.sqrt(rnd()) * 96, px = 128 + Math.cos(a) * r, py = 128 + Math.sin(a) * r, s = 13 + rnd() * 15, g = 150 + rnd() * 105; x.save(); x.translate(px, py); x.rotate(rnd() * 6.28); x.fillStyle = `rgb(${g},${g},${g})`; x.beginPath(); x.moveTo(0, -s); x.quadraticCurveTo(s * .75, -s * .1, 0, s); x.quadraticCurveTo(-s * .75, -s * .1, 0, -s); x.fill(); x.strokeStyle = 'rgba(90,90,90,.6)'; x.lineWidth = 1; x.beginPath(); x.moveTo(0, -s); x.lineTo(0, s); x.stroke(); x.restore(); } const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t; })();
  const lm = new THREE.MeshStandardMaterial({ map: leafTex, alphaTest: .42, side: THREE.DoubleSide, roughness: .7, vertexColors: true, envMapIntensity: .7 });
  lm.onBeforeCompile = s => { Object.assign(s.uniforms, U); s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nuniform float uTime;varying vec3 vWP;').replace('#include <begin_vertex>', `vec3 transformed=position;vec4 wp0=instanceMatrix*vec4(position,1.);float sw=sin(uTime*1.3+wp0.x*.5+wp0.z*.4)*.035+sin(uTime*3.1+wp0.x*2.+position.y*3.)*.014;transformed+=vec3(sw,sw*.3,sw*.7)*smoothstep(1.,4.,position.y);`).replace('#include <fog_vertex>', '#include <fog_vertex>\nvWP=(modelMatrix*instanceMatrix*vec4(transformed,1.)).xyz;');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP;uniform vec3 uSun,uKey;').replace('#include <emissivemap_fragment>', 'vec3 vd=normalize(vWP-cameraPosition);totalEmissiveRadiance+=diffuseColor.rgb*uKey*pow(max(dot(vd,uSun),0.),3.)*.95*step(.02,uSun.y);'); };
  lm.customProgramCacheKey = () => 'leaf'; const dm = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, map: leafTex, alphaTest: .42 });
  const bark = new THREE.MeshStandardMaterial({ color: 0x5a4a3e, roughness: .95 }), hues = [[0xd98a2a, 0xe8b040, 0xb85a24], [0x7a9440, 0xa8a53c, 0x5f7f3a], [0xc65a34, 0xe08a3c, 0x9e3a2c]], meshes = [];
  for (let k = 0; k < 3; k++) {
    const wood = [], tips = []; const grow = (p, d, len, r, lv) => { const pts = [p.clone()]; let q = p.clone(), dd = d.clone(); for (let i = 0; i < 4; i++) { dd.add(new THREE.Vector3(rr(-.16, .16), rr(-.02, .12), rr(-.16, .16))).normalize(); q = q.clone().addScaledVector(dd, len / 4); pts.push(q); if (lv > 1) tips.push([q.clone(), lv]); } const g = new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 6, 1, lv ? 5 : 9), a = g.attributes.position, n = g.attributes.normal, m = lv ? 6 : 10; for (let i = 0; i < a.count; i++) { const t = Math.floor(i / m) / 6, rad = r * (1 - .55 * t) * (lv ? 1 : 1 + .5 * Math.pow(1 - t, 6)); a.setXYZ(i, a.getX(i) - n.getX(i) * (1 - rad), a.getY(i) - n.getY(i) * (1 - rad), a.getZ(i) - n.getZ(i) * (1 - rad)); } wood.push(g); if (lv < 3) { const c = lv ? 3 : 5; for (let i = 0; i < c; i++) { const at = pts[Math.min(4, 2 + Math.floor(rnd() * 3))], az = i / c * 6.28 + rr(-.5, .5), nd = new THREE.Vector3(Math.cos(az), rr(.55, 1.1), Math.sin(az)).lerp(dd, .35).normalize(); grow(at, nd, len * rr(.55, .75), r * .5, lv + 1); } } };
    grow(new THREE.Vector3(0, 0, 0), new THREE.Vector3(0, 1, 0), 2.5, .11, 0);
    const pos = [], nor = [], uv = [], cl = [], idx = []; const cen = new THREE.Vector3(0, 3.6, 0); let v = 0; const cs = hues[k].map(h => new THREE.Color(h));
    for (const [t] of tips) for (let j = 0; j < 3; j++) { const p = t.clone().add(new THREE.Vector3(rr(-.3, .3), rr(-.2, .35), rr(-.3, .3))), s = rr(.32, .55), q = new THREE.Quaternion().setFromEuler(new THREE.Euler(rr(-1.2, 1.2), rr(0, 6.28), rr(-1, 1))), n = p.clone().sub(cen).normalize().lerp(new THREE.Vector3(0, 1, 0), .3).normalize(), c = cs[Math.floor(rnd() * 3)].clone().multiplyScalar(.55 + .5 * Math.min(1, p.clone().sub(cen).length() / 1.6)); for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { const w = new THREE.Vector3(a * s, b * s, 0).applyQuaternion(q).add(p); pos.push(w.x, w.y, w.z); nor.push(n.x, n.y, n.z); uv.push(a * .5 + .5, b * .5 + .5); cl.push(c.r, c.g, c.b); } idx.push(v, v + 1, v + 2, v, v + 2, v + 3); v += 4; }
    const lg = new THREE.BufferGeometry(); lg.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); lg.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3)); lg.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); lg.setAttribute('color', new THREE.Float32BufferAttribute(cl, 3)); lg.setIndex(idx);
    const mine = list.filter((_, i) => i % 3 === k), wm = new THREE.InstancedMesh(mergeGeometries(wood), bark, mine.length), li = new THREE.InstancedMesh(lg, lm, mine.length), m = new THREE.Matrix4(); mine.forEach((t, i) => { m.compose(V(t[0], t[1], t[2]), new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), rnd() * 6.28), new THREE.Vector3(t[3], t[3] * rr(.95, 1.12), t[3])); wm.setMatrixAt(i, m); li.setMatrixAt(i, m); }); wm.castShadow = li.castShadow = true; wm.receiveShadow = li.receiveShadow = true; li.customDepthMaterial = dm; wm.frustumCulled = li.frustumCulled = false; scene.add(wm, li); meshes.push(li);
  }
  return meshes;
}

function train(scene) {
  // five soft-cornered carriages with lit windows; passes now and then
  const g = new THREE.Group(), sh = new THREE.Shape(), w = 1.42, h = 2.9, r = .5; sh.moveTo(-w + r, 0); sh.lineTo(w - r, 0); sh.quadraticCurveTo(w, 0, w, r); sh.lineTo(w, h - r * 1.4); sh.quadraticCurveTo(w, h, w - r * 1.5, h); sh.lineTo(-w + r * 1.5, h); sh.quadraticCurveTo(-w, h, -w, h - r * 1.4); sh.lineTo(-w, r); sh.quadraticCurveTo(-w, 0, -w + r, 0);
  const geo = new THREE.ExtrudeGeometry(sh, { depth: 15, bevelEnabled: true, bevelSize: .16, bevelThickness: .3, bevelSegments: 4, curveSegments: 8 }), m = new THREE.MeshStandardMaterial({ color: 0xb8bcb4, roughness: .35, metalness: .55 });
  m.onBeforeCompile = s => { Object.assign(s.uniforms, U); s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vP;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvP=position;'); s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vP;uniform float uLit;').replace('#include <color_fragment>', `#include <color_fragment>
    float z=vP.z,f=fract(z/1.5),wn=step(abs(vP.y-1.75),.42)*step(abs(f-.5),.4)*step(1.35,abs(vP.x))*step(.3,z)*step(z,14.7);float dr=step(abs(mod(z,5.)-2.5),.62)*step(.25,vP.y)*step(vP.y,2.35)*step(1.35,abs(vP.x));
    diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.5,.09,.08),step(abs(vP.y-.86),.16));diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.42,.44,.43),dr);diffuseColor.rgb*=1.-.95*wn;`).replace('#include <emissivemap_fragment>', 'totalEmissiveRadiance+=wn*vec3(1.,.78,.46)*(.5+1.7*uLit)*(.75+.25*sin(floor(z/1.5)*3.7));'); };
  for (let i = 0; i < 5; i++) { const c = new THREE.Mesh(geo, m); c.position.z = i * 16.1; c.castShadow = false; g.add(c); } g.position.set(22, 9.0, -300); scene.add(g); return g;
}

function river(scene) {
  const m = new THREE.ShaderMaterial({ uniforms: U, vertexShader: 'varying vec3 vW;void main(){vec4 w=modelMatrix*vec4(position,1.);vW=w.xyz;gl_Position=projectionMatrix*viewMatrix*w;}', fragmentShader: `varying vec3 vW;uniform float uLit;${SKY}
    void main(){vec3 v=normalize(vW-cameraPosition);float d=length(vW-cameraPosition);vec2 p=vW.xz;
      vec2 a=texture2D(tNoise,p*.05+uTime*vec2(.012,.006)).ra,b=texture2D(tNoise,p*.17-uTime*vec2(.016,-.02)).ra,c=texture2D(tNoise,p*.61+uTime*vec2(.03,.05)).ga;
      vec2 n=((a-.5)*.9+(b-.5)*.7+(c-.5)*.35)*mix(.34,.1,smoothstep(20.,240.,d));vec3 N=normalize(vec3(n.x,1.,n.y));
      vec3 r=reflect(v,N);r.y=abs(r.y)+.01;r=normalize(r);float fr=.03+.97*pow(clamp(1.-dot(-v,N),0.,1.),5.);
      vec3 sk=skyBase(r);vec4 cl=clouds(r);sk=mix(sk,cl.rgb,cl.a*.7);
      // the far bank's lights stand on their heads in the water
      float az=atan(r.z,-r.x)*60.,col=texture2D(tNoise,vec2(az*.043,.5)).g,on=smoothstep(.56,.75,col+.16*n.x);float low=smoothstep(.3,.02,r.y);
      vec3 lc=mix(vec3(1.,.62,.28),mix(vec3(.4,.8,1.),vec3(1.,.35,.6),step(.6,texture2D(tNoise,vec2(az*.031,.2)).g)),step(.52,texture2D(tNoise,vec2(az*.017,.8)).g));sk=mix(sk,sk*.45,low*.55);sk+=lc*on*low*uLit*1.5;
      vec3 c0=mix(vec3(.012,.035,.045)+uMid*.06,sk,fr*.95+.04);float g=pow(max(dot(r,uSun),0.),260.);c0+=uKey*g*uDisc*.22;
      gl_FragColor=vec4(c0,1.);}` });
  const o = new THREE.Mesh(new THREE.PlaneGeometry(244, 900), m); o.rotation.x = -Math.PI / 2; o.position.copy(V(136, -1.1, 20)); scene.add(o); return o;
}

function bridge(scene, S, M, bar, painted, add) {
  // a hung bridge over the river, to the south-east
  const parts = [], c = new THREE.Color(0x7c4b44), z = -118, tops = [62, 205], hh = 46; const B = new Build();
  B.box(10, 262, 8.2, 9.6, z - 5, z + 5, new THREE.Color(0x5e5552), [.1, 0, 0]);
  for (const x of tops) for (const s of [-4.4, 4.4]) { B.box(x - 1.4, x + 1.4, -2, hh, z + s - 1.1, z + s + 1.1, c, [.1, 0, 0]); } for (const x of tops) for (const y of [20, 33, hh - 1.5]) B.box(x - 1, x + 1, y, y + 2.2, z - 4.4, z + 4.4, c, [.1, 0, 0]);
  add(B.geo(), S, { cast: false });
  const cable = t => { if (t < 62) return 9.6 + (hh - 9.6) * Math.pow((t - 10) / 52, 1.6); if (t < 205) { const u = (t - 133.5) / 71.5; return 14 + (hh - 14) * u * u; } return 9.6 + (hh - 9.6) * Math.pow((262 - t) / 57, 1.6); };
  for (const s of [-4.4, 4.4]) { const p = []; for (let x = 10; x <= 262; x += 6) { p.push(V(x, cable(x), z + s)); if (x > 14 && x < 258) parts.push(painted(bar([x, 9.6, z + s], [x, cable(x), z + s], .07, 5), new THREE.Color(0x3a3436), [.2, 0, 0])); } parts.push(painted(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(p), 90, .32, 6), c, [.2, 0, 0])); }
  add(mergeGeometries(parts), M, { cast: false });
}
