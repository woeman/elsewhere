// ART: every colour, palette, livery, car body shape and garage look lives here.
// Mechanics (physics, roads, seasons logic, garage flow) never hard-code a colour or shape;
// they read from this file. To try a new art direction, copy this file, change values, and
// point index.html's import map "art" entry at the copy. See ART-DIRECTION.md.

// ---------------------------------------------------------------------------
// Seasons. The year turns as you drive. Each season is a full look: sky, light,
// fog, ground, trees, water and the weather that falls.
// ---------------------------------------------------------------------------
export const SEASONS = [
  { // Spring: fresh greens, yellow gorse, cold bright light
    sky: { top: '#5d8fd0', horizon: '#cfe0ee', sunGlow: '#fff4d8' },
    fog: { color: '#c9d9e4', near: 260, far: 2300 },
    sun: { color: '#fff3dc', intensity: 2.6, elev: 0.62, azim: 2.4 },
    hemi: { sky: '#cfe3ff', ground: '#5d6b45', intensity: 1.05 },
    ground: {
      grass: '#6f9a3c', grass2: '#8fb04a', moor: '#7d8a4a', heather: '#86704f',
      forest: '#4c5f2a', rock: '#7b7a74', chalk: '#ece9df', sand: '#d8cfae', verge: '#9cbf4f',
      flowers: '#f2d23a', flowerAmount: 0.55,
    },
    snow: { line: 320, amount: 0.6 },
    trees: { pine: '#2e4a2c', birch: '#9cc25a', oak: '#7fae45', rowan: '#8bbf55', blossom: '#f3d6dc', leaf: 0.85 },
    water: { deep: '#1f4a63', shallow: '#4f8ea0', loch: '#2a4a4f' },
    weather: 'blossom',
    exposure: 1.0,
  },
  { // Summer: deep greens, purple heather on the moor, warm haze
    sky: { top: '#3f7fd6', horizon: '#d9e7f0', sunGlow: '#fff0c8' },
    fog: { color: '#cfdde6', near: 320, far: 2600 },
    sun: { color: '#fff1d2', intensity: 3.0, elev: 0.85, azim: 2.0 },
    hemi: { sky: '#d6e8ff', ground: '#55663a', intensity: 1.1 },
    ground: {
      grass: '#55832f', grass2: '#6f9838', moor: '#6b7140', heather: '#8a4f86',
      forest: '#3a5223', rock: '#827f77', chalk: '#f2efe6', sand: '#e0d6b2', verge: '#7aa43e',
      flowers: '#b65ab0', flowerAmount: 0.75,
    },
    snow: { line: 2000, amount: 0.0 },
    trees: { pine: '#284526', birch: '#6f9e3c', oak: '#4f7f2c', rowan: '#5d8d33', blossom: '#4f7f2c', leaf: 1.0 },
    water: { deep: '#1b4f6e', shallow: '#4fa0b0', loch: '#233f44' },
    weather: 'none',
    exposure: 1.0,
  },
  { // Autumn: bracken rust, golden birch, red rowan, low amber sun
    sky: { top: '#5a76a6', horizon: '#ead2b0', sunGlow: '#ffc98a' },
    fog: { color: '#d8c4a8', near: 200, far: 1900 },
    sun: { color: '#ffcf96', intensity: 2.5, elev: 0.32, azim: 1.6 },
    hemi: { sky: '#e6d3c0', ground: '#6a4a2a', intensity: 0.95 },
    ground: {
      grass: '#7f8a3a', grass2: '#a07a35', moor: '#9a5f2c', heather: '#6e4a3a',
      forest: '#5a4426', rock: '#77716a', chalk: '#e8e2d4', sand: '#d2c3a0', verge: '#a3953f',
      flowers: '#c4562a', flowerAmount: 0.5,
    },
    snow: { line: 330, amount: 0.55 },
    trees: { pine: '#2b4229', birch: '#e0ad2e', oak: '#c06a24', rowan: '#b3321f', blossom: '#c06a24', leaf: 0.8 },
    water: { deep: '#26414f', shallow: '#5d7f85', loch: '#2c3a3a' },
    weather: 'leaves',
    exposure: 1.0,
  },
  { // Winter: snow to the shore, blue shadows, pink low sun
    sky: { top: '#6c86ad', horizon: '#e9e3e6', sunGlow: '#ffd9c2' },
    fog: { color: '#dfe3ea', near: 140, far: 1500 },
    sun: { color: '#ffe2cc', intensity: 2.2, elev: 0.22, azim: 1.3 },
    hemi: { sky: '#dfe9ff', ground: '#8d96a6', intensity: 1.15 },
    ground: {
      grass: '#7a8064', grass2: '#8a8a6a', moor: '#7c6f5c', heather: '#6a5a50',
      forest: '#4a4a3a', rock: '#6f7078', chalk: '#e6e6e6', sand: '#c9c6bb', verge: '#9a9a86',
      flowers: '#ffffff', flowerAmount: 0.0,
    },
    snow: { line: -40, amount: 0.92 },
    trees: { pine: '#27392f', birch: '#8a7f70', oak: '#6a5a4a', rowan: '#7a4a3a', blossom: '#6a5a4a', leaf: 0.0 },
    water: { deep: '#2a3e52', shallow: '#7d97a6', loch: '#3d4d58' },
    weather: 'snow',
    exposure: 1.05,
  },
];

export const SNOW_COLOR = '#f4f7fb';
export const SNOW_SHADOW = '#c9d6ea';

// ---------------------------------------------------------------------------
// Roads
// ---------------------------------------------------------------------------
export const ROADS = {
  tarmac: { base: '#45474a', worn: '#4a4c4f', edge: '#e8e6df', centre: '#ecebe4', winterEdge: '#cfd6df' },
  gravel: { base: '#8a7356', ruts: '#6b563f', stones: '#a99579', winterBase: '#b9b2a8' },
  kerbs: ['#d93a2b', '#f1efe8'],
  wall: { stone: '#9a968a', moss: '#55603a', cap: '#8c887c' },
  posts: '#e9e6dc',
};

// ---------------------------------------------------------------------------
// Landmarks and props in the world
// ---------------------------------------------------------------------------
export const PROPS = {
  rock: '#7b7a74',
  castleStone: '#6e6a63', castleRoof: '#3d3f45', castleWindow: '#f7c46a',
  cottageWall: '#ecebe4', cottageRoof: '#3a3c42', cottageDoor: '#8b2d2a',
  lighthouse: ['#f1efe8', '#c0322b'], lamp: '#fff0b0',
  standingStone: '#6f6e6a',
  sheep: { wool: '#efece4', face: '#2a2624' },
  coo: { coat: '#b0662e', horns: '#e8dcc0', fringe: '#8a4a20' }, // Highland cattle
  sign: { board: '#f2c014', ink: '#1b1b1b', post: '#9a9a9a' },
  trap: { pole: '#d8d8d8', head: '#2b2b2b', lamp: '#ff4b3a' },
  portal: { stone: '#5c5a64', glowA: '#7cf3ff', glowB: '#b06bff', core: '#0b1030' },
  bridge: '#7a766c',
};

// ---------------------------------------------------------------------------
// The garage: four bays off the boat shed, each with its own character.
// ---------------------------------------------------------------------------
export const GARAGE = {
  shell: { wall: '#2b2d31', beam: '#1d1f22', roof: '#18191c', light: '#fff2d8', door: '#3a3d42', doorRib: '#4b4f55', skyTop: '#0b1020', skyMid: '#23304f', skyLow: '#7a6272' },
  boatShed: { wood: '#5a4532', rope: '#b49a6a', boat: '#6e3b2a', water: '#1d3a46' },
  bays: {
    rally: {
      floor: '#5b5249', mud: '#4a3a2a', mudAmount: 0.75, wall: '#3e3a35', accent: '#2f6fd6', accent2: '#f2c014',
      light: '#ffe8c4', props: ['tyreStack', 'jerryCans', 'workbench', 'lightPod', 'gravelPile'],
    },
    super: {
      floor: '#8d9196', polish: 0.12, wall: '#1a1b1e', accent: '#e8edf5', accent2: '#ff3b2f',
      light: '#f2f6ff', props: ['ledRing', 'toolChest', 'tyreRack'],
    },
    sedan: {
      floor: '#6f7276', polish: 0.35, wall: '#25282c', accent: '#47c3a8', accent2: '#d7dbe0',
      light: '#eef3ff', props: ['charger', 'toolChest', 'tyreRack'],
    },
    vintage: {
      floor: '#6b4a2e', wood: true, wall: '#4a3a2c', accent: '#c9a25a', accent2: '#8a2b22',
      light: '#ffd49a', props: ['pegboard', 'recordPlayer', 'workbench', 'oilCans', 'armchair'],
    },
  },
  turntable: { ring: '#3a3d42', top: '#55595f', led: '#9fd8ff' },
};

// ---------------------------------------------------------------------------
// Cars. Each is an original design. The builder lofts a body from these profiles:
//   top: side silhouette of the body (u from tail 0 to nose 1, height in metres)
//   hw: half width along the length
//   cabin: glasshouse window from u0 to u1, roof from r0 to r1, roof height, roof width share
// Liveries colour the body by rule: plain, rally, stripes, twoTone, sideStripe.
// ---------------------------------------------------------------------------
export const CARS = {
  // ---- Rally bay ----
  kestrel: {
    length: 4.45, width: 1.80, wheelR: 0.34, wheelW: 0.24, ride: 0.26, wheelbase: 2.62,
    top: [[0, 0.95], [0.08, 1.02], [0.3, 1.0], [0.72, 0.98], [0.92, 0.86], [1, 0.62]],
    hw: [[0, 0.78], [0.1, 0.88], [0.5, 0.9], [0.9, 0.86], [1, 0.7]],
    cabin: { u0: 0.2, u1: 0.68, r0: 0.28, r1: 0.55, roof: 1.45, roofW: 0.72 },
    colors: { body: '#1f43a8', accent: '#f2c014', stripe: '#f2c014', wheel: '#d8b040', trim: '#111', glass: '#1a2230' },
    livery: 'rally', number: '7',
    extras: ['bigWing', 'roofScoop', 'mudflaps', 'lightPod', 'flares', 'hoodScoop'],
  },
  moss: {
    length: 4.0, width: 1.76, wheelR: 0.33, wheelW: 0.23, ride: 0.27, wheelbase: 2.5,
    top: [[0, 1.05], [0.06, 1.1], [0.25, 1.06], [0.75, 0.98], [0.92, 0.85], [1, 0.62]],
    hw: [[0, 0.8], [0.12, 0.87], [0.5, 0.88], [0.88, 0.85], [1, 0.72]],
    cabin: { u0: 0.06, u1: 0.66, r0: 0.08, r1: 0.52, roof: 1.48, roofW: 0.74 },
    colors: { body: '#f1efe8', accent: '#d93a2b', stripe: '#1f7a4a', wheel: '#f1efe8', trim: '#111', glass: '#1a2230' },
    livery: 'rally', number: '22',
    extras: ['roofWing', 'mudflaps', 'lightPod', 'flares'],
  },
  taiga: { // 80s wedge-ish Group B style monster
    length: 4.2, width: 1.84, wheelR: 0.35, wheelW: 0.26, ride: 0.25, wheelbase: 2.48,
    top: [[0, 1.02], [0.12, 1.06], [0.3, 1.0], [0.7, 0.92], [0.95, 0.72], [1, 0.58]],
    hw: [[0, 0.86], [0.15, 0.92], [0.5, 0.9], [0.85, 0.9], [1, 0.76]],
    cabin: { u0: 0.3, u1: 0.68, r0: 0.36, r1: 0.56, roof: 1.36, roofW: 0.7 },
    colors: { body: '#e9672a', accent: '#1b1b1b', stripe: '#f1efe8', wheel: '#f1efe8', trim: '#111', glass: '#1a2230' },
    livery: 'rally', number: '4',
    extras: ['tableWing', 'mudflaps', 'lightPod', 'flares', 'louvres'],
  },

  // ---- Hypercar bay ----
  vesper: { // sharp wedge, V12 drama
    length: 4.8, width: 2.05, wheelR: 0.36, wheelW: 0.32, ride: 0.11, wheelbase: 2.72,
    top: [[0, 0.98], [0.06, 1.02], [0.3, 1.0], [0.55, 0.9], [0.85, 0.7], [1, 0.42]],
    hw: [[0, 0.92], [0.12, 1.02], [0.45, 0.98], [0.85, 0.98], [1, 0.82]],
    cabin: { u0: 0.36, u1: 0.78, r0: 0.44, r1: 0.6, roof: 1.13, roofW: 0.56 },
    colors: { body: '#8bd12a', accent: '#111214', stripe: '#111214', wheel: '#1b1c1f', trim: '#0e0e10', glass: '#0d1118' },
    livery: 'twoTone',
    extras: ['bigWing', 'sideIntakes', 'diffuser', 'louvres'],
  },
  rosso: { // curvy front-engine Italian grand tourer
    length: 4.7, width: 1.98, wheelR: 0.36, wheelW: 0.3, ride: 0.12, wheelbase: 2.72,
    top: [[0, 0.98], [0.08, 1.04], [0.22, 1.0], [0.45, 0.92], [0.85, 0.82], [1, 0.5]],
    hw: [[0, 0.88], [0.15, 0.99], [0.5, 0.94], [0.8, 0.98], [1, 0.78]],
    cabin: { u0: 0.22, u1: 0.62, r0: 0.3, r1: 0.48, roof: 1.18, roofW: 0.6 },
    colors: { body: '#c4161c', accent: '#f1efe8', stripe: '#f1efe8', wheel: '#c9c9c9', trim: '#111', glass: '#0d1118' },
    livery: 'plain',
    extras: ['duckTail', 'sideIntakes', 'diffuser', 'quadExhaust'],
  },
  corvo: { // papaya long-tail with dihedral feel
    length: 4.65, width: 2.0, wheelR: 0.36, wheelW: 0.31, ride: 0.1, wheelbase: 2.68,
    top: [[0, 1.0], [0.1, 1.0], [0.35, 0.98], [0.6, 0.86], [0.88, 0.66], [1, 0.4]],
    hw: [[0, 0.9], [0.12, 1.0], [0.4, 0.96], [0.8, 0.98], [1, 0.8]],
    cabin: { u0: 0.32, u1: 0.8, r0: 0.4, r1: 0.62, roof: 1.12, roofW: 0.55 },
    colors: { body: '#ff8a1e', accent: '#1b1c1f', stripe: '#1b1c1f', wheel: '#2a2b2f', trim: '#0e0e10', glass: '#0d1118' },
    livery: 'sideStripe',
    extras: ['activeWing', 'sideIntakes', 'diffuser', 'roofSnorkel'],
  },

  // ---- Sports saloon bay ----
  halden: { // long fastback GT saloon
    length: 4.85, width: 1.87, wheelR: 0.35, wheelW: 0.26, ride: 0.15, wheelbase: 2.9,
    top: [[0, 1.0], [0.08, 1.04], [0.3, 1.02], [0.72, 0.96], [0.92, 0.84], [1, 0.62]],
    hw: [[0, 0.82], [0.12, 0.92], [0.5, 0.93], [0.88, 0.9], [1, 0.72]],
    cabin: { u0: 0.1, u1: 0.68, r0: 0.3, r1: 0.55, roof: 1.4, roofW: 0.7 },
    colors: { body: '#7a1622', accent: '#1b1c1f', stripe: '#1b1c1f', wheel: '#2b2d31', trim: '#111', glass: '#0f141c' },
    livery: 'plain',
    extras: ['lipSpoiler', 'quadExhaust', 'diffuser'],
  },
  volta: { // smooth electric saloon, no grille
    length: 4.72, width: 1.85, wheelR: 0.35, wheelW: 0.25, ride: 0.15, wheelbase: 2.88,
    top: [[0, 1.0], [0.08, 1.05], [0.28, 1.04], [0.7, 0.95], [0.93, 0.8], [1, 0.6]],
    hw: [[0, 0.8], [0.12, 0.9], [0.5, 0.92], [0.88, 0.9], [1, 0.74]],
    cabin: { u0: 0.12, u1: 0.7, r0: 0.3, r1: 0.6, roof: 1.42, roofW: 0.72 },
    colors: { body: '#eef0f2', accent: '#16181b', stripe: '#16181b', wheel: '#9ea3aa', trim: '#16181b', glass: '#0f141c' },
    livery: 'plain', glassRoof: true,
    extras: ['lipSpoiler', 'aeroWheels', 'noGrille'],
  },
  ardent: { // boxy-flared performance saloon
    length: 4.7, width: 1.9, wheelR: 0.35, wheelW: 0.28, ride: 0.14, wheelbase: 2.86,
    top: [[0, 1.02], [0.08, 1.08], [0.26, 1.06], [0.72, 0.98], [0.93, 0.86], [1, 0.66]],
    hw: [[0, 0.84], [0.12, 0.94], [0.5, 0.92], [0.88, 0.94], [1, 0.76]],
    cabin: { u0: 0.16, u1: 0.67, r0: 0.28, r1: 0.52, roof: 1.42, roofW: 0.72 },
    colors: { body: '#2a5fd1', accent: '#1b1c1f', stripe: '#1b1c1f', wheel: '#1f2023', trim: '#111', glass: '#0f141c' },
    livery: 'plain',
    extras: ['lipSpoiler', 'flares', 'quadExhaust', 'hoodVents'],
  },

  // ---- Vintage bay ----
  brackley: { // small British GT coupe, chrome bumpers, wire wheels
    length: 3.95, width: 1.55, wheelR: 0.32, wheelW: 0.17, ride: 0.18, wheelbase: 2.32,
    top: [[0, 0.82], [0.06, 0.86], [0.3, 0.86], [0.7, 0.82], [0.93, 0.76], [1, 0.6]],
    hw: [[0, 0.68], [0.1, 0.76], [0.5, 0.77], [0.9, 0.74], [1, 0.6]],
    cabin: { u0: 0.12, u1: 0.6, r0: 0.18, r1: 0.45, roof: 1.27, roofW: 0.76 },
    colors: { body: '#1f4d33', accent: '#d8d4c8', stripe: '#d8d4c8', wheel: '#d0d3d6', trim: '#cfd3d6', glass: '#1a2230' },
    livery: 'plain',
    extras: ['chromeBumpers', 'roundLights', 'wireWheels'],
  },
  thunder: { // big-block muscle fastback
    length: 4.9, width: 1.92, wheelR: 0.36, wheelW: 0.29, ride: 0.17, wheelbase: 2.9,
    top: [[0, 0.98], [0.05, 1.0], [0.25, 0.98], [0.62, 0.98], [0.95, 0.94], [1, 0.82]],
    hw: [[0, 0.88], [0.1, 0.95], [0.5, 0.94], [0.9, 0.93], [1, 0.84]],
    cabin: { u0: 0.12, u1: 0.6, r0: 0.3, r1: 0.48, roof: 1.33, roofW: 0.74 },
    colors: { body: '#16171a', accent: '#f1efe8', stripe: '#f1efe8', wheel: '#c9cbcf', trim: '#c9cbcf', glass: '#1a2230' },
    livery: 'stripes',
    extras: ['hoodScoop', 'duckTail', 'chromeBumpers', 'sidePipes'],
  },
  comet: { // pony-car fastback in highland green
    length: 4.65, width: 1.82, wheelR: 0.35, wheelW: 0.26, ride: 0.17, wheelbase: 2.75,
    top: [[0, 0.95], [0.05, 0.98], [0.22, 0.96], [0.62, 0.95], [0.94, 0.9], [1, 0.76]],
    hw: [[0, 0.84], [0.1, 0.9], [0.5, 0.9], [0.9, 0.88], [1, 0.78]],
    cabin: { u0: 0.08, u1: 0.6, r0: 0.3, r1: 0.5, roof: 1.3, roofW: 0.74 },
    colors: { body: '#23402e', accent: '#c9cbcf', stripe: '#c9cbcf', wheel: '#c9cbcf', trim: '#c9cbcf', glass: '#1a2230' },
    livery: 'plain',
    extras: ['chromeBumpers', 'roundLights', 'duckTail', 'hoodScoop'],
  },
};

// The Rally Hall's real rally cars (legends-art.js) join the same table.
import { LEGEND_CARS } from './legends-art.js';
Object.assign(CARS, LEGEND_CARS);

export const CAR_COMMON = {
  tyre: '#16171a', brake: '#d33a2b', disc: '#77797d', grille: '#0d0e10',
  head: '#fffbe8', tail: '#d0141a', plate: '#f4f1e6', chrome: '#d9dde2', interior: '#151619',
};
