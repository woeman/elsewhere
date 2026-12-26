/* The skater's head for watch-me-play. It only ever holds a controller: left stick, push, and
   the right-stick flicks (load down, flick up; load up, flick down for a nollie). Tre, laser and
   hardflips are the game's own keys, because they have no stick gesture.
   Before each run through the park it imagines the run with the real physics (core.js is
   repeatable), throws away the ones that would hang up, and rides the best of the rest. */
(function (host) {
  'use strict';
  const C = host.SkateCore || (typeof require === 'function' ? require('../src/core.js') : null);
  const clamp = C.clamp, wrap = C.wrap, HALF = Math.PI / 2;
  const KEYS = { 'Tre flip': 'KeyT', 'Laser flip': 'KeyL', Hardflip: 'KeyH' };
  const FLICK = { Ollie: [1, 0], Nollie: [-1, 0], Kickflip: [1, 1], Heelflip: [1, -1] };

  // Where the lanes are. x is the line to ride; from/to are where the thing starts and ends, going north.
  function features(p) {
    const edge = l => l.x + (l.edge === 'right' ? .5 : -.5) * l.width;
    return {
      ledge: { id: 0, x: edge(p.ledge), a: p.ledge.start, b: p.ledge.end, h: p.ledge.height, band: 1 },
      low: { id: 1, x: edge(p.ledges[0]), a: p.ledges[0].start, b: p.ledges[0].end, h: p.ledges[0].height, band: 2 },
      long: { id: 2, x: p.rails[0].x, a: p.rails[0].start, b: p.rails[0].end, h: p.rails[0].height, band: 1, rail: 1 },
      short: { id: 3, x: p.rails[1].x, a: p.rails[1].start, b: p.rails[1].end, h: p.rails[1].height, band: 1, rail: 1 },
      stairs: { x: p.stairs.x, a: p.stairs.approach, b: p.stairs.end, lip: p.stairs.lip, top: p.stairs.start, h: p.stairs.height, band: 2 },
      bank: { x: p.ramp.x, a: p.ramp.start, b: p.ramp.runout, lip: p.ramp.end, h: p.ramp.height, band: 2 }
    };
  }

  // A run is written like a skater would say it:
  //   { dir: 1, moves: [ {flat:'Kickflip', at:1}, {grind:'ledge', in:'Kickflip', out:'Heelflip', hold:.7}, {gap:'stairs', trick:'Tre flip'} ], wall:'Ollie', endX: 1 }
  // build() turns that into a path to steer along and marks on the ground to pop at.
  function build(p, run, s, nudge) {
    const F = features(p), d = run.dir, knots = [], acts = [], n = nudge || {};
    const put = (z, x) => knots.push([z, x]);
    put(s.z, s.x);
    const v = run.pace || 7.2;
    run.moves.forEach((m, i) => {
      const off = (n[i] || 0);
      if (m.flat) { acts.push({ z: m.at - d * off, trick: m.flat, what: 'flat' }); if (m.x !== undefined) { put(m.at - d * 1.6, m.x); put(m.at + d * 3, m.x); } }
      if (m.grind) {
        const f = F[m.grind], start = d > 0 ? f.a : f.b, end = d > 0 ? f.b : f.a;
        // Pop so the way down meets the metal a little after its start.
        const tCatch = .29 + Math.sqrt(Math.max(.01, (.675 - f.h) / 7.9));
        const z = start + d * (m.deep === undefined ? .75 : m.deep) - d * v * tCatch;
        acts.push({ z: z - d * off, trick: m.in || 'Ollie', what: 'in', f: m.grind, vz: 1, start, deep: m.deep === undefined ? .75 : m.deep, tCatch, off });
        put(start - d * (f.band === (d > 0 ? 1 : 2) ? 5.2 : f.band === 1 ? 2.6 : 3), f.x); put(end + d * .8, f.x);
        const hold = m.hold === undefined ? .8 : m.hold;
        if (m.out) acts.push({ z: start + (end - start) * hold, trick: m.out, what: 'out', f: m.grind });
        else acts.push({ z: end, trick: '', what: 'off', f: m.grind });
      }
      if (m.gap) {
        const f = F[m.gap];
        put(d > 0 ? f.a - 2.2 : f.b + 2.4, f.x); put(d > 0 ? f.b + .6 : f.a - .4, f.x);
        let z = m.gap === 'stairs' ? (d > 0 ? f.lip - .42 : f.b + .55) : f.lip - d * .34;
        acts.push({ z: z - d * off, trick: m.trick || 'Ollie', what: 'gap', f: m.gap });
      }
      if (m.lane !== undefined) put(m.at, m.lane);
    });
    const q = p.quarters[d > 0 ? 1 : 0], ex = clamp(run.endX === undefined ? s.x : run.endX, -2.3, 2.3);
    put(q.toe - d * .6, ex); put(q.toe + d * 6, ex);
    // Where the run has nothing to hit, thread the clear lane nearest the way there.
    const used = band => run.moves.some(m => (m.grind && F[m.grind].band === band) || (m.gap && F[m.gap].band === band));
    for (const [band, z0, z1, lanes] of [[1, 5, 12.4, [-1.55, 2.75, -5.2, 6]], [2, 15, 24, [1.08, -3.5, 5.6]]]) {
      if (used(band) || (s.z - (d > 0 ? z1 : z0)) * d > 0) continue;
      knots.sort((a, b) => (a[0] - b[0]) * d);
      const x = pathX(knots, (z0 + z1) / 2, d), want = run.lanes && run.lanes[band] !== undefined ? run.lanes[band] : lanes.reduce((a, b) => Math.abs(b - x) < Math.abs(a - x) ? b : a);
      put(z0 - .3, want); put(z1 + .3, want);
    }
    knots.sort((a, b) => (a[0] - b[0]) * d);
    return { d, knots, acts, wall: run.wall || '', wallAt: run.wallAt || .13, q, run, i: 0, lane: ex };
  }

  function pathX(k, z, d) {
    if ((z - k[0][0]) * d <= 0) return k[0][1];
    for (let i = 1; i < k.length; i++) if ((z - k[i][0]) * d <= 0) {
      let u = (z - k[i - 1][0]) / (k[i][0] - k[i - 1][0] || 1); u = clamp(u, 0, 1); u = u * u * (3 - 2 * u);
      return k[i - 1][1] + (k[i][1] - k[i - 1][1]) * u;
    }
    return k[k.length - 1][1];
  }

  // What the thumbs do. o is the controller state: steer, push, rx, ry, key.
  function hands() { return { steer: 0, push: 0, rx: 0, ry: 0, key: '', next: '', t: 0, flick: 0, pushT: 0, wait: 0, popped: -9 }; }

  function ride(s, plan, h, dt, opt) {
    const d = plan.d, o = opt || {};
    h.key = ''; h.t += dt; h.wait -= dt;
    const act = plan.acts[plan.i];
    // --- steering: look down the line and lean toward it
    const ahead = clamp(1.1 + s.v * .22, 1.3, 2.9), tz = s.z + d * ahead;
    const tx = pathX(plan.knots, tz, d), want = Math.atan2(tx - s.x, d * ahead), err = wrap(want - s.yaw);
    const air = s.mode === 'air' && !s.quarterAir;
    let steer = clamp(err * (air ? 2.4 : 3.6), -1, 1);
    if (s.mode === 'grind' || s.quarterAir || Math.cos(s.yaw) * d < 0) steer = 0;
    h.steer += (steer - h.steer) * (1 - Math.exp(-dt * 16));
    if (Math.abs(h.steer) < .02) h.steer = 0;
    // --- how far to the next mark
    let mark = Infinity, zPop = 0;
    if (act) {
      zPop = act.z;
      if (act.what === 'in') zPop = act.start + d * act.deep - d * Math.max(3, s.v) * act.tCatch - d * act.off;
      mark = (zPop - s.z) * d;
    }
    const toWall = (plan.q.toe - s.z) * d, sec = mark / Math.max(1, s.v);
    // --- pushes: a steady foot, never while setting up
    h.pushT -= dt; h.push = 0;
    const slope = C.quarterAt(o.park, s.x, s.z)?.slope || 0;
    const last = toWall < 5.2 && plan.i >= plan.acts.length;               // one more for the wall
    if (s.mode === 'roll' && h.pushT <= (last ? .2 : 0) && s.v < (last || plan.run.wall ? 8.4 : plan.run.pace || 8.1) && slope < .1 && Math.cos(s.yaw) * d > 0 && toWall > 2.4 && sec > (plan.run.wall ? .7 : .84) && !s.bailing && C.surface(o.park, s.x, s.z) < .02 && h.t - h.popped > (plan.run.wall ? .64 : .72)) {
      h.push = 1; h.pushT = plan.run.wall ? .52 : s.v < 3 ? .66 : .78; h.held = h.pushT - .12;
    } else h.push = h.pushT > (h.held || 9) ? 1 : 0;
    // --- the trick: thumb loads, then flicks on the mark
    const ready = act && (act.what === 'out' ? s.mode === 'grind' : act.what === 'off' ? false : s.mode === 'roll');
    h.rx += (0 - h.rx) * Math.min(1, dt * 14); if (h.flick <= 0) h.ry += (0 - h.ry) * Math.min(1, dt * 18);
    h.flick -= dt;
    if (act && act.what === 'off') { if (mark < -.1) plan.i++; }
    else if (act && act.trick && mark < -.9 && s.mode !== 'grind') plan.i++;      // missed the mark, let it go
    else if (ready) {
      const g = FLICK[act.trick];
      if (g) {
        if (sec < .42) { h.ry = g[0] * .95; h.flick = .05; }
        if (mark <= (s.v * dt) * .5) { h.ry = -g[0]; h.rx = g[1] * .75; h.flick = .1; plan.i++; h.popped = h.t; h.push = 0; }
      } else if (mark <= (s.v * dt) * .5) { h.key = act.trick; plan.i++; h.popped = h.t; h.push = 0; }
    }
    // --- at the lip of a quarter pipe
    if (plan.wall && s.mode === 'roll' && plan.i >= plan.acts.length && !plan.walled && slope > 1.7) {
      const len = C.quarterLength(plan.q), left = len - (s.z - plan.q.toe) * d, sp = Math.max(.2, Math.cos(s.yaw) * d * s.v / Math.hypot(1, slope));
      const g = FLICK[plan.wall];
      if (g && left / sp < .3) { h.ry = g[0] * .95; h.flick = .05; }
      if (left / sp < plan.wallAt * .6 && s.v > 1.2) { if (g) { h.ry = -g[0]; h.rx = g[1] * .75; h.flick = .1; } else h.key = plan.wall; plan.walled = true; h.popped = h.t; }
    }
    return h;
  }

  // Imagine it. Same thumbs, same physics, on a copy.
  function imagine(s0, plan, park, tune, o) {
    const s = JSON.parse(JSON.stringify(s0)), h = Object.assign(hands(), { pushT: o && o.pushT || 0 }), g = C.gesture(), opt = { park };
    if (s.quarterAir) s.quarterAir.q = park.quarters.find(q => q.toe === s0.quarterAir.q.toe);
    const fdt = 1 / 60, got = [], path = []; let last = s.eventId, minV = 9, out = false, t = 0, air = 0;
    s.eventId = last;
    for (let f = 0; f < 60 * 14; f++) {
      ride(s, plan, h, fdt, opt); if (f % 4 === 0) path.push([s.x, s.y, s.z]);
      let key = h.key;
      for (let k = 0; k < 2; k++) {
        const fl = C.sampleStick(g, h.rx, h.ry, s.time, tune);
        C.tick(s, { steer: Math.abs(h.steer) < .13 ? 0 : h.steer, push: !!h.push, pop: key || fl }, park, tune); key = '';
        if (s.eventId !== last) { last = s.eventId; got.push([s.fx, s.z, s.x, f * fdt]); if (s.fx === 'Bailed') return { ok: false, got, t: f * fdt, z: s.z, x: s.x, s, path }; }
      }
      t = f * fdt;
      if (s.quarterAir && !air) air = s.quarterAir.duration;
      const back = Math.cos(s.yaw) * plan.d < 0;
      if (back && s.mode === 'roll' && (plan.q.toe - s.z) * plan.d > -.9) { out = true; break; }
      if (s.v < .3 && f > 60 && s.mode === 'roll' && !back && !C.quarterAt(park, s.x, s.z)) break;
    }
    return { ok: out, got, t, s, air, h, path };
  }

  // Did it do what the run said?
  function kept(run, r) {
    if (!r.ok) return false;
    const seen = r.got.map(e => e[0]).filter(e => e !== 'Push'), names = [];
    for (const m of run.moves) {
      if (m.flat) names.push(m.flat);
      if (m.grind) { names.push(m.in || 'Ollie', '50–50 grind'); if (m.out) names.push(m.out); }
      if (m.gap) names.push(m.trick || 'Ollie');
    }
    let i = 0; for (const e of seen) if (e === names[i]) i++;
    if (i < names.length) return false;
    return !run.wall || (r.air > 0 && seen.includes(run.wall));
  }

  // Try small changes of mark until the run works, and still works a little early or late.
  function find(s, run, park, tune, o) {
    const tries = [0, .15, -.15, .3, -.3, .45];
    for (const wall of run.wall ? [.13, .1, .16] : [.13]) for (const k of tries) {
      let path = null; const nudge = run.moves.map(() => k), ok = [0, .07, -.07].every(j => {
        const plan = build(park, { ...run, wallAt: wall }, s, nudge.map(n => n + j)), r = imagine(s, plan, park, tune, o); path = path || r.path; return kept(run, r);
      });
      if (ok) return { nudge, run: { ...run, wallAt: wall }, path };
    }
    return null;
  }
  // The other way round: a run that ends on the concrete, near where it was meant to.
  function findBail(s, run, park, tune, o) {
    for (const k of [-.6, .6, -.9, .9, 1.1, -1.2, 0, 1.4, .4, -.4, 1.7]) {
      const nudge = run.moves.map(() => k), all = [0, .06, -.06].map(j => imagine(s, build(park, run, s, nudge.map(n => n + j)), park, tune, o));
      if (all.every(r => !r.ok && r.got.length && r.got[r.got.length - 1][0] === 'Bailed')) return { nudge, run, at: all[0].z, t: all[0].t, path: all[0].path };
    }
    return null;
  }

  host.SkateBrain = { features, build, ride, hands, imagine, kept, find, findBail, pathX, KEYS, FLICK };
  if (typeof module === 'object' && module.exports) module.exports = host.SkateBrain;
})(typeof window === 'undefined' ? globalThis : window);
