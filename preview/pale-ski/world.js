// The Pale: an endless, foggy glacial mountain range, as pure functions of position.
// No art in here: shapes and rules only. art/*.js decides how everything looks.
//
// Axes: y is up, +z is "down the mountain". Valleys run roughly along +z and repeat every
// VALLEY_SPACING metres in x, so the range is endless in every direction. Every BOTTOM_EVERY
// metres in z the slope flattens into a hollow ("the Turn"), where the world turns over.

import { noise2, fbm, ridged, smoothstep, hash2 } from './noise.js';

export const P = {
  SEED: 1219,
  SLOPE: 0.30,             // average fall-line gradient (about 17 degrees)
  VALLEY_SPACING: 700,
  BOTTOM_EVERY: 2400,      // metres of descent between turns
  HOLLOW_WIDTH: 240,       // length of the flat hollow at each bottom
  SLOT: 80,                // feature slot length along a valley
  START_CLEAR: 160,        // no obstacles in the first metres of the first valley
};

const TAU = Math.PI * 2;

// ---- The bones of the range --------------------------------------------------

// Where the shared meander puts the valley centres at this z.
function meander(z) {
  return 70 * Math.sin(z / 430) + 34 * Math.sin(z / 171 + 1.3);
}

// Valley index, lateral offset from that valley's centre, and the floor half-width.
export function valleyFrame(x, z) {
  const u = x - meander(z);
  const k = Math.round(u / P.VALLEY_SPACING);
  const lRaw = u - k * P.VALLEY_SPACING;
  const own = 38 * Math.sin(z / 260 + k * 2.1);
  const l = lRaw - own;
  const floor = 46 + 22 * noise2(z / 310, k * 7.3, P.SEED + 3);
  return { k, l, floor };
}

// World x of a point at lateral offset l in valley k at this z (inverse of valleyFrame).
export function valleyX(k, l, z) {
  return meander(z) + k * P.VALLEY_SPACING + 38 * Math.sin(z / 260 + k * 2.1) + l;
}

// Integral of the hollow bump, so the slope eases to flat at each bottom and back again.
function hollowB(z) {
  const D = P.BOTTOM_EVERY, W = P.HOLLOW_WIDTH;
  const n = Math.floor(z / D);
  const t = z - n * D;
  let I = 0;
  if (t > D - W) {
    const x = t - (D - W);
    I = 0.5 * x - (W / (4 * Math.PI)) * Math.sin((TAU * x) / W);
  }
  return n * (W / 2) + I;
}

// How "in the hollow" a z is: 0 on the slopes, 1 at the very bottom.
export function hollowness(z) {
  const D = P.BOTTOM_EVERY, W = P.HOLLOW_WIDTH;
  const t = ((z % D) + D) % D;
  if (t < D - W) return 0;
  const x = t - (D - W);
  return 0.5 - 0.5 * Math.cos((TAU * x) / W);
}

// z of the bottom (the Turn) at or after z.
export function nextTurnZ(z) {
  const D = P.BOTTOM_EVERY, W = P.HOLLOW_WIDTH;
  const n = Math.floor((z + W / 2) / D);
  return (n + 1) * D - W / 2;
}

function tilt(z) { return -P.SLOPE * (z - hollowB(z)); }

// Height with no features (kickers, crevasses, tunnels). Used to seat features.
export function baseHeight(x, z) {
  const { l, floor, k } = valleyFrame(x, z);
  const d = Math.max(0, Math.abs(l) - floor);
  // U-shaped glacial valley: gentle near the floor, steep higher up.
  const wall = 250 * Math.pow(smoothstep(0, 310, d), 1.25) + 0.08 * d;
  // Jagged aretes and peaks along the ridgelines.
  const peaks = ridged(x / 230, z / 230, 4, P.SEED) * 170 * smoothstep(20, 230, d);
  // Rollers and small bumps on the floor, fading up the walls.
  const rollers = fbm(x / 46, z / 46, 3, P.SEED + 9) * 2.2 + noise2(x / 11, z / 11, P.SEED + 5) * 0.35;
  // A slow sideways tilt per valley so lines aren't perfectly symmetric.
  const lean = 0.04 * l * noise2(z / 500, k, P.SEED + 11);
  return tilt(z) + wall + peaks + rollers + lean;
}

// ---- Features ----------------------------------------------------------------

const featureCache = new Map();

// Feature types, in hash order. Weights are cumulative thresholds.
const TABLE = [
  [0.17, 'kicker'],
  [0.29, 'crevasse'],
  [0.43, 'tunnel'],
  [0.59, 'seracs'],
  [0.73, 'falls'],     // frozen waterfall with a grindable ice lip
  [0.84, 'frozen'],    // something frozen in the ice
  [1.00, 'none'],
];

const FROZEN_KINDS = ['mammoth', 'longship', 'hand', 'eye', 'serpent', 'bell'];

export function featureAt(k, j) {
  const key = k * 100003 + j;
  let f = featureCache.get(key);
  if (f) return f;
  f = makeFeature(k, j);
  featureCache.set(key, f);
  if (featureCache.size > 4000) {
    // Drop the oldest half; features rebuild deterministically.
    let i = 0;
    for (const kk of featureCache.keys()) { featureCache.delete(kk); if (++i > 2000) break; }
  }
  return f;
}

function makeFeature(k, j) {
  const z0 = j * P.SLOT;
  const r = (n) => hash2(k * 977 + n, j, P.SEED + 101);
  const roll = r(1);
  let type = 'none';
  for (const [t, name] of TABLE) if (roll < t) { type = name; break; }

  // Keep the hollows and the start clear.
  const zMid = z0 + P.SLOT / 2;
  if (hollowness(z0) > 0.02 || hollowness(z0 + P.SLOT) > 0.02 || hollowness(zMid) > 0.02) type = 'none';
  if (k === 0 && z0 < P.START_CLEAR && z0 > -400) type = 'none';

  const floor = 46 + 22 * noise2(zMid / 310, k * 7.3, P.SEED + 3);
  const side = (r(2) * 2 - 1) * Math.max(0, floor - 14);
  const f = { k, j, type, z0, side, id: `${k}:${j}` };

  if (type === 'kicker') {
    f.zk = z0 + 10 + r(3) * 40;
    f.len = 11 + r(4) * 6;
    f.height = 2.2 + r(5) * 2.2;
    f.halfWidth = 5 + r(6) * 3;
  } else if (type === 'crevasse') {
    f.zc = z0 + 30 + r(3) * 20;
    f.width = 5 + r(4) * 3.5;
    f.depth = 34;
    f.skew = (r(5) * 2 - 1) * 0.25;
    f.reach = floor + 40;
    const nb = 1 + (r(6) > 0.45 ? 1 : 0);
    f.bridges = [];
    for (let b = 0; b < nb; b++) f.bridges.push({ l: (r(7 + b) * 2 - 1) * (floor - 12), half: 1.5 + r(9 + b) * 0.8 });
  } else if (type === 'tunnel') {
    f.R = 6.2 + r(3) * 1.6;
    const len = 46 + r(4) * 22;
    const za = z0 + 6, zb = za + len;
    const lat = side * 0.6;
    const xa = valleyX(k, lat, za), xb = valleyX(k, lat, zb);
    const sink = 0.15;
    const ya = baseHeight(xa, za) + f.R - sink;
    const yb = baseHeight(xb, zb) + f.R - sink;
    f.a = [xa, ya, za];
    f.b = [xb, yb, zb];
    f.len = Math.hypot(xb - xa, yb - ya, zb - za);
    f.dir = [(xb - xa) / f.len, (yb - ya) / f.len, (zb - za) / f.len];
    f.shell = 0.55;
  } else if (type === 'seracs') {
    f.shards = [];
    const n = 3 + Math.floor(r(3) * 4);
    const cz = z0 + 20 + r(4) * 40;
    for (let s = 0; s < n; s++) {
      const l = side + (r(10 + s) * 2 - 1) * 9;
      const z = cz + (r(20 + s) * 2 - 1) * 9;
      const x = valleyX(k, l, z);
      const rad = 1.4 + r(30 + s) * 2.6;
      f.shards.push({ x, z, y: baseHeight(x, z) - 1.2, r: rad, h: rad * (2.2 + r(40 + s) * 2.4), seed: (k * 31 + j * 7 + s) | 0 });
    }
  } else if (type === 'falls') {
    const len = 30 + r(3) * 18;
    const za = z0 + 14, zb = za + len;
    const lat = side;
    const xa = valleyX(k, lat, za), xb = valleyX(k, lat, zb);
    let ya = baseHeight(xa, za) + 0.55, yb = baseHeight(xb, zb) + 1.9;
    // Keep the lip clear of the snow along its whole length.
    let lift = 0;
    for (let i = 1; i < 10; i++) {
      const t = i / 10;
      const x = xa + (xb - xa) * t, z = za + (zb - za) * t;
      const need = baseHeight(x, z) + 0.45 - (ya + (yb - ya) * t);
      if (need > lift) lift = need;
    }
    ya += lift; yb += lift;
    f.rail = { a: [xa, ya, za], b: [xb, yb, zb] };
  } else if (type === 'frozen') {
    const z = z0 + 25 + r(3) * 30;
    const x = valleyX(k, side, z);
    const rad = 4 + r(4) * 3;
    f.block = { x, z, y: baseHeight(x, z) - 1, r: rad, h: rad * 1.6, kind: FROZEN_KINDS[Math.floor(r(5) * FROZEN_KINDS.length)], seed: (k * 13 + j) | 0 };
  }
  return f;
}

// Features whose footprint could touch z (slot j and its neighbours) in valley k.
export function featuresNear(k, z) {
  const j = Math.floor(z / P.SLOT);
  return [featureAt(k, j - 1), featureAt(k, j), featureAt(k, j + 1)];
}

// Horizontal distance from (x, z) to a 3D segment's xz projection, and the parameter t.
function segXZ(x, z, a, b) {
  const dx = b[0] - a[0], dz = b[2] - a[2];
  const L2 = dx * dx + dz * dz;
  let t = ((x - a[0]) * dx + (z - a[2]) * dz) / L2;
  const tc = Math.min(1, Math.max(0, t));
  const px = a[0] + dx * tc, pz = a[2] + dz * tc;
  return { d: Math.hypot(x - px, z - pz), t, tc };
}

// Full snow height, with kickers, crevasses and the beds under tunnels.
export function height(x, z) {
  let h = baseHeight(x, z);
  const { k, l } = valleyFrame(x, z);
  for (const f of featuresNear(k, z)) {
    if (f.type === 'kicker') {
      const s = z - f.zk;
      const lat = Math.abs(l - f.side);
      if (s > 0 && s < f.len + 1.4 && lat < f.halfWidth + 2.5) {
        const w = 1 - smoothstep(f.halfWidth, f.halfWidth + 2.5, lat);
        let bump;
        if (s <= f.len) bump = f.height * Math.pow(s / f.len, 2);
        else bump = f.height * (1 - (s - f.len) / 1.4);
        h += bump * w;
      }
    } else if (f.type === 'crevasse') {
      const dz = Math.abs(z - (f.zc + f.skew * (l - f.side)));
      if (dz < f.width / 2 + 0.8 && Math.abs(l) < f.reach) {
        let open = smoothstep(f.width / 2 + 0.6, f.width / 2 - 0.4, dz);
        for (const b of f.bridges) open *= smoothstep(b.half - 0.3, b.half + 0.4, Math.abs(l - b.l));
        open *= 1 - smoothstep(f.reach - 25, f.reach, Math.abs(l));
        h -= f.depth * open;
      }
      // A wind-packed cornice on the uphill lip, so a fast line can jump the gap.
      const zl = z - (f.zc + f.skew * (l - f.side));
      if (zl < -f.width / 2 && zl > -f.width / 2 - 4 && Math.abs(l) < f.reach - 20) {
        const u = (zl + f.width / 2 + 4) / 4; // 0..1 toward the edge
        h += 0.9 * u * u;
      }
    } else if (f.type === 'tunnel') {
      const { d, t } = segXZ(x, z, f.a, f.b);
      if (t > -0.02 && t < 1.02 && d < f.R * 0.95) {
        const ay = f.a[1] + (f.b[1] - f.a[1]) * Math.min(1, Math.max(0, t));
        const floorY = ay - Math.sqrt(Math.max(0, f.R * f.R - d * d)) - 0.9;
        h = Math.min(h, floorY);
      }
    }
  }
  return h;
}

export function normalAt(x, z, out = [0, 1, 0]) {
  const e = 0.45;
  const hx = height(x + e, z) - height(x - e, z);
  const hz = height(x, z + e) - height(x, z - e);
  const nx = -hx, ny = 2 * e, nz = -hz;
  const L = Math.hypot(nx, ny, nz);
  out[0] = nx / L; out[1] = ny / L; out[2] = nz / L;
  return out;
}

// How far below the snow a point is inside an open crevasse (0 if not over one).
export function crevasseUnder(x, z, margin = 0) {
  const { k, l } = valleyFrame(x, z);
  for (const f of featuresNear(k, z)) {
    if (f.type !== 'crevasse') continue;
    const dz = Math.abs(z - (f.zc + f.skew * (l - f.side)));
    if (dz < f.width / 2 + margin && Math.abs(l) < f.reach - 10) {
      let open = 1;
      for (const b of f.bridges) if (Math.abs(l - b.l) < b.half + 0.2) open = 0;
      if (open) return f;
    }
  }
  return null;
}

// ---- Solid things the rider meets: tunnels (inner and outer shell), seracs, frozen blocks, lips

// Tunnels near a point (any valley this point is in).
export function tunnelsNear(x, z) {
  const { k } = valleyFrame(x, z);
  return featuresNear(k, z).filter((f) => f.type === 'tunnel');
}

// Distance to a tunnel's axis and the axial parameter (0..len).
export function tunnelLocal(f, p) {
  const vx = p[0] - f.a[0], vy = p[1] - f.a[1], vz = p[2] - f.a[2];
  const s = vx * f.dir[0] + vy * f.dir[1] + vz * f.dir[2];
  const cx = f.a[0] + f.dir[0] * s, cy = f.a[1] + f.dir[1] * s, cz = f.a[2] + f.dir[2] * s;
  const rx = p[0] - cx, ry = p[1] - cy, rz = p[2] - cz;
  const d = Math.hypot(rx, ry, rz);
  return { s, d, rx, ry, rz, cx, cy, cz };
}

// Seracs and frozen blocks near a point, as vertical cylinders {x, z, y, r, h}.
export function pillarsNear(x, z) {
  const { k } = valleyFrame(x, z);
  const out = [];
  for (const f of featuresNear(k, z)) {
    if (f.type === 'seracs') for (const s of f.shards) out.push(s);
    else if (f.type === 'frozen') out.push(f.block);
  }
  return out;
}

export function railsNear(x, z) {
  const { k } = valleyFrame(x, z);
  const out = [];
  for (const f of featuresNear(k, z)) if (f.type === 'falls') out.push(f.rail);
  return out;
}

// The quarters: the warlock's tower on a spire above the first valley, where the run begins.
export const QUARTERS = (() => {
  const z = -40;
  const x = valleyX(0, -118, z);
  return { x, z, y: baseHeight(x, z) + 36 };
})();

// Crevasse under a point, open or bridged: { f, bridged } or null. For scoring gaps and bridges.
export function crevasseInfo(x, z) {
  const { k, l } = valleyFrame(x, z);
  for (const f of featuresNear(k, z)) {
    if (f.type !== 'crevasse') continue;
    const dz = Math.abs(z - (f.zc + f.skew * (l - f.side)));
    if (dz < f.width / 2 && Math.abs(l) < f.reach - 10) {
      let bridged = false;
      for (const b of f.bridges) if (Math.abs(l - b.l) < b.half + 0.2) bridged = true;
      return { f, bridged };
    }
  }
  return null;
}
