# Undercity handoff, 2026-11-23

**Next thread, start here:** [design/reports/2026-11-23-undercity-look-critique.md](../reports/2026-11-23-undercity-look-critique.md), the look critique with 9 work streams (S1 to S9) and 5 questions for kr0. Run the streams once kr0 has reviewed it.

## Goal
kr0 wants more out of the first district (Undercity, op 1 First Light): one hand-made Undercity map built from kr0's kitbash kit (whole buildings), much bigger. It keeps the slums, the central overpass, the hospital and the metro, and should look properly cyberpunk. The Uplink mission pulls players across the map.

## Done, on main (latest d451b766, protocol 75)
- **Authored maps:** one JSON per map in `unity/Assets/Hardlight/Resources/Maps/`, loaded by `Gen/Maps/AuthoredMap.cs` (Parse, Load, Build, HashAll, IKitShapes). Plan: `design/plans/2026-11-23-authored-maps.md`. The Foundry thread uses the same format.
- **Undercity pass C:** a 768 x 512 m map with five bands, west to east:
  1. the low slum;
  2. the tall slum, with the Market Cut, the market square and the walled Kowloon block;
  3. the overpass, skinned with pack 03;
  4. the megablock row, with freight yards and car parks;
  5. the podium, with the Uplink, the pack 12 hospital and the metro.
- **Buildings:** whole kit buildings over voxels baked from each piece. Slum pieces stand at scalePct 200.
- **Streets and roofs:** wide 30 m fight streets, narrow 20 to 23 m streets, 14 to 16 m lanes, plazas, and 3 rooftop routes with gunmetal (Stone) decks and a Rail rim.
- **Edges and cost:** the pack 02 skyline stands on the north, south and west edges over dark ground; a far LOD; pass B's facade meshes retired from the build.
- **Camera:** the chase camera keeps 13 m back, walls between the camera and the mech go halftone, and a second cone opens toward the nearest enemy (`look fade`).
- **Relays (GDD-D197, amended 16:34Z):** every Uplink mission's map lists exactly 3 relays, and all 3 must be spliced. There are no tiers, caps or generated fallback.
  - Undercity relays: the slum roof (198, 10, 399), under the overpass (330, 0, 470) and the megablocks (450, 0, 300).
  - The Foundry lists its own 3 (protocol 74).
  - There's a `relays` dev command, and the Krew relay lines are live with kr0's edits ("Terminal's open, pilot." restored).
- **Earlier decisions:** vault loot GDD-D178 (one vault type: scrap, a guaranteed pod, a crate 1 in 6) and the bestiary at the kill (GDD-D177).
- **Fixes:**
  - The relay test hang (18b9ecbe): the autopilot sweep is Explicit, with one raid per alert.
  - The KrewComms apostrophe: the HUD font already has the glyph, so the ban is dropped (e6796223).
  - TandemRevivePair re-recorded (d451b766, recorded outside Unity; the next Unity run should confirm it).
- **Captures:**
  - `art/hardlight/playtest/undercity-pass-c/` (sets 01 to 07);
  - the tour in `art/hardlight/playtest/undercity-tour-2026-11-23/` (d531488a: 70 frames, `tour-facts.md`, `collision.md`).

## Open work, in priority order
1. **Look pass (kr0 16:12Z).** kr0 asked: "Improve the look and aesthetic to be more cyberpunk. Do a visual tour of the whole zone and critic the look and cohesiveness of the map ... After you create a great report, break down work into multiple work streams. After quick review we will pass to swarm of agents using smaller models."
   - Tour: d531488a. Missing from it: GPU frame times (need kr0's PC), skybridge end close-ups, the D7 annex cameras, and the bloom and grade values (the profile is built at runtime).
   - Report: 3b1101ff, `design/reports/2026-11-23-undercity-look-critique.md`. Waiting on kr0's quick review and answers to its 5 questions.
   - Nothing in the look has changed yet for this ask.
   - kr0's four references are inspiration only (never commit them, never feed them to a generator):
     - a dark teal foggy megacity of rounded monoliths with thin light strips, small logos and elevated highways;
     - a sodium-orange night waterfront with brutalist towers on splayed plinth legs, warm lit slots and haze;
     - a dense stacked cluster of grimy tenements with signs, water tanks, AC units and antennae, every building different;
     - a circular terraced plaza with a giant holographic fish and tall vertical ad screens.
2. **GDD-D196** (the hand-made 768 x 512 Undercity) is built but Proposed. kr0 needs to type "yes D196" in the thread; then the gdd-keeper folds it.
3. **Reds from the full pass (a5ceccd4):** checked outside Unity; the next full pass confirms them in the Editor.
   - Fixed: Wave4Lull's pack-call roof and WinchReel R4, re-recorded against the authored map.
   - Already green: EnemyTests sniper miss, WinchReel perched sniper x3, the relay autopilot tests.
   - Red, not ours (GDD-D190 turned Bulwarks off): Wave4Lull `Wave4_LandsItsWholeRoster_InThreeGroups_InOrder`, Strike `ThreeSites_EachWithAGarrison_AndASupportChunk`, EnemyTests `Roster_IsIntroducedInOrder_TicksThenBulwarkThenSniper`.
   - Probably red, ours, not run yet: `HardlightWalkerPackTests` (pinned to the old seed-4 roof at 76, 262) and the Undercity goldens in HardlightGoldenHashTests.
4. **Stale pins, not ours:** FoundryConvoyPair and the goldens (Level1Solo, Level1SoloWithElite, Level3PairWithLoadouts, DeckJuggernautPair) are stale on main since the Foundry authored-map work. They're for the full pass or the Foundry thread. The Convoy's `RaceRadio` and `HardlightConvoyRaceFeelTests` still carry the old apostrophe ban (the Convoy thread's file).
5. **Known rough:**
   - Kit meshes add about 8 MB to the web build.
   - The mission is long with relays spread over the big map.
   - Roofs are covered only by drones and the camping rule.
   - Rust roofs read close to State red.
   - The see-through wall needs a check in motion on kr0's PC.

## kr0's rulings
- Whole kit buildings, not kit pieces dressed onto procedural boxes. "Noisy and monotonous" was the pass B verdict.
- No generated or multiple maps: a few solid hand-designed maps using kr0's kit and the Foundry kits.
- Keep the layout (slums, overpass in the middle, hospital, metro), and make it much bigger.
- "Narrow streets are cyberpunk though. We'd expect to jump on roofs too. That's an important part of game play. Have good mix."
- Relays: "the map has n number of relays placed around the map. They all have to be activated." Then at 16:34Z: "Let's make it 3 relays to activate for all uplink missions." Each Uplink map lists exactly 3, and all 3 are needed.
- Vaults: "don't distinguish between podium and street vaults. just simplify."
- The kit is original, inspired by BigMediumSmall. Every BMS sign word is replaced; signs use real English and traditional Chinese words. BMS images and reference screenshots are never model inputs and never in the repo.
- Screenshots as work progresses so kr0 can steer, without stopping. Don't ask about details; leave text and art marks on the Review Desk. The desk syncs only when kr0 asks.
- Speed rule: push each slice to main once it compiles and merges cleanly; one full Unity pass runs afterwards. A GDD rule change still needs kr0's own typed yes in the thread.
- Palette: red, gunmetal, white, grey, sodium orange. Pink and cyan belong to the Krew. The FLAT look is the default.

## Key files
- `unity/Assets/Hardlight/Resources/Maps/undercity.json`, written by `tools/maps/undercity_compose.py`, with the top-down from `tools/maps/undercity_topdown.py`
- `unity/Assets/Hardlight/Gen/Maps/AuthoredMap.cs`, `KitStamp.cs`, `Gen/Kit/UcKitShapes.g.cs`, `Gen/RelaySites.cs`
- `unity/Assets/Hardlight/Runtime/Dressing/Undercity/UndercityKitView.cs`, `DistrictView.UcKit.cs`
- `unity/Assets/Hardlight/Art/Kitbash/` (14 bundles; spec `art/specs/ASSET-102-undercity-kitbash-import.md`). Bake: `art/hardlight/kit/kitbash/blender/shape_bake.py`; re-sign: `resign.py`.
- `design/plans/2026-11-22-undercity-improvement.md`, `design/plans/2026-11-23-authored-maps.md`, `design/city-planning.md` section 14
- `decisions/gdd-decisions.md`: D166, D167, D177, D178, D180, D196, D197
- `feedback/agent/2026-11-23-deep-playtest-summary.md`
- Worktrees on kr0-linux:
  - `/home/kr0/Developer/Metr0niks-district`: one Editor was left open here for kr0.
  - `Metr0niks-district-c` and `Metr0niks-district-c-art`: the pass C streams, all merged.
  - `Metr0niks-passc-land`, `Metr0niks-uctour`.
  - `Metr0niks-ucreds`: the reds agent.
