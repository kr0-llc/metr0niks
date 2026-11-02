# Review: Unity prototype, Grime Micro look (uncommitted, read only)

**Verdict: no blockers found by reading, but nothing has run. The sim is untouched and the hash is the same function in C# and HLSL (goldens re-derived independently). Six medium items (rebuild cost, transposed windows, test gaps, mech triangle budget, a Clear() that frees live meshes, rig colour space) and nine low items are to be fixed or checked before the first play.**

Counts: high 0, medium 6, low 9.

Reviewed against the plan block "Unity prototype: Grime Micro look" on BOARD.md and `tests/reference-sim` is not involved (no ported rule; `Sim/` is untouched).

## Checked and fine

- `git diff HEAD -- unity/Assets/Metr0niks/Sim unity/Assets/Metr0niks/Tests/SimTests.cs` is empty. `Metr0niks.Sim` has no reference to `Micro` or `Runtime`, so nothing here can reach the sim. Nothing in the new code touches the sim RNG: `MicroGrid.Debris`, `Fx.CollapseLand` and `MicroDebris` use only the stateless hash and `Time.time`. Debris uses `Time.time` in view code only.
- `MicroGrid.Hash` (MicroGrid.cs:16) and `MHash` (Voxel.shader:72) match: same three primes, same `^`, same `>>13`, `*0x5bd1e995`, `>>15`. C# `unchecked` int multiply then `(uint)` is HLSL int multiply then `asuint`; `>>` is on uint in both (logical). I recomputed the five golden values in MicroTests.cs:36-40 outside Unity (BigInt, 32-bit wrap) and all five are right.
- Tag index mapping: shader `Hash(cell.x*7+3, -cell.z*5-4, cell.y*11+9)` with `cell = (x, sim z, -sim y - 1)` equals `HasTag` `Hash(cx*7+3, cy*5+1, cz*11+9)` (since -(-cy-1)*5-4 = 5cy+1). `FaceU/FaceV` in WorldView.cs match the `u,v` in `Face()` for all six faces; `SimStep` matches `SimN`.
- `ChipAt` (MicroGrid.cs:75): the landing root `(-bq + sqrt(disc)) / 2a` is the later root, correct; `Local` is inside [0,1]^3, and `Spawn` origin `(cx, cz, -cy-1)` matches `AddCell`.
- Looks 1 to 4: with `_Micro = 0`, `_Baked = 0`: `ao = 1`, so `_Ambient*1 + L.color*lit*lerp(1,1,.6)` is the old expression; `vglow = 1 - color.a` is the old glow; the edge, flash and fog code is unchanged. Models set `_Micro 0` on every part material. Unchanged path confirmed against `git show HEAD:...Voxel.shader`.
- SRP batcher: all eight new properties are in both `Properties` and the one `UnityPerMaterial` CBUFFER shared by all passes; `_CutCenter/_CutRadius` stay outside as before. Varyings 0 to 6, one extra attribute (`uv1`), fine. No divide by zero: `smoothstep` edges are constants or `max(fp,.05)`; `_MicroGrime` default 1.4 (a look that sets it to 0 would give NaN, see low items).
- Asmdefs: `Micro` has no references; `Runtime -> Micro`, `ArtBoards.Runtime -> Micro, Runtime, Sim`; no cycle. `PartShapes.cs.meta` guid `8556305b...` is identical to HEAD. No other asmdef or script outside `ArtBoards` and `Metr0niks` uses the moved types.
- Prototype.unity: only `LookIndex: 4`, `Style: 3`. `Looks.All[4]` is Grime Micro and `ModelStyle.Micro = 3` (Blocky 0, Rounded 1, Voxel 2). Consistent.
- Chip debris ring: cap 600 is enforced (head wraps, `count` stops at Cap), expiry trims from the oldest, draw count 600 is below the 1023 instance limit.

## Items, newest problem first

### Medium

1. **WorldView.cs:174-186 (chunk rebuild cost).** For each exposed face the mask makes 4 extra `solid()` delegate calls (each a `world.Get`). The loop already evaluates the 6 neighbours of the cell for the face test, and the four in-plane neighbours of any face are among those six. Evaluate the six booleans once per cell and derive the mask from them. As written, rebuild is likely well over the plan's "no more than 10 percent over today". Do this before measuring `RebuildMs`.
2. **Voxel.shader:126 and MicroGrid.cs:33 (windows turn 90 degrees on two of four sides).** `fm = uv * _Micro` with `MPane(fm)` assumes v is vertical. `Face()` gives u = up, v = horizontal on +x (Vector3.right) and on back, but v = up on -x and on front. So +x and back walls get panes 7 tall by 6 wide in a transposed 2x2, the other two get 6 tall by 7 wide, and "two floors of 10" is only true on two sides. Fix: in the shader pick `m = vertical-axis-is-u ? fm.yx : fm` (the face index is not in the shader, but `abs(nOS).x > .5` and `nOS.x > 0` or `nOS.z < 0` identify them), or pass the orientation in `aux`. Add a test for it (C# side: a helper that takes the face and returns the pane).
3. **MicroTests.cs, test gaps.**
   - MicroTests.cs:161 `EnemyRigsKeepTheirTuneHeightOrder`: the plan says each enemy keeps its `Tune.cs` height ratio within one voxel. The test does not compare to `Tune` at all; `Assert.That(t.ScuttlerHeight, Is.LessThan(t.SniperHeight))` only tests `Tune` against itself. Compare `Height(rig) / Height(mech)` to `Tune.XHeight / Tune.MechHeight` within one voxel (0.05 sim m), or delete the claim.
   - MicroTests.cs:148 name says "within one voxel", tolerance is `Voxel * 2.01`. Rename or tighten.
   - Nothing proves the shader's `MHash` or `MPane` equals the C#. The first-run check in the list below is the only coverage; add a one-off Editor test that renders a 4 x 4 `RenderTexture` with a tiny debug shader (or compute) that writes `MHash` for known coordinates and compares it with the five goldens. Without it, the plan line "MicroTests pins its values" pins only the C# half.
   - MicroTests.cs:175 `BuildingEveryMicroMeshAndUsingTheGridLeavesTheSimStateHashAlone` cannot fail: `Sim` cannot reference `Micro`, and the two `Match` objects get the same inputs. It is harmless but it proves the asmdef direction, not behaviour; say so in the name or add `Assert.IsFalse` on `Metr0niks.Sim.asmdef` references.
   - `DebrisNeverHoldsMoreThan600LivePieces` tests only the cap. Add expiry (spawn at t=0, draw at `Life + .1`, `Live == 0`) and `Draw` on a null-safe path.
   - Static state: `Models.Mat` is assigned once and never restored; `MicroParts.cache` persists across tests (so the cold-bake budget is not tested, and a test that calls `MicroParts.Clear()` would free meshes other tests hold). Use `[SetUp]/[TearDown]`.
4. **Models.cs `BakeReport` (MicroParts.Clear() inside the loop).** `Clear()` calls `DestroyImmediate` on every cached mesh. If `BakeReport()` runs during Play, every live Micro rig loses its meshes (the mech and enemies vanish). Build the report in an isolated cache or call it only in Edit mode and say so in the comment; do not call it from the in-game hook.
5. **Models.cs:100-104, MicroParts.cs:100 (rig colour space).** The project is linear (`m_ActiveColorSpace: 1`). Blocky parts get their colour through a material `_Tint` (converted to linear); Micro parts get it through `Color32` vertex colours (read raw, as the world does). So the Tim-o canon palette will look lighter and washed (0xEE9F78 as linear is about 0.93, 0.62, 0.47 before the sRGB encode). Compare to `art/characters/tim-o/canon/hero-v1.webp` first. If it is too pale, convert palette constants with `Color.linear` when baking, or set `_Tint` to a gamma-to-linear factor on `BakedMat`.
6. **Models.cs `Mech/Loader` (rig triangle budget).** Per-voxel noise (4 levels) plus corner AO stops greedy merging, so almost every exposed voxel face is its own quad. A mech with the new round chest, reactor pack and about 28 parts is likely 8 to 12k triangles, over the plan's 6k per rig; 4 mechs and 30 enemies would exceed 150k total and the shadow pass doubles it. Run `MeshReport` before anything else; if over, drop AO on the small parts, quantise noise to 2 levels, or let the shader do the noise for rigs the way it does for the world.

### Low

7. **MicroGrid.cs:49-67 (GC).** `Debris(cx,cy,cz)` allocates a `Chip[24]` (about 700 bytes) per call. `CollapseLand` makes nine calls and a big collapse emits hundreds of `Ev.Debris` in one frame, so expect tens of KB per frame at the worst moment, against the "no per-frame GC" aim. Change to `Chip Debris(cx,cy,cz,k)` (compute one piece) or fill a caller-owned buffer; keep an array overload for the test.
8. **MicroDebris.cs:11, 61 (1023 batches).** The plan says batches of 1023; the code has one draw and a Cap of 600, so it is correct today but `DrawMeshInstanced` throws if Cap is ever raised above 1023. Add a `const` assert or loop in slices. Also: time is `Time.time`, so pieces expire during the P pause; debris from interior cells flies through neighbouring walls; and pieces only land on y = 0, so debris from a roof falls through the building. Cosmetic, note for the first play.
9. **Models.cs:97-104 plus EntityViews.cs:180 (CPU).** The Micro mech has about 28 renderers against 12, and `Flash` calls `SetPropertyBlock` on every renderer every frame (this also bypasses the SRP batcher). Skip the call when the value did not change.
10. **GameRunner.cs `BeginMeasure`.** Reflection on the private `Match.BeginWave` and a 4000-step loop is fragile (null on rename) and is runtime code that drives the sim for a measurement. Fine for the eval, but guard `GetMethod` for null, wrap in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, or move to an editor-only helper.
11. **Looks.cs:24 (plan says `Scale.cs`).** `Scale.VisualMetresPerSim` lives in `Looks.cs` and has no user. Either use it (the Hud line is out of scope per the plan) or drop it and add it with its first reader.
12. **Hash copies.** `MicroGrid.Hash`, `StyleFx.Hash` (BoardStyle.cs:187), and `MHash` are the same function. `ArtBoards` now references `Micro`, so `StyleFx.Hash` can call `MicroGrid.Hash`; the parity test then needs no care for drift. The header comment in `PartShapes.cs` ("Nothing here touches the game") is now false.
13. **Shaders in builds.** `Shader.Find("Metr0niks/MicroDebris")` (MicroDebris.cs:24) is not referenced by any asset, so a player build strips it and `new Material(null)` throws. The same holds for `Voxel`, but add MicroDebris to the same fix (a shader variant collection or Always Included). The Editor is fine.
14. **Voxel.shader:153 and 150.** Signed `%` on ints (`(t.x + 2*t.y) % 7`, `t.x % 5`) compiles with a warning; the values are non-negative where it matters. Use `uint` casts to silence it. `MicroGrime = 0` in any look would give NaN at line 147; clamp with `max(_MicroGrime, 0.001)`.
15. **Fx.cs:84-86 and GameRunner.cs:85-86.** `CellBreak` also takes the point-events (bunker `b.X,b.Y`, pod landing) and snaps them to a cell; fine but the hash is then the neighbour cell's. Leaving Look 5 forces Blocky and discards a Tab choice; Tab under looks 1 to 4 can choose Micro with the world lattice off. Both intended by the plan, noted so the verifier does not log them as bugs.

## What will probably look wrong on first run

- **Shimmer.** `PC_RPAsset` has MSAA off (`m_MSAA: 1`); the lattice lines are 1 px lines on a 3.6 px pitch and the camera follows the mech smoothly, so lines will crawl and flicker when moving. If bad: drop `_MicroLine` to 0.08 or fade the lines out sooner (`smoothstep(0.25, 0.45, fp)`), or enable MSAA 4.
- **Everything depends on resolution.** The fade assumes 72 px per sim m (1080p, `CameraSize` 7.5). In a small Editor Game view (600 px tall, 40 px/m, `fp` about 0.5) the noise and lines are mostly faded out and the look reads flat. Capture at 1920 x 1080 only.
- **Wet street.** The glint uses the orthographic view vector `UNITY_MATRIX_V[2].xyz` and a sun at 34 deg elevation, 150 deg azimuth. Whether the glint lands on the street depends on the camera yaw (315); if the street looks matte or blown out, flip the sign of the vector first, then the exponent range 18 to 90.
- **Low sodium sun with ShadowStrength 0.8.** Long shadows from 10-storey blocks; the shadow map cascade resolution against 3 px detail may show shadow acne on walls. Check at the far end of the map.
- **Window rows** (item 2), and the 5 percent noise in `Salmon` areas will look dirty on the mech if AO + noise + grime stack at the feet (grime is 38 percent at the ground, rig feet are inside the first 1.4 m).
- **Mech parts overlap.** The reactor pack at z = -0.42 sits 0.1 behind the `back` slab; the round chest is 0.6 deep; the mortar tube was re-sized by hand (0.14 x 0.2 x 0.14 against Blocky's effective 0.156 x 0.144 x 0.18). Look at the side and back view for gaps or floating cylinders.
- **Falling clusters** keep the lattice fixed to the object (so it moves with the piece) and grime is the original height; expected, but they will sink into the street with the sheen in the wrong place.

## To verify in the Editor (in this order)

1. `unity command test run --mode EditMode`: the 22 sim + 23 ArtBoards + new MicroTests (13 plus 6 cases) all green; in particular `EachMicroRigKeepsItsBlockyHeightWithinOneVoxel("mech")` (the mech top is near 33 voxels once the rotated mortar-tube bounds are counted) and `TheMicroMechIs32VoxelsTall`.
2. Shader compiles with no warnings that matter (Console after import); `MicroDebris.shader` too.
3. Hash parity on the GPU: render a known 4 x 4 case and compare with the goldens (item 3).
4. Open `Prototype.unity`: look 5 loads, the mech is Micro, no pink/missing meshes, `uv1` counts equal vertex counts (no Mesh error spam when a wall breaks).
5. `Models.BakeReport()` in Edit mode (not Play, item 4) and `GameRunner.MeshReport()` in Play on wave 5, seed 5: triangles per rig (budget 6k), total (150k), bake ms (50 per rig).
6. `BeginMeasure(5, 5, 600)` with look 1 and then look 5 at 1920 x 1080: fps within 15 percent, `rebuild_ms_median` within 10 percent (after item 1), `debris_peak <= 600`.
7. Play at look 1, 2, 3, 4, then 5, then back to 1: looks 1 to 4 must be pixel-identical to a capture from HEAD (take one before the commit). Tab through the four mech styles under look 5 and look 1.
8. Break a wall and a building: debris appears at the cell, 24 cubes per cell, none after 1.8 s, no GC spikes in the Profiler on a collapse.
9. Check the screenshots against board B (`art/voxel-boards/`): windows, tags, chipped corners, wet reflections, mech palette.

Do not merge or push until 1, 7 and 5 pass. I have changed no code.
