/* =====================================================================
   PLANET SKATE · WORLD (mechanics)
   Planet layouts, orbits, the ridable height field and rails.
   No colours, materials or meshes live here: art.js reads this data and
   dresses it. Swap the art freely; the parks stay the same.
   ===================================================================== */
(function () {
  'use strict';
  const V3 = THREE.Vector3;
  const D2R = Math.PI / 180;

  // ---------------------------------------------------------------- noise
  function hash3(x, y, z, s) {
    const h = Math.sin(x * 127.1 + y * 311.7 + z * 74.7 + s * 19.19) * 43758.5453123;
    return h - Math.floor(h);
  }
  function vnoise(x, y, z, s) {
    const ix = Math.floor(x), iy = Math.floor(y), iz = Math.floor(z);
    const fx = x - ix, fy = y - iy, fz = z - iz;
    const ux = fx * fx * (3 - 2 * fx), uy = fy * fy * (3 - 2 * fy), uz = fz * fz * (3 - 2 * fz);
    const a = hash3(ix, iy, iz, s), b = hash3(ix + 1, iy, iz, s);
    const c = hash3(ix, iy + 1, iz, s), d = hash3(ix + 1, iy + 1, iz, s);
    const e = hash3(ix, iy, iz + 1, s), f = hash3(ix + 1, iy, iz + 1, s);
    const g = hash3(ix, iy + 1, iz + 1, s), h = hash3(ix + 1, iy + 1, iz + 1, s);
    const x1 = a + (b - a) * ux, x2 = c + (d - c) * ux, x3 = e + (f - e) * ux, x4 = g + (h - g) * ux;
    const y1 = x1 + (x2 - x1) * uy, y2 = x3 + (x4 - x3) * uy;
    return y1 + (y2 - y1) * uz;
  }
  function fbm(x, y, z, s) {
    let v = 0, amp = 0.5, fr = 1.6;
    for (let i = 0; i < 4; i++) {
      v += amp * (vnoise(x * fr, y * fr, z * fr, s) * 2 - 1);
      fr *= 2.03; amp *= 0.5;
    }
    return v;
  }
  function smooth(e0, e1, x) {
    const t = Math.min(1, Math.max(0, (x - e0) / (e1 - e0)));
    return t * t * (3 - 2 * t);
  }

  // lat/lon in degrees → unit direction (planet frame, +Y = north pole)
  function dirLL(lat, lon) {
    const la = lat * D2R, lo = lon * D2R;
    return new V3(Math.cos(la) * Math.cos(lo), Math.sin(la), Math.cos(la) * Math.sin(lo));
  }

  // tangent frame at c, rotated by yaw (deg). t1 = "forward" of a ramp.
  function frameAt(c, yawDeg) {
    const ref = Math.abs(c.y) < 0.95 ? new V3(0, 1, 0) : new V3(1, 0, 0);
    const e = new V3().crossVectors(ref, c).normalize();
    const n = new V3().crossVectors(c, e).normalize();
    const y = (yawDeg || 0) * D2R;
    const t1 = e.clone().multiplyScalar(Math.cos(y)).addScaledVector(n, Math.sin(y));
    const t2 = new V3().crossVectors(c, t1).normalize();
    return { t1, t2 };
  }

  // local metres (lx along t1, ly along t2) around feature centre → direction
  function localToDir(f, R, lx, ly, out) {
    const rho = Math.hypot(lx, ly);
    out = out || new V3();
    if (rho < 1e-6) return out.copy(f.c);
    const a = rho / R, cphi = lx / rho, sphi = ly / rho;
    out.copy(f.c).multiplyScalar(Math.cos(a))
      .addScaledVector(f.t1, cphi * Math.sin(a))
      .addScaledVector(f.t2, sphi * Math.sin(a));
    return out.normalize();
  }

  // ------------------------------------------------------- planet layouts
  // Gameplay only. Art for each id is in theme.js.
  // Feature types: pad, cone, bowl, quarter, kicker, gyre, bank, spine,
  // ringpipe, snake. Rails: {pts:[[lat,lon],...], h} or auto coping rails.
  const PLANETS = [
    {
      id: 'ossuary', name: 'The Ossuary Pool', blurb: 'Small, floaty. Bone-white pools and a kidney bowl.',
      radius: 34, gravity: 13, hillAmp: 0.7, hillFreq: 2.0, seed: 3,
      orbit: { a: 330, w: 0.052, phase: 0.2, inc: 2.5, bob: 6 },
      spawn: { lat: 52, lon: 0, yaw: 90 },
      features: [
        { type: 'pad', at: [90, 0], r: 16 },
        { type: 'bowl', at: [90, 0], r: 11, D: 4.4, coping: true },
        { type: 'bowl', at: [-50, 30], r: 7.5, D: 3.0, coping: true },
        { type: 'bowl', at: [-58, 58], r: 6.0, D: 2.6, coping: true },
        { type: 'quarter', at: [8, 0], yaw: 0, w: 5, L: 4, H: 3.6, deck: 1.6 },
        { type: 'quarter', at: [8, 32], yaw: 180, w: 5, L: 4, H: 3.6, deck: 1.6 },
        { type: 'kicker', at: [20, 120], yaw: 90, w: 2.2, L: 4, H: 1.5 },
        { type: 'kicker', at: [-15, 200], yaw: 270, w: 2.2, L: 4.5, H: 1.8 },
        { type: 'spine', at: [-20, 300], yaw: 0, w: 5, L: 3.2, H: 2.6 },
        { type: 'gyre', at: [10, 160], yaw: 40 },
        { type: 'gyre', at: [-10, 250], yaw: 200 },
        { type: 'gyre', at: [30, 270], yaw: 300 },
        { type: 'gyre', at: [-85, 0], yaw: 0 }
      ],
      rails: [
        { pts: [[30, 60], [30, 100]], h: 0.55 },
        { pts: [[-30, 120], [-25, 160]], h: 0.6 }
      ]
    },
    {
      id: 'vesper', name: 'Vesper Plaza', blurb: 'Gothic plaza. Ledges, rails, banks and a spine.',
      radius: 55, gravity: 15, hillAmp: 0.6, hillFreq: 1.8, seed: 11,
      orbit: { a: 470, w: -0.037, phase: 2.4, inc: -3, bob: 9 },
      spawn: { lat: 10, lon: 0, yaw: 90 },
      features: [
        { type: 'pad', at: [10, 20], r: 40 },
        { type: 'pad', at: [-20, 160], r: 30 },
        { type: 'bowl', at: [90, 0], r: 7, D: 2.4, coping: true },
        { type: 'bank', at: [4, 14], yaw: 0, w: 6, L: 5, H: 1.8, deck: 2.5 },
        { type: 'bank', at: [4, 40], yaw: 180, w: 6, L: 5, H: 1.8, deck: 2.5 },
        { type: 'spine', at: [22, 27], yaw: 90, w: 6, L: 3.5, H: 2.8 },
        { type: 'kicker', at: [-6, 27], yaw: 0, w: 2.5, L: 4.5, H: 1.7 },
        { type: 'quarter', at: [-25, 150], yaw: 90, w: 7, L: 4.5, H: 4.0, deck: 2 },
        { type: 'quarter', at: [-25, 175], yaw: 270, w: 7, L: 4.5, H: 4.0, deck: 2 },
        { type: 'kicker', at: [40, 200], yaw: 0, w: 2.5, L: 5, H: 2.2 },
        { type: 'gyre', at: [0, 90], yaw: 0 },
        { type: 'gyre', at: [0, 270], yaw: 180 },
        { type: 'gyre', at: [-55, 60], yaw: 90 },
        { type: 'gyre', at: [50, 300], yaw: 270 }
      ],
      rails: [
        { pts: [[0, 2], [0, 12]], h: 0.5 },
        { pts: [[14, 6], [14, 18]], h: 0.75 },
        { pts: [[-8, 40], [-8, 56]], h: 0.45 },
        { pts: [[28, 10], [36, 30]], h: 0.6 },
        { pts: [[-20, 130], [-20, 140]], h: 0.6 },
        { pts: [[60, 30], [60, 120]], h: 0.6 }
      ]
    },
    {
      id: 'prism', name: 'The Prism Ring', blurb: 'A halfpipe that wraps the whole equator.',
      radius: 72, gravity: 16, hillAmp: 1.4, hillFreq: 1.7, seed: 23,
      orbit: { a: 640, w: 0.030, phase: 4.1, inc: 3.5, bob: 10 },
      spawn: { lat: 14, lon: 0, yaw: 180 },
      features: [
        { type: 'ringpipe', W: 10.5, flatW: 3.2, D: 4.8, coping: true },
        { type: 'pad', at: [90, 0], r: 16 },
        { type: 'bowl', at: [90, 0], r: 9, D: 3.6, coping: true },
        { type: 'kicker', at: [40, 0], yaw: 270, w: 2.4, L: 5, H: 2 },
        { type: 'kicker', at: [-40, 90], yaw: 90, w: 2.4, L: 5, H: 2 },
        { type: 'quarter', at: [-60, 200], yaw: 0, w: 6, L: 4.5, H: 4.2, deck: 2 },
        { type: 'gyre', at: [30, 120], yaw: 90 },
        { type: 'gyre', at: [-30, 240], yaw: 270 },
        { type: 'gyre', at: [30, 300], yaw: 90 },
        { type: 'gyre', at: [-30, 30], yaw: 270 }
      ],
      rails: [
        { pts: [[60, 180], [45, 180]], h: 0.6 }
      ]
    },
    {
      id: 'cinder', name: 'Cinder Spiral', blurb: 'A volcano with a snake run spiralling down it.',
      radius: 95, gravity: 17, hillAmp: 2.2, hillFreq: 1.5, seed: 41,
      orbit: { a: 860, w: -0.022, phase: 1.1, inc: -2, bob: 12 },
      spawn: { snakeStart: true },
      features: [
        { type: 'cone', at: [90, 0], H: 30, rad: 95 },
        { type: 'pad', at: [90, 0], r: 9 },
        { type: 'snake', fromRho: 4, toRho: 92, turns: 1.6, W: 5.5, flatW: 1.4, D: 2.6, lon0: 0 },
        { type: 'pad', at: [-60, 90], r: 30 },
        { type: 'bowl', at: [-60, 90], r: 10, D: 4, coping: true },
        { type: 'quarter', at: [-20, 200], yaw: 0, w: 7, L: 4.5, H: 4, deck: 2 },
        { type: 'kicker', at: [-15, 260], yaw: 90, w: 2.6, L: 5.5, H: 2.4 },
        { type: 'gyre', at: [-5, 140], yaw: 0 },
        { type: 'gyre', at: [-5, 320], yaw: 180 },
        { type: 'gyre', at: [-45, 20], yaw: 90 },
        { type: 'gyre', at: [-88, 0], yaw: 0 }
      ],
      rails: [
        { pts: [[-35, 190], [-35, 220]], h: 0.6 }
      ]
    },
    {
      id: 'hush', name: 'The Long Hush', blurb: 'Huge. Long hill bombs, kicker lines and a deep basin.',
      radius: 150, gravity: 19, hillAmp: 8.5, hillFreq: 1.25, seed: 57,
      orbit: { a: 1150, w: 0.016, phase: 5.3, inc: 2, bob: 14 },
      spawn: { lat: 86, lon: 0, yaw: -90 },
      features: [
        { type: 'cone', at: [90, 0], H: 34, rad: 170 },
        { type: 'pad', at: [90, 0], r: 12 },
        { type: 'kicker', at: [72, 0], yaw: -90, w: 3, L: 6, H: 2.4 },
        { type: 'kicker', at: [58, 0], yaw: -90, w: 3, L: 7, H: 3.4 },
        { type: 'kicker', at: [44, 0], yaw: -90, w: 3.5, L: 9, H: 4.6 },
        { type: 'quarter', at: [62, 120], yaw: 90, w: 8, L: 5, H: 4.5, deck: 2 },
        { type: 'quarter', at: [62, 240], yaw: -90, w: 8, L: 5, H: 4.5, deck: 2 },
        { type: 'pad', at: [-90, 0], r: 30 },
        { type: 'bowl', at: [-90, 0], r: 17, D: 6.5, coping: true },
        { type: 'gyre', at: [0, 0], yaw: -90 },
        { type: 'gyre', at: [0, 90], yaw: 0 },
        { type: 'gyre', at: [0, 180], yaw: 90 },
        { type: 'gyre', at: [0, 270], yaw: 180 },
        { type: 'gyre', at: [30, 60], yaw: -90 }
      ],
      rails: [
        { pts: [[80, 60], [66, 60]], h: 0.6 },
        { pts: [[64, 60], [50, 60]], h: 0.6 },
        { pts: [[70, 300], [50, 300]], h: 0.7 }
      ]
    }
  ];

  // ------------------------------------------------------ prepare features
  function prepPlanet(P, idx) {
    P.idx = idx;
    P.center = new V3();
    P.vel = new V3();
    P.feats = [];
    P.rails = [];
    const R = P.radius;
    for (const src of P.features) {
      const f = Object.assign({}, src);
      if (f.type === 'gyre') Object.assign(f, { w: 3.2, L: 7.5, H: 3.2, gyre: true, type: 'kicker', exp: 2.2 });
      if (f.at) f.c = dirLL(f.at[0], f.at[1]);
      if (f.c) Object.assign(f, frameAt(f.c, f.yaw || 0));
      // extent (metres) for culling and terrain mask
      let ext = 0;
      if (f.type === 'pad') ext = f.r;
      else if (f.type === 'bowl') ext = f.r + 1.5;
      else if (f.type === 'quarter') ext = Math.hypot(f.L + f.deck + f.H * 1.3 + 1, f.w + 2);
      else if (f.type === 'kicker') ext = Math.hypot(f.L + f.H * 0.8 + 1, f.w + 1.5);
      else if (f.type === 'bank') ext = Math.hypot(f.L + (f.deck || 2) + f.H * 1.3 + 1, f.w + 2);
      else if (f.type === 'spine') ext = Math.hypot(f.L + 1, f.w + 2);
      else if (f.type === 'cone') ext = f.rad;
      f.ext = ext;
      f.cosCull = ext > 0 ? Math.cos(Math.min(Math.PI, (ext + 8) / R)) : -2;
      if (f.type === 'snake') buildSnake(P, f);
      if (f.type === 'ringpipe') f.pole = new V3(0, 1, 0);
      P.feats.push(f);
    }
    // spawn
    if (P.spawn.snakeStart) {
      const sn = P.feats.find(f => f.type === 'snake');
      const a = sn.path[2], b = sn.path[6];
      P.spawnDir = a.clone();
      P.spawnFwd = b.clone().sub(a).addScaledVector(a, -b.clone().sub(a).dot(a)).normalize();
    } else {
      P.spawnDir = dirLL(P.spawn.lat, P.spawn.lon);
      const fr = frameAt(P.spawnDir, P.spawn.yaw);
      P.spawnFwd = fr.t1;
    }
    return P;
  }

  function buildSnake(P, f) {
    const R = P.radius, n = 420;
    const c = new V3(0, 1, 0);
    const fr = frameAt(c, f.lon0 || 0);
    f.c = c; f.t1 = fr.t1; f.t2 = fr.t2;
    f.path = [];
    for (let i = 0; i <= n; i++) {
      const s = i / n;
      const rho = f.fromRho + (f.toRho - f.fromRho) * s;
      const ang = s * f.turns * Math.PI * 2;
      f.path.push(localToDir(f, R, rho * Math.cos(ang), rho * Math.sin(ang), new V3()));
    }
    f.cosCull = -2;
  }

  // ------------------------------------------------------- height field
  // returns surface radius; info (optional) gets mask, kind, gyre flag
  const tmpA = new V3(), tmpB = new V3();
  function evalLocal(f, R, d) {
    const dc = Math.max(-1, Math.min(1, d.dot(f.c)));
    const a = Math.acos(dc);
    const p1 = d.dot(f.t1), p2 = d.dot(f.t2);
    const s = Math.hypot(p1, p2) || 1e-9;
    return [R * a * p1 / s, R * a * p2 / s, R * a];
  }

  // quarter-circle transition 0..1 → 0..D: flat at the bottom, near-vertical
  // (about 74°) at the top, reaching exactly D so there is no step at the lip.
  const TC = 0.975, TC_H = 1 - Math.sqrt(1 - TC * TC), TC_S = TC / Math.sqrt(1 - TC * TC);
  const TC_END = TC_H + (1 - TC) * TC_S;
  function transition(t, D) {
    t = Math.max(0, Math.min(1, t));
    const c = t < TC ? 1 - Math.sqrt(1 - t * t) : TC_H + (t - TC) * TC_S;
    return D * c / TC_END;
  }

  function heightAt(P, d, info) {
    const R = P.radius;
    let macro = 0, mask = 0, dig = 0, raise = 0, kind = '', gyre = false, kindW = 0;
    for (let i = 0; i < P.feats.length; i++) {
      const f = P.feats[i];
      if (f.type === 'ringpipe') {
        const sd = R * Math.asin(Math.max(-1, Math.min(1, d.dot(f.pole))));
        const as = Math.abs(sd);
        mask = Math.max(mask, 1 - smooth(f.W + 2, f.W + 9, as));
        if (as < f.W) {
          const t = (as - f.flatW) / (f.W - f.flatW);
          const h = as < f.flatW ? -f.D : -f.D + transition(Math.max(0, t), f.D);
          if (h < dig) dig = h;
          kind = 'pipe'; kindW = 1;
        }
        continue;
      }
      if (f.type === 'snake') {
        // nearest path point (coarse then fine)
        let best = -2, bi = 0;
        const path = f.path;
        for (let k = 0; k < path.length; k += 6) { const v = d.dot(path[k]); if (v > best) { best = v; bi = k; } }
        if (best < Math.cos((f.W + 30) / R)) continue;
        const lo = Math.max(0, bi - 6), hi = Math.min(path.length - 1, bi + 6);
        for (let k = lo; k <= hi; k++) { const v = d.dot(path[k]); if (v > best) { best = v; bi = k; } }
        // distance to the segment either side
        let dist = R * Math.acos(Math.min(1, best));
        for (const j of [bi - 1, bi + 1]) {
          if (j < 0 || j >= path.length) continue;
          tmpA.subVectors(path[j], path[bi]);
          tmpB.subVectors(d, path[bi]);
          const L2 = tmpA.lengthSq();
          const t = Math.max(0, Math.min(1, tmpB.dot(tmpA) / L2));
          tmpB.addScaledVector(tmpA, -t);
          dist = Math.min(dist, R * tmpB.length());
        }
        // fade the channel in at the summit and out at the bottom
        const prog = bi / (path.length - 1);
        const endFade = smooth(0, 0.02, prog) * (1 - smooth(0.97, 1.0, prog));
        mask = Math.max(mask, (1 - smooth(f.W + 1, f.W + 6, dist)) * endFade);
        if (dist < f.W) {
          const t = (dist - f.flatW) / (f.W - f.flatW);
          let h = dist < f.flatW ? -f.D : -f.D + transition(Math.max(0, t), f.D);
          h *= endFade;
          if (h < dig) dig = h;
          kind = 'snake'; kindW = 1;
        }
        continue;
      }
      if (d.dot(f.c) < f.cosCull) continue;
      const L = evalLocal(f, R, d);
      const lx = L[0], ly = L[1], rho = L[2];
      switch (f.type) {
        case 'pad':
          mask = Math.max(mask, 1 - smooth(f.r, f.r + 10, rho));
          break;
        case 'cone': {
          const t = Math.min(1, rho / f.rad);
          macro += f.H * (1 - t * t * (3 - 2 * t));
          break;
        }
        case 'bowl': {
          mask = Math.max(mask, 1 - smooth(f.r + 1, f.r + 7, rho));
          if (rho < f.r) {
            const flat = f.r * 0.42;
            const h = rho < flat ? -f.D : -f.D + transition((rho - flat) / (f.r - flat), f.D);
            if (h < dig) dig = h;
            kind = 'bowl'; kindW = 1;
          }
          break;
        }
        case 'quarter': case 'bank': {
          const u = lx, v = Math.abs(ly);
          mask = Math.max(mask, 1 - smooth(f.ext * 0.8, f.ext + 6, rho));
          if (v > f.w + 1.6 || u < 0) break;
          const deck = f.deck || 2;
          let h, top;
          if (f.type === 'quarter') {
            top = transition(1, f.H);
            if (u < f.L) h = transition(u / f.L, f.H);
            else if (u < f.L + deck) h = top;
            else h = Math.max(0, top - (u - f.L - deck) * 0.85);
          } else {
            top = f.H;
            if (u < f.L) h = f.H * u / f.L;
            else if (u < f.L + deck) h = top;
            else h = Math.max(0, top - (u - f.L - deck) * 0.7);
          }
          h *= 1 - smooth(f.w, f.w + 1.6, v);
          if (h > raise) { raise = h; if (h > 0.05) { kind = 'ramp'; kindW = 1; } }
          break;
        }
        case 'kicker': {
          const u = lx, v = Math.abs(ly);
          mask = Math.max(mask, 1 - smooth(f.ext * 0.8, f.ext + 6, rho));
          if (v > f.w + 1.0 || u < 0) break;
          let h;
          if (u < f.L) h = f.H * Math.pow(u / f.L, f.exp || 1.7);
          else h = Math.max(0, f.H - (u - f.L) * 1.6);
          h *= 1 - smooth(f.w, f.w + 0.9, v);
          if (h > raise) { raise = h; if (h > 0.05) { kind = 'ramp'; kindW = 1; gyre = !!f.gyre; } }
          break;
        }
        case 'spine': {
          const u = Math.abs(lx), v = Math.abs(ly);
          mask = Math.max(mask, 1 - smooth(f.ext * 0.8, f.ext + 6, rho));
          if (v > f.w + 1.6 || u > f.L) break;
          let h = transition((f.L - u) / f.L, f.H);
          h *= 1 - smooth(f.w, f.w + 1.6, v);
          if (h > raise) { raise = h; if (h > 0.05) { kind = 'ramp'; kindW = 1; } }
          break;
        }
      }
    }
    const noise = mask >= 1 ? 0 : P.hillAmp * fbm(d.x * P.hillFreq + P.seed, d.y * P.hillFreq, d.z * P.hillFreq - P.seed, P.seed);
    const h = macro + noise * (1 - mask) + dig + raise;
    if (info) { info.mask = mask; info.kind = kindW ? kind : (mask > 0.5 ? 'pad' : 'ground'); info.gyre = gyre; info.dig = dig; info.raise = raise; }
    return R + h;
  }

  // surface normal by finite differences. With a travel direction it looks
  // only backwards along the path, so the lip of a ramp never tips the board
  // before it gets there (that is what lets kickers launch you).
  const nA = new V3(), nB = new V3(), nT1 = new V3(), nT2 = new V3(), p0 = new V3(), pa = new V3(), pb = new V3();
  function normalAt(P, d, out, travel) {
    const eps = 0.16 / P.radius;
    out = out || new V3();
    p0.copy(d).multiplyScalar(heightAt(P, d));
    if (travel) {
      nT1.copy(travel).addScaledVector(d, -travel.dot(d));
      if (nT1.lengthSq() < 1e-8) travel = null; else nT1.normalize();
    }
    if (!travel) {
      const ref = Math.abs(d.y) < 0.9 ? nA.set(0, 1, 0) : nA.set(1, 0, 0);
      nT1.crossVectors(ref, d).normalize();
    }
    nT2.crossVectors(d, nT1).normalize();
    // behind (−travel) and to the side
    nB.copy(d).addScaledVector(nT1, -eps).normalize(); pa.copy(nB).multiplyScalar(heightAt(P, nB)).sub(p0);
    nB.copy(d).addScaledVector(nT2, eps).normalize(); pb.copy(nB).multiplyScalar(heightAt(P, nB));
    nB.copy(d).addScaledVector(nT2, -eps).normalize(); pb.sub(nA.copy(nB).multiplyScalar(heightAt(P, nB)));
    out.crossVectors(pb, pa).normalize();
    if (out.dot(d) < 0) out.negate();
    return out;
  }

  // --------------------------------------------------------------- rails
  function railFromDirs(P, dirs, h, closed, kind) {
    const pts = [];
    const step = 1.0;
    const n = dirs.length;
    const segs = closed ? n : n - 1;
    for (let i = 0; i < segs; i++) {
      const a = dirs[i], b = dirs[(i + 1) % n];
      const ang = a.angleTo(b);
      const m = Math.max(1, Math.ceil(ang * P.radius / step));
      for (let k = 0; k < m; k++) {
        const d = a.clone().lerp(b, k / m).normalize();
        pts.push(d);
      }
    }
    if (!closed) pts.push(dirs[n - 1].clone());
    const world = pts.map(d => d.clone().multiplyScalar(heightAt(P, d) + h));
    const r = { pts: world, closed: !!closed, kind: kind || 'rail', h };
    // bounding sphere
    const c = new V3();
    world.forEach(p => c.add(p)); c.divideScalar(world.length);
    let rad = 0; world.forEach(p => { rad = Math.max(rad, p.distanceTo(c)); });
    r.center = c; r.rad = rad;
    r.len = [];
    let acc = 0;
    for (let i = 0; i < world.length - 1 + (closed ? 1 : 0); i++) {
      const L = world[i].distanceTo(world[(i + 1) % world.length]);
      r.len.push(L); acc += L;
    }
    r.total = acc;
    P.rails.push(r);
    return r;
  }

  function buildRails(P) {
    const R = P.radius;
    for (const rd of P.railDefs) {
      railFromDirs(P, rd.pts.map(p => dirLL(p[0], p[1])), rd.h, false, 'rail');
    }
    for (const f of P.feats) {
      if (!f.coping) continue;
      if (f.type === 'bowl') {
        const dirs = [];
        const n = Math.max(24, Math.round(2 * Math.PI * f.r / 1.2));
        for (let i = 0; i < n; i++) {
          const a = i / n * Math.PI * 2;
          dirs.push(localToDir(f, R, Math.cos(a) * (f.r + 0.12), Math.sin(a) * (f.r + 0.12), new V3()));
        }
        railFromDirs(P, dirs, 0.08, true, 'coping');
      } else if (f.type === 'ringpipe') {
        for (const sgn of [1, -1]) {
          const lat = sgn * (f.W + 0.12) / R;
          const dirs = [];
          const n = Math.round(2 * Math.PI * R / 1.5);
          for (let i = 0; i < n; i++) {
            const lo = i / n * Math.PI * 2;
            dirs.push(new V3(Math.cos(lat) * Math.cos(lo), Math.sin(lat), Math.cos(lat) * Math.sin(lo)));
          }
          railFromDirs(P, dirs, 0.08, true, 'coping');
        }
      }
    }
  }

  // --------------------------------------------------------------- orbits
  const ORBIT_SCALE = 1.0;
  function orbitPos(P, t, out) {
    const o = P.orbit;
    const ang = o.phase + o.w * ORBIT_SCALE * t;
    const r = o.a * (1 + 0.018 * Math.cos(2 * ang));
    const x = r * Math.cos(ang), z = r * Math.sin(ang);
    const y0 = o.bob * Math.sin(ang * 2 + P.idx);
    const inc = o.inc * D2R;
    out = out || new V3();
    out.set(x, y0 * Math.cos(inc) - z * Math.sin(inc), y0 * Math.sin(inc) + z * Math.cos(inc));
    return out;
  }

  function gapBetween(A, B, t) {
    const ca = orbitPos(A, t, tmpA), cb = orbitPos(B, t, tmpB);
    return ca.distanceTo(cb) - A.radius - B.radius;
  }

  const LAUNCH_WINDOW = 135; // surface-to-surface metres

  // next time (from t) the gap to B drops under the window; null if > horizon
  function nextWindow(A, B, t, horizon) {
    const step = 0.5;
    if (gapBetween(A, B, t) < LAUNCH_WINDOW) return { open: true, at: t };
    for (let s = step; s < horizon; s += step) {
      if (gapBetween(A, B, t + s) < LAUNCH_WINDOW) return { open: false, at: t + s };
    }
    return null;
  }

  PLANETS.forEach((P, i) => { P.railDefs = P.rails; prepPlanet(P, i); buildRails(P); });

  window.SkateWorld = {
    PLANETS, LAUNCH_WINDOW, BLACK_HOLE_RADIUS: 60,
    heightAt, normalAt, orbitPos, gapBetween, nextWindow, dirLL, frameAt, localToDir, fbm, smooth
  };
})();
