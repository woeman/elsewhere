# The Dark · The Slow Pass

Enter from Wander as usual. Lift off, wait for “You have control” and climb through the Veil. The first upward crossing at 14 km places one fixed relay off the flight path. From Lamplight 90.1, press ] or D-pad down twice to hear Low Orbit Bossa at 99.3 FM.

Release thrust, brake when prompted, then let go around 175 km/h. Leave the chase camera idle to watch the booth. Manual look, steering, look-back, cockpit view and tuning away take priority. Fly on freely or reset to the pad for a new heading. The booth is scenery. The review film’s inspection camera and flight shortcuts are absent.

## Implementation

- `main.js` and `index.html` handle the handoff, radio invitation, bearing and camera.
- `relay.js` and `booth.js` build the transmitter and animated studio with Three.js r160. `pass.js` supplies chase camera offsets.
- `radio.js` applies range only to the existing 99.3 generator. The other four stations retain the original dial response.

## Verification

JavaScriptCore simulation with Three.js maths and geometry, stubbed rendering, DOM and audio devices. A pad launch and fly-by matched the original flight state at all 6,857 samples at 72 Hz. Closest approach was 212 m at 184 km/h. Reception rose from 16% to 100% and fell on departure. A separate flight ignored the invitation and continued on 90.1. Check the browser render, live audio, physical controller and GPU performance separately.
