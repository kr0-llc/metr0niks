# Metr0niks board

Read first, update last. One page. Every plan, build note and verifier note up to 2026-12-02 is verbatim in [archive/board-2026-12-02.md](archive/board-2026-12-02.md) (older: [11-29](archive/board-2026-11-29.md), [11-21](archive/board-2026-11-21.md), [11-19](archive/board-2026-11-19.md), [11-08](archive/board-2026-11-08.md), [11-03](archive/board-2026-11-03.md)). A new plan goes under **Plans** and moves to the archive when its slice is Done.

Refreshed 2026-12-02 (protocol 136; board cleanup cut 844 lines to one page). Next new decision row: GDD-D267.

## Goal

**Playable online with: the Breaker looking nice, the Foundry district good enough for a playthrough, animated ? nodes, the new garage, Crackdown and hazards. Then release Windows and Linux to itch** (kr0, 2026-11-21; kr0 2026-12-01: web is no longer a priority, it ships only if it builds; kr0 2026-12-01 18:05Z: finish Hardlight first, Foundry v2 paused). Hardlight is the game (`unity/Assets/Hardlight`, shared rules in `unity/Assets/Core`); [`design/gdd.md`](design/gdd.md) is the game as it plays, [`design/backlog.md`](design/backlog.md) what is designed but not built. Ops 3 to 6 stay COMING SOON until the first districts play well.

Working rules (kr0): ship first (small commits to main after the slice's one review round and its scoped tests; kr0 tests by hand; no nightly runs unless kr0 asks); no backwards compatibility (protocol, goldens, saves and codes may break); single player first, co-op a must; threads decide small questions themselves; automated runs start with music off; no itch or web push until kr0 says "cut release".

## Release state

- **On itch:** `20261203-0019-537efb528` (windows, linux, mac universal unsigned), pushed 2026-12-03 on kr0's go; notes [release/hardlight-2026-12-03-notes.md](release/hardlight-2026-12-03-notes.md). **On the web:** the same commit as `2026-12-02.537efb528` on https://metr0niks.web.app, deployed 2026-12-03 00:52Z on kr0's "deploy web" (121 MB first load; smoke test as guest up to the First Light raid; browser co-op untested). Web deploys by hand on kr0's go only (`npm run web:deploy`).
- **On main since that build (not released):** protocol 129 (Liberation repair pods 30 to 55 m out) and **130: op 1 is First Light, ?, Uplink** ([GDD-D255](decisions/gdd-decisions.md), its own mission kind: training, check Netsight, hunt six State cameras and four patrol drones, then three waves; no Alert Level landings during the Uplink boss fight); the minimap radar "Krew Ears" ([GDD-D253](decisions/gdd-decisions.md), bottom right, bars bottom left); State cameras larger with a scanning beam and a patrol on break ([GDD-D254](decisions/gdd-decisions.md)); hazards are part of the map, not wave dependent (kr0 2026-12-02 16:24Z); shader pass (wet street, indigo shadows, cyan crew rim); Undercity round 4 (kit look until a third of Hp, slum paving and debris by district, ads in the depth prepass); desk feedback rounds (city map cleanup, simpler rest-stop screen, clickable NEW-poster tile, F2 key crash fix); SailOut city cohesion C-0 to C-11.
- **Before the next cut:** the main-tip gate is red at `095569b83` (below); the preflight hash pin was last re-recorded at `02cc42ded` (protocol 129) and needs a re-record for 130; load time on the last preflight was over budget (drop-in 22.4 s against 20, raid build 7.4 s against 5).

## Next for the crew

One row per goal item, in kr0's order.

| Task | Who | Notes |
| --- | --- | --- |
| **1. Breaker looks nice** | art-director, tech-artist | On main: legs and pelvis r5, r6 proportions, one-piece minigun with barrel spin, items fitted to the r6 mech. kr0 answered `q-breaker-item-mesh-brief` ("change the budgets", see the note on the desk). Next: human modelers from the [modeling brief](https://claude.ai/artifact/R9Z2zJLLENFF6GbWv4fBkq) (ASSET-087) |
| **2. Foundry good enough for a playthrough** | Foundry 2 thread | Foundry 1 (kitbash) stays playable as op 2. **Foundry v2 is paused** (kr0 2026-12-01 18:05Z: finish Hardlight first): the Industrial Zone pack build stands at F1 to F4 in SailOut (`Levels/FoundryV2.unity`, gitignored; builder `SailOut/Foundry/` on main), section concept drafts ASSET-115 r1 (Scenario) in review. Plan [design/plans/2026-12-01-foundry-overhaul.md](design/plans/2026-12-01-foundry-overhaul.md); [GDD-D238](decisions/gdd-decisions.md) still Proposed. Mega factory read stream on hold (kr0 2026-11-28; branch `claude/foundry-megafactory-wip`) |
| **3. Hazards** | implementer | Slice A (sim) and slice C (Undercity U1 to U6) on main; hazards are map features, not wave dependent (kr0 2026-12-02). Slice B (Foundry) **on hold** (kr0 2026-11-28; branch `hazards-b`). [GDD-D206](decisions/gdd-decisions.md) still Proposed |
| **4. Crackdown / Alert Level** | game-feel | **Done.** Built 2026-11-23, renamed Alert Level with the RoR2-style panel ([GDD-D234](decisions/gdd-decisions.md)); full test and feel pass 2026-11-30 (game-feel concerns, no block: GF-2 nothing shows the x2 clock after wave 4, GF-3 the Liberation reset does not read as a reward) |
| **5. Animated ? nodes** | implementer, juicer | **Done** for op 1: Chapel, Defector, Night Bazaar on main; stop powers back ([GDD-D233](decisions/gdd-decisions.md), D240: Relink spike Bazaar only, Stolen plans Defector only, Chapel 5 vows); the stop screen simplified 2026-12-02 (CONTINUE the only button). Owed: vows have no flavour lines yet; card copy orphan words |
| **6. New garage** | — | **Done.** kr0 signed off (`q-garage-signoff`, 2026-11-22); simplified 2026-11-30 ([GDD-D222, D223](decisions/gdd-decisions.md)) |
| **7. First district (Undercity) plays well** | QA thread | Op 1 is First Light, ?, Uplink (protocol 130). Uplink director ([GDD-D228, D229](decisions/gdd-decisions.md)), vaults, relays, radar, unskippable onboarding ([GDD-D249, D250](decisions/gdd-decisions.md)) on main. Open: the step hologram still plays the Liberation loop under a First Light caption; Dao, Dz33 and First Light lines are drafts (lore-writer); built-not-done [GDD-D245](decisions/gdd-decisions.md) icon hints and D246 co-op on the host's clock (backlog) |
| **8. Release** | verifier | See Release state. Next cut on kr0's "cut release" |

## Main-tip gate

One scoped test run per new main tip that changes `unity/` (tools/maintip/README.md): the sim and Unity classes the new commits pick. Newest first. The whole suite is the Stabilize run.

<!-- maintip:start -->
- 2026-12-03 08:07 UTC `80a794d67` (3 commits since `b416aefc9`): Unity FAIL 11 classes, failed: HardlightFlagTests, HardlightTuneDataTests, HardlightConvoyFunR1Tests, HardlightSalvageTests, NetCoreTests, HardlightUnknownStopTests, NetMapSyncTests; sim PASS (13 min)
- 2026-12-03 07:53 UTC `b416aefc9` (4 commits since `384c7dd52`): Unity FAIL 2 classes, exit 1, see the gate log; sim PASS (3 min)
- 2026-12-03 07:49 UTC `384c7dd52` (4 commits since `9d30255db`): Unity FAIL 4 classes (2 cached), exit 1, see the gate log; sim PASS (4 min)
- 2026-12-03 06:05 UTC `81b674180` (3 commits since `9171660ac`): Unity PASS 1 classes; sim PASS (1 min)
- 2026-12-03 05:59 UTC `9171660ac` (3 commits since `b81f099b7`): Unity PASS 2 classes (2 cached); sim PASS (0 min)
- 2026-12-03 02:03 UTC `64d94544e` (2 commits since `1be86eb59`): Unity PASS 10 classes (1 cached); sim PASS (12 min)
<!-- maintip:end -->

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| QA / desk feedback (Hardlight integration owner) | `Sim/`, `Gen/`, `Net/` (incl. the `HlBuild.cs` protocol line), goldens, `Core/{Rules,Det}`, `Runtime/Feel/`, `HlHud.cs`, `Runtime/Ui/*`; others ask first | First Light and the 2026-12-02 desk rounds on main. Next: the red main-tip gate at `095569b83`, q-first-light-edges items 2 to 4, the step hologram, 5 new player reports waiting for Analyze |
| SailOut prototype | `unity/Assets/SailOut/**` only (never `Packages/` or `ProjectSettings/` without a Hardlight compile and `utest --changed`) | City cohesion C-0 to C-11 and the toon/lit look pass on main (2026-12-02). Waits on kr0's play of frames, lock ring, pilot start; ASSET-107 ads r1 and Bell-E concepts ASSET-113 r1 wait on kr0's marks |
| Foundry 2 (Industrial Zone pack) | `SailOut/Foundry/`, `Lab/Foundry*`, `art/hardlight/kit/iz/` | **Paused** by kr0 2026-12-01 18:05Z (see Next, row 2) |
| First Light map (walled slum subset) | New: `tools/maps/firstlight_crop.py`, `Resources/Maps/firstlight.json`, `Gen/Maps/SlumMapLevel.cs`, `Tests/HardlightFirstLightMapTests.cs`, Edits (QA thread told via coordinator 2026-12-02, which holds `Sim/`, `Gen/`, `Net/`): `Gen/Maps/AuthoredMap.cs` (Build branch), `Gen/RaidGen.cs` (`RaidLevel.MapName` only), `Sim/District.cs`, `Sim/Raid.cs` (the District line), `Net/HlBuild.cs` (protocol line), First Light rows of `HardlightGoldenHashTests.cs`, `Runtime/Dressing/Undercity/{UndercityEdge,UndercityFloor,UndercitySkyline}.cs`, `Runtime/Editor/HardlightSceneSetup.cs` (optional), `design/prototypes/hardlight.md`, `hardlight-tdd.md` | Built on `claude/amazing-galileo-87b5ba` (implementer 2026-12-02), waits on review and verify; GDD-D256 Proposed |
| Unity scenes and Sandbox | Moves: `unity/Assets/{Legacy,Voxel2,MetroLab,ProtofactorMech,CircuitForms,TutorialInfo,Readme.asset}` to `unity/Archive/`; rename `Assets/Scenes/HardlightRaid.unity` to `Metr0niks - Latest Game.unity` (+ every doc/tool naming it); new `unity/Assets/Sandbox/**`, `Assets/Scenes/Metr0niks - Sandbox.unity`, `Assets/Scenes/Tools/`; `tools/legacy.mjs`, `tests/legacy/*`, new `tests/unity/scenes-check.mjs`. Not touched: `Sim/`, `Gen/`, `SailOut/**`, `Lab/Foundry*` (asks routed via coordinator) | Built 2026-12-02: archive, rename, Sandbox (F6 World incl. SailOut levels and First Light, Mission, Spawn, Tuning, Tools; Esc pause, F4 freeze, F10 watch, Open Arena) on main. Lab and Foundry Lab scenes retired to unity/Archive 2026-12-02 (kr0 OK). 2026-12-03: F12 sound switch (game-wide AudioGate.UserMuted, holds in SailOut) and Stop all sounds; SailOut levels not built in a checkout are greyed with a build hint, missing packs noted, SailOut Lab skips missing level scenes. |
| Garage powers UI + colourblind | `GarageScreen.cs`, `SettingsScreen.cs` (Display page), new `Runtime/ColorVision.cs`, `HlPalette.cs`, `PartnerCard.cs`, `MinimapRadar.cs` colour lines, `Resources/Text/lang/*` set.colourvision | kr0 2026-12-03: Trace out of the power list, auto-advance, EQUIPPED mark; Colour vision setting (Off, Protanopia, Deuteranopia, Tritanopia). Netsight mechanics files untouched. **Built, on main** (notes: Colour vision applies as views build, so a change reaches the next mission; Netsight thread: read `ColorVision.Mob/Camera/Vault/Hazard/Pod/ScanPath`) |
| Run the Review Desk | `review/`, `tools/desk/` | Service up on kr0-linux (port 4317). Owes: close the two old marks below (q-lore-contradictions, q-foundry-one-op) |

Every other claim is released. Coordination detail: [design/handoffs/2026-11-30-hardlight-thread-coordination.md](design/handoffs/2026-11-30-hardlight-thread-coordination.md).

## Open for kr0

Reconciled with the Review Desk 2026-12-02 (questions.json, marks.json, submissions).

- Combat feedback, Proposed for kr0's OK (2026-12-03): GDD-D263 (spray reflected off the Juggernaut's shield hurts mobs, reports 6948eb75) and GDD-D264 (a Good heavy stuns 0.5 s, report c0d5e441). Tuning of the boss's ticks and drones is a separate build (see the thread's report).

- **Desk, new question:** `q-qa-2026-12-02-undercity-playtest`: which fixes from the QA playtest (New campaign to the Uplink boss, [report](feedback/synthetic/qa/2026-12-02-qa-new-campaign-to-undercity.md)) go first. Top: the training SHOOT beat killed a fresh pilot; world markers draw over the transmission boxes; the Uplink and its zone are hard to find.
- **Uplink ending ([GDD-D265](decisions/gdd-decisions.md) Proposed, kr0 report 5e11fbab):** after the boss falls nothing lands, the Alert Level keeps climbing, the team leaves by a 3 s E hold at the Uplink (5 s shared countdown), no kill count. 3 questions in the row.
- **Convoy creep ([GDD-D266](decisions/gdd-decisions.md) Proposed, kr0 report d7b290dd):** the truck creeps at 1 m/s on a clear field with nobody near, rolls at 3 m/s with a pilot in its 12 m field; halts 20 m short of stops and markers. 3 questions in the row.
- **First Light map ([GDD-D256](decisions/gdd-decisions.md) Proposed):** accept the walled slum map (306 x 234 m). Vault: answered (kr0 2026-12-02, First Light has a vault; built 419a58285).
- **Desk, open question:** `q-first-light-edges` items 2 to 4 (vault sealed in First Light?, co-op rooms always start at First Light, retire the old D251/D254 wording). Item 1 answered 16:24Z.
- **Desk, marked but never closed (routing owed, not kr0):** `q-lore-contradictions` (kr0 answered in a note 2026-11-20: Dz33 is the voice, the mech AI speaks system lines; lore-writer to fold) and `q-foundry-one-op` ("One at a time", 2026-11-20). Submission `sub-20261202054931-028` is recorded (D253 Accepted, q-cam-patrol-edges answered) and now marked received.
- **Desk, player reports:** 5 new reports not triaged; press Analyze on the desk.
- **Delete stale remote branches:** 38 are safe (merged, already on main, or superseded snapshots); one command in [design/handoffs/2026-12-02-branch-audit.md](design/handoffs/2026-12-02-branch-audit.md). Say drop or keep for the 19 probably-superseded ones listed there. The 8 `backup/*` branches stay.
- **Intro reel, glitched transmissions, garage UI reveal ([GDD-D257](decisions/gdd-decisions.md) Accepted, on main 2026-12-02; kr0 approved the review video):** NEW CAMPAIGN plays the reel; video and stills in `art/hardlight/intro/2026-12-02/`; captions are drafts for the lore writer. The opening's city map cinematic now shows no card or chip at all.
- **Proposed decision rows (accept or reject; most are built ship-first):** GDD-D238 (Foundry 2), D230 to D232 (Ops Orbit defaults), D206 (hazards in every mission), D197, D195, D192, D191, D183, D172, D171; TDD-D56; LORE-D14, D12, D11, D10, D9, D6, D5, D4, D3, D1.
- **Unity scenes and Sandbox plan** ([page](https://claude.ai/artifact/QYpNj1eBEFU1MyDAp187ai)): four choices (archive outside Assets, scene names with spaces, Sandbox in dev builds only, Showroom stays a tool scene; all recommended yes) and a go for cleanup tasks 1 to 4.
- **Play** the latest main (First Light, radar, Uplink boss) before the next cut; say "cut release" when ready.
- **Smaller calls (thread only):** UPLINK READY auto-extract after 6 s; co-op boss card credit (last damager or team); State tú or usted in Spanish; is the old shared wave 1 roster retired everywhere (co-op climb too); D241's reason text cites a dead sell-back (architect to reword); street-scale projector holograms and the megacorp colour pair (tech-artist review 2026-11-30); landing site credits list and Bell-E art on the Making page; buy the Industrial Zone and Cyberpunk packs still wanted?; keep the 14 kitbash source blends in git?

## Later (not on the goal)

Frames: Longshot; the Enforcer enemy (art canon, needs a unit plan); megacorp units in the Foundry (LORE-D14, needs a GDD rule); terminology pass on code strings ([audit](research/2026-11-20-terminology-audit.md)); music review mode and pirate radio; Night Bazaar district (op 3); Convoy fun round 2 (paused by kr0 2026-11-29); Dao shop and mission modifiers ([plan](design/plans/2026-11-23-dao-shop-mission-modifiers.md)); Swarm review minors (hash `RulesProfile.SwarmMul`, swarm opener skips the hunter-room check, `StreamLoad` rounds up; a protocol bump each).

## Known issues

- **Main-tip gate red at `095569b83`** (First Light GDD fold): Unity HardlightReportReceiptTests, HardlightUiBuildTests, HardlightTipTests, HardlightStepHoloTests; sim HardlightCoopTests. Later tips changed only SailOut, so nothing has re-run these. Owner: QA thread. Rule (kr0 2026-12-01): a red is fixed or deleted with a reason, never kept.
- `HardlightCoopTests.FastForward_CostPerTickLeavesAFiveMinuteRaidUnderTheBudget` about 4.5x over budget (moved to Nightly): a sim cost regression in the co-op catch-up path; profile which system grew.
- Co-op rejoin after a guest crash: fix on main (91e0e1131, ghost allowance and Retry on RoomFull), not yet confirmed by the `smoke.sh --lan --chaos` run.
- Load time over budget on the preflight (see Release state).
- Mono vs .NET 8 sim hash: only Level1Solo matches ([TDD-D36](decisions/tdd-decisions.md)); goldens are .NET 8 values.
- NetPlayTests: 2 report-to-garage failures. Second Play without a domain reload throws on the cached `HlUi.Strip` sprite. `SignAtlas_EntriesAreUpright` fails only in -nographics batch.
- Editor cap: at most 6 Unity Editors on kr0-linux (3 utest runners); `npm run editor:slot` first ([tools/editors/README.md](tools/editors/README.md)).

## Plans

Every plan up to 2026-12-02 (minimap radar, drone orb falloff, Undercity visual waves 0 to 2 and round 4, shared feedback modal, QA fixes 2, kr0 tuning answers, Alert Level, Ops Orbit, contracts removed, lose a mission lose the op, ? stop powers, Undercity polish, Uplink director, District 1 polish, Liberation and Uplink split, Liberation tutorial, Foundry authored map, Crackdown, Convoy rounds, Warden at the Foundry Uplink, kr0 calls 2026-11-23, cloud save bridge, relay spacing, vault loot) is word for word in [archive/board-2026-12-02.md](archive/board-2026-12-02.md). Only the plans not finished stay here, as pointers.

### Unity scenes and Sandbox (plan 2026-12-02, no code yet, [page](https://claude.ai/artifact/QYpNj1eBEFU1MyDAp187ai), [file](design/plans/2026-12-02-unity-scenes-sandbox.html))

Two main scenes: `Metr0niks - Latest Game` (HardlightRaid renamed, the build's only scene) and `Metr0niks - Sandbox` (replaces HardlightLab and FoundryLab: any map, any mission, Open Arena, F6 panel, F4 freeze, F10 AI plays + free cam, F2). Both use one root prefab; the Sandbox only calls game entry points. Archive Legacy, Voxel2, MetroLab, FrameMech, ProtofactorMech, CircuitForms, TutorialInfo to `unity/Archive/` (move `FrameMech/FmMech.controller` into SailOut first: both SailOut scenes use it). 12 ranked tasks on the page; 1 to 4 cleanup, 5 (full crew, Sim) then 6 to 11, 12 after kr0 plays it. Waits on kr0's four choices.

### First Light map: a walled slum subset (architect 2026-12-02, [GDD-D256](decisions/gdd-decisions.md) Proposed)

1. **Map** `Resources/Maps/firstlight.json`: the crop x 0..306, z 87..321 of `undercity.json` (the spine street with insert, zone, market square and tut marks, the block rows either side, both bounding east-west streets as a ring road, the x 286..302 block strip as the east side), shifted z -87, bounds 306 x 234 x 96 (about 1/6 of the Undercity's cells). Made by `tools/maps/firstlight_crop.py`, which reads `undercity.json` (never writes it), clips streets and prims to the rect, keeps lots whose kit footprint is inside, keeps landmarks inside (liberation, liberation-insert as `insert`, lib-camera, tut-*, roofsteps), drops relays and hazards (none inside), and records `ext.crop` {from, x, z, w, d}. `undercity.json` stays byte-identical.
2. **Walls:** the sim already treats the grid edge as a wall (`RaidWorld` floor = H off the grid); no new rule. The view walls it: `UndercityEdge` gets a four-sided mode for a cropped map (the West side's megablock wall and shutter alcoves on every side, at every street mouth).
3. **Build** `Gen/Maps/SlumMapLevel.cs` (new), branch in `AuthoredMap.Build` for `map == "firstlight"`, no `RaidGen`: street floor, `UndercityGen.FromMap` (avA = L), prims; facts SlumMid = bands[0], AvA = AvB = DeckX = PodX = L; marks Insert, Liberation, LibCamera, Tutorial, Vault (from `vaults` via `FoundryMapMissions.SpotMarks`); `Route = {insert, zone}`, `Extract` = zone centre with `ExtractR` 25; Decks, Props, Pockets empty; `Interiors` read; Profile Undercity. New `RaidLevel.MapName` (not hashed) for views.
4. **Risky sim assumptions** the tests cover: `Route` needs 2 entries (Raid ctor, DeeperInsertion, autopilot); `Extract` non-null (LibX fallback, `ZoneFull`); band pickers (`InBand`, Elite and pod picks) must fall back when bands 3 to 5 are empty; `firstWaveOk` reads `Level.Under`; `flPlaceCams` needs 6 nodes 60..220 m out (the farthest corner is about 245 m, so the ring fits; FlTune unchanged); the vault cams' mark indices.
5. **Selection:** `District(seed, events, profile, alert, map = null)`; `Raid` passes `"firstlight"` when `Spec.FirstLight` on the Undercity profile (the flag is already on the wire, so a guest builds the same map). `District.MapNames` adds `"firstlight"`, so the handshake hash moves: **protocol bump** (next free, 132 at writing): "First Light builds its own walled slum map".
6. **Views:** `UndercityFloor`, `UndercitySkyline`, `UndercityEdge` load `Level.MapName` instead of `"undercity"`; everything else already sizes from `Grid.W/D`. Plain view first; edge art polish is a later tech-artist pass.
7. **Optional, last commit, drop if it grows:** `Assets/Scenes/FirstLight.unity` (a `HardlightSceneSetup` menu item; one `HlRunner` with SkipTitle and a small `FirstLightBoot` that sets `Spec = RaidSpec.FirstLightMission()`); not in build settings.
8. **Tests (tier 1, new `HardlightFirstLightMapTests`):** the file parses at 306 x 234; it is a crop (every lot, landmark and clipped prim maps back into `undercity.json` through `ext.crop`); every lot footprint inside the bounds; insert, zone and the four tut marks reach each other on the nav; seeds 1..8 place 6 cameras inside the walls with finite paths and drop 4 patrol drones; a God run (DevFlClearHunt, autopilot) reaches LIBERATED; Liberation and Uplink still build 768 x 512. **Moves:** `HardlightGoldenHashTests.TutorialSoloKeepsItsStateHash` and any First Light pin (re-record on .NET 8); protocol pin. Unity tier: `utest --changed` (Undercity view, First Light view, radar view tests). No PlayMode.
9. **Docs:** `design/prototypes/hardlight.md` District maps (the third map); `hardlight-tdd.md` §4 District generation and nav (the RaidGen-free slum path, the map hash). The GDD text waits for kr0's accept of D256, then gdd-keeper folds it.
- **Out of scope:** any change to `undercity.json` or the Undercity build; Liberation and Uplink; FlTune numbers; `HlHud`, `Runtime/Ui` (the tutorial flow thread); the dashboard `MinimapExport`; edge art.
- **Player moment:** First Light feels like one cordoned-off block of the Krew's neighbourhood: every camera is a short run away, the walls say where the fight is, and no street leads into nothing.
- **Fun criteria:** median run between consecutive cameras on the capture path 25 s or less, none over 40 s; every street that meets the edge ends in a visible wall or shutter in chase and top-down captures; the hunt clears in 2 to 5 min for the playtester; raid build no slower than the Undercity's (target under 2 s).
- **Builders:** implementer only (no juicer: no feel change); skills `metr0niks-unity`, `unity:unity-cli`; no new package. **Specialists:** game-feel (evidence mode, on the verifier's captures); exploit-hunter none; narrative-consistency none (walls reuse the State edge kit, ASSET-114, no new names).
- **Implementer note (2026-12-02, on main 0afd53f84):** built as planned. `firstlight.json`: 48 streets, 116 of 278 lots (no lot straddles the crop), 201 prims, 17 landmarks; `undercity.json` byte-identical and every Undercity golden unchanged; only `TutorialSoloKeepsItsStateHash` re-recorded (.NET 8); protocol 132. **Vault:** kr0 2026-12-02: First Light has a vault as part of the onboarding; the tutorial thread placed one band-2 vault in the slum map with camera 0 beside it (419a58285, protocol 133). **Outside the claims (one line each, the QA thread holds them):** `Sim/RaidConvoyDoors.cs` (the crew hazard loader reads `Level.MapName`, else First Light would load `undercity.json`'s U1 to U6 in the wrong frame) and `Runtime/Dressing/Undercity/UndercityDebris.cs` (paved rects of the level's map). The skyline moat uses the walled map's mouths, but its corridor and highway constants are still the Undercity's (a look item for the tech-artist pass). Raid build in the Editor 0.8 to 0.9 s warm (the Undercity's 5.1 to 5.3 s). No undercity fallback anywhere (kr0: no compat code): `District` sets `RaidLevel.MapName` from the file it loads; the views take the map name as a required argument. Tests run: sim tier full PASS (2655, before the no-compat commit), then the First Light, golden, hazard and map classes PASS after it and after the rebase; Unity `utest --changed`: shard 3 PASS (about 60 classes incl. HardlightFirstLightEdgeTests, UndercityEdge and Moat), shards 1 and 2 voided by a mid-run commit and the rerun stopped for speed mode, so those Unity classes run on main. No `FirstLight.unity` shortcut scene (dropped by the orchestrator: the Sandbox thread lists `firstlight` from `Resources/Maps` through `RaidLevel.MapName`, which stays public and stable). Fun criteria (camera run times, edge captures, hunt length) are the verifier's and game-feel's.
  Sim events for the juicer: none (no juicer on this slice; no new event).

### SailOut Uplink: boss, Breaker, game HUD (2026-12-02)

[Plan](design/plans/2026-12-02-sailout-uplink-boss-breaker-hud.md). **U-1 Juggernaut built** (on main): `SailOut/Runtime/SoJuggernaut*.cs`, rules tests `SailOut/Tests/SoJuggernautRulesTests.cs`, prefab `Enemies/so_juggernaut.prefab` (Hardlight r12 parts baked), mission flow splice 3, hack, boss lands 8 s later, charge from its landing, hold at 100% while it lives, extract when dead. `SoUplinkCheck` PASS end to end with the boss (tour of its moves, armour, phases, scripted kill). Tiny hook in `SoBellE.cs`: `SoTarget.Armour` and `Hit(..., light)`; `SoBellE.Dummies` off in the Uplink scene (kr0: no test dummies). Left out: pillar slam, enraged tick packs, Blackout, camper rules. The scene's prefab wiring (`Wire Juggernaut Into Uplink Scene`) is saved in `SailOutUplink.unity`, uncommitted with the other agents' scene edits.
Sim events for the juicer: `SoJuggernaut.OnBeat(name, at)`: warn, land, stomp, charge tell, charge, charge wall, block tell, block, block ricochet, blocked, ricochet, core open, smash tell, smash, grab tell, grab, drop, throw, throw land, hurl tell, hurl, hurl land, call tell, call, bash tell, bash, stagger, phase 1, phase 2, enrage, hit mech, die; `SoJuggernaut.OnHurt(dmg, at, core)`.

**Uplink plaza (2026-12-02, kr0: the boss area must read like a city):** `SailOut/Editor/Dress/SoDressUplinkPlaza.cs` replaces SoDressPodium, SoDressForecourt and SoDressDeck. The podium island is gone: the terminal stands on a flat street-level floor (r 63, -1.05) at (485, -1, 62), four pylon pairs at r 26 with holo screens (colliders `SlamPillar`), a metroliner viaduct with a stopped train and station on the north edge, South Street with parked cars, kit-building frontages, the State frontage at x 548 with the vault gate (`VaultSpots` "Vault podium" moved there) and the monument. Check Uplink Run PASS (boss lands 18 m off, killed, extract). Open: the spine lamp in the middle of the link road (SoDressLights), the megablock row's corners inside r 63 (x < 444), cohesion check not re-run.

**U-4 god mode and QA video (2026-12-02, local commits, not pushed):** console `god` (`SoHealth.God`, player only, off by default, GOD tag after the armour number in `SoGameHud`; test `SailOut/Tests/SoGodModeTests.cs`). `Metr0niks/SailOut/QA Playthrough Video` (`Editor/SoQaRun.cs` plus the Editor-only `Runtime/SoRecorder.cs`) plays the whole Uplink through the input seams (new seams: `SoMech.TestJumpHeld`, `SoMaintDroids.TestE`) and records it at 1280x720, 20 fps of game time, with the HUD; walks are time-lapsed 3x. Video `/tmp/claude-1000/qa-run/sailout-uplink-qa.mp4` (3:41), report `feedback/synthetic/qa/2026-12-02-sailout-uplink-qa.md`. Main findings: the Juggernaut dies in 12 to 27 s to Bell-E's Perfect rockets (it never reaches the hold at 100%), the hold after it is a 76 s idle, the chase camera goes inside the boss, the world labels overlap.
Sim events for the juicer: none new (`SoHealth.OnDamage` is not raised while god is on).

### Foundry 2 with the Industrial Zone pack (paused by kr0 2026-12-01 18:05Z)

Plan [design/plans/2026-12-01-foundry-overhaul.md](design/plans/2026-12-01-foundry-overhaul.md), full board text in the archive. F1 to F4 built in SailOut; [GDD-D238](decisions/gdd-decisions.md) Proposed. Resumes when kr0 says so.

### Shootable hazards slice B, Foundry (on hold by kr0 2026-11-28)

[GDD-D206](decisions/gdd-decisions.md) Proposed; slices A and C on main; slice B WIP on branch `hazards-b`. Full plan text in the archive.

### Dao shop and mission modifiers (not built)

[Plan](design/plans/2026-11-23-dao-shop-mission-modifiers.md); slice C (buy and sell) built 2026-11-23, the rest waits for kr0 to pick it up. Contracts were removed since ([GDD-D236](decisions/gdd-decisions.md)), so the plan needs an architect pass before any build.

## Done since the 2026-11-29 trim

Ops Orbit city map A to D; Uplink director and juice; Alert Level panel; whole-op timer; ? stop powers and vow cards (D233, D240); contracts removed (D236); a lost mission loses the op; kr0 tuning answers D241 to D244 (Bazaar 75%, Swarm vow); District 1 polish and garage simplify (D220 to D224); Liberation and Uplink split with the objective HUD (D207 to D214); hazard trips and drone orb falloff (D247, D248, protocol 123); easier Liberation (protocol 124); unskippable onboarding and HUD reveal (D249, D250); Dao's map-to-garage cinematic (D252); shared F2 feedback modal with session logs; Undercity visual waves 0 to 2, S1 deck and round 4; main-tip gate and test flow; release `20261202-0322-f31c0f928`; First Light (D255, protocol 130); minimap radar (D253); State cameras (D254); shader pass.

## Last 5 decisions

- [GDD-D255](decisions/gdd-decisions.md) (kr0, 2026-12-02): op 1's first mission is First Light, its own mission kind; the Liberation stays a kind for later.
- [GDD-D254](decisions/gdd-decisions.md) (kr0, 2026-12-02): State cameras are bigger, with a sweeping beam and a patrol when one breaks.
- [GDD-D253](decisions/gdd-decisions.md) (kr0, 2026-12-02): the minimap radar "Krew Ears" bottom right.
- [GDD-D252](decisions/gdd-decisions.md) (kr0, 2026-12-01): the opening's first city map is a short cinematic; Dao greets on the first map.
- [GDD-D251](decisions/gdd-decisions.md) (kr0, 2026-12-01): First Light easier (amended by D255).
