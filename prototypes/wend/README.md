# A rove on the Wend (prototype)

Will, 19 Dec 2026: the warlock, bored in his quarters, goes for a rove on an endless sea. Each rove
takes the next of three names and moods: **a rove on the Wend**, **a drift on the Hush**, **a reave on
the Brine**. Sail a Norse longship steered by magic through archipelagos and whirlpools, past enormous
sea creatures and albatrosses, with a drunk Norse seafarer aboard. Bend the waves into ramps, bowls
and rolling waves, hop off onto a surfboard with pixies streaming behind, and land skate tricks.

Two builds share one design:

- **Web preview** (this folder): runs in any browser, no Unity needed. Open `index.html` through a
  local web server (`python3 -m http.server` here, then http://localhost:8000), or use the published
  preview link in the project thread.
- **Unity** (`unity/Assets/Elsewhere/Scripts/Wend/`): the same Wend inside the island game. Walk the
  jetty, board the longship (E), press F for a portal: the Wend is the first sea it offers.

## Controls

| | Keyboard | Pad (Unity) |
| --- | --- | --- |
| Sail or surf | W A S D, Shift for a gale or a boost | left stick, L3 |
| Camera | I J K L (drag also works on the web) | right stick |
| Hop off onto the board, or back aboard (within 22 m) | E | X |
| Bend the sea: ramp, bowl, rolling wave | 1, 2, 3 | d-pad up, d-pad down, right trigger |
| Ollie | hold Space and let go (longer hold, higher pop) | A |
| Tricks in the air | Z kickflip, X heelflip, R 360 flip, U hardflip, O impossible, G ghetto bird, P bigspin, N shove-it | B, X, RB, LB, LT, R3 |
| Spin in the air | A / D | left stick |
| Another sea (next mood) | Y | |
| Accordion on or off | 0 | |
| Back to the Wander cards | M | hold Start |
| Home to the jetty (Unity) | H | Start |

Land with the board straight or fully switch (a whole number of half turns), and with every trick
finished, or you bail and lose the combo. Tricks landed within 2.6 seconds of each other chain into a
combo, multiplied by its length.

## What's in it

- **Endless sea**: square chunks made ahead and dropped behind, each seeded from its square, so the
  same water always holds the same islands. About four chunks in ten hold an archipelago (3 to 8
  faceted islands with beaches, glowing moss, mushrooms, pines, crystals, ruined spires and sea arches,
  ringed by sea stacks); others hold a lone skerry. About one in three has a whirlpool that spins the
  ship and pulls the board in.
- **One height function** (`sea.js`, `WendSea.cs`) for the swell, the wave shapes, the whirlpools and
  the splash rings, so what you see is exactly what you ride.
- **Wave shaping**: a ramp ahead of you (with a lip that throws you into the air), a bowl to carve
  round, and a rolling wave from behind that you can surf on its face.
- **Surfing**: carving converts slide into speed, slopes pull you downhill, ramps and bowl lips launch
  you, the ollie pops off flat water.
- **Pixies**: a stream of them follows your path while you surf, more joining as your combo grows;
  they burst with sparkles when you land. Aboard, they circle the masthead.
- **Encounters** about every minute: a sea serpent arching through the swell, a whale breaching and
  barrel-rolling (its splash throws a ring wave), a kraken whose arms slam the water (each slam a ring
  wave you can ride).
- **Albatrosses** gliding round the ship with the odd slow wingbeat.
- **The seafarer** (placeholder figure for Will's Meshy pick): barks in his own sea-tongue, reacts to
  whirlpools, creatures, islands, tricks and bails, and sails the ship after you while you surf.
- **Accordion shanty**: an original jig in D minor with an oom-pah left hand, synthesised live.

### Ideas Claude added beyond the brief

- **He drinks to your tricks.** Every big trick, the seafarer raises his tankard. The drunker he gets
  (sober-ish, merry, sozzled, three sheets to the wind, legless), the more he sways, the worse he
  steers after you, and the faster the accordion plays. He sobers up slowly.
- **Messages in bottles** bob in about half the chunks. Sail or surf through one to read a note from
  someone the Wend got to first.
- **Creature waves**: the whale's breach and the kraken's slams make ring waves you can surf.
- **Three skies**: each mood has its own aurora, two moons and horizon band (web).
- **Riding switch**: land a half-turn and you ride switch, and the HUD says so.

## Tested and assumed

- Web preview: run headless in Chrome (software WebGL) at 1100x650. No console errors. Sailing,
  hop-off, a ramp launch (about 1.3 s of air at full boost), a 360 flip landed and scored, bowl,
  rolling wave, all three creatures and all three moods were checked by screenshot. About 3 ms of
  script per frame. Not yet tried on a phone or on Will's Mac.
- Unity: written and parsed for syntax, **not yet compiled or played**, because Will's Mac was offline.
  It hooks into the existing longship: `SeaRealms` gains the Wend as an endless sea, `Longship` gains
  `SailTowards` (the seafarer's autopilot), `Yaw`, `Speed`, `Main` and a rejoin path in `Launch`, and
  the old `WaveSea` hides itself in the Wend. Everything else is new files in `Scripts/Wend/`,
  `Resources/Wend/` and `Resources/ElsewhereWendLit.shader`. Expect a first compile to turn up small
  fixes.
- The seafarer, longship and creatures are code-built placeholders. No Meshy credits were used.

## Watch me play

`?watch=1` plays itself for the TV channel (`preview/shared/watch.js`). Styles: `long` (three seas, 13 chapters,
about 14 min), `surf`, `dusk`, `deep`. `watch-run.js` is the helmsman, the surfer and the cameras; they press the
game's own keys. `tv.js` is the picture (real water, moons, mist, spray, film finish). Normal play loads neither.
