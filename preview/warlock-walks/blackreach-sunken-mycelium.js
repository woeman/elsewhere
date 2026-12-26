// The Commuter in Blackreach: over the chasm, into the silent city, across the mirror lake on
// his bare feet, along the causeway to the tower, and over the glass bridge under the roof.
if (window.Walk) Walk.route = function (Walk, R) {
  function C(o) { var n = o.enter; o.enter = function (K) { R.veil(o.veil || 0); R.game.comboTimer = 0; if (n) n(K); }; return Walk.chapter(o); }
  var chasm = function (first) { return C({ first: first, title: 'Blackreach', say: first ? 'Blackreach' : '', start: [74, -12, 20], face: -90, pace: 1.7, walk: [[-34, -12]],
    shots: [
      { secs: 14, back: [4.6, 6], side: 1.0, up: [1.8, 2.2], aim: [6, [1.6, 3]], fov: 54 },
      { secs: 12, at: [18, -9.4, 0, 14.9], fov: [40, 56] },
      { secs: 13, turn: [165, 140], round: 4.8, high: [0.8, 1.4], fov: 46 },
      { secs: 12, back: [5, 12], up: [0.8, 5], aim: [8, [5, 5]], fov: 62 } ] }); };
  var city = C({ title: 'The silent city', veil: 1, start: [-44, -12, 19], face: -90, pace: 1.5, walk: [[-58, -12], { p: [-94, -12], wait: 1 }, { cast: function () { R.ring(); } }, { wait: 40 }],
    shots: [
      { secs: 12, back: [6, 5], up: [0.8, 1.4], aim: [6, [7, 3]], fov: 64 },
      { secs: 11, at: [-90, -7, 0, 16.6], fov: [46, 56] },
      { secs: 12, back: 5, side: -0.8, up: [1.5, 0.9], aim: [6, [2, 6]], fov: 62 },
      { secs: 9, turn: [170, 110], round: [5, 7], high: [1, 2.4], fov: 52, aim: [0, 1.6] } ] });
  var lake = C({ title: 'The mirror lake', veil: 2, start: [40, 62], face: [20, 80], pace: 3.7, walk: [{ p: [20, 82], near: 5 }, { p: [-6, 100], near: 5 }, { p: [-36, 112], near: 5 }, { p: [-60, 132], near: 5 }, { p: [-78, 165], near: 5 }, { p: [-90, 205] }],
    shots: [
      { secs: 14, back: [5, 7], side: 1, up: [1.4, 1.8], aim: [6, 1.6], fov: 56 },
      { secs: 12, turn: [120, 60], round: 6, high: [0.5, 1.6], fov: 50 },
      { secs: 14, back: [8, 16], up: [2, 7], aim: [8, 2], fov: 60 } ] });
  var tower = C({ title: 'The causeway', veil: 3, start: [-109, 130, 6], face: [-134, 168], pace: 1.25, walk: [[-131, 162], { p: [-134, 166], wait: 40 }],
    shots: [
      { secs: 12, back: [5, 7], side: -1, up: [1.0, 1.6], aim: [6, [3, 6]], fov: 60 },
      { secs: 14, at: [-98, 112, 0, 10.5], to: [-104, 122, 0, 8.2], aim: [0, 9], fov: 58, free: 1 },
      { secs: 14, turn: [150, 200], round: 4.6, high: [0.8, 1.2], fov: 48 } ] });
  var glass = C({ title: 'The glass bridge', veil: 0, start: [-3.2, -18, 160], face: [-31, 6], pace: 1.1, walk: [{ p: [-33, 7.6], wait: 40 }],
    shots: [
      { secs: 13, back: [4.4, 5.4], side: 0.8, up: [2.6, 4.2], aim: [3, [0.6, -3]], fov: 60 },
      { secs: 10, turn: [165, 190], round: 4.4, high: 0.7, fov: 50 },
      { secs: 16, turn: [-70, -30], round: [9, 20], high: [3, 9], fov: 54, free: 1 } ] });
  // wide: the camera stands still, and he goes off into it
  var far1 = C({ first: 1, title: 'Blackreach', say: 'Blackreach', start: [64, -12, 20], face: -90, pace: 1.8, walk: [[-34, -12]],
    shots: [ { secs: 21, at: [70, -13.6, 0, 19.6], to: [67, -13.2, 0, 19.2], fov: [44, 38], look: [-60, -12, 0, 34], mix: 0.72, linear: 1 } ] });
  var far2 = C({ title: 'The causeway', veil: 3, start: [-109, 130, 6], face: [-134, 168], pace: 1.4, walk: [[-131, 162], { p: [-134, 166], wait: 40 }],
    shots: [ { secs: 21, at: [-102, 119, 0, 6.6], to: [-98, 112, 0, 10.5], aim: [0, 9], fov: 58, free: 1, linear: 1 } ] });
  // wander: close behind him
  var near1 = C({ first: 1, title: 'Blackreach', say: 'Blackreach', veil: 2, start: [60, -12, 20], face: -90, pace: 1.7, walk: [[-34, -12]],
    shots: [ { secs: 22, back: [3.4, 4.6], side: -0.9, up: [1.2, 1.9], aim: [6, [1.8, 3]], fov: 56 } ] });
  var near2 = C({ title: 'The silent city', veil: 0, start: [-46, -12, 19], face: -90, pace: 1.6, walk: [[-58, -12], [-94, -12]],
    shots: [ { secs: 20, back: [4.4, 3.8], side: 0.8, up: [0.8, 1.2], aim: [6, [4.5, 2.4]], fov: 62 } ] });
  return { long: { title: 'The long walk', chapters: [chasm(1), city, lake, tower, glass] },
    wide: { title: 'From far off', chapters: [far1, far2] }, wander: { title: 'At his heels', chapters: [near1, near2] } };
};
