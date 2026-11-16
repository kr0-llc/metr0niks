# Critic: ASSET-051 Breaker centreline fix (r3)

Verdict: SHIP (pass the centreline mark), with minor notes.

Measured (breaker-assembled.glb, trimesh):
- Pelvis: mirror deviation 0.005 about x=0, centred at x=0.000. Pass.
- Thigh L vs R mirror deviation 0.0037; shin L vs R 0.0037 (was splayed 41 deg). Pass.
- Feet: principal axis of each shin's lower 20% is 0.65 deg off the forward (z) axis, mirrored. Feet point straight ahead. Pass.
- Left/right legs sit at x +/-0.12..0.41 and -0.12..-0.41, bounds symmetric within 0.003. No roll or pitch difference between legs.
- Torso: bbox x -0.557..0.557 (symmetric), centroid +0.0535 from asymmetric content (pauldron/vent detail), not yaw: best-yaw search barely moves the error (0.0505 to 0.0475), so no remaining yaw skew. Pass.

Sheet comparison: front view now has torso, pelvis, both legs and both boots on one vertical axis (previous sheet showed bowed knees and outward boots). Back view legs are parallel. Side view stacks torso over pelvis over legs.

Remaining issues, ranked:
1. Minor: in front 3/4 the minigun barrel passes in front of the pelvis/thigh and in side view the arm sits in front of the torso. Canon turnaround has the same minigun-forward hang, so it is on-model, but it is the one place a limb overlaps the body for rigging (posture rule: borderline, not a fail).
2. Minor: legs are now closer and straighter than canon (canon stance is wider, knee guards bulge). Taste, not a fail.
3. Minor: arms differ in length/pose by design (drill vs minigun); shoulders level. Not askew.
