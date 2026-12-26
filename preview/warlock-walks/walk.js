/* =====================================================================
   WARLOCK WALKS · the shared kit
   Puts The Commuter into one of the eight web realms and films him there.
   The realm keeps its own movement, gravity and collision: the autopilot
   only turns its heading, holds its W key and sets its walking pace.

   A built page (see build.mjs) hands the realm over with Walk.realm({...})
   and draws with whatever camera Walk.draw(dt) returns. The realm's route
   file sets Walk.route = function (Walk, R) { return { style: {...} } }.

   Without ?watch or ?warlock in the address, window.Walk is null and the
   page is the original.   ?warlock=1  play it yourself, seen from behind.
   ===================================================================== */
(function () {
  'use strict';
  var q = new URLSearchParams(location.search), watching = !!window.Watch;
  if (!watching && !q.has('warlock')) { window.Walk = null; return; }
  var W = window.Watch, T = window.THREE, PI = Math.PI;
  var clamp = function (v, a, b) { return v < a ? a : v > b ? b : v; };
  var smooth = function (x) { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
  var ease = function (c, to, r, dt) { return c + (to - c) * (1 - Math.exp(-r * dt)); };
  var V = function (x, y, z) { return new T.Vector3(x || 0, y || 0, z || 0); };

  var K = window.Walk = {
    watching: watching, R: null, C: null, route: null, speed: 0, camera: null, time: 0,
    feet: V(), up: V(0, 1, 0), dir: V(0, 0, 1), slow: V(0, 0, 1), right: V(1, 0, 0), pace: 0, debug: null
  };
  var R = null, C = null, cam = null, holder = null, shade = null, frames = 0, rim = null, begun = false, bodyDir = V(0, 0, 1);

  // It is watched on mute, and every realm makes its sound only if it can: so give it nothing.
  if (watching) try { window.AudioContext = window.webkitAudioContext = undefined; } catch (e) { /* the TV mode already silences it */ }

  // How much finer than the screen a realm draws (for the ones with no edge smoothing). &fine=1 turns it down.
  // K.lean goes below 1 by itself when the picture is running slowly (see steady).
  K.lean = 1;
  K.fine = function (n) { var f = parseFloat(q.get('fine')); return (f > 0 ? f : n) * K.lean; };

  // The others draw at the screen's own pixel ratio: smooth their edges on a plain screen, and don't
  // draw four times the picture on a very fine one.
  if (watching) try {
    var ratio = K.fine(clamp(window.devicePixelRatio || 1, 1.35, innerWidth < 1000 ? 2 : 1.5));
    Object.defineProperty(window, 'devicePixelRatio', { configurable: true, get: function () { return ratio * K.lean; } });
  } catch (e) { /* its own ratio, then */ }

  // A soft brush for realms that paint their textures with little squares: ctx.fillRect's arguments.
  K.daub = function (x, y, w, h) {
    var a = this.globalAlpha, e;
    for (e = 1; e > 0.3; e -= 0.3) { this.globalAlpha = a * (e > 0.9 ? 0.4 : 0.6); this.beginPath(); this.ellipse(x + w / 2, y + h / 2, w * 0.62 * e, h * 0.72 * e, (Math.random() - 0.5) * 0.7, 0, PI * 2); this.fill(); }
    this.globalAlpha = a;
  };

  // --------------------------------------------------------- the handover
  // o: { scene, camera, renderer, size (his height in the realm's own metres),
  //      feet(v), place(x, z, y), setDir(v), getDir(v), ground(x, z, y), blocked(x, y, z, r),
  //      up(p, out) for round worlds, point(list) for their waypoints, sky: [meshes that ride the eye],
  //      hide: [things strapped to the first-person eye], keep: '#canvas-wrap', before(cam, dt),
  //      look: { lift, rim, rimColour, env, fill } }
  K.realm = function (o) {
    R = K.R = o; R.size = R.size || 2.2; R.look = R.look || {};
    cam = K.camera = new T.PerspectiveCamera(50, innerWidth / innerHeight, R.near || 0.1, o.camera.far); cam.rotation.order = 'YXZ';
    (R.hide || []).forEach(function (m) { if (m) m.visible = false; });
    if (!R.up) R.up = function (p, out) { return out.set(0, 1, 0); };
    if (!R.point) R.point = function (a) { return V(a[0], a.length > 2 ? a[2] : R.ground(a[0], a[1]), a[1]); };
    if (!R.above) R.above = function (p) { return p.y - R.ground(p.x, p.z, p.y); };
    if (!R.blocked) R.blocked = function () { return false; };

    var L = R.look;
    rim = { wRim: { value: new T.Color(L.rimColour || 0xffffff).multiplyScalar(L.rim === undefined ? 0.5 : L.rim) }, wLift: { value: L.lift === undefined ? 0.1 : L.lift }, wTint: { value: new T.Color(L.tint || 0xffffff) } };
    K.tone = function (l) { if (l.rimColour !== undefined) rim.wRim.value.set(l.rimColour).multiplyScalar(l.rim === undefined ? 0.5 : l.rim); if (l.lift !== undefined) rim.wLift.value = l.lift; if (l.tint !== undefined) rim.wTint.value.set(l.tint); };
    holder = K.holder = new T.Group(); holder.name = 'Warlock'; R.scene.add(holder);
    C = K.C = window.ElsewhereCommuter.create(T, T.GLTFLoader, {
      height: R.size, renderer: R.renderer, envIntensity: L.env === undefined ? 0.6 : L.env, shadows: R.shadows !== false,
      anisotropy: 4, onReady: function (c) {
        // commuter.js fits the model's box with his spell meshes in it, which are taller than he
        // is and reach below his feet; measure the man himself, so `size` really is his
        // height and his soles are on the ground.
        var b = new T.Box3(), one = new T.Box3(); holder.remove(c.root); c.root.updateMatrixWorld(true);
        c.model.traverse(function (o) { if (o.isMesh && !/FX_/.test(o.name)) { one.setFromObject(o); b.union(one); } });
        var tall = b.max.y - b.min.y; K.tall = tall; if (tall > 0.2) { c.model.position.y -= b.min.y; c.root.scale.setScalar(R.size / tall); }
        holder.add(c.root);
        dress(c.root);
      }
    });
    holder.add(C.root);
    // A soft patch of shade under him, so he never looks pasted on.
    var cv = document.createElement('canvas'); cv.width = cv.height = 64; var x = cv.getContext('2d'), g = x.createRadialGradient(32, 32, 2, 32, 32, 31);
    g.addColorStop(0, 'rgba(0,0,0,.75)'); g.addColorStop(0.5, 'rgba(0,0,0,.38)'); g.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64);
    shade = new T.Mesh(new T.PlaneGeometry(1, 1).rotateX(-PI / 2), new T.MeshBasicMaterial({ map: new T.CanvasTexture(cv), transparent: true, depthWrite: false, opacity: L.shade === undefined ? 0.8 : L.shade, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -8, fog: false }));
    shade.scale.setScalar(R.size * 0.72); shade.position.y = R.size * 0.02; shade.renderOrder = 2; holder.add(shade);

    if (watching) {
      W.css('html.watching *{cursor:none!important}html.watching body{margin:0!important}html.watching canvas{image-rendering:auto!important}html.watching body>*:not(' + (R.keep || 'canvas') + '):not(#w-cover):not(#w-words):not(#w-hint),html.watching ' + (R.keep || 'canvas') + '>*:not(canvas){display:none!important}');
      W.plays(R.id, { styles: {} });
      if (R.soften !== false) K.soften(R.scene);
    }
    K.sync(true);
  };

  // Some realms paint their surfaces with hard square texels. Soften them (watch mode only).
  K.soften = function (root) {
    var most = R.renderer.capabilities.getMaxAnisotropy ? Math.min(8, R.renderer.capabilities.getMaxAnisotropy()) : 1;
    var fix = function (t) {
      if (!t || !t.isTexture || t.isWebGLRenderTarget || t.isDataTexture || t.userData_soft) return;
      if (t.magFilter === T.NearestFilter || t.minFilter === T.NearestFilter || t.anisotropy < most) {
        t.userData_soft = 1; t.magFilter = T.LinearFilter; if (t.minFilter === T.NearestFilter || t.minFilter === T.NearestMipmapNearestFilter || t.minFilter === T.NearestMipmapLinearFilter) { t.minFilter = T.LinearMipmapLinearFilter; t.generateMipmaps = true; }
        t.anisotropy = most; t.needsUpdate = true;
      }
    };
    root.traverse(function (o) {
      (Array.isArray(o.material) ? o.material : o.material ? [o.material] : []).forEach(function (m) {
        for (var k in m) if (m[k] && m[k].isTexture) fix(m[k]);
        if (m.uniforms) for (var u in m.uniforms) if (m.uniforms[u] && m.uniforms[u].value && m.uniforms[u].value.isTexture) fix(m.uniforms[u].value);
      });
    });
  };

  // His own look, eased into each place: a coloured edge light and a little lift out of the dark.
  function dress(root) {
    root.traverse(function (o) {
      if (!o.isMesh) return;
      (Array.isArray(o.material) ? o.material : [o.material]).forEach(function (m) {
        if (!m || m.userData.walk || !m.isMeshStandardMaterial) return;
        m.userData.walk = 1;
        var flat = R.look.gamma;            // realms that draw with no sRGB step
        m.onBeforeCompile = function (s) {
          s.uniforms.wRim = rim.wRim; s.uniforms.wLift = rim.wLift; s.uniforms.wTint = rim.wTint;
          s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 wRim; uniform float wLift; uniform vec3 wTint;')
            .replace('gl_FragColor = vec4( outgoingLight, diffuseColor.a );',
              'float wE = 1.0 - clamp(abs(dot(normalize(normal), normalize(vViewPosition))), 0.0, 1.0);\n' +
              'outgoingLight = outgoingLight * wTint + diffuseColor.rgb * wLift + wRim * (0.25 + diffuseColor.rgb) * wE * wE * wE;\n' +
              (flat ? 'outgoingLight = pow(max(outgoingLight, vec3(0.0)), vec3(' + (1 / flat).toFixed(3) + '));\n' : '') +
              'gl_FragColor = vec4( outgoingLight, diffuseColor.a );');
        };
        m.needsUpdate = true;
      });
    });
  }

  // ------------------------------------------- where he is, frame by frame
  var origin = null, last = V(), was = V(), hop = 0, lastSet = false, t1 = V(), t2 = V(), t3 = V(), t4 = V(), m4 = new T.Matrix4(), q1 = new T.Quaternion();
  function flat(v, up) { return v.addScaledVector(up, -v.dot(up)); }
  function turn(v, up, to, most) {                     // rotate v about up towards to, at most `most` radians
    var a = Math.atan2(t4.crossVectors(v, to).dot(up), v.dot(to)); a = clamp(a, -most, most);
    return v.applyAxisAngle(up, a).normalize();
  }
  K.sync = function (snap) {                           // read the realm's own player
    R.feet(K.feet); R.up(K.feet, K.up);
    if (snap) { R.getDir(K.dir); flat(K.dir, K.up).normalize(); K.slow.copy(K.dir); bodyDir.copy(K.dir); last.copy(K.feet); was.copy(K.feet); hop = 0; lastSet = true; K.pace = 0; K.drop = 0; }
  };
  K.place = function (p, dir) {
    var pt = p.isVector3 ? p : R.point(p);
    R.place(pt); R.feet(K.feet); R.up(K.feet, K.up);
    if (dir) { var d = dir.isVector3 ? dir.clone() : typeof dir === 'number' ? V(Math.sin(dir * PI / 180), 0, -Math.cos(dir * PI / 180)) : R.point(dir).sub(K.feet); R.setDir(flat(d, K.up).normalize()); }
    K.sync(true); K.speed = 0; shotState = null; snapCam = true;
  };

  // ------------------------------------------------------------- the legs
  // A walk is a list of stops: { p: [x, z], pace, wait, look, cast, jump, near, do }
  // pace is in his own metres a second (1.4 a stroll, 2 brisk, 4 a trot).
  var legs = null;
  K.walk = function (list, pace) {
    legs = { list: list.map(function (s) { return Array.isArray(s) ? { p: s } : s; }), i: 0, pace: pace || 1.7, held: 0, stuck: 0, side: 1, dodge: 0, done: false, away: 0 };
    legs.list.forEach(function (s) { if (s.p) { s.v = s.p.isVector3 ? s.p.clone() : R.point(s.p); s.there = s.held = 0; if (R.origin) s.v.sub(R.origin(t1)); } });
    return legs;
  };
  K.stop = function () { legs = null; };
  function unit() { return R.size / 1.75; }            // his metre in the realm's metres
  function clear(dir, reach) {                         // is the way open in that direction?
    var u = unit(), y = K.feet.y;
    for (var d = 0.5; d <= reach; d += 0.5) {
      t3.copy(K.feet).addScaledVector(dir, d * u);
      if (R.round) R.settle(t3, 0.9 * u);               // follow the curve of the ground
      else { var g = R.ground(t3.x, t3.z, y); if (g < y - 2.2 * u) return d; y = g; t3.y = y + 0.95 * u; }
      if (R.blocked(t3.x, t3.y, t3.z, 0.4 * u)) return d;
    }
    return 99;
  }
  var want = V(), tryDir = V(), bestDir = V(), moving = 0;
  K.step = function (dt) {
    var goal = 0, u = unit(), s = legs && legs.list[legs.i];
    if (legs && !s) legs.done = true;
    if (s && s.leap) {                                 // a real jump, steered to land on a mark
      var L2 = s.L || (s.L = { t: 0, on: R.point(s.leap), up: 0 });
      L2.t += dt; want.copy(L2.on).sub(K.feet); var climb = want.dot(K.up); flat(want, K.up); var far = want.length(); want.normalize();
      R.getDir(t1); flat(t1, K.up).normalize(); turn(t1, K.up, want, 2.6 * dt * Math.acos(clamp(t1.dot(want), -1, 1)) + 0.4 * dt);
      if (L2.up) t1.copy(want); R.setDir(t1);
      if (!L2.up) { K.speed = 0; if (t1.dot(want) > 0.985 && L2.t > (s.wait || 0.5)) { R.jump(); L2.up = 1; L2.t = 0; } }
      else {
        var left = R.fall(climb);                      // seconds until he is down at that height
        if (R.rising() < 4 && climb > left.reach && L2.up < 6) { R.jump(); L2.up++; }
        K.speed = far < 0.4 * u ? 0 : Math.min(26, far / Math.max(0.15, left.t - 0.06));
        if (L2.t > 0.4 && !R.air() && R.rising() === 0) { K.speed = 0; if (L2.t > 0.5) { legs.i++; } }
        if (L2.t > 9) legs.i++;
      }
      if (watching) W.key('KeyW', K.speed > 0);
      return false;
    }
    if (s) {
      if (s.v && !s.there) {
        want.copy(s.v); if (R.origin) want.add(R.origin(t1)); want.sub(K.feet); flat(want, K.up);
        var dist = want.length() / u; want.normalize();
        var nextStop = s.wait || s.cast || legs.i === legs.list.length - 1;
        if (dist < (s.near || (nextStop ? 0.5 : 1.3))) { s.there = true; }
        else {
          goal = s.pace || legs.pace;
          if (nextStop) goal = Math.min(goal, 0.5 + dist * 1.1);
          // look a few steps ahead and lean round anything solid
          var reach = Math.min(dist, 3.6), base = clear(want, reach);
          bestDir.copy(want);
          if (base < 99) {
            var best = -1e9;
            for (var k = 0; k < 13; k++) {
              var a = (k % 2 ? 1 : -1) * Math.ceil(k / 2) * 0.24;
              tryDir.copy(want).applyAxisAngle(K.up, a);
              var free = Math.min(clear(tryDir, 3.6), 4.2), score = free * 1.5 - Math.abs(a) * 1.1 + (a * legs.side > 0 ? 0.35 : 0);
              if (score > best) { best = score; bestDir.copy(tryDir); legs.side = a >= 0 ? 1 : -1; }
            }
          }
          if (legs.away > 0) { legs.away -= dt; bestDir.copy(want).applyAxisAngle(K.up, legs.side * 1.5); }
          R.getDir(t1); flat(t1, K.up).normalize();
          var off = Math.acos(clamp(t1.dot(bestDir), -1, 1));
          turn(t1, K.up, bestDir, Math.min(off * 3.2, 1.9) * dt);
          R.setDir(t1);
          goal *= clamp(1.25 - off * 0.8, 0.25, 1);
          // wedged? step sideways and try again
          if (goal > 0.6 && K.pace < goal * 0.3 && moving > 0.8) { legs.stuck += dt; if (legs.stuck > 0.7) { legs.stuck = 0; legs.side = -legs.side; legs.away = 0.9; K.stuckCount = (K.stuckCount || 0) + 1; } } else legs.stuck = Math.max(0, legs.stuck - dt);
        }
      } else {
        if (!s.held) { s.held = 0; if (s.do) s.do(); if (s.cast) K.cast(typeof s.cast === 'function' ? s.cast : null); if (s.jump) R.jump && R.jump(s.jump); }
        s.held += dt;
        var face = s.look;
        if (face) {
          want.copy(face.isVector3 ? face : typeof face === 'number' ? t2.set(Math.sin(face * PI / 180), 0, -Math.cos(face * PI / 180)).multiplyScalar(50).add(K.feet) : R.point(face)).sub(K.feet); flat(want, K.up).normalize();
          R.getDir(t1); flat(t1, K.up).normalize();
          var of2 = Math.acos(clamp(t1.dot(want), -1, 1)); turn(t1, K.up, want, Math.min(of2 * 2.4, 1.5) * dt); R.setDir(t1);
        }
        if (s.held >= (s.wait || (s.cast ? 3.4 : 0))) legs.i++;
      }
    }
    moving = goal > 0.05 ? moving + dt : 0;
    K.speed = ease(K.speed, goal * u, goal * u > K.speed ? 2.6 : 4.5, dt);
    if (goal === 0 && K.speed < 0.12 * u) K.speed = 0;
    if (watching) W.key('KeyW', K.speed > 0);
    return legs && legs.done;
  };
  K.cast = function (then) { return C.cast(then || undefined); };

  // ------------------------------------------------------------ the camera
  // A shot is one object; any number may be a pair [from, to], eased over the shot.
  //   back, side, up      where the eye stands, in his metres, from him (back is behind him)
  //   turn, round, high   or: circling him. turn = degrees [from, to], round = distance, high = height
  //   at, to              or: a fixed place in the realm [x, z, height above ground], dollying to `to`
  //                       (indoors, where the roof is the top ground: [x, z, 0, exact height])
  //   aim: [ahead, up]    what it looks at, from him   ·   look: [x, z, height] a fixed thing instead
  //   mix                 0 looks at him, 1 at `look`   ·   fov, lag, roll
  var shotState = null, snapCam = true, eye = V(), aim = V(), wantEye = V(), wantAim = V(), pull = 1;
  function P(v, k, d) { return v === undefined ? d : Array.isArray(v) ? v[0] + (v[1] - v[0]) * k : v; }
  function spot(a, out) { return a.isVector3 ? out.copy(a) : !R.spot && a.length > 3 ? out.set(a[0], a[3], a[1]) : out.copy(R.spot ? R.spot(a) : R.point([a[0], a[1]])).addScaledVector(R.spot ? t4.set(0, 0, 0) : K.up, R.spot ? 0 : (a[2] || 0)); }
  K.frame = function (shot, dt, t) {
    var u = unit(), secs = shot.secs || 20, k = shot.linear ? clamp(t / secs, 0, 1) : smooth(t / secs), fresh = shotState !== shot;
    if (fresh) { shotState = shot; pull = 1; if (!shot.join) snapCam = true; shot.d0 = K.slow.clone(); if (shot.enter) shot.enter(); }
    var up = K.up, f = shot.lock ? shot.d0 : K.slow; K.right.crossVectors(f, up).normalize();
    if (shot.at) {
      spot(shot.at, wantEye); if (shot.to) { spot(shot.to, t1); wantEye.lerp(t1, k); }
    } else if (shot.turn !== undefined) {
      var a = (Array.isArray(shot.turn) ? shot.turn[0] + (shot.turn[1] - shot.turn[0]) * (shot.even ? clamp(t / secs, 0, 1) : k) : shot.turn) * PI / 180;
      t1.copy(shot.d0); flat(t1, up).normalize().applyAxisAngle(up, a);
      wantEye.copy(K.feet).addScaledVector(t1, -P(shot.round, k, 5) * u).addScaledVector(up, P(shot.high, k, 1.6) * u);
    } else {
      wantEye.copy(K.feet).addScaledVector(f, -P(shot.back, k, 4) * u).addScaledVector(K.right, P(shot.side, k, 0) * u).addScaledVector(up, P(shot.up, k, 1.7) * u);
    }
    var am = shot.aim || [0, 1.15];
    wantAim.copy(K.feet).addScaledVector(f, P(am[0], k, 0) * u).addScaledVector(up, P(am[1], k, 1.15) * u);
    if (am.length > 2) wantAim.addScaledVector(K.right, P(am[2], k, 0) * u);
    if (shot.look) { spot(shot.look, t1); var mx = P(shot.mix, k, 1), dm = wantAim.sub(wantEye).length(); wantAim.normalize().lerp(t1.sub(wantEye).normalize(), mx).normalize().multiplyScalar(Math.max(1, dm)).add(wantEye); }

    // never inside a wall, never behind one when it is close to him
    if (!shot.free) {
      t1.copy(K.feet).addScaledVector(up, 1.25 * u); t2.copy(wantEye).sub(t1); var len = t2.length(), n = Math.min(26, Math.max(4, Math.ceil(len / (0.4 * u)))), ok = 1;
      if (!shot.at && len < 14 * u) for (var i = 2; i <= n; i++) { t3.copy(t1).addScaledVector(t2, i / n); if (R.blocked(t3.x, t3.y, t3.z, 0.3 * u) || R.above(t3) < 0.2 * u) { ok = Math.max(0.25, (i - 1.4) / n); break; } }
      pull = fresh ? ok : ok < pull ? ease(pull, ok, 9, dt) : ease(pull, ok, 1.2, dt);
      if (pull < 0.999) wantEye.copy(t1).addScaledVector(t2, pull);
    }
    var low = (shot.low === undefined ? 0.45 : shot.low) * u, h = R.above(wantEye);
    if (h < low && !shot.under) { R.up(wantEye, t4); wantEye.addScaledVector(t4, low - h); }

    var lag = shot.lag === undefined ? 4 : shot.lag;
    if (snapCam) { eye.copy(wantEye); aim.copy(wantAim); snapCam = false; }
    else { eye.lerp(wantEye, 1 - Math.exp(-lag * dt)); aim.lerp(wantAim, 1 - Math.exp(-lag * 1.3 * dt)); }
    cam.position.copy(eye);
    // a held camera breathes a little
    var tt = K.time, sway = (shot.sway === undefined ? 1 : shot.sway) * eye.distanceTo(aim) * 0.0035;
    t1.copy(aim).addScaledVector(up, (Math.sin(tt * 0.71) + 0.5 * Math.sin(tt * 1.37 + 1)) * sway).addScaledVector(K.right, (Math.sin(tt * 0.53 + 2) + 0.5 * Math.sin(tt * 1.13)) * sway);
    cam.up.copy(R.round && shot.at ? R.up(eye, t4) : up); cam.lookAt(t1);
    if (shot.roll) cam.rotateZ(P(shot.roll, k, 0) * PI / 180);
    var fov = P(shot.fov, k, 46), asp = innerWidth / innerHeight;
    if (asp < 1) fov = Math.min(88, fov * (shot.tall || 1.32));
    if (cam.fov !== fov || cam.aspect !== asp) { cam.fov = fov; cam.aspect = asp; cam.updateProjectionMatrix(); }
  };
  K.cutCam = function () { snapCam = true; };

  // A slow computer gets a slightly softer picture instead of a jerky one: three steps down at most.
  var seen = 0, laggy = 0, calm = 0;
  function steady() {
    var now = Date.now(), gap = now - seen; seen = now;
    if (gap > 400 || ++calm < 120) return;               // loading, hidden or paused: says nothing
    laggy = Math.max(0, laggy + (gap > 27 ? 1 : -1));
    if (laggy < 60 || K.lean < 0.55) return;
    laggy = 0; calm = 0; K.lean *= 0.8;
    if (R.renderer.getPixelRatio() !== 1) R.renderer.setPixelRatio(window.devicePixelRatio);
    window.dispatchEvent(new Event('resize'));
  }

  // --------------------------------------------- just before the realm draws
  K.draw = function (dt) {
    if (!R) return null;
    if (dt === undefined) dt = watching ? W.dt : 1 / 60;
    frames++; K.time += dt; if (watching) steady();
    K.sync();
    if (R.origin) {                                    // a world that is itself moving: carry the camera with it
      R.origin(t1); if (origin) { t2.copy(t1).sub(origin); if (t2.length() < 40) { [eye, aim, last, was].forEach(function (p) { p.add(t2); }); } } else origin = V();
      origin.copy(t1);
    }
    // his real speed over the ground sets his feet
    t1.copy(K.feet).sub(last); last.copy(K.feet); flat(t1, K.up);
    var v = dt > 0 ? t1.length() / dt : 0; if (v > 90) v = K.pace * unit();
    K.pace = ease(K.pace, v / unit(), 12, dt);
    R.getDir(t2); flat(t2, K.up).normalize(); K.dir.copy(t2);
    if (K.pace > 0.35 && t1.lengthSq() > 1e-9) { t1.normalize(); if (t1.dot(t2) > 0.2) t2.lerp(t1, 0.6).normalize(); }
    flat(bodyDir, K.up).normalize(); turn(bodyDir, K.up, t2, 5 * dt * (0.3 + Math.acos(clamp(bodyDir.dot(t2), -1, 1))));
    flat(K.slow, K.up).normalize(); turn(K.slow, K.up, K.dir, Math.acos(clamp(K.slow.dot(K.dir), -1, 1)) * (1 - Math.exp(-1.5 * dt)));
    // stand him there, easing over steps so he doesn't hop
    holder.position.copy(K.feet);
    var rise = t3.copy(K.feet).sub(was).dot(K.up); was.copy(K.feet);
    if (!(R.air && R.air()) && Math.abs(rise) > 0.09 * unit() && Math.abs(rise) < 0.8 * unit()) hop -= rise;
    hop = ease(hop, 0, 9, dt);
    var ab = hop + (R.lift ? R.lift(K.feet) : 0); if (ab) holder.position.addScaledVector(K.up, ab);
    t1.crossVectors(K.up, bodyDir).normalize(); t3.crossVectors(t1, K.up).normalize(); m4.makeBasis(t1, K.up, t3); holder.quaternion.setFromRotationMatrix(m4);
    var air = R.air ? R.air() : false; shade.visible = !air;
    C.update(dt, { speed: K.pace, pose: air ? 'run' : R.glide && R.glide() ? 'ride' : 'stand', rate: air ? 0.45 : 1 });

    if (watching) {
      if (!begun && C.ready && frames > 6) {
        begun = true; var runs = K.route ? K.route(K, R) : {}; W.runs = { styles: runs };
        try { W.begin(); } catch (e) { W.fail(e); }
      }
      if (!begun && !C.ready && K.time > 30) W.fail(new Error('his model did not load'));   // the tour goes on without this realm
      if (begun) W.shoot(cam, dt);
    } else play(dt);
    if (K.debug) K.debug(cam, K);
    cam.updateMatrixWorld();
    (R.sky || []).forEach(function (m) { if (m) m.position.copy(cam.position); });
    if (R.before) R.before(cam, dt);
    return cam;
  };
  function play(dt) {                                  // ?warlock=1: yours to walk, over his shoulder
    var s = play.s || (play.s = { back: 4.6, side: 0.5, up: 2.1, aim: [3, 1.3], fov: 58, lag: 7, sway: 0 });
    K.frame(s, dt, 0);
  }

  // ------------------------------------------------------------- chapters
  // { title, say, start: [x, z], face: degrees or [x, z], pace, walk: [stops], shots: [{ secs, ... }], enter, each }
  K.chapter = function (o) {
    var total = o.shots.reduce(function (n, s) { return n + s.secs; }, 0);
    var c = { title: o.title, say: q.get('card') === '1' && o.first ? '' : o.say, secs: o.secs || total, join: o.join };
    c.enter = function () {
      if (o.start) K.place(o.start, o.face); else if (!o.join) K.sync(true);
      if (o.enter) o.enter(K, R);
      legs = null; if (o.walk) K.walk(o.walk, o.pace);
    };
    c.step = function (dt, t) { K.step(dt); if (o.each) o.each(dt, t); return false; };
    c.shot = function (camera, dt, t) {
      var i = 0; while (i < o.shots.length - 1 && t >= o.shots[i].secs) t -= o.shots[i++].secs;
      K.shotNow = i; K.frame(o.shots[i], dt, t);
    };
    c.leave = function () { legs = null; if (o.leave) o.leave(K, R); };
    return c;
  };
})();
