# Metr0niks board

Read first, update last. One page. Everything that stood here before the 2026-12-09 cleanup (every In flight row, Open for kr0 note and plan) is word for word in [archive/board-2026-12-09.md](archive/board-2026-12-09.md) (older: [12-02](archive/board-2026-12-02.md), [11-29](archive/board-2026-11-29.md), [11-21](archive/board-2026-11-21.md), [11-19](archive/board-2026-11-19.md), [11-08](archive/board-2026-11-08.md), [11-03](archive/board-2026-11-03.md)). A new plan goes under **Plans** and moves to the archive when its slice is Done. A finished In flight row becomes one line under **Done** the same day.

Refreshed 2026-12-09 (protocol 151; cleanup cut the board from 115 KB to one page; no Proposed decision rows). Next new decision row: GDD-D285 (`npm run reserve -- gdd`).

## Goal

**Playable online with: the Breaker looking nice, the Foundry district good enough for a playthrough, animated ? nodes, the new garage, Crackdown and hazards. Then release Windows and Linux to itch** (kr0, 2026-11-21; kr0 2026-12-01: web is no longer a priority, it ships only if it builds; kr0 2026-12-01 18:05Z: finish Hardlight first, Foundry v2 paused). Hardlight is the game (`unity/Assets/Hardlight`, shared rules in `unity/Assets/Core`); [`design/gdd.md`](design/gdd.md) is the game as it plays, [`design/backlog.md`](design/backlog.md) what is designed but not built. Ops 3 to 6 stay COMING SOON until the first districts play well.

Working rules (kr0): ship first (small commits to main after the slice's one review round and its scoped tests; kr0 tests by hand; no nightly runs unless kr0 asks); no backwards compatibility (protocol, goldens, saves and codes may break); single player first, co-op a must; threads decide small questions themselves; automated runs start with music off; no itch or web push until kr0 says "cut release".

## Release state

- **On itch:** `20261208-2133-453b5e510` (windows #2646282, linux #2646283) and `20261208-2133-453b5e510-signed` (mac universal #2659847, signed, notarized and stapled, pushed 2026-12-10 on kr0's go), all build id `2026-12-08.453b5e510`, protocol 150, so they can play co-op together. Before it: `20261207-2033-0670c5275`, pushed 2026-12-08 on kr0's "Cut release"; notes [release/hardlight-2026-12-08-notes.md](release/hardlight-2026-12-08-notes.md). **On the web:** nothing. kr0 2026-12-08 15:14Z: take the web build down and stop sharing the game that way. `metr0niks.web.app` serves only a 302 to `play.kr0.space/metr0niks/?from=web` (`webapp/paused/`, kr0 2026-12-08), where a dismissible modal says the browser version is taking a break and points to itch; the browser links are off play.kr0.space; Firestore stays on for desktop F2 reports. A staged build of `4b6c312eb` (152 MB, Bell-E capped for web by `tools/web/pack-caps.sh`) sits in `~/Developer/Metr0niks-web/webapp/public`; any deploy (`npm run web:deploy -- --go`) re-enables hosting, so only on kr0's word.
- **Staged, not pushed (2026-12-13):** build `2026-12-12.48a73ff83` (protocol 156) for windows, linux and mac (signed) in the three `Metr0niks-build-*` worktrees; npm test green, preflight GO with the linux pin re-recorded, co-op smoke --lan --chaos passed. Notes and butler commands: [release/hardlight-2026-12-12-notes.md](release/hardlight-2026-12-12-notes.md). Upload only on kr0's typed go. The auto-deploy timer was found trying to push main to itch and web; stopped 2026-12-13 02:25Z (never uploaded).
- **On main since that build:** the ledge vault (GDD-D284, protocol 151) and the near-lens fade, roof landing-pad check and kit checks M1 to M7 (`design/city-planning.md` section 15), thread "Adopt mech map and camera best practices" (kr0 2026-12-09); round 2 (protocol 155): the first roofs of Undercity roof routes 1 and 3 are a 17 x 14 m Izakaya (roof 12 m, the slum-roof relay with it), the vault needs a firm push and a 2 m deep ledge (no sills or balconies); protocol 156: every route deck is cleared of the kit roof props (map clear prims), dressing pass on the view side in progress.
- **Before the next cut:** follow-ups from the release playtest (First Light's camera phase is harsh for a new player; some cameras cannot be seen from the street; HUD boxes hide enemies and markers; STAMP PENDING unreadable); the credits were never reached by the bot (one hand-played op 1 proves them).

## Next for the crew

One row per goal item, in kr0's order.

| Task | Who | Notes |
| --- | --- | --- |
| **1. Breaker looks nice** | art-director, tech-artist | On main: legs and pelvis r5, r6 proportions, one-piece minigun with barrel spin, items fitted to the r6 mech. kr0 answered `q-breaker-item-mesh-brief` ("change the budgets", see the note on the desk). Next: human modelers from the [modeling brief](https://claude.ai/artifact/R9Z2zJLLENFF6GbWv4fBkq) (ASSET-087) |
| **2. Foundry good enough for a playthrough** | Foundry 2 thread | Foundry 1 (kitbash) stays playable as op 2. **Foundry v2 is active again** (kr0 2026-12-06: finish the SailOut Foundry with the pack's pieces and play the Uplink on it; Uplink is the district's only mission for now; a walk-in war factory with the Warden's floor inside; thread "Finish SailOut Foundry for Uplink", section below). Earlier state (paused 2026-12-01 18:05Z): the Industrial Zone pack build stands at F1 to F4 in SailOut (`Levels/FoundryV2.unity`, gitignored; builder `SailOut/Foundry/` on main), section concept drafts ASSET-115 r1 (Scenario) in review. Plan [design/plans/2026-12-01-foundry-overhaul.md](design/plans/2026-12-01-foundry-overhaul.md); [GDD-D238](decisions/gdd-decisions.md) rewritten 2026-12-07 on kr0's desk call to match this work (Uplink only, the Warden's floor in a walk-in war factory), Accepted by kr0 on the desk 2026-12-07 and folded into the GDD (The district, In progress). Mega factory read stream on hold (kr0 2026-11-28; branch `claude/foundry-megafactory-wip`) |
| **3. Hazards** | implementer | Slice A (sim) and slice C (Undercity U1 to U6) on main; hazards are map features, not wave dependent (kr0 2026-12-02). Slice B (Foundry) **on hold** (kr0 2026-11-28; branch `hazards-b`). [GDD-D206](decisions/gdd-decisions.md) Accepted; B and C beyond the Undercity are in the backlog |
| **4. Crackdown / Alert Level** | game-feel | **Done.** Built 2026-11-23, renamed Alert Level with the RoR2-style panel ([GDD-D234](decisions/gdd-decisions.md)); full test and feel pass 2026-11-30 (game-feel concerns, no block: GF-2 nothing shows the x2 clock after wave 4, GF-3 the Liberation reset does not read as a reward) |
| **5. Animated ? nodes** | implementer, juicer | **Done** for op 1: Chapel, Defector, Night Bazaar on main; stop powers back ([GDD-D233](decisions/gdd-decisions.md), D240: Relink spike Bazaar only, Stolen plans Defector only, Chapel 5 vows); the stop screen simplified 2026-12-02 (CONTINUE the only button) and redone 2026-12-07 Slay the Spire style (kr0 report 77e888aa, branch on main: one centred row of big cards, hover raises and opens detail, Repair a card, corner tag and status line; the main-tip gate checks it). Owed: vows have no flavour lines yet; card copy orphan words |
| **6. New garage** | — | **Done.** kr0 signed off (`q-garage-signoff`, 2026-11-22); simplified 2026-11-30 ([GDD-D222, D223](decisions/gdd-decisions.md)) |
| **7. First district (Undercity) plays well** | QA thread | Op 1 is First Light, ?, Uplink (protocol 130). Uplink director ([GDD-D228, D229](decisions/gdd-decisions.md)), vaults, relays, radar, unskippable onboarding ([GDD-D249, D250](decisions/gdd-decisions.md)) on main. Open: the step hologram still plays the Liberation loop under a First Light caption; Dao, Dz33 and First Light lines are drafts (lore-writer); built-not-done [GDD-D245](decisions/gdd-decisions.md) icon hints and D246 co-op on the host's clock (backlog) |
| **8. Release** | verifier | See Release state. Next cut on kr0's "cut release" |

## Main-tip gate

One scoped test run per new main tip that changes `unity/` (tools/maintip/README.md): the sim and Unity classes the new commits pick. Newest first. The whole suite is the Stabilize run.

<!-- maintip:start -->
- 2026-12-10 01:58 UTC `90959f518` (6 commits since `5d10339a5`): Unity PASS 23 classes; sim PASS (23 min)
- 2026-12-10 01:31 UTC `5d10339a5` (2 commits since `f2473109a`): Unity PASS 1 classes; sim PASS (1 min)
- 2026-12-10 01:30 UTC `f2473109a` (1 commit since `4482d7801`): Unity FAIL 13 classes, failed: HardlightUndercityKitTests; sim PASS (26 min)
- 2026-12-10 00:34 UTC `bceda4b32` (1 commit since `4b68b6ae9`): Unity NONE; sim PASS (0 min)
- 2026-12-10 00:09 UTC `7510816e7` (1 commit since `1d09a9f4d`): Unity PASS 15 classes; sim PASS (18 min)
- 2026-12-09 17:22 UTC `ea4e86ab3` (3 commits since `c52dd22f7`): Unity PASS 6 classes; sim PASS (6 min)
<!-- maintip:end -->

## In flight

Only work with an owner and something left to do. Every other claim is released.

| Thread | Owns files | Status |
| --- | --- | --- |
| QA / desk feedback (Hardlight integration owner) | `Sim/`, `Gen/`, `Net/` (incl. the `HlBuild.cs` protocol line), goldens, `Core/{Rules,Det}`, `Runtime/Feel/`, `HlHud.cs`, `Runtime/Ui/*`; others ask first | Open: the one open player report (`9db1b656`, view dump under the drone, kr0 Fix now 2026-12-07) and the three Verify reports on the desk; QA 2026-12-06 leftovers F2 (HEAVY walker walks 78 m and piles on), F3/U3 (camera inside facades), U2 (Uplink terminal still stand-ins), Q7 (top-down lens over a deck stipples); First Light step hologram still plays the Liberation loop |
| Juice pass and level critique | `tools/maps/{undercity_compose,firstlight_crop}.py`, the three map JSONs, Gen lint tests (when kr0 unholds) | Undercity cover fixes on branch `park/level-critique-cover`, **held by kr0** for playtesting (2026-12-07 21:32Z); Foundry inner cover ([GDD-D274](decisions/gdd-decisions.md)) and the Dock extract ([GDD-D275](decisions/gdd-decisions.md)) Accepted, in the backlog, not built; First Light square held. Uplink ending cues on main, not heard in play yet |
| HUD layout A (on main 6a40172c6) | released | Owed: gdd-keeper fold of [GDD-D272](decisions/gdd-decisions.md) into the GDD Interface; Netsight map card still says TAB BACK; juicer items 16 to 22 (box, tile and toast feel); co-op capture |
| Foundry 2 (Industrial Zone pack), thread "Finish SailOut Foundry for Uplink" | `SailOut/Foundry/**`, `tools/maps/foundry_v2_compose.py`, `SailOut/Runtime/SoLevelLook.cs` (+ level-look hooks in `SoLookWorld.cs`, `SoToonProfile.cs`), Foundry mode of `SailOut/Editor/SoUplinkCheck.cs`, `art/hardlight/kit/iz/` | **Active** (kr0 2026-12-06). Rounds 1 and 2 and Q1, Q4 on main; waits on kr0's play of `Metr0niks/SailOut/Play Foundry Uplink` |
| SailOut prototype | `unity/Assets/SailOut/**` only (never `Packages/` or `ProjectSettings/` without a Hardlight compile and `utest --changed`) | Waits on kr0's play of frames, lock ring, pilot start; ASSET-107 ads and Bell-E concepts (ASSET-113) wait on kr0's marks |
| Adopt mech map and camera best practices | the ledge vault ([GDD-D284](decisions/gdd-decisions.md), protocol 151), near-lens fade, kit checks M1 to M7 (`design/city-planning.md` section 15); roof routes round 2: decks cleared (protocol 156), panelled with a lit trim and corner props (`UndercityRoofDecks`), before and after in `art/hardlight/playtest/2026-12-10-roof-routes/` (`LevelCritiqueCapture`, `LCC_ROOFS=1`); open: the side facing the next roof is not marked, a billboard on First Light's last route 3 roof | On main (2026-12-09), not released; kr0 to play the roofs |
| Run the Review Desk | `review/`, `tools/desk/`, `tools/review/` | Service up on kr0-linux (port 4317); the slim desk artifact has Player feedback, Decisions and (2026-12-09) Backlog tabs |

Coordination detail: [design/handoffs/2026-11-30-hardlight-thread-coordination.md](design/handoffs/2026-11-30-hardlight-thread-coordination.md).

## Open for kr0

Calls and play checks only; the full notes behind each are in the archive.

- **First Light QA 2026-12-09 findings 1 and 3 fixed (2026-12-09, branch `claude/project-thread-iyok6e`):** camera arrows come from the scout's Trace, and the hunt map opens holding every camera. Compiled and tested in an Editor on main: utest --changed 15 classes PASS (HardlightUplinkQaSmallTests 6/6, HardlightLibCamFeelTests 25/25, HardlightNetsightCursorTests 6/6, 433 tests in all); npm test green. Open for kr0: play-check First Light.
- **Mac signing (2026-12-10):** set up and proven, `tools/macsign/` signs, notarizes (Apple took about 40 min on the first one) and staples on kr0-linux; Apple submission `9a5a8142-bdc8-4453-8209-7364eaf09cee` accepted, no issues. Co-op needs the same full build id, date included: build Mac in the same run or day as Windows and Linux, or pass `-hlBuildId`. Open for kr0: open the itch download on a real Mac; then the macOS workaround steps come out of `tools/playtest/TESTERS-HARDLIGHT.md`.
- **Review Desk:** 1 open player report, 3 to verify in a build (`b5608543` marker after the cameras, `905b9c98` mobs vanish at some angles, `e30d9050` frame washed on first equip), 3 parked on backlog rows (Backlog tab). No decision or question waits.
- **Play checks on main (not released):** the Juggernaut's gorilla gallop, funny run and slogan dome (`jug charge funny|gallop`, `jug block dome|plates`; captures in `art/hardlight/meshes/juggernaut-v5/captures/`); Netsight keys 1 to 3 and R open vision, Trace lock-on brackets (reports aad459ca, e6da3e19); Bell-E COMING SOON in the garage; the ledge vault; the Uplink ending cues; the HUD layout A.
- **Level critique cover:** unhold `park/level-critique-cover` (Undercity terminal and band cover) after your playtest, or drop it.
- **GDD wording for the Juggernaut:** [GDD-D261](decisions/gdd-decisions.md) still says the WEAK POINT! label was cut (it is back); should the GDD's Shield block name the slogan dome? (gdd-keeper, not edited).
- **HUD questions:** a MOVE TO POINT row in First Light; a Sabotage disarm row.
- **Undercity ads:** desk `q-asset-107-r2-faces` (Chinese needs a native reader), ASSET-117 frames r1, 15 Krew lines in `content/text/_proposed/2026-12-06-krew-screen-lines.yaml`; city-planner asks (avenue split State west, megacorp east; boards up to 4 m over 11 m; 9 m board bottoms on narrow streets; red and white State floods on the podium).
- **Machine housekeeping on kr0-linux:** reseed utest run-1/5/6 Libraries (about 35 GB), retire stale worktree Libraries (300 GB across 33 checkouts), `sudo ufw deny 10080/tcp`; utest runners 3 to 4 once load stays under 16.
- **Delete stale remote branches:** 38 safe in one command, 19 to call drop or keep ([audit](design/handoffs/2026-12-02-branch-audit.md)); `backup/*` stay.
- **Next release:** say "cut release" after a play. Before it: First Light's camera phase is harsh for a new player; some cameras cannot be seen from the street; HUD boxes hide enemies and markers; STAMP PENDING unreadable; build machines need `npm run packs:link` or a release ships soft cel.
- **Smaller calls:** UPLINK READY auto-extract after 6 s; co-op boss card credit (last damager or team); State tú or usted in Spanish; Bandwidth drains while reading First Light's scout comms (a sim rule); a knuckle Walk for the Juggernaut; keep the 14 kitbash source blends in git?

## Later (not on the goal)

Frames: Longshot; the Enforcer enemy (art canon, needs a unit plan); megacorp units in the Foundry (LORE-D14, needs a GDD rule); terminology pass on code strings ([audit](research/2026-11-20-terminology-audit.md)); music review mode and pirate radio; Night Bazaar district (op 3); Convoy fun round 2 (paused by kr0 2026-11-29); Dao shop and mission modifiers ([plan](design/plans/2026-11-23-dao-shop-mission-modifiers.md)); Swarm review minors (hash `RulesProfile.SwarmMul`, swarm opener skips the hunter-room check, `StreamLoad` rounds up; a protocol bump each).

## Known issues

- **Protocol pins drift** (2026-12-07): 8 tests pin `AreEqual(N, HlBuild.Protocol)` and each bump updated only its own, which made 6 of the gate's reds (fixed to 143 in `be9982aba`). On any bump, `grep -rn "HlBuild.Protocol" unity/Assets/Hardlight/Tests` and move every pin.
- **Main-tip gate:** HardlightTipCardTests and HardlightDaoGreetingTests fixed 2026-12-07 (tip ids only; Dao's First Light line under 100 characters), both green in Unity.
- `HardlightCoopTests.FastForward_CostPerTickLeavesAFiveMinuteRaidUnderTheBudget` about 4.5x over budget (moved to Nightly): a sim cost regression in the co-op catch-up path; profile which system grew.
- Co-op rejoin after a guest crash: confirmed fixed by `smoke.sh --lan --chaos` on c6223e89a (2026-12-07, rejoined guest same hash to tick 1800).
- Drop-in freeze about 5 s on the preflight (kr0 accepted it for the Dec 3 release; [notes](release/hardlight-2026-12-03-notes.md)); re-measure on the next cut.
- Mono vs .NET 8 sim hash: only Level1Solo matches ([TDD-D36](decisions/tdd-decisions.md)); goldens are .NET 8 values.
- NetPlayTests: 2 report-to-garage failures. Second Play without a domain reload throws on the cached `HlUi.Strip` sprite. `SignAtlas_EntriesAreUpright` fails only in -nographics batch.
- Editor cap: at most 6 Unity Editors on kr0-linux (3 utest runners); `npm run editor:slot` first ([tools/editors/README.md](tools/editors/README.md)).
- **Metr0niks > Get Latest Main** (2026-12-03, `unity/Assets/Editor/GetLatestMain.cs`): in any worktree's Editor, fetches and fast-forwards to origin/main, then refreshes so Unity recompiles. Refuses in Play mode, when the checkout has commits not on main, or when a locally changed file is also changed on main; never resets or forces.
- **Metr0niks > Check Out Commit...** (2026-12-05, `unity/Assets/Editor/CheckOutCommit.cs`): window with the last 60 commits on main (filter, click to check out) and a field for any commit, tag or branch (fetched from origin if unknown); Back to Latest Main returns to the branch it left and fast-forwards it. Plain `git checkout` only: lists uncommitted changes first, git keeps them or refuses; never -f, reset or stash.

## Plans

Only plans not finished, as pointers; finished plans (field repair droids, Undercity ads slices 1, 2, 3a and 3b, Unity scenes and Sandbox, First Light map, SailOut Uplink) are in [archive/board-2026-12-09.md](archive/board-2026-12-09.md).

### Sandbox redesign (architect 2026-12-09, thread "Redesign the Sandbox dev tool")

[Plan](design/plans/2026-12-09-sandbox-redesign.md): 8 goals (one start state, fast level switching, mob and animation review under the shipping look, shader looks and a shipped-looks file, tuning profiles with a confirmed "apply to game", garage item and power editors, playtest mode, no rules in the Sandbox), 9 slices, 10 questions for kr0. Dev tool only: no GDD rule, no decision row; slices 1 to 7 move no golden and bump no protocol.
**Slice 1 (quick fix): consistent start state + combat frozen by default + screen cleanup.** One pure `SandboxStart` drives every load, restart and R (combat frozen, god on, chase camera, panel on the same tab); top bar shows map ▸ mission ▸ Alert and state chips; "Tuning 1/5" becomes Alert (F2 context `alert`); Sound row and Run control leave the tabs; stale Tuning texts fixed and LIVE/SPAWNS tags shown; strip says "combat FROZEN: F5 starts it".
Claims: `unity/Assets/Sandbox/{SandboxApp,SandboxMode,SandboxKeys,SandboxFeedback}.cs`, `unity/Assets/Sandbox/Tests/SandboxTests.cs`, `design/prototypes/hardlight.md` (Sandbox section only).
Tests: EditMode `StartState_IsTheSameForEveryWorldAndMission` (every WorldKind x mission), `Playtest_IsCombatOnGodOff`, strip and feedback-context tests; `npm run utest -- --changed`. Load the `metr0niks-unity` skill (no `unity:*` skill or package needed).
Out of scope for slice 1: Play tab merge, fly cam, Review, Look, profiles, editors (slices 2 to 9). The playtester's Sandbox report folds into slice 2.
**Specialists:** none for slice 1 (quick fix); tech-artist on slices 4 and 5 (looks); exploit-hunter (plan mode) on seams 8a to 8c; game-feel (and exploit-hunter for economy numbers) on every real "apply to game" landing.
Slice 8a claims (coordinator cleared 2026-12-09): Sim/{HlMoveTune,Bandwidth,Raid power readers}, Net/HlBuild.cs protocol 152, HlHud.cs, Ui/NetsightScreen.cs, NetsightView.cs, Feel/{HlBlackoutFx,HlPowerFx,HlOffFx}.cs, HlGame.Coop.cs. Fix pass also touched: `Net/NetHost.cs` (`GuestDevRoom`, `DevSetup` field compare), `Net/NetMsg.cs` (one error string), `NetsightView.Hazards.cs`, `Feel/HlPowerFx.Hand.cs`, `Lab/LabKnobs.cs`, tests `HardlightPowerTuneTests`, `Net/NetCoreRaidTests`, `Lab/LabTests`. Fix pass done (branch `work`, not pushed); Unity tier not run.
Slice 8b (weapon and item numbers per raid, protocol 153; branch `work`, not pushed, Unity tier not run): `Sim/{HlMoveTune,Raid,RaidCombat,RaidItems,RaidEnemies,RaidDev,RaidVaults}.cs`, `Net/HlBuild.cs`, `Lab/LabKnobs.cs`, `Runtime/{HlHud,ItemViews/ItemRig,Feel/ItemCues}.cs`, tests `HardlightWeaponTuneTests` (new, sim tier 23), `Lab/LabTests`, protocol pins in `HardlightSalvageTests`, `HardlightFlagTests`, `HardlightUnknownStopTests`, `HardlightTuneDataTests`, `HardlightConvoyFunR1Tests`, `Net/NetCoreTests`, `Net/NetMapSyncTests`; docs: plan (Slice 8b plan and notes), `design/prototypes/hardlight-tdd.md`.
Slice 8c (part stats override per raid, protocol 154; branch `work`, not pushed, Unity tier not run): `Core/Profile/PartsTune.cs` (new), `Core/Campaign/Loadout.cs` (`MechStats.Of(l, rules, parts)`), `Sim/{HlMoveTune,Raid,RaidDev}.cs`, `Net/{NetMsg,HlBuild}.cs`, `Lab/LabKnobs.cs` ("Parts" group), `Sandbox/SandboxApply.cs` (one manual-note line), tests `HardlightPartsTuneTests` (new, sim tier 28), `HardlightDevCampaignTests`, `Net/NetCoreRaidTests`, `Lab/LabTests`, `Lab/LabLiveTests` (timeout), protocol pins in the seven files of 8b; docs: plan (Slice 8c plan and notes), `design/prototypes/hardlight-tdd.md`, `design/prototypes/hardlight.md` (`tune part.<id>.<Field>`).
Slice 9 (Garage and Powers editors, quick fix, no Sim/Net/protocol change; branch `work`, not pushed, Unity tier not run, nothing compiled): `Sandbox/{SandboxGarage,SandboxPowers}.cs` (new), `Sandbox/{SandboxTune,SandboxApply,SandboxApp}.cs` (`SandboxEdit` row and resets, `CheckValue` refusals on Apply, part edits as manual `Parts.cs` edits, the Trace press on the held input), `Hardlight/Dev/DevConsole.cs` (bare `tune` lists part overrides), tests `Sandbox/Tests/SandboxTests.cs` (11 new); docs: plan (Slice 9 notes), `design/prototypes/hardlight.md` (Sandbox Tune). Next: `npm run ucompile`, `npm run utest -- --changed`, an Editor pass on the two tabs.
**QA 2026-12-09** ([report](feedback/synthetic/qa/2026-12-09-sandbox-slices.md)): Linux dev player PASS; Editor pass PASS after a one-line fix (combat was never frozen on a map load: `DevHost.ApplySession` reset `Dev.Freeze`; `SandboxApp.Update` now writes it every frame). Open: the panel's content is wider than the panel, so Play's Run control buttons render blank and many labels clip (next slice).

### Level critique fixes

Held by kr0, see In flight. [Plan](design/plans/2026-12-07-level-critique-fixes.md).

### SailOut Foundry v2 Uplink

Active, see In flight; the plan text is in the archive.

### Foundry 2 with the Industrial Zone pack

F1 to F4 built in SailOut ([plan](design/plans/2026-12-01-foundry-overhaul.md)); [GDD-D238](decisions/gdd-decisions.md) Accepted 2026-12-07.

### Shootable hazards slice B, Foundry

On hold by kr0 (2026-11-28), branch `hazards-b`.

### Dao shop and mission modifiers

Slice C built ([plan](design/plans/2026-11-23-dao-shop-mission-modifiers.md)) 2026-11-23; needs an architect pass (contracts are gone, [GDD-D236](decisions/gdd-decisions.md)).

## Done since the 2026-12-02 cleanup

- 2026-12-13: kr0 "no sound, no title animation" on the itch Linux build 453b5e510: the build is fine (music and SFX packed, kr0's running copy streams sound to the Scarlett at about -20 dBFS); the title loop stayed a still because Reduced effects (F8) was on in the shared settings file `~/.config/unity3d/kr0/Metr0niks/prefs`, which agent runs of release-named players also write. preflight and smoke players now get their own `XDG_CONFIG_HOME`; hand-run QA players must set it too.
- 2026-12-09: ledge vault (GDD-D284, protocol 151), near-lens fade, kit checks M1 to M7; Sandbox and Netsight editor feedback (775ea897, e1338679, 37297ba7); Review Desk Backlog tab and parked reports (`feedback/human/web/parked.json`).
- 2026-12-08: release `20261207-2033-0670c5275` on itch (protocol 150); web build taken down (302 to play.kr0.space).
- 2026-12-07: field repair droids (GDD-D278, protocol 150); hold Shift to run (GDD-D283); Uplink zone 70 m (GDD-D282); First Light air dash and spaced wave 3 (GDD-D280, D281); Flat Kit Bold default look and Y look key (GDD-D276, D279); Bell-E COMING SOON (GDD-D277); HUD layout A (GDD-D272); hazards, ? stop cards and message noise (GDD-D273, protocol 141); spray, quiet Uplink end, Good stun (GDD-D263 to D265); Elite look pass (protocol 145); QA fixes Q2 to Q8 (protocol 144); Netsight vision, Trace and marker fixes; city map cards; Juggernaut V5 gallop, shield, weak-point juice; Undercity ads slices 1 to 3b; feel cues (BlastCues, ExtractCues, AuditCues); thread velocity tools (`ucompile`, `reserve`, `git:setup`); Unity asset audit fixes.
- 2026-12-03 to 12-06: Netsight redesign (GDD-D267, protocol 138); Juggernaut Robot V5 view (GDD-D268); Undercity ads takeover (GDD-D269); garage powers picker and colour vision; Unity scenes and Sandbox; First Light map (GDD-D256).
- Before 2026-12-03: see [archive/board-2026-12-02.md](archive/board-2026-12-02.md).

## Last 5 decisions

- [GDD-D284](decisions/gdd-decisions.md) (kr0, 2026-12-09): the ledge vault, a mech pushing into a ledge up to 3 m up hops onto it.
- [GDD-D283](decisions/gdd-decisions.md) (kr0, 2026-12-07): hold Shift after a dash to run, at the cost of heat.
- [GDD-D282](decisions/gdd-decisions.md) (kr0, 2026-12-07): the Uplink zone is 70 m on the Undercity.
- [GDD-D281](decisions/gdd-decisions.md) (kr0, 2026-12-07): First Light's wave 3 lands its tick pack three times, 12 s apart.
- [GDD-D280](decisions/gdd-decisions.md) (kr0, 2026-12-07): JET AND DASH also teaches the air dash.
