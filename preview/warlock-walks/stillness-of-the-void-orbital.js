// The Commuter goes round five tiny worlds, with a black sun in the middle of them.
// Places are given as degrees round the path (90 is the start side, 0 the top, then down the far
// side), a little sideways step, and a height.
if (window.Walk) Walk.route = function (Walk, R) {
  function at(deg, side, high) { var t = deg * Math.PI / 180, y = Math.cos(t), z = Math.sin(t); return [0.08 * Math.sin(y * 5 + z * 4) + (side || 0), y, z, high || 0]; }
  function road(a, b) { var l = []; for (var d = a; a > b ? d > b : d < b; d += a > b ? -7 : 7) l.push({ p: at(d), near: 2.6 }); l.push({ p: at(b) }); return l; }
  function world(o) {
    var from = o.from, to = o.to;
    o.enter = function (K) { R.clock(o.clock); R.drift = o.drift === undefined ? 0.12 : o.drift; R.land(o.world); K.place(at(from), at(from + (to < from ? -6 : 6))); };
    o.walk = road(from + (to < from ? -8 : 8), to).concat(o.then || []);
    return Walk.chapter(o);
  }
  var reliquary = function (first) { return world({ first: first, world: 0, clock: 5.2, title: 'Stillness of the Void', say: first ? 'Stillness of the Void' : '', from: 52, to: -62, pace: 1.5, then: [{ wait: 30 }],
    shots: [
      { secs: 12, turn: [70, 40], round: [7, 7.5], high: [1.6, 1.8], fov: 48 },
      { secs: 14, back: [4.2, 5.2], side: 0.7, up: [1.7, 2.1], aim: [5, 1.0], fov: 56 },
      { secs: 16, turn: [60, 10], round: [9, 30], high: [3, 13], fov: 50, aim: [0, [1, -3]] } ] }); };
  var ossuary = world({ world: 1, clock: 28.6, title: 'The bell', from: 40, to: -75, pace: 1.5, then: [{ wait: 30 }],
    shots: [
      { secs: 14, turn: [-60, -20], round: [34, 24], high: [16, 9], fov: 44, aim: [0, -2] },
      { secs: 14, turn: [172, 150], round: 4.6, high: [1.0, 1.6], fov: 46 },
      { secs: 14, back: 5, side: -0.9, up: [2.4, 1.2], aim: [5, 1.2], fov: 58 } ] });
  var geode = world({ world: 2, clock: 54.6, title: 'The geode', from: 40, to: -80, pace: 1.6, then: [{ wait: 30 }],
    shots: [
      { secs: 14, back: [3.4, 4.4], side: 1.1, up: [0.7, 1.9], aim: [4, 1.6], fov: 54 },
      { secs: 14, at: at(-34, 0.14, 1.4), fov: 42 },
      { secs: 14, turn: [100, 40], round: [12, 26], high: [4, 10], fov: 50, aim: [0, -1] } ] });
  var sanctum = world({ world: 3, clock: 0.8, title: 'The astrolabe', from: 44, to: -70, pace: 1.5, then: [{ wait: 30 }],
    shots: [
      { secs: 13, at: at(4, -0.16, 0.6), fov: 50, aim: [0, 1.8] },
      { secs: 14, turn: [-90, -40], round: [6, 5], high: [1.2, 2.2], fov: 52, aim: [1, 1.5] },
      { secs: 15, back: [6, 26], up: [2, 11], fov: 54, aim: [2, 0] } ] });
  var crucible = world({ world: 4, clock: 23.6, title: 'The crucible', from: 36, to: -34, pace: 1.4, then: [{ wait: 1.6 }, { cast: true, wait: 3.6 }, { wait: 40 }],
    shots: [
      { secs: 14, back: 4.6, side: 1, up: [1.4, 1.0], aim: [4, [1.4, 3]], fov: 58 },
      { secs: 14, turn: [170, 200], round: [4.4, 5.4], high: [0.8, 1.2], fov: 48 },
      { secs: 18, turn: [150, 60], round: [6, 60], high: [1.6, 26], fov: 46, aim: [0, [1.2, -6]] } ] });
  return {
    long: { title: 'Round five small worlds', chapters: [reliquary(1), ossuary, geode, sanctum, crucible] },
    wide: { title: 'From far off', chapters: [
      world({ first: 1, say: 'Stillness of the Void', world: 1, clock: 28.6, title: 'The bell', from: 40, to: -30, pace: 1.4, then: [{ wait: 30 }], shots: [ { secs: 21, turn: [-62, -30], round: [36, 27], high: [17, 9], fov: 44, aim: [0, -2], linear: 1 } ] }),
      world({ world: 4, clock: 23.6, title: 'The crucible', from: 36, to: -20, pace: 1.4, then: [{ wait: 30 }], shots: [ { secs: 21, turn: [130, 70], round: [26, 58], high: [8, 24], fov: 46, aim: [0, [0, -6]], linear: 1 } ] }) ] },
    wander: { title: 'At his heels', chapters: [
      world({ first: 1, say: 'Stillness of the Void', world: 2, clock: 54.6, title: 'The geode', from: 40, to: -50, pace: 1.6, then: [{ wait: 30 }], shots: [ { secs: 21, back: [3.8, 5], side: 1, up: [1.1, 2.1], aim: [4, 1.3], fov: 56 } ] }),
      world({ world: 3, clock: 0.8, title: 'The astrolabe', from: 8, to: -78, pace: 1.5, then: [{ wait: 30 }], shots: [ { secs: 21, back: [4.4, 6], side: -0.9, up: [2.4, 1.6], aim: [5, 1.2], fov: 58 } ] }) ] }
  };
};
