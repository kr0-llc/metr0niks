# Hardlight thread coordination (2026-11-30)

Audit of every live thread that changes the Hardlight repo, read-only, at origin/main `7c7d6dca5`. **Agreed by kr0 2026-11-30 20:47Z**, with kr0's 20:09Z call: merge everything to main as soon as it is ready; no release gate, nothing goes to itch or the web until kr0 says "cut release". The ownership table and order are on `BOARD.md` ("Hardlight thread coordination").

## Recommendation

Keep separate threads. One thread would serialize five unrelated streams (sim director, network fix, city-map UI, desk marks, a SailOut prototype) and run out of context. The file overlaps today are small and line-level. The real risks are elsewhere: work that sits only on kr0-linux and has not been pushed, a desk-marks thread that changes game rules, SailOut's Editor-written project settings, and landing order around the op 1 ship playtest.

So: name one **op 1 release owner** (the "Polish the Undercity op and ship" thread), freeze what lands on main in op 1's files until the ship playtest passes, and land the four in-flight pieces in a fixed order.

## (a) What each thread edits now

| Thread | Where the work is | State | Files and areas |
| --- | --- | --- | --- |
| Polish the Undercity op and ship: Uplink director | `~/Developer/Metr0niks-dir`, branch `uplink-director` | 68 files **uncommitted**, base 8 behind main | New `Sim/RaidDirector.cs`; `Sim/{Raid,RaidCombat,RaidConvoy,RaidDeckBoss,RaidDev,RaidEnemies,RaidExtract,RaidLiberation,RaidPods,RaidPropaganda,RaidRelays,RaidRevive,RaidRoster,RaidSniper,RaidTick,RaidVaults,RaidWarden,RaidWorld,HlEvents,HlTune}.cs`, `Net/HlBuild.cs` (protocol), `Runtime/{HlHud,HlPreflightProbe}.cs`, `Runtime/Ui/{ObjectiveStrip,PlayerWords,ReportScreen}.cs`, `Dev/*`, about 25 test files incl. goldens and `Net/NetCoreTests.cs`, spec, TDD, BOARD |
| same thread: director juice | `~/Developer/Metr0niks-dirj`, `uplink-director-juice` | 1 commit `12a43190f`, **not pushed**, 8 behind | `Runtime/Feel/{HlAmbience,HlMusic,RelayFx,VaultFx*}.cs`, `Runtime/Ui/Comms.cs`, `Resources/Text/krew-comms.json` |
| same thread: co-op fixes | `.claude/worktrees/qa-fixes-1`, `qa-fixes-1` | 1 commit `d14f49cb1` **not pushed**, plus 5 dirty files, base **49 behind** | `Net/{NetClient,NetHost,NetLink,NetPeer,NetSession,NgoTransport}.cs`, `Runtime/{HlNetBoot,HlGame.Ops}.cs`, `MissionViews/LiberationZoneView.cs`, `Core/Campaign/Opening.cs`, net tests, spec, TDD |
| Bring the Ops Orbit city map in (slice A) | `.claude/worktrees/zen-hopper-8e3463` | 23 files **uncommitted**, on main | New `Core/Campaign/CityMapState.cs`, new `Runtime/CityMap/`, `Runtime/{HlGame,HlGame.Ops}.cs`, `Runtime/Ui/{CityMapScreen,CreditsScreen,DaoFeed}.cs`, deletes the lab scene and `Lab/OpsOrbit/`, `LabSceneSetup.cs`, spec, TDD; Unity temp folder `Assets/Temp/` untracked |
| Add a sync button to the Review Desk (kr0's 8 marks) | `.claude/worktrees/confident-shamir-477e20` | records commit `aeeb9bb4a` **not pushed**; implementer work uncommitted | `decisions/gdd-decisions.md` (D206 Accepted, new **GDD-D233**), `design/gdd.md`, backlog, text; and game code: `Core/Campaign/{Campaign,Stops,Vows}.cs` (the ? powers rule), `Runtime/Ui/{CreditsScreen,GarageScreen,SafehouseScreen,CollectionScreen,Comms,RaceRadio,PlayerWords}.cs`, new `VowCardFace.cs`, `Resources/Text/{krew-race-comms,lang/en,lang/es}.json`, 12 test files |
| Prototype SailOut + Bell-E | `.claude/worktrees/dazzling-mclaren-c8f927` | M1 on main; toon and wall fixes uncommitted | `Assets/SailOut/**` only, **plus** `Packages/manifest.json` and `packages-lock.json` (adds Unity AI Assistant and AI Inference), `ProjectSettings/{ProjectSettings,QualitySettings,URPProjectSettings,EditorBuildSettings}.asset` (adds WebGL define symbols) |
| Create one sync task for the desk button | none | waiting on kr0 to make the routine | `review/desk.json` only |

Recent resolved threads: none left unmerged Hardlight work that is still live. Old unmerged branches (`fix-cover`, `fix-drift`, `s2-juice`, `slice1-5-*`, the `worktree-agent-*` ones from 2026-11-28, `hazards-b/c`, `claude/foundry-megafactory-wip`) are parked or superseded and are covered by `design/handoffs/2026-11-29-branch-audit.md`. About 60 worktrees on kr0-linux are fully merged and can be cleaned up when kr0 wants.

## (b) Real overlaps and risks, worst first

1. **Unpushed work on one disk.** The director (68 files), its juice, the co-op fixes, Ops Orbit A and the marks commit exist only on kr0-linux. A crash or a wrong `git checkout` loses a day. Fix: each thread commits to its branch and pushes the branch (not main) at each step.
2. **The marks thread changes game rules.** GDD-D233 brings back ? stop powers in `Core/Campaign/Stops.cs` and `Vows.cs`, and reworks five op 1 screens. That is a full-crew change in op 1, inside a thread named for the desk button. If it lands after the ship playtest, op 1 ships untested; if it lands during it, the playtest result is stale.
3. **Ops Orbit A replaces op 1's entry flow.** It rewrites `CityMapScreen` and `HlGame.Ops.cs`, which every op 1 run passes through, and `HlGame.Ops.cs` is also held by the co-op fixes. Same timing problem as 2.
4. **SailOut's Editor-written project settings.** The AI Assistant and Inference packages and the WebGL define symbols would change the Hardlight web build if committed. `876d913c5` already had to drop one Editor-written ProjectSettings change.
5. **Same-file overlaps (line level, all rebasable):**
   - `Net/NetCoreTests.cs` and the protocol number: director and co-op fixes (BOARD already says the second to land renumbers).
   - `HlGame.Ops.cs`: co-op fixes and Ops Orbit A.
   - `CreditsScreen.cs`: marks (Spooky Johnson, Y-Hat) and Ops Orbit A.
   - `PlayerWords.cs`, `HardlightUnknownStopTests.cs`: marks and director.
   - `Comms.cs`: marks (radio trim) and director juice.
   - `design/prototypes/hardlight.md`, `hardlight-tdd.md`, `BOARD.md`: everyone. Main also changed the spec, TDD and `NetCoreTests.cs` since the co-op base, so `qa-fixes-1` will conflict on rebase.
6. **Network sequencing.** Ops Orbit slice D (TDD-D56 messages) needs the co-op fix in `NetClient`/`NetHost` first. The Ops Orbit plan already says D waits; keep it.
7. **Decision ids.** No collision today: main has GDD-D230 to D232 and TDD-D56; GDD-D233 is taken by the unpushed marks commit. Any new row before that push must start at D234.
8. **Editor cap.** At audit time 5 Editors ran (Ops Orbit, SailOut and three utest runners, the utest cap). The director's Unity tests, the marks implementer and Bell-E all still need one. Expect waits on `editor:slot`; that is the cap working, not a bug.
9. **Small:** `Sim/RaidInteriors.cs` is on main without its `.meta`, so each worktree's Editor writes its own GUID (seen untracked in three worktrees). Commit one `.meta` once.

## (c) Ownership and order (proposed BOARD.md table)

| Area | Owner thread | Others |
| --- | --- | --- |
| `Sim/`, `Gen/`, `Net/`, `Net/HlBuild.cs` protocol, goldens, `Core/Rules`, `Core/Det` | Polish the Undercity op and ship (op 1 release owner) | Ask the owner before touching; one-line edits are fine with a note on BOARD |
| `Core/Campaign/{Stops,Vows,Campaign}.cs`, D233 ? powers | Desk marks thread builds it, **lands it before the ship playtest** | Release owner reviews it as part of op 1 |
| `Runtime/Ui/{GarageScreen,SafehouseScreen,CollectionScreen,RaceRadio,CreditsScreen}.cs`, text JSON | Desk marks thread | Ops Orbit rebases its `CreditsScreen` line on top |
| `Runtime/Ui/{CityMapScreen,DaoFeed}.cs`, `Runtime/CityMap/`, `Core/Campaign/CityMapState.cs`, `HlGame.cs` city-map lines | Ops Orbit | `HlGame.Ops.cs` lines after the co-op fix lands |
| `Runtime/Feel/`, `Runtime/Ui/{Comms,ObjectiveStrip,PlayerWords,ReportScreen}.cs`, `HlHud.cs` | Release owner | Marks rebases its `Comms`/`PlayerWords` lines on top |
| `Assets/SailOut/**` | SailOut | **Never commits `Packages/` or `ProjectSettings/`** without a Hardlight compile and `utest --changed` on that tree; Editor-written AI packages stay out |
| `review/`, desk tasks | Desk sync threads | none |
| `BOARD.md`, spec, TDD | everyone, own section only | rebase before each push |

**Landing order on main (kr0 2026-11-30 20:09Z: merge ASAP, release only on "cut release"):**

1. Every thread pushes its own branch at each step, so nothing lives only on disk.
2. The co-op fixes are on main (`c41bddbc3`). The Undercity op thread lands the Uplink director and its juice next, rebased on that (next protocol number).
3. Desk marks (branch `claude/project-thread-rp1bbr`: ? powers GDD-D233, vow cards, credits, radio, REST STOP) rebase on 2 and land.
4. Ops Orbit slice A (branch `claude/project-thread-sny9k4`) rebases on 3, fixes the "Clear the waves" strings, and lands. Then B, C, and D (D's network messages build on the co-op fix already on main).
5. SailOut and Bell-E land any time, `Assets/SailOut/**` only. The Unity AI Assistant and Inference packages and the WebGL define symbols its Editor wrote are never committed.
6. No itch or web push until kr0 says "cut release"; then the Undercity op thread runs the playtest and deploy.

**Every push:** `git fetch`, rebase on origin/main, `npm test` (the hook runs it), and `npm run simtest` for any `Sim/`, `Core/` or `Net/` change, per CLAUDE.md.

## kr0's calls

- Everything merges to main as soon as it is ready; release only on "cut release" (kr0 2026-11-30 20:09Z). This settles the two open calls: Ops Orbit A and the ? powers both land before any release.
