# Shootable hazard spots: city-planner review (2026-11-25)

For `design/plans/2026-11-25-shootable-hazards.md` sections 3 (Foundry, slice B) and 4 (Undercity, slice C), GDD-D206 (Proposed). Checked against `foundry.json` (lots, prims, kitPieces, relays, sites, hazards, doors, convoy pads), `undercity.json` (streets, plazas, lots, ramps, relays), `tools/maps/undercity_compose.py` (frontage lines, pavements, plazas), `Gen/RaidGen.cs` (avenue, deck pillars, east ramp, Route), `Gen/VaultSites.cs` (door rules), `Sim/RaidRelays.cs` (guard posts) and `Sim/RaidConvoyHazards.cs` (what each kind hits; slice A is already in the file). Read-only: no map or code edited. Coordinates are file metres; rects are `[x0, z0, x1, z1]` (x1, z1 exclusive) as `ext.hazards` writes them.

## What drives the corrections (newest problem first)

1. **The kind has to match who stands there.** Each relay posts 2 riot drones 6 m out, at angle `index x 1.3 + k x pi`, and a Police walker only from alert 3 (`RelayTune.WalkerFrom`). The Undercity is op 1 at alert 1, so its relay guards are **drones only**. Live and pour never touch a drone, and a drop crushes only the drones over its rect. Only a burst reaches drone guards. The plan's U3 (live, "serves the overpass relay's guards") could never hurt one. Fix: U3 stays a live floor on the relay's approach (for the ground units that follow pilots in), and U4 (burst) moves to the overpass relay for its drones. On the Foundry, H10 (pour) gets the same fix for relay smelter-yard: H15, a new burst at the yard gate.
2. **A burst prop explodes where it stands.** In the plan, four of the five burst props stand 8 to 18 m from their own disc centre: H9 10 m, H12 10 m (and inside the State building), H13 8 m, U1 18 m, U4 8 m. A gas cage or a bowser that blows up somewhere else reads as a bug. Rule for the lint: a burst's trigger is within 4 m of its disc centre in plan.
3. **H3 does nothing in an Uplink.** Its rect `148..184 x 104..128` is the Convoy return lane's dead-end west pocket. The pocket is walled at x 146-148 and z 128-130 (8 m Slate), so Uplink waves never path through it and pilots on the north run cannot see its floor. Only the stack top is visible. Keep H3 Convoy-only and replace it with H14, a drop on the north run itself. D206 (1) names "H3, H4 and H5", so the architect has to amend the Proposed row; the count stays 6.
4. **Triggers inside solids.** H12's trigger `181,1,56` is inside the weigh office (Slate box 168..184 x 48..58, h 7). U3's `323,4,488` is inside the deck pillar (x 322-324, z 488-490). U5's `438,16,280` is on the wrong side of the street: the west side at z 270-290 is the silo cluster (419..438 x 283..301) and open yard. The megablock face is the east one, `Retro_Bridged_Alley_Block_A` (lot 460..515 x 271..301).
5. **Undercity props that broke the street.** U1's cage at `110,387` stands in the row-3 north-south cross street (x 96..116, z 321..408): the "plaza" 100..120 x 385..403 is that street's mouth. U2's sign fell 6 to 22 m out from its wall. A sign drops at its own foot, so the rect now sits under the sign.
6. **Shared Convoy records carry solid cells** (only `missions` may change, or the Convoy pins move):
   - H4's rect holds the gantry leg (250..252 x 321..323) and 1 m of the thigh cradle (262..276 x 332..333).
   - H5's rect holds the gate pillar (184..188 x 313..316).
   - H7's rect holds the lane wall (196..212 x 78..80 and 196..198 x 78..84), and it sits 3 m from the gallery leg chunk at 214..216 x 92..94.

   The slice-B lint must exempt records that are also armed in the Convoy, or count walkable cells (85% or more), instead of failing them.
7. **Viewpoints.** H15 and U5 are best seen from their relay's spot (about 16 m), not from a Route vertex (U5 is about 80 m from the skybridge). The lint's line-of-sight check should accept relay spots as well as Route and site-entry points.
8. **Seed parts.** The east ramp's z and the street vault doors come from `AuthoredMap.MapSeed` 4, so there is one layout. No spot below depends on the east ramp: U3 and U4 stay west of x 350 and the ramp runs x 354..368. The implementer still runs `vaults` and `route` once and keeps every area and trigger 12 m from a door. The one likely conflict is U6 against a band-4 door on `PodTower_B`'s north face (472..483, z 224/225: exactly 20 m off the Route, so it is a legal door). If a door is there, move U6's transformer to the west kerb at `438,3,226` and keep the rect.

## Spot by spot

**Foundry Uplink.** Bands from `InBand`: band 1 is x < 115; band 2 is x 115..330 on the ground; wave 3 lands on floors 14 m or higher at x 148..340 (gantry roof, hall roofs, BridgeSpan); band 4 is x 330..430 on the ground.

| Id | Verdict |
| --- | --- |
| H3 | Not in the Uplink (problem 3). Convoy unchanged. |
| H4 | Keep. It sits just inside the plate yard's only ground door (Stone gap 256..272 at z 317..319), where relay plate-gantry's guards meet pilots. Wave 3 can land on the gantry roof (y 14) over it. The relay is 12 m clear. Watch: when `blocks` (258..270 x 325..331, h 4) is built, the door narrows to two 2 m slots plus the 6 m strip at z 319..325, so re-run the walk-to-every-relay test with the block placed. |
| H5 | Keep. It lies on the band-3 street (z 293..317) at the gap 176..184 that leads to relay smelter-yard, so it covers both the street and that approach. With the pool burning, 7 m of street stays free past the south pillar. |
| H9 | Keep the disc; move the cage onto it (problem 2). A cutting-gas cage on a skid in the scrap yard's corner, where the route turns north. It is 15 m clear of relay scrap-yard-deck and off the Convoy's branch B line (z 116). |
| H13 | Move (problem 2). Park the bowser north of the refuel gate's east pillar, along the Slate block's west face. That keeps it out of the gate gap (376..392), out of D9's mouth (389..395 x 330..338) and off the Convoy pod pad (372,335 r 6). The disc still covers the gate and the route's turn north; the extraction disc is 131 m away. |
| H14 (new) | It replaces H3. A skip hangs from a jib off the shed's west eave over the north run (band 2, wave 2) and drops straight down under the jib's tip. The rect is clear of the shed's drain trench (x 145..147), the booths (x 76..92) and the Convoy pod pad (138,210 r 10, 4 m off). No blocks, so the 58 m market street stays open. The jib is a view-only prim at y 20, so the Convoy truck on branch B (x 130) passes under it. |
| H15 (new) | A gas bottle cage outside the smelter yard's gate (the yard wall is x 154-156; the gap is z 324..336). This is where pilots and relay smelter-yard's drones fight. The disc reaches the east drone post (150,335) and stays 5 m clear of the relay. It can be seen through the Stone gap from the street at x 190..200, and from the relay. |

**Foundry Sabotage.** Sites from `ext.sites`; posts as listed.

| Id | Verdict |
| --- | --- |
| H7 | Keep (shared). It catches guards that rush pilots planting at legs 215 and 227. None of the three posts is inside it. Lint note in problem 6. |
| H10 | Sabotage only. Move the rect 1 m south: z 352 entered the Rust hall (92..132 x 352..392). Post (132,347) and the gate-to-chimney path are inside it, and the chimney (132..140 x 368..376) is 16 m off. |
| H11 | Move 2 m east to clear the support block (Stone 240..266 x 368..388, the support's chunk) by 4 m. Posts (272,375) and (280,397) are inside. Hang the load under a beam that runs from the block top (y 12) to the east wall (298..300). The trigger drops to y 11 so it can be seen through the tunnel from entry (345,395), under the tunnel roof at y 12. |
| H12 | Move the cage out of the weigh office onto its north wall and centre the disc on it. Posts (176,64) and (185,68) are inside, at 5.8 and 8.1 m. Build the cage 2 m deep (z 58..60) so the Convoy lane keeps 14 m clear. |

**Undercity Uplink.** Bands from `InBand`: band 1 is x < 153; band 2 is x 153..388 on the ground; wave 3 lands on the deck (y 14 or higher, x 318..398); band 4 is x 388..515 below y 20. Vault bands follow `VaultSites.BandOf`.

| Id | Verdict |
| --- | --- |
| U1 | Move across the street. A cooking-gas cage stands flush on the south face of `PodTower_A` (lot 100..110 x 433..443), on the north pavement, at the corner of the row-4 cross street (x 80..100). That is the first junction, 100 m from the insertion. The disc covers the north lane and the cross street's mouth. Band 1, no vaults. |
| U2 | The sign hangs on a 6 m bracket off the `Tokyo_03` corner shop's south face (lot 216..234 x 437..455), west of the alley (238). The sign is at y 13..19: over the pavement, not under 12 m over a lane (s14). The rect sits under it (north lane and pavement), leaving 13 m south of it. Relay slum-roof is 30 m off. Band 2, wave 2. |
| U3 | Move south to the relay's approach and onto the east pillar line, away from the QA snag at (321,458). The live floor lies between the insertion street and the relay, so ground units that follow pilots in cross it. The relay is 6 m clear. The rect sits between the pillar lines (inner faces 324 and 350) and is 26 m from both Deeper drops (313/337, 418). |
| U4 | Move from the west lane north of the street (it was off the Route, which turns south toward the east ramp's cross) to under the overpass, north of the relay. A State fuel bowser parked under a State relay. The disc reaches the north drone post (331.6,475.8) at 8.4 m and stays 4.3 m clear of the relay. It is 65 m from the Deeper drops. |
| U5 | Move the trigger to the megablock's west face (problem 4). Shift the rect 2 m east and 5 m north, so it covers the street where the guards and wave 4 fight the splicing pilot, and stays 5 m clear of relay megablocks (450,300). 4 m of street stays free on the west side. |
| U6 | Keep. A kerbside transformer kiosk on the open yard edge (460..472 x 215..271), beside the skybridge (z 195..215, underside 17 m). Ground units below the bridge and pilots coming back from the megablocks relay (the QA detour, south along this street) cross it. Run the vault CHECK in problem 8. |

## Corrected spot table (copy into `ext.hazards`)

| Id | Kind | Missions | Trigger (x,y,z) | Rects or disc | Prop (stand-in prim) |
| --- | --- | --- | --- | --- | --- |
| H3 | drop | convoy | as today | as today | unchanged; not uplink |
| H4 | drop | convoy,uplink | 264,11,327 | [248,321,272,333] | gantry plate (exists) |
| H5 | pour | convoy,uplink | 188,6,295 | [168,304,190,316] | gate ladle (exists) |
| H7 | pour | convoy,sabotage | 221,9,76 | [196,78,212,92] | east ladle (exists) |
| H9 | burst | uplink | 124,1,104 | disc 124,104,10 | cutting-gas cage on a skid: Rust box x 123..126, z 103..105, h 3 |
| H10 | pour | sabotage | 155,13,341 | [128,340,154,352] | ladle on the smelter-yard wall top (x 154..156, y 12..14) |
| H11 | drop | sabotage | 282,11,386 | [270,372,294,400] | plate load: Rust box x 280..284, y 10..12, z 384..388, under a view-only beam x 266..298, y 12..13, z 385..387 |
| H12 | burst | sabotage | 181,1,59 | disc 181,61,10 | gas cylinder cage flush on the weigh office's north wall: Rust box x 180..183, z 58..60, h 3 |
| H13 | burst | uplink | 392,1,324 | disc 392,324,10 | fuel bowser: Slate box x 390..394, z 320..328, h 3 |
| H14 | drop | uplink | 136,16,188 | [128,180,144,196] | skip: Rust box x 134..138, y 14..17, z 186..190, on a view-only jib x 136..150, y 20..21, z 187..189 off the shed's west eave |
| H15 | burst | uplink | 160,2,333 | disc 159,333,10 | gas bottle cage at the yard gate: Rust box x 159..162, z 331..334, h 3 |
| U1 | burst | uplink | 102,1,431 | disc 103,428,10 | cooking-gas cage flush on PodTower_A's south face: Rust box x 101..104, z 430..433, h 3 |
| U2 | drop | uplink | 230,14,431 | [222,416,242,432] | neon sign on a bracket: Slate box x 227..233, y 13..19, z 430..431, with a view-only bracket z 431..437 at y 18 |
| U3 | live | uplink | 349,3,457 | [326,444,348,464] | transformer strapped to the east deck pillar's west face: Slate box x 348..350, y 2..5, z 456..458 |
| U4 | burst | uplink | 338,1,484 | disc 336,483,10 | State fuel bowser under the overpass: Slate box x 336..340, z 480..488, h 3 |
| U5 | drop | uplink | 459,16,286 | [444,275,460,295] | billboard on the megablock's west face: Slate box x 459..460, y 12..20, z 280..292 |
| U6 | live | uplink | 462,3,226 | [440,216,460,236] | kerbside transformer kiosk: Slate box x 461..464, z 225..228, h 3 (fallback 438,3,226 if a vault door is on PodTower_B's north face) |

Counts: Foundry Uplink 6 (H4, H5, H9, H13, H14, H15). Sabotage 4: site 1 H7 and H12, site 2 H10, site 3 H11. Convoy 9 as today. Undercity Uplink 6: wave streets U1, U2, U6; overpass relay U3, U4; megablocks relay U5.

## Look and lore

- No proper nouns, so no lore ids are needed. Every stand-in is Slate or Rust. The tell lamp stays amber.
- No crew pink or cyan on the U2 sign or the U5 billboard. Use sodium orange for the slum sign, and a megacorp panel without real brands.
- The State bowsers (H13, U4) take gunmetal with yellow-black warning bands.
- Prop prims stand in every mission. H12 and H13 sit on the Convoy's working floors, so add a Convoy truck-path and pod-pad check for them.

## Hand-off

- **Architect:** amend D206 (1) for H3 → H14 and the new H15. Fold this table into plan sections 3 and 4. Add lint items 2, 6 and 7 to section 5.
- **Implementer:** before writing records, run `vaults` and `route` on the Undercity (MapSeed 4) and keep every area and trigger 12 m from a door. Confirm the relay order (slum-roof 0, overpass 1, megablocks 2), since the drone posts depend on it.
- **RAG queries still to run** (no shell here): `npm run lore:ask -- "Undercity street props power transformer gas bottles fuel bowser hanging sign"` and `npm run art:find -- "Undercity hazard props transformer tank neon sign"`.
