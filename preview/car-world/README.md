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

## The Rally Hall (prototype, 20 Dec 2026)

Will asked (20 Dec, voice) for a showcase room in the garage with lots of real rally cars, naming the white Castrol
Celica with red and green, the red-and-white Mitsubishi Lancer and a Marlboro car. Branch `claude/rally-hall`.

- **Where**: a door at the back of the rally bay (west wall, lit sign "RALLY HALL"), or the **Rally Hall →** tab.
  Press **E** or controller **Y** in the garage to walk in.
- **The hall**: a long showroom with sixteen plinths down both sides of a timber-beamed aisle, oldest by the door,
  newest at the far end, a stage-map mural on the end wall, a tall year banner in each car's colours on the wall
  behind it, and a placard on a stand beside each plinth.
- **The cars** (in `legends.js` with their placard words and handling, shapes and paint in `legends-art.js`):
  1964 Mini Cooper S (Hopkirk, red with a white roof, #37), 1973 Alpine-Renault A110 (French blue),
  1976 Lancia Stratos HF (Alitalia), 1981 Ford Escort RS1800 (Rothmans, Vatanen), 1983 Lancia 037 (Martini),
  1985 Audi Sport quattro S1 E2, 1985 Peugeot 205 T16 E2, 1992 Lancia Delta HF Integrale (Martini),
  **1993 Toyota Celica GT-Four ST185 (Castrol)**, 1995 Subaru Impreza 555 (McRae), 1999 Toyota Corolla WRC
  (Castrol), **1999 Mitsubishi Lancer Evo VI (Marlboro, red with white, Mäkinen)**, **2003 Peugeot 206 WRC
  (Marlboro)**, 2004 Citroën Xsara WRC (Loeb), 2013 VW Polo R WRC (Ogier), 2022 Toyota GR Yaris Rally1
  (Rovanperä).
- **Controls**: left/right (stick, D-pad, A/D) goes to the next car down the aisle, up/down skips two, right stick
  or I/J/K/L looks round the car (L swings right, I looks up; never inverted), A / Enter takes it out on the Braes,
  B / Esc back to the garage.
- **Liveries** are painted on canvases that wrap each body (`livery.js`): the body is lofted as two halves with
  UVs so the right side mirrors the left while words read the right way. Sponsor names are plain lettering, not
  logos. `paint(P)` in `legends-art.js` is where to restyle one.
- **Not for public release as is**: the makes, sponsors and liveries are real trademarks (and two are tobacco
  brands). Fine for Will's private prototype; swap for originals before anything is shown in public.
- Tested in headless Chrome (software WebGL): the hall builds on first entry in about 3 s there, every car
  rendered and checked by screenshot, look-round keys, driving a hall car out onto the Braes. Not tested: a real
  controller, frame rate on Will's Mac, how each car feels.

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
