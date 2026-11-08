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

## Round 2 (bd2e9e4, 26590fc, c6950a8)

Read cold against `git diff 439d889..HEAD -- unity/`. No Unity run. `Sim/` and `Core/` are untouched (no file under them in the diff stat), so there is no determinism risk. CreakFx reads the chunk `Timer` and the mech, and writes neither. Co-op is lockstep (every machine steps the full sim), so the `Timer` is live on clients too. **Nothing blocks.** The items below are fixes for the next pass, most severe first.

### Round 1 items

- 1 Mech skin: closed, pending kr0's eye. `mech-after-back.jpg` now reads graphite, with a pink rim and tags from the chase view.
- 2 `Where` for mech events: closed. MechDead, Dash, Jet, Overheat and Repaired use the event's X/Y/Z, which the sim emits per mech (Raid.cs 269/285/309/328, RaidPods.cs 114). MechHit and the others use `MechAt(A)`. Both have tests.
- 3 Sniper: mostly closed. The eyes glow and read, there are two barrels, and the pad is gone (kr0's ask). `lens.SetColor` is safe because `EnemyView.M` returns a new material per call. One gap is left (item 5 below).
- 4 Mesh leak: closed (`ownMeshes`, `Kill(GameObject)`, `FreeMeshes` on Build and OnDestroy). Shared Tripo and crate meshes stay out of the set. Tests cover land and rebuild.
- 5 TripoRig materials: closed (`FreeMaterials`; the vent material is its own copy).
- 6 Crate floor chunk: closed (`FloorChunk`).
- 7 Break after fall: closed (comment and test `TheSimNeverBreaksAFallingChunk`). The rubble cap now decrements.

### New findings

1. **Creak chips stop in mid-air under raised pieces (CreakFx.cs 112, 132).** `Bursts.Floor(c.MinY - 1f)` puts the shard collision plane 1 m below the chunk's underside. For a deck or skybridge 8 m up, the chips and the snap's 4 chips settle on an invisible plane in the air. That is the floating-debris complaint kr0 just had fixed. Juicer: use the ground under the edge, as GroundTells does (`raid.FloorAt(x, z, r, c.MinY - 0.5f)`).
2. **`Bursts.Floor` is one global plane, and the creak now moves it many times a second.** With up to 6 pieces sifting chips every 70 to 220 ms, the plane jumps between deck heights, and live shards from other bursts (enemy kills, landings) fall through or snap to the wrong height. The pattern predates this change, but the creak raises the rate by an order of magnitude. Juicer: either keep chips off the collision system (dust only, or a short lifetime with no collide) or set the floor only on the snap beat.
3. **Collapse warning not seen in play (ask risk).** The board notes no Play run and no capture. kr0's ask ("juice for when something is going to collapse the area under it") is met on paper: the on-piece outline, amber to red and pulsing, the rumble building on or under the piece, the cracks, the groan and the snap. Nobody has checked that it reads in the chase view in the 0.9 s a block gives. Verifier: capture a deck creaking under the local mech, with F8 off and on, before the game-feel gate. Game-feel should judge whether 0.26 trauma at onset already masks the outline.
4. **Raid swap can index stale chunk ids (CreakFx.LateUpdate 88, 97).** `Clear()` runs from `HlFeel.Update` on `seenRaid` change. If `StartNetRaid` or a restart (resync and rejoin call it a second time) swaps `runner.Raid` after `HlFeel.Update` in the same frame, `d.Chunks[tracks[i].Id]` reads the new district with old ids, which throws if the new district has fewer chunks. Juicer: CreakFx should keep its own `Raid` reference and `Clear()` when it changes, or bounds-check the id.
5. **Sniper crest still reads as a hat.** In `sniper-after-front.jpg` the crest is a flat red box sitting square on a small dark head. Canon (`turnaround-v1.jpg`) sweeps it back over a gunmetal hammer head that is wider than the crest. Tech-artist: make the face and side lobes wider than the crest, drop the crest's front edge lower, and lengthen the swept tail. Low priority.
6. **CreakFx never frees what it builds.** `lineMat`, the two warn materials (line and fill each) and `quad` have no `OnDestroy`. This is a small fixed leak per HlFeel lifetime (EditMode tests, scene reloads). Juicer: add `OnDestroy` to destroy them, the same pattern as HlDressing.
7. **Per-frame cost, nits.** `List.Sort(Comparison)` in `CreakFeel.Nearest` may allocate a comparer wrapper per frame on Unity's Mono class library. A static `IComparer<(int, float)>` instance avoids it; confirm with the profiler. Otherwise the code is clean: the lists, lines and warnings are pooled, `Show`'s local function captures by struct, and there are no `new` objects per frame. Tracks are uncapped, but each costs O(1) plus 5 cell lookups.
8. **Caps, shake, F8 and co-op are correct.** The rumble is a trauma floor (`Add(Rumble - Trauma)` only when below), the max of all creaks rather than a sum, and below a landing's 0.7. Under F8 the shake is scaled x0.3 by `HlCameraFx`, the outline holds steady, and the bursts are x0.6. The rumble stops while paused or after the raid ends. At most 2 warnings, 6 crack sets, 6 GroundTells shades (boss rings keep room), and the creak sound has a 0.15 s gap. CreakFx uses `runner.LocalIdx`, so each machine warns its own pilot. One small point: a dead local mech still gets the near rumble while spectating. Section 6 of `hardlight-tdd.md` documents the contract.

### Hand-off

Juicer: 1, 2, 4, 6 (and 7 if the profiler shows it). Tech-artist: 5. Verifier: 3. This is review round 2 of 3.
