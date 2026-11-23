# Review: campaign Crackdown build (GDD-D154), round 1

Reviewer, 2026-11-21. Branch `claude/project-thread-u0zl01`, `git diff main...HEAD` (39 files). Read cold against the BOARD plan, implementer and juicer notes, GDD-D154, GDD "Crackdown" and the Meet the Defector bullets. No Unity here: compile checked by hand (member names, signatures, usings, asmdef refs), not by `unity recompile`.

**Verdict: pass with items.** No compile break found, no desync path found, save and code round trips symmetric. kr0's rules all hold in code: Stolen plans +1,250 (`Stops.PlansCrack`, clamped), Expunge records -1,000 floor 0 and refused at 0 (`Campaign.TakeExpunge`), tiers 300 then every 1,250 to 8 tiers (`HlTune.CrackTiers` 300 ... 9,050), death and quit bank (`BankCrackdown` after `EndDevRaid` in `OnExtracted` and `EndByDeath`; `Abandon` runs `EndByDeath`), room at the highest connected meter (`NetHost.RoomCrack`), climb on the campaign meter (`StopRules` and `BankCrackdown` are not op-gated).

## Items, worst first

1. **GDD text contradicts the build (rule mismatch, doc).** `design/gdd.md` Crackdown still says "a co-op mission plays at the host's meter" and "The climb keeps one meter a climb, back to 0 when it starts over", and its tier table stops at tier 5. The build (and kr0's calls) are: highest connected meter, the climb on the campaign meter, 8 tiers (6,550 / 7,800 / 9,050, every 10 / 8 / 6 s). Do: gdd-keeper `fold` of q-crack-coop, q-crack-climb, q-crack-late and q-crack-savecode before this slice is Done.

2. **Co-op room-ended paths drop the Crackdown gain (rule hole).** `HlGame.Coop.cs` `RoomEndedWithoutMe` (line 136) and `NetEnded` (line 151, host vanished) clear `InRaid` with no `BankCrackdown`, so the guest's points for the time played vanish and `InRaidCrack` stays stale. kr0's rule is "time spent is spent". Scrap correctly banks nothing there, but the meter is a separate rule. Do: call `BankCrackdown()` on both paths. The sim is deterministic, so this carries no desync risk. Or put it to kr0 as a one-line question. Also zero `Save.InRaidCrack` in `EndBankingNothing`: a dev input landing after a 60 s write leaves a stale value. That is harmless today because `InRaid` is false.

3. **The co-op hash test proves less than it claims (test gap).** `NetCoreTests.AHostAndAGuestAt2000_HashAlike_Over600Ticks` gives both pilots the same meter, so it cannot catch a machine that builds from its own meter. Do: guest 500, host 2,000, `CrackHold` 300. Assert the guest's `Raid.CrackdownStart` = 2,000, the patrol tier is held, and the hashes match. Add a guest-highest case too.

4. **The guest's meter reaches the host only through `PushPilot` (untested, implementer flagged).** It is refreshed on lobby `Show` and `ReturnToLobby`, which covers report, co-op garage, lobby. No test pins it. If the guest holds the highest meter and goes stale, the room plays low. That is not a desync. Do: an EditMode test that a guest bank, then `PushPilot`, raises `RoomCrack`.

5. **Top-tier wording differs (view).** The HUD strip and city map read "CRACKDOWN · MAX" at tier 8 (`CrackdownStrip.Label`). The Stolen plans card reads "already TIER 8: no tier change". Pick one.

6. **Stale comment (unclaimed file).** `Sim/Raid.cs:212` says "the Plans' Heat; the first tick raises the tier and says so". It is now the campaign start, set silently. Fix it when Raid.cs is next claimed.

7. **For the exploit-hunter audit (not a bug).** The retry hold caps patrols at the first try's tier for every retry of the step, however many deaths have banked since. That is q-crack-retry as designed. Check it stays a relief and not a parking spot, together with the pasted-code undo that q-crack-savecode accepts.

8. **Negligible.** `ReportScreen.OpenCrack` takes `crackFrom = after - gained`, which is off when the meter clamps at 30,000.

## Checked and fine

- **Compile.** `W.I` chains inside `W.Setup`; `R.More`/`I()`; `InvalidDataException` (`System.IO` in NetMsg); `CampaignSave` (`Metr0niks.Core` in NetClient and NetHost); `RulesProfile.Default` and `With`; the `Raid` named args `waves:` and `rules:`; `PilotInfo.Connected` and `Pilots`; Rig `SetupOf` and `Raids`; `HlGame.Campaign` public; `Raid.Dev.Used`; `CrackdownNoise` public; `UiCues.Stamp`, `StopFeel.StampScale`, `UiMotion.StampSlam`, `HlPalette.GovRed`, `UiSfx.Play(Sfx,float,float)`, `HlUi.Fill/Panel/Border`; `NothingBankedNote` public static; the Feel.Tests asmdef references Sim. No reference to a removed member is left (`CrackTimeEvery`, `Wipe`, `Heat`, `TakeWipe`, `PlansHeat`, `WipeFlag`, `HeatFlag`) outside Legacy.
- **Determinism.** `CrackStart` and `CrackHold` ride Setup, and `RulesFor()` applies them in both `Build` and `NewLog`, so host, guest, rejoin and log replay all build alike. `DevSetup` is untouched (the meter is not in `Rules`). The 0xD153 hash block covers `WeakPoints`, `CrackStart` and `CrackHold` and stays off at the defaults. No float enters the sim state (`CrackTierShare` is view-only). There is no rollback or snapshot, so `crackPrimed` needs no copy. The silent start and the 30 s first-patrol floor (`planCrack`) are absolute ticks.
- **Save and code.** Save 10 adds `Crackdown` and `InRaidCrack`, and `StepCrack` defaults to -1. v9 migrates to 0 and -1. `Validate` range-checks all three and refuses a hold outside an op. Code 15 writes and reads the trailing 8 bytes symmetrically; bits 3 and 4 are refused; `OpBlockBytes` includes `CrackBytes`. `Clear` resets the hold; `StartOp` from out of an op goes through `Clear`.
- **Hold.** `CrackHoldFor` is read before `BeginRaid` records a first try in `DropIn` (before `SoloRaidRules`) and in `PushRoomOp` (before Start). A death keeps the hold only when the retry plays the same step first (`FirstRaidFrom`).
- **Crash.** A write goes out on each tier event and every 60 s, skipping dev raids and dev rooms. `ResolveInterrupted` banks it before `LoseRaid`.

## Owed

`unity recompile` and EditMode (Sim, Net, Runtime and Hardlight tests have not been compiled). Goldens and co-op replays past 300 points need re-recording on kr0-linux. The verifier's pace run (GF-3, GF-4). game-feel build mode is the fun gate.
