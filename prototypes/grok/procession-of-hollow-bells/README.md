# The Procession of Hollow Bells

**Status**: PROPOSED prototype (independent experiment for Elsewhere). Not canon.

A self-contained, playable 3D browser prototype of a colossal, abandoned medieval procession of autonomous bell-bearing creatures across a landscape of black glass, fossilised trees and sleeping stone faces. Gothic dark-fantasy, surreal, cosmic horror, beautiful melancholy. PS1-inspired low-poly geometry with modern materials, fog and atmosphere.

Preserved verbatim from the original generation. Do not modify the HTML; treat as immutable source per repository protocol.

## Creatures
Autonomous entities that walk, rest, react to one another and occasionally acknowledge the player:
- **Stilt-walkers**: Tall, thin-legged creatures carrying large bells. Ringing inverts gravity.
- **Multi-limbed Crawlers**: Low, skeletal multi-limbed forms. Ringing creates time-dilation zones.
- **Colossi**: Immense creatures whose heads reach the clouds. Ringing causes scale shift and acknowledgment.

They move independently with simple steering, bobbing, and occasional inter-creature reactions. Bells are carried on their backs and emit hollow resonant tones via Web Audio.

## Supernatural Mechanics
1. **Gravity Inversion (Stilt-walkers)**: Resonating (E near creature) temporarily inverts gravity (~8s). Player floats upward; world feels inverted.
2. **Time Dilation (Crawlers)**: Resonating or autonomous ringing slows time for creatures and thickens violet fog (~10s). Player movement is also affected inside the effect.
3. **Scale Shift / Acknowledgment (Colossi)**: Resonating (or F for distant call) temporarily shrinks the player's scale, making the world feel more colossal, with spectral gold accents.

**Spectacular Environmental Event**: After interacting with all three types, the procession aligns. Black glass ground liquefies into a near-perfect mirror, sleeping stone faces open their eyes with bruised-violet light, and a spectral procession of floating hollow bells appears in the sky. All bells ring in sequence. Permanent atmospheric shift.

## Controls
- Click to lock pointer / enter.
- WASD: move
- Mouse: look
- Space: jump
- E: resonate with nearest bell (within ~15 units)
- F: distant call to colossus
- IJKL: alternate camera pitch/yaw
- Mobile: on-screen buttons for movement, jump, resonate (appears on smaller screens)

## Dependencies
- Three.js r128 (CDN: cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js)
- PointerLockControls (CDN: unpkg.com/three@0.128.0/examples/js/controls/PointerLockControls.js)
- Web Audio API (native)
- No build step; pure self-contained HTML/CSS/JS.

## Integration Opportunities
- Adapt creature AI and bell effects into a full realm for the decommissioned knight to observe or traverse.
- Use as atmospheric interstitial or portal destination between realms.
- Extract procedural landscape (black glass + fossil trees + stone faces) and effect managers for reuse.
- Extend with journal entries, persistence, or knight autonomous presence per vertical slice goals.
- Potential portal candidate: the aligned procession or an awakened stone face.

## Known Limitations
- Simple kinematic movement and collision (ground height only).
- Crude scale effect via camera.scale.
- No full post-processing; relies on flat shading, fog, and materials for atmosphere.
- Mobile controls are basic.
- Not play-tested beyond code inspection; visual and audio quality depend on browser WebGL/Web Audio support.

## Manifest (per protocols/CONTRIBUTING.md)
- **Title**: The Procession of Hollow Bells
- **Entry point**: index.html
- **Dependencies**: Three.js r128 + PointerLockControls (CDN)
- **Controls**: As above
- **Collision**: Simple ground height clamp
- **Navigation**: Free exploration of ~300 unit black glass plane
- **Interactions**: Proximity E-key bell resonance (3 types), F-key colossus call, autonomous creature reactions
- **Portal candidates**: Aligned procession event, awakened stone faces
- **Audio**: Web Audio synthesized hollow bell tones (sine + triangle + filter decay)
- **Performance**: Low-poly, setPixelRatio limited, should run on modest hardware
- **Known issues**: See limitations; event is one-shot; no persistence

This prototype is an independent experiment and may be integrated into Elsewhere after review. Original source preserved verbatim.
