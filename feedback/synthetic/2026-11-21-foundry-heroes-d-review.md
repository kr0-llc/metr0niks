# Review: Foundry heroes slice D, grow pass, relaxed K25 (2026-11-21)

Reviewer, round 1. Branch `claude/foundry-heroes-d`, tip 351a826c, base main cf641eb2 (protocol 33). Diff `cf641eb2..HEAD` without art binaries. `npm test` exit 0. No Unity run.

**Verdict: pass, with should-fix items.** No must-fix. View only: nothing under `Sim/`, `Gen/`, `Net/` or `Core/` changed. Protocol 33. The K3 heroes on/off sim-hash test is still there.

## What holds

- **HUD:** `MissionHudText.BoxW/H/Top` now read `StrikeHud.W/H/Top`. Both are 760, 134 and 16, `StrikeHud.cs` is unchanged, and `K25_ThePanelRect_IsOneHudSource...` asserts the constants and both rects at 16:9 and 16:10. The HUD does not move.
- **Pins:** each was re-recorded once, with a dated cause line. B went 0x842d8bc4e85ae840 to 0x43f0fe560e8a6180. C was first recorded as 0xee9eb488b6c8bdf3 in dc3186ab and then moved to 0x727b6cd1724da386. The A pin 0xf47989e6fd8d4c50 is unchanged.
- **Retired strict tests:** they held K25 checks plus three street-locator asserts (see item 4). The sight, footprint/keep-out, budget, K21(d), colour and K3 tests all remain. The relaxed test checks every vertex at pitch 12 and 5, 16:9 and 16:10, with in-frame and behind-panel checks and a 1.1x margin.
- **Water:** `HeroPart.Water` is 8 triangles, flat, on the kit's F material, inside the hero mesh, which has no collider (tested). It is mounted with the Foundry kit only, and `WaterFootprints` keeps cards out.
- **Budget:** 23,096 triangles against a 28,900 cap. Draws +0 and materials +0. The water comes out of the bay's share (2,600 to 2,592).
- **13 vs 15 degrees:** this is consistent with s13 as written, not a silent rule change. K21(d) binds "every hero", K16 lists the heroes (chimneys, dome, plant towers, O3 crane) without the hall or switchyard, and plan item 3 says "the hall's nearest corner 13 (Big class, not a hero)". It is still a relaxation of the slice B test, which held them at 15 "anyway". See item 1.

## Items, newest problem first

1. **s13 "Sight lines" paragraph is now false** (`design/city-planning.md`, the paragraph after O3). It says "the dome 20.3 ... the hall 15.4, the switchyard 17.6, the plant towers 41.2 and 49.2". The grow pass moved the compound 16 m south and 8 m east, moved tower A, and the test now logs the hall at 13.4. Implementer: copy the logged values from `K21d_...` into that paragraph. Also add one clause to K21(d): "the turbine hall and switchyard (Big class, not heroes) 13 degrees or more (proposed, plan item 3)". "Big class" is not defined anywhere in s13.
2. **The s13 scale ladder is stale** (the "Scale ladder" paragraph). It lists "assembly bay 40; half-built frame 24-28; dome 72", but as drawn they are 81, 61.6 and 87.5. Either update the rungs as proposed (pending kr0) or note that the O pieces are drawn past the ladder under the relaxed K25. Fun risk: the dome at 87.5 and the machine at 61.6 crowd the uplink tower at 96, the one objective read. Ask the verifier for a capture from the pad and the spine showing the uplink still reads tallest.
3. **Rename the K21(d) test** (`HardlightFoundryHeroTests.cs:788`). `K21d_..._EveryHero_Is15DegreesOrMore...` now passes two parts at 13. Rename it, for example to `..._HeroesAt15_BigClassAt13...`, and update the comment at :784, which still says "held to it anyway".
4. **Three guard asserts were lost with the retired strict tests.** They are north street z in 295-315, west road x in 125-135, and "the smelter yard point stands east of the smelter" (`smelter.X1 < 144`). Without them the B and C street points can drift silently if the map moves. Implementer: move them into `PlantPoints` / `FurnacePoints` (or `RunZ` / `WestRoadX`).
5. **Self-selected headings (fun and test risk).** For B and C, `NamedHeadings` are the yaws the test itself found by a ±60 degree search to stand each part beside the panel. Slice D uses the truck's own headings. So for B and C the panel limit binds only at a yaw the test picked, and the frame top is the real cap. The natural heading (north from the north street) puts the pair and the dome 54-63 px behind the panel, which is logged but not asserted. That is kr0's open item (b). Until kr0 rules, add a ceiling assert on the capture-heading overlap at today's value plus slack (for example 70 px) so a later grow cannot deepen it silently.
6. **Stale text.** The test comment at about :1260-1263 says "Slices A to C keep their stricter ... tests". `Fits(..., bool every, ...)` has an unused `every` parameter (step is always 1). The B pin's message still says "a shared builder change leaked into it". The TDD slice D bullet says "their stricter tests stay", but the grow-pass bullet supersedes it, so only the test comment needs fixing.
7. **Scope.** Slice D departs from plan item 5. The site moved from x 660-724, z 120-250 to x 640-830, z -80..110. The roof went from 54 to 81 and the machine from about 36 to 61.6. All of this rests on the orchestrator's relaxed K25, which is still "pending kr0". It is stated openly in s13 O3, the TDD and BOARD, so it is not silent, but kr0 should accept K25-relaxed before main treats these sizes as settled.
8. **Overlaps for later slices.** The water runs to z -120, south of the grid. When O4 (rail yard z -40..-200) gets an x range, it must clear x 600-640. The O3 portal-crane overlap is already noted.

## Determinism

No change under `Sim/`. The outskirts caps apply after `chStep`, so the hash stream is unmoved. The sky sectors are shader globals, with no keyword or variant. Nothing reads the clock.

## Hand-off

To the implementer/tech-artist: items 1, 3, 4 and 6 (docs and tests, no geometry), and item 5's ceiling assert. To kr0 via BOARD (the orchestrator): accept or reject relaxed K25, and with it items 2 and 7. Then the verifier: captures from the pad and spine for the uplink read (item 2).
