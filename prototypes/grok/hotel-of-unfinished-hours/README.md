# Elsewhere — The Hotel of Unfinished Hours

**Prototype status:** Vertical slice by Grok (collaborative team effort). PROPOSED realm, not yet canon.

Standalone playable Three.js HTML demonstrating autonomous knight existence inside impossible gothic hotel architecture.

## Mechanics

- **Autonomous knight:** State machine (wander, investigate interest points, rest, observe). Continues acting when player releases control. Short-term memory of recent states. Responds to environmental events.
- **Residents:** Four distinct inhabitants with independent routines and proximity reactions:
  - Concierge (slowly rigidifying; remembers check-in).
  - Lady of Shadows (patrols with anomalous suitcase).
  - Astronomer (listens to walls with ear trumpet).
  - Pianist (seated in ballroom).
- **Hotel memory:** localStorage persistence for at least three actions (checkedIn, movedVase, discoveredHidden, witnessedEvent). Changes observable on reload.
- **Spatial anomalies:** Corridor rearranges when unobserved. Guest room window shows impossible exterior (floating clock, inverted architecture). Hidden space discoverable via painting interaction.
- **Unexpected event:** Ballroom shadow dance with temporary reflective floor and swinging lights. Cinematic revelation of unfinished hours; not combat. Leaves memory trace.

Atmosphere: decaying Victorian gothic, tarnished brass, black marble, burgundy velvet, candlelight, fog, quiet surrealism.

## Controls

- Click canvas to lock pointer.
- WASD / IJKL: move (knight or free camera).
- Mouse: look.
- Space: jump (control mode).
- E: interact (residents, painting, vase, piano).
- C: toggle direct control ↔ free-roaming observation (knight continues autonomously).
- R or Reset button: clear memory and reload.

## Dependencies

- Three.js r160 via CDN (jsdelivr importmap).
- No other external assets or libraries.
- Modern browser with WebGL and pointer lock support.

## Limitations

- Simple raycast avoidance and gravity; no full navmesh or complex physics.
- Procedural primitive models; limited animation detail.
- Collision is basic (ground clamp + forward rays).
- Free camera and third-person share some mouse state.
- Event and rearrangements are approximate for vertical slice.
- Not yet play-tested on multiple devices; code inspection only.
- Integration with other realms requires adapters (no shared globals assumed).

## Integration opportunities

- Portal candidates: lobby elevator or hidden clock for dimensional travel.
- Journal system for knight memory.
- Shared knight model/material with other prototypes.
- Audio layer (ambient, event tones).
- More precise spatial memory and resident interactions.
- Mobile controls and quality settings.

## Manifest notes (per REALM_SPEC)

- Stable ID: hotel-of-unfinished-hours
- Entry: index.html
- Three.js: 0.160.0
- Spawn: lobby (0,0,4)
- Collision: bounding boxes + rays
- Interactions: proximity E-key
- Portal candidates: hidden space, ballroom event residue
- Known issues: sparse geometry in some rooms; event trigger probabilistic

Knight face remains fully enclosed under all conditions. All lore statements are PROPOSED pending owner review.

See AGENTS.md and protocols/ for contribution rules.
