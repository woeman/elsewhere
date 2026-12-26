// MECHANICS + GEOMETRY of the Braes: terrain, lochs, coast, roads, scenery, colliders and season rendering.
// Colours come from art.js; nothing here hard-codes a palette.
import * as THREE from 'three';
import { makeNoise, rng, clamp, lerp, smooth } from './noise.js';
import { SEASONS, SNOW_COLOR, ROADS, PROPS } from 'art';

export const SIZE = 3200, HALF = SIZE / 2;
const params = new URLSearchParams(location.search);
export const LOW = params.get('q') === 'low';
export const N = LOW ? 400 : 640; // grid cells per side
export const STEP = SIZE / N;
export const SEA = 0;
const FILM = window.Watch && !window.Watch.ride, RIDE = window.Watch && window.Watch.ride; // two sets of watched drives: watch-run.js, watch-drive.js
const SHOULDER = FILM ? 7.5 : 1.5; // level ground beside the road: wider when filming, so no slope pokes through the tarmac
export const LOCH = { x: -40, z: -150, rx: 380, rz: 115, level: 32, rot: 0.12 };
export const ISLAND = { x: 150, z: -165, r: 42 };

const NZ = makeNoise(11);
const NZ2 = makeNoise(97);

// ---------------------------------------------------------------------------------------------
// Height field
// ---------------------------------------------------------------------------------------------
export function coastZ(x) {
  return 930 + 55 * Math.sin(x / 260 + 1) + 22 * NZ.n2(x / 120, 3.3) + 10 * NZ.n2(x / 40, 8.1);
}

function lochD(x, z) { // normalised ellipse distance, 1 = shore
  const c = Math.cos(LOCH.rot), s = Math.sin(LOCH.rot);
  const dx = x - LOCH.x, dz = z - LOCH.z;
  const u = (dx * c + dz * s) / LOCH.rx, v = (-dx * s + dz * c) / LOCH.rz;
  return Math.sqrt(u * u + v * v + 0.0) + 0.06 * NZ.n2(x / 60, z / 60);
}
export function inLoch(x, z) { return lochD(x, z) < 0.985 && Math.hypot(x - ISLAND.x, z - ISLAND.z) > ISLAND.r; }

const PASS = [[1140, -180], [1010, -450], [800, -560], [650, -720], [470, -860], [300, -770], [120, -870], [-80, -790], [-320, -710], [-560, -570], [-820, -430], [-1000, -170]];
function passDist(x, z) {
  let best = 1e9;
  for (let k = 0; k < PASS.length - 1; k++) {
    const [ax, az] = PASS[k], [bx, bz] = PASS[k + 1];
    const ex = bx - ax, ez = bz - az, L2 = ex * ex + ez * ez;
    const t = clamp(((x - ax) * ex + (z - az) * ez) / L2, 0, 1);
    const d = Math.hypot(x - ax - ex * t, z - az - ez * t);
    if (d < best) best = d;
  }
  return best + NZ.n2(x / 140, z / 140) * 30;
}

function rawHeight(x, z) {
  const roll = NZ.fbm(x / 900, z / 900, 4) * 48 + NZ.fbm(x / 230, z / 230, 3) * 12 + NZ2.fbm(x / 70, z / 70, 2) * 2.2;
  let h = 52 + roll;

  // Highlands to the north, with a glen carved where the pass road threads through
  const m = smooth(120, 950, -z) * (1 - 0.72 * (1 - smooth(40, 230, passDist(x, z))));
  const ridge = NZ2.ridged(x / 720 + 3.1, z / 720 - 1.7, 6);
  h += m * (ridge * 380 + NZ.fbm(x / 300, z / 300, 3) * 50);

  // Rolling moor east, forest hills west
  h += smooth(300, 900, x) * (NZ.fbm(x / 400 + 9, z / 400, 3) * 30 + 12);
  h += smooth(300, 900, -x) * (NZ2.ridged(x / 500, z / 500, 4) * 70);

  // Border mountains keep you in (east, west, north)
  const edge = Math.max(Math.abs(x), -z);
  h += smooth(1180, 1560, edge) * (220 + NZ2.ridged(x / 300, z / 300, 4) * 220);

  // Chalk downs toward the southern sea: gentle, high, then a sheer drop
  const cz = coastZ(x);
  const downs = smooth(420, 820, z);
  h = lerp(h, 58 + NZ.fbm(x / 350, z / 350, 3) * 16 + (cz - z) * 0.015, downs * 0.85);
  if (z > cz - 4) {
    const t = clamp((z - (cz - 4)) / 10, 0, 1);
    h = lerp(h, -16 - NZ.n2(x / 50, z / 50) * 3, t * t * (3 - 2 * t));
  }
  if (z > cz + 6) h = Math.min(h, -14 - (z - cz) * 0.02);

  // The glen and the loch
  const d = lochD(x, z);
  if (d < 2.6) {
    const floor = LOCH.level - 14 * clamp(1 - d, 0, 1) - 1.5;
    const shore = LOCH.level + 3 + (d - 1) * 8;
    const target = d < 1 ? floor : shore;
    h = lerp(target, h, smooth(1.0, 2.6, d));
  }
  // Castle island
  const di = Math.hypot(x - ISLAND.x, z - ISLAND.z);
  if (di < ISLAND.r * 1.6) h = lerp(LOCH.level + 7, h, smooth(ISLAND.r * 0.7, ISLAND.r * 1.6, di));
  return h;
}

// ---------------------------------------------------------------------------------------------
// Roads: control points (mechanics), profiles, flattening and lookups
// ---------------------------------------------------------------------------------------------
const ROAD_DEFS = [
  { id: 'ring', surface: 'tarmac', half: 4.6, closed: true, pts: [
    [250, 330], [560, 370], [880, 300], [1080, 120], [1140, -180], [1010, -450], [800, -560], [650, -720],
    [470, -860], [300, -770], [120, -870], [-80, -790], [-320, -710], [-560, -570], [-820, -430], [-1000, -170],
    [-1060, 150], [-950, 430], [-720, 640], [-450, 832], [-160, 892], [150, 925], [450, 893], [690, 845],
    [640, 560], [430, 470]] },
  { id: 'glen', surface: 'tarmac', half: 4.0, closed: false, joinStart: 'ring', joinEnd: 'ring', pts: [
    [250, 330], [300, 140], [230, -5], [60, 0], [-160, 10], [-380, -40], [-520, -170], [-620, -360], [-820, -430]] },
  { id: 'stage', surface: 'gravel', half: 3.4, closed: false, joinStart: 'ring', joinEnd: 'ring', pts: [
    [-1000, -170], [-860, -90], [-760, 60], [-860, 200], [-760, 330], [-900, 380], [-1150, 330], [-1230, 120],
    [-1180, -40], [-1060, 150]] },
  { id: 'moor', surface: 'gravel', half: 3.2, closed: false, joinStart: 'ring', joinEnd: 'ring', pts: [
    [880, 300], [760, 160], [820, -40], [960, -120], [1140, -180]] },
];

const ROAD_STEP = 2;
const GRADE = 0.13;

function splinePoints(def) {
  const v = def.pts.map(p => new THREE.Vector3(p[0], 0, p[1]));
  const curve = new THREE.CatmullRomCurve3(v, def.closed, 'centripetal', 0.5);
  const len = curve.getLength();
  const n = Math.max(8, Math.round(len / ROAD_STEP));
  const pts = curve.getSpacedPoints(n);
  if (def.closed) pts.pop();
  return { pts, len };
}

export const roads = [];
const roadHash = new Map();
const RCELL = 24;
const hkey = (cx, cz) => (cx + 4096) * 8192 + (cz + 4096);

function buildRoads() {
  for (const def of ROAD_DEFS) {
    const { pts, len } = splinePoints(def);
    const n = pts.length;
    const xs = new Float32Array(n), zs = new Float32Array(n), ys = new Float32Array(n);
    for (let i = 0; i < n; i++) { xs[i] = pts[i].x; zs[i] = pts[i].z; ys[i] = rawHeight(xs[i], zs[i]); }
    // keep clear of water
    for (let i = 0; i < n; i++) {
      if (lochD(xs[i], zs[i]) < 1.5) ys[i] = Math.max(ys[i], LOCH.level + 2.5);
      ys[i] = Math.max(ys[i], 6);
    }
    // smooth (several box passes ~ gaussian)
    const W = 14;
    for (let pass = 0; pass < 3; pass++) {
      const src = ys.slice();
      for (let i = 0; i < n; i++) {
        let s = 0, c = 0;
        for (let k = -W; k <= W; k++) {
          let j = i + k;
          if (def.closed) j = (j + n) % n; else if (j < 0 || j >= n) continue;
          s += src[j]; c++;
        }
        ys[i] = s / c;
      }
    }
    // grade limit both ways (twice round for loops)
    const g = GRADE * ROAD_STEP;
    for (let rep = 0; rep < (def.closed ? 2 : 1); rep++) {
      for (let i = 1; i < n + (def.closed ? n : 0); i++) {
        const a = (i - 1) % n, b = i % n; ys[b] = clamp(ys[b], ys[a] - g, ys[a] + g);
      }
      for (let i = n - 2 + (def.closed ? n : 0); i >= 0; i--) {
        const a = (i + 1) % n, b = i % n; ys[b] = clamp(ys[b], ys[a] - g, ys[a] + g);
      }
    }
    const road = { ...def, xs, zs, ys, n, len, extra: new Float32Array(n) };
    roads.push(road);
  }
  // match junction heights of branch roads to the road they join
  for (const r of roads) {
    if (r.closed) continue;
    const blend = 40; // samples
    for (const [end, joinId] of [[0, r.joinStart], [r.n - 1, r.joinEnd]]) {
      const host = roads.find(q => q.id === joinId);
      if (!host) continue;
      const hit = nearestOnRoad(host, r.xs[end], r.zs[end]);
      const target = hit.y;
      const diff = target - r.ys[end];
      for (let k = 0; k < blend; k++) {
        const i = end === 0 ? k : r.n - 1 - k;
        const w = 1 - k / blend;
        r.ys[i] += diff * w * w * (3 - 2 * w);
      }
    }
  }
  // when filming: a road that crosses the ring does it on the level, not over a step
  if (window.Watch) for (const r of roads) if (!r.closed) {
    const host = roads.find((q) => q.closed), src = r.ys.slice(); let best = 1e9, at = -1, y = 0; const join = [];
    for (let i = 60; i < r.n - 60; i++) { const h = nearestOnRoad(host, r.xs[i], r.zs[i]); if (h.d < 9) { if (h.d < best) { best = h.d; at = i; y = h.y; } } else if (at >= 0) { join.push([at, y]); best = 1e9; at = -1; } }
    for (const [i0, y0] of join) for (let k = -80; k <= 80; k++) { // come down to the ring over 160 m, then lie flush with it
      const i = i0 + k, a = Math.abs(k); if (i < 0 || i >= r.n) continue;
      r.ys[i] += (y0 - src[i0]) * (1 - smooth(8, 80, a));
      const flush = 1 - smooth(5, 34, a); if (flush > 0) r.ys[i] = lerp(r.ys[i], nearestOnRoad(host, r.xs[i], r.zs[i]).y, flush);
    }
  }
  // hash
  roads.forEach((r, ri) => {
    for (let i = 0; i < r.n; i++) {
      const k = hkey(Math.floor(r.xs[i] / RCELL), Math.floor(r.zs[i] / RCELL));
      let a = roadHash.get(k); if (!a) roadHash.set(k, a = []);
      a.push(ri, i);
    }
  });
}

function nearestOnRoad(r, x, z) { // brute force (used during build only)
  let best = 1e9, bi = 0;
  for (let i = 0; i < r.n; i++) { const d = (r.xs[i] - x) ** 2 + (r.zs[i] - z) ** 2; if (d < best) { best = d; bi = i; } }
  return { i: bi, d: Math.sqrt(best), y: r.ys[bi] + r.extra[bi] };
}

const _res = { d: 1e9, road: null, i: 0, t: 0, y: 0, side: 0, tx: 1, tz: 0 };
// Nearest road point to (x,z) within `range`. Returns the shared result object (copy if you keep it).
export function roadAt(x, z, range = 30) {
  _res.d = 1e9; _res.road = null;
  const cx = Math.floor(x / RCELL), cz = Math.floor(z / RCELL);
  const reach = Math.ceil(range / RCELL);
  let best = range * range, br = -1, bi = 0;
  for (let a = -reach; a <= reach; a++) for (let b = -reach; b <= reach; b++) {
    const arr = roadHash.get(hkey(cx + a, cz + b)); if (!arr) continue;
    for (let k = 0; k < arr.length; k += 2) {
      const r = roads[arr[k]], i = arr[k + 1];
      const d = (r.xs[i] - x) ** 2 + (r.zs[i] - z) ** 2;
      if (d < best) { best = d; br = arr[k]; bi = i; }
    }
  }
  if (br < 0) return _res;
  const r = roads[br];
  // refine against the neighbouring segment
  const j = r.closed ? (bi + 1) % r.n : Math.min(bi + 1, r.n - 1);
  const h = r.closed ? (bi - 1 + r.n) % r.n : Math.max(bi - 1, 0);
  let i0 = bi, i1 = j;
  const proj = (p, q) => {
    const ex = r.xs[q] - r.xs[p], ez = r.zs[q] - r.zs[p];
    const L2 = ex * ex + ez * ez || 1;
    return clamp(((x - r.xs[p]) * ex + (z - r.zs[p]) * ez) / L2, 0, 1);
  };
  let t = proj(bi, j);
  if (t <= 0 && h !== bi) { i0 = h; i1 = bi; t = proj(h, bi); }
  const px = lerp(r.xs[i0], r.xs[i1], t), pz = lerp(r.zs[i0], r.zs[i1], t);
  const tx = r.xs[i1] - r.xs[i0], tz = r.zs[i1] - r.zs[i0];
  const tl = Math.hypot(tx, tz) || 1;
  _res.d = Math.hypot(x - px, z - pz);
  _res.side = ((x - px) * (-tz) + (z - pz) * tx) / tl;
  _res.road = r; _res.i = i0; _res.t = t;
  _res.y = lerp(r.ys[i0] + r.extra[i0], r.ys[i1] + r.extra[i1], t);
  _res.tx = tx / tl; _res.tz = tz / tl;
  return _res;
}

// ---------------------------------------------------------------------------------------------
// Grid
// ---------------------------------------------------------------------------------------------
export const H = new Float32Array((N + 1) * (N + 1));
const BIOME = new Float32Array((N + 1) * (N + 1) * 4); // moor, forest, downs, road verge

function buildGrid() {
  for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
    const x = -HALF + i * STEP, z = -HALF + j * STEP;
    H[j * (N + 1) + i] = rawHeight(x, z);
  }
  if (RIDE) window.Watch.g.soften(H, N); // the watched drive has weathered mountains
  // Danger-sign crests and other road shaping (extra height on the road profile)
  for (const c of CRESTS) {
    const r = roads.find(q => q.id === c.road);
    const i0 = Math.round(c.at * r.n);
    for (let k = -c.len; k <= c.len; k++) {
      const i = (i0 + k + r.n) % r.n;
      const u = k / c.len;
      // a sharp lip: steady climb, abrupt drop on the far side
      const bump = u < 0 ? c.h * (1 + u) ** 1.6 : c.h * Math.max(0, 1 - u * 3.2) ** 2;
      r.extra[i] = Math.max(r.extra[i], bump);
    }
  }
  // level pads for the portal lay-by and buildings first, so the roads win where they meet
  { const q = roadAt(PORTAL.x, PORTAL.z, 80); flattenDisc(PORTAL.x, PORTAL.z, 16, q.road ? q.y - 0.15 : null); }
  for (const b of BUILDINGS) flattenDisc(b.x, b.z, b.r, null);
  // flatten terrain under roads
  for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
    const x = -HALF + i * STEP, z = -HALF + j * STEP;
    const q = roadAt(x, z, 40);
    if (!q.road) continue;
    const half = q.road.half;
    const w = 1 - smooth(half + SHOULDER, half + 30, q.d);
    if (w <= 0) continue;
    const k = j * (N + 1) + i;
    H[k] = lerp(H[k], q.y - 0.12, w);
    BIOME[k * 4 + 3] = Math.max(BIOME[k * 4 + 3], 1 - smooth(half + 1, half + 7, q.d));
  }
  // biomes
  for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
    const x = -HALF + i * STEP, z = -HALF + j * STEP, k = (j * (N + 1) + i) * 4;
    BIOME[k] = smooth(250, 700, x + NZ.n2(x / 200, z / 200) * 150);
    BIOME[k + 1] = smooth(250, 650, -x + NZ.n2(x / 180, z / 180 + 4) * 160) * (1 - smooth(500, 800, z));
    BIOME[k + 2] = smooth(450, 800, z);
  }
}

function flattenDisc(x0, z0, r, y) {
  const y0 = y ?? groundRaw(x0, z0);
  const i0 = Math.floor((x0 - r * 2 + HALF) / STEP), i1 = Math.ceil((x0 + r * 2 + HALF) / STEP);
  const j0 = Math.floor((z0 - r * 2 + HALF) / STEP), j1 = Math.ceil((z0 + r * 2 + HALF) / STEP);
  for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
    if (i < 0 || j < 0 || i > N || j > N) continue;
    const x = -HALF + i * STEP, z = -HALF + j * STEP;
    const w = 1 - smooth(r, r * 2, Math.hypot(x - x0, z - z0));
    const k = j * (N + 1) + i;
    // never raise the ground above a road that's already there
    H[k] = lerp(H[k], y0, w);
  }
}

// Terrain height, interpolated exactly like the mesh triangles.
export function groundRaw(x, z) {
  const fx = (x + HALF) / STEP, fz = (z + HALF) / STEP;
  let i = Math.floor(fx), j = Math.floor(fz);
  if (i < 0) i = 0; if (j < 0) j = 0; if (i > N - 1) i = N - 1; if (j > N - 1) j = N - 1;
  const u = clamp(fx - i, 0, 1), v = clamp(fz - j, 0, 1);
  const W = N + 1;
  const ha = H[j * W + i], hb = H[j * W + i + 1], hc = H[(j + 1) * W + i], hd = H[(j + 1) * W + i + 1];
  if (u + v < 1) return ha + (hb - ha) * u + (hc - ha) * v;
  return hd + (hc - hd) * (1 - u) + (hb - hd) * (1 - v);
}

export const ROAD_LIFT = 0.12;
const _g = { y: 0, surface: 'grass', road: null, water: 0, ice: false };
// Drivable surface at (x,z): height, surface kind, and water level if any.
export function ground(x, z, frozen = false) {
  let y = groundRaw(x, z);
  _g.surface = 'grass'; _g.road = null; _g.ice = false;
  const q = roadAt(x, z, 12);
  if (q.road) {
    const half = q.road.half;
    if (q.d < half + 0.4) {
      y = Math.max(y, q.y + ROAD_LIFT);
      _g.surface = q.road.surface; _g.road = q.road;
    } else if (q.d < half + 1.6) {
      y = Math.max(y, lerp(q.y + ROAD_LIFT, y, (q.d - half - 0.4) / 1.2));
      _g.surface = 'verge';
    }
  }
  _g.water = -1e9;
  if (z > coastZ(x) - 10) _g.water = SEA;
  if (lochD(x, z) < 1.05) {
    _g.water = LOCH.level;
    if (frozen && inLoch(x, z)) { y = Math.max(y, LOCH.level + 0.05); _g.surface = 'ice'; _g.ice = true; }
  }
  _g.y = y;
  return _g;
}

export function normalAt(x, z, out, frozen) {
  const e = 1.2;
  const hl = ground(x - e, z, frozen).y, hr = ground(x + e, z, frozen).y;
  const hd = ground(x, z - e, frozen).y, hu = ground(x, z + e, frozen).y;
  out.set(hl - hr, 2 * e, hd - hu).normalize();
  return out;
}

// ---------------------------------------------------------------------------------------------
// Placement of landmarks and activities (mechanics)
// ---------------------------------------------------------------------------------------------
export const PORTAL = { x: 236, z: 352, heading: 0 };
const BUILDINGS = [
  { kind: 'cottage', x: 610, z: 400, r: 10, rot: 0.3 },
  { kind: 'cottage', x: 980, z: 300, r: 10, rot: 1.1 },
  { kind: 'cottage', x: -420, z: 40, r: 10, rot: -0.2 },
  { kind: 'cottage', x: -700, z: 640, r: 10, rot: 0.8 },
  { kind: 'cottage', x: 330, z: -820, r: 10, rot: 2.0 },
  { kind: 'lighthouse', x: 850, z: 838, r: 12, rot: 0 },
  { kind: 'stones', x: 900, z: -10, r: 18, rot: 0 },
];
// Danger-sign crests: placed on the ring road by fraction of its length
const CRESTS = [
  { road: 'ring', at: 0.075, len: 26, h: 2.6 },
  { road: 'ring', at: 0.83, len: 22, h: 2.2 },
  { road: 'stage', at: 0.42, len: 18, h: 2.0 },
];
export const ACTIVITIES = [];

function placeActivities() {
  const ring = roads.find(r => r.id === 'ring');
  const glen = roads.find(r => r.id === 'glen');
  const stage = roads.find(r => r.id === 'stage');
  const at = (r, f) => { const i = Math.round(f * (r.n - 1)); return { r, i, x: r.xs[i], z: r.zs[i], y: r.ys[i] + r.extra[i] }; };
  ACTIVITIES.push({ kind: 'trap', name: 'Glen straight', ...at(glen, 0.55) });
  ACTIVITIES.push({ kind: 'trap', name: 'Cliff top', ...at(ring, 0.74) });
  ACTIVITIES.push({ kind: 'trap', name: 'Moor mile', ...at(ring, 0.045) });
  for (const c of CRESTS) {
    const r = roads.find(q => q.id === c.road);
    ACTIVITIES.push({ kind: 'danger', name: c.road === 'stage' ? 'Forest yump' : (c.at < 0.5 ? 'Moor crest' : 'Downs leap'), ...at(r, c.at - 1 / r.n * 30) , crestI: Math.round(c.at * r.n) });
  }
  ACTIVITIES.push({ kind: 'drift', name: 'Pass hairpins', r: ring, i0: Math.round(0.3 * ring.n), i1: Math.round(0.42 * ring.n), ...at(ring, 0.3) });
  ACTIVITIES.push({ kind: 'drift', name: 'Stage switchbacks', r: stage, i0: Math.round(0.05 * stage.n), i1: Math.round(0.35 * stage.n), ...at(stage, 0.05) });
}

// ---------------------------------------------------------------------------------------------
// Colliders (trees, rocks, buildings, walls) in a spatial hash of circles
// ---------------------------------------------------------------------------------------------
const CCELL = 8;
const colHash = new Map();
export function addCollider(x, z, r, kind = 'solid') {
  const c = { x, z, r, kind };
  const x0 = Math.floor((x - r) / CCELL), x1 = Math.floor((x + r) / CCELL);
  const z0 = Math.floor((z - r) / CCELL), z1 = Math.floor((z + r) / CCELL);
  for (let a = x0; a <= x1; a++) for (let b = z0; b <= z1; b++) {
    const k = hkey(a, b); let arr = colHash.get(k); if (!arr) colHash.set(k, arr = []); arr.push(c);
  }
}
export function collidersNear(x, z, out) {
  out.length = 0;
  const cx = Math.floor(x / CCELL), cz = Math.floor(z / CCELL);
  for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) {
    const arr = colHash.get(hkey(cx + a, cz + b)); if (arr) for (const c of arr) if (!out.includes(c)) out.push(c);
  }
  return out;
}

// ---------------------------------------------------------------------------------------------
// Rendering: terrain material with season uniforms
// ---------------------------------------------------------------------------------------------
const C = (hex) => new THREE.Color(hex);
export const seasonUniforms = {
  uGrass: { value: C('#000') }, uGrass2: { value: C('#000') }, uMoor: { value: C('#000') }, uHeather: { value: C('#000') },
  uForest: { value: C('#000') }, uRock: { value: C('#000') }, uChalk: { value: C('#000') }, uSand: { value: C('#000') },
  uVerge: { value: C('#000') }, uFlowers: { value: C('#000') }, uFlowerAmt: { value: 0 },
  uSnow: { value: C(SNOW_COLOR) }, uSnowLine: { value: 1000 }, uSnowAmt: { value: 0 },
};

function terrainMaterial() {
  const m = new THREE.MeshStandardMaterial({ roughness: 0.95, metalness: 0 });
  m.onBeforeCompile = (sh) => {
    Object.assign(sh.uniforms, seasonUniforms);
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', '#include <common>\nattribute vec4 aBiome;\nvarying vec4 vBiome;\nvarying vec3 vWPos;\nvarying vec3 vWNorm;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\nvBiome = aBiome;\nvWPos = position;\nvWNorm = normal;');
    sh.fragmentShader = sh.fragmentShader
      .replace('#include <common>', `#include <common>
varying vec4 vBiome; varying vec3 vWPos; varying vec3 vWNorm;
uniform vec3 uGrass, uGrass2, uMoor, uHeather, uForest, uRock, uChalk, uSand, uVerge, uFlowers, uSnow;
uniform float uFlowerAmt, uSnowLine, uSnowAmt;
float hsh(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f);
  return mix(mix(hsh(i),hsh(i+vec2(1,0)),f.x), mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),f.x), f.y); }
`)
      .replace('vec4 diffuseColor = vec4( diffuse, opacity );', `
  vec3 n = normalize(vWNorm);
  float slope = 1.0 - n.y;
  float h = vWPos.y;
  vec2 p = vWPos.xz;
  float patchN = vn(p*0.012) * 0.65 + vn(p*0.05) * 0.35;
  vec3 col = mix(uGrass, uGrass2, smoothstep(0.35, 0.75, patchN));
  vec3 moor = mix(uMoor, uHeather, smoothstep(0.45, 0.7, vn(p*0.03 + 7.0)));
  col = mix(col, moor, vBiome.x);
  col = mix(col, uForest, vBiome.y * smoothstep(0.3, 0.6, vn(p*0.02+3.0)) );
  // high ground goes to moor and rock
  col = mix(col, moor, smoothstep(130.0, 220.0, h + vn(p*0.02)*40.0) * 0.7);
  float rock = smoothstep(0.32, 0.55, slope + vn(p*0.08)*0.12) + smoothstep(230.0, 330.0, h + vn(p*0.01)*60.0) * smoothstep(0.08, 0.3, slope);
  vec3 rockC = uRock * (0.8 + 0.4 * vn(p*0.2 + vec2(0.0, h*0.15)));
  col = mix(col, rockC, clamp(rock, 0.0, 1.0));
  // chalk cliffs: white, with faint strata
  float chalk = vBiome.z * smoothstep(0.35, 0.6, slope);
  vec3 chalkC = uChalk * (0.9 + 0.1 * sin(h * 1.7 + vn(p*0.1)*3.0));
  col = mix(col, chalkC, chalk);
  // shore and sea bed
  col = mix(uSand, col, smoothstep(1.0, 4.0, h));
  col = mix(col, uSand * 0.7, step(h, -1.0) * 0.8);
  // verge beside roads
  col = mix(col, uVerge, vBiome.w * 0.55 * (1.0 - smoothstep(0.2, 0.4, slope)));
  // wild flowers, gorse and heather speckle
  // soft drifts of colour, never hard cells
  float fl = smoothstep(0.62, 0.82, vn(p * 0.045 + 11.0)) * smoothstep(0.45, 0.75, vn(p * 0.9)) * uFlowerAmt;
  fl *= (1.0 - smoothstep(0.15, 0.3, slope)) * step(3.0, h) * (1.0 - vBiome.y * 0.7);
  col = mix(col, uFlowers, clamp(fl, 0.0, 1.0) * 0.75);
  // hollows a little darker and lusher, crests a little paler
  col *= 0.9 + 0.2 * vn(p * 0.006 + 2.0);
  // snow: settles on flat ground above the snow line
  float sn = uSnowAmt * smoothstep(uSnowLine - 35.0, uSnowLine + 35.0, h + vn(p*0.03)*50.0);
  sn *= 1.0 - smoothstep(0.42, 0.62, slope + vn(p*0.1)*0.1);
  sn *= smoothstep(0.5, 2.5, h);
  col = mix(col, uSnow * (0.92 + 0.08 * n.y), clamp(sn, 0.0, 1.0));
  vec4 diffuseColor = vec4( col, opacity );`);
  };
  return m;
}

function buildTerrainMesh(group) {
  const CH = LOW ? 4 : 8; // chunks per side
  const per = N / CH;
  const mat = terrainMaterial();
  const W = N + 1;
  const normals = new Float32Array(W * W * 3);
  for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
    const l = H[j * W + Math.max(0, i - 1)], r = H[j * W + Math.min(N, i + 1)];
    const d = H[Math.max(0, j - 1) * W + i], u = H[Math.min(N, j + 1) * W + i];
    const nx = (l - r), ny = 2 * STEP, nz = (d - u);
    const L = Math.hypot(nx, ny, nz);
    const k = (j * W + i) * 3; normals[k] = nx / L; normals[k + 1] = ny / L; normals[k + 2] = nz / L;
  }
  for (let cj = 0; cj < CH; cj++) for (let ci = 0; ci < CH; ci++) {
    const cnt = (per + 1) * (per + 1);
    const pos = new Float32Array(cnt * 3), nor = new Float32Array(cnt * 3), bio = new Float32Array(cnt * 4);
    let v = 0;
    for (let j = 0; j <= per; j++) for (let i = 0; i <= per; i++) {
      const gi = ci * per + i, gj = cj * per + j, k = gj * W + gi;
      pos[v * 3] = -HALF + gi * STEP; pos[v * 3 + 1] = H[k]; pos[v * 3 + 2] = -HALF + gj * STEP;
      nor[v * 3] = normals[k * 3]; nor[v * 3 + 1] = normals[k * 3 + 1]; nor[v * 3 + 2] = normals[k * 3 + 2];
      for (let q = 0; q < 4; q++) bio[v * 4 + q] = BIOME[k * 4 + q];
      v++;
    }
    const idx = new Uint32Array(per * per * 6);
    let t = 0;
    for (let j = 0; j < per; j++) for (let i = 0; i < per; i++) {
      const a = j * (per + 1) + i, b = a + 1, c = a + per + 1, d = c + 1;
      idx[t++] = a; idx[t++] = c; idx[t++] = b;
      idx[t++] = b; idx[t++] = c; idx[t++] = d;
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    g.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
    g.setAttribute('aBiome', new THREE.BufferAttribute(bio, 4));
    g.setIndex(new THREE.BufferAttribute(idx, 1));
    g.computeBoundingSphere();
    const mesh = new THREE.Mesh(g, mat);
    mesh.receiveShadow = true;
    group.add(mesh);
  }
}

// ---------------------------------------------------------------------------------------------
// Road meshes with canvas textures (art colours)
// ---------------------------------------------------------------------------------------------
function roadTexture(kind) {
  const c = document.createElement('canvas'); c.width = 256; c.height = 512;
  const g = c.getContext('2d');
  const R = rng(kind === 'tarmac' ? 3 : 5);
  if (kind === 'tarmac') {
    g.fillStyle = ROADS.tarmac.base; g.fillRect(0, 0, 256, 512);
    for (let i = 0; i < 9000; i++) { g.fillStyle = `rgba(${R() < 0.5 ? '255,255,255' : '0,0,0'},${0.05 + R() * 0.06})`; g.fillRect(R() * 256, R() * 512, 1 + R() * 2, 1 + R() * 2); }
    g.fillStyle = 'rgba(0,0,0,0.06)'; g.fillRect(52, 0, 40, 512); g.fillRect(164, 0, 40, 512); // tyre wear
    g.fillStyle = ROADS.tarmac.edge; g.fillRect(10, 0, 7, 512); g.fillRect(239, 0, 7, 512);
    g.fillStyle = ROADS.tarmac.centre; g.fillRect(125, 0, 6, 150);
  } else {
    g.fillStyle = ROADS.gravel.base; g.fillRect(0, 0, 256, 512);
    for (let i = 0; i < 14000; i++) { g.fillStyle = R() < 0.5 ? ROADS.gravel.stones : ROADS.gravel.ruts; g.globalAlpha = 0.25 + R() * 0.4; g.fillRect(R() * 256, R() * 512, 1 + R() * 3, 1 + R() * 3); }
    g.globalAlpha = 0.5; g.fillStyle = ROADS.gravel.ruts; g.fillRect(55, 0, 34, 512); g.fillRect(167, 0, 34, 512);
    g.globalAlpha = 0.35; g.fillStyle = '#5d6b3a'; g.fillRect(0, 0, 14, 512); g.fillRect(242, 0, 14, 512);
    g.globalAlpha = 1;
  }
  const t = new THREE.CanvasTexture(c);
  t.wrapS = THREE.ClampToEdgeWrapping; t.wrapT = THREE.RepeatWrapping; t.anisotropy = 8;
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}

export const roadMaterials = {};
function buildRoadMeshes(group) {
  roadMaterials.tarmac = new THREE.MeshStandardMaterial({ map: roadTexture('tarmac'), roughness: 0.85, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
  roadMaterials.gravel = new THREE.MeshStandardMaterial({ map: roadTexture('gravel'), roughness: 1, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
  for (const r of roads) {
    const n = r.n, segs = r.closed ? n : n - 1;
    const cols = 4; // skirtL, L, R, skirtR
    const pos = new Float32Array((segs + 1) * cols * 3), uv = new Float32Array((segs + 1) * cols * 2);
    let s = 0;
    for (let k = 0; k <= segs; k++) {
      const i = k % n, ip = r.closed ? (i + 1) % n : Math.min(i + 1, n - 1), im = r.closed ? (i - 1 + n) % n : Math.max(i - 1, 0);
      let tx = r.xs[ip] - r.xs[im], tz = r.zs[ip] - r.zs[im]; const L = Math.hypot(tx, tz) || 1; tx /= L; tz /= L;
      const nx = -tz, nz = tx;
      const y = r.ys[i] + r.extra[i] + ROAD_LIFT;
      const offs = [-(r.half + 1.0), -r.half, r.half, r.half + 1.0];
      for (let c = 0; c < cols; c++) {
        const x = r.xs[i] + nx * offs[c], z = r.zs[i] + nz * offs[c];
        const yy = (c === 0 || c === 3) ? Math.min(y - 0.3, groundRaw(x, z) - 0.25) : y;
        const o = (k * cols + c);
        pos[o * 3] = x; pos[o * 3 + 1] = yy; pos[o * 3 + 2] = z;
        uv[o * 2] = c === 0 ? -0.04 : c === 3 ? 1.04 : (c === 1 ? 0 : 1); uv[o * 2 + 1] = s / 12;
      }
      if (k < segs) s += Math.hypot(r.xs[ip] - r.xs[i], r.zs[ip] - r.zs[i]);
    }
    const idx = [];
    for (let k = 0; k < segs; k++) for (let c = 0; c < cols - 1; c++) {
      const a = k * cols + c, b = a + 1, d = a + cols, e = d + 1;
      idx.push(a, b, d, b, e, d);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    g.setAttribute('uv', new THREE.BufferAttribute(uv, 2));
    g.setIndex(idx); g.computeVertexNormals();
    const mesh = new THREE.Mesh(g, roadMaterials[r.surface]);
    mesh.receiveShadow = true;
    group.add(mesh);
  }
}

// Marker posts along the ring and stone dykes along the downs
function buildRoadside(group, R) {
  const postGeo = new THREE.CylinderGeometry(0.07, 0.09, 1.1, 6); postGeo.translate(0, 0.55, 0);
  const postMat = new THREE.MeshStandardMaterial({ color: ROADS.posts, roughness: 0.6 });
  const tops = [];
  const posts = [];
  for (const r of roads) {
    if (r.surface !== 'tarmac') continue;
    for (let i = 0; i < r.n; i += 25) {
      const ip = (i + 1) % r.n;
      let tx = r.xs[ip] - r.xs[i], tz = r.zs[ip] - r.zs[i]; const L = Math.hypot(tx, tz) || 1;
      for (const sd of [-1, 1]) {
        const x = r.xs[i] - tz / L * (r.half + 1.6) * sd, z = r.zs[i] + tx / L * (r.half + 1.6) * sd;
        if (roadAt(x, z, 8).d < r.half + 1) continue;
        posts.push([x, groundRaw(x, z), z]);
      }
    }
  }
  const im = new THREE.InstancedMesh(postGeo, postMat, posts.length);
  const m4 = new THREE.Matrix4();
  posts.forEach((p, k) => { m4.makeTranslation(p[0], p[1], p[2]); im.setMatrixAt(k, m4); });
  im.castShadow = true; group.add(im);

  // dry-stone dykes: a lumpy ribbon wall beside stretches of the ring in the downs and glen
  const ring = roads.find(q => q.id === 'ring');
  const stretches = [[0.66, 0.8, 1], [0.86, 0.95, -1], [0.02, 0.06, -1]];
  const wallMat = new THREE.MeshStandardMaterial({ color: ROADS.wall.stone, roughness: 1, flatShading: true, side: THREE.DoubleSide });
  for (const [f0, f1, sd] of stretches) {
    const i0 = Math.round(f0 * ring.n), i1 = Math.round(f1 * ring.n);
    const pos = [], idx = [];
    let v = 0;
    for (let i = i0; i <= i1; i += 2) {
      const a = i % ring.n, b = (i + 1) % ring.n;
      let tx = ring.xs[b] - ring.xs[a], tz = ring.zs[b] - ring.zs[a]; const L = Math.hypot(tx, tz) || 1;
      const off = ring.half + 7 + NZ.n2(i / 30, 2) * 1.5;
      const x = ring.xs[a] - tz / L * off * sd, z = ring.zs[a] + tx / L * off * sd;
      const y = groundRaw(x, z) - 0.2;
      const hgt = 1.05 + R() * 0.25;
      const nx = -tz / L * 0.35, nz = tx / L * 0.35;
      pos.push(x - nx, y, z - nz, x - nx * 0.6, y + hgt, z - nz * 0.6, x + nx * 0.6, y + hgt + 0.05, z + nz * 0.6, x + nx, y, z + nz);
      if (v > 0) { const p = v - 4; for (let c = 0; c < 3; c++) idx.push(p + c, v + c, p + c + 1, p + c + 1, v + c, v + c + 1); }
      v += 4;
      addCollider(x, z, 0.6, 'wall');
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals();
    const mesh = new THREE.Mesh(g, wallMat); mesh.castShadow = true; mesh.receiveShadow = true; group.add(mesh);
  }
}

// ---------------------------------------------------------------------------------------------
// Water: sea and loch share one shader. In deep winter the loch freezes and you can drive on it.
// ---------------------------------------------------------------------------------------------
export const waterUniforms = {
  uTime: { value: 0 }, uDeep: { value: C('#123') }, uShallow: { value: C('#356') }, uLochCol: { value: C('#234') },
  uSky: { value: C('#9bd') }, uSunDir: { value: new THREE.Vector3(0, 1, 0) }, uSunCol: { value: C('#fff') }, uIce: { value: 0 },
};
function waterMaterial(isLoch) {
  return new THREE.ShaderMaterial({
    uniforms: { ...THREE.UniformsUtils.clone(THREE.UniformsLib.fog), ...waterUniforms, uLoch: { value: isLoch ? 1 : 0 } },
    fog: true, transparent: false,
    vertexShader: `
      varying vec3 vW; #include <fog_pars_vertex>
      void main(){ vec4 w = modelMatrix * vec4(position,1.0); vW = w.xyz; vec4 mvPosition = viewMatrix * w; gl_Position = projectionMatrix * mvPosition; #include <fog_vertex> }`.replace(/#include <(\w+)>/g, '\n#include <$1>\n'),
    fragmentShader: `
      uniform float uTime, uIce, uLoch; uniform vec3 uDeep, uShallow, uLochCol, uSky, uSunDir, uSunCol; varying vec3 vW;
      #include <fog_pars_fragment>
      float hs(vec2 p){ return fract(sin(dot(p, vec2(12.9898,78.233)))*43758.5453); }
      void main(){
        vec2 p = vW.xz;
        float t = uTime;
        vec3 n = vec3(0.0,1.0,0.0);
        n.x += 0.09*sin(p.x*0.06 + t*0.9) + 0.05*sin(p.x*0.21 - p.y*0.13 + t*1.7) + 0.03*sin(p.y*0.53 + t*2.3);
        n.z += 0.09*sin(p.y*0.05 - t*0.8) + 0.05*sin(p.y*0.19 + p.x*0.11 + t*1.5) + 0.03*sin(p.x*0.47 - t*2.1);
        float ice = uIce * uLoch;
        n = normalize(mix(n, vec3(0.0,1.0,0.0) + vec3(hs(floor(p*0.7))-0.5, 0.0, hs(floor(p*0.7)+3.1)-0.5)*0.06, ice));
        vec3 V = normalize(cameraPosition - vW);
        float fres = pow(1.0 - max(dot(n, V), 0.0), 4.0);
        vec3 base = mix(mix(uDeep, uShallow, 0.35 + 0.25*sin(p.x*0.004+p.y*0.003)), uLochCol, uLoch);
        vec3 iceC = vec3(0.80, 0.88, 0.94) * (0.9 + 0.1*hs(floor(p*0.25)));
        base = mix(base, iceC, ice);
        vec3 col = mix(base, uSky, fres * (1.0 - ice*0.6) * 0.8 + 0.08);
        vec3 H = normalize(uSunDir + V);
        float spec = pow(max(dot(n, H), 0.0), mix(180.0, 30.0, ice));
        col += uSunCol * spec * mix(1.4, 0.4, ice);
        gl_FragColor = vec4(col, 1.0);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
        #include <fog_fragment>
      }`,
  });
}

function buildWater(group) {
  const sea = new THREE.Mesh(new THREE.PlaneGeometry(9000, 9000, 1, 1).rotateX(-Math.PI / 2), waterMaterial(false));
  sea.position.set(0, SEA, 2600);
  group.add(sea);
  const lg = new THREE.CircleGeometry(1, 96).rotateX(-Math.PI / 2);
  const loch = new THREE.Mesh(lg, waterMaterial(true));
  loch.scale.set(LOCH.rx * 1.12, 1, LOCH.rz * 1.25);
  loch.rotation.y = -LOCH.rot;
  loch.position.set(LOCH.x, LOCH.level, LOCH.z);
  group.add(loch);
  // surf at the cliff foot
  const foamPts = [];
  for (let x = -HALF; x <= HALF; x += 6) foamPts.push(x, coastZ(x) + 4);
  const fg = new THREE.BufferGeometry();
  const fp = [], fi = [];
  for (let k = 0; k < foamPts.length / 2; k++) {
    const x = foamPts[k * 2], z = foamPts[k * 2 + 1];
    fp.push(x, SEA + 0.15, z - 2, x, SEA + 0.15, z + 7);
    if (k) { const a = (k - 1) * 2; fi.push(a, a + 1, a + 2, a + 2, a + 1, a + 3); }
  }
  fg.setAttribute('position', new THREE.Float32BufferAttribute(fp, 3)); fg.setIndex(fi);
  const foam = new THREE.Mesh(fg, new THREE.MeshBasicMaterial({ color: '#f4f6f4', transparent: true, opacity: 0.55, fog: true, side: THREE.DoubleSide }));
  group.add(foam);
}

// ---------------------------------------------------------------------------------------------
// Trees, rocks, animals (instanced). Leaves follow the seasons.
// ---------------------------------------------------------------------------------------------
const leafUniform = { value: 1 };
export const treeMats = {};
function canopyMaterial() {
  const m = new THREE.MeshStandardMaterial({ roughness: 0.9, flatShading: true });
  m.onBeforeCompile = (sh) => {
    sh.uniforms.uLeaf = leafUniform;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nuniform float uLeaf;')
      .replace('#include <begin_vertex>', `#include <begin_vertex>\n vec3 cc = vec3(0.0, ${(m.userData.cy || 6).toFixed(2)}, 0.0); transformed = mix(cc, transformed, max(uLeaf, 0.001));`);
  };
  return m;
}

function jitterGeo(g, amt, R) {
  const p = g.attributes.position;
  const seen = new Map();
  for (let i = 0; i < p.count; i++) {
    const key = `${p.getX(i).toFixed(3)},${p.getY(i).toFixed(3)},${p.getZ(i).toFixed(3)}`;
    let d = seen.get(key); if (!d) seen.set(key, d = [(R() - 0.5) * amt, (R() - 0.5) * amt, (R() - 0.5) * amt]);
    p.setXYZ(i, p.getX(i) + d[0], p.getY(i) + d[1], p.getZ(i) + d[2]);
  }
  g.computeVertexNormals();
  return g;
}

function mergeGeos(list) {
  // minimal merge for non-indexed geometries with position+normal
  const geos = list.map(g => (g.index ? g.toNonIndexed() : g));
  let total = 0; for (const g of geos) total += g.attributes.position.count;
  const pos = new Float32Array(total * 3), nor = new Float32Array(total * 3);
  let o = 0;
  for (const g of geos) { pos.set(g.attributes.position.array, o * 3); nor.set(g.attributes.normal.array, o * 3); o += g.attributes.position.count; }
  const out = new THREE.BufferGeometry();
  out.setAttribute('position', new THREE.BufferAttribute(pos, 3)); out.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
  return out;
}

function treeKinds(R) {
  const pineC = mergeGeos([0, 1, 2, 3].map(k => new THREE.ConeGeometry(2.4 - k * 0.5, 3.6, 8, 1).translate(0, 3.2 + k * 2.1, 0)));
  const pineT = new THREE.CylinderGeometry(0.18, 0.3, 3.4, 6).translate(0, 1.7, 0);
  const birchC = jitterGeo(mergeGeos([new THREE.IcosahedronGeometry(1.7, 1).scale(1, 1.6, 1).translate(0, 6.5, 0), new THREE.IcosahedronGeometry(1.2, 1).translate(0.8, 5.2, 0.3)]), 0.5, R);
  const birchT = new THREE.CylinderGeometry(0.12, 0.2, 6.2, 6).translate(0, 3.1, 0);
  const oakC = jitterGeo(mergeGeos([new THREE.IcosahedronGeometry(2.8, 1).translate(0, 6.4, 0), new THREE.IcosahedronGeometry(2.1, 1).translate(1.9, 5.6, 0.6), new THREE.IcosahedronGeometry(2.0, 1).translate(-1.7, 5.9, -0.8), new THREE.IcosahedronGeometry(1.8, 1).translate(0.2, 8.1, 0.4)]), 0.6, R);
  const oakT = mergeGeos([new THREE.CylinderGeometry(0.35, 0.55, 5, 7).translate(0, 2.5, 0), new THREE.CylinderGeometry(0.12, 0.2, 3, 5).rotateZ(0.8).translate(1.1, 5.2, 0), new THREE.CylinderGeometry(0.12, 0.2, 3, 5).rotateZ(-0.9).translate(-1.1, 5.2, 0)]);
  const rowanC = jitterGeo(mergeGeos([new THREE.IcosahedronGeometry(1.7, 1).translate(0, 4.6, 0), new THREE.IcosahedronGeometry(1.3, 1).translate(1, 3.9, 0.4)]), 0.45, R);
  const rowanT = new THREE.CylinderGeometry(0.12, 0.22, 4, 6).translate(0, 2, 0);
  return {
    pine: { canopy: pineC, trunk: pineT, cy: 5, r: 0.4, deciduous: false },
    birch: { canopy: birchC, trunk: birchT, cy: 6, r: 0.3, deciduous: true, trunkColor: '#e8e4da' },
    oak: { canopy: oakC, trunk: oakT, cy: 6.5, r: 0.6, deciduous: true },
    rowan: { canopy: rowanC, trunk: rowanT, cy: 4.4, r: 0.3, deciduous: true },
  };
}

const PLACES_CLEAR = [];
function nearClear(x, z) { for (const c of PLACES_CLEAR) if ((x - c[0]) ** 2 + (z - c[1]) ** 2 < c[2] * c[2]) return true; return false; }

function buildScenery(group, R) {
  const kinds = treeKinds(R);
  const lists = { pine: [], birch: [], oak: [], rowan: [] };
  const tries = LOW ? 70000 : 150000;
  for (let t = 0; t < tries; t++) {
    const x = (R() - 0.5) * (SIZE - 60), z = (R() - 0.5) * (SIZE - 60);
    if (z > coastZ(x) - 30) continue;
    const h = groundRaw(x, z);
    if (h < 3 || h > 270) continue;
    if (lochD(x, z) < 1.15 && Math.hypot(x - ISLAND.x, z - ISLAND.z) > ISLAND.r) continue;
    const q = roadAt(x, z, 14); if (q.road && q.d < q.road.half + 7) continue;
    if (nearClear(x, z)) continue;
    const e = 3; const sl = Math.abs(groundRaw(x + e, z) - groundRaw(x - e, z)) / (2 * e) + Math.abs(groundRaw(x, z + e) - groundRaw(x, z - e)) / (2 * e);
    if (sl > 0.9) continue;
    const forest = smooth(250, 650, -x + NZ.n2(x / 180, z / 180 + 4) * 160) * (1 - smooth(500, 800, z));
    const clump = smooth(0.0, 0.45, NZ2.fbm(x / 260, z / 260, 3));
    const glen = 1 - smooth(1.2, 3.2, lochD(x, z));
    const high = smooth(160, 260, h);
    let dens = forest * (0.35 + clump * 0.65) + clump * 0.06 + glen * 0.12;
    dens *= 1 - high * 0.9;
    dens *= 1 - smooth(450, 800, z) * 0.85; // downs are open
    if (R() > dens) continue;
    let kind;
    const k = R();
    if (forest > 0.5) kind = k < 0.75 ? 'pine' : 'birch';
    else if (glen > 0.3) kind = k < 0.4 ? 'birch' : k < 0.75 ? 'oak' : k < 0.9 ? 'rowan' : 'pine';
    else kind = k < 0.4 ? 'pine' : k < 0.65 ? 'birch' : k < 0.85 ? 'rowan' : 'oak';
    const s = 0.75 + R() * 0.6;
    lists[kind].push([x, h - 0.2, z, s, R() * 6.28]);
    addCollider(x, z, kinds[kind].r * s + 0.15, 'tree');
  }
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), sc = new THREE.Vector3(), p = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0);
  const col = new THREE.Color();
  for (const [name, list] of Object.entries(lists)) {
    const K = kinds[name];
    const cm = canopyMaterial(); cm.userData.cy = K.cy; cm.color.set('#ffffff');
    if (!K.deciduous) cm.onBeforeCompile = (sh) => {}; // pines keep their needles
    const tm = new THREE.MeshStandardMaterial({ color: K.trunkColor || '#4b3a2a', roughness: 1 });
    const canopy = new THREE.InstancedMesh(K.canopy, cm, list.length);
    const trunk = new THREE.InstancedMesh(K.trunk, tm, list.length);
    list.forEach((t, i) => {
      p.set(t[0], t[1], t[2]); q.setFromAxisAngle(up, t[4]); sc.setScalar(t[3]);
      m4.compose(p, q, sc); canopy.setMatrixAt(i, m4); trunk.setMatrixAt(i, m4);
      col.setScalar(0.82 + R() * 0.3); canopy.setColorAt(i, col);
    });
    canopy.castShadow = trunk.castShadow = true;
    canopy.receiveShadow = true;
    group.add(canopy, trunk);
    treeMats[name] = cm;
  }

  // Rocks and boulders
  const rockGeo = jitterGeo(new THREE.IcosahedronGeometry(1, 1), 0.5, R);
  const rockMat = new THREE.MeshStandardMaterial({ color: PROPS.rock, roughness: 1, flatShading: true });
  const rocks = [];
  for (let t = 0; t < (LOW ? 6000 : 12000) && rocks.length < 1400; t++) {
    const x = (R() - 0.5) * (SIZE - 60), z = (R() - 0.5) * (SIZE - 60);
    if (z > coastZ(x) - 20) continue;
    const h = groundRaw(x, z); if (h < 4) continue;
    if (lochD(x, z) < 1.05) continue;
    const qq = roadAt(x, z, 14); if (qq.road && qq.d < qq.road.half + 5) continue;
    if (nearClear(x, z)) continue;
    const want = smooth(120, 260, h) * 0.5 + smooth(300, 800, x) * 0.15 + 0.02;
    if (R() > want) continue;
    const s = 0.6 + R() ** 2 * 3.5;
    rocks.push([x, h - s * 0.3, z, s]);
    addCollider(x, z, s * 0.85, 'rock');
  }
  const rim = new THREE.InstancedMesh(rockGeo, rockMat, rocks.length);
  rocks.forEach((r, i) => {
    p.set(r[0], r[1], r[2]); q.setFromEuler(new THREE.Euler(R() * 3, R() * 3, R() * 3)); sc.set(r[3] * (0.8 + R() * 0.5), r[3] * (0.6 + R() * 0.4), r[3] * (0.8 + R() * 0.5));
    m4.compose(p, q, sc); rim.setMatrixAt(i, m4);
  });
  rim.castShadow = rim.receiveShadow = true;
  group.add(rim);

  buildAnimals(group, R);
}

function buildAnimals(group, R) {
  // Sheep on the downs and glen, Highland cattle on the moor. Simple shapes, no blocks.
  const sheepBody = new THREE.IcosahedronGeometry(0.55, 1).scale(1.35, 0.95, 0.9).translate(0, 0.75, 0);
  const sheepHead = new THREE.IcosahedronGeometry(0.2, 1).scale(1.3, 1, 0.9).translate(0.78, 0.9, 0);
  const legs = mergeGeos([[-0.4, -0.25], [-0.4, 0.25], [0.4, -0.25], [0.4, 0.25]].map(([a, b]) => new THREE.CylinderGeometry(0.06, 0.06, 0.5, 5).translate(a, 0.25, b)));
  const cooBody = new THREE.IcosahedronGeometry(0.8, 1).scale(1.5, 0.95, 0.85).translate(0, 1.05, 0);
  const cooHead = new THREE.IcosahedronGeometry(0.36, 1).scale(1.2, 1, 1).translate(1.25, 1.2, 0);
  const cooHorns = mergeGeos([new THREE.TorusGeometry(0.42, 0.05, 5, 10, Math.PI).rotateY(Math.PI / 2).translate(1.3, 1.42, 0)]);
  const cooLegs = mergeGeos([[-0.7, -0.35], [-0.7, 0.35], [0.7, -0.35], [0.7, 0.35]].map(([a, b]) => new THREE.CylinderGeometry(0.1, 0.09, 0.7, 5).translate(a, 0.35, b)));
  const spots = [];
  for (let t = 0; t < 3000 && spots.length < 60; t++) {
    const x = (R() - 0.5) * 2600, z = (R() - 0.5) * 2600;
    const h = groundRaw(x, z); if (h < 5 || h > 160) continue;
    if (z > coastZ(x) - 40 || lochD(x, z) < 1.2) continue;
    const qq = roadAt(x, z, 30); if (qq.road && qq.d < 22) continue;
    if (nearClear(x, z)) continue;
    spots.push([x, z, x > 300 ? 'coo' : 'sheep']);
  }
  const herd = { sheep: [], coo: [] };
  for (const [x0, z0, kind] of spots) {
    const n = kind === 'coo' ? 3 + Math.floor(R() * 3) : 4 + Math.floor(R() * 6);
    for (let k = 0; k < n; k++) {
      const x = x0 + (R() - 0.5) * 24, z = z0 + (R() - 0.5) * 24;
      const qq = roadAt(x, z, 14); if (qq.road && qq.d < 10) continue;
      herd[kind].push([x, groundRaw(x, z), z, R() * 6.28, 0.85 + R() * 0.3]);
      addCollider(x, z, kind === 'coo' ? 1.1 : 0.6, 'animal');
    }
  }
  const make = (geo, color, list) => {
    const im = new THREE.InstancedMesh(geo, new THREE.MeshStandardMaterial({ color, roughness: 1, flatShading: true }), list.length);
    const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
    list.forEach((a, i) => { q.setFromAxisAngle(up, a[3]); m4.compose(new THREE.Vector3(a[0], a[1], a[2]), q, new THREE.Vector3(a[4], a[4], a[4])); im.setMatrixAt(i, m4); });
    im.castShadow = true; group.add(im);
  };
  make(sheepBody, PROPS.sheep.wool, herd.sheep); make(sheepHead, PROPS.sheep.face, herd.sheep); make(legs, PROPS.sheep.face, herd.sheep);
  make(cooBody, PROPS.coo.coat, herd.coo); make(cooHead, PROPS.coo.fringe, herd.coo); make(cooHorns, PROPS.coo.horns, herd.coo); make(cooLegs, PROPS.coo.fringe, herd.coo);
}

// ---------------------------------------------------------------------------------------------
// Landmarks: castle on the loch island, cottages, lighthouse, standing stones, the portal arch,
// speed-trap cameras and danger signs
// ---------------------------------------------------------------------------------------------
function std(color, extra = {}) { return new THREE.MeshStandardMaterial({ color, roughness: 0.9, ...extra }); }

function buildCastle(group) {
  const g = new THREE.Group();
  const stone = std(PROPS.castleStone, { flatShading: true }), roof = std(PROPS.castleRoof), win = std(PROPS.castleWindow, { emissive: PROPS.castleWindow, emissiveIntensity: 0.0 });
  const base = LOCH.level + 6;
  const tower = (x, z, r, h, cone = true) => {
    const t = new THREE.Mesh(new THREE.CylinderGeometry(r, r * 1.08, h, 14), stone); t.position.set(x, base + h / 2, z); g.add(t);
    if (cone) { const c = new THREE.Mesh(new THREE.ConeGeometry(r * 1.25, r * 2.4, 14), roof); c.position.set(x, base + h + r * 1.2, z); g.add(c); }
    for (let k = 0; k < 3; k++) { const w = new THREE.Mesh(new THREE.PlaneGeometry(0.6, 1.4), win); const a = k * 2.1; w.position.set(x + Math.cos(a) * (r + 0.02), base + h * 0.7, z + Math.sin(a) * (r + 0.02)); w.lookAt(x + Math.cos(a) * 10, base + h * 0.7, z + Math.sin(a) * 10); g.add(w); }
  };
  // keep: a tall hall with a pitched roof
  const keep = new THREE.Mesh(new THREE.BoxGeometry(18, 16, 11), stone); keep.position.set(0, base + 8, 0); g.add(keep);
  const kr = new THREE.Mesh(new THREE.CylinderGeometry(0.01, 8.2, 7, 4, 1).rotateY(Math.PI / 4).scale(1.55, 1, 1), roof); kr.position.set(0, base + 19.5, 0); g.add(kr);
  tower(-10, -6, 3.4, 22); tower(10, -6, 3.0, 19); tower(10, 6, 3.2, 20); tower(-10, 6, 2.6, 17); tower(0, 12, 2.2, 26);
  // curtain wall ring with crenels
  const wallGeo = new THREE.TorusGeometry(26, 1.2, 6, 40); wallGeo.rotateX(Math.PI / 2); wallGeo.scale(1, 4.5, 1);
  const wall = new THREE.Mesh(wallGeo, stone); wall.position.set(0, base + 2.5, 0); g.add(wall);
  g.position.set(ISLAND.x, 0, ISLAND.z); g.rotation.y = 0.4;
  g.traverse(o => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  group.add(g);
  PLACES_CLEAR.push([ISLAND.x, ISLAND.z, 34]);
  return win;
}

function buildCottage(group, b) {
  const g = new THREE.Group();
  const wall = std(PROPS.cottageWall), roof = std(PROPS.cottageRoof), door = std(PROPS.cottageDoor);
  const body = new THREE.Mesh(new THREE.BoxGeometry(9, 3.4, 5.5), wall); body.position.y = 1.7; g.add(body);
  const shape = new THREE.Shape(); shape.moveTo(-3.1, 0); shape.lineTo(0, 2.6); shape.lineTo(3.1, 0); shape.lineTo(-3.1, 0);
  const r = new THREE.Mesh(new THREE.ExtrudeGeometry(shape, { depth: 9.6, bevelEnabled: false }), roof); r.rotation.y = Math.PI / 2; r.position.set(-4.8, 3.4, 0); g.add(r);
  for (const sx of [-4.2, 4.2]) { const ch = new THREE.Mesh(new THREE.BoxGeometry(0.9, 2.2, 1.2), wall); ch.position.set(sx, 5.2, 0); g.add(ch); }
  const d = new THREE.Mesh(new THREE.PlaneGeometry(1, 2), door); d.position.set(0, 1, 2.76); g.add(d);
  for (const wx of [-2.6, 2.6]) { const w = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), std('#2b3440', { emissive: '#ffcf80', emissiveIntensity: 0.15 })); w.position.set(wx, 1.8, 2.76); g.add(w); }
  g.position.set(b.x, groundRaw(b.x, b.z) - 0.1, b.z); g.rotation.y = b.rot;
  g.traverse(o => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  group.add(g);
  addCollider(b.x, b.z, 4.2, 'building');
  addCollider(b.x + Math.cos(b.rot) * 3, b.z - Math.sin(b.rot) * 3, 3.2, 'building');
  addCollider(b.x - Math.cos(b.rot) * 3, b.z + Math.sin(b.rot) * 3, 3.2, 'building');
}

let lighthouseLamp = null;
function buildLighthouse(group, b) {
  const g = new THREE.Group();
  const [white, red] = PROPS.lighthouse.map(c => std(c));
  for (let k = 0; k < 6; k++) {
    const seg = new THREE.Mesh(new THREE.CylinderGeometry(2.6 - k * 0.22 - 0.22, 2.6 - k * 0.22, 3.6, 18), k % 2 ? red : white);
    seg.position.y = 1.8 + k * 3.6; g.add(seg);
  }
  const gal = new THREE.Mesh(new THREE.CylinderGeometry(2.3, 2.3, 0.3, 18), std('#2b2b2b')); gal.position.y = 21.8; g.add(gal);
  const lamp = new THREE.Mesh(new THREE.CylinderGeometry(1.2, 1.2, 2.2, 12), std(PROPS.lamp, { emissive: PROPS.lamp, emissiveIntensity: 1.5 })); lamp.position.y = 23.1; g.add(lamp);
  const cap = new THREE.Mesh(new THREE.ConeGeometry(1.6, 1.8, 12), red); cap.position.y = 25.1; g.add(cap);
  g.position.set(b.x, groundRaw(b.x, b.z) - 0.2, b.z);
  g.traverse(o => { if (o.isMesh) { o.castShadow = true; } });
  group.add(g);
  addCollider(b.x, b.z, 2.8, 'building');
  lighthouseLamp = lamp;
}

function buildStones(group, b, R) {
  const mat = std(PROPS.standingStone, { flatShading: true });
  for (let k = 0; k < 11; k++) {
    const a = (k / 11) * Math.PI * 2;
    const x = b.x + Math.cos(a) * 12, z = b.z + Math.sin(a) * 12;
    const h = 2.4 + R() * 2.2;
    const s = new THREE.Mesh(jitterGeo(new THREE.CylinderGeometry(0.45, 0.7, h, 6, 2), 0.25, R), mat);
    s.position.set(x, groundRaw(x, z) + h / 2 - 0.3, z); s.rotation.set((R() - 0.5) * 0.12, R() * 3, (R() - 0.5) * 0.12);
    s.castShadow = true; group.add(s);
    addCollider(x, z, 0.8, 'stone');
  }
}

export let portalMesh = null;
function buildPortal(group) {
  const g = new THREE.Group();
  const stone = std(PROPS.portal.stone, { flatShading: true });
  const arch = new THREE.Mesh(new THREE.TorusGeometry(5.6, 0.9, 8, 28, Math.PI), stone); arch.position.y = 1.2; g.add(arch);
  for (const sx of [-5.6, 5.6]) { const p = new THREE.Mesh(new THREE.CylinderGeometry(0.95, 1.1, 2.4, 8), stone); p.position.set(sx, 0.6, 0); g.add(p); }
  const swirl = new THREE.ShaderMaterial({
    uniforms: { uTime: waterUniforms.uTime, uA: { value: C(PROPS.portal.glowA) }, uB: { value: C(PROPS.portal.glowB) }, uC: { value: C(PROPS.portal.core) } },
    transparent: true, side: THREE.DoubleSide, depthWrite: false,
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); }',
    fragmentShader: `uniform float uTime; uniform vec3 uA, uB, uC; varying vec2 vUv;
      void main(){ vec2 p = vUv*2.0-1.0; float r = length(p); float a = atan(p.y,p.x);
        float s = sin(a*5.0 + r*14.0 - uTime*3.0)*0.5+0.5; float s2 = sin(a*3.0 - r*9.0 + uTime*2.0)*0.5+0.5;
        vec3 col = mix(uC, mix(uA, uB, s2), smoothstep(0.0, 1.0, r) * (0.55 + 0.45*s));
        float alpha = smoothstep(1.0, 0.85, r);
        gl_FragColor = vec4(col * 1.6, alpha * 0.92); }`,
  });
  const disc = new THREE.Mesh(new THREE.CircleGeometry(5.0, 48), swirl);
  disc.scale.set(1, 1.0, 1); disc.position.y = 1.2; g.add(disc);
  const pad = new THREE.Mesh(new THREE.CircleGeometry(14, 40).rotateX(-Math.PI / 2), roadMaterials.gravel); pad.position.y = 0.05; g.add(pad);
  const y = groundRaw(PORTAL.x, PORTAL.z);
  g.position.set(PORTAL.x, y, PORTAL.z);
  // face the road
  const q = roadAt(PORTAL.x, PORTAL.z, 60);
  PORTAL.heading = Math.atan2(q.road.xs[q.i] - PORTAL.x, q.road.zs[q.i] - PORTAL.z);
  g.rotation.y = PORTAL.heading;
  g.traverse(o => { if (o.isMesh) o.castShadow = o.material !== swirl; });
  group.add(g);
  for (const sx of [-5.6, 5.6]) addCollider(PORTAL.x + Math.cos(PORTAL.heading) * sx, PORTAL.z - Math.sin(PORTAL.heading) * sx, 1.2, 'stone');
  portalMesh = g;
}

function signTexture(text, sub) {
  const c = document.createElement('canvas'); c.width = 256; c.height = 256;
  const g = c.getContext('2d');
  g.fillStyle = PROPS.sign.board; g.beginPath(); g.moveTo(128, 8); g.lineTo(248, 128); g.lineTo(128, 248); g.lineTo(8, 128); g.closePath(); g.fill();
  g.lineWidth = 10; g.strokeStyle = PROPS.sign.ink; g.stroke();
  g.fillStyle = PROPS.sign.ink; g.font = 'bold 30px sans-serif'; g.textAlign = 'center'; g.fillText(text, 128, 125); g.font = '22px sans-serif'; g.fillText(sub, 128, 158);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

function buildActivityProps(group) {
  for (const a of ACTIVITIES) {
    const r = a.r, i = a.i;
    const ip = (i + 1) % r.n;
    const tx = r.xs[ip] - r.xs[i], tz = r.zs[ip] - r.zs[i], L = Math.hypot(tx, tz) || 1;
    const sx = r.xs[i] - tz / L * (r.half + 3), sz = r.zs[i] + tx / L * (r.half + 3);
    const y = groundRaw(sx, sz);
    if (a.kind === 'trap') {
      const g = new THREE.Group();
      const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.14, 5, 8), std(PROPS.trap.pole)); pole.position.y = 2.5; g.add(pole);
      const head = new THREE.Mesh(new THREE.CapsuleGeometry(0.35, 0.8, 4, 8).rotateZ(Math.PI / 2), std(PROPS.trap.head)); head.position.set(0, 5, 0); g.add(head);
      const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 6), std(PROPS.trap.lamp, { emissive: PROPS.trap.lamp, emissiveIntensity: 2 })); lamp.position.set(0.7, 5, 0); g.add(lamp);
      g.position.set(sx, y, sz); g.rotation.y = Math.atan2(tx, tz); group.add(g);
      addCollider(sx, sz, 0.3, 'post');
    } else if (a.kind === 'danger') {
      const g = new THREE.Group();
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 2.4, 6), std(PROPS.sign.post)); post.position.y = 1.2; g.add(post);
      const board = new THREE.Mesh(new THREE.PlaneGeometry(1.8, 1.8), new THREE.MeshStandardMaterial({ map: signTexture('DANGER', 'jump ahead'), transparent: true, side: THREE.DoubleSide }));
      board.position.y = 2.6; g.add(board);
      g.position.set(sx, y, sz); g.rotation.y = Math.atan2(tx, tz) + Math.PI; group.add(g);
      addCollider(sx, sz, 0.2, 'post');
    } else if (a.kind === 'drift') {
      const g = new THREE.Group();
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 2.4, 6), std(PROPS.sign.post)); post.position.y = 1.2; g.add(post);
      const board = new THREE.Mesh(new THREE.PlaneGeometry(1.8, 1.8), new THREE.MeshStandardMaterial({ map: signTexture('DRIFT', 'zone'), transparent: true, side: THREE.DoubleSide }));
      board.position.y = 2.6; g.add(board);
      g.position.set(sx, y, sz); g.rotation.y = Math.atan2(tx, tz) + Math.PI; group.add(g);
    }
  }
}

// ---------------------------------------------------------------------------------------------
// Sky, sun, clouds, weather
// ---------------------------------------------------------------------------------------------
export const skyUniforms = { uTop: { value: C('#58f') }, uHor: { value: C('#cde') }, uGlow: { value: C('#fff') }, uSun: { value: new THREE.Vector3(0, 1, 0) } };
function buildSky(scene) {
  const m = new THREE.ShaderMaterial({
    uniforms: skyUniforms, side: THREE.BackSide, depthWrite: false, fog: false,
    vertexShader: 'varying vec3 vD; void main(){ vD = normalize(position); gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); }',
    fragmentShader: `uniform vec3 uTop, uHor, uGlow, uSun; varying vec3 vD;
      void main(){ float h = clamp(vD.y, -0.2, 1.0);
        vec3 c = mix(uHor, uTop, pow(max(h,0.0), 0.55));
        float sd = max(dot(normalize(vD), normalize(uSun)), 0.0);
        c += uGlow * (pow(sd, 8.0) * 0.35 + pow(sd, 900.0) * 3.0);
        c = mix(c, uHor * 0.92, smoothstep(0.0, -0.2, vD.y));
        gl_FragColor = vec4(c, 1.0);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`,
  });
  const sky = new THREE.Mesh(new THREE.SphereGeometry(5200, 32, 16), m);
  sky.frustumCulled = false; sky.renderOrder = -1;
  scene.add(sky);
  return sky;
}

function cloudTexture(R) {
  const c = document.createElement('canvas'); c.width = c.height = 128;
  const g = c.getContext('2d');
  for (let k = 0; k < 14; k++) {
    const x = 30 + R() * 68, y = 50 + R() * 30, r = 14 + R() * 22;
    const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, 'rgba(255,255,255,0.9)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = gr; g.beginPath(); g.arc(x, y, r, 0, 7); g.fill();
  }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

function buildClouds(scene, R) {
  const tex = cloudTexture(R);
  const mat = new THREE.SpriteMaterial({ map: tex, transparent: true, depthWrite: false, fog: false, opacity: 0.9 });
  const g = new THREE.Group();
  for (let k = 0; k < 46; k++) {
    const s = new THREE.Sprite(mat);
    const a = R() * Math.PI * 2, d = 900 + R() * 2600;
    s.position.set(Math.cos(a) * d, 520 + R() * 380, Math.sin(a) * d);
    const sc = 500 + R() * 700; s.scale.set(sc, sc * 0.45, 1);
    g.add(s);
  }
  scene.add(g);
  return mat;
}

// Weather particles that follow the camera: blossom, leaves, snow
function buildWeather(scene, R) {
  const n = LOW ? 900 : 2200;
  const pos = new Float32Array(n * 3), seed = new Float32Array(n);
  for (let i = 0; i < n; i++) { pos[i * 3] = (R() - 0.5) * 90; pos[i * 3 + 1] = R() * 40; pos[i * 3 + 2] = (R() - 0.5) * 90; seed[i] = R(); }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('aSeed', new THREE.BufferAttribute(seed, 1));
  const m = new THREE.ShaderMaterial({
    uniforms: { uTime: waterUniforms.uTime, uCam: { value: new THREE.Vector3() }, uColor: { value: C('#fff') }, uColor2: { value: C('#fff') }, uFall: { value: 1 }, uSize: { value: 3 }, uAmt: { value: 0 }, uMax: { value: RIDE ? 15 : 999 }, uPx: RIDE ? (window.Watch.g.px ||= { value: 1 }) : { value: 1 } },
    transparent: true, depthWrite: false,
    vertexShader: `attribute float aSeed; uniform float uTime, uFall, uSize, uAmt, uPx, uMax; uniform vec3 uCam; varying float vS;
      void main(){ vec3 p = position; p.y = mod(p.y - uTime*uFall*(0.6+aSeed), 40.0);
        p.x += sin(uTime*(0.7+aSeed) + aSeed*20.0) * 1.5 * (2.0 - uFall);
        p.z += cos(uTime*(0.5+aSeed) + aSeed*13.0) * 1.2 * (2.0 - uFall);
        vec3 w = vec3(uCam.x + mod(p.x - uCam.x + 45.0, 90.0) - 45.0, uCam.y - 12.0 + p.y, uCam.z + mod(p.z - uCam.z + 45.0, 90.0) - 45.0);
        vS = aSeed; vec4 mv = viewMatrix * vec4(w, 1.0); gl_Position = projectionMatrix * mv;
        gl_PointSize = step(aSeed, uAmt) * min(uPx * uSize * 34.0 / max(-mv.z, 1.0), uMax); }`,
    fragmentShader: `uniform vec3 uColor, uColor2; varying float vS; void main(){ vec2 c = gl_PointCoord - 0.5; if (dot(c,c) > 0.25) discard; gl_FragColor = vec4(mix(uColor, uColor2, fract(vS*7.0)), 0.9); }`,
  });
  const pts = new THREE.Points(g, m); pts.frustumCulled = false; scene.add(pts);
  return m;
}

// ---------------------------------------------------------------------------------------------
// Season blending
// ---------------------------------------------------------------------------------------------
const tmpA = new THREE.Color(), tmpB = new THREE.Color();
function mixHex(a, b, t, out) { return out.copy(tmpA.set(a)).lerp(tmpB.set(b), t); }

export function seasonBlend(T) {
  const i = Math.floor(T) % 4, j = (i + 1) % 4;
  const f = smooth(0.7, 1.0, T - Math.floor(T)); // hold each season, then turn
  return { A: SEASONS[i], B: SEASONS[j], f, index: f < 0.5 ? i : j };
}

export function makeWorld(scene, renderer) {
  const R = rng(2026);
  buildRoads();
  placeActivities();
  PLACES_CLEAR.push([PORTAL.x, PORTAL.z, 26]);
  for (const b of BUILDINGS) PLACES_CLEAR.push([b.x, b.z, b.r + 8]);
  for (const a of ACTIVITIES) PLACES_CLEAR.push([a.x, a.z, 14]);
  buildGrid();

  const group = new THREE.Group();
  scene.add(group);
  buildTerrainMesh(group);
  buildRoadMeshes(group);
  buildRoadside(group, R);
  buildWater(group);
  const castleWin = buildCastle(group);
  for (const b of BUILDINGS) {
    if (b.kind === 'cottage') buildCottage(group, b);
    else if (b.kind === 'lighthouse') buildLighthouse(group, b);
    else if (b.kind === 'stones') buildStones(group, b, R);
  }
  buildPortal(group);
  buildActivityProps(group);
  buildScenery(group, R);

  const sky = buildSky(scene);
  const cloudMat = buildClouds(scene, R);
  const weather = buildWeather(scene, R);

  const hemi = new THREE.HemisphereLight('#fff', '#444', 1);
  scene.add(hemi);
  const sun = new THREE.DirectionalLight('#fff', 3);
  sun.castShadow = true;
  sun.shadow.mapSize.set(LOW ? 1024 : 2048, LOW ? 1024 : 2048);
  const sc = sun.shadow.camera; sc.left = -70; sc.right = 70; sc.top = 70; sc.bottom = -70; sc.near = 1; sc.far = 600;
  sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.6;
  scene.add(sun, sun.target);
  scene.fog = new THREE.Fog('#ccc', 300, 2400);

  const sunDir = new THREE.Vector3();
  let frozen = false;
  const pc = { grass: 'grass', grass2: 'grass2', moor: 'moor', heather: 'heather', forest: 'forest', rock: 'rock', chalk: 'chalk', sand: 'sand', verge: 'verge', flowers: 'flowers' };
  const uMap = { grass: 'uGrass', grass2: 'uGrass2', moor: 'uMoor', heather: 'uHeather', forest: 'uForest', rock: 'uRock', chalk: 'uChalk', sand: 'uSand', verge: 'uVerge', flowers: 'uFlowers' };
  const tarmacBase = new THREE.Color('#ffffff'), tarmacWinter = new THREE.Color('#c9cfd8');

  function applySeason(T) {
    const { A, B, f } = seasonBlend(T);
    const L = (a, b) => lerp(a, b, f);
    for (const k in pc) mixHex(A.ground[k], B.ground[k], f, seasonUniforms[uMap[k]].value);
    seasonUniforms.uFlowerAmt.value = L(A.ground.flowerAmount, B.ground.flowerAmount);
    seasonUniforms.uSnowLine.value = L(A.snow.line, B.snow.line);
    seasonUniforms.uSnowAmt.value = L(A.snow.amount, B.snow.amount);
    mixHex(A.sky.top, B.sky.top, f, skyUniforms.uTop.value);
    mixHex(A.sky.horizon, B.sky.horizon, f, skyUniforms.uHor.value);
    mixHex(A.sky.sunGlow, B.sky.sunGlow, f, skyUniforms.uGlow.value);
    mixHex(A.fog.color, B.fog.color, f, scene.fog.color);
    if (!scene.background) scene.background = new THREE.Color();
    scene.background.copy(skyUniforms.uHor.value);
    scene.fog.near = L(A.fog.near, B.fog.near); scene.fog.far = L(A.fog.far, B.fog.far);
    const elev = L(A.sun.elev, B.sun.elev), az = L(A.sun.azim, B.sun.azim);
    sunDir.set(Math.cos(elev) * Math.cos(az), Math.sin(elev), Math.cos(elev) * Math.sin(az));
    skyUniforms.uSun.value.copy(sunDir);
    mixHex(A.sun.color, B.sun.color, f, sun.color); sun.intensity = L(A.sun.intensity, B.sun.intensity);
    mixHex(A.hemi.sky, B.hemi.sky, f, hemi.color); mixHex(A.hemi.ground, B.hemi.ground, f, hemi.groundColor); hemi.intensity = L(A.hemi.intensity, B.hemi.intensity);
    for (const k of ['pine', 'birch', 'oak', 'rowan']) if (treeMats[k]) mixHex(A.trees[k], B.trees[k], f, treeMats[k].color);
    if (treeMats.pine) treeMats.pine.color.lerp(tmpA.set(SNOW_COLOR), seasonUniforms.uSnowAmt.value * 0.45 * (seasonUniforms.uSnowLine.value < 50 ? 1 : 0));
    leafUniform.value = L(A.trees.leaf, B.trees.leaf);
    mixHex(A.water.deep, B.water.deep, f, waterUniforms.uDeep.value);
    mixHex(A.water.shallow, B.water.shallow, f, waterUniforms.uShallow.value);
    mixHex(A.water.loch, B.water.loch, f, waterUniforms.uLochCol.value);
    waterUniforms.uSky.value.copy(skyUniforms.uHor.value);
    waterUniforms.uSunDir.value.copy(sunDir); waterUniforms.uSunCol.value.copy(sun.color);
    const ice = smooth(0.75, 0.95, seasonUniforms.uSnowAmt.value * (seasonUniforms.uSnowLine.value < 50 ? 1 : 0));
    waterUniforms.uIce.value = ice; frozen = ice > 0.6;
    roadMaterials.tarmac.color.copy(tarmacBase).lerp(tarmacWinter, ice * 0.7);
    roadMaterials.gravel.color.copy(tarmacBase).lerp(new THREE.Color(ROADS.gravel.winterBase), ice * 0.6);
    castleWin.emissiveIntensity = L(A.sun.elev < 0.35 ? 1.2 : 0, B.sun.elev < 0.35 ? 1.2 : 0);
    cloudMat.color.copy(skyUniforms.uHor.value).lerp(tmpA.set('#ffffff'), 0.6);
    // weather
    const wA = A.weather, wB = B.weather;
    const amtA = 1 - f, amtB = f;
    const w = amtA >= amtB ? wA : wB;
    const amt = (wA === wB ? 1 : Math.abs(amtA - amtB));
    const look = { snow: ['#ffffff', '#e8eef8', 1.6, 2.6], leaves: ['#d0782a', '#e8b23a', 1.1, 4.0], blossom: ['#f7dbe4', '#ffffff', 0.7, 1.1], none: ['#fff', '#fff', 1, 0] }[w];
    weather.uniforms.uColor.value.set(look[0]); weather.uniforms.uColor2.value.set(look[1]);
    weather.uniforms.uFall.value = look[2]; weather.uniforms.uSize.value = look[3];
    weather.uniforms.uAmt.value = w === 'none' ? 0 : (w === 'snow' ? 0.9 : w === 'leaves' ? 0.22 : 0.1) * amt;
    renderer.toneMappingExposure = L(A.exposure, B.exposure);
  }

  function update(dt, focus, camera) {
    waterUniforms.uTime.value += dt;
    sun.position.copy(focus).addScaledVector(sunDir, 300);
    sun.target.position.copy(focus);
    sky.position.copy(camera.position);
    weather.uniforms.uCam.value.copy(camera.position);
    if (lighthouseLamp) lighthouseLamp.rotation.y += dt * 1.5;
  }

  return { group, applySeason, update, isFrozen: () => frozen };
}

// Minimap image: shaded relief, water and roads
export function drawMap(canvas) {
  const S = canvas.width; const g = canvas.getContext('2d');
  const img = g.createImageData(S, S);
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
    const wx = -HALF + (x + 0.5) / S * SIZE, wz = -HALF + (y + 0.5) / S * SIZE;
    const h = groundRaw(wx, wz);
    const hx = groundRaw(wx + 8, wz) - h;
    let r, gg, b;
    if (h < SEA + 0.5 || (inLoch(wx, wz) && h < LOCH.level)) { r = 46; gg = 82; b = 108; }
    else {
      const t = clamp(h / 380, 0, 1);
      r = 70 + t * 110; gg = 96 + t * 80; b = 60 + t * 110;
      const sh = clamp(1 - hx * 0.08, 0.6, 1.3); r *= sh; gg *= sh; b *= sh;
    }
    const k = (y * S + x) * 4; img.data[k] = r; img.data[k + 1] = gg; img.data[k + 2] = b; img.data[k + 3] = 255;
  }
  g.putImageData(img, 0, 0);
  for (const r of roads) {
    g.strokeStyle = r.surface === 'tarmac' ? '#f3efe2' : '#d9b27a'; g.lineWidth = r.surface === 'tarmac' ? 2.2 : 1.6;
    g.beginPath();
    for (let i = 0; i < r.n; i += 3) { const x = (r.xs[i] + HALF) / SIZE * S, y = (r.zs[i] + HALF) / SIZE * S; i ? g.lineTo(x, y) : g.moveTo(x, y); }
    if (r.closed) g.closePath();
    g.stroke();
  }
}
