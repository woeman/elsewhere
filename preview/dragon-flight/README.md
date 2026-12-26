# A soar on the Welkin: dragon cloud flight (PROPOSED preview)

Status: **PROPOSED**. Not canon. A web preview of the dragon-riding world, so Will can try it
without his Mac. One page, `index.html` (three.js 0.160 from jsdelivr). The Unity port is in `unity/Assets/Elsewhere/Scripts/Welkin/` (see the end of this file).

Name ideas, in the style of "a rove on the Wend": **a soar on the Welkin** (used here; welkin = the vault of the sky),
with the cloud sea called **the Fleece**. Others: "a stoop on the Fleece", "a wheel on the Lofts", "a climb on the Blanch".
The Wander launcher's placeholder card says "a soar on the Cloudreach".

## What's in it
- **The dragon** uses the riding model from `Dragon.cs` as its base. Its shoulders, elbows, wrists and
  wing fingers move in sequence. The membrane flexes between the fingers and transmits warm sunlight.
  Flapping, banking and tucking use the existing flight state. Below 13 m the downstroke eases and
  the wrist sweeps back in a steep dive. [Wing tests and limitations](handoffs/wing-anatomy.md).
- **The rider** is The Commuter (`Commuter.glb`), playing Idle and Cast (when the dragon roars). If the model can't
  load, a hooded stand-in rides instead. The published preview carries a copy in `models/`; the repo copy is not
  duplicated here (see `.gitignore`).
- **Haven Isle** as a low-poly stand-in: castle with spires and lit windows, feasting hall, the jetty.
- **The sky by altitude:** sea level blue, darkening through deep blue to near black, stars and a Milky Way band
  coming out, a thin bright blue limb on the horizon, the horizon dropping away as the world curves.
- **Clouds:** a full cloud deck (300 to 470 m) of thousands of soft puffs near you and a shaded sheet out to the horizon,
  rivers of open sky in it, small fair-weather cumulus lower down, and towering cumulus (some with anvils) to weave between.
  Skies are clearer round the isle.
- **The grey:** inside cloud the view whites out, the wind muffles, and the sea and sky disappear.
  Burst out the top and the wind drops to near silence.

## Creative extras (not in the brief)
- **The glory:** above the Fleece with the sun behind you, the dragon's shadow falls on the cloud tops ringed by a
  small rainbow halo (a real effect pilots see).
- **Sunlight through the gaps:** the sea under the deck is grey except where light falls through holes in the clouds.
- **Wing membranes glow** when the sun shines through them toward you.
- **Cloud rays:** a pod of pale, translucent sky creatures gliding just over the Fleece in a wide circle round the isle,
  2 km out. Their spots glow at dusk.
- **A ringed moon**, faint from the sea and clear from the thin sky.
- **Look back** (RB or B): the camera swings round to show the world you climbed out of.
- **Wingtip vapour trails** at speed and leaving cloud, **sea spray** when skimming the water, a **roar** with screen shake.
- **Three lights** (golden hour, high noon, dusk) on Y or T, all in one `ART` block at the top of the page for the art review.

## Controls
Controller first. Left stick climb, dive and bank; A or RT flap; B or LT stoop; right stick camera; RB look back;
X roar; Y light; Back return to the isle; Start (tap) pause. Hold Start (or press M) to go back to the Wander cards.
Keyboard: W/S climb and dive, A/D bank, Space flap, Shift stoop, I J K L camera, B look back, E roar, T light,
R return, Esc pause, V invert pitch, Q quality, H hide the HUD. Touch: drag on the left to steer, Flap and Dive buttons.

## Music hook for Cadence
`window.ElsewhereFlight`:
- `onZone(fn)` and the DOM event `elsewhere:flight-zone`: `{zone, previous, altitude, speed}` when the zone changes.
  Zones: `sea` (under the clouds), `cloud` (inside the grey), `above` (over the Fleece), `edge` (above 1,700 m, thin sky).
- `state`: live `{zone, altitude, speed, inCloud, climb, flapping}` for intensity.
- `musicInput`: a Web Audio node; music connected here is muffled in cloud automatically.
- `setStems({sea, cloud, above, edge})`: AudioBuffers crossfaded by zone. The pause menu can load test files
  (one track, or files named with the zone).

## Watch me play
`?watch=1` flies itself with a virtual controller (`../shared/watch.js`), so the game's own flight does the work.
Styles (`&style=`): `wander` (about 20 minutes, 14 chapters), `playful`, `dusk` and `heights` (4 to 7 minutes each). `&chapter=n` plays one.
Watch mode also dresses the world; normal play is untouched:
- `watch-look.js`: ray-marched clouds in the same weather, a deeper sea, high cirrus, light shafts, shadows, ribbons and spray.
- `watch-isle.js`: Haven Isle in stone, woods and lanterns, the harbour, sea stacks, an arch, boats, gulls, whales, cloud rays with real bodies.
- `watch-dragon.js`: one continuous scaled hide over the same skeleton, a carved head and jaw, legs, blinking eyes.
- `watch-run.js`: the pilot, the cameras and the chapters.

## Tested vs assumed
Earlier build tested in headless Chrome (software GL): the page builds with no script errors; screenshots from sea level, under the
deck, inside cloud, above the Fleece, 1,500 m and 2,600 m, in all three lights; a scripted flight with the keyboard
(climb with flaps from 70 m to 2,450 m in 70 s, level flight about 210 km/h, stoop to the 380 km/h cap, glide recovery);
zone events fire. Not tested: a real GPU, frame rate on a phone, a real controller, touch, the audio by ear.

## Unity port (19 Dec 2026, not yet played in the editor)
`Scripts/Welkin/` and `Resources/Welkin/` (five shaders and a shared `WelkinCommon.hlsl`). Built in code in a
runtime scene called "Welkin", like the Pale. The flight model, camera, sky, cloud deck, towers, the grey,
the glory, cloud rays, zones and audio use the same numbers as this page; `WelkinArt.cs` holds the same ART
block (sRGB hex), so a palette can be pasted across. Two ways in: the Wander card "dragon", or on Haven Isle
by blowing the dragon horn inside the twin peak lookout's stone ring (E / X). Landing (pause menu) goes back
to Haven Isle beside the horn. Music hook: `WelkinGame.ZoneChanged` and clips in `Resources/Welkin/Music`
named with a zone. Compile-checked with `tools/unity-typecheck`; the shaders and the look still need a run on
Will's Mac. Left out for now: the pitch-invert switch (Will wants nothing inverted), the quality toggle, touch.
