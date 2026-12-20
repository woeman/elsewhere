// All the words the player sees, in one place, so names can change without touching mechanics.
// Names are PROPOSED for Will to pick. The garage bays use no real car brands or models: every car
// there is an original design with an invented name. (The Rally Hall is the exception: real rally
// cars, at Will's request, private prototype only. Its words are in legends.js.)

export const WORDS = {
  // Activity + world, in the style of "a rove on the Wend" and "a drop on the Pale".
  // "Braes" are Scottish hillsides; a "hoon" is a fast, loose, slightly reckless drive.
  // ("burn" was the first idea, but the space world already uses "a burn through the Veil".)
  activity: 'a hoon on the Braes',
  rotating: ['a hoon on the Braes', 'a tear on the Fells', 'a run on the Strath'],
  world: 'the Braes',
  tagline: 'Highland roads, chalk cliffs, four seasons. Drive and the year turns.',

  garage: {
    title: 'The garage',
    subtitle: 'Off the boat shed, by the water',
    hint: 'Pick a bay, pick a car, then drive out through the portal.',
    drive: 'Drive out',
    portalOpen: 'The door rolls up. The portal is waiting.',
  },

  classes: {
    rally: { name: 'Rally', blurb: 'All-wheel drive, long travel, at home on gravel and mud.' },
    super: { name: 'Hypercar', blurb: 'Absurd power, wings and downforce. Tarmac only, really.' },
    sedan: { name: 'Sports saloon', blurb: 'Four doors, fast, planted. The all-weather all-rounder.' },
    vintage: { name: 'Vintage', blurb: 'Chrome, leather and torque. British GTs and big muscle.' },
  },

  seasons: ['Spring', 'Summer', 'Autumn', 'Winter'],

  places: [
    { name: 'Loch Ruadh', x: -40, z: -150 },
    { name: 'Bealach na Gaoithe pass', x: 420, z: -830 },
    { name: 'The White Cliffs', x: 60, z: 900 },
    { name: 'Caisteal Dubh', x: 120, z: -150 },
    { name: 'Coille Mhor forest stage', x: -980, z: -40 },
    { name: 'The moor road', x: 960, z: 120 },
    { name: 'Gull Head light', x: 850, z: 838 },
  ],

  hud: {
    speedUnit: 'mph',
    speedTrap: 'Speed trap',
    dangerSign: 'Danger sign',
    driftZone: 'Drift zone',
    best: 'best',
    reset: 'Back on the road',
    splash: 'Into the water',
    seasonTurns: 'The season turns',
  },
};
