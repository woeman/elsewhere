// Every word the player reads lives here, so names can change without touching mechanics.
// Name proposals for Will: the activity/world pair rotates like the Wend's does.

export const NAMES = {
  activity: 'a ride on the Fray',
  rotations: ['a ride on the Fray', 'a foray on the Marches', 'a charge on the Fells'],
  world: 'the Fray',
  tagline: 'Somewhere, always, two hosts are meeting. Ride among them, or ride on.',
  portal: 'the Hoofstone',          // the standing-stone arch by the stable
  horse: 'Brannoch',                 // the warlock's horse
};

// One entry per battlefield. ids match fields.js and art.js.
export const FIELDS = {
  ford: {
    place: 'Glen of Corrach Bàn',
    battle: 'The Clash at the Ford',
    blurb: 'Highland glen, heather and a cold loch. Two hosts meet in the river.',
    hosts: ['the Thistle Host', 'the Ironwold Legion'],
    opening: 'Pipes in the glen. The lines have met at the ford.',
  },
  longbow: {
    place: 'Hollowmere Wood',
    battle: 'The Mud and the Longbows',
    blurb: 'A ploughed field between two autumn woods. Bowmen behind stakes; knights in the mud.',
    hosts: ['the Greenmantle Bowmen', 'the Gilded Chivalry'],
    opening: 'The Gilded Chivalry wade into the mud. The bowmen draw.',
  },
  steppe: {
    place: 'the Sea of Grass at Khorvan',
    battle: 'The Ring of Wagons',
    blurb: 'Endless steppe at golden hour. Wind riders circle a wagon fort.',
    hosts: ['the Wind Riders', 'the Brass Concord'],
    opening: 'Hoofbeats like rolling thunder. The riders circle the wagons.',
  },
  pass: {
    place: 'Skarnhold Pass',
    battle: 'The Night of Ladders',
    blurb: 'A wall across a mountain pass at dusk. A torchlit horde against the wardens.',
    hosts: ['the Wardens of the Pass', 'the Ashen Throng'],
    opening: 'Ten thousand torches in the pass. The ladders go up.',
  },
};

export const FIELD_ORDER = ['ford', 'longbow', 'steppe', 'pass'];

export const HOME = {
  place: 'Haven Isle · the stable by the jetty',
  blurb: 'The waterside start, beside the boat shed. Ride through the Hoofstone to find a battle.',
};

export const SPELLS = {
  fireball: { name: 'Fireball', blurb: 'A bolt of fire that bursts among a rank.' },
  thunder:  { name: 'Thunderstroke', blurb: 'Call lightning down where you look.' },
  gale:     { name: 'Gale', blurb: 'A wall of wind that throws a line back.' },
  hearten:  { name: 'Hearten', blurb: 'Bless the nearest host: they fight on, unafraid.' },
};

export const PACES = ['Standing', 'Walk', 'Trot', 'Canter', 'Gallop', 'Flat out'];

export const LINES = {
  drawEye: (host) => `You have drawn the eye of ${host}. Their archers turn.`,
  hearten: (host) => `${host} take heart.`,
  rout: (host) => `${host} break and run!`,
  reinforce: (host) => `Fresh ranks join ${host}.`,
  victory: (host) => `${host} hold the field.`,
  stalemate: 'Both hosts are spent. The field falls quiet.',
  portalHint: 'Ride into the Hoofstone to choose another battle.',
  photo: 'Photo mode: right stick / I J K L to look, left stick / W A S D to drift, View or P to leave.',
};

export const HELP = {
  pad: [
    ['Left stick', 'Ride (where the camera looks)'],
    ['RT', 'Gallop · tap twice to go flat out'],
    ['LT', 'Rein in'],
    ['A', 'Jump'],
    ['Right stick', 'Camera'],
    ['X', 'Fireball'], ['Y', 'Thunderstroke'], ['B', 'Gale'], ['LB', 'Hearten'],
    ['RB', 'Hold to aim further'],
    ['View', 'Photo mode'], ['Menu', 'Battles, music, settings'],
  ],
  keys: [
    ['W A S D', 'Ride (where the camera looks)'],
    ['Shift', 'Gallop · tap twice to go flat out'],
    ['C', 'Rein in'],
    ['Space', 'Jump'],
    ['I J K L', 'Camera'],
    ['Q', 'Fireball'], ['E', 'Thunderstroke'], ['R', 'Gale'], ['F', 'Hearten'],
    ['Hold O', 'Aim further'],
    ['P', 'Photo mode'], ['Enter / Esc', 'Battles, music, settings'],
  ],
};
