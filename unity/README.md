# Elsewhere in Unity: stage 1 (Haven Isle)

Stage 1 of the warlock RPG plan (`docs/warlock-rpg/BRIEF.md`). It turns Will's Gemini island,
`realms/original/haven-isle-citadel-portal.html`, into a Unity scene you can walk round as a
placeholder warlock: the farm, the switchback trail, and the castle on the cliff. The portal is
there but asleep; no other realm is linked yet.

**Status (18 Dec 2026): opened, compiled and imported in Unity 6000.7.1f1 on Will's MacBook (M2).**
See "The playable warlocks" below for what has and hasn't been play-tested.

## Open it

1. Install Unity **6000.7.1f1** (Unity 6) from Unity Hub, with no extra modules needed.
2. In Unity Hub choose **Add > Add project from disk** and pick this `unity/` folder.
3. When the editor opens it makes `Assets/Elsewhere/Scenes/Island.unity` and opens it.
   If it doesn't, use the menu **Elsewhere > Create or open Haven Isle scene**.
4. Press **Play**. The whole island is built in code when Play starts, so the scene file stays tiny.
   The first time, the view may be bright blue for a few seconds while Unity compiles its shaders.
   That only happens once per computer.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move (walk 6.5 m/s, run 15 m/s) | WASD | Left stick |
| Look | Mouse (click the game first), or I J K L (J and L turn, I up, K down) | Right stick |
| Run | Shift | L3 |
| Jump, up to five in a row (four more in the air) | Space | A |
| Glide: hold jump on the way down, steer with move | Hold Space | Hold A |
| Fly with the wings, then climb / drop | F, then Space / Q or Ctrl | B, then A / LB |
| Fireball | Left click | RT |
| Signature spell (Earl Grey Catastrophe or Motion Carried) | Right click | RB |
| Change warlock (The Commuter, The Committee) | V | D-pad left and right |
| Lite or Detailed character models | F2 | |
| Board a ship, take the bow | E | X |
| Change view (third person, first person, over the shoulder, top down, isometric) | C | R3 |
| Talk to an islander, face a creature, take a favour's item | E | X |
| Journal | Tab | View |
| Change theme (gothic night, sunny farm, psychedelic) | T | Y |
| Zoom | Scroll | D-pad up and down |
| Back to the start | H | Start |
| Free the mouse | Esc | |

F1 hides the controls box. The top-left label names the nearest place.

## Islanders, creatures and the journal

`Scripts/Haven/` (branch `claude/haven-isle-alive`, PROPOSED). Ten islanders to talk to, each with rumours and one favour;
sixteen creatures to beat or befriend in turn-based battles; and a journal saved in PlayerPrefs. The words, shapes, places and
battle numbers all come from `Resources/Haven/haven.json`, which `tools/haven-data/build.py` makes: edit that, not the JSON.
The rumours and creatures are Grok's text from branches that aren't merged. The same data drives `preview/haven-isle/`.

Compile-checked only: **not yet played in Unity.** To check it, make a quick test build (`ElsewhereBuild.MacCheck`) and run it with `-elsewhereHaven -havenOut DIR`. It visits
everyone, saves a picture of each, plays every battle, logs the results and quits.

**The hearth** (`Scripts/Haven/Embers.cs`) is the quest through all seven worlds, with a reward from each. Story, rules, tests and
the `-elsewhereEmbers -embersOut DIR` check are in `handoffs/2026-12-25-main-quest.md`.

## The playable warlocks

ChatGPT's two approved warlocks (18 Dec 2026) are in `Assets/Elsewhere/Resources/Models/`:
`Commuter/Commuter.glb` and `Committee/Committee.glb` (Lite, used by default) and the `...Detailed.glb`
versions (F2). glTFast imports them with generic Mecanim clips (Idle, Walk, Run, Cast; root stationary).
The Blender sources stay in Will's Drive (`Elsewhere-Warlocks-II.zip`). **Elsewhere > Check warlock
models** reports bones, clips, materials and missing pieces.

- **Switching** (`Warlock/Characters/WarlockAppearance.cs`): the look is separate from the body. The
  CharacterController, momentum, camera, bow, flight and everything else carry on while the model
  swaps in a cork-pop puff (smoke, sparkles, a ring and a shower of newspaper pages or tiny gnome hats).
  Five slots: The Commuter (default), The Committee and three reserved. The choice is saved
  (PlayerPrefs). Each model loads once and is kept. If a model is missing, the frog wizard stands in.
  The frog and mushroom warlocks are kept in the code for later.
- **Animation** (`GltfWarlock.cs`): idle, walk and run blend by the real ground speed, walk and run
  stay in step, and playback rate and stride stretch together so planted feet keep up with the ground.
  Measured clip speeds: The Commuter walks 0.85 m/s and runs 2.96 m/s at 1x; The Committee 0.44 and
  1.76. The Commuter's feet are their own bones under Root, so at a sprint his stride stretches up to
  2.6 times while his hips are steadied and he keeps reading; the light tethers (Current.L/R) are
  re-aimed at the hip gateways every frame. The Committee's leg swing widens up to 1.7 times and the
  clip plays up to 3.6x (a scurry); above about 10 m/s his feet still slide a little. His three
  sections wobble on springs, counter each other, and the gnomes' brows drop and heads snap round more
  the longer you run. No jump, fall, glide or flight clips exist, so those poses are made from the Run
  clip, with dangling or trailing feet, flips on the third to fifth jumps, squash on hard landings,
  leans into turns and a glide and flight attitude. Dragon wings ride on the chest bone.
- **Signature spells** (`SignatureSpells.cs`, right click / RB, 0.9 s cooldown, no mana): Cast plays
  on an upper-body layer, so you can cast while running, sped up so the release (frame 34 of 72) comes
  about half a second after the button. At that frame the clip's own effect meshes are hidden and the
  projectile takes over, built from those same meshes baked at full size: so the koi or lance you see
  growing in the clip is the one that flies. **Earl Grey Catastrophe** (The Commuter): a golden koi in
  spiralling tea-water swims out, grows enormous and bursts in water, steam, tea leaves and gold.
  **Motion Carried** (The Committee): a stellar lance that opens a gravity well, hauls loose things and
  animals in for three quarters of a second, then flings everything out. Both score on the practice
  range (every target and dummy in the blast).
- **Farm sandbox** (`Island/FarmReactions.cs`): nine farm hens that scatter when you run past or cast,
  cows that bolt and buck, guard chickens that panic then march back to post, the rooster crowing in
  fury, wheat, corn and grass chaff, the sea and lagoon leaping, and about 30 loose bales, barrels,
  pumpkins, buckets, crates and churns you can knock over by running into them or blast across the
  farm. Nothing is permanent: a knocked-away thing that lies still for nine seconds puffs back home.
- **Look and feel**: bloom for emissive things (ankle portals, planet, spells), camera shake on big
  spells, a wider view at a sprint, and sounds generated in code (pop, splash, boom, foot slaps, clucks
  and moos) until real audio arrives.

**Tested so far (18 Dec 2026, Mac player build on Will's M2, scripted demo recorded ten times):**
both characters load with materials, rig and animation intact; idle/walk/run blending; jumps, the
quintuple jump, glide and wing flight; switching standing, running and in mid-air; both signature
spells flying from the caster and scoring on the range; hens, cows, wheat, loose props and the
gravity well reacting; the fireball; no errors or exceptions in the player log.
**Not yet tested:** a gamepad (none to hand), the Detailed models (F2) in play, swimming, boarding
vehicles as the new characters, first-person/top-down/isometric views with them, and frame-rate
profiling. The Committee's feet still slide a little above about 10 m/s.

### Building for the Mac and recording the demo

**Elsewhere > Build for Mac** (or `-executeMethod Elsewhere.EditorTools.ElsewhereBuild.Mac`) makes
`Builds/Mac/Elsewhere.app`. Run it with `-elsewhereDemo -demoOut <folder>` and it plays a scripted
tour of both warlocks (`DemoAutopilot.cs`), saves every frame at 30 fps and quits; `ffmpeg -framerate 30
-i <folder>/f%05d.png -pix_fmt yuv420p demo.mp4` makes the video.

## What's blocked out

- **Ground**: the island file's height function ported exactly (`HavenIsle.Height`), with a jagged,
  rocky cliff under the castle and a narrowed switchback ledge. Low-poly and faceted, not blocky.
- **Switchback trail**: flagstones the whole way up, a rope rail on the drop side that is broken in
  places with snapped ends hanging, leaning posts, loose stones, and jagged shards on the slopes.
- **Castle**: curtain walls with battlements, four corner towers and two gate towers with spires,
  a gatehouse with a raised portcullis and creaking doors, a great hall (pointed arches, pillars,
  vaulted ribs, buttresses, lancet and rose windows, banners, chandeliers, a hearth, the sleeping
  portal on a dais), a spiral stair up a tower to the battlements, and a rope bridge to the twin peak.
- **Courtyard**: cold stone and snow, an arcane well with a turning orrery, a cloister, hooded
  statues and braziers. Original design.
- **Creepy touches**: blue-green moonlight and fog, flickering firelight, circling crows,
  gargoyles with glowing eyes, cobwebs, creaking doors and a low drone.
- **Dungeon**: a spiral stair down from the great hall to cells with bars, chains, bones, puddles,
  drips, rats and torches, and a crypt door that stays locked for now.
- **Farm**: the homestead (walls, doors, windows, roof, hearth, verandah) and well, the red barn,
  silo, windmill, glasshouse, raised beds, wheat, sweetcorn, sunflowers and pumpkins, vineyard and
  lavender, fenced paddocks with sheep and cattle, an orchard and trees.
- **Water and coast**: the sea (you can swim), the lagoon, two-tier waterfall, creek and bridges,
  the cliff gazebo, the boatshed and jetty, the lighthouse islet, sea stacks and a sealed grotto.

## Colliders

Every solid thing gets a `MeshCollider` made from its own mesh, so you bump into exactly what you
see. The warlock is a `CharacterController`. Things you are meant to pass through are marked
`Passable` with a reason: crops, leaves, water, flames, cloth, cobwebs, snow and things that move.

When Play starts, `ColliderAudit` checks every mesh. Any solid-looking mesh without a collider is
listed in the Console and counted on screen. The menu **Elsewhere > Check colliders** runs it again.

## Code map

All scripts are in `Assets/Elsewhere/Scripts` (namespace `Elsewhere`).

- `Core/`: `MeshBuilder` (low-poly shapes), `Walls` (walls with doors and pointed windows),
  `Kit` (groups shapes by material), `Build` (objects and colliders), `Mats` and `Look`
  (materials and the three themes), `Motion` (flicker, drips, crows, rats, creaks, the drone),
  `ColliderAudit`.
- `Island/`: `HavenIsle` (the island file's numbers and height function), `TerrainBuilder`,
  `CastleBuilder`, `IslandBuilder`, `IslandBootstrap`, `PlaceHud`.
- `Warlock/`: `WarlockInput`, `WarlockController`, `WarlockCamera`, `Fireball`, the frog, mushroom and
  placeholder looks, and `Characters/` (appearance slots, glTF characters, signature spells, effects, sounds).
- `Editor/ElsewhereSetup.cs`: makes and opens the scene, menu items.

Positions are written in the island file's coordinates (x east, north is -z) and flipped once
when meshes are made, so numbers can be checked against the HTML.

## Not done yet

- No portals, enemies, quests, saving or sound files (the drone is generated).
- Not tested in Unity or on a gamepad yet. Not play-tested.
