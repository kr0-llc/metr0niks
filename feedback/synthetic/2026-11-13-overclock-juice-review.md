# Review: Overclock juice, effects row, comms move, dome seam (8fd7ba52)

Verdict: FIX (small). Views only: the diff touches Runtime/, Shaders/, Tests and the TDD; no Sim/Core/Gen/Net file. Reviewed from the diff; no Unity run.

## Must-fix
1. Comms now overlaps the ConditionChip. `Ui/Comms.cs:126` puts the card at y -374..-458 (Height 84, `Comms.cs:125`). `Ui/LoopHud.cs:38` puts `ConditionChip` at (40,-448), 260x44, shown whenever the raid has a Plan. They overlap by 10 units at x 40..300. The new overlap test (`HardlightOverclockFeelTests.cs:223-225`) only checks vitals, chips, comms and partner, so it misses this. Fix: move the chip to about -464 (the partner card at -460 already collides with it, so move that too or hide the chip in co-op), or shrink the comms Height to 72. Then add the chip to the overlap test.
2. Flaky `HardlightUplinkJuiceTests.TheHud_DrainsTheRing_OnALetGo` (`HardlightUplinkJuiceTests.cs:113`). The test sets `hud.TipDt = 0.016`, but the drop timer runs on the real frame time. `HlHud.cs:420` does `dropT += dt`, and `dt` is `Time.deltaTime` (`HlHud.cs:506`), not `TipDt`. In the full run the two Ticks follow slow frames from earlier tests. `dt` is then at least `UplinkFeel.DropTime` (0.25 s or less), `dropT` resets to -1 and the fill drains to 0. `HoldDropping` is false, so the assert fails. Alone, `dt` is small, so it passes. Smallest fix: `HlHud.cs:420` becomes `float ddt = TipDt >= 0 ? TipDt : dt;` and uses `ddt`. Better still, use `ddt` for `holdFlash` on the line above it. This is the same hook the other tick clocks use (`HlHud.cs:622,623,645`).

## Checked, fine
- Cues once per Overclock: `FeelCues` Overclock maps to PowerUp, Trauma 0.08 and World. The taker's word, tint and punch go through `ScreenPieces(e.A, local)`, so a partner gets the flare and sound only, at 0.55 flare scale and 0.45 volume. `PilotScope` now passes OverclockEnd for the local pilot only. `Overclock` is sent once per pod by the sim, so no double play.
- Sfx `PowerUp` and `PowerDown` are appended at the enum end, after `CommsClick`, so indices don't shift.
- Effects row: it calls `Raid.Effects(m, list)` with a kept list (no allocation), and a dead mech returns 0. Chips are hidden when empty, the capacity of 2 is documented against `CommsCard.At`, and seconds text is cached per tenth. Extensible by adding a case to Label, Colour and Line. Note: `Line` and `Label` use `default:` for every kind, so a second MechEffect would silently read as Overclock. That is a small trap but acceptable until a second effect exists. Add `case MechEffect.Overclock` before then. The chip text reads Raid.Rules, so tuning stays true. Chips end at -370; comms starts at -374; the partner card starts at -460; so no clash with those.
- Reduced effects: no punch (`HlOverclockFx.cs:80`), no slam or tilt on the banner, steady Pulse and HeatGlow (0.8), 0 shimmer, steady chip bar, tint scaled by `FeelSettings.Flash`. The shader's drift is 0 and the glow is halved when calm.
- Dome seam: cut band 1.6 to 0.5 m, cut contribution 1.4 to 0.7, alpha from cut 0.5 to 0.12, Grow gain 1.6 to 1.0, alpha cap 0.6 to 0.4, and the cut fades above about 2.4 m (h of 0.08 on a 30 m dome). Sane and consistent with the comment. Not eyeballed; the verifier should capture the dome edge with an enemy standing in it.
- Tests assert behaviour (chip text, hidden when empty, banner showing, partner scale, no-garbage row), not just that the code exists.

## Should-fix / notes
- `HlOverclockFx.cs:141` reads the position through `runner.Actors`, which is view state. This is fine. `LateUpdate` uses `Time.unscaledDeltaTime`, so the flares keep playing in hit-stop; fine for a view.
- The Overclock flare reads `HlEv.Overclock` from `OnSim` only. A late-joining or reconnecting client sees the aura (read from `Mech.Overclock`) but no pickup burst. Acceptable.
- `HlFeelHud.Tint` calls `FeelSettings.Flash(a)` and keeps the max. A second pickup within 0.5 s just refreshes; fine.
- The ConditionChip/partner card overlap (-448 vs -460) existed before this change. Raise it with kr0 or the playtester; it is out of scope here.
