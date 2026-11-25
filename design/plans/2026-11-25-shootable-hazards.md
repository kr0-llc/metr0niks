# Shootable hazards in every mission: plan (architect, 2026-11-25)

kr0 (2026-11-25): "I want hazards that players can activate or like shoot to help them defeat enemies." Thread "Add shootable hazards to every mission". Rules row: [GDD-D206](../../decisions/gdd-decisions.md) (Proposed; D201 to D205 are held by the casting hall plan, `design/plans/2026-11-24-foundry-casting-hall.md` section 6). Builds on GDD-D194 (3), D195 (2) and (12), D164, D165, D199. Ship-first behind Proposed values. Nothing here is built.

Every mission that exists today: op 1 Undercity Uplink; op 2 Foundry Belt Convoy, Sabotage (code `RaidKind.Strike`) and Uplink. Ops 3 to 6 are COMING SOON and out of scope.

## 1. What is there (read in code, 2026-11-25)

- `Sim/RaidConvoyHazards.cs`: `ConvoyHazardRec`, `ConvoyHazard`, `HazardKind { Pour, Drop, Burst, Live, Sweep }` (Burst and Live reserved, `fireHazard` treats them as a no-op drop), trip from this tick's `Shot`/`Heavy`/`BusterBlast` events and landing mortar shells (`Tune.HazTripHp` 40), tell `HazTell` 1.2 s, fire once, hashed only once one is tripped (`hazTripped`). `Disc` is parsed by Gen but never read by the sim.
- `Sim/RaidConvoyDoors.cs`: `ConvoyMapFor = FromAuthoredMap` returns null unless `Spec.Profile == FoundryBelt`; it keeps only records whose `missions` string contains `"convoy"`. `initConvoyMap()` runs only from `RaidConvoy.cs:110` (`initConvoy`), `updateConvoyHazards()` only from `RaidConvoy.cs:124`, `HashConvoyHazards` only from `HashConvoy` (`RaidConvoy.cs:743`). So Uplink and Sabotage raids never load, tick or hash a hazard.
- `Gen/Maps/FoundryMapMissions.Hazards`: accepts kinds pour, drop, sweep; `missions` defaults to `"convoy"`; `disc` (x, z, r) is read.
- `foundry.json` ext.hazards: H1, H2a, H2b, H3, H5, H4, H6, H7, H8 (9 records), all `"missions": "convoy"`. `undercity.json` has no `ext` block; it is rewritten by `tools/maps/undercity_compose.py`, which loads the file and dumps every key back, so an `ext` key added by the script survives a re-compose.
- Uplink and Sabotage raids already run `initHazards`/`updateHazards` (`RaidHazards.cs`, the Sabotage vats and chimney, charge-only per D164). Crew hazards are a separate list and stay so.
- A guard hit by anything alerts its site (`RaidGarrison.updateGarrisons`, cause 2), so a hazard kill at a Sabotage site already spends that site's quiet bonus. No new rule is needed for it; a test pins it.

## 2. Slice A: sim generalization, Burst and Live (implementer, then juicer)

Minimal renames: none in this slice. `ConvoyHazard`, `ConvoyHazardRec`, `ConvoyMap`, `SetConvoyMap`, `ConvoyHazardTells` keep their names (doc comments say they serve every raid kind); a rename pass waits until the Convoy thread releases its files, and only if kr0 wants it.

1. **Loader.** `FromAuthoredMap` reads the map of the raid's profile (`FoundryBelt` "foundry", `Undercity` "undercity", `Arena` none) and keeps a hazard when its `missions` list (comma-separated) names the raid's kind: `convoy`, `sabotage` (Strike) or `uplink`. Doors stay Convoy-only (returned only for a Convoy). Missing `missions` still reads `convoy`.
2. **Init, tick, hash for the other kinds, without touching `RaidConvoy.cs`.** Raid constructor, after `initHazards()`: `if (Spec.Kind != RaidKind.Convoy) initCrewHazards();` (the loader's hazards via `initConvoyHazards`). `RaidObjective.updateObjective`: `if (Spec.Kind != RaidKind.Convoy) updateConvoyHazards();` before the switch (the Convoy keeps its call and order inside `updateConvoy`, so no Convoy golden moves). Hash: `Raid.cs` after `HashStrike(ref h)`: `if (Truck == null) HashConvoyHazards(ref h);` (still nothing until a trip).
3. **Burst (D195 (2) numbers).** Centre: the record's `disc` (x, z) on the floor there plus 2 m; radius `disc` r (default `HazBurstR` 10). One tick. Every enemy (ground or drone, not a Part, not hosted) whose centre is within r in 3D takes `HazBurstCentre - (HazBurstCentre - HazBurstEdge) * d2 / r2` (300 to 150; squared distance, no square root, so deterministic and cheap), credited to the tripper, `HitKind.Collapse`. A mech within r takes `HazBurstMech * (1 - 0.5 * d2 / r2)` (40 to 20), no shove. Breaks no block.
4. **Live (D195 (2) numbers).** For `HazLiveTime` 6 s (or the record's `seconds`) the rects are live: every `PoolPulse` a ground enemy whose feet are within `HazLiveReachY` 0.5 m of the rect floor takes `HazLiveEnemyDps` 40/s, credited to the tripper, its EnemyHit tagged `B = LiveHitB` (-3, quiet like slag's -2); a grounded mech takes `HazLiveMechDps` 15/s (MechHit B 10) and `HazLiveHeat` +10 heat/s; drones and jetting mechs are untouched. State Live until it ends, then `HazardEnd`. No `SlagPool`, no `PoolStart` (the slag view must not draw it). Hashed: the live tick count.
5. **Gen.** `FoundryMapMissions.Hazards` accepts `burst` (needs `disc`, r 1 to 20) and `live` (needs rects). `WriteHazards` round-trips both.
6. **MissionTune.** Append `HazBurstR 10, HazBurstCentre 300, HazBurstEdge 150, HazBurstMech 40, HazLiveTime 6, HazLiveEnemyDps 40, HazLiveMechDps 15, HazLiveHeat 10, HazLiveReachY 0.5` (one line each in `MissionTuneTests.Defaults_MatchThePlan`).
7. **Dev.** `hazard` console lists and trips crew hazards in any raid kind (today's Convoy listing, by map id).
8. **Protocol** main + 1 at the push (`Net/HlBuild.cs`, pins). Goldens: Convoy pins must not move; any Foundry Uplink or Sabotage golden whose autopilot shoots through a trigger moves once (cause: hazards armed in more kinds) and is re-recorded in the .NET 8 tier.

Determinism: no random draw, no trig in the new code, integer rects and discs, squared distances, per-tick pulses on `FixedClock.Hz`; every peer reads the same map file; nothing hashed until a trip, as today.

## 3. Slice B: Foundry Uplink and Sabotage records (`foundry.json`, after slice A)

Coordinates are file metres (x, y, z; floor y 0). The Uplink route is `ext.level` route (32,0,66) to (130,0,92) to (130,0,305) to (384,0,305) to (384,0,350) to the terminal (512,0,352); bands along x at 115, 150, 330, 430; relays smelter-yard (144,0,335), scrap-yard-deck (100,9,96), plate-gantry (268,0,345); the extraction disc r 55 at (512,352). Sabotage sites from `ext.sites`. Every spot is marked **CHECK**: the implementer moves it up to 4 m to pass the lint (section 5) and notes the move here.

**Reused (only `missions` changes):**

| Id | Kind | Missions (new) | Why it fits |
| --- | --- | --- | --- |
| H3 | drop (stack, trigger 168,12,130, rect 148..184 x 104..128) | convoy,uplink | 18 m east of the route's north run at band 2/3; its `door` is ignored outside the Convoy |
| H4 | drop (gantry plate, trigger 264,11,327, rect 248..272 x 321..333) | convoy,uplink | between the band 3 street (z 305) and relay plate-gantry (268,345): the relay's guards and wave 3 |
| H5 | pour (ladle, trigger 188,6,295, rect 168..190 x 304..316) | convoy,uplink | lies on the Uplink route's band 3 street itself |
| H7 | pour (east ladle, trigger 221,9,76, rect 196..212 x 78..92) | convoy,sabotage | a ladle of its own (the rust prop at 220,8,76), not a vat: Sabotage site 1's gallery foot |

**Not reused:** H1 (its trigger is the hook over the gallery vat at 218,14,88; in a Sabotage that vat is a support's load and falls only with the charge, D164), H2a, H2b, H6, H8 (off the Uplink route and every site; H2b and H8 also move with the casting hall's slice e).

**New records (the kit thread adds a small prop prim at each trigger; the amber tell box is the stand-in until then):**

| Id | Kind | Missions | Trigger (x,y,z) | Area | Serves |
| --- | --- | --- | --- | --- | --- |
| H9 | burst (oxygen bottle cage) | uplink | 118,1,112 | disc 124,104 r 10 | the route's corner into the north run (band 1 to 2, wave 1 and 2); relay scrap-yard-deck 25 m off, outside the disc |
| H10 | pour (ladle on the smelter yard wall top, x 154..156, 12 m) | uplink,sabotage | 155,13,341 | rect 128..154 x 341..353 | relay smelter-yard's guards (relay 6 m south of the rect, outside it); Sabotage site 2 (stack yard) post (132,347) |
| H11 | drop (plate load on a girder) | sabotage | 280,16,386 | rect 268..292 x 372..400 | Sabotage site 3 posts (272,375) and (280,397); the support at (254,378) stays outside |
| H12 | burst (gas cylinder cage at the lane's south wall) | sabotage | 181,1,56 | disc 181,66 r 10 | Sabotage site 1 posts (176,64) and (185,68); on the Convoy lane, so never armed in a Convoy |
| H13 | burst (fuel bowser at the refuel yard) | uplink | 392,1,322 | disc 384,322 r 10 | the route's turn north at band 4 (wave 4); 131 m from the extraction disc |

Counts: Foundry Uplink 6 (H3, H4, H5, H9, H10, H13), Sabotage 4 with at least one per site (site 1: H7, H12; site 2: H10; site 3: H11), Convoy 9 as today.

## 4. Slice C: Undercity records and props (after slice A; independent of B)

From `undercity.json` and `RaidGen`: bands along x 153, 306, 388, 515; the insertion at (3,418) on the insertion street (z 408..428, 30 m wall to wall with its pavements z 403..433); the route runs east along it to (313,418), along the avenue (west lane x 306..320, deck x 320..354 at y 14, ramp x 354..368, east lane 368..388), up the ramp, along the deck to the spine (z 205), onto the podium (y 20) and to the terminal (672,20,262). Relays slum-roof (196,9,401), overpass (330,0,470), megablocks (450,0,300). Street vaults sit by rule (VaultSites: band 2 on the avenue's west kerb x 290..320, band 3 on the east lane 368..400, band 4 in the civic strip 400..515; their z comes from the map seed): **CHECK** each spot against the seed's vault doors (`vaults` dev listing) and the seed's ramp `cross` (`route`), and keep 12 m from a door.

| Id | Kind | Prop | Trigger | Area | Serves |
| --- | --- | --- | --- | --- | --- |
| U1 | burst | gas bottle cage at the back of the plaza (100..120, 385..403) | 110,2,387 | disc 110,405 r 10 | wave 1 on the insertion street (band 1) |
| U2 | drop | hanging neon sign on its bracket over the street (north kerb, west of the alley at x 238) | 230,12,432 | rect 220..244 x 410..426 | wave 2 on the insertion street (band 2); relay slum-roof 20 m south-west |
| U3 | live | transformer box strapped to a deck pillar (x 322..324, z 488) | 323,4,488 | rect 324..350 x 476..498 | relay overpass's guards (relay at z 470 stays outside) |
| U4 | burst | parked State fuel bowser on the avenue's west lane | 312,1,444 | disc 312,436 r 10 | the route's turn into the avenue (wave 3) |
| U5 | drop | billboard on the megablock face west of band 4's north-south street (x 440..460) | 438,16,280 | rect 442..458 x 270..290 | relay megablocks (450,300) and wave 4 |
| U6 | live | transformer on the east face of the north-south street south of the spine | 462,3,226 | rect 440..460 x 216..236 | wave 4 in the civic strip |

Nothing on the podium or in the Uplink's clear disc (no boss interplay in this plan). The implementer adds an `ext.hazards` block and one small prim per prop (Slate or Rust box, the stand-in) in `undercity_compose.py` beside the relays block, re-runs it, and checks only `ext` and the new prims changed in the diff.

## 5. Tests (one per rule; tier 1 `npm run simtest` unless noted)

- `HardlightCrewHazardTests` (new, Sim): loader keeps a record by its missions per kind (Uplink, Sabotage, Convoy on fixtures; the Convoy keeps today's 9 in order); an Uplink pilot's 40 damage on a trigger trips it, 1.2 s tell, then it fires once; enemy fire never trips it; a Sabotage guard hurt by a hazard alerts its site and the site pays no quiet bonus; a hazard next to a support never breaks it (D164); a raid with records and no trip hashes as the same raid without them.
- `HardlightHazardBurstLiveTests` (new, Sim): burst 300 at the centre, 150 at r, 0 past r; a mech at the centre 40, at r 20; a drone inside takes it; the kill is the tripper's. Live: 6 s, 40/s to a ground enemy, 15/s and +10 heat/s to a grounded mech, nothing to a jetting mech or a drone, `HazardEnd` once.
- `FoundryMapTests` (Gen): burst and live parse and round-trip; burst without a disc is refused.
- `FoundryMapLintTests` (Gen, slice B): every non-Convoy record's area is on walkable floor, outside the extraction disc, clear of every relay spot by 4 m (D199), of every Sabotage support's chunk and of the gallery's vats (D164); a record armed in a Convoy stays off the lane band (D194, as today); each trigger is in line of sight from a route or site entry point within 60 m.
- `UndercityMapHazardLintTests` (new, Gen, slice C): the same lint on the Undercity, plus 12 m from every vault door and outside the insertion disc.
- Convoy non-regression: `HardlightConvoyHazardTests`, `ConvoyHazardMap`, FoundryConvoyPair golden unchanged.
- Juicer: `HardlightCrewHazardFeelTests` (fast Unity tier, `npm run utest -- --changed`): tells built in an Uplink and a Sabotage raid; burst and live cues fire once.

## 6. Views (juicer; tech-artist for the Undercity props)

- Tells in every raid kind: a new `Runtime/MissionViews/CrewHazardView.cs` builds `ConvoyHazardTells` for a non-Convoy raid with hazards (bound beside `StrikeView` for a Sabotage and in the Uplink's view bind); the Convoy keeps its own.
- Burst: amber tell as today; on fire a fireball ring sized to the disc, a shock ring, debris, boom (Boom 0.6) and shake x falloff, 600 ms. Live: the footprint turns white-cyan, arcs crawl across the rect at 2 Hz (never over 2.5 Hz), a crackle loop while it lives, a fizz on `HazardEnd`; feet of enemies in it flash cyan.
- One Krew radio line the first time an armed hazard is in reach in an Uplink or Sabotage raid (lore-writer drafts it, `krew-comms.json`).
- Undercity stand-in props (gas cage, sign on bracket, transformer, fuel bowser) as kit-coloured boxes on the prims; art spec only if kr0 wants meshes (art never blocks this slice).
- Reduced effects as the Convoy hazards (FeelSettings).

## 7. Claims

| Slice | Role | Files |
| --- | --- | --- |
| A | implementer | `Sim/{RaidConvoyHazards,RaidConvoyDoors (FromAuthoredMap only),RaidObjective (one line),Raid (constructor and hash, one line each),MissionTune (append)}.cs`, `Gen/Maps/FoundryMapMissions.cs` (Hazards, WriteHazards), `Dev/DevConsole.Hazard.cs`, `Net/HlBuild.cs` (protocol, at push), `Tests/{HardlightCrewHazardTests,HardlightHazardBurstLiveTests}.cs` (new), `Gen/Tests/FoundryMapTests.cs` (hazard parse cases), `MissionTuneTests` and protocol pin lines, `design/prototypes/hardlight-tdd.md` section 4 lines |
| A | juicer | `Runtime/Feel/{ConvoyHazardTells,HazardFx}.cs`, `Runtime/MissionViews/CrewHazardView.cs` (new), `Runtime/MissionViews/StrikeView.cs` (bind line), the Uplink view bind line in `Runtime/HlGame.cs`, `Resources/Text/krew-comms.json` (one entry), `Runtime/Feel/Tests/HardlightCrewHazardFeelTests.cs` (new) |
| B | implementer (with the Foundry kit thread) | `Resources/Maps/foundry.json` (ext.hazards: missions on H3, H4, H5, H7; H9 to H13; one prop prim each), `Gen/Tests/FoundryMapLintTests.cs` (new cases), `Net/HlBuild.cs` (at push) |
| C | implementer | `tools/maps/undercity_compose.py` (ext.hazards and prop prims block), `Resources/Maps/undercity.json` (regenerated), `Gen/Tests/UndercityMapHazardLintTests.cs` (new), Undercity golden re-record, `Net/HlBuild.cs` (at push) |
| C | tech-artist | `Runtime/Dressing/Undercity/UndercityHazardProps.cs` (new) |

Conflicts: the Convoy round 2 row still lists `Sim/RaidConvoy{Doors,Hazards}.cs`, `HlEvents.cs` and `MissionTune.cs`; this plan never edits `RaidConvoy.cs` or `HlEvents.cs` (no new event) and only appends to `MissionTune.cs`; tell the Convoy thread before slice A lands (line-level, second to land rebases). `foundry.json` is also claimed by the casting hall's slice e (H2b, H8, D3): ext.hazards lines only, second to land rebases. Nobody holds `undercity_compose.py` today (Undercity look swarm: no stream holds files). Protocol: main + 1 at each sim push.

## 8. Order and the "Foundry only" cut

A (sim, kinds, loader) then B and C in parallel. If kr0 picks "Foundry only", ship A and B and park C; Live then has no record, so it can wait for C (drop items 4 and its tests from A, keep the enum). B and C are each shippable alone after A.

## 9. Player moment, fun criteria, specialists

- **Player moment:** the street itself fights for the Krew: you spot the amber lamp over the wave's path, wait for the pack to bunch on it, and one burst wipes it.
- **Fun criteria (game-feel):** a solo ace on an Uplink fires at least 3 of the map's 6 without being told; hazard kills are 10 to 30% of an Uplink's wave kills and at least one Sabotage site is opened with one; every Uplink trigger is visible from the route at least 3 s before the wave reaches its area; at least 1.0 s of tell; no hazard takes a pilot from full armour; the Uplink run's length moves by under 10%.
- **Specialists:** game-feel (plan now, build after B), exploit-hunter (plan now: kill-pay farming, the quiet bonus, a partner firing a drop or a burst on a splicing pilot in co-op, a burst on a relay's guards from outside their range), city-planner (the spots of B and C before they are written).
- RAG queries still to run (no shell here): `npm run lore:ask -- "Undercity street props power transformer gas bottles fuel bowser hanging sign"`, `npm run art:find -- "Undercity hazard props transformer tank neon sign"`.
