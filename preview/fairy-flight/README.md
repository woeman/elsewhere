# Fairy flight preview (PROPOSED, private preview)

Status: **PROPOSED**. Not canon, not merged. A test of how flying feels on a phone, for Will to try before anything goes into `main`.

- `index.html` is one self-contained page (three.js r128 from cdnjs).
- World: *The Ocean Above Heaven* v4 from the `realms-fix` branch (`realms/v4/ocean-above-heaven_v4.html`), kept as it was apart from the changes below.
- Player: the fairy sprite. New controls: a floating one-thumb stick anywhere on screen (up = forward, down = drift back, left/right = turn; hold fully forward to speed up) and held Rise / Dive buttons on the right. Desktop: W/S, A/D, Space, C, Shift, F (check in), P (postcard), H (hide HUD).
- Camera: closer, fairy-scale chase camera; glow sprite on the fairy.
- Phone settings: pixel ratio 1, shadows off, loop pauses when the tab is hidden.
- Knight: a dark armoured silhouette built from primitives, closed great helm, plate gauntlets, cloak, sword point-down. Face and skin never shown. He is a solid object, turns his helm toward the sprite when it is near, and answers advice by gesture only.
- Check-in: one encounter adapted from Grok's proposal 10, "A Place Worth Returning To" (`lore/proposal-10-a-place-worth-returning-to`). Edited for canon: he never speaks, no bare hand. Three pieces of advice, each with a gesture and a short outcome. Marked PROPOSED in the page.

Tested headless here (jsdom with real three.js and a stubbed renderer): world builds, collision attaches, stick/rise/dive move the sprite, check-in opens on approach, gestures play, loop pauses when hidden, no script errors. Not tested on a real phone or GPU, and the knight's look has not been seen rendered.
