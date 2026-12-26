# Space, filmed

The copy of the world that `?watch=1` plays. `../index.html?watch=1` sends you here. It has a richer ship, sky and
cabin and eleven sights that the normal game (one folder up) doesn't have; the rest of the modules are shared with it.

## The sights

Eleven places, only in the filmed copy for now: the normal game does not have them. Each shows as a bright star
from far off. Positions are in kilometres in `AT` at the top of `sights.js`; the page works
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
