# S4 objective strip review (GDD-D211 option A, D214 (5) hook), 2026-11-30

Reviewer, one round (kr0 2026-11-23). Diff `80d89eef7..s4-hud` (208806177). Read against the BOARD plan "Liberation, Uplink split and the simple objective HUD (2026-11-29)" S4, GDD-D211, D214 (4)(5), game-feel GF-2 (plan report) and the crackdown build report (GF-2 x2, GF-5 overlap). Code read only; Unity not run (hand-off: 14 new tests, 33 classes green on `utest --changed --since 80d89eef7`, no captures).

## Verdict

The simplification is real. Top centre per state now holds:

| State | Before | After |
| --- | --- | --- |
| Liberation, a wave in play | LiberationZoneView line (-150) + WAVE n HELD stamp (-205) + LoopHud breather WAVE n IN s (top 180) | line + 5 segments (Elite marks, lock tick) |
| Liberation, LIBERATED | UPLINK READY / EXTRACT card + line + stamp | line + segments + stamp under the toast band (2 s) |
| Uplink, relays | WAVE n/4 · k LEFT + card SPLICE RELAYS n OF 3 + NEXT RELAY n M | line + 3 pips |
| Uplink, terminal | card GET TO THE UPLINK + ▲ n M | line + 3 pips (all lit) |
| Uplink, boss up | name + bar + beat (unchanged) | name + bar + beat (unchanged, see M2) |
| Uplink, charge, no bar | card HOLD THE ZONE · n% + k/m IN ZONE + fill | line + zone bar |

No `Sim/` change, no protocol move, no clock or Unity read reaching the sim. Lines are kept strings compared by reference; `Incoming` caches per whole second; no per-frame allocation found in `HlHud.TickReadout`, `ObjectiveStrip.Line/Readout` or `CrackdownMeter.Tick`. Layout test covers 16:9, 16:10, 21:9, solo and co-op against vitals, the Crackdown column with its x2 tag, the partner card, toast, stamp and comms.

## Must-fix (back to the implementer once)

**M1. Netsight title still says UPLINK READY and WAVE n/4 · k LEFT in a Liberation.** `Runtime/NetsightView.cs` `Title(raid)`: a Liberation sits in `ExtractPhase.Waves`, so `HudText.WaveLine` gives "NETSIGHT · WAVE 2/4 · 5 LEFT", and at LIBERATED `raid.Choosing` gives "NETSIGHT · UPLINK READY". The HUD hides its line while the map is open and the map title carries it (S3 review M1), so this is the same bug kr0 asked to remove, one key press away. The Uplink raid's title also disagrees with the strip (GET TO THE UPLINK vs SPLICE THE RELAYS). Fix: for `ObjectiveStrip.Owns(raid)`, title = "NETSIGHT · " + `ExtractHud.Printable(ObjectiveStrip.Line(raid))` (kept strings, the existing key cache can stay). Test: a Liberation at wave 2 and at LIBERATED, and an Uplink raid at Approach with relays locked: no "WAVE", "LEFT" or "UPLINK READY", title contains the strip line. Line-level in a file outside S4's claim: note it on BOARD.

**M2. A Liberation's Extract prompt has no run-out.** `ObjectiveStrip.Readout` returns the Liberation segments before its `r.Choosing` branch, and `HlHud.TickExtract` keeps the old card down for every owned kind, so at LIBERATED nothing shows the 6 s run-out that extracts the team (GDD-D102; spec "EXTRACT ▸ ENTER over the pink run-out"). The Uplink raid gets the pink bar; the Liberation does not. Fix: test `r.Choosing` first (pink `ChooseFill` bar for both kinds), or drain the five pink segments with `ChooseFill`. Test: `Liberated()` raid, `Readout(r).Kind == Bar && Pink`, and the drawn bar's fill falls as `ChooseT` runs.

**M3. The docked state keeps the old words, against the plan.** Plan S4: "strip ... under the boss bar when docked"; D211 (3): KILL THE JUGGERNAUT · HOLD THE ZONE over the zone bar. Built: the strip hides and the old `ExtractHud.UnderBar` beat stays (UPLINK CHARGING n% · HOLD THE ZONE, UPLINK CHARGED · DROP THE JUGGERNAUT). That is the state a player sees longest in an Uplink raid, and the strip says KILL THE ELITE / KILL THE JUGGERNAUT a moment earlier, so one raid uses both KILL and DROP and one action gets two names. Fix: under the bar, show `ObjectiveStrip.Line(r)` (D211 words: KILL THE JUGGERNAUT while the charge is full, HOLD THE ZONE while it fills, or one line "KILL THE JUGGERNAUT · HOLD THE ZONE" if it fits 28 characters) and the 352 px zone bar instead of the percent; grow `BossBarPlace.BarH` if needed and add the strip to `HlHud.BusyFor` (closes the hand-off's open item). Update `HardlightExtractViewTests` / `HardlightHudLayoutTests` asserts on DROP THE JUGGERNAUT · 42%. If kr0 wants DROP kept, change the strip to DROP instead; either way one word.

## Minor (fold into the next slice's plan)

1. **Co-op pilots-inside pips missing** (D211 (3) "pilots inside as pips in co-op"). The old k/m IN ZONE and YOU ARE OUTSIDE · HALF SPEED sub line went with the card, so co-op has no "who is in" readout in the no-bar charge or in a Liberation. Add pips beside the zone bar and segments in co-op.
2. **Double Elite toast in a Liberation:** "Wave 3 · Elite incoming" at the call, then `HlEv.EnemySpawn` with V > 0 toasts "Elite walker inbound" seconds later. Suppress the spawn toast when the strip owns the raid.
3. **HOLD THE BLOCK in the breather and the 3 s call** (`LibLine`: inside 0 and Breather > 0 falls through to HoldBlock). The fill is capped, so the line asks for something that does nothing and keeps pilots off pods and vaults. Fun risk; consider GET READY, or leave the last line up. A game-feel call.
4. **`toastRaid`** is the raid of the last `Tick`: a new raid's first-frame events read the old raid's kind, and the field holds the old raid alive. Pass the runner's raid into `OnEvent` or read `run.Raid`.
5. **`Readout` reruns `WaveTable.Counts` five times a frame for `EliteMask`.** No garbage, but it is fixed per raid: cache it on raid change. `lockPulse` grows without bound: wrap it at 1.
6. **D214 (4) says BREAK THE CAMERAS · n LEFT; D211 (1) says no count in the strip.** Built without the count; the camera pips carry it. Put the conflict under Open questions for kr0 before S7 writes it. `ObjectiveStrip.CamsLeft` is a static mutable `Func`: S7 should read `Raid.LibCamsLeft` directly and delete the hook, so tests cannot leak it.
7. **Terminal distance is gone with no replacement.** D211 (2) puts distance on the terminal beacon, which has no label; only the edge arrow is left. Add a beacon label (UPLINK n M) like the relay and vault markers, or note that kr0 accepts the arrow alone. Relay marker reads "RELAY n M", plan says "RELAY · n M": cosmetic.
8. **Dead code:** `HudText.TopLine/TopKey`, `HlHud.StripTopFor`, `LiberationWords.Line` and their tests now test nothing on screen. Remove them, or keep `WaveLine` only for the counted-wave Uplink and Netsight.
9. **Missing tests:** `BeatBand` returns the strip's `Area` (pod tags keep out); the `HlHud.OnEvent` wiring (a `LibIncoming` puts the toast up, an Uplink responses `WaveStart` puts none up: today only the pure `Toast` is tested); the readout follows the line's 150 px co-op shift.
10. **Docs.** `design/gdd.md` Interface "Mission HUD" (top line WAVE n/4 · k LEFT), "Uplink beats" (NEXT RELAY n M, UPLINK READY) and the Kill count rule (line 68, the top line's WAVE n/4 · k LEFT) are now false for both owned kinds: gdd-keeper to fold D211. `hardlight.md` lines 119 to 122 (GET TO THE UPLINK / ▲ n M) need the same "superseded" note as line 123. `hardlight-tdd.md` s6 does not name `Ui.ObjectiveStrip` as a Raid reader, and s10 lacks `HardlightObjectiveStripTests`.
11. **Evidence.** No captures. The plan lists a playtester glance test for S4 and a game-feel build pass after S4 + S5. The verifier should capture one shot per row of the table above at 16:9 and in co-op.

## Open questions for kr0 (after the round)

- KILL or DROP for the boss (M3 picks one).
- BREAK THE CAMERAS with or without · n LEFT (minor 6).
- The terminal: a distance label on the beacon, or the edge arrow alone (minor 7).
