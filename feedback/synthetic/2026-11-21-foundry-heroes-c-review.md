# Review: Foundry industrial scale, slice C (blast furnace works), round 1

Reviewer, 2026-11-21. Branch `claude/foundry-heroes-c`, tip 0480f9ce, base 8acd37bb (slice B, protocol 33). Diff `8acd37bb..HEAD`: `FoundryHeroes.Furnace.cs` (new), one-line touches in `FoundryHeroes.cs`, `FoundryHeroes.Plant.cs`, `DistrictView.Heroes.cs` (comment), `HardlightFoundryHeroTests.cs` (+6 tests, 5 extended), `HardlightOutskirtsTests.cs` (one line), BOARD implementer note, TDD s9 and s11 rows. Plan: BOARD "Foundry industrial scale slices B-D plan" item 4; `design/city-planning.md` s13 O2, K21, K25.

`npm test`: pass (exit 0). No Unity run (per brief): the 6 new EditMode tests, the slice B pin and the budget numbers are the implementer's batch results, not re-run here; the verifier must run them.

**Verdict: no code must-fix. 2 must-fix docs, 1 tech-artist look check, 5 should-fix.**

## Checked and fine

- **View only.** No file under `Sim/`, `Gen/`, `Net/` or `Core/`; no protocol bump (33); no pin moved. Fixed tunables, no Rng, no clock or Unity state read at build; mesh data is never hashed by the sim (TDD-D52). `Mathf` floats and the band loop's `y += 15` accumulation are view-only and deterministic per platform anyway. No determinism risk.
- **Draws and materials.** Appended to slice A's `HeroMesh` (same renderer, same two submeshes, F and glow materials); the slag glow is `KitMeshes.AmberGlow` on the existing glow submesh. No new material, texture, caster or collider. Budget 3,922 of 5,000 (1,832 / 1,454 / 636 against caps 2,700 / 1,500 / 800); part caps asserted to sum to 5,000; A-C 17,444 of 26,900, 27,947 vertices under 60,000.
- **Slices A and B unchanged.** `SliceAPin` test untouched (0xf47989e6fd8d4c50); new `SliceB_MeshData_IsByteIdentical_To8acd37bb` (0x842d8bc4e85ae840) hashes every vertex to the fence's last plus the set and glow triangles under it, and asserts B follows A. Slice C is appended after `Fence`, so the enum order keeps A and B's indices.
- **Plan sizes.** Hearth 24, bosh 28 at 24, shaft 14 at 47, deck 70, stoves 14 x 50, flues 3.5 m, chimney 10 to 6.4 x 84 with Ochre bands every 15 m, downcomer from 62 into the chimney at 30, bustle ring 22, tap holes west and north only: all asserted in `TheFurnaceWorks_HaveThePlannedSizes` and `TheTapHoles_GlowOnly...` (normals and every eye, incl. the 14 street eyes). Head frame 22 not 20: recorded, asserted in range 20-22 with a reason.
- **K25.** Every vertex of each part projected through the live lens at pitch 12 and 5 from all three points, plus an on-screen floor (`worst > -1`). Good.
- **Sight exceptions** asserted blocked, so they go stale loudly. Each part is still seen from 2 of its 3 points (the "not named and not seen" branch fails otherwise) and from 3 or more of 17.
- **Outskirts keep-out** test walks every sight line from each point to each target and fails if a point past `Ring1In` is uncovered: it tests the corridor itself, not just its size.

## Must fix (docs)

1. **`design/city-planning.md` s13 O2 is stale** (architect). It still says furnace (-76, 400), stoves at x -128, z 380/400/420, chimney (-80, 460), "all in the play frame from the north street's west end". As built: furnace (-230, 400), stoves x -248, z 440/460/480 (north of it), chimney (-290, 355), skip bridge east to x -168, K25 points (130, 260), (140, 305), (144, 340), and the non-solid sight corridor x -262 to -60, z 300-460. Fold these in as slice B's fix pass did for O1.
2. **BOARD plan item 4 is stale** (architect, same pass): it still names (-76, 400), stoves west of the furnace, the main at x -112, the skip bridge south to z 340, and the point (110, 372). Mark it "as built: see implementer note" or rewrite the numbers so slice D does not plan against the old site.

## Tech-artist look check (map edge, fix round W)

3. **Likely visible gap.** `FurnaceSightCorridors()` x -262 to -60, z 300-460, grown by 20 m, removes **all** ring 1 cards (60-180 m past the edge) and ring 2's inner cards (to x -282) over z 280-480: a bare clearing about 220 m deep and 200 m wide of skirt ground in front of the works. The skirt (to 900 m) means no void and no slab edge, but fix round W's rule is that the edge must not show the flat plane; from the high orbit this is a flat street-coloured rectangle beside a full card wall, and from the 6 m eye a strip of plain ground under the works. Ring 2 behind the works (x -282 to -400) still gives a skyline, so the skyline itself is fine. Suggested fix (tech-artist's call): instead of a clearing, **cap** card height inside the corridor, like `NorthCap` does for the north (the sight lines are about 29 m (stove tops), 41 m (head frame) and 41 m (chimney mouth) high at x -60, rising outward), so low sheds/cards about 15-20 m tall stay and the furnace reads standing in a yard, not on an empty plane. Needs an orbit capture and one from (140, 305).

## Should fix

4. **Outskirts test weakened** (`HardlightOutskirtsTests.cs` ~line 160): every footprint may now be north *or* west, so a slice A/B footprint drifting west would pass. Assert per slice: A, B and cable corridors north; `FurnaceFootprints` and `FurnaceSightCorridors` west. The message on the line above ("slice A three, slice B the plant") is stale too.
5. **Fun risk: the west road sees little.** The plan's main viewpoint (130, 260) sees only the stoves at the 6 m eye; the furnace and chimney are named exceptions there, the stoves are blocked from the smelter yard. The works read mainly from the north street's west end. Verifier: capture all three points (plan item 8 plus the smelter yard) and hand to game-feel; if the head frame never reads in play, raise it with kr0 alongside slice B's open point (a).
6. **Downcomer span.** The 3.2 m downcomer runs about 75 m from the throat to the chimney with one support tower at t 0.7, so about 50 m hangs unsupported from the head frame. Tech-artist to check it against ASSET-090 r2 in the capture; a second tower at t 0.35 is cheap (about 40 triangles).
7. **Stale comment** in `FoundryHeroes.Furnace.cs` line 54: "its U's apex (centreline) over the street": there is no street at x -237. Say "over the gap to the main".
8. **Proposals line** (plan item 4): `design/proposals.md` already has "Smelter skin"; the implementer note lists it as owed. Confirm it is the one meant and drop it from the owed list.

## Not checked (no Unity)

EditMode run of the 6 new tests and the two pins, the 3,922 count, any capture. The verifier owns these. Round 1 of 3.

## Round 2 (reviewer, 2026-11-21; diff f67ca63f..09ffcb36, art binaries skipped)

`npm test`: pass (exit 0). No Unity run; the EditMode counts, pins and budget numbers are the implementer's batch results (BOARD fix pass note); the verifier re-runs them.

**Verdict: pass with 1 must-fix (docs). No code must-fix.**

### Round 1 items
1. s13 O2 (city-planning): rewritten to the as-built site. Closed, but see must-fix A.
2. BOARD plan item 4: marked "As built", points at the fix pass note. Closed.
3. Corridor clearing: now a height cap (CorridorCap 18 in `FurnaceSightCorridors`, WorksHaloCap 24 in `FurnaceHalo`), no card moves; test asserts the caps, that low cards stand in the corridor, that the halo-off layout is identical in position, and that every K25 sight line clears the 18 m cap. Closed (look still needs the verifier's orbit and (130, 260) captures, listed in the README).
4. Per-slice outskirts asserts: A, B, cables north; C footprints and corridor west. Closed.
5. Fun risk, west road: (130, 400) added as a K25 point; open point (a) on BOARD for kr0. Carried, not a blocker.
6. Downcomer: two supports (t 0.4, 0.72), span <= 30 m asserted, supports clear the frame columns. Closed.
7. Stale comment: fixed ("over the gap to the main"). Closed.
8. Proposals: "Smelter skin" confirmed as the owed line. Closed.

### Checked and fine
- **View only.** No file under `Sim/`, `Gen/`, `Net/`, `Core/`; protocol 33; no hashed state. Fixed constants, no Rng, clock or Unity state at build. No determinism risk.
- **Pins.** `SliceAPin` 0xf47989e6fd8d4c50 and `SliceABPin` 0x842d8bc4e85ae840 untouched; `GasPlant` appended after the slice C parts.
- **Budget.** Slice C cap 5,000 -> 7,000; part caps 2,500 + 1,800 + 700 + 2,000 asserted to sum to it; built 6,228; A-D cap 26,900 -> 28,900 (slice D's 6,000 unchanged). TDD s11 row updated. Draws +0, materials +0.
- **Sky dip is Foundry-only.** `SkyDip(want, heroes)` where `want` already requires `HlFogRules.IsFoundry`; zero off the Foundry, with the heroes off, with `WorksHaloOn` off, and on `OnDestroy`. Shader multiplies by `step(0.0001, y)`, so a zero vector is a no-op. Test covers all three zero cases and the four K25 bearings inside the full-dip core.
- **Fog.** `HlStreetFog` is drawn only when `FogShown(..., foundry)`, so the Undercity cannot see the warm-past-edge change; inside the grid `eu` is 0, so the in-play fog is identical. C# twin `WarmPastEdge` is linear in the same `eu` as the shader; source-string test pins the shader line. Fine.
- **Rain reach.** `GroundAhead` feeds only the rain box placement in `HlWeather` (view). At the rest pitch (12) the chase camera's 55 m is under the 60 m cap and the test pins it. No gameplay read.
- **Yaw-sweep K25 for the gas plant** is the stricter form (every vertex, every yaw within +-30 degrees of its bearing that puts it in the panel's columns, 16:9 and 16:10) and is asserted. Sound; the K25 text in s13 states it.

### Must fix (docs)
A. **s13 O2 numbers disagree with the code** (`design/city-planning.md`): it says corridor cards "stop at 20 m" and halo cards "at 36 m"; code and BOARD say `CorridorCap = 18`, `WorksHaloCap = 24`. Correct O2 to 18 and 24 (implementer, one line).

### Should fix
B. **Rain "unchanged" holds only near rest pitch.** Between about 8.6 and 11.5 degrees of pitch (the start pitch 5 easing to 12), the old ground point was 55-76 m out; it is now capped at 60, so the rain box sits a little nearer during that ease. View only and harmless; make the BOARD/TDD wording "unchanged at rest pitch" or add one assert at pitch 9.
C. **Yaw-sweep window is assumed, not checked.** `WorstUnderPanel` sweeps +-30 degrees; it covers the panel columns only if `PanelHalfX` maps to under about 30 degrees of yaw from the shoulder camera. Add an assert that the sweep's end yaws put the point outside the columns, so a wider panel later cannot pass silently.
D. **Heroes at the panel's edge columns** (logged, not asserted): chimney 7 px and furnace 4 px into the panel from (130, 400) when the camera is not turned toward them. Within K25 as written; keep it in BOARD open point (a) for kr0 so it is decided, not forgotten.

Round 2 of 3.
