/* =====================================================================
   PLANET SKATE · THEME (art data only)
   Every colour, glow and look-and-feel number lives here. ChatGPT (or
   anyone pitching an art direction) can copy this file, change values
   and drop it in: no game logic reads anything from it except art.js.
   Rule for Elsewhere: psychedelic low-poly dark fantasy. No cubes,
   voxels, blocky terrain or pixel textures.
   ===================================================================== */
window.SKATE_THEME = {
  name: 'Black Gyre Nocturne',

  // Rotating activity names (one picked per load), Wend/Pale style.
  titles: ['a sesh on the Orrery', 'a roll on the Drift', 'a grind on the Vault'],

  sky: {
    base: '#010005',
    horizonGlow: '#12041f',
    milkyCore: '#ffd9a8',
    milkyA: '#7a46ff',
    milkyB: '#ff4fc8',
    milkyDust: '#05010a',
    milkyNormal: [0.32, 0.88, 0.35],  // tilt of the galaxy band
    milkyWidth: 0.2,
    nebulae: ['#3a0b6e', '#0b3f6e', '#6e0b4a'],
    starCount: 7000,
    starColors: ['#ffffff', '#cfe0ff', '#ffe2bd', '#ffc2f2', '#b7fff4'],
    constellationColor: '#8ef0ff',
    constellationOpacity: 0.32,
    // Elsewhere constellations (names are placeholders for Will/ChatGPT)
    constellations: ['The Hooded Warlock', 'The Faceless Knight', 'The Longship', 'The Hen of Haven',
      'The Bell', 'The Drowned Crown', 'The Skater', 'The Coffin Coach', 'The Lantern']
  },

  blackHole: {
    horizon: 60,
    diskInner: 78,
    diskOuter: 265,
    diskTilt: 24,          // degrees against the orbit plane
    hot: '#fff4dc',
    mid: '#ff8a3c',
    cool: '#b02cff',
    edge: '#3b0f8a',
    photonRing: '#ffe3b0',
    halo: '#6a3cff',
    spin: 0.35,            // swirl speed
    light: { color: '#ffd6d0', intensity: 0.95 }
  },

  aurora: {
    colors: ['#2dffa8', '#3fc8ff', '#ff3fd2'],
    height: 0.55,          // × planet radius
    ringScale: 0.62,       // ring radius × planet radius
    strength: 0.85
  },

  ambient: { sky: '#7a5ac8', ground: '#1c0c2a', intensity: 0.8, starlight: '#8fb0ff', starlightIntensity: 0.38 },

  rider: {
    cloak: '#3a1450', cloakTrim: '#e7b4ff', skin: '#d9c2b0', hood: '#24092f',
    glow: '#8ef0ff', lantern: '#9ffcff', lanternRange: 16, lanternIntensity: 0.55,
    trousers: '#1c1230', shoes: '#efe6da'
  },

  fx: {
    trail: '#8ef0ff', popRing: '#ffd27a', land: '#ffe9a8', bail: '#ff3a5c',
    tether: '#8ef0ff', gyreReady: '#7dfcff', gyreIdle: '#c27bff', grindSpark: '#ffd27a',
    orbitLines: '#b98cff', orbitOpacity: 0.08
  },

  // One entry per planet id in world.js
  planets: {
    ossuary: {
      ground: ['#cdbfa6', '#a99579', '#7d6a58'], low: '#3b2a33', ramp: '#efe5d2', rampEdge: '#ff4f8b',
      bowl: '#e3d6bd', bowlDeep: '#9fd8d2', pad: '#d7c9b2', props: 'ossuary', accent: '#ff4f8b'
    },
    vesper: {
      ground: ['#3d3557', '#2b2442', '#1d1830'], low: '#120e1f', ramp: '#8f86b8', rampEdge: '#ffcf6a',
      bowl: '#7c74a6', bowlDeep: '#2ee0d1', pad: '#5c5385', props: 'vesper', accent: '#ffcf6a'
    },
    prism: {
      ground: ['#1b5a6e', '#12384f', '#0b2236'], low: '#071423', ramp: '#7ff6ff', rampEdge: '#ff5cf0',
      bowl: '#8fe9ff', bowlDeep: '#c65cff', pad: '#2a7d93', props: 'prism', accent: '#ff5cf0'
    },
    cinder: {
      ground: ['#2a1a1e', '#1c1014', '#3b1712'], low: '#0d0608', ramp: '#5a3a3a', rampEdge: '#ff6a1a',
      bowl: '#4a2e2e', bowlDeep: '#ff3d00', pad: '#3a2526', props: 'cinder', accent: '#ff6a1a', snake: '#ff5a1f'
    },
    hush: {
      ground: ['#c8d6f0', '#9fb3d8', '#6f84b0'], low: '#2b3458', ramp: '#eef5ff', rampEdge: '#7dfcff',
      bowl: '#d9e6ff', bowlDeep: '#6a7dff', pad: '#b8c8ea', props: 'hush', accent: '#7dfcff'
    }
  },

  // Boards on the wall of the skate room. Graphics are drawn by art.js
  // from these recipes, so new boards are just new entries.
  boards: [
    { name: 'Black Gyre', deck: '#140a1f', a: '#ff4fc8', b: '#7a46ff', motif: 'spiral', wheels: '#ffd27a' },
    { name: 'Bone Choir', deck: '#efe5d2', a: '#2b1a22', b: '#ff4f8b', motif: 'ribs', wheels: '#f5f0e6' },
    { name: 'Vesper Bell', deck: '#2b2442', a: '#ffcf6a', b: '#8f86b8', motif: 'bell', wheels: '#ffcf6a' },
    { name: 'Prism Eel', deck: '#0b2236', a: '#7ff6ff', b: '#ff5cf0', motif: 'waves', wheels: '#7ff6ff' },
    { name: 'Cinder Saint', deck: '#1c1014', a: '#ff6a1a', b: '#ffd27a', motif: 'flame', wheels: '#ff6a1a' },
    { name: 'Long Hush', deck: '#c8d6f0', a: '#2b3458', b: '#7dfcff', motif: 'stars', wheels: '#eef5ff' },
    { name: 'Faceless', deck: '#2a2a2e', a: '#c9c9d4', b: '#55556a', motif: 'visor', wheels: '#c9c9d4' },
    { name: 'Hen of Haven', deck: '#f2c14e', a: '#a3271c', b: '#2b1a12', motif: 'feather', wheels: '#a3271c' },
    { name: 'Drowned Crown', deck: '#0f3b3a', a: '#d9b45a', b: '#5fe0c8', motif: 'crown', wheels: '#d9b45a' },
    { name: 'Moth Lantern', deck: '#3b2a12', a: '#ffe9a8', b: '#9a6bff', motif: 'moth', wheels: '#ffe9a8' },
    { name: 'Acid Orrery', deck: '#16002b', a: '#b6ff3b', b: '#ff3bd4', motif: 'orbits', wheels: '#b6ff3b' },
    { name: 'Funeral Express', deck: '#101010', a: '#9fd8d2', b: '#5a1f6b', motif: 'rails', wheels: '#9fd8d2' }
  ],

  room: {
    wood: '#3a2618', woodDark: '#22150d', beam: '#2a1a10', floor: '#2e2016', lantern: '#ffb766',
    water: '#04121c', moon: '#cfe0ff', portalA: '#7a46ff', portalB: '#8ef0ff', portalC: '#ff4fc8'
  }
};
