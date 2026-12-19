// The Commuter, Elsewhere's default warlock, for the web previews.
//
// One shared copy of this file lives in preview/shared/commuter.js; each world keeps an identical
// copy next to its index.html (so a world folder can be published on its own). Edit the shared
// copy, then run preview/shared/sync-commuter.sh.
//
// It loads the same rigged model the Unity game uses (Commuter.glb, ChatGPT's approved warlock:
// the nightcap, the newspaper, the detached feet on their light tethers) and plays its four clips
// (Idle, Walk, Run, Cast) the way GltfWarlock.cs does: idle, walk and run blended by real ground
// speed, playback rate stretched so his planted feet keep pace with the ground, and the spell
// meshes (the FX_ parts: the koi, the tea whirl, the gold stream) hidden except while he casts.
//
// The numbers below are the ones GltfWarlock.Tune() uses for the Commuter, so a world that moves
// him here moves him the same way in C#.
//
// Works with any three.js from r128 up, as a classic script (window.ElsewhereCommuter) used from
// modules or plain scripts alike. The world hands in its own THREE and GLTFLoader:
//
//   const C = ElsewhereCommuter.create(THREE, GLTFLoader, { height: 1.75, renderer });
//   parent.add(C.root);                 // a fallback hooded figure shows until the model is in
//   C.update(dt, { speed: 0 });         // m/s along the ground; 0 = idle
//   C.cast();                           // the Earl Grey Catastrophe, upper body
//
// C.root faces +Z (glTF forward). Feet at y = 0.
(function () {
  'use strict';

  // GltfWarlock.Tune(), Commuter: natural clip speeds at 1x (m/s) and how far rate may stretch.
  var TUNE = { walkBase: 0.85, runBase: 2.96, walkToRunFrom: 2.6, walkToRunTo: 6.0, rateMax: 2.4,
    castRelease: 34 / 72 };

  // Where the model may be. A world can add its own first (opts.urls).
  var URLS = [
    'models/Commuter.glb',
    '../shared/models/Commuter.glb',
    '../../unity/Assets/Elsewhere/Resources/Models/Commuter/Commuter.glb',
  ];

  var cache = {};   // url -> Promise<gltf>, so two worlds on one page share one download

  function loadFirst(GLTFLoader, urls) {
    var key = urls.join('|');
    if (cache[key]) return cache[key];
    cache[key] = new Promise(function (resolve, reject) {
      var i = 0, loader = new GLTFLoader();
      (function next() {
        if (i >= urls.length) { reject(new Error('Commuter.glb not found')); return; }
        var u = urls[i++];
        loader.load(u, resolve, undefined, next);
      })();
    });
    return cache[key];
  }

  // A soft studio light for his materials alone (a warm key above, a cool fill below), so he reads
  // the same in every world, whatever that world's own lights are. Made once per renderer.
  var envs = [];
  function studioEnv(THREE, renderer) {
    for (var i = 0; i < envs.length; i++) if (envs[i].r === renderer) return envs[i].tex;
    var sc = new THREE.Scene();
    var geo = new THREE.SphereGeometry(10, 24, 12), col = [], pos = geo.attributes.position;
    for (var k = 0; k < pos.count; k++) {
      var y = pos.getY(k) / 10, t = (y + 1) / 2;
      col.push(0.32 + 0.6 * t, 0.3 + 0.55 * t, 0.36 + 0.42 * t);
    }
    geo.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
    sc.add(new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide })));
    var panel = function (x, y, z, c, w, h) {
      var m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ color: c, side: THREE.DoubleSide }));
      m.position.set(x, y, z); m.lookAt(0, 0, 0); sc.add(m);
    };
    panel(4, 7, 5, 0xfff1dc, 6, 4);      // key, warm, high front right
    panel(-7, 2, -3, 0x9fc4ff, 3, 5);    // rim, cool, behind left
    var pm = new THREE.PMREMGenerator(renderer);
    var tex = pm.fromScene(sc, 0.04).texture;
    pm.dispose(); geo.dispose();
    envs.push({ r: renderer, tex: tex });
    return tex;
  }

  function smooth(a, b, x) { var t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

  // A hooded warlock in a dark robe, about the Commuter's size, until the model arrives.
  function fallback(THREE, h) {
    var g = new THREE.Group(); g.name = 'Commuter fallback';
    var robe = new THREE.MeshStandardMaterial({ color: 0x2b2440, roughness: 0.85 });
    var skin = new THREE.MeshStandardMaterial({ color: 0xd8b49a, roughness: 0.7 });
    var body = new THREE.Mesh(new THREE.ConeGeometry(0.3 * h, 0.95 * h, 12), robe); body.position.y = 0.5 * h; g.add(body);
    var head = new THREE.Mesh(new THREE.SphereGeometry(0.13 * h, 14, 10), skin); head.position.y = 1.04 * h; g.add(head);
    var cap = new THREE.Mesh(new THREE.ConeGeometry(0.13 * h, 0.4 * h, 10), robe); cap.position.set(0, 1.25 * h, -0.05 * h); cap.rotation.x = -0.5; g.add(cap);
    var foot = new THREE.SphereGeometry(0.07 * h, 10, 8);
    [-1, 1].forEach(function (s) { var f = new THREE.Mesh(foot, skin); f.scale.set(1, 0.6, 1.6); f.position.set(0.12 * h * s, 0.04 * h, 0.05 * h); g.add(f); });
    g.traverse(function (o) { if (o.isMesh) { o.castShadow = true; } });
    return g;
  }

  function create(THREE, GLTFLoader, opts) {
    opts = opts || {};
    var height = opts.height || 1.75;          // metres, feet to nightcap tip
    var root = new THREE.Group(); root.name = 'The Commuter';
    var fb = fallback(THREE, height / 1.45); root.add(fb);

    var api = {
      root: root, ready: false, model: null, mixer: null, actions: {},
      speed: 0, casting: false,
      update: update, cast: cast, setShadows: setShadows, whenReady: null,
    };

    var fx = [], phase = 0, castT = -1, castLen = 3, w = { idle: 1, walk: 0, run: 0 };
    var shadows = opts.shadows !== false;

    // A published preview names its own copy of the model in <meta name="elsewhere:commuter" content="url">.
    var meta = document.querySelector && document.querySelector('meta[name="elsewhere:commuter"]');
    var first = meta && meta.content ? [meta.content] : [];
    api.whenReady = loadFirst(GLTFLoader, first.concat(opts.urls || [], URLS)).then(function (gltf) {
      // Each world gets its own copy so two Commuters can animate apart.
      var src = gltf.scene, m;
      if (THREE.SkeletonUtils && THREE.SkeletonUtils.clone) m = THREE.SkeletonUtils.clone(src);
      else if (opts.SkeletonUtils) m = opts.SkeletonUtils.clone(src);
      else m = src;                               // one per page is fine without SkeletonUtils
      m.name = 'Commuter model';

      // Fit to the height the world asked for (the model is authored about 1.75 m to the cap tip).
      var box = new THREE.Box3().setFromObject(m);
      var mh = box.max.y - box.min.y;
      var s = mh > 0.01 ? height / mh : 1;
      m.scale.setScalar(s);
      m.position.y = -box.min.y * s;

      var linearOut = !!(opts.renderer && THREE.LinearEncoding !== undefined && THREE.sRGBEncoding !== undefined &&
        opts.renderer.outputEncoding === THREE.LinearEncoding && opts.renderer.outputColorSpace === undefined);
      var env = null;
      try { if (opts.renderer && THREE.PMREMGenerator) env = studioEnv(THREE, opts.renderer); } catch (e) { env = null; }
      m.traverse(function (o) {
        if (o.isMesh || o.isSkinnedMesh) {
          o.castShadow = shadows; o.receiveShadow = shadows;
          o.frustumCulled = false;                // skinned bounds don't follow the clips
          if (/FX_/.test(o.name)) { fx.push(o); o.visible = false; }
          var mats = Array.isArray(o.material) ? o.material : [o.material];
          mats.forEach(function (mt) {
            if (!mt) return;
            if (env && 'envMap' in mt && !mt.envMap) { mt.envMap = env; mt.envMapIntensity = opts.envIntensity || 0.85; mt.needsUpdate = true; }
            if (mt.map && THREE.SRGBColorSpace && mt.map.colorSpace !== undefined) mt.map.colorSpace = THREE.SRGBColorSpace;
            // Older three.js worlds that draw without sRGB output (r128-era defaults): show his
            // colour maps as painted rather than decoded twice dark.
            if (linearOut) ['map', 'emissiveMap'].forEach(function (k) { if (mt[k]) { mt[k].encoding = THREE.LinearEncoding; mt[k].needsUpdate = true; } });
            if (mt.map && opts.anisotropy) mt.map.anisotropy = opts.anisotropy;
          });
        }
      });

      var mixer = new THREE.AnimationMixer(m);
      (gltf.animations || []).forEach(function (c) { api.actions[c.name] = mixer.clipAction(c); });
      ['Idle', 'Walk', 'Run'].forEach(function (n) {
        var a = api.actions[n]; if (!a) return;
        a.play(); a.setEffectiveWeight(n === 'Idle' ? 1 : 0);
      });
      if (api.actions.Cast) {
        api.actions.Cast.setLoop(THREE.LoopOnce, 1); api.actions.Cast.clampWhenFinished = false;
        castLen = api.actions.Cast.getClip().duration || 3;
      }
      root.remove(fb);
      root.add(m);
      api.model = m; api.mixer = mixer; api.ready = true;
      if (opts.onReady) opts.onReady(api);
      return api;
    }).catch(function (e) {
      if (window.console) console.warn('Elsewhere: The Commuter model did not load, keeping the stand-in.', e);
      if (opts.onFail) opts.onFail(e);
      return api;
    });

    // state.speed: m/s over the ground (0 standing). state.rate: optional extra playback rate.
    // state.pose: 'stand' (default), 'ride' (standing in a saddle, on a board or a deck: idle,
    // a little breathing) or 'run' (keeps running even at no speed, e.g. airborne).
    function update(dt, state) {
      state = state || {};
      if (!api.ready) {                           // bob the stand-in so it reads as alive
        fb.position.y = Math.abs(Math.sin(performance.now() * 0.004)) * 0.03 * Math.min(1, (state.speed || 0));
        return;
      }
      var v = Math.max(0, state.speed || 0);
      if (state.pose === 'ride') v = 0;
      var A = api.actions, wr;
      // Weights: idle until he moves, walk to run between walkToRunFrom and walkToRunTo.
      var moving = smooth(0.05, 0.5, v);
      wr = smooth(TUNE.walkToRunFrom, TUNE.walkToRunTo, v);
      if (state.pose === 'run') { moving = 1; wr = 1; }
      var k = 1 - Math.exp(-10 * dt);
      w.idle += ((1 - moving) - w.idle) * k;
      w.walk += (moving * (1 - wr) - w.walk) * k;
      w.run += (moving * wr - w.run) * k;
      // Rate: the walk and run share one phase so the feet stay in step through the blend.
      var walkRate = Math.min(TUNE.rateMax, Math.max(0.6, v / TUNE.walkBase));
      var runRate = Math.min(TUNE.rateMax, Math.max(0.7, v / TUNE.runBase));
      if (state.pose === 'run') runRate = Math.max(runRate, 1);
      var rate = (state.rate || 1);
      // While he casts, the Cast clip carries most of the body (three.js averages the weights).
      var cw = castT >= 0 ? smooth(0, 0.15, castT) * (1 - smooth(castLen - 0.3, castLen, castT)) : 0;
      var keep = 1 - cw * 0.9;
      if (A.Cast && castT >= 0) A.Cast.setEffectiveWeight(Math.max(0.001, cw));
      if (A.Idle) { A.Idle.setEffectiveWeight(w.idle * keep); A.Idle.setEffectiveTimeScale(rate); }
      if (A.Walk && A.Run) {
        var wl = A.Walk.getClip().duration, rl = A.Run.getClip().duration;
        var blendRate = (w.walk * walkRate / wl + w.run * runRate / rl) / Math.max(1e-3, w.walk + w.run) || 1 / rl;
        phase = (phase + dt * blendRate * rate) % 1;
        A.Walk.time = phase * wl; A.Run.time = phase * rl;
        A.Walk.setEffectiveTimeScale(0); A.Run.setEffectiveTimeScale(0);
        A.Walk.setEffectiveWeight(w.walk * keep); A.Run.setEffectiveWeight(w.run * keep);
      }
      if (castT >= 0) {
        castT += dt;
        if (castT > castLen) { castT = -1; api.casting = false; fx.forEach(function (o) { o.visible = false; }); if (A.Cast) A.Cast.stop(); }
      }
      api.speed = v;
      api.mixer.update(dt);
    }

    // Plays the Cast clip over everything. onRelease fires at frame 34 of 72, when the spell leaves.
    function cast(onRelease) {
      var A = api.actions;
      if (!api.ready || !A.Cast || castT >= 0) return false;
      castT = 0; api.casting = true;
      fx.forEach(function (o) { o.visible = true; });
      A.Cast.reset().play();
      if (onRelease) setTimeout(onRelease, castLen * TUNE.castRelease * 1000);
      return true;
    }

    function setShadows(on) {
      shadows = on;
      root.traverse(function (o) { if (o.isMesh) { o.castShadow = on; o.receiveShadow = on; } });
    }

    return api;
  }

  window.ElsewhereCommuter = { create: create, TUNE: TUNE, URLS: URLS };
})();
