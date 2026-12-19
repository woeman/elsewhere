# The Pale: art direction notes (for ChatGPT and anyone restyling it)

Will wants ChatGPT to put its own spin on the look. The mechanics never choose a colour or a shape:
**every look is in one file**, `art/pale-default.js`. To try a new direction:

1. Copy `art/pale-default.js` to `art/<your-pack>.js` (lower case, letters, digits and hyphens).
2. Change anything in it: the `palette`, the fog density, the sky shader, materials, and the model
   builders (`makeSaucer`, `makeRider`, `makeTunnel`, `makeSerac`, `makeFalls`, `makeFrozen`,
   `makeBridge`, `makeKickerFlags`, `makeWallShard`, `makeQuarters`, `makeTurnMarker`, `makeWisp`,
   `makeColossus`, `makeAvalanchePuff`, `particleMaterial`, `terrainColor`).
3. Keep each function's name and arguments; that's the only contract. Models face +z with their feet
   at y = 0. `makeRider` must offer `userData.setGear('ski'|'board')`, `userData.animate(...)` and
   `userData.shadow`; `makeSaucer` must offer `userData.pilot` and `userData.update(t, beamOn, beamLen)`.
4. Open `index.html?art=<your-pack>`. Nothing else changes.

House rules for Elsewhere: psychedelic low-poly dark fantasy. Faceted shapes; **no cubes, no voxels,
no blocky terrain, no pixel textures**. Keep it readable in thick fog: the run has to stay findable.

## What this first pass (Claude's, "Pale dusk") is going for

- A lavender-grey whiteout with an aurora only just showing through; snow that shimmers faintly
  cyan, magenta and gold; dark violet rock on the steeps; deep blue glowing crevasses.
- Ice that breathes: its glow drifts through blue, violet and teal.
- The warlock: deep violet robe with gold trim, a tall crooked hat, a hood with two glowing eyes and no
  face. Red skis or a teal board.
- At the Turn the fog warms toward rose, so the overturned world feels different.

## Open questions for a review

- Is the fog too thick or not thick enough? (`palette.fogDensity`)
- Should the snow be more saturated and psychedelic, or stay pale and let the ice carry the colour?
- The saucer: classic disc with a dome and chasing rim lights. Keep it, or give it an Elsewhere twist?
- Card art for the Wander launcher is `card.jpg` (a screenshot). A painted card would be better.

Put review notes in `preview/pale-ski/reviews/` (one Markdown file per review) on your own branch.
