# a hoon on the Braes (car world prototype)

PROPOSED names: activity **"a hoon on the Braes"**, world **the Braes** (braes are Scottish hillsides; a hoon is a fast,
loose drive). Rotating alternatives in the Wend style: "a tear on the Fells", "a run on the Strath". Will hasn't picked.

A playable web preview of Elsewhere's fourth roaming world: open-world driving in the spirit of a festival road-trip
racer, set in Scottish Highlands with chalk sea cliffs. Built 19 Dec 2026 from Will's voice brief. Not canon until Will
plays it; nothing here is merged.

Run: serve this folder with any static server (`npx http-server preview/car-world`) and open `index.html`.
`?q=low` lowers terrain detail, trees and shadows for slower machines.

## What's in it

- **The garage**, an add-on to the boat shed by the water: four bays, one per class, each with a turntable on a lift.
  Swap cars within a bay and they sink into the floor and rise again. The big door rolls up onto the car portal.
  Bays: rally (muddy floor, tyre stacks, stage map), hypercar (polished concrete, LED ring), sports saloon
  (charger, clean floor), vintage (wood planks, pegboard, record player playing a warm loop, armchair).
  The boat shed is visible through a doorway in the east wall.
- **Twelve original cars**, three per class. Rally: Kestrel WRX-7 (blue and gold, AWD), Moss Hatch R4, Taiga Group-S.
  Hypercar: Vesper Tauro V12, Rosso Ardente GTB, Corvo 765 Longtail. Sports saloon: Halden GT Fastback, Volta S Dual
  (electric), Ardent M Saloon. Vintage: Brackley B-GT (British GT), Thunderhead 427 and Comet Fastback 390 (muscle).
  No real brands or logos.
- **The Braes**: 3.2 km square of terrain. Highlands to the north with a glen cut through for the pass road, a loch
  with a castle on its island, rolling moor with Highland cattle to the east, pine and birch forest to the west,
  chalk downs and sheer white sea cliffs to the south, sheep, cottages, standing stones, a lighthouse.
- **Roads**: a 9 km tarmac ring (moor, mountain pass, forest edge, cliff-top coast road), a glen road past the loch,
  a gravel forest rally stage and a gravel moor track.
- **Seasons turn as you drive** (one season every 2.4 km): spring blossom and gorse, summer heather, autumn bracken
  and falling leaves, winter snow to the shore. In deep winter **the loch freezes and you can drive on the ice**.
  Grip drops on cold tarmac and snow. Turn the season by hand with LB or V.
- **Handling**: arcade-loose on purpose, four raycast spring wheels, a tyre model that lets the rear step out and
  catches it, yaw and drift assists, air levelling for jumps. Each car has its own power, grip, gravel grip, drive
  split, slide and assist (`catalog.js`).
- **Things to do**: three speed traps, three danger-sign jumps (built-in crests), two drift zones, skill chains for
  drifts and air (crash and you lose the chain), place names as you arrive, personal bests saved in the browser.
- **Sound**: synthesised engine voices per car (flat-four burble, V12 scream, muscle V8 lope, electric whine), tyre
  squeal, gravel, wind, impacts, horns, the garage lift and the vintage bay's record player. No sound files.
- **Music hook for Cadence**: `window.ElsewhereMusic.play(url | AudioBuffer)` and `.stop()`; the game ducks the engine
  under it. Cues fire as `elsewhere:music-cue` events (`garage`, `drive`, `season`).

## Controls

Controller first. Keyboard camera is I, J, K, L (no mouse).

| | Controller | Keyboard |
|---|---|---|
| Throttle / brake, reverse | RT / LT | W / S |
| Steer | Left stick | A / D |
| Handbrake | A | Space |
| Look around | Right stick | I J K L |
| Camera (chase, far, hood, bumper) | Y | C |
| Back on the road | X | R |
| Turn the season | LB | V |
| Horn / lights | RB / D-pad up | H / F |
| Map | View | Tab |
| Pause | tap Menu | Esc |
| Back to the Wander cards | hold Menu | M |
| Photo mode | | P |

In the garage: left/right (stick, D-pad, A/D) picks a bay, up/down swaps the car, A or Enter drives out.

## Where the hub fits

Agreed with the skate thread (in its frame: metres from the jetty root, jetty along +Z): the garage shares the boat
shed's west wall at X -36..-14, Z -10..-2, bay doors facing landward, forecourt and car portal around X -25, Z -18.
The horseback world's stable is on the east side. The Unity version of the garage and world is not built yet.

## Tested vs assumed

Tested in headless Chrome (software WebGL): loads with no errors (world builds in about 1.5 s), garage bay
switching and lift swaps, the drive-out through the portal, driving every class on the ring with a scripted driver,
seasons, frozen loch shader, HUD, minimap, toasts. **Not tested**: a real controller (Gamepad API code follows the
standard mapping), frame rate on Will's Mac, and how the handling feels in a human's hands. Expect tuning.

See `ART-DIRECTION.md` for how to restyle it.

## Unity port (claude/unity-polish-round2)

`unity/Assets/Elsewhere/Scripts/Car/` and `unity/Assets/Elsewhere/Resources/Car/` hold a full port, built in
code like the Pale and the Orrery (runtime scene "Braes"):

- CarWorld / CarNoise: the land, loch, cliffs, roads, activities and scenery, number for number. A dotnet
  harness matched the web's heights, road splines, activities and scenery counts exactly.
- CarPhysics: the handling, matched against physics.js to float precision on three cars.
- CarArt + shaders (CarLit, CarTerrain, CarWater, CarSky, CarFx): the four seasons, weather, castle,
  cottages, lighthouse, standing stones, portal, trees, sheep and Highland cattle.
- CarModel: the 12 original cars. CarGarage: the four bays, lifts and roller doors. CarAudio: synthesised
  engines and one-shots (music clips go in Resources/Car/Music).
- CarGame: garage, driving, cameras, speed traps, danger signs, drift zones, skill chains, minimap and map,
  pause menu, controls card. CarTrip: the Wander card "car" and a garage door on Haven Isle, on the shore
  behind the longship jetty, the next add-on past the board shed (26 m along the shore). E / X opens it.

Unity is left-handed, so the same numbers draw the world mirrored; only input-to-rotation signs flip, so
nothing is inverted (A / stick left turns left, L looks right, I looks up). Compile-checked with
tools/unity-typecheck; not yet run in the editor, so the shaders and look are untested.

## Watch me play

`index.html?watch=1` drives itself. `&style=hoon` (4½ minutes, drifts and jumps), `&style=sunday` (3½ minutes, slow roads) or `&style=grand` (17 minutes, fourteen chapters); `&chapter=2` plays one chapter alone. The driver uses the real controls and physics with a drift set-up on the car (more steering lock, tyres that let go more gently). None of it loads in normal play.

- `watch-runs.js`: what gets driven. Add a chapter here.
- `watch-run.js`: the driver and the cameras.
- `watch-show.js`, `watch-trees.js`, `watch-glass.js`: light, weather, smoke, trees, and the mirror on the loch.

A second set of drives lives in `watch-drive.js`, with its own picture in `watch-look.js`: `&style=long` (A Sunday drive: garage, moor,
pass, loch and castle, evening moor, forest stage, ice, snow, white cliffs, after dark), `sideways`, `cruise` or `flatout`. It has
painted rally and sports cars, the Commuter at the wheel, leafy trees, grass and flowers along the roads and weathered mountains.
`index.html` picks the set from the style (`Watch.ride`); with no style, either can come up.
