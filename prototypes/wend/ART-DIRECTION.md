# The Wend: art direction brief (for ChatGPT, or anyone restyling it)

Will asked for the Wend to be built so ChatGPT can put its own spin on the art. Everything about how the
Wend looks and talks lives in two files, apart from the rules of play:

| What | Change it in | Used by |
| --- | --- | --- |
| Colours, moods, glow, sizes and prop chances | `prototypes/wend/art.js` | the web preview, and Unity after export |
| The seafarer's lines, bottle notes, trick names, title cards | `prototypes/wend/lines.js` | the web preview, and Unity after export |
| Shapes (ship, seafarer, board, pixies, creatures) | `prototypes/wend/models.js` (web) and the `Build…` methods in `unity/Assets/Elsewhere/Scripts/Wend/` | each builder returns one object, so a loaded model can replace it |
| The accordion tune | `prototypes/wend/audio.js` (web) and `WendShanty.cs` (Unity); or drop a recording in as `MUSIC.track` / `Resources/Wend/wend-shanty` | |

After changing `art.js` or `lines.js`, run `node prototypes/wend/tools/export-for-unity.mjs` from the repo
root. It rewrites `unity/Assets/Elsewhere/Resources/Wend/wend-art.json` and `wend-lines.json`, which
Unity reads at start-up. Nothing in those files changes how the Wend plays.

## House rules (Elsewhere)

- Psychedelic low-poly dark fantasy: faceted, flat-shaded shapes, glowing accents, dusk-and-aurora skies.
- No cubes, no voxels, no blocky terrain, no pixel textures.
- The seafarer and the longship are placeholders until Will's Meshy picks are imported. Keep the
  seafarer drunk, Norse, cheerful and fluent in a sea-tongue nobody else has heard.

## What's open for a fresh take

1. **The three moods.** The Wend (teal sea under a pink and violet dusk), the Hush (silver, glass-calm,
   whispering) and the Brine (red-black, a storm that never breaks). Each is one entry in `ART.seas`.
   A fourth or fifth is welcome: copy an entry, give it a `verb` ("a rove", "a drift", "a reave") and a name.
2. **The islands.** Beach, dark rock and glowing moss, with mushrooms, crooked pines, crystals and ruined
   gothic spires. Colours and prop chances are in `ART.isles`.
3. **The magic.** Ramp, bowl and rolling-wave colours (`ART.magic`) tint the water where the warlock bends it.
4. **The pixies.** Colours, count, size and trail spacing (`ART.pixies`).
5. **The creatures.** Serpent, whale and kraken colours (`ART.creatures`). Their shapes are simple
   stand-ins; Meshy or hand-made models would lift them most.
6. **HUD.** Fonts and colours in `ART.hud` and the CSS at the top of `index.html`. Unity's HUD is a plain
   placeholder (`WendRove.OnGUI`) until the game has a real UI.

## How to hand back a review

Put notes, palettes or proposals in `prototypes/wend/reviews/` (one Markdown file per review, named
`YYYY-MM-DD-<who>.md`). Changes to `art.js` or `lines.js` can come as a branch of their own; Claude
will port anything Unity needs. Please don't change `game.js`, `sea.js` or the Unity physics in a
styling pass, so the feel stays the same while the look changes.
