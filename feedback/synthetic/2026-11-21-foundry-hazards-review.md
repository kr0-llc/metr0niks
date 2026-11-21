# Foundry hazards: review (reviewer, 2026-11-21, round 1)

Branch `claude/project-thread-6jrx0u`, `git diff origin/main...HEAD` (11 commits). Checked against the plan on `BOARD.md` ("Foundry hazards: plan", its Delta 2026-11-21, the implementer and juicer notes), GDD-D163, D164, D165, GDD-D131, the build plan section 10, and the game-feel and exploit-hunter plan reviews.

**Verdict: no must-fix. Six should-fix, eight nits.** The sim builds D163, D164 and D165 as written. It is deterministic, and the Undercity is untouched.

## What I ran

- `simtest.sh Hardlight/Tests/HardlightHazardTests.cs`: 19 of 19 pass (Core, Gen and Sim compile clean). `simtest.sh Hardlight/Tests/HardlightStrikeTests.cs`: 23 pass, 1 explicit test skipped.
- Probes of my own, kept in the scratchpad and not in the repo:
  - Two identical 2-player Strike raids ran the gallery drop and the topple. Their `StateHash` matched on every one of 900 ticks.
  - 3000 Undercity ticks: no pool and an empty `Immune` set.
  - I broke every non-immune chunk linked to an immune chunk, four passes deep, on a Strike and a Uplink, seeds 1 to 20. No immune chunk left Standing and no topple started.
  - Pool squares for seeds 1 to 20, and the site-1 garrison on seed 4.
- Read only, not compiled (no Unity here): `HazardFx.cs`, `HardlightHazardFeelTests.cs`, and the `FeelCues`, `HlFeel` and `ActorViews` lines. I checked every Unity API and every sim member they use against the repo: `HlRunner.SimEvent/Alpha/Chase/Cam/LocalIdx/Paused`, `HlAudio.Play(Sfx, float, float, Vector3?)`, `HlBursts.Emit/Floor`, `ShakeBudget.Add`, `HlFeelHud.Hurt/Tint`, `FeelCues.Falloff`, `FeelSettings.Reduced`, the `Sfx` and `Burst` members, `Ink.Pink`, `HlPalette.GovRed`, `PrimitiveMeshes.GroundQuad/Get`, `HlShaderRefs.Find`, `Rect2.Grow/Contains`, `StrikeSite` fields and consts, and `LineRenderer.textureScale` (MobAiFx and LobView already use it on 6000.6). The asmdefs reference Gen and Ink. **I found no compile error.**
- Also read, not compiled: `DevConsole.Hazard.cs` (`Add`, `NeedRaid`, `NeedMech`, `F`, `Ctx.Mech` all exist) and the `NetCoreTests` pins.

## Findings, newest problem first

### S1 (should-fix): the lay-down leaves the chimney's dressing hanging in the air
`Sim/District.cs:606`. `LayDown` emits `ChunkFall` for each group chunk it clears, but no `ChunkLanded` ever follows.

- `HlFeel` sends `ChunkFall` to `Dressing.OnChunkFall` (`Runtime/Feel/HlFeel.cs:253-255`). That moves the chunk's signs, pipes and trim onto a "falling dressing" root.
- Only `OnChunkLanded` removes that root (`Runtime/Dressing/HlDressing.Ground.cs:218-221`). `Follow` holds the root at `Drop` 0.
- So the stack's dressing stays where the stack stood, after the stack has gone.
- A mixed smelter chunk that only lost its stack cells (`District.cs:614`) emits nothing. Its kit skin and cracks over the cleared cells stay. The kit is off by default.
- Every cleared chunk also plays the generic `ChunkFall` whoosh and dust burst (`FeelCues.cs:138`, no `Gap`) on the same frame as HazardFx's boom.

**Fix, in the views** (juicer, with the DistrictView and dressing owners): on `ChimneyTopple` B 2, call `Dressing.OnChunkGone(id)` and `DistrictView.KitChunkGone(id)`/`DropCracks(id)` for every `District.InTopple` chunk, and treat a `ChunkFall` for an `InTopple` chunk after step 1 as silent in `HazardCues.Owns`. The sim-side alternative is to emit `ChunkBroken` instead of `ChunkFall` in `LayDown`. It is cheaper, but every `ChunkBroken` reader would need checking for stat side effects. Verifier: check it in a capture.

### S2 (should-fix): enemies in a pool click and flash 5 times a second, which the feel layer says cannot happen
`Sim/RaidHazards.cs:194`. Each pulse goes through `hitEnemy`, and `hitEnemy` emits `EnemyHit` and sets `e.Flash = 0.12` (`RaidCombat.cs` hit path).

- `FeelCues` plays `Sfx.Impact` for every `EnemyHit` (`FeelCues.cs:89`). `MobAiFx` brightens a marked mob's diamond on each one. `ActorViews:709` flashes the body white for 0.12 s out of every 0.2 s.
- `HazardFx.cs:354` says "GF-6: there is no hit event per pulse". That is false.
- A burning garrison is a 5 Hz clicking strobe. That breaks the juicer's own "never strobes" line and is a photosensitivity risk.

**Fix:** the juicer makes the pulse quiet in the views. Options:
- In `HazardCues.Owns`, take an `EnemyHit` whose enemy `raid.InPool` and whose `V` is at most the pulse amount. This needs the raid-aware `For` overload.
- Or ask the implementer for a tag. `HitKind` is not on the event, so `G` or a reserved `B` would carry it.

Game-feel grades the result.

### S3 (should-fix, fun risk; architect and game-feel): on this layout the slag misses the site-1 garrison
Probe on seed 4. Every seed gives the same squares, see S4.

- Pools: one west at (164..170, 85..91) and three north at z 94..100.
- The site's one ground guard, a walker, stands at (177, 82) on the gallery's south edge. The two drones hover at y 9.
- So the plan's player moment ("the vats pour white-hot slag round the guards beneath it") and the fun criterion ("the garrison on the street beside the fallen gallery burns") do not happen in play. GF-1's test passes only because it stands a walker in a pool by hand.

Why the pools go north: the vats sit on cell z 88, while the gallery's centre is 88.0 (the boundary between cells 87 and 88). The search at `RaidHazards.cs:143-150` therefore reaches north at k 6 before south at k 7, so "south on a tie" never ties.

**Fix:**
- Pour toward the side the site garrison posts, or toward the gallery edge nearer the vat measured from the cell centre (`m.Z + 0.5`).
- Add a test that site 1's charge burns at least one of its own posted ground guards. kr0 decides whether a guard moves or the pour does.

### S4 (should-fix): "seeds 1 to 20" loops test the same layout 20 times
`Tests/HardlightHazardTests.cs:90` and `:365`.

- The probe gave identical gallery rects, vat marks and pool squares on seeds 1 to 20. The Foundry's district seed does not move these structures.
- The loops add nothing over one seed, and they are most of this file's 65 s run.

**Fix:**
- Run one seed with a comment that the layout is fixed.
- Spend the time on what does vary: players 1 and 4, Alert, and a `Uplink` with the Juggernaut boss alive near the legs (D164 names "a boss's plow or smash").

### S5 (should-fix): no test catches a hash term going missing for the topple, and nothing guards `Settle`
- The hash test (`HardlightHazardTests.cs:75`) covers only a dev pool.
  - Add a 2-raid lockstep test: same seed, both run `DevBreakGallery` and `DevTopple`, and `StateHash` matches on every tick through the lay-down.
  - Add a test that one raid with `District.ToppleT` nudged hashes differently.
  - My probe passed both. This pins them for co-op.
- `District.Settle` (`District.cs:285`) does not check `Immune`.
  - My probe found no way today to strand a support or a stack chunk.
  - But if FoundryGen ever rests a group chunk on a non-group block, D164 breaks silently: a trigger starts creaking, so the topple begins and `checkGone` pays without a charge.
  - **Fix:** skip `Immune` chunks in `Settle`'s creak loop, and keep my probe as a test (break every non-immune neighbour of every immune chunk; nothing immune moves).
- Same for `RaidBoss.doSlam` (`RaidBoss.cs:236`), which calls `District.Break` directly. Foundry has no deck pillars today, so this is latent.

### S6 (should-fix): steam is gone from the code, but comments and docs still describe it
No steam is wired: `RaidSniper.cs` and `RaidGarrison.cs` match main, and no `VentPhase`, `SteamHide`, `SteamBlock`, `Vents` or `InSteam` is left. These lines are now false:

- `Net/HlBuild.cs:14`: "steam vents and the Convoy's standing gallery, nine MissionTune fields". It should say five new fields, `PoolSize` 6, and supports immune in every kind.
- `Sim/Raid.cs:1036`: "or a dev vent shift".
- `Sim/RaidObjective.cs:24`: "vents".
- `Dev/DevConsole.cs:216`: "and vents".
- `Runtime/Feel/HlFeel.cs:97`: "steam vents, IN STEAM".
- `design/prototypes/hardlight-tdd.md` StateHash row: "or the dev vent shift is set". The same TDD lists `Raid.ChimneyCracked` as a view read, but HazardFx now reads `Raid.Strikes` instead.

**Fix:** reword these. The TDD row is the implementer's.

### Nits
1. `Sim/RaidHazards.cs:214`: the `DevPool` summary says it returns null with no hazards. It never returns null.
2. `Sim/RaidHazards.cs:63`: `initHazards` runs inside tick 1's `updateObjective`, after the players have moved and shot. A tick-1 shot can still damage a support. Peers agree, so there is no desync. Calling it from the constructor after `initConvoy` closes the gap and drops `hazInit`.
3. `Tests/HardlightHazardTests.cs:285, 315, 80/152/166/177/187`: hard-coded seed-4 coordinates (`Solid(129, 16, 370)`, the 132..200 x 360..384 rubble window, `DevPoolAt(178, 72)`). They break when the kit thread (slice 4a holds FoundryGen) moves anything. Derive them from `Profile.Stack`, `ChimneyFall` and a street spot search.
4. `Tests/HardlightHazardTests.cs:309`: the name has a typo ("Toppples"). Its second loop damages trigger chunks that are now immune, so it does nothing; drop it or assert that it is a no-op. Line 15: use `FixedClock.Hz`, not a local `60f`.
5. Missing tests:
   - the "no street floor in reach, pool on the rubble top" branch (`RaidHazards.cs:151`);
   - a pool kill's `EnemyKilled` credit when `By` is -1 (a dev pool);
   - `InAConvoy_NothingDropsTheGallery` only idles 4 s. Fire a heavy at a leg in it.
6. `Runtime/Feel/HazardFx.cs:369`: burning sparks are not halved under reduced effects (`Count(3, reduced)`). The rim pulse (`:59`) and the creak dust keep running on `unscaledTime` while the raid is paused.
7. `Runtime/Feel/HazardFx.cs:242`: CRUSHED x N counts gunfire kills over a pool too (the juicer flagged this). `EnemyKilled` cannot tell them apart. Fine for now; the "CRUSHED" word for slag deaths may want a lore pass.
8. Claims and hand-overs:
   - `Runtime/ActorViews.cs:190` is edited but is not in the plan's Claims line on BOARD. Add it.
   - The `HlHud` heat-bar hook (GF-8 slag edge) and the district-view hook that hides the real stack during the swing are open hand-overs. Until both land, the ghost swings out of a stack that is still standing. Game-feel should grade the swing with that in mind.

## D163 / D164 / D165 and the folded fixes, as built

- **D163:** removed cleanly. The `MissionTune` Vent fields are kept and commented as unused, and the Vent marks are not read. Only the stale comments in S6 remain.
- **D164:**
  - `Immune` is filled in every Foundry kind from the mission's `Support` marks plus the whole topple group.
  - `Damage` skips immune chunks, and `Collapse` skips them unless `sabotage` is set; only `RaidStrike.blow` and the dev commands set it.
  - Slag never touches chunks, and the topple starts only from site 2's charge.
  - Tests cover gunfire, a heavy and direct damage in a Uplink, a Convoy and a Sabotage mission, plus a non-sabotage `Collapse`, and sites 1, 2 and 3 still blow.
  - The Strike test was correctly rewritten as "shot support holds".
  - Gaps: `Settle` and `Break` are not guarded (S5).
- **D165:** `PoolSize` 6 is pinned. The pool squares are 6 m, and the rim draws exactly on them.
- **Folded fixes:**
  - EX-4 (shield untouched, and the back multiplier skipped so 25/s is exact), EX-6 (last hitter, else dropper, as `Collapse` with the demolition bonus) and EX-9 (group fixed at init, one topple a raid) are built and tested.
  - EX-8 is now covered by D164.
  - GF-1 is built (street pour, flush, off the gallery footprint), but see S3.
  - GF-2 is built: creak 1.5 s and swing 0.8 s, pinned to ticks 90 and 48.
  - GF-10 is built: the lane is shown from the plant.
- **Determinism:**
  - No `System.Math` trig. The only float maths are `DetMath.ToInt` and the fixed-dt countdown. No hash set is iterated in the sim.
  - The hash block and the topple term appear only once a hazard fires, and `MissionTune` hashes only when not default. The Undercity and an untouched Foundry raid hash as before.
  - The goldens and `FoundryUplink` must be run in Unity by the verifier (Mono pins).
  - Protocol is 29, and the `MissionTune` wire hash carries the new fields.

## Round 2 (reviewer, 2026-11-21)

Commits checked: `09a4c60e` and `bb5c52f3` (sim, tests, docs) and `8f0ba742` (juicer), with the notes on BOARD.md.

**Verdict: no must-fix and no should-fix left.** Every round 1 item is fixed or has a stated reason. The fixes add three nits.

### What I ran
- `HardlightHazardTests`: 29 of 29 pass in 23 s (round 1: 65 s).
- `HardlightStrikeTests`: 23 pass, 1 explicit test skipped.

### The four compile risks the coordinator named
I read each one against the repo; this container has no Unity. None is a compile error.
- **`Raid.SlagHitB`** is a `public const int` on the partial `Raid` class.
- **`District.ToppleGroup`** is an `IReadOnlyList<int>`. `ClearStack` iterates it only on the lay-down tick, so it costs no per-frame allocation.
- **`HlDressing.OnChunkGone(int)`** is public, and `HlFeel.Dressing` has a public getter. `OnChunkGone` ends a falling root through `OnChunkLanded`, which is the path S1 needed.
- **`runner.DistrictView.OnEvent(new HlEvent {...})`**: `HlRunner.DistrictView` is public. `OnEvent(in HlEvent)` accepts a new struct passed in, and its `ChunkBroken` branch reads only `A`.
- **The raid-aware `FeelCues.For` overload** calls `HazardCues.IsToppleFall` before `For(e)`. HlFeel reaches it through `CueFor(e, local, raid, …)`.

### Round 1 items
- **S1, dressing: fixed.**
  - On `ChimneyTopple` B 2, `ClearStack` runs `OnChunkGone` and a synthesized `ChunkBroken` for every group chunk that ended `Gone`.
  - The lay-down's `ChunkFall` cues are silent, so only the boom plays.
  - The kept smelter cells of a mixed chunk keep their skin. That is a stated hand-over, and the kit is off by default.
- **S2, the 5 Hz click and flash: fixed in the sim and the views.**
  - The sim restores `e.Flash`, which is not hashed, and retags this pulse's `EnemyHit` to B -2.
  - Every reader of `EnemyHit`'s B already treats a negative value as "no mech": `PilotScope.MechOfB` with `>= 0`, `MobAiFx` with `>= 0`, `TandemFx` matching on equality, and Crackdown noise, which ignores `EnemyHit`.
  - The credit, `LastBy` and `Dealt` are unchanged.
- **S3, the pour misses the garrison: fixed.**
  - `pourSide` (whole-number maths, deterministic) sends all four pools south, flush with the gallery.
  - A test shows the posted walker burning after site 1's charge.
- **S4, seed loops: fixed.** The loops are now seed 4, with players and alert varied instead. A `District.Break` on every immune chunk is added. The Juggernaut case is covered by the `Break` guard, since its slam goes through `Break`.
- **S5, guards and lockstep: fixed.** `Settle` now skips immune chunks outside a charge's chain and treats them as grounded. `Break` returns at once on an immune chunk. The lockstep test also shows a topple one tick later hashing apart.
- **S6, stale steam text: fixed.** No steam wording is left in the code; the one FoundryGen mark comment is accurate. The TDD's view reads are corrected.
- **Nits 1 to 8: fixed.**
  - `initHazards` runs in the constructor, so supports are immune from tick 1.
  - The tests derive their coordinates instead of hard-coding seed 4's.
  - The rubble-top fallback, the uncredited dev-pool kill and the Convoy heavy now have tests.
  - Reduced effects halve the sparks, and pulses stop while paused.
  - CRUSHED counts only slag kills.
  - `ActorViews` is in the claims.
  - The Undercity and an untouched Foundry raid still hash as before: the `Settle` and `Break` guards do nothing when `Immune` is empty, and the constructor-time init does nothing without Foundry marks.

### New nits
1. `HazardFx.cs` `IsToppleFall` mutes every `ChunkFall` of an `InTopple` chunk once `ToppleStep` is 2. That includes a later real fall of a mixed chunk's smelter remainder, which would drop with no sound. Fix: also require the event's tick to be the lay-down tick, for example a flag set on B 2 and cleared on the next frame.
2. `BreakingEveryNeighbour_LeavesTheImmuneStanding` passes with or without the new `Settle` guard; my round 1 probe passed before it existed. To pin the guard, unlink one immune chunk's `Links` to ground by hand, call `Settle()`, and assert that it stays Standing.
3. `RaidBoss.doSlam` still counts `broken++` when the `Break` guard returns, so `BossSlam`'s B can overcount. This is latent: the Foundry has no deck pillars.

**Still for the verifier in Unity:** the EditMode suite (the goldens, `FoundryUplink`, `HardlightHazardFeelTests`, `DevConsoleTests`, `NetCoreTests`), and captures for game-feel of the lay-down (one boom, no floating dressing) and of a burning garrison (no click, no flash).
