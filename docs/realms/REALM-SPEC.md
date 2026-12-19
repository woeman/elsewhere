# Realms: the spec for building them in Unity

The castle's great hall has a gateway (the obsidian arch on the west dais). Stand in front of it, press E,
pick a realm and step through. Each realm is its own Unity scene, loaded beside the island while you are
there; walking into the realm's way home puts you back in front of the arch.

This file says what each realm should feel like, what to leave out from Gemini's first sketches
(`docs/realm-refs/`), and what the warlock does there. Lore is labelled **CONFIRMED** (Will said it),
**PROPOSED** (suggested here, needs Will's yes) or **OPEN** (not decided).

## Rules for every realm

- **Nothing blocky.** No cubes, voxels, blocky terrain, stepped hills, pixel textures or Minecraft-like
  anything (CONFIRMED, Will: Gemini's first drafts are "way too Minecrafty"). Terrain is smooth and
  rolling; trees, rocks and buildings are rounded, rough-cut, lathed or sculpted.
- **Not cartoony.** Will called the sketches "very sloppy and very cartoony" (CONFIRMED). Keep the
  colours and ideas; make the shapes believable, the materials weathered, the light moody. No
  googly-eyed faces, bouncy toy proportions, candy colours or flat primary colours.
- **Human scale.** The sketches are built round a 4 cm fairy. Unity's warlock is a person about 1.8 m
  tall: a doorway is about 2.2 m, a step 0.2 m. Gods, whales and trains are huge next to him.
- **Colliders on everything** you can see and bump into (CONFIRMED, Will's rule for the whole game).
  Things you should pass through (mist, light shafts, water surfaces, leaves) are marked Passable.
- **Low and close.** Keep the playable ground under 400 m high (the camera turns to space above 450 m)
  and within about 300 m of the arrival.
- **Phone-light.** Reuse meshes, bake lights where you can, keep real-time lights few.
- **Original.** Nothing from other games or films; no real brands.

## How a realm plugs in (the scene contract)

1. Save the scene at `unity/Assets/Realms/<RealmName>/<RealmName>.unity` with the exact scene name below.
2. Add it to File > Build Profiles (Scene List) so it can be loaded.
3. Put two empty GameObjects in it:
   - `RealmArrival`: where the warlock appears. Its blue arrow (forward) is the way he faces.
   - `RealmReturn`: the middle of the way home. Walking within about 2 m of it takes him back.
4. Give the scene its own Directional Light, fog and ambient light (Lighting window). The castle's sun is
   switched off while you are in a scene realm.
5. Don't put a camera, player or EventSystem in the scene; the castle's are used.

| Realm | Scene name | In the gateway |
|---|---|---|
| The Garden of Sleeping Gods | `GardenOfSleepingGods` | Playable now as a code stand-in |
| The Funeral Express | `FuneralExpress` | Playable: Gemini's scene, hooked up (see its README) |
| The City of Stolen Shadows | `CityOfStolenShadows` | "Not built yet" until the scene exists |
| The Ocean Above Heaven | `OceanAboveHeaven` | "Not built yet" until the scene exists |
| The Drowned Cathedral | `DrownedCathedral` | Gemini's scene (docs/realms/drowned-cathedral.md) |
| The Clockwork Orchard | `ClockworkOrchard` | Gemini's scene (docs/realms/clockwork-orchard.md) |

To add another realm: one entry in `RealmGate.All` (`unity/Assets/Elsewhere/Scripts/Realms/RealmGate.cs`)
and its scene.

---

## 1. The Garden of Sleeping Gods (full detail)

A rain-dark mushroom forest in a hollow of hills where old gods lie asleep, half grown over. Quiet,
reverent, a little sad; beautiful rather than frightening.

### Colours and light

- Fog: slate-teal, thick enough that the far hills are shapes, not detail (exponential, about #4D5E5E).
- Key light: one low, warm, raking amber sun from the west (about 10 degrees above the horizon,
  #FFB370), long shadows across the moss.
- Fill: cold slate from the sky (ambient about #384546), so shadows stay blue-grey, never black.
- Accents: crimson (#C8173D) for vigil lanterns, motes and the god's eyes; honey (#D8B780 / #B8935C)
  for mushroom gills and lamp glow. Glow is small and rare: a few points of light in a dim world.
- Ground: deep moss greens and wet earth. Stone: weathered slate-teal with moss in every crease.

### Layout (from the arrival, looking north)

- **Arrival** on a small level mossy rise at the south end. The way home, a slender white gothic
  lancet arch like the castle's, stands behind you.
- **The nameless knight** in sealed ebony plate keeps watch near the arrival, sword point-down. His
  helm never opens and he never speaks (PROPOSED). A single dewdrop rests at his feet (from the sketch).
- **The Weeping Mirror-Lake** fills the middle of the hollow: still, dark, glassy, shallow enough to
  wade at the edges, ringed with reeds.
- **Aethelgard, the sleeping god** (name from the sketch, PROPOSED): a vast stone head lying on its
  side in the northern hills, face turned to the lake, eyes closed, moss over the crown. His forearm
  runs down out of the hill and his open hand rests palm-up in the lake. You can climb onto the palm
  and walk along the fingers. The index finger reaches across a corner of the lake as a bridge and lifts
  and settles very slowly. His chest swells under the turf with a slow breath (about one every 14 s).
- **Towering mushrooms** through the forest: 6 to 28 m, leaning stalks, bell caps with rolled edges,
  glowing honey gills underneath; clusters of small lantern-caps at their feet. Gnarled, believable,
  never cone stacks or lollipops.
- **Cernun-Vael's spine** (stag-leviathan) arches out of the eastern reed-meadow like a broken
  colonnade of bone, with its antlered skull at the north end.
- **Ophaniel's wings** (seraph) lie fallen in the western fen: two great fans of carved stone feathers.
- **Chelonia-Nyx's shell** (turtle) is a low domed island in the lake.
- **Vesperhaven**: a rotting timber pier and a few stilt huts on the south-east shore, planks missing,
  one lamp still lit.
- **The outer ridge** closes the hollow all round, fading into fog.

### What the warlock does there

- **Six vigils** (CONFIRMED from the sketch's "Vigils 0/6"; what they do is PROPOSED): crimson lanterns
  on ebony posts round the garden. Stand by one, press E to light it. When all six burn, the sleeping
  god's eyes glow crimson under his lids. He does not wake fully (OPEN: what waking him does, and
  whether that's a later quest).
- Explore and climb: the god's hand and fingers, the turtle shell, the spine.
- OPEN: whether the warlock can talk to the knight, take anything home, or find a sleeping god's name
  written somewhere.

### Sound (for later)

Sparse drone, slow deep heartbeat from the god, water dripping, wind through the reeds. No music
with a beat.

### Leave out from the sketch

The 4 cm fairy scale and the toy proportions; bright saturated greens; glowing everything; cartoon
faces; cone-stack trees; floating UI cards and long story text on screen; anything blocky.

### The stand-in

`unity/Assets/Realms/GardenOfSleepingGods/GardenOfSleepingGods.cs` builds a rough version in code with
everything above (and colliders), so the gateway works today. Gemini's scene replaces it; see the
README in that folder.

---

## 2. The Funeral Express

A gothic train that never stops, carrying the dead (or something like them) across a moor and
over gorges, forever (PROPOSED wording).

- **Keep:** a cathedral-like locomotive (spires, lancet windows, iron tracery, coal glow); five
  furnished Victorian carriages: crimson tufted velvet, rosewood wainscot, brass lamps, a library coach,
  a conservatory coach full of pale plants; twin stone viaducts over a deep gorge; a wooded moor
  scrolling past; changing weather (rain, fog, low sun, night); the sister train passing the other way.
  Palette: aged brass #A88B5C, crimson #C8173D, deep oxblood, soot black.
- **Leave out:** toy-train proportions, the train looking like a model on a table, bright cartoon steam,
  blocky trees on the moor.
- **The warlock:** arrives in the last carriage and walks forward through the train; climbs onto the
  roof between carriages; looks out at the gorge on the viaduct (PROPOSED). The way home is a door in the
  rear carriage that opens onto the gateway's light (PROPOSED). The world scrolls; the train stays put
  (moving the scenery, not the train, keeps physics simple).
- OPEN: who the passengers are, where it goes, what the sister train carries.

## 3. The City of Stolen Shadows

A wet gothic city on cliffs where shadows have been stolen and sold, and a colossal Sun-Engine on the
horizon turns the light.

- **Keep:** the Prism Atrium; terraced verandas; the Grand Bazaar and the Shadow Market below it; the
  Obsidian Span bridge; the Royal Opera; the Sun-Engine you turn (E) to sweep a knife-edge of light and
  shadow across the city; stolen shadows roaming the streets on their own. Wet stone with plum and moss
  in the shadows, violet-black rain on slate roofs, stained-glass light falling on the stones, brass and
  verdigris gears.
- **Leave out:** cartoon buildings, bright toy colours, cluttered floating signs, blocky streets.
- **The warlock:** turns the Sun-Engine to move light and dark, which changes which streets the stolen
  shadows can walk (PROPOSED); barters at the Shadow Market (OPEN: for what).
- OPEN: who steals the shadows and why.

## 4. The Ocean Above Heaven

The sea has gone up. You walk the exposed seabed while the ocean hangs overhead like a sky.

- **Keep:** an exposed seabed of sand ribs and tidal mirror puddles; the ocean's surface far overhead
  with whales and mantas swimming across it, casting moving shadows, and shafts of light coming down;
  a broken gothic lancet window standing alone; a sunken palace colonnade; a basalt sea-stack
  observatory with brass rings that line up for a migration caustic; lantern-cap mushrooms and
  bell-lilies; ropes from old wrecks streaming upward; a dread low drone in the empty zenith.
  Palette: crimson #C8173D, sand-gold #B89562, dark teal.
- **Leave out:** cartoon fish, bubbly kids'-show water, candy coral, blocky sand.
- **The warlock:** climbs the sea-stack observatory and turns its brass rings to line up the migration
  (PROPOSED); walks under the whales' shadows.
- OPEN: why the ocean rose, and whether you can swim up into it.
