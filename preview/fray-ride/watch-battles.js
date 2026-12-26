// Watch me play: the big battles. watch-run.js rides the four places; this adds the set pieces: massed charges,
// storms, a leap over the wagons, a night of ladders. The warlock is still ridden through the shared virtual
// controller (../shared/watch.js), so the game's own riding, spells and fighting do the work. The chapters are in
// watch-battle-runs.js, the weather in watch-weather.js, the hosts' figures in watch-hosts.js.
import * as THREE from 'three';
import { makeShow } from './watch-weather.js';
import { soldierGeometry, cloth } from './watch-hosts.js';
import { clamp, lerp, smooth } from './noise.js';
import { RUNS } from './watch-battle-runs.js';

const W = window.Watch, B = W?.B, V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);
const wrap = (a) => Math.atan2(Math.sin(a), Math.cos(a)), ease = (c, t, r, dt) => c + (t - c) * (1 - Math.exp(-r * dt));
let G = null, kitIn = null, show = null, slow = 1, slowTo = 1, slowFor = 0, quake = 0;

// ---------------------------------------------------------------------------------------------
// Riding
// ---------------------------------------------------------------------------------------------
const PACE = { walk: [0.42], trot: [0.74], canter: [1], gallop: [1, 1], flat: [1, 2] };
export const R = { path: null, i: 0, pace: 'canter', stop: true, look: null, flatT: 0, leap: null };
const dzOut = (v) => (Math.abs(v) < 0.02 ? 0 : Math.sign(v) * (Math.abs(v) * 0.86 + 0.14));
function drive(dt) {
  const P = G.P; let h = null, pc = R.pace;
  if (R.steer) h = R.steer(); else if (R.path) {
    let w = R.path[R.i]; while (w && Math.hypot(w[0] - P.pos.x, w[1] - P.pos.z) < (w[3] || 3 + P.speed * 0.55)) { R.i++; w = R.path[R.i]; if (!w) break; }
    if (w) { h = Math.atan2(w[0] - P.pos.x, w[1] - P.pos.z); if (w[2]) pc = R.pace = w[2]; } else { if (R.then === 'on') h = P.yaw; else R.stop = true; if (!R.done) R.done = true; }
  }
  if (typeof R.stop === 'function' ? R.stop() : R.stop) { W.stick(0, 0); W.press(B.RT, 0); W.press(B.LT, P.speed > 0.4 ? 1 : 0); }
  else if (h != null) {
    W.press(B.LT, 0); const [mag, gal] = PACE[pc], a = G.camYaw - h; W.stick(dzOut(Math.sin(a) * mag), -dzOut(Math.cos(a) * mag));
    if (gal === 2 && !P.flatOut && P.stamina > 0.35) { R.flatT += dt; const k = R.flatT % 0.5; W.press(B.RT, k < 0.1 || k > 0.2 ? 1 : 0); } else W.press(B.RT, gal ? 1 : 0);
  }
  // the eyes: only turned to aim, otherwise the game's own camera follows the horse
  if (R.look) { const d = wrap(Math.atan2(R.look.x - P.pos.x, R.look.z - P.pos.z) - G.camYaw); W.look(Math.abs(d) < 0.02 ? 0 : -dzOut(clamp(d * 3, -1, 1)), 0); } else W.look(0, 0);
}
export const go = (path, then = 'stop') => { R.path = path; R.i = 0; R.done = false; R.stop = false; R.then = then; R.steer = null; };
export const steer = (fn, pc = 'gallop') => { R.steer = fn; R.pace = pc; R.stop = false; };
export const halt = () => { R.stop = true; R.path = null; R.steer = null; };
export function* wait(s) { let t = 0; while (t < s) { t += yield; } }
export function* until(f, max = 30) { let t = 0; while (!f() && t < max) { t += yield; } }
export function* arrive(max = 60) { yield* until(() => R.done, max); }
const mark = V(); // where the last spell is going, for the camera
export function* cast(key, who, { shot, wait: w = 1.8 } = {}) { // turn the eyes to a regiment or a point, then the spell
  const at = () => { const q = typeof who === 'function' ? who() : who; return !q ? null : Array.isArray(q) ? { x: q[0], z: q[1] } : { x: q.cx, z: q.cz }; }; let q = at(); if (!q) return; const P = G.P.pos;
  let t = 0; while (t < w) { q = at() || q; R.look = q; W.press(B.RB, Math.hypot(q.x - P.x, q.z - P.z) > 58 ? 1 : 0); t += yield; if (t > 0.25 && Math.abs(wrap(Math.atan2(q.x - P.x, q.z - P.z) - G.camYaw)) < 0.06) break; }
  yield; mark.copy(G.fx.aim.position); W.tap(B[key], 0.12); if (key === 'X' || key === 'Y') show.burst(mark, key === 'X' ? Math.max(0.35, mark.distanceTo(P) / 48) : 0.05); if (shot) shots(shot); yield* wait(0.22); W.press(B.RB, 0); R.look = null;
}
export const jump = () => W.tap(B.A, 0.12);
export const slowmo = (v, secs) => { slowTo = v; slowFor = secs; };

// ---------------------------------------------------------------------------------------------
// Orders: a regiment can be told where to stand or to ride behind the warlock
// ---------------------------------------------------------------------------------------------
function command(army) {
  const move = army.moveAnchor.bind(army), sa = army.speedAt.bind(army); army.boost = 1; army.moveAnchor = (r, dt) => { if (r.order && r.mode !== 'rout') r.order(r, dt); else move(r, dt); };
  army.speedAt = (x, z) => { const s = sa(x, z); return army.boost > 1 && Math.hypot(x - army.player.x, z - army.player.z) < 70 ? Math.max(0.75, s) * army.boost : s; };
}
export const regs = (f) => G.army.regs.filter((r) => !r.gone && f(r));
export function follow(list, { back = 4, gap = 27, rows = 1, mode = 'charge', boost = 1.18 } = {}) { // ride behind the warlock, knee to knee
  G.army.boost = boost; const per = Math.ceil(list.length / rows);
  list.forEach((r, i) => { const row = (i / per) | 0, n = Math.min(per, list.length - row * per), off = ((i % per) - (n - 1) / 2) * gap, bk = back + row * 26; r.spec.hold = false; r.wasFace = r.face;
    r.order = (q, dt) => { const P = G.P, y = q.face + wrap(P.yaw - q.face) * Math.min(1, dt * 1.6); q.face = y; q.mode = P.speed > 1 ? mode : 'hold'; if (mode !== 'charge' && P.speed > 1) q.mode = mode; q.ax = P.pos.x - Math.sin(y) * bk - Math.cos(y) * off; q.az = P.pos.z - Math.cos(y) * bk + Math.sin(y) * off; q.engageR = P.speed > 5 ? 1.5 : 5; }; });
}
export const holdAll = (list) => list.forEach((r) => { r.spec = { ...r.spec, hold: true }; });
export function sendTo(list, fn, mode = 'charge') { list.forEach((r, i) => { r.spec.hold = false; r.order = (q) => { const p = fn(q, i); q.ax = p[0]; q.az = p[1]; if (p[2] != null) q.face = p[2]; q.mode = mode; q.engageR = 5; }; }); }
export const free = (list) => list.forEach((r) => { r.order = null; r.spec = { ...r.spec, hold: false }; r.mode = 'advance'; });

// ---------------------------------------------------------------------------------------------
// Cameras. A shot is a function (k, dt, t) that fills C.p, C.l and C.f; k runs 0 to 1 over its length.
// ---------------------------------------------------------------------------------------------
const C = { p: V(), l: V(), f: 40, roll: 0, yaw: 0, first: true, shots: [], i: -1, t: 0, near: 0.8, reach: 60, hand: 0.35 };
const mix = (v, k) => (Array.isArray(v) ? lerp(v[0], v[1], k) : v), mix3 = (a, b, k) => a.map((n, i) => lerp(n, (b || a)[i], k));
const put = (o, P, y, a) => o.set(P.x + Math.sin(y) * a[2] - Math.cos(y) * a[0], P.y + a[1], P.z + Math.cos(y) * a[2] + Math.sin(y) * a[0]);
const gy = (x, z) => Math.max(G.world.groundY(x, z), G.field.water ?? -999);
const io = (k) => k * k * (3 - 2 * k);
// beside, behind, ahead of or under the horse: [right, up, forward] in metres
export const rel = ({ from, to, look = [0, 1.8, 0], look2, fov = 40, turn = 2.2 }) => (k, dt) => { C.yaw = C.first ? G.P.yaw : C.yaw + wrap(G.P.yaw - C.yaw) * (1 - Math.exp(-turn * dt)); const q = io(k), P = G.horse.group.position; put(C.p, P, C.yaw, mix3(from, to, q)); put(C.l, P, C.yaw, mix3(look, look2, q)); C.f = mix(fov, q); };
export const chase = (d = 9, u = 3.0, fov = 46, side = 1.2) => rel({ from: [side, u, -d], to: [side * 0.3, u * 0.9, -d * 0.86], look: [0, 1.7, 8], fov });
export const lead = (d = 9, u = 1.5, fov = 34, side = -2) => rel({ from: [side, u, d], to: [side * 0.2, u * 1.15, d * 0.82], look: [0, 2.0, -6], fov });
export const flank = (d = 9, u = 1.4, fov = 34, along = [4, -2]) => rel({ from: [d, u, along[0]], to: [d * 0.9, u, along[1]], look: [0, 1.7, along[0] * 0.4], look2: [0, 1.7, along[1] * 0.4], fov });
export const hoof = (side = 1.7, fov = 52) => rel({ from: [side * 1.9, 0.55, 4.6], to: [side * 1.7, 0.6, 3.4], look: [0, 1.75, -0.6], fov, turn: 6 });
// a camera left standing on the ground as the ride goes by
export const pass = ({ ahead = 40, side = 3, u = 0.6,  fov = [50, 34], behind = false } = {}) => { let at = null, y0; return (k, dt) => { const P = G.horse.group.position; if (C.first) { y0 = G.P.yaw; at = put(V(), P, y0, [side, 0, ahead]); at.y = gy(at.x, at.z) + Math.max(u, G.place === 'steppe' ? 1.25 : 0.55); } C.p.copy(at); put(C.l, P, G.P.yaw, [0, 1.8, behind ? -4 : 0]); const d = C.p.distanceTo(C.l); C.f = clamp(lerp(fov[0], fov[1], smooth(6, 60, d)), 12, 70); }; };
// world shots: points are [x, height above ground, z] or functions that give one
const pt = (o, a) => { const v = typeof a === 'function' ? a() : a; if (v.isVector3) return o.copy(v); return o.set(v[0], gy(v[0], v[2]) + v[1], v[2]); };
export const move = ({ a, b = a, la, lb = la, fov = 40, curve = io }) => { const p = V(), q = V(), m = V(), n = V(); let y = null; return (k) => { const e = curve(k); pt(p, a); pt(q, b); C.p.lerpVectors(p, q, e); pt(m, la); pt(n, lb); C.l.lerpVectors(m, n, e); C.f = mix(fov, e); }; };
export const orbit = ({ c, r = [20, 20], h = [4, 4], a = 0, w = 0.1, up = 1.6, fov = 40 }) => { const o = V(); return (k, dt, t) => { pt(o, c || (() => [G.P.pos.x, 0, G.P.pos.z])); const an = a + w * t, e = io(k), rr = mix(r, e); C.p.set(o.x + Math.sin(an) * rr, 0, o.z + Math.cos(an) * rr); C.p.y = Math.max(gy(C.p.x, C.p.z), o.y - 2) + mix(h, e); C.l.set(o.x, o.y + up, o.z); C.f = mix(fov, e); }; };
// long lens on the face of a regiment coming straight at us
export const front = ({ who, d = 60, u = 1.6, side = 4, fov = 14, aim = 1.6, push = 0.75 }) => { let y = null, c = V(); return (k, dt) => { const r = who(); if (!r) return; if (C.first) { y = r.face; c.set(r.cx, 0, r.cz); } y += wrap(r.face - y) * Math.min(1, dt * 2); c.x = ease(c.x, r.cx, 6, dt); c.z = ease(c.z, r.cz, 6, dt); c.y = ease(C.first ? gy(c.x, c.z) : c.y, gy(c.x, c.z), 4, dt); const dd = Math.max(lerp(d, d * push, k), 36); put(C.p, c, y, [side, u, dd]); C.p.y = gy(C.p.x, C.p.z) + u; put(C.l, c, y, [side * 0.4, aim, 4]); C.f = mix(fov, k); }; };
// ride an arrow from the bow to the ground
export const arrow = (side = 0) => { let i = -1; const d = V(1, 0, 0); return (k, dt) => { const A = G.army; if (C.first || i < 0 || A.aState[i] !== 1) { let best = -1; for (let j = 0; j < A.AMAX; j++) if (A.aState[j] === 1 && A.aSide[j] === side && A.aDelay[j] <= 0 && A.aLife[j] < 0.5 && A.avy[j] > 9) { best = j; break; } if (best >= 0) i = best; else if (i < 0) { C.keep = true; return; } } if (A.aState[i] === 1) d.set(A.avx[i], A.avy[i], A.avz[i]).normalize(); C.l.set(A.ax[i], A.ay[i], A.az[i]).addScaledVector(d, 7); C.p.set(A.ax[i], A.ay[i], A.az[i]).addScaledVector(d, -2.4); C.p.y += 0.35; C.p.x += 0.3; C.f = 58; }; };
// where the spell lands, close and low
export const strike = ({ r = 18, h = 2.8, a = null, fov = 46, up = 2.5 } = {}) => { let o = null; return (k, dt, t) => { if (C.first) { o = mark.clone(); const y = a ?? Math.atan2(G.P.pos.x - o.x, G.P.pos.z - o.z) + (W.rnd() < 0.5 ? 1 : -1) * W.range(0.7, 1.3); C.q = y; quake = 1.1; } const y = C.q + t * 0.05; C.p.set(o.x + Math.sin(y) * r, 0, o.z + Math.cos(y) * r); C.p.y = Math.max(gy(C.p.x, C.p.z), o.y - 1) + h; C.l.set(o.x, o.y + up, o.z); C.f = mix(fov, k); }; };
export const S = (secs, shot, o = {}) => ({ secs, shot, ...o });

function camera(cam, dt) {
  if (!C.shots.length) return; let s = C.shots[C.i]; C.t += dt;
  if (!s || C.t >= s.secs || (s.until && s.until())) { if (C.i < C.shots.length - 1) { C.i++; s = C.shots[C.i]; C.t = 0; C.first = true; } else if (!s) return; else if (C.t >= s.secs) { const n = C.auto[Math.floor(W.rnd() * C.auto.length)]; C.shots.push(n()); C.i++; s = C.shots[C.i]; C.t = 0; C.first = true; } }
  if (C.first && s.slow) slowmo(s.slow, s.secs); C.keep = false; s.shot(clamp(C.t / s.secs, 0, 1), dt, C.t); C.first = false;
  // hands on the camera, a floor under it
  const T = W.time, m = (s.hand ?? C.hand) * (0.4 + Math.min(1, G.P.speed / 14)) * C.f / 60; if (!C.keep) { cam.position.copy(C.p); const floor = gy(C.p.x, C.p.z) + (s.low ?? 0.4); if (cam.position.y < floor) cam.position.y = floor; }
  const k = quake * 0.3; cam.position.x += (Math.random() - 0.5) * k; cam.position.y += (Math.random() - 0.5) * k; cam.up.set(0, 1, 0); cam.lookAt(C.l.x + (Math.sin(T * 1.7) + Math.sin(T * 2.9 + 1)) * 0.10 * m, C.l.y + (Math.sin(T * 2.1 + 2) + Math.sin(T * 3.7)) * 0.08 * m, C.l.z + (Math.cos(T * 1.5) + Math.sin(T * 3.1)) * 0.10 * m);
  if (s.roll) cam.rotateZ(mix(s.roll, clamp(C.t / s.secs, 0, 1)));
  // on a tall phone the same shot needs a wider lens
  const asp = cam.aspect; cam.fov = clamp(asp < 1 ? C.f * 1.45 : C.f, 8, 85); cam.near = 0.3; cam.updateProjectionMatrix();
}
export const auto = [() => S(7, chase(9, 3, 46)), () => S(6, flank(10, 1.4, 34)), () => S(6, lead(10, 1.6, 32)), () => S(5, hoof()), () => S(8, orbit({ r: [16, 24], h: [3, 9], a: W.range(0, 6), w: 0.12 }))];
export const shots = (list) => { C.shots = list.slice(); C.i = -1; C.t = 0; C.auto = auto; };

// ---------------------------------------------------------------------------------------------
// The frame, and the chapters handed to watch-run.js
// ---------------------------------------------------------------------------------------------
let act = null, key = null;
function open(c) { // build the place this chapter needs, with its own hosts
  const { dress, shape, small } = kitIn; G.men = () => c.q || (small ? 0.9 : 1.3); G.soldier = soldierGeometry; G.cloth = cloth; G.nearDist = small ? 60 : 95; G.shape = shape;
  G.muster = (f) => { f.portal = null; c.tweak?.(f); if (f.hosts) f.maxMen = Math.round(f.hosts.reduce((n, h) => n + h.regiments.reduce((a, r) => a + r.n, 0), 0) * 1.45 + 900); };
  G.load(c.place); dress(G, c.place, small); G.portal.group.position.set(9e4, 0, 9e4); G.portal.group.visible = false; if (G.army) command(G.army);
  show.enter(c.place, G.world, G.field, G.crowd, G.fx); c.build?.({ G, show, W });
}
function chapter(c) {
  return { title: c.title, say: c.say, secs: c.secs,
    enter() {
      const k = c.key || c.title; if (!show) { show = makeShow(G); G.draw = (r, scene, cam, dt) => { show.army = G.army; show.draw(dt, G.P.pos, { reach: C.reach, rush: G.P.flatOut ? 0.25 : 0 }); }; }
      const kit = { G, show, W, C, R }; slow = slowTo = 1; slowFor = quake = 0; W.release(); R.look = null; halt(); if (key !== k) { open(c); key = k; }
      const [x, z, y] = c.at; G.P.pos.set(x, G.world.groundY(x, z), z); G.P.yaw = y; G.P.speed = 0; G.P.air = false; G.P.vy = 0; G.camYaw = y;
      const m = c.mood; show.mood(m[0], m[1] || m[0], c.secs, c.light || {}); C.reach = c.reach || 60; C.hand = c.hand ?? 0.35; shots(c.shots(kit)); act = c.act(kit); act.next();
    },
    step(dt) { if (!act) return true; const r = act.next(dt); drive(dt); return r.done; },
    leave() { W.release(); act = null; G.slow = 1; },
    shot(cam, dt) { if (slowFor > 0) { slowFor -= dt; if (slowFor <= 0) slowTo = 1; } G.slow = slow = ease(slow, slowTo, 9, dt); quake = Math.max(0, quake - dt); kitIn.tack.pose(G.P, dt * slow, W.time); camera(cam, dt); cam.updateMatrixWorld(); },
  };
}
export function battles(kit) {
  kitIn = kit; G = kit.g; const styles = {};
  for (const [id, run] of Object.entries(RUNS)) styles[id] = { title: run.title, chapters: () => run.chapters.map(chapter) };
  return styles;
}
