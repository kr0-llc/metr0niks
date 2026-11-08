# Hardlight technical design

Updated Nov 7, 2026 · @kr0 · The technical design of the Hardlight prototype as it is in the code today. The general rules of engineering are in [the general TDD](../tdd.md); the rules of the game are in [the GDD](../gdd.md); the design-side spec (scale, controls, camera, dev tools, gaps) is [hardlight.md](hardlight.md). Why a choice was made is in [the TDD decisions](../../decisions/tdd-decisions.md). Ideas from the frozen browser build are in [the legacy voxel TDD](../legacy/voxel-tdd.md). Items marked **unverified** were not confirmed in the code.

## 1. Purpose and relation to the other docs

| Doc | What it holds |
| --- | --- |
| `design/tdd.md` | The general technical design every prototype follows. |
| This file | Assemblies, tick, hash, events, net, save, shaders, tests and budgets of Hardlight only. |
| `hardlight.md` | Scale, controls, camera, dev tools and known gaps against the GDD. |
| `decisions/2026-11-02-shared-rules-core.md` | Why the rules core is shared (TDD-D26). |

## 2. Stack and assemblies

| Item | Value |
| --- | --- |
| Engine | Unity 6000.6.5f1 (`unity/ProjectSettings/ProjectVersion.txt`), URP 17.6.0. |
| Packages | Input System 1.20.0, Netcode for GameObjects 2.13.3, Services Multiplayer 2.4.1, Test Framework 1.8.0, ugui 2.6.0, glTFast 6.20.0, AI Navigation 2.0.15 (`unity/Packages/manifest.json`). |
| Input | Input System only; PC keyboard and mouse. |
| Build id | `Hardlight.Netplay.HlBuild.Id`, written to `Resources/HlBuild.txt` by `HardlightBuild`; `dev` in the Editor. |

Assembly graph (arrow means "references"); `tests/hardlight/layering-check.mjs` and `tests/core/layering-check.mjs` (both in `npm test`) enforce the starred rows.

| Assembly | Folder | References | Engine |
| --- | --- | --- | --- |
| `Metr0niks.Core` * | `Core/` | nothing | none (`noEngineReferences`) |
| `Hardlight.Gen` * | `Hardlight/Gen/` | nothing | none |
| `Hardlight.Sim` * | `Hardlight/Sim/` | Core, Gen | none; may not use `UnityEngine`, `Unity.Netcode`, `Hardlight.Netplay` |
| `Hardlight.Net` * | `Hardlight/Net/` | Sim, Core, Netcode, Transport, Collections, Services Core/Authentication/Multiplayer | yes; may not reference Runtime |
| `Hardlight.Ink` * | `Hardlight/Ink/` | URP Core/Universal, ugui | yes; Unity packages only |
| `Hardlight.Runtime` | `Hardlight/Runtime/` | Sim, Core, Gen, Net, Ink, Input System, URP, ugui | yes (views, input, feel, UI, garage) |
| `Hardlight.Lab` | `Hardlight/Lab/` | Sim, Runtime, Core, Ink, Gen, URP, ugui, Input System | yes (combat sandbox, showroom) |
| `Hardlight.Dev` | `Hardlight/Dev/` | Sim, Core, Gen, Runtime, Net, Input System | yes (dev console, scenarios) |
| `Hardlight.Runtime.Editor`, `Hardlight.Lab.Editor` | `Runtime/Editor/`, `Lab/Editor/` | Runtime, Sim (Lab: Lab, Runtime) | Editor only (scene setup, build, mesh refs, preflight) |

- Every Hardlight asmdef may reference only `Metr0niks.Core`, `Hardlight.*` and Unity assemblies; nothing from `unity/Assets/Legacy` or `Voxel2`.
- Dependency direction is `Core <- Hardlight.Sim <- Hardlight.Net <- Hardlight.Runtime <- Lab / Dev`; the runner reaches Net only through `INetFeed`.
- Test assemblies are listed in section 10.

## 3. The rules core

| Topic | As built |
| --- | --- |
| Split | `Metr0niks.Core` holds the shared rules as small static functions (`Grade`, `TimingRing`, `Atb`, `Heat`, `Combo`, `ScrapPayout`, `WaveTable`, `PodRules`, `Levels`), `RulesProfile`, `Parts`, `Loadout`, `NetsightRules`, `Campaign`, `CampaignSave`, `CampaignCode`, `SeedCode`. `Hardlight.Sim` holds the world and the tick order. |
| Profile | `RulesProfile.Default` is Hardlight; `Features` flags exist (today `AirDash`). A `Raid` takes a profile at construction and treats it as read-only. |
| Tick | `FixedClock.Hz` = 60, `Dt` = 1/60. `Raid.Step(PilotInput[])` is the only way to advance; it returns at once unless `State == Playing`. |
| Tick order | Dev pre-hook, `updatePlayer` per mech, `District.Step`, `ApplyLandings`, nav refresh (on dirty boxes or every `FlowEvery` 0.5 s), `updateWave`, `updateChoose`, Blackouts and Decoys, pods, shells, crates, contract, each enemy's `updateBot`, `Separate`, orbs, scrap, remove dead enemies, `lossCheck`. |
| RNG | One `SplitMix` per raid, seeded `seed * 7919 + 13`; `RaidGen` uses its own SplitMix draws and integer maths. No wall clock, no `Dictionary` iteration in a rule. |
| `PilotInput` | Struct: move (short, 1/256), aim (int, 1/16 m), `Buttons` (Fire, Heavy, Dash, Jet, Extract, Overtime, Netsight, Ability), `Power` slot, map point (1/16 m). Quantised so a replay rebuilds the same floats; `Equals` compares every field. |
| `StateHash` | `Raid.StateHash()` is FNV-1a through `StateHasher` over tick, RNG, wave and queue state, every mech field a rule reads (including per-mech `Bw`, loadout hash, ring, ATB, combo), every enemy field, orbs, scrap, shells, crates (id and place; the item rides on the mech that took it, `Mech.CrateItem`, hashed when set), pods, Blackouts, Decoys, `District.Hash()`, and the Dev and `HlMoveTune` terms only when they differ from default. Not hashed: view-only fields (`Enemy.Flash`, `Mech.AimPitch`, HUD cues, counters, `Bandwidth.Offered`). It is a same-build guarantee: `System.Math` differs between runtimes. |
| `InputLog` | `InputLog : InputTape<PilotInput>` holds seed, player count, loadouts, level and plan; `Replay()` builds a fresh `Raid` and steps every logged frame. Co-op fast-forward and the QA replay check use it. |
| Golden hashes | `Hardlight/Tests/HardlightGoldenHashTests.cs`: `Level1Solo` (seed 77, autopilot, 1800 ticks) `Level3Pair` (two mechs with loadouts, level 3, 1800 ticks) and `Level1SoloWithElite` (seed 77 with an Elite spawned at tick 0, 1800 ticks; the only golden that meets an Elite, recorded 2026-11-06). |
| Salvage crate and goldens (GDD-D88, 2026-11-08) | `Loadout.CratePool` (the bitmask of what the pilot lacks) is hashed inside `Loadout.Hash()` only when set, so the default loadout hash does not move, and `Level1Solo`, `Level3Pair` and `Level1SoloWithElite` stayed on their recorded values through the crate, antenna and blueprint changes (their loadouts are `Loadout.Starter()`, empty pool, no crate). Nothing was re-recorded. |
| Re-record | A gameplay change that moves a golden is allowed only with a comment line naming the cause and date above the constants. Run the two tests in the Editor (Mono; a console build differs in `System.Math`), copy the printed actual into the constant, commit with the rule change. A move without a rule change is a bug. |
| Preflight hash | `tools/playtest/preflight-budgets.json` holds `hash3600` for the built player (seed 4242, solo autopilot, tick 3600); re-record with `preflight.ps1 -RecordHash`. |
| Tuning data (TDD-D28) | `HlTune` holds the constants (`LenK` 6.25, `SpeedK` 1.82, `MechScale` 0.65, district, enemies, Bandwidth, Netsight). `HlMoveTune` copies the movement and combat subset (speed, accel, gravity, turn, dash, jet, gun, pile, drone and walker stats) as a per-raid instance passed as `new Raid(..., move:)`; the default hashes as before, a changed one adds its fields. `MechSpeed` rides in the raid's own hash term. **Completed 2026-11-06:** `MechScale` and the four ranges `GunRange`, `DroneSight`, `DroneRange`, `WalkerEngage` are `HlMoveTune` fields (default = the `HlTune` const). The derived values (`MechRadius`, `MechHeight`, `ChestY`, `EyeHeight`, `Len`, `OrbHitR/HalfH`, `BossHeight`, the item reaches that follow `Len`) are properties of the tune and return the `HlTune` const itself at the default scale, so no float moves; the sim reads them as `Move.X`, `Nav.BossHeight` is set from it, and the view scale is `ActorViews.ScaleFor(raid.Move)`. The five fields hash inside the existing "only when not default" term, so `Level1Solo`, `Level3Pair`, the default loadout hash and `hash3600` do not move. `PileReach` stays its own field (it does not follow `MechScale`). Every other constant stays `const` (district, enemy bands, pods, Bandwidth, Netsight, Elite, knock and stagger times). `IsDefault` compares every field including `MechSpeed` (which the raid hashes in its own term, not in `HlMoveTune.Hash`), so a MechSpeed-only tune is carried by Setup and `InputLog.Flags`. The Lab edits `HlMoveTune`, and the dev command `tune FIELD VALUE` sets it on the runner for the next restart (refused outside the ranges: MechScale 0.3 to 1.5, the four ranges above 0 and up to 2000). `SniperView` reads the running raid's `Move.ChestY`; `LabAnim`, the garage mech and `PileReach` keep the default scale (known gaps). |

## 4. Systems as built

**District generation and nav.**
- `RaidGen.Generate(seed)` (in `Gen/`) builds a 400 x 336 x 96 voxel grid (`L`, `D`, `H`) with 20 m side streets, a 34 m transit deck and marks for insertion, uplink, pillars and extraction; `GreedyMesher` meshes it for the view.
- `District` wraps the grid as breakable `Chunk`s and `Nav` bakes 2 m nodes (`NavStep`) with heights, several per column; a broken or landed chunk marks `NavDirty` boxes and only those rebake.
- The nav is sized for the enemies that follow it, not for the mech (the mech moves by its own body test, so it fits wherever a node stands and more). `NavRules` (`HalfFoot`, `Cells`, `MaxUp`) derives the footprint and height in cells the way `Raid.Foot/Blocked` do: walker 5x5 and 7 cells, Bulwark 5x5 and 8, Elite walker 7x7 and 10, 6.5 m mech 3x3 and 7. `NavFoot` 2 = the walker's and Bulwark's half footprint, `NavMaxUp` 2 = `NavStep` x floor(`StepUp`), `NavClear` 11 holds the Bulwark's 8 cells with 3 to spare. `RaidGen.Clear` (11) is also a generation input (glass at `PodY + Clear`) and must not change without moving every district hash. `Nav.Fits(n, cls)` marks nodes a wider body may use: `FitBoss` (R 3.7 + 1.2, 9x9, boss height) and `FitElite` (Elite walker R 3.38 + 1.2 slack, 9x9; its 10 cells of height already fit under `NavClear` 11, so only the footprint decides). The raid keeps `Flow` (walkers, Bulwarks, drones, ticks), `FlowBoss` and `FlowElite` (computed only while an Elite is alive); `NextNode` sends boss and Elites down their own field and falls back to `Flow` where it has no answer; Elite drop-ins and recalls (`pickEliteSpawn`, `pickEliteNear`) take a node it fits with a route. `NY` is the feet cell; `Fits` tests the body from `NY + 1` to its top (the feet layer is left out so a step may stand under a wide foot). The Elite field refreshes on the walker field's cadence (`FlowEvery`), and `EliteRouteOk` recomputes it only when it is older than that. **Determinism:** a pick that already fits draws nothing extra, but one that does not fit draws up to 11 more `pickSpawn`/`pickNear` calls, so a raid with an Elite moves the RNG stream differently from one without; a raid without an Elite is byte-identical (tested). `Level1SoloWithElite` is the golden that covers an Elite. An Elite with no wide route falls back to the walker field (the old wedge) and the far recall can repeat for it every `StragAfter`.
- `Nav.Field` is a flow field to the nearest mech; the raid refreshes it every 0.5 s or on a dirty box.

**Destruction.**
- Chunk kinds are `Ground, Block, Pillar, Cap, Span, Rubble`; states `Standing, Creaking, Falling, Gone`; street chunks are 12 m and upper chunks 8 m (`StreetChunk`, `UpperChunk`).
- `Carve`, `Link` and `Settle` build the support graph; a chunk without support creaks (`CreakTime` 0.9 s, spans `SpanCreakTime` 1.2 s), falls under `FallGravity`, lands as a `Landing` and leaves Rubble; landings hurt enemies and, once inside `LandMechWindow`, a mech.
- `OnBreak` and `OnFall` feed stats, scrap and the contract; `Reinforced` scales chunk HP.
- Credit: a chunk that starts to creak because a break, fall or landing took its support takes that chunk's `LastBy` (`District.settleBy`; -1 when an enemy did it), so a span dropped by breaking its pillars, and what it lands on, belong to the mech that broke them. Wrecking crew's blocks: `District.Damage` credits the damaging mech with `BlocksShot`, the damage's share of `HlTune.BlocksAtBreak` (20%) of the chunk's cells, the Hardlight stand-in for sim.js counting each voxel a shot removes (`OnBlocks`, `WaveStats.Blocks`).

**Combat and timing ring.**
- Light gun is hitscan; the heavy arm (pile, Buster, plasma beam, others via `RaidItems`) runs on `TimingRing.Judge` and `Atb.Fill`, returning a `Grade` (`Perfect`, `Good`, `Miss`) that scales damage, knock and structural damage (`PileMult`, `PileKnock`).
- Heat, overheat lock, combo, dash, air dash (profile feature) and one jet per airtime are in `Raid.updatePlayer`/`moveMech`.
- Item effects (shoulder actives, mortar, vent, winch, nanite, salvage crate) are in `RaidItems.cs`; mech stats come from `Loadout.Derive(rules)`.
- **Parts have no source (GDD-D88).** Blueprints are gone: `PartSource`, `PartDef.Source/SourceLevel`, `Parts.OfSource`, `Campaign.Unlocked`, `Salvaged`, `GrantSalvage` and `RulesProfile.SalvageRefund` are deleted, and every part is for sale from level 1 (`Campaign.CanBuy` is just owned and price). The Nanite core is a plain shop part.
- **Salvage crate.** Core `SalvageRules` is pure and per pilot: `Pool(save)` is a bitmask of the unowned non-starter parts (bit = `Parts.All` index, so `Parts.All` stays under 40 rows), then Supply (bit 40) if locked, then the third Netsight slot (bit 41) if `HandOpen` < 3; an item code is 0 none, 1..N a part (index + 1), 100 Supply, 101 slot. `Pick(pool, raidSeed, pilotIdx, crateNo)` is uniform (no rarity weight) from a `SplitMix` seeded by a hash of those three, never the raid's `Rng`; `Apply(save, item)` is idempotent (a part owned free and not fitted, `NetUnlocked[Supply]`, or `HandOpen` 3) and marks the garage's New chip in `CampaignSave.NewIds`. The sim stays save-blind: `Campaign.ToLoadout` fills `Loadout.CratePool`. The first Elite (or the boss in an Elite's slot) carries the crate only if a living pilot lacks an item; where it falls (`RaidItems.dropCrate`) the nearest living mech with a non-empty pool within `PodTake` and |dy| 6 takes it, and the item is picked then for that pilot (`CrateOpened`, `Mech.CrateItem`). A pilot with everything cannot take it; a partner can. It is saved at extract through `RaidResult.CrateItem` and `SalvageRules.Apply`; a death loses it; a crate untouched at extract is `CrateLost` (and `Raid.CratesLeft`, view only). `HlAutopilot` walks to a crate only when its mech lacks an item.
- **Uplink antenna.** Part row `uplink` (shoulder, Rare, 55, weight +6, no active, appended last in `Parts.All`); `MechStats.Uplink` sets `Bandwidth.Gain` 1.5 (`NetsightRules.UplinkGain`) applied to every `Add` before the cap, no rounding (`Offered` counts the boosted amount), and `NetsightRules.Cost(base, mk, uplink)` takes the upgraded cost then x80% half up (`UplinkCostPct`): Blackout 32/27/22, Decoy 20/17/14, Supply 40/34/28, Ping 16/14/11. One function for the sim spend, `PowerCast` V, the HUD, the map and the garage. The Bandwidth totals are not tuned for it yet (a sweep is due).

**Enemies.**
- `EnemyKind`: Drone, Walker, Sniper, Tick, Bulwark, Boss; `EState`: Hunt, Tell, Charge, Recover, Jump, Slam, Roar. Basic AI is in `RaidEnemies.cs`; roster enemies are in `RaidRoster.cs`, `RaidSniper.cs`, `RaidTick.cs`, `RaidBulwark.cs`, `RaidBoss.cs`, with numbers in `HlRoster`.
- Enemies follow `Nav` flow fields downhill (`Nav.Downhill`); waves drop in along the nav path 60 to 100 m from the mechs (`SpawnFar`, `SpawnNear`, `SpawnMaxPath`); stragglers are dropped in again near a mech (`Strag*`).
- Waves come from Core `WaveTable`; `Raid.updateWave` handles queue, drop-in, marking of the last enemies and the Extract or Overtime prompt.

**Contracts.** `LevelPlan` (Core `Rules/Levels.cs`) draws one of the built contracts (Bring it down, Full combo, Wrecking crew) from the climb seed, from those a feasibility test allows (`LevelPlan.For(seed, level, can)`; default `LevelPlan.Feasible`, which assumes spans; `District.ContractCheck` is Hardlight's real check, no spans no Bring it down; Campaign and NetHost still use the default), never the same two levels running; `Desc` and `Progress` are the plain words, `Pay` is 15 x (1 + 0.10 x (level - 1)) rounded half up in whole numbers (its own 10% step, deliberately not `LvScrap`, to match the GDD's numbers). `contractTick` runs last in the tick, as sim.js. `RaidPods.contractTick` sums credited work over both pilots (the contract is shared): spans (`WaveStats.Spans`), blocks shot out (`WaveStats.Blocks`, goal 400), best combo; `contractDone` pays every living mech. `ContractGoal` is hashed.

**Pods.** `RaidPods.cs` runs `Pod` (Core `PodRules`): a marker, a fall (`PodMarker` 3 s, `PodFall` 30 s), a take timer (`PodTake`), and enemies that race for a pod (`PodSeekHp`).

**Netsight and Bandwidth.**
- Each `Mech` owns a `Bandwidth` meter (0 to 100, GDD-D79), filled by that pilot's credited kills, Perfects and chunk breaks and spent only by them; cost comes from `NetsightRules.Cost` at the ability's level in their loadout.
- Powers (`Power` enum, ids saved in the hand, never renumber): Blackout, Ping (R key, not in the hand), Decoy, Supply; `Retired2` is a kept id. Casting reads `PilotInput.Power` and the map point on the press edge in `castSlot`.
- Opening the map braces the mech (no move, fire, dash or jet; `BraceDamage` 0.5); the sim does not slow time.

**Campaign, garage and save.** `Campaign` (Core) applies garage rules to a `CampaignSave`; `CampaignExtensions` bridges it to Hardlight; `HlGame` (Runtime) runs `Phase`: Title, Garage, Briefing, Raid, Report, Lobby; `GarageStage` and `GarageKit` show the mech.

**QA persona runner (TDD-D29).**
- Built in `Hardlight/Tests/QA/` (not in `Hardlight/Sim/Qa` as TDD-D29 words it): `QaRunner` plays N raids with personas (`RookiePersona`, `OptimizerPersona`, `CoopPersona`, `FeelPersona`, `KiterPersona`, `AcePersona`) over `IQaPolicy` implementations, records with `QaRecorder`/`QaJson`, and replays each `InputLog` to check the hash.
- `npm run qa` (`tools/qa/qa.mjs`) drives it through the Unity CLI and then checks the run files against their schemas (`tests/qa/qa-report-check.mjs`); `HlAutopilot` in Sim is the simple bot used by golden hashes.

## 5. Events contract

- The sim appends `HlEvent` structs (`Type`, ints `A`/`B`, points `X..Z` and `X2..Z2`, amount `V`, ring grade `G`) to `Raid.Events`; the runner drains the list after every tick, hands each to the views and then to `HlRunner.SimEvent`.
- `HlEv` (`Sim/HlEvents.cs`) is append-only: new members go at the end, with the meaning of `A`, `B`, `V` in a comment; never reorder or renumber, because tests, the feel layer and saved cues index by value.
- Crate events (GDD-D88): `CrateDropped` (A crate, B 0), `CratePicked` (A mech, B item code), `CrateOpened` (A mech, B item code; the toast and the open cue read it), `CrateLost` (A crate id; the raid ended with it unopened). The last two are appended at the end of `HlEv`.
- Events are not hashed and carry no rule; a view that needs a fact the events lack asks for a new event, never reads private state to guess.
- Tests that step a raid without views clear `Events` each tick, or the list grows.

## 6. Views and feel boundary

| Piece | File | Job |
| --- | --- | --- |
| Runner | `Runtime/HlRunner.cs` | Owns the raid, `InputLog`, camera, HUD and views; accumulates real time (capped 0.25 s) and steps at 60 Hz; exposes `Alpha` for interpolation, `ScriptedInput`, `Autopilot`, `Paused`, `Held`, `StepRate`, `BeforeStep`. |
| Game flow | `Runtime/HlGame.cs`, `HlGame.Coop.cs` | Phases, garage, report, co-op lobby. |
| Input | `Runtime/HlInput.cs` | Devices to `PilotInput`; `HlControls.MoveFromCamera` (Sim) turns WASD into world moves. Middle mouse resolves a crew Flag on the press (`HlAim.Point` gives the enemy id; `FlagBoard.Resolve`) and sends it with the next sample. |
| Crew Flags | `Runtime/Flags/FlagBoard.cs` | View model for the middle-click Flag (GDD-D91): engine-free, never writes the `Raid`. `Feed(tick, frame, raid)` after each step; 480-tick life, 3 per pilot, re-flag within 3 m removes, 15-tick repeat gap, Enemy/Pod/Crate flags follow and end with their target. Events `Placed`, `Ended(flag, FlagEnd)`, list `Live`, `Silent` while fast-forwarding. |
| Flag view | `Runtime/Feel/FlagView.cs` | The Flag on screen (juicer): self-starting (`RuntimeInitializeOnLoadMethod`), binds to `HlRunner.Instance.Flags`, reads `Live` and the events, writes nothing. `FlagPins` (same file, engine-light) keys one pin per `Serial`, fades by `FlagEnd`, caps the chirp (none while `Silent`, partner 0.26 vs mine 0.42 and pitch 0.94, one per 0.12 s) and places the edge arrow (`PodWatch.EdgeArrow`, 92 px margin; `Fit` keeps a pin near the top on its point; `EnemyLift` shrinks close in). Overlay canvas order 12, a pool of 8 pins, live drawn before fading; canvas and voices built on the first bind; hidden while the Netsight map is open, where `NetsightScreen` draws the flags. Chirp clips from `HlSynth.FlagChirp` / `FlagOff` (not in the `Sfx` table). |
| Camera | `Runtime/ChaseCamera.cs`, `Feel/HlCameraFx.cs` | Chase, far chase, shoulder, top-down; `ShakeBudget` caps shake. |
| Views | `DistrictView`, `ActorViews`, `EnemyViews/`, `ItemViews/`, `NetsightView`, `HlHud` | Read sim state and events; remesh columns the grid marks dirty. |
| Feel layer | `Runtime/Feel/*` (`HlFeel`, `FeelCues`, `HlBursts`, `HlAudio`, `HlSynth`, `HlMusic`, `HlAmbience`, `HlBlackoutFx`, `RosterFx`, `ItemFx`, ...) | Hit-stop, shake, particles, audio and HUD cues from `SimEvent`; `FeelCues` maps event to cue as a pure function so EditMode tests can cover it. Co-op scoping: `FeelCues.Of(e, localIdx, raid, knocker)` sorts each event into Mine, PartnerOwn or PartnerSide from its mech ids (`PilotScope.MechOf`/`MechOfB`, a pod's taker), a `KnockLedger` (who knocked each enemy, so its `KnockImpact` into a wall holds only that pilot's frame) and, for strikes with no mech id (sniper lock and hit, a Bulwark bash that landed), `TargetOf`: the living mech nearest the shot's end or the Bulwark. That target is a view-side guess, not a sim fact; the sim events carry no target id. `FeelCues.For` then keeps only the world burst and a distance-faded sound for a partner's event, `HlFeelHud.Partner` mutes the screen-space HUD cues while it plays, and `HlHud`/`LoopHud` read the local mech, never `Mechs[0]`. Netsight's hologram is a `ColumnSwap` in `NetsightView`: on open it keeps each district column's street material arrays and draws the column with the hologram material, on close it puts them back; no column is re-meshed and `DistrictView.Override` is not used. While the map is open, `LateUpdate` calls `Sync` to re-keep columns the district re-meshed or added, so the close restores the street as it is now. |

- **Collapse warning** (`Feel/CreakFx.cs`, numbers in `Feel/CreakFeel.cs`, 2026-11-07): starts on `ChunkCreak` and reads the creaking chunk's live `Timer` each frame until its state leaves `Creaking`. The mech is on a piece when the cell under its centre or a footprint corner (`ChunkAtCell(floor(x), floor(y - 0.5), floor(z))`) belongs to it, and under it when inside its footprint and below `MinY`. Caps: the rumble is a trauma floor, the largest of all creaks (never a sum), at most `RumbleOnEnd` 0.52, below a landing's trauma; cracks and dust draw on the nearest `MaxShown` 6 pieces (8 pooled lines each), dust only within 60 m; at most 2 warning outlines; the outline pulses at 1.2 to 3 Hz, steady with reduced effects; `GroundTells` keeps at most `MaxCreakShades` 6 creak shadows so boss rings keep room; the creak sound has a 0.15 s gap. Verified in Editor Play mode 2026-11-07 (outline amber to red, cracks, footprint, dressing rides the span down, reduced effects; captures `art/hardlight/playtest/2026-11-07-look/creak-*.jpg`); unverified: the sound by ear and GPU cost.
- A view may not write a rule, change a `Raid` field, add a hashed value, call `Raid.Step`, or use the wall clock to decide an outcome.
- Damage never moves or zooms the camera (hardlight.md); shake is capped by `ShakeBudget`.
- The juicer's sim-untouched check: hash `git diff` of `unity/Assets/Hardlight/Sim` and `unity/Assets/Core` before and after the pass and record both hashes in the `BOARD.md` note; they must match, and the golden hash tests must pass unchanged. (The exact command is not fixed in code: **unverified**.)

## 7. Netcode

| Item | As built |
| --- | --- |
| Transport | Unity Relay through Services Multiplayer, over WebSockets (`RelayProtocol.WSS`, so a browser guest can join a desktop host), or direct LAN UDP; NGO named messages only, no NetworkObjects, no scene sync (`NgoTransport`, `NetSession`). Same Unity Cloud project as the Net POC (TDD-D30). |
| Protocol | `HlBuild.Protocol` = 6 (3 added the flag byte and tune to Setup; 4 added the dev bytes to each input; 5 added the crate pool to the loadout; 6 added the crew Flag bytes to each input), bump on any message change; the connection payload is `HlBuild.Id|Protocol` and a mismatch is rejected. |
| Model | Host-authoritative lockstep: the host owns seed, level, loadouts and the tick clock and closes one frame per tick; guests send their input tagged tick + D and step only on host frames. |
| Messages | `MsgKind`: Hello, Reject, Welcome, Lobby, PilotSet, Start, Backlog, Input, Frame, Hash, Bye, Ping, Pong, Cancel; `W`/`R` write and read little binary messages; a pilot's input is about 37 bytes a tick: move, aim, buttons, the Netsight slot and point, the co-op dev bytes (`PilotInput.DevFlags`, `DevOp`, `DevArg`) and the crew Flag (`PilotInput.Flag`: kind, from-map bit, press counter, and bit 7 = the press point is in `Px..Pz`, else the aim point; see Crew Flag echo below; `FlagId`: the enemy, pod or crate). **Crew Flag (GDD-D91, protocol 5):** view only: `Raid.Step` never reads the flag bytes and `StateHash` never hashes them (goldens unchanged). `HlRunner` feeds `FlagBoard` (`Runtime/Flags/`) every frame after the step (solo, net and fast-forward, the last with `Silent`), so every machine's board agrees by sim tick; my own press shows at once as an echo (`FlagBoard.Echo`) and its frame copy replaces it. **Co-op dev console:** only the host's input (slot 0) carries dev bytes, stamped once by `HlRunner.SampleLocal` from `Hardlight.Dev.NetDevQueue` when its console changed something; `NetHost.PendingFor` zeroes them on every guest slot and `LateRule.Repeat` drops a repeated op. `Raid.Step` applies them (`ApplyDevInput`, `DevOps`) before `devPre` on the tick the frame lands, so every machine, the `InputLog`, the rejoin Backlog and a desync replay agree. Solo never sets them (goldens unchanged). A dev input sets `Raid.Dev.Used` (hashed only when set) for the rest of the raid; At the end of such a raid `HlGame.EndDevRaid` banks nothing for anyone (no scrap, level, wear or death; the in-raid mark cleared, "Dev raid: nothing banked"), and `HlGame.Save` moves the rest of the session's disk writes to a temp folder (`SandboxDevRaid`). While the console is open in a net raid `HlRunner.DevMuted` stops `Input.Poll`, and closing it calls `HlInput.ClearLatched`. Every machine toasts what the host's dev input did (`HlHud.HostDevNote`), skipped while fast-forwarding. Each console command has a `DevConsole.NetPolicy` (Any, Lobby, HostRaid, HostLobby, Off; table in `hardlight.md` Dev tools). The desync report JSON does not list the dev bytes yet. |
| Setup sent | `RaidSetup`: seed, district seed, level, players, a flag byte (bit 0: a changed `HlMoveTune` follows as an FNV hash of the sorted field names, a count byte and that many floats in name order; 0 = the default tune, no extra bytes; a hash or count mismatch makes `R.Setup` throw and `NetClient` refuse with VersionMismatch rather than wait in the lobby), `LevelPlan`, each pilot's `Loadout` (parts, wear, Mk, 3-byte hand, 4 Netsight levels, the 8-byte crate pool). Every machine builds the same `Raid` from it. |
| Timing | `NetConfig`: `MinDelay` 4, `MaxDelay` 12 ticks (input delay from the slowest RTT), `HashEvery` 60 ticks, `StallAfter` 0.25 s, `HostSilence` 5 s, `RejoinWindow` 60 s, countdown 3 s, `MaxPilots` 2. |
| Late input | `LateRule.Repeat`: the last input repeated, with the power press, the dev op and the Flag cleared. When the host's input delay shrinks, `NetHost.PutLocal` writes over a tick that already holds a host sample; `KeepDev` keeps that sample's dev bytes (an op that does not fit waits for the next sample), so a console command is never lost; `KeepFlag` keeps an unsent Flag press the same way (the older press wins if both have one). |
| Crew Flag echo | The sender is authoritative (review R1-2, 2026-11-08). `HlInput.PressFlag` takes one press at a time, and none from a dead mech or outside Playing; `HlRunner` echoes it on the press (`FlagBoard.Echo`, 15-tick gap on the local tick) and a press the echo refuses (gap, autopilot, `ScriptedInput`, dead) is dropped (`HlInput.DropFlag`), as is one pending when the mech goes muted or dead, so it is never sent later. `Flag` byte: bits 0-2 kind, bit 3 from the map, bits 4-6 the pilot's press counter (0..7), bit 7 the point is in `Px..Pz` (the press point whenever no hand slot is cast that tick; on a cast tick a map flag keeps the bit and shares the cast's map cursor in `HlInput.Read`, `FlagBoard.Stamp` and `NetHost.KeepFlag` alike, and a crosshair flag clears it and falls back to the aim point). The echo is matched to its frame by slot and press counter, not by tick or order; an echo with no frame is taken back after 45 ticks (`FlagEnd.Lost`). The frame keeps only `FlagBoard.FrameGap` 7 ticks (15 minus `MaxDelay - MinDelay`), so a delay change never drops a press the sender accepted; it only stops a hacked guest's spam. |
| Desync | Peers exchange `StateHash` every 60 ticks; a mismatch produces a `DesyncReport` (tick, slot, hashes, build, last inputs). |
| Rejoin | A dropped guest returns by code and token to the same slot and fast-forwards from the host's `InputLog`. |
| After a raid | The room returns to its lobby instead of closing (kr0, 2026-11-07). Each machine calls its own `NetHost.EndRaid` / `NetClient.EndRaid` when its raid leaves Playing, so both end on the same tick and no message is added (no message is added; Protocol is the build's own): Phase goes to Lobby, frames and live peers clear, Ready clears, pilots who dropped during the raid leave the list, `Quiet` resets and the lobby broadcasts again. A client still stepping its last frames ignores Lobby messages; once in the lobby it drops Frame and Backlog; the host drops late Input and Hash. `HlGame.ShowGarage` makes the report's Continue lead to the co-op garage (BACK TO LOBBY) while a partner is in the room; if the partner left, a toast and the solo garage. The host stays host; each lobby rolls a new seed. **Left behind:** a pilot who rejoins after the host's EndRaid gets a lobby slot, never a Start (the old slot is gone and no slot comes back), and a guest that missed the end tick (a fast-forward stepped over the end event, or a resync asked after the host ended) gives up its raid after `NetClient.LobbyGiveUp` (2 s) of Lobby messages with no frames queued. `NetClient.HostInLobby` marks both; `HlGame.LeftBehind` then ends the raid the host-ended way (plan 8b: no death, nothing banked, InRaid cleared) with a toast and the co-op or solo garage. A net raid that left Playing without its end event running (`HlGame.MissedTheEnd`) runs the normal end path from `Raid.State`. |
| Flow | `NetFlow` is a pure state machine on an injected clock (sign-in 10 s, create or join 15 s; no retry on full room, version mismatch or closed host); `NetCode` formats the join line; `NetLink` is the one object the UI talks to; `HlNetBoot` is the headless test boot. |
| Layering | The runner reads frames through `INetFeed`; Net never references Runtime. The solo path never touches Net. |

## 8. Save and codes

- **File:** `persistentDataPath/hardlight/player-<n>.json`, written by `HlSaveStore` to a `.tmp` file and then moved or replaced; a bad file is moved to a backup path.
- **`CampaignSave`** (Core): `CurrentVersion` 3 (3: blueprints gone, `NewIds` added); public fields for `JsonUtility`: bank, owned parts (wear, Mk), six fitted parts, level, highest, climb seed, `InRaid` (a file left set is a death), records, Netsight hand, `NetMk`, `NetUnlocked`, `HandOpen`, `NewIds` (what a salvage crate gave that the garage has not shown: part ids, `supply`, `slot3`). A version 2 file's `Salvaged` list is ignored (the field is gone), owned and fitted parts stay owned and fitted, nothing is refunded.
- **`Validate(rules)`** returns null or the reason for any out-of-range value (version, bank, level, seed, parts, wear, Mk, hand, unlocks, fitted part in the wrong slot); a failed file is not loaded.
- **`Migrate()`** raises older versions: a version 1 hand resets to the default and `HandOpen` to 2; missing arrays take defaults; a hand with a removed power is rewritten by `Loadout.MigrateHand`; a moved part is refitted.
- **`CampaignCode`**: prefix `HL1-`, base64url of a compact binary (version byte 3, level, highest, bank, seed, records, fitted and owned part indexes into `Parts.All`, hand, Netsight levels, Supply unlocked, open slots; version 2 codes carry a salvaged list that is read, checked and dropped) with an FNV-1a 32-bit checksum; `Decode` builds a save and runs `Validate`; versions 1 and 2 still read. Reordering `Parts.All` means a new code version.
- **`NewIds` is not in the resume code.** The New chips are a garage marker, not a garage state: pasting a code loses them (the items themselves stay owned).
- **Rule for a change:** any new save field bumps `CurrentVersion`, gets a default in `Migrate`, a check in `Validate`, and a row in `CampaignCode` if it is part of a garage state.
- **Settings** (`hl.camera`, `hl.music`, effects volume) are local preferences, outside the save.

## 9. Rendering and shaders

- **Pipeline:** URP; the ink look is built at runtime by `Hardlight.Ink` (`InkLook`, `InkVolumeFactory`, `InkUiArt`, `Shapes`, `Breaker`) and the feel-side `HlLook`/`HlInkPass`.
- **Shaders** (`Hardlight/Shaders/`): `HlInk.hlsl`, `HlInkLit`, `HlInkOutline`, `HlInkJfa`, `HlNeon`, `HlNeonHalo`, `HlNetMark`, `HlNetsight`, `HlPodBeacon`, `HlShard`.
- **`HlShaderRefs`:** a ScriptableObject in `Resources/HlShaderRefs.asset` that keeps the shaders found by name in a player build; `Required` lists the names code asks for; `HlShaderRefs.Find` is the only way Runtime gets a shader; `Missing()` returns names the asset lacks.
- **Meshes:** `HlMeshRefs` and the Tripo kit (`TripoKit`, `TripoRig`) load GLB art through a refs asset built by Hardlight > Build > Rebuild Mesh Refs; no new `Resources.Load` calls.
- **Preflight shader check:** `HlPreflightShaders` (Editor) reports shader and material problems from the menu (Hardlight > Build > Preflight Shader Check) or in batch with `-executeMethod Hardlight.Runtime.HlPreflightShaders.Run -hlPreflightOut FILE`; `HardlightShaderTests` fails if `Required` and the asset drift.
- **Rule:** shaders hold no game rules; a shader reads data a view gives it.
- **Mech skin** (2026-11-07, tech-artist): `HlInkLit` has `_SkinTag`, `_SkinLight` (alpha 0 = off, the old look), `_SkinGlow` and `_SkinRim` (a hard two-step fresnel edge in the tag colour, 0 = off); the bake's most saturated pink and cyan, read before the crew grade, are repainted in the pilot's neon and added to emission (no new pass, keyword or variant). `MechSkins` in `TripoRig.cs` holds the table (default `Night Krew`: graphite body, near-black frame, neon by pilot; `Krew pink` = the old look) and `TripoRig.Attach(b, pilot)` paints each rig; two glowing back vents are skin parts on the torso. A/B: `MechSkins.Selected = 1; TripoRig.RepaintAll()`. The sniper (`EnemyViews/SniperView.cs`) is primitives after the canon turnaround with two-bone legs and arms (`SniperPose`, tested in `MechSkinSniperLookTests`).

## 10. Testing

| Assembly | Mode | Folder | Covers |
| --- | --- | --- | --- |
| `Metr0niks.Core.Tests` | EditMode | `Core/Tests` | Shared rules once per profile (`TestProfiles`), determinism kit, campaign, save, code, Netsight levels, contract plan and pay (`ContractPlanTests`), the salvage crate's pool, pick and apply (`SalvageRulesTests`), the Uplink part and cost (`UplinkAntennaTests`), a v2 save and code that still load (`ItemPartTests`, `CampaignCodeTests`). |
| `Hardlight.Tests` | EditMode | `Hardlight/Tests` (incl. `QA/`) | Contracts (`HardlightContractTests`; `HardlightContractMeasure` is explicit, a blocks-per-raid measure), garage mech, screen and crew (`HardlightGarageViewTests`), pause and contract strip (`HardlightPauseTests`), sim rules, the salvage crate in the sim (`HardlightSalvageTests`: no Elite, empty pool, a pilot with everything, carrier only, pickup for the toucher, nearest needy mech, enemies and downed mechs cannot take it, co-op, death, extract, `CrateLost`, hash, wire) and its text (`HardlightSalvageViewTests`), the antenna's gain and cost (`HardlightUplinkTests`), golden hashes, tune data (`HardlightTuneDataTests`: defaults, hash, replay, wire), nav derivation (`HardlightNavRulesTests`: footprint and cells per body, `NavFoot`, `NavClear`, `NavMaxUp`), Elite fit (`HardlightEliteFitTests`: gap widths, wide route, rubble, overhang at the top cell, no-Elite raid byte-identical, `NextNode` and its fallback, drop-ins), replay, enemies, Netsight, items, co-op, camera and shader checks, QA runner. |
| `Hardlight.Gen.Tests` | EditMode | `Gen/Tests` | Generator and mesher. |
| `Hardlight.Feel.Tests` | EditMode | `Runtime/Feel/Tests` | Event-to-cue maps and effect caps. |
| `Hardlight.LabTests` | EditMode | `Tests/Lab` | Lab hooks, showroom, move tune. |
| `Hardlight.NetTests` | EditMode | `Tests/Net` | Frame buffer, host and client over `LoopbackNet`, flow, codes. |
| `Hardlight.DevTests` | EditMode | `Dev/Tests` | Dev console commands. |
| `Hardlight.PlayModeTests` | PlayMode | `Tests/PlayMode` | Loop, heavy timing, menus, Netsight, items, pods, props, net, big district. |
| `Hardlight.LabPlayTests`, `Hardlight.DevPlayTests` | PlayMode | `Tests/Lab/PlayMode`, `Dev/Tests/PlayMode` | Lab and showroom scenes, dev console in play. |

- Test counts (verifier, 2026-11-07): EditMode `Hardlight` 850 (838 pass, 12 skipped); PlayMode `NetPlayTests` 8 and `NetsightPlayTests` 2, all pass. Other PlayMode suites: see `BOARD.md` for the last run.
- A rule gets an EditMode test in `Hardlight.Tests` or Core; a Player moment that hangs on input timing or physics gets a PlayMode test driven by `HlRunner.ScriptedInput` first, then Input System `InputTestFixture` for the input layer itself.
- `npm test` runs the Node checks, including both `layering-check.mjs` files; it does not run Unity.
- Run Unity from WSL (`.claude/skills/metr0niks-unity/SKILL.md` section 4, inside `unity/`): `unity status`, `unity recompile`, `unity command test run --mode EditMode --filter Hardlight`, PlayMode with `--mode PlayMode --async_tests true` then `unity command test status`, `unity command console get --level error`. QA uses a `play.lock` file because the Editor is shared.
- A rule change re-records the golden hashes (section 3) in the same commit.

## 11. Performance and build

| Budget | Value | Source |
| --- | --- | --- |
| Frame average / p99 / worst | 16.7 ms / 33.4 ms / 250 ms after a 3 s warm-up | `tools/playtest/preflight-budgets.json` |
| Frames over 50 ms | at most 5 in the measured raid | same |
| Boot to title / drop-in to first tick / raid build | 15 s / 6 s / 3000 ms | same |
| Build folder / reserved memory | 600 MB / 2048 MB | same |
| Errors, exceptions, bad shaders | 0 | same |
| Sim step with 2 mechs | median under 1 ms per tick, scaled by an in-process calibration loop | `HardlightCoopTests.FastForward_CostPerTick...`; a 5-minute fast-forward must stay far inside real time |

- Build: `HardlightBuild.Windows` (`-executeMethod Hardlight.Runtime.HardlightBuild.Windows -buildOutput DIR -hlBuildId ID`); scripts in `tools/playtest/` (`build.ps1`, `preflight.ps1`, `smoke.ps1`).
- Preflight: `HlPreflightProbe` runs in the player with `-hlpreflight PATH` (seed `-hlseed`, default 4242; seconds `-hlpreflightsecs`, default 90) and writes a JSON report; `preflight.ps1` compares it with the budgets and the hash.
- Hot paths avoid allocation (`StateHasher` is a struct passed by ref; the nav caches neighbours after a 30 ms hitch on the big district).
- The budgets were set on kr0's PC at one build (`d569751`); no lower-spec machine target is stated: **unverified**.

## 12. Technical risks and open questions

| Risk or question | Note |
| --- | --- |
| Float determinism across machines | `StateHash` is same-build only; Mono and IL2CPP or console builds can differ in `System.Math`. Host and guest must run one build id. Cross-platform lockstep is untested beyond Editor and a Windows player: **unverified**. |
| Constants still `const` (TDD-D28) | `MechScale` and the four ranges are per-raid data now; the district size, enemy bands, pods and the rest are still `const`. Moving them would need their own fields, sliders and hash terms. `PileReach` does not follow `MechScale`. |
| Net tune source | `NetLink.TuneSource` (set by `HlGame` to the runner's `Tune`) feeds `NetHost.TuneSource`, read when a raid is set up; the dev `tune` is refused while a session is live, so set it before hosting. |
| `RulesProfile` not in the log | The Lab edits `RulesProfile` but `InputLog` and the Setup message carry only the `HlMoveTune`; a non-default profile cannot replay or reach a partner. |
| Nav sizing (TDD-D28 part 2, 2026-11-06) | Measured on seeds 4 to 8: baking at `NavClear` 8 (the Bulwark's 8 cells) instead of 11 adds 0.13 % nodes and 0.13 % reachable floor (`tuning-runs/2026-11-06-nav-sizing.md`), so 11 stays and the derivation is pinned by test. |
| TDD-D29 wording | D29 names `Hardlight/Sim/Qa`; the runner lives in `Hardlight/Tests/QA`. Move it or amend the decision. |
| Namespace vs folder | `Hardlight.Net` assembly uses the namespace `Hardlight.Netplay`; the layering check names both. |
| Profile not in the hash | The state hash and net handshake do not include the `RulesProfile`; add a profile id when a second profile ships. |
| Salvage crate economy (GDD-D88) | Uniform pick ignores rarity: a 15-scrap common counts like a 140-scrap epic, so a free epic can come from a level-1 crate, and repeated climbs can farm free items (exploit-hunter re-run `2026-11-08-crate-random-item` is due). Co-op: the toucher decides whose save gets the item, so a partner can take it. The Bandwidth totals with the antenna are unswept. The crate model on the Elite's back, the antenna model and the open cue are the juicer's and still plain. |
| Ability locks | The sim does not enforce Netsight locks; they live in the save and `Validate` (hardlight.md gap). |
| Relay hosting | Same Unity Cloud project for now; GCP or own relay is an open proposal (TDD-D30). |
| Up to 4 pilots | `MaxPilots` is 2; 4 is behind a flag with art and balance not done. |
| Co-op dev console (protocol 4, 2026-11-08) | Verified over loopback only: host dev bytes land on the same tick on host and guest with equal hashes, survive a delay shrink, replay from `InputLog` and through a rejoin (`NetCoreTests` 46/46, `NetPlayTests` 8/8, `DevPlayTests`, `DevRaidSavePlayTests` 2/2). No two-build or Relay run: **unverified**. The desync report JSON (`HlGame.Coop.cs`) does not print the dev bytes (R1-8). `HlGame.SaveDirOverride` is static, so in the Editor a dev raid's temp save folder lasts until the next domain reload (R2-4). |
| Test counts and CI | Unity tests run by hand through the CLI; there is no CI run of them: **unverified**. |
