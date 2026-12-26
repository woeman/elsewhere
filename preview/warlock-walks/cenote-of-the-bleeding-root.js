// The Commuter in the cenote: down the black path under the roots, up the stairs to the burning scroll, and face to face with the heart.
if (window.Walk) Walk.route = function (Walk, R) {
  var S = R.STATE;
  // the cracks in the roots burn as brightly as they do beside the shrine
  function C(o) { var n = o.enter; o.enter = function (K) { S.beastSmack.active = false; S.summonTimer = 0; if (n) n(K); }; o.each = function () { S.rootProximityGlow = o.glow || 1.7; }; return Walk.chapter(o); }
  var path = C({ first: 1, title: 'Cenote of the Bleeding Root', say: 'Cenote of the Bleeding Root', start: [0, 46], face: 0, pace: 1.5, walk: [[0, -12]],
    shots: [
      { secs: 14, back: [5, 7], side: 0.8, up: [1.0, 1.4], aim: [6, [2.4, 3.6]], fov: 62 },
      { secs: 14, at: [1.7, 25.4, 0.6], to: [1.5, 23, 1.0], look: R.HEART_POS, mix: 0.5, fov: 60 },
      { secs: 15, back: [4.4, 5.4], side: -0.9, up: [0.5, 0.9], aim: [6, [4, 6]], fov: 66 } ] });
  var shrine = C({ title: 'The shrine', start: [0, -1], face: 0, pace: 1.2, walk: [[0, -12], { p: [0, -23.4], wait: 2 }, { cast: true }, { wait: 40 }],
    shots: [
      { secs: 14, back: [5, 7], up: [0.7, 1.2], aim: [6, [4, 6]], fov: 64 },
      { secs: 11, at: [3.2, -29.0, 1.4], to: [2.2, -29.8, 1.8], fov: 54 },
      { secs: 14, back: [4, 11], side: [0, 0], up: [1, 3.4], aim: [10, [7, 10]], fov: 66 } ] });
  var heart = C({ title: 'The heart', start: [2.6, -24.5], face: [2.2, -31], pace: 0.8, walk: [{ p: [2.2, -30.2], wait: 1.5, look: [0, -56] }, { do: function () { R.offering(); }, wait: 2 }, { cast: true }, { wait: 40 }],
    shots: [
      { secs: 13, back: [3.4, 3.6], side: -0.7, up: [1.0, 0.8], aim: [6, [4, 6.4]], fov: 66, low: 0.25 },
      { secs: 11, turn: [-60, -28], round: [3.2, 3.8], high: [0.8, 0.5], aim: [1, [1.4, 2.6]], fov: 60 },
      { secs: 15, back: [3, 9], side: [0.6, 0], up: [0.7, 2.4], aim: [10, [9, 10]], fov: [60, 66], low: 0.25 } ] });
  var far1 = C({ first: 1, title: 'Cenote of the Bleeding Root', say: 'Cenote of the Bleeding Root', start: [0, 24], face: 0, pace: 1.3, walk: [[0, -12]],
    shots: [ { secs: 21, at: [0.8, 31, 0.8], to: [0.6, 29, 1.4], look: [0, -40, 0, 18], mix: 0.8, fov: [60, 54], linear: 1 } ] });
  var far2 = C({ title: 'The shrine', start: [0, -12], face: 0, pace: 0.9, walk: [{ p: [0, -23.4], wait: 1 }, { cast: true }, { wait: 40 }],
    shots: [ { secs: 21, at: [-0.9, -3, 0.5], to: [-0.6, -5, 0.8], look: [0, -56, 0, 34], mix: [0.62, 0.8], fov: 64, linear: 1 } ] });
  var near1 = C({ first: 1, title: 'Cenote of the Bleeding Root', say: 'Cenote of the Bleeding Root', start: [0, 30], face: 0, pace: 1.6, walk: [[0, -12]],
    shots: [ { secs: 21, back: [3.6, 5], side: 0.9, up: [1.5, 1.0], aim: [6, [1.6, 4]], fov: 58 } ] });
  var near2 = C({ title: 'The shrine', start: [0, -4], face: 0, pace: 1.2, walk: [[0, -12], { p: [0, -23.4], wait: 2 }, { cast: true }, { wait: 40 }],
    shots: [ { secs: 21, back: [4.2, 6], side: -0.8, up: [0.9, 1.6], aim: [6, [3, 7]], fov: 62 } ] });
  return { long: { title: 'The long walk', chapters: [path, shrine, heart] },
    wide: { title: 'From far off', chapters: [far1, far2] }, wander: { title: 'At his heels', chapters: [near1, near2] } };
};
