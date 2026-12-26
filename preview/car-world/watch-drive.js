// Watch me play: the drives. ../shared/watch.js runs them; watch-look.js dresses the Highlands for the camera.
// The car is driven through the ordinary controls (a virtual controller) with the game's own handling:
// these lines only decide which road to take, how fast to take it, and where the cameras stand.
import * as THREE from 'three';
import { roads, ground, groundRaw, roadAt, PORTAL, ACTIVITIES, collidersNear, LOCH, ISLAND, coastZ, HALF, seasonBlend } from './world.js';
import { byId } from './catalog.js';
import { clamp, lerp, smooth } from './noise.js';
import { Look, soften } from './watch-look.js';

if (window.Watch && window.Watch.ride) start(window.Watch);

function start(W) {
  const g = W.g, B = W.B, V3 = THREE.Vector3, small = innerWidth < 1000;
  W.css('#hud,#title,#gui,#loading,#pause,#bigmapw,#flash{display:none!important}');
  let look = null; g.soften = soften;
  const wrap = W.wrap, gy = (x, z) => ground(x, z, g.world.isFrozen()).y;
  const road = (id) => roads.find((r) => r.id === id);

  // ---------------------------------------------------------------- the way to go
  // legs: [road id, from, to] as fractions of its length (from > to drives it backwards; the ring may run past 1),
  // or [x, z] points for open ground.
  let way = null, at = 0, stuck = 0, wob = 0, off = 0, flick = 0, mistakes = 0;
  function plan(legs, o = {}) {
    const raw = [], half = [];
    for (const L of legs) {
      if (typeof L[0] === 'number') { raw.push(new V3(L[0], 0, L[1])); half.push(L[2] || 6); continue; }
      const r = road(L[0]), a = Math.round(L[1] * r.n), b = Math.round(L[2] * r.n), n = Math.max(2, Math.round(Math.abs(b - a) / 5));
      for (let k = 0; k <= n; k++) { let i = Math.round(a + (b - a) * k / n); i = r.closed ? ((i % r.n) + r.n) % r.n : clamp(i, 0, r.n - 1); const p = new V3(r.xs[i], 0, r.zs[i]); if (raw.length && raw[raw.length - 1].distanceTo(p) < 5) continue; raw.push(p); half.push(r.half); }
    }
    // the line through the bends: pull it taut, but never closer than a car's width to the edge
    const line = raw.map((p) => p.clone()), room = o.room ?? 2.5;
    if (o.taut !== 0) for (let it = 0; it < (o.taut || 90); it++) for (let i = 1; i < line.length - 1; i++) {
      const m = line[i - 1].clone().add(line[i + 1]).multiplyScalar(0.5), d = m.sub(raw[i]), lim = Math.max(0.2, half[i] - room), l = d.length(); if (l > lim) d.multiplyScalar(lim / l); line[i].copy(raw[i]).add(d);
    }
    const c = new THREE.CatmullRomCurve3(line, false, 'centripetal'), n = Math.round(c.getLength() / 2), P = c.getSpacedPoints(n), xs = P.map((p) => p.x), zs = P.map((p) => p.z), k = new Float32Array(n + 1), dir = new Float32Array(n + 1);
    for (let i = 0; i <= n; i++) { const a = Math.max(0, i - 1), b = Math.min(n, i + 1); dir[i] = Math.atan2(xs[b] - xs[a], zs[b] - zs[a]); }
    for (let i = 0; i <= n; i++) { const a = Math.max(0, i - 4), b = Math.min(n, i + 4); k[i] = wrap(dir[b] - dir[a]) / ((b - a) * 2 || 1); }
    // how sharply the road falls away: over a brow too fast and the wheels leave it
    const ys = xs.map((x, i) => gy(x, zs[i])); for (let q = 0; q < 4; q++) for (let i = 1, a = ys[0]; i < n; i++) { const b = ys[i]; ys[i] = (a + 2 * b + ys[i + 1]) / 4; a = b; } const lift = new Float32Array(n + 1); for (let i = 5; i <= n - 5; i++) lift[i] = Math.max(0, -(ys[i + 5] - 2 * ys[i] + ys[i - 5]) / 100, -(ys[i + 3] - 2 * ys[i] + ys[i - 3]) / 36);
    way = { xs, zs, k, dir, n, o, lift, done: false }; at = 0; stuck = 0;
  }
  const ahead = (m) => Math.min(way.n, at + Math.max(0, Math.round(m / 2)));

  // ---------------------------------------------------------------- the driver's hands and feet
  function drive(dt, t) {
    const car = g.car; if (!car || !way) return;
    const p = car.pos, v = car.speed, h = car.heading(), o = way.o, spec = car.spec;
    let best = 1e9, bi = at; for (let i = Math.max(0, at - 3); i < Math.min(way.n, at + 26); i++) { const d = (way.xs[i] - p.x) ** 2 + (way.zs[i] - p.z) ** 2; if (d < best) { best = d; bi = i; } }
    at = bi; off = Math.sqrt(best); if (at >= way.n - Math.max(8, Math.round(v * 1.7))) way.done = true;
    // how fast may the bends ahead be taken?
    const kind = car.wheels[0].surface, winter = g.winter || 0, grip = { tarmac: spec.grip * (1 - 0.22 * winter), gravel: spec.dirtGrip * 0.8 * (1 - 0.18 * winter), verge: 0.75, grass: 0.66 * spec.dirtGrip, ice: 0.3 * spec.grip }[kind] ?? 0.7;
    const lat = 9.6 * grip * (o.push || 0.8), slow = 6.5 * Math.min(1, grip * 1.05); let vmax = o.top || 30;
    for (let i = at; i < Math.min(way.n, at + 110); i += 2) { const K = Math.abs(way.k[i]), cv = way.lift[i], hop = crests.some((c) => i > c.i - 22 && i < c.i + 16); if (K < 0.002 && cv < 0.002) continue; const vc = Math.min(K < 0.002 ? 99 : Math.sqrt(lat / K), cv < 0.002 ? 99 : hop && o.crests ? (o.leap || 24) : Math.sqrt(9.6 / cv)), d = Math.max(0, (i - at) * 2 - 5); vmax = Math.min(vmax, Math.sqrt(vc * vc + 2 * slow * d)); }
    if (o.lift) for (const L of o.lift) { const d = (L[0] - at) * 2; if (d > -20 && d < 90) vmax = Math.min(vmax, Math.sqrt(L[1] ** 2 + 2 * slow * Math.max(0, d))); }
    if (t < 2.5 && o.roll !== 1) vmax = Math.min(vmax, v + 4);
    // where to point it: chase a spot down the road
    const look = clamp(5 + v * (o.reach || 0.58), 6, 46), q = ahead(look), dx = way.xs[q] - p.x, dz = way.zs[q] - p.z, L = Math.hypot(dx, dz) || 1;
    wob += dt; const course = v > 5 ? lerp(h, h + wrap(Math.atan2(car.vel.x, car.vel.z) - h), 0.35) : h;
    const a = wrap(Math.atan2(dx, dz) - course), max = 0.62 / (1 + v / 14) + 0.06; let s = -Math.atan(2 * car.model.wheelbase * Math.sin(a) / L * 1.15) / max; // the game's stick: right is positive
    s += (car.w.y - v * way.k[Math.min(way.n, at + 2)]) * (o.slide ? 0.06 : 0.15); // hands that feel the tail move
    s += 0.012 * Math.sin(wob * 1.3) + 0.008 * Math.sin(wob * 3.1);
    // showing off: a flick of the handbrake into a proper bend, then power through it
    let hand = 0, gas = clamp((vmax - v) * 0.45 + 0.12, 0, 1), brake = v > vmax + 0.8 ? clamp((v - vmax) * 0.28, 0.12, 1) : 0;
    if (o.slide) {
      const e = Math.min(way.n, at + Math.round(v * 0.42)), K = way.k[e]; flick -= dt;
      const D = car.drift, A = Math.abs(D), dir = Math.sign(K);
      if (Math.abs(K) > 0.015 && v > 9 && v < 24 && v < vmax + 1.2 && flick < -1.3 && A < 0.2 && off < 1.6 && car.grounded >= 3) flick = 0.28 * Math.min(1, 16 / v);
      if (flick > 0 && A > 0.11) flick = 0;
      if (flick > 0) { hand = 1; brake = 0; gas = 0.35; s += -dir * 0.4; }
      else if (A > 0.14 && v > 7) { // hold it there: enough opposite lock, enough power
        s += clamp((A - 0.24) * 2.6, -0.2, 1) * Math.sign(D) + clamp((car.w.y - v * way.k[Math.min(way.n, at + 3)]) * 0.95, -1, 1); gas = clamp(0.85 - Math.max(0, A - 0.34) * 2.4 - Math.max(0, off - 1.2) * 0.25, 0.08, 0.9); if (v > vmax + 2) gas = Math.min(gas, 0.25); if (v > vmax + 6) brake = 0.25; else brake = off > 3 ? 0.3 : 0; if (A > 0.62 && v > 12 && !o.loose) { gas = 0; brake = 0; } if (off > 3.2 && !o.loose) { gas = Math.min(gas, 0.12); brake = A > 0.5 ? 0.1 : 0.45; } }
    }
    else if (Math.abs(car.drift) > 0.1 && v > 12) { gas *= clamp(1 - (Math.abs(car.drift) - 0.1) * 5, 0.05, 1); brake *= 0.4; }
    if (kind === 'ice') { gas = Math.min(gas, v < 6 ? 0.45 : Math.abs(car.drift) > 0.2 ? 0.34 : 0.55); brake = Math.min(brake, 0.35); }
    if (car.grounded < 2) { gas = 0.5; brake = 0; s *= 0.3; }
    if (o.stopAt && at * 2 > o.stopAt) { gas = 0; brake = v > 0.6 ? 0.45 : 0; hand = v < 0.8 ? 1 : 0; }
    s = clamp(s, -1, 1); const st = Math.sign(s) * Math.pow(Math.abs(s), 1 / 1.4); W.stick(Math.abs(st) < 0.01 ? 0 : st * 0.88 + Math.sign(st) * 0.12, 0);
    pedal(B.RT, brake > 0 ? 0 : gas, dt); pedal(B.LT, brake, dt); W.press(B.A, hand);
    g.tell = { v, off, drift: car.drift, vmax, s, gas, brake, hand, at, n: way.n, K: way.k[ahead(v * 0.5)], surf: kind, a, mistakes, x: p.x, z: p.z, y: p.y, gr: car.grounded, hits: car.hits, up: car.w.y };
    // a rare muddle: quietly back on the road between cuts
    if ((v < (o.loose ? 1.2 : 3.5) && !(o.stopAt && at * 2 > o.stopAt) && t > 3) || off > (o.loose ? 45 : 9) || (off > 5 && v < 8 && !o.loose) || car.upsideT > 0.6) { if ((stuck += dt) > 1.3) { stuck = 0; mistakes++; W.cut(() => { set(Math.min(way.n - 2, at + 6), 8); shotNow = null; }); } } else stuck = Math.max(0, stuck - dt);
  }
  const feet = {}; function pedal(i, to, dt) { feet[i] = W.ease(feet[i] || 0, to, to > (feet[i] || 0) ? 7 : 12, dt); W.press(i, feet[i] < 0.02 ? 0 : feet[i]); }
  function set(i, v = 0) { const c = g.car, h = way.dir[i], x = way.xs[i], z = way.zs[i]; c.place(x, gy(x, z), z, h); c.pos.y = gy(x, z) + c.com.y + 0.02; c.vel.set(Math.sin(h) * v, 0, Math.cos(h) * v); for (const w of c.wheels) w.spinVel = v / w.rest; at = i; g.state.camInit = false; eye.init = false; }

  // ---------------------------------------------------------------- the camera crew
  const cam = new V3(), aim = new V3(), sub = new V3(), eye = { init: false, yaw: 0 }, tmp = new V3(); let cliffs = 0, shotNow = null, list = [], li = 0, pool = [], last = '', blind = 0, gameFov = 62, saved = false;
  const F = (f, s, y, yaw = eye.yaw) => tmp.set(sub.x + Math.sin(yaw) * f + Math.cos(yaw) * s, sub.y + y, sub.z + Math.cos(yaw) * f - Math.sin(yaw) * s).clone(); // s > 0: the car's left
  const side = () => (W.rnd() < 0.5 ? 1 : -1);
  const spot = (i) => { i = clamp(i, 0, way.n); return new V3(way.xs[i], gy(way.xs[i], way.zs[i]), way.zs[i]); }; // where the car will be
  const S = {
    game: { own: 1, b() {}, f() { return 0; } },
    bonnet: { b(o) { }, f(o, t) { const m = g.car.model, y = (m.spec.cabin.roof + 0.1), q = g.car.model.group.quaternion; cam.set(0, y - 0.28, 0.62).applyQuaternion(q).add(m.group.position); aim.set(0, y - 0.62, 14).applyQuaternion(q).add(m.group.position); return 62; } },
    // a man with a camera on the verge: the car comes, goes by, and leaves
    verge: { b(o) { const v = Math.max(8, g.car.speed), i = ahead(v * Math.min(3, o.secs * 0.45)), h = way.dir[i], s = o.s = side(), w = W.range(6.2, 8.5); o.p = new V3(way.xs[i] + Math.cos(h) * w * s, 0, way.zs[i] - Math.sin(h) * w * s); o.p.y = gy(o.p.x, o.p.z) + W.range(0.8, 1.7); o.see = spot(i - 7); }, f(o, t) { cam.copy(o.p); aim.copy(sub); aim.y += 0.55; return clamp(1500 / (cam.distanceTo(sub) * 2.1 + 9), 13, 52); } },
    // a long lens looking down the road
    lens: { b(o) { const i = ahead(Math.max(70, g.car.speed * o.secs * 0.95 + 26)), h = way.dir[i], s = side() * W.range(1.5, 5.4); o.p = new V3(way.xs[i] + Math.cos(h) * s, 0, way.zs[i] - Math.sin(h) * s); o.p.y = gy(o.p.x, o.p.z) + 1.9; o.see = spot(Math.round((at + i) / 2)); }, f(o, t) { cam.copy(o.p); aim.copy(sub); aim.y += 0.6; return clamp(700 / (cam.distanceTo(sub) + 14), 7, 30); } },
    wheel: { b(o) { o.s = side(); o.z = W.pick([-1, 1]); }, f(o, t, k) { const w = g.car.model.spec.width / 2; cam.copy(F(o.z > 0 ? -1.2 : -2.9 + k * 0.4, o.s * (w + 0.95), 0.42, g.car.heading())); aim.copy(F(o.z > 0 ? 4.6 : 3.2, o.s * (w + 0.1), 0.5, g.car.heading())); return 58; } },
    track: { b(o) { o.s = side(); o.d = W.range(5.4, 7.5); o.y = W.range(0.6, 1.5); }, f(o, t, k) { cam.copy(F(lerp(-1.6, 3.4, k), o.s * o.d, o.y)); aim.copy(F(lerp(0.6, -0.1, k), 0, 0.6)); return 44; } },
    nose: { b(o) { o.s = side() * W.range(0.8, 2.2); }, f(o, t, k) { cam.copy(F(lerp(7.2, 5.6, k), o.s, 0.75)); aim.copy(F(-1.5, 0, 0.75)); return 46; } },
    drone: { b(o) { o.s = W.range(-4, 4); o.h = W.range(5.5, 9); }, f(o, t, k) { cam.copy(F(-13 - k * 3, o.s * (1 - k * 0.6), o.h + k * 2)); aim.copy(F(12, 0, 0.5)); return 50; } },
    heli: { b(o) { o.a = eye.yaw + W.range(1.8, 4.4); o.w = side() * 0.09; o.r = W.range(36, 58); o.h = W.range(8, 15); }, f(o, t, k) { const a = o.a + o.w * t; cam.set(sub.x + Math.sin(a) * o.r, sub.y + o.h, sub.z + Math.cos(a) * o.r); aim.copy(sub); aim.y += 1; return 34; } },
    orbit: { b(o) { o.a = eye.yaw + W.range(0.5, 1) * side() + Math.PI * (W.rnd() < 0.5 ? 0 : 1); o.w = side() * 0.16; }, f(o, t) { const a = o.a + o.w * t; cam.set(sub.x + Math.sin(a) * 6.4, sub.y + 1.25, sub.z + Math.cos(a) * 6.4); aim.copy(sub); aim.y += 0.62; return 42; } },
    // from out over the drop, the coast laid open
    cliff: { b(o) { const cz = coastZ(sub.x) - sub.z; if (sub.z < 640 || (!(o.wide = !(cliffs++ % 2)) && cz > 75)) return false; if (o.wide) { const x = sub.x + Math.sin(eye.yaw) * 70; o.p = new V3(x, sub.y + W.range(17, 27), coastZ(x) + W.range(70, 95)); o.dx = Math.sin(eye.yaw) * 9; return; } const x = sub.x + Math.sin(eye.yaw) * 85; o.p = new V3(x, 0, coastZ(x) + W.range(34, 60)); o.p.y = sub.y + W.range(5, 17); o.dx = Math.sin(eye.yaw) * 9; }, f(o, t) { cam.set(o.p.x + o.dx * t, o.p.y, o.p.z); aim.copy(sub); aim.y -= 2.5; return o.wide ? 26 : clamp(1500 / (cam.distanceTo(sub) + 6), 9, 26); } },
    // planted under a crest, looking up as the car goes over
    crest: { b(o) { const L = o.i ?? (way.o.crest || at + 40), i = Math.min(way.n, L + 13), h = way.dir[i], s = side() * 5.6; o.p = new V3(way.xs[i] + Math.cos(h) * s, 0, way.zs[i] - Math.sin(h) * s); o.p.y = gy(o.p.x, o.p.z) + 0.8; o.see = spot(L); }, f(o, t) { cam.copy(o.p); aim.copy(sub); aim.y += 0.7; return clamp(1100 / (cam.distanceTo(sub) * 1.7 + 9), 16, 60); } },
    far: { b(o) { const e = way.o.view || [ISLAND.x, ISLAND.z]; if (Math.hypot(sub.x - e[0], sub.z - e[1]) > 460) return false; const a = Math.atan2(sub.x - e[0], sub.z - e[1]) + W.range(-0.25, 0.25), i = ahead(g.car.speed * o.secs * 0.5), x = way.xs[i], z = way.zs[i]; o.p = new V3(x + Math.sin(a) * 34, 0, z + Math.cos(a) * 34); o.p.y = Math.max(gy(o.p.x, o.p.z), gy(x, z)) + W.range(4, 8); o.e = new V3(e[0], gy(e[0], e[1]) + 8, e[1]); }, f(o, t) { cam.copy(o.p); aim.copy(sub).lerp(o.e, 0.12); return 40; } },
  };
  const wall = [];
  function clear(p, r = 1.6) { if (p.y - gy(p.x, p.z) > 13) return true; collidersNear(p.x, p.z, wall); for (const c of wall) if (Math.hypot(p.x - c.x, p.z - c.z) < c.r + (c.kind === 'tree' ? r * 1.5 : r)) return false; return true; }
  function hidden(to = sub) { for (let i = 1; i < 12; i++) { const u = i / 12, x = lerp(cam.x, to.x, u), z = lerp(cam.z, to.z, u), y = lerp(cam.y, to.y + 0.8, u); if (y < gy(x, z) + 0.05) return true; if (u < 0.92 && y - gy(x, z) < 9) { collidersNear(x, z, wall); for (const c of wall) if (c.kind !== 'post' && Math.hypot(x - c.x, z - c.z) < c.r + (c.kind === 'tree' ? 0.7 : 0.1)) return true; } } return false; }
  function floor() { let f = Math.max(gy(cam.x, cam.z), gy(cam.x + 1, cam.z), gy(cam.x - 1, cam.z), gy(cam.x, cam.z + 1), gy(cam.x, cam.z - 1)) + 0.32; const w = ground(cam.x, cam.z, false).water; if (w > -100) f = Math.max(f, w + 0.5); if (cam.y < f) cam.y = f; }
  let next = null; const force = (n, secs, x) => { shotNow = null; next = { n, secs, ...x }; };
  function choose() {
    for (let k = 0; k < 16; k++) {
      let n, secs, x = {}; if (next) { ({ n, secs, ...x } = next); next = null; } else if (li < list.length) [n, secs] = list[li++]; else { do n = W.pick(pool); while (n === last && pool.length > 1); secs = W.range(5.5, 9); }
      const o = { n, secs: secs || 7, t: 0, ...x }; if (S[n].b(o) === false) continue; if (!S[n].own) { S[n].f(o, 0, 0); floor(); if (n !== 'bonnet' && n !== 'wheel' && (!clear(cam) || hidden(o.see || sub))) continue; } last = n; blind = 0; return o;
    }
    last = 'game'; return { n: 'game', secs: 5, t: 0 };
  }
  function film(camera, dt) {
    const c = g.car; if (!c || g.mode !== 'drive') return; const p = c.model.group.position; if (!eye.init) { sub.copy(p); eye.yaw = c.heading(); eye.init = true; }
    sub.x = p.x; sub.z = p.z; sub.y = lerp(sub.y, p.y, Math.min(1, dt * 9)); const vh = c.speed > 5 ? Math.atan2(c.vel.x, c.vel.z) : c.heading(); eye.yaw += wrap(vh - eye.yaw) * Math.min(1, dt * 3.2);
    gameFov = camera.fov; saved = true; if (!shotNow || shotNow.t >= shotNow.secs) { shotNow = choose(); g.state.camInit = shotNow.n === 'game' ? false : g.state.camInit; }
    const o = shotNow, k = clamp(o.t / o.secs, 0, 1); let fov = S[o.n].f(o, o.t, k); o.t += dt; g.shotName = o.n; g.driver && (g.driver.root.visible = g.driver.ready && o.n !== 'bonnet');
    if (S[o.n].own) return;
    const bounce = c.wheels.some((w) => w.contact && w.surface === 'gravel') ? 0.02 : 0.008, w = W.time, near = o.n === 'wheel' || o.n === 'track' || o.n === 'nose' ? bounce * Math.min(1, c.speed / 20) : 0.004; cam.y += Math.sin(w * 23) * near * 0.5 + Math.sin(w * 1.3) * 0.01; cam.x += Math.sin(w * 17 + 1) * near * 0.4;
    if (o.n !== 'bonnet') { floor(); blind = !clear(cam, 0.9) || hidden() ? blind + dt : 0; if (blind > 0.8 && o.t > 1.2) o.t = o.secs; if ((o.n === 'verge' || o.n === 'crest' || o.n === 'lens') && o.t > 1.5 && cam.distanceTo(sub) > 90 && wrap(Math.atan2(sub.x - cam.x, sub.z - cam.z) - eye.yaw) ** 2 < 0.5) o.t = o.secs; }
    camera.up.set(0, 1, 0); camera.position.copy(cam); camera.lookAt(aim); if (camera.aspect < 1) fov = Math.min(76, fov * 1.5); camera.fov = fov; camera.updateProjectionMatrix(); camera.updateMatrixWorld();
  }

  // ---------------------------------------------------------------- chapters
  // season: 0 spring, 1 summer, 2 autumn, 3 winter (fractions past .7 turn towards the next)
  let grade = null;
  g.draw = (scene, camera, dt) => { if (look) look.draw(scene, camera, dt, g.garage && scene === g.garage.scene); };
  function run(o) {
    return {
      title: o.title, say: o.say, secs: o.secs,
      enter() {
        g.startDrive(o.car); if (o.legs) plan(o.legs(), { ...o }); grade = o; look.enter(o, g); g.state.seasonT = o.season; g.state.seasonTarget = null; g.world.applySeason(o.season); g.winter = Math.floor(o.season) % 4 === 3 ? 1 : 0;
        set(o.from || 0, o.v0 ?? 12); list = o.shots || []; li = 0; pool = o.pool || ['game', 'verge', 'lens', 'track', 'drone', 'wheel', 'nose', 'heli', 'bonnet', 'orbit']; shotNow = null; next = null; last = ''; feet[B.RT] = feet[B.LT] = 0; flick = 0;
      },
      step(dt, t) {
        if (saved) { g.camera.fov = gameFov; saved = false; }
        g.state.seasonT = o.season + (o.turn || 0) * Math.min(1, t / o.secs); drive(dt, t);
        if (o.at) for (const e of o.at) if (!e.done && at >= e.i) { e.done = true; e.f(); }
        if (o.crests) for (const cr of crests) { const d = (cr.i - at) * 2; if (!cr.done && d > 0 && d < Math.max(20, g.car.speed * 2.6)) { cr.done = true; force('crest', 4.6, { i: cr.i }); } }
        return way && way.done && !o.stay;
      },
      shot: film,
      leave() { W.release(); },
    };
  }
  let crests = [];
  // Where does this route go over a danger sign?
  function findCrests() { crests = []; for (const a of ACTIVITIES) if (a.kind === 'danger') { const r = a.r, i = a.crestI % r.n, x = r.xs[i], z = r.zs[i]; let b = 1e9, bi = -1; for (let k = 0; k <= way.n; k++) { const d = Math.hypot(way.xs[k] - x, way.zs[k] - z); if (d < b) { b = d; bi = k; } } if (b < 8) crests.push({ i: bi }); } return crests; }

  function garage(o) {
    let phase = 0, step = 0, gone = false; const gs = () => g.garage.state;
    return {
      title: 'The garage', say: o.say, secs: o.secs,
      enter() { g.enterGarage(); look.enter({ indoor: 1 }, g); gs().bay = o.bay; g.garage.bays.forEach((b, i) => { b.index = o.idx[i] ?? 0; }); g.garage.selectBay(o.bay); g.garage.refit(); phase = 0; step = 0; gone = false; gs().camPos.set(0, 0, 0); shotNow = null; },
      step(dt, t) {
        const S2 = o.script; if (step < S2.length && t > S2[step][0]) { W.tap(S2[step][1], 0.12); step++; }
        if (g.mode === 'drive' && !gone) gone = true; return gone;
      },
      shot(camera, dt, t) {
        if (g.mode !== 'garage') return; const bay = g.garage.bays[gs().bay], bx = bay.g.position.x, w = t % 11, k = w / 11, n = Math.floor(t / 11) % 3;
        const c = new V3(bx, 0.62, -5), a = n === 0 ? lerp(-0.9, 0.5, k) : n === 1 ? lerp(1.0, 0.35, k) : lerp(0.2, -0.75, k), r = n === 1 ? 4.0 : 5.0; camera.position.set(c.x + Math.sin(a) * r, n === 1 ? 0.55 : lerp(1.0, 1.5, k), c.z + Math.cos(a) * r); camera.lookAt(c); camera.fov = n === 1 ? 44 : 50; camera.updateProjectionMatrix();
      },
      leave() { W.release(); },
    };
  }

  const D = B.RIGHT, U = B.LEFT, SW = B.DOWN, GO = B.A;
  const cut = (o, x) => ({ ...o, say: undefined, ...x });
  const moor = { title: 'The moor road', say: 'Spring on the moor road', car: 'volta', season: 0.1, turn: 0.75, top: 33, push: 0.85, secs: 105, crests: 1, legs: () => [['ring', 0.985, 1.36]], shots: [['drone', 8], ['track', 7], ['verge', 7], ['game', 7], ['lens', 8], ['wheel', 6], ['heli', 9]] };
  const pass = { title: 'The pass', say: 'Bealach na Gaoithe', car: 'rosso', season: 1.1, turn: 0.4, top: 38, push: 0.86, slide: 0, secs: 100, legs: () => [['ring', 0.235, 0.66]], v0: 26, shots: [['heli', 9], ['game', 7], ['verge', 6], ['bonnet', 7], ['drone', 8], ['track', 6], ['lens', 7]] };
  const loch = { title: 'Loch and castle', say: 'Loch Ruadh', car: 'brackley', season: 1.86, turn: 0.35, top: 19, push: 0.62, secs: 90, taut: 30, legs: () => [['glen', 0.03, 0.97]], v0: 14, shots: [['far', 10], ['track', 9], ['verge', 8], ['orbit', 9], ['drone', 9], ['bonnet', 8], ['far', 9]], pool: ['far', 'verge', 'track', 'orbit', 'heli', 'nose', 'drone'] };
  const stage = { title: 'The forest stage', say: 'Coille Mhor, autumn', car: 'kestrel', season: 2.15, turn: 0.4, top: 25, push: 0.82, slide: 1, crests: 1, secs: 85, taut: 60, room: 2.0, legs: () => [['stage', 0.01, 0.99]], v0: 14, shots: [['drone', 7], ['verge', 6], ['wheel', 6], ['game', 7], ['nose', 6], ['verge', 6], ['track', 7]], pool: ['verge', 'game', 'wheel', 'drone', 'nose', 'track', 'lens', 'bonnet', 'heli'] };
  const icePts = () => { const P = [], c = Math.cos(LOCH.rot), s = Math.sin(LOCH.rot), at = (u, v) => [LOCH.x + u * LOCH.rx * c - v * LOCH.rz * s, LOCH.z + u * LOCH.rx * s + v * LOCH.rz * c, 14]; for (const [u, v] of [[-0.84, 0.0], [-0.7, 0.42], [-0.45, 0.6], [-0.18, 0.42], [-0.1, 0.0], [-0.24, -0.45], [-0.5, -0.6], [-0.72, -0.35], [-0.66, 0.15], [-0.42, 0.5], [-0.12, 0.62], [0.16, 0.66], [0.44, 0.68], [0.7, 0.5], [0.84, 0.1], [0.76, -0.4], [0.48, -0.66], [0.16, -0.7], [-0.14, -0.6], [-0.38, -0.25], [-0.36, 0.3], [-0.12, 0.6], [0.2, 0.7]]) P.push(at(u, v)); return P; };
  const ice = { title: 'On the ice', say: 'Winter. The loch is frozen.', car: 'taiga', loose: 1, season: 3.2, turn: 0.3, top: 18, push: 0.9, slide: 1, secs: 95, taut: 0, reach: 0.7, legs: icePts, v0: 10, view: [ISLAND.x, ISLAND.z], shots: [['heli', 9], ['track', 7], ['far', 8], ['orbit', 8], ['drone', 8], ['wheel', 6]], pool: ['heli', 'track', 'far', 'orbit', 'drone', 'game', 'nose', 'wheel'] };
  const snow = { title: 'Snow on the pass', car: 'halden', season: 3.12, turn: 0.2, top: 30, push: 0.8, secs: 95, legs: () => [['ring', 0.655, 0.3]], v0: 18, dusk: 0.5, shots: [['drone', 8], ['lens', 8], ['track', 7], ['heli', 9], ['wheel', 6]] };
  const coast = { title: 'The white cliffs', say: 'The White Cliffs', car: 'corvo', dusk: 0.35, season: 4.12, turn: 0.4, top: 32, push: 0.8, crests: 1, secs: 90, legs: () => [['ring', 0.64, 1.0]], v0: 20, view: [850, 838], shots: [['cliff', 10], ['track', 7], ['drone', 8], ['cliff', 10], ['verge', 6], ['game', 7], ['heli', 9]], pool: ['cliff', 'track', 'drone', 'verge', 'game', 'heli', 'lens', 'nose'] };
  const night = { title: 'Headlights', say: 'After dark', car: 'ardent', season: 5.1, turn: 0.1, night: 1, top: 23, push: 0.75, secs: 85, legs: () => [['glen', 0.97, 0.02]], v0: 16, shots: [['lens', 8], ['drone', 8], ['bonnet', 9], ['track', 8], ['far', 9], ['verge', 7]], pool: ['lens', 'drone', 'bonnet', 'track', 'verge', 'game', 'far', 'nose'] };
  const heather = cut(moor, { title: 'Evening on the moor', say: 'Evening', car: 'moss', season: 1.45, turn: 0.2, dusk: 0.75, top: 24, push: 0.7, crests: 0, secs: 80, legs: () => [['ring', 1.3, 1.0]], shots: [['track', 9], ['far', 9], ['drone', 9], ['orbit', 9]], view: [900, -10], pool: ['track', 'orbit', 'verge', 'far', 'heli', 'lens', 'drone'] });
  const show = { say: 'The garage', secs: 48, bay: 3, idx: [0, 1, 0, 0], script: [[11, U], [15, SW], [21.5, U], [26, SW], [33, D], [38.5, GO]] };

  W.plays('car-world', { styles: {
    long: { title: 'A Sunday drive', chapters: () => [garage(show), ...[moor, pass, loch, heather, stage, ice, snow, coast, night].map(run)] },
    sideways: { title: 'Sideways', chapters: () => [
      cut(stage, { title: 'Forest stage', say: 'Sideways', car: 'moss', top: 25, push: 0.85, season: 2.3, secs: 50, legs: () => [['stage', 0.01, 0.55]], pool: ['verge', 'wheel', 'game', 'track', 'drone', 'nose'], shots: [['verge', 5], ['wheel', 5]] }),
      cut(ice, { title: 'The loch', car: 'kestrel', secs: 50, shots: [['heli', 7], ['track', 6]] }),
      cut(moor, { title: 'Moor track', car: 'moss', season: 1.2, slide: 1, push: 1.05, top: 30, secs: 30, legs: () => [['moor', 0.02, 0.98]], pool: ['verge', 'wheel', 'drone', 'nose', 'game'], shots: [['drone', 6]] }),
      cut(pass, { title: 'Pass hairpins', car: 'ardent', season: 2.2, turn: 0.3, slide: 1, top: 29, push: 0.9, secs: 50, legs: () => [['ring', 0.29, 0.46]], pool: ['verge', 'track', 'drone', 'heli', 'game', 'wheel'], shots: [['heli', 7]] }),
      cut(stage, { title: 'Forest stage, snow', car: 'kestrel', season: 3.2, turn: 0.2, secs: 55, legs: () => [['stage', 0.98, 0.45]], crests: 0, shots: [['drone', 6]] }),
    ].map(run) },
    cruise: { title: 'The slow way round', chapters: () => [
      cut(coast, { title: 'Morning on the downs', say: 'No hurry', car: 'brackley', season: 0.15, top: 17, push: 0.6, slide: 0, crests: 0, secs: 75, legs: () => [['ring', 0.9, 0.7]], shots: [['orbit', 10], ['cliff', 11], ['verge', 9]], pool: ['cliff', 'orbit', 'track', 'verge', 'far', 'heli'] }),
      cut(loch, { title: 'Round the loch', season: 1.2, turn: 0.2, secs: 75, legs: () => [['glen', 0.05, 0.75]] }),
      cut(moor, { title: 'Heather', car: 'comet', season: 1.3, turn: 0.2, top: 19, push: 0.6, crests: 0, secs: 70, legs: () => [['ring', 1.16, 1.0]], shots: [['track', 9], ['far', 9], ['orbit', 9]], view: [900, -10], pool: ['track', 'orbit', 'verge', 'far', 'heli', 'drone'] }),
      cut(loch, { title: 'Golden hour', car: 'brackley', season: 2.3, turn: 0.2, secs: 70, legs: () => [['glen', 0.95, 0.3]] }),
    ].map(run) },
    flatout: { title: 'Flat out', chapters: () => [
      cut(moor, { title: 'Moor mile', say: 'Flat out', car: 'corvo', season: 1.2, turn: 0.2, top: 50, push: 0.92, secs: 45, v0: 30, legs: () => [['ring', 0.93, 1.27]], shots: [['bonnet', 5], ['verge', 5]], pool: ['bonnet', 'verge', 'track', 'game', 'lens', 'nose', 'drone'] }),
      cut(coast, { title: 'Cliff top', car: 'vesper', season: 0.2, turn: 0.2, top: 50, push: 0.9, slide: 0, leap: 25, secs: 50, v0: 30, legs: () => [['ring', 0.645, 0.95]], shots: [['cliff', 7], ['track', 5]], pool: ['verge', 'cliff', 'track', 'game', 'bonnet', 'lens', 'nose'] }),
      cut(pass, { title: 'The pass at dusk', car: 'rosso', season: 2.25, turn: 0.2, dusk: 0.6, top: 38, push: 0.86, secs: 50, legs: () => [['ring', 0.24, 0.5]], pool: ['verge', 'heli', 'track', 'game', 'bonnet', 'lens', 'wheel'] }),
    ].map(run) },
  } });
  g.roads = roads; g.blend = seasonBlend; g.ready = () => { look = new Look(g, small); W.list = null; for (const st of Object.values(W.runs.styles)) { const f = st.chapters; st.chapters = () => f().map((c) => { const e = c.enter; c.enter = () => { e(); if (way && g.mode === 'drive') { findCrests(); way.o.crest = crests[0] && crests[0].i; } }; return c; }); } W.begin(); };
}
