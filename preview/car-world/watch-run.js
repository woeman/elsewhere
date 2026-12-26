// Watch me play: the driver, the cameras and the runs. Only loaded with ?watch=1.
// The driver holds the shared virtual controller (../shared/watch.js), so the game's own steering,
// tyres and gravity do the driving. It reads the road ahead the way a person does: pick a line,
// brake for the bend, throw the back out if the bend deserves it, and catch it.
import * as THREE from 'three';
import { roads, roadAt, ground, groundRaw, normalAt, collidersNear, ACTIVITIES, coastZ, HALF } from './world.js';
import { byId } from './catalog.js';
import { clamp, lerp, smooth, makeNoise } from './noise.js';
import { makeShow } from './watch-show.js';
import { RUNS } from './watch-runs.js';

const W = window.Watch, NZ = makeNoise(41), V = () => new THREE.Vector3();
const wrap = (a) => Math.atan2(Math.sin(a), Math.cos(a));
const ease = (c, t, r, dt) => c + (t - c) * (1 - Math.exp(-r * dt));
const SURF = { tarmac: 1, gravel: 0.8, ice: 0.4 };
const roadBy = (id) => roads.find((r) => r.id === id);
let G = null, show = null, slow = 1, slowTo = 1, run = null;

// ---------------------------------------------------------------------------------------------
// A path: bits of road joined up, with a racing line and a speed for every few metres
// ---------------------------------------------------------------------------------------------
const GAP = 4;
const TP = { kick: 1.1, kickSpin: 0.259, up: 0.053, spin: 0.579, pull: 2.72, bite: 0.4, foot: 0.36, footB: 1.7, footV: 0.12, hbS: 0.8, over: 0.114, re: 0.27, slow: 0.86, stop: 0.5, tight: 0.7, wideG: 0.088, wideV: 0.906 }; // the drift hands, tuned by trying a few hundred of each
function makePath(leg, spec, winter) {
  const raw = [];
  const add = (x, z, half, s) => { const l = raw[raw.length - 1]; if (!l || Math.hypot(x - l.x, z - l.z) > 0.5) raw.push({ x, z, half, s }); };
  for (const bit of leg.path) {
    if (Array.isArray(bit[0])) { // free ground: points joined by a smooth curve
      const c = new THREE.CatmullRomCurve3(bit.map((p) => new THREE.Vector3(p[0], 0, p[1])), false, 'centripetal'); const n = Math.round(c.getLength() / 2);
      for (const p of c.getSpacedPoints(n)) add(p.x, p.z, leg.half || 12, 'ice'); continue;
    }
    const [id, a, b] = bit, r = roadBy(id), i0 = Math.round(a * (r.n - 1)), i1 = Math.round(b * (r.n - 1)), d = i1 > i0 ? 1 : -1;
    for (let i = i0; i !== i1 + d; i += d) { const j = r.closed ? ((i % r.n) + r.n) % r.n : clamp(i, 0, r.n - 1); add(r.xs[j], r.zs[j], r.half, r.surface); }
  }
  // even steps
  const P = [raw[0]]; let carry = 0;
  for (let i = 1; i < raw.length; i++) { const a = raw[i - 1], b = raw[i]; const L = Math.hypot(b.x - a.x, b.z - a.z); let t = GAP - carry; while (t <= L) { const k = t / L; P.push({ x: lerp(a.x, b.x, k), z: lerp(a.z, b.z, k), half: b.half, s: b.s }); t += GAP; } carry = L - (t - GAP); }
  const n = P.length, o = new Float32Array(n), nx = new Float32Array(n), nz = new Float32Array(n);
  for (let i = 0; i < n; i++) { const a = P[Math.max(0, i - 1)], b = P[Math.min(n - 1, i + 1)]; const L = Math.hypot(b.x - a.x, b.z - a.z) || 1; nx[i] = (b.z - a.z) / L; nz[i] = -(b.x - a.x) / L; } // n points left of travel's right hand... sign only matters to itself
  const X = (i) => P[i].x + nx[i] * o[i], Z = (i) => P[i].z + nz[i] * o[i];
  const line = leg.line ?? 0.75;
  for (let it = 0; it < 260; it++) for (let i = 2; i < n - 2; i++) {
    const mx = (4 * (X(i - 1) + X(i + 1)) - (X(i - 2) + X(i + 2))) / 6, mz = (4 * (Z(i - 1) + Z(i + 1)) - (Z(i - 2) + Z(i + 2))) / 6;
    const lim = Math.max(0, P[i].half - 1.35) * line; o[i] = clamp(o[i] + ((mx - X(i)) * nx[i] + (mz - Z(i)) * nz[i]) * 0.7, -lim, lim);
  }
  const path = { n, winter, ice: P.map((p) => p.s === 'ice'), x: new Float32Array(n), z: new Float32Array(n), k: new Float32Array(n), v: new Float32Array(n), half: new Float32Array(n), crest: [], cx: new Float32Array(n), cz: new Float32Array(n) };
  for (let i = 0; i < n; i++) { path.x[i] = X(i); path.z[i] = Z(i); path.half[i] = P[i].half; path.cx[i] = P[i].x; path.cz[i] = P[i].z; }
  for (let i = 0; i < n; i++) { const a = Math.max(0, i - 3), b = Math.min(n - 1, i + 3); const h0 = Math.atan2(path.x[i] - path.x[a], path.z[i] - path.z[a]), h1 = Math.atan2(path.x[b] - path.x[i], path.z[b] - path.z[i]); const L = Math.hypot(path.x[b] - path.x[a], path.z[b] - path.z[a]) / 2 || 1; path.k[i] = a === i || b === i ? 0 : wrap(h1 - h0) / L; }
  for (const a of ACTIVITIES) if (a.kind === 'danger') { const r = a.r, x = r.xs[a.crestI], z = r.zs[a.crestI]; for (let i = 0; i < n; i++) if (Math.hypot(P[i].x - x, P[i].z - z) < GAP * 0.75) { path.crest.push(i); break; } }
  const pace = leg.pace ?? 0.85, top = (leg.top ?? 200) / 2.237;
  const grip = (s) => 1.25 * (SURF[s] || 0.8) * (s === 'tarmac' ? spec.grip * (1 - winter * 0.22) : spec.dirtGrip * (1 - winter * 0.12)) * 11 * (1.02 - spec.slide * 0.26);
  for (let i = 0; i < n; i++) path.v[i] = Math.min(top, Math.sqrt(grip(P[i].s) * 0.92 / Math.max(1e-3, Math.abs(path.k[i]))) * pace * (leg.drift && Math.abs(path.k[i]) > 1 / 90 ? TP.slow * (1 - TP.tight * clamp(Math.abs(path.k[i]) - 0.02, 0, 0.05) * 5) : 1));
  for (const i of path.crest) for (let q = Math.max(0, i - 4); q < Math.min(n, i + 3); q++) path.v[q] = Math.min(path.v[q], leg.leap ?? (P[i].s === 'gravel' ? 19 : 38));
  const back = () => { for (let i = n - 2; i >= 0; i--) path.v[i] = Math.min(path.v[i], Math.sqrt(path.v[i + 1] ** 2 + 2 * grip(P[i].s) * TP.stop * pace * GAP)); };
  // where the road drops away the car flies: fine on a straight, but never into a bend
  const y = path.y = new Float32Array(n), fr = winter > 0.5; for (let i = 0; i < n; i++) y[i] = ground(path.x[i], path.z[i], fr).y;
  path.free = path.v.slice(); path.hops = []; back(); const MU = 11; const fly = (i, v) => { const s = (y[i] - y[Math.max(0, i - 2)]) / (Math.min(i, 2) * GAP || 1); for (let j = i + 1; j < n; j++) { const d = (j - i) * GAP; if (y[i] + s * d - MU * d * d * (1 + s * s) / (2 * v * v) <= y[j] - (j < i + 3 ? 0.02 : 0.1)) return j; } return n - 1; };
  for (let i = 3; i < n - 3; i++) { for (let q = 0; q < 24; q++) { const v = path.v[i], j = fly(i, v), L = (j - i) * GAP; if (L < 9 || path.crest.some((c) => Math.abs(c - i) < 5)) break; let k = 0; for (let a = i; a < Math.min(n, j + 9); a++) k = Math.max(k, Math.abs(path.k[a])); const land = Math.min(...path.v.subarray(j, Math.min(n, j + 7)));
    if (0.5 * k * L * L < 1.1 && v < land * 1.12 && L < 34) break; path.v[i] = v * 0.95; } }
  back(); for (let i = 3; i < n - 3; i++) { const L = (fly(i, path.v[i]) - i) * GAP; if (L > 14 && (!path.hops.length || i - path.hops[path.hops.length - 1] > 12)) path.hops.push(i); }
  return path;
}

// ---------------------------------------------------------------------------------------------
// The driver
// ---------------------------------------------------------------------------------------------
const D = { i: 0, off: 0, edge: 0, slide: 0, hb: 0, flickT: 0, side: 1, aim: 0, slipT: 9, stuck: 0, coolT: 0, steer: 0, thr: 0, brk: 0, wob: 0, wobTo: 0, wobT: 8 };
function setStick(s) { const a = Math.abs(clamp(s, -1, 1)); W.stick(a < 0.004 ? 0 : Math.sign(s) * (Math.pow(a, 1 / 1.4) * 0.88 + 0.12), 0); }
function drive(dt, t) {
  const car = G.car, path = run.path, p = car.pos, v = car.speed, leg = run.leg; if (dt <= 0) return;
  // where am I on the line
  let best = 1e9, bi = D.i; for (let i = Math.max(0, D.i - 3); i < Math.min(path.n, D.i + 14); i++) { const d = (path.x[i] - p.x) ** 2 + (path.z[i] - p.z) ** 2; if (d < best) { best = d; bi = i; } } D.i = bi; D.off = Math.sqrt(best);
  const at = (m) => Math.min(path.n - 1, bi + Math.round(m / GAP));
  // a person's line is never perfect: a slow drift about it, and now and then a bend taken too wide
  D.wobT -= dt; if (D.wobT < 0) { D.wobT = 9 + W.rnd() * 14; D.wobTo = (W.rnd() < 0.5 ? -1 : 1) * (0.7 + W.rnd() * 0.9) * (leg.loose ?? 1) * clamp(16 / Math.max(v, 1), 0.3, 1); } D.wobTo *= Math.exp(-dt * 0.5); D.wob = ease(D.wob, D.wobTo, 1.2, dt);
  const look = clamp(5.5 + v * 0.44 + v * v * 0.011, 7, 46), ti = at(look), tn = at(look + 8); const hx = path.x[tn] - path.x[ti], hz = path.z[tn] - path.z[ti], hl = Math.hypot(hx, hz) || 1;
  const wander = NZ.n2(t * 0.22, 3.1) * 0.45 + D.wob; const tx = path.x[ti] + hz / hl * wander, tz = path.z[ti] - hx / hl * wander;
  const head = car.heading(), want = Math.atan2(tx - p.x, tz - p.z), dist = Math.max(4, Math.hypot(tx - p.x, tz - p.z));
  const maxSteer = (car.spec.lock ?? 0.62) / (1 + v / 14) + (car.spec.lockMin ?? 0.06), wb = car.model.wheelbase, yaw = car.w.y, slip = car.drift; // slip: + when the nose points further left than it's going
  const u = Math.max(v, 3), course = v > 3 ? head - slip : head, turn = clamp(2 * u * Math.sin(wrap(want - course)) / dist * 1.06, -2.2, 2.2); // how fast the way it's going has to swing
  // the bend ahead
  const gravel = car.wheels[2].surface !== 'tarmac', kMin = gravel ? 1 / 95 : 1 / 100; let kPeak = 0, kAt = 1e9; for (let i = at(2); i <= at(8 + v * 0.95); i++) { const a = Math.abs(path.k[i]); if (a > Math.abs(kPeak)) kPeak = path.k[i]; if (a > kMin && kAt > 1e8) kAt = i; }
  const drift = leg.drift ?? 0, thc = Math.atan2(path.cx[at(4)] - path.cx[Math.max(0, bi - 1)], path.cz[at(4)] - path.cz[Math.max(0, bi - 1)]), wide = D.edge = Math.abs((p.x - path.cx[bi]) * Math.cos(thc) - (p.z - path.cz[bi]) * Math.sin(thc)) - path.half[bi], sp = car.spec;
  const cap = 13.75 * (gravel ? 0.8 * sp.dirtGrip : sp.grip) * (1 - path.winter * 0.2) * (path.ice[bi] ? 0.4 : 1), lat = clamp(turn * v / cap, -1, 1); // cap: sideways m/s2 the tyres can give
  D.coolT -= dt; const near = (kAt - bi) * GAP < 4 + v * (gravel ? 0.6 : 0.5);
  if (!D.slide && drift > 0 && D.coolT < 0 && Math.abs(kPeak) > kMin * 1.12 && Math.sign(path.k[kAt] || 0) === Math.sign(kPeak) && near && v > 9 && v < path.v[bi] * 1.12 && car.grounded === 4 && wide < 0) { D.slide = 1; D.side = Math.sign(kPeak); D.flickT = 0; D.slideT = 0; }
  let vt = path.v[at(2 + v * 0.12)], thr, brk = 0, hb = false, goal = 0; const e0 = vt - v;
  if (D.slide) {
    D.flickT += dt; D.slideT += dt; const beta = D.side * slip, spin = D.side * (yaw - turn), soon = beta + spin * TP.spin;
    const kn = Math.abs(path.k[at(v * 0.25)]), out = Math.abs(kPeak) < kMin * 0.85 || Math.sign(kPeak) !== D.side; goal = out ? 0 : Math.min(drift * clamp(0.26 + Math.max(kn, Math.abs(kPeak) * 0.7) * 11, 0.34, 0.66), maxSteer + TP.up);
    if (D.slide === 1) { hb = v > 8; if (beta + spin * TP.kickSpin > goal * TP.kick || D.flickT > 0.9) { D.slide = 2; D.flickT = 0; } }
    else if (!out && soon < goal * TP.re && v > 9 && D.flickT > 0.5) { D.slide = 1; D.flickT = 0; } // it gripped up: pull it round again
    const th = Math.atan2(path.x[at(6)] - path.x[bi], path.z[at(6)] - path.z[bi]), out2 = clamp(-D.side * ((p.x - path.x[bi]) * Math.cos(th) - (p.z - path.z[bi]) * Math.sin(th)), -2, 3); goal *= 1 - TP.wideG * Math.max(0, out2); // running wide: less angle, less speed
    // the angle is held with the right foot
    thr = clamp(TP.foot + (goal - soon) * TP.footB + (e0 - out2 * TP.wideV) * TP.footV, 0, 1); if (soon > goal + TP.over) thr = 0; if (out) thr = clamp(0.3 + e0 * 0.1, 0, 0.7); if (e0 < -1.5) { thr = 0; if (beta < 0.16) brk = clamp((-e0 - 1.5) * 0.12, 0, 0.5); }
    if (hb) thr = Math.min(thr, 0.35);
    if (out && Math.abs(slip) < 0.12 || v < 4.5 || wide > 2.5) { D.slide = 0; D.coolT = 0.35; }
    goal *= D.side;
  } else {
    const spare = Math.sqrt(Math.max(0, 1 - lat * lat)), most = clamp((spare * 0.85 + 0.12) * cap * 0.5 * sp.mass / (car.Fmax * Math.max(0.5, sp.drive)), 0.08, 1); // no more throttle than the back tyres have left
    thr = e0 > 0 ? (1 - 0.7 * smooth(0.04, 0.14, Math.abs(slip))) * Math.min(most, clamp(0.25 + e0 * 0.3, 0, 1)) : 0; brk = e0 < -0.8 ? clamp(-e0 * 0.16, 0, 0.9) * (0.35 + 0.65 * spare) : 0; if (Math.abs(slip) > 0.2) { thr *= 0.2; brk *= 0.5; }
  }
  // front wheels: where the front of the car is going, plus the bite needed to swing it as wanted
  const loose = smooth(0.1, 0.22, Math.abs(slip)), wantYaw = turn + (goal + (goal ? 0 : -0) - slip) * (D.slide ? TP.pull : 2.2 * loose);
  const bite = clamp(0.14 * 0.637 * Math.asin(lat) * (D.slide ? 0.8 : 1) + (wantYaw - yaw) * (D.slide ? TP.bite : 0.34), -0.2, 0.2); let delta = -slip + Math.atan(wb * 0.5 * yaw / u) + bite; if (!D.slide && loose < 1) delta = lerp(Math.atan(wb * turn / u) * 1.15 + clamp((turn - yaw) * 0.05, -0.06, 0.06), delta, loose); if (hb) delta = D.side * maxSteer * TP.hbS;
  if (car.grounded < 2) { delta = 0; hb = false; brk = 0; thr = 0.4; }
  // soft hands: the stick moves like a thumb
  const s = clamp(-delta / maxSteer, -1, 1); D.steer = ease(D.steer, s, D.slide || Math.abs(slip) > 0.14 ? 26 : 12, dt); D.thr = ease(D.thr, thr, 9, dt); D.brk = ease(D.brk, brk, 12, dt);
  setStick(D.steer); W.press(W.B.RT, D.thr > 0.03 ? D.thr : 0); W.press(W.B.LT, D.brk > 0.04 && D.thr < 0.3 ? D.brk : 0); W.press(W.B.A, hb ? 1 : 0); D.hbOn = hb;
  // trouble: off the road or going nowhere
  const lost = D.edge > 9 || v < 1.2 || car.upsideT > 1 || car.inWater > 0.6; D.stuck = lost ? D.stuck + dt : Math.max(0, D.stuck - dt * 2);
}

// ---------------------------------------------------------------------------------------------
// The cameras
// ---------------------------------------------------------------------------------------------
const K = { name: '', t: 0, len: 5, side: 1, yaw: 0, look: V(), pos: V(), at: V(), fov: 50, seed: 0, data: null, prev: '', wide: false, inside: false, rush: 0, cut: true, aimY: 0.7 };
const v1 = V(), v2 = V(), v3 = V(), UP = new THREE.Vector3(0, 1, 0);
const SHOTS = {
  chase: { pace: [4, 8], go(c, b) { b(-5.6 - c.speed * 0.02, 1.35, Math.sin(K.t * 0.5 + K.seed) * 0.9, 3, 0.95); K.fov = 58 + Math.min(12, c.speed * 0.2); K.rush = c.speed / 70; } },
  low: { pace: [3, 5.5], go(c, b) { b(-3.9, 0.42, K.side * 1.55, 6, 0.75, K.side * 0.5); K.fov = 60; K.rush = c.speed / 60; } },
  wheel: { pace: [2.6, 4], go(c, b) { b(-1.55, 0.40, K.side * 1.62, 2.6, 0.42, K.side * 0.72, true); K.fov = 50; K.rush = c.speed / 90; } },
  front: { pace: [3, 5], go(c, b) { b(5.0 + K.t * 0.15, 0.62, K.side * (2.6 - K.t * 0.12), 0.3, 0.72); K.fov = 42; } },
  side: { pace: [3.5, 6], go(c, b) { b(1.7 - K.t * 0.55, 0.85, K.side * 5.6, 0.35 - K.t * 0.05, 0.72); K.fov = 43; } },
  lead: { pace: [3.5, 6], go(c, b) { b(9.5 - K.t * 0.35, 0.95 + K.t * 0.05, K.side * 1.5 + Math.sin(K.t * 0.7) * 0.6, 0, 0.7); K.fov = 34; } },
  drone: { pace: [4.5, 8], go(c, b) { const u = K.t / K.len; b(-13 + u * 7, 6.2 - u * 3.2, K.side * lerp(6, -3, smooth(0, 1, u)), 4, 0.6); K.fov = 56; K.rush = c.speed / 120; } },
  heli: { pace: [5, 9], go(c, b) { const a = K.seed + K.t * 0.10; const lo = Math.sin(K.seed * 5) > -0.2; orbit(c, a, lo ? 46 : 38, lo ? 9.5 : 20, 34); if (lo) K.at.y += 3.2; K.wide = true; } },
  top: { pace: [2.8, 4.2], go(c) { const p = c.model.group.position; K.pos.set(p.x - Math.sin(K.yaw) * 2, p.y + 19 - K.t * 0.8, p.z - Math.cos(K.yaw) * 2); K.at.set(p.x + Math.sin(K.yaw) * 1.5, p.y, p.z + Math.cos(K.yaw) * 1.5); K.fov = 44; } },
  bonnet: { pace: [3, 5], go(c, b) { v1.set(0, 1.2, 0.5).applyQuaternion(c.q).add(c.model.group.position); K.pos.copy(v1); v2.set(0, 1.02, 14).applyQuaternion(c.q).add(c.model.group.position); K.at.copy(v2); K.fov = 66; K.inside = true; K.rush = c.speed / 55; } },
  close: { pace: [3.5, 6], go(c, b) { const a = K.seed + K.t * 0.16; orbit(c, c.heading() + a * K.side + 0.5, 4.7, 1.05, 40); } },
  track: { pace: [4, 9], pick: () => trackside(2.4, false), go(c) { trackCam(c, 4.6); } },
  far: { pace: [5, 10], pick: () => trackside(3.4, true), go(c) { trackCam(c, 15); K.wide = true; } },
  crest: { pace: [2, 9], pick: crestSpot, go(c) { trackCam(c, 6.5); const p = c.model.group.position, k = smooth(9, 1, Math.hypot(p.x - K.data.lip.x, p.z - K.data.lip.z)), past = run.path.crest.find((i) => i > D.i) !== K.data.c; if (!past) { K.at.lerp(K.data.lip, 1 - k); K.fov = lerp(46, K.fov, k); } } },
};
function orbit(c, a, r, h, fov) { const p = c.model.group.position; K.pos.set(p.x + Math.sin(a) * r, p.y + h, p.z + Math.cos(a) * r); K.at.set(p.x, p.y + 0.6, p.z); K.fov = fov; }
function trackCam(c, wide) { K.pos.copy(K.data.pos); const p = c.model.group.position; v1.set(p.x, p.y + 0.55, p.z).addScaledVector(c.vel, 0.10); K.at.copy(v1); const d = K.pos.distanceTo(p); K.fov = ease(K.fov, clamp(2 * Math.atan(wide / 2 / d) * 57.3, 13, 52), K.t < 0.05 ? 1e3 : 5, W.dt); if (d < K.data.near) K.data.near = d; else if (d > K.data.near + 26 && K.t > 2) K.len = 0; }
function clearSpot(x, y, z, r) { for (const c of collidersNear(x, z, cols)) if (Math.hypot(c.x - x, c.z - z) < c.r + (c.kind === 'tree' ? r + 1.6 : r * 0.7)) return false; return true; }
const cols = [];
function sees(x, y, z, px, py, pz) { const L = Math.hypot(px - x, pz - z), n = Math.min(24, Math.ceil(L / 3)); for (let i = 1; i < n; i++) { const k = i / n, sx = lerp(x, px, k), sz = lerp(z, pz, k), sy = lerp(y, py, k); if (groundRaw(sx, sz) > sy - 0.12) return false; if (i % 2 && L * (1 - k) > 4) for (const c of collidersNear(sx, sz, cols)) if (c.kind !== 'animal' && c.kind !== 'wall' && Math.hypot(c.x - sx, c.z - sz) < c.r + (c.kind === 'tree' ? 1.7 : 0.4)) return false; } return true; }
function trackside(secs, far) { // somewhere ahead with a clean view of the car coming and going
  const car = G.car, path = run.path, v = Math.max(8, car.speed); const m = v * secs + (far ? 25 : 8);
  for (let tries = 0; tries < 26; tries++) {
    const i = Math.min(path.n - 8, D.i + Math.round(m * (0.6 + W.rnd() * 0.45) / GAP)); if (i < D.i + 5) return null; const j = i + 1;
    const hx = path.cx[j] - path.cx[i], hz = path.cz[j] - path.cz[i], hl = Math.hypot(hx, hz) || 1; let sd = W.rnd() < 0.5 ? 1 : -1; if (Math.abs(path.k[i]) > 0.008 && W.rnd() < 0.65) sd = -Math.sign(path.k[i]); // outside of the bend: the car comes at you
    const off = far ? 24 + W.rnd() * 46 : path.half[i] + 1.6 + W.rnd() * 2.6; let x = path.cx[i] + hz / hl * off * sd, z = path.cz[i] - hx / hl * off * sd;
    if (far && run.leg.see && tries < 20) { const [lx, lz] = run.leg.see, dx = path.cx[i] - lx, dz = path.cz[i] - lz, dl = Math.hypot(dx, dz) || 1; if (Math.abs(dx * hx + dz * hz) / dl / hl < 0.8) { const o2 = off * 0.8 + 6; x = path.cx[i] + dx / dl * o2; z = path.cz[i] + dz / dl * o2; } } // stand so the castle (or the light) is behind the car
    if (Math.abs(x) > HALF - 30 || Math.abs(z) > HALF - 30 || z > coastZ(x) - 3) continue; const gy = Math.max(groundRaw(x, z), ground(x, z).y); const y = gy + (far ? 2 + W.rnd() * 7 : 0.75 + W.rnd() * 1.3);
    if (!clearSpot(x, y, z, 1.3)) continue; let ok = 0; const pts = far ? [-0.7, -0.3, 0, 0.5, 1.1] : [-0.9, -0.6, -0.3, 0, 0.35];
    for (const q of pts) { const e = clamp(i + Math.round(q * m / GAP), 0, path.n - 1); const yy = ground(path.x[e], path.z[e]).y + 0.8; if (sees(x, y, z, path.x[e], yy, path.z[e])) ok++; }
    if (ok < pts.length) continue; return { pos: new THREE.Vector3(x, y, z), near: 1e9 };
  }
  return null;
}
function crestSpot() { const path = run.path, c = path.crest.find((i) => i > D.i); if (c == null) return null; const i = Math.min(path.n - 2, c + 6), j = i + 1; const hx = path.cx[j] - path.cx[i], hz = path.cz[j] - path.cz[i], hl = Math.hypot(hx, hz) || 1;
  for (const sd of (W.rnd() < 0.5 ? [1, -1] : [-1, 1])) for (const [f, o] of [[8, 1.6], [10, 1.8], [6, 1.8], [12, 2.2]]) { const e = Math.min(path.n - 1, c + f), off = path.half[e] + o; const x = path.cx[e] + hz / hl * off * sd, z = path.cz[e] - hx / hl * off * sd; const y = ground(x, z).y + 0.55, lip = new THREE.Vector3(path.cx[c], path.y[c] + 1.1, path.cz[c]); if (clearSpot(x, y, z, 1) && sees(x, y, z, lip.x, lip.y, lip.z)) return { pos: new THREE.Vector3(x, y, z), near: 1e9, lip, c }; } return null; }

function pickShot(first) {
  const car = G.car, leg = run.leg, mix = leg.shots || run.ch.shots || RUNS.shots.quick, sliding = D.slide || Math.abs(car.drift) > 0.3;
  const crest = run.path.crest.find((i) => i > D.i), toCrest = crest == null ? 1e9 : (crest - D.i) * GAP;
  let name = null, data = null;
  if (toCrest < 14 + car.speed * 1.25 && toCrest > 12 && K.name !== 'crest') { data = crestSpot(); if (data) name = 'crest'; }
  if (!name && first && leg.open) name = leg.open;
  for (let tries = 0; !name && tries < 24; tries++) {
    const list = sliding && W.rnd() < 0.7 ? ['side', 'lead', 'top', 'drone', 'front', 'track', 'chase'].filter((s) => mix.includes(s)) : mix; const pickd = (list.length ? list : mix)[Math.floor(W.rnd() * (list.length || mix.length))];
    if (pickd === K.name || (pickd === K.prev && W.rnd() < 0.8)) continue; if (pickd === 'bonnet' && car.speed < 14) continue;
    if (SHOTS[pickd].pick) { data = SHOTS[pickd].pick(); if (!data) continue; } name = pickd;
  }
  name = name || 'chase'; if (SHOTS[name].pick && !data) { data = SHOTS[name].pick(); if (!data) name = 'chase'; }
  const s = SHOTS[name], q = leg.rhythm ?? run.ch.rhythm ?? 1; K.prev = K.name; K.name = name; K.t = 0; K.len = lerp(s.pace[0], s.pace[1], W.rnd()) * q; if (name === 'crest') K.len = 9; K.side = W.rnd() < 0.5 ? -1 : 1; K.seed = W.rnd() * 6.28; K.data = data; K.cut = true; K.lift = 0;
  if (toCrest < 1e8 && name !== 'crest') K.len = Math.min(K.len, Math.max(1.5, (toCrest - 10 - car.speed * 1.1) / Math.max(8, car.speed))); // be free in time for the jump
}
function shoot(dt) {
  const car = G.car, cam = G.camera, real = W.dt; K.t += dt > 0 ? Math.max(dt, real * 0.45) : 0;
  const jumped = car.air > 0.1; if (K.t > K.len && !(jumped && slow < 0.8) && !(K.name === 'crest' && K.t < 9 && K.data && K.data.near > 24)) pickShot(false);
  // the way the car is going, smoothed: a slide shows as the car turning inside the picture
  const vh = car.speed > 3 ? Math.atan2(car.vel.x, car.vel.z) : car.heading(), mixed = car.heading() + wrap(vh - car.heading()) * 0.75; if (K.cut) K.yaw = mixed; K.yaw += wrap(mixed - K.yaw) * (1 - Math.exp(-dt * 5.5));
  K.wide = K.inside = false; K.rush = 0; const g = car.model.group.position, sy = Math.sin(K.yaw), cy = Math.cos(K.yaw);
  const b = (back, up, sd, ahead, aimUp, aimSide = 0, body = false) => { const s = body ? Math.sin(car.heading()) : sy, c = body ? Math.cos(car.heading()) : cy; K.pos.set(g.x + s * back + c * sd, g.y + up, g.z + c * back - s * sd); K.at.set(g.x + s * ahead + c * aimSide, g.y + aimUp, g.z + c * ahead - s * aimSide); };
  SHOTS[K.name].go(car, b);
  // never in the ground, never behind a bank
  if (!K.data && !K.inside) { const floor = ground(K.pos.x, K.pos.z, G.world.isFrozen()).y + (K.name === 'low' || K.name === 'wheel' ? 0.24 : 0.42); if (K.pos.y < floor) K.pos.y = floor; let up = 0; for (let i = 1; i < 6; i++) { const k = i / 6, x = lerp(K.pos.x, g.x, k), z = lerp(K.pos.z, g.z, k), need = groundRaw(x, z) + 0.2 - lerp(K.pos.y, g.y + 0.7, k); if (need > 0) up = Math.max(up, need / (1 - k)); } K.lift = K.cut ? up : ease(K.lift || 0, up, 6, dt); K.pos.y += Math.min(8, K.lift); }
  // a held camera breathes; a mounted one shakes with the road
  const n = (a) => NZ.n2(show ? performance.now() * 0.0011 * a : 0, a * 7.7 + K.seed), hand = K.data ? 0.0035 : K.inside ? 0.002 : 0.012, rough = car.grounded && car.wheels[2].surface !== 'tarmac' ? 0.012 : 0.004, sh = K.inside || K.name === 'low' || K.name === 'wheel' ? rough * Math.min(1.4, car.speed / 22) * Math.min(1, slow * 1.2) : 0;
  const dd = K.pos.distanceTo(K.at); K.at.x += n(1) * hand * dd; K.at.y += n(1.3) * hand * dd * 0.7; K.pos.x += n(9) * sh; K.pos.y += n(11) * sh;
  cam.position.copy(K.pos); cam.up.copy(UP); if (K.inside) cam.up.set(0, 1, 0).applyQuaternion(car.q).lerp(UP, 0.45).normalize(); if (K.name === 'top') cam.up.set(sy, 0, cy);
  cam.lookAt(K.at); if (K.name === 'chase' || K.name === 'drone') cam.rotateZ(clamp(-car.w.y * 0.035, -0.06, 0.06));
  const asp = cam.aspect, f = Math.tan(K.fov / 114.6) * clamp(1.45 / asp, 1, 1.75); cam.fov = Math.atan(f) * 114.6; cam.near = K.name === 'wheel' || K.name === 'low' ? 0.12 : 0.3; cam.updateProjectionMatrix(); cam.updateMatrixWorld(); K.cut = false;
  if (G.driver) G.driver.root.visible = !K.inside;
}

// ---------------------------------------------------------------------------------------------
// Chapters
// ---------------------------------------------------------------------------------------------
function winterOf() { return clamp(G.world.isFrozen() ? 1 : 0, 0, 1); }
function startLeg(ch, n) {
  const leg = { ...ch, ...ch.legs[n] }; const id = leg.car; const old = G.car, sameCar = old && old.spec.id === id && !leg.fresh; run = { ch, n, leg, t: 0, path: null, moved: false };
  if (!sameCar) { G.startDrive(id); old?.model.group.traverse((o) => { if (o.isMesh) { o.geometry.dispose(); for (const m of [].concat(o.material)) { m.map?.dispose(); m.dispose(); } } }); }
  G.car.spec = { ...byId[id], ...(leg.drift ? { lock: 0.95, lockMin: 0.18, hold: 0.8 } : { lock: 0.7, lockMin: 0.12, hold: 0.8 }) };
  show.polish(G.car);
  const T = leg.season ?? 1.2; G.state.seasonT = T; G.state.seasonTarget = null; G.world.applySeason(T);
  const car = G.car, path = run.path = makePath(leg, byId[id], winterOf()); const s = leg.start || 3, h = Math.atan2(path.x[s + 2] - path.x[s], path.z[s + 2] - path.z[s]);
  car.place(path.x[s], ground(path.x[s], path.z[s], G.world.isFrozen()).y - 0.35, path.z[s], h); const v0 = Math.min(path.v[s], leg.v0 ?? 16); car.vel.set(Math.sin(h) * v0, 0, Math.cos(h) * v0); car.speed = v0; car.reverse = false; car.air = 0;
  Object.assign(D, { i: s, off: 0, slide: 0, stuck: 0, coolT: 1, steer: 0, thr: 0.6, brk: 0, wob: 0, wobTo: 0, wobT: 6 }); slow = slowTo = 1; W.release();
  for (let k = 0; k < 20; k++) { car.step(1 / 60, { steer: 0, throttle: 0.4, brake: 0, handbrake: false, analog: true }, { frozen: G.world.isFrozen(), winter: winterOf() }); }
  const m = leg.mood || ['day', 'day']; show.setMood(m[0], m[1] || m[0], leg.moodSecs || leg.secs || ch.secs || 60);
  G.camera.position.copy(car.pos); show.reset(car.pos); K.name = ''; pickShot(true); G.camera.position.copy(car.pos).y += 3;
}
let cutting = false;
function stepChapter(ch, dt, t) {
  if (!run || run.ch !== ch) return false; const real = W.dt; run.t += real; const leg = run.leg, path = run.path;
  slow = ease(slow, slowTo, slowTo < slow ? 14 : 5, real);
  if (cutting) { drive(real * slow, t); return false; }
  drive(real * slow, t);
  if (leg.year) { const k = smooth(0, 1, run.t / (leg.secs || ch.secs)); G.state.seasonT = lerp(leg.season, leg.season + leg.year, k); }
  // slow motion for the flight
  const car = G.car; if (car.air > 0.09 && car.speed > 14 && (run.path.crest.some((c) => Math.abs(c - D.i) < 16) || car.air > 0.3 && run.path.hops.some((c) => Math.abs(c - D.i) < 12))) slowTo = K.name === 'crest' ? 0.26 : 0.4; else if (car.air === 0) slowTo = 1;
  const over = D.i > path.n - 14 - car.speed * 0.6 / GAP * 4 * 0.3 || (leg.secs && run.t > leg.secs), bad = D.stuck > 2.2;
  if (over || bad) {
    if (bad && !run.told) { run.told = 1; console.log('[drive] trouble', ch.title, 'leg', run.n, 'at', D.i, '/', path.n, 'off', D.off.toFixed(1), 'v', car.speed.toFixed(1)); }
    if (run.n + 1 < ch.legs.length) { cutting = true; const n = run.n + 1; W.cut(() => { cutting = false; startLeg(ch, n); }, 0.45, 0.8); }
    else return true;
  }
  return false;
}

export function pace() { return slow; }
export function after(dt) {} // the driver watches for trouble itself; nothing else to score
export function draw(dt) {
  const car = G.car; if (!car || !run) return; G.world.update(dt, car.pos, G.camera); shoot(dt);
  const p = car.pos, ahead = v3.set(p.x + Math.sin(K.yaw) * 22, p.y, p.z + Math.cos(K.yaw) * 22); if (K.data) ahead.lerp(K.pos, 0.35);
  show.frame(dt, car, { wide: K.wide, inside: K.inside, rush: clamp(K.rush, 0, 0.55) * slow, winter: winterOf(), brake: D.brk, grassAt: ahead });
}
export function start(g) {
  G = g; show = makeShow(g); W.expose({ show: () => show, run: () => run, driver: () => D, cam: () => K, tp: () => TP, startLeg, drive, mem: () => ({ ...g.renderer.info.memory, programs: g.renderer.info.programs.length, puffs: show.puffs, objects: g.scene.children.length }) });
  const styles = {};
  for (const [id, st] of Object.entries(RUNS.styles)) styles[id] = { title: st.title, chapters: st.chapters.map((c) => { const ch = { rhythm: st.rhythm, shots: st.shots, ...c }; ch.legs = c.legs || [{}]; return { title: ch.title, say: ch.say, secs: (ch.secs || ch.legs.reduce((n, l) => n + (l.secs || 30), 0)) + ch.legs.length * 1.2 + 1, enter() { cutting = false; startLeg(ch, 0); }, step: (dt, t) => stepChapter(ch, dt, t), leave() { slow = slowTo = 1; } }; }) };
  W.plays('elsewhere-driving', { styles }); W.begin();
}
