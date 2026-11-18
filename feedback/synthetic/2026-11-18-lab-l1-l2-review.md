# Review: Hardlight Lab L1 (eda393b4) and L2 (c842620d), round 1

Read cold against BOARD.md "Hardlight Lab redesign: plan" and TDD-D46/D47. Not run (no Editor); code read only.
Already queued, not repeated: autopilot Route into a building, ProfileId.Arena = 3 vs NightBazaar, docs.

## Verdict
No determinism blocker. Nothing new is hashed, and a normal raid cannot reach the new code. Two must-fix items on the Lab UX and one on spec conformance, then should-fixes.

## Determinism check (clean)
- `ProfileId.Arena` is only reached by `Spec.Profile == Arena` (Lab) or `new District(.., Arena)`. `RaidSpec.FromWire` refuses it (test pins it). Undercity/Foundry paths are untouched, `District` ctor change is a chained ternary, goldens unaffected.
- `RaidSpec.Hash` includes Profile only when `!IsPlain`; an Arena spec is not plain, so an arena raid hashes differently from a plain one, as it should.
- `SpawnWardenAt` and `wardenBody`: the three lines moved verbatim, same order (`Boss`/`W`, then `R`/`H`, then `Hp`/`MaxHp`); the `ChargeBossId` line stays in `spawnWarden` after the call. Wave 5 behaviour is identical. Not hashed, not logged: matches TDD-D47.
- `ArenaGen`: integer maths and SplitMix only, no floats, no dictionaries, props nudged by `R.Range` in a fixed order. `Dev.God`/`Dev.Freeze` are hashed only inside `Dev.Any`, Lab raids only.
- Prop nudge risk (low, only matters if the arena ever takes another seed): barricade (40,118,8x2) nudged +2/+2 reaches x48..50, z120..122, which is inside building 2 (48..72, 120..144). The Lab always uses `HlTune.Seed`, so it does not happen today. Pin the arena to a fixed seed in `LabSession.Build`/`Spec`, or keep props 4 m off buildings.

## Must-fix
1. **Spawning at the aim point cannot be aimed while the panel is open (UX, the core of the ask).** `LabPanel.Update` sets `ScriptedInput` with the old aim while the sidebar is up, so the "At the aim point" button always spawns where the mech aimed before F3. The only way to spawn at a chosen point is F6, and F6 only repeats the *last* unit. To spawn a Sniper at the aim you must open the panel (aim freezes), spawn Ahead, or spawn once then re-aim and F6. Fix: let F6 spawn the unit picked in the panel (the selected button stays highlighted, the count shows in the strip text), and make the sidebar button set the pick rather than spawn when Place is AimPoint. Add the picked unit name to the F6 strip entry ("F6 spawn Sniper at aim").
2. **"Arena" means two things in Tuning mode.** The mode tabs say Arena/Tuning, and the Tuning page has a DISTRICT selector also called Arena/Undercity, so "Arena" under the "Tuning" tab reads as a mode jump. Rename the district choices ("Arena district" / "Undercity") or the mode ("Spawn" / "Tuning"). Cheap, and kr0 asked for user-friendly.
3. **Plan conformance: the Possess placeholder stays in the sidebar.** kr0 asked to cut what is unused; the plan lists Possess as a sidebar section "(how-to)" but L3 is not built, so the section tells the player a key that does nothing (the text itself says "Not built yet"). Hide it until L3, and drop the "P" line from the strip comment. (TDD-D46's own text also says the insertion is on the south edge while the code and the file comment say west: fix with the docs pass.)

## Should-fix
4. **Stop combat only freezes `updateBot`.** `Raid.cs:246-250` skips enemies, but orbs, lobs, quakes, Warden shells and wrecks keep updating (`updateOrbs`, `updateLobs`, `updateQuakes`, `updateWardenShells`). With F5 on, shots already in flight keep flying and a Warden barrage lands. A tester pressing "Stop combat" to stage a screenshot sees moving projectiles. Either also gate those in `Raid.Step` on `Dev.Freeze` (Sim edit, hand-over with the Warden thread) or say "enemies hold still" in the status text (it already does) and the strip.
5. **`LabPanel.Update` overwrites `Dev.God` and `Dev.Freeze` every frame** from `Session.God` / `CombatOn`, so the dev console's `god` and `freeze` toggles are undone one frame later. Only write them on change (UI action, Apply).
6. **Strip loses the restart hint while the sidebar is up.** `LabKeys.Strip` returns at `if (s.Sidebar)` before the `!Playing` branch, so a lost/extracted raid with the panel open says nothing about R. Tuning has a Restart button but Arena mode does not. Put "R restart" ahead of the sidebar return when `!Playing`.
7. **God defaults on, so the Frame test shows armour that never changes.** The "Armour a / b" line only matters if God is off; show it with a note, or leave God as is and add a "Reset armour" button. `Frame_RefitKeepsArmourFraction` is fine but tests a path the default Lab never exercises.
8. **`RefreshMechViews` (`Actors.Init(raid)`) after every `<`/`>` click and every Warden spawn** rebuilds all actor views: enemy animations restart and any in-flight view state is lost. Confirm in the PlayMode run that enemies do not blink; if they do, refresh only the mech actor.
9. **Three raids are built at scene start** (`HlRunner.Awake`, `Restart`, then `s.Build`), each with a full arena voxelisation plus Nav. Fine for 160 m, but `Apply` runs on every Restart/preset load; if it hitches, build once.
10. **Spawn distance and big units.** `Ahead` adds 15 m for Juggernaut/Warden but the deck sits at x58..96, z72..88 on the insertion line: 45 m ahead of (16,80) is x61, on the deck's top (FloorAt picks the highest floor), so a Warden can be dropped onto the deck and bring it down instantly. Intended for the demo, odd for a first click. Offset the deck's z by 12 m or move the insertion off its line.
11. **`CarrierId` / `ChargeBossId` leak.** `dropIn` may set `CarrierId` to a spawned boss or elite, `ClearEnemies` then leaves a dead id, so later crates never find a carrier (Lab only). Harmless; note it in the L2 hand-off.
12. **Dev console `spawn warden`** stays out of scope per the plan; fine.

## Missing tests
- `LabPanel.Update` override of Dev flags (item 5) and F6-with-sidebar behaviour (item 1) are not covered; the PlayMode tests click buttons but never check which point the aim-point spawn used.
- No test that `Stop combat` leaves a spawned sniper's shot in flight (item 4).
- `Arena_*` tests use one seed; if item "prop nudge" is fixed by pinning the seed, say so in a test.

## Plan conformance summary
L1: matches (profile, `ArenaGen`, ctor line, `RaidSpec` refusal, tests). L2: spawn any unit, F-key set, strip, Frame and cuts match the plan; Possess is shown but not built (item 3); "each slider tagged LIVE or RESTART" belongs to L4. The Showroom/Lab menu split matches. Docs and BOARD claims for `RaidEnemies.cs` (L3) not touched, correct.

Next round: implementer fixes 1-3 (and 4-6 if cheap), I re-read. Round 1 of 3.
