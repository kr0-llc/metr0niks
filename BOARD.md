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

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Dev campaign mark (thread "Add break-it QA agent and devconsole scenarios") | Plan's claims: `Core/Campaign/{CampaignSave,Campaign,CampaignCode}.cs`, `Core/Tests/{CampaignCodeTests,DevCampaignTests}.cs`, `Dev/{DevConsole,DevConsole.Setup,DevScenario}.cs`, `Dev/Tests/{DevConsoleTests,DevSetupTests}.cs`, `Runtime/{HlGame,HlGame.Coop}.cs`, `Runtime/Ui/{GarageScreen,TitleScreen,LobbyScreen}.cs` (chip), `Net/{NetMsg,NetClient,NetHost}.cs`, `Tests/Net/NetCoreTests.cs`, `Tests/HardlightDevCampaignTests.cs` | Planned 2026-11-19, [TDD-D50](decisions/tdd-decisions.md) Accepted: a campaign a dev command touched banks nothing, the code carries the mark, a dev pilot makes a co-op raid bank nothing. Plan in the archive board |
| Make Hardlight playable online | `tools/web/**`, `deploy/**`, `unity/Assets/Hardlight/Web/**` | Built and verified in a browser; auto deploy of main runs on kr0-linux; the tunnel waits on the domain's nameservers |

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
- **Desk questions still open:** `q-foundry-op2-look`, `q-safehouse-vows`, `q-foundry-uplink-snipers`, `q-collection-rules`, `q-krew-comms-lines`, `q-propaganda-which`, `q-propaganda-pay`, `q-propaganda-tally`, `q-foundry-one-op`, `q-jsr-tagging`, `q-jsr-radio`, `q-jsr-rails`, `q-lore-contradictions`.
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
