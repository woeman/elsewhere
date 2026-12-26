// The Commuter's walk through Sepia Gloaming: the orchid grove, the tar viaduct and its seal,
// the belfry, the abbey where the monolith comes up through the floor, and the stones in the sky.
if (window.Walk) Walk.route = function (Walk, R) {
  var A = R.appState, S = R.seraphState, W = window.Watch;
  // The antlered seraph keeps its distance unless a chapter asks for it, and each archway he
  // passes tints the world for a moment only.
  var seraph = 'away';
  function calm() {
    A.comboTimer = Math.min(A.comboTimer, 1.2);
    if (seraph === 'away') { S.group.visible = false; S.mode = 'orbit'; S.modeTimer = 9; S.pos.set(0, -300, 0); if (S.aimLine) S.aimLine.visible = false; S.smokePuffs.forEach(function (p) { p.mesh.visible = false; }); }
    else { S.group.visible = true; S.mode = 'still'; S.modeTimer = 9; if (S.aimLine) S.aimLine.visible = false; if (seraph.at) S.pos.set(seraph.at[0], R.terrain(seraph.at[0], seraph.at[1]) + seraph.at[2], seraph.at[1]); }
  }
  function C(o) { var e = o.each, n = o.enter; o.each = function (dt, t) { calm(); if (e) e(dt, t); }; o.enter = function () { seraph = o.seraph ? { at: o.seraph } : 'away'; if (A.themeIndex !== (o.theme || 0)) R.applyTheme(o.theme || 0); A.comboTimer = 0; A.gateSurge = 0; if (n) n(); calm(); }; return Walk.chapter(o); }

  var grove = function (first) { return C({ first: first, title: 'Sepia Gloaming', say: first ? 'Sepia Gloaming' : '', start: [0.5, 20.5], face: -10, pace: 1.35,
    walk: [[-2, 13], [-5, 5], [-8, -4], [-13, -13], [-15, -22], [-16.5, -33], { p: [-16, -43.5], wait: 30, look: [-16, -62] }],
    shots: [
      { secs: 8, at: [-9.5, 9, 0.9], to: [-9.3, 8.4, 0.8], fov: 40, lag: 3 },
      { secs: 18, back: [3.6, 4.6], side: 1.0, up: 1.75, aim: [5, 1.5], fov: 48 },
      { secs: 12, turn: [205, 150], round: [5.2, 4.2], high: [0.7, 1.3], fov: 42, aim: [0, 1.1] },
      { secs: 14, back: [5, 9], side: -1.2, up: [1.2, 3.4], aim: [6, [1.6, 3.4]], fov: 50 } ] }); };

  var viaduct = C({ title: 'The tar viaduct', start: [6.5, -26], face: 90, pace: 1.1,
    walk: [[14, -26], { p: [21.6, -26], wait: 1.0, look: [24, -26] }, { cast: function () { R.sever(0); } }, { wait: 1.5, look: -24 }, [23.4, -24.6], [29, -26], [38, -26], [46, -23], { p: [54, -17], wait: 40 }],
    shots: [
      { secs: 12, at: [22, -13, 3.5], to: [19, -14, 2.4], fov: 40 },
      { secs: 9, back: 4.4, side: 0.8, up: 1.9, aim: [5, 1.6], fov: 46 },
      { secs: 9, turn: [128, 160], round: 4.4, high: [1.0, 1.4], fov: 44 },
      { secs: 15, back: [5, 7.5], side: -1.3, up: [1.5, 2.6], aim: [6, [2.0, 3.6]], fov: 56 } ] });

  var belfry = C({ title: 'The belfry', theme: 2, seraph: [-70, 12, 19], start: [-35, 48], face: [-48, 34], pace: 1.5,
    walk: [[-39, 44], { p: [-43.4, 40.4], wait: 1.5, look: [-48, 34] }, { cast: function () { R.toll(); } }, { wait: 2, look: [-70, 12] }, [-41, 32], [-40, 24], [-47, 18], { p: [-56, 15], wait: 40, look: [-70, 12] }],
    shots: [
      { secs: 11, back: [9, 5.5], side: 1.6, up: [0.7, 1.5], aim: [7, [9, 5]], fov: 62 },
      { secs: 10, turn: [160, 120], round: 4.6, high: 1.1, fov: 44 },
      { secs: 12, back: 5, side: 1.6, up: 0.6, aim: [6, [3, 6]], fov: 62 },
      { secs: 14, back: [5, 7.5], side: -1.4, up: 1.4, aim: [6, 3.5], fov: 54 } ] });

  var abbey = C({ title: 'The abbey', theme: 0, start: [-16, -49.2, 3.2], face: 0, pace: 0.9,
    enter: function () { R.sever(0); R.sever(1); },
    each: function (dt, t) { if (t > 13 && A.sealsAwakened < 3) R.sever(2); },
    walk: [{ p: [-16, -54], wait: 60, look: [-16, -62] }],
    shots: [
      { secs: 13, at: [-17.2, -43.4, 0, 4.4], to: [-16.5, -45, 0, 4.9], fov: 56, look: [-16, -62, 9], mix: [0.75, 0.5] },
      { secs: 11, back: [4.5, 6.5], side: 0.7, up: [0.7, 1.1], aim: [6, [3, 5]], fov: 62 },
      { secs: 14, turn: [150, 195], round: [4.4, 5.6], high: [0.6, 0.3], aim: [0, [1.3, 2.6]], fov: 56 } ] });

  var P = R.solidPodiums3D;
  function pod(i, dx, dz) { return [P[i].x + (dx || 0), P[i].z + (dz || 0), P[i].topY]; }
  var sky = C({ title: 'Above the trees', theme: 1, start: pod(51, 2, 3), face: [P[55].x, P[55].z], pace: 1.3,
    walk: [{ p: pod(51, -1, 0), wait: 2 }, { leap: pod(55) }, { wait: 1.2, look: pod(63) }, { leap: pod(56) }, { leap: pod(63) }, { wait: 1.5 }, { leap: pod(64) }, { leap: pod(68) }, { wait: 40, look: pod(72) }],
    shots: [
      { secs: 12, back: [4.5, 8], side: 1.5, up: [1.4, 3], aim: [5, 1.0], fov: 52, free: 1 },
      { secs: 14, turn: [70, 130], round: [16, 12], high: [5, 2], fov: 52, free: 1, lag: 2.5 },
      { secs: 16, turn: [195, 150], round: [7, 13], high: [1, 6], fov: 54, free: 1, lag: 3 } ] });

  // wide: the camera stands still and he is small in it
  var far1 = C({ first: 1, title: 'Sepia Gloaming', say: 'Sepia Gloaming', start: [-1.4, 14.5], face: [-5, 5], pace: 1.4, walk: [[-5, 5], [-8, -4], [-13, -13], { p: [-15, -22], wait: 30 }],
    shots: [ { secs: 20, at: [1.2, 21.5, 1.1], to: [0.8, 20.6, 1.5], look: [-14, -22, 7], mix: 0.7, fov: 40, linear: 1 } ] });
  var far2 = C({ title: 'The abbey', theme: 1, start: [-16, -49.2, 3.2], face: 0, pace: 0.75, enter: function () { R.sever(0); R.sever(1); R.sever(2); }, walk: [{ p: [-16, -54.5], wait: 40, look: [-16, -62] }],
    shots: [ { secs: 21, at: [-15.2, -42.6, 0, 4.7], to: [-15.6, -44.4, 0, 4.4], look: [-16, -64, 10], mix: 0.85, fov: 58, linear: 1 } ] });
  // wander: close behind him, other light
  var near1 = C({ first: 1, title: 'Sepia Gloaming', say: 'Sepia Gloaming', theme: 1, start: [-14.4, -20], face: [-13, -13], pace: 1.5, walk: [[-13, -13], [-8, -4], [-5, 5], [-2, 13], [0.5, 22], { p: [2, 34], wait: 30 }],
    shots: [
      { secs: 22, back: [3.0, 4.2], side: 0.9, up: [1.1, 1.8], aim: [6, 1.6], fov: 52 },
      { secs: 20, back: [3.4, 5], side: -1, up: [0.6, 1.0], aim: [6, [1.8, 2.8]], fov: 56 } ] });

  return {
    long: { title: 'The long walk', chapters: [grove(1), viaduct, belfry, abbey, sky] },
    wide: { title: 'From far off', chapters: [far1, far2] },
    wander: { title: 'At his heels', chapters: [near1] }
  };
};
