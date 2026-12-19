# The Clockwork Orchard

> **Status:** PROPOSED realm lore and Unity scene deliverable (awaiting owner approval for canon per `AGENTS.md` and `protocols/CONTRIBUTING.md`).

- **Realm ID:** `clockwork-orchard`
- **Unity Scene:** `unity/Assets/Realms/ClockworkOrchard/ClockworkOrchard.unity`
- **Scene Name (for `RealmGate.All`):** `ClockworkOrchard`
- **Visual Direction:** Psychedelic low-poly dark fantasy — burnished antique brass trees that tick with spoked escapement gears, hinged bivalve pocket-watch fruits glowing opal-cyan and gold, twilight velvet terraces inlaid with luminous brass meridian rings, and a colossal mechanical sun crawling across a northern horizon rail. Zero cubes, voxels, blocky terrain, or pixel textures.

---

## Lore (PROPOSED)

High in an airless fold between dusk and dinner-time lies an orchard planted by horologists who grew tired of measuring seasons that refused to obey their pendulums. Rather than accept the unruly slant of ordinary daylight, they cast a curving amphitheatre of plum-dark soil inlaid with three concentric brass meridian rings, grafted copper saplings onto escapement wheels, and bolted a forty-six-metre twin-rail horizon track along the northern ridge so that even the sun would be obliged to keep an honest schedule.

The resulting grove of **The Clockwork Orchard** is neither wholly machine nor wholly wood. Its spiralling brass trunks grip the velvety earth with flared copper roots, while toothed gears turned from verdigris bronze sit snugly inside each forked trunk and crown hub. Every second — or three-quarters of a second on the younger plum boughs — each tree shivers with an audible damped *tick*, swinging a lenticular brass pendulum beneath its canopy of gilded emerald-bronze leaves. Walking down the southern pergola feels like stepping inside the open caseback of a vast cathedral pocket watch whose springs have been left out in warm evening dew.

Instead of soft-skinned apples or pears, the orchard's boughs bear heavy scalloped brass shells that hang like heirloom timepieces. When a fruit ripens, its clasp clicks sharply and its hinged upper dome springs wide open, revealing an illuminated cream-and-opal enamel clock face, whirling Breguet brass hands, and a pulsing double-terminated crystal of **Chronos-Nectar**. The fruit holds its mouth open to the raking sunset light for several tranquil breaths before snapping shut again, bottling a fraction of twilight inside its ribs.

Overhead, the sky never rushes into pitch black. Along the northern meridian rail rides the **Mechanical Sun** — a fluted molten-gold core collared by counter-rotating toothed rings and an orbiting verdigris counterweight. It inches along its curved track in a slow, contemplative mechanical sunset, dragging the orchard's shadows across the brass floor rings from molten tangerine-amber through crimson-rose into deep velvet dusk before winding patiently back toward late afternoon.

The horologists who raised this place departed centuries ago — some say they wound themselves too tightly and stepped straight into next Thursday — leaving only their porcelain-and-brass caretaker, **Vesper-IX**, beneath an open Art Nouveau conservatory gazebo on the eastern terrace. Inside Vesper-IX's rounded glass-and-brass head dome grows a tiny glowing bonsai bud; copper shoulder gears tick beside its gilded chest pendulum as it trims errant twigs with curved silver-brass shears. Lately, however, a plague of dark-iron **Rust-Moths** with glowing crimson wings has been slipping down from the outer hills to gnaw at the ticking trees and steal open nectar. Worse still, three ancient Meridian trees — the **Dawn-Bent Pear**, **Noon-Crowned Fig**, and **Dusk-Weeping Plum** — have grown **Ripened Mainspring Fruits** slightly out of phase, causing the horizon sun to lag by a thirteenth second every dusk.

Long before the warlock arrived through the castle gateway, the decommissioned knight in sealed jet-black plate wandered down the orchard's meridian rings. His enclosed visor never parted, and he declined Vesper-IX's offer of a teacup of warm oil, yet he spent half an evening watching the mechanical sun cross a single brass cross-strut before nodding once to the gardener and stepping quietly back through the portal arch.

---

## The Idle Loop: *Chronos-Nectar Harvest & Rust-Moth Ward*

Implemented in `ClockworkIdleOrchardLoop.cs` and active automatically on entry (toggleable at any time with `O`; never overrides player controls or camera):

- **Orbiting Brass Astrolabe Familiar:** A spinning concentric armillary sphere orbits the warlock's shoulder while the player watches the ticking grove and slow sunset, or explores freely.
- **Automatic Pocket-Watch Fruit Harvesting:** Whenever any pocket-watch fruit across the orchard pops its hinged lid open (`ReadyToHarvest`), the Astrolabe Familiar automatically extends a golden-teal pendulum arc to siphon **+1 Chronos-Nectar** (`Fruits Harvested` tally), chiming the fruit's metallic clasp and clock-bell resonance. If the warlock stands near a Quest Meridian Mainspring fruit, the familiar can harvest that automatically too.
- **Automatic Combat (*Rust-Moth Ward*):** Faceted iron **Rust-Moths** orbit the brass boughs trying to tarnish the gears. Between fruit blooms, the familiar automatically fires amber-crimson arcs to zap incoming Rust-Moths into golden sparks (**+2 Chronos-Nectar**, `Moths Cleared` tally) before they respawn on a 10-second cycle.
- **Progression:** Every 12 weighted points (`NectarGathered + MothsCleared * 2`) raises **Escapement Level**, accelerating harvest/ward cadence from 2.55 s down to 1.30 s. Completing Vesper-IX's quest doubles all Chronos-Nectar yields (**2x**).

---

## The Quest: *The Thirteenth Second*

Given by **Vesper-IX, The Gardener Automaton** (`GardenerAutomaton.cs`) inside the eastern **Conservatory Gazebo** (`(8.5, 0.35, 6.0)`):

1. **Speak with Vesper-IX (`E` / gamepad `X`):** Vesper-IX rotates its glass-domed bonsai head toward the warlock, chimes a three-note brass celesta greeting, and explains that the horizon sunset is slipping by a thirteenth second each evening.
2. **Gather Three Ripened Mainspring Watch-Fruits (`0/3`):** Three tall golden-opal light plumes mark the ancient Meridian trees across the orchard:
   - **Dawn-Bent Pear Mainspring** (west terrace, `(-17.5, -5.5)`)
   - **Noon-Crowned Fig Mainspring** (northern grove, `(-2.5, 23.5)`)
   - **Dusk-Weeping Plum Mainspring** (east ridge, `(19.5, 17.5)`)
   Collect them by pressing `E` / `X` at each sculpted stone pedestal, or let the orbiting Astrolabe Familiar harvest them automatically while you stand nearby.
3. **Return to Vesper-IX (`E` / `X`):** Deliver the three Mainsprings so Vesper-IX can wind the Great Horizon Escapement.
4. **Reward — *Golden Hour Bloom*:** A resonant golden chord swells across the orchard, **every pocket-watch fruit pops open simultaneously** in an incandescent opal-and-amber chorus, the slow mechanical sunset warms into an extended Golden Hour glow, and idle Chronos-Nectar yields permanently double (**2x**).

*(Tip: press `U` at any time to toggle a 10x fast-preview sweep of the Slow Mechanical Sunset, or leave it at its natural 210-second contemplative rhythm.)*

---

## Castle Gateway Integration & Scene Contract

Follows `docs/realms/REALM-SPEC.md` and `unity/Assets/Elsewhere/Scripts/Realms/RealmGate.cs`:

- **Entry Marker (`RealmArrival`):** `(0.00, 1.54, -25.60)` on the southern arrival terrace facing `+Z` (`yaw = 0°`), looking straight through the ticking brass grove toward Vesper-IX's conservatory gazebo and the colossal northern sunset orrery.
- **Exit Marker (`RealmReturn`):** `(0.00, 2.85, -32.20)` up a gentle ~11° terrace rise directly behind arrival inside a sculpted brass-and-copper clockwork gateway arch crowned by a rotating toothed gear and amber-violet portal vortex. Walking within `2.2 m` returns the warlock to Haven Isle's castle great hall via `RealmGate`.
- **No Competing Camera / Player / EventSystem:** Saved scene has zero active `Camera`, `WarlockController`, or `EventSystem`. When loaded via `RealmGate`, `ClockworkOrchardController` uses the castle's warlock and camera, enables URP post-processing while active, isolates fog/sky/lighting/shader globals strictly while `Live`, and restores the castle's camera & skybox cleanly in `OnDestroy()`. Opens and plays standalone in Unity Editor as well.
- **Colliders:** Verified by `AuditSceneColliders` (matching `Elsewhere.ColliderAudit`) during scene build with **0 missing colliders**. Terrain, meridian rings, brass tree trunks, animated toothed gears (convex `MeshCollider`), gazebo dome & floor, Vesper-IX (`CapsuleCollider`), pocket-watch fruits (`SphereCollider`), pedestals, horizon pylons/tracks, and portal frame are all solid; pass-through effects (canopy wisps, swinging pendulums, sun halo, portal veil, quest light plumes, floating familiar/moths) carry serializable `ClockworkPassable` bridged onto `Elsewhere.Passable` at runtime.
- **Suggested `RealmGate.All` Entry (for Claude's integration pass — not modified on this branch):**

```csharp
new RealmEntry
{
    Id = "clockwork-orchard",
    Title = "The Clockwork Orchard",
    Scene = "ClockworkOrchard",
    Blurb = "Ticking brass trees, pocket-watch fruit, a slow mechanical sunset, and a gardener automaton",
    Colour = new Color(0.95f, 0.64f, 0.28f)
},
```

---

## Asset Manifest (Source & Licence)

Every asset inside `unity/Assets/Realms/ClockworkOrchard/` was procedurally authored from scratch for *Elsewhere* (zero third-party downloads). All original assets are released under **CC0 1.0 Universal** (free for commercial and non-commercial use without restriction).

### Scene & Post-Processing
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/ClockworkOrchard.unity` | Main Unity 6 URP realm scene | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/ClockworkPostProcessProfile.asset` | URP VolumeProfile (Warm Sunset Bloom, ACES Tonemapping, Vignette, ColorAdjustments) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Custom URP HLSL Shaders
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/Shaders/ClockworkSky.shader` | Dynamic slow mechanical sunset skybox with moving sun bloom, celestial astrolabe arcs & twilight stars | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Shaders/ClockworkBrassFoliage.shader` | Iridescent gilded bronze-emerald canopy shader with rhythmic mechanical tick-shiver & opal rim glow | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Shaders/ClockworkSunHalo.shader` | Additive molten-amber & crimson sunset corona rays | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Shaders/ClockworkPortalVortex.shader` | Swirling amber-brass & violet clockwork return portal curtain | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Shaders/ClockworkMeridianGlow.shader` | Rhythmic ticking luminous brass meridian floor veins | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Runtime & Editor C# Scripts
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkPalette.cs` | Psychedelic brass-and-sunset colour & fog palette constants | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkAudio.cs` | Procedural PCM synthesizer (ticking orchard bed, watch clasp chime, nectar, moth zap, Vesper-IX celesta, golden bloom) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkMechanicalSunset.cs` | Slow horizon sun carriage motion, concentric toothed gear ticking, sky/fog/light colour interpolation & `U` preview toggle | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkTreeTick.cs` | Discrete smooth-damped escapement ticking on brass tree trunk gears, crown wheel & swinging pendulum | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkWatchFruit.cs` | Hinged pocket-watch fruit opening/closing animation, spinning hands, glowing Chronos jewel & quest mainspring state | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/GardenerAutomaton.cs` | Vesper-IX Gardener Automaton animation, head tracking, dialogue & "The Thirteenth Second" quest state machine | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkIdleOrchardLoop.cs` | Automatic Astrolabe Familiar, Pocket-Watch Nectar harvesting & Rust-Moth combat idle loop | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkPortalMarker.cs` | Rotating return arch crown gear, beacon light & proximity prompt | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkPassable.cs` | Serializable pass-through tag bridging onto `Elsewhere.Passable` before `ColliderAudit` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/ClockworkOrchardController.cs` | Master realm controller, gateway lifecycle, interaction handler, Golden Hour trigger & HUD | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/Editor/ClockworkTextureFactory.cs` | Procedural 512x512 smooth texture & normal-map generator | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/Editor/ClockworkMeshFactory.cs` | Procedural smooth low-poly brass tree, gear, pocket-watch, orrery & automaton mesh generator (zero cubes) | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Scripts/Editor/ClockworkSceneBuilder.cs` | Deterministic Unity scene, material, prefab & ColliderAudit builder | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Procedural Textures (512x512 PNG, Trilinear Filtered)
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/Textures/T_OrchardBrass.png` & `_N.png` | Hammered filigree antique brass with verdigris oxidation + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Textures/T_OrchardEarth.png` & `_N.png` | Velvet twilight plum-moss orchard soil with brass petal flecks + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Textures/T_OrchardStone.png` & `_N.png` | Gold-veined conservatory garden stone + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Textures/T_WatchDial.png` | Ornate cream-opal guilloche enamel pocket-watch face with 12 hour & 60 minute ticks | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Textures/T_AutomatonPorcelain.png` & `_N.png` | Kintsugi gold-veined ivory porcelain for Vesper-IX + normal map | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |

### Procedural Meshes (Smooth Low-Poly `.asset` Meshes)
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_OrchardTerrain.asset` | Smooth rolling velvet amphitheatre & orchard hillsides | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_MeridianRing.asset` | Flat inlaid brass meridian ground ring | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_BrassTreeTrunk.asset` | Spiralling tapered brass trunk with 4 root buttresses & 5 arched boughs | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_TreeCanopy.asset` | Sculpted billowing low-poly gilded orchard canopy cluster | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_ToothedGearLarge.asset` | 16-tooth spoked clockwork brass gear wheel | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_ToothedGearSmall.asset` | 12-tooth spoked clockwork gear wheel | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_PendulumBob.asset` | Slender brass pendulum rod & lenticular teardrop bob | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_WatchShellHalf.asset` | Scalloped domed bivalve pocket-watch fruit half-shell | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_WatchDialDisc.asset` | Circular pocket-watch enamel dial disc | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_WatchHand.asset` | Tapered Breguet-style brass clock hand | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_JewelCore.asset` | Double-terminated faceted Chronos-Nectar crystal gem | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_HorizonTrackArc.asset` | 92 m twin-rail northern meridian sunset track arc | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_HorizonPylon.asset` | Sculpted tapered copper-stone horizon support pylon | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_MechanicalSunCore.asset` | Fluted molten solar sphere core | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_SunHaloDisc.asset` | Circular sun corona halo disc | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_GazeboDome.asset` | 8-ribbed Art Nouveau wrought-brass conservatory dome & spire | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_GazeboFloor.asset` | Circular stepped stone gazebo platform | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_GardenerBody.asset` | Sculpted porcelain-and-brass torso & pleated bell robe of Vesper-IX | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_GardenerHeadDome.asset` | Rounded glass-and-brass terrarium head dome with visor band | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_GardenerShearsArm.asset` | Articulated copper arm & crescent brass pruning shears | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_AstrolabeFamiliar.asset` | Concentric interlocking armillary brass rings & jewel core | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_RustMoth.asset` | Smooth faceted dark-iron clockwork moth with swept wings | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_BrassPortalArch.asset` | Pointed brass-and-copper gateway return arch & stepped plinth | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_ClockworkPortalVeil.asset` | Pointed-arch portal vortex membrane | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_OrchardPedestal.asset` | Sculpted lathed garden pedestal for Meridian Mainspring fruits | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Meshes/M_QuestBeamPlume.asset` | Tapered vertical golden-opal beacon plume | Original procedural (Gemini) | CC0 1.0 Universal (commercial-free) |

### Materials & Prefabs
| Asset Path | Description | Source / Author | Licence |
|---|---|---|---|
| `unity/Assets/Realms/ClockworkOrchard/Materials/Mat_*.mat` (18 materials) | `Mat_ClockworkSky`, `Mat_BrassFoliage`, `Mat_MechanicalSunHalo`, `Mat_ClockworkPortalVortex`, `Mat_MeridianGlow`, `Mat_BurnishedBrass`, `Mat_AgedCopper`, `Mat_VerdigrisBrass`, `Mat_OrchardEarth`, `Mat_OrchardStone`, `Mat_WatchDial`, `Mat_AutomatonPorcelain`, `Mat_MechanicalSunCore`, `Mat_OpalWatchJewel`, `Mat_QuestGoldJewel`, `Mat_AstrolabeFamiliar`, `Mat_RustMoth`, `Mat_QuestBeaconPlume` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |
| `unity/Assets/Realms/ClockworkOrchard/Prefabs/PF_*.prefab` (4 prefabs) | `PF_BrassClockworkTree`, `PF_PocketWatchFruit`, `PF_ClockworkReturnArch`, `PF_GardenerAutomaton` | Original (Gemini for Elsewhere) | CC0 1.0 Universal (commercial-free) |

### Engine / Package Dependencies Used
| Dependency | Source | Licence |
|---|---|---|
| Unity URP built-in shaders (`Universal Render Pipeline/Lit`, `Universal Render Pipeline/Unlit`) & `com.unity.render-pipelines.universal` (17.7.0) | Unity Technologies (already installed in project) | Unity Companion / Unity Engine Licence (free for commercial use under Unity plan terms) |
| Elsewhere Core (`WarlockController`, `WarlockCamera`, `WarlockInput`, `RealmGate`, `Look`, `Passable`, `ColliderAudit`) | `woeman/elsewhere` (`claude/warlock-unity-stage1`) | Repository project licence |
