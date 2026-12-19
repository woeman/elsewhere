// ============================================================================
//  THE WEND — ART DIRECTION FILE
//  Everything that decides how the Wend LOOKS lives here, and nothing that
//  decides how it PLAYS. Change any colour, size or style knob below and the
//  game picks it up on reload; no other file needs touching.
//
//  ChatGPT (art/UI lead): this file is yours to restyle. Add a whole new look
//  by copying one of the SEAS entries, or swap the shared palettes further
//  down. See prototypes/wend/ART-DIRECTION.md for the review brief.
//
//  House rules for Elsewhere: psychedelic low-poly dark fantasy. Faceted,
//  flat-shaded shapes. No cubes, no voxels, no blocky terrain, no pixel
//  textures.
// ============================================================================

export const ART = {
  // How much every shape glows in its own colours, so the low-poly forms read
  // against the dark (0 = lit only by the moons). The sea has its own amount.
  look: { selfLight: 0.32, seaSelfLight: 0.3 },

  // ---------------------------------------------------------------- the seas
  // Will: "let's just rotate between the three". Each rove picks the next one.
  // name: shown on the title card. verb: "a rove / a drift / a reave".
  // swell is the only gameplay-ish number here (wave height in metres); the
  // rest is mood.
  seas: [
    {
      id: 'wend', verb: 'A rove', name: 'the Wend',
      blurb: 'An endless sea that bends wherever it likes.',
      skyTop: 0x0b0620, skyMid: 0x3a1352, skyHorizon: 0xff6a9a, skyBand: 0x3ff2e0,
      fog: 0x4a1c5c, fogDensity: 0.0042,
      waterDeep: 0x10406a, waterShallow: 0x23a6b0, waterCrest: 0x9ffcff, waterGlow: 0x4a1a8a,
      foam: 0xf2e9ff, sun: 0xff9ad6, sunIntensity: 1.4, ambient: 0x5a3a8a, ambientIntensity: 0.9,
      moon: 0xffe6b0, moon2: 0x7ff6ff, aurora: [0x3ff2e0, 0xff4fd8, 0x8a5bff],
      swell: 1.25, windYaw: 35
    },
    {
      id: 'hush', verb: 'A drift', name: 'the Hush',
      blurb: 'A glass-calm sea where nothing speaks above a whisper.',
      skyTop: 0x10142a, skyMid: 0x4a4a7a, skyHorizon: 0xd8c8ff, skyBand: 0xb0fff0,
      fog: 0x7a7aa6, fogDensity: 0.0055,
      waterDeep: 0x24385e, waterShallow: 0x6a8cbc, waterCrest: 0xe8f0ff, waterGlow: 0x2a3a7a,
      foam: 0xffffff, sun: 0xe0e0ff, sunIntensity: 1.1, ambient: 0x7a7aa8, ambientIntensity: 1.0,
      moon: 0xffffff, moon2: 0xd0b0ff, aurora: [0xb0fff0, 0xd8c8ff, 0x9ab8ff],
      swell: 0.7, windYaw: -20
    },
    {
      id: 'brine', verb: 'A reave', name: 'the Brine',
      blurb: 'A red-black sea with teeth, and a storm that never quite breaks.',
      skyTop: 0x080305, skyMid: 0x3a0a14, skyHorizon: 0xff5a2a, skyBand: 0xffd25a,
      fog: 0x4a1418, fogDensity: 0.0048,
      waterDeep: 0x10241e, waterShallow: 0x2a6a52, waterCrest: 0xffb89a, waterGlow: 0x5a0a1a,
      foam: 0xffe0d0, sun: 0xff7a4a, sunIntensity: 1.5, ambient: 0x6a2a2a, ambientIntensity: 0.8,
      moon: 0xff9a6a, moon2: 0xffd25a, aurora: [0xff3a3a, 0xffb02a, 0xff4fd8],
      swell: 1.9, windYaw: 80
    }
  ],

  // ------------------------------------------------------------- archipelagos
  isles: {
    sand: 0xd8b8a0, rock: 0x2a2238, rockLight: 0x4a3a5a, moss: 0x1fbf8f, mossGlow: 0x3ff2c0,
    pine: 0x0f3a3a, mushroomCap: [0xff4fd8, 0x8a5bff, 0x3ff2e0, 0xffb02a], mushroomStem: 0xf0e0ff,
    ruin: 0x6a5a7a, ruinGlow: 0xff9ad6, crystal: 0x7ff6ff,
    // Chances per island (0..1) of each kind of prop.
    spireChance: 0.35, mushroomChance: 0.55, crystalChance: 0.3, arch: 0.25
  },

  // ---------------------------------------------------------------- the ship
  longship: {
    hull: 0x3a2418, hullDark: 0x24140c, trim: 0xc8a050, sail: [0x8a1a3a, 0xf0e0c0],
    shield: [0xc8303a, 0x2a6ab0, 0xe0c050, 0x2a8a5a], shieldBoss: 0xd8c8a0,
    dragon: 0x2a5a4a, dragonEye: 0xff4fd8, runes: 0x3ff2e0, oarGlow: 0x7ff6ff
  },

  // ---------------------------------------------------------------- the folk
  warlock: { robe: 0x2a1a4a, robeTrim: 0xff4fd8, skin: 0xc8a8a0, hat: 0x1a1030, orb: 0x7ff6ff },
  // PLACEHOLDER: Will has a Meshy model hearted for the seafarer. Until it is
  // imported this simple figure stands in.
  seafarer: { coat: 0x6a3a1a, beard: 0xe0a040, skin: 0xe0a090, helm: 0x8a8a9a, tankard: 0xc8a050, nose: 0xff6a6a },

  surfboard: { deck: 0xf0e0ff, rail: 0xff4fd8, stripe: 0x3ff2e0, glow: 0x7ff6ff },

  pixies: {
    count: 14, colours: [0xff4fd8, 0x3ff2e0, 0xffe06a, 0x9a7aff, 0x7aff9a], size: 0.55,
    sparkle: 0xffffff, trailSpacing: 0.9
  },

  // --------------------------------------------------------------- creatures
  creatures: {
    serpent: { body: 0x1a3a4a, belly: 0x3ff2c0, fin: 0xff4fd8, eye: 0xffe06a },
    whale:   { body: 0x2a2a4a, belly: 0xb0a0d0, glow: 0x3ff2e0 },
    kraken:  { body: 0x5a1a3a, sucker: 0xffb0d0, glow: 0xff4fd8 },
    albatross: { body: 0xf0f0f0, wingTip: 0x1a1a2a, beak: 0xffc860 }
  },

  bottle: { glass: 0x7ff6c0, cork: 0xc8a050, glow: 0x3ff2e0 },

  // ------------------------------------------------------------ wave shaping
  magic: { ramp: 0x3ff2e0, bowl: 0xff4fd8, roller: 0xffe06a, whirl: 0x9a7aff },

  // ------------------------------------------------------------------- HUD
  hud: {
    font: '"Cinzel Decorative", "Cinzel", Georgia, serif',
    bodyFont: '"Alegreya Sans", system-ui, sans-serif',
    ink: '#f2e9ff', accent: '#3ff2e0', accent2: '#ff4fd8', panel: 'rgba(14,6,30,0.62)'
  }
};
