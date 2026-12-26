# A drop on the Pale (web preview)

Also called **a schuss on the Rime** and **a shred on the Hoar**: the name rotates each time you open
it and at every bottom. Will's brief (19 Dec 2026, voice call): leave the quarters, take a small
one-person flying saucer over an endless, super-foggy glacial mountain range, drop out anywhere and
ski or snowboard. Glacial obstacles: icebergs, ice tunnels to ride up and round in 360s, crevasses and
thin ice bridges, frozen waterfalls to grind, things frozen in the ice, avalanches to race. At the
bottom the world turns over slowly so you are looking down at the sky with the peaks at the bottom.
Music: intense liquid drum and bass alternating with progressive metal, heavy distortion and insane
guitar solos while riding.

Status: **PROPOSED** prototype on a `claude/` branch. Not canon, not merged.

## Run it

It uses ES modules, so it needs a local web server (double-clicking `index.html` won't work):

```
cd preview
npx http-server -c-1      # or: python3 -m http.server
# then open http://localhost:8080/pale-ski/
```

Everything it needs is in this folder (three.js r170 is vendored in `vendor/`, MIT licence). The two
Google Fonts fall back to system fonts offline.

## Controls (keyboard only, no mouse; gamepad works too)

| | Keyboard | Gamepad |
|---|---|---|
| Saucer | W S fly, A D turn, R F climb and sink, Shift boost, **Space drop out** | left stick, bumpers or d-pad up/down climb, RT boost, A drop |
| Riding | A D carve, W tuck (skates when slow), S brake, Space jump | left stick, RT tuck, LT brake, A jump |
| In the air | A D spin, W S flip, Shift grab | stick spins and flips, bumpers grab |
| Look | **I J K L** (drifts back when you let go) | right stick |
| Other | E call the saucer (beam up), B skis or snowboard, R reset, N music, P pause, H help | B saucer, X gear, Y reset, Start pause |
| Wander | **M** back to the Wander cards (when beside the launcher) | hold Start |

## What's in it

From Will's brief:
- Quarters: a gothic tower on a rock spire; the warlock walks out and is beamed into the saucer.
- The saucer: small, conventional, one person. Fly anywhere, drop anywhere, call it back with E.
- Endless glacial valleys (U-shaped, with jagged aretes), never-ending in every direction, in thick fog.
- Skis and a snowboard with different handling. Carving, tuck, brake, ollie, spins, flips, grabs,
  switch landings.
- Ice tunnels you can ride up the wall, over the roof and back down (Tunnel 360).
- Crevasses (fall in and you're swallowed) with thin ice bridges, and a cornice lip so a fast line can
  jump the gap.
- Frozen waterfalls with a grindable ice lip.
- Seracs and icebergs to dodge; blocks of ice with things frozen inside (a mammoth, a longship, a
  giant hand, an eye, a serpent, a bell).
- Avalanches that start uphill and chase you down the valley.
- **The Turn**: every 2.4 km the slope flattens into a hollow ringed by pale monoliths. Ride through it
  and the world turns over slowly (about 7 s, eased; Slow, Normal or Off on the title screen). The sky
  is then below you, the peaks hang at the bottom of the view and you ride "up" the mountain. The next
  Turn rights it again. Steering stays screen-relative so left is still left.
- Music, made live in the browser: chilled liquid DnB in the saucer; while riding, 16 bars of full
  liquid DnB (174 bpm, rolling breaks, reese, pads, vocal pad) alternate with 16 bars of prog metal in
  7/8 (150 bpm, doubled distorted rhythm guitars, djent kick unison, polymeter hats). The shred lead
  (runs, sweeps, tapping, bends) comes in after four bars and gets faster with speed, air and tricks.
  An avalanche forces metal with blast beats.

Claude's own additions (Will asked to be surprised):
- **Rime wisps**: chains of seven frost spirits along good lines and arcing over kicker lips. Each one
  rings the next note of a pentatonic run; collect the whole chain for a bonus.
- **The Hoarwalker**: now and then a colossal horned figure walks beside you, 120 m off, only ever a
  shape in the fog. It does nothing. Probably.
- **The aurora breathes with the kick drum** (very faint through the fog, brighter when it thins).
- Prayer-flag pennants mark kicker lips so you can find them in the whiteout.
- The saucer shadows you overhead while you ride, and the frozen longship is a nod to the Wend.
- Score and combo: spins, flips, grabs, Big air, Crevasse gap, Ice bridge, Frozen falls grind,
  Tunnel 360, Tunnel wallride, Wisp chain, Outran the avalanche, and a bonus at each Turn.

## Where things live

| File | What |
|---|---|
| `world.js` | The range as pure functions of position: valleys, the hollows, every feature (kickers, crevasses, tunnels, seracs, falls, frozen blocks). No art. |
| `rider.js` | Skis and board physics: snow, tunnel walls, rails, air, landings, crashes. |
| `saucer.js` | Flying, following, pickup swoop. |
| `terrain.js` | Streams terrain chunks and feature meshes round the player. |
| `music.js` | The synth band, the director (which style when), sound effects, and the Cadence hook. |
| `game.js` | Modes (title, intro, saucer, ride, pickup), cameras, the Turn, avalanche, scoring, HUD. |
| `art/pale-default.js` | **All the looks**: palette, fog, sky, materials and every model. See `ART-DIRECTION.md`. |
| `cadence/` | Drop rendered Cadence tracks here to replace the synth. See `cadence/README.md`. |

## Tested and not tested

Tested in headless Chrome (software WebGL) by stepping the game clock: title, intro, flying, the drop,
riding a valley by autopilot, a Tunnel 360, a crevasse gap via the cornice, the frozen falls grind,
an avalanche chase, wisps, and the world turning over at the Turn and the name rotating.

Not tested: real-time feel at 60 fps on a real GPU, real speakers (the music was checked for errors,
not listened to), a physical gamepad, and phones (there are no touch controls).

## In Unity (Haven Isle)

The same world is ported to C# in `unity/Assets/Elsewhere/Scripts/Pale/` (namespace `Elsewhere.Pale`).
Nothing needs setting up in the editor: no scene file, prefab or asset besides the Wander card picture.

- **Getting there**: a floating pad on the water at about (86, 34) in the island file's coordinates, with
  floating stepping stones from the shore and a small one-person saucer parked on it. E / X beside the
  saucer boards it; it beams you up and lifts off, and the Pale opens. Or pick the Pale card in Wander.
- **Getting back**: H (or View on a controller) while flying the saucer lands you back on the pad.
  M / hold Start goes back to Wander as everywhere else.
- `PaleLand.cs` / `PaleNoise.cs` are the world; checked against `world.js` at 35,000 points (identical
  heights, features in the same places). `PaleRider.cs` and `PaleSaucer.cs` are the physics.
- `PaleArt.cs` is **all the looks** (the `PaleDusk` pack mirrors `art/pale-default.js`). Make a subclass
  and set `PaleArt.Current` to restyle. Facet colours come from one palette texture (`PaleMesh.cs`), so
  any colour works on URP Lit without vertex-colour shaders.
- `PaleMusic.cs` + `PaleSynth.cs`: the same score, synthesised live in `OnAudioFilterRead`. Cadence hook:
  put clips in `Resources/Pale/Music/` named `ufo…`, `dnb…` or `metal…` (or call `PaleMusic.Use`).
- `PaleGame.cs`: modes, cameras (I J K L), HUD, the Turn, avalanche, wisps, the Hoarwalker.
- `PaleTrip.cs`: makes a "Pale" scene at runtime, and registers the Wander card. `PaleSaucerPad.cs`: the pad.

Unity side tested: compiles against Unity's reference assemblies (with and without the Input System);
the world matches the web version; the rider runs 2.4 km down a valley by autopilot without leaving it;
the synth renders 60 s per style with no NaNs or clipping and switches metal and DnB every 16 bars.
Not tested: anything in the real Unity editor (Will's Mac was offline), so the look, lighting,
transparent ice, particles and audio levels there are unseen.

## Watch me play

`?watch=1` plays itself for the TV channel (`../shared/watch.js`). Styles: `long` (the whole mountain, 16 chapters,
about 14 min), `freeride`, `drift` (saucer only), `carve`. `watch-run.js` is the skier's brain, the pilot and the
cameras; they hold the game's own controller. `art/pale-tv.js` is the picture (mountain shadows, a sea of fog, ski
tracks, powder, ice, aurora, film finish). Normal play loads neither.
