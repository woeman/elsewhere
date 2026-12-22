# Vesper Slingshot

The normal Orrery entry loads `js/vesper.js` before `js/main.js`. Only Vesper Plaza’s equatorial 270° Gyre uses this effect. Wander still points to `preview/planet-skate/index.html`.

The magenta cue predicts continuing straight with the current push, brake and crouch. Steering or changing the orbit speed can close the opportunity. The game chooses the destination. Wheel light starts on a qualifying Vesper-to-Prism launch, and the ripple follows Prism's surface from the landing event. Returning to the room or respawning clears both.

## Reproduction

In an isolated test, start on Vesper 18 m behind the ramp centre, at 8 m/s along the ramp with the orbital clock at 63.37 s. Hold push. During the Gyre, hold Indy from 0.2 s to 61% of flight and request one backside 180 after 0.3 s. Expect a forward landing on Prism. Repeating from 67.45 s should give local air on Vesper with all three effects off.

## Checks

At 20, 30, 60 and 120 simulated updates per second the original and integrated entries gave identical skater, trick, score and camera samples. The isolated preview was captured with scripted controls in the game’s Three.js renderer via headless GLES. Browser, handset performance and physical gamepad play remain unverified.
