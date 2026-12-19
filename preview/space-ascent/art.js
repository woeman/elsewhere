// Art and naming for "a burn through the Veil".
// Everything a designer (ChatGPT's art pass) is likely to change lives here: names, captions,
// colours, sizes. Swap values freely; the code reads them at start-up.

export const ART = {
  activity: 'a burn through the Veil',
  world: 'the Veil',
  ship: 'the Rebethan',
  shipCredit: "Rustwave Courier by Bitslayer on Meshy (CC0). Shown here as a drawn stand-in until the model file is dropped in.",

  // World scale, in metres. The planet is small on purpose so the climb to orbit takes under a minute.
  planetRadius: 30000,
  cloudBase: 1500,
  cloudTop: 2300,
  ozone: 9000,
  veil: 14000, // edge of space

  // Times of day the player can cycle with T / L3. Sun elevation and azimuth in degrees at the quarters.
  times: [
    { name: 'Golden hour', elev: 2.5, azim: 200 },
    { name: 'High noon', elev: 62, azim: 170 },
    { name: 'Dusk', elev: -2.5, azim: 205 },
    { name: 'Night', elev: -40, azim: 240 },
  ],

  sea: { deep: [0.004, 0.03, 0.05], shallow: [0.02, 0.16, 0.17], foam: [0.85, 0.9, 0.92] },
  land: { sand: [0.62, 0.52, 0.36], grass: [0.16, 0.24, 0.09], rock: [0.24, 0.21, 0.19], snow: [0.85, 0.86, 0.9] },
  cityLights: [1.0, 0.62, 0.28],
  aurora: [[0.15, 1.0, 0.55], [0.6, 0.25, 1.0]],

  // Nebulas in the night sky: direction (roughly), colour, size.
  nebulas: [
    { dir: [0.55, 0.62, 0.55], col: [0.9, 0.25, 0.6], size: 0.38 },
    { dir: [-0.7, 0.35, 0.6], col: [0.15, 0.6, 0.85], size: 0.45 },
    { dir: [-0.2, -0.3, -0.93], col: [1.0, 0.5, 0.2], size: 0.32 },
    { dir: [0.4, 0.85, -0.35], col: [0.45, 0.3, 1.0], size: 0.3 },
  ],

  // The ringed giant that hangs in the sky (faint by day, huge from orbit).
  giant: { dir: [-0.45, 0.42, -0.79], distance: 1.6e7, radius: 1.5e6, bands: [[0.82, 0.62, 0.42], [0.55, 0.36, 0.25], [0.92, 0.84, 0.7]] },

  hull: { base: '#8c4a2b', rust: '#4f2617', paint: '#c9b08a', trim: '#3fc2b0', canopy: '#7fe8ff' },
  flame: { core: [0.75, 0.92, 1.0], edge: [1.0, 0.55, 0.2] },

  // Captions as you cross each layer (going up). Shown once per climb.
  layers: [
    { alt: -1e9, name: 'The launch pad, by the quarters' },
    { alt: 40, name: 'Low over the sea' },
    { alt: 1500, name: 'The cloud deck', say: 'Into the cloud deck' },
    { alt: 2300, name: 'Above the clouds', say: 'Above the clouds' },
    { alt: 5500, name: 'Stratosphere', say: 'The sky deepens' },
    { alt: 8500, name: 'The ozone layer', say: 'Through the ozone layer' },
    { alt: 9500, name: 'The thin blue', say: 'The thin blue' },
    { alt: 14000, name: 'The Veil', say: 'The Veil, edge of space' },
    { alt: 30000, name: 'Open space', say: 'Look back (B / circle)' },
  ],
};
