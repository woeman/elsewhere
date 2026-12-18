# The Drowned Cathedral

> **Status:** PROPOSED realm lore and Unity scene deliverable (awaiting owner approval for canon per `AGENTS.md` and `protocols/CONTRIBUTING.md`).

- **Realm ID:** `drowned-cathedral`
- **Unity Scene:** `unity/Assets/Realms/DrownedCathedral/DrownedCathedral.unity`
- **Scene Name (for `RealmGate.All`):** `DrownedCathedral`
- **Visual Direction:** Psychedelic low-poly dark fantasy — wet gothic basalt, shattered jewel stained glass, violet cathedral light shafts, patinated bronze bells visible beneath iridescent knee-deep water, and deep subterranean crypt shadows. Zero cubes, voxels, blocky terrain, or pixel textures.

---

## Lore (PROPOSED)

Before the violet tide climbed the cliff stairs, the basilica stood above a dry salt basin and went by a longer name that none of its surviving bell-casters bother to finish: the Collegiate Nave of Saint Vespera-Under-Glass. Its builders did not raise the soaring ribbed vaults to keep rain out; they raised them to hold sound in. Every fluted compound pier, every pointed arcade arch, and every curved stone pew was cut to a single acoustic proportion so that when the five bronze bells of the crossing were rung in sequence, the note lingered in the masonry for a full hour after the clappers stilled. Pilgrims who crossed from neighbouring realms came to set their pocket-clocks, their compass needles, and their grief by that decaying hum.

The water arrived without a storm. On an evening of ultraviolet eclipse, the salt mirror beneath the apse swelled through the drainage culverts and rose cleanly over the mosaic medallions of the nave, stopping precisely two steps below the dry narthex threshold and two steps below the high altar dais — as though the flood itself had taken Holy Orders and refused to cross either boundary. Yet its weight was not merciful. The timber belfry beams rotted within a season, and one by one the five great bronze bells dropped straight through the crossing vaults into the central stone basin. None of them broke silence when they struck the flooded mosaic. Instead, the brine slowed their clappers into long, haunting underwater strokes, turning every vesper chord into an expanding violet ring across the surface.

That same eclipse shattered the upper crescent of the Great Rose Window behind the high altar and cracked every aisle lancet along the nave. Jagged petals of amethyst, rose-magenta, cerulean, and amber stained glass still cling to the stone tracery or jut obliquely out of the flooded floor like luminous coral. Through the missing vault ribs and broken rose panes pours an unblinking violet twilight that splits into dusty shafts above the water, illuminating the tilted bronze bells resting below.

Drawn by the trapped harmonics, **Abyssal Barnacle Shades** — fluted dark-violet wraiths encrusted with iridescent sea-husks — began drifting through the broken lancets to feed on the bells' decay and choke the nave's song into flat silence. Rather than flee, the cathedral's final choir-master, **Cantor Orelion**, carried his double-pronged crystal **Tuning Fork** behind the eastern bank of silver-bronze organ pipes, descended the hidden winding stair beneath the apse, and pulled the carved reliquary door shut behind him. Three bell-sigil lenses were set beside the archway so the crypt would only unseal cleanly when the outer nave bells were brought back into tune. There Orelion laid himself down in his tapered stone sarcophagus, still holding the fork against his chest so that if ever a traveller tuned the drowned choir again, the Great Abyssal Bourdon in the central basin would answer.

Once, years before the warlock stepped through the castle's obsidian arch, the decommissioned knight in sealed jet-black plate came through the narthex and stood on the dry landing for three unhurried days. His enclosed visor never lifted, and he spoke not a word to the shades or the drowned water; he merely listened to the muffled bronze stroke of the Matins bell beneath the surface, scratched a neat curved chevron into the flagstone pointing toward the eastern organ pipes, and walked quietly back into the violet veil. The tide has never erased that mark.

---

## The Idle Loop: *Resonance of the Drowned Choir*

Implemented in `DrownedIdleChoirLoop.cs` and active automatically as soon as the warlock enters the realm (toggleable at any time with `O`; never hijacks player movement or camera controls):

- **Orbiting Astral Resonance Familiar:** A smooth sculpted amethyst-and-teal reliquary orb orbits above the warlock's shoulder while the player stands watching or explores freely.
- **Automatic Combat:** Fluted spectral **Abyssal Barnacle Shades** patrol around the submerged bells and shattered lancet bays. The familiar automatically acquires shades in sight and fires curved violet-gold resonance arcs, banishing them in two strikes for **+2 Drowned Echoes** (`Shades Banished` tally) before they respawn on an 11-second cycle.
- **Automatic Gathering:** Luminous **Choir Echo Motes** rise from the flooded nave and drift along the aisles. When no shade takes priority, the familiar automatically siphons floating Echoes (**+1 Drowned Echo** each) and respawns fresh motes periodically.
- **Automatic Bell Resonance:** Between combat and siphoning cycles, the familiar channels violet arcs directly into the submerged cathedral bells, steadily charging and tolling them underwater with expanding water ripples and harmonic bell synthesis — meaning the player can watch the entire cathedral awaken and progress purely through observation, or wade in and accelerate it by hand.
- **Progression:** Every 12 weighted points (`EchoesGathered + ShadesBanished * 3`) increases **Choir Level**, speeding up the familiar's cadence from 2.65 s down to 1.35 s. Completing the realm quest doubles all Echo yields (**2x**).

---

## The Quest: *The Unrung Vespers*

Managed by `DrownedCathedralController.cs`, `DrownedBell.cs`, and `DrownedCryptSeal.cs`:

1. **Attune the Three Submerged Nave Bells:** Locate the **Bell of Vespers** (west aisle), **Bell of Matins** (east aisle), and **Bell of Compline** (north nave). Stand nearby and press `E` (gamepad `X`) to toll and attune them, or watch your idle Resonance Familiar charge them to 100% automatically. Each toll sends an iridescent shock-ring across the flooded water (`_DrownedBellPulsePos` / `_DrownedBellPulseTime`) and plays a procedural submerged D-minor bronze bell chime.
2. **Unseal the Hidden Crypt:** Once all three nave bells resonate, the three sigil lenses beside the hidden archway behind the **eastern apse organ pipes** flare teal and the carved stone reliquary door slides smoothly upward with a subterranean rumble. (Impatient explorers who discover the hidden archway early can also force the seal directly with `E` / `X`.)
3. **Descend & Claim the Cantor's Tuning Fork:** Walk down the 36-step solid curved stone spiral staircase into the subterranean vaulted **Crypt of Cantor Orelion** (`Y = -6.2 m`). Approach the tapered stone sarcophagus and press `E` / `X` to claim the floating crystal **Cantor's Tuning Fork**.
4. **Reward:** The **Great Abyssal Bourdon** resting underwater in the central nave basin awakens with a deep D-minor choral crescendo and golden-teal glow, permanently granting **2x Drowned Echoes** in the idle loop.

---

## Castle Gateway Integration & Scene Contract

Follows `docs/realms/REALM-SPEC.md` and `unity/Assets/Elsewhere/Scripts/Realms/RealmGate.cs`:

- **Entry Marker (`RealmArrival`):** `(0, 1.82, -25.8)` on the dry narthex landing, facing `+Z` (`yaw = 0°`) straight down the flooded gothic nave toward the submerged bells and Shattered Great Rose Window.
- **Exit Marker (`RealmReturn`):** `(0, 1.60, -32.2)` directly behind arrival inside a monumental carved obsidian gothic arch filled with a swirling violet portal vortex. Walking within `2.2 m` returns the warlock to the castle great hall via `RealmGate`.
- **No Competing Camera / Player / EventSystem:** Saved scene contains zero active `Camera`, `WarlockController`, or `EventSystem`. When loaded via `RealmGate`, `DrownedCathedralController` borrows the castle's warlock and camera, enables URP post-processing temporarily, isolates fog/skybox/ambient strictly while active, and restores everything cleanly in `OnDestroy()`. If opened directly in Unity Editor without the castle, it automatically spawns a standalone warlock and `WarlockCamera`.
- **Colliders:** Verified by `Elsewhere.ColliderAudit.Run` during scene construction with **0 missing colliders**. Every walkable surface, pier, arch, pew, glass shard, bell, stair step, crypt vault wall, and sarcophagus has a fitted `MeshCollider`; pass-through visuals (water surface, violet light shafts, portal vortex, glow rings, floating familiar/motes/shades) carry `Elsewhere.Passable`.
- **Suggested `RealmGate.All` Entry (for Claude's integration pass — not modified on this branch):**

```csharp
new RealmEntry
{
    Id = "drowned-cathedral",
    Title = "The Drowned Cathedral",
    Scene = "DrownedCathedral",
    Blurb = "A flooded gothic nave under violet light, submerged bronze bells, and a sealed crypt",
    Colour = new Color(0.62f, 0.34f, 0.96f)
},
```

---

## Asset Manifest (Source & Licence)

Every asset in `unity/Assets/Realms/DrownedCathedral/` was created from scratch procedurally for *Elsewhere* (zero third-party models, textures, or audio downloads). All original assets are released under **CC0 1.0 Universal** (free for commercial and non-commercial use without restriction).

### Scene & Post-Processing
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/DrownedCathedral.unity` | Main Unity 6 URP realm scene | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/DrownedPostProcessProfile.asset` | URP VolumeProfile (Bloom, ACES Tonemapping, Vignette, ColorAdjustments) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Custom URP HLSL Shaders
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/Shaders/DrownedSky.shader` | Psychedelic violet twilight nebula, moon halo & starlight skybox shader | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Shaders/DrownedWater.shader` | Translucent flooded nave water with iridescent Fresnel, caustics & expanding bell shock-rings | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Shaders/DrownedStainedGlass.shader` | Backlit jewel stained-glass shader with dark lead cames & resonance pulse | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Shaders/DrownedLightShaft.shader` | Volumetric additive violet/magenta slanted cathedral light shafts | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Shaders/DrownedPortalVortex.shader` | Swirling obsidian-amethyst return gateway veil | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Runtime & Editor C# Scripts
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedPalette.cs` | Psychedelic violet dark-fantasy palette & atmosphere constants | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedAudio.cs` | Procedural PCM synthesizer (drone, underwater bronze bells, echoes, shade banish, crypt rumble) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedBell.cs` | Swaying submerged bell behaviour, water ripple driver & attunement state | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedCryptSeal.cs` | Sliding stone crypt seal, 3 bell-sigil lenses & Cantor's Tuning Fork relic | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedPortalMarker.cs` | Gateway return arch beacon light & proximity prompt | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedIdleChoirLoop.cs` | Automatic idle familiar, Abyssal Shade auto-combat, Echo gathering & bell tolling | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedPassable.cs` | Serializable pass-through tag bridging onto `Elsewhere.Passable` before `ColliderAudit` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/DrownedCathedralController.cs` | Master realm controller, gateway lifecycle, quest tracker & HUD | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/Editor/DrownedTextureFactory.cs` | Procedural 512x512 smooth texture & normal-map generator | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/Editor/DrownedMeshFactory.cs` | Procedural smooth low-poly gothic & organic mesh generator (zero cubes) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Scripts/Editor/DrownedSceneBuilder.cs` | Deterministic Unity scene, material, prefab & ColliderAudit builder | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Procedural Textures (512x512 PNG, Trilinear Filtered)
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/Textures/T_CathedralStone.png` & `_N.png` | Weathered damp gothic basalt ashlar + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Textures/T_NaveMosaic.png` & `_N.png` | Gothic rosette inlaid stone floor mosaic + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Textures/T_BellBronze.png` & `_N.png` | Patinated hammered cathedral bronze with verdigris + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Textures/T_StainedGlass.png` | Radial jewel-toned stained glass mandala with dark lead cames | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Textures/T_CryptStone.png` & `_N.png` | Deep damp obsidian crypt stone with teal algae veining + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |

### Procedural Meshes (Smooth Low-Poly `.asset` Meshes)
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_NaveBasinFloor.asset` | Smooth contoured flooded nave basin, dry narthex, raised apse & crypt stairwell opening | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_WaterSurface.asset` | Subdivided flooded nave water plane | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_OuterBasaltShell.asset` | Sculpted abyssal basalt cliff rim surrounding the cathedral | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_GothicPier.asset` | Fluted lathed gothic compound column with capital & plinth | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_PointedArchRib.asset` | Swept pointed gothic arcade arch rib | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_VaultRibSpan.asset` | Swept transverse nave vault rib span | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_LancetWindowFrame.asset` | Tall pointed aisle lancet window surround | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_BrokenGlassShard.asset` | Sculpted jagged fractured stained-glass shard | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_GreatRoseTracery.asset` | 12 m shattered gothic rose window stone tracery wheel | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_GreatRoseGlass.asset` | Matching shattered stained-glass rose window panes | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_CathedralBell.asset` | Lathed flared gothic bronze cathedral bell with internal clapper | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_CurvedStonePew.asset` | Scroll-ended curved stone nave pew | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_AltarDais.asset` | Concentric stepped circular sanctuary dais | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_AltarTable.asset` | Fluted chalice-pedestal gothic altar | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_OrganPipes.asset` | Curved sweeping cluster of 9 tapered cathedral organ pipes | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_PortalArch.asset` | Monumental pointed gothic obsidian entry/exit arch | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_PortalVeil.asset` | Pointed-arch portal vortex sheet | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_LightShaft.asset` | Tapered volumetric god-ray light cone | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_CryptVaultRoom.asset` | Subterranean domed circular gothic crypt with curved ribs & entry portal | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_CryptStairStep.asset` | Curved wedge stone spiral stair tread | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_CryptDoorSlab.asset` | Pointed arched carved stone reliquary door slab | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_Sarcophagus.asset` | Chamfered tapered gothic stone sarcophagus of Cantor Orelion | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_RelicCrystal.asset` | Twin-pronged crystal Cantor's Tuning Fork relic | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_ChoirOrb.asset` | Faceted teardrop resonance orb with tilted halo ring | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_AbyssalShade.asset` | Fluted organic spectral sea-wraith with curling tendrils | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_SteppingDais.asset` | Circular chamfered stepping medallion slab | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Meshes/M_GlowRing.asset` | Smooth torus bell resonance halo | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |

### Materials & Prefabs
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/DrownedCathedral/Materials/Mat_*.mat` (16 materials) | `Mat_DrownedSky`, `Mat_DrownedWater`, `Mat_VioletLightShaft`, `Mat_PortalVortex`, `Mat_StainedGlass`, `Mat_CathedralStone`, `Mat_NaveMosaic`, `Mat_CryptStone`, `Mat_BellBronze`, `Mat_OrganSilver`, `Mat_PortalObsidian`, `Mat_ChoirFamiliar`, `Mat_ChoirEchoMote`, `Mat_AbyssalShade`, `Mat_RelicCrystal`, `Mat_BellGlowRing` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/DrownedCathedral/Prefabs/PF_*.prefab` (5 prefabs) | `PF_GothicPier`, `PF_SubmergedBell`, `PF_CurvedStonePew`, `PF_BrokenGlassShard`, `PF_GatewayReturnArch` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Engine / Package Dependencies Used
| Dependency | Source | Licence |
|---|---|---|
| Unity URP built-in shaders (`Universal Render Pipeline/Lit`, `Universal Render Pipeline/Unlit`) & `com.unity.render-pipelines.universal` (17.7.0) | Unity Technologies (already installed in project) | Unity Companion / Unity Engine Licence (free for commercial use under Unity plan terms) |
| Elsewhere Core (`WarlockController`, `WarlockCamera`, `WarlockInput`, `RealmGate`, `Look`, `Passable`, `ColliderAudit`) | `woeman/elsewhere` (`claude/warlock-unity-stage1`) | Repository project licence |
