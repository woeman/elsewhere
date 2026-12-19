# Skate planets: web prototype

A playable first attempt at Will's third roaming world: five skate-park planets orbiting a black hole. You choose a board off the wall of a skate room, walk through the portal, and skate. When another planet's orbit swings close, you launch off a ramp and land on it.

Status: **PROPOSED prototype** on `claude/planet-skate`. Not merged and not canon (see `AGENTS.md`). Open `index.html` in a browser. It needs no build step and loads three.js r128 from cdnjs.

## Where it came from

- Base idea: Gemini's *Stillness of the Void: 5-Planet Black Sun Orbital Odyssey* (`stillness_of_the_void_5_planet_black_sun_orbital_odyssey.html`). The file is in Will's Google Drive, not in this repo, and is not committed here because the repo is public. The parts carried over are the idea of small planets with their own gravity, analytic orbits round a central black sun, and jumping across when two orbits pass close. The code here is new.
- Will's brief (19 Dec 2026 call): every planet is a different epic skate park; the planets vary in size, with long hills on the big ones; launch off a ramp to another planet when it comes into a close orbit; a pitch-black psychedelic sky with the Milky Way, constellations and auroras round a black hole. It is built for a controller, with Skate 3 style flick-it popping on the right stick, a rider standing sideways in regular or goofy stance, and basic tricks first (ollie, kickflip, 180 as a separate input). The keyboard is simplified and the camera turns on I J K L, never the mouse.
- Start point: the skate portal is in a dense skateboard room, a garage add-on to the boat shed by the water.

## Name

The titles rotate on each load, like the Wend's. They are Will's ideas from the call: **a sesh on the Orrery**, **a roll on the Drift**, **a grind on the Vault**. Will hasn't picked one. They live in `js/theme.js` → `titles`.

## The five planets (all PROPOSED)

| Planet | Radius | What's there |
|---|---|---|
| The Ossuary Pool | 34 m, floaty | A bone-white pool at the pole, a kidney bowl, quarterpipes, a spine, rails |
| Vesper Plaza | 55 m | A gothic plaza with banks, a spine, ledge rails, a mini halfpipe and a fountain bowl |
| The Prism Ring | 72 m | A halfpipe that wraps the whole equator, with coping you can grind all the way round |
| Cinder Spiral | 95 m | A volcano with a snake run spiralling from the summit to the lava plains |
| The Long Hush | 150 m | A huge snow world: hill bombs from a summit, kicker lines, a deep basin bowl |

Every planet has **Gyre ramps**, tall kickers that glow and fire a light beam when a launch window is open. Riding up one carries you without slowing.

## Controls

Press **H** (or **View** on a controller) in the game for the full card.

**Controller (Skate-style flick it).** Left stick steers, and in the air it turns your body. Hold A to push, B to brake. On the right stick, pull down then flick up to ollie (a faster flick pops higher). Pull up then flick down for a nollie. Down then up-left or up-right gives a kickflip or heelflip (regular; mirrored for goofy). Down then a half circle through a side to the top gives a 360 flip (kick side) or a hardflip (heel side). Down, swing to a side and let go is a pop shove-it. A flick out in the air is a late flip. **LB/RB add a 180** left or right (tap twice for a 360); tap one before you pop to wind it up. LT/RT grab. D-pad left/right turns the camera; hold D-pad up to spin the Gyre (speed up the orbits). Y drops you in again, X swaps stance.

**Keyboard (simplified).** W/S push and brake, A/D steer and turn in the air. Hold and release Space to ollie (Shift for a nollie). F kickflip, G heelflip, V shove-it, C 360 flip, X hardflip: each pops on its own. **Q/E add a 180.** Hold Z to grab. **I J K L turn the camera** (L looks right, I looks up, never inverted), U/O zoom. A and D steer left and right, on the ground and in the air. Hold T to spin the Gyre, R to drop in again, Tab to swap stance, 1 to 5 to jump to a planet, B for the board room.

### How this maps to Skate 3 (research notes)

In the Skate series, the left stick steers and the right stick does the board: you pull it back to load the tail and flick it forward to pop. Flick direction picks the flip: a diagonal for a kickflip or heelflip, a half circle for 360 flips and hardflips, a sideways swing for shove-its, and the reverse motion for nollies. Triggers are grabs, one per hand. Grinds come from how the board meets the rail, with the right stick held for 5-0 and nosegrind variants. The one deliberate change is spins. Will asked for "a flip trick with one button and control how much we're rotating with the other buttons", so a 180 is a separate tap on the bumpers (or Q/E). The left stick still turns you freely in the air as well. Exact Skate 3 diagonals for regular versus goofy vary between guides, so the mapping is one table in `js/skate.js` (`trickFromShape`) and is easy to flip.

Sources: [EA, skate. "Get control"](https://www.ea.com/games/skate/skate/news/get-control), [PlayerAuctions trick list](https://www.playerauctions.com/guide/other/co-op-games/complete-skate-tricks-list-and-how-to-do-them/).

## Files: art is separate from mechanics

| File | Side | What it does |
|---|---|---|
| `js/theme.js` | **Art** | Every colour, glow, sky setting, board recipe and title. Data only |
| `js/art.js` | **Art** | Builds all meshes, shaders, lights, the rider, board graphics, the room and effects from the theme |
| `js/audio.js` | **Art** | Synthesised sound (no files) |
| `js/world.js` | Mechanics | Planet layouts, the ridable height field, rails, orbits and launch windows |
| `js/skate.js` | Mechanics | Board physics, stance, pops, flips, spins, grabs, grinds, bails and combos |
| `js/input.js` | Mechanics | Controller (flick reader) and keyboard mapping |
| `js/main.js` | Glue | Scenes, camera, the planet-to-planet leap, HUD, room and portal |

**For ChatGPT (art direction):** to pitch a new look, copy `js/theme.js` and change values. Colours per planet, sky, black hole, aurora, rider and boards are all there. For new shapes (props, rider model, deck graphics), replace functions in `js/art.js`. The mechanics files never read colours, and `art.js` only reads layouts from `world.js`, so the parks ride the same whatever the look. House rule for Elsewhere: psychedelic low-poly dark fantasy, with **no cubes, voxels, blocky terrain or pixel textures**.

## Creative additions (Claude's, beyond the brief)

- **Gyre ramps** that carry you up them without losing speed and light a beam to the sky when a launch window opens. A dashed tether also links you to the passing planet.
- **Spinning the Gyre:** hold T (or D-pad up) to run the orbits ten times faster while you wait for a close pass. A panel counts down to the next one.
- **Orrery minimap** of all five orbits, with the open launch lanes drawn in.
- **Psychedelic contour lines** glowing across the ground, so the night side of each planet still reads.
- **Auroras** curtain both poles of every planet. Meteors streak the sky, and named Elsewhere constellations (placeholders: the Hooded Warlock, the Faceless Knight, the Longship, the Hen of Haven…) are drawn in faint lines.
- A **black hole** with a Doppler-bright accretion disk, a photon ring and lensed arcs, and planets with glowing atmosphere rims.
- **The equator halfpipe** on the Prism Ring has grindable coping the whole way round. **The volcano snake run** on Cinder Spiral has a carve assist that guides you down the walls.
- **Doubles and late flips:** press the same flip twice quickly for a double kickflip; flick in the air for a late flip. Fakie and nollie versions are named and scored.
- **A board wall** of 48 decks: 12 designs (Black Gyre, Bone Choir, Vesper Bell, Funeral Express…) in two colourways, drawn in code.
- **The rider** is a hooded warlock with glowing eyes, a cape and a lantern orb that lights the ground around you.

## Wander launcher

The page loads `../wander/wander-return.js` (from the launcher, draft PR 12 on `claude/wander-launcher`), so once both are merged **M** or **holding Start** goes back to the Wander cards. A quick tap of Start still opens the board room. The launcher's `preview/wander/worlds.js` entry for `skate` needs `url: "../planet-skate/index.html"`; that file is on the launcher's branch, so the launcher thread sets it. Nothing is registered in Unity yet, because the skate world isn't in Unity.

## The shared waterside start (for the Unity hub later)

Agreed with the other world threads on 19 Dec 2026, in metres from the root of the Wend's jetty (the jetty runs out to sea along +Z; it is a 3.4 m wide stone pier from `Longship.cs` on bearing 1.0 rad):

- Boat shed: shore, X −14..−2, Z −10..0, on the jetty's north (negative-s) side. The Wend thread says that spot is around r = 70–80 on bearing 1.15 rad in HavenIsle three coords, and that the shore there must be above water (`HavenIsle.Height > 1`).
- Skate room (garage annex to the shed): X −14..−2, Z −22..−10. **Skate portal on its landward wall at about X −8, Z −22, facing −Z.**
- Car garage (car world thread): X −36..−14, Z −10..−2, forecourt and car portal near X −25, Z −18.
- Stable and paddock (horseback world thread): X +4..+20, Z −26..−6, horse portal near X +12, Z −30.
- The Pale's floating UFO pad: offshore, at least 15 m off the jetty line.

In this web prototype the room is standalone: a boat-shed garage open to the water, with the portal on its side wall.

## Tested vs assumed

Tested, in headless Chrome (software WebGL) and in a Node physics harness:
- All five planets build in about 2 seconds, and the room, title, help card and HUD render.
- Simulated controller flicks are read correctly as ollie, kickflip, heelflip, 360 flip, shove-it and nollie. LB before a pop gives a 180 ollie.
- Kickflips, 180s, 360s, late flips and doubles land, score and bank, and landing mid-flip or sideways bails.
- Rails lock into a 50-50 and release at the end. Kickers and Gyre ramps launch. The pool and the equator halfpipe give 4–6 m of vert air when you pump. The snake run and the Long Hush hill bomb reach about 75–95 km/h.
- A Gyre leap from the Ossuary Pool to Vesper Plaza flies, lands and scores, with tricks done mid-flight.

Assumed / not yet checked:
- Frame rate on a real GPU. Software rendering ran at about 6 fps, which says nothing about real hardware.
- A real physical controller. Gamepad input was simulated, and the standard mapping is assumed.
- Touch controls on a phone are basic: a stick plus ollie, kick, heel, 180 and push buttons.
- No collisions with props (spires, crystals, trees): you ride through them.
- Nothing is in Unity yet.

## Unity port (19 Dec 2026, branch `claude/unity-polish-round2`)

The game is ported to Unity in `unity/Assets/Elsewhere/Scripts/Skate/`, built in code in a runtime scene called "Skate" (the same way as the Pale and the Welkin). It has not been opened in the editor yet.

- **Mechanics** (`SkateWorld.cs`, `SkateSkater.cs`, `SkateInput.cs`) are this preview's `world.js`, `skate.js` and `input.js` number for number. A console check gave the same terrain heights as the web build to four decimal places. Unity draws the world mirrored (it is left-handed), so steering, spins and the camera have the opposite sign in code. On screen it's still A / stick left turns left, L looks right and I looks up.
- **Look** (`SkateTheme.cs`, `SkateArt.cs`, `SkateRider.cs`, shaders in `Resources/Skate/`) holds the same "Black Gyre Nocturne" values as `theme.js`. To restyle, change `SkateTheme` (one object of data) or set `SkateTheme.Current`. The rider is The Commuter on a board. Deck graphics are simple patterns drawn from each board's recipe until ChatGPT draws real ones.
- **Way in**: the Wander card "skate", or the board shed on the shore beside the longship jetty (on the side away from the vesper bell). Press E / X at its portal. "Ride the portal home" in the pause menu brings you back outside the shed.
- **Changes from the web**: the skate room is now a board rack at the start (left / right picks a board, Q / E picks the stance). Esc / P and a tap of Start open the pause menu, and H / View shows the controls. M and holding Start are Wander's back key.
