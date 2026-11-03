# Metro Lab expansion review, round 1 (reviewer, 2026-11-02)

Diff `d1898e6..0b64d8e` under `unity/Assets/MetroLab/`, checked against the BOARD.md plan "Metro Lab expansion", the implementer notes, the City planning bullet and `design/city-planning.md`. I read the code and did not run the tests. The range also holds the previous slice's round-2 commits (`56d1378`, `0bcd49a`, `9358faa`, `24208c5`). The City-site chunk golden was re-recorded there, before this plan, so it is not counted here.

**What holds.** Legacy is safe by construction. Every new system is gated on a Legacy-off flag. `Lines`, `Locals`, the lot widths, the tower and park chances and the filler cap all draw the same numbers as before (128 + 8 x [0..8], 16 to 40, 5, 4, 160 - 96 x cheb / half). `PlanHash` adds settings and uses only when `!IsLegacy`, and the goldens test exists. The layer cake numbers match the spec: highway 24, El 40, canyon leg 72 or 96, 1:4 grades (2 m per 8 m cell), 8 m pillars every 48 to 64 m, El pillars 4 m every 48 m, depot 128 x 192 at 40 with a 64 m shed, stairs within the 4 m macro step. Interchanges, highways, rail, metro, trams, zones, sites, blocks, types and spires each draw from their own `seed*1000003+id` stream; no Rng is keyed to a chunk. Plan arrays at Manhattan are about 1.8 MB.

## Findings, newest problem first

### High

**H1. The "one component" test passes by construction, and the El at bigger sizes is likely split.** `Gen/MetroNetworks.cs:87-95`, `:136`, `:310`; `Gen/MetroRail.cs:79`, `:302`; `Tests/MetroNetworkTests.cs:38`
- Every hub, ramp landing and stair landing links to one `Ground` node. Any line with a stair or ramp therefore joins the graph through the street, so test (2) cannot fail.
- Cross lines after Line 2 get a junction only inside Line 1's main run (`MetroRail.cs:79`). At District and Manhattan size, a cross line on the far side of the plaza meets no other El line. It reaches the network only by its stairs, which is the "stopping" kr0 asked us to remove.
- **Fix:** count components per mode with Ground and Landing links excluded: highways (legs, trunk, ramps) and El (lines, depot, junctions). Run it for Default, District and Manhattan. Then make it pass: either keep cross lines inside Line 1's span, or add an along-x El link past the plaza (for example Line 3, or a far-side line). The architect should pick which.

### Medium

**M1. Slum rooftop shacks and leaning stacks never draw.** `Gen/MetroBuildings.cs:373` sets cell roofs at `lot.Roof + 0/8/16`, but `Gen/MetroChunks.cs:98` and `Runtime/MetroMesh.cs:106` cap every cell at `lot.Roof`. Slums render as flat blocks.
- **Fix:** for typed lots, draw from `p.Roof[i]`, which is already El-capped. Add a test that some slum chunk column stands taller than its `lot.Roof`.

**M2. The factory and base placement rules are dropped quietly, and the test checks a rewritten map.** `Gen/MetroBuildings.cs:63-71` (`Fits` is only checked for `t < 80`), `Gen/MetroZones.cs:64-69` (Foundry tiles next to the core are relabelled Stacks), `Tests/MetroZoneTests.cs:53-58`
- A factory site can sit beside the core while the test still passes.
- "At least one base touches the core, and one faces a slum patch" is neither built nor tested: `Fits` only accepts d from core-64 to core+448 (`:106`).
- **Fix:** test the factory site footprints against core tiles (8 neighbours). Keep `d > 500` at every try and shrink the site instead. Add both base rules and their tests.

**M3. Two tests were loosened to fit (deviations 6 and 7).**
- `Tests/MetroZoneTests.cs:167-169` accepts campuses at half their minimum at 1536 m.
- `:84` skips the slum lower bound whenever `SlumShort` is set, which is 3 of the 10 Default seeds.
- Root cause: Default puts the 4 old district sites, 4 campuses and the core into 1536 m, with the sites placed first.
- **Fix (architect or kr0):** either set Default to `Districts = 2` and keep sites other than the base outside the 600 m ring, then restore the full checks; or write both relaxations into `design/city-planning.md` as accepted.

**M4. Type footprints are not enforced, so landmark silhouettes can disappear.**
- The Ministry is picked from any core lot (`Gen/MetroBuildings.cs:200`). The ziggurat steps (`:360`) give at most 160 m unless the lot is at least 7 cells wide, so the 240 to 416 m tower can be missing.
- The first HQ top-up has no size floor (`:218`).
- Hospitals accept 64 m lots, but the spec says 96 x 96 (`:210`). "Within 384 m of a ramp" is only a score.
- **Fix:** put the spec footprints into the predicates. Test that the Ministry is at least 48 m with a maximum cell roof of at least 240, and that HQs are at least 48 m.

**M5. The Manhattan runtime skyline is costly on the main thread and grows without limit.**
- `SkyChunk` builds up to 6 per frame on the main thread (`Runtime/MetroLabRunner.cs:183`). Each one scans every `p.Boxes` and `p.Discs` (`Runtime/MetroMesh.cs:122-137`); at Manhattan that is about 10^5 boxes.
- Built chunk skylines are never freed, so the array can hold up to 3456 meshes.
- A near tile turns off at once, while its chunk skylines arrive 6 per frame, so the city shows holes for a few seconds after a jump.
- Chunk fill scans all boxes the same way (`Gen/MetroChunks.cs:24`).
- `Regenerate` also builds 60 tiles that `PlanMs` does not count.
- **Fix:** bucket boxes and discs per 512 m tile once per plan, and use the buckets in the chunk fill and both skylines. Keep a tile on until its chunk skylines exist. Free chunk skylines beyond NearSky + 512. Log the total regenerate time.

**M6. Two size-budget checks are missing (deviation 11).** `SkyTriangles` is never summed (`MetroLabRunner.cs:138`, `:169`). Nothing measures skyline triangles at Manhattan (spec: 1.5 M or fewer), or live chunks against "Legacy + 10 percent". The note measured 92 live chunks but never measured Legacy.
- **Verifier:** measure Legacy, Default and Manhattan from the same camera, and report the skyline triangle counts.

**M7. The canyon redraw uses the plan Rng.** `Gen/MetroAreas.cs:174`. Goldens are safe (Legacy is off). But spec 6.1 gives each new system its own stream. As it is, toggling Legs or Highways in the panel changes the districts, arterials and every lot, which breaks side-by-side exploration.
- **Fix:** redraw from `Rng(seed*1000003 + HighwayId + 2)` and re-record the Default goldens.

### Low

- **L1.** Type cues are drawn at `lot.Roof`, not at the El-capped cell roof (`Gen/MetroBuildings.cs:469`, `:515`, `:524`). A police post under the El puts its mast through the deck. Use the capped roof.
- **L2.** The base gate test only measures along one axis to any arterial line (`Tests/MetroZoneTests.cs:184`). Measure from the gate to the nearest arterial cell or ramp landing.
- **L3.** Medical is never scored in the zone map (`Gen/MetroZones.cs:36-56`), so the Medical check in `Eligible` (`:208`) never fires. A patch can touch a hospital: the test (`:101`) only checks overlap. Make the hospital pick reject lots next to slum tiles.
- **L4.** Determinism on a future runtime:
  - `Cables` iterates the `Alleys` HashSet (`Gen/MetroBuildings.cs:574`).
  - `List.Sort` is unstable on equal keys (`Gen/MetroBuildings.cs:733`, `Gen/MetroRail.cs:215`, `Gen/MetroNetworks.cs:258`).
  - **Fix:** use a list and add coordinate tie-breaks.
- **L5.** Rng id ranges overlap:
  - Squares use `940000 + X0*7 + Z0` (`Gen/MetroBuildings.cs:560`), which runs into the factory, power, data and base blocks (950000 to 980000 + X0).
  - Site streams are keyed by `X0`.
  - **Fix:** key each by its index inside a reserved block.
- **L6.** El cells reserved `RRail` count as free for lots (`Gen/MetroPlan.cs:304`), and El pillars stand in lots (`Gen/MetroNetworks.cs:424`). Spec 6.4 says lots never claim a pillar cell.
  - The depot pillar grid ignores cell kind and alleys and doubles `Pillars()` (`Gen/MetroRail.cs:545-547`).
  - **Fix:** reserve pillar cells separately, or amend the spec.
- **L7.** The Manhattan cross-line test asserts `>= SizeX/1536 - 1` (`Tests/MetroNetworkTests.cs:375`). Assert the exact count, or flag the shortfall.
- **L8.** Panel problems:
  - Step sliders report a change when the value snaps back (`Runtime/MetroControlsPanel.cs:97-101`). Dragging within a step keeps resetting the debounce, then regenerates an identical plan. Compare after `Set`.
  - The "Areas" and "Types" headers appear twice.
  - The R key rerolls even when the seed is locked.
- **L9.** `WCore`, `WMedical` and `Alleys` do nothing (`Gen/MetroSettings.cs:28`, `:32`, `:69`). Wire them up or hide them.
- **L10.** The non-Legacy `PlanHash` does not mix in network nodes, zones or sites, so a topology change that moves no box goes undetected. Mix in `Net.Nodes` and `Zones`.

## The 10 (+1) deviations

| # | Verdict |
| --- | --- |
| 1 Far leg on the upper deck | Accept. The spec contradicts itself here; the city-planner should fix section 2. |
| 2 No tower portal | Accept for the lab. Note it as a visual gap. |
| 3 Blocked canyon leg left out | Accept, but tell kr0: on those seeds the avenue loses its 72/96 m span battle space. The spec's bend plus T fallback is better. |
| 4 2 interchanges at Manhattan | Accept. `ceil(L/3072)` is the rule; fix the "three" in the section 1 table. |
| 5 Stairs, not towers | Accept. |
| 6 Sites before districts, half footprints | Ordering accepted; half footprints not, see M3. |
| 7 SlumShort | Not accepted as is, see M3. |
| 8 Slum on Xenu backs | Accept. Watch the HQ count at Sprawl. |
| 9 Spires as props | Accept. |
| 10 One metro line, kiosks at 96 m | Accept. |
| 11 92 live chunks | Open, see M6. |

**Performance:** a 180 to 250 ms Manhattan plan is far inside the 1000 ms budget. The risk is in the runtime instead: M5's main-thread skyline work, and chunk fill scanning every box, which is the likely source of the 1.6 ms median and 22 ms max at Manhattan.

**Fun or scope:** no scope creep found. Line 3 is off by default, as planned. The 8 m alleys are exactly one mech wide, so watch them in the verifier's captures.

Counts: High 1, Medium 7, Low 10.
