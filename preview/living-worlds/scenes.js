// The nine places in the preview: ground, sky, light and scenery. Simple stand-ins for the real Unity worlds,
// only there so the creatures have somewhere to be. No creature data in here (that's living.js).
(function () {
  "use strict";
  const { sin, cos, abs, floor, min, max, hypot, sqrt } = Math;
  const hash = (x, z) => { let h = Math.imul(x | 0, 374761393) ^ Math.imul(z | 0, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const ease = t => t * t * (3 - 2 * t), mix = (a, b, t) => a + (b - a) * t;
  const step = (a, b, x) => ease(min(1, max(0, (x - a) / (b - a))));
  function noise(x, z) {
    const a = floor(x), b = floor(z), u = ease(x - a), v = ease(z - b);
    return mix(mix(hash(a, b), hash(a + 1, b), u), mix(hash(a, b + 1), hash(a + 1, b + 1), u), v) * 2 - 1;
  }
  const hills = (x, z) => noise(x, z) * .62 + noise(x * 2.1 + 7, z * 2.1 - 3) * .27 + noise(x * 4.3, z * 4.3 + 11) * .11;
  const road = z => 34 * sin(z / 110) + 14 * sin(z / 47);

  // Scenery, in the same shape lists as the creatures. [parts, how far apart, how likely, size, sink, where it may go]
  const part = (m, s, glow = 0, j = "", at = [0, 0, 0], w = 0) => ({ m, s, glow, j, at, w });
  const PINE = [part("#4a3527", [["c", 0, 0, 0, .28, 2.2, 0, 0]]), part("#2e4a45", [["c", 0, .9, 0, 1.7, 2.6, 0, 0], ["c", 0, 2.2, 0, 1.3, 2.4, 0, 0], ["c", 0, 3.5, 0, .85, 2.2, 0, 0]]), part("#eef4f8", [["c", 0, 1.75, 0, 1.16, 1.78, 0, 0], ["c", 0, 3.05, 0, .88, 1.6, 0, 0], ["c", 0, 4.3, 0, .56, 1.44, 0, 0]])];
  const ROCK = c => [part(c, [["e", 0, .2, 0, 1.3, .8, 1], ["e", .8, .1, .5, .8, .55, .7], ["e", -.7, .05, -.3, .7, .6, .8]])];
  const PUFF = [part("#fff6ee", [["e", 0, 0, 0, 13, 6, 10], ["e", 11, -1.5, 2, 9, 4.5, 8], ["e", -11, -1, -2, 10, 5, 8], ["e", 4, 4, -3, 8, 5.5, 7], ["e", -5, 3.5, 3, 7, 4.5, 6], ["e", 18, -2.5, -1, 6, 3, 5]], .12)];
  const BULB = [part("#3b2f63", [["c", 0, 0, 0, .1, 1.7, 0, 0]]), part("#ff9ec4", [["e", 0, 1.6, 0, .42, .34, .42]], .35), part("#ffe6a8", [["e", 0, 1.9, 0, .13, .13, .13]], 1)];
  const HEATH = [part("#7d4a78", [["e", 0, .1, 0, .8, .42, .7], ["e", .7, .05, .3, .5, .35, .5]]), part("#596b35", [["e", -.6, .05, .1, .6, .36, .6], ["e", .1, .05, -.6, .5, .3, .4]])];
  const TREE = [part("#5a4330", [["c", 0, 0, 0, .35, 4.5, 0, 0]]), part("#6f8a3c", [["e", 0, 4, 0, 2, 1.7, 2], ["e", 1.3, 3.3, .4, 1.4, 1.1, 1.3], ["e", -1.2, 3.4, -.4, 1.4, 1.2, 1.4]])];
  const flag = c => [part("#4b382a", [["c", 0, 0, 0, .09, 6.4, 0, 0]]), part(c, [["f", [0, 5.9, 0], [0, 5.7, -2.4], [0, 4.7, -1.8], [0, 3.9, -2.5], [0, 4, 0]]], 0, "", [0, 0, 0], .6)];
  const CONE = [part("#e8703a", [["c", 0, 0, 0, .24, .8, 0, 0]]), part("#f4ead8", [["e", 0, .34, 0, .165, .07, .165]]), part("#2a2830", [["e", 0, .03, 0, .34, .05, .34]])];
  const LAMP = [part("#3a3f49", [["c", 0, 0, 0, .13, 6, 0, 0]]), part("#ffe2a0", [["e", 0, 5.6, 0, .34, .26, .34]], 1)];
  const SHIP = [part("#d9d4c8", [["e", 0, 9, 0, 2.6, 8.5, 2.6]]), part("#b5472f", [["e", 0, 15.4, 0, 1.35, 2.6, 1.35], ["f", [2.2, 6, 0], [5, .4, 0], [5, 0, 0], [1.5, 2.4, 0]], ["f", [-2.2, 6, 0], [-5, .4, 0], [-5, 0, 0], [-1.5, 2.4, 0]], ["f", [0, 6, 2.2], [0, .4, 5], [0, 0, 5], [0, 2.4, 1.5]], ["f", [0, 6, -2.2], [0, .4, -5], [0, 0, -5], [0, 2.4, -1.5]]]), part("#ffd98a", [["e", 0, 11.5, 2.2, .8, .8, .5]], .8)];

  window.LivingScenes = [
    { id: "wend", world: "wend", name: "The Wend", start: [0, 0], cell: 5, sea: 1, bend: 1600, cruise: 9,
      ground: (x, z, t) => .55 * sin(x * .11 + t * .9) + .45 * sin(z * .16 - t * 1.1 + x * .05) + .2 * sin((x - z) * .31 + t * 1.7),
      tint: () => ["#1c5a68", 1], look: { top: "#3d5f97", rim: "#ffc48f", sun: "#ffdba6", dir: [.5, .2, .75], fog: .0042, sky: "#a9bfe0", low: "#33505c", power: 1.7 },
      props: [[ROCK("#4d4a52"), 70, .35, 3.2, 1]] },
    { id: "pale", world: "pale", name: "The Pale", start: [0, 0], cell: 3, cruise: 9,
      ground: (x, z) => -z * .2 + hills(x / 60, z / 60) * 13 + hills(x / 13, z / 13) * 1.1,
      tint: (x, z, h, s) => s > .75 ? ["#8b93a8", 1] : ["#e9f1f8", 1], look: { top: "#22335f", rim: "#f0b9b4", sun: "#ffdcc0", dir: [-.6, .3, .6], fog: .0062, sky: "#a9b8e6", low: "#8c94b8", power: 1.15 },
      props: [[PINE, 15, .5, 1.5, .3], [ROCK("#6e7488"), 37, .4, 1.3, .2]], clear: 12 },
    { id: "skate", world: "skate", name: "The Orrery", start: [0, 0], cell: 1.2, bend: 34, face: -.42, cruise: 4,
      ground: (x, z) => hills(x / 14, z / 14) * .9, tint: (x, z, h) => [h > 0 ? "#8d6fb0" : "#6a5599", 1],
      look: { top: "#080716", rim: "#2b1c4d", sun: "#ffc9a0", dir: [.45, .5, .6], fog: .002, sky: "#8a7fd0", low: "#4a3566", power: 1.8, stars: 1, hole: 1 },
      props: [[BULB, 5, .45, 1, .05], [ROCK("#51437a"), 9, .4, .5, .1]], clear: 3 },
    { id: "skate-lab", world: "skate-lab", name: "Skate Lab", start: [0, 0], cell: 1.5, cruise: 6,
      ground: (x, z) => 2.3 * step(.35, .8, sin(x / 9) * sin(z / 8 + 1)) - 1.5 * step(.45, .9, -sin(x / 9) * sin(z / 8 + 1)),
      tint: (x, z, h) => [h > 1.9 ? "#c96f4e" : h < -.6 ? "#7fa0a3" : "#b9b1a6", 1], look: { top: "#4f8fb8", rim: "#f6ddb8", sun: "#fff0cf", dir: [.5, .6, -.5], fog: .0045, sky: "#a5bdd4", low: "#6d6258", power: 1.1 },
      props: [[CONE, 13, .4, 1, 0], [LAMP, 31, .8, 1, 0]], clear: 4 },
    { id: "car", world: "car", name: "The Braes", start: [0, 0], cell: 4, cruise: 14, road: 1,
      ground: (x, z) => { const d = abs(x - road(z)); return mix(hills(0, z / 160) * 9, hills(x / 150, z / 150) * 42 + step(60, 330, d) * 60, step(5, 60, d)); },
      tint: (x, z, h) => { const k = noise(x / 21, z / 21) + h / 60; return [k > .55 ? "#8a6a86" : k > 0 ? "#8d8a48" : "#5f7a3c", 1]; },
      look: { top: "#4e6d9c", rim: "#ffd7a0", sun: "#ffd9a0", dir: [-.7, .28, .5], fog: .0024, sky: "#b4c6e4", low: "#66603f", power: 1.6 },
      props: [[HEATH, 9, .5, 1.3, .1], [ROCK("#777470"), 33, .4, 1.4, .2], [PINE.slice(0, 2), 29, .3, 1.7, .3]], ok: (x, z) => abs(x - road(z)) > 8 },
    { id: "horse", world: "horse", name: "The Fray", start: [0, 0], cell: 4, cruise: 10,
      ground: (x, z) => hills(x / 110, z / 110) * 16 + hills(x / 25, z / 25) * 1, tint: (x, z) => [noise(x / 17, z / 17) > .2 ? "#a39a55" : "#7e8a48", 1],
      look: { top: "#4a6a8e", rim: "#f0d3a0", sun: "#ffe0a8", dir: [-.55, .32, -.5], fog: .0036, sky: "#b9cbe0", low: "#5f5a3c", power: 1.6 },
      props: [[flag("#a3352f"), 47, .5, 1, .1], [flag("#2f5a8c"), 53, .5, 1, .1], [TREE, 41, .4, 1.4, .2], [ROCK("#7b776c"), 39, .3, 1, .2]], clear: 10 },
    { id: "dragon", world: "dragon", name: "The Welkin", start: [0, 0], sky: 1, cell: 26, cruise: 22, high: 120,
      ground: (x, z) => hills(x / 170, z / 170) * 45 - 10, tint: (x, z, h) => [h > 6 ? "#fff4ea" : "#dcd6ea", 1],
      look: { top: "#3f6fb4", rim: "#ffdcb4", sun: "#fff0cc", dir: [.6, .4, .5], fog: .0011, sky: "#d4e0f6", low: "#c5b9cf", power: 1.1 },
      props: [[PUFF, 210, .75, 1.6, -95]], drift: 70, clear: 60 },
    { id: "pad", world: "space", name: "The launch pad", start: [0, -34], cell: 4, cruise: 8, flatSea: 1, only: c => !c.sky,
      ground: (x, z) => { const d = hypot(x, z); return max(0, 5 * step(230, 120, d) + hills(x / 60, z / 60) * 5 * step(26, 80, d) * step(230, 160, d)); },
      tint: (x, z, h) => hypot(x, z) < 24 ? ["#a7a39b", 1] : h < .05 ? ["#2f7487", 1] : h < 1.2 ? ["#e0cc98", 1] : ["#7c9a4e", 1],
      look: { top: "#3f78b0", rim: "#fbe3bd", sun: "#fff0d0", dir: [.4, .55, -.6], fog: .0026, sky: "#c4d8ec", low: "#6a6a4c", power: 1.6 },
      props: [[TREE, 23, .35, 1.2, .2], [ROCK("#8b857a"), 31, .3, 1, .2]], ok: (x, z) => { const d = hypot(x, z); return d > 34 && d < 150; }, fixed: [[SHIP, 0, 0, 1.3]] },
    { id: "veil", world: "space", name: "Above the Veil", start: [0, 0], sky: 1, none: 1, cell: 30, cruise: 24, high: 0, only: c => c.sky,
      ground: () => -500, tint: () => ["#000000", 1], look: { top: "#04050f", rim: "#0e1a3c", sun: "#fff2dc", dir: [-.6, .25, .55], fog: .0009, sky: "#7a90d8", low: "#2c4a86", power: 1.3, stars: 1, veil: 1 }, props: [] },
  ];
  window.LivingScenes.hash = hash;
})();
