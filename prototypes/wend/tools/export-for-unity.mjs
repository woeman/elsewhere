// Copies the prototype's art and words into the Unity project, so art.js and lines.js stay the one
// place to change them. Run from the repo root:  node prototypes/wend/tools/export-for-unity.mjs
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { ART } from '../art.js';
import { LINES } from '../lines.js';

const here = dirname(fileURLToPath(import.meta.url));
const out = join(here, '../../../unity/Assets/Elsewhere/Resources/Wend');
mkdirSync(out, { recursive: true });

// Unity's JsonUtility reads neither numbers as colours nor nested arrays, so colours become "#rrggbb"
// strings and arrays of colours become string arrays.
const hex = (v) => '#' + v.toString(16).padStart(6, '0');
function conv(v, key = '') {
  if (Array.isArray(v)) return v.map((x) => conv(x, key));
  if (v && typeof v === 'object') return Object.fromEntries(Object.entries(v).map(([k, x]) => [k, conv(x, k)]));
  if (typeof v === 'number' && Number.isInteger(v) && v > 255 && !/count|size|swell|Yaw|Intensity|Density|Chance|arch|Light/i.test(key)) return hex(v);
  return v;
}
const art = conv(ART);
writeFileSync(join(out, 'wend-art.json'), JSON.stringify(art, null, 1));

// Lines: JsonUtility can't read dictionaries, so the creature and trick maps become flat fields.
const lines = {
  intro: LINES.intro, seafarerName: LINES.seafarerName, idle: LINES.idle, boardOff: LINES.boardOff, boardOn: LINES.boardOn,
  trickBig: LINES.trickBig, bail: LINES.bail, whirlpool: LINES.whirlpool, albatross: LINES.albatross, ramp: LINES.ramp,
  bowl: LINES.bowl, roller: LINES.roller, isle: LINES.isle,
  serpent: LINES.creature.serpent, whale: LINES.creature.whale, kraken: LINES.creature.kraken,
  trickIds: Object.keys(LINES.tricks), trickNames: Object.values(LINES.tricks), combo: LINES.combo,
  bottles: LINES.bottles, drunk: LINES.drunk, toast: LINES.toast
};
writeFileSync(join(out, 'wend-lines.json'), JSON.stringify(lines, null, 1));
console.log('Wrote', join(out, 'wend-art.json'), 'and wend-lines.json');
