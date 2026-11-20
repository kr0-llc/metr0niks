# Review: dev campaign mark (TDD-D50 a, b, c)

Reviewer, round 1, 2026-11-19. Branch `claude/project-thread-w48w20`, `git diff 97ee3b27..HEAD` (5 commits). Plan: `BOARD.md` "Dev campaign mark: plan" and the implementer build note under it. Decision: TDD-D50 (a), (b), (c), all accepted by kr0 2026-11-19.

**Verdict: ship with notes.** I found no compile hazard, no regression to a clean raid and no break in the old-message, old-save or old-code paths. Every raid end that banks goes through the nothing-banked path first. Two Major holes let dev-console influence reach a **clean** campaign without marking it (M1, M2). Each is a small, additive fix. They should go back to the implementer for a short round 2 before the exploit-hunter audit, or be listed for that audit if kr0 prefers to ship now. No `Sim/` file changed, nothing to compare against `tests/reference-sim/sim.js`, and no rule moved.

`npm test` was re-run by the reviewer: exit 0, `review: ok (607 items)`. Unity was not compiled or run here.

## Findings (newest problem first)

### M1 (Major): session dev switches carry into a new or loaded clean campaign's raids unmarked
- `unity/Assets/Hardlight/Dev/DevConsole.cs:374` (`ApplySession`), called on every new raid from `unity/Assets/Hardlight/Dev/DevHost.cs:42`. `Session.Flags` (god, noclip, freeze, infinite heat, bandwidth or ammo) is reset only on a new Play (`HlDev.ResetFlags`, `HlDev.cs:50`).
- Sequence: `god on` marks campaign A. Then title NEW CLIMB, `freshsave`, or `resume <clean code>` gives campaign B, which is clean. The next DROP IN gets god from `ApplySession`. `Campaign.Advance` banks scrap, level and crate for a raid with `Dev.Any` set: only `CampaignExtensions.Collected` checks `Dev.Any`. B's resume code stays clean and carries god-mode progress. This is exactly the EX-1 leak class that (b) closes for typed commands.
- Fix: in solo, `ApplySession` calls `MarkDevCampaign()` when `Session.Flags.Any`. Alternatively, reset `Session.Flags` in `HlGame.NewCampaign`, `FreshSave` and `ResumeFromCode`. Marking is the simpler choice and matches (b). Test: `god on`, then `freshsave`, then `restart` leaves the new campaign dev, or its raid banks nothing.

### M2 (Major): `restart` (DevClimb) banks a climb raid outside the op flow into a clean campaign
- `DevConsole.cs:169` registers `restart` with no taint. `DevConsole.Restart` sets `g.DevClimb = true` (around line 357). `HlGame.Ops.PrepareSoloDrop` (`HlGame.Ops.cs:55`) then plays the old climb raid at `Save.Level`. `OnExtracted` banks it through `Campaign.Advance`: scrap, Level and Highest +1, crate.
- A release player past First Light gets the city map instead (`NextRaidPreview` returns null). So `restart` is a dev-only farm of scrap and climb level that leaves a clean code. Climb level also caps the co-op room. The docs list `restart` among the commands that never mark (`design/prototypes/hardlight.md:180`).
- Fix: mark when a DevClimb raid starts (`HlGame.DropIn`: `if (DevClimb) MarkDevCampaign()`). This also covers `level N` and a scenario's direct `c.Restart()`. Alternatively, give `restart` a taint. Also reset `DevClimb` in `HlGame.NewCampaign`. Today only `FreshSave`, `ResumeFromCode` and `HlGame.Ops.cs:158` clear it, so after `restart` a title NEW CLIMB still drops into a dev climb raid. With the mark fix, that would silently mark the new campaign. Update `hardlight.md:180` and `TaintTable` to match.

### m1 (Minor): the report after a nothing-banked raid can show a stale crate item and lost-cube count, and calls a death "Extracted"
- `HlGame.cs:294-306` (`EndBankingNothing`) sets `LastWasDeath = false` and never resets `LastCrateItem`, `LastCrateLeft` or `LastCubesLost`. `ReportScreen.cs:143` feeds them to `Receipt`.
- Sequence: a clean extract with a crate item, then `scrap 500` in the garage, then the next raid shows "Salvage crate: X KEPT" again, although nothing banked. A death on a dev campaign shows the EXTRACTED title.
- This was already true of the `Dev.Used` path. It now happens on every solo QA raid on a dev campaign, so the anomaly-hunter's `sequence` oracle may flag it.
- Fix: zero the three fields in `EndBankingNothing`. Optionally keep the death title, but that is a UI choice for kr0.

### m2 (Minor): dev room is read once at `BeginRaid`, so a late PilotSet misses it
- `NetHost.cs:124` reads `DevRoomNow` once. A guest who marks its campaign during the host's countdown sends `PilotSet`, but if it arrives after `BeginRaid` the host's raid is not a dev room. The guest still banks nothing by (a), but its dev build played in a clean host's banked raid.
- The loadout itself has the same race today. For the exploit-hunter's audit list; no change needed now. A cheap guard would be to refuse Lobby-policy commands while the pilot is Ready, or to cancel the countdown on a Dev change.

### m3 (Minor): the feel layer still celebrates a "new poster" on a dev campaign or in a dev room
- `Runtime/Feel/PropagandaFx.cs:126` and `:204` gate the fresh-poster feel on `Dev.Any`/`Dev.Used` only. On a dev campaign, or for a clean pilot in a dev room, a first tear plays the NEW cue, but the Collection never banks it.
- This is a small fun and honesty mismatch. Gate on `HlGame.IsDevCampaign || RaidDevRoom` as well. That file is juicer-owned, so hand it there.

### m4 (Minor): untainted commands that change what the next raid banks
- `tune` (`DevConsole.cs:187`) and `bosses` (`:188`) carry no taint. In solo, a `tune GunRange 999` raid banks into a clean campaign.
- The plan does not list them and the implementer flagged them, so this is not a defect against the plan. It is a question for kr0 or the exploit-hunter: should a solo raid on a changed `run.Tune` or a dev rules switch mark the campaign, as (b) does for raid cheats?

### m5 (Minor): the Safehouse vow `BankNow` banks outside a raid end
- `Core/Campaign/Campaign.cs:447`. On a dev campaign a vow still adds scrap. TDD-D50 says "banks nothing from a raid", so this is within the rule, and vows are Proposed (TDD-D49). It is moot while the mark cannot clear.
- Noted so the docs do not over-promise: `hardlight.md:180` says "A raid on a dev campaign banks nothing", which is accurate.

### d1 (Docs): the save-change rule contradicts this change
- `design/prototypes/hardlight-tdd.md:257` says "any new save field bumps `CurrentVersion`, gets a default in `Migrate`, a check in `Validate`". `CampaignSave.Dev` deliberately does none of these, as the plan says: JSON reads a missing bool as false and `Validate` has nothing to check.
- Fix: add the exception ("a bool whose default is the old behaviour needs no bump", citing TDD-D50), so the rule stays true. Section 10's `Metr0niks.Core.Tests` row (`:282`) also does not name `DevCampaignTests`, and the Hardlight row does not name `HardlightDevCampaignTests`.

### d2 (Docs, nit): code names in the spec
- `hardlight.md:180` names `DevConsole.Taint`, `TaintOf` and a test table. That is TDD material, and the TDD already says it. Trim the spec to the player-facing rule.

## Checked and fine
- **Compile.** Every new member used was grepped:
  - `Campaign.MarkDev`/`IsDev`, `CampaignCode.DevFlag`
  - `RaidSetup.DevRoom`/`DevRoomBit`, `PilotInfo.Dev`, `NetClient.SetDev`/`Dev`, `NetHost.SetLocalDev`/`DevMask`/`DevRoomNow`
  - `HlGame.IsDevCampaign`/`MarkDevCampaign`/`RaidDevRoom`/`EndBankingNothing`/`NothingBankedNote`
  - `GarageScreen.DevChip`, `TitleScreen.DevTag`, `LobbyScreen.DevTag`, `DevConsole.Taint`/`TaintOf`/`MarkedDev`/`MarksCampaign`, the `taints:` named argument
  - test helpers: `Rig.SetupOf`/`Wires`/`StartRaid`, `LoopbackTransport.Send`/`LocalId`, `DevContext.Of(null, game)`, `NetLocked`, `CommandNames`, `SalvageRules.SupplyItem`, `NetsightRules.Supply`, `RaidResult.Present`, `CampaignSave.CurrentVersion`
  - `PInk` aliases exist in both UI files; `Object` resolves to UnityEngine (no `using System`); Core.Tests already uses `UnityEngine.JsonUtility`.
- **Clean raid unchanged.** No `Sim/`, `Gen/` or hash change. The Setup flag byte is identical when `DevRoom` is false. `DevRoom` is not passed to `Build`, `NewLog` or the `InputLog`, so goldens and replays do not move. `PilotSet` and `Lobby` gain one trailing byte each. No test pins their length.
- **Old message, save and code.** The host reads `PilotSet`'s byte with `r.More`. `Loadout()` reads a fixed layout and never consumes trailing bytes. The guest reads the `Lobby` mask after the op block with `r.More`. The JSON save without `Dev` reads false. A version 8 code without bit 2 reads clean, `Decode` still refuses any other bit (`flags & ~7`), and the version stays 8.
- **Nothing clears the mark** except `CampaignSave.NewCampaign` (title NEW CLIMB, `freshsave`, broken-save reset) or loading another code. `Advance`, `Lose`, `LeaveOp` and climb complete never rebuild `Save`, and nothing else assigns `Campaign` (`HlGame.cs:81`, `:175`, `:194`).
- **Bank paths.** `EndDevRaid` runs first in `OnExtracted` and `EndByDeath`, and `MissedTheEnd`, `Abandon` and the co-op end all go through those two. Covered before anything banks: climb `Advance` (scrap, wear, records, Torn, posters, crate), op `OpExtracted`/`OpLost` (steps, Sweep pay, crate), and the death `Lose`. The op step does not move (tested). Pre-raid op moves in `PrepareNetOp`/`PrepareSoloDrop` are not banking and are unchanged, the same as `Dev.Used`.
- **(b) solo only.** `MarksCampaign(SoloRaid, net)` is false in co-op. A co-op host's raid commands go through `NetRun` and `Dev.Used`. Off-in-co-op commands are refused before the taint matters. `DevScenario.ApplyCoop` uses `Exec` only. Solo `DoMark` covers scrap, loadout, hand, level, bandwidth, rscrap and the flags, and the rest go through `Exec`.
- **(c).** The host's own slot is `Connected = true` (`NetHost.cs:42`), so a dev host makes a dev room. `BeginRaid` keeps the same `PilotInfo` objects, so `Dev` survives the re-slotting. A rejoin's `SendStart` resends the same Setup. The guest sets `RaidDevRoom` from the Setup in `StartNetDrop` and on resync, and `DropIn` clears it for solo. Only solo uses `DropIn`, and the dev `restart` and `convoy`/`strike` go through it too. `PushPilot` sends the mark before the build, and `Exec` marks before `PushPilot`.
- **UI.** The garage chip at x 640..760 sits between SAVE CODE (340..600) and BACK (808..932). The title tag sits on the card's top row. The lobby card already renders rich text. Pink is `#ff4f9a`, per the brand rule. Positions still need a look on the PC (verifier).

## Fun and QA risk (for kr0, no action)
Every `setup` or scenario run now marks the campaign. From then on, QA and playtest runs on that campaign can never exercise banking, the receipt's PAID stamp, the crate or the level-up flows. Those need a clean campaign played by hand, or a seeded clean code. TDD-D50 accepts this trade-off ("a dev campaign cannot test a climb's progression"). The playtester and anomaly-hunter briefs should say it.
