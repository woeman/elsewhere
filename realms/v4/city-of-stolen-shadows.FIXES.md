# City of Stolen Shadows: fixes in v4

Source: `City_of_Stolen_Shadows_v3.html` from Will's Drive (copy in `realms/v3/`).

## Faults found in v3
- No general collision. The fairy only stopped for the tower columns, so she flew straight through walls, roofs, bridges and statues. In a test of 385 shots at solid surfaces, all 385 went through.
- The camera only stayed above the ground, so it ended up inside walls. That happened about one time in five while flying.
- The moving shadow spans could not be landed on or blocked anything.
- Four see-through materials (glass, glows) wrote to the depth buffer, so things behind them vanished or flickered.

## What v4 changes
- Shared solid collision (`realms/realm-fix.js`, inlined): every solid mesh, including instanced ones, is checked as real triangles. She slides along walls instead of passing through.
- The moving shadow spans are solid and she can perch on them.
- The camera is pulled in front of anything between it and the fairy, and swings round if the gap is too tight.
- She can perch on any surface she lands on, not just the old perch list.
- If she spawns inside something, she is lifted out.
- See-through materials no longer write depth. Open, one-sided shapes draw both sides.

## Test results (headless browser)
- Fly-through test: 385 of 385 shots went through in v3, 0 in v4.
- Camera test: 120 of 400 camera spots were blocked in v3, 0 in v4.
- Collision setup: about 396,000 triangles, built in about 0.3 s.
