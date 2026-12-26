// The Commuter under the pale peak: through the meadow, and up to the altar and
// its scroll. The peak is behind him in every picture.
if (window.Walk) Walk.route = function (Walk, R) {
  var U = R.sharedUniforms;
  function C(o) { var n = o.enter; o.enter = function (K) { U.uSpectral.value = o.glow || 1.05; if (n) n(K); }; return Walk.chapter(o); }
  var PEAK = [0, -1850, 0, 1500];
  var meadow = C({ first: 1, title: 'Cathedral of the Pale Peak', say: 'Cathedral of the Pale Peak', start: [4, 158], face: 0, pace: 1.6, walk: [[2, 120], [1, 66]],
    shots: [
      { secs: 15, back: [6, 7], side: 0.8, up: [1.3, 1.7], aim: [6, [7.4, 8.4]], fov: 78 },
      { secs: 14, at: [5.0, 129.5, 2.1], to: [4.6, 126.5, 2.6], look: PEAK, mix: 0.7, fov: 76 },
      { secs: 16, back: [6, 28], side: [-0.8, 0], up: [1.4, 3.2], aim: [10, [9.4, 22]], fov: 78 } ] });
  var altar = C({ title: 'The altar', glow: 1.5, start: [0, 66], face: 0, pace: 1.0, walk: [[0, 55], { p: [0, 46.4], wait: 1.5 }, { cast: true }, { wait: 40 }],
    shots: [
      { secs: 14, back: [5, 6], side: -0.8, up: [1.2, 1.3], aim: [6, [6, 7.4]], fov: 76 },
      { secs: 12, at: [4.6, 55, 1.7], to: [4.0, 53.4, 2.4], look: PEAK, mix: 0.62, fov: 74 },
      { secs: 16, back: [6, 38], side: [0, 2], up: [0.9, 4.2], aim: [14, [10.5, 29]], fov: 78 } ] });
  var across = C({ title: 'Across the meadow', glow: 1.95, start: [-46, 150], face: [-34, 118], pace: 1.7, walk: [[-34, 118], [-22, 92], [-12, 62]],
    shots: [
      { secs: 14, at: [-47.2, 158, 1.9], to: [-45.6, 154, 2.6], look: PEAK, mix: 0.72, fov: 78 },
      { secs: 13, back: [5.6, 6.6], side: -1.1, up: [1.3, 1.6], aim: [6, [7, 8.4]], fov: 78 },
      { secs: 15, back: [8, 34], side: [1, 4], up: [1.6, 4], aim: [12, [11, 26]], fov: 78 } ] });
  var far1 = C({ first: 1, title: 'Cathedral of the Pale Peak', say: 'Cathedral of the Pale Peak', glow: 1.3, start: [0.6, 132], face: 0, pace: 1.6, walk: [[0, 60]],
    shots: [ { secs: 21, at: [2.4, 144, 1.7], to: [2.0, 141, 2.2], look: PEAK, mix: 0.9, fov: 76, linear: 1 } ] });
  var far2 = C({ title: 'The altar', glow: 1.9, start: [0.4, 61], face: 0, pace: 0.9, walk: [{ p: [0, 46.4], wait: 1.5 }, { cast: true }, { wait: 40 }],
    shots: [ { secs: 21, at: [2.6, 76, 1.8], to: [2.2, 73, 2.6], look: PEAK, mix: 0.74, fov: 76, linear: 1 } ] });
  var near1 = C({ first: 1, title: 'Cathedral of the Pale Peak', say: 'Cathedral of the Pale Peak', glow: 1.9, start: [-20, 120], face: [-6, 80], pace: 1.7, walk: [[-12, 78], [-12, 34], [-8, -10]],
    shots: [ { secs: 21, back: [3.8, 5.2], side: 0.9, up: [1.5, 1.3], aim: [6, [6, 7.8]], fov: 74 } ] });
  var near2 = C({ title: 'The altar', glow: 1.2, start: [0, 66], face: 0, pace: 1.3, walk: [[0, 55], { p: [0, 46.4], wait: 1 }, { cast: true }, { wait: 40 }],
    shots: [ { secs: 21, back: [4.4, 6.5], side: -0.8, up: [1.1, 1.5], aim: [6, [5, 8]], fov: 74 } ] });
  return { long: { title: 'The long walk', chapters: [meadow, across, altar] },
    wide: { title: 'From far off', chapters: [far1, far2] }, wander: { title: 'At his heels', chapters: [near1, near2] } };
};
