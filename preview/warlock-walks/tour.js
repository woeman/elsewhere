/* =====================================================================
   WARLOCK WALKS · the tour
   Plays the realm pages one after another in a full-size frame, with a
   black fade between them, and takes each away before the next is loaded.

     ?watch=1            the tour plays itself
     &style=long|wide|wander
     &tv=1               inside the TV channel: nothing on top
     &chapter=<n>        only that realm (from 0)   &from=<n>  start there
     &seed=<n>           the same choices every time

   It speaks to the channel exactly as one watch.js page does: 'ready' once,
   with the length of the whole tour, a 'chapter' for each new place, 'ended'
   once at the very end, and 'failed' only if no realm would run at all.
   ===================================================================== */
(function () {
  'use strict';
  var CHANNEL = 'https://woeman.github.io';
  var NAMES = {
    'sepia-gloaming-v2': 'Sepia Gloaming',
    'blackreach-sunken-mycelium': 'Blackreach',
    'stillness-of-the-void-orbital': 'Stillness of the Void',
    'cathedral-of-the-pale-peak': 'Cathedral of the Pale Peak',
    'cenote-of-the-bleeding-root': 'Cenote of the Bleeding Root'
  };
  // Each stop is [realm, seconds].
  var TOURS = {
    long: { title: 'The long walk', stops: [] },
    wide: { title: 'From far off', stops: [] },
    wander: { title: 'At his heels', stops: [] }
  };
  // STOPS (written by build.mjs from the realms' own routes)
  TOURS.long.stops = [['sepia-gloaming-v2', 224], ['blackreach-sunken-mycelium', 214], ['stillness-of-the-void-orbital', 214], ['cathedral-of-the-pale-peak', 129], ['cenote-of-the-bleeding-root', 121]];
  TOURS.wide.stops = [['sepia-gloaming-v2', 41], ['blackreach-sunken-mycelium', 42], ['stillness-of-the-void-orbital', 42], ['cathedral-of-the-pale-peak', 42], ['cenote-of-the-bleeding-root', 42]];
  TOURS.wander.stops = [['sepia-gloaming-v2', 42], ['blackreach-sunken-mycelium', 42], ['stillness-of-the-void-orbital', 42], ['cathedral-of-the-pale-peak', 42], ['cenote-of-the-bleeding-root', 42]];
  // END STOPS

  var q = new URLSearchParams(location.search), tv = q.get('tv') === '1';
  var stage = document.getElementById('stage'), cover = document.getElementById('cover');
  if (!q.has('watch') || q.get('watch') === '0') { landing(); return; }
  document.documentElement.classList.add('watching');

  var ids = Object.keys(TOURS), style = TOURS[q.get('style')] ? q.get('style') : ids[Math.floor(Math.random() * ids.length)];
  var stops = TOURS[style].stops.slice(), only = parseInt(q.get('chapter'), 10), from = parseInt(q.get('from'), 10);
  if (stops[only]) stops = [stops[only]]; else if (from > 0 && stops[from]) stops = stops.slice(from);
  var total = stops.reduce(function (n, s) { return n + s[1]; }, 0);
  var T = window.Tour = { style: style, stops: stops, total: total, at: -1, frame: null, paused: false, told: false, ended: false, played: 0, onmessage: null };
  var ready = false, moving = false, waited = 0;

  function same(o) { return o === CHANNEL || (o === location.origin && o !== 'null'); }
  function tell(msg) {
    msg.app = 'watch';
    if (T.onmessage) T.onmessage(msg);
    if (window.parent === window) return;
    var up = '';
    try { up = (location.ancestorOrigins && location.ancestorOrigins[0]) || new URL(document.referrer).origin; } catch (e) { /* unknown */ }
    try { window.parent.postMessage(msg, same(up) ? up : CHANNEL); } catch (e) { /* no channel */ }
  }
  function pass(what) { if (T.frame && T.frame.contentWindow) T.frame.contentWindow.postMessage({ app: 'watch', do: what }, location.origin); }

  function clear() {                                   // give the picture memory back before the next realm
    var f = T.frame; T.frame = null; if (!f) return;
    try {
      f.contentDocument.querySelectorAll('canvas').forEach(function (c) {
        var gl = c.getContext('webgl2') || c.getContext('webgl'), x = gl && gl.getExtension('WEBGL_lose_context'); if (x) x.loseContext();
      });
    } catch (e) { /* it goes with the frame */ }
    f.remove();
  }
  function next() {
    T.at++; ready = false; moving = false; waited = 0;
    var s = stops[T.at];
    if (!s) { finish(); return; }
    var f = document.createElement('iframe'), u = new URLSearchParams({ watch: '1', tv: '1', style: style });
    if (q.has('seed')) u.set('seed', q.get('seed'));
    if (q.has('fine')) u.set('fine', q.get('fine'));
    f.title = NAMES[s[0]]; f.tabIndex = -1; f.src = s[0] + '.html?' + u;
    T.frame = f; stage.appendChild(f);
  }
  function onward(secs) {                              // fade to black, take this one away, load the next
    if (moving || T.ended) return; moving = true;
    if (T.at >= stops.length - 1 && ready) { finish(); return; }          // the last picture stays up
    cover.style.opacity = 1;
    setTimeout(function () { clear(); next(); }, secs * 1000);
  }
  function finish() {
    if (T.ended) return; T.ended = true;
    if (T.played) tell({ event: 'ended' }); else tell({ event: 'failed', reason: 'no realm would run' });
  }

  addEventListener('message', function (e) {
    var m = e.data; if (!m || m.app !== 'watch') return;
    if (T.frame && e.source === T.frame.contentWindow) {
      if (e.origin !== location.origin || moving || T.ended) return;
      if (m.event === 'ready') {
        ready = true; T.played++; waited = 0; cover.style.opacity = 0;
        if (T.paused) pass('pause');
        if (!T.told) { T.told = true; tell({ event: 'ready', game: 'warlock-walks', style: style, seconds: total }); }
      } else if (m.event === 'chapter') tell({ event: 'chapter', title: m.title || NAMES[stops[T.at][0]] });
      else if (m.event === 'ended') onward(1.1);
      else if (m.event === 'failed') { console.warn('[tour] ' + stops[T.at][0] + ': ' + m.reason); if (!ready) moving = false; onward(ready ? 1.1 : 0.05); }
      return;
    }
    if (e.source === window.parent && window.parent !== window && same(e.origin)) {
      if (m.do === 'pause') { T.paused = true; pass('pause'); }
      if (m.do === 'play') { T.paused = false; pass('play'); }
    }
  });
  // A realm that never starts, or never ends, doesn't stop the tour.
  setInterval(function () {
    if (T.paused || T.ended || moving || document.hidden || !stops[T.at]) return;
    if (++waited > (ready ? stops[T.at][1] * 4 + 60 : 50)) { console.warn('[tour] moving on from ' + stops[T.at][0]); onward(0.6); }
  }, 1000);

  if (!tv) {
    var hint = document.createElement('div'); hint.id = 'hint'; hint.textContent = 'Any key to play'; document.body.appendChild(hint);
    setTimeout(function () { hint.style.opacity = 0; }, 6000);
    var leave = function () { var s = stops[Math.max(0, Math.min(T.at, stops.length - 1))]; location.replace(s[0] + '.html?warlock=1'); };
    addEventListener('pointerdown', leave);
    addEventListener('keydown', function (e) { if (e.metaKey || e.ctrlKey || e.altKey || /^(Meta|Control|Alt|Shift|F\d+|PrintScreen)/.test(e.key || '')) return; leave(); });
    setInterval(function () {
      var ps = navigator.getGamepads ? navigator.getGamepads() : [];
      for (var i = 0; i < ps.length; i++) if (ps[i] && Array.prototype.some.call(ps[i].buttons, function (b) { return b.pressed; })) { leave(); return; }
    }, 150);
  }
  next();

  function landing() {
    var t = document.getElementById('tours'), r = document.getElementById('realms'), k;
    function row(list, a, b) { var li = document.createElement('li'); [a, b].forEach(function (x) { if (!x) return; var l = document.createElement('a'); l.textContent = x[0]; l.href = x[1]; li.appendChild(l); }); list.appendChild(li); }
    for (k in TOURS) row(t, [TOURS[k].title, '?watch=1&style=' + k]);
    for (k in NAMES) row(r, [NAMES[k], k + '.html?warlock=1'], ['watch', k + '.html?watch=1&style=long']);
  }
})();
