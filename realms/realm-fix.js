/* RealmFix v1: shared collision, camera and render-sanity layer for the Elsewhere realms.
   Works with three.js r128 (global THREE). Pasted inline into each realm's v4 file so each
   realm stays one self-contained HTML file.

   RealmFix.attach(scene, camera, renderer, opts)  once the world is built
   RealmFix.move(pos, vel, dt, radius)             moves pos by vel*dt with sphere-vs-triangle collision
   RealmFix.camera(focus, camPos, radius)          pulls the camera in front of walls between it and the fairy
*/
(function () {
  "use strict";
  const V3 = THREE.Vector3;
  const RF = {
    ready: false, tris: null, owner: null, triCount: 0, grid: new Map(), big: [],
    cell: 2.0, dynamic: [], disabled: new Set(), owners: [], stats: {}, opts: {},
    stamp: null, stampId: 1, lastNormal: new V3(), grounded: false, groundNormal: new V3(0, 1, 0)
  };

  // ---------- helpers ----------
  function key(ix, iy, iz) { return ((ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791)) | 0; }

  function isExcluded(o, ex) {
    for (let p = o; p; p = p.parent) {
      if (ex.has(p)) return true;
      if (p.userData && p.userData.noCollide) return true;
    }
    return false;
  }

  function solidMaterial(m) {
    if (!m) return false;
    if (Array.isArray(m)) return m.some(solidMaterial);
    if (m.visible === false) return false;
    if (m.transparent && (m.opacity < 0.75 || m.depthWrite === false)) return false;
    if (m.blending === THREE.AdditiveBlending) return false;
    if (m.depthWrite === false) return false;
    if (m.wireframe) return false;
    return true;
  }

  function matrixSnapshot(o) {
    const a = Array.from(o.matrixWorld.elements);
    if (o.isInstancedMesh) {
      const arr = o.instanceMatrix.array, n = Math.min(arr.length, 16 * 12);
      for (let i = 0; i < n; i += 7) a.push(arr[i]);
      a.push(o.count);
    }
    return a;
  }
  function sameSnap(a, b) {
    if (!a || !b || a.length !== b.length) return false;
    for (let i = 0; i < a.length; i++) if (Math.abs(a[i] - b[i]) > 1e-4) return false;
    return true;
  }

  // ---------- triangle store ----------
  let cap = 0;
  function ensure(n) {
    if (RF.triCount + n <= cap) return;
    let nc = Math.max(1024, cap * 2);
    while (nc < RF.triCount + n) nc *= 2;
    const t = new Float32Array(nc * 9); if (RF.tris) t.set(RF.tris);
    const o = new Int32Array(nc); if (RF.owner) o.set(RF.owner);
    RF.tris = t; RF.owner = o; cap = nc;
  }

  const _a = new V3(), _b = new V3(), _c = new V3(), _m = new THREE.Matrix4(), _im = new THREE.Matrix4();

  function collectGeometry(geo, matrix, ownerId, out) {
    const pos = geo.attributes && geo.attributes.position;
    if (!pos) return 0;
    const idx = geo.index;
    const n = idx ? idx.count : pos.count;
    const start = geo.drawRange ? geo.drawRange.start : 0;
    const end = Math.min(n, geo.drawRange && isFinite(geo.drawRange.count) ? start + geo.drawRange.count : n);
    const tcount = Math.floor((end - start) / 3);
    ensure(tcount);
    let added = 0;
    for (let i = start; i + 2 < end; i += 3) {
      const i0 = idx ? idx.getX(i) : i, i1 = idx ? idx.getX(i + 1) : i + 1, i2 = idx ? idx.getX(i + 2) : i + 2;
      _a.fromBufferAttribute(pos, i0).applyMatrix4(matrix);
      _b.fromBufferAttribute(pos, i1).applyMatrix4(matrix);
      _c.fromBufferAttribute(pos, i2).applyMatrix4(matrix);
      // skip degenerate
      const abx = _b.x - _a.x, aby = _b.y - _a.y, abz = _b.z - _a.z, acx = _c.x - _a.x, acy = _c.y - _a.y, acz = _c.z - _a.z;
      const cx = aby * acz - abz * acy, cy = abz * acx - abx * acz, cz = abx * acy - aby * acx;
      if (cx * cx + cy * cy + cz * cz < 1e-12) continue;
      const k = RF.triCount * 9, T = RF.tris;
      T[k] = _a.x; T[k + 1] = _a.y; T[k + 2] = _a.z; T[k + 3] = _b.x; T[k + 4] = _b.y; T[k + 5] = _b.z; T[k + 6] = _c.x; T[k + 7] = _c.y; T[k + 8] = _c.z;
      RF.owner[RF.triCount] = ownerId;
      out.push(RF.triCount);
      RF.triCount++; added++;
    }
    return added;
  }

  function insertTri(ti) {
    const T = RF.tris, k = ti * 9, s = 1 / RF.cell;
    const x0 = Math.floor(Math.min(T[k], T[k + 3], T[k + 6]) * s), x1 = Math.floor(Math.max(T[k], T[k + 3], T[k + 6]) * s);
    const y0 = Math.floor(Math.min(T[k + 1], T[k + 4], T[k + 7]) * s), y1 = Math.floor(Math.max(T[k + 1], T[k + 4], T[k + 7]) * s);
    const z0 = Math.floor(Math.min(T[k + 2], T[k + 5], T[k + 8]) * s), z1 = Math.floor(Math.max(T[k + 2], T[k + 5], T[k + 8]) * s);
    const cells = (x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1);
    if (cells > 6000) { RF.big.push(ti); return; }
    for (let x = x0; x <= x1; x++) for (let y = y0; y <= y1; y++) for (let z = z0; z <= z1; z++) {
      const kk = key(x, y, z); let a = RF.grid.get(kk);
      if (!a) { a = []; RF.grid.set(kk, a); }
      a.push(ti);
    }
  }

  // ---------- geometry queries ----------
  const _q = new V3();
  function closestPtTri(px, py, pz, k, out) {
    const T = RF.tris;
    const ax = T[k], ay = T[k + 1], az = T[k + 2], bx = T[k + 3], by = T[k + 4], bz = T[k + 5], cx = T[k + 6], cy = T[k + 7], cz = T[k + 8];
    const abx = bx - ax, aby = by - ay, abz = bz - az, acx = cx - ax, acy = cy - ay, acz = cz - az;
    const apx = px - ax, apy = py - ay, apz = pz - az;
    const d1 = abx * apx + aby * apy + abz * apz, d2 = acx * apx + acy * apy + acz * apz;
    if (d1 <= 0 && d2 <= 0) return out.set(ax, ay, az);
    const bpx = px - bx, bpy = py - by, bpz = pz - bz;
    const d3 = abx * bpx + aby * bpy + abz * bpz, d4 = acx * bpx + acy * bpy + acz * bpz;
    if (d3 >= 0 && d4 <= d3) return out.set(bx, by, bz);
    const vc = d1 * d4 - d3 * d2;
    if (vc <= 0 && d1 >= 0 && d3 <= 0) { const v = d1 / (d1 - d3); return out.set(ax + abx * v, ay + aby * v, az + abz * v); }
    const cpx = px - cx, cpy = py - cy, cpz = pz - cz;
    const d5 = abx * cpx + aby * cpy + abz * cpz, d6 = acx * cpx + acy * cpy + acz * cpz;
    if (d6 >= 0 && d5 <= d6) return out.set(cx, cy, cz);
    const vb = d5 * d2 - d1 * d6;
    if (vb <= 0 && d2 >= 0 && d6 <= 0) { const w = d2 / (d2 - d6); return out.set(ax + acx * w, ay + acy * w, az + acz * w); }
    const va = d3 * d6 - d5 * d4;
    if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) {
      const w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
      return out.set(bx + (cx - bx) * w, by + (cy - by) * w, bz + (cz - bz) * w);
    }
    const denom = 1 / (va + vb + vc), v = vb * denom, w = vc * denom;
    return out.set(ax + abx * v + acx * w, ay + aby * v + acy * w, az + abz * v + acz * w);
  }

  function triNormal(k, out) {
    const T = RF.tris;
    const abx = T[k + 3] - T[k], aby = T[k + 4] - T[k + 1], abz = T[k + 5] - T[k + 2];
    const acx = T[k + 6] - T[k], acy = T[k + 7] - T[k + 1], acz = T[k + 8] - T[k + 2];
    return out.set(aby * acz - abz * acy, abz * acx - abx * acz, abx * acy - aby * acx).normalize();
  }

  // Gather candidate triangles for an AABB, deduped with a stamp.
  const cand = [];
  function gather(x0, y0, z0, x1, y1, z1) {
    cand.length = 0;
    const id = ++RF.stampId; if (RF.stampId > 2e9) { RF.stamp.fill(0); RF.stampId = 1; }
    const s = 1 / RF.cell, st = RF.stamp;
    const ix0 = Math.floor(x0 * s), ix1 = Math.floor(x1 * s), iy0 = Math.floor(y0 * s), iy1 = Math.floor(y1 * s), iz0 = Math.floor(z0 * s), iz1 = Math.floor(z1 * s);
    for (let x = ix0; x <= ix1; x++) for (let y = iy0; y <= iy1; y++) for (let z = iz0; z <= iz1; z++) {
      const a = RF.grid.get(key(x, y, z)); if (!a) continue;
      for (let i = 0; i < a.length; i++) { const t = a[i]; if (st[t] !== id) { st[t] = id; cand.push(t); } }
    }
    for (let i = 0; i < RF.big.length; i++) { const t = RF.big[i]; if (st[t] !== id) { st[t] = id; cand.push(t); } }
    return cand;
  }

  const _n = new V3(), _sum = new V3();
  // Push a sphere out of static triangles. Returns number of contacts; accumulates normal in _sum.
  function resolveStatic(p, r) {
    let contacts = 0;
    const list = gather(p.x - r, p.y - r, p.z - r, p.x + r, p.y + r, p.z + r);
    for (let i = 0; i < list.length; i++) {
      const t = list[i];
      if (RF.disabled.has(RF.owner[t])) continue;
      const k = t * 9;
      closestPtTri(p.x, p.y, p.z, k, _q);
      let dx = p.x - _q.x, dy = p.y - _q.y, dz = p.z - _q.z;
      const d2 = dx * dx + dy * dy + dz * dz;
      if (d2 >= r * r) continue;
      let d = Math.sqrt(d2);
      if (d < 1e-5) { triNormal(k, _n); dx = _n.x; dy = _n.y; dz = _n.z; d = 0; }
      else { dx /= d; dy /= d; dz /= d; }
      const push = r - d;
      p.x += dx * push; p.y += dy * push; p.z += dz * push;
      _sum.x += dx; _sum.y += dy; _sum.z += dz;
      contacts++;
    }
    return contacts;
  }

  // Moving solids (trains, carriages): tris kept in local space, sphere moved into local space.
  const _lp = new V3(), _wn = new V3(), _scl = new V3();
  // each moving solid keeps its own small grid in its local space
  const dcand = [];
  function buildDynGrid(D) {
    const T = RF.tris, cs = D.cell = D.cell || 1.0, s = 1 / cs; D.grid = new Map(); D.bigs = [];
    for (let t = D.start; t < D.end; t++) {
      const k = t * 9;
      const x0 = Math.floor(Math.min(T[k], T[k + 3], T[k + 6]) * s), x1 = Math.floor(Math.max(T[k], T[k + 3], T[k + 6]) * s);
      const y0 = Math.floor(Math.min(T[k + 1], T[k + 4], T[k + 7]) * s), y1 = Math.floor(Math.max(T[k + 1], T[k + 4], T[k + 7]) * s);
      const z0 = Math.floor(Math.min(T[k + 2], T[k + 5], T[k + 8]) * s), z1 = Math.floor(Math.max(T[k + 2], T[k + 5], T[k + 8]) * s);
      if ((x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 4000) { D.bigs.push(t); continue; }
      for (let x = x0; x <= x1; x++) for (let y = y0; y <= y1; y++) for (let z = z0; z <= z1; z++) {
        const kk = key(x, y, z); let a = D.grid.get(kk); if (!a) { a = []; D.grid.set(kk, a); } a.push(t);
      }
    }
  }
  function dynCandidates(D, x0, y0, z0, x1, y1, z1) {
    dcand.length = 0;
    const id = ++RF.stampId, st = RF.stamp, s = 1 / D.cell;
    const ix0 = Math.floor(x0 * s), ix1 = Math.floor(x1 * s), iy0 = Math.floor(y0 * s), iy1 = Math.floor(y1 * s), iz0 = Math.floor(z0 * s), iz1 = Math.floor(z1 * s);
    if ((ix1 - ix0 + 1) * (iy1 - iy0 + 1) * (iz1 - iz0 + 1) > 20000) { for (let t = D.start; t < D.end; t++) dcand.push(t); return dcand; }
    for (let x = ix0; x <= ix1; x++) for (let y = iy0; y <= iy1; y++) for (let z = iz0; z <= iz1; z++) {
      const a = D.grid.get(key(x, y, z)); if (!a) continue;
      for (let i = 0; i < a.length; i++) { const t = a[i]; if (st[t] !== id) { st[t] = id; dcand.push(t); } }
    }
    for (let i = 0; i < D.bigs.length; i++) { const t = D.bigs[i]; if (st[t] !== id) { st[t] = id; dcand.push(t); } }
    return dcand;
  }

  function resolveDynamic(p, r) {
    let contacts = 0;
    for (let di = 0; di < RF.dynamic.length; di++) {
      const D = RF.dynamic[di], o = D.obj;
      if (!o.visible || !o.parent) continue;
      let vis = true; for (let q = o.parent; q; q = q.parent) if (!q.visible) { vis = false; break; }
      if (!vis) continue;
      _im.copy(o.matrixWorld).invert();
      _lp.copy(p).applyMatrix4(_im);
      o.matrixWorld.decompose(_wn, new THREE.Quaternion(), _scl);
      const sc = Math.max(1e-4, Math.min(Math.abs(_scl.x), Math.abs(_scl.y), Math.abs(_scl.z)));
      const lr = r / sc;
      const bs = D.sphere;
      if (_lp.distanceToSquared(bs.center) > (bs.radius + lr) * (bs.radius + lr)) continue;
      let moved = false;
      const list = dynCandidates(D, _lp.x - lr, _lp.y - lr, _lp.z - lr, _lp.x + lr, _lp.y + lr, _lp.z + lr);
      for (let ii = 0; ii < list.length; ii++) {
        const k = list[ii] * 9;
        closestPtTri(_lp.x, _lp.y, _lp.z, k, _q);
        let dx = _lp.x - _q.x, dy = _lp.y - _q.y, dz = _lp.z - _q.z;
        const d2 = dx * dx + dy * dy + dz * dz;
        if (d2 >= lr * lr) continue;
        let d = Math.sqrt(d2);
        if (d < 1e-6) { triNormal(k, _n); dx = _n.x; dy = _n.y; dz = _n.z; d = 0; } else { dx /= d; dy /= d; dz /= d; }
        const push = lr - d;
        _lp.x += dx * push; _lp.y += dy * push; _lp.z += dz * push;
        _wn.set(dx, dy, dz).transformDirection(o.matrixWorld);
        _sum.add(_wn); contacts++; moved = true;
      }
      if (moved) { p.copy(_lp).applyMatrix4(o.matrixWorld); D.touched = true; RF.lastDynamic = D; }
    }
    return contacts;
  }

  function resolve(p, r) {
    let total = 0;
    for (let it = 0; it < 3; it++) {
      const c = resolveStatic(p, r) + resolveDynamic(p, r);
      total += c;
      if (!c) break;
    }
    return total;
  }

  // ---------- public: move ----------
  const _step = new V3(), _prev = new V3(), _probe = new V3();
  RF.move = function (pos, vel, dt, radius) {
    if (!RF.ready) { pos.addScaledVector(vel, dt); return { contacts: 0, grounded: false }; }
    const r = radius || RF.opts.radius || 0.15;
    _sum.set(0, 0, 0);
    RF.lastDynamic = null;
    const dist = vel.length() * dt;
    const steps = Math.max(1, Math.min(48, Math.ceil(dist / (r * 0.45))));
    const h = dt / steps;
    let contacts = 0;
    for (let s = 0; s < steps; s++) {
      _prev.copy(pos);
      pos.x += vel.x * h; pos.y += vel.y * h; pos.z += vel.z * h;
      const c = resolve(pos, r);
      if (c) {
        contacts += c;
        // slide: remove velocity going into the contact normal
        _n.copy(_sum); if (_n.lengthSq() > 1e-9) {
          _n.normalize();
          const vn = vel.dot(_n);
          if (vn < 0) vel.addScaledVector(_n, -vn);
        }
      }
    }
    // a resting test just below the sphere, so slow descents still count as ground
    let grounded = false;
    if (contacts && _sum.lengthSq() > 1e-9) {
      RF.lastNormal.copy(_sum).normalize();
      grounded = RF.lastNormal.y > 0.55;
      if (grounded) RF.groundNormal.copy(RF.lastNormal);
    }
    if (!grounded && vel.y <= 0.5) {
      // probe a little below, so resting on a roof or branch reads as standing, not falling
      _probe.copy(pos); _probe.y -= Math.min(0.08, r * 0.6); _sum.set(0, 0, 0);
      if (resolve(_probe, r) && _sum.y / Math.max(1e-6, _sum.length()) > 0.55) {
        grounded = true; RF.groundNormal.copy(_sum).normalize();
      }
    }
    RF.grounded = grounded;
    return { contacts: contacts, grounded: grounded, onDynamic: RF.lastDynamic ? RF.lastDynamic.obj : null };
  };

  // Is a point free (for spawn checks / probes)?
  RF.overlaps = function (p, r) {
    const q = p.clone(); _sum.set(0, 0, 0);
    return resolve(q, r) > 0;
  };

  // ---------- public: camera ----------
  const _dir = new V3(), _e1 = new V3(), _e2 = new V3(), _h = new V3(), _s = new V3(), _qq = new V3();
  function rayTri(ox, oy, oz, dx, dy, dz, k) {
    const T = RF.tris;
    _e1.set(T[k + 3] - T[k], T[k + 4] - T[k + 1], T[k + 5] - T[k + 2]);
    _e2.set(T[k + 6] - T[k], T[k + 7] - T[k + 1], T[k + 8] - T[k + 2]);
    _h.set(dy * _e2.z - dz * _e2.y, dz * _e2.x - dx * _e2.z, dx * _e2.y - dy * _e2.x);
    const a = _e1.dot(_h);
    if (a > -1e-9 && a < 1e-9) return Infinity;
    const f = 1 / a;
    _s.set(ox - T[k], oy - T[k + 1], oz - T[k + 2]);
    const u = f * _s.dot(_h); if (u < 0 || u > 1) return Infinity;
    _qq.crossVectors(_s, _e1);
    const v = f * (dx * _qq.x + dy * _qq.y + dz * _qq.z); if (v < 0 || u + v > 1) return Infinity;
    const t = f * _e2.dot(_qq);
    return t > 0 ? t : Infinity;
  }
  RF.raycast = function (o, d, maxDist) {
    // d normalised. returns hit distance or Infinity (static geometry only)
    let best = Infinity;
    const ex = o.x + d.x * maxDist, ey = o.y + d.y * maxDist, ez = o.z + d.z * maxDist;
    const list = gather(Math.min(o.x, ex) - 0.05, Math.min(o.y, ey) - 0.05, Math.min(o.z, ez) - 0.05,
      Math.max(o.x, ex) + 0.05, Math.max(o.y, ey) + 0.05, Math.max(o.z, ez) + 0.05);
    for (let i = 0; i < list.length; i++) {
      const t = list[i]; if (RF.disabled.has(RF.owner[t])) continue;
      const h = rayTri(o.x, o.y, o.z, d.x, d.y, d.z, t * 9);
      if (h < best) best = h;
    }
    // dynamic solids
    for (let di = 0; di < RF.dynamic.length; di++) {
      const D = RF.dynamic[di], obj = D.obj; let vis = !!obj.parent; for (let q = obj; q && vis; q = q.parent) if (!q.visible) vis = false; if (!vis) continue;
      _im.copy(obj.matrixWorld).invert();
      const lo = o.clone().applyMatrix4(_im), le = new V3(ex, ey, ez).applyMatrix4(_im);
      const ld = le.clone().sub(lo); const llen = ld.length(); if (llen < 1e-6) continue; ld.divideScalar(llen);
      const cl = dynCandidates(D, Math.min(lo.x, le.x) - 0.05, Math.min(lo.y, le.y) - 0.05, Math.min(lo.z, le.z) - 0.05, Math.max(lo.x, le.x) + 0.05, Math.max(lo.y, le.y) + 0.05, Math.max(lo.z, le.z) + 0.05);
      for (let jj = 0; jj < cl.length; jj++) {
        const h = rayTri(lo.x, lo.y, lo.z, ld.x, ld.y, ld.z, cl[jj] * 9);
        if (h < llen) { const w = h / llen * maxDist; if (w < best) best = w; }
      }
    }
    return best <= maxDist ? best : Infinity;
  };

  // Keep camPos on the fairy's side of any wall, and never inside geometry.
  const _off = [new V3(), new V3(), new V3(), new V3(), new V3()];
  // free distance along a direction, using a small bundle of rays so the near plane cannot peek past edges
  const _cu = new V3(), _cs = new V3(), _cu2 = new V3(), _ns = new V3();
  function clearance(focus, dir, len, r) {
    const up = Math.abs(dir.y) > 0.95 ? _cu.set(1, 0, 0) : _cu.set(0, 1, 0);
    const side = _cs.crossVectors(dir, up).normalize(); const up2 = _cu2.crossVectors(side, dir);
    let best = RF.raycast(focus, dir, len + r);
    const offs = [[side, r], [side, -r], [up2, r], [up2, -r]];
    for (let i = 0; i < offs.length; i++) {
      const o = _off[i].copy(focus).addScaledVector(offs[i][0], offs[i][1]);
      if (RF.raycast(focus, _ns.copy(offs[i][0]).multiplyScalar(Math.sign(offs[i][1])), r) < r) continue; // offset start would be behind a wall
      const h = RF.raycast(o, dir, len + r); if (h < best) best = h;
    }
    return best;
  }
  const _cd = new V3(), _bestDir = new V3(), _yAxis = new V3(0, 1, 0);
  RF.camera = function (focus, camPos, radius) {
    if (!RF.ready) return camPos;
    const r = radius || 0.12, minD = RF.opts.minCamDist || 0.12;
    _dir.copy(camPos).sub(focus);
    const len = _dir.length();
    if (len < 1e-4) return camPos;
    _dir.divideScalar(len);
    let best = clearance(focus, _dir, len, r);
    if (best >= len + r) return camPos;                       // clear view: leave the camera alone
    let free = best - r;
    if (free < Math.max(minD, len * 0.45)) {
      // too tight behind her: swing round (sideways, then up) to the most open nearby angle
      _bestDir.copy(_dir);
      const tries = [0.6, -0.6, 1.2, -1.2, 1.9, -1.9];
      for (let i = 0; i < tries.length && free < len * 0.6; i++) {
        _cd.copy(_dir).applyAxisAngle(_yAxis, tries[i]);
        const h = clearance(focus, _cd, len, r) - r;
        if (h > free + 0.05) { free = h; _bestDir.copy(_cd); }
      }
      for (let lift = 0.5; lift <= 1.2 && free < len * 0.6; lift += 0.35) {
        _cd.copy(_bestDir); _cd.y += lift; _cd.normalize();
        const h = clearance(focus, _cd, len, r) - r;
        if (h > free + 0.05) { free = h; _bestDir.copy(_cd); }
      }
      _dir.copy(_bestDir);
    }
    const d = Math.max(0.03, Math.min(len, free));            // never past the first surface
    camPos.copy(focus).addScaledVector(_dir, d);
    return camPos;
  };

  // ---------- render sanity ----------
  function renderSanity(scene, camera, renderer, opts) {
    const st = RF.stats; st.instancedUnculled = 0; st.transparentFixed = 0; st.shadowFixed = 0; st.dynamicGeoUnculled = 0;
    scene.traverse(function (o) {
      // InstancedMesh frustum-culls with the base geometry's bounds, so instances spread across
      // the world vanish when the original sits off screen. Same for points, lines and trails.
      if (o.isInstancedMesh || o.isPoints || o.isLine) { if (o.frustumCulled) { o.frustumCulled = false; st.instancedUnculled++; } }
      if (o.isMesh && o.geometry && o.geometry.attributes && o.geometry.attributes.position &&
        o.geometry.attributes.position.usage === THREE.DynamicDrawUsage && o.frustumCulled) { o.frustumCulled = false; st.dynamicGeoUnculled++; }
      const mats = o.material ? (Array.isArray(o.material) ? o.material : [o.material]) : [];
      mats.forEach(function (m) {
        if (m.__rfDone) return; m.__rfDone = true;
        // transparent surfaces that still write depth punch holes in whatever is drawn behind them later
        if (m.transparent && m.depthWrite && !(m.alphaTest > 0) && m.opacity < 0.98) { m.depthWrite = false; st.transparentFixed++; }
        // thin cards and leaves seen from behind
        // open, one-sided shapes (cards, cloth, lathe shells, tubes) vanish when seen from behind
        const gt = o.geometry && o.geometry.type || "";
        const open = /Plane|Shape|Circle|Ring|Lathe|Tube/.test(gt) || (/Cylinder/.test(gt) && o.geometry.parameters && o.geometry.parameters.openEnded);
        if (open && m.side === THREE.FrontSide && !m.isShaderMaterial && !(o.isMesh && o.geometry.boundingSphere && o.geometry.boundingSphere.radius > 300)) { m.side = THREE.DoubleSide; st.doubleSided = (st.doubleSided || 0) + 1; }
      });
      if (o.isLight && o.castShadow && o.shadow) {
        if (Math.abs(o.shadow.bias) < 1e-5) { o.shadow.bias = o.isDirectionalLight ? -0.0004 : -0.002; st.shadowFixed++; }
        if (o.shadow.normalBias !== undefined && o.shadow.normalBias === 0) o.shadow.normalBias = o.isDirectionalLight ? 0.03 : 0.02;
      }
      // big transparent atmospherics draw after solids, in a fixed order, so they stop flickering against each other
      if (o.isMesh && mats.length && mats.every(function (m) { return m.transparent; })) {
        if (o.renderOrder === 0) o.renderOrder = (mats[0].blending === THREE.AdditiveBlending) ? 3 : 2;
      }
    });
    if (opts.near && camera.near < opts.near) { camera.near = opts.near; camera.updateProjectionMatrix(); }
    if (opts.far && camera.far > opts.far) { camera.far = opts.far; camera.updateProjectionMatrix(); }
  }

  // ---------- build ----------
  RF.attach = function (scene, camera, renderer, opts) {
    opts = opts || {}; RF.opts = opts; RF.scene = scene; RF.camera3 = camera;
    RF.cell = opts.cell || 2.0;
    renderSanity(scene, camera, renderer, opts);
    scene.updateMatrixWorld(true);
    const ex = new Set(opts.exclude || []); (opts.frames || []).forEach(function (fr) { ex.add(fr.mesh); });
    const dynSet = new Set(opts.dynamic || []);
    const skipNames = opts.skipNames || null;
    const maxInstTris = opts.maxInstancedTris || 120000;
    const minSize = opts.minSize || 0;
    let staticTris = 0, objects = 0, skipped = { material: 0, excluded: 0, tiny: 0, big: 0, budget: 0, named: 0 };
    const pending = [];
    scene.traverse(function (o) {
      if (!o.isMesh || o.isSkinnedMesh) return;
      if (isExcluded(o, ex)) { skipped.excluded++; return; }
      if (skipNames && o.name && skipNames.test(o.name)) { skipped.named++; return; }
      let vis = true; for (let p = o; p; p = p.parent) if (p.visible === false) { vis = false; break; }
      const inDyn = (function () { for (let p = o; p; p = p.parent) if (dynSet.has(p)) return true; return false; })();
      if (!vis && !opts.includeHidden && !inDyn) { skipped.excluded++; return; }
      if (!solidMaterial(o.material)) { skipped.material++; return; }
      const g = o.geometry; if (!g || !g.attributes || !g.attributes.position) return;
      if (!g.boundingSphere) g.computeBoundingSphere();
      if (g.boundingSphere && g.boundingSphere.radius > (opts.maxRadius || 700)) { skipped.big++; return; }
      if (minSize && g.boundingSphere && g.boundingSphere.radius * o.matrixWorld.getMaxScaleOnAxis() < minSize) { skipped.tiny++; return; }
      // things that sway in the wind (grass, kelp) bend on the GPU, so they stay soft; a realm can mark
      // its materials with userData.sway (0 = solid) when one shader is shared by still and swaying things
      const mm = Array.isArray(o.material) ? o.material[0] : o.material;
      if (mm && mm.userData && typeof mm.userData.sway === "number") { if (mm.userData.sway > 0.001) { skipped.material++; return; } }
      else if (mm && mm.onBeforeCompile && mm.onBeforeCompile.toString().indexOf("uWind") >= 0 && !opts.keepWind) { skipped.material++; return; }
      pending.push(o);
    });
    RF.stamp = null;
    pending.forEach(function (o) {
      const id = RF.owners.length; RF.owners.push(o);
      const isDyn = dynSet.has(o) || (function () { for (let p = o; p; p = p.parent) if (dynSet.has(p)) return true; return false; })();
      const out = [];
      if (isDyn) {
        if (o.isInstancedMesh) return; // moving swarms: no collision
        const start = RF.triCount;
        collectGeometry(o.geometry, _m.identity(), id, out);
        const g = o.geometry; if (!g.boundingSphere) g.computeBoundingSphere();
        const D = { obj: o, start: start, end: RF.triCount, sphere: g.boundingSphere.clone() }; buildDynGrid(D); RF.dynamic.push(D);
        objects++;
        return;
      }
      if (o.isInstancedMesh) {
        const pc = o.geometry.index ? o.geometry.index.count / 3 : o.geometry.attributes.position.count / 3;
        if (pc * o.count > maxInstTris) { skipped.budget++; return; }
        for (let i = 0; i < o.count; i++) {
          o.getMatrixAt(i, _im);
          const sx = _im.elements[0] * _im.elements[0] + _im.elements[1] * _im.elements[1] + _im.elements[2] * _im.elements[2];
          if (sx < 1e-10) continue; // hidden instance (scale 0)
          _m.multiplyMatrices(o.matrixWorld, _im);
          collectGeometry(o.geometry, _m, id, out);
        }
      } else collectGeometry(o.geometry, o.matrixWorld, id, out);
      for (let i = 0; i < out.length; i++) insertTri(out[i]);
      staticTris += out.length; objects++;
    });
    (opts.frames || []).forEach(function (fr) {
      const mesh = fr.mesh, frame = fr.frame; if (!mesh || !frame) return;
      frame.updateMatrixWorld(true); mesh.updateMatrixWorld(true);
      const inv = new THREE.Matrix4().copy(frame.matrixWorld).invert(), base = new THREE.Matrix4().multiplyMatrices(inv, mesh.matrixWorld);
      const id = RF.owners.length; RF.owners.push(frame);
      const start = RF.triCount, out = [], mm = new THREE.Matrix4();
      const n = mesh.isInstancedMesh ? mesh.count : 1;
      for (let i = 0; i < n; i++) {
        if (mesh.isInstancedMesh) { mesh.getMatrixAt(i, _im); mm.multiplyMatrices(base, _im); } else mm.copy(base);
        collectGeometry(mesh.geometry, mm, id, out);
      }
      const D = { obj: frame, start: start, end: RF.triCount, sphere: new THREE.Sphere(new V3(), 1e6), cell: fr.cell || 1.0 };
      buildDynGrid(D); RF.dynamic.push(D); objects++;
    });
    RF.stamp = new Uint32Array(Math.max(1, RF.triCount));
    // snapshot matrices: anything that moves within the next second is treated as a moving object
    RF._snap = RF.owners.map(function (o) { return matrixSnapshot(o); });
    RF.ready = true;
    RF.stats.objects = objects; RF.stats.tris = RF.triCount; RF.stats.staticTris = staticTris; RF.stats.skipped = skipped;
    RF.stats.cells = RF.grid.size; RF.stats.big = RF.big.length; RF.stats.dynamic = RF.dynamic.length;
    setTimeout(function () {
      let moving = 0;
      RF.owners.forEach(function (o, i) {
        if (RF.dynamic.some(function (d) { return d.obj === o; })) return;
        if (!sameSnap(RF._snap[i], matrixSnapshot(o))) { RF.disabled.add(i); moving++; if (RF.opts.debug) console.log("RealmFix: moving, no collision:", o.name || o.type); }
      });
      RF.stats.movingDisabled = moving;
    }, 1200);
    return RF.stats;
  };

  window.RealmFix = RF;
})();

/* Diagnosis helper (used by the test harness only, not by the realms): captures the scene the
   page renders so a probe can inspect it. Enabled by setting window.__RF_CAPTURE = true before load. */
(function () {
  if (!window.__RF_CAPTURE) return;
  const R = THREE.WebGLRenderer;
  function Wrapped(params) {
    const r = new R(params);
    const orig = r.render;
    r.render = function (scene, camera) {
      if (camera && camera.isPerspectiveCamera) {
        let n = 0; scene.traverse(function () { n++; });
        if (!window.__rfScene || n > window.__rfSceneN) { window.__rfScene = scene; window.__rfSceneN = n; window.__rfCam = camera; window.__rfRenderer = r; }
      }
      return orig.apply(r, arguments);
    };
    return r;
  }
  Wrapped.prototype = R.prototype;
  try { THREE.WebGLRenderer = Wrapped; } catch (e) { console.warn("RF capture failed", e); }
})();
