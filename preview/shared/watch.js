/* =====================================================================
   WATCH ME PLAY · shared by every Elsewhere web world
   Load it first, before the game's own scripts. Without ?watch in the
   address it does nothing at all.

     ?watch=1            the world plays itself, no clicks
     &style=<id>         pick a run; without it, a different one each time
     &tv=1               inside the TV channel: silent, nothing on top
     &chapter=<n>        play only that chapter (from 0)
     &from=<n>           start at that chapter and carry on
     &seed=<n>           the same choices every time

   How it plays: the run holds a VIRTUAL CONTROLLER (Watch.pad), which the
   game reads through navigator.getGamepads like a real one, so the game's
   own controls and physics do the work. A run is a list of chapters. The
   game only has to hand over its state (Watch.expose) and let the run aim
   the camera just before it draws (Watch.shoot).
   ===================================================================== */
(function () {
  'use strict';
  var q = new URLSearchParams(location.search);
  if (!q.has('watch') || q.get('watch') === '0') { window.Watch = null; return; }

  var CHANNEL = 'https://woeman.github.io';
  var W = window.Watch = {
    on: true, tv: q.get('tv') === '1', styleId: q.get('style'), game: '', style: null,
    g: {}, time: 0, dt: 0, chapter: null, chapterIndex: -1, chapterTime: 0, begun: false, ended: false, paused: false
  };
  document.documentElement.classList.add('watching');

  // A light copy of the Commuter (same model, smaller textures) sits beside this
  // file, so a copied folder has him without the Unity project.
  try {
    var meta = document.createElement('meta'); meta.name = 'elsewhere:commuter';
    meta.content = new URL('models/Commuter.glb', document.currentScript.src).href;
    document.head.appendChild(meta);
  } catch (e) { /* the world looks in its usual places */ }

  // ------------------------------------------------------- repeatable luck
  var seed = parseInt(q.get('seed') || '', 10);
  if (!Number.isFinite(seed)) seed = (Math.random() * 1e9) | 0;
  W.seed = seed;
  var rs = (seed ^ 0x9e3779b9) >>> 0;
  W.rnd = function () { rs = (rs + 0x6D2B79F5) >>> 0; var t = rs; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  W.range = function (a, b) { return a + (b - a) * W.rnd(); };
  W.pick = function (list) { return list[Math.floor(W.rnd() * list.length) % list.length]; };
  W.shuffle = function (list) { var a = list.slice(); for (var i = a.length - 1; i > 0; i--) { var j = Math.floor(W.rnd() * (i + 1)); var t = a[i]; a[i] = a[j]; a[j] = t; } return a; };

  // ------------------------------- the player's saves are never touched
  // Everything the game writes goes to this pretend box, and it starts empty,
  // so a run never reads or changes the player's own settings and scores.
  try {
    var box = new Map(), SP = Storage.prototype;
    SP.getItem = function (k) { k = String(k); return box.has(k) ? box.get(k) : null; };
    SP.setItem = function (k, v) { box.set(String(k), String(v)); };
    SP.removeItem = function (k) { box.delete(String(k)); };
    SP.clear = function () { box.clear(); };
  } catch (e) { /* storage blocked: nothing to protect */ }

  // ------------------------------------------------------- silent on the TV
  if (W.tv) {
    ['AudioContext', 'webkitAudioContext'].forEach(function (name) {
      var Real = window[name];
      if (!Real) return;
      try {
        window[name] = class extends Real {
          constructor(o) { super(o); super.suspend(); }
          resume() { return Promise.resolve(); }
        };
      } catch (e) { /* leave it */ }
    });
  }

  // ---------------------------------------------------- one clock, pausable
  // The game's frames and its clock both stop while the channel has it paused.
  var realNow = performance.now.bind(performance), realRaf = window.requestAnimationFrame.bind(window);
  var clock = realNow(), lastReal = clock, waiting = [], ids = 1;
  performance.now = function () { return clock; };
  window.requestAnimationFrame = function (cb) { waiting.push({ id: ids, cb: cb }); return ids++; };
  window.cancelAnimationFrame = function (id) { waiting = waiting.filter(function (w) { return w.id !== id; }); };
  function beat() {
    realRaf(beat);
    var now = realNow(), gone = now - lastReal; lastReal = now;
    if (W.paused || document.hidden) return;
    var step = Math.min(100, gone);          // a long stall never becomes a leap
    clock += step;
    W.dt = Math.min(0.05, step / 1000);
    if (W.begun && !W.ended) { try { drive(W.dt); } catch (e) { fail(e); } }
    if (W.ended) return;                     // hold the last picture
    var now2 = waiting; waiting = [];
    for (var i = 0; i < now2.length; i++) {
      try { now2[i].cb(clock); } catch (e) { console.error(e); if (!W.begun) fail(e); }
    }
  }
  realRaf(beat);

  // ------------------------------------------------- the virtual controller
  function button() { return { pressed: false, touched: false, value: 0 }; }
  var pad = W.pad = { id: 'Watch me play (virtual controller)', index: 0, connected: true, mapping: 'standard', timestamp: 0, axes: [0, 0, 0, 0], buttons: [] };
  for (var b = 0; b < 17; b++) pad.buttons.push(button());
  var realPads = navigator.getGamepads ? navigator.getGamepads.bind(navigator) : function () { return []; };
  try { Object.defineProperty(navigator, 'getGamepads', { configurable: true, value: function () { pad.timestamp = clock; return [pad, null, null, null]; } }); } catch (e) { fail(e); }
  W.B = { A: 0, B: 1, X: 2, Y: 3, LB: 4, RB: 5, LT: 6, RT: 7, VIEW: 8, MENU: 9, LS: 10, RS: 11, UP: 12, DOWN: 13, LEFT: 14, RIGHT: 15 };
  W.press = function (i, v) { var x = pad.buttons[i]; v = v === undefined ? 1 : +v; x.value = v; x.pressed = x.touched = v > 0.3; };
  W.stick = function (lx, ly) { pad.axes[0] = clamp(lx, -1, 1); pad.axes[1] = clamp(ly, -1, 1); };
  W.look = function (rx, ry) { pad.axes[2] = clamp(rx, -1, 1); pad.axes[3] = clamp(ry, -1, 1); };
  W.release = function () { for (var i = 0; i < 17; i++) W.press(i, 0); pad.axes[0] = pad.axes[1] = pad.axes[2] = pad.axes[3] = 0; for (var k in keysDown) W.key(k, false); taps = []; };
  var taps = [];
  W.tap = function (i, secs) { W.press(i, 1); taps.push({ i: i, t: secs || 0.09 }); };
  // Keys, for the worlds that only listen to a keyboard.
  var keysDown = {};
  W.key = function (code, down) {
    if (!!keysDown[code] === !!down) return;
    if (down) keysDown[code] = 1; else delete keysDown[code];
    var key = /^Key/.test(code) ? code.slice(3).toLowerCase() : /^Digit/.test(code) ? code.slice(5) : code === 'Space' ? ' ' : code.replace(/(Left|Right)$/, function (m) { return /^Arrow/.test(code) ? m : ''; });
    var ev = new KeyboardEvent(down ? 'keydown' : 'keyup', { code: code, key: key, bubbles: true, cancelable: true });
    (document.body || window).dispatchEvent(ev);
  };
  W.tapKey = function (code, secs) { W.key(code, true); taps.push({ k: code, t: secs || 0.09 }); };

  // ------------------------------------------------------ small maths kit
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  W.clamp = clamp;
  W.ease = function (cur, to, rate, dt) { return cur + (to - cur) * (1 - Math.exp(-rate * (dt === undefined ? W.dt : dt))); };
  W.smooth = function (x) { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
  W.wrap = function (a) { return Math.atan2(Math.sin(a), Math.cos(a)); };

  // ------------------------------------------------- picture: cover, words
  var css = document.createElement('style');
  css.textContent =
    'html.watching,html.watching body{cursor:none;overflow:hidden;background:#000}' +
    '#w-cover{position:fixed;inset:0;background:#000;opacity:1;z-index:2147483600;pointer-events:none}' +
    '#w-words{position:fixed;left:max(4.5vw,env(safe-area-inset-left));bottom:max(6vh,env(safe-area-inset-bottom));z-index:2147483601;pointer-events:none;' +
    'font:italic 400 clamp(20px,2.1vw,40px)/1.2 Georgia,"Times New Roman",serif;color:#fff;letter-spacing:.01em;text-shadow:0 1px 18px rgba(0,0,0,.7),0 0 3px rgba(0,0,0,.6);opacity:0}' +
    '#w-hint{position:fixed;right:18px;bottom:16px;z-index:2147483601;pointer-events:none;font:14px/1.2 system-ui,sans-serif;color:#fff;text-shadow:0 0 6px #000;opacity:.75;transition:opacity .8s}';
  document.head.appendChild(css);
  W.css = function (text) { css.textContent += text; };
  var cover = document.createElement('div'), words = document.createElement('div'), hint = null;
  cover.id = 'w-cover'; words.id = 'w-words';
  function dress() {
    document.body.appendChild(cover); document.body.appendChild(words);
    if (!W.tv) { hint = document.createElement('div'); hint.id = 'w-hint'; hint.textContent = 'Any key to play'; document.body.appendChild(hint); }
  }
  if (document.body) dress(); else document.addEventListener('DOMContentLoaded', dress);
  var dark = 1, darkTo = 1, darkRate = 1, wordsLeft = 0, wordsFull = 0;
  W.fade = function (to, secs) { darkTo = to; darkRate = 1 / Math.max(0.01, secs || 0.6); };
  W.say = function (text, secs) { words.textContent = text; wordsFull = wordsLeft = secs || 4; };
  // Fade out, change place, fade in. Always use this to move somewhere new.
  var cutting = null;
  W.cut = function (change, out, back) { cutting = { change: change, back: back || 0.9, waited: 0 }; W.fade(1, out || 0.55); };
  W.dark = function () { return dark; };
  function picture(dt) {
    var d = clamp(darkTo - dark, -darkRate * dt, darkRate * dt);
    if (d) { dark += d; cover.style.opacity = W.smooth(dark).toFixed(3); }
    if (cutting && dark >= 0.999) {
      var c = cutting;
      if (c.change) { var fn = c.change; c.change = null; fn(); }
      else if ((c.waited += dt) > 0.12) { cutting = null; W.fade(0, c.back); }
    }
    if (wordsLeft > 0) {
      wordsLeft -= dt;
      var age = wordsFull - wordsLeft;
      words.style.opacity = (Math.min(1, age / 0.8, wordsLeft / 0.9) * 0.94).toFixed(3);
      if (wordsLeft <= 0) words.style.opacity = '0';
    }
  }
  W._state = function () { return { dark: dark, words: wordsLeft > 0 ? words.textContent : '' }; };

  // ------------------------------------------------- talking to the channel
  function same(o) { return o === CHANNEL || (o === location.origin && o !== 'null'); }
  function tell(msg) {
    msg.app = 'watch';
    W.onmessage && W.onmessage(msg);
    if (window.parent === window) return;
    var from = '';
    try { from = (location.ancestorOrigins && location.ancestorOrigins[0]) || new URL(document.referrer).origin; } catch (e) { /* unknown */ }
    try { window.parent.postMessage(msg, same(from) ? from : CHANNEL); } catch (e) { /* no channel */ }
  }
  W.tell = tell;
  addEventListener('message', function (e) {
    if (e.source !== window.parent || !same(e.origin)) return;
    var m = e.data;
    if (!m || m.app !== 'watch') return;
    if (m.do === 'pause') W.paused = true;
    if (m.do === 'play') { W.paused = false; lastReal = realNow(); }
  });
  var failed = false;
  function fail(e) {
    if (failed) return; failed = true;
    console.error('[watch]', e);
    tell({ event: 'failed', reason: String((e && e.message) || e).slice(0, 200) });
  }
  W.fail = fail;

  // -------------------------------- a real key, tap or stick: the player's
  function leave() {
    if (W.tv) return;
    var u = new URL(location.href);
    ['watch', 'style', 'tv', 'chapter', 'from', 'seed'].forEach(function (k) { u.searchParams.delete(k); });
    location.replace(u.href);
  }
  W.leave = leave;
  ['keydown', 'keyup', 'pointerdown', 'pointermove', 'mousedown', 'mousemove', 'touchstart', 'touchmove', 'wheel', 'click'].forEach(function (type) {
    addEventListener(type, function (e) {
      if (!e.isTrusted) return;              // the run's own keys go through
      e.stopImmediatePropagation();
      if ((type === 'keydown' && !/^(Meta|Control|Alt|Shift|F\d+|PrintScreen)/.test(e.key || '')) || type === 'pointerdown' || type === 'touchstart') { if (type === 'keydown' && (e.metaKey || e.ctrlKey || e.altKey)) return; leave(); }
    }, { capture: true, passive: true });
  });
  addEventListener('blur', function (e) { if (e.target === window) e.stopImmediatePropagation(); }, true);
  if (!W.tv) setInterval(function () {
    var ps = realPads() || [];
    for (var i = 0; i < ps.length; i++) {
      var p = ps[i]; if (!p) continue;
      if (Array.prototype.some.call(p.buttons, function (x) { return x.pressed; }) || Array.prototype.some.call(p.axes.slice(0, 4), function (a) { return Math.abs(a) > 0.6; })) { leave(); return; }
    }
  }, 120);

  // ------------------------------------------------------------ the run
  // W.play('game-id', { styles: { id: { title, chapters: [ {title, say, secs, enter, step, leave, shot} ] } } })
  //   say     a few words, shown once (optional)
  //   secs    how long the chapter lasts; step() returning true ends it sooner
  //   enter   move there (runs in the dark, between fades)
  //   step    (dt, t) every frame before the game reads its controls
  //   shot    (camera, dt, t) every frame just before the game draws
  // A chapter with join: true follows straight on, with no fade.
  W.expose = function (o) { for (var k in o) { var d = Object.getOwnPropertyDescriptor(o, k); Object.defineProperty(W.g, k, d); } return W; };
  W.plays = function (game, runs) { W.game = game; W.runs = runs; };
  W.begin = function () {
    if (W.begun) return;
    var ids = Object.keys(W.runs.styles), id = W.runs.styles[W.styleId] ? W.styleId : ids[Math.floor(Math.random() * ids.length)];
    var st = W.style = W.runs.styles[id]; W.styleId = id;
    W.list = typeof st.chapters === 'function' ? st.chapters() : st.chapters;
    var only = q.has('chapter') ? parseInt(q.get('chapter'), 10) : NaN, from = q.has('from') ? parseInt(q.get('from'), 10) : 0;
    if (Number.isFinite(only) && W.list[only]) W.list = [W.list[only]];
    else if (from > 0 && W.list[from]) W.list = W.list.slice(from);
    W.begun = true;
    W.total = Math.round(W.list.reduce(function (n, c) { return n + (c.secs || 30); }, 0));
    chapter(0);
    tell({ event: 'ready', game: W.game, style: id, seconds: W.total });
    if (hint) setTimeout(function () { hint.style.opacity = 0; }, 5000);
  };
  var moving = false;
  function chapter(i) {
    var next = W.list[i], prev = W.chapter;
    if (!next) {
      moving = true;
      W.fade(0.35, 2.5);
      setTimeout(function () { W.release(); W.ended = true; tell({ event: 'ended' }); }, 2600);
      return;
    }
    function go() {
      if (prev && prev.leave) prev.leave();
      if (!next.join) W.release();
      W.chapter = next; W.chapterIndex = i; W.chapterTime = 0; W.shotTime = 0; moving = false;
      if (next.enter) next.enter();
      if (next.say) W.say(next.say, 4.5);
      if (i > 0) tell({ event: 'chapter', title: next.title || '' }); else setTimeout(function () { tell({ event: 'chapter', title: next.title || '' }); }, 0);
    }
    if (!prev) { go(); W.fade(0, 1.4); }
    else if (next.join) go();
    else { moving = true; W.cut(go); }
  }
  W.next = function () { if (!moving) chapter(W.chapterIndex + 1); };
  function drive(dt) {
    W.time += dt; W.chapterTime += dt;
    for (var i = taps.length - 1; i >= 0; i--) {
      if ((taps[i].t -= dt) <= 0) { var t = taps.splice(i, 1)[0]; if (t.k) W.key(t.k, false); else W.press(t.i, 0); }
    }
    picture(dt);
    var c = W.chapter;
    if (!c) return;
    var done = c.step ? c.step(dt, W.chapterTime) : false;
    if (!moving && (done === true || W.chapterTime >= (c.secs || 30))) W.next();
  }
  // Called by the game just before it draws.
  W.shoot = function (camera, dt) {
    var c = W.chapter;
    if (c && c.shot) c.shot(camera, dt === undefined ? W.dt : dt, W.chapterTime);
  };
})();
