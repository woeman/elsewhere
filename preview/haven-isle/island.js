// Haven Isle as a small low-poly map: the ground is HavenIsle.Height from the Unity game (itself Will's Gemini island),
// with simple stand-ins for the farm, the jetty and the castle. Island coordinates are three.js coordinates here: x east, z south.
(function () {
  "use strict";
  const T = THREE, { exp, sin, cos, max, min, abs, hypot, sqrt, PI, atan2 } = Math, sq = a => a * a;
  const SS = (a, b, x) => { const t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, lerp = (a, b, t) => a + (b - a) * t;
  const TRAIL = [[1.5, 4.95, -49], [-3.5, 6.25, -62], [-11.5, 8.65, -74], [-17.5, 11.2, -84.5], [-14.5, 13.5, -92], [4.5, 15.7, -97.5], [6.8, 16.95, -103.2], [-1.8, 17.66, -106.2]];
  const TWIN = [[23.2, 21.82, -123.3], [29.2, 24.35, -119.6], [35.4, 27.05, -122.4], [36, 28.72, -128]];
  function seg(px, pz, a, b) { const vx = b[0] - a[0], vz = b[2] - a[2], t = max(0, min(1, ((px - a[0]) * vx + (pz - a[2]) * vz) / (vx * vx + vz * vz))); return [hypot(px - a[0] - vx * t, pz - a[2] - vz * t), t]; }
  function path(list, x, z) { let d = 99, y = 0; for (let i = 0; i < list.length - 1; i++) { const [q, t] = seg(x, z, list[i], list[i + 1]); if (q < d) { d = q; y = lerp(list[i][1], list[i + 1][1], t); } } return [d, y]; }
  const box = (x, z, cx, hx, cz, hz) => hypot(max(0, abs(x - cx) - hx), max(0, abs(z - cz) - hz));
  const creekZ = x => -7.2 + sin((x + 38) * .085) * 3.2;
  function crags(x, z) { const n = [1 - abs(sin(x * .23 + sin(z * .11) * 2.1)), 1 - abs(sin(z * .29 + cos(x * .13) * 1.7)), 1 - abs(sin((x + z) * .41 + 1.3)), 1 - abs(sin((x - z) * .67))]; return n[0] * n[0] * .42 + n[1] * n[1] * .3 + n[2] * n[2] * .16 + n[3] * n[3] * .12; }
  function coast(a) { return 115 + 7.2 * sin(2 * a + .45) + 5.2 * cos(3 * a - .7) + 3.1 * sin(5 * a + 1.1) - 9.5 * exp(-sq((a - PI / 2) * 2.2)) - 8.5 * exp(-sq((abs(a) - 2.94) * 2.5)) + 9 * exp(-sq(a * 2.1)) + 54 * exp(-sq((a + PI / 2) * 1.54)); }
  function height(x, z) {
    const u = hypot(x, z) / coast(atan2(z, x)); if (u > 1.36) return -4.8;
    let h = 2.65 * (1 - SS(.7, 1.02, u)) - 4.3 * SS(.98, 1.34, u);
    for (const [k, cx, cz, w] of [[2.45, 2, -54, 920], [2.15, 48, -52, 780], [3.95, 92, -9, 360], [1.45, -46, -52, 880], [4.85, -43, -17.5, 135], [1.65, -68, 54, 360]]) h += k * exp(-(sq(x - cx) + sq(z - cz)) / w);
    h += .24 * sin(x * .065) * cos(z * .065) + .11 * sin(x * .15 + z * .12);
    if (z < -50 && u < 1.15) {
      const f = 1 - SS(.84, 1.01, u), g = (k, cx, wx, cz, wz) => k * exp(-(sq((x - cx) / wx) + sq((z - cz) / wz)));
      h += (g(10.3, 10, 50, -115, 34) + g(14.5, -5.4, 25.5, -126, 22) + g(5.4, -4, 24, -98, 18) + g(19.2, 36, 17.5, -128, 16.5) - g(4.9, 16.2, 7.4, -123.3, 12.5) + (.65 * sin(x * .19 + z * .14) + .42 * cos(x * .31 - z * .27)) * SS(-78, -112, z)) * f;
      const dc = box(x, z, -3, 17, -121.75, 14.25), jag = SS(1.5, 5, dc) * (1 - SS(42, 62, dc)) * SS(-92, -100, z) * SS(5, 9, hypot(x - 36, z + 128)) * f;
      if (jag > 0) h += jag * (crags(x, z) - .32) * 6.5;
      for (let i = 0; i < TRAIL.length - 1; i++) { const [d, t] = seg(x, z, TRAIL[i], TRAIL[i + 1]); if (d < 2.6) h = lerp(h, lerp(TRAIL[i][1], TRAIL[i + 1][1], t), (1 - SS(1.1, 2.6, d)) * .96); }
      h = lerp(h, 21.58, 1 - SS(0, 1.6, box(x, z, 23.4, 1.3, -123.3, 1.7)));
      h = lerp(h, 17.64, (1 - SS(0, 2.4, max(0, abs(x + 4.1) - 10.2))) * SS(-109.5, -107.6, z) * (1 - SS(-104.8, -101.6, z)));
      const [d, y] = path(TWIN, x, z); if (d < 4.4 && x > 23.15) h = lerp(h, y, (1 - SS(1.85, 4.4, d)) * SS(23.15, 23.7, x) * .96);
      h = lerp(h, 28.72, 1 - SS(3.3, 6.5, hypot(x - 36, z + 128)));
      h = lerp(h, 17.6, 1 - SS(0, 1, box(x, z, -3, 15, -121.75, 12.25)));       // the web map keeps the castle floor in, not the cellars below it
      const cm = SS(14.2, 15.4, x) * SS(22.6, 21.6, x) * (1 - SS(7, 9, abs(z + 123.3))); if (cm > 0) h = min(h, lerp(h, 6, cm));
    }
    const house = 1 - SS(0, 6.5, box(x, z, -7.5, 16, -5.5, 8.5)); h = lerp(h, 2.65, house);
    h = lerp(h, 1.3, (1 - SS(3.4, 7.8, hypot((x + 34.5) * .78, (z + 7.4) * 1.05))) * (1 - house));
    h = lerp(h, 2.2, (1 - SS(.8, 3, min(hypot(x + 29, z + 3.5), hypot(x + 29, z + 10.9)))) * .75);
    if (x < -36 && x > -118) { const cd = abs(z - creekZ(x)); if (cd < 5.2) h = lerp(h, min(h, lerp(1.28, -.72, SS(-38, -104, x))), (1 - SS(1.4, 4.9, cd)) * SS(-35, -40, x)); }
    const pot = 1 - SS(0, 5.2, box(x, z, 19, 9.5, -10, 13.5)); h = lerp(h, 2.32, pot * (1 - house * .92));
    h = lerp(h, 2.8, 1 - SS(0, 5.5, box(x, z, -11.6, 9.2, -34, 7.5)));
    h = lerp(h, 2.35, (1 - SS(0, 8, box(x, z, 44, 33, 13, 36))) * (1 - pot * .85) * (1 - house));
    h = lerp(h, 2.28, (1 - SS(0, 7.5, box(x, z, -40.5, 25, 32, 21.5))) * (1 - house));
    h = lerp(h, 5.85, 1 - SS(3.6, 8.5, hypot(x - 92, z + 9)));
    return lerp(h, max(h, .84 * (1 - SS(82, 92, z))), (1 - SS(3, 12, hypot(x + 1.5, max(0, abs(z - 84) - 6)))) * .55);
  }
  /** Where feet go: the jetty's deck, the ground, or floating at the waterline. */
  function floor(x, z) { return abs(x) < 1.75 && z > 80.6 && z < 110.2 ? .83 : max(height(x, z), -.08); }

  function build(scene) {
    const K = HavenKit, g = new T.Group(); scene.add(g);
    // Ground: one coloured facet at a time.
    const step = 1.6, x0 = -132, z0 = -178, nx = 168, nz = 183, pos = [], col = [], c = new T.Color();
    const H = []; for (let i = 0; i <= nx; i++) { H.push([]); for (let j = 0; j <= nz; j++) H[i].push(height(x0 + i * step, z0 + j * step)); }
    const rnd = (a => () => (a = (a * 16807) % 2147483647) / 2147483647)(9);
    const tint = (x, y, z, ny) => {
      const [td] = path(TRAIL, x, z);
      if (td < 2.2) return 0xb9a684;
      if (y < .55) return 0xe0cd9c;
      if (ny < .72 || (z < -96 && y > 9 && ny < .88)) return y > 16 ? 0x8f8892 : 0x847a80;
      if (box(x, z, -40.5, 25, 32, 21.5) < .5) return 0xd9b552;
      if (box(x, z, 33, 27, 30, 20) < .5) return 0x8aa03f;
      if (box(x, z, 55, 20, -9, 14) < .5) return 0xd39a35;
      if (box(x, z, 47, 20, -43, 15) < .5) return 0x8f7fb0;
      if (box(x, z, -5, 16, 9, 4) < .5) return 0xae9368;
      return y > 7 ? 0x5e7a48 : 0x74984c;
    };
    for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) {
      const P = (a, b) => [x0 + a * step, H[a][b], z0 + b * step], a = P(i, j), b = P(i + 1, j), d = P(i, j + 1), e = P(i + 1, j + 1);
      if (max(a[1], b[1], d[1], e[1]) < -1.6) continue;
      for (const t of (i + j) % 2 ? [[a, d, b], [b, d, e]] : [[a, d, e], [a, e, b]]) {
        const u = new T.Vector3(t[1][0] - t[0][0], t[1][1] - t[0][1], t[1][2] - t[0][2]).cross(new T.Vector3(t[2][0] - t[0][0], t[2][1] - t[0][1], t[2][2] - t[0][2])).normalize();
        const mx = (t[0][0] + t[1][0] + t[2][0]) / 3, my = (t[0][1] + t[1][1] + t[2][1]) / 3, mz = (t[0][2] + t[1][2] + t[2][2]) / 3;
        c.setHex(tint(mx, my, mz, u.y)).convertSRGBToLinear().multiplyScalar(.9 + rnd() * .2);
        for (const v of t) { pos.push(...v); col.push(c.r, c.g, c.b); }
      }
    }
    const geo = new T.BufferGeometry(); geo.setAttribute("position", new T.Float32BufferAttribute(pos, 3)); geo.setAttribute("color", new T.Float32BufferAttribute(col, 3)); geo.computeVertexNormals();
    const land = new T.Mesh(geo, new T.MeshStandardMaterial({ vertexColors: true, roughness: 1 })); land.receiveShadow = true; g.add(land);
    const sea = new T.Mesh(new T.CircleGeometry(900, 48), new T.MeshStandardMaterial({ color: 0x1d6076, roughness: .25, metalness: .1, transparent: true, opacity: .9 }));
    sea.rotation.x = -PI / 2; sea.position.y = .02; g.add(sea);

    // Buildings and trees: one mesh per colour.
    const bag = {}, of = k => bag[k] = bag[k] || new K.Builder(), one = [1, 1, 1];
    const cyl = (k, x, y, z, r0, r1, h, n = 10) => of(k).lathe([x, y, z], [1, 1, 1], [[0, 0], [r0, 0], [r1, h], [0, h]], n);
    const slab = (k, a, b, c1, d, y0, y1) => { const p = [[a, y0, c1], [b, y0, c1], [b, y0, d], [a, y0, d]], q = p.map(v => [v[0], y1, v[2]]), m = [(a + b) / 2, (y0 + y1) / 2, (c1 + d) / 2]; for (let i = 0; i < 4; i++) of(k).quad(p[i], p[(i + 1) % 4], q[(i + 1) % 4], q[i], m); of(k).quad(...p, m); of(k).quad(...q, m); };
    const gable = (k, a, b, c1, d, y, h, o, alongX) => { a -= o; b += o; c1 -= o; d += o; const B = of(k), m = [(a + b) / 2, y + h * .3, (c1 + d) / 2], r = alongX ? [[a, y + h, m[2]], [b, y + h, m[2]]] : [[m[0], y + h, c1], [m[0], y + h, d]], p = [[a, y, c1], [b, y, c1], [b, y, d], [a, y, d]];
      if (alongX) { B.quad(p[0], p[1], r[1], r[0], m); B.quad(p[3], p[2], r[1], r[0], m); B.triOut(p[0], p[3], r[0], m); B.triOut(p[1], p[2], r[1], m); } else { B.quad(p[0], p[3], r[1], r[0], m); B.quad(p[1], p[2], r[1], r[0], m); B.triOut(p[0], p[1], r[0], m); B.triOut(p[3], p[2], r[1], m); } B.quad(...p, m); };
    slab("stone", -19, 3, -11.5, -3.2, 2.4, 6.2); gable("slate", -19, 3, -11.5, -3.2, 6.2, 3.4, .5, true); cyl("stone", -15, 6, -8, .6, .5, 4.6, 6);
    for (const x of [-16, -13, -6, -2]) slab("window", x - .5, x + .5, -3.22, -3.12, 3.7, 5); slab("darkwood", -11.2, -9.9, -3.24, -3.1, 2.6, 5);
    slab("barnred", -20, -3, -40, -28, 2.6, 7.4); gable("slate", -20, -3, -40, -28, 7.4, 4, .5, true); slab("darkwood", -13.6, -9.4, -28, -27.85, 2.7, 6); cyl("castledark", 1, 2.6, -36, 2, 2, 9, 12); cyl("slate", 1, 11.6, -36, 2.2, .1, 2, 12);
    cyl("trim", -24, 2.6, -24.5, 2.6, 1.7, 9, 10); cyl("barnred", -24, 11.6, -24.5, 2, .1, 1.8, 10);
    cyl("stone", -14.2, 2.5, 4.4, 1.1, 1.1, .9, 12); gable("slate", -15.5, -12.9, 3.6, 5.2, 4.9, .8, .1, true); for (const x of [-15.2, -13.2]) cyl("darkwood", x, 2.5, 4.4, .08, .08, 2.4, 5);
    slab("wood", -1.7, 1.7, 80.6, 110.1, .66, .83); for (let z = 82; z < 111; z += 4) for (const x of [-1.5, 1.5]) cyl("darkwood", x, -2.5, z, .16, .16, 4.1, 6);
    slab("wood", -9.4, -2.2, 77.4, 83.6, .4, 3.9); gable("slate", -9.4, -2.2, 77.4, 83.6, 3.9, 1.8, .35, false);
    of("wood").sphere([6.6, .8, 76], [.75, .55, 1.9], 12, 7);
    cyl("trim", 92, 5.85, -9, 3.4, 3.4, .3, 12); for (let i = 0; i < 8; i++) cyl("trim", 92 + cos(i * PI / 4) * 3, 6, -9 + sin(i * PI / 4) * 3, .14, .14, 2.6, 6); cyl("castleroof", 92, 8.6, -9, 3.7, .1, 2, 12);
    for (const [x, z] of [[28.2, 4.4], [30.4, 3.4], [32.6, 4.6], [29.2, 1.6], [31.8, 1.2]]) { const y = height(x, z); cyl("darkwood", x, y - .1, z, .42, .42, .5); of("wheat").lathe([x, y + .4, z], one, [[0, 0], [.38, 0], [.42, .1], [.39, .2], [.4, .28], [.33, .4], [.31, .48], [.18, .62], [0, .68]], 14); of("pupil").sphere([x, y + .5, z + .38], [.09, .06, .06], 8, 5); }
    of("soil").sphere([8.6, height(8.6, -39.4), -39.4], [1.6, .28, .8], 12, 6); for (let i = 0; i < 9; i++) cyl("lavender", 7.4 + i * .3, height(8.6, -39.4) + .2, -39.4 + (i % 3 - 1) * .3, .1, .01, .35 + .05 * (i % 4), 6);
    // The castle: curtain walls, towers, the hall.
    const F = 17.6, X0 = -20, X1 = 14, Z0 = -136, Z1 = -107.5;
    slab("castle", X0, X1, Z0, Z0 + 2, 10, F + 8); slab("castle", X0, X0 + 2, Z0, Z1, 10, F + 8); slab("castle", X1 - 2, X1, Z0, Z1, 10, F + 8);
    slab("castle", X0, -5, Z1 - 2, Z1, 10, F + 8); slab("castle", 1.4, X1, Z1 - 2, Z1, 10, F + 8); slab("castle", -5, 1.4, Z1 - 2, Z1, F + 5, F + 8);
    slab("castle", -16, 4, -133.5, -120, F, F + 9); gable("castleroof", -16, 4, -133.5, -120, F + 9, 6, .5, true);
    for (const [x, z, r, h] of [[X0 + 1, Z1 - 1, 2.7, 12], [X1 - 1, Z1 - 1, 2.7, 12], [X0 + 1, Z0 + 1, 2.9, 15], [8, -128.5, 3.8, 20], [-5.6, Z1 - .5, 1.5, 10], [2, Z1 - .5, 1.5, 10]]) { cyl("castle", x, 8, z, r * 1.06, r, F - 8 + h, 12); cyl("castleroof", x, F + h, z, r * 1.2, .05, r * 2.6, 12); slab("window", x - .3, x + .3, z + r - .05, z + r + .06, F + h - 4, F + h - 2.2); }
    for (const x of [-12, -8, -4, 0]) slab("window", x - .5, x + .5, -120.02, -119.9, F + 2.5, F + 6.5);
    slab("castle", 14, 23, -125, -121.6, 20.4, 21.6);
    // Trees.
    for (let n = 0; n < 900 && (bag.trees = bag.trees || 0) < 170; n++) {
      const a = rnd() * PI * 2, q = sqrt(rnd()) * 110, x = cos(a) * q, z = sin(a) * q - 20, y = height(x, z);
      if (y < 1.2 || y > 15 || path(TRAIL, x, z)[0] < 5 || box(x, z, -5, 27, -17, 27) < 2 || box(x, z, 40, 40, 13, 38) < 2 || box(x, z, -40.5, 26, 32, 22) < 2 || box(x, z, 47, 20, -43, 16) < 2 || box(x, z, -4, 14, 25, 24) < 2 || box(x, z, -3, 21, -110, 27) < 3 || box(x, z, 0, 28, 84, 20) < 0.1 || abs(height(x + 1, z) - y) > .9) continue;
      bag.trees++; const s = .8 + rnd() * .7;
      if (rnd() < .45) { cyl("bark", x, y - .3, z, .22 * s, .16 * s, 1.4 * s, 6); for (let i = 0; i < 3; i++) cyl("pine", x, y + (1 + i * 1.25) * s, z, (1.7 - i * .42) * s, .02, 2 * s, 7); }
      else { cyl("bark", x, y - .3, z, .28 * s, .18 * s, 2.4 * s, 6); const k = rnd() < .16 ? "blossom" : rnd() < .4 ? "birchleaf" : "leaf"; of(k).sphere([x, y + 3 * s, z], [1.6 * s, 1.4 * s, 1.6 * s], 7, 5); of(k).sphere([x + .9 * s, y + 2.5 * s, z + .3], [1 * s, .8 * s, 1 * s], 7, 5); }
    }
    delete bag.trees;
    // The cellars under the hall, kept off to one side.
    const C = [420, 0, 0]; slab("damp", 402, 438, -9, 12, -.6, 0); slab("dungeonstone", 402, 438, -9.4, -9, 0, 7); slab("dungeonstone", 401.6, 402, -9, 12, 0, 7); slab("dungeonstone", 438, 438.4, -9, 12, 0, 7);
    for (let i = 0; i < 5; i++) { const x = 406 + i * 7; cyl("dungeonstone", x, 0, -7.4, .7, .6, 7, 8); cyl("iron", x, 2.2, -6.6, .09, .13, .5, 6); of("lantern").sphere([x, 2.95, -6.6], [.14, .24, .14], 8, 5); }
    for (const k in bag) { const m = new T.Mesh(bag[k].geometry(), K.mat(k)); m.castShadow = m.receiveShadow = true; g.add(m); }
    // Windmill sails turn.
    const b = new K.Builder(); for (let i = 0; i < 4; i++) { const a = i * PI / 2; b.beam([0, 0, 0], [cos(a) * 5.4, sin(a) * 5.4, 0], .16, .16); b.beam([cos(a) * 1.4 - sin(a) * .5, sin(a) * 1.4 + cos(a) * .5, .02], [cos(a) * 5.2 - sin(a) * .5, sin(a) * 5.2 + cos(a) * .5, .02], 1, .04); }
    const sails = new T.Mesh(b.geometry(), K.mat("trim")); sails.position.set(-24, 11, -22.2); g.add(sails);
    return { group: g, sea, sails, CELLAR: C };
  }
  window.HavenIsland = { height, floor, build };
})();
