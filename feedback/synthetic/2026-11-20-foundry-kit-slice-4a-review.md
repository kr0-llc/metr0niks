# Foundry kit slice 4a ("Structure", Gen): review round 1

2026-11-20 · reviewer (read cold) · branch `claude/project-thread-udktbq`, worktree `Metr0niks-foundry-kit` · commits 6a5efadd, cb2515ca, cb8e31ae, c5d993b1, 20e2bdd3, then the main merge 82838cdc (protocol 29).
Against: BOARD.md "Slice 4 plan (architect, 2026-11-20)" with the city-planner line and the 4a implementer note; `design/city-planning.md` s13 (Grid, Housing, Street wall and fillers, Roofs, Landmarks, K2, K6-K9, K11, K12, K14, K15); s12 F1-F16; `hardlight-tdd.md` s4, s7, s10. No Unity or dotnet here: read only, no test run by me.

**Holds:** no `Sim/` or `Core/` file in the 4a commits; the Undercity goldens, `RaidGenTests` and the 4a diff of `HardlightGoldenHashTests` add only `FoundryConvoyPair`; the structure runs after `MissionSites.Place` and the mark copy, before `MarkAllDirty`, on `FoundryStructure.StreamFor(seed)` with its own draw count (`Draws` unchanged, K2 tests it on 60 seeds, including a test that every changed cell is inside a structure piece). Protocol 29 is main's 28 + 1; all six pins (HlBuild, Flag, Salvage, TuneData, NetCore 787 and 972, UnknownStop 43) and the s7 row say 29. Iteration is over lists and a `SortedDictionary`; the sorts have distinct keys; no clock, no Unity.

## Must fix

1. **Floating point in Gen decides voxels (co-op determinism).** `Gen/FoundryStructure.cs:95-141` (`SightLines`, `SkyLines`, `Crosses`: `double`, `Math.Sqrt`, `Math.Ceiling`, `s0 + dx * t`) and `:480` (`TryPiece` rejects a roof piece on a sampled crossing). Every other Gen file is integer only (`hardlight-tdd.md` s3 RNG row; `FoundryGen`'s header), and this file's own header (`:11`) says "Integer maths and SplitMix64 draws only", which is now false. A sample that lands within an ulp of a box edge flips one tank or flue, the Foundry grid differs, and two builds with the same protocol desync from tick 0 (a compiler that fuses `a + b * c`, for example IL2CPP on ARM64, is the risk). Fix: integer sampling (endpoints in fixed point, e.g. 1/16 m as `long`, an integer step count, integer lerp `x0 + (x1 - x0) * i / n`, an integer square root for the 40 m point and the rim stop), or one precomputed integer list of crossed cells. Keep the test helper `Clear` (`FoundryStructureTests.cs:206`) in floats if you like; it only checks.
2. **K6 housing share is measured against what the generator chose to build, not s13's allowed gaps.** `FoundryStructure.cs:221-243` puts in `HousingHeld` every strip `LotFree` refuses *and* every free run shorter than the rect's `HousingLotLo` (`:237`); `FoundryStructureTests.cs:233` drops those strips from the denominator. s13 allows only the gaps between halls, one 8 m alley per 48 m of housing front and a `yard-gate`. A free run shorter than a lot is the packer's own shortfall (`HousingLotLo` is our tunable, not a rule): with H2's lot of 48 m, any unbuilt run under 48 m is exempt, so K6 on H2 is close to vacuous, and H1 passes while mostly empty (deviation f). Fix: count only s13's allowed gaps as built; strips a mark or keep-out holds open count as misses unless the city-planner words that exemption into s13 K6 (question 5 below). If H1 then fails, mark that one case pending with the question named; do not keep the wider exemption.
3. **K6 north street is dropped from the test without a city-planner wording** (deviation d). s13: "each hall row along the avenue, the canyon and the north street at least 70 percent". `FoundryStructureTests.cs:291-320` yields the avenue and the canyon street only; nothing in the test output shows the north street at all. Fix: compute and log the north street figure per seed, and carry it as an explicit pending case (`Assert.Inconclusive` or `[Ignore]` with the reason "city-planner: K6 north street, s12 depth draws put faces 16-33 m back; BOARD Open questions") until s13 is reworded, so the gap is visible in every run.
4. **H1 "off their sight lines" is not implemented.** s13 Housing table, H1: "16 m from both branch B gantries (102,180), (102,260) and off their sight lines". `LotFree` (`FoundryStructure.cs:245-251`) checks keep-outs, the perch deck ring and marks within 10 m, never a sight line; only roof cover is checked against `SightLines`. A sniper line from (102,180) to the west road lane crosses x 102-108, z about 200 at 10-13 m, inside H1's 19-25 m tenements. Today H1 is mostly held open by an ambush pocket, so it may not bite on seeds 1-60, but fixing item 2 or moving the pocket would. Fix: reject a lot that crosses any `SightLines` segment (integer version, item 1), and add a K-test: no housing block crosses a SniperSpot or Perch line.
5. **`FoundryConvoyPair` was recorded before the main merge, and main changed Sim since** (`GDD-D152`: no stand-up at a Convoy checkpoint in `RaidConvoy.cs`, wave 4 held groups and `isWaveUnit` in `Raid.cs`, pack calls per wave, `LurkSwitchR`; `RaidPack.cs` +88). `HardlightGoldenHashTests` was not touched by the merge. Gate: `FoundryConvoyPairKeepsItsStateHash` (and `MatchesTheRecordedStructureHash`, `FoundryGenTests.MatchesTheRecordedHash`) must pass on 82838cdc. If the pair moved, re-record once in the Editor with a cause line naming the main merge (GDD-D152 and the walker pack fixes), not slice 4a, and fix the value in `hardlight-tdd.md` s10 (line 319).

## Should fix

6. **The spur's south fence can never be placed.** `FoundryStructure.cs:334-335` runs it at z `leg.Z0 - 1 .. leg.Z0`, but `FillerKeep` (`:367`) grows every keep-out, the rail band included, by `WalkFoot + 1` = 4 m, so every piece hits it. The K14 filler test (`FoundryStructureTests.cs:511-532`) only asserts that some fence exists (the cooling towers give them) and that the spur run is not too long (vacuous at 0). Place it outside the grown band or drop it with a note (H4's workshops take that edge), and assert what is meant.
7. **`PlaceBridge` does not enforce what K7 asserts.** The test checks no street under the bridge (`FoundryStructureTests.cs:369, 372`); the generator (`FoundryStructure.cs:420`) checks only the lane band and plazas. Add the street check (and the canyon-street side) to the candidate filter so a seed outside 1-60 cannot break it.
8. **`BridgeChunk` is a copy of `HlTune.UpperChunk` with nothing tying them.** `DistrictProfile.cs:175, 330`. If the chunk size changes, the joint logic silently stops working. Add a Tests-assembly assertion `DistrictProfile.Foundry.BridgeChunk == HlTune.UpperChunk`.
9. **The held-end sim test breaks the bridge's own end chunks too.** `HardlightFoundryStructureSimTests.cs:69` adds `ChunkOf` at `zEnd` (a bridge cell) to the set it breaks. The rule is that the hall going drops the bridge; break only the `zHall` chunks.
10. **The bridge walk is proven on one seed with a 2 m joint, with a jet.** `HardlightFoundryStructureSimTests.cs:28-53`. Add a seed with a 3 m joint (`BridgeJointMax`), say whether the jet is needed (s13: "within the 4 m climb", "it only adds a hop"), and state or test what walker nav does at the joint. If walkers cannot cross, a mech on the far roof is reachable only the long way round: hand that to exploit-hunter by name.
11. **K8 compares counts, not points.** `FoundryStructureTests.cs:189-196`: `seenOn >= seenOff` can pass when the structure hides one run point and opens another (a housing lot clears a filler stack). Assert per point: every point clear without the structure is clear with it.
12. **K11 rule 3's lines are a subset of the plan's.** `SightLines` (`FoundryStructure.cs:95-111`): SniperSpot to branch B's first leg only; Perch and Turret to the disc only. The plan: "off every perch, sniper and turret line to the lane and disc". Add sniper to disc, perch and turret to the lane, and branch A's lane, or write down why not.
13. **K14 skips roof lift pockets** (`FoundryStructureTests.cs:497`, `q[1] == 0` only). s13 K14 says every Pocket mark stays reachable. Test the roof pockets as well (a lift, climb or jet reach), or say why the ground walk cannot.
14. **`PlaceH6` runs on no tested seed** (deviation c). Exercise it with a test-only profile that frees a canyon slot (e.g. the rail east leg moved), so the code kr0's "all six" depends on has a test.
15. **Small doc drift:** the bridge count is 33 of 60 seeds in `hardlight-tdd.md` s4 and 32 on BOARD; the s4 text and s10 line 319 will need updating after items 2-4 and 6.

## Deviations, judged

- **(a) One-hall bridge with a 1-3 m joint: accept for 4a, pending the city-planner.** A span would make `SpanCount > 0` on the Foundry (`CampaignExtensions.cs:11`) and offer the bridge to the deck Juggernaut, which are rule changes 4a should not make; two plain holds would never drop. But s13 says "hall wall to hall wall" and the plan's own reading was "links the bridge to its halls by face", so this needs a wording (question 1). Items 9 and 10 are the test debt.
- **(b) `FoundryGenTests` seed 4 and 42 pins re-recorded outside the claim: accept.** They are Foundry grid pins the plan missed ("No Foundry golden is pinned today" was wrong); the cause line and old values are there, and draws and the mission digest did not move.
- **(c) H6 never builds: accept the code, not the outcome.** kr0 asked for all six. Question 2 and item 14.
- **(d) K6 north street: not accepted as a silent omission.** Item 3 and question 3.
- **(e) K8 three-of-five logged only: accept as non-regression for 4a**, since s12 is frozen and s12 alone fails it, with item 11 and question 4.
- **(f) H1 mostly empty: not accepted while K6 hides it.** Item 2 and question 5.

## Fun risks

- An empty H1 leaves the west road without its corridor on most seeds, so the "streets as corridors" criterion fails there.
- The bridge's far joint at 14-35 m reads as broken in the voxel view until 4b skins it. If 4b covers the gap with a D plate, a player will expect to stand on it (K11 honest cover): put the skin only over voxels.
- Housing next to the lane bands with 10 m mark rings, yard walls and closed gates may make safe pockets. Exploit-hunter's audit is the next step.

## Questions for kr0 or the city-planner (BOARD Open questions)

1. City-planner: word the bridge as held by one hall with a joint of at most 3 m at the other (or ask for a sim rule for a two-ended plain span that is not a `Span`); and 4b's skin for the joint.
2. kr0: H6 never fits on seeds 1-60 (the rail's east leg takes the only slot). Keep H6 as a "when it fits" piece, or let the city-planner name another slot?
3. City-planner: K6 north street (the s12 depth draws put faces 16-33 m back): count from the hall row's margin, add a north-side strip, or drop the north street from K6.
4. City-planner: K8's three-of-five fails on s12 alone on most seeds. Reword K8 as "the kit hides no line s12 left", or move the eye point.
5. City-planner: housing "rejected if they touch a mark". The build reads this as 10 m off every mark (an ambush pocket's cover ring), which empties H1. Is a mark-held strip an allowed K6 gap, and is 10 m the ring?
6. City-planner: s13's tenement "4-7 floors" of 3 m on a 4 m base, a 4 m top band (Grid) and cap 25 cannot all hold: with a 4 m band at most 5 floors fit. The build uses a 3 m top band (`TenTop`, `ShopTop` 3, `DistrictProfile.cs:325-326`) for 4-6 floors. Pick the band or the floor range.
7. City-planner: flues (8 m) on 24-35 m halls rise past half a 40-55 m tower within 96 m. Does "No kit building passes half the height" cover roof cover on the frozen halls?

## Round 2

2026-11-20 · reviewer (read cold) · commits b8443bc3 (city-planner s13), 01c0b4f1, a7e75c0f, bd01a34b (implementer), 3b7c1190 (city-planner s13 after the exploit fixes). Against: my round 1 above, `feedback/synthetic/exploit-hunter/2026-11-20-foundry-kit-roofs-audit.md`, s13 as it now stands, the BOARD round 2 implementer note. Read only: no Unity or dotnet here, so I did not run a test or a golden.

**Holds.** No `Sim/`, `Core/` or `Net/` file in the round; protocol stays 29. `FoundryStructure.cs` has no `double`, `float`, `Math.Sqrt`, clock, `System.Random` or Unity call: lines are fixed point (`Fx` 16, `long`), `ISqrt` is Newton on integers, `Crosses` samples `s0 + d * i / n` with C#'s truncating division (the same on every platform); products stay under about 3e7, no overflow. Iteration is over lists and one `SortedDictionary`; the two sorts have distinct keys (halls in a row, H2 lots); `PutBlock` draws floors and mass before it can refuse, which is fixed per seed. The test helpers `Clear` (K8) keep floats; they only check.

Round 1 must-fix, all resolved:
1. Integer-only sampling: done (`FoundryStructure.cs:93-173`), with `Crosses_IsIntegerAndFindsABoxOnTheLine`.
2. K6 by s13's gaps: `HeldCell` (`:177-187`) holds only mark rings and Housing keep-outs (lines included, which s13 Housing now names); one 8 m alley per 48 m; short runs are misses (`FoundryStructureTests.cs:219-258`). Matches b8443bc3.
3. North street at its face line: computed, asserted 70 percent, logged (`FoundryStructureTests.cs:262-313`).
4. H1 off sight lines: `LotFree` refuses any lot on a Perch, SniperSpot or Turret line to both lanes (within 102 m) and the disc (`FoundryStructure.cs:279-287`), with a K11 housing test.
5. Pins: `FoundryConvoyPair`, the structure hashes and `FoundryGen` 4 and 42 re-recorded once with dated cause lines naming the merge 82838cdc and this round; old values kept.

Exploit fixes EX-2 to EX-8 are in as described: H2 gap 0 (`DistrictProfile.cs`), H3 to z 0, `TankH` and `GateH` 5, `YardBackM` 6 in `Put` (`FoundryStructure.cs:453`), `CoverPerchM` 24 in `TryPiece` (`:547`), K14 Sabotage and tunnel non-regression plus roof pocket surroundings, the spur fence on every seed clear of H4 and the stack bays, the canyon walked after the fall. EX-1 is left open for kr0 in s13. Round 1 should-fix 6 to 15 are done.

**The golden claim checks out.** Main's walker-pack exploit fixes `b96fa5d9` (Sim) are in the merge parent 97791f4f; main re-recorded Level1Solo, Level3Pair and Level1SoloWithElite for them in `169b1349` ("Goldens re-recorded for the exploit-audit round (b96fa5d9: PkHp, PkHunt)"), which is not in the merge parent. So the three failures are main's, and they clear when this branch next takes main. Since then main has moved Sim again (`21437cc2` weak points and Crackdown Heat in `RaidCombat`, `Raid`, `RaidCrackdown`, `RaidWarden`; `3daffc23` `HlTune`, `Raid`, `RaidPack`) without a protocol bump (main is still 28). At the next main merge, expect `FoundryConvoyPair` to move again: re-record once, naming that merge, and keep the protocol at main's + 1.

**s13 wording for the deviations is in** (3b7c1190): H2 party walls, H3 z 0-36, tank and gate 5 m, backs and fillers only 6 m off a tenement, the spur fence 12 m off the stack bays, roof cover 24 m off perches, the K14 walker-reach rule.

### Must fix

1. **K14's pocket test is looser than the s13 K14 that 3b7c1190 just wrote.** s13 K14: "no ground pocket a mech fits that a walker cannot reach within 4 m". The test logs, not fails, any 16 m tile with fewer than `MinPocket` 4 new pocket cells (`FoundryStructureTests.cs:601, 618-624`), and the note says the cooling towers' south-west fence corner makes one on every seed. That is a K-check weakened beyond s13. Fix one of two ways: (a) remove the sliver in Gen (end the west fence run of the cooling towers a lattice step short of the south run, or leave the corner open), then fail on any new pocket cell; or (b) have the city-planner add the sliver allowance to s13 K14 (size and where), then keep the test as is with that wording cited. Owner: implementer for (a), city-planner for (b).

### Should fix

2. **The `RaidLevel.Foundry` comment is false on this branch** (`Gen/RaidGen.cs:45`, 01c0b4f1): "read by the hazard rules", but no `Sim/` or `Net/` file reads `Level.Foundry`, and `hardlight-tdd.md:279` still says "never read by a rule". Revert it; the hazards thread changes the comment and line 279 when its rule lands. If a rule does start reading `FoundryLevel`, its view lists (`Housing`, `Fillers`, `Bridge`) become rule input that no hash covers, so that thread must hash what it reads.
3. **The K11 tests check the generator with its own sampler** (`FoundryStructureTests.cs:448-477`: `AllLines` and `Crosses`, the same as `LotFree` and `TryPiece`). They prove the code is self-consistent, not that a sniper can see. Add an independent check like K8's: for each Perch, SniperSpot and Turret line, if a voxel raycast is clear with the structure off, it is clear with it on (seeds 1-60, or a sample of lines if it is slow).
4. **The north street rule "the kit builds nothing in the strip between" is not asserted.** Add: no housing, filler or roof piece between the north row's face line and the north street, seeds 1-60.
5. **K6 hall rows allow a level crossing** (`FoundryStructureTests.cs:332`) of any width, which s13's Allowed gaps list does not name. It reads as "a gap between halls"; ask the city-planner to add "and a level crossing" to that list, or cap it at `CanyonHi`.
6. **H6 is a workshop block of up to 8 floors** (`FoundryStructure.cs:297`, height = neighbour roof less 4, 20-31 m), while the s13 Workshop block row says 1-3 floors, and K8 skips H6's floor range (`FoundryStructureTests.cs:149-153`). The H6 table row says "neighbour hall roof minus 4", so the build follows s13; s13 contradicts itself. City-planner: say H6 is the exception to 1-3 floors (or make it a tenement-height recipe), and check its roof cover (a 5 m tank can put it above the neighbour's roof).
7. **Doc drift.** `hardlight-tdd.md:82` still says "a tank 4 x 4 x 4 on a tenement" (now 5 m, and with the cap 28 no tank fits a 25 m tenement). The BOARD city-planner round 2 note says "tank cap 30" and "(uncommitted)"; s13 and the code say 28, and it is committed.
8. **Report H1's built share, not only built plus held.** K6 counts held cells as built, so H1's 87 percent minimum may still be mostly empty lots. Put the per-rect held share (already logged) in the BOARD note so kr0 can see whether H1 still lines the west road.

### Fun and exploit risks

- **H6 is new since the exploit audit** (0 seeds then, 46 of 60 now): a 20-31 m workshop roof one 4 m climb below a hall roof, in the south row. Hand it to exploit-hunter by name: is it a walker-proof deck reachable from the hall roofs, and does it make a hall roof easier to reach from the ground?
- Walkers do not cross a bridge joint of 2 m or more, and the deck's nav island reaches neither hall roof (asserted and logged). A mech on the far roof is reached only the long way round; exploit-hunter already has this from the BOARD note.
- EX-1 (workshop roofs one jet up) stays open for kr0, correctly.
- With backs only 6 m off a tenement, most housing rects now have no yard wall or gate, so the "housing backs" filler line in s13 is mostly empty in play. That is fine for 4a; the view slice should not expect a wall there.

### Open questions (carry to BOARD if round 3 leaves them)

- City-planner: the K14 sliver (must-fix 1b), the level-crossing gap (5), H6's floors (6).
- kr0: EX-1 (in s13 already).

## Round 3 (final)

2026-11-20 · reviewer (read cold) · commits b57295a8 (city-planner s13), 9ab9abbd, 41ccd1fa, 332e85ec, 95c557d8, d4d63960 (implementer), the main merge ab5d6677 and the landmark merge 4c49022e (view only, reviewed apart). Read only: no Unity here; the 409/409 Editor batch is the implementer's.

**Verdict: review-clean.** No must-fix.

**Round 2 items.**
1. Must-fix 1 (K14 looser than s13): resolved by option (a). Gen leaves the cooling towers' south run's first lattice step open (`FoundryStructure.cs:392-395`, through `Run`'s `skip` rect, `:440-450`), and the test fails on any new pocket cell (`MinPocket` gone, `FoundryStructureTests.cs:719-746`). The check is stricter than before, not weaker; 0 new cells on seeds 1-60 by the note.
2. `RaidLevel.Foundry` comment: reworded, not reverted (`RaidGen.cs:45`, `hardlight-tdd.md:281`): "read by the views and the hazard rules; a rule that reads it must hash what it reads". The guard is the part that matters and it is in; still no `Sim/`, `Net/` or `Core/` file reads `Level.Foundry` on this branch or on main. Nit below.
3. K11 independent check: in (`FoundryStructureTests.cs:516-560`), `VoxelGrid.Raycast` from each Perch, SniperSpot and Turret eye to the terminal, the disc edge and lane points within `SightLaneR`, off vs on, with its own 6 m lane walk. Floats are in the test only. 21,720 rays, 9,026 clear off, all clear on.
4. North strip: asserted (`:298-315`) for housing, fillers, roof cover and the bridge. Nit below.
5. K6 level crossing: s13 now names rail-held cells (b57295a8), the test marks them -2 and fails a run wider than its band plus 2 x `HallMargin` (`:279-290`). Only the avenue spur run (x 334-396, 62 m) occurs.
6. H6 floors: s13 makes H6 the one exception (b57295a8); K8 asserts H6 under its lower neighbour's roof less `H6Below` (`:152-153`); new K12 test, plant only, under the roof, 24 m off perches (`:605-643`). The tank draw is still taken before `b.H != 6` (`FoundryStructure.cs:527`), so the stream of every other block is unchanged.
7. Doc drift: TDD tank 4 x 4 x 5 and none on a 25 m tenement; BOARD city-planner notes say committed and cap 28. Done.
8. H1 built share: logged apart (`:251-252`); BOARD says H1 is built on 16 of 48 west-road cells (33 percent) on every seed. Done; see fun risks.

**Protocol and pins.** `HlBuild.Protocol` 30; all six test pins say 30 (Flag, Salvage, TuneData, UnknownStop, NetCore x2); the `HlBuild` comment and `hardlight-tdd.md` section 7 say 30. Main is at 28. Structure seeds 1 and 4242, `FoundryGen` 4 and 42 and `FoundryConvoyPair` each re-recorded once, with a dated cause line naming ab5d6677 and round 3 and the old values kept. Level1Solo, Level1SoloWithElite, Level3Pair and DeckJuggernaut keep main's values.

**Determinism.** The round's only `Sim/`/`Core/`/`Net/` change is the `HlBuild` constant. `FoundryStructure.cs` still has no float, double, `Math.Sqrt`, clock, `System.Random` or Unity call (the one hit is the comment at `:94`). The new skip rect is integer. The H6 change keeps the draw count fixed per seed.

### Nits (non-blocking; implementer or the named owner)

- `FoundryStructureTests.cs:308`: the north-strip test `continue`s when no north-row face is found and never counts the seeds it checked, so it could pass on nothing. Count the checked seeds and assert it is above 0 (or 60).
- `hardlight-tdd.md:230` and `HlBuild.cs:14`: "29: main's pile bunker push (... took 30 when main took 29)". Main is still 28, so this holds only once that push lands. Verifier: at push, read main's `HlBuild.Protocol`, and if anything other than the pile bunker push has taken 29 or 30, re-bump to main's + 1 and fix the comment.
- `RaidGen.cs:45`, `hardlight-tdd.md:281`: "read by ... the hazard rules" is ahead of the code. The hazards thread should drop "and the hazard rules" if its rules end up reading `Mission`/marks only.
- s13 "Street wall and fillers" (`design/city-planning.md:277`) lists fence openings every 48 m and at crossings, gates and the tunnel, but not the 4 m south-west corner of the cooling towers (now in the TDD). City-planner: add one clause.

### Fun and exploit risks (carry)

- **H1 reads empty.** It passes K6's 80 percent only through held cells: 33 percent built on every seed, because of the mark rings and sight lines by the ambush pocket near (100, 229). The west road will look like a vacant lot, not a housing street. Question for kr0 and the city-planner: accept, or let D pieces (no voxel, so no sight-line change) line H1's held front.
- **H6** (46 of 60 seeds, a 20-31 m roof one 4 m climb under a hall roof) still has had no exploit-hunter pass since the audit.
- EX-1 (one-jet workshop roofs) stays open for kr0 in s13.
- The 4 m fence corner gap lets a mech (3 m) through but not a walker (5 m). The towers are already reachable through the 12 m openings and K14 finds no pocket, so it is not a hide.

### Open questions (round 3 is the last; to BOARD Open for kr0)

- kr0: EX-1; H1's 33 percent built front.
- Exploit-hunter: H6.
