# The Low Meadow — realm manifest

**Status: PROPOSED.** Not canon. Do not treat this place, its name, or its scale as confirmed lore.

| | |
|---|---|
| id | `the-low-meadow` |
| title | The Low Meadow |
| entry | `scenes/elsewhere-meadow.html` |
| three.js | 0.170.0, jsDelivr ES module. No other dependencies. |
| renderer | WebGL, ACES, pixel ratio capped at 1.15 on coarse pointers / narrow screens and 1.5 otherwise. Antialias off on those devices. No shadow maps. |
| camera | Perspective, fov 66, near 0.06, far 180. Eye about 0.4 above the moss — fairy height. No body is shown. |
| spawn | `(0.12, ground+hover, 8.05)`, yaw 0 (looks down world −Z), pitch slightly up toward the moon. |
| landmarks | Low huge moon; parasol, toadstool and ghost mushrooms; bell, star and umbel flowers with bioluminescent centres; a ring of mushrooms around a tall umbel near `(0, -8)` — a **visual** landmark only, not a working portal. |
| traversal | Gentle bobbing flight. Desktop: WASD translates, mouse looks (pointer lock). Phone: drag steers, hold the moon button to fly forward. |
| movement signs | FPS basis. Yaw 0 looks down −Z. W forward, S back, A strafes left (−X at yaw 0), D strafes right. Pitch climbs or dips within a low hover band so you stay in the grass. |
| collision | Stem cylinders only, so caps can be flown under. Soft pushback outside the meadow disk. |
| audio | Optional quiet drone + filtered noise, started on the first gesture. Mute control top-right after entry. |
| performance | Instanced grass, reeds, flowers, clover, ferns and petals. Mushrooms, stones and crystals merged. Pollen and fireflies are one point shader. |
| tested | Headless Chromium, desktop 1280×800 and mobile 390×844. Scene rendered with no console errors. Control probe at yaw 0: W decreases Z, S increases Z, A decreases X, D increases X. **Not** tested on a physical phone. |
| known limits | Three.js loads from a CDN, so the file is not offline. No knight, no portal, no save. Wind and fireflies are cosmetic. A physical low-end phone may still need the instance counts lowered. |
