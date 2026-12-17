# Hotel of Unfinished Hours

A vertical slice prototype for *Elsewhere* — an interdimensional gothic dark-fantasy exploration experience set in a hotel that has never had a guest check out.

## Mechanics
- Autonomous knight who continues to exist and act when not under direct player control.
- State machine: wander, investigate interest points, rest, observe.
- Four residents with independent routines and proximity reactions.
- Impossible architecture: changing corridor (when unobserved), guest room with surreal window view, ballroom event, hidden space.
- Hotel memory via localStorage (persistent changes from player actions).
- Unexpected cinematic event in the ballroom (shadow dancers, reflective floor).

## Controls
- Click canvas to lock pointer.
- WASD: move (knight or free camera).
- Mouse: look.
- Space: jump (knight).
- C: toggle direct control / free-roaming observation.
- E: interact with residents or painting.
- R or Reset button: clear memory and reload.

## Dependencies
- Three.js r160 (via jsDelivr CDN importmap).
- No external assets; all geometry and materials are procedural.

## Limitations
- Vertical slice: limited geometry detail, simple collision (raycast avoidance + gravity), basic animations.
- Corridor rearrangement and event are simplified but functional.
- Not fully play-tested in all browsers; intended as an experimental demonstration of autonomous existence.
- Memory system covers core flags (checkedIn, movedVase, witnessedEvent, discoveredHidden).

## Integration Opportunities
- Portal candidates from ballroom or hidden space into other realms.
- Expand resident AI and knight memory into shared journal system.
- Enhance materials, lighting, and spatial distortions for richer atmosphere.
- Connect to Sepia Gloaming or other prototypes as per AGENTS.md direction.
- Add audio (Web Audio API for ambient and event).

This prototype follows the canon: knight face never revealed, autonomous existence, decaying gothic atmosphere.
