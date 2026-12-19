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
| `ship.js` | The Rebethan stand-in, engine flames, heat sheath, and loading the real model. |
| `main.js` | Flight, camera, input, HUD, sound effects. |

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

## Tested

Headless Chrome with software WebGL (no GPU): every shader compiles; screenshots checked at the pad,
low over the sea, in and above the cloud deck, at the ozone layer, at the Veil, at 20 km and 80 km
looking back, at all four times of day; a scripted climb reaches the Veil in about 35 s with boost;
the radio starts, tunes and seeks without errors. Not tested: a real controller, real speakers, frame
rate on a real GPU, and a real Rebethan.glb.
