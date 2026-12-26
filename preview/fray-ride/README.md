# a ride on the Fray — horseback battle world (web preview)

Will's fifth roaming world. You come through a standing-stone portal, the **Hoofstone**, on horseback,
and somewhere in the valley below, two great hosts are always fighting. Ride around and enjoy the
scenery, or get involved with your magic.

Open `index.html` through any static server (`python3 -m http.server` in this folder), or use the
published preview. Add `?go=ford` (or `longbow`, `steppe`, `pass`, `home`) to skip the title,
`?q=2` for bigger armies, and `?debug` (or the backquote key) for an fps and soldier counter.

## Names (proposals, not yet picked by Will)
- Activity and world: **a ride on the Fray**. Rotating alternatives, like the Wend's:
  *a foray on the Marches*, *a charge on the Fells*.
- Portal: **the Hoofstone**. Horse: **Brannoch**. All words live in `words.js`.

## The four battlefields (all original: no real or Tolkien names, characters or places)
| id | Place | Battle | Feel |
|---|---|---|---|
| `ford` | Glen of Corrach Bàn | The Clash at the Ford | Highland glen, heather, loch, drizzle. The Thistle Host (blue and saffron) against the Ironwold Legion (crimson shield wall) in a river ford |
| `longbow` | Hollowmere Wood | The Mud and the Longbows | Autumn woods either side of a ploughed field in the rain. The Greenmantle Bowmen behind a line of stakes, and the Gilded Chivalry wading through the mud |
| `steppe` | The Sea of Grass at Khorvan | The Ring of Wagons | Golden-hour steppe, snow peaks on the horizon. The Wind Riders' horse archers circle the Brass Concord's wagon fort and pike squares, with a felt-tent camp and a relief column coming |
| `pass` | Skarnhold Pass | The Night of Ladders | Dusk, snow, stars. A wall across a mountain pass. The Ashen Throng's torchlit horde puts up ladders and climbs; the Wardens throw them back. Distant lightning |
| `home` | Haven Isle, the stable by the jetty | — | A sketch of the shared waterside start, used to check the hub layout |

## Controls (controller first, no mouse)
| Controller | Keyboard | |
|---|---|---|
| Left stick | W A S D | Ride where the camera looks (walk, trot, canter by how far you push) |
| RT (tap twice: flat out) | Shift | Gallop |
| LT | C | Rein in |
| A | Space | Jump (you can clear the steppe wagons) |
| Right stick | I J K L | Camera |
| X / Y / B / LB | Q / E / R / F | Fireball / Thunderstroke / Gale / Hearten |
| RB (hold) | O (hold) | Aim further |
| View | P | Photo mode (the battle pauses, you drift freely) |
| Menu (tap) | Enter / Esc | Battles, music, army size, controls, chronicle |
| hold Menu | M | Back to the Wander cards (handled by `../wander/wander-return.js`) |
| RS click | N | Brannoch neighs |

## Creative additions beyond the brief
- **Hearten**: bless whichever host is nearest your aim. They stop fleeing, fight harder and take less harm for 45 seconds, so you can choose a side and turn the battle.
- **They notice you.** Hurt a host and its archers turn their next volleys on you (with a little lead on your gallop). You can't die, but you stagger and the screen flinches.
- **Battles never end.** When one host breaks, the victors hold the field, horns sound, and 40 seconds later fresh hosts march in. Reserves arrive in waves, regiments rout when their morale goes, and ranks close up as men fall.
- **Bard's eye**: leave the controls alone for about 20 seconds and the camera drifts up into a slow sweep over the battle. Touch anything to ride on.
- **Photo mode** that freezes the battle mid-charge.
- **The Chronicle**: the menu remembers your deeds at each battle (how many you felled, whom you heartened, who held the field).
- **Ravens** circle over the thickest fighting. The horse parts the grass as it walks, throws up dust or spray, and lands jumps with a thump.
- **Arrival vista**: every battle is pre-simulated before you arrive, so you come through the portal onto a rise with the fight already raging below.

## How it's built
| File | Job |
|---|---|
| `main.js` | Game loop: riding, camera, spells, portal travel, HUD, menus, input |
| `army.js` | Battle simulation: structure-of-arrays for 7,000+ soldiers, a spatial grid, regiments with morale, formations, charges, circling horse archers, ladders and wall fighting, arrow volleys, reserves and routs. About 1.5 ms a step for the biggest battle |
| `crowd.js` | Rendering the armies: near soldiers (within 70 m) are animated instanced meshes (legs and arms swing in the vertex shader); far soldiers are **impostors**, sprites baked at load from the same meshes in both liveries and four walk frames. Corpses beyond 120 m and anything behind the camera are skipped. Also arrows, torches and banners |
| `fields.js` | The shape of each battlefield (terrain, water, wall, stakes, wagons) and its order of battle |
| `world.js` | Terrain, sky, water, scenery, grass that follows the camera, weather, mist |
| `fx.js` | Fireballs, lightning, gale, hearten pillar, particles, ravens |
| `art.js` | **All the look**: palettes, skies, host liveries, horse, rider, soldiers, banners, trees, portal, wall. Swap this file for a new art direction without touching mechanics |
| `words.js` | Every name and line of text |
| `music.js` | The music hook for Cadence, plus a placeholder pipe band |
| `sfx.js` | Synthesised sound effects (hooves per gait, battle din, clangs, booms, thunder) |

### Music hook for Cadence
`window.ElsewhereMusic.register(provider)`, where the provider has `start({ctx, destination})`,
`setPlace(placeId, mood)`, `setIntensity(0..1)`, `cue(name, data)` and `stop()`. Places and their mood
tags are in `MOODS` in `music.js` (bagpipes and pipe band for the glen and the pass, orchestral strings,
horns and war drums for the wood and the steppe). Intensity rises as you ride into the fighting. Cues:
`arrive`, `charge`, `volley`, `rout`, `reinforce`, `victory`, `renew`, `portal`, `spell`, `eye`.
The same events go out as a `elsewhere-music` DOM event. Until Cadence registers, the placeholder plays
an original pipe march, "The Fray Road", with drones, grace notes, side drums and bass drum.

### Hub placement (agreed with the skate and car threads)
In metres from the jetty root (jetty along +Z): the stable and paddock sit on the east, landward side at
X +4..+20, Z -26..-6, with the Hoofstone at about X +12, Z -30 facing landward, beside the skate portal
(X -8, Z -22). The boat shed, skate room and car garage are all west of X -2.

## Not done yet
- Real models: the horse, rider and soldiers are placeholder shapes in `art.js`, ready for Meshy CC0 swaps.
- Tested in headless Chrome with software rendering (no GPU), so frame rates there say nothing about a real machine. The resolution drops a step on its own if a machine runs below about 38 fps.

## Unity port (claude/unity-polish-round2)
`unity/Assets/Elsewhere/Scripts/Fray` and `Resources/Fray` (shaders), built in code like the other worlds:
- `FrayField`, `FrayArmy`, `FrayNoise`: fields.js, army.js and noise.js ported number for number (the battle sim runs on the main thread; plain arrays, no Burst yet).
- `FrayWorld`, `FrayArt`, `FrayFx`, `FrayWords`: land, sky, grass, weather, the art builders, spell effects and the words. Art and words stay in their own files for ChatGPT.
- `FrayCrowd` + `FrayCrowd.shader`: every soldier is an instance of his kind's mesh, posed in the vertex shader from a GraphicsBuffer (`Graphics.RenderMeshPrimitives`). No impostors: within 70 m they cast shadows, further out they don't. Arrows are instanced, torches are glow quads, banners wave per regiment.
- `FrayAudio` (sfx.js) and `FrayMusic` (music.js's pipe band, synthesised sample by sample). Cadence hook: clips in `Resources/Fray/Music/<place>` or `Resources/Fray/Music` replace the band, or set `FrayMusic.Provider`. Recorded one-shots can go in `Resources/Fray/Sfx` by name.
- `FrayGame`: main.js's loop, camera, Bard's eye, photo mode, spells, chronicle (PlayerPrefs) and menus. The menu adds "Home to Haven Isle", Controls and "Back to the Wander cards".
- `FrayTrip`: runtime scene "Fray", the Wander card `horse`, and the Hoofstone on Haven Isle (stones at half size at about X +12, Z -30, a timber stable and a paddock with Brannoch grazing). E / X by the stones opens the battle list.
- Mirroring: the world keeps the web's numbers and draws mirrored; only the input signs flip, so nothing is inverted (A left, L looks right, I looks up). M and holding Start stay Wander's back key; tap Start or Enter for the menu.
- Compile-checked only (tools/unity-typecheck). Not yet run in the Unity editor: shaders, frame rate and the look are untested.

## Watch me play (`?watch=1`)
The rides in `watch-run.js` play themselves through a virtual controller (see `../shared/watch.js`), using the game's own riding,
jumping and spells. `&style=` `long` (The long ride: two chapters on each of the four battlefields, in and out through the
Hoofstone), `magic` (Storm on horseback), `calm` (Far from the noise) or `hosts` (the armies themselves); `&chapter=n` plays one part.
`watch-look.js` is the richer picture used only there: a proper Brannoch with mane, tail and tack, the Commuter in the saddle, armoured
soldiers, leafy trees and firs, long grass and heather, camps, weathered mountains, new skies (northern lights over the pass),
river water, wet ground, soft shadows under the far ranks, bloom and sun shafts. The hosts are larger too. Ordinary play is unchanged.

The big battles are further styles of the same run: `saga` (The long day: sixteen chapters, about sixteen minutes, one day and
night of war from sunrise charge to breakfast), `charge` (massed charges at the ford, the wood, the wagons and the wall),
`meddle` (the warlock joins in) and `stroll` (the warlock reads the paper through all of it). `watch-battle-runs.js` holds the
chapters, `watch-battles.js` the riding, orders and cameras, `watch-weather.js` the changing sky, storms, snow, smoke and
lightning, `watch-hosts.js` the soldiers and horses. `main.js` and `crowd.js` only read these when `?watch=1` is on.
