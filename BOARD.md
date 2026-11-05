# Metr0niks board

Read first, update last. One page: the full detail of every plan and note up to 2026-11-03 is in [archive/board-2026-11-03.md](archive/board-2026-11-03.md).

## Goal

Build Metr0niks in Unity (`unity/Assets/Hardlight`, shared rules in `unity/Assets/Core`). `design/gdd.md` is the rules and describes Hardlight only; the voxel game is frozen in `design/legacy/` and `unity/Assets/Legacy/`.

## Next for the crew (from the GDD rewrite, GDD-D74, D75)

| Task | Who | Notes |
| --- | --- | --- |
| Blackout rule: every enemy in a 24 m circle shuts off for 10 s, drones fall, bosses shut off for 3 s | architect, implementer, juicer | The sim still blinds. Needs a test per rule. |
| Netsight abilities: hand of three picked and upgraded in the garage (Mk II 35, Mk III 70; cost down 15% a level), in the save | architect, implementer | Values are proposed; kr0 may prefer effect upgrades |
| Remove the Structural mark id from the code | implementer | Kept as a dead id in `Bandwidth.cs` and the save |
| Sector condition Blackout renamed Night | implementer | Core `Levels` |
| `level-design.md` and `city-planning.md` match the GDD (five bands, generated district) | architect | Both still describe the voxel map and the megacity |
| Lore ids for the roster names (riot drone, police walker, rooftop sniper, tick drone) | kr0 decides, then architect | `design/proposals.md` |

## Blackout shutoff and Structural mark removal: plan

Rules: GDD Netsight table, Edge cases (Blackout on bosses/mechs), GDD-D74, D75. Sim files are `unity/Assets/Hardlight/Sim`. Unity skills: `unity:unity-test`, `unity:unity-code` (Sim has no engine types). No new package.
1. **Shutoff (Sim).** `Enemy.Off` (s, hashed only when > 0, like `SlowT`) and `Enemy.OffFall` (drone drop, not `Dropping`, which makes it untargetable). `Blackout` gets an `Id` (hashed). `updateBlackouts` sets `Off = max(Off, circle.T)` for every living, landed enemy inside 24 m each tick, so a late entrant is off until the circle ends and survivors reboot together; overlap = longest timer. `updateBot`: after `Dropping`/`KnockT`, `Off > 0` ticks down and returns (no AI, `Wind = 0`, `Cd` frozen, no orbs, no charge, no pod pickup: `RaidPods` skips `Off > 0`; a latched tick stops damaging). Drone inside: falls with `Vy`, lands on the floor, stays hovering-disabled at ground height until reboot, then climbs to hover alt. Walker, Bulwark, Sniper, Tick: `Fall()` and stop. Boss: first contact with a circle sets `Off = 3 s` (30% of `BlackoutTime`, new `HlTune.BossBlackoutFrac`) and a `BlkImmune` id so the same circle cannot re-shut it. Damage and Perfect stagger stay normal (`Stag` still ticks).
2. **Remove sight rule.** Delete `InBlackout` use in `SightAt` and `HlTune.BlackoutSight`; keep `SightAt` only if Night uses it (see question). Update the Sniper blind test.
3. **Hash and events.** Hash: `Off`, `OffFall`, `BlkImmune`, circle `Id`. Add at the END of `HlEv` (no renumbering): `EnemyOff` (A enemy, B kind, V seconds), `EnemyOn` (A enemy), `DroneDown` (A enemy, XYZ landing). Re-record the golden hashes (level 1 solo, `NetCoreTests`) in one commit that says why.
4. **Structural mark out.** Delete `District.Marked`, `MarkNearestPillar`/`NearestPillar`, its hash line, `HlEv.ChunkMarked`, `HlPowerFx` cracks, `NetsightView.CursorPillar`, `NetsightArt.Mark()`, `HlHud`/`NetsightView` colour, name and verb branches. `Power` keeps id 2 as `Retired2` (never cast; `Cost` 0). Migration already works with no version bump: `Loadout.InHandSet` rejects 2, `CampaignSave.Migrate`/`Campaign` call `MigrateHand`, `CampaignCode` runs `Validate`. Add one test per entry point with a saved hand `{1,2,5}` -> `{1,5,4}`, and a code carrying 2.
5. **Night rename.** Core `Levels.Condition` has only Reinforced, HeatWave and ScrapStorm: there is no Blackout condition in any `.cs`, so there is nothing to rename in code; only the Loadout/CampaignSave comments mention it. Do not add Night (see question).
Tests (EditMode, `Hardlight/Tests/HardlightBlackoutTests.cs`, one rule each): every kind shuts off; drone falls then stays landed and disabled; entrant shuts off on contact; disabled cannot fire/charge/plant/take a pod; damage and Perfect stagger work; reboot at circle end; boss 3 s once per circle, riders full time; overlap longest; mechs, pods, city unaffected; determinism (same seed and inputs, same hash); Structural-mark migration. Remove Structural tests in `HardlightNetsightTests`, `QaPolicies`, `HardlightFeelTests`. Juicer reads `EnemyOff/On/DroneDown` in `HlBlackoutFx`, `FeelCues` (drone whine then silence, per GDD audio list), `ActorViews` (dark, dim emissive while `Off > 0`; no new art).
**Player moment:** a swarm of drones plummets out of the sky, the street goes quiet, and I walk through frozen walkers shooting at will. **Fun criteria:** the cast reads as a clear, instant payoff; 10 s feels like a window that ends before I get bored; the boss shrug reads as resistance, not as a bug; it is worth 40 Bandwidth but does not trivialise a wave.
**Claims.** Implementer: `Hardlight/Sim/{Raid,RaidEnemies,RaidPods,RaidSniper,RaidTick,RaidBoss,RaidBulwark,Bandwidth,District,HlEvents,HlTune}.cs`, `Core/Campaign/{Loadout,CampaignSave}.cs`, `Hardlight/Tests/**`, `Core/Tests/**`. Juicer (after Sim lands): `Hardlight/Runtime/{NetsightView,HlHud,ActorViews}.cs`, `Runtime/Ui/NetsightArt.cs`, `Runtime/Feel/{HlPowerFx*,HlBlackoutFx,FeelCues,HlFeel,HlSynth}.cs`. Out of scope: Netsight upgrades, garage hand picker, level-design.md, city-planning.md.
**Specialists:** game-feel (plan mode, now); exploit-hunter (brief: pods, Bandwidth, shut-off tick latched to a mech, boss immunity per circle, Blackout on spawn drop-in point); narrative-consistency: none.
**Questions for kr0 (no rule changed here):** (a) a circle with 3 s left: does a late entrant shut off for 3 s (planned) or the full 10 s? (b) a tick latched to a mech: released, or frozen and harmless on the mech? (c) Night is in the GDD condition table but not in code (the Hardlight raid has no conditions beyond three Core ones): add it as a separate slice? (d) a Sniper on its perch stays perched while off, yes?

**Implementer note (2026-11-03, Sim and tests only; Unity was not available, nothing compiled or run).** Rules as kr0 answered (GDD-D76, D77): circle 24 m, 10 s, 40; a circle shuts each enemy off once (`Blackout.Hit` id set, also the boss immunity); late entrant = circle time left (min 0.5 s); lands inside = at most 3 s; boss = 30% clamped to time left; reboot grace 0.6 s and charge or wind-up reset; Perfect kill on a shut-off enemy pays the normal half (RaidCombat `killBot`); Perfect heavy pays +10 Bandwidth only on a hit (`perfectPays`). Changed: Sim `{Raid,RaidEnemies,RaidBoss,RaidBulwark,RaidSniper,RaidTick,RaidPods,RaidCombat,RaidItems,District,Bandwidth,HlEvents,HlTune}.cs`; Core `Campaign/{Loadout,CampaignCode}.cs` (a code carrying hand id 2 now migrates before Validate); tests `HardlightBlackoutTests.cs` (new), `HardlightNetsightTests`, `HardlightEnemyTests`, `HardlightFeelTests`. Views edited only to keep compiling (juicer to review): `NetsightView`, `NetsightArt`, `HlHud`, `NetsightScreen` (marked-pillar markers deleted), `HlPowerFx` (crack hook), `FeelCues`, `HlFeel`. `HlBlackoutFx` still calls `Raid.InBlackout` (kept) and its comment mentions the old sight rule. Golden hashes (`HardlightGoldenHashTests`) are stale: the chunk Marked hash line is gone, so every hash moved; re-record after the tests pass.
Sim events for the juicer: `EnemyOff` (A enemy, B kind, XYZ, V seconds), `EnemyOn` (A enemy, B kind, XYZ), `DroneDown` (A enemy, XYZ landing), plus the existing `BlackoutStart`, `BlackoutEnd`, `Stagger`, `EnemyHit`. Read `Enemy.Off` (> 0 while shut off) and `Enemy.OffFall` for the dark look.

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Ink look v2 (tech-artist, kr0 2026-11-05: "make all the recommended changes") | `Hardlight/Shaders/HlInkLit.shader`, `HlInkOutline.shader`, `HlInk.hlsl`, new `HlInkJfa.shader`; `Hardlight/Ink/Render/**`; `Runtime/Feel/HlLook.cs`, `Runtime/TripoKit.cs`, `Runtime/HlRunner.cs` `InkGrade()` only; `Settings/PC_Renderer.asset` SSAO radius; new `Tests/InkLookTests.cs` | Building all 10 findings of `feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md` behind `HlLook.InkV2`. `ActorViews.cs`/`EnemyView*` stay with the Hardlight lead (change request) |
| Hardlight music and sounds | `Runtime/Feel/HlMusic.cs`, `Runtime/Ui/BriefingScreen.cs`, `Resources/HlAudio/`, `Tests/HardlightMusicTests.cs`, hooks in `HlGame.cs` | On main (ac03d27), not yet compiled or tested in Unity. Waiting on kr0's marks at https://claude.ai/artifact/XpSsAarVnD3xXhjaPQ8Hv1 and the lead's clip bank |
| Hardlight lab (movement and combat) | `unity/Assets/Hardlight/Lab/`, `Tests/Lab/`, `Scenes/HardlightLab.unity`; notes in `feedback/human/lab/` | Pushed; waiting for kr0's play and notes |
| Hardlight UI review (design only) | none | Page published 2026-11-03: https://claude.ai/artifact/Mtp1t3PtjXwtA7MKQwGgf7 . **kr0 marked (2026-11-03 19:41Z):** `feedback/human/2026-11-03-hardlight-ui-marks.md`: title A (animated diorama backdrop), garage B, briefing A, extract A, report A, pause A + settings B, Netsight fix (Tab toggles, Esc only pauses), five of six rules kept. Spooky J and Dz33 proposed in `lore/_proposed/`; character sheets ASSET-036 to 038 round 1 in review at https://claude.ai/artifact/T8h1bF2bPqigWzee6aY5K7 (`art/reviews/ASSET-036-038-crew-r1.html`); Dao and Spooky J second takes and the Netsight ink concept ASSET-039 not run (Scenario rate limit, one image per ~55 min), prompts ready. For the Hardlight lead to plan when kr0 schedules UI work. Handoff if moving orgs: `research/2026-11-03-hardlight-ui-review/HANDOFF.md` |
| Hardlight phase 2 | none yet | Plan: `decisions/2026-11-02-hardlight-phase-2-plan.md`. Roster (sniper, tick drone, Bulwark, wave-3 boss), legacy split, Netsight redesign and mech 6.5 m are built; items pack A and QA passes continue |
| Shared rules core (TDD-D26) | `unity/Assets/Core/**` | Accepted by kr0, built through stage 6: `decisions/2026-11-02-shared-rules-core.md` |
| Metro Lab (generative metropolis) | `unity/Assets/MetroLab/**` | Paused. Expansion, scale and ink pass Done (2026-11-02, EditMode 532/532) |

## Blackout slice status (2026-11-03)

Sim and tests pushed in 91e77c5, **not compiled or run in Unity** (no CLI in the authoring environment). Reviewer round 1 (`feedback/synthetic/2026-11-03-blackout-shutoff-review.md`): no compile error found by reading; rules match GDD-D74 to D77.

- **Blocker for a green run:** re-record `Level1Solo` and `Level3Pair` in `HardlightGoldenHashTests.cs:17` (and check `NetCoreTests`) after `unity recompile` and the new tests pass. Reason: the district hash dropped the mark term and a Perfect pays Bandwidth only on a hit.
- **Check first if a test fails:** `HardlightBlackoutTests.cs:234-241` (pod control case may need a horizontal pickup check) and the tight exact-position tests at `:69-81`, `:129-141`.
- **Juicer next:** off glyph on every enemy kind, boss resist cue, drone fall 1.2 to 1.8 s, music duck, 2 s reboot warning; stale text: `NetsightScreen.cs:162` "MARKED PILLAR", `HlEvents.cs:62`, `HlBlackoutFx.cs:38`, dead `AddCrack`, `HardlightNetsightTests.cs:26`.
- **Still to build:** Netsight ability upgrades and garage hand picker (GDD-D75); Night sector condition (own slice).

## RAG and lore system (2026-11-04)

Doc: `tools/rag/README.md`. Every agent prompt starts with `npm run rag:context`; `npm run rag:eval` (in `npm test`, baseline `tools/rag/eval/baseline.json`) benchmarks retrieval, skill `rag-eval`. Corpus adds the decision logs and kr0's verdicts. NPCs: Voice (Personality, Speech, Behavior), Backstory, relation `flag`s; `npm run lore:npc`. Generate 5, keep 3: lore-writer `generate` mode, new `critic` agent, `npm run lore:critic`. First run: Dz33 voice profiles, critic failed 1 of 5, kept 1, 3, 5 in `content/text/_proposed/2026-11-04-dz33-voice.yaml` (proposed). Review: `feedback/synthetic/2026-11-04-rag-critic-review.md` (fixed: synonym overfit, held-out set, size and possessive false results, quote escaping, round-2 merge, unreviewed ranking).
- kr0 picked Dz33 voice 1 (deadpan auditor), now in `lore/_proposed/char.dz33.md` (proposed).
- **kr0 decides:** Relationship flags may be one-sided (default; only ally or friend vs enemy warns).
- **Next:** lore-writer `curate` run to fill voice profiles and flags for Dao, Spooky J and the crew hacker; kr0 confirmed Dz33 is the crew hacker (2026-11-04): `char.crew-hacker` retired and merged into `char.dz33`; the Runner entry summary still says "placeholder name".

## Reference art and lore curation (2026-11-03)

Front doors for agents: `art/CANON.md` (canon art by asset and lore id, with tags) and `lore/INDEX.md`, both generated by `npm run index:build`; `index:check` now runs in `npm test`. Specs take `tags` and `canon_tags`; `npm run art:find` matches and prints them. kr0 marked the handoff art on the Hardlight Reference Sheets page (https://claude.ai/artifact/F8uDKj1rCLpBJydcgUmspU, tabs Ink, Originals, Questions); keeps are canon as ASSET-040 (six ink prototype boards, `art/ink/canon/`) and ASSET-041 (Tim-o sheet, poster, hero); drops are in `_retired/` folders. Marks and answers: `feedback/human/2026-11-03-handoff-art-marks.md`. From the answers: roster lore ids canon (LORE-D4), phones rejected (GDD-D78), Warden stays the boss, Netsight values and boss Blackout resistance kept, tester builds to itch.io when kr0 says go. Still open: story names, and rewording LORE-D1 (government colours). The Hardlight ink boards (Ink tab) were not marked, so they are not canon.

## Pre-itch preflight (2026-11-04)

Run before every itch push, or any time: `powershell -File tools/playtest/preflight.ps1 [-Editor]` on a built Hardlight Windows player (`build.ps1 -Only win -Preflight`; a Hardlight `-Push` runs it first). It plays a seed-4242 solo autopilot raid for 90 s (`Runtime/HlPreflightProbe.cs`, only with `-hlpreflight`) and checks boot and load times, frame times, hitches, memory, log errors, broken shaders and the pinned tick-3600 state hash; `-Editor` adds the shader compile check (`Runtime/Editor/HlPreflightShaders.cs`) and the golden-hash EditMode tests. Pass lines: `tools/playtest/preflight-budgets.json`. After a deliberate sim change, re-pin with `-RecordHash`. First run on kr0's PC (e20683a): GO 3 of 3, 6.7 s boot, 2.2 s drop-in, ~720 fps, 0 errors, hash identical. Not covered yet: bosses and later levels (the 90 s run ends in wave 3), slower PCs.

## Ink look review (tech-artist, 2026-11-04)

New crew agent `tech-artist` (kr0 approved 2026-11-04). First review: `feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md`, refs in `research/2026-11-04-ink-shader-approach.md` (It's All Over recipe, jump-flood outlines, Jet Set Radio in ink). Top: jump-flood actor silhouettes, one-sided depth edge in `HlInkOutline.shader`, two tones not three in `HlInkLit.shader`, crew colour blocks, hatch from SSAO. Not built: waits for kr0; lead-owned files (`ActorViews.cs`, `EnemyView*`) go as change requests.

## Review Desk (2026-11-04)

kr0's one page for marks: https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i (`review/README.md`). Built from the repo (art specs in review, `_proposed` lore and text, Proposed decision rows, `review/questions.json`, proposals open calls, canon); `npm run review:list|build|apply|check`. First build: 67 open items, 20 canon. Old review pages are read-only history (`review/library.json`).

## Open for kr0

All of these are also on the Review Desk.


- The story's names and whether the climb ever stops resetting; accessibility beyond reduced effects (`design/open-questions.md`). Audience answered 2026-11-03: fun, arcade-like, good music (Sonic, Jet Set Radio, Risk of Rain, GameCube mech games, a little MegaMan); not yet written into the GDD.
- LORE-D1 needs rewording: government colours are white, blue and sodium orange, and its robots turn red with red lights.
- Gemini key fails at the cloud proxy, so `lore:cowrite` and `art:gemini` have made no live call.
- Which Unity Cloud project hosts Relay; tester builds go to itch.io once kr0 says go.

## Last 5 decisions

- GDD-D75 (2026-11-03, kr0): Netsight abilities picked and upgraded in the garage; bosses resist Blackout; story in scope (Metr0polis, State and Megacorps).
- GDD-D74 (2026-11-03, kr0): the GDD is Metr0niks, Hardlight only; voxel content in `design/legacy/`; Structural mark removed; Blackout redefined; procedural maps in scope.
- GDD-D72 (2026-11-02, kr0): Tab toggles Netsight; camera views in Settings; mech 6.5 m.
- GDD-D59 to D67 (2026-11-02, kr0): death reset for the prototype, new seed every game, half scrap on normal kills, pods expire, one enemy roster, names kept.
- TDD-D26 (2026-11-02, kr0): one shared rules core with Hardlight as the reference.

- 2026-11-03 implementer (blackout-fix): 91e77c5 compiled with zero CS errors; EditMode Hardlight+Core green except two items owned elsewhere (FastForward perf is 1.8 ms/tick on this loaded machine; Autopilot_AtLevelThree boss test fails after the fix2 merge, boss HP 900 and x0.6 outside weak windows). Golden hashes re-recorded (Blackout shutoff, GDD-D74 to D77). Shut-off enemies render lights out (ActorViews.ShowOff). Dev console: `cast blackout ahead 30`, `log state` shows `enemies.off`; scenario `blackout-cast`: 8 of 9 off at 5 s, 1 at 9 s (landing cap), 0 at 14 s. Sim events for the juicer: EnemyOff, EnemyOn, DroneDown, BlackoutStart.

## Hardlight big district (implementer, 2026-11-03, kr0: "make the hardlight level less dense and physically bigger")

Supersedes "keep the map as it is". `RaidGen` (Hardlight copy only; the web twin in `level-concepts/ink-raid` is untouched, so its hashes no longer match) now builds 400 x 336 m (was 192 x 192): 20 m side streets (16 m clear under awnings), a 34 m deck with a 26 m clear lane between its pillars (88 m canyon wall to wall), a 14 m ramp, an 80 m plaza, 36 m vault and pad. Fewer, bigger buildings (street-level coverage west of the podium 45 % to 31 %, 25 % empty lots, no gap under 14 m, nothing on the map-edge row that would be a closed courtyard). Dressing: crates only where the street across is 18 m open, 97 not 284, dumpsters 14, start rubble 20 at kerbs, AC units spread over the whole map.
- Scaled: spawn 90 / 54 / 150 m, pods 40 to 85 m, straggler range 55 m and re-drop 42 to 72 m, sniper range 33 to 102 m, leap 38 m in 1.1 s (20 m streets), Netsight overview 230 m high, pan 240 m, far plane 1300, ink fog 160 to 680. Wave 1 first contact stays 2.4 s.
- Rule change: the boss straggler recall now drops it near a mech (it used the band drop, 90 m out, so it was a straggler again before it arrived: QA `feel` seed 6 level 3 timed out).
- Perf: `Nav.Neighbour` cached per node and `Nav.Flow` uses Dial buckets (same distances): the flow field went from 30 ms to 2.4 ms on 33 000 nodes; wave 4 fight in the Editor 234 fps, worst frame 27 ms (`DistrictBigPlayTests`).
- Tests: `HardlightDistrictScaleTests` (nav reach, no spawn in geometry, plaza room, dressing off lanes, first contact), `RaidGenTests` (size, 16 m streets, 26 m lane, no narrow slots); goldens re-recorded in their own commits. The QA playthrough suite rewrites `feedback/synthetic/qa/runs/*.json` when run: revert them.
- Not done: no chunk-mesh merging (not needed at 234 fps); GDD and `level-design.md` do not yet state the new size; the Netsight map view was not eyeballed in Play, only its camera numbers changed.

## Asset pack research (2026-11-04, research only)

`research/2026-11-04-asset-packs.md` (plus a review of kr0's 45-pack itch collection: CircuitForms Mech_00 is the best mech fit, Quaternius Downtown and Neon City the best world bases; Asset Store list not readable without kr0's login): no pack matches the ink look; packs only give geometry, rigs and animation. Isometric: no 2D sprite pack (pixel art, no-AI clauses); test a 3D ortho camera if wanted. Mechs: buy-to-test Quaternius (free) and Mech Constructor Heavy (~$14) as animation donors in a lab copy; generate crew and government meshes from canon sheets. Waiting on kr0: `q-art-direction-camera`, `q-mech-pack-test` on the Review Desk. No game files touched.
