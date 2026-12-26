// Watch me play: the rides. ../shared/watch.js runs them; watch-look.js dresses the world for the camera.
// The horse is ridden through the ordinary controls (a virtual controller): these lines only decide where to go.
import * as THREE from 'three';
import { hazeEverywhere, shape, groom, dress, trunks, camp, soldier, muster, MEN, Finish, shared } from './watch-look.js';
import { LIVERIES } from './art.js';
import { battles } from './watch-battles.js';
import { angDiff, clamp, lerp, smooth } from './noise.js';

if (window.Watch) start(window.Watch);

function start(W) {
  const g = W.g, B = W.B, V3 = THREE.Vector3, P = g.P, small = innerWidth < 1000;
  W.css('.hud,#toasts,#title,#menu,#fade,#hurt,#debug,#bard{display:none!important}');
  hazeEverywhere(); g.shape = shape; g.soldier = soldier; g.muster = muster; g.men = (id) => MEN[id] * (small ? 0.55 : 1);
  const tack = groom(g), finish = new Finish(g.renderer), gy = (x, z) => g.world.groundY(x, z);
  let mood = null, white = 0;

  // ---------------------------------------------------------------- places
  let trees = null, home = null;
  function goTo(id) {
    if (g.place !== id) {
      g.load(id); mood = dress(g, id, small);
      trees = new Map(); const m = new THREE.Matrix4();
      for (const o of g.world.root.children) if (o.userData.kind === 'tree') for (let i = 0; i < o.count; i++) { o.getMatrixAt(i, m); const x = m.elements[12], z = m.elements[14], k = (Math.floor(x / 12) * 4096) + Math.floor(z / 12); if (!trees.has(k)) trees.set(k, []); trees.get(k).push([x, z]); }
      camp(g.world, id, LIVERIES[id] || [], (x, z) => !!near(x, z, 6));
      for (const [x, z] of g.world.wCamp) { const k = (Math.floor(x / 12) * 4096) + Math.floor(z / 12); if (!trees.has(k)) trees.set(k, []); trees.get(k).push([x, z]); }
      const s = g.field.spawn; home = { x: s.x, z: s.z, yaw: s.yaw, px: g.portal.group.position.x, pz: g.portal.group.position.z };
    }
    white = 0; shotNow = null;
  }
  function near(x, z, r) { // is a tree within r?
    const a = Math.floor(x / 12), b = Math.floor(z / 12); for (let i = a - 1; i <= a + 1; i++) for (let j = b - 1; j <= b + 1; j++) { const L = trees.get(i * 4096 + j); if (L) for (const t of L) if ((t[0] - x) ** 2 + (t[1] - z) ** 2 < r * r) return t; }
    return null;
  }
  function put(x, z, yaw, speed = 0) {
    P.pos.set(x, gy(x, z), z); P.yaw = yaw; P.speed = speed; P.vy = 0; P.air = false; g.camYaw = yaw; g.camPitch = 0.1; sub.set(x, P.pos.y, z); subYaw = yaw;
  }

  // ---------------------------------------------------------------- the rider's hands
  let path = null, at = 0, stuck = 0, wob = 0, aimAt = null, lastTap = -9;
  // points: [x, z, pace, jump]. pace 1 walk, 2 trot, 3 canter, 4 gallop, 5 flat out
  function route(points, o = {}) {
    const c = new THREE.CatmullRomCurve3(points.map((p) => new V3(p[0], 0, p[1])), !!o.loop, 'centripetal'), n = Math.max(20, Math.round(c.getLength() / 2)), pts = c.getSpacedPoints(n);
    path = { pts, n, loop: !!o.loop, jumps: [], pace: [], done: false };
    const marks = points.map((p) => { let b = 0, d = 1e9; pts.forEach((q, i) => { const e = (q.x - p[0]) ** 2 + (q.z - p[1]) ** 2; if (e < d) { d = e; b = i; } }); return b; });
    points.forEach((p, i) => { const to = i + 1 < marks.length ? marks[i + 1] : n; for (let k = marks[i]; k <= to; k++) path.pace[k] = p[2] || path.pace[k - 1] || 3; if (p[3]) path.jumps.push({ i: marks[i], done: false, log: p[3] === 'log' }); });
    const logs = path.jumps.filter((j) => j.log).map((j) => { const a = pts[Math.max(0, j.i - 1)], b = pts[Math.min(n, j.i + 1)]; return [pts[j.i].x, pts[j.i].z, Math.atan2(b.x - a.x, b.z - a.z)]; });
    trunks(g.world, logs); at = 0; stuck = 0;
  }
  // Keep a route clear of trunks: slide any point that is too close to a tree.
  const clear = (pts, r = 4) => pts.map((p) => { let x = p[0], z = p[1]; for (let k = 0; k < 6; k++) { const t = near(x, z, r); if (!t) break; const d = Math.hypot(x - t[0], z - t[1]) || 1; x += (x - t[0]) / d * r; z += (z - t[1]) / d * r; } return [x, z, p[2], p[3]]; });
  const ahead = (m) => { if (!path) return new V3(P.pos.x + Math.sin(P.yaw) * m, 0, P.pos.z + Math.cos(P.yaw) * m); let i = at + Math.round(m / 2); if (path.loop) i %= path.n; return path.pts[Math.min(path.n, i)]; };
  function hands(dt) {
    let want = null, pace = 0;
    if (path && !path.done) {
      // where am I along the way?
      let best = 1e9, bi = at; for (let k = 0; k < 14; k++) { const i = path.loop ? (at + k) % path.n : Math.min(path.n, at + k); const q = path.pts[i], d = (q.x - P.pos.x) ** 2 + (q.z - P.pos.z) ** 2; if (d < best) { best = d; bi = i; } }
      at = bi; if (!path.loop && at >= path.n - 2) path.done = true;
      const q = ahead(5 + P.speed * 0.95); pace = path.pace[at] || 3;
      wob += dt; want = Math.atan2(q.x - P.pos.x, q.z - P.pos.z) + 0.05 * Math.sin(wob * 0.7) + 0.03 * Math.sin(wob * 1.9 + 1);
      // step round a tree in the way
      const fx = Math.sin(P.yaw), fz = Math.cos(P.yaw), t = near(P.pos.x + fx * (4 + P.speed * 0.6), P.pos.z + fz * (4 + P.speed * 0.6), 3.2); if (t) { const side = (t[0] - P.pos.x) * fz - (t[1] - P.pos.z) * fx; want += side > 0 ? -0.6 : 0.6; }
      const off = Math.abs(angDiff(P.yaw, want)); if (off > 0.9 && pace > 3) pace = 3; if (off > 1.6) pace = Math.min(pace, 2);
      for (const j of path.jumps) { const d = (j.i - at) * 2; if (!j.done && d >= -1 && d < P.speed * 0.36 + 0.8) { j.done = true; if (P.speed > 5) W.tap(B.A, 0.12); } }
      if (P.speed < 0.6) { if ((stuck += dt) > 3.5) { stuck = 0; const k = Math.min(path.n, at + 8), r = path.pts[k]; W.cut(() => { put(r.x, r.z, want, 4); at = k; shotNow = null; }); } } else stuck = 0;
    }
    if (want == null) W.stick(0, 0);
    else { const rel = g.camYaw - want, m = pace <= 1 ? 0.52 : pace === 2 ? 0.8 : 1; W.stick(Math.sin(rel) * m, -Math.cos(rel) * m); }
    if (pace >= 5 && !P.flatOut && P.stamina > 0.5) { if (W.time - lastTap > 0.5) { W.press(B.RT, 0); lastTap = W.time; hop = 3; } }
    if (hop > 0) { hop -= dt * 30; W.press(B.RT, hop > 2 || (hop < 1) ? 1 : 0); if (hop <= 0) W.press(B.RT, 1); } else W.press(B.RT, pace >= 4 ? 1 : 0);
    // the right thumb: look where he is going, or at what he is about to hit
    const to = aimAt ? Math.atan2(aimAt.x - P.pos.x, aimAt.z - P.pos.z) : P.yaw, d = angDiff(g.camYaw, to), v = clamp(-d * (aimAt ? 2.6 : 1.1), -1, 1);
    W.look(Math.abs(v) < 0.1 ? 0 : v + Math.sign(v) * 0.13, 0);
    return Math.abs(d);
  }
  let hop = 0;

  // ---------------------------------------------------------------- magic
  const spells = { fire: B.X, thunder: B.Y, gale: B.B, hearten: B.LB }; let book = [], cast = null;
  function target(o) { // the nearest crowd worth it, in front if possible
    let b = null, bs = -1e9; for (const r of g.army.regs) { if (r.gone || r.alive < 25 || r.mode === 'rout') continue; const x = r.cx - P.pos.x, z = r.cz - P.pos.z, d = Math.hypot(x, z); if (d < (o.min || 24) || d > (o.max || 95)) continue; const s = -d / 60 + Math.cos(angDiff(P.yaw, Math.atan2(x, z))) * 0.8 + r.alive / 300 + (r.mode === 'melee' ? 0.3 : 0); if (s > bs) { bs = s; b = r; } } return b;
  }
  function magic(t, dt, off) {
    if (!cast && book.length && t >= book[0].t) { const o = book.shift(), r = target(o); if (r) { cast = { o, r, t: 0, n: 0 }; aimAt = { get x() { return r.cx; }, get z() { return r.cz; } }; if (!o.quiet) force('duel', o.hold || 6.5); } }
    if (cast) {
      cast.t += dt; const dist = Math.hypot(cast.r.cx - P.pos.x, cast.r.cz - P.pos.z); W.press(B.RB, dist > 55 ? 1 : 0);
      const list = Array.isArray(cast.o.s) ? cast.o.s : [cast.o.s];
      if (off < 0.2 && cast.t > 0.8 + cast.n * 1.35 && cast.n < list.length) { W.tap(spells[list[cast.n]], 0.12); cast.n++; cast.last = cast.t; }
      if (cast.t > 9 || (cast.n >= list.length && cast.t > cast.last + 1.6)) { cast = null; aimAt = null; W.press(B.RB, 0); }
    }
  }

  // ---------------------------------------------------------------- the camera crew
  const cam = new V3(), look = new V3(), sub = new V3(), tmp = new V3(), gamePos = new V3(); let boom = 0, subYaw = 0, shotNow = null, list = [], li = 0, pool = null, blind = 0, gameFov = 60, saved = false;
  const F = (yaw, f, s, y, from = sub) => tmp.set(from.x + Math.sin(yaw) * f + Math.cos(yaw) * s, from.y + y, from.z + Math.cos(yaw) * f - Math.sin(yaw) * s).clone();
  const mid = () => { const a = g.army.hostCentre(0), b = g.army.hostCentre(1); return new V3((a.x + b.x) / 2, gy((a.x + b.x) / 2, (a.z + b.z) / 2), (a.z + b.z) / 2); };
  // where two regiments are actually at blows
  function clash() { let b = null, bs = -1; for (const r of g.army.regs) { if (r.gone || r.alive < 30 || !r.target || r.kind > 2 || r.onWall || r.target.onWall) continue; if (r.tDist > 45) continue; const s = r.alive + r.target.alive + W.rnd() * 120; if (s > bs) { bs = s; b = r; } } if (!b) return null; const x = (b.cx + b.target.cx) / 2, z = (b.cz + b.target.cz) / 2; return { p: new V3(x, b.onWall || b.target.onWall ? g.field.wall.top : gy(x, z), z), yaw: Math.atan2(b.target.cx - b.cx, b.target.cz - b.cz), r: b }; }
  const archers = () => { let b = null; for (const r of g.army.regs) if (!r.gone && r.kind === 1 && r.alive > 25 && !r.onWall && r.target && r.tDist < 185 && (!b || r.volleyT < b.volleyT)) b = r; return b && b.volleyT < 3 ? b : null; }; // whoever is about to loose
  const S = {
    // each: begin(o) keeps what it needs in o; frame(o,t,k) writes cam and look, returns the lens
    chase: { b(o) { o.s = W.range(-1.6, 1.6); }, f(o, t, k) { cam.copy(F(subYaw, -7.4 - P.speed * 0.12, o.s, 2.7)); look.copy(F(subYaw, 7, 0, 1.6)); return 52; } },
    low: { b(o) { o.s = W.rnd() < 0.5 ? 1 : -1; o.d = W.range(3.6, 4.6); }, f(o, t, k) { cam.copy(F(subYaw, lerp(2.4, -1.4, k), o.s * o.d, 0.75)); look.copy(F(subYaw, lerp(0.5, 0.2, k), 0, 1.75)); return 46; } },
    side: { b(o) { o.s = W.rnd() < 0.5 ? 1 : -1; o.d = W.range(9, 13); }, f(o, t, k) { cam.copy(F(subYaw, lerp(-2.5, 3, k), o.s * o.d, 1.8)); look.copy(F(subYaw, lerp(1.4, 0.4, k), 0, 1.6)); return 36; } },
    front: { b(o) { o.s = W.range(-1, 1) > 0 ? 2.2 : -2.2; }, f(o, t, k) { cam.copy(F(subYaw, lerp(8.5, 5.6, k), o.s, 1.15)); look.copy(F(subYaw, -1, 0, 1.9)); return 42; } },
    pass: { b(o) { const v = Math.max(4, P.speed), q = ahead(v * Math.min(3.4, o.secs * 0.45)), n = ahead(v * 3.4 + 4), yaw = Math.atan2(n.x - q.x, n.z - q.z), s = W.rnd() < 0.5 ? 1 : -1; o.p = new V3(q.x + Math.cos(yaw) * 4.2 * s, 0, q.z - Math.sin(yaw) * 4.2 * s); o.p.y = Math.max(gy(o.p.x, o.p.z), g.field.water ?? -999) + 0.8; }, f(o, t, k) { cam.copy(o.p); look.set(sub.x, sub.y + 1.5, sub.z); return clamp(1000 / Math.max(16, cam.distanceTo(sub) * 1.5 + 6), 14, 50); } },
    crane: { b(o) { o.s = W.range(-3, 3); }, f(o, t, k) { const u = smooth(0.05, 1, k); cam.copy(F(subYaw, lerp(-6, -17, u), o.s, lerp(1.6, 11, u))); const m = mid(); look.copy(F(subYaw, 8, 0, 1.6)).lerp(m, 0.12 * u); return 46; } },
    orbit: { b(o) { o.a = subYaw + W.range(-1, 1) + Math.PI * 0.6; o.w = W.rnd() < 0.5 ? 1 : -1; }, f(o, t, k) { const a = o.a + o.w * t * 0.13; cam.set(sub.x + Math.sin(a) * 7.5, sub.y + 1.7, sub.z + Math.cos(a) * 7.5); look.set(sub.x, sub.y + 1.7, sub.z); return 40; } },
    // a long lens, the rider small against the hosts
    epic: { b(o) { const m = mid(), a = Math.atan2(sub.x - m.x, sub.z - m.z) + W.range(-0.35, 0.35); o.p = new V3(sub.x + Math.sin(a) * 52, 0, sub.z + Math.cos(a) * 52); o.p.y = Math.max(gy(o.p.x, o.p.z) + 1.2, sub.y + 2.6); }, f(o, t, k) { cam.copy(o.p); cam.x += t * 0.5; look.set(sub.x, sub.y + 2.5, sub.z); return 15; } },
    duel: { b(o) { o.s = W.rnd() < 0.5 ? 2.4 : -2.4; o.y = Math.atan2(aimAt ? aimAt.x - sub.x : Math.sin(subYaw), aimAt ? aimAt.z - sub.z : Math.cos(subYaw)); }, f(o, t, k) { const y = aimAt ? Math.atan2(aimAt.x - sub.x, aimAt.z - sub.z) : o.y; o.y += angDiff(o.y, y) * Math.min(1, W.dt * 1.6); cam.copy(F(o.y, -8.2, o.s, 2.5)); look.copy(F(o.y, 26, 0, 1.2)); return 50; } },
    // the hosts, without him
    fight: { b(o) { const c = clash(); if (!c) return false; o.c = c; o.w = W.rnd() < 0.5 ? 1 : -1; o.h = W.range(1.9, 3.6); }, f(o, t, k) { const y = o.c.yaw + Math.PI / 2 * o.w; cam.copy(F(y, -15 + t * 0.7, lerp(-5, 5, k), o.h, o.c.p)); look.copy(o.c.p); look.y += 1.3; return 40; } },
    sweep: { b(o) { const m = mid(); o.m = m; o.a = W.range(0, 6.28); o.w = W.rnd() < 0.5 ? 1 : -1; o.r = W.range(50, 74); if (g.place !== 'steppe') { const c = clash(); if (c) o.m = c.p; else { let b = null; for (const r of g.army.regs) if (!r.gone && !r.onWall && (!b || r.alive > b.alive)) b = r; if (b) o.m = new V3(b.cx, gy(b.cx, b.cz), b.cz); } } else o.r = W.range(66, 90); if (g.place === 'pass') { o.a = W.range(-0.5, 0.5); o.r = 66; o.m = new V3(0, gy(0, 40) + 4, 30); } }, f(o, t, k) { const a = o.a + o.w * t * 0.035; cam.set(o.m.x + Math.sin(a) * o.r, 0, o.m.z + Math.cos(a) * o.r); cam.y = Math.max(gy(cam.x, cam.z), o.m.y) + lerp(24, 11, k); look.copy(o.m); return 44; } },
    volley: { b(o) { const r = archers(); if (!r) return false; o.r = r; o.s = W.range(-10, 10); }, f(o, t, k) { const c = new V3(o.r.cx, gy(o.r.cx, o.r.cz), o.r.cz); cam.copy(F(o.r.face, -13 + t * 0.5, o.s * 0.6, 2.7, c)); look.copy(F(o.r.face, 40, 0, lerp(7, 15, smooth(0.05, 0.5, k)), c)); return 54; } },
    lines: { b(o) { const L = g.army.regs.filter((r) => !r.gone && r.alive > 40 && r.mode !== 'rout' && !r.onWall); if (!L.length) return false; o.r = W.pick(L); o.w = W.rnd() < 0.5 ? 1 : -1; }, f(o, t, k) { const c = new V3(o.r.cx, gy(o.r.cx, o.r.cz), o.r.cz); cam.copy(F(o.r.face, 11, o.w * (15 - t * 1.5), 1.7, c)); look.copy(F(o.r.face, -4, o.w * (6 - t * 1.5), 1.6, c)); return 42; } },
    wall: { b(o) { o.x = W.range(-40, 10); }, f(o, t, k) { const L = g.field.wall; cam.set(o.x + t * 1.6, L.top + 2.6, L.z - 1.2); look.set(o.x + t * 1.6 + 16, L.top - 2, L.z + 22); return 54; } },
    ladders: { b(o) { o.x = W.pick([-40, 34, -82]); }, f(o, t, k) { const L = g.field.wall; cam.set(o.x + 12 - t * 0.7, gy(o.x, L.z + 26) + 2.2, L.z + 25); look.set(o.x, L.base + 8 + k * 3, L.z + 3); return 52; } },
    sky: { b(o) {}, f(o, t, k) { cam.copy(F(subYaw, -11, 2, 0.9)); look.copy(F(subYaw, 12, 0, 5.5)); return 58; } },
  };
  function force(n, secs) { shotNow = null; next = { n, secs }; }
  let next = null;
  const solid = (p, r = 3.6) => !!near(p.x, p.z, r) && p.y - gy(p.x, p.z) < 11;
  function hidden() { // hill or tree between the lens and the rider
    for (let i = 1; i < 9; i++) { const u = i / 9, x = lerp(cam.x, sub.x, u), z = lerp(cam.z, sub.z, u), y = lerp(cam.y, sub.y + 1.5, u); if (y < gy(x, z) + 0.1) return true; if (u < 0.85 && y - gy(x, z) < 8 && near(x, z, 1.1)) return true; }
    return false;
  }
  const noRider = { fight: 1, sweep: 1, volley: 1, lines: 1, wall: 1, ladders: 1 };
  function choose() {
    for (let tries = 0; tries < 14; tries++) {
      let n, secs; if (next) { n = next.n; secs = next.secs; next = null; } else if (li < list.length) { [n, secs] = list[li++]; } else { { let q = 0; do n = W.pick(pool); while (recent.includes(n) && q++ < 12); recent.push(n); if (recent.length > Math.min(4, new Set(pool).size - 1)) recent.shift(); } secs = W.range(6, 10); }
      secs ||= 8; const s = S[n], o = { n, secs, t: 0 }; if (s.b(o) === false) continue;
      s.f(o, 0, 0); clampCam(); if (solid(cam) || (!noRider[n] && hidden())) { if (tries < 13) continue; }
      if (!noRider[n]) { s.f(o, secs * 0.0 + 0.01, 0.01); } last = n; blind = 0; return o;
    }
    const o = { n: 'chase', secs: 5, t: 0 }; S.chase.b(o); last = 'chase'; blind = 0; return o;
  }
  let last = ''; const recent = [];
  function clampCam() {
    let f = Math.max(gy(cam.x, cam.z), gy(cam.x + 1.5, cam.z), gy(cam.x - 1.5, cam.z), gy(cam.x, cam.z + 1.5), gy(cam.x, cam.z - 1.5)) + 0.5; if (g.field.water != null) f = Math.max(f, g.field.water + 0.45);
    const L = g.field.wall; if (L && cam.x > L.x0 - 2 && cam.x < L.x1 + 2 && Math.abs(cam.z - L.z) < L.thick / 2 + 4) f = Math.max(f, L.top + 1.7);
    if (cam.y < f) cam.y = f;
  }
  function film(camera, dt, t) {
    const k = Math.min(1, dt * 14); sub.x = lerp(sub.x, P.pos.x, k); sub.z = lerp(sub.z, P.pos.z, k); sub.y = lerp(sub.y, P.pos.y, Math.min(1, dt * 6));
    if (sub.distanceTo(P.pos) > 12) sub.copy(P.pos); subYaw += angDiff(subYaw, P.yaw) * Math.min(1, dt * 2.6);
    tack.pose(P, dt, W.time); gamePos.copy(camera.position); gameFov = camera.fov; saved = true;
    if (!shotNow || shotNow.t >= shotNow.secs) shotNow = choose();
    const o = shotNow; let fov = S[o.n].f(o, o.t, clamp(o.t / o.secs, 0, 1)); o.t += dt;
    const h = 0.018 * (noRider[o.n] ? 1.6 : 1), w = W.time; cam.x += Math.sin(w * 1.1) * h; cam.y += Math.sin(w * 1.7 + 2) * h; look.y += Math.sin(w * 0.9) * h * 2; clampCam();
    const bad = solid(cam, 2.6) || (!noRider[o.n] && hidden()); blind = bad ? blind + dt : 0; if (blind > 0.7 && o.t > 1.5) { o.t = o.secs; }
    // too close to a man on foot: the camera rises over his head rather than looking at his back
    let dn = 9; g.army.near(cam.x, cam.z, 3.2, (j, d2) => { const d = Math.sqrt(d2); if (d < dn && Math.abs(g.army.py[j] - cam.y) < 3) dn = d; return false; });
    const want = dn < 3.2 ? Math.max(0, gy(cam.x, cam.z) + 3.1 - cam.y) * clamp((3.2 - dn) / 1.1, 0, 1) : 0; boom = o.t <= dt * 1.5 ? want : lerp(boom, want, Math.min(1, dt * 3.5));
    camera.position.copy(cam); camera.position.y += boom; camera.up.set(0, 1, 0); camera.lookAt(look);
    if (camera.aspect < 1) fov = Math.min(74, fov * 1.5); camera.fov = fov; camera.updateProjectionMatrix(); camera.updateMatrixWorld();
    dust(dt);
  }
  // a little light bounced back from behind the lens, so a horse against the sun still shows its coat
  const fill = new THREE.DirectionalLight('#dfe8f4', 0.9); g.scene.add(fill, fill.target);
  // Dust and smoke over the press, so the size of it shows from far off.
  let dustT = 0; const dustC = {};
  function dust(dt) {
    if ((dustT -= dt) > 0 || !g.army) return; dustT = 0.07; if (Math.random() < 0.6 && g.world.wFires?.length) { const f = W.pick(g.world.wFires); if (f.distanceTo(g.camera.position) < 260) g.fx.fireSmoke(f); } const id = g.place, c = dustC[id] ||= new THREE.Color({ ford: '#b9b7a8', longbow: '#b3a58c', steppe: '#dcb27a', pass: '#6a5560' }[id]);
    const r = W.pick(g.army.regs); if (r.gone || r.alive < 20 || r.onWall) return; const busy = r.mode === 'charge' || r.mode === 'melee' || r.mode === 'circle' || r.mode === 'assault'; if (!busy && Math.random() < 0.7) return;
    const x = r.cx + (Math.random() - 0.5) * 26, z = r.cz + (Math.random() - 0.5) * 16; g.fx.smoke.emit(x, gy(x, z) + 1, z, (Math.random() - 0.5) * 1.5 + 0.6, 0.5, (Math.random() - 0.5), c, id === 'steppe' ? 9 : 6, 5 + Math.random() * 3, { grow: 1.7, drag: 0.4, alpha: id === 'steppe' ? 0.2 : 0.1 });
  }
  // The game's own camera carries on from where it was, not from where the crew left it.
  const before = () => { if (saved) { g.camera.position.copy(gamePos); g.camera.fov = gameFov; saved = false; } };
  g.draw = (r, scene, camera, dt) => {
    if (!mood) return; shared.uTime.value = W.time % 3600; const s = g.sun, d = new V3(); camera.getWorldDirection(d); d.y = 0; d.normalize();
    // the shadow map follows what is in frame, on whole texels so edges stay still
    const c = d.multiplyScalar(48).add(camera.position), R = 72, u = R * 2 / s.shadow.mapSize.x * 8; c.x = Math.round(c.x / u) * u; c.z = Math.round(c.z / u) * u; c.y = gy(c.x, c.z);
    const L = s.shadow.camera; if (L.right !== R) { L.left = L.bottom = -R; L.right = L.top = R; L.near = 20; L.far = 700; L.updateProjectionMatrix(); s.shadow.bias = -0.0007; s.shadow.normalBias = 0.35; if (!small) { s.shadow.mapSize.set(4096, 4096); s.shadow.map?.dispose(); s.shadow.map = null; } }
    fill.position.copy(camera.position); fill.target.position.copy(sub); fill.target.updateMatrixWorld(); fill.intensity = g.place === 'pass' ? 0.7 : 1.1;
    s.position.copy(c).addScaledVector(g.world.sunDir, 300); s.target.position.copy(c); s.target.updateMatrixWorld();
    if (g.tone) g.tone.value.set(...(g.place === 'pass' ? [0.36, 0.32, 0.5, 0.5] : [0.95, 0.92, 0.88, 0.6])); // smoke takes the light of the place
    finish.draw(scene, camera, mood, g.world.sunDir, W.time, white);
  };

  // ---------------------------------------------------------------- chapters
  let leaving = false, through = false, homeward = false; g.throughPortal = () => { if (leaving) through = true; };
  function ride(o) {
    return {
      title: o.title, say: o.say, secs: o.secs,
      enter() {
        goTo(o.at); list = o.shots || []; li = 0; pool = o.pool || ['chase', 'low', 'side', 'front', 'pass', 'crane', 'orbit', 'epic', 'fight', 'sweep']; book = (o.magic || []).map((m) => ({ ...m })); cast = null; aimAt = null; through = false; homeward = false; leaving = !!o.leave; next = null; last = '';
        const pts = clear(o.path());
        if (o.arrive) { const y = home.yaw; put(home.px - Math.sin(y) * 7, home.pz - Math.cos(y) * 7, y, 1.5); } else { const a = pts[0], b = pts[1]; put(a[0], a[1], Math.atan2(b[0] - a[0], b[1] - a[1]), [0, 1.5, 4, 8, 13][Math.min(4, a[2] || 3)]); }
        route(pts, o);
      },
      step(dt, t) {
        before(); const off = hands(dt); magic(t, dt, off);
        if (leaving) { const d = Math.hypot(P.pos.x - home.px, P.pos.z - home.pz); const going = path && at > path.n * 0.75; white = going ? smooth(13, 3.5, d) : 0; if (going && d < 42 && !homeward) { homeward = true; force('chase', 12); } }
        return through || (path && path.done && !o.stay && t > 8);
      },
      shot: film,
    };
  }
  const out = (d, s = 0) => [home.px + Math.sin(home.yaw) * d + Math.cos(home.yaw) * s, home.pz + Math.cos(home.yaw) * d - Math.sin(home.yaw) * s];
  const back = (pace = 4) => [[...out(70, 26), pace], [...out(34), pace], [...out(12), 3], [...out(-1), 3], [...out(-14), 3]];

  const ford1 = { at: 'ford', title: 'The ford', say: 'Glen of Corrach Bàn', secs: 135, arrive: 1,
    path: () => [[...out(-6), 1], [...out(14), 1], [...out(34), 2], [-222, -150, 3], [-262, -100, 3], [-330, -92, 3], [-400, -130, 3, 'log'], [-452, -190, 3], [-455, -262, 2], [-400, -318, 3], [-330, -322, 3, 'log'], [-250, -300, 4], [-160, -262, 4], [-70, -222, 4, 'log'], [20, -190, 4], [110, -176, 4], [200, -196, 3], [262, -226, 3], [330, -210, 3], [380, -170, 2]],
    shots: [['front', 9], ['crane', 11], ['side', 8], ['pass', 7], ['epic', 8], ['low', 7], ['sweep', 9], ['chase', 7]], pool: ['side', 'pass', 'low', 'epic', 'front', 'orbit', 'sweep', 'crane', 'fight', 'chase'] };
  const ford2 = { at: 'ford', title: 'Through the water', secs: 150, leave: 1,
    path: () => [[-420, -90, 3], [-380, -40, 4], [-342, -12, 4], [-318, 14, 3], [-300, 46, 3], [-322, 96, 4], [-280, 158, 4], [-200, 170, 4], [-110, 192, 4], [-40, 184, 4, 'log'], [40, 172, 4], [110, 178, 4], [220, 170, 4], [316, 130, 4], [330, 70, 4], [318, 24, 3], [300, -14, 3], [290, -60, 4], [250, -140, 4], [130, -164, 4], [0, -166, 4], [-90, -172, 4], [-172, -178, 4], ...back()],
    shots: [['pass', 7], ['low', 8], ['side', 7], ['lines', 7], ['chase', 7], ['duel', 1], ['sweep', 8], ['epic', 8], ['fight', 8]], pool: ['side', 'low', 'pass', 'front', 'epic', 'fight', 'lines', 'volley', 'crane', 'sweep'],
    magic: [{ t: 34, s: 'fire', max: 130 }, { t: 58, s: ['thunder', 'fire'], max: 130 }] };
  const wood1 = { at: 'longbow', title: 'Hollowmere Wood', say: 'Hollowmere Wood, in the rain', secs: 140, arrive: 1,
    path: () => [[...out(-6), 1], [...out(12), 1], [...out(30), 2], [-40, -268, 2], [-120, -250, 3], [-190, -216, 3, 'log'], [-216, -150, 3], [-196, -80, 3], [-226, -10, 3, 'log'], [-206, 60, 3], [-176, 130, 3], [-158, 190, 3, 'log'], [-172, 262, 3], [-150, 330, 3], [-80, 366, 3], [0, 372, 3]],
    shots: [['front', 9], ['crane', 10], ['low', 7], ['pass', 8], ['orbit', 9], ['side', 8]], pool: ['side', 'pass', 'low', 'front', 'chase', 'orbit', 'crane', 'volley', 'sweep'] };
  const wood2 = { at: 'longbow', title: 'The mud and the longbows', secs: 145, leave: 1,
    path: () => [[150, 300, 3], [140, 230, 4], [138, 150, 4], [134, 70, 4], [128, 0, 4], [130, -60, 4], [134, -112, 4, 'log'], [120, -196, 4], [60, -214, 3], [0, -218, 3], [-60, -212, 3], [-118, -190, 4], [-134, -130, 4], [-128, -60, 4], [-90, -12, 3], [-20, -14, 3], [60, -20, 3], [124, -50, 4], [140, -120, 4], [100, -216, 4], [40, -250, 4], ...back()],
    shots: [['volley', 9], ['side', 7], ['fight', 8], ['low', 7], ['lines', 7], ['pass', 7], ['chase', 7], ['volley', 9]], pool: ['side', 'low', 'pass', 'front', 'volley', 'fight', 'lines', 'sweep', 'epic', 'crane'],
    magic: [{ t: 26, s: 'thunder', max: 120 }, { t: 86, s: ['gale', 'fire'], max: 80 }, { t: 104, s: 'thunder', max: 110 }] };
  const circle = (r, a0, a1, n, pace) => Array.from({ length: n }, (_, i) => { const a = a0 + (a1 - a0) * i / (n - 1); return [Math.sin(a) * r, Math.cos(a) * r, pace]; });
  const grass1 = { at: 'steppe', title: 'The Sea of Grass', say: 'The Sea of Grass', secs: 150, arrive: 1,
    path: () => [[...out(-6), 1], [...out(14), 2], [...out(40), 3], [-300, -120, 4], [-330, -40, 4], [-300, 50, 4], [-230, 110, 4], ...circle(172, -1.1, 3.4, 22, 4), [-60, -260, 3], [-180, -300, 3], [-320, -330, 3], [-430, -260, 2]],
    shots: [['front', 9], ['crane', 12], ['sky', 8], ['side', 9], ['epic', 9], ['low', 8], ['pass', 7], ['sweep', 9]], pool: ['side', 'low', 'pass', 'front', 'sky', 'epic', 'sweep', 'lines', 'crane', 'chase', 'orbit'] };
  const grass2 = {  at: 'steppe', title: 'The ring of wagons', secs: 145, leave: 1,
    path: () => { const n = 1.18, ux = Math.sin(n), uz = Math.cos(n), c = (d) => [ux * 37 - uz * d, uz * 37 + ux * d]; const h = Math.sqrt(52 * 52 - 37 * 37); return [[...c(-210), 4], [...c(-140), 4], [...c(-90), 4], [...c(-h - 1), 4, 'cart'], [...c(-10), 4], [...c(14), 4], [...c(h - 1), 4, 'cart'], [...c(80), 4], [...c(130), 4], [120, 210, 4], [230, 262, 3], [330, 250, 3], [392, 200, 3], [330, 110, 4], [240, 60, 4], ...circle(186, 1.45, 3.75, 13, 4), [-170, -220, 4], ...back()]; },
    shots: [['chase', 6], ['low', 4.5], ['front', 7], ['sweep', 8], ['pass', 7], ['side', 8], ['orbit', 8]], pool: ['side', 'low', 'pass', 'front', 'sky', 'epic', 'fight', 'lines', 'sweep', 'chase'],
    magic: [{ t: 27, s: 'fire', max: 150 }, { t: 78, s: ['fire', 'thunder'], max: 150 }, { t: 98, s: 'gale', max: 120 }] };
  const night1 = { at: 'pass', title: 'The night of ladders', say: 'Skarnhold Pass', secs: 140, arrive: 1,
    path: () => [[...out(-6), 1], [...out(12), 1], [...out(34), 2], [44, 236, 3], [70, 190, 3], [82, 130, 3], [84, 84, 3], [72, 40, 3], [40, 22, 3], [0, 20, 3], [-40, 22, 3], [-72, 40, 3], [-84, 86, 3], [-82, 140, 3], [-66, 196, 3], [-30, 236, 3], [10, 262, 2], [40, 290, 2]],
    shots: [['front', 9], ['crane', 12], ['sweep', 10], ['side', 8], ['wall', 9], ['chase', 7], ['ladders', 9]], pool: ['side', 'low', 'front', 'ladders', 'wall', 'fight', 'sweep', 'chase', 'epic', 'lines', 'sky'] };
  const night2 = { at: 'pass', title: 'Fire on the snow', secs: 140, leave: 1,
    path: () => [[-60, 330, 3], [-74, 270, 4], [-82, 200, 4], [-84, 130, 4], [-78, 74, 4], [-60, 34, 3], [-20, 22, 3], [30, 22, 3], [66, 36, 3], [82, 80, 4], [84, 150, 4], [76, 220, 4], [40, 262, 4], [-10, 250, 4], [-50, 220, 3], [-20, 190, 3], [40, 200, 3], [70, 232, 4], [64, 262, 4], ...back(3).slice(1)],
    shots: [['chase', 6], ['volley', 8], ['low', 7], ['ladders', 8], ['side', 7], ['wall', 9], ['fight', 8], ['sweep', 9]], pool: ['side', 'low', 'front', 'ladders', 'wall', 'fight', 'sweep', 'volley', 'epic', 'sky'],
    magic: [{ t: 14, s: 'fire', max: 90 }, { t: 40, s: ['thunder', 'fire'], max: 90 }, { t: 74, s: ['fire', 'thunder', 'gale'], max: 90 }, { t: 100, s: 'hearten', max: 160 }] };

  const loud = (o, title, secs, list, magicList, shots) => ({ ...o, title, say: undefined, arrive: 0, leave: 0, secs, path: () => o.path().slice(...list), magic: magicList, shots, pool: ['side', 'low', 'pass', 'front', 'duel', 'chase', 'fight', 'sweep'] });
  const calm = (o, title, say, secs, pts, shots) => ({ at: o.at, title, say, secs, stay: 1, path: () => pts, shots, pool: ['side', 'orbit', 'epic', 'front', 'low', 'crane', 'chase', 'pass'], magic: [] });

  W.plays('fray-ride', { styles: {
    long: { title: 'The long ride', chapters: [ford1, ford2, wood1, wood2, grass1, grass2, night1, night2].map(ride) },
    magic: { title: 'Storm on horseback', chapters: () => [
      loud(night2, 'Skarnhold Pass', 62, [0, 14], [{ t: 6, s: ['fire', 'fire'], max: 90 }, { t: 15, s: ['thunder', 'fire'], max: 90 }, { t: 25, s: ['fire', 'gale', 'fire'], max: 90 }, { t: 37, s: ['thunder', 'fire'], max: 100 }, { t: 48, s: ['fire', 'thunder', 'gale'], max: 100 }], [['chase', 5]]),
      loud(grass2, 'The Sea of Grass', 60, [0, 14], [{ t: 7, s: ['fire', 'thunder'], max: 150 }, { t: 22, s: ['gale', 'fire'], max: 140 }, { t: 34, s: ['fire', 'thunder'], max: 150 }, { t: 46, s: ['fire', 'fire'], max: 150 }], [['low', 6]]),
      loud(wood2, 'Hollowmere Wood', 58, [0, 14], [{ t: 5, s: ['thunder'], max: 120 }, { t: 13, s: ['fire', 'gale'], max: 110 }, { t: 24, s: ['thunder', 'fire'], max: 110 }, { t: 38, s: ['fire', 'fire'], max: 110 }, { t: 49, s: ['thunder', 'gale'], max: 110 }], [['side', 5]]),
      loud(ford2, 'The ford', 60, [0, 14], [{ t: 12, s: ['fire', 'thunder'], max: 150 }, { t: 24, s: ['fire', 'fire'], max: 140 }, { t: 34, s: ['thunder', 'fire'], max: 140 }, { t: 46, s: ['hearten'], max: 160 }, { t: 53, s: ['fire', 'thunder'], max: 140 }], [['pass', 6]]),
    ].map(ride) },
    calm: { title: 'Far from the noise', chapters: () => [
      calm(ford1, 'Heather', 'The quiet way round', 85, [[300, -330, 2], [350, -270, 2], [392, -220, 3], [418, -160, 3], [430, -100, 2], [452, -50, 2], [510, -20, 3], [580, -14, 3], [650, -40, 3], [700, -100, 2], [716, -170, 2]], [['epic', 10], ['side', 10], ['orbit', 10], ['crane', 11]]),
      calm(wood1, 'Under the leaves', '', 80, [[-250, 260, 2], [-272, 200, 2], [-300, 140, 2, 'log'], [-290, 80, 3], [-310, 10, 3], [-340, -60, 2], [-320, -130, 2], [-280, -200, 3], [-230, -260, 3], [-150, -300, 2]], [['low', 10], ['pass', 9], ['orbit', 11], ['front', 9]]),
      calm(grass1, 'Evening', 'Evening on the steppe', 90, [[-620, 120, 3], [-560, 60, 3], [-520, -20, 4], [-470, -100, 4], [-430, -190, 3], [-400, -270, 2], [-330, -300, 2], [-250, -300, 2], [-190, -330, 3], [-120, -400, 3], [-40, -460, 3]], [['epic', 11], ['side', 10], ['sky', 9], ['orbit', 11], ['crane', 12]]),
      calm(night1, 'Snowlight', '', 70, [[20, 560, 2], [36, 500, 2], [30, 440, 2], [10, 380, 3], [-6, 330, 2], [10, 290, 1], [24, 270, 1]], [['side', 10], ['sky', 10], ['orbit', 11], ['epic', 10]]),
    ].map(ride) },
    hosts: { title: 'The hosts', chapters: () => [[ford1, 55], [wood2, 50], [grass2, 55], [night1, 60]].map(([o, secs], i) => ({ ...o, arrive: 0, leave: 0, stay: 1, secs, say: ['The Clash at the Ford', 'The Mud and the Longbows', 'The Ring of Wagons', 'The Night of Ladders'][i], magic: [], shots: [], path: () => o.path().slice(3, 12), pool: ['fight', 'sweep', 'volley', 'lines', 'fight', 'epic', 'side'].concat(o.at === 'pass' ? ['wall', 'ladders'] : []) })).map(ride) },
    ...battles({ g, tack, dress, shape, small }), // the big set pieces: watch-battles.js
  } });
  W.begin();
}
