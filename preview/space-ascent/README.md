# a burn through the Veil (space flight prototype)

The seventh roaming world. The Rebethan lifts off the launch pad by the quarters on the home island's
sunset shore. Fly low over the sea and the cloud deck, or climb: the sky deepens through the cloud deck,
the stratosphere and a shimmering ozone layer to the Veil (the edge of space), and then you can turn
round and see the whole planet behind you.

Open `index.html` in a browser (it loads three.js r160 from jsDelivr). Controller first; keyboard works.
Press H in the page for the full control list.

## Controls

| | Controller | Keyboard |
|---|---|---|
| Lift off, thrust | RT | Space |
| Boost | A | Shift |
| Brake | LT | X |
| Pitch, turn | Left stick | W A S D or arrows; up raises the nose (V switches to flight-style) |
| Roll | LB / RB | Q / E |
| Camera | Right stick | I J K L |
| Look back at the world | hold B | hold B |
| Chase or cockpit view | X | C |
| Time of day | L3 | T |
| Radio tune (tap or hold to sweep) | D-pad left / right | , and . |
| Radio next / previous station | D-pad up / down | ] and [ |
| Radio on or off, volume | Y | N, - and = |
| Back to the pad | Back / View | R |
| Hide the HUD | R3 | P |
| Back to the Wander cards | hold Start | M |

## Files

| File | What it holds |
|---|---|
| `art.js` | Names, captions, colours, sizes, times of day, nebulas, the ringed giant. The art pass changes this file. |
| `stations.js` | The radio stations. Add Cadence's tracks here (see below). |
| `radio.js` | The cockpit radio: old-radio sound chain, static and whistle between stations, live-composed placeholder stations. |
| `world.js` | Sky, planet, sea, islands, cloud deck, ozone layer, aurora, giant, pad and quarters. |
| `shaders.js` | The atmosphere model (single Rayleigh and Mie scattering) shared by every surface. |
| `ship.js` | The Rebethan stand-in, the cabin seen from the seat, engine flames, heat sheath, and loading the real model. |
| `cosmos.js` | The deep sky (nebulas, dust lanes, star clouds), painted once into a cube map as the page loads, and the shared 3D noise. |
| `sights.js`, `sights/` | The places beyond the Veil (see below). `sights/kit.js` holds the shared stone, glow and dust. |
| `watch.js` | The runs that fly themselves (see below). |
| `main.js` | Flight, camera, input, HUD, sound effects. |

## The sights

Eleven places, all in the normal game too. Each is named on screen the first time you fly up to it, and shows
as a bright star from far off. Positions are in kilometres in `AT` at the top of `sights.js`; the page works
out of a planet 30 km in radius.

| Sight | What it is |
|---|---|
| The Reaching Hand | A drowned colossus's hand out of the sea, on the climb |
| The Veil | Curtains of light at the edge of space |
| The Broken Moon | A cracked moon with a molten heart, shedding a river of rubble |
| The Drowned Cathedral | A lit gothic ruin on a black lake that pours off its own edge |
| The Sleeper | A stone giant asleep round a small moon, breathing, its dreams streaming away |
| The Leviathan | A living, light-veined beast of the deep that swims a slow circle |
| The Long Comet | A splitting ice heart with a long double tail |
| The Well | A black hole with its disc, bending the sky and everything behind it |
| The Torn Canyon | A gorge through a glowing cloud, with lightning in the walls |
| The Orrery Gate | Turning brass rings and a tunnel that comes out at The Eye |
| The Eye | A nebula with an iris that watches the ship |

One sight is built per frame after the page opens and then kept; only those in view are drawn. Flying near a
solid one nudges the ship round it instead of through it. The giant and the hand are carved offline by
`CELL=0.018 node sights/carve.mjs`, which writes `sights/giant.bin` and `sights/hand.bin` (about 3.6 MB in all).

In space the ship now answers the stick faster at low speed, and the page lowers its drawing resolution by
itself if frames run slow. `?sky=256` paints a small, quick sky and holds the resolution still, for tests.

## Runs that fly themselves

Open with `?watch=1` (`preview/shared/watch.js` has all the options). No title, prompts, HUD or hints.

| Address | Run | Length | Chapters |
|---|---|---|---|
| `?watch=1&style=long` | The long way round | about 18 min | lift-off, the hand, the Veil, Leviathan, cathedral, Sleeper, rubble river, moon's heart, comet, Well, canyon, gate, Eye, home |
| `?watch=1&style=burn` | Full burn | about 3.5 min | river, heart, canyon, Well, Eye, all at speed |
| `?watch=1&style=drift` | Adrift | about 4 min | wide, slow shots: sunrise on the rim, Sleeper, Leviathan, lake, Well |
| `?watch=1&style=cockpit` | From the seat | about 3 min | through the Veil, the river, the nave and the tunnel from inside the cabin |

Add `&chapter=n` (from 0) to play one chapter by itself. The ship is really flown: `watch.js` steers it
through the same virtual controller a player would use. It is only placed somewhere new in the dark between
chapters.

## The real Rebethan

The ship is Meshy's "Rustwave Courier" by Bitslayer (CC0). The file is about 100 MB, too big for GitHub
and for this page, so the page draws a stand-in with the same proportions. To fly the real one, drop
`Meshy_AI_Rustwave_Courier_20261123_texture.glb` onto the page (or use H > Load Rebethan.glb). It is
sized to 14 m and turned nose-forward; F flips it if it faces backwards. A compressed copy saved as
`models/Rebethan.glb` next to `index.html` loads by itself.

## Radio stations

Each station has a frequency on the 88 to 108 dial. A station with `tracks` plays those files in order,
looping, through the radio sound. Put the files in `radio/` and list them, for example
`tracks: ['radio/lamplight-01.mp3', 'radio/lamplight-02.mp3']`. A station with no tracks plays its
placeholder generator. Audio files dropped on the page become new stations straight away (for trying
tracks before they are committed).

## Watch me play

`?watch=1` flies itself with a virtual controller (`../shared/watch.js`), using the game's own flight.
This crew (`watch-run.js`) stays by the planet: `voyage` (about 15 minutes, 12 chapters), `climb` (straight up and down again) and `orbit` (quiet orbit). The deep-sights crew (`watch.js`) flies `long`, `burn`, `drift` and `cockpit`.
`&chapter=n` plays one. Watch mode only: `watch-sky.js` (ray-marched clouds in the same coverage field, light shafts,
richer nebulas and isles), `watch-ship.js` (the stand-in Rebethan with a plated hull, framed cockpit and lit engines),
`watch-run.js` (the pilot, the cameras and the chapters).

## Tested

Headless Chrome with software WebGL (no GPU): every shader compiles; screenshots checked at the pad,
low over the sea, in and above the cloud deck, at the ozone layer, at the Veil, at 20 km and 80 km
looking back, at all four times of day; a scripted climb reaches the Veil in about 35 s with boost;
the radio starts, tunes and seeks without errors. Not tested: a real controller, real speakers, frame
rate on a real GPU, and a real Rebethan.glb. The sights and the runs were checked the same way, chapter by
chapter, on the same software renderer.

## Unity port (claude/unity-polish-round2)

- Code in `unity/Assets/Elsewhere/Scripts/Veil` (namespace `Elsewhere.Veil`), shaders in
  `Resources/Veil`. VeilNoise (noise.js), VeilArt (art.js + stations), VeilWorld (world.js: sky, planet,
  sea, islands, ten cloud layers, ozone, aurora, the ringed giant, puffs, the quarters and pad), VeilShip
  (ship.js stand-in hull with The Commuter in the seat; drops in `Resources/Models/Rebethan` if a model is
  added there), VeilRadio (radio.js at the sample level; Cadence tracks in `Resources/Veil/Radio/<key>`
  play through the same radio chain), VeilSfx (engine, wind, rattle, chimes), VeilGame (main.js: flight,
  cameras, spray, post, HUD, menu) and VeilTrip (runtime scene "Veil").
- Wander card `space` ("a burn through the Veil") goes straight in. On Haven Isle a flight console stands
  on the west side of the existing launch pad: E / X there. The island's own spaceship is unchanged.
- Mirroring: numbers port as is; steer, roll and camera yaw flip at the input so nothing is inverted.
- Post: ACES with `postExposure = log2(exposure / 0.6)` using the web's auto-exposure, Bloom, chromatic
  aberration, vignette, grain. The cloud whiteout and ozone flash are screen overlays; the heat shimmer
  is not ported.
- One change from the web: the ozone chime and flash fire at the "ozone layer" entry (8,500 m); the web
  compared with 9,000 m, which no layer has, so it never fired.
- Compile-checked only (tools/unity-typecheck). Not run in the Unity editor yet: shaders, look, depth
  precision with the 1e8 m far plane and frame rate are untested.
