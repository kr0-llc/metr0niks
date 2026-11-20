# Metr0niks board

Read first, update last. One page. Every plan, hand-off and verifier note of the 2026-11-08 to 11-19 sprint is verbatim in [archive/board-2026-11-19.md](archive/board-2026-11-19.md) (before that: [archive/board-2026-11-08.md](archive/board-2026-11-08.md), [archive/board-2026-11-03.md](archive/board-2026-11-03.md)). A new plan goes in its own section under **Plans** below and moves to the archive when its slice is Done.

Refreshed 2026-11-19 (main 97ee3b2, protocol 24).

## Goal

Hardlight is the game (`unity/Assets/Hardlight`, shared rules in `unity/Assets/Core`). [`design/gdd.md`](design/gdd.md) is the game as it plays, [`design/backlog.md`](design/backlog.md) what is designed but not built. The campaign: First Light (op 1, the Undercity) opens the garage hub and the city map; op 2, the Foundry Belt (Convoy, Safehouse, Strike, Uplink), now plays; ops 3 to 6 wait on unbuilt step kinds (Bazaar stall, Salvage yard and their districts).

Working rules (kr0): ship first (compile plus scoped tests, merge promptly, kr0 tests by hand); no backwards compatibility (protocol, goldens, saves and codes may break); single player first, co-op checked after; at most 5 Unity Editors, close yours when done; automated runs start with music off.

## Next for the crew: sprint from 2026-11-20 (proposed, waiting on kr0's order)

kr0 approves or reorders this on the Review Desk (question `q-sprint-2026-11-20`). Until then, order 1 and 2 may start (they finish the sprint that just closed); 3 to 5 wait for kr0. At most 3 threads at once, never two on the same files.

| Task | Who | Notes |
| --- | --- | --- |
| 1. **Lock in op 2 and the harder mobs.** kr0 plays op 2 (Convoy, Safehouse vows, Strike, Uplink with snipers), the smarter mobs and the Riot Captain; the crew runs what was skipped and fixes what kr0 finds | playtester, game-feel, anomaly-hunter (plan and audit), implementer, juicer | Owed: playtester camper/kiter/ace sweep and the game-feel build verdict on smarter mobs; the lone walker and the Juggernaut back away from a still mech before a sprint or hurl; the rooftop camper is barely touched (fallback: 2 flank drones). Desk answers it needs: `q-foundry-op2-look`, `q-safehouse-vows`, `q-foundry-uplink-snipers`, `q-collection-rules`, `q-krew-comms-lines`. Ends with kr0's word on [GDD-D138](decisions/gdd-decisions.md), [GDD-D142](decisions/gdd-decisions.md), [GDD-D144](decisions/gdd-decisions.md) to [GDD-D147](decisions/gdd-decisions.md) |
| 2. **Ship it: next itch build and online play live.** A release pass from main with op 2 unlocked; `play.kr0.space` serves the web build; every surface's feedback lands in the one intake | verifier (release lead), implementer (web) | Windows `hash3600` re-record (`preflight.ps1 -RecordHash`), CJK sign font check on Windows and Mac; kr0 runs butler. Online: the domain still points at domain.com nameservers (see Open for kr0); fallback is a Tailscale funnel for the game only. [TDD-D44](decisions/tdd-decisions.md) to accept |
| 3. **Make the Foundry Belt feel like a foundry.** Foundry plan slice 8 (slag vats and pools, chimney falls, steam vents) and L (building kinds, palette, day and night) | architect, implementer, juicer, tech-artist, art-director, critic, city-planner, exploit-hunter | [Foundry plan](design/plans/2026-11-16-foundry-belt-build-plan.md) sections 10 and 11; [GDD-D131](decisions/gdd-decisions.md) steam numbers; art budget logged in `art/spend.md` |
| 4. **Frames: Breaker and Longshot.** Foundry plan slice 9: five slots with alternatives, frame base stats, the Longshot's Scope cannon, Mk mods, the Longshot unlocked at node 2 | full crew, exploit-hunter, game-feel | kr0 2026-11-16: Breaker and Longshot first. Card art for Minigun and Shotgun (ASSET-043) rides along (Scenario sign-in needed). Backlog parts (slice 14) follow as frame alternatives |
| 5. **Night Bazaar, op 3.** Foundry plan slice 10: Bazaar profile and generator, Bazaar stall, Salvage yard, two extra pods a wave; unlocks ops 3 onward | full crew, city-planner, lore-writer, art-director | Builds the two step kinds that keep ops 3 to 6 locked (`Ops.KindBuilt`) |
| 6. **Housekeeping (milestone trim, alongside).** Trim the decision logs to the 10 newest each with accepted rows folded into the GDD and TDD; trim `tuning-runs/README.md`; branch and worktree cleanup (K, kr0 names what may go); close parked threads | gdd-keeper (`trim`: the GDD log and backlog), architect (TDD log), verifier (small model) | CLAUDE.md "Trim at each milestone". `gdd-decisions.md` holds about 120 rows, `tdd-decisions.md` about 35 |

### Implementer build note (2026-11-19)

Built on `claude/project-thread-w48w20`, not pushed. No Unity in the container: **not compiled, no Unity tests run**; every member used was grepped for its signature. `npm test` passes (exit 0, `review: ok (607 items)`). No `Sim/` or `Gen/` file touched: no hash term, no golden moves; a clean raid's Setup bytes are unchanged (bit 16 is written only for a dev room), PilotSet and Lobby gain one trailing byte each.

- **Core** (`Core/Campaign/{CampaignSave,Campaign,CampaignCode}.cs`): `CampaignSave.Dev`; `Campaign.MarkDev()`, `IsDev`; `CampaignCode.DevFlag` = 4 in the op flag byte, `Decode` reads it and refuses `flags & ~7`; version stays 8.
- **Net** (`Net/{NetMsg,NetClient,NetHost}.cs`): `PilotInfo.Dev`; `RaidSetup.DevRoomBit` = 16 and `DevRoom` (written and read in `W.Setup`/`R.Setup`); `NetClient.SetDev` and the trailing PilotSet byte, the Lobby mask read with `R.More`; `NetHost.SetLocalDev`, `DevMask()`, `DevRoomNow`, the PilotSet byte read with `R.More`, the mask after the op block, `DevRoom` set in `BeginRaid`.
- **Runtime** (`HlGame.cs`, `HlGame.Coop.cs`): `DevCampaignNote`, `DevRoomNote`, `DevCodeNote`, `IsDevCampaign`, `MarkDevCampaign()`, `RaidDevRoom` (set from the Setup in `StartNetDrop` and on a resync, false in `DropIn`), static `NothingBankedNote(devRaid, devCampaign, devRoom)`, and `EndBankingNothing(raid, devConvoy, devRoom)`, which `EndDevRaid` now calls (the old `Dev.Used`/dev convoy path is the same code); `ResumeFromCode` toasts "Dev campaign: made with dev tools: level N, S scrap. Its raids bank nothing." for a dev code; `PushPilot` sends the mark. **UI**: `GarageScreen.DevChip` (pink DEV beside SAVE CODE), `TitleScreen.DevTag` (on the save code card), `LobbyScreen.DevTag` after a dev pilot's name.
- **Dev console** (`Dev/{DevConsole,DevConsole.Setup,DevScenario}.cs`): `DevConsole.Taint` (None, Campaign, SoloRaid) as a new `Add` argument (`taints:`), `TaintOf`, static `MarksCampaign(taint, net)`, `MarkDevCampaign()` and `MarkedDev`. `Exec` marks after a run whose result is not an error, before `RefreshUi`/`PushPilot`; a Campaign command that throws marks only if the encoded campaign changed. `DevScenario.Apply` (solo) marks the fields it applies without `Exec` (scrap, loadout, hand, level, bandwidth, rscrap, god, noclip, freeze, infinite), only on success. `resume`, `freshsave`, `seed`, `restart`, `convoy`, `strike`, `tune`, `bosses` and the views carry no taint.
- **Docs**: `hardlight.md` Dev tools (which commands mark, chip, dev room); `hardlight-tdd.md` 7 (Dev room row: PilotSet byte, Lobby mask, Setup bit 16) and 8 (the mark, the flag bit, a dev campaign banks nothing).

**Tests (EditMode) and what each proves.**
- `Core/Tests/CampaignCodeTests`: `TheDevMark_RoundTripsInTheCode` (dev and clean both ways), `TheDevMark_SitsInBit2OfTheOpFlagByte_NextToInOpAndSweep`, `AnUnknownOpFlagBit_IsStillRefused` (bit 8 refused, bit 4 alone reads dev), `TheDevMark_DoesNotBumpTheCodeVersion` (version 8, same length).
- `Core/Tests/DevCampaignTests` (new): `MarkDev` sets the field; a new campaign is clean; the mark survives an extract, a death, a finished climb, `LeaveOp`, the code; a dev save passes `Validate`; JSON keeps it and a file without the field reads clean at the current version.
- `Tests/HardlightDevCampaignTests` (new, HlGame without a scene): the note order; on a dev campaign `EndBankingNothing` leaves the encoded campaign (bank, level, highest, op step, wear, records, crate item) unchanged, clears InRaid, no death, toasts the note, stays dev; an op raid's step does not move; a clean campaign takes the normal path and `Advance` banks; `Dev.Used` still says "Dev raid"; a dev room banks nothing on a clean campaign (stays clean) and on a dev one; no room, no dev room; `MarkDevCampaign`; New campaign clears; dev and clean codes load with their own mark and toast; JSON; garage chip and title tag only for a dev campaign; the lobby tag is pink DEV.
- `Dev/Tests/DevConsoleTests`: `TaintTable` row per command (like `CoopTable`); the solo/co-op rule; solo `rscrap 500`, `god on`, `wave 4`, `spawn walker`, `heat 20`, `killall` mark; views and reads do not; failed commands (bad argument) do not; co-op host raid commands do not; with a game, `level scrap give fit loadout hand unlock mk item` mark the campaign and its code, and `scrap` in the co-op lobby too; failed campaign commands leave it clean; the guard: every command without a taint leaves the encoded campaign unchanged (seed held fixed); `resume` keeps the loaded code's own mark.
- `Dev/Tests/DevSetupTests`: `setup mk 3`, `god`, `rscrap 50`, `wave 3`, `bw 40`, `infinite heat` mark; `scenario wave4-elites-mk3` marks; `setup cam far`, `check` and a failed `scrap` do not; the host's `setup god wave 3` in the co-op lobby (deferred) does not; `setup mk 3` with a running game marks its campaign.
- `Tests/Net/NetCoreTests`: the dev byte reaches the host and clears; an old PilotSet without it reads clean; the Lobby mask reaches the guest for host and guest; an old Lobby without it reads clean; bit 16 round-trips beside the Warden bit and is spare; the host sets it for a dev guest or a dev host, not for a clean room; host and guest hashes still match in a dev room. The Rig records each machine's Setup (`SetupOf`).

**Unconfirmed without a compiler or a scene (verifier, on PC).** Compile and run `--filter Metr0niks` / `Hardlight` EditMode. The `op` taint is in the table but not run in EditMode (it opens a scene). (b) end to end in a running game (a solo `god on` then extract shows "Dev campaign: nothing banked", chip appears) and (c) in a real two-machine room (lobby DEV card, both reports) are untested in play; the extract and death paths share `EndBankingNothing`, tested directly, not through `OnExtracted`/`EndByDeath`. The DEV chip positions (garage x 700 at the top row, title card top right) need a look. For the exploit-hunter: a crash mid-raid on a dev campaign still resolves as a death on load (`ResolveInterrupted`, unchanged); `seed 1234-L5` sets the level through the garage's own replay code and is not tainted (a player feature); `bosses warden` and `tune` change the next raid's rules and are not tainted (not in the plan's list).


**Round 2 (2026-11-20, after kr0's PC run: compile clean, EditMode 622/622, npm test ok; review `feedback/synthetic/2026-11-19-dev-campaign-mark-review.md`, exploit-hunter `feedback/synthetic/exploit-hunter/2026-11-19-dev-campaign-mark-audit.md` block). Not recompiled since; no `Sim/` or `Gen/` edit.**
- **EX-1 / m4** (tune and bosses bank clean): new `DevConsole.Taint.SoloRules` on `tune` and `bosses`; it marks in solo only when `HlGame.DevRules(run.Tune, run.Rules)` holds afterwards (a list, a reset, `bosses juggernaut` mark nothing). Co-op: `NetHost.DevSetup` (a non-default `Move` or any `Rules` in the Setup) sets `RaidSetup.DevRoom` in `BeginRaid`, so nobody banks under a host's tune or Warden switch. Belt: `HlGame.DropIn` marks when `HlGame.DevDrop(DevClimb, run.Tune, run.Rules)` (read before vows apply).
- **EX-2 / M1** (switches outlive their campaign): new static `HlGame.CampaignReplaced`, fired by `NewCampaign` over an existing campaign (NEW CLIMB, `freshsave`) and by `ResumeFromCode` (the title paste and `resume`); it clears `run.Tune` and `run.Rules`, and `HlDev.WireGame` (from `HlDev.Early`) clears `HlDev.Session.Flags`. Belt: solo `DevConsole.ApplySession` marks when `Session.Flags.Any`.
- **EX-3 / M2** (seed level code, restart): `restart` is a `Campaign` taint; `seed` marks when `SeedCode.TryParseCode` gives a level above 0; `DropIn` marks a `DevClimb` raid; `NewCampaign` resets `DevClimb`.
- **m1** (stale report lines): `EndBankingNothing` clears `LastCrateItem`, `LastCrateLeft`, `LastCubesLost` and sets `LastNothingBankedDeath` (from `EndDevRaid(death)`); `ReportScreen.ReceiptTitle` shows MECH DESTROYED for it (`LastWasDeath` stays false: no death counted, as `ADevRaid_DeathIsNoDeath` pins).
- **Docs d1/d2**: `hardlight-tdd.md` 7 (dev room from tune/rules), 8 (the save-version rule's TDD-D50 exception; round 2 items), 10 (`DevCampaignTests`, `HardlightDevCampaignTests` and the rest); `hardlight.md` Dev tools paragraph without code names, restart/seed/tune/bosses in the lists, the `bosses` paragraph and the `level`/`restart` line say they mark; one line each in `.claude/agents/{playtester,anomaly-hunter}.md` (test banking, the receipt, crates and level-up on a clean campaign by hand); TDD-D50 row: the m2 countdown race as a known limit (EX-4, the hand-forged code, was already there).
- **Tests**: `DevConsoleTests` `TaintTable` (restart Campaign, tune/bosses SoloRules), `MarksCampaign_SoloRulesInSoloOnly`, `Solo_ADevTune_MarksTheCampaign_AListingOrAResetDoesNot`, `Solo_BossesWarden_MarksTheCampaign_BossesJuggernautDoesNot`, `Coop_HostTuneInTheLobby_DoesNotMarkTheCampaign`, `Seed_ALevelCode_MarksTheCampaign_APlainSeedDoesNot`, `ApplySession_ADevSwitch_MarksTheCampaign_NoSwitchDoesNot`, `OnCampaignReplaced_DropsTheSessionsSwitches`, `HlDev_ANewCampaignOverAnOld_ClearsTheSessionsSwitches`; `HardlightDevCampaignTests` `DevRules_...`, `DevDrop_ADevClimbRaid_IsDev`, `CampaignReplaced_FiresOnANewCampaignOverAnOld_AndOnACodeLoad_NotOnTheFirst`, `ANewCampaign_DropsTheDevClimb`, `EndBankingNothing_LeavesNoReportLineFromAnEarlierRaid`, `EndBankingNothing_ADeath_IsSaidAsADeath`, `ReceiptTitle_ADeathThatBankedNothing_IsMechDestroyed`; `NetCoreTests` `AHostsDevTune_MakesADevRoom`, `AHostsWardenSwitch_MakesADevRoom`, `TheDefaultTuneAndRules_AreNoDevRoom`.
- **For the juicer thread that owns `Runtime/Feel/PropagandaFx.cs` (review m3, not done here):** the NEW POSTER and NEW MONSTER chips (`PropagandaFx.cs:126`, `:204`) gate on a dev raid only; they should also stay off when `HlGame.IsDevCampaign || HlGame.RaidDevRoom`, since such a raid banks no poster or bestiary entry.
- **To confirm on PC:** compile; `--filter Hardlight.Tests.Dev`, `HardlightDevCampaignTests`, `NetCoreTests`; the PlayMode `ADevRaid_DeathIsNoDeath` still passes; by hand, `god on`, abandon, NEW CLIMB, drop in: god is off and the extract banks.

Sim events for the juicer: none.

**Dev campaign mark verified 2026-11-20 (orchestrator, evidence from kr0-linux; no play runs).** Review `feedback/synthetic/2026-11-19-dev-campaign-mark-review.md` (ship with notes; M1, M2, m1, d1, d2 fixed in round 2; m3 left for the PropagandaFx owner). Exploit audits `feedback/synthetic/exploit-hunter/2026-11-19-dev-campaign-mark-audit.md` (block) then `-r2` (pass: EX-1 to EX-3 closed; the hand-forged code stays an accepted limit, as in [TDD-D50](decisions/tdd-decisions.md)). Unity 6000.6.5f1 batch, muted, own worktree, at 1b1b1d9b: compile clean; EditMode 640/640 (Core 346, Dev 179, NetCore 88, DevCampaign 23, GoldenHash 4); PlayMode DevRaidSavePlayTests 2/2; `npm test` green. Goldens unchanged. Files released. DEV chip positions still want a look by eye.

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Dev campaign mark (thread "Add break-it QA agent and devconsole scenarios") | Plan's claims: `Core/Campaign/{CampaignSave,Campaign,CampaignCode}.cs`, `Core/Tests/{CampaignCodeTests,DevCampaignTests}.cs`, `Dev/{DevConsole,DevConsole.Setup,DevScenario}.cs`, `Dev/Tests/{DevConsoleTests,DevSetupTests}.cs`, `Runtime/{HlGame,HlGame.Coop}.cs`, `Runtime/Ui/{GarageScreen,TitleScreen,LobbyScreen}.cs` (chip), `Net/{NetMsg,NetClient,NetHost}.cs`, `Tests/Net/NetCoreTests.cs`, `Tests/HardlightDevCampaignTests.cs` | **On main 2026-11-20** (EditMode 640/640, PlayMode 2/2 on kr0-linux; exploit re-audit pass; files released). [TDD-D50](decisions/tdd-decisions.md) Accepted: a campaign a dev command touched banks nothing, the code carries the mark, a dev pilot makes a co-op raid bank nothing. Plan in the archive board |
| Make Hardlight playable online | `tools/web/**`, `deploy/**`, `unity/Assets/Hardlight/Web/**` | Built and verified in a browser; auto deploy of main runs on kr0-linux; the tunnel waits on the domain's nameservers |
| Concept the Enforcer enemy | `art/specs/ASSET-078-enforcer-concepts.md`, `art/drafts/ASSET-078/**`, `art/prompts/ASSET-078-*` | Three concept sheets (A Lawman, B Interceptor, C Magistrate, 60 CU) on the Review Desk as `q-enforcer-concept`; waits for kr0's pick before any mesh |

Every other claim is released.

## Done this sprint (2026-11-08 to 11-19, all on main)

- **Campaign:** garage hub and city map (op 1 opens them), op flow, the resume code as the only save ([TDD-D40](decisions/tdd-decisions.md)); First Light is always redone solo as the Undercity's Uplink ([GDD-D148](decisions/gdd-decisions.md)); a downed pilot banks nothing at the extract ([GDD-D136](decisions/gdd-decisions.md)).
- **Foundry Belt op 2 playable:** generator, raid kinds and garrisons, Convoy ([GDD-D132](decisions/gdd-decisions.md)) and Strike with their views, the Uplink as the Juggernaut plus snipers ([GDD-D143](decisions/gdd-decisions.md)), Safehouse vows ([GDD-D144](decisions/gdd-decisions.md), [TDD-D49](decisions/tdd-decisions.md)); verified round 2 at protocol 24.
- **Bosses and enemies:** the Warden and the overpass Juggernaut behind `bosses warden` ([GDD-D133](decisions/gdd-decisions.md), [GDD-D134](decisions/gdd-decisions.md)); the Juggernaut dread kit; monsters harder ([GDD-D138](decisions/gdd-decisions.md)); the Riot Captain Elite, mesh and kit ([GDD-D142](decisions/gdd-decisions.md)); smarter mobs ([GDD-D145](decisions/gdd-decisions.md) drone squad and camping, [GDD-D146](decisions/gdd-decisions.md) walker sprint and stomp, [GDD-D147](decisions/gdd-decisions.md) Juggernaut hurl and drone call).
- **Pressure and reward:** Crackdown meter ([GDD-D137](decisions/gdd-decisions.md)); Dao pays for propaganda ([GDD-D135](decisions/gdd-decisions.md)); poster collection and bestiary ([GDD-D140](decisions/gdd-decisions.md), [GDD-D141](decisions/gdd-decisions.md), [TDD-D45](decisions/tdd-decisions.md)).
- **UI and look:** the UI build ([GDD-D115](decisions/gdd-decisions.md) Accepted and folded), Krew comms with portraits and no wave readout after wave 4, quiet beacons, cel shading and outlines, buildings pass with Chinglish signs, grimy street kit (ASSET-069), co-op pause on Esc and `?` feedback ([GDD-D139](decisions/gdd-decisions.md)).
- **Online and tools:** WebGL build, telemetry, heat maps and in-game feedback ([TDD-D44](decisions/tdd-decisions.md)); private dashboard; Hardlight Lab as an arena and tuning tool ([TDD-D46](decisions/tdd-decisions.md) to [TDD-D48](decisions/tdd-decisions.md)); anomaly-hunter and dev scenarios ([TDD-D42](decisions/tdd-decisions.md)); console autocomplete and build stamp; gap agent; DetMath and the separate grid ([TDD-D35](decisions/tdd-decisions.md), [TDD-D36](decisions/tdd-decisions.md)).
- **Release:** build 2026-11-18.642678da ready for itch (Windows, Mac), butler commands in [release/hardlight-2026-11-18-ready.md](release/hardlight-2026-11-18-ready.md); it predates op 2 and the smarter mobs.
- **Parked:** Metro Lab (open items in the backlog); Voxel2, CircuitForms, FrameMech and Protofactor scenes stay as built.

New crew agent (2026-11-19, kr0): **gdd-keeper** (`.claude/agents/gdd-keeper.md`) owns the text of `design/gdd.md` and `backlog.md`; agents hand it accepted decisions (`fold`), landed builds (`land`), trims and GDD findings (`lint`) instead of editing the GDD themselves.

## Open for kr0

On the Review Desk unless noted.

- **Sprint order:** `q-sprint-2026-11-20` (approve or reorder the table above).
- **Online play:** `kr0.space` still lists the domain.com nameservers, so `play.kr0.space` cannot work. Set Cloudflare's two nameservers at domain.com, or finish the transfer, or say "funnel" in the online play thread.
- **Release:** push build 642678da with butler (or wait for the sprint's build); Windows hash re-record; CJK sign font check on Windows and Mac; the teal-to-indigo palette shift from the buildings pass (confirm or revert).
- **UI leftovers:** UPLINK READY auto-extracts after 6 s (keep or drop); the GDD Charge line still reads "CHARGED · KILL THE BOSS" where narrative-consistency asked for "UPLINK CHARGED · DROP THE JUGGERNAUT"; Minigun and Shotgun card art needs a Scenario sign-in.
- **Rows built behind defaults, waiting on your word:** [GDD-D135](decisions/gdd-decisions.md), [GDD-D138](decisions/gdd-decisions.md), [GDD-D140](decisions/gdd-decisions.md), [GDD-D141](decisions/gdd-decisions.md), [GDD-D142](decisions/gdd-decisions.md), [GDD-D143](decisions/gdd-decisions.md) (sniper count), [GDD-D144](decisions/gdd-decisions.md) to [GDD-D147](decisions/gdd-decisions.md); [TDD-D43](decisions/tdd-decisions.md) to [TDD-D49](decisions/tdd-decisions.md).
- **Desk questions still open:** `q-foundry-op2-look`, `q-foundry-uplink-snipers`, `q-foundry-one-op`, `q-lore-contradictions`, `q-megacorp-crackdown` (new). Answered 2026-11-20 and folded into the GDD and backlog: collections, propaganda pay, tally and which boards, tagging, radio, rails, Safehouse vows, Krew comms lines.

## Follow-ups from kr0's desk answers (2026-11-20, thread "Apply Review Desk answers and Krew comms")

Not claimed yet; each needs a thread (the coordinator orders them with the sprint).
- **Megacorp ads count as propaganda** (`q-propaganda-which`, kr0's note on [GDD-D135](decisions/gdd-decisions.md)): Dao pays for torn megacorp ads and their cuts join the Poster collection. Full crew (economy). GDD says Planned.
- **Safehouse scene** (`q-safehouse-vows`): full-screen, animated like the title diorama, cyberpunk Catholic, friendly; vows drawn at random from a bigger, varied pool. ASSET-077 has no drafts yet: art-director drafts first. Vow duration and collection wait on [GDD-D144](decisions/gdd-decisions.md) (the decision-rulings thread).
- **Music review mode in the lab** (`q-jsr-radio`, kr0: "I want to listen to the radio and any audio assets and provide marks and submit"): a lab or desk tool, marks through the one Review Desk intake.
- **Pirate radio** (backlog row): synthwave plus breakbeat mix; the architect writes a decision row before it is built.
- **Krew comms on the card:** three of kr0's rewritten lines run 10 to 15 words (the comms test now allows 15); check they fit the 640 x 104 card in play. `Comms.SpeakerFor` fallback still gives GetToUplink to Dz33, the lines file says Dao.
- **GDD gaps the gdd-keeper found:** Collection opens only from the title (GDD-D140 says a garage button too); vows not in the GDD until GDD-D144 settles.
- **Older calls (thread only):** anomaly-hunter `play` mode stays dormant until you lift the no-autopilot rule; branch deletion list (K); SSAO at half resolution and HDR grading; tick run speed 10.9 m/s; who leads the State.

## Known issues

- NetPlayTests: 2 report-to-garage failures (smarter mobs verifier).
- `Playthrough(coop,3)` timed out at 900 s on 2026-11-16; not rerun (no autopilot runs).
- Mono vs .NET 8 sim hash: only Level1Solo matches; parked until a cross-platform build test ([TDD-D36](decisions/tdd-decisions.md)).
- UI: N1 root cause unknown (guarded); review leftovers M1, M2, S3 to S5.
- Second Play without a domain reload throws on the cached `HlUi.Strip` sprite.

## Plans

None open: the next plan lands here when kr0 orders the sprint.

## Last 5 decisions

- [GDD-D148](decisions/gdd-decisions.md) (kr0, 2026-11-19, Review Desk): a solo pilot always redoes First Light; it is the Undercity's Uplink mission.
- [TDD-D50](decisions/tdd-decisions.md) (kr0, 2026-11-19): a dev-touched campaign is marked, banks nothing, and the code carries the mark; anomaly-hunter keeps its name.
- [GDD-D143](decisions/gdd-decisions.md) (kr0, 2026-11-19): the Foundry Uplink boss is the Juggernaut with snipers; the sniper-team boss is dropped (the count is still Proposed).
- [GDD-D139](decisions/gdd-decisions.md) (kr0, 2026-11-18): Esc pauses the raid for everyone, co-op too.
- [GDD-D136](decisions/gdd-decisions.md) (kr0, 2026-11-18, Review Desk): a downed pilot at the extract banks nothing, on the climb too.
