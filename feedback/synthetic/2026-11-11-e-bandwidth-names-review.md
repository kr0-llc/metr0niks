# Review: workstream E, Bandwidth x1.5 and the names (15f8dfd7, 69bb90c5) - 2026-11-11, reviewer, round 1

Plan: master plan E (`design/plans/2026-11-08-hardlight-plan.md` 56-58), GDD-D99 Bandwidth half, GDD-D100. Not re-run: Unity. Paths under `unity/Assets/Hardlight/` unless noted. Worktree `agent-a428c5e4b5b3a7f62`.

## Checked and fine
- Gains table matches the plan exactly: Perfect 15, walker 8, drone 3, chunk 3, sniper 9, Bulwark 9, tick 2, boss 40 (`Sim/HlTune.cs:127`). All Bw constants now in `HlTune`; the `HlRoster` copies are deleted and `RaidRoster.KillBandwidth` reads `HlTune` (no stale reader left; grep clean). No `Tandem` code exists, so nothing to keep.
- Same gain moving or still: no Still flag is read in `Bandwidth.Add` or `perfectPays`; nothing in the diff touches it. Overflow wasted: `Add` is unchanged and tested.
- Uplink: still x1.5 of the new base, applied before the cap; `HardlightUplinkTests` recomputed (4.5 / 12 / 22.5 / 4.5, Offered 22.5) and these are rule numbers, not helper-vs-helper.
- `Power.Trace` keeps the slot after `Retired2`, so id 3. Same sim symbols otherwise (`castPing`, `PingCd`, `Pinged` stay; player text only). Save and `Loadout.HandValid` untouched.
- Player strings: HUD R chip, toast "Trace cooling down", `NetsightView.Name/Verb`, Netsight legend ("PING - middle click", hint "R trace, MIDDLE ping", enemy tag "TRACED"), garage hand hint, pause line, TESTERS line 29, DevConsole help ("blackout trace decoy supply"; `ping` kept only as an input alias). Latency readouts (`PartnerCard`, `NetOverlay`) say "ms".
- Hashes: own commit (69bb90c5), reason stated (the per-mech Bw term moves), only the three goldens the plan names. No Sim rule other than the gain values changed, so a hash move is expected and correct.
- No per-frame allocation added: only string literals and enum symbols changed.
- Docs: `hardlight.md` Controls and "Built" line, `hardlight-tdd.md` sections 4 and 8 updated and say id 3 is kept. No build wording in the GDD.

## Must-fix
1. **Nothing pins `Power.Trace == 3`.** The plan's one safety claim (saves and hashes stable) is only held by enum order. `HardlightBandwidthGainTests.cs` (add one test): `Assert.AreEqual(3, (int)Power.Trace)` and the other ids (Blackout 1, Decoy 4, Supply 5). Smallest fix: one line each.
2. **`TheGain_IsTheSameForAMovingAndAStillMech` tests nothing** (`Tests/HardlightBandwidthGainTests.cs:27-32`). It compares `new Bandwidth().Add(x)` with another `new Bandwidth().Add(x)`; it never touches a Raid or the Still flag, so it passes if D97 later halves the gain. Smallest fix: two Raids on the same seed, one mech forced still (no input, 3 s+ so `Still` is set) and one moving, award a Perfect (`perfectPays(p, true, true)` is internal) or a kill via the same path, assert both `Mechs[0].Bw.Value` equal and `Still` differs.
3. **The string-scan test can be defeated and misses files.** (`Tests/HardlightBandwidthGainTests.cs:38, 54-57`)
   a. Any string containing "middle" or "marker" is exempt from the Ping check, so `"R Ping marker"` or `"Ping: middle of the screen"` passes. Smallest fix: flag `\bping\b` unless it is within the exact legend/hint strings; allow-list those two strings by full text rather than by keyword.
   b. `Runtime/Feel/*` (other than `FlagView`) is not scanned. `HlPowerFx*`, `FeelCues` and `HlHud` toasts built there can hold player text. Add `Runtime/Feel` to `Scanned` (object and clip names are already skipped by the `hl `, `flag ` and `ping ` filters; add `"ping sweep"` / `"ping mark"` to the skip, they are object names in `Feel/HlPowerFx.Hand.cs:54,113`). Also add `Runtime/Garage` (listed under `Runtime/`, not scanned).
   c. `Regex.Replace(..., @"//[^\n]*", "")` eats any string containing `//` (URLs, paths) and everything after it on the line. Low risk now; mention in a comment or strip comments only outside quotes.
   d. The test does not prove it can fail: add a tiny self-test on the two regexes with `"R: Ping"` (bad) and `"Trace"`, `"MIDDLE ping"` (ok), as the plan wants a test that would catch a regression.
4. **TESTERS doc still says "ping" for latency** (`tools/playtest/TESTERS-HARDLIGHT.md:41`: "What did the ping (top right) say?"). The plan: no co-op latency readout says "ping". Change to "What did the ms number (top right) say?".

## Should-fix
5. **Stale comment** `Sim/HlTune.cs:124`: "a raid earns about 130 to 190 in all, so 2 to 4 casts". The plan says 200 to 280 and 4 to 6 casts. Update (comment only; no hash effect).
6. **Hash comment not extended.** `Tests/HardlightGoldenHashTests.cs:28-31` lists the D re-record but not this one. Add one line: "Re-recorded 2026-11-11 (workstream E): Bandwidth gains x1.5 move the per-mech Bw term." The commit message has it; the next person reads the file.
7. **Test names lie.** `HardlightUplinkTests.TheGain_IsOnePointFiveOnEverySource_TwoFiveAndTen` names the old table in the title, and the plan's "game test: totals 200 to 280 for the ace" is not a hard test but there is no QA metric entry either. Rename; add the QA total to the Done notes on BOARD (verifier).
8. **Plan items not in the diff.** (a) The "MMB ping" footer hint ("`proposals.md` Later") is not added to `HlHud`; fine if skipped on purpose, say so on BOARD. (b) `Runtime/Flags/FlagBoard.cs` labels and `Feel/FlagView.cs` labels: no player label said "Flag" (grep clean), so none needed; nothing to do. (c) The plan names "the uplink antenna scales correctly" - covered. (d) Plan "hand full and unused for more than one wave" is a game-feel check; leave to build mode.

## Nice-to-have
- Rename the player-facing test helpers `PressPing` and the Sim `castPing/PingCd/Pinged` to Trace in a separate pure-rename slice (no hash effect) so the code stops disagreeing with the text. The diff correctly left it out of this slice.
- The dev alias `ping` in `DevConsole.cs:426` now selects Trace while `ping` in the game is the marker. Drop it or print "(Trace)" in the help.
- `NetsightArt.Ping()` was renamed `Trace()`; the legend's marker icon is `FlagView.DiamondSprite()` (named for Flag). Fine; rename when FlagView is.

## Determinism
No float or iteration-order change; gains are plain constants and the sim symbol only moved. No clock or Unity read added to `Sim/`. Replay and hash goldens were re-recorded for a stated reason.

## Verdict
**Fix (round 1).** The rules are correct; items 1 to 4 are about tests that would not catch a regression and one leftover "ping" in the testers doc. No rule mismatch.

## Round 2 (reviewer, 2026-11-11) - fix commit 9a708a2a

Not re-run: Unity (EditMode 2024 / 0 failed reported by the orchestrator). Read the diff and grepped the scanned player strings.

- 1 Power ids: FIXED. `ThePowerIds_AreSaved_SoTraceKeepsThree` pins Blackout 1, Trace 3, Decoy 4, Supply 5. Fails on any reorder.
- 2 Moving vs still: FIXED. Two one-mech Raids, 240 idle vs walking ticks, asserts `Still` differs, then same Perfect gain (15) and same walker gain. Fails if `perfectPays` or the Perfect path ever reads Still. Weak spot (not blocking): the kill half calls `Bw.Add(KillBandwidth)` directly, so a Still-based halving inside the real kill path would not be caught. Optional: drive a real kill in a later slice.
- 3a Exempt-by-keyword: FIXED. Exact allow-list `MarkerPhrases`; all three phrases exist verbatim in `GarageScreen.cs:325`, `NetsightScreen.cs:134`, `:171`. "R Ping marker" and "Ping: middle of the screen" now flagged (self-test).
- 3b Coverage: FIXED. `Runtime/Feel` and `Runtime/Garage` scanned; `ping ` prefix skips the object names; missing scan paths now assert. Grep of remaining quoted "ping" strings in Runtime and Dev finds only allow-listed text, object names and the dev alias.
- 3c `//` in strings: FIXED. `StripComment` is quote-aware, self-tested.
- 3d Self-test: FIXED. `TheStringScan_FailsOnAPlantedPing_AndPassesTheRealPhrases` covers bad and good cases.
- 4 TESTERS doc: FIXED ("ms number").
- 5 HlTune comment: FIXED (200 to 280, 4 to 6 casts).
- 6 Hash comment: FIXED.
- 7 Test rename: FIXED. The QA total on BOARD Done notes is a verifier task; still open.
- 8a MMB footer hint skipped on purpose: record on BOARD (verifier).

Determinism: only tests, comments and a doc changed; no Sim logic, no hash effect.

**Verdict: pass.** Open for the verifier only: add the ace QA Bandwidth total (200 to 280) and the skipped MMB hint note to BOARD.
