// What he does and how it is filmed.
import { MOODS } from './look.js';
const C = window.SkateCore, B = window.SkateBrain, clamp = C.clamp;
const EASY = ['Ollie', 'Kickflip', 'Heelflip', 'Nollie'], HARD = ['Tre flip', 'Laser flip', 'Hardflip', 'Kickflip', 'Heelflip'];

export function makeStyles(W, film, shots, cs, sees) {
  const g = W.g, park = g.park, F = B.features(park), tune = g.tuning, tape = film.tape, R = W.rnd, pick = W.pick;
  let h = B.hands(), plan = null, run = null, used = {}, shotName = '', cutAt = 0, cfg = {}, film0 = 0, queue = [], tries = 0, script = [], bailing = 0, retry = null, replay = null, log = [], shotT = 0, lastRun = '', still = 0, slowMo = 0, meantime = 0;
  film.tick = (s, gs, a) => tape.add(s, gs, a.steer, a.ry);
  // the picture runs a moment behind the skating
  film.paint = dt => {
    film.pace(dt * 1000);
    if (replay) { replay.t += dt; const r = replay, sp = r.speed * (r.u = clamp(r.t / .25, .2, 1)); film.time += dt * sp; film.dtFilm = dt * sp; if (film.time > r.to || r.t > r.max) endReplay(); }
    else { const goal = tape.time - film.LAG; let d = dt * film.rate; if (film.rate > 0) { const e = goal - film.time; d = Math.max(0, d + clamp(e, -.4, .4) * Math.min(1, dt * 5)); } else if (bailing) d = dt * .8; film.time += d; film.dtFilm = d; }
    film.frame(dt); W.shoot(film.cam, dt);
  };
  const setShot = (name, fn) => { shotName = name; film.shot = fn; film.cut = true; cs.seed = R() * 50; shotT = 0; log.push([W.time.toFixed(1), name]); };
  const newer = (list, tag) => { let best = null, bs = 1e9; for (const x of list) { const u = (used[tag + x] ?? -50) + R() * (cfg.loose || 7); if (u < bs) { bs = u; best = x; } } return best; };
  const mark = (x, tag) => { used[tag + x] = tries; };

  // ---- thinking up a run
  function dream(d, s) {
    const t1 = cfg.tricks || EASY, t2 = cfg.big || HARD, zone1 = cfg.zone1 || ['ledge', 'long', 'short', 'flat'], zone2 = cfg.zone2 || ['stairs', 'bank', 'low', 'flat'], moves = [];
    const a = newer(zone1, 'a' + d), b = newer(zone2, 'b' + d), grind = f => { const inn = newer(t1, 'in'), out = newer(R() < (cfg.hard ?? .3) ? t2 : t1, 'out'); return { grind: f, in: inn, out, hold: W.range(.62, .86) }; }, flat = at => ({ flat: newer(R() < (cfg.hard ?? .3) ? t2 : t1, 'f'), at });
    const one = a === 'flat' ? flat(d > 0 ? W.range(3, 8) : W.range(9, 5)) : grind(a), two = b === 'flat' ? flat(d > 0 ? W.range(15, 19) : W.range(20, 16)) : b === 'low' ? grind('low') : { gap: b, trick: newer(R() < (cfg.hard ?? .3) ? t2 : t1, 'g') };
    if (d > 0) { if (R() < .3 && a !== 'long' && a !== 'flat') moves.push(flat(-1.2)); moves.push(one, two); } else moves.push(two, one);
    const wall = R() < (cfg.air ?? .6) ? newer(cfg.walls || ['Ollie', 'Kickflip', 'Heelflip', 'Ollie', 'Tre flip'], 'w') : '';
    return { dir: d, moves, wall, endX: W.range(-2.1, 2.1), a, b };
  }
  function choose(d) {
    const s = g.s; let n = 0;
    if (script.length) { const r = { ...script[0], dir: d }; if (!script[0].dir || script[0].dir === d) { script.shift(); const f = r.bail ? B.findBail(s, r, park, tune, { pushT: h.pushT }) : B.find(s, r, park, tune, { pushT: h.pushT }); if (f) return take(f, r); if (r.bail) script.unshift({ ...r, bail: false }); } }
    while (n++ < 9) { const r = dream(d, s), f = B.find(s, r, park, tune, { pushT: h.pushT }); if (f) return take(f, r); }
    for (const x of [1, -1, 0, 2, -2]) { const r = { dir: d, moves: [{ flat: pick(EASY), at: d > 0 ? 3 : 13 }], wall: '', endX: x }, f = B.find(s, r, park, tune, { pushT: h.pushT }); if (f) return take(f, r); }
    take({ run: { dir: d, moves: [], wall: '', endX: 0 }, nudge: [] }, { dir: d, moves: [] });
  }
  function take(f, r) {
    run = f.run; run.bail = r.bail; run.film = r.film; run.slow = r.slow; run.replay = r.replay; tries++; const s = g.s; run.start = { x: s.x, z: s.z, yaw: s.yaw, v: s.v }; run.nudge = f.nudge; run.T = tape.time; run.path = f.path || []; plan = B.build(park, run, s, f.nudge);
    if (r.a) { mark(r.a, 'a' + r.dir); mark(r.b, 'b' + r.dir); } for (const m of run.moves) { if (m.in) mark(m.in, 'in'); if (m.out) mark(m.out, 'out'); if (m.flat) mark(m.flat, 'f'); if (m.gap) mark(m.trick, 'g'); } if (run.wall) mark(run.wall, 'w'); frame(run);
  }

  // ---- which camera for which piece of the run; each entry waits for him to pass a line.
  // Every idea is checked against the path he is about to take: a camera that would be staring
  // at the side of a ledge is no use.
  function best(name, d, z0, z1, m) {
    const seg = run.path.filter(p => (p[2] - z0) * d >= 0 && (p[2] - z1) * d <= 0 || (Math.abs(z1) > 90 && (p[2] - z0) * d >= 0)), f = m && (F[m.grind || m.gap]), r = W.range, c = [], first = R() < .66 ? 1 : -1;
    if (name === 'stand') { if (f) { const end = d > 0 ? f.b : f.a, mid = (f.a + f.b) / 2; for (const sx of W.shuffle([1, -1])) { c.push(shots.stand(f.x + sx * r(.95, 1.5), .22, end + d * r(1.8, 2.8), { size: 2.3, max: 78, aper: .4 }), shots.stand(f.x + sx * r(2.6, 3.8), r(.3, .7), mid + d * r(0, 1.4), { size: 2.5 }), shots.stand(f.x + sx * r(1.5, 2.2), .24, end + d * r(3.5, 5), { size: 2.5, max: 70 })); } W.shuffle(c); } else { const zm = (z0 + z1) / 2, p = seg.reduce((a, b) => Math.abs(b[2] - zm) < Math.abs(a[2] - zm) ? b : a, seg[0] || [0, 0, zm]); for (const sx of W.shuffle([1, -1])) c.push(shots.stand(p[0] + sx * r(1.2, 2), .2, zm + d * r(1, 2.5), { size: 2.4, max: 80 }), shots.stand(p[0] + sx * r(3, 4.5), r(.3, .9), zm, { size: 2.7 })); } }
    else if (name === 'wall') { const q = park.quarters[d > 0 ? 1 : 0], lip = q.toe + d * 3.19; for (const sx of W.shuffle([1, -1])) c.push(shots.stand(sx * r(3.5, 4), r(2.9, 3.3), lip + d * r(-.2, .5), { size: 2.6, max: 70, floor: .2, fish: .12 }), shots.stand(sx * r(1.6, 2.8), .28, q.toe - d * r(.4, 1.6), { size: 3.1, max: 78, fish: .2, aper: 0 }), shots.stand(sx * r(4.6, 6), r(1.1, 2), q.toe + d * r(0, 1.6), { size: 3.1 }), shots.stand(sx * r(.5, 2.6), 3.15, lip + d * .16, { size: 2.7, max: 76, floor: .3, fish: .25, aper: 0 })); W.shuffle(c); }
    else for (const sd of [first, -first]) c.push(shots[name](d, sd));
    let b = null, bs = -1; for (const fn of c) { const v = sees(fn, seg); if (v > bs + .06) { bs = v; b = fn; } if (v > .93) break; } return { fn: b, v: bs };
  }
  function frame(r) {
    const d = r.dir, list = [], at = (z, name, fn) => list.push({ z, name, fn });
    if (r.film) { for (const [z, name, ...a] of r.film) at(z, name, name === 'stand' ? shots.stand(...a) : name === 'wall' ? best('wall', d, z, 99).fn : shots[name](d, a[0] ?? 1)); queue = list; return; }
    const lens = cfg.lens || ['fish', 'dolly', 'tail', 'lead', 'stand', 'chase', 'fish', 'long', 'stand'], q = park.quarters[d > 0 ? 1 : 0];
    const go = (z, z1, m) => { let done = null; for (let k = 0; k < 5; k++) { const n = newer(lens, 's'); mark(n, 's'); const b = best(n, d, z, z1, m); if (!done || b.v > done.v) done = { n, ...b }; if (b.v > .88) break; } at(z, done.n, done.fn); };
    const hot = r.moves.filter(m => m.grind || m.gap), first = d > 0 ? -3.4 : 25.6, split = d > 0 ? 13.8 : 14.2, endz = q.toe - d * .4;
    if (r.moves.length < 2) go(first, endz, hot[0]); else { const [m0, m1] = r.moves.slice(-2); go(first, split, m0.flat ? null : m0); go(split, endz, m1.flat ? null : m1); }
    if (r.wall || R() < .6) { const b = best('wall', d, endz, 99); if (b.v > .7) at(endz, 'wall', b.fn); }
    queue = list;
  }

  function startReplay(from, to, fn, speed) { replay = { t: 0, from, to, speed, max: 9 }; film.time = from; film.rate = 0; film.snap = true; film.who.reset(); setShot('replay', fn); }
  function endReplay() { replay = null; film.rate = 1; film.time = tape.time - film.LAG; film.snap = true; film.who.reset(); const l = film.resume; if (l) setShot(l[0], l[1]); }

  const hold = () => { W.stick(0, 0); W.look(0, 0); W.press(W.B.A, 0); };
  function set(o) { g.place(o); film.reset(); tape.add(g.s, null, 0, 0); film.time = tape.time; film.rate = 1; plan = null; run = null; h = B.hands(); bailing = 0; replay = null; still = 0; queue = []; }
  function drive(dt) {
    const s = g.s; W.press(W.B.LB, 1); if (replay) { hold(); return; }
    const I = film.info, fz = I.s ? I.s.z : s.z, D = run ? run.dir : 1; shotT += dt;
    // cuts happen on what we see, not on what has happened
    if (queue.length && film.time > (run.T || 0) - .05 && (fz - queue[0].z) * D > 0 && (!I.air || shotT > 5) && Math.cos(I.s.yaw) * D > -.2 || (queue.length && shotName === '')) { const q = queue.shift(); if (shotT > 1.1 || shotName === '') setShot(q.name, q.fn); }
    if (s.mode === 'bail') { hold(); if (!bailing) { bailing = .001; retry = run; } bailing += dt; film.rate = s.time - s.bailAt > .98 ? 0 : 1; if (bailing > 2.35 && W.dark() < .01) { const r = retry; bailing = .002; W.cut(() => { if (r && r.start) { const st = { ...r.start }; if (st.v < 4) { st.v = 6.5; st.z = r.dir > 0 ? -3.6 : 25.8; st.x = clamp(st.x, -2, 2); st.yaw = r.dir > 0 ? 0 : Math.PI; } set(st); if (r.bail) script.unshift({ ...r, bail: false, film: r.film2 || r.film, slow: true }); } else set({ x: 0, z: -3, yaw: 0, v: 6 }); shotName = ''; }, .35, .6); bailing = -99; } return; }
    const back = plan && Math.cos(s.yaw) * plan.d < 0;
    if (!plan || (back && !s.quarterAir && s.mode === 'roll')) choose(Math.cos(s.yaw) >= 0 ? 1 : -1);
    // stuck: never on camera for long
    still = s.v < .5 && !C.quarterAt(park, s.x, s.z) ? still + dt : 0; if (still > 1.6 && W.dark() < .01) { still = 0; W.cut(() => { set({ x: 0, z: -3, yaw: 0, v: 6 }); shotName = ''; }); }
    B.ride(s, plan, h, dt * film.rate, { park });
    W.stick(h.steer, 0); W.look(h.rx, h.ry); W.press(W.B.A, h.push ? 1 : 0); if (h.key) W.tapKey(B.KEYS[h.key], .07);
    // slow the best ones down a little
    const want = run.slow && I.s && I.air && I.trick && I.pop && I.s.t - I.pop.t < .9 ? .34 : 1; film.rate = want < film.rate ? Math.max(want, film.rate - dt * 5) : Math.min(1, film.rate + dt * 2.2);
  }
  const chapter = (title, mood, start, c) => ({ title, say: c.say, secs: c.secs, enter() { film.mood(mood); cfg = c; used = {}; tries = 0; script = (c.script || []).map(x => ({ ...x })); shotName = ''; set(start); film.who.paperOn = 0; c.enter && c.enter(); }, step(dt, t) { drive(dt); c.step && c.step(dt, t); }, leave() { film.rate = 1; replay = null; } });
  W.expose({ get log() { return log; }, get run() { return run; }, get shot() { return shotName; } });

  const south = { x: 0, z: -3.6, yaw: 0, v: 6.5 };
  return {
    session: { title: 'A session', chapters: [
      chapter('Warm-up', 'gold', south, { secs: 75, say: 'A session at Skate Lab', hard: .1 }),
      chapter('Ledges', 'day', south, { secs: 75, zone1: ['ledge', 'ledge', 'flat'], zone2: ['low', 'bank', 'low', 'flat'] })
    ] },
    line: { title: 'One line', chapters: [chapter('One line', 'dusk', south, { secs: 90, hard: .6, air: .9 })] },
    close: { title: 'Close', chapters: [chapter('Close', 'night', south, { secs: 90, hard: .5, lens: ['fish', 'feet', 'fish', 'lead', 'tail'] })] }
  };
}
