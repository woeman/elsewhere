# The Funeral Express: fixes in v4

Source: `the_funeral_express_v3.html` from Will's Drive (copy in `realms/v3/`).

## Faults found in v3
- No general collision: the fairy passed through the train, the carriages, the viaduct piers and standing stones. All 372 test shots went through, and all 376 shots at the train.
- The moor is shaped on the graphics card, so the game had no idea where the ground was. She could sink into the hills.
- The camera went inside the train and the hills (110 of 400 spots blocked).
- Six see-through materials wrote to depth and four open shapes showed from one side only.

## What v4 changes
- Shared solid collision for every solid object. The train and the sister train move as solid objects she can ride on.
- The moor's height is now worked out in JavaScript with the exact same maths as the shader, so she skims the real ground and lands on it. The shader's random function was swapped for one that gives the same answer on every device.
- The scrolling sleepers and viaduct piers are solid as they scroll.
- The camera stays out of the train, the stones and the hills.
- She can perch on the moor or a stone, and the label says which.
- See-through materials and open shapes fixed.

## Test results (headless browser)
- Fly-through test: 372 of 372 went through in v3, 0 in v4. Train only: 376 of 376 in v3, 0 in v4.
- Camera test: 110 of 400 blocked in v3, 0 in v4.
- Each collision check takes about 0.09 ms.
