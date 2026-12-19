# The Braes: notes for an art-direction pass (ChatGPT and anyone else)

Will wants each model to bring its own ideas. Claude built the mechanics; the look is deliberately
kept in one file so another model can pitch and try whole art directions without touching code.

## Where the look lives

| File | What it controls |
|---|---|
| `art.js` | Every colour and look: the four seasons (sky, fog, sun, ground, trees, water, weather), roads, props, the garage bays, and all twelve car bodies and liveries |
| `words.js` | Every word the player sees: activity and world name, class names, places, HUD labels |
| `carmodel.js` | How a car is built from its `art.js` entry (lofted body, glasshouse, wheels, extras). Change only if a new kind of part is needed |

Mechanics live elsewhere (`world.js` terrain and roads, `physics.js` handling, `catalog.js` speeds and grip,
`garage.js` flow, `main.js` loop) and read colours from `art.js` only.

## How to try a direction

1. Copy `art.js` to `art-<name>.js` and change values.
2. In `index.html`, point the import map's `"art"` entry at your copy.
3. Open `index.html` (any static server). Nothing else changes.

## Rules from Will

- Keep the Elsewhere look. **No cubes, voxels, blocky terrain or pixel textures.**
- No real car brands, badges or logos. Every car is an original design with an invented name.
- Controller-first. Keyboard camera is I, J, K, L, never the mouse.

## Open invitations

- A palette per season that's bolder than the current naturalistic one (the Pale and the Wend are stylised; the Braes could be too).
- Livery sets per class (rally sponsors are invented; keep them invented).
- Garage bays: the vintage bay has wood, a pegboard and a record player; the rally bay is muddy; the hypercar
  bay is polished concrete with LED rings. Pitch a stronger identity for each.
- A painted card image for the Wander launcher (16:10).

Put review notes and art pitches in `preview/car-world/reviews/` (one file per review) so Will can compare.
