# The Ocean Above Heaven: fixes in v4

Source: `the_ocean_above_heaven_v3.html` from Will's Drive (copy in `realms/v3/`).

## Faults found in v3
- No general collision: the fairy passed through rocks, ruins, the observatory and the sky creatures. All 389 test shots went through.
- She floated about a metre above the ground because her floor came from a rough safety envelope, not the real terrain.
- The camera went inside rocks and creatures (23 of 400 spots blocked even 3 m back).
- Four see-through materials wrote to depth and six open shapes showed from one side only.

## What v4 changes
- Shared solid collision for every solid object. The wind-sway shader is shared with the rocks, so only things that actually sway are left soft.
- The whales, mantas, jellies and the observatory's turning rings and telescope are solid while they move.
- Her floor is now the real ground height (or the puddles), so she skims the ground.
- The camera stays out of rocks, creatures and the ground.
- See-through materials and open shapes fixed.

## Test results (headless browser)
- Fly-through test: 394 of 394 went through in v3, 0 in v4.
- Moving creatures only: 384 of 384 in v3, 0 in v4.
- Camera test: 70 of 400 blocked in v3, 0 in v4.
