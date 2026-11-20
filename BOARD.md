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
| Finish the garage experience | Implementer: `Runtime/Ui/{GarageScreen,GarageFrames(new),PlayerWords}.cs`, `Resources/Ui/Garage/Frames/**`, `Tests/{HardlightGarageViewTests,HardlightUiBuildTests}.cs` (garage tests only). Juicer and tech-artist: `Runtime/Garage/{GarageStage,GarageCrew,GarageMech,GarageKit,GarageAmbient(new)}.cs`, `Runtime/Feel/{GarageFx(new),FeelCues,HlSynth}.cs`, `Runtime/Feel/Tests/GarageFxTests.cs` (new). Art-director: `art/specs/ASSET-043-*`, `art/drafts/ASSET-043/**`, `Resources/HlItemCards/**` | Planned 2026-11-20 (architect); kr0 asked 2026-11-20. Plan below; audit `feedback/synthetic/2026-11-20-garage-audit.md`. View only, no rule change |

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

### Garage finish: plan (architect, 2026-11-20; thread "Finish the garage experience")

**Track:** full crew. This is a view-only slice, but it spans the UI, the bay, audio and art, and it has a co-op garage. Nothing changes in `Sim/`, `Core/` or `Net/`: no rule, hash, golden or save change. Frames stay unbuilt (GDD Campaign, "Frames and a simple kit", Planned). **Grounding:** GDD "Garage"; lore `place.garage` (canon: Spooky J's bench, Dz33's rig, Dao's counter, under a viaduct); art ASSET-052 (the title diorama's motion), ASSET-056 `garage-bay-v1` (the framing), ASSET-043 (cards), the canon `frame.breaker` and `frame.longshot` turnarounds. **Audit:** `feedback/synthetic/2026-11-20-garage-audit.md`; G1 to G10 below are its top 10.
- **(a) Frame tease (implementer).**
  - What: a new `Runtime/Ui/GarageFrames.cs` builds a FRAME strip on PARTS, a column of two cards at the left edge (about x -820, y -230 to 300 at 1080p; clear of the mech, the status strip and the shelf).
  - Breaker card: the canon turnaround's front three-quarter pose (a RawImage `uvRect` crop, about u 0 to 0.245), pink rim, BREAKER and YOUR FRAME.
  - Longshot card: the same crop of its sheet, tinted grey, under the hatch, with an ink stamp NOT YET AVAILABLE. It is not interactable: a click plays a soft deny and changes nothing.
  - Art: copy both `art/characters/*/canon/turnaround-v1.jpg` files to `Resources/Ui/Garage/Frames/{breaker,longshot}.jpg`.
  - Pure `GarageFrames.Cards()` returns id, name, art path and available. **Tests:** both frames show their art; the Longshot is never available; a click on it leaves `CampaignCode` byte-identical.
- **(b) Animated bay (juicer, with the tech-artist reviewing the look).** G2, G3, G7.
  - Motion lives in a new `Runtime/Garage/GarageAmbient.cs`, driven on unscaled time, with the props built in `GarageStage`.
  - Motion list: the gantry trolley creeps and the hoist sways; neon tubes flicker and hum; the hologram lines scroll; welding bursts throw real spark particles; steam vents and pipe drips; dust in the work light; rain past the cut-away; the mech idles (lamp pulse, vent puffs).
  - The named crew get places in `GarageCrew` and `GarageStage`: Spooky J at a bench by the mech, Dz33 at a rig of screens, Dao behind a counter. Each is a block figure in the palette of their canon sheet, with arm swings and a beat when their tab opens.
  - A new `Runtime/Feel/GarageFx.cs`:
    - subscribes `OnFit`, `OnSelect` and `GarageMech.OnShown` (G1: a register and scrap count-down on a buy, a clamp, spark and ratchet on a fit, a hum on a preview);
    - adds a 1.2 s camera push-in from the title's framing on entry, riding on top of `FrontPose` in LateUpdate, the way `UiFeel` breathes the title (G7);
    - adds an ambient bed (room tone, rain, crane) as new `Sfx` cues in `FeelCues` and `HlSynth`.
  - Every motion becomes a fade or stops under reduced effects. Unscaled time, 0 GC per frame. `GarageFx` decides only presentation; it never decides a buy.
  - **Tests (`GarageFxTests`):** the hooks fire one cue each; reduced effects zeroes the motion; the intro pose ends exactly on `FrontPose`.
- **(c) UI polish (implementer).** G4 to G10.
  - **Cards:** a taller art box, so 3:4 art reads at about 150 px or more; a rarity mark; Mk on owned weapons; WORN n% on worn parts, and Repair lists the worn parts.
  - **Slot tabs:** `SlotIcons` on the slot tabs, plus a NEW dot on a slot holding an unseen crate part. Scroll arrows on the card list when it overflows.
  - **Keys:** Q and E (and 1 to 3) cycle the crew tabs; the arrows and Tab walk the slots and cards; Enter acts.
  - **Refresh:** update the cards in place rather than rebuilding them on each click, so selection and focus are kept.
  - **Success line:** BOUGHT or FITTED with the part's name.
  - **Crew tabs:** the crew portraits on the tabs (`Krew.Portrait`).
  - **Collection:** a COLLECTION link in the garage (GDD-D140's built default).
  - **Fixes:** move the first-visit tip clear of the status strip (G9; extend the overlap test to every top-left piece); drop `Initials`.
  - **Wall tags:** rename NEO-SCRAP, THE SCRAPYARD and HACK THE PLANET to un-named crew tags until lore-writer proposes names (this is a `GarageStage` text edit; the juicer makes it, since it owns the file).
  - **Tests:** extend `HardlightUiBuildTests` (garage) and `HardlightGarageViewTests`: rarity, Mk and wear words; the NEW dot; the keyboard cycle; no overlaps at 16:9, 16:10 and 21:9; MinText 22.
- **(d) Card art (art-director, then implementer).**
  - ASSET-043 now lists 15 ids (uplink added) and names the files `HlItemCards/<id>.jpg`. The loader (`GarageScreen.CardArt`) already picks them up by part id, and the hatch stays as the fallback.
  - Drafts wait for the budget card with kr0; kr0 marks them on the Review Desk; nothing becomes canon without kr0.
  - **Test:** every `Parts.All` id resolves to art or to the hatch, and a known-missing list must only shrink.
- **Order:** (a) and (c) by one implementer; (b) in parallel by the juicer (no shared file); (d) when the art lands. **Out of scope:** frame rules and the Longshot kit (sprint task 4); the co-op partner's ready state and mech in the bay (to `design/proposals.md`); city and district files (the Foundry thread); `Sim/`.
- **Player moment:** you walk off the title into a living Krew garage at night. Spooky J's welding throws sparks while Dz33's screens scroll, and buying from Dao rings the register as the part clamps onto your Breaker. Across the bay, the Longshot waits on its stand, greyed: NOT YET AVAILABLE.
- **Fun criteria (game-feel grades):**
  - a buy and a fit each have a felt beat within 0.1 s, in sound and motion;
  - something moves in every quarter of the frame, and nothing moves faster than the UI's eye-path;
  - every card reads its part, price, rarity and state without a hover;
  - the Longshot tease reads "coming" in under 2 s and never reads as clickable;
  - the whole flow works on the keyboard alone.
- **Specialists:**
  - `game-feel` build mode after (b)+(c) (the fun gate);
  - `narrative-consistency` plan mode now (wall tags, NOT YET AVAILABLE, the crew's depictions against their sheets; frame lore is still proposed);
  - `exploit-hunter` none (no economy or rule change; test (a) pins the tease);
  - plus `playtester` (a UX screenshot pass at 3 aspects), `tech-artist` (the bay against ASSET-052 and `garage-bay-v1`), `anomaly-hunter` audit mode (Esc, focus and softlocks in the garage), and `art-director` (d).
- **Skills and packages:** `metr0niks-unity`, `unity:ui-ugui`, `unity:craft-game-floors` (juicer), `unity:urp-postprocessing` (tech-artist, only if the bay needs bloom). No new package.
- **Spec lines (`design/prototypes/hardlight.md`, "Menus, garage and HUD screens", Garage bullet, about lines 128 to 132), updated by the implementer:**
  - 128: the animated bay, the named crew at their places, the entry push-in.
  - 129: the top row: portraits on the crew tabs, the key cycle, COLLECTION.
  - 130: PARTS: the card layout (rarity, Mk, WORN), slot icons and the NEW dot, BOUGHT/FITTED lines, the scroll arrows. LOCKED stays listed but is unused until frames.
  - A new FRAME sub-bullet for the tease.
  - Also: `hardlight-tdd.md` section 10 (the new test files).
- **GDD:** no rule change, no decision row. Once (a) lands, the gdd-keeper (`land`) may add one Interface sentence about the frame tease. Its `lint` should note that "LOCKED" is a dead state today.
- **Implementer build note (2026-11-20, slices (a) and (c), no Unity compiler in the container: unconfirmed until the verifier's `unity recompile`):**
  - (a) New `Runtime/Ui/GarageFrames.cs` (+ `FrameDeny`), art copied to `Resources/Ui/Garage/Frames/{breaker,longshot}.jpg` (metas mirror `plate.jpg` with new guids, mipmaps on since the 2400 px sheet shows at about 100 px). Crop `uvRect` u 0.005 to 0.255 (Breaker) and 0.025 to 0.27 (Longshot), v 0.04 to 0.96: the sheet's first, front pose. Strip at x -920 to -720, y -230 to 300, PARTS only.
  - (c) `GarageScreen`: crew portraits on the tabs (label 28 px, shifted right); Q/E and 1 to 3 cycle the tabs (not while the seed field has focus or the dev console is open); slot icons and a NEW chip; cards 250 x 270 with a 150 px art box, rarity, Mk, WORN n%, FITTED in teal and a pink face on the picked card (QA U3), updated in place (`CardBuilds` only on a slot change); scroll arrows plus scroll-to-focus; BOUGHT/FITTED/UPGRADED/REPAIRED lines, cleared on the next change (QA B6); UPGRADE · n as a verb (QA U4); action 280 wide, UPGRADE and Repair 180 wide (QA B4/B5); COLLECTION under BACK; tip moved to y 386 to 434 (G9); counter GameObject named `Counter` (QA B8); `Initials` dropped. QA B1/B2: with no op picked DROP IN says CITY MAP (or REST STOP) and calls `HlGame.DropIn` directly (its `PrepareSoloDrop` opens the map, no splash), and Dao's card says "Pick an op at Dao's counter" with no seed fold; no `HlGame` change was needed. `PlayerWords` holds every new string.
  - Not done: "Repair lists the worn parts" is only per-card WORN chips plus the REPAIRED · name line (no room for a list in the button); Enter on a focused card picks it (Enter on the action button acts; no double-press buy, by choice); U14 (the top bar over the bay's REFIT BAY sign) left to the juicer's sign move, the bar is unchanged; U15 the garage already says SCRAP only, the city map's BANK is `CityMapScreen` (not claimed); B7 is the report (not claimed). Wall tags are the juicer's.
  - Tests: 9 new in `HardlightUiBuildTests`, 6 in `HardlightGarageViewTests` (listed in `hardlight-tdd.md` section 10).
  - Sim events for the juicer: none new (no Sim change). View hooks: `GarageFrames.OnDenied(id)` (the Longshot click), plus the existing `GarageScreen.OnSelect`, `OnFit`, `OnTab`.
- **Juicer note (2026-11-20, slice (b) Animated bay; no Unity compiler in the container: unconfirmed until the verifier's `unity recompile` and a play capture):**
  - Files: new `Runtime/Garage/GarageAmbient.cs`, `Runtime/Feel/GarageFx.cs`, `Runtime/Feel/Tests/GarageFxTests.cs` (12 tests); edited `GarageStage`, `GarageCrew`, `GarageMech`, `GarageKit`, `FeelCues` (`GarageSound`, `GarageHook`, `GarageCues`), `HlSynth` (`Garage(GarageSound)`, beds `Garage`, `Crane`). No `HlGame`/`UiFeel` edit: `GarageFx` boots itself like `UiFeel` and binds the hooks. Sim and Core diff hash unchanged (`da39a3e`, empty) before and after. `npm test` passes.
  - Sfx is at 127 of the RateGate's 128 (two tests pin `< 128`), so the garage sounds are their own `GarageSound` enum with their own 4 voices in `GarageFx`, not new Sfx rows.
  - Feedback map (moment -> cue -> file; times from the hook's frame):
    - Buy (OnFit with the bank dropped) -> register (0 ms) + clamp (120 ms), mech drops on its slings (60 ms down, 380 ms settle), 26 sparks + pink glint at the slot, chest lamp flash, Dao's drawer slides out and his hand comes down, scrap chip counts down 450 ms with scrap ticks then pops -> `GarageFx`, `GarageMech.Jolt`, `GarageAmbient.Sparks`, `GarageCrew.Ring`.
    - Fit -> clamp (0 ms) + ratchet (80 ms), jolt 0.7, 18 sparks, glint -> same files.
    - Preview (OnShown, previewing) -> soft holo hum 0.35, glint 0.5. Select -> glint only (the card's button clicks). Tab -> the station's crew member looks up and lifts an arm (1.4 s): PARTS Spooky J, POWERS Dz33 (her screens rush), NEXT RAID Dao -> `GarageCrew.Beat`.
    - Title -> garage: 1.2 s ease-out push-in (9 m back, 2.4 m up, +9 deg FOV) over `FrontPose`, ends exactly on it; the title's last frame dissolves over the bay in 0.5 s under the garage UI (canvas 29). Garage <-> city map: 0.25 s ink fade (canvas 88).
    - Ambient, every quarter of the frame: spare crane trolley creeps on the gantry with its hook swaying (crane hum follows it); six neon tubes hum, the back-left pink one stutters twice per 8 s (never below 0.35, no strobe) and its pool light dims with it; all holo lines scroll (wall screens, bench screen, Dz33's rig); Spooky J welds in bursts with streaming spark particles that bounce on the floor and an arc crackle; steam from a pipe joint, a floor grate and the mech's back vent; drips from the header pipe and the roof edge; dust in the work light; rain past the right cut-away and over the back wall; the mech breathes on its slings with a pulsing pink chest lamp; room tone + rain bed fades in with the bay.
  - Named crew (canon sheet palettes, lore `place.garage`): Spooky J at a weld bench right of the mech, Dz33 (she) at a desk with three scrolling screens and a floating panel left of the mech, Dao behind a counter with a register, lamp and crate on the right; all at 8 m or more from the mech (QA B9: nothing in the rail rifle's reach). The two unnamed Krew walkers stay behind the mech; the three anonymous workers are gone (test counts unchanged: 2 walkers, 3 workers).
  - Wall tags: NEO-SCRAP, THE SCRAPYARD and HACK THE PLANET replaced by KREW (+ 自由, or FREE with no Chinese font), SCRAP TO MECH (+ 废铁变机甲), the Metr0niks wordmark (pink 0), KREW ONLY (+ 自己人). The Chinese lines use an OS font (the street signs' list) and are skipped where none exists; unchecked by a native reader. The METR0NIKS REFIT BAY sign moved off the header to a hung board right of the mech at y 10 (QA U14); the bench holo moved down to clear it.
  - Reduced effects (`FeelSettings.Reduced`): no push (the dissolve and the map fade stay, as fades), no jolt or sparks, particles stop and clear, tubes steady, hook plumb, lines and crew and walkers still; the sounds, the count and the glint (a fade) stay. Muted runs (`AudioGate.Muted`) build no clip and play nothing; levels ride the Effects slider and the listener volume.
  - Unconfirmed without a compiler or a look: every Unity call was checked by name against code already in the repo, but positions are from the 1920 x 1080 numbers, not a capture (the torch tip against `SparkAt`, Dao against DROP IN, the sign board against the top bar); `CollisionModule.AddPlane` is the call `HlBursts` uses. Not done: the fitted weapons' placeholder shapes (QA B9) live in `ItemViews`/`ItemMounts`, not claimed; the hanging cables do not sway.

## Last 5 decisions

- [GDD-D148](decisions/gdd-decisions.md) (kr0, 2026-11-19, Review Desk): a solo pilot always redoes First Light; it is the Undercity's Uplink mission.
- [TDD-D50](decisions/tdd-decisions.md) (kr0, 2026-11-19): a dev-touched campaign is marked, banks nothing, and the code carries the mark; anomaly-hunter keeps its name.
- [GDD-D143](decisions/gdd-decisions.md) (kr0, 2026-11-19): the Foundry Uplink boss is the Juggernaut with snipers; the sniper-team boss is dropped (the count is still Proposed).
- [GDD-D139](decisions/gdd-decisions.md) (kr0, 2026-11-18): Esc pauses the raid for everyone, co-op too.
- [GDD-D136](decisions/gdd-decisions.md) (kr0, 2026-11-18, Review Desk): a downed pilot at the extract banks nothing, on the climb too.
