// ART: the Rally Hall cars. Shapes for the builder in carmodel.js plus a painted livery for each.
// These are REAL rally cars in the colours they're remembered in, for Will's private prototype
// only. Real makes, sponsors and liveries are trademarks: swap them for originals before anything
// is shown in public (see README, "Rally Hall").
//
// Shape keys are the same as the garage cars in art.js (top/hw profiles from tail u=0 to nose u=1,
// cabin glasshouse, extras). paint(P) draws the livery: see livery.js for P's helpers.

// a few shared colours
const WHITE = '#f3f2ee', BLACK = '#121214';
const MARTINI = { navy: '#14275a', light: '#2f8fd8', red: '#d8262c' };

// Martini stripes: dark blue, light blue and red, sweeping along the side and over the top
function martini(P, { y = 0.62, rise = 0.12, w = 0.07, gap = 0.02, top = true, u0 = -0.05, u1 = 1.05 } = {}) {
  const curve = (dy) => [[u0, y + dy], [0.5, y + dy + rise * 0.4], [u1, y + dy + rise]];
  P.stripe(MARTINI.navy, curve(w + gap), w);
  P.stripe(MARTINI.light, curve(0), w);
  P.stripe(MARTINI.red, curve(-w - gap), w);
  if (top) {
    P.topBand(MARTINI.navy, 0.6, 1.05, 0.2, 0.34);
    P.topBand(MARTINI.light, 0.6, 1.05, 0.38, 0.52);
    P.topBand(MARTINI.red, 0.6, 1.05, 0.56, 0.7);
  }
}

export const LEGEND_CARS = {
  // ---- 1964 Mini Cooper S: red with a white roof, number 37 ----
  mini: {
    length: 3.05, width: 1.41, wheelR: 0.27, wheelW: 0.17, ride: 0.2, wheelbase: 2.04,
    top: [[0, 0.92], [0.05, 0.95], [0.25, 0.95], [0.72, 0.92], [0.9, 0.86], [1, 0.62]],
    hw: [[0, 0.64], [0.08, 0.7], [0.5, 0.71], [0.9, 0.68], [1, 0.58]],
    cabin: { u0: 0.04, u1: 0.68, r0: 0.08, r1: 0.6, roof: 1.35, roofW: 0.8 },
    colors: { body: '#b5161b', roof: WHITE, belt: '#b5161b', wheel: '#c9cbcf', trim: '#c9cbcf', glass: '#1a2230' },
    extras: ['roundLights', 'chromeBumpers', 'lightPod'],
    paint(P) {
      P.fill('#b5161b');
      P.sideBand('#d9dcdf', 0.28, 0.33);           // chrome sill
      P.roundel(37, 0.45, 0.62, { r: 0.16 });
      P.panel(WHITE, 0.82, 0.62, 0.5, 0.18);
      P.text('MONTE-CARLO', 0.82, 0.62, { size: 0.07, color: '#b5161b' });
      P.top(WHITE, [[0.86, 0.15], [1.02, 0.15], [1.02, 0.6], [0.86, 0.6]]); // rally plate on the bonnet
    },
  },

  // ---- 1973 Alpine-Renault A110 1800: French blue ----
  alpine: {
    length: 3.85, width: 1.55, wheelR: 0.3, wheelW: 0.2, ride: 0.16, wheelbase: 2.1,
    top: [[0, 0.78], [0.08, 0.84], [0.3, 0.82], [0.7, 0.76], [0.92, 0.66], [1, 0.5]],
    hw: [[0, 0.7], [0.1, 0.76], [0.5, 0.78], [0.85, 0.74], [1, 0.56]],
    cabin: { u0: 0.12, u1: 0.68, r0: 0.3, r1: 0.5, roof: 1.13, roofW: 0.66 },
    colors: { body: '#1f55b8', wheel: '#c9cbcf', trim: '#1b1c1f', glass: '#141c28' },
    extras: ['roundLights', 'lightPod'],
    paint(P) {
      P.fill('#1f55b8');
      P.sideBand('#173f8a', 0.0, 0.3);
      P.roundel(18, 0.5, 0.56, { r: 0.15 });
      P.text('ALPINE', 0.2, 0.62, { size: 0.08, color: WHITE });
      P.crew('Andruet · "Biche"', 0.36, 0.73, WHITE);
    },
  },

  // ---- 1976 Lancia Stratos HF: Alitalia white, green and red ----
  stratos: {
    length: 3.71, width: 1.75, wheelR: 0.33, wheelW: 0.26, ride: 0.17, wheelbase: 2.18,
    top: [[0, 0.88], [0.08, 0.92], [0.3, 0.86], [0.55, 0.8], [0.85, 0.68], [1, 0.5]],
    hw: [[0, 0.84], [0.12, 0.88], [0.5, 0.86], [0.85, 0.86], [1, 0.7]],
    cabin: { u0: 0.3, u1: 0.84, r0: 0.4, r1: 0.6, roof: 1.11, roofW: 0.62 },
    colors: { body: WHITE, roof: WHITE, wheel: '#c9a646', trim: BLACK, glass: '#141c28' },
    extras: ['roofWing', 'lightPod', 'flares', 'mudflaps'],
    paint(P) {
      P.fill(WHITE);
      // the green sweep from the nose under the doors, the red line above it, the big A on the tail
      P.side('#0f7a3e', [[1.05, 0.25], [1.05, 0.68], [0.7, 0.6], [0.35, 0.56], [0.05, 0.5], [-0.05, 0.5], [-0.05, 0.25]]);
      P.stripe('#d0252b', [[1.05, 0.75], [0.7, 0.67], [0.35, 0.63], [-0.05, 0.57]], 0.05);
      P.text('Alitalia', 0.55, 0.42, { size: 0.12, color: WHITE, italic: true });
      P.roundel(1, 0.6, 0.78, { r: 0.1, bg: WHITE });
      P.text('A', 0.1, 0.72, { size: 0.16, color: '#0f7a3e' });
      P.topBand('#0f7a3e', 0.78, 1.05, 0, 1.2); // green bonnet
      P.topBand('#d0252b', 0.76, 0.785, 0, 1.2);
      P.crew('Munari · Maiga', 0.4, 0.83);
    },
  },

  // ---- 1981 Ford Escort RS1800: Rothmans white, navy and gold ----
  escort: {
    length: 3.98, width: 1.6, wheelR: 0.31, wheelW: 0.22, ride: 0.22, wheelbase: 2.4,
    top: [[0, 0.98], [0.06, 1.0], [0.2, 0.98], [0.3, 0.96], [0.72, 0.95], [0.92, 0.9], [1, 0.7]],
    hw: [[0, 0.74], [0.1, 0.78], [0.5, 0.8], [0.9, 0.78], [1, 0.68]],
    cabin: { u0: 0.2, u1: 0.68, r0: 0.3, r1: 0.55, roof: 1.4, roofW: 0.74 },
    colors: { body: WHITE, roof: WHITE, wheel: WHITE, trim: BLACK, glass: '#1a2230' },
    extras: ['lightPod', 'flares', 'mudflaps'],
    paint(P) {
      P.fill(WHITE);
      P.sideBand('#13235a', 0.0, 0.55);
      P.sideBand('#c9a646', 0.56, 0.585);
      P.sideBand('#13235a', 0.6, 0.62);
      P.text('Rothmans', 0.5, 0.44, { size: 0.11, color: WHITE });
      P.number(1, 0.52, 0.78, { w: 0.38, h: 0.24 });
      P.topBand('#13235a', 0.7, 1.05, 0.25, 0.45);
      P.topBand('#c9a646', 0.7, 1.05, 0.47, 0.52);
      P.crew('Vatanen · Richards', 0.32, 0.88);
    },
  },

  // ---- 1983 Lancia 037 Rally: Martini ----
  lancia037: {
    length: 3.92, width: 1.85, wheelR: 0.34, wheelW: 0.28, ride: 0.15, wheelbase: 2.44,
    top: [[0, 0.9], [0.08, 0.94], [0.3, 0.9], [0.55, 0.82], [0.88, 0.7], [1, 0.5]],
    hw: [[0, 0.88], [0.14, 0.92], [0.5, 0.88], [0.85, 0.9], [1, 0.74]],
    cabin: { u0: 0.32, u1: 0.8, r0: 0.42, r1: 0.6, roof: 1.24, roofW: 0.62 },
    colors: { body: WHITE, roof: WHITE, wheel: '#d6d8db', trim: BLACK, glass: '#141c28' },
    extras: ['tableWing', 'lightPod', 'flares', 'mudflaps', 'louvres'],
    paint(P) {
      P.fill(WHITE);
      martini(P, { y: 0.5, rise: 0.14 });
      P.text('MARTINI RACING', 0.5, 0.78, { size: 0.065, color: MARTINI.navy });
      P.number(1, 0.66, 0.34, { w: 0.34, h: 0.2 });
      P.crew('Röhrl · Geistdörfer', 0.4, 0.86);
    },
  },

  // ---- 1985 Audi Sport quattro S1 E2: white with red and yellow ----
  quattro: {
    length: 4.24, width: 1.86, wheelR: 0.33, wheelW: 0.27, ride: 0.18, wheelbase: 2.22,
    top: [[0, 1.0], [0.08, 1.02], [0.25, 0.98], [0.72, 0.96], [0.9, 0.9], [1, 0.52]],
    hw: [[0, 0.86], [0.12, 0.92], [0.5, 0.9], [0.85, 0.92], [1, 0.78]],
    cabin: { u0: 0.16, u1: 0.66, r0: 0.28, r1: 0.52, roof: 1.34, roofW: 0.72 },
    colors: { body: WHITE, roof: WHITE, wheel: WHITE, trim: BLACK, glass: '#1a2230' },
    extras: ['bigWing', 'lightPod', 'flares', 'mudflaps', 'hoodVents'],
    paint(P) {
      P.fill(WHITE);
      P.sideBand(BLACK, 0.0, 0.38);
      P.stripe('#d6202a', [[-0.05, 0.43], [1.05, 0.47]], 0.06);
      P.stripe('#f2c014', [[-0.05, 0.5], [1.05, 0.54]], 0.04);
      P.text('Audi Sport', 0.46, 0.7, { size: 0.09, color: BLACK });
      P.number(1, 0.66, 0.7, { w: 0.32, h: 0.22 });
      P.topBand('#d6202a', 0.75, 1.05, 0.2, 0.32);
      P.crew('Röhrl · Geistdörfer', 0.3, 0.9);
    },
  },

  // ---- 1985 Peugeot 205 Turbo 16 E2: white with Peugeot Sport blue, yellow and red ----
  p205: {
    length: 3.82, width: 1.67, wheelR: 0.32, wheelW: 0.26, ride: 0.2, wheelbase: 2.54,
    top: [[0, 0.98], [0.05, 1.0], [0.25, 0.98], [0.72, 0.94], [0.92, 0.86], [1, 0.62]],
    hw: [[0, 0.8], [0.1, 0.86], [0.5, 0.86], [0.88, 0.84], [1, 0.7]],
    cabin: { u0: 0.06, u1: 0.7, r0: 0.1, r1: 0.55, roof: 1.36, roofW: 0.74 },
    colors: { body: WHITE, roof: WHITE, wheel: WHITE, trim: BLACK, glass: '#1a2230' },
    extras: ['roofWing', 'lightPod', 'flares', 'mudflaps'],
    paint(P) {
      P.fill(WHITE);
      P.sideBand('#2a2d33', 0.0, 0.34);
      // the three diagonal stripes across the side
      const slash = (c, u) => P.side(c, [[u, 0.34], [u + 0.06, 0.34], [u + 0.16, 1.7], [u + 0.1, 1.7]]);
      slash('#1f3f9a', 0.22); slash('#f2c014', 0.29); slash('#d6202a', 0.36);
      P.text('PEUGEOT', 0.72, 0.6, { size: 0.09, color: '#1f3f9a' });
      P.number(2, 0.62, 0.8, { w: 0.3, h: 0.2 });
      P.topBand('#1f3f9a', 0.6, 1.05, 0.2, 0.3); P.topBand('#f2c014', 0.6, 1.05, 0.33, 0.4); P.topBand('#d6202a', 0.6, 1.05, 0.43, 0.5);
      P.crew('Salonen · Harjanne', 0.14, 0.9);
    },
  },

  // ---- 1992 Lancia Delta HF Integrale: Martini ----
  delta: {
    length: 3.9, width: 1.77, wheelR: 0.33, wheelW: 0.25, ride: 0.22, wheelbase: 2.48,
    top: [[0, 1.0], [0.05, 1.02], [0.25, 1.0], [0.72, 0.96], [0.93, 0.9], [1, 0.7]],
    hw: [[0, 0.82], [0.1, 0.88], [0.5, 0.88], [0.88, 0.88], [1, 0.76]],
    cabin: { u0: 0.04, u1: 0.68, r0: 0.08, r1: 0.55, roof: 1.42, roofW: 0.8 },
    colors: { body: WHITE, roof: WHITE, wheel: WHITE, trim: BLACK, glass: '#1a2230', banner: MARTINI.navy },
    banner: true,
    extras: ['roofWing', 'lightPod', 'flares', 'mudflaps', 'hoodVents'],
    paint(P) {
      P.fill(WHITE);
      martini(P, { y: 0.55, rise: 0.08, w: 0.075 });
      P.text('MARTINI', 0.5, 0.82, { size: 0.09, color: MARTINI.navy });
      P.number(4, 0.5, 0.33, { w: 0.34, h: 0.18 });
      P.crew('Auriol · Occelli', 0.16, 0.92);
    },
  },

  // ---- 1993 Toyota Celica GT-Four ST185: Castrol white, red and green ----
  celica: {
    length: 4.42, width: 1.75, wheelR: 0.33, wheelW: 0.25, ride: 0.2, wheelbase: 2.52,
    top: [[0, 0.95], [0.06, 0.98], [0.22, 0.96], [0.72, 0.9], [0.92, 0.78], [1, 0.58]],
    hw: [[0, 0.8], [0.1, 0.86], [0.5, 0.88], [0.88, 0.86], [1, 0.72]],
    cabin: { u0: 0.1, u1: 0.66, r0: 0.32, r1: 0.54, roof: 1.3, roofW: 0.7 },
    colors: { body: WHITE, roof: WHITE, wheel: WHITE, trim: BLACK, glass: '#1a2230', banner: '#0e7a3a' },
    banner: true,
    extras: ['bigWing', 'lightPod', 'flares', 'mudflaps', 'hoodVents'],
    paint(P) {
      P.fill(WHITE);
      // Castrol's red and green swoosh low along the side, rising to the tail
      P.side('#0e7a3a', [[-0.05, 0.3], [1.05, 0.3], [1.05, 0.42], [0.6, 0.45], [0.2, 0.54], [-0.05, 0.62]]);
      P.stripe('#d81f26', [[1.05, 0.47], [0.6, 0.5], [0.2, 0.6], [-0.05, 0.68]], 0.06);
      P.text('Castrol', 0.55, 0.7, { size: 0.13, color: '#0e7a3a', italic: true, stroke: '#d81f26' });
      P.number(1, 0.38, 0.72, { w: 0.3, h: 0.2 });
      P.topBand('#0e7a3a', 0.72, 1.05, 0.0, 0.28); P.topBand('#d81f26', 0.72, 1.05, 0.3, 0.38);
      P.crew('Kankkunen · Grist', 0.22, 0.86);
    },
  },

  // ---- 1995 Subaru Impreza 555: blue and yellow on gold wheels ----
  impreza: {
    length: 4.34, width: 1.69, wheelR: 0.33, wheelW: 0.24, ride: 0.22, wheelbase: 2.52,
    top: [[0, 0.98], [0.06, 1.0], [0.2, 0.99], [0.3, 0.96], [0.72, 0.94], [0.92, 0.86], [1, 0.66]],
    hw: [[0, 0.78], [0.1, 0.84], [0.5, 0.85], [0.88, 0.84], [1, 0.72]],
    cabin: { u0: 0.17, u1: 0.68, r0: 0.3, r1: 0.55, roof: 1.4, roofW: 0.72 },
    colors: { body: '#1c4aa6', roof: '#1c4aa6', belt: '#1c4aa6', wheel: '#d4ad3c', trim: BLACK, glass: '#141c28', banner: '#f2d21c' },
    banner: true,
    extras: ['bigWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps', 'hoodScoop'],
    paint(P) {
      P.fill('#1c4aa6');
      P.side('#f2d21c', [[-0.05, 0.36], [1.05, 0.36], [1.05, 0.5], [0.55, 0.5], [0.45, 0.56], [-0.05, 0.56]]);
      P.text('555', 0.3, 0.7, { size: 0.16, color: '#f2d21c' });
      P.number(4, 0.55, 0.72, { w: 0.32, h: 0.22 });
      P.text('SUBARU', 0.82, 0.62, { size: 0.08, color: WHITE });
      P.topBand('#f2d21c', 0.74, 1.05, 0.0, 0.18);
      P.crew('McRae · Ringer', 0.28, 0.88, WHITE);
    },
  },

  // ---- 1999 Toyota Corolla WRC: Castrol ----
  corolla: {
    length: 4.1, width: 1.77, wheelR: 0.33, wheelW: 0.25, ride: 0.2, wheelbase: 2.47,
    top: [[0, 1.0], [0.05, 1.02], [0.25, 1.0], [0.72, 0.95], [0.93, 0.86], [1, 0.64]],
    hw: [[0, 0.82], [0.1, 0.88], [0.5, 0.88], [0.88, 0.87], [1, 0.74]],
    cabin: { u0: 0.06, u1: 0.7, r0: 0.1, r1: 0.55, roof: 1.38, roofW: 0.76 },
    colors: { body: WHITE, roof: '#d81f26', wheel: WHITE, trim: BLACK, glass: '#1a2230', banner: '#d81f26' },
    banner: true,
    extras: ['roofWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps'],
    paint(P) {
      P.fill(WHITE);
      P.side('#d81f26', [[-0.05, 0.3], [1.05, 0.3], [1.05, 0.5], [0.4, 0.52], [-0.05, 0.6]]);
      P.stripe('#0e7a3a', [[1.05, 0.53], [0.4, 0.56], [-0.05, 0.64]], 0.05);
      P.text('Castrol', 0.5, 0.74, { size: 0.12, color: '#0e7a3a', italic: true, stroke: '#d81f26' });
      P.number(5, 0.3, 0.74, { w: 0.3, h: 0.2 });
      P.topBand('#d81f26', 0.72, 1.05, 0.0, 0.3);
      P.crew('Auriol · Giraudet', 0.12, 0.9);
    },
  },

  // ---- 1999 Mitsubishi Lancer Evolution VI: Marlboro red with white ----
  lancer: {
    length: 4.35, width: 1.77, wheelR: 0.33, wheelW: 0.25, ride: 0.22, wheelbase: 2.51,
    top: [[0, 1.0], [0.06, 1.02], [0.2, 1.0], [0.3, 0.98], [0.72, 0.95], [0.92, 0.86], [1, 0.64]],
    hw: [[0, 0.8], [0.1, 0.86], [0.5, 0.88], [0.88, 0.87], [1, 0.74]],
    cabin: { u0: 0.17, u1: 0.68, r0: 0.3, r1: 0.55, roof: 1.42, roofW: 0.72 },
    colors: { body: '#d21920', roof: '#d21920', belt: '#d21920', wheel: WHITE, trim: BLACK, glass: '#141c28', banner: WHITE },
    banner: true,
    extras: ['bigWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps', 'hoodVents'],
    paint(P) {
      P.fill('#d21920');
      P.sideBand(BLACK, 0.0, 0.34);
      // the white chevron: point at the front door, sweeping back along the waist
      P.side(WHITE, [[-0.05, 0.4], [0.55, 0.4], [0.72, 0.62], [0.55, 0.84], [-0.05, 0.84], [-0.05, 0.74], [0.5, 0.74], [0.6, 0.62], [0.5, 0.5], [-0.05, 0.5]]);
      P.text('Marlboro', 0.3, 0.62, { size: 0.1, color: BLACK });
      P.text('RALLIART', 0.86, 0.5, { size: 0.06, color: WHITE });
      P.number(1, 0.86, 0.72, { w: 0.3, h: 0.2 });
      P.top(WHITE, [[0.68, 0.0], [1.0, 0.0], [1.0, 0.25], [0.8, 0.9], [0.68, 0.9]]);
      P.top('#d21920', [[0.72, 0.0], [0.86, 0.0], [0.86, 0.6], [0.72, 0.6]]);
      P.crew('Mäkinen · Mannisenmäki', 0.2, 0.92, WHITE);
    },
  },

  // ---- 2003 Peugeot 206 WRC: Marlboro red chevron on white ----
  p206: {
    length: 4.0, width: 1.77, wheelR: 0.33, wheelW: 0.25, ride: 0.2, wheelbase: 2.47,
    top: [[0, 1.0], [0.05, 1.02], [0.25, 1.0], [0.72, 0.94], [0.93, 0.84], [1, 0.6]],
    hw: [[0, 0.82], [0.1, 0.88], [0.5, 0.88], [0.88, 0.87], [1, 0.72]],
    cabin: { u0: 0.06, u1: 0.72, r0: 0.12, r1: 0.52, roof: 1.38, roofW: 0.76 },
    colors: { body: WHITE, roof: '#d21920', wheel: WHITE, trim: BLACK, glass: '#141c28', banner: '#d21920' },
    banner: true,
    extras: ['roofWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps', 'hoodVents'],
    paint(P) {
      P.fill(WHITE);
      P.sideBand('#2a2d33', 0.0, 0.32);
      // the red "roof" chevron pointing forward along the side
      P.side('#d21920', [[-0.05, 0.6], [0.35, 0.6], [0.6, 1.7], [-0.05, 1.7]]);
      P.side('#d21920', [[0.6, 0.32], [0.82, 0.32], [1.05, 0.55], [1.05, 0.7]]);
      P.text('Marlboro', 0.55, 0.5, { size: 0.1, color: BLACK });
      P.text('PEUGEOT', 0.85, 0.78, { size: 0.07, color: '#1f3f9a' });
      P.number(1, 0.18, 0.46, { w: 0.3, h: 0.2 });
      P.top('#d21920', [[0.68, 0.0], [1.04, 0.0], [1.04, 0.15], [0.68, 0.95]]);
      P.crew('Grönholm · Rautiainen', 0.15, 0.86, WHITE);
    },
  },

  // ---- 2004 Citroën Xsara WRC: red, white and blue ----
  xsara: {
    length: 4.17, width: 1.77, wheelR: 0.33, wheelW: 0.25, ride: 0.2, wheelbase: 2.55,
    top: [[0, 1.0], [0.05, 1.03], [0.25, 1.0], [0.72, 0.95], [0.93, 0.84], [1, 0.6]],
    hw: [[0, 0.82], [0.1, 0.88], [0.5, 0.88], [0.88, 0.87], [1, 0.72]],
    cabin: { u0: 0.06, u1: 0.72, r0: 0.12, r1: 0.52, roof: 1.38, roofW: 0.76 },
    colors: { body: '#c8102e', roof: '#c8102e', belt: '#c8102e', wheel: WHITE, trim: BLACK, glass: '#141c28', banner: WHITE },
    banner: true,
    extras: ['roofWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps'],
    paint(P) {
      P.fill('#c8102e');
      P.side(WHITE, [[-0.05, 0.3], [1.05, 0.3], [1.05, 0.46], [0.7, 0.5], [0.3, 0.58], [-0.05, 0.6]]);
      P.stripe('#1d3c8f', [[1.05, 0.48], [0.7, 0.52], [0.3, 0.6], [-0.05, 0.63]], 0.035);
      P.text('CITROËN', 0.5, 0.74, { size: 0.09, color: WHITE });
      P.text('Total', 0.82, 0.4, { size: 0.08, color: '#c8102e' });
      P.number(3, 0.2, 0.76, { w: 0.3, h: 0.2 });
      P.crew('Loeb · Elena', 0.14, 0.9, WHITE);
    },
  },

  // ---- 2013 Volkswagen Polo R WRC: white with dark blue and grey ----
  polo: {
    length: 3.98, width: 1.82, wheelR: 0.34, wheelW: 0.26, ride: 0.19, wheelbase: 2.48,
    top: [[0, 1.0], [0.05, 1.03], [0.25, 1.01], [0.72, 0.96], [0.93, 0.86], [1, 0.62]],
    hw: [[0, 0.84], [0.1, 0.9], [0.5, 0.9], [0.88, 0.9], [1, 0.74]],
    cabin: { u0: 0.06, u1: 0.7, r0: 0.12, r1: 0.52, roof: 1.38, roofW: 0.76 },
    colors: { body: WHITE, roof: '#152856', wheel: '#2a2d33', trim: BLACK, glass: '#101820', banner: '#152856' },
    banner: true,
    extras: ['bigWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps', 'hoodVents', 'diffuser'],
    paint(P) {
      P.fill(WHITE);
      P.side('#152856', [[-0.05, 0.28], [1.05, 0.28], [1.05, 0.45], [0.75, 0.42], [0.3, 0.6], [-0.05, 0.72]]);
      P.side('#8f98a6', [[1.05, 0.47], [0.75, 0.44], [0.3, 0.62], [-0.05, 0.74], [-0.05, 0.8], [0.3, 0.68], [0.75, 0.5], [1.05, 0.52]]);
      P.text('Red Bull', 0.6, 0.72, { size: 0.09, color: '#d6202a' });
      P.number(8, 0.28, 0.82, { w: 0.3, h: 0.2 });
      P.crew('Ogier · Ingrassia', 0.14, 0.92);
    },
  },

  // ---- 2022 Toyota GR Yaris Rally1: Gazoo Racing white, red and black ----
  yaris: {
    length: 4.12, width: 1.88, wheelR: 0.34, wheelW: 0.28, ride: 0.18, wheelbase: 2.63,
    top: [[0, 1.0], [0.05, 1.04], [0.22, 1.02], [0.72, 0.96], [0.93, 0.84], [1, 0.6]],
    hw: [[0, 0.88], [0.1, 0.94], [0.5, 0.92], [0.88, 0.94], [1, 0.76]],
    cabin: { u0: 0.08, u1: 0.7, r0: 0.16, r1: 0.52, roof: 1.36, roofW: 0.72 },
    colors: { body: WHITE, roof: BLACK, wheel: BLACK, trim: BLACK, glass: '#101820', banner: BLACK },
    banner: true,
    extras: ['bigWing', 'roofScoop', 'lightPod', 'flares', 'mudflaps', 'hoodVents', 'diffuser', 'sideIntakes'],
    paint(P) {
      P.fill(WHITE);
      P.side(BLACK, [[-0.05, 0.26], [1.05, 0.26], [1.05, 0.4], [0.5, 0.44], [-0.05, 0.62]]);
      P.side('#e0161e', [[1.05, 0.42], [0.5, 0.46], [-0.05, 0.64], [-0.05, 0.76], [0.2, 0.66], [0.5, 0.54], [1.05, 0.5]]);
      P.text('GR', 0.62, 0.74, { size: 0.12, color: BLACK });
      P.text('GAZOO Racing', 0.82, 0.62, { size: 0.06, color: BLACK });
      P.number(69, 0.36, 0.82, { w: 0.34, h: 0.2 });
      P.crew('Rovanperä · Halttunen', 0.16, 0.92);
    },
  },
};

// every car needs an accent and a stripe colour for wings, scoops and mud flaps
for (const c of Object.values(LEGEND_CARS)) {
  c.colors.accent ??= c.colors.banner && c.colors.banner !== c.colors.body ? c.colors.banner : c.colors.body;
  c.colors.stripe ??= c.colors.accent;
  c.roofK ??= 0.7; // rally roofs are painted almost to the window tops
}
