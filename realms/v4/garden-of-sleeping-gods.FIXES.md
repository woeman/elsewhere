# The Garden of Sleeping Gods: fixes in v4

Source: `The_Garden_of_Sleeping_Gods_v3.html` from Will's Drive (copy in `realms/v3/`).

## Faults found in v3
- No general collision: the fairy passed through the sleeping gods, standing stones, trees and giant mushrooms. All 382 test shots went through.
- The gods breathe and move, and nothing tracked them, so she could not land on them.
- The camera went inside trunks, stones and gods (109 of 400 spots blocked).
- Two see-through materials wrote to depth and two open shapes showed from one side only.

## What v4 changes
- Shared solid collision for every solid object, including the big field of instanced mushrooms.
- The five sleeping gods are solid as they breathe, and she can perch on one and ride its breathing.
- Swaying grass and other wind-moved plants stay soft, so she brushes through them instead of snagging.
- The camera stays out of trunks, stones and gods.
- The old ground and perch logic is kept for the terrain itself.
- See-through materials and open shapes fixed.

## Test results (headless browser)
- Fly-through test: 372 of 372 went through in v3, 0 in v4.
- Camera test: 113 of 400 blocked in v3, 0 in v4.
- About 509,000 triangles checked; each collision check takes well under 0.1 ms.
