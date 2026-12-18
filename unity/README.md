# Elsewhere in Unity: stage 1 (Haven Isle)

Stage 1 of the warlock RPG plan (`docs/warlock-rpg/BRIEF.md`). It turns Will's Gemini island,
`realms/original/haven-isle-citadel-portal.html`, into a Unity scene you can walk round as a
placeholder warlock: the farm, the switchback trail, and the castle on the cliff. The portal is
there but asleep; no other realm is linked yet.

**Status: compiles against stand-in Unity types only. Not yet opened or played in Unity.**
Expect a first round of fixes when it is.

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
| Fireball | Left click | RT |
| Change view (third person, first person, over the shoulder, top down, isometric) | C | R3 or View |
| Change theme (gothic night, sunny farm, psychedelic) | T | Y |
| Zoom | Scroll | D-pad up and down |
| Back to the start | H | Start |
| Free the mouse | Esc | |

F1 hides the controls box. The top-left label names the nearest place.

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
- `Warlock/`: `WarlockInput`, `WarlockController`, `WarlockCamera`, `PlaceholderWarlock`, `Fireball`.
- `Editor/ElsewhereSetup.cs`: makes and opens the scene, menu items.

Positions are written in the island file's coordinates (x east, north is -z) and flipped once
when meshes are made, so numbers can be checked against the HTML.

## Not done yet

- The warlock is a placeholder until the look is chosen.
- No portals, enemies, quests, saving or sound files (the drone is generated).
- Not tested in Unity or on a gamepad yet. Not play-tested.
