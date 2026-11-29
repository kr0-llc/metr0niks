# Shootable hazards in every mission: plan (architect, 2026-11-25)

kr0 (2026-11-25): "I want hazards that players can activate or like shoot to help them defeat enemies." Thread "Add shootable hazards to every mission". Rules row: [GDD-D206](../../decisions/gdd-decisions.md) (Proposed; D201 to D205 are held by the casting hall plan, `design/plans/2026-11-24-foundry-casting-hall.md` section 6). Builds on GDD-D194 (3), D195 (2) and (12), D164, D165, D199. Ship-first behind Proposed values. Nothing here is built.

Every mission that exists today: op 1 Undercity Uplink; op 2 Foundry Belt Convoy, Sabotage (code `RaidKind.Strike`) and Uplink. Ops 3 to 6 are COMING SOON and out of scope.

**Specialist fold (2026-11-29).** Reports: game-feel `feedback/synthetic/game-feel/2026-11-25-shootable-hazards-plan.md` (concerns, GF-1 to GF-12), exploit-hunter `feedback/synthetic/exploit-hunter/2026-11-25-shootable-hazards-plan.md` (concerns, EX-1 to EX-7, no farm), city-planner `feedback/synthetic/city-planner/2026-11-25-shootable-hazard-spots.md` (corrected spot table). Decided and already sent to the slice A implementer (ship-first): GF-2, GF-5, GF-7, EX-1, EX-2, EX-3 (no shove), EX-5, EX-7 (section 2). Folded into B and C: the corrected tables, GF-1/EX-4, GF-6, EX-1/2/3 lint (sections 3 to 5). Juicer: GF-4, GF-7, GF-8, GF-10, EX-6 (section 6). Open for kr0: section 10.

## 1. What is there (read in code, 2026-11-25)

- `Sim/RaidConvoyHazards.cs`: `ConvoyHazardRec`, `ConvoyHazard`, `HazardKind { Pour, Drop, Burst, Live, Sweep }` (Burst and Live reserved, `fireHazard` treats them as a no-op drop), trip from this tick's `Shot`/`Heavy`/`BusterBlast` events and landing mortar shells (`Tune.HazTripHp` 40), tell `HazTell` 1.2 s, fire once, hashed only once one is tripped (`hazTripped`). `Disc` is parsed by Gen but never read by the sim.
- `Sim/RaidConvoyDoors.cs`: `ConvoyMapFor = FromAuthoredMap` returns null unless `Spec.Profile == FoundryBelt`; it keeps only records whose `missions` string contains `"convoy"`. `initConvoyMap()` runs only from `RaidConvoy.cs:110` (`initConvoy`), `updateConvoyHazards()` only from `RaidConvoy.cs:124`, `HashConvoyHazards` only from `HashConvoy` (`RaidConvoy.cs:743`). So Uplink and Sabotage raids never load, tick or hash a hazard.
- `Gen/Maps/FoundryMapMissions.Hazards`: accepts kinds pour, drop, sweep; `missions` defaults to `"convoy"`; `disc` (x, z, r) is read.
- `foundry.json` ext.hazards: H1, H2a, H2b, H3, H5, H4, H6, H7, H8 (9 records), all `"missions": "convoy"`. `undercity.json` has no `ext` block; it is rewritten by `tools/maps/undercity_compose.py`, which loads the file and dumps every key back, so an `ext` key added by the script survives a re-compose.
- Uplink and Sabotage raids already run `initHazards`/`updateHazards` (`RaidHazards.cs`, the Sabotage vats and chimney, charge-only per D164). Crew hazards are a separate list and stay so.
- A guard hit by anything alerts its site (`RaidGarrison.updateGarrisons`, cause 2), so a hazard kill at a Sabotage site already spends that site's quiet bonus. No new rule is needed for it; a test pins it.
- Relay guards (`RaidRelays.cs`): 2 riot drones hovering 8 m up on posts 6 m out (angle `index x 1.3 + k x pi`); a Police walker joins only from alert 3 (`RelayTune.WalkerFrom`); posts appear once a mech is within 60 m. The Undercity (alert 1) and the Foundry Uplink (alert 2) relays are guarded by drones only, which pour and live never touch (GF-1, EX-4).

## 2. Slice A: sim generalization, Burst and Live (implementer, then juicer)

Minimal renames: none in this slice. `ConvoyHazard`, `ConvoyHazardRec`, `ConvoyMap`, `SetConvoyMap`, `ConvoyHazardTells` keep their names (doc comments say they serve every raid kind); a rename pass waits until the Convoy thread releases its files, and only if kr0 wants it.

1. **Loader.** `FromAuthoredMap` reads the map of the raid's profile (`FoundryBelt` "foundry", `Undercity` "undercity", `Arena` none) and keeps a hazard when its `missions` list (comma-separated) names the raid's kind: `convoy`, `sabotage` (Strike) or `uplink`. Doors stay Convoy-only (returned only for a Convoy). Missing `missions` still reads `convoy`.
2. **Init, tick, hash for the other kinds, without touching `RaidConvoy.cs`.** Raid constructor, after `initHazards()`: `if (Spec.Kind != RaidKind.Convoy) initCrewHazards();` (the loader's hazards via `initConvoyHazards`). `RaidObjective.updateObjective`: `if (Spec.Kind != RaidKind.Convoy) updateConvoyHazards();` before the switch (the Convoy keeps its call and order inside `updateConvoy`, so no Convoy golden moves). Hash: `Raid.cs` after `HashStrike(ref h)`: `if (Truck == null) HashConvoyHazards(ref h);` (still nothing until a trip).
3. **Burst (D195 (2) numbers).** Centre: the record's `disc` (x, z) on the floor there plus 2 m; radius `disc` r (default `HazBurstR` 10). One tick. Every enemy (ground or drone) whose centre is within r in 3D takes `HazBurstCentre - (HazBurstCentre - HazBurstEdge) * d2 / r2` (300 to 150; squared distance, no square root, so deterministic and cheap), `HitKind.Collapse`. A mech within r takes `HazBurstMech * (1 - 0.5 * d2 / r2)` (40 to 20), no shove. Breaks no block. **Floor band (EX-7, decided):** a ground body counts only when its feet are in the disc floor's band, so a burst never hits through a roof or into a deck above or a street below.
4. **Live (D195 (2) numbers).** For `HazLiveTime` 6 s (or the record's `seconds`) the rects are live: every `PoolPulse` a ground enemy whose feet are within `HazLiveReachY` 0.5 m of the rect floor takes `HazLiveEnemyDps` 40/s, its EnemyHit tagged `B = LiveHitB` (-3, quiet like slag's -2); a grounded mech takes `HazLiveMechDps` 15/s (MechHit B 10) and `HazLiveHeat` +10 heat/s; drones and jetting mechs are untouched. State Live until it ends, then `HazardEnd`. No `SlagPool`, no `PoolStart` (the slag view must not draw it). Hashed: the live tick count.
5. **Shared rules for every crew hazard kind (decided, sent to the implementer, ship-first):**
   - **Trip window (GF-5).** Trigger damage counts only within `HazTripWindow` 1.5 s: 40 inside the window trips it, older hits fall out, so chip damage from a fight sweeping past never spends it.
   - **Kill credit (EX-5, GF-7).** Kills go to the pilot who did the most trigger damage in the window (ties to the lower pilot index), not the one whose hit crossed 40. Crew pour kills go to that tripper too (today a pour credits the enemy's last hitter, `RaidHazards.cs:219`).
   - **Pour on State enemies (GF-2).** `HazPourEnemyMul` (default 2 on main, D195 (12)) applies to every crew pour in every raid kind; the Sabotage vat pools (charge-fired, D164) keep x1.
   - **Kill count** on `HazardEnd` (the view's "xN").
   - **Bosses (EX-1).** A boss takes `HazBossMul` 0.25 of a hazard hit and never `BossWeakMul`; every kind skips Parts and hosted units (Live copies `burns()`'s filter), so no hazard breaks a Warden leg.
   - **Drop-ins (EX-2).** Every kind (burst, live, drop, sweep, pour) skips `e.Dropping`.
   - **Holds (EX-3).** A mech holding E (splice, plant, vault, terminal) takes no shove from a crew hazard (damage still applies).
6. **Gen.** `FoundryMapMissions.Hazards` accepts `burst` (needs `disc`, r 1 to 20) and `live` (needs rects). `WriteHazards` round-trips both.
7. **MissionTune.** Append `HazBurstR 10, HazBurstCentre 300, HazBurstEdge 150, HazBurstMech 40, HazLiveTime 6, HazLiveEnemyDps 40, HazLiveMechDps 15, HazLiveHeat 10, HazLiveReachY 0.5, HazTripWindow 1.5, HazBossMul 0.25` (one line each in `MissionTuneTests.Defaults_MatchThePlan`).
8. **Dev.** `hazard` console lists and trips crew hazards in any raid kind (today's Convoy listing, by map id).
9. **Protocol** main + 1 at the push (`Net/HlBuild.cs`, pins). Goldens: the trip window and kill credit apply to the Convoy too, so any Convoy golden whose autopilot trips a hazard by chip damage moves once (cause: GF-5 window) and is re-recorded with the cause named; any Foundry Uplink or Sabotage golden whose autopilot shoots through a trigger moves once (cause: hazards armed in more kinds).

Determinism: no random draw, no trig in the new code, integer rects and discs, squared distances, per-tick pulses on `FixedClock.Hz`, the trip window as a tick count; every peer reads the same map file; nothing hashed until a trip, as today.

## 3. Slice B: Foundry Uplink and Sabotage records (`foundry.json`, after slice A)

Coordinates are file metres (x, y, z; floor y 0); rects `[x0, z0, x1, z1]` (x1, z1 exclusive) as `ext.hazards` writes them. The Uplink route is `ext.level` route (32,0,66) to (130,0,92) to (130,0,305) to (384,0,305) to (384,0,350) to the terminal (512,0,352); bands along x at 115, 150, 330, 430; relays smelter-yard (144,0,335), scrap-yard-deck (100,9,96), plate-gantry (268,0,345); the extraction disc r 55 at (512,352). Sabotage sites from `ext.sites`. Table from the city-planner (2026-11-25); the implementer may still move a spot up to 4 m to pass the lint (section 5) and notes the move here.

| Id | Kind | Missions | Trigger (x,y,z) | Rects or disc | Prop (stand-in prim) | Serves |
| --- | --- | --- | --- | --- | --- | --- |
| H3 | drop | convoy | as today | as today | unchanged | Convoy only: its rect is the return lane's walled west pocket, which Uplink waves never path through |
| H4 | drop | convoy,uplink | 264,11,327 | [248,321,272,333] | gantry plate (exists) | the plate yard's only ground door, relay plate-gantry's guards, wave 3 on the gantry roof; re-run the walk-to-every-relay test once `blocks` is built |
| H5 | pour | convoy,uplink | 188,6,295 | [168,304,190,316] | gate ladle (exists) | the band 3 street and the gap to relay smelter-yard (walkers and wave 4 ground units) |
| H7 | pour | convoy,sabotage | 221,9,76 | [196,78,212,92] | east ladle (exists) | Sabotage site 1: guards rushing pilots planting at legs 215 and 227 |
| H9 | burst | uplink | 124,1,104 | disc 124,104,10 | cutting-gas cage on a skid: Rust box x 123..126, z 103..105, h 3 | the route's corner into the north run (wave 1 and 2); 15 m clear of relay scrap-yard-deck |
| H10 | pour | sabotage | 155,13,341 | [128,340,154,352] | ladle on the smelter-yard wall top (x 154..156, y 12..14) | Sabotage site 2 post (132,347) and the gate-to-chimney path |
| H11 | drop | sabotage | 282,11,386 | [270,372,294,400] | plate load: Rust box x 280..284, y 10..12, z 384..388, under a view-only beam x 266..298, y 12..13, z 385..387 | Sabotage site 3 posts (272,375), (280,397); 4 m clear of the support chunk; seen through the tunnel from entry (345,395) |
| H12 | burst | sabotage | 181,1,59 | disc 181,61,10 | gas cylinder cage flush on the weigh office's north wall: Rust box x 180..183, z 58..60, h 3 | Sabotage site 1 posts (176,64), (185,68); on the Convoy lane, never armed in a Convoy; 14 m of lane stays clear |
| H13 | burst | uplink | 392,1,324 | disc 392,324,10 | fuel bowser: Slate box x 390..394, z 320..328, h 3, gunmetal with yellow-black bands | the refuel gate and the route's turn north (wave 4); out of the gate gap, D9's mouth and the pod pad; 131 m from extraction |
| H14 | drop | uplink | 136,16,188 | [128,180,144,196] | skip: Rust box x 134..138, y 14..17, z 186..190, on a view-only jib x 136..150, y 20..21, z 187..189 off the shed's west eave | the north run (band 2, wave 2); replaces H3; the Convoy truck on branch B passes under the jib |
| H15 | burst | uplink | 160,2,333 | disc 159,333,10 | gas bottle cage at the yard gate: Rust box x 159..162, z 331..334, h 3 | relay smelter-yard's drones (east post 150,335 inside), 5 m clear of the relay; seen through the Stone gap from x 190..200 and from the relay |

**Not armed outside the Convoy:** H1 (the gallery vat's hook; in a Sabotage that vat is a support's load and falls only with the charge, D164), H2a, H2b, H3, H6, H8 (H2b and H8 also move with the casting hall's slice e).

Counts: Foundry Uplink 6 (H4, H5, H9, H13, H14, H15), relay guards served by H4 (drop) and H15 (burst); Sabotage 4 (site 1: H7, H12; site 2: H10; site 3: H11); Convoy 9 as today. **GF-11 check:** if the kind lint (section 5) finds site 2's posted roster drone-heavy, H10 cannot serve it: the implementer flags it here and the architect adds a burst or a drop at site 2 rather than shipping a pour alone. H12 and H13 sit on the Convoy's working floors: their prims get a Convoy truck-path and pod-pad check.

**Gate (GF-12):** slice B ships only after a playtester pass that aims at the triggers by hand (Foundry Uplink solo and a Sabotage), with captures of each new trigger from the route (GF-6) and the camera pitch checked on the raised triggers (H10, H11, H14); then game-feel runs in build mode.

## 4. Slice C: Undercity records and props (after slice A; independent of B)

From `undercity.json` and `RaidGen`: bands along x 153, 306, 388, 515; the insertion at (3,418) on the insertion street (z 408..428, 30 m wall to wall with its pavements z 403..433); the route runs east along it to (313,418), along the avenue (west lane x 306..320, deck x 320..354 at y 14, ramp x 354..368, east lane 368..388), up the ramp, along the deck to the spine (z 205), onto the podium (y 20) and to the terminal (672,20,262). Relays slum-roof (196,9,401), overpass (330,0,470), megablocks (450,0,300); alert 1, so every relay guard is a drone. The seed is `AuthoredMap.MapSeed` 4 (one layout). Before writing records the implementer runs `vaults` and `route` once, keeps every area and trigger 12 m from a vault door, and confirms the relay order (slum-roof 0, overpass 1, megablocks 2), since the drone posts depend on it. Table from the city-planner (2026-11-25).

| Id | Kind | Missions | Trigger (x,y,z) | Rects or disc | Prop (stand-in prim) | Serves |
| --- | --- | --- | --- | --- | --- | --- |
| U1 | burst | uplink | 102,1,431 | disc 103,428,10 | cooking-gas cage flush on PodTower_A's south face: Rust box x 101..104, z 430..433, h 3 | the first junction, 100 m from the insertion: the north lane and the row-4 cross street's mouth (wave 1, band 1); the First Light teaching spot (GF-10) |
| U2 | drop | uplink | 230,14,431 | [222,416,242,432] | neon sign on a bracket: Slate box x 227..233, y 13..19, z 430..431, view-only bracket z 431..437 at y 18, sodium orange | wave 2 on the insertion street (band 2); the rect sits under the sign; relay slum-roof 30 m off |
| U3 | live | uplink | 349,3,457 | [326,444,348,464] | transformer strapped to the east deck pillar's west face: Slate box x 348..350, y 2..5, z 456..458 | the ground units that follow pilots along the overpass relay's approach (not its drones); relay 6 m clear |
| U4 | burst | uplink | 338,1,484 | disc 336,483,10 | State fuel bowser under the overpass: Slate box x 336..340, z 480..488, h 3, gunmetal with yellow-black bands | relay overpass's drones (north post 331.6,475.8 at 8.4 m); 4.3 m clear of the relay; 65 m from the Deeper drops |
| U5 | drop | uplink | 459,16,286 | [444,275,460,295] | billboard on the megablock's west face: Slate box x 459..460, y 12..20, z 280..292, no real brands | relay megablocks' guards and wave 4 against the splicing pilot; 5 m clear of the relay; seen from the relay spot |
| U6 | live | uplink | 462,3,226 | [440,216,460,236] | kerbside transformer kiosk: Slate box x 461..464, z 225..228, h 3 (fallback 438,3,226 if a vault door is on PodTower_B's north face) | wave 4 ground units under the skybridge and pilots coming back from the megablocks relay |

Counts: Undercity Uplink 6: wave streets U1, U2, U6; overpass relay U3 (approach), U4 (drones); megablocks relay U5. Nothing on the podium or in the Uplink's clear disc. The implementer adds an `ext.hazards` block and one small prim per prop in `undercity_compose.py` beside the relays block, re-runs it, and checks only `ext` and the new prims changed in the diff.

## 5. Tests (one per rule; tier 1 `npm run simtest` unless noted)

- `HardlightCrewHazardTests` (new, Sim): loader keeps a record by its missions per kind (Uplink, Sabotage, Convoy on fixtures; the Convoy keeps today's 9 in order); an Uplink pilot's 40 damage on a trigger trips it, 1.2 s tell, then it fires once; enemy fire never trips it; **39, a 2 s pause, then 39 more does not trip; 40 within 1.5 s does** (GF-5); **two pilots 25 and 20: the 25 pilot gets every kill** (EX-5); **a crew pour's kill goes to the tripper, not the enemy's last hitter** (GF-7); **a crew pour does `HazPourEnemyMul` x to State enemies, a Sabotage vat pool x1** (GF-2); **`HazardEnd` carries the kill count**; **an enemy still dropping in is untouched by every kind** (EX-2); **a mech holding E is not shoved by a drop or sweep and still takes the damage** (EX-3); a Sabotage guard hurt by a hazard alerts its site and the site pays no quiet bonus, **including a burst that kills every guard in one tick and a Live kill, with the call order (`updateObjective` before `updateGarrisons`) pinned** (EX-6); a hazard next to a support never breaks it (D164); a raid with records and no trip hashes as the same raid without them.
- `HardlightHazardBurstLiveTests` (new, Sim): burst 300 at the centre, 150 at r, 0 past r; a mech at the centre 40, at r 20; a drone inside takes it; the kill is the tripper's; **a body on a roof or deck over the disc and one on a street below take nothing (floor band, EX-7)**; **a boss in its core window takes `HazBossMul` 0.25 with no `BossWeakMul` and stays above 80% (EX-1)**; **no kind damages a Part or a hosted unit (a Warden leg)**; **a mech at a burst's centre leaves the disc within the 1.2 s tell only with a dash (GF-8)**. Live: 6 s, 40/s to a ground enemy, 15/s and +10 heat/s to a grounded mech, nothing to a jetting mech or a drone, `HazardEnd` once.
- `FoundryMapTests` (Gen): burst and live parse and round-trip; burst without a disc is refused.
- `FoundryMapLintTests` (Gen, slice B) and `UndercityMapHazardLintTests` (new, Gen, slice C), the same rules on each map (the Undercity adds 12 m from every vault door and outside the insertion disc):
  - **Area on walkable floor:** a record also armed in the Convoy (H4, H5, H7) counts walkable cells (85% or more) instead of failing on its solid cells (the gantry leg, the gate pillar, the lane wall); every other record is fully walkable.
  - **Kind matches its targets (GF-1, EX-4):** a hazard that serves a relay's guards is a burst or a drop; pour and live serve only ground rosters (Sabotage walker posts, ground waves, an approach). Each record names what it serves (the relay, a site, a wave band) in a lint fixture.
  - **A relay hazard can hit a posted guard at alert 1:** for each relay hazard, a sim fixture posts the relay's guards at alert 1 and checks at least one post lies in the burst's sphere or under the drop's rect.
  - **Burst trigger within 4 m of its disc centre** in plan (a bottle blows up where it stands).
  - **Line of sight (GF-6):** a ray from gun height reaches the trigger box first (no solid before it) from 2 or more points 20 to 60 m out, chosen from Route vertices, the route segments between them, site entry points and relay spots.
  - **Hold-ring clearance (EX-3):** an area stays clear of relay Reach 4 + mech radius + 2 m round every relay spot, PlantR + 2 m from each support leg's footprint, the vault door hold, and the terminal; a drop or sweep adds its 8 m shove to that clearance. (Replaces the old flat 4 m from a relay spot.)
  - **Drop-ins (EX-2):** an area stays 15 m from every wave drop-in anchor and from the response pick ring.
  - **Bosses (EX-1):** an area stays 20 m from every band 3 deck span on a DeckJuggernaut map and from the Warden's arena; outside the extraction disc.
  - **D164:** clear of every Sabotage support's chunk and of the gallery's vats; a record armed in a Convoy stays off the lane band (D194, as today).
- Convoy non-regression: `HardlightConvoyHazardTests`, `ConvoyHazardMap`; the FoundryConvoyPair golden moves only for the trip window (named cause) or not at all.
- Juicer: `HardlightCrewHazardFeelTests` (fast Unity tier, `npm run utest -- --changed`): tells built in an Uplink and a Sabotage raid; burst and live cues fire once; the kill tag shows "xN" for every kind; the Netsight icon greys when spent; the in-area warning shows only on the mech standing in a tripped area.

## 6. Views (juicer; tech-artist for the Undercity props)

- Tells in every raid kind: a new `Runtime/MissionViews/CrewHazardView.cs` builds `ConvoyHazardTells` for a non-Convoy raid with hazards (bound beside `StrikeView` for a Sabotage and in the Uplink's view bind); the Convoy keeps its own.
- Burst: amber tell as today; on fire a fireball ring sized to the disc, a shock ring, debris, boom (Boom 0.6) and shake x falloff, 600 ms. Live: the footprint turns white-cyan, arcs crawl across the rect at 2 Hz (never over 2.5 Hz), a crackle loop while it lives, a fizz on `HazardEnd`; feet of enemies in it flash cyan.
- **Netsight (GF-4):** armed hazards show on the Netsight map as amber icons with their area drawn; spent ones grey out. The Decoy and Blackout cursor previews flag when they overlap an armed hazard's area. Views only.
- **Kill tag (GF-7):** "xN" from `HazardEnd`'s kill count for every kind (burst, pour, live, drop, sweep; drop keeps its CRUSHED wording), in the tripper's colour; a short hold on a burst with 2 or more kills.
- **Personal warning (GF-8):** while my mech stands in a tripped hazard's area during its tell, a local HUD chip and a sting on my client only (a partner's trip can come from behind).
- **Sabotage tell (EX-6):** a tripped hazard at a Sabotage site shows "alerts site N" on its tell, so a partner sees the quiet bonus is about to go.
- **Radio (GF-10):** one Krew radio line in First Light (and the first Uplink or Sabotage of op 2) when 2 or more enemies first stand in an armed hazard's area, not when it is merely in reach (lore-writer drafts it, `krew-comms.json`).
- Undercity stand-in props (gas cage, sign on bracket, transformer, fuel bowser) as kit-coloured boxes on the prims: Slate or Rust, no crew pink or cyan on the sign or billboard, State bowsers gunmetal with yellow-black bands; art spec only if kr0 wants meshes (art never blocks this slice).
- Reduced effects as the Convoy hazards (FeelSettings).

## 7. Claims

| Slice | Role | Files |
| --- | --- | --- |
| A | implementer | `Sim/{RaidConvoyHazards,RaidConvoyDoors (FromAuthoredMap only),RaidObjective (one line),Raid (constructor and hash, one line each),MissionTune (append)}.cs`, `Sim/RaidHazards.cs` (crew pour credit and mul only), `Gen/Maps/FoundryMapMissions.cs` (Hazards, WriteHazards), `Dev/DevConsole.Hazard.cs`, `Net/HlBuild.cs` (protocol, at push), `Tests/{HardlightCrewHazardTests,HardlightHazardBurstLiveTests}.cs` (new), `Gen/Tests/FoundryMapTests.cs` (hazard parse cases), `MissionTuneTests` and protocol pin lines, `design/prototypes/hardlight-tdd.md` section 4 lines |
| A | juicer | `Runtime/Feel/{ConvoyHazardTells,HazardFx}.cs`, `Runtime/MissionViews/CrewHazardView.cs` (new), `Runtime/MissionViews/StrikeView.cs` (bind line), the Uplink view bind line in `Runtime/HlGame.cs`, the Netsight hazard layer and the Decoy/Blackout overlap flag (Netsight map view files, named on BOARD.md when claimed), the in-area HUD chip, `Resources/Text/krew-comms.json` (one entry), `Runtime/Feel/Tests/HardlightCrewHazardFeelTests.cs` (new) |
| B | implementer (with the Foundry kit thread) | `Resources/Maps/foundry.json` (ext.hazards: missions on H4, H5, H7; H9 to H15; one prop prim each), `Gen/Tests/FoundryMapLintTests.cs` (new cases), `Net/HlBuild.cs` (at push) |
| C | implementer | `tools/maps/undercity_compose.py` (ext.hazards and prop prims block), `Resources/Maps/undercity.json` (regenerated), `Gen/Tests/UndercityMapHazardLintTests.cs` (new), Undercity golden re-record, `Net/HlBuild.cs` (at push) |
| C | tech-artist | `Runtime/Dressing/Undercity/UndercityHazardProps.cs` (new) |

Conflicts: the Convoy round 2 row still lists `Sim/RaidConvoy{Doors,Hazards}.cs`, `HlEvents.cs` and `MissionTune.cs`; this plan never edits `RaidConvoy.cs` or `HlEvents.cs` (no new event; the kill count rides on `HazardEnd`'s existing fields) and only appends to `MissionTune.cs`; tell the Convoy thread before slice A lands (line-level, second to land rebases). `foundry.json` is also claimed by the casting hall's slice e (H2b, H8, D3): ext.hazards lines only, second to land rebases. Nobody holds `undercity_compose.py` today (Undercity look swarm: no stream holds files). Protocol: main + 1 at each sim push.

## 8. Order and the "Foundry only" cut

A (sim, kinds, loader) then B and C in parallel. If kr0 picks "Foundry only", ship A and B and park C; Live then has no record, so it can wait for C (drop item 4 and its tests from A, keep the enum). B and C are each shippable alone after A. B ships after its playtester gate (section 3).

## 9. Player moment, fun criteria, specialists

- **Player moment:** the street itself fights for the Krew: you spot the amber lamp over the wave's path, pull the pack onto it (a Decoy dropped on the area, a Blackout on a crowd standing in it, or kiting the walkers across a drop's rect), and one shot wipes it, with the count in your colour.
- **Fun criteria (game-feel):** a solo ace on an Uplink fires at least 3 of the map's 6 without being told; at least one lure combo (Decoy on an area, Blackout on a crowd in one, or a kite across a drop) lands in a hand-played Uplink; hazard kills are 10 to 30% of an Uplink's wave kills and at least one Sabotage site is opened with one; every Uplink trigger is visible from the route at least 3 s before the wave reaches its area; at least 1.0 s of tell; stray trips at most 1 a run; no hazard takes a pilot from full armour; the Uplink run's length moves by under 10%.
- **Specialists:** game-feel (plan done 2026-11-25, concerns; build mode after B, with captures and the hand-played pass), exploit-hunter (plan done, concerns, no farm; re-check H3's `Clears` once the kit thread wires it), city-planner (spots done; reviews the B and C diffs), playtester (slice B gate, aims at triggers).
- RAG queries still to run (no shell here): `npm run lore:ask -- "Undercity street props power transformer gas bottles fuel bowser hanging sign"`, `npm run art:find -- "Undercity hazard props transformer tank neon sign"`.

## 10. Open for kr0

- **Partner's hazard on other mechs (EX-3, optional):** a hazard a partner tripped does half damage to the other mechs (the tripper's own mech takes full). Not built until kr0 says yes; today every mech takes full damage, with the no-shove-while-holding-E rule and the hold-ring lint as the guard.
