# Elsewhere: the warlock RPG — brief for ChatGPT (and every other AI)

Written 18 December 2026 from Will's voice call with Claude. Read this first if Will asks you about the warlock, the island or the Unity game. The full plan lives in Will's Claude Doc "Elsewhere: warlock RPG plan" (https://claude.ai/artifact/1PZjc9tNHEtj5gNxqUGCzc); this file is the version you can read straight from the repo.

**Status of what follows.** Lines marked *Will said* are his own direction from the call. Everything else is PROPOSED (Claude's plan) or an OPEN QUESTION. Per `AGENTS.md`, none of it is canon until Will approves it. Nothing here changes the knight canon in `canon/KNIGHT.md`: his face is never shown.

## The idea in one paragraph

Elsewhere grows into a Unity game for Windows and Mac. You play a **whimsical warlock** who walks through portals into dimensions, and each dimension is a small game in its own style. *Will said:* "a massive, just weird simulator" where he can experiment with different game styles. One character, one gamepad, one home, many games.

## What Will asked for

- *Will said:* a whimsical warlock, third person or first person with a toggle, playable with a gamepad on Windows and Mac.
- *Will said:* spells, and travel between dimensions.
- *Will said:* an **island** as the home hub, with **the farm** and **the castle** on it.
- *Will said:* **Château de Solenne is the casino** ("Chateau de Solène is the casino. Remember?"). It is the château with the spell wing and, later, a walkable casino with tables. It is *not* the island itself.
- *Will said:* the **knight** (the decommissioned knight from this repo's canon) is the warlock's friend. He roams the dimensions on his own; you find him, hear what he's been up to, give advice and quest together.
- *Will said:* the two most ambitious dimensions are a **Forza Horizon–style driving free roam** and a **3D space free roam** grown from Drift in Intergram.
- *Will said:* **skate planets**: small 3D planets in a little solar system, skate and jump planet to planet.
- *Will said:* a **GTA-style city**: you're a famous musician with a penthouse high up, you make music there with **Cadence** (woeman/cadence), and you can steal cars, commit crimes and get chased by police with a wanted reputation.
- *Will said:* mini versions of his other projects, e.g. Parlour Bot with Podrick the Pigeon; a spooky mansion from his white cathedral realm; swimming; an FPS skirmish; a spaceship; a "Thule" open RPG (unclear, see questions).
- *Will said:* real skate brands (Toy Machine, Blind) are fine in a **private build only**. Anything public uses parody names.
- *Will said:* Gemini's 3D first drafts are "way too Minecrafty". Every 3D prompt must say: no cubes, no voxels, no blocky terrain, no pixel textures.

## Dimensions planned (PROPOSED)

| Dimension | What you do | Starts from |
|---|---|---|
| Open road (flagship) | Free roam driving, optional races | New: free vehicle controller + Unity terrain |
| The Drift (flagship) | Fly a ship through 3D space | Drift in Intergram, made 3D |
| The city (GTA style) | Musician's penthouse + Cadence studio, car theft, police, wanted level | Open road's car code, a free modular city pack, Cadence |
| Skate planets | Skate small round planets, jump between them | Stillness of the Void orbital realm (planet warps) |
| The spooky mansion | Explore a haunted white cathedral-mansion | Cathedral of the Pale Peak realm |
| Parlour Bot world | Podrick's damp old house and its games | woeman/parlourbot |
| Skirmish | Small FPS arena | Unity FPS sample assets |
| Casino | Walk the floor, sit at tables | Château de Solenne casino wing, Parlour Bot card logic |
| Sepia Gloaming, Blackreach, the Cenote, Chloro-Spire, the Void diorama | Walk, explore, swim, climb | The Gemini realms (HTML) |
| Four Drive realms | Garden of Sleeping Gods, City of Stolen Shadows, Funeral Express, Ocean Above Heaven | Gemini worlds in Will's Drive |
| "Thule" open RPG | Open RPG treatment of one of Will's games | Unclear |

## How we start (stage 1)

*Will said:* "figure out what my warlock looks like" and "convert the island with our farm and the castle, without the portals to the other stuff, for now, into this sort of RPG friendly file that can be in Unity."

1. **The warlock's look — ChatGPT leads.** Will is brainstorming with you now. See the section below.
2. **The island hub in Unity — Claude builds.** A Unity 6 (URP) project in `unity/` with the island, the farm and the castle (Haven Isle's citadel, rebuilt as a gothic castle) blocked out, a placeholder warlock with a third/first-person toggle and gamepad controls. **No portals yet.** It lives on a `claude/` branch and is not merged until Will has played it.
3. When Will has a warlock design he likes, it replaces the placeholder.

### Stage 1 in Unity: what Will asked for and what is built

The build is on branch `claude/warlock-unity-stage1` as draft pull request #3 (https://github.com/woeman/elsewhere/pull/3). **Don't merge it**: *Will said* to keep it on its `claude/` branch, not merged, until he has played it. It has been checked to compile but has not been opened or played in Unity. Lore in it is PROPOSED.

- **The island hub (CONFIRMED by Will):** Haven Isle, from Will's Gemini file (kept word for word in `realms/original/haven-isle-citadel-portal.html`). Will: use it as the island hub "with the farm and the castle/citadel, leaving the portal inactive for now". The portal is there but switched off.
- **Views and themes:** *Will said:* "a button you could press to cycle through... perspectives. So like change what theme the game is." One button cycles five views (third person, first person, over the shoulder, top down, isometric); another cycles three looks (gothic night, sunny farm, psychedelic).
- **Solid things stay solid:** *Will said:* "sometimes in Gemini... you can walk through something that is clearly there, and we don't want that." Every solid object has a collider, the warlock uses a CharacterController, and a collider check lists anything that looks solid but has no collider.
- **The cliff and the path:** *Will said* he wants the castle's cliff "a lot more jagged, rockier" and the path up "a lot more clear and kind of dangerous". The cliff is sharp low-poly rock shards (no cubes or blocks); the switchback trail has flagstones, a rope rail on the drop side with snapped spans, and loose stones.
- **A gothic castle with an interior:** *Will said:* "turn it into a proper, like, gothic castle... with interior castle, interior designs along that kind of theme." Curtain walls, towers, pointed windows, a walkable great hall and a tower stair.
- **The courtyard:** *Will said:* "very College of Winterhold sort of vibe." A cold, stately college courtyard round an arcane well. Our own design: nothing copied from Skyrim, no Skyrim names or assets.
- **Creepy, with a dungeon:** *Will said:* "a very creepy castle... some sort of dungeon in the bottom as well." Circling crows, flickering candles, drips, creaking doors and a low drone; under the hall a dungeon with cells (no torture) and a locked crypt door, kept for later.

## Designing the warlock — open for ChatGPT

Nothing about the warlock's look is decided. Spitball with Will. Things to settle:

- **Who is he/she/they?** Name, age, how they became a warlock, why they live on an island with a farm and a casino.
- **Silhouette.** What reads instantly from behind in third person, and what of it (hands, sleeves, staff) shows in first person?
- **Whimsical, not cartoon.** Will's other projects rule out cartoon looks. Painterly and slightly silly works; slapstick doesn't.
- **Clothes and kit.** Hat or no hat; robes, coat or something odder; a staff, a wand, a book, a familiar?
- **Spell look.** Colours and shapes of the warlock's magic (fireball, blink, turn-a-target-into-a-chicken are the first three proposed spells).
- **Beside the knight.** The knight is jet-black, ebony-inspired, battle-worn plate, helmet always closed. The warlock should look good next to him: contrast, not a match.
- **Works across worlds.** The same character has to sit in a gothic forest, a neon city, a space ship and a skate planet.

Questions to ask Will:
1. What three words describe the warlock?
2. Any character, real or fictional, whose *feel* (not look) he wants?
3. Male, female, neither, or the player chooses?
4. Human, or something else?
5. Does the warlock talk (and in what voice), or mutter?
6. A familiar or pet that follows them around?

**Deliverables (when Will okays them):** a character sheet (front, side, back, three expressions) and one painting of the island and château at dusk. Save on branch `chatgpt/warlock-look` in `art/concepts/warlock/` as `warlock-sheet.png` and `island-dusk.png`, open a pull request, don't merge.

## Who does what (PROPOSED)

| Who | Does | Saves to |
|---|---|---|
| Claude | Unity project, warlock, cameras, spells, portals, save, driving/flight code, reviews PRs | `claude/` branches, `unity/` |
| Gemini (Antigravity) | C# and dimension scenes in Unity; HTML realms as quick look tests | `gemini/<dimension>` branches |
| Grok (prompts in fours) | Knight's tales, spells, dimension lore, warlock banter | `grok/<topic>` branches, `unity/Assets/Elsewhere/Text/` |
| ChatGPT | The warlock's look, concept paintings, UI style, icons | `chatgpt/<topic>` branches, `art/concepts/` |
| Will | Picks free Asset Store packs, tweaks models in Blender, plays each build and decides | His Mac |

Every AI works on its own branch and opens a pull request. Nothing goes to main without Will's word.

## Open questions for Will

- Is Stillness of the Void the planet-hopping file for the skate planets?
- Is the spooky mansion Cathedral of the Pale Peak, and what is it called?
- Which game is "Thule"?
- Does the knight speak, or answer with gestures and his journal?
- Does the Unity game replace the idle phone Elsewhere, or sit beside it?
- How does the warlock RPG sit with the current canon, where the knight is the protagonist? (Proposed: the knight stays as himself; the warlock is a new player character and his friend.)
