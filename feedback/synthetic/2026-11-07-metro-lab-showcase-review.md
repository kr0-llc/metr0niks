# Metro Lab, Slice 3 "Showcase Street", commits 1 and 2: review round 1

Reviewer, 2026-11-07. Read cold against BOARD.md "Metro Lab: plans" Slice 3 and the implementer note, `design/prototypes/metrolab.md`, `metrolab-tdd.md` sections 6 and 7, `design/city-planning.md` sections 2, 4, 8 and section 9 checks 6 and 8. Diff `git diff -M d6e117b..HEAD` (ee5687b, 9d0f729, 3a5c01f, 519e17f, 237dab9, 406bead) on branch `metrolab`. Captures `art/metro-lab/showcase-*.png` looked at. `npm test` exit 0 (metrolab check: 8 assemblies, 52 scripts). No Unity run; voxel claims below are worked out from `MetroChunks.Filler` (`Lo`, `VLo`, `VHi`).

## What holds

- **Zero edits under `Assets/Hardlight`, `Assets/Core`, `Assets/FrameMech`** in the six commits (`git diff --stat` on all three is empty). The working tree has untracked `Core/Campaign/NetsightRules.cs.meta`, `Core/Tests/NetsightUpgradeTests.cs.meta`, `Hardlight/Tests/HardlightNetsightUpgradeTests.cs.meta` and about 24 modified `feedback/synthetic/qa/runs/*.json`. None are in the slice; the verifier must not `git add -A`.
- **The city is unchanged, and the gate is complete.** Every colour change in `MetroBuildings` is behind `p.Gallery != null`: the HQ ad, the factory chimney, the power plant beacon and `PowerRing`, the data strip and fence, the base spire lights and `SpireAt`. The base and spire ternaries give the same colours as before when `Gallery` is null. `Site.TowerR` and `SpireTop` default to 0 and run after the same `r.Range` calls, so the RNG streams do not move. `Silhouette` and `SpireAt` are clean extractions. The crew tags in `MetroChunks` are gated. `MetroInk.Rgb` grows by one entry, but `MetroDistricts.CityToInk` reads `Ink.Rgb`, so nothing in the city remaps. `Chunk()` reads `p.YMax`, which defaults to `HeightCap` (416); only `MetroShowcase.Build` sets 640, and `PlanHash` still mixes `HeightCap`. There are tests for it (`CityPlan_StillHasTheCityHeight_AndNoGallery`, `CityPlan_KeepsItsOldColours_TheRolesAreTheGalleryOnly`). No 16-digit golden literal was edited outside the new Showcase golden.
- **The manifest matches section 4.** All 26 rows match on slot, side, x range, W x D and height. Row 8's deck slot is centred on z -24, 96 deep. Row 24 sits at z 308 rather than the doc's 304, which is off the grid (listed). The check script parses the table, finds 26 rows, and checks the spec ids, the canon files on disk and the status words.
- **Key handling.** `HasSeed` is false, so the host leaves `[`, `]` and R alone and the level reads its own keys. J, L and V collide with no host or runner key (P, M, 1 to 5, F2, Tab, K). The walk allocates nothing per frame: the delegate is made once in `SetWalking`, and `Step` returns a value tuple.
- **The plan's test list** is covered for commits 1 and 2: slots per layer, rows in their slots, the street band, lanes, headroom, the walk, the stops, eye and hero shots, line ends, the portal, the run-out, the ring, the spire, the Crown, plinths, colour roles and the golden. The kit, cut and `words` tests belong to commits 3 and 4.

## Findings, newest problem first

### 1. MUST-FIX: four 1 m elements still vanish at 2 m voxels, the hospital's cyan ring among them, and the TDD says none do (519e17f, 237dab9)

Commit 519e17f says "no 1 m boxes that vanish", and the TDD row "Voxel size" and the BOARD note say "Every Showcase box is 2 m thick". At vm 2, a vertical voxel's centre is at an odd metre, so a box or disc spanning [even, even+1) fills no voxel. These still do:
- `MetroBuildings.Hospital`: `Disc(cx, cz, 12, 16, y, y + 1, NeonCyan)` with y = 120, so it spans 120 to 121. This is the helipad ring kr0 asked to keep. `Hospital_KeepsItsCyanRing` reads the plan, not the voxels, so it passes while the ring may not draw in any chunk. (This is also true in the city; that part is older.)
- `MetroShowcase.PlinthObject` Stacks case 2, the kiosk top `CorpAccent` at y 6 to 7: the magenta that kr0's open question is about.
- Base case 4, the turret eye `GovRed` at y 6 to 7.
- `ChopShop`, the dish `Disc(..., h + 6, h + 7, Cream)` at 30 to 31.

**Do:**
1. Make each of these 2 m tall, or start it on an odd metre. For the hospital ring, either draw a Showcase-owned 2 m ring in `HospitalRow`, or gate a 2 m ring behind `Gallery` in `Hospital`, so the city goldens stay put.
2. Add an EditMode test that would really fail: every owned box and disc covers at least one voxel centre on each axis at vm 2. Also sample `MetroChunks.Chunk` for `NeonCyan` above the hospital's roof and for `CorpAccent` at a Stacks kiosk.
3. Correct the TDD section 7 row "Voxel size" and the BOARD line.

### 2. MUST-FIX: two TDD section 7 claims are now false (237dab9)

- The "Voxel size" row (see item 1).
- The table row "New builders | `MetroBuildings` | Night Bazaar, Chop Shop, Uplink Crown, run-out, tunnel portal ... `SlumBlock`". These builders live in `Gen/Showcase/MetroShowcase.cs`; the slum fields are `MetroShowcase.SlumField`, and `SlumBlock` is not used. The plan's step 3 also put them in `MetroBuildings`, so this is an unlisted deviation.

**Do:** update the row and add the deviation to the BOARD note. The location itself is fine: it keeps the city's file smaller.

### 3. SHOULD: the hero shot for the Crown starts outside the plot (3a5c01f)

`HeroAt` pulls back `1.25 * 600 = 750` m from z 544, which lands at plan z -206, south of the plot (z 0 to 1024). The capture works because fog hides the edge. With the kit layer it may show the void past the tunnel wall.

**Do:** clamp the hero distance so the camera stays inside the plot and raise it instead, or accept and note it.

### 4. SHOULD: colour-role tests skip discs and let some things through (9d0f729)

- `Each` reads `P.Boxes` only. The Crown's cyan rings, the hospital ring, the manhole and the tanks are discs, so a pink or red disc on the wrong row would pass.
- `CorpAccent_IsOneEntry...` allows `RowClass.Stacks`. That matches section 4 ("Magenta: vending machines, kiosks") but not the plan's test line ("CorpAccent only on Corp rows"). Say so in the BOARD note.
- No test covers Sodium. Section 4: "street and yard light only". The lamps, the Stacks lamp post and the shop `Signs` entry under the shop allowance are fine today, but nothing guards them.
- `BaseSpire_...` skips every disc with `Y1 == 192` anywhere. A 192 m cooling-tower ring would slip through. Exclude by owner and position instead.

**Do:** add disc passes to `Each`, add a Sodium rule, and narrow the spire exclusion.

### 5. SHOULD: the El pillars pierce the Chop Shop (ee5687b)

`MetroNetworks.Pillars` puts Line 1 pillars at x 588 and x 636, z -56 to -52. The garage's cells are still `CellKind.Lot` with `LotId` 0 when the networks build, and rail pillars are allowed on Lot cells. So a 4 x 4 x 36 m pillar stands inside the garage at x 586 to 590, and another in its east wall. Both show above the roof in `showcase-eye-chopshop.png`, with the cross beam. No test sees it: `Under_TheEl` skips `Ink.Pillar`. Canon allows "under a viaduct", but a pillar through a roof reads as a bug.

**Do:** either build the garage around the pillars (a roof opening or a boxed column), or mark the garage cells so `Pillars` skips them and shift the 48 m pitch. Then assert that no row-5 slot cell holds a pillar.

### 6. SHOULD: the power plant shows its back to the street (ee5687b; fun risk)

`SiteRow(Power)` is not mirrored, so the builder's front (the pylons at `Z0 + 4` and the switchyard) faces the far south edge. The cooling towers stand at z -368 and -272, which is 236 to 332 m behind the kerb. The Base and Hospital are mirrored so their gates face the street. The eye shot looks at 70 m height across a 240 m yard. The section 8 Player moment, "the stacks, the factories", loses its strongest silhouette on foot.

**Do:** mirror Power like Base. The towers then sit 64 to 160 m from the kerb, still in the west half, still more than 192 m from the spire at x 1584 and up, and outside the base ring (x 1488 and up). Re-record the Showcase golden.

### 7. SHOULD: a planning rule needs a ruling for deviation (3), the run-out

Section 2 defines a run-out as "the deck carries on 256 m past the map on pillars into the fog over a skyline card". Section 8 waives adjacency but not the line-end rule. The deck ends at the plot edge with two pylons. The test `RunOut_StandsAtTheNorthEdge_OnPylons` codifies the deviation, not the rule.

**Do:** hand this to the architect (Open question). The options:
- (a) End the Cross line's built deck 256 m before the plot edge, then 256 m of pillars and deck to the edge.
- (b) Allow "past the plot" to mean a skyline card.
- (c) Amend section 2 for gallery plots.

The other deviations break no rule:
- (1) No `Draw` call: fine.
- (2) The terminal stair is solid, so its platform cannot be walked to. Section 6's walk check is for the city. Nit: the stair tower's boxes are owned by row 4, not row 3.
- (4) 72 m towers: section 4 sets no diameter.
- (5) Stage 2 placeholders: fine.
- (6) `YMax` 640: fine. Each Showcase chunk is 321 layers instead of 209, about 54 percent more memory and fill time. The verifier should measure the plan's "60 fps at 1080p" and "a swap in under 1 s"; neither is measured yet.

### 8. NIT: unlisted gaps against section 8 (ee5687b)

- The Stacks open-lot set, N 1072 to 1136 (parking, a 10 x 3 x 5 car), is not built and not in the "Not built" list.
- The run-out's manifest slot is `D(...)`, but its pylons are ground boxes from y 0. Make it a ground slot, or add a ground slot for the pylons.
- The tunnel portal's 16 m opening runs from the ground to the lintel, so it reads as a gate standing in an empty field (overview capture, bottom left). Section 2 only fixes the opening above the deck. Filling the wall under the deck (y 0 to 36 at x 830 to 846) would read as a tunnel.
- The HQ bollards' comment says "magenta, unlit", but `CorpAccent` glows (`MetroInk.Glows`, plus emission in `MetroLabRunner`). Section 4 says both "bollards are unlit" and "Magenta: ... HQ bollards". Fix the comment, and add a question to kr0's magenta answer: lit or unlit bollards.

### 9. NIT: tests weaker than their names (3a5c01f, ee5687b)

- `Pavement_HoldsOnlyLamps_And_Headroom_IsAtLeast12m` passes anything up to 6 m on the pavement. Tie it to the lamp positions (rz -26 and 24, every 32 m from x 896).
- No test covers alley headroom. Section 8: "Headroom over lanes, pavement and alleys is at least 12 m"; section 6 has the same check. Laundry at 14 m and bridges at 20 m pass today, but nothing guards them.
- `Walk_ReachesEveryStop_FromTheStreet` is close to a tautology: every stop stands in a lane. The one real stair, from the Junction stair foot up to its platform, is never walked. Add `MetroWalk.Macro` reach from the street to the Junction hall's deck node.
- `HeroShots_PullBackUntilTheTopFits` repeats `HeroAt`'s own formula, and ignores the y that `Clear` adds.
- PlayMode does not assert the plan's "a swap in under 1 s".
- `metrolab-check.mjs` compares no stage digit `(1)`/`(2)`, x range or name, and its status test runs one way only: a row with no lore id may still say "canon name". Compare the stage and the first x range, at least.

### 10. NIT: view code (ee5687b)

- `MetroLevelHost.Update` calls `lv.Frame()` before the picker branch, so `[`, `]`, J, L and V act while the picker is open. Return early in `ShowcaseLevel.Frame` when `host.PickerOpen`.
- `ShowcaseGui.OnGUI` builds `(i == lv.Stop ? "> " : "  ") + stops[i].Label` for 20 rows on every OnGUI event while J is open. The host avoids this pattern ("not by concatenation in every OnGUI event"). Cache the 20 strings when the stop changes.
- The walk uses `Time.unscaledDeltaTime` unclamped, and `ShowcaseWalk.Step` tests only the destination cell. A hitch over 1 s, such as a chunk upload, can step through an 8 m stair tower or wall. Clamp dt to about 0.1 s, or sub-step by the cell.
- V always teleports to the current stop's standing spot, not to where the camera is. Fine for a gallery; say so in the footer or the spec.
- `ShowcaseInfo.Roles` is set and never read; the switch is `Gallery != null`. Either remove it, or make it the switch, so the city can opt in by one flag instead of editing 7 lines.
- `Bounds` is 600 tall; the Crown's mast reaches 604.

### 11. Fun and readability from the captures

- `showcase-eye-bazaar.png`: the kr0 sign reads K, r, 0 from left to right from the street, and the 0 is brand pink. The K's diagonals render as loose cubes, and the 0 can read as a D. For the tech-artist with the kit pass; brand legibility is kr0's call.
- `showcase-overview.png`: Stage 1 is a thin band in a large flat field. North of x 560 to 896 is empty, about 42 s on foot on that side, but the south side carries the Junction. Within "no dead stretch over 30 s" if the walker keeps to the south kerb.
- `showcase-hero-crown.png`: the Crown clears everything by far. The "stacked dishes under one giant dish" read as a thin cross at this distance; the kit (dish) will matter.
- `showcase-eye-hospital.png`: pink lit windows on the hospital (InkLit shader line 108, a known gap, tech-artist). The cyan bar is the gate sign, not the ring (see item 1).

## Open for the orchestrator or kr0 (not implementer must-fixes)

- **Colour roles on the city.** The plan said "in shared builders, so the city gets them too". They are gated to the Showcase, because applying them moves 4 Default goldens (measured). Section 6 still lists H5, colour roles, as failing in the city. kr0's word plus a re-record, or keep it gallery-only.
- **Magenta.** One entry (`MetroInk.CorpAccent`, index 29, one line). Unanswered; add "bollards lit or unlit" to the question.
- **The run-out definition** (item 7).

## Must-fix list

1. Draw the hospital's cyan helipad ring, the Stacks kiosk's magenta top, the Base turret eye and the Chop Shop dish at 2 m, or on an odd metre, so they exist at 2 m voxels. Add a voxel-level test that every owned Showcase box and disc covers a voxel centre, plus a chunk sample of the hospital ring.
2. Correct `metrolab-tdd.md` section 7: the "Voxel size" row ("every Showcase box is 2 m thick" is false), and "New builders | MetroBuildings" (they are in `MetroShowcase`, and `SlumBlock` is not used). Also correct the BOARD note's "all 2 m thick" line and list the builder location as a deviation.

---

# Round 2 (fix commit 1cde287; diff `git diff -M 028bae7..1cde287`, art and desk commits a23c575 and 33e8531 not reviewed)

`npm test` exit 0 (metrolab check passes, including the new stage and x-range comparison; review: 51 items). No Unity run by me.

## Round 1 items: done and tested

- **MUST 1, 1 m parts: done.** The hospital ring (behind `Gallery`, 2 m), the kiosk top (y 6 to 8), the turret eye (y 6 to 8, moved to z +1 to +3 with a slimmer body) and the Chop Shop dish (30 to 32) are fixed. The new test also found the base's cradle and bay lights and the data strip, and those are fixed too, each behind `Gallery`. The tests would really fail:
  - `EveryBox_AndDisc_CoversAtLeastOneVoxelCentre_AtVm2` uses the right rule (an odd metre on every axis; a disc needs an odd-odd cell inside its ring). It skips only `Nav` top plates.
  - `HospitalRing_IsInTheChunks_AboveTheRoof` samples real voxels from layer 59 up.
  - `StacksKiosk_AndBaseTurret_AreInTheChunks` uses windows that contain only the kiosk plinth and the turret plinth. The base gate posts are at z -38 to -36, outside the window, so the GovRed count cannot come from them.
- **MUST 2, TDD: done.** The section 7 rows "New builders" and "Voxel size" now match the code. The BOARD lists the builder location as deviation (7) and fixes the "all 2 m" line.
- **Should-fix items:**
  - Hero shot inside the plot, with an angle test against the look direction: done, and a real test now.
  - Colour tests read discs: done (`ClassOfDisc` fails on an unowned disc).
  - Sodium rule: done.
  - Spire exemption by position: done.
  - Power plant mirrored, with a test: done (`showcase-eye-power.png`).
  - Chop Shop pillars: done (the cells are Open, with a test), but see R2-1.
- **Nits:** all done.
  - Picker key gate, with a PlayMode test.
  - Jump-list strings cached.
  - Walk dt clamped to 0.1 s (inside the walk branch only, so flying is unchanged).
  - `Roles` dropped.
  - Pavement test tied to the lamp positions.
  - New tests for alley headroom and walking the Junction stair.
  - Tunnel wall solid under the deck, with a test, and the portal test still isolates its three pieces.
  - Ground slot for the run-out pylons, with a test.
  - Check script compares stage and first x range, and the canon-name rule runs both ways.
  - Bounds 650 tall; bollard comment fixed.
  - PlayMode swap under 1 s.
- **Run-out:** left for the architect, as agreed.

## The city: unchanged

- Every shared-builder edit in this commit is behind `p.Gallery != null`: the hospital ring height, the base cradle light height, the bay and heavy-door light depth, and the data strip (the city's `else` branch is byte for byte the old box).
- `ElPillars`, the garage's `Fill(Open)`, the Power mirror, the portal fill and the 2 m plinth parts are all in `MetroShowcase.cs`.
- `MetroCamera`'s dt clamp only runs while `WalkStep` is set.
- No city golden literal changed. Only the Showcase plan and info goldens were re-recorded. The chunk 8,8 golden is unchanged, which fits: that chunk lies north of the street, away from every fix.
- Still no edits under Hardlight, Core or FrameMech. The three untracked `.meta` files and the modified `qa/runs/*.json` are still in the working tree: keep them out of the push.

## New problems, newest first

### R2-1. MUST-FIX: the new El pillar at x 700 stands inside a market lot

`ElPillars` adds a 4 x 4 x 36 m pillar and a cross beam at x 698 to 702, z -56 to -52. `SlumField(656, -100, 720, -36)` fills x 688 to 720, z -68 to -36 with Market lots; the block from bx 688 runs to the slot edge, and the alley is x 680 to 688. So the pillar pierces a market lot whose roof is 8 to 32 m, with the beam showing above it. This is the same "pillar through a roof" defect round 1 fixed at the Chop Shop, moved 60 m east. It also breaks section 6, "lots never claim a pillar cell".

`ElPillars_StayOutOfTheChopShop...` only checks x 576 to 640, so nothing catches it.

**Do:** keep the pillar cell out of any lot. Either:
- reserve it before `SlumField` claims cells (an Open or Street cell at x 696 to 704, z -56 to -48), or
- shift the market's alley so the pillar stands in open ground, and keep the 72 m span (644 to 732 is 88 m, so one pillar is needed between them).

Then make the test general: no El pillar box (from `MetroNetworks.Pillars` or `ElPillars`) overlaps a cell with `LotId != 0`, or any row's macro box other than its own.

### R2-2. SHOULD: the BOARD has no raw test run for the round 1 fixes

The Slice 3 note still says "508 total ... 60 `MetroShowcaseTests`" and PlayMode 25/25. The fixes add about 11 EditMode and 2 PlayMode tests and re-record the Showcase golden, but no new EditMode or PlayMode count is recorded.

**Do:** have the implementer or verifier add the raw counts. The 17 city golden literals must still pass, and the Hardlight and Core suites must still pass.

### R2-3. NIT: the Sodium test forbids Sodium on State rows; section 4's State palette lists "Sodium floods"

The test passes today because the base and post draw no Sodium. But a later base floodlight would fail a rule the doc allows.

**Do:** allow State, or note why the Showcase keeps State floods off.

### R2-4. NIT (fun): the power plant's eye shot frames the wrong half

`showcase-eye-power.png`: the stop's `FaceX` is the site's middle (x 1344), right at the east edge of the west-half towers. The shot shows one tower's flank filling half the frame, with the empty east yard and the pylon fence across the foreground.

**Do:** aim the stop at the tower group's centre (about x 1252) for this row, so the hyperboloids read.

## Round 2 must-fix list

1. R2-1: the El pillar at x 700 inside a Market lot. Keep pillar cells out of lots, and add a general test that no El pillar overlaps a lot cell or another row's solid.
