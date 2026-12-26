// Watch me play: a dragon out for a wander over the Welkin. The virtual
// controller steers, flaps and stoops; the game's own flight does the rest.
// watch-look.js dresses the sky and sea, watch-isle.js the island,
// watch-dragon.js the dragon. This file flies and films.
import { dress } from './watch-look.js';
import { grow } from './watch-dragon.js';
import { raise } from './watch-isle.js';

if (window.Watch) {
  const W = Watch, g = W.g, T = g.THREE, V = T.Vector3, F = g.F, D = g.D, { sin, cos, PI, abs, min, max, hypot, atan2, sqrt } = Math, S = g.noise.smooth, lerp = (a, b, t) => a + (b - a) * t, clamp = W.clamp;
  W.css('#grey,#hud,#touch,.card{display:none!important}');
  // the three lights, a little deeper for the big screen
  Object.assign(g.ART.lights.golden, { zen0: '#3f74c2', hor0: '#f6cfa4', glow: '#ff9d4c', sun: '#ffc68a', cloudLit: '#ffe9cd', cloudShade: '#6a78b4', cloudUnder: '#666f92', cloudGrey: '#b9b4b6', deep: '#0f3f55' });
  Object.assign(g.ART.lights.day, { sunElev: 33, cloudLit: '#f4f6fb', zen0: '#2a6fd0', hor0: '#bfdcf5', cloudShade: '#8397bd', cloudUnder: '#7886a0', deep: '#0b4a66' });
  Object.assign(g.ART.lights.dusk, { sunElev: 3.2, zen0: '#29306e', hor0: '#f09a72', cloudLit: '#ffbd96', cloudShade: '#5c548a', cloudUnder: '#4d4870', deep: '#1a3560' });
  // and a fourth, for the lanterns: the last of the dusk, with the stars out
  g.ART.lights.lantern = { ...g.ART.lights.dusk, label: 'lantern night', sunElev: 1.2, sunPower: 1.25, sun: '#ff8f66', zen0: '#0e1338', hor0: '#8a5068', glow: '#d8603c', cloudLit: '#c98a86', cloudShade: '#343460', cloudUnder: '#2c2c50', cloudGrey: '#5a5672', deep: '#0c1c3a', overcast: 0.45, stars: 0.75 };
  g.setQuality('high');
  const phone = min(innerWidth, innerHeight) < 500;
  g.renderer.setPixelRatio(min(devicePixelRatio || 1, phone ? 1.5 : sqrt(3.4e6 / (innerWidth * innerHeight)), 2)); g.composer.setPixelRatio(g.renderer.getPixelRatio()); g.composer.setSize(innerWidth, innerHeight); g.renderer.setSize(innerWidth, innerHeight, false);
  addEventListener('resize', () => { const p = min(devicePixelRatio || 1, phone ? 1.5 : sqrt(3.4e6 / (innerWidth * innerHeight)), 2); g.renderer.setPixelRatio(p); g.renderer.setSize(innerWidth, innerHeight, false); g.composer.setPixelRatio(p); g.composer.setSize(innerWidth, innerHeight); });
  const look = dress(g), life = grow(g, look), isle = raise(g, look);
  look.extra = isle.step; if (phone) look.cloudScale = 0.4;

  // Keep it smooth: if this machine can't draw the clouds in time, draw them smaller.
  let slow = 0, fast = 0, prev = 0;
  const steady = () => { const n = Date.now(), d = n - prev; prev = n; if (d > 400 || W.redraw !== undefined) return; if (d > 27) slow++; else slow = max(0, slow - 0.5); if (slow > 45 && look.cloudScale > 0.24) { look.cloudScale -= 0.08; look.resize(); slow = 0; } };

  // ------------------------------------------------------------------ the pilot
  const pilot = { path: null, at: 0, speed: 30, ease: 0.55, lead: 1.5, flap: 0, tuck: 0, lx: 0, ly: 0, target: new V(), vigour: 0.6, aim: null, bank: 0.75 };
  const dead = v => abs(v) < 0.015 ? 0 : Math.sign(v) * (0.12 + 0.88 * min(1, abs(v)));
  function route(points, speed = 30) { const c = new T.CatmullRomCurve3(points.map(p => new V(...p)), false, 'centripetal'); c.arcLengthDivisions = 600; const L = c.getLength(), n = Math.ceil(L / 6); pilot.path = { c, L, pts: c.getSpacedPoints(n), n, step: L / n }; pilot.at = 0; pilot.speed = speed; pilot.aim = null; }
  const onPath = (d, out) => { const p = pilot.path, x = clamp(d / p.step, 0, p.n - 0.001), i = x | 0; return out.lerpVectors(p.pts[i], p.pts[i + 1], x - i); };
  function place(points, speed) { route(points, speed); const a = pilot.path.pts[0], b = onPath(24, _t); F.pos.copy(a); F.yaw = atan2(b.x - a.x, b.z - a.z); F.pitch = clamp(atan2(b.y - a.y, hypot(b.x - a.x, b.z - a.z)), -0.9, 0.9); F.bank = 0; F.v = speed || 30; F.fold = 0; F.effort = 0; F.roarT = 0; W.perched = false; pilot.lx = pilot.ly = 0; pilot.flap = pilot.tuck = 0; ys = F.yaw; wide.init = false; }
  const _t = new V(), _u = new V(), _w = new V();
  let flapT = 0, glide = 0;
  function fly(dt) {
    const p = pilot; let tx = p.target;
    if (p.aim) p.aim(tx, dt);
    else if (p.path) { // follow the line: find where we are along it, look a little ahead
      let best = 1e12, bi = p.at; for (let d = p.at - 12; d < p.at + 90; d += 6) { onPath(max(0, d), _t); const q = _t.distanceToSquared(F.pos); if (q < best) { best = q; bi = max(0, d); } } p.at = max(p.at, bi); onPath(min(p.path.L, p.at + F.v * p.lead + 8), tx); if (p.at > p.path.L - F.v * 0.5) { _u.set(sin(F.yaw), 0, cos(F.yaw)); tx.copy(F.pos).addScaledVector(_u, 60); } }
    _t.subVectors(tx, F.pos); const flat = hypot(_t.x, _t.z), yawErr = W.wrap(atan2(_t.x, _t.z) - F.yaw), t = g.simT;
    let bank = clamp(-yawErr * 1.55, -p.bank * 1.1, p.bank * 1.1) + sin(t * 0.61) * 0.03; let want = atan2(_t.y, max(flat, 6)); want = clamp(want, -1.25, 0.95);
    // never into the sea, the land or a rock
    const ahead = F.v * 1.3, ax = F.pos.x + sin(F.yaw) * ahead, az = F.pos.z + cos(F.yaw) * ahead, land = max(0, g.isleH(ax, az)) , floor = land + (land > 1 ? 11 : 3.1); const soon = F.pos.y + F.v * sin(F.pitch) * 1.3; if (soon < floor && F.pos.y < floor + 60) want = max(want, clamp((floor - F.pos.y) / ahead + 0.05, 0, 0.7));
    const pe = want - F.pitch; let py = clamp(pe * 1.9 + (abs(want + 0.08) > 0.03 ? 0.03 * Math.sign(pe) : 0), -1, 1);
    // wingbeats in runs, with long glides between them
    const v0 = p.speed, need = F.v < v0 * (glide ? 0.88 : 1.04) || want > 0.16; if (need && glide) { glide = 0; flapT = 0; } else if (!need && !glide) glide = 1; flapT += dt;
    let flap = glide ? 0 : clamp(p.vigour * (want > 0.16 ? 0.75 + want * 0.9 : 0.62) * (F.v < v0 * 0.7 ? 1.5 : 1), 0, 1); if (F.v > 66) flap = 0; if (p.tuck > 0.3) flap = 0;
    p.lx = W.ease(p.lx, bank / 1.1, 3.2, dt); p.ly = W.ease(p.ly, py, 5, dt); p.flap = W.ease(p.flap, flap, 2.6, dt);
    W.stick(dead(p.lx), -dead(p.ly)); W.press(W.B.RT, p.flap); W.press(W.B.LT, p.tuck);
  }

  // ---------------------------------------------- a mind of its own: where it looks
  let nextGlance = 2, gaze = null;
  function curious(dt) {
    const c = W.chapter; let to = gaze || (c && c.gaze ? c.gaze(W.chapterTime) : null);
    if (to) { _u.subVectors(to, F.pos); const y = W.wrap(atan2(_u.x, _u.z) - F.yaw), p = atan2(_u.y, hypot(_u.x, _u.z)); life.wantYaw = abs(y) > 2.2 ? 0 : clamp(y, -1.05, 1.05); life.wantPitch = clamp(-p + F.pitch, -0.6, 0.6); }
    else if ((nextGlance -= dt) < 0) { const away = W.rnd() < 0.42; life.wantYaw = away ? 0 : W.range(-0.8, 0.8); life.wantPitch = away ? 0 : W.range(-0.2, 0.32); nextGlance = W.range(1.6, 4.6); }
    if (barrel > 0) { barrel = max(0, barrel - dt / 1.5); const x = 1 - barrel; D.model.rotation.z = -barrelDir * 2 * PI * (x * x * (3 - 2 * x)); if (!barrel) D.model.rotation.z = 0; pilot.tuck = x > 0.12 && x < 0.75 ? 1 : 0; }
  }
  let barrel = 0, barrelDir = 1; const roll = (dir = 1) => { if (!barrel) { barrel = 1; barrelDir = dir; } };
  const roar = () => W.tap(W.B.X, 0.12);
  W.air = (dt, t) => { curious(dt); D.sunlight.value = g.sunVis; life.step(dt); look.step(dt, t); steady(); };

  // --------------------------------------------------------------------- the camera
  let ys = 0, ps = 0; const wide = { init: false }, eye = new V(), aimAt = new V(), f = new V(), rt = new V(), up = new V(0, 1, 0), pe = new V(), lookS = new V();
  const frame = dt => { ps += (F.pitch - ps) * (1 - Math.exp(-dt * 2.6)); ys += W.wrap(F.yaw - ys) * (1 - Math.exp(-dt * 2.2)); f.set(sin(ys), 0, cos(ys)); rt.set(cos(ys), 0, -sin(ys)); };
  const off = (r, u, b) => eye.copy(F.pos).addScaledVector(rt, r).addScaledVector(f, b).add(_w.set(0, u, 0));
  const body = (ahead = 1.5, h = 0.6) => aimAt.copy(F.pos).addScaledVector(f, ahead).add(_w.set(0, h, 0));
  // Each shot fills in eye, aimAt and a lens. s is its own memory; o its options; x runs 0 to 1.
  const SHOTS = {
    game: null,
    chase: (s, o, x) => { const h = lerp(o.h ?? 4.5, o.h2 ?? o.h ?? 4.5, S(0, 1, x)), d = lerp(o.d ?? 19, o.d2 ?? o.d ?? 19, S(0, 1, x)), a = ps * 0.8, c = cos(a), n = sin(a); off(sin(x * 2.2 + (o.p || 0)) * 4 * (o.sway ?? 1), h * c - d * n, -d * c - h * n); body(9 * c, 1 + 9 * n); return o.fov || 52; },
    side: (s, o, x) => { const a = lerp(o.a ?? 1.75, o.a2 ?? 1.2, S(0, 1, x)) * (o.s || 1), d = lerp(o.d || 21, o.d2 || o.d || 21, S(0, 1, x)); off(sin(a) * d, lerp(o.h ?? 2, o.h2 ?? o.h ?? 3, x), cos(a) * d); body(1.2, 0.3); return o.fov || 44; },
    wing: (s, o, x) => { const k = o.s || 1; const c = cos(ps), n = sin(ps), b = lerp(-9.5, -7, x), h = lerp(-1.4, 0.9, x) + (o.h || 0); off(k * lerp(11, 9.5, x), h * c + b * n, b * c - h * n); aimAt.copy(F.pos).addScaledVector(f, 16 * c).addScaledVector(rt, k * -2.5); aimAt.y += 1.0 + 16 * n; return 62; },
    head: (s, o, x) => { const k = o.s || 1; life.head.getWorldPosition(pe); _t.copy(f); const a = lerp(o.a ?? 0.75, o.a2 ?? 1.25, S(0, 1, x)) * k, d = o.d || 6.2; eye.copy(pe).addScaledVector(rt, sin(a) * d).addScaledVector(f, cos(a) * d + 1.2); eye.y += lerp(0.3, 1.0, x); aimAt.copy(pe).addScaledVector(f, 0.2); aimAt.y += 0.1; return o.fov || 40; },
    back: (s, o, x) => { const c = cos(F.pitch * .8), n = sin(F.pitch * .8), ah = lerp(11.5, 10, x), h = lerp(4.6, 5.8, x); off(lerp(3.4, -2.2, x), h * c + ah * n, ah * c - h * n); aimAt.copy(F.pos).addScaledVector(f, -12 * c); aimAt.y += (o.y ?? 0) * .3 - 12 * n + .6; return 58; },
    pov: (s, o, x) => { off(lerp(-1.6, 1.2, x), 4.0, -1.8); aimAt.copy(F.pos).addScaledVector(f, 26); aimAt.y += 1.6 + F.pitch * 22; return 66; },
    belly: (s, o, x) => { off(lerp(-7, 6, x), -lerp(9, 11, x), lerp(9, 3, x)); body(0.5, 0); return 50; },
    top: (s, o, x) => { off(lerp(3, -3, x), lerp(o.h || 26, (o.h || 26) * 1.35, x), lerp(-9, -5, x)); body(1.5, 0); return o.fov || 46; },
    front: (s, o, x) => { off(lerp(o.r ?? 5, -(o.r ?? 5) * 0.4, x), lerp(1.2, 2.6, x), lerp(o.d || 27, o.d2 || 17, S(0, 1, x))); body(0, 0.6); return o.fov || 38; },
    orbit: (s, o, x) => { const a = (o.a || 0) + x * (o.turn || 2.4), d = o.d || 24; off(sin(a) * d, o.h ?? 5, cos(a) * d); body(0.6, 0.4); return o.fov || 44; },
    far: (s, o, x) => { const a = (o.a ?? 1.9) + x * (o.turn ?? 0.35), d = lerp(o.d || 190, o.d2 || o.d || 190, S(0, 1, x)); off(sin(a) * d, (o.h ?? 26), cos(a) * d); body(d * (o.lead ?? 0.10), o.up ?? 4); return o.fov || 34; },
    // stands still in the world and turns to watch it go by
    flyby: (s, o) => { if (!s.set) { const d = o.ahead || 85; if (pilot.path && !pilot.aim) onPath(min(pilot.path.L, pilot.at + d), _t); else _t.copy(F.pos).addScaledVector(f, d); s.p = _t.clone().addScaledVector(rt, (o.r ?? 9)); s.p.y += o.h ?? 2.5; s.set = true; s.a = F.pos.clone(); } eye.copy(s.p); s.a.lerp(_t.copy(F.pos).addScaledVector(f, F.v * 0.12), 0.35); aimAt.copy(s.a); return clamp(2200 / max(20, eye.distanceTo(F.pos)), o.min || 24, o.fov || 58); },
    spot: (s, o, x) => { eye.set(...o.at); if (o.to) eye.lerp(_t.set(...o.to), S(0, 1, x)); if (o.on) aimAt.set(...o.on).lerp(F.pos, o.mix || 0); else aimAt.copy(F.pos); return lerp(o.fov || 40, o.fov2 || o.fov || 40, S(0, 1, x)); },
  };
  const roomFor = () => { // keep the lens out of the water, the hill, the castle and the rocks
    const h = g.isleH(eye.x, eye.z), fl = h > -1 ? h + 3 : 1.1; if (eye.y < fl) eye.y = fl;
    const cd = hypot(eye.x, eye.z + 30); if (cd < 58 && eye.y < 150) { const k = 58 / max(cd, 1); eye.x *= k; eye.z = (eye.z + 30) * k - 30; const h2 = g.isleH(eye.x, eye.z) + 4; if (eye.y < h2) eye.y = h2; }
    for (const s of isle.stacks) { const d = hypot(eye.x - s.x, eye.z - s.z), m = s.r + 3; if (d < m && eye.y < s.h + 3 && !(cur && cur.o && cur.o.rock)) { const k = m / max(d, .5); eye.x = s.x + (eye.x - s.x) * k; eye.z = s.z + (eye.z - s.z) * k; } } };
  let list = null, li = 0, st = 0, cur = null, mem = {}, blind = 0, ups = new V(0, 1, 0), fovS = 50;
  const startShots = l => { list = l; li = -1; nextShot(); };
  const nextShot = () => { li = (li + 1) % list.length; const q = list[li]; cur = Array.isArray(q) ? { k: q[0], secs: q[1], o: q[2] || {} } : q; st = 0; mem = {}; blind = 0; lookInit = false; };
  let lookInit = false;
  const film = (cam, dt) => {
    if (W.redraw) g.freshEnv();
    if (!list) return; frame(dt); st += dt;
    if (st > cur.secs) nextShot();
    let fn = SHOTS[cur.k]; if (!fn) { wide.init = false; return; } const fov = fn(mem, cur.o, clamp(st / cur.secs, 0, 1)); roomFor();
    const inside = !cur.o.cloud && max(g.cloudAt(eye.x, eye.y, eye.z), eye.distanceTo(F.pos) > 45 ? g.cloudAt((eye.x + F.pos.x) / 2, (eye.y + F.pos.y) / 2, (eye.z + F.pos.z) / 2) : 0) > 0.5 && g.cloudAt(F.pos.x, F.pos.y, F.pos.z) < 0.4; blind = inside ? blind + dt : 0; if (blind > 0.5) { nextShot(); return film(cam, 0.0001); }
    if (cur.k === 'flyby' && st > 2.5 && eye.distanceTo(F.pos) > (cur.o.away || 150)) { nextShot(); return film(cam, 0.0001); }
    if (!lookInit) { lookS.copy(aimAt); lookInit = true; ups.set(0, 1, 0); fovS = fov; } else { const rate = cur.k === 'flyby' || cur.k === 'far' || cur.k === 'spot' ? 6 : 14; _t.subVectors(aimAt, lookS); lookS.addScaledVector(_t, 1 - Math.exp(-dt * rate)); if (cur.k !== 'spot' && cur.k !== 'flyby' && cur.k !== 'far') lookS.addScaledVector(_u.set(sin(F.yaw) * cos(F.pitch), sin(F.pitch), cos(F.yaw) * cos(F.pitch)), F.v * dt * Math.exp(-dt * rate)); }
    fovS = W.ease(fovS, fov, 3, dt); const t = g.simT, br = 0.0016 * eye.distanceTo(lookS); // a breath of hand-held drift
    cam.position.copy(eye); ups.set(sin(F.bank) * -0.0, 1, 0); if (cur.k === 'chase' || cur.k === 'pov' || cur.k === 'wing' || cur.k === 'back') ups.addScaledVector(rt, sin(F.bank) * (cur.k === 'back' ? -0.28 : 0.3) * -1); cam.up.copy(ups.normalize());
    cam.lookAt(lookS.x + sin(t * 0.83) * br, lookS.y + sin(t * 1.13 + 1) * br, lookS.z + sin(t * 0.71 + 2) * br);
    const tall = cam.aspect < 1 ? 1.45 : 1; cam.fov = min(88, fovS * tall); cam.updateProjectionMatrix();
  };

  // -------------------------------------------------------------- helpers for the chapters
  const sunYaw = away => atan2(g.U.uSun.value.x, g.U.uSun.value.z) + (away ? PI : 0);
  // a long idle line: a heading that keeps changing its mind, height from a function
  function roam(x, z, yaw, metres, height, turn = 0.35) { // of a dozen lines it could take, the one that keeps clear of the towers
    let best = null, bs = 1e9; const ts = towersNear(x, z, metres + 1500); for (let k = 0; k < 14; k++) { const p = stroll(x + (k ? W.range(-420, 420) : 0), z + (k ? W.range(-420, 420) : 0), yaw + (k ? W.range(-.35, .35) : 0), metres, height, turn); let s = 0; for (const q of p) for (const t of ts) { const d = hypot(q[0] - t.x, q[2] - t.z), m = t.rad * 1.25 + 40; if (d < m && q[1] < 340 + t.H) s += 1 + (m - d) / m; } if (s < bs) { bs = s; best = p; } if (!s) break; } return best; }
  function stroll(x, z, yaw, metres, height, turn, step = 140) { const p = []; let a = yaw, q = W.range(0, 6); for (let d = 0; d <= metres; d += step) { p.push([x, height(d / metres), z]); a += turn * (sin(d * 0.0042 + q) * 0.75 + sin(d * 0.0101 + q * 2) * 0.5); x += sin(a) * step; z += cos(a) * step; } return p; }
  const ring = (cx, cz, r0, r1, a0, a1, y0, y1, n = 14) => Array.from({ length: n + 1 }, (_, i) => { const t = i / n, a = lerp(a0, a1, t), r = lerp(r0, r1, t); return [cx + sin(a) * r, lerp(y0, y1, S(0, 1, t)), cz + cos(a) * r]; });
  function towersNear(x, z, reach) { const C = g.noise.TCELL, ci = Math.floor(x / C), cj = Math.floor(z / C), n = Math.ceil(reach / C), out = []; for (let a = -n; a <= n; a++) for (let b = -n; b <= n; b++) { const r = g.noise.rng(ci + a, cj + b, 999); if (r() > 0.42) continue; const tx = (ci + a + 0.2 + r() * 0.6) * C, tz = (cj + b + 0.2 + r() * 0.6) * C; if (hypot(tx, tz) < 1500) continue; const H = 500 + r() * 1700, rad = (220 + r() * 160) * (1 + 0.95 * (H - 500) / 1700); out.push({ x: tx, z: tz, H, rad }); } return out; }
  function weave(x, z, yaw, n, height) { const ts = towersNear(x, z, 9000), p = [[x, height(0), z]], used = new Set(); let side = 1, a = yaw, first = null; for (let i = 0; i < n; i++) { let best = null, bs = 1e9; for (const t of ts) { if (used.has(t) || t.H < 700) continue; const dx = t.x - x, dz = t.z - z, d = hypot(dx, dz), e = abs(W.wrap(atan2(dx, dz) - a)); if (d < 500 || e > 1.25) continue; const s = d * (1 + e); if (s < bs) { bs = s; best = t; } } if (!best) break; used.add(best); first ||= best; const dx = best.x - x, dz = best.z - z, d = hypot(dx, dz); a = atan2(dx, dz); const o = best.rad * 1.02 + 75; const nx = best.x + cos(a) * o * side, nz = best.z - sin(a) * o * side; p.push([lerp(x, nx, 0.5) + cos(a) * 60 * side, height((i + 0.5) / n), lerp(z, nz, 0.5) - sin(a) * 60 * side], [nx, height((i + 1) / n), nz]); x = nx + sin(a) * 160; z = nz + cos(a) * 160; p.push([x, height((i + 1.2) / n), z]); side *= -1; } p.towers = [...used]; return p; }
  // a gap in the Fleece, or a full stretch of it, found from the same weather the game uses
  function findSky(want, x0, z0, reach, ring0 = 0) { let best = null, bs = -9; for (let i = 0; i < 500; i++) { const a = i * 2.399, d = ring0 + reach * sqrt(i / 500), x = x0 + sin(a) * d, z = z0 + cos(a) * d; let s = 0; for (let k = 0; k < 9; k++) s += g.cover(x + sin(k * 0.7) * 260 * (k > 0), z + cos(k * 0.7) * 260 * (k > 0)); s /= 9; for (const t of towersNear(x, z, 900)) if (hypot(t.x - x, t.z - z) < t.rad * 1.4) s += want === 'gap' ? 1 : -1; const v = want === 'gap' ? -s : s; if (v > bs) { bs = v; best = [x, z]; } } return best; }

  // ---------------------------------------------------------------- resting on a sea stack
  const rest = { s: isle.stacks[0], y: 0, yaw: 0 }; { let h = 0; for (let k = 0; k < 8; k++) h += isle.topOf(rest.s, rest.s.x + 2.4 * sin(k * PI / 4), rest.s.z + 2.4 * cos(k * PI / 4)) / 8; rest.y = h + 2.42; }
  function perch(yaw) { W.perched = true; F.pos.set(rest.s.x, rest.y, rest.s.z); F.yaw = yaw; F.pitch = 0; F.bank = 0; F.v = 0; F.effort = 0; F.fold = 1; life.stand = 1; ys = yaw; pilot.path = null; pilot.flap = pilot.tuck = 0; }
  const beginAir = opts => { life.stand = 0; look.clear(); g.resetClouds(); D.model.rotation.z = 0; barrel = 0; gaze = null; isle.escort = 0; isle.whales = null; isle.lanterns = false; life.wantYaw = life.wantPitch = 0; pilot.vigour = 0.6; pilot.bank = 0.75; pilot.lead = 1.5; pilot.tuck = 0; pilot.aim = null; look.shadowOn = 'auto'; look.thin.value = 1; glide = 0; Object.assign(pilot, opts || {}); };
  const events = list => { let i = 0; return { reset() { i = 0; }, run(t) { while (i < list.length && t >= list[i][0]) list[i++][1](); } }; };
  // One chapter: a light, somewhere to start, a line to fly, shots, and things that happen on the way.
  function part(o) { const ev = events(o.on || []); let shots = o.shots; return { title: o.title, say: o.say, secs: o.secs, gaze: o.gaze, shot: film,
    enter() { g.applyLight(o.light); beginAir(o.fly); look.thin.value = o.clear ?? 1; ev.reset(); if (o.start) o.start(); startShots(typeof shots === 'function' ? shots() : shots); g.camera.position.copy(F.pos).add(_w.set(0, 5, -20)); },
    step(dt, t) { ev.run(t); if (o.step) o.step(dt, t); if (!W.perched) fly(dt); return o.until ? o.until(t) : false; }, leave() { D.model.rotation.z = 0; W.perched = false; life.stand = 0; } }; }

  // ======================================================================= the chapters
  const P = {};
  P.waking = () => part({ title: 'First light on the stack', say: 'First light', light: 'golden', secs: 74,
    start() { perch(2.6); },
    gaze: t => t < 5 ? _t.set(430 - 200, 40, 210 + 30) : t < 9 ? _t.set(430 + 30, 90, 210 - 60) : t > 19 && t < 24 ? _t.set(0, 100, -30) : null,
    step(dt, t) { if (!W.perched) { life.stand = max(0, 1 - (t - 23.6) * 1.2); return; } F.pitch = -0.02 + 0.03 * sin(t * 0.8) - 0.16 * S(21, 23, t); F.pos.y = rest.y - 0.45 * S(21.4, 23.4, t) + 0.04 * sin(t * 1.7); F.fold = 1 - S(19.5, 22.2, t); F.effort = 0.55 * S(22, 23.4, t); if (t > 23.6) { W.perched = false; F.v = 17; F.pitch = 0.36; pilot.speed = 27; route([[430, rest.y, 210], [452, rest.y + 7, 176], [500, 34, 100], [505, 9, 0], [430, 6, -150], [300, 22, -280], [120, 60, -330], [-60, 85, -270], [-200, 92, -120], [-215, 80, 60], [-120, 62, 240], [60, 40, 380], [240, 34, 430]], 29); pilot.vigour = 0.85; } },
    on: [[13.5, roar], [44, () => { isle.escort = 10; }]],
    shots: [['spot', 7.5, { at: [474, 78, 262], to: [462, 70, 246], fov: 38 }], ['head', 6, { a: 0.95, a2: 0.55, d: 6.6, rock: 1 }], ['spot', 7.5, { at: [406, 62.5, 193], to: [411, 61, 190], fov: 52, rock: 1 }], ['spot', 5.2, { at: [470, 58, 150], to: [474, 54, 146], fov: 50 }], ['chase', 7, { d: 17, h: 4 }], ['flyby', 7, { ahead: 110, r: 12, h: 3 }], ['side', 9, { s: -1, a: 1.9, a2: 1.35, d: 22, h: 2, h2: 5 }], ['far', 9, { a: 2.3, d: 130, h: 34, fov: 38 }], ['wing', 7, { s: 1 }], ['chase', 9, { d: 21, h: 6 }]] });
  P.castle = () => part({ title: 'Round the castle', light: 'golden', clear: 0.6, secs: 68,
    start() { place([[250, 26, 400], [120, 34, 330], [40, 62, 230], [-60, 92, 120], ...ring(0, -30, 118, 100, -0.75, -0.75 - 2 * PI * 1.45, 100, 168, 22), [-190, 178, -60], [-330, 160, 40]], 27); pilot.bank = 0.8; pilot.lead = 1.15; },
    gaze: t => t > 14 && t < 60 ? _t.set(0, 130, -30) : null, on: [[38, roar]],
    shots: [['far', 9, { a: 2.7, d: 110, h: 24, turn: 0.3, lead: 0.3, fov: 46 }], ['chase', 8, { d: 18, h: 5 }], ['side', 9, { s: 1, a: 1.35, a2: 1.8, d: 26, h: 7, h2: 12 }], ['far', 10, { a: 1.9, d: 92, h: 34, turn: -0.35, lead: 0, fov: 52 }], ['head', 6, { s: 1, a: 0.6, a2: 1.1, d: 6.5 }], ['spot', 9, { at: [-104, 128, 74], to: [-92, 134, 84], fov: 50 }], ['top', 8, { h: 40, fov: 54 }], ['chase', 9, { d: 24, h: 9 }]] });
  P.harbour = () => part({ title: 'Harbour, stacks and the arch', light: 'day', clear: 0.35, secs: 88,
    start() { const a = isle.arch, n = [sin(a.yaw), cos(a.yaw)]; place([[-250, 40, 130 + 330], [-120, 22, 455], [30, 12, 425], [180, 9, 400], [300, 16, 330], [350, 24, 230], [440, 30, 130], [540, 26, 170], [545, 24, 290], [440, 20, 390], [250, 12, 470], [20, 8, 520], [-170, 12, 500], [a.x + n[0] * 150, 17, a.z + n[1] * 150], [a.x + n[0] * 60, 19, a.z + n[1] * 60], [a.x, 20, a.z], [a.x - n[0] * 70, 20, a.z - n[1] * 70], [a.x - n[0] * 170, 28, a.z - n[1] * 170], [-540, 44, 70], [-590, 52, -80], [-480, 60, -220]], 30); pilot.bank = 0.95; pilot.lead = 0.95; isle.escort = 0; },
    on: [[60, roar]],
    shots: [['chase', 7, { d: 20, h: 6 }], ['spot', 6, { at: [45, 6.5, 372], fov: 54 }], ['wing', 6, { s: -1 }], ['far', 7, { a: 0.8, d: 85, h: 18, turn: 0.4, fov: 44 }], ['side', 7, { s: 1, a: 2.1, a2: 1.3, d: 20, h: 1.5 }], ['chase', 7, { d: 17, h: 3 }], ['flyby', 8, { ahead: 120, r: -10, h: -4 }], ['front', 7, { d: 26, d2: 18 }], ['side', 5.5, { s: -1, a: 1.7, a2: 2.4, d: 22, h: 2 }], ['chase', 9, { d: 22, h: 3.2, sway: 0.2 }], ['flyby', 7, { ahead: 90, r: 14, h: 4 }], ['far', 9, { a: 2.1, d: 140, h: 34 }]] });
  P.sea = () => part({ title: 'Wingtips in the sea', say: 'Low over the water', light: 'day', clear: 0.62, secs: 104,
    start() { const p = [[620, 40, 520], [720, 12, 620], [820, 4.4, 730]]; let x = 820, z = 730, a = 0.75; for (let i = 0; i < 22; i++) { a += 0.34 * sin(i * 0.95); x += sin(a) * 135; z += cos(a) * 135; p.push([x, i === 9 ? 9 : i > 19 ? 8 + (i - 19) * 12 : 3.4 + 1.2 * abs(sin(i * 1.7)), z]); } place(p, 31); pilot.bank = 0.95; pilot.vigour = 0.5; P._sea = p; },
    on: [[8, () => { isle.escort = 14; }], [48, () => { const y = F.yaw; isle.callWhales(F.pos.x + sin(y) * 210 + cos(y) * 34, F.pos.z + cos(y) * 210 - sin(y) * 34, y + 0.1, 8.5, 13); }], [78, () => { isle.escort = 0; }]],
    gaze: t => isle.whales && t < 74 && isle.whaleList[0].x ? _t.set(isle.whaleList[0].x, 3, isle.whaleList[0].z) : null,
    shots: [['chase', 8, { d: 19, h: 5 }], ['side', 8, { s: 1, a: 1.5, a2: 2.0, d: 17, h: 0.6, h2: 1.2 }], ['front', 7, { d: 24, d2: 15, r: 7 }], ['wing', 8, { s: -1, h: 0.8 }], ['flyby', 7, { ahead: 95, r: 7, h: 0.2 }], ['back', 8, {}], ['far', 9, { a: -1.9, turn: -0.5, d: 74, h: 14, lead: 0.35, fov: 46 }], ['side', 8, { s: -1, a: 1.7, a2: 1.35, d: 26, h: 3, h2: 4 }], ['top', 8, { h: 30 }], ['head', 6, { s: 1 }], ['chase', 8, { d: 17, h: 2.6 }], ['far', 9, { a: 1.6, d: 150, h: 10, turn: 0.25, fov: 26 }]] });
  P.grey = () => part({ title: 'Into the grey and out', say: 'Into the grey', light: 'golden', secs: 82,
    start() { const s = findSky('full', -1500, 2600, 1500), y = sunYaw(), x0 = s[0] - sin(y) * 1050, z0 = s[1] - cos(y) * 1050; const p = []; for (let i = 0; i < 24; i++) { const d = i * 115, t = i / 23; p.push([x0 + sin(y + 0.15 * sin(i * 0.8)) * d + cos(y) * 55 * sin(i * 0.7), i < 5 ? 185 + i * 12 : i < 13 ? 235 + (i - 4) * 38 : 575 + 55 * sin((i - 13) * 0.6), z0 + cos(y + 0.15 * sin(i * 0.8)) * d - sin(y) * 55 * sin(i * 0.7)]); } place(p, 30); pilot.vigour = 0.95; },
    on: [[45, () => { roar(); }]], shots: [['far', 8, { a: 2.6, d: 120, h: -20, up: 20, fov: 48 }], ['chase', 9, { d: 19, h: 3, cloud: 1 }], ['side', 7, { s: 1, d: 19, h: 0, cloud: 1 }], ['back', 5, { cloud: 1 }], ['chase', 12, { d: 20, h: 4, cloud: 1 }], ['front', 8, { d: 30, d2: 20, cloud: 1 }], ['far', 10, { a: 2.2, d: 170, h: 30, fov: 40 }], ['wing', 7, { s: 1 }], ['chase', 9, { d: 24, h: 6 }]] });
  P.fleece = () => part({ title: 'Over the Fleece', say: 'The Fleece', light: 'golden', secs: 96,
    start() { const s = findSky('full', 2400, -2600, 2200), y = sunYaw(true); place(roam(s[0] - sin(y) * 500, s[1] - cos(y) * 500, y, 3100, t => 560 + 26 * sin(t * 11) - 14 * S(0.4, 0.6, t), 0.12), 30); pilot.vigour = 0.45; },
    on: [[52, () => roll(1)]],
    shots: [['chase', 10, { d: 24, h: 9, h2: 13 }], ['top', 9, { h: 30 }], ['far', 11, { a: 0.35, turn: 0.2, d: 150, h: 60, lead: 0.2, fov: 42 }], ['side', 8, { s: -1, a: 1.6, a2: 2.1, d: 20, h: 3 }], ['head', 7, { s: 1, a: 1.0, a2: 0.6 }], ['back', 7, {}], ['side', 9, { s: 1, a: 1.9, a2: 1.5, d: 25, h: 4 }], ['flyby', 8, { ahead: 110, r: 12, h: 4 }], ['far', 12, { a: 2.75, d: 260, h: 70, lead: 0.05, fov: 34 }], ['wing', 8, { s: -1 }], ['chase', 9, { d: 20, h: 6 }]] });
  P.towers = () => part({ title: 'Among the towers', say: 'The towers', light: 'day', secs: 124,
    start() { const p = weave(-2600, 1200, W.pick([3.6, 4.2]), 6, t => 640 + 420 * S(0, 0.7, t) + 60 * sin(t * 14)); place(p, 34); pilot.bank = 0.85; pilot.vigour = 0.7; P._tw = p.towers; },
    on: [[34, () => roll(-1)], [70, roar]], gaze: t => P._tw && P._tw.length ? (() => { let b = null, m = 1e9; for (const q of P._tw) { const d = hypot(q.x - F.pos.x, q.z - F.pos.z); if (d < m) { m = d; b = q; } } return (t % 9) < 4 ? _t.set(b.x, F.pos.y + 160, b.z) : null; })() : null,
    shots: [['far', 12, { a: 2.7, d: 210, h: 34, fov: 44, lead: 0.3 }], ['chase', 8, { d: 22, h: 5 }], ['side', 9, { s: 1, a: 1.7, a2: 1.2, d: 24, h: 2 }], ['far', 12, { a: 1.7, d: 420, h: 20, turn: 0.2, fov: 40 }], ['wing', 7, { s: -1 }], ['belly', 7, {}], ['far', 11, { a: -1.7, turn: -0.3, d: 300, h: 70, fov: 40 }], ['front', 8, { d: 34, d2: 20 }], ['flyby', 8, { ahead: 130, r: 16, h: -6 }], ['back', 7, {}], ['far', 12, { a: 3.0, d: 330, h: 60, turn: 0.25, fov: 44 }], ['chase', 9, { d: 20, h: 4 }]] });
  P.rays = light => part({ title: 'With the cloud rays', say: 'Cloud rays', light: light || 'dusk', secs: 98, fly: { speed: 25, vigour: 0.35, bank: 0.5 },
    start() { const A = g.simT * 0.012 - 260 / 2000; F.pos.set(cos(A) * 2010, 590, sin(A) * 2010); F.yaw = -A + 0; F.pitch = -0.05; F.v = 31; F.bank = 0; F.fold = 0; ys = F.yaw; W.perched = false; F.yaw = atan2(-sin(A), cos(A)); ys = F.yaw;
      pilot.path = null; pilot.aim = (out) => { const pa = g.simT * 0.012, t = W.chapterTime, my = atan2(F.pos.z, F.pos.x), lag = W.wrap(pa - my) * 2000; const slot = lerp(-10, 55, S(8, 40, t)) - 70 * S(52, 76, t), rad = 2000 + (t < 45 ? 34 : lerp(34, -46, S(45, 70, t))) + 8 * sin(t * 0.3); pilot.speed = clamp(24 + (lag - slot) * 0.10, 17, 42); const a = my + (F.v * 1.6 + 10) / 2000; out.set(cos(a) * rad, 566 + 12 * sin(t * 0.21) + 16 * S(48, 62, t), sin(a) * rad); }; },
    gaze: t => t > 6 && (t % 13) < 8 ? _t.copy(g.rays[Math.floor(t / 13) % 7].m.position) : null,
    shots: [['chase', 9, { d: 26, h: 7 }], ['far', 11, { a: 2.0, d: 130, h: 30, turn: 0.3, fov: 46 }], ['side', 10, { s: 1, a: 1.5, a2: 1.8, d: 34, h: 4 }], ['belly', 8, {}], ['front', 9, { d: 48, d2: 34, r: 14, fov: 46 }], ['side', 10, { s: -1, a: 1.7, a2: 1.3, d: 30, h: 3 }], ['head', 7, { s: 1, a: 0.9, a2: 0.5 }], ['top', 9, { h: 58, fov: 52 }], ['back', 8, {}], ['far', 12, { a: 2.6, d: 230, h: 44, fov: 40 }], ['wing', 7, { s: -1 }]] });
  P.climb = light => part({ title: 'The climb', say: 'Higher', light: light || 'golden', secs: 78, fly: { vigour: 1, speed: 34 },
    start() { const p = [], s = findSky('full', 3000, 2400, 1800), a0 = 0.4; for (let i = 0; i <= 26; i++) { const t = i / 26, a = a0 + i * 0.27, r = 330 + 60 * sin(i); p.push([s[0] + sin(a) * r, 640 + 1950 * Math.pow(t, 0.94), s[1] + cos(a) * r]); } place(p, 34); F.pitch = 0.4; pilot.lead = 1.2; },
    shots: [['chase', 9, { d: 21, h: 2 }], ['belly', 8, {}], ['side', 9, { s: 1, a: 1.9, a2: 1.2, d: 22, h: -2, h2: 2 }], ['back', 9, { y: -5 }], ['far', 11, { a: 2.2, d: 260, h: -40, up: 30, fov: 46 }], ['front', 8, { d: 26, d2: 17 }], ['wing', 8, { s: 1 }], ['top', 9, { h: 40, fov: 54 }], ['chase', 9, { d: 24, h: 4 }]] });
  P.edge = light => part({ title: 'The thin sky', say: 'Where the Welkin ends', light: light || 'dusk', secs: 96, fly: { vigour: 0.5, speed: 27, bank: 0.5 },
    start() { const m = g.skyU.uMoon.value, y = atan2(m.x, m.z); place(roam(2600, -900, y - 0.25, 2900, t => 2750 + 130 * sin(t * 5) + 200 * t, 0.10), 28); },
    gaze: t => (t % 20) < 11 ? _t.copy(F.pos).addScaledVector(g.skyU.uMoon.value, 900) : null, on: [[60, roar]],
    shots: [['chase', 11, { d: 23, h: 1, h2: 0 }], ['far', 12, { a: 2.95, d: 120, h: -26, up: 26, turn: 0.18, fov: 44 }], ['side', 10, { s: 1, a: 1.6, a2: 1.9, d: 22, h: -1 }], ['top', 9, { h: 46, fov: 56 }], ['head', 8, { s: -1, a: 0.8, a2: 1.3 }], ['far', 12, { a: 0.6, d: 240, h: 55, lead: 0.1, fov: 44 }], ['back', 8, { y: -3 }], ['belly', 8, {}], ['far', 14, { a: 3.3, d: 90, d2: 240, h: -12, up: 14, turn: -0.2, fov: 40 }], ['wing', 8, { s: 1 }]] });
  P.stoop = light => part({ title: 'The stoop', say: 'Down', light: light || 'golden', secs: 62, fly: { bank: 0.7, speed: 30 },
    start() { const s = findSky('gap', 900, 2600, 1700), y = sunYaw(true) + 0.7; P._s = { s, y }; const a = [s[0] - sin(y) * 900, s[1] - cos(y) * 900], q = d => [a[0] + sin(y) * d, 0, a[1] + cos(y) * d], p = [[0, 2400], [150, 2425], [290, 2390], [400, 2250], [560, 1900], [720, 1450], [850, 1000], [950, 600], [1030, 280], [1120, 90], [1260, 22], [1480, 6], [1750, 5], [2050, 6], [2350, 26], [2700, 60], [3100, 80]].map(([d, h]) => { const r = q(d); r[1] = h; return r; }); place(p, 26); pilot.lead = 1.0; pilot.vigour = 0.5; },
    step(dt, t) { const h = F.pos.y; pilot.tuck = pilot.at > 330 && h > 330 ? 1 : 0; if (h < 420 && F.pitch < -0.5) pilot.lead = 1.4; }, on: [[3.6, roar]],
    shots: [['side', 5.5, { s: 1, a: 1.3, a2: 1.6, d: 20, h: 2 }], ['head', 4, { s: -1, a: 0.7, a2: 0.9 }], ['chase', 8, { d: 17, h: 5, sway: 0.4, cloud: 1 }], ['side', 6, { s: -1, a: 1.8, a2: 1.5, d: 19, h: 3, cloud: 1 }], ['back', 5, { y: 6, cloud: 1 }], ['chase', 9, { d: 18, h: 5, sway: 0.3, cloud: 1 }], ['front', 7, { d: 26, d2: 16, r: 7 }], ['wing', 7, { s: 1, h: 1 }], ['far', 9, { a: 1.8, d: 120, h: 12, fov: 34 }], ['chase', 6, { d: 20, h: 6 }]] });
  P.ember = () => part({ title: 'The Fleece on fire', light: 'dusk', secs: 92, fly: { vigour: 0.4, speed: 27, bank: 0.55 },
    start() { const s = findSky('full', -3200, -2300, 2000), y = sunYaw() - 0.35; place(roam(s[0] - sin(y) * 700, s[1] - cos(y) * 700, y, 2700, t => 556 + 30 * sin(t * 8) + 40 * t, 0.14), 28); },
    shots: [['far', 12, { a: 2.9, d: 150, h: 20, up: 12, fov: 42 }], ['chase', 9, { d: 21, h: 3 }], ['side', 10, { s: 1, a: 1.5, a2: 1.9, d: 22, h: 2 }], ['wing', 8, { s: -1 }], ['far', 12, { a: 1.6, d: 330, h: 34, turn: 0.25, fov: 34 }], ['front', 9, { d: 32, d2: 20, fov: 42 }], ['head', 7, { s: 1, a: 1.2, a2: 0.7 }], ['flyby', 9, { ahead: 110, r: -13, h: 2 }], ['chase', 10, { d: 26, h: 7 }]] });
  P.lanterns = () => part({ title: 'Lantern night', say: 'Lantern night', light: 'lantern', secs: 96, clear: 0.75, fly: { vigour: 0.45, speed: 23, bank: 0.85 },
    start() { isle.lanterns = true; place([[330, 40, 640], [240, 46, 560], ...ring(60, 420, 128, 104, 1.1, 1.1 - 2 * PI * 1.1, 52, 96, 14), ...ring(60, 420, 96, 128, 1.1 - 2 * PI * 1.18, 1.1 - 2 * PI * 2.25, 104, 58, 14), [330, 70, 330], [380, 84, 120]], 23); pilot.lead = 1.05; }, on: [[52, roar]],
    gaze: t => (t % 12) < 7 ? _t.set(60, 95, 400) : null,
    shots: [['spot', 10, { at: [150, 9, 640], to: [120, 14, 610], on: [40, 78, 330], mix: .35, fov: 58 }], ['chase', 9, { d: 19, h: 4 }], ['side', 9, { s: 1, a: 1.45, a2: 1.8, d: 24, h: 3 }], ['spot', 11, { at: [40, 58, 590], to: [66, 66, 566], fov: 60 }], ['head', 7, { s: 1, a: 0.6, a2: 1.0 }], ['far', 11, { a: 1.7, d: 105, h: 14, turn: 0.4, lead: 0, fov: 52 }], ['belly', 7, {}], ['side', 9, { s: 1, a: 1.7, a2: 1.3, d: 30, h: 6 }], ['spot', 11, { at: [-70, 30, 600], to: [-40, 36, 590], on: [50, 80, 330], mix: .5, fov: 56 }], ['back', 8, {}], ['chase', 9, { d: 22, h: 7 }]] });
  P.home = () => { let phase = 0, t0 = 0, from = new V(), y0 = 0, p0 = 0; return part({ title: 'Home to roost', say: 'Home', light: 'dusk', secs: 74, fly: { vigour: 0.5, speed: 24, bank: 0.8 },
    start() { phase = 0; place([[-300, 90, -380], [-120, 120, -260], [60, 128, -190], [180, 118, -80], [260, 100, 60], [330, 84, 200], [440, 80, 330], [560, 78, 330], [590, 74, 220], [530, 70, 180], [470, 67, 196]], 24); pilot.lead = 1.1; },
    step(dt, t) { if (phase === 0 && pilot.path && pilot.at > pilot.path.L - 26) { phase = 1; t0 = t; from.copy(F.pos); y0 = F.yaw; p0 = F.pitch; W.perched = true; P._v = F.v; }
      if (phase === 1) { const k = (t - t0) / 3.6, e = clamp(k, 0, 1), m = e * (2 - e); _t.set(rest.s.x, rest.y, rest.s.z); F.pos.lerpVectors(from, _t, m); F.pos.y += 3.2 * sin(e * PI); const to = -1.9; F.yaw = y0 + W.wrap(to - y0) * S(0.35, 1, e); F.pitch = lerp(p0, 0.62, S(0, 0.45, e)) * (1 - S(0.72, 1, e)); F.bank *= 1 - dt * 3; F.effort = W.ease(F.effort, e < 0.85 ? 0.85 : 0, 5, dt); F.fold = S(0.9, 1.3, k); life.stand = S(0.45, 0.95, e); F.v = 10 * (1 - e); if (k > 1.4) { phase = 2; F.v = 0; } }
      if (phase === 2) { F.pos.y = rest.y + 0.04 * sin(t * 1.5) - 0.55 * S(9, 13, t - t0); F.pitch = 0.02 * sin(t * 0.7); life.wantPitch = 0.45 * S(8, 14, t - t0); } },
    gaze: t => t < 26 ? _t.set(0, 120, -30) : null,
    shots: [['far', 9, { a: 2.7, d: 95, h: 26, lead: 0.3, fov: 50 }], ['chase', 8, { d: 20, h: 5 }], ['side', 8, { s: 1, a: 1.5, a2: 1.9, d: 23, h: 3 }], ['back', 6, {}], ['chase', 8, { d: 21, h: 6 }], ['spot', 13, { at: [398, 70, 246], to: [402, 66, 244], fov: 56, fov2: 44, rock: 1 }], ['head', 8, { s: 1, a: 1.1, a2: 0.75, d: 7, rock: 1 }], ['spot', 30, { at: [486, 74, 262], to: [560, 96, 330], fov: 42, rock: 1 }]] }); };
  P.stunt = () => part({ title: 'Showing off', say: 'Showing off', light: 'day', clear: 0.5, secs: 74, fly: { vigour: 0.9, speed: 44, bank: 1, lead: 0.8 },
    start() { const a = isle.arch, n = [sin(a.yaw), cos(a.yaw)]; place([[700, 60, 300], [600, 26, 210], [530, 22, 160], [450, 26, 120], [350, 24, 180], [330, 20, 300], [200, 9, 400], [20, 8, 440], [-150, 12, 470], [a.x + n[0] * 120, 18, a.z + n[1] * 120], [a.x, 20, a.z], [a.x - n[0] * 100, 24, a.z - n[1] * 100], [-540, 60, 60], [-430, 140, -170], [-210, 200, -260], [-60, 190, -180], ...ring(0, -30, 105, 105, PI + 0.3, PI - 3.4, 178, 168, 10), [260, 110, 160], [330, 40, 330], [420, 12, 480], [560, 6, 640], [720, 10, 800]], 40); },
    on: [[4, () => roll(1)], [23, () => roll(-1)], [36, roar], [52, () => roll(1)], [64, () => roll(-1)]],
    shots: [['chase', 7, { d: 17, h: 4 }], ['flyby', 5, { ahead: 110, r: 9, h: 2 }], ['front', 6, { d: 26, d2: 16 }], ['chase', 8, { d: 18, h: 3, sway: 0.2 }], ['side', 6, { s: 1, a: 1.8, a2: 1.3, d: 19, h: 1 }], ['far', 7, { a: 2.2, d: 110, h: 20, fov: 48 }], ['spot', 8, { at: [-88, 118, 66], fov: 62 }], ['wing', 6, { s: -1 }], ['chase', 8, { d: 19, h: 5 }], ['flyby', 6, { ahead: 120, r: -10, h: 1 }], ['side', 8, { s: -1, a: 1.4, a2: 2, d: 18, h: 0.8 }]] });

  W.plays('dragon-flight', { styles: {
    wander: { title: 'A day on the wing', chapters: () => [P.waking(), P.castle(), P.harbour(), P.sea(), P.grey(), P.fleece(), P.towers(), P.stoop('day'), P.climb('golden'), P.edge('golden'), P.ember(), P.rays('dusk'), P.lanterns(), P.home()] },
    playful: { title: 'Showing off', chapters: () => [P.stunt(), P.stoop('day'), P.towers()] },
    dusk: { title: 'Dusk, slowly', chapters: () => [P.ember(), P.rays('dusk'), P.edge('dusk'), P.lanterns(), P.home()] },
    heights: { title: 'Sea to stars', chapters: () => [P.sea(), P.grey(), P.climb('golden'), P.edge('golden')] },
  } });
  g.begin(); W.begin();
  window.__pilot = { pilot, F, P, life, isle, rest, get shot() { return cur && cur.k; } };
}
