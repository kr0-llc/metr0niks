# Review: Alert Level whole-op timer and final level names (branch `op-timer`, 98b7f41b6..60ca59c75)

Reviewer, 2026-12-01. One round (kr0 2026-11-23). Read cold against BOARD.md's row, GDD-D234 and kr0's 00:05Z answers ("whole op timer", "sure"). Unity tests not re-run; the utest result in the hand-off is taken as given. I ran `npm run lore:check` (node only): 0 errors.

**Verdict: one must-fix (a test). The rules, save, code and wire changes are correct as written.**

## Must-fix

1. **No test shows the op timer stays out of the state hash, and none runs the room.** `unity/Assets/Hardlight/Tests/Net/NetCoreTests.cs:381` (`TheRoomsOpTimer_IsTheHosts_AndTheGuestReadsTheSame`) only compares `Rules.OpTicksStart` on the two raids after `StartRaid()`. It never steps the sim. From the code, `OpTicksStart` is not hashed today: `RaidCrackdown.HashCrackdown` hashes only `WeakPoints` and `CrackStart`, nothing in `Sim/` reads the field, and `RaidSetup.WireRules` carries only the Warden switch. But nothing stops a later edit from adding it to `HashCrackdown` or a rule, and that would quietly break every op golden. `design/tdd.md` (Co-op) also asks for a test that two clients agree on the state hash. **Fix:**
   - (a) Run that `OpRoom` rig for a few seconds after `StartRaid()` and assert `rig.Desyncs == 0`, with matching hashes (the `SameHashes` helper at about line 120).
   - (b) Add a sim-tier test in `Core/Tests/OpTimerTests.cs` or a Hardlight sim test. Build two `Raid`s with the same seed, one under `RulesProfile.Default` and one under `Default.With(q => q.OpTicksStart = 60 * 600)`, step both N ticks, and assert `StateHash()` is equal.

## Checked and fine (no action)

- **Save migration and validation:** `CampaignSave.cs:207` zeroes `OpTicks` below version 15. `OpProgress.Validate` range-checks it (0..`MaxOpTicks`) and refuses a nonzero timer outside an op. `Clear` is the only place `InOp` is set false, and it zeroes the timer, so a valid save can never trip that check. Tests: `OpTimerSaveTests` (Unity tier because it uses JsonUtility; the tier is routed automatically).
- **Old codes:** version 19 reads with the timer at 0, versions 1 to 18 get `OlderBuild`, and 0 or anything above 20 gets "different version". The extra-data check still guards length. `Validate` runs after decode. Test: `AVersion19Code_ReadsWithTheTimerAtZero`.
- **Determinism:** `OpTicksStart` reaches no hash and no rule (see must-fix 1 for the missing guard). `DevRules` and `DevDrop` look at `keptRules`, before `StopRules` runs, so a banked timer does not mark a solo drop as dev. `NetHost.DevSetup` looks at wire rules only, so a room with a timer is not a dev room (tested). The view's float maths (`AlertWords.OpClock`, done in `long` and then `double`) never feeds back into the sim.
- **Setup order and range:** written as `I(s.OpTicks)` right after `CrackStart` and read in the same place, before the flag-dependent blocks. A value below 0 or above `MaxOpTicks` throws `InvalidDataException` (tested). Protocol is 117, with the pins updated in the Flag and TuneData tests and the byte offsets moved by 4.
- **Banking:** `BankCrackdown` (`HlGame.Ops.cs:151`) runs on `OnExtracted` and on `EndByDeath`, and `Abandon` goes through `EndByDeath`. It runs after `EndDevRaid`, so dev raids and dev rooms bank nothing, the same as the meter. `EndOpTime` banks only when the pilot's own op is the raid's op. Host and guest bank the same `Raid.Tick` because the sim is lockstep.
- **Resets:** `StartOp` calls `Clear()`. A lost op goes through `LoseOp(ownStep)`, which zeroes the timer. A won op clears it. A quit at the stop keeps it. All four are tested in `OpTimerTests`.
- **Dev campaigns:** `op N` goes through `StartOp`, so the timer starts at 0. `op next` banks nothing, which is consistent with TDD-D50.
- **Co-op agreement:** both machines build from `RaidSetup.RulesFor()` with the host's `OpTicks`, which `PushRoomOp` sets fresh in `BeforeRaid`. A climb room sends 0 (tested).
- **Language reload:** `langShown != Loc.Current` compares an enum each frame, so nothing is allocated per frame. Names are re-read only when the level or the language changes.
- **Text lints:** with `status: "proposed"` plus an `accepted:` note, `lore:check` passes. The other bark files use the same status. The header explains why the lines stay proposed (`faction.government` is proposed).

## Known gap: a guest who drops and gets the room result later banks no time. **Minor**

`OpFlow.RoomEnd` (`OpFlow.cs:372`) applies the meter and the extract but not the mission's ticks. Only the view is affected. In a co-op room every machine shows the host's banked time anyway, so the gap shows only when that guest later plays solo or hosts the same op, and the timer then reads short by one mission. Nothing is gained or lost, and no reward or record reads the timer. Fixing it means carrying `Raid.Tick` in `NetHost.RecordEnd` and the Welcome, which is a protocol bump. Fold it into the next slice that touches `RecordEnd`, and record it on BOARD.md.

## Minor (next slice's plan)

1. **Stale GDD text.** `design/gdd.md:150` still reads "a mission timer ... running from the drop". After this slice it is the op's timer, mission time only. The D234 row says it waits on the gdd-keeper; put that on BOARD.md as an open item so it doesn't get lost. The spec (`hardlight.md`) and the TDD (`hardlight-tdd.md`) are updated.
2. **Spanish level 0 is four words.** `es.json:193` "SONRÍE, ESTÁS A SALVO" breaks the panel's three-word rule (`AlertWords` doc). `TheNames_AreAtMostThreeWords` (`HardlightAlertLevelPanelTests.cs:133`) only checks the current language, which is English in tests. Fix: test both tables through `Loc.Has` and the table lookup, and shorten the Spanish (for example "SONRÍE, ESTÁS SALVO" is still four words; the lore-writer should pick). The whole es block is also machine-drafted (`_draft_alert`), so it needs the lore-writer and critic.
3. **Stale comment.** `RulesProfile.cs:125` names `Raid.OpTick`, which does not exist; it should be `AlertWords.OpClock`.
4. **`OpProgress.OpSeconds` is used only by a test.** Either drop it or let the panel use it.
5. **No `HlGame`-level test that `BankCrackdown` banks the time on extract and on death,** or that a guest in another pilot's op banks nothing. The Campaign API is tested; the two-line wiring at `HlGame.Ops.cs:151` is not. Add one when `HardlightUnknownStopTests` or a similar test is next touched.
6. **A guest in the room's op but at another step still banks the mission's time** (`EndOpTime` checks the op id, not the step, the same as `EndCrack`). This is consistent with the meter and harmless. Write it into the TDD note so nobody "fixes" one and not the other.

## Fun risk

Low. The timer only shows time and drives no rule, so it adds no pressure. The jump from 0:00 at First Light to the banked total at the Uplink drop is the Risk of Rain 2 read kr0 asked for. Watch in the next playtest whether players read a long op timer as "I'm slow". Nothing rewards speed, so it should stay flavour.

## Scope

Clean. Only the claimed files changed, plus version and protocol pins.
