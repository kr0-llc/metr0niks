# Review: Hardlight playthrough fixes (215718f, dad5d58, 271f507)

Read cold. Sim/ and Core/ untouched (checked with a diff stat): no determinism risk. No Unity run.

## Findings, most severe first

1. **Mech skin ask only half met (fun/ask risk).** `art/hardlight/playtest/2026-11-07-look/mech-after-back.jpg`: the body reads as flat lavender-grey with big cyan vents, not "graphite with neon". Graphite BodyDark 383346 / BodyLight 8c86a2 gets washed by the scene light. Pink tags are almost invisible from the chase view. Hand back to the juicer or tech-artist: push BodyLight down (about 5a566e), raise tag glow, or add a rim or emission line. Show kr0 a front and a back capture before calling it done.
2. **Same bug class as the death-burst ask, not fixed: `HlFeel.Where` default.** `default: return Feet(raid)` is Mechs[0]. `MechDead` (Sim/Raid.cs:328, emits q.X/Y/Z) therefore plays its burst, flash and sound on P1 when P2..P4 die. Add `case HlEv.MechDead: return new Vector3(e.X, e.Y, e.Z)` and a test. `Hud.Hurt` for MechHit is per-local-player and probably fine.
3. **Sniper head does not match canon.** `sniper-after-front.jpg` against `turnaround-v1.jpg`: canon has a gunmetal hammer head with three big glowing red eyes plus one on the side lobes, and a red crest over it. In the build the face is dark with no visible glow, and the crest is a floating red box (it looks like a hat). The rifle shows as one barrel, canon is twin barrels. Body, pauldrons with hazard trim, thighs and knee caps are close. Make the eyes bigger and brighter, seat the crest on the head, offset the second barrel more.
4. **Meshes leak per fall.** `Emit` builds `new Mesh` and the Kill/Destroy paths destroy only GameObjects. Each `OnChunkFall` now builds a new set of meshes in `BuildItems`, and per-chunk decal meshes are created at build. They are never destroyed on land, break or district rebuild (`ClearGround`, `Kill`). Destroy the MeshFilter's sharedMesh before killing, in `Kill` or a helper. Small per chunk, but it grows over a long raid.
5. **`TripoRig.Rebuild` leaks `ventMat`.** `BuildVents` makes a new `PInk.Glow` material each rebuild and the old one is not destroyed. `OnDestroy` of the rig should destroy `ventMat` and the `skinned` materials too (the latter pre-existing: `MakeMaterial` per rig is never destroyed). Minor.
6. **Crate chunk may miss thin decks.** `Chunk(d, x+DX, y-1, z+DZ)` looks one layer below the floor cell. If a deck is one voxel thick, the cell is air and the helper's 4-cell downward probe may hit the wall chunk or 0, so the crate would stay in the air when the deck falls. Check against the lowest floor cell (the test only covers what it builds). Also fine to probe `y` first, then `y-1`.
7. **`OnChunkGone` for a falling chunk calls `OnChunkLanded`.** If the sim ever emits `ChunkBroken` after `ChunkFall`, the dressing vanishes at once, mid-air. That is probably what you want. Confirm the sim sequence and add one test line for it. `RubbleCount` never decreases when piles are killed on landing (cap 64 reached sooner). Harmless.
8. **`Follow` and `Take` cost.** `Follow` only iterates `falling` (small), no per-frame allocation. `Take` scans piles, crates, lights and props per chunk fall, fine at current counts. No perf trap in `SniperView.LateUpdate` seen (no `new` objects per frame; vectors only).
9. **Scope and docs.** `PlaceBridge` argument change (`x - dx`) and `At()` re-anchoring change which chunk owns a lot of existing wall dressing. The `hardlight-tdd.md` / `hardlight.md` lines were updated, so docs are fine. Tests were added for the dressing and the skin. A test that a sniper spawned in co-op or an F1 flip keeps skin materials is missing (`Rebuild` clears `skinned` and re-skins, correct on reading).

## Asks, one line each

- Floor garbage rides the falling floor: met (decals, piles, crates, props, lights, signs move under one root, destroyed on land). Fix 4 is the loose end.
- Death burst where the monster died: met for enemies (event carries X, CentreY, Z). Not met for mech death (finding 2).
- Cooler cyberpunk mech skin: partly, see 1. Per-pilot neon index is correct (`m.Idx`, modulo 4, negative safe).
- Sniper against canon: improved, three gaps (finding 3).
