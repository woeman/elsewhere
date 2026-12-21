# Cloudreach wing anatomy

The web preview builds both wings inside `createFlightWings`. The same curves drive the fingers and
membranes. `animateDragon` reads the flight state and the vapour trails track the outer fingers.
The near-water pose changes only the mesh. The launch, controls, flight physics, camera, rider and spray
are unchanged. The optional guided route remains a separate local experiment.

## Verification

- Compared the unguided page with its predecessor for 295 simulated steps at 30 Hz. Flight state and
  chase camera matched throughout. Checked both bank directions, tuck, pause and reset with scripted
  keyboard and virtual gamepad input.
- During 110 sea-skimming steps, spray behaviour matched. The lowest wing vertex cleared the flat
  sea plane by 0.56 m in this dive. This sample does not guarantee clearance in every bank.
- Inspected the model in an offscreen Three.js capture. The near-water correction was checked
  numerically. A browser performance check and physical controller playtest are still outstanding.
