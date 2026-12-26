// Carves the two stone figures (the sleeping giant, the hand in the clouds) out of blended round shapes and saves
// them as small meshes. Run by hand after changing a figure:  node sights/carve.mjs   (writes sights/*.bin)
// File: Uint32 vertices, Uint32 indices, Float32 scale, then Int16 xyz, Int8 normal + Uint8 shade, then indices.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const HERE = path.dirname(fileURLToPath(import.meta.url));
const add = (a, b, k = 1) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k], sub = (a, b) => add(a, b, -1), dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], len = (a) => Math.hypot(...a), nrm = (a) => { const l = len(a) || 1; return [a[0] / l, a[1] / l, a[2] / l]; }, crs = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
// A shape is a list of parts: [kind, ...]. Bounding balls let the carver skip what is far.
const cone = (a, b, ra, rb, k = 0.06, o = {}) => ({ t: 0, a, b, ra, rb, k, c: mix(a, b, 0.5), R: len(sub(a, b)) / 2 + Math.max(ra, rb), d: sub(b, a), l2: Math.max(1e-9, dot(sub(b, a), sub(b, a))), ...o });
const ell = (c, r, X = [1, 0, 0], Y = [0, 1, 0], k = 0.06, o = {}) => ({ t: 1, c, r, X: nrm(X), Y: nrm(Y), Z: nrm(crs(X, Y)), k, R: Math.max(...r), ...o });
function dist(p, s) {
  const x = p[0] - s.c[0], y = p[1] - s.c[1], z = p[2] - s.c[2];
  if (s.t === 0) { const px = p[0] - s.a[0], py = p[1] - s.a[1], pz = p[2] - s.a[2]; const h = Math.max(0, Math.min(1, (px * s.d[0] + py * s.d[1] + pz * s.d[2]) / s.l2)); return Math.hypot(px - s.d[0] * h, py - s.d[1] * h, pz - s.d[2] * h) - (s.ra + (s.rb - s.ra) * h); }
  const u = (x * s.X[0] + y * s.X[1] + z * s.X[2]) / s.r[0], v = (x * s.Y[0] + y * s.Y[1] + z * s.Y[2]) / s.r[1], w = (x * s.Z[0] + y * s.Z[1] + z * s.Z[2]) / s.r[2], k0 = Math.hypot(u, v, w), k1 = Math.hypot(u / s.r[0], v / s.r[1], w / s.r[2]); return k1 < 1e-9 ? -Math.min(...s.r) : k0 * (k0 - 1) / k1;
}
function field(parts, warp) {
  return (p) => {
    let d = 9; for (const s of parts) { const far = Math.hypot(p[0] - s.c[0], p[1] - s.c[1], p[2] - s.c[2]) - s.R; if (!s.cut && far > d + s.k) continue; if (s.cut && far > 0.1) continue; const e = dist(p, s), k = s.k; if (s.cut) { const h = Math.max(k - Math.abs(-e - d), 0) / k; d = Math.max(d, -e) + h * h * k * 0.25; } else { const h = Math.max(k - Math.abs(e - d), 0) / k; d = Math.min(d, e) - h * h * k * 0.25; } }
    return warp && Math.abs(d) < 0.15 ? d + warp(p) : d;
  };
}
function mesh(f, lo, hi, cell, shadeF) {
  const n = [0, 1, 2].map((i) => Math.ceil((hi[i] - lo[i]) / cell) + 1), [nx, ny, nz] = n, g = new Float32Array(nx * ny * nz), at = (i, j, k) => i + j * nx + k * nx * ny; const P = (i, j, k) => [lo[0] + i * cell, lo[1] + j * cell, lo[2] + k * cell];
  // A coarse look first, so empty space is skipped.
  const B = 6; g.fill(1);
  for (let k = 0; k < nz; k += B) for (let j = 0; j < ny; j += B) for (let i = 0; i < nx; i += B) { const c = f(P(i + B / 2, j + B / 2, k + B / 2)), far = Math.abs(c) > cell * B * 2.6; for (let c2 = k; c2 < Math.min(nz, k + B); c2++) for (let b = j; b < Math.min(ny, j + B); b++) for (let a = i; a < Math.min(nx, i + B); a++) g[at(a, b, c2)] = far ? c : f(P(a, b, c2)); }
  const id = new Int32Array(nx * ny * nz).fill(-1), v = [], ix = [];
  for (let k = 0; k < nz - 1; k++) for (let j = 0; j < ny - 1; j++) for (let i = 0; i < nx - 1; i++) { let m = 0; const c = []; for (let q = 0; q < 8; q++) { const w = g[at(i + (q & 1), j + ((q >> 1) & 1), k + (q >> 2))]; c.push(w); if (w < 0) m++; } if (m === 0 || m === 8) continue; let s = [0, 0, 0], e = 0; for (let a = 0; a < 8; a++) for (const bit of [1, 2, 4]) if (!(a & bit)) { const b = a | bit; if ((c[a] < 0) !== (c[b] < 0)) { const t = c[a] / (c[a] - c[b]); s[0] += (a & 1) + (bit === 1 ? t : 0); s[1] += ((a >> 1) & 1) + (bit === 2 ? t : 0); s[2] += (a >> 2) + (bit === 4 ? t : 0); e++; } } id[at(i, j, k)] = v.length; v.push([lo[0] + (i + s[0] / e) * cell, lo[1] + (j + s[1] / e) * cell, lo[2] + (k + s[2] / e) * cell]); }
  const quad = (a, b, c, d, fl) => { if (a < 0 || b < 0 || c < 0 || d < 0) return; if (fl) ix.push(a, b, c, a, c, d); else ix.push(a, c, b, a, d, c); };
  for (let k = 1; k < nz - 1; k++) for (let j = 1; j < ny - 1; j++) for (let i = 1; i < nx - 1; i++) { const s = g[at(i, j, k)] < 0; if (s !== g[at(i + 1, j, k)] < 0) quad(id[at(i, j - 1, k - 1)], id[at(i, j, k - 1)], id[at(i, j, k)], id[at(i, j - 1, k)], s); if (s !== g[at(i, j + 1, k)] < 0) quad(id[at(i - 1, j, k - 1)], id[at(i - 1, j, k)], id[at(i, j, k)], id[at(i, j, k - 1)], s); if (s !== g[at(i, j, k + 1)] < 0) quad(id[at(i - 1, j - 1, k)], id[at(i, j - 1, k)], id[at(i, j, k)], id[at(i - 1, j, k)], s); }
  const E = cell * 0.8, N = v.map((p) => nrm([f(add(p, [E, 0, 0])) - f(add(p, [-E, 0, 0])), f(add(p, [0, E, 0])) - f(add(p, [0, -E, 0])), f(add(p, [0, 0, E])) - f(add(p, [0, 0, -E]))]));
  const sh = v.map((p, i) => { let o = 0; for (const h of [0.03, 0.08, 0.17, 0.32]) o += Math.max(0, h - shadeF(add(p, N[i], h))) / h; return Math.max(0, 1 - o / 4 * 1.35); });
  return { v, N, sh, ix };
}
function save(name, m) {
  const s = Math.max(...m.v.map((p) => Math.max(...p.map(Math.abs)))), nv = m.v.length, ni = m.ix.length, b = Buffer.alloc(12 + nv * 10 + (nv & 1 ? 2 : 0) + ni * 4); b.writeUInt32LE(nv, 0); b.writeUInt32LE(ni, 4); b.writeFloatLE(s, 8);
  m.v.forEach((p, i) => p.forEach((x, k) => b.writeInt16LE(Math.round(x / s * 32767), 12 + i * 6 + k * 2))); const o = 12 + nv * 6; m.N.forEach((n, i) => { n.forEach((x, k) => b.writeInt8(Math.round(x * 127), o + i * 4 + k)); b.writeUInt8(Math.round(m.sh[i] * 255), o + i * 4 + 3); }); const q = 12 + nv * 10 + (nv & 1 ? 2 : 0); m.ix.forEach((x, i) => b.writeUInt32LE(x, q + i * 4));
  fs.writeFileSync(path.join(HERE, name), b); console.log(name, nv, 'vertices', ni / 3, 'triangles', (b.length / 1e6).toFixed(2), 'MB');
}

// ---------- The sleeping giant, curled right round a moon of radius 1 (at the origin) ----------
const rad = (d) => d * Math.PI / 180, arc = (th, h, z = 0) => { const a = rad(th); return [Math.cos(a) * (1 + h), Math.sin(a) * (1 + h), z]; }, out = (th) => [Math.cos(rad(th)), Math.sin(rad(th)), 0], tan = (th) => [-Math.sin(rad(th)), Math.cos(rad(th)), 0], on = (x, y, z, h) => { const n = nrm([x, y, z]); return n.map((v) => v * (1 + h)); };
// A limb that bends round the moon instead of through it.
function limb(a, b, ra, rb, k) { const o = [], n = 5; for (let i = 0; i < n; i++) o.push(cone(limb.at(a, b, i / n), limb.at(a, b, (i + 1) / n), ra + (rb - ra) * i / n, ra + (rb - ra) * (i + 1) / n, k)); return o; }
limb.at = (a, b, t) => { const p = nrm(mix(a, b, t)), r = len(a) + (len(b) - len(a)) * t; return p.map((v) => v * r); };
function giant() {
  const P = [], zz = [0, 0, 1];
  P.push(ell(arc(-68, 0.27), [0.3, 0.27, 0.36], tan(-68), out(-68), 0.12)); P.push(ell(arc(-42, 0.26), [0.27, 0.22, 0.28], tan(-42), out(-42), 0.16)); P.push(ell(arc(-20, 0.29), [0.27, 0.25, 0.34], tan(-20), out(-20), 0.14)); P.push(ell(arc(-1, 0.32), [0.28, 0.27, 0.41], tan(-1), out(-1), 0.12)); P.push(ell(arc(13, 0.33), [0.17, 0.19, 0.42], tan(13), out(13), 0.12));
  // Put a point on the skin of the body so far, so spine and ribs lie under it rather than beside it.
  const skin = field(P.slice()), snap = (p, deep) => { for (let i = 0; i < 12; i++) { const e = 0.004, d = skin(p) + deep, n = nrm([skin(add(p, [e, 0, 0])) - skin(add(p, [-e, 0, 0])), skin(add(p, [0, e, 0])) - skin(add(p, [0, -e, 0])), skin(add(p, [0, 0, e])) - skin(add(p, [0, 0, -e]))]); p = add(p, n, -d * 0.8); } return p; };
  for (let i = 0; i < 17; i++) { const th = -66 + i * 5.2; P.push(ell(snap(arc(th, 0.6), 0.012), [0.03, 0.036, 0.032], tan(th), out(th), 0.05)); } // the spine
  for (const s of [-1, 1]) { P.push(ell(arc(3, 0.52, s * 0.21), [0.15, 0.055, 0.12], add(tan(3), zz, s * 0.35), out(3), 0.07)); for (let i = 0; i < 7; i++) { const th = -27 + i * 5; let prev = null; for (let k = 0; k < 5; k++) { const a = 0.5 + k * 0.42, q = snap(arc(th - k * 1.6, 0.29 + Math.cos(a) * 0.265, s * Math.sin(a) * (0.36 + i * 0.012)), 0.008); if (prev) P.push(cone(prev, q, 0.021, 0.021, 0.04)); prev = q; } } } // shoulder blades, ribs
  P.push(cone(arc(16, 0.34), arc(33, 0.29, 0.05), 0.15, 0.125, 0.1)); for (const s of [-1, 1]) P.push(cone(arc(16, 0.36, s * 0.3), arc(31, 0.32, 0.05 + s * 0.06), 0.09, 0.07, 0.1));
  // The head lies on its cheek, face turned out to the dark, crown away from the body.
  const hc = arc(47, 0.27, 0.1), up = nrm(add(tan(47), out(47), 0.12)), fw = nrm(add(add(zz.map((v) => v * 0.93), out(47), 0.16), tan(47), -0.2)), rt = nrm(crs(up, fw)), hd = nrm(crs(rt, up)), H = 0.225, h = (x, y, z) => [0, 1, 2].map((i) => hc[i] + (rt[i] * x + up[i] * y + hd[i] * z) * H), hv = (x, y, z) => [0, 1, 2].map((i) => rt[i] * x + up[i] * y + hd[i] * z);
  const he = (c, r, k = 0.03, o = {}) => ell(h(...c), r.map((v) => v * H), rt, up, k, o), hcn = (a, b, ra, rb, k = 0.02, o = {}) => cone(h(...a), h(...b), ra * H, rb * H, k, o);
  P.push(he([0, 0.25, -0.12], [0.84, 0.95, 1.02], 0.06), he([0, -0.42, 0.22], [0.6, 0.66, 0.66], 0.06), hcn([0, -0.98, 0.62], [0, -0.9, 0.66], 0.17, 0.16, 0.05));
  for (const s of [-1, 1]) { P.push(hcn([s * 0.7, -0.35, 0.05], [s * 0.2, -0.95, 0.6], 0.17, 0.13, 0.05), he([s * 0.45, -0.2, 0.62], [0.25, 0.17, 0.2], 0.05)); P.push(he([s * 0.33, 0.12, 0.97], [0.25, 0.15, 0.2], 0.03, { cut: 1 })); P.push(he([s * 0.33, 0.09, 0.75], [0.19, 0.145, 0.15], 0.012), hcn([s * 0.15, 0.03, 0.89], [s * 0.34, -0.03, 0.925], 0.026, 0.032, 0.012), hcn([s * 0.34, -0.03, 0.925], [s * 0.52, 0.045, 0.82], 0.032, 0.022, 0.012)); P.push(hcn([s * 0.1, 0.31, 0.92], [s * 0.6, 0.36, 0.72], 0.075, 0.06, 0.03)); P.push(he([s * 0.83, 0.0, -0.05], [0.07, 0.26, 0.17], 0.02)); }
  P.push(hcn([0, 0.3, 0.9], [0, -0.17, 1.16], 0.075, 0.115, 0.03), hcn([0, -0.2, 1.17], [0, -0.23, 1.02], 0.12, 0.12, 0.03)); for (const s of [-1, 1]) P.push(he([s * 0.12, -0.23, 1.04], [0.085, 0.07, 0.1], 0.02));
  for (const [y, r, z, w] of [[-0.49, 0.05, 0.9, 0.2], [-0.6, 0.062, 0.88, 0.17]]) { P.push(hcn([-w - 0.06, y + 0.05 * (y < -0.55 ? 1 : -0.4), z - 0.12], [0, y, z + 0.03], 0.022, r, 0.015), hcn([0, y, z + 0.03], [w + 0.06, y + 0.05 * (y < -0.55 ? 1 : -0.4), z - 0.12], r, 0.022, 0.015)); }
  // Hair: long carved locks running on round the moon.
  let sd = 5; const rn = () => (sd = (sd * 16807) % 2147483647) / 2147483647;
  for (let i = 0; i < 30; i++) { const a = -1.9 + (i / 29) * 3.8, x = Math.sin(a) * 0.8, z = -Math.abs(Math.cos(a)) * 0.6 + (Math.abs(a) > 1.3 ? 0.25 : -0.1); let p = h(x, 0.55 + 0.45 * Math.cos(a * 0.8), z * 0.9), r = 0.05 + rn() * 0.025; const z0 = p[2], end = 78 + rn() * 34, zt = z0 * 1.6 + (rn() - 0.5) * 0.16 + (i % 5 === 0 ? 0.18 : 0), wob = rn() * 6; const n = 8; for (let k = 1; k <= n; k++) { const u = k / n, th = 60 + (end - 60) * u, q = mix(p, arc(th, 0.2 * (1 - u) + 0.035 + 0.03 * Math.sin(wob + u * 7), z0 + (zt - z0) * u + 0.05 * Math.sin(wob + u * 9)), 0.75 + 0.25 * u), r2 = 0.02 + (r - 0.02) * (1 - u * 0.75); P.push(cone(p, q, r, r2, 0.025)); p = q; r = r2; } }
  // Arms round the moon, hands open on its face.
  for (const s of [-1, 1]) {
    const sh = arc(12, 0.34, s * 0.41), el = on(0.86, -0.34, s * 0.86, 0.17), wr = s > 0 ? on(0.38, 0.12, 1, 0.13) : on(0.1, 0.35, -1, 0.13), hn = nrm(wr), dir0 = sub(wr, el), dir = nrm(sub(dir0, hn.map((v) => v * dot(dir0, hn)))), sd2 = crs(hn, dir);
    P.push(ell(sh, [0.17, 0.16, 0.16], tan(12), out(12), 0.1), ...limb(sh, el, 0.125, 0.095, 0.08), ell(mix(sh, el, 0.45), [0.2, 0.115, 0.115], sub(el, sh), hn, 0.07), ...limb(el, wr, 0.1, 0.062, 0.05), ell(limb.at(el, wr, 0.28), [0.17, 0.1, 0.095], dir0, hn, 0.06)); const pl = add(add(wr, dir, 0.1), hn, -0.02); P.push(ell(pl, [0.115, 0.042, 0.1], dir, hn, 0.04));
    for (let f = 0; f < 4; f++) { let p = add(add(pl, dir, 0.085), sd2, (f - 1.5) * 0.05), r = 0.027; const ln = [0.085, 0.1, 0.095, 0.075][f], sp = (f - 1.5) * 0.12; for (let k = 0; k < 3; k++) { const q0 = add(add(p, dir, ln * (1 - k * 0.15)), sd2, sp * ln), q = nrm(q0).map((v) => v * (1.066 + 0.035 * Math.sin((k + 1) * 1.1) - k * 0.008)); P.push(cone(p, q, r, r * 0.9, 0.014), ell(q, [r * 1.05, r * 1.05, r * 1.05], dir, hn, 0.012)); p = q; r *= 0.9; } }
    { let p = add(add(pl, dir, -0.04), sd2, -s * -0.08), q = nrm(add(add(p, dir, 0.09), sd2, s * 0.07)).map((v) => v * 1.065); P.push(cone(p, q, 0.036, 0.028, 0.03)); const q2 = nrm(add(q, dir, 0.07)).map((v) => v * 1.05); P.push(cone(q, q2, 0.028, 0.022, 0.012)); }
    // Legs, folded on round.
    const hip = arc(-72, 0.25, s * 0.2), kn = arc(-124 - (s > 0 ? 6 : 0), 0.2, s * 0.27), an = arc(-172 - (s > 0 ? 8 : 0), 0.13, s * 0.17), ft = arc(-190 - (s > 0 ? 8 : 0), 0.1, s * 0.15 + 0.03), md = arc(-98, 0.32, s * 0.25), mc = arc(-148, 0.24, s * 0.23);
    P.push(ell(hip, [0.2, 0.19, 0.18], tan(-72), out(-72), 0.1), cone(hip, md, 0.18, 0.155, 0.09), cone(md, kn, 0.155, 0.105, 0.08), ell(kn, [0.115, 0.115, 0.105], tan(-124), out(-124), 0.05), cone(kn, mc, 0.105, 0.108, 0.06), cone(mc, an, 0.1, 0.056, 0.06), ell(an, [0.06, 0.065, 0.06], tan(-172), out(-172), 0.03), cone(an, ft, 0.058, 0.062, 0.04), ell(add(an, out(-168), 0.03), [0.07, 0.05, 0.05], tan(-168), out(-168), 0.04)); for (let k = 0; k < 5; k++) { const b = add(ft, [0, 0, 1], (k - 2) * 0.03), th = -196 - (s > 0 ? 8 : 0) - (k === (s > 0 ? 0 : 4) ? 1.6 : 0); P.push(cone(b, arc(th, 0.055, b[2]), 0.027, 0.02, 0.012)); }
  }
  const wn = (p) => 0.0045 * Math.sin(p[0] * 31 + Math.sin(p[1] * 23) * 2) * Math.sin(p[1] * 29 + Math.sin(p[2] * 27) * 2) * Math.sin(p[2] * 33 + p[0] * 9), f = field(P, wn); save('giant.bin', mesh(f, [-1.7, -1.75, -1.36], [1.85, 1.6, 1.36], +process.env.CELL || 0.0155, (p) => Math.min(f(p), len(p) - 1)));
}

// ---------- The hand: palm towards -z, fingers up, y = 0 at the wrist ----------
function hand() {
  const P = [], rx = (v, a) => [v[0], v[1] * Math.cos(a) - v[2] * Math.sin(a), v[1] * Math.sin(a) + v[2] * Math.cos(a)];
  P.push(ell([0, -1.5, 0.03], [0.5, 1.5, 0.4], undefined, undefined, 0.15), ell([0, -0.1, 0], [0.37, 0.5, 0.26], undefined, undefined, 0.2), ell([0.02, 0.55, 0.0], [0.5, 0.62, 0.2], undefined, undefined, 0.2), ell([0, 1.0, 0.01], [0.56, 0.3, 0.19], undefined, undefined, 0.15)); P.push(ell([0.3, 0.35, -0.13], [0.21, 0.36, 0.19], [1, 0.4, 0], [-0.4, 1, 0], 0.12), ell([-0.36, 0.4, -0.1], [0.15, 0.42, 0.16], undefined, undefined, 0.12), ell([0, 1.02, -0.12], [0.45, 0.13, 0.12], undefined, undefined, 0.08)); for (const x of [-0.14, 0.08]) P.push(cone([x, -1.3, -0.33], [x * 1.1, 0.15, -0.2], 0.045, 0.03, 0.08));
  const F = [[-0.43, 1.08, -0.16, [0.4, 0.27, 0.22], [0.12, 0.32, 0.3], 0.118], [-0.15, 1.2, -0.05, [0.52, 0.36, 0.26], [0.2, 0.55, 0.42], 0.135], [0.15, 1.24, 0.03, [0.57, 0.4, 0.28], [0.02, 0.2, 0.24], 0.142], [0.43, 1.16, 0.13, [0.52, 0.36, 0.26], [-0.12, 0.08, 0.12], 0.135]];
  F.forEach(([x, y, fan, L, C, r], i) => { let p = [x, y, 0], a = 0; const kn = [x, y - 0.04, 0.08]; P.push(ell(kn, [r * 1.05, r * 1.2, r * 0.95], undefined, undefined, 0.08), cone([x * 0.6, 0.1, 0.13], kn, 0.035, 0.05, 0.1)); for (let k = 0; k < 3; k++) { a += C[k]; const d = rx([Math.sin(fan), Math.cos(fan), 0], -a), l = L[k] * (i === 1 && k === 1 ? 0.55 : 1), q = add(p, d, l), r2 = r * 0.88; if (i === 1 && k === 2) break; P.push(cone(p, q, r, r2 * (i === 1 && k === 1 ? 1 : 0.94), 0.03), ell(q, [r2 * 1.03, r2 * 0.95, r2 * 1.03], undefined, undefined, 0.05), ell(add(mix(p, q, 0.5), rx([0, 0, -1], -a), r * 0.2), [r * 0.84, l * 0.46, r * 0.8], nrm([Math.cos(fan), -Math.sin(fan), 0]), d, 0.03)); if (k === 2) P.push(ell(add(mix(p, q, 0.82), rx([0, 0, 1], -a), r * 0.62), [r * 0.6, l * 0.36, r * 0.34], [1, 0, 0], d, 0.012)); p = q; r = r2; } if (i === 1) for (let k = 0; k < 5; k++) P.push(ell(add(p, [Math.sin(k * 2.2) * 0.1, 0.1 + 0.05 * Math.cos(k * 3), Math.cos(k * 1.7) * 0.1 - 0.06]), [0.1, 0.08, 0.1], [1, 0.5 * Math.sin(k), 0.3], [0, 1, 0.4], 0.02, { cut: 1 })); });
  const T = [[0.36, 0.2, -0.08], [0.7, 0.55, -0.24], [0.93, 0.93, -0.32], [1.0, 1.27, -0.3]], Tr = [0.2, 0.17, 0.142, 0.105]; for (let k = 0; k < 3; k++) P.push(cone(T[k], T[k + 1], Tr[k], Tr[k + 1], 0.06), ell(T[k + 1], [Tr[k + 1] * 1.07, Tr[k + 1] * 1.02, Tr[k + 1] * 1.07], undefined, undefined, 0.04));
  P.push(cone([-0.45, 0.86, -0.3], [0.38, 1.0, -0.3], 0.03, 0.03, 0.05, { cut: 1 }), cone([-0.36, 0.52, -0.3], [0.3, 0.8, -0.32], 0.025, 0.025, 0.05, { cut: 1 }), cone([0.02, 0.0, -0.3], [0.3, 0.84, -0.36], 0.03, 0.03, 0.05, { cut: 1 }));
  const wn = (p) => 0.004 * Math.sin(p[0] * 17 + Math.sin(p[1] * 13) * 2) * Math.sin(p[1] * 15 + Math.sin(p[2] * 17) * 2) * Math.sin(p[2] * 19 + p[0] * 7) + 0.0015 * Math.sin(p[1] * 60 + 2 * Math.sin(p[0] * 9)), f = field(P, wn); save('hand.bin', mesh(f, [-0.95, -2.2, -1.5], [1.3, 2.75, 0.6], (+process.env.CELL || 0.0155) * 1.12, f));
}
giant(); hand();
