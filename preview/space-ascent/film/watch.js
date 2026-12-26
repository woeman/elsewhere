/* Watch me play: the space world's own runs. Loaded after ../shared/watch.js; without ?watch it does nothing.
   A pilot (autopilot below) holds the virtual controller and flies the Rebethan with the game's own controls and
   physics. The film crew (the shots) only ever moves the camera. */
(function () {
  'use strict';
  var W = window.Watch; if (!W || window.WATCH_PLANET) return;
  var G = W.g, B = W.B, K = 1000, T, v = [], tmpQ, up, fwd, loc, aim, camP, camL, camF, X, Y, Z;
  W.css('.hud,#radio,#meter,#title,#help,#helpkey,#hint,#bearing,#listen,#cap{display:none!important}');
  function kit() {
    if (T) return; T = G.THREE; for (var i = 0; i < 16; i++) v.push(new T.Vector3());
    tmpQ = new T.Quaternion(); up = new T.Vector3(); fwd = new T.Vector3(); loc = new T.Vector3(); aim = new T.Vector3(); camP = new T.Vector3(); camL = new T.Vector3(); X = new T.Vector3(1, 0, 0); Y = new T.Vector3(0, 1, 0); Z = new T.Vector3(0, 0, 1);
  }
  function V(x, y, z) { return new T.Vector3(x, y, z); }
  function sight(k) { return G.sights.by[k]; }
  // A point near a sight, in km, in the sight's own frame when it has one.
  function near(k, x, y, z) { var s = sight(k), p = V(x * K, y * K, z * K); if (s.q) p.applyQuaternion(s.q); return p.add(s.at); }
  function smooth(a, b, x) { return W.smooth((x - a) / (b - a)); }

  // ---------------------------------------------------------------- the pilot
  var P = { view: null, up: null, wob: 1, roll: 0, path: null, s: 0, avoid: null, len: 0 };
  function axis(i, c) { c = W.clamp(c, -1, 1); W.pad.axes[i] = Math.abs(c) < 0.015 ? 0 : Math.sign(c) * (0.14 + Math.abs(c) * 0.86); }
  var st = { p: 0, y: 0, r: 0 };
  // Steer the nose towards a point: eased sticks, a little human drift, wings held to P.up.
  function steer(target, speed, dt, o) {
    o = o || {}; var S = G.S; if (S.state !== 'flying') return;
    fwd.copy(Z).applyQuaternion(S.q); aim.copy(target).sub(S.pos); var far = aim.length() || 1; aim.multiplyScalar(1 / far);
    // Out here she slides: lean against the slide so she goes where she looks.
    if (S.speed > 60) aim.addScaledVector(S.vel, -0.75 / S.speed).addScaledVector(fwd, 0.75).normalize();
    var tt = G.t; aim.x += Math.sin(tt * 0.61 + 1) * 0.008 * P.wob; aim.y += Math.sin(tt * 0.83) * 0.007 * P.wob;
    loc.copy(aim).applyQuaternion(tmpQ.copy(S.q).invert());
    var ey = Math.atan2(-loc.x, loc.z), ep = Math.atan2(loc.y, Math.hypot(loc.x, loc.z)); if (loc.z < 0) ep *= 0.3;
    var g = o.gain || 2.4, wy = W.clamp(ey * g - S.av.y * 0.25, -1, 1), wp = W.clamp(ep * g * 0.85 - S.av.p * 0.2, -1, 1);
    st.y = W.ease(st.y, wy, 7, dt); st.p = W.ease(st.p, wp, 7, dt); axis(0, st.y); axis(1, -st.p);
    var roll = 0;
    if (P.roll) roll = P.roll; else if (P.up) { up.copy(P.up).applyQuaternion(tmpQ); var ra = Math.atan2(-up.x, up.y) - st.y * (o.bank === undefined ? 0.55 : o.bank); roll = W.clamp(W.wrap(ra) * 1.1, -1, 1); }
    st.r = W.ease(st.r, roll, 5, dt); W.press(B.RB, st.r > 0.02 ? Math.min(1, st.r) : 0); W.press(B.LB, st.r < -0.02 ? Math.min(1, -st.r) : 0);
    // Throttle: feather, coast or brake to hold a speed.
    var e = speed - S.speed; W.press(B.RT, e > 0 ? W.clamp(0.25 + e / 260, 0, 1) : (o.idle || 0)); W.press(B.LT, e < -60 ? W.clamp(-e / 700, 0, 1) : 0); W.press(B.A, o.boost && e > 200 ? 1 : 0);
  }
  // Fly a smooth line through points, looking a little way ahead along it.
  function route(pts) { P.path = new T.CatmullRomCurve3(pts, false, 'centripetal'); P.path.arcLengthDivisions = 400; P.len = P.path.getLength(); P.s = 0; }
  function follow(speed, dt, o) {
    o = o || {}; var S = G.S, L = Math.max(o.ahead || 260, S.speed * (o.look || 1.25)), q = v[0], n = 0;
    do { P.path.getPointAt(Math.min(1, P.s / P.len), q); if (P.s >= P.len || q.distanceTo(S.pos) > L) break; P.s += L * 0.12; } while (++n < 60);
    if (P.s >= P.len) { P.path.getTangentAt(1, v[1]); q.addScaledVector(v[1], L + P.s - P.len); if (S.pos.distanceTo(q) < L) P.s += S.speed * dt; }
    if (P.avoid) P.avoid(q);
    if (P.view) G.upAt(S.pos, P.view);
    steer(q, speed, dt, o); return P.s / P.len;
  }
  // Give the big rocks of the river room: push the aim sideways, away from any in the way.
  function dodge(q) {
    var m = sight('moon'), S = G.S, inv = tmpQ.copy(m.river.quaternion).invert(), p = v[2].copy(S.pos).sub(m.at).applyQuaternion(inv), d = v[3].copy(S.vel).normalize().applyQuaternion(inv), push = v[4].set(0, 0, 0), sp = Math.max(400, S.speed);
    m.river.updateMatrixWorld();
    for (var i = 0; i < m.riverRocks.length; i++) {
      var r = m.riverRocks[i], c = v[5].copy(r[0]).sub(p), a = c.dot(d); if (a < 0 || a > sp * 3.2) continue;
      c.addScaledVector(d, -a); var l = c.length() || 1, room = r[1] * 1.25 + 90; if (l < room) push.addScaledVector(c, -(room - l) / l * (1.6 - a / (sp * 3.2)));
    }
    push.applyQuaternion(m.river.quaternion); q.addScaledVector(push, 2.2);
  }

  // ---------------------------------------------------------------- the film crew
  var C = { p: null, l: null, q: null, n: 0, d: null, t0: 0 };
  function shotStart() { C.n++; C.fresh = true; }
  function lens(cam, f, near2) { var a = cam.aspect; if (a < 1) f = Math.min(88, f * (1 + (1 - a) * 0.75)); if (Math.abs(cam.fov - f) > 0.001) { cam.fov = f; } cam.updateProjectionMatrix(); }
  function hold(cam, pos, look, upv, f, roll) { cam.position.copy(pos); cam.up.copy(upv); cam.lookAt(look); if (roll) cam.rotateZ(roll); lens(cam, f); }
  // Behind the ship, loose on the rope.
  function chase(o) {
    var q = null; o = o || {};
    return function (cam, dt, t) {
      var S = G.S; if (C.fresh) { q = S.q.clone(); C.fresh = false; } q.slerp(S.q, 1 - Math.exp(-dt * (o.rope || 2.2)));
      var a = (o.az || 0) + (o.az1 || 0) * t, e = (o.el === undefined ? 0.16 : o.el) + (o.el1 || 0) * t, d = (o.d || 24) + (o.d1 || 0) * t + G.S.boost * 6;
      var p = v[6].set(Math.sin(a) * Math.cos(e) * d, Math.sin(e) * d, -Math.cos(a) * Math.cos(e) * d).applyQuaternion(q).add(S.pos), l = v[7].set(0, o.ly === undefined ? 1.5 : o.ly, o.lz === undefined ? 30 : o.lz).applyQuaternion(q).add(S.pos), u = v[8].copy(Y).applyQuaternion(q);
      hold(cam, p, l, u, (o.f || 58) + S.boost * 6, Math.sin(t * 0.4) * 0.012); shake(cam, (o.shake || 0.02) * Math.min(1, S.speed / 2500) + S.rattle * 0.1, t);
    };
  }
  function shake(cam, k, t) { if (k < 0.0005) return; cam.position.x += (Math.sin(t * 41) + Math.sin(t * 67.3)) * k; cam.position.y += (Math.sin(t * 47.7) + Math.sin(t * 59.1)) * k; cam.rotateZ(Math.sin(t * 37) * k * 0.02); }
  // The ship in the foreground with something vast beyond it: d metres back, off to one side.
  function against(target, o) {
    o = o || {}; var dir = null, u = null;
    return function (cam, dt, t) {
      var S = G.S, to = v[6].copy(typeof target === 'function' ? target() : target).sub(S.pos).normalize(); if (C.fresh || !dir) { dir = to.clone(); C.fresh = false; } dir.lerp(to, 1 - Math.exp(-dt * 1.2)).normalize();
      u = (P.view || P.up || Y); var s = v[7].crossVectors(dir, u).normalize(), w = v[8].crossVectors(s, dir), d = (o.d || 40) * Math.exp((o.grow || 0) * t), a = (o.side || 0) + (o.side1 || 0) * t, h = (o.h === undefined ? 0.2 : o.h) + (o.h1 || 0) * t;
      var p = v[9].copy(S.pos).addScaledVector(dir, -d).addScaledVector(s, a * d).addScaledVector(w, h * d), l = v[10].copy(p).addScaledVector(dir, 100).addScaledVector(s, -(o.ls || 0) * 100).addScaledVector(w, -(o.lh || 0) * 100);
      hold(cam, p, l, u, o.f || 50, o.tilt || 0);
    };
  }
  // Round the ship slowly.
  function orbit(o) { o = o || {}; return function (cam, dt, t) { C.fresh = false; var u = (P.view || P.up || Y), a = (o.az || 0) + (o.w === undefined ? 0.12 : o.w) * t, e = (o.el || 0.2) + (o.el1 || 0) * t, d = (o.d || 26) + (o.d1 || 0) * t; basis(u); var S = G.S, p = v[9].copy(S.pos).addScaledVector(v[11], Math.cos(a) * Math.cos(e) * d).addScaledVector(v[12], Math.sin(a) * Math.cos(e) * d).addScaledVector(u, Math.sin(e) * d); hold(cam, p, S.pos, u, o.f || 48); }; }
  function basis(u) { v[11].set(0.31, 0.2, 0.93); v[11].addScaledVector(u, -v[11].dot(u)).normalize(); v[12].crossVectors(u, v[11]); }
  // Among rocks: of a dozen places to leave the camera, the one with the most air round it.
  function open_(p, from, s, u, o) {
    var m = sight('moon'), best = -1e9, at = V(), pick = V(), c = V(), mid = V();
    for (var i = 0; i < 12; i++) {
      at.copy(p).addScaledVector(s, (i % 2 ? -1 : 1) * o.side * (1 + (i >> 2) * 0.5)).addScaledVector(u, (i & 2 ? -1 : 1) * o.h); mid.copy(at).lerp(from, 0.3); var sc = 1e9;
      for (var j = 0; j < m.riverRocks.length; j++) { var k = m.riverRocks[j]; c.copy(k[0]).applyMatrix4(m.river.matrixWorld); sc = Math.min(sc, (c.distanceTo(at) - k[1] * 2.6) , (c.distanceTo(mid) - k[1] * 2.4) * 1.3); }
      if (sc > best) { best = sc; pick.copy(at); }
    }
    p.copy(pick);
  }
  // A camera left floating in space: she comes, passes close, and goes.
  function passing(o) {
    o = o || {}; var p = null;
    return function (cam, dt, t) {
      var S = G.S; if (C.fresh || !p) { C.fresh = false; fwd.copy(S.vel).normalize(); var u = (P.view || P.up || Y), s = v[7].crossVectors(fwd, u).normalize(); p = S.pos.clone().addScaledVector(S.vel, o.lead || 2.2); if (o.rocks) open_(p, S.pos, s, u, o); else p.addScaledVector(s, o.side || 40).addScaledVector(u, o.h || 12); }
      hold(cam, p, S.pos, (P.view || P.up || Y), o.f || 46); var d = p.distanceTo(S.pos); shake(cam, 0.35 * Math.exp(-d / 160) * Math.min(1, S.speed / 1500), t);
    };
  }
  // From fixed points: a slow move between two places looking at a third.
  function between(a, b, look, o) { o = o || {}; return function (cam, dt, t) { C.fresh = false; var k = W.smooth(t / (o.secs || 20)); var p = v[9].copy(a).lerp(b, k), l = typeof look === 'function' ? look() : look; hold(cam, p, l, o.up || (P.view || P.up || Y), (o.f || 45) + (o.f1 || 0) * k, o.tilt || 0); }; }
  // Out of the nose, or over the pilot's shoulder.
  function nose(o) { o = o || {}; return function (cam, dt, t) { C.fresh = false; var S = G.S, p = v[9].set(o.x || 0, o.y === undefined ? 1.55 : o.y, o.z === undefined ? -1.2 : o.z).applyQuaternion(S.q).add(S.pos), l = v[10].set((o.lx || 0), (o.ly || 0) + (o.y === undefined ? 1.55 : o.y), 60).applyQuaternion(S.q).add(S.pos), u = v[8].copy(Y).applyQuaternion(S.q); hold(cam, p, l, u, o.f || 66); shake(cam, 0.006 * Math.min(1, S.speed / 2000), t); }; }

  // A chapter from a plan: where it starts, how it flies, and its list of shots [[seconds, shot], ...].
  function chapter(o) {
    var i = -1, t0 = 0, cut = null, secs = o.secs || o.shots.reduce(function (n, s) { return n + s[0]; }, 0), list = null;
    return {
      title: o.title, say: o.say, secs: secs, join: o.join,
      enter: function () { kit(); P.avoid = null; P.roll = 0; P.up = P.view = null; G.view(0); P.wob = 1; P.path = null; st.p = st.y = st.r = 0; o.set && o.set(); list = typeof o.shots === 'function' ? o.shots() : o.shots; i = -1; next(0); },
      step: function (dt, t) { return o.fly ? o.fly(dt, t) : false; },
      shot: function (cam, dt, t) { while (i < list.length - 1 && t - t0 >= list[i][0]) next(t); list[i][1](cam, dt, t - t0, t); },
      leave: function () { P.avoid = null; }
    };
    function next(t) { if (i >= 0) t0 += list[i][0]; else t0 = 0; i++; shotStart(); }
  }
  function begin(pos, look, upv, speed, sun) { P.up = upv; if (sun) G.sun(sun[0], sun[1], true); else G.time(0); G.put(pos, v[15].copy(look).sub(pos), upv, speed); }

  // ---------------------------------------------------------------- the places
  // Round the river of rubble.
  function riverPoint(a, r, h) { var m = sight('moon'); return V(Math.cos(a) * r * m.R, (h || 0) * m.R, Math.sin(a) * r * m.R).applyQuaternion(m.river.quaternion).add(m.at); }
  // The clearest straight way through the broken moon, close by its heart.
  var gapC = null;
  function gap() {
    if (gapC) return gapC; var m = sight('moon'), best = -1, a = V(), d = V(), c = V(), rnd = (function () { var s = 9; return function () { s = (s * 16807) % 2147483647; return s / 2147483647; }; })();
    for (var i = 0; i < 900; i++) {
      d.set(rnd() - 0.5, (rnd() - 0.5) * 0.5, rnd() - 0.5).normalize(); a.set(rnd() - 0.5, rnd() - 0.5, rnd() - 0.5); a.addScaledVector(d, -a.dot(d)).normalize().multiplyScalar(m.R * (0.5 + rnd() * 0.35)); var cl = 1e9;
      for (var j = 0; j < m.solids.length; j++) { c.copy(m.solids[j].c).sub(a); var k = c.dot(d); c.addScaledVector(d, -k); cl = Math.min(cl, c.length() - m.solids[j].r); }
      if (cl > best) { best = cl; gapC = { a: a.clone(), d: d.clone(), clear: cl }; }
    }
    return gapC;
  }

  var CH = {
    river: function () {
      return chapter({
        title: 'The river of rubble', secs: 46,
        set: function () { var pts = []; for (var i = 0; i < 15; i++) { var a = 0.4 + i * 0.24; pts.push(riverPoint(a, 2.38 + Math.sin(i * 1.3) * 0.16, 0.035 * Math.sin(i * 2.1))); } var n = V(0, 1, 0).applyQuaternion(sight('moon').river.quaternion); begin(pts[0], pts[1], n, 2300, [4, 60]); route(pts); P.avoid = dodge; },
        fly: function (dt, t) { P.roll = (t > 9.5 && t < 12.2) || (t > 33 && t < 35.6) ? 1 : 0; follow(t < 6 ? 2300 : 2700, dt, { boost: t > 20 && t < 28 }); },
        shots: function () { return [[8, chase({ d: 30, el: 0.14, f: 62 })], [6, orbit({ d: 34, az: 2.5, w: 0.2, el: 0.12, f: 60 })], [9, chase({ d: 20, el: 0.05, az: 0.35, az1: -0.05, f: 70 })], [7, against(sight('moon').at, { d: 60, side: 0.5, h: 0.15, f: 52 })], [5, passing({ lead: 1.3, side: -26, h: -8, rocks: true })], [11, chase({ d: 26, el: 0.22, el1: -0.02, f: 64 })]]; }
      });
    },
    heart: function () {
      return chapter({
        title: 'Through the broken moon', secs: 40,
        set: function () { var g = gap(), m = sight('moon'), a = m.at.clone().add(g.a); var p0 = a.clone().addScaledVector(g.d, -m.R * 4.2), n = V(0, 1, 0).addScaledVector(g.d, -g.d.y).normalize(); begin(p0, a, n, 1900, [18, 210]); route([p0, a.clone().addScaledVector(g.d, -m.R * 2), a, a.clone().addScaledVector(g.d, m.R * 2), a.clone().addScaledVector(g.d, m.R * 5).addScaledVector(n, m.R)]); },
        fly: function (dt, t) { follow(t < 14 ? 2300 : t < 27 ? 1700 : 3400, dt, { boost: t > 28 }); },
        shots: function () { var m = sight('moon'); return [[9, against(m.at, { d: 70, side: 0.25, h: 0.22, f: 46, grow: -0.05 })], [8, chase({ d: 26, el: 0.1, f: 66 })], [8, chase({ d: 34, el: 0.3, az: 0.9, az1: 0.09, f: 60, lz: 0 })], [5, nose({ f: 70, y: 2.15, z: -3.2, ly: -4 })], [10, against(m.at, { d: -46, side: 0.3, h: 0.2, f: 58 })]]; }
      });
    },
    canyonRun: function () {
      return chapter({
        title: 'The torn canyon', secs: 42,
        set: function () { var pts = []; for (var i = 0; i <= 12; i++) { var z = -10 + i * 1.65; pts.push(near('canyon', (Math.sin(z * 0.42) * 1.25 + Math.sin(z * 0.97 + 1) * 0.35) * 10, -6 + Math.sin(i * 1.2) * 4, z * 10)); } var n = V(0, 1, 0).applyQuaternion(sight('canyon').q); begin(pts[0], pts[1], n, 3000, [30, 120]); route(pts); },
        fly: function (dt, t) { P.roll = t > 21 && t < 23.7 ? -1 : 0; follow(4300, dt, { boost: true }); },
        shots: function () { return [[10, chase({ d: 34, el: 0.12, f: 64 })], [6, passing({ lead: 1.7, side: 60, h: 10, f: 52 })], [12, chase({ d: 22, el: 0.05, az: -0.4, az1: 0.05, f: 72 })], [14, chase({ d: 44, el: 0.3, el1: -0.015, f: 58 })]]; }
      });
    },
    wellSkim: function () {
      return chapter({
        title: 'Over the Well', secs: 40,
        set: function () { var w = sight('well'), n = V(0, 1, 0).applyQuaternion(w.tilt), pts = []; for (var i = 0; i < 9; i++) { var a = -0.5 + i * 0.34, r = 72 - i * 2.2 - (i > 5 ? (i - 5) * -9 : 0); pts.push(V(Math.cos(a) * r * K, (17 - i * 0.6) * K, Math.sin(a) * r * K).applyQuaternion(w.tilt).add(w.at)); } begin(pts[0], pts[1], n, 3600, [35, 40]); route(pts); },
        fly: function (dt, t) { follow(4300, dt, { boost: true }); },
        shots: function () { var w = sight('well'); return [[12, against(w.at, { d: 46, side: 0.3, h: 0.24, f: 62 })], [8, chase({ d: 28, el: 0.16, az: 0.5, f: 66 })], [20, against(w.at, { d: 60, side: -0.4, side1: 0.03, h: 0.4, h1: -0.008, f: 74 })]]; }
      });
    },
    eyeStare: function () {
      return chapter({
        title: 'The Eye', secs: 34,
        set: function () { var e = sight('eye'), p = near('eye', -20, 14, 190); begin(p, e.at, V(0, 1, 0), 2500, [20, 300]); e.turn(p); route([p, near('eye', -8, 5, 120), near('eye', 6, 2, 60), near('eye', 20, 30, 6)]); },
        fly: function (dt, t) { follow(4200, dt, { boost: true }); },
        shots: function () { var e = sight('eye'); return [[14, against(e.at, { d: 60, side: 0.0, h: 0.16, f: 50, grow: 0.02 })], [20, chase({ d: 30, el: 0.12, f: 60, d1: 1.5 })]]; }
      });
    },

    // ------------------------------------------------------------ the climb
    lift: function () {
      return chapter({
        title: 'Lift-off at sunset', secs: 74,
        set: function () { G.time(0); G.toPad(); G.sights.trailReset(G.S.pos); P.view = G.upAt(G.S.pos, V(0, 1, 0)); var w = G.toWorld, h = G.PAD; route([w(h.x + 20, 34, h.z + 90), w(h.x + 40, 26, h.z + 420), w(60, 14, 1700), w(-500, 11, 2900), w(-1500, 16, 4100), w(-2600, 90, 5300), w(-3300, 260, 6300), w(-3500, 500, 7200)]); },
        fly: function (dt, t) { var S = G.S; if (S.state !== 'flying') { W.press(B.RT, t > 12 ? 1 : 0); return; } follow(t < 40 ? 175 : 215, dt, { ahead: 120, look: 1.5 }); },
        shots: function () {
          var S = G.S, w = G.toWorld, h = G.PAD, hand = G.sights.by.hand.at;
          return [
            [11, between(w(h.x + 34, h.h + 4, h.z - 40), w(h.x + 12, h.h + 7, h.z - 52), function () { return v[13].copy(S.pos).addScaledVector(Y, 9).lerp(hand, 0.0006); }, { secs: 13, f: 50 })],
            [10, function (cam, dt, t) { hold(cam, w(h.x - 26, h.h + 3 + t * 0.4, h.z - 10, v[9]), v[10].copy(S.pos).addScaledVector(Y, 1.5), P.view, 46); shake(cam, 0.05 * (S.state === 'lifting' ? 1 : 0.1), t); }],
            [14, chase({ d: 26, el: 0.12, f: 60, rope: 1.6 })],
            [7, passing({ lead: 2.2, side: 20, h: -4, f: 44 })],
            [14, against(hand, { d: 34, side: 0.35, h: 0.08, f: 46, lh: 0.02 })],
            [18, chase({ d: 30, el: 0.05, el1: 0.012, az: 0.5, az1: -0.045, f: 62 })]
          ];
        }
      });
    },
    hand: function () {
      return chapter({
        title: 'The Reaching Hand', secs: 80,
        set: function () { var pts = [[-0.6, -1.1, -4.2], [0.1, -0.5, -2.9], [0.75, 0.45, -1.7], [0.78, 1.32, -0.2], [0.55, 1.75, 1.2], [-0.9, 2.1, 1.9], [-2.1, 2.35, 0.3], [-1.3, 2.7, -1.7], [0.6, 3.1, -1.7], [1.8, 3.9, 0.3], [1.4, 5.2, 2.4]].map(function (a) { return handP(a[0], a[1], a[2]); }); begin(pts[0], pts[1], G.upAt(pts[0], V(0, 0, 0)), 300, null); P.view = P.up.clone(); P.up = null; route(pts); },
        fly: function (dt, t) { follow(t < 24 ? 330 : 390, dt, { boost: t > 30, ahead: 220, look: 1.3 }); },
        shots: function () { var H = G.sights.by.hand; return [
          [13, against(handP(0.2, 1.2, 0), { d: 60, side: 0.25, h: 0.0, f: 50 })],
          [13, chase({ d: 24, el: 0.02, f: 66 })],
          [9, between(handP(1.5, 1.9, 0.9), handP(1.35, 2.1, 1.2), function () { return G.S.pos; }, { secs: 9, f: 52 })],
          [17, chase({ d: 30, el: 0.2, az: -0.6, az1: 0.05, f: 60 })],
          [14, between(handP(-5.4, 3.4, -5.2), handP(-4.8, 3.9, -5.8), handP(0.0, 1.15, 0), { secs: 15, f: 38 })],
          [14, against(handP(0.1, 1.6, 0), { d: 40, side: -0.4, side1: 0.03, h: 0.5, f: 58 })]]; }
      });
    },
    veil: function () {
      return chapter({
        title: 'Through the Veil', secs: 86,
        set: function () { var w = G.toWorld, pts = [w(-2600, 5600, 11400), w(-1200, 7200, 9000), w(900, 9300, 6000), w(2600, 12500, 2500), w(2900, 17500, -900), w(2000, 27000, -3200), w(600, 48000, -3000), w(300, 90000, 0), w(300, 170000, 2000)]; begin(pts[0], pts[1], G.upAt(pts[0], V(0, 0, 0)), 380, null); P.view = P.up.clone(); P.up = null; route(pts); },
        fly: function (dt, t) { follow(t < 30 ? 420 : 4300, dt, { boost: true, ahead: 300, look: 1.2 }); if (t > 45) { P.up = P.up || P.view.clone(); } },
        shots: function () { var pc = G.C; return [
          [12, chase({ d: 30, el: 0.0, f: 64 })],
          [10, orbit({ d: 40, az: 2.2, w: 0.07, el: -0.05, f: 56 })],
          [13, chase({ d: 24, el: 0.1, az: 0.9, az1: -0.07, f: 70, lz: 4 })],
          [9, passing({ lead: 1.6, side: 36, h: 12, f: 60 })],
          [16, against(pc, { d: 46, side: 0.28, h: 0.2, f: 62, grow: 0.01 })],
          [12, chase({ d: 30, el: 0.16, f: 60 })],
          [14, against(pc, { d: 60, side: -0.3, h: 0.24, side1: 0.01, f: 58 })]]; }
      });
    },
    // -------------------------------------------------------- the long sights
    leviathan: function () {
      return chapter({
        title: 'The Leviathan', say: 'Something swims here', secs: 92,
        set: function () { var L = sight('leviathan'); L.update(G.t); var p = lev(-13, 7, -20); begin(p, lev(-9, 4, 40), L.up.clone(), 1500, [12, 330]); },
        fly: function (dt, t) { var k = W.smooth(t / 80), L = sight('leviathan'); P.up.copy(L.up); beside(lev(-13 + 23 * W.smooth((t - 44) / 26), 7 + 6 * Math.sin(k * 3.1) - 19 * W.smooth((t - 36) / 14) + 18 * W.smooth((t - 66) / 16), -20 + 52 * k), dt); },
        shots: function () { var L = sight('leviathan'); return [
          [17, against(function () { return L.head; }, { d: 80, side: 0.35, h: 0.18, f: 52 })],
          [16, free(function (t) { v[9].copy(lev(-58 + t * 0.6, 16, 34)); v[10].copy(lev(0, 1, 2)); return L.up; }, 46)],
          [23, against(function () { return lev(0, 0, 14); }, { d: 58, side: -0.42, h: 0.12, f: 60 })],
          [8, free(function (t) { v[9].copy(G.S.pos).addScaledVector(L.up, -70).addScaledVector(L.fwd, -50); v[10].copy(G.S.pos).addScaledVector(L.up, 60).addScaledVector(L.fwd, 10); return L.fwd; }, 74)],
          [14, free(function (t) { v[9].copy(lev(-15 + t * 0.25, 4.5, 40)); v[10].copy(lev(-1, -0.5, 21)); return L.up; }, 46)],
          [14, free(function (t) { v[9].copy(lev(30, 26 + t * 0.5, -66)); v[10].copy(lev(0, 0, 6)); return L.up; }, 50)]]; }
      });
    },
    cathedral: function () {
      return chapter({
        title: 'The drowned cathedral', say: 'The drowned cathedral', secs: 108,
        set: function () { var pts = [[6.5, 2.0, 8.5], [3.6, 1.0, 5.0], [2.7, 0.7, 1.2], [2.6, 0.75, -1.6], [0.4, 1.25, -3.1], [-2.6, 1.1, -1.6], [-3.6, 1.0, 1.6], [-2.9, 0.7, 4.6], [-1.2, 0.35, 5.5], [-0.15, 0.16, 4.7], [0, 0.11, 3.9], [0, 0.105, 2.9], [0, 0.1, 1.9], [0, 0.11, 1.28], [0, 0.17, 0.85], [0, 0.27, 0.3], [0, 0.38, -0.12], [0.01, 0.62, -0.36], [0.06, 1.1, -0.5], [0.35, 1.9, -0.6], [1.6, 3.0, -0.8], [4, 4.6, 0]].map(function (a) { return near('cathedral', a[0], a[1], a[2]); }); begin(pts[0], pts[1], V(0, 1, 0), 600, [17, 152]); route(pts); cathU = [0.60, 0.66]; },
        fly: function (dt, t) { var l = v[12].copy(G.S.pos).sub(sight('cathedral').at), sp = P.s / P.len < 0.48 ? 640 : l.y > 900 ? 420 : l.z > 2300 ? 340 : l.z > 1500 ? 210 : 112; follow(sp, dt, { ahead: 110, look: 1.0, gain: 3 }); return P.s >= P.len * 0.995; },
        shots: function () { var N = function (x, y, z) { return near('cathedral', x, y, z); }; return [
          [12, against(N(0, 0.5, 0), { d: 70, side: 0.3, h: 0.16, f: 46, grow: 0.01 })],
          [12, between(N(1.9, 0.06, 3.0), N(1.5, 0.12, 2.7), N(-0.25, 0.75, 1.0), { secs: 14, f: 50 })],
          [11, against(N(0, 0.45, 0.2), { d: 44, side: -0.35, h: 0.2, f: 60 })],
          [11, between(N(-2.6, 2.2, -2.6), N(-3.0, 1.9, -1.8), N(0, 0.35, 0.2), { secs: 13, f: 48 })],
          [99, nave()]]; }
      });
    },
    sleeper: function () {
      return chapter({
        title: 'The Sleeper', say: 'Still asleep', secs: 96,
        set: function () { var pts = [[-1.0, -0.6, 4.6], [-0.3, -0.3, 3.0], [0.2, 0.0, 1.9], [0.62, 0.3, 1.62], [0.95, 0.72, 1.12], [0.92, 1.05, 0.86], [0.5, 1.5, 0.72], [-0.3, 1.75, 0.5], [-1.4, 1.5, 0.3], [-2.2, 0.4, -0.4], [-1.9, -1.2, -1.6], [0, -2.2, -2.2], [2.6, -1.4, -1.4]].map(slp); begin(pts[0], pts[1], V(0, 1, 0).applyQuaternion(sight('sleeper').q), 1000, slpSun(0.55, 0.35, 0.75)); route(pts); },
        fly: function (dt, t) { follow(t < 18 ? 1250 : t < 52 ? 480 : 1100, dt, { ahead: 300 }); },
        shots: function () { return [
          [16, against(slp([0, 0.1, 0]), { d: 70, side: 0.32, h: 0.2, f: 50 })],
          [12, chase({ d: 34, el: 0.12, f: 62 })],
          [16, between(slp([1.3, 1.3, 1.85]), slp([1.62, 1.1, 1.5]), slp([0.88, 0.9, 0.1]), { secs: 17, f: 38 })],
          [14, against(slp([0.87, 0.9, 0.3]), { d: 48, side: -0.4, h: 0.15, f: 60 })],
          [14, chase({ d: 40, el: 0.3, az: 0.8, az1: 0.03, f: 64 })],
          [24, between(slp([2.9, 2.6, 3.6]), slp([3.9, 1.5, 3.4]), slp([0.2, 0.35, 0]), { secs: 26, f: 40 })]]; }
      });
    },
    comet: function () {
      return chapter({
        title: 'The Long Comet', secs: 82,
        set: function () { var c = sight('comet'), pts = [], q = V(); for (var i = 0; i < 15; i++) { var u = 0.96 - i * 0.066, p = c.tailAt(u, V()), r = c.tailR(u); p.x += Math.sin(i * 1.7) * r * 0.22; p.y += Math.cos(i * 1.3) * r * 0.2; pts.push(p); } pts.push(V(-5200, 1200, -3500), V(-14000, 5000, -26000), V(-22000, 12000, -60000)); pts = pts.map(function (p) { return p.applyQuaternion(c.q).add(c.at); }); begin(pts[0], pts[1], V(0, 1, 0), 3000, [25, 60]); route(pts); },
        fly: function (dt, t) { follow(t < 58 ? 2900 : 1700, dt, { boost: t > 6 && t < 30, ahead: 700 }); },
        shots: function () { var c = sight('comet'), L = function (x, y, z) { return V(x, y, z).multiplyScalar(K).applyQuaternion(c.q).add(c.at); }; return [
          [14, between(L(-60, 46, 40), L(-52, 40, 30), L(44, 6, 30), { secs: 15, f: 58 })],
          [15, chase({ d: 30, el: 0.12, f: 66 })],
          [8, passing({ lead: 1.8, side: 40, h: 14, f: 56 })],
          [15, chase({ d: 24, el: 0.02, az: -0.5, az1: 0.04, f: 74 })],
          [14, against(c.at, { d: 60, side: 0.3, h: 0.18, f: 52 })],
          [16, against(c.at, { d: 44, side: -0.35, side1: 0.02, h: 0.2, f: 60 })]]; }
      });
    },
    well: function () {
      return chapter({
        title: 'The Well', say: 'The Well', secs: 96,
        set: function () { var w = sight('well'), pts = []; for (var i = 0; i < 14; i++) { var k = i / 13, a = -1.5 + k * 4.1, r = 128 - 70 * Math.sin(Math.min(1, k * 1.5) * 1.57) + Math.max(0, k - 0.72) * 90, y = 40 * Math.pow(1 - k, 2) + 9 + Math.max(0, k - 0.6) * 90; pts.push(V(Math.cos(a) * r * K, y * K, Math.sin(a) * r * K).applyQuaternion(w.tilt).add(w.at)); } begin(pts[0], pts[1], V(0, 1, 0).applyQuaternion(w.tilt), 3200, [35, 40]); route(pts); },
        fly: function (dt, t) { follow(4400, dt, { boost: true, ahead: 900 }); },
        shots: function () { var w = sight('well'); return [
          [22, against(w.at, { d: 90, side: 0.22, h: 0.16, f: 40 })],
          [14, chase({ d: 34, el: 0.14, az: 0.45, az1: -0.01, f: 64 })],
          [20, against(w.at, { d: 60, side: -0.4, side1: 0.02, h: 0.3, h1: -0.006, f: 66 })],
          [8, against(w.at, { d: 34, side: 0.55, h: -0.1, f: 86, tilt: 0.16 })],
          [14, against(w.at, { d: 52, side: 0.1, h: 0.5, f: 80 })],
          [18, against(w.at, { d: 120, side: -0.2, h: 0.35, f: 50, grow: 0.02 })]]; }
      });
    },
    canyon: function () {
      return chapter({
        title: 'The torn canyon', secs: 92,
        set: function () { var pts = [near('canyon', -30, 46, -190), near('canyon', -12, 18, -145)]; for (var i = 0; i <= 14; i++) { var z = -10.6 + i * 1.55; pts.push(near('canyon', (Math.sin(z * 0.42) * 1.25 + Math.sin(z * 0.97 + 1) * 0.35) * 10, -5 + Math.sin(i * 0.9) * 5, z * 10)); } pts.push(near('canyon', 20, 30, 160)); begin(pts[0], pts[1], V(0, 1, 0).applyQuaternion(sight('canyon').q), 3000, [30, 120]); route(pts); },
        fly: function (dt, t) { follow(3700, dt, { boost: true, ahead: 900 }); },
        shots: function () { return [
          [15, against(near('canyon', 0, 0, -30), { d: 80, side: 0.3, h: 0.2, f: 52 })],
          [18, chase({ d: 34, el: 0.14, f: 62 })],
          [8, passing({ lead: 1.6, side: 60, h: 14, f: 54 })],
          [17, chase({ d: 26, el: 0.04, az: 0.55, az1: -0.05, f: 72 })],
          [16, free(function (t) { var S = G.S; v[9].copy(S.vel).normalize(); v[13].crossVectors(v[9], P.up).normalize(); v[10].copy(S.pos).addScaledVector(v[9], 60); v[9].multiplyScalar(-240 - t * 4).add(S.pos).addScaledVector(P.up, 90).addScaledVector(v[13], 60); return P.up; }, 44)],
          [18, chase({ d: 40, el: 0.34, el1: -0.014, f: 60 })]]; }
      });
    },
    gate: function () {
      return chapter({
        title: 'The Orrery Gate', secs: 52,
        set: function () { var g = sight('gate'), pts = [near('gate', 16, 10, -46), near('gate', 6, 4, -26), near('gate', 0.6, 0.4, -12), near('gate', 0, 0, -3), near('gate', 0, 0, 6), near('gate', 0.3, 0.2, 20), near('gate', -0.3, -0.2, 38), near('gate', 0.2, 0, 56), near('gate', 0, 0, 72), near('gate', 0, 0, 100)]; begin(pts[0], pts[1], V(0, 1, 0), 1900, [22, 250]); route(pts); sight('eye').turn(near('gate', 0, 0, 80)); },
        fly: function (dt, t) { var k = P.s / P.len; P.roll = t > 31 && t < 33.7 ? 1 : 0; follow(k < 0.3 ? 1900 : 2700, dt, { ahead: 500, look: 1.1, boost: k > 0.32 }); return local('gate', G.S.pos).z > 69.6 * K; },
        shots: function () { return [
          [13, against(sight('gate').at, { d: 70, side: 0.3, h: 0.16, f: 48 })],
          [9, between(near('gate', -7, 3.4, -9), near('gate', -5.6, 2.6, -8), near('gate', 0, 0, 0), { secs: 10, f: 56 })],
          [60, tunnelCam()]]; }
      });
    },
    eye: function () {
      return chapter({
        title: 'The Eye', secs: 62, join: W.styleId !== 'drift',
        set: function () { P.wob = 1; var e = sight('eye'), S = G.S, l = local('gate', S.pos); P.up = V(0, 1, 0); if (Math.hypot(l.x, l.y) > 4000 || Math.abs(l.z - 70 * K) > 4000) { begin(near('gate', 0, 0, 69.8), near('gate', 0, 0, 90), V(0, 1, 0), 3200, [22, 250]); e.turn(G.S.pos); } G.sun(22, 250); route([S.pos.clone(), near('gate', 0, 0, 90), near('gate', 3, 2, 120), near('gate', 10, 8, 160), near('gate', 26, 24, 190), near('gate', 60, 60, 215)]); },
        fly: function (dt, t) { follow(t < 26 ? 2900 : 2300, dt, { ahead: 800 }); },
        shots: function () { var e = sight('eye'); return [
          [9, chase({ d: 30, el: 0.12, f: 64 })],
          [18, against(e.at, { d: 90, side: 0.0, h: 0.14, f: 52, grow: -0.01 })],
          [12, against(sight('gate').exitAt, { d: 44, side: 0.35, h: 0.2, f: 54 })],
          [23, against(e.at, { d: 60, side: -0.28, side1: 0.01, h: 0.2, f: 62 })]]; }
      });
    },
    home: function () {
      return chapter({
        title: 'Home by the dark side', say: 'Home, by the dark side', secs: 100,
        set: function () { var ax = V(0.18, 0.52, -0.84).normalize(), e = V(0.94, -0.05, 0.17); e.addScaledVector(ax, -e.dot(ax)).normalize(); var at = function (deg, alt) { var a = deg / 57.296; return V(0, 0, 0).addScaledVector(ax, Math.cos(a)).addScaledVector(e, Math.sin(a)).multiplyScalar(G.R + alt).add(G.C); }; var pts = [at(-128, 62000), at(-95, 44000), at(-66, 27000), at(-42, 16500), at(-26, 11500), at(-10, 10000), at(6, 9600), at(20, 10500), at(34, 12500), at(50, 15000), at(75, 17000)]; begin(pts[0], pts[1], G.upAt(pts[0], V(0, 0, 0)), 2800, [-24, 112]); P.view = P.up.clone(); P.up = P.view; route(pts); },
        fly: function (dt, t) { P.up = P.view; follow(t < 26 ? 3100 : t < 70 ? 900 : 700, dt, { ahead: 500 }); },
        shots: function () { var pc = G.C; return [
          [18, against(pc, { d: 70, side: 0.3, h: 0.5, lh: -0.1, f: 58 })],
          [16, chase({ d: 34, el: 0.2, f: 62 })],
          [16, against(function () { return v[13].copy(G.S.pos).addScaledVector(G.sunDir, 1e5); }, { d: 46, side: 0.3, h: 0.05, f: 52 })],
          [20, chase({ d: 30, el: 0.3, az: -0.6, az1: 0.03, f: 68 })],
          [30, against(function () { return v[13].copy(G.S.pos).addScaledVector(G.sunDir, 1e5); }, { d: 40, side: -0.2, h: 0.03, f: 46, grow: 0.045 })]]; }
      });
    },

    // ------------------------------------------------- drift: slow and huge
    driftRim: function () {
      return chapter({
        title: 'First light', secs: 46,
        // The planet is small, so from up here its edge lies far below level: the sun climbs from under it.
        set: function () { rimN = V(0.5, 0.75, 0.45).normalize(); rimT = V(0.7, -0.1, -0.6); rimT.addScaledVector(rimN, -rimT.dot(rimN)).normalize(); var p = rimN.clone().multiplyScalar(G.R + 15000).add(G.C), d = rimT.clone().addScaledVector(rimN, -0.35); begin(p, p.clone().add(d), rimN.clone(), 90, sunOf(rimN, rimT, 57)); },
        fly: function (dt, t) { var s = sunOf(rimN, rimT, 57 - 13 * W.smooth(t / 46)); G.sun(s[0], s[1], true); W.press(B.RT, 0); axis(0, 0.05 * Math.sin(t * 0.2)); },
        shots: function () { return [[46, against(function () { return v[13].copy(G.S.pos).addScaledVector(G.sunDir, 1e5); }, { d: 44, side: 0.22, h: 0.1, f: 56, lh: -0.06, grow: 0.02 })]]; }
      });
    },
    driftSleeper: function () {
      return chapter({
        title: 'The Sleeper', secs: 48,
        set: function () { begin(slp([-0.4, 1.7, 2.6]), slp([1.4, 1.4, 1.6]), V(0, 1, 0).applyQuaternion(sight('sleeper').q), 170, slpSun(-0.2, 0.9, 0.5)); },
        fly: function (dt, t) { steer(slp([4, 1.2, 1.2]), 190, dt, { gain: 1.2 }); },
        shots: function () { return [[24, between(slp([1.25, 1.4, 1.95]), slp([1.55, 1.15, 1.6]), slp([0.84, 0.9, 0.1]), { secs: 25, f: 36 })], [24, between(slp([5.4, -0.6, 4.2]), slp([5.0, 0.4, 4.6]), slp([0.1, 0.1, 0]), { secs: 26, f: 32 })]]; }
      });
    },
    driftLeviathan: function () {
      return chapter({
        title: 'Under the Leviathan', secs: 56,
        set: function () { var L = sight('leviathan'); L.update(G.t); begin(lev(3, -13, 48), lev(3, -13, 80), L.up.clone(), 90, [6, 20]); },
        fly: function (dt, t) { P.wob = 0.3; W.press(B.RT, 0); if (t > 30) steer(lev(0, 0, 0), 120, dt, { gain: 0.6 }); },
        shots: function () { var p0 = null; return [[34, free(function (t) { var S = G.S, L = sight('leviathan'); if (!p0) p0 = L.up.clone(); v[9].copy(S.pos).addScaledVector(p0, -27 - t * 0.7).addScaledVector(L.fwd, 20).addScaledVector(L.side, 15 + t * 0.3); v[10].copy(S.pos).addScaledVector(p0, 34).addScaledVector(L.fwd, -2 - t * 0.5).addScaledVector(L.side, -5); return L.fwd; }, 76)], [22, free(function (t) { var L = sight('leviathan'); v[9].copy(lev(-52 + t * 0.4, -20, 60)); v[10].copy(lev(0, 0, 4)); return L.up; }, 42)]]; }
      });
    },
    driftLake: function () {
      return chapter({
        title: 'The lake', secs: 52,
        set: function () { begin(near('cathedral', -2.9, 0.12, 2.9), near('cathedral', 2, 0.12, 2.0), V(0, 1, 0), 60, [4, 195]); route([near('cathedral', -2.9, 0.12, 2.9), near('cathedral', -1.2, 0.1, 2.5), near('cathedral', 0.8, 0.11, 2.3), near('cathedral', 3.4, 0.3, 1.8)]); },
        fly: function (dt, t) { P.wob = 0.5; follow(72, dt, { ahead: 160, gain: 1.4 }); },
        shots: function () { return [[27, between(near('cathedral', -2.6, 0.035, 4.6), near('cathedral', -1.4, 0.05, 4.4), near('cathedral', -0.2, 0.62, 0.8), { secs: 28, f: 40 })], [25, between(near('cathedral', 9.5, 5.2, 8.5), near('cathedral', 8.0, 6.4, 9.5), near('cathedral', 0, -0.4, 0), { secs: 27, f: 40 })]]; }
      });
    },
    driftWell: function () {
      return chapter({
        title: 'The Well', secs: 50,
        set: function () { var w = sight('well'), a = V(95 * K, 7 * K, 40 * K).applyQuaternion(w.tilt).add(w.at), b2 = V(60 * K, 7 * K, 95 * K).applyQuaternion(w.tilt).add(w.at); begin(a, b2, V(0, 1, 0).applyQuaternion(w.tilt), 600, [35, 40]); this.to = b2; route([a, b2, V(0, 20 * K, 130 * K).applyQuaternion(w.tilt).add(w.at)]); },
        fly: function (dt, t) { P.wob = 0.4; follow(700, dt, { gain: 1.2 }); },
        shots: function () { var w = sight('well'); return [[50, against(w.at, { d: 60, side: 0.25, side1: -0.006, h: 0.16, f: 50, grow: 0.035 })]]; }
      });
    },

    // ------------------------------------------- from the pilot's own seat
    seatVeil: function () {
      return chapter({
        title: 'From the seat', secs: 38,
        set: function () { G.view(1); var w = G.toWorld, pts = [w(-1200, 7000, 9000), w(900, 8800, 6000), w(2600, 10800, 2500), w(3600, 13500, -2500), w(2600, 19000, -8000), w(0, 34000, -14000)]; begin(pts[0], pts[1], G.upAt(pts[0], V(0, 0, 0)), 420, null); G.view(1); P.view = P.up.clone(); P.up = null; route(pts); },
        fly: function (dt, t) { follow(t < 26 ? 520 : 1500, dt, { boost: true, ahead: 300 }); },
        shots: function () { return [[38, seat()]]; }
      });
    },
    seatRiver: function () { var c = CH.river(); var en = c.enter; c.secs = 38; c.enter = function () { en(); G.view(1); }; c.shot = seat(); return c; },
    seatNave: function () {
      return chapter({
        title: 'Up the nave', secs: 44,
        set: function () { var pts = [[-1.4, 0.5, 5.2], [-0.4, 0.2, 4.2], [0, 0.11, 3.0], [0, 0.1, 1.9], [0, 0.11, 1.28], [0, 0.17, 0.85], [0, 0.27, 0.3], [0, 0.38, -0.12], [0.01, 0.62, -0.36], [0.06, 1.1, -0.5], [0.3, 2.4, -0.6], [0.6, 5, -0.6]].map(function (a) { return near('cathedral', a[0], a[1], a[2]); }); begin(pts[0], pts[1], V(0, 1, 0), 260, [9, 300]); G.view(1); route(pts); },
        fly: function (dt, t) { var k = P.s / P.len; follow(k < 0.32 ? 210 : k < 0.62 ? 112 : 190, dt, { ahead: 110, look: 1, gain: 3 }); return v[12].copy(G.S.pos).sub(sight('cathedral').at).y > 1250; },
        shots: function () { return [[44, seat()]]; }
      });
    },
    seatTunnel: function () {
      return chapter({
        title: 'The gate, and through', secs: 48,
        set: function () { var pts = [near('gate', 5, 3, -20), near('gate', 1, 0.6, -10), near('gate', 0, 0, -2), near('gate', 0, 0, 10), near('gate', 0.3, 0.2, 26), near('gate', -0.3, -0.2, 46), near('gate', 0, 0, 72), near('gate', 4, 3, 120), near('gate', 10, 8, 170)]; begin(pts[0], pts[1], V(0, 1, 0), 1500, [22, 250]); G.view(1); route(pts); sight('eye').turn(near('gate', 0, 0, 80)); },
        fly: function (dt, t) { P.roll = t > 20 && t < 22.7 ? -1 : 0; follow(t < 9 ? 1500 : 3000, dt, { ahead: 500, boost: t > 9 }); },
        shots: function () { return [[48, seat()]]; }
      });
    }
  };

  // ------------------------------------------------------- helpers for them
  var cathU, tl = null, rimN, rimT;
  function sunOf(n, t, dip) { var a = dip / 57.296, d = V(0, 0, 0).addScaledVector(t, Math.cos(a)).addScaledVector(n, -Math.sin(a)); return [Math.asin(d.y) * 57.296, Math.atan2(d.x, -d.z) * 57.296]; }
  function handP(x, y, z) { var h = G.sights.by.hand; return V(x, y, z).multiplyScalar(h.S).applyQuaternion(h.q).add(h.at); }
  function slp(a) { var s = sight('sleeper'); return V(a[0], a[1], a[2]).multiplyScalar(s.S).applyQuaternion(s.q).add(s.at); }
  // A sun direction given in the Sleeper's own frame, as [elevation, azimuth].
  function slpSun(x, y, z) { var d = V(x, y, z).applyQuaternion(sight('sleeper').q).normalize(); return [Math.asin(d.y) * 57.296, Math.atan2(d.x, -d.z) * 57.296]; }
  // A place beside the leviathan, in km: across, above, ahead.
  function lev(x, y, z) { var L = sight('leviathan'); return V(0, 0, 0).copy(L.mid).addScaledVector(L.side, x * K).addScaledVector(L.up, y * K).addScaledVector(L.fwd, z * K); }
  // Keep company with something moving: fly at its pace, easing on to a place beside it.
  function beside(p, dt) { var L = sight('leviathan'), S = G.S, e = v[1].copy(p).sub(S.pos), al = e.dot(L.fwd); v[2].copy(p).addScaledVector(L.fwd, 9000 - Math.min(0, al) * 0.2); steer(v[2], W.clamp(820 + al * 0.12, 250, 2600), dt, { bank: 0.8 }); }
  function local(k, p) { var s = sight(k); return v[14].copy(p).sub(s.at).applyQuaternion(tmpQ.copy(s.q).invert()); }
  function free(fn, f) { return function (cam, dt, t) { var u = fn(t); hold(cam, v[9], v[10], u, f); }; }
  // Through the nave: close behind, then from inside looking back at the rose, then up and out.
  function nave() { var ch = chase({ d: 21, el: 0.1, f: 70, rope: 3, lz: 18 }), n = -1, a = null; return function (cam, dt, t) {
    var z = near('cathedral', 0, 0, 0), S = G.S, l = v[13].copy(S.pos).sub(z), part = l.z > 1350 || l.y > 1000 ? 0 : l.z > 420 ? 1 : l.z > 40 ? 2 : 1; if (part !== n) { n = part; C.fresh = true; }
    if (part === 2) { a = near('cathedral', 0.09, 0.2, -0.12); hold(cam, a, S.pos, Y, 60); } else if (part === 0 && l.y > 1000) { a = near('cathedral', -1.5, 1.9, 1.6); hold(cam, a, v[10].copy(S.pos).lerp(near('cathedral', 0, 0.55, 0), 0.72), Y, 62); } else ch(cam, dt, t); }; }
  function tunnelCam() { var ch = chase({ d: 24, el: 0.08, f: 74, rope: 3 }), bk = against(function () { return near('gate', 0, 0, 90); }, { d: 60, side: 0.12, h: 0.1, f: 62 }), sd = orbit({ d: 34, az: 0.4, w: 0.22, el: 0.15, f: 70 }); return function (cam, dt, t) { if (t < 13) ch(cam, dt, t); else if (t < 21) { if (!tl) { tl = 1; C.fresh = true; } sd(cam, dt, t); } else { if (tl) { tl = null; C.fresh = true; } bk(cam, dt, t - 21); } }; }
  // The pilot's eyes: they lean into turns and glance about.
  function seat() { var yaw = 0, pit = 0; return function (cam, dt, t) { var S = G.S; G.view(1); yaw = W.ease(yaw, -S.av.y * 0.28 + Math.sin(t * 0.23) * 0.05, 2, dt); pit = W.ease(pit, S.av.p * 0.12 - 0.1 + Math.sin(t * 0.31) * 0.02, 2, dt); var p = v[9].copy(G.ship.cockpit); p.x += Math.sin(t * 0.7) * 0.008 + S.av.y * 0.03; p.y += Math.sin(t * 1.1) * 0.006; p.applyQuaternion(S.q).add(S.pos); var l = v[10].set(Math.sin(yaw), Math.sin(pit), Math.cos(yaw) * Math.cos(pit)).applyQuaternion(S.q).multiplyScalar(50).add(p); hold(cam, p, l, v[8].copy(Y).applyQuaternion(S.q), 68); shake(cam, 0.0025 + S.rattle * 0.006, t); }; }

  W.plays('space', { styles: {
    long: { title: 'The long way round', chapters: function () { kit(); return ['lift', 'hand', 'veil', 'leviathan', 'cathedral', 'sleeper', 'river', 'heart', 'comet', 'well', 'canyon', 'gate', 'eye', 'home'].map(function (k) { return CH[k](); }); } },
    burn: { title: 'Full burn', chapters: function () { kit(); return [CH.river(), CH.heart(), CH.canyonRun(), CH.wellSkim(), CH.eyeStare()]; } },
    drift: { title: 'Adrift', chapters: function () { kit(); return [CH.driftRim(), CH.driftSleeper(), CH.driftLeviathan(), CH.driftLake(), CH.driftWell()]; } },
    cockpit: { title: 'From the seat', chapters: function () { kit(); return [CH.seatVeil(), CH.seatRiver(), CH.seatNave(), CH.seatTunnel()]; } }
  } });
})();
