// MECHANICS: the car list and how each car drives. Looks live in art.js under the same id.
// Handling is arcade-loose on purpose ("feel like Forza"): high grip, easy slides, strong assists.
//
// power: peak drive force in kN at the wheels (before gearing feel)
// top: top speed in km/h
// grip: tyre grip multiplier on tarmac; dirtGrip: multiplier on gravel and grass
// drive: share of drive to the rear (0 = front, 0.5 = even AWD split, 1 = rear)
// slide: how readily the rear lets go (0..1), assist: counter-steer and yaw help (0..1)
// downforce: extra grip at speed; susp: suspension softness (rally is soft, long travel)

export const BAYS = ['rally', 'super', 'sedan', 'vintage'];

export const CATALOG = [
  // Rally: AWD, soft, loves gravel
  { id: 'kestrel', bay: 'rally', name: 'Kestrel WRX-7', year: 2004, mass: 1300, power: 11.5, top: 215, grip: 1.0, dirtGrip: 1.0, drive: 0.55, slide: 0.55, assist: 0.7, downforce: 0.25, susp: 1.0, sound: 'flat4' },
  { id: 'moss', bay: 'rally', name: 'Moss Hatch R4', year: 1999, mass: 1150, power: 9.5, top: 200, grip: 1.0, dirtGrip: 0.98, drive: 0.5, slide: 0.6, assist: 0.75, downforce: 0.15, susp: 1.0, sound: 'inline4' },
  { id: 'taiga', bay: 'rally', name: 'Taiga Group-S', year: 1986, mass: 1100, power: 13.0, top: 220, grip: 0.95, dirtGrip: 0.95, drive: 0.65, slide: 0.75, assist: 0.55, downforce: 0.2, susp: 0.95, sound: 'turbo5' },

  // Hypercars: RWD/AWD, huge power, low, stiff, aero
  { id: 'vesper', bay: 'super', name: 'Vesper Tauro V12', year: 2025, mass: 1550, power: 22.0, top: 345, grip: 1.15, dirtGrip: 0.55, drive: 0.6, slide: 0.5, assist: 0.75, downforce: 1.0, susp: 0.35, sound: 'v12' },
  { id: 'rosso', bay: 'super', name: 'Rosso Ardente GTB', year: 2023, mass: 1500, power: 19.5, top: 330, grip: 1.1, dirtGrip: 0.55, drive: 1.0, slide: 0.7, assist: 0.7, downforce: 0.8, susp: 0.4, sound: 'v8hi' },
  { id: 'corvo', bay: 'super', name: 'Corvo 765 Longtail', year: 2024, mass: 1350, power: 20.5, top: 335, grip: 1.15, dirtGrip: 0.5, drive: 1.0, slide: 0.65, assist: 0.7, downforce: 1.0, susp: 0.35, sound: 'v8hi' },

  // Sports saloons: planted, quick, all-weather
  { id: 'halden', bay: 'sedan', name: 'Halden GT Fastback', year: 2022, mass: 1800, power: 13.5, top: 270, grip: 1.05, dirtGrip: 0.75, drive: 0.7, slide: 0.55, assist: 0.8, downforce: 0.35, susp: 0.6, sound: 'v6' },
  { id: 'volta', bay: 'sedan', name: 'Volta S Dual', year: 2024, mass: 2000, power: 17.0, top: 260, grip: 1.05, dirtGrip: 0.8, drive: 0.55, slide: 0.35, assist: 0.9, downforce: 0.3, susp: 0.6, sound: 'electric' },
  { id: 'ardent', bay: 'sedan', name: 'Ardent M Saloon', year: 2021, mass: 1700, power: 14.5, top: 285, grip: 1.08, dirtGrip: 0.72, drive: 0.85, slide: 0.7, assist: 0.7, downforce: 0.4, susp: 0.55, sound: 'inline6' },

  // Vintage: British GT and big muscle sharing the bay
  { id: 'brackley', bay: 'vintage', name: 'Brackley B-GT', year: 1967, mass: 1000, power: 6.0, top: 170, grip: 0.85, dirtGrip: 0.8, drive: 1.0, slide: 0.6, assist: 0.6, downforce: 0.0, susp: 0.8, sound: 'inline4old' },
  { id: 'thunder', bay: 'vintage', name: 'Thunderhead 427', year: 1969, mass: 1650, power: 13.0, top: 240, grip: 0.82, dirtGrip: 0.75, drive: 1.0, slide: 0.9, assist: 0.5, downforce: 0.0, susp: 0.85, sound: 'v8muscle' },
  { id: 'comet', bay: 'vintage', name: 'Comet Fastback 390', year: 1968, mass: 1500, power: 11.0, top: 225, grip: 0.84, dirtGrip: 0.78, drive: 1.0, slide: 0.85, assist: 0.55, downforce: 0.0, susp: 0.85, sound: 'v8muscle' },
];

// The Rally Hall's line-up drives on the same physics (legends.js). They are not in a bay.
import { LEGENDS } from './legends.js';
CATALOG.push(...LEGENDS);

export const byId = Object.fromEntries(CATALOG.map(c => [c.id, c]));
export const carsInBay = bay => CATALOG.filter(c => c.bay === bay);
